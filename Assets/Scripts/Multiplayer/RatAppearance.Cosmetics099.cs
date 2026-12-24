using UnityEngine;
using C = Ratms.Networking.Cosmetics;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99 — DIBUJO DE LOS OBJETOS DE PERSONALIZACIÓN (catálogo en <see cref="Cosmetics"/>).
    ///  Cada ranura pinta con SU material (Cos*), que al pasar a color toma el color
    ///  elegido para esa ranura (con luz y sombra). Algunos detalles usan materiales
    ///  fijos (oro, metal, hueso, blanco…). Se diseña en una rejilla de 32×32 (U), con la Y hacia arriba.
    /// </summary>
    public partial class RatAppearance
    {
        // Un material por ranura (después de los de 0.24, que acaban en 34)
        private const byte CosHat = 35, CosFace = 36, CosMouth = 37, CosNeck = 38, CosBack = 39, CosHand = 40,
                           CosOut = 41, CosOut2 = 42, CosShoe = 43, CosTail = 44, CosTat = 45, CosPat = 46;

        /// <summary>Color de un material de ranura (o null si no es de ranura).</summary>
        private static Color32? CosColor(byte m, sbyte s, RatStyle st)
        {
            byte idx;
            switch (m)
            {
                case CosHat: idx = st.hatCol; break; case CosFace: idx = st.faceCol; break; case CosMouth: idx = st.mouthCol; break;
                case CosNeck: idx = st.neckCol; break; case CosBack: idx = st.backCol; break; case CosHand: idx = st.handCol; break;
                case CosOut: idx = st.outfitCol; break; case CosOut2: idx = st.outfit2Col; break; case CosShoe: idx = st.shoesCol; break;
                case CosTail: idx = st.tailCol; break; case CosTat: idx = st.tattooCol; break; case CosPat: idx = st.patternCol; break;
                default: return null;
            }
            var c = RatStyle.Palette[idx % RatStyle.Palette.Length];
            return s > 0 ? Lighten(c, 0.28f) : s < 0 ? Darken(c, 0.32f) : c;
        }

        // ------------------------------------------------------------
        //  Ayudas
        // ------------------------------------------------------------
        private static void P(byte[] mat, sbyte[] sh, float x, float y, byte m, int s = 0) => Set(mat, sh, Mathf.RoundToInt(x), Mathf.RoundToInt(y), m, (sbyte)s);
        private static void Line(byte[] mat, sbyte[] sh, float x0, float y0, float x1, float y1, byte m, int s = 0)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))));
            for (int i = 0; i <= n; i++) P(mat, sh, Mathf.Lerp(x0, x1, i / (float)n), Mathf.Lerp(y0, y1, i / (float)n), m, s);
        }
        private static void HLine(byte[] mat, sbyte[] sh, float x0, float x1, float y, byte m, int s = 0)
        {
            for (int x = Mathf.RoundToInt(x0); x <= Mathf.RoundToInt(x1); x++) Set(mat, sh, x, Mathf.RoundToInt(y), m, (sbyte)s);
        }
        /// <summary>Pinta solo donde ya hay rata (ropa, tatuajes, estampados).</summary>
        private static void OnBody(byte[] mat, sbyte[] sh, int x, int y, byte m, int s = 0)
        {
            if (!wide && (x < 0 || y < 0 || x >= U || y >= U)) return;
            byte cur = At(mat, x, y);
            if (cur == Fur || cur == Belly || cur == Spot || cur == Mange || cur == CosPat) Set(mat, sh, x, y, m, (sbyte)s);
        }

        /// <summary>Proporciones elegidas: cabeza, barriga, patas y cola.</summary>
        private static Anat Proportions(Anat a, RatStyle st)
        {
            float head = 1f + (st.headSize - 3) * 0.08f, belly = 1f + (st.bellySize - 3) * 0.07f;
            a.hrx *= head; a.hry *= head;
            a.brx *= belly; a.bry *= Mathf.Lerp(1f, belly, 0.6f); a.belRx *= belly; a.belRy *= belly;
            int dl = st.legSize - 3;
            if (dl != 0)
            {
                int nl = Mathf.Clamp(a.legH + dl, 1, 9);
                float shift = nl - a.legH;
                a.legH = nl;
                a.by += shift; a.hy += shift; a.armY += shift; a.tailY += shift;
            }
            a.tailLen *= 1f + (st.tailSize - 3) * 0.18f;
            return a;
        }

        // ============================================================
        //  CABEZA
        // ============================================================
        /// <summary>Gorro nuevo (si hay; si no, se queda el de <see cref="RatLook"/>).</summary>
        private static bool DrawHat099(byte[] mat, sbyte[] sh, RatStyle st, Anat a, float hx, float hy)
        {
            if (!(C.Get(RatStyle.Slot.Hat, st.hat) is C.Item it)) return false;
            const byte M = CosHat;
            float cx = hx - 0.4f, by = hy + a.hry * 0.55f, rx = Mathf.Max(a.hrx, 4.6f);
            int room = Mathf.Max(2, U - 1 - Mathf.RoundToInt(by));   // que no se salga por arriba
            int H(int want) => Mathf.Min(want, room);
            switch (it.fam)
            {
                case C.HDome:
                {
                    int h = H(it.a);
                    Dome(mat, sh, cx, by, rx * 0.95f, h, M);
                    if (it.b >= 1) HLine(mat, sh, cx + rx * 0.3f, cx + rx + 2f, by, M, -1);                     // visera
                    if (it.b == 2) HLine(mat, sh, cx - rx - 1f, cx + rx + 1f, by, M, -1);                         // ala alrededor
                    float top = by + h;
                    switch (it.c)
                    {
                        case 1: for (int k = 1; k <= 3; k++) P(mat, sh, cx, top + k, Metal, 1); break;
                        case 2: for (int k = 0; k < 4; k++) P(mat, sh, cx - k * 0.7f, top + 1 + (k < 2 ? k : 3 - k), Red, 1); break;
                        case 3: Line(mat, sh, cx - rx * 0.8f, by + h * 0.6f, cx - rx - 1.5f, by + h + 1.5f, Bone, 1); Line(mat, sh, cx + rx * 0.8f, by + h * 0.6f, cx + rx + 1.5f, by + h + 1.5f, Bone, 1); break;
                        case 4: P(mat, sh, cx, top + 1, Metal); HLine(mat, sh, cx - 2f, cx + 2f, top + 2, Red, 1); break;
                        case 5: Dot(mat, sh, cx, top + 1f, 1.2f, Bandage); break;
                        case 6: Line(mat, sh, cx, top, cx + 1f, top + 3f, Metal); Dot(mat, sh, cx + 1f, top + 3.5f, 0.8f, Red); break;
                        case 7: Dot(mat, sh, cx + rx * 0.4f, by + h * 0.6f, 1f, Lamp); break;
                        case 8: for (float x = cx - rx * 0.7f; x <= cx + rx * 0.5f; x += 1f) P(mat, sh, x, by + h + 0.6f - Mathf.Abs(x - cx) * 0.25f, M, 1); break;
                        case 9: P(mat, sh, cx + rx * 0.4f, by + h * 0.5f, Gold, 1); P(mat, sh, cx + rx * 0.4f + 1, by + h * 0.5f, Gold); break;
                    }
                    break;
                }
                case C.HCone:
                {
                    int h = H(it.a);
                    if (it.b == 2) { for (int y = 0; y < h; y++) { float half = (h - y) * rx * 0.45f; HLine(mat, sh, cx - half, cx + half, by + y, M, y == 0 ? -1 : 0); } break; }
                    for (int y = 0; y < h; y++)
                    {
                        float half = (h - y) / (float)h * rx * 0.75f;
                        float bend = it.c == 4 ? Mathf.Max(0f, y - h * 0.6f) * 0.8f : 0f;
                        byte m = it.c == 1 && (y / 2) % 2 == 1 ? Bandage : M;
                        HLine(mat, sh, cx - half - bend, cx + half - bend, by + y, m, y < h / 2 ? 0 : 1);
                    }
                    if (it.b == 1) HLine(mat, sh, cx - rx - 1.5f, cx + rx + 1.5f, by, it.c == 3 ? Bandage : M, -1);
                    if (it.c == 2) { P(mat, sh, cx - 1, by + h * 0.4f, Gold, 1); P(mat, sh, cx + 1, by + h * 0.65f, Gold, 1); }
                    if (it.c == 3) Dot(mat, sh, cx, by + h + 0.5f, 1.1f, Bandage);
                    if (it.c == 4) Dot(mat, sh, cx - h * 0.35f, by + h, 0.7f, M);
                    if (it.c == 5) { Dot(mat, sh, cx - 2.5f, by + h * 0.7f, 0.8f, Gold); Dot(mat, sh, cx + 2.5f, by + h * 0.7f, 0.8f, Gold); Dot(mat, sh, cx, by + h, 0.8f, Gold); }
                    break;
                }
                case C.HCyl:
                {
                    int h = H(it.a);
                    float half = rx * it.b / 100f;
                    for (int y = 1; y <= h; y++) HLine(mat, sh, cx - half, cx + half, by + y, M, y == 1 ? -1 : 0);
                    for (int y = 1; y <= h; y++) { P(mat, sh, cx - half, by + y, M, 1); P(mat, sh, cx + half, by + y, M, -1); }
                    if ((it.c & 1) != 0) HLine(mat, sh, cx - half, cx + half, by + 2, Felt);
                    if ((it.c & 2) != 0) HLine(mat, sh, cx - rx - 1f, cx + rx + 1f, by, M, -1);
                    if ((it.c & 4) != 0) Line(mat, sh, cx, by + h, cx - 2f, by + h - 2f, Gold);
                    if ((it.c & 8) != 0) { Ellipse(mat, sh, cx - 1f, by + h, half * 0.8f, 1.8f, M); Ellipse(mat, sh, cx + 1f, by + h + 0.5f, half * 0.8f, 1.8f, M); }
                    break;
                }
                case C.HBrim:
                {
                    int h = H(it.a), w = it.b;
                    if (it.c == 4)   // tricornio
                    {
                        for (int y = 0; y < h; y++) HLine(mat, sh, cx - rx - 1f + y, cx + rx + 1f - y, by + y, M, y == 0 ? -1 : 0);
                        P(mat, sh, cx - rx - 1f, by + 1, M, 1); P(mat, sh, cx + rx + 1f, by + 1, M, -1); P(mat, sh, cx, by + h - 1, Gold, 1);
                        break;
                    }
                    if (it.c == 2) { for (int y = 0; y < h + 2; y++) { float hw = rx * 0.6f * (1f - y / (float)(h + 2)); HLine(mat, sh, cx - hw, cx + hw, by + 1 + y, M, 0); } }
                    else Dome(mat, sh, cx, by + 0.5f, rx * (it.c == 3 ? 0.75f : 0.7f), h + (it.c == 3 ? 0 : 0.5f), M);
                    if (it.c == 3) HLine(mat, sh, cx - rx * 0.75f, cx + rx * 0.75f, by + h, M, 1);
                    if (it.c == 1) P(mat, sh, cx, by + h, Empty);
                    HLine(mat, sh, cx - rx * 0.72f, cx + rx * 0.72f, by + 1, Felt);           // cinta
                    HLine(mat, sh, cx - rx - w * 0.6f, cx + rx + w * 0.6f, by, M, -1);         // ala
                    if (it.c == 5) { P(mat, sh, cx - rx, by - 1, M, -1); P(mat, sh, cx - rx, by - 2, M, -1); }   // orejera
                    if (it.b >= 6) { P(mat, sh, cx - rx - w * 0.6f, by + 1, M); P(mat, sh, cx + rx + w * 0.6f, by + 1, M); }
                    break;
                }
                case C.HCrown:
                {
                    int h = H(it.b + 1);
                    float half = rx * 0.7f;
                    for (int y = 0; y < 2; y++) HLine(mat, sh, cx - half, cx + half, by + y, Gold, y == 0 ? -1 : 0);
                    for (int k = 0; k < it.a; k++)
                    {
                        float px = Mathf.Lerp(cx - half, cx + half, it.a == 1 ? 0.5f : k / (float)(it.a - 1));
                        for (int y = 2; y <= h; y++) P(mat, sh, px, by + y, Gold, 1);
                    }
                    if (it.c == 1) P(mat, sh, cx, by + 1, Red, 1);
                    if (it.c == 2) { P(mat, sh, cx, by + 1, Glass, 1); P(mat, sh, cx - 2, by + 1, Red); P(mat, sh, cx + 2, by + 1, Red); }
                    if (it.c == 0) { P(mat, sh, cx - half, by + 1, M); P(mat, sh, cx + half, by + 1, M); }
                    break;
                }
                case C.HHair: DrawHair(mat, sh, it.a, H(it.b), cx, by, rx, hx, hy, a); break;
                case C.HEars: DrawHeadThing(mat, sh, it.a, cx, by, rx, hx, hy, a, room); break;
                case C.HWrap: DrawWrap(mat, sh, it.a, cx, by, rx, hx, hy, a); break;
                case C.HOdd: DrawOddHat(mat, sh, it.a, cx, by, rx, room); break;
            }
            return true;
        }

        private static void DrawHair(byte[] mat, sbyte[] sh, int style, int h, float cx, float by, float rx, float hx, float hy, Anat a)
        {
            const byte M = CosHat;
            switch (style)
            {
                case 0: for (int k = 0; k < 6; k++) { float x = cx - rx * 0.6f + k * 1.2f; for (int y = 0; y <= h - (k % 2); y++) P(mat, sh, x, by + y, M, y == h ? 1 : 0); } break;   // cresta
                case 1: Ellipse(mat, sh, cx - 0.5f, by + h * 0.4f, rx * 1.15f, h * 0.9f, M); break;   // afro
                case 2: Ellipse(mat, sh, cx + 1.2f, by + 1.5f, rx * 0.8f, h * 0.55f, M); Ellipse(mat, sh, cx + 2.8f, by + h * 0.7f, 2f, 1.2f, M); break;   // tupé
                case 3: for (int k = 0; k < 5; k++) Line(mat, sh, cx - rx * 0.6f + k * 1.6f, by, cx - rx * 0.6f + k * 1.6f + (k - 2) * 0.6f, by + h, M, 1); Dome(mat, sh, cx, by, rx * 0.8f, 1.5f, M); break;
                case 4: Dome(mat, sh, cx, by, rx * 0.85f, 1.5f, M); Dot(mat, sh, cx - 1f, by + 2.5f, 1.6f, M); break;   // moño
                case 5: Dome(mat, sh, cx, by, rx * 0.85f, 1.5f, M); Ellipse(mat, sh, cx - rx - 0.5f, by - 1f, 1.1f, 2.4f, M); Ellipse(mat, sh, cx + rx - 1f, by - 0.5f, 1f, 2f, M); break;   // coletas
                case 6: Dome(mat, sh, cx, by, rx * 0.85f, 1.8f, M); for (int y = 0; y < 5; y++) HLine(mat, sh, hx - a.hrx - 1.5f, hx - a.hrx * 0.4f, by - y, M, y % 2 == 0 ? 0 : -1); break;   // mullet
                case 7: Dome(mat, sh, cx, by - 1f, rx * 0.98f, 2.4f, M); HLine(mat, sh, cx - rx, cx + rx * 0.7f, by - 1f, M, -1); break;   // tazón
                case 8: for (int k = 0; k < 6; k++) Dot(mat, sh, cx - rx * 0.7f + k * 1.5f, by + 1f + (k % 2), 1.2f, M); break;   // rizos
                case 9: Dome(mat, sh, cx, by, rx * 0.9f, 1.8f, M); for (int k = 0; k < 6; k++) Line(mat, sh, hx - a.hrx - 0.5f + k * 0.3f, by, hx - a.hrx - 2.5f - k * 0.2f, by - 5f + k * 0.3f, M, k % 2 == 0 ? 0 : -1); break;   // melena
                case 11: Dome(mat, sh, cx, by, rx * 0.85f, 1.5f, M); for (int k = 0; k < 4; k++) Line(mat, sh, cx - rx * 0.8f + k * 1.4f, by + 1f, cx - rx - 1f + k * 1.2f, by - 4f, M, -1); break;   // rastas
                case 12: for (int k = 0; k < 7; k++) Dot(mat, sh, cx - rx * 0.9f + k * 1.4f, by + 1.5f, 1.3f, Bandage); for (int y = 0; y < 4; y++) { Dot(mat, sh, hx - a.hrx - 0.5f, by - y * 1.4f, 1.1f, Bandage); } break;   // peluca de juez
                case 13: for (int k = 0; k < 3; k++) Line(mat, sh, cx - 1f + k, by + 1f, cx - 1.5f + k * 1.4f, by + 3f + (k == 1 ? 1 : 0), M); break;   // tres pelos
                case 14: for (int k = 0; k < 4; k++) Dot(mat, sh, cx - 1f + k * 1.1f, by + 1.5f + Mathf.Sin(k) * 1.2f, 1f, Red); break;   // cresta de gallo
            }
        }

        private static void DrawHeadThing(byte[] mat, sbyte[] sh, int kind, float cx, float by, float rx, float hx, float hy, Anat a, int room)
        {
            const byte M = CosHat;
            float top = hy + a.hry;
            switch (kind)
            {
                case 0: Ellipse(mat, sh, cx - 1.5f, top + 3f, 1f, 3.2f, M); Ellipse(mat, sh, cx + 1.2f, top + 2.6f, 0.9f, 2.8f, M); P(mat, sh, cx - 1.5f, top + 3f, Pink); break;   // conejo
                case 1: for (int y = 0; y < 3; y++) { HLine(mat, sh, cx - 3f + y * 0.5f, cx - 1.5f - y * 0.2f, top + y, M); HLine(mat, sh, cx + 1f + y * 0.2f, cx + 2.5f - y * 0.5f, top + y, M); } break;   // gato
                case 2: Line(mat, sh, cx - 1f, top, cx - 3f, top + 4f, Wood); Line(mat, sh, cx - 2f, top + 2f, cx - 4f, top + 2.5f, Wood); Line(mat, sh, cx + 1f, top, cx + 3f, top + 4f, Wood); Line(mat, sh, cx + 2f, top + 2f, cx + 4f, top + 2.5f, Wood); break;
                case 3: Line(mat, sh, cx - 2f, top, cx - 3f, top + 2.5f, Red, 1); Line(mat, sh, cx + 2f, top, cx + 3f, top + 2.5f, Red, 1); break;   // diablo
                case 4: for (float t = 0; t < Mathf.PI * 2f; t += 0.25f) P(mat, sh, cx + Mathf.Cos(t) * 3f, top + Mathf.Min(room - 1, 3) + Mathf.Sin(t) * 0.9f, Gold, 1); break;   // aureola
                case 5: Ellipse(mat, sh, cx - 2.2f, top + 1f, 1.8f, 1.2f, M); Ellipse(mat, sh, cx + 1.8f, top + 1f, 1.8f, 1.2f, M); Dot(mat, sh, cx, top + 1f, 0.8f, M); break;   // lazo
                case 6: for (int k = 0; k < 5; k++) Dot(mat, sh, cx + 1f + Mathf.Cos(k * 1.26f) * 1.3f, top + 1f + Mathf.Sin(k * 1.26f) * 1.3f, 0.7f, M); Dot(mat, sh, cx + 1f, top + 1f, 0.6f, Gold); break;   // flor
                case 7: for (int y = 0; y < Mathf.Min(5, room); y++) HLine(mat, sh, cx + 1f - (4 - y) * 0.2f, cx + 1f + (4 - y) * 0.2f, top + y, (y % 2 == 0) ? Gold : Bandage); break;   // unicornio
                case 8: Line(mat, sh, cx - 1f, top, cx - 2.5f, top + 3.5f, Felt); Line(mat, sh, cx + 1f, top, cx + 2.5f, top + 3.5f, Felt); Dot(mat, sh, cx - 2.5f, top + 3.8f, 0.7f, M); Dot(mat, sh, cx + 2.5f, top + 3.8f, 0.7f, M); break;
                case 10: Dot(mat, sh, cx - 2.5f, top + 0.5f, 1.3f, M); Dot(mat, sh, cx + 2f, top + 0.5f, 1.3f, M); break;   // oso
                case 11: for (int k = 0; k < 7; k++) { float t = k / 6f; P(mat, sh, cx - rx + t * rx * 2f, by + 1f + Mathf.Sin(t * Mathf.PI) * 0.8f, (k % 2 == 0) ? CosHat : Leather, 1); } break;   // laurel
            }
        }

        private static void DrawWrap(byte[] mat, sbyte[] sh, int kind, float cx, float by, float rx, float hx, float hy, Anat a)
        {
            const byte M = CosHat;
            switch (kind)
            {
                case 1: Dome(mat, sh, cx, by - 0.5f, rx, 3f, M); Dot(mat, sh, cx, by + 3f, 1.2f, Bandage); Ellipse(mat, sh, hx - a.hrx * 0.2f, hy - 0.5f, 1f, 1.8f, M); break;   // lana con orejeras
                case 2: HLine(mat, sh, hx - a.hrx, hx + a.hrx * 0.8f, hy + a.hry * 0.4f, M); Line(mat, sh, hx - a.hrx, hy + a.hry * 0.4f, hx - a.hrx - 2.5f, hy - 1f, M, -1); break;   // cinta karateca
                case 3: Ellipse(mat, sh, cx, by + 1.5f, rx * 1.05f, 2.6f, M); Dot(mat, sh, cx + rx * 0.4f, by + 1f, 0.8f, Gold); break;   // turbante
                case 4: for (int y = -3; y <= 3; y += 2) HLine(mat, sh, hx - a.hrx, hx + a.hrx, hy + y * 0.6f, Bandage, y < 0 ? -1 : 0); break;   // momia
                case 5: HLine(mat, sh, hx - a.hrx * 0.9f, hx + a.hrx * 0.9f, hy + a.hry * 0.45f, M); HLine(mat, sh, hx - a.hrx * 0.9f, hx + a.hrx * 0.9f, hy + a.hry * 0.45f + 1, M, 1); break;   // muñequera
                case 7: Dome(mat, sh, cx, by - 0.5f, rx * 1.05f, 3f, M); for (int x = -3; x <= 3; x += 2) P(mat, sh, cx + x, by - 0.5f, Bandage); break;   // ducha
                case 8: Dome(mat, sh, cx - 0.5f, by - 1.5f, rx * 1.1f, 4f, M); HLine(mat, sh, hx - a.hrx, hx + a.hrx * 0.4f, hy + 0.5f, Felt); break;   // capucha
                case 9: Dome(mat, sh, cx, by - 0.3f, rx * 0.95f, 2.4f, M); P(mat, sh, cx - rx - 1f, by, M); P(mat, sh, cx - rx - 2f, by - 1f, M); for (int k = -2; k <= 2; k += 2) P(mat, sh, cx + k, by + 1f, Bandage); break;   // pirata
            }
        }

        private static void DrawOddHat(byte[] mat, sbyte[] sh, int kind, float cx, float by, float rx, int room)
        {
            const byte M = CosHat;
            int h = Mathf.Min(room, 5);
            switch (kind)
            {
                case 0: Dome(mat, sh, cx, by, rx * 0.9f, Mathf.Min(h, 3), Metal); Line(mat, sh, cx + rx * 0.8f, by + 1f, cx + rx + 3f, by + 2f, Wood); break;   // cazo
                case 1: Ellipse(mat, sh, cx, by + 1f, rx * 1.1f, Mathf.Min(h, 4.5f), Glass); Dot(mat, sh, cx + 1f, by + 1.5f, 0.8f, Ember); P(mat, sh, cx - 1f, by + 3f, Glass, 1); break;   // pecera
                case 2: for (int y = 0; y < h; y++) HLine(mat, sh, cx - rx * (1.1f - y * 0.1f), cx + rx * (1.1f - y * 0.1f), by + y, M, y == 0 ? -1 : 0); break;   // lámpara
                case 3: for (int y = 0; y < h; y++) HLine(mat, sh, cx - rx * (0.6f + y * 0.06f), cx + rx * (0.6f + y * 0.06f), by + y, M, y == h - 1 ? 1 : 0); HLine(mat, sh, cx - rx * 0.7f, cx + rx * 0.7f, by + h - 2, Metal); break;   // cubo
                case 4: for (int y = 0; y < h; y++) HLine(mat, sh, cx - rx * 0.8f + y, cx + rx * 0.8f - y * 0.2f, by + y, y == 0 ? Leather : Ember); P(mat, sh, cx, by + 2, Red); P(mat, sh, cx - 2, by + 1, Red); break;   // pizza
                case 6: Rect(mat, sh, Mathf.RoundToInt(cx - rx * 0.8f), Mathf.RoundToInt(by), Mathf.RoundToInt(rx * 1.6f), Mathf.Min(h, 3), M, 0); HLine(mat, sh, cx - rx * 0.8f, cx + rx * 0.8f, by + 1, Bandage); P(mat, sh, cx, by + Mathf.Min(h, 3), Lamp, 1); P(mat, sh, cx, by + Mathf.Min(h, 3) + 1, Ember); break;   // tarta
                case 7: Dome(mat, sh, cx, by + 0.5f, rx * 1.2f, Mathf.Min(h, 3.5f), Red); P(mat, sh, cx - 2, by + 2, Bandage); P(mat, sh, cx + 1, by + 3, Bandage); P(mat, sh, cx + 3, by + 1.5f, Bandage); break;   // seta
                case 8: for (float t = 0; t <= 1f; t += 0.08f) Dot(mat, sh, cx - 3f + t * 6f, by + 1f + Mathf.Sin(t * Mathf.PI) * 2.5f, 0.9f, Lamp); break;   // plátano
                case 9: Rect(mat, sh, Mathf.RoundToInt(cx - 1), Mathf.RoundToInt(by), 3, Mathf.Min(room, 6), Felt, 0); P(mat, sh, cx, by + 1, Red, 1); P(mat, sh, cx, by + 3, Lamp, 1); P(mat, sh, cx, by + 5, Leather); break;   // semáforo
                case 10: for (int y = 0; y < h; y++) HLine(mat, sh, cx - rx * 0.8f + y * 0.8f, cx + rx * 0.8f - y * 0.8f, by + y, Metal, (y % 2 == 0) ? 1 : -1); break;   // aluminio
                case 11: Ellipse(mat, sh, cx, by + 1f, rx * 0.9f, 1.6f, Wood); Dot(mat, sh, cx - 1f, by + 2f, 0.7f, Bandage); Dot(mat, sh, cx + 1f, by + 2f, 0.7f, Glass); break;   // nido
                case 12: Ellipse(mat, sh, cx, by + 1.5f, rx * 1.1f, 2f, Metal); for (int y = 0; y < Mathf.Min(room, 4); y++) P(mat, sh, cx - y * 0.4f, by + 3 + y, Metal); P(mat, sh, cx + rx * 0.7f, by + 2, Pupil); break;   // tiburón
                case 13: Ellipse(mat, sh, cx, by + 1.5f, 2.6f, 1.8f, Lamp); Dot(mat, sh, cx + 2f, by + 3.2f, 1.3f, Lamp); P(mat, sh, cx + 3.4f, by + 3f, Ember); P(mat, sh, cx + 2.2f, by + 3.6f, Pupil); break;   // patito
                case 14: Ellipse(mat, sh, cx, by + 1f, 3f, 1.4f, Hide); Ellipse(mat, sh, cx, by + 2.4f, 2.2f, 1.1f, Hide); Dot(mat, sh, cx, by + 3.5f, 0.8f, Hide); P(mat, sh, cx - 1, by + 1.5f, Bandage); P(mat, sh, cx + 1, by + 1.5f, Bandage); break;   // caca
                case 15: for (int y = 0; y < Mathf.Min(h, 3); y++) HLine(mat, sh, cx - 3f + y, cx + 3f, by + y, Lamp, y == 0 ? -1 : 0); P(mat, sh, cx, by + 1, Brass); P(mat, sh, cx + 2, by, Brass); break;   // queso
                case 16: Ellipse(mat, sh, cx, by + 1.8f, rx * 1.05f, 2.4f, Ember); Line(mat, sh, cx, by + 3.5f, cx + 1f, by + 5f, Leather); P(mat, sh, cx - 2, by + 2, Felt); P(mat, sh, cx + 1, by + 2, Felt); break;   // calabaza
                case 17: Ellipse(mat, sh, cx, by + 0.6f, rx * 1.1f, 1.1f, Bandage); Dot(mat, sh, cx + 0.5f, by + 1.2f, 1.2f, Lamp); break;   // huevo frito
                case 18: for (int y = 0; y < Mathf.Min(h, 3); y++) HLine(mat, sh, cx - rx - 1f + y, cx + rx + 1f - y, by + y, Gold, y == 0 ? -1 : 1); P(mat, sh, cx, by + 2, Pupil); P(mat, sh, cx - 1, by + 1, Bandage); P(mat, sh, cx + 1, by + 1, Bandage); break;   // pirata de oro
                default: Dome(mat, sh, cx, by, rx * 0.9f, 3f, M); break;
            }
        }

        // ============================================================
        //  CARA (ojo en exx, ey)
        // ============================================================
        private static void DrawFace099(byte[] mat, sbyte[] sh, RatStyle st, Anat a, float hx, float hy, int exx, int ey, float noseX)
        {
            if (!(C.Get(RatStyle.Slot.Face, st.face) is C.Item it)) return;
            const byte M = CosFace;
            switch (it.fam)
            {
                case C.FGlasses:
                {
                    byte lens = it.a == 6 ? Red : it.a == 8 || it.a == 2 || it.a == 14 ? Felt : it.a == 13 ? Lamp : Glass;
                    byte frame = it.a == 2 ? Gold : M;
                    switch (it.a)
                    {
                        case 3: P(mat, sh, exx, ey + 2, frame); HLine(mat, sh, exx - 1, exx + 1, ey + 1, frame); P(mat, sh, exx, ey, lens); P(mat, sh, exx - 1, ey - 1, frame); P(mat, sh, exx + 1, ey - 1, frame); break;
                        case 4: P(mat, sh, exx - 1, ey + 1, frame); P(mat, sh, exx + 1, ey + 1, frame); HLine(mat, sh, exx - 1, exx + 1, ey, lens); P(mat, sh, exx, ey - 1, frame); break;
                        case 9: Dot(mat, sh, exx + 0.5f, ey + 0.5f, 1.4f, M); P(mat, sh, exx, ey, Glass, 1); P(mat, sh, exx + 1, ey, Glass); HLine(mat, sh, hx - a.hrx, exx - 1, ey + 1, M, -1); break;
                        case 10: Rect(mat, sh, exx - 2, ey - 1, 5, 3, lens, 0); HLine(mat, sh, exx - 2, exx + 2, ey + 2, M); HLine(mat, sh, hx - a.hrx, exx - 2, ey, M, -1); break;
                        case 11: Rect(mat, sh, exx - 2, ey - 2, 5, 5, M, 0); HLine(mat, sh, exx - 1, exx + 1, ey + 0.5f, Felt); break;
                        case 12: HLine(mat, sh, hx - a.hrx * 0.5f, exx + 4, ey + 2, M, 1); HLine(mat, sh, exx, exx + 4, ey + 1.5f, M, -1); break;
                        default:
                        {
                            bool big = it.a == 7 || it.a == 8 || it.a == 14;
                            int w = big ? 4 : 3, h = big ? 3 : 2;
                            Rect(mat, sh, exx - 1, ey - (big ? 1 : 0), w, h, lens, 0);
                            HLine(mat, sh, exx - 1, exx - 1 + w - 1, ey + h - (big ? 1 : 0), frame);
                            if (it.a != 0) HLine(mat, sh, exx - 1, exx - 1 + w - 1, ey - 1 - (big ? 1 : 0), frame);
                            P(mat, sh, exx - 2, ey, frame); P(mat, sh, exx - 2 + w + 1, ey, frame);
                            if (it.a == 5) { P(mat, sh, exx + w - 1, ey + h, frame); P(mat, sh, exx - 2, ey + h - 1, frame); }
                            if (it.a == 6) P(mat, sh, exx + 1, ey, Glass);
                            HLine(mat, sh, hx - a.hrx * 0.6f, exx - 2, ey + 1, frame);
                            if (it.a == 0) { P(mat, sh, exx - 1, ey - 1, frame); P(mat, sh, exx + 1, ey - 1, frame); }
                            break;
                        }
                    }
                    break;
                }
                case C.FMask:
                    switch (it.a)
                    {
                        case 0: HLine(mat, sh, exx - 2, exx + 2, ey + 1, M); HLine(mat, sh, exx - 2, exx + 2, ey, M); P(mat, sh, exx, ey, Eye); P(mat, sh, exx + 1, ey, Pupil); Line(mat, sh, exx - 3, ey, exx - 5, ey - 1, M, -1); break;
                        case 1: case 4: for (int y = Mathf.RoundToInt(hy - a.hry); y <= Mathf.RoundToInt(hy + a.hry); y++) for (int x = Mathf.RoundToInt(hx - a.hrx); x <= Mathf.RoundToInt(noseX); x++) OnHead(mat, sh, x, y, M); P(mat, sh, exx, ey, Eye); P(mat, sh, exx + 1, ey, Pupil); if (it.a == 1) { P(mat, sh, exx + 2, ey - 2, Pink); P(mat, sh, exx + 1, ey - 2, Pink); } break;
                        case 2: for (int y = Mathf.RoundToInt(hy - a.hry); y <= Mathf.RoundToInt(hy + a.hry); y++) for (int x = Mathf.RoundToInt(hx - a.hrx); x <= Mathf.RoundToInt(noseX - 1); x++) OnHead(mat, sh, x, y, (x + y) % 4 == 0 ? Gold : M); P(mat, sh, exx, ey, Eye); P(mat, sh, exx + 1, ey, Pupil); break;
                        case 3: Rect(mat, sh, exx - 2, ey - 3, 6, 6, Bandage, 0); P(mat, sh, exx, ey, Felt); P(mat, sh, exx + 1, ey, Felt); P(mat, sh, exx + 2, ey - 2, Felt); P(mat, sh, exx - 1, ey - 2, Felt); P(mat, sh, exx + 1, ey + 2, Red); break;
                        case 5: Rect(mat, sh, Mathf.RoundToInt(noseX - 4), Mathf.RoundToInt(hy - 2.5f), 5, 3, Bandage, 0); HLine(mat, sh, hx - a.hrx * 0.5f, noseX - 4, hy - 1f, Bandage); break;
                        case 6: Dot(mat, sh, noseX - 1.5f, hy - 1.5f, 1.8f, M); Dot(mat, sh, noseX - 1.5f, hy - 1.5f, 0.8f, Metal); P(mat, sh, exx, ey, Glass, 1); P(mat, sh, exx + 1, ey, Glass); break;
                        case 7: P(mat, sh, exx, ey + 2, Red); P(mat, sh, exx + 1, ey + 2, Red); P(mat, sh, exx, ey - 1, Glass); P(mat, sh, exx + 1, ey - 1, Glass); Dot(mat, sh, noseX, hy, 0.9f, Red); HLine(mat, sh, noseX - 3, noseX - 1, hy - 2f, Red); break;
                    }
                    break;
                case C.FPaint:
                    switch (it.a)
                    {
                        case 0: HLine(mat, sh, exx - 2, exx + 1, ey - 1, M); HLine(mat, sh, exx - 2, exx + 1, ey - 3, M); break;
                        case 1: P(mat, sh, exx, ey - 2, M); P(mat, sh, exx, ey - 3, M); break;
                        case 2: P(mat, sh, exx + 1, ey - 2, M); P(mat, sh, exx + 2, ey - 2, M); break;
                        case 3: HLine(mat, sh, exx - 1, exx + 1, ey - 1, Brow); break;
                        case 4: P(mat, sh, exx + 1, ey - 2, Hide); P(mat, sh, exx + 3, ey - 2, Hide); P(mat, sh, exx + 2, ey - 3, Hide); break;
                        case 5: Line(mat, sh, exx - 1, ey + 2, exx + 1, ey - 1, Lamp); Line(mat, sh, exx + 1, ey - 1, exx, ey - 3, Lamp); break;
                        case 6: Rect(mat, sh, exx, ey - 3, 3, 2, M, 0); HLine(mat, sh, exx, exx + 2, ey - 2, Bandage); break;
                        case 7: Rect(mat, sh, exx - 1, ey - 2, 4, 4, Bandage, 0); P(mat, sh, exx, ey, Felt); P(mat, sh, exx + 1, ey, Felt); HLine(mat, sh, noseX - 3, noseX - 1, hy - 1.5f, Felt); break;
                    }
                    break;
                case C.FGadget:
                    switch (it.a)
                    {
                        case 0: Dot(mat, sh, noseX + 0.3f, hy - 0.2f, 1.2f, Red); break;
                        case 1: Dot(mat, sh, exx + 0.5f, ey + 0.5f, 1.6f, Eye); P(mat, sh, exx + 1, ey + 1, Pupil); break;
                        case 2: Rect(mat, sh, exx - 1, ey - 1, 3, 3, M, 0); P(mat, sh, exx, ey, Gold, 1); HLine(mat, sh, hx - a.hrx, exx - 1, ey + 2, M); break;
                        case 3: P(mat, sh, exx, ey, Red, 1); P(mat, sh, exx + 1, ey, Red, 1); HLine(mat, sh, exx + 2, U - 1, ey, Red, 1); break;
                        case 4: Dot(mat, sh, exx + 0.5f, ey + 0.5f, 1.5f, Gold); P(mat, sh, exx, ey, Glass); P(mat, sh, exx + 1, ey, Glass); Line(mat, sh, exx - 1, ey - 1, exx - 2, ey - 5, Gold); break;
                        case 5: Rect(mat, sh, exx - 2, ey - 1, 6, 3, M, 0); HLine(mat, sh, exx - 2, exx + 3, ey - 1, Felt); P(mat, sh, exx + 3, ey + 1, Lamp, 1); HLine(mat, sh, hx - a.hrx, exx - 2, ey + 1, Felt); break;
                        case 6: Rect(mat, sh, exx + 1, ey - 1, 4, 3, Metal, 0); P(mat, sh, exx + 4, ey, Red, 1); break;
                        case 7: HLine(mat, sh, noseX - 3, noseX - 1, hy + 0.5f, Bandage); P(mat, sh, noseX - 2, hy, Bandage); break;
                        case 8: P(mat, sh, exx, ey + 2, Empty); P(mat, sh, exx + 1, ey + 3, Scar); break;
                    }
                    break;
            }
        }

        /// <summary>Pinta solo sobre la cabeza (pelo, piel, ojos): para máscaras.</summary>
        private static void OnHead(byte[] mat, sbyte[] sh, int x, int y, byte m)
        {
            if (!wide && (x < 0 || y < 0 || x >= U || y >= U)) return;
            byte cur = At(mat, x, y);
            if (cur == Fur || cur == Belly || cur == Pink || cur == Spot || cur == Eye || cur == Pupil || cur == Brow || cur == Whisker || cur == Mange) Set(mat, sh, x, y, m, 0);
        }

        // ============================================================
        //  BOCA (punta del hocico en noseX)
        // ============================================================
        private static void DrawMouth099(byte[] mat, sbyte[] sh, RatStyle st, Anat a, float hx, float hy, float noseX)
        {
            if (!(C.Get(RatStyle.Slot.Mouth, st.mouth) is C.Item it)) return;
            const byte M = CosMouth;
            float mx = noseX - 1.6f, my = hy - 1.4f;   // bajo la nariz
            switch (it.fam)
            {
                case C.MStache:
                    switch (it.a)
                    {
                        case 0: HLine(mat, sh, mx - 2, mx + 1, my, M); P(mat, sh, mx - 3, my + 1, M); P(mat, sh, mx + 2, my + 1, M); P(mat, sh, mx - 3, my + 2, M); P(mat, sh, mx + 2, my + 2, M); break;
                        case 1: Rect(mat, sh, Mathf.RoundToInt(mx - 2), Mathf.RoundToInt(my - 2), 4, 3, M, 0); break;
                        case 2: HLine(mat, sh, mx - 1, mx + 1, my, M); break;
                        case 3: HLine(mat, sh, mx - 2, mx + 1, my, M); for (int k = 1; k <= 3; k++) { P(mat, sh, mx - 2, my - k, M); P(mat, sh, mx + 1, my - k, M); } break;
                        case 4: for (int k = -2; k <= 2; k++) Dot(mat, sh, mx + k * 0.9f, my - Mathf.Abs(k) * 0.3f, 0.8f, M); break;
                        case 5: HLine(mat, sh, mx - 2, mx + 1, my, M); Line(mat, sh, mx - 2, my, mx - 4, my + 2, M); Line(mat, sh, mx + 1, my, mx + 3, my + 2, M); break;
                    }
                    break;
                case C.MBeard:
                    switch (it.a)
                    {
                        case 0: Rect(mat, sh, Mathf.RoundToInt(mx - 1), Mathf.RoundToInt(my - 3), 2, 3, M, 0); break;
                        case 1: Ellipse(mat, sh, mx - 1.5f, my - 1.5f, 3f, 2.2f, M); break;
                        case 2: for (int y = 0; y < 7; y++) HLine(mat, sh, mx - 2.5f + y * 0.3f, mx + 0.5f - y * 0.1f, my - y, M, y % 2 == 0 ? 0 : -1); break;
                        case 3: Ellipse(mat, sh, mx - 1.5f, my - 1f, 2.8f, 1.8f, M); Line(mat, sh, mx - 2, my - 2, mx - 2, my - 5, M); Line(mat, sh, mx, my - 2, mx, my - 5, M); P(mat, sh, mx - 2, my - 5, Gold); P(mat, sh, mx, my - 5, Gold); break;
                        case 4: Rect(mat, sh, Mathf.RoundToInt(hx - 1), Mathf.RoundToInt(hy - 2), 2, 3, M, 0); break;
                        case 5: for (int k = 0; k < 6; k++) P(mat, sh, mx - 3 + k, my - 1 - (k % 2), M); break;
                    }
                    break;
                case C.MTeeth:
                    switch (it.a)
                    {
                        case 0: Rect(mat, sh, Mathf.RoundToInt(noseX - 2), Mathf.RoundToInt(hy - 3), 2, 2, Teeth, 0); break;
                        case 1: P(mat, sh, noseX - 2, hy - 2, Gold, 1); P(mat, sh, noseX - 1, hy - 2, Gold); P(mat, sh, noseX - 3, hy - 2, Gold); break;
                        case 2: P(mat, sh, noseX - 3, hy - 2.5f, Teeth); P(mat, sh, noseX - 3, hy - 3.5f, Teeth); P(mat, sh, noseX - 1, hy - 2.5f, Teeth); P(mat, sh, noseX - 1, hy - 3.5f, Teeth); break;
                        case 3: HLine(mat, sh, noseX - 3, noseX - 1, hy - 2, Metal, 1); break;
                        case 4: for (int k = 0; k < 3; k++) P(mat, sh, noseX - 3 + k, hy - 2 - (k % 2), Teeth); break;
                    }
                    break;
                case C.MThing:
                {
                    float tx = noseX - 0.5f, ty = hy - 1.8f;
                    switch (it.a)
                    {
                        case 0: Line(mat, sh, tx, ty, tx + 2, ty - 1, Bandage); Dot(mat, sh, tx + 3, ty - 1, 1.2f, M); break;
                        case 1: HLine(mat, sh, tx, tx + 2, ty, Metal, 1); P(mat, sh, tx + 2, ty - 1, Metal); break;
                        case 2: Dot(mat, sh, tx + 0.5f, ty, 1f, M); P(mat, sh, tx + 1.5f, ty, Bandage); break;
                        case 3: Line(mat, sh, tx, ty, tx + 3, ty + 0.5f, Wood); break;
                        case 4: Line(mat, sh, tx - 1, ty, tx + 2, ty, Hide); Dot(mat, sh, tx + 2.5f, ty + 0.5f, 1f, Red); break;
                        case 5: Dot(mat, sh, tx + 1.5f, ty, 2f, M); P(mat, sh, tx + 2, ty + 1, M, 1); break;
                        case 6: Line(mat, sh, tx, ty, tx + 4, ty + 1, Felt); P(mat, sh, tx + 4, ty + 1, Ember); break;
                        case 7: Line(mat, sh, tx, ty, tx + 1, ty + 3, M); break;
                        case 8: HLine(mat, sh, tx - 1, tx + 2, ty, Bone, 1); Dot(mat, sh, tx - 1, ty, 0.7f, Bone); Dot(mat, sh, tx + 2.5f, ty, 0.7f, Bone); break;
                        case 9: Ellipse(mat, sh, tx + 1.5f, ty, 1.8f, 0.9f, Metal); P(mat, sh, tx + 3.3f, ty, Metal); P(mat, sh, tx + 3.8f, ty + 0.8f, Metal); break;
                        case 10: HLine(mat, sh, noseX - 3, noseX - 1, hy - 2, Red, 1); break;
                        case 11: P(mat, sh, noseX - 1, hy - 2.5f, Pink); P(mat, sh, noseX - 1, hy - 3.5f, Pink, -1); break;
                        case 12: Rect(mat, sh, Mathf.RoundToInt(tx), Mathf.RoundToInt(ty - 0.5f), 3, 1, Metal, 1); break;
                        case 13: HLine(mat, sh, noseX - 3, noseX - 1, hy - 1, Felt); P(mat, sh, noseX, hy, Pink); break;
                    }
                    break;
                }
            }
        }

        // ============================================================
        //  CUELLO
        // ============================================================
        private static void DrawNeck099(byte[] mat, sbyte[] sh, RatStyle st, Anat a, float hx, float hy)
        {
            if (!(C.Get(RatStyle.Slot.Neck, st.neck) is C.Item it)) return;
            const byte M = CosNeck;
            float nx = hx - a.hrx * 0.3f, ny = hy - a.hry * 0.9f;
            switch (it.fam)
            {
                case C.NTie:
                    switch (it.a)
                    {
                        case 0: P(mat, sh, nx, ny, M); P(mat, sh, nx - 1, ny + 0.5f, M, 1); P(mat, sh, nx - 1, ny - 0.5f, M, 1); P(mat, sh, nx + 1, ny + 0.5f, M, -1); P(mat, sh, nx + 1, ny - 0.5f, M, -1); break;
                        case 1: case 2: { int len = it.a == 2 ? 7 : 4; P(mat, sh, nx, ny, M, 1); for (int k = 1; k <= len; k++) { P(mat, sh, nx, ny - k, M); if (k > 1 && k < len) P(mat, sh, nx + 1, ny - k, M, -1); } break; }
                        case 3: P(mat, sh, nx, ny, M); Line(mat, sh, nx, ny, nx - 1, ny - 3, M); Line(mat, sh, nx, ny, nx + 1, ny - 3, M); break;
                    }
                    break;
                case C.NNeck:
                {
                    float r = a.hrx * 0.7f;
                    switch (it.a)
                    {
                        case 0: for (int k = -2; k <= 2; k++) P(mat, sh, nx + k, ny - 0.5f - Mathf.Abs(k) * -0.3f - 1f + Mathf.Abs(k) * 0.4f, Gold, k % 2 == 0 ? 1 : 0); Dot(mat, sh, nx, ny - 2.5f, 0.8f, Gold); break;
                        case 1: for (int k = -2; k <= 2; k++) P(mat, sh, nx + k, ny - 1f + Mathf.Abs(k) * 0.4f, Bandage, 1); break;
                        case 2: HLine(mat, sh, nx - 2, nx + 2, ny, Leather); Rect(mat, sh, Mathf.RoundToInt(nx - 1), Mathf.RoundToInt(ny - 3), 3, 3, M, 0); P(mat, sh, nx, ny - 3, Metal); break;
                        case 3: HLine(mat, sh, nx - 2, nx + 2, ny, Leather); for (int k = -2; k <= 2; k += 2) P(mat, sh, nx + k, ny - 1, Metal, 1); break;
                        case 4: for (int k = -3; k <= 3; k++) P(mat, sh, nx + k, ny - 0.5f + Mathf.Abs(k) * 0.3f, k % 2 == 0 ? M : Lamp, 1); break;
                        case 5: Line(mat, sh, nx - 1, ny, nx, ny - 2, Red); Line(mat, sh, nx + 1, ny, nx, ny - 2, Red); Dot(mat, sh, nx, ny - 3, 1f, Gold); break;
                        case 6: Line(mat, sh, nx - 1, ny, nx, ny - 2, Metal); Rect(mat, sh, Mathf.RoundToInt(nx), Mathf.RoundToInt(ny - 4), 2, 2, Metal, 1); break;
                        case 7: Line(mat, sh, nx - 1, ny, nx + 1, ny - 2, Felt); Rect(mat, sh, Mathf.RoundToInt(nx), Mathf.RoundToInt(ny - 5), 3, 2, Felt, 0); P(mat, sh, nx + 1, ny - 4, Glass, 1); break;
                        case 8: Line(mat, sh, nx - 1, ny, nx, ny - 2, M); HLine(mat, sh, nx, nx + 1, ny - 3, Metal, 1); break;
                        case 9: Rect(mat, sh, Mathf.RoundToInt(nx - 1), Mathf.RoundToInt(ny - 4), 3, 4, Bandage, 0); P(mat, sh, nx, ny - 2, M); break;
                        case 10: for (int k = -2; k <= 2; k++) Dot(mat, sh, nx + k * 1.1f, ny - 1f + Mathf.Abs(k) * 0.4f, 0.7f, Bone); break;
                        case 11: Line(mat, sh, nx - 1, ny, nx - 1, ny - 3, Felt); Line(mat, sh, nx + 1, ny, nx + 1, ny - 3, Felt); Dot(mat, sh, nx, ny - 4, 0.8f, Metal); break;
                        case 12: HLine(mat, sh, nx - 2, nx + 2, ny, M); P(mat, sh, nx, ny - 1, Glass, 1); break;
                        case 13: HLine(mat, sh, nx - 2, nx + 2, ny, Red); Dot(mat, sh, nx, ny - 1, 0.8f, Gold); break;
                    }
                    break;
                }
                case C.NCollar:
                    switch (it.a)
                    {
                        case 0: for (int k = -3; k <= 3; k++) { P(mat, sh, nx + k, ny, Bandage, k % 2 == 0 ? 1 : 0); P(mat, sh, nx + k, ny - 1, Bandage, -1); } break;
                        case 1: Ellipse(mat, sh, nx, ny, 3f, 1.3f, M); for (int k = 0; k < 8; k++) P(mat, sh, nx - 3 - k * 0.3f, ny - 1 - k, M, k % 2 == 0 ? 0 : -1); break;
                        case 2: Ellipse(mat, sh, nx, ny - 0.5f, 2.6f, 1.6f, M); break;
                    }
                    break;
            }
        }

        // ============================================================
        //  ESPALDA (por detrás: solo en huecos vacíos)
        // ============================================================
        private static void DrawBack099(byte[] mat, sbyte[] sh, RatStyle st, Anat a, float hx, float hy, int bob, float sway, bool air)
        {
            if (!(C.Get(RatStyle.Slot.Back, st.back) is C.Item it)) return;
            const byte M = CosBack;
            float bx = a.bx - a.brx * 0.3f, top = a.by + a.bry * 0.7f + bob;
            float flap = air ? 2f : sway;
            void E(int x, int y, byte m, int s = 0) => Set(mat, sh, x, y, m, (sbyte)s, onlyEmpty: true);
            switch (it.fam)
            {
                case C.BWings:
                {
                    byte m = it.a == 0 ? Bandage : it.a == 1 ? Felt : it.a == 5 ? Bandage : M;
                    int span = it.a == 4 ? 8 : it.a == 2 || it.a == 3 ? 6 : 7;
                    for (int k = 0; k < span; k++)
                    {
                        float t = k / (float)span;
                        int x = Mathf.RoundToInt(bx - 1 - k * 0.8f), y0 = Mathf.RoundToInt(top - 1), h = Mathf.RoundToInt((it.a == 3 ? 4f : 3f) * Mathf.Sin((t * 0.8f + 0.2f) * Mathf.PI) + 1 + flap * t);
                        for (int y = 0; y < h; y++) E(x, y0 + y + Mathf.RoundToInt(t * 3f), y == h - 1 ? m : (it.a == 1 || it.a == 4 ? m : m), y == h - 1 ? 1 : 0);
                        if (it.a == 1 || it.a == 4) E(x, y0 + Mathf.RoundToInt(t * 3f) - 1, m, -1);
                    }
                    if (it.a == 3) Dot(mat, sh, bx - 4f, top + 1f, 0.8f, Lamp);
                    break;
                }
                case C.BPack:
                {
                    int w = it.a == 2 || it.a == 3 ? 5 : 3, h = it.a == 2 ? 4 : it.a == 4 || it.a == 5 ? 5 : 4;
                    int x0 = Mathf.RoundToInt(a.bx - a.brx - w + 2), y0 = Mathf.RoundToInt(a.by - 1 + bob);
                    byte m = it.a == 4 ? Metal : it.a == 6 ? Wood : M;
                    if (it.a == 3) { Ellipse(mat, sh, a.bx - a.brx * 0.4f, a.by + a.bry * 0.4f + bob, 3.2f, 3.2f, M); Dot(mat, sh, a.bx - a.brx * 0.4f, a.by + a.bry * 0.4f + bob, 1.5f, Hide); break; }
                    if (it.a == 2) { Ellipse(mat, sh, a.bx - a.brx * 0.2f, a.by + a.bry * 0.5f + bob, a.brx * 1.05f, a.bry * 0.7f, M); for (int k = -1; k <= 1; k++) P(mat, sh, a.bx + k * 2f, a.by + a.bry * 0.6f + bob, Hide); break; }
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) E(x0 + x, y0 + y, m, x == 0 ? 1 : x == w - 1 ? -1 : 0);
                    if (it.a == 5) { E(x0 + 1, y0 - 1, Ember, 1); E(x0 + 1, y0 - 2, Lamp, 1); }
                    if (it.a == 6) { E(x0, y0 + 1, Metal); E(x0 + w - 1, y0 + 1, Metal); }
                    if (it.a == 7) { for (int y = 0; y < h; y++) E(x0 + w / 2, y0 + y, Red); for (int x = 0; x < w; x++) E(x0 + x, y0 + h / 2, Red); }
                    if (it.a == 0 || it.a == 1) { E(x0 + 1, y0 + h, M); }
                    break;
                }
                case C.BThing:
                    switch (it.a)
                    {
                        case 0: Line(mat, sh, a.bx - a.brx, a.by - 3 + bob, a.bx + 1, a.by + a.bry + 3 + bob, Wood, 1); Ellipse(mat, sh, a.bx - a.brx, a.by - 3 + bob, 2.2f, 1.6f, M); break;
                        case 1: Line(mat, sh, a.bx - a.brx, a.by - 3 + bob, a.bx + 2, a.by + a.bry + 3 + bob, Metal, 1); HLine(mat, sh, a.bx - 0.5f, a.bx + 1.5f, a.by + a.bry + 1 + bob, Gold); break;
                        case 2: Rect(mat, sh, Mathf.RoundToInt(a.bx - a.brx - 1), Mathf.RoundToInt(a.by + bob), 2, 5, Leather, 0); for (int k = 0; k < 3; k++) P(mat, sh, a.bx - a.brx - 1 + k * 0.6f, a.by + 5 + bob + k % 2, Red); break;
                        case 3: Line(mat, sh, a.bx - a.brx + 1, a.by - 3 + bob, a.bx - 1, a.by + a.bry + 4 + bob, Felt); for (int k = 0; k < 5; k++) HLine(mat, sh, a.bx - 3 + k * 0.3f, a.bx + 1 - k * 0.3f, a.by + a.bry + 4 + bob - k * 0.5f, M); break;
                        case 4: for (int y = 2 + bob; y <= Mathf.RoundToInt(hy - a.hry * 0.6f); y++) { float k = (hy - y) / Mathf.Max(1f, hy - 2f); int x0 = Mathf.RoundToInt(a.bx - a.brx - 1.5f - k * 2.5f + flap * k); for (int x = x0; x <= Mathf.RoundToInt(hx - a.hrx * 0.4f); x++) E(x, y, (x + y) % 3 == 0 ? CosBack : Band, x == x0 ? -1 : 0); } break;
                        case 5: Line(mat, sh, a.bx - 1, a.by + a.bry + bob, a.bx - 2, a.by + a.bry + 3 + bob, Metal); Ellipse(mat, sh, a.bx - 3, a.by + a.bry + 4 + bob, 2.2f, 1.2f, Metal); break;
                        case 6: Line(mat, sh, a.bx - a.brx, a.by + bob, a.bx - a.brx - 6, a.by + a.bry + 6 + bob, Felt); for (int y = 0; y < 3; y++) HLine(mat, sh, a.bx - a.brx - 8 + y, a.bx - a.brx - 4 - y, a.by + a.bry + 7 + bob + y, M, y == 0 ? -1 : 0); break;
                    }
                    break;
            }
        }

        // ============================================================
        //  MANO (punta del brazo en hx2, hy2)
        // ============================================================
        private static void DrawHand099(byte[] mat, sbyte[] sh, RatStyle st, float x, float y)
        {
            if (!(C.Get(RatStyle.Slot.Hand, st.hand) is C.Item it)) return;
            const byte M = CosHand;
            int X = Mathf.RoundToInt(x), Y = Mathf.RoundToInt(y);
            switch (it.a)
            {
                case 0: Rect(mat, sh, X, Y - 1, 3, 4, Lamp, 0); HLine(mat, sh, X, X + 2, Y + 3, Bandage, 1); P(mat, sh, X + 3, Y + 1, Glass); break;   // cerveza
                case 1: Rect(mat, sh, X, Y - 1, 2, 4, M, 0); Rect(mat, sh, X, Y + 3, 1, 2, M, 1); P(mat, sh, X + 1, Y, Bandage); break;   // vino
                case 2: for (int k = 0; k < 4; k++) HLine(mat, sh, X, X + 3 - k, Y + k, k == 0 ? Leather : Ember); P(mat, sh, X + 1, Y + 1, Red); break;
                case 3: Line(mat, sh, X - 1, Y - 2, X + 3, Y + 5, Hide, 1); Line(mat, sh, X, Y - 2, X + 4, Y + 5, Hide); break;
                case 4: for (int k = 0; k < 3; k++) HLine(mat, sh, X, X + 3 - k, Y + k, Lamp); P(mat, sh, X + 1, Y, Brass); break;
                case 5: Dot(mat, sh, X + 1, Y + 1, 1.5f, M); Dot(mat, sh, X + 1, Y + 3, 1.1f, M); P(mat, sh, X + 2, Y + 3, Felt); break;
                case 6: Line(mat, sh, X, Y - 1, X + 1, Y + 3, Leather); Dot(mat, sh, X + 1, Y + 4, 1f, M); break;
                case 7: Line(mat, sh, X, Y - 2, X, Y + 7, Wood); Rect(mat, sh, X + 1, Y + 4, 4, 3, M, 0); P(mat, sh, X + 2, Y + 5, Bandage); break;
                case 8: Line(mat, sh, X, Y, X + 1, Y + 7, Metal, 1); HLine(mat, sh, X - 1, X + 2, Y + 1, Gold); break;
                case 9: Line(mat, sh, X, Y - 1, X + 1, Y + 6, Wood); Rect(mat, sh, X + 1, Y + 4, 2, 3, Metal, 1); break;
                case 10: Line(mat, sh, X, Y - 1, X, Y + 5, Felt); for (int k = 0; k < 4; k++) HLine(mat, sh, X - 3 + k, X + 3 - k, Y + 5 + k * 0.6f, M, k == 0 ? -1 : 0); break;
                case 11: Rect(mat, sh, X, Y, 2, 3, Felt, 0); P(mat, sh, X + 1, Y + 1, Glass, 1); break;
                case 12: Rect(mat, sh, X, Y, 3, 2, M, 0); P(mat, sh, X + 3, Y + 1, M); P(mat, sh, X + 1, Y + 2, Bandage, 1); break;
                case 13: Line(mat, sh, X, Y, X + 1, Y + 7, Whisker); Ellipse(mat, sh, X + 1, Y + 9, 1.8f, 2.2f, M); break;
                case 14: Line(mat, sh, X, Y, X + 1, Y + 4, Bandage); Dot(mat, sh, X + 1, Y + 6, 2.2f, M); P(mat, sh, X + 1, Y + 6, Bandage); break;
                case 15: Line(mat, sh, X, Y - 1, X + 1, Y + 4, Wood); Dot(mat, sh, X + 1, Y + 5, 1.2f, Ember); P(mat, sh, X + 1, Y + 6, Lamp, 1); break;
                case 16: Line(mat, sh, X - 1, Y - 3, X + 2, Y + 6, Wood); for (int k = 0; k < 3; k++) Line(mat, sh, X - 2 + k, Y - 3, X - 1 + k, Y - 6, Lamp); break;
                case 17: Line(mat, sh, X, Y, X + 5, Y + 8, Wood); Line(mat, sh, X + 5, Y + 8, X + 6, Y + 2, Whisker); break;
                case 18: Ellipse(mat, sh, X + 1.5f, Y, 2f, 1f, Metal); P(mat, sh, X + 3.5f, Y, Metal); P(mat, sh, X + 4, Y + 1, Metal); P(mat, sh, X + 2, Y, Pupil); break;
                case 19: for (float t = 0; t <= 1f; t += 0.15f) P(mat, sh, X + t * 3f, Y + Mathf.Sin(t * Mathf.PI) * 1.5f, Lamp, 1); break;
                case 20: for (int k = 0; k < 3; k++) HLine(mat, sh, X + k * 0.3f, X + 2 - k * 0.3f, Y - k, Hide); Dot(mat, sh, X + 1, Y + 1.5f, 1.3f, M); break;
                case 21: Line(mat, sh, X, Y, X + 3, Y + 4, Felt); P(mat, sh, X + 3, Y + 5, Lamp, 1); P(mat, sh, X + 4, Y + 4, Lamp); break;
                case 22: Line(mat, sh, X, Y, X + 1, Y + 3, Felt); Dot(mat, sh, X + 1, Y + 4, 1f, Metal); break;
                case 23: Line(mat, sh, X, Y, X + 1, Y + 3, Wood); Dot(mat, sh, X + 1, Y + 4.5f, 1.4f, M); break;
                case 24: Ellipse(mat, sh, X + 2, Y + 1, 2f, 0.8f, Felt); Line(mat, sh, X, Y, X - 2, Y - 1, Wood); break;
                case 25: Line(mat, sh, X, Y - 1, X + 1, Y + 5, Metal, 1); P(mat, sh, X, Y + 5, Metal); P(mat, sh, X + 2, Y + 5, Metal); break;
                case 26: Rect(mat, sh, X, Y - 1, 1, 2, Gold, 0); Ellipse(mat, sh, X + 0.5f, Y + 3f, 1.8f, 1.6f, Gold); P(mat, sh, X - 1, Y + 3, Gold); P(mat, sh, X + 2, Y + 3, Gold); break;
                case 27: Rect(mat, sh, X, Y - 3, 5, 3, M, 0); P(mat, sh, X + 2, Y, Leather); P(mat, sh, X + 2, Y - 2, Gold); break;
                case 28: Rect(mat, sh, X, Y - 1, 3, 4, M, 0); Line(mat, sh, X + 3, Y - 1, X + 3, Y + 2, Bandage); break;
                case 29: Rect(mat, sh, X, Y, 1, 3, Bandage, 0); P(mat, sh, X, Y + 3, Ember); P(mat, sh, X, Y + 4, Lamp, 1); break;
                case 30: Line(mat, sh, X, Y - 2, X, Y + 6, Wood); Rect(mat, sh, X - 2, Y + 5, 6, 4, Bandage, 0); HLine(mat, sh, X - 1, X + 2, Y + 7, M); HLine(mat, sh, X - 1, X + 1, Y + 6, M); break;
                case 31: HLine(mat, sh, X - 1, X + 3, Y, Bone, 1); Dot(mat, sh, X - 1.5f, Y, 0.8f, Bone); Dot(mat, sh, X + 3.5f, Y, 0.8f, Bone); break;
                case 32: for (int k = 0; k < 4; k++) Line(mat, sh, X + k, Y - k * 0.5f, X + k, Y + 1 + k * 0.5f, M); break;
                case 33: Rect(mat, sh, X - 1, Y, 5, 2, Felt, 0); P(mat, sh, X, Y + 1, Red, 1); P(mat, sh, X + 2, Y + 1, Glass, 1); break;
                case 34: Dot(mat, sh, X + 1, Y + 1, 1.8f, Hide); P(mat, sh, X + 1, Y + 1, Gold, 1); P(mat, sh, X + 1, Y + 3, Leather); break;
            }
        }

        // ============================================================
        //  ROPA (sobre el cuerpo)
        // ============================================================
        private static void DrawOutfit099(byte[] mat, sbyte[] sh, RatStyle st, Anat a, int bob)
        {
            if (!(C.Get(RatStyle.Slot.Outfit, st.outfit) is C.Item it)) return;
            const byte M = CosOut, M2 = CosOut2;
            float cx = a.bx, cy = a.by + bob;
            int x0 = Mathf.FloorToInt(cx - a.brx - 1), x1 = Mathf.CeilToInt(cx + a.brx + 1), y0 = Mathf.FloorToInt(cy - a.bry - 1), y1 = Mathf.CeilToInt(cy + a.bry + 1);
            float bellyX = cx + a.bdx, bellyY = cy + a.bdy;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x + 0.5f - cx) / a.brx, ny = (y + 0.5f - cy) / a.bry;
                    if (nx * nx + ny * ny > 1.05f) continue;
                    bool front = (x - bellyX) * (x - bellyX) / (a.belRx * a.belRx) + (y - bellyY) * (y - bellyY) / (a.belRy * a.belRy) < 1f;
                    byte m = M; int s = nx < -0.4f ? 1 : nx > 0.55f ? -1 : 0;
                    switch (it.fam)
                    {
                        case C.OShirt:
                            switch (it.a)
                            {
                                case 1: if (y % 2 == 0) m = M2; break;
                                case 2: if (x % 2 == 0) m = M2; break;
                                case 3: if ((x + y * 2) % 4 == 0 && y % 2 == 0) m = M2; break;
                                case 4: if (x % 3 == 0 || y % 3 == 0) m = M2; break;
                                case 5: if (front && Mathf.Abs(x - bellyX) < 1.2f && Mathf.Abs(y - bellyY) < 1.6f) m = Bandage; break;
                                case 6: if ((x * 3 + y * 5) % 7 == 0) m = Lamp; else if ((x * 5 + y * 3) % 9 == 0) m = M2; break;
                                case 7: m = ((x / 2 + y / 3 + x * y) % 3) switch { 0 => M, 1 => M2, _ => Hide }; break;
                                case 8: m = y % 2 == 0 ? Felt : Bandage; break;
                                case 9: if (front && Mathf.Abs(x - bellyX) < 1.1f && Mathf.Abs(y - bellyY - 0.5f) < 1.2f) m = Bandage; break;
                                case 10: if (Mathf.Abs(nx) > 0.65f) m = M2; break;
                                case 11: m = x % 2 == 0 ? Felt : Bandage; break;
                                case 12: if (ny > 0.35f) m = M2; else if (y % 3 == 0) m = Bandage; break;
                                case 13: if (y % 4 == 1) m = Bandage; else if (y % 4 == 3 && x % 3 == 0) m = M2; break;
                                case 14: if (Mathf.Abs(x - (cx - a.brx * 0.3f)) > 0.6f && Mathf.Abs(x - (cx + a.brx * 0.3f)) > 0.6f) continue; break;
                                case 15: if (ny > 0.55f && Mathf.Abs(nx) < 0.5f) continue; break;
                            }
                            break;
                        case C.OSuit:
                            switch (it.a)
                            {
                                case 0: m = front ? (Mathf.Abs(x - bellyX) < 0.6f && y % 2 == 0 ? Felt : Bandage) : Felt; break;
                                case 1: m = front ? (Mathf.Abs(x - bellyX) < 0.6f ? M2 : Bandage) : M; break;
                                case 2: m = front && Mathf.Abs(x - bellyX) < 0.6f ? Metal : Felt; break;
                                case 3: m = front && Mathf.Abs(x - bellyX) < 0.5f && y % 2 == 0 ? Metal : Bandage; break;
                                case 4: m = front && Mathf.Abs(x - bellyX) < 0.5f ? M2 : M; break;
                                case 5: m = front && ny < 0f && Mathf.Abs(x - bellyX) < 1.5f ? M2 : M; break;
                                case 6: if (!front) continue; m = Mathf.Abs(x - bellyX) < 0.6f ? Brass : M; break;
                                case 7: m = ny > 0.2f && !front ? Felt : M; if (front && ny > 0.1f) m = M; if (Mathf.Abs(x - (cx - a.brx * 0.3f)) < 0.6f && ny > 0f) m = Brass; break;
                                case 8: if (!front && ny > -0.1f) continue; m = front ? M : M; break;
                                case 9: m = Mathf.Abs((x - bellyX) - (y - bellyY) * 0.6f) < 0.7f ? M2 : M; break;
                                case 10: m = y % 2 == 0 ? M : M2; if (front && Mathf.Abs(x - bellyX) < 0.5f && y % 2 == 1) m = Bandage; break;
                                case 11: m = (x * 7 + y * 3) % 5 == 0 ? Hide : M; if (front && ny > 0.2f && Mathf.Abs(x - bellyX) < 1f && x % 2 == 0) m = Gold; break;
                                case 12: m = front && Mathf.Abs(x - bellyX) < 1.2f && y % 2 == 0 ? Felt : Bandage; break;
                                case 13: m = front && Mathf.Abs(x - bellyX) < 0.6f && Mathf.Abs(y - bellyY - 1) < 1.5f ? Red : M; break;
                                case 14: m = front ? (Mathf.Abs(x - bellyX) < 0.6f ? Red : Bandage) : Felt; if (front && Mathf.Abs(x - bellyX - 1.2f) < 0.6f && Mathf.Abs(y - bellyY - 1.5f) < 0.6f) m = M; break;
                                case 15: m = (x + y) % 2 == 0 ? Gold : M; break;
                            }
                            break;
                        case C.OCostume:
                            switch (it.a)
                            {
                                case 0: m = y % 3 == 0 ? Metal : Metal; s = y % 3 == 0 ? -1 : s; break;
                                case 1: m = (x + y) % 2 == 0 ? Metal : Felt; break;
                                case 2: m = front && Mathf.Abs(x - bellyX) < 1.2f && Mathf.Abs(y - bellyY) < 1f ? M2 : Bandage; break;
                                case 3: m = Metal; if (front && Mathf.Abs(y - bellyY) < 1f) m = Brass; break;
                                case 4: m = front && Mathf.Abs(x - bellyX) < 1.2f && Mathf.Abs(y - bellyY - 0.5f) < 1.2f ? Lamp : M; break;
                                case 5: m = Mathf.Abs((x - cx) - (y - cy) * 0.8f) < 1.2f ? M : Bandage; break;
                                case 6: m = ((x + y) / 2) % 3 == 0 ? M2 : (((x + y) / 2) % 3 == 1 ? M : Lamp); break;
                                case 7: m = Mathf.Abs(y - bellyY + 0.5f) < 0.6f ? Felt : Bandage; break;
                                case 8: m = y % 3 == 0 ? Metal : Wood; break;
                                case 9: m = Hide; if (y == Mathf.RoundToInt(cy + a.bry * 0.6f)) m = Leather; break;
                                case 10: m = Felt; if ((x * 3 + y) % 7 == 0) s = 1; break;
                                case 11: if (ny > 0.1f) continue; m = (x % 3 == 0) ? Leather : Spot; m = Hide; break;
                                case 12: if (Mathf.Abs(ny + 0.1f) > 0.35f) continue; m = M; s = (x % 2 == 0) ? 1 : 0; break;
                                case 13: m = Felt; if (Mathf.Abs(nx) > 0.6f) m = M; break;
                                case 14: m = Lamp; if (front && Mathf.Abs(y - bellyY) < 0.6f) m = Felt; break;
                                case 15: m = Ember; break;
                                case 16: if (ny > 0.5f) continue; m = y % 2 == 0 ? Red : Bandage; break;
                                case 17: m = M; if (front && Mathf.Abs(x - bellyX) < 0.7f && Mathf.Abs(y - bellyY - 1) < 0.7f) m = Gold; break;
                                case 18: m = Lamp; if (y % 4 == 0) m = Metal; break;
                                case 19: m = Felt; if (front && y % 2 == 0 && Mathf.Abs(x - bellyX) < 1.5f) m = Bone; break;
                                case 20: m = Lamp; if (Mathf.Abs(nx) > 0.75f) m = Hide; break;
                                case 21: m = M; if (front && ny > 0f && (x + y) % 2 == 0) m = Gold; if (ny > 0.7f) m = Gold; break;
                                case 22: m = Gold; s = (x + y) % 3 == 0 ? 1 : s; break;
                            }
                            break;
                    }
                    OnBody(mat, sh, x, y, m, s);
                }
        }

        // ============================================================
        //  CALZADO (pies en fx, fy)
        // ============================================================
        private static void DrawShoe099(byte[] mat, sbyte[] sh, RatStyle st, float fx, float fy)
        {
            if (!(C.Get(RatStyle.Slot.Shoes, st.shoes) is C.Item it)) return;
            const byte M = CosShoe;
            int X = Mathf.RoundToInt(fx - 1.5f), Y = Mathf.RoundToInt(fy - 0.6f);
            switch (it.a)
            {
                case 0: case 19: Rect(mat, sh, X, Y, 4, 2, it.a == 19 ? Felt : M, 0); Rect(mat, sh, X, Y + 2, 2, it.a == 19 ? 2 : 1, it.a == 19 ? Felt : M, 1); break;
                case 1: Rect(mat, sh, X, Y + 1, 4, 1, M, 0); HLine(mat, sh, X, X + 4, Y, Bandage); break;
                case 2: HLine(mat, sh, X + 1, X + 4, Y + 1, M); P(mat, sh, X, Y, M); P(mat, sh, X + 1, Y, M, -1); break;
                case 3: Rect(mat, sh, X, Y, 6, 1, M, 0); P(mat, sh, X + 5, Y + 1, M); break;
                case 4: Rect(mat, sh, X, Y, 4, 2, Wood, 0); P(mat, sh, X + 4, Y + 1, Wood); break;
                case 5: Ellipse(mat, sh, X + 2, Y + 1, 2.4f, 1.2f, Bandage); P(mat, sh, X + 4, Y + 2, Pink); P(mat, sh, X + 1, Y + 2, Bandage); P(mat, sh, X + 1, Y + 3, Bandage); break;
                case 6: Rect(mat, sh, X, Y + 1, 4, 2, M, 0); P(mat, sh, X, Y, Metal); P(mat, sh, X + 3, Y, Metal); break;
                case 7: Rect(mat, sh, X, Y, 4, 3, Leather, 0); P(mat, sh, X - 1, Y + 1, Gold); HLine(mat, sh, X, X + 3, Y + 2, M); break;
                case 8: HLine(mat, sh, X, X + 4, Y, Leather); P(mat, sh, X + 2, Y + 1, M); break;
                case 9: Rect(mat, sh, X, Y, 4, 3, M, 0); HLine(mat, sh, X, X + 3, Y, Felt); break;
                case 10: Rect(mat, sh, X + 1, Y, 3, 1, M, 1); Line(mat, sh, X + 1, Y + 1, X, Y + 3, M); break;
                case 11: Rect(mat, sh, X, Y + 1, 4, 1, M, 0); P(mat, sh, X, Y, Felt); P(mat, sh, X + 2, Y, Felt); break;
                case 12: for (int y = 0; y < 3; y++) HLine(mat, sh, X + 1, X + 3, Y + y, y % 2 == 0 ? M : Bandage); break;
                case 13: Rect(mat, sh, X, Y, 4, 3, M, 0); HLine(mat, sh, X, X + 3, Y, Felt); break;
                case 14: Rect(mat, sh, X, Y, 4, 3, Metal, 0); P(mat, sh, X + 3, Y + 2, Metal, 1); break;
                case 15: HLine(mat, sh, X, X + 4, Y, M); P(mat, sh, X + 2, Y + 1, M); break;
                case 16: Rect(mat, sh, X, Y, 7, 2, M, 0); P(mat, sh, X + 6, Y + 2, M, 1); break;
                case 17: Rect(mat, sh, X, Y + 1, 4, 2, M, 0); HLine(mat, sh, X - 1, X + 4, Y, Metal, 1); break;
                case 18: Rect(mat, sh, X, Y, 4, 2, Felt, 1); P(mat, sh, X + 3, Y + 1, Glass, 1); break;
            }
        }

        // ============================================================
        //  COLA (adorno en la punta tx, ty)
        // ============================================================
        private static void DrawTail099(byte[] mat, sbyte[] sh, RatStyle st, float tx, float ty, float rootX, float rootY)
        {
            if (!(C.Get(RatStyle.Slot.Tail, st.tail) is C.Item it)) return;
            const byte M = CosTail;
            float mx = Mathf.Lerp(rootX, tx, 0.55f), my = Mathf.Lerp(rootY, ty, 0.55f);
            switch (it.a)
            {
                case 0: Dot(mat, sh, mx - 1, my, 1f, M); Dot(mat, sh, mx + 1, my, 1f, M); P(mat, sh, mx, my, M, -1); P(mat, sh, mx - 1, my - 2, M); P(mat, sh, mx + 1, my - 2, M); break;
                case 1: Dot(mat, sh, mx, my, 0.9f, Gold); break;
                case 2: Dot(mat, sh, tx, ty - 1, 1.2f, Gold); P(mat, sh, tx, ty - 2, Felt); break;
                case 3: for (int k = -1; k <= 1; k++) P(mat, sh, mx + k, my, Bandage, 1); break;
                case 4: for (int k = 0; k < 4; k++) { float t = 0.3f + k * 0.15f; P(mat, sh, Mathf.Lerp(rootX, tx, t), Mathf.Lerp(rootY, ty, t) + 1.2f, M, 1); } break;
                case 5: Dot(mat, sh, tx, ty + 0.5f, 1.2f, Ember); P(mat, sh, tx, ty + 1.8f, Lamp, 1); P(mat, sh, tx - 1, ty + 2.5f, Ember); break;
                case 6: P(mat, sh, tx - 1, ty, Red); P(mat, sh, tx - 2, ty + 1, Red); P(mat, sh, tx - 2, ty - 1, Red); P(mat, sh, tx - 3, ty, Red); break;
                case 7: Dot(mat, sh, tx, ty, 1.4f, M); break;
                case 8: Line(mat, sh, tx, ty, tx, ty + 4, Wood); Rect(mat, sh, Mathf.RoundToInt(tx - 3), Mathf.RoundToInt(ty + 2), 3, 2, M, 0); break;
                case 9: Rect(mat, sh, Mathf.RoundToInt(tx - 1), Mathf.RoundToInt(ty - 1), 2, 3, M, 0); P(mat, sh, tx - 2, ty - 1, M); break;
                case 10: Dot(mat, sh, tx, ty + 0.5f, 1.1f, Lamp); P(mat, sh, tx + 1, ty - 0.5f, Metal); break;
                case 11: HLine(mat, sh, mx - 1, mx + 1, my, Bandage); P(mat, sh, mx, my, Hide); break;
                case 12: for (int k = 0; k < 4; k++) P(mat, sh, Mathf.Lerp(rootX, tx, 0.4f + k * 0.1f), Mathf.Lerp(rootY, ty, 0.4f + k * 0.1f) - 1, Metal, k % 2); break;
                case 13: Line(mat, sh, tx, ty, tx + 1, ty + 4, M); P(mat, sh, tx, ty + 2, M, -1); P(mat, sh, tx + 2, ty + 3, M, 1); break;
                case 14: Line(mat, sh, tx, ty, tx, ty - 2, Metal); P(mat, sh, tx + 1, ty - 2, Metal); P(mat, sh, tx + 1, ty - 1, Metal); break;
                case 15: for (int k = 0; k < 5; k++) { float t = 0.2f + k * 0.16f; P(mat, sh, Mathf.Lerp(rootX, tx, t), Mathf.Lerp(rootY, ty, t), k % 2 == 0 ? Felt : M); } break;
                case 16: Line(mat, sh, tx, ty, tx - 1, ty - 3, M); Line(mat, sh, tx, ty, tx + 1, ty - 3, M); break;
                case 17: P(mat, sh, tx, ty + 1, Glass, 1); P(mat, sh, tx - 1, ty, Glass); P(mat, sh, tx + 1, ty, Glass); P(mat, sh, tx, ty - 1, Glass, -1); break;
                case 18: Line(mat, sh, tx, ty, tx - 3, ty, Gold); P(mat, sh, tx - 3, ty + 1, Gold); P(mat, sh, tx, ty + 1, Gold); P(mat, sh, tx + 1, ty, Gold); break;
                case 19: P(mat, sh, tx, ty, Gold, 1); P(mat, sh, tx - 1, ty, Gold); P(mat, sh, tx + 1, ty, Gold); P(mat, sh, tx, ty + 1, Gold); P(mat, sh, tx, ty - 1, Gold); break;
                case 20: Ellipse(mat, sh, tx - 1, ty, 1.5f, 0.8f, M); break;
                case 21: Dot(mat, sh, tx, ty, 1f, M); P(mat, sh, tx - 1, ty, Bandage); break;
                case 22: P(mat, sh, tx - 1, ty + 1, Red); P(mat, sh, tx + 1, ty + 1, Red); HLine(mat, sh, tx - 1, tx + 1, ty, Red); P(mat, sh, tx, ty - 1, Red); break;
                case 23: Dot(mat, sh, tx, ty + 0.5f, 1.2f, Bone); P(mat, sh, tx - 0.5f, ty + 0.5f, Felt); P(mat, sh, tx + 0.5f, ty + 0.5f, Felt); break;
                case 24: for (int k = 0; k < 4; k++) P(mat, sh, tx - k, ty + (k % 2 == 0 ? 1 : -1), Metal, 1); break;
            }
        }

        // ============================================================
        //  TATUAJE (en el costado)
        // ============================================================
        private static void DrawTattoo099(byte[] mat, sbyte[] sh, RatStyle st, Anat a, int bob)
        {
            if (!(C.Get(RatStyle.Slot.Tattoo, st.tattoo) is C.Item it)) return;
            const byte M = CosTat;
            int X = Mathf.RoundToInt(a.bx - a.brx * 0.35f), Y = Mathf.RoundToInt(a.by + a.bry * 0.15f + bob);
            void T(int dx, int dy) => OnBody(mat, sh, X + dx, Y + dy, M, 0);
            string[] art = it.a switch
            {
                0 => new[] { ".X.X.", "XXXXX", ".XXX.", "..X.." },
                1 => new[] { "..X..", ".XXX.", "..X..", "X.X.X", ".XXX." },
                2 => new[] { ".XXX.", "X.X.X", ".XXX.", ".X.X." },
                3 => new[] { "..X..", "XXXXX", ".XXX.", "X...X" },
                4 => new[] { "..XX", ".XX.", "XXX.", ".X..", "X..." },
                5 => new[] { "X...X", "XX.XX", ".XXX.", "..X.." },
                6 => new[] { ".XX.", "XXXX", ".XX.", "..X.", ".XX." },
                7 => new[] { "..X", ".X.", "XXX", ".X.", ".X." },
                8 => new[] { "X.XX.X", "X.XX.X", "X.XX.X" },
                9 => new[] { "X.XXX", "X...X", "X.XXX", "X...X", "X.XXX" },
                10 => new[] { "X.X.X", ".XXX.", "XXXXX", ".XXX.", "X.X.X" },
                11 => new[] { ".XXX.", "X.X.X", ".XXX." },
                12 => new[] { "X.X.X", "XXXXX", "XXXXX" },
                13 => new[] { "..X..", ".XX..", ".XXX.", "XXXXX", ".XXX." },
                14 => new[] { "XXXX", "X..X", "X..X", "XXXX" },
                15 => new[] { "X.X", "...", ".X.", "XXX" },
                16 => new[] { "X...X.", ".X.X.X", "..X..." },
                17 => new[] { ".XX", "X..", "X..", ".XX" },
                18 => new[] { "X.X.X", ".XXX.", "XXXXX", ".XXX.", "X.X.X" },
                19 => new[] { "...X", "..X.", ".XX.", "XXXX", ".XX." },
                20 => new[] { "..XX", ".X.X", "XXXX" },
                21 => new[] { ".X.X.", "XXXXX", ".X.X.", "..X.." },
                22 => new[] { ".XXX", ".X..", ".X..", "XX..", "XX.." },
                23 => new[] { ".XXX.", "X...X", "X.X.X", "X...X", ".XXX." },
                _ => new[] { ".X.X.", "XX.XX", ".X.X.", "..X.." },
            };
            for (int r = 0; r < art.Length; r++)
                for (int c = 0; c < art[r].Length; c++)
                    if (art[r][c] == 'X') T(c - art[r].Length / 2, art.Length / 2 - r);
        }

        // ============================================================
        //  ESTAMPADO (sobre el pelo)
        // ============================================================
        private static void DrawPattern099(byte[] mat, sbyte[] sh, RatStyle st, Anat a, int bob)
        {
            if (!(C.Get(RatStyle.Slot.Pattern, st.pattern) is C.Item it)) return;
            const byte M = CosPat;
            int w = Mathf.Max(1, (int)it.b);
            float cx = a.bx, cy = a.by + bob;
            for (int y = 0; y < (wide ? 72 : U); y++)
                for (int x = wide ? -21 : 0; x < (wide ? 53 : U); x++)
                {
                    byte cur = At(mat, x, y);
                    if (cur != Fur && cur != Spot) continue;
                    int h = (x * 73856093) ^ (y * 19349663);
                    float nx = (x - cx) / Mathf.Max(1f, a.brx), ny = (y - cy) / Mathf.Max(1f, a.bry);
                    bool on = it.a switch
                    {
                        0 => (y / w) % 2 == 0,
                        1 => (x / w) % 2 == 0,
                        2 => ((x + y) / (w + 1)) % 2 == 0,
                        3 => ((x + Mathf.Abs((y % 4) - 2)) / 2) % 2 == 0,
                        4 => ((y + Mathf.Abs(x % 6 - 3)) / 2) % 3 == 0,
                        5 => (h & 31) < 3 * w,
                        6 => ((x / 3 + y / 3) % 2 == 0) && ((x + y) % 3 != 0),
                        7 => ((x / 3) + (y / 3) * 2) % 3 == 0 && (x % 3 != 2) && (y % 3 != 2),
                        8 => Mathf.Sin(x * 0.7f) + Mathf.Cos(y * 0.6f) > 0.9f,
                        9 => (h & 63) < 4,
                        10 => ((x / w) + (y / w)) % 2 == 0,
                        11 => x % 4 == 0 || y % 4 == 0,
                        12 => it.b == 0 ? y > cy : it.b == 1 ? y < cy : x > cx,
                        13 => Mathf.Abs(ny) < 0.3f,
                        14 => ny > 0.3f && Mathf.Abs(nx) < 0.7f,
                        15 => y < 4,
                        16 => y > a.hy - 1 && x > a.hx - 1,
                        17 => y > a.hy + a.hry * 0.4f || x < cx - a.brx * 0.9f,
                        18 => (h & 15) == 0 || ((h >> 4) & 7) == 0,
                        19 => Mathf.Sin(x * 0.9f + Mathf.Sin(y * 0.8f) * 2f) > 0.3f,
                        20 => ((x + Mathf.RoundToInt(Mathf.Sin(y * 0.8f) * 1.5f)) / 2) % 3 == 0,
                        21 => ((x / 4) * 3 + (y / 4)) % 3 == 0,
                        22 => ((x + y * 2) / 2) % 4 == 0,
                        23 => (h & 7) == 0,
                        24 => x > cx,
                        25 => x % 3 == 1 && y % 3 == 1,
                        26 => (((x % 5 == 1 || x % 5 == 3) && y % 5 == 3) || (x % 5 == 2 && (y % 5 == 2 || y % 5 == 1))),
                        27 => (x % 6 == 2 && y % 6 == 2) || (x % 6 == 3 && y % 6 == 2 && (h & 1) == 0),
                        28 => Mathf.Sin(x * 0.8f + y * 0.4f) > 0.6f,
                        29 => (x + (y % 2) * 2) % 4 == 0 || y % 3 == 0 && x % 4 == 2,
                        30 => Mathf.Sin(Mathf.Atan2(y - cy, x - cx) * 3f + Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy))) > 0.5f,
                        _ => (h & 15) < 2 || ((h >> 5) & 15) < 1,
                    };
                    if (on) Set(mat, sh, x, y, M, ShadeAt(sh, x, y));
                }
        }

    }
}
