using System.Collections.Generic;
using F = Ratms.Networking.IconForge;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.7 — Las armas EN LA MANO (y en vuelo) salen del mismo dibujo que su icono, puestas
    ///  en horizontal, sin adornos y al tamaño que tenían. La clave es la de <see cref="WeaponArt"/>.
    /// </summary>
    public static partial class WeaponIcons
    {
        public readonly struct HandPose
        {
            public readonly W Id; public readonly float Turn; public readonly bool Long; public readonly float Grow;
            /// <param name="turn">grados que hay que girar el icono para que apunte a la derecha</param>
            /// <param name="grow">retoque de tamaño (1 = el de antes)</param>
            /// <param name="along">true: se ajusta a lo largo (fusiles); false: por tamaño</param>
            public HandPose(W id, float turn, bool along = false, float grow = 1f) { Id = id; Turn = turn; Long = along; Grow = grow; }
        }

        public static readonly Dictionary<string, HandPose> Hands = new()
        {
            ["bazooka"] = new(W.Bazooka, -32, true), ["stickgrenade"] = new(W.Grenade, -40, true), ["shotgun"] = new(W.Shotgun, -32, true),
            ["bat"] = new(W.Bat, -45, true), ["missile"] = new(W.Homing, -38, true), ["mgun"] = new(W.MachineGun, -30, true), ["flamer"] = new(W.Flamethrower, -38, true), ["health"] = new(W.Medkit, 0),
            ["sniper"] = new(W.Sniper, -34, true), ["bayonet"] = new(W.Bayonet, -38, true), ["shovel"] = new(W.Shovel, 48, true),
            ["pistol"] = new(W.Pistol, -12, true), ["revolver"] = new(W.Roulette, -14, true), ["prod"] = new(W.Prod, -40, true), ["blowtorch"] = new(W.Blowtorch, 0, true),
            ["watergun"] = new(W.WaterGun, -10, true), ["gluegun"] = new(W.Glue, -16, true), ["megaphone"] = new(W.Promise, -12, true),
            ["raygrow"] = new(W.GrowRay, -12, true), ["rayshrink"] = new(W.ShrinkRay, -12, true), ["plunger"] = new(W.Plunger, -42, true),
            ["rocket"] = new(W.Fireworks, -48, true), ["ratcannon"] = new(W.RatCannon, 0), ["bow"] = new(W.Bow, -38, false, 1.6f), ["fist"] = new(W.FirePunch, -90),
            ["mortar"] = new(W.Mortar, -16, false, 1.2f), ["mine"] = new(W.Mine, 0), ["gascan"] = new(W.GasCan, 0), ["cheese"] = new(W.Cheese, 0),
            ["holycheese"] = new(W.HolyCheese, 0), ["sandbags"] = new(W.Sandbags, 0), ["cluster"] = new(W.ClusterBomb, 0), ["banana"] = new(W.Banana, 0),
            ["molotov"] = new(W.Molotov, 18), ["fireball"] = new(W.Fireball, 0), ["anvil"] = new(W.Anvil, 0), ["meteor"] = new(W.Meteors, 0),
            ["kamikaze"] = new(W.Kamikaze, 0), ["spring"] = new(W.SuperJump, 0), ["scales"] = new(W.Scales, 0), ["drill"] = new(W.Drill, 0),
            ["waterballoon"] = new(W.WaterBalloon, 10), ["boomerang"] = new(W.Boomerang, 0), ["fan"] = new(W.Fan, 0), ["magnet"] = new(W.Magnet, 20),
            ["foamcan"] = new(W.Foam, 8), ["nest"] = new(W.Hornets, 0), ["cart"] = new(W.Cart, 0), ["mystery"] = new(W.MysteryBox, 0),
            ["jetpack"] = new(W.Jetpack, 0), ["dynamite"] = new(W.Dynamite, 8),
            ["vacuum"] = new(W.Vacuum, 0, true, 1.05f), ["fishrod"] = new(W.Rod, -36, true, 1.05f),
        };

        public static F DrawHand(string key)
        {
            var h = Hands[key];
            bool gore = Gore.TryGetValue(h.Id, out var draw);
            var f = new F(gore ? 96 : 58) { Hand = true };
            f.Base(0f, 0f, h.Turn, 1f);
            return gore ? draw(f) : DrawOn(f, h.Id);
        }

        /// <summary>El dibujo recortado: píxeles (fila 0 = abajo) y su tamaño.</summary>
        public static (F.Pic pic, float w, float h) BakeHand(string key)
        {
            var f = DrawHand(key);
            var pic = f.Crop(f.Bake(f.N > 58 ? 1.5f : 1.25f));   // las repintadas van al doble de fino: el contorno, también
            return (pic, (float)pic.w / F.Q, (float)pic.h / F.Q);
        }

        /// <summary>Unidades de juego (píxeles de los de antes) por unidad de la forja, para ocupar lo mismo que el dibujo viejo.</summary>
        public static float HandScale(string key, float w, float h, float uw, float uh)
            => Hands[key].Grow * (Hands[key].Long ? w / uw : (float)System.Math.Sqrt(w * h / (uw * uh)));
    }
}
