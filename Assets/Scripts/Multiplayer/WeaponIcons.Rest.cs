using UnityEngine;
using F = Ratms.Networking.IconForge;
using M = Ratms.Networking.ForgeMat;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>Segunda mitad de los iconos: animales, obras, cielo, trucos y utilidades.</summary>
    public static partial class WeaponIcons
    {
        /// <summary>Rata de perfil mirando a la derecha (la base de todos los animales).</summary>
        private static F Rat(F f, M fur, M belly, float s = 1f, float x = 0f, float y = 0f)
        {
            f.At(x, y, 0, s);
            f.Bar(-12, -7, -17, -6, 1.1f, Skin, 0.9f).Bar(-17, -6, -18, 0, 0.9f, Skin, 0.8f).Bar(-18, 0, -15, 4, 0.8f, Skin, 0.6f);
            f.Bar(-6, -9, -5, -12, 1.8f, Skin).Bar(6, -9, 7, -12, 1.8f, Skin);
            f.Ell(-3, -3, 11, 8, fur).Ell(-1, -7, 7, 3.4f, belly, 3, false);
            f.Ell(8, 7.6f, 3.6f, 3.8f, fur).Ell(8.2f, 7.4f, 2, 2.2f, Skin, 1.4f, false);
            f.Bar(8, 0, 15.5f, -2.4f, 6, fur, 2.4f).Ell(4, 7, 3.4f, 3.6f, fur).Ell(4.2f, 6.8f, 1.8f, 2, Skin, 1.2f, false);
            f.Ell(17.6f, -2.6f, 1.6f, 1.5f, Skin).Dot(11.4f, 1.6f, Dark, 0, 2).Dot(11.2f, 2.2f, White, 4);
            return f;
        }

        private static F Draw2(F f, W id)
        {
            switch (id)
            {
                // ================= ANIMALES Y TRAMPAS =================
                case W.RatBomb:
                    f.At(-3, 7, 8); f.Bar(-4, 0, -4, 8, 2.6f, Red).Bar(1, 0, 1, 9, 2.6f, Red).Box(-1.4f, 4, 11, 2, Rope);
                    Rat(f, Fur, Bone, 1f, 0, -5); f.At(0, 0); f.Fire(-3, 15, 6, 5); break;
                case W.RabidRat:
                    Rat(f, FurD, Fur, 1f, 0, -1); f.At(0, -1);
                    f.Dot(11.4f, 1.6f, GlowR, 2, 2).Dot(11, 2, GlowR, 4).Line(8, 5, 13, 3.4f, Dark, 0);
                    f.Ell(15, -6, 2.8f, 1.6f, White).Bar(14, -7, 14, -10, 0.9f, White).Dot(17, -9, White, 3).Dot(16, -13, White, 3);
                    for (int i = 0; i < 4; i++) f.Poly(FurD, 1, -10 + i * 4, 4, -10 + i * 4, 9.5f, -6 + i * 4, 4.6f); break;
                case W.GrannyRat:
                    Rat(f, White, Bone, 1f, 0, -3); f.At(0, -3);
                    f.Ell(5, 10.6f, 5.4f, 4, Purple).Ell(3, 14, 3.2f, 3, White).Ring(11.8f, 1.6f, 2.8f, 1.2f, Gold).Ring(7, 1, 2.4f, 1.1f, Gold);
                    f.Poly(Purple, 2, -12, 4, 3, 5, 0, -5, -14, -4).Line(-10, 1, 0, 2, Pink, 3).Line(-11, -2, 0, -1, Pink, 3); break;
                case W.StinkRat:
                    f.At(-10, 10); f.Ell(0, 0, 5, 4, Lime).Ell(6, 4, 4, 3.4f, Lime).Ell(-5, 4, 3.4f, 3, Lime);
                    f.At(11, 13); f.Ell(0, 0, 3.4f, 3, Lime).Ell(5, 2, 2.4f, 2.2f, Lime);
                    Rat(f, Green, Sludge, 1f, 0, -5); f.At(0, -5); f.Dot(-7, 0, Lime, 3, 2).Dot(-2, 2, Lime, 3, 2).Dot(-10, -4, Lime, 3, 2);
                    f.Line(9, 3, 13, 1, Dark, 0); break;
                case W.Mole:
                    f.At(0, -13); f.Ell(-6, 0, 13, 5, Dirt).Ell(8, -1, 10, 4.4f, Dirt);
                    f.At(-1, -1); f.Ell(-2, 0, 12, 10, FurD).Bar(6, 1, 13, 0, 6, FurD, 3).Ell(16, 0, 2.6f, 2.4f, Skin);
                    for (int i = 0; i < 3; i++) f.Bar(6 + i * 3, -7, 8 + i * 3.4f, -11, 1.3f, Bone, 0.7f);
                    f.Ell(5, -6, 4.6f, 3.6f, Skin).Line(8, 4, 11, 4, Dark, 0);
                    f.At(1, 8, -8); f.Ell(0, 0, 9, 4, Gold).Box(0, -2, 20, 2.4f, Gold, 1, 1.4f).Ell(5, 1, 2.8f, 2.8f, GlowY); break;
                case W.Stampede:
                    Rat(f, FurD, Fur, 0.62f, -8, 10); Rat(f, Skin, Bone, 0.62f, 8, 3); Rat(f, Fur, Bone, 0.72f, -5, -8);
                    f.At(0, 0); f.Ell(-17, -15, 3, 2.4f, Sand).Ell(-13, -17, 3.4f, 2.4f, Sand).Ell(9, -11, 2.6f, 2, Sand).Ell(-18, 5, 2, 1.8f, Sand); break;
                case W.Mine:
                    f.At(0, -4); f.Ell(0, -6, 18, 6, Gun).Ell(0, -2, 14, 8, Olive).Box(0, 5.4f, 9, 4, Steel, 1, 2).Ell(0, 9, 4, 3.4f, GlowR);
                    for (int i = 0; i < 4; i++) f.Bar(-12 + i * 8, 1.4f - Mathf_Abs(i - 1.5f) * 0.6f, -14 + i * 9.4f, 6 - Mathf_Abs(i - 1.5f), 1.1f, Steel);
                    f.Dot(-10, -7, Steel, 3).Dot(0, -9, Steel, 3).Dot(10, -7, Steel, 3); break;
                case W.GasCan:
                    f.At(0, -2); f.Box(-3, 14, 12, 3, Gun, 1, 1.4f).Box(-8, 12, 3, 5, Gun).Box(2, 12, 3, 5, Gun).Box(9, 13, 5, 5, Brass, 1, 2);
                    f.Box(0, -2, 26, 26, Green, 3, 4).Box(0, 8, 22, 1.6f, Lime, 0.5f, 1, false).Box(0, -12, 22, 1.6f, Glass, 0.5f, 1, false);
                    f.Ell(0, -0.4f, 7, 6.4f, Bone).Box(0, -7, 7, 4, Bone, 0.8f, 1.4f).Ell(-2.8f, -1, 1.9f, 2.1f, Dark, 1, false).Ell(2.8f, -1, 1.9f, 2.1f, Dark, 1, false).Dot(0, -4.4f, Dark, 0).Line(-1.5f, -7, -1.5f, -9, Dark, 0).Line(1.5f, -7, 1.5f, -9, Dark, 0); break;
                case W.Cheese:
                    f.At(0, -4); f.Poly(Cheese, 1.6f, -18, -3, 13, 13, 17, 7, 17, -1).Poly(CheeseD, 2, -18, -3, 17, -1, 17, -10, -18, -10);
                    f.Ell(5, 4, 3, 2.4f, CheeseD, 2).Ell(12, 6, 2, 1.8f, CheeseD, 1).Ell(-4, 0, 2, 1.4f, CheeseD, 1).Ell(-9, -6.6f, 2.4f, 2, Dirt, 1).Ell(8, -6, 3, 2.2f, Dirt, 1).Ell(0, -7.6f, 1.4f, 1.2f, Dirt, 1);
                    f.Extra(); f.At(-8, 8); Wavy(f, 0); f.At(-1, 13); Wavy(f, 1); break;
                case W.Hornets:
                    f.At(-2, 0); f.Extra().Box(0, 17, 26, 3, DWood, 1, 1.5f).Extra(false).Box(0, 14, 4, 4, Rope);
                    f.Ell(0, 8, 8, 4.6f, Sand).Ell(0, 2, 12, 5.4f, Sand).Ell(0, -4, 11.4f, 5.2f, Sand).Ell(0, -10, 7.6f, 4.4f, Sand).Ell(1, -3, 3.6f, 3.4f, Dark);
                    f.Extra(); f.At(14, 7); Bee(f); f.At(12, -13); Bee(f); break;

                // ================= MOVIMIENTO Y OBRAS =================
                case W.Rope:
                    f.At(-4, -5); f.Ring(0, 0, 9, 7, Rope).Ring(0, 0, 9, 1, DWood, 0, 360, false).Ring(0, 0, 6.4f, 1, DWood, 0, 360, false).Ring(0, 0, 11.6f, 1, DWood, 0, 360, false);
                    f.Bar(8, 6, 14, 12, 1.4f, Rope);
                    f.At(11, 11, 45); f.Bar(-4, 0, 3, 0, 1.6f, Steel).Ring(2, 4, 4, 2.4f, Steel, -90, 70).Ring(2, -4, 4, 2.4f, Steel, -70, 90).Ell(-4, 0, 2, 2, Brass); break;
                case W.Jetpack:
                    f.Extra(); f.At(0, 0, 180); f.Fire(-7, 6, 8, 13).Fire(7, 6, 8, 13); f.Extra(false).At(0, 3);
                    f.Box(0, 2, 8, 16, Gun, 1, 3).Box(-7.4f, 2, 11, 21, Red, 4.4f, 5.5f).Box(7.4f, 2, 11, 21, Red, 4.4f, 5.5f).Box(-7.4f, 5, 11, 2.6f, White, 0.5f, 5).Box(7.4f, 5, 11, 2.6f, White, 0.5f, 5);
                    f.Poly(Gun, 2, -11, -8, -4, -8, -2.6f, -12, -12.4f, -12).Poly(Gun, 2, 4, -8, 11, -8, 12.4f, -12, 2.6f, -12).Box(0, 5, 4, 4, Brass, 1, 2).Dot(-9, 9, Red, 4, 2).Dot(6, 9, Red, 4, 2); break;
                case W.Teleport:
                    f.At(0, -3); f.Ring(0, 5, 12, 2.4f, GlowC, 0, 360, false).Ell(0, 5, 9.4f, 9.4f, Portal, -1, false);
                    f.Box(0, -11, 26, 7, Brass, 1.6f, 2.6f).Bar(-13, -8, -13, 10, 1.6f, Brass).Bar(13, -8, 13, 10, 1.6f, Brass).Ell(-13, 12, 2.6f, 2.6f, GlowC).Ell(13, 12, 2.6f, 2.6f, GlowC);
                    f.Dot(-7, -11, GlowR, 3, 2).Dot(-2, -11, GlowG, 3, 2).Box(6, -11, 7, 3, Dark, 0.5f, 1); f.At(0, 2); Star(f, 5.4f, White); break;
                case W.SuperJump:
                    f.At(0, 0); f.Box(0, -15, 24, 5, Wood, 1, 2);
                    for (int i = 0; i < 5; i++) f.Bar(-8, -11 + i * 4.6f, 8, -8.6f + i * 4.6f, 1.6f, Steel);
                    f.Box(0, 13, 22, 4.6f, Red, 1.6f, 2.2f); f.Extra().Line(-14, 4, -14, 12, White, 4).Line(14, 4, 14, 12, White, 4).Line(-14, 12, -16, 9, White, 4).Line(14, 12, 16, 9, White, 4); break;
                case W.Parachute:
                    f.At(0, 2); f.Line(-17, 3, -3, -11, Rope, 3).Line(17, 3, 3, -11, Rope, 3).Line(-6, 2, -1, -11, Rope, 3).Line(6, 2, 1, -11, Rope, 3);
                    f.Poly(White, 7, -18, 3, -16, 10, -9, 15, 0, 17, 9, 15, 16, 10, 18, 3, 12, 5, 6, 2.6f, 0, 5, -6, 2.6f, -12, 5);
                    f.Poly(Red, 5, -6, 2.6f, -7, 10, -3, 16.4f, 3, 16.4f, 7, 10, 6, 2.6f, 0, 5).Box(0, -14, 10, 8, Wood, 1, 2).Box(0, -14, 2, 8, Rope, 0.5f, 1); break;
                case W.Shovel:
                    f.At(0, 0, -48); f.Bar(-10, 0, 10, 0, 1.9f, Wood).Box(-15, 0, 3.4f, 10, DWood, 1.4f, 1.6f).Bar(-14, 3, -10, 0, 1.4f, DWood).Bar(-14, -3, -10, 0, 1.4f, DWood);
                    f.Tube(6, 11, 0, 2.5f, Gun).Poly(Steel, 3.4f, 10, 6, 17, 6.4f, 23, 0, 17, -6.4f, 10, -6).Line(12, 0, 19, 0, Steel, 1).Ell(20, -1, 2.4f, 2, Dirt, 1.2f, false); break;
                case W.Blowtorch:
                    f.At(-7, -5); f.Box(0, -3, 15, 20, Blue, 3, 5).Box(0, 9, 8, 5, Brass, 1, 2.4f).Box(0, -3, 15, 6, White, 0.5f, 5).Dot(-1, -3, Red, 2, 3);
                    f.At(2, 9, 12); f.Bar(-6, 0, 7, 0, 1.8f, Steel).Tube(6, 11, 0, 3, Brass, 3.6f).Ell(-6, 4, 3, 2, Red);
                    f.Extra(); f.At(13, 12, -80); f.Fire(0, 0, 8, 9); f.Ell(0, 2, 1.6f, 2.6f, GlowC, -1, false); break;
                case W.Drill:
                    f.At(0, 0); f.Box(0, 14, 28, 4.6f, DWood, 2, 2.2f).Box(0, 6, 13, 13, Orange, 2, 4).Box(0, -2, 9, 5, Gun, 1, 2.4f).Tube(-1, 1, 0, 1, Gun);
                    f.Poly(Steel, 2.4f, -3, -5, 3, -5, 2.4f, -14, 0, -19, -2.4f, -14).Line(-2, -7, 2, -9, Steel, 0).Line(-2, -10, 2, -12, Steel, 0).Line(-1.6f, -13, 1.6f, -15, Steel, 0);
                    f.Line(-4, 9, -4, 3, Orange, 0).Line(0, 9, 0, 3, Orange, 0).Line(4, 9, 4, 3, Orange, 0);
                    f.Extra(); f.At(0, -16); f.Ell(-9, 0, 3.4f, 2.6f, Dirt).Ell(9, -1, 3, 2.4f, Dirt).Ell(-14, 3, 1.8f, 1.6f, Dirt).Ell(13, 4, 1.8f, 1.6f, Dirt); break;
                case W.Sandbags:
                    f.At(0, -3); f.Box(-9.4f, -7, 18, 9, Sand, 4, 4.5f).Box(9.4f, -7, 18, 9, Sand, 4, 4.5f).Box(0, 1.6f, 19, 9, Sand, 4, 4.5f).Box(-13, 1, 8, 8, Sand, 3.4f, 4).Box(13, 1, 8, 8, Sand, 3.4f, 4).Box(0, 10, 18, 8.6f, Sand, 4, 4.3f);
                    f.Line(-4, 12, 4, 12, DWood, 3).Line(-4, 3, 4, 3, DWood, 3).Line(-13, -6, -5, -6, DWood, 3).Line(5, -6, 13, -6, DWood, 3); break;
                case W.Girder:
                    f.At(0, 0, 24, 0.9f); f.Box(0, 6, 40, 3.6f, Orange, 0.6f, 1.6f).Box(0, -6, 40, 3.6f, Orange, 0.6f, 1.6f);
                    for (int i = 0; i < 4; i++) { f.Bar(-18 + i * 9, -4.6f, -13.5f + i * 9, 4.6f, 1.2f, Orange).Bar(-13.5f + i * 9, 4.6f, -9 + i * 9, -4.6f, 1.2f, Orange); }
                    for (int i = 0; i < 5; i++) { f.Dot(-18 + i * 9, -6, Steel, 4).Dot(-13.5f + i * 9, 6, Steel, 4); } break;
                case W.Foam:
                    f.At(-4, -3, -8); f.Box(0, -3, 13, 23, Gold, 2, 5.5f).Box(0, 10.6f, 7, 5, Steel, 1, 2.6f).Box(0, -4, 13, 8, Navy, 0.5f, 5.5f).Dot(-2, -4, White, 3, 2).Dot(1.6f, -3, White, 3, 2).Bar(2, 13, 10, 15, 1.5f, Red);
                    f.Extra(); f.At(12, 4); f.Ell(0, 4, 5.4f, 5, FoamM).Ell(3, -3, 5, 4.8f, FoamM).Ell(-2, -8, 4.4f, 4, FoamM).Ell(4, -11, 3.4f, 3, FoamM); break;

                // ================= DESDE EL CIELO =================
                case W.AirStrike:
                    f.At(0, 5, 8); f.Poly(Olive, 2, -14, 1, -20, 9, -15, 9, -8, 3).Bar(-15, 0, 11, 0, 2, Olive, 4.4f).Ell(3, 4, 3.6f, 2.6f, Water);
                    f.Box(1, 7.6f, 17, 2.6f, Olive, 1, 1.4f).Box(1, -4, 21, 2.8f, Olive, 1, 1.4f).Bar(-4, 7, -4, -3, 0.6f, Gun).Bar(7, 7, 7, -3, 0.6f, Gun).Ell(13, 0, 2.4f, 4, Steel).Ell(16, 0, 1, 8, Rope).Ell(-7, 0.6f, 2.4f, 2.4f, Red, 1.4f, false);
                    f.At(-8, -10, -66); Bomb(f, Gun); f.At(6, -13, -66); Bomb(f, Gun); break;
                case W.Napalm:
                    f.At(0, 0); f.Fire(-10, -18, 15, 18).Fire(9, -18, 15, 17).Fire(0, -18, 18, 22);
                    f.At(1, 9, -58, 1.5f); Bomb(f, Red); break;
                case W.Pigeon:
                    f.At(0, -1); f.Poly(Feather, 2, -10, 0, -20, 3, -20, -4, -9, -5);
                    f.Ell(-1, -2, 11, 7, Feather).Bar(7, 1, 11, 7, 4.6f, Feather, 4).Ell(9, 2.4f, 4, 2.4f, Green, 2, false).Poly(Orange, 1.4f, 14, 9, 20, 6, 14, 5).Dot(12, 8, Red, 2, 2);
                    f.Poly(Feather, 3, 3, 1, -6, 17, -13, 15, -9, 1).Line(-3, 6, -9, 15, Feather, 0).Line(-6, 3, -11, 12, Feather, 0);
                    f.At(1, -13, 0); f.Box(0, 0, 12, 6, Red, 1, 3).Box(0, 0, 2, 6, Rope, 0.4f, 1).Line(-3, 5, -3, 3, Skin, 2).Line(3, 5, 3, 3, Skin, 2).Bar(6, 0, 9, 1, 0.7f, Rope).Dot(10, 1.4f, F.FireCore, 4, 2); break;
                case W.MineStrike:
                    for (int i = 0; i < 3; i++)
                    {
                        f.At(-12 + i * 12, i == 1 ? 6 : -4); f.Poly(White, 4, -6.4f, 7, -4, 11.6f, 0, 13, 4, 11.6f, 6.4f, 7).Line(-6, 7, -2, 1, Rope, 2).Line(6, 7, 2, 1, Rope, 2);
                        f.Ell(0, -2.4f, 6, 4, Olive).Box(0, -4.6f, 11, 2.6f, Gun).Ell(0, 1.6f, 1.8f, 1.6f, GlowR);
                    } break;
                case W.Anvil:
                    f.At(0, -1); f.Poly(Gun, 2.4f, -12, -13, 12, -13, 9, -8, 5, -6, 5, 0, -5, 0, -5, -6, -9, -8);
                    f.Poly(Steel, 2.6f, -20, 8, -12, 1, 14, 1, 16, 3, 16, 10, -11, 10).Box(3, 9, 26, 2.4f, Steel, 0.5f, 1, false);
                    f.Extra().Line(-14, 15, -14, 19, White, 4).Line(0, 14, 0, 19, White, 4).Line(12, 15, 12, 19, White, 4); break;
                case W.Meteors:
                    f.At(4, -4); f.Extra().Fire(-10, -2, 14, 24, -8).Fire(0, 4, 13, 18, -9).Fire(-12, -7, 10, 14, -6).Extra(false);
                    f.Ell(2, -4, 11, 10.4f, Rock).Ell(-2, -1, 3, 2.6f, Dark, 2).Ell(6, -8, 2.6f, 2, Dark, 2).Ell(7, 0, 1.6f, 1.6f, Dark, 1);
                    f.Line(-4, -8, -1, -6, F.FireMid, 3).Line(-1, -6, 1, -9, F.FireMid, 3).Line(4, -3, 8, -4, F.FireMid, 3); break;
                case W.Earthquake:
                    f.At(0, -3); f.Poly(Green, 2, -19, 6, -4, 8, -6, 3, -19, 2).Poly(Green, 2, 19, 3, 6, 6, 5, 1, 19, -1);
                    f.Poly(Dirt, 4, -19, 3, -5, 4, -2, -2, -7, -7, -3, -15, -19, -15).Poly(Dirt, 4, 19, 0, 6, 2, 7, -4, 2, -8, 6, -15, 19, -15);
                    f.Ell(-13, -8, 2.4f, 1.8f, Rock).Ell(13, -9, 2.6f, 2, Rock).Ell(0, 13, 2.8f, 2.4f, Rock).Ell(-9, 14, 1.8f, 1.6f, Rock).Ell(9, 11, 2, 1.8f, Rock);
                    f.Poly(F.FireMid, 2, -3, 3, 3, 1, 4, -4, -1, -8, 2, -15, -1, -15, -5, -7, 0, -2); break;
                case W.Geyser:
                    f.At(0, -2); f.Bar(-2, -8, -9, 9, 2, Sludge, 2.6f).Bar(-9, 9, -14, 7, 2.4f, Sludge, 1.6f).Bar(2, -8, 9, 7, 2, Sludge, 2.6f).Bar(9, 7, 14, 4, 2.4f, Sludge, 1.6f).Bar(0, -9, 0, 14, 4.4f, Sludge, 3);
                    f.Ell(-16, 0, 1.6f, 2.6f, Sludge).Ell(16, -3, 1.6f, 2.6f, Sludge).Ell(-6, 17, 1.8f, 2, Sludge).Ell(7, 15, 1.6f, 1.8f, Sludge).Line(-2, -6, -1, 13, Foam, 3).Line(1, -6, 1, 6, Foam, 3).Line(-5, -2, -9, 9, Foam, 2).Line(5, -2, 9, 7, Foam, 2);
                    f.Box(0, -13, 28, 6, Gun, 1.4f, 3).Box(0, -9, 22, 3, Steel, 1, 1.5f).Dot(-10, -13, Steel, 3).Dot(0, -13, Steel, 3).Dot(9, -13, Steel, 3); break;

                // ================= TRUCOS SUCIOS =================
                case W.Swap:
                    f.At(0, 0); f.Ring(0, 0, 13, 5, Red, 22, 150).Ring(0, 0, 13, 5, Blue, 202, 330);
                    f.Poly(Red, 2.4f, 18, 8, 6, 8, 13, -2).Poly(Blue, 2.4f, -18, -8, -6, -8, -13, 2);
                    Rat(f, Fur, Bone, 0.42f, 0, 0); break;
                case W.TiedBalloon:
                    f.At(-1, 5); f.Line(0, -12, 2, -16, Rope, 3).Line(2, -16, 0, -20, Rope, 3).Line(0, -20, 2, -23, Rope, 3);
                    f.Ell(0, 2, 10.6f, 12, Red).Poly(Red, 1.4f, -2.6f, -13, 2.6f, -13, 0, -9).Ell(-4, 6, 2.2f, 3.2f, WhiteS, 2, false).Extra(); Rat(f, Fur, Bone, 0.4f, 7, -14); break;
                case W.Fan:
                    f.At(0, 3); f.Box(0, -14, 5, 9, Gun, 1, 2.4f).Box(0, -18, 19, 4, Gun, 1.6f, 2);
                    f.Ell(0, 2, 14, 14, Navy, 3);
                    for (int i = 0; i < 4; i++) { f.At(0, 5, 20 + i * 90); f.Ell(6, 1.6f, 6, 3.4f, Water); }
                    f.At(0, 5); f.Ring(0, 0, 13.6f, 2, Steel).Ring(0, 0, 8.4f, 0.9f, Steel, 0, 360, false).Ell(0, 0, 3.2f, 3.2f, Brass); break;
                case W.Magnet:
                    f.At(0, -1, -20); f.Ring(0, 2, 10.4f, 8, Red, 0, 180).Box(-10.4f, -4, 8, 12, Red, 0.5f, 4).Box(10.4f, -4, 8, 12, Red, 0.5f, 4).Box(-10.4f, -11, 8, 6, Steel, 0.6f, 4).Box(10.4f, -11, 8, 6, Steel, 0.6f, 4);
                    f.Extra(); f.At(-10, -15); f.Line(-4, 0, -6, -3, GlowC, 3).Line(1, -1, 1, -4, GlowC, 3); f.At(9, -10); f.Line(3, -4, 6, -6, GlowC, 3).Line(6, 0, 9, -1, GlowC, 3); break;
                case W.Glue:
                    f.At(-4, 2, 12); f.Box(-7, -8, 7, 14, Navy, 2, 3.4f).Box(-1, 3, 25, 10, Gold, 3, 4.6f).Tube(11, 18, 3, 2.6f, Steel, 1.6f).Ring(-1, -4.6f, 3.4f, 1.4f, Navy).Box(-2, 3, 11, 4, Orange, 1, 2);
                    f.Extra(); f.At(14, 3); f.Ell(0, 1, 2.8f, 3.4f, GlueM).Bar(0, -3, 0, -11, 1.8f, GlueM, 2.4f).Ell(0, -15, 5, 2.4f, GlueM); break;
                case W.ShrinkRay: RayGun(f, GlowP, Pink, -1); break;
                case W.GrowRay: RayGun(f, GlowG, Lime, 1); break;
                case W.Plunger:
                    f.At(0, 0, 42); f.Bar(-20, 0, 7, 0, 1.9f, Wood).Poly(Red, 4.6f, 6, 3.4f, 12, 8.4f, 17, 8.4f, 17, -8.4f, 12, -8.4f, 6, -3.4f).Box(17, 0, 3.4f, 18, Red, 1.4f, 1.8f).Box(-13, 0, 3, 5.4f, Brass, 1, 1.5f);
                    f.Extra(); f.At(-8, -14); f.Line(-3, 2, 2, -2, Rope, 3).Line(2, -2, 8, 0, Rope, 3).Line(8, 0, 13, -3, Rope, 3); break;
                case W.MysteryBox:
                    f.At(0, -2); f.Box(0, -3, 28, 24, Purple, 1.4f, 3).Box(0, 10, 32, 6.4f, Purple, 1.4f, 3).Box(-11, -3, 3, 24, Gold, 0.5f, 1.5f).Box(11, -3, 3, 24, Gold, 0.5f, 1.5f).Ell(-6, 15.4f, 5, 3, Gold).Ell(6, 15.4f, 5, 3, Gold).Ell(0, 14, 2.6f, 2.4f, Gold);
                    f.Ring(0, 0.6f, 4.4f, 3, Gold, -70, 190).Box(0.6f, -5.4f, 3, 4.6f, Gold, 0.6f, 1.4f).Ell(0.6f, -11, 1.9f, 1.8f, Gold); break;

                // ================= AGUA, POLÍTICA Y UTILIDADES =================
                case W.WaterGun:
                    f.At(-2, 1, 10); f.Box(-9, -8, 7, 14, Orange, 2, 3.4f).Box(-2, 8, 15, 7.6f, Water, 3, 3.8f).Box(-1, 1.6f, 28, 7, Lime, 2.6f, 3.5f).Box(-1, 1.6f, 11, 3, Orange, 1, 1.5f).Tube(12, 17, 2, 2.4f, Orange).Ring(-2, -5, 3.4f, 1.4f, Orange);
                    f.Extra(); f.At(16, 6); f.Bar(0, 0, 1.6f, 1, 1.3f, Water).Ell(2, -5, 1.8f, 2, Water).Ell(-2, -9, 1.6f, 1.9f, Water); break;
                case W.WaterBalloon:
                    f.At(0, 2, -10); f.Ell(0, 0, 13, 14, Blue).Poly(Blue, 1.4f, -3.4f, -18, 3.4f, -18, 0, -12).Ring(0, -13.6f, 2, 1.4f, Navy).Ell(-5, 5, 2.8f, 4, WhiteS, 2, false);
                    f.Extra(); f.At(0, 0); f.Ell(-15, -12, 2, 2.6f, Water).Ell(15, -9, 2.2f, 2.8f, Water).Ell(12, -15, 1.6f, 2, Water); break;
                case W.Promise:
                    f.At(-4, 0, 12, 0.94f); f.Box(-8, -9, 4.6f, 11, Gun, 1.6f, 2.3f).Poly(White, 4, -12, 4, -4, 5, -4, -5, -12, -4).Poly(Red, 6, -5, 4.6f, 13, 14, 13, -14, -5, -4.6f).Ell(13, 0, 3, 14, Red, 2).Ell(13.4f, 0, 1.6f, 10, Dark, 1.5f);
                    f.Extra(); f.At(14, 3); f.Line(0, 9, 3, 11, Gold, 4).Line(1, 1, 4, 1, Gold, 4).Line(0, -8, 3, -10, Gold, 4); break;
                case W.Budget:
                    f.At(0, -6, -6); f.Box(0, 0, 32, 15, Green, 1, 1.6f).Box(0, 0, 27, 10.6f, Lime, 1, 1, false).Ell(0, 0, 4.8f, 4.8f, Green).Dot(0, 0, Bone, 3, 3);
                    f.At(1, 3, 0, 0.92f); f.Bar(-9, -8, 9, 9, 1.9f, Steel, 1.5f).Bar(9, -8, -9, 9, 1.9f, Steel, 1.5f).Ring(-11.6f, 11, 4.4f, 2.8f, Red).Ring(11.6f, 11, 4.4f, 2.8f, Red).Ell(0, 0.4f, 1.8f, 1.8f, Brass); break;
                case W.Medkit:
                    f.At(0, -1); f.Ring(0, 11, 6, 3, Gun, -10, 190).Box(0, -2, 34, 25, White, 3, 4).Box(0, 8, 34, 2, Steel, 0.4f, 1).Box(0, -3, 6, 17, Red, 1, 2).Box(0, -3, 17, 6, Red, 1, 2).Box(0, -3, 5, 5, Red, 0.5f, 9, false).Box(-12, 9, 4, 4, Brass).Box(12, 9, 4, 4, Brass); break;
                case W.Scales:
                    f.At(0, -1); f.Box(0, -15, 20, 4, Brass, 1.4f, 2).Bar(0, -13, 0, 14, 1.7f, Brass).Ell(0, 16, 2.6f, 2.6f, Gold).Bar(-14, 12, 14, 8, 1.4f, Brass);
                    f.Line(-14, 12, -18, 1, Rope, 3).Line(-14, 12, -10, 1, Rope, 3).Line(14, 8, 10, -3, Rope, 3).Line(14, 8, 18, -3, Rope, 3);
                    f.Poly(Gold, 2.4f, -20, 1, -8, 1, -11, -4, -17, -4).Poly(Gold, 2.4f, 8, -3, 20, -3, 17, -8, 11, -8).Poly(Red, 1.8f, 14, -2.6f, 10.6f, 1, 12, 3.4f, 14, 2, 16, 3.4f, 17.4f, 1); break;
                case W.SelectRat:
                    Rat(f, Fur, Bone, 0.95f, -1, -6); f.At(0, 12); f.Poly(Gold, 3, -5, 6, 5, 6, 5, 1, 9, 1, 0, -7, -9, 1, -5, 1); break;
                case W.None:
                    f.At(0, -2); f.Box(0, -12, 12, 9, Navy, 1.4f, 3).Box(0, -2, 19, 15, Skin, 5, 6);
                    f.Bar(-7, 4, -8.6f, 13, 2.4f, Skin).Bar(-2.4f, 5, -2.8f, 17, 2.5f, Skin).Bar(2.6f, 5, 3.2f, 16, 2.5f, Skin).Bar(7.2f, 3, 9.6f, 11, 2.2f, Skin).Bar(-8, -3, -15, 3, 2.6f, Skin);
                    f.Ring(-4, -4, 7, 1, Skin, -40, 60, false); break;
                default: return Draw3(f, id);
            }
            return f;
        }

        private static float Mathf_Abs(float v) => v < 0f ? -v : v;
        private static readonly M GlowC = new M(M.C(16, 90, 140), M.C(30, 150, 200), M.C(80, 214, 240), M.C(160, 244, 255), M.C(236, 255, 255), true);
        private static readonly M GlowY = new M(M.C(220, 150, 20), M.C(250, 190, 40), M.C(255, 226, 90), M.C(255, 244, 160), M.C(255, 255, 230), true);
        private static readonly M Portal = new M(M.C(50, 210, 236), M.C(36, 130, 210), M.C(46, 70, 170), M.C(44, 40, 120), M.C(30, 22, 74), true);
        private static readonly M FoamM = new M(240, 228, 178, 0.96f);
        private static readonly M GlueM = new M(246, 228, 96, 0.9f);
        private static readonly M WhiteS = new M(M.C(255, 210, 210), M.C(255, 230, 230), M.C(255, 240, 240), M.C(255, 250, 250), M.C(255, 255, 255), false);

        /// <summary>Tufo que sube en ese.</summary>
        private static void Wavy(F f, int i) => f.Line(0, 0, 2, 2, Lime, 2).Line(2, 2, 0, 5, Lime, 2).Line(0, 5, 2, 8 - i, Lime, 3);
        private static void Bee(F f) => f.Ell(-1, 3, 2, 2.6f, White).Ell(2, 3, 2, 2.6f, White).Ell(0, 0, 4.4f, 3, Gold).Line(-1, 2, -1, -2, Dark, 0).Line(2, 2, 2, -2, Dark, 0);
        private static void Bomb(F f, M m) => f.Poly(Steel, 1, -5, 0, -9, 4, -3, 2).Poly(Steel, 1, -5, 0, -9, -4, -3, -2).Bar(-3, 0, 4, 0, 2.6f, m, 3).Dot(6, 0.6f, Gold, 3, 1);
        private static void RayGun(F f, M glow, M shell, int dir)
        {
            f.At(-3, 1, 12);
            f.Box(-8, -9, 6, 13, Navy, 2, 3).Ell(-3, 3, 11, 7, shell).Tube(6, 13, 3, 3, Steel, 2.2f).Ring(-1, -5.6f, 3.2f, 1.4f, Steel);
            f.Tube(8, 9.4f, 3, 4.6f, Brass).Tube(11, 12.4f, 3, 3.8f, Brass).Ell(-4, 4, 4.4f, 3.4f, glow).Ell(15, 3, 2.6f, 2.6f, glow).Poly(Red, 1.4f, -10, 8, -14, 14, -5, 9);
            f.Extra(); f.At(12, -11);
            if (dir > 0) f.Poly(glow, 2.4f, 0, 6, 6, 0, 2.4f, 0, 2.4f, -6, -2.4f, -6, -2.4f, 0, -6, 0);
            else f.Poly(glow, 2.4f, 0, -6, 6, 0, 2.4f, 0, 2.4f, 6, -2.4f, 6, -2.4f, 0, -6, 0);
        }
    }
}
