using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using Ratms.World;

namespace Ratms.Networking
{
    /// <summary>
    ///  Controlador del PANEL DE MULTIJUGADOR dentro del MainMenu.
    ///
    ///  Sustituye al NetworkBootstrap (que era IMGUI rústico) por una UI
    ///  bonita con Canvas + Buttons + TMP_InputField.
    ///
    ///  Flujo:
    ///    1. Usuario pulsa "Jugar" en el MainMenu → se muestra este panel.
    ///    2. El HOST pulsa "Crear sala"   → RelayManager crea sala, recibe
    ///       código corto (ej. ABC123) y lo enseña en pantalla. Se muestra
    ///       la zona "Esperando jugadores..." con un botón "Empezar" que
    ///       solo se activa cuando hay ≥ 2 jugadores conectados.
    ///    3. El CLIENTE introduce el código → RelayManager.JoinAsync. Cuando
    ///       conecta, entra automáticamente en la zona de espera (no necesita
    ///       pulsar "Empezar", eso es cosa del host).
    ///    4. Al pulsar "Empezar partida" el host llama a
    ///       NetworkManager.SceneManager.LoadScene("Escenario 1"). NGO
    ///       sincroniza la carga → todos aterrizan en el escenario a la vez.
    ///    5. El GameSceneSpawnManager (en el Escenario 1) spawneará cada
    ///       rata en su SpawnPoint correspondiente.
    ///
    ///  Notas:
    ///    • Este GameObject debe vivir como HIJO de un GameObject persistente
    ///      (DontDestroyOnLoad) junto con el NetworkManager y el RelayManager,
    ///      porque tiene que seguir vivo al cargar el Escenario 1 para poder
    ///      escuchar desconexiones y volver al menú. PERO el PANEL de UI
    ///      solo existe en el MainMenu; al cambiar de escena lo ocultamos.
    ///
    ///    • Si prefieres mantenerlo simple (no persistente), coméntame y lo
    ///      dejamos solo en el MainMenu — perderemos la capacidad de volver
    ///      al menú sin reiniciar, pero ahorramos complicaciones.
    /// </summary>
    public class MultiplayerMenuController : MonoBehaviour
    {
        [Header("Dependencias")]
        [Tooltip("El RelayManager (normalmente en el mismo GameObject persistente que el NetworkManager).")]
        [SerializeField] private RelayManager relayManager;

        [Header("Paneles del menú")]
        [Tooltip("Panel raíz del MAIN del menú (con botones Jugar / Opciones / Salir).")]
        [SerializeField] private GameObject mainPanel;

        [Tooltip("Panel de elección HOST / CLIENT (con los botones 'Crear sala' y 'Unirse').")]
        [SerializeField] private GameObject multiplayerPanel;

        [Tooltip("Panel de espera: muestra el código y 'Esperando jugadores...' para el host.")]
        [SerializeField] private GameObject lobbyPanel;

        [Header("Config")]
        [Tooltip("Nombre EXACTO de la escena del escenario de juego. Añádela en Build Settings.")]
        [SerializeField] private string gameSceneName = "Escenario 1";

        /// <summary>Escena de juego (la usa también el modo Práctica).</summary>
        public string GameSceneName => gameSceneName;

        [Tooltip("Mínimo de jugadores para poder empezar (por defecto 2 — host + 1).")]
        [SerializeField] private int minPlayersToStart = 2;

        // ----------------------------------------------------------------
        private bool isBusy;
        /// <summary>Creando sala, buscando partida o entrando en una.</summary>
        public bool Busy => isBusy;
        /// <summary>Lo último que ha pasado ("Creando sala...", errores...). Lo pinta <see cref="LobbyCard"/>.</summary>
        public string Status { get; private set; } = "";
        /// <summary>Código que se está escribiendo para entrar en otra sala.</summary>
        public string JoinCode = "";
        /// <summary>El código de la sala en la que estoy (el mío si soy el anfitrión).</summary>
        public string RoomCode => relayManager == null ? "" : NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost ? relayManager.LastJoinCode : RelayManager.LastJoinedCode;
        /// <summary>¿Se acaba de copiar el código?</summary>
        public bool CodeCopied => Time.unscaledTime < codeCopiedUntil;

        // ================================================================
        /// <summary>
        ///  El controlador VIVO (el del objeto persistente). Úsalo en vez de una
        ///  referencia del Inspector: al recargar el MainMenu, la copia nueva de
        ///  la escena se destruye y sus referencias quedan muertas.
        /// </summary>
        public static MultiplayerMenuController Instance { get; private set; }

        /// <summary>¿Seguimos dentro de una sala online (conectados y sin estar cerrando)?</summary>
        public static bool InOnlineRoom
        {
            get
            {
                var nm = NetworkManager.Singleton;
                return nm != null && nm.IsListening && !nm.ShutdownInProgress
                       && (nm.IsHost || nm.IsClient) && MatchRules.Mode == MatchMode.Online;
            }
        }

        private void Awake()
        {
            // ¿Ya hay un controlador persistente vivo? Entonces este es la COPIA
            // que trae el MainMenu al recargarse (volver de una partida). Antes
            // las dos copias manejaban paneles a la vez: el persistente apuntaba
            // a los paneles de la escena vieja (destruidos) y la copia enseñaba
            // el lobby mientras el menú principal también se encendía → botones
            // de los dos paneles uno encima de otro. Ahora el persistente ADOPTA
            // los paneles nuevos y la copia se apaga sin hacer nada.
            if (Instance != null && Instance != this)
            {
                enabled = false;
                Instance.AdoptSceneUI(this);
                return;
            }
            Instance = this;

            LobbySync.Ensure();
            if (GetComponent<LobbyCard>() == null) gameObject.AddComponent<LobbyCard>().Init(this);
            // Auto-resolver el RelayManager. Orden de búsqueda:
            //   1. Mismo GameObject  2. Padres  3. Cualquier sitio en la escena.
            if (relayManager == null) relayManager = GetComponent<RelayManager>();
            if (relayManager == null) relayManager = GetComponentInParent<RelayManager>();
            if (relayManager == null) relayManager = FindFirstObjectByType<RelayManager>();

            HideSceneUI();
            ShowInitialPanel();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        ///  0.99.8: los paneles de la escena solo dicen QUÉ pantalla toca (encendido o apagado);
        ///  la dibuja <see cref="LobbyCard"/>. Aquí se vuelven invisibles y no se pueden pulsar.
        /// </summary>
        private void HideSceneUI()
        {
            foreach (var p in new[] { multiplayerPanel, lobbyPanel })
            {
                if (p == null) continue;
                var g = p.GetComponent<CanvasGroup>();
                if (g == null) g = p.AddComponent<CanvasGroup>();
                g.alpha = 0f; g.interactable = false; g.blocksRaycasts = false;
            }
        }

        /// <summary>
        ///  Arranque: si venimos de una partida y seguimos en la sala, LOBBY
        ///  directamente; si no, menú principal.
        /// </summary>
        private void ShowInitialPanel()
        {
            if (InOnlineRoom) ShowLobby(); else ShowMain();
            SetStatus("");
            if (InOnlineRoom) RefreshLobbyUI();
        }

        /// <summary>
        ///  Toma los paneles y botones de la copia recién cargada del MainMenu
        ///  (los nuestros murieron con la escena anterior).
        /// </summary>
        private void AdoptSceneUI(MultiplayerMenuController fresh)
        {
            mainPanel              = fresh.mainPanel;
            multiplayerPanel       = fresh.multiplayerPanel;
            lobbyPanel             = fresh.lobbyPanel;
            isBusy = false;

            HideSceneUI();
            // Si venimos de una partida online acabada, "¡Listo!" vuelve a no.
            if (InOnlineRoom && LobbySync.LocalReady) LobbySync.LocalReady = false;
            ShowInitialPanel();
        }

        private void OnEnable()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback    += HandleClientConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback   += HandleClientDisconnected;
                NetworkManager.Singleton.OnServerStarted              += HandleServerStarted;
            }
            if (!string.IsNullOrEmpty(ConnectionLostOverlay.PendingRejoinCode)) StartCoroutine(AutoRejoin());
        }

        /// <summary>0.23: venimos de "Volver a la partida": entrar ya con el último código.</summary>
        private IEnumerator AutoRejoin()
        {
            string code = ConnectionLostOverlay.PendingRejoinCode;
            ConnectionLostOverlay.PendingRejoinCode = null;
            yield return null; yield return null;   // que el menú termine de montarse
            ShowMultiplayer();
            JoinCode = code;
            JoinRoom();
        }

        private void OnDisable()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback    -= HandleClientConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback   -= HandleClientDisconnected;
                NetworkManager.Singleton.OnServerStarted              -= HandleServerStarted;
            }
        }

        // ================================================================
        // NAVEGACIÓN DE PANELES
        // ================================================================
        /// <summary>
        ///  Llamado desde el botón "Jugar" del MainMenuController.
        ///  Muestra el panel de elección Host/Client.
        /// </summary>
        public void ShowMultiplayer()
        {
            SetActive(mainPanel, false);
            SetActive(multiplayerPanel, true);
            SetActive(lobbyPanel, false);
            SetStatus("");
            PrefillJoinCodeFromClipboard();
        }

        // ---- 0.22: código de sala fácil de pasar ----------------------------
        private float codeCopiedUntil = -1f;
        private string autoCopiedCode;

        /// <summary>Si en el portapapeles hay algo con pinta de código de sala, lo deja puesto.</summary>
        private void PrefillJoinCodeFromClipboard()
        {
            if (!string.IsNullOrWhiteSpace(JoinCode)) return;
            string clip = (GUIUtility.systemCopyBuffer ?? "").Trim();
            int colon = clip.LastIndexOf(':');            // "Código: ABC123" también vale
            if (colon >= 0) clip = clip.Substring(colon + 1).Trim();
            if (clip.Length < 6 || clip.Length > 8) return;
            foreach (char c in clip) if (!char.IsLetterOrDigit(c)) return;
            JoinCode = clip.ToUpper();
        }

        public void CopyRoomCode()
        {
            if (string.IsNullOrEmpty(RoomCode)) return;
            GUIUtility.systemCopyBuffer = RoomCode;
            codeCopiedUntil = Time.unscaledTime + 2.5f;
            Sfx.Play(Sfx.Id.Tick);
        }

        public void ShowMain()
        {
            SetActive(mainPanel, true);
            SetActive(multiplayerPanel, false);
            SetActive(lobbyPanel, false);
            SetStatus("");
        }

        public void ShowLobby()
        {
            SetActive(mainPanel, false);
            SetActive(multiplayerPanel, false);
            SetActive(lobbyPanel, true);
            RefreshLobbyUI();
        }

        /// <summary>
        ///  Oculta TODOS los paneles del menú. Se llama al cargar el Escenario 1
        ///  para que no tape el juego.
        /// </summary>
        /// <summary>¿Está abierta la sala de espera? (lo lee LobbyCard)</summary>
        public bool HomeVisible => multiplayerPanel != null && multiplayerPanel.activeInHierarchy;
        public bool LobbyVisible => lobbyPanel != null && lobbyPanel.activeInHierarchy;

        public void HideAllPanels()
        {
            SetActive(mainPanel, false);
            SetActive(multiplayerPanel, false);
            SetActive(lobbyPanel, false);
        }

        // ================================================================
        // ACCIONES (botones)
        // ================================================================
        // ---- 0.36: PARTIDA RÁPIDA -------------------------------------------
        /// <summary>
        ///  Busca una sala abierta y entra; si no hay, crea una y la anuncia
        ///  (<see cref="QuickMatch"/>). Luego es la sala de espera de siempre.
        /// </summary>
        public async void OnQuickMatchClicked()
        {
            if (isBusy || relayManager == null) return;
            isBusy = true;
            SetStatus("Buscando partida...");
            string code = await QuickMatch.FindAsync(relayManager);
            if (!string.IsNullOrEmpty(code))
            {
                SetStatus(Ratms.UI.Loc.F("Uniéndose a {0}...", code));
                bool ok = await relayManager.JoinAsync(code);
                isBusy = false;
                if (ok) { ShowLobby(); return; }
                SetStatus("❌ Error al unirse. Prueba otra vez.");
                return;
            }
            if (QuickMatch.LastError != null)
            {
                isBusy = false;
                SetStatus("❌ " + QuickMatch.LastError);
                return;
            }
            SetStatus("No hay partidas abiertas: creando una...");
            string mine = await relayManager.CreateHostAsync();
            if (string.IsNullOrEmpty(mine))
            {
                isBusy = false;
                SetStatus("❌ Error creando sala. Revisa la consola.");
                return;
            }
            bool published = await QuickMatch.PublishAsync(mine, PlayerNameRegistry.LocalName);
            isBusy = false;
            ShowLobby();
            if (!published) SetStatus("❌ " + QuickMatch.LastError);
        }

        public async void CreateRoom()
        {
            if (isBusy || relayManager == null) return;
            isBusy = true;
            SetStatus("Creando sala...");

            string code = await relayManager.CreateHostAsync();

            isBusy = false;

            if (string.IsNullOrEmpty(code))
            {
                SetStatus("❌ Error creando sala. Revisa la consola.");
                return;
            }

            // Al crear el host, pasamos al lobby.
            ShowLobby();
        }

        public async void JoinRoom()
        {
            if (isBusy || relayManager == null) return;

            string code = (JoinCode ?? "").Trim().ToUpper();
            if (string.IsNullOrEmpty(code))
            {
                SetStatus("Introduce un código para unirte.");
                return;
            }

            isBusy = true;
            SetStatus(Ratms.UI.Loc.F("Uniéndose a {0}...", code));

            bool ok = await relayManager.JoinAsync(code);

            isBusy = false;

            if (!ok)
            {
                SetStatus("❌ Error al unirse. ¿El código es correcto?");
                return;
            }

            // Cliente conectado → pasamos al lobby (se mostrará "Esperando al host...").
            ShowLobby();
        }

        public void StartGame()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsHost) return;
            if (NetworkManager.Singleton.ConnectedClients.Count < minPlayersToStart)
            {
                SetStatus(Ratms.UI.Loc.F("Necesitas al menos {0} jugadores.", minPlayersToStart));
                return;
            }
            if (!LobbySync.AllReady)
            {
                SetStatus("Esperando a que todos marquen ¡Listo!");
                return;
            }

            // Ocultamos el menú antes del cambio de escena para evitar que se vea
            // sobrepuesto durante la transición.
            HideAllPanels();

            // NGO carga la escena SINCRONIZADA en todos los clientes.
            MatchRules.Mode = MatchMode.Online;
            Ratms.UI.Flat.DropBacks();
            NetworkManager.Singleton.SceneManager.LoadScene(gameSceneName, LoadSceneMode.Single);
        }

        public void LeaveRoom()
        {
            if (NetworkManager.Singleton != null &&
                (NetworkManager.Singleton.IsHost || NetworkManager.Singleton.IsClient))
            {
                NetworkManager.Singleton.Shutdown();
            }

            // Damos un pequeño retardo para que el Shutdown se procese antes
            // de volver a mostrar el menú principal.
            StartCoroutine(ReturnToMainAfterFrame());
        }

        private IEnumerator ReturnToMainAfterFrame()
        {
            yield return null;
            ShowMain();
        }

        // ================================================================
        // EVENTOS DE RED
        // ================================================================
        private void HandleServerStarted()
        {
            // El HOST ya está servidor + cliente — el RefreshLobbyUI se encarga
            // de mostrar el código y habilitar/deshabilitar el botón Empezar.
            RefreshLobbyUI();
        }

        private void HandleClientConnected(ulong clientId)
        {
            RefreshLobbyUI();
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            // Si el que se fue soy yo (cliente, no host), vuelvo al menú.
            var nm = NetworkManager.Singleton;
            if (nm != null && !nm.IsServer && clientId == nm.LocalClientId)
            {
                SetStatus("Te has desconectado de la sala.");
                ShowMain();
                return;
            }

            RefreshLobbyUI();
        }

        // ================================================================
        // UI del lobby
        // ================================================================
        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: MultiplayerMenuController.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            // Refresco defensivo mientras el lobby esté abierto, por si se pierde
            // algún evento (poco común pero nos curamos en salud).
            if (lobbyPanel != null && lobbyPanel.activeInHierarchy)
                RefreshLobbyUI();
        }

        private void RefreshLobbyUI()
        {
            if (lobbyPanel == null || !lobbyPanel.activeInHierarchy) return;
            var nm = NetworkManager.Singleton;
            if (nm == null) return;

            // Sala recién creada: el código se copia solo para pegarlo en Discord/WhatsApp.
            if (nm.IsHost && relayManager != null && !string.IsNullOrEmpty(relayManager.LastJoinCode) && autoCopiedCode != relayManager.LastJoinCode)
            {
                autoCopiedCode = relayManager.LastJoinCode;
                CopyRoomCode();
            }
        }

        // ================================================================
        private void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        private void SetStatus(string msg) => Status = (msg ?? "").Replace("❌ ", "");
    }
}
