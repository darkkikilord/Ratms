using System;
using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;
using C32 = UnityEngine.Color32;
namespace Ratms.Networking
{
    /// <summary>0.99.28 — LA MOAB, en cuatro bombas usadas de verdad (sale una al azar): la de verdad, la veterana, la que pierde y la matarife. Miran a la DERECHA.</summary>
    public static partial class WeaponIcons
    {
        private static readonly M PaintOlive = new M(94, 98, 66, 0.9f).Tex(4), PaintGrey = new M(112, 116, 118, 0.9f).Tex(4), PaintOchre = new M(150, 118, 52, 0.9f).Tex(4), PaintBlack = new M(56, 56, 60, 0.9f).Tex(4), Iron28 = new M(96, 96, 102, 0.85f).Tex(2), IronD28 = new M(58, 58, 64, 0.88f).Tex(2), OldBone = new M(186, 172, 140).Tex(3), Tar = new M(110, 40, 30), Glo = new M(new C32(40, 90, 20, 255), new C32(80, 150, 30, 255), new C32(140, 214, 50, 255), new C32(200, 250, 110, 255), new C32(246, 255, 210, 255), true);
        private static readonly C32 InkW = new C32(214, 208, 186, 255), InkY = new C32(206, 160, 44, 255), InkR = new C32(168, 40, 30, 255), InkK = new C32(24, 22, 24, 255);
        // Los colores de la flota, gastados
        private static readonly M OliveW = new M(98, 104, 66, 0.93f).Tex(4), OliveWF = new M(68, 74, 50).Tex(4), RedW = new M(138, 40, 32, 0.95f).Tex(4), HazW = new M(186, 148, 48, 0.95f).Tex(4), SandW = new M(158, 136, 94, 0.95f).Tex(4), GreyW = new M(62, 66, 74, 0.93f).Tex(4), GreyWD = new M(42, 45, 52, 0.95f).Tex(4), RustOr = new M(168, 78, 36, 0.95f).Tex(4), Bronze = new M(156, 118, 56, 0.88f).Tex(2), Rubber = new M(38, 38, 40, 0.97f);
        public static F MoabOf(int kind) => (kind & 3) switch { 0 => Moab1(), 1 => Moab2(), 2 => Moab3(), _ => Moab4() };
        /// <summary>La MOAB del icono: pequeña y sin menudencias.</summary>
        private static void MoabMini(F f)
        {
            for (int s = -1; s <= 1; s += 2) f.Bar(-14, 0, -14, s * 6.4f, 0.8f, Gun).Box(-14.4f, s * 6.6f, 4, 4.4f, Steel, 0.4f, 1).Dot(-15.2f, s * 6.6f, Dark, 0, 1).Dot(-13.6f, s * 6.6f, Dark, 0, 1);
            f.Poly(Olive, 4, -16.4f, 2.4f, -11, 5, 8, 5, 13, 3, 16.4f, 0, 13, -3, 8, -5, -11, -5, -16.4f, -2.4f).Box(6.6f, 0, 1.8f, 10, Hazard, 0.3f, 2).Box(-9.6f, 0, 1.4f, 10, Hazard, 0.3f, 2).Bar(-5, 5, -5, 7, 0.7f, Gun).Bar(3, 5, 3, 7, 0.7f, Gun);
            f.Ell(-1.6f, 0.6f, 2.6f, 2.4f, Bone, 1.4f).Box(-1.6f, -1.8f, 1.8f, 1.6f, Bone, 0.3f, 0.6f).Dot(-2.6f, 0.7f, Dark, 0, 1).Dot(-0.6f, 0.7f, Dark, 0, 1).Ell(12, 0.4f, 1.8f, 1.6f, Blood, 1, false);
        }
        private static float Lerp28(float a, float b, float t) => a + (b - a) * Math.Max(0f, Math.Min(1f, t));
        private static float Ogive(float x, float x0, float x1, float r, float pow = 1.9f) { float t = Math.Max(0f, Math.Min(1f, (x - x0) / (x1 - x0))); return r * (float)Math.Pow(1f - Math.Pow(t, pow), 0.72); }
        private static void Rivets(F f, float x, float r, int n, M m) { for (int i = 0; i < n; i++) { float a = -1.25f + 2.5f * i / (n - 1); f.Ell(x, (float)Math.Sin(a) * r, 0.42f * (0.4f + 0.6f * (float)Math.Cos(a)) + 0.1f, 0.42f, m, 0.5f); } }
        private static void Seam(F f, float x, float r) => f.Stain((px, py) => Math.Abs(px - x - (r - (float)Math.Sqrt(Math.Max(0, r * r - py * py))) * 0.0f) - 0.16f, InkK, 0.75f, 0.1f);
        /// <summary>Calavera de rata de verdad (perfil, mira a la derecha), sin caricatura.</summary>
        private static void SkullR(F f, float x, float y, float s, float deg)
        {
            f.At(x, y, deg, s); f.Bar(-5.2f, 0.4f, -3, -3.4f, 0.8f, OldBone, 0.6f).Bar(5.2f, 0.4f, 3, -3.4f, 0.8f, OldBone, 0.6f);   // pómulos
            f.Poly(OldBone, 2.6f, -4.6f, 4.4f, -2.4f, 6, 2.4f, 6, 4.6f, 4.4f, 5, 1, 3.4f, -2, 2.6f, -8, 1.6f, -9.6f, -1.6f, -9.6f, -2.6f, -8, -3.4f, -2, -5, 1);
            f.Poly(Night, 0.8f, -4, 1.6f, -1.4f, 0.6f, -1.6f, -1.8f, -3, -2, -4.2f, -0.2f).Poly(Night, 0.8f, 4, 1.6f, 1.4f, 0.6f, 1.6f, -1.8f, 3, -2, 4.2f, -0.2f).Poly(Night, 0.5f, 0, -5.4f, -1.1f, -8, 1.1f, -8);
            f.Bar(-0.75f, -9.6f, -0.5f, -13.4f, 0.65f, OldBone, 0.4f).Bar(0.75f, -9.6f, 0.5f, -13.4f, 0.65f, OldBone, 0.4f).Bar(0.6f, 5.6f, -0.6f, 2.4f, 0.16f, Night, 0.12f, false).Bar(-0.6f, 2.4f, 0.4f, 0, 0.14f, Night, 0.1f, false).At();
        }
        private static void Trefoil(F f, float x, float y, float r, C32 c, float k) { f.Stain((px, py) => { float dx = px - x, dy = py - y, d = (float)Math.Sqrt(dx * dx + dy * dy); if (d < r * 0.2f) return d - r * 0.17f; if (d > r || d < r * 0.3f) return 1f; double a = Math.Atan2(dy, dx) * 3 / 2 + Math.PI * 0.25; return (float)Math.Cos(2 * a) > 0 ? -0.5f : 1f; }, c, k, 0.1f, 0.3f); }

        // 1 --- La de verdad: bomba de aviación larga, pintura militar saltada
        public static F Moab1()
        {
            var f = new F(140); f.At(); float R(float x) => x < -44 ? Lerp28(6.4f, 13, (x + 64) / 20f) : x < 40 ? 13 : Ogive(x, 40, 64, 13);
            f.Bar(-57, 0, -57, 20, 1.3f, Iron28).Bar(-57, 0, -57, -20, 1.3f, Iron28);
            for (int s = -1; s <= 1; s += 2) { f.Box(-57, s * 18, 11, 13, Iron28, 0.4f, 1.2f); for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) f.Box(-60.4f + i * 3.4f, s * 18 - 4.6f + j * 3.1f, 2.5f, 2.2f, Night, 0.2f, 0.8f, false); }
            f.Poly(PaintOlive, 1, -30, 12, 6, 12, 0, 17.4f, -22, 17.4f).Poly(PaintOlive, 1, -30, -12, 6, -12, 0, -17.4f, -22, -17.4f);
            f.Lathe(-64, 64, 0, R, PaintOlive).Lathe(-66, -62, 0, x => 5.4f, IronD28).Lathe(62.4f, 67, 0, x => 1.3f, Iron28);
            f.Band(43, 4, InkY, 0.85f).Band(-41, 2.4f, InkY, 0.75f); foreach (float x in new[] { -46f, -24f, 8f, 39f }) { Seam(f, x, 13); Rivets(f, x + 1.4f, 12.6f, 9, Iron28); }
            f.Bar(-10, 13, -10, 16.6f, 1.3f, IronD28).Ring(-10, 18, 1.9f, 1, IronD28).Bar(18, 13, 18, 16.6f, 1.3f, IronD28).Ring(18, 18, 1.9f, 1, IronD28);
            f.Stencil("NO DEVOLVER", -6, 3.4f, 4, InkW).Stencil("AL REMITENTE", -6, -3, 4, InkW).Stencil("GBU-43", 26, 3.6f, 3.3f, InkK, 0.85f).Stencil("9.800 KG", 26, -1.2f, 2.3f, InkK, 0.85f);
            for (int i = 0; i < 9; i++) { int g = i / 5; f.Stencil("I", -39.4f + i * 1.05f + g * 0.9f, 4, 2.8f, InkR, 0.85f, 0.1f); } f.Stain((px, py) => Math.Abs((py - 4) - (px + 37.6f) * 0.6f) + (Math.Abs(px + 37.6f) > 2.7f ? 9 : 0) - 0.26f, InkR, 0.85f, 0.1f);
            return f.Weather(3, 1, 0.8f, 1).Blooded(56, 0, 5, 4, 0.8f);
        }

        // 2 --- La veterana: huevo de acero remachado de 1945, con brea en las juntas
        public static F Moab2()
        {
            var f = new F(130); f.At(); float R(float x) { float t = (x - 10) / (x < 10 ? 50f : 42f); return 29 * (float)Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(t), 2.3)), 0.56); }
            f.Box(-46, 24.6f, 24, 2.4f, IronD28, 0.3f, 1).Box(-46, -24.6f, 24, 2.4f, IronD28, 0.3f, 1).Poly(PaintBlack, 1.4f, -57, 24, -34, 24, -24, 12, -24, -12, -34, -24, -57, -24).Box(-46, 0, 23, 2.2f, Iron28, 0.3f, 1).Poly(Night, 1, -56, 21.4f, -46, 21.4f, -46, 3, -56, 3).Poly(Night, 1, -56, -3, -46, -3, -46, -21.4f, -56, -21.4f).Bar(-55, 20, -47, 4, 0.8f, Iron28).Bar(-55, -20, -47, -4, 0.8f, Iron28);
            f.Lathe(-40, 52, 0, R, PaintOchre);
            foreach (float x in new[] { -14f, 30f }) { f.Band(x, 3.2f, new C32(70, 24, 18, 255), 0.95f, 1.6f); f.Stain((px, py) => { float k = px * 1.9f; return Math.Abs(px - x) < 3f && py < 0 ? Math.Abs((float)Math.Sin(k + x)) * 2f - 0.7f + (py + R(x) * 0.4f < 0 ? 0 : 0) : 9f; }, new C32(70, 24, 18, 255), 0.6f, 0.2f, 0.6f); }
            foreach (float x in new[] { -18.4f, -9.6f, 25.6f, 34.4f }) Rivets(f, x, R(x) * 0.97f, 15, Iron28);
            f.Box(8, 22.4f, 15, 5.4f, Iron28, 0.6f, 1.2f).Ring(8, 29.4f, 3, 1.4f, IronD28).Ell(44.6f, 9, 2.6f, 3.4f, Iron28, 1.6f).Ell(44.6f, -9, 2.6f, 3.4f, Iron28, 1.6f).Ell(48.6f, 0, 2, 3, Iron28, 1.4f);
            f.Stencil("BESOS", 8, 9.6f, 6.4f, InkW, 0.85f, 0.11f, 0.35f).Stencil("DESDE ARRIBA", 8.4f, 1.4f, 4.4f, InkW, 0.85f, 0.11f, 0.35f).Stencil("F-M 31", 8, -13, 3.4f, InkK, 0.7f).Stencil("RIP LA ABUELA", 8, -5.4f, 2.5f, InkW, 0.7f, 0.1f, 0.3f);
            return f.Weather(7, 1.15f, 0.9f, 1.1f).Blooded(-26, 6, 6.4f, 11, 0.85f);
        }

        // 3 --- La que pierde: un reactor viejo con cadenas y grietas que brillan
        public static F Moab3()
        {
            var f = new F(140); f.At(); float R(float x) => x < -40 ? Lerp28(11, 17, (x + 52) / 12f) : x < 34 ? 17 + ((int)Math.Floor((x + 40) / 18.5f) % 2 == 0 ? 0 : 0.7f) : Ogive(x, 34, 58, 17, 2.4f);
            for (int s = -1; s <= 1; s += 2) f.Poly(PaintGrey, 1.2f, -58, s * 25, -46, s * 25, -30, s * 14, -52, s * 10);
            f.Lathe(-62, -50, 0, x => 8.4f, IronD28).Lathe(-64, -61, 0, x => 9.6f, Iron28); f.Lathe(-52, 58, 0, R, PaintGrey);
            f.Lathe(-24, -19, 0, x => 18.6f, IronD28).Lathe(20, 25, 0, x => 18.6f, IronD28); Rivets(f, -21.5f, 18, 11, Iron28); Rivets(f, 22.5f, 18, 11, Iron28);
            f.Bar(-46, 19, 14, 19.6f, 1.7f, Iron28).Bar(-46, 19, -48, 12, 1.7f, Iron28).Bar(14, 19.6f, 17, 13, 1.7f, Iron28).Box(-14, 20, 6, 5, IronD28, 0.6f, 1.2f).Ell(-14, 24, 3.4f, 1, new M(150, 40, 30), 0.8f);
            f.Band(41, 3, InkY, 0.8f, 0.7f); f.Stain((px, py) => { float dx = px + 3, dy = py - 1; return (float)Math.Sqrt(dx * dx + dy * dy) - 10.4f; }, InkY, 0.85f, 0.15f, 0.7f); Trefoil(f, -3, 1, 9, InkK, 0.92f); f.Stencil("ABRIR EN CASO", -36.4f, 5, 2.1f, InkK, 0.9f).Stencil("DE CENA", -36.4f, 1.6f, 2.1f, InkK, 0.9f).Stencil("FAMILIAR", -36.4f, -1.8f, 2.1f, InkK, 0.9f);
            f.Weather(12, 1.2f, 1.5f, 1.2f);
            // Grietas: por ahí se ve lo de dentro, y tiñe de verde la chapa de alrededor
            var rnd = new Random(5); var paths = new System.Collections.Generic.List<float[]>();
            void Crack(float x, float y, float deg, float len, float w) { float a = deg * 0.01745f; while (len > 0) { float s = 0.8f + (float)rnd.NextDouble() * 1.5f; a += ((float)rnd.NextDouble() - 0.5f) * 1.5f; a += (deg * 0.01745f - a) * 0.35f; float nx = x + (float)Math.Cos(a) * s, ny = y + (float)Math.Sin(a) * s; if (Math.Abs(ny) > R(nx) - 1) break; paths.Add(new[] { x, y, nx, ny, w }); x = nx; y = ny; len -= s; w = Math.Max(0.1f, w * 0.93f); if (rnd.NextDouble() < 0.28 && len > 4) Crack(x, y, deg + (rnd.NextDouble() < 0.5 ? 55 : -55), len * 0.45f, w * 0.7f); } }
            Crack(30, 13, -75, 26, 0.75f); Crack(31, 1, 20, 12, 0.55f); Crack(-14, -8, -20, 14, 0.5f);
            f.Stain((px, py) => { float m = 9; foreach (var s in paths) { float dx = px - (s[0] + s[2]) * 0.5f, dy = py - (s[1] + s[3]) * 0.5f; m = Math.Min(m, (float)Math.Sqrt(dx * dx + dy * dy)); } return m - 2.2f; }, new C32(96, 150, 40, 255), 0.55f, 2.4f);
            foreach (var s in paths) f.Bar(s[0], s[1], s[2], s[3], s[4] + 0.45f, Night, s[4] + 0.4f, false); foreach (var s in paths) f.Bar(s[0], s[1], s[2], s[3], s[4] * 0.62f, Glo, s[4] * 0.55f, false);
            foreach (var (x, l, w) in new[] { (34.4f, 9f, 0.42f), (36f, 4f, 0.3f), (-3f, 6.4f, 0.34f), (0.4f, 2.6f, 0.26f) }) { float y0 = -R(x) + 1.6f; f.Bar(x, y0, x, -R(x) - l, w * 1.5f, Glo, w * 0.7f).Ell(x, -R(x) - l, w * 1.7f, w * 2.4f, Glo, 1); }
            // Cadena y candado
            for (int i = 0; i < 12; i++) { float x = 11.4f + (float)Math.Sin(i * 0.27f) * 1.4f, y = 16 - i * 2.8f; if (i % 2 == 0) f.At(x, y, 8).Ring(0, 0, 1.6f, 0.9f, Iron28).At(); else f.Bar(x, y - 1, x, y + 1, 0.55f, Iron28); }
            f.Ring(13, 0.6f, 2.4f, 1, Iron28).Box(13, -3.4f, 6.4f, 5.6f, new M(132, 104, 48, 0.9f).Tex(2), 0.8f, 1.4f).Box(13, -3.6f, 0.9f, 2.4f, Night, 0.3f, 0.6f, false);
            return f;
        }

        // 4 --- La matarife: hierro negro, alambre de espino y lo que queda de las anteriores
        public static F Moab4()
        {
            var f = new F(140); f.At(); float R(float x) => x < -36 ? Lerp28(7, 16, (x + 56) / 20f) : x < 30 ? 16 : Ogive(x, 30, 62, 16, 1.7f);
            for (int s = -1; s <= 1; s += 2) f.Poly(Iron28, 1, -62, s * 27, -52, s * 25, -30, s * 14.6f, -50, s * 8).Poly(Night, 0.6f, -56, s * 21, -52, s * 20.4f, -44, s * 15, -51, s * 13);
            f.Lathe(-56, 62, 0, R, PaintBlack).Lathe(-60, -55, 0, x => 7.6f, IronD28);
            f.Lathe(28, 33, 0, x => R(x) + 1, IronD28); Rivets(f, 30.5f, 16, 11, Iron28); Seam(f, -34, 16); Seam(f, 2, 16); Rivets(f, -32.6f, 15.6f, 11, Iron28); Rivets(f, 3.4f, 15.6f, 11, Iron28);
            f.Stencil("CARNE PICADA", -16.4f, 5, 3.8f, InkW, 0.85f, 0.12f, 0.3f).Stencil("CADUCA HOY", -16.4f, -1.2f, 2.8f, InkW, 0.8f, 0.12f, 0.3f);
            f.Weather(21, 1.1f, 0.9f, 1.1f).Blooded(50, 1, 9, 5, 0.95f).Blooded(34, -4, 5, 8, 0.8f).Blooded(-46, 3, 4, 14, 0.7f);
            // Alambre de espino
            foreach (float x in new[] { 9f, 13.6f, 19f, 23.4f }) { float px = x - 2.4f, py = 16.4f; for (int i = 1; i <= 16; i++) { float a = -1.5f + 3f * i / 16f, nx = x + (float)Math.Sin(a) * 1.2f + a * 1.1f, ny = -(float)Math.Sin(a) * 16.5f; f.Bar(px, py, nx, ny, 0.36f, Iron28, 0.36f); if (i % 3 == 1) f.Bar(nx - 1.3f, ny + 1, nx + 1.3f, ny - 1, 0.3f, Iron28, 0.08f).Bar(nx - 1.2f, ny - 1.1f, nx + 1.2f, ny + 1.1f, 0.3f, Iron28, 0.08f); px = nx; py = ny; } }
            // Ganchos con calaveras
            foreach (var (x, l, d, s) in new[] { (-26f, 5f, 7f, 0.92f), (-12f, 9f, -5f, 1.05f), (1f, 2.6f, 4f, 0.86f) }) { for (int i = 0; i * 2.2f < l; i++) { float y = -16 - i * 2.2f; if (i % 2 == 0) f.Ring(x, y, 1.1f, 0.7f, Iron28); else f.Bar(x, y - 0.8f, x, y + 0.8f, 0.45f, Iron28); } SkullR(f, x, -23 - l, s, d); }
            f.Stain((px, py) => py < -18 ? (float)(Math.Sin(px * 1.3 + py * 0.9) * 2 + Math.Cos(py * 1.7)) : 9f, new C32(74, 40, 24, 255), 0.45f, 0.8f, 0.8f); f.Ring(-8, 18.6f, 2.2f, 1.1f, IronD28).Ring(12, 18.6f, 2.2f, 1.1f, IronD28);
            return f;
        }
    }
}
