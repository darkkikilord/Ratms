using UnityEngine;

namespace Ratms.World
{
    /// <summary>1.0 — Lo que necesita <see cref="LivingGround"/> para leer el mapa.</summary>
    public partial class DestructibleTerrain
    {
        public int MapWidth => textureWidth;
        public int MapHeight => textureHeight;
        /// <summary>¿Hay tierra ahí? Fuera del mapa, no.</summary>
        private bool SolidOrOut(int x, int y) => y < textureHeight && x >= 0 && x < textureWidth && y >= 0 && IsSolidPixel(pixels[y * textureWidth + x]);
        public Color32 ColorPx(int x, int y) => x < 0 || y < 0 || x >= textureWidth || y >= textureHeight ? default : pixels[y * textureWidth + x];
    }
}
