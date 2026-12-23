using UnityEngine;

namespace Ratms.World
{
    /// <summary>0.99.5 — Borde de los cráteres, para ponerlo AL ROJO (<see cref="CraterGlow"/>). Solo lee y tizna: no quita ni pone tierra.</summary>
    public partial class DestructibleTerrain
    {
        public class Rim
        {
            public DestructibleTerrain terrain;
            public Color32[] map;        // si el terreno estrena mapa, este borde ya no existe
            public int x0, y0, w, h, hot, ice;
            public byte[] heat;          // 0..255 por píxel
            public Vector2 origin;       // esquina de abajo a la izquierda, en el mundo
        }

        /// <summary>
        ///  Los píxeles de tierra que dan al aire cerca de una explosión, con su calor
        ///  (más cuanto más al borde y más cerca del centro). null si no hay ninguno.
        /// </summary>
        public static Rim CollectRim(Vector2 at, float radius, int depth = 5)
        {
            foreach (var t in s_all)
            {
                if (t == null || t.pixels == null) continue;
                Vector3 l = t.transform.InverseTransformPoint(at);
                int cx = Mathf.RoundToInt(l.x * t.pixelsPerUnit), cy = Mathf.RoundToInt(l.y * t.pixelsPerUnit);
                int r = Mathf.CeilToInt(radius * 1.2f * t.pixelsPerUnit);
                int xa = Mathf.Max(0, cx - r), xb = Mathf.Min(t.textureWidth - 1, cx + r);
                int ya = Mathf.Max(0, cy - r), yb = Mathf.Min(t.textureHeight - 1, cy + r);
                if (xa >= xb || ya >= yb) continue;
                var rim = new Rim { terrain = t, map = t.pixels, x0 = xa, y0 = ya, w = xb - xa + 1, h = yb - ya + 1 };
                rim.heat = new byte[rim.w * rim.h];
                float near = r * 0.72f, far = r;

                void Hot(int x, int y, int d)
                {
                    float dist = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    byte v = (byte)(255f * (1f - d / (depth + 1f)) * (1f - Mathf.InverseLerp(near, far, dist)));
                    int k = (y - ya) * rim.w + x - xa;
                    if (v <= rim.heat[k]) return;
                    if (rim.heat[k] == 0) { rim.hot++; if (t.pixels[y * t.textureWidth + x].a == IceAlpha) rim.ice++; }
                    rim.heat[k] = v;
                }
                // Donde se pasa de aire a tierra (por filas y por columnas), se calientan unos píxeles hacia dentro
                for (int y = ya; y <= yb; y++)
                {
                    int row = y * t.textureWidth;
                    bool was = IsSolidPixel(t.pixels[row + xa]);
                    for (int x = xa + 1; x <= xb; x++)
                    {
                        bool now = IsSolidPixel(t.pixels[row + x]);
                        if (now != was)
                            for (int d = 0; d < depth; d++)
                            {
                                int xx = now ? x + d : x - 1 - d;
                                if (xx < xa || xx > xb || !IsSolidPixel(t.pixels[row + xx])) break;
                                Hot(xx, y, d);
                            }
                        was = now;
                    }
                }
                for (int x = xa; x <= xb; x++)
                {
                    bool was = IsSolidPixel(t.pixels[ya * t.textureWidth + x]);
                    for (int y = ya + 1; y <= yb; y++)
                    {
                        bool now = IsSolidPixel(t.pixels[y * t.textureWidth + x]);
                        if (now != was)
                            for (int d = 0; d < depth; d++)
                            {
                                int yy = now ? y + d : y - 1 - d;
                                if (yy < ya || yy > yb || !IsSolidPixel(t.pixels[yy * t.textureWidth + x])) break;
                                Hot(x, yy, d);
                            }
                        was = now;
                    }
                }
                if (rim.hot < 12) continue;
                rim.origin = t.transform.TransformPoint(new Vector3(xa / t.pixelsPerUnit, ya / t.pixelsPerUnit, 0f));
                return rim;
            }
            return null;
        }

        /// <summary>Se enfría lo que ya no es tierra (otra explosión, un derrumbe). ¿Ha cambiado algo?</summary>
        public static bool RefreshRim(Rim rim)
        {
            var t = rim.terrain;
            if (t == null || t.pixels == null || t.pixels != rim.map || rim.x0 + rim.w > t.textureWidth || rim.y0 + rim.h > t.textureHeight) { rim.hot = 0; return true; }
            bool changed = false;
            for (int k = 0; k < rim.heat.Length; k++)
            {
                if (rim.heat[k] == 0 || IsSolidPixel(t.pixels[(rim.y0 + k / rim.w) * t.textureWidth + rim.x0 + k % rim.w])) continue;
                rim.heat[k] = 0; rim.hot--; changed = true;
            }
            return changed;
        }

        /// <summary>Deja el borde TIZNADO (solo el color; cada PC el suyo, como la sangre).</summary>
        public static void CharRim(Rim rim, float strength)
        {
            var t = rim.terrain;
            if (t == null || t.pixels == null) return;
            for (int k = 0; k < rim.heat.Length; k++)
            {
                if (rim.heat[k] == 0) continue;
                int i = (rim.y0 + k / rim.w) * t.textureWidth + rim.x0 + k % rim.w;
                var c = t.pixels[i];
                if (!IsSolidPixel(c)) continue;
                float m = strength * rim.heat[k] / 255f;
                t.pixels[i] = new Color32((byte)Mathf.Lerp(c.r, 26, m), (byte)Mathf.Lerp(c.g, 20, m), (byte)Mathf.Lerp(c.b, 20, m), c.a);
            }
            t.visualDirty = true;
        }
    }
}
