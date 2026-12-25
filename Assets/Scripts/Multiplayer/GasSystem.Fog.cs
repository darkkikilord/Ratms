using System.Collections.Generic;
using Ratms.World;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.23 — EL GAS PESA. Cae, resbala por las cuestas, se extiende por el suelo como una niebla y se mete
    ///  en los agujeros; sobre el agua flota. Y quien lo respira, tose. El daño sigue siendo el de siempre.
    /// </summary>
    public partial class GasSystem
    {
        /// <summary>Pruebas: toses y a qué altura anda la nube.</summary>
        public static int Coughs;
        public static float MeanY { get { if (instance == null || instance.puffs.Count == 0) return 0f; float s = 0f; foreach (var p in instance.puffs) s += p.pos.y; return s / instance.puffs.Count; } }

        private void Settle(ref Puff p, int me, float dt, float wind)
        {
            p.vel += new Vector2(wind * 0.35f, -2.4f) * dt;
            // Se empujan entre ellas: así se extiende en vez de apilarse
            for (int j = 0; j < puffs.Count; j++)
            {
                if (j == me) continue;
                Vector2 d = p.pos - puffs[j].pos; float near = (p.size + puffs[j].size) * 0.42f, m = d.magnitude;
                if (m >= near) continue;
                if (m < 0.01f) d = new Vector2(me % 2 == 0 ? 1f : -1f, 0f); else d /= m;
                p.vel += new Vector2(d.x * 3.4f, d.y * 1.2f) * ((1f - m / near) * dt);
            }
            p.vel *= Mathf.Exp(-1.3f * dt);
            Vector2 to = p.pos + p.vel * dt; const float R = 0.16f;
            var sea = WaterDeathZone.Current; float level = sea != null ? sea.SurfaceY + 0.15f : -999f;
            if (to.y < level) { to.y = level; p.vel.y = Mathf.Max(0f, p.vel.y); }
            else if (WaterPools.IsWater(to)) { p.vel.y = 0.5f; to.y = p.pos.y + 0.5f * dt; }
            if (DestructibleTerrain.IsSolidAtWorld(to + Vector2.down * R) && p.vel.y <= 0f)
            {
                // Tocando suelo: hacia donde baje
                bool l = DestructibleTerrain.IsSolidAtWorld(to + new Vector2(-0.3f, -R - 0.1f)), r = DestructibleTerrain.IsSolidAtWorld(to + new Vector2(0.3f, -R - 0.1f));
                if (l != r) p.vel.x += (r ? -3.2f : 3.2f) * dt;
                p.vel.y = 0f; to.y = p.pos.y;
                for (int k = 0; k < 4 && DestructibleTerrain.IsSolidAtWorld(to + Vector2.down * R); k++) to.y += 1f / 32f;   // sube el escaloncito
            }
            if (DestructibleTerrain.IsSolidAtWorld(to)) { p.vel.x *= -0.2f; to = p.pos; if (DestructibleTerrain.IsSolidAtWorld(to)) to.y += 0.6f * dt; }
            p.pos = to;
        }

        // ---------------------------------------------------------------- dibujo: tres capas de niebla
        private static Sprite[] fog;
        private static readonly Color Dark = new(0.22f, 0.36f, 0.10f), Mid = new(0.46f, 0.62f, 0.17f), Lite = new(0.78f, 0.88f, 0.36f);

        private static Sprite Fog(int i)
        {
            if (fog != null && fog[0] != null) return fog[i % fog.Length];
            fog = new Sprite[6];
            for (int k = 0; k < fog.Length; k++)
            {
                const int w = 46, h = 26; var p = new Pix(w, h);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float u = (x - w * 0.5f) / (w * 0.5f), v = (y - h * 0.4f) / (h * 0.55f);
                        float a = 1f - Mathf.Sqrt(u * u + v * v) + (Pix.Fbm(x * 0.12f, y * 0.16f, 40 + k * 7) - 0.5f) * 0.95f;
                        if (a < 0.05f) continue;
                        float q = a > 0.42f ? 1f : a > 0.22f ? 0.72f : Pix.Bayer(x, y) < a * 4.4f ? 0.45f : 0f;   // borde a puntitos
                        if (q > 0f) p.Set(x, y, new Color32(255, 255, 255, (byte)(255 * q)));
                    }
                fog[k] = SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 0.42f));
            }
            return fog[i % fog.Length];
        }

        private static SpriteRenderer Layer(Transform root, int order, int which)
        {
            var go = new GameObject("capa"); go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = Fog(which); sr.sortingOrder = order; return sr;
        }

        private void Paint(ref Puff p, float grow, float alpha)
        {
            var root = p.sr.transform; float t = Time.time + p.seed, s = p.size * grow * 1.75f;
            // Se amolda al hueco: ni se mete por las paredes ni por el suelo
            float hw = s * 0.8f, dn = s * 0.25f, up = s * 0.34f;
            if (Time.time >= p.nextFit)
            {
                bool first = p.nextFit <= 0f; p.nextFit = Time.time + 0.12f; Vector2 c = p.pos + Vector2.up * 0.12f;
                var fit = new Vector4(Free(c, Vector2.left, hw), Free(c, Vector2.right, hw), Free(p.pos, Vector2.down, dn + 0.15f), Free(c, Vector2.up, up + 0.2f)); p.fit = first ? fit : Vector4.Lerp(p.fit, fit, 0.5f);
            }
            float l = Mathf.Min(hw, p.fit.x + 0.06f), r = Mathf.Min(hw, p.fit.y + 0.06f), d = Mathf.Min(dn, p.fit.z + 0.05f), u = Mathf.Min(up, p.fit.w + 0.06f);
            float wide = Mathf.Max(0.35f, (l + r) / (2f * hw)), tall = Mathf.Max(0.45f, (d + u) / (dn + up));
            root.position = new Vector3(p.pos.x + (r - l) * 0.5f, p.pos.y - d + dn * tall, -1f); root.localScale = new Vector3(s * 1.12f * wide, s * 0.72f * tall, 1f);
            p.sr.color = With(Dark, alpha * 0.95f); p.sr.flipX = p.seed > 5f;
            p.mid.color = With(Mid, alpha * 0.8f); p.mid.transform.localPosition = new Vector3(Mathf.Sin(t * 0.7f) * 0.12f, 0.10f + Mathf.Sin(t * 0.9f) * 0.03f, 0f); p.mid.transform.localScale = new Vector3(0.86f, 0.86f, 1f);
            p.top.color = With(Lite, alpha * 0.42f); p.top.transform.localPosition = new Vector3(Mathf.Sin(t * 0.5f + 2f) * 0.2f, 0.24f + Mathf.Sin(t * 1.3f) * 0.04f, 0f); p.top.transform.localScale = new Vector3(0.62f, 0.5f, 1f);
            if (Random.value < Time.deltaTime * 0.7f) Fx.GasBubble(p.pos + new Vector2(Random.Range(-0.5f, 0.5f), 0.1f) * p.size);
        }
        private static float Free(Vector2 from, Vector2 dir, float max)
        {
            for (float m = 0.1f; m < max; m += 0.12f) if (DestructibleTerrain.IsSolidAtWorld(from + dir * m)) return m - 0.1f;
            return max;
        }
        private static Color With(Color c, float a) { c.a = a; return c; }

        // ---------------------------------------------------------------- toses
        private readonly Dictionary<NetworkPlayerMovement, float> nextCough = new();
        private float nextLook;
        private void CoughTick()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.2f;
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || !m.isActiveAndEnabled || m.Health == null || m.Health.IsDead.Value) continue;
                if (nextCough.TryGetValue(m, out float at) && Time.time < at) continue;
                Vector2 b = m.Health.BodyCenter; bool inside = false;
                foreach (var p in puffs) if (p.life > 0.4f && (p.pos - b).sqrMagnitude < p.size * p.size * 1.32f) { inside = true; break; }
                if (!inside) continue;
                nextCough[m] = Time.time + Random.Range(1.3f, 1.9f); Coughs++;
                var look = m.GetComponent<RatAppearance>(); if (look != null) look.Cough();
            }
        }
    }
}
