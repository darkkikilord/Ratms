using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.51 — LAS CUEVAS SE DERRUMBAN. Para que nadie se quede escondido en
    ///  una mina o en una cueva toda la partida: la rata que tiene TECHO encima
    ///  se arriesga a que le caiga la tierra de arriba (<see cref="FillRubble"/>)
    ///  y se quede SEPULTADA en un hueco del tamaño de su cuerpo (pierde vida
    ///  cada turno hasta que salga cavando, a explosiones o teletransportándose).
    ///  Como la espuma y los sacos: solo rellena aire y cada PC lo hace igual.
    /// </summary>
    public partial class DestructibleTerrain
    {
        /// <summary>Orden de dibujo del terreno (para poner cosas justo detrás).</summary>
        public int RendererSortingOrder => sr != null ? sr.sortingOrder : (GetComponent<SpriteRenderer>()?.sortingOrder ?? 0);

        /// <summary>¿Hay tierra encima del cuerpo (en el centro y a los dos lados) a menos de <paramref name="maxUp"/>?</summary>
        public static bool IsRoofedAtWorld(Vector2 body, float halfWidth, float maxUp = 7f)
        {
            if (IsSolidAtWorld(body)) return false;
            for (int k = -1; k <= 1; k++)
            {
                Vector2 p = body + new Vector2(k * halfWidth, 0f);
                bool hit = false;
                for (float d = 0.3f; d <= maxUp; d += 0.08f)
                {
                    Vector2 q = p + Vector2.up * d;
                    if (!IsSolidAtWorld(q)) continue;
                    // Islas flotantes y lo construido (sacos, espuma) NO son techo de cueva
                    if (IsAnchoredAtWorld(q)) return false;
                    hit = true; break;
                }
                if (!hit) return false;
            }
            return true;
        }

        /// <summary>¿Ese punto es de una isla flotante o de algo construido? (celda anclada)</summary>
        public static bool IsAnchoredAtWorld(Vector2 world)
        {
            for (int i = 0; i < s_all.Count; i++)
            {
                var t = s_all[i];
                if (t == null || t.pixels == null || t.anchored == null) continue;
                Vector3 lc = t.transform.InverseTransformPoint(world);
                int px = Mathf.FloorToInt(lc.x * t.pixelsPerUnit), py = Mathf.FloorToInt(lc.y * t.pixelsPerUnit);
                if (px < 0 || py < 0 || px >= t.textureWidth || py >= t.textureHeight) continue;
                int cx = px / Cell, cy = py / Cell;
                if (cx >= t.cw || cy >= t.ch) return false;
                return t.anchored[cy * t.cw + cx];
            }
            return false;
        }

        /// <summary>
        ///  Celdas de aire conectadas a ese punto, sin pasar de <paramref name="cap"/>.
        ///  Si da menos que el tope, la rata está ENCERRADA en un hueco pequeño.
        /// </summary>
        public static int AirPocketCells(Vector2 world, int cap)
        {
            for (int i = 0; i < s_all.Count; i++)
            {
                var t = s_all[i];
                if (t == null || t.pixels == null) continue;
                Vector3 lc = t.transform.InverseTransformPoint(world);
                int px = Mathf.FloorToInt(lc.x * t.pixelsPerUnit), py = Mathf.FloorToInt(lc.y * t.pixelsPerUnit);
                if (px < 0 || py < 0 || px >= t.textureWidth || py >= t.textureHeight) continue;
                return t.AirFlood(px / Cell, py / Cell, cap);
            }
            return cap;
        }

        private int AirFlood(int sx, int sy, int cap)
        {
            int w = (textureWidth + Cell - 1) / Cell, h = (textureHeight + Cell - 1) / Cell;
            var seen = new HashSet<int>();
            var q = new Queue<int>();
            if (CellSolid(sx, sy)) return 0;
            seen.Add(sy * w + sx); q.Enqueue(sy * w + sx);
            while (q.Count > 0)
            {
                int i = q.Dequeue(); int x = i % w, y = i / w;
                // Tocar el borde del mapa = está al aire libre
                if (x == 0 || y == 0 || x == w - 1 || y == h - 1) return cap;
                if (seen.Count >= cap) return cap;
                Visit(x + 1, y); Visit(x - 1, y); Visit(x, y + 1); Visit(x, y - 1);
            }
            return seen.Count;

            void Visit(int nx, int ny)
            {
                int j = ny * w + nx;
                if (seen.Contains(j) || CellSolid(nx, ny)) return;
                seen.Add(j); q.Enqueue(j);
            }
        }

        /// <summary>
        ///  Tierra que cae del techo: rellena el aire con techo encima dentro de
        ///  un círculo, menos la caja <paramref name="keepMin"/>–<paramref name="keepMax"/>
        ///  (el hueco de la rata, para que quede sepultada y no "dentro" de la tierra).
        /// </summary>
        public Chunk FillRubble(Vector2 center, float worldR, Vector2 keepMin, Vector2 keepMax, bool apply = true)
        {
            if (pixels == null || worldR <= 0f) return null;
            if (apply) FlushPending();
            var outIdx = new List<int>(); var outCol = new List<Color32>();
            Vector3 lc = transform.InverseTransformPoint(center);
            int cx = Mathf.RoundToInt(lc.x * pixelsPerUnit), cy = Mathf.RoundToInt(lc.y * pixelsPerUnit);
            int r = Mathf.Max(1, Mathf.RoundToInt(worldR * pixelsPerUnit));
            Vector3 k0 = transform.InverseTransformPoint(keepMin), k1 = transform.InverseTransformPoint(keepMax);
            int kx0 = Mathf.FloorToInt(k0.x * pixelsPerUnit), ky0 = Mathf.FloorToInt(k0.y * pixelsPerUnit);
            int kx1 = Mathf.CeilToInt(k1.x * pixelsPerUnit), ky1 = Mathf.CeilToInt(k1.y * pixelsPerUnit);
            int x0 = Mathf.Max(0, cx - r), x1 = Mathf.Min(textureWidth - 1, cx + r);
            int y0 = Mathf.Max(0, cy - r), y1 = Mathf.Min(textureHeight - 1, cy + r);
            int roofScan = Mathf.RoundToInt(8f * pixelsPerUnit);

            // Color de la tierra: la del techo que hay justo encima (igual en todos los PCs)
            Color32 baseCol = new Color32(118, 86, 56, 255);
            for (int y = cy; y < Mathf.Min(textureHeight, cy + roofScan); y++)
            {
                var p = pixels[y * textureWidth + Mathf.Clamp(cx, 0, textureWidth - 1)];
                if (IsSolidPixel(p) && p.a == 255) { baseCol = p; break; }
            }

            int r2 = r * r;
            for (int x = x0; x <= x1; x++)
            {
                // De arriba abajo: debajo de la primera tierra que encontramos, hay techo
                bool roofed = false;
                for (int y = Mathf.Min(textureHeight - 1, y1 + roofScan); y > y1; y--)
                    if (IsSolidPixel(pixels[y * textureWidth + x])) { roofed = true; break; }
                for (int y = y1; y >= y0; y--)
                {
                    int idx = y * textureWidth + x;
                    if (IsSolidPixel(pixels[idx])) { roofed = true; continue; }
                    if (!roofed) continue;
                    int dx = x - cx, dy = y - cy;
                    int wob = ((x * 73856093) ^ (y * 19349663)) & 7;
                    if (dx * dx + dy * dy > r2 + wob * r) continue;
                    if (x >= kx0 && x <= kx1 && y >= ky0 && y <= ky1) continue;   // el hueco de la rata
                    if (pixels[idx].a != 0) continue;   // lava, arenas, decoración: no se pisan
                    int n = ((x * 31 + y * 17) ^ (x * y)) % 9;
                    float f = n < 2 ? 0.72f : n < 5 ? 0.86f : 1f;
                    if (((x * 13 + y * 29) % 19) == 0) f = 0.6f;   // piedrecitas
                    outIdx.Add(idx);
                    outCol.Add(new Color32((byte)(baseCol.r * f), (byte)(baseCol.g * f), (byte)(baseCol.b * f), 255));
                }
            }
            if (outIdx.Count == 0) return null;
            var ch2 = new Chunk();
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            foreach (int i in outIdx)
            {
                int x = i % textureWidth, y = i / textureWidth;
                if (x < minX) minX = x; if (x > maxX) maxX = x;
                if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            ch2.x0 = minX; ch2.y0 = minY; ch2.w = maxX - minX + 1; ch2.h = maxY - minY + 1;
            ch2.colors = new Color32[ch2.w * ch2.h];
            for (int k = 0; k < outIdx.Count; k++)
            {
                int i = outIdx[k], x = i % textureWidth, y = i / textureWidth;
                ch2.colors[(y - minY) * ch2.w + (x - minX)] = outCol[k];
                ch2.pixels.Add(i);
                if (apply) pixels[i] = outCol[k];
            }
            if (apply)
            {
                MarkSolidChanged(x0, y0, x1, y1);
                dirty = true;
            }
            return ch2;
        }

        /// <summary>Dónde quedaría la tierra del derrumbe (sin ponerla): para dibujarla cayendo.</summary>
        public static Chunk PreviewRubble(Vector2 center, float worldR, Vector2 keepMin, Vector2 keepMax, out DestructibleTerrain on)
        {
            on = null;
            for (int i = 0; i < s_all.Count; i++)
                if (s_all[i] != null) { on = s_all[i]; return s_all[i].FillRubble(center, worldR, keepMin, keepMax, apply: false); }
            return null;
        }

        public static void FillRubbleAll(Vector2 center, float worldR, Vector2 keepMin, Vector2 keepMax)
        {
            for (int i = s_all.Count - 1; i >= 0; i--)
                if (s_all[i] != null) s_all[i].FillRubble(center, worldR, keepMin, keepMax);
        }
    }
}
