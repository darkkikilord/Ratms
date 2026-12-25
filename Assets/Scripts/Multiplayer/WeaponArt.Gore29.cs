using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.29 — Lo repintado que sale suelto en la partida: cajas, barril, mina, queso y las tres ratas de usar y tirar.</summary>
    public static partial class WeaponArt
    {
        private static IconForge World() => new IconForge(WeaponIcons.GoreSize) { Hand = true };   // sin los adornos del icono

        /// <summary>Cajas que caen del cielo. El pivote, en el suelo.</summary>
        public static Sprite CrateBox() => Forged("caja_armas", () => WeaponIcons.GCrate(World()), 0.5f, 22.5f / 84f, 66f);
        public static Sprite MedBox() => Forged("caja_botiquin", () => WeaponIcons.GMedkit(World()), 0.5f, 20.5f / 84f, 64f);
        /// <summary>Barril: mide lo que su caja de choque (0,72 × 0,84). El pivote, en el centro (rueda).</summary>
        public static Sprite BarrelBody() => Forged("barril_viejo", () => WeaponIcons.GBarrel(World()), 0.5f, 0.5f, 66f);
        /// <param name="state">1 = encendida · 2 = pisada (se suman)</param>
        public static Sprite MineBody(int state) => Forged("mina_cuerpo" + (state & 3), () => WeaponIcons.GMine(World(), (state & 1) != 0, (state & 2) != 0, false), 0.5f, 29f / 84f, 80f);
        public static Sprite HolyWheel() => Forged("queso_gordo", () => WeaponIcons.GHolyCheese(World()), 0.5f, 38f / 84f, 44f);

        /// <summary>El carro, partido para que la rata vaya dentro. El pivote, en el suelo y entre las dos ruedas.</summary>
        public static Sprite CartBody(bool front) => Forged(front ? "carro_delante" : "carro_detras", () => WeaponIcons.GCart(World(), front ? 1 : 2), 46.5f / 84f, 15.7f / 84f, 38f);
        public static Sprite CartTyre() => Forged("carro_rueda", () => WeaponIcons.GCartWheel(new IconForge(24) { Hand = true }), 0.5f, 0.5f, 62f);
        public static Sprite RocketBody() => Forged("cohete_bazuca", () => WeaponIcons.GRocket(World()), 0.5f, 0.5f, 135f);

        // Ratas que andan solas: cuatro pasos. El pivote, en las patas.
        public static Sprite BombRat(int step) => Forged("rata_bomba" + (step & 3), () => WeaponIcons.GRatBomb(World(), step & 3), 0.5f, 22f / 84f, 58f);
        public static Sprite RabidRat(int step) => Forged("rata_rabiosa" + (step & 3), () => WeaponIcons.GRabid(World(), step & 3), 0.5f, 23f / 84f, 58f);
        public static Sprite GrannyRat(int step) => Forged("rata_abuela" + (step & 3), () => WeaponIcons.GGranny(World(), step & 3), 0.5f, 22f / 84f, 58f);
        public static Sprite[] Steps(System.Func<int, Sprite> walk) => new[] { walk(0), walk(1), walk(2), walk(3) };
    }
}
