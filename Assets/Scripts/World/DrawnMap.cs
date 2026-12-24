using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  1.0 — EL MAPA QUE DIBUJA EL JUGADOR. Es una rejilla de 128 × 64 casillas (tierra o aire) que se
    ///  guarda, viaja por la red y se comparte como un CÓDIGO de texto corto. Al generar la partida se
    ///  amplía a píxeles con los bordes redondeados y un poco rotos, y el ambiente lo pinta como cualquier
    ///  otro mapa. El mar queda justo debajo: donde no hay nada dibujado hasta abajo, hay agua.
    ///  Lo que flota se queda flotando (como las islas de siempre).
    /// </summary>
    public static class DrawnMap
    {
        public const int W = 128, H = 64, Slots = 5;
        private const string Prefix = "RATMAP1-";
        /// <summary>El de esta partida (lo pone <see cref="BiomeSyncer"/> con lo que manda el host).</summary>
        public static bool[] Match { get; private set; }
        public static void SetMatch(string code) => Match = Unpack(code);

        // ---------------------------------------------------------------- código
        public static string Pack(bool[] m)
        {
            var raw = new byte[W * H / 8];
            for (int i = 0; i < m.Length; i++) if (m[i]) raw[i >> 3] |= (byte)(1 << (i & 7));
            using var ms = new MemoryStream();
            using (var z = new DeflateStream(ms, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(raw, 0, raw.Length);
            return Prefix + Convert.ToBase64String(ms.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>null si el código no vale. Viene de fuera (lo pega la gente): no se fía de nada.</summary>
        public static bool[] Unpack(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Length > 6000) return null;
            var sb = new StringBuilder(); foreach (char c in code) if (!char.IsWhiteSpace(c)) sb.Append(c);
            string s = sb.ToString(); if (!s.StartsWith(Prefix, StringComparison.Ordinal)) return null;
            try
            {
                s = s.Substring(Prefix.Length).Replace('-', '+').Replace('_', '/'); while (s.Length % 4 != 0) s += "=";
                using var z = new DeflateStream(new MemoryStream(Convert.FromBase64String(s)), CompressionMode.Decompress);
                var raw = new byte[W * H / 8 + 1]; int n = 0, r;
                while (n < raw.Length && (r = z.Read(raw, n, raw.Length - n)) > 0) n += r;
                if (n != W * H / 8) return null;   // ni más ni menos
                var m = new bool[W * H]; for (int i = 0; i < m.Length; i++) m[i] = (raw[i >> 3] & 1 << (i & 7)) != 0;
                return m;
            }
            catch (Exception) { return null; }
        }

        // ---------------------------------------------------------------- guardados
        private static readonly Dictionary<string, string> testStore = new();   // las pruebas no tocan los mapas del jugador
        private static string Get(string k) => Career.TestMode ? (testStore.TryGetValue(k, out var v) ? v : "") : PlayerPrefs.GetString(k, "");
        private static void Set(string k, string v) { if (Career.TestMode) testStore[k] = v; else PlayerPrefs.SetString(k, v); }
        public static int Selected { get => int.TryParse(Get("drawn_sel"), out int i) ? Mathf.Clamp(i, 0, Slots - 1) : 0; set => Set("drawn_sel", Mathf.Clamp(value, 0, Slots - 1).ToString()); }
        public static bool Has(int slot) => Get("drawn_" + slot).Length > 0;
        public static bool[] Load(int slot) => Unpack(Get("drawn_" + slot)) ?? Skull();
        public static void Save(int slot, bool[] m) => Set("drawn_" + slot, Pack(m));
        /// <summary>El código del mapa elegido, listo para mandar.</summary>
        public static string ChosenCode() { var m = Load(Selected); return Pack(Playable(m) ? m : Skull()); }

        /// <summary>¿Caben ratas? Hace falta suelo despejado para unas cuantas.</summary>
        public static bool Playable(bool[] m) => Room(m) >= 24;
        /// <summary>Casillas donde se puede estar de pie.</summary>
        public static int Room(bool[] m)
        {
            int n = 0;
            for (int y = 0; y < H - 4; y++) for (int x = 2; x < W - 2; x++)
                    if (m[y * W + x] && !m[(y + 1) * W + x] && !m[(y + 2) * W + x] && !m[(y + 3) * W + x]) n++;
            return n;
        }

        // ---------------------------------------------------------------- puntos de partida
        /// <summary>El primero que ve todo el mundo: una calavera de rata medio hundida en el mar.</summary>
        public static bool[] Skull()
        {
            var m = new bool[W * H];
            void Oval(float cx, float cy, float rx, float ry, bool on)
            {
                for (int y = Mathf.Max(0, (int)(cy - ry)); y <= Mathf.Min(H - 1, cy + ry); y++) for (int x = Mathf.Max(0, (int)(cx - rx)); x <= Mathf.Min(W - 1, cx + rx); x++)
                    { float u = (x - cx) / rx, v = (y - cy) / ry; if (u * u + v * v <= 1f) m[y * W + x] = on; }
            }
            Oval(64, 26, 34, 21, true); Oval(38, 44, 9, 9, true); Oval(90, 44, 9, 9, true);           // cráneo y orejas
            Oval(64, 8, 22, 10, true);                                                                 // hocico
            Oval(51, 27, 8, 7, false); Oval(77, 27, 8, 7, false); Oval(64, 14, 4, 4, false);           // ojos y nariz
            for (int i = 0; i < 4; i++) for (int y = 0; y < 5; y++) m[y * W + 52 + i * 8] = m[y * W + 53 + i * 8] = false;   // dientes
            Oval(12, 3, 11, 9, true); Oval(116, 3, 11, 9, true); Oval(12, 34, 7, 3, true); Oval(116, 34, 7, 3, true);
            return m;
        }

        /// <summary>Una de las formas de siempre, reducida a la rejilla, para retocarla.</summary>
        public static bool[] From(MapShape shape, int seed)
        {
            const int w = 2048, h = 1024; var big = WormsTerrainShape.Build(w, h, seed, shape).solid; var m = new bool[W * H];
            int cw = w / W, ch = h / H;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    int n = 0; for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) if (big[(y * ch + j * ch / 4 + ch / 8) * w + x * cw + i * cw / 4 + cw / 8]) n++;
                    m[y * W + x] = n >= 8;
                }
            return m;
        }

        // ---------------------------------------------------------------- a píxeles
        /// <summary>Lo mismo en todos los PCs: solo depende del dibujo, del tamaño y de la semilla.</summary>
        public static WormsTerrainShape.Result Build(bool[] m, int width, int height, int seed)
        {
            // Suavizado con los vecinos: esquinas redondas y ninguna línea fina se pierde
            var f = new float[W * H];
            float At(int x, int y) => y >= H ? 0f : m[Mathf.Max(0, y) * W + Mathf.Clamp(x, 0, W - 1)] ? 1f : 0f;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                    f[y * W + x] = At(x, y) * 0.52f + (At(x - 1, y) + At(x + 1, y) + At(x, y - 1) + At(x, y + 1)) * 0.12f;
            float F(int x, int y) => y >= H ? 0f : f[Mathf.Max(0, y) * W + Mathf.Clamp(x, 0, W - 1)];
            var solid = new bool[width * height]; float ox = (seed & 1023) * 0.37f, oy = (seed >> 10 & 1023) * 0.41f;
            for (int py = 0; py < height; py++)
            {
                float v = (py + 0.5f) * H / height - 0.5f; int y0 = Mathf.FloorToInt(v); float b = v - y0;
                for (int px = 0; px < width; px++)
                {
                    float u = (px + 0.5f) * W / width - 0.5f; int x0 = Mathf.FloorToInt(u); float a = u - x0;
                    float d = Mathf.Lerp(Mathf.Lerp(F(x0, y0), F(x0 + 1, y0), a), Mathf.Lerp(F(x0, y0 + 1), F(x0 + 1, y0 + 1), a), b);
                    if (d > 0.3f && d < 0.7f) d += (Mathf.PerlinNoise(px * 0.03f + ox, py * 0.03f + oy) + Mathf.PerlinNoise(px * 0.1f + oy, py * 0.1f + ox) - 1f) * 0.14f;
                    solid[py * width + px] = d > 0.48f;
                }
            }
            return new WormsTerrainShape.Result { solid = solid, backdropLine = Backdrop(m, width, height) };
        }

        /// <summary>Hasta dónde se ve tierra de fondo en las cuevas: lo que sube desde abajo, saltando huecos; las islas sueltas, no.</summary>
        private static int[] Backdrop(bool[] m, int width, int height)
        {
            var top = new float[W];
            for (int x = 0; x < W; x++)
            {
                int last = -1, gap = 0;
                for (int y = 0; y < H; y++) { if (m[y * W + x]) { last = y; gap = 0; } else if (++gap > 9) break; }
                top[x] = last;
            }
            var line = new int[width];
            for (int px = 0; px < width; px++)
            {
                float u = (px + 0.5f) * W / width - 0.5f; int x0 = Mathf.Clamp(Mathf.FloorToInt(u), 0, W - 1), x1 = Mathf.Min(W - 1, x0 + 1);
                line[px] = Mathf.RoundToInt(Mathf.Min(top[x0], top[x1]) * height / H);
            }
            return line;
        }
    }
}
