using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  SALA DE ESPERA ONLINE (antes de cargar la partida):
    ///   • Lista de jugadores con su NOMBRE y si están LISTOS.
    ///   • Las REGLAS que ha elegido el host (las ven todos).
    ///
    ///  Va por mensajes con nombre de NGO (CustomMessagingManager), así no
    ///  hace falta ningún objeto de red en la escena del menú:
    ///   cliente → servidor  "ratms_hello"  (nombre, listo)
    ///   servidor → todos    "ratms_roster" (jugadores + resumen de reglas)
    /// </summary>
    public class LobbySync : MonoBehaviour
    {
        public struct Entry { public ulong id; public string name; public bool ready; public sbyte side; }

        // 0.99.8: la primera rata del equipo de cada jugador, para enseñarla en la sala
        private readonly Dictionary<ulong, (ulong look, RatStyle style)> faces = new();
        /// <summary>La rata que representa a un jugador en la sala (si sale al azar, una inventada pero siempre la misma).</summary>
        public static (ulong look, RatStyle style) FaceOf(ulong clientId)
        {
            (ulong look, RatStyle style) f = default;
            var nm = NetworkManager.Singleton;
            if (nm != null && clientId == nm.LocalClientId) return (Ratms.UI.TeamEditor.ShownLook(0), TeamProfile.Style(0));
            if (instance != null) instance.faces.TryGetValue(clientId, out f);
            if (f.look == 0)
            {
                f.look = RatLook.Random(new System.Random(7919 * (int)(clientId % 100000) + 13)).Pack();
                if (instance != null) instance.faces[clientId] = f;
            }
            return f;
        }


        /// <summary>
        ///  0.26: BANDO elegido en la sala (-1 = automático: equipo propio;
        ///  0-3 = Rojos/Azules/Verdes/Amarillos). Los del mismo bando comparten equipo.
        /// </summary>
        public static int LocalSide
        {
            get => instance != null ? instance.localSide : -1;
            set { Ensure(); instance.localSide = Mathf.Clamp(value, -1, MatchRules.MaxTeams - 1); instance.SendHello(); }
        }
        private int localSide = -1;

        /// <summary>(Servidor) Bando elegido por un jugador (-1 = automático).</summary>
        public static int SideOf(ulong clientId)
        {
            if (instance == null) return -1;
            foreach (var e in instance.roster) if (e.id == clientId) return e.side;
            return instance.server.TryGetValue(clientId, out var s) ? s.side : -1;
        }

        private static LobbySync instance;
        public static IReadOnlyList<Entry> Roster => instance != null ? instance.roster : (IReadOnlyList<Entry>)System.Array.Empty<Entry>();
        public static string RulesSummary => instance != null ? instance.rules : "";

        /// <summary>¿Estoy listo? (lo cambia el botón del lobby)</summary>
        public static bool LocalReady
        {
            get => instance != null && instance.localReady;
            set { Ensure(); instance.localReady = value; instance.SendHello(); }
        }

        /// <summary>¿Están listos todos los jugadores (el host cuenta como listo)?</summary>
        public static bool AllReady
        {
            get
            {
                if (instance == null) return true;
                foreach (var e in instance.roster)
                    if (!e.ready && e.id != NetworkManager.ServerClientId) return false;
                return true;
            }
        }

        private readonly List<Entry> roster = new();
        private readonly Dictionary<ulong, TeamProfile.Data> profiles = new();

        /// <summary>(Servidor) "Mi equipo" que ha mandado un jugador (nombres y aspectos), o null.</summary>
        public static TeamProfile.Data ProfileOf(ulong clientId)
        {
            if (instance != null && instance.profiles.TryGetValue(clientId, out var p)) return p;
            var nm = NetworkManager.Singleton;
            return nm != null && clientId == nm.LocalClientId ? TeamProfile.Local() : null;
        }

        private static void WriteProfile(FastBufferWriter w, TeamProfile.Data d)
        {
            w.WriteValueSafe(d.team ?? "");
            for (int i = 0; i < TeamProfile.Slots; i++)
            {
                w.WriteValueSafe(d.names[i] ?? ""); w.WriteValueSafe(d.looks[i]);
                w.WriteValueSafe(d.styles[i].a); w.WriteValueSafe(d.styles[i].b); w.WriteValueSafe(d.styles[i].c);   // 0.99
                w.WriteValueSafe(d.styles[i].d); w.WriteValueSafe(d.styles[i].e);   // 1.0
                w.WriteValueSafe(d.story[i].marks); w.WriteValueSafe(d.story[i].mote);
            }
            for (int i = 0; i < 3; i++) w.WriteValueSafe(d.lines[i] ?? "");
            bool flag = d.flag != null && d.flag.Length == TeamFlag.Bytes; w.WriteValueSafe(flag); if (flag) w.WriteBytesSafe(d.flag, TeamFlag.Bytes);
        }

        private static TeamProfile.Data ReadProfile(FastBufferReader r)
        {
            var d = new TeamProfile.Data();
            r.ReadValueSafe(out string team);
            d.team = team;
            for (int i = 0; i < TeamProfile.Slots; i++)
            {
                r.ReadValueSafe(out string n);
                r.ReadValueSafe(out ulong l);
                r.ReadValueSafe(out ulong sa); r.ReadValueSafe(out ulong sb); r.ReadValueSafe(out ulong sc);   // 0.99
                r.ReadValueSafe(out ulong sd); r.ReadValueSafe(out ulong se);   // 1.0
                r.ReadValueSafe(out ushort marks); r.ReadValueSafe(out byte mote); d.story[i] = (marks, mote);
                d.names[i] = n; d.looks[i] = l; d.styles[i] = (sa, sb, sc, sd, se);
            }
            for (int i = 0; i < 3; i++) { r.ReadValueSafe(out string l); d.lines[i] = TeamFlag.Clean(l); }
            r.ReadValueSafe(out bool flag); if (flag) { var b = new byte[TeamFlag.Bytes]; r.ReadBytesSafe(ref b, TeamFlag.Bytes); d.flag = b; }
            return d;
        }
        // 0.51: icono de jugador (1 byte "tiene" + 128 bytes)
        private static void WriteIcon(FastBufferWriter w, byte[] packed)
        {
            bool has = packed != null && packed.Length == PlayerIcon.PackedBytes;
            w.WriteValueSafe(has);
            if (has) w.WriteBytesSafe(packed, PlayerIcon.PackedBytes);
        }

        private static byte[] ReadIcon(FastBufferReader r)
        {
            if (!r.TryBeginRead(1)) return null;
            r.ReadValueSafe(out bool has);
            if (!has || !r.TryBeginRead(PlayerIcon.PackedBytes)) return null;
            var b = new byte[PlayerIcon.PackedBytes];
            r.ReadBytesSafe(ref b, PlayerIcon.PackedBytes);
            return b;
        }

        private readonly Dictionary<ulong, Entry> server = new();
        private string rules = "";
        private bool localReady;
        private bool registered, helloSent;
        private string lastRulesSent, lastNameSent;
        private float resendAt;

        public static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("[LobbySync]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<LobbySync>();
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: LobbySync.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            var nm = NetworkManager.Singleton;
            bool listening = nm != null && nm.IsListening && nm.CustomMessagingManager != null;
            if (!listening)
            {
                if (registered) { registered = false; helloSent = false; versionWarned = false; roster.Clear(); server.Clear(); localReady = false; profiles.Clear(); faces.Clear(); PlayerIcon.ClearAll(); }
                return;
            }
            if (!registered) Register(nm);

            // El host re-envía si cambia el nombre o las reglas; el cliente, su nombre.
            if (Time.unscaledTime >= resendAt)
            {
                resendAt = Time.unscaledTime + 0.5f;
                if (nm.IsServer)
                {
                    string r = Ratms.UI.RulesEditor.Summary();
                    if (r != lastRulesSent || PlayerNameRegistry.LocalName != lastNameSent || ProfileSig() != lastProfileSent) SendHello();
                }
                else if (nm.IsConnectedClient && (!helloSent || PlayerNameRegistry.LocalName != lastNameSent || ProfileSig() != lastProfileSent)) SendHello();
            }
        }

        private void Register(NetworkManager nm)
        {
            registered = true;
            var cmm = nm.CustomMessagingManager;
            cmm.RegisterNamedMessageHandler("ratms_hello", OnHello);
            cmm.RegisterNamedMessageHandler("ratms_roster", OnRoster);
            cmm.RegisterNamedMessageHandler("ratms_bye", (sender, _) => NetworkTurnManager.Leavers.Add(sender));
            cmm.RegisterNamedMessageHandler("ratms_hostbye", (_, _) => ConnectionLostOverlay.HostClosed = true);
            cmm.RegisterNamedMessageHandler("ratms_version", OnVersionRejected);   // 0.95
            if (nm.IsServer)
            {
                nm.OnClientDisconnectCallback -= OnClientLeft;
                nm.OnClientDisconnectCallback += OnClientLeft;
            }
            SendHello();
        }

        // 0.22.1: si cambias "Mi equipo" estando ya en la sala, se vuelve a mandar.
        private string lastProfileSent;
        private static string ProfileSig()
        {
            var d = TeamProfile.Local();
            var sb = new System.Text.StringBuilder(d.team ?? "");
            for (int i = 0; i < TeamProfile.Slots; i++) sb.Append('|').Append(d.names[i]).Append(':').Append(d.looks[i]).Append(':').Append(d.styles[i].a).Append('.').Append(d.styles[i].b).Append('.').Append(d.styles[i].c).Append('.').Append(d.styles[i].d).Append('.').Append(d.styles[i].e);
            for (int i = 0; i < TeamProfile.Slots; i++) sb.Append('|').Append(d.story[i].marks).Append('.').Append(d.story[i].mote);   // 1.0
            sb.Append('|').Append(string.Join("|", d.lines)).Append('|').Append(d.flag != null ? System.Convert.ToBase64String(d.flag) : "");
            sb.Append("|icon:").Append(PlayerIcon.LocalSig);   // 0.51: el icono también se reenvía si cambia
            return sb.ToString();
        }

        /// <summary>
        ///  0.23: el cliente avisa de que se va A PROPÓSITO (antes de Shutdown),
        ///  para que el host no le guarde el sitio para reconectar.
        /// </summary>
        public static void SayGoodbye()
        {
            ConnectionLostOverlay.LeftOnPurpose = true;
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening) return;
            using var w = new FastBufferWriter(8, Allocator.Temp);
            w.WriteValueSafe((byte)1);
            if (nm.IsServer)
            {
                // El host se va: a los clientes no les ofrecemos "volver".
                foreach (var id in nm.ConnectedClientsIds)
                    if (id != nm.LocalClientId)
                        nm.CustomMessagingManager.SendNamedMessage("ratms_hostbye", id, w, NetworkDelivery.Reliable);
                return;
            }
            if (!nm.IsConnectedClient) return;
            nm.CustomMessagingManager.SendNamedMessage("ratms_bye", NetworkManager.ServerClientId, w, NetworkDelivery.Reliable);
        }

        // ------------------------------------------------------------
        //  0.95 — VERSIONES
        // ------------------------------------------------------------
        private bool versionWarned;
        /// <summary>Aviso para el anfitrión cuando echa a alguien por la versión (lo pinta la sala).</summary>
        public static string Notice { get; private set; }
        public static float NoticeAt { get; private set; } = -100f;

        private static string TryReadString(FastBufferReader r)
        {
            try
            {
                if (!r.TryBeginRead(4)) return null;
                r.ReadValueSafe(out string s);
                return s;
            }
            catch (System.Exception) { return null; }
        }

        private void RejectVersion(NetworkManager nm, ulong sender, string theirs)
        {
            using var w = new FastBufferWriter(64, Allocator.Temp);
            w.WriteValueSafe(Ratms.UI.MenuDressing.Version);
            nm.CustomMessagingManager.SendNamedMessage("ratms_version", sender, w, NetworkDelivery.Reliable);
            Notice = Ratms.UI.Loc.Pack("Alguien ha intentado entrar con Ratms {0}: necesita la {1}.", string.IsNullOrEmpty(theirs) ? "antiguo" : theirs, Ratms.UI.MenuDressing.Version);
            NoticeAt = Time.unscaledTime;
            Debug.LogWarning($"[LobbySync] Cliente {sender} con versión {theirs ?? "(antigua)"}: lo saco de la sala.");
            StartCoroutine(KickLater(sender));
        }

        private System.Collections.IEnumerator KickLater(ulong id)
        {
            yield return new WaitForSecondsRealtime(0.6f);   // que le llegue el aviso antes de cortar
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsServer && System.Linq.Enumerable.Contains(nm.ConnectedClientsIds, id)) nm.DisconnectClient(id);
        }

        private void OnVersionRejected(ulong _, FastBufferReader r)
        {
            string hostVer = TryReadString(r);
            if (versionWarned) return;
            versionWarned = true;
            VersionCheck.Show(hostVer, VersionCheck.Newer(Ratms.UI.MenuDressing.Version, hostVer));
        }

        private void OnClientLeft(ulong id)
        {
            if (server.Remove(id)) Broadcast();
        }

        /// <summary>Manda mi nombre y si estoy listo (al host, o lo aplica directamente si SOY el host).</summary>
        private void SendHello()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || !registered) return;
            lastProfileSent = ProfileSig();
            if (nm.IsServer)
            {
                lastNameSent = PlayerNameRegistry.LocalName;
                server[nm.LocalClientId] = new Entry { id = nm.LocalClientId, name = PlayerNameRegistry.LocalName, ready = true, side = (sbyte)localSide };
                profiles[nm.LocalClientId] = TeamProfile.Local();
                var mine = PlayerIcon.LoadLocal();
                PlayerIcon.Set(nm.LocalClientId, mine != null ? PlayerIcon.Pack(mine) : null);
                Broadcast();
                return;
            }
            if (!nm.IsConnectedClient) return;
            lastNameSent = PlayerNameRegistry.LocalName;
            helloSent = true;
            using var w = new FastBufferWriter(1024, Allocator.Temp, 8192);
            w.WriteValueSafe(PlayerNameRegistry.LocalName ?? "Rata");
            w.WriteValueSafe(localReady);
            WriteProfile(w, TeamProfile.Local());
            w.WriteValueSafe((sbyte)localSide);
            WriteIcon(w, PlayerIcon.LoadLocal() is { } ic ? PlayerIcon.Pack(ic) : null);   // 0.51
            w.WriteValueSafe(Ratms.UI.MenuDressing.Version);   // 0.95: para avisar si no es la misma versión
            nm.CustomMessagingManager.SendNamedMessage("ratms_hello", NetworkManager.ServerClientId, w, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private void OnHello(ulong sender, FastBufferReader r)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;
            r.ReadValueSafe(out string name);
            r.ReadValueSafe(out bool ready);
            profiles[sender] = ReadProfile(r);
            sbyte side = -1;
            if (r.TryBeginRead(1)) r.ReadValueSafe(out side);
            PlayerIcon.Set(sender, ReadIcon(r));   // 0.51
            // 0.95: ¿misma versión? Las de antes de la 0.95 no la mandan.
            string ver = TryReadString(r);
            if (ver != Ratms.UI.MenuDressing.Version)
            {
                RejectVersion(nm, sender, ver);
                return;
            }
            server[sender] = new Entry { id = sender, name = string.IsNullOrWhiteSpace(name) ? "Rata" : name, ready = ready, side = side };
            PlayerNameRegistry.SetName(sender, server[sender].name);
            Broadcast();
        }

        private void Broadcast()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;
            lastRulesSent = Ratms.UI.RulesEditor.Summary();
            // El host también es jugador
            server[nm.LocalClientId] = new Entry { id = nm.LocalClientId, name = PlayerNameRegistry.LocalName, ready = true, side = (sbyte)localSide };
            // Copia local para el host
            roster.Clear();
            foreach (var e in server.Values) roster.Add(e);
            roster.Sort((a, b) => a.id.CompareTo(b.id));
            rules = lastRulesSent;

            using var w = new FastBufferWriter(4096, Allocator.Temp, 16384);
            w.WriteValueSafe(rules);
            w.WriteValueSafe(roster.Count);
            foreach (var e in roster) { w.WriteValueSafe(e.id); w.WriteValueSafe(e.name); w.WriteValueSafe(e.ready); w.WriteValueSafe(e.side); }
            foreach (var e in roster) WriteIcon(w, PlayerIcon.PackedOf(e.id));   // 0.51: iconos de todos
            w.WriteValueSafe(Ratms.UI.MenuDressing.Version);   // 0.95
            // 0.99.8: el aspecto de la primera rata de cada uno (al final: las versiones de antes lo ignoran)
            foreach (var e in roster)
            {
                ulong look = 0; (ulong a, ulong b, ulong c, ulong d, ulong e) st = default;
                if (profiles.TryGetValue(e.id, out var p)) { look = p.looks[0]; st = p.styles[0]; }
                w.WriteValueSafe(look); w.WriteValueSafe(st.a); w.WriteValueSafe(st.b); w.WriteValueSafe(st.c); w.WriteValueSafe(st.d); w.WriteValueSafe(st.e);
                faces[e.id] = (look, RatStyle.Unpack(st.a, st.b, st.c, st.d, st.e));
            }
            foreach (var id in nm.ConnectedClientsIds)
                if (id != nm.LocalClientId)
                    nm.CustomMessagingManager.SendNamedMessage("ratms_roster", id, w, NetworkDelivery.ReliableFragmentedSequenced);
        }

        private void OnRoster(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out string rulesText);
            r.ReadValueSafe(out int n);
            roster.Clear();
            for (int i = 0; i < n; i++)
            {
                r.ReadValueSafe(out ulong id);
                r.ReadValueSafe(out string name);
                r.ReadValueSafe(out bool ready);
                r.ReadValueSafe(out sbyte side);
                roster.Add(new Entry { id = id, name = name, ready = ready, side = side });
                PlayerNameRegistry.SetName(id, name);
            }
            foreach (var e in roster) PlayerIcon.Set(e.id, ReadIcon(r));   // 0.51
            rules = rulesText;
            // 0.95: un anfitrión de antes de la 0.95 no manda su versión: es más viejo que yo
            string hostVer = TryReadString(r);
            if (hostVer != Ratms.UI.MenuDressing.Version && !versionWarned)
            {
                versionWarned = true;
                VersionCheck.Show(hostVer, VersionCheck.Newer(Ratms.UI.MenuDressing.Version, hostVer) || string.IsNullOrEmpty(hostVer));
                SayGoodbye();
                NetworkManager.Singleton?.Shutdown();
                return;
            }
            foreach (var e in roster)
            {
                if (!r.TryBeginRead(48)) break;
                r.ReadValue(out ulong look); r.ReadValue(out ulong a); r.ReadValue(out ulong b); r.ReadValue(out ulong c); r.ReadValue(out ulong d2); r.ReadValue(out ulong e2);
                faces[e.id] = (look, RatStyle.Unpack(a, b, c, d2, e2));
            }
        }
    }
}
