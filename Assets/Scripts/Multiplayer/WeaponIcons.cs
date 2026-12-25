using UnityEngine;
using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.2 — ICONOS GRANDES DEL ARSENAL (40×40), uno por arma, hechos en la
    ///  <see cref="IconForge"/>. Son solo para los menús: lo que la rata lleva en
    ///  la mano sigue siendo <see cref="WeaponArt"/> (a la escala del juego).
    ///
    ///  Las armas largas van en diagonal: así llenan la casilla cuadrada.
    ///  Para verlos sin abrir Unity: <c>tools\ver-armas.ps1</c>.
    /// </summary>
    public static partial class WeaponIcons
    {
        public const int Size = 40;

        // ---------- Materiales ----------
        private static readonly M Steel = new M(142, 150, 164, 0.93f, 1.15f).Tex(2);
        private static readonly M Gun = new M(82, 88, 104, 0.94f, 1.1f).Tex(2);
        private static readonly M Dark = new M(52, 52, 62, 0.95f);
        private static readonly M Wood = new M(174, 112, 62).Tex(1);
        private static readonly M DWood = new M(120, 74, 42).Tex(1);
        private static readonly M Olive = new M(104, 114, 62, 0.97f);
        private static readonly M Brass = new M(214, 164, 58, 0.92f, 1.1f).Tex(2);
        private static readonly M Gold = new M(250, 200, 62, 0.92f).Tex(2);
        private static readonly M Red = new M(208, 46, 42, 0.95f);
        private static readonly M White = new M(228, 222, 208);
        private static readonly M Bone = new M(236, 226, 196).Tex(3);
        private static readonly M Cheese = new M(248, 198, 66, 0.97f).Tex(3);
        private static readonly M CheeseD = new M(196, 138, 40);
        private static readonly M Blue = new M(60, 120, 226, 0.94f);
        private static readonly M Water = new M(96, 178, 248, 0.9f);
        private static readonly M Green = new M(96, 168, 66, 0.95f);
        private static readonly M Glass = new M(78, 128, 62, 0.9f);
        private static readonly M Lime = new M(110, 230, 92, 0.9f);
        private static readonly M Purple = new M(142, 76, 206, 0.94f);
        private static readonly M Pink = new M(240, 140, 184, 0.94f);
        private static readonly M Orange = new M(240, 134, 34, 0.94f);
        private static readonly M Rope = new M(208, 176, 112).Tex(3);
        private static readonly M Fur = new M(136, 128, 126).Tex(3);
        private static readonly M FurD = new M(84, 78, 82).Tex(3);
        private static readonly M Skin = new M(232, 160, 150);
        private static readonly M Rock = new M(98, 88, 96).Tex(3);
        private static readonly M Dirt = new M(128, 78, 46).Tex(3);
        private static readonly M Sand = new M(200, 170, 114).Tex(3);
        private static readonly M Foam = new M(238, 226, 180).Tex(3);
        private static readonly M Navy = new M(48, 58, 104).Tex(2);
        private static readonly M Feather = new M(158, 162, 186).Tex(3);
        private static readonly M Sludge = new M(120, 124, 66);
        private static readonly M GlowG = new M(M.C(20, 120, 40), M.C(40, 180, 60), M.C(90, 236, 90), M.C(170, 255, 140), M.C(240, 255, 220), true);
        private static readonly M GlowP = new M(M.C(120, 30, 130), M.C(190, 60, 190), M.C(244, 120, 222), M.C(255, 180, 240), M.C(255, 236, 252), true);
        private static readonly M GlowR = new M(M.C(130, 10, 16), M.C(200, 20, 24), M.C(255, 60, 44), M.C(255, 130, 96), M.C(255, 224, 200), true);

        /// <summary>Dibuja el icono de un arma (null = no tiene).</summary>
        public static F Draw(W id) => Gore.TryGetValue(id, out var gore) ? gore(new F(GoreSize)) : DrawOn(new F(Size), id);

        private static F DrawOn(F f, W id)
        {
            switch (id)
            {
                // ================= EXPLOSIVOS =================
                case W.Bazooka:
                    f.At(0, 0, 32);
                    f.Box(-4, -7, 4, 8, Wood).Box(5, -6.5f, 3.4f, 7, DWood);
                    f.Tube(-19, 19, 0, 4.4f, Olive).Tube(-21, -17, 0, 5.2f, Olive, 4.6f).Tube(15.5f, 21, 0, 4.8f, Olive, 5.8f);
                    f.Tube(-10, -7.6f, 0, 4.9f, Brass).Tube(9, 11.4f, 0, 4.9f, Brass);
                    f.Box(1, 6.6f, 6, 3, Gun).Dot(1, 6.6f, GlowR, 3);
                    f.Ell(20.4f, 0, 1.3f, 4, Dark);
                    break;
                case W.Grenade:
                    f.At(0, 0, 38);
                    f.Bar(-17, 0, 4, 0, 2.7f, Wood).Tube(-20, -16, 0, 3.4f, Gun);
                    f.Tube(3, 17, 0, 7, Olive).Tube(3, 5.4f, 0, 7.4f, Brass).Tube(14.6f, 17.6f, 0, 7.3f, Gun);
                    f.Line(8, 6, 8, -6, Olive, 0).Line(11.5f, 6, 11.5f, -6, Olive, 0);
                    break;
                case W.ClusterBomb:
                    f.At(-2, 1); f.Ell(0, 0, 13, 13, Gun);
                    f.Box(0, 0, 27, 5.4f, Red, 1, 2).Ell(0, 13, 4, 2.6f, Steel).Ring(0, 16, 3, 1.8f, Brass);
                    f.Dot(-7, 0, Gold, 3, 2).Dot(0, 0, Gold, 3, 2).Dot(7, 0, Gold, 3, 2);
                    f.Extra(); f.At(12, -12); f.Ell(0, 0, 5.4f, 5.4f, Steel).Box(0, 0, 11, 2.2f, Red);
                    f.At(-14, -14); f.Ell(0, 0, 4, 4, Steel).Box(0, 0, 8, 1.8f, Red);
                    break;
                case W.Dynamite:
                    f.At(-1, -3, -12);
                    f.Box(-7, 0, 7, 24, Red, 1.5f, 3.5f).Box(7, 0, 7, 24, Red, 1.5f, 3.5f).Box(0, -1, 7.6f, 26, Red, 1.5f, 3.8f);
                    f.Box(0, 5.5f, 23, 3, Rope, 1, 1.5f).Box(0, -6.5f, 23, 3, Rope, 1, 1.5f);
                    f.Line(0, 12, 1, 15, DWood, 3).Line(1, 15, 4, 17, DWood, 3);
                    f.Extra(); f.At(4, 14); f.Fire(2, 0, 6, 7).At(6, 15).Dot(4, 1, FireDot, 4).Dot(-4, 4, FireDot, 3).Dot(3, 5, FireDot, 4);
                    break;
                case W.Mortar:
                    f.At(1, 1);
                    f.Bar(5, 2, 11, -15, 1.5f, Gun).Bar(5, 2, 1, -15, 1.5f, Gun).Ell(-10, -14, 8, 3.2f, Gun);
                    f.At(0, 0, 56); f.Tube(-17, 17, 0, 5, Olive).Tube(14, 18, 0, 6, Olive).Tube(-19, -15, 0, 5.6f, Gun).Tube(-4, -1, 0, 5.6f, Brass);
                    f.Ell(17.4f, 0, 1.4f, 4.2f, Dark);
                    break;
                case W.Banana:
                    f.At(2, 0, 0, 0.94f); f.Ring(3, 13, 22, 9, Cheese, 188, 292);
                    f.Bar(-18.5f, 9, -17.6f, 13.5f, 1.8f, DWood).Ell(12, -7.5f, 2.6f, 2.4f, DWood);
                    f.At(-1, -5); f.Line(-9, 6, -5, 0, CheeseD, 2).Line(-5, 0, 2, -4, CheeseD, 2).Line(2, -4, 9, -5, CheeseD, 2);
                    f.Extra(); f.At(4, 7); f.Ell(0, 0, 5, 5, Dark).Bar(3, 4, 5, 7, 1.1f, Rope).Fire(6, 7, 5, 6);
                    break;
                case W.Molotov:
                    f.At(-1, -3, -14);
                    f.Box(0, -5, 15, 19, Glass, 4, 6).Box(0, 8, 6, 9, Glass, 1, 3).Box(0, -6, 11, 7, Bone, 1, 1);
                    f.Dot(-1, -5, Red, 2, 2).Dot(1, -7, Red, 2, 2).Line(-5, 0, -5, -10, Glass, 4);
                    f.Bar(0, 11, 1, 15, 2.2f, White).At(3, 11); f.Fire(1, 0, 9, 11, 2);
                    break;
                case W.Fireworks:
                    f.At(-1, -1, 48);
                    f.Bar(-20, -3, 2, -3, 1.1f, Wood);
                    f.Tube(-8, 9, 0, 5.4f, Red).Poly(Blue, 4, 9, 7, 19, 0, 9, -7).Tube(-6, -3.6f, 0, 5.8f, White).Tube(1, 3.4f, 0, 5.8f, White).Tube(6, 8, 0, 5.8f, Gold);
                    f.Extra(); f.At(-9, -11); f.Fire(0, -7, 7, 8);
                    f.At(12, -10); Star(f, 5, Gold); f.At(-12, 12); Star(f, 4, GlowP); break;
                case W.Limpet:
                    f.At(0, -1);
                    for (int i = 0; i < 6; i++) { f.At(0, -1, 30 + i * 60); f.Bar(9, 0, 17, 0, 2, Steel, 1.2f).Ell(17, 0, 2, 2.6f, Red); }
                    f.At(0, -1); f.Ell(0, 0, 12.5f, 12.5f, Gun).Ring(0, 0, 8, 2, Steel).Ell(0, 0, 4.4f, 4.4f, GlowR);
                    break;
                case W.HolyCheese:
                    f.At(0, -3); f.Ell(0, 0, 14, 13, Cheese);
                    f.Ell(-8, 5, 2.4f, 2.2f, CheeseD).Ell(8, -6, 2.8f, 2.4f, CheeseD).Ell(-6, -8, 2, 1.8f, CheeseD).Ell(10, 4, 1.6f, 1.8f, CheeseD);
                    f.Box(0, -0.6f, 4, 17, White, 1, 2).Box(0, 2.4f, 12, 4, White, 1, 2).Box(0, 2.4f, 3, 3, White, 0.4f, 9, false);
                    f.At(0, 15); f.Ell(0, 0, 11, 3.6f, Gold, 1.4f).Ell(0, 0, 7.6f, 1.5f, Halo, 1, false);
                    break;

                // ================= ARMAS DE FUEGO =================
                case W.Shotgun:
                    f.At(0, 0, 32);
                    f.Poly(Wood, 3, -21, -9, -21, -1, -8, 3, -4, 3, -4, -2, -10, -3);
                    f.Tube(-5, 21, 2.4f, 2.3f, Steel).Tube(-5, 21, -1.6f, 2.3f, Gun).Box(-4, 0, 7, 8, Gun, 1, 2.4f);
                    f.Box(8, -3.6f, 11, 4, DWood, 1.4f, 2).Ring(-3, -5.5f, 2.6f, 1.2f, Gun).Dot(20, 5.4f, Gold, 3);
                    f.Extra(); f.At(10, -12, 20); f.Tube(-4, 3, 0, 2.6f, Red).Tube(3, 6, 0, 2.8f, Brass);
                    break;
                case W.MachineGun:
                    f.At(0, 0, 32);
                    f.Poly(Wood, 3, -21, -8, -21, 0, -9, 3, -9, -2, -14, -4);
                    f.Tube(4, 21, 1, 3.4f, Gun).Tube(-10, 5, 1, 3.8f, Steel, 3.8f);
                    for (int i = 0; i < 5; i++) f.Ell(7.4f + i * 2.9f, 1, 0.9f, 1.6f, Dark, 1, false);
                    f.Box(-1, -8, 4.6f, 13, Gun, 1, 2).Box(-7, -6, 3.6f, 7, DWood, 1, 1.6f).Box(-4, 5.6f, 4, 2, Gun).Tube(20, 22, 1, 2.2f, Dark);
                    break;
                case W.Pistol:
                    f.At(-1, 2, 8);
                    f.Poly(DWood, 3, -11, 1, -2, 1, -5, -15, -14, -15);
                    f.Box(1, 6, 30, 7.4f, Steel, 1.4f, 2.6f).Box(1, 1.6f, 26, 3, Gun, 1, 1.4f).Ring(1, -2.6f, 4, 1.5f, Gun).Bar(0, 0, -0.6f, -3.4f, 0.8f, Gun);
                    for (int i = 0; i < 4; i++) f.Line(-11 + i * 2.2f, 8, -11 + i * 2.2f, 4, Steel, 0);
                    f.Dot(14, 10.6f, Gun, 1, 2).Dot(-12, 10.6f, Gun, 1, 2).Ell(16, 6, 1.1f, 1.8f, Dark);
                    f.Dot(-9, -4, DWood, 3).Dot(-9.4f, -7, DWood, 3).Dot(-10, -10, DWood, 3);
                    break;
                case W.Roulette:
                    f.At(-2, 1, 10);
                    f.Poly(Wood, 3, -13, 2, -5, 0, -6, -8, -10, -16, -17, -13, -14, -6);
                    f.Tube(2, 20, 5, 2.7f, Steel).Tube(4, 17, 1, 1.4f, Gun).Box(-5, 4, 14, 10, Steel, 2, 3).Box(-3, 3, 10, 9, Gun, 2.5f, 4.5f);
                    f.Line(-5, 7, -5, -1, Gun, 0).Line(-1, 7, -1, -1, Gun, 0).Ring(1, -4.6f, 3.6f, 1.4f, Steel).Bar(-11, 8, -14, 11, 1.4f, Steel).Dot(19, 8.6f, Gold, 3);
                    f.Extra(); f.At(12, -12); f.Ell(0, 0.6f, 5, 4.6f, Bone).Box(0, -4, 5, 3, Bone, 0.6f, 1).Dot(-2, 0.6f, Dark, 0, 2).Dot(2, 0.6f, Dark, 0, 2);
                    break;
                case W.Sniper:
                    f.At(0, 0, 32);
                    f.Poly(Wood, 3, -21, -8, -21, 0, -8, 3, 4, 2, 4, -2, -8, -3, -13, -5);
                    f.Tube(-2, 23, 1.6f, 1.6f, Gun).Box(-5, 1.6f, 8, 4, Steel, 1, 2);
                    f.Tube(-9, 5, 6.8f, 2, Dark).Tube(4, 8, 6.8f, 2.9f, Dark).Tube(-11, -8, 6.8f, 2.6f, Dark).Ell(8.2f, 6.8f, 1, 2, Water).Box(-5, 4.4f, 1.8f, 3, Gun).Box(2, 4.4f, 1.8f, 3, Gun);
                    f.Bar(11, 0, 14, -7, 0.9f, Gun).Bar(11, 0, 8, -7, 0.9f, Gun).Ring(-5, -4, 2.4f, 1.2f, Gun);
                    break;
                case W.Bow:
                    f.At(0, 0, 45);
                    f.Ring(-7, 0, 18, 3.6f, Wood, -72, 72).Line(-1.5f, 16.5f, -9, 0, Bone, 2).Line(-9, 0, -1.5f, -16.5f, Bone, 2).Box(11, 0, 4.4f, 7, Red, 1, 2);
                    f.Bar(-12, 0, 17, 0, 0.9f, Rope).Poly(Steel, 2, 16, 3.6f, 23, 0, 16, -3.6f).Poly(Red, 1, -16, 3.6f, -9, 1, -9, -1, -16, -3.6f, -13, 0);
                    break;
                case W.Boomerang:
                    f.At(0, -2, 0);
                    f.Bar(-13, -8, 0, 9, 4, Wood, 5).Bar(0, 9, 13, -8, 5, Wood, 4);
                    f.At(-7, 0, 52); f.Box(0, 0, 3, 8, Red, 0.5f, 2).Box(-5, 0, 2, 8, White, 0.5f, 2);
                    f.At(7, 0, -52); f.Box(0, 0, 3, 8, Red, 0.5f, 2).Box(5, 0, 2, 8, White, 0.5f, 2);
                    f.At(0, -2); f.Ell(0, 9, 2, 2, Gold).Extra(); f.Line(-17, 2, -14, 8, White, 3).Line(17, 2, 14, 8, White, 3);
                    break;
                case W.Flamethrower:
                    f.At(-10, -5, 8); f.Box(-3, 0, 8, 19, Red, 3, 4).Box(5, 0, 8, 19, Red, 3, 4).Box(1, 4, 18, 2.4f, Gun).Box(-3, 11, 4, 3, Brass).Box(5, 11, 4, 3, Brass);
                    f.At(3, 1, 34); f.Bar(-8, -2, 13, 0, 2, Gun).Box(-2, -4, 3, 6, DWood).Tube(11, 15, 0, 3, Steel);
                    f.Extra(); f.At(14, 8); f.Fire(1, -1, 11, 13, -3);
                    break;
                case W.Fireball:
                    f.At(3, -3); f.Fire(-9, 1, 14, 18, -4).Fire(-1, 5, 14, 17, -5).Fire(-11, -6, 11, 12, -6);
                    f.Ell(0, 0, 13, 13, F.FireOuter, -1, false).Ell(0.6f, -0.6f, 10.6f, 10.6f, F.FireMid, -1, false).Ell(1, -1, 7.4f, 7.4f, F.FireCore, -1, false);
                    break;
                case W.Homing:
                    f.At(-1, -1, 38);
                    f.Poly(Red, 2, -14, 0, -20, 9, -8, 3).Poly(Red, 2, -14, 0, -20, -9, -8, -3);
                    f.Tube(-14, 9, 0, 4.8f, White).Poly(Red, 4, 9, 5, 14, 4, 20, 0, 14, -4, 9, -5).Tube(-6, -3.5f, 0, 5.1f, Gun).Ell(3, 0, 2.6f, 2.6f, Water);
                    f.Extra(); f.At(-12, -11); f.Fire(-3, -7, 7, 9, 2);
                    f.At(11, -11); f.Ring(0, 0, 5, 1.6f, GlowR, 0, 360, false).Line(-7, 0, -3, 0, GlowR, 2).Line(7, 0, 3, 0, GlowR, 2).Line(0, 7, 0, 3, GlowR, 2).Line(0, -7, 0, -3, GlowR, 2);
                    break;

                // ================= CUERPO A CUERPO =================
                case W.Bat:
                    f.At(0, 0, 40);
                    f.Bar(-20, 0, -8, 0, 2, DWood, 2.4f).Bar(-8, 0, 17, 0, 2.4f, Wood, 5).Ell(-20.6f, 0, 2.2f, 3.2f, DWood);
                    for (int i = 0; i < 4; i++) f.Line(-18 + i * 3, 2.4f, -17 + i * 3, -2.4f, White, 1);
                    f.Bar(8, 4, 9, 8.6f, 0.9f, Steel, 0.5f).Bar(14, 4, 16, 8.8f, 0.9f, Steel, 0.5f).Bar(6, -4, 5, -8, 0.9f, Steel, 0.5f).Bar(13, -5, 14, -9, 0.9f, Steel, 0.5f).Bar(20, 1, 23.5f, 2, 0.9f, Steel, 0.5f);
                    f.Ell(17, -1, 3, 2.4f, Red, 1.4f, false).Ell(12, 1.6f, 1.6f, 1.2f, Red, 1, false).Dot(9, -1, Red, 1);
                    break;
                case W.Bayonet:
                    f.At(0, 0, 36);
                    f.Poly(Wood, 3, -23, -8, -23, 0, -11, 3, 5, 2.4f, 5, -1.6f, -10, -2.4f, -15, -5);
                    f.Tube(-3, 9, 2.6f, 1.5f, Gun).Box(-7, 2, 6, 3, Steel).Tube(-1, 1, 0.6f, 2.8f, Brass).Tube(8, 10.4f, 1, 2.8f, Brass);
                    f.Poly(Steel, 2.4f, 10, 3.6f, 20, 2.6f, 25, 0, 10, -1.4f).Line(11, 1, 21, 0.6f, Steel, 4).Ell(21, 0.4f, 2, 1, Red, 1, false);
                    break;
                case W.FirePunch:
                    f.At(-2, 2); f.Fire(-9, 1, 15, 17, -3).Fire(2, 5, 15, 14, 1).Fire(11, 0, 11, 14, 3);
                    f.At(1, -4); f.Box(0, -11, 15, 8, Steel, 1.4f, 3).Box(0, 0, 23, 16, Skin, 5, 6);
                    for (int i = 0; i < 4; i++) f.Box(-8.4f + i * 5.6f, 4.6f, 5.4f, 8, Skin, 2.4f, 2.8f);
                    f.Bar(-10, -3, 3, -4, 3, Skin).Box(0, -11, 15, 2, Red, 0.5f, 1);
                    break;
                case W.Prod:
                    f.At(0, 0, 38); f.Bar(-20, 0, 4, 0, 2, DWood);
                    f.Box(-15, 0, 8, 5, Red, 1, 2);
                    f.Box(11, 0, 10, 11, Skin, 3, 4).Bar(14, 3, 22, 3, 2, Skin).Bar(9, -5, 13, -7, 1.8f, Skin).Box(6, 0, 3, 12, White, 1, 2);
                    f.Line(15, 0, 12, 0, Skin, 0).Line(15, -3, 12, -3, Skin, 0);
                    f.Extra(); f.At(14, 5); f.Line(3, -6, 6, -8, White, 4).Line(4, -2, 7, -2, White, 4).Line(-9, 9, -11, 12, White, 4);
                    break;
                case W.Kamikaze:
                    f.At(0, -5); f.Ell(0, 0, 14, 12, White).Ell(0, 1, 6.4f, 6.4f, Red);
                    f.Poly(White, 2, 12, 2, 20, 9, 17, 2, 21, -3);
                    f.At(-1, 8); f.Bar(-5, 0, -5, 7, 2.4f, Red).Bar(0, 0, 0, 8, 2.4f, Red).Bar(5, 0, 5, 7, 2.4f, Red).Box(0, 3, 16, 2, Rope);
                    f.At(0, -5); f.Dot(-9.4f, -4, Dark, 0, 2).Dot(9, -4, Dark, 0, 2);
                    break;
                case W.Cart:
                    f.At(-1, 1);
                    f.Bar(-19, 12, -13, 11, 1.4f, Red).Bar(-13, 11, -7, -9, 1.2f, Steel).Bar(-7, -9, 14, -9, 1.2f, Steel);
                    f.Poly(Gun, 1, -12, 9, 18, 8, 13, -5, -8, -5);
                    f.Bar(-12, 9, 18, 8, 1.2f, Steel).Bar(-8, -5, 13, -5, 1.2f, Steel).Bar(18, 8, 13, -5, 1.2f, Steel).Bar(-10.5f, 2, 15.6f, 1.6f, 0.7f, Steel);
                    for (int i = 0; i < 6; i++) f.Bar(-7.4f + i * 4.3f, 8, -5 + i * 3.4f, -4, 0.55f, Steel);
                    f.Ell(-5, -13.6f, 3, 3, Dark).Ell(12, -13.6f, 3, 3, Dark).Dot(-5, -13.6f, Steel, 3).Dot(12, -13.6f, Steel, 3);
                    break;
                case W.RatCannon:
                    f.At(0, 0, 28); f.Tube(-12, 14, 2, 7, Gun, 5.6f).Ell(-12, 2, 5, 7, Gun).Tube(12, 16, 2, 6.8f, Gun).Tube(-5, -2.6f, 2, 7.2f, Brass).Tube(4, 6.4f, 2, 6.8f, Brass).Ell(-18, 2, 2.2f, 2.2f, Brass);
                    f.Ell(17, 2, 4, 5.2f, Fur).Ell(16, 7.4f, 2.4f, 2.4f, Skin).Dot(18.6f, 4, Dark, 0, 2).Dot(21.4f, 2, Skin, 2, 2);
                    f.At(-3, -10); f.Ell(0, 0, 8, 8, DWood, 2).Ell(0, 0, 5.6f, 5.6f, Wood, 2);
                    for (int i = 0; i < 3; i++) { f.At(-3, -10, i * 60); f.Bar(-6, 0, 6, 0, 1, DWood); }
                    f.At(-3, -10); f.Ell(0, 0, 2.4f, 2.4f, Brass);
                    break;

                default: return Draw2(f, id);
            }
            return f;
        }

        private static readonly M FireDot = F.FireCore;
        private static readonly M Halo = new M(M.C(120, 84, 20), M.C(120, 84, 20), M.C(120, 84, 20), M.C(120, 84, 20), M.C(120, 84, 20), false);

        /// <summary>Estrella de cuatro puntas (chispazo).</summary>
        private static void Star(F f, float r, M m) => f.Poly(m, r * 0.4f, 0, r, r * 0.24f, r * 0.24f, r, 0, r * 0.24f, -r * 0.24f, 0, -r, -r * 0.24f, -r * 0.24f, -r, 0, -r * 0.24f, r * 0.24f);
    }
}
