using System;
using UnityEngine;
namespace Ratms.Networking
{
    /// <summary>Volúmenes de torno, desgaste (pintura saltada, óxido, rayones, mugre), sangre y letras de plantilla: para lo que tiene que parecer usado de verdad.</summary>
    public sealed partial class IconForge
    {
        /// <summary>Grosor del contorno (lo gastado lo lleva fino).</summary>
        public float Edge = 0.85f;
        /// <summary>Pieza de torno tumbada: a cada x, su radio. La luz cae como en un cilindro de verdad.</summary>
        public IconForge Lathe(float x0, float x1, float y0, Func<float, float> radius, ForgeMat m, bool line = true)
        {
            if (muted) return this; float half = N * 0.5f;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float wx = ((x + 0.5f) / K - half - tx) / sc, wy = ((y + 0.5f) / K - half - ty) / sc, px = wx * cos + wy * sin, py = -wx * sin + wy * cos - y0;
                float cx = Math.Max(x0, Math.Min(x1, px)), r = radius(cx), over = Math.Max(Math.Abs(px - cx), Math.Abs(py) - r); int i = y * S + x;
                if (over > 0f || r <= 0.02f) { if (line && over < 1.1f && col[i].a != 0 && !glows[i]) { float k = 1f - over / 1.1f; col[i] = Dark(col[i], over < 0.16f ? 0.75f : 0.45f * k * k); } continue; }
                float ny = py / r, slope = (radius(Math.Min(x1, cx + 0.25f)) - radius(Math.Max(x0, cx - 0.25f))) / 0.5f, nz = (float)Math.Sqrt(Math.Max(0f, 1f - ny * ny)), nx = -slope, l = (float)Math.Sqrt(nx * nx + 1f); nx /= l; ny /= l; nz /= l;
                float gx = nx * cos - ny * sin, gy = nx * sin + ny * cos, v = gx * -0.30f + gy * 0.74f + nz * 0.42f;
                float tone = v < 0.02f ? Math.Max(0f, 0.8f + v * 1.2f) : v < 0.55f ? 0.8f + (v - 0.02f) / 0.53f * 1.25f : Math.Min(3f, 2.05f + (v - 0.55f) / 0.4f); tone += 0.5f * Math.Max(0f, -ny - 0.62f);   // rebote por abajo
                if (m.Spec < 1.5f) { float s = Math.Max(0f, 1f - Math.Abs(v - 0.9f) / 0.05f); tone += 0.55f * s; }
                tone = Math.Max(0f, Math.Min(4f, tone)); int a = Math.Min(3, (int)tone); col[i] = ForgeMat.Mix(m.Ramp[a], m.Ramp[a + 1], tone - a); mat[i] = m; glows[i] = m.Emissive;
            }
            return this;
        }

        /// <summary>Pintura encima de lo que ya hay (marcas, franjas, letras): conserva la luz de debajo.</summary>
        public IconForge Stain(Func<float, float, float> sdf, Color32 c, float strength, float soft = 0.25f, float ragged = 0f)
        {
            float half = N * 0.5f;
            for (int i = 0; i < col.Length; i++)
            {
                if (col[i].a == 0 || glows[i]) continue; float wx = ((i % S + 0.5f) / K - half - tx) / sc, wy = ((i / S + 0.5f) / K - half - ty) / sc, px = wx * cos + wy * sin, py = -wx * sin + wy * cos;
                float d = sdf(px, py); if (d > soft + ragged) continue; if (ragged > 0f) d += (Noise(px * 1.7f + 31f, py * 1.7f) - 0.35f) * ragged + (Noise(px * 5f, py * 5f + 9f) - 0.5f) * ragged * 0.6f;
                float k = Math.Max(0f, Math.Min(1f, (soft - d) / (2f * soft))) * strength; if (k <= 0f) continue; float lum = (col[i].r * 0.3f + col[i].g * 0.59f + col[i].b * 0.11f) / 105f; lum = 0.3f + 0.7f * Math.Min(1.5f, lum); col[i] = ForgeMat.Mix(col[i], ForgeMat.C(c.r * lum, c.g * lum, c.b * lum), k);
            }
            return this;
        }
        public IconForge Band(float x, float w, Color32 c, float strength = 0.9f, float ragged = 0.5f) => Stain((px, py) => Math.Abs(px - x) - w * 0.5f, c, strength, 0.12f, ragged);

        private const string Font = "A:001414161646,4600? ";
        private static readonly System.Collections.Generic.Dictionary<char, string> Glyph = new System.Collections.Generic.Dictionary<char, string> {
            ['A']="0004 0416 1636 3644 4440 0343",['B']="0006 0636 3645 4544 4433 0333 3342 4241 4130 3000",['C']="4536 3616 1605 0501 0110 1030 3041",['D']="0006 0626 2644 4442 4220 2000",['E']="4606 0600 0040 0333",['F']="4606 0600 0333",['G']="4536 3616 1605 0501 0110 1030 3042 4222",['H']="0006 4046 0343",['I']="2026",['J']="4641 4130 3010 1001",['L']="0600 0040",['M']="0006 0623 2346 4640",['N']="0006 0640 4046",['O']="1636 3645 4541 4130 3010 1001 0105 0516",['P']="0006 0636 3645 4544 4433 3303",['Q']="1636 3645 4541 4130 3010 1001 0105 0516 2240",['R']="0006 0636 3645 4544 4433 3303 2340",['S']="4536 3616 1605 0504 0413 1333 3342 4241 4130 3010 1001",['T']="0646 2620",['U']="0601 0110 1030 3041 4146",['V']="0620 2046",['X']="0046 0640",['Y']="0623 2346 2320",['Z']="0646 4600 0040",
            ['0']="1636 3645 4541 4130 3010 1001 0105 0516",['1']="1526 2620",['2']="0516 1636 3645 4544 4400 0040",['3']="0636 3645 4544 4433 3342 4241 4130 3000 1333",['4']="3036 3602 0242",['5']="4606 0603 0333 3342 4241 4130 3000",['7']="0646 4610",['K']="0006 0246 1440",['8']="1636 3645 4544 4433 3342 4241 4130 3010 1001 0102 0213 1304 0405 0516 1333",['6']="4536 3616 1605 0501 0110 1030 3041 4142 4233 3303",['W']="0610 1024 2430 3046",['9']="4313 1304 0405 0516 1636 3645 4541 4130 3010",['-']="1333",['.']="2021",['!']="2623 2120" };
        /// <summary>Letras de plantilla pintadas en la chapa. <paramref name="h"/>: alto.</summary>
        public IconForge Stencil(string text, float x, float y, float h, Color32 c, float strength = 0.85f, float weight = 0.13f, float ragged = 0.22f)
        {
            float u = h / 6f; var seg = new System.Collections.Generic.List<float[]>(); float ox = x - (text.Length * 5.4f - 1.4f) * u * 0.5f;
            foreach (char ch in text) { if (Glyph.TryGetValue(ch, out var g)) foreach (var s in g.Split(' ')) seg.Add(new[] { ox + (s[0] - '0') * u, y + (s[1] - '0' - 3) * u, ox + (s[2] - '0') * u, y + (s[3] - '0' - 3) * u }); ox += 5.4f * u; }
            float w = h * weight, x0 = x - (text.Length * 5.4f) * u * 0.5f - 1f, x1 = ox + 1f;
            return Stain((px, py) => { if (px < x0 || px > x1 || Math.Abs(py - y) > h * 0.5f + 1f) return 9f; float b = 9f; foreach (var s in seg) { float dx = s[2] - s[0], dy = s[3] - s[1], t = Math.Max(0f, Math.Min(1f, ((px - s[0]) * dx + (py - s[1]) * dy) / Math.Max(1e-5f, dx * dx + dy * dy))), ex = px - s[0] - dx * t, ey = py - s[1] - dy * t; b = Math.Min(b, (float)Math.Sqrt(ex * ex + ey * ey)); } return b - w; }, c, strength, 0.09f, ragged);
        }

        /// <summary>Sangre seca: salpicón con chorretones hacia abajo.</summary>
        public IconForge Blooded(float x, float y, float r, int seed, float strength = 0.92f)
        {
            var rnd = new System.Random(seed); int n = 26; var b = new float[n * 4];
            for (int i = 0; i < n; i++) { double a = rnd.NextDouble() * 6.283, d = i < 7 ? rnd.NextDouble() * 0.6 : 0.6 + rnd.NextDouble() * 1.3; b[i * 4] = x + (float)(Math.Cos(a) * d * r); b[i * 4 + 1] = y + (float)(Math.Sin(a) * d * r * 0.8); b[i * 4 + 2] = r * (float)(i < 7 ? 0.3 + rnd.NextDouble() * 0.32 : 0.04 + rnd.NextDouble() * 0.1); b[i * 4 + 3] = i < 9 && i % 2 == 0 ? r * (float)(0.7 + rnd.NextDouble() * 1.6) : 0f; }
            return Stain((px, py) => { float m = 9f; for (int i = 0; i < n; i++) { float dx = px - b[i * 4], dy = py - b[i * 4 + 1]; m = Math.Min(m, (float)Math.Sqrt(dx * dx + dy * dy) - b[i * 4 + 2]); if (b[i * 4 + 3] > 0f && dy < 0f) { float t = Math.Min(1f, -dy / b[i * 4 + 3]), w = Math.Max(0.16f, b[i * 4 + 2] * 0.24f) * (1f - 0.45f * t) + (t > 0.88f ? 0.1f : 0f); m = Math.Min(m, Math.Max(Math.Abs(dx) - w, -dy - b[i * 4 + 3])); } } return m; }, new Color32(86, 10, 12, 255), strength, 0.12f, 0.25f);
        }

        /// <summary>El desgaste, encima de todo: menos color, mugre, óxido chorreando, rayones y pintura saltada en lo que lleve <c>Tex(4)</c>.</summary>
        public IconForge Weather(int seed, float grime = 1f, float rust = 1f, float chips = 1f)
        {
            Edge = 0.42f; float half = N * 0.5f; var rnd = new System.Random(seed); int sn = 34; var sc2 = new float[sn * 4];
            for (int i = 0; i < sn; i++) { double a = rnd.NextDouble() * 0.9 - 0.45, l = 1 + rnd.NextDouble() * 7; float x = (float)(rnd.NextDouble() - 0.5) * N, y = (float)(rnd.NextDouble() - 0.5) * N * 0.7f; sc2[i * 4] = x; sc2[i * 4 + 1] = y; sc2[i * 4 + 2] = x + (float)(Math.Cos(a) * l); sc2[i * 4 + 3] = y + (float)(Math.Sin(a) * l); }
            var src = (Color32[])col.Clone(); var steel = new ForgeMat(128, 128, 132);
            for (int i = 0; i < col.Length; i++)
            {
                if (src[i].a == 0 || glows[i]) continue; int ix = i % S, iy = i / S; float x = (ix + 0.5f) / K - half + seed * 17f, y = (iy + 0.5f) / K - half; Color32 c = src[i]; float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; c = ForgeMat.Mix(c, ForgeMat.C(lum * 0.98f, lum, lum * 0.98f), 0.24f);
                // ¿Está en un canto? (otra pieza o el aire al lado)
                int e = 5; bool edge = false; foreach (int o in new[] { -e, e, -e * S, e * S }) { int j = i + o; if (j < 0 || j >= src.Length || src[j].a == 0 || mat[j] != mat[i]) { edge = true; break; } }
                if (mat[i] != null && mat[i].Grain == 4 && chips > 0f)
                {
                    float n = Noise(x * 0.55f, y * 0.7f) * 0.55f + Noise(x * 2.3f, y * 2.3f) * 0.3f + Noise(x * 6f, y * 6f) * 0.15f + (edge ? 0.13f : 0f), cut = 0.80f - 0.10f * chips;
                    if (n > cut) { float t = Math.Max(0f, Math.Min(3.2f, lum / 52f)); int a = Math.Min(3, (int)t); c = ForgeMat.Mix(steel.Ramp[a], steel.Ramp[a + 1], t - a); if (n > cut + 0.05f) c = ForgeMat.Mix(c, ForgeMat.C(lum * 0.95f, lum * 0.52f, lum * 0.3f), 0.7f); } else if (n > cut - 0.025f) c = Dark(c, 0.42f);
                }
                float wob = x + (Noise(x * 0.4f, y * 0.35f) - 0.5f) * 0.9f, st = Noise(wob * 1.1f, y * 0.05f + 3f) * 0.65f + Noise(wob * 3.7f, y * 0.09f + 8f) * 0.35f, run = st * (0.45f + 0.62f * Noise(x * 0.55f, y * 0.22f + 40f)); if (rust > 0f && run > 0.50f) c = ForgeMat.Mix(c, ForgeMat.C(lum * 1.05f, lum * 0.58f, lum * 0.32f), Math.Min(0.6f, (run - 0.50f) * 3.6f * rust));
                float g = Noise(x * 0.13f, y * 0.17f) * 0.6f + Noise(x * 0.6f, y * 0.6f) * 0.4f; c = Dark(c, Math.Max(0f, g - 0.34f) * 0.85f * grime); c = Dark(c, (Noise(x * 7f, y * 7f) - 0.3f) * 0.12f * grime);
                for (int k = 0; k < sn; k++) { float ax = sc2[k * 4] + seed * 17f, ay = sc2[k * 4 + 1], dx = sc2[k * 4 + 2] - sc2[k * 4], dy = sc2[k * 4 + 3] - ay; if (Math.Abs(y - ay) > 4f || x < ax - 0.2f || x > ax + dx + 0.2f) continue; float t = Math.Max(0f, Math.Min(1f, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy))), qx = x - ax - dx * t, qy = y - ay - dy * t, dd = (float)Math.Sqrt(qx * qx + qy * qy); if (dd < 0.11f) c = ForgeMat.Mix(c, steel.Ramp[3], 0.4f); else if (dd < 0.24f && qy < 0f) c = Dark(c, 0.3f); }
                c.a = 255; col[i] = c;
            }
            return this;
        }
    }
}
