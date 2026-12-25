using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — Los trastos de WeaponIcons.Show28, listos para la partida (32 píxeles por unidad).</summary>
    public static partial class WeaponArt
    {
        public static Sprite ScaleStand() => Forged("balanza_pie", WeaponIcons.ScaleStand, 0.5f, 0.5f);
        public static Sprite ScaleBeam() => Forged("balanza_cruz", WeaponIcons.ScaleBeam, 0.5f, 0.5f);
        /// <summary>Cuelga de su pivote.</summary>
        public static Sprite ScalePan() => Forged("balanza_plato", WeaponIcons.ScalePan, 0.5f, 37f / 40f);
        public static Sprite HeartBit() => Forged("corazoncito", WeaponIcons.HeartBit, 0.5f, 0.5f);
        public static Sprite Drum() => Forged("tambor", WeaponIcons.Drum, 0.5f, 0.5f);
        public static Sprite DrumPointer() => Forged("tambor_flecha", WeaponIcons.DrumPointer, 0.5f, 0.5f);
        /// <summary>El muelle, apoyado en su pivote. Mide <see cref="SpringTall"/> de alto.</summary>
        public static Sprite SpringToy() => Forged("muelle_grande", WeaponIcons.SpringToy, 0.5f, 1f / 40f);
        public const float SpringTall = 37f / 32f;
        public static Sprite MoleDigger(int frame) => Forged("topo" + frame % 3, () => WeaponIcons.MoleDigger(frame % 3), 0.5f, 0.5f);
        public static Sprite WeldMask() => Forged("careta", WeaponIcons.WeldMask, 0.5f, 0.5f);
        /// <summary>El esqueleto por rayos X: mismos pies que una rata.</summary>
        public static Sprite XRayRat(int frame) => Forged("rayosx" + frame % 2, () => WeaponIcons.XRayRat(frame % 2), 0.5f, 9f / 48f);
        public static Sprite Frizz() => Forged("pelos", WeaponIcons.Frizz, 0.5f, 10f / 28f);
        /// <summary>El paracaídas de la mina: cuelga la carga de su pivote.</summary>
        public static Sprite MineChute() => Forged("paraca_mina", WeaponIcons.MineChute, 0.5f, 2f / 44f);
    }
}
