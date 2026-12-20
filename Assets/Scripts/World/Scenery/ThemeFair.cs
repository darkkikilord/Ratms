using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — FERIA ABANDONADA: anochece sobre un parque de atracciones que
    ///  cerró hace años y en el que algo sigue encendido. La noria gira sola,
    ///  la montaña rusa está partida, las guirnaldas chisporrotean y los
    ///  peluches del tiro al pato te miran.
    /// </summary>
    public sealed class ThemeFair : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Fair;
        public override Ambient Air => Ambient.Confetti;
        public override int AirCount => 46;
        public override Color32 AirColor => Pix.C(255, 220, 180, 150);
        public override Color32 Grade => Pix.C(70, 20, 90, 24);
        public override Color32 Edge => H(0x1a1020);

        private static readonly Color32 Red = H(0xc8343c), Cream = H(0xf0dcb4), Teal = H(0x2f8a88), Gold = H(0xe8b040), Plum = H(0x3a2048);

        public override Pix Sky() { var p = new Pix(8, 200); p.Sky(0, 0, 8, 200, 18, H(0xf0965a), H(0xd85a6a), H(0x7a3a7c), H(0x38245c), H(0x1a1436)); return p; }

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();

            // ---------- 1) CIELO: estrellas, luna y nubes de tormenta rosa ----------
            {
                var p = new Pix(520, 260, true);
                for (int i = 0; i < 150; i++) { int x = r.Next(520), y = 120 + r.Next(140); p.Set(x, y, H(0xffe8d0, 90 + r.Next(150))); if (i % 14 == 0) { p.Set(x + 1, y, H(0xffffff, 120)); p.Set(x - 1, y, H(0xffffff, 120)); p.Set(x, y + 1, H(0xffffff, 120)); p.Set(x, y - 1, H(0xffffff, 120)); } }
                p.Glow(380, 206, 60, H(0xffd8b0), 0.4f); p.Ellipse(380, 206, 24, 24, H(0xffe8c8)); p.Ellipse(370, 211, 5, 4, H(0xe8c8a8)); p.Ellipse(388, 198, 7, 5, H(0xe8c8a8)); p.Ellipse(385, 216, 3, 3, H(0xe8c8a8));
                var l = new LayerArt { name = "cielo", tex = p, ppu = 14f, depth = 0.97f, baseY = -2f };
                for (int i = 0; i < 4; i++) { var c = l.Add(60 + i * 130, 92 + (i * 37) % 60, Motion.Drift, Cloud(r, i)); c.speed = 0.12f + i * 0.05f; c.front = true; }
                list.Add(l);
            }

            // ---------- 2) LA NORIA Y LA MONTAÑA RUSA ----------
            {
                var p = new Pix(700, 300, true);
                Coaster(p, 260, r);
                // Colinas de detrás con pinos
                for (int x = 0; x < 700; x++) { int h = 26 + (int)(Pix.Fbm(x / 70f, 1f, 5, 10) * 46f); for (int y = 0; y < h; y++) p.Set(x, y, y > h - 2 ? H(0x5a3a6a) : H(0x43295a)); if (x % 9 == 0) { int t = 8 + r.Next(12); for (int k = 0; k < t; k++) p.HLine(x - (t - k) / 3, x + (t - k) / 3, h + k - 1, H(0x43295a)); } }
                // Pata de la noria (la rueda es una pieza que gira)
                int wx = 150, wy = 182;
                foreach (int s in new[] { -1, 1 }) { p.Line(wx + s * 46, 0, wx, wy, H(0x2c1a3c), 5); p.Line(wx + s * 46 - 1, 0, wx - 1, wy, H(0x7a5080), 1); }
                p.Rect(wx - 34, 46, 68, 4, H(0x2c1a3c)); p.Rect(wx - 18, 100, 36, 3, H(0x2c1a3c));
                p.Mist(H(0xc05a70), 0, 90, 0.45f);
                var l = new LayerArt { name = "noria", tex = p, ppu = 18f, depth = 0.74f, baseY = -2.6f, fill = H(0x7c3c5e) };
                var wheel = l.Add(wx, wy, Motion.Spin, Wheel()); wheel.speed = 7f;
                var hub = l.Add(wx, wy, Motion.None, Art(22, 22, q => { q.Ball(11, 11, 10, 10, Gold); q.Ball(11, 11, 4, 4, Red); }));
                // Vagoneta que se quedó colgada y se balancea
                var cart = l.Add(438, 150, Motion.Swing, Cart()); cart.py = 1f; cart.amp = 7f; cart.speed = 0.13f;
                list.Add(l);
            }

            // ---------- 3) CARPAS, CASETAS Y CARRUSEL ----------
            {
                var p = new Pix(860, 260, true);
                Tent(p, 20, 0, 210, 190, Red, Cream, r);
                Booth(p, 262, 0, 118, 96, Teal, Cream, "TIRO AL PATO", r, ducks: true);
                Carousel(p, 412, 0, r);
                Booth(p, 628, 0, 96, 88, H(0x8a3a8a), Cream, "PELUCHES", r, ducks: false);
                // Entrada con arco y cara de payaso
                Clown(p, 786, 0);
                for (int x = 0; x < 860; x++) { int h = 4 + (int)(Pix.Noise(x / 20f, 0f, 3, 43) * 8f); for (int y = 0; y < h; y++) p.Set(x, y, H(0x2a1830)); if (x % 3 == 0) p.VLine(x, h, h + r.Next(5), H(0x3c2440)); }
                p.Mist(H(0x6a2c58), 0, 80, 0.3f);
                var l = new LayerArt { name = "carpas", tex = p, ppu = 22f, depth = 0.48f, baseY = -3f, fill = H(0x22122a) };
                // Bombillas de la carpa y del arco, encendiéndose por tandas
                var b1 = l.Add(125, 112, Motion.Frames, Bulbs(170, 0), Bulbs(170, 1)); b1.speed = 2.2f;
                var b2 = l.Add(786, 148, Motion.Frames, Bulbs(110, 0), Bulbs(110, 1)); b2.speed = 3f;
                var flag = l.Add(125, 190, Motion.Frames, Flag(0), Flag(1), Flag(2)); flag.px = 0f; flag.py = 0f; flag.speed = 5f;
                l.Add(321, 60, Motion.Flicker, Halo(70, H(0xffc060), 0.32f)).amp = 0.12f;
                l.Add(786, 92, Motion.Flicker, Eyes()).amp = 0.2f;
                for (int i = 0; i < 4; i++) { var hh = l.Add(440 + i * 34, 42, Motion.Bob, Horse(i)); hh.amp = 0.28f; hh.speed = 0.22f; hh.phase = i * 1.7f; }
                list.Add(l);
            }

            // ---------- 4) DE CERCA: guirnaldas, farolas y vallas rotas ----------
            {
                var p = new Pix(600, 250, true);
                var dark = H(0x1c1026);
                foreach (int x in new[] { 60, 260, 460 })
                {
                    p.Rect(x, 0, 6, 210, dark); p.VLine(x + 1, 0, 210, H(0x50345c)); p.Rect(x - 4, 0, 14, 8, dark); p.Rect(x - 3, 206, 12, 4, dark);
                    p.Ball(x + 3, 218, 8, 8, H(0xffd890), false);
                }
                for (int i = 0; i < 3; i++)
                {
                    int x0 = 63 + i * 200; p.Sag(x0, 205, x0 + 200, 205, 34, dark);
                    for (int k = 1; k < 12; k++) { float t = k / 12f; int bx = (int)(x0 + 200 * t), by = (int)(205 - 34 * 4 * t * (1 - t)); var c = H(new[] { 0xc8343c, 0xe8b040, 0x2f8a88, 0x8a3a8a }[k % 4]); if (Pix.Hash(k, i, 3) > 0.16f) p.Poly(c, bx - 6, by, bx + 6, by, bx, by - 12); }
                }
                for (int x = 0; x < 600; x += 15) { if (Pix.Hash(x, 1, 2) < 0.15f) continue; int h = 34 + r.Next(6), lean = Pix.Hash(x, 2, 2) > 0.85f ? 7 : 0; p.Poly(K(H(0x4a3050), F(r, 0.7f, 1.1f)), x, 0, x + 10, 0, x + 10 + lean, h, x + 5 + lean, h + 6, x + lean, h); }
                p.Rect(0, 12, 600, 4, H(0x3a2440)); p.Rect(0, 26, 600, 4, H(0x3a2440));
                var l = new LayerArt { name = "guirnaldas", tex = p, ppu = 24f, depth = 0.22f, baseY = -3.4f, fill = H(0x140a1a) };
                foreach (int x in new[] { 63, 263, 463 }) { var h = l.Add(x, 218, x == 263 ? Motion.Flicker : Motion.Pulse, Halo(64, H(0xffc878), 0.5f)); h.amp = x == 263 ? 0.25f : 0.12f; h.phase = x; }
                var sw = l.Add(380, 190, Motion.Swing, Balloon()); sw.py = 0f; sw.amp = 8f; sw.speed = 0.18f;
                list.Add(l);
            }
            return list;
        }

        private static Pix Cloud(System.Random r, int k)
        {
            var p = new Pix(110, 40); var c = H(k % 2 == 0 ? 0xe88a8a : 0xb86a94);
            for (int i = 0; i < 9; i++) { float x = 16 + i * 10, h = 7 + (float)Math.Sin(i * 0.4) * 8 + r.Next(5); p.Ellipse(x, 10 + h * 0.4f, 13, h * 0.8f, K(c, 0.78f)); }
            for (int i = 0; i < 8; i++) { float x = 20 + i * 10, h = 5 + (float)Math.Sin(i * 0.45) * 7; p.Ellipse(x - 2, 13 + h * 0.55f, 10, h * 0.6f, c); }
            for (int i = 0; i < p.P.Length; i++) if (p.P[i].a > 0) p.P[i].a = 170;
            for (int x = 0; x < 110; x++) for (int y = 0; y < 8; y++) p.Clear(x, y);
            return p;
        }

        private static Pix Wheel() => Art(241, 241, q =>
        {
            float c = 120.5f; var iron = H(0x8a5a8a); var dark = H(0x3a2048);
            for (int i = 0; i < 16; i++) { double a = i * Math.PI / 8; q.Line(c, c, c + (float)Math.Cos(a) * 100, c + (float)Math.Sin(a) * 100, i % 2 == 0 ? iron : dark, i % 2 == 0 ? 2 : 1); }
            q.Ring(c, c, 102, 3, iron); q.Ring(c, c, 99, 1, dark); q.Ring(c, c, 76, 2, iron); q.Ring(c, c, 40, 2, dark);
            int[] cab = { 0xc8343c, 0xe8b040, 0x2f8a88, 0xf0dcb4 };
            for (int i = 0; i < 16; i++)
            {
                double a = i * Math.PI / 8; float x = c + (float)Math.Cos(a) * 104, y = c + (float)Math.Sin(a) * 104;
                if (i == 5) continue;   // falta una cabina...
                q.Ball(x, y, 9, 9, H(cab[i % 4])); q.Rect((int)x - 4, (int)y - 1, 8, 4, H(0x2a1a30));
                if (i % 3 == 0) q.Rect((int)x - 3, (int)y, 6, 2, H(0xffe08a));
            }
            for (int i = 0; i < 48; i++) { double a = i * Math.PI / 24; if (Pix.Hash(i, 0, 8) > 0.22f) q.Rect((int)(c + Math.Cos(a) * 88), (int)(c + Math.Sin(a) * 88), 2, 2, H(i % 2 == 0 ? 0xffe8a0 : 0xff9a7a)); }
        });

        private static void Coaster(Pix p, int x0, System.Random r)
        {
            var iron = H(0x5a3468); var hi = H(0x96608e);
            Func<float, float> track = t => 70 + 92 * (float)Math.Pow(Math.Abs(Math.Cos(t * 3.1)), 1.4) + 20 * (float)Math.Sin(t * 7);
            for (int i = 0; i < 400; i++)
            {
                float t = i / 400f; int x = x0 + i, y = (int)track(t);
                bool gap = i > 176 && i < 214;   // el tramo que se cayó
                if (!gap) { p.Rect(x, y, 1, 3, iron); p.Set(x, y + 3, hi); if (i % 4 == 0) p.VLine(x, y + 3, y + 5, iron); }
                if (i % 20 == 0 && !gap) { p.VLine(x, 0, y, iron); p.VLine(x + 1, 0, y, K(iron, 0.7f)); if (i + 20 < 400 && !(i + 20 > 176 && i < 214)) for (int b = 14; b < Math.Min(y, track((i + 20) / 400f)) - 16; b += 26) { p.Line(x, b, x + 20, b + 24, K(iron, 0.85f)); p.Line(x, b + 24, x + 20, b, K(iron, 0.85f)); } }
            }
            p.Line(x0 + 176, track(0.44f), x0 + 190, track(0.44f) - 26, iron, 3); p.Line(x0 + 214, track(0.535f), x0 + 204, track(0.535f) - 18, iron, 3);
        }

        private static Pix Cart() => Art(34, 40, q => { q.VLine(17, 20, 39, H(0x3a2048)); q.Box(2, 0, 30, 15, H(0xc8343c), H(0x240c18)); q.Rect(5, 13, 10, 8, H(0x5a3468)); q.Rect(19, 13, 10, 8, H(0x5a3468)); q.Poly(Gold, 2, 4, 12, 4, 6, 12); q.Ball(8, 1, 3, 3, H(0x2a2030)); q.Ball(26, 1, 3, 3, H(0x2a2030)); });

        private static void Tent(Pix p, int x, int y, int w, int h, Color32 a, Color32 b, System.Random r)
        {
            int cx = x + w / 2, wall = h * 46 / 100;
            for (int j = 0; j < wall; j++) for (int i = 8; i < w - 8; i++) { bool s = (i / 15) % 2 == 0; float k = 0.62f + 0.3f * (1f - Math.Abs(i / (float)w - 0.35f) * 1.6f) + (i % 15 == 0 ? -0.12f : i % 15 == 4 ? 0.07f : 0f); p.Set(x + i, y + j, K(s ? a : b, k)); }
            for (int j = 0; j < h - wall; j++)
            {
                float t = j / (float)(h - wall); float half = (w / 2f) * (float)Math.Pow(1f - t, 1.45f) + 2f;
                for (int i = (int)-half; i <= half; i++) { float u = i / half; int s = (int)Math.Floor((u + 1f) * 5f); p.Set(cx + i, y + wall + j, K(s % 2 == 0 ? a : b, 1.02f - Math.Abs(u + 0.3f) * 0.42f)); }
            }
            for (int i = 0; i < w; i += 12) p.Poly(i / 12 % 2 == 0 ? Gold : K(a, 0.8f), x + i, y + wall + 3, x + i + 12, y + wall + 3, x + i + 6, y + wall - 8);
            p.HLine(x, x + w, y + wall + 3, H(0x2a1020)); p.HLine(x, x + w, y + wall + 4, K(Gold, 1.1f));
            // Puerta oscura con cortinas y un desgarrón
            p.Poly(H(0x140818), cx - 22, y, cx + 22, y, cx + 12, y + wall - 14, cx - 12, y + wall - 14); p.Line(cx - 22, y, cx - 12, y + wall - 14, Gold, 2); p.Line(cx + 22, y, cx + 12, y + wall - 14, Gold, 2);
            p.Rect(cx - 8, y + 30, 3, 2, H(0xff5040)); p.Rect(cx + 5, y + 30, 3, 2, H(0xff5040));   // ojos dentro
            p.Poly(H(0x2a1430), x + w - 56, y + wall + 34, x + w - 46, y + wall + 10, x + w - 40, y + wall + 24);
            p.VLine(cx, y + h, y + h + 14, H(0x3a2048));
        }

        private static void Booth(Pix p, int x, int y, int w, int h, Color32 c, Color32 b, string name, System.Random r, bool ducks)
        {
            p.Rect(x, y, w, h, H(0x22122c)); p.Planks(x, y, w, 30, K(c, 0.75f), 10, true, x); p.Rect(x - 3, y + 28, w + 6, 5, K(b, 0.8f)); p.HLine(x - 3, x + w + 2, y + 28, H(0x1a0c20));
            for (int s = 0; s < 2; s++)
            {
                int sy = y + 40 + s * 22; p.Rect(x + 5, sy, w - 10, 2, H(0x6a4a30));
                for (int i = x + 10; i < x + w - 12; i += ducks ? 17 : 15)
                {
                    if (ducks) { p.Ball(i + 4, sy + 6, 5, 4, H(0xf0c030)); p.Ball(i + 8, sy + 11, 3, 3, H(0xf0c030)); p.Rect(i + 11, sy + 10, 3, 1, H(0xe07020)); p.Set(i + 9, sy + 12, H(0x101010)); }
                    else Teddy(p, i + 5, sy + 2, 0.42f, H(new[] { 0x9a6a44, 0xc87a94, 0x6a7ab0 }[(i + s) % 3]), r);
                }
            }
            p.Rect(x, y, 4, h, K(b, 0.7f)); p.Rect(x + w - 4, y, 4, h, K(b, 0.6f));
            for (int i = 0; i < w + 12; i++) for (int j = 0; j < 20 - (i % 14 == 0 ? 1 : 0); j++) p.Set(x - 6 + i, y + h - 4 + j + (j < 4 && (i % 14 < 3 || i % 14 > 10) ? 99 : 0), K((i / 14) % 2 == 0 ? c : b, 0.82f + j * 0.018f));
            int tw = Pix.TextWidth(name) + 10; p.Box(x + w / 2 - tw / 2, y + h + 15, tw, 13, K(H(0x3a2048), 1.1f), Gold); p.TextC(name, x + w / 2, y + h + 18, H(0xffe0a0), 1);
        }

        /// <summary>Oso de peluche. Cuanto más grande, peor cara.</summary>
        public static void Teddy(Pix p, float x, float y, float s, Color32 c, System.Random r)
        {
            p.Ball(x - 9 * s, y + 5 * s, 7 * s, 5 * s, K(c, 0.9f)); p.Ball(x + 9 * s, y + 5 * s, 7 * s, 5 * s, K(c, 0.9f));
            p.Ball(x, y + 17 * s, 13 * s, 15 * s, c); p.Ball(x, y + 15 * s, 8 * s, 10 * s, K(c, 1.25f), false);
            p.Ball(x - 13 * s, y + 20 * s, 5 * s, 9 * s, K(c, 0.92f)); p.Ball(x + 13 * s, y + 20 * s, 5 * s, 9 * s, K(c, 0.85f));
            p.Ball(x - 9 * s, y + 46 * s, 5 * s, 5 * s, c); p.Ball(x + 9 * s, y + 46 * s, 5 * s, 5 * s, c);
            p.Ball(x, y + 38 * s, 12 * s, 11 * s, c); p.Ball(x, y + 34 * s, 6 * s, 5 * s, K(c, 1.3f), false);
            if (s < 0.7f) { p.Set((int)(x - 4 * s), (int)(y + 40 * s), H(0x100810)); p.Set((int)(x + 4 * s), (int)(y + 40 * s), H(0x100810)); return; }
            p.Ball(x, y + 37 * s, 2.4f * s, 1.8f * s, H(0x1a1014), false);
            p.Ball(x - 5 * s, y + 42 * s, 2.4f * s, 2.4f * s, H(0x140a10), false); p.Set((int)(x - 5.5f * s), (int)(y + 43 * s), H(0xffffff));
            // El otro ojo le cuelga de un hilo
            p.VLine((int)(x + 5 * s), (int)(y + 35 * s), (int)(y + 42 * s), H(0xd8c8b0)); p.Ball(x + 5 * s, y + 34 * s, 2.2f * s, 2.2f * s, H(0x140a10), false);
            for (int i = -3; i <= 3; i++) { p.Set((int)(x + i * 1.6f * s), (int)(y + (31 - Math.Abs(i) * 0.4f) * s), H(0x1a1014)); p.VLine((int)(x + i * 1.6f * s), (int)(y + 30 * s), (int)(y + 32 * s), H(0x1a1014)); }
            for (int i = 0; i < 6; i++) p.HLine((int)(x - 2 * s), (int)(x + 2 * s), (int)(y + (8 + i * 3) * s), K(c, 0.5f));
            p.Rect((int)(x + 3 * s), (int)(y + 22 * s), (int)(5 * s), (int)(5 * s), H(0xc84a4a)); p.Frame((int)(x + 3 * s), (int)(y + 22 * s), (int)(5 * s), (int)(5 * s), H(0xf0dcb4));
        }

        private static void Carousel(Pix p, int x, int y, System.Random r)
        {
            int w = 180, cx = x + w / 2;
            p.Rect(x, y, w, 12, H(0x7a2838)); for (int i = 0; i < w; i += 12) p.Rect(x + i, y + 2, 6, 8, Gold); p.HLine(x, x + w - 1, y + 12, Cream);
            p.Rect(cx - 16, y + 12, 32, 88, H(0x5a2a50)); for (int i = 0; i < 4; i++) { p.Ellipse(cx, y + 26 + i * 20, 10, 8, H(0x9ac0c8)); p.Ellipse(cx - 3, y + 28 + i * 20, 4, 3, H(0xe0f0f0)); }
            for (int i = 0; i < w; i++) { float u = i / (float)w * 2 - 1; int hh = (int)(36 * Math.Sqrt(Math.Max(0, 1 - u * u * 0.96f))); for (int j = 0; j < hh; j++) p.Set(x + i, y + 104 + j, K((i / 15) % 2 == 0 ? Red : Cream, 1f - Math.Abs(u + 0.3f) * 0.4f)); }
            for (int i = 0; i < w; i += 10) { p.Ball(x + i + 5, y + 101, 5, 6, (i / 10) % 2 == 0 ? Gold : Teal, false); p.Rect(x + i + 4, y + 106, 2, 2, H(0xfff0b0)); }
            for (int i = 0; i < 4; i++) { p.VLine(x + 28 + i * 34 + (i > 1 ? 20 : 0), y + 12, y + 100, Gold); }
            p.Ball(cx, y + 146, 5, 7, Gold);
        }
        private static Pix Horse(int k) => Art(34, 30, q =>
        {
            var c = H(new[] { 0xf0e4d0, 0xb07a94, 0x7a9ab0, 0xe0c070 }[k]);
            q.Ball(17, 14, 11, 6, c); q.Poly(c, 23, 15, 28, 26, 33, 24, 30, 19, 27, 14); q.Line(24, 22, 28, 27, H(0x5a2a50), 2); q.Line(7, 16, 2, 8, H(0x5a2a50), 2);
            q.Line(10, 10, 7, 2, K(c, 0.8f), 2); q.Line(24, 10, 28, 4, K(c, 0.8f), 2); q.Line(13, 10, 15, 2, K(c, 0.7f), 2); q.Rect(13, 15, 8, 5, H(0xc8343c)); q.Set(30, 23, H(0x100810));
        });

        private static void Clown(Pix p, int x, int y)
        {
            var skin = H(0xe8d4c0); int cy = y + 92;
            p.Rect(x - 60, y, 14, 120, H(0x8a2a3a)); p.Rect(x + 46, y, 14, 120, H(0x8a2a3a)); for (int i = 0; i < 120; i += 16) { p.Rect(x - 60, y + i, 14, 8, Cream); p.Rect(x + 46, y + i, 14, 8, Cream); }
            p.Ball(x - 42, cy + 14, 18, 20, H(0xe07a30)); p.Ball(x + 42, cy + 14, 18, 20, H(0xe07a30)); p.Ball(x, cy, 44, 46, skin);
            // La boca ES la puerta
            p.Ellipse(x, y + 46, 36, 42, H(0xb02838)); p.Ellipse(x, y + 44, 30, 36, H(0x10060e)); p.Rect(x - 36, y, 72, 10, H(0x10060e));
            for (int i = -2; i <= 2; i++) { p.Poly(H(0xf4ecd8), x + i * 11 - 5, y + 78 - Math.Abs(i) * 5, x + i * 11 + 5, y + 78 - Math.Abs(i) * 5, x + i * 11, y + 66 - Math.Abs(i) * 5); }
            p.Ball(x, cy + 8, 8, 8, H(0xd82838));
            foreach (int s in new[] { -1, 1 }) { p.Ellipse(x + s * 18, cy + 22, 9, 12, H(0x3a6ab0)); p.Ellipse(x + s * 18, cy + 21, 6, 7, H(0xf8f4e8)); p.Line(x + s * 8, cy + 36, x + s * 28, cy + 42, H(0x3a1a20), 2); }
            p.Poly(H(0x2f8a88), x - 22, cy + 40, x + 22, cy + 40, x + 6, cy + 74); p.Ball(x + 6, cy + 75, 6, 6, Gold);
            p.Box(x - 56, y + 126, 112, 0 + 16, H(0x3a2048), Gold); p.TextC("RATOLANDIA", x, y + 131, H(0xffd870), 1);
            p.Line(x - 30, cy + 34, x - 18, cy - 6, K(skin, 0.6f)); p.Line(x - 18, cy - 6, x - 24, cy - 20, K(skin, 0.6f));   // grieta
        }
        private static Pix Eyes() => Art(60, 24, q => { foreach (int x in new[] { 12, 48 }) { q.Glow(x, 12, 12, H(0xff4030), 0.7f); q.Rect(x - 2, 10, 4, 4, H(0xffe080)); } });

        private static Pix Bulbs(int w, int f) => Art(w, 8, q => { for (int i = 0; i * 9 < w - 4; i++) { if (Pix.Hash(i, 3, w) < 0.14f) continue; bool on = (i + f) % 2 == 0; if (on) q.Glow(i * 9 + 3, 4, 4, H(0xffd070), 0.8f); q.Rect(i * 9 + 2, 3, 2, 2, on ? H(0xfff8d0) : H(0x8a5a40)); } });
        private static Pix Flag(int f) => Art(26, 24, q => { q.VLine(0, 0, 23, H(0x2a1a30)); for (int i = 1; i < 24; i++) { int o = (int)Math.Round(Math.Sin(i * 0.4 + f * 2.1) * 1.6 * i / 24f); int h = 11 - i * 10 / 24; for (int j = 0; j < h; j++) q.Set(i, 12 + o + j, K(Gold, 0.85f + 0.2f * (float)Math.Sin(i * 0.4 + f * 2.1))); } });
        private static Pix Balloon() => Art(24, 70, q => { q.Sag(12, 0, 11, 44, 3, H(0xd8c8d0)); q.Ball(12, 56, 10, 12, H(0xd83040)); q.Poly(H(0x9a1a2a), 9, 43, 15, 43, 12, 47); q.Rect(7, 60, 2, 4, H(0xffc0c0)); });

        // ------------------------------------------------------------
        //  TERRENO: tarima de madera pintada, tierra apisonada y trastos de feria
        // ------------------------------------------------------------
        public override Pix Ground(System.Random r)
        {
            var p = new Pix(256, 256, true);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float n = Pix.Fbm(x / 32f, y / 32f, 4, 8), k = 0.82f + (float)Math.Floor(n * 5f + Pix.Bayer(x, y) * 0.8f) / 5f * 0.42f;
                    var c = H(0x6a4658);
                    float s = Pix.Noise(x / 64f, y / 10f + Pix.Noise(x / 32f, 0f, 6, 8) * 2.5f, 12, 4);
                    if (s > 0.68f) c = H(0x7c5260); else if (s < 0.28f) c = H(0x563a50);
                    p.P[y * 256 + x] = K(c, k);
                }
            // Vigas de la tarima hundidas y lonas a rayas enterradas
            for (int i = 0; i < 5; i++)
            {
                int x = r.Next(256), y = r.Next(256), w = 50 + r.Next(50); p.Planks(x, y, w, 9, K(H(0x8a5a44), 0.85f), 9, false, i); p.Frame(x, y, w, 9, H(0x2a1620));
            }
            for (int i = 0; i < 4; i++)
            {
                int x = r.Next(256), y = r.Next(256); for (int a = 0; a < 46; a++) for (int b = 0; b < 12 - Math.Abs(a - 23) / 4; b++) p.Set(x + a, y + b + (int)(Math.Sin(a * 0.25) * 2), K((a / 6) % 2 == 0 ? Red : Cream, 0.72f));
            }
            for (int i = 0; i < 70; i++) { int x = r.Next(256), y = r.Next(256); var c = H(new[] { 0xc8343c, 0xe8b040, 0x2f8a88, 0xf0dcb4, 0x8a3a8a }[r.Next(5)]); p.Rect(x, y, 2, 1 + r.Next(2), K(c, 0.85f)); }   // confeti viejo
            for (int i = 0; i < 16; i++) { int x = r.Next(256), y = r.Next(256); p.Ball(x, y, 3 + r.Next(4), 2 + r.Next(3), H(0x806a74)); }
            return p;
        }

        public override Pix Skin(System.Random r)
        {
            var p = new Pix(128, 18, true);
            p.Planks(0, 0, 128, 18, H(0xb07a54), 16, true, 5); p.HLine(0, 127, 0, H(0x3a2028));
            for (int x = 0; x < 128; x++)
            {
                for (int y = 13; y < 18; y++) p.Set(x, y, K((x / 16) % 2 == 0 ? Red : Cream, y == 17 ? 1.2f : y == 13 ? 0.62f : 0.95f));   // canto pintado a rayas
                if (Pix.Hash(x, 1, 4) > 0.8f) p.Set(x, 13 + (int)(Pix.Hash(x, 2, 4) * 4), H(0x8a5a44));   // pintura saltada
                if (x % 16 == 4) { p.Set(x, 10, H(0xe0d0b0)); p.Set(x, 9, H(0x3a2028)); }
            }
            return p;
        }

        public override List<Pix> Buried(System.Random r) => new List<Pix>
        {
            Art(22, 22, q => { q.Ball(11, 11, 10, 10, H(0xb08a3a)); q.Ring(11, 11, 8, 1, H(0x6a4a1a)); q.TextC("1", 11, 8, H(0x6a4a1a)); }),
            Art(26, 30, q => Teddy(q, 13, 1, 0.55f, H(0x8a5a54), r)),
            Art(30, 10, q => { q.Box(0, 0, 30, 10, H(0xe8c890)); q.TextC("VALE", 15, 2, H(0xa03040)); }),
            Art(18, 12, q => { q.Ball(8, 6, 7, 5, H(0xd8a828)); q.Ball(13, 8, 4, 4, H(0xd8a828)); q.Rect(16, 7, 2, 2, H(0xd86a20)); }),
        };

        public override List<Pix> SetPieces(System.Random r)
        {
            var l = new List<Pix>();
            l.Add(Art(74, 48, q => Bumper(q, 0xc8343c, "7"))); l.Add(Art(74, 48, q => Bumper(q, 0x2f8a88, "13")));
            l.Add(Art(46, 76, q => Teddy(q, 23, 1, 1.45f, H(0x9a6248), r)));
            // Carrito de palomitas
            l.Add(Art(52, 72, q =>
            {
                q.Box(4, 8, 44, 24, Red); q.TextC("POP", 26, 17, Cream, 1); q.Rect(6, 32, 40, 24, H(0xd8e8e8, 251)); q.Frame(5, 32, 42, 25, Gold, 2);
                for (int i = 0; i < 46; i++) q.Ball(9 + (float)r.NextDouble() * 34, 35 + (float)r.NextDouble() * 11, 2.4f, 2.2f, H(r.Next(3) == 0 ? 0xf0d070 : 0xfff4d8), false);
                for (int i = 0; i < 52; i++) for (int j = 0; j < 12; j++) if (Math.Abs(i - 26) < 26 - j) q.Set(i, 57 + j, K((i / 7) % 2 == 0 ? Red : Cream, 1.05f - j * 0.02f));
                foreach (int x in new[] { 13, 39 }) { q.Ring(x, 8, 8, 2, H(0x2a1a30)); q.Ball(x, 8, 2.5f, 2.5f, Gold); q.Line(x - 7, 8, x + 7, 8, H(0x2a1a30)); q.Line(x, 1, x, 15, H(0x2a1a30)); }
            }));
            // Taquilla
            l.Add(Art(50, 82, q =>
            {
                q.Planks(2, 0, 46, 60, Teal, 8, true, 2); q.Frame(2, 0, 46, 60, H(0x102428)); q.Rect(10, 26, 30, 24, H(0x1a1020)); q.Frame(10, 26, 30, 24, Gold, 2); q.Rect(8, 22, 34, 4, Cream);
                for (int i = 0; i < 50; i++) for (int j = 0; j < 14; j++) q.Set(i, 58 + j - (j == 0 && i % 10 < 3 ? 1 : 0), K((i / 10) % 2 == 0 ? Red : Cream, 0.9f + j * 0.015f)); q.Rect(6, 71, 38, 11, H(0x3a2048)); q.Frame(6, 71, 38, 11, Gold); q.TextC("CAJA", 25, 73, H(0xffe0a0), 1); q.TextC("CERRADO", 26, 34, H(0xc83a3a), 1);
            }));
            // Caballito del tiovivo, arrancado
            l.Add(Art(60, 66, q =>
            {
                q.Rect(28, 0, 4, 66, Gold); q.VLine(28, 0, 65, H(0xfff0b0)); var c = H(0xf0e4d0);
                q.Ball(30, 30, 21, 11, c); q.Poly(c, 42, 32, 50, 56, 59, 52, 55, 42, 50, 30); q.Line(43, 46, 50, 57, H(0x8a3a5a), 4); q.Line(10, 34, 3, 18, H(0x8a3a5a), 4);
                q.Line(16, 22, 10, 6, K(c, 0.8f), 4); q.Line(44, 22, 52, 10, K(c, 0.85f), 4); q.Line(22, 20, 26, 5, K(c, 0.7f), 4); q.Box(22, 32, 16, 10, Red); q.Ball(53, 49, 1.8f, 1.8f, H(0x100810), false); q.Line(30, 26, 36, 18, H(0x6a5a50));
            }));
            return l;
        }
        private static void Bumper(Pix q, int col, string num)
        {
            var c = H(col);
            q.Rect(46, 12, 2, 36, H(0x9aa0a8)); q.Rect(42, 46, 10, 2, H(0xd8dce0));
            q.Rect(0, 2, 74, 9, H(0x241a28)); q.Rect(1, 8, 72, 2, H(0x5a4a5c)); q.Poly(c, 4, 10, 70, 10, 66, 22, 54, 26, 46, 18, 26, 18, 20, 30, 10, 30); q.Line(10, 30, 20, 30, K(c, 1.4f)); q.Line(54, 26, 66, 22, K(c, 1.4f)); q.Line(4, 11, 70, 11, K(c, 0.5f));
            q.Rect(22, 18, 9, 11, H(0x3a2a38)); q.Line(44, 18, 38, 26, H(0x2a1a28), 2); q.Ring(36, 27, 4, 1.4f, H(0x2a1a28)); q.Ball(65, 17, 3, 3, H(0xfff0b0)); q.Ball(14, 19, 7, 7, Cream); q.TextC(num, 14, 16, H(0x2a1a28), 1);
        }

        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(8, 10, q => { q.Poly(Red, 0, 0, 8, 0, 4, 1); q.Rect(1, 0, 6, 6, Cream); q.VLine(2, 0, 5, Red); q.VLine(5, 0, 5, Red); q.Ball(4, 7, 3.5f, 2.6f, H(0xfff4d8), false); }),
            Art(7, 13, q => { q.VLine(3, 0, 7, H(0xe8dcc0)); q.Ball(3.5f, 9, 3.5f, 3.5f, H(0xf08ab8), false); q.Set(2, 10, H(0xffd0e4)); }),
            Art(12, 5, q => { q.Rect(0, 0, 12, 4, H(0xe8c890)); q.HLine(2, 9, 2, H(0xa03040)); }),
            Art(9, 7, q => { q.Ball(4, 3, 4, 3, H(0xf0c030), false); q.Ball(7, 5, 2, 2, H(0xf0c030), false); q.Set(8, 5, H(0xe07020)); }),
            Art(6, 16, q => { q.Sag(3, 0, 2, 8, 1, H(0xc8b8c0)); q.Ball(3, 12, 3, 4, Teal, false); }),
            Art(7, 8, q => { for (int i = 0; i < 4; i++) q.Line(3, 0, i * 2, 5 + i % 2 * 2, H(0x5a6a3a)); }),
            Art(5, 7, q => { for (int i = 0; i < 3; i++) q.Line(2, 0, i * 2, 4 + i % 2 * 2, H(0x4a5a34)); }),
        };
    }
}
