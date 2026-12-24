using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Networking
{
    /// <summary>
    ///  Manager del ESCENARIO DE JUEGO (Escenario 1, 2, 3...).
    ///
    ///  Responsabilidades:
    ///    • Al entrar en la escena EN EL SERVIDOR, spawnea una rata por cada
    ///      cliente conectado, colocándolas en los SpawnPoints asignados.
    ///    • Asigna a cada rata un COLOR distinto (rojo, azul, verde, amarillo)
    ///      según el orden de conexión, para que se distingan en pantalla.
    ///    • Oculta el menú del MainMenu si seguía visible (defensa).
    ///
    ///  CUÁNDO SPAWNEA (muy importante):
    ///    El spawn NO se hace en OnNetworkSpawn como antes, porque ese momento
    ///    ocurría DEMASIADO PRONTO: el servidor intentaba spawnear al cliente
    ///    cuando el cliente aún no había terminado de cargar la escena, y los
    ///    mensajes de spawn se perdían (resultado: el cliente veía 0 ratas).
    ///
    ///    Ahora escuchamos a NGO.SceneManager.OnLoadEventCompleted, que se
    ///    dispara CUANDO TODOS LOS CLIENTES han acabado de cargar la escena.
    ///    Ahí sí es seguro spawnear — el cliente ya está listo para recibir.
    ///
    ///  Requisitos:
    ///    • Este script debe vivir en la escena del escenario (añadido a un
    ///      GameObject vacío llamado p.ej. "GameSceneManager") con NetworkObject.
    ///    • Tiene que tener asignado el prefab de la rata (rat.network) y los
    ///      SpawnPoints en el inspector.
    ///    • IMPORTANTE: Desactiva AutoSpawnPlayerPrefabClientSide y deja el
    ///      PlayerPrefab VACÍO en el NetworkManager, porque aquí hacemos el
    ///      spawn manual para controlar posición y color.
    /// </summary>
    public class GameSceneSpawnManager : NetworkBehaviour
    {
        [Header("Spawn")]
        [Tooltip("Prefab de la rata en red. Debe tener NetworkObject + NetworkPlayerMovement + NetworkHealth + NetworkBazooka + WeaponsMenuUI.")]
        [SerializeField] private GameObject ratNetworkPrefab;

        [Tooltip("Puntos de aparición. El orden de conexión define qué punto toca a cada cliente (0 al primero, 1 al segundo, etc.).")]
        [SerializeField] private Transform[] spawnPoints;

        [Header("Adaptar al terreno procedural")]
        [Tooltip("Si ON, al spawnear una rata ignoramos la Y del SpawnPoint y la pegamos a la superficie del mapa procedural actual. Usa la X del SpawnPoint como sitio lateral, pero la altura se calcula sola — así no salen ratas flotando ni enterradas aunque el mapa cambie cada partida.")]
        [SerializeField] private bool snapToTerrainSurface = true;

        [Tooltip("Radio lateral (en PÍXELES del mapa, no unidades de mundo) en el que buscamos la columna más plana alrededor del SpawnPoint. 0 = usa la X exacta. 80 px ≈ 2.5 unidades con PPU=32 — suele ser suficiente para evitar picos afilados. Sube si tus SpawnPoints pueden caer cerca de paredes.")]
        [SerializeField] private int surfaceSearchRadiusPx = 80;

        [Tooltip("Separación extra hacia ARRIBA (unidades de mundo) sobre el píxel de superficie. Evita que la rata aparezca con los pies clavados dentro de la hierba o, peor, se cuele dentro del terreno. 2.5 deja a la rata cayendo desde bastante arriba — se asienta sola por gravedad.")]
        [SerializeField] private float surfaceOffsetY = 2.5f;

        [Header("Spawn aleatorio en cualquier sitio pisable")]
        [Tooltip("Si ON, ignoramos los SpawnPoints y el sistema de superficie/islas por separado, " +
                 "y elegimos UN PÍXEL AL AZAR del pool de sitios válidos (suelo, cuevas o islas). " +
                 "Cada rata aparece en un lugar distinto y sorprendente cada partida.")]
        [SerializeField] private bool useRandomValidSpawn = true;

        [Tooltip("Distancia mínima (u) entre ratas al aparecer en modo aleatorio. Si el mapa no da para tanto, se usa el sitio más alejado posible.")]
        [SerializeField] private float minDistanceBetweenSpawns = 12f;

        [Tooltip("Altura (u) sobre el suelo a la que se coloca el pivote de la rata en modo aleatorio. " +
                 "Pequeña a propósito: el cuerpo ya queda ~0.5 u por encima del pivote, y si la soltamos muy alto " +
                 "dentro de una cueva podía quedar metida en el techo.")]
        [SerializeField] private float randomSpawnOffsetY = 0.15f;

        // Sitios ya usados en esta partida (para separar las ratas).
        private readonly List<Vector3> usedSpawns = new();

        [Header("Spawn en islas flotantes (modo antiguo)")]
        [Tooltip("Solo si useRandomValidSpawn está en OFF. Probabilidad (0-1) de spawnear en cima de una isla " +
                 "en lugar de en el suelo principal.")]
        [Range(0f, 1f)] [SerializeField] private float floatingIslandSpawnChance = 0.35f;

        [Header("Retraso inicial antes de spawnear")]
        [Tooltip("Segundos que esperamos desde OnLoadEventCompleted antes de instanciar las ratas. Da tiempo a que el PolygonCollider2D del terreno destructible se reconstruya y esté listo para chocar. 0.4s suele bastar; súbelo si las ratas siguen atravesando el suelo.")]
        [SerializeField] private float initialSpawnDelay = 0.4f;

        [Header("Verificación anti-clipping")]
        [Tooltip("Si ON, al spawnear comprobamos con un OverlapCircle que no estamos metiendo a la rata dentro del terreno. Si la detectamos clipeada, subimos la Y hasta dejarla limpia.")]
        [SerializeField] private bool verifySpawnIsClear = true;

        [Tooltip("Radio del círculo de verificación (unidades de mundo). Aproximadamente el tamaño de la rata.")]
        [SerializeField] private float spawnClearRadius = 0.5f;

        [Tooltip("Layers que consideramos 'terreno sólido' para la comprobación anti-clipping. Déjalo en Default si tu terreno está en ese layer; si lo tienes en un layer propio (Terrain, Ground...), selecciónalo aquí.")]
        [SerializeField] private LayerMask terrainLayerMask = ~0;

        [Tooltip("Cuántas veces como mucho subimos la Y buscando un sitio limpio antes de rendirnos.")]
        [SerializeField] private int maxClearAttempts = 10;

        [Tooltip("Cuánto subimos la Y en cada intento (unidades de mundo).")]
        [SerializeField] private float clearAttemptStep = 0.6f;

        [Header("Red de seguridad — 'kill zone'")]
        [Tooltip("Si una rata cae por debajo de esta Y de mundo (por bug, explosión, lo que sea), el servidor la re-teleporta sobre la superficie del mapa en vez de dejarla caer al vacío infinito. Pon un valor claramente por debajo del terreno. -20 suele valer si el terreno arranca en Y=0.")]
        [SerializeField] private float fallKillY = -10f;

        [Tooltip("Cada cuántos segundos comprobamos si alguna rata ha caído al vacío. No hace falta revisar cada frame — con 0.5s es más que suficiente.")]
        [SerializeField] private float fallCheckInterval = 0.5f;

        private float fallCheckTimer;

        [Header("Colores por equipo (opcional)")]
        [Tooltip("Se asignan por orden de conexión al NetworkPlayerMovement.teamColor, si existe.")]
        [SerializeField]
        private Color[] teamColors = new Color[]
        {
            new Color(0.90f, 0.25f, 0.25f), // rojo
            new Color(0.25f, 0.55f, 0.95f), // azul
            new Color(0.30f, 0.85f, 0.40f), // verde
            new Color(0.95f, 0.85f, 0.30f), // amarillo
        };

        [Header("Debug")]
        [Tooltip("Si está activo, escribe logs claros en la Consola para depurar quién se spawnea y cuándo.")]
        [SerializeField] private bool debugLogs = true;

        // Ratas spawneadas (todas, de todos los equipos) y clientes ya servidos.
        private readonly List<NetworkObject> spawnedRats = new();
        private readonly HashSet<ulong> spawnedClients = new();
        private int nextTeamIndex;

        // Para evitar suscribirnos dos veces si OnNetworkSpawn se llama más de una vez
        private bool subscribed;

        // ================================================================
        public override void OnNetworkSpawn()
        {
            if (IsServer) CustomTeamNames.Clear();
            // Al cargar la escena, escondemos el menú si quedó visible.
            var menu = FindFirstObjectByType<MultiplayerMenuController>();
            if (menu != null) menu.HideAllPanels();

            // Aviso si no hay NetworkTurnManager en la escena: sin él, el juego no
            // respeta turnos y todos los jugadores pueden moverse a la vez.
            if (FindFirstObjectByType<NetworkTurnManager>() == null)
            {
                Debug.LogWarning("[GameSceneSpawnManager] ⚠️ No hay NetworkTurnManager en la escena. Añade el componente NetworkTurnManager al GameObject 'GameSceneManager' (mismo objeto que este script) para que funcionen los turnos.");
            }

            if (!IsServer) return;

            if (debugLogs)
                Debug.Log($"[GameSceneSpawnManager] OnNetworkSpawn (Server). ConnectedClients en este momento: {NetworkManager.Singleton.ConnectedClientsIds.Count}");

            // Nos suscribimos al evento "todos los clientes han cargado la escena".
            // Este es el momento CORRECTO para spawnear, no OnNetworkSpawn, porque
            // OnLoadEventCompleted garantiza que el cliente está listo para recibir
            // los mensajes de spawn.
            if (!subscribed && NetworkManager.Singleton.SceneManager != null)
            {
                NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
                subscribed = true;
            }

            // Fallback: si el GameSceneManager se activa en una escena que ya estaba
            // cargada (por ejemplo, si alguien entra directo a Escenario 1 desde el
            // editor sin pasar por el menú), spawneamos con los clientes actuales.
            // En el flujo normal (host pulsa "Empezar" en lobby) esto no dispara
            // nada porque spawnedRats estará vacío pero OnLoadEventCompleted lo hará.
            if (spawnedRats.Count == 0)
            {
                // Pequeño delay para que, si estamos en medio de un scene load,
                // llegue primero OnLoadEventCompleted. Si no llega, spawneamos aquí.
                Invoke(nameof(FallbackSpawnIfNeeded), 1.0f);
            }

            // Si llega uno más tarde (reconexión, etc.)
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnectedLate;
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnectedLate;
                if (NetworkManager.Singleton.SceneManager != null && subscribed)
                {
                    NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
                    subscribed = false;
                }
            }
        }

        // ================================================================
        //   VIGILANCIA DE RATAS QUE CAEN AL VACÍO
        // ================================================================
        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: GameSceneSpawnManager.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (!IsServer) return;
            fallCheckTimer += Time.deltaTime;
            if (fallCheckTimer < fallCheckInterval) return;
            fallCheckTimer = 0f;

            for (int spIndex = 0; spIndex < spawnedRats.Count; spIndex++)
            {
                var no = spawnedRats[spIndex];
                if (no == null || !no.IsSpawned) continue;
                if (no.transform.position.y > fallKillY) continue;

                // Rata en el limbo → le buscamos otra vez un sitio bueno encima del terreno
                // y la teleportamos allí. Paramos su velocidad para que no rebote en cuanto aterrice.
                Vector3 rescue = ResolveSpawnPosition(spIndex);
                no.transform.position = rescue;
                var rb = no.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
                if (debugLogs)
                    Debug.Log($"[GameSceneSpawnManager] 💀→♻️ Rata {no.name} se cayó al vacío (y<{fallKillY}). La reubico en {rescue}.");
            }
        }

        // ================================================================
        //   EVENTO: todos los clientes han terminado de cargar la escena
        // ================================================================
        private void HandleLoadEventCompleted(string sceneName,
                                              LoadSceneMode loadSceneMode,
                                              List<ulong> clientsCompleted,
                                              List<ulong> clientsTimedOut)
        {
            if (!IsServer) return;

            if (debugLogs)
            {
                Debug.Log($"[GameSceneSpawnManager] OnLoadEventCompleted → escena '{sceneName}'. " +
                          $"Clientes que terminaron de cargar: {clientsCompleted.Count} " +
                          $"({string.Join(", ", clientsCompleted)}). " +
                          $"TimedOut: {clientsTimedOut.Count}");
            }

            // Retrasamos el spawn unos frames para que el PolygonCollider2D del
            // terreno destructible haya terminado de reconstruirse. Si spawneamos
            // demasiado pronto, la rata cae antes de que exista el collider y
            // atraviesa el suelo → vacío.
            StartCoroutine(DelayedSpawnAll());
        }

        private System.Collections.IEnumerator DelayedSpawnAll()
        {
            yield return new WaitForSeconds(initialSpawnDelay);

            if (!IsServer) yield break;
            SpawnAllConnected();
        }

        private void SpawnAllConnected()
        {
            var all = new List<ulong>(NetworkManager.Singleton.ConnectedClientsIds);
            if (MatchRules.Mode == MatchMode.Online && all.Count > 1) { SpawnOnlineBySide(all); return; }
            foreach (var clientId in all) SpawnTeamsForClient(clientId);
        }

        /// <summary>
        ///  0.26 — EQUIPOS DE VARIOS JUGADORES: los que eligieron el mismo bando
        ///  en la sala comparten equipo; los "automáticos" van cada uno en el suyo.
        ///  Los índices de equipo quedan seguidos (0, 1, 2...).
        /// </summary>
        private void SpawnOnlineBySide(List<ulong> all)
        {
            all.Sort();
            var groups = new SortedDictionary<int, List<ulong>>();   // bando (o clave única) → jugadores
            int autoKey = 100;
            foreach (var id in all)
            {
                if (spawnedClients.Contains(id)) continue;
                int side = LobbySync.SideOf(id);
                int key = side >= 0 ? side : autoKey++;
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<ulong>();
                list.Add(id);
            }
            foreach (var kv in groups)
            {
                if (nextTeamIndex >= MatchRules.MaxTeams) break;
                SpawnTeamGroup(nextTeamIndex++, kv.Value, kv.Key < MatchRules.MaxTeams ? kv.Key : -1);
            }
        }

        private void SpawnTeamGroup(int team, List<ulong> members, int side = -1)
        {
            // Bando compartido sin nombre propio: se llama como el bando ("Rojos", "Azules"...).
            if (side >= 0 && members.Count > 1) CustomTeamNames[team] = MatchRules.LocalTeamNames[side % MatchRules.LocalTeamNames.Length];
            foreach (var m in members) spawnedClients.Add(m);
            int rats = Mathf.Clamp(Mathf.Max(MatchRules.EffectiveRatsPerTeam, members.Count), 1, MatchRules.MaxRatsPerTeam);
            var bodies = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            for (int i = bodies.Count - 1; i > 0; i--) { int j = nameRng.Next(i + 1); (bodies[i], bodies[j]) = (bodies[j], bodies[i]); }
            var lead = LobbySync.ProfileOf(members[0]);
            if (lead != null && !string.IsNullOrWhiteSpace(lead.team)) CustomTeamNames[team] = lead.team;
            var slot = new Dictionary<ulong, int>();
            var given = new HashSet<ulong>();
            for (int r = 0; r < rats; r++)
            {
                ulong owner = members[r % members.Count];   // se reparten: A, B, A, B...
                int s = slot.TryGetValue(owner, out var v) ? v : 0;
                slot[owner] = s + 1;
                var prof = LobbySync.ProfileOf(owner);
                string ratName = prof != null && s < TeamProfile.Slots && !string.IsNullOrWhiteSpace(prof.names[s]) ? prof.names[s] : NextRatName();
                ulong chosen = prof != null && s < TeamProfile.Slots ? CustomRatArt.ServerResolve(owner, prof.looks[s]) : 0u;   // 0.50: dibujo propio
                NetworkPlayerMovement.SpawnNextLook = chosen != 0 ? chosen : RatLook.Random(nameRng, bodies[r % bodies.Count]).Pack();
                NetworkPlayerMovement.SpawnNextStyle = prof != null && s < TeamProfile.Slots && prof.styles[s].c != 0 ? prof.styles[s] : RandomStyle(nameRng);   // 0.99
                if (prof != null && s < TeamProfile.Slots) NetworkPlayerMovement.SpawnNextStory = ((byte)(s + 1), prof.story[s].marks, prof.story[s].mote);   // 1.0
                SpawnRat(owner, team, ratName, asPlayerObject: given.Add(owner));
            }
        }

        // ================================================================
        //   FALLBACK: si OnLoadEventCompleted no llegó (p.ej. entramos a
        //   la escena en el editor sin pasar por el menú), spawneamos igual.
        // ================================================================
        private void FallbackSpawnIfNeeded()
        {
            if (!IsServer) return;
            if (spawnedRats.Count > 0) return; // ya se spawneó por el evento correcto

            if (debugLogs)
                Debug.Log($"[GameSceneSpawnManager] Fallback: no llegó OnLoadEventCompleted en 1s, spawneo a los {NetworkManager.Singleton.ConnectedClientsIds.Count} clientes conectados.");

            SpawnAllConnected();
        }

        // ================================================================
        //   Reconexión o client que llega tarde (raro pero posible)
        // ================================================================
        private void OnClientConnectedLate(ulong clientId)
        {
            if (!IsServer) return;
            if (spawnedClients.Contains(clientId)) return;
            if (MatchRules.Mode != MatchMode.Online) return;   // local/práctica: no entra nadie más

            // 0.23: ¿vuelve alguien a quien se le cortó? Recupera su equipo.
            var tm = NetworkTurnManager.Instance;
            if (tm != null && tm.HasAwayTeamServer && tm.TryReclaimTeamServer(clientId))
            {
                spawnedClients.Add(clientId);
                return;
            }

            if (debugLogs)
                Debug.Log($"[GameSceneSpawnManager] OnClientConnectedLate → clientId={clientId}, le spawneamos su equipo.");
            SpawnTeamsForClient(clientId);
        }

        /// <summary>
        ///  Crea el/los EQUIPO(S) de un cliente: online uno por jugador; en
        ///  partida LOCAL el host se lleva todos los equipos (se pasan el
        ///  teclado). Cada equipo tiene <see cref="MatchRules.EffectiveRatsPerTeam"/> ratas.
        /// </summary>
        private void SpawnTeamsForClient(ulong clientId)
        {
            if (!spawnedClients.Add(clientId)) return;
            int teamsHere = MatchRules.Mode == MatchMode.Local ? MatchRules.EffectiveLocalTeams : 1;
            if (MatchRules.Mode == MatchMode.Local && clientId != NetworkManager.ServerClientId) return;

            int ratsPerTeam = MatchRules.EffectiveRatsPerTeam;
            bool playerObjectGiven = false;
            for (int t = 0; t < teamsHere && nextTeamIndex < MatchRules.MaxTeams; t++)
            {
                int team = nextTeamIndex++;
                // Cada rata del equipo con una ANATOMÍA distinta (gorda, flaca,
                // jorobada, musculosa, topo) mientras haya donde elegir.
                var bodies = new List<int> { 0, 1, 2, 3, 4 };
                for (int i = bodies.Count - 1; i > 0; i--) { int j = nameRng.Next(i + 1); (bodies[i], bodies[j]) = (bodies[j], bodies[i]); }
                // "Mi equipo" del jugador (nombres y aspectos elegidos en el menú). En
                // partida local solo el primer equipo es "el tuyo".
                TeamProfile.Data profile = MatchRules.Mode == MatchMode.Local
                    ? (t == 0 ? TeamProfile.Local() : null)
                    : (MatchRules.Mode == MatchMode.Online ? LobbySync.ProfileOf(clientId) : null);
                if (profile != null && !string.IsNullOrWhiteSpace(profile.team)) CustomTeamNames[team] = profile.team;
                for (int r = 0; r < ratsPerTeam; r++)
                {
                    string ratName = profile != null && r < TeamProfile.Slots && !string.IsNullOrWhiteSpace(profile.names[r])
                        ? profile.names[r] : NextRatName();
                    ulong chosen = profile != null && r < TeamProfile.Slots ? CustomRatArt.ServerResolve(clientId, profile.looks[r]) : 0u;   // 0.50: dibujo propio
                    NetworkPlayerMovement.SpawnNextLook = chosen != 0 ? chosen : RatLook.Random(nameRng, bodies[r % bodies.Count]).Pack();
                    NetworkPlayerMovement.SpawnNextStyle = profile != null && r < TeamProfile.Slots && profile.styles[r].c != 0 ? profile.styles[r] : RandomStyle(nameRng);   // 0.99
                    if (profile != null && r < TeamProfile.Slots) NetworkPlayerMovement.SpawnNextStory = ((byte)(r + 1), profile.story[r].marks, profile.story[r].mote);   // 1.0
                    SpawnRat(clientId, team, ratName, asPlayerObject: !playerObjectGiven);
                    playerObjectGiven = true;
                }
            }
        }

        // ================================================================
        //   SPAWN
        // ================================================================
        // Nombres de rata SIN repetir en toda la partida. Generador propio: el
        // de Unity (UnityEngine.Random) lo re-siembra el generador de terreno
        // y salían nombres repetidos.
        /// <summary>(Servidor) Nombres de equipo elegidos por los jugadores ("Mi equipo"). Los lee el TurnManager.</summary>
        public static readonly Dictionary<int, string> CustomTeamNames = new();

        private readonly List<string> namePool = new();
        private readonly System.Random nameRng = new();

        /// <summary>0.99: las ratas sin perfil (las demás de la partida local, las de relleno) también van arregladas, pero no todas.</summary>
        /// <summary>1.0 (pruebas): todas las ratas al azar salen raras.</summary>
        public static bool TestAllWeird;

        private static (ulong, ulong, ulong, ulong, ulong) RandomStyle(System.Random rng)
        {
            var st = rng.NextDouble() < 0.6 ? RatStyle.Random(rng) : RatStyle.None;
            if (TestAllWeird) st.build = RatBuild.Random(rng, 0.6f);
            else if (!Career.TestMode && rng.NextDouble() < 0.2) st.build = RatBuild.Random(rng, 0.2f);   // 1.0: de vez en cuando, una rata rara
            return st.Pack();
        }

        private string NextRatName()
        {
            if (namePool.Count == 0) namePool.AddRange(MatchRules.RatNames);
            int i = nameRng.Next(namePool.Count);
            string n = namePool[i];
            namePool.RemoveAt(i);
            return n;
        }

        private void SpawnRat(ulong clientId, int team, string ratName, bool asPlayerObject)
        {
            int index = spawnedRats.Count;
            if (ratNetworkPrefab == null)
            {
                Debug.LogError("[GameSceneSpawnManager] ratNetworkPrefab no asignado en el inspector.");
                return;
            }

            spawnTeamHint = team;
            Vector3 pos = ResolveSpawnPosition(index);
            spawnTeamHint = -1;
            Quaternion rot = Quaternion.identity;
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                int sp = index % spawnPoints.Length;
                if (spawnPoints[sp] != null)
                    rot = spawnPoints[sp].rotation;
            }

            GameObject go = Instantiate(ratNetworkPrefab, pos, rot);
            var no = go.GetComponent<NetworkObject>();
            if (no == null)
            {
                Debug.LogError("[GameSceneSpawnManager] El prefab no tiene NetworkObject.");
                Destroy(go);
                return;
            }
            // 0.23: si su jugador se desconecta, la rata se queda (y puede recuperarla al volver).
            no.DontDestroyWithOwner = true;

            // Equipo, nombre y vida: los lee la rata en su OnNetworkSpawn (servidor).
            NetworkPlayerMovement.SpawnNextTeam = team;
            NetworkPlayerMovement.SpawnNextName = ratName;
            // 0.24: cada cuerpo con su vida (la diferencia escala con la vida inicial).
            int bodyHp = NetworkPlayerMovement.SpawnNextLook != 0 ? RatBuild.StatsOf(RatLook.Unpack(NetworkPlayerMovement.SpawnNextLook), NetworkPlayerMovement.NextBuild).hp : 0;
            NetworkHealth.SpawnNextMaxHealth = Mathf.Max(10, MatchRules.StartHealth + Mathf.RoundToInt(bodyHp * MatchRules.StartHealth / 100f));

            // La primera rata de cada cliente es su "player object"; las demás
            // son suyas igualmente (ownership) pero sin ese papel.
            // 0.36.1: NINGUNA rata es el "PlayerObject" de Netcode. Al despawnear el
            // PlayerObject de un jugador, Netcode le quita la vista de los PlayerObjects
            // de los DEMÁS; al volver a la sala (revancha) el cliente ya no recibía el
            // "borra la rata del anfitrión", la destruía por su cuenta y su red se
            // rompía (se movía en su pantalla pero nadie lo veía ni podía disparar).
            // Nada del juego usa PlayerObject: basta con dar la propiedad.
            no.SpawnWithOwnership(clientId, destroyWithScene: true);

            spawnedRats.Add(no);

            if (debugLogs)
                Debug.Log($"[GameSceneSpawnManager] ✅ Rata '{ratName}' equipo {team} (cliente {clientId}) en {pos} (index {index}). NetId={no.NetworkObjectId}");

            // Color de equipo (opcional, si el NetworkPlayerMovement lo soporta).
            ApplyTeamColor(go, index);
        }

        /// <summary>
        ///  Calcula la posición de mundo donde debe aparecer una rata a partir
        ///  de su <paramref name="index"/> (0, 1, 2...). Usa el SpawnPoint del
        ///  array para la X y, si el terreno procedural está listo y el toggle
        ///  está ON, pega la Y a la superficie actual del mapa.
        ///
        ///  También se usa como "fallback de rescate" cuando una rata cae al
        ///  vacío — la re-teleportamos a este sitio.
        /// </summary>
        private int spawnTeamHint = -1;

        private Vector3 ResolveSpawnPosition(int index)
        {
            Vector3 pos = Vector3.zero;
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                int sp = index % spawnPoints.Length;
                if (spawnPoints[sp] != null)
                    pos = spawnPoints[sp].position;
            }

            if (snapToTerrainSurface)
            {
                var generator = FindFirstObjectByType<TerrainGenerator>();
                if (generator != null && generator.HasHeightLine)
                {
                    // MODO NUEVO: spawn 100% aleatorio en cualquier sitio pisable
                    // (suelo, cuevas o islas — todo en un solo pool que ya está
                    // filtrado por el escaneo de terreno).
                    if (useRandomValidSpawn)
                    {
                        // Lejos de las demás ratas (salvo la propia, si es un rescate).
                        var avoid = new List<Vector3>(usedSpawns);
                        if (index < avoid.Count) avoid.RemoveAt(index);
                        // Con muchas ratas no caben todas a 12 u: separamos menos.
                        int teamsTotal = MatchRules.Mode == MatchMode.Local ? MatchRules.EffectiveLocalTeams : NetworkManager.Singleton.ConnectedClientsIds.Count;
                        int expected = Mathf.Max(spawnedRats.Count + 1, teamsTotal * MatchRules.EffectiveRatsPerTeam);
                        float minDist = expected > 4 ? Mathf.Min(minDistanceBetweenSpawns, 6f) : minDistanceBetweenSpawns;
                        // 0.31: con 30-40 ratas, aunque el mapa crezca, 6 u no caben todas.
                        if (expected > 24) minDist = Mathf.Min(minDist, 4.5f);
                        // 0.25 — Fuertes: cada equipo en su mitad (pares a la izquierda, impares a la derecha).
                        Vector3? validPos = MatchRules.EffectiveGame == GameMode.Fuertes && spawnTeamHint >= 0
                            ? generator.GetRandomValidSpawnWorld(avoid, minDist * 0.6f, spawnTeamHint % 2 == 0 ? 0.03f : 0.6f, spawnTeamHint % 2 == 0 ? 0.4f : 0.97f)
                            : generator.GetRandomValidSpawnWorld(avoid, minDist);
                        if (validPos.HasValue)
                        {
                            while (usedSpawns.Count <= index) usedSpawns.Add(validPos.Value);
                            usedSpawns[index] = validPos.Value;
                            pos = validPos.Value + Vector3.up * randomSpawnOffsetY;
                            if (debugLogs)
                                Debug.Log($"[GameSceneSpawnManager] Spawn #{index} en punto válido random: {pos}");
                            return pos;   // saltamos la lógica antigua
                        }
                        else if (debugLogs)
                        {
                            Debug.LogWarning("[GameSceneSpawnManager] Pool de spawn vacío — fallback a superficie normal.");
                        }
                    }

                    // MODO ANTIGUO: superficie + probabilidad de isla explícita
                    bool spawnedOnIsland = false;
                    if (floatingIslandSpawnChance > 0f && Random.value < floatingIslandSpawnChance)
                    {
                        Vector3? islandPos = PickRandomIslandSpawn(generator);
                        if (islandPos.HasValue)
                        {
                            pos = islandPos.Value + Vector3.up * surfaceOffsetY;
                            spawnedOnIsland = true;
                            if (debugLogs)
                                Debug.Log($"[GameSceneSpawnManager] Spawn #{index} en ISLA flotante: {pos}");
                        }
                    }

                    if (!spawnedOnIsland)
                    {
                        Vector3? surface = generator.GetSurfaceWorldPos(pos.x, surfaceSearchRadiusPx);
                        if (surface.HasValue)
                        {
                            Vector3 s = surface.Value;
                            pos.x = surfaceSearchRadiusPx > 0 ? s.x : pos.x;
                            pos.y = s.y + surfaceOffsetY;
                            if (debugLogs)
                                Debug.Log($"[GameSceneSpawnManager] Snap spawn #{index} a superficie: {pos}");
                        }
                        else if (debugLogs)
                        {
                            Debug.LogWarning($"[GameSceneSpawnManager] GetSurfaceWorldPos devolvió null para X={pos.x}. Usando SpawnPoint tal cual.");
                        }
                    }
                }
                else if (debugLogs)
                {
                    Debug.Log("[GameSceneSpawnManager] No hay TerrainGenerator con mapa generado todavía — spawn con SpawnPoint literal.");
                }
            }

            // Verificación anti-clipping: si por lo que sea (isla flotante, cueva
            // justo debajo del SpawnPoint, cálculo impreciso) el punto elegido
            // cae DENTRO del terreno, subimos la Y en pequeños pasos hasta
            // dejar a la rata en aire limpio.
            if (verifySpawnIsClear)
            {
                for (int attempt = 0; attempt < maxClearAttempts; attempt++)
                {
                    Collider2D overlap = Physics2D.OverlapCircle(
                        new Vector2(pos.x, pos.y),
                        spawnClearRadius,
                        terrainLayerMask);
                    if (overlap == null) break; // limpio
                    pos.y += clearAttemptStep;
                    if (debugLogs)
                        Debug.Log($"[GameSceneSpawnManager] Spawn #{index} clipeaba con '{overlap.name}', subo a Y={pos.y}");
                }
            }

            return pos;
        }

        private void ApplyTeamColor(GameObject ratGo, int index)
        {
            if (teamColors == null || teamColors.Length == 0) return;
            // La rata dibujada por código (RatAppearance) lleva el color en el
            // casco y lo calcula cada cliente; teñirla entera la ensuciaría.
            if (ratGo.GetComponent<RatAppearance>() != null) return;
            Color col = teamColors[index % teamColors.Length];

            // Buscamos un SpriteRenderer hijo y le ponemos el color; si hay
            // varios, coloreamos todos. Esto es un "tint" suave.
            var srs = ratGo.GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
            foreach (var sr in srs)
            {
                // No queremos colorear cosas que no son el cuerpo (p.ej. el bazooka
                // que ya tiene su propia imagen). Aplicamos el tint solo a los
                // sprites cuyo nombre NO contenga "bazooka" ni "lanzamisiles".
                string n = sr.gameObject.name.ToLowerInvariant();
                if (n.Contains("bazooka") || n.Contains("lanzamisiles") || n.Contains("dot") || n.Contains("ratbody")) continue;

                // Mezcla suave para no perder el sprite original.
                sr.color = Color.Lerp(Color.white, col, 0.6f);
            }
        }

        /// <summary>
        ///  Devuelve la posición WORLD de la cima de una isla flotante random,
        ///  o null si no hay islas en este mapa. Se usa para spawnear ratas
        ///  en islas y no siempre en el suelo principal.
        /// </summary>
        private Vector3? PickRandomIslandSpawn(TerrainGenerator generator)
        {
            if (generator == null) return null;
            var tops = generator.GetFloatingIslandTops();
            if (tops == null || tops.Count == 0) return null;

            var islandTop = tops[Random.Range(0, tops.Count)];
            float ppu = generator.PixelsPerUnit;
            Vector3 terrainPos = generator.transform.position;
            // Píxel → mundo: +0.5 para centrar en el píxel
            return new Vector3(
                terrainPos.x + (islandTop.x + 0.5f) / ppu,
                terrainPos.y + (islandTop.y + 0.5f) / ppu,
                terrainPos.z);
        }
    }
}
