using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.9 — LA RATA, MÁS DEFINIDA. Lo que se dibuja a mano a la definición nueva
    ///  (48 píxeles): ceño, boca, colmillos, bigotes, uñas, pañuelo... y la SANGRE:
    ///  tajos que gotean, un boquete con las costillas al aire cuando queda poca vida,
    ///  muñones con el hueso fuera y salpicaduras con tres tonos.
    ///  Todo en píxeles reales (Px), colocado a partir de las medidas de siempre.
    /// </summary>
    public partial class RatAppearance
    {
        // ============================================================
        //  CARA Y PATAS
        // ============================================================
        /// <summary>El ceño: baja hacia el hocico. Cejijunta = una visera entera.</summary>
        private static void Scowl(byte[] mat, sbyte[] sh, int e0, int e1, bool thick)
        {
            int from = thick ? -5 : -2, to = thick ? 8 : 5;
            for (int k = from; k <= to; k++)
            {
                int y = e1 + 3 - Mathf.FloorToInt((k + 2) * 0.3f);
                PxRect(mat, sh, e0 + k, y, 1, thick ? 4 : 2, Brow, onlyIfSolid: k < 0);   // por delante sobresale un poco: se lee en la silueta
            }
        }

        /// <summary>La raja de la boca, con la quijada por debajo.</summary>
        private static void Mouth(byte[] mat, sbyte[] sh, Anat a, float snx, float hy, float noseX)
        {
            int y = Hi(hy - 1.2f - a.snoutRy + 0.15f), x0 = Hi(snx - 1.6f), x1 = Hi(noseX - 0.6f);
            for (int x = x0; x <= x1; x++)
            {
                Px(mat, sh, x, y, Brow);
                if (x < x1 - 1) Px(mat, sh, x, y - 1, Fur, -1);
                if (x > x0 && x < x1 - 3) Px(mat, sh, x, y - 2, Fur, -1);
            }
            Px(mat, sh, x0 - 1, y + 1, Brow, 0, onlyIfSolid: true);   // la comisura, hacia arriba: mala leche
        }

        /// <summary>Colmillo: raíz en sombra y cuerpo claro. <paramref name="top"/> = fila de arriba.</summary>
        private static void Fang(byte[] mat, sbyte[] sh, int x, int top, int w, int h, byte m)
        {
            PxRect(mat, sh, x, top - h + 1, w, h, m);
            PxRect(mat, sh, x, top, w, 1, m, -1);
        }

        private static void Whiskers(byte[] mat, sbyte[] sh, float noseX, float hy, int len)
        {
            int x = Hi(noseX - 1f), y = Hi(hy - 0.3f);
            for (int k = 0; k < len; k++)
            {
                Px(mat, sh, x + k, y + 2 + k / 2, Whisker, 0, onlyEmpty: true);
                Px(mat, sh, x + 2 + k, y, Whisker, 0, onlyEmpty: true);
                Px(mat, sh, x + k, y - 2 - k / 3, Whisker, 0, onlyEmpty: true);
            }
        }

        /// <summary>Dedos y uñas del pie (cx = centro del pie, en la rejilla de diseño).</summary>
        private static void Toes(byte[] mat, sbyte[] sh, float cx, int lift, sbyte s)
        {
            int x = Hi(cx + 2.3f), y = Hi(1 + lift);
            Px(mat, sh, x, y, Claw, s); Px(mat, sh, x - 2, y, Claw, s); Px(mat, sh, x - 1, y, Pink, -1); Px(mat, sh, x - 3, y, Pink, -1);
        }

        private static void Claws(byte[] mat, sbyte[] sh, float x, float y)
        {
            int px = Hi(x), py = Hi(y);
            Px(mat, sh, px, py + 1, Claw); Px(mat, sh, px + 1, py - 1, Claw); Px(mat, sh, px, py, Pink, -1);
        }

        /// <summary>Pliegue y puntas del pañuelo del equipo, ondeando por detrás.</summary>
        private static void ScarfTail(byte[] mat, sbyte[] sh, float nx, float ny, float sway, bool air, bool upright)
        {
            int x = Hi(nx), y = Hi(ny);
            if (!upright) for (int k = -3; k <= 3; k++) Px(mat, sh, x + k, y - 1 - (k > 1 ? 1 : 0), BandD, 0, onlyIf: Band);   // pliegue
            int up = air ? 2 : sway > 0 ? 1 : 0;
            int kx = x - (upright ? 2 : 4);
            PxRect(mat, sh, kx - 1, y - 2, 3, 3, Band);          // nudo
            Px(mat, sh, kx + 1, y - 2, BandD);
            for (int k = 1; k <= 5; k++)                          // punta larga
            {
                int yy = y - 1 - k / 2 + (k > 2 ? up : 0);
                Px(mat, sh, kx - 1 - k, yy, Band); Px(mat, sh, kx - 1 - k, yy - 1, k == 5 ? Band : BandD);
            }
            for (int k = 1; k <= 4; k++)                          // punta corta, colgando
                Px(mat, sh, kx - 1 - k / 3 - (sway < 0 ? k / 3 : 0), y - 2 - k, k % 2 == 0 ? Band : BandD);
        }

        // ============================================================
        //  SANGRE
        // ============================================================
        private static bool Skin(byte m) => m == Fur || m == Belly || m == Spot || m == Mange || m == CosPat;

        /// <summary>Churrete: baja <paramref name="len"/> píxeles y acaba en gota clara.</summary>
        private static void Run(byte[] mat, sbyte[] sh, int x, int y, int len, bool hang = false)
        {
            for (int k = 0; k < len; k++) Px(mat, sh, x, y - k, Blood, (sbyte)(k == len - 1 ? 1 : k == 0 ? 0 : -1), onlyIfSolid: !hang);
        }

        /// <summary>Tajo en diagonal: carne en el centro, sangre en los bordes y churretes.</summary>
        private static void Gash(byte[] mat, sbyte[] sh, int x, int y, int len, int down, System.Random r)
        {
            for (int k = 0; k < len; k++)
            {
                int yy = y - k * down / Mathf.Max(1, len);
                Px(mat, sh, x + k, yy + 1, Blood, 0, onlyIfSolid: true);
                Px(mat, sh, x + k, yy, k == 0 || k == len - 1 ? Blood : Red, -1, onlyIfSolid: true);
                Px(mat, sh, x + k, yy - 1, Blood, 1, onlyIfSolid: true);
            }
            for (int k = 1; k < len; k += 2) Run(mat, sh, x + k, y - k * down / Mathf.Max(1, len) - 2, 1 + r.Next(4));
        }

        /// <summary>1 = tocada (un tajo y sangre en el morro). 2 = hecha un cristo: boquete con costillas, más tajos y chorreando.</summary>
        private static void DrawWounds(byte[] mat, sbyte[] sh, RatLook look, Anat a, int bob, float snx, float hy, int wound)
        {
            var r = new System.Random(look.variant * 13 + 5);
            float cy = a.by + bob;
            // Tajo en el costado
            Gash(mat, sh, Hi(a.bx - a.brx * 0.55f) + r.Next(2), Hi(cy + a.bry * 0.35f), 5, 2, r);
            // Sangre por la boca
            int mx = Hi(snx + 0.4f), my = Hi(hy - 1.2f - a.snoutRy);
            Run(mat, sh, mx - 1, my, 2 + wound, hang: true);
            if (wound == 2)
            {
                // El boquete de la barriga: borde de sangre, dentro oscuro y dos costillas
                float hx0 = (a.bx + a.bdx + 0.2f) * K, hy0 = (cy + a.bdy - 0.2f) * K;
                float rx = Mathf.Clamp(a.brx * 0.62f, 2f, 3.4f) * K, ry = Mathf.Clamp(a.bry * 0.45f, 1.7f, 2.8f) * K;
                for (int y = Mathf.FloorToInt(hy0 - ry); y <= hy0 + ry; y++)
                    for (int x = Mathf.FloorToInt(hx0 - rx); x <= hx0 + rx; x++)
                    {
                        float dx = (x + 0.5f - hx0) / rx, dy = (y + 0.5f - hy0) / ry, d = dx * dx + dy * dy;
                        if (d > 1f) continue;
                        if (d > 0.62f) Px(mat, sh, x, y, Blood, (sbyte)(dy > 0.3f ? -1 : (x + y) % 3 == 0 ? 1 : 0), onlyIfSolid: true);
                        else Px(mat, sh, x, y, Red, -1, onlyIfSolid: true);
                    }
                int ix = Mathf.RoundToInt(hx0), iy = Mathf.RoundToInt(hy0);
                for (int k = -2; k <= 1; k++)   // costillas, con una partida
                {
                    Px(mat, sh, ix + k, iy + 1 - (k + 2) / 2, Bone, (sbyte)(k < 0 ? 1 : 0));
                    if (k < 0) Px(mat, sh, ix + k, iy - 1 - (k + 2) / 2, Bone, 0);
                }
                int low = Mathf.FloorToInt(hy0 - ry);
                Run(mat, sh, ix - 2, low + 1, 4 + r.Next(3)); Run(mat, sh, ix + 1, low, 6 + r.Next(4)); Run(mat, sh, ix + 3, low + 2, 3 + r.Next(3));
                // Tajo en la frente y más sangre por el hocico
                Gash(mat, sh, Hi(a.hx - a.hrx * 0.7f), Hi(hy + a.hry * 0.35f), 3, 1, r);
                Run(mat, sh, mx + 1, my, 5, hang: true); Px(mat, sh, mx, my, Blood);
            }
            // Manchas sueltas
            int spots = wound == 1 ? 4 : 8, chin = Hi(hy - a.hry);   // en la cara no: se tiene que leer
            for (int k = 0, tries = 0; k < spots && tries < 500; tries++)
            {
                int x = r.Next(S0), y = r.Next(5, S0);
                if (y > chin && x > a.hx * K - 3f) continue;
                if (!Skin(mat[(y + OY) * S + x + OX])) continue;
                Px(mat, sh, x, y, Blood); Px(mat, sh, x + 1, y, Blood, 1, onlyIfSolid: true);
                if (r.Next(2) == 0) Px(mat, sh, x, y + 1, Blood, -1, onlyIfSolid: true);
                if (wound == 2) Run(mat, sh, x, y - 1, 1 + r.Next(4));
                k++;
            }
        }

        /// <summary>Sangre AJENA por todo (casco, pañuelo, cara...): goterones de tres tonos que chorrean al subir de nivel.</summary>
        private static void DrawSplatter(byte[] mat, sbyte[] sh, RatLook look, int level)
        {
            var r = new System.Random(look.variant * 29 + 3);
            int blobs = level == 1 ? 6 : level == 2 ? 12 : 20;
            for (int k = 0, tries = 0; k < blobs && tries < 700; tries++)
            {
                int x = r.Next(S0), y = r.Next(4, S0);
                byte m = mat[(y + OY) * S + x + OX];
                if (m == Empty || m == Eye || m == Pupil || m == Blood || m == Whisker) continue;
                int w = 1 + r.Next(level >= 2 ? 3 : 2);
                PxRect(mat, sh, x, y, w, w, Blood, 0, onlyIfSolid: true);
                Px(mat, sh, x, y + w - 1, Blood, 1, onlyIfSolid: true);
                if (w > 1) Px(mat, sh, x + w - 1, y, Blood, -1, onlyIfSolid: true);
                if (r.Next(3) == 0) Px(mat, sh, x + w + 1, y + 1, Blood, 0, onlyIfSolid: true);   // gotita suelta
                if (level >= 2 && r.Next(2) == 0) Run(mat, sh, x + w / 2, y - 1, 2 + r.Next(level + 1));
                k++;
            }
        }

        /// <summary>Muñón del brazo: venda, carne, el hueso asomando y (si es reciente) goteando.</summary>
        private static void ArmStump(byte[] mat, sbyte[] sh, float armX, float ay, bool fresh)
        {
            Ellipse(mat, sh, armX - 1.2f, ay + 0.4f, 1.9f, 1.5f, Bandage);
            int x = Hi(armX), y = Hi(ay);
            if (!fresh) { Px(mat, sh, x, y, Blood); Px(mat, sh, x, y - 1, Blood, -1); return; }
            PxRect(mat, sh, x, y - 1, 1, 4, Red); Px(mat, sh, x - 1, y + 2, Blood); Px(mat, sh, x - 2, y, Blood, 1); Px(mat, sh, x - 1, y - 1, Blood);
            PxRect(mat, sh, x + 1, y, 2, 2, Bone, 1); Px(mat, sh, x + 3, y + 1, Bone); Px(mat, sh, x + 1, y - 1, Blood);
            Run(mat, sh, x, y - 2, 6, hang: true); Run(mat, sh, x - 2, y - 2, 4, hang: true);
        }
    }
}
