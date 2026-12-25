using Ratms.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ratms.Networking
{
    /// <summary>0.99.23 — Humo del incendio, burbujas del gas, barriles a pedazos, cajas que caen, espuma del mar y lágrimas.</summary>
    public partial class Fx
    {
        private static float smokeBudget, smokeAt;

        /// <summary>Humo negro que sube de donde arde; cuanto más arde, más gordo.</summary>
        public static void FireSmoke(Vector2 at, float heat)
        {
            smokeBudget = Mathf.Min(6f, smokeBudget + (Time.time - smokeAt) * 22f); smokeAt = Time.time;   // unas veinte por segundo como mucho
            if (smokeBudget < 1f) return; smokeBudget -= 1f;
            ref var p = ref I.New(at + Random.insideUnitCircle * 0.12f, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.9f, 1.7f)), Random.Range(1.4f, 2.6f), Cloud(Random.Range(0, 8)), 66);
            p.drag = 0.35f; p.wind = 0.5f; p.s0 = 0.22f; p.s1 = Mathf.Lerp(0.8f, 1.9f, heat) * Random.Range(0.8f, 1.2f); p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-35f, 35f);
            p.c0 = new Color(0.42f, 0.17f, 0.07f, 0.5f); p.cm = new Color(0.13f, 0.11f, 0.12f, Mathf.Lerp(0.35f, 0.6f, heat)); p.c1 = new Color(0.16f, 0.15f, 0.16f, 0f); p.midT = 0.22f;
            if (Random.value < 0.5f)
            {
                ref var e = ref I.New(at, new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(1.5f, 3f)), Random.Range(0.8f, 1.7f), square, 72); Shine(ref e);
                e.drag = 0.5f; e.wind = 0.6f; e.sway = 0.4f; e.s0 = 2f / 32f; e.s1 = 1f / 32f; e.c0 = new Color(1f, 0.75f, 0.3f, 1f); e.c1 = new Color(0.9f, 0.2f, 0.05f, 0f); e.flicker = 0.7f;
            }
        }

        public static void GasBubble(Vector2 at)
        {
            ref var p = ref I.New(at, new Vector2(Random.Range(-0.1f, 0.1f), Random.Range(0.35f, 0.8f)), Random.Range(0.5f, 1.1f), Ring(), 222);
            p.s0 = 0.05f; p.s1 = Random.Range(0.1f, 0.18f); p.c0 = new Color(0.85f, 0.95f, 0.5f, 0.9f); p.c1 = new Color(0.85f, 0.95f, 0.5f, 0f);
        }

        // ---------------------------------------------------------------- barriles
        /// <summary>Pruebas: pedazos de barril soltados.</summary>
        public static int BarrelBits;
        public static void BarrelBurst(Vector2 at)
        {
            var fx = I;
            for (int i = 0; i < 11; i++)
            {
                float a = Mathf.Lerp(12f, 168f, (i + Random.value * 0.6f) / 11f) * Mathf.Deg2Rad;
                bool lid = i % 5 == 4;
                ref var p = ref fx.New(at + Random.insideUnitCircle * 0.15f, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(5f, 10.5f), Random.Range(4f, 7f), lid ? ItemArt.Lid() : ItemArt.Stave(i), 62);
                p.gravity = 13f; p.collides = true; p.bounces = 2; p.restitution = 0.34f; p.sticks = true; p.spin = Random.Range(-900f, 900f); p.rot = Random.Range(0f, 360f); p.fadeLate = true; p.s0 = p.s1 = 1f;
                if (i < 5) { p.trailEvery = 0.045f; p.trailKind = 2; }
                BarrelBits++;
            }
        }
        /// <summary>El chorrito de llama y el humo de un barril que va a reventar.</summary>
        public static void BarrelHiss(Vector2 at, float k)
        {
            ref var p = ref I.New(at, new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(1.6f, 3f) * (0.7f + k)), Random.Range(0.18f, 0.34f), Cloud(Random.Range(0, 8)), 71); Shine(ref p);
            p.gravity = -2f; p.s0 = 0.16f; p.s1 = 0.4f + 0.35f * k; p.c0 = new Color(1f, 0.95f, 0.6f, 1f); p.cm = new Color(1f, 0.5f, 0.1f, 0.95f); p.c1 = new Color(0.5f, 0.1f, 0.03f, 0f); p.midT = 0.4f; p.rot = Random.Range(0f, 360f);
            if (Random.value < 0.4f) FireSmoke(at + Vector2.up * 0.4f, k);
        }

        // ---------------------------------------------------------------- cajas
        /// <summary>La tapa de la caja, dando vueltas, y unas astillas.</summary>
        public static void CrateLid(Vector2 at, float dir, Sprite lid)
        {
            var fx = I;
            ref var p = ref fx.New(at, new Vector2(dir * Random.Range(2.4f, 3.6f), Random.Range(6f, 7.5f)), 3.2f, lid, 63);
            p.gravity = 13f; p.collides = true; p.bounces = 2; p.restitution = 0.35f; p.sticks = true; p.spin = -dir * 760f; p.fadeLate = true; p.s0 = p.s1 = 1f;
            for (int i = 0; i < 8; i++)
            {
                ref var s = ref fx.New(at + Random.insideUnitCircle * 0.2f, new Vector2(Random.Range(-3f, 3f), Random.Range(1.5f, 5f)), Random.Range(0.8f, 1.6f), square, 62);
                s.gravity = 13f; s.collides = true; s.bounces = 1; s.restitution = 0.3f; s.sticks = true; s.spin = Random.Range(-700f, 700f); s.fadeLate = true; s.s0 = s.s1 = Random.Range(2f, 4f) / 32f;
                s.c0 = i % 2 == 0 ? new Color(0.78f, 0.6f, 0.36f, 1f) : new Color(0.5f, 0.34f, 0.2f, 1f);
            }
        }

        // ---------------------------------------------------------------- mar
        /// <summary>Una ola que rompe contra la tierra. <paramref name="away"/> = hacia el mar.</summary>
        public static void Breaker(Vector2 at, float away, float k)
        {
            var spray = LiquidSpray.Water; int n = Mathf.RoundToInt(6 + 12 * k);
            for (int i = 0; i < n; i++)
            {
                float a = Random.Range(48f, 112f) * Mathf.Deg2Rad; var v = new Vector2(Mathf.Cos(a) * away, Mathf.Sin(a)) * (Random.Range(1.6f, 4.2f) * (0.7f + 0.75f * k));
                spray.Drop(at + new Vector2(Random.Range(-0.12f, 0.12f), 0.05f), v, Random.Range(0.05f, 0.1f) * (0.8f + 0.5f * k), Random.Range(0.5f, 0.95f), Random.Range(0.55f, 1f));
            }
            Mist(at + Vector2.up * 0.15f, new Vector2(away * 0.4f, 0.9f), 0.5f + 0.5f * k);
        }

        /// <summary>Lágrimas a chorro, hacia los dos lados.</summary>
        public static void Tears(Vector2 at)
        {
            for (int s = -1; s <= 1; s += 2)
                LiquidSpray.Water.Drop(at + new Vector2(s * 0.06f, 0f), new Vector2(s * Random.Range(0.9f, 1.7f), Random.Range(1.0f, 1.8f)), Random.Range(0.035f, 0.055f), 0.8f, 0.15f, 10f);
        }

        /// <summary>El viento de la pedorreta: verde, a ras de culo.</summary>
        public static void Toot(Vector2 at, float dir)
        {
            ref var p = ref I.New(at, new Vector2(dir * Random.Range(1.8f, 3.4f), Random.Range(-0.2f, 0.7f)), Random.Range(0.5f, 1f), Cloud(Random.Range(0, 8)));
            p.drag = 2f; p.s0 = 0.12f; p.s1 = Random.Range(0.5f, 0.9f); p.c0 = new Color(0.72f, 0.85f, 0.3f, 0.85f); p.c1 = new Color(0.4f, 0.55f, 0.15f, 0f); p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-120f, 120f);
        }

        /// <summary>Estrellitas alrededor de una cabeza mareada.</summary>
        public static void DizzyStar(Vector2 at)
        {
            ref var p = ref I.New(at, Vector2.zero, 0.14f, square, 230); Shine(ref p);
            p.s0 = 3f / 32f; p.s1 = 1f / 32f; p.c0 = new Color(1f, 0.88f, 0.35f, 1f); p.c1 = new Color(1f, 0.7f, 0.2f, 0.3f); p.rot = 45f;
        }
    }
}
