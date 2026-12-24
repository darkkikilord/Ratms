using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>Tipo de partida que se va a jugar.</summary>
    public enum MatchMode
    {
        /// <summary>Por internet / red: un equipo por jugador conectado.</summary>
        Online,
        /// <summary>Varios equipos en el MISMO PC, pasándose el teclado.</summary>
        Local,
        /// <summary>Tú solo contra ratas diana (botón "Práctica").</summary>
        Practice,
    }

    /// <summary>0.25: MODO DE JUEGO (se elige en las reglas; viaja por red con el bioma).</summary>
    public enum GameMode : byte
    {
        /// <summary>Todos contra todos, como siempre.</summary>
        Normal,
        /// <summary>Cada equipo en su castillo, con el agua en medio.</summary>
        Fuertes,
        /// <summary>Rey de la colina: puntos por acabar el turno en la bandera.</summary>
        Colina,
        /// <summary>Una rata por equipo y un arma al azar cada turno.</summary>
        Duelo,
        /// <summary>El mapa empieza sembrado de minas.</summary>
        Minas,
        /// <summary>Munición infinita de todo.</summary>
        BarraLibre,
        /// <summary>0.41: casi sin armas al empezar; el arsenal sale de las cajas.</summary>
        Escasez,
        /// <summary>0.84: dos modificadores al azar, y cada ronda cambia uno (ver <see cref="Chaos"/>).</summary>
        Caos,
    }

    /// <summary>
    ///  REGLAS DE PARTIDA. Las lee el HOST al empezar (los clientes reciben el
    ///  resultado por red: vida, turnos, equipos...).
    ///
    ///  Se guardan en PlayerPrefs ("rule_*") para que, cuando exista el menú
    ///  de configuración de partida, basta con escribir aquí y se recuerdan
    ///  entre sesiones. Valores por defecto: 4 ratas por equipo, 100 de vida,
    ///  turnos de 30 s y MUERTE SÚBITA a los 10 minutos.
    /// </summary>
    public static class MatchRules
    {
        /// <summary>
        ///  Hasta 10 equipos (0.31): 10 jugadores online o 10 equipos en el mismo PC.
        ///  Cada equipo tiene color y nombre propios (<see cref="LocalTeamNames"/>,
        ///  <c>RatAppearance.TeamColors</c>).
        /// </summary>
        public const int MaxTeams = 10;
        /// <summary>Jugadores por sala online (anfitrión incluido) = un equipo cada uno como mucho.</summary>
        public const int MaxPlayers = MaxTeams;
        public const int MaxRatsPerTeam = 4;

        /// <summary>Tipo de partida que se arranca ahora (lo pone quien la lanza).</summary>
        public static MatchMode Mode = MatchMode.Online;

        // ------------------------------------------------------------
        //  MODO DE JUEGO (0.25)
        // ------------------------------------------------------------
        private static GameMode? game;
        /// <summary>Modo elegido. En el host lo guarda el editor de reglas; en los clientes lo pone BiomeSyncer.</summary>
        public static GameMode Game
        {
            get => game ??= (GameMode)Mathf.Clamp(PlayerPrefs.GetInt("rule_mode", 0), 0, GameModeCount - 1);
            set => game = value;
        }
        // ------------------------------------------------------------
        //  0.50 — AMBIENTE (regla "Ambiente", rule_biome: 0-8, 9 = al azar)
        // ------------------------------------------------------------
        public const int BiomeChoices = Ratms.World.BiomeManager.BiomeCount + 1;
        /// <summary>(Pruebas) ambiente fijo sin tocar las preferencias.</summary>
        public static Ratms.World.BiomeType? OverrideBiome;
        public static int BiomeSetting
        {
            get
            {
                // 0.90: hay 11 ambientes; "al azar" pasa del 9 al 11 (rule_biome2)
                if (!PlayerPrefs.HasKey("rule_biome2"))
                {
                    int old = PlayerPrefs.GetInt("rule_biome", 9);
                    PlayerPrefs.SetInt("rule_biome2", old >= 9 ? BiomeChoices - 1 : old);
                }
                return Mathf.Clamp(PlayerPrefs.GetInt("rule_biome2", BiomeChoices - 1), 0, BiomeChoices - 1);
            }
            set => PlayerPrefs.SetInt("rule_biome2", Mathf.Clamp(value, 0, BiomeChoices - 1));
        }
        public static string BiomeName(int setting) => setting >= BiomeChoices - 1 ? "Al azar" : Ratms.World.BiomeManager.NameOf((Ratms.World.BiomeType)setting);
        /// <summary>(Servidor) Ambiente que se juega.</summary>
        /// <summary>
        ///  0.90 — El almacén y la feria van con su mapa: si sale su ambiente con la
        ///  isla de siempre, se juega su forma; y si sale su forma con el ambiente al
        ///  azar, se juega su ambiente. Lo demás se combina como antes.
        /// </summary>
        public static void PairBiomeAndShape(ref Ratms.World.BiomeType biome, ref Ratms.World.MapShape shape)
        {
            if (OverrideMapShape.HasValue && OverrideBiome.HasValue) return;
            bool randomBiome = !OverrideBiome.HasValue && BiomeSetting >= BiomeChoices - 1;
            if (shape == Ratms.World.MapShape.Normal && biome == Ratms.World.BiomeType.Bar) shape = Ratms.World.MapShape.Almacen;
            else if (shape == Ratms.World.MapShape.Normal && biome == Ratms.World.BiomeType.Fair) shape = Ratms.World.MapShape.Feria;
            else if (randomBiome && shape == Ratms.World.MapShape.Almacen) biome = Ratms.World.BiomeType.Bar;
            else if (randomBiome && shape == Ratms.World.MapShape.Feria) biome = Ratms.World.BiomeType.Fair;
        }

        public static Ratms.World.BiomeType PickBiome()
        {
            if (OverrideBiome.HasValue) return OverrideBiome.Value;
            int s = BiomeSetting;
            if (s < BiomeChoices - 1) return (Ratms.World.BiomeType)s;
            return (Ratms.World.BiomeType)Random.Range(0, Ratms.World.BiomeManager.BiomeCount);
        }

        // ------------------------------------------------------------
        //  0.50 — TERRENO QUE SE DESPLOMA (regla "Derrumbes", rule_collapse)
        // ------------------------------------------------------------
        public static bool? OverrideCollapse;
        public static bool CollapseSetting
        {
            get => PlayerPrefs.GetInt("rule_collapse", 1) == 1;
            set => PlayerPrefs.SetInt("rule_collapse", value ? 1 : 0);
        }
        /// <summary>¿Se caen los trozos que se quedan colgando? (lo decide el host)</summary>
        public static bool Collapse => OverrideCollapse ?? CollapseSetting;

        // ------------------------------------------------------------
        //  CLIMA (0.27): 0-10 = Weather, 11 = al azar (0.50: 6 climas nuevos)
        // ------------------------------------------------------------
        public const int WeatherChoices = 13;
        public const int WeatherRandom = 11;
        /// <summary>0.80: el clima cambia cada minuto (al acabar un turno).</summary>
        public const int WeatherChanging = 12;
        public const float WeatherChangeSeconds = 60f;
        /// <summary>¿El clima va cambiando durante la partida? (lo decide el host)</summary>
        public static bool WeatherRotates => OverrideWeatherRotate ?? (!OverrideWeather.HasValue && EffectiveWeatherSetting == WeatherChanging);
        /// <summary>(Pruebas) forzar el clima que cambia.</summary>
        public static bool? OverrideWeatherRotate;
        /// <summary>(Pruebas) clima fijo sin tocar las preferencias guardadas.</summary>
        public static Weather? OverrideWeather;
        public static int WeatherSetting
        {
            get
            {
                // 0.50: antes "al azar" era el 5 (rule_weather); ahora es el 11 (rule_weather2).
                if (!PlayerPrefs.HasKey("rule_weather2"))
                {
                    int old = PlayerPrefs.GetInt("rule_weather", 5);
                    return old >= 5 ? WeatherRandom : old;
                }
                return Mathf.Clamp(PlayerPrefs.GetInt("rule_weather2", WeatherRandom), 0, WeatherChoices - 1);
            }
            set => PlayerPrefs.SetInt("rule_weather2", Mathf.Clamp(value, 0, WeatherChoices - 1));
        }
        public static string WeatherName(int setting) => setting switch
        {
            0 => "Despejado", 1 => "Lluvia", 2 => "Niebla", 3 => "Tormenta", 4 => "Nieve",
            5 => "Lluvia ácida", 6 => "Ola de calor", 7 => "Helada", 8 => "Granizo", 9 => "Tornado", 10 => "Noche cerrada",
            12 => "Cambia cada minuto", _ => "Al azar",
        };
        /// <summary>
        ///  0.30.2: la NIEBLA está apagada por defecto (no sale ni al azar ni se
        ///  puede elegir). Se activa en las reglas con "Niebla: sí" (<c>rule_fog</c>).
        /// </summary>
        public static bool FogAllowed
        {
            get => PlayerPrefs.GetInt("rule_fog", 0) == 1;
            set => PlayerPrefs.SetInt("rule_fog", value ? 1 : 0);
        }

        /// <summary>Clima elegido teniendo en cuenta si la niebla está permitida.</summary>
        public static int EffectiveWeatherSetting => WeatherSetting == 2 && !FogAllowed ? 0 : WeatherSetting;

        /// <summary>Siguiente opción del selector "Clima" (se salta la niebla si no está permitida).</summary>
        public static int NextWeatherSetting(int step)
        {
            int s = EffectiveWeatherSetting;
            do s = (s + step + WeatherChoices) % WeatherChoices;
            while (s == 2 && !FogAllowed);
            return s;
        }

        /// <summary>(Servidor) Clima que se juega: el elegido o uno al azar (más veces despejado).</summary>
        public static Weather PickWeather()
        {
            if (OverrideWeather.HasValue) return OverrideWeather.Value;
            int s = EffectiveWeatherSetting;
            if (s < WeatherRandom) return (Weather)s;
            return RandomWeather();
        }

        /// <summary>0.80 (Servidor) Un clima al azar distinto del de ahora (para el clima que cambia).</summary>
        public static Weather PickNextWeather(Weather now)
        {
            for (int i = 0; i < 12; i++)
            {
                var w = RandomWeather();
                if (w != now) return w;
            }
            return now == Weather.Despejado ? Weather.Lluvia : Weather.Despejado;
        }

        private static Weather RandomWeather()
        {
            float r = Random.value;
            bool fog = FogAllowed;
            // 0.50: despejado sigue saliendo más que ninguno; los nuevos, de vez en cuando.
            return r < 0.30f ? Weather.Despejado : r < 0.40f ? Weather.Lluvia
                 : r < 0.46f ? (fog ? Weather.Niebla : Weather.Despejado)
                 : r < 0.54f ? Weather.Tormenta : r < 0.61f ? Weather.Nieve
                 : r < 0.69f ? Weather.Acido : r < 0.76f ? Weather.Calor
                 : r < 0.83f ? Weather.Helada : r < 0.90f ? Weather.Granizo
                 : r < 0.95f ? Weather.Tornado : Weather.Noche;
        }

        // ------------------------------------------------------------
        //  0.32 — FORMA DEL MAPA ("Mapa" en las reglas)
        // ------------------------------------------------------------
        /// <summary>Opciones del selector: las formas (0-5) y "Al azar" (6).</summary>
        public const int MapShapeRandom = Ratms.World.WormsTerrainShape.ShapeCount, MapShapeDrawn = MapShapeRandom + 1;   // 1.0: detrás de "al azar", el dibujado
        public const int MapShapeChoices = MapShapeRandom + 2;
        /// <summary>Forma elegida (0-11) o 12 = al azar. PlayerPrefs "rule_shape2".</summary>
        public static int MapShapeSetting
        {
            get
            {
                // 0.40: hay 12 formas; antes el 6 era "al azar" (rule_shape) → se pasa a rule_shape2.
                if (!PlayerPrefs.HasKey("rule_shape2"))
                {
                    int old = PlayerPrefs.GetInt("rule_shape", 0);
                    PlayerPrefs.SetInt("rule_shape2", old == 6 ? 12 : old);
                }
                // 0.50: 16 formas; "al azar" pasa del 12 al 16 (rule_shape3)
                if (!PlayerPrefs.HasKey("rule_shape3"))
                {
                    int old = PlayerPrefs.GetInt("rule_shape2", 0);
                    PlayerPrefs.SetInt("rule_shape3", old >= 12 ? MapShapeRandom : old);
                }
                // 0.90: 18 formas; "al azar" pasa del 16 al 18 (rule_shape4)
                if (!PlayerPrefs.HasKey("rule_shape4"))
                {
                    int old = PlayerPrefs.GetInt("rule_shape3", 0);
                    PlayerPrefs.SetInt("rule_shape4", old >= 16 ? MapShapeRandom : old);
                }
                return Mathf.Clamp(PlayerPrefs.GetInt("rule_shape4", 0), 0, MapShapeChoices - 1);
            }
            set => PlayerPrefs.SetInt("rule_shape4", Mathf.Clamp(value, 0, MapShapeChoices - 1));
        }
        /// <summary>Para las pruebas: fuerza la forma sin tocar las preferencias.</summary>
        public static Ratms.World.MapShape? OverrideMapShape;

        /// <summary>(Servidor) Forma que se juega: la elegida o una al azar. En práctica, la normal.</summary>
        public static Ratms.World.MapShape PickMapShape()
        {
            if (OverrideMapShape.HasValue) return OverrideMapShape.Value;
            if (Mode == MatchMode.Practice) return Ratms.World.MapShape.Normal;
            int s = MapShapeSetting;
            if (s == MapShapeDrawn) return Ratms.World.MapShape.Dibujado;
            if (s < Ratms.World.WormsTerrainShape.ShapeCount) return (Ratms.World.MapShape)s;
            return (Ratms.World.MapShape)Random.Range(0, Ratms.World.WormsTerrainShape.ShapeCount);
        }

        public static string MapShapeName(int setting) => setting switch
        {
            1 => "Archipiélago", 2 => "Montaña", 3 => "Cañón", 4 => "Cavernas", 5 => "Cielo",
            6 => "Queso", 7 => "Trincheras", 8 => "Torres", 9 => "Puente", 10 => "Laberinto", 11 => "Volcán",
            12 => "Alcantarilla inundada", 13 => "Barco pirata", 14 => "Rascacielos", 15 => "Pirámide",
            16 => "Almacén", 17 => "Feria",
            18 => "Al azar", 19 => "El tuyo", _ => "Isla",
        };
        public static string MapShapeDescription(int setting) => setting switch
        {
            1 => "Islas sueltas entre canales: usa la cuerda.",
            2 => "Un pico enorme en el centro: arriba se manda.",
            3 => "Dos mesetas altas y un valle con agua en medio.",
            4 => "Casi todo tierra: galerías, cuevas y chimeneas.",
            5 => "Solo islas flotantes sobre el mar.",
            6 => "Una cuña de queso gigante llena de agujeros.",
            7 => "Llanura con zanjas, sacos terreros y búnkeres.",
            8 => "Pilares altísimos sobre el mar. Vértigo.",
            9 => "Dos acantilados y un arco fino sobre el abismo.",
            10 => "Una mole con un laberinto de galerías dentro.",
            11 => "Un volcán con cráter, chimenea y túneles.",
            12 => "El agua ya está alta: tuberías enormes cruzan el mapa.",
            13 => "Un barco pirata en alta mar... que se hunde cada turno.",
            14 => "Rascacielos con pisos, ventanas y azoteas.",
            15 => "Una pirámide escalonada llena de cámaras secretas.",
            16 => "Pilas de cajas, estanterías y un altillo: la trastienda del bar.",
            17 => "Tarimas, rampas y la vía rota de la montaña rusa.",
            18 => "Una forma distinta en cada partida.",
            19 => "El que has dibujado tú. Si sale mal, ya sabes a quién reclamar.",
            _ => "La isla de siempre: colinas, túneles e islotes.",
        };

        /// <summary>El editor de reglas: cambia el modo y lo recuerda.</summary>
        public static void SaveGame(GameMode g) { game = g; PlayerPrefs.SetInt("rule_mode", (int)g); }
        public const int GameModeCount = 8;
        /// <summary>Modo que se juega DE VERDAD (en práctica, siempre normal).</summary>
        public static GameMode EffectiveGame => Mode == MatchMode.Practice ? GameMode.Normal : Game;

        public static string GameName(GameMode g) => g switch
        {
            GameMode.Fuertes => "Fuertes", GameMode.Colina => "Colina", GameMode.Duelo => "Duelo",
            GameMode.Minas => "Minas", GameMode.BarraLibre => "Barra libre", GameMode.Escasez => "Escasez", GameMode.Caos => "Caos", _ => "Normal",
        };
        public static string GameDescription(GameMode g) => g switch
        {
            GameMode.Fuertes => "Cada equipo empieza en su castillo, con el agua en medio.",
            GameMode.Colina => "Acaba tu turno junto a la bandera para sumar un punto. Gana quien llegue a 5.",
            GameMode.Duelo => "Una rata por equipo y un arma al azar en cada turno.",
            GameMode.Minas => "El mapa empieza sembrado de minas. Pisa con cuidado.",
            GameMode.BarraLibre => "Munición infinita de todas las armas. Caos total.",
            GameMode.Escasez => "Empiezas con bate, cuerda y poco más. Las armas salen de las cajas: ¡ve a por ellas!",
            GameMode.Caos => "Dos modificadores al azar y cada ronda cambia uno. ¡Sálvese quien pueda!",
            _ => "Todos contra todos: gana el último equipo en pie.",
        };

        /// <summary>Número de equipos en partida LOCAL (2-4).</summary>
        public static int LocalTeams
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("rule_local_teams", 2), 2, MaxTeams);
            set => PlayerPrefs.SetInt("rule_local_teams", Mathf.Clamp(value, 2, MaxTeams));
        }

        /// <summary>Ratas por equipo (1-4).</summary>
        public static int RatsPerTeam
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("rule_rats", 4), 1, MaxRatsPerTeam);
            set => PlayerPrefs.SetInt("rule_rats", Mathf.Clamp(value, 1, MaxRatsPerTeam));
        }

        /// <summary>Vida inicial de cada rata.</summary>
        public static int StartHealth
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("rule_hp", 100), 10, 500);
            set => PlayerPrefs.SetInt("rule_hp", Mathf.Clamp(value, 10, 500));
        }

        /// <summary>Segundos de cada turno.</summary>
        public static int TurnSeconds
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("rule_turn", 30), 10, 120);
            set => PlayerPrefs.SetInt("rule_turn", Mathf.Clamp(value, 10, 120));
        }

        /// <summary>Minutos hasta la MUERTE SÚBITA (el agua empieza a subir). 0 = nunca.</summary>
        public static float SuddenDeathMinutes
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat("rule_sd_min", 10f), 0f, 60f);
            set => PlayerPrefs.SetFloat("rule_sd_min", Mathf.Clamp(value, 0f, 60f));
        }

        /// <summary>Cuánto sube el agua (u) al final de cada turno en muerte súbita.</summary>
        public static float SuddenDeathRisePerTurn
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat("rule_sd_rise", 1.2f), 0.2f, 5f);
            set => PlayerPrefs.SetFloat("rule_sd_rise", Mathf.Clamp(value, 0.2f, 5f));
        }

        /// <summary>
        ///  Si tiene valor, manda sobre <see cref="RatsPerTeam"/> (lo usa la
        ///  prueba automática para seguir con 1 rata y medir sin líos).
        /// </summary>
        public static int? OverrideRatsPerTeam;

        /// <summary>Overrides de la prueba automática (no tocan los PlayerPrefs del jugador).</summary>
        public static int? OverrideLocalTeams, OverrideTurnSeconds;
        public static float? OverrideSuddenDeathSeconds;

        public static int EffectiveLocalTeams => OverrideLocalTeams ?? LocalTeams;
        public static int EffectiveTurnSeconds => OverrideTurnSeconds ?? TurnSeconds;

        /// <summary>Segundos hasta la muerte súbita en la partida que empieza (0 = nunca; nunca en práctica).</summary>
        public static float EffectiveSuddenDeathSeconds =>
            Mode == MatchMode.Practice ? 0f : (OverrideSuddenDeathSeconds ?? SuddenDeathMinutes * 60f);

        /// <summary>Ratas por equipo que se usan DE VERDAD en la partida que empieza.</summary>
        public static int EffectiveRatsPerTeam =>
            Mode == MatchMode.Practice || EffectiveGame == GameMode.Duelo ? 1 : (OverrideRatsPerTeam ?? RatsPerTeam);

        // ------------------------------------------------------------
        //  ECONOMÍA DE ARMAS
        // ------------------------------------------------------------
        /// <summary>Munición inicial de cada arma por equipo (-1 = infinita). En práctica, todo infinito.</summary>
        public static int DefaultAmmo(WeaponsMenuUI.WeaponId w)
        {
            if (Mode == MatchMode.Practice) return w == WeaponsMenuUI.WeaponId.SelectRat ? 0 : -1;
            if (EffectiveGame == GameMode.BarraLibre) return w == WeaponsMenuUI.WeaponId.SelectRat ? 2 : -1;
            if (EffectiveGame == GameMode.Escasez) return ScarceAmmo(w);
            return w switch
            {
                WeaponsMenuUI.WeaponId.Grenade => 3,
                WeaponsMenuUI.WeaponId.Dynamite => 1,
                WeaponsMenuUI.WeaponId.Teleport => 1,
                WeaponsMenuUI.WeaponId.SelectRat => 1,
                WeaponsMenuUI.WeaponId.Flamethrower => 2,
                WeaponsMenuUI.WeaponId.ClusterBomb => 2,
                WeaponsMenuUI.WeaponId.AirStrike => 1,
                WeaponsMenuUI.WeaponId.Napalm => 1,
                // 0.21 — arsenal de trinchera
                WeaponsMenuUI.WeaponId.RatBomb => 1,
                WeaponsMenuUI.WeaponId.Mine => 2,
                WeaponsMenuUI.WeaponId.Pigeon => 1,
                WeaponsMenuUI.WeaponId.Mortar => 2,
                WeaponsMenuUI.WeaponId.GasCan => 1,
                WeaponsMenuUI.WeaponId.Cheese => 1,
                WeaponsMenuUI.WeaponId.Shovel => 2,
                WeaponsMenuUI.WeaponId.Sandbags => 2,
                WeaponsMenuUI.WeaponId.HolyCheese => 0,   // solo en cajas
                WeaponsMenuUI.WeaponId.Sniper => 2,
                WeaponsMenuUI.WeaponId.Bow => 3,
                // 0.28 — arsenal completo
                WeaponsMenuUI.WeaponId.Banana => 1,
                WeaponsMenuUI.WeaponId.Molotov => 2,
                WeaponsMenuUI.WeaponId.Fireball => 2,
                WeaponsMenuUI.WeaponId.Homing => 1,
                WeaponsMenuUI.WeaponId.Anvil => 1,
                WeaponsMenuUI.WeaponId.MineStrike => 1,
                WeaponsMenuUI.WeaponId.Meteors => 0,      // solo en cajas
                WeaponsMenuUI.WeaponId.Earthquake => 1,
                WeaponsMenuUI.WeaponId.RabidRat => 1,
                WeaponsMenuUI.WeaponId.GrannyRat => 1,
                WeaponsMenuUI.WeaponId.StinkRat => 1,
                WeaponsMenuUI.WeaponId.Mole => 1,
                WeaponsMenuUI.WeaponId.Stampede => 0,     // solo en cajas
                WeaponsMenuUI.WeaponId.Pistol => 3,
                WeaponsMenuUI.WeaponId.Kamikaze => 1,
                WeaponsMenuUI.WeaponId.Medkit => 1,
                WeaponsMenuUI.WeaponId.SuperJump => 2,
                WeaponsMenuUI.WeaponId.Parachute => 2,
                WeaponsMenuUI.WeaponId.Scales => 0,       // solo en cajas
                WeaponsMenuUI.WeaponId.Blowtorch => 1,
                WeaponsMenuUI.WeaponId.Drill => 1,
                WeaponsMenuUI.WeaponId.Girder => 2,
                // 0.41 — agua
                WeaponsMenuUI.WeaponId.WaterGun => 2,
                WeaponsMenuUI.WeaponId.WaterBalloon => 2,
                _ => Arsenal050.DefaultAmmo(w) ?? -1,   // 0.50: las nuevas · bayoneta infinita, como el bate   // bazuca, escopeta, bate, cuerda y metralleta: infinitas
            };
        }

        /// <summary>
        ///  0.41 — MODO ESCASEZ: se empieza casi con las manos vacías para que
        ///  la partida vaya más despacio y no se use siempre lo mismo. Infinito
        ///  solo lo básico para no quedarse sin nada que hacer (bate, empujón,
        ///  cuerda); un par de tiros de bazuca, granada y escopeta, y TODO lo
        ///  demás sale de las cajas, que caen casi cada turno.
        /// </summary>
        public static int ScarceAmmo(WeaponsMenuUI.WeaponId w) => w switch
        {
            WeaponsMenuUI.WeaponId.Bat => -1,
            WeaponsMenuUI.WeaponId.Prod => -1,
            WeaponsMenuUI.WeaponId.Rope => -1,
            WeaponsMenuUI.WeaponId.Bazooka => 1,
            WeaponsMenuUI.WeaponId.Grenade => 1,
            WeaponsMenuUI.WeaponId.Shotgun => 1,
            WeaponsMenuUI.WeaponId.SelectRat => 1,
            _ => 0,
        };

        /// <summary>
        ///  0.41 — TNT AL MORIR: la rata que muere en tierra saca un detonador
        ///  y revienta al momento, haciendo daño alrededor (como en Worms).
        /// </summary>
        public static bool DeathBlast
        {
            get => PlayerPrefs.GetInt("rule_deathtnt", 1) == 1;
            set => PlayerPrefs.SetInt("rule_deathtnt", value ? 1 : 0);
        }
        /// <summary>(Pruebas) fuerza la regla sin tocar las preferencias.</summary>
        public static bool? OverrideDeathBlast;
        public static bool EffectiveDeathBlast => OverrideDeathBlast ?? DeathBlast;

        /// <summary>Barriles de gasolina en el mapa al empezar.</summary>
        public static int Barrels
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("rule_barrels", 5), 0, 12);
            set => PlayerPrefs.SetInt("rule_barrels", Mathf.Clamp(value, 0, 12));
        }
        public static int? OverrideBarrels;
        public static int EffectiveBarrels => OverrideBarrels ?? Barrels;

        /// <summary>
        ///  MUTILACIONES: los golpes fuertes arrancan patas y brazos o dejan
        ///  tuerta a la rata, y eso cambia cómo se juega (ver NetworkHealth).
        /// </summary>
        public static bool Mutilations
        {
            get => PlayerPrefs.GetInt("rule_mutil", 1) == 1;
            set => PlayerPrefs.SetInt("rule_mutil", value ? 1 : 0);
        }
        public static bool? OverrideMutilations;
        public static bool EffectiveMutilations => OverrideMutilations ?? Mutilations;

        /// <summary>0.98 — CAJAS LEGENDARIAS (muy raras, traen tres armas bestias).</summary>
        public static bool LegendaryCrates
        {
            get => PlayerPrefs.GetInt("rule_legend", 1) == 1;
            set => PlayerPrefs.SetInt("rule_legend", value ? 1 : 0);
        }
        /// <summary>0.98 — EVENTOS DEL MAPA (cada ambiente tiene el suyo).</summary>
        public static bool MapEvents
        {
            get => PlayerPrefs.GetInt("rule_events", 1) == 1;
            set => PlayerPrefs.SetInt("rule_events", value ? 1 : 0);
        }
        public static bool? OverrideMapEvents;
        public static bool EffectiveMapEvents => OverrideMapEvents ?? MapEvents;

        /// <summary>1.0 — FANTASMAS: online, quien se queda sin ratas sigue como fantasma y vota el tiempo.</summary>
        public static bool Ghosts
        {
            get => PlayerPrefs.GetInt("rule_ghosts", 1) == 1;
            set => PlayerPrefs.SetInt("rule_ghosts", value ? 1 : 0);
        }
        public static bool EffectiveGhosts => Ghosts;

        /// <summary>1.0 — ENTRADA EN PARACAÍDAS: cada equipo elige dónde cae antes del primer turno.</summary>
        public static bool Parachute
        {
            get => PlayerPrefs.GetInt("rule_chute", 1) == 1;
            set => PlayerPrefs.SetInt("rule_chute", value ? 1 : 0);
        }
        public static bool? OverrideParachute;
        /// <summary>Ni en práctica ni donde el sitio de salida es parte del modo.</summary>
        public static bool EffectiveParachute => OverrideParachute ?? (Parachute && Mode != MatchMode.Practice && EffectiveGame != GameMode.Fuertes && EffectiveGame != GameMode.Minas);

        /// <summary>0.97 — CASTIGOS: el equipo que se queda sin ratas elige un modificador del Caos para los demás.</summary>
        public static bool Punish
        {
            get => PlayerPrefs.GetInt("rule_punish", 1) == 1;
            set => PlayerPrefs.SetInt("rule_punish", value ? 1 : 0);
        }

        /// <summary>0.99.13 — ARMAS POCO A POCO: se empieza con ocho y llega una más en cada turno (NetworkTurnManager.Gradual.cs).</summary>
        public static bool Gradual
        {
            get => PlayerPrefs.GetInt("rule_gradual", 1) == 1;
            set => PlayerPrefs.SetInt("rule_gradual", value ? 1 : 0);
        }
        public static bool? OverrideGradual;
        /// <summary>¿Se nota la regla en este modo? Los que reparten a su manera, no.</summary>
        public static bool GradualFits(GameMode g) => g is GameMode.Normal or GameMode.Fuertes or GameMode.Colina or GameMode.Minas;
        public static bool EffectiveGradual => Mode != MatchMode.Practice && GradualFits(EffectiveGame) && (OverrideGradual ?? Gradual);

        /// <summary>Probabilidad (0-1) de que caiga una caja al empezar un turno.</summary>
        public static float CrateChance
        {
            get => Mathf.Clamp01(OverrideCrateChance ?? PlayerPrefs.GetFloat("rule_crates", 0.4f));
            set => PlayerPrefs.SetFloat("rule_crates", Mathf.Clamp01(value));
        }
        public static float? OverrideCrateChance;

        /// <summary>Vida que da un botiquín.</summary>
        public static int HealthCrateAmount = 30;

        /// <summary>Nombres de los equipos en partida local (uno por color de casco).</summary>
        public static readonly string[] LocalTeamNames =
        {
            "Rojos", "Azules", "Verdes", "Amarillos", "Naranjas",
            "Morados", "Rosas", "Celestes", "Blancos", "Marrones",
        };

        /// <summary>
        ///  0.31 — ANCHO DEL MAPA según las ratas que habrá: con 2 equipos de 4
        ///  sobra el mapa normal (2048 px = 64 u), pero 10 equipos de 4 (40 ratas)
        ///  no caben sin estar pegadas. Devuelve 0 = el ancho normal del Inspector.
        ///  El alto no cambia (el cielo para los disparos bombeados es el mismo).
        /// </summary>
        public static int MapWidthFor(int teams, int ratsPerTeam)
        {
            int rats = Mathf.Max(1, teams) * Mathf.Max(1, ratsPerTeam);
            if (rats <= 16) return 0;        // normal: 64 u
            if (rats <= 24) return 2560;     // 80 u
            if (rats <= 32) return 3072;     // 96 u
            return 3584;                     // 112 u
        }

        /// <summary>Nombres de rata de trinchera (se reparten al azar sin repetir dentro del equipo).</summary>
        public static readonly string[] RatNames =
        {
            "Sarnoso", "Cabo Queso", "Tuerto", "Rabocorto", "Pulgas", "Sargento Moho", "Bigotes", "Cloaca",
            "Mordisco", "Roñoso", "Chepa", "Colmillo", "Garrapata", "Peste", "Mugre", "Rata Gorda",
            "Soldado Raso", "Desertor", "Teniente Tufo", "Gangrena", "Pellejo", "Cicatriz", "Zarpas", "Cascarria",
        };
    }
}
