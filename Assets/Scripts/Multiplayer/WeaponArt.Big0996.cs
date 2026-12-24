using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.6 — Los dibujos grandes de la forja (<see cref="WeaponIcons"/>), listos para la partida.</summary>
    public static partial class WeaponArt
    {
        private static readonly Dictionary<string, Sprite> forged = new();

        /// <param name="pivot">0..1 del cuadro</param>
        private static Sprite Forged(string key, System.Func<IconForge> draw, float px, float py, float ppu = 32f)
        {
            if (ordering) { OrderForge(key, draw); return null; }
            if (forged.TryGetValue(key, out var s) && s != null) return s;
            var b = Collect(forging, key, () => { var f = draw(); return (f.Bake(), f.Px); });
            s = WeaponIcons.ToSprite("forja_" + key, b.Item1, b.Item2, new Vector2(px, py), ppu * IconForge.Q);
            forged[key] = s;
            return s;
        }

        public static Sprite Helicopter() => Forged("heli", WeaponIcons.HeliBody, 0.5f, 0.5f);
        public static Sprite HeliRotor(int frame) => Forged("rotor" + frame, () => WeaponIcons.HeliRotor(frame), 0.5f, 0.5f);
        public static Sprite Moab() => Forged("moab", WeaponIcons.MoabBomb, 0.5f, 0.5f);
        public static Sprite WormHead(int frame) => Forged("gusano" + frame, () => WeaponIcons.WormHead(frame), 0.5f, 0.5f);
        public static Sprite WormRing() => Forged("anillo", WeaponIcons.WormRing, 0.5f, 0.5f);
        public static Sprite RadSign() => Forged("radiacion", WeaponIcons.RadSign, 0.5f, 0.03f);
        public static Sprite GluePuddle() => Forged("charcopega", WeaponIcons.GluePuddle, 0.5f, 0.06f);

        /// <summary>Comunicador en la mano.</summary>
        public static Sprite Radio() => Make("radio", new Vector2(4f, 3f), 32f,
            ".r......",
            ".o......",
            ".o......",
            "oooooooo",
            "oDmmmmDo",
            "oDooooDo",
            "oDmmmmDo",
            "oDLLLLDo",
            "oDDDDDDo",
            "oDrDzDDo",
            "oDDDDDDo",
            "oooooooo");

        /// <summary>Granada gorda del helicóptero, con banda roja.</summary>
        public static Sprite HeliGrenade() => Make("heligrenade", new Vector2(4f, 4f), 32f,
            "...oo...",
            "..ommo..",
            ".oTTTTo.",
            "oTtTTTTo",
            "orrrrrro",
            "oTTTTTTo",
            "oTTTTTTo",
            ".oTTTTo.",
            "..oooo..");

        /// <summary>Gancho y campanilla para llamar al gusano.</summary>
        /// <summary>1.0: la aspiradora y la caña (el dibujo bueno sale de <see cref="WeaponIcons"/>; esto da el tamaño).</summary>
        public static Sprite Vacuum() => Make("vacuum", new Vector2(6f, 4f), 32f,
            "...oooooo...........", "..oBBBBBBo..........", ".oBBBBBBBBo.......oo", ".oBBBBBBBBommmmmmomo", ".oBBBBBBBBommmmmmomo", ".oBBBBBBBBo.......oo", "..oBBBBBBo..........", "...oooooo...........");
        public static Sprite Rod() => Make("fishrod", new Vector2(5f, 3f), 32f,
            "..............................", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "...ommmo......................", "...ommmo......................", "....ooo.......................");

        public static Sprite WormThumper() => Make("thumper", new Vector2(3f, 1f), 32f,
            ".oooo..",
            "ommmmo.",
            ".oMMo..",
            "..oo...",
            "..bb...",
            ".ommo..",
            ".oMMo..",
            ".ommo..",
            "..oo...",
            "..oo...",
            "...o...");
    }
}
