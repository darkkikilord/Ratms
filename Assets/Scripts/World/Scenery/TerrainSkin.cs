using System;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — CÓMO SE PINTA LA TIERRA. Antes cada píxel salía de un ruido con
    ///  las mismas piedras redondas en todos los ambientes. Ahora:
    ///   1) el interior es la textura del ambiente (cajas, ladrillo, hielo...);
    ///   2) donde la tierra da al cielo va la "piel" (hierba, mantel, alfombra...);
    ///   3) todo el borde se recorta con una línea oscura y, hacia dentro, una
    ///      sombra suave: se lee como un objeto con volumen y no como una mancha.
    ///  Solo cambia el COLOR: qué píxel es sólido no se toca (el online depende de eso).
    /// </summary>
    public static class TerrainSkin
    {
        /// <summary>
        ///  Distancia (en píxeles, hasta <paramref name="max"/>) de cada píxel sólido
        ///  al aire más cercano. Dos pasadas (chaflán 3-4): rápido aunque el mapa sea enorme.
        /// </summary>
        public static byte[] DistanceToAir(bool[] solid, int w, int h, int max)
        {
            int cap = max * 3 + 3;
            var d = new int[w * h];
            for (int i = 0; i < d.Length; i++) d[i] = solid[i] ? cap : 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x; if (d[i] == 0) continue;
                    int v = d[i];
                    if (x > 0) v = Math.Min(v, d[i - 1] + 3);
                    if (y > 0) { v = Math.Min(v, d[i - w] + 3); if (x > 0) v = Math.Min(v, d[i - w - 1] + 4); if (x < w - 1) v = Math.Min(v, d[i - w + 1] + 4); }
                    if (x == 0 || y == 0) v = Math.Min(v, 3);
                    d[i] = v;
                }
            for (int y = h - 1; y >= 0; y--)
                for (int x = w - 1; x >= 0; x--)
                {
                    int i = y * w + x; if (d[i] == 0) continue;
                    int v = d[i];
                    if (x < w - 1) v = Math.Min(v, d[i + 1] + 3);
                    if (y < h - 1) { v = Math.Min(v, d[i + w] + 3); if (x < w - 1) v = Math.Min(v, d[i + w + 1] + 4); if (x > 0) v = Math.Min(v, d[i + w - 1] + 4); }
                    d[i] = v;
                }
            var o = new byte[w * h];
            for (int i = 0; i < d.Length; i++) o[i] = (byte)Math.Min(max, (d[i] + 1) / 3);
            return o;
        }

        /// <summary>
        ///  Color final de un píxel sólido.
        ///  <paramref name="depth"/>: píxeles desde la superficie de arriba (0 = da al cielo).
        ///  <paramref name="dist"/>: píxeles hasta el aire más cercano en cualquier dirección.
        /// </summary>
        public static Color32 Shade(Color32 inside, Pix skin, int x, int depth, int dist, Color32 edge)
        {
            Color32 c;
            if (depth < skin.H)
            {
                c = skin.P[(skin.H - 1 - depth) * skin.W + ((x % skin.W) + skin.W) % skin.W];
                if (c.a == 0) c = inside;
            }
            else c = inside;
            if (depth == 0) return c;                  // el borde de arriba ya lo trae la piel (con su luz)
            if (dist <= 1) return Pix.Mix(c, edge, 0.82f);
            if (dist == 2) return Pix.Mul(c, 0.7f);
            if (dist <= 4) return Pix.Mul(c, 0.84f + (dist - 3) * 0.06f);
            // Las paredes de dentro (cuevas, cráteres) se oscurecen con la hondura, poco a poco
            return c;
        }
    }
}
