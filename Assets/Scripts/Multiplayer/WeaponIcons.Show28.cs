using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — Lo que sacan las armas que se habían quedado atrás: balanza, tambor de la ruleta, muelle, topo con taladro, careta, calambrazo y paracaídas de mina.</summary>
    public static partial class WeaponIcons
    {
        private static readonly M MoleFur = new M(64, 56, 62).Tex(3);
        private static readonly M MoleBelly = new M(104, 88, 90).Tex(3);

        // ------------------------------------------------------------------ la balanza
        /// <summary>El pie: columna, base con dos calaveras y el angelote de arriba. El fiel está en (0, 18).</summary>
        public static F ScaleStand()
        {
            var f = new F(84); f.At();
            f.Poly(Bronze, 3, -5, 16, -14, 25, -23, 26, -19, 22, -25, 20, -18, 17, -22, 13, -12, 12).Poly(Bronze, 3, 5, 16, 14, 25, 23, 26, 19, 22, 25, 20, 18, 17, 22, 13, 12, 12);   // alas
            f.Bar(0, -26, 0, 17, 2.4f, Bronze, 1.8f).Ell(0, -8, 4, 3, Bronze).Ell(0, 6, 3.2f, 2.4f, Bronze);
            f.Box(0, -28, 26, 5, Bronze, 2, 2.4f).Box(0, -32, 34, 5, Bronze, 1.6f, 2.4f);
            
            f.Weather(8, 1.2f, 0.5f, 0); SkullR(f, 0, 31, 1.25f, 0);   // la jueza, con su venda
            f.Poly(RedW, 1, -7, 34.6f, 7, 34.6f, 6.6f, 30.4f, -6.6f, 30.4f).Poly(RedW, 0.8f, 6, 33.6f, 12.6f, 35, 11, 31.4f, 13.4f, 27, 6, 31).Blooded(0, -4, 2.6f, 5, 0.9f).Blooded(-8, -27, 3, 9, 0.8f);
            return f;
        }
        /// <summary>La cruz: 2 × 24 unidades de brazo, con el centro en el pivote.</summary>
        public static F ScaleBeam()
        {
            var f = new F(64); f.At();
            f.Poly(Bronze, 2, -25, 0, -12, 3.4f, 0, 5, 12, 3.4f, 25, 0, 12, -0.6f, 0, 0.6f, -12, -0.6f).Ell(0, 2, 4, 4, Bronze).Ell(0, 2, 1.8f, 1.8f, Red, 1).Ring(-25, -1.6f, 2, 1.2f, Bronze).Ring(25, -1.6f, 2, 1.2f, Bronze);
            return f.Weather(3, 1.1f, 0.4f, 0);
        }
        /// <summary>Un plato, colgando de su pivote (arriba, en medio).</summary>
        public static F ScalePan()
        {
            var f = new F(40); f.At();
            f.Bar(0, 17, -13, -6, 0.5f, Bronze).Bar(0, 17, 13, -6, 0.5f, Bronze).Bar(0, 17, 0, -5, 0.4f, Bronze);
            f.Poly(Bronze, 3, -15, -6, 15, -6, 10, -12, -10, -12).Bar(-15.6f, -6, 15.6f, -6, 1.2f, Bronze).Ell(0, -13, 2, 1.4f, Bronze);
            f.Weather(6, 1.1f, 0.4f, 0); return f.Blooded(-3, -7, 3.4f, 12, 0.95f);
        }
        public static F HeartBit()
        {
            // Un corazón de los de verdad: ventrículos, venas y las tuberías por arriba
            var f = new F(24); f.At(); var meat = new M(134, 28, 30, 0.86f).Tex(3); var tube = new M(170, 74, 66, 0.9f); var vein = new M(70, 40, 84, 0.95f);
            f.Bar(1.4f, 4, 2.6f, 9.4f, 1.7f, tube, 1.6f).Bar(2.6f, 9, 6, 8, 1.4f, tube, 1.3f).Bar(-2, 4, -3.4f, 9, 1.4f, vein, 1.3f).Bar(4, 3.4f, 7.4f, 5.4f, 1.1f, vein, 1);
            f.Poly(meat, 4.4f, -6.6f, 2.6f, -4, 5.6f, 0, 5, 4, 5.4f, 6.6f, 2, 6, -2.6f, 2.6f, -7, 0.4f, -8.8f, -3, -6.4f, -6, -2.4f).Ell(-3.4f, 3.6f, 3, 2.4f, meat, 2);
            f.Bar(0.6f, 4, 1.8f, -1, 0.42f, vein, 0.34f, false).Bar(1.8f, -1, 0.8f, -5.6f, 0.34f, vein, 0.16f, false).Bar(1.4f, 0.6f, 4, -1.8f, 0.28f, vein, 0.14f, false).Bar(1.6f, -1.6f, -1.6f, -3.8f, 0.26f, vein, 0.12f, false);
            f.Edge = 0.5f; return f;
        }

        // ------------------------------------------------------------------ la ruleta
        /// <summary>El tambor visto de frente: seis recámaras y UNA con bala (arriba del todo).</summary>
        public static F Drum()
        {
            var f = new F(72); f.At();
            f.Ell(0, 0, 28, 28, Steel, 6);
            for (int i = 0; i < 6; i++)
            {
                double a = (90 + i * 60) * System.Math.PI / 180, b = a + System.Math.PI / 6; float x = (float)System.Math.Cos(a) * 16.4f, y = (float)System.Math.Sin(a) * 16.4f;
                f.Ell((float)System.Math.Cos(b) * 29, (float)System.Math.Sin(b) * 29, 4.4f, 4.4f, Gun, 2);   // estrías
                f.Ell(x, y, 6.8f, 6.8f, Gun, 1.6f).Ell(x, y, 5.6f, 5.6f, Night, 3, false);
                if (i == 0) f.Ell(x, y, 5.6f, 5.6f, Brass, 1.8f).Ell(x, y, 3.4f, 3.4f, Red, 1.2f).Ell(x, y, 1.6f, 1.6f, Brass, 1);
            }
            f.Ell(0, 0, 6, 6, Gun, 2.4f).Ell(0, 0, 2.6f, 2.6f, Steel, 1.4f);
            f.Weather(11, 1.1f, 0.7f, 0); return f.Blooded(-14, 5, 5, 6, 0.9f).Blooded(18, -17, 3.4f, 2, 0.8f);
        }
        /// <summary>La flecha de arriba: lo que quede debajo es lo que sale.</summary>
        public static F DrumPointer() { var f = new F(18); f.At(); f.Poly(Gun, 2, -5, 7, 5, 7, 3.4f, 1, 0, -8, -3.4f, 1); f.Weather(4, 0.8f, 0.6f, 0); return f.Blooded(0, -3, 1.8f, 4, 0.95f); }

        // ------------------------------------------------------------------ el muelle
        /// <summary>Muelle con su plataforma. Se apoya en el pivote y se aplasta o se estira entero.</summary>
        public static F SpringToy()
        {
            var f = new F(40); f.At();
            f.Box(0, -17, 26, 4, DWood, 1, 1.8f);
            for (int i = 0; i < 6; i++) { float y = -12.6f + i * 4.4f; f.Bar(-9, y, 9, y + 2.6f, 1.6f, Steel); if (i < 5) f.Bar(9, y + 2.6f, -9, y + 4.4f, 1, Gun, 1); }
            f.Box(0, 15.6f, 24, 4, RedW, 1, 1.6f);
            f.Weather(14, 1.2f, 1.8f, 1.2f); return f.Blooded(5, 15.4f, 1.8f, 3, 0.8f);
        }

        // ------------------------------------------------------------------ el topo
        /// <summary>El topo minero, cavando hacia la derecha: taladro, casco con linterna y uñas como palas.</summary>
        public static F MoleDigger(int frame)
        {
            var f = new F(72); f.At(); int k = frame % 3;
            float w = k == 0 ? 2 : k == 1 ? -1.4f : 0.4f;
            f.Bar(-20, -2, -27, 1 + w, 1.2f, Pink, 0.7f).Ell(-14, -9 - w * 0.6f, 5, 2.4f, Pink, 1.4f).Ell(-6, -10 + w * 0.6f, 5, 2.4f, Pink, 1.4f);
            f.Ell(-7, 0, 14.6f, 11, MoleFur, 7).Ell(-5, -5, 10.6f, 5.4f, MoleBelly, 4, false);
            f.Bar(-15, 5, -4, 8.4f, 0.5f, Dark, 0.3f, false).Ell(-13, 2, 2.6f, 1.8f, DarkRed, 1, false).Bar(-14.6f, 3, -11.4f, 1, 0.3f, Bone, 0.3f, false);   // una cicatriz mal cerrada
            // Cabeza: casi sin ojos, hocico pelado y dientes de roer hueso
            f.Ell(6, 2, 9.6f, 8.6f, MoleFur, 5).Bar(11, 0, 17.4f, -1.6f, 3.6f, Skin, 2).Ell(18.8f, -1.6f, 1.9f, 1.8f, Pink); for (int i = 0; i < 5; i++) f.Bar(19, -1.6f, 20.8f, 0.8f - i * 1.2f, 0.45f, Pink, 0.25f, false);
            f.Ell(10, 2.6f, 0.9f, 0.8f, Dark, 0.8f, false).Dot(10.2f, 2.9f, Bone, 3, 1).Poly(DarkRed, 0.8f, 11, -3, 16.6f, -3.6f, 13.4f, -6.4f).Poly(OldBone, 0.5f, 14, -3, 16, -3.2f, 15.4f, -8.4f, 14.4f, -8.2f);
            // Casco de mina abollado, con linterna de carburo
            f.Poly(GreyW, 4, -3.4f, 7, -2, 13, 4, 15.6f, 10, 13.6f, 13, 7.6f).Bar(-4.6f, 7, 15, 7.4f, 1.1f, GreyW).Box(11.6f, 11.4f, 5, 5, Bronze, 1.4f, 1.6f).Ell(14, 11.4f, 1.8f, 2.4f, GlowY);
            // El taladro, agarrado con las dos palas
            f.Box(12, -10, 12, 7.6f, HazW, 2, 2.6f).Box(9, -10, 1.6f, 7.8f, Dark, 0.4f, 1).Tube(17, 21, -10, 4.4f, Gun);
            f.Poly(Steel, 3.4f, 21, -4.4f, 35, -10, 21, -15.6f);
            for (int i = 0; i < 4; i++) { float x = 22.4f + (i * 3.6f + k * 1.2f) % 13.6f, h = 5.4f * (1 - (x - 21) / 14); if (h > 0.8f) f.Bar(x, -10 + h, x + 1.6f, -10 - h, 0.5f, Dark, 0.5f, false); }
            f.Bar(0, -4, 7, -9, 3, MoleFur, 2.6f); for (int i = 0; i < 3; i++) f.Bar(6 + i * 2.6f, -7.4f, 7.4f + i * 2.6f, -12, 1.1f, Skin, 0.3f);
            f.Weather(5, 1.1f, 0.5f, 1); return f.Blooded(28, -10, 3.4f, 8, 0.95f).Blooded(14, -4, 1.8f, 3, 0.8f);
        }

        // ------------------------------------------------------------------ el soplete
        /// <summary>Careta de soldar (mira a la derecha), del tamaño de una cabeza de rata.</summary>
        public static F WeldMask()
        {
            var f = new F(28); f.At();
            f.Poly(Gun, 4, -5, 9, 5, 9.6f, 10, 4, 9, -5, 3, -10, -4, -8, -7, 0).Box(5, 2.4f, 8.6f, 5, Dark, 1, 1.4f).Box(5, 2.4f, 6.6f, 3, GlowG, 0.6f, 1.4f).Bar(-7, 2, -11, 3, 1.2f, Dark).Bar(-4, -3, 5, -5, 0.4f, Steel, 0.4f, false);
            return f.Weather(7, 1.2f, 0.7f, 0);
        }

        // ------------------------------------------------------------------ el calambrazo
        /// <summary>La rata por rayos X (mira a la derecha): cuerpo negro y todos los huesos a la vista. Pies en (0, -14).</summary>
        public static F XRayRat(int frame)
        {
            var f = new F(48); f.At(); float s = frame % 2 == 0 ? 1.4f : -1.4f;
            // La carne, como en una radiografía: azul casi negra, más clara por el borde
            var meat = new M(M.C(8, 12, 24), M.C(14, 22, 40), M.C(20, 34, 58), M.C(34, 58, 90), M.C(70, 116, 160), false); var b = new M(M.C(96, 110, 118), M.C(142, 156, 158), M.C(186, 196, 190), M.C(222, 228, 214), M.C(246, 250, 238), false);
            f.Bar(-8, -9, -18, -6 + s, 1.5f, meat, 0.6f).Ell(-2, -3, 10, 9.6f, meat, 2).Ell(0.4f, 13.4f, 4.2f, 4.6f, meat, 1.2f).Ell(6, 7, 9, 7.6f, meat, 2).Bar(10, 5, 17, 4, 3.4f, meat, 1.8f).Bar(-6, -9, -7, -13, 2.6f, meat).Bar(3, -9, 4, -13, 2.6f, meat).Bar(5, -2, 12, -3 + s, 2, meat);
            // Vértebra a vértebra, de la cola a la nuca
            for (int i = 0; i < 7; i++) f.Box(-8.6f - i * 1.5f, -8.6f + i * 0.4f + s * i * 0.14f, 1.05f, 1.2f - i * 0.1f, b, 0.2f, 0.4f, false);
            for (int i = 0; i < 9; i++) { float u = i / 8f, x = -7.4f + u * 8.6f, y = -7.4f + u * 11.4f + (float)System.Math.Sin(u * 3.1f) * 1.6f; f.At(x, y, 50); f.Box(0, 0, 1.1f, 1.7f, b, 0.2f, 0.4f, false).Bar(0, 0.8f, 0, 1.7f, 0.22f, b, 0.2f, false); f.At(); }
            // Costillas finas, curvadas, y una rota
            for (int i = 0; i < 6; i++) { float x = -5 + i * 1.15f, y = -3.4f + i * 1.45f, d = 4.6f - System.Math.Abs(i - 2.5f) * 0.5f; f.Bar(x, y, x + d * 0.62f, y - 0.6f, 0.36f, b, 0.3f, false); if (i != 3) f.Bar(x + d * 0.62f, y - 0.6f, x + d, y - 2.6f, 0.32f, b, 0.2f, false); else f.Bar(x + d * 0.7f, y + 0.6f, x + d * 1.2f, y + 0.2f, 0.32f, b, 0.2f, false); }
            // Cadera, patas con su rodilla y sus dedos, y brazo
            f.Ell(-6, -7.2f, 1.8f, 1.4f, b, 0.8f, false).Ell(-6, -7.2f, 0.7f, 0.5f, meat, 0.4f, false);
            f.Bar(-5.6f, -7.6f, -3.8f, -10, 0.5f, b, 0.42f, false).Bar(-3.8f, -10, -7, -13, 0.42f, b, 0.36f, false).Bar(1.6f, -7.4f, 4.8f, -10, 0.5f, b, 0.42f, false).Bar(4.8f, -10, 3.2f, -13, 0.42f, b, 0.36f, false);
            for (int i = 0; i < 3; i++) f.Bar(-7, -13, -3.8f - i * 0.7f, -13.7f + i * 0.5f, 0.26f, b, 0.2f, false).Bar(3.2f, -13, 6.4f - i * 0.7f, -13.7f + i * 0.5f, 0.26f, b, 0.2f, false).Bar(11, -3.4f + s, 13.2f, -4 + s + i * 0.9f, 0.24f, b, 0.18f, false);
            f.Bar(3.4f, 0.4f, 6.4f, -3.6f, 0.48f, b, 0.4f, false).Bar(6.4f, -3.6f, 11, -3.4f + s, 0.3f, b, 0.26f, false).Bar(6.4f, -3, 11, -2.8f + s, 0.26f, b, 0.22f, false);
            // Calavera de rata de verdad, de perfil: larga, con su cuenca, su arco y los incisivos
            f.Poly(b, 2, 0.4f, 6.4f, 1.6f, 10, 5, 11.6f, 9, 10.4f, 13, 7.6f, 17.4f, 5.8f, 17.6f, 4, 13, 3.6f, 8, 3.6f, 3, 3.6f);
            f.Ell(8.6f, 7.4f, 2.1f, 1.8f, Night, 0.8f, false).Bar(5.6f, 5, 11.6f, 4.8f, 0.34f, b, 0.3f, false).Ell(4.4f, 5.4f, 1.2f, 0.9f, Night, 0.5f, false).Ell(16.6f, 5, 0.6f, 0.5f, Night, 0.4f, false).Bar(5, 11, 6.6f, 8.8f, 0.16f, Night, 0.12f, false);
            f.Poly(b, 0.4f, 16.4f, 4, 17.6f, 4, 17, 0.8f, 16.4f, 1.2f);
            float o = s * 0.4f; f.Poly(b, 0.8f, 4.4f, 2.8f + o, 9, 1.6f + o, 15.4f, 1.4f + o, 14.6f, 0.2f + o, 8, -0.2f + o, 4.4f, 1 + o).Poly(b, 0.4f, 14.4f, 1 + o, 15.6f, 1.2f + o, 15.8f, 3 + o);
            for (int i = 0; i < 3; i++) f.Box(9 + i * 1.2f, 3.2f, 0.8f, 1, b, 0.2f, 0.3f, false).Box(8.8f + i * 1.2f, 2 + o, 0.8f, 0.8f, b, 0.2f, 0.3f, false);
            f.Edge = 0.4f; return f;
        }
        /// <summary>Los pelos de punta que se le quedan. Van en la coronilla.</summary>
        public static F Frizz()
        {
            var f = new F(28); f.At();
            for (int i = 0; i < 7; i++) { double a = (24 + i * 22) * System.Math.PI / 180; float c = (float)System.Math.Cos(a), s = (float)System.Math.Sin(a), l = i % 2 == 0 ? 11.6f : 8.6f; f.Poly(Soot, 1.4f, s * 2.4f, -4 - c * 2.4f, -s * 2.4f, -4 + c * 2.4f, c * l, -4 + s * l); }
            return f;
        }

        // ------------------------------------------------------------------ las minas
        /// <summary>Paracaídas pequeño: se cuelga del pivote (abajo).</summary>
        public static F MineChute()
        {
            var f = new F(44); f.At();
            for (int i = -2; i <= 2; i++) f.Bar(i * 7, 4, 0, -20, 0.35f, Rope, 0.35f);
            f.Poly(OliveW, 4, -17, 4, -15, 12, -8, 18, 0, 20, 8, 18, 15, 12, 17, 4, 12, 6, 6, 4, 0, 6, -6, 4, -12, 6).Poly(RedW, 1.6f, -3.4f, 5, 3.4f, 5, 2.4f, 19, -2.4f, 19).Bar(-9, 6, -6.4f, 17, 0.35f, ArmyD, 0.35f, false).Bar(9, 6, 6.4f, 17, 0.35f, ArmyD, 0.35f, false);
            return f.Weather(9, 1.2f, 0.4f, 0);
        }
    }
}
