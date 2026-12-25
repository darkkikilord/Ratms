using System;
using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.29 — EL ARSENAL VIEJO, REPINTADO (los 24 «sí» de la página 10): metal gastado, óxido y sangre seca.
    ///  Cada dibujo recibe la forja ya colocada: de frente para el icono, tumbado para la mano. Lo que va entre
    ///  <c>Extra()</c> y <c>Extra(false)</c> solo sale en el icono. Lienzo de 84.
    /// </summary>
    public static partial class WeaponIcons
    {
        public const int GoreSize = 84;
        /// <summary>Las armas repintadas.</summary>
        private static readonly System.Collections.Generic.Dictionary<W, Func<F, F>> Gore = new System.Collections.Generic.Dictionary<W, Func<F, F>>
        {
            [W.Bazooka] = GBazooka, [W.Grenade] = GGrenade, [W.Dynamite] = GDynamite, [W.Shotgun] = GShotgun, [W.Bat] = GBat, [W.Flamethrower] = GFlamer, [W.MachineGun] = GMachineGun,
            [W.Mine] = f => GMine(f, true, false, true), [W.Anvil] = GAnvil, [W.GasCan] = GGasCan, [W.Molotov] = GMolotov, [W.Medkit] = GMedkit, [W.MysteryBox] = GMystery, [W.Roulette] = GRevolver, [W.Drill] = GDrill,
            [W.HolyCheese] = GHolyCheese, [W.RatBomb] = f => GRatBomb(f, -1), [W.RabidRat] = f => GRabid(f, -1), [W.GrannyRat] = f => GGranny(f, -1), [W.Hornets] = GNest, [W.Jetpack] = GJetpack, [W.Cart] = GCart,
            // 0.99.30 (WeaponIcons.Gore30)
            [W.Mortar] = GMortar, [W.Sniper] = GSniper, [W.Pistol] = GPistol, [W.Bow] = GBow, [W.RatCannon] = GCannon, [W.Blowtorch] = GTorch, [W.Bayonet] = GBayonet, [W.Shovel] = GShovel, [W.Prod] = GProd, [W.FirePunch] = GFist, [W.Plunger] = GPlunger, [W.Boomerang] = GBoomerang,
            [W.ClusterBomb] = GCluster, [W.Banana] = GBanana, [W.Kamikaze] = GKamikaze, [W.Limpet] = GLimpet, [W.Fireworks] = GFireworks, [W.Homing] = GHoming, [W.Magnet] = GMagnet, [W.Fan] = GFan, [W.Vacuum] = GVacuum, [W.Cheese] = GStink, [W.Glue] = GGlue, [W.Scales] = GScales,
        };

        public static bool Repainted(W id) => Gore.ContainsKey(id);
        /// <summary>El icono recortado y centrado, para que llene la casilla como los demás. Cuadrado.</summary>
        public static UnityEngine.Color32[] Framed(W id, out int side)
        {
            var f = Draw(id); var pic = f.Crop(f.Bake()); side = Math.Max(pic.w, pic.h) + 8; side += side & 1;
            var o = new UnityEngine.Color32[side * side]; int x0 = (side - pic.w) / 2, y0 = (side - pic.h) / 2;
            for (int y = 0; y < pic.h; y++) Array.Copy(pic.px, y * pic.w, o, (y0 + y) * side + x0, pic.w);
            return o;
        }

        private static readonly M WoodW = new M(112, 78, 48).Tex(1), WoodD = new M(74, 50, 34).Tex(1), Iron30 = new M(78, 82, 88, 0.92f, 1.1f).Tex(4), IronB = new M(48, 50, 56, 0.93f, 1.1f).Tex(4), Brass30 = new M(168, 128, 58, 0.9f, 1.1f).Tex(2), Tape = new M(58, 58, 60).Tex(3), Cloth = new M(150, 138, 114).Tex(3), ClothD = new M(104, 92, 76).Tex(3), WaxRed = new M(136, 44, 36, 0.95f).Tex(3), Bottle = new M(58, 78, 44, 0.84f), Moldy = new M(176, 142, 62).Tex(3), OldFur = new M(96, 88, 84).Tex(3), OldFurD = new M(62, 56, 56).Tex(3), Bald = new M(168, 128, 118).Tex(3);

        /// <summary>Rata de verdad, de perfil y a cuatro patas (mira a la derecha). Suelo en y = -14. <paramref name="step"/>: 0-3 andando, -1 quieta.</summary>
        private static void RealRat(F f, M fur, M dark, bool thin, int step)
        {
            void Leg(float hx, float hy, float x, M m, float r1, float r2, float off)
            {
                double a = (step / 4.0 + off) * 6.2832; float y = -13.2f; if (step >= 0) { x += 4.6f * (float)Math.Cos(a); y += 3f * Math.Max(0f, (float)Math.Sin(a)); }
                f.Bar(hx, hy, x, y, r1, m, r2); for (int i = 0; i < 3; i++) f.Bar(x, y - 0.2f, x + 3.4f - i * 0.4f, y - 0.8f + i * 0.5f, 0.5f, Bald, 0.25f);
            }
            float wag = step < 0 ? 0f : 3f * (float)Math.Sin(step * 1.5708);
            f.Bar(-20, -7, -29, -11, 1.5f, OldSkin, 1.1f).Bar(-29, -11, -36, -8 + wag, 1.1f, OldSkin, 0.6f).Bar(-36, -8 + wag, -39, -2 + wag, 0.6f, OldSkin, 0.2f);
            Leg(-10, -8, -8, dark, 2, 1.2f, 0.5f); Leg(12, -7, 14, dark, 1.7f, 1, 0f);
            f.Poly(fur, 6, -23, -6, -21, 3, -13, 9, -2, 10, 8, 8.4f, 14, 7, 20, 6, 27, 1, 32, -3, 31, -5.4f, 24, -6.6f, 16, -8, 8, -11.6f, -4, -12.4f, -18, -11.6f);
            f.Ell(-13, -5, 8, 7.6f, fur, 5); Leg(-14, -9, -10, fur, 2.2f, 1.2f, 0f); Leg(9, -7, 8, fur, 2, 1.1f, 0.5f);
            if (thin) for (int i = 0; i < 6; i++) f.Bar(-4 + i * 2.5f, 5 - i * 0.3f, -3 + i * 2.7f, -6, 0.34f, dark, 0.16f, false);
            for (int i = 0; i < 26; i++) { float x = -20 + i * 1.9f; f.Bar(x, 5.4f - Math.Abs(i - 9) * 0.22f - i * 0.1f, x - 1.8f, 3.6f - i % 3 - Math.Abs(i - 9) * 0.22f, 0.26f, dark, 0.1f, false); }
            f.Ell(14.6f, 9, 3.6f, 4.4f, dark, 1.2f).Ell(15, 9, 2.3f, 3, OldSkin, 1, false).Ell(23.6f, 1.6f, 1.2f, 1.1f, Dark, 0.7f, false).Dot(23.9f, 2, OldBone, 3, 1).Ell(31.8f, -3, 1.3f, 1.1f, Pink, 0.6f);
            for (int i = 0; i < 3; i++) f.Bar(29.6f, -4, 34 + i, -6.4f - i * 1.5f + 1, 0.16f, OldBone, 0.08f, false);
            f.Poly(OldBone, 0.3f, 28.6f, -5.6f, 30.4f, -5.6f, 29.6f, -8.8f);
        }

        // ---------------------------------------------------------------- las de siempre
        public static F GBazooka(F f)
        {
            f.At(0, 0, 32);
            f.Bar(-6, -5, -9, -13, 2, Rubber, 1.8f).Bar(9, -5, 7, -13, 2, Rubber, 1.8f).Box(1, -7, 15, 3, IronB, 0.6f, 1);
            f.Lathe(-36, 34, 0, x => x < -29 ? 5 + (-29 - x) * 0.42f : x > 27 ? 5 + (x - 27) * 0.34f : 5, OliveW).Box(-16, 0, 6, 11, Tape, 0.8f, 1.4f).Box(-12, 0.4f, 3, 11, Cloth, 0.8f, 1).Box(19, 0, 2.4f, 11, HazW, 0.3f, 1);
            f.Ell(34.4f, 0, 2, 6.6f, Dark, 1, false).Bar(3, 5, 3, 10, 0.9f, IronB).Box(4, 10, 9, 3.4f, IronB, 0.8f, 1.2f).Ell(8.6f, 10, 0.9f, 1.4f, GlowR, 0.8f, false).Bar(-20, -5, -4, -8, 0.5f, Rope, 0.5f);
            f.Weather(3, 1.1f, 0.9f, 1); f.At(0, 0, 32).Stencil("SIN GARANTIA", 5, 1, 3.4f, InkW, 0.9f, 0.13f, 0.25f); for (int i = 0; i < 6; i++) f.Stencil("I", -26 + i * 1.7f, 0, 3.4f, InkW, 0.85f, 0.12f); return f.Blooded(31, 1, 3.4f, 5, 0.9f).Blooded(-7, -11, 2, 8, 0.8f);
        }
        public static F GGrenade(F f)
        {
            f.At(0, 0, 40);
            f.Lathe(-34, 10, 0, x => 2.7f + (x < -30 ? 0.7f : 0) + 0.25f * (float)Math.Sin(x * 0.4f), WoodW).Lathe(8, 31, 0, x => x < 10 ? 5.4f : x > 29 ? 6 : 7.4f, OliveW).Lathe(5.6f, 9, 0, x => 4.4f, IronB).Lathe(30.4f, 32.4f, 0, x => 4, IronB);
            for (int i = 0; i < 3; i++) f.Bar(12 + i * 6.2f, 7, 12 + i * 6.2f, -7, 0.3f, Dark, 0.3f, false); for (int i = 0; i < 7; i++) f.Bar(-20 + i * 1.5f, 3, -19 + i * 1.5f, -3, 0.55f, Tape, 0.55f);
            f.Bar(-33, -1, -38, -6, 0.45f, Rope, 0.4f).Ring(-39, -8, 1.8f, 0.7f, Steel);
            foreach (var (x, y, d) in new[] { (15f, 8.4f, 80f), (21f, 8.4f, 95f), (26f, 8f, 72f) }) { f.At(0, 0, 40); f.Bar(x, y - 1.6f, x + (float)Math.Cos(d / 57.3) * 5, y + 4, 0.7f, Rust, 0.2f); }
            f.At(); f.Weather(6, 1.2f, 0.9f, 1.1f); f.At(0, 0, 40).Stencil("TIRAR LEJOS", 20, 1.6f, 2.5f, InkW, 0.9f, 0.14f, 0.2f); return f.Blooded(28, -2, 3, 4, 0.9f).Blooded(-14, 0, 2, 9, 0.85f);
        }
        public static F GDynamite(F f)
        {
            f.At(0, -3, -8);
            f.Bar(2, 20, 6, 27, 0.6f, Rope, 0.5f).Bar(6, 27, 3, 32, 0.5f, Rope, 0.3f).Extra().Fire(3, 32, 4, 7, 1).Extra(false);
            foreach (float x in new[] { -9.6f, 9.6f }) f.Box(x, 0, 10, 38, WaxRed, 2, 4).Ell(x, 19, 5, 1.8f, Carton, 1); foreach (float x in new[] { 0f }) f.Box(x, -1, 10.6f, 40, WaxRed, 2, 4).Ell(x, 19, 5.2f, 1.9f, Carton, 1).Ell(x, 19.2f, 1.2f, 0.6f, Dark, 0.5f, false);
            f.Box(0, 9, 32, 5, Tape, 0.6f, 1.6f).Box(0.6f, -11, 32, 5.4f, Tape, 0.6f, 1.6f);
            // Un despertador de los de verdad, atado
            f.Ell(0, -1, 7.6f, 7.6f, Brass30, 1.6f).Ell(0, -1, 6, 6, OldBone, 1, false).Bar(0, -1, 0, 3.4f, 0.5f, Dark, 0.3f, false).Bar(0, -1, 3, 0.6f, 0.5f, Dark, 0.3f, false).Ell(-5, 7.4f, 2.4f, 2, Brass30, 1).Ell(5, 7.4f, 2.4f, 2, Brass30, 1); for (int i = 0; i < 12; i++) f.Ell(C29(i * 30) * 4.9f, -1 + S29(i * 30) * 4.9f, 0.4f, 0.4f, Dark, 0.3f, false);
            f.Bar(6, -4, 13, -8, 0.6f, new M(150, 40, 34), 0.6f).Bar(13, -8, 11, 6, 0.6f, new M(150, 40, 34), 0.6f).Bar(-6, -5, -12, -3, 0.6f, new M(50, 66, 110), 0.6f).Bar(-12, -3, -10, 14, 0.6f, new M(50, 66, 110), 0.6f);
            f.At(); f.Weather(4, 1.3f, 0.4f, 0); f.At(0, -3, -8).Stencil("TNT", -9.6f, -16.2f, 2.5f, InkK, 0.8f, 0.15f, 0.25f).Stencil("ADIOS", 9.6f, -16.2f, 2.1f, InkK, 0.8f, 0.15f, 0.25f); return f.Blooded(10, 6, 3, 7, 0.75f);
        }
        public static F GShotgun(F f)
        {
            f.At(0, 0, 32);
            f.Poly(WoodW, 3, -8, 3.4f, -14, 2.6f, -26, -4, -34, -12, -31, -16, -26, -15, -18, -7.6f, -10, -4, -6, -3.6f).Ring(-3.4f, -4.6f, 3.4f, 1.2f, IronB, 170, 370).Bar(-3, -3, -4, -6, 0.6f, Steel, 0.4f);
            f.Lathe(-2, 29, 2.6f, x => 2.3f + (x > 27 ? 0.3f : 0), Iron30).Lathe(-2, 29, -1.6f, x => 2.3f + (x > 27 ? 0.3f : 0), Iron30).Ell(29, 2.6f, 1, 1.9f, Dark, 0.6f, false).Ell(29, -1.6f, 1, 1.9f, Dark, 0.6f, false).Box(-5, 0.4f, 11, 8.4f, IronB, 1.6f, 2).Bar(-7, 5, -10, 7.6f, 1, Steel, 0.6f).Bar(-4, 5, -7, 8, 1, Steel, 0.6f);
            f.Poly(WoodW, 2, 3, -3, 16, -3, 15, -7, 5, -7.4f); for (int i = 0; i < 6; i++) f.Bar(-21 + i * 1.5f, -2 + i * 1.1f, -18.6f + i * 1.5f, -9 + i * 1.1f, 0.6f, Cloth, 0.6f);
            f.Extra(); f.At(); foreach (var (x, y, d) in new[] { (15f, -18f, 20f), (22f, -24f, -35f) }) { f.At(x, y, d); f.Lathe(-5, 3, 0, u => 2.3f, WaxRed).Lathe(-7, -4, 0, u => u < -6.4f ? 2.8f : 2.5f, Brass30); }
            f.Extra(false); f.At(); f.Weather(8, 1.2f, 1, 0.9f); f.At(0, 0, 32).Stencil("HOLA", 12, 2.8f, 2.6f, InkW, 0.8f, 0.14f, 0.3f); for (int i = 0; i < 7; i++) f.Stencil("I", 5 + i * 1.3f, -5, 2.4f, InkK, 0.85f, 0.12f); return f.Blooded(27, 1, 3.6f, 3, 0.95f).Blooded(14, -5, 2, 9, 0.7f);
        }
        public static F GBat(F f)
        {
            f.At(0, 0, 45);
            f.Lathe(-40, 36, 0, x => x < -37 ? 3.4f : x < -14 ? 2.1f : 2.1f + (float)Math.Pow(Math.Min(1, (x + 14) / 36f), 1.3) * 4.4f - (x > 32 ? (x - 32) * (x - 32) * 0.22f : 0), WoodW);
            for (int i = 0; i < 10; i++) f.Bar(-34 + i * 1.8f, 2.4f, -33 + i * 1.8f, -2.4f, 0.8f, i % 3 == 0 ? Cloth : Tape, 0.8f);
            foreach (var (x, y, u, v) in new[] { (12f, 5f, 9f, 13f), (20f, 5.6f, 22f, 14f), (28f, 6f, 32f, 14f), (15f, -5f, 12f, -13f), (25f, -6f, 27f, -14f), (34f, 2f, 42f, 5f) }) f.Bar(x, y, u, v, 0.8f, Rust, 0.3f).Ell(x, y, 1.2f, 0.8f, Iron30, 0.6f);
            for (int k = 0; k < 4; k++) { float x = 8 + k * 7; f.Bar(x, 5 + k * 0.4f, x + 4, -5 - k * 0.4f, 0.4f, Steel, 0.4f); for (int i = 0; i < 4; i++) f.Bar(x + i * 1.2f - 0.6f, 4 - i * 2.6f + 1, x + i * 1.2f + 1, 4 - i * 2.6f - 1, 0.24f, Steel, 0.12f); }
            f.Poly(OldBone, 0.5f, 22, 1.6f, 24.4f, 2, 24, -1.6f, 22.8f, -1.4f).Bar(-4, 1, 6, 2, 0.24f, Dark, 0.1f, false).Bar(0, -1, 9, -1.4f, 0.2f, Dark, 0.1f, false);
            f.At(); f.Weather(5, 1.2f, 0.4f, 0); f.At(0, 0, 45); return f.Blooded(28, 0, 6, 3, 1).Blooded(17, 1, 3.6f, 7, 0.95f).Blooded(36, 2, 2.4f, 11, 0.95f).Blooded(-20, 0, 1.6f, 15, 0.7f);
        }
        public static F GFlamer(F f)
        {
            f.At();
            f.Extra(); foreach (float x in new[] { -24f, -11f }) { f.At(x, -4, 90); f.Lathe(-20, 17, 0, u => u < -17 ? 6.2f - (-17 - u) * 0.7f : u > 12 ? 6.2f - (u - 12) * (u - 12) * 0.16f : 6.2f, x < -20 ? RustOr : RedW).Lathe(16, 21, 0, u => 1.5f, Brass30).Box(-8, 0, 2, 13, Iron30, 0.3f, 1).Box(8, 0, 2, 13, Iron30, 0.3f, 1); }
            f.At(); f.Bar(-24, 17, -17.6f, 20, 1, Brass30, 1).Bar(-17.6f, 20, -11, 17, 1, Brass30, 1).Ell(-17.6f, 20, 2.4f, 2.4f, RedW, 1.2f);
            f.Bar(-11, -20, 0, -27, 1.6f, Rubber, 1.6f).Bar(0, -27, 9, -20, 1.6f, Rubber, 1.6f).Bar(9, -20, 9, -9, 1.6f, Rubber, 1.6f);
            f.Extra(false); f.At(14, 1, 38); f.Lathe(-10, 21, 0, u => u > 15 ? 3.4f : 2, IronB).Lathe(-13, -5, 0, u => 3, Iron30).Bar(-8, -3, -10, -10, 1.8f, WoodW, 1.6f).Bar(4, -2, 3, -7, 1.6f, WoodW, 1.4f).Bar(6, 2.6f, 20, 4.4f, 0.6f, Brass30, 0.6f); for (int i = 0; i < 4; i++) f.Ell(8 + i * 2, 0, 0.6f, 0.9f, Dark, 0.4f, false); f.Fire(23.6f, 4, 4, 8, 1);
            f.At(); f.Weather(7, 1.3f, 1.4f, 1.2f); f.At(-11, -4, 90).Stencil("NO FUMAR", -1, 1, 3.2f, InkW, 0.9f, 0.14f, 0.3f); f.At(); return f.Blooded(-22, -12, 3, 5, 0.8f).Blooded(6, -6, 1.8f, 8, 0.8f);
        }
        public static F GMachineGun(F f)
        {
            f.At(0, 2, 30);
            f.Poly(WoodW, 3, -12, 3, -20, 2, -36, -2, -37, -11, -31, -11, -20, -4, -12, -3).Box(-3, 0.4f, 20, 7.4f, IronB, 1, 2).Lathe(6, 28, 1, x => 3.2f, Iron30).Lathe(27, 35, 1, x => 1.6f + (x > 33 ? 0.7f : 0), IronB); for (int r = 0; r < 2; r++) for (int i = 0; i < 6; i++) f.Ell(9.4f + i * 3.2f, 2.4f - r * 2.8f, 1, 0.7f, Dark, 0.5f, false);
            f.Bar(-9, -3, -11, -11, 2.2f, WoodW, 2).Ring(-5, -5, 2.8f, 1, IronB, 170, 370).Ell(4, -9, 8.4f, 8.4f, IronB, 2.4f).Ell(4, -9, 5, 5, Iron30, 1.4f, false).Ell(4, -9, 1.4f, 1.4f, Dark, 0.8f, false).Bar(-8, 4, -8, 7.4f, 0.8f, Steel).Bar(29, 3, 29, 6.4f, 0.6f, IronB);
            f.Bar(-14, -3, -15, -14, 0.24f, Steel, 0.24f).Ell(-15, -16, 1.7f, 2.4f, Steel, 0.8f).Ell(-17.4f, -14.6f, 1.6f, 2.3f, Steel, 0.8f);
            f.At(); f.Weather(9, 1.2f, 1, 1.2f); f.At(0, 2, 30).Stencil("RATATATA", -2.6f, 0.8f, 2.5f, InkW, 0.85f, 0.14f, 0.25f); for (int i = 0; i < 9; i++) f.Stencil("I", -31 + i * 1.5f, -5 + i * 0.4f, 2.6f, InkK, 0.85f, 0.12f); return f.Blooded(32, 1, 2.8f, 4, 0.9f).Blooded(6, -12, 2.8f, 8, 0.8f);
        }
        /// <param name="dirt">con su montón de tierra (en la partida va aparte)</param>
        public static F GMine(F f, bool lit, bool pressed, bool dirt)
        {
            f.At(0, -4);
            f.Poly(IronB, 4, -32, -7, -26, 3, 26, 3, 32, -7, 26, -12, -26, -12).Poly(OliveW, 6, -24, 2, -18, 11, 18, 11, 24, 2).Box(0, 1, 52, 2.6f, Iron30, 0.6f, 1); for (int i = 0; i < 9; i++) f.Ell(-26 + i * 6.5f, -4.4f, 1.1f, 1.1f, Rust, 0.8f);
            foreach (var (x, d) in new[] { (-13f, -22f), (-5f, -8f), (5f, 8f), (13f, 22f) }) { f.At(x, 6, d); float up = pressed ? 8 : 14; f.Bar(0, 3, 0, up, 1, Rust, 0.8f).Ell(0, up + 1, 1.7f, 1.2f, IronB, 0.8f); }
            f.At(0, -4); f.Ell(0, 12, 5.4f, 2.8f, IronB, 1.4f).Ell(0, 13.6f, 2.6f, 2, lit ? GlowR : new M(92, 22, 18), 1.2f); f.Bar(-22, 0, -31, 9, 0.35f, Steel, 0.35f).Bar(-31, 9, -38, 8, 0.35f, Steel, 0.35f);
            if (dirt) f.Extra().Poly(Dirt, 3, -38, -14, -30, -9, -16, -11, 0, -8.6f, 14, -11, 28, -9, 38, -14, 30, -18, -30, -18).Bar(18, -9, 25, -6, 0.9f, OldBone, 0.8f).Ell(25.6f, -5.4f, 1.4f, 1.2f, OldBone, 0.7f).Extra(false);
            f.At(); f.Weather(11, 1.4f, 1.8f, 1.3f); f.At(0, -4).Stencil("PISAME", 0, 5.4f, 4.4f, InkW, 0.9f, 0.13f, 0.3f); return f.Blooded(17, 5, 3.4f, 5, 0.95f).Blooded(-21, -6, 3, 9, 0.9f);
        }
        public static F GAnvil(F f)
        {
            f.At(0, 2);
            f.Poly(CastIron, 5, -36, 12, -30, 6, -16, 0, -9, -3, -7, -12, -18, -17, -20, -24, 20, -24, 18, -17, 9, -12, 10, -3, 16, 0, 26, 2, 27, 14, -30, 14).Box(10, 12.6f, 33, 3.6f, Iron30, 0.6f, 1.2f).Ell(20, 13.6f, 1.8f, 0.7f, Dark, 0.5f, false);
            f.Bar(-3, 13, 2, 9, 0.3f, Dark, 0.2f, false).Bar(2, 9, 0, 5, 0.26f, Dark, 0.12f, false); f.Poly(OldFur, 1, -12, -21, -4, -20.4f, 2, -23, 8, -24.4f, -14, -24.6f).Bar(3, -23, 13, -26, 0.9f, OldSkin, 0.6f).Bar(13, -26, 19, -23.6f, 0.6f, OldSkin, 0.2f);
            f.At(); f.Weather(13, 1.4f, 1.3f, 0); f.At(0, 2).Stencil("1 TONELADA", 3, 6.4f, 4.2f, InkW, 0.8f, 0.13f, 0.4f); return f.Blooded(-6, -21, 6, 3, 1).Blooded(8, -20, 4.4f, 9, 0.95f).Blooded(16, 9, 3, 14, 0.85f);
        }
        public static F GGasCan(F f)
        {
            f.At(0, -2, 90);
            f.Lathe(-28, 20, 0, x => x < -25 ? 13 - (-25 - x) * 0.6f : x > 14 ? 13 - (x - 14) * (x - 14) * 0.17f : 13 + (Math.Abs(x - 6) < 0.8f || Math.Abs(x + 16) < 0.8f ? 0.8f : 0), new M(82, 98, 62, 0.94f).Tex(4)).Lathe(18, 26, 0, x => 3.4f, Brass30);
            f.At(0, -2); f.Ring(0, 27, 6, 1.6f, RustOr).Bar(-6, 27, 6, 27, 0.9f, RustOr).Bar(4, 22, 12, 24, 1.2f, Iron30, 1).Bar(-12, 16, -15, 9, 0.2f, Dark, 0.1f, false);
            f.At(); f.Weather(10, 1.4f, 1.7f, 1.3f); f.At(0, -2); f.Band(200, 0, InkY); SkullR(f, 0, 3, 1.5f, 0); f.Stencil("RESPIRA", 0, -18, 3.3f, InkW, 0.9f, 0.13f, 0.3f);
            f.Stain((x, y) => (float)Math.Sqrt((x - 9) * (x - 9) * 1.6f + (y - 14) * (y - 14)) - 2.2f, new UnityEngine.Color32(150, 190, 60, 255), 0.8f, 0.6f, 0.8f).Stain((x, y) => Math.Abs(x - 9.6f) - 0.7f + (y > 13 || y < -8 ? 9 : 0), new UnityEngine.Color32(140, 176, 60, 255), 0.7f, 0.4f, 0.7f); return f.Blooded(-8, -8, 3.4f, 6, 0.85f);
        }
        public static F GMolotov(F f)
        {
            f.At(-2, -5, 72);
            f.Lathe(-26, 28, 0, x => x < -23 ? 9 : x < 4 ? 9.6f : x < 13 ? 9.6f - (x - 4) * 0.7f : 3.1f + (x > 25 ? 0.7f : 0), Bottle).Poly(new M(120, 74, 26, 0.86f), 5, -24, 7.4f, -2, 7.4f, -5, -7.8f, -24, -7.6f);
            f.Box(-12, 0, 16, 15, Cloth, 0.4f, 1.4f).Poly(ClothD, 1.4f, 24, 3.6f, 33, 5.6f, 36, 1, 33, -5, 24, -3.4f).Bar(31, 3, 27, 10, 1.4f, ClothD, 0.6f); f.Bar(-20, 6, 2, 6.6f, 0.6f, White, 0.3f, false);
            f.At(); f.Fire(9, 27, 11, 14, 2); f.Weather(6, 1.3f, 0, 0); f.At(-2, -5, 72); SkullR(f, -7, -13, 0.8f, -18); f.At(-2, -5, -18).Stencil("RESERVA", 0, -18, 2.1f, InkK, 0.9f, 0.15f, 0.2f); f.At(-2, -5, 72); return f.Blooded(-18, 4, 2.6f, 4, 0.9f).Blooded(30, -2, 2.4f, 9, 0.8f);
        }
        public static F GMedkit(F f)
        {
            f.At(0, -3);
            f.Ring(0, 18, 7, 2.2f, IronB, 0, 180).Box(0, 0, 58, 38, Enamel, 3, 4).Box(0, 3, 58, 1, Dark, 0.2f, 0.5f, false).Box(-17, 4, 6, 7, Brass30, 0.8f, 1.2f).Box(17, 4, 6, 7, Brass30, 0.8f, 1.2f);
            f.Extra().Poly(Cloth, 1.6f, 20, 3, 27, 3, 29, -10, 25, -23, 20, -26, 23, -12).Extra(false).Bar(-22, 18, -34, 26, 1.7f, WoodW, 1.6f); f.At(-14, 12, 143); f.At(0, -3); f.Poly(Steel, 0.6f, -20, 16, -8, 8, -6, 12, -18, 21);
            f.At(); f.Weather(12, 1.4f, 1.6f, 1.3f); f.At(0, -3); f.Stain((x, y) => Math.Min(Math.Max(Math.Abs(x) - 3.6f, Math.Abs(y + 6) - 10), Math.Max(Math.Abs(x) - 10, Math.Abs(y + 6) - 3.6f)), new UnityEngine.Color32(132, 20, 20, 255), 0.95f, 0.3f, 0.9f).Stencil("CADUCO EN 1987", 5, 11.4f, 2.6f, InkK, 0.8f, 0.14f, 0.25f).Stencil("CONTIENE", -19, -6, 2.1f, InkK, 0.75f, 0.14f, 0.2f).Stencil("GENTE", -20, -10, 2.8f, InkR, 0.8f, 0.14f, 0.2f); return f.Blooded(3, -12, 3.4f, 5, 0.9f).Blooded(24, -18, 3.4f, 7, 1).Blooded(-12, 12, 2.6f, 12, 0.9f);
        }
        public static F GMystery(F f)
        {
            f.At(0, -3);
            f.Box(0, 0, 48, 42, WoodD, 1, 3); for (int i = 0; i < 5; i++) f.Box(0, 16.6f - i * 8.3f, 47, 7.6f, WoodW, 0.6f, 1.4f); f.Box(-20.6f, 0, 6, 44, WoodD, 0.6f, 1.6f).Box(20.6f, 0, 6, 44, WoodD, 0.6f, 1.6f);
            // Una tabla rota por la que asoma algo
            f.Poly(Night, 1, 4, 13, 15, 11.6f, 16, 5.6f, 11, 4, 3, 6).Bar(9, 9, 14, 6, 1.4f, OldSkin, 1.1f); for (int i = 0; i < 3; i++) f.Bar(13.6f, 6.4f, 17 + i * 0.6f, 2.4f + i * 1.8f, 0.6f, OldSkin, 0.4f).Bar(17 + i * 0.6f, 2.4f + i * 1.8f, 18.4f + i * 0.4f, 0.4f + i * 1.8f, 0.4f, OldBone, 0.12f);
            for (int i = 0; i < 11; i++) { float x = -23 + i * 4.6f; f.Ring(x, -13 + (i % 2) * 0.8f, 2.2f, 1, Iron30); } f.Box(0, -14, 8, 8, Brass30, 1, 1.6f).Ring(0, -9, 2.8f, 1.1f, Steel, 0, 180).Ell(0, -14, 1.1f, 1.1f, Dark, 0.6f, false).Bar(0, -14, 0, -16.4f, 0.6f, Dark, 0.4f, false);
            foreach (float x in new[] { -20.6f, 20.6f }) foreach (float y in new[] { 17f, -18f, 0f }) f.Ell(x, y, 1, 1, Rust, 0.7f);
            f.At(); f.Weather(15, 1.4f, 1, 0); f.At(0, -3).Stencil("?", -8, 4.6f, 16, new UnityEngine.Color32(26, 14, 10, 255), 0.95f, 0.12f, 0.6f); f.Blooded(12, 3.4f, 3, 5, 1); return f.Blooded(-12, -19, 3.4f, 9, 0.95f);
        }
        public static F GRevolver(F f)
        {
            f.At(0, 3, 14);
            f.Poly(OldBone, 3, -11, -1, -20, -4, -26, -20, -23, -24, -14, -23, -10, -10, -6, -6).Lathe(4, 34, 3.6f, x => 2.7f + (x > 32 ? 0.4f : 0), Iron30).Box(18, 0, 26, 2.2f, IronB, 0.8f, 1).Poly(IronB, 2.4f, -13, 6, -9, 9, 6, 9, 7, -5, -7, -6, -12, -2).Ell(34.4f, 3.6f, 0.9f, 1.8f, Dark, 0.6f, false);
            f.Lathe(-7, 5, 1.6f, x => x > 3.6f ? 5.2f : 6.2f, Iron30); for (int i = 0; i < 3; i++) f.Bar(-3, 5.4f - i * 3.8f, 3.6f, 5.4f - i * 3.8f, 0.8f, Dark, 0.5f, false); f.Bar(-11, 7, -17, 11, 1.3f, Steel, 0.9f).Bar(31, 6, 31, 8.4f, 0.7f, IronB, 0.4f).Ring(-3, -7.6f, 3.6f, 1.2f, IronB, 170, 370).Bar(-3, -5, -4, -9, 0.6f, Steel, 0.4f);
            f.At(); f.Weather(17, 1.2f, 0.9f, 1); f.At(0, 3, 14); SkullR(f, -17.6f, -13, 0.66f, -16); f.Stencil("TE TOCA", 18, 4, 2.7f, InkW, 0.85f, 0.14f, 0.25f); return f.Blooded(31, 3, 3.4f, 5, 1).Blooded(-13, -20, 2.4f, 8, 0.85f);
        }
        public static F GDrill(F f)
        {
            f.At(0, 0);
            f.Bar(-20, 28, 20, 28, 2, IronB).Bar(-20, 28, -11, 28, 2.8f, Rubber, 2.8f).Bar(20, 28, 11, 28, 2.8f, Rubber, 2.8f).Bar(20, 30, 14, 33, 0.8f, Steel, 0.6f).Bar(8, 22, 20, 14, 1.8f, Rubber, 1.8f).Bar(20, 14, 26, -2, 1.8f, Rubber, 1.8f);
            f.Box(0, 13, 18, 28, HazW, 3, 4).Box(0, 21, 21, 4, IronB, 0.6f, 1.2f).Box(0, 3, 21, 4, IronB, 0.6f, 1.2f); for (int i = 0; i < 4; i++) f.Bar(-6, 16 - i * 2.4f, 6, 16 - i * 2.4f, 0.6f, Dark, 0.6f, false); f.Box(0, -5, 12, 12, Iron30, 1.6f, 2.4f).Box(0, -12, 7, 4, IronB, 0.6f, 1.2f).Poly(Steel, 2, -2.8f, -13, 2.8f, -13, 2.4f, -29, 0, -35, -2.4f, -29); f.Bar(-1, -14, -1, -30, 0.4f, White, 0.2f, false);
            f.At(); f.Weather(8, 1.3f, 1.5f, 1.3f); f.At().Stencil("VECINOS", 0, 8.2f, 2.3f, InkK, 0.9f, 0.14f, 0.2f); return f.Blooded(0, -28, 4, 4, 1).Blooded(5, 16, 3, 9, 0.8f).Blooded(-4, -4, 2.4f, 13, 0.8f);
        }
        public static F GHolyCheese(F f)
        {
            f.At(0, -4);
            f.Ell(0, 0, 25, 23, Moldy, 10); foreach (var (x, y, r) in new[] { (-14f, 9f, 3.4f), (13f, 12f, 2.6f), (16f, -6f, 4f), (-16f, -8f, 2.8f), (-5f, -16f, 3.4f), (7f, -14f, 2f) }) f.Ell(x, y, r, r * 0.86f, new M(92, 62, 30).Tex(3), 1.4f, false).Ell(x + 0.4f, y - 0.5f, r * 0.7f, r * 0.6f, Dark, 1, false);
            foreach (var (x, y, r) in new[] { (-20f, 2f, 4f), (19f, 7f, 3f), (10f, -19f, 4f) }) f.Ell(x, y, r, r * 0.7f, Mould, 1.6f, false);
            // La cruz, de hierro y clavada con saña
            f.Box(0, -0.6f, 6.4f, 27, CastIron, 0.8f, 1.8f).Box(0, 4, 21, 6.4f, CastIron, 0.8f, 1.8f); foreach (var (x, y) in new[] { (-8f, 4f), (8f, 4f), (0f, 10f), (0f, -11f) }) f.Ell(x, y, 1.3f, 1.3f, Steel, 1);
            // Corona de alambre y dos velas
            for (int i = 0; i < 26; i++) f.Bar(C29(i * 14) * 17, 23 + S29(i * 14) * 4.4f, C29(i * 14 + 30) * 17, 23 + S29(i * 14 + 30) * 4.2f + (i % 2) * 0.9f, 0.5f, Steel, 0.5f); for (int i = 0; i < 13; i++) f.Bar(C29(i * 28) * 17, 23 + S29(i * 28) * 4.4f, C29(i * 28) * 19.6f, 25.4f + S29(i * 28) * 5 - i % 2 * 3, 0.4f, Steel, 0.1f);
            f.At(); f.Weather(6, 1.4f, 0.4f, 0); f.At(0, -4); return f.Blooded(-8, 2, 2.6f, 4, 1).Blooded(8, 2.4f, 2.6f, 7, 1).Blooded(0, -13, 3, 11, 1).Blooded(-13, 19, 2, 15, 0.95f);
        }
        public static F GRatBomb(F f, int step)
        {
            f.At(0, -6); RealRat(f, OldFur, OldFurD, false, step);
            for (int i = 0; i < 4; i++) { f.At(-11 + i * 5.6f, 7, 96); f.Box(-3, 0, 17, 5, WaxRed, 1.2f, 2).Ell(5.4f, 0, 0.8f, 2.2f, Carton, 0.6f, false); } f.At(0, -6); f.Poly(Tape, 1.4f, -15, 6, 10, 5.4f, 10, 1.6f, -15, 2).Bar(-10, 2, -11, -11, 1.3f, Tape, 1.3f).Bar(5, 2, 6, -10, 1.3f, Tape, 1.3f);
            f.Box(-2, 15, 8, 5, IronB, 0.8f, 1.2f).Ell(0, 15.4f, 1, 1, GlowR, 0.8f, false).Bar(-6, 15, -11, 12, 0.5f, new M(150, 40, 34), 0.5f).Bar(2, 14, 7, 12, 0.5f, new M(50, 66, 110), 0.5f).Bar(-4, 17.4f, -5, 23, 0.3f, Steel, 0.3f);
            f.At(); f.Weather(4, 1.3f, 0.4f, 0); return f.Blooded(14, -8, 2.6f, 5, 0.85f).Blooded(-17, -9, 2.6f, 9, 0.7f);
        }
        public static F GRabid(F f, int step)
        {
            f.At(0, -5); RealRat(f, OldFurD, new M(36, 32, 34).Tex(3), true, step);
            f.Poly(Meat, 1.2f, -10, 6, -3, 7.6f, 2, 4, -4, 1.4f, -11, 2); for (int i = 0; i < 3; i++) f.Bar(-7 + i * 2.8f, 6.4f, -7.6f + i * 2.8f, 2.6f, 0.5f, OldBone, 0.4f, false); f.Poly(Bald, 1, 5, 7, 10, 7, 11, 3, 6, 3.4f);
            f.Poly(Maw, 0.8f, 20, -4.4f, 31, -5, 27, -11.6f, 19, -9).Bar(18.6f, -8.6f, 27.6f, -12, 1.5f, OldFurD, 1).Poly(OldBone, 0.3f, 28, -5, 30, -5, 29.2f, -9.6f).Poly(OldBone, 0.3f, 25.6f, -11.4f, 27, -11.6f, 27.4f, -7.4f); f.Ell(23.6f, 1.6f, 1.7f, 1.5f, GlowR, 1, false).Bar(20.6f, 4, 26, 2.4f, 0.6f, Dark, 0.4f, false);
            foreach (var (x, y, r) in new[] { (26f, -13f, 1.8f), (28f, -15.4f, 1.3f), (24f, -12.6f, 1.4f), (27f, -18f, 0.8f) }) f.Ell(x, y, r, r, new M(196, 198, 186, 0.9f), r * 0.7f); f.Ell(15.6f, 11.4f, 1.6f, 1.6f, Night, 0.6f, false);
            f.At(); f.Weather(9, 1.4f, 0, 0); return f.Blooded(-5, -2, 3, 5, 0.95f).Blooded(27, -14, 2.8f, 8, 0.95f);
        }
        public static F GGranny(F f, int step)
        {
            f.At(0, -6); RealRat(f, Bald, OldSkin, true, step);
            // Toquilla de luto, moño ralo y gafas rajadas
            f.Poly(new M(52, 44, 58).Tex(3), 3, -19, 5, -12, 11.6f, 1, 12.6f, 11, 9, 9, 2, 5, -7, -3, -3, -11, -9, -19, -3); for (int i = 0; i < 12; i++) f.Bar(-18 + i * 2.2f, -4 + (i % 3) * 1.3f, -18.4f + i * 2.2f, -9 + (i % 3) * 1.3f, 0.26f, new M(72, 62, 78), 0.12f, false);
            f.Ell(11, 13, 3.6f, 3, new M(150, 148, 144).Tex(3), 1.6f); for (int i = 0; i < 6; i++) f.Bar(12, 11, 18 + i, 9.4f - i * 1.1f, 0.2f, new M(150, 148, 144), 0.1f, false); f.Ring(23.6f, 1.6f, 3, 0.7f, Brass30).Ring(29, -0.6f, 2.2f, 0.6f, Brass30, 0, 360).Bar(20.6f, 2.4f, 14, 5, 0.4f, Brass30, 0.4f).Bar(22, 3.4f, 25, 0, 0.2f, White, 0.1f, false);
            // Lo que esconde debajo
            for (int i = 0; i < 3; i++) { f.At(-8 + i * 4.6f, -10, 80); f.Box(0, 0, 9, 4, WaxRed, 1, 1.6f); } f.At(0, -6); f.Box(-3.4f, -4.6f, 16, 1.6f, Tape, 0.4f, 0.8f).Bar(1, 0, -4, 7, 0.4f, Rope, 0.3f).Fire(-5, 8, 3, 5, 0); float cane = step < 0 ? 0f : 2.5f * (float)Math.Cos(step * 1.5708); f.Bar(27 + cane, -13.6f, 34, 14, 1, WoodW, 1).Ring(31.4f, 14.4f, 2.8f, 1.5f, WoodW, 0, 180);
            f.At(); f.Weather(7, 1.3f, 0, 0); return f.Blooded(28, -11, 2, 5, 0.8f);
        }
        public static F GBarrel(F f)
        {
            f.At(0, 0, 90);
            f.Lathe(-29, 27, 0, x => 21 + (Math.Abs(x - 26) < 1.2f || Math.Abs(x + 28) < 1.2f || Math.Abs(x - 9) < 1.1f || Math.Abs(x + 10) < 1.1f ? 1.2f : 0) - (x > 12 && x < 24 ? 0.7f : 0), RedW);
            f.At(); f.Ell(0, 27.6f, 20.4f, 3.4f, IronB, 1.6f).Ell(-7, 28, 2.6f, 0.9f, Brass30, 0.7f).Ell(9, 27.6f, 3, 1, Dark, 0.6f, false).Extra().Fire(9, 28, 5, 9, 1).Extra(false); f.Ell(-9, -3, 2, 1.8f, Dark, 0.8f, false).Ell(6, 17, 1.6f, 1.5f, Dark, 0.8f, false);
            f.Weather(14, 1.4f, 2, 1.4f); f.At().Stencil("INFLAMABLE", 0, 0, 3.7f, InkW, 0.9f, 0.13f, 0.35f).Stencil("Y YO TAMBIEN", 0, -19, 3.2f, InkW, 0.8f, 0.14f, 0.35f); f.Stain((x, y) => Math.Abs(x + 9) - 0.9f + (y > -3 || y < -26 ? 9 : 0), new UnityEngine.Color32(20, 16, 18, 255), 0.85f, 0.3f, 0.7f); return f.Blooded(11, 9, 4, 6, 0.95f).Blooded(-10, 20, 2.6f, 9, 0.8f);
        }
        public static F GCrate(F f)
        {
            f.At(0, -2);
            f.Box(0, 0, 60, 34, OliveW, 1, 3).Box(0, 13, 60, 8, OliveW, 0.8f, 2).Box(0, 8.6f, 60, 0.8f, Dark, 0.2f, 0.4f, false); foreach (float x in new[] { -25f, 25f }) f.Box(x, 0, 5, 36, Iron30, 0.6f, 1.4f); foreach (float x in new[] { -12f, 12f }) f.Box(x, 8, 5, 8, IronB, 0.6f, 1.2f);
            f.Bar(-33, 0, -36, -8, 1, Rope, 1).Bar(33, 0, 36, -8, 1, Rope, 1); for (int i = 0; i < 6; i++) f.Bar(-20 + i * 8, -16, -17 + i * 8, -12, 0.2f, Dark, 0.1f, false); foreach (var (x, y) in new[] { (15f, -7f), (19f, -2f), (-18f, 13f) }) f.Ell(x, y, 1.4f, 1.3f, Steel, 0.6f, false).Ell(x, y, 0.9f, 0.8f, Dark, 0.6f, false);
            f.At(); f.Weather(5, 1.3f, 1.3f, 1.4f); f.At(0, -2).Stencil("DE OTRA", -2, -1, 6, InkW, 0.9f, 0.13f, 0.3f).Stencil("QUE YA NO LAS USA", -1, -9, 3, InkW, 0.8f, 0.14f, 0.3f); return f.Blooded(-21, -6, 4.4f, 5, 1).Blooded(13, 13, 3, 8, 0.85f);
        }
        public static F GNest(F f)
        {
            f.At(0, -2);
            f.Bar(-26, 30, 24, 33, 2.4f, WoodD, 1.6f).Bar(4, 32, 2, 24, 1.6f, WoodD, 1.8f); for (int i = 0; i < 6; i++) { float y = 20 - i * 7.4f, w = 13 + (float)Math.Sin(i * 0.62f + 0.3f) * 9; f.Ell(0, y, w, 5.6f, new M(136, 122, 98).Tex(3), 3.4f); for (int k = 0; k < 4; k++) f.Bar(-w * 0.8f + k * w * 0.45f, y + 2, -w * 0.5f + k * w * 0.4f, y - 2, 0.3f, ClothD, 0.2f, false); }
            f.At(); f.Weather(8, 1.3f, 0, 0); f.At(0, -2); f.Ell(1, 2, 13, 15, Night, 3, false); SkullR(f, 1, 5, 2.3f, 6); for (int i = 0; i < 14; i++) f.Ell(-8 + i * 5 % 19, -17 + i * 7 % 9, 1.5f, 1.4f, new M(92, 76, 52), 0.8f, false).Ell(-8 + i * 5 % 19, -17 + i * 7 % 9, 0.9f, 0.9f, Dark, 0.5f, false);
            foreach (var (x, y, d) in new[] { (22f, 10f, 20f), (-23f, -6f, 160f), (19f, -19f, -30f), (-3f, 9f, 80f), (-17f, 21f, 130f) }) { f.At(x, y - 2, d); f.Ell(-2.4f, 0, 3.6f, 1.7f, HazW, 1).Bar(-3.4f, 1.6f, -3.4f, -1.6f, 0.5f, Dark, 0.5f, false).Bar(-1.6f, 1.7f, -1.6f, -1.7f, 0.5f, Dark, 0.5f, false).Bar(-5.6f, 0, -8, 0, 0.4f, Dark, 0.05f).Ell(1.6f, 0, 1.7f, 1.5f, OldFurD, 0.9f).Ell(3.8f, 0, 1.2f, 1.2f, Dark, 0.8f).Poly(new M(168, 172, 178), 0.4f, 0, 1, 2, 1, -2, 6, -4.6f, 5); }
            f.At(); return f.Blooded(-4, -4, 2.6f, 5, 0.8f);
        }
        public static F GJetpack(F f)
        {
            f.At();
            foreach (float x in new[] { -11f, 11f }) { f.At(x, 2, 90); f.Lathe(-19, 24, 0, u => u > 17 ? 8 - (u - 17) * (u - 17) * 0.12f : 8, x < 0 ? RedW : RustOr).Lathe(23, 28, 0, u => 2, Brass30).Box(-9, 0, 2.6f, 17, Iron30, 0.4f, 1).Box(10, 0, 2.6f, 17, Iron30, 0.4f, 1); f.Lathe(-27, -18, 0, u => 4 + (-18 - u) * 0.34f, IronB); f.At(); f.Extra().Fire(x, -34, 9, 11, 0).Extra(false); }
            f.Box(0, 12, 8, 5, IronB, 0.6f, 1.2f).Box(0, -7, 8, 5, IronB, 0.6f, 1.2f).Bar(-14, 28, 0, 32, 0.8f, Rubber, 0.8f).Bar(0, 32, 14, 28, 0.8f, Rubber, 0.8f).Box(0, 3, 10, 9, Iron30, 1, 1.4f).Ell(0, 3, 3.4f, 3.4f, OldBone, 1, false).Bar(0, 3, 2, 5, 0.5f, new M(150, 30, 26), 0.2f, false); f.Bar(-20, 16, -27, 4, 1.5f, WoodW, 1.5f).Bar(-27, 4, -21, -8, 1.5f, WoodW, 1.5f).Bar(20, 16, 27, 4, 1.5f, WoodW, 1.5f).Bar(27, 4, 21, -8, 1.5f, WoodW, 1.5f);
            f.Weather(11, 1.3f, 1.5f, 1.3f); f.At(-11, 2, 90).Stencil("SOLO IDA", 1, 1, 3.6f, InkW, 0.9f, 0.14f, 0.3f); f.At(); return f.Blooded(13, 8, 3.4f, 4, 0.85f).Blooded(-25, 3, 2, 8, 0.8f);
        }
        public static F GCart(F f) => GCart(f, 0);
        /// <param name="part">0 = entero (icono) · 1 = lo de delante, sin ruedas · 2 = lo de detrás, con la carga. La rata va en medio.</param>
        public static F GCart(F f, int part)
        {
            bool all = part == 0, back = part == 2; float w = all ? 0.42f : 0.3f; M wire = Steel;
            f.At(back ? 2 : 0, back ? 4 : 2);
            if (!back) f.Bar(-30, 22, -23, 20, 2, Rubber, 2).Bar(-23, 20, -14, -16, 1.1f, Iron30, 1.1f).Bar(-14, -16, 24, -16, 1.2f, Iron30, 1.2f);
            f.Bar(-22, 15, 31, 18, 1.2f, Iron30, 1.2f).Bar(31, 18, 25, -7, 1.1f, Iron30, 1.1f).Bar(-16, -7, 25, -7, 1.1f, Iron30, 1.1f);
            // Lo que lleva
            if (part != 1) f.Poly(Bag29, 3, -14, -5, -15, 12, -8, 20, 2, 16, 4, -5).Bar(2, 6, 15, 22, 2, OldFur, 1.5f).Bar(15, 22, 21, 19, 1.4f, OldSkin, 0.7f).Bar(8, -4, 19, 12, 1.8f, OldFur, 1.4f).Bar(19, 12, 25, 11, 1.3f, OldSkin, 0.6f);
            // En la partida, reja clara por delante y nada por detrás: si no, tapa a la rata
            if (!back) for (int i = 0; i < 11; i += all ? 1 : 2) f.Bar(-20 + i * 4.9f, 15.4f + i * 0.26f, -14.6f + i * 3.8f, -7, w, wire, w); if (!back) for (int i = all ? 0 : 1; i < 4; i += all ? 1 : 2) f.Bar(-20.6f + i * 1.3f, 10 - i * 5, 30 - i * 1.4f, 12.4f - i * 5.2f, w, wire, w);
            if (all) foreach (float x in new[] { -9f, 19f }) f.Bar(x, -16, x, -20, 1.1f, IronB).Ell(x, -22.6f, 4, 4, Rubber, 1.6f).Ell(x, -22.6f, 1.6f, 1.6f, Rust, 1);
            else if (!back) foreach (float x in new[] { -13f, 22f }) f.Bar(x, -16, x, -22, 1.3f, IronB, 1.1f);
            if (!back) for (int i = 0; i < 9; i++) f.Bar(31 - i * 0.7f, 17 - i * 2.8f, 35 - i * 0.7f, 18.4f - i * 2.8f - i % 2 * 3, w * 0.85f, Steel, 0.1f);
            f.At(); f.Weather(12, 1.2f, 1.7f, 1); return f.Blooded(28, 7, 3.6f, 4, 0.95f).Blooded(6, -2, 3.4f, 8, 0.95f).Blooded(-6, -13, 2, 13, 0.8f);
        }
        /// <summary>La rueda del carro, suelta para que gire.</summary>
        public static F GCartWheel(F f)
        {
            f.At(); f.Ell(0, 0, 9, 9, Rubber, 2.4f).Ell(0, 0, 5, 5, IronB, 1.2f); for (int i = 0; i < 3; i++) { double a = i * 1.0472; float x = 4.4f * (float)Math.Cos(a), y = 4.4f * (float)Math.Sin(a); f.Bar(-x, -y, x, y, 0.8f, Rust, 0.8f); }
            f.Ell(0, 0, 1.6f, 1.6f, Rust, 1); f.Weather(4, 1.1f, 1.2f, 1); return f.Blooded(5, 5, 2.6f, 6, 0.9f);
        }
        /// <summary>El cohete de la bazuca, tumbado y mirando a la derecha.</summary>
        public static F GRocket(F f)
        {
            f.At(); foreach (float s in new[] { -1f, 1f }) f.Poly(Rust, 1, -34, s * 3, -38, s * 12, -30, s * 12, -20, s * 4);
            f.Lathe(-36, -14, 0, x => x < -33 ? 4.6f : 3.4f, IronB).Lathe(-14, 34, 0, x => x < -9 ? 3.4f + (x + 14) * 1.05f : x > 12 ? 8.6f * (float)Math.Sqrt(Math.Max(0.02f, 1 - (x - 12) * (x - 12) / 500f)) : 8.6f, OliveW).Lathe(32, 38, 0, x => 2.2f - (x - 32) * 0.12f, Brass30);
            f.Box(-27, 0, 11, 2, Rust, 0.6f, 1).Box(-6, 0, 2.4f, 17, HazW, 0.3f, 1).Box(13, 0, 1.8f, 17, IronB, 0.4f, 1);
            f.Weather(8, 1.1f, 1.1f, 1); f.At().Stencil("PARA TI", 4, 0.6f, 4.2f, InkW, 0.95f, 0.16f, 0.2f); return f.Blooded(24, 2, 4, 5, 0.95f).Blooded(-22, -2, 2.4f, 9, 0.8f);
        }
    }
}
