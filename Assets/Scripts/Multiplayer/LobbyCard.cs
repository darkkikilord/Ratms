using Ratms.UI;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.8 — MULTIJUGADOR «Primera línea», a pantalla completa. Dos momentos:
    ///   · Fuera de una sala: nombre, partida rápida, crear sala y unirse con código;
    ///     a la derecha, tu equipo en el bar.
    ///   · En la sala: a la izquierda tu bando y las reglas (el anfitrión las cambia, el
    ///     resto las ve); a la derecha el código, la rata de cada jugador y los botones.
    ///  La lógica (conectar, empezar, salir) sigue en <see cref="MultiplayerMenuController"/>.
    /// </summary>
    public class LobbyCard : MonoBehaviour
    {
        private MultiplayerMenuController menu;

        public void Init(MultiplayerMenuController m) => menu = m;

        private TeamEditor editor;

        public void OpenEditor()
        {
            if (editor != null) return;
            editor = gameObject.AddComponent<TeamEditor>();
            editor.OnClose = CloseEditor;
        }

        public void CloseEditor()
        {
            if (editor == null) return;
            Destroy(editor);
            foreach (var pe in GetComponents<PixelEditor>()) Destroy(pe);
            foreach (var ie in GetComponents<IconEditor>()) Destroy(ie);
            editor = null;
            PlayerPrefs.Save();
        }

        private void OnDisable() => CloseEditor();

        /// <summary>Dónde va el chat de la sala: x, borde de abajo, ancho y líneas (en unidades de TrenchGUI).</summary>
        public static (float x, float bottom, float w, int lines) ChatSpot { get; private set; } = (24f, 900f, 640f, 4);

        private void OnGUI()
        {
            if (menu == null || editor != null) return;   // 0.51: editando "Mi equipo", esto se esconde
            bool home = menu.HomeVisible, room = menu.LobbyVisible;
            if (!home && !room) return;
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: LobbyCard.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            TrenchGUI.Begin(1440f, 1080f);
            Flat.FullScreen();
            if (home) DrawHome();
            else
            {
                var nm = NetworkManager.Singleton;
                if (nm != null && nm.IsListening) DrawRoom(nm);
                else Flat.Cover(new Rect(0f, 0f, TrenchGUI.VW, TrenchGUI.VH), Flat.Back("multijugador_bar"));
            }
            TrenchGUI.End();
        }

        // ==============================================================
        //  FUERA DE UNA SALA
        // ==============================================================
        private string nameDraft = "";
        private void DrawHome()
        {
            float vw = TrenchGUI.VW, vh = TrenchGUI.VH, pw = 540f, x = 52f, w = pw - 104f;
            Flat.Cover(new Rect(pw, 0f, vw - pw, vh), Flat.Back("multijugador_bar"));
            Flat.Fill(new Rect(0f, 0f, pw, vh), Flat.Cream);
            Flat.Txt(new Rect(x, 44f, w, 96f), "Multijugador", Flat.Heavy, 78, Flat.Ink, TextAnchor.MiddleLeft);

            Flat.Txt(new Rect(x, 166f, w, 38f), "Tu nombre", Flat.Body, 30, Flat.Ink, TextAnchor.MiddleLeft);
            Flat.Fill(new Rect(x, 208f, w, 72f), Flat.Sand);
            // Mientras se escribe manda el borrador: al guardar, el nombre se recorta (y no dejaría poner espacios)
            if (GUI.GetNameOfFocusedControl() != "mj_nombre") nameDraft = PlayerNameRegistry.LocalName;
            string name = Flat.Edit(new Rect(x + 20f, 208f, w - 40f, 72f), nameDraft, 16, "Rata", 36, null, "mj_nombre");
            if (name != nameDraft) { nameDraft = name; if (name.Trim().Length > 0) PlayerNameRegistry.LocalName = name; }

            GUI.enabled = !menu.Busy;
            if (Flat.Button(new Rect(x, 304f, w, 106f), "Partida rápida", false, 44, "mj_rapida", Flat.Tone.Red)) menu.OnQuickMatchClicked();
            if (Flat.Button(new Rect(x, 426f, w, 100f), "Crear sala", false, 40, "mj_crear")) menu.CreateRoom();

            Flat.Txt(new Rect(x, 578f, w, 38f), "Código de otra sala", Flat.Body, 30, Flat.Ink, TextAnchor.MiddleLeft);
            Flat.Fill(new Rect(x, 620f, w, 72f), Flat.Sand);
            var e = Event.current;
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl() == "mj_codigo";
            menu.JoinCode = Flat.Edit(new Rect(x + 20f, 620f, w - 40f, 72f), menu.JoinCode, 12, "ABC123", 36, null, "mj_codigo").ToUpperInvariant();
            if (Flat.Button(new Rect(x, 710f, w, 72f), "Unirse con código", false, 34, "mj_unirse", Flat.Tone.Ink) || (enter && !menu.Busy)) menu.JoinRoom();
            GUI.enabled = true;

            Flat.Para(new Rect(x, 806f, w, vh - 806f - 140f), menu.Status, 28, menu.Busy ? Flat.Ink : Flat.Red);
            bool back = Flat.Button(new Rect(x, vh - 116f, 140f, 68f), "Volver", false, 32, "mj_volver");
            if ((back || (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) || TrenchGUI.PadBack()) && !menu.Busy) menu.ShowMain();

            // Tu equipo, esperando en el bar
            float rw = vw - pw, m = 60f;
            Flat.TxtOver(new Rect(pw + m, 52f, rw - m * 2f, 44f), "Tu equipo", Flat.Body, 34, Color.white, TextAnchor.MiddleLeft);
            Flat.TxtOver(new Rect(pw + m, 92f, rw - m * 2f, 120f), TeamProfile.TeamName.Length > 0 ? TeamProfile.TeamName : PlayerNameRegistry.LocalName, Flat.Heavy, 104, Color.white, TextAnchor.MiddleLeft);
            float cw = Mathf.Min(300f, (rw - m) / TeamProfile.Slots), x0 = pw + rw * 0.5f - cw * (TeamProfile.Slots - 1) * 0.5f, feet = vh - 230f;
            for (int i = 0; i < TeamProfile.Slots; i++)
            {
                Flat.Rat(x0 + i * cw, feet, Mathf.Min(12f, cw / 22f), TeamEditor.ShownLook(i), TeamProfile.Style(i), 0, i * 0.8f);
                string n = TeamProfile.RatName(i);
                n = n.Length > 0 ? n : Loc.F("Rata {0}", i + 1);
                float nw = Mathf.Min(cw - 14f, Flat.Wide(n, Flat.Heavy, 36) + 36f);
                Flat.Fill(new Rect(x0 + i * cw - nw * 0.5f, feet + 26f, nw, 58f), Flat.Cream);
                Flat.Txt(new Rect(x0 + i * cw - nw * 0.5f + 8f, feet + 26f, nw - 16f, 58f), n, Flat.Heavy, 36, Flat.Ink, TextAnchor.MiddleCenter);
            }
            if (Flat.Button(new Rect(vw - 60f - 300f, vh - 116f, 300f, 68f), "Vestir a mis ratas", false, 32, "mj_vestir")) OpenEditor();
        }

        // ==============================================================
        //  EN LA SALA
        // ==============================================================
        private void DrawRoom(NetworkManager nm)
        {
            bool host = nm.IsServer;
            float vw = TrenchGUI.VW, vh = TrenchGUI.VH, pw = host ? 760f : 620f, x = 44f, w = pw - 88f;
            Flat.Cover(new Rect(pw, 0f, vw - pw, vh), Flat.Back("multijugador_bar"));
            Flat.Fill(new Rect(0f, 0f, pw, vh), Flat.Cream);

            // ---------------- Izquierda: tu bando y las reglas ----------------
            Flat.Txt(new Rect(x, 30f, w - 250f, 92f), "Tu sala", Flat.Heavy, 72, Flat.Ink, TextAnchor.MiddleLeft);
            if (Flat.Button(new Rect(x + w - 240f, 44f, 240f, 64f), "Mi equipo e icono", false, 28, "sala_equipo")) OpenEditor();
            // 0.26: BANDO — los que eligen el mismo, juegan en el mismo equipo.
            float y = 136f;
            {
                int side = LobbySync.LocalSide;
                string val = side < 0 ? Loc.T("Automático") : Loc.T(MatchRules.LocalTeamNames[side]);
                int step = TrenchGUI.Stepper(new Rect(x, y, w, 50f), "Mi bando", val);
                if (step != 0) LobbySync.LocalSide = ((side + 1 + step + MatchRules.MaxTeams + 1) % (MatchRules.MaxTeams + 1)) - 1;
            }
            y += 70f;
            Flat.Txt(new Rect(x, y, w, 46f), host ? "Reglas de la partida" : "Reglas del anfitrión", Flat.Heavy, 38, Flat.Ink, TextAnchor.MiddleLeft);
            y += 58f;
            if (host) RulesEditor.Draw(new Rect(x, y, w, 0f), 46f, 58f, ambience: false);
            else
            {
                string rules = string.IsNullOrEmpty(LobbySync.RulesSummary) ? "…" : Loc.Show(LobbySync.RulesSummary);
                foreach (var part in rules.Split(new[] { " · " }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    Flat.Txt(new Rect(x, y, w, 48f), char.ToUpperInvariant(part[0]) + part.Substring(1), Flat.Body, 30, Flat.Ink, TextAnchor.MiddleLeft);
                    y += 52f;
                    Flat.Fill(new Rect(x, y - 3f, w, 2f), Flat.Sand);
                }
            }

            // ---------------- Derecha arriba: el código ----------------
            var roster = LobbySync.Roster;
            float rx = pw + 50f, rw = vw - pw - 100f;
            Flat.TxtOver(new Rect(rx, 40f, rw, 42f), Loc.F("En la sala: {0} de {1}", roster.Count, MatchRules.MaxTeams), Flat.Body, 32, Color.white, TextAnchor.MiddleLeft);
            string code = menu.RoomCode;
            if (!string.IsNullOrEmpty(code))
            {
                float cw = Mathf.Min(rw - 170f, Flat.Wide(code, Flat.Heavy, 124) + 8f);
                Flat.TxtOver(new Rect(rx, 78f, cw, 126f), code, Flat.Heavy, 124, Color.white, TextAnchor.MiddleLeft);
                if (Flat.Button(new Rect(rx + cw + 24f, 112f, 140f, 64f), menu.CodeCopied ? "¡Copiado!" : "Copiar", false, 30, "sala_copiar")) menu.CopyRoomCode();
            }
            bool narrow = rw < 1000f;
            float top = 226f;
            {
                // El ambiente: lo cambia el anfitrión
                float mw = Mathf.Min(420f, rw);
                var box = narrow ? new Rect(rx, top, mw, 80f) : new Rect(rx + rw - mw, 52f, mw, 80f);
                if (host)
                {
                    TrenchGUI.Panel(box);
                    int bs = MatchRules.BiomeSetting;
                    int st = TrenchGUI.Stepper(new Rect(box.x + 10f, box.y + 10f, mw - 20f, 60f), "", MatchRules.BiomeName(bs), 0f);
                    if (st != 0) MatchRules.BiomeSetting = (bs + st + MatchRules.BiomeChoices) % MatchRules.BiomeChoices;
                }
                else Flat.TxtOver(box, "El ambiente lo elige el anfitrión", Flat.Body, 28, Color.white, narrow ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
                if (narrow) top += 96f;
            }
            // 0.36: la sala está anunciada en la partida rápida · 0.95: alguien ha intentado entrar con otra versión
            string note = !string.IsNullOrEmpty(LobbySync.Notice) && Time.unscaledTime - LobbySync.NoticeAt < 10f ? Loc.Show(LobbySync.Notice)
                        : host && QuickMatch.Hosting ? Loc.T("Partida rápida: cualquiera puede entrar sin código.") : menu.Status;
            if (!string.IsNullOrEmpty(note)) { Flat.TxtOver(new Rect(rx, top - 20f, rw, 38f), note, Flat.Body, 28, Flat.Yellow, TextAnchor.MiddleLeft); }
            top += 34f;

            // ---------------- Los jugadores ----------------
            float bottom = vh - 150f, chatH = 150f;
            DrawPlayers(nm, new Rect(pw + 20f, top, vw - pw - 40f, bottom - chatH - top));
            ChatSpot = (rx, bottom - 6f, Mathf.Min(760f, rw), 4);

            // ---------------- Abajo ----------------
            float by = vh - 134f, bh = 92f;
            int waiting = 0;
            foreach (var p in roster) if (!p.ready && p.id != NetworkManager.ServerClientId) waiting++;
            float mainW = Mathf.Min(360f, rw * 0.45f), exitW = 220f;
            if (host)
            {
                bool can = roster.Count >= 2 && waiting == 0;
                GUI.enabled = can;
                if (Flat.Button(new Rect(rx, by, mainW, bh), "Empezar partida", false, 42, "sala_empezar", Flat.Tone.Red)) menu.StartGame();
                GUI.enabled = true;
            }
            else
            {
                bool ready = LobbySync.LocalReady;
                if (Flat.Button(new Rect(rx, by, mainW, bh), ready ? "Espera, aún no" : "¡Listo!", false, 42, "sala_listo", ready ? Flat.Tone.Ink : Flat.Tone.Red)) LobbySync.LocalReady = !ready;
            }
            string wait = roster.Count < 2 ? Loc.T("Pásale el código a alguien") : waiting > 1 ? Loc.F("Faltan {0} por estar listos", waiting) : waiting == 1 ? Loc.T("Falta 1 por estar listo")
                        : Loc.T(host ? "Todos listos" : "Todos listos: empieza el anfitrión");
            Flat.TxtOver(new Rect(rx + mainW + 24f, by, rw - mainW - exitW - 48f, bh), wait, Flat.Body, 32, Color.white, TextAnchor.MiddleLeft);
            if (Flat.Button(new Rect(rx + rw - exitW, by + 14f, exitW, 64f), "Salir de la sala", false, 30, "sala_salir")) menu.LeaveRoom();
        }

        /// <summary>La primera rata de cada jugador, con su nombre y si está listo. Con más de 5, en dos filas.</summary>
        private static void DrawPlayers(NetworkManager nm, Rect area)
        {
            var roster = LobbySync.Roster;
            int n = roster.Count;
            if (n == 0) { Flat.TxtOver(area, "Conectando…", Flat.Heavy, 56, Color.white, TextAnchor.MiddleCenter); return; }
            int perRow = area.width / Mathf.Min(n, 5) < 170f ? 3 : 5;
            int rows = (n + perRow - 1) / perRow; perRow = (n + rows - 1) / rows;
            bool big = rows == 1;
            float rowH = area.height / rows, plateH = big ? 100f : 58f, tagH = big ? 50f : 36f, cw = Mathf.Min(300f, area.width / perRow);
            for (int i = 0; i < n; i++)
            {
                var e = roster[i];
                int row = i / perRow, inRow = Mathf.Min(perRow, n - row * perRow);
                float cx = area.center.x + (i % perRow - (inRow - 1) * 0.5f) * cw, y = area.y + row * rowH;
                bool isHost = e.id == NetworkManager.ServerClientId, me = e.id == nm.LocalClientId;
                int team = e.side >= 0 ? e.side : i;

                float tagY = y + rowH - tagH - 12f, feet = tagY - 16f, room = feet - (y + plateH);
                var (look, style) = LobbySync.FaceOf(e.id);
                // 1.0: medida por el dibujo de verdad: ni tapa el cartel ni pisa a la de al lado
                var size = Flat.RatSize(look, style, team);
                Flat.Rat(cx, feet, Mathf.Clamp(Mathf.Min((room - 10f) / size.y, cw * 0.54f / size.x), 2f, 12f), look, style, team, i * 0.7f, fitBig: false);

                // Placa: raya del color del equipo, nombre y quién es
                string sub = Loc.T(isHost ? "Anfitrión" : "Invitado") + (me ? " " + Loc.T("(tú)") : "") + (e.side >= 0 ? " · " + Loc.T(MatchRules.LocalTeamNames[e.side % MatchRules.LocalTeamNames.Length]) : "");
                float ns = big ? 38f : 30f, icon = PlayerIcon.TextureOf(e.id) != null ? plateH - 24f : 0f;
                float pw = Mathf.Min(cw - 16f, Mathf.Max(Flat.Wide(e.name, Flat.Heavy, (int)ns), big ? Flat.Wide(sub, Flat.Body, 24) : 0f) + 44f + (icon > 0f ? icon + 10f : 0f));
                var plate = new Rect(cx - pw * 0.5f, y, pw, plateH);
                Flat.Fill(plate, me ? Flat.Yellow : Flat.Cream);
                Flat.Fill(new Rect(plate.x, plate.y, pw, 8f), TurnHUD.TeamColor(team));
                float tx = plate.x + 14f;
                if (icon > 0f) { PlayerIcon.Draw(new Rect(tx, plate.y + 16f, icon, icon), e.id); tx += icon + 12f; }
                var align = icon > 0f ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                Flat.Txt(new Rect(tx, plate.y + 10f, plate.xMax - 12f - tx, big ? 50f : 44f), e.name, Flat.Heavy, (int)ns, Flat.Ink, align);
                if (big) Flat.Txt(new Rect(tx, plate.y + 58f, plate.xMax - 12f - tx, 34f), sub, Flat.Body, 24, Flat.Ink, align);

                // 1.0: si ha grabado gritos, se le puede callar
                if (!me && OwnScreams.HasAny(e.id))
                {
                    bool off = OwnScreams.Muted.Contains(e.id);
                    string mt = Loc.T(off ? "Gritos callados" : "Callar gritos");
                    float mw = Flat.Wide(mt, Flat.Body, 22) + 28f;
                    if (Flat.Button(new Rect(cx - mw * 0.5f, y + plateH + 8f, mw, 36f), mt, off, 22, "callar" + e.id, Flat.Tone.Ink)) { if (off) OwnScreams.Muted.Remove(e.id); else OwnScreams.Muted.Add(e.id); }
                }

                bool ready = e.ready || isHost;
                string tag = Loc.T(ready ? "¡Listo!" : "Pensando…");
                float tw = Flat.Wide(tag, Flat.Body, big ? 32 : 24) + 36f;
                var tr = new Rect(cx - tw * 0.5f, tagY, tw, tagH);
                Flat.Fill(tr, ready ? Flat.Red : Flat.Cream);
                Flat.Txt(tr, tag, Flat.Body, big ? 32 : 24, ready ? Flat.White : Flat.Ink, TextAnchor.MiddleCenter);
            }
        }
    }
}
