using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — ALMACÉN DEL BAR (idea de Lucy): la trastienda de un bar de barrio
    ///  después del cierre. Detrás, la pared de ladrillo con la persiana, neones,
    ///  una tragaperras encendida y una bombilla que parpadea; delante, estanterías
    ///  con botellas. Se pelea encima de cajas, barriles y un sofá tirado.
    /// </summary>
    public sealed class ThemeBar : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Bar;
        public override bool Indoor => true;
        public override Ambient Air => Ambient.Dust;
        public override int AirCount => 55;
        public override Color32 AirColor => Pix.C(255, 214, 150, 130);
        public override Color32 Shafts => Pix.C(255, 190, 110, 26);
        public override Color32 Grade => Pix.C(60, 20, 40, 26);
        public override Color32 Edge => H(0x1c100c);

        private static readonly Color32 Brick = H(0x6e3a30), Wood = H(0x8a5a34), DarkWood = H(0x4e3020), Iron = H(0x5a5c66);
        private static readonly int[] Glass = { 0x2f6b3a, 0x7a3f1a, 0x8fb6b0, 0x3b4f8a, 0x9a2f3a, 0x5a6b28 };
        private static readonly int[] Labels = { 0xe8dcb8, 0xc8382e, 0xe0b040, 0x2e4c86, 0xf0f0e8, 0x2f2a2a };

        public override Pix Sky() { var p = new Pix(8, 160); p.Sky(0, 0, 8, 160, 12, H(0x3a1f22), H(0x2a161c), H(0x1a0e16)); return p; }

        private static Color32 G(System.Random r) => H(Glass[r.Next(Glass.Length)]);
        private static Color32 L(System.Random r) => H(Labels[r.Next(Labels.Length)]);

        private static void BottleRow(Pix p, int x, int y, int w, System.Random r, float dim = 1f)
        {
            for (int i = x; i < x + w - 6;)
            {
                int bw = 5 + r.Next(3), bh = 15 + r.Next(9);
                if (r.Next(9) == 0) { i += 6; continue; }   // hueco: alguien se la ha bebido
                p.Bottle(i, y, bw, bh, K(G(r), dim), K(L(r), dim));
                i += bw + 1 + r.Next(2);
            }
        }

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();

            // ---------- 1) PARED DEL FONDO: ladrillo, persiana, ventanuco y tuberías ----------
            {
                var p = new Pix(720, 330, true);
                p.Bricks(0, 0, 720, 330, K(Brick, 0.62f), 12, 6, 4, 0.8f);
                // Manchas de humedad y zonas con el yeso aún puesto
                for (int y = 0; y < 330; y++)
                    for (int x = 0; x < 720; x++)
                    {
                        float n = Pix.Fbm(x / 60f, y / 60f, 31, 12);
                        if (n > 0.62f) p.Set(x, y, Pix.Mix(p.Get(x, y), H(0x8c7258), n > 0.66f ? 0.55f : 0.3f));
                        else if (n < 0.3f) p.Set(x, y, K(p.Get(x, y), 0.8f));
                    }
                // Zócalo de azulejo verde, como en todos los bares
                for (int x = 0; x < 720; x++)
                    for (int y = 0; y < 74; y++)
                    {
                        bool j = x % 12 == 0 || y % 12 == 0;
                        float k = 0.9f + (Pix.Hash(x / 12, y / 12, 8) - 0.5f) * 0.25f;
                        if (Pix.Hash(x / 12, y / 12, 99) > 0.965f) { p.Set(x, y, K(Brick, 0.5f)); continue; }   // azulejo caído
                        p.Set(x, y, j ? H(0x1d2c26) : K(H(0x2f5a4a), y % 12 == 11 || x % 12 == 1 ? k * 1.25f : k));
                    }
                p.Rect(0, 74, 720, 5, H(0x6a4a2c)); p.HLine(0, 719, 78, H(0x9a7040)); p.HLine(0, 719, 74, H(0x2c1c12));
                // Persiana metálica con grafiti
                int sx = 60;
                p.Rect(sx - 6, 0, 162, 214, H(0x2a2228)); p.Frame(sx - 6, 0, 162, 214, H(0x120c10), 2);
                for (int y = 0; y < 206; y++) for (int x = 0; x < 150; x++) p.Set(sx + x, y, K(H(0x6c7078), (y % 9 == 0 ? 0.5f : y % 9 == 8 ? 1.22f : 0.95f) * (0.9f + 0.1f * Pix.Noise(x * 0.05f, y * 0.05f, 4))));
                p.Text("RATAS", sx + 20, 110, H(0xd8365a), 4); p.Text("RATAS", sx + 18, 112, H(0xf4e04a), 4);
                p.Text("FUERA DE MI BAR", sx + 22, 94, H(0x9ad0e0), 1);
                p.Rect(sx + 60, 2, 30, 8, H(0x2a2c30)); p.Frame(sx + 60, 2, 30, 8, H(0x101216));
                // Ventanuco con la luz de la farola y rejas
                p.Rect(298, 218, 74, 44, H(0x100a10)); p.Sky(302, 222, 66, 36, 5, H(0xd88a3a), H(0x7a4a58), H(0x2a2848));
                for (int i = 0; i < 6; i++) p.VLine(307 + i * 11, 222, 257, H(0x15101a));
                p.Frame(298, 218, 74, 44, H(0x3a2a22), 3);
                // Cuadro eléctrico y tuberías con codos
                p.Rect(0, 296, 720, 9, H(0x4a3c38)); p.HLine(0, 719, 303, H(0x8a7a6a)); p.HLine(0, 719, 296, H(0x1c1416));
                for (int x = 30; x < 720; x += 90) { p.Rect(x, 293, 7, 15, H(0x6a5a50)); p.Frame(x, 293, 7, 15, H(0x1c1416)); }
                p.Rect(250, 80, 8, 216, H(0x5a4a42)); p.VLine(251, 80, 296, H(0x9a8a78)); p.VLine(257, 80, 296, H(0x1c1416));
                p.Box(396, 190, 34, 46, H(0x7a8088)); p.Rect(402, 200, 22, 18, H(0x30343a)); p.Text("!", 410, 222, H(0xe8c030));
                // Carteles: toros, fútbol y el de siempre
                Poster(p, 470, 128, 58, 80, H(0xd8c08a), q => { q.TextC("HOY", 29, 64, H(0x8a1f1f), 1); q.TextC("CALLOS", 29, 50, H(0x8a1f1f), 1); q.Ellipse(29, 28, 18, 9, H(0x7a4a22)); q.Ellipse(29, 30, 14, 6, H(0xb8622c)); q.TextC("3 EUROS", 29, 8, H(0x3a2a1a), 1); });
                Poster(p, 540, 146, 46, 62, H(0xb8c8c0), q => { q.TextC("SE FIA", 23, 46, H(0x24384a), 1); q.TextC("MA:ANA".Replace(':', 'Ñ'), 23, 34, H(0xa82828), 1); q.TextC("HOY NO", 23, 14, H(0x24384a), 1); });
                Poster(p, 640, 120, 60, 82, H(0x3a5a3a), q => { q.Rect(6, 6, 48, 50, H(0x4c8a48)); q.Frame(6, 6, 48, 50, H(0xe0e8d8)); q.Ring(30, 31, 10, 1.5f, H(0xe0e8d8)); q.VLine(30, 6, 55, H(0xe0e8d8)); q.TextC("RATMS F.C.", 31, 66, H(0xf0e8c0), 1); });
                p.Mist(H(0x140a10), 0, 70, 0.35f);
                var l = new LayerArt { name = "pared", tex = p, ppu = 22f, depth = 0.55f, baseY = -3.4f, fill = H(0x17100f), fillTop = H(0x1a0e16) };
                // Neón del bar: parpadea el tubo y late el halo
                l.Add(610, 262, Motion.Pulse, Halo(74, H(0xff3a6a), 0.4f)).amp = 0.35f;
                var neon = l.Add(610, 262, Motion.Flicker, Art(170, 46, q => { q.Neon("BAR LA RATA", 85, 18, H(0xff4a78), 2); }));
                neon.amp = 0.05f;
                var beer = l.Add(176, 250, Motion.Frames, Beer(false), Beer(true)); beer.speed = 1.6f;
                var tube = l.Add(336, 240, Motion.Pulse, Halo(44, H(0xffb050), 0.3f)); tube.amp = 0.15f;
                list.Add(l);
            }

            // ---------- 2) ESTANTERÍAS Y TRASTOS: botellas, tragaperras, nevera, sofá ----------
            {
                var p = new Pix(820, 250, true);
                Shelf(p, 14, 0, 190, 214, r, 0.8f);
                Shelf(p, 420, 0, 150, 190, r, 0.8f);
                Fridge(p, 222, 0);
                Slot(p, 318, 0);
                // Barriles de cerveza apilados
                for (int i = 0; i < 3; i++) Keg(p, 594 + i * 34, 0);
                for (int i = 0; i < 2; i++) Keg(p, 611 + i * 34, 42);
                Keg(p, 628, 84);
                // Cajas y futbolín viejo
                Crate(p, 716, 0, 52, 40, r, 0.85f); Crate(p, 722, 40, 46, 36, r, 0.85f);
                p.Mist(H(0x1a0c12), 0, 60, 0.4f);
                var l = new LayerArt { name = "trastienda", tex = p, ppu = 24f, depth = 0.34f, baseY = -3.2f, fill = H(0x120b0c) };
                // Tragaperras viva: rodillos y luces
                var reels = l.Add(318 + 23, 66, Motion.Frames, Reels(0), Reels(1), Reels(2), Reels(3)); reels.speed = 5f;
                var top = l.Add(318 + 23, 112, Motion.Frames, SlotTop(0), SlotTop(1)); top.speed = 3f;
                l.Add(318 + 23, 92, Motion.Pulse, Halo(58, H(0xffc040), 0.34f)).amp = 0.4f;
                l.Add(222 + 32, 60, Motion.Flicker, Halo(50, H(0x9ad8ff), 0.28f)).amp = 0.03f;
                // Ventilador de pared que aún da vueltas
                var fan = l.Add(396, 158, Motion.Spin, FanBlades()); fan.speed = 260f;
                list.Add(l);
            }

            // ---------- 3) LO DE CERCA: vigas, cadenas y bombillas que cuelgan ----------
            {
                var p = new Pix(640, 300, true);
                p.Planks(0, 270, 640, 22, K(DarkWood, 0.75f), 11, false, 3); p.HLine(0, 639, 270, H(0x0c0706)); p.HLine(0, 639, 291, H(0x7a4c30));
                for (int x = 70; x < 640; x += 210)
                {
                    p.Planks(x, 0, 20, 270, K(DarkWood, 0.6f), 10, true, x); p.VLine(x, 0, 270, H(0x0c0706)); p.VLine(x + 19, 0, 270, H(0x0c0706)); p.VLine(x + 1, 0, 270, H(0x6a4228));
                    for (int k = 0; k < 26; k++) { p.Set(x + 20 + k, 270 - 26 + k, H(0x3a2416)); p.Rect(x + 20 + k, 270 - 27 + k - 5, 1, 5, H(0x2c1a10)); p.Set(x - 1 - k, 270 - 26 + k, H(0x3a2416)); p.Rect(x - 1 - k, 270 - 27 + k - 5, 1, 5, H(0x2c1a10)); }
                }
                // Jamones y ristras de ajos: es un bar, no una discoteca
                for (int i = 0; i < 4; i++) Ham(p, 118 + i * 24, 268, r);
                for (int i = 0; i < 2; i++) Garlic(p, 340 + i * 18, 268);
                for (int i = 0; i < 3; i++) Ham(p, 520 + i * 24, 268, r);
                var l = new LayerArt { name = "vigas", tex = p, ppu = 24f, depth = 0.16f, baseY = -2.6f, fill = default };
                foreach (int x in new[] { 44, 250, 452 })
                {
                    bool bad = x == 250;
                    var lamp = l.Add(x, 270, Motion.Swing, Lamp(bad)); lamp.py = 1f; lamp.amp = bad ? 9f : 4f; lamp.speed = bad ? 0.21f : 0.16f; lamp.phase = x;
                    var halo = l.Add(x, 270 - 66, bad ? Motion.Flicker : Motion.Pulse, Halo(96, H(0xffc878), 0.42f)); halo.amp = bad ? 0.3f : 0.08f; halo.phase = x;
                }
                list.Add(l);
            }
            return list;
        }

        // ------------------------------------------------------------
        //  Muebles (los usan el fondo y el terreno)
        // ------------------------------------------------------------
        private static void Poster(Pix p, int x, int y, int w, int h, Color32 paper, Action<Pix> draw)
        {
            var q = new Pix(w, h); q.Rect(0, 0, w, h, paper);
            for (int i = 0; i < w * h; i++) if (Pix.Hash(i % w, i / w, w) > 0.9f) q.P[i] = K(paper, 0.9f);
            draw(q); q.Frame(0, 0, w, h, K(paper, 0.6f));
            for (int i = 0; i < 9; i++) for (int k = 0; k < 9 - i; k++) q.P[(i) * w + (w - 1 - k)] = default;   // esquina doblada
            p.Shade(x + 3, y - 3, w, h, 0.7f); p.Blit(q, x, y);
            p.Rect(x + w / 2 - 1, y + h - 5, 3, 3, H(0xc83030));
        }

        public static void Shelf(Pix p, int x, int y, int w, int h, System.Random r, float dim)
        {
            p.Rect(x, y, w, h, K(H(0x241610), dim));
            for (int lv = 0; lv * 42 < h - 20; lv++)
            {
                int sy = y + 8 + lv * 42;
                int kind = r.Next(5);
                if (kind == 0) for (int i = 0; i < w - 30; i += 30) Crate(p, x + 4 + i, sy + 4, 27, 22, r, dim);
                else if (kind == 1) for (int i = 0; i < w - 20; i += 17) { p.Box(x + 5 + i, sy + 4, 15, 13, K(H(0xb08a58), dim * F(r, 0.8f, 1.1f))); if (r.Next(2) == 0) p.Box(x + 5 + i, sy + 17, 15, 12, K(H(0x9a7848), dim)); }
                else BottleRow(p, x + 4, sy + 4, w - 8, r, dim);
                p.Planks(x, sy, w, 5, K(Wood, dim), 5, false, lv + x); p.HLine(x, x + w - 1, sy, H(0x1a0e08)); p.HLine(x, x + w - 1, sy + 4, K(H(0xc08a54), dim));
            }
            p.Rect(x, y, 4, h, K(DarkWood, dim)); p.Rect(x + w - 4, y, 4, h, K(DarkWood, dim)); p.VLine(x, y, y + h - 1, H(0x140a06)); p.VLine(x + w - 1, y, y + h - 1, H(0x140a06)); p.VLine(x + 1, y, y + h - 1, K(H(0x9a6a40), dim));
        }

        /// <summary>Caja de botellas (de plástico rojo, o de madera).</summary>
        public static void Crate(Pix p, int x, int y, int w, int h, System.Random r, float dim = 1f)
        {
            bool plastic = r.Next(5) < 2;
            var c = K(plastic ? H(r.Next(2) == 0 ? 0xb83226 : 0x2c5a94) : Wood, dim * F(r, 0.9f, 1.1f));
            if (plastic)
            {
                p.Box(x, y, w, h, c, K(c, 0.32f));
                int gy = y + h / 5, gh = h * 2 / 5;
                for (int i = x + 4; i < x + w - 8; i += 9) { p.Rect(i, gy, 6, gh, K(c, 0.36f)); p.Rect(i + 1, gy, 3, gh - 2, K(G(r), dim)); p.VLine(i + 1, gy, gy + gh - 3, K(H(0xa0d0b0), dim)); }
                p.Rect(x + 3, y + h - h / 4, w - 6, h / 7, K(c, 1.25f)); if (w > 40) p.TextC("RATA", x + w / 2, y + h - h / 4 - 1, K(H(0xf4ead0), dim), 1);
            }
            else
            {
                p.Planks(x, y, w, h, c, Math.Max(5, h / 5), false, r.Next(999)); p.Frame(x, y, w, h, K(c, 0.3f));
                p.Planks(x + 1, y + 1, 5, h - 2, K(c, 1.12f), 5, true, 3); p.Planks(x + w - 6, y + 1, 5, h - 2, K(c, 1.12f), 5, true, 4);
                p.VLine(x + 6, y + 1, y + h - 2, K(c, 0.4f)); p.VLine(x + w - 7, y + 1, y + h - 2, K(c, 0.4f));
                if (w > 34) { string[] t = { "VINO", "RON", "FRAGIL", "QUESO", "ANIS" }; string s = t[r.Next(t.Length)]; if (Pix.TextWidth(s) < w - 14) p.TextC(s, x + w / 2, y + h / 2 - 3, K(c, 0.42f), 1); }
            }
        }

        public static void Keg(Pix p, int x, int y)
        {
            p.Barrel(x, y, 32, 41, H(0x8c9098), H(0xc8ccd4));
            p.Rect(x + 12, y + 37, 8, 4, H(0x3a3c44)); p.TextC("30L", x + 16, y + 17, H(0x3a3c44), 1);
        }

        private static void Fridge(Pix p, int x, int y)
        {
            p.Box(x, y, 64, 130, H(0x8a2028), H(0x180a0c));
            p.Rect(x + 6, y + 14, 52, 92, H(0x22384a)); p.Sky(x + 8, y + 16, 48, 88, 6, H(0x3a5a70), H(0x9ac8dc));
            var r = new System.Random(5);
            for (int s = 0; s < 4; s++) { BottleRow(p, x + 9, y + 18 + s * 22, 48, r, 1.05f); p.HLine(x + 8, x + 55, y + 17 + s * 22, H(0xd8e4ea)); }
            p.Line(x + 14, y + 30, x + 34, y + 98, H(0xffffff, 60), 2); p.Frame(x + 6, y + 14, 52, 92, H(0x120a0e), 2);
            p.TextC("BIEN FRIA", x + 32, y + 113, H(0xf8f0e0), 1);
            p.Rect(x + 56, y + 50, 3, 26, H(0xd0d4d8));
        }

        private static void Slot(Pix p, int x, int y)
        {
            p.Box(x, y, 46, 118, H(0x6a2a7a), H(0x140618)); p.Rect(x + 4, y + 4, 38, 34, H(0x3a1448)); p.TextC("777", x + 23, y + 18, H(0xf4c838), 1);
            p.Rect(x + 4, y + 42, 38, 8, H(0xb8bcc4)); for (int i = 0; i < 4; i++) p.Rect(x + 7 + i * 9, y + 44, 6, 4, H(new[] { 0xe83a3a, 0x3ac85a, 0xe8c83a, 0x3a8ae8 }[i]));
            p.Rect(x + 5, y + 54, 36, 24, H(0x100c14)); p.Rect(x + 44, y + 56, 4, 3, H(0x888c94)); p.Ball(x + 48, y + 74, 4, 4, H(0xd83030)); p.VLine(x + 47, y + 58, y + 70, H(0xc0c4cc));
            p.Rect(x + 12, y + 8, 22, 6, H(0x0c060e));
        }
        private static Pix Reels(int f) => Art(34, 22, q =>
        {
            q.Rect(0, 0, 34, 22, H(0xf0ead8));
            int[] c = { 0xd82838, 0xe8b828, 0x38a848, 0x7a3ac8 };
            for (int i = 0; i < 3; i++) { int k = (f * (i + 1) + i) % 4; q.Ball(6 + i * 11, 11 + (f % 2) * 2, 4.5f, 4.5f, H(c[k])); q.VLine(11 + i * 11, 0, 21, H(0x50404a)); }
            q.HLine(0, 33, 11, H(0xd82838, 120)); q.Frame(0, 0, 34, 22, H(0x2a1a30));
        });
        private static Pix SlotTop(int f) => Art(52, 20, q =>
        {
            q.Box(0, 0, 52, 20, H(0xd83a5a), H(0x200810)); q.TextC("PREMIO", 26, 7, H(0xfff0b0), 1);
            for (int i = 0; i < 9; i++) { q.Rect(2 + i * 6, 2, 2, 2, (i + f) % 2 == 0 ? H(0xfff6a0) : H(0x8a5a20)); q.Rect(2 + i * 6, 16, 2, 2, (i + f) % 2 == 1 ? H(0xfff6a0) : H(0x8a5a20)); }
        });
        private static Pix FanBlades() => Art(45, 45, q =>
        {
            for (int b = 0; b < 4; b++)
            {
                double a = b * Math.PI / 2;
                float cx = 22.5f, cy = 22.5f, ux = (float)Math.Cos(a), uy = (float)Math.Sin(a);
                q.Poly(H(0x9aa4a8), cx, cy, cx + ux * 20 - uy * 8, cy + uy * 20 + ux * 8, cx + ux * 21 + uy * 2, cy + uy * 21 - ux * 2);
                q.Line(cx, cy, cx + ux * 20 - uy * 8, cy + uy * 20 + ux * 8, H(0xd8e0e0));
            }
            q.Ball(22.5f, 22.5f, 4, 4, H(0x50585c));
        });
        private static Pix Beer(bool foam) => Art(52, 60, q =>
        {
            q.Glow(24, 30, 25, H(0xffc030), 0.45f);
            q.Frame(10, 8, 24, 36, H(0xffd060), 2); q.Rect(13, 11, 18, 26, H(0xf0a020, 150)); q.Ring(37, 26, 9, 2, H(0xffd060));
            for (int i = 0; i < 4; i++) q.Ball(12 + i * 7, 45 + (foam && i % 2 == 0 ? 2 : 0), 5, 4, H(0xfff4d8), false);
            if (foam) { q.Rect(17, 20, 2, 2, H(0xfff0b0)); q.Rect(25, 28, 2, 2, H(0xfff0b0)); } else { q.Rect(20, 15, 2, 2, H(0xfff0b0)); q.Rect(27, 23, 2, 2, H(0xfff0b0)); }
        });
        private static Pix Lamp(bool bad) => Art(44, 84, q =>
        {
            q.VLine(22, 24, 83, H(0x0c0808)); q.VLine(23, 24, 83, H(0x3a2c28));
            q.Poly(H(0x2c4a3c), 2, 14, 42, 14, 28, 28, 16, 28); q.Line(16, 28, 2, 14, H(0x6a9a80)); q.HLine(2, 41, 14, H(0x102018));
            q.Ball(22, 11, 5, 5, bad ? H(0xffd890) : H(0xffeab0), false); q.Rect(20, 9, 4, 4, H(0xfffbe8));
        });
        private static void Ham(Pix p, int x, int y, System.Random r)
        {
            int len = 34 + r.Next(10);
            p.VLine(x, y - 10, y, H(0x8a7a60));
            p.Poly(H(0x7a3a22), x - 2, y - 10, x + 2, y - 10, x + 9, y - len + 10, x + 5, y - len, x - 5, y - len, x - 9, y - len + 10);
            p.Line(x - 2, y - 10, x - 8, y - len + 10, H(0xb8663a)); p.Line(x - 1, y - 12, x - 6, y - len + 8, H(0x9a5030));
            p.Rect(x - 1, y - 14, 3, 5, H(0x1c1412)); p.Rect(x - 4, y - len + 6, 8, 5, H(0xe8d8b0)); p.Set(x - 1, y - len + 8, H(0xa82828));
        }
        private static void Garlic(Pix p, int x, int y)
        {
            p.VLine(x, y - 50, y, H(0xa89468));
            for (int i = 0; i < 7; i++) p.Ball(x + (i % 2 == 0 ? -3 : 3), y - 10 - i * 6, 4, 4, H(0xe4dccc));
        }

        // ------------------------------------------------------------
        //  TERRENO
        // ------------------------------------------------------------
        /// <summary>Dentro: cajas de madera y de plástico apretadas, con botellas y tablas.</summary>
        public override Pix Ground(System.Random r)
        {
            var p = new Pix(256, 256, true);
            p.Planks(0, 0, 256, 256, K(DarkWood, 0.8f), 8, false, 2);
            int[] hs = { 44, 36, 48, 40, 46, 42 };   // suman 256
            int y = 0;
            foreach (int h in hs)
            {
                int x = r.Next(40), x0 = x;
                while (x < x0 + 256)
                {
                    int w = 34 + r.Next(30); if (x + w > x0 + 256 - 24) w = x0 + 256 - x;
                    Crate(p, x, y, w, h - 1, r, F(r, 0.72f, 0.95f));
                    x += w;
                }
                p.HLine(0, 255, y + h - 1, H(0x160c08));
                y += h;
            }
            return p;
        }

        /// <summary>Encima: tablones de palé con cerveza derramada y algún tapón.</summary>
        public override Pix Skin(System.Random r)
        {
            var p = new Pix(128, 18, true);
            p.Planks(0, 0, 128, 18, H(0xa87444), 9, false, 7);
            p.HLine(0, 127, 17, H(0xe0b078)); p.HLine(0, 127, 9, H(0x3c2414)); p.HLine(0, 127, 0, H(0x24140c));
            for (int x = 0; x < 128; x++)
            {
                if (x % 32 < 7) for (int y = 0; y < 9; y++) p.Set(x, y, K(H(0x7a5030), x % 32 == 0 ? 0.5f : 1f)); else if (x % 32 == 7) for (int y = 0; y < 8; y++) p.Set(x, y, H(0x1c0f08));
                float n = Pix.Noise(x / 8f, 3f, 5, 16);
                if (n > 0.66f) { p.Set(x, 17, H(0xf0d078)); p.Set(x, 16, H(0xd89a30)); if (n > 0.76f) p.Set(x, 15, H(0xc08428)); }   // charco de cerveza
            }
            return p;
        }

        public override Pix Cave(System.Random r)
        {
            var p = new Pix(128, 128, true);
            p.Bricks(0, 0, 128, 128, H(0x2e1a18), 16, 8, 3, 0.7f);
            for (int i = 0; i < 128 * 128; i++) if (Pix.Fbm((i % 128) / 16f, (i / 128) / 16f, 2, 8) > 0.6f) p.P[i] = K(p.P[i], 0.75f);
            return p;
        }

        public override List<Pix> Buried(System.Random r) => new List<Pix>
        {
            Art(10, 26, q => q.Bottle(1, 0, 8, 26, H(0x2f6b3a), H(0xe8dcb8))),
            Art(26, 10, q => { var b = new Pix(8, 24); b.Bottle(0, 0, 8, 24, H(0x7a3f1a), H(0xe0b040)); for (int y = 0; y < 24; y++) for (int x = 0; x < 8; x++) if (b.P[y * 8 + x].a > 0) q.Set(y, x + 1, b.P[y * 8 + x]); }),
            Art(12, 12, q => { q.Ball(6, 6, 5.5f, 5.5f, H(0xc8a030)); q.TextC("R", 6, 3, H(0x6a4a10)); }),
            Art(14, 10, q => { q.Box(0, 0, 14, 10, H(0xe8e0d0)); q.Ball(4, 5, 1.6f, 1.6f, H(0x202020), false); q.Ball(10, 5, 1.6f, 1.6f, H(0x202020), false); }),   // dado
        };

        public override List<Pix> SetPieces(System.Random r)
        {
            var l = new List<Pix>();
            // Sofá tirado, con muelles fuera
            l.Add(Art(96, 44, q =>
            {
                var c = H(0x7a2a34);
                q.Box(8, 6, 80, 18, K(c, 0.9f)); q.Box(10, 18, 78, 24, c); for (int i = 0; i < 3; i++) { q.Box(11 + i * 25, 14, 25, 12, K(c, 1.18f)); q.Ball(23 + i * 25, 33, 2, 2, K(c, 0.6f), false); }
                q.Ball(9, 20, 9, 13, K(c, 1.05f)); q.Ball(87, 20, 9, 13, K(c, 0.92f)); q.Rect(12, 0, 5, 7, H(0x2a1810)); q.Rect(79, 0, 5, 7, H(0x2a1810));
                q.Rect(50, 25, 14, 4, H(0xe8dcc0)); for (int k = 0; k < 3; k++) q.Line(52 + k * 4, 27, 54 + k * 4, 34, H(0xb8bcc4)); q.Line(30, 36, 38, 24, K(c, 0.5f)); q.Rect(70, 26, 8, 3, H(0x3a6a3a));
            }));
            l.Add(Art(34, 43, q => Keg(q, 1, 1)));
            l.Add(Art(68, 84, q => { Keg(q, 0, 0); Keg(q, 34, 0); Keg(q, 17, 42); }));
            l.Add(Art(54, 42, q => Crate(q, 0, 0, 54, 42, r)));
            l.Add(Art(60, 78, q => { Crate(q, 0, 0, 60, 40, r); Crate(q, 8, 40, 44, 37, r); }));
            // Botella gigante de ron, tumbada encima de nada
            l.Add(Art(30, 86, q => { q.Bottle(1, 0, 28, 86, H(0x7a3f1a), H(0xe8dcb8)); q.TextC("RON", 15, 22, H(0x8a1f1f), 1); q.TextC("RATA", 15, 13, H(0x2a1a12), 1); }));
            // Mesa coja con tapete y taburete
            l.Add(Art(60, 34, q => { q.Planks(0, 27, 60, 6, Wood, 6, false, 1); q.Frame(0, 27, 60, 6, H(0x1a0e08)); q.Rect(6, 32, 48, 2, H(0x2f7a4a)); q.Rect(27, 0, 6, 28, Iron); q.Rect(16, 0, 28, 3, Iron); q.VLine(27, 0, 27, H(0x9a9ca6)); }));
            return l;
        }

        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(7, 18, q => q.Bottle(0, 0, 6, 18, H(0x2f6b3a), H(0xe8dcb8))),
            Art(7, 15, q => q.Bottle(0, 0, 6, 15, H(0x7a3f1a), H(0xc8382e))),
            Art(8, 9, q => { q.Rect(1, 0, 6, 8, H(0xe8a828, 220)); q.Rect(1, 6, 6, 3, H(0xfff6e0)); q.Frame(1, 0, 6, 8, H(0xd8e4e8, 200)); }),
            Art(16, 6, q => { q.Rect(0, 1, 13, 4, H(0x3a7a44)); q.Rect(12, 2, 4, 2, H(0x3a7a44)); q.HLine(1, 11, 4, H(0x9ad0a0)); }),
            Art(10, 4, q => { q.Rect(0, 0, 10, 3, H(0xb8bcc4)); q.Set(3, 3, H(0xe86a3a)); q.HLine(2, 7, 2, H(0x4a4a4e)); }),
            Art(5, 3, q => { q.Rect(0, 0, 5, 2, H(0xd8a838)); q.HLine(1, 3, 2, H(0xf8e088)); }),
            Art(13, 7, q => { q.Rect(0, 0, 6, 6, H(0xf0ead8)); q.Set(2, 3, H(0xc82838)); q.Rect(5, 1, 7, 5, H(0xf8f4e8)); q.Set(8, 3, H(0x202020)); }),
        };
    }
}
