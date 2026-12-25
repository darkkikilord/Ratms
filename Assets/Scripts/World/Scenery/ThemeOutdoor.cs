using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — VERTEDERO: montañas de basura bajo un atardecer naranja de humo.
    ///  Grúa con la bola balanceándose, gaviotas, una tele que aún se enciende,
    ///  bolsas, neumáticos y el camión de la basura volcado.
    /// </summary>
    public sealed class ThemeDump : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Dump;
        public override Ambient Air => Ambient.Paper;
        public override int AirCount => 22;
        public override Color32 AirColor => Pix.C(230, 220, 200, 200);
        public override Color32 Shafts => Pix.C(255, 190, 110, 20);
        public override Color32 Edge => H(0x1e180e);

        public override Pix Sky() { var p = new Pix(8, 200); p.Sky(0, 0, 8, 200, 16, H(0xf0a858), H(0xd8844a), H(0x9a6a5a), H(0x5a4a52)); return p; }

        private static readonly int[] Junk = { 0xb83a2a, 0x3a6a9a, 0x5a8a3a, 0xd8c8a8, 0x8a6a4a, 0xe8b830, 0x6a6a72 };

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();
            {
                var p = new Pix(600, 200, true);
                p.Glow(420, 120, 70, H(0xffd890), 0.5f); p.Ellipse(420, 120, 30, 30, H(0xffd0a0));
                for (int x = 0; x < 600; x++) { float h = 40 + Pix.Fbm(x / 60f, 1f, 2, 10) * 70f; for (int y = 0; y < h; y++) p.Set(x, y, H(0x9a7a6a)); }
                for (int i = 0; i < 6; i++) { int x = 40 + i * 100; p.Rect(x, 0, 10, 110 + (i % 3) * 20, H(0x8a6a62)); p.Rect(x - 4, 110 + (i % 3) * 20, 18, 6, H(0x8a6a62)); }
                p.Mist(H(0xd89a70), 0, 120, 0.55f);
                var l = new LayerArt { name = "humo", tex = p, ppu = 12f, depth = 0.94f, baseY = -1f, fill = H(0xb08470) };
                for (int i = 0; i < 6; i++) { var s = l.Add(45 + i * 100, 110 + (i % 3) * 20 + 6, Motion.Frames, ThemeMeadow.Smoke((i) % 4), ThemeMeadow.Smoke((i + 1) % 4), ThemeMeadow.Smoke((i + 2) % 4), ThemeMeadow.Smoke((i + 3) % 4)); s.py = 0f; s.speed = 2f; }
                list.Add(l);
            }
            {
                var p = new Pix(760, 220, true);
                var hs = new float[760];
                for (int x = 0; x < 760; x++) hs[x] = 40 + Pix.Fbm(x / 80f, 3f, 7, 10) * 60f;
                for (int x = 0; x < 760; x++) for (int y = 0; y < hs[x]; y++) p.Set(x, y, y > hs[x] - 3 ? H(0x7a6a56) : H(0x5a4c3e));
                // Trastos apilados en la ladera (siluetas con un poco de color)
                for (int i = 0; i < 70; i++)
                {
                    int x = r.Next(760); float top = hs[x];
                    int y = (int)(top * F(r, 0.35f, 1f)) - 4; var c = K(H(Junk[r.Next(Junk.Length)]), 0.5f);
                    switch (r.Next(5))
                    {
                        case 0: p.Box(x, y, 14 + r.Next(10), 10 + r.Next(8), c); break;
                        case 1: p.Ring(x, y + 6, 7, 3, H(0x2a2622)); break;
                        case 2: p.Box(x, y, 9, 18, K(H(0xd8d0c0), 0.55f)); break;
                        case 3: p.Ball(x, y + 5, 8, 6, H(0x2e2c30)); break;
                        default: p.Line(x, y, x + 16, y + 9, K(H(0x9aa0a8), 0.6f), 2); break;
                    }
                }
                // Grúa (la bola es una pieza que se balancea)
                p.Rect(250, 0, 14, 200, H(0x3a3a3c)); for (int y = 0; y < 200; y += 14) { p.Line(250, y, 263, y + 14, H(0x2a2a2c)); p.Line(263, y, 250, y + 14, H(0x2a2a2c)); }
                p.Rect(250, 196, 180, 8, H(0xd8a830)); for (int x = 250; x < 430; x += 12) p.Line(x, 196, x + 12, 203, H(0x6a5020)); p.Box(232, 180, 40, 26, H(0xd8a830));
                // Camión de la basura volcado
                int tx = 520; p.Poly(H(0x4a7a3a), tx, 56, tx + 70, 50, tx + 76, 80, tx + 6, 88); p.Poly(H(0xd8d0b8), tx + 70, 50, tx + 96, 46, tx + 100, 70, tx + 76, 80); p.Rect(tx + 80, 58, 12, 8, H(0x5a7a8a)); p.Ball(tx + 18, 50, 9, 9, H(0x2a2a2a)); p.Ball(tx + 84, 44, 9, 9, H(0x2a2a2a)); p.TextC("LIMPIEZA", tx + 38, 68, H(0xe8e0c8), 1);
                p.Mist(H(0xc88a60), 0, 90, 0.4f);
                var l = new LayerArt { name = "montes", tex = p, ppu = 16f, depth = 0.72f, baseY = -2.4f, fill = H(0x5a4a3c) };
                var ball = l.Add(410, 196, Motion.Swing, Art(30, 110, q => { q.VLine(15, 22, 109, H(0x2a2a2c)); q.Ball(15, 12, 13, 13, H(0x3a3a3e)); })); ball.py = 1f; ball.amp = 10f; ball.speed = 0.12f;
                for (int i = 0; i < 3; i++) { var g = l.Add(100 + i * 260, 170, Motion.Drift, Gulls(i)); g.speed = 0.5f + i * 0.25f; }
                list.Add(l);
            }
            {
                var p = new Pix(700, 200, true);
                for (int x = 0; x < 700; x++) { float h = 20 + Pix.Fbm(x / 40f, 7f, 9, 17) * 40f; for (int y = 0; y < h; y++) p.Set(x, y, H(0x3e342a)); }
                for (int i = 0; i < 12; i++) { int x = r.Next(700), y = 20 + r.Next(30); Bag(p, x, y, r); }
                for (int i = 0; i < 6; i++) { int x = r.Next(700); p.Ring(x, 30, 14, 5, H(0x1e1e20)); p.Ring(x, 30, 10, 1, H(0x3a3a3e)); }
                Fridge(p, 120, 20); Sofa(p, 420, 24);
                int tvx = 610; p.Box(tvx, 28, 48, 38, H(0x6a5040)); p.Rect(tvx + 4, 32, 32, 30, H(0x1a1a1c)); p.Ball(tvx + 42, 54, 2, 2, H(0xd8c8a8)); p.Ball(tvx + 42, 44, 2, 2, H(0xd8c8a8)); p.Line(tvx + 20, 66, tvx + 10, 82, H(0x2a2a2a)); p.Line(tvx + 20, 66, tvx + 30, 84, H(0x2a2a2a));
                p.Mist(H(0x9a6a4a), 0, 50, 0.25f);
                var l = new LayerArt { name = "basura", tex = p, ppu = 22f, depth = 0.42f, baseY = -3f, fill = H(0x2a2218) };
                var tv = l.Add(610 + 20, 47, Motion.Frames, Tv(0), Tv(1), Tv(2), Tv(3)); tv.speed = 6f;
                l.Add(630, 47, Motion.Flicker, Halo(30, H(0x9ad8ff), 0.35f)).amp = 0.3f;
                var fly = l.Add(300, 70, Motion.Frames, Flies(0), Flies(1)); fly.speed = 8f;
                list.Add(l);
            }
            return list;
        }
        private static Pix Gulls(int k) => Art(44, 20, q => { var r = new System.Random(k * 7); for (int i = 0; i < 3; i++) { int x = 6 + i * 13, y = 4 + r.Next(10); q.Line(x - 5, y + 3, x, y, H(0xf0f0f0), 2); q.Line(x, y, x + 5, y + 3, H(0xf0f0f0), 2); q.Set(x, y - 1, H(0x2a2a2a)); } });
        private static Pix Tv(int f) => Art(32, 30, q => { for (int y = 0; y < 30; y++) for (int x = 0; x < 32; x++) { float h = Pix.Hash(x / 2, y + f * 31, f); q.Set(x, y, f == 3 ? (y > 10 && y < 20 ? H(0x3a6ae8) : H(0x1a1a20)) : H(0x8a9aa0, (int)(60 + h * 180))); } if (f == 3) q.TextC("NOTICIAS", 16, 12, H(0xffffff)); });
        private static Pix Flies(int f) => Art(30, 20, q => { for (int i = 0; i < 6; i++) q.Set(4 + (i * 7 + f * 3) % 24, 3 + (i * 5 + f * 4) % 14, H(0x101010)); });
        private static void Bag(Pix p, int x, int y, System.Random r)
        {
            var c = r.Next(3) == 0 ? H(0x3a5a3a) : H(0x24242a); p.Ball(x, y, 13, 10, c); p.Ball(x - 4, y + 4, 4, 3, K(c, 1.5f), false); p.Poly(c, x - 3, y + 9, x + 3, y + 9, x + 5, y + 15, x - 5, y + 15);
        }
        private static void Fridge(Pix p, int x, int y) { p.Poly(H(0xd8d0c0), x, y, x + 34, y + 6, x + 26, y + 64, x - 8, y + 58); p.Line(x - 2, y + 34, x + 30, y + 38, H(0x8a8478)); p.Rect(x + 18, y + 40, 3, 12, H(0x8a8478)); }
        private static void Sofa(Pix p, int x, int y) { var c = H(0x6a4a7a); p.Box(x, y, 70, 18, c); p.Box(x + 2, y + 16, 66, 16, K(c, 1.1f)); p.Ball(x, y + 14, 8, 12, c); p.Ball(x + 70, y + 14, 8, 12, c); p.Rect(x + 30, y + 20, 10, 4, H(0xe8dcc0)); }

        public override Pix Ground(System.Random r)
        {
            var p = new Pix(256, 256, true);
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) { float n = Pix.Fbm(x / 20f, y / 20f, 6, 13); p.P[y * 256 + x] = n > 0.58f ? H(0x6a5a48) : n > 0.4f ? H(0x584a3a) : H(0x463a2e); }
            // Basura compactada: latas, cartones, bolsas y una bici
            for (int i = 0; i < 70; i++)
            {
                int x = r.Next(256), y = r.Next(256), k = r.Next(5); var c = K(H(Junk[r.Next(Junk.Length)]), 0.78f);
                if (k == 0) { p.Rect(x, y, 6 + r.Next(5), 9 + r.Next(4), c); p.HLine(x, x + 5, y + 6, K(c, 1.3f)); }
                else if (k == 1) { p.Rect(x, y, 14 + r.Next(10), 8 + r.Next(6), H(0xa88a5a)); p.HLine(x, x + 13, y + 4, H(0x7a6040)); }
                else if (k == 2) p.Ball(x, y, 7, 5, r.Next(2) == 0 ? H(0x2a2a30) : H(0x3a5a3a));
                else if (k == 3) p.Ring(x, y, 7, 2, H(0x1e1e20));
                else p.Bottle(x, y, 5, 12, K(H(0x5a8a5a), 0.8f), K(c, 1.1f));
            }
            return p;
        }
        public override Pix Skin(System.Random r)
        {
            var p = new Pix(128, 14, true);
            for (int x = 0; x < 128; x++) for (int y = 0; y < 14; y++)
                {
                    int d = 13 - y; int k = (x * 31 + y * 17) % 23;
                    Color32 c = d == 0 ? H(0xa89a78) : d < 8 ? (k == 0 ? H(0xb83a2a) : k == 1 ? H(0x3a6a9a) : k == 2 ? H(0xe8e0c8) : Pix.Hash(x, y, 2) > 0.5f ? H(0x7a6a50) : H(0x6a5a44)) : default;
                    p.Set(x, y, c);
                }
            return p;
        }
        public override List<Pix> SetPieces(System.Random r) => new List<Pix>
        {
            Art(92, 46, q => { var c = H(0x8a3a2a); q.Poly(c, 0, 8, 92, 8, 88, 24, 70, 26, 62, 40, 24, 40, 14, 26, 0, 24); q.Rect(28, 26, 30, 12, H(0x5a7a8a)); q.Line(44, 26, 44, 38, K(c, 0.6f)); q.Ball(18, 8, 8, 8, H(0x1e1e20)); q.Ball(74, 8, 8, 8, H(0x1e1e20)); q.Ball(18, 8, 3, 3, H(0x8a8a90)); q.Ball(74, 8, 3, 3, H(0x8a8a90)); for (int i = 0; i < 30; i++) q.Set(10 + r.Next(70), 12 + r.Next(12), K(H(0x9a5a2a), 0.8f)); }),   // coche
            Art(36, 64, q => { q.Box(0, 0, 36, 64, H(0xd8d4c8)); q.HLine(2, 33, 40, H(0x8a8478)); q.Rect(28, 46, 3, 12, H(0x8a8478)); q.Rect(28, 24, 3, 10, H(0x8a8478)); for (int i = 0; i < 12; i++) q.Set(4 + r.Next(28), r.Next(64), H(0x9a5a2a)); }),   // nevera
            Art(40, 42, q => { q.Box(0, 0, 40, 42, H(0xe8e4dc)); q.Ring(20, 18, 12, 3, H(0x8a8a90)); q.Ball(20, 18, 9, 9, H(0x3a5a7a)); q.Rect(4, 34, 32, 4, H(0xc8c4bc)); q.Rect(30, 35, 3, 2, H(0x3ac83a)); }),   // lavadora
            Art(48, 30, q => { for (int i = 0; i < 3; i++) { q.Ring(16 + i * 8, 8 + i * 7, 12, 5, H(0x1e1e20)); q.Ring(16 + i * 8, 8 + i * 7, 8, 1, H(0x4a4a4e)); } }),   // neumáticos
        };
        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(6, 9, q => { q.Rect(0, 0, 6, 8, H(0xb83a2a)); q.HLine(0, 5, 6, H(0xe8e0d0)); }), Art(9, 4, q => { q.Rect(0, 0, 9, 4, H(0x3a6a9a)); q.Set(1, 3, H(0xe8e0d0)); }),
            Art(10, 6, q => { q.Ball(5, 2, 4, 2, H(0xe8c830)); q.Set(2, 4, H(0x4a3a10)); }), Art(11, 6, q => { for (int i = 0; i < 5; i++) q.HLine(i, 10 - i, i, H(0xd8d0c0)); q.Set(5, 5, H(0x8a8478)); }),
            Art(8, 6, q => { q.Ball(4, 3, 3.5f, 3, H(0x2a2a30)); q.Set(2, 4, H(0x6a6a72)); }), Art(12, 3, q => { q.Rect(0, 0, 12, 2, H(0x8a8478)); }),
        };
    }

    /// <summary>
    ///  0.90 — ÁRTICO: noche polar con aurora que ondea, icebergs que flotan,
    ///  un barco atrapado en el hielo, pingüinos y una estación científica con
    ///  la luz encendida. El hielo por dentro tiene grietas, burbujas y peces.
    /// </summary>
    public sealed class ThemeArctic : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Arctic;
        public override Ambient Air => Ambient.Snow;
        public override int AirCount => 70;
        public override Color32 AirColor => Pix.C(250, 252, 255, 220);
        public override Color32 Edge => H(0x1a2a44);

        public override Pix Sky() { var p = new Pix(8, 220); p.Sky(0, 0, 8, 220, 18, H(0x7aa0c8), H(0x4a6a9c), H(0x26386a), H(0x141c40), H(0x0a0e26)); return p; }

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();
            {
                var p = new Pix(560, 240, true);
                for (int i = 0; i < 180; i++) p.Set(r.Next(560), 90 + r.Next(150), H(0xffffff, 80 + r.Next(170)));
                for (int x = 0; x < 560; x++) { float h = 30 + Pix.Fbm(x / 50f, 1f, 3, 12) * 50f; for (int y = 0; y < h; y++) { float sh = Pix.Noise(x / 9f, y / 20f, 6, 63); p.Set(x, y, sh > 0.55f ? H(0x9ab4d4) : H(0x7a98bc)); } }
                p.Mist(H(0x6a88b0), 0, 60, 0.4f);
                var l = new LayerArt { name = "aurora", tex = p, ppu = 12f, depth = 0.97f, baseY = -1.5f, fill = H(0x7a98bc) };
                for (int i = 0; i < 3; i++) { var a = l.Add(90 + i * 190, 170, Motion.Frames, Aurora(i, 0), Aurora(i, 1), Aurora(i, 2), Aurora(i, 3)); a.speed = 1.6f; }
                list.Add(l);
            }
            {
                var p = new Pix(740, 220, true);
                for (int i = 0; i < 4; i++) Peak(p, 40 + i * 180 + r.Next(40), 60 + r.Next(80), 50 + r.Next(40), r);
                // Barco atrapado en el hielo
                int sx = 470; p.Poly(H(0x8a3a2a), sx, 10, sx + 130, 10, sx + 120, 40, sx + 16, 40); p.Rect(sx + 30, 40, 60, 22, H(0xe8e0d0)); for (int i = 0; i < 4; i++) p.Window(sx + 36 + i * 14, 48, 6, 6, H(0x4a4a4e), H(0xffe8a0), i != 2);
                p.Rect(sx + 50, 62, 10, 30, H(0xb84a3a)); p.HLine(sx + 50, sx + 59, 80, H(0xe8e0d0)); p.Line(sx + 95, 40, sx + 95, 110, H(0x4a4a4e), 2); p.Line(sx + 95, 110, sx + 130, 40, H(0x4a4a4e));
                for (int x = sx - 10; x < sx + 140; x++) for (int y = 4; y < 16; y++) p.Set(x, y, H(0xd8e8f8));
                p.Mist(H(0x7a98bc), 0, 70, 0.45f);
                var l = new LayerArt { name = "icebergs", tex = p, ppu = 16f, depth = 0.74f, baseY = -2f, fill = H(0x9ab8d8) };
                l.Add(sx + 55, 95, Motion.Frames, ThemeMeadow.Smoke(0), ThemeMeadow.Smoke(1), ThemeMeadow.Smoke(2), ThemeMeadow.Smoke(3)).py = 0f;
                for (int i = 0; i < 2; i++) { var b = l.Add(120 + i * 300, 20, Motion.Bob, Berg(r)); b.amp = 0.12f; b.speed = 0.08f; b.phase = i * 2f; }
                list.Add(l);
            }
            {
                var p = new Pix(700, 180, true);
                for (int x = 0; x < 700; x++) { float h = 22 + Pix.Fbm(x / 50f, 9f, 8, 14) * 26f; for (int y = 0; y < h; y++) p.Set(x, y, y > h - 3 ? H(0xffffff) : H(0xd8e6f4)); }
                // Estación científica
                int bx = 240; p.Box(bx, 20, 90, 40, H(0xc84a3a)); p.Rect(bx + 8, 60, 74, 4, H(0xf0f4f8)); for (int i = 0; i < 3; i++) p.Window(bx + 10 + i * 26, 34, 12, 10, H(0x3a3a3e), H(0xffe08a), true); p.Rect(bx + 70, 20, 14, 26, H(0x6a2a20));
                p.VLine(bx + 20, 64, 120, H(0x5a5a60)); p.Ring(bx + 20, 120, 10, 2, H(0x9aa0a8)); p.TextC("BASE RATARTICA", bx + 45, 66, H(0x3a3a3e), 1);
                // Pingüinos
                for (int i = 0; i < 6; i++) Penguin(p, 420 + i * 16 + (i % 2) * 4, 24 + (i % 3) * 2);
                p.Mist(H(0xb8d0ec), 0, 40, 0.25f);
                var l = new LayerArt { name = "base", tex = p, ppu = 22f, depth = 0.4f, baseY = -3f, fill = H(0xc8dcf0) };
                l.Add(bx + 30, 40, Motion.Pulse, Halo(50, H(0xffd890), 0.3f)).amp = 0.2f;
                var dish = l.Add(bx + 20, 120, Motion.Swing, Art(20, 10, q => { q.Ellipse(10, 5, 9, 4, H(0xe8ecf0)); q.Ellipse(10, 6, 7, 2, H(0xb8c0c8)); })); dish.amp = 25f; dish.speed = 0.05f;
                list.Add(l);
            }
            return list;
        }
        private static Pix Aurora(int k, int f) => Art(220, 110, q =>
        {
            var c = k % 2 == 0 ? H(0x5af0a8) : H(0xb070f0);
            for (int x = 0; x < 220; x++)
            {
                float y0 = 30 + (float)Math.Sin(x * 0.03 + f * 0.5 + k) * 18 + (float)Math.Sin(x * 0.011 + f * 0.25) * 12;
                float h = 40 + (float)Math.Sin(x * 0.07 + f + k * 2) * 18;
                for (int y = 0; y < h; y++) { float a = (1f - y / h) * (float)Math.Sin(Math.PI * x / 220.0) * 0.55f; a = (float)Math.Floor(a * 6 + Pix.Bayer(x, y)) / 6f; if (a > 0) q.Set(x, (int)y0 + y, A(c, (int)(a * 255))); }
            }
        });
        private static Color32 A(Color32 c, int a) { c.a = (byte)a; return c; }
        private static void Peak(Pix p, int cx, int h, int w, System.Random r)
        {
            for (int y = 0; y < h; y++) { int half = (int)(w * (1f - y / (float)h)) + (int)(Pix.Noise(y / 5f, cx, 3) * 6); for (int x = -half; x <= half; x++) p.Set(cx + x, y, x < -half / 3 + (int)(Math.Sin(y * 0.2) * 3) ? H(0xf0f8ff) : x < half / 4 ? H(0xc8dcf0) : H(0x9ab8d8)); }
        }
        private static Pix Berg(System.Random r) => Art(70, 40, q => { q.Poly(H(0xe8f4ff), 4, 6, 66, 6, 56, 30, 34, 38, 14, 26); q.Poly(H(0xb8d4ec), 34, 38, 56, 30, 66, 6, 40, 6); for (int x = 0; x < 70; x++) for (int y = 0; y < 6; y++) q.Set(x, y, H(0x3a6a9a, 140)); });
        public static void Penguin(Pix p, int x, int y)
        {
            p.Ellipse(x, y + 9, 6, 9, H(0x1a1a24)); p.Ellipse(x + 1, y + 8, 4, 7, H(0xf4f4f8)); p.Ball(x, y + 19, 5, 5, H(0x1a1a24)); p.Set(x + 2, y + 20, H(0xffffff)); p.Rect(x + 4, y + 18, 3, 2, H(0xe8a030)); p.Rect(x - 3, y, 3, 2, H(0xe8a030)); p.Rect(x + 1, y, 3, 2, H(0xe8a030));
        }

        public override Pix Ground(System.Random r)
        {
            var p = new Pix(256, 256, true);
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
                {
                    float n = Pix.Fbm(x / 40f, y / 40f, 2, 6.4f > 0 ? 6 : 6), f = Pix.Noise(x / 8f, y / 30f, 5, 32);
                    var c = n > 0.6f ? H(0x9ac0e0) : n > 0.42f ? H(0x82a8d0) : H(0x6a90bc);
                    if (f > 0.7f) c = K(c, 1.12f);   // vetas
                    p.P[y * 256 + x] = c;
                }
            // Grietas que reflejan, burbujas y algún pez
            for (int i = 0; i < 10; i++) { float x = r.Next(256), y = r.Next(256); for (int k = 0; k < 30; k++) { p.Set((int)x, (int)y, H(0xe8f6ff)); p.Set((int)x + 1, (int)y, H(0x4a6a9a)); x += F(r, -1.2f, 1.2f); y += F(r, -1.5f, 0.5f); } }
            for (int i = 0; i < 40; i++) { int x = r.Next(256), y = r.Next(256); p.Ring(x, y, 1.5f + (float)r.NextDouble() * 2, 1, H(0xd8ecff)); }
            return p;
        }
        public override Pix Skin(System.Random r)
        {
            var p = new Pix(128, 14, true);
            for (int x = 0; x < 128; x++)
            {
                int snow = 6 + (int)(Pix.Noise(x / 7f, 0, 2, 18) * 4);
                for (int y = 0; y < 14; y++) { int d = 13 - y; Color32 c = d == 0 ? H(0xffffff) : d < snow ? (Pix.Hash(x, y, 2) > 0.9f ? H(0xd8e8f8) : H(0xf4f8ff)) : d == snow ? H(0xb8d0ec) : d < snow + 3 ? H(0xa8c4e4) : default; p.Set(x, y, c); }
            }
            return p;
        }
        public override List<Pix> Buried(System.Random r) => new List<Pix>
        {
            Art(16, 8, q => { q.Ellipse(7, 4, 6, 3, H(0x7a98b8)); q.Poly(H(0x7a98b8), 12, 4, 16, 7, 16, 1); q.Set(4, 5, H(0x101820)); }),
            Art(24, 12, q => { q.Ellipse(12, 6, 11, 5, H(0x6a6a72)); q.Ball(20, 7, 3, 3, H(0x6a6a72)); q.Rect(20, 9, 1, 3, H(0xf0f0e0)); }),   // morsa congelada
            Art(14, 12, q => { q.Rect(0, 0, 14, 12, H(0x8a5a3a)); q.Frame(0, 0, 14, 12, H(0x5a3a22)); q.TextC("X", 7, 3, H(0xe8d090)); }),
        };
        public override List<Pix> SetPieces(System.Random r) => new List<Pix>
        {
            Art(70, 40, q => { q.Ellipse(35, 0, 34, 38, H(0xf0f6ff)); for (int row = 0; row < 5; row++) q.HLine(4 + row * 2, 66 - row * 2, row * 7 + 4, H(0xb8cce4)); for (int i = 0; i < 6; i++) q.VLine(8 + i * 11 + (i % 2) * 5, 0, 36, H(0xc8dcf0)); q.Ellipse(35, 0, 10, 16, H(0x2a3a5a)); }),   // iglú
            Art(50, 70, q => { q.Poly(H(0xc8e4ff), 0, 0, 50, 0, 40, 40, 26, 70, 12, 44); q.Poly(H(0x9ac4ec), 26, 70, 40, 40, 50, 0, 30, 0); q.Line(12, 10, 24, 50, H(0xffffff)); }),   // bloque de hielo
            Art(40, 52, q => { q.Ball(20, 14, 16, 14, H(0xffffff)); q.Ball(20, 36, 11, 10, H(0xffffff)); q.Ball(20, 50, 7, 6, H(0xffffff)); q.Set(17, 52, H(0x101010)); q.Set(23, 52, H(0x101010)); q.Rect(20, 49, 6, 2, H(0xe86a20)); q.Rect(10, 44, 20, 3, H(0xc83a3a)); }),   // muñeco de nieve
            Art(44, 30, q => { for (int i = 0; i < 2; i++) ThemeArctic.Penguin(q, 10 + i * 22, 4); q.Rect(0, 0, 44, 4, H(0xd8e8f8)); }),
        };
        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(6, 4, q => q.Ball(3, 1.5f, 3, 2, H(0xffffff))), Art(9, 6, q => q.Ball(4.5f, 2, 4, 3, H(0xf4f8ff))),
            Art(10, 4, q => { q.Rect(0, 1, 8, 2, H(0xe8ecf0)); q.Poly(H(0xe8ecf0), 8, 0, 10, 2, 8, 4); }),
            Art(5, 7, q => { q.Poly(H(0xc8e4ff), 0, 0, 5, 0, 2.5f, 7); }),
        };
    }

    /// <summary>
    ///  0.90 — DESIERTO: sol que vibra, espejismos, pirámides, una esfinge sin
    ///  nariz, buitres que planean y un oasis. Por dentro, arenisca a capas con
    ///  fósiles, jeroglíficos y alguna momia.
    /// </summary>
    public sealed class ThemeDesert : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Desert;
        public override Ambient Air => Ambient.Sand;
        public override int AirCount => 36;
        public override Color32 AirColor => Pix.C(240, 210, 150, 160);
        public override Color32 Shafts => Pix.C(255, 240, 180, 24);
        public override Color32 Edge => H(0x5a3414);

        public override Pix Sky() { var p = new Pix(8, 220); p.Sky(0, 0, 8, 220, 16, H(0xfcdca0), H(0xf0c08a), H(0x9ac0e0), H(0x5a90d0), H(0x3a70c0)); return p; }

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();
            {
                var p = new Pix(640, 220, true);
                p.Glow(470, 150, 80, H(0xfff8d0), 0.6f); p.Ellipse(470, 150, 30, 30, H(0xfffce8));
                for (int x = 0; x < 640; x++) { float h = 30 + (float)Math.Sin(x / 640.0 * Math.PI * 6) * 10 + Pix.Fbm(x / 50f, 0, 4, 13) * 20; for (int y = 0; y < h; y++) p.Set(x, y, H(0xe8c08a)); }
                foreach (var (cx, w) in new[] { (120, 90), (250, 60), (330, 36) }) for (int y = 0; y < w; y++) { int half = w - y; for (int x = -half; x <= half; x++) p.Set(cx + x, 28 + y, x < 0 ? H(0xe8b878) : H(0xc89458)); }
                p.Mist(H(0xf8dcb0), 0, 90, 0.5f);
                var l = new LayerArt { name = "piramides", tex = p, ppu = 12f, depth = 0.94f, baseY = -1f, fill = H(0xe0b880) };
                for (int i = 0; i < 2; i++) { var v = l.Add(100 + i * 300, 160, Motion.Swing, Vulture()); v.amp = 180f; v.speed = 0.02f; v.py = -2f; }
                list.Add(l);
            }
            {
                var p = new Pix(720, 200, true);
                for (int x = 0; x < 720; x++) { float h = 36 + (float)Math.Sin(x / 720.0 * Math.PI * 4 + 1) * 22 + Pix.Fbm(x / 40f, 3, 6, 18) * 18; for (int y = 0; y < h; y++) p.Set(x, y, Pix.Noise(x / 30f, y / 10f, 2, 24) > 0.55f ? H(0xe8b070) : H(0xd8a060)); for (int y = (int)h - 6; y < h; y++) if ((x + y * 3) % 11 == 0) p.Set(x, y, H(0xf8d090)); }
                // Esfinge
                int sx = 380; p.Rect(sx, 36, 120, 34, H(0xc89a5a)); p.Poly(H(0xd8aa6a), sx + 80, 70, sx + 130, 70, sx + 124, 120, sx + 86, 120); p.Ellipse(sx + 105, 110, 18, 18, H(0xe0b474));
                for (int k = 0; k < 6; k++) p.HLine(sx + 88, sx + 122, 120 - k * 8, H(0x3a5aa0)); p.Rect(sx + 97, 104, 4, 3, H(0x3a2a1a)); p.Rect(sx + 109, 104, 4, 3, H(0x3a2a1a)); p.Rect(sx + 102, 94, 6, 3, H(0xa87a4a));
                p.Box(sx - 4, 36, 30, 10, H(0xc89a5a)); for (int x = sx; x < sx + 120; x += 10) p.VLine(x, 36, 69, H(0xb08a4a));
                // Oasis: palmeras y laguna
                int ox = 120; p.Ellipse(ox, 38, 70, 8, H(0x3a9ab0)); p.Ellipse(ox, 39, 60, 5, H(0x6ac0d0));
                for (int i = 0; i < 3; i++) { int px = ox - 50 + i * 45; Trees.Palm(p, new[] { 0, 1, 3 }[i], px, 40, 46 + i * 11, r); }
                foreach (var (far, kind) in new[] { (60, 2), (210, 4), (330, 5), (560, 1) }) Trees.Palm(p, kind, (ox + far) % p.W, 34, 40 + kind * 4, r);   // 0.99.21
                p.Mist(H(0xf0d0a0), 0, 60, 0.35f);
                var l = new LayerArt { name = "esfinge", tex = p, ppu = 16f, depth = 0.7f, baseY = -2.2f, fill = H(0xd8a060) };
                list.Add(l);
            }
            {
                var p = new Pix(680, 160, true);
                for (int x = 0; x < 680; x++) { float h = 18 + Pix.Fbm(x / 40f, 8, 9, 17) * 20; for (int y = 0; y < h; y++) p.Set(x, y, y > h - 2 ? H(0xf8d898) : H(0xe8bc7a)); }
                for (int i = 0; i < 5; i++) { int x = 30 + i * 140 + r.Next(40); Cactus(p, x, 16, r); }
                for (int i = 0; i < 4; i++) { int x = r.Next(680); p.Rect(x, 14, 16, 36 + r.Next(30), H(0xc8a070)); p.Rect(x - 3, 14 + 36, 22, 6, H(0xc8a070)); p.VLine(x + 3, 14, 50, H(0xe0bc88)); }   // columnas rotas
                p.Mist(H(0xf8e0b0), 0, 30, 0.2f);
                var l = new LayerArt { name = "ruinas", tex = p, ppu = 22f, depth = 0.4f, baseY = -3f, fill = H(0xd8a868) };
                var tw = l.Add(300, 20, Motion.Drift, Art(22, 20, q => { for (int i = 0; i < 40; i++) { double a = i * 0.6; q.Line(11, 10, 11 + (float)Math.Cos(a) * (6 + i % 4), 10 + (float)Math.Sin(a) * (6 + i % 4), H(0xa8885a)); } })); tw.speed = 1.6f;
                list.Add(l);
            }
            return list;
        }
        private static Pix Vulture() => Art(30, 12, q => { q.Line(0, 6, 15, 2, H(0x3a2a1e), 2); q.Line(15, 2, 29, 6, H(0x3a2a1e), 2); q.Rect(13, 1, 4, 3, H(0x2a1a10)); q.Set(17, 3, H(0xe8d0c0)); });
        private static void Palm(Pix p, int x, int y, int h, System.Random r)
        {
            for (int k = 0; k < h; k++) p.Rect(x + (int)(Math.Sin(k * 0.04) * 8), y + k, 4, 1, k % 4 == 0 ? H(0x6a4a2a) : H(0x8a6a3a));
            int tx = x + (int)(Math.Sin(h * 0.04) * 8) + 2, ty = y + h;
            for (int i = 0; i < 7; i++) { double a = i / 7.0 * Math.PI * 2; for (int k = 0; k < 26; k++) { float px = tx + (float)Math.Cos(a) * k, py = ty + (float)Math.Sin(a) * k * 0.5f - k * k * 0.02f; p.Rect((int)px, (int)py, 2, 2, k % 3 == 0 ? H(0x3a7a2a) : H(0x4a9a34)); } }
        }
        public static void Cactus(Pix p, int x, int y, System.Random r)
        {
            int h = 30 + r.Next(20); var c = H(0x4a8a3a);
            p.Rect(x, y, 8, h, c); p.VLine(x + 2, y, y + h - 1, K(c, 1.3f)); p.VLine(x + 6, y, y + h - 1, K(c, 0.7f)); p.Ball(x + 4, y + h, 4, 3, c);
            int a = y + h / 3; p.Rect(x - 8, a, 8, 5, c); p.Rect(x - 8, a, 5, 16, c); p.Ball(x - 5.5f, a + 16, 2.5f, 2, c);
            int b = y + h / 2; p.Rect(x + 8, b, 7, 5, c); p.Rect(x + 11, b, 5, 12, c); p.Ball(x + 13.5f, b + 12, 2.5f, 2, c);
            if (r.Next(2) == 0) p.Ball(x + 4, y + h + 3, 2, 2, H(0xe85a8a), false);
        }

        public override Pix Ground(System.Random r)
        {
            var p = new Pix(256, 256, true);
            Color32[] bands = { H(0xd8a466), H(0xc89458), H(0xe0b070), H(0xb88450), H(0xd09c60), H(0xa87444) };
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
                {
                    float wave = Pix.Noise(x / 50f, 0, 3, 5) * 18f;
                    int band = (int)((y + wave) / 18f) % bands.Length; if (band < 0) band += bands.Length;
                    var c = bands[band]; if (Pix.Hash(x, y, 7) > 0.92f) c = K(c, 0.9f); if (((int)(y + wave)) % 18 == 0) c = K(c, 0.8f);
                    p.P[y * 256 + x] = c;
                }
            // Fósiles, huesos, jeroglíficos y alguna vasija
            for (int i = 0; i < 3; i++) { int cx = r.Next(256), cy = r.Next(256); for (float t = 0f; t < 12f; t += 0.12f) p.Set((int)(cx + Math.Cos(t) * (0.5f + t * 0.5f)), (int)(cy + Math.Sin(t) * (0.5f + t * 0.5f)), H(0x8a6a44)); }
            for (int i = 0; i < 4; i++) { int x = r.Next(240), y = r.Next(240); p.Rect(x, y, 3, 14, H(0xe8dcc0)); p.Ball(x + 1, y, 3, 2, H(0xe8dcc0)); p.Ball(x + 1, y + 14, 3, 2, H(0xe8dcc0)); }
            for (int i = 0; i < 2; i++) { int x = r.Next(200), y = r.Next(200); p.Rect(x, y, 44, 30, H(0xc09460)); p.Frame(x, y, 44, 30, H(0x8a6438)); string[] g = { "OIO", "LXL", "ZOZ" }; for (int k = 0; k < 3; k++) p.TextC(g[k], x + 22, y + 3 + k * 9, H(0x6a4a24)); }
            for (int i = 0; i < 3; i++) { int x = r.Next(256), y = r.Next(256); p.Ball(x, y, 6, 8, H(0xa85a34)); p.Rect(x - 2, y + 7, 5, 4, H(0xa85a34)); p.HLine(x - 5, x + 5, y + 2, H(0x3a6a8a)); }
            return p;
        }
        public override Pix Skin(System.Random r)
        {
            var p = new Pix(128, 12, true);
            for (int x = 0; x < 128; x++) for (int y = 0; y < 12; y++) { int d = 11 - y; Color32 c = d == 0 ? H(0xfce8b0) : d < 7 ? (((x + d * 3) % 9) == 0 ? H(0xe0b070) : H(0xf0cc8c)) : d < 9 ? H(0xe8bc7c) : default; p.Set(x, y, c); }
            return p;
        }
        public override List<Pix> Buried(System.Random r) => new List<Pix>
        {
            Art(10, 30, q => { q.Ellipse(5, 15, 4.5f, 14, H(0xd8ccaa)); for (int i = 0; i < 9; i++) q.HLine(1, 8, 3 + i * 3, H(0xb8a880)); q.Rect(3, 26, 4, 2, H(0x3a2a1a)); }),   // momia
            Art(14, 12, q => { q.Ball(7, 6, 6, 5, H(0xe8dcc0)); q.Rect(4, 0, 6, 3, H(0xe8dcc0)); q.Set(5, 6, H(0x2a1a10)); q.Set(9, 6, H(0x2a1a10)); }),
            Art(10, 8, q => { q.Poly(H(0x3a8ab0), 0, 0, 10, 0, 5, 8); q.Rect(4, 2, 2, 2, H(0xe8c040)); }),
        };
        public override List<Pix> SetPieces(System.Random r) => new List<Pix>
        {
            Art(24, 70, q => { q.Rect(2, 0, 20, 60, H(0xd8b07a)); for (int y = 0; y < 60; y += 10) q.HLine(2, 21, y, H(0xb08a54)); q.VLine(5, 0, 59, H(0xf0cc98)); q.Rect(0, 60, 24, 8, H(0xc89a64)); q.Poly(H(0xd8b07a), 2, 68, 22, 68, 16, 70, 6, 70); }),   // columna
            Art(64, 52, q => { q.Ellipse(32, 26, 30, 26, H(0xd8aa6a)); q.Rect(16, 0, 32, 10, H(0xc89a5a)); q.Rect(22, 30, 6, 4, H(0x3a2a1a)); q.Rect(36, 30, 6, 4, H(0x3a2a1a)); q.Rect(28, 18, 8, 6, H(0x9a6a3a)); for (int k = 0; k < 5; k++) q.HLine(4, 60, 40 + k * 3, H(0x3a5aa0)); }),   // cabeza de esfinge
            Art(40, 50, q => ThemeDesert.Cactus(q, 16, 0, r)),
            Art(60, 34, q => { q.Rect(0, 0, 60, 26, H(0xa87a4a)); q.Frame(0, 0, 60, 26, H(0x6a4424)); q.Ellipse(30, 26, 30, 8, H(0xc09058)); q.TextC("TUT", 30, 10, H(0xe8c040)); q.Ball(30, 30, 4, 4, H(0xe8c040)); }),   // sarcófago
        };
        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(6, 4, q => q.Ball(3, 1.5f, 3, 2, H(0xb8946a))), Art(12, 6, q => { q.Ball(6, 2.5f, 5, 2.5f, H(0xe8dcc0)); q.Rect(1, 0, 10, 2, H(0xe8dcc0)); }),
            Art(10, 8, q => { for (int i = 0; i < 20; i++) q.Line(5, 4, 5 + (float)Math.Cos(i) * 4, 4 + (float)Math.Sin(i) * 4, H(0xa8885a)); }),
            Art(8, 5, q => { q.Ball(4, 2, 3.5f, 2.2f, H(0x2a1a10)); q.Line(0, 1, 8, 1, H(0x2a1a10)); }),
        };
    }
}
