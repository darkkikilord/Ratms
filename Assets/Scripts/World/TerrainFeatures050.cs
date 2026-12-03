using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.50 — COSAS QUE SE AÑADEN AL TERRENO DESPUÉS DE GENERARLO (justo antes
    ///  de volcarlo a la textura), igual en todos los PCs porque solo dependen
    ///  de la semilla, del clima y del tamaño del mapa (que llegan por red antes
    ///  de generar):
    ///   · HELADA: el mar se congela. Una franja de hielo a la altura del agua,
    ///     en todo lo que sea aire: se anda por encima (resbala) y las
    ///     explosiones la rompen como cualquier tierra.
    /// </summary>
    public static class TerrainFeatures050
    {
        /// <summary>Lo llama <see cref="TerrainGenerator"/> antes de <c>ApplyPixels</c>.</summary>
        public static void Apply(Color32[] px, int w, int h, int seed, DestructibleTerrain terrain)
        {
            if (px == null || terrain == null) return;
            if (Ratms.Networking.WeatherFx.Current == Ratms.Networking.Weather.Helada) FreezeSea(px, w, h, seed, terrain);
        }

        /// <summary>Fila (píxeles) de la superficie del mar en este terreno, o -1 si no hay mar.</summary>
        private static int SeaRow(DestructibleTerrain terrain, int h)
        {
            var sea = WaterDeathZone.Current;
            if (sea == null) sea = Object.FindFirstObjectByType<WaterDeathZone>();
            if (sea == null) return -1;
            float ppu = terrain.PixelsPerUnit;
            int row = Mathf.RoundToInt((sea.SurfaceY - terrain.transform.position.y) * ppu);
            return row >= 0 && row < h ? row : -1;
        }

        private static void FreezeSea(Color32[] px, int w, int h, int seed, DestructibleTerrain terrain)
        {
            int top = SeaRow(terrain, h);
            if (top < 0) return;
            const int thick = 14;
            var rng = new System.Random(seed ^ 0x1CE);
            var ice = new Color32(196, 226, 240, DestructibleTerrain.IceAlpha);
            var iceL = new Color32(232, 246, 255, DestructibleTerrain.IceAlpha);
            var iceD = new Color32(146, 190, 214, DestructibleTerrain.IceAlpha);
            var crack = new Color32(110, 150, 178, DestructibleTerrain.IceAlpha);
            // Grietas: unas cuantas columnas al azar con una raya en zigzag
            var cracks = new System.Collections.Generic.HashSet<int>();
            for (int k = 0; k < w / 40; k++) cracks.Add(rng.Next(w));
            for (int y = Mathf.Max(0, top - thick); y <= Mathf.Min(h - 1, top); y++)
            {
                int depth = top - y;   // 0 = superficie
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (px[i].a != 0) continue;   // solo donde había agua (aire)
                    Color32 c = depth == 0 ? iceL : depth <= 2 ? ice : depth >= thick - 1 ? iceD : ice;
                    if (depth > 2 && ((x * 31 + y * 17) % 29 == 0)) c = iceL;                       // burbujas atrapadas
                    if (cracks.Contains(x + ((depth / 3) % 2 == 0 ? 0 : 1)) && depth > 0) c = crack;  // grieta
                    px[i] = c;
                }
            }
        }
    }
}
