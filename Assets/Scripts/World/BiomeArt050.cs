using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.50 — FONDOS DE LOS AMBIENTES NUEVOS, pintados por código píxel a píxel
    ///  (mismo estilo que el resto: siluetas con 2-3 tonos y algún detalle de luz).
    ///   · <see cref="Silhouette"/>: las dos capas de siluetas (lejana y cercana)
    ///     que se repiten en horizontal (los dibujos se envuelven por los bordes).
    ///   · <see cref="SkyFeature"/>: lo que cuelga del cielo: sol, luna, aurora,
    ///     lámparas, azulejos...
    ///  Todo es determinista (semilla fija): igual en todos los PCs.
    /// </summary>
    public static class BiomeArt050
    {
        // ==============================================================
        //  LIENZO
        // ==============================================================
        private class Canvas
        {
            public readonly int w, h;
            public readonly Color32[] px;
            public Canvas(int w, int h) { this.w = w; this.h = h; px = new Color32[w * h]; }

            public void Set(int x, int y, Color32 c)
            {
                x = ((x % w) + w) % w;   // se envuelve en horizontal (la capa se repite)
                if (y < 0 || y >= h) return;
                px[y * w + x] = c;
            }
            public void Rect(int x0, int y0, int rw, int rh, Color32 c) { for (int y = y0; y < y0 + rh; y++) for (int x = x0; x < x0 + rw; x++) Set(x, y, c); }
            public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
            {
                for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
                    for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                    {
                        float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                        if (nx * nx + ny * ny <= 1f) Set(x, y, c);
                    }
            }
            /// <summary>Triángulo con la base abajo (de x0 a x1 en y0) y el pico en (px, py).</summary>
            public void Tri(int x0, int x1, int y0, int pxk, int py, Color32 c)
            {
                for (int y = y0; y <= py; y++)
                {
                    float t = (y - y0) / (float)Mathf.Max(1, py - y0);
                    int a = Mathf.RoundToInt(Mathf.Lerp(x0, pxk, t)), b = Mathf.RoundToInt(Mathf.Lerp(x1, pxk, t));
                    for (int x = a; x <= b; x++) Set(x, y, c);
                }
            }
            /// <summary>Columna rellena desde abajo hasta la altura <paramref name="top"/>.</summary>
            public void Column(int x, int top, Color32 c) { for (int y = 0; y <= top; y++) Set(x, y, c); }

            public Texture2D ToTexture(FilterMode f = FilterMode.Point)
            {
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = f, wrapMode = TextureWrapMode.Repeat };
                t.SetPixels32(px);
                t.Apply();
                return t;
            }
        }

        private static Color32 C(Color c, float k = 1f, float a = -1f) =>
            new Color32((byte)Mathf.Clamp(c.r * k * 255f, 0, 255), (byte)Mathf.Clamp(c.g * k * 255f, 0, 255), (byte)Mathf.Clamp(c.b * k * 255f, 0, 255),
                        (byte)Mathf.Clamp((a < 0f ? c.a : a) * 255f, 0, 255));
        private static Color32 Mix(Color c, Color d, float t, float a) { var m = Color.Lerp(c, d, t); m.a = a; return C(m); }

        // ==============================================================
        //  SILUETAS
        // ==============================================================
        /// <summary>Capa de siluetas del ambiente (null = el de siempre: colinas o edificios).</summary>
        public static Texture2D Silhouette(BiomeType t, bool near, int w, int h, Color c, int seed)
        {
            if ((int)t < 2) return null;
            var cv = new Canvas(w, h);
            var rng = new System.Random(seed ^ ((int)t * 7919) ^ (near ? 1 : 0));
            switch (t)
            {
                case BiomeType.Kitchen: if (near) KitchenNear(cv, c, rng); else KitchenFar(cv, c, rng); break;
                case BiomeType.Dump: if (near) DumpNear(cv, c, rng); else DumpFar(cv, c, rng); break;
                case BiomeType.Arctic: if (near) ArcticNear(cv, c, rng); else ArcticFar(cv, c, rng); break;
                case BiomeType.Desert: if (near) DesertNear(cv, c, rng); else DesertFar(cv, c, rng); break;
                case BiomeType.Graveyard: if (near) GraveNear(cv, c, rng); else GraveFar(cv, c, rng); break;
                case BiomeType.Factory: if (near) FactoryNear(cv, c, rng); else FactoryFar(cv, c, rng); break;
                case BiomeType.Hemicycle: if (near) HemiNear(cv, c, rng); else HemiFar(cv, c, rng); break;
            }
            // Pie: todo lo de abajo del todo relleno (se junta con la base que pone BackgroundManager)
            for (int x = 0; x < w; x++) for (int y = 0; y < 6; y++) if (cv.px[y * w + x].a == 0) cv.px[y * w + x] = C(c);
            return cv.ToTexture();
        }

        // ---------- COCINA GIGANTE ----------
        private static void KitchenFar(Canvas cv, Color c, System.Random r)
        {
            // Armarios bajos de madera con encimera, baldas con tarros y platos
            Color32 wood = C(c), woodD = C(c, 0.82f), woodL = C(c, 1.15f), knob = C(new Color(0.9f, 0.8f, 0.5f, c.a));
            int counter = 120;
            for (int x = 0; x < cv.w; x++) cv.Column(x, counter, wood);
            for (int x = 0; x < cv.w; x++) { cv.Set(x, counter, woodL); cv.Set(x, counter - 1, woodL); cv.Set(x, counter + 1, woodD); }
            for (int x0 = 0; x0 < cv.w; x0 += 64)
            {
                cv.Rect(x0 + 4, 10, 56, 100, woodD);
                cv.Rect(x0 + 7, 13, 50, 94, wood);
                cv.Rect(x0 + 46, 58, 4, 10, knob);
            }
            // Balda alta con tarros, botes y platos
            int shelf = 200;
            for (int x = 0; x < cv.w; x++) { cv.Set(x, shelf, woodD); cv.Set(x, shelf + 1, woodL); cv.Set(x, shelf - 1, woodD); }
            for (int x = 10; x < cv.w; x += 26 + r.Next(18))
            {
                int kind = r.Next(4);
                if (kind == 0) { cv.Rect(x, shelf + 2, 14, 24, C(c, 1.25f)); cv.Rect(x - 1, shelf + 26, 16, 4, C(c, 0.7f)); }               // tarro
                else if (kind == 1) { cv.Ellipse(x + 10, shelf + 14, 11, 12, C(c, 1.3f)); cv.Ellipse(x + 10, shelf + 14, 5, 6, C(c, 1.1f)); } // plato de pie
                else if (kind == 2) { cv.Rect(x, shelf + 2, 9, 34, C(c, 1.2f)); cv.Rect(x + 2, shelf + 36, 5, 8, C(c, 1.05f)); }            // botella
                else { cv.Rect(x, shelf + 2, 20, 16, C(c, 1.1f)); cv.Rect(x + 3, shelf + 18, 14, 3, C(c, 0.8f)); }                         // caja de galletas
            }
        }

        private static void KitchenNear(Canvas cv, Color c, System.Random r)
        {
            Color32 dark = C(c), mid = C(c, 1.25f), hi = C(c, 1.55f);
            for (int x0 = 0; x0 < cv.w; x0 += 220 + r.Next(80))
            {
                int kind = r.Next(4);
                if (kind == 0)
                {
                    // Olla enorme con asas y tapa
                    cv.Rect(x0, 6, 120, 110, dark);
                    cv.Rect(x0 - 14, 80, 16, 10, dark); cv.Rect(x0 + 118, 80, 16, 10, dark);
                    cv.Ellipse(x0 + 60, 118, 66, 10, mid);
                    cv.Rect(x0 + 52, 126, 16, 10, mid);
                    for (int x = x0 + 8; x < x0 + 112; x += 3) cv.Set(x, 60, mid);
                }
                else if (kind == 1)
                {
                    // Taco de cuchillos con mangos
                    cv.Rect(x0, 6, 80, 130, dark);
                    for (int k = 0; k < 4; k++) cv.Rect(x0 + 8 + k * 18, 136, 10, 50 + k * 6, mid);
                    cv.Rect(x0 + 4, 60, 72, 3, hi);
                }
                else if (kind == 2)
                {
                    // Tetera con pitorro
                    cv.Ellipse(x0 + 60, 70, 62, 64, dark);
                    cv.Rect(x0 + 50, 130, 20, 14, mid);
                    for (int k = 0; k < 40; k++) cv.Ellipse(x0 + 118 + k, 70 + k * 0.9f, 7, 7, dark);
                    cv.Ellipse(x0 + 30, 96, 10, 18, mid);
                }
                else
                {
                    // Salero y pimentero
                    cv.Rect(x0, 6, 46, 120, dark); cv.Ellipse(x0 + 23, 126, 23, 16, mid);
                    cv.Rect(x0 + 70, 6, 46, 100, dark); cv.Ellipse(x0 + 93, 106, 23, 16, mid);
                    for (int k = 0; k < 3; k++) { cv.Set(x0 + 15 + k * 8, 134, hi); cv.Set(x0 + 85 + k * 8, 114, hi); }
                }
            }
        }

        // ---------- VERTEDERO ----------
        private static float Noise1(int x, int w, float freq, int seed) =>
            Mathf.PerlinNoise((x % w) * freq + seed * 0.13f, seed * 0.07f) * 0.6f
            + Mathf.PerlinNoise(((x + w / 2) % w) * freq * 2.3f, seed * 0.11f) * 0.4f;

        private static int Height(int x, int w, float baseH, float amp, float freq, int seed)
        {
            // Se envuelve: mezcla del ruido en x y en x-w para que el borde case
            float t = x / (float)w;
            float a = Noise1(x, w, freq, seed), b = Noise1(x + w, w, freq, seed);
            return Mathf.RoundToInt(baseH + amp * Mathf.Lerp(a, b, t));
        }

        private static void DumpFar(Canvas cv, Color c, System.Random r)
        {
            for (int x = 0; x < cv.w; x++) cv.Column(x, Height(x, cv.w, 60, 120, 0.012f, 3), C(c, 0.95f + 0.1f * Mathf.Sin(x * 0.3f)));
            // Cosas que asoman de la montaña de basura: neveras, ruedas, palos
            for (int k = 0; k < 18; k++)
            {
                int x = r.Next(cv.w), y = Height(x, cv.w, 60, 120, 0.012f, 3);
                int kind = r.Next(3);
                if (kind == 0) cv.Rect(x, y - 6, 18, 32, C(c, 1.1f));
                else if (kind == 1) { cv.Ellipse(x, y + 6, 12, 12, C(c, 0.8f)); cv.Ellipse(x, y + 6, 5, 5, C(c, 1.05f)); }
                else cv.Rect(x, y, 3, 26 + r.Next(20), C(c, 0.85f));
            }
        }

        private static void DumpNear(Canvas cv, Color c, System.Random r)
        {
            for (int x = 0; x < cv.w; x++) cv.Column(x, Height(x, cv.w, 40, 90, 0.02f, 9), C(c));
            // Grúa de chatarrería
            int gx = r.Next(cv.w);
            cv.Rect(gx, 0, 10, 230, C(c, 1.2f));
            for (int k = 0; k < 140; k++) cv.Rect(gx + k, 226 - k / 6, 4, 4, C(c, 1.2f));
            for (int y = 200; y > 150; y--) cv.Set(gx + 120, y, C(c, 1.3f));
            cv.Ellipse(gx + 120, 145, 12, 8, C(c, 1.3f));   // el imán de la grúa
            // Neumáticos y bolsas de basura
            for (int k = 0; k < 22; k++)
            {
                int x = r.Next(cv.w), y = Height(x, cv.w, 40, 90, 0.02f, 9);
                if (r.Next(2) == 0) { cv.Ellipse(x, y + 8, 16, 16, C(c, 0.7f)); cv.Ellipse(x, y + 8, 7, 7, C(c, 1.2f)); }
                else { cv.Ellipse(x, y + 6, 14, 11, C(c, 1.15f)); cv.Rect(x - 2, y + 15, 4, 5, C(c, 1.15f)); }
            }
        }

        // ---------- ÁRTICO ----------
        private static void ArcticFar(Canvas cv, Color c, System.Random r)
        {
            // Cordillera helada: picos con nieve en la cima y cara en sombra
            Color32 baseC = C(c), shade = C(c, 0.85f), snow = C(Color.white, 1f, c.a);
            int x0 = 0;
            while (x0 < cv.w)
            {
                int bw = 140 + r.Next(160), ph = 120 + r.Next(120);
                int peak = x0 + bw / 2 + r.Next(-20, 20);
                cv.Tri(x0, x0 + bw, 0, peak, ph, baseC);
                cv.Tri(peak, x0 + bw, 0, peak, ph, shade);
                for (int y = ph - 34; y <= ph; y++)
                {
                    float t = (y - 0f) / ph;
                    int a = Mathf.RoundToInt(Mathf.Lerp(x0, peak, t)), b = Mathf.RoundToInt(Mathf.Lerp(x0 + bw, peak, t));
                    for (int x = a; x <= b; x++) if (((x * 7 + y * 3) % 5) != 0 || y > ph - 20) cv.Set(x, y, snow);
                }
                x0 += bw - 40;
            }
        }

        private static void ArcticNear(Canvas cv, Color c, System.Random r)
        {
            // Icebergs facetados flotando
            for (int x0 = 0; x0 < cv.w; x0 += 180 + r.Next(120))
            {
                int bw = 110 + r.Next(90), ph = 70 + r.Next(110);
                int mid = x0 + bw / 2 + r.Next(-25, 25);
                for (int x = x0; x <= x0 + bw; x++)
                {
                    float t = Mathf.Abs(x - mid) / (bw * 0.5f);
                    int top = Mathf.RoundToInt(ph * (1f - t * t * 0.85f)) - ((x * 13) % 7);
                    bool lit = x < mid;
                    for (int y = 0; y <= top; y++)
                        cv.Set(x, y, lit ? (y > top - 6 ? C(Color.white, 1f, c.a) : C(c, 1.15f)) : (y > top - 4 ? C(c, 1.2f) : C(c, 0.88f)));
                }
                for (int y = 8; y < ph - 10; y += 14) cv.Rect(mid - 1, y, 2, 6, C(c, 0.75f));   // grietas
            }
        }

        // ---------- DESIERTO ----------
        private static void DesertFar(Canvas cv, Color c, System.Random r)
        {
            for (int x = 0; x < cv.w; x++) cv.Column(x, Mathf.RoundToInt(70 + 26 * Mathf.Sin(x * 2f * Mathf.PI / cv.w * 3f) + 14 * Mathf.Sin(x * 2f * Mathf.PI / cv.w * 7f)), C(c));
            // Pirámides con su cara en sombra
            for (int k = 0; k < 3; k++)
            {
                int x0 = r.Next(cv.w), bw = 150 + r.Next(110);
                int ph = bw / 2 + 20;
                cv.Tri(x0, x0 + bw, 30, x0 + bw / 2, 30 + ph, C(c, 1.1f));
                cv.Tri(x0 + bw / 2, x0 + bw, 30, x0 + bw / 2, 30 + ph, C(c, 0.85f));
                for (int y = 40; y < 30 + ph; y += 10)   // hiladas de piedra
                {
                    float t = (y - 30f) / ph;
                    int a = Mathf.RoundToInt(Mathf.Lerp(x0, x0 + bw / 2f, t)), b = Mathf.RoundToInt(Mathf.Lerp(x0 + bw, x0 + bw / 2f, t));
                    for (int x = a; x <= b; x++) cv.Set(x, y, C(c, 0.95f));
                }
            }
        }

        private static void DesertNear(Canvas cv, Color c, System.Random r)
        {
            // Mesetas de roca con estratos y cactus saguaro
            for (int x0 = 0; x0 < cv.w; x0 += 260 + r.Next(140))
            {
                int bw = 140 + r.Next(80), top = 110 + r.Next(80);
                for (int x = x0; x < x0 + bw; x++)
                {
                    int edge = Mathf.Min(x - x0, x0 + bw - 1 - x);
                    int ht = Mathf.Min(top, edge * 3 + 30);
                    for (int y = 0; y <= ht; y++) cv.Set(x, y, (y / 14) % 2 == 0 ? C(c) : C(c, 1.12f));
                }
            }
            for (int k = 0; k < 7; k++)
            {
                int x = r.Next(cv.w), hgt = 60 + r.Next(50);
                Color32 cac = C(new Color(0.25f, 0.4f, 0.2f, c.a));
                cv.Rect(x, 0, 10, hgt, cac);
                int ay = hgt / 2 + r.Next(-8, 8);
                cv.Rect(x - 16, ay, 16, 7, cac); cv.Rect(x - 16, ay, 7, 26, cac);
                cv.Rect(x + 10, ay + 10, 16, 7, cac); cv.Rect(x + 19, ay + 10, 7, 22, cac);
            }
        }

        // ---------- CEMENTERIO ----------
        private static void GraveFar(Canvas cv, Color c, System.Random r)
        {
            for (int x = 0; x < cv.w; x++) cv.Column(x, Height(x, cv.w, 50, 60, 0.01f, 21), C(c));
            // Iglesia con campanario
            int gx = r.Next(cv.w);
            int gy = Height(gx, cv.w, 50, 60, 0.01f, 21);
            cv.Rect(gx, gy - 10, 110, 70, C(c));
            cv.Tri(gx - 6, gx + 116, gy + 60, gx + 55, gy + 100, C(c));
            cv.Rect(gx + 80, gy + 40, 26, 110, C(c));
            cv.Tri(gx + 76, gx + 110, gy + 150, gx + 93, gy + 190, C(c));
            cv.Rect(gx + 91, gy + 190, 4, 18, C(c)); cv.Rect(gx + 86, gy + 200, 14, 4, C(c));    // cruz
            cv.Rect(gx + 30, gy + 20, 10, 18, C(new Color(1f, 0.85f, 0.4f, c.a)));             // ventanita encendida
            // Árboles secos
            for (int k = 0; k < 6; k++)
            {
                int x = r.Next(cv.w), y = Height(x, cv.w, 50, 60, 0.01f, 21);
                cv.Rect(x, y, 6, 70, C(c));
                for (int b = 0; b < 4; b++)
                {
                    int by = y + 30 + b * 10, dir = b % 2 == 0 ? 1 : -1;
                    for (int s = 0; s < 22; s++) cv.Rect(x + 3 + dir * s, by + s / 2, 3, 3, C(c));
                }
            }
        }

        private static void GraveNear(Canvas cv, Color c, System.Random r)
        {
            for (int x = 0; x < cv.w; x++) cv.Column(x, Height(x, cv.w, 30, 30, 0.02f, 33), C(c));
            // Lápidas, cruces y una verja de hierro
            for (int x = 0; x < cv.w; x += 30 + r.Next(40))
            {
                int y = Height(x, cv.w, 30, 30, 0.02f, 33);
                int kind = r.Next(4);
                if (kind == 0) { cv.Rect(x, y, 22, 34, C(c)); cv.Ellipse(x + 11, y + 34, 11, 9, C(c)); }
                else if (kind == 1) { cv.Rect(x + 8, y, 6, 48, C(c)); cv.Rect(x, y + 32, 22, 6, C(c)); }
                else if (kind == 2) { cv.Rect(x, y, 30, 22, C(c)); cv.Rect(x + 4, y + 22, 22, 6, C(c)); }
                else
                {
                    // Mausoleo
                    cv.Rect(x, y, 60, 60, C(c)); cv.Tri(x - 4, x + 64, y + 60, x + 30, y + 82, C(c));
                    cv.Rect(x + 22, y, 16, 34, C(c, 0.6f));
                }
            }
            for (int x = 0; x < cv.w; x += 9) { cv.Rect(x, 30, 3, 70, C(c)); cv.Tri(x - 2, x + 4, 100, x + 1, 108, C(c)); }
            for (int x = 0; x < cv.w; x++) { cv.Set(x, 60, C(c)); cv.Set(x, 92, C(c)); }
        }

        // ---------- FÁBRICA ----------
        private static void FactoryFar(Canvas cv, Color c, System.Random r)
        {
            Color32 win = C(new Color(1f, 0.82f, 0.4f, c.a * 0.9f));
            for (int x0 = 0; x0 < cv.w; x0 += 120 + r.Next(60))
            {
                int bw = 100 + r.Next(60), bh = 60 + r.Next(60);
                cv.Rect(x0, 0, bw, bh, C(c));
                for (int x = x0; x < x0 + bw; x++) cv.Column(x, bh + 18 - ((x - x0) % 30) * 18 / 30, C(c));   // tejado de diente de sierra
                for (int y = 14; y < bh - 8; y += 16)
                    for (int x = x0 + 8; x < x0 + bw - 8; x += 14)
                        if (r.Next(3) > 0) cv.Rect(x, y, 6, 8, win);
            }
            // Torres de refrigeración
            for (int k = 0; k < 2; k++)
            {
                int x0 = r.Next(cv.w);
                for (int y = 0; y < 150; y++)
                {
                    float t = y / 150f;
                    float half = Mathf.Lerp(46, 30, Mathf.Sin(t * Mathf.PI * 0.8f)) + t * 4f;
                    for (int x = -(int)half; x <= (int)half; x++) cv.Set(x0 + x, y, x < 0 ? C(c, 1.1f) : C(c, 0.9f));
                }
            }
        }

        private static void FactoryNear(Canvas cv, Color c, System.Random r)
        {
            // Chimeneas con franjas, depósitos y tuberías
            for (int x0 = 0; x0 < cv.w; x0 += 140 + r.Next(90))
            {
                int hgt = 180 + r.Next(110);
                cv.Rect(x0, 0, 22, hgt, C(c));
                for (int y = hgt - 30; y < hgt - 8; y += 14) cv.Rect(x0, y, 22, 6, C(new Color(0.7f, 0.15f, 0.12f, c.a)));   // franjas rojas
                cv.Rect(x0 - 3, hgt, 28, 6, C(c, 1.3f));
                int tx = x0 + 40 + r.Next(30);
                cv.Ellipse(tx + 30, 50, 34, 50, C(c, 1.15f));   // depósito
                cv.Rect(tx, 0, 60, 50, C(c, 1.15f));
                for (int k = 0; k < 3; k++) cv.Rect(tx + 4 + k * 20, 0, 4, 46, C(c, 0.85f));
                int py = 70 + r.Next(60);
                cv.Rect(x0 + 22, py, 90 + r.Next(40), 9, C(c, 1.25f));   // tubería
                cv.Rect(x0 + 22, py + 3, 90, 2, C(c, 1.45f));
            }
        }

        // ---------- HEMICICLO ----------
        private static void HemiFar(Canvas cv, Color c, System.Random r)
        {
            // Gradas en semicírculo: filas de escaños rojos con respaldo
            int period = 512;
            for (int x = 0; x < cv.w; x++)
            {
                float u = ((x % period) / (float)period) * 2f - 1f;   // -1..1 de un hemiciclo
                float arc = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u * 0.9f));
                int rows = 8;
                for (int k = 0; k < rows; k++)
                {
                    int y0 = 20 + k * 22, y1 = y0 + Mathf.RoundToInt(16 * arc + 4);
                    for (int y = y0; y < y1; y++) cv.Set(x, y, y > y1 - 4 ? C(c, 1.25f) : C(c));
                    if ((x + k * 7) % 12 == 0) for (int y = y0; y < y1; y++) cv.Set(x, y, C(c, 0.7f));   // separación entre escaños
                }
            }
            // Columnas al fondo
            for (int x = 30; x < cv.w; x += 128) { cv.Rect(x, 0, 18, 230, C(new Color(0.85f, 0.8f, 0.72f, c.a))); cv.Rect(x - 4, 226, 26, 8, C(new Color(0.9f, 0.86f, 0.78f, c.a))); }
        }

        private static void HemiNear(Canvas cv, Color c, System.Random r)
        {
            // Atril con micrófonos, cortinones y banderas genéricas (de mentira)
            for (int x0 = 0; x0 < cv.w; x0 += 300 + r.Next(80))
            {
                cv.Rect(x0, 0, 90, 90, C(c));
                cv.Rect(x0 - 6, 90, 102, 10, C(c, 1.3f));
                cv.Rect(x0 + 30, 26, 30, 30, C(new Color(0.85f, 0.7f, 0.3f, c.a)));   // escudo dorado genérico
                cv.Rect(x0 + 40, 100, 3, 40, C(c, 1.4f)); cv.Ellipse(x0 + 41, 142, 4, 5, C(c, 1.6f));
                cv.Rect(x0 + 52, 100, 3, 34, C(c, 1.4f)); cv.Ellipse(x0 + 53, 136, 4, 5, C(c, 1.6f));
                // Bandera de rayas (colores inventados) en su mástil
                int fx = x0 + 160 + r.Next(40);
                cv.Rect(fx, 0, 4, 200, C(c, 1.3f));
                Color[] stripes = { new Color(0.2f, 0.5f, 0.3f, c.a), new Color(0.95f, 0.9f, 0.8f, c.a), new Color(0.55f, 0.25f, 0.6f, c.a) };
                for (int k = 0; k < 3; k++)
                    for (int y = 0; y < 14; y++)
                        for (int x = 0; x < 60; x++)
                            cv.Set(fx + 4 + x, 196 - k * 14 - y + Mathf.RoundToInt(Mathf.Sin(x * 0.15f) * 3f), C(stripes[k]));
            }
            // Cortinas recogidas a los lados del lienzo
            for (int x = 0; x < cv.w; x += 256)
                for (int y = 0; y < 330; y++)
                {
                    int wv = 40 - Mathf.RoundToInt(Mathf.Clamp01((y - 150) / 160f) * 26f);
                    for (int k = 0; k < wv; k++) cv.Set(x + k, y, (k / 6) % 2 == 0 ? C(new Color(0.5f, 0.08f, 0.1f, c.a)) : C(new Color(0.38f, 0.05f, 0.07f, c.a)));
                }
        }

        // ==============================================================
        //  LO QUE CUELGA DEL CIELO
        // ==============================================================
        public class Feature
        {
            public Texture2D tex;
            public float yFrac;       // altura respecto a media cámara (1 = arriba del todo)
            public float ppu = 32f;
            public bool tiled;        // se repite en horizontal (azulejos, aurora...)
            public float tiledWidth = 400f;
            public Color tint = Color.white;
        }

        public static Feature SkyFeature(BiomeType t)
        {
            switch (t)
            {
                case BiomeType.Kitchen: return Tiles();
                case BiomeType.Dump: return Sun(new Color(1f, 0.75f, 0.45f, 0.85f), 46, 0.65f, smog: true);
                case BiomeType.Arctic: return Aurora();
                case BiomeType.Desert: return Sun(new Color(1f, 0.95f, 0.7f, 1f), 56, 0.7f, smog: false);
                case BiomeType.Graveyard: return Moon();
                case BiomeType.Factory: return Sun(new Color(1f, 0.6f, 0.3f, 0.8f), 50, 0.45f, smog: true);
                case BiomeType.Hemicycle: return Chandeliers();
            }
            return null;
        }

        private static Feature Sun(Color col, int r, float y, bool smog)
        {
            int S = r * 4;
            var cv = new Canvas(S, S);
            for (int py = 0; py < S; py++)
                for (int px = 0; px < S; px++)
                {
                    float d = Vector2.Distance(new Vector2(px + 0.5f, py + 0.5f), new Vector2(S * 0.5f, S * 0.5f));
                    float a = d < r ? 1f : Mathf.Clamp01(1f - (d - r) / (r * 1f)) * 0.35f;   // disco + halo
                    if (smog && d < r && ((px / 3 + py / 2) % 7 == 0)) a = 0.8f;
                    if (a > 0f) cv.px[py * S + px] = new Color32((byte)(col.r * 255), (byte)(col.g * 255), (byte)(col.b * 255), (byte)(a * col.a * 255));
                }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(cv.px); t.Apply();
            return new Feature { tex = t, yFrac = y, ppu = 16f };
        }

        private static Feature Moon()
        {
            const int S = 160, R = 46;
            var cv = new Canvas(S, S);
            var rng = new System.Random(77);
            for (int py = 0; py < S; py++)
                for (int px = 0; px < S; px++)
                {
                    float d = Vector2.Distance(new Vector2(px + 0.5f, py + 0.5f), new Vector2(S * 0.5f, S * 0.5f));
                    if (d < R) cv.px[py * S + px] = new Color32(236, 232, 210, 255);
                    else if (d < R * 1.9f) cv.px[py * S + px] = new Color32(200, 200, 230, (byte)(60 * (1f - (d - R) / (R * 0.9f))));
                }
            for (int k = 0; k < 7; k++) cv.Ellipse(S / 2 + rng.Next(-30, 30), S / 2 + rng.Next(-30, 30), 6 + rng.Next(8), 5 + rng.Next(7), new Color32(204, 198, 178, 255));   // cráteres
            // Murciélagos cruzando
            for (int k = 0; k < 4; k++)
            {
                int bx = 20 + rng.Next(S - 40), by = 14 + rng.Next(40);
                for (int i = -6; i <= 6; i++) { cv.Set(bx + i, by + Mathf.Abs(i) / 2, new Color32(20, 16, 26, 255)); cv.Set(bx + i, by + 1 + Mathf.Abs(i) / 2, new Color32(20, 16, 26, 255)); }
            }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(cv.px); t.Apply();
            return new Feature { tex = t, yFrac = 0.72f, ppu = 16f };
        }

        private static Feature Aurora()
        {
            const int W = 512, H = 128;
            var cv = new Canvas(W, H);
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W * Mathf.PI * 2f;
                float center = H * 0.55f + Mathf.Sin(u * 2f) * 18f + Mathf.Sin(u * 5f + 1f) * 8f;
                for (int y = 0; y < H; y++)
                {
                    float d = (y - center) / 30f;
                    float a = Mathf.Exp(-d * d * 2f) * (0.55f + 0.45f * Mathf.Sin(u * 9f + y * 0.05f));
                    if (a <= 0.02f) continue;
                    Color c = Color.Lerp(new Color(0.3f, 1f, 0.6f), new Color(0.9f, 0.4f, 1f), Mathf.Clamp01((y - center + 20f) / 50f));
                    cv.px[y * W + x] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(a * 120));
                }
            }
            // Estrellitas
            var rng = new System.Random(5);
            for (int k = 0; k < 90; k++) cv.Set(rng.Next(W), rng.Next(H), new Color32(255, 255, 255, (byte)(120 + rng.Next(130))));
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
            t.SetPixels32(cv.px); t.Apply();
            return new Feature { tex = t, yFrac = 0.62f, ppu = 10f, tiled = true };
        }

        private static Feature Tiles()
        {
            // Azulejos de cocina blancos con alguna cenefa de florecitas azules
            const int W = 64, H = 64;
            var cv = new Canvas(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    bool grout = x % 16 == 0 || y % 16 == 0;
                    Color32 c = grout ? new Color32(190, 178, 150, 90) : new Color32(250, 246, 236, 70);
                    int tx = x % 16, ty = y % 16;
                    if (!grout && (y / 16) == 2 && ((tx == 8 && ty > 4 && ty < 12) || (ty == 8 && tx > 4 && tx < 12))) c = new Color32(70, 110, 190, 120);
                    cv.px[y * W + x] = c;
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            t.SetPixels32(cv.px); t.Apply();
            return new Feature { tex = t, yFrac = 0.35f, ppu = 20f, tiled = true };
        }

        private static Feature Chandeliers()
        {
            // Lámparas de araña doradas colgando del techo (se repiten)
            const int W = 360, H = 120;
            var cv = new Canvas(W, H);
            Color32 gold = new Color32(222, 182, 72, 255), goldD = new Color32(150, 112, 40, 255), glow = new Color32(255, 236, 170, 255);
            int cx = W / 2;
            cv.Rect(cx - 1, 60, 3, 60, goldD);                              // cadena
            cv.Ellipse(cx, 52, 40, 8, gold);                                // aro
            cv.Ellipse(cx, 40, 22, 6, goldD);
            for (int k = -3; k <= 3; k++)
            {
                int x = cx + k * 13;
                cv.Rect(x - 1, 44, 3, 12, gold);
                cv.Ellipse(x, 60, 3, 4, glow);                              // velitas
                for (int d = 1; d < 5; d++) cv.Set(x, 38 - d * 2, goldD);   // lágrimas de cristal
            }
            // Halo de luz
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (cv.px[y * W + x].a != 0) continue;
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, 56)) / 70f;
                    if (d < 1f) cv.px[y * W + x] = new Color32(255, 230, 160, (byte)((1f - d) * (1f - d) * 70));
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            t.SetPixels32(cv.px); t.Apply();
            return new Feature { tex = t, yFrac = 0.78f, ppu = 22f, tiled = true };
        }
    }
}
