using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.7 — Pasa a limpio un dibujo hecho con letras: cada color se difumina por su cuenta y
    ///  en cada punto gana el que más pesa, así las escaleras de píxeles se vuelven curvas. Luego
    ///  le da relieve y luz como a los iconos de la forja. No usa el motor de Unity.
    /// </summary>
    public static class PixelInk
    {
        private const int K = 8;               // submuestras por píxel de letra
        /// <summary>Píxeles finales por píxel de letra.</summary>
        public const int Q = 4;
        /// <summary>Aire que se deja alrededor (en letras).</summary>
        public const int Pad = 1;

        public static IconForge.Pic Refine(string[] rows, Func<char, Color32> color, Func<char, bool> glows)
        {
            int h = rows.Length, w = 0;
            foreach (var r in rows) w = Math.Max(w, r.Length);
            int W = (w + Pad * 2) * K, H = (h + Pad * 2) * K, n = W * H;
            char At(int x, int y) => y >= 0 && y < h && x >= 0 && x < rows[y].Length ? rows[y][x] : '.';

            var labels = new List<char> { '.' };
            foreach (var r in rows) foreach (char c in r) if (!labels.Contains(c)) labels.Add(c);
            var best = new float[n]; var who = new byte[n]; var f = new float[n]; var tmp = new float[n];
            var soft = Kernel(K * 0.42f);
            for (int l = 0; l < labels.Count; l++)
            {
                char c = labels[l];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) f[y * W + x] = At(x / K - Pad, y / K - Pad) == c ? 1f : 0f;
                Blur(f, tmp, W, H, soft);
                float k = c == 'o' ? 1.06f : c == '.' ? 0.97f : 1f;
                for (int i = 0; i < n; i++) if (f[i] * k > best[i]) { best[i] = f[i] * k; who[i] = (byte)l; }
            }
            var cols = new Color32[labels.Count]; var lit = new bool[labels.Count];
            for (int l = 0; l < labels.Count; l++) { cols[l] = labels[l] == '.' ? default : color(labels[l]); lit[l] = glows(labels[l]); }

            // Relieve: alto por el centro, cae hacia el contorno
            var hgt = Distance(who, labels.IndexOf('o'), W, H);
            for (int i = 0; i < n; i++) { float d = Math.Min(1f, hgt[i] / (K * 2.2f)), u = 1f - d; hgt[i] = (float)Math.Sqrt(Math.Max(0f, 1f - u * u)) * 1.6f * K; }
            Blur(hgt, tmp, W, H, Kernel(K * 0.25f));

            int ow = W / 2, oh = H / 2;
            var pic = new IconForge.Pic { px = new Color32[ow * oh], w = ow, h = oh };
            for (int y = 0; y < oh; y++)
                for (int x = 0; x < ow; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int s = 0; s < 4; s++)
                    {
                        int px = x * 2 + (s & 1), py = y * 2 + (s >> 1), i = py * W + px, l = who[i];
                        var c = cols[l];
                        if (c.a == 0) continue;
                        float cr = c.r, cg = c.g, cb = c.b;
                        if (labels[l] != 'o' && !lit[l])
                        {
                            float gx = hgt[Math.Min(px + 1, W - 1) + py * W] - hgt[Math.Max(px - 1, 0) + py * W], gy = hgt[Math.Min(py + 1, H - 1) * W + px] - hgt[Math.Max(py - 1, 0) * W + px];
                            gx *= 0.5f; gy *= 0.5f;
                            float nz = 1f / (float)Math.Sqrt(gx * gx + gy * gy + 1f), v = gx * nz * 0.474f + gy * nz * 0.71f + nz * 0.521f;
                            float t = Math.Max(-1f, Math.Min(1f, (v - 0.52f) / 0.42f));
                            if (t > 0f) { t *= 0.45f; cr += (255f - cr) * t; cg += (240f - cg) * t; cb += (200f - cb) * t; }
                            else { t *= -0.6f; cr += (40f - cr) * t; cg += (16f - cg) * t; cb += (56f - cb) * t; }
                        }
                        float al = c.a / 255f; r += cr * al; g += cg * al; b += cb * al; a += al;
                    }
                    int o = (oh - 1 - y) * ow + x;
                    pic.px[o] = a <= 0f ? new Color32(22, 16, 22, 0) : new Color32((byte)Math.Min(255f, r / a), (byte)Math.Min(255f, g / a), (byte)Math.Min(255f, b / a), (byte)(a * 63.75f));
                }
            return pic;
        }

        private static float[] Kernel(float s)
        {
            int r = (int)(3f * s) + 1; var k = new float[r * 2 + 1]; float sum = 0f;
            for (int i = -r; i <= r; i++) sum += k[i + r] = (float)Math.Exp(-i * i / (2f * s * s));
            for (int i = 0; i < k.Length; i++) k[i] /= sum;
            return k;
        }

        private static void Blur(float[] f, float[] tmp, int W, int H, float[] k)
        {
            int r = k.Length / 2;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float s = 0f; for (int j = -r; j <= r; j++) { int q = x + j; if (q >= 0 && q < W) s += f[y * W + q] * k[j + r]; } tmp[y * W + x] = s; }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float s = 0f; for (int j = -r; j <= r; j++) { int q = y + j; if (q >= 0 && q < H) s += tmp[q * W + x] * k[j + r]; } f[y * W + x] = s; }
        }

        /// <summary>Distancia hasta el aire o el contorno (dos pasadas).</summary>
        private static float[] Distance(byte[] who, int line, int W, int H)
        {
            var d = new float[who.Length];
            for (int i = 0; i < d.Length; i++) d[i] = who[i] == 0 || who[i] == line ? 0f : 1e6f;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                { int i = y * W + x; if (x > 0) d[i] = Math.Min(d[i], d[i - 1] + 1f); if (y > 0) { d[i] = Math.Min(d[i], d[i - W] + 1f); if (x > 0) d[i] = Math.Min(d[i], d[i - W - 1] + 1.41f); if (x < W - 1) d[i] = Math.Min(d[i], d[i - W + 1] + 1.41f); } }
            for (int y = H - 1; y >= 0; y--) for (int x = W - 1; x >= 0; x--)
                { int i = y * W + x; if (x < W - 1) d[i] = Math.Min(d[i], d[i + 1] + 1f); if (y < H - 1) { d[i] = Math.Min(d[i], d[i + W] + 1f); if (x > 0) d[i] = Math.Min(d[i], d[i + W - 1] + 1.41f); if (x < W - 1) d[i] = Math.Min(d[i], d[i + W + 1] + 1.41f); } }
            return d;
        }
    }
}
