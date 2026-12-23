using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.95 — MAPA DE REFERENCIA: qué píxeles son tierra, comprimido por tramos
    ///  (fila a fila: cuántos de aire, cuántos de tierra, cuántos de aire...).
    ///  Si un PC acaba con el mapa distinto al del anfitrión, recibe esto y lo
    ///  copia: lo que sobra se vacía y lo que falta se rellena con escombro.
    /// </summary>
    public partial class DestructibleTerrain
    {
        /// <summary>Máscara de tierra del primer terreno, comprimida. null si no hay terreno.</summary>
        public static byte[] SolidMaskRle()
        {
            var t = s_all.Count > 0 ? s_all[0] : null;
            if (t == null || t.pixels == null) return null;
            t.FlushPending();
            var o = new List<byte>(64 * 1024);
            void U16(int v) { o.Add((byte)(v & 255)); o.Add((byte)(v >> 8)); }
            U16(t.textureWidth); U16(t.textureHeight);
            for (int y = 0; y < t.textureHeight; y++)
            {
                int row = y * t.textureWidth, x = 0;
                bool solid = false;   // cada fila empieza contando aire
                while (x < t.textureWidth)
                {
                    int run = 0;
                    while (x < t.textureWidth && IsSolidPixel(t.pixels[row + x]) == solid && run < 65535) { x++; run++; }
                    U16(run);
                    solid = !solid;
                }
            }
            return o.ToArray();
        }

        /// <summary>Aplica la máscara del anfitrión. Devuelve cuántos píxeles ha corregido (-1 si no encaja).</summary>
        public static int ApplySolidMaskRle(byte[] rle)
        {
            var t = s_all.Count > 0 ? s_all[0] : null;
            if (t == null || t.pixels == null || rle == null || rle.Length < 4) return -1;
            int k = 0;
            int U16() { int v = rle[k] | (rle[k + 1] << 8); k += 2; return v; }
            int w = U16(), h = U16();
            if (w != t.textureWidth || h != t.textureHeight) return -1;
            t.FlushPending();
            int fixedPx = 0;
            var rubble = new Color32(96, 78, 62, 255);
            for (int y = 0; y < h; y++)
            {
                int row = y * w, x = 0;
                bool solid = false;
                while (x < w && k + 1 < rle.Length)
                {
                    int run = U16();
                    for (int i = 0; i < run && x < w; i++, x++)
                    {
                        int idx = row + x;
                        bool now = IsSolidPixel(t.pixels[idx]);
                        if (now == solid) continue;
                        fixedPx++;
                        if (!solid) t.pixels[idx] = default;
                        else
                        {
                            // Color del vecino de tierra más cercano en la fila (o escombro)
                            var c = rubble;
                            if (x > 0 && IsSolidPixel(t.pixels[idx - 1])) c = t.pixels[idx - 1];
                            c.a = 255;
                            t.pixels[idx] = c;
                        }
                    }
                    solid = !solid;
                }
            }
            if (fixedPx > 0)
            {
                t.solidChangedAll = true;
                t.dirty = true;
                // 0.99.6: las islas y lo que colgaba son los del mapa recién hecho (el mismo en todos los PCs)
                if (t.anchored == null) t.ComputeAnchors(); else t.ClearEmptyAnchors(0, 0, w - 1, h - 1);
                t.Rebuild();
                t.dirty = false;
                ShapeChanged?.Invoke();
            }
            return fixedPx;
        }
    }
}
