using System.Collections.Generic;
using Ratms.World;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.24 — Misil, lapa, mina, meteorito, bolso, bastón, chaleco de dinamita, pasarela, sacos y puntales (32 píxeles por unidad).</summary>
    public static partial class GadgetArt
    {
        private static readonly Color32 Ink = Pix.Hex(0x17110f), White = Pix.Hex(0xfffaf0), Cream = Pix.Hex(0xe9e2cf), CreamLo = Pix.Hex(0xa89e8a), Red = Pix.Hex(0xd23a2c), RedHi = Pix.Hex(0xf27a5c), RedLo = Pix.Hex(0x7c1f1c),
            Iron = Pix.Hex(0x6c707c), IronHi = Pix.Hex(0xaab0bd), IronLo = Pix.Hex(0x3d3f49), Olive = Pix.Hex(0x6d7440), OliveHi = Pix.Hex(0x9aa25c), OliveLo = Pix.Hex(0x434a28), Wood = Pix.Hex(0x96683a), WoodHi = Pix.Hex(0xc2915a), WoodLo = Pix.Hex(0x5f3e22),
            Rust = Pix.Hex(0xb0502e), RustHi = Pix.Hex(0xdc8252), RustLo = Pix.Hex(0x6e2c1c);
        private static readonly Dictionary<int, Sprite> made = new();
        private static Sprite Get(int key, System.Func<Pix> draw, float px, float py)
        {
            if (made.TryGetValue(key, out var s) && s != null) return s;
            return made[key] = SceneryTex.Sprite(draw(), 32f, new Vector2(px, py));
        }

        /// <summary>El teledirigido, con su ojo y sus dientes (mira a la derecha).</summary>
        public static Sprite Missile() => Get(1, () =>
        {
            var p = new Pix(36, 19);
            p.Poly(RedLo, 2f, 18f, 9f, 12f, 15f, 12f, 9f, 18f); p.Poly(RedLo, 2f, 0f, 9f, 6f, 15f, 6f, 9f, 0f); p.Poly(Red, 3f, 17f, 9f, 12f, 13f, 12f, 8f, 17f); p.Poly(Red, 3f, 1f, 9f, 6f, 13f, 6f, 8f, 1f);
            p.Rect(4, 6, 3, 7, IronLo); p.Rect(5, 6, 1, 7, Iron);
            for (int x = 7; x < 35; x++)
            {
                float h = x < 25 ? 4.4f : 4.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((x - 24f) / 11f, 2f)));
                for (int y = 9 - (int)h; y <= 9 + (int)h; y++)
                {
                    bool nose = x > 28, band = x is 11 or 12; float v = (y - 9f) / 4.5f; Color32 a = nose || band ? Red : Cream, hi = nose || band ? RedHi : White, lo = nose || band ? RedLo : CreamLo;
                    p.Set(x, y, v > 0.6f ? hi : v < -0.45f ? lo : a);
                }
            }
            p.Rect(23, 10, 4, 3, White); p.Rect(25, 10, 2, 2, Ink); p.Line(22f, 14f, 27f, 12f, Ink);   // el ojo, con mala leche
            for (int x = 21; x < 31; x++) { p.Set(x, 7, Ink); p.Set(x, 6, x % 2 == 0 ? White : Ink); }
            p.Outline(Ink); return p;
        }, 0.5f, 0.5f);

        /// <summary>La lapa: patas que se agarran y los turnos que quedan en la pantalla.</summary>
        public static Sprite Limpet(int step, bool lit, int left)
        {
            step &= 1; left = Mathf.Clamp(left, 0, 9);
            return Get(1000 + left * 4 + step * 2 + (lit ? 1 : 0), () =>
            {
                var p = new Pix(30, 24);
                for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++)
                    {
                        float a = (k - 1) * 0.75f + ((k + step) % 2 == 0 ? 0.16f : -0.16f), x0 = 14.5f + s * 7f, y0 = 11.5f + (k - 1) * 5f, x1 = x0 + s * 5f, y1 = y0 + Mathf.Sin(a) * 5f + 2f, x2 = x1 + s * 2f, y2 = y1 - 5f;
                        p.Line(x0, y0, x1, y1, Iron, 2); p.Line(x1, y1, x2, y2, IronLo, 2);
                    }
                p.Ball(14.5f, 11.5f, 9.5f, 9f, Iron); p.Ellipse(11.5f, 16f, 3.2f, 1.8f, IronHi);
                p.Rect(10, 6, 10, 11, Ink); p.Rect(11, 7, 8, 9, lit ? Pix.Hex(0x4a0c0a) : Pix.Hex(0x1e0a0a));
                p.Text(left > 0 ? left.ToString() : "?", 12, 8, lit ? Pix.Hex(0xff5a44) : Pix.Hex(0xa82a20));
                foreach (var (x, y) in new[] { (6, 7), (6, 15), (22, 7), (22, 15) }) p.Set(x, y, IronHi);
                p.Outline(Ink); return p;
            }, 0.5f, 0.5f);
        }

        /// <summary>La mina, para medio enterrarla. Con los cuernos y el piloto.</summary>
        public static Sprite Mine(bool lit, bool pressed) => Get(10 + (lit ? 1 : 0) + (pressed ? 2 : 0), () =>
        {
            var p = new Pix(28, 17); int d = pressed ? -2 : 0;
            foreach (int x in new[] { 8, 13, 18 }) { p.VLine(x, 8, 12 + d, IronHi); p.VLine(x + 1, 8, 12 + d, IronLo); p.Rect(x - 1, 12 + d, 4, 2, IronHi); }
            p.Ellipse(13.5f, 5f, 12.5f, 5.4f, OliveLo); p.Ellipse(13.5f, 6f, 11.5f, 4.4f, Olive); p.Ellipse(10f, 8f, 5f, 1.5f, OliveHi);
            for (int x = 3; x < 25; x += 4) p.Set(x, 3, OliveHi);
            p.Rect(21, 6, 3, 3, Ink); p.Rect(21, 7, 2, 2, lit ? Pix.Hex(0xff5a3c) : RedLo);
            p.Outline(Ink); return p;
        }, 0.5f, 0.1f);
        /// <summary>La tierra que la tapa (blanco: se tiñe del color del suelo).</summary>
        public static Sprite Mound() => Get(15, () =>
        {
            var p = new Pix(40, 9);
            for (int x = 0; x < 40; x++) { float u = (x - 19.5f) / 20f, h = 6.5f * (1f - u * u) + Pix.Hash(x / 2, 1, 5) * 2.2f - (Mathf.Abs(u) < 0.5f ? 1.5f : 0f); for (int y = 0; y < h; y++) p.Set(x, y, Pix.Mul(Pix.Hex(0xffffff), y > h - 1.5f ? 1f : Pix.Hash(x, y, 9) > 0.7f ? 0.62f : 0.82f)); }
            return p;
        }, 0.5f, 0.2f);

        /// <summary>Meteorito: 0 = al rojo, 1 = templado, 2 = frío.</summary>
        public static Sprite Meteor(int cold) => Get(20 + Mathf.Clamp(cold, 0, 2), () =>
        {
            var p = new Pix(34, 34); cold = Mathf.Clamp(cold, 0, 2);
            for (int y = 0; y < 34; y++) for (int x = 0; x < 34; x++)
                {
                    float dx = x - 16.5f, dy = y - 16.5f, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx), edge = 12.6f + 2.4f * Pix.Noise(a * 1.7f + 8f, 3f, 4) + 1.4f * Mathf.Sin(a * 3f + 1f); if (r > edge) continue;
                    float n = Pix.Fbm(x * 0.16f, y * 0.16f, 21), crack = Mathf.Abs(Pix.Noise(x * 0.17f, y * 0.17f, 33) - 0.5f), lightK = (-dx + dy) / 26f;
                    Color32 c = Pix.Mix(Pix.Hex(0x3a2b2a), Pix.Hex(0x8a6a58), Mathf.Clamp01(0.42f + lightK + (n - 0.5f) * 0.9f));
                    if (crack < 0.05f) c = cold == 0 ? Pix.Hex(0xffe27a) : cold == 1 ? Pix.Hex(0xe0581c) : Pix.Hex(0x1c1414); else if (crack < 0.1f && cold < 2) c = cold == 0 ? Pix.Hex(0xff8a2a) : Pix.Hex(0x7a2a18);
                    else if (cold == 0 && r > edge - 2.2f && dy < 4f) c = Pix.Hex(0xe8622a);
                    p.Set(x, y, c);
                }
            p.Outline(cold == 0 ? Pix.Hex(0x5a1c10) : Ink); return p;
        }, 0.5f, 0.5f);

        /// <summary>El bolso de la abuela (el pivote, en el asa).</summary>
        public static Sprite Bag() => Get(30, () =>
        {
            var p = new Pix(18, 22); Color32 a = Pix.Hex(0xa03a78), hi = Pix.Hex(0xd86aa8), lo = Pix.Hex(0x5f1f49);
            p.Line(5f, 11f, 6f, 19f, lo, 2); p.Line(12f, 11f, 11f, 19f, lo, 2); p.HLine(6, 12, 20, lo);
            for (int y = 1; y < 13; y++) { int w = y < 3 ? 7 : 8; for (int x = 9 - w; x < 9 + w; x++) p.Set(x, y, x < 4 ? hi : x > 13 || y < 3 ? lo : a); }
            p.HLine(2, 15, 11, hi); p.Rect(7, 9, 4, 3, Pix.Hex(0xf2c53a)); p.Set(8, 10, White); p.Outline(Ink); return p;
        }, 0.5f, 0.92f);
        public static Sprite Cane() => Get(31, () =>
        {
            var p = new Pix(12, 26); p.VLine(4, 0, 21, WoodLo); p.VLine(5, 0, 21, WoodHi); p.HLine(4, 8, 23, WoodHi); p.HLine(5, 8, 22, Wood); p.VLine(9, 19, 22, Wood); p.VLine(8, 19, 22, WoodHi); p.Rect(4, 0, 2, 2, Ink); p.Outline(Ink); return p;
        }, 0.42f, 0f);
        /// <summary>Babas de rabia, colgando del hocico.</summary>
        public static Sprite Foam(int k) => Get(34 + (k & 1), () =>
        {
            string[] a = (k & 1) == 0 ? new[] { ".wwww.w.", "wwwgwwww", "wgwwwwg.", ".wwg.w..", "..w..w..", "..w....." } : new[] { ".w.wwww.", "wwwwgwww", ".wgwwwgw", ".w.gww..", ".w..w...", "....w..." };
            var p = new Pix(8, 6); for (int y = 0; y < 6; y++) for (int x = 0; x < 8; x++) if (a[y][x] != '.') p.Set(x, 5 - y, a[y][x] == 'w' ? White : Pix.Hex(0xb9cfd0)); return p;
        }, 0.5f, 0.85f);
        /// <summary>Tres cartuchos atados: la rata-bomba.</summary>
        public static Sprite Vest() => Get(32, () =>
        {
            var p = new Pix(22, 17);
            for (int k = 0; k < 3; k++) { p.Rect(1 + k * 7, 1, 6, 13, Red); p.VLine(2 + k * 7, 1, 13, RedHi); p.VLine(6 + k * 7, 1, 13, RedLo); p.Rect(2 + k * 7, 14, 4, 1, CreamLo); }
            p.Rect(0, 4, 22, 2, Ink); p.Rect(0, 9, 22, 2, Ink); p.Rect(8, 6, 6, 5, Cream); p.Rect(10, 8, 1, 2, Red); p.Set(11, 8, Red); p.Outline(Ink); return p;
        }, 0.5f, 0.3f);
        public static Sprite Rope() => Get(33, () => { var p = new Pix(2, 4); p.Rect(0, 0, 2, 4, Pix.Hex(0x4a3b30)); p.Rect(0, 1, 1, 2, Pix.Hex(0x8a745c)); return p; }, 0.5f, 0f);

        // ---------------------------------------------------------------- obra
        /// <summary>Un píxel de la pasarela de hierro (también lo usa el terreno). x, y desde su esquina.</summary>
        public static Color32 GirderPixel(int x, int y, int w, int h)
        {
            if (x == 0 || y == 0 || x == w - 1 || y == h - 1) return Ink;
            if (y >= h - 3) return y == h - 2 ? RustHi : Rust; if (y <= 2) return y == 1 ? RustLo : Rust;
            const int B = 16; int u = x % B; if (u is 0 or 1) return u == 0 ? RustHi : RustLo;
            float k = (u - 1f) / (B - 2f) * (h - 6f); int yy = y - 3; bool up = x / B % 2 == 0; float d = Mathf.Abs(yy - (up ? k : h - 6f - k));
            return d < 1.1f ? Rust : d < 2f ? RustLo : Pix.Hex(0x2c1d1c);
        }
        public static Sprite Girder(int w, int h) => Get(40, () =>
        {
            var p = new Pix(w, h); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) p.Set(x, y, GirderPixel(x, y, w, h)); return p;
        }, 0.5f, 0.5f);
        public static Sprite Strut() => Get(41, () =>
        {
            var p = new Pix(9, 12); p.VLine(1, 0, 11, IronHi); p.VLine(2, 0, 11, Iron); p.VLine(6, 0, 11, Iron); p.VLine(7, 0, 11, IronLo); p.VLine(0, 0, 11, Ink); p.VLine(8, 0, 11, Ink);
            p.Line(3f, 0f, 5f, 5f, IronLo); p.Line(5f, 6f, 3f, 11f, IronLo); return p;
        }, 0.5f, 1f);
        public static Sprite Foot() => Get(42, () => { var p = new Pix(17, 6); p.Rect(1, 0, 15, 3, Iron); p.HLine(1, 15, 2, IronHi); p.Rect(5, 3, 7, 2, IronLo); p.Outline(Ink); return p; }, 0.5f, 0.3f);
        public static Sprite Chain() => Get(43, () => { var p = new Pix(5, 9); p.VLine(1, 1, 4, IronHi); p.VLine(3, 1, 4, IronLo); p.HLine(1, 3, 0, Iron); p.HLine(1, 3, 5, Iron); p.VLine(2, 5, 8, IronHi); return p; }, 0.5f, 0f);
        public static Sprite Balloon(int k) => Get(44 + (k & 1), () =>
        {
            var p = new Pix(26, 32); Color32 a = (k & 1) == 0 ? Red : Pix.Hex(0x3f7bd0); p.Ball(12.5f, 18f, 11.5f, 12.5f, a); p.Ellipse(8.5f, 23f, 3f, 4f, Pix.Mix(a, White, 0.6f)); p.Rect(11, 3, 4, 3, Pix.Mul(a, 0.7f));
            p.Rect(8, 15, 3, 3, Ink); p.Rect(15, 15, 3, 3, Ink); p.HLine(10, 15, 11, Ink); p.Set(9, 12, Ink); p.Set(16, 12, Ink); p.Set(8, 17, White); p.Set(15, 17, White); return p;   // con cara de esfuerzo
        }, 0.5f, 0.1f);
        public static Sprite Sack() => Get(46, () =>
        {
            var p = new Pix(17, 11); p.Rect(1, 1, 15, 9, Pix.Hex(0xaa9060)); p.HLine(2, 14, 9, Pix.Hex(0xc4aa76)); p.HLine(2, 14, 8, Pix.Hex(0xc4aa76)); p.HLine(2, 14, 1, Pix.Hex(0x6e5838));
            for (int y = 2; y < 8; y++) for (int x = 2; x < 15; x++) if ((x * 7 + y * 13) % 11 == 0) p.Set(x, y, Pix.Hex(0x6e5838)); p.Clear(1, 1); p.Clear(15, 1); p.Clear(1, 9); p.Clear(15, 9); p.Rect(12, 4, 3, 3, Pix.Hex(0x8a7048)); p.Outline(Ink); return p;
        }, 0.5f, 0.5f);
        /// <summary>Puntal de mina: el palo (se repite) y el travesaño.</summary>
        public static Sprite Post() => Get(47, () => { var p = new Pix(7, 14); p.Rect(0, 0, 7, 14, Ink); p.Rect(1, 0, 5, 14, Wood); p.VLine(1, 0, 13, WoodHi); p.VLine(5, 0, 13, WoodLo); p.VLine(3, 2, 6, WoodLo); p.VLine(4, 9, 12, WoodLo); return p; }, 0.5f, 0f);
        public static Sprite Beam() => Get(48, () => { var p = new Pix(38, 8); p.Rect(1, 1, 36, 6, Wood); p.HLine(1, 36, 6, WoodHi); p.HLine(1, 36, 1, WoodLo); p.HLine(6, 16, 3, WoodLo); p.HLine(20, 31, 4, WoodLo); p.Rect(7, 3, 2, 2, Ink); p.Rect(29, 3, 2, 2, Ink); p.Outline(Ink); return p; }, 0.5f, 1f);

        // ---------------------------------------------------------------- apuntado «parte de guerra»
        public static Sprite AimBlock(bool full) => Get(60 + (full ? 1 : 0), () =>
        {
            var p = new Pix(12, 10); p.Rect(0, 0, 12, 10, Ink); p.Rect(2, 2, 8, 6, full ? Red : White); p.HLine(2, 9, 7, full ? RedHi : White); p.HLine(2, 9, 2, full ? RedLo : CreamLo); p.Clear(0, 0); p.Clear(11, 0); p.Clear(0, 9); p.Clear(11, 9); return p;
        }, 0.5f, 0.5f);
        /// <summary>Esquina de la mira del teledirigido (arriba a la izquierda).</summary>
        public static Sprite Corner() => Get(63, () =>
        {
            var p = new Pix(13, 13); p.Rect(0, 8, 13, 5, Ink); p.Rect(0, 0, 5, 13, Ink); p.Rect(1, 9, 11, 3, Red); p.Rect(1, 1, 3, 11, Red); p.HLine(1, 11, 11, RedHi); p.VLine(1, 1, 11, RedHi); return p;
        }, 0.2f, 0.8f);
        public static Sprite AimCross() => Get(62, () =>
        {
            var p = new Pix(26, 26); foreach (var (c, t) in new[] { (Ink, 5.2f), (Red, 2.6f) }) for (int y = 0; y < 26; y++) for (int x = 0; x < 26; x++)
                    { float u = x - 12.5f, v = y - 12.5f, lim = c.r == Ink.r ? 12.6f : 10.2f, a = Mathf.Abs(u - v) * 0.707f, b = Mathf.Abs(u + v) * 0.707f; if (Mathf.Abs(u) <= lim && Mathf.Abs(v) <= lim && (a < t || b < t)) p.Set(x, y, c.r != Ink.r && v > 5f ? RedHi : c); }
            return p;
        }, 0.5f, 0.5f);

        public static SpriteRenderer New(string name, Sprite s, int order, Transform parent = null, bool tiled = false, bool lit = true)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>(); if (lit) GameLights.Light(sr); sr.sprite = s; sr.sortingOrder = order;
            if (parent != null) sr.transform.SetParent(parent, false); if (tiled) sr.drawMode = SpriteDrawMode.Tiled; return sr;
        }
    }
}
