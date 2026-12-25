using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.6 — Iconos de las armas grandes (radio del helicóptero, MOAB, gusano) y los
    ///  dibujos que salen en la partida: helicóptero, rotor, bomba, gusano y señal de radiación.
    ///  Todo con la <see cref="IconForge"/>: relieve y contorno como los demás iconos.
    /// </summary>
    public static partial class WeaponIcons
    {
        private static readonly M WormM = new M(196, 142, 96, 0.96f, 1.05f);
        private static readonly M WormD = new M(150, 98, 70);
        private static readonly M WormB = new M(226, 186, 140);
        private static readonly M Maw = new M(120, 34, 44);
        private static readonly M Throat = new M(M.C(16, 6, 12), M.C(24, 8, 16), M.C(34, 10, 20), M.C(48, 14, 26), M.C(64, 20, 32), false);
        private static readonly M Army = new M(86, 104, 66, 0.96f, 1.05f);
        private static readonly M ArmyD = new M(62, 74, 50, 0.97f);
        private static readonly M Window = new M(M.C(26, 54, 84), M.C(44, 88, 128), M.C(82, 146, 188), M.C(150, 208, 232), M.C(236, 250, 255), false, 0.8f);
        private static readonly M Hazard = new M(248, 204, 40, 0.97f);

        private static F Draw3(F f, W id)
        {
            switch (id)
            {
                case W.HeliGrenade:
                    Radio(f, -7, -3); f.At(9, -8, 30, 0.72f);
                    f.Ell(0, -2, 9, 10, Green).Box(0, 8, 8, 5, Steel, 1, 2.4f).Bar(3, 10, 11, 3, 1.4f, Steel).Ring(-6, 11, 4, 1.6f, Brass);
                    f.Line(-6, 1, 6, 1, Green, 1).Line(-6, -5, 6, -5, Green, 1).Line(-2, -10, -2, 6, Green, 1);
                    f.At(8, 12, 0, 0.34f); Heli(f, false); break;
                case W.HeliGun:
                    Radio(f, -7, -3);
                    for (int i = 0; i < 3; i++) { f.At(4 + i * 5.6f, -9 - i * 0.6f, 82); f.Tube(-6, 3, 0, 2.2f, Brass).Poly(Orange, 1.6f, 3, 2.2f, 8.4f, 0.4f, 8.4f, -0.4f, 3, -2.2f); }
                    f.At(8, 12, 0, 0.34f); Heli(f, false); break;
                case W.Moab:
                    f.At(0, 0); f.Fire(0, -19, 34, 13);
                    f.At(1, 3, -54, 0.62f); MoabShape(f); break;
                case W.Worm:
                    f.At(0, -14); f.Ell(-9, 0, 11, 4.6f, Sand).Ell(8, -1, 12, 4.4f, Sand);
                    f.At(0, 0); f.Bar(-13, -12, -12, 2, 5.4f, WormD, 5.8f).Bar(-12, 2, -4, 9, 5.8f, WormM, 6.4f).Bar(-4, 9, 5, 7, 6.4f, WormM, 7);
                    f.Line(-17, -6, -8, -6, WormD, 0).Line(-17, 0, -7, -1, WormD, 0).Line(-12, 9, -7, 2, WormD, 0).Line(-3, 15, -3, 4, WormD, 0);
                    f.At(9, 4, -24, 0.42f); WormMouth(f);
                    Rat(f, Fur, Bone, 0.44f, -5, 18); break;
                case W.Vacuum:
                    f.At(0, 0, 24); f.Tube(-4, 14, 1, 2.6f, Steel, 2.6f).Poly(Dark, 2, 13, -2, 21, -7, 21, 9, 13, 4);
                    f.Bar(-13, 8, -4, 11, 2, Gun, 2).Bar(-4, 11, 1, 6, 2, Gun, 2);
                    f.Ell(-9, -1, 10, 9, Red, 4).Ell(-10, -1, 4.6f, 4.6f, Steel, 2).Ell(-10, -1, 2, 2, Dark, 1, false).Dot(-5, 5, White, 4);
                    f.Extra(); f.At(0, 0); f.Ell(15, 15, 2, 2, Red).Ell(19, 11, 1.4f, 1.4f, Red).Bar(8, 17, 12, 19, 1.6f, Bone); break;
                case W.Rod:
                    f.At(-1, -1, 36); f.Bar(-20, 0, -9, 0, 2.6f, DWood, 2.4f).Bar(-9, 0, 22, 0, 1.6f, Wood, 0.8f).Box(-9, 0, 2, 5, Brass, 0.4f);
                    f.Ell(-5, -4.4f, 4.4f, 4.4f, Steel, 2).Ell(-5, -4.4f, 1.6f, 1.6f, Red, 1, false).Bar(-5, -8, -2, -10, 1, Gun, 1);
                    f.Extra(); f.At(0, 0); f.Line(17, 12, 17, -6, White, 3).Bar(17, -6, 17, -10, 1, Steel, 1).Ring(14.4f, -10, 2.6f, 1.4f, Steel, 180, 360).Ell(11, -14, 3.4f, 2.2f, Skin); break;
                default: return null;
            }
            return f;
        }

        /// <summary>El comunicador: caja, altavoz, antena y botón.</summary>
        private static void Radio(F f, float x, float y)
        {
            f.At(x, y, 6);
            f.Bar(-5, 12, -7, 22, 1.1f, Gun, 0.8f).Ell(-7, 22, 1.7f, 1.7f, GlowR);
            f.Box(0, -1, 17, 27, Olive, 2.6f, 3.4f).Box(0, 6.4f, 11.4f, 6, Dark, 1, 1.4f).Line(-4, 8, 4, 8, Gun, 3).Line(-4, 6, 4, 6, Gun, 3).Line(-4, 4, 4, 4, Gun, 3);
            f.Box(0, -1, 11, 4, GlowG, 0.8f, 2).Dot(-4, -7, Red, 3, 3).Dot(1, -7, Hazard, 3, 3).Dot(-4, -11, Steel, 3, 2).Dot(1, -11, Steel, 3, 2).Bar(8.6f, -4, 8.6f, 4, 1.4f, Gun);
        }

        /// <summary>Helicóptero de perfil mirando a la derecha (unos 90×40 px), sin el rotor de arriba.</summary>
        private static F Heli(F f, bool pilot)
        {
            // Cola
            f.Poly(Army, 3, -8, 7, -40, 9, -41, 5, -8, -4).Poly(ArmyD, 2, -37, 7, -44, 19, -40, 19, -33, 8).Poly(ArmyD, 1.6f, -36, 5, -43, -1, -39, -1, -32, 5);
            f.Line(-34, 7, -14, 5, ArmyD, 1);
            // Patines
            f.Bar(-7, -13, -10, -20, 1, Gun).Bar(10, -13, 12, -20, 1, Gun).Bar(-17, -20.6f, 20, -20.6f, 1.2f, Steel).Bar(20, -20.6f, 24, -18, 1.2f, Steel);
            // Cuerpo
            f.Ell(4, -2, 20, 12.6f, Army, 7).Box(-6, 1, 19, 17, Army, 5, 6).Box(0, 11.6f, 19, 5, ArmyD, 2, 2.4f).Bar(1, 12, 1, 18, 1.8f, Gun);
            f.Poly(Window, 3.4f, 9, 8, 15.5f, 6, 21.6f, 1, 23, -4, 10, -4.6f);
            f.Line(15, 6, 14.4f, -4, ArmyD, 0);
            if (pilot)
            {
                f.Ell(13.6f, 0.4f, 3.6f, 3.2f, Fur).Bar(14, -0.4f, 17.6f, -1.4f, 1.7f, Fur, 0.9f).Ell(13, 3, 4, 2.8f, Olive).Dot(15, 0.8f, Dark, 0, 1).Dot(18, -1.4f, Pink, 3, 1);
                f.Line(20, 3, 21.6f, 0, Window, 4);
            }
            f.Box(-3, -1, 13, 13, Dark, 1.6f, 3).Box(-3, -6.6f, 13, 2, Steel, 0.6f, 1);
            // Escarapela
            f.Ell(-14, 0.6f, 3.8f, 3.8f, Blue, 1.2f, false).Ell(-14, 0.6f, 1.9f, 1.9f, Hazard, 1, false);
            f.Box(12, -11, 13, 2.2f, Hazard, 0.6f, 1, false).Tube(18, 27, -13, 1.5f, Gun).Ell(17, -13, 3, 2.6f, Gun);
            if (!pilot) return f;
            // 0.99.20: en la partida, con todo: juntas, remaches, boca pintada, artillera en la puerta, cohetera y escape
            f.Bar(-20, 5.6f, -20, -6, 0.35f, ArmyD, 0.35f, false).Bar(-28, 7, -28, -1, 0.35f, ArmyD, 0.35f, false).Bar(-10, 9.4f, 6, 9.4f, 0.35f, ArmyD, 0.35f, false).Bar(-8, 13, -15, 11.4f, 1.5f, Rust, 1.2f);
            Patch(f.At(), -24, 2, 6, 4, Rust, -6); f.At(4, 1);
            f.Ell(-4, 0.4f, 3.8f, 3.6f, FurD, 2).Ell(-7.4f, 3, 2.1f, 2.3f, Skin, 1.2f).Bar(-2, -0.4f, 2.2f, -1.2f, 1.9f, FurD, 0.9f).Ell(-4, 3, 4, 2, Olive, 1.6f).Dot(-2.4f, 0.8f, GlowR, 3, 1).Dot(2.6f, -1.2f, Pink, 3, 1);
            f.Box(-3, -5, 9, 2.6f, Dark, 0.6f).Tube(-2, 9, -4, 0.9f, Gun).Ell(-15, -14, 7, 3.6f, Olive, 2.6f).Tube(-10, -7, -14, 3, Dark).Dot(-7.6f, -12.8f, Red, 3, 1).Dot(-7.6f, -15, Red, 3, 1);
            f.Bar(-40, 16.6f, -36, 16.6f, 1, Hazard, 1, false).Bar(-41, 13.4f, -36, 13.4f, 1, Hazard, 1, false);
            SharkMouthAt(f, 17.4f, -7.4f, 0.62f);
            return f;
        }

        private static void SharkMouthAt(F f, float x, float y, float s) { SharkMouth(f, x + 4, y + 1, s); f.At(4, 1); }

        private static void MoabShape(F f)
        {
            f.Poly(Steel, 1.6f, -24, 2, -33, 11, -26, 11, -17, 5).Poly(Steel, 1.6f, -24, -2, -33, -11, -26, -11, -17, -5).Box(-28, 0, 9, 3, Gun, 0.6f, 1.4f);
            f.Bar(-20, 0, 15, 0, 8, Orange, 9.4f).Poly(Orange, 5, 14, 9.6f, 24, 6, 30, 0, 24, -6, 14, -9.6f).Box(-9, 0, 3.4f, 17, Dark, 0.6f, 4).Box(9, 0, 3.4f, 19, Dark, 0.6f, 4);
            f.Ell(29, 0, 2.6f, 2.6f, Gun).Ell(0.4f, 1, 5, 4.4f, White, 2, false).Dot(-1.6f, 1.6f, Dark, 0, 2).Dot(1.4f, 1.6f, Dark, 0, 2).Line(-1, -2, 2, -2, Dark, 0);
            // 0.99.20: juntas, remaches, óxido, franja de peligro y argolla
            f.Bar(-16, 5.6f, -16, -5.6f, 0.3f, Rust, 0.3f, false).Bar(-4.6f, 8, -4.6f, -8, 0.3f, Rust, 0.3f, false).Bar(5.6f, 8.6f, 5.6f, -8.6f, 0.3f, Rust, 0.3f, false).Box(16.4f, 0, 2.4f, 17, Hazard, 0.4f, 4, false);
            for (int i = 0; i < 5; i++) f.Dot(-9, -7 + i * 3.4f, Steel, 4).Dot(9, -7.4f + i * 3.6f, Steel, 4);
            f.Ring(0, 10.6f, 2, 1, Steel).Poly(Rust, 1, 20, -4, 24, -5.6f, 26, -2.6f, 22, -1.6f).Bar(-13, 4.6f, -11, 5.4f, 0.5f, WhiteS, 0.5f, false);
        }

        /// <summary>La boca del gusano: anillo de carne, tres pétalos y dientes hacia dentro.</summary>
        private static void WormMouth(F f, float open = 1f)
        {
            f.Ell(0, 0, 15, 17.5f, WormM, 6).Ell(3, 0, 11.4f * (0.75f + 0.25f * open), 14.6f, Maw, 3).Ell(5, 0, 7.6f * open, 10.4f * open, Throat, 3);
            for (int i = 0; i < 12; i++)
            {
                double a = i * System.Math.PI / 6 + 0.26;
                float c = (float)System.Math.Cos(a), s = (float)System.Math.Sin(a);
                float x = 3.6f + c * 10.4f, y = s * 13.6f, ix = 5 + c * 5.2f * open, iy = s * 6.8f * open;
                f.Poly(Bone, 1.4f, x - s * 1.8f, y + c * 1.8f, ix, iy, x + s * 1.8f, y - c * 1.8f);
            }
        }

        // ------------------------------------------------------------------
        //  DIBUJOS PARA LA PARTIDA
        // ------------------------------------------------------------------
        public static F HeliBody() { var f = new F(96); f.At(4, 1); return Heli(f, true); }
        /// <summary>Palas vistas de canto; <paramref name="frame"/> 0-2, cada vez más cortas (parece que giran).</summary>
        public static F HeliRotor(int frame)
        {
            var f = new F(96); f.At(0, 0);
            float w = frame == 0 ? 44 : frame == 1 ? 29 : 13;
            f.Bar(-w, 0.6f, w, 0.6f, 1.2f, Gun, 1.2f).Bar(-w * 0.6f, 0, w * 0.75f, 0, 0.8f, Steel).Box(0, 0, 8, 4, Dark, 1, 1.6f);
            return f;
        }
        public static F MoabBomb() { var f = new F(72); f.At(0, 0); MoabShape(f); return f; }
        public static F WormHead(int frame)
        {
            var f = new F(64); f.At(-4, 0);
            f.Bar(-14, 0, 2, 0, 15, WormM, 17).Ell(-6, -9, 15, 6, WormB, 4, false);
            for (int i = 0; i < 3; i++) f.Bar(-17 + i * 8, 14.6f + i, -15 + i * 8, -14.6f - i, 0.8f, WormD, 0.8f, false);
            for (int i = 0; i < 3; i++) f.Poly(WormD, 1.6f, -18 + i * 8, 14 + i, -21 + i * 8, 19.6f + i, -13 + i * 8, 15 + i);
            f.At(9, 0, 0, 1.1f); WormMouth(f, frame == 0 ? 1f : 0.5f);
            return f;
        }
        /// <summary>Un anillo del cuerpo (se repite por el camino; el radio lo pone la escala).</summary>
        public static F WormRing()
        {
            var f = new F(40); f.At(0, 0);
            f.Box(0, 0, 19, 32, WormM, 7, 9).Ell(0, -10, 8.6f, 5, WormB, 3, false).Bar(-7.6f, 13, -7.6f, -13, 0.9f, WormD, 0.9f, false).Bar(7.6f, 13, 7.6f, -13, 0.7f, WormD, 0.7f, false).Poly(WormD, 1.4f, -4, 15, -6, 19.4f, 3, 15.4f);
            return f;
        }
        /// <summary>Señal de radiación clavada en un palo.</summary>
        public static F RadSign()
        {
            var f = new F(40); f.At(0, 0);
            f.Bar(0, -19, 0, 2, 1.4f, DWood).Poly(Hazard, 2, -13, -2, 13, -2, 0, 19).Ell(0, 5, 1.5f, 1.5f, Dark, 1, false);
            for (int i = 0; i < 3; i++)
            {
                double a = i * System.Math.PI * 2 / 3 + System.Math.PI / 2;
                float c = (float)System.Math.Cos(a), s = (float)System.Math.Sin(a);
                f.Poly(Dark, 0.6f, c * 2.4f, 5 + s * 2.4f, c * 6 - s * 2.6f, 5 + s * 6 + c * 2.6f, c * 6 + s * 2.6f, 5 + s * 6 - c * 2.6f);
            }
            return f;
        }
        /// <summary>Charco de pegamento bajo las patas, con brillo.</summary>
        public static F GluePuddle()
        {
            var f = new F(40); f.At(0, -14);
            f.Ell(0, 0, 17, 4.6f, GlueM, 3).Ell(-9, 2.4f, 5, 3, GlueM, 2, false).Ell(7, 2.6f, 6, 3.2f, GlueM, 2, false).Ell(-15, -1.6f, 3, 2, GlueM).Ell(16, -1.4f, 2.6f, 1.8f, GlueM);
            f.Line(-10, 3.4f, -7, 3.8f, WhiteS, 4).Line(5, 4, 9, 4, WhiteS, 4).Dot(0, 2, WhiteS, 4, 2);
            return f;
        }
    }
}
