using System;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.21 — LA PARED DEL FONDO DE LOS TÚNELES: capas de tierra onduladas, raíces que bajan de la superficie,
    ///  piedras y algún hueso. En los sitios de obra (bar, cocina, fábrica...) solo capas muy suaves:
    ///  ahí ya manda el dibujo del ambiente.
    /// </summary>
    public static class CavePainter
    {
        public static void Paint(Color32[] px, int w, int h, int[] line, BiomeType biome)
        {
            bool earth = biome is BiomeType.Meadow or BiomeType.Dump or BiomeType.Desert or BiomeType.Graveyard or BiomeType.Arctic;
            for (int x = 0; x < w; x++)
                for (int y = 0; y < line[x]; y++)
                {
                    int i = y * w + x; var c = px[i]; if (c.a == 0) continue;
                    float d = line[x] - y, wave = (Pix.Noise(x / 60f, y / 90f, 41) - 0.5f) * 34f + (Pix.Noise(x / 17f, 3f, 42) - 0.5f) * 7f;
                    float v = (d + wave) / 30f; int band = Mathf.FloorToInt(v); float f = v - band;
                    float k = earth ? (Pix.Hash(band, 5, 43) - 0.5f) * 0.42f : (Pix.Hash(band, 5, 43) - 0.5f) * 0.1f;
                    if (earth && f < 0.07f) k -= 0.26f;                         // la raya entre dos capas
                    else if (earth && f > 0.9f) k += 0.12f;
                    if (earth && Pix.Hash(x >> 1, y >> 1, 44) > 0.955f) k += Pix.Hash(x >> 1, y >> 1, 45) > 0.5f ? 0.22f : -0.24f;   // chinas
                    px[i] = Mul(c, 1f + k);
                }
            if (!earth) return;
            var r = new System.Random(77);
            bool ice = biome == BiomeType.Arctic, dry = biome == BiomeType.Desert;
            for (int n = 0; n < w / 22; n++) Stone(px, w, h, line, r, 3 + r.Next(9));
            if (!ice) for (int n = 0; n < w / (dry ? 70 : 20); n++) { int x = r.Next(w); Root(px, w, line, r, x, line[x] - 1, r.NextDouble() < 0.5 ? -1 : 1, 26 + r.Next(74), r.Next(3) == 0 ? 3 : 2); }
            for (int n = 0; n < w / 150; n++) Bone(px, w, line, r);
        }

        private static Color32 Mul(Color32 c, float k) => new((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
        private static void Tone(Color32[] px, int w, int[] line, int x, int y, float k) { if (x < 0 || x >= w || y < 0 || y >= line[x]) return; int i = y * w + x; if (px[i].a != 0) px[i] = Mul(px[i], k); }

        /// <summary>Piedra metida en la pared, con su luz arriba y su sombra abajo.</summary>
        private static void Stone(Color32[] px, int w, int h, int[] line, System.Random r, int s)
        {
            int cx = r.Next(w), top = line[cx]; if (top < 40) return; int cy = r.Next(top - 16); float ry = s * (0.55f + (float)r.NextDouble() * 0.3f);
            for (int y = -s - 1; y <= s; y++) for (int x = -s - 1; x <= s + 1; x++)
                {
                    float q = x * x / (float)(s * s) + y * y / (ry * ry) + (Pix.Hash(cx + x / 2, cy + y / 2, 46) - 0.5f) * 0.3f; if (q > 1.25f) continue;
                    Tone(px, w, line, cx + x, cy + y, q > 1f ? 0.55f : y > ry * 0.35f - x * 0.2f ? 1.55f : y < -ry * 0.4f ? 0.95f : 1.25f);
                }
        }

        /// <summary>Raíz que baja torciéndose y se va afinando, con alguna rama.</summary>
        private static void Root(Color32[] px, int w, int[] line, System.Random r, int x0, int y0, int dir, int len, int thick)
        {
            float x = x0, a = 0f;
            for (int k = 0; k < len; k++)
            {
                a = Mathf.Clamp(a + ((float)r.NextDouble() - 0.5f) * 0.5f + dir * 0.02f, -0.9f, 0.9f); x += a;
                int t = Math.Max(1, Mathf.RoundToInt(thick * (1f - k / (float)len) + 0.4f));
                for (int i = 0; i < t; i++) Tone(px, w, line, (int)x + i, y0 - k, i == 0 ? 1.75f : 1.35f);
                Tone(px, w, line, (int)x + t, y0 - k, 0.62f);
                if (thick > 1 && k > 8 && r.Next(20) == 0) Root(px, w, line, r, (int)x, y0 - k, a > 0 ? -1 : 1, (len - k) / 2, thick - 1);
            }
        }

        private static void Bone(Color32[] px, int w, int[] line, System.Random r)
        {
            int x = r.Next(w), top = line[x]; if (top < 90) return; int y = 20 + r.Next(top - 60), n = 7 + r.Next(6);
            for (int i = 0; i <= n; i++) { int yy = y + i / 3; for (int j = 0; j < 2; j++) Tone(px, w, line, x + i, yy + j, 2.3f); if (i == 0 || i == n) { Tone(px, w, line, x + i, yy - 1, 2.3f); Tone(px, w, line, x + i, yy + 2, 2.3f); } }
        }
    }
}
