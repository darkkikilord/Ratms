using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — Parte del TurnManager para la MACRO ACTUALIZACIÓN: lo que pasa al
    ///  acabar o empezar cada turno (pegamento que se seca, lapas que revientan
    ///  cuando quieren...), las CORREAS del desatascador y las explosiones
    ///  "sueltas" que no son de ningún proyectil. Todo lo decide el servidor.
    /// </summary>
    public partial class NetworkTurnManager
    {
        // ==============================================================
        //  CORREAS (desatascador)
        // ==============================================================
        public const ulong NoRat = ulong.MaxValue;

        /// <summary>Una correa: cada extremo es una rata (id) o un punto del terreno (ancla).</summary>
        public struct LeashData : INetworkSerializable, System.IEquatable<LeashData>
        {
            public ulong ratA, ratB;
            public Vector2 anchorA, anchorB;
            public float length;

            public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
            {
                s.SerializeValue(ref ratA); s.SerializeValue(ref ratB);
                s.SerializeValue(ref anchorA); s.SerializeValue(ref anchorB);
                s.SerializeValue(ref length);
            }

            public bool Equals(LeashData o) => ratA == o.ratA && ratB == o.ratB && anchorA == o.anchorA && anchorB == o.anchorB && length == o.length;
        }

        /// <summary>Correas puestas (las ven y respetan todos).</summary>
        public NetworkList<LeashData> Leashes;

        partial void FunAwake() => Leashes = new NetworkList<LeashData>();

        /// <summary>Dónde está un extremo de la correa ahora mismo (null si la rata ya no está).</summary>
        public Vector2? LeashEnd(LeashData l, bool endA)
        {
            ulong id = endA ? l.ratA : l.ratB;
            if (id == NoRat) return endA ? l.anchorA : l.anchorB;
            var r = FindRat(id);
            var h = r != null ? r.GetComponent<NetworkHealth>() : null;
            return h != null && !h.IsDead.Value ? h.BodyCenter : (Vector2?)null;
        }

        /// <summary>(Servidor) Ata dos extremos con una correa corta.</summary>
        public void AddLeashServer(ulong ratA, Vector2 anchorA, ulong ratB, Vector2 anchorB, float length = 1.6f)
        {
            if (!IsServer || (ratA == NoRat && ratB == NoRat) || ratA == ratB) return;
            Leashes.Add(new LeashData { ratA = ratA, ratB = ratB, anchorA = anchorA, anchorB = anchorB, length = length });
        }

        private float nextLeashCheck;

        /// <summary>(Servidor) Se rompe si muere una rata o si le vuelan el ancla.</summary>
        private void LeashServerUpdate()
        {
            if (Time.time < nextLeashCheck || Leashes == null) return;
            nextLeashCheck = Time.time + 0.25f;
            for (int i = Leashes.Count - 1; i >= 0; i--)
            {
                var l = Leashes[i];
                Vector2? a = LeashEnd(l, true), b = LeashEnd(l, false);
                bool broken = !a.HasValue || !b.HasValue;
                if (!broken && l.ratA == NoRat && !AnchorHolds(l.anchorA)) broken = true;
                if (!broken && l.ratB == NoRat && !AnchorHolds(l.anchorB)) broken = true;
                if (!broken && Vector2.Distance(a.Value, b.Value) > 30f) broken = true;   // se ha estirado demasiado
                if (!broken) continue;
                Vector2 at = a ?? b ?? Vector2.zero;
                Leashes.RemoveAt(i);
                LeashBrokeClientRpc(at);
            }
        }

        /// <summary>¿Sigue habiendo tierra donde se pegó la ventosa?</summary>
        private static bool AnchorHolds(Vector2 p)
        {
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI / 4f;
                if (Ratms.World.DestructibleTerrain.IsSolidAtWorld(p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.14f)) return true;
            }
            return Ratms.World.DestructibleTerrain.IsSolidAtWorld(p);
        }

        [ClientRpc]
        private void LeashBrokeClientRpc(Vector2 at)
        {
            Sfx.Play(Sfx.Id.Twang, 1f, 0.1f);
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.8f, "¡SE ROMPE LA CORREA!", new Color(0.9f, 0.75f, 0.5f));
        }

        // ---- Dibujo de las correas (todos) ----
        private readonly List<LineRenderer> leashLines = new();
        private readonly List<SpriteRenderer> leashCups = new();

        private void DrawLeashes()
        {
            int n = Leashes != null ? Leashes.Count : 0;
            while (leashLines.Count < n)
            {
                var go = new GameObject("Correa");
                var lr = go.AddComponent<LineRenderer>();
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.startWidth = lr.endWidth = 0.06f;
                lr.startColor = lr.endColor = new Color(0.55f, 0.38f, 0.22f, 1f);
                lr.positionCount = 12;
                lr.sortingOrder = 63;
                leashLines.Add(lr);
                for (int k = 0; k < 2; k++)
                {
                    var cg = new GameObject("Ventosa");
                    var sr = cg.AddComponent<SpriteRenderer>();
                    sr.sprite = WeaponArt.PlungerCup();
                    sr.sortingOrder = 64;
                    leashCups.Add(sr);
                }
            }
            for (int i = 0; i < leashLines.Count; i++)
            {
                bool on = i < n;
                var lr = leashLines[i];
                Vector2? a = null, b = null;
                if (on) { a = LeashEnd(Leashes[i], true); b = LeashEnd(Leashes[i], false); }
                on = on && a.HasValue && b.HasValue;
                lr.enabled = on;
                leashCups[i * 2].enabled = on;
                leashCups[i * 2 + 1].enabled = on;
                if (!on) continue;
                // Cuelga un poco (más cuanto más floja)
                float dist = Vector2.Distance(a.Value, b.Value);
                float sag = Mathf.Max(0f, Leashes[i].length - dist) * 0.5f + 0.1f;
                for (int k = 0; k < 12; k++)
                {
                    float t = k / 11f;
                    Vector2 p = Vector2.Lerp(a.Value, b.Value, t) + Vector2.down * sag * 4f * t * (1f - t);
                    lr.SetPosition(k, new Vector3(p.x, p.y, 0f));
                }
                PlaceCup(leashCups[i * 2], a.Value, b.Value);
                PlaceCup(leashCups[i * 2 + 1], b.Value, a.Value);
            }
        }

        private static void PlaceCup(SpriteRenderer sr, Vector2 at, Vector2 toward)
        {
            sr.transform.position = new Vector3(at.x, at.y, 0f);
            Vector2 d = toward - at;
            sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
        }

        // ==============================================================
        //  LAPA
        // ==============================================================
        private readonly Dictionary<ulong, int> limpetTurns = new();
        private readonly Dictionary<ulong, float> limpetPassCooldown = new();
        private float nextLimpetCheck;

        /// <summary>(Servidor) Le pega una lapa que explotará dentro de <paramref name="turns"/> turnos (lo pone en su pantalla).</summary>
        public void AttachLimpetServer(NetworkPlayerMovement rat, int turns)
        {
            if (!IsServer || rat == null) return;
            rat.HasLimpet.Value = true;
            limpetTurns[rat.NetworkObjectId] = Mathf.Max(1, turns); rat.LimpetTurns.Value = (byte)Mathf.Max(1, turns);
            limpetPassCooldown[rat.NetworkObjectId] = Time.time + 1.2f;
            var h = rat.GetComponent<NetworkHealth>();
            LimpetFxClientRpc(h != null ? h.BodyCenter : (Vector2)rat.transform.position, 0);
        }

        /// <summary>(Servidor) Al acabar cada turno: las lapas cuentan y alguna revienta.</summary>
        partial void LimpetOnTurnEnd()
        {
            var ids = new List<ulong>(limpetTurns.Keys);
            foreach (var id in ids)
            {
                int left = limpetTurns[id] - 1;
                var rat = FindRat(id);
                if (left > 0) { limpetTurns[id] = left; if (rat != null) rat.LimpetTurns.Value = (byte)left; continue; }   // 0.99.24: a la vista
                limpetTurns.Remove(id);
                if (rat == null) continue;
                rat.HasLimpet.Value = false;
                var h = rat.GetComponent<NetworkHealth>();
                if (h != null) LimpetBoom(h.BodyCenter);
            }
            NetworkGadget.LimpetTurnTickServer();
        }

        /// <summary>(Servidor) Pasar la lapa tocando a otra rata; y si el que la lleva muere, revienta.</summary>
        private void LimpetServerUpdate()
        {
            if (limpetTurns.Count == 0 || Time.time < nextLimpetCheck) return;
            nextLimpetCheck = Time.time + 0.15f;
            var ids = new List<ulong>(limpetTurns.Keys);
            foreach (var id in ids)
            {
                var rat = FindRat(id);
                var h = rat != null ? rat.GetComponent<NetworkHealth>() : null;
                if (rat == null || h == null) { limpetTurns.Remove(id); continue; }
                if (h.IsDead.Value)
                {
                    limpetTurns.Remove(id);
                    rat.HasLimpet.Value = false;
                    LimpetBoom(h.BodyCenter);
                    continue;
                }
                if (limpetPassCooldown.TryGetValue(id, out float cd) && Time.time < cd) continue;
                foreach (var other in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
                {
                    if (other == null || other == rat || !other.IsSpawned || other.HasLimpet.Value) continue;
                    var oh = other.GetComponent<NetworkHealth>();
                    if (oh == null || oh.IsDead.Value || !Touching(h, oh)) continue;
                    // ¡Te la paso!
                    int left = limpetTurns[id];
                    limpetTurns.Remove(id);
                    rat.HasLimpet.Value = false;
                    other.HasLimpet.Value = true; other.LimpetTurns.Value = (byte)left;
                    limpetTurns[other.NetworkObjectId] = left;
                    limpetPassCooldown[other.NetworkObjectId] = Time.time + 1.5f;
                    LimpetFxClientRpc(oh.BodyCenter, 1);
                    break;
                }
            }
        }

        /// <summary>¿Se tocan? Por el borde de los cuerpos: con los anchos del creador, los centros nunca se juntaban.</summary>
        private static bool Touching(NetworkHealth a, NetworkHealth b)
        {
            if (Vector2.Distance(a.BodyCenter, b.BodyCenter) < 0.85f) return true;
            if (!a.TryGetComponent<Collider2D>(out var ca) || !b.TryGetComponent<Collider2D>(out var cb) || !ca.enabled || !cb.enabled) return false;
            var d = ca.Distance(cb);
            return d.isValid && d.distance < 0.12f;
        }

        /// <summary>SOLO PRUEBAS: que a la lapa le queden tantos turnos (si no, revienta al azar).</summary>
        public void TestLimpetTurns(NetworkPlayerMovement rat, int turns) { if (IsServer && limpetTurns.ContainsKey(rat.NetworkObjectId)) { limpetTurns[rat.NetworkObjectId] = turns; rat.LimpetTurns.Value = (byte)turns; } }

        private void LimpetBoom(Vector2 at)
        {
            ServerBlast050(at, 2.6f, 55, Push.Limpet);
            LimpetFxClientRpc(at, 2);
        }

        /// <summary>0 = se pega · 1 = ¡te la paso! · 2 = ¡bum!</summary>
        [ClientRpc]
        private void LimpetFxClientRpc(Vector2 at, byte kind)
        {
            switch (kind)
            {
                case 0: Sfx.Play(Sfx.Id.Beep, 0.7f); WorldDamagePopup.SpawnImpact(at + Vector2.up * 1f, "¡LAPA PEGADA!", new Color(1f, 0.5f, 0.4f)); break;
                case 1: Sfx.Play(Sfx.Id.Swish, 0.8f); WorldDamagePopup.SpawnImpact(at + Vector2.up * 1f, "¡TE LA PASO!", new Color(1f, 0.8f, 0.4f)); break;
                case 2:
                    Fx.Explosion(at, 2.6f);
                    Sfx.Play(Sfx.Id.BigExplosion, 1f);
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.6f, "¡LAPAZO!", new Color(1f, 0.4f, 0.2f));
                    if (CameraFollow.Instance != null) { CameraFollow.Instance.Shake(0.6f, 0.7f); CameraFollow.Instance.FocusOnImpact(at, 2f); }
                    break;
            }
        }

        /// <summary>(Servidor) Explosión que no sale de ningún proyectil (lapa, caja misteriosa...).</summary>
        public void ServerBlast050(Vector2 at, float radius, int maxDamage, float knockback)
        {
            if (!IsServer) return;
            radius = Chaos.BlastRadius(radius);   // 0.84: modo Caos
            var done = new HashSet<NetworkHealth>();
            foreach (var col in Physics2D.OverlapCircleAll(at, radius))
            {
                var nh = col != null ? col.GetComponentInParent<NetworkHealth>() : null;
                if (nh == null || nh.IsDead.Value || !done.Add(nh)) continue;
                float k = Mathf.Clamp01(1f - nh.BlastDistance(at) / radius);
                if (k <= 0f) continue;
                nh.ApplyDamageServer(Mathf.CeilToInt(maxDamage * k), nh.BodyCenter, DamageType.Explosion, at);
                nh.ApplyKnockbackClientRpc(Push.From(at, nh.BodyCenter, knockback, k), 0.5f);
            }
            NetworkDestructibleTerrain.Instance?.ServerCarveAt(at, radius);
        }

        // ==============================================================
        //  TURNOS
        // ==============================================================
        partial void FunOnTurnEnd(ulong ratId)
        {
            // Pegamento: dura el PRÓXIMO turno de la rata pegada; al acabarlo, se seca y se despega.
            var rat = FindRat(ratId);
            if (rat != null && rat.Glued.Value) rat.UnglueServer(false);
            if (rat != null) rat.UnpinServer();   // 0.99.22
            LimpetOnTurnEnd();
            WeatherTurnEnd();   // 0.50: lluvia ácida
            TerrainTurnEnd();   // 0.50: mareas y géiseres
            PoolsTurnEnd();     // 0.99.3: con lluvia sube el mar
            RadiationTurnEnd();   // 0.99.6: MOAB
            CavesTurnEnd();     // 0.51: las cuevas se derrumban
        }

        partial void FunOnTurnBegin() { }

        partial void FunUpdate()
        {
            if (IsServer && IsSpawned)
            {
                LeashServerUpdate();
                LimpetServerUpdate();
                WeatherServerUpdate();   // 0.50: granizo y tornado
                TerrainServerUpdate();   // 0.50: lava y arenas movedizas
                PoolsServerUpdate();     // 0.99.3: lluvia que encharca y ahogos
                ChaosServerUpdate();     // 0.84: modo Caos
            }
            if (IsSpawned) { LimbsUpdate(); PoolsClientUpdate(); DrawLeashes(); TerrainAmbience.Ensure(); }
        }

        partial void LimpetOnTurnEnd();

        /// <summary>SOLO PRUEBAS: como si acabara un turno (para las lapas).</summary>
        public void TestLimpetTurnEnd() => LimpetOnTurnEnd();

        public override void OnDestroy()
        {
            foreach (var l in leashLines) if (l != null) Destroy(l.gameObject);
            foreach (var c in leashCups) if (c != null) Destroy(c.gameObject);
            LimbsClear();   // 1.0
            base.OnDestroy();
        }
    }
}
