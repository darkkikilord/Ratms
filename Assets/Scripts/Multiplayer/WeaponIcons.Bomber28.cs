using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.28 — EL BOMBARDERO (antes, un biplano): cuatro motores, una tripulación entera de ratas asomada a los
    ///  cristales, las marcas de lo que lleva hecho en el morro y la panza que se abre con las bombas colgando.
    ///  Mira a la DERECHA. Lo usan el ataque aéreo, el napalm, la MOAB y las minas.
    /// </summary>
    public static partial class WeaponIcons
    {
        private static readonly M Belly = new M(150, 150, 134, 0.97f);
        private static readonly M OliveFar = new M(74, 82, 54);
        private static readonly M Blood = new M(158, 16, 22, 0.9f);
        private static readonly M Glazed = new M(M.C(38, 66, 92), M.C(62, 104, 134), M.C(104, 156, 182), M.C(160, 206, 218), M.C(236, 250, 250), false, 0.9f);
        private static readonly M Cabin = new M(M.C(16, 18, 28), M.C(24, 28, 42), M.C(34, 42, 60), M.C(48, 60, 82), M.C(90, 110, 130), false);

        /// <summary>Dónde van las hélices (unidades de dibujo desde el centro): la del ala de detrás y las dos de delante.</summary>
        public static readonly float[] BomberProps = { 33f, 27f, 49f, -4f, 38f, -18.4f };

        /// <summary>Cabeza de rata con casco de vuelo, mirando a la derecha.</summary>
        private static void Crew(F f, float x, float y, float s, float deg, M cap, bool goggles, bool cigar)
        {
            f.At(x, y, deg, s);
            f.Bar(-1, -4, 0, -3, 4, DWood, 4).Ell(0, 0, 6.4f, 5.8f, Fur, 4).Bar(4, -1.4f, 10.6f, -2.8f, 3, Fur, 1.4f).Ell(11.8f, -2.7f, 1.6f, 1.5f, Pink);
            f.Ell(-1.4f, 2.6f, 6.4f, 4.6f, cap, 3).Ell(-4.6f, 5.6f, 3.4f, 3.7f, Skin, 1.6f).Bar(-5.4f, 1, -4, -5, 1.6f, cap);
            if (goggles)   // máscara de gas
                f.Bar(-5, 2, 4, 1, 0.8f, Dark).Poly(Rubber, 2.4f, 0.6f, 4.8f, 6, 3.6f, 11.6f, -0.4f, 11.4f, -5.2f, 4.6f, -6, 0, -3).Ell(4, 1.2f, 2.5f, 2.4f, Gun, 0.8f).Ell(4.1f, 1.2f, 1.7f, 1.6f, GlowR, 1.4f, false).Bar(11, -3.6f, 13.6f, -5.4f, 2.5f, Gun, 2.5f).Bar(13.8f, -4, 12.6f, -7, 0.35f, Dark, 0.35f, false);
            else f.Ell(4.4f, 0.8f, 1.5f, 1.4f, Dark, 1).Dot(4.9f, 1.2f, Bone, 3, 1).Bar(1.6f, 3.2f, 6.4f, 1.9f, 0.6f, Dark, 0.4f, false).Poly(Bone, 0.5f, 8, -4.4f, 9.6f, -4.6f, 9.2f, -7, 8.2f, -6.8f);
            if (cigar) f.Bar(7.4f, -4.6f, 14, -7, 1.1f, DWood).Ell(14.6f, -7.2f, 1.2f, 1.2f, GlowR);
            f.At();
        }

        /// <summary>Motor de estrella con su capó, visto de lado. (x, y) es el centro del morro.</summary>
        private static void Radial(F f, float x, float y, float s, M skin, M ring)
        {
            f.At(x, y, 0, s);
            f.Poly(skin, 5, -34, 0.6f, -26, 5, -10, 7.4f, -9, -7.4f, -24, -6, -33, -1.6f);
            f.Tube(-12, -1, 0, 8, skin, 7.2f).Tube(-3, 0, 0, 7.6f, ring, 7).Bar(-12.4f, 7.4f, -12.4f, -7.4f, 0.5f, Dark, 0.5f, false);
            for (int i = 0; i < 4; i++) f.Bar(-10.6f, 5.2f - i * 3.4f, -7, 5.2f - i * 3.4f, 0.7f, Dark, 0.7f, false);
            // Escape requemado y churretón de aceite
            f.Bar(-13, -4.6f, -20, -6.4f, 1.7f, Rust, 1.4f).Ell(-21, -6.6f, 1.2f, 1.5f, Dark, 1).Bar(-15, 2.4f, -29, 0.8f, 0.9f, Dark, 0.3f, false);
            f.Ell(1.4f, 0, 2.6f, 3.4f, Steel, 2.4f);
            f.At();
        }

        /// <summary>El bombardero (unos 186×84). <paramref name="open"/>: con la bodega abierta y las bombas colgando.</summary>
        public static F Bomber(bool open)
        {
            var f = new F(196); f.At();

            // ---- ALA DE DETRÁS, por encima del lomo ----
            f.Poly(OliveWF, 3, -8, 8, 28, 8, 16, 33, 10, 35, 0, 35, -4, 31);
            Radial(f, 32, 27, 0.72f, OliveWF, DarkRed);

            // ---- COLA ----
            f.Poly(OliveWF, 2, -84, 6, -66, 6, -72, 13, -86, 13);
            f.Poly(OliveW, 3.4f, -56, 9, -68, 22, -75, 34, -82, 37, -89, 35, -91, 22, -88, 6);
            f.Poly(RedW, 2.6f, -73.4f, 32, -82, 37, -89, 35, -90, 28.6f, -76, 27.6f).Bar(-80.4f, 34, -81.6f, 8, 0.45f, ArmyD, 0.45f, false);
            SkullR(f, -78, 23, 0.85f, -4);

            // ---- FUSELAJE ----
            f.Poly(OliveW, 12, -92, 7, -70, 10, -30, 14.6f, 30, 15, 58, 13.6f, 76, 9.6f, 84, 3, 84, -4, 76, -11, 50, -15, -14, -15, -52, -8.6f, -92, 0);
            f.Poly(Belly, 6, -90, 0.4f, -52, -8.6f, -14, -15, 50, -15, 76, -11, 83, -5, 70, -4.6f, 50, -8.6f, -10, -8.4f, -50, -3.4f);
            for (int i = 0; i < 11; i++) { float x = -76 + i * 14.4f, up = x < -30 ? 9.6f + (x + 70) * 0.11f : 14, dn = x < -14 ? -3.4f - (x + 76) * 0.17f : -13.6f; f.Bar(x, up, x, dn, 0.32f, ArmyD, 0.32f, false); }
            f.Bar(-86, 4.6f, 74, 6.4f, 0.3f, ArmyD, 0.3f, false);
            for (int i = 0; i < 24; i++) f.Dot(-68 + i * 5.6f, 7.4f, ArmyD, 1, 1);

            // Chapas, tirita y agujeros de bala
            Patch(f, -44, 5, 13, 8, Rust, -5); Patch(f, 34, -9.6f, 11, 6.4f, RedW, 3);
            Patch(f, -61, 3, 10, 6, Steel, 12);
            foreach (var (x, y) in new[] { (-53f, 7.6f), (-50f, 3f), (-34f, 10.4f), (69f, -2f), (-68f, 5.6f) }) f.Ell(x, y, 1.5f, 1.3f, Steel, 1, false).Ell(x, y, 0.95f, 0.85f, Dark, 1, false);

            // ---- PINTURA DEL MORRO: una rayita por cada rata (el nombre va al final, sobre la mugre) ----
            for (int r = 0; r < 2; r++) for (int i = 0; i < 6; i++) { float x = 26 + i * 3.2f, y = 11.4f - r * 4; f.Bar(x, y, x, y - 1.7f, 0.62f, White, 0.62f, false); if (i == 4) f.Bar(x - 11, y - 1.8f, x + 0.4f, y + 0.2f, 0.42f, White, 0.42f, false); }

            // ---- MORRO DE CRISTAL con la bombardera ----
            f.Ell(79, -1.4f, 11.4f, 9.6f, Cabin, 4); Crew(f, 75.6f, -0.2f, 0.64f, -8, DWood, false, false);
            f.Ring(79, -1.4f, 10.8f, 1.5f, Steel, 268, 452).Bar(79, 9, 79, -11.6f, 0.75f, Steel, 0.75f, false).Bar(70, -6.4f, 88, -6.4f, 0.55f, Steel, 0.55f, false).Bar(84.6f, 7, 84.6f, -9.8f, 0.5f, Steel, 0.5f, false);
            f.Bar(81.6f, 5, 87, -0.4f, 0.55f, White, 0.3f, false).Bar(80.6f, 3.6f, 82.6f, 1.4f, 0.4f, White, 0.3f, false);
            f.Tube(86, 97, -4, 1, Gun).Tube(89, 93, -4, 1.5f, Dark);
            // ---- CABINA con piloto y copiloto ----
            f.Poly(Cabin, 3, 34, 13, 38, 25, 53, 25.4f, 63, 12.4f); Crew(f, 40.6f, 18.2f, 0.66f, 4, Navy, true, false); Crew(f, 50, 17.6f, 0.7f, 0, DWood, true, true);
            f.Bar(38, 25, 53, 25.4f, 1.1f, OliveW).Bar(34, 13, 38, 25, 0.9f, OliveW).Bar(53, 25.4f, 63.4f, 12.4f, 0.8f, OliveW).Bar(46.4f, 25, 45.6f, 13, 0.6f, OliveW, 0.6f, false).Bar(33, 13, 64, 12.2f, 0.9f, OliveW);
            f.Bar(56, 20.4f, 59.4f, 16, 0.5f, White, 0.3f, false);

            // ---- TORRETA DE ARRIBA ----
            f.At(-26, 17, 17).Tube(4, 23, 3.4f, 1, Gun).Tube(4, 23, 0.4f, 1, Gun).Tube(17, 20, 3.4f, 1.5f, Dark).Tube(17, 20, 0.4f, 1.5f, Dark).At().Poly(Cabin, 3, -35, 14.4f, -33.6f, 21, -30, 25, -26, 26.2f, -22, 25, -18.4f, 21, -17, 14.4f); Crew(f, -28, 19.4f, 0.6f, 6, OliveW, false, false);
            f.Ring(-26, 17, 8.8f, 1.1f, Steel, 0, 180).Bar(-26, 26, -26, 15, 0.5f, Steel, 0.5f, false).Bar(-31.4f, 23, -29, 24.6f, 0.6f, White, 0.4f, false).Box(-26, 14.4f, 20, 3, ArmyD, 1, 1.4f);

            // ---- ARTILLERA DE COLA ----
            f.Tube(-103 + 5, -88, 3.4f, 0.9f, Gun).Ell(-89, 3.6f, 6, 6, Cabin, 2).Ell(-88, 3.2f, 3.2f, 3, Fur, 2, false).Ell(-86, 6, 1.6f, 1.7f, Skin, 1, false).Dot(-90, 4, Dark, 0, 2).Ring(-89, 3.6f, 5.8f, 1, Steel, 90, 270);

            // ---- BOLA DE ABAJO ----
            f.Tube(-47, -37, -14.4f, 0.9f, Gun).Ell(-51, -11, 6, 5.8f, Steel, 4).Ell(-48.8f, -12, 3.4f, 3.2f, Cabin, 1.6f).Dot(-49.6f, -11.4f, GlowR, 3, 1).Dot(-47.6f, -11.4f, GlowR, 3, 1);

            // ---- BODEGA ----
            if (open)
            {
                f.Box(-22, -10.4f, 31, 8.4f, Night, 1, 2);
                for (int i = 0; i < 4; i++) { float x = -33.4f + i * 7.6f; f.Bar(x, -7, x, -10, 0.6f, Steel, 0.6f, false).Ell(x, -14, 3, 5.4f, i % 2 == 0 ? OliveW : Rust, 3).Box(x, -8.6f, 5, 1.8f, Dark, 0.4f, 1).Bar(x - 2.2f, -12.6f, x + 2.2f, -12.6f, 0.7f, HazW, 0.7f, false); }
                f.Poly(Belly, 1.4f, -38, -15, -7, -16, -5, -23, -40, -22).Bar(-37.6f, -20.2f, -7, -21, 0.5f, HazW, 0.5f, false);
                f.Bar(-14, -16.6f, -13.6f, -20, 0.9f, Blood, 0.6f, false).Bar(-29, -16, -29, -18.4f, 0.7f, Blood, 0.5f, false);
            }
            else f.Bar(-38, -8.4f, -7, -11.4f, 0.4f, Dark, 0.4f, false).Bar(-38, -7, -38, -11.4f, 0.4f, Dark, 0.4f, false).Bar(-22.6f, -8, -22.6f, -13.4f, 0.4f, Dark, 0.4f, false);

            // ---- ALA DE DELANTE con sus dos motores ----
            Radial(f, 48, -4, 0.84f, OliveW, RedW);
            f.Poly(OliveW, 4, -17, 3, 26, 4.4f, 34, 0.4f, 27, -23, 22, -28.6f, 8, -29.6f, 0, -26);
            f.Poly(RedW, 2, 25.4f, -24.8f, 22, -28.6f, 8, -29.6f, 0, -26, -0.6f, -24.6f).Bar(-11, 1, 4, -26, 0.45f, ArmyD, 0.45f, false).Bar(27, 1.4f, 21.6f, -23, 0.3f, ArmyD, 0.3f, false);
            f.Bar(-11, -5, 30, -4.4f, 0.3f, ArmyD, 0.3f, false);
            // Escarapela con mordisco
            f.Ell(7, -12.6f, 6.4f, 5.6f, White, 1, false).Ell(7, -12.6f, 4.4f, 3.8f, RedW, 1, false).Ell(7, -12.6f, 2, 1.8f, HazW, 1, false).Ell(1.6f, -8.6f, 2, 1.8f, OliveW, 1, false).Ell(3.8f, -7.4f, 1.6f, 1.5f, OliveW, 1, false);
            Patch(f, 12, -0.6f, 9, 5, Steel, -3);
            Radial(f, 37, -18.4f, 1, OliveW, RedW);
            f.Ell(9, -29.4f, 1.6f, 1.3f, GlowR);

            // ---- CABLE DE LA ANTENA, con la colada ----
            f.Bar(30, 14, 29, 25, 0.7f, Gun, 0.4f);
            f.Line(29, 25, 0, 25.6f, Dark, 0).Line(0, 25.6f, -38, 28.6f, Dark, 0).Line(-38, 28.6f, -80, 36, Dark, 0);
            f.Weather(4, 1.15f, 1, 0.85f);
            f.Stencil("MALA LECHE", 53, 1.6f, 3.8f, InkW, 0.9f, 0.13f, 0.3f).Stencil("F-31", -34, 4, 3.2f, InkK, 0.7f);
            f.Blooded(73, -8, 4, 3, 0.95f).Blooded(23, -12, 3.6f, 9, 0.85f).Blooded(-22, -19, 3, 17, 0.8f);   // una paloma que no se apartó, y otras cosas
            return f;
        }

        /// <summary>Hélice de tres palas girando, casi de canto (0-2), con su borrón.</summary>
        public static F BomberProp(int frame)
        {
            var f = new F(48); f.At(); float a = frame == 0 ? 19 : frame == 1 ? 14 : 8, b = frame == 0 ? 9 : frame == 1 ? 17 : 19;
            f.Bar(0, 0, -1, a, 1.5f, Dark, 1).Bar(-1, a, -1, a - 3, 1, HazW, 1, false).Bar(0, 0, 1, -b, 1.5f, Dark, 1).Bar(1, -b, 1, -b + 3, 1, HazW, 1, false).Ell(1.6f, 0, 3, 3.2f, Steel, 2.4f);
            return f.Weather(2, 0.8f, 0.3f, 0);
        }
    }
}
