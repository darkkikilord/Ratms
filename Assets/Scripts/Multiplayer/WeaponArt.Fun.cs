using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — Dibujos de las armas de la MACRO ACTUALIZACIÓN, mismo estilo que
    ///  <see cref="WeaponArt"/> (filas de caracteres, 32 px/u, contorno 'o',
    ///  miran a la DERECHA, pivote = donde se agarra). Colores nuevos en
    ///  <see cref="Col050"/>.
    /// </summary>
    public static partial class WeaponArt
    {
        private static Color32 Col050(char c) => c switch
        {
            'B' => new Color32(232, 52, 62, 255),     // globo rojo
            'D' => new Color32(252, 214, 64, 255),    // oro brillante
            'N' => new Color32(44, 52, 92, 255),      // azul marino
            'Z' => new Color32(96, 222, 96, 255),     // verde chillón
            'J' => new Color32(150, 84, 206, 255),    // morado
            'f' => new Color32(246, 246, 240, 255),   // blanco
            'h' => new Color32(204, 204, 210, 255),   // gris claro
            'l' => new Color32(242, 156, 196, 255),   // rosa
            'q' => new Color32(84, 222, 232, 255),    // cian
            's' => new Color32(236, 224, 168, 255),   // espuma
            'u' => new Color32(74, 48, 28, 255),      // marrón muy oscuro
            'z' => new Color32(244, 228, 110, 255),   // pegamento
            'd' => new Color32(52, 54, 60, 255),      // gris oscuro
            'j' => new Color32(204, 156, 244, 255),   // morado claro
            '1' => new Color32(122, 104, 62, 255),    // agua de cloaca
            '2' => new Color32(86, 112, 64, 255),     // cloaca verdosa
            '3' => new Color32(150, 136, 92, 255),    // espuma de cloaca
            _ => new Color32(0, 0, 0, 0),
        };

        /// <summary>Cambiazo: dos flechas que se cruzan (roja → y azul ←).</summary>
        public static Sprite SwapIcon() => Make("swap", new Vector2(7f, 5f), 32f,
            "........oo....",
            "ooooooooRRo...",
            "oRRRRRRRRRRo..",
            "orrrrrrrrRo...",
            "ooooooooro....",
            "....oo........",
            "...oAAoooooooo",
            "..oAAAAAAAAAAo",
            "...oaaaaaaaaao",
            "....oaoooooooo");

        /// <summary>Globo rojo de feria con su cordel (pivote abajo, en la punta del cordel).</summary>
        public static Sprite PartyBalloon() => Make("partyballoon", new Vector2(3.5f, 0f), 32f,
            "..oooo..",
            ".oBBBBo.",
            "oBfBBBBo",
            "oBfBBBBo",
            "oBBBBBBo",
            "oBBBBBro",
            ".oBBBro.",
            "..oBro..",
            "...oo...",
            "...y....",
            "....y...",
            "...y....",
            "....y...",
            "...y....");

        /// <summary>Géiser: tapa de alcantarilla con un chorro de agua sucia.</summary>
        public static Sprite GeyserIcon() => Make("geyser", new Vector2(6f, 0f), 32f,
            "....o33o....",
            "...o3113o...",
            "...o1211o...",
            "....o11o....",
            "...o3121o...",
            "....o12o....",
            "...o11213o..",
            "..o1121112o.",
            ".o112111211o",
            "oooooooooooo",
            "oMMmMMMMmMMo",
            "ommmmmmmmmmo",
            "oooooooooooo");

        /// <summary>Revólver de seis tiros con cachas de madera.</summary>
        public static Sprite Revolver() => Make("revolver", new Vector2(3f, 2f), 32f,
            "...........oo......",
            "..ooooooooooMooooooo",
            ".oMMMMoMMMMMMMMMMMMo",
            ".oMmmMoMmmmmmmmmmmmo",
            "ooMMMMoooooooooooooo",
            "oWWWoMmo............",
            "oWwWooo.............",
            "oWwWo...............",
            "owwWo...............",
            ".ooo................");

        /// <summary>Megáfono de mitin (promesa electoral).</summary>
        public static Sprite Megaphone() => Make("megaphone", new Vector2(3.5f, 2f), 32f,
            "..........oo..",
            "........ooBBo.",
            "......ooBBBBo.",
            "..ooooBBBBBBo.",
            ".offffBBBBBBo.",
            ".ohhhhBBBBBBo.",
            "..ooooBBBBBBo.",
            "...oMo.ooBBBo.",
            "...oMo...ooBo.",
            "...ooo.....oo.");

        /// <summary>Tijeras de recortar (con un billete a medio cortar).</summary>
        public static Sprite BudgetScissors() => Make("scissors", new Vector2(7f, 0f), 32f,
            ".oo.......oo..",
            "oBBo.....oBBo.",
            "oBoBo...oBoBo.",
            ".oBBMo.oMBBo..",
            "..ooMMoMMoo...",
            "....oMMMo.....",
            "..ooooooooooo.",
            ".oZZZZZZZZZZZo",
            ".oZvZZDDZZvZZo",
            ".oZZZZZZZZZZZo",
            "..ooooooooooo.",
            "..oMMo.oMMo...",
            ".oMMo...oMMo..",
            ".oMo.....oMo..",
            "..o.......o...");

        /// <summary>Cohete de fuegos artificiales (mira a la derecha, palo detrás).</summary>
        public static Sprite Rocket() => Make("rocket", new Vector2(4f, 3f), 32f,
            "..........ooo...",
            "......oooBBBoo..",
            "yyyyyoBfBBfBBBo.",
            "yyyyyoBBBBBBBBBo",
            "......orrrrrrBo.",
            "......ooooooo...");

        /// <summary>Estrella de los fuegos artificiales (blanca: se tiñe de colores).</summary>
        public static Sprite FireworkStar() => Make("fwstar", new Vector2(2.5f, 2.5f), 32f,
            "..f..",
            ".fff.",
            "fffff",
            ".fff.",
            "..f..");

        /// <summary>Bumerán de madera.</summary>
        public static Sprite Boomerang() => Make("boomerang", new Vector2(6f, 4.5f), 32f,
            "oo..........",
            "oWWo........",
            ".oWWo.......",
            "..oWWo......",
            "...oWWo.....",
            "...oWWWoooo.",
            "..oWWWWWWWWo",
            "..owwwwwwwwo",
            "...oooooooo.");

        // ============================================================
        //  BLOQUE 2: trucos sucios
        // ============================================================
        /// <summary>Ventilador de sobremesa (aspas grises en jaula, peana).</summary>
        public static Sprite FanIcon() => Make("fan", new Vector2(3f, 1f), 32f,
            "...oooooo...",
            "..ohhhhhho..",
            ".ohMhMMhMho.",
            "ohMMMhMMMMho",
            "ohhMMdoMMhho",
            "ohMMMoDoMMho",
            "ohMMhMdMMMho",
            ".ohMMMhMMho.",
            "..ohhhhhho..",
            "...ooMMoo...",
            "....oMMo....",
            "..oommmmoo..",
            "..oMMMMMMo..",
            "..oooooooo..");

        /// <summary>Imán de herradura rojo con puntas de metal.</summary>
        public static Sprite MagnetIcon() => Make("magnet", new Vector2(5f, 1f), 32f,
            "..oooooo..",
            ".oBBBBBBo.",
            "oBBrooBBBo",
            "oBBo..oBBo",
            "oBBo..oBBo",
            "oBro..oBro",
            "oMMo..oMMo",
            "ohho..ohho",
            "oooo..oooo");

        /// <summary>Bote de espuma de poliuretano con su cánula.</summary>
        public static Sprite FoamCan() => Make("foamcan", new Vector2(3f, 1f), 32f,
            "...oo.....",
            "..ohho....",
            "..oMMooooo",
            ".oooooossso",
            ".oDDDDo.oo.",
            ".oDNNDo....",
            ".oDNNDo....",
            ".oDDDDo....",
            ".oDsDDo....",
            ".oDDDDo....",
            ".oooooo....");

        /// <summary>Pegote de espuma volando.</summary>
        public static Sprite FoamBlob() => Make("foamblob", new Vector2(3.5f, 3.5f), 32f,
            "..ooo..",
            ".osssso",
            "osshsso",
            "ossssso",
            "osssdso",
            ".ossso.",
            "..ooo..");

        /// <summary>Pistola de pegamento (cuerpo amarillo, boquilla, tubo de cola).</summary>
        public static Sprite GlueGun() => Make("gluegun", new Vector2(3f, 2f), 32f,
            "..oooooooo.....",
            ".ozzzzzzzzooooo",
            "ozzDDDDDDzzzMMo",
            "ozzzzzzzzzooooo",
            ".ooozzooooo....",
            "...ozzo........",
            "...ozDo........",
            "...oooo........");

        /// <summary>Gota de pegamento volando.</summary>
        public static Sprite GlueBlob() => Make("glueblob", new Vector2(3f, 3f), 32f,
            "..oo..",
            ".ozzo.",
            "ozfzzo",
            "ozzzDo",
            ".oDDo.",
            "..oo..");

        /// <summary>Charco de pegamento bajo las patas (pivote abajo, en el centro).</summary>
        public static Sprite GlueSplat() => Make("gluesplat", new Vector2(9f, 0f), 32f,
            "...oo......oo.....",
            "..ozzo....ozzo..o.",
            ".ozzzzoooozzzzoozo",
            "ozzfzzzzzzzzzzzzzo",
            "ozzzzzzDzzzzzDzzzo",
            ".oooooooooooooooo.");

        /// <summary>Avispero de papel (rayas grises y marrón).</summary>
        public static Sprite HornetNest() => Make("nest", new Vector2(4f, 4f), 32f,
            "...oo...",
            "..oyyo..",
            ".ohhhho.",
            "oyyyyyyo",
            "ohhhhhho",
            "oyyuuyyo",
            "ohhuuhho",
            ".oyyyyo.",
            "..ohho..",
            "...oo...");

        /// <summary>Avispa (amarilla y negra con alas).</summary>
        public static Sprite Bee(int frame) => frame % 2 == 0
            ? Make("bee0", new Vector2(5f, 3.5f), 32f,   // 0.99.20: se ve que es una avispa (cabeza, cintura, rayas, aguijón y alas)
                "...ii.ii...",
                "...iIiIi...",
                "....iIi.oo.",
                ".ooo.o.oDDo",
                "oDoDooDDDRo",
                "ooDoDo.oDDo",
                "..ooo.o.oo.",
                "......o.o..")
            : Make("bee1", new Vector2(5f, 3.5f), 32f,
                "...........",
                "...........",
                "..iIIi..oo.",
                ".oooIiIoDDo",
                "oDoDooDDDRo",
                "ooDoDo.oDDo",
                "..ooo.o.oo.",
                ".....o.o...");

        /// <summary>Pistola de rayos retro (verde = agrandar, rosa = encoger).</summary>
        public static Sprite RayGun(bool grow) => grow
            ? Make("raygrow", new Vector2(3f, 2f), 32f,
                "..oooo.........",
                ".oMMMMoooo.o.o.",
                "oMZZZZMMMMoZoZo",
                "oMZfZZMMMMoZoZo",
                ".oMMMMoooo.o.o.",
                "..oNNo.........",
                "..oNNo.........",
                "..oooo.........")
            : Make("rayshrink", new Vector2(3f, 2f), 32f,
                "..oooo.........",
                ".oMMMMoooo.o.o.",
                "oMllllMMMMoloJo",
                "oMlfllMMMMoloJo",
                ".oMMMMoooo.o.o.",
                "..oNNo.........",
                "..oNNo.........",
                "..oooo.........");

        // ============================================================
        //  BLOQUE 3: las gordas
        // ============================================================
        /// <summary>Cañón de feria (negro con ribetes de latón, ruedas de madera).</summary>
        public static Sprite RatCannonIcon() => Make("ratcannon", new Vector2(4f, 3f), 32f,
            "..........oooo..",
            "......ooooddddo.",
            "..oooodddddddddo",
            ".odddbddddbdddddo",
            "oddddbddddbddddo.",
            "oddddddddddddo..",
            ".ooWWWoooWWWo...",
            "..oWwWo.oWwWo...",
            "..oWWWo.oWWWo...",
            "...ooo...ooo....");

        /// <summary>Carrito del súper (rejilla de metal, ruedas).</summary>
        public static Sprite ShoppingCart() => Make("cart", new Vector2(10f, 0f), 32f,
            "o.................",
            "oo................",
            ".ohhhhhhhhhhhhhhho",
            ".ohoMoMoMoMoMoMoho",
            "..ohhhhhhhhhhhhho.",
            "..ohoMoMoMoMoMoho.",
            "...ohhhhhhhhhhho..",
            "...ohhhhhhhhhhho..",
            "....oMo.....oMo...",
            "...oddo....oddo...",
            "....oo......oo....");

        /// <summary>Desatascador (ventosa roja y palo).</summary>
        public static Sprite Plunger() => Make("plunger", new Vector2(2f, 3f), 32f,
            ".........ooo.",
            "oooooooooBBBo",
            "oWWWWWWWWBBBBo",
            "owwwwwwwwBBBBo",
            "oooooooooBBBo",
            ".........ooo.");

        /// <summary>Ventosa sola (la punta pegada).</summary>
        public static Sprite PlungerCup() => Make("plungercup", new Vector2(3f, 1f), 32f,
            "..oWo..",
            "..oWo..",
            ".oBBBo.",
            "oBBBBBo",
            "ooooooo");

        /// <summary>Bomba lapa (disco magnético con piloto).</summary>
        public static Sprite Limpet(bool lit) => lit
            ? Make("limpet1", new Vector2(4f, 3f), 32f,
                "...oo...",
                "..oBBo..",
                ".ommmmo.",
                "omMMMMmo",
                "omMddMmo",
                ".ommmmo.",
                "..oooo..")
            : Make("limpet0", new Vector2(4f, 3f), 32f,
                "...oo...",
                "..orro..",
                ".ommmmo.",
                "omMMMMmo",
                "omMddMmo",
                ".ommmmo.",
                "..oooo..");

        /// <summary>Caja misteriosa (morada con interrogación dorada).</summary>
        public static Sprite MysteryBox() => Make("mystery", new Vector2(6f, 0f), 32f,
            "oooooooooooo",
            "oJJJJJJJJJJo",
            "oJjJJDDDJJJo",
            "oJJJDJJJDJJo",
            "oJJJJJJJDJJo",
            "oJJJJJJDJJJo",
            "oJJJJJDJJJJo",
            "oJJJJJJJJJJo",
            "oJJJJJDJJJJo",
            "oJJJJJJJJJJo",
            "oooooooooooo");

        // ============================================================
        //  0.50 — iconos propios para armas que compartían dibujo
        // ============================================================
        /// <summary>Pasarela: viga de acero con remaches.</summary>
        public static Sprite GirderIcon() => Make("girder", new Vector2(10f, 3f), 32f,
            "oooooooooooooooooooo",
            "oMhMMMhMMMMhMMMhMMMo",
            "ommommmommommmommmo.",
            ".oMo..oMo..oMo..oMo.",
            ".oMo..oMo..oMo..oMo.",
            "ommommmommommmommmo.",
            "oMhMMMhMMMMhMMMhMMMo",
            "oooooooooooooooooooo");

        /// <summary>Lluvia de minas: tres minas cayendo con sus flechas.</summary>
        public static Sprite MineStrikeIcon() => Make("minestrike", new Vector2(8f, 0f), 32f,
            "..B......B......B..",
            "..B......B......B..",
            ".BBB....BBB....BBB.",
            "..B......B......B..",
            ".ooo....ooo....ooo.",
            "oMMMo..oMMMo..oMMMo",
            "omBmo..omBmo..omBmo",
            "ommmo..ommmo..ommmo",
            ".ooo....ooo....ooo.");

        /// <summary>Cambiar rata: dos flechas en círculo sobre una silueta de rata.</summary>
        public static Sprite SelectRatIcon() => Make("selectrat", new Vector2(7f, 0f), 32f,
            "...oooooo.....",
            "..oDDDDDDo....",
            ".oDo....oDDo..",
            ".oo......oDo..",
            ".........ooo..",
            "....oooo......",
            "..ooUUUUoo..oo",
            ".oUUUUUUUUoolo",
            "oUUUUUUUUUUUo.",
            "oUUUUUUUUUUo..",
            ".oo.oo..oo.o..");

        /// <summary>Estampida: tres cartuchos de dinamita en fila.</summary>
        public static Sprite StampedeIcon() => Make("stampede", new Vector2(9f, 0f), 32f,
            "...F.....F.....F..",
            "..oFo...oFo...oFo.",
            ".ooooo.ooooo.ooooo",
            ".oRrRo.oRrRo.oRrRo",
            ".oYYYo.oYYYo.oYYYo",
            ".oRrRo.oRrRo.oRrRo",
            ".oRrRo.oRrRo.oRrRo",
            ".ooooo.ooooo.ooooo");
    }
}
