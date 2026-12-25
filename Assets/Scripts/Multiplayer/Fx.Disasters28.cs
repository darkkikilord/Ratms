using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — Nieve que baja en pared, aceite ardiendo y arena que tapa el sol: las partículas de los desastres.</summary>
    public partial class Fx
    {
        /// <summary>Un tramo de la avalancha: nubarrones de nieve de abajo arriba y terrones que saltan por delante.</summary>
        public static void SnowWall(Vector2 at, float dir)
        {
            for (int i = 0; i < 5; i++)
            {
                float h = i * 0.62f; ref var p = ref I.New(at + new Vector2(-dir * h * 0.5f + Random.Range(-0.4f, 0.4f), 0.2f + h), new Vector2(dir * Random.Range(3f, 7.5f), Random.Range(-0.3f, 2.2f)), Random.Range(0.9f, 1.9f), Cloud(Random.Range(0, 8)), 61 + i % 3);
                p.drag = 1.9f; p.gravity = 0.8f; p.s0 = Random.Range(0.9f, 1.4f); p.s1 = Random.Range(2f, 3f); p.rot = Random.Range(0f, 360f); p.spin = -dir * Random.Range(40f, 160f); float g = Random.Range(0.74f, 0.98f) - (i == 0 ? 0.12f : 0f); p.c0 = new Color(g * 0.95f, g * 0.98f, g, 0.95f); p.c1 = new Color(g * 0.95f, g * 0.98f, g, 0f); p.fadeLate = true;
            }
            for (int i = 0; i < 3; i++)
            {
                ref var c = ref I.New(at + new Vector2(dir * Random.Range(0f, 0.8f), Random.Range(0.1f, 1.8f)), new Vector2(dir * Random.Range(5f, 11f), Random.Range(1f, 6f)), Random.Range(0.8f, 1.5f), Rock(Random.Range(0, 4)), 65); c.gravity = 14f; c.collides = true; c.bounces = 1; c.fadeLate = true; c.spin = Random.Range(-500f, 500f); c.s0 = c.s1 = Random.Range(0.4f, 1.1f); float g = Random.Range(0.8f, 1f); c.c0 = c.c1 = new Color(g * 0.94f, g * 0.97f, g);
            }
        }
        /// <summary>La bola que se deshace.</summary>
        public static void SnowBurst(Vector2 at)
        {
            for (int i = 0; i < 16; i++) { ref var c = ref I.New(at + Random.insideUnitCircle * 0.4f, Random.insideUnitCircle * 4f + Vector2.up * 2f, Random.Range(0.6f, 1.2f), Rock(Random.Range(0, 4)), 65); c.gravity = 13f; c.collides = true; c.fadeLate = true; c.spin = Random.Range(-400f, 400f); c.s0 = c.s1 = Random.Range(0.3f, 0.8f); float g = Random.Range(0.78f, 1f); c.c0 = c.c1 = new Color(g * 0.94f, g * 0.97f, g); }
            for (int i = 0; i < 5; i++) { ref var p = ref I.New(at + Random.insideUnitCircle * 0.3f, Random.insideUnitCircle * 1.4f, Random.Range(0.5f, 1f), Cloud(i), 64); p.drag = 2f; p.s0 = 0.5f; p.s1 = 1.3f; p.c0 = new Color(0.9f, 0.94f, 1f, 0.8f); p.c1 = new Color(0.9f, 0.94f, 1f, 0f); }
        }

        /// <summary>Un goterón de aceite ardiendo que cae de la sartén.</summary>
        public static void HotOil(Vector2 at, Vector2 vel)
        {
            ref var p = ref I.New(at, vel, Random.Range(0.6f, 0.95f), Rock(Random.Range(0, 4)), 63); p.gravity = 14f; p.collides = true; p.stretch = 0.05f; p.s0 = Random.Range(0.55f, 0.95f); p.s1 = 0.4f; p.c0 = new Color(1f, 0.72f, 0.24f); p.cm = new Color(0.86f, 0.42f, 0.1f); p.c1 = new Color(0.4f, 0.16f, 0.05f, 0.3f); p.midT = 0.5f;
            if (Random.value < 0.6f) { ref var f = ref I.New(at + Random.insideUnitCircle * 0.12f, vel * 0.8f, Random.Range(0.35f, 0.6f), Cloud(Random.Range(0, 8)), 64); f.gravity = 11f; f.s0 = 0.4f; f.s1 = 0.12f; f.c0 = new Color(1f, 0.8f, 0.3f, 0.9f); f.cm = new Color(1f, 0.38f, 0.08f, 0.7f); f.c1 = new Color(0.25f, 0.1f, 0.06f, 0f); f.midT = 0.4f; }
        }

        /// <summary>Un nubarrón de la pared de arena.</summary>
        public static void SandCloud(Vector2 at, float dir, float size, float high)
        {
            // Varias capas finas en vez de un globo: abajo espesa y oscura, arriba clara y deshilachada
            for (int i = 0; i < 2; i++)
            {
                ref var p = ref I.New(at + Random.insideUnitCircle * 0.6f, new Vector2(dir * Random.Range(4f, 13f), Random.Range(-0.3f, 1.8f)), Random.Range(1.2f, 2.8f), Cloud(Random.Range(0, 8)), 66); p.drag = 0.9f; p.s0 = size * 0.5f; p.s1 = size * 1.15f; p.rot = Random.Range(0f, 360f); p.spin = -dir * Random.Range(20f, 110f); p.stretch = 0.03f;
                float k = Mathf.Lerp(0.55f, 1f, high) * Random.Range(0.85f, 1.1f), a = Mathf.Lerp(0.42f, 0.22f, high); p.c0 = new Color(0.74f * k, 0.56f * k, 0.34f * k, 0f); p.cm = new Color(0.78f * k, 0.6f * k, 0.38f * k, a); p.c1 = new Color(0.8f * k, 0.64f * k, 0.42f * k, 0f); p.midT = 0.2f;
            }
            if (Random.value < 0.8f) SandGrain(at, dir);
        }
        /// <summary>Un grano de arena que pasa volando.</summary>
        public static void SandGrain(Vector2 at, float dir)
        {
            ref var g = ref I.New(at, new Vector2(dir * Random.Range(14f, 24f), Random.Range(-1.5f, 1f)), Random.Range(0.3f, 0.7f), square, 67); g.stretch = 0.03f; g.s0 = g.s1 = Random.Range(1.2f, 2.4f) / 32f; g.c0 = new Color(0.86f, 0.7f, 0.45f, 0.85f); g.c1 = new Color(0.86f, 0.7f, 0.45f, 0f);
        }
    }
}
