using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>0.99.25 — COLINA: el sitio de la bandera se elige al generar el mapa (llano, seco, cerca del centro y con cielo encima), así no se planta un carro encima.</summary>
    public partial class TerrainGenerator
    {
        /// <summary>Pie de la colina en píxeles (null si no es el modo Colina o el mapa no tiene un sitio decente).</summary>
        public static Vector2Int? HillSpot { get; private set; }

        private void PickHill(bool[] solid)
        {
            HillSpot = null; if (Ratms.Networking.MatchRules.EffectiveGame != Ratms.Networking.GameMode.Colina) return;
            float ppu = PixelsPerUnit; int reach = Mathf.RoundToInt(3f * ppu), step = 4, dry = 60 + Mathf.RoundToInt(1.5f * ppu); float best = float.MaxValue;
            var top = new int[width]; for (int x = 0; x < width; x++) for (int y = height - 1; y >= 0; y--) if (solid[y * width + x]) { top[x] = y; break; }
            for (int x = Mathf.RoundToInt(width * 0.2f); x < width * 0.8f; x += step)
            {
                int y0 = top[x]; if (y0 < dry || y0 > height - Mathf.RoundToInt(5f * ppu)) continue;
                float bump = 0f; int thick = 0; for (int y = y0; y >= 0 && solid[y * width + x]; y--) thick++;
                for (int d = -reach; d <= reach; d += step) { int q = Mathf.Clamp(x + d, 0, width - 1); bump += Mathf.Min(Mathf.Abs(top[q] - y0), 3f * ppu); }
                float cost = bump / (2f * reach / step) / ppu * 3f + Mathf.Abs(x - width * 0.5f) / width * 6f + (thick < 2f * ppu ? 5f : 0f);   // nada de islitas finas
                if (cost < best) { best = cost; HillSpot = new Vector2Int(x, y0); }
            }
        }

        /// <summary>¿Este tramo (px) pisa la colina o un castillo?</summary>
        public static bool Reserved(int x0, int x1)
        {
            if (HillSpot.HasValue && x1 > HillSpot.Value.x - 105 && x0 < HillSpot.Value.x + 105) return true;
            foreach (var f in Forts) if (x1 > f.box.x && x0 < f.box.xMax) return true;
            return false;
        }

        private List<RectInt> KeepOut()
        {
            var l = FortKeepOut(); if (!HillSpot.HasValue) return l; l ??= new List<RectInt>();
            int r = Mathf.RoundToInt(3f * PixelsPerUnit); l.Add(new RectInt(HillSpot.Value.x - r, 0, r * 2, 4000)); return l;
        }
    }
}
