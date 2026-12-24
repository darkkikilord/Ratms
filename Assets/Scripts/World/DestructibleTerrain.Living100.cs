using UnityEngine;

namespace Ratms.World
{
    /// <summary>1.0 — Lo que necesita <see cref="LivingGround"/> para leer el mapa.</summary>
    public partial class DestructibleTerrain
    {
        public int MapWidth => textureWidth;
        public int MapHeight => textureHeight;
        public Color32 ColorPx(int x, int y) => x < 0 || y < 0 || x >= textureWidth || y >= textureHeight ? default : pixels[y * textureWidth + x];
    }
}
