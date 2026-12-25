using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>0.99.21 — El agua pasa la corriente: qué casillas están unidas a un punto.</summary>
    public sealed partial class WaterPools
    {
        private static readonly HashSet<int> shocked = new();

        /// <summary>
        ///  Busca agua a menos de <paramref name="near"/> u y recorre toda la poza. Devuelve cuántas casillas tiene
        ///  (0 = no hay agua) y deja en <paramref name="spots"/> puntos de la superficie para las chispas.
        /// </summary>
        public static int Connect(Vector2 at, float near, List<Vector2> spots, int maxCells = 9000)
        {
            shocked.Clear(); spots?.Clear();
            var w = instance; if (w == null || Count == 0 || w.water == null) return 0;
            var q = new Queue<int>(); int r = Mathf.CeilToInt(near / w.cell);
            w.Cell(at, out int c); int cx = Mathf.FloorToInt((at.x - w.ox) / w.cell), cy = Mathf.FloorToInt((at.y - w.oy) / w.cell);
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if (x >= 0 && y >= 0 && x < w.W && y < w.H && w.water[y * w.W + x] != 0 && shocked.Add(y * w.W + x)) q.Enqueue(y * w.W + x);
            while (q.Count > 0 && shocked.Count < maxCells)
            {
                int i = q.Dequeue(), x = i % w.W;
                void Go(int j) { if (j >= 0 && j < w.water.Length && w.water[j] != 0 && shocked.Add(j)) q.Enqueue(j); }
                if (x > 0) Go(i - 1); if (x < w.W - 1) Go(i + 1); Go(i - w.W); Go(i + w.W);
            }
            if (spots != null)
                foreach (int i in shocked)
                    if (i + w.W >= w.water.Length || w.water[i + w.W] == 0) spots.Add(new Vector2(w.ox + (i % w.W + 0.5f) * w.cell, w.oy + (i / w.W + 1) * w.cell));
            return shocked.Count;
        }

        /// <summary>¿Este punto (o justo al lado) está en la última poza recorrida?</summary>
        public static bool InShocked(Vector2 p, int slack = 1)
        {
            var w = instance; if (w == null || shocked.Count == 0) return false;
            int cx = Mathf.FloorToInt((p.x - w.ox) / w.cell), cy = Mathf.FloorToInt((p.y - w.oy) / w.cell);
            for (int y = cy - slack; y <= cy + slack; y++) for (int x = cx - slack; x <= cx + slack; x++) if (x >= 0 && x < w.W && shocked.Contains(y * w.W + x)) return true;
            return false;
        }
    }
}
