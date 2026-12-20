using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — COCINA GIGANTE: somos ratas, así que todo es ENORME. Azulejos,
    ///  la ventana con cortinas, un reloj de pared, sartenes colgadas, una olla
    ///  que hierve en el fuego y el gato que mira desde la puerta. Se pelea sobre
    ///  pan, queso y una tabla de cortar.
    /// </summary>
    public sealed class ThemeKitchen : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Kitchen;
        public override bool Indoor => true;
        public override Ambient Air => Ambient.Flour;
        public override int AirCount => 40;
        public override Color32 AirColor => Pix.C(255, 250, 240, 140);
        public override Color32 Shafts => Pix.C(255, 240, 200, 34);
        public override Color32 Edge => H(0x5a3010);

        public override Pix Sky() { var p = new Pix(8, 200); p.Sky(0, 0, 8, 200, 10, H(0xe8d8b4), H(0xf4e8c8), H(0xd8c8a4)); return p; }

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();
            // ---------- 1) Pared de azulejos con ventana, reloj y estantes ----------
            {
                var p = new Pix(800, 320, true);
                for (int y = 0; y < 320; y++) for (int x = 0; x < 800; x++)
                    {
                        bool j = x % 20 == 0 || y % 20 == 0; float k = 0.95f + (Pix.Hash(x / 20, y / 20, 2) - 0.5f) * 0.08f;
                        var c = (x / 20 + y / 20) % 2 == 0 ? H(0xf0e8d8) : H(0xa8c8c0);
                        if (y > 230) c = H(0xe8d4a8);
                        p.Set(x, y, j ? H(0xc8b898) : K(c, (y % 20 == 19 || x % 20 == 1) ? k * 1.05f : k));
                    }
                p.Rect(0, 228, 800, 4, H(0x8a5a34)); p.HLine(0, 799, 231, H(0xc8905a));
                // Ventana con cortinas a cuadros y un árbol fuera
                p.Rect(150, 100, 140, 110, H(0xf8f4ea)); p.Sky(156, 106, 128, 98, 6, H(0xc8e0c0), H(0x8ac0e8)); p.Foliage(200, 140, 40, 30, H(0x6aa04a), r, 12); p.Rect(196, 106, 8, 28, H(0x6a4a2a));
                p.VLine(220, 106, 203, H(0xf8f4ea)); p.HLine(156, 283, 155, H(0xf8f4ea)); p.Frame(150, 100, 140, 110, H(0xb8a888), 3);
                for (int s = 0; s < 2; s++) for (int y = 92; y < 214; y++) for (int x = 0; x < 34 - (214 - y) / 12; x++) { int xx = s == 0 ? 140 + x : 300 - x; p.Set(xx, y, ((xx / 6) + (y / 6)) % 2 == 0 ? H(0xd84a4a) : H(0xf4ece0)); }
                p.Rect(132, 210, 176, 8, H(0xe8dcc0)); p.Box(160, 216, 16, 14, H(0xb85a3a)); p.Foliage(168, 236, 12, 10, H(0x5a9a3a), r, 8);
                // Reloj
                p.Ball(430, 180, 30, 30, H(0x8a3a2a)); p.Ball(430, 180, 25, 25, H(0xf8f0e0), false); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; p.Rect((int)(430 + Math.Cos(a) * 21), (int)(180 + Math.Sin(a) * 21), 2, 2, H(0x3a2a20)); }
                // Estante con tarros
                p.Planks(500, 220, 200, 7, H(0xa8703c), 7, false, 1); p.Frame(500, 220, 200, 7, H(0x4a2a14));
                for (int i = 0; i < 6; i++) Jar(p, 510 + i * 31, 227, r, i);
                // Rodapié de armarios
                for (int x = 0; x < 800; x += 100) { p.Box(x + 2, 0, 96, 90, H(0xb8885a)); p.Frame(x + 12, 10, 76, 70, H(0x7a5030)); p.Rect(x + 44, 70, 12, 4, H(0xd8c8a0)); }
                p.Rect(0, 90, 800, 10, H(0xe8e0d0)); p.HLine(0, 799, 99, H(0xffffff)); p.HLine(0, 799, 90, H(0x9a9080));
                var l = new LayerArt { name = "pared", tex = p, ppu = 14f, depth = 0.7f, baseY = -3.5f, fill = H(0x8a6040), fillTop = H(0xd8c8a4) };
                var hand = l.Add(430, 180, Motion.Spin, Hand(20)); hand.speed = -6f;
                var hand2 = l.Add(430, 180, Motion.Spin, Hand(14)); hand2.speed = -0.5f;
                var cat = l.Add(720, 120, Motion.Frames, Cat(false), Cat(false), Cat(false), Cat(true)); cat.speed = 1.2f;
                list.Add(l);
            }
            // ---------- 2) Fogones y utensilios colgados ----------
            {
                var p = new Pix(780, 260, true);
                // Encimera de mármol y fogón
                p.Rect(0, 0, 780, 70, H(0xd8d0c4)); for (int x = 0; x < 780; x++) for (int y = 0; y < 70; y++) if (Pix.Noise(x / 30f, y / 8f + Pix.Noise(x / 60f, 0, 2, 13) * 3, 5, 26) > 0.62f) p.Set(x, y, H(0xb8b0a4)); p.HLine(0, 779, 69, H(0xf8f4ee)); p.HLine(0, 779, 66, H(0x8a8478));
                p.Box(80, 70, 190, 10, H(0x3a3a40)); for (int i = 0; i < 2; i++) { p.Ellipse(130 + i * 90, 79, 26, 4, H(0x18181c)); p.Ellipse(130 + i * 90, 79, 20, 2, H(0x4a4a52)); }   // fuegos, vistos de lado
                // Olla grande
                p.Box(186, 86, 70, 64, H(0x9aa0a8)); p.Rect(180, 140, 82, 8, H(0x7a8088)); p.Rect(174, 118, 12, 6, H(0x6a7078)); p.Rect(256, 118, 12, 6, H(0x6a7078)); p.VLine(190, 90, 146, H(0xd8e0e8));
                // Sartenes y cucharones colgados de la barra
                p.Rect(380, 226, 340, 4, H(0x8a8e94));
                for (int i = 0; i < 6; i++) { int x = 400 + i * 54; p.VLine(x, 200, 226, H(0x5a5e64)); if (i % 2 == 0) { p.Ellipse(x, 176, 22, 22, H(0x2a2a30)); p.Ellipse(x, 176, 18, 18, H(0x3a3a44)); p.Rect(x - 2, 196, 4, 10, H(0x4a3020)); } else { p.Rect(x - 2, 150, 4, 50, H(0xc8ccd4)); p.Ellipse(x, 146, 9, 9, H(0xc8ccd4)); } }
                // Bote de cuchillos y rodillo
                p.Box(600, 70, 40, 52, H(0x7a5030)); for (int i = 0; i < 4; i++) { p.Rect(604 + i * 9, 122, 5, 16, H(0x2a2a2a)); p.Poly(H(0xc8ccd4), 604 + i * 9, 138, 609 + i * 9, 138, 607 + i * 9, 170 - i * 4); }
                p.Ellipse(700, 82, 40, 9, H(0xd8b080)); p.Rect(650, 78, 12, 8, H(0xb88a5a)); p.Rect(738, 78, 12, 8, H(0xb88a5a));
                var l = new LayerArt { name = "fogones", tex = p, ppu = 18f, depth = 0.45f, baseY = -3.2f, fill = H(0x6a4a30) };
                var fire = l.Add(221, 82, Motion.Frames, Flames(0), Flames(1), Flames(2)); fire.py = 0f; fire.speed = 10f;
                var steam = l.Add(221, 150, Motion.Frames, ThemeMeadow.Smoke(0), ThemeMeadow.Smoke(1), ThemeMeadow.Smoke(2), ThemeMeadow.Smoke(3)); steam.py = 0f; steam.speed = 4f;
                var lid = l.Add(221, 150, Motion.Bob, Art(74, 14, q => { q.Ellipse(37, 4, 36, 5, H(0xb0b8c0)); q.Box(31, 7, 12, 6, H(0x2a2a30)); })); lid.amp = 0.12f; lid.speed = 2.2f; lid.py = 0f;
                foreach (int i in new[] { 0, 2, 4 }) { var pan = l.Add(400 + i * 54, 226, Motion.Swing, Art(2, 2, q => { })); pan.amp = 0f; }
                list.Add(l);
            }
            return list;
        }

        private static void Jar(Pix p, int x, int y, System.Random r, int i)
        {
            var c = H(new[] { 0xe8b040, 0xc84a3a, 0x8aa040, 0xe8e0d0, 0x8a5a3a, 0xd8a8c8 }[i % 6]);
            p.Rect(x, y, 24, 30, H(0xd8e8e8, 200)); p.Rect(x + 2, y + 2, 20, 18, c); p.Rect(x - 1, y + 28, 26, 6, H(0xc84a4a)); p.Frame(x, y, 24, 30, H(0x8aa0a0));
            p.Rect(x + 4, y + 8, 16, 9, H(0xf8f0e0)); p.VLine(x + 3, y + 3, y + 25, H(0xffffff, 180));
        }
        private static Pix Hand(int len) => Art(len * 2 + 3, len * 2 + 3, q => q.Line(len + 1, len + 1, len + 1, len * 2 + 1, H(0x2a1a14), 2));
        private static Pix Cat(bool blink) => Art(90, 110, q =>
        {
            q.Rect(0, 0, 90, 110, H(0x2a1a12)); q.Frame(0, 0, 90, 110, H(0x7a5030), 4);   // puerta entreabierta
            q.Ball(45, 52, 30, 28, H(0x3a3a3c)); q.Poly(H(0x3a3a3c), 18, 66, 26, 92, 36, 72); q.Poly(H(0x3a3a3c), 72, 66, 64, 92, 54, 72);
            if (!blink) foreach (int x in new[] { 33, 57 }) { q.Ellipse(x, 58, 8, 6, H(0xe8e060)); q.Rect(x - 1, 53, 3, 10, H(0x101010)); q.Glow(x, 58, 10, H(0xe8f060), 0.3f); }
            else foreach (int x in new[] { 33, 57 }) q.HLine(x - 7, x + 7, 58, H(0x101010));
            q.Poly(H(0xd88a9a), 41, 48, 49, 48, 45, 44); for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 3; k++) q.Line(45 + s * 6, 46 - k * 2, 45 + s * 30, 50 - k * 5, H(0xd8d8d8));
        });
        private static Pix Flames(int f) => Art(80, 22, q => { for (int i = 0; i < 12; i++) { float h = 8 + ((i * 7 + f * 5) % 9), x = 6 + i * 6; q.Poly(H(0x3a6ae8), x - 3, 0, x + 3, 0, x, h); q.Poly(H(0x9ad8ff), x - 1, 0, x + 1, 0, x, h * 0.55f); } });

        public override Pix Ground(System.Random r)
        {
            // Pan de miga: corteza tostada abajo, miga con agujeros, y vetas de queso
            var p = new Pix(256, 256, true);
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
                {
                    float n = Pix.Fbm(x / 18f, y / 18f, 3, 14);
                    var c = n > 0.56f ? H(0xf0d4a0) : n > 0.42f ? H(0xe0c088) : H(0xc8a46c);
                    p.P[y * 256 + x] = c;
                }
            for (int i = 0; i < 120; i++) { int x = r.Next(256), y = r.Next(256); float rx = 1.5f + (float)r.NextDouble() * 4, ry = rx * F(r, 0.5f, 1f); p.Ellipse(x, y, rx, ry, H(0x9a7444)); p.Ellipse(x - 0.6f, y + 0.6f, rx * 0.8f, ry * 0.75f, H(0xb8905a)); }   // alvéolos
            for (int i = 0; i < 3; i++) { int y0 = r.Next(256); for (int x = 0; x < 256; x++) { int y = y0 + (int)(Math.Sin(x / 40.0 + i) * 10); for (int k = 0; k < 14; k++) p.Set(x, y + k, k < 2 || k > 11 ? H(0xd89a28) : H(0xf4c440)); } for (int k = 0; k < 6; k++) p.Ellipse(r.Next(256), y0 + 7, 3, 3, H(0xc8901c)); }
            return p;
        }
        public override Pix Skin(System.Random r)
        {
            // Mantel de cuadros con su puntilla
            var p = new Pix(128, 16, true);
            for (int x = 0; x < 128; x++) for (int y = 0; y < 16; y++)
                {
                    int d = 15 - y; Color32 c;
                    if (d == 0) c = H(0xffffff); else if (d == 1) c = x % 4 == 0 ? H(0xffffff) : H(0xe8dcc8); else if (d < 12) { bool red = ((x / 6) + (d / 6)) % 2 == 0; c = red ? H(0xd03a3a) : H(0xf6eee2); if ((x % 6 == 0) || (d % 6 == 0)) c = K(c, 0.9f); } else if (d == 12) c = H(0x9a2a2a); else c = default;
                    p.Set(x, y, c);
                }
            return p;
        }
        public override Pix Cave(System.Random r)
        {
            var p = new Pix(128, 128, true);
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) p.P[y * 128 + x] = Pix.Fbm(x / 14f, y / 14f, 3, 9) > 0.5f ? H(0x5a4024) : H(0x4a321c);
            return p;
        }
        public override List<Pix> Buried(System.Random r) => new List<Pix>
        {
            Art(10, 10, q => { q.Ball(5, 5, 4.5f, 4.5f, H(0x3a5a20)); q.Set(4, 6, H(0xc8402a)); }),
            Art(14, 9, q => { q.Ball(7, 4, 6, 4, H(0xe8a828)); q.Rect(0, 2, 14, 2, H(0xf8e070)); }),
            Art(12, 12, q => { q.Ball(6, 6, 5, 5, H(0xd83a3a)); q.Ball(4, 8, 1.5f, 1.5f, H(0xffb0b0), false); }),
            Art(18, 6, q => { q.Rect(0, 2, 12, 2, H(0xc8ccd4)); q.Rect(12, 1, 6, 4, H(0x6a4a2a)); }),
        };
        public override List<Pix> SetPieces(System.Random r) => new List<Pix>
        {
            Art(84, 50, q => { q.Poly(H(0xf4c440), 0, 0, 84, 0, 84, 30, 0, 50); q.Poly(H(0xd89a28), 0, 46, 84, 26, 84, 30, 0, 50); q.Line(0, 50, 84, 30, H(0xfff090)); for (int i = 0; i < 8; i++) q.Ellipse(8 + i * 10, 8 + (i * 13) % 22, 3 + i % 3, 3 + i % 3, H(0xc8901c)); q.Frame(0, 0, 84, 1, H(0x8a5a10)); }),   // cuña de queso
            Art(36, 70, q => { q.Bottle(2, 0, 32, 70, H(0x3a7a3a), H(0xf0e8c8)); q.TextC("ACEITE", 18, 14, H(0x3a5a20), 1); }),
            Art(64, 36, q => { q.Planks(0, 0, 64, 30, H(0xc89a60), 6, false, 3); q.Frame(0, 0, 64, 30, H(0x6a4a2a)); q.Ellipse(56, 15, 4, 4, H(0x6a4a2a)); q.Rect(10, 30, 30, 6, H(0xd83a3a)); q.Rect(14, 30, 2, 6, H(0xffffff)); }),   // tabla con tomate
            Art(50, 48, q => { q.Box(2, 0, 46, 36, H(0xc8ccd4)); q.Rect(0, 34, 50, 6, H(0xa8acb4)); q.Rect(20, 40, 10, 8, H(0x2a2a30)); q.VLine(6, 4, 30, H(0xf0f4f8)); }),   // olla
            Art(44, 60, q => { q.Rect(0, 0, 44, 52, H(0xc8a46c)); q.Rect(2, 44, 40, 14, H(0xa8783c)); q.Frame(0, 0, 44, 58, H(0x6a4a24)); for (int i = 0; i < 40; i++) q.Ellipse(4 + r.Next(36), 4 + r.Next(38), 1.5f, 1.2f, H(0x9a7444)); }),   // rebanada de pan
        };
        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(4, 3, q => q.Rect(0, 0, 4, 3, H(0xe8c890))), Art(3, 2, q => q.Rect(0, 0, 3, 2, H(0xd8b070))),
            Art(7, 7, q => q.Ball(3.5f, 3.5f, 3, 3, H(0x6ab040))),
            Art(6, 6, q => { q.Box(0, 0, 6, 6, H(0xfafafa)); }),
            Art(14, 7, q => { q.Rect(0, 2, 10, 2, H(0xc8ccd4)); for (int i = 0; i < 4; i++) q.Rect(10, i * 2, 4, 1, H(0xc8ccd4)); }),
            Art(9, 5, q => { q.Ball(4.5f, 2, 4, 2, H(0x3a5a20)); q.Set(4, 2, H(0xd84a2a)); }),
        };
    }
}
