using Ratms.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ratms.Networking
{
    /// <summary>0.99.27 — Mortero, paloma, queso santo, estampida, martillo, calor y ácido.</summary>
    public partial class Fx
    {
        private static Color Sm(float g, float a) => new(g, g * 0.97f, g * 0.93f, a);

        /// <summary>«¡FUMP!»: la bocanada del mortero.</summary>
        public static void Fump(Vector2 at, Vector2 dir)
        {
            GameLights.Flash(at, 3.4f, 0.25f, new Color(1f, 0.8f, 0.4f), 1.1f);
            for (int i = 0; i < 20; i++)
            {
                Vector2 d = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-30f, 30f)) * dir); ref var p = ref I.New(at, d * Random.Range(1f, 6.5f), Random.Range(0.8f, 1.7f), Cloud(i), 61); p.drag = 4f; p.wind = 0.5f; p.gravity = -0.3f; p.s0 = Random.Range(0.25f, 0.45f); p.s1 = Random.Range(0.8f, 1.5f); p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-80f, 80f); p.c0 = Sm(0.95f, 0.9f); p.c1 = Sm(0.62f, 0f);
            }
            ref var r = ref I.New(at, dir * 1.6f, 0.45f, Ring(), 62); r.s0 = 0.3f; r.s1 = 1.7f; r.c0 = Sm(1f, 0.8f); r.c1 = Sm(1f, 0f);
            Sparks(at, 8, new Color(1f, 0.8f, 0.35f, 1f), 2f, 6f);
        }
        public static void ShellTrail(Vector2 at)
        {
            ref var s = ref I.New(at + Random.insideUnitCircle * 0.05f, Random.insideUnitCircle * 0.15f, Random.Range(0.7f, 1.2f), Cloud(Random.Range(0, 8)), 46); s.wind = 0.4f; s.s0 = 0.2f; s.s1 = 0.5f; s.c0 = Sm(0.96f, 0.7f); s.c1 = Sm(0.8f, 0f);
        }

        public static void Plumes(Vector2 at, int n, float speed)
        {
            for (int i = 0; i < n; i++)
            {
                ref var p = ref I.New(at + Random.insideUnitCircle * 0.25f, Random.insideUnitCircle * speed + Vector2.up * 0.4f, Random.Range(1.8f, 3.2f), GadgetArt.Feather(), 52); p.gravity = 0.9f; p.drag = 1.8f; p.sway = 0.9f; p.wind = 0.5f; p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-160f, 160f); p.s0 = p.s1 = Random.Range(0.6f, 1f); p.fadeLate = true; p.collides = true; p.sticks = true; p.c0 = p.c1 = Color.white;
            }
        }

        /// <summary>Nubarrones que se cierran por encima del queso.</summary>
        public static void HolyCloud(Vector2 at)
        {
            ref var p = ref I.New(at, new Vector2(Random.Range(-0.35f, 0.35f), 0f), Random.Range(2.4f, 3.2f), Cloud(Random.Range(0, 8)), 4); p.s0 = Random.Range(1.6f, 2.6f); p.s1 = Random.Range(2.6f, 3.8f); p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-8f, 8f); p.c0 = new Color(0.25f, 0.21f, 0.38f, 0f); p.cm = new Color(0.25f, 0.21f, 0.38f, 0.75f); p.midT = 0.25f; p.c1 = new Color(0.25f, 0.21f, 0.38f, 0f);
        }
        public static void HolyMote(Vector2 at)
        {
            ref var p = ref I.New(at, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.4f, 1.2f)), Random.Range(0.6f, 1.2f), square, 63); Shine(ref p); p.s0 = Random.Range(1.6f, 3f) / 32f; p.s1 = 0.5f / 32f; p.flicker = 0.4f; p.c0 = new Color(1f, 0.93f, 0.6f, 1f); p.c1 = new Color(1f, 0.8f, 0.3f, 0f);
        }
        /// <summary>El queso, repartido por el barrio.</summary>
        public static void CheeseBits(Vector2 at)
        {
            for (int i = 0; i < 16; i++)
            {
                Vector2 d = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-75f, 75f)) * Vector2.up); ref var p = ref I.New(at, d * Random.Range(5f, 14f), Random.Range(2.2f, 3.6f), GadgetArt.BigCheese(), 62); p.gravity = 12f; p.collides = true; p.bounces = 2; p.restitution = 0.4f; p.sticks = true; p.fadeLate = true; p.spin = Random.Range(-700f, 700f); p.s0 = p.s1 = Random.Range(0.14f, 0.36f); p.c0 = p.c1 = Color.white;
            }
        }

        /// <summary>La polvareda de la manada.</summary>
        public static void HerdDust(Vector2 feet, float dir, Color c, float k)
        {
            for (int i = 0; i < 2; i++)
            {
                ref var p = ref I.New(feet + new Vector2(-dir * Random.Range(0.1f, 0.6f), Random.Range(0f, 0.15f)), new Vector2(-dir * Random.Range(0.2f, 1.6f), Random.Range(0.5f, 1.7f)), Random.Range(0.8f, 1.7f), Cloud(Random.Range(0, 8)), i == 0 ? 4 : 56); p.drag = 1.6f; p.wind = 0.5f; p.gravity = -0.2f; p.s0 = 0.3f * k; p.s1 = Random.Range(0.9f, 1.5f) * k; p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-60f, 60f);
                var q = Color.Lerp(c, new Color(0.86f, 0.76f, 0.6f), 0.55f); p.c0 = new Color(q.r, q.g, q.b, i == 0 ? 0.75f : 0.4f); p.c1 = new Color(q.r, q.g, q.b, 0f);
            }
            if (Random.value < 0.5f) { ref var g = ref I.New(feet + Vector2.up * 0.05f, new Vector2(-dir * Random.Range(0.5f, 3f), Random.Range(2f, 4.6f)), Random.Range(0.5f, 0.9f), square, 57); g.gravity = 12f; g.collides = true; g.s0 = g.s1 = Random.Range(2f, 4f) / 32f; g.c0 = g.c1 = new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f, 1f); }
        }

        /// <summary>Cascotes del martillo neumático.</summary>
        public static void DrillChips(Vector2 at, Color c)
        {
            for (int i = 0; i < 3; i++)
            {
                Vector2 d = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-62f, 62f)) * Vector2.up); ref var p = ref I.New(at + Random.insideUnitCircle * 0.12f, d * Random.Range(3f, 8.5f), Random.Range(0.7f, 1.4f), i == 0 ? Rock(Random.Range(0, 8)) : square, 63); p.gravity = 14f; p.collides = true; p.bounces = 1; p.restitution = 0.3f; p.sticks = true; p.fadeLate = true; p.spin = Random.Range(-600f, 600f);
                p.s0 = p.s1 = i == 0 ? Random.Range(0.35f, 0.7f) : Random.Range(2f, 4.5f) / 32f; float k = Random.Range(0.75f, 1.35f); p.c0 = p.c1 = new Color(c.r * k, c.g * k, c.b * k, 1f);
            }
            if (Random.value < 0.6f) { ref var s = ref I.New(at, new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(0.6f, 1.8f)), Random.Range(0.6f, 1.1f), Cloud(Random.Range(0, 8)), 62); s.drag = 2f; s.wind = 0.4f; s.s0 = 0.2f; s.s1 = 0.8f; s.c0 = new Color(c.r, c.g, c.b, 0.5f); s.c1 = new Color(c.r, c.g, c.b, 0f); }
        }

        public static void Sweat(Vector2 at, float side)
        {
            ref var p = ref I.New(at, new Vector2(side * Random.Range(0.3f, 1.1f), Random.Range(0.8f, 1.8f)), Random.Range(0.5f, 0.9f), square, 61); p.gravity = 6f; p.collides = true; p.stretch = 0.12f; p.s0 = 2.6f / 32f; p.s1 = 1.6f / 32f; p.c0 = new Color(0.62f, 0.84f, 0.97f, 0.95f); p.c1 = new Color(0.62f, 0.84f, 0.97f, 0.3f);
        }
        public static void PoolSteam(Vector2 at)
        {
            ref var s = ref I.New(at, new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.5f, 0.95f)), Random.Range(1.4f, 2.4f), Cloud(Random.Range(0, 8)), 58); s.wind = 0.4f; s.sway = 0.25f; s.s0 = 0.2f; s.s1 = Random.Range(0.7f, 1.1f); s.c0 = new Color(1f, 0.99f, 0.95f, 0.5f); s.c1 = new Color(1f, 0.99f, 0.95f, 0f);
        }

        /// <summary>Una gota de ácido que chisporrotea donde cae.</summary>
        public static void AcidHiss(Vector2 at, float k)
        {
            ref var s = ref I.New(at + Vector2.up * 0.04f, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.4f, 1f)), Random.Range(0.5f, 1.1f) * k, Cloud(Random.Range(0, 8)), 58); s.wind = 0.5f; s.s0 = 0.08f * k; s.s1 = Random.Range(0.3f, 0.5f) * k; s.c0 = new Color(0.88f, 0.98f, 0.62f, 0.7f); s.c1 = new Color(0.8f, 0.9f, 0.6f, 0f);
            for (int i = 0; i < 2; i++) { ref var p = ref I.New(at + Vector2.up * 0.03f, new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(1f, 2.6f)), Random.Range(0.2f, 0.4f), square, 59); Shine(ref p); p.gravity = 8f; p.s0 = 2f / 32f; p.s1 = 0.7f / 32f; p.c0 = new Color(0.86f, 1f, 0.35f, 1f); p.c1 = new Color(0.55f, 0.85f, 0.15f, 0f); }
        }
    }
}
