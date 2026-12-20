using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.90 — Las formas de los dos mapas nuevos. Se pintan con su escenario
    ///  (<c>ThemeBar</c> / <c>ThemeFair</c>): el interior del almacén son cajas,
    ///  así que cualquier bloque ya parece una pila de cajas.
    /// </summary>
    public static partial class WormsTerrainShape
    {
        private static void Shapes084(float[] f, int gw, int gh, float[] prof, MapShape shape, System.Random rng, float scale)
        {
            if (shape == MapShape.Almacen) Warehouse(f, gw, gh, prof, rng);
            else if (shape == MapShape.Feria) Fairground(f, gw, gh, prof, rng);
        }

        /// <summary>
        ///  ALMACÉN: suelo bajo y, encima, PILAS de cajas de alturas distintas
        ///  (escalonadas para poder subir), estanterías largas a dos alturas y
        ///  algún hueco entre pilas para esconderse.
        /// </summary>
        private static void Warehouse(float[] f, int gw, int gh, float[] prof, System.Random rng)
        {
            int floor = (int)(gh * 0.2f);
            int x = (int)(gw * 0.13f);
            int end = (int)(gw * 0.87f);
            while (x < end)
            {
                int w = 12 + rng.Next(14);
                int h = (int)(gh * (0.08f + (float)rng.NextDouble() * 0.36f));
                // Pila: bloques que se van estrechando (escalones de una caja)
                int y = floor;
                int left = x, right = Mathf.Min(end, x + w);
                while (y < floor + h && right - left > 6)
                {
                    int bh = 9 + rng.Next(5);
                    FillRect(f, gw, gh, left, y, right, y + bh);
                    y += bh;
                    if (rng.Next(3) == 0) left += 3 + rng.Next(3); else right -= 3 + rng.Next(3);
                }
                // A veces, una estantería que sale de la pila hacia el siguiente hueco
                if (rng.Next(2) == 0)
                {
                    int sy = floor + (int)(gh * (0.18f + (float)rng.NextDouble() * 0.22f));
                    int len = 18 + rng.Next(22);
                    FillRect(f, gw, gh, right, sy, Mathf.Min(gw - 4, right + len), sy + 2);
                    FillRect(f, gw, gh, Mathf.Min(gw - 6, right + len - 2), floor, Mathf.Min(gw - 4, right + len), sy);   // pata
                }
                x = right + 6 + rng.Next(12);
            }
            // Pasarela alta de lado a lado con huecos (como el altillo del almacén)
            int ly = (int)(gh * 0.6f);
            for (int px = (int)(gw * 0.2f); px < gw * 0.8f; px += 30 + rng.Next(14))
                FillRect(f, gw, gh, px, ly, px + 16 + rng.Next(10), ly + 2);
        }

        /// <summary>
        ///  FERIA: el paseo de tierra con montículos, tarimas de madera sobre
        ///  postes, rampas y la vía de la montaña rusa cruzando por arriba.
        /// </summary>
        private static void Fairground(float[] f, int gw, int gh, float[] prof, System.Random rng)
        {
            // Tarimas a distintas alturas
            for (int k = 0; k < 6; k++)
            {
                int x0 = (int)(gw * (0.14f + k * 0.12f)) + rng.Next(8), w = 16 + rng.Next(14);
                int ground = (int)prof[Mathf.Clamp(x0 + w / 2, 0, gw - 1)];
                int y = ground + 12 + rng.Next(22);
                FillRect(f, gw, gh, x0, y, x0 + w, y + 2);
                for (int p = x0 + 1; p < x0 + w; p += 8) FillRect(f, gw, gh, p, ground - 2, p + 1, y);
                if (rng.Next(2) == 0) for (int s = 0; s < 10; s++) FillRect(f, gw, gh, x0 - 10 + s, ground + (y - ground) * s / 10, x0 - 9 + s, ground + (y - ground) * s / 10 + 2);   // rampa
            }
            // Vía de la montaña rusa: una curva fina de lado a lado, partida en el centro
            float baseY = gh * 0.62f;
            for (int x = (int)(gw * 0.12f); x < gw * 0.88f; x++)
            {
                float u = x / (float)gw;
                if (u > 0.47f && u < 0.53f) continue;
                int y = (int)(baseY + Mathf.Sin(u * 18f) * gh * 0.08f + Mathf.Sin(u * 5f) * gh * 0.06f);
                FillRect(f, gw, gh, x, y, x + 1, y + 1);
                if (x % 22 == 0) FillRect(f, gw, gh, x, (int)prof[Mathf.Clamp(x, 0, gw - 1)] - 2, x + 1, y);   // pilares
            }
        }
    }
}
