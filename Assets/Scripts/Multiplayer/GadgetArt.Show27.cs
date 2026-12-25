using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.27 — Paloma gorda con gorra, obús, queso con aureola, martillo neumático, lengua, cuerno de luz y charco ácido (32 píxeles por unidad).</summary>
    public static partial class GadgetArt
    {
        private static readonly Color32 Plume = Pix.Hex(0x9aa3b2), PlumeHi = Pix.Hex(0xc9d0da), PlumeLo = Pix.Hex(0x666e80), Cap = Pix.Hex(0x7a4a2a), CapHi = Pix.Hex(0xa87044), CapLo = Pix.Hex(0x4c2c18),
            Yel = Pix.Hex(0xf2bb2e), YelHi = Pix.Hex(0xffe07a), YelLo = Pix.Hex(0xb57a1c), Cheddar = Pix.Hex(0xf5c23a), CheddarHi = Pix.Hex(0xffe795), CheddarLo = Pix.Hex(0xc98a22);

        /// <summary>La paloma (mira a la derecha). 0 = alas arriba, 1 = en medio, 2 = abajo.</summary>
        public static Sprite FatPigeon(int frame) => Get(2700 + Mathf.Abs(frame) % 3, () =>
        {
            int f = Mathf.Abs(frame) % 3; var p = new Pix(50, 44); const float cy = 19f;
            p.Poly(PlumeLo, 1f, 17f, 1f, 23f, 14f, 24f, 14f, 16f); p.Poly(Plume, 2f, 20f, 2f, 23f, 13f, 24f, 13f, 19f); p.VLine(4, 17, 22, PlumeLo);   // la cola
            for (int y = 0; y < 44; y++) for (int x = 0; x < 50; x++)
                {
                    float u = (x - 21f) / 13.5f, v = (y - cy) / 10.5f; if (u * u + v * v > 1f) continue; float l = -u * 0.25f + v * 0.9f + (Pix.Bayer(x, y) - 0.5f) * 0.2f; p.Set(x, y, l > 0.45f ? PlumeHi : l < -0.4f ? PlumeLo : Plume);
                }
            p.Ellipse(32f, 24f, 5.5f, 6f, Pix.Hex(0x4f8a76)); p.Ellipse(33f, 22f, 4f, 3f, Pix.Hex(0x7a5a96));   // el cuello tornasolado
            p.Ellipse(36f, 30f, 6f, 5.6f, Plume); p.Ellipse(35f, 32f, 4f, 3f, PlumeHi);
            p.Poly(Pix.Hex(0xf0933a), 41f, 31f, 41f, 27f, 47f, 28f); p.Set(41, 31, White);
            // gorra de piloto con sus gafas
            p.Ellipse(35.5f, 34f, 6.4f, 4.2f, Cap); p.Ellipse(34f, 35.6f, 4f, 1.8f, CapHi); p.Rect(30, 26, 3, 8, Cap); p.Rect(29, 25, 3, 3, CapLo); p.HLine(30, 41, 32, CapLo); p.Rect(37, 33, 5, 4, Gold); p.Rect(38, 34, 3, 2, Pix.Hex(0x9fe0f2));
            p.Rect(38, 29, 3, 2, White); p.Set(40, 29, Ink); p.HLine(37, 41, 31, Ink);   // cara de estar de vuelta de todo
            for (int i = 0; i < 2; i++) { int x = 18 + i * 6; p.VLine(x, 5, 9, Pix.Hex(0xd8685a)); p.HLine(x - 1, x + 2, 5, Pix.Hex(0xd8685a)); }
            float ty = f == 0 ? 41f : f == 1 ? 27f : 5f, tx = f == 1 ? 3f : 9f;   // el ala
            p.Poly(PlumeLo, 13f, cy + 2f, 27f, cy + 3f, tx + 7f, ty, tx, ty - (f == 2 ? -2f : 2f)); p.Poly(Plume, 15f, cy + 3f, 26f, cy + 4f, tx + 7f, ty - (f == 2 ? -3f : 1f), tx + 3f, ty); p.Line(tx + 2f, ty, 16f, cy + 3f, PlumeHi, 1); p.Line(tx + 6f, ty, 22f, cy + 4f, Pix.Hex(0x4a5162), 1);
            p.Outline(Ink); return p;
        }, 0.45f, 0.42f);
        /// <summary>La bomba que lleva entre las patas.</summary>
        public static Sprite BirdBomb() => Get(2704, () =>
        {
            var p = new Pix(19, 23); p.Ellipse(9f, 8f, 8f, 8f, Pix.Hex(0x2c2e38)); p.Ellipse(7f, 10f, 4.6f, 4.2f, Pix.Hex(0x4a4d5a)); p.Ellipse(5.8f, 11.4f, 1.8f, 1.6f, White); p.Rect(7, 15, 5, 3, Iron); p.HLine(7, 11, 17, IronHi);
            p.Line(9f, 18f, 13f, 21f, Wood, 1); p.Set(14, 21, YelHi); p.Set(13, 22, Red); p.Outline(Ink); return p;
        }, 0.5f, 0.4f);
        public static Sprite Feather() => Get(2705, () => { var p = new Pix(12, 6); p.Ellipse(6f, 3f, 5f, 1.7f, Plume); p.HLine(3, 10, 3, PlumeHi); p.HLine(1, 9, 2, PlumeLo); p.Outline(Ink); return p; }, 0.5f, 0.5f);

        /// <summary>El obús del mortero (mira a la derecha).</summary>
        public static Sprite Shell() => Get(2710, () =>
        {
            var p = new Pix(32, 17);
            p.Poly(IronLo, 1f, 15f, 7f, 9f, 12f, 9f, 6f, 15f); p.Poly(IronLo, 1f, 1f, 7f, 7f, 12f, 7f, 6f, 1f); p.Rect(3, 7, 7, 3, Iron); p.HLine(3, 9, 9, IronHi);
            for (int x = 9; x < 31; x++)
            {
                float h = x < 14 ? 2.5f + (x - 9) * 0.8f : 6.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Max(0f, x - 19f) / 12f, 2f)));
                for (int y = Mathf.CeilToInt(8f - h); y <= Mathf.FloorToInt(8f + h); y++) { bool band = x is 17 or 18 or 19, tip = x > 27; float v = (y - 8f) / 6f; Color32 a = band ? Red : tip ? Gold : Olive, hi = band ? RedHi : tip ? GoldHi : OliveHi, lo = band ? RedLo : tip ? GoldLo : OliveLo; p.Set(x, y, v > 0.4f ? hi : v < -0.4f ? lo : a); }
            }
            p.Outline(Ink); return p;
        }, 0.5f, 0.5f);
        /// <summary>«Va por ahí arriba».</summary>
        public static Sprite SkyArrow() => Get(2711, () => { var p = new Pix(19, 21); p.Poly(Red, 9.5f, 20f, 1f, 9f, 18f, 9f); p.Rect(6, 1, 7, 9, Red); p.Rect(6, 1, 2, 9, RedHi); p.Line(3f, 10f, 9f, 18f, RedHi, 1); p.Outline(White); p.Outline(Ink); return p; }, 0.5f, 1f);
        /// <summary>Sombra blanda, tumbada en el suelo.</summary>
        public static Sprite Shade() => Get(2712, () => { var p = new Pix(48, 10); for (int y = 0; y < 10; y++) for (int x = 0; x < 48; x++) { float u = (x - 23.5f) / 24f, v = (y - 4.5f) / 5f, d = u * u + v * v; if (d < 1f) p.P[y * 48 + x] = new Color32(8, 6, 12, (byte)(255f * Mathf.Min(1f, (1f - d) * 1.8f))); } return p; }, 0.5f, 0.5f);

        /// <summary>El queso santo, bien grande.</summary>
        public static Sprite BigCheese() => Get(2720, () =>
        {
            var p = new Pix(40, 32); p.Poly(CheddarLo, 2f, 2f, 37f, 2f, 37f, 14f, 2f, 14f); p.Poly(Cheddar, 2f, 4f, 37f, 4f, 37f, 15f, 2f, 15f); p.Poly(CheddarHi, 2f, 15f, 37f, 15f, 30f, 29f); p.Poly(Pix.Hex(0xfff3c0), 6f, 16f, 30f, 28f, 29f, 24f, 11f, 16f);
            foreach (var (x, y, r) in new[] { (9f, 8f, 3f), (20f, 10f, 2.2f), (29f, 7f, 3.4f), (15f, 5f, 1.6f), (27f, 20f, 2.2f) }) { p.Ellipse(x, y, r, r, CheddarLo); p.Ellipse(x + 0.5f, y - 0.6f, r * 0.7f, r * 0.7f, Pix.Hex(0x9c6418)); }
            p.Outline(Ink); return p;
        }, 0.5f, 0.45f);
        public static Sprite Halo() => Get(2721, () =>
        {
            var p = new Pix(40, 15); for (int y = 0; y < 15; y++) for (int x = 0; x < 40; x++) { float u = (x - 19.5f) / 19f, v = (y - 7f) / 6.6f, d = u * u + v * v, w = (x - 19.5f) / 14.5f, z = (y - 7f) / 3.6f; if (d <= 1f && w * w + z * z > 1f) p.Set(x, y, y > 7 ? GoldHi : Gold); }
            return p;
        }, 0.5f, 0.5f);
        /// <summary>Un rayo de luz: estrecho abajo (pivote), ancho y apagado arriba.</summary>
        public static Sprite Ray() => Get(2722, () =>
        {
            var p = new Pix(48, 160); for (int y = 0; y < 160; y++) { float k = y / 159f, h = 2f + 21f * k; for (int x = 0; x < 48; x++) { float d = Mathf.Abs(x - 23.5f) / h; if (d < 1f) p.P[y * 48 + x] = new Color32(255, 230, 150, (byte)(150f * (1f - d * d) * (1f - k) * Mathf.Min(1f, 0.35f + k * 5f))); } }
            return p;
        }, 0.5f, 0f);

        /// <summary>Martillo neumático. Se agarra por las asas (pivote) y la punta queda abajo.</summary>
        public const float HammerTip = 1.12f;
        public static Sprite Hammer() => Get(2730, () =>
        {
            var p = new Pix(30, 44); p.Rect(1, 37, 28, 4, Iron); p.HLine(1, 28, 40, IronHi); p.Rect(1, 36, 6, 6, Ink); p.Rect(23, 36, 6, 6, Ink); p.Rect(2, 38, 4, 3, Red); p.Rect(24, 38, 4, 3, Red); p.Rect(12, 33, 6, 5, IronLo);
            p.Rect(8, 16, 14, 18, Yel); p.Rect(8, 16, 3, 18, YelHi); p.Rect(19, 16, 3, 18, YelLo); p.Rect(8, 27, 14, 3, Ink); for (int i = 0; i < 4; i++) p.Line(8 + i * 4, 21, 11 + i * 4, 25, Ink, 1);
            p.Rect(10, 12, 10, 4, IronLo); p.HLine(10, 19, 15, Iron); p.Rect(13, 4, 4, 8, Iron); p.VLine(13, 4, 11, IronHi); p.Poly(IronHi, 12f, 5f, 18f, 5f, 15f, 0f); p.Outline(Ink); return p;
        }, 0.5f, 38f / 44f);

        /// <summary>La lengua fuera (cuelga de su pivote).</summary>
        public static Sprite Tongue() => Get(2740, () => { var p = new Pix(8, 11); p.Rect(2, 3, 4, 7, Pix.Hex(0xe8648c)); p.Ellipse(3.5f, 3f, 2.4f, 2.4f, Pix.Hex(0xe8648c)); p.VLine(3, 3, 8, Pix.Hex(0xb03c64)); p.Set(4, 1, Pix.Hex(0xffa8c0)); p.Outline(Ink); return p; }, 0.5f, 0.9f);

        private static readonly Color32 Acid = Pix.Hex(0xb4e03a), AcidHi = Pix.Hex(0xeeffa8), AcidLo = Pix.Hex(0x6d9420);
        public static Sprite AcidPool(int k) => Get(2750 + Mathf.Abs(k) % 3, () =>
        {
            int i = Mathf.Abs(k) % 3; var p = new Pix(34, 8); p.Ellipse(16f, 3.4f, 14.5f, 3f, Pix.Hex(0x3a301c)); p.Ellipse(16f, 4f, 12.5f, 2.4f, AcidLo); p.Ellipse(16f, 4.4f, 11f, 1.8f, Acid); p.HLine(9 + i * 3, 14 + i * 3, 5, AcidHi); p.Set(20 - i * 4, 4, AcidHi); return p;
        }, 0.5f, 0.5f);
    }
}
