using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — FICHA DE LAS ARMAS DE LA MACRO ACTUALIZACIÓN (ids 51-70). Todo lo
    ///  que el arsenal (TAB), las reglas y las cajas necesitan saber de cada una:
    ///  nombre, icono, cómo se usa, si hace falta tener brazos, si se apunta con
    ///  el ratón, munición inicial y cuántas trae una caja. Así cada arma nueva
    ///  se describe en UN sitio y <see cref="WeaponsMenuUI"/> solo pregunta aquí.
    ///
    ///  El comportamiento está en <c>NetworkTrenchArsenal.Fun.cs</c> (entrada y
    ///  servidor) y <c>NetworkGadget.Fun.cs</c> (proyectiles).
    /// </summary>
    public static class Arsenal050
    {
        /// <summary>¿Es un arma de la 0.50?</summary>
        public static bool IsNew(W id) => (int)id >= 51 && (int)id <= 77;

        /// <summary>¿Ya está hecha? (las que no, no salen en el TAB ni en las cajas)</summary>
        public static bool Ready(W id) => !IsNew(id) || id switch
        {
            W.Swap or W.TiedBalloon or W.Geyser or W.Roulette or W.Promise or W.Budget or W.Fireworks or W.Boomerang => true,
            W.Fan or W.Magnet or W.Foam or W.Glue or W.Hornets or W.ShrinkRay or W.GrowRay => true,
            W.RatCannon or W.Cart or W.Plunger or W.Limpet or W.MysteryBox => true,
            W.Jetpack => true,   // 0.84
            W.HeliGrenade or W.HeliGun or W.Moab or W.Worm => true,   // 0.99.6
            W.Vacuum or W.Rod => true,   // 1.0
            _ => false,
        };

        public static string NameEs(W id) => id switch
        {
            W.Swap => "Cambiazo",
            W.TiedBalloon => "Globo atado",
            W.Geyser => "Géiser de cloaca",
            W.Roulette => "Ruleta rusa",
            W.Promise => "Promesa electoral",
            W.Budget => "Recorte de presupuesto",
            W.Fireworks => "Fuegos artificiales",
            W.Boomerang => "Bumerán",
            W.Fan => "Ventilador",
            W.Magnet => "Imán",
            W.Foam => "Espuma expansiva",
            W.Glue => "Lanzapegamento",
            W.Hornets => "Avispero",
            W.ShrinkRay => "Rayo encogedor",
            W.GrowRay => "Rayo agrandador",
            W.RatCannon => "Cañón de rata",
            W.Cart => "Carrito del súper",
            W.Plunger => "Desatascador con correa",
            W.Limpet => "Bomba lapa",
            W.MysteryBox => "Caja misteriosa",
            W.Jetpack => "Jetpack",
            W.HeliGrenade => "Helicóptero granadero",
            W.HeliGun => "Helicóptero ametrallador",
            W.Moab => "MOAB",
            W.Worm => "Gusano de arena",
            W.Vacuum => "Aspiradora de restos",
            W.Rod => "Caña de pescar",
            _ => null,
        };

        public static string HowTo(W id) => id switch
        {
            W.Swap => "Haz clic en cualquier rata: os cambiáis de sitio. Tú a su cueva calentita, ella a tu saliente junto al agua.",
            W.TiedBalloon => "Haz clic en una rata: le atas un globo y sube flotando con el viento. Si alguien le hace daño, el globo revienta y se pega la hostia.",
            W.Geyser => "Haz clic en el suelo: revienta una tubería y un chorro de agua de cloaca lanza por los aires lo que haya encima.",
            W.Roulette => "W/S apunta y ESPACIO dispara un revólver enorme... pero 1 de cada 6 veces te sale por la culata.",
            W.Promise => "ESPACIO: prometes el mayor ataque de la historia. Casi nunca se cumple. Casi.",
            W.Budget => "ESPACIO: a cada equipo rival le desaparece la munición de un arma al azar. ¡Hay que apretarse el cinturón!",
            W.Fireworks => "W/S apunta y ESPACIO: el cohete sube haciendo eses y revienta en estrellas de colores que caen por todas partes.",
            W.Boomerang => "W/S apunta y ESPACIO lo lanza. Va, golpea lo que pilla y VUELVE: puede dar dos veces al mismo... o a ti si no te apartas.",
            W.Fan => "W/S apunta y ESPACIO: sopla un buen rato y empuja ratas, granadas, globos, gas y trozos. Ideal para devolver una granada.",
            W.Magnet => "W/S apunta. Mantén ESPACIO para lanzarlo. Atrae minas, granadas y a las ratas que llevan metal (cascos, garfios...).",
            W.Foam => "W/S apunta. Mantén ESPACIO para lanzarla. Donde cae crece una bola de espuma dura: tapa agujeros o te hace un búnker.",
            W.Glue => "W/S apunta. Mantén ESPACIO para lanzarlo. La rata pringada no puede andar ni saltar en su próximo turno. El agua la despega.",
            W.Hornets => "W/S apunta. Mantén ESPACIO para lanzarlo. Sale un enjambre que persigue a la rata más cercana. ¡Al agua, que no saben nadar!",
            W.ShrinkRay => "W/S apunta y ESPACIO dispara: la rata que toca encoge. Sin límite: si es diminuta, hasta el viento se la lleva.",
            W.GrowRay => "W/S apunta y ESPACIO dispara: la rata que toca crece. Sin límite: si es enorme, rompe el suelo al andar.",
            W.RatCannon => "W/S apunta. Mantén ESPACIO para cargar: te disparas TÚ. Si caes encima de otra rata, le haces daño.",
            W.Cart => "ESPACIO: te subes al carrito y vas cuesta abajo arrollando ratas hasta que te estampas. ← → para acelerar o frenar.",
            W.Plunger => "W/S apunta y ESPACIO lanza un extremo (a una rata o al suelo); vuelve a pulsar para el otro. Quedan atadas con una correa corta.",
            W.Limpet => "W/S apunta. Mantén ESPACIO para lanzarla. Se pega a una rata y lleva la cuenta de los turnos que le quedan. ¡Pásasela a otra tocándola!",
            W.MysteryBox => "ESPACIO: gira la ruleta y TODAS las ratas disparan a la vez la misma arma. Solo sale en cajas.",
            W.Jetpack => "Mantén ESPACIO para volar y ← → para dirigir. El depósito dura poco. ¡No gasta el turno: vuela, aterriza y dispara!",
            W.HeliGrenade => "ESPACIO: pides un helicóptero por radio y lo pilotas tú. ← → vuela, W/S apunta y ESPACIO suelta la granada.",
            W.HeliGun => "ESPACIO: pides un helicóptero por radio y lo pilotas tú. ← → vuela, W/S apunta y mantén ESPACIO para vaciar el cargador.",
            W.Moab => "Haz clic en el mapa: un avión suelta la madre de todas las bombas. Cráter enorme y radiación varios turnos. ¡Lejos de los tuyos! Solo sale en cajas.",
            W.Worm => "ESPACIO: montas un gusano gigante 5 segundos. Dirígelo con ← → y W/S: cava su túnel y arrolla a quien pille. ¡Ojo, que luego se derrumba!",
            W.Vacuum => "W/S apunta y ESPACIO: se traga brazos, sangre, agua, fuego y nieve, y lo escupe todo de golpe. Cuanto más sucio esté el suelo, más pega.",
            W.Rod => "W/S apunta y ESPACIO: engancha una rata, una caja o un brazo suelto y tira hacia ti. Si hay agua por el camino, la rata se cae en ella.",
            _ => null,
        };

        public static Sprite Icon(W id) => id switch
        {
            W.Swap => WeaponArt.SwapIcon(),
            W.TiedBalloon => WeaponArt.PartyBalloon(),
            W.Geyser => WeaponArt.GeyserIcon(),
            W.Roulette => WeaponArt.Revolver(),
            W.Promise => WeaponArt.Megaphone(),
            W.Budget => WeaponArt.BudgetScissors(),
            W.Fireworks => WeaponArt.Rocket(),
            W.Boomerang => WeaponArt.Boomerang(),
            W.Fan => WeaponArt.FanIcon(),
            W.Magnet => WeaponArt.MagnetIcon(),
            W.Foam => WeaponArt.FoamCan(),
            W.Glue => WeaponArt.GlueGun(),
            W.Hornets => WeaponArt.HornetNest(),
            W.ShrinkRay => WeaponArt.RayGun(false),
            W.GrowRay => WeaponArt.RayGun(true),
            W.RatCannon => WeaponArt.RatCannonIcon(),
            W.Cart => WeaponArt.ShoppingCart(),
            W.Plunger => WeaponArt.Plunger(),
            W.Limpet => GadgetArt.Limpet(0, true, 3),
            W.MysteryBox => WeaponArt.MysteryBox(),
            W.Jetpack => WeaponArt.Jetpack(),
            W.HeliGrenade or W.HeliGun or W.Moab => WeaponArt.Radio(),
            W.Worm => WeaponArt.WormThumper(),
            W.Vacuum => WeaponArt.Vacuum(), W.Rod => WeaponArt.Rod(),
            _ => null,
        };

        /// <summary>No hace falta tener brazos (se pide por radio, va sola...).</summary>
        public static bool NoHands(W id) => id == W.Swap || id == W.Promise || id == W.Budget || id == W.Geyser || id == W.MysteryBox || id == W.Cart || id == W.RatCannon || id == W.Jetpack
                                             || id == W.HeliGrenade || id == W.HeliGun || id == W.Moab || id == W.Worm;

        /// <summary>Se apunta con el ratón (clic en el mapa).</summary>
        public static bool ClickTargeted(W id) => id == W.Swap || id == W.TiedBalloon || id == W.Geyser || id == W.Moab;

        /// <summary>Solo sale en cajas (y sale menos que las demás).</summary>
        public static bool CrateOnly(W id) => id == W.MysteryBox || id == W.Moab;

        /// <summary>Munición al empezar (null = no es de la 0.50). 0 = solo en cajas.</summary>
        public static int? DefaultAmmo(W id) => id switch
        {
            W.Swap => 1, W.TiedBalloon => 1, W.Geyser => 1, W.Roulette => 2, W.Promise => 1, W.Budget => 1,
            W.Fireworks => 1, W.Boomerang => 2, W.Fan => 2, W.Magnet => 1, W.Foam => 2, W.Glue => 2, W.Hornets => 1,
            W.ShrinkRay => 2, W.GrowRay => 2, W.RatCannon => 1, W.Cart => 1, W.Plunger => 2, W.Limpet => 1,
            W.Jetpack => 2,
            W.HeliGrenade => 1, W.HeliGun => 1, W.Worm => 1, W.Moab => 0,
            W.Vacuum => 1, W.Rod => 1,
            W.MysteryBox => 0,   // como la bomba bíblica: solo en cajas
            _ => null,
        };

        /// <summary>Lo que trae una caja: cantidad y texto.</summary>
        public static (int n, string text) Crate(W id) => id switch
        {
            W.MysteryBox => (1, "¡CAJA MISTERIOSA!"),
            W.Moab => (1, "¡¡UNA MOAB!!"),
            W.Roulette or W.Boomerang or W.Fan or W.Foam or W.Glue or W.ShrinkRay or W.GrowRay or W.Plunger => (2, "+2 " + NameEs(id)),
            _ => (1, "+1 " + NameEs(id)),
        };

        /// <summary>Las de la 0.50 que ya existen (para las cajas).</summary>
        public static System.Collections.Generic.IEnumerable<W> ReadyIds()
        {
            for (int i = 51; i <= 77; i++) if (Ready((W)i)) yield return (W)i;
        }
    }
}
