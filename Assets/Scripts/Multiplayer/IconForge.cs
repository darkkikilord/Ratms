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
        /// <summary>0.99.7 — Textura fina: 0 lisa · 1 vetas de madera · 2 metal cepillado · 3 rugosa (tela, roca, queso).</summary>
        public int Grain;
        public ForgeMat Tex(int grain) { Grain = grain; return this; }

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
    ///  0.99.2 — FORJA DE ICONOS: dibuja CON RELIEVE a partir de formas (cajas, cápsulas,
    ///  elipses, polígonos...). Cada forma sabe a qué distancia está su borde, y de ahí sale su
    ///  inclinación y cuánta luz le da (siempre de arriba a la izquierda, como las ratas). Al
    ///  final se le pone el contorno.
    ///
    ///  0.99.7 — ALTA RESOLUCIÓN: las medidas de los dibujos siguen siendo las mismas, pero cada
    ///  unidad son ahora <see cref="Q"/>×<see cref="Q"/> píxeles (y por dentro el doble, para
    ///  que los bordes salgan suaves). Con más sitio, además: la luz pasa de un tono a otro sin
    ///  escalones, las piezas se dan sombra, el metal brilla en el canto y la madera tiene vetas.
    ///
    ///  No usa nada del motor de Unity salvo Color32, así que se puede ver sin abrirlo
    ///  (<c>tools\ver-armas.ps1</c>) y hornear en segundo plano.
    ///
    ///  Coordenadas: el centro es (0,0), X a la derecha, Y hacia ARRIBA, en píxeles de los de antes.
    /// </summary>
    public sealed partial class IconForge
    {
        /// <summary>Píxeles finales por unidad de dibujo.</summary>
        public const int Q = 4;
        private const int K = Q * 2;          // por dentro, el doble

        /// <summary>Lado del dibujo en unidades (las de antes).</summary>
        public readonly int N;
        /// <summary>Lado de lo que sale de <see cref="Bake"/>.</summary>
        public int Px => N * Q;
        /// <summary>Para la mano: sin los adornos sueltos del icono (cartuchos, estrellitas...).</summary>
        public bool Hand;
        private bool muted;
        /// <summary>Lo que viene después es un adorno del icono: en la mano no se pinta.</summary>
        public IconForge Extra(bool on = true) { muted = on && Hand; return this; }

        private readonly int S;               // lado por dentro
        private readonly Color32[] col;       // a = 0 vacío · 255 lleno
        private readonly bool[] glows;
        private readonly ForgeMat[] mat;
        private float cos = 1f, sin, tx, ty, sc = 1f;
        private float bx, by, bdeg, bs = 1f;

        public IconForge(int n)
        {
            N = n; S = n * K; col = new Color32[S * S]; glows = new bool[S * S]; mat = new ForgeMat[S * S];
        }

        /// <summary>Mueve, gira y escala TODO lo que venga después, por encima de <see cref="At"/>.</summary>
        public IconForge Base(float x, float y, float deg, float scale) { bx = x; by = y; bdeg = deg; bs = scale; return At(); }

        /// <summary>Lo que se dibuje a partir de aquí va movido, girado (grados) y escalado.</summary>
        public IconForge At(float x = 0f, float y = 0f, float deg = 0f, float scale = 1f)
        {
            float bc = (float)Math.Cos(bdeg * Math.PI / 180.0), bn = (float)Math.Sin(bdeg * Math.PI / 180.0);
            tx = bx + (x * bc - y * bn) * bs; ty = by + (x * bn + y * bc) * bs; sc = scale * bs;
            deg += bdeg;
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
            }, m, thick * 0.5f, line, a1 - a0 >= 359f);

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
            }, m, hw, false, false);
        }
        public static readonly ForgeMat FireOuter = new ForgeMat(ForgeMat.C(190, 36, 20), ForgeMat.C(216, 52, 20), ForgeMat.C(236, 78, 22), ForgeMat.C(246, 98, 24), ForgeMat.C(250, 112, 28), true);
        public static readonly ForgeMat FireMid = new ForgeMat(ForgeMat.C(246, 110, 24), ForgeMat.C(252, 134, 28), ForgeMat.C(255, 156, 34), ForgeMat.C(255, 178, 44), ForgeMat.C(255, 196, 60), true);
        public static readonly ForgeMat FireCore = new ForgeMat(ForgeMat.C(255, 200, 60), ForgeMat.C(255, 218, 84), ForgeMat.C(255, 234, 120), ForgeMat.C(255, 246, 172), ForgeMat.C(255, 254, 226), true);

        /// <summary>Un punto (remaches, brillos, ojos). <paramref name="t"/>: tono de la rampa, 0-4.</summary>
        public IconForge Dot(float x, float y, ForgeMat m, int t = 2, int size = 1)
        {
            Blot(x * cos - y * sin, x * sin + y * cos, m, t, size * 0.56f * Math.Max(0.8f, Math.Min(1f, sc * 1.4f)));
            return this;
        }

        private void Blot(float ox, float oy, ForgeMat m, int t, float r)
        {
            if (muted) return;
            float wx = ox * sc + tx + N * 0.5f, wy = oy * sc + ty + N * 0.5f;
            int x0 = Math.Max(0, (int)((wx - r) * K)), x1 = Math.Min(S - 1, (int)((wx + r) * K) + 1), y0 = Math.Max(0, (int)((wy - r) * K)), y1 = Math.Min(S - 1, (int)((wy + r) * K) + 1);
            for (int py = y0; py <= y1; py++)
                for (int px = x0; px <= x1; px++)
                {
                    float dx = (px + 0.5f) / K - wx, dy = (py + 0.5f) / K - wy;
                    if (dx * dx + dy * dy > r * r) continue;
                    int k = py * S + px; col[k] = m.Ramp[t]; mat[k] = m; glows[k] = m.Emissive;
                }
        }

        /// <summary>Raya fina.</summary>
        public IconForge Line(float x1, float y1, float x2, float y2, ForgeMat m, int t = 2)
        {
            float len = (float)Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1)) * sc;
            int n = (int)Math.Ceiling(len * 5f) + 1;
            for (int i = 0; i <= n; i++)
            {
                float x = x1 + (x2 - x1) * i / n, y = y1 + (y2 - y1) * i / n;
                Blot(x * cos - y * sin, x * sin + y * cos, m, t, 0.42f);
            }
            return this;
        }

        // ------------------------------------------------------------------
        //  RELLENO CON LUZ
        // ------------------------------------------------------------------
        private const float Lx = -0.474f, Ly = 0.71f, Lz = 0.521f;   // de arriba a la izquierda y de frente
        private const float Shadow = 1.7f;                          // hasta dónde llega la sombra de una pieza (unidades)

        /// <param name="tight">La distancia que da la forma nunca se pasa de la de verdad (permite saltarse zonas enteras)</param>
        private IconForge Add(Func<float, float, float> sdf, ForgeMat m, float bevel, bool line, bool tight = true)
        {
            if (muted) return this;
            float icos = cos, isin = sin, itx = tx, ity = ty, isc = sc;
            float D(float cx, float cy)
            {
                float ax = (cx - itx) / isc, ay = (cy - ity) / isc;
                return sdf(ax * icos + ay * isin, -ax * isin + ay * icos) * isc;
            }
            float bv = Math.Max(0.5f, bevel * sc), reach = line ? Shadow : 0f, half = N * 0.5f;
            for (int ty0 = 0; ty0 < N; ty0++)
                for (int tx0 = 0; tx0 < N; tx0++)
                {
                    if (tight && D(tx0 + 0.5f - half, ty0 + 0.5f - half) > 0.75f + reach) continue;
                    for (int y = ty0 * K; y < ty0 * K + K; y++)
                        for (int x = tx0 * K; x < tx0 * K + K; x++)
                            Paint(x, y);
                }
            return this;

            void Paint(int x, int y)
            {
                float cx = (x + 0.5f) / K - half, cy = (y + 0.5f) / K - half, d = D(cx, cy);
                int i = y * S + x;
                if (d > 0f)
                {
                    // Sombra de esta pieza sobre lo que tiene detrás: separa las partes
                    if (!line || d >= Shadow || col[i].a == 0 || glows[i]) return;
                    float k = 1f - d / Shadow;
                    k = d < 0.34f ? 0.80f : 0.52f * k * k;
                    col[i] = Dark(col[i], k);
                    return;
                }
                const float e = 0.22f;
                float gx = D(cx + e, cy) - D(cx - e, cy), gy = D(cx, cy + e) - D(cx, cy - e);
                float gl = (float)Math.Sqrt(gx * gx + gy * gy);
                if (gl > 1e-4f) { gx /= gl; gy /= gl; } else { gx = gy = 0f; }
                float tilt = (1f - Math.Min(1f, -d / bv)) * 0.96f;
                float tone;
                if (m.Emissive) tone = Math.Min(4f, Math.Max(0f, (1f - tilt) * 4.6f - 0.2f));
                else
                {
                    float nz = (float)Math.Sqrt(Math.Max(0f, 1f - tilt * tilt));
                    float v = gx * tilt * Lx + gy * tilt * Ly + nz * Lz;
                    // De la luz al tono, sin escalones (los mismos cortes que tenía: 0,02 · 0,36 · 0,76)
                    tone = v < 0.19f ? Math.Max(0f, 1f + (v - 0.19f) / 0.30f) : v < 0.56f ? 1f + (v - 0.19f) / 0.37f : Math.Min(3f, 2f + (v - 0.56f) / 0.32f);
                    if (m.Spec < 1.5f) { float s = Math.Max(0f, Math.Min(1f, (v - m.Spec + 0.07f) / 0.09f)); tone += (4f - tone) * s * s; }
                    if (m.Grain != 0) tone = Math.Max(0f, Math.Min(4f, tone + Texture(m.Grain, (cx - itx) * icos + (cy - ity) * isin, -(cx - itx) * isin + (cy - ity) * icos)));
                    // Canto gastado: el metal brilla justo en el borde que mira a la luz
                    if (m.Spec < 1.5f && d > -0.42f && gx * Lx + gy * Ly > 0.35f && bv > 0.9f) tone = Math.Min(4f, tone + 0.55f);
                }
                int a = Math.Min(3, (int)tone);
                col[i] = ForgeMat.Mix(m.Ramp[a], m.Ramp[a + 1], tone - a);
                mat[i] = m; glows[i] = m.Emissive;
            }
        }

        private static Color32 Dark(Color32 c, float k) => ForgeMat.Mix(c, new Color32(22, 12, 28, 255), k);

        private static float Hash(int x, int y) { int h = unchecked(x * 374761393 + y * 668265263); h = unchecked((h ^ (h >> 13)) * 1274126177); return ((h ^ (h >> 16)) & 1023) / 1023f; }
        private static float Noise(float x, float y)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = x - ix, fy = y - iy; fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(ix, iy) + (Hash(ix + 1, iy) - Hash(ix, iy)) * fx, b = Hash(ix, iy + 1) + (Hash(ix + 1, iy + 1) - Hash(ix, iy + 1)) * fx;
            return a + (b - a) * fy;
        }
        private static float Texture(int kind, float x, float y)
        {
            if (kind == 1)   // vetas a lo largo de la pieza
            {
                float w = Noise(x * 0.16f, y * 0.5f) * 5f, v = (float)Math.Sin(y * 4.2f + w * 2.2f);
                return v > 0.55f ? -0.42f : (Noise(x * 0.5f, y * 3.4f) - 0.5f) * 0.5f;
            }
            if (kind == 2) return (Noise(x * 0.35f, y * 5f) - 0.5f) * 0.34f;
            return (Noise(x * 1.9f, y * 1.9f) - 0.5f) * 0.55f + (Noise(x * 4.3f, y * 4.3f) - 0.5f) * 0.25f;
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

        /// <summary>Lo pintado, en unidades desde el centro (sin contar el contorno): para encajar el dibujo en la mano.</summary>
        public (float x0, float y0, float x1, float y1) Bounds()
        {
            int x0 = S, y0 = S, x1 = -1, y1 = -1;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) if (col[y * S + x].a != 0) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            float h = N * 0.5f;
            return ((float)x0 / K - h, (float)y0 / K - h, (x1 + 1f) / K - h, (y1 + 1f) / K - h);
        }

        public struct Pic { public Color32[] px; public int w, h; }
        /// <summary>Quita el aire de alrededor (deja 1 píxel).</summary>
        public Pic Crop(Color32[] p)
        {
            int n = Px, x0 = n, y0 = n, x1 = -1, y1 = -1;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (p[y * n + x].a != 0) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) return new Pic { px = new Color32[1], w = 1, h = 1 };
            x0 = Math.Max(0, x0 - 1); y0 = Math.Max(0, y0 - 1); x1 = Math.Min(n - 1, x1 + 1); y1 = Math.Min(n - 1, y1 + 1);
            var o = new Pic { w = x1 - x0 + 1, h = y1 - y0 + 1 };
            o.px = new Color32[o.w * o.h];
            for (int y = 0; y < o.h; y++) Array.Copy(p, (y0 + y) * n + x0, o.px, y * o.w, o.w);
            return o;
        }

        /// <summary>
        ///  Píxeles finales (<see cref="Px"/> de lado, fila 0 = abajo, como las texturas de
        ///  Unity) con el contorno puesto. Lo que brilla con luz propia lleva el contorno de su
        ///  color más oscuro: una llama con borde negro parece una pegatina.
        /// </summary>
        public Color32[] Bake(float outline = -1f)
        {
            if (outline < 0f) outline = Edge;
            // Distancia de cada hueco a lo pintado más cercano (en dos pasadas)
            int far = 1 << 20, reach = (int)(outline * K * 10f);
            var dist = new int[S * S]; var near = new int[S * S];
            for (int i = 0; i < dist.Length; i++) { dist[i] = col[i].a != 0 ? 0 : far; near[i] = i; }
            void Try(int i, int j, int c) { if (dist[j] + c < dist[i]) { dist[i] = dist[j] + c; near[i] = near[j]; } }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int i = y * S + x;
                    if (x > 0) Try(i, i - 1, 10);
                    if (y > 0) { Try(i, i - S, 10); if (x > 0) Try(i, i - S - 1, 14); if (x < S - 1) Try(i, i - S + 1, 14); }
                }
            for (int y = S - 1; y >= 0; y--)
                for (int x = S - 1; x >= 0; x--)
                {
                    int i = y * S + x;
                    if (x < S - 1) Try(i, i + 1, 10);
                    if (y < S - 1) { Try(i, i + S, 10); if (x > 0) Try(i, i + S - 1, 14); if (x < S - 1) Try(i, i + S + 1, 14); }
                }
            Color32 At2(int i)
            {
                if (dist[i] == 0) return col[i];
                if (dist[i] > reach) return default;
                int j = near[i];
                if (glows[j]) return ForgeMat.Mix(mat[j].Ramp[0], Outline, 0.45f);
                return ForgeMat.Mix(Outline, col[j], 0.10f);
            }
            int p = Px;
            var o = new Color32[p * p];
            for (int y = 0; y < p; y++)
                for (int x = 0; x < p; x++)
                {
                    int i = y * 2 * S + x * 2;
                    Color32 a = At2(i), b = At2(i + 1), c = At2(i + S), d = At2(i + S + 1);
                    int n = (a.a + b.a + c.a + d.a) / 255;
                    if (n == 0) { o[y * p + x] = new Color32(20, 13, 20, 0); continue; }   // transparente pero oscuro: sin halo claro en el borde
                    int R = 0, G = 0, B = 0;
                    void Sum(Color32 q) { if (q.a != 0) { R += q.r; G += q.g; B += q.b; } }
                    Sum(a); Sum(b); Sum(c); Sum(d);
                    o[y * p + x] = new Color32((byte)(R / n), (byte)(G / n), (byte)(B / n), (byte)(n * 255 / 4));
                }
            return o;
        }
    }
}
