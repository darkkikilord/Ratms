using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.50 — TERRENO QUE SE DESPLOMA. Si una explosión deja un trozo de tierra
    ///  colgando sin nada que lo sujete, se cae (y aplasta lo que pille).
    ///
    ///  ⚠ Las ISLAS FLOTANTES del mapa no se caen nunca: al generar el mapa
    ///  (<see cref="ComputeAnchors"/>) se apunta qué tierra es "suelo" (toca el
    ///  fondo del mapa) y qué tierra son islas que flotan de por sí (no lo toca);
    ///  las celdas de esas islas quedan ANCLADAS. Un trozo solo se cae si al
    ///  buscar por la tierra conectada no llega ni al fondo ni a una celda
    ///  anclada.
    ///
    ///  Se trabaja en CELDAS de <see cref="Cell"/>×<see cref="Cell"/> píxeles
    ///  (una celda es sólida si tiene algún píxel sólido): mucho más rápido.
    ///  El servidor decide (<see cref="FindFloating"/>) y todos los PCs quitan
    ///  y vuelven a poner los mismos píxeles (<see cref="LiftChunk"/> /
    ///  <see cref="DropChunk"/>), en el mismo orden que el resto de agujeros.
    /// </summary>
    public partial class DestructibleTerrain
    {
        public const int Cell = 3;
        private bool[] anchored;
        private int cw, ch;

        private bool CellSolid(int cx, int cy)
        {
            int x0 = cx * Cell, y0 = cy * Cell;
            int x1 = Mathf.Min(textureWidth, x0 + Cell), y1 = Mathf.Min(textureHeight, y0 + Cell);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                    if (IsSolidPixel(pixels[y * textureWidth + x])) return true;
            return false;
        }

        /// <summary>Al generar el mapa: las islas que flotan de por sí quedan ancladas (no se caen).</summary>
        private void ComputeAnchors()
        {
            if (pixels == null) return;
            cw = (textureWidth + Cell - 1) / Cell;
            ch = (textureHeight + Cell - 1) / Cell;
            var solid = new bool[cw * ch];
            for (int cy = 0; cy < ch; cy++)
                for (int cx = 0; cx < cw; cx++)
                    solid[cy * cw + cx] = CellSolid(cx, cy);
            // Todo lo que llega al fondo desde el fondo = suelo
            var ground = new bool[cw * ch];
            var q = new Queue<int>();
            for (int cx = 0; cx < cw; cx++) if (solid[cx]) { ground[cx] = true; q.Enqueue(cx); }
            while (q.Count > 0)
            {
                int i = q.Dequeue(); int x = i % cw, y = i / cw;
                void Try(int nx, int ny)
                {
                    if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) return;
                    int j = ny * cw + nx;
                    if (!solid[j] || ground[j]) return;
                    ground[j] = true; q.Enqueue(j);
                }
                Try(x + 1, y); Try(x - 1, y); Try(x, y + 1); Try(x, y - 1);
            }
            // Lo sólido que NO es suelo = islas flotantes de por sí → ancladas
            anchored = new bool[cw * ch];
            for (int i = 0; i < anchored.Length; i++) anchored[i] = solid[i] && !ground[i];
        }

        /// <summary>
        ///  (Servidor) Busca trozos que hayan quedado colgando cerca de un
        ///  agujero. Devuelve una celda de cada trozo (para que todos lo
        ///  encuentren igual) y su tamaño en celdas.
        /// </summary>
        public List<(Vector2Int seed, int cells)> FindFloating(Vector2 worldPos, float worldRadius)
        {
            var result = new List<(Vector2Int, int)>();
            if (pixels == null || anchored == null) return result;
            Vector3 lc = transform.InverseTransformPoint(worldPos);
            int r = Mathf.CeilToInt((worldRadius * 1.6f + 0.5f) * pixelsPerUnit / Cell) + 2;
            int ccx = Mathf.RoundToInt(lc.x * pixelsPerUnit / Cell), ccy = Mathf.RoundToInt(lc.y * pixelsPerUnit / Cell);
            var seen = new HashSet<int>();
            for (int cy = Mathf.Max(0, ccy - r); cy <= Mathf.Min(ch - 1, ccy + r); cy++)
                for (int cx = Mathf.Max(0, ccx - r); cx <= Mathf.Min(cw - 1, ccx + r); cx++)
                {
                    int i = cy * cw + cx;
                    if (seen.Contains(i) || !CellSolid(cx, cy)) continue;
                    var comp = Flood(cx, cy, 40000, out bool held);
                    foreach (int j in comp) seen.Add(j);
                    if (!held) result.Add((new Vector2Int(cx, cy), comp.Count));
                }
            return result;
        }

        /// <summary>Celdas sólidas conectadas a (cx, cy). <paramref name="held"/> = toca el fondo o una isla anclada (o es enorme).</summary>
        private List<int> Flood(int cx, int cy, int cap, out bool held)
        {
            held = false;
            var comp = new List<int>();
            var visited = new HashSet<int>();
            var q = new Queue<int>();
            int s = cy * cw + cx;
            visited.Add(s); q.Enqueue(s);
            while (q.Count > 0)
            {
                int i = q.Dequeue(); int x = i % cw, y = i / cw;
                comp.Add(i);
                if (y == 0 || anchored[i]) held = true;
                if (comp.Count >= cap) { held = true; break; }
                if (x + 1 < cw) Visit(i + 1); if (x > 0) Visit(i - 1);
                if (y + 1 < ch) Visit(i + cw); if (y > 0) Visit(i - cw);
            }
            return comp;

            void Visit(int j)
            {
                if (visited.Contains(j)) return;
                int jx = j % cw, jy = j / cw;
                if (!CellSolid(jx, jy)) return;
                visited.Add(j); q.Enqueue(j);
            }
        }

        /// <summary>Píxeles de un trozo suelto (los encuentra cualquier PC desde la misma celda).</summary>
        public class Chunk
        {
            public int x0, y0, w, h;          // caja en píxeles
            public Color32[] colors;          // w × h (transparentes los que no son del trozo)
            public List<int> pixels = new();  // índices en la textura
        }

        /// <summary>
        ///  (Todos) Quita el trozo de la tierra y lo devuelve (para dibujarlo
        ///  cayendo). Si <paramref name="dropPx"/> es 0 solo lo calcula.
        /// </summary>
        public Chunk LiftChunk(Vector2Int seedCell)
        {
            if (pixels == null || anchored == null) return null;
            FlushPending();   // 0.80
            if (seedCell.x < 0 || seedCell.y < 0 || seedCell.x >= cw || seedCell.y >= ch || !CellSolid(seedCell.x, seedCell.y)) return null;
            var comp = Flood(seedCell.x, seedCell.y, 40000, out _);
            var ch2 = new Chunk();
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            foreach (int c in comp)
            {
                int cx = c % cw, cy = c / cw;
                for (int y = cy * Cell; y < Mathf.Min(textureHeight, cy * Cell + Cell); y++)
                    for (int x = cx * Cell; x < Mathf.Min(textureWidth, cx * Cell + Cell); x++)
                    {
                        int i = y * textureWidth + x;
                        if (!IsSolidPixel(pixels[i])) continue;
                        ch2.pixels.Add(i);
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
            }
            if (ch2.pixels.Count == 0) return null;
            ch2.x0 = minX; ch2.y0 = minY; ch2.w = maxX - minX + 1; ch2.h = maxY - minY + 1;
            ch2.colors = new Color32[ch2.w * ch2.h];
            foreach (int i in ch2.pixels)
            {
                int x = i % textureWidth, y = i / textureWidth;
                ch2.colors[(y - minY) * ch2.w + (x - minX)] = pixels[i];
                pixels[i] = new Color32(0, 0, 0, 0);
            }
            MarkSolidChanged(minX, minY, maxX, maxY);
            dirty = true;
            return ch2;
        }

        /// <summary>
        ///  (Servidor, ANTES de quitarlo) ¿Cuántos píxeles cae el trozo hasta
        ///  apoyarse? -1 = se sale del mapa (al mar).
        /// </summary>
        public int FallDistance(Vector2Int seedCell)
        {
            if (pixels == null || anchored == null) return 0;
            var comp = Flood(seedCell.x, seedCell.y, 40000, out _);
            var mine = new HashSet<int>();
            foreach (int c in comp)
            {
                int cx = c % cw, cy = c / cw;
                for (int y = cy * Cell; y < Mathf.Min(textureHeight, cy * Cell + Cell); y++)
                    for (int x = cx * Cell; x < Mathf.Min(textureWidth, cx * Cell + Cell); x++)
                    {
                        int i = y * textureWidth + x;
                        if (IsSolidPixel(pixels[i])) mine.Add(i);
                    }
            }
            int best = int.MaxValue;
            foreach (int i in mine)
            {
                int x = i % textureWidth, y = i / textureWidth;
                if (y > 0 && mine.Contains(i - textureWidth)) continue;   // solo los píxeles de abajo del trozo
                int d = 0;
                for (int yy = y - 1; yy >= 0; yy--, d++)
                {
                    int j = yy * textureWidth + x;
                    if (IsSolidPixel(pixels[j]) && !mine.Contains(j)) break;
                    if (yy == 0) { d = int.MaxValue; break; }
                }
                if (d < best) best = d;
                if (best == 0) break;
            }
            return best == int.MaxValue ? -1 : best;
        }

        /// <summary>(Todos) Vuelve a poner el trozo <paramref name="dropPx"/> píxeles más abajo.</summary>
        public void DropChunk(Chunk c, int dropPx)
        {
            if (c == null || pixels == null || dropPx < 0) return;
            FlushPending();   // 0.80
            for (int y = 0; y < c.h; y++)
                for (int x = 0; x < c.w; x++)
                {
                    var col = c.colors[y * c.w + x];
                    if (col.a == 0) continue;
                    int tx = c.x0 + x, ty = c.y0 + y - dropPx;
                    if (tx < 0 || ty < 0 || tx >= textureWidth || ty >= textureHeight) continue;
                    int i = ty * textureWidth + tx;
                    if (IsSolidPixel(pixels[i])) continue;
                    pixels[i] = col;
                }
            MarkSolidChanged(c.x0, Mathf.Max(0, c.y0 - dropPx), c.x0 + c.w, c.y0 + c.h);
            dirty = true;
        }

        /// <summary>
        ///  Lo que construyen los jugadores (sacos, pasarelas, espuma) queda
        ///  ANCLADO como una isla: un puente de sacos no se cae porque exploten
        ///  cosas al lado. (Píxeles, caja incluida.)
        /// </summary>
        public void AnchorPixelRect(int x0, int y0, int x1, int y1)
        {
            if (anchored == null) return;
            for (int cy = Mathf.Max(0, y0 / Cell); cy <= Mathf.Min(ch - 1, y1 / Cell); cy++)
                for (int cx = Mathf.Max(0, x0 / Cell); cx <= Mathf.Min(cw - 1, x1 / Cell); cx++)
                    anchored[cy * cw + cx] = true;
        }

        /// <summary>Esquina inferior izquierda del trozo en el mundo.</summary>
        public Vector2 ChunkWorldMin(Chunk c) => (Vector2)transform.position + new Vector2(c.x0, c.y0) / pixelsPerUnit;
    }
}
