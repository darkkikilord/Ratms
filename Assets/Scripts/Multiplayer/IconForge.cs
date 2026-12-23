using System;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>Material de la forja: rampa de 5 tonos (sombra honda, sombra, base, luz, brillo).</summary>
    public sealed class ForgeMat
    {
        public readonly Color32[] Ramp = new Color32[5];
        /// <summary>A partir de qué luz sale el tono de brillo (metal: pronto; tela: nunca).</summary>
        public readonly float Spec;
        /// <summary>Brilla con luz propia: no lleva sombra, el centro es lo más claro.</summary>
        public readonly bool Emissive;

        /// <summary>
        ///  Rampa a partir de UN color. Truco de pixel-art ("hue shifting"): la
        ///  sombra no es el mismo color más negro, tira a violeta; la luz tira a
        ///  amarillo cálido. Así no quedan los colores sucios.
        /// </summary>
        public ForgeMat(int r, int g, int b, float spec = 2f, float contrast = 1f, bool emissive = false)
        {
            Spec = spec; Emissive = emissive;
            Ramp[2] = C(r, g, b);
            Ramp[1] = Mix(C(r * (1f - 0.32f * contrast), g * (1f - 0.36f * contrast), b * (1f - 0.28f * contrast)), C(52, 30, 78), 0.14f);
            Ramp[0] = Mix(C(r * (1f - 0.58f * contrast), g * (1f - 0.62f * contrast), b * (1f - 0.52f * contrast)), C(38, 20, 62), 0.24f);
            Ramp[3] = Mix(Ramp[2], C(255, 238, 184), 0.34f * contrast);
            Ramp[4] = Mix(Ramp[2], C(255, 255, 246), 0.82f);
        }

        /// <summary>Rampa a mano (de oscuro a claro).</summary>
        public ForgeMat(Color32 a, Color32 b, Color32 c, Color32 d, Color32 e, bool emissive, float spec = 2f)
        { Ramp[0] = a; Ramp[1] = b; Ramp[2] = c; Ramp[3] = d; Ramp[4] = e; Emissive = emissive; Spec = spec; }

        public static Color32 C(float r, float g, float b) => new Color32(B(r), B(g), B(b), 255);
        private static byte B(float v) => (byte)Math.Max(0, Math.Min(255, (int)(v + 0.5f)));
        public static Color32 Mix(Color32 a, Color32 b, float t) => C(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);
    }

    /// <summary>
    ///  0.99.2 — FORJA DE ICONOS: dibuja pixel-art CON RELIEVE a partir de formas
    ///  (cajas, cápsulas, elipses, polígonos...). Cada forma sabe a qué distancia
    ///  está su borde, y de ahí sale su inclinación y cuánta luz le da (siempre de
    ///  arriba a la izquierda, como las ratas). Al final se le pone el contorno.
    ///
    ///  No usa nada del motor de Unity salvo Color32, así que se puede ver sin
    ///  abrirlo: <c>tools\ver-armas.ps1</c>.
    ///
    ///  Coordenadas: el centro es (0,0), X a la derecha, Y hacia ARRIBA, en píxeles.
    /// </summary>
    public sealed class IconForge
    {
        public readonly int N;
        private readonly int[] tone;          // -1 = vacío
        private readonly ForgeMat[] mat;
        private float cos = 1f, sin, tx, ty, sc = 1f;

        public IconForge(int n)
        {
            N = n; tone = new int[n * n]; mat = new ForgeMat[n * n];
            for (int i = 0; i < tone.Length; i++) tone[i] = -1;
        }

        /// <summary>Lo que se dibuje a partir de aquí va movido, girado (grados) y escalado.</summary>
        public IconForge At(float x = 0f, float y = 0f, float deg = 0f, float scale = 1f)
        {
            tx = x; ty = y; sc = scale;
            cos = (float)Math.Cos(deg * Math.PI / 180.0); sin = (float)Math.Sin(deg * Math.PI / 180.0);
            return this;
        }

        // ------------------------------------------------------------------
        //  FORMAS (distancia con signo: negativa = dentro)
        // ------------------------------------------------------------------
        public IconForge Box(float x, float y, float w, float h, ForgeMat m, float round = 1f, float bevel = 2f, bool line = true)
            => Add((px, py) =>
            {
                float qx = Math.Abs(px - x) - w * 0.5f + round, qy = Math.Abs(py - y) - h * 0.5f + round;
                float ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
                return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - round;
            }, m, bevel, line);

        /// <summary>Barra redonda de un punto a otro (con distinto grosor en cada punta si se quiere).</summary>
        public IconForge Bar(float x1, float y1, float x2, float y2, float r, ForgeMat m, float r2 = -1f, bool line = true)
        {
            if (r2 < 0f) r2 = r;
            float dx = x2 - x1, dy = y2 - y1, len2 = Math.Max(0.0001f, dx * dx + dy * dy);
            return Add((px, py) =>
            {
                float t = Math.Max(0f, Math.Min(1f, ((px - x1) * dx + (py - y1) * dy) / len2));
                float ex = px - x1 - dx * t, ey = py - y1 - dy * t;
                return (float)Math.Sqrt(ex * ex + ey * ey) - (r + (r2 - r) * t);
            }, m, Math.Max(r, r2), line);
        }

        /// <summary>Tubo: como una barra pero con las puntas PLANAS (cañones).</summary>
        public IconForge Tube(float x1, float x2, float y, float r, ForgeMat m, float r2 = -1f, bool line = true)
        {
            if (r2 < 0f) r2 = r;
            return Add((px, py) =>
            {
                float t = Math.Max(0f, Math.Min(1f, (px - x1) / (x2 - x1)));
                float side = Math.Abs(py - y) - (r + (r2 - r) * t);
                float ends = Math.Max(x1 - px, px - x2);
                return ends > 0f ? Math.Max(side, ends) : side;   // las puntas no redondean la luz
            }, m, Math.Max(r, r2), line);
        }

        public IconForge Ell(float x, float y, float rx, float ry, ForgeMat m, float bevel = -1f, bool line = true)
        {
            float rm = Math.Min(rx, ry);
            return Add((px, py) =>
            {
                float ex = (px - x) / rx, ey = (py - y) / ry;
                return ((float)Math.Sqrt(ex * ex + ey * ey) - 1f) * rm;
            }, m, bevel < 0f ? rm : bevel, line);
        }

        /// <summary>Aro; con <paramref name="a0"/>/<paramref name="a1"/> (grados) es un arco.</summary>
        public IconForge Ring(float x, float y, float radius, float thick, ForgeMat m, float a0 = 0f, float a1 = 360f, bool line = true)
            => Add((px, py) =>
            {
                float ex = px - x, ey = py - y, d = (float)Math.Sqrt(ex * ex + ey * ey);
                if (a1 - a0 < 359f)
                {
                    float a = (float)(Math.Atan2(ey, ex) * 180.0 / Math.PI);
                    while (a < a0) a += 360f;
                    if (a > a1) return 9f;
                }
                return Math.Abs(d - radius) - thick * 0.5f;
            }, m, thick * 0.5f, line);

        /// <summary>Polígono (puntos x,y seguidos).</summary>
        public IconForge Poly(ForgeMat m, float bevel, params float[] p) => Add((px, py) => PolyDist(p, px, py), m, bevel, true);

        /// <summary>Llama: tres lenguas una dentro de otra (roja, naranja, amarilla).</summary>
        public IconForge Fire(float x, float y, float w, float h, float lean = 0f)
        {
            Tongue(x, y, w, h, lean, FireOuter);
            Tongue(x, y + h * 0.03f, w * 0.68f, h * 0.70f, lean * 0.7f, FireMid);
            Tongue(x, y + h * 0.05f, w * 0.38f, h * 0.42f, lean * 0.4f, FireCore);
            return this;
        }
        private void Tongue(float x, float y, float w, float h, float lean, ForgeMat m)
        {
            float hw = w * 0.5f;
            Add((px, py) =>
            {
                float t = (py - y) / h;
                if (t < 0f || t > 1f) return 3f;
                float cx = x + lean * t * t;
                // gota: ancha abajo y afilada arriba, con un bocado a un lado
                float half = hw * (t < 0.28f ? (float)Math.Sqrt(Math.Max(0f, 1f - (0.28f - t) * (0.28f - t) / 0.0784f)) * 0.55f + 0.45f * (t / 0.28f) : (float)Math.Pow(1f - (t - 0.28f) / 0.72f, 0.85f));
                half *= 1f + 0.16f * (float)Math.Sin(t * 13f + x);
                return Math.Abs(px - cx) - half;
            }, m, hw, false);
        }
        public static readonly ForgeMat FireOuter = new ForgeMat(ForgeMat.C(190, 36, 20), ForgeMat.C(216, 52, 20), ForgeMat.C(236, 78, 22), ForgeMat.C(246, 98, 24), ForgeMat.C(250, 112, 28), true);
        public static readonly ForgeMat FireMid = new ForgeMat(ForgeMat.C(246, 110, 24), ForgeMat.C(252, 134, 28), ForgeMat.C(255, 156, 34), ForgeMat.C(255, 178, 44), ForgeMat.C(255, 196, 60), true);
        public static readonly ForgeMat FireCore = new ForgeMat(ForgeMat.C(255, 200, 60), ForgeMat.C(255, 218, 84), ForgeMat.C(255, 234, 120), ForgeMat.C(255, 246, 172), ForgeMat.C(255, 254, 226), true);

        /// <summary>Un píxel suelto de un tono del material (remaches, brillos, ojos).</summary>
        public IconForge Dot(float x, float y, ForgeMat m, int t = 2, int size = 1)
        {
            float wx = (x * cos - y * sin) * sc + tx, wy = (x * sin + y * cos) * sc + ty;
            int ix = (int)Math.Floor(wx + N * 0.5f - (size - 1) * 0.5f), iy = (int)Math.Floor(wy + N * 0.5f - (size - 1) * 0.5f);
            for (int j = 0; j < size; j++) for (int i = 0; i < size; i++)
                {
                    int X = ix + i, Y = iy + j;
                    if (X < 0 || Y < 0 || X >= N || Y >= N) continue;
                    int k = Y * N + X; tone[k] = t; mat[k] = m;
                }
            return this;
        }

        /// <summary>Raya de 1 píxel.</summary>
        public IconForge Line(float x1, float y1, float x2, float y2, ForgeMat m, int t = 2)
        {
            int n = (int)Math.Ceiling(Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1)) * sc * 1.3f) + 1;
            for (int i = 0; i <= n; i++) Dot(x1 + (x2 - x1) * i / n, y1 + (y2 - y1) * i / n, m, t);
            return this;
        }

        // ------------------------------------------------------------------
        //  RELLENO CON LUZ
        // ------------------------------------------------------------------
        private const float Lx = -0.474f, Ly = 0.71f, Lz = 0.521f;   // de arriba a la izquierda y de frente

        private IconForge Add(Func<float, float, float> sdf, ForgeMat m, float bevel, bool line)
        {
            float icos = cos, isin = sin, itx = tx, ity = ty, isc = sc;
            float D(float cx, float cy)
            {
                float ax = (cx - itx) / isc, ay = (cy - ity) / isc;
                return sdf(ax * icos + ay * isin, -ax * isin + ay * icos) * isc;
            }
            float bv = Math.Max(0.5f, bevel * sc);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float cx = x + 0.5f - N * 0.5f, cy = y + 0.5f - N * 0.5f;
                    float d = D(cx, cy);
                    int i = y * N + x;
                    if (d > 0f)
                    {
                        // Raya de sombra de esta pieza sobre lo que tiene detrás: separa las partes
                        if (line && d < 0.95f && tone[i] >= 0 && !mat[i].Emissive) tone[i] = 0;
                        continue;
                    }
                    float gx = D(cx + 0.35f, cy) - D(cx - 0.35f, cy), gy = D(cx, cy + 0.35f) - D(cx, cy - 0.35f);
                    float gl = (float)Math.Sqrt(gx * gx + gy * gy);
                    if (gl > 1e-4f) { gx /= gl; gy /= gl; } else { gx = gy = 0f; }
                    float tilt = 1f - Math.Min(1f, -d / bv);
                    tilt *= 0.96f;
                    float nz = (float)Math.Sqrt(Math.Max(0f, 1f - tilt * tilt));
                    int t;
                    if (m.Emissive)
                    {
                        float k = 1f - tilt;
                        t = k > 0.8f ? 4 : k > 0.55f ? 3 : k > 0.3f ? 2 : k > 0.12f ? 1 : 0;
                    }
                    else
                    {
                        float v = gx * tilt * Lx + gy * tilt * Ly + nz * Lz;
                        t = v > m.Spec ? 4 : v > 0.76f ? 3 : v > 0.36f ? 2 : v > 0.02f ? 1 : 0;
                    }
                    tone[i] = t; mat[i] = m;
                }
            return this;
        }

        private static float PolyDist(float[] p, float x, float y)
        {
            int n = p.Length / 2;
            float best = float.MaxValue; bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float ax = p[j * 2], ay = p[j * 2 + 1], bx = p[i * 2], by = p[i * 2 + 1];
                float ex = bx - ax, ey = by - ay, wx = x - ax, wy = y - ay;
                float t = Math.Max(0f, Math.Min(1f, (wx * ex + wy * ey) / Math.Max(1e-5f, ex * ex + ey * ey)));
                float dx = wx - ex * t, dy = wy - ey * t;
                best = Math.Min(best, dx * dx + dy * dy);
                if ((ay > y) != (by > y) && x < (bx - ax) * (y - ay) / (by - ay) + ax) inside = !inside;
            }
            float d = (float)Math.Sqrt(best);
            return inside ? -d : d;
        }

        // ------------------------------------------------------------------
        //  RESULTADO
        // ------------------------------------------------------------------
        private static readonly Color32 Outline = new Color32(20, 13, 20, 255);

        /// <summary>
        ///  Píxeles finales (fila 0 = abajo, como las texturas de Unity) con el
        ///  contorno puesto. Lo que brilla con luz propia lleva el contorno de su
        ///  color más oscuro: una llama con borde negro parece una pegatina.
        /// </summary>
        public Color32[] Bake()
        {
            var o = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int i = y * N + x;
                    if (tone[i] >= 0) { o[i] = mat[i].Ramp[tone[i]]; continue; }
                    bool solid = false; ForgeMat glow = null;
                    for (int k = 0; k < 4; k++)
                    {
                        int X = x + (k == 0 ? 1 : k == 1 ? -1 : 0), Y = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (X < 0 || Y < 0 || X >= N || Y >= N) continue;
                        int j = Y * N + X;
                        if (tone[j] < 0) continue;
                        if (mat[j].Emissive) glow = mat[j]; else solid = true;
                    }
                    if (solid) o[i] = Outline;
                    else if (glow != null) o[i] = ForgeMat.Mix(glow.Ramp[0], Outline, 0.45f);
                }
            return o;
        }
    }
}
