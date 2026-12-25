using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.99.20 — RETOQUES DEL PAISAJE que valen para todos los ambientes (solo dibujo, sin nada de Unity: los usa
    ///  también el visor de tools\ver-escenarios.ps1):
    ///   · <see cref="Calm"/>: el fondo pierde color y contraste para que las ratas y las armas destaquen;
    ///   · <see cref="WideSky"/>: el cielo venía de una tira de 8 píxeles estirada y se veían cuadros enormes;
    ///   · <see cref="Subsoil"/>: debajo de la última colina hay tierra, raíces, huesos y madrigueras, no un color liso;
    ///   · <see cref="Ground"/>: la tierra ya no repite los mismos fósiles y piedras en cuadrícula.
    /// </summary>
    public static class SceneryPolish
    {
        // ------------------------------------------------------------ fondo
        /// <summary>El color del aire de ese ambiente: el del cielo a la altura del horizonte.</summary>
        public static Color32 Air(Pix sky) => sky.P[(int)(sky.H * 0.34f) * sky.W + sky.W / 2];

        /// <param name="depth">0 = cerca, 1 = lejísimos. Lo cercano es lo que más compite con las ratas.</param>
        public static void Amounts(float depth, bool indoor, out float gray, out float haze)
        {
            float near = 1f - Math.Max(0f, Math.Min(1f, depth));
            gray = 0.20f + near * 0.16f; haze = (indoor ? 0.05f : 0.10f) + near * (indoor ? 0.08f : 0.13f);
        }

        public static Color32 Calm(Color32 c, Color32 air, float gray, float haze)
        {
            if (c.a == 0) return c;
            float l = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
            float r = c.r + (l - c.r) * gray, g = c.g + (l - c.g) * gray, b = c.b + (l - c.b) * gray;
            return new Color32((byte)(r + (air.r - r) * haze), (byte)(g + (air.g - g) * haze), (byte)(b + (air.b - b) * haze), c.a);
        }

        public static void Calm(Pix p, Color32 air, float gray, float haze) { for (int i = 0; i < p.P.Length; i++) p.P[i] = Calm(p.P[i], air, gray, haze); }

        /// <summary>El color con el que acaba por abajo una capa: ahí tiene que empezar lo de debajo.</summary>
        public static Color32 Foot(Pix p, Color32 fill)
        {
            long r = 0, g = 0, b = 0, n = 0; for (int x = 0; x < p.W; x++) { var c = p.P[x]; if (c.a > 200) { r += c.r; g += c.g; b += c.b; n++; } }
            return n < p.W / 2 ? fill : new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
        }

        /// <summary>La tira del cielo, repetida hasta que cada píxel sale cuadrado en pantalla.</summary>
        public static Pix WideSky(Pix s)
        {
            if (s.W > 16) return s;
            int w = Math.Max(1, (int)Math.Round(s.H * 16f / 9f / s.W)) * s.W; var p = new Pix(w, s.H);
            for (int y = 0; y < s.H; y++) for (int x = 0; x < w; x++) p.P[y * w + x] = s.P[y * s.W + x % s.W];
            return p;
        }

        // ------------------------------------------------------------ lo de debajo
        /// <summary>El corte de la tierra bajo la colina más cercana. La fila de arriba pega con ella; la de abajo es <paramref name="deep"/>.</summary>
        public static Pix Subsoil(Color32 fill, int seed, out Color32 deep)
        {
            const int W = 640, H = 300; var p = new Pix(W, H, true); var r = new System.Random(seed);
            bool cold = fill.b > fill.r + 8;   // hielo: ni tierra marrón ni raíces
            Color32 earth = Pix.Mix(fill, cold ? Pix.C(58, 84, 128) : Pix.C(74, 52, 40), 0.42f); deep = Pix.Mix(Pix.Mul(earth, 0.36f), Pix.C(16, 12, 24), 0.4f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = (H - 1 - y) / (float)(H - 1);
                    float wave = Pix.Noise(x / 40f, 2f, seed, 16) * 26f + Pix.Noise(x / 10f, 5f, seed, 64) * 5f, band = (H - 1 - y + wave) / 27f;
                    var c = Pix.Mix(earth, deep, Math.Min(1f, d * 1.08f));
                    int step = (int)band; float k = 1f + ((step * 7 + seed) % 5 - 2) * 0.045f; if (band - step < 0.07f) k *= 0.86f;
                    k *= 0.97f + 0.06f * Pix.Hash(x >> 1, y >> 1, seed); c = Pix.Mul(c, k);
                    // Arriba del todo, el color de la colina: que no se note el corte
                    float edge = (H - 1 - y) / 26f + (Pix.Bayer(x, y) - 0.5f) * 0.5f; p.P[y * W + x] = edge < 0f ? fill : edge < 1f ? Pix.Mix(fill, c, edge) : c;
                }
            Color32 At(int x, int y) => p.P[Math.Max(0, Math.Min(H - 1, y)) * W + ((x % W) + W) % W];
            // Raíces
            for (int i = 0; i < (cold ? 0 : 13); i++)
            {
                float x = r.Next(W), y = H - 8, vx = 0f; var c = Pix.Mul(At((int)x, H - 40), 0.72f); int len = 30 + r.Next(60);
                for (int k = 0; k < len; k++) { vx = vx * 0.9f + (float)(r.NextDouble() - 0.5) * 0.7f; x += vx; y -= 1f; int t = k < len / 2 ? 2 : 1; p.Rect((int)x, (int)y, t, 1, c); if (k % 17 == 9) p.Line(x, y, x + (r.Next(2) == 0 ? -9 : 9), y - 7, c); }
            }
            // Piedras
            for (int i = 0; i < 46; i++) { int x = r.Next(W), y = r.Next(H - 30); float a = 3 + (float)r.NextDouble() * 8; p.Ball(x, y, a, a * 0.62f, Pix.Mix(At(x, y), Pix.C(140, 134, 128), 0.24f), false); }
            // Madrigueras: el salón, la despensa y la que no se levantó
            for (int i = 0; i < 4; i++)
            {
                int cx = 70 + i * 160 + r.Next(40), cy = 60 + r.Next(150), rx = 26 + r.Next(12); var hole = Pix.Mul(At(cx, cy), 0.42f);
                p.Ellipse(cx, cy, rx + 2, 15, Pix.Mul(At(cx, cy), 0.74f)); p.Ellipse(cx, cy, rx, 13, hole);
                float px = cx + rx, py = cy + 2; for (int k = 0; k < 60 && py < H - 24; k++) { px += 1f; py += 0.5f + (float)Math.Sin(k * 0.2) * 0.6f; p.Ellipse(px, py, 5, 5, hole); }
                var ink = Pix.Mul(hole, 0.5f); var lit = Pix.Mix(hole, Pix.C(255, 190, 96), 0.62f); int floor = cy - 11;
                p.Glow(cx - 8, floor + 9, 16, Pix.C(255, 176, 84), 0.34f); p.Rect(cx - 9, floor, 3, 5, Pix.C(196, 178, 140)); p.Rect(cx - 8, floor + 5, 1, 3, Pix.C(255, 214, 120));
                switch (i % 4)
                {
                    case 0:   // dos ratas a la mesa
                        p.Rect(cx + 2, floor + 5, 14, 2, ink); p.Rect(cx + 8, floor, 2, 5, ink); p.Poly(lit, cx + 6, floor + 7, cx + 13, floor + 7, cx + 13, floor + 11);
                        Mouse(p, cx - 1, floor, ink, false); Mouse(p, cx + 20, floor, ink, true); break;
                    case 1:   // despensa
                        for (int k = 0; k < 3; k++) p.Poly(lit, cx - 2 + k * 9, floor, cx + 6 + k * 9, floor, cx + 6 + k * 9, floor + 5 + k % 2 * 3); Mouse(p, cx - 16, floor, ink, false); break;
                    case 2:   // la que ya no baja a cenar
                        { var b = Pix.Mix(hole, Pix.C(236, 226, 200), 0.6f); p.Ellipse(cx + 12, floor + 3, 4, 3, b); p.Set(cx + 13, floor + 4, ink); p.HLine(cx - 2, cx + 8, floor + 2, b); for (int k = 0; k < 4; k++) p.VLine(cx + k * 2, floor, floor + 4, b); break; }
                    default:  // cama
                        p.Rect(cx - 2, floor, 20, 3, ink); p.Rect(cx - 2, floor + 3, 15, 3, Pix.Mix(hole, Pix.C(190, 50, 46), 0.5f)); p.Ellipse(cx + 15, floor + 5, 3, 2, ink); p.Text("z", cx + 18, floor + 8, lit); break;
                }
            }
            // Huesos y una calavera sueltos
            for (int i = 0; i < 9; i++)
            {
                int x = r.Next(W), y = 14 + r.Next(H - 70); var b = Pix.Mix(At(x, y), Pix.C(226, 214, 186), 0.34f);
                if (i % 3 == 0) { p.Ellipse(x, y, 5, 4, b); p.Rect(x - 3, y - 6, 6, 3, b); p.Set(x - 2, y, deep); p.Set(x + 2, y, deep); }
                else { p.Line(x, y, x + 10, y + 3, b, 2); p.Ellipse(x, y, 2, 2, b); p.Ellipse(x + 11, y + 4, 2, 2, b); }
            }
            for (int x = 0; x < W; x++) for (int y = 0; y < 24; y++) p.P[y * W + x] = Pix.Mix(deep, p.P[y * W + x], Math.Max(0f, Math.Min(1f, y / 24f + (Pix.Bayer(x, y) - 0.5f) * 0.2f)));
            return p;
        }

        private static void Mouse(Pix p, int x, int y, Color32 c, bool left)
        {
            int s = left ? -1 : 1; p.Ellipse(x, y + 3, 4, 3, c); p.Ellipse(x + s * 4, y + 6, 2.4f, 2, c); p.Set(x + s * 7, y + 5, c); p.Ellipse(x + s * 3, y + 9, 1.4f, 1.4f, c); p.Line(x - s * 4, y + 1, x - s * 9, y + 3, c);
        }

        // ------------------------------------------------------------ la tierra
        public const int Tile = 256; private const int Variants = 5;

        /// <summary>
        ///  Varias baldosas con el MISMO fondo y distintas cosas dentro: la mezcla de base sale de ruido fijo y solo las piedras,
        ///  latas o fósiles dependen del azar. Lo que cae en el borde se quita, así que encajan unas con otras en cualquier orden.
        ///  Si en ese ambiente todo es azar (cajas, ladrillos), se queda la baldosa única de siempre.
        /// </summary>
        public static Color32[][] Ground(SceneryTheme theme, int seed, Action<Color32[]> closeSeams)
        {
            var raw = new Color32[Variants][]; for (int k = 0; k < Variants; k++) raw[k] = theme.Ground(new System.Random(seed + k * 7717)).P;
            var one = new[] { raw[0] }; const int N = Tile * Tile;
            if (raw[0].Length != N) { closeSeams?.Invoke(raw[0]); return one; }
            static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;
            var plain = new Color32[N]; int lost = 0;
            for (int i = 0; i < N; i++)
            {
                int best = 0, votes = 0;
                for (int a = 0; a < Variants; a++) { int n = 0; for (int b = 0; b < Variants; b++) if (Same(raw[a][i], raw[b][i])) n++; if (n > votes) { votes = n; best = a; } }
                plain[i] = raw[best][i]; if (votes < 3) lost++;
            }
            if (lost > N * 0.12f) { closeSeams?.Invoke(raw[0]); return one; }
            var own = new bool[Variants][];
            for (int k = 0; k < Variants; k++)
            {
                var d = new bool[N]; for (int i = 0; i < N; i++) d[i] = !Same(raw[k][i], plain[i]);
                // Fuera lo que toca el borde (se cortaría por la mitad con la baldosa de al lado)
                var open = new Stack<int>(); for (int i = 0; i < Tile; i++) { open.Push(i); open.Push((Tile - 1) * Tile + i); open.Push(i * Tile); open.Push(i * Tile + Tile - 1); }
                while (open.Count > 0) { int i = open.Pop(); if (!d[i]) continue; d[i] = false; int x = i % Tile, y = i / Tile; for (int v = -1; v <= 1; v++) for (int u = -1; u <= 1; u++) { int a = x + u, b = y + v; if (a >= 0 && b >= 0 && a < Tile && b < Tile) open.Push(b * Tile + a); } }
                own[k] = d;
            }
            closeSeams?.Invoke(plain);
            var tiles = new Color32[Variants + 1][];
            for (int k = 0; k <= Variants; k++) { var t = (Color32[])plain.Clone(); if (k < Variants) for (int i = 0; i < N; i++) if (own[k][i]) t[i] = raw[k][i]; tiles[k] = t; }   // la última, lisa: que haya sitios tranquilos
            return tiles;
        }

        public static Color32 Pick(Color32[][] tiles, int x, int y, int seed)
        {
            int k = tiles.Length == 1 ? 0 : Math.Min(tiles.Length - 1, (int)(Pix.Hash(x >> 8, y >> 8, seed & 1023) * tiles.Length));
            return tiles[k][(y & 255) * Tile + (x & 255)];
        }
    }
}
