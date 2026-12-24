namespace Ratms.Networking
{
    /// <summary>
    ///  0.99 — CATÁLOGO DE OBJETOS de personalización (más de 400). Cada objeto es
    ///  un GENERADOR con parámetros (familia + a, b, c): el dibujo lo hace
    ///  <c>RatAppearance.Cosmetics099.cs</c> en el lienzo de la rata, con el color
    ///  que elijas para su ranura. Algunos se DESBLOQUEAN con logros.
    ///  El índice 0 de cada ranura es "nada"; el objeto i del array es el índice i+1.
    ///  ¡No reordenar ni quitar! (los equipos guardados apuntan por índice): lo nuevo, al final.
    /// </summary>
    public static class Cosmetics
    {
        public readonly struct Item
        {
            public readonly string name, unlock;
            public readonly byte fam;
            public readonly sbyte a, b, c;
            public Item(string name, byte fam, int a = 0, int b = 0, int c = 0, string unlock = null)
            { this.name = name; this.fam = fam; this.a = (sbyte)a; this.b = (sbyte)b; this.c = (sbyte)c; this.unlock = unlock; }
        }

        // ------------------------------------------------------------
        //  Familias (por ranura)
        // ------------------------------------------------------------
        public const byte HDome = 1, HCone = 2, HCyl = 3, HBrim = 4, HCrown = 5, HHair = 6, HEars = 7, HWrap = 8, HOdd = 9;
        public const byte FGlasses = 1, FMask = 2, FPaint = 3, FGadget = 4;
        public const byte MStache = 1, MBeard = 2, MTeeth = 3, MThing = 4;
        public const byte NTie = 1, NNeck = 2, NCollar = 3;
        public const byte BWings = 1, BPack = 2, BThing = 3;
        public const byte KHand = 1;
        public const byte OShirt = 1, OSuit = 2, OCostume = 3;
        public const byte SShoe = 1;
        public const byte TDeco = 1;
        public const byte TTattoo = 1;
        public const byte PPattern = 1;

        // Cono: b = ala (0 no · 1 sí · 2 plano y ancho) · c = adorno (0 · 1 rayas · 2 estrellas · 3 pompón · 4 punta doblada · 5 cascabeles)
        // Cúpula: a = alto · b = visera (0 · 1 delante · 2 alrededor) · c = remate (0 · 1 pincho · 2 penacho · 3 cuernos · 4 hélice · 5 pompón · 6 antena · 7 lámpara · 8 cresta · 9 estrella)
        // Cilindro: a = alto · b = ancho % · c = bits (1 cinta · 2 ala · 4 borla · 8 copete esponjoso)
        // Ala: a = alto de copa · b = ala · c = forma (0 redonda · 1 hundida · 2 picuda · 3 plana · 4 tricornio · 5 orejeras)
        // Corona: a = picos · b = alto · c = joya (0 · 1 roja · 2 azul)
        // Pelo: a = peinado · b = alto
        public static readonly Item[] Hats =
        {
            new("Gorra de béisbol", HDome, 2, 1, 0), new("Gorra con hélice", HDome, 2, 1, 4), new("Casco de moto", HDome, 4, 1, 8),
            new("Casco de obra", HDome, 3, 2, 0), new("Casco de bombero", HDome, 3, 2, 8), new("Casco vikingo", HDome, 3, 0, 3),
            new("Casco romano", HDome, 3, 0, 2), new("Yelmo de caballero", HDome, 4, 0, 2, "melee"), new("Casco de astronauta", HDome, 5, 0, 6, "explorer"),
            new("Casco de minero de lujo", HDome, 3, 1, 7), new("Gorro de natación", HDome, 2, 0, 0), new("Casco de ciclista", HDome, 2, 1, 8),
            new("Casco de rugby", HDome, 4, 1, 8), new("Gorro con pompón", HDome, 3, 0, 5), new("Casco de policía", HDome, 4, 0, 9),
            new("Casco de tanquista", HDome, 3, 0, 6), new("Antena de marciano", HDome, 2, 0, 6), new("Gorra militar", HDome, 2, 1, 9),
            new("Casco con pincho", HDome, 3, 0, 1), new("Casco de explorador", HDome, 3, 2, 0),

            new("Gorro de mago", HCone, 9, 1, 2, "veteran"), new("Sombrero de bruja", HCone, 8, 1, 4), new("Gorro de cumpleaños", HCone, 6, 0, 1),
            new("Capirote de burro", HCone, 8, 0, 0), new("Gorro de duende", HCone, 6, 0, 4), new("Gorro de Papá Noel", HCone, 6, 1, 3),
            new("Gorro de bufón", HCone, 5, 0, 5), new("Sombrero de paja de arrozal", HCone, 3, 2, 0), new("Gorro de gnomo", HCone, 10, 0, 0),
            new("Cucurucho de helado", HCone, 7, 0, 3),

            new("Chistera altísima", HCyl, 9, 62, 3), new("Gorro de cocinero gigante", HCyl, 7, 80, 8), new("Gorro turco", HCyl, 4, 70, 4),
            new("Gorro de guardia real", HCyl, 9, 90, 8), new("Chistera mini", HCyl, 4, 50, 3), new("Gorro de marinero", HCyl, 2, 92, 1),
            new("Quepis", HCyl, 4, 75, 1), new("Gorro de cartero", HCyl, 3, 85, 1), new("Gorro de botones", HCyl, 3, 60, 1),
            new("Lata en la cabeza", HCyl, 5, 72, 0),

            new("Bombín", HBrim, 3, 2, 0), new("Fedora", HBrim, 3, 3, 1), new("Sombrero tejano gigante", HBrim, 4, 6, 1),
            new("Sombrero mexicano", HBrim, 4, 7, 2), new("Panamá", HBrim, 2, 3, 3), new("Canotier", HBrim, 2, 4, 3),
            new("Sombrero de safari", HBrim, 3, 3, 0), new("Sombrero de pescador", HBrim, 2, 2, 0), new("Tricornio pirata", HBrim, 3, 4, 4),
            new("Gorro de cazador", HBrim, 3, 2, 5), new("Pamela", HBrim, 2, 6, 0), new("Sombrero cordobés", HBrim, 2, 5, 3),

            new("Corona de rey", HCrown, 3, 3, 1, "champion"), new("Corona de reina", HCrown, 5, 3, 2, "champion"), new("Diadema de princesa", HCrown, 5, 2, 1),
            new("Corona de cartón", HCrown, 4, 2, 0), new("Corona de hamburguesería", HCrown, 6, 2, 0),

            new("Cresta punk", HHair, 0, 5), new("Afro", HHair, 1, 5), new("Tupé de rockero", HHair, 2, 4), new("Pelo de pinchos", HHair, 3, 4),
            new("Moño", HHair, 4, 3), new("Coletas", HHair, 5, 3), new("Mullet", HHair, 6, 3), new("Corte tazón", HHair, 7, 2),
            new("Rizos", HHair, 8, 3), new("Melena al viento", HHair, 9, 4), new("Rastas", HHair, 11, 4), new("Peluca de juez", HHair, 12, 4),
            new("Calva con tres pelos", HHair, 13, 2), new("Cresta de gallo", HHair, 14, 4),

            new("Orejas de conejo", HEars, 0), new("Orejas de gato", HEars, 1), new("Cuernos de reno", HEars, 2), new("Cuernos de diablo", HEars, 3, unlock: "boom"),
            new("Aureola", HEars, 4, unlock: "survivor"), new("Lazo gigante", HEars, 5), new("Flor en la cabeza", HEars, 6), new("Cuerno de unicornio", HEars, 7),
            new("Antenas de bicho", HEars, 8), new("Orejas de oso", HEars, 10), new("Laurel de emperador", HEars, 11, unlock: "winner"),

            new("Gorro de lana con orejeras", HWrap, 1), new("Cinta de karateca", HWrap, 2), new("Turbante", HWrap, 3), new("Vendaje de momia", HWrap, 4),
            new("Muñequera en la frente", HWrap, 5), new("Gorro de ducha", HWrap, 7), new("Capucha de ladrón", HWrap, 8), new("Pañuelo pirata", HWrap, 9),

            new("Cazo en la cabeza", HOdd, 0), new("Pecera", HOdd, 1), new("Pantalla de lámpara", HOdd, 2), new("Cubo de fregar", HOdd, 3),
            new("Porción de pizza", HOdd, 4), new("Tarta de cumpleaños", HOdd, 6), new("Seta", HOdd, 7), new("Plátano", HOdd, 8),
            new("Gorro de papel de aluminio", HOdd, 10), new("Nido de pájaro", HOdd, 11), new("Tiburón", HOdd, 12, unlock: "drown"), new("Patito de goma", HOdd, 13),
            new("Caca sonriente", HOdd, 14), new("Calabaza", HOdd, 16), new("Huevo frito", HOdd, 17), new("Semáforo", HOdd, 9),
            new("Queso en la cabeza", HOdd, 15), new("Sombrero pirata de oro", HOdd, 18, unlock: "pirate"),
            // 1.0
            new("Cuervo posado", HOdd, 30), new("Cuernecitos de demonio", HOdd, 31),
        };

        // Gafas: a = forma (0 redondas · 1 cuadradas · 2 de aviador · 3 estrella · 4 corazón · 5 de gato · 6 3D · 7 de pasta gorda · 8 de sol enormes · 9 de natación · 10 de esquí · 11 de soldador · 12 visera)
        // Máscara: a = tipo (0 antifaz · 1 de esquí · 2 de luchador · 3 de hockey · 4 ninja · 5 quirúrgica · 6 de gas · 7 de payaso)
        // Pintura: a = tipo · Cacharro: a = tipo
        public static readonly Item[] Faces =
        {
            new("Gafas redondas", FGlasses, 0), new("Gafas cuadradas", FGlasses, 1), new("Gafas de aviador doradas", FGlasses, 2), new("Gafas de estrella", FGlasses, 3),
            new("Gafas de corazón", FGlasses, 4), new("Gafas de gato", FGlasses, 5), new("Gafas 3D", FGlasses, 6), new("Gafas de pasta", FGlasses, 7),
            new("Gafas de sol enormes", FGlasses, 8), new("Gafas de natación", FGlasses, 9), new("Gafas de esquí", FGlasses, 10), new("Careta de soldador", FGlasses, 11),
            new("Visera de tenis", FGlasses, 12), new("Gafas de rayos X", FGlasses, 13), new("Gafas pixeladas de chulo", FGlasses, 14, unlock: "multikill"),
            new("Antifaz de superhéroe", FMask, 0), new("Pasamontañas", FMask, 1), new("Máscara de luchador", FMask, 2), new("Máscara de hockey", FMask, 3, unlock: "butcher"),
            new("Capucha ninja", FMask, 4), new("Mascarilla", FMask, 5), new("Máscara de gas nueva", FMask, 6), new("Maquillaje de payaso", FMask, 7),
            new("Pintura de guerra", FPaint, 0), new("Lágrima tatuada", FPaint, 1), new("Colorete", FPaint, 2), new("Ojeras de no dormir", FPaint, 3),
            new("Pecas", FPaint, 4), new("Rayo en la cara", FPaint, 5), new("Bandera en la mejilla", FPaint, 6), new("Calavera pintada", FPaint, 7),
            new("Nariz de payaso", FGadget, 0), new("Ojos saltones de broma", FGadget, 1), new("Parche de lujo", FGadget, 2), new("Ojo láser", FGadget, 3, unlock: "sniper"),
            new("Monóculo de oro", FGadget, 4), new("Gafas de realidad virtual", FGadget, 5), new("Visor de francotirador", FGadget, 6, unlock: "sniper"), new("Tirita en la nariz", FGadget, 7),
            new("Ceja partida", FGadget, 8),
            // 1.0
            new("Máscara de la peste", FMask, 30),
        };

        public static readonly Item[] Mouths =
        {
            new("Bigote de manillar", MStache, 0), new("Bigote de morsa", MStache, 1), new("Bigotillo fino", MStache, 2), new("Bigote de herradura", MStache, 3),
            new("Bigote de chef", MStache, 4), new("Bigote de villano", MStache, 5), new("Perilla", MBeard, 0), new("Barba poblada", MBeard, 1),
            new("Barba de mago", MBeard, 2, unlock: "veteran"), new("Barba de vikingo con trenzas", MBeard, 3), new("Patillas", MBeard, 4), new("Barba de tres días", MBeard, 5),
            new("Dientes de conejo", MTeeth, 0), new("Dientes de oro", MTeeth, 1), new("Colmillos de vampiro", MTeeth, 2), new("Aparato de dientes", MTeeth, 3),
            new("Dientes de tiburón", MTeeth, 4), new("Piruleta", MThing, 0), new("Silbato", MThing, 1), new("Chupete", MThing, 2),
            new("Palillo", MThing, 3), new("Rosa en la boca", MThing, 4), new("Pompa de chicle", MThing, 5), new("Boquilla elegante", MThing, 6),
            new("Pajita", MThing, 7), new("Hueso en la boca", MThing, 8), new("Pescado en la boca", MThing, 9), new("Labios pintados", MThing, 10),
            new("Lengua de fuera", MThing, 11), new("Armónica", MThing, 12), new("Bigote postizo con gafas", MThing, 13),
        };

        public static readonly Item[] Necks =
        {
            new("Pajarita", NTie, 0), new("Corbata", NTie, 1), new("Corbata larguísima", NTie, 2), new("Corbata de lazo", NTie, 3),
            new("Cadena de oro", NNeck, 0, unlock: "bighit"), new("Collar de perlas", NNeck, 1), new("Cencerro", NNeck, 2), new("Collar de pinchos", NNeck, 3),
            new("Collar de flores", NNeck, 4), new("Medalla de oro", NNeck, 5, unlock: "winner"), new("Placa militar", NNeck, 6), new("Cámara de fotos", NNeck, 7),
            new("Silbato de árbitro", NNeck, 8), new("Babero", NNeck, 9), new("Gorguera de época", NCollar, 0), new("Collar de ajos", NNeck, 10),
            new("Estetoscopio", NNeck, 11), new("Gargantilla", NNeck, 12), new("Bufanda larguísima", NCollar, 1), new("Cuello de cisne", NCollar, 2),
            new("Cascabel", NNeck, 13),
        };

        public static readonly Item[] Backs =
        {
            new("Alas de ángel", BWings, 0, unlock: "survivor"), new("Alas de murciélago", BWings, 1), new("Alas de hada", BWings, 2), new("Alas de mariposa", BWings, 3),
            new("Alas de dragón", BWings, 4, unlock: "fire"), new("Alas de pollo", BWings, 5), new("Mochila", BPack, 0), new("Mochila del cole", BPack, 1),
            new("Caparazón de tortuga", BPack, 2), new("Concha de caracol", BPack, 3), new("Bombona de oxígeno", BPack, 4), new("Mochila cohete", BPack, 5),
            new("Barril de san bernardo", BPack, 6), new("Guitarra a la espalda", BThing, 0), new("Espada a la espalda", BThing, 1), new("Carcaj de flechas", BThing, 2),
            new("Paraguas a la espalda", BThing, 3), new("Capa de colores", BThing, 4), new("Caja de regalo", BPack, 7), new("Antena parabólica", BThing, 5),
            new("Cometa", BThing, 6),
            // 1.0
            new("Las crías", BThing, 30), new("La muertecita", BThing, 31), new("Lápida a cuestas", BThing, 32), new("Alas de demonio", BWings, 33),
        };

        public static readonly Item[] Hands =
        {
            new("Jarra de cerveza", KHand, 0), new("Botella de vino", KHand, 1), new("Porción de pizza", KHand, 2), new("Barra de pan", KHand, 3),
            new("Cuña de queso", KHand, 4), new("Osito de peluche", KHand, 5), new("Rosa", KHand, 6), new("Bandera", KHand, 7),
            new("Espada", KHand, 8, unlock: "melee"), new("Hacha", KHand, 9), new("Paraguas", KHand, 10), new("Móvil", KHand, 11),
            new("Taza de café", KHand, 12), new("Globo", KHand, 13), new("Piruleta gigante", KHand, 14), new("Antorcha", KHand, 15),
            new("Escoba", KHand, 16), new("Caña de pescar", KHand, 17), new("Pescado", KHand, 18), new("Plátano", KHand, 19),
            new("Helado", KHand, 20), new("Varita mágica", KHand, 21), new("Micrófono", KHand, 22, unlock: "taunt"), new("Maraca", KHand, 23),
            new("Sartén", KHand, 24), new("Llave inglesa", KHand, 25), new("Trofeo", KHand, 26, unlock: "champion"), new("Maletín", KHand, 27),
            new("Libro", KHand, 28), new("Vela", KHand, 29), new("Pancarta", KHand, 30), new("Hueso", KHand, 31),
            new("Megáfono", KHand, 32), new("Mando de consola", KHand, 33), new("Bolsa de dinero", KHand, 34),
            // 1.0
            new("Sierra de cirujano", KHand, 50), new("Tridente", KHand, 51),
        };

        // Camisetas: a = estampado (0 lisa · 1 rayas · 2 rayas verticales · 3 lunares · 4 cuadros · 5 número · 6 flores · 7 camuflaje · 8 presidiario · 9 logo · 10 rayas de lado · 11 árbitro · 12 marinero · 13 jersey navideño · 14 tirantes)
        // Trajes: a = tipo · Disfraces: a = tipo
        public static readonly Item[] Outfits =
        {
            new("Camiseta lisa", OShirt, 0), new("Camiseta de rayas", OShirt, 1), new("Camiseta de rayas verticales", OShirt, 2), new("Camiseta de lunares", OShirt, 3),
            new("Camisa de cuadros", OShirt, 4), new("Camiseta de fútbol", OShirt, 5), new("Camisa hawaiana", OShirt, 6), new("Camiseta de camuflaje", OShirt, 7),
            new("Traje de presidiario", OShirt, 8), new("Camiseta con calavera", OShirt, 9), new("Chándal", OShirt, 10), new("Camiseta de árbitro", OShirt, 11),
            new("Traje de marinero", OShirt, 12), new("Jersey navideño", OShirt, 13), new("Tirantes", OShirt, 14), new("Camiseta de tirantes", OShirt, 15),
            new("Esmoquin", OSuit, 0), new("Traje de oficina", OSuit, 1), new("Chaqueta de cuero", OSuit, 2), new("Bata de laboratorio", OSuit, 3),
            new("Chubasquero", OSuit, 4), new("Sudadera con capucha", OSuit, 5), new("Chaleco", OSuit, 6), new("Peto vaquero", OSuit, 7),
            new("Delantal", OSuit, 8), new("Kimono", OSuit, 9), new("Pijama", OSuit, 10), new("Uniforme militar", OSuit, 11, unlock: "veteran"),
            new("Chaqueta de cocinero", OSuit, 12), new("Uniforme de enfermería", OSuit, 13), new("Traje de político con escarapela", OSuit, 14), new("Chaqueta de lentejuelas", OSuit, 15),
            new("Armadura", OCostume, 0, unlock: "melee"), new("Cota de malla", OCostume, 1), new("Traje de astronauta", OCostume, 2, unlock: "explorer"), new("Traje de buzo", OCostume, 3),
            new("Traje de superhéroe", OCostume, 4), new("Toga romana", OCostume, 5), new("Poncho", OCostume, 6), new("Kárate con cinturón", OCostume, 7),
            new("Metido en un barril", OCostume, 8), new("Caja de cartón", OCostume, 9), new("Bolsa de basura", OCostume, 10), new("Hojas de Tarzán", OCostume, 11),
            new("Tutú", OCostume, 12), new("Traje de neopreno", OCostume, 13), new("Traje de protección química", OCostume, 14), new("Mono naranja", OCostume, 15),
            new("Bañador de rayas antiguo", OCostume, 16), new("Traje de vaquero con estrella", OCostume, 17), new("Traje de bombero", OCostume, 18), new("Disfraz de esqueleto", OCostume, 19),
            new("Disfraz de plátano", OCostume, 20), new("Chaqueta de general con medallas", OCostume, 21, unlock: "champion"), new("Traje dorado de campeón", OCostume, 22, unlock: "champion"),
            // 1.0
            new("Camisa de fuerza", OCostume, 30), new("Su propio ataúd", OCostume, 31), new("Novia cadáver", OCostume, 32), new("Muñeco de vudú", OCostume, 33), new("Bata de hospital", OCostume, 34), new("Traje de kebab", OCostume, 35),
        };

        public static readonly Item[] Shoes =
        {
            new("Botas", SShoe, 0), new("Zapatillas", SShoe, 1), new("Tacones", SShoe, 2), new("Aletas de rana", SShoe, 3),
            new("Zuecos", SShoe, 4), new("Zapatillas de conejito", SShoe, 5), new("Patines", SShoe, 6), new("Botas de vaquero", SShoe, 7),
            new("Sandalias", SShoe, 8), new("Botas de agua", SShoe, 9), new("Zapatillas de ballet", SShoe, 10), new("Botas de fútbol", SShoe, 11),
            new("Calcetines de rayas", SShoe, 12), new("Plataformas", SShoe, 13), new("Botas de hierro", SShoe, 14), new("Chanclas", SShoe, 15),
            new("Zapatos de payaso", SShoe, 16), new("Patines de hielo", SShoe, 17), new("Zapatos de charol", SShoe, 18), new("Botas militares", SShoe, 19),
            // 1.0
            new("Zapatos de cemento", SShoe, 30), new("Pantuflas de gato", SShoe, 31),
        };

        public static readonly Item[] Tails =
        {
            new("Lazo", TDeco, 0), new("Anillo de oro", TDeco, 1), new("Cascabel", TDeco, 2), new("Venda", TDeco, 3),
            new("Pinchos", TDeco, 4), new("Punta de fuego", TDeco, 5, unlock: "fire"), new("Punta de diablo", TDeco, 6), new("Pompón", TDeco, 7),
            new("Banderita", TDeco, 8), new("Calcetín", TDeco, 9), new("Bombilla", TDeco, 10), new("Tirita", TDeco, 11),
            new("Cadena", TDeco, 12), new("Pluma", TDeco, 13), new("Anzuelo", TDeco, 14), new("Anillas de mapache", TDeco, 15),
            new("Borla", TDeco, 16), new("Diamante", TDeco, 17), new("Llave", TDeco, 18), new("Estrella", TDeco, 19),
            new("Hoja", TDeco, 20), new("Chupete", TDeco, 21), new("Corazón", TDeco, 22), new("Calavera", TDeco, 23),
            new("Muelle", TDeco, 24),
            // 1.0
            new("Bola de presidiaria", TDeco, 30), new("Cepo en la cola", TDeco, 31),
        };

        public static readonly Item[] Tattoos =
        {
            new("Corazón", TTattoo, 0), new("Ancla", TTattoo, 1), new("Calavera", TTattoo, 2), new("Estrella", TTattoo, 3),
            new("Rayo", TTattoo, 4), new("Tribal", TTattoo, 5), new("Rosa", TTattoo, 6), new("Puñal", TTattoo, 7),
            new("Código de barras", TTattoo, 8), new("Número 13", TTattoo, 9), new("Telaraña", TTattoo, 10), new("Ojo", TTattoo, 11),
            new("Corona", TTattoo, 12), new("Llama", TTattoo, 13), new("Dado", TTattoo, 14), new("Huella", TTattoo, 15),
            new("Ola", TTattoo, 16), new("Luna", TTattoo, 17), new("Sol", TTattoo, 18), new("Bomba", TTattoo, 19),
            new("Queso", TTattoo, 20), new("Trébol", TTattoo, 21), new("Nota musical", TTattoo, 22), new("Diana", TTattoo, 23),
            new("Corazón partido", TTattoo, 24),
        };

        // Estampado: a = tipo · b = tamaño/ancho
        public static readonly Item[] Patterns =
        {
            new("Rayas finas", PPattern, 0, 1), new("Rayas gordas", PPattern, 0, 2), new("Rayas anchísimas", PPattern, 0, 3), new("Rayas verticales", PPattern, 1, 1),
            new("Rayas verticales gordas", PPattern, 1, 2), new("Diagonales", PPattern, 2, 1), new("Diagonales gordas", PPattern, 2, 2), new("Zigzag", PPattern, 3, 1),
            new("Galones", PPattern, 4, 1), new("Motitas", PPattern, 5, 1), new("Manchas grandes", PPattern, 5, 3), new("Rosetas", PPattern, 6, 2),
            new("Jirafa", PPattern, 7, 3), new("Vaca", PPattern, 8, 4), new("Dálmata", PPattern, 9, 1), new("Ajedrez fino", PPattern, 10, 1),
            new("Ajedrez", PPattern, 10, 2), new("Escocés", PPattern, 11, 2), new("Degradado hacia arriba", PPattern, 12, 0), new("Degradado hacia abajo", PPattern, 12, 1),
            new("Degradado de lado", PPattern, 12, 2), new("Faja en la barriga", PPattern, 13, 0), new("Montura en el lomo", PPattern, 14, 0), new("Calcetines", PPattern, 15, 0),
            new("Antifaz natural", PPattern, 16, 0), new("Puntas de color", PPattern, 17, 0), new("Galaxia", PPattern, 18, 0), new("Camuflaje", PPattern, 19, 2),
            new("Tigre", PPattern, 20, 1), new("Tricolor", PPattern, 21, 3), new("Atigrado oscuro", PPattern, 22, 1), new("Salpicado", PPattern, 23, 0),
            new("Mitad y mitad", PPattern, 24, 0), new("Lunares en cuadrícula", PPattern, 25, 2), new("Corazones", PPattern, 26, 0), new("Estrellitas", PPattern, 27, 0),
            new("Ondas", PPattern, 28, 1), new("Escamas", PPattern, 29, 0), new("Remolinos", PPattern, 30, 0), new("Manchas de pintura", PPattern, 31, 0, unlock: "gif"),
        };

        // ------------------------------------------------------------
        public static Item[] Of(RatStyle.Slot s) => s switch
        {
            RatStyle.Slot.Hat => Hats, RatStyle.Slot.Face => Faces, RatStyle.Slot.Mouth => Mouths, RatStyle.Slot.Neck => Necks,
            RatStyle.Slot.Back => Backs, RatStyle.Slot.Hand => Hands, RatStyle.Slot.Outfit => Outfits, RatStyle.Slot.Shoes => Shoes,
            RatStyle.Slot.Tail => Tails, RatStyle.Slot.Tattoo => Tattoos, _ => Patterns,
        };

        public static int CountOf(RatStyle.Slot s) => Of(s).Length;

        public static int Total
        {
            get { int n = 0; for (int i = 0; i < RatStyle.SlotCount; i++) n += CountOf((RatStyle.Slot)i); return n; }
        }

        /// <summary>El objeto <paramref name="index"/> (1..N) de una ranura; null si es "nada".</summary>
        public static Item? Get(RatStyle.Slot s, int index)
        {
            var arr = Of(s);
            return index >= 1 && index <= arr.Length ? arr[index - 1] : (Item?)null;
        }

        public static string NameOf(RatStyle.Slot s, int index) => Get(s, index) is Item it ? it.name : "Nada";

        /// <summary>¿Está desbloqueado? (los que no piden logro, siempre). En las pruebas, todo.</summary>
        public static bool Unlocked(RatStyle.Slot s, int index)
        {
            if (!(Get(s, index) is Item it) || it.unlock == null || Career.TestMode) return true;
            return Career.IsUnlocked(it.unlock);
        }

        public static string SlotName(RatStyle.Slot s) => s switch
        {
            RatStyle.Slot.Hat => "Cabeza", RatStyle.Slot.Face => "Cara", RatStyle.Slot.Mouth => "Boca y barba", RatStyle.Slot.Neck => "Cuello",
            RatStyle.Slot.Back => "Espalda", RatStyle.Slot.Hand => "En la mano", RatStyle.Slot.Outfit => "Ropa", RatStyle.Slot.Shoes => "Calzado",
            RatStyle.Slot.Tail => "Cola", RatStyle.Slot.Tattoo => "Tatuaje", _ => "Estampado",
        };
    }
}
