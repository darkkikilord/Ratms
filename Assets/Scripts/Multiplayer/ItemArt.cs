using Ratms.World;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.23 — Barriles, cajas, paracaídas, garfio y moscas, dibujados a tamaño de rata (32 píxeles por unidad).</summary>
    public static class ItemArt
    {
        private static readonly Color32 Ink = Pix.Hex(0x17110f), Red = Pix.Hex(0xb03428), RedHi = Pix.Hex(0xe0634a), RedLo = Pix.Hex(0x6f1e1c), Iron = Pix.Hex(0x767a86), IronHi = Pix.Hex(0xb9bfca), IronLo = Pix.Hex(0x43454f),
            Wood = Pix.Hex(0xb98a50), WoodHi = Pix.Hex(0xdcb278), WoodLo = Pix.Hex(0x7c5530), Yel = Pix.Hex(0xf2c53a), Cream = Pix.Hex(0xf4ead2);
        private static Sprite barrel, lid, crate, health, crateLid, healthLid, chute, hook, cross, beam, fly; private static readonly Sprite[] staves = new Sprite[4];

        private static Sprite Done(Pix p, float px, float py) => SceneryTex.Sprite(p, 32f, new Vector2(px, py));

        /// <summary>Bidón de gasolina, con la pivotada en el centro (rueda).</summary>
        public static Sprite Barrel()
        {
            if (barrel != null) return barrel;
            const int w = 24, h = 28; var p = new Pix(w, h);
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    if ((y < 3 || y > h - 4) && (x < 2 || x > w - 3)) continue;
                    float u = (x - 1) / (float)(w - 3); bool hoop = y is 2 or 3 or 10 or 11 or 18 or 19 or 25 or 24;
                    Color32 a = hoop ? Iron : Red, hi = hoop ? IronHi : RedHi, lo = hoop ? IronLo : RedLo;
                    Color32 c = u < 0.12f ? lo : u < 0.2f ? a : u < 0.34f ? hi : u < 0.68f ? a : u < 0.86f ? Pix.Mix(a, lo, 0.55f) : lo;
                    if (!hoop && Pix.Noise(x * 0.4f, y * 0.4f, 7) > 0.74f) c = Pix.Mix(c, Pix.Hex(0x7a4a24), 0.6f);   // óxido
                    p.Set(x, y, c);
                }
            // Rombo de peligro con su llama
            for (int y = -5; y <= 5; y++) for (int x = -5; x <= 5; x++) { int m = Mathf.Abs(x) + Mathf.Abs(y); if (m <= 5) p.Set(12 + x, 14 + y, m == 5 ? Ink : Yel); }
            p.Rect(11, 11, 3, 3, Ink); p.Rect(11, 14, 2, 2, Ink); p.Set(12, 16, Ink); p.Set(12, 12, Pix.Hex(0xe8622a));
            p.Rect(15, 26, 4, 2, IronLo); p.Outline(Ink);
            return barrel = Done(p, 0.5f, 0.5f);
        }
        public static Sprite Lid()
        {
            if (lid != null) return lid;
            var p = new Pix(20, 8); p.Ellipse(9.5f, 3.5f, 9f, 3.2f, IronLo); p.Ellipse(9.5f, 4.2f, 8f, 2.4f, Iron); p.HLine(4, 11, 5, IronHi); p.Rect(13, 4, 3, 2, Ink); p.Outline(Ink);
            return lid = Done(p, 0.5f, 0.5f);
        }
        public static Sprite Stave(int i)
        {
            i = Mathf.Abs(i) % 4; if (staves[i] != null) return staves[i];
            int w = i switch { 0 => 7, 1 => 10, 2 => 5, _ => 13 }, h = i switch { 0 => 14, 1 => 8, 2 => 10, _ => 5 };
            var p = new Pix(w, h);
            for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++)
                {
                    if (Pix.Hash(x, y, i) > 0.72f && (x == 1 || y == 1 || x == w - 2 || y == h - 2)) continue;   // borde roto
                    bool iron = i == 3 || y is 4 or 5; p.Set(x, y, x == 1 || y == h - 2 ? iron ? IronHi : RedHi : x >= w - 3 ? iron ? IronLo : RedLo : iron ? Iron : Red);
                }
            p.Outline(Ink); return staves[i] = Done(p, 0.5f, 0.5f);
        }

        public static Sprite Crate(bool med)
        {
            ref var s = ref med ? ref health : ref crate; if (s != null) return s;
            const int w = 26, h = 21; var p = new Pix(w, h); Color32 a = med ? Cream : Wood, hi = med ? Pix.Hex(0xffffff) : WoodHi, lo = med ? Pix.Hex(0xb8ab92) : WoodLo;
            p.Rect(1, 1, w - 2, h - 2, a);
            for (int k = 0; k < 4; k++) { p.HLine(1, w - 2, 1 + k * 5, lo); p.HLine(1, w - 2, 4 + k * 5, hi); for (int x = 3; x < w - 3; x++) if (Pix.Hash(x / 3, k, 3) > 0.7f) p.Set(x, 3 + k * 5, Pix.Mix(a, lo, 0.5f)); }
            p.Rect(1, 1, 3, h - 2, Pix.Mix(a, lo, 0.35f)); p.Rect(w - 4, 1, 3, h - 2, Pix.Mix(a, lo, 0.55f)); p.VLine(4, 1, h - 2, lo); p.VLine(w - 5, 1, h - 2, lo);
            foreach (int x in new[] { 1, w - 4 }) foreach (int y in new[] { 1, h - 4 }) { p.Rect(x, y, 3, 3, Iron); p.Set(x, y + 2, IronHi); p.Set(x + 1, y + 1, Ink); }
            if (med) { p.Rect(11, 4, 4, 12, Pix.Hex(0xd23030)); p.Rect(7, 8, 12, 4, Pix.Hex(0xd23030)); p.HLine(7, 18, 11, Pix.Hex(0xf06a58)); }
            else { p.Poly(Pix.Hex(0x8e2620), 13f, 17f, 15f, 12f, 20f, 12f, 16f, 9f, 18f, 4f, 13f, 7f, 8f, 4f, 10f, 9f, 6f, 12f, 11f, 12f); p.Rect(12, 9, 3, 3, Yel); }
            p.Outline(Ink); return s = Done(p, 0.5f, 0f);
        }
        public static Sprite CrateLid(bool med)
        {
            ref var s = ref med ? ref healthLid : ref crateLid; if (s != null) return s;
            var p = new Pix(28, 6); p.Rect(1, 1, 26, 4, med ? Cream : Wood); p.HLine(1, 26, 4, med ? Pix.Hex(0xffffff) : WoodHi); p.HLine(1, 26, 1, WoodLo); p.Rect(3, 1, 3, 4, Iron); p.Rect(22, 1, 3, 4, Iron); p.Outline(Ink);
            return s = Done(p, 0.5f, 0.5f);
        }

        /// <summary>Paracaídas a rayas con sus cuerdas. El pivote, donde se juntan.</summary>
        public static Sprite Chute()
        {
            if (chute != null) return chute;
            const int w = 58, h = 50; var p = new Pix(w, h); float cx = 28.5f;
            foreach (float x in new[] { 3f, 16f, 28.5f, 41f, 54f }) p.Line(x, 27f, cx, 1f, Pix.Hex(0x3a332c));
            for (int x = 1; x < w - 1; x++)
            {
                float u = (x - cx) / 28f, top = 27f + 20f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)); int k = Mathf.Clamp((int)((u + 1f) * 3.5f), 0, 6);
                float inK = Mathf.Repeat((u + 1f) * 3.5f, 1f), low = 26f + 3.2f * Mathf.Sin(inK * Mathf.PI);
                Color32 a = k % 2 == 0 ? Pix.Hex(0xd8382e) : Cream;
                for (int y = Mathf.CeilToInt(low); y < top; y++) p.Set(x, y, inK < 0.09f ? Pix.Mul(a, 0.62f) : y > top - 4f ? Pix.Mix(a, Pix.Hex(0xffffff), 0.35f) : y < low + 4f ? Pix.Mul(a, 0.7f) : u > 0.35f ? Pix.Mul(a, 0.84f) : a);
            }
            p.Outline(Ink); return chute = Done(p, 0.5f, 0.02f);
        }

        /// <summary>Garfio de tres puntas mirando hacia arriba (el ojo, abajo, donde va la cuerda).</summary>
        public static Sprite Hook()
        {
            if (hook != null) return hook;
            var p = new Pix(17, 18);
            p.Rect(7, 3, 3, 12, Iron); p.VLine(7, 3, 14, IronHi); p.Rect(7, 1, 3, 3, IronLo); p.Set(8, 2, default);
            for (int s = -1; s <= 1; s += 2) { p.Line(8f + s, 5f, 8f + s * 5f, 8f, Iron, 2); p.Line(8f + s * 5f, 8f, 8f + s * 6f, 13f, Iron, 2); p.Set(8 + s * 6, 14, IronHi); }
            p.Rect(7, 14, 3, 2, IronHi); p.Outline(Ink); return hook = Done(p, 0.5f, 0.08f);
        }

        /// <summary>Cruz roja del botiquín, grande.</summary>
        public static Sprite Cross()
        {
            if (cross != null) return cross;
            var p = new Pix(22, 22); p.Rect(8, 2, 6, 18, Pix.Hex(0xd23030)); p.Rect(2, 8, 18, 6, Pix.Hex(0xd23030)); p.HLine(2, 19, 13, Pix.Hex(0xf47a66)); p.HLine(8, 13, 19, Pix.Hex(0xf47a66)); p.HLine(2, 19, 8, Pix.Hex(0x8e1c20)); p.Outline(Cream);
            return cross = Done(p, 0.5f, 0.5f);
        }

        /// <summary>El haz de luz que sale de la caja abierta.</summary>
        public static Sprite Beam()
        {
            if (beam != null) return beam;
            const int w = 64, h = 64; var p = new Pix(w, h);
            for (int y = 0; y < h; y++) { float v = y / (h - 1f), half = 9f + v * 22f; for (int x = 0; x < w; x++) { float u = Mathf.Abs(x - 31.5f) / half; if (u >= 1f) continue; float a = (1f - v) * (1f - u * u) * (Mathf.Sin(x * 0.9f / (1f + v)) > 0.2f ? 0.75f : 0.5f); p.Set(x, y, new Color32(255, 236, 160, (byte)(200 * a))); } }
            return beam = Done(p, 0.5f, 0f);
        }
        public static Sprite Fly()
        {
            if (fly != null) return fly;
            var p = new Pix(4, 3); p.Rect(1, 0, 2, 2, Pix.Hex(0x14121c)); p.Set(0, 2, new Color32(210, 220, 235, 170)); p.Set(3, 2, new Color32(210, 220, 235, 170));
            return fly = Done(p, 0.5f, 0.5f);
        }
    }
}
