using System.Collections;
using System.Linq;
using Ratms.Networking;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.36.1 — REVANCHA ONLINE (papeles "rematchhost" / "rematchclient", los
    ///  lanza <c>tools\autotest-multi.ps1 -Rematch</c>). Partida 1 → se acaba →
    ///  el anfitrión pulsa "Revancha (volver a la sala)" → los dos vuelven a la
    ///  sala, marcan ¡Listo! → partida 2. En la partida 2 el cliente debe poder
    ///  moverse Y ACTUAR (soltar dinamita) y el anfitrión debe VERLO.
    ///  (Bug que vieron los amigos: tras la revancha se movían pero no podían
    ///  hacer nada y los demás no los veían.)
    /// </summary>
    public partial class AutoPlayTest
    {
        private string RatsDebug()
        {
            var all = FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None);
            return $"{all.Length} ratas: " + string.Join(" · ", all.Select(m =>
                $"{m.name}[id {(m.IsSpawned ? m.NetworkObjectId.ToString() : "SIN RED")} dueño {(m.IsSpawned ? m.OwnerClientId.ToString() : "?")}{(m.IsOwner ? " MÍA" : "")} eq {m.TeamIndex.Value} escena {m.gameObject.scene.name}]"));
        }

        private IEnumerator CaptureLater(string name, float delay)
        {
            yield return new WaitForSeconds(delay);
            yield return Capture(name);
        }

        /// <summary>1.0: ¿han llegado enteros los gritos del otro? (-1 = ese no lo ha grabado)</summary>
        private IEnumerator CheckScreams(ulong who, int[] seeds)
        {
            bool ok = true; int bytes = 0;
            for (int i = 0; i < seeds.Length; i++)
            {
                var got = OwnScreams.Of(who, i); bytes += got?.Length ?? 0;
                ok &= seeds[i] < 0 ? got == null : got != null && got.SequenceEqual(FakeBlob(seeds[i]));
            }
            var his = NetworkPlayerMovement.All.FirstOrDefault(m => m.OwnerClientId == who && m.isActiveAndEnabled);
            int before = OwnScreams.Played;            // los que ya han sonado solos en la partida
            yield return new WaitForSecondsRealtime(1.6f);   // que se calle: una rata no grita dos cosas a la vez
            int p0 = OwnScreams.Played; if (his != null) RatVoice.Say(his, RatVoice.Kind.Hurt);
            for (int i = 0; i < 4 && OwnScreams.Played == p0 && his != null; i++) { yield return new WaitForSecondsRealtime(0.8f); p0 = OwnScreams.Played; RatVoice.Say(his, RatVoice.Kind.Hurt); }   // le pilló a medio grito
            OwnScreams.Muted.Add(who); int p1 = OwnScreams.Played; if (his != null) RatVoice.Say(his, RatVoice.Kind.Death); int p2 = OwnScreams.Played; OwnScreams.Muted.Remove(who);
            Check($"Gritos del otro jugador: {bytes} bytes, iguales: {ok} · en la partida: {before} · suena: {p1 - p0} (su rata: {(his != null ? his.RatName.Value.ToString() : "ninguna")}, volumen {PlayerPrefs.GetFloat("opt_master", 0.8f) * RatVoice.Volume:0.00}) · callado: {p2 - p1}", ok && p1 == p0 + 1 && p2 == p1, "Gritos online: no llegan o no se pueden callar");
        }

        private IEnumerator RunRematchHost()
        {
            Log("Papel: REVANCHA ONLINE (anfitrión)");
            NetworkTurnManager.TestSnail = true; FakeTeam(4);
            OwnScreams.TestNoDisk = true; for (int i = 0; i < 4; i++) OwnScreams.Save(i, FakeBlob(i));   // 1.0: gritos inventados
            if (SlowMotion.Enabled) { StartCoroutine(WatchComic()); StartCoroutine(WatchMarks()); };
            MatchRules.OverrideRatsPerTeam = 1;
            yield return new WaitForSeconds(2f);
            var nm = NetworkManager.Singleton;
            var menu = FindFirstObjectByType<MultiplayerMenuController>();
            menu?.HideAllPanels();
            nm.GetComponent<UnityTransport>()?.SetConnectionData("127.0.0.1", Ratms.Networking.LocalPort.Value, "127.0.0.1");
            if (!nm.StartHost()) { Finish("No se pudo arrancar el host"); yield break; }
            menu?.ShowLobby();
            yield return WaitFor(() => nm.ConnectedClientsIds.Count >= 2 && LobbySync.AllReady, 60f, "cliente conectado y listo");
            if (finished) yield break;
            // 0.37: chat en la sala de espera
            yield return WaitFor(() => ChatSystem.Received >= 1, 10f, "el chat del cliente en la sala", fatal: false);
            Check($"Chat en la sala → mensajes recibidos: {ChatSystem.Received}", ChatSystem.Received >= 1, "Chat: el anfitrión no recibe el mensaje de la sala");
            yield return Capture("R00_host_chat_sala");

            for (int match = 1; match <= 2; match++)
            {
                Log($"---- Partida {match} ----");
                MatchRules.OverrideParachute = match == 1; MatchRules.OverrideMapShape = match == 1 ? Ratms.World.MapShape.Dibujado : Ratms.World.MapShape.Normal; DropPlane.TestJumps = new[] { 0.35f };   // 1.0
                if (match == 1) StartCoroutine(WatchDrop("anfitrión"));
                nm.SceneManager.LoadScene(gameScene, LoadSceneMode.Single);
                NetworkTurnManager tm = null;
                yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && tm.CurrentRatId.Value != ulong.MaxValue, 60f, "empezar la partida");
                if (finished) yield break;
                yield return new WaitForSeconds(1.5f);
                Log("Anfitrión ve " + RatsDebug());
                if (match == 2)
                {
                    // Turno del cliente
                    for (int k = 0; k < 4 && tm.CurrentTurnClientId.Value == nm.LocalClientId; k++)
                    {
                        ulong cur = tm.CurrentRatId.Value;
                        tm.EndTurnServerRpc();
                        yield return WaitFor(() => tm.CurrentRatId.Value != cur && !tm.InTransition.Value, 12f, "turno del cliente");
                    }
                    var theirs = tm.CurrentRat;
                    Vector2 start = theirs != null ? (Vector2)theirs.transform.position : Vector2.zero;
                    Log($"Turno del cliente con '{(theirs != null ? theirs.RatName.Value.ToString() : "?")}' en {start}");
                    int recv0 = ChatSystem.Received, emo0 = ChatSystem.EmotesPlayed;
                    float t0 = Time.time;
                    bool sawDynamite = false; float seenAt = 0f;
                    bool shot = false;
                    while (Time.time - t0 < 9f)
                    {
                        if (!shot && ChatSystem.EmotesPlayed > emo0) { shot = true; StartCoroutine(CaptureLater("R03_host_chat_emote", 0.5f)); }
                        // Vista ya la dinamita, se le quita la mecha: si no, revienta a su dueña y se acaba la partida a medias
                        foreach (var g in FindObjectsByType<NetworkGrenade>(FindObjectsSortMode.None))
                            if (g.IsDynamite.Value) { if (!sawDynamite) seenAt = Time.time; sawDynamite = true; if (Time.time > seenAt + 1.6f && g.IsSpawned) g.NetworkObject.Despawn(); }
                        yield return null;
                    }
                    // 0.37: el cliente ha escrito y hecho un emote al empezar su turno
                    Check($"Chat y emotes en partida → mensajes nuevos {ChatSystem.Received - recv0} · emotes vistos {ChatSystem.EmotesPlayed - emo0}",
                          ChatSystem.Received > recv0 && ChatSystem.EmotesPlayed > emo0, "Chat/emotes: el anfitrión no ve lo del cliente");
                    CheckExtras(1, 6);   // 1.0
                    yield return CheckScreams(NetworkManager.Singleton.ConnectedClientsIds.First(c => c != NetworkManager.Singleton.LocalClientId), new[] { 5, 6, -1, -1 });
                    ChatSystem.SendChat("¡Ni de broma, sarnoso!");
                    ChatSystem.SendEmote(1);
                    yield return new WaitForSeconds(3f);
                    float moved = theirs != null ? Vector2.Distance(start, theirs.transform.position) : 0f;
                    Check($"Revancha → el anfitrión ve moverse al cliente: {moved:F2} u · ve su dinamita: {sawDynamite}",
                          moved > 0.4f && sawDynamite, "Revancha: el cliente no puede actuar o el anfitrión no lo ve");
                    yield return Capture("R02_host_revancha");
                    // 1.0: la gaviota se lleva la rata del OTRO ordenador (la mueve él, la decide el anfitrión)
                    if (theirs == null || theirs.Health.IsDead.Value) Log("(la rata del cliente ha muerto con su dinamita: sin gaviota)");
                    else
                    {
                        yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue, 15f, "un turno para la gaviota", fatal: false);
                        tm.TestBeast = NetworkTurnManager.Beast.Gull; tm.TestEndTurnServer();
                        yield return new WaitForSeconds(1f);
                        yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue, 15f, "el turno del aviso", fatal: false);
                        tm.TestBeastVictim = theirs.NetworkObjectId; float gx = theirs.transform.position.x; tm.TestEndTurnServer();   // sea de quien sea el turno
                        yield return new WaitForSeconds(BeastFx.GullPick + 1.2f); bool held = theirs.Carried; yield return Capture("R04_host_gaviota");
                        yield return new WaitForSeconds(BeastFx.GullFlight + 0.8f);
                        Check($"Gaviota online (anfitrión) → la lleva: {held} · {Mathf.Abs(theirs.transform.position.x - gx):0.0} u · caracol en {(SnailView.Current != null ? SnailView.Current.Position.x : 0f):0.00}", held && Mathf.Abs(theirs.transform.position.x - gx) > 5f, "Gaviota online: no se lleva la rata del otro");
                    }
                    Finish(null);
                    yield break;
                }
                // Partida 1: se acaba enseguida (revientan las ratas del cliente).
                foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None).Where(m => m.IsSpawned && !m.IsOwner))
                {
                    var h = m.GetComponent<NetworkHealth>();
                    h.ApplyDamageServer(999, h.BodyCenter, DamageType.Explosion);
                }
                yield return WaitFor(() => tm.GameEnded.Value, 15f, "fin de la partida 1");
                yield return new WaitForSeconds(3f);
                yield return Capture("R01_host_victoria");
                Log("Anfitrión: REVANCHA (volver a la sala)");
                var ov = FindFirstObjectByType<VictoryOverlay>();
                if (ov != null && ov.OnRematch != null) ov.OnRematch();   // el botón de verdad
                else { Problem("Revancha: no hay botón de revancha en el cartel"); nm.SceneManager.LoadScene("MainMenu", LoadSceneMode.Single); }
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu", 20f, "volver a la sala");
                yield return new WaitForSeconds(2f);
                Log("Anfitrión en la sala: " + RatsDebug());
                yield return WaitFor(() => LobbySync.Roster.Count >= 2 && LobbySync.AllReady, 30f, "que el cliente marque ¡Listo! otra vez");
                if (finished) yield break;
            }
        }

        private IEnumerator RunRematchClient()
        {
            Log("Papel: REVANCHA ONLINE (cliente)"); FakeTeam(6);
            OwnScreams.TestNoDisk = true; OwnScreams.Save(0, FakeBlob(5)); OwnScreams.Save(1, FakeBlob(6));
            if (SlowMotion.Enabled) { StartCoroutine(WatchComic()); StartCoroutine(WatchMarks()); };
            yield return new WaitForSeconds(3f);
            var nm = NetworkManager.Singleton;
            FindFirstObjectByType<MultiplayerMenuController>()?.HideAllPanels();
            nm.GetComponent<UnityTransport>()?.SetConnectionData("127.0.0.1", Ratms.Networking.LocalPort.Value);
            bool connected = false;
            for (int attempt = 0; attempt < 10 && !connected && !finished; attempt++)
            {
                nm.StartClient();
                float t = 0f;
                while (t < 5f && !nm.IsConnectedClient) { t += Time.deltaTime; yield return null; }
                connected = nm.IsConnectedClient;
                if (!connected) { nm.Shutdown(); yield return new WaitForSeconds(1f); }
            }
            if (!connected) { Finish("El cliente no pudo conectarse"); yield break; }
            FindFirstObjectByType<MultiplayerMenuController>()?.ShowLobby();
            yield return new WaitForSeconds(1f);
            ChatSystem.SendChat("¡Hola! ¿Jugamos?");   // 0.37
            yield return new WaitForSeconds(0.5f);
            yield return Capture("R00_cliente_chat_sala");
            LobbySync.LocalReady = true;

            // Partida 1
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && NetworkTurnManager.Instance != null, 40f, "partida 1");
            if (finished) yield break;
            yield return new WaitForSeconds(1.5f);
            Log("Cliente (partida 1) ve " + RatsDebug()); StartCoroutine(WatchDrop("cliente"));   // 1.0
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu", 80f, "volver a la sala");
            if (finished) yield break;
            yield return new WaitForSeconds(2f);
            Log("Cliente en la sala: " + RatsDebug() + $" · sala visible: {MultiplayerMenuController.Instance != null && MultiplayerMenuController.Instance.LobbyVisible}");
            yield return Capture("R01_cliente_sala");
            LobbySync.LocalReady = true;

            // Partida 2
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && FindLocalRat() != null, 40f, "partida 2");
            if (finished) yield break;
            yield return new WaitForSeconds(1.5f);
            Log("Cliente (partida 2) ve " + RatsDebug());
            yield return WaitFor(() => IsMyTurn(nm), 40f, "mi turno en la revancha");
            if (finished) yield break;
            var mine = tm.CurrentRat; CheckExtras(0, 4);   // 1.0
            Log($"Cliente: mi turno · rata '{mine.RatName.Value}' MÍA={mine.IsOwner} · puedo moverla: {mine.CanControlNow} · CanAct en el servidor lo dirá la dinamita");
            // 0.37: primero chat y emote
            int before = ChatSystem.Received, emoBefore = ChatSystem.EmotesPlayed;
            ChatSystem.SendChat("¡Toma dinamita, rata!");
            yield return new WaitForSeconds(1.3f);
            ChatSystem.SendEmote(2);   // baile
            yield return new WaitForSeconds(0.6f);
            yield return Capture("R03_cliente_emote");
            // Hacia donde haya tierra (en un mapa se tiró de cabeza al mar)
            float Land(float dir) { float n = 0f; for (float d = 0.5f; d < 7f; d += 0.5f) { bool any = false; for (float y = 1.5f; y > -3f && !any; y -= 0.25f) any = Ratms.World.DestructibleTerrain.IsSolidAtWorld((Vector2)mine.transform.position + new Vector2(d * dir, y)); if (!any) break; n += 1f; } return n; }
            mine.TestInputX = Land(1f) >= Land(-1f) ? 1f : -1f;
            yield return new WaitForSeconds(1.5f);
            mine.TestInputX = 0f;
            var weapons = mine.GetComponentInChildren<WeaponsMenuUI>();
            weapons.SelectedIndexNet.Value = (int)WeaponsMenuUI.WeaponId.Dynamite;
            yield return new WaitForSeconds(0.4f);
            mine.TestPressFire();
            yield return new WaitForSeconds(1f);
            bool dyn = FindObjectsByType<NetworkGrenade>(FindObjectsSortMode.None).Any(g => g.IsDynamite.Value);
            Check($"Revancha (cliente) → mi dinamita existe en red: {dyn}", dyn, "Revancha: el cliente no puede usar armas");
            // La respuesta del anfitrión (mensaje + risa)
            yield return WaitFor(() => ChatSystem.Received > before + 1 && ChatSystem.EmotesPlayed > emoBefore + 1, 15f, "la respuesta del anfitrión", fatal: false);
            Check($"Chat y emotes (cliente) → mensajes nuevos {ChatSystem.Received - before} · emotes {ChatSystem.EmotesPlayed - emoBefore}",
                  ChatSystem.Received > before + 1 && ChatSystem.EmotesPlayed > emoBefore + 1, "Chat/emotes: el cliente no recibe la respuesta");
            yield return CheckScreams(NetworkManager.ServerClientId, new[] { 0, 1, 2, 3 });
            yield return Capture("R02_cliente_revancha");
            var local = FindLocalRat();
            yield return WaitFor(() => local == null || local.Health.IsDead.Value || local.Carried, 22f, "la gaviota", fatal: false);
            if (local != null && local.Carried)
            {
                float gx = local.transform.position.x; yield return new WaitForSeconds(1.2f); yield return Capture("R04_cliente_gaviota");
                yield return new WaitForSeconds(BeastFx.GullFlight);
                Check($"Gaviota online (cliente) → {Mathf.Abs(local.transform.position.x - gx):0.0} u · suelta: {!local.Carried} · caracol en {(SnailView.Current != null ? SnailView.Current.Position.x : 0f):0.00}", !local.Carried && Mathf.Abs(local.transform.position.x - gx) > 5f && SnailView.Current != null, "Gaviota online: el cliente no se mueve con ella");
            }
            yield return new WaitForSeconds(2f);
            Finish(null);
        }
    }
}
