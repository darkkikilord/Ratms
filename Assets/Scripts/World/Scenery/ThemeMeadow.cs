using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — PRADERA: el frente. Una campiña verde que ya ha visto demasiada
    ///  guerra: molino con las aspas girando, colinas con un pueblo, alambradas,
    ///  un globo de observación, cuervos y zepelín. Por debajo, tierra con raíces,
    ///  estratos, piedras y restos de trincheras.
    /// </summary>
    public sealed class ThemeMeadow : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Meadow;
        public override Ambient Air => Ambient.Leaves;
        public override int AirCount => 26;
        public override Color32 AirColor => Pix.C(180, 210, 110, 200);
        public override Color32 Shafts => Pix.C(255, 240, 190, 22);
        public override Color32 Edge => H(0x241608);

        public override Pix Sky() { var p = new Pix(8, 220); p.Sky(0, 0, 8, 220, 16, H(0xf4e4b4), H(0xc8dcd8), H(0x8ab8de), H(0x5a8ccc), H(0x4070b4)); return p; }

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();
            // ---------- 1) Montañas azules muy lejos ----------
            {
                // 1.0: montañas de verdad (Lucy): sol, tres cordilleras que se pierden en la bruma, aristas,
                // canales con nieve y niebla en los valles. Antes eran cinco conos lisos.
                var p = new Pix(960, 200, true);
                p.Glow(250, 128, 70, H(0xfff4c8), 0.55f); p.Ellipse(250, 128, 15, 15, H(0xfff2c0)); p.Ellipse(250, 128, 12, 12, H(0xfffbe8));
                Range(p, 101, 11, 62, 126, 1.05f, H(0xb4c6da), H(0x98acc6), H(0xe6eef6), 104);
                p.Mist(H(0xdce6ee), 20, 88, 0.75f);
                Range(p, 202, 8, 66, 166, 1.35f, H(0x97adc8), H(0x6d84a6), H(0xf6fafe), 112);
                p.Mist(H(0xd2dee8), 10, 74, 0.72f);
                Range(p, 303, 9, 40, 84, 0.72f, H(0x7f9a98), H(0x5f7c80), H(0xf6fafe), 900);
                Pines(p, 404, 46, H(0x55726c));
                p.Mist(H(0xcfdcdc), 0, 52, 0.62f);
                var l = new LayerArt { name = "montes", tex = p, ppu = 12f, depth = 0.95f, baseY = -1f, fill = H(0xc0d0da) };
                for (int i = 0; i < 7; i++) { var c = l.Add(40 + i * 137, 124 + (i * 31) % 52, Motion.Drift, Cloud(r, 90 + r.Next(80))); c.speed = 0.22f + i * 0.06f; }
                for (int i = 0; i < 3; i++) { var b = l.Add(150 + i * 310, 96 + i * 13, Motion.Drift, Birds(i)); b.speed = 0.3f + i * 0.1f; }
                var z = l.Add(200, 150, Motion.Drift, Zeppelin()); z.speed = 0.35f;
                list.Add(l);
            }
            // ---------- 2) Colinas con pueblo, iglesia y molino ----------
            {
                var p = new Pix(720, 200, true);
                for (int x = 0; x < 720; x++)
                {
                    float h = 46 + Pix.Fbm(x / 110f, 2f, 11, 7) * 50f;
                    for (int y = 0; y < h; y++)
                    {
                        float f = Pix.Noise(x / 22f, y / 9f, 4, 33);
                        var c = (y / 7 + (int)(f * 2)) % 3 == 0 ? H(0x8aa860) : H(0x7a9a58);   // campos arados
                        if (x % 60 < 3 && y < h - 2) c = H(0x6a8a4c);
                        if (y > h - 3) c = H(0x9ab86c);
                        p.Set(x, y, c);
                    }
                    if (x % 23 == 0) { int far = r.Next(7); if (far < 3) p.Foliage(x, h + 4, 7 + far, 7, H(far == 0 ? 0x5a7a44 : far == 1 ? 0x68803e : 0x4e7048), r, 6); else if (far < 6) Trees.Draw(p, far - 2, x, (int)h - 2, 0.26f + 0.05f * far, H(0x56763f), H(0x5a4a38), r); }
                }
                Village(p, 470, 72, r);
                // Granja y molino (las aspas son una pieza que gira)
                p.Box(210, 58, 40, 30, H(0xd8c8a8)); p.Poly(H(0x9a3a2a), 205, 88, 255, 88, 230, 106); p.Window(218, 68, 8, 8, H(0x5a4a3a), H(0xf8e8a8), true); p.Rect(236, 58, 8, 14, H(0x5a3a2a));
                p.Poly(H(0xe8e0d0), 286, 56, 312, 56, 306, 124, 292, 124); p.Poly(H(0x9a3a2a), 288, 124, 310, 124, 299, 140); p.Rect(295, 56, 8, 14, H(0x5a3a2a)); p.Window(296, 92, 6, 8, H(0x5a4a3a), H(0x3a3a4a), false);
                p.Mist(H(0xd8e4d0), 0, 100, 0.42f);
                var l = new LayerArt { name = "pueblo", tex = p, ppu = 16f, depth = 0.8f, baseY = -2f, fill = H(0x8aa060) };
                var mill = l.Add(299, 128, Motion.Spin, Sails()); mill.speed = -22f;
                var balloon = l.Add(120, 168, Motion.Bob, ObsBalloon()); balloon.amp = 0.25f; balloon.speed = 0.1f;
                for (int i = 0; i < 3; i++) { var b = l.Add(100 + i * 230, 150 + i * 9, Motion.Drift, Birds(i)); b.speed = 0.6f + i * 0.2f; }
                list.Add(l);
            }
            // ---------- 3) El frente: bosque quemado, alambradas y un tanque reventado ----------
            {
                var p = new Pix(820, 220, true);
                for (int x = 0; x < 820; x++)
                {
                    float h = 30 + Pix.Fbm(x / 80f, 5f, 21, 11) * 36f;
                    for (int y = 0; y < h; y++) p.Set(x, y, y > h - 3 ? H(0x5e7a3a) : H(0x4a6230));
                }
                // 0.99.21: cada árbol, distinto (Trees)
                var deal = Trees.Deal(r, 11); int[] greens = { 0x4a6a34, 0x55703a, 0x3f6238, 0x5e7434 };
                for (int i = 0; i < 11; i++) Trees.Draw(p, deal[i], 34 + i * 74 + r.Next(24), 32 + r.Next(8), 0.92f + (float)r.NextDouble() * 0.4f, H(greens[r.Next(4)]), H(0x4a3828), r);
                // Tanque tumbado
                int tx = 540;
                p.Poly(H(0x5a5a3c), tx, 36, tx + 92, 36, tx + 100, 52, tx + 84, 64, tx + 8, 64, tx - 6, 50); p.Rect(tx + 30, 64, 36, 18, H(0x6a6a48)); p.Line(tx + 66, 76, tx + 118, 88, H(0x4a4a34), 4);
                for (int i = 0; i < 6; i++) p.Ball(tx + 10 + i * 15, 42, 6, 6, H(0x3a3a2a)); p.Line(tx + 2, 34, tx + 96, 34, H(0x2a2a1e), 2); p.Rect(tx + 44, 68, 8, 6, H(0x1a1a12));
                Wire(p, 0, 820, 40, r);
                p.Mist(H(0xc8d4b8), 0, 60, 0.3f);
                var l = new LayerArt { name = "frente", tex = p, ppu = 20f, depth = 0.6f, baseY = -2.6f, fill = H(0x48602e) };
                var smoke = l.Add(tx + 52, 84, Motion.Frames, Smoke(0), Smoke(1), Smoke(2), Smoke(3)); smoke.py = 0f; smoke.speed = 3f;
                for (int i = 0; i < 2; i++) { var c = l.Add(200 + i * 300, 120, Motion.Drift, Crows(i)); c.speed = -0.8f - i * 0.3f; }
                list.Add(l);
            }
            // ---------- 4) Delante: sacos, postes y flores ----------
            {
                var p = new Pix(700, 120, true);
                for (int x = 0; x < 700; x++) { int h = 10 + (int)(Pix.Noise(x / 30f, 0f, 3, 24) * 10f); for (int y = 0; y < h; y++) p.Set(x, y, H(0x3e5a28)); for (int k = 0; k < 2; k++) if (Pix.Hash(x, k, 7) > 0.45f) p.VLine(x, h, h + 2 + (int)(Pix.Hash(x, k, 8) * 7), K(H(0x5a8a34), 0.8f + k * 0.25f)); }
                for (int i = 0; i < 8; i++) { int x = r.Next(700); p.Rect(x, 14, 4, 54, H(0x4a3624)); p.VLine(x, 14, 67, H(0x7a5a3a)); }
                for (int i = 0; i < 3; i++) { int x = 60 + i * 230; for (int k = 0; k < 5; k++) p.Ball(x + k * 13, 18, 8, 5, H(0xb09a6a)); for (int k = 0; k < 4; k++) p.Ball(x + 6 + k * 13, 26, 8, 5, H(0xa48e60)); }
                for (int i = 0; i < 50; i++) { int x = r.Next(700), y = 12 + r.Next(12); p.Rect(x, y, 2, 2, H(new[] { 0xe84a3a, 0xf0e070, 0xf8f8f8 }[r.Next(3)])); }
                var l = new LayerArt { name = "trinchera", tex = p, ppu = 24f, depth = 0.3f, baseY = -3.6f, fill = H(0x2e4420) };
                list.Add(l);
            }
            return list;
        }

        /// <summary>
        ///  Una cordillera: picos de atrás adelante, cada uno con su arista quebrada (a la izquierda da el
        ///  sol, a la derecha no), espolones, vetas de roca y nieve que baja por los canales.
        /// </summary>
        private static void Range(Pix p, int seed, int count, float low, float high, float steep, Color32 lit, Color32 dark, Color32 snow, float snowAt)
        {
            float step = p.W / (float)count;
            for (int pass = 0; pass < 2; pass++)   // primero los de detrás (más bajos y claros), luego los de delante
                for (int i = 0; i < count; i++)
                {
                    int id = seed + i * 7 + pass * 1000;
                    float px = (i + 0.5f * pass + (Pix.Hash(id, 1) - 0.5f) * 0.55f) * step, py = low + (high - low) * (pass == 0 ? 0.35f + 0.4f * Pix.Hash(id, 2) : 0.5f + 0.5f * Pix.Hash(id, 2));
                    float sl = steep * (0.8f + 0.45f * Pix.Hash(id, 3)), sr = steep * (0.8f + 0.45f * Pix.Hash(id, 4));
                    Color32 l = pass == 0 ? Pix.Mix(lit, H(0xd4e0ea), 0.3f) : lit, d = pass == 0 ? Pix.Mix(dark, H(0xc4d2e0), 0.3f) : dark;
                    int reach = (int)(py / Math.Min(sl, sr)) + 12;
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        float ax = Math.Abs(dx), s = dx < 0 ? sl : sr;
                        // El perfil: se abre hacia abajo y va a dentelladas
                        float jag = (Pix.Noise(dx / 9f, id, 5) - 0.5f) * Math.Min(16f, ax * 0.55f) + (Pix.Noise(dx / 3f, id, 6) - 0.5f) * Math.Min(5f, ax * 0.4f);
                        float top = py - ax * s * (1f - Math.Min(0.35f, ax * 0.0016f)) + jag;
                        for (int y = 0; y <= top; y++)
                        {
                            float deep = py - y;
                            float ridge = (Pix.Noise(y / 13f, id, 7) - 0.5f) * Math.Min(34f, deep * 0.75f) + (Pix.Noise(y / 5f, id, 8) - 0.5f) * Math.Min(9f, deep * 0.4f) + deep * (Pix.Hash(id, 9) - 0.5f) * 0.3f;
                            float side = dx - ridge; bool sun = side < 0f;
                            // Espolones: aristas menores que bajan en diagonal a cada lado
                            float spur = Pix.Noise((Math.Abs(side) - deep * 0.42f) / 12f + 50f, y / 38f + id, 10);
                            float grain = Pix.Noise(dx / 4f, y / 3f, id + 11);
                            float k = (sun ? 0.86f : 0.12f) + (spur > 0.56f ? -0.34f : spur < 0.36f ? 0.2f : 0f) * (sun ? 1f : 0.75f) + (grain - 0.5f) * 0.22f + (Pix.Bayer(dx & 1023, y) - 0.5f) * 0.16f;
                            k = k > 0.8f ? 1f : k > 0.5f ? 0.68f : k > 0.24f ? 0.32f : 0f;
                            var c = Pix.Mix(d, l, k);
                            if (y > top - 1.5f && sun) c = Pix.Mix(c, H(0xffffff), 0.3f);
                            // La nieve aguanta más arriba, en los canales y a la sombra
                            float line = snowAt + (Pix.Noise(dx / 6f, id, 12) - 0.5f) * 30f + (spur > 0.5f ? 9f : -11f) + (sun ? 3f : -4f);
                            if (y > line) c = k > 0.6f ? snow : k > 0.28f ? Pix.Mix(snow, d, 0.22f) : Pix.Mix(snow, d, 0.5f);
                            p.Set((int)px + dx, y, c);
                        }
                    }
                }
        }

        /// <summary>El pinar del pie de los montes: puntas menudas, casi una sombra.</summary>
        private static void Pines(Pix p, int seed, int baseY, Color32 c)
        {
            for (int x = 0; x < p.W; x += 3)
            {
                float g = baseY + (Pix.Fbm(x / 90f, 1f, seed, (int)Math.Round(p.W / 90f)) - 0.5f) * 34f; int h = 5 + (int)(Pix.Hash(x, seed) * 8f);
                p.Rect(x - 1, 0, 4, (int)g, c);
                for (int k = 0; k < h; k++) { int w = (h - k) / 3; p.Rect(x - w, (int)g + k, w * 2 + 1, 1, k % 3 == 0 ? Pix.Mul(c, 1.1f) : c); }
            }
        }

        public static Pix Cloud(System.Random r, int w)
        {
            var p = new Pix(w, w / 3);
            for (int i = 0; i < 7; i++) { float x = w * (0.18f + i * 0.11f), h = w * (0.08f + 0.1f * (float)Math.Sin(i * 0.5f)); p.Ellipse(x, h * 0.8f + 4, w * 0.14f, h, H(0xc8d4e4)); }
            for (int i = 0; i < 6; i++) { float x = w * (0.2f + i * 0.11f), h = w * (0.06f + 0.09f * (float)Math.Sin(i * 0.5f)); p.Ellipse(x - 2, h * 0.9f + 7, w * 0.12f, h, H(0xf4f8fc)); }
            for (int x = 0; x < w; x++) p.Clear(x, 3);
            return p;
        }
        private static Pix Zeppelin() => Art(70, 26, q =>
        {
            q.Ball(34, 15, 32, 10, H(0x9a9ca0)); for (int i = 0; i < 6; i++) q.VLine(10 + i * 10, 7, 23, H(0x7a7c80)); q.Poly(H(0x6a6c70), 2, 12, 2, 24, 10, 18); q.Box(26, 0, 16, 6, H(0x5a5c60)); q.Rect(29, 2, 2, 2, H(0xf0e090));
        });
        private static void Village(Pix p, int x, int y, System.Random r)
        {
            for (int i = 0; i < 9; i++)
            {
                int hx = x + i * 22 + r.Next(6), hh = 16 + r.Next(14), hw = 16 + r.Next(6);
                p.Rect(hx, y - 20, hw, hh + 20, H(i % 2 == 0 ? 0xe8dcc4 : 0xd8c8ac)); p.Poly(H(0xa84a34), hx - 2, y + hh, hx + hw + 2, y + hh, hx + hw / 2, y + hh + 10);
                if (r.Next(2) == 0) p.Rect(hx + 4, y + hh - 9, 3, 4, H(0x6a7a8a));
                if (i == 4) { p.Rect(hx + 4, y + hh, 9, 28, H(0xd8ccb4)); p.Poly(H(0x6a4a3a), hx + 2, y + hh + 28, hx + 15, y + hh + 28, hx + 8, y + hh + 44); p.VLine(hx + 8, y + hh + 44, y + hh + 50, H(0x3a2a20)); p.HLine(hx + 6, hx + 10, y + hh + 48, H(0x3a2a20)); }
                if (i == 6) { p.Poly(H(0x2a2420), hx, y + hh + 10, hx + 6, y + hh + 2, hx + 12, y + hh + 12); }   // tejado reventado
            }
        }
        private static Pix Sails() => Art(91, 91, q =>
        {
            for (int b = 0; b < 4; b++)
            {
                double a = b * Math.PI / 2 + 0.3; float ux = (float)Math.Cos(a), uy = (float)Math.Sin(a);
                q.Line(45.5f, 45.5f, 45.5f + ux * 44, 45.5f + uy * 44, H(0x5a3a2a), 2);
                for (int k = 10; k < 44; k += 3) q.Line(45.5f + ux * k, 45.5f + uy * k, 45.5f + ux * k - uy * 9, 45.5f + uy * k + ux * 9, k % 6 == 1 ? H(0xd8ccb0) : H(0xece4cc));
            }
            q.Ball(45.5f, 45.5f, 4, 4, H(0x3a2a20));
        });
        private static Pix ObsBalloon() => Art(30, 60, q => { q.Ball(15, 44, 14, 15, H(0xc8b890)); for (int i = 0; i < 4; i++) q.Line(4 + i * 7, 34, 13 + i, 10, H(0x6a5a40)); q.Box(10, 0, 10, 10, H(0x6a5a40)); q.Line(15, 0, 15, -40, H(0x6a5a40)); q.Poly(H(0xb0a078), 15, 59, 24, 50, 15, 52); });
        private static Pix Birds(int k) => Art(40, 16, q => { var r = new System.Random(k); for (int i = 0; i < 4; i++) { int x = 4 + i * 9, y = 4 + r.Next(8); q.Line(x - 3, y + 2, x, y, H(0x2a2a30)); q.Line(x, y, x + 3, y + 2, H(0x2a2a30)); } });
        private static Pix Crows(int k) => Art(50, 22, q => { var r = new System.Random(k + 9); for (int i = 0; i < 5; i++) { int x = 4 + i * 9, y = 4 + r.Next(12); q.Line(x - 4, y + 3, x, y, H(0x101014), 2); q.Line(x, y, x + 4, y + 3, H(0x101014), 2); } });
        public static Pix Smoke(int f) => Art(36, 100, q => { for (int i = 0; i < 8; i++) { float y = 6 + i * 12 + f * 3, x = 18 + (float)Math.Sin(i * 0.9 + f * 0.6) * (3 + i); q.Ball(x, y, 5 + i * 0.9f, 5 + i * 0.9f, H(0x6a6a64, Math.Max(40, 200 - i * 22)), false); } });

        public static void Wire(Pix p, int x0, int x1, int y, System.Random r)
        {
            for (int x = x0; x < x1; x += 46)
            {
                p.Line(x, y - 18, x + 4, y + 6, H(0x3a2a1a), 2); p.Line(x + 8, y - 18, x + 4, y + 6, H(0x3a2a1a), 2);
                for (int k = 0; k < 3; k++) p.Sag(x + 4, y + 2 - k * 6, x + 50, y + 2 - k * 6, 3 + k, H(0x4a4a48));
                for (int k = 0; k < 46; k += 5) p.Set(x + k, y + 1 - (k % 3) * 6, H(0x8a8a88));
            }
        }

        // ------------------------------------------------------------
        //  TERRENO: tierra con estratos, raíces, piedras y restos de trinchera
        // ------------------------------------------------------------
        public override Pix Ground(System.Random r)
        {
            var p = new Pix(256, 256, true);
            Color32 a = H(0x8a5a34), b = H(0x744a2a), c = H(0x5e3a22);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float strata = Pix.Noise(x / 64f, y / 14f + Pix.Noise(x / 32f, 3f, 2, 8) * 1.6f, 5, 4);
                    float g = Pix.Fbm(x / 24f, y / 24f, 7, 10);
                    float v = strata * 0.55f + g * 0.45f + (Pix.Bayer(x, y) - 0.5f) * 0.1f;
                    p.P[y * 256 + x] = v > 0.6f ? a : v > 0.42f ? b : c;
                    if (Pix.Hash(x, y, 4) > 0.985f) p.P[y * 256 + x] = K(a, 1.3f);
                }
            // Piedras de verdad: aplastadas, de tamaños distintos, con luz
            for (int i = 0; i < 26; i++) { int x = r.Next(256), y = r.Next(256); float rx = 3 + (float)r.NextDouble() * 7, ry = rx * F(r, 0.5f, 0.8f); p.Ball(x, y, rx, ry, H(new[] { 0x8a8278, 0x7a6e62, 0x9a8c7a }[r.Next(3)])); }
            // Raíces que bajan y alguna lombriz
            for (int i = 0; i < 9; i++) { float x = r.Next(256), y = r.Next(256); for (int k = 0; k < 40; k++) { x += F(r, -1f, 1f); y -= 1; p.Set((int)x, (int)y, H(0x4a2e18)); if (k % 7 == 0) p.Line(x, y, x + F(r, -6, 6), y - 5, H(0x4a2e18)); } }
            for (int i = 0; i < 5; i++) { int x = r.Next(256), y = r.Next(256); for (int k = 0; k < 9; k++) p.Set(x + k, y + (int)(Math.Sin(k * 0.9) * 1.5), H(0xd88a8a)); }
            return p;
        }
        public override Pix Skin(System.Random r)
        {
            var p = new Pix(128, 20, true);
            for (int x = 0; x < 128; x++)
            {
                int dirtLine = 9 + (int)(Pix.Noise(x / 6f, 0f, 3, 21) * 6f);
                for (int y = 0; y < 20; y++)
                {
                    int d = 19 - y;   // 0 = arriba
                    Color32 c;
                    if (d == 0) c = H(0xc8e878);
                    else if (d == 1) c = H(0x8ac850);
                    else if (d < dirtLine) c = (Pix.Hash(x, y, 2) > 0.75f ? H(0x5a9a3a) : Pix.Hash(x, y, 3) > 0.85f ? H(0x9ad058) : H(0x6aac40));
                    else if (d == dirtLine) c = H(0x3a6a28);
                    else c = default;   // debajo, la tierra
                    if (d > 1 && d < dirtLine && Pix.Hash(x / 2, y, 9) > 0.93f) c = H(0x4a8a30);
                    p.Set(x, y, c);
                }
                if (Pix.Hash(x, 0, 4) > 0.9f) for (int k = 0; k < 3; k++) p.Set(x, 19 - 1 - dirtLine - k, H(0x4a2e18));   // raicillas
            }
            return p;
        }
        public override List<Pix> Buried(System.Random r) => new List<Pix>
        {
            Art(16, 9, q => { q.Ball(8, 4, 7, 4, H(0x6a6a50)); q.HLine(2, 13, 4, H(0x3a3a2a)); q.Rect(6, 0, 4, 2, H(0x3a3a2a)); }),   // casco
            Art(22, 8, q => { q.Rect(0, 3, 20, 3, H(0x6a6a5a)); q.Rect(18, 1, 4, 7, H(0x4a3a2a)); q.Rect(2, 4, 2, 4, H(0x4a3a2a)); }),   // fusil
            Art(12, 14, q => { q.Ball(6, 9, 5, 5, H(0xe8e0cc)); q.Rect(3, 0, 6, 5, H(0xe8e0cc)); q.Set(4, 9, H(0x2a2018)); q.Set(8, 9, H(0x2a2018)); }),
            Art(26, 6, q => q.Planks(0, 0, 26, 6, H(0x6a4a2a), 6, false, 1)),
        };
        public override List<Pix> SetPieces(System.Random r) => new List<Pix>
        {
            // Sacos terreros en muro
            Art(64, 30, q => { for (int row = 0; row < 3; row++) for (int k = 0; k < 4 - (row == 2 ? 1 : 0); k++) q.Ball(9 + k * 15 + (row % 2) * 7, 5 + row * 9, 9, 6, K(H(0xb09a6a), 1f - row * 0.05f)); }),
            // Tanque destrozado
            Art(110, 56, q =>
            {
                var g = H(0x6a6a44);
                q.Poly(g, 4, 0, 100, 0, 108, 16, 92, 28, 12, 28, 0, 14); q.Line(0, 14, 12, 28, K(g, 1.3f)); for (int i = 0; i < 7; i++) q.Ball(12 + i * 14, 8, 6, 6, H(0x3a3a2a)); q.HLine(4, 100, 1, H(0x2a2a1e));
                q.Box(30, 28, 44, 20, K(g, 1.05f)); q.Rect(70, 38, 36, 5, K(g, 0.8f)); q.Rect(104, 37, 4, 7, H(0x2a2a1e)); q.Rect(40, 48, 14, 6, K(g, 0.8f)); q.Ball(45, 37, 5, 5, H(0x1a1a12)); q.Text("X", 58, 32, H(0xe8e0c8));
            }),
            // Erizo antitanque
            Art(40, 36, q => { q.Line(2, 0, 38, 34, H(0x5a5c62), 4); q.Line(38, 0, 2, 34, H(0x4a4c52), 4); q.Line(20, 0, 20, 34, H(0x6a6c72), 4); }),
            // Molino derribado, solo la base de piedra
            Art(52, 64, q => { q.Bricks(4, 0, 44, 50, H(0xc8bca4), 11, 6, 4); q.Poly(H(0xc8bca4), 4, 50, 48, 50, 40, 62, 14, 58); q.Rect(18, 0, 14, 22, H(0x2a2018)); q.Frame(4, 0, 44, 50, H(0x5a5040)); }),
            // Carro de heno
            Art(66, 40, q => { q.Planks(4, 10, 56, 12, H(0x8a5a34), 6, false, 2); q.Ring(14, 9, 9, 2, H(0x3a2a1a)); q.Ring(52, 9, 9, 2, H(0x3a2a1a)); q.Ellipse(32, 30, 28, 11, H(0xd8c060)); for (int i = 0; i < 30; i++) q.Line(8 + i * 2, 22, 10 + i * 2 + (i % 3) - 1, 38, H(0xb89a40)); }),
        };
        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(5, 9, q => { q.VLine(2, 0, 6, H(0x4a8a30)); q.Ball(2.5f, 7, 2.5f, 2, H(0xe84a3a), false); q.Set(2, 7, H(0x2a1a10)); }),   // amapola
            Art(5, 8, q => { q.VLine(2, 0, 5, H(0x4a8a30)); for (int i = 0; i < 4; i++) q.Set(1 + (i % 2) * 2, 5 + i / 2 * 2, H(0xf8f8f0)); q.Set(2, 6, H(0xf0d040)); }),
            Art(9, 8, q => { for (int i = 0; i < 5; i++) q.Line(4, 0, i * 2, 4 + (i % 2) * 3, H(0x5a9a3a)); }),
            Art(7, 6, q => { for (int i = 0; i < 4; i++) q.Line(3, 0, i * 2, 3 + (i % 2) * 2, H(0x4a8a30)); }),
            Art(8, 5, q => q.Ball(4, 2, 3.5f, 2.2f, H(0x8a8278))),
            Art(12, 14, q => { q.Rect(5, 0, 2, 14, H(0x5a3a22)); q.Rect(1, 8, 10, 2, H(0x5a3a22)); q.Ball(6, 13, 3, 2, H(0x6a6a50)); }),   // cruz con casco
        };
    }
}
