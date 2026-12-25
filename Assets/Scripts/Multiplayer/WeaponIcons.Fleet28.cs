using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.28 — CADA CARGA CON SU APARATO: el reactor negro de la MOAB, el fumigador chamuscado del napalm, el
    ///  helicóptero gordo de dos rotores (granada) y el de ataque (metralleta). (La MOAB está en WeaponIcons.Moabs28.cs.)
    ///  Todos miran a la DERECHA. (El bombardero de bombas y minas está en WeaponIcons.Bomber28.cs.)
    /// </summary>
    public static partial class WeaponIcons
    {
        private static readonly M Jetb = new M(M.C(12, 12, 22), M.C(24, 25, 40), M.C(42, 44, 62), M.C(74, 80, 106), M.C(168, 184, 214), false, 0.9f);
        private static readonly M JetFar = new M(M.C(10, 10, 18), M.C(17, 18, 30), M.C(28, 30, 44), M.C(44, 48, 66), M.C(80, 88, 110), false);
        private static readonly M Flame28 = new M(222, 96, 34, 0.97f);
        private static readonly M Soot = new M(48, 42, 44).Tex(3);
        private static readonly M Sandy = new M(178, 150, 100, 0.97f);
        private static readonly M SandyD = new M(128, 102, 66, 0.98f);
        private static readonly M Wasp = new M(70, 76, 88, 0.95f, 1.1f);
        private static readonly M WaspD = new M(46, 50, 60, 0.96f);
        private static readonly M JetCore = new M(M.C(90, 130, 255), M.C(130, 170, 255), M.C(180, 210, 255), M.C(226, 240, 255), M.C(255, 255, 255), true);

        // ------------------------------------------------------------------
        //  EL REACTOR DE LA MOAB
        // ------------------------------------------------------------------
        /// <summary>Un cuchillo negro de casi 190 de largo. La MOAB que lleva colgada va aparte.</summary>
        public static F Jet()
        {
            var f = new F(200); f.At();
            // Deriva y ala de detrás
            f.Poly(JetFar, 2, -80, 6, -46, 6, -66, 30, -80, 30).Poly(JetFar, 2, -78, 5, -16, 7, -52, 13, -76, 13);
            // Cuerpo
            f.Poly(Jetb, 6, -90, 4, -60, 8.4f, -10, 10, 30, 10.6f, 48, 10, 68, 5, 97, -1.4f, 70, -5, 30, -7.6f, -40, -7.6f, -90, -3);
            f.Poly(JetFar, 2, -40, -7.6f, 30, -7.6f, 70, -5, 97, -1.4f, 60, -1.6f, 0, -2.6f, -40, -2.6f);
            f.Bar(-20, 6.4f, 36, 7, 0.35f, JetFar, 0.35f, false).Bar(24, 10, 22, -2, 0.35f, JetFar, 0.35f, false).Bar(-4, 9.6f, -5, -2, 0.35f, JetFar, 0.35f, false).Bar(66, 4.6f, 65, -4, 0.35f, JetFar, 0.35f, false);
            f.Bar(-34, 5, 62, 4.4f, 0.5f, RedW, 0.4f, false);
            f.Bar(76, 1.4f, 97, -1.4f, 1, Steel, 0.4f, false).Tube(96, 99.6f, -1.4f, 0.4f, Steel, 0.2f);
            // Cabina: la piloto, con los mofletes atrás por la velocidad
            f.Poly(Cabin, 2, 34, 9.6f, 39, 17.4f, 48, 18.4f, 60, 8);
            Crew(f, 46, 11.8f, 0.78f, 0, JetFar, true, false);
            f.Bar(34, 9.6f, 39, 17.4f, 0.9f, Jetb).Bar(39, 17.4f, 48, 18.4f, 0.8f, Jetb).Bar(48, 18.4f, 60.4f, 8, 0.7f, Jetb).Bar(33, 9.2f, 61, 7.8f, 0.8f, Jetb).Bar(52, 14, 56, 10.4f, 0.4f, White, 0.3f, false);
            // Rayitas: una por cada boquete
            for (int i = 0; i < 5; i++) f.Poly(HazW, 0.6f, 4 + i * 5, 7.6f, 7.4f + i * 5, 7.6f, 5.7f + i * 5, 4.4f);
            // Ala delta de delante
            f.Poly(Jetb, 3, -4, -1, -78, -2, -90, -15, -84, -19, -62, -19.6f).Poly(RedW, 1.2f, -90, -15, -84, -19, -62, -19.6f, -58, -17, -82, -15.6f);
            f.Bar(-24, -4.6f, -72, -5.4f, 0.35f, JetFar, 0.35f, false);
            // Motorazo, con su cono
            f.Poly(Steel, 3, -28, 5.6f, -13, -2.4f, -28, -10.4f).Poly(Jetb, 7, -82, 4, -70, 6.6f, -36, 6.4f, -26, 4.6f, -26, -9.4f, -36, -11.4f, -70, -11.4f, -82, -8.6f);
            f.Tube(-29, -25, -2.4f, 7.6f, Steel, 7).Tube(-90, -81, -2.4f, 5.4f, Rust, 6.6f).Bar(-88, 2, -88, -6.8f, 0.4f, Dark, 0.4f, false).Bar(-84.6f, 3, -84.6f, -7.8f, 0.4f, Dark, 0.4f, false);
            f.Bar(-46, 6, -46, -11, 0.35f, JetFar, 0.35f, false).Bar(-62, 6, -62, -11, 0.35f, JetFar, 0.35f, false).Bar(-54, 6.2f, -51, -11, 1.4f, HazW, 1.4f, false);
            for (int i = 0; i < 3; i++) f.Bar(-42 + i * 3, 2, -40 + i * 3, -2, 0.6f, Dark, 0.6f, false);
            // Deriva de delante: calavera y tibias
            f.Poly(Jetb, 2.4f, -82, 5, -44, 6, -62, 31, -80, 33).Poly(RedW, 1.4f, -80.4f, 26.6f, -58.6f, 26, -62, 31, -80, 33);
            SkullR(f, -70, 20.6f, 1.05f, 0);
            f.Weather(9, 1, 0.45f, 0.8f); return f.Stencil("ULTIMA VOLUNTAD", 14, 1.8f, 3, InkW, 0.8f, 0.12f, 0.25f).Blooded(86, 0, 3.4f, 6, 0.85f);
        }

        /// <summary>La llamarada del reactor (0-2). La boca está en el borde derecho del dibujo.</summary>
        public static F JetFlame(int frame)
        {
            var f = new F(72); f.At(); float l = frame == 0 ? 58 : frame == 1 ? 48 : 64, h = frame == 1 ? 6.4f : 5.6f;
            f.Poly(F.FireOuter, h, 30, h, 16, h + 1.4f, 30 - l * 0.6f, h * 0.5f, 30 - l, 0, 30 - l * 0.6f, -h * 0.5f, 16, -h - 1.4f, 30, -h);
            f.Poly(F.FireMid, h * 0.7f, 30, h * 0.7f, 16, h * 0.8f, 30 - l * 0.72f, 0, 16, -h * 0.8f, 30, -h * 0.7f);
            f.Poly(JetCore, h * 0.4f, 30, h * 0.5f, 18, h * 0.4f, 30 - l * 0.44f, 0, 18, -h * 0.4f, 30, -h * 0.5f);
            for (int i = 0; i < 3; i++) f.Ell(18 - i * 8.6f, 0, 2.6f - i * 0.5f, 2 - i * 0.4f, JetCore, 1, false);
            return f;
        }

        /// <summary>El paracaídas de frenado de la MOAB: tiras rojas y crema. La boca mira a la DERECHA; las cuerdas acaban en (30, 0).</summary>
        public static F Drogue()
        {
            var f = new F(72); f.At();
            for (int i = -2; i <= 2; i++) f.Bar(-6, i * 8.6f, 31, 0, 0.35f, Rope, 0.35f);
            for (int i = 0; i < 5; i++)
            {
                float a = -21 + i * 8.4f, b = a + 8.4f; float A(float v) => -28 + v * v * 0.026f;
                f.Poly(i % 2 == 0 ? RedW : OldBone, 3, -5, a, A(a), a * 0.8f, A((a + b) * 0.5f), (a + b) * 0.4f, A(b), b * 0.8f, -5, b, -3, (a + b) * 0.5f);
            }
            f.Weather(5, 1.1f, 0.4f, 0); return f.Blooded(-20, 8, 3.4f, 8, 0.7f);
        }

        // ------------------------------------------------------------------
        //  EL FUMIGADOR DEL NAPALM
        // ------------------------------------------------------------------
        /// <summary>Una avioneta de fumigar chamuscada (unos 128×60), con dos bidones que gotean fuego.</summary>
        public static F Burner(bool empty)
        {
            var f = new F(140); f.At();
            // Cola a medio quemar
            f.Poly(RustOr, 2.4f, -44, 5, -54, 22, -63, 24, -61, 12, -64, 10, -60, 2).Poly(Soot, 1.4f, -55, 16, -54, 22, -63, 24, -61, 17).Box(-52, 4, 20, 3.2f, Soot, 1.4f, 1.6f);
            // Ala de detrás
            f.Poly(Soot, 2, 0, 8, 22, 8, 12, 19, -2, 19);
            // Cuerpo
            f.Poly(RustOr, 7, -62, 3, -34, 8, -8, 12, 26, 12, 40, 9, 42, -7, 30, -11, -8, -10, -40, -4, -62, -1);
            f.Poly(Soot, 3, -62, 3, -34, 8, -24, 9.6f, -30, 4, -22, 1.6f, -30, -2, -24, -7, -40, -4, -62, -1);
            // Llamas pintadas, saliendo del motor
            f.Poly(HazW, 1, 27, 8, 12, 7.4f, 20, 4.4f, 0, 3, 17, 0.4f, 4, -3, 20, -4, 12, -8, 27, -8);
            f.Poly(RedW, 0.8f, 27, 5, 19, 4, 24, 1.6f, 14, 0.6f, 24, -2, 18, -5, 27, -5.4f);
            f.Bar(-20, 10, -20, -7, 0.35f, Soot, 0.35f, false).Bar(-6, 12, -6, -10, 0.35f, Rust, 0.35f, false); Patch(f, -14, 1, 8, 6, Steel, -6);
            // Tren fijo
            f.Bar(14, -10, 17, -22, 1.6f, Gun).Ell(17.4f, -23, 5.6f, 5.6f, Dark, 2.2f).Ell(17.4f, -23, 2.4f, 2.4f, Steel, 1.4f).Poly(RustOr, 2, 10, -14, 22, -14, 24, -20, 12, -20).Bar(-56, -1, -58, -6, 0.9f, Gun).Ell(-58, -7, 2, 2, Dark);
            // Motor de estrella al aire
            f.Tube(36, 47, 1, 11, Gun, 10);
            for (int i = 0; i < 4; i++) f.Box(41, 9 - i * 5.4f, 8, 3.6f, Steel, 0.8f, 1.6f).Bar(38.6f, 9 - i * 5.4f, 43.4f, 9 - i * 5.4f, 0.4f, Dark, 0.4f, false);
            f.Ell(48.6f, 1, 3.4f, 4.4f, RedW, 3).Bar(33, -8, 22, -10.4f, 1.6f, Rust, 1.3f).Ell(21, -10.6f, 1.2f, 1.5f, Dark);
            // Cabina abierta: la pirómana, con careta de soldar levantada y puro
            f.Ell(-2, 12, 11, 3, Dark, 1.6f); Crew(f, -4, 18, 0.98f, 0, Soot, true, false);
            f.At(-3, 24.6f, 24).Box(0, 0, 10, 6.4f, Gun, 1.4f, 2).Box(1, -0.4f, 6, 2.2f, Dark, 0.5f, 1, false).At();
            f.Poly(Glazed, 1, 6, 11, 8, 18, 14, 11.4f).Bar(8, 18, 14, 11.4f, 0.6f, Steel, 0.6f);
            // Ala de delante, con barra de fumigar
            f.Poly(RustOr, 3, -10, -2, 24, -1.4f, 20, -10, 12, -14.6f, -8, -14.6f, -14, -11).Poly(Soot, 1.6f, 12, -14.6f, -8, -14.6f, -14, -11, -12.6f, -7, -4, -10, 2, -8, 8, -11, 16, -9.6f).Bar(-8, -4.6f, 20, -4, 0.35f, Rust, 0.35f, false);
            // Bidones
            if (!empty)
                for (int i = 0; i < 2; i++)
                {
                    float x = -17 + i * 21;
                    f.Bar(x, -13, x, -17, 0.9f, Gun).Bar(x - 7, -20, x + 7, -20, 4.6f, RedW, 4.6f).Box(x - 4, -20, 1.6f, 9.4f, Dark, 0.4f, 1.4f).Box(x + 4, -20, 1.6f, 9.4f, Dark, 0.4f, 1.4f).Poly(HazW, 0.6f, x - 2.6f, -22, x + 2.6f, -22, x, -17.6f);
                    f.Fire(x + 10.6f, -21, 3.6f, 6, -3);
                }
            else for (int i = 0; i < 2; i++) f.Bar(-17 + i * 21, -13, -17 + i * 21, -17.6f, 0.9f, Gun).Fire(-17 + i * 21, -19, 4, 6, -3);
            f.Weather(13, 1.2f, 1.1f, 1.1f); return f.Stencil("BARBACOA", -36, 2.4f, 3.4f, InkW, 0.8f, 0.13f, 0.35f);
        }
        /// <summary>Dónde va la hélice del fumigador.</summary>
        public static readonly float[] BurnerProp = { 51f, 1f };

        // ------------------------------------------------------------------
        //  LOS DOS HELICÓPTEROS
        // ------------------------------------------------------------------
        /// <summary>LA GORDA (granada): dos rotores, panza de autobús y la granadera asomada a la puerta.</summary>
        public static F HeliFat() { var f = new F(130); f.At(); FatShape(f); f.Weather(6, 1.15f, 1.1f, 1); return f.Stencil("CARNE FRESCA", -36, -2, 2.9f, InkW, 0.85f, 0.13f, 0.3f).Stencil("SIN DEVOLUCION", 38, -6, 2.3f, InkK, 0.8f, 0.13f, 0.2f).Blooded(-21, 6.4f, 3.4f, 4, 0.95f).Blooded(9, -13, 4, 12, 0.9f); }
        private static void FatShape(F f)
        {
            // Ruedas
            foreach (float x in new[] { -34f, 30f }) f.Bar(x, -13, x + 1, -20, 1.6f, Gun).Ell(x + 1, -21, 5, 5, Dark, 2).Ell(x + 1, -21, 2.2f, 2.2f, Steel, 1.4f);
            // Lomo con las dos torres
            f.Bar(-37, 28, -37, 34, 2, Gun).Bar(34, 18, 34, 25, 2, Gun);
            f.Poly(SandW, 9, -56, -4, -55, 10, -49, 18, -46, 29, -28, 30, -23, 17, 20, 15, 26, 20, 41, 20, 47, 13, 57, 3, 56, -8, 44, -14, -42, -14.6f);
            f.Poly(SandyD, 4, -55.6f, -5, -20, -7, 30, -6.6f, 57, -3, 55, -9, 44, -14, -42, -14.6f);
            f.Poly(RedW, 1, -56, -2.6f, 57, 0.6f, 57, -2, -56, -5.4f);
            f.Poly(RedW, 2, -46.4f, 27, -46, 29, -28, 30, -27, 25.6f, -46.8f, 24);
            for (int i = 0; i < 6; i++) f.Bar(-46 + i * 15, 14, -46 + i * 15, -13, 0.35f, SandyD, 0.35f, false);
            for (int i = 0; i < 3; i++) f.Bar(-43 + i * 4, 21, -42 + i * 4, 17, 0.7f, Dark, 0.7f, false);
            f.Bar(-26, 21, -17, 19.4f, 2.2f, Rust, 1.8f).Ell(-16, 19.2f, 1.2f, 1.9f, Dark);
            Patch(f, -48, 5, 9, 7, Rust, 5); Patch(f, 20, -9, 9, 6, Steel, -4); Patch(f, -30, -9.6f, 9, 4, Rust, -6);
            // Ojos de buey (lo de dentro, mejor no mirarlo)
            foreach (float x in new[] { -33f, -20f }) f.Ell(x, 6, 5, 5, Steel, 1.4f).Ell(x, 6, 3.9f, 3.9f, Cabin, 1.4f, false);
            // Puerta con la granadera y su caja
            f.Box(3, 0, 22, 23, Dark, 2, 2).Box(3, 0, 19, 20, Night, 1.4f, 3).Ell(3, 8.6f, 1.6f, 1.2f, GlowR);
            Crew(f, 0, 3, 0.94f, 0, OliveW, false, false);
            f.Ell(14.6f, -1, 3.8f, 4.2f, Green, 3).Box(14.6f, 4, 2.6f, 2, Steel, 0.4f, 1).Ring(17.4f, 5, 1.8f, 0.7f, Brass).Bar(4, -5, 12, -3, 2, FurD, 1.7f);
            f.Box(-1, -8.6f, 14, 5, Wood, 0.6f, 1.6f); for (int i = 0; i < 3; i++) f.Ell(-5 + i * 4, -5.6f, 1.9f, 1.8f, Green, 1.4f);
            f.Bar(-8, -12.4f, 14, -12.4f, 1, HazW, 1, false);
            // Cabina
            f.Poly(Cabin, 3, 33, 3, 35, 13.6f, 45, 12.6f, 55, 2.6f).At(); Crew(f, 41, 6.4f, 0.66f, 0, Navy, true, true);
            f.Bar(33, 3, 35, 13.6f, 0.9f, SandyD).Bar(35, 13.6f, 45, 12.6f, 0.9f, SandyD).Bar(45, 12.6f, 55.6f, 2.6f, 0.8f, SandyD).Bar(32, 2.6f, 56, 2.2f, 0.9f, SandyD).Bar(49, 8.6f, 52, 5, 0.4f, White, 0.3f, false);
            // Lanzagranadas debajo
            f.Bar(20, -15, 26, -17, 2.4f, Gun).Tube(22, 32, -17, 2.8f, Dark).Tube(30, 33, -17, 3.4f, HazW);
        }

        /// <summary>LA AVISPA (metralleta): estrecha, dos cabinas en escalón, coheteras y aguijón.</summary>
        public static F HeliWasp() { var f = new F(130); f.At(); WaspShape(f); f.Weather(15, 1.1f, 0.8f, 1); return f.Stencil("SIN TESTIGOS", 20, 1.4f, 2.6f, InkW, 0.85f, 0.13f, 0.25f).Blooded(45, -4, 3, 5, 0.9f).Blooded(27, -16, 2.6f, 9, 0.8f); }
        private static void WaspShape(F f)
        {
            // Cola a rayas, con aguijón
            f.Poly(GreyW, 3, -14, 8, -50, 9, -54, 5, -14, -4);
            for (int i = 0; i < 4; i++) { float x = -24 - i * 7, h = 6 - i * 0.7f; f.Poly(HazW, 1.4f, x, 8.2f, x - 3.6f, 8.3f, x - 3.4f, 7.6f - h * 1.5f + i, x + 0.2f, 7 - h * 1.5f + i * 0.6f); }
            f.Poly(GreyWD, 2, -46, 7, -55, 25, -48, 25, -38, 8).Poly(HazW, 1.2f, -53, 21, -55, 25, -48, 25, -46.4f, 21).Poly(GreyWD, 1.6f, -46, 6, -55, -6, -49, -6, -39, 5).Poly(Steel, 1, -54, 7.6f, -65, 5, -54, 3.6f);
            // Patines
            f.Bar(-10, -11, -14, -19, 1.1f, Gun).Bar(12, -11, 12, -19, 1.1f, Gun).Bar(-20, -20, 18, -20, 1.2f, Steel).Bar(18, -20, 22, -17.4f, 1.2f, Steel);
            // Mástil, motores y cuerpo
            f.Bar(0, 14, 0, 23, 2, Gun).Poly(GreyWD, 4, -20, 7, -15, 17, 8, 17, 13, 9);
            f.Poly(GreyW, 7, -22, 7, -8, 11, 10, 11, 32, 5, 46, 0, 48, -4, 42, -8, 18, -11.6f, -10, -11.6f, -22, -4);
            f.Tube(-23, -12, 12.6f, 3.4f, Rust, 3).Tube(-24, -22.6f, 12.6f, 3.6f, Dark).Ell(6, 13, 3, 3.4f, Dark, 2);
            f.Bar(-10, 9, -12, -10, 0.35f, GreyWD, 0.35f, false).Bar(-18, 0, 40, -2.6f, 0.35f, GreyWD, 0.35f, false).Bar(34, 3, 33, -8, 0.35f, GreyWD, 0.35f, false);
            // Rayas de avispa en el lomo
            f.Poly(HazW, 1.4f, -8, 10, -4, 11, -6, -11, -10, -11).Poly(HazW, 1.4f, 0, 11, 4, 11, 2, -11, -2, -11);
            // Dos cabinas, dos ratas
            f.Poly(Cabin, 2.6f, 6, 9, 9, 18, 17, 18, 23, 8).Poly(Cabin, 2.6f, 22, 6, 24, 13, 31, 12.6f, 41, 2.4f);
            Crew(f, 13, 11.6f, 0.6f, 0, GreyWD, true, false); Crew(f, 28.4f, 6.8f, 0.58f, -6, DarkRed, true, false);
            f.Bar(6, 9, 9, 18, 0.8f, GreyWD).Bar(9, 18, 17, 18, 0.8f, GreyWD).Bar(17, 18, 23.4f, 7.6f, 0.7f, GreyWD).Bar(22, 6, 24, 13, 0.7f, GreyWD).Bar(24, 13, 31, 12.6f, 0.7f, GreyWD).Bar(31, 12.6f, 41.6f, 2, 0.7f, GreyWD).Bar(5, 8, 23, 7, 0.8f, GreyWD).Bar(22, 5.6f, 42, 1.8f, 0.8f, GreyWD);
            f.Bar(18, 15, 20.6f, 10.6f, 0.4f, OldBone, 0.3f, false).Bar(33, 9, 37, 4.8f, 0.4f, OldBone, 0.3f, false);
            // Torreta de visión
            f.Ell(41, -3, 4.2f, 3.8f, GreyWD, 2.4f).Ell(42.8f, -2.4f, 1.9f, 1.8f, Dark, 1).Ell(43, -2.4f, 1.1f, 1, GlowR, 1, false);
            // Ala corta con cohetera y misil
            f.Poly(GreyWD, 2, -10, -1, 12, -1, 9, -6, -8, -6).Bar(-12, -10.4f, 7, -10.4f, 4.4f, OliveW, 4.4f).Tube(8, 12, -10.4f, 4.6f, Dark);
            foreach (var (x, y) in new[] { (11.4f, -8.4f), (11.4f, -12.4f), (9.4f, -10.4f) }) f.Ell(x, y, 1.1f, 1.1f, RedW, 1);
            f.Bar(-14, -4.4f, 8, -4.4f, 1.2f, OldBone, 1.2f).Poly(RedW, 1, 8, -3, 13, -4.4f, 8, -5.8f).Poly(Steel, 0.6f, -15, -2, -11, -4.4f, -15, -6.8f);
            // Ametralladora giratoria bajo el morro, con la cinta colgando
            f.Ell(20, -14, 5, 4.4f, Gun, 3).Bar(20, -11, 20, -9, 2.4f, Gun);
            for (int i = 0; i < 3; i++) f.Tube(23, 34, -15.4f - 1.8f + i * 1.8f, 0.85f, i == 1 ? Steel : Gun);
            f.Box(30, -15.4f, 1.8f, 6.4f, Dark, 0.5f, 1.2f);
            for (int i = 0; i < 6; i++) f.Bar(14 - i * 0.6f, -13 - i * 1.7f, 17 - i * 0.6f, -13.2f - i * 1.7f, 0.65f, Brass, 0.65f);
        }
        // Los mismos, en pequeño y sin menudencias, para los iconos
        private static void FatMini(F f)
        {
            f.Bar(-7, 6, -7, 9, 0.7f, Gun).Bar(6, 4, 6, 7, 0.7f, Gun).Bar(-13, 9, -1, 9, 0.7f, Steel).Bar(0, 7, 12, 7, 0.7f, Steel);
            f.Poly(Sandy, 3, -12, -2, -11, 4, -9, 7, -5, 7, -4, 3.6f, 3, 3.4f, 5, 5, 8, 5, 12, 0, 11.6f, -3, 9, -4.4f, -9, -4.4f);
            f.Box(-1, -0.4f, 5, 5.4f, Night, 0.8f, 1).Ell(-1, 0, 1.6f, 1.6f, Fur).Poly(Window, 1, 6, 0.4f, 6.6f, 3.4f, 8.4f, 3.2f, 10.8f, 0.4f).Bar(-11, -1.6f, -4.4f, -1.8f, 0.5f, Red, 0.5f, false).Ell(-7, -5.4f, 1.7f, 1.7f, Dark).Ell(7, -5.4f, 1.7f, 1.7f, Dark);
        }
        private static void WaspMini(F f)
        {
            f.Bar(1, 5, 1, 8, 0.8f, Gun).Bar(-10, 8.4f, 12, 8.4f, 0.8f, Steel);
            f.Poly(Wasp, 1.4f, -3, 2.6f, -13, 3, -15, 8, -12.4f, 8, -11, 3.4f, -3, -1.6f).Bar(-7, 2.4f, -7, 0.8f, 0.9f, Hazard, 0.9f, false).Bar(-10, 2.8f, -10, 1.8f, 0.8f, Hazard, 0.8f, false);
            f.Poly(Wasp, 3, -5, 2, -1, 5.4f, 4, 5.4f, 10, 1.6f, 12.4f, -1.4f, 9, -4, -3, -4).Poly(Window, 1, 2.6f, 4.6f, 5.6f, 4.8f, 9.4f, 1.2f, 3, 1).Poly(Hazard, 0.6f, -2, 4.6f, 0, 5, -0.6f, -3.6f, -2.6f, -3.6f);
            f.Ell(10.4f, -1.2f, 1.6f, 1.5f, Red).Tube(4, 11, -5.4f, 1, Gun).Bar(-4, -4.6f, 2, -4.6f, 1.4f, Olive);
        }
        /// <summary>El bombardero, para el icono del ataque aéreo.</summary>
        private static void BomberMini(F f)
        {
            f.Poly(Olive, 1.6f, -13, 2, -18.6f, 10, -14.4f, 10, -9, 3).Poly(Red, 0.8f, -17.4f, 7.6f, -18.6f, 10, -14.4f, 10, -13, 7.6f);
            f.Poly(Olive, 4, -18, 2.4f, -9, 4, 11, 4, 17, 1, 17, -2, 10, -4.4f, -6, -4, -18, 0).Ell(15.6f, -0.6f, 2.6f, 2.8f, Window, 1.6f).Poly(Window, 1, 5, 3.6f, 6.4f, 7, 9.4f, 6.8f, 12, 3.2f);
            f.Poly(Cheese, 0.8f, 9, -1, 13, -0.4f, 12, 2.2f).Poly(Olive, 2, -6, 0.6f, 6, 1, 4.6f, -8, -1, -8).Poly(Red, 0.8f, 4.8f, -6.4f, 4.4f, -8.4f, -1, -8.4f, -1.8f, -6.4f);
            f.Bar(1, -3.6f, 8, -3.6f, 2, Olive, 2.2f).Box(8.6f, -3.6f, 1.4f, 4.6f, Red, 0.4f, 1).Bar(10.4f, -9, 10.4f, 1.6f, 0.7f, Dark, 0.7f).Ell(10.6f, -3.6f, 1.2f, 1.3f, Steel);
        }
        /// <summary>Dónde van los rotores: (x, y, escala) de cada uno. El último de la Avispa es el de la cola.</summary>
        public static readonly float[] FatRotors = { -37f, 35f, 0.86f, 34f, 26f, 0.86f }, WaspRotor = { 0f, 24f, 1.02f, -51f, 14f, 0.42f };
    }
}
