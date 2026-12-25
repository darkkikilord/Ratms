using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — Los protagonistas de los desastres del mapa: bichos y trastos de verdad, usados y con sangre.</summary>
    public static partial class WeaponIcons
    {
        private static readonly M Croc = new M(74, 88, 54, 0.9f).Tex(3), CrocD = new M(46, 56, 40).Tex(3), CrocB = new M(154, 146, 104).Tex(3), CrocMouth = new M(132, 62, 62, 0.88f).Tex(3);
        private static readonly M Rot = new M(98, 104, 82).Tex(3), RotD = new M(64, 68, 58).Tex(3), Meat = new M(122, 30, 32, 0.86f).Tex(3), Gut = new M(158, 84, 82, 0.86f).Tex(3), OldSkin = new M(146, 112, 106).Tex(3);
        private static readonly M Stone29 = new M(112, 114, 116).Tex(3), Enamel = new M(172, 174, 164, 0.93f).Tex(4), Snow29 = new M(188, 198, 208, 0.97f).Tex(3), SnowD = new M(140, 150, 164).Tex(3);
        private static readonly M Oil = new M(150, 92, 26, 0.84f), CastIron = new M(44, 44, 48, 0.93f).Tex(3), Brush29 = new M(132, 102, 62).Tex(2), BrushD = new M(88, 66, 42).Tex(2), Carton = new M(142, 108, 70).Tex(3), Bag29 = new M(38, 40, 46, 0.88f), Mould = new M(84, 94, 52).Tex(3);

        private static float C29(double deg) => (float)System.Math.Cos(deg * System.Math.PI / 180);
        private static float S29(double deg) => (float)System.Math.Sin(deg * System.Math.PI / 180);

        /// <summary>Topo de mina saliendo de la tierra: garras como palas en alto (0) o empujando (1). La tierra le llega a (0, -14).</summary>
        public static F MolePop(int frame)
        {
            var f = new F(64); f.At(); bool up = frame % 2 == 0;
            f.Ell(0, -8, 12.4f, 16, MoleFur, 6).Ell(0, -11, 7, 9, MoleBelly, 3, false).Bar(-6, -6, 3, -12, 0.45f, DarkRed, 0.3f, false).Bar(-4, -4, 5, -10, 0.4f, DarkRed, 0.25f, false);
            // Cabeza: ojos casi cegados, hocico pelado y dientes
            f.Ell(0, 5, 9.4f, 9, MoleFur, 4).Poly(OldSkin, 2.4f, -4.4f, 5, 4.4f, 5, 3, -0.6f, -3, -0.6f).Ell(0, 0.6f, 3.4f, 2.6f, Skin, 1.6f);
            for (int i = 0; i < 9; i++) f.Bar(0, 0.6f, C29(i * 40) * 4.6f, 0.6f + S29(i * 40) * 3.8f, 0.5f, Pink, 0.28f, false);
            f.Ell(-1, 0.8f, 0.6f, 0.7f, Dark, 0.4f, false).Ell(1, 0.8f, 0.6f, 0.7f, Dark, 0.4f, false).Ell(-5, 6.8f, 1, 0.8f, Dark, 0.6f, false).Ell(5, 6.8f, 1, 0.8f, Dark, 0.6f, false).Dot(-4.8f, 7, OldBone, 3, 1).Dot(5.2f, 7, OldBone, 3, 1);
            f.Poly(Maw, 0.8f, -4.4f, -3, 4.4f, -3, 3, -7.4f, -3, -7.4f).Poly(OldBone, 0.4f, -1.8f, -2.8f, -0.1f, -2.8f, -0.3f, -6.4f, -1.4f, -6.2f).Poly(OldBone, 0.4f, 0.1f, -2.8f, 1.8f, -2.8f, 1.4f, -5.6f, 0.5f, -5.8f).Poly(OldBone, 0.3f, -3.8f, -3, -2.6f, -3, -3.2f, -4.8f).Poly(OldBone, 0.3f, 2.8f, -3, 3.9f, -3, 3.4f, -4.8f);
            // Casco abollado con la lámpara de carburo
            f.Poly(GreyW, 4, -10, 9.6f, -9, 16, -3.4f, 19.6f, 3, 18.6f, 8.6f, 15.6f, 10, 9.6f).Bar(-11.6f, 9.6f, 11.6f, 9.8f, 1.1f, GreyW).Box(0.4f, 14, 6, 5.6f, Bronze, 1.4f, 1.6f).Ell(0.4f, 14, 2, 2, GlowY, 1);
            // Brazos cortos, manos como palas
            for (int s = -1; s <= 1; s += 2)
            {
                float hx = s * (up ? 17 : 13), hy = up ? 13 : 21;
                f.Bar(s * 9, -6, hx, hy - 4, 3.6f, MoleFur, 3).Ell(hx, hy - 1, 4.4f, 4.2f, OldSkin, 2.4f);
                for (int i = -2; i <= 2; i++) f.Poly(OldBone, 0.5f, hx + i * 1.7f - 0.8f, hy + 1.6f, hx + i * 1.7f + 0.8f, hy + 1.6f, hx + i * 2.5f, hy + 8.4f - System.Math.Abs(i));
            }
            f.Weather(3, 1.1f, 0.4f, 0.8f); return f.Blooded(up ? 17 : 13, up ? 18 : 26, 2.4f, 4, 0.95f).Blooded(-3, -8, 2.6f, 9, 0.9f);
        }

        /// <summary>Cocodrilo de alcantarilla saltando a la derecha: boca abierta (0) o cerrada (1). Mide unas 4 unidades.</summary>
        public static F Crocodile(int frame)
        {
            var f = new F(140); f.At(); bool open = frame % 2 == 0;
            // Cola larga con doble cresta
            f.Poly(Croc, 5, -16, 8, -34, 6.6f, -50, 11, -62, 20, -69, 32, -65, 14, -52, 1, -36, -5, -16, -10);
            for (int i = 0; i < 9; i++) f.Poly(CrocD, 0.9f, -20 - i * 4.8f, 7 + i * i * 0.24f, -24.6f - i * 4.8f, 11.4f + i * i * 0.27f, -24.6f - i * 4.7f, 6.6f + i * i * 0.26f);
            f.Bar(-16, -7, -25, -15, 3.8f, CrocD, 2.4f).Bar(-25, -15, -31, -14, 1.8f, CrocD, 1.2f).Bar(14, -7, 9, -17, 3.4f, CrocD, 2).Bar(9, -17, 13, -20, 1.6f, CrocD, 1);
            // Cuerpo bajo y largo, con sus placas
            f.Poly(Croc, 7, -38, 4.6f, -26, 8, -12, 11.4f, 6, 12, 22, 10, 26, 2, 24, -8, 8, -12, -12, -11.6f, -26, -7, -38, -2.4f).Poly(CrocB, 3, -27, -5.4f, 23, -5.4f, 16, -11, -10, -11.6f);
            for (int i = 0; i < 11; i++) f.Bar(-19 + i * 3.8f, -5.8f, -18.6f + i * 3.8f, -11, 0.28f, CrocD, 0.2f, false);
            for (int r = 0; r < 3; r++) for (int i = 0; i < 10; i++) f.Poly(CrocD, 0.7f, -21 + i * 4.4f + r, 8.4f - r * 4.2f, -18.6f + i * 4.4f + r, 10.6f - r * 4.2f, -17 + i * 4.4f + r, 8.2f - r * 4.2f, -19 + i * 4.4f + r, 6.6f - r * 4.2f);
            for (int i = 0; i < 9; i++) f.Poly(CrocD, 0.8f, -21 + i * 4.8f, 10 + (4 - System.Math.Abs(4 - i)) * 0.4f, -19.4f + i * 4.8f, 13.6f + (4 - System.Math.Abs(4 - i)) * 0.4f, -17 + i * 4.8f, 10 + (4 - System.Math.Abs(4 - i)) * 0.4f);
            // Una cicatriz vieja, grapada
            f.Bar(-12, 5, 0, -2, 0.6f, OldSkin, 0.4f, false); for (int i = 0; i < 4; i++) f.Bar(-10.6f + i * 3, 5.6f - i * 1.8f, -9.8f + i * 3, 2.6f - i * 1.8f, 0.34f, Steel, 0.34f, false);
            // Fauces
            float a = open ? 29 : -2, b = open ? -25 : 2;
            if (open) f.Poly(Maw, 2, 18, 8, 34, 12, 38, 0, 33, -13, 18, -8);
            f.At(20, -2, b).Poly(Croc, 3, -4, 4, 12, 2.4f, 34, 1.2f, 43, 1.4f, 44, -1.6f, 40, -4, 12, -7, -4, -7);
            if (open) f.Poly(CrocMouth, 1.2f, 2, 3, 40, 1.4f, 38, 0, 4, 0.4f).Bar(6, 3.4f, 28, 2.4f, 1.6f, Gut, 0.8f);
            for (int i = 0; i < 11; i++) { float x = 8 + i * 3.2f, h = 2.6f + i * 7 % 4 * 0.75f; if (i != 4) f.Poly(OldBone, 0.4f, x, 1.4f, x + 0.9f + (i % 3 - 1) * 0.4f, 1.4f + h, x + 1.9f, 1.3f); }
            f.At(20, 2, a).Poly(Croc, 3.4f, -8, 8, 0, 11.6f, 8, 8.4f, 14, 5.4f, 34, 4.6f, 42, 6.6f, 46, 4, 44, 0.4f, 38, -0.6f, 8, -1.4f, -6, -6);
            if (open) f.Poly(CrocMouth, 1.2f, 0, 0, 42, 1, 42, -0.6f, 4, -2);
            for (int i = 0; i < 11; i++) { float x = 8.6f + i * 3.2f, h = 2.6f + i * 5 % 4 * 0.75f; if (i != 7) f.Poly(OldBone, 0.4f, x, 0, x + 1 + (i % 3 - 1) * 0.4f, -h, x + 2, 0); }
            for (int i = 0; i < 8; i++) f.Ell(11 + i * 3.8f, 4.2f - i * 0.12f, 1, 0.6f, CrocD, 0.6f, false);
            f.Ell(43, 6, 1.1f, 0.7f, Dark, 0.6f, false).Poly(CrocD, 2, -3, 9, 0, 14, 6, 13.6f, 9.4f, 9);
            f.Ell(3.6f, 10.4f, 2.4f, 1.9f, Dark, 0.8f, false).Ell(3.7f, 10.4f, 1.8f, 1.4f, HazW, 0.8f, false).Bar(3.8f, 11.7f, 3.8f, 9.1f, 0.35f, Dark, 0.2f, false).Bar(-0.6f, 12.4f, 7.6f, 11, 0.8f, CrocD, 0.6f, false); f.At();
            // Patas de delante
            foreach (var (x, y, u, v) in new[] { (17f, -6f, 25f, -15f), (-6f, -7f, -14f, -17f) }) { f.Bar(x, y, u, v, 3.8f, Croc, 2.2f); for (int i = 0; i < 4; i++) f.Bar(u, v, u + 4.4f - i * 2, v - 1.6f - i * 0.8f, 0.8f, CrocD, 0.5f).Bar(u + 4.4f - i * 2, v - 1.6f - i * 0.8f, u + 5.8f - i * 2.2f, v - 3 - i * 0.6f, 0.4f, OldBone, 0.15f); }
            // Lo que queda del último
            if (!open) f.Bar(44, -1, 47, -8, 0.9f, Skin, 0.6f).Bar(47, -8, 45, -14, 0.7f, Skin, 0.3f);
            f.Weather(7, 1.2f, 0, 0); return f.Blooded(open ? 46 : 52, open ? -14 : -1, 4, 5, 0.95f).Blooded(open ? 40 : 40, open ? 16 : 1, 3.2f, 11, 0.9f).Blooded(2, 0, 2.2f, 21, 0.7f);
        }
        /// <summary>Los ojos que asoman del agua (la línea del agua, en y = -6).</summary>
        public static F CrocEyes()
        {
            var f = new F(52); f.At(); f.Poly(Croc, 2.4f, -22, -8, -18, -4, -12, -3.4f, -9, 1, -4, 1.4f, 0, -2.6f, 14, -4.6f, 20, -2.4f, 24, -5, 24, -8);
            f.Ell(-6, -1.6f, 2.5f, 2, Dark, 0.8f, false).Ell(-6, -1.6f, 1.9f, 1.5f, HazW, 0.8f, false).Bar(-5.8f, -0.2f, -5.8f, -3, 0.4f, Dark, 0.25f, false).Bar(-10.6f, 0.8f, -2, -0.4f, 0.9f, CrocD, 0.6f, false).Ell(20.4f, -3.6f, 1, 0.6f, Dark, 0.6f, false);
            for (int i = 0; i < 4; i++) f.Poly(CrocD, 0.6f, -21 + i * 2.6f, -5.4f + i * 0.4f, -19.8f + i * 2.6f, -2.4f + i * 0.4f, -18.4f + i * 2.6f, -5 + i * 0.4f);
            f.Weather(5, 1.1f, 0, 0); f.Edge = 0.5f; return f;
        }

        /// <summary>La muerta: rata a medio pudrir con los brazos por delante (mira a la derecha). Pies en (0, -20).</summary>
        public static F DeadRat(int frame)
        {
            var f = new F(56); f.At(); float s = frame % 2 == 0 ? 1.6f : -1.6f;
            for (int i = 0; i < 6; i++) f.Box(-10 - i * 2.2f, -14 - i * 0.3f + s * i * 0.2f, 1.6f, 1.7f - i * 0.16f, OldBone, 0.3f, 0.6f);
            f.Bar(-5, -12, -6 - s, -19, 2.8f, RotD, 2).Bar(-6 - s, -19.4f, -2 - s, -19.6f, 1.3f, RotD, 0.8f).Bar(4, -12, 3 + s, -15.6f, 0.9f, OldBone, 0.8f).Bar(3 + s, -15.6f, 5 + s, -19, 0.8f, OldBone, 0.7f); for (int i = 0; i < 3; i++) f.Bar(5 + s, -19, 9 + s - i, -19.8f + i * 0.5f, 0.4f, OldBone, 0.25f);
            // Tronco abierto, con lo que queda dentro
            f.Poly(Rot, 4.4f, -11, -8, -8.6f, 1, -2, 4, 6, 3, 9.4f, -3, 8.6f, -12, 2, -16, -7, -15).Poly(Night, 1.6f, -3, 0, 5, 0.6f, 8, -5, 6, -13, 0, -13.6f, -4, -7);
            f.Bar(-1, 1, -0.4f, -13, 0.7f, OldBone, 0.6f, false); for (int i = 0; i < 5; i++) f.Bar(-0.8f, -0.8f - i * 2.1f, 4.4f, -0.4f - i * 2.1f, 0.6f, OldBone, 0.5f, false).Bar(4.4f, -0.4f - i * 2.1f, 6.8f - i * 0.3f, -2.4f - i * 2, 0.5f, OldBone, 0.3f, false);
            f.Ell(2.6f, -11.4f, 3.4f, 2, Meat, 1.2f, false).Bar(3, -12, 7, -15.4f, 1.1f, Gut, 1).Bar(7, -15.4f, 5.4f, -19, 1, Gut, 0.8f).Poly(DarkRed, 0.8f, -10, -3, -5, 2, -3, -1, -6, -7, -10.6f, -10);
            // Brazos: uno con pellejo, otro ya no
            f.Bar(3, -1.6f, 13, 0.6f + s, 2, RotD, 1.5f).Bar(13, 0.6f + s, 20, 1.4f + s, 1.4f, Rot, 1.1f).Bar(5, -4, 11.6f, -5.6f - s, 0.8f, OldBone, 0.7f).Bar(11.6f, -5.6f - s, 18.6f, -3.6f - s, 0.6f, OldBone, 0.5f).Bar(11.8f, -4.6f - s, 18.4f, -2.8f - s, 0.4f, OldBone, 0.4f);
            for (int i = -1; i <= 1; i++) f.Bar(20, 1.4f + s, 22.4f, 1.6f + s + i * 1.6f, 0.6f, Rot, 0.4f).Bar(22.4f, 1.6f + s + i * 1.6f, 24.2f, 0.8f + s + i * 2, 0.4f, OldBone, 0.15f).Bar(18.6f, -3.4f - s, 22.4f, -3 - s + i * 1.7f, 0.42f, OldBone, 0.2f);
            // Cabeza: la mitad de delante, calavera pelada; detrás, pellejo y una oreja a jirones
            f.Ell(3, 8.4f, 8.4f, 7.4f, Rot, 4).Poly(RotD, 1.6f, -8.6f, 14, -6, 20, -4, 16.4f, -1.4f, 19.6f, 0.4f, 15, -1, 10.6f, -5, 10.4f);
            f.Poly(OldBone, 2, 2.4f, 12.4f, 7, 14.4f, 12, 11, 18.6f, 7.4f, 19.6f, 5, 13, 3.6f, 6, 3.6f, 3.6f, 7).Ell(9, 9.4f, 2.5f, 2.2f, Night, 0.8f, false).Ell(9.3f, 9.2f, 0.7f, 0.7f, GlowR, 0.5f, false).Ell(18.2f, 6, 0.7f, 0.6f, Night, 0.4f, false).Bar(5, 13, 6.4f, 10.6f, 0.2f, Dark, 0.12f, false).Bar(6.4f, 10.6f, 5.6f, 9, 0.2f, Dark, 0.1f, false);
            f.Poly(Maw, 0.6f, 6, 3.8f, 17, 4.2f, 14, -0.6f, 6, 0).Poly(OldBone, 1, 4, 1.4f, 8, -0.4f, 15.4f, -1.8f, 15, -3.4f, 8, -2.8f, 3.4f, -0.6f).Poly(OldBone, 0.4f, 17, 4.6f, 18.6f, 4.8f, 17.6f, 0.4f, 16.8f, 0.8f).Poly(OldBone, 0.3f, 14.2f, -2, 15.4f, -2, 16, 1.2f);
            for (int i = 0; i < 4; i++) f.Box(8 + i * 1.5f, 3, 1, 1.3f, OldBone, 0.2f, 0.4f, false); f.Bar(6.6f, 3.4f, 7.2f, 0, 0.5f, Meat, 0.4f, false);
            f.Weather(9, 1.3f, 0, 0); return f.Blooded(-4, -5, 2.6f, 4, 0.9f).Blooded(3, 6, 2, 8, 0.85f);
        }
        /// <summary>La mano que sale de la tierra. Muñeca en (0, -14).</summary>
        public static F DeadHand()
        {
            var f = new F(32); f.At(); f.Bar(-0.8f, -14, -0.6f, -3, 0.9f, OldBone, 0.8f).Bar(1, -14, 1, -3, 0.7f, OldBone, 0.6f).Bar(0, -14, 0, -9, 2, Rot, 1.4f).Poly(Rot, 1.4f, -3.4f, -3, 3.4f, -3, 3.8f, 2, -3.4f, 2);
            for (int i = 0; i < 4; i++) { float x = -3 + i * 2, u = x * 1.5f, h = i == 0 || i == 3 ? 5 : 7; f.Bar(x, 1.6f, u, h - 1, 0.8f, i == 2 ? OldBone : Rot, 0.6f).Bar(u, h - 1, u + 1.2f, h + 2.4f, 0.6f, i == 2 ? OldBone : Rot, 0.4f).Bar(u + 1.2f, h + 2.4f, u + 2.2f, h + 3.6f, 0.4f, OldBone, 0.1f); }
            f.Bar(3.4f, -1.4f, 6.6f, 0.4f, 0.8f, Rot, 0.5f).Bar(6.6f, 0.4f, 7.4f, 2.4f, 0.4f, OldBone, 0.1f); f.Weather(5, 1.4f, 0, 0); return f.Blooded(0, -2, 1.7f, 4, 0.8f);
        }
        /// <summary>Lápida torcida, clavada en su pivote (0, -18).</summary>
        public static F Gravestone()
        {
            var f = new F(44); f.At(); f.Poly(Stone29, 2.4f, -11, -18, 11, -18, 11, 7, 8, 14, 1, 17.6f, -2, 14, -5, 15.6f, -9, 12, -11, 6).Box(0, -17, 27, 5, Stone29, 1, 2);
            f.Bar(-2, 14, -3.4f, 8, 0.4f, Dark, 0.3f, false).Bar(-3.4f, 8, 1, 2, 0.35f, Dark, 0.25f, false).Bar(1, 2, -1, -4, 0.3f, Dark, 0.1f, false); SkullR(f, 4, 9.4f, 0.62f, 0); f.Poly(Mould, 1, -11, -15, -11, -4, -7, -9, -4, -15).Poly(Mould, 0.8f, 11, -15, 11, -9, 6, -14);
            f.Weather(6, 1.4f, 0, 0); return f.Stencil("AQUI YACE", 0, -4.6f, 2.2f, InkK, 0.8f, 0.14f, 0.2f).Stencil("DE MOMENTO", 0, -8.6f, 2, InkK, 0.8f, 0.14f, 0.2f);
        }

        /// <summary>La cabeza de la prensa; la cara que aplasta está en (0, -20).</summary>
        public static F PressHead()
        {
            var f = new F(104); f.At();
            for (int s = -1; s <= 1; s += 2) f.Bar(s * 26, 28, s * 26, -4, 2.8f, Steel).Bar(s * 26, 28, s * 26, 12, 4.6f, GreyWD).Box(s * 26, 12, 11, 3, GreyW, 0.6f, 1).Bar(s * 31, 24, s * 42, 14, 1.2f, Rubber, 1.2f).Bar(s * 42, 14, s * 40, 0, 1.2f, Rubber, 1.2f);
            f.Box(0, 13, 32, 24, GreyW, 2, 3).Box(0, 13, 22, 15, GreyWD, 1, 1.6f); for (int i = 0; i < 4; i++) f.Bar(-9, 18 - i * 3.4f, 9, 18 - i * 3.4f, 0.7f, Dark, 0.7f, false);
            f.Box(0, -6, 92, 14, GreyW, 1.4f, 3).Box(0, -16.4f, 97, 7.4f, IronD28, 0.8f, 2); for (int i = 0; i < 12; i++) f.Poly(HazW, 0.3f, -46 + i * 8, -1.4f, -42.4f + i * 8, -1.4f, -45 + i * 8, -5.2f, -48.6f + i * 8 + (i == 0 ? 2.6f : 0), -5.2f);
            for (int i = 0; i < 9; i++) f.Ell(-42 + i * 10.5f, -10, 1.3f, 1.3f, Steel, 1); for (int i = 0; i < 14; i++) f.Bar(-46 + i * 7, -19.6f, -44 + i * 7, -17.4f, 0.4f, Dark, 0.3f, false);
            f.Weather(8, 1.3f, 1.4f, 1.1f); f.Stencil("DIAS SIN ACCIDENTES: 0", 0, -7.4f, 3, InkW, 0.9f, 0.13f, 0.2f);
            return f.Blooded(-24, -16, 6, 4, 1).Blooded(8, -17, 4.6f, 8, 1).Blooded(33, -15, 5.4f, 13, 0.95f).Blooded(-2, 6, 2.4f, 17, 0.7f);
        }
        /// <summary>Un tramo del pistón (se repite hacia arriba).</summary>
        public static F PressRod() { var f = new F(32); f.Box(0, 0, 13, 40, Steel, 0.2f, 6, false).Box(0, 0, 0.8f, 40, Dark, 0.1f, 0.5f, false).Box(0, -6, 16, 4, GreyW, 1, 1.6f); f.Edge = 0.42f; return f; }

        /// <summary>Nevera de vertedero: algo se quedó dentro, y no era comida.</summary>
        public static F Fridge()
        {
            var f = new F(60); f.At(); f.Bar(-9, 1, -20, -4, 1.7f, Rot, 1.3f).Bar(-20, -4, -23, -9, 1.2f, RotD, 0.8f); for (int i = 0; i < 3; i++) f.Bar(-23, -9, -25.6f + i * 1.7f, -12.4f, 0.5f, OldBone, 0.2f);
            f.Box(0, 0, 27, 50, Enamel, 2.4f, 3.4f).Bar(-13, 8, 13, 7, 0.7f, Dark, 0.7f, false).Bar(-13, 8, -13, -22, 0.8f, Dark, 0.5f, false).Bar(9, 12, 9, 20, 1, Steel).Bar(9, -8, 9.6f, 3, 1, Steel).Poly(Mould, 1, -13, -25, 13, -25, 10, -21, 2, -22.6f, -6, -19.6f, -13, -21);
            f.Weather(12, 1.3f, 1.7f, 1.2f); f.Stencil("NO ABRIR", 0, 16, 3.4f, InkR, 0.9f, 0.14f, 0.3f); return f.Blooded(-11, 4, 3.4f, 5, 1).Blooded(-10, -8, 4, 9, 1);
        }
        public static F Washer()
        {
            var f = new F(48); f.At(); f.Box(0, 0, 36, 38, Enamel, 2.4f, 3.4f).Box(0, 14, 31, 5, GreyW, 0.8f, 1).Ell(-11, 14, 1.8f, 1.8f, Steel, 1).Ell(-5, 14, 1.3f, 1.3f, Dark, 0.8f).Ell(0, -4, 12.4f, 12.4f, Steel, 2.4f).Ell(0, -4, 9.4f, 9.4f, Night, 2, false).Ell(0, -4, 8.4f, 8.4f, new M(70, 22, 26, 0.84f), 4, false);
            f.At(1, -4, 24); f.Poly(OldBone, 1.4f, -5, 2, -1, 3.6f, 5.4f, 0.4f, 5, -1.4f, -1, -2, -4.6f, -1.4f).Ell(0, 0.8f, 1.2f, 1, Night, 0.6f, false).Poly(OldBone, 0.3f, 4, -1.4f, 5, -1.4f, 4.6f, -4); f.At();
            f.Bar(-6, 2, -1, 4, 0.5f, White, 0.2f, false); f.Weather(4, 1.3f, 1.6f, 1.2f); return f.Blooded(3, -15.6f, 3, 6, 1).Blooded(12, 6, 2.4f, 15, 0.7f);
        }
        public static F TyreBig()
        {
            var f = new F(44); f.At(); f.Ell(0, 0, 18, 18, Rubber, 5); for (int i = 0; i < 20; i++) f.Bar(C29(i * 18) * 15.6f, S29(i * 18) * 15.6f, C29(i * 18 + 6) * 18.4f, S29(i * 18 + 6) * 18.4f, 0.8f, Gun, 0.8f);
            f.Ring(0, 0, 13, 0.7f, Gun, 0, 360, false).Ell(0, 0, 9.4f, 9.4f, Rust, 2.6f).Ell(0, 0, 6, 6, IronD28, 1.6f); for (int i = 0; i < 5; i++) f.Ell(C29(i * 72 + 18) * 3.6f, S29(i * 72 + 18) * 3.6f, 1, 1, Dark, 0.6f, false);
            f.Weather(6, 1.4f, 1.4f, 0.6f); return f.Blooded(11, 9, 3, 7, 0.8f);
        }
        /// <summary>Bolsa de basura reventada, con una cola fuera.</summary>
        public static F Bin()
        {
            var f = new F(40); f.At(); f.Bar(8, -8, 16, -11, 1, Skin, 0.8f).Bar(16, -11, 19, -7, 0.8f, Skin, 0.3f); f.Poly(Bag29, 5, -14, -10, -13, 2, -6, 8, 5, 8, 13, 1, 14, -9, 7, -15, -8, -15).Poly(Bag29, 1.2f, -4, 7, 4, 7, 8, 15, 2, 12, -6, 16).Bar(-4, 7.8f, 4, 7.8f, 1, RedW);
            for (int i = 0; i < 5; i++) f.Bar(-9 + i * 4, 3 - i % 2 * 2, -11 + i * 5, -8, 0.4f, new M(76, 80, 92), 0.2f, false); f.Poly(Maw, 1, 4, -4, 10, -2, 9, -9, 5, -10).Bar(6, -5, 12, -3, 0.8f, OldBone, 0.6f).Ell(12.6f, -2.6f, 1.2f, 1.1f, OldBone, 0.6f);
            f.Weather(4, 1.1f, 0, 0); return f.Blooded(7, -8, 2.8f, 3, 1);
        }
        public static F Crate29()
        {
            var f = new F(40); f.At(); f.Box(0, 0, 30, 25, Carton, 0.6f, 2).Box(0, 0, 5, 25, Sandy, 0.3f, 1, false).Poly(Carton, 0.8f, -15, 12, -20, 15, -7, 17, -1, 12).Poly(Carton, 0.8f, 15, 12, 18, 18, 6, 16, 1, 12).Poly(new M(82, 58, 42).Tex(3), 1.4f, -15, -12.6f, 15, -12.6f, 15, -4, 8, -7, 1, -3, -7, -8, -15, -5);
            f.Weather(9, 1.3f, 0, 0); return f.Stencil("RESTOS", 0, 4, 4, InkK, 0.85f, 0.15f, 0.3f).Blooded(-6, -7, 3, 5, 0.95f);
        }

        /// <summary>Bola de nieve con una rata dentro: patas, cola y hocico por fuera.</summary>
        public static F SnowBallRat()
        {
            var f = new F(64); f.At();
            f.Bar(-16, 10, -25, 15, 1.3f, Skin, 0.8f).Bar(-25, 15, -28, 11, 0.8f, Skin, 0.3f).Bar(14, 14, 20, 22, 2.6f, Fur, 1.8f).Bar(20, 22, 25, 21, 1.4f, OldSkin, 0.8f).Bar(-8, -18, -13, -26, 2.6f, Fur, 1.8f).Bar(-13, -26, -8.6f, -29, 1.4f, OldSkin, 0.8f).Bar(17, -7, 26, -11, 3, Fur, 1.4f).Ell(26.6f, -11.4f, 1.4f, 1.3f, Pink, 0.8f).Poly(OldBone, 0.3f, 23, -12, 24.6f, -12.4f, 23.8f, -15.4f);
            f.Ell(0, 0, 21, 21, Snow29, 9); for (int i = 0; i < 16; i++) f.Ell(C29(i * 22.5 + 9) * (18.6f + i % 3), S29(i * 22.5 + 9) * (18.6f + i % 3), 2 + i * 5 % 4 * 0.8f, 1.8f + i * 3 % 4 * 0.6f, Snow29, 1.4f, false);
            for (int i = 0; i < 14; i++) f.Ell(-14 + i * 11 % 29, -14 + i * 17 % 29, 1.4f + i % 3, 1 + i % 2 * 0.6f, SnowD, 0.8f, false); for (int i = 0; i < 6; i++) f.Bar(-14 + i * 5.6f, -8 + i * 7 % 15, -11 + i * 5.6f, -6 + i * 7 % 15, 0.6f, i % 2 == 0 ? Wood : Stone29, 0.4f, false);
            f.Weather(8, 0.9f, 0, 0); return f.Blooded(13, -7, 4.4f, 5, 0.9f).Blooded(-6, 6, 3, 12, 0.7f).Blooded(-9, -15, 2.6f, 17, 0.8f);
        }

        /// <summary>La sartén gigante, de hierro y quemada: mango a la izquierda, aceite dentro. Mide unas 6 unidades.</summary>
        public static F Pan()
        {
            var f = new F(200); f.At(); f.Bar(-88, 12, -18, 7, 4.4f, CastIron, 4).Ell(-86, 11.8f, 4.6f, 4, CastIron, 2).Ell(-86, 11.8f, 2, 1.7f, Dark, 0.8f, false).Bar(-78, 11.4f, -34, 8.2f, 0.7f, Dark, 0.7f, false);
            f.Poly(Oil, 2, -18, 13, 82, 13, 78, 4, -14, 4); for (int i = 0; i < 9; i++) f.Ell(-10 + i * 11, 12.8f, 2.2f + i % 3, 1.3f, Oil, 1); f.Bar(18, 13, 21, 21, 1.5f, new M(52, 34, 26).Tex(3), 1.1f).Bar(21, 21, 25, 22, 0.9f, new M(52, 34, 26), 0.4f).Bar(46, 13, 52, 20, 0.9f, OldBone, 0.8f).Ell(52.6f, 20.6f, 1.5f, 1.3f, OldBone, 0.7f);
            f.Poly(CastIron, 5, -24, 13, -18, 11, 82, 11, 88, 13, 76, -5, -12, -5).Bar(-24, 13, 88, 13, 1.4f, CastIron); for (int i = 0; i < 7; i++) f.Bar(-10 + i * 14, 11, -11 + i * 14, 4 - i % 3 * 2.4f, 1.2f + i % 2 * 0.5f, new M(74, 42, 22, 0.86f), 0.7f, false);
            f.Weather(7, 1.4f, 1.1f, 0); return f.Blooded(60, -2, 4, 5, 0.7f);
        }

        /// <summary>Matojo rodante que se ha llevado una calavera por delante.</summary>
        public static F Tumbleweed()
        {
            var f = new F(44); f.At(); f.Ell(0, 0, 11, 11, BrushD, 5, false); SkullR(f, 2, 3, 0.72f, 24);
            for (int i = 0; i < 34; i++) { double a = i * 137.5, b = a + 74 + i % 3 * 23; float r = 12.4f + i % 5 * 1.7f, q = r - 2 - i % 3; f.Bar(C29(a) * r, S29(a) * r, C29(b) * q, S29(b) * q, 0.55f, i % 3 == 0 ? BrushD : Brush29, 0.3f); }
            for (int i = 0; i < 12; i++) f.Bar(C29(i * 30) * 15, S29(i * 30) * 15, C29(i * 30 + 14) * 20, S29(i * 30 + 14) * 20, 0.4f, Brush29, 0.12f); f.Edge = 0.3f; return f;
        }
        /// <summary>Pañuelo de bandolera (mira a la derecha), a la altura del hocico.</summary>
        public static F Bandana() { var f = new F(28); f.At(); f.Poly(RedW, 1.4f, -8, 4, 10, 2, 9, -3, 3, -9, -3, -5).Bar(-8, 3.4f, -12, 5, 1.2f, RedW, 0.8f).Bar(-8, 3, -12.6f, 0.6f, 1.2f, RedW, 0.8f).Bar(-5, 2, 1, -5, 0.35f, DarkRed, 0.2f, false).Bar(6, 1.4f, 3, -6, 0.35f, DarkRed, 0.2f, false); return f.Weather(4, 1.4f, 0, 0); }
    }
}
