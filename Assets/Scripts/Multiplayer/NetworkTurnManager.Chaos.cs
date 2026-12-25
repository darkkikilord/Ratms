using System.Collections;
using System.Collections.Generic;
using Ratms.UI;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.84 — MODO CAOS, la parte de la partida. El servidor baraja los
    ///  modificadores permitidos, empieza con dos y, cuando han jugado todos los
    ///  equipos, cambia el más viejo por otro. Todo el estado es un solo número
    ///  (<see cref="ChaosMask"/>): cada PC sabe qué está activo preguntando a
    ///  <see cref="Chaos.On"/>.
    ///
    ///  El cambio se hace al ACABAR un turno, durante la transición: así el
    ///  cartel se lee con calma y nadie se encuentra los controles del revés a
    ///  mitad de un salto.
    /// </summary>
    public partial class NetworkTurnManager
    {
        /// <summary>Modificadores activos (bits de <see cref="ChaosMod"/>). 0 fuera del modo Caos.</summary>
        public readonly NetworkVariable<uint> ChaosMask = new(0u);
        /// <summary>Patata caliente: qué rata la lleva (<see cref="NoRat"/> = nadie).</summary>
        public readonly NetworkVariable<ulong> PotatoRat = new(ulong.MaxValue);

        // ---- Servidor ----
        private readonly List<ChaosMod> chaosActive = new();   // en orden de antigüedad
        private ChaosMod? chaosJustLeft;                        // no vuelve a salir justo el que se acaba de ir
        private int chaosTurnsThisRound, potatoTurns;
        private float chaosExtraTransition, potatoPassAt;
        private float chaosNextTide;
        private bool chaosTideHigh;
        private readonly List<(Vector2 at, float when)> chaosClusters = new();
        private readonly List<(NetworkHealth who, int amount)> chaosKarma = new();

        /// <summary>true mientras revienta una bombita de "Todo es racimo": ella no suelta más (sería infinito).</summary>
        public static bool ChaosClusterMuted;

        private static Vector2? normalGravity;

        private void ChaosOnSpawn()
        {
            normalGravity ??= Physics2D.gravity;
            if (GetComponent<ChaosHud>() == null) gameObject.AddComponent<ChaosHud>();
            ChaosMask.OnValueChanged += OnChaosMaskChanged;
            OnChaosMaskChanged(0u, ChaosMask.Value);
            if (!IsServer) return;
            NetworkDestructibleTerrain.OnServerExplosion += ChaosOnExplosion;
            NetworkHealth.OnDamagedServer += ChaosOnDamaged;
        }

        private void ChaosOnDespawn()
        {
            ChaosMask.OnValueChanged -= OnChaosMaskChanged;
            NetworkDestructibleTerrain.OnServerExplosion -= ChaosOnExplosion;
            NetworkHealth.OnDamagedServer -= ChaosOnDamaged;
            if (normalGravity.HasValue) Physics2D.gravity = normalGravity.Value;   // la gravedad es global: no dejar la de la luna
            ChaosClusterMuted = false;
        }

        /// <summary>(Todos) La gravedad es de cada PC: se cambia en todos para que las parábolas coincidan.</summary>
        private void OnChaosMaskChanged(uint _, uint now)
        {
            if (!normalGravity.HasValue) return;
            bool moon = (now & (1u << (int)ChaosMod.Moon)) != 0;
            Physics2D.gravity = normalGravity.Value * (moon ? 0.42f : 1f);
        }

        // =========================================================
        //  BARAJA
        // =========================================================
        private void ChaosStartServer()
        {
            chaosActive.Clear();
            chaosTurnsThisRound = 0;
            chaosJustLeft = null;
            for (int i = 0; i < Chaos.ActiveAtOnce; i++)
                if (PickChaos() is ChaosMod m) chaosActive.Add(m);
            PublishChaos();
            chaosExtraTransition = 4.2f;   // que dé tiempo a leer las dos cartas
        }

        private ChaosMod? PickChaos()
        {
            uint pool = Chaos.EffectiveEnabled;
            var can = new List<ChaosMod>();
            for (int i = 0; i < Chaos.Count; i++)
            {
                var m = (ChaosMod)i;
                if ((pool & (1u << i)) == 0 || chaosActive.Contains(m) || chaosJustLeft == m) continue;
                can.Add(m);
            }
            return can.Count > 0 ? can[Random.Range(0, can.Count)] : (ChaosMod?)null;
        }

        private void PublishChaos()
        {
            uint mask = 0;
            foreach (var m in chaosActive) mask |= 1u << (int)m;
            uint before = ChaosMask.Value;
            ChaosMask.Value = mask;
            Debug.Log($"[Caos] activos: {string.Join(", ", chaosActive)}");
            // Limpieza de lo que deja huella al irse
            bool Gone(ChaosMod m) => (before & (1u << (int)m)) != 0 && (mask & (1u << (int)m)) == 0;
            if (Gone(ChaosMod.RandomSizes))
                foreach (var h in new List<NetworkHealth>(LivingRats()))
                    h.GetComponent<NetworkPlayerMovement>().SizeMul.Value = 1f;
            if (Gone(ChaosMod.CrazyTide)) { Tide.Value = 0f; chaosTideHigh = false; }
            if (Gone(ChaosMod.HotPotato)) PotatoRat.Value = NoRat;
        }

        /// <summary>(Servidor, solo pruebas) Deja activos exactamente estos modificadores.</summary>
        public void TestSetChaos(params ChaosMod[] mods)
        {
            if (!IsServer) return;
            chaosActive.Clear();
            chaosActive.AddRange(mods);
            PublishChaos();
        }

        // =========================================================
        //  TURNOS
        // =========================================================
        private void ChaosTurnBeginServer()
        {
            if (ChaosMask.Value == 0u) return;
            if (Chaos.On(ChaosMod.RandomSizes))
                foreach (var h in new List<NetworkHealth>(LivingRats()))
                    h.GetComponent<NetworkPlayerMovement>().SizeMul.Value = Random.value < 0.5f ? Random.Range(0.45f, 0.9f) : Random.Range(1.15f, 2.1f);
            if (Chaos.On(ChaosMod.MusicalChairs)) SwapEveryoneServer();
            if (Chaos.On(ChaosMod.CrateRain))
                for (int i = 0; i < 2 && ItemCount(ItemKind.WeaponCrate) + ItemCount(ItemKind.HealthCrate) < 10; i++)
                    DropRandomCrateServer(0.4f, quiet: i > 0);
            if (Chaos.On(ChaosMod.CrazyTide)) CrazyTideServer();
            if (Chaos.On(ChaosMod.HotPotato) && PotatoRat.Value == NoRat) GivePotatoServer();
        }

        private void ChaosTurnEndServer()
        {
            PunishTurnEndServer();   // 0.97: la carta de castigo dura una ronda
            if (CurrentGame != GameMode.Caos && ChaosMask.Value == 0u) return;
            if (Chaos.On(ChaosMod.HotPotato) && PotatoRat.Value != NoRat && --potatoTurns <= 0) PotatoBoomServer();
            if (Chaos.On(ChaosMod.Bombing)) { StartCoroutine(BombingRoutine()); chaosExtraTransition += 3.4f; }

            // ¿Ha jugado ya todo el mundo? → cambia un modificador
            if (CurrentGame != GameMode.Caos) return;
            int alive = 0;
            foreach (var t in teams) if (TeamAlive(t)) alive++;
            if (++chaosTurnsThisRound < Mathf.Max(1, alive)) return;
            chaosTurnsThisRound = 0;
            if (!(PickChaos() is ChaosMod fresh)) return;   // no queda ninguno distinto: se quedan los de ahora
            if (chaosActive.Count >= Chaos.ActiveAtOnce)
            {
                chaosJustLeft = chaosActive[0];
                chaosActive.RemoveAt(0);
            }
            chaosActive.Add(fresh);
            PublishChaos();
            chaosExtraTransition += 2.6f;
        }

        /// <summary>Segundos de más que pide el Caos para la transición (y los gasta).</summary>
        private float TakeChaosTransition()
        {
            float s = chaosExtraTransition;
            chaosExtraTransition = 0f;
            return s;
        }

        private void ChaosServerUpdate()
        {
            // Bombitas pendientes (fuera del RPC de la explosión que las pidió)
            for (int i = chaosClusters.Count - 1; i >= 0; i--)
            {
                if (Time.time < chaosClusters[i].when) continue;
                var at = chaosClusters[i].at;
                chaosClusters.RemoveAt(i);
                SpawnChaosBomblets(at);
            }
            // Karma: aquí y no dentro del golpe, que podría matar al que dispara a mitad de la cuenta
            if (chaosKarma.Count > 0)
            {
                var list = new List<(NetworkHealth who, int amount)>(chaosKarma);
                chaosKarma.Clear();
                foreach (var (who, amount) in list)
                {
                    if (who == null || who.IsDead.Value) continue;
                    who.ApplyDamageServer(amount, who.BodyCenter, DamageType.Generic);
                    ChaosFxClientRpc(1, who.BodyCenter, amount);
                }
            }
            PotatoServerUpdate();
        }

        // =========================================================
        //  CAMBIAZO GENERAL
        // =========================================================
        private void SwapEveryoneServer()
        {
            var rats = new List<NetworkPlayerMovement>();
            var spots = new List<Vector2>();
            foreach (var h in LivingRats())
            {
                var m = h.GetComponent<NetworkPlayerMovement>();
                if (m.IsTestDummy) continue;
                rats.Add(m);
                spots.Add(h.BodyCenter);
            }
            if (rats.Count < 2) return;
            // Barajamos y cada una va al sitio de la siguiente: nadie se queda donde estaba.
            var order = new List<int>();
            for (int i = 0; i < rats.Count; i++) order.Add(i);
            for (int i = order.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
            for (int i = 0; i < order.Count; i++)
                rats[order[i]].ForceMoveClientRpc(spots[order[(i + 1) % order.Count]] + Vector2.up * 0.05f);
            foreach (var s in spots) ChaosFxClientRpc(0, s, 0);
        }

        // =========================================================
        //  MAREA LOCA
        // =========================================================
        /// <summary>
        ///  El nivel se decide un turno ANTES y se avisa: si el agua subiera de
        ///  golpe, las de la playa morirían sin poder hacer nada.
        /// </summary>
        private void CrazyTideServer()
        {
            Tide.Value = chaosNextTide;
            chaosTideHigh = !chaosTideHigh;
            chaosNextTide = chaosTideHigh ? Random.Range(1.4f, 2.8f) : Random.Range(-0.7f, 0.2f);
            if (chaosTideHigh) AnnounceClientRpc("¡OJO CON EL AGUA!\nSube al acabar este turno", new Color(0.45f, 0.8f, 1f));
        }

        // =========================================================
        //  BOMBARDEO
        // =========================================================
        private IEnumerator BombingRoutine()
        {
            var t = FindFirstObjectByType<DestructibleTerrain>();
            var shooter = LastTurnRat != null ? LastTurnRat.GetComponent<NetworkBazooka>() : null;
            if (t == null) yield break;
            float top = t.transform.position.y + t.WorldSize.y + 1.5f;
            // Cerca de alguna rata, pero sin puntería: que dé miedo, no que sea una sentencia
            var rats = new List<NetworkHealth>(LivingRats());
            float x0 = t.transform.position.x + 2f, x1 = t.transform.position.x + t.WorldSize.x - 2f;
            float around = rats.Count > 0 ? rats[Random.Range(0, rats.Count)].BodyCenter.x + Random.Range(-5f, 5f) : (x0 + x1) * 0.5f;
            yield return new WaitForSeconds(0.4f);
            int kind = Random.Range(0, 3);   // 0 = bombas · 1 = napalm · 2 = yunque
            float ground = Weather050.GroundBelow(Mathf.Clamp(around, x0, x1), t);
            ChaosFxClientRpc(2, new Vector2(Mathf.Clamp(around, x0, x1), ground), kind);
            top = Mathf.Min(top, ground + 13f);
            if (kind == 2 || shooter == null || shooter.MissilePrefab == null)
            {
                var g = NetworkTrenchArsenal.SpawnLooseServer(NetworkGadget.Kind.Anvil, new Vector2(Mathf.Clamp(around, x0, x1), top));
                if (g != null) g.ServerInit(Vector2.down * 3f);
                yield break;
            }
            for (int i = 0; i < 3; i++)
            {
                float x = Mathf.Clamp(around + (i - 1) * Random.Range(1.6f, 2.6f), x0, x1);
                var go = Instantiate(shooter.MissilePrefab, new Vector3(x, top, 0f), Quaternion.Euler(0f, 0f, -90f));
                var no = go.GetComponent<NetworkObject>();
                var m = go.GetComponent<NetworkMissile>();
                if (no == null || m == null) { Destroy(go); yield break; }
                m.PrepareAsAirBomb(kind == 1);
                no.Spawn(destroyWithScene: true);
                var body = go.GetComponent<Rigidbody2D>();
                m.ServerInit(null, Vector2.down * 5f * (body != null ? body.mass : 1f));
                yield return new WaitForSeconds(0.25f);
            }
        }

        // =========================================================
        //  TODO ES RACIMO
        // =========================================================
        private void ChaosOnExplosion(Vector2 at, float radius)
        {
            if (radius < 1f || ChaosClusterMuted || !Chaos.On(ChaosMod.ClusterAll) || chaosClusters.Count >= 4) return;
            chaosClusters.Add((at, Time.time + 0.05f));
        }

        private void SpawnChaosBomblets(Vector2 at)
        {
            var rat = CurrentRat != null ? CurrentRat : LastTurnRat;
            var thrower = rat != null ? rat.GetComponentInChildren<NetworkGrenadeThrower>() : null;
            var prefab = thrower != null ? thrower.GrenadePrefab : null;
            if (prefab == null) return;
            for (int i = 0; i < 3; i++)
            {
                float a = (i - 1) * 42f + Random.Range(-12f, 12f);
                Vector2 v = (Vector2)(Quaternion.Euler(0f, 0f, a) * Vector2.up) * Random.Range(4.5f, 6.5f);
                var go = Instantiate(prefab, (Vector3)(at + Vector2.up * 0.35f), Quaternion.identity);
                var no = go.GetComponent<NetworkObject>();
                var g = go.GetComponent<NetworkGrenade>();
                if (no == null || g == null) { Destroy(go); return; }
                g.PrepareAsBomblet(Random.Range(0.8f, 1.3f));
                no.Spawn(destroyWithScene: true);
                var body = go.GetComponent<Rigidbody2D>();
                g.ServerInit(rat.NetworkObject, v * (body != null ? body.mass : 1f));
            }
        }

        // =========================================================
        //  VAMPIRAS Y KARMA
        // =========================================================
        private void ChaosOnDamaged(NetworkHealth victim, int lost)
        {
            if (ChaosMask.Value == 0u || victim == null || lost <= 0) return;
            bool vamp = Chaos.On(ChaosMod.Vampires), karma = Chaos.On(ChaosMod.Karma);
            if (!vamp && !karma) return;
            var rat = CurrentRat != null ? CurrentRat : LastTurnRat;
            var me = rat != null ? rat.GetComponent<NetworkHealth>() : null;
            var vm = victim.GetComponent<NetworkPlayerMovement>();
            if (me == null || me == victim || me.IsDead.Value || vm == null) return;
            if (vamp && vm.TeamIndex.Value != rat.TeamIndex.Value)
            {
                int heal = Mathf.Max(1, lost / 2);
                int before = me.CurrentHealth.Value;
                me.HealServer(heal, 3);
                if (me.CurrentHealth.Value > before) ChaosFxClientRpc(3, me.BodyCenter, me.CurrentHealth.Value - before);
            }
            if (karma) chaosKarma.Add((me, Mathf.Max(1, Mathf.RoundToInt(lost * 0.3f))));
        }

        // =========================================================
        //  PATATA CALIENTE
        // =========================================================
        private void GivePotatoServer()
        {
            var all = new List<NetworkHealth>(LivingRats());
            if (all.Count == 0) return;
            var m = all[Random.Range(0, all.Count)].GetComponent<NetworkPlayerMovement>();
            PotatoRat.Value = m.NetworkObjectId;
            potatoTurns = Random.Range(3, 6);
            potatoPassAt = Time.time + 1f;
            AnnounceClientRpc(Loc.Pack("¡{0} TIENE LA PATATA CALIENTE!\nPásala tocando a otra rata", m.RatName.Value.ToString()), new Color(1f, 0.65f, 0.3f));
        }

        private void PotatoServerUpdate()
        {
            if (PotatoRat.Value == NoRat || Time.time < potatoPassAt) return;
            potatoPassAt = Time.time + 0.15f;
            var rat = FindRat(PotatoRat.Value);
            var h = rat != null ? rat.GetComponent<NetworkHealth>() : null;
            if (h == null || h.IsDead.Value) { PotatoRat.Value = NoRat; return; }
            foreach (var o in LivingRats())
            {
                if (o == h || Vector2.Distance(o.BodyCenter, h.BodyCenter) > 0.9f * Mathf.Max(1f, rat.SizeMul.Value)) continue;
                PotatoRat.Value = o.NetworkObjectId;
                potatoPassAt = Time.time + 1.5f;   // que no vuelva rebotada al instante
                ChaosFxClientRpc(4, o.BodyCenter, 0);
                break;
            }
        }

        private void PotatoBoomServer()
        {
            var rat = FindRat(PotatoRat.Value);
            PotatoRat.Value = NoRat;
            var h = rat != null ? rat.GetComponent<NetworkHealth>() : null;
            if (h == null || h.IsDead.Value) return;
            Vector2 at = h.BodyCenter;
            ServerBlast050(at, 2.4f, 45, 11f);
            ChaosFxClientRpc(5, at, 0);
            chaosExtraTransition += 1.2f;
        }

        // =========================================================
        //  EFECTOS (todos los PCs)
        // =========================================================
        /// <summary>0 = cambiazo · 1 = karma · 2 = bombardeo · 3 = vampira · 4 = pasa la patata · 5 = patata ¡bum!</summary>
        [ClientRpc]
        private void ChaosFxClientRpc(byte kind, Vector2 at, int n)
        {
            switch (kind)
            {
                case 0:
                    Fx.Sparks(at, 12, new Color(0.75f, 0.55f, 1f, 1f), 1.5f, 4f);
                    Sfx.Play(Sfx.Id.Teleport, 0.5f, 0.2f);
                    break;
                case 1:
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.2f, "¡KARMA!", new Color(0.8f, 0.6f, 1f));
                    Sfx.Play(Sfx.Id.Flesh, 0.6f);
                    break;
                case 2:
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 2.5f, n == 2 ? "¡YUNQUE VA!" : n == 1 ? "¡NAPALM VA!" : "¡BOMBAS VAN!", new Color(1f, 0.6f, 0.25f));
                    Sfx.Play(Sfx.Id.Whistle, 0.9f);
                    if (CameraFollow.Instance != null) CameraFollow.Instance.FocusOnImpact(at, 3.2f);
                    break;
                case 3:
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.1f, "+" + n, new Color(1f, 0.35f, 0.45f));
                    if (Fx.GoreOn) Fx.Sparks(at, 8, new Color(0.8f, 0.1f, 0.15f, 1f), 1f, 2.5f);
                    break;
                case 4:
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.2f, "¡QUEMA!", new Color(1f, 0.7f, 0.3f));
                    Sfx.Play(Sfx.Id.Swish, 0.8f);
                    break;
                case 5:
                    Fx.Explosion(at, 2.4f);
                    Sfx.Play(Sfx.Id.BigExplosion);
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.8f, "¡PURÉ DE PATATA!", new Color(1f, 0.75f, 0.3f));
                    if (CameraFollow.Instance != null) { CameraFollow.Instance.Shake(0.5f, 0.6f); CameraFollow.Instance.FocusOnImpact(at, 1.8f); }
                    break;
            }
        }
    }
}
