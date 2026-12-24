using Ratms.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ratms.Networking
{
    /// <summary>0.99.6 — Efectos grandes: la seta de la MOAB, el gusano, el géiser, el pegamento y la espuma.</summary>
    public partial class Fx
    {
        // ============================================================
        //  MOAB
        // ============================================================
        /// <summary>
        ///  La bomba grande: fogonazo blanco en toda la pantalla, bola de fuego, ola de polvo a
        ///  ras de suelo y la seta, que sube 3 s y se queda flotando.
        /// </summary>
        public static void Nuke(Vector2 at, float r)
        {
            var fx = I;
            WhiteFlash.Show();
            WaterSystem.BlastPools(at, r); LavaPools.Splash(at, r); BodyParts.Blast(at, r * 1.6f);
            NightOverlay.Flash(at, 30f, 4f);
            GameLights.Flash(at, 34f, 3.2f, new Color(1f, 0.9f, 0.7f), 5f);
            Distortion.Shockwave(at, r * 2.6f);
            for (int i = 1; i < 4; i++) { int k = i; fx.Later(i * 0.22f, () => Distortion.Shockwave(at, r * (1.6f + k * 1.1f), 1.3f)); }
            Color32 dirt = DestructibleTerrain.TrySampleColorAround(at + Vector2.down, r * 0.9f, out var g) ? g : new Color32(150, 120, 86, 255);
            // 0.99.7: la bola, el sombrero, el tallo y la ola de polvo son UN dibujo (antes, cien nubes sueltas que se veían como palomitas)
            MushroomCloud.Show(at, r, DustColor(dirt, 1.15f));
            fx.Later(0.1f, () => CraterGlow.Ignite(at + Vector2.down * 1.8f, r));

            // Aro de choque a ras de cielo
            ref var ring = ref fx.New(at, Vector2.zero, 0.7f, Ring());
            ring.s0 = r * 0.8f; ring.s1 = r * 6.5f; ring.c0 = new Color(1f, 0.97f, 0.9f, 0.7f); ring.c1 = new Color(1f, 0.9f, 0.75f, 0f);
            // Pedruscos y tierra que llueven un rato
            for (int i = 0; i < 70; i++)
            {
                Vector2 d = (Random.insideUnitCircle * 0.8f + Vector2.up).normalized;
                bool rock = i % 2 == 0;
                ref var p = ref fx.New(at + d * r * Random.Range(0.2f, 0.8f), d * Random.Range(7f, 19f), Random.Range(2.4f, 4.2f), rock ? Rock(i) : square, GibOrder);
                p.gravity = 11f; p.drag = 0.15f; p.c0 = Shade(dirt, Random.Range(0.6f, 1.1f)); p.fadeLate = true; p.spin = Random.Range(-600f, 600f);
                if (rock) p.s0 = p.s1 = Random.Range(1f, 1.9f); else p.s0 = p.s1 = Random.Range(2f, 4f) / 32f;
                p.collides = true; p.bounces = 1; p.restitution = 0.3f; p.sticks = true;
            }
            // Cascotes ardiendo con su estela, en arco
            for (int i = 0; i < 18; i++)
            {
                Vector2 d = new Vector2(Random.Range(-1f, 1f), Random.Range(0.7f, 1.4f)).normalized;
                ref var p = ref fx.New(at + d * r * 0.5f, d * Random.Range(10f, 19f), Random.Range(1.8f, 3f), square); Shine(ref p);
                p.gravity = 10f; p.drag = 0.2f; p.s0 = 4.5f / 32f; p.s1 = 2f / 32f; p.c0 = new Color(1f, 0.85f, 0.4f, 1f); p.c1 = new Color(0.7f, 0.15f, 0.05f, 0.6f);
                p.collides = true; p.light = 2f; p.trailEvery = 0.03f; p.trailKind = 2;
            }
            // Ascuas que suben con el tallo
            fx.Repeat(3.6f, 0.03f, () =>
            {
                ref var p = ref fx.New(at + new Vector2(Random.Range(-0.35f, 0.35f) * r, Random.Range(-0.2f, 1f) * r), new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(2.5f, 6.5f)), Random.Range(1.2f, 2.6f), square); Shine(ref p);
                p.gravity = -0.8f; p.drag = 0.6f; p.sway = 0.8f; p.flicker = 0.5f; p.s0 = Random.Range(1.2f, 2.6f) / 32f; p.s1 = 1f / 32f;
                p.c0 = new Color(1f, 0.8f, 0.35f, 1f); p.cm = new Color(1f, 0.35f, 0.06f, 1f); p.c1 = new Color(0.4f, 0.05f, 0f, 0f); p.midT = 0.5f;
            });
            // Ceniza que cae meciéndose un buen rato
            float top = r * 2.1f;
            fx.Repeat(7f, 0.07f, () =>
            {
                ref var p = ref fx.New(at + new Vector2(Random.Range(-2.4f, 2.4f) * r, top * Random.Range(0.7f, 1.2f)), new Vector2(0f, -0.6f), Random.Range(4f, 7f), square);
                p.gravity = 0.5f; p.drag = 0.9f; p.wind = 0.3f; p.sway = 1.1f; p.s0 = p.s1 = Random.Range(1.2f, 2.6f) / 32f; p.fadeLate = true;
                float c = Random.Range(0.35f, 0.7f); p.c0 = new Color(c, c, c * 0.98f, 0.9f); p.collides = true; p.sticks = true;
            });
        }

        /// <summary>Motas verdes que suben de la tierra envenenada.</summary>
        public static void RadMote(Vector2 at)
        {
            var fx = I;
            ref var p = ref fx.New(at, new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.35f, 0.9f)), Random.Range(1.6f, 3f), square); Shine(ref p);
            p.sway = 0.5f; p.drag = 0.2f; p.s0 = Random.Range(1.4f, 2.6f) / 32f; p.s1 = 0.5f / 32f; p.flicker = 0.5f;
            p.c0 = new Color(0.6f, 1f, 0.25f, 0f); p.cm = new Color(0.55f, 1f, 0.2f, 0.95f); p.c1 = new Color(0.2f, 0.8f, 0.1f, 0f); p.midT = 0.25f;
        }

        public static void RadHaze(Vector2 at, float size)
        {
            ref var p = ref I.New(at, new Vector2(Random.Range(-0.25f, 0.25f), 0.12f), Random.Range(3f, 4.5f), Cloud(Random.Range(0, 8)), GibOrder);
            p.s0 = size * 0.7f; p.s1 = size; p.spin = Random.Range(-12f, 12f); p.rot = Random.Range(0f, 360f);
            p.c0 = new Color(0.45f, 0.85f, 0.2f, 0f); p.cm = new Color(0.42f, 0.8f, 0.22f, 0.24f); p.c1 = new Color(0.35f, 0.7f, 0.2f, 0f); p.midT = 0.4f;
        }

        // ============================================================
        //  GUSANO Y HELICÓPTERO
        // ============================================================
        /// <summary>Tierra que escupe el gusano mientras cava.</summary>
        public static void WormDirt(Vector2 at, Vector2 fwd)
        {
            if (!DestructibleTerrain.TrySampleColorAround(at + fwd * 0.6f, 0.6f, out var c)) return;
            var fx = I;
            for (int i = 0; i < 3; i++)
            {
                Vector2 side = new Vector2(-fwd.y, fwd.x) * Random.Range(-1f, 1f);
                ref var p = ref fx.New(at + side * 0.9f, -fwd * Random.Range(1f, 4f) + side * 2.5f + Vector2.up * Random.Range(0.5f, 3f), Random.Range(0.8f, 1.5f), i == 0 ? Rock(Random.Range(0, 4)) : square, GibOrder);
                p.gravity = 11f; p.drag = 0.4f; p.c0 = Shade(c, Random.Range(0.65f, 1.15f)); p.fadeLate = true; p.spin = Random.Range(-500f, 500f);
                if (i > 0) p.s0 = p.s1 = Random.Range(1.5f, 3.5f) / 32f;
                p.collides = true; p.bounces = 1; p.restitution = 0.25f;
            }
            Color d = DustColor(c, 1.1f);
            ref var q = ref fx.New(at - fwd * 0.6f, -fwd * 0.8f, Random.Range(0.7f, 1.3f), Cloud(Random.Range(0, 8)), GibOrder);
            q.drag = 1.5f; q.gravity = -0.2f; q.s0 = 0.5f; q.s1 = 1.3f; q.c0 = new Color(d.r, d.g, d.b, 0.5f); q.c1 = new Color(d.r, d.g, d.b, 0f); q.rot = Random.Range(0f, 360f);
        }

        /// <summary>El gusano entra o sale de la tierra.</summary>
        public static void WormBurst(Vector2 at, float k)
        {
            if (!DestructibleTerrain.TrySampleColorAround(at + Vector2.down * 0.5f, 1.4f, out var c)) c = new Color32(150, 110, 70, 255);
            var fx = I;
            for (int i = 0; i < Mathf.RoundToInt(26 * k); i++)
            {
                Vector2 d = (Random.insideUnitCircle * 0.8f + Vector2.up).normalized;
                ref var p = ref fx.New(at + Random.insideUnitCircle * 0.8f, d * Random.Range(3f, 9f) * k, Random.Range(1f, 2f), i % 3 == 0 ? Rock(i) : square, GibOrder);
                p.gravity = 11f; p.drag = 0.3f; p.c0 = Shade(c, Random.Range(0.65f, 1.15f)); p.fadeLate = true; p.spin = Random.Range(-600f, 600f);
                if (i % 3 != 0) p.s0 = p.s1 = Random.Range(1.5f, 4f) / 32f;
                p.collides = true; p.bounces = 1; p.restitution = 0.3f; p.sticks = true;
            }
            Color dc = DustColor(c, 1.15f);
            for (int i = 0; i < Mathf.RoundToInt(9 * k); i++)
            {
                ref var p = ref fx.New(at + Random.insideUnitCircle * 0.6f, new Vector2(Random.Range(-3f, 3f), Random.Range(0.5f, 2.5f)), Random.Range(1f, 2f), Cloud(i));
                p.drag = 2f; p.gravity = -0.15f; p.wind = 0.15f; p.s0 = 0.6f; p.s1 = Random.Range(1.4f, 2.4f) * k; p.c0 = new Color(dc.r, dc.g, dc.b, 0.65f); p.c1 = new Color(dc.r, dc.g, dc.b, 0f); p.rot = Random.Range(0f, 360f);
            }
        }

        /// <summary>Casquillo que salta de una metralleta.</summary>
        public static void Casing(Vector2 at, float side)
        {
            ref var p = ref I.New(at, new Vector2(side * Random.Range(1.5f, 3.2f), Random.Range(1.5f, 3.5f)), Random.Range(1.4f, 2.4f), square, GibOrder);
            p.gravity = 10f; p.s0 = p.s1 = 2.2f / 32f; p.c0 = new Color(0.95f, 0.74f, 0.3f); p.fadeLate = true; p.spin = 900f; p.collides = true; p.bounces = 2; p.restitution = 0.45f; p.sticks = true;
        }

        // ============================================================
        //  ARMAS DE SIEMPRE
        // ============================================================
        /// <summary>Estela del bazuca: llama en la tobera, chispas y una cola de humo sin huecos.</summary>
        public static void RocketTrail(Vector2 at, ref Vector2 last, ref bool has)
        {
            if (!has) { last = at; has = true; }
            var fx = I;
            Vector2 step = at - last;
            Vector2 back = step.sqrMagnitude > 0.0001f ? -step.normalized : Vector2.down;
            int n = Mathf.Clamp(Mathf.CeilToInt(step.magnitude / 0.14f), 1, 5);
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = Vector2.Lerp(last, at, (i + 1f) / n) + back * 0.25f;
                float g = Random.Range(0.55f, 0.78f);
                ref var p = ref fx.New(p0 + Random.insideUnitCircle * 0.04f, back * 0.6f + Random.insideUnitCircle * 0.25f + Vector2.up * 0.15f, Random.Range(0.9f, 1.6f), Cloud(Random.Range(0, 8)));
                p.drag = 1.2f; p.wind = 0.25f; p.s0 = 0.14f; p.s1 = Random.Range(0.5f, 0.8f); p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-60f, 60f);
                p.c0 = new Color(1f, 0.75f, 0.4f, 0.85f); p.cm = new Color(g, g, g, 0.6f); p.c1 = new Color(g, g, g, 0f); p.midT = 0.1f;
                ref var f = ref fx.New(p0, back * Random.Range(1.5f, 3.5f), Random.Range(0.08f, 0.16f), Cloud(Random.Range(0, 8))); Shine(ref f);
                f.s0 = 0.3f; f.s1 = 0.08f; f.c0 = new Color(1f, 0.95f, 0.65f, 1f); f.c1 = new Color(1f, 0.35f, 0.05f, 0f);
            }
            if (Random.value < 0.6f)
            {
                ref var s = ref fx.New(at + back * 0.3f, back * Random.Range(2f, 5f) + Random.insideUnitCircle * 1.4f, Random.Range(0.4f, 0.9f), square); Shine(ref s);
                s.gravity = 7f; s.s0 = 2f / 32f; s.s1 = 1f / 32f; s.c0 = new Color(1f, 0.85f, 0.4f, 1f); s.c1 = new Color(1f, 0.25f, 0.05f, 0f);
            }
            last = at;
        }

        /// <summary>Hilillo de humo de una mecha.</summary>
        public static void FuseSmoke(Vector2 at)
        {
            float g = Random.Range(0.6f, 0.8f);
            ref var p = ref I.New(at, new Vector2(Random.Range(-0.12f, 0.12f), 0.55f), Random.Range(0.6f, 1.1f), Cloud(Random.Range(0, 8)));
            p.wind = 0.3f; p.sway = 0.25f; p.s0 = 0.07f; p.s1 = Random.Range(0.22f, 0.34f); p.c0 = new Color(g, g, g, 0.5f); p.c1 = new Color(g, g, g, 0f);
        }

        // ============================================================
        //  GÉISER
        // ============================================================
        /// <summary>Un golpe del chorro (se llama muchas veces por segundo mientras dura). <paramref name="k"/>: fuerza 0..1.</summary>
        public static void GeyserJet(Vector2 vent, float k)
        {
            var fx = I;
            var w = LiquidSpray.Water;
            float up = Mathf.Sqrt(k);
            // Columna maciza (0.99.7: líquido continuo, no nubes) y gotas que caen en paraguas
            for (int i = 0; i < 9; i++)
            {
                float x = Random.Range(-0.3f, 0.3f);
                w.Drop(vent + new Vector2(x, Random.Range(-0.1f, 0.5f)), new Vector2(x * 1.7f + Random.Range(-0.35f, 0.35f), Random.Range(12f, 15f) * up), Random.Range(0.24f, 0.40f), Random.Range(1.2f, 1.9f), Random.value < 0.25f ? 0.7f : 0.1f, 11.5f);
            }
            for (int i = 0; i < 5; i++)
                w.Drop(vent + Vector2.up * 0.3f, new Vector2(Random.Range(-3.4f, 3.4f), Random.Range(10f, 14.5f) * up), Random.Range(0.08f, 0.17f), Random.Range(1.6f, 2.6f), Random.Range(0f, 0.5f), 11.5f);
            // Espuma en la boca y bruma arriba
            for (int s = -1; s <= 1; s += 2)
            {
                ref var p = ref fx.New(vent + new Vector2(s * 0.3f, 0.1f), new Vector2(s * Random.Range(1.2f, 3f), Random.Range(0.6f, 1.8f)), Random.Range(0.5f, 0.9f), Cloud(Random.Range(0, 8)), 73);
                p.gravity = 3f; p.drag = 1.5f; p.s0 = 0.3f; p.s1 = 0.75f; p.c0 = new Color(0.93f, 0.98f, 0.95f, 0.8f); p.c1 = new Color(0.8f, 0.92f, 0.9f, 0f);
            }
            if (Random.value < 0.45f)
            {
                ref var m = ref fx.New(vent + new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(4f, 8.5f) * k), new Vector2(Random.Range(-0.6f, 0.6f), 0.2f), Random.Range(1.4f, 2.6f), Cloud(Random.Range(0, 8)), 70);
                m.gravity = 0.25f; m.wind = 0.4f; m.s0 = 0.8f; m.s1 = 2.4f; m.c0 = new Color(0.85f, 0.95f, 0.95f, 0.05f); m.cm = new Color(0.85f, 0.95f, 0.95f, 0.28f); m.c1 = new Color(0.85f, 0.95f, 0.95f, 0f); m.midT = 0.35f;
            }
        }

        // ============================================================
        //  PEGAMENTO Y ESPUMA
        // ============================================================
        /// <summary>El pegote revienta: goterones espesos con brillo que se quedan pegados y chorrean.</summary>
        public static void GlueBurst(Vector2 at)
        {
            var fx = I;
            for (int i = 0; i < 34; i++)
            {
                Vector2 d = (Random.insideUnitCircle * 1.1f + Vector2.up * 0.6f).normalized;
                Vector2 v = d * Random.Range(1.5f, 6.5f);
                float s = Random.Range(2.2f, 5.5f) / 32f;
                float tone = Random.Range(0.8f, 1.05f);
                ref var p = ref fx.New(at, v, Random.Range(7f, 12f), Rock(i), GibOrder);
                p.gravity = 9f; p.drag = 1.1f; p.s0 = p.s1 = s * 6f; p.c0 = new Color(0.98f * tone, 0.86f * tone, 0.26f * tone, 0.95f); p.fadeLate = true; p.collides = true; p.sticks = true;
                if (i % 2 != 0) continue;
                ref var b = ref fx.New(at + new Vector2(-0.02f, 0.03f), v, Random.Range(5f, 9f), square, GibOrder + 1);   // el brillo va encima
                b.gravity = 9f; b.drag = 1.1f; b.s0 = b.s1 = 1.4f / 32f; b.c0 = new Color(1f, 1f, 0.85f, 0.95f); b.fadeLate = true; b.collides = true; b.sticks = true;
            }
            for (int i = 0; i < 7; i++)
            {
                ref var p = ref fx.New(at, Random.insideUnitCircle * 2f, Random.Range(0.35f, 0.6f), Cloud(i));
                p.drag = 3f; p.s0 = 0.4f; p.s1 = 1.3f; p.c0 = new Color(1f, 0.9f, 0.35f, 0.75f); p.c1 = new Color(1f, 0.85f, 0.3f, 0f);
            }
        }

        /// <summary>Capa de cola sobre el suelo: sigue la superficie y chorrea hacia abajo, con el brillo arriba.</summary>
        public static void GlueCoat(Vector2 at, float r)
        {
            const float px = 1f / 32f;
            var glue = new Color32(240, 208, 74, 255); var shine = new Color32(255, 246, 178, 255); var edge = new Color32(188, 146, 42, 255);
            float seed = at.x * 3.1f + at.y;
            for (float x = -r; x <= r; x += px)
            {
                Vector2 p = new Vector2(at.x + x, at.y + r);
                while (p.y > at.y - r && !DestructibleTerrain.IsSolidAtWorld(p)) p.y -= px;
                if (p.y <= at.y - r) continue;
                float k = Mathf.Sqrt(1f - x * x / (r * r));
                int deep = 2 + Mathf.RoundToInt(k * (3f + 13f * Mathf.Pow(Mathf.PerlinNoise(x * 4.5f + seed, 0.3f), 2f)));
                for (int i = 0; i <= deep; i++)
                    DestructibleTerrain.StainAtWorld(p + Vector2.down * (i * px), i == deep ? edge : i == 1 ? shine : glue, 0, 0.94f);
            }
        }

        /// <summary>La espuma crece: copos que hierven en el borde y burbujas que suben.</summary>
        public static void FoamPuff(Vector2 center, float r)
        {
            var fx = I;
            for (int i = 0; i < 12; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (DestructibleTerrain.IsSolidAtWorld(center + d * (r + 0.4f))) continue;   // solo donde da al aire
                ref var p = ref fx.New(center + d * r * 0.95f, d * Random.Range(0.6f, 1.8f), Random.Range(0.4f, 0.8f), Cloud(i));
                p.drag = 3f; p.s0 = 0.28f + r * 0.16f; p.s1 = 0.12f; p.c0 = new Color(1f, 0.97f, 0.85f, 1f); p.c1 = new Color(0.96f, 0.9f, 0.7f, 0f); p.rot = a * 57f;
            }
            for (int i = 0; i < 3; i++)
            {
                ref var p = ref fx.New(center + Random.insideUnitCircle * r + Vector2.up * 0.2f, new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0.6f, 1.4f)), Random.Range(1f, 2.2f), Ring());
                p.sway = 0.6f; p.wind = 0.3f; p.s0 = 0.08f; p.s1 = Random.Range(0.14f, 0.26f); p.c0 = new Color(1f, 1f, 1f, 0.8f); p.fadeLate = true;
            }
        }
    }

    /// <summary>0.99.6 — Fogonazo blanco en toda la pantalla.</summary>
    public class WhiteFlash : MonoBehaviour
    {
        private const float Hold = 0.16f, Fade = 1.5f;
        private float at;
        private static WhiteFlash live;
        /// <summary>0..1, para las pruebas.</summary>
        public static float Level => live == null ? 0f : live.Alpha;

        public static void Show()
        {
            if (live == null) live = new GameObject("FogonazoBlanco").AddComponent<WhiteFlash>();
            live.at = Time.unscaledTime;
        }

        private float Alpha { get { float t = Time.unscaledTime - at - Hold; return t <= 0f ? 1f : Mathf.Pow(Mathf.Clamp01(1f - t / Fade), 1.6f); } }
        private void Update() { if (Time.unscaledTime - at > Hold + Fade) Destroy(gameObject); }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.depth = -900;
            var c = GUI.color;
            GUI.color = new Color(1f, 0.99f, 0.95f, Alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = c;
        }
    }
}
