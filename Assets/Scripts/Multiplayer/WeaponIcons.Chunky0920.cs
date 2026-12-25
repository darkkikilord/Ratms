using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.20 — Los iconos del arsenal, con píxel gordo: el dibujo de la forja (160×160, liso y brillante) parecía de
    ///  otro juego al lado de las ratas. Se junta de 2 en 2, se deja en pocos tonos y se le pone contorno oscuro.
    ///  Devuelve el mismo tamaño que entra. Solo cálculo (lo usa también tools\ver-armas.ps1).
    /// </summary>
    public static partial class WeaponIcons
    {
        private const float Tones = 6f;

        public static Color32[] Chunky(Color32[] px, int side)
        {
            if (px == null || px.Length != side * side || (side & 1) != 0) return px;
            int n = side / 2; var on = new bool[n * n]; var col = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int k = 0; k < 4; k++) { var p = px[(y * 2 + (k >> 1)) * side + x * 2 + (k & 1)]; float w = p.a / 255f; r += p.r * w; g += p.g * w; b += p.b * w; a += w; }
                    if (a < 1.7f) continue;
                    r /= a; g /= a; b /= a; on[y * n + x] = true;
                    float top = Mathf.Max(1f, Mathf.Max(r, Mathf.Max(g, b))), tone = Mathf.Max(1f, Mathf.Round(top / 255f * Tones)) / Tones * 255f / top, gray = (r + g + b) / 3f;
                    col[y * n + x] = new Color32(Step(r, gray, tone), Step(g, gray, tone), Step(b, gray, tone), 255);
                }
            bool On(int x, int y) => x >= 0 && y >= 0 && x < n && y < n && on[y * n + x];
            var o = new Color32[px.Length]; var ink = new Color32(26, 20, 30, 255);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (!on[y * n + x]) continue;
                    bool edge = !On(x + 1, y) || !On(x - 1, y) || !On(x, y + 1) || !On(x, y - 1); var c = edge ? ink : col[y * n + x]; int i = y * 2 * side + x * 2;
                    o[i] = o[i + 1] = o[i + side] = o[i + side + 1] = c;
                }
            return o;
        }

        private static byte Step(float v, float gray, float tone) => (byte)Mathf.Clamp(Mathf.Round((v + (gray - v) * 0.06f) * tone / 12f) * 12f, 0f, 255f);
    }
}
