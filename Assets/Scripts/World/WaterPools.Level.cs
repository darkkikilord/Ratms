using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.3 — PRESIÓN del agua quieta: vasos comunicantes. En cada masa de agua
    ///  conectada, las casillas más altas pasan a los huecos más bajos que toca esa
    ///  masa. Cada cambio baja agua, así que siempre termina, y termina a NIVEL:
    ///  también bajo los salientes y al otro lado de un túnel.
    /// </summary>
    public sealed partial class WaterPools
    {
        private const int MaxLevelMoves = 160;   // por masa de agua y repaso
        private bool levelDue;
        private int levelTick, stamp;
        private int[] seen;
        private readonly List<int> body = new(), high = new(), low = new();

        private void Level()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: WaterPools.Nivel");
            levelDue = false;
            if (Count == 0) return;
            if (seen == null || seen.Length != water.Length) { seen = new int[water.Length]; stamp = 0; }
            stamp += 2;   // stamp = agua vista · stamp - 1 = hueco visto
            for (int s = 0; s < water.Length; s++)
            {
                if (water[s] == 0 || seen[s] == stamp) continue;
                body.Clear(); high.Clear(); low.Clear();
                body.Add(s); seen[s] = stamp;
                for (int k = 0; k < body.Count; k++)
                {
                    int i = body[k], x = i % W;
                    bool top = i + W >= water.Length || water[i + W] == 0;
                    if (top) high.Add(i);
                    if (x > 0) Look(i - 1);
                    if (x < W - 1) Look(i + 1);
                    if (i >= W) Look(i - W);
                    if (i + W < water.Length) Look(i + W);
                }
                if (low.Count == 0) continue;
                high.Sort((a, b) => a / W != b / W ? b / W - a / W : a - b);   // primero lo más alto
                low.Sort();                                                    // primero lo más bajo
                int n = Mathf.Min(MaxLevelMoves, Mathf.Min(high.Count, low.Count));
                for (int k = 0; k < n; k++)
                {
                    int from = high[k], to = low[k];
                    if (from / W <= to / W) break;
                    Move(from, to % W, to / W);
                    seen[to] = stamp;
                    levelDue = true;
                }
            }
            if (levelDue) { dirty = true; Version++; }
        }

        private void Look(int i)
        {
            if (seen[i] >= stamp - 1 || solid[i]) return;
            if (water[i] != 0) { seen[i] = stamp; body.Add(i); }
            else { seen[i] = stamp - 1; low.Add(i); }
        }

        // ------------------------------------------------------------ superficie lisa
        private readonly List<int> run = new();
        private float[] sums;

        private bool IsSurface(int x, int y) => x >= 0 && x < W && y >= 0 && y < H - 1 && water[y * W + x] != 0 && !Falls(y * W + x) && water[(y + 1) * W + x] == 0 && !solid[(y + 1) * W + x];

        /// <summary>
        ///  El dibujo no enseña los escalones de 4 píxeles: cada tramo de superficie se
        ///  pinta a su altura MEDIA (una poza quieta sale recta del todo; una que se
        ///  mueve, ondulada). El shader corta en 0,5, así que basta con ajustar las dos
        ///  casillas de arriba para poner la línea donde toca.
        /// </summary>
        private void SmoothSurface()
        {
            if (seen == null || seen.Length != water.Length) { seen = new int[water.Length]; stamp = 0; }
            stamp += 2;
            for (int x0 = 0; x0 < W; x0++)
                for (int y0 = 0; y0 < H - 1; y0++)
                {
                    if (water[y0 * W + x0] == 0 || seen[y0 * W + x0] == stamp || !IsSurface(x0, y0)) continue;
                    run.Clear();
                    int y = y0, min = y0, max = y0;
                    for (int x = x0; x < W; x++)
                    {
                        if (x > x0)
                        {
                            int found = -1;
                            for (int k = 0; k < 5 && found < 0; k++)
                            {
                                int yy = y + (k == 0 ? 0 : k == 1 ? 1 : k == 2 ? -1 : k == 3 ? 2 : -2);
                                if (IsSurface(x, yy) && seen[yy * W + x] != stamp) found = yy;
                            }
                            if (found < 0) break;
                            y = found;
                        }
                        seen[y * W + x] = stamp;
                        run.Add(y);
                        min = Mathf.Min(min, y); max = Mathf.Max(max, y);
                    }
                    int n = run.Count;
                    if (sums == null || sums.Length < n + 1) sums = new float[Mathf.Max(n + 1, W + 1)];
                    for (int k = 0; k < n; k++) sums[k + 1] = sums[k] + run[k];
                    for (int k = 0; k < n; k++)
                    {
                        int a = max - min <= 1 ? 0 : Mathf.Max(0, k - 7), b = max - min <= 1 ? n : Mathf.Min(n, k + 8);
                        PutSurface(x0 + k, run[k], (sums[b] - sums[a]) / (b - a) + 1f);
                    }
                }
        }

        private void PutSurface(int x, int row, float height)
        {
            int c = Mathf.FloorToInt(height - 0.5f);
            float t = height - 0.5f - c;
            byte under = (byte)(t >= 0.5f ? 255 : 255f * 0.5f / (1f - t) + 1f), over = (byte)(t > 0.5f ? 255f * (1f - 0.5f / t) : 0f);
            var skin = px[row * W + x];
            for (int y = Mathf.Max(1, row - 2); y <= Mathf.Min(H - 1, row + 3); y++)
            {
                int i = y * W + x;
                if (solid[i]) { if (y > row) break; continue; }
                if (y < c) continue;
                byte r = y == c ? under : y == c + 1 ? over : (byte)0;
                px[i] = new Color32(r, skin.g, water[i] != 0 ? px[i].b : (byte)4, 255);
            }
        }
    }
}
