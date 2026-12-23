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
            if (forged.TryGetValue(key, out var s) && s != null) return s;
            var f = draw();
            var tex = new Texture2D(f.N, f.N, TextureFormat.RGBA32, false) { name = "forja_" + key, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(f.Bake());
            tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, f.N, f.N), new Vector2(px, py), ppu, 0, SpriteMeshType.FullRect);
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
