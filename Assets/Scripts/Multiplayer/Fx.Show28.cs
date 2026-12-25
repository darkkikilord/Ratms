using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — Tierra que salta con la onda, metal al rojo que gotea, aire que se traga la dragona y suelo que arde a su paso.</summary>
    public partial class Fx
    {
        /// <summary>Pruebas.</summary>
        public static int HotSpots, GroundFlames;

        /// <summary>La cresta de la onda del terremoto en un punto de la superficie.</summary>
        public static void QuakeHeave(Vector2 at, float dir)
        {
            Color c = DestructibleTerrain.TrySampleColorAround(at + Vector2.down * 0.12f, 0.3f, out var s) ? s : new Color32(120, 86, 52, 255);
            for (int i = 0; i < 4; i++)
            {
                bool rock = i == 0 && Random.value < 0.6f; ref var p = ref I.New(at + new Vector2(Random.Range(-0.18f, 0.18f), 0.04f), new Vector2(dir * Random.Range(-0.6f, 1.8f), Random.Range(2.4f, 6.4f)), Random.Range(0.7f, 1.3f), rock ? Rock(Random.Range(0, 4)) : square, 57);
                p.gravity = 14f; p.collides = true; p.fadeLate = true; p.spin = Random.Range(-400f, 400f); p.s0 = p.s1 = rock ? Random.Range(0.5f, 0.95f) : Random.Range(2.5f, 5f) / 32f; float k = Random.Range(0.7f, 1.25f); p.c0 = p.c1 = new Color(c.r * k, c.g * k, c.b * k, 1f);
            }
            var q = Color.Lerp(c, new Color(0.86f, 0.78f, 0.64f), 0.45f);
            ref var d = ref I.New(at + Vector2.up * 0.1f, new Vector2(dir * 0.7f, Random.Range(0.8f, 1.9f)), Random.Range(0.9f, 1.6f), Cloud(Random.Range(0, 8)), 56); d.drag = 1.6f; d.s0 = 0.35f; d.s1 = Random.Range(0.9f, 1.4f); d.rot = Random.Range(0f, 360f); d.c0 = new Color(q.r, q.g, q.b, 0.7f); d.c1 = new Color(q.r, q.g, q.b, 0f);
        }

        /// <summary>Un corazón que llega: destellitos rosas.</summary>
        public static void HeartPop(Vector2 at) => Sparks(at, 6, new Color(1f, 0.45f, 0.55f, 1f), 0.8f, 2.6f);

        // ---- el soplete ----
        /// <summary>La punta azul y las chispas que saltan hacia atrás.</summary>
        public static void TorchTip(Vector2 at, Vector2 dir)
        {
            for (int i = 0; i < 9; i++)
            {
                float t = i / 9f; ref var p = ref I.New(at - dir * (0.75f - t * 0.6f) + Random.insideUnitCircle * 0.05f, dir * Random.Range(4f, 7f), Random.Range(0.09f, 0.18f), Cloud(i), 61); Shine(ref p); p.s0 = 0.16f + 0.1f * t; p.s1 = 0.4f; p.rot = Random.Range(0f, 360f);
                p.c0 = new Color(0.92f, 0.98f, 1f, 1f); p.cm = new Color(0.3f, 0.62f, 1f, 0.95f); p.midT = 0.35f; p.c1 = new Color(0.15f, 0.25f, 1f, 0f);
            }
            for (int i = 0; i < 9; i++)
            {
                Vector2 v = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-60f, 60f)) * -dir) * Random.Range(2.5f, 7.5f); ref var p = ref I.New(at + dir * 0.3f, v, Random.Range(0.35f, 0.8f), square, 62); Shine(ref p); p.gravity = 11f; p.collides = true; p.bounces = 1; p.restitution = 0.4f; p.stretch = 0.05f; p.s0 = Random.Range(1.4f, 2.4f) / 32f; p.s1 = 0.5f / 32f;
                p.c0 = new Color(1f, 0.98f, 0.8f, 1f); p.cm = new Color(1f, 0.62f, 0.15f, 1f); p.midT = 0.4f; p.c1 = new Color(0.8f, 0.15f, 0.05f, 0f);
            }
            GameLights.Flash(at, 3.2f, 0.16f, new Color(0.55f, 0.78f, 1f), 1.9f);
        }
        /// <summary>El borde del agujero al rojo: blanco, amarillo, naranja, rojo oscuro… y gotas por el techo.</summary>
        public static void HotRim(Vector2 at, Vector2 dir, float r)
        {
            int drips = 0;
            for (int i = 0; i < 26; i++)
            {
                float a = (i + Random.value) / 26f * Mathf.PI * 2f; var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); if (Vector2.Dot(u, dir) > 0.75f) continue;   // por ahí sigue cortando
                Vector2 q = at; bool ok = false; for (float d = r - 0.12f; d < r + 0.2f; d += 0.03f) if (DestructibleTerrain.IsSolidAtWorld(at + u * d)) { q = at + u * (d + 0.03f); ok = d > r - 0.11f; break; }
                if (!ok) continue; HotSpots++; float life = Random.Range(2f, 3.4f);
                ref var p = ref I.New(q, Vector2.zero, life, Cloud(i), 4); Shine(ref p); p.s0 = Random.Range(0.26f, 0.36f); p.s1 = 0.18f; p.rot = Random.Range(0f, 360f); p.c0 = new Color(1f, 0.93f, 0.6f, 1f); p.cm = new Color(1f, 0.36f, 0.06f, 0.95f); p.midT = 0.3f; p.c1 = new Color(0.45f, 0.03f, 0.01f, 0f);
                DestructibleTerrain.StainAtWorld(q + u * 0.04f, new Color32(34, 20, 16, 255), Random.Range(1, 3), 0.6f);
                if (u.y > 0.3f && drips < 2 && Random.value < 0.4f)
                {
                    drips++; Vector2 from = q - u * 0.06f; I.Later(Random.Range(0.2f, 1.4f), () =>
                    {
                        ref var g = ref I.New(from, Vector2.down * 0.2f, 1.3f, square, 58); Shine(ref g); g.gravity = 7f; g.collides = true; g.stretch = 0.06f; g.s0 = 3f / 32f; g.s1 = 2f / 32f; g.c0 = new Color(1f, 0.85f, 0.4f, 1f); g.c1 = new Color(1f, 0.25f, 0.05f, 0.9f);
                    });
                }
            }
            GameLights.Flash(at, 2.4f, 2.4f, new Color(1f, 0.42f, 0.12f), 1.3f);
        }

        // ---- la bola de fuego ----
        /// <summary>El aire que se traga al coger carrerilla.</summary>
        public static void Inhale(Vector2 mouth, Vector2 dir, float k)
        {
            for (int i = 0; i < 2; i++)
            {
                Vector2 from = mouth + (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-50f, 50f)) * dir) * Random.Range(0.9f, 1.7f); float life = 0.2f; ref var p = ref I.New(from, (mouth - from) / life, life, Random.value < 0.5f ? square : Cloud(i), 61); bool line = p.sr.sprite == square;
                if (line) { p.stretch = 0.08f; p.s0 = p.s1 = 1.6f / 32f; } else { p.s0 = 0.3f; p.s1 = 0.06f; } p.c0 = new Color(1f, 1f, 1f, 0f); p.c1 = new Color(1f, 0.92f, 0.8f, 0.8f);
            }
            if (Random.value < k) { ref var e = ref I.New(mouth + Random.insideUnitCircle * 0.1f, Random.insideUnitCircle * 0.5f + Vector2.up * 0.6f, 0.3f, Cloud(Random.Range(0, 8)), 62); Shine(ref e); e.s0 = 0.1f + 0.14f * k; e.s1 = 0.05f; e.c0 = new Color(1f, 0.9f, 0.45f, 1f); e.c1 = new Color(1f, 0.3f, 0.05f, 0f); }
        }
        /// <summary>La cola de la bola: lengüetas de fuego y humo.</summary>
        public static void DragonTail(Vector2 at, Vector2 back)
        {
            for (int i = 0; i < 3; i++)
            {
                ref var p = ref I.New(at + Random.insideUnitCircle * 0.16f, back * Random.Range(0.8f, 2.4f) + Vector2.up * Random.Range(0.2f, 1f), Random.Range(0.25f, 0.55f), Cloud(Random.Range(0, 8)), 49); Shine(ref p); p.s0 = Random.Range(0.5f, 0.75f); p.s1 = 0.1f; p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-300f, 300f);
                p.c0 = new Color(1f, 0.95f, 0.6f, 1f); p.cm = new Color(1f, 0.45f, 0.08f, 0.95f); p.midT = 0.4f; p.c1 = new Color(0.5f, 0.05f, 0.02f, 0f);
            }
            if (Random.value < 0.5f) { ref var s = ref I.New(at, back * 0.6f + Vector2.up * 0.8f, Random.Range(0.7f, 1.3f), Cloud(Random.Range(0, 8)), 48); s.wind = 0.4f; s.s0 = 0.3f; s.s1 = 1f; s.c0 = new Color(0.14f, 0.12f, 0.12f, 0.55f); s.c1 = new Color(0.14f, 0.12f, 0.12f, 0f); }
        }
        /// <summary>Una llamita de adorno en el suelo (no quema): dura un par de segundos y deja la marca.</summary>
        public static void ScorchFlame(Vector2 at)
        {
            GroundFlames++; DestructibleTerrain.StainAtWorld(at + Vector2.down * 0.05f, new Color32(24, 18, 16, 255), Random.Range(3, 5), 0.7f); GameLights.Flash(at + Vector2.up * 0.2f, 1.7f, 2f, GameLights.Fire, 1f);
            for (int k = 0; k < 15; k++)
            {
                float fade = 1f - k / 17f; I.Later(k * 0.13f + Random.Range(0f, 0.05f), () =>
                {
                    ref var p = ref I.New(at + new Vector2(Random.Range(-0.13f, 0.13f), 0.06f), new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.7f, 1.4f)), Random.Range(0.3f, 0.5f), Cloud(Random.Range(0, 8)), 56); Shine(ref p); p.wind = 0.3f; p.s0 = Random.Range(0.3f, 0.42f) * fade; p.s1 = 0.05f; p.rot = Random.Range(0f, 360f);
                    p.c0 = new Color(1f, 0.9f, 0.5f, 1f); p.cm = new Color(1f, 0.45f, 0.08f, 0.9f); p.midT = 0.4f; p.c1 = new Color(0.6f, 0.08f, 0.02f, 0f);
                });
            }
        }

        // ---- el calambrazo ----
        /// <summary>Un rayito en zigzag entre dos puntos.</summary>
        public static void ZigZap(Vector2 a, Vector2 b)
        {
            int n = Mathf.Max(3, Mathf.CeilToInt(Vector2.Distance(a, b) / 0.12f)); Vector2 side = Vector2.Perpendicular((b - a).normalized), last = a;
            for (int i = 1; i <= n; i++)
            {
                Vector2 q = Vector2.Lerp(a, b, i / (float)n) + (i < n ? side * Random.Range(-0.13f, 0.13f) : Vector2.zero); float len = Vector2.Distance(last, q);
                for (float d = 0f; d < len; d += 0.05f) { ref var p = ref I.New(Vector2.Lerp(last, q, d / len), Vector2.zero, 0.09f, square, 63); Shine(ref p); p.s0 = 2.4f / 32f; p.s1 = 1f / 32f; p.c0 = new Color(0.95f, 1f, 1f, 1f); p.c1 = new Color(0.35f, 0.7f, 1f, 0.6f); }
                last = q;
            }
        }
        /// <summary>Humillo de rata chamuscada.</summary>
        public static void Singe(Vector2 at) { ref var s = ref I.New(at, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.6f, 1.1f)), Random.Range(0.6f, 1.1f), Cloud(Random.Range(0, 8)), 59); s.wind = 0.5f; s.s0 = 0.1f; s.s1 = 0.4f; s.c0 = new Color(0.25f, 0.24f, 0.26f, 0.7f); s.c1 = new Color(0.25f, 0.24f, 0.26f, 0f); }
    }
}
