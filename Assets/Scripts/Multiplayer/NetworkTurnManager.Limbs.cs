using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — PARTES SUELTAS que cualquiera se puede coser. El servidor las crea
    ///  (al arrancarle algo a una rata o al reventar) y todos las mueven con las
    ///  mismas cuentas; al quedarse quietas el servidor manda el sitio exacto.
    ///  Si una rata a la que le falta esa parte se pone encima, se la cose sola:
    ///  ni botón ni turno. La única pega: la que la acaba de perder tiene que
    ///  esperar al turno siguiente (si no, le caería a los pies ya cosida).
    /// </summary>
    public partial class NetworkTurnManager
    {
        private class Limb
        {
            public ushort id;
            public byte kind, color;
            public ulong donor;
            public string name;
            public Vector2 pos, vel;
            public float rot, spin, acc, blink;
            public bool resting;
            public int turn;
            public SpriteRenderer sr, needle;
        }

        private const int MaxLimbs = 24;
        private readonly List<Limb> limbs = new();
        private readonly List<(float at, NetworkHealth h, byte[] kinds, byte[] colors, Vector2 pos)> limbsLater = new();
        private readonly NetworkVariable<bool> limbsNet = new(false);
        private ushort nextLimb = 1;
        private int limbTurn;
        private float nextSewLook;

        /// <summary>¿Se quedan las partes sueltas de verdad? (regla de mutilaciones, igual en todos los PC)</summary>
        public static bool LimbsOn => Instance != null && Instance.IsSpawned && Instance.limbsNet.Value;
        /// <summary>Partes sueltas en el mapa (pruebas).</summary>
        public int LimbCount => limbs.Count;
        public int LimbTurn => limbTurn;
        public int RestingLimbs { get { int n = 0; foreach (var l in limbs) if (l.resting) n++; return n; } }
        /// <summary>(Pruebas) Sitio de la primera parte quieta de ese tipo.</summary>
        public Vector2? TestLimbAt(int kind, ulong notFrom = 0) { foreach (var l in limbs) if (l.kind == kind && l.resting && l.donor != notFrom) return l.pos; return null; }
        /// <summary>(Pruebas) Resumen para comparar entre PC.</summary>
        public string LimbDigest()
        {
            var s = new List<string>();
            foreach (var l in limbs) s.Add($"{l.id}:{l.kind}:{l.color}@{l.pos.x:F1},{l.pos.y:F1}");
            s.Sort(); return string.Join(" ", s);
        }

        /// <summary>(Servidor) Suelta partes de una rata desde <paramref name="at"/>, dentro de <paramref name="delay"/> s.</summary>
        public void DropLimbsServer(NetworkHealth h, byte[] kinds, byte[] colors, Vector2 at, float delay)
        {
            if (!IsServer || !IsSpawned || !MatchRules.EffectiveMutilations) return;
            if (delay > 0f) { limbsLater.Add((Time.time + delay, h, kinds, colors, at)); return; }
            int n = kinds.Length;
            var vel = new Vector2[n]; var ids = new ushort[n];
            for (int i = 0; i < n; i++)
            {
                float side = n == 1 ? (Random.value < 0.5f ? -1f : 1f) : i % 2 == 0 ? -1f : 1f;
                vel[i] = new Vector2(side * Random.Range(1.2f, 2.6f), Random.Range(4f, 6.2f));
                ids[i] = nextLimb++;
            }
            var mv = h != null ? h.GetComponent<NetworkPlayerMovement>() : null;
            LimbsClientRpc(h != null ? h.NetworkObjectId : 0, mv != null ? mv.RatName.Value.ToString() : "", ids, kinds, colors, at, vel);
            while (limbs.Count > MaxLimbs) LimbGoneClientRpc(limbs[0].id, 0, "");
        }

        [ClientRpc]
        private void LimbsClientRpc(ulong donor, string name, ushort[] ids, byte[] kinds, byte[] colors, Vector2 at, Vector2[] vel)
        {
            Sprite[] art = null; float scale = 1f;
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(donor, out var no) && no != null)
            {
                var look = no.GetComponent<RatAppearance>();
                if (look != null) { art = look.LimbSpritesOf(kinds, colors); scale = look.DrawScale; }
            }
            for (int i = 0; i < ids.Length; i++)
                AddLimb(new Limb { id = ids[i], kind = kinds[i], color = colors[i], donor = donor, name = name, pos = at, vel = vel[i], spin = vel[i].x * -130f, turn = limbTurn },
                        art != null ? art[i] : RatAppearance.LimbSprite(kinds[i], colors[i]), scale);
        }

        private void AddLimb(Limb l, Sprite s, float scale)
        {
            var go = new GameObject("ParteSuelta");
            go.transform.localScale = Vector3.one * scale;
            l.sr = go.AddComponent<SpriteRenderer>();
            GameLights.Light(l.sr);
            l.sr.sprite = s; l.sr.sortingOrder = 62;
            go.transform.position = l.pos;
            limbs.Add(l);
        }

        private void DropArt(Limb l)
        {
            if (l.needle != null) Destroy(l.needle.gameObject);
            if (l.sr == null) return;
            var s = l.sr.sprite;
            Destroy(l.sr.gameObject);
            if (s != null) { Destroy(s.texture); Destroy(s); }
        }

        private void LimbsClear() { foreach (var l in limbs) DropArt(l); limbs.Clear(); limbsLater.Clear(); }

        private void LimbsUpdate()
        {
            using var perfScope = PerfProbe.Time("cada fotograma: partes sueltas");
            if (IsServer)
            {
                if (limbsNet.Value != MatchRules.EffectiveMutilations) limbsNet.Value = MatchRules.EffectiveMutilations;
                for (int i = limbsLater.Count - 1; i >= 0; i--)
                {
                    if (Time.time < limbsLater[i].at) continue;
                    var p = limbsLater[i]; limbsLater.RemoveAt(i);
                    DropLimbsServer(p.h, p.kinds, p.colors, p.pos, 0f);
                }
            }
            if (limbs.Count == 0) return;
            float? sea = BodyParts.WaterLevel();
            for (int i = limbs.Count - 1; i >= 0; i--)
            {
                var l = limbs[i];
                l.acc = Mathf.Min(l.acc + Time.deltaTime, 0.25f);
                while (l.acc >= 1f / 60f) { l.acc -= 1f / 60f; StepLimb(l); }
                l.sr.transform.SetPositionAndRotation(l.pos, Quaternion.Euler(0f, 0f, l.rot));
                if (IsServer && (l.pos.y < -200f || sea.HasValue && l.pos.y < sea.Value)) { Debug.Log($"[Partes] la {l.id} (tipo {l.kind}) se hunde en {l.pos} · mar {sea}"); LimbGoneClientRpc(l.id, 0, ""); }
            }
            if (IsServer && Time.time >= nextSewLook) { nextSewLook = Time.time + 0.1f; SewLookServer(); }
            NeedlesUpdate();
        }

        private void StepLimb(Limb l)
        {
            const float dt = 1f / 60f, r = 0.09f;
            if (l.resting)
            {
                if (DestructibleTerrain.IsSolidAtWorld(l.pos + Vector2.down * (r + 0.09f))) return;
                l.resting = false;   // le han volado el suelo
            }
            l.vel.y -= 11f * dt;
            Vector2 prev = l.pos;
            l.pos += l.vel * dt; l.rot += l.spin * dt;
            Vector2 probe = l.pos + (l.vel.sqrMagnitude > 0.01f ? l.vel.normalized : Vector2.down) * r;
            if (!DestructibleTerrain.IsSolidAtWorld(probe)) return;
            l.pos = prev;
            bool floor = DestructibleTerrain.IsSolidAtWorld(prev + Vector2.down * (r + 0.09f));
            float speed = l.vel.magnitude;
            if (floor && speed < 2.4f)
            {
                l.vel = Vector2.zero; l.spin = 0f; l.resting = true;
                if (l.kind != 2) l.rot = Mathf.Round(l.rot / 90f) * 90f;   // tumbada, que se vea bien qué es
                if (IsServer) LimbRestClientRpc(l.id, l.pos, l.rot);
                return;
            }
            if (speed > 2.5f) { Sfx.Plop(speed); if (Fx.GoreOn) DestructibleTerrain.StainAtWorld(probe, new Color32(120, 10, 12, 255), 1, 0.8f); }
            l.vel = floor ? new Vector2(l.vel.x * 0.55f, Mathf.Abs(l.vel.y) * 0.32f) : new Vector2(-l.vel.x * 0.4f, l.vel.y * 0.6f);
            l.spin *= -0.5f;
        }

        [ClientRpc]
        private void LimbRestClientRpc(ushort id, Vector2 at, float rot)
        {
            if (IsServer) return;
            var l = limbs.Find(x => x.id == id);
            if (l != null) { l.pos = at; l.rot = rot; l.vel = Vector2.zero; l.spin = 0f; l.resting = true; }
        }

        /// <summary>Una explosión cerca: vuelven a salir por los aires (en todos los PC a la vez, con las mismas cuentas).</summary>
        public static void BlastLimbs(Vector2 at, float radius)
        {
            if (Instance == null) return;
            foreach (var l in Instance.limbs)
            {
                Vector2 d = l.pos - at; float dist = d.magnitude;
                if (dist > radius) continue;
                Vector2 dir = ((dist > 0.01f ? d / dist : Vector2.up) + Vector2.up * 0.8f).normalized;
                l.vel += dir * Mathf.Lerp(3f, 9f, 1f - dist / radius);
                l.spin = d.x > 0f ? -500f : 500f; l.resting = false;
            }
        }

        // ==============================================================
        //  COSERSE
        // ==============================================================
        private void SewLookServer()
        {
            bool any = false;
            foreach (var l in limbs) any |= l.resting;
            if (!any) return;
            foreach (var h in new List<NetworkHealth>(LivingRats()))
            {
                if (h.Injuries.Value == 0) continue;
                Vector2 b = h.BodyCenter; float feet = h.FeetY;
                foreach (var l in limbs)
                {
                    if (!l.resting || !h.Misses(l.kind) || l.donor == h.NetworkObjectId && l.turn == limbTurn) continue;
                    if (Mathf.Abs(l.pos.x - b.x) > 0.42f || l.pos.y < feet - 0.35f || l.pos.y > b.y + 0.35f) continue;
                    if (!h.SewServer(l.kind, l.color)) continue;
                    var mv = h.GetComponent<NetworkPlayerMovement>();
                    string who = mv != null ? mv.RatName.Value.ToString() : "";
                    bool own = l.donor == h.NetworkObjectId;
                    if (mv != null && !mv.IsTestDummy && who != "")
                    {
                        string fmt = l.kind switch
                        {
                            0 => own ? "¡{0} recupera su pata!" : "¡{0} se cose la pata de {1}!", 1 => own ? "¡{0} recupera su brazo!" : "¡{0} se cose el brazo de {1}!",
                            2 => own ? "¡{0} recupera su ojo!" : "¡{0} se cose el ojo de {1}!", _ => own ? "¡{0} recupera su cola!" : "¡{0} se cose la cola de {1}!",
                        };
                        AnnounceServer(own ? Ratms.UI.Loc.Pack(fmt, who) : Ratms.UI.Loc.Pack(fmt, who, string.IsNullOrEmpty(l.name) ? "otra rata" : l.name), new Color(0.75f, 1f, 0.6f));
                    }
                    LimbGoneClientRpc(l.id, h.NetworkObjectId, own ? "own" : "");
                    break;   // la lista ha cambiado: el resto, en la próxima mirada
                }
            }
        }

        private static readonly string[] SewQuips =
        {
            "Me queda un poco grande", "Ni se nota", "Huele a otra", "¡Como nueva!", "¿Y si la devuelvo?", "Dos por el precio de una", "Creo que va al revés", "Todavía se mueve sola",
        };
        private static readonly string[] OwnQuips = { "¡Ven con mamá!", "Te echaba de menos", "¡Como nueva!", "Un poco de hilo y listo" };

        /// <summary>Una parte desaparece: cosida a la rata <paramref name="rat"/>, o hundida (0).</summary>
        [ClientRpc]
        private void LimbGoneClientRpc(ushort id, ulong rat, string own)
        {
            int i = limbs.FindIndex(x => x.id == id);
            if (i < 0) return;
            var l = limbs[i]; limbs.RemoveAt(i);
            DropArt(l);
            if (rat == 0) { if (BodyParts.WaterLevel() is float s && l.pos.y < s + 0.3f) Fx.Splash(new Vector2(l.pos.x, s)); return; }
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(rat, out var no) || no == null) return;
            var h = no.GetComponent<NetworkHealth>();
            if (h == null) return;
            Vector2 b = h.BodyCenter;
            Fx.Blood(b, Vector2.up, 12f);
            Fx.Sparks(b, 8, new Color(1f, 0.95f, 0.8f), 1f, 3f);
            Sfx.PlayPitched(Sfx.Id.Squelch, 0.8f, 1.3f); Sfx.Play(Sfx.Id.Equip, 0.8f);
            RatVoice.Say(h, RatVoice.Kind.Ouch);
            var q = own == "own" ? OwnQuips : SewQuips;
            WorldDamagePopup.SpawnImpact(b + Vector2.up * 1.05f, q[(l.id + (int)(rat % 7)) % q.Length], new Color(0.8f, 1f, 0.65f));
        }

        /// <summary>Una aguja flota sobre lo que MI rata se puede coser.</summary>
        private void NeedlesUpdate()
        {
            var rat = CurrentRat;
            var h = rat != null && rat.IsOwner && !rat.IsTestDummy ? rat.GetComponent<NetworkHealth>() : null;
            foreach (var l in limbs)
            {
                bool show = h != null && !h.IsDead.Value && l.resting && h.Misses(l.kind) && !(l.donor == h.NetworkObjectId && l.turn == limbTurn);
                if (show && l.needle == null)
                {
                    var go = new GameObject("Aguja");
                    l.needle = go.AddComponent<SpriteRenderer>();
                    l.needle.sprite = RatAppearance.NeedleIcon(); l.needle.sortingOrder = 90;
                }
                if (l.needle == null) continue;
                if (l.needle.gameObject.activeSelf != show) l.needle.gameObject.SetActive(show);
                if (show) l.needle.transform.position = l.pos + new Vector2(0f, 0.5f + Mathf.Abs(Mathf.Sin(Time.time * 3.2f)) * 0.14f);
            }
        }

        // ==============================================================
        //  TURNO NUEVO · QUIEN LLEGA TARDE
        // ==============================================================
        private void LimbsTurnBegin() => LimbTurnClientRpc(limbTurn + 1);
        [ClientRpc] private void LimbTurnClientRpc(int turn) => limbTurn = turn;

        /// <summary>(Servidor) Manda todas las partes a quien acaba de entrar.</summary>
        private void SendLimbsServer(ClientRpcParams to)
        {
            int n = limbs.Count;
            var ids = new ushort[n]; var kinds = new byte[n]; var colors = new byte[n]; var pos = new Vector2[n]; var rot = new float[n]; var donors = new ulong[n];
            for (int i = 0; i < n; i++) { var l = limbs[i]; ids[i] = l.id; kinds[i] = l.kind; colors[i] = l.color; pos[i] = l.pos; rot[i] = l.rot; donors[i] = l.donor; }
            LimbCopyClientRpc(limbTurn, ids, kinds, colors, pos, rot, donors, to);
        }

        [ClientRpc]
        private void LimbCopyClientRpc(int turn, ushort[] ids, byte[] kinds, byte[] colors, Vector2[] pos, float[] rot, ulong[] donors, ClientRpcParams to = default)
        {
            if (IsServer) return;
            LimbsClear();
            limbTurn = turn;
            for (int i = 0; i < ids.Length; i++)
                AddLimb(new Limb { id = ids[i], kind = kinds[i], color = colors[i], donor = donors[i], pos = pos[i], rot = rot[i], turn = turn - 1, resting = true }, RatAppearance.LimbSprite(kinds[i], colors[i]), 1f);
        }
    }
}
