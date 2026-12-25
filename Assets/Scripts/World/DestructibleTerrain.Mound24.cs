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
            Color32 dirt = new(118, 86, 56, 255); for (int y = cy; y > Mathf.Max(0, cy - 24); y--) { var q = pixels[y * textureWidth + Mathf.Clamp(cx, 0, textureWidth - 1)]; if (IsSolidPixel(q) && q.a == 255 && cy - y > 8) { dirt = q; break; } }
            int x0 = Mathf.Max(0, cx - hw), x1 = Mathf.Min(textureWidth - 1, cx + hw), y0 = Mathf.Max(0, cy - hh), y1 = Mathf.Min(textureHeight - 1, cy + hh);
            for (int x = x0; x <= x1; x++)
            {
                float u = (x - cx) / (float)hw, top = hh * (1f - u * u) * (0.86f + 0.24f * Pix.Hash(x / 3, 7, 24)); bool touched = false;
                for (int y = y0; y <= Mathf.Min(y1, cy + (int)top); y++)
                {
                    int i = y * textureWidth + x; if (IsSolidPixel(pixels[i])) { touched = true; continue; } if (!touched) continue;   // desde el suelo hacia arriba: nunca en el aire
                    float k = y > cy + top - 1.5f ? 1.12f : Pix.Hash(x / 2, y / 2, 25) > 0.72f ? 0.68f : 0.86f; pixels[i] = new Color32((byte)Mathf.Min(255f, dirt.r * k), (byte)Mathf.Min(255f, dirt.g * k), (byte)Mathf.Min(255f, dirt.b * k), 255);
                }
            }
            MarkSolidChanged(x0, y0, x1, y1); dirty = true;
        }
        public static void FillMoundAll(Vector2 foot, float w, float h) { for (int i = s_all.Count - 1; i >= 0; i--) if (s_all[i] != null) s_all[i].FillMound(foot, w, h); }
    }
}
