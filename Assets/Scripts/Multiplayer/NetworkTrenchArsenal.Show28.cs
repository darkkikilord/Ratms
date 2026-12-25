using System.Collections;
using System.Collections.Generic;
using Ratms.UI;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.28 — El terremoto es una onda que recorre la tierra, la balanza se ve, la ruleta se hace de rogar, el empujón
    ///  da calambre, la bola de fuego coge aire, el soplete deja el túnel al rojo y el muelle es un muelle. El daño, el de siempre.
    /// </summary>
    public partial class NetworkTrenchArsenal
    {
        public const float ScalesWait = 2.3f, RouletteWait = 3.1f, ZapSeconds = 1f, BreathSeconds = 0.55f, SpringWait = 0.3f, QuakeSpeed = 13f;
        /// <summary>Pruebas.</summary>
        public static int Zaps, Breaths, Springs;

        // ================================================================= el terremoto
        private IEnumerator QuakeRoutine(Vector2 from)
        {
            var list = new List<NetworkHealth>(); float far = 1f;
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.Health != null && m.Health.IsSpawned && !m.Health.IsDead.Value) { list.Add(m.Health); far = Mathf.Max(far, Mathf.Abs(m.Health.BodyCenter.x - from.x)); }
            float speed = Mathf.Max(QuakeSpeed, far / 2.4f), t0 = Time.time; QuakeClientRpc(from, speed);
            while (list.Count > 0 && Time.time - t0 < 4f)
            {
                float reach = (Time.time - t0) * speed;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var h = list[i]; if (h == null || !h.IsSpawned || h.IsDead.Value) { list.RemoveAt(i); continue; }
                    if (Mathf.Abs(h.BodyCenter.x - from.x) > reach) continue;
                    list.RemoveAt(i); h.ApplyDamageServer(8, h.BodyCenter, DamageType.Generic); h.ApplyKnockbackClientRpc(new Vector2(Random.Range(-5f, 5f), Random.Range(3f, 6f)), 0.6f);
                }
                yield return null;
            }
        }
        [ClientRpc] private void QuakeClientRpc(Vector2 from, float speed) { QuakeShow.Begin(from, speed); QuakeShout(from); }
        private static void QuakeShout(Vector2 at) { Sfx.Play(Sfx.Id.Thunder, 0.8f, 0.05f); Sfx.Play(Sfx.Id.Rumble, 1f, 0f); WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.2f, "¡TERREMOTO!", new Color(1f, 0.55f, 0.3f)); }

        // ================================================================= la balanza
        private static List<NetworkHealth> Living()
        {
            var all = new List<NetworkHealth>(); foreach (var h in FindObjectsByType<NetworkHealth>(FindObjectsSortMode.None)) if (h != null && h.IsSpawned && !h.IsDead.Value) all.Add(h); return all;
        }
        private static int Average(List<NetworkHealth> all) { int sum = 0; foreach (var h in all) sum += h.CurrentHealth.Value; return Mathf.Max(1, Mathf.RoundToInt(sum / (float)Mathf.Max(1, all.Count))); }

        private IEnumerator ScalesRoutine(Vector2 body)
        {
            var all = Living(); if (all.Count == 0) yield break; int avg = Average(all); var ids = new ulong[all.Count]; var diff = new short[all.Count];
            for (int i = 0; i < all.Count; i++) { ids[i] = all[i].NetworkObjectId; diff[i] = (short)Mathf.Clamp(all[i].CurrentHealth.Value - avg, -30000, 30000); }
            ScalesClientRpc(body, ids, diff); yield return new WaitForSeconds(ScalesWait);
            all = Living(); if (all.Count == 0) yield break; avg = Average(all);   // por si en ese rato ha cambiado algo
            foreach (var h in all)
            {
                int d = avg - h.CurrentHealth.Value;
                if (d > 0) h.HealServer(d, 0); else if (d < 0) h.ApplyDamageServer(-d, h.BodyCenter, DamageType.Generic);
            }
        }
        [ClientRpc] private void ScalesClientRpc(Vector2 body, ulong[] ids, short[] diff) => ScalesShow.Begin(body, ids, diff);

        // ================================================================= la ruleta
        [ClientRpc] private void RouletteClientRpc(bool self) => RouletteShow.Begin(transform, self, RouletteWait);

        // ================================================================= el empujón
        private IEnumerator ProdRoutine(Vector2 dir, Vector2 body, float melee)
        {
            Vector2 center = body + new Vector2(dir.x >= 0f ? 0.55f : -0.55f, 0f); var hit = new List<NetworkHealth>();
            foreach (var c in Physics2D.OverlapCircleAll(center, 0.6f)) { var nh = c != null ? c.GetComponentInParent<NetworkHealth>() : null; if (nh != null && nh != ownHealth && !nh.IsDead.Value && !hit.Contains(nh)) hit.Add(nh); }
            var tm = NetworkTurnManager.Instance; tm?.ServerShock(center); tm?.ServerSpark(center, 0.3f);   // 0.99.21
            var ids = new ulong[hit.Count]; for (int i = 0; i < ids.Length; i++) ids[i] = hit[i].NetworkObjectId;
            ZapClientRpc(center, ids); if (hit.Count == 0) yield break;
            foreach (var h in hit) if (h.TryGetComponent<NetworkPlayerMovement>(out var m)) m.RootClientRpc(ZapSeconds);
            yield return new WaitForSeconds(ZapSeconds);
            foreach (var h in hit)
            {
                if (h == null || !h.IsSpawned || h.IsDead.Value) continue; float side = Mathf.Sign(h.BodyCenter.x - body.x);
                h.ApplyDamageServer(Mathf.Max(1, Mathf.RoundToInt(3 * melee)), h.BodyCenter, DamageType.Melee, body, DamageCause.Picana); h.ApplyKnockbackClientRpc(new Vector2(side * 8f, 2.5f), 0.5f);
            }
            movement?.ShortenEndTurnClientRpc(2f);
        }
        [ClientRpc]
        private void ZapClientRpc(Vector2 at, ulong[] ids)
        {
            Sfx.Play(Sfx.Id.Swish, 0.9f); Fx.Sparks(at, 5, new Color(0.7f, 0.9f, 1f, 1f), 1f, 4f); if (ids.Length == 0) return;
            Sfx.Play(Sfx.Id.Crackle, 1f, 0f); Sfx.PlayPitched(Sfx.Id.Buzz, 0.9f, 0.8f); CameraFollow.Instance?.FocusOnImpact(at, ZapSeconds + 0.5f); WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.4f, "¡BZZZZZT!", new Color(0.7f, 0.92f, 1f));
            foreach (var m in NetworkPlayerMovement.All) if (m != null && System.Array.IndexOf(ids, m.NetworkObjectId) >= 0 && m.TryGetComponent<RatAppearance>(out var look)) { Zaps++; look.Zap(ZapSeconds); }
        }

        // ================================================================= la bola de fuego
        private IEnumerator FireballRoutine(Vector2 dir)
        {
            BreathClientRpc(dir); yield return new WaitForSeconds(BreathSeconds); if (ownHealth == null || ownHealth.IsDead.Value) yield break;
            var g = SpawnGadget(NetworkGadget.Kind.Fireball, Hand(dir)); if (g != null) g.ServerInit(dir * 11f); FxClientRpc(5, Hand(dir), dir);
        }
        [ClientRpc]
        private void BreathClientRpc(Vector2 dir) { Breaths++; Sfx.PlayPitched(Sfx.Id.Whoosh, 0.9f, 0.6f); if (TryGetComponent<RatAppearance>(out var look)) look.Breathe(BreathSeconds, dir); }

        // ================================================================= el soplete
        private float torchUntil = -9f; private Vector2 torchDir;
        /// <summary>Está abriendo el túnel (todos los PCs): lleva la careta puesta.</summary>
        public bool Torching => Time.time < torchUntil;
        public Vector2 TorchDir => torchDir;
        private void TorchStep(Vector2 at, Vector2 dir)
        {
            torchUntil = Time.time + 0.35f; torchDir = dir; Sfx.PlayPitched(Sfx.Id.Flame, 0.5f, Random.Range(1.2f, 1.45f)); Fx.TorchTip(at, dir); StartCoroutine(HotRim(at, dir));
        }
        /// <summary>El borde recién cortado: hay que esperar a que la tierra esté quitada de verdad en este PC.</summary>
        private static IEnumerator HotRim(Vector2 at, Vector2 dir)
        {
            yield return new WaitForSeconds(0.12f); Fx.HotRim(at, dir, 0.5f);
        }

        // ================================================================= el muelle
        /// <summary>(Dueño) Lo pisa, se aplasta… y sale disparada.</summary>
        private IEnumerator SpringRoutine()
        {
            var rb = GetComponent<Rigidbody2D>(); float t0 = Time.time;
            while (Time.time - t0 < SpringWait) { if (rb != null) rb.linearVelocity = new Vector2(0f, Mathf.Min(rb.linearVelocity.y, 0f)); yield return null; }
            if (rb == null || ownHealth != null && ownHealth.IsDead.Value) yield break;
            rb.linearVelocity = new Vector2(movement != null && movement.FacingRight ? 1.5f : -1.5f, 13f); movement?.TestResetFallTracking();
        }
        private void SpringShowAt(Vector2 body)
        {
            Springs++; float feet = ownHealth != null ? ownHealth.FeetY : body.y - 0.4f; SpringShow.Begin(new Vector2(body.x, feet)); if (TryGetComponent<RatAppearance>(out var look)) look.SpringUp(SpringWait);
        }
    }
}
