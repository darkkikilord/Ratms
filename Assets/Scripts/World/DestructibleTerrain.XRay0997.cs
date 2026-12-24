using UnityEngine;

namespace Ratms.World
{
    /// <summary>0.99.7 — SOLO PRUEBAS: radiografía de qué sujeta la tierra.</summary>
    public partial class DestructibleTerrain
    {
        /// <summary>Celdas de tierra en el aire que no son isla ni tocan el suelo; y cuántas islas quedan.</summary>
        public (int floating, int islands) TestFloating()
        {
            FlushPending(); RefreshCells();
            var ok = new bool[cw * ch];
            var q = new System.Collections.Generic.Queue<int>();
            for (int x = 0; x < cw; x++) if (cells[x] != 0) { ok[x] = true; q.Enqueue(x); }
            void Flood() { while (q.Count > 0) { int i = q.Dequeue(), x = i % cw; if (x > 0) Go(i - 1); if (x + 1 < cw) Go(i + 1); if (i >= cw) Go(i - cw); if (i + cw < ok.Length) Go(i + cw); } }
            void Go(int j) { if (cells[j] != 0 && !ok[j]) { ok[j] = true; q.Enqueue(j); } }
            Flood();
            int isl = 0, fl = 0;
            for (int i = 0; i < ok.Length; i++) if (cells[i] != 0 && !ok[i] && anchored[i]) { isl++; ok[i] = true; q.Enqueue(i); Flood(); }
            for (int i = 0; i < ok.Length; i++) if (cells[i] != 0 && !ok[i]) fl++;
            return (fl, isl);
        }

        /// <summary>
        ///  Gris = tierra · rojo = anclada (isla o construida) · azul = sin apoyo ·
        ///  verde = colgaba de nacimiento · amarillo = líquida o decorado.
        /// </summary>
        public void TestXRay(string path)
        {
            var snap = TakeSnapshot(Vector2.zero, 0f);
            var d = Support(snap.cells, snap.anchored, snap.allow, cw, ch, 0, 0, 0);
            var tex = new Texture2D(cw, ch, TextureFormat.RGB24, false);
            for (int i = 0; i < cw * ch; i++)
            {
                int x = Mathf.Min(textureWidth - 1, i % cw * Cell + 1), y = Mathf.Min(textureHeight - 1, i / cw * Cell + 1);
                Color c = Color.black;
                if (cells[i] != 0)
                    c = anchored[i] ? Color.red : d[i] == int.MaxValue ? new Color(0.2f, 0.4f, 1f) : allow[i] > Strength ? new Color(0.2f, 0.7f, 0.2f) : Color.gray;
                else if (anchored[i]) c = new Color(0.4f, 0f, 0.4f);
                else if (pixels[y * textureWidth + x].a != 0) c = new Color(0.8f, 0.7f, 0.1f);
                tex.SetPixel(i % cw, i / cw, c);
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
