using Ratms.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ratms.Networking
{
    /// <summary>0.99.24 — Cola de los meteoritos, puño en espiral, terrones de la pala, espumarajos, sudor y el arco del bate.</summary>
    public partial class Fx
    {
        /// <summary>Un tramo de la cola de fuego (se llama con el recorrido desde el fotograma anterior).</summary>
        public static void MeteorTail(Vector2 from, Vector2 to)
        {
            Vector2 step = to - from; float len = step.magnitude; if (len < 0.001f) return; Vector2 back = -step / len, side = new Vector2(back.y, -back.x); int n = Mathf.Clamp(Mathf.CeilToInt(len / 0.13f), 1, 7);
            for (int i = 0; i < n; i++)
            {
                Vector2 at = Vector2.Lerp(from, to, (i + 1f) / n) + side * Random.Range(-0.26f, 0.26f) + back * 0.2f;
                ref var f = ref I.New(at, back * Random.Range(1f, 3f) + Vector2.up * 0.5f, Random.Range(0.25f, 0.55f), Cloud(Random.Range(0, 8)), 48); Shine(ref f);
                f.drag = 1f; f.s0 = Random.Range(0.55f, 0.85f); f.s1 = 0.12f; f.rot = Random.Range(0f, 360f); f.spin = Random.Range(-200f, 200f); f.c0 = new Color(1f, 0.93f, 0.55f, 1f); f.cm = new Color(1f, 0.45f, 0.1f, 0.95f); f.c1 = new Color(0.55f, 0.08f, 0.03f, 0f); f.midT = 0.35f;
                if (i % 2 != 0) continue;
                ref var s = ref I.New(at + back * 0.3f, back * 0.6f + Random.insideUnitCircle * 0.3f, Random.Range(0.9f, 1.7f), Cloud(Random.Range(0, 8)), 47);
                s.drag = 0.8f; s.wind = 0.3f; s.s0 = 0.4f; s.s1 = Random.Range(0.9f, 1.3f); s.rot = Random.Range(0f, 360f); s.c0 = new Color(0.45f, 0.2f, 0.1f, 0.65f); s.cm = new Color(0.17f, 0.14f, 0.15f, 0.5f); s.c1 = new Color(0.2f, 0.18f, 0.18f, 0f); s.midT = 0.25f;
            }
            if (Random.value < 0.8f)
            {
                ref var e = ref I.New(to + back * 0.3f, back * Random.Range(1f, 4f) + Random.insideUnitCircle * 1.6f, Random.Range(0.5f, 1.1f), square, 49); Shine(ref e);
                e.gravity = 5f; e.s0 = 3f / 32f; e.s1 = 1f / 32f; e.c0 = new Color(1f, 0.85f, 0.4f, 1f); e.c1 = new Color(1f, 0.2f, 0.05f, 0f); e.flicker = 0.6f;
            }
        }

        /// <summary>Llamas que suben en espiral alrededor de la rata. <paramref name="h"/>: de los pies (0) a la zarpa.</summary>
        public static void FireSpiral(Vector2 feet, float h, float ang, float k)
        {
            for (int s = 0; s < 2; s++)
            {
                float a = ang + s * Mathf.PI, r = 0.5f * (0.65f + 0.35f * k); bool front = Mathf.Sin(a) < 0f;
                ref var p = ref I.New(feet + new Vector2(Mathf.Cos(a) * r, h + Mathf.Sin(a) * 0.12f), new Vector2(-Mathf.Sin(a) * 1.1f, Random.Range(0.4f, 1.5f)), Random.Range(0.28f, 0.5f), Cloud(Random.Range(0, 8)), front ? 71 : 4); Shine(ref p);
                p.drag = 1.5f; p.s0 = Random.Range(0.42f, 0.62f) * (0.6f + 0.4f * k); p.s1 = 0.08f; p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-260f, 260f); p.c0 = new Color(1f, 0.95f, 0.6f, 1f); p.cm = new Color(1f, 0.5f, 0.1f, 1f); p.c1 = new Color(0.7f, 0.1f, 0.03f, 0f); p.midT = 0.35f;
            }
        }

        /// <summary>Terrones que lanza la pala por encima del hombro.</summary>
        public static int ClodsThrown;
        public static void Clods(Vector2 at, Vector2 back, int n)
        {
            Color32 dirt = DestructibleTerrain.TrySampleColorAround(at, 0.9f, out var c) ? c : new Color32(120, 80, 48, 255);
            for (int i = 0; i < n; i++)
            {
                ClodsThrown++; ref var p = ref I.New(at + Random.insideUnitCircle * 0.25f, back * Random.Range(2.5f, 6f) + Vector2.up * Random.Range(1.5f, 4.5f), Random.Range(1.6f, 3f), square, 63);
                p.gravity = 13f; p.collides = true; p.bounces = 1; p.restitution = 0.2f; p.sticks = true; p.fadeLate = true; p.spin = Random.Range(-500f, 500f); p.s0 = p.s1 = Random.Range(2.5f, 6.5f) / 32f; p.c0 = p.c1 = Shade(dirt, Random.Range(0.65f, 1.15f));
            }
            Dust(at, back + Vector2.up * 0.5f, 4);
        }

        /// <summary>Un tablón roto que sale volando.</summary>
        public static void PlankFly(Vector2 at)
        {
            ref var p = ref I.New(at, new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(1f, 4f)), Random.Range(2f, 3.4f), GadgetArt.Post(), 62);
            p.gravity = 13f; p.collides = true; p.bounces = 1; p.restitution = 0.3f; p.sticks = true; p.fadeLate = true; p.spin = Random.Range(-600f, 600f); p.rot = Random.Range(0f, 360f); p.s0 = p.s1 = 0.9f;
        }

        /// <summary>Espumarajos de la rabiosa.</summary>
        public static void Froth(Vector2 at, float dir)
        {
            ref var p = ref I.New(at + Random.insideUnitCircle * 0.05f, new Vector2(-dir * Random.Range(0.6f, 2f), Random.Range(0.2f, 1.8f)), Random.Range(0.4f, 0.8f), Random.value < 0.5f ? Ring() : square, 64);
            p.gravity = 5f; p.drag = 1f; p.s0 = Random.Range(0.13f, 0.24f) * (p.sr.sprite == square ? 0.55f : 1f); p.s1 = 0.02f; p.c0 = new Color(1f, 1f, 0.96f, 1f); p.c1 = new Color(0.9f, 0.97f, 0.95f, 0.5f);
        }

        /// <summary>Goterones de sudor frío.</summary>
        public static void Sweat(Vector2 head)
        {
            float s = Random.value < 0.5f ? -1f : 1f;
            LiquidSpray.Water.Drop(head + new Vector2(s * 0.2f, 0f), new Vector2(s * Random.Range(0.8f, 1.6f), Random.Range(1.4f, 2.4f)), Random.Range(0.035f, 0.055f), 0.7f, 0.1f, 10f);
        }

        /// <summary>El arco que deja el palo en el aire (de un ángulo a otro, en grados).</summary>
        public static void SwingArc(Vector2 hand, float a0, float a1, float r)
        {
            for (int i = 0; i < 12; i++)
            {
                float k = i / 11f, a = Mathf.Lerp(a0, a1, k) * Mathf.Deg2Rad; Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                ref var p = ref I.New(hand + d * r, new Vector2(-d.y, d.x) * Mathf.Sign(a1 - a0) * 1.5f, 0.12f + 0.14f * k, square, 59); Shine(ref p);
                p.s0 = Mathf.Lerp(0.05f, 0.2f, k); p.s1 = 0.02f; p.rot = Mathf.Lerp(a0, a1, k); p.c0 = new Color(1f, 0.98f, 0.88f, 0.35f + 0.5f * k); p.c1 = new Color(1f, 0.95f, 0.8f, 0f);
            }
        }
    }
}
