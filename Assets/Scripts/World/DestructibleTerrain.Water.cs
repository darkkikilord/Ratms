using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.3 — Lo que el AGUA QUIETA (<see cref="WaterPools"/>) necesita saber del
    ///  terreno: si una casilla de <see cref="WaterCell"/>×<see cref="WaterCell"/>
    ///  píxeles está ocupada, y la textura del mapa (el shader recorta con ella el
    ///  agua al píxel exacto).
    /// </summary>
    public partial class DestructibleTerrain
    {
        public const int WaterCell = 4;

        /// <summary>El primer terreno de la escena (null si no hay).</summary>
        public static DestructibleTerrain First => s_all.Count > 0 ? s_all[0] : null;
        public Texture MapTexture => sr != null && sr.sprite != null ? sr.sprite.texture : null;
        public bool HasPixels => pixels != null && pixels.Length > 0;

        /// <summary>
        ///  ¿Está ocupada la casilla de agua? Mira 5 píxeles (4 + el centro); con 2
        ///  basta. La lava y las arenas también cuentan: el agua no se cuela en ellas.
        /// </summary>
        public bool BlocksWater(int cx, int cy)
        {
            int x = cx * WaterCell, y = cy * WaterCell;
            if (x + 3 >= textureWidth || y + 3 >= textureHeight) return false;
            int a = y * textureWidth + x, n = 0;
            if (Filled(a)) n++;
            if (Filled(a + 3)) n++;
            if (Filled(a + 3 * textureWidth)) n++;
            if (Filled(a + 3 * textureWidth + 3)) n++;
            if (Filled(a + textureWidth + 1)) n++;
            return n >= 2;
        }

        /// <summary>¿Es tierra ese píxel del mapa?</summary>
        public bool SolidPx(int x, int y) => Solid(x, y);

        private bool Filled(int i) { byte a = pixels[i].a; return a != 0 && a != DecorAlpha; }
    }
}
