using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>1.0 — Lo que la aspiradora y la caña hacen con las cajas y las partes sueltas (en todos los PC con las mismas cuentas).</summary>
    public partial class NetworkTurnManager
    {
        private readonly HashSet<ushort> swallowed = new();

        private static bool InFront(Vector2 o, Vector2 dir, Vector2 p, float range) { Vector2 d = p - o; float m = d.magnitude; return m < range && (m < 0.5f || Vector2.Dot(d / m, dir) > 0.75f); }

        public int LimbsIn(Vector2 o, Vector2 dir, float range) { int n = 0; foreach (var l in limbs) if (InFront(o, dir, l.pos, range)) n++; return n; }

        /// <summary>(Todos) Las partes de delante van hacia la boquilla; las que llegan, dentro.</summary>
        public void SuckLimbs(Vector2 o, Vector2 dir, float range)
        {
            foreach (var l in limbs)
            {
                if (swallowed.Contains(l.id)) { l.pos = o; l.vel = Vector2.zero; continue; }
                if (!InFront(o, dir, l.pos, range)) continue;
                Vector2 d = o - l.pos;
                if (d.magnitude < 0.6f) { swallowed.Add(l.id); if (l.sr != null) l.sr.enabled = false; Sfx.Play(Sfx.Id.Squelch, 0.5f, 0.2f); continue; }
                l.resting = false; l.vel = d.normalized * 7f + Vector2.up * 0.9f; l.spin = d.x > 0f ? -420f : 420f;
            }
        }

        /// <summary>(Todos) Y fuera otra vez.</summary>
        public void SpitLimbs(Vector2 o, Vector2 dir)
        {
            foreach (var l in limbs)
            {
                if (!swallowed.Contains(l.id)) continue;
                float a = ((l.id * 37) % 25 - 12) * Mathf.Deg2Rad;   // igual en todos los PC
                l.pos = o + dir * 0.4f; l.vel = new Vector2(dir.x * Mathf.Cos(a) - dir.y * Mathf.Sin(a), dir.x * Mathf.Sin(a) + dir.y * Mathf.Cos(a)) * (9f + l.id % 4) + Vector2.up * 1.5f;
                l.spin = 700f; l.resting = false; if (l.sr != null) l.sr.enabled = true;
            }
            swallowed.Clear();
        }

        // ------------------------------------------------------------ caña
        /// <summary>(Servidor) ¿Hay una caja (2) o una parte suelta (3) en la línea?</summary>
        public bool HookableNear(Vector2 o, Vector2 dir, float reach, float range, out byte kind, out ulong id, out Vector2 at)
        {
            kind = 0; id = 0; at = default; float best = float.MaxValue;
            foreach (var it in items.Values) if (!it.gone && it.kind != ItemKind.Barrel) Try(2, (ulong)it.id, it.pos + Vector2.up * 0.2f, 0.6f, ref kind, ref id, ref at, ref best, o, dir, Clear(o, it.pos + Vector2.up * 0.2f) ? range : reach);
            foreach (var l in limbs) Try(3, l.id, l.pos, 0.5f, ref kind, ref id, ref at, ref best, o, dir, Clear(o, l.pos + Vector2.up * 0.1f) ? range : reach);
            return kind != 0;
        }

        /// <summary>¿Se ve desde la caña? Lo que está posado en el suelo se engancha aunque el hilo, recto, roce la tierra antes.</summary>
        private static bool Clear(Vector2 o, Vector2 p)
        {
            float d = Vector2.Distance(o, p);
            for (float t = 0.5f; t < d - 0.5f; t += 0.2f) if (Ratms.World.DestructibleTerrain.IsSolidAtWorld(Vector2.Lerp(o, p, t / d) + Vector2.up * 0.15f)) return false;
            return true;
        }

        private static void Try(byte k, ulong i, Vector2 p, float wide, ref byte kind, ref ulong id, ref Vector2 at, ref float best, Vector2 o, Vector2 dir, float reach)
        {
            Vector2 d = p - o; float along = Vector2.Dot(d, dir);
            if (along < 0.7f || along > reach + 0.6f || along > best || (d - dir * along).magnitude > wide) return;
            best = along; kind = k; id = i; at = p;
        }

        /// <summary>SOLO PRUEBAS: la caja más cercana, medida desde la caña (a lo largo y de lado).</summary>
        public string TestNearestItem(Vector2 o, Vector2 dir)
        {
            string s = "sin cajas"; float best = float.MaxValue;
            foreach (var it in items.Values) { Vector2 d = it.pos + Vector2.up * 0.2f - o; if (it.gone || d.magnitude > best) continue; best = d.magnitude; float a = Vector2.Dot(d, dir); s = $"{it.kind} a {a:0.0} y {(d - dir * a).magnitude:0.0} de lado"; }
            return s;
        }

        /// <summary>(Todos) Dónde va ahora lo enganchado.</summary>
        public Vector2? HookedAt(byte kind, ulong id)
        {
            if (kind == 1) return NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) && no != null && no.TryGetComponent<NetworkHealth>(out var h) ? h.BodyCenter : null;
            if (kind == 2) return items.TryGetValue((int)id, out var it) && !it.gone ? it.pos + Vector2.up * 0.2f : null;
            var l = limbs.Find(x => x.id == id); return l != null ? l.pos : null;
        }

        public void PullItemServer(int id, Vector2 to, float seconds) => PullItemClientRpc(id, to, seconds);
        public void PullLimbServer(ushort id, Vector2 to, float seconds) => PullLimbClientRpc(id, to, seconds);

        [ClientRpc] private void PullItemClientRpc(int id, Vector2 to, float seconds) { if (items.TryGetValue(id, out var it)) StartCoroutine(PullItem(it, to, seconds)); }
        private System.Collections.IEnumerator PullItem(Item it, Vector2 to, float seconds)
        {
            Vector2 from = it.pos; if (it.chute != null) Destroy(it.chute);
            for (float t = 0f; t < seconds && !it.gone; t += Time.deltaTime) { it.pos = NetworkPlayerMovement.CarryAt(from, to, 0.9f, t / seconds); it.fall = 0f; yield return null; }
            if (!it.gone) it.pos = to;
        }

        [ClientRpc] private void PullLimbClientRpc(ushort id, Vector2 to, float seconds) { var l = limbs.Find(x => x.id == id); if (l != null) StartCoroutine(PullLimb(l, to, seconds)); }
        private System.Collections.IEnumerator PullLimb(Limb l, Vector2 to, float seconds)
        {
            Vector2 from = l.pos; l.resting = false;
            for (float t = 0f; t < seconds && l.sr != null; t += Time.deltaTime) { l.pos = NetworkPlayerMovement.CarryAt(from, to, 0.8f, t / seconds); l.vel = Vector2.zero; yield return null; }
            l.vel = new Vector2(0f, 1f); l.spin = 200f;
        }
    }
}
