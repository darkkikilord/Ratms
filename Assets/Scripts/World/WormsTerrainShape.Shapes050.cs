using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.50 — FORMAS DE MAPA NUEVAS (sobre el campo de densidad: &gt; 0 tierra,
    ///  &lt; 0 aire; en celdas de <see cref="Cell"/> px). Todo con el generador de
    ///  la semilla: igual en todos los PCs.
    ///   · Alcantarilla inundada: suelo bajo cubierto por el agua (que sube al
    ///     empezar, ver NetworkTurnManager) y tuberías enormes que cruzan el
    ///     mapa, huecas por dentro, sobre pilares de ladrillo.
    ///   · Barco pirata: casco con bodegas, castillo de popa con ventanas,
    ///     mástiles con cofa y vergas. El mar sube cada turno: se hunde.
    ///   · Rascacielos: torres con pisos, ventanas, escaleras y azoteas, y una
    ///     pasarela entre dos de ellas.
    ///   · Pirámide: escalonada, con entrada, galería, cámara del rey y de la
    ///     reina, y dos pirámides pequeñas a los lados.
    /// </summary>
    public static partial class WormsTerrainShape
    {
        private static void Shapes050(float[] f, int gw, int gh, float[] prof, MapShape shape, System.Random rng, float scale)
        {
            switch (shape)
            {
                case MapShape.Alcantarilla: Sewer(f, gw, gh, prof, rng, scale); break;
                case MapShape.Barco: Ship(f, gw, gh, rng); break;
                case MapShape.Rascacielos: Skyscrapers(f, gw, gh, prof, rng, scale); break;
                case MapShape.Piramide: Pyramid(f, gw, gh, prof, rng); break;
            }
        }

        // ---------- ALCANTARILLA INUNDADA ----------
        private static void Sewer(float[] f, int gw, int gh, float[] prof, System.Random rng, float scale)
        {
            float[] levels = { 0.42f, 0.56f, 0.70f };
            foreach (float lv in levels)
            {
                int y = (int)(gh * lv);
                int x = 6 + rng.Next(gw / 10);
                while (x < gw - 10)
                {
                    int len = (int)(gw * (0.2f + (float)rng.NextDouble() * 0.25f));
                    int x1 = Mathf.Min(gw - 6, x + len);
                    // Tubería: pared de 3 celdas, hueco de 9 (cabe una rata de pie)
                    FillRect(f, gw, gh, x, y, x1, y + 14);
                    CarveRect(f, gw, gh, x, y + 3, x1, y + 11);
                    // Pilares de ladrillo hasta el suelo cada cierto trecho
                    for (int px = x + 8; px < x1 - 4; px += 40 + rng.Next(30))
                    {
                        int bottom = Mathf.Max(0, (int)prof[Mathf.Clamp(px, 0, gw - 1)] - 2);
                        FillRect(f, gw, gh, px, bottom, px + 4, y);
                    }
                    // Una boca de alcantarilla en el techo para subir/bajar
                    int hx = x + len / 2;
                    if (hx < x1 - 6) CarveRect(f, gw, gh, hx - 3, y + 11, hx + 3, y + 15);
                    x = x1 + 14 + rng.Next(30);
                }
            }
        }

        // ---------- BARCO PIRATA ----------
        private static void Ship(float[] f, int gw, int gh, System.Random rng)
        {
            int cx = gw / 2, L = (int)(gw * 0.33f);
            int deck = (int)(gh * 0.42f), keel = (int)(gh * 0.1f);
            for (int x = cx - L; x <= cx + L; x++)
            {
                float t = Mathf.Abs(x - cx) / (float)L;
                int bottom = keel + Mathf.RoundToInt((deck - keel) * Mathf.Pow(t, 2.4f));
                int top = deck + (x > cx + L * 0.7f ? Mathf.RoundToInt((x - (cx + L * 0.7f)) * 0.25f) : 0);   // la proa sube
                FillRect(f, gw, gh, x, bottom, x, top);
            }
            // Castillo de popa (a la izquierda) con ventanas
            int sx0 = cx - L + 4, sx1 = cx - L + (int)(L * 0.38f);
            FillRect(f, gw, gh, sx0, deck, sx1, deck + 22);
            CarveRect(f, gw, gh, sx0 + 4, deck + 3, sx1 - 4, deck + 16);                    // camarote
            for (int wx = sx0 + 6; wx < sx1 - 6; wx += 10) CarveRect(f, gw, gh, wx, deck + 9, wx + 3, deck + 13);   // ventanas
            CarveRect(f, gw, gh, sx1 - 3, deck + 3, sx1, deck + 12);                       // puerta a cubierta
            // Bodegas bajo cubierta con escotillas
            for (int k = 0; k < 2; k++)
            {
                int hx0 = cx - L / 3 + k * (L / 2), hx1 = hx0 + L / 3;
                CarveRect(f, gw, gh, hx0, deck - 16, hx1, deck - 4);
                CarveRect(f, gw, gh, hx0 + 6, deck - 4, hx0 + 12, deck + 1);
            }
            // Mástiles con cofa y vergas
            int masts = 2 + rng.Next(2);
            for (int m = 0; m < masts; m++)
            {
                int mx = cx - L / 5 + m * (L / 2) - (masts == 3 ? L / 4 : 0);
                int top = deck + (int)(gh * (0.3f + 0.06f * (float)rng.NextDouble()));
                FillRect(f, gw, gh, mx - 2, deck, mx + 2, top);
                FillRect(f, gw, gh, mx - 8, top - 10, mx + 8, top - 7);                      // cofa
                FillRect(f, gw, gh, mx - 18, top - 26, mx + 18, top - 24);                   // verga alta
                FillRect(f, gw, gh, mx - 24, deck + 14, mx + 24, deck + 16);                 // verga baja
            }
            // Bauprés
            for (int k = 0; k < 24; k++) FillRect(f, gw, gh, cx + L + k, deck + 6 + k / 3, cx + L + k + 1, deck + 8 + k / 3);
        }

        // ---------- RASCACIELOS ----------
        private static void Skyscrapers(float[] f, int gw, int gh, float[] prof, System.Random rng, float scale)
        {
            int n = Mathf.RoundToInt((4 + rng.Next(2)) * scale);
            float x = gw * 0.08f;
            float span = gw * 0.84f / n;
            var tops = new int[n];
            var xs = new int[n]; var xe = new int[n];
            for (int i = 0; i < n; i++)
            {
                int w = (int)(span * (0.62f + 0.18f * (float)rng.NextDouble()));
                int x0 = (int)(x + (span - w) * (float)rng.NextDouble()), x1 = x0 + w;
                int ground = (int)prof[Mathf.Clamp((x0 + x1) / 2, 0, gw - 1)];
                int top = (int)(gh * (0.46f + 0.36f * (float)rng.NextDouble()));
                xs[i] = x0; xe[i] = x1; tops[i] = top;
                FillRect(f, gw, gh, x0, 0, x1, top);
                // Pisos (salas huecas) con ventanas y escaleras alternas
                int floorH = 16, floor = 0;
                for (int y = ground + 4; y < top - 10; y += floorH, floor++)
                {
                    CarveRect(f, gw, gh, x0 + 3, y, x1 - 3, y + floorH - 4);
                    for (int wx = x0 + 6; wx < x1 - 6; wx += 12)
                        if (rng.Next(3) > 0) { CarveRect(f, gw, gh, x0, y + 4, x0 + 3, y + 9); CarveRect(f, gw, gh, x1 - 3, y + 4, x1, y + 9); }
                    int sx = floor % 2 == 0 ? x0 + 6 : x1 - 14;
                    CarveRect(f, gw, gh, sx, y + floorH - 4, sx + 8, y + floorH);   // hueco de escalera al piso de arriba
                }
                // Azotea: depósito de agua y antena
                FillRect(f, gw, gh, x0 + 6, top, x0 + 16, top + 8);
                FillRect(f, gw, gh, x1 - 8, top, x1 - 5, top + 22);
                x += span;
            }
            // Pasarela entre dos torres vecinas
            if (n >= 2)
            {
                int i = rng.Next(n - 1);
                int y = Mathf.Min(tops[i], tops[i + 1]) - 18;
                FillRect(f, gw, gh, xe[i], y, xs[i + 1], y + 3);
            }
        }

        // ---------- PIRÁMIDE ----------
        private static void Pyramid(float[] f, int gw, int gh, float[] prof, System.Random rng)
        {
            void Stepped(int cx, int baseY, int half, int height, int step)
            {
                for (int y = 0, k = 0; y < height; y += step, k++)
                {
                    int hw = Mathf.RoundToInt(half * (1f - y / (float)height));
                    if (hw < 3) break;
                    FillRect(f, gw, gh, cx - hw, baseY + y - 2, cx + hw, baseY + y + step);
                }
            }
            int c = gw / 2;
            int baseY0 = (int)prof[c] - 6;
            int half0 = (int)(gw * 0.28f), height0 = (int)(gh * 0.62f);
            Stepped(c, baseY0, half0, height0, 9);
            // Entrada en la cara derecha y pasadizo bajando hasta la cámara de la reina
            int ey = baseY0 + height0 / 4;
            int ex = c + Mathf.RoundToInt(half0 * (1f - (ey - baseY0) / (float)height0)) - 2;
            int qx = c + 8, qy = baseY0 + height0 / 6;
            for (float t = 0f; t <= 1f; t += 0.01f) Carve(f, gw, gh, Mathf.Lerp(ex, qx, t), Mathf.Lerp(ey, qy, t), 3.2f);
            CarveRect(f, gw, gh, qx - 12, qy - 4, qx + 6, qy + 6);                     // cámara de la reina
            // Gran galería subiendo hasta la cámara del rey
            int kx = c - 10, ky = baseY0 + height0 / 2 - 4;
            for (float t = 0f; t <= 1f; t += 0.01f) Carve(f, gw, gh, Mathf.Lerp(qx - 6, kx, t), Mathf.Lerp(qy + 2, ky, t), 3.6f);
            CarveRect(f, gw, gh, kx - 14, ky - 4, kx + 8, ky + 8);                     // cámara del rey
            for (float y = ky + 8; y < baseY0 + height0; y += 1f) Carve(f, gw, gh, kx - 4 + (y - ky) * 0.35f, y, 2.4f);   // pozo de ventilación al cielo
            // Cámara subterránea
            CarveRect(f, gw, gh, c - 16, baseY0 - 18, c + 4, baseY0 - 8);
            for (float y = baseY0 - 8; y <= qy; y += 1f) Carve(f, gw, gh, c - 6, y, 2.6f);
            // Pirámides pequeñas a los lados
            for (int s = -1; s <= 1; s += 2)
            {
                int px = c + s * (int)(gw * 0.36f);
                Stepped(px, (int)prof[Mathf.Clamp(px, 0, gw - 1)] - 4, (int)(gw * 0.08f), (int)(gh * 0.24f), 7);
            }
        }
    }
}
