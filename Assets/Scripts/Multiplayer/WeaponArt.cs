using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  ARMAS en pixel-art de trinchera, dibujadas por código con el MISMO
    ///  estilo que las ratas (32 px por unidad, contorno oscuro, luz de
    ///  arriba-izquierda). Cada dibujo es una lista de filas de caracteres
    ///  (fila 0 = arriba) y una paleta común.
    ///
    ///  Todas miran a la DERECHA; el pivote es el punto por donde la rata las
    ///  agarra (así rotan desde la mano).
    /// </summary>
    public static partial class WeaponArt
    {
        private static readonly Dictionary<string, Sprite> cache = new();

        /// <summary>Bazuca de trinchera: tubo verde oliva con anillas de latón, mira y empuñadura.</summary>
        public static Sprite Bazooka() => Make("bazooka", new Vector2(8.5f, 2.5f), 32f,
            "..........o.............",
            ".oooooooooYooooooooooo..",
            "oHGGGGgGGGGGGGgGGGGGGHo.",
            "oGGGGGbGGGGGGGbGGGGGGGGo",
            "oggggggggggggggggggggggo",
            ".oooooowwoooooooooooooo.",
            "......owo...............",
            "......oo................");

        /// <summary>Punto de la boca del cañón en píxeles del dibujo (para alinear el firePoint).</summary>
        public const float BazookaMuzzlePx = 24f - 8.5f;

        /// <summary>Granada de palo (la "pasapurés"): cabeza de lata y mango de madera.</summary>
        public static Sprite StickGrenade() => Make("stickgrenade", new Vector2(8f, 2.5f), 32f,
            "..........ooooo",
            "ooooooooooHGGGo",
            "oWWWWWWWWobGGGo",
            "owwwwwwwwobgggo",
            "ooooooooooggggo",
            "..........ooooo");

        /// <summary>Escopeta recortada de dos cañones con culata de madera.</summary>
        public static Sprite Shotgun() => Make("shotgun", new Vector2(5.5f, 2.5f), 32f,
            ".oooo..............",
            "oWWWWoooooooooooooo",
            "oWwwwoMMMMMMMMMMMMo",
            "owwwwommmmmmmmmmmmo",
            ".ooowoooooooooooooo",
            "....oo.............");

        /// <summary>Bate con CLAVOS y sangre seca en la punta.</summary>
        public static Sprite Bat() => Make("bat", new Vector2(0.5f, 3f), 32f,
            "...............n...n....",
            "..........ooooonooonoo..",
            "ooooooooooWWWWWWWWWWRWo.",
            "oLLLLLLoowWWWWWWWWWRRWWo",
            "ooooooooowwwwwwwwwwwRwo.",
            "..........oooooonoooon..",
            "................n.......");

        /// <summary>Tres cartuchos de dinamita atados, con mecha.</summary>
        public static Sprite Dynamite() => Make("dynamite", new Vector2(5.5f, 1.5f), 32f,
            "......F....",
            ".....F.....",
            "....oFo....",
            ".ooooooooo.",
            "oRrRRrRRrRo",
            "oRrRRrRRrRo",
            "oYYYYYYYYYo",
            "oRrRRrRRrRo",
            "oRrRRrRRrRo",
            "oRrRRrRRrRo",
            "oYYYYYYYYYo",
            "oRrRRrRRrRo",
            "orrrrrrrrro",
            ".ooooooooo.");

        /// <summary>Altura de la punta de la mecha (px desde el pivote), para las chispas.</summary>
        public const float DynamiteFusePx = 12.5f;

        /// <summary>Proyectil de la bazuca: obús con punta roja y aletas.</summary>
        public static Sprite Missile() => Make("missile", new Vector2(7f, 3f), 32f,
            ".oo...........",
            "oSSoooooooooo.",
            ".oSGGGGGGbRRRo",
            ".oSgggggggbrrRo",
            ".oSgggggggbrro",
            "oSSoooooooooo.",
            ".oo...........");

        /// <summary>Icono del teletransporte: cacharro de latón con una válvula que chisporrotea.</summary>
        public static Sprite TeleportIcon() => Make("teleport", new Vector2(6f, 6f), 32f,
            "....oooo....",
            "...oCCCCo...",
            "..oCSSSSCo..",
            ".ooobbbbooo.",
            "obbbmmmmbbbo",
            "obMMMMMMMMbo",
            "obMSSMMSSMbo",
            "obmmmmmmmmbo",
            ".obbbbbbbbo.",
            "..oooooooo..",
            "...oR..Ro...",
            "....o..o....");

        /// <summary>Icono de la cuerda ninja: rollo de cuerda con gancho.</summary>
        public static Sprite RopeIcon() => Make("rope", new Vector2(6f, 6f), 32f,
            "........oMo.",
            ".......oMMo.",
            "..oooooMo.o.",
            ".oYYYYoMo...",
            "oYyyyyYo....",
            "oYyooyYo....",
            "oYyooyYo....",
            "oYyyyyYo....",
            ".oYYYYo.....",
            "..oooo......");

        /// <summary>Caja de armas: madera con flejes y una calavera pintada.</summary>
        public static Sprite WeaponCrate() => Make("crate", new Vector2(7f, 0.5f), 32f,
            "oooooooooooooo",
            "oMWWWWWWWWWWMo",
            "oWwYYwWWwYYwWo",
            "oWwYoYWWYoYwWo",
            "oWwYYYYYYYYwWo",
            "oMMMMYoYoYMMMo",
            "oWwwwYYYYYwwWo",
            "oWWwwWYYYWwwWo",
            "oWwWWWWWWWWwWo",
            "oMMMMMMMMMMMMo",
            "oWwwwwwwwwwwWo",
            "oooooooooooooo");

        /// <summary>Botiquín de campaña: caja blanca con cruz roja.</summary>
        public static Sprite HealthCrate() => Make("health", new Vector2(7f, 0.5f), 32f,
            "oooooooooooooo",
            "oCCCCCCCCCCCCo",
            "oCCCCCRRCCCCCo",
            "oCCCCCRRCCCCCo",
            "oCCCRRRRRRCCCo",
            "oCCCRRRRRRCCCo",
            "oCCCCCRRCCCCCo",
            "oCCCCCRRCCCCCo",
            "occccccccccccco",
            "oooooooooooooo");

        /// <summary>Paracaídas de lona remendada (cuelga de la caja mientras cae).</summary>
        public static Sprite Parachute() => Make("chute", new Vector2(10f, 0f), 32f,
            ".....oooooooooo.....",
            "...ooCCYYCCYYCCoo...",
            "..oCCCYYCCYYCCCCYo..",
            ".oYYCCCCYYCCCCYYCCo.",
            "oCCYYCCCCYYCCYYCCYYo",
            "ooooooooooooooooooo.",
            ".o....o......o....o.",
            "..o....o....o....o..",
            "...o....o..o....o...",
            "....o....oo....o....",
            ".....o...oo...o.....",
            "......o..oo..o......",
            ".......o.oo.o.......",
            "........oooo........");

        /// <summary>Bidón de gasolina oxidado con el símbolo de peligro.</summary>
        public static Sprite Barrel() => Make("barrel", new Vector2(6f, 0.5f), 32f,
            ".oooooooooo.",
            "oKkKKKKKKkKo",
            "oKkKKKKKKkKo",
            "omMMMMMMMMmo",
            "oKkKYYYYKkKo",
            "oKkKYoYYKkKo",
            "oKkYYoYYYkKo",
            "oKkKYYYYKkKo",
            "omMMMMMMMMmo",
            "oKkKKKKrKkKo",
            "oKkKKKrrKkKo",
            "omMMMMMMMMmo",
            "oKkKKKKKKkKo",
            ".oooooooooo.");

        // ============================================================
        //  ARMAS NUEVAS (0.18)
        // ============================================================
        /// <summary>Lanzallamas de trinchera: depósito de gasolina a la espalda, manguera y lanza con piloto encendido.</summary>
        // ============================================================
        //  0.21 — ARSENAL DE TRINCHERA
        // ============================================================
        /// <summary>Icono de la rata-bomba: rata gris con un cartucho de dinamita a la espalda.</summary>
        public static Sprite RatBombIcon() => Make("ratbomb", new Vector2(6.5f, 0.5f), 32f,
            ".....oFo.....",
            "....oRRRo....",
            "..oooRrRooo..",
            ".oUUUUUUUUUoo",
            "oUUUUUUUUUUUCo",
            ".oUUUUUUUUUoo.",
            "..oUo..oUo....",
            "..oo....oo....");

        /// <summary>Mina antipersona: cúpula de metal con piloto rojo.</summary>
        public static Sprite Mine() => Make("mine", new Vector2(5f, 0.5f), 32f,
            "....oo....",
            "...oRRo...",
            "..oMMMMo..",
            ".oMMMMMmo.",
            "oMMmMMmMmo",
            "ommmmmmmmo",
            "oooooooooo");

        /// <summary>Paloma mensajera (mira a la DERECHA). 0 = alas arriba, 1 = alas abajo.</summary>
        public static Sprite Pigeon(int frame) => frame % 2 == 0
            ? Make("pigeon0", new Vector2(7f, 4f), 32f,
                ".....oo........",
                "....oPPo.......",
                "...oPPpo....oo.",
                ".ooPPPPPoooPPCo",
                "oPPPPPPPPPPPPPbo",
                ".opPPPPPPPpppo.",
                "...oRo..oRo....",
                "....o....o.....")
            : Make("pigeon1", new Vector2(7f, 4f), 32f,
                "............oo.",
                "..........ooPCo",
                ".ooooooooPPPPPbo",
                "oPPPPPPPPPPPPo.",
                ".opPPPpPPPppo..",
                "...oPPpo.......",
                "....oPo.oRo....",
                ".....o...o.....");

        /// <summary>Mortero: tubo sobre bípode.</summary>
        public static Sprite Mortar() => Make("mortar", new Vector2(3f, 1f), 32f,
            ".........oooo",
            ".......ooGGGo",
            ".....ooGGGgo.",
            "...ooGGGgoo..",
            ".ooGGGgoo....",
            "oGGGgoo......",
            "ogmoo.o......",
            "omo..o.o.....",
            "oo..o...o....");

        /// <summary>Bidón de gas venenoso con calavera.</summary>
        public static Sprite GasCan() => Make("gascan", new Vector2(5f, 0.5f), 32f,
            "..ooo.....",
            ".oMMMoooo.",
            "oVVVVVVVVo",
            "oVvVVVVvVo",
            "oVVCCCVVVo",
            "oVVCoCVVVo",
            "oVVVCVVVVo",
            "oVvVVVVvVo",
            "ovvvvvvvvo",
            ".oooooooo.");

        /// <summary>Cuña de queso apestoso.</summary>
        public static Sprite Cheese() => Make("cheese", new Vector2(5f, 0.5f), 32f,
            "........oo",
            "......ooXo",
            "....ooXXXo",
            "..ooXxXXXo",
            "ooXXXXXxXo",
            "oxXXxXXXXo",
            "oxxxxxxxxo",
            "oooooooooo");

        /// <summary>Bomba bíblica de queso: rueda de queso con una cruz de latón y aureola.</summary>
        public static Sprite HolyCheese() => Make("holycheese", new Vector2(5.5f, 0.5f), 32f,
            "..ooYYYoo..",
            ".Y.......Y.",
            "...ooooo...",
            "..oXXXXXo..",
            ".oXXbXXxXo.",
            "oXXbbbXXXxo",
            "oXxXbXXXxXo",
            "oXXXbXXXXXo",
            ".oxXXXXXxo.",
            "..oxxxxxo..",
            "...ooooo...");

        /// <summary>Fusil con bayoneta calada.</summary>
        public static Sprite Bayonet() => Make("bayonet", new Vector2(6f, 2.5f), 32f,
            "oooo.......................",
            "oWWWooooooooooooooooo......",
            "owwwwwWWWWWWWWWWWWWWomnnnnn",
            ".oooowwoooooooooooooo......",
            "....owo....................",
            "....oo.....................");

        /// <summary>Pala de trinchera.</summary>
        public static Sprite Shovel() => Make("shovel", new Vector2(4f, 2f), 32f,
            "oo..............ooo.",
            "oWwwwwwwwwwwwwwoMMMo",
            "oWwwwwwwwwwwwwwoMMMMo",
            "oo..............oMMo",
            "................oo..");

        /// <summary>Montón de sacos terreros (icono).</summary>
        public static Sprite Sandbags() => Make("sandbags", new Vector2(7f, 0.5f), 32f,
            "...ooooooo....",
            "..oTTTTTTto...",
            "..otttttttoo..",
            ".ooooooooooooo",
            "oTTTTtoTTTTTto",
            "ottttttotttttto",
            "ooooooooooooooo");

        /// <summary>Fusil de francotirador con mira telescópica.</summary>
        public static Sprite Sniper() => Make("sniper", new Vector2(8.5f, 3f), 32f,
            "........ooooo..............",
            "........oMbMo..............",
            "ooooo..oommmoooooooooooooo.",
            "oWWWWooowMMMMMMMMMMMMMMMMMo",
            "owwwwwwwwmmmmmmmmmmmoooooo.",
            ".oooowwoooooo..............",
            "....owo....................",
            "....oo.....................");

        /// <summary>Arco de madera (cuerda a la izquierda, mira a la derecha).</summary>
        public static Sprite Bow() => Make("bow", new Vector2(3f, 5.5f), 32f,
            "...oo..",
            "..oWWo.",
            "..Y.oWo",
            "..Y..Wo",
            "..Y..wo",
            "..Y..Wo",
            "..Y..Wo",
            "..Y..wo",
            "..Y.oWo",
            "..oWWo.",
            "...oo..");

        /// <summary>Flecha (mira a la DERECHA).</summary>
        public static Sprite Arrow() => Make("arrow", new Vector2(7f, 1.5f), 32f,
            "S..........oo.",
            "SSwwwwwwwwwMMo",
            "S..........oo.");

        public static Sprite Flamethrower() => Make("flamer", new Vector2(6.5f, 2.5f), 32f,
            ".oooo....................",
            "oKKkKo..............ooo..",
            "oKKkKoooooooooooooooMMMoQ",
            "oKKkKommmmmmmmmmmmmmmmmoO",
            "oKKkKoowwoooooooooooooo..",
            "okkkko.owo...............",
            ".oooo..oo................");

        /// <summary>Metralleta de trinchera: culata de madera, cañón con camisa agujereada y cargador lateral.</summary>
        public static Sprite MachineGun() => Make("mgun", new Vector2(8.5f, 2.5f), 32f,
            "........oooo..............",
            "oooo...oommooooooooooooo..",
            "oWWWoooMMMMMMoMoMoMoMoMMoo",
            "owwwwWWmmmmmmomomomomommmo",
            ".ooooowooommmooooooooooo..",
            "......owo.omo.............",
            "......oo..omo.............",
            "..........oo..............");

        /// <summary>Bomba de racimo: lata gorda con franja roja y remaches; revienta en bombetas.</summary>
        public static Sprite ClusterBomb() => Make("cluster", new Vector2(5f, 4.5f), 32f,
            "...oooo...",
            "..oMMMMo..",
            ".oMSSMMMo.",
            "oMSMMMMmmo",
            "oRRRRRRRro",
            "oMMbMMbMmo",
            "omMMMMMmmo",
            ".ommmmmmo.",
            "..oooooo..");

        /// <summary>Bombeta (lo que suelta la bomba de racimo).</summary>
        public static Sprite Bomblet() => Make("bomblet", new Vector2(2.5f, 2.5f), 32f,
            ".ooo.",
            "oMSmo",
            "oRRro",
            "ommmo",
            ".ooo.");

        /// <summary>Biplano de reconocimiento que cruza el cielo en el ataque aéreo (mira a la DERECHA).</summary>
        public static Sprite Plane() => Make("plane", new Vector2(20f, 7f), 32f,
            "..........oooooooooooooooooo..........",
            ".........oHHHHHHHHHHHHHHHHHHo.........",
            "oo........oooooooooooooooooo..........",
            "oGo...........o......o...........ooo..",
            "oGGo..........o......o.........ooMMo..",
            "oGGGoooooooooooooooooooooooooooomMMo.o",
            "oGGGGGGGGGGGGGGGGGGGGGGGGGGGRRGGoMMoMo",
            "oggggggggggggggggggggggggggggggoomMmoM",
            ".oooooggggggggggggggggggggggggo.omMo.o",
            "......ooooooooooooooooooooooooo..ooo..",
            ".........oHHHHHHHHHHHHHHHHHHo.........",
            "..........oooooooooooooooooo..........",
            "...................oo.oo..............",
            "..................oMMoMMo.............",
            "...................oo.oo..............");

        /// <summary>Bomba de aviación (cae girada hacia donde va): cuerpo gris, aletas y punta.</summary>
        public static Sprite AirBomb() => Make("airbomb", new Vector2(6f, 3f), 32f,
            "oo..........",
            "oSoooooooo..",
            ".oSMMMMMMMoo",
            ".oSmmmmmmmmMo",
            ".oSmmmmmmmoo",
            "oSoooooooo..",
            "oo..........");

        /// <summary>Bomba de NAPALM: igual pero con bidón rojo y un trapo ardiendo.</summary>
        public static Sprite NapalmBomb() => Make("napalmbomb", new Vector2(6f, 3f), 32f,
            "oo.......Q..",
            "oSoooooooOo.",
            ".oSKKKKKKKoo",
            ".oSkkYYkkkkKo",
            ".oSkkkkkkkoo",
            "oSoooooooo..",
            "oo..........");

        /// <summary>Icono del napalm: bidón con llamas encima.</summary>
        public static Sprite NapalmIcon() => Make("napalmicon", new Vector2(6f, 0.5f), 32f,
            "...Q...Q....",
            "..QOQ.QOQ.Q.",
            "..OOOQOOOQO.",
            ".ooooooooooo",
            ".oKkKYYYKkKo",
            ".oKkYoYYKkKo",
            ".omMMMMMMMmo",
            ".oKkKKKKKkKo",
            ".oKkKKKKKkKo",
            ".ooooooooooo");

        /// <summary>Llama (fotograma 0-2) para el fuego del suelo: lengua naranja con corazón amarillo.</summary>
        public static Sprite Flame(int frame) => (frame % 3) switch
        {
            0 => Make("flame0", new Vector2(3f, 0f), 32f,
                "...O...",
                "..OO...",
                "..OQO..",
                ".OQQO..",
                ".OQQQO.",
                "OOQQQOO",
                ".OOOOO."),
            1 => Make("flame1", new Vector2(3f, 0f), 32f,
                "....O..",
                "...OO..",
                "..OQO..",
                "..OQQO.",
                ".OQQQO.",
                "OOQQQOO",
                ".OOOOO."),
            _ => Make("flame2", new Vector2(3f, 0f), 32f,
                "..O....",
                "..OO.O.",
                ".OQOOO.",
                ".OQQO..",
                ".OQQQO.",
                "OOQQQOO",
                ".OOOOO."),
        };

        // ============================================================
        // ==================================================================
        //  0.28 — ARSENAL COMPLETO
        // ==================================================================
        public static Sprite Banana() => Make("banana", new Vector2(6f, 4f), 32f,
            "........oo..",
            ".......oXxo.",
            "......oXXxo.",
            ".....oXXXxo.",
            "oo..oXXXXxo.",
            "oXooXXXXXxo.",
            ".oXXXXXXxxo.",
            "..oxxxxxxo..",
            "...ooooooo..");

        public static Sprite Molotov() => Make("molotov", new Vector2(4f, 3f), 32f,
            "...QO...",
            "...OQ...",
            "...oCo..",
            "...oCo..",
            "..ooGoo.",
            ".oGHGGGo",
            ".oGHGGGo",
            ".oGHGGgo",
            ".oGGGggo",
            "..oooooo");

        public static Sprite Fireball() => Make("fireball", new Vector2(5f, 5f), 32f,
            "...OOOO...",
            ".OOQQQQOO.",
            "OOQQCCQQOO",
            "OQQCCCCQQO",
            "OQQCCCCQQO",
            "OOQQCCQQOO",
            ".OOQQQQOO.",
            "...OOOO...");

        public static Sprite Anvil() => Make("anvil", new Vector2(7f, 1f), 32f,
            "oooooooooooooo",
            "oMMMMMMMMMMMMo",
            "ommmmmmmmmmmmo",
            ".oooomMMmoooo.",
            "....omMMmo....",
            "...oommMMmoo..",
            "..ommmmmmmmmo.",
            "..oooooooooooo");

        public static Sprite Meteor() => Make("meteor", new Vector2(5f, 4f), 32f,
            "..QO......",
            ".QOO.oooo.",
            "QOOOoSSmmo",
            ".OOoSSSmmo",
            "..oSSmSmmo",
            "..oSmmmmmo",
            "...ommmmo.",
            "....oooo..");

        public static Sprite Quake() => Make("quake", new Vector2(6f, 1f), 32f,
            "....o.......",
            "...oRo......",
            "....oRo.....",
            "...oRo...o..",
            "..oRo...oRo.",
            "...oRRooRo..",
            "....oRRRo...",
            "wwwwwoRowwww",
            "WWWWWWoWWWWW");

        public static Sprite Pistol() => Make("pistol", new Vector2(3f, 2f), 32f,
            "oooooooooo",
            "oMMMMMMMMo",
            "ommmmmmmmo",
            "oWWoo.....",
            "oWwo......",
            "oWwo......",
            "oooo......");

        public static Sprite Fist() => Make("fist", new Vector2(2f, 3f), 32f,
            "..ooooo.QO",
            ".oRRRRRoOQ",
            "oRRRRRRRoO",
            "oRrRrRrRo.",
            "oRRRRRRRo.",
            ".orrrrro..",
            "..ooooo...");

        public static Sprite Prod() => Make("prod", new Vector2(1f, 1f), 32f,
            "..............oo",
            "oooooooooooooooC",
            "oWWWWWWWWWWWWWWo",
            "oooooooooooooooo");

        public static Sprite Kamikaze() => Make("kamikaze", new Vector2(6f, 3f), 32f,
            "...oooooo...",
            "..oCCCCCCo..",
            ".oCCCRRCCCo.",
            "oCCCRRRRCCCo",
            ".oCCCRRCCCoo",
            "..oCCCCCCoCo",
            "...oooooo.oo");

        public static Sprite Spring() => Make("spring", new Vector2(4f, 1f), 32f,
            "oooooooo",
            "oMMMMMMo",
            ".omMMmo.",
            "oMMmmMMo",
            ".omMMmo.",
            "oMMmmMMo",
            ".omMMmo.",
            "oooooooo",
            "oWWWWWWo",
            "oooooooo");

        public static Sprite ParachuteIcon() => Make("parachute_icon", new Vector2(6f, 1f), 32f,
            "...oooooo...",
            ".ooCCRRCCoo.",
            "oCCRRCCRRCCo",
            "oooooooooooo",
            ".o...oo...o.",
            "..o..oo..o..",
            "...o.oo.o...",
            "....oWWo....",
            "....oWWo....",
            ".....oo.....");

        public static Sprite Scales() => Make("scales", new Vector2(6f, 1f), 32f,
            ".....oo.....",
            "oooooboooooo",
            "obo..bo...bo",
            "oboo.bo..oob",
            "obbo.bo..obb",
            "oooo.bo..ooo",
            ".....bo.....",
            "...oobboo...",
            "..oooooooo..");

        public static Sprite Blowtorch() => Make("blowtorch", new Vector2(3f, 3f), 32f,
            "..........QO.",
            "oooo......OQO",
            "oKKKoooooo.QO",
            "oKKKMMMMMMoO.",
            "okkkoooooo...",
            "oKKKo........",
            "oooo.........");

        public static Sprite Drill() => Make("drill", new Vector2(4f, 1f), 32f,
            "oooooooo",
            "oKKKKKKo",
            "okkkkkko",
            "oooMMooo",
            "..oMMo..",
            "..oMmo..",
            "..omMo..",
            "..oMmo..",
            "...oo...");

        // ============================================================
        //  0.41 — AGUA Y TNT DE LA MUERTE
        // ============================================================
        /// <summary>Pistola de agua de plástico (naranja y azul) con su depósito encima.</summary>
        public static Sprite WaterGun() => Make("watergun", new Vector2(3.5f, 2.5f), 32f,
            "...oooooo.......",
            "..oIiIIIIo......",
            "..oIIIIIIo......",
            "ooooooooooooooo.",
            "oEEEEEEEEEEEEAAo",
            "oeeeeeeeeeeeeeo.",
            "..oEEo.oEo......",
            "..oEEo..o.......",
            "..oooo..........");

        /// <summary>Globo de agua azul con el nudo abajo.</summary>
        public static Sprite WaterBalloon() => Make("waterballoon", new Vector2(4f, 4.5f), 32f,
            "..oooo..",
            ".oIIIIo.",
            "oIiIIIAo",
            "oIiIIIAo",
            "oIIIIIAo",
            "oAIIIAAo",
            ".oAAAAo.",
            "..oaao..",
            "...oo...");

        /// <summary>Gota de agua (las del chorro y el globo).</summary>
        public static Sprite WaterDrop() => Make("waterdrop", new Vector2(1.5f, 1.5f), 32f,
            ".I.",
            "IiI",
            ".A.");

        /// <summary>Caja del detonador de TNT (la rata moribunda aprieta el émbolo).</summary>
        public static Sprite DetonatorBox() => Make("detbox", new Vector2(6f, 0f), 32f,
            "oooooooooooo",
            "oRRRRRRRRRRo",
            "oRYYYYYYYYRo",
            "oRYoYoYYoYRo",
            "oRYYYYYYYYRo",
            "orrrrrrrrrro",
            "oooooooooooo");

        /// <summary>Émbolo del detonador (barra en T). Pivote abajo en el centro.</summary>
        public static Sprite DetonatorHandle() => Make("dethandle", new Vector2(5f, 0f), 32f,
            "oooooooooo",
            "oWWWWWWWWo",
            "oooooooooo",
            "....oo....",
            "....Mo....",
            "....Mo....",
            "....Mo....",
            "....Mo....");

        private static Sprite Make(string key, Vector2 pivotPx, float ppu, params string[] rows)
        {
            if (ordering) { OrderRefine(key, rows); return null; }
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            s = Fine(key, pivotPx, ppu, rows);   // 0.99.7: en alta resolución
            if (s != null) return cache[key] = s;
            int h = rows.Length, w = 0;
            foreach (var r in rows) w = Mathf.Max(w, r.Length);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[(h - 1 - y) * w + x] = Shade(rows, x, y);
            tex.SetPixels32(px);
            tex.Apply();
            // pivotPx: x desde la izquierda, y desde ABAJO
            s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(pivotPx.x / w, pivotPx.y / h), ppu);
            cache[key] = s;
            return s;
        }

        // ------------------------------------------------------------------
        //  0.99.2 — LUZ AUTOMÁTICA. Los dibujos traen 2 tonos por material; esto
        //  les da volumen: el borde de arriba coge luz cálida, el de abajo cae en
        //  sombra violeta, y el contorno de fuera se tiñe del color que tiene al
        //  lado (más claro arriba) en vez de ser negro liso.
        // ------------------------------------------------------------------
        private static char At(string[] rows, int x, int y) => y >= 0 && y < rows.Length && x >= 0 && x < rows[y].Length ? rows[y][x] : '.';
        /// <summary>¿Contorno de FUERA? (toca el aire; las rayas negras de dentro son detalles y no se tocan)</summary>
        private static bool Rim(string[] rows, int x, int y)
            => At(rows, x, y) == 'o' && (At(rows, x + 1, y) == '.' || At(rows, x - 1, y) == '.' || At(rows, x, y + 1) == '.' || At(rows, x, y - 1) == '.');
        private static bool Edge(string[] rows, int x, int y) => At(rows, x, y) == '.' || Rim(rows, x, y);
        /// <summary>Lo que brilla solo (llamas, mechas, luces) no lleva sombra.</summary>
        private static bool Glows(char c) => c == 'O' || c == 'Q' || c == 'F' || c == 'Z' || c == 'q' || c == 'f' || c == 'I' || c == 'i';

        private static Color32 Shade(string[] rows, int x, int y)
        {
            char ch = At(rows, x, y);
            Color32 c = Col(ch);
            if (c.a == 0 || Glows(ch)) return c;
            if (ch == 'o')
            {
                if (!Rim(rows, x, y)) return c;
                for (int k = 0; k < 4; k++)
                {
                    char n = At(rows, x + (k == 2 ? 1 : k == 3 ? -1 : 0), y + (k == 0 ? 1 : k == 1 ? -1 : 0));
                    if (n == '.' || n == 'o') continue;
                    var nc = Col(n);
                    float m = k == 0 ? 0.32f : 0.18f;   // k = 0: el color está debajo → este borde mira a la luz
                    return new Color32(Mix(c.r, nc.r * 0.62f + 14f, m), Mix(c.g, nc.g * 0.62f + 6f, m), Mix(c.b, nc.b * 0.62f + 18f, m), c.a);
                }
                return c;
            }
            float t = 0f;
            if (Edge(rows, x, y - 1)) t += 1f;
            if (Edge(rows, x - 1, y)) t += 0.35f;
            if (Edge(rows, x, y + 1)) t -= 1f;
            if (Edge(rows, x + 1, y)) t -= 0.35f;
            if (t > 0f) return new Color32(Mix(c.r, 255f, 0.24f * t), Mix(c.g, 240f, 0.24f * t), Mix(c.b, 190f, 0.24f * t), c.a);
            if (t < 0f) return new Color32(Mix(c.r, 40f, -0.27f * t), Mix(c.g, 16f, -0.27f * t), Mix(c.b, 56f, -0.24f * t), c.a);
            return c;
        }
        private static byte Mix(float a, float b, float t) => (byte)Mathf.Clamp(a + (b - a) * t, 0f, 255f);

        private static Color32 Col(char c) => c switch
        {
            'o' => new Color32(22, 18, 18, 255),      // contorno
            'G' => new Color32(98, 104, 62, 255),     // verde oliva
            'H' => new Color32(136, 142, 90, 255),    // oliva claro
            'g' => new Color32(66, 70, 42, 255),      // oliva oscuro
            'b' => new Color32(206, 166, 64, 255),    // latón
            'Y' => new Color32(222, 196, 120, 255),   // papel / cuerda
            'W' => new Color32(176, 122, 70, 255),    // madera
            'w' => new Color32(126, 84, 46, 255),     // madera oscura
            'L' => new Color32(60, 40, 30, 255),      // cinta del mango
            'M' => new Color32(128, 134, 144, 255),   // metal claro
            'm' => new Color32(72, 76, 86, 255),      // metal oscuro
            'n' => new Color32(170, 170, 176, 255),   // clavos
            'R' => new Color32(196, 40, 34, 255),     // rojo (dinamita, sangre, punta)
            'r' => new Color32(138, 24, 22, 255),     // rojo oscuro
            'F' => new Color32(90, 62, 34, 255),      // mecha
            'S' => new Color32(110, 112, 118, 255),   // aletas
            'C' => new Color32(226, 220, 204, 255),   // lona / blanco sucio
            'y' => new Color32(170, 140, 80, 255),    // cuerda oscura
            'c' => new Color32(180, 172, 156, 255),
            'K' => new Color32(168, 64, 36, 255),     // bidón oxidado
            'k' => new Color32(112, 40, 24, 255),
            'O' => new Color32(255, 132, 30, 255),    // llama naranja
            'Q' => new Color32(255, 222, 96, 255),    // llama amarilla (corazón)
            // 0.21
            'X' => new Color32(250, 204, 70, 255),    // queso
            'x' => new Color32(200, 150, 40, 255),    // queso oscuro / agujeros
            'V' => new Color32(96, 138, 62, 255),     // bidón de gas
            'v' => new Color32(60, 94, 40, 255),
            'P' => new Color32(164, 164, 178, 255),   // paloma
            'p' => new Color32(108, 110, 126, 255),
            'T' => new Color32(196, 170, 118, 255),   // saco terrero
            't' => new Color32(150, 124, 80, 255),
            'U' => new Color32(140, 132, 126, 255),   // pelo de rata gris
            // 0.41: plástico de juguete y agua
            'A' => new Color32(54, 112, 222, 255),    // azul plástico / globo
            'a' => new Color32(30, 66, 150, 255),     // azul oscuro (nudo)
            'E' => new Color32(242, 142, 32, 255),    // naranja plástico
            'e' => new Color32(178, 92, 22, 255),     // naranja oscuro
            'I' => new Color32(120, 196, 255, 230),   // agua clara
            'i' => new Color32(232, 246, 255, 255),   // brillo
            _ => Col050(c),   // 0.50: colores de las armas de la macro (WeaponArt.Fun.cs)
        };
    }
}
