using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.30 — Lo de la segunda ronda que sale suelto en la partida: obuses, cohetes, lapa, cañón montado y chaleco.</summary>
    public static partial class WeaponArt
    {
        private static IconForge Turned(float deg) { var f = World(); return f.Base(0f, 0f, deg, 1f); }   // el icono, tumbado y mirando a la derecha

        public static Sprite ShellBody() => Forged("obus_mortero", () => WeaponIcons.GShell(World()), 0.5f, 0.5f, 74f);
        public static Sprite HomingBody() => Forged("teledirigido", () => WeaponIcons.GHoming(Turned(-38f)), 0.5f, 0.5f, 62f);
        public static Sprite ArrowBody() => Forged("flecha_hueso", () => WeaponIcons.GArrow(World()), 0.5f, 0.5f, 142f);
        public static Sprite ClusterBody() => Forged("racimo_bola", () => WeaponIcons.GCluster(World()), 0.5f, 0.5f, 80f);
        public static Sprite ClusterBaby() => Forged("racimo_cria", () => WeaponIcons.GBomblet(new IconForge(28) { Hand = true }), 0.5f, 0.5f, 52f);
        public static Sprite CupBody() => Forged("ventosa", () => WeaponIcons.GPlungerCup(new IconForge(40) { Hand = true }), 0.5f, 7.6f / 40f, 128f);
        /// <summary>Los cartuchos y el reloj, encima de la kamikaze.</summary>
        public static Sprite VestBody() => Forged("chaleco", () => WeaponIcons.GKamikaze(World(), true), 0.5f, 0.38f, 62f);

        // El cañón montado: tubo, rueda y madero, con las medidas de antes (la boca, a GadgetArt.CannonMouth del eje)
        public static Sprite CannonTube() => Forged("canon_tubo", () => WeaponIcons.GCannonTube(World()), (42f - 6.6f) / 84f, 0.5f, 35f);
        public static Sprite CannonWheelBody() => Forged("canon_rueda", () => WeaponIcons.GCannonWheel(new IconForge(34) { Hand = true }), 0.5f, 0.5f, 31f);
        public static Sprite CannonTrailBody() => Forged("canon_madero", () => WeaponIcons.GCannonTrail(new IconForge(44) { Hand = true }), 35f / 44f, 26f / 44f, 32f);

        /// <summary>La lapa, con los turnos que le quedan.</summary>
        /// <param name="state">1 = el otro paso de las patas · 2 = pantalla encendida (se suman)</param>
        public static Sprite LimpetBody(int left, int state) => Forged($"lapa{left}_{state & 3}", () => WeaponIcons.GLimpet(new IconForge(44) { Hand = true }.Base(0f, 0f, 0f, 0.5f), state & 1, (state & 2) != 0, left), 0.5f, 0.5f, 38f);
    }
}
