using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.50 — QUÉ TIERRA ESTÁ SUJETA. Las ISLAS FLOTANTES del mapa no se caen nunca:
    ///  al generarlo (<see cref="ComputeAnchors"/>) se apunta qué tierra es "suelo"
    ///  (toca el fondo del mapa) y cuál son islas que flotan de por sí; las celdas de
    ///  esas islas quedan ANCLADAS. También lo que construyen los jugadores.
    ///
    ///  Se trabaja en CELDAS de <see cref="Cell"/>×<see cref="Cell"/> píxeles (sólida si
    ///  tiene algún píxel sólido): mucho más rápido. Cómo se derrumba lo demás está en
    ///  <c>DestructibleTerrain.Slump0996.cs</c>.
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

        /// <summary>
        ///  Al generar el mapa: las islas que flotan de por sí quedan ancladas (no se caen).
        ///  0.99.7: solo las del CIELO (por encima de <paramref name="skyline"/>, el perfil del
        ///  suelo). Un pedrusco suelto dentro de una cueva también "flotaba" y contaba como isla:
        ///  no se caía nunca y sujetaba el cerro entero de encima. Ahora se posa en la cueva.
        /// </summary>
        private void ComputeAnchors(int[] skyline = null)
        {
            if (pixels == null) return;
            settledFrom = int.MaxValue; settledTo = -1;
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
            SettleCaveRocks(skyline);
            MeasureStrength();   // 0.99.6: lo que ya cuelga de nacimiento
        }

        private int settledFrom, settledTo;
        /// <summary>Columnas que han cambiado al posar los pedruscos de las cuevas (to &lt; from = ninguna).</summary>
        public (int from, int to) Settled => (settledFrom, settledTo);

        private void SettleCaveRocks(int[] skyline)
        {
            if (skyline == null || skyline.Length != textureWidth) return;
            var seen = new bool[anchored.Length];
            var fall = new List<int>();
            var one = new List<int>();
            for (int s = 0; s < anchored.Length; s++)
            {
                if (!anchored[s] || seen[s]) continue;
                one.Clear(); one.Add(s); seen[s] = true;
                int above = 0;
                for (int k = 0; k < one.Count; k++)
                {
                    int i = one[k], x = i % cw, y = i / cw;
                    if (y * Cell > skyline[Mathf.Min(textureWidth - 1, x * Cell)]) above++;
                    if (x > 0) Add(i - 1); if (x + 1 < cw) Add(i + 1); if (y > 0) Add(i - cw); if (y + 1 < ch) Add(i + cw);
                }
                if (above * 2 < one.Count || one.Count < 90) fall.AddRange(one);   // y las migas sueltas también caen
            }
            if (fall.Count == 0) return;
            foreach (int i in fall)
            {
                anchored[i] = false;
                int x = i % cw * Cell;
                if (x < settledFrom) settledFrom = x; if (x + Cell > settledTo) settledTo = Mathf.Min(textureWidth - 1, x + Cell);
            }
            fall.Sort();
            NoteAllCells();
            var plan = PlanCollapse(Vector2.zero, 0f, fall);
            held = null;
            newMap = true;
            slump = plan; plan.next = 0;
            SettleSlump(float.MaxValue);
            newMap = false;

            void Add(int j) { if (anchored[j] && !seen[j]) { seen[j] = true; one.Add(j); } }
        }
        private bool newMap;

        // Lo construido (sacos, espuma) ancla SOLO las celdas que rellena: antes anclaba toda su
        // caja, tierra natural incluida, y un cerro con espuma encima no se caía nunca.
        private readonly HashSet<int> builtCells = new();
        private void Built(int x, int y) => builtCells.Add(y / Cell * cw + x / Cell);
        private void AnchorBuilt()
        {
            if (anchored != null) foreach (int i in builtCells) if (i < anchored.Length) anchored[i] = true;
            builtCells.Clear();
        }

        /// <summary>Píxeles de tierra que cae del techo (derrumbe de cueva, <see cref="FillRubble"/>).</summary>
        public class Chunk
        {
            public int x0, y0, w, h;          // caja en píxeles
            public Color32[] colors;          // w × h (transparentes los que no son del trozo)
            public List<int> pixels = new();  // índices en la textura
        }

        /// <summary>
        ///  Ancla un rectángulo entero (píxeles, caja incluida). Para las plataformas
        ///  de las pruebas; lo que construyen los jugadores va con <see cref="AnchorBuilt"/>.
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
