using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.20 — TODO LO QUE VUELA Y LO QUE CAE, con definición de verdad: el biplano de los bombardeos, el
    ///  carguero que suelta a las ratas, el helicóptero y las bombas. Miran a la DERECHA.
    /// </summary>
    public static partial class WeaponIcons
    {
        private static readonly M Tan = new M(196, 164, 108, 0.97f);
        private static readonly M TanD = new M(150, 118, 76, 0.97f);
        private static readonly M Rust = new M(150, 82, 48).Tex(3);
        private static readonly M DarkRed = new M(150, 30, 32, 0.96f);
        private static readonly M Night = new M(M.C(10, 8, 16), M.C(16, 13, 24), M.C(24, 20, 34), M.C(36, 30, 48), M.C(60, 50, 70), false);

        /// <summary>Piloto asomado: cabeza de rata con gorro de cuero, gafas y bufanda al viento.</summary>
        private static void Pilot(F f, float x, float y, float s, M cap, bool scarf = true)
        {
            f.At(x, y, 0, s);
            if (scarf) f.Poly(Red, 1.4f, -3, -5, -10, -3, -17, -6, -24, -3, -23, -7, -16, -10, -9, -7.4f, -2, -8.4f);
            f.Ell(0, 0, 6.6f, 6, Fur, 4).Bar(4, -1.4f, 11, -2.8f, 3.2f, Fur, 1.5f).Ell(12.4f, -2.8f, 1.5f, 1.4f, Pink);
            f.Ell(-1.6f, 2.4f, 6.6f, 5, cap, 3).Ell(-5.4f, 5.4f, 3.2f, 3.6f, Skin, 1.6f).Bar(-6, 1, -5, -5, 1.6f, cap);
            f.Bar(-5, 2, 4, 1.6f, 0.9f, Dark).Ell(4.2f, 1.6f, 3, 2.8f, Brass, 1).Ell(4.4f, 1.6f, 2, 1.9f, Window, 1, false);
            f.Poly(Bone, 0.5f, 8.4f, -4.4f, 10.4f, -4.6f, 9.8f, -7.2f, 8.6f, -7);
            f.At();
        }

        /// <summary>Boca de tiburón pintada en el morro.</summary>
        private static void SharkMouth(F f, float x, float y, float s)
        {
            f.At(x, y, 0, s);
            f.Poly(DarkRed, 1, -9, 2, 10, 4, 10, -1, 2, -5, -6, -4.4f);
            for (int i = 0; i < 5; i++) { float a = -7.4f + i * 3.6f, b = 2.2f + i * 0.4f; f.Poly(Bone, 0.4f, a, b, a + 3, b + 0.3f, a + 1.5f, b - 2.6f); }
            for (int i = 0; i < 4; i++) { float a = -5 + i * 3.4f, b = -4.2f + i * 0.5f; f.Poly(Bone, 0.4f, a, b, a + 2.8f, b + 0.4f, a + 1.4f, b + 2.4f); }
            f.Ell(3, 9, 3, 2.5f, White, 1).Ell(4, 8.6f, 1.2f, 1.4f, Dark, 1, false).Bar(-0.6f, 12, 6, 10.4f, 0.7f, Dark, 0.7f, false);
            f.At();
        }

        /// <summary>El biplano (unos 86×44).</summary>
        public static F PlaneBody()
        {
            var f = new F(96); f.At();
            // Tren de aterrizaje
            f.Bar(12, -9, 15, -17, 1, Wood).Bar(18, -9, 15, -17, 1, Wood).Ell(15, -18, 5, 5, Dark, 2).Ell(15, -18, 2.4f, 2.4f, Steel, 1.4f);
            f.Bar(-36, -3, -39, -8, 0.8f, Wood).Ell(-39, -9, 1.8f, 1.8f, Dark);
            // Cola
            f.Poly(Red, 2, -30, 4, -38, 18, -45, 18, -46, 4, -42, 0).Bar(-38, 17, -39.4f, 2, 0.6f, DarkRed, 0.6f, false).Box(-38, 3.4f, 17, 2.6f, Tan, 1.2f, 1.4f);
            // Fuselaje
            f.Poly(Olive, 6, -42, 4, -8, 9, 20, 9, 24, 6, 24, -6, 18, -9, -8, -7, -41, 0);
            for (int i = 0; i < 4; i++) f.Bar(-34 + i * 8, 4.4f + i * 0.9f, -34 + i * 8, -0.6f - i * 1.3f, 0.35f, ArmyD, 0.35f, false);
            f.Bar(-38, 2.4f, 12, 0.4f, 0.3f, ArmyD, 0.3f, false);
            // Remiendo de chapa y escarapela
            f.Box(-9, -3.4f, 8, 5, Rust, 0.4f, 1).Dot(-12, -1.8f, Steel, 3).Dot(-6, -1.8f, Steel, 3).Dot(-12, -5, Steel, 3).Dot(-6, -5, Steel, 3);
            f.Ell(-20, 1.8f, 4.6f, 4.6f, White, 1, false).Ell(-20, 1.8f, 3.1f, 3.1f, Red, 1, false).Ell(-20, 1.8f, 1.4f, 1.4f, Hazard, 1, false);
            // Morro
            f.Poly(Red, 5, 14, 9.4f, 26, 8.4f, 30, 4, 30, -4, 26, -8.4f, 14, -9.4f).Box(14.6f, 0, 1.6f, 18, Hazard, 0.6f, 3, false);
            SharkMouth(f, 21, -4, 0.7f);
            for (int i = 0; i < 3; i++) f.Tube(17 + i * 3.6f, 19 + i * 3.6f, 9.6f - i * 0.5f, 1.1f, Gun);
            f.Bar(17, 11, 10, 12, 1, Rust, 0.8f).Ell(31, 0, 3.4f, 4.2f, Steel, 3);
            // Piloto y parabrisas
            f.Ell(-11, 9.4f, 8, 2.4f, Dark, 1.4f); Pilot(f, -12, 15, 0.9f, DWood); f.Poly(Window, 1, -1, 9, 0.6f, 14, 2.6f, 9);
            // Alas, montantes y tirantes
            f.Bar(5, -8, 4, 25, 0.8f, Wood).Bar(20, -8, 21, 25, 0.8f, Wood).Bar(5, -8, 21, 24, 0.25f, Steel, 0.25f, false).Bar(20, -8, 4, 24, 0.25f, Steel, 0.25f, false);
            f.Box(14, 26, 32, 4.6f, Tan, 2.2f, 2.4f).Box(4, 26, 1, 4, TanD, 0.3f, 1, false).Box(12, 26, 1, 4, TanD, 0.3f, 1, false).Box(20, 26, 1, 4, TanD, 0.3f, 1, false).Box(28.4f, 26, 3, 4.6f, Red, 1.4f, 2, false);
            f.Box(7, -8.4f, 34, 4.4f, Tan, 2.1f, 2.4f).Box(-5, -8.4f, 1, 3.8f, TanD, 0.3f, 1, false).Box(8, -8.4f, 1, 3.8f, TanD, 0.3f, 1, false).Box(22.4f, -8.4f, 3, 4.4f, Red, 1.4f, 2, false);
            // Ametralladora en el ala
            f.Tube(14, 32, 29.4f, 0.9f, Gun).Box(14, 29.4f, 8, 2.4f, Dark, 0.6f);
            return f;
        }

        /// <summary>Hélice de canto (0-2, cada vez más corta) con su borrón.</summary>
        public static F PropBlur(int frame)
        {
            var f = new F(48); f.At(); float h = frame == 0 ? 19 : frame == 1 ? 13 : 6;
            f.Bar(0, -h, 0, h, 1.2f, Wood, 1.2f).Bar(0, -h, 0, -h + 3, 1.2f, Hazard, 1.2f, false).Bar(0, h, 0, h - 3, 1.2f, Hazard, 1.2f, false).Ell(1.4f, 0, 2.6f, 3, Steel, 2);
            return f;
        }

        /// <summary>El carguero destartalado que suelta a las ratas (unos 150×62): portón abierto, ventanillas y chapas de cada padre.</summary>
        public static F CargoBody()
        {
            var f = new F(160); f.At();
            // Ruedas
            f.Bar(26, -18, 28, -27, 1.6f, Gun).Ell(28, -28, 6.4f, 6.4f, Dark, 2.4f).Ell(28, -28, 2.8f, 2.8f, Steel, 1.6f).Bar(-18, -18, -17, -27, 1.6f, Gun).Ell(-17, -28, 6.4f, 6.4f, Dark, 2.4f).Ell(-17, -28, 2.8f, 2.8f, Steel, 1.6f);
            // Cola
            f.Poly(Olive, 3, -50, 10, -62, 38, -74, 38, -76, 10, -70, 4).Poly(Red, 2, -62, 38, -74, 38, -74.6f, 30, -65.4f, 30).Bar(-64, 29, -66, 10, 0.6f, ArmyD, 0.6f, false).Box(-62, 11, 28, 4, Olive, 2, 2.2f);
            // Panza y lomo
            f.Poly(Olive, 13, -74, 9, -52, 17, 20, 19, 46, 17, 62, 9, 68, 0, 64, -10, 46, -17, 0, -19, -40, -13, -72, 3);
            f.Poly(Tan, 5, -40, -13, 0, -19, 46, -17, 64, -10, 67, -5, 44, -9, 0, -11, -44, -7);
            for (int i = 0; i < 8; i++) f.Bar(-50 + i * 13, 16.6f, -50 + i * 13, -12, 0.35f, ArmyD, 0.35f, false);
            f.Bar(-66, 6.6f, 58, 11, 0.35f, ArmyD, 0.35f, false);
            // Chapas remachadas
            Patch(f, -46, 4, 13, 8, Rust, -4); Patch(f, 26, -7, 11, 7, Steel, 5); Patch(f, -30, -8, 9, 6, Red, 0);
            // Portón abierto, con luz roja dentro
            f.Box(-8, -1.6f, 19, 23, Dark, 2, 2).Box(-8, -1.6f, 15.6f, 19.6f, Night, 1.4f, 3).Ell(-8, 6, 1.8f, 1.4f, GlowR).Bar(-15, -12, -1, -12, 0.9f, Hazard, 0.9f).Bar(-15, 6, -15, -8, 0.5f, Steel, 0.5f, false);
            f.Box(-21.6f, -1.6f, 6, 23, ArmyD, 1, 1.6f).Line(-21.6f, 5, -21.6f, 1, Hazard, 2);
            // Ventanillas con cotillas
            for (int i = 0; i < 3; i++) { float x = 10 + i * 11; f.Ell(x, 5, 4.4f, 4.4f, Steel, 1.4f).Ell(x, 5, 3.3f, 3.3f, i == 1 ? Night : Window, 1.4f, false); }
            f.Ell(21, 3.8f, 2.4f, 2.2f, FurD, 1.4f, false).Dot(20, 4.6f, GlowY, 3).Dot(22.4f, 4.6f, GlowY, 3);
            for (int i = 0; i < 2; i++) { float x = -38 + i * 10; f.Ell(x, 9.6f, 3.4f, 3.4f, Steel, 1.2f).Ell(x, 9.6f, 2.5f, 2.5f, Window, 1.2f, false); }
            // Cabina
            f.Poly(Window, 3, 41, 9, 44, 17.6f, 53, 16, 60, 9.6f, 58, 7.4f).Bar(48, 17.4f, 47.4f, 8.4f, 0.7f, ArmyD, 0.7f).Bar(54, 15.4f, 53, 8, 0.6f, ArmyD, 0.6f);
            f.Ell(51, 10.6f, 2.8f, 2.6f, Fur, 2, false).Bar(52, 10, 55.4f, 9.4f, 1.3f, Fur, 0.7f, false).Ell(50.4f, 12.8f, 3.2f, 1.6f, Navy, 1, false);
            // Morro: nariz de rata, boca y dientes
            f.Ell(68, -0.6f, 4.4f, 4, Pink, 3); SharkMouth(f, 54, -6, 0.98f);
            // Escarapela de queso
            f.Ell(-57, 9, 5.4f, 5.4f, White, 1, false).Poly(Cheese, 1, -61, 7, -53, 7, -54, 12).Dot(-56.4f, 8.4f, CheeseD, 1, 2);
            // Ala (de canto, por delante) con dos motores
            f.Poly(Tan, 3, -14, 20, 34, 21, 40, 18.6f, 34, 16.6f, -14, 17.6f).Box(30, 18.9f, 3, 4, Red, 1, 2, false).Bar(-10, 18.8f, 26, 19, 0.3f, TanD, 0.3f, false);
            f.Poly(Olive, 5, -4, 27, 26, 28, 33, 25, 33, 15, 26, 12, -4, 16).Box(27, 20, 2, 15.4f, Hazard, 0.6f, 4, false).Ell(34.4f, 20, 3.6f, 5, Steel, 3);
            for (int i = 0; i < 4; i++) f.Bar(4 + i * 4.4f, 25, 3 + i * 4.4f, 22, 0.7f, Dark, 0.7f, false);
            f.Bar(-3, 17, -11, 15, 1.4f, Rust, 1.1f);
            // Antena y banderín
            f.Bar(6, 19, 3, 31, 0.6f, Gun, 0.4f);
            return f;
        }

        private static void Patch(F f, float x, float y, float w, float h, M m, float deg)
        {
            f.At(x, y, deg); f.Box(0, 0, w, h, m, 0.5f, 1);
            for (int i = 0; i < 4; i++) f.Dot((i % 2 == 0 ? -1 : 1) * (w * 0.5f - 1.3f), (i < 2 ? -1 : 1) * (h * 0.5f - 1.3f), White, 3);
            f.At();
        }

        // ------------------------------------------------------------------
        //  LO QUE CAE
        // ------------------------------------------------------------------
        private static F Bomb(M skin, M band, int face)
        {
            var f = new F(36); f.At();
            f.Poly(Gun, 1, -9, 2, -16, 7, -13, 7, -6, 3).Poly(Gun, 1, -9, -2, -16, -7, -13, -7, -6, -3).Box(-14, 0, 2.4f, 12, Steel, 0.6f, 1.2f).Bar(-15, 0, -8, 0, 1.4f, Gun);
            f.Poly(skin, 5, -10, 2.6f, -4, 5.4f, 5, 5.6f, 11, 3.6f, 14.4f, 0, 11, -3.6f, 5, -5.6f, -4, -5.4f, -10, -2.6f);
            f.Box(-3.4f, 0, 2, 11, band, 0.4f, 3, false).Ell(14.6f, 0, 1.3f, 1.3f, Brass).Bar(-2, 5.8f, 2, 5.8f, 0.6f, Dark);
            if (face == 1)   // cara de mala leche
            {
                f.Ell(4, 1.4f, 1.7f, 1.6f, White, 0.6f, false).Ell(8.4f, 1.2f, 1.5f, 1.4f, White, 0.6f, false).Dot(4.6f, 1, Dark, 0).Dot(8.8f, 0.8f, Dark, 0);
                f.Bar(2.4f, 3.8f, 5.6f, 2.6f, 0.4f, Dark, 0.4f, false).Bar(7.4f, 2.4f, 10, 3, 0.4f, Dark, 0.4f, false).Bar(3.6f, -2.4f, 9, -2, 0.7f, Dark, 0.7f, false);
                for (int i = 0; i < 3; i++) f.Dot(4.4f + i * 1.8f, -2.2f, White, 4);
            }
            else if (face == 2) f.Poly(Hazard, 0.6f, 1.4f, -2.6f, 7.4f, -2.6f, 4.4f, 2.8f).Dot(4.4f, -0.4f, Dark, 0, 2);
            return f;
        }
        public static F AirBombBig() => Bomb(Steel, Red, 1);
        public static F NapalmBig() { var f = Bomb(DarkRed, Hazard, 2); f.At(-12, 6, 78, 0.62f); f.Fire(0, 0, 12, 13); return f; }

        /// <summary>Contenedor del racimo: se le ven las bombitas dentro.</summary>
        public static F ClusterBig()
        {
            var f = new F(38); f.At();
            f.Ell(0, 0, 11, 11, Olive, 6).Box(0, 0, 21, 3.4f, Hazard, 0.6f, 3, false).Box(0, 11, 6, 4, Steel, 1, 1.6f).Ring(3.4f, 13, 3, 1.1f, Brass);
            for (int i = 0; i < 3; i++) { f.Ell(-6 + i * 6, -5.6f, 2.5f, 2.5f, Dark, 1.4f).Dot(-6.8f + i * 6, -4.8f, Red, 3, 1); }
            f.Bar(-6, 7, -2, 9, 0.6f, WhiteS, 0.4f, false);
            return f;
        }
        public static F BombletBig()
        {
            var f = new F(20); f.At();
            f.Ell(0, -0.6f, 5.6f, 5.6f, Gun, 4).Box(0, -0.6f, 11, 1.8f, Red, 0.4f, 2, false).Box(0, 5.4f, 3, 2, Steel, 0.5f).Bar(-1.6f, 7.2f, 1.6f, 7.2f, 0.6f, Brass);
            return f;
        }
        /// <summary>La granada gorda del helicóptero.</summary>
        public static F HeliGrenBig()
        {
            var f = new F(38); f.At();
            f.Ell(0, -2, 9, 10, Olive, 6);
            for (int i = 0; i < 3; i++) f.Bar(-8 + i * 0.6f, 2 - i * 4.4f, 8 - i * 0.6f, 2 - i * 4.4f, 0.4f, ArmyD, 0.4f, false);
            f.Bar(-3.4f, 6.4f, -3.4f, -10.6f, 0.4f, ArmyD, 0.4f, false).Bar(3.4f, 6.4f, 3.4f, -10.6f, 0.4f, ArmyD, 0.4f, false).Box(0, -2, 17.6f, 3, Red, 0.6f, 3, false);
            f.Box(0, 9, 7, 4.4f, Steel, 1, 2).Bar(3, 11, 9.6f, 2, 1.2f, Steel, 1).Ring(-6, 11.4f, 3.4f, 1.3f, Brass).Ell(0, -2, 2.6f, 2.4f, Bone, 1).Dot(-0.9f, -1.8f, Dark, 0).Dot(0.9f, -1.8f, Dark, 0);
            return f;
        }
    }
}
