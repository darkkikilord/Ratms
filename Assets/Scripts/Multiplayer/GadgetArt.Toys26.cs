using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.26 — Globo gordo, cañón de circo, carro del súper, collar, atril, micro y tomates (32 píxeles por unidad, miran a la derecha).</summary>
    public static partial class GadgetArt
    {
        private static readonly Color32 Gold = Pix.Hex(0xe0ae3c), GoldHi = Pix.Hex(0xffe08a), GoldLo = Pix.Hex(0x8a6220), Gun = Pix.Hex(0x4a4d5a), GunHi = Pix.Hex(0x7d8194), GunLo = Pix.Hex(0x2c2e38);

        /// <summary>El globo, hinchado del todo. Se agarra por el nudo.</summary>
        public static Sprite Balloon() => Get(2600, () =>
        {
            var p = new Pix(44, 56); const float cx = 21.5f, cy = 32f;
            for (int y = 0; y < 56; y++) for (int x = 0; x < 44; x++)
                {
                    float ry = y < cy ? 23f : 20.5f, rx = 18.5f * (y < cy ? 1f - 0.22f * Mathf.Pow((cy - y) / 23f, 2f) : 1f), u = (x - cx) / rx, v = (y - cy) / ry; if (u * u + v * v > 1f) continue;
                    float l = -u * 0.55f + v * 0.65f, q = l + (Pix.Bayer(x, y) - 0.5f) * 0.22f; p.Set(x, y, q > 0.42f ? RedHi : q < -0.38f ? RedLo : Red);
                }
            p.Ellipse(13.5f, 41f, 3.4f, 5f, Pix.Hex(0xffc4b4)); p.Ellipse(12.8f, 43f, 1.6f, 2.2f, White); p.Ellipse(31f, 21f, 1.6f, 3f, Pix.Hex(0xa62e26));
            p.Poly(RedLo, 17f, 3f, 26f, 3f, 21.5f, 11f); p.Rect(19, 7, 5, 2, Red); p.Outline(Ink); return p;
        }, 0.49f, 5f / 56f);
        /// <summary>Un jirón de goma.</summary>
        public static Sprite Rag(int i) => Get(2602 + (i & 3), () =>
        {
            var p = new Pix(11, 9); int k = i & 3; p.Poly(k % 2 == 0 ? Red : RedHi, 1f, 1f + k, 9f, 2f, 7f - k, 7f, 3f, 6f); p.Set(4, 4, RedHi); p.Outline(Ink); return p;
        }, 0.5f, 0.5f);

        // ---- cañón de circo ----
        /// <summary>El tubo (sin cureña). Gira por el eje de la rueda; la boca está a <see cref="CannonMouth"/>.</summary>
        public const float CannonMouth = 1.16f;
        public static Sprite CannonBarrel() => Get(2610, () =>
        {
            var p = new Pix(62, 38); const float cy = 18.5f;
            for (int x = 3; x < 59; x++)
            {
                float h = x < 9 ? 6f + (x - 3) * 1.1f : x > 50 ? 16.4f : 12.6f + (x - 9) * 0.035f; bool ring = x is > 50 or (> 15 and < 20) or (> 36 and < 41);
                for (int y = Mathf.CeilToInt(cy - h); y <= Mathf.FloorToInt(cy + h); y++)
                {
                    float v = (y - cy) / h + (Pix.Bayer(x, y) - 0.5f) * 0.12f; Color32 a = ring ? Gold : Gun, hi = ring ? GoldHi : GunHi, lo = ring ? GoldLo : GunLo; if (x > 50) { a = Red; hi = RedHi; lo = RedLo; }
                    p.Set(x, y, v > 0.45f ? hi : v < -0.42f ? lo : a);
                }
            }
            // la estrella del circo
            var s = new float[20]; for (int i = 0; i < 10; i++) { float a = Mathf.PI * (0.5f + i * 0.2f), r = i % 2 == 0 ? 7f : 2.9f; s[i * 2] = 28.5f + Mathf.Cos(a) * r; s[i * 2 + 1] = cy + Mathf.Sin(a) * r; } p.Poly(GoldHi, s);
            p.Rect(0, 17, 4, 4, Gun); p.Rect(56, 7, 3, 23, RedLo); p.Outline(Ink); return p;
        }, 19f / 62f, 18.5f / 38f);
        public static Sprite CannonWheel() => Get(2611, () =>
        {
            var p = new Pix(29, 29); p.Ellipse(14f, 14f, 13f, 13f, Ink); p.Ring(14f, 14f, 11.4f, 3f, Wood); p.Ring(14f, 14f, 12.4f, 1f, WoodHi);
            for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 4f; p.Line(14f - Mathf.Cos(a) * 10f, 14f - Mathf.Sin(a) * 10f, 14f + Mathf.Cos(a) * 10f, 14f + Mathf.Sin(a) * 10f, i % 2 == 0 ? Wood : WoodLo, 3); }
            p.Ball(14f, 14f, 3.6f, 3.6f, Gold); return p;
        }, 0.5f, 0.5f);
        /// <summary>La cureña: el madero que arrastra por detrás.</summary>
        public static Sprite CannonTrail() => Get(2612, () =>
        {
            var p = new Pix(34, 18); p.Poly(WoodLo, 1f, 1f, 7f, 1f, 33f, 11f, 30f, 17f); p.Poly(Wood, 2f, 3f, 7f, 3f, 32f, 13f, 30f, 16f); p.Line(6f, 5f, 28f, 14f, WoodHi); p.Rect(1, 1, 5, 4, Iron); p.Outline(Ink); return p;
        }, 30f / 34f, 13f / 18f);

        // ---- carro del súper ----
        private static Pix Trolley(bool front)
        {
            var p = new Pix(56, 40); Color32 wire = front ? IronHi : Iron, dim = front ? Iron : IronLo;
            float L(float y) => 10f - (y - 12f) * 0.16f; float R(float y) => 43f + (y - 12f) * 0.3f; int off = front ? 0 : 2;
            for (int i = 0; i <= 8; i++) { float f = i / 8f; p.Line(Mathf.Lerp(L(12), R(12), f) + off, 12 + off, Mathf.Lerp(L(31), R(31), f) + off, 31 + off, i % 8 == 0 ? wire : dim, front && i % 8 == 0 ? 2 : 1); }
            foreach (int y in new[] { 12, 18, 24, 31 }) p.Line(L(y) + off, y + off, R(y) + off, y + off, wire, y is 31 or 12 ? 2 : 1);
            if (front)
            {
                p.Line(L(31), 31, 2f, 36f, Iron, 2); p.Rect(0, 35, 7, 3, Red); p.Rect(0, 37, 7, 1, RedHi);   // el manillar
                p.Rect(18, 12, 20, 9, Red); p.Rect(18, 20, 20, 1, RedHi); p.Text("-50", 20, 13, White);     // la oferta
                p.Line(13f, 12f, 10f, 6f, Iron, 2); p.Line(41f, 12f, 43f, 6f, Iron, 2); p.Line(10f, 7f, 43f, 7f, IronLo, 2);
            }
            p.Outline(Ink); return p;
        }
        public static Sprite Cart(bool front) => Get(front ? 2620 : 2621, () => Trolley(front), 0.48f, 0f);
        public static Sprite CartWheel() => Get(2622, () => { var p = new Pix(12, 12); p.Ellipse(5.5f, 5.5f, 5f, 5f, Ink); p.Ellipse(5.5f, 5.5f, 3f, 3f, Iron); p.Rect(5, 2, 1, 7, IronHi); p.Set(5, 5, Ink); return p; }, 0.5f, 0.5f);

        /// <summary>Collar de perro con su chapa.</summary>
        public static Sprite Collar() => Get(2630, () =>
        {
            var p = new Pix(18, 13); p.Rect(1, 6, 16, 5, Red); p.Rect(1, 10, 16, 1, RedHi); p.Rect(1, 6, 16, 1, RedLo); for (int x = 3; x < 16; x += 4) p.Poly(IronHi, x, 10f, x + 2f, 10f, x + 1f, 12.6f); p.Ball(8.5f, 3.5f, 2.8f, 2.8f, Gold); p.Outline(Ink); return p;
        }, 0.5f, 8f / 13f);

        // ---- mitin ----
        public static Sprite Podium() => Get(2640, () =>
        {
            var p = new Pix(38, 36); p.Poly(WoodLo, 6f, 1f, 32f, 1f, 35f, 27f, 3f, 27f); p.Planks(6, 2, 26, 24, Wood, 7, true, 3, false); p.Rect(1, 26, 36, 5, WoodHi); p.Rect(1, 26, 36, 1, WoodLo); p.Rect(4, 1, 30, 3, WoodLo);
            p.Ellipse(18.5f, 15f, 8.6f, 8.6f, Ink); p.Ellipse(18.5f, 15f, 7.4f, 7.4f, Cream);   // el escudo: una rata sonriente
            p.Ellipse(14f, 20f, 2.6f, 2.6f, Red); p.Ellipse(23f, 20f, 2.6f, 2.6f, Red); p.Ellipse(18.5f, 15f, 5f, 4.6f, Red); p.Rect(16, 16, 2, 2, Ink); p.Rect(20, 16, 2, 2, Ink); p.HLine(16, 21, 12, Ink); p.Rect(18, 10, 2, 2, White);
            p.Outline(Ink); return p;
        }, 0.5f, 1f / 36f);
        public static Sprite Mic() => Get(2641, () => { var p = new Pix(14, 18); p.Line(11f, 0f, 7f, 10f, Iron, 1); p.Ball(4.5f, 13f, 3.4f, 3.4f, IronHi); p.Set(3, 14, IronHi); p.Set(5, 12, Ink); p.Set(3, 12, Ink); p.Set(6, 14, Ink); p.Outline(Ink); return p; }, 11f / 14f, 0f);
        public static Sprite Tomato() => Get(2642, () => { var p = new Pix(13, 13); p.Ball(6f, 5.5f, 5f, 4.6f, Red); p.Set(4, 8, Pix.Hex(0xffc4b4)); p.Rect(5, 10, 3, 1, OliveHi); p.Set(4, 9, Olive); p.Set(8, 9, Olive); p.Set(6, 11, OliveLo); p.Outline(Ink); return p; }, 0.5f, 0.5f);
        public static Sprite Splat(int i) => Get(2644 + (i & 3), () =>
        {
            var p = new Pix(20, 20); p.Ellipse(9.5f, 11f, 5.4f, 4.6f, Red); for (int k = 0; k < 7; k++) { float a = k * 0.9f + i, r = 5f + Pix.Hash(k, i, 26) * 4f; p.Ellipse(9.5f + Mathf.Cos(a) * r, 11f + Mathf.Sin(a) * r, 1.6f, 1.4f, Red); }
            p.Rect(7 + (i & 3), 3, 2, 6, Red); p.Rect(12, 5, 1, 5, RedLo); p.Ellipse(8.5f, 12f, 2.4f, 1.8f, RedHi); p.Set(10, 10, GoldHi); p.Set(7, 11, GoldHi); p.Set(11, 13, GoldHi); p.Outline(RedLo); return p;
        }, 0.5f, 0.5f);
        public static Sprite Sign(int i) => Get(2650 + (i & 1), () =>
        {
            var p = new Pix(26, 26); p.Rect(12, 0, 3, 12, Wood); p.Rect(1, 11, 24, 14, Cream); p.Rect(1, 11, 24, 1, CreamLo); if ((i & 1) == 0) p.Text("SI!", 5, 14, Red); else { p.Ellipse(12.5f, 17.5f, 4.5f, 4.5f, Red); p.Poly(Red, 5f, 19f, 20f, 19f, 12.5f, 12f); }
            p.Outline(Ink); return p;
        }, 0.5f, 0f);
    }
}
