using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — Los aparatos (dibujos en WeaponIcons.Bomber28 y WeaponIcons.Fleet28), listos para la partida.</summary>
    public static partial class WeaponArt
    {
        /// <summary>El bombardero; con la bodega abierta o cerrada. Las hélices van aparte.</summary>
        public static Sprite Plane(bool open) => open ? Forged("bombardero_abierto", () => WeaponIcons.Bomber(true), 0.5f, 0.5f) : Forged("bombardero", () => WeaponIcons.Bomber(false), 0.5f, 0.5f);
        public static Sprite BomberProp(int frame) => Forged("helicegorda" + frame % 3, () => WeaponIcons.BomberProp(frame % 3), 0.5f, 0.5f);
        /// <summary>El reactor (la MOAB que lleva debajo va aparte).</summary>
        public static Sprite Jet() => Forged("reactor", WeaponIcons.Jet, 0.5f, 0.5f);
        public static Sprite JetFlame(int frame) => Forged("llamarada" + frame % 3, () => WeaponIcons.JetFlame(frame % 3), 66f / 72f, 0.5f);
        /// <summary>El fumigador, con los bidones o ya sin ellos.</summary>
        public static Sprite Burner(bool empty) => empty ? Forged("fumigador_vacio", () => WeaponIcons.Burner(true), 0.5f, 0.5f) : Forged("fumigador", () => WeaponIcons.Burner(false), 0.5f, 0.5f);
        /// <summary>La MOAB: cuatro bombas distintas (0-3).</summary>
        public static Sprite Moab(int kind) => Forged("moab" + (kind & 3), () => WeaponIcons.MoabOf(kind & 3), 0.5f, 0.5f);
        /// <summary>La cuarta, aparte: el horneado previo solo pide de la 0 a la 2.</summary>
        public static Sprite MoabLast() => Moab(3);
        public static Sprite Drogue() => Forged("frenado", WeaponIcons.Drogue, 66f / 72f, 0.5f);
        /// <summary>El helicóptero: el gordo de la granada o, con <paramref name="gun"/>, el de ataque.</summary>
        public static Sprite Helicopter(bool gun) => gun ? Forged("heli_avispa", WeaponIcons.HeliWasp, 0.5f, 0.5f) : Forged("heli_gorda", WeaponIcons.HeliFat, 0.5f, 0.5f);
    }
}
