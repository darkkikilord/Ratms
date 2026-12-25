using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>0.99.24 — Un montoncito de tierra suelta (lo que saca la pala). Como los sacos: solo rellena aire y cada PC lo hace igual.</summary>
    public partial class DestructibleTerrain
    {
        /// <param name="foot">Su pie, en el suelo.</param>
        public void FillMound(Vector2 foot, float worldW, float worldH)
        {
            if (pixels == null) return;
            FlushPending(); Vector3 lc = transform.InverseTransformPoint(foot); int cx = Mathf.RoundToInt(lc.x * pixelsPerUnit), cy = Mathf.RoundToInt(lc.y * pixelsPerUnit), hw = Mathf.RoundToInt(worldW * pixelsPerUnit * 0.5f), hh = Mathf.RoundToInt(worldH * pixelsPerUnit);
            Color32 dirt = MoundDirt(cx, cy, hw);
            int x0 = Mathf.Max(0, cx - hw), x1 = Mathf.Min(textureWidth - 1, cx + hw), y0 = Mathf.Max(0, cy - hh), y1 = Mathf.Min(textureHeight - 1, cy + hh);
            for (int x = x0; x <= x1; x++)
            {
                float u = (x - cx) / (float)hw, top = hh * (1f - u * u) * (0.86f + 0.24f * Pix.Hash(x / 3, 7, 24)); bool touched = false, crust = false;
                for (int y = y0; y <= Mathf.Min(y1, cy + (int)top); y++)
                {
                    int i = y * textureWidth + x; if (IsSolidPixel(pixels[i])) { touched = true; continue; } if (!touched) continue;   // desde el suelo hacia arriba: nunca en el aire
                    if (!crust) { crust = true; int deep = 1 + (int)(12f * (1f - u * u) * (0.55f + 0.6f * Pix.Hash(x / 3, 11, 27))); for (int d = 1; d <= deep && y - d > 0; d++) { int j = i - d * textureWidth; if (!IsSolidPixel(pixels[j])) break; float q = Pix.Hash(x / 2, (y - d) / 2, 25) > 0.72f ? 0.68f : 0.8f; pixels[j] = new Color32((byte)(dirt.r * q), (byte)(dirt.g * q), (byte)(dirt.b * q), pixels[j].a); } }   // 0.99.25: la hierba queda enterrada
                    float k = y > cy + top - 1.5f ? 1.12f : Pix.Hash(x / 2, y / 2, 25) > 0.72f ? 0.68f : 0.86f; pixels[i] = new Color32((byte)Mathf.Min(255f, dirt.r * k), (byte)Mathf.Min(255f, dirt.g * k), (byte)Mathf.Min(255f, dirt.b * k), 255);
                }
            }
            MarkSolidChanged(x0, y0, x1, y1); dirty = true;
        }
        /// <summary>0.99.25: el color medio de la tierra de debajo, sin contar la hierba, las sombras ni las piedras sueltas.</summary>
        private Color32 MoundDirt(int cx, int cy, int hw)
        {
            float r = 0f, g = 0f, b = 0f; int n = 0;
            for (int x = Mathf.Max(0, cx - hw); x <= Mathf.Min(textureWidth - 1, cx + hw); x += 3)
                for (int y = Mathf.Min(textureHeight - 1, cy - 10); y > Mathf.Max(0, cy - 60); y -= 3)
                {
                    var q = pixels[y * textureWidth + x]; if (!IsSolidPixel(q) || q.r + q.g + q.b < 170 || q.g > q.r) continue;
                    r += q.r; g += q.g; b += q.b; n++;
                }
            return n < 12 ? new Color32(118, 86, 56, 255) : new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
        }
        public static void FillMoundAll(Vector2 foot, float w, float h) { for (int i = s_all.Count - 1; i >= 0; i--) if (s_all[i] != null) s_all[i].FillMound(foot, w, h); }
    }
}
