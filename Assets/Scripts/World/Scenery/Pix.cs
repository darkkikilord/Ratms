using System;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — LIENZO DE PIXEL-ART para los escenarios. Es solo un array de
    ///  colores con pinceles (rectángulos, elipses, polígonos, líneas, ladrillos,
    ///  tablones, degradados tramados, letras...). No toca NADA de Unity que
    ///  necesite el motor en marcha: por eso los fondos se pueden dibujar en otro
    ///  hilo y también fuera del juego (<c>tools\ver-escenarios.ps1</c> los saca a PNG).
    ///
    ///  La Y crece hacia ARRIBA, como en el mundo. Con <see cref="WrapX"/> lo que
    ///  se sale por un lado entra por el otro: las capas se repiten sin costura.
    /// </summary>
    public sealed class Pix
    {
        public readonly int W, H;
        public readonly Color32[] P;
        public bool WrapX;

        public Pix(int w, int h, bool wrapX = false) { W = w; H = h; P = new Color32[w * h]; WrapX = wrapX; }

        // ------------------------------------------------------------
        //  Color
        // ------------------------------------------------------------
        public static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);
        /// <summary>Color desde 0xRRGGBB.</summary>
        public static Color32 Hex(int rgb, int a = 255) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)a);
        private static byte B(float v) => (byte)(v < 0f ? 0 : v > 255f ? 255 : v + 0.5f);
        /// <summary>Más claro (k &gt; 1) o más oscuro (k &lt; 1). Las sombras tiran a azul y las luces a amarillo, como en el pixel-art bueno.</summary>
        public static Color32 Mul(Color32 c, float k)
        {
            if (k < 1f) return new Color32(B(c.r * k), B(c.g * (k + (1f - k) * 0.03f)), B(c.b * (k + (1f - k) * 0.12f)), c.a);
            return new Color32(B(c.r * k + (k - 1f) * 14f), B(c.g * k + (k - 1f) * 8f), B(c.b * (1f + (k - 1f) * 0.8f)), c.a);
        }
        public static Color32 Mix(Color32 a, Color32 b, float t) => new Color32(B(a.r + (b.r - a.r) * t), B(a.g + (b.g - a.g) * t), B(a.b + (b.b - a.b) * t), B(a.a + (b.a - a.a) * t));
        public static Color32 A(Color32 c, int a) { c.a = (byte)a; return c; }

        // ------------------------------------------------------------
        //  Ruido propio (Mathf.PerlinNoise necesita el motor)
        // ------------------------------------------------------------
        public static float Hash(int x, int y, int s = 0)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777215f;
            }
        }
        /// <summary>Ruido suave 0..1. Con <paramref name="period"/> &gt; 0 se repite cada tantas celdas en X (capas sin costura).</summary>
        public static float Noise(float x, float y, int s = 0, int period = 0)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int x1 = xi + 1;
            if (period > 0) { xi = ((xi % period) + period) % period; x1 = ((x1 % period) + period) % period; }
            float a = Hash(xi, yi, s), b = Hash(x1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(x1, yi + 1, s);
            return (a + (b - a) * fx) + ((c + (d - c) * fx) - (a + (b - a) * fx)) * fy;
        }
        /// <summary>Ruido con 3 octavas.</summary>
        public static float Fbm(float x, float y, int s = 0, int period = 0) =>
            Noise(x, y, s, period) * 0.57f + Noise(x * 2f, y * 2f, s + 7, period * 2) * 0.29f + Noise(x * 4f, y * 4f, s + 13, period * 4) * 0.14f;

        private static readonly int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        /// <summary>Trama 4×4: 0..1 según el píxel. Sirve para degradados de pocos colores.</summary>
        public static float Bayer(int x, int y) => (bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;

        // ------------------------------------------------------------
        //  Píxeles
        // ------------------------------------------------------------
        public void Set(int x, int y, Color32 c)
        {
            if (y < 0 || y >= H) return;
            if (WrapX) { x %= W; if (x < 0) x += W; }
            else if (x < 0 || x >= W) return;
            int i = y * W + x;
            if (c.a >= 250) { P[i] = c; return; }
            if (c.a == 0) return;
            var d = P[i];
            float a = c.a / 255f, da = d.a / 255f, oa = a + da * (1f - a);
            P[i] = new Color32(B((c.r * a + d.r * da * (1f - a)) / oa), B((c.g * a + d.g * da * (1f - a)) / oa), B((c.b * a + d.b * da * (1f - a)) / oa), B(oa * 255f));
        }
        public Color32 Get(int x, int y)
        {
            if (y < 0 || y >= H) return default;
            if (WrapX) { x %= W; if (x < 0) x += W; }
            else if (x < 0 || x >= W) return default;
            return P[y * W + x];
        }
        public void Clear(int x, int y) { if (y < 0 || y >= H) return; if (WrapX) { x %= W; if (x < 0) x += W; } else if (x < 0 || x >= W) return; P[y * W + x] = default; }

        // ------------------------------------------------------------
        //  Formas
        // ------------------------------------------------------------
        public void Rect(int x, int y, int w, int h, Color32 c) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Set(x + i, y + j, c); }
        public void Frame(int x, int y, int w, int h, Color32 c, int t = 1) { Rect(x, y, w, t, c); Rect(x, y + h - t, w, t, c); Rect(x, y, t, h, c); Rect(x + w - t, y, t, h, c); }
        /// <summary>Caja con volumen: relleno, luz arriba-izquierda, sombra abajo-derecha y contorno.</summary>
        public void Box(int x, int y, int w, int h, Color32 c, Color32? line = null)
        {
            Rect(x, y, w, h, c);
            var hi = Mul(c, 1.22f); var lo = Mul(c, 0.72f);
            Rect(x + 1, y + h - 2, w - 2, 1, hi); Rect(x + 1, y + 1, 1, h - 2, hi);
            Rect(x + 1, y + 1, w - 2, 1, lo); Rect(x + w - 2, y + 1, 1, h - 2, lo);
            Frame(x, y, w, h, line ?? Mul(c, 0.38f));
        }
        public void HLine(int x0, int x1, int y, Color32 c) { for (int x = x0; x <= x1; x++) Set(x, y, c); }
        public void VLine(int x, int y0, int y1, Color32 c) { for (int y = y0; y <= y1; y++) Set(x, y, c); }
        public void Line(float x0, float y0, float x1, float y1, Color32 c, int t = 1)
        {
            float dx = x1 - x0, dy = y1 - y0;
            int n = (int)Math.Max(1f, Math.Max(Math.Abs(dx), Math.Abs(dy)));
            for (int i = 0; i <= n; i++)
            {
                int x = (int)Math.Round(x0 + dx * i / n), y = (int)Math.Round(y0 + dy * i / n);
                if (t <= 1) Set(x, y, c);
                else Rect(x - t / 2, y - t / 2, t, t, c);
            }
        }
        /// <summary>Cable o cuerda que cuelga entre dos puntos.</summary>
        public void Sag(float x0, float y0, float x1, float y1, float drop, Color32 c, int t = 1)
        {
            float px = x0, py = y0;
            int n = Math.Max(6, (int)(Math.Abs(x1 - x0) / 4f));
            for (int i = 1; i <= n; i++)
            {
                float k = i / (float)n, x = x0 + (x1 - x0) * k, y = y0 + (y1 - y0) * k - drop * 4f * k * (1f - k);
                Line(px, py, x, y, c, t);
                px = x; py = y;
            }
        }
        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int y = (int)Math.Floor(cy - ry); y <= cy + ry; y++)
                for (int x = (int)Math.Floor(cx - rx); x <= cx + rx; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                }
        }
        /// <summary>Bola con luz arriba-izquierda en 4 tonos tramados y contorno.</summary>
        public void Ball(float cx, float cy, float rx, float ry, Color32 c, bool outline = true)
        {
            var line = Mul(c, 0.35f);
            for (int y = (int)Math.Floor(cy - ry); y <= cy + ry; y++)
                for (int x = (int)Math.Floor(cx - rx); x <= cx + rx; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry, d = dx * dx + dy * dy;
                    if (d > 1f) continue;
                    float edge = 1f - 1.1f / Math.Min(rx, ry); edge *= edge;
                    if (outline && d > edge) { Set(x, y, line); continue; }
                    float l = 0.5f + (-dx * 0.6f + dy * 0.8f) * 0.55f - d * 0.12f + (Bayer(x, y) - 0.5f) * 0.16f;
                    Set(x, y, l > 0.82f ? Mul(c, 1.32f) : l > 0.52f ? c : l > 0.27f ? Mul(c, 0.78f) : Mul(c, 0.58f));
                }
        }
        public void Ring(float cx, float cy, float r, float t, Color32 c)
        {
            for (int y = (int)(cy - r - 1); y <= cy + r + 1; y++)
                for (int x = (int)(cx - r - 1); x <= cx + r + 1; x++)
                {
                    float d = (float)Math.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    if (d <= r && d > r - t) Set(x, y, c);
                }
        }
        /// <summary>Polígono relleno (x0,y0, x1,y1...).</summary>
        public void Poly(Color32 c, params float[] v)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            int n = v.Length / 2;
            for (int i = 0; i < n; i++) { lo = Math.Min(lo, v[i * 2 + 1]); hi = Math.Max(hi, v[i * 2 + 1]); }
            var xs = new float[n + 2];
            for (int y = (int)Math.Floor(lo); y <= hi; y++)
            {
                float sy = y + 0.5f; int k = 0;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    float ya = v[i * 2 + 1], yb = v[j * 2 + 1];
                    if ((ya <= sy && yb > sy) || (yb <= sy && ya > sy)) xs[k++] = v[i * 2] + (sy - ya) / (yb - ya) * (v[j * 2] - v[i * 2]);
                }
                Array.Sort(xs, 0, k);
                for (int i = 0; i + 1 < k; i += 2)
                    for (int x = (int)Math.Round(xs[i]); x < Math.Round(xs[i + 1]); x++) Set(x, y, c);
            }
        }

        // ------------------------------------------------------------
        //  Texturas
        // ------------------------------------------------------------
        /// <summary>Degradado vertical de varios colores (de abajo arriba) en escalones tramados.</summary>
        public void Sky(int x, int y, int w, int h, int steps, params Color32[] stops)
        {
            for (int j = 0; j < h; j++)
            {
                float t = j / (float)Math.Max(1, h - 1) * steps;
                for (int i = 0; i < w; i++)
                {
                    float q = (float)Math.Floor(t + Bayer(x + i, y + j)) / steps;
                    if (q > 1f) q = 1f;
                    float s = q * (stops.Length - 1);
                    int k = Math.Min(stops.Length - 2, (int)s);
                    Set(x + i, y + j, stops.Length == 1 ? stops[0] : Mix(stops[k], stops[k + 1], s - k));
                }
            }
        }
        /// <summary>Muro de ladrillo con juntas, ladrillos de varios tonos y alguno roto.</summary>
        public void Bricks(int x, int y, int w, int h, Color32 c, int bw = 10, int bh = 5, int seed = 0, float contrast = 1f)
        {
            var mortar = Mul(c, 1f - 0.45f * contrast);
            for (int j = 0; j < h; j++)
            {
                int row = (y + j) / bh, off = (row & 1) * (bw / 2);
                for (int i = 0; i < w; i++)
                {
                    int gx = x + i + off, col = gx / bw, mx = gx % bw, my = (y + j) % bh;
                    if (mx == 0 || my == 0) { Set(x + i, y + j, mortar); continue; }
                    float k = 1f + (Hash(col, row, seed) - 0.5f) * 0.34f * contrast;
                    if (my == bh - 1) k += 0.12f * contrast; if (my == 1) k -= 0.1f * contrast;
                    if (Hash(x + i, y + j, seed + 3) > 0.93f) k -= 0.1f * contrast;
                    Set(x + i, y + j, Mul(c, k));
                }
            }
        }
        /// <summary>Tablones (verticales u horizontales) con veta, nudos y clavos.</summary>
        public void Planks(int x, int y, int w, int h, Color32 c, int size = 8, bool vertical = false, int seed = 0, bool nails = true)
        {
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int a = vertical ? i : j, b = vertical ? j : i, board = a / size, m = a % size;
                    float k = 1f + (Hash(board, 0, seed) - 0.5f) * 0.28f;
                    float vein = Noise(b * 0.06f + board * 31f, a * 0.9f, seed + 5);
                    k += (vein - 0.5f) * 0.26f;
                    if (m == 0) k = 0.5f; else if (m == size - 1) k += 0.14f;
                    int joint = (int)(Hash(board, 1, seed) * 60f);
                    if ((b + joint) % 71 == 0) k = 0.52f;
                    if (nails && m == size / 2 && ((b + joint) % 71 == 3 || (b + joint) % 71 == 68)) k = 0.42f;
                    Set(x + i, y + j, Mul(c, k));
                }
        }
        /// <summary>Chapas de metal con remaches y chorretones de óxido.</summary>
        public void Plates(int x, int y, int w, int h, Color32 c, int size = 32, int seed = 0, float rust = 0.4f)
        {
            var ox = Hex(0x9a5528);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    int mx = i % size, my = j % size, cx = i / size, cy = j / size;
                    float k = 1f + (Hash(cx, cy, seed) - 0.5f) * 0.16f + (Noise(i * 0.08f, j * 0.5f, seed) - 0.5f) * 0.1f;
                    if (mx == 0 || my == 0) k = 0.55f; else if (mx == 1 || my == size - 1) k += 0.18f; else if (mx == size - 1 || my == 1) k -= 0.16f;
                    var p = Mul(c, k);
                    float r = Fbm(i * 0.05f, j * 0.018f + 9f, seed + 21);
                    if (r > 1f - rust * 0.9f) p = Mix(p, Mul(ox, 0.7f + Hash(i, j, seed) * 0.5f), 0.55f);
                    Set(x + i, y + j, p);
                    if ((mx == 4 || mx == size - 4) && (my == 4 || my == size - 4)) { Set(x + i, y + j, Mul(c, 1.35f)); Set(x + i + 1, y + j - 1, Mul(c, 0.5f)); }
                }
        }
        /// <summary>Oscurece o aclara lo ya pintado en un rectángulo (sombra proyectada).</summary>
        public void Shade(int x, int y, int w, int h, float k)
        {
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { var c = Get(x + i, y + j); if (c.a > 0) { var m = Mul(c, k); m.a = c.a; if (c.a >= 250) Set(x + i, y + j, m); } }
        }
        /// <summary>Contorno por fuera de lo pintado.</summary>
        public void Outline(Color32 c)
        {
            var src = (Color32[])P.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (src[y * W + x].a > 100) continue;
                    if (Solid(src, x - 1, y) || Solid(src, x + 1, y) || Solid(src, x, y - 1) || Solid(src, x, y + 1)) P[y * W + x] = c;
                }
        }
        private bool Solid(Color32[] s, int x, int y)
        {
            if (y < 0 || y >= H) return false;
            if (WrapX) x = (x + W) % W; else if (x < 0 || x >= W) return false;
            return s[y * W + x].a > 100;
        }
        /// <summary>Tiñe todo lo pintado hacia un color: la neblina de la distancia.</summary>
        public Pix Haze(Color32 c, float t)
        {
            for (int i = 0; i < P.Length; i++) if (P[i].a > 0) { var a = P[i].a; P[i] = Mix(P[i], c, t); P[i].a = a; }
            return this;
        }
        /// <summary>Neblina que sube desde abajo (más espesa en el suelo).</summary>
        public Pix Mist(Color32 c, int y0, int y1, float max)
        {
            for (int y = Math.Max(0, y0); y < Math.Min(H, y1); y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x; if (P[i].a == 0) continue;
                    float t = (1f - (y - y0) / (float)(y1 - y0)) * max;
                    t = (float)Math.Floor(t * 8f + Bayer(x, y)) / 8f;
                    var a = P[i].a; P[i] = Mix(P[i], c, Math.Min(1f, t)); P[i].a = a;
                }
            return this;
        }
        /// <summary>Resplandor redondo tramado (bombillas, luna, neones).</summary>
        public void Glow(float cx, float cy, float r, Color32 c, float strength = 0.6f)
        {
            for (int y = (int)(cy - r); y <= cy + r; y++)
                for (int x = (int)(cx - r); x <= cx + r; x++)
                {
                    float d = (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r;
                    if (d >= 1f) continue;
                    float a = (1f - d) * (1f - d) * strength;
                    a = (float)Math.Floor(a * 10f + Bayer(x, y)) / 10f;
                    if (a > 0f) Set(x, y, A(c, Math.Min(249, (int)(a * 255f))));
                }
        }
        public void Blit(Pix s, int x, int y, bool flip = false)
        {
            for (int j = 0; j < s.H; j++) for (int i = 0; i < s.W; i++) { var c = s.P[j * s.W + (flip ? s.W - 1 - i : i)]; if (c.a > 0) Set(x + i, y + j, c); }
        }

        // ------------------------------------------------------------
        //  Letras (5×7) para carteles, neones y etiquetas
        // ------------------------------------------------------------
        private const string Glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!?.-:%€&'Ñ ";
        private static readonly string[] Font =
        {
            "01110100011000111111100011000110001", "11110100011000111110100011000111110", "01110100011000010000100001000101110", "11110100011000110001100011000111110", "11111100001000011110100001000011111", "11111100001000011110100001000010000",
            "01110100011000010111100011000101110", "10001100011000111111100011000110001", "01110001000010000100001000010001110", "00111000100001000010000101001001100", "10001100101010011000101001001010001", "10000100001000010000100001000011111",
            "10001110111010110101100011000110001", "10001110011010110011100011000110001", "01110100011000110001100011000101110", "11110100011000111110100001000010000", "01110100011000110001101011001001101", "11110100011000111110101001001010001",
            "01111100001000001110000010000111110", "11111001000010000100001000010000100", "10001100011000110001100011000101110", "10001100011000110001100010101000100", "10001100011000110101101011101110001", "10001100010101000100010101000110001",
            "10001100010101000100001000010000100", "11111000010001000100010001000011111",
            "01110100011001110101110011000101110", "00100011000010000100001000010001110", "01110100010000100010001000100011111", "11110000010000101110000010000111110", "00010001100101010010111110001000010", "11111100001111000001000011000101110",
            "01110100001000011110100011000101110", "11111000010001000100010000100001000", "01110100011000101110100011000101110", "01110100011000101111000010000101110",
            "00100001000010000100001000000000100", "01110100010000100110001000000000100", "00000000000000000000000000000000100", "00000000000000001110000000000000000", "00000001000000000000001000000000000", "11001110010001000100010001001110011",
            "00110010011111010000111110100100110", "01100100101010001000101011001001101", "00100001000000000000000000000000000", "01110000001000111001101011001110001", "00000000000000000000000000000000000",
        };
        public static int TextWidth(string s, int scale = 1) => s.Length * 6 * scale - scale;
        public void Text(string s, int x, int y, Color32 c, int scale = 1)
        {
            foreach (char ch in s)
            {
                int g = Glyphs.IndexOf(char.ToUpperInvariant(ch));
                if (g >= 0)
                    for (int r = 0; r < 7; r++) for (int k = 0; k < 5; k++)
                            if (Font[g][r * 5 + k] == '1') Rect(x + k * scale, y + (6 - r) * scale, scale, scale, c);
                x += 6 * scale;
            }
        }
        public void TextC(string s, int cx, int y, Color32 c, int scale = 1) => Text(s, cx - TextWidth(s, scale) / 2, y, c, scale);
        /// <summary>Letrero de neón: halo + tubo + corazón blanco.</summary>
        public void Neon(string s, int cx, int y, Color32 c, int scale = 2)
        {
            int w = TextWidth(s, scale);
            Glow(cx, y + 3.5f * scale, w * 0.62f + 8f, c, 0.42f);
            TextC(s, cx, y, Mul(c, 0.75f), scale);
            if (scale > 1) TextC(s, cx, y, Mix(c, C(255, 255, 255), 0.55f), scale);
        }

        // ------------------------------------------------------------
        //  Piezas que se repiten en muchos escenarios
        // ------------------------------------------------------------
        /// <summary>Copa de árbol o arbusto hecha de bolas de hojas con luz.</summary>
        public void Foliage(float cx, float cy, float rx, float ry, Color32 c, System.Random r, int blobs = 14)
        {
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < blobs; i++)
                {
                    double a = r.NextDouble() * Math.PI * 2, d = Math.Sqrt(r.NextDouble()) * (1.0 - pass * 0.22);
                    float bx = cx + (float)(Math.Cos(a) * d) * rx - pass * rx * 0.1f, by = cy + (float)(Math.Sin(a) * d) * ry + pass * ry * 0.16f;
                    float s = Math.Min(rx, ry) * (0.34f - pass * 0.07f) * (0.8f + (float)r.NextDouble() * 0.5f);
                    var k = pass == 0 ? Mul(c, 0.6f) : pass == 1 ? c : Mul(c, 1.28f);
                    for (int y = (int)(by - s); y <= by + s; y++) for (int x = (int)(bx - s); x <= bx + s; x++)
                        {
                            float q = ((x - bx) * (x - bx) + (y - by) * (y - by)) / (s * s);
                            if (q < 0.7f || (q < 1.15f && Hash(x, y, 5) > 0.5f)) Set(x, y, k);
                        }
                }
        }
        /// <summary>Tronco retorcido con ramas peladas.</summary>
        public void BareTree(float x, float y, float len, float ang, int t, Color32 c, System.Random r, int depth = 5)
        {
            float x1 = x + (float)Math.Cos(ang) * len, y1 = y + (float)Math.Sin(ang) * len;
            for (int k = 0; k < Math.Max(1, t); k++) Line(x + k - t / 2, y, x1 + (k - t / 2) * 0.7f, y1, k == 0 ? Mul(c, 1.25f) : k == t - 1 ? Mul(c, 0.65f) : c);
            if (depth <= 0 || len < 3f) return;
            int n = depth > 3 ? 2 : 2 + r.Next(2);
            for (int i = 0; i < n; i++) BareTree(x1, y1, len * (0.62f + (float)r.NextDouble() * 0.2f), ang + ((float)r.NextDouble() - 0.5f) * 1.5f + (i - (n - 1) * 0.5f) * 0.5f, Math.Max(1, t * 2 / 3), c, r, depth - 1);
        }
        /// <summary>Botella con cuello, brillo y etiqueta.</summary>
        public void Bottle(int x, int y, int w, int h, Color32 glass, Color32 label)
        {
            int neck = Math.Max(2, w / 3), bh = h * 62 / 100;
            var line = Mul(glass, 0.35f);
            Rect(x, y, w, bh, glass); Frame(x, y, w, bh, line);
            for (int i = 0; i < w / 3; i++) { Rect(x + i, y + bh + i, w - 2 * i, 1, glass); Set(x + i, y + bh + i, line); Set(x + w - 1 - i, y + bh + i, line); }
            int nx = x + (w - neck) / 2;
            Rect(nx, y + bh + w / 3, neck, h - bh - w / 3, glass); VLine(nx, y + bh + w / 3, y + h - 1, line); VLine(nx + neck - 1, y + bh + w / 3, y + h - 1, line);
            Rect(nx - 1, y + h - 2, neck + 2, 2, Mul(label, 0.8f));
            VLine(x + 1, y + 2, y + bh - 1, Mul(glass, 1.6f));
            if (w > 4) { Rect(x + 1, y + bh / 4, w - 2, bh / 2, label); HLine(x + 2, x + w - 3, y + bh / 2, Mul(label, 0.6f)); }
        }
        /// <summary>Barril de duelas con aros de hierro, de pie.</summary>
        public void Barrel(int x, int y, int w, int h, Color32 wood, Color32 iron)
        {
            for (int j = 0; j < h; j++)
            {
                float u = j / (float)(h - 1) * 2f - 1f;
                int inset = (int)(u * u * w * 0.12f);
                for (int i = inset; i < w - inset; i++)
                {
                    float v = (i - inset) / (float)Math.Max(1, w - 2 * inset - 1);
                    float k = 1.18f - Math.Abs(v - 0.32f) * 0.9f;
                    if ((int)(v * 6.99f) != (int)((i - inset + 1) / (float)Math.Max(1, w - 2 * inset - 1) * 6.99f)) k *= 0.6f;
                    bool hoop = j == h / 6 || j == h / 6 + 1 || j == h * 5 / 6 || j == h * 5 / 6 - 1 || j == h / 2 + h / 8 || j == h / 2 - h / 8;
                    Set(x + i, y + j, Mul(hoop ? iron : wood, k));
                }
                var line = Mul(wood, 0.3f); Set(x + inset, y + j, line); Set(x + w - 1 - inset, y + j, line);
            }
            int e = (int)(w * 0.12f); HLine(x + e, x + w - 1 - e, y, Mul(wood, 0.3f)); HLine(x + e, x + w - 1 - e, y + h - 1, Mul(wood, 0.3f));
        }
        /// <summary>Ventana con marco, cruceta y luz (o rota).</summary>
        public void Window(int x, int y, int w, int h, Color32 frame, Color32 glass, bool lit)
        {
            Rect(x, y, w, h, lit ? glass : Mul(glass, 0.3f));
            if (lit) { Rect(x, y, w, h / 3, Mul(glass, 0.82f)); }
            else Line(x + 1, y + h / 2, x + w / 2, y + h - 2, Mul(glass, 0.55f));
            VLine(x + w / 2, y, y + h - 1, frame); HLine(x, x + w - 1, y + h / 2, frame);
            Frame(x - 1, y - 1, w + 2, h + 2, frame);
            HLine(x - 2, x + w + 1, y - 2, Mul(frame, 1.3f));
        }
    }
}
