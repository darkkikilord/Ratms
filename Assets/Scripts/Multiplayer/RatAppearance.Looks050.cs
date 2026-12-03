using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — PINTAR LA RATA: color del pelaje a elegir (rueda de 31 tonos),
    ///  patrón encima (rayas, manchas, lunares, degradado, camuflaje, cuadros,
    ///  estrellas) con su propio color, y los sombreros nuevos (fiesta,
    ///  cocinero, cascos gamer, cono de obra y tiara).
    /// </summary>
    public partial class RatAppearance
    {
        private static Color32 Shift(Color32 c, float k) => k >= 0f ? Lighten(c, k) : Darken(c, -k);

        /// <summary>Aplica el color de pelaje y el del patrón elegidos en "Mi equipo".</summary>
        private static Palette Paint050(Palette p, RatLook look)
        {
            if (look.furHue > 0)
            {
                var c = RatLook.HueColor(look.furHue, RatLook.FurHues);
                p.fur = c; p.furL = Shift(c, 0.2f); p.furD = Shift(c, -0.32f);
                p.belly = Shift(c, 0.38f); p.bellyD = Shift(c, 0.18f);
            }
            if (look.pattern != RatLook.PatternType.Ninguno)
                p.spot = look.patHue > 0 ? RatLook.HueColor(look.patHue, RatLook.PatHues, 0.7f, 0.7f) : Shift(p.fur, -0.55f);
            return p;
        }

        /// <summary>Pinta el patrón sobre el pelaje (material Spot = color del patrón).</summary>
        private static void Pattern050(byte[] mat, sbyte[] shade, RatLook look, System.Random rng)
        {
            void P(int x, int y) => Set(mat, shade, x, y, Spot, 0, onlyIf: Fur);
            switch (look.pattern)
            {
                case RatLook.PatternType.Rayas:
                    for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) if ((x + y) % 5 < 2) P(x, y);
                    break;
                case RatLook.PatternType.Manchas:
                    for (int k = 0; k < 6; k++)
                    {
                        int cx = 5 + rng.Next(22), cy = 3 + rng.Next(22);
                        float r = 1.5f + (float)rng.NextDouble() * 2f;
                        for (int y = cy - 4; y <= cy + 4; y++) for (int x = cx - 4; x <= cx + 4; x++)
                            if ((x - cx) * (x - cx) * 0.8f + (y - cy) * (y - cy) <= r * r) P(x, y);
                    }
                    break;
                case RatLook.PatternType.Lunares:
                    for (int y = 1; y < S; y += 4) for (int x = (y / 4) % 2 * 2; x < S; x += 4) { P(x, y); P(x + 1, y); P(x, y + 1); P(x + 1, y + 1); }
                    break;
                case RatLook.PatternType.Degradado:
                    // La mitad de abajo del cuerpo del color del patrón, con borde desigual
                    {
                        var a = AnatomyOf(look.body);
                        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                            if (y < a.by + Mathf.Sin(x * 0.9f) * 0.8f) P(x, y);
                    }
                    break;
                case RatLook.PatternType.Camuflaje:
                    for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                    {
                        float n = Mathf.PerlinNoise(x * 0.35f + look.variant, y * 0.35f);
                        if (n > 0.62f) P(x, y);
                        else if (n < 0.33f && mat[y * S + x] == Fur) shade[y * S + x] = -1;
                    }
                    break;
                case RatLook.PatternType.Cuadros:
                    for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) if (((x / 3) + (y / 3)) % 2 == 0) P(x, y);
                    break;
                case RatLook.PatternType.Estrellas:
                    for (int k = 0; k < 6; k++)
                    {
                        int cx = 5 + rng.Next(22), cy = 3 + rng.Next(22);
                        P(cx, cy); P(cx - 1, cy); P(cx + 1, cy); P(cx, cy - 1); P(cx, cy + 1);
                    }
                    break;
            }
        }

        private static void DrawHat050(byte[] mat, sbyte[] shade, RatLook look, Anat a, float hx, float hy, float domeX, float domeY, float rx)
        {
            int cx = Mathf.RoundToInt(domeX), by = Mathf.RoundToInt(domeY);
            switch (look.hat)
            {
                case RatLook.HatType.Fiesta:   // cucurucho a rayas con pompón
                    for (int y = 0; y < 8; y++)
                    {
                        int half = Mathf.RoundToInt((8 - y) * 0.45f);
                        for (int x = -half; x <= half; x++) Set(mat, shade, cx + x, by + y, (y / 2) % 2 == 0 ? Band : Bandage, (sbyte)(x < 0 ? 1 : 0));
                    }
                    Dot(mat, shade, cx, by + 8.5f, 1f, Gold);
                    break;
                case RatLook.HatType.Chef:   // gorro de cocinero, alto y abombado
                    for (int y = 0; y < 3; y++) for (int x = -Mathf.RoundToInt(rx * 0.6f); x <= Mathf.RoundToInt(rx * 0.6f); x++) Set(mat, shade, cx + x, by + y, Bandage, (sbyte)(y == 0 ? -1 : 0));
                    Ellipse(mat, shade, cx - 1.5f, by + 5f, 2.6f, 2.6f, Bandage);
                    Ellipse(mat, shade, cx + 1.5f, by + 5.5f, 2.6f, 2.6f, Bandage);
                    Ellipse(mat, shade, cx, by + 6.5f, 2.4f, 2.2f, Bandage);
                    break;
                case RatLook.HatType.Auriculares:   // cascos gamer del color del equipo
                    for (float t = 0f; t <= Mathf.PI; t += 0.12f)
                        Set(mat, shade, Mathf.RoundToInt(hx + Mathf.Cos(t) * (a.hrx + 0.6f)), Mathf.RoundToInt(hy + Mathf.Sin(t) * (a.hry + 1.2f)), Felt, 0);
                    Ellipse(mat, shade, hx - a.hrx - 0.3f, hy, 1.3f, 1.8f, Band);
                    Ellipse(mat, shade, hx + a.hrx * 0.3f, hy + 0.3f, 1.1f, 1.6f, BandD);
                    for (int k = 1; k <= 3; k++) Set(mat, shade, Mathf.RoundToInt(hx - a.hrx - 0.3f) + k, Mathf.RoundToInt(hy - 1.8f) - k / 2, Felt, 0);   // micrófono
                    Set(mat, shade, Mathf.RoundToInt(hx - a.hrx + 3f), Mathf.RoundToInt(hy - 3f), Red, 1);
                    break;
                case RatLook.HatType.Cono:   // cono de obra naranja con banda blanca
                    for (int y = 0; y < 8; y++)
                    {
                        int half = Mathf.RoundToInt((9 - y) * 0.42f);
                        for (int x = -half; x <= half; x++) Set(mat, shade, cx + x, by + y, y == 3 || y == 4 ? Bandage : Ember, (sbyte)(x < 0 ? 1 : x == half ? -1 : 0));
                    }
                    for (int x = -Mathf.RoundToInt(rx * 0.7f); x <= Mathf.RoundToInt(rx * 0.7f); x++) Set(mat, shade, cx + x, by - 1, Ember, -1);   // base
                    break;
                case RatLook.HatType.Tiara:   // tiara dorada con una gema
                    for (int x = -3; x <= 3; x++) Set(mat, shade, cx + x, by, Gold, 0);
                    Set(mat, shade, cx - 3, by + 1, Gold, 1); Set(mat, shade, cx, by + 1, Gold, 1); Set(mat, shade, cx + 3, by + 1, Gold, 1);
                    Set(mat, shade, cx, by + 2, Red, 1); Set(mat, shade, cx, by + 3, Gold, 1);
                    break;
            }
        }
    }
}
