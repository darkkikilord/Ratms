using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.20 — LO QUE HACE CADA ARMA, EN NÚMEROS, para su ficha del TAB.
    ///  Son los valores de lleno, con las reglas normales (el modo Caos y los cuerpos los cambian).
    ///  Si se toca el daño de un arma en su código, hay que cambiarlo también aquí.
    /// </summary>
    public static class WeaponStats
    {
        public readonly struct Data
        {
            public readonly string damage; public readonly int power; public readonly float zone, push; public readonly bool wind;
            public Data(string damage, int power, float zone, float push, bool wind = false) { this.damage = damage; this.power = power; this.zone = zone; this.push = push; this.wind = wind; }
        }

        private static Data One(int d, float zone, float push, bool wind = false) => new(d.ToString(), d, zone, push, wind);

        /// <summary>false = esa arma no va de hacer daño (cuerda, sacos, botiquín…): su ficha no lleva barras.</summary>
        public static bool Of(WeaponsMenuUI.WeaponId id, out Data d)
        {
            d = id switch
            {
                WeaponsMenuUI.WeaponId.Bazooka => One(50, 2.5f, Push.Bazooka, true),
                WeaponsMenuUI.WeaponId.Grenade => One(45, 3f, Push.Grenade, true),
                WeaponsMenuUI.WeaponId.Dynamite => One(90, 4f, Push.Dynamite),
                WeaponsMenuUI.WeaponId.Shotgun => new("2×35", 70, 0.45f, 6f),
                WeaponsMenuUI.WeaponId.Bat => One(50, 0f, 14f),
                WeaponsMenuUI.WeaponId.MachineGun => new("14×4", 56, 0f, 1f),
                WeaponsMenuUI.WeaponId.ClusterBomb => new("30 + 5×22", 90, 2.2f, Push.Cluster, true),
                WeaponsMenuUI.WeaponId.AirStrike => new("5×32", 96, 1.9f, Push.AirBomb),
                WeaponsMenuUI.WeaponId.RatBomb => One(50, 2.6f, Push.RatBomb),
                WeaponsMenuUI.WeaponId.Mine => One(45, 2.4f, Push.Mine),
                WeaponsMenuUI.WeaponId.Pigeon => One(40, 2.2f, Push.Pigeon),
                WeaponsMenuUI.WeaponId.Mortar => new("35 + 4×15", 70, 2f, Push.Mortar),
                WeaponsMenuUI.WeaponId.Cheese => One(35, 2.2f, Push.Cheese, true),
                WeaponsMenuUI.WeaponId.Bayonet => One(22, 0f, 9f),
                WeaponsMenuUI.WeaponId.HolyCheese => One(100, 6f, Push.HolyCheese, true),
                WeaponsMenuUI.WeaponId.Sniper => One(45, 0f, 4f),
                WeaponsMenuUI.WeaponId.Bow => One(16, 0f, 2f, true),
                WeaponsMenuUI.WeaponId.Banana => new("40 + 5×25", 90, 2.2f, Push.Banana, true),
                WeaponsMenuUI.WeaponId.Fireball => One(30, 1.5f, Push.Fireball),
                WeaponsMenuUI.WeaponId.Homing => One(45, 2f, Push.Homing),
                WeaponsMenuUI.WeaponId.Anvil => new("40 + 20", 60, 1.2f, 2f),
                WeaponsMenuUI.WeaponId.Earthquake => One(8, 6f, 3f),
                WeaponsMenuUI.WeaponId.RabidRat => new("4×14", 56, 1.7f, 3f),
                WeaponsMenuUI.WeaponId.GrannyRat => new("10 + 60", 70, 3.2f, Push.Granny),
                WeaponsMenuUI.WeaponId.Mole => One(50, 2.4f, Push.Mole),
                WeaponsMenuUI.WeaponId.Stampede => new("9×4", 36, 0f, 10f),
                WeaponsMenuUI.WeaponId.Pistol => new("3×12", 36, 0f, 2f),
                WeaponsMenuUI.WeaponId.FirePunch => One(30, 0f, 12f),
                WeaponsMenuUI.WeaponId.Prod => One(3, 0f, 8f),
                WeaponsMenuUI.WeaponId.Kamikaze => One(60, 3f, Push.Kamikaze),
                WeaponsMenuUI.WeaponId.Boomerang => One(22, 0f, 5f),
                WeaponsMenuUI.WeaponId.HeliGrenade => One(55, 2.9f, Push.HeliGrenade),
                WeaponsMenuUI.WeaponId.Moab => One(90, 6f, Push.Moab),
                WeaponsMenuUI.WeaponId.Worm => One(24, 0f, Push.Worm),
                _ => default,
            };
            return d.damage != null;
        }
    }
}
