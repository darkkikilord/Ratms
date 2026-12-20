using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — CEMENTERIO: luna llena, niebla que se arrastra, una cripta con la
    ///  puerta entornada, cuervos, murciélagos, velas y un fantasma que sube y
    ///  baja. La tierra está llena de ataúdes, huesos y raíces.
    /// </summary>
    public sealed class ThemeGraveyard : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Graveyard;
        public override Ambient Air => Ambient.Fireflies;
        public override int AirCount => 30;
        public override Color32 AirColor => Pix.C(200, 255, 160, 220);
        public override Color32 Grade => Pix.C(30, 20, 70, 30);
        public override Color32 Edge => H(0x0e0a10);

        public override Pix Sky() { var p = new Pix(8, 220); p.Sky(0, 0, 8, 220, 16, H(0x6a5a8a), H(0x3a3062), H(0x1e1a3e), H(0x100e24)); return p; }

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();
            {
                var p = new Pix(560, 240, true);
                for (int i = 0; i < 120; i++) p.Set(r.Next(560), 100 + r.Next(140), H(0xffffff, 60 + r.Next(140)));
                p.Glow(380, 180, 90, H(0xe8e0ff), 0.45f); p.Ball(380, 180, 36, 36, H(0xf0ecd8), false);
                foreach (var (x, y, rr) in new[] { (370, 188, 7), (392, 172, 9), (384, 194, 4), (365, 170, 5) }) p.Ellipse(x, y, rr, rr, H(0xd8d0b8));
                for (int x = 0; x < 560; x++) { float h = 40 + Pix.Fbm(x / 60f, 2, 3, 10) * 40; for (int y = 0; y < h; y++) p.Set(x, y, H(0x2a2448)); }
                // Castillo en la colina
                int cx = 150; p.Rect(cx, 60, 70, 50, H(0x221c3c)); for (int i = 0; i < 4; i++) p.Rect(cx - 6 + i * 22, 100, 14, 40 + (i % 2) * 20, H(0x221c3c)); for (int i = 0; i < 4; i++) p.Poly(H(0x221c3c), cx - 8 + i * 22, 140 + (i % 2) * 20, cx + 10 + i * 22, 140 + (i % 2) * 20, cx + 1 + i * 22, 156 + (i % 2) * 20);
                p.Rect(cx + 18, 120, 3, 4, H(0xffd870)); p.Rect(cx + 40, 90, 3, 4, H(0xffd870));
                var l = new LayerArt { name = "luna", tex = p, ppu = 13f, depth = 0.95f, baseY = -1.5f, fill = H(0x2a2448) };
                for (int i = 0; i < 3; i++) { var b = l.Add(60 + i * 170, 190, Motion.Drift, Bats(i)); b.speed = 0.7f + i * 0.3f; }
                var cl = l.Add(200, 150, Motion.Drift, ThemeMeadow.Cloud(r, 120)); cl.speed = 0.15f;
                list.Add(l);
            }
            {
                var p = new Pix(760, 220, true);
                for (int x = 0; x < 760; x++) { float h = 30 + Pix.Fbm(x / 70f, 4, 6, 11) * 30; for (int y = 0; y < h; y++) p.Set(x, y, H(0x1e1a30)); }
                // Cripta
                int kx = 300; p.Rect(kx, 30, 120, 80, H(0x3a344c)); p.Poly(H(0x2e2840), kx - 10, 110, kx + 130, 110, kx + 60, 150); p.Rect(kx + 40, 30, 40, 56, H(0x0a080e)); p.Frame(kx + 38, 30, 44, 58, H(0x5a546c), 2);
                for (int i = 0; i < 4; i++) p.Rect(kx + 6 + i * 30, 30, 8, 80, H(0x4a445c)); p.Ellipse(kx + 60, 128, 8, 8, H(0x5a546c)); p.TextC("R.I.P.", kx + 60, 96, H(0x7a748c), 1);
                p.Bricks(0, 26, 760, 4, H(0x3a344c), 8, 4, 2);
                // Árbol retorcido enorme
                p.BareTree(620, 30, 50, (float)Math.PI / 2 + 0.1f, 9, H(0x1a1424), r, 6);
                for (int i = 0; i < 14; i++) { int x = 30 + i * 52 + r.Next(20); Tomb(p, x, 30, r, H(0x4a445c)); }
                p.Mist(H(0x6a6a9a), 0, 70, 0.5f);
                var l = new LayerArt { name = "cripta", tex = p, ppu = 17f, depth = 0.68f, baseY = -2.4f, fill = H(0x1e1a30) };
                var door = l.Add(kx + 60, 30, Motion.Flicker, Art(36, 52, q => { q.Glow(18, 18, 20, H(0x9aff9a), 0.5f); q.Rect(12, 20, 4, 3, H(0xd8ff9a)); q.Rect(20, 20, 4, 3, H(0xd8ff9a)); })); door.py = 0f; door.amp = 0.3f;
                var ghost = l.Add(520, 80, Motion.Bob, Ghost()); ghost.amp = 0.5f; ghost.speed = 0.2f;
                list.Add(l);
            }
            {
                var p = new Pix(680, 200, true);
                for (int x = 0; x < 680; x++) { float h = 16 + Pix.Noise(x / 30f, 3, 4, 23) * 10; for (int y = 0; y < h; y++) p.Set(x, y, H(0x141020)); }
                for (int x = 0; x < 680; x += 12) { p.Rect(x, 10, 3, 70, H(0x0e0a16)); p.Poly(H(0x0e0a16), x - 2, 80, x + 5, 80, x + 1, 88); } p.Rect(0, 30, 680, 3, H(0x0e0a16)); p.Rect(0, 70, 680, 3, H(0x0e0a16));
                for (int i = 0; i < 5; i++) { int x = 60 + i * 140; Tomb(p, x, 16, r, H(0x2a2438)); }
                var l = new LayerArt { name = "verja", tex = p, ppu = 24f, depth = 0.24f, baseY = -3.2f, fill = H(0x0c0814) };
                for (int i = 0; i < 5; i++) { var c = l.Add(70 + i * 140, 52, Motion.Flicker, Candle()); c.amp = 0.08f; c.phase = i; c.py = 0f; }
                for (int i = 0; i < 2; i++) { var m = l.Add(200 + i * 340, 12, Motion.Drift, Fog(r)); m.speed = 0.25f + i * 0.1f; }
                list.Add(l);
            }
            return list;
        }
        public static void Tomb(Pix p, int x, int y, System.Random r, Color32 c)
        {
            int k = r.Next(3), h = 22 + r.Next(14), w = 14 + r.Next(6); int tilt = r.Next(5) == 0 ? 3 : 0;
            if (k == 0) { p.Poly(c, x, y, x + w, y, x + w + tilt, y + h, x + tilt, y + h); p.Ellipse(x + w / 2 + tilt, y + h, w / 2, 7, c); p.HLine(x + 3, x + w - 3, y + h - 6, K(c, 0.7f)); p.HLine(x + 3, x + w - 5, y + h - 10, K(c, 0.7f)); }
            else if (k == 1) { p.Rect(x + w / 2 - 2, y, 5, h + 8, c); p.Rect(x + 1, y + h - 4, w - 2, 5, c); }
            else { p.Rect(x, y, w + 4, h - 8, c); p.Poly(c, x - 2, y + h - 8, x + w + 6, y + h - 8, x + w / 2 + 2, y + h + 4); }
            p.VLine(x + 1, y, y + h - 6, K(c, 1.3f));
        }
        private static Pix Bats(int k) => Art(40, 20, q => { var r = new System.Random(k * 3); for (int i = 0; i < 4; i++) { int x = 4 + i * 9, y = 4 + r.Next(12); q.Poly(H(0x0a0810), x - 4, y + 2, x, y, x + 4, y + 2, x + 2, y - 1, x, y + 1, x - 2, y - 1); } });
        private static Pix Ghost() => Art(28, 34, q => { q.Ellipse(14, 22, 12, 12, H(0xe8f0ff, 190)); q.Rect(2, 4, 25, 18, H(0xe8f0ff, 190)); for (int i = 0; i < 4; i++) q.Ellipse(5 + i * 6, 5, 3, 4, H(0x000000, 0)); for (int i = 0; i < 4; i++) for (int y = 0; y < 4; y++) q.Clear(4 + i * 6 + 1, y); q.Ellipse(10, 24, 2, 3, H(0x101020)); q.Ellipse(18, 24, 2, 3, H(0x101020)); q.Ellipse(14, 17, 3, 2, H(0x101020)); });
        private static Pix Candle() => Art(16, 30, q => { q.Glow(8, 18, 8, H(0xffc860), 0.6f); q.Rect(6, 0, 4, 14, H(0xe8e0c8)); q.Poly(H(0xffd070), 6, 14, 10, 14, 8, 20); q.Set(8, 15, H(0xffffff)); });
        private static Pix Fog(System.Random r) => Art(220, 40, q => { for (int i = 0; i < 14; i++) q.Ellipse(10 + i * 15, 12 + (i % 3) * 4, 22, 9, H(0x9a9ac8, 60)); });

        public override Pix Ground(System.Random r)
        {
            var p = new Pix(256, 256, true);
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) { float n = Pix.Fbm(x / 22f, y / 22f, 5, 12); p.P[y * 256 + x] = n > 0.58f ? H(0x4e3c38) : n > 0.42f ? H(0x3e302c) : H(0x2e2220); }
            for (int i = 0; i < 4; i++) { int x = r.Next(220), y = r.Next(220); Coffin(p, x, y); }
            for (int i = 0; i < 18; i++) { int x = r.Next(256), y = r.Next(256); if (r.Next(2) == 0) { p.Rect(x, y, 10, 2, H(0xd8d0bc)); p.Ball(x, y + 1, 2, 2, H(0xd8d0bc)); p.Ball(x + 10, y + 1, 2, 2, H(0xd8d0bc)); } else { p.Ball(x, y, 4, 4, H(0xd8d0bc)); p.Set(x - 1, y, H(0x1a1010)); p.Set(x + 1, y, H(0x1a1010)); } }
            for (int i = 0; i < 10; i++) { float x = r.Next(256), y = r.Next(256); for (int k = 0; k < 50; k++) { x += F(r, -1, 1); y -= 1; p.Set((int)x, (int)y, H(0x1e1412)); } }
            return p;
        }
        private static void Coffin(Pix p, int x, int y)
        {
            var w = H(0x5a3a26); p.Poly(w, x, y + 6, x + 8, y, x + 30, y, x + 36, y + 6, x + 30, y + 12, x + 8, y + 12); p.Line(x, y + 6, x + 8, y, K(w, 1.3f)); p.Line(x + 8, y + 12, x + 30, y + 12, K(w, 0.6f)); p.Rect(x + 15, y + 4, 2, 5, H(0xb8a070)); p.Rect(x + 13, y + 6, 6, 1, H(0xb8a070));
        }
        public override Pix Skin(System.Random r)
        {
            var p = new Pix(128, 14, true);
            for (int x = 0; x < 128; x++) { int g = 5 + (int)(Pix.Noise(x / 6f, 0, 3, 21) * 4); for (int y = 0; y < 14; y++) { int d = 13 - y; Color32 c = d == 0 ? H(0x7a8a5a) : d < g ? (Pix.Hash(x, y, 2) > 0.7f ? H(0x4a5a34) : H(0x5a6a40)) : d == g ? H(0x2a3020) : default; p.Set(x, y, c); } }
            return p;
        }
        public override List<Pix> Buried(System.Random r) => new List<Pix> { Art(38, 14, q => Coffin(q, 1, 1)), Art(12, 10, q => { q.Ball(6, 5, 5, 4.5f, H(0xd8d0bc)); q.Set(4, 5, H(0x1a1010)); q.Set(8, 5, H(0x1a1010)); q.HLine(4, 8, 1, H(0x1a1010)); }) };
        public override List<Pix> SetPieces(System.Random r) => new List<Pix>
        {
            Art(30, 42, q => { q.Rect(2, 0, 26, 30, H(0x7a748c)); q.Ellipse(15, 30, 13, 11, H(0x7a748c)); q.VLine(4, 0, 38, H(0x9a94ac)); q.TextC("RIP", 15, 22, H(0x3a344c)); q.HLine(6, 24, 14, H(0x3a344c)); q.HLine(8, 22, 9, H(0x3a344c)); }),
            Art(24, 46, q => { q.Rect(9, 0, 6, 46, H(0x7a748c)); q.Rect(0, 28, 24, 6, H(0x7a748c)); q.VLine(10, 0, 45, H(0x9a94ac)); }),
            Art(80, 60, q => { q.Rect(4, 0, 72, 44, H(0x5a546c)); q.Poly(H(0x4a445c), 0, 44, 80, 44, 40, 60); q.Rect(28, 0, 24, 32, H(0x100c16)); q.Frame(26, 0, 28, 34, H(0x8a849c), 2); q.TextC("FAMILIA", 40, 38, H(0x2a243a)); for (int i = 0; i < 3; i++) q.Rect(6 + i * 26, 0, 5, 44, H(0x6a647c)); }),   // panteón
            Art(36, 56, q => { q.Rect(12, 0, 12, 10, H(0x6a647c)); q.Ellipse(18, 26, 9, 16, H(0x8a849c)); q.Ball(18, 46, 6, 6, H(0x8a849c)); q.Poly(H(0x8a849c), 8, 30, 0, 50, 10, 40); q.Poly(H(0x8a849c), 28, 30, 36, 50, 26, 40); q.Set(16, 46, H(0x2a243a)); q.Set(20, 46, H(0x2a243a)); }),   // ángel
        };
        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(5, 9, q => { q.VLine(2, 0, 5, H(0x3a5a2a)); q.Ball(2.5f, 7, 2.5f, 2, H(0x9a1a2a), false); }),
            Art(6, 10, q => { q.Glow(3, 7, 3, H(0xffc860), 0.6f); q.Rect(2, 0, 2, 6, H(0xe8e0c8)); q.Set(2, 7, H(0xffd070)); }),
            Art(9, 7, q => { for (int i = 0; i < 4; i++) q.Line(4, 0, i * 3, 4 + (i % 2) * 2, H(0x4a5a34)); }),
            Art(8, 6, q => { q.Ball(4, 3, 3.5f, 3, H(0xd8d0bc)); q.Set(3, 3, H(0x1a1010)); q.Set(5, 3, H(0x1a1010)); }),
            Art(10, 3, q => { q.Rect(0, 1, 10, 2, H(0xd8d0bc)); q.Ball(0, 2, 1.5f, 1.5f, H(0xd8d0bc), false); q.Ball(10, 2, 1.5f, 1.5f, H(0xd8d0bc), false); }),
        };
    }

    /// <summary>
    ///  0.90 — FÁBRICA: chimeneas que escupen humo, grúas, una cinta
    ///  transportadora llevando cajas, engranajes girando, chispas de soldar y
    ///  luces de aviso. Por dentro, chapa, hormigón y tuberías.
    /// </summary>
    public sealed class ThemeFactory : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Factory;
        public override bool Indoor => false;
        public override Ambient Air => Ambient.Embers;
        public override int AirCount => 30;
        public override Color32 AirColor => Pix.C(255, 170, 80, 220);
        public override Color32 Shafts => Pix.C(255, 200, 140, 22);
        public override Color32 Edge => H(0x14120e);
        private static readonly Color32 Steel = H(0x6a6e74), Rust = H(0x8a4a24), Hazard = H(0xe8b020);

        public override Pix Sky() { var p = new Pix(8, 220); p.Sky(0, 0, 8, 220, 16, H(0xe89a58), H(0xb0704a), H(0x6a5250), H(0x3a3638)); return p; }

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();
            {
                var p = new Pix(640, 240, true);
                p.Glow(200, 90, 70, H(0xffa060), 0.45f); p.Ellipse(200, 90, 26, 26, H(0xffc080));
                for (int i = 0; i < 9; i++) { int x = i * 72 + r.Next(30), h = 40 + r.Next(70); p.Rect(x, 0, 30 + r.Next(30), h, H(0x6a5650)); if (i % 2 == 0) { p.Rect(x + 6, h, 10, 60, H(0x6a5650)); } for (int k = 0; k < 6; k++) p.Rect(x + 4 + (k % 3) * 8, 10 + (k / 3) * 14, 4, 4, H(0xffb060, 200)); }
                p.Mist(H(0xb8805a), 0, 100, 0.55f);
                var l = new LayerArt { name = "ciudad", tex = p, ppu = 12f, depth = 0.94f, baseY = -1f, fill = H(0x8a6a5a) };
                for (int i = 0; i < 9; i += 2) { var s = l.Add(i * 72 + 15, 100, Motion.Frames, ThemeMeadow.Smoke(i % 4), ThemeMeadow.Smoke((i + 1) % 4), ThemeMeadow.Smoke((i + 2) % 4), ThemeMeadow.Smoke((i + 3) % 4)); s.py = 0f; s.speed = 2.4f; }
                list.Add(l);
            }
            {
                var p = new Pix(760, 260, true);
                // Nave: pared de ladrillo con ventanales y cerchas
                p.Bricks(0, 0, 760, 200, H(0x6a3a2a), 12, 6, 4, 0.8f);
                for (int i = 0; i < 6; i++) { int x = 30 + i * 126; p.Rect(x, 70, 70, 100, H(0x2a2a30)); for (int a = 0; a < 5; a++) for (int b = 0; b < 4; b++) p.Rect(x + 3 + a * 14, 73 + b * 24, 11, 21, (a + b + i) % 4 == 0 ? H(0x1a1c20) : H(0xffc070, 210)); }
                for (int x = 0; x < 760; x += 40) { p.Line(x, 200, x + 20, 240, Steel, 2); p.Line(x + 40, 200, x + 20, 240, Steel, 2); } p.Rect(0, 198, 760, 4, Steel); p.Rect(0, 238, 760, 4, Steel);
                // Chimeneas grandes con franjas
                foreach (int x in new[] { 180, 560 }) { p.Rect(x, 0, 28, 260, H(0x7a6a64)); for (int y = 200; y < 260; y += 20) p.Rect(x, y, 28, 8, H(0xc83a2a)); p.VLine(x + 3, 0, 259, H(0x9a8a84)); }
                p.Mist(H(0x6a4a3a), 0, 60, 0.4f);
                var l = new LayerArt { name = "nave", tex = p, ppu = 16f, depth = 0.66f, baseY = -2.4f, fill = H(0x3a2a22), fillTop = default };
                foreach (int x in new[] { 194, 574 }) { var s = l.Add(x, 258, Motion.Frames, ThemeMeadow.Smoke(0), ThemeMeadow.Smoke(1), ThemeMeadow.Smoke(2), ThemeMeadow.Smoke(3)); s.py = 0f; s.speed = 3f; }
                for (int i = 0; i < 3; i++) { var g = l.Add(90 + i * 260, 40, Motion.Spin, Gear(26 + i * 6, 10)); g.speed = (i % 2 == 0 ? 30f : -36f); }
                list.Add(l);
            }
            {
                var p = new Pix(720, 200, true);
                // Cinta transportadora y maquinaria
                p.Rect(0, 30, 720, 12, H(0x2a2a2e)); for (int x = 0; x < 720; x += 24) p.Ball(x + 12, 36, 6, 6, Steel);
                for (int x = 0; x < 720; x += 90) { p.Rect(x + 10, 0, 8, 30, Steel); p.Rect(x + 70, 0, 8, 30, Steel); }
                // Prensa hidráulica y depósito
                p.Box(140, 42, 70, 110, H(0x3a5a7a)); for (int y = 42; y < 152; y += 16) p.HLine(140, 209, y, H(0x2a4a6a)); p.Rect(150, 52, 50, 10, Hazard); for (int x = 150; x < 200; x += 8) p.Line(x, 52, x + 8, 61, H(0x1a1a1a), 2);
                p.Ellipse(480, 110, 50, 60, H(0x8a8e94)); p.Ring(480, 110, 50, 2, H(0x5a5e64)); for (int y = 60; y < 170; y += 18) p.HLine(432, 528, y, H(0x6a6e74)); p.TextC("PELIGRO", 480, 100, H(0xc83a2a), 1); p.Rect(470, 40, 20, 20, Steel);
                p.Rect(600, 42, 100, 70, H(0x7a5a2a)); p.Frame(600, 42, 100, 70, H(0x2a1a0a)); p.Rect(612, 54, 30, 20, H(0x1a1a1e)); p.Text("ON", 650, 64, H(0x3ae83a));
                var l = new LayerArt { name = "maquinas", tex = p, ppu = 22f, depth = 0.38f, baseY = -3f, fill = H(0x1e1c1a) };
                for (int i = 0; i < 6; i++) { var c = l.Add(i * 120, 52, Motion.Drift, Crate()); c.speed = 1.1f; c.py = 0f; }
                var press = l.Add(175, 152, Motion.Bob, Art(40, 40, q => { q.Box(0, 0, 40, 14, Steel); q.Rect(16, 14, 8, 26, H(0x9aa0a8)); })); press.py = 0f; press.amp = 0.6f; press.speed = 0.5f;
                var siren = l.Add(480, 172, Motion.Spin, Siren()); siren.speed = 240f;
                l.Add(480, 172, Motion.Flicker, Halo(40, H(0xff6020), 0.4f)).amp = 0.4f;
                var weld = l.Add(560, 60, Motion.Frames, Weld(0), Weld(1), Weld(2), Weld(3), Art(1, 1, q => { }), Art(1, 1, q => { })); weld.speed = 10f;
                list.Add(l);
            }
            return list;
        }
        public static Pix Gear(int r, int teeth) => Art(r * 2 + 8, r * 2 + 8, q =>
        {
            float c = r + 4; var s = H(0x8a7a6a);
            for (int y = 0; y < r * 2 + 8; y++) for (int x = 0; x < r * 2 + 8; x++) { float dx = x - c, dy = y - c, d = (float)Math.Sqrt(dx * dx + dy * dy), a = (float)Math.Atan2(dy, dx); bool tooth = Math.Sin(a * teeth) > 0.3 && d < r + 4; if ((d < r || tooth) && d > r * 0.3f) q.Set(x, y, d > r - 2 ? K(s, 0.7f) : (dx < 0 ? K(s, 1.15f) : s)); }
            for (int i = 0; i < 4; i++) { double a = i * Math.PI / 2; q.Ball(c + (float)Math.Cos(a) * r * 0.6f, c + (float)Math.Sin(a) * r * 0.6f, r * 0.15f, r * 0.15f, K(s, 0.5f), false); }
        });
        private static Pix Crate() => Art(26, 22, q => { q.Planks(0, 0, 26, 22, H(0xa87444), 7, false, 2); q.Frame(0, 0, 26, 22, H(0x4a2a14)); q.Line(0, 0, 25, 21, H(0x6a4a2a)); });
        private static Pix Siren() => Art(20, 20, q => { q.Ball(10, 10, 9, 9, H(0xc83a2a)); q.Poly(H(0xffb060), 10, 10, 20, 4, 20, 16); });
        private static Pix Weld(int f) => Art(30, 30, q => { q.Glow(15, 15, 10, H(0xa0d8ff), 0.8f); for (int i = 0; i < 6; i++) { double a = i + f * 1.3; q.Line(15, 15, 15 + (float)Math.Cos(a) * (6 + f * 2), 15 + (float)Math.Sin(a) * (6 + f * 2), H(0xffe8a0)); } });

        public override Pix Ground(System.Random r)
        {
            var p = new Pix(256, 256, true);
            p.Plates(0, 0, 256, 256, H(0x5a5e64), 32, 3, 0.45f);
            for (int i = 0; i < 3; i++) { int y = r.Next(240); p.Rect(0, y, 256, 12, H(0x3a3e44)); p.HLine(0, 255, y + 10, H(0x7a7e84)); for (int x = r.Next(40); x < 256; x += 48) { p.Rect(x, y - 2, 6, 16, H(0x8a8e94)); } }
            for (int i = 0; i < 2; i++) { int x = r.Next(200), y = r.Next(200); for (int k = 0; k < 40; k++) p.Line(x + k, y, x + k + 6, y + 6, (k / 6) % 2 == 0 ? Hazard : H(0x1a1a1a)); }
            return p;
        }
        public override Pix Skin(System.Random r)
        {
            var p = new Pix(128, 14, true);
            for (int x = 0; x < 128; x++) for (int y = 0; y < 14; y++) { int d = 13 - y; Color32 c = d == 0 ? H(0xb8bcc4) : d < 4 ? ((x / 4 + d) % 2 == 0 ? H(0x8a8e94) : H(0x7a7e84)) : d < 9 ? (((x + d) / 6) % 2 == 0 ? Hazard : H(0x1e1e20)) : d == 9 ? H(0x2a2a2e) : default; p.Set(x, y, c); }
            return p;
        }
        public override List<Pix> Buried(System.Random r) => new List<Pix> { Gear(8, 8), Art(20, 8, q => { q.Rect(0, 2, 20, 4, H(0x8a8e94)); q.Rect(16, 0, 4, 8, H(0x5a5e64)); }), Art(10, 10, q => { q.Ball(5, 5, 4.5f, 4.5f, H(0x8a8e94)); q.Ball(5, 5, 2, 2, H(0x3a3e44)); }) };
        public override List<Pix> SetPieces(System.Random r) => new List<Pix>
        {
            Art(34, 46, q => { q.Barrel(1, 0, 32, 46, H(0x3a5a7a), H(0x2a2a2e)); q.Ball(17, 24, 5, 5, Hazard); q.TextC("!", 17, 21, H(0x1a1a1a)); }),
            Art(80, 50, q => { q.Box(0, 0, 80, 40, H(0x4a6a3a)); q.Rect(6, 8, 30, 24, H(0x2a2a2e)); q.Text("ON", 12, 18, H(0x3ae83a)); for (int i = 0; i < 4; i++) q.Ball(46 + i * 8, 20, 3, 3, H(new[] { 0xc83a2a, 0xe8b020, 0x3ae83a, 0x3a8ae8 }[i])); q.Rect(30, 40, 20, 10, Steel); }),   // máquina
            Art(60, 44, q => { for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) { q.Planks(i * 30, j * 22, 28, 20, H(0xa87444), 6, false, i + j); q.Frame(i * 30, j * 22, 28, 20, H(0x4a2a14)); } }),
            Art(70, 36, q => { q.Rect(0, 26, 70, 8, H(0x2a2a2e)); for (int x = 4; x < 70; x += 14) q.Ball(x + 4, 30, 4, 4, Steel); q.Rect(6, 0, 6, 26, Steel); q.Rect(58, 0, 6, 26, Steel); }),   // cinta
        };
        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(6, 6, q => { q.Ball(3, 3, 2.5f, 2.5f, H(0x8a8e94)); q.Ball(3, 3, 1, 1, H(0x3a3e44)); }), Art(10, 3, q => q.Rect(0, 0, 10, 3, H(0x6a6e74))),
            Art(9, 4, q => { q.Ball(4.5f, 1.5f, 4.5f, 1.5f, H(0x1a1a1e, 220), false); }), Art(8, 8, q => { q.Poly(Hazard, 0, 0, 8, 0, 4, 8); q.Set(4, 3, H(0x1a1a1a)); }),
        };
    }

    /// <summary>
    ///  0.90 — HEMICICLO (sátira para todos): escaños rojos llenos de diputados
    ///  aburridos, la tribuna, el reloj, cámaras de televisión y lámparas de
    ///  araña. Por dentro, mármol, sobres y billetes.
    /// </summary>
    public sealed class ThemeHemicycle : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Hemicycle;
        public override bool Indoor => true;
        public override Ambient Air => Ambient.Paper;
        public override int AirCount => 24;
        public override Color32 AirColor => Pix.C(250, 245, 230, 220);
        public override Color32 Shafts => Pix.C(255, 230, 170, 28);
        public override Color32 Grade => Pix.C(60, 20, 10, 18);
        public override Color32 Edge => H(0x3a2018);
        private static readonly Color32 Seat = H(0xa82030), Gold = H(0xd8a840), Marble = H(0xe0d8cc), Wood = H(0x6a3a22);

        public override Pix Sky() { var p = new Pix(8, 200); p.Sky(0, 0, 8, 200, 10, H(0x6a3a2a), H(0x4a2a20), H(0x301a14)); return p; }

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();
            {
                var p = new Pix(760, 320, true);
                p.Planks(0, 0, 760, 320, K(Wood, 0.7f), 14, true, 6);
                // Cúpula con vidriera
                p.Ellipse(380, 320, 230, 110, H(0x4a2a20)); p.Ellipse(380, 320, 200, 90, H(0xe8d8a0)); for (int i = 0; i < 12; i++) { double a = Math.PI + i * Math.PI / 12; p.Line(380, 320, 380 + (float)Math.Cos(a) * 200, 320 + (float)Math.Sin(a) * 90, H(0x6a4a2a), 2); }
                // Gradas en semicírculo con escaños y diputados
                int ry = 30;
                for (int row = 0; row < 7; row++)
                {
                    int rh = 30 - row * 3, sw = 22 - row * 2;   // cada fila, más lejos: más pequeña
                    float dark = 1f - row * 0.09f;
                    p.Rect(0, ry, 760, rh, K(Wood, 0.85f * dark)); p.HLine(0, 759, ry + rh - 1, K(Gold, 0.8f * dark)); p.HLine(0, 759, ry, K(Wood, 0.5f));
                    for (int x = (row % 2) * sw / 2; x < 760; x += sw + 2)
                    {
                        p.Box(x, ry + 3, sw, rh * 5 / 9, K(Seat, 0.8f * dark));
                        if (Pix.Hash(x, row, 3) > 0.32f) Deputy(p, x + sw / 2, ry + rh * 2 / 5, r, 1f - row * 0.1f, dark);
                    }
                    ry += rh;
                }
                p.Haze(H(0x2a160e), 0.15f);
                p.Mist(H(0x301a14), 0, 60, 0.3f);
                var l = new LayerArt { name = "gradas", tex = p, ppu = 14f, depth = 0.7f, baseY = -2.5f, fill = H(0x2a1810), fillTop = H(0x301a14) };
                for (int i = 0; i < 4; i++) { var ch = l.Add(110 + i * 180, 310, Motion.Swing, Chandelier()); ch.py = 1f; ch.amp = 2f; ch.speed = 0.1f; ch.phase = i; l.Add(110 + i * 180, 250, Motion.Pulse, Halo(60, H(0xffe0a0), 0.3f)).amp = 0.1f; }
                var sleeper = l.Add(300, 120, Motion.Frames, Zzz(0), Zzz(1), Zzz(2)); sleeper.speed = 1.5f;
                list.Add(l);
            }
            {
                var p = new Pix(760, 220, true);
                // Tribuna de oradores con micrófonos, banco azul y reloj
                int tx = 300; p.Box(tx, 0, 160, 70, Wood); p.Frame(tx + 10, 10, 140, 50, Gold, 2); p.Box(tx + 50, 70, 60, 50, K(Wood, 1.1f)); p.Rect(tx + 74, 120, 12, 6, Gold);
                for (int s = -1; s <= 1; s += 2) { p.Line(tx + 80 + s * 8, 120, tx + 80 + s * 20, 150, H(0x2a2a2e), 2); p.Ball(tx + 80 + s * 20, 152, 3, 4, H(0x3a3a3e)); }
                p.Ellipse(tx + 80, 34, 22, 18, Gold); p.TextC("LEY", tx + 80, 30, H(0x4a2a14));
                p.Box(40, 0, 200, 40, H(0x3a5aa0)); p.Box(520, 0, 200, 40, H(0x3a5aa0));
                p.Ball(620, 170, 26, 26, Gold); p.Ball(620, 170, 22, 22, H(0xf8f0e0), false);
                // Cámaras de TV a los lados
                Camera(p, 100, 60); Camera(p, 680, 60);
                p.Mist(H(0x2a1a12), 0, 30, 0.3f);
                var l = new LayerArt { name = "tribuna", tex = p, ppu = 20f, depth = 0.45f, baseY = -3f, fill = H(0x1e120c) };
                var hand = l.Add(620, 170, Motion.Spin, Art(42, 42, q => q.Line(21, 21, 21, 39, H(0x2a1a14), 2))); hand.speed = -30f;
                l.Add(100, 110, Motion.Flicker, Art(8, 8, q => q.Ball(4, 4, 3, 3, H(0xff2020), false))).amp = 0.5f;
                l.Add(680, 110, Motion.Flicker, Art(8, 8, q => q.Ball(4, 4, 3, 3, H(0xff2020), false))).amp = 0.5f;
                list.Add(l);
            }
            return list;
        }
        private static void Deputy(Pix p, int x, int y, System.Random r, float s = 1f, float dark = 1f)
        {
            var suit = K(H(new[] { 0x2a2a3a, 0x3a2a2a, 0x1a2a3a, 0x4a4a52 }[r.Next(4)]), dark); var skin = K(H(new[] { 0xe8c8a8, 0xd8a880, 0xb88a64 }[r.Next(3)]), dark);
            int bw = Math.Max(4, (int)(10 * s)), bh = Math.Max(4, (int)(10 * s));
            p.Rect(x - bw / 2, y, bw, bh, suit); p.Rect(x - 1, y + bh / 3, 2, bh * 2 / 3, K(H(new[] { 0xc83a2a, 0x3a5ac8, 0x3ac85a, 0x8a3ac8, 0xe8b020 }[r.Next(5)]), dark));
            p.Ball(x, y + bh + 3.5f * s, 4 * s, 4 * s, skin); p.Rect(x - (int)(4 * s), y + bh + (int)(5 * s), (int)(8 * s), Math.Max(1, (int)(2 * s)), r.Next(3) == 0 ? K(H(0x8a8a90), dark) : K(H(0x2a1a10), dark));
            if (r.Next(5) == 0) p.Rect(x + bw / 2 - 1, y + bh * 3 / 4, Math.Max(2, (int)(4 * s)), Math.Max(3, (int)(6 * s)), H(0x1a1a1e));   // mirando el móvil
        }
        private static Pix Chandelier() => Art(70, 70, q => { q.VLine(35, 30, 69, H(0x8a6a2a)); for (int i = 0; i < 5; i++) { int x = 7 + i * 14; q.Sag(35, 30, x, 18, 4, Gold); q.Rect(x - 1, 18, 3, 8, H(0xf8f0d8)); q.Ball(x, 28, 2.5f, 3, H(0xffe080), false); } q.Ball(35, 24, 6, 6, Gold); for (int i = 0; i < 8; i++) q.Set(20 + i * 4, 10 - (i % 2) * 3, H(0xe8f8ff)); });
        private static Pix Zzz(int f) => Art(20, 30, q => { for (int i = 0; i <= f; i++) q.Text("Z", 2 + i * 5, i * 9, H(0xf0e8d8, 220 - i * 40)); });
        private static void Camera(Pix p, int x, int y) { p.Line(x, 0, x - 12, y, H(0x2a2a2e), 2); p.Line(x, 0, x + 12, y, H(0x2a2a2e), 2); p.Box(x - 18, y, 36, 22, H(0x3a3a3e)); p.Ellipse(x + 22, y + 11, 6, 8, H(0x1a1a1e)); p.Ellipse(x + 22, y + 11, 3, 4, H(0x3a5ac8)); p.TextC("TV", x - 4, y + 8, H(0xe8e0d0)); }

        public override Pix Ground(System.Random r)
        {
            var p = new Pix(256, 256, true);
            // Bloques de mármol con vetas
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
                {
                    int bx = (x + ((y / 32) % 2) * 32) / 64, by = y / 32; bool joint = (x + ((y / 32) % 2) * 32) % 64 == 0 || y % 32 == 0;
                    float v = Pix.Noise(x / 14f + Pix.Noise(x / 40f, y / 40f, 3, 6) * 4f, y / 40f, 7, 18);
                    var c = K(Marble, 0.92f + Pix.Hash(bx, by, 2) * 0.12f); if (v > 0.62f && v < 0.68f) c = H(0x9a9088); else if (v > 0.58f && v < 0.72f) c = K(c, 0.92f);
                    p.P[y * 256 + x] = joint ? H(0xa09484) : c;
                }
            for (int i = 0; i < 10; i++) { int x = r.Next(240), y = r.Next(240); p.Rect(x, y, 14, 9, H(0xf4ecdc)); p.Line(x, y + 8, x + 7, y + 4, H(0xb8ac98)); p.Line(x + 13, y + 8, x + 7, y + 4, H(0xb8ac98)); p.Set(x + 7, y + 4, H(0xa82030)); }   // sobres
            for (int i = 0; i < 10; i++) { int x = r.Next(240), y = r.Next(240); p.Rect(x, y, 16, 7, H(0x7aa878)); p.Frame(x, y, 16, 7, H(0x4a7a48)); p.Ball(x + 8, y + 3.5f, 2, 2, H(0x4a7a48), false); }   // billetes
            return p;
        }
        public override Pix Skin(System.Random r)
        {
            var p = new Pix(128, 14, true);
            for (int x = 0; x < 128; x++) for (int y = 0; y < 14; y++) { int d = 13 - y; Color32 c = d == 0 ? H(0xf8d870) : d == 1 ? Gold : d < 10 ? (x % 10 == 0 ? K(Seat, 0.82f) : Seat) : d == 10 ? Gold : default; p.Set(x, y, c); }
            return p;
        }
        public override List<Pix> Buried(System.Random r) => new List<Pix> { Art(16, 10, q => { q.Rect(0, 0, 16, 10, H(0xf4ecdc)); q.Set(8, 5, H(0xa82030)); }), Art(18, 8, q => { q.Rect(0, 0, 18, 8, H(0x7aa878)); q.Frame(0, 0, 18, 8, H(0x4a7a48)); }) };
        public override List<Pix> SetPieces(System.Random r) => new List<Pix>
        {
            Art(60, 44, q => { q.Box(0, 0, 60, 30, Wood); q.Frame(6, 6, 48, 18, Gold); q.Rect(28, 30, 4, 10, H(0x2a2a2e)); q.Ball(30, 41, 3, 3, H(0x3a3a3e)); }),   // atril
            Art(40, 40, q => { q.Box(0, 0, 40, 34, H(0xd8e0e8, 252)); q.Rect(10, 34, 20, 6, H(0xa8b0b8)); q.Rect(14, 30, 12, 3, H(0x2a2a2e)); for (int i = 0; i < 5; i++) q.Rect(4 + i * 7, 4, 5, 8, H(0xf4ecdc)); }),   // urna
            Art(34, 74, q => { q.Rect(4, 0, 26, 8, Marble); q.Rect(8, 8, 18, 56, Marble); for (int x = 10; x < 26; x += 4) q.VLine(x, 8, 63, K(Marble, 0.85f)); q.Rect(2, 64, 30, 10, Marble); q.Frame(2, 64, 30, 10, H(0xa09484)); }),   // columna
            Art(64, 56, q => { q.Ellipse(32, 20, 30, 18, H(0xc8a060)); q.Ball(50, 36, 14, 14, H(0xc8a060)); q.Rect(4, 0, 56, 6, Marble); for (int i = 0; i < 6; i++) q.Line(40 + i * 3, 46, 36 + i * 4, 54, H(0x8a6a30)); q.Set(56, 40, H(0x2a1a10)); }),   // león de bronce
            Art(44, 36, q => { q.Box(0, 0, 44, 22, Seat); q.Box(0, 18, 44, 18, K(Seat, 1.1f)); q.Rect(4, 22, 36, 2, Gold); }),   // escaño suelto
        };
        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(10, 7, q => { q.Rect(0, 0, 10, 7, H(0xf4ecdc)); q.Line(0, 6, 5, 3, H(0xb8ac98)); q.Line(9, 6, 5, 3, H(0xb8ac98)); }),
            Art(12, 4, q => { q.Rect(0, 0, 12, 4, H(0x7aa878)); q.Ball(6, 2, 1, 1, H(0x4a7a48), false); }),
            Art(6, 8, q => { q.Rect(1, 0, 4, 7, H(0xd8e8f0, 200)); q.Rect(1, 0, 4, 4, H(0x9ac8e8, 220)); }),
            Art(8, 5, q => { q.Rect(0, 0, 8, 4, H(0xf4ecdc)); q.HLine(1, 6, 2, H(0x2a2a2a)); }),
        };
    }
}
