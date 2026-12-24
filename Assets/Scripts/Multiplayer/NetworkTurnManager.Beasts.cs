using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — BICHOS ENORMES (Lucy votó los cuatro). Salen MUY de vez en cuando, nunca dos a la vez,
    ///  nunca en el turno de nadie y siempre avisando un turno antes:
    ///   · el GATO asoma detrás del monte, mira... y suelta la zarpa donde haya más ratas juntas;
    ///   · EL DEL FONDO, un tentáculo que se lleva al mar a la rata que tenga más cerca de la orilla;
    ///   · la GAVIOTA, que engancha una rata o una caja y la suelta en la otra punta del mapa.
    ///  El CARACOLÓN va aparte: no ataca, cruza el mapa durante toda la partida (<see cref="SnailView"/>).
    ///  Comparten regla con los eventos del mapa (<see cref="MatchRules.EffectiveMapEvents"/>).
    /// </summary>
    public partial class NetworkTurnManager
    {
        public enum Beast : byte { None, Cat, Tentacle, Gull }

        private const int BeastMaxPerMatch = 2, BeastEvery = 9;
        private const float BeastChance = 0.12f, SnailChance = 0.34f;
        private const int PawDamage = 35;
        private const float PawRadius = 2.1f;

        private Beast beastArmed, beastLast;
        private int beastCooldown, beastsDone;
        /// <summary>SOLO PRUEBAS: el próximo final de turno avisa de este bicho.</summary>
        public Beast TestBeast;
        /// <summary>SOLO PRUEBAS: a quién se lleva.</summary>
        public ulong TestBeastVictim;
        /// <summary>SOLO PRUEBAS: acaba el turno aunque sea de otro jugador.</summary>
        public void TestEndTurnServer() { if (IsServer) AdvanceTurnServer(); }
        public int BeastsDone => beastsDone;
        public Beast LastBeast => beastLast;

        /// <summary>Dónde está el Caracolón (menos de -9000 = en esta partida no hay).</summary>
        public readonly NetworkVariable<float> SnailX = new(-9999f);
        public bool SnailHere => SnailX.Value > -9000f;
        public static bool? TestSnail;

        private void BeastsStartServer()
        {
            beastArmed = beastLast = Beast.None; beastsDone = 0;
            beastCooldown = 6 + Random.Range(0, 5);
            var t = DestructibleTerrain.First;
            bool snail = TestSnail ?? (MatchRules.EffectiveMapEvents && MatchRules.Mode != MatchMode.Practice && Random.value < SnailChance);
            SnailX.Value = snail && t != null ? t.transform.position.x - 3.5f : -9999f;
        }

        /// <summary>(Servidor) Al acabar cada turno. true = ha pasado algo de bichos: los eventos del mapa, otro día.</summary>
        private bool BeastsTurnEndServer()
        {
            if (beastArmed != Beast.None)
            {
                var b = beastArmed; beastArmed = Beast.None;
                beastLast = b; beastsDone++;
                beastCooldown = BeastEvery + Random.Range(0, 5);
                chaosExtraTransition += b == Beast.Cat ? 3.6f : b == Beast.Tentacle ? 5.2f : 5.6f;
                StartCoroutine(b switch { Beast.Cat => CatRoutine(), Beast.Tentacle => TentacleRoutine(), _ => GullRoutine() });
                return true;
            }
            beastCooldown--;
            var pick = TestBeast; TestBeast = Beast.None;
            if (pick == Beast.None)
            {
                if (!MatchRules.EffectiveMapEvents || mapEventArmed || beastsDone >= BeastMaxPerMatch || beastCooldown > 0 || Random.value > BeastChance) return false;
                var can = new List<Beast> { Beast.Cat, Beast.Gull };
                if (WaterDeathZone.Current != null) can.Add(Beast.Tentacle);
                can.Remove(beastLast);
                pick = can[Random.Range(0, can.Count)];
            }
            beastArmed = pick;
            AnnounceClientRpc(Ratms.UI.Loc.Pack(pick switch
            {
                Beast.Cat => "Alguien os mira detrás del monte… ¡no os juntéis!",
                Beast.Tentacle => "Algo palpa la orilla… ¡lejos del agua!",
                _ => "Se oye una gaviota con hambre…",
            }), new Color(1f, 0.8f, 0.4f));
            BeastOmenClientRpc((byte)pick, CrowdSpot());
            return true;
        }

        /// <summary>Donde hay más ratas juntas.</summary>
        private static Vector2 CrowdSpot()
        {
            Vector2 best = Vector2.zero; float most = -1f;
            var rats = new List<NetworkHealth>(LivingRats());
            foreach (var a in rats)
            {
                float n = Random.value * 0.5f; Vector2 sum = Vector2.zero; int k = 0;
                foreach (var b in rats) if (Vector2.Distance(a.BodyCenter, b.BodyCenter) < 3f) { n += 1f; sum += b.BodyCenter; k++; }
                if (n > most) { most = n; best = sum / Mathf.Max(1, k); }
            }
            return best;
        }

        // ---------------------------------------------------------------- el gato
        private IEnumerator CatRoutine()
        {
            Vector2 at = CrowdSpot();
            AnnounceClientRpc(Ratms.UI.Loc.Pack("¡EL GATO!"), new Color(1f, 0.75f, 0.2f));
            BeastClientRpc((byte)Beast.Cat, at, at, 0, 0);
            yield return new WaitForSeconds(BeastFx.PawHit);
            foreach (var h in new List<NetworkHealth>(LivingRats()))
            {
                Vector2 d = h.BodyCenter - at;
                if (Mathf.Abs(d.x) > PawRadius || Mathf.Abs(d.y) > 2.4f) continue;
                float near = 1f - Mathf.Abs(d.x) / (PawRadius * 1.4f);
                h.ApplyDamageServer(Mathf.RoundToInt(PawDamage * Mathf.Lerp(0.6f, 1f, near)), h.BodyCenter, DamageType.Melee, at + Vector2.up * 2f, DamageCause.Aplastada);
                h.ApplyKnockbackClientRpc(new Vector2(Mathf.Sign(d.x + 0.01f), 0.9f).normalized * Push.Fireball, 0.4f);   // aplasta más que empuja
            }
            // La huella: tres dedos y la almohadilla
            var land = NetworkDestructibleTerrain.Instance;
            if (land != null) for (int i = -1; i <= 1; i++) land.ServerCarveAt(at + new Vector2(i * 1.15f, -0.45f), i == 0 ? 0.95f : 0.7f);
        }

        // ---------------------------------------------------------------- el del fondo
        /// <summary>La columna de mar abierto más cercana (sin tierra a la altura del agua).</summary>
        private static bool OpenSea(float x, float reach, float surface, out float found)
        {
            for (float d = 0f; d <= reach; d += 0.25f)
                for (int s = -1; s <= 1; s += 2)
                {
                    found = x + s * d;
                    if (!DestructibleTerrain.IsSolidAtWorld(new Vector2(found, surface - 0.3f)) && !DestructibleTerrain.IsSolidAtWorld(new Vector2(found, surface + 0.5f))
                        && !DestructibleTerrain.IsSolidAtWorld(new Vector2(found, surface + 1.4f))) return true;
                }
            found = x;
            return false;
        }

        private IEnumerator TentacleRoutine()
        {
            var sea = WaterDeathZone.Current; var t = DestructibleTerrain.First;
            if (sea == null || t == null) yield break;
            float wy = sea.SurfaceY; NetworkHealth prey = null; float best = 99f, seaX = 0f;
            foreach (var h in LivingRats())
            {
                float up = h.BodyCenter.y - wy;
                if (up > 4.2f || up < -0.5f || !OpenSea(h.BodyCenter.x, 4f, wy, out float sx)) continue;
                float d = Vector2.Distance(h.BodyCenter, new Vector2(sx, wy));
                if (h.NetworkObjectId == TestBeastVictim) d = -1f;
                if (d < best) { best = d; prey = h; seaX = sx; }
            }
            AnnounceClientRpc(Ratms.UI.Loc.Pack("¡EL DEL FONDO!"), new Color(0.95f, 0.45f, 0.7f));
            if (prey == null)
            {
                // Nadie en la orilla: tantea un poco y se va con hambre
                float x = Random.Range(t.transform.position.x + 4f, t.transform.position.x + t.WorldSize.x - 4f);
                OpenSea(x, 30f, wy, out seaX);
                Vector2 touch = new Vector2(seaX + (Random.value < 0.5f ? -1.6f : 1.6f), wy + 1.8f);
                BeastClientRpc((byte)Beast.Tentacle, touch, new Vector2(seaX, wy), 0, 0);
                yield break;
            }
            BeastClientRpc((byte)Beast.Tentacle, prey.BodyCenter, new Vector2(seaX, wy), prey.NetworkObjectId, 0);
            yield return new WaitForSeconds(BeastFx.GrabAt);
            if (prey == null || !prey.IsSpawned || prey.IsDead.Value) yield break;
            prey.GetComponent<NetworkPlayerMovement>().CarryClientRpc(new Vector2(seaX, wy - 1.2f), 2.6f, BeastFx.DragSeconds, Vector2.down * 2f);
        }

        // ---------------------------------------------------------------- la gaviota
        private IEnumerator GullRoutine()
        {
            var t = DestructibleTerrain.First; var gen = FindFirstObjectByType<TerrainGenerator>();
            if (t == null || gen == null) yield break;
            float mid = t.transform.position.x + t.WorldSize.x * 0.5f;
            Item crate = null; NetworkHealth prey = null; Vector2 from = default;
            // Solo lo que está a cielo abierto
            bool Sky(Vector2 p) { for (float y = 0.8f; y < 9f; y += 0.3f) if (DestructibleTerrain.IsSolidAtWorld(p + Vector2.up * y)) return false; return true; }
            var crates = new List<Item>();
            foreach (var it in items.Values) if (it.kind != ItemKind.Barrel && !it.gone && it.landed && Sky(it.pos)) crates.Add(it);
            var rats = new List<NetworkHealth>();
            foreach (var h in LivingRats()) if (h.NetworkObjectId == TestBeastVictim) { rats.Clear(); crates.Clear(); rats.Add(h); break; } else if (Sky(h.BodyCenter)) rats.Add(h);
            if (crates.Count > 0 && (rats.Count == 0 || Random.value < 0.4f)) { crate = crates[Random.Range(0, crates.Count)]; from = crate.pos; }
            else if (rats.Count > 0) { prey = rats[Random.Range(0, rats.Count)]; from = prey.BodyCenter; }
            else { AnnounceClientRpc(Ratms.UI.Loc.Pack("La gaviota se va con hambre"), new Color(0.8f, 0.85f, 0.9f)); yield break; }

            // A la otra punta: el sitio válido más lejano de unos cuantos
            Vector2 to = from; float far = -1f;
            for (int i = 0; i < 14; i++)
            {
                var p = gen.GetRandomValidSpawnWorld(null, 0f);
                if (!p.HasValue || (p.Value.x > mid) == (from.x > mid)) continue;
                float d = Mathf.Abs(p.Value.x - from.x);
                if (d > far) { far = d; to = p.Value; }
            }
            if (far < 0f) yield break;
            to += Vector2.up * 1.7f;   // la suelta desde poco alto: el viaje ya es bastante susto

            AnnounceClientRpc(Ratms.UI.Loc.Pack("¡GAVIOTA LADRONA!"), new Color(1f, 0.95f, 0.8f));
            BeastClientRpc((byte)Beast.Gull, from, to, prey != null ? prey.NetworkObjectId : 0, crate != null ? (byte)(crate.kind == ItemKind.HealthCrate ? 2 : 1) : (byte)0);
            yield return new WaitForSeconds(BeastFx.GullPick);
            if (crate != null)
            {
                var kind = crate.kind; byte content = crate.content;
                if (crate.gone) yield break;
                RemoveItemClientRpc(crate.id, "", Color.white);
                yield return new WaitForSeconds(BeastFx.GullFlight);
                SpawnItemServer(kind, content, to);
            }
            else if (prey != null && prey.IsSpawned && !prey.IsDead.Value)
                prey.GetComponent<NetworkPlayerMovement>().CarryClientRpc(to, BeastFx.GullArc(from, to), BeastFx.GullFlight, new Vector2(Mathf.Sign(to.x - from.x) * 1.5f, 0f));
        }

        [ClientRpc] private void BeastOmenClientRpc(byte kind, Vector2 at) => BeastFx.Omen((Beast)kind, at);
        [ClientRpc] private void BeastClientRpc(byte kind, Vector2 a, Vector2 b, ulong victim, byte extra)
        {
            var rat = victim != 0 ? FindRat(victim) : null;
            BeastFx.Play((Beast)kind, a, b, rat != null ? rat.transform : null, extra);
        }

        // ---------------------------------------------------------------- el Caracolón
        private void SnailUpdate()
        {
            if (!SnailHere) { if (SnailView.Current != null) Destroy(SnailView.Current.gameObject); return; }
            if (SnailView.Current == null) SnailView.Create(SnailX.Value);
            if (!IsServer || GameEnded.Value) return;
            var t = DestructibleTerrain.First;
            if (t != null && SnailX.Value > t.transform.position.x + t.WorldSize.x + 5f) { SnailX.Value = -9999f; return; }
            if (SnailView.Current.CanAdvance(LivingRats())) SnailX.Value += SnailView.Speed * Time.deltaTime;
        }
    }
}
