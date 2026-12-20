using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — ALCANTARILLA: ahora sí, BAJO tierra (antes tenía rascacielos de
    ///  fondo). Bóvedas de ladrillo, colectores que vierten cascadas de agua
    ///  verde, rejillas por las que cae luz de la calle, tuberías que gotean,
    ///  ojos en la oscuridad y un cocodrilo que asoma.
    /// </summary>
    public sealed class ThemeSewer : SceneryTheme
    {
        public override BiomeType Type => BiomeType.Sewer;
        public override bool Indoor => true;
        public override Ambient Air => Ambient.Drips;
        public override int AirCount => 34;
        public override Color32 AirColor => Pix.C(150, 200, 110, 200);
        public override Color32 Shafts => Pix.C(220, 240, 200, 30);
        public override Color32 Grade => Pix.C(20, 50, 30, 30);
        public override Color32 Edge => H(0x141410);

        private static readonly Color32 Brick = H(0x5a4a3c), Slime = H(0x6a8a34), Pipe = H(0x6a7470);

        public override Pix Sky() { var p = new Pix(8, 200); p.Sky(0, 0, 8, 200, 14, H(0x1a2418), H(0x141a14), H(0x0c100c)); return p; }

        public override List<LayerArt> Layers(System.Random r)
        {
            var list = new List<LayerArt>();
            // ---------- 1) Túnel del fondo: arcos que se pierden ----------
            {
                var p = new Pix(560, 260, true);
                p.Bricks(0, 0, 560, 260, K(Brick, 0.45f), 10, 5, 2, 0.6f);
                for (int i = 0; i < 4; i++)
                {
                    int cx = 70 + i * 140;
                    for (int y = 0; y < 230; y++) for (int x = -56; x <= 56; x++) { float d = (x * x) / 3136f + Math.Max(0, y - 150) * Math.Max(0, y - 150) / 6400f; if (y < 210 && d < 1f) p.Set(cx + x, y, Pix.Mix(H(0x050806), H(0x1a2a1a), Math.Max(0f, 1f - (float)Math.Sqrt(d)) * 0.6f * (y / 210f))); }
                    for (int k = 0; k < 40; k++) { double a = k / 39.0 * Math.PI; p.Rect((int)(cx + Math.Cos(a) * 58) - 3, (int)(150 + Math.Sin(a) * 62) - 2, 6, 5, K(Brick, 0.62f + (k % 2) * 0.06f)); }
                    p.Glow(cx, 60, 40, H(0x6a9a4a), 0.2f);
                }
                p.Mist(H(0x203a20), 0, 90, 0.6f);
                var l = new LayerArt { name = "tunel", tex = p, ppu = 14f, depth = 0.88f, baseY = -2f, fill = H(0x0e160e), fillTop = H(0x0c100c) };
                for (int i = 0; i < 4; i++) { var e = l.Add(70 + i * 140, 40 + (i * 13) % 30, Motion.Flicker, Eyes2()); e.amp = 0.6f; e.phase = i * 3.1f; }
                list.Add(l);
            }
            // ---------- 2) Pared con colectores, rejillas y cascadas ----------
            {
                var p = new Pix(760, 300, true);
                p.Bricks(0, 0, 760, 300, K(Brick, 0.78f), 14, 7, 5, 0.85f);
                for (int y = 0; y < 300; y++) for (int x = 0; x < 760; x++) { float n = Pix.Fbm(x / 40f, y / 70f, 8, 19); if (n > 0.6f) p.Set(x, y, Pix.Mix(p.Get(x, y), Slime, (n - 0.6f) * 2.2f)); if (y < 60 + Pix.Noise(x / 20f, 1f, 2, 38) * 30) p.Set(x, y, Pix.Mix(p.Get(x, y), H(0x2a3a1a), 0.5f)); }
                // Bóveda de arriba
                for (int x = 0; x < 760; x++) { int top = 250 + (int)(Math.Abs(Math.Sin(x / 760.0 * Math.PI * 4)) * 40); for (int y = top; y < 300; y++) p.Set(x, y, K(Brick, 0.42f)); p.Set(x, top, K(Brick, 1.05f)); }
                foreach (int cx in new[] { 120, 470 })
                {
                    // Colector: boca redonda con reja doblada
                    p.Ellipse(cx, 120, 46, 46, K(Brick, 0.5f)); p.Ellipse(cx, 120, 38, 38, H(0x070a07)); p.Ring(cx, 120, 40, 3, K(Pipe, 0.9f));
                    for (int k = -3; k <= 3; k++) { if (k == 1) { p.Line(cx + k * 10, 84, cx + k * 10 + 16, 100, K(Pipe, 1.1f), 2); continue; } p.VLine(cx + k * 10, (int)(120 - Math.Sqrt(1444 - k * k * 100)), (int)(120 + Math.Sqrt(1444 - k * k * 100)), K(Pipe, 1.1f)); }
                }
                // Rejillas de la calle: luz desde arriba
                foreach (int gx in new[] { 300, 640 }) { p.Rect(gx - 30, 262, 60, 12, H(0x0a0c0a)); for (int k = -26; k < 26; k += 6) p.Rect(gx + k, 262, 3, 12, H(0x5a5e5a)); }
                // Tuberías horizontales con codos y válvula
                p.Rect(0, 200, 760, 14, K(Pipe, 0.85f)); p.HLine(0, 759, 212, K(Pipe, 1.3f)); p.HLine(0, 759, 200, K(Pipe, 0.5f)); for (int x = 20; x < 760; x += 80) p.Rect(x, 198, 6, 18, K(Pipe, 1.1f));
                p.Ring(560, 207, 13, 3, H(0xb02c24)); p.Line(548, 207, 572, 207, H(0xb02c24), 2); p.Line(560, 195, 560, 219, H(0xb02c24), 2);
                p.Rect(380, 0, 12, 200, K(Pipe, 0.8f)); p.VLine(381, 0, 200, K(Pipe, 1.25f));
                // Escalerilla y señal
                for (int y = 30; y < 262; y += 12) p.HLine(700, 716, y, H(0x8a8e88)); p.VLine(700, 30, 262, H(0x5a5e5a)); p.VLine(716, 30, 262, H(0x5a5e5a));
                p.Box(236, 150, 46, 30, H(0xd8c43a)); p.TextC("NO", 259, 167, H(0x1a1a10)); p.TextC("BAÑARSE", 259, 157, H(0x1a1a10));
                // Arcos abiertos: por ellos se ve el túnel de atrás
                foreach (int ax in new[] { 300, 640 })
                {
                    for (int y = 0; y < 180; y++) for (int x = -42; x <= 42; x++) { float d = (x * x) / 1764f + Math.Max(0, y - 120) * Math.Max(0, y - 120) / 3600f; if (d < 1f) p.Clear(ax + x, y); }
                    for (int k = 0; k < 30; k++) { double a = k / 29.0 * Math.PI; p.Rect((int)(ax + Math.Cos(a) * 46) - 3, (int)(120 + Math.Sin(a) * 62) - 2, 7, 5, K(Brick, 1.05f + (k % 2) * 0.08f)); }
                    p.Rect(ax - 50, 0, 8, 122, K(Brick, 0.9f)); p.Rect(ax + 43, 0, 8, 122, K(Brick, 0.7f));
                }
                p.Mist(H(0x1a2a18), 0, 80, 0.5f);
                var l = new LayerArt { name = "colectores", tex = p, ppu = 20f, depth = 0.55f, baseY = -2.8f, fill = H(0x121a10), fillTop = H(0x0c100c) };
                foreach (int cx in new[] { 120, 470 }) { var w = l.Add(cx, 82, Motion.Frames, Fall(0), Fall(1), Fall(2), Fall(3)); w.py = 1f; w.speed = 8f; }
                foreach (int gx in new[] { 300, 640 }) { var s = l.Add(gx, 262, Motion.Pulse, Beam()); s.py = 1f; s.amp = 0.25f; s.speed = 0.2f; }
                var croc = l.Add(250, 6, Motion.Bob, Croc()); croc.amp = 0.18f; croc.speed = 0.15f;
                var drip = l.Add(560, 196, Motion.Frames, Drip(0), Drip(1), Drip(2), Drip(3), Drip(4)); drip.py = 1f; drip.speed = 4f;
                list.Add(l);
            }
            // ---------- 3) Pilares y cadenas delante ----------
            {
                var p = new Pix(620, 300, true);
                foreach (int x in new[] { 40, 330 })
                {
                    p.Bricks(x, 0, 48, 300, K(Brick, 0.6f), 12, 6, x, 0.9f); p.VLine(x, 0, 299, H(0x0a0a08)); p.VLine(x + 47, 0, 299, H(0x0a0a08)); p.Rect(x + 40, 0, 7, 300, K(Brick, 0.42f));
                    for (int y = 0; y < 300; y++) if (Pix.Noise(x, y / 12f, 4, 30) > 0.55f) p.Set(x + 2 + (int)(Pix.Hash(x, y / 10, 3) * 40), y, Slime);
                }
                p.Sag(88, 280, 330, 280, 50, H(0x3a3a36), 2); p.Sag(378, 270, 660, 270, 40, H(0x3a3a36), 2);
                var l = new LayerArt { name = "pilares", tex = p, ppu = 24f, depth = 0.2f, baseY = -3.2f, fill = H(0x0a0e08) };
                var lamp = l.Add(209, 233, Motion.Swing, Bulb()); lamp.py = 1f; lamp.amp = 5f; lamp.speed = 0.2f;
                var halo = l.Add(209, 168, Motion.Flicker, Halo(80, H(0xd8f0a0), 0.36f)); halo.amp = 0.15f;
                list.Add(l);
            }
            return list;
        }
        private static Pix Eyes2() => Art(16, 6, q => { q.Rect(1, 2, 3, 2, H(0xe8f060)); q.Rect(11, 2, 3, 2, H(0xe8f060)); q.Set(2, 2, H(0x202010)); q.Set(12, 2, H(0x202010)); });
        private static Pix Fall(int f) => Art(54, 96, q =>
        {
            for (int y = 0; y < 96; y++) { int w = 20 + y / 5; for (int x = 27 - w / 2; x < 27 + w / 2; x++) { float s = Pix.Noise(x / 3f, (y + f * 6) / 5f, 3, 18); q.Set(x, y, s > 0.62f ? H(0xc8e090, 230) : s > 0.38f ? H(0x7a9a40, 200) : H(0x4a6a28, 170)); } }
            for (int i = 0; i < 9; i++) q.Ball(8 + (i * 7 + f * 3) % 40, 4 + (i * 5 + f) % 9, 4, 3, H(0xd8e8b0, 200), false);
        });
        private static Pix Beam() => Art(90, 230, q => { for (int y = 0; y < 230; y++) { int w = 40 + y / 4; float a = (y / 230f) * 0.5f; for (int x = 45 - w / 2; x < 45 + w / 2; x++) if (((x / 5) % 2 == 0) && Pix.Bayer(x, y) < a) q.Set(x, y, H(0xe8f8d0, 90)); } });
        private static Pix Croc() => Art(70, 22, q => { q.Ellipse(35, 4, 34, 8, H(0x2f5a2a)); for (int i = 0; i < 6; i++) q.Ball(14 + i * 9, 8, 3, 3, H(0x3a6a30)); q.Ball(56, 10, 4, 4, H(0xe8e060)); q.Rect(56, 9, 2, 3, H(0x101008)); q.Ball(20, 10, 4, 4, H(0xe8e060)); q.Rect(20, 9, 2, 3, H(0x101008)); for (int i = 0; i < 70; i++) q.Set(i, 0, H(0x6a9a50, 160)); });
        private static Pix Drip(int f) => Art(6, 40, q => { if (f < 4) q.Ball(3, 36 - f * 9, 2, 2.5f, H(0xa8c870, 220), false); q.Rect(2, 36, 3, 4, H(0x8aa860)); });
        private static Pix Bulb() => Art(24, 70, q => { q.VLine(12, 20, 69, H(0x2a2a26)); q.Rect(6, 14, 12, 6, H(0x3a3a36)); q.Ball(12, 9, 6, 7, H(0xe8f0b0), false); for (int k = 0; k < 4; k++) q.Line(6, 14 - k * 4, 18, 14 - k * 4, H(0x3a3a36)); });

        public override Pix Ground(System.Random r)
        {
            var p = new Pix(256, 256, true);
            p.Bricks(0, 0, 256, 256, H(0x6a5848), 16, 8, 9, 1f);
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) { float n = Pix.Fbm(x / 30f, y / 30f, 4, 9); if (n > 0.62f) p.Set(x, y, Pix.Mix(p.Get(x, y), Slime, 0.45f)); else if (n < 0.3f) p.Set(x, y, K(p.Get(x, y), 0.78f)); }
            // Tubos enterrados
            for (int i = 0; i < 3; i++) { int y = r.Next(240); p.Rect(0, y, 256, 10, K(Pipe, 0.8f)); p.HLine(0, 255, y + 8, K(Pipe, 1.25f)); p.HLine(0, 255, y, H(0x1a1c1a)); p.HLine(0, 255, y + 9, H(0x1a1c1a)); for (int x = r.Next(60); x < 256; x += 64) p.Rect(x, y - 1, 5, 12, K(Pipe, 1.05f)); }
            return p;
        }
        public override Pix Skin(System.Random r)
        {
            var p = new Pix(128, 16, true);
            for (int x = 0; x < 128; x++) for (int y = 0; y < 16; y++)
                {
                    int d = 15 - y; int moss = 3 + (int)(Pix.Noise(x / 5f, 0f, 2, 26) * 5f);
                    Color32 c = d == 0 ? H(0xa8c860) : d < moss ? (Pix.Hash(x, y, 1) > 0.7f ? H(0x7a9a40) : H(0x5a7a2c)) : d < moss + 6 ? K(H(0x8a8478), (x % 16 == 0 ? 0.6f : 1f) * (d == moss ? 1.2f : 1f)) : default;
                    p.Set(x, y, c);
                }
            for (int x = 0; x < 128; x += 11) if (Pix.Hash(x, 4, 4) > 0.5f) for (int k = 0; k < 4 + x % 5; k++) p.Set(x, 15 - 3 - k, H(0x7a9a40));
            return p;
        }
        public override List<Pix> Buried(System.Random r) => new List<Pix>
        {
            Art(12, 10, q => { q.Ball(6, 5, 5, 4, H(0xe8e0d0)); q.Set(4, 5, H(0x2a2018)); q.Set(8, 5, H(0x2a2018)); q.Rect(5, 0, 3, 2, H(0xe8e0d0)); }),
            Art(14, 6, q => { q.Rect(0, 1, 14, 4, H(0x9a9080)); q.HLine(2, 11, 3, H(0x5a5048)); }),
            Art(16, 12, q => { q.Ball(8, 6, 7, 5, H(0x6a8a40)); q.Ball(5, 8, 2, 2, H(0xe8e060)); }),
        };
        public override List<Pix> SetPieces(System.Random r) => new List<Pix>
        {
            // Trozo de tubería gigante (se puede entrar)
            Art(96, 56, q => { q.Ellipse(48, 28, 47, 27, K(Pipe, 0.9f)); q.Ellipse(48, 28, 40, 21, H(0x0c100c)); q.Ellipse(48, 22, 40, 10, H(0x16201a)); q.Ring(48, 28, 47, 3, K(Pipe, 1.2f)); q.Rect(0, 0, 96, 6, K(Pipe, 0.7f)); for (int i = 0; i < 96; i++) if (Pix.Noise(i / 6f, 0, 3, 16) > 0.55f) q.VLine(i, 30, 30 + (int)(Pix.Hash(i, 2, 2) * 20), Slime); }),
            // Barril tóxico
            Art(30, 40, q => { q.Barrel(1, 0, 28, 40, H(0xd8b030), H(0x4a4a40)); q.Ball(15, 20, 5, 5, H(0x1a1a10)); q.Ball(15, 20, 2, 2, H(0xd8b030)); for (int k = 0; k < 6; k++) q.Set(20 + k % 3, 40 - k * 3, H(0x8ae040)); }),
            // Carrito de la compra hundido
            Art(54, 40, q => { q.Frame(4, 14, 44, 24, H(0x9aa0a4)); for (int i = 8; i < 48; i += 5) q.VLine(i, 14, 37, H(0x9aa0a4)); for (int j = 18; j < 38; j += 5) q.HLine(4, 47, j, H(0x7a8084)); q.Ring(10, 6, 5, 2, H(0x2a2a2a)); q.Ring(44, 6, 5, 2, H(0x2a2a2a)); q.Line(48, 38, 54, 40, H(0x9aa0a4), 2); q.Rect(14, 20, 10, 8, Slime); }),
            // Muro de ladrillo con rejilla
            Art(60, 52, q => { q.Bricks(0, 0, 60, 52, Brick, 12, 6, 3); q.Rect(16, 20, 28, 22, H(0x0c100c)); for (int i = 18; i < 44; i += 5) q.VLine(i, 20, 41, H(0x6a6e6a)); q.Frame(16, 20, 28, 22, H(0x3a3e3a), 2); q.Frame(0, 0, 60, 52, H(0x1a140e)); }),
        };
        public override List<Pix> Decor(System.Random r) => new List<Pix>
        {
            Art(9, 4, q => { q.Rect(0, 0, 9, 3, H(0x9aa0a4)); q.Set(7, 3, H(0xd85a3a)); }),
            Art(7, 8, q => { q.Ellipse(3.5f, 3, 3, 3, H(0xe0e0c8)); q.Set(3, 6, H(0xe0e0c8)); q.Set(2, 7, H(0xe0e0c8)); }),
            Art(6, 7, q => { for (int i = 0; i < 3; i++) q.VLine(1 + i * 2, 0, 3 + i, H(0x7aa040)); }),
            Art(8, 4, q => { q.Ball(4, 1, 4, 1.5f, H(0x8ac040, 200), false); }),
            Art(12, 6, q => { q.Ball(6, 2, 5, 2, H(0x6a6058)); q.Ball(9, 4, 2, 2, H(0x6a6058)); q.Set(11, 4, H(0xd8a0a0)); }),
        };
    }
}
