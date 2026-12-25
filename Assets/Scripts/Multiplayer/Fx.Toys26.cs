using Ratms.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ratms.Networking
{
    /// <summary>0.99.26 — Globo, carro, cañón de circo, cambiazo y tomates.</summary>
    public partial class Fx
    {
        public static void BalloonPop(Vector2 at)
        {
            Sfx.Play(Sfx.Id.Pop, 1f, 0.05f); CameraFollow.Instance?.Shake(0.08f, 0.12f);
            for (int i = 0; i < 16; i++)
            {
                Vector2 d = (Vector2)(Quaternion.Euler(0f, 0f, i * 22.5f + Random.Range(-9f, 9f)) * Vector3.right); ref var p = ref I.New(at + d * 0.35f, d * Random.Range(2.5f, 6.5f) + Vector2.up * 1.2f, Random.Range(1.1f, 2.2f), GadgetArt.Rag(i), 64);
                p.gravity = 6f; p.drag = 1.8f; p.collides = true; p.bounces = 0; p.sticks = true; p.fadeLate = true; p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-700f, 700f); p.s0 = p.s1 = Random.Range(0.5f, 1f); p.sway = 0.5f;
            }
            ref var r = ref I.New(at, Vector2.zero, 0.22f, Ring(), 65); r.s0 = 0.5f; r.s1 = 2.4f; r.c0 = new Color(1f, 0.95f, 0.9f, 0.9f); r.c1 = new Color(1f, 0.6f, 0.5f, 0f);
            for (int i = 0; i < 6; i++) { ref var s = ref I.New(at + Random.insideUnitCircle * 0.3f, Random.insideUnitCircle * 1.6f, Random.Range(0.3f, 0.5f), Cloud(i), 62); s.drag = 3f; s.s0 = 0.25f; s.s1 = 0.7f; s.c0 = new Color(1f, 0.96f, 0.92f, 0.5f); s.c1 = new Color(1f, 0.96f, 0.92f, 0f); }
        }

        /// <summary>Chispa de rueda, hacia atrás.</summary>
        public static void WheelSpark(Vector2 at, float back, float k)
        {
            for (int i = 0; i < 2; i++)
            {
                ref var p = ref I.New(at, new Vector2(back * Random.Range(2f, 5f + 4f * k), Random.Range(0.8f, 4.2f)), Random.Range(0.2f, 0.5f), square, 61); Shine(ref p);
                p.gravity = 11f; p.drag = 0.6f; p.collides = true; p.bounces = 1; p.restitution = 0.4f; p.stretch = 0.3f; p.s0 = Random.Range(1.4f, 2.6f) / 32f; p.s1 = 0.8f / 32f; p.c0 = new Color(1f, 0.92f, 0.6f, 1f); p.cm = new Color(1f, 0.6f, 0.15f, 1f); p.midT = 0.4f; p.c1 = new Color(0.9f, 0.2f, 0.05f, 0f);
            }
        }
        /// <summary>Raya de velocidad: se queda atrás.</summary>
        public static void SpeedLine(Vector2 at, Vector2 vel, float k)
        {
            ref var p = ref I.New(at, vel, Random.Range(0.14f, 0.26f), square, 55); p.s0 = Random.Range(1f, 1.8f) / 32f; p.s1 = 0.5f / 32f; p.stretch = 0.6f + 1.8f * k; p.c0 = new Color(1f, 0.98f, 0.92f, 0.35f + 0.45f * k); p.c1 = new Color(1f, 0.98f, 0.92f, 0f);
        }

        public static void FuseSpark(Vector2 at)
        {
            ref var p = ref I.New(at, new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(0.6f, 2.4f)), Random.Range(0.15f, 0.34f), square, 61); Shine(ref p); p.gravity = 5f; p.s0 = Random.Range(1.4f, 2.6f) / 32f; p.s1 = 0.6f / 32f; p.c0 = new Color(1f, 0.95f, 0.65f, 1f); p.c1 = new Color(1f, 0.35f, 0.05f, 0f); p.flicker = 0.5f;
            if (Random.value < 0.3f) { ref var s = ref I.New(at, Vector2.up * 0.6f, Random.Range(0.5f, 0.9f), Cloud(Random.Range(0, 8)), 60); s.wind = 0.4f; s.s0 = 0.08f; s.s1 = 0.3f; s.c0 = new Color(0.85f, 0.83f, 0.8f, 0.5f); s.c1 = new Color(0.85f, 0.83f, 0.8f, 0f); }
        }
        public static void MuzzleSmoke(Vector2 at, float k)
        {
            ref var s = ref I.New(at + Random.insideUnitCircle * 0.12f, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.5f, 1f)), Random.Range(0.8f, 1.5f), Cloud(Random.Range(0, 8)), 59); s.wind = 0.6f; s.drag = 0.5f; s.s0 = 0.2f * k + 0.08f; s.s1 = 0.75f * k + 0.15f; s.rot = Random.Range(0f, 360f); s.c0 = new Color(0.9f, 0.88f, 0.85f, 0.65f * k); s.c1 = new Color(0.7f, 0.68f, 0.68f, 0f);
        }
        public static void CannonBlast(Vector2 mouth, Vector2 dir)
        {
            GameLights.Flash(mouth, 5f, 1.2f, new Color(1f, 0.75f, 0.35f), 0.3f); Distortion.Shockwave(mouth, 1.8f, 0.35f);
            for (int i = 0; i < 22; i++)
            {
                Vector2 d = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-26f, 26f)) * dir); bool fire = i % 2 == 0; ref var p = ref I.New(mouth, d * Random.Range(2f, fire ? 11f : 7f), Random.Range(0.25f, 0.5f) * (fire ? 1f : 2.6f), Cloud(i), fire ? 63 : 60); if (fire) Shine(ref p);
                p.drag = 4.5f; p.wind = fire ? 0f : 0.5f; p.s0 = Random.Range(0.35f, 0.65f); p.s1 = fire ? 0.1f : Random.Range(1f, 1.6f); p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-120f, 120f);
                if (fire) { p.c0 = new Color(1f, 0.97f, 0.75f, 1f); p.cm = new Color(1f, 0.55f, 0.12f, 1f); p.midT = 0.45f; p.c1 = new Color(0.6f, 0.1f, 0.03f, 0f); } else { p.c0 = new Color(0.95f, 0.92f, 0.88f, 0.85f); p.c1 = new Color(0.6f, 0.58f, 0.6f, 0f); }
            }
            // confeti: es un cañón de circo
            for (int i = 0; i < 26; i++)
            {
                Vector2 d = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-34f, 34f)) * dir); ref var p = ref I.New(mouth, d * Random.Range(4f, 12f), Random.Range(1.6f, 3f), square, 62); p.gravity = 3.2f; p.drag = 2.6f; p.wind = 0.5f; p.sway = 0.8f; p.flip = Random.Range(1.5f, 4f); p.fadeLate = true; p.collides = true; p.sticks = true; p.s0 = p.s1 = Random.Range(2f, 3.4f) / 32f;
                p.c0 = p.c1 = (i % 5) switch { 0 => new Color(0.95f, 0.25f, 0.2f), 1 => new Color(1f, 0.83f, 0.3f), 2 => new Color(0.3f, 0.65f, 0.95f), 3 => new Color(0.5f, 0.85f, 0.35f), _ => new Color(1f, 0.97f, 0.92f) };
            }
        }
        /// <summary>Estela de la rata bala.</summary>
        public static void CannonTrail(Vector2 from, Vector2 to)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(from, to) / 0.16f), 1, 8);
            for (int i = 0; i < n; i++)
            {
                Vector2 at = Vector2.Lerp(from, to, (i + Random.value) / n) + Random.insideUnitCircle * 0.12f; ref var s = ref I.New(at, Random.insideUnitCircle * 0.3f, Random.Range(0.7f, 1.4f), Cloud(Random.Range(0, 8)), 46); s.wind = 0.4f; s.drag = 1f; s.s0 = 0.42f; s.s1 = Random.Range(0.7f, 1f); s.rot = Random.Range(0f, 360f);
                s.c0 = new Color(1f, 0.86f, 0.6f, 0.85f); s.cm = new Color(0.93f, 0.9f, 0.87f, 0.6f); s.midT = 0.18f; s.c1 = new Color(0.8f, 0.78f, 0.78f, 0f);
                if (i % 2 == 0) { ref var e = ref I.New(at, Random.insideUnitCircle * 1.2f, Random.Range(0.3f, 0.7f), square, 47); Shine(ref e); e.gravity = 4f; e.s0 = 2.4f / 32f; e.s1 = 0.8f / 32f; e.c0 = new Color(1f, 0.85f, 0.4f, 1f); e.c1 = new Color(1f, 0.25f, 0.05f, 0f); }
            }
        }
        /// <summary>El carro, hecho un acordeón, sale por los aires.</summary>
        public static void CartWreck(Vector2 at, float dir)
        {
            ref var p = ref I.New(at + Vector2.up * 0.4f, new Vector2(dir * -1.6f, 6.5f), 3.2f, GadgetArt.Cart(true), 61); p.gravity = 14f; p.collides = true; p.bounces = 2; p.restitution = 0.35f; p.sticks = true; p.fadeLate = true; p.spin = dir * 420f; p.s0 = p.s1 = 0.95f;
            for (int i = 0; i < 2; i++) { ref var w = ref I.New(at, new Vector2(dir * Random.Range(1f, 5f), Random.Range(4f, 8f)), 3f, GadgetArt.CartWheel(), 62); w.gravity = 14f; w.collides = true; w.bounces = 3; w.restitution = 0.55f; w.fadeLate = true; w.spin = -dir * 900f; w.s0 = w.s1 = 1f; }
            Sparks(at, 22, new Color(1f, 0.85f, 0.45f, 1f), 3f, 8f); Dust(at, Vector2.up, 8);
        }

        /// <summary>Estela del cambiazo.</summary>
        public static void SwapTrail(Vector2 at, Color c)
        {
            ref var p = ref I.New(at + Random.insideUnitCircle * 0.14f, Random.insideUnitCircle * 0.4f, Random.Range(0.35f, 0.65f), Cloud(Random.Range(0, 8)), 60); Shine(ref p); p.s0 = Random.Range(0.4f, 0.6f); p.s1 = 0.08f; p.rot = Random.Range(0f, 360f); p.c0 = new Color(c.r, c.g, c.b, 0.75f); p.c1 = new Color(c.r, c.g, c.b, 0f);
        }

        public static int Tomatoes;
        public static void TomatoBurst(Vector2 at, Vector2 from)
        {
            Tomatoes++; Sfx.Play(Sfx.Id.Splat, 0.5f, 0.25f);
            for (int i = 0; i < 9; i++)
            {
                Vector2 d = ((from - at).normalized + Random.insideUnitCircle * 1.1f + Vector2.up * 0.5f) * Random.Range(1.2f, 4f); ref var p = ref I.New(at, d, Random.Range(0.5f, 1.3f), square, 64); p.gravity = 11f; p.collides = true; p.sticks = true; p.fadeLate = true; p.stretch = 0.12f; p.s0 = p.s1 = Random.Range(1.6f, 3.6f) / 32f; p.c0 = p.c1 = i % 4 == 0 ? new Color(1f, 0.82f, 0.4f) : new Color(0.86f, 0.2f, 0.14f);
            }
        }
        /// <summary>El tirón de la correa.</summary>
        public static void Clonk(Vector2 at)
        {
            Impact(at, 1.1f); for (int i = 0; i < 7; i++) DizzyStar(at + new Vector2(Mathf.Cos(i * 0.9f), Mathf.Sin(i * 0.9f)) * 0.45f + Vector2.up * 0.3f);
        }
    }
}
