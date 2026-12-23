using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  HUD del turno, arriba en el centro de la pantalla:
    ///   • De quién es el turno (con su nombre) — "¡TU TURNO!" si es el tuyo.
    ///   • CUENTA ATRÁS grande. En los últimos <see cref="warningSeconds"/>
    ///     segundos se pone roja y "late" para meter prisa.
    ///   • Barra de tiempo que se vacía.
    ///   • VIENTO: flechas hacia el lado al que sopla, más flechas = más fuerte.
    ///
    ///  No hace falta ponerlo en la escena: si no hay ninguno,
    ///  <see cref="NetworkTurnManager"/> lo añade solo al arrancar.
    ///
    ///  Está hecho con IMGUI (OnGUI) a propósito: cero prefabs, cero Canvas,
    ///  se escala con la resolución. Los estilos son PROPIOS (no tocamos
    ///  GUI.skin global, que afectaría a otros OnGUI como el menú de armas).
    /// </summary>
    public class TurnHUD : MonoBehaviour
    {
        [Header("Apariencia")]
        [SerializeField] private Vector2 panelSize = new Vector2(440f, 138f);
        [SerializeField] private float topMargin = 14f;
        [Tooltip("Resolución vertical de referencia: a esta altura de pantalla la escala es 1.")]
        [SerializeField] private float referenceHeight = 1080f;

        [Header("Cuenta atrás")]
        [Tooltip("Segundos finales en los que el número se pone rojo y late.")]
        [SerializeField] private float warningSeconds = 5f;
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f);
        [SerializeField] private Color myTurnColor = new Color(0.55f, 1f, 0.55f);
        [SerializeField] private Color warningColor = new Color(1f, 0.3f, 0.25f);

        [Header("Viento")]
        [SerializeField] private Color windColor = new Color(0.6f, 0.85f, 1f);

        private GUIStyle whoStyle, timeStyle, windStyle;
        private bool wasMyTurn;
        private int lastTickSecond = -1;

        // ==============================================================
        // SALIR AL MENÚ: ESC abre la pausa (y desde ella, "Salir al menú")
        // ==============================================================

        private Ratms.UI.PauseMenu pause;

        /// <summary>Abre la pausa (ESC). Público para la prueba automática.</summary>
        public void OpenPause()
        {
            if (pause == null)
            {
                pause = gameObject.AddComponent<Ratms.UI.PauseMenu>();
                pause.OnExitToMenu = ExitToMenu;
            }
            pause.Open();
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: TurnHUD.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (!(Input.GetKeyDown(KeyCode.Escape) || Ratms.UI.TrenchGUI.PadPause()) || Ratms.UI.PauseMenu.IsOpen) return;   // 0.96: o OPTIONS / START
            if (ChatSystem.Busy) return;   // 0.37: ESC cierra el chat o los emotes, no abre la pausa
            if (pause == null)
            {
                pause = gameObject.AddComponent<Ratms.UI.PauseMenu>();
                pause.OnExitToMenu = ExitToMenu;
            }
            pause.Open();
        }

        /// <summary>
        ///  Sale de la partida y vuelve al menú principal (desconecta de la
        ///  sala). Si eras el host, la partida se acaba para todos.
        /// </summary>
        public static void ExitToMenu()
        {
            var nm = NetworkManager.Singleton;
            LobbySync.SayGoodbye();
            if (nm != null && nm.IsListening) nm.Shutdown();
            PlayerNameRegistry.Clear();
            MatchRules.Mode = MatchMode.Online;
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
        private Texture2D panelTex, barBackTex, barFillTex;
        private float stylesForScale = -1f;

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: TurnHUD.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            var nm = NetworkManager.Singleton;
            if (nm == null || !(nm.IsClient || nm.IsServer)) return;

            var tm = NetworkTurnManager.Instance;
            if (tm == null || tm.GameEnded.Value) return;

            float scale = Mathf.Max(0.6f, Screen.height / referenceHeight) * Ratms.UI.Accessibility.HudScale;   // 0.96: modo tele
            EnsureStyles(scale);

            // TUERTA: en tu turno ves por un solo ojo (bordes negros y rojizos).
            var turnRat = tm.InTransition.Value ? null : tm.CurrentRat;
            var turnHealth = turnRat != null ? turnRat.GetComponent<NetworkHealth>() : null;
            if (turnRat != null && turnRat.IsOwner && turnHealth != null && turnHealth.HeadHurt)
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), BlindTex());

            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            float virtualWidth = Screen.width / scale;
            var panel = new Rect((virtualWidth - panelSize.x) * 0.5f, topMargin, panelSize.x, panelSize.y);
            Box(panel);

            // --- Fila 1: de quién es el turno -------------------------
            string who;
            bool myTurn = false;
            float remaining = Mathf.Max(0f, tm.TurnTimeRemaining.Value);

            Color teamCol = normalColor;
            {
                var rat = tm.InTransition.Value ? null : tm.CurrentRat;
                int team = tm.CurrentTeam.Value;
                if (rat != null) teamCol = TeamTextColor(team);
                myTurn = rat != null && rat.IsOwner;
                // 0.95: el texto solo se rehace si cambia el turno, la rata o el idioma
                var key = (tm.InTransition.Value, tm.CurrentRatId.Value, myTurn, team, Ratms.UI.Loc.English);
                if (whoText == null || !key.Equals(whoKey))
                {
                    whoKey = key;
                    if (tm.InTransition.Value) whoText = Ratms.UI.Loc.T("— Cambiando de turno —");
                    else if (tm.CurrentRatId.Value == ulong.MaxValue || rat == null) whoText = Ratms.UI.Loc.T("Esperando para empezar...");
                    else
                    {
                        string ratName = rat.RatName.Value.ToString();
                        // En partida local todas las ratas son "tuyas": decimos de qué equipo es el turno.
                        whoText = myTurn && !IsHotseat(tm)
                            ? Ratms.UI.Loc.F("¡TU TURNO!  ·  {0}", ratName)
                            : Ratms.UI.Loc.F("Turno de {0}  ·  {1}", tm.TeamDisplayName(team), ratName);
                    }
                }
                who = whoText;
            }
            // Sonidos: "ding" al empezar TU turno y tic-tac en los últimos segundos.
            if (Event.current.type == EventType.Repaint)
            {
                if (myTurn && !wasMyTurn) Sfx.Play(Sfx.Id.TurnStart, 1f, 0f);
                wasMyTurn = myTurn;
                int sec = Mathf.CeilToInt(remaining);
                if (myTurn && sec <= warningSeconds && sec > 0 && sec != lastTickSecond && !tm.InTransition.Value)
                    Sfx.Play(Sfx.Id.Tick, 0.8f, 0f);
                lastTickSecond = sec;
            }

            whoStyle.normal.textColor = tm.CurrentTeam.Value >= 0 ? teamCol : normalColor;
            Text(new Rect(panel.x, panel.y + 6f, panel.width, 26f), who, whoStyle);

            // --- Fila 2: cuenta atrás grande ---------------------------
            bool active = !tm.InTransition.Value && tm.CurrentTurnClientId.Value != ulong.MaxValue;
            if (active)
            {
                int seconds = Mathf.CeilToInt(remaining);
                bool warning = remaining <= warningSeconds;

                // Latido: en los últimos segundos el número crece y encoge
                // una vez por segundo (justo al cambiar de número).
                float pulse = 1f;
                if (warning)
                {
                    float frac = remaining - Mathf.Floor(remaining);   // 1→0 dentro de cada segundo
                    pulse = 1f + 0.35f * Mathf.Clamp01((frac - 0.6f) / 0.4f);
                }
                timeStyle.normal.textColor = warning ? warningColor : (myTurn ? myTurnColor : normalColor);
                if (!warning && IsHotseat(tm)) timeStyle.normal.textColor = teamCol;
                timeStyle.fontSize = Mathf.RoundToInt(46f * pulse);
                Text(new Rect(panel.x, panel.y + 30f, panel.width, 56f), Num(seconds), timeStyle);

                // Barra de tiempo
                float total = Mathf.Max(1f, tm.TurnDuration);
                var bar = new Rect(panel.x + 20f, panel.y + 88f, panel.width - 40f, 8f);
                GUI.DrawTexture(bar, barBackTex);
                var fill = new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(remaining / total), bar.height);
                var prevColor = GUI.color;
                GUI.color = warning ? warningColor : (myTurn ? myTurnColor : normalColor);
                GUI.DrawTexture(fill, barFillTex);
                GUI.color = new Color(1f, 1f, 1f, 0.35f);
                GUI.DrawTexture(new Rect(fill.x, fill.y, fill.width, 2f), barFillTex);   // brillo
                GUI.color = prevColor;
            }

            // --- Fila 3: viento ----------------------------------------
            Text(new Rect(panel.x, panel.y + 102f, panel.width, 28f), WindText(tm.Wind.Value), windStyle);

            // --- Aviso de salida (ESC) ----------------------------------
            {
                bool confirming = false;
                string hint = Ratms.UI.Loc.T("ESC: pausa");
                var r = new Rect(virtualWidth - 360f, 8f, 350f, 24f);
                var prevAlign = windStyle.alignment;
                var prevCol = windStyle.normal.textColor;
                windStyle.alignment = TextAnchor.MiddleRight;
                windStyle.normal.textColor = confirming ? new Color(1f, 0.6f, 0.4f) : new Color(1f, 1f, 1f, 0.45f);
                Text(r, hint, windStyle);
                windStyle.alignment = prevAlign;
                windStyle.normal.textColor = prevCol;
            }

            // --- Reloj de partida / muerte súbita (arriba a la izquierda) ---
            DrawMatchClock(tm);

            // --- Barras de vida de los equipos (abajo en el centro) ------
            DrawTeamBars(tm, virtualWidth, Screen.height / scale);

            // --- Aviso grande (eliminado, muerte súbita...) ---------------
            DrawAnnouncement(virtualWidth, Screen.height / scale);

            // --- 0.96: partida local con mando: "¡Pasa el mando a ...!" ---
            DrawPassPad(tm, virtualWidth, Screen.height / scale);

            // --- Debajo del panel: tu arma (solo en tu turno) ----------
            if (myTurn)
            {
                var menu = LocalWeaponsMenu();
                string weapon = menu != null ? WeaponsMenuUI.ShortName(menu.SelectedWeapon) : "?";
                int ammo = menu != null && menu.SelectedWeapon != WeaponsMenuUI.WeaponId.None ? menu.AmmoLeft(menu.SelectedWeapon) : -1;
                bool armless = menu != null && !menu.HandsOk && menu.SelectedWeapon == WeaponsMenuUI.WeaponId.None;
                var wkey = (menu != null ? (int)menu.SelectedWeapon : -9, ammo, armless, Ratms.UI.Loc.English, Ratms.UI.Controls.Version * 2 + (Ratms.UI.Pad.Active ? 1 : 0));
                if (weaponText == null || !wkey.Equals(weaponKey))
                {
                    weaponKey = wkey;
                    string ammoText = ammo >= 0 ? $" x{ammo}" : "";
                    if (Ratms.UI.Pad.Active)   // 0.96: con el mando, sus botones
                        weaponText = armless ? Ratms.UI.Loc.F("Arma: ¡MORDISCO! ({0})   · sin brazos", Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.Fire))
                                             : Ratms.UI.Loc.F("Arma: {0}{1}   ({2}: rueda  ·  {3}: arsenal)", weapon, ammoText, Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.Wheel), Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.Arsenal));
                    else
                    weaponText = armless ? Ratms.UI.Loc.T("Arma: ¡MORDISCO! (ESPACIO)   · sin brazos") : Ratms.UI.Controls.Explain(Ratms.UI.Loc.F("Arma: {0}{1}   (1-0 o TAB)", weapon, ammoText));
                }
                Text(new Rect(panel.x - 200f, panel.y + panelSize.y + 4f, panel.width + 400f, 24f), weaponText, windStyle);
                // 0.84: depósito del jetpack
                if (menu != null && menu.SelectedWeapon == WeaponsMenuUI.WeaponId.Jetpack && tm.CurrentRat != null)
                {
                    float fuel = tm.CurrentRat.JetFuel01;
                    var tank = new Rect(panel.center.x - 110f, panel.y + panelSize.y + 52f, 220f, 14f);
                    GUI.DrawTexture(tank, barBackTex);
                    var pcol = GUI.color;
                    GUI.color = fuel < 0.3f ? warningColor : new Color(1f, 0.72f, 0.25f);
                    GUI.DrawTexture(new Rect(tank.x, tank.y, tank.width * fuel, tank.height), barFillTex);
                    GUI.color = pcol;
                    Text(new Rect(tank.x - 160f, tank.y - 6f, 150f, 26f), Ratms.UI.Loc.T("Combustible"), windStyle);
                }
                // Lesiones de la rata del turno
                string injuries = turnHealth != null ? turnHealth.InjuryText : "";
                if (!string.IsNullOrEmpty(injuries))
                {
                    var prevCol = windStyle.normal.textColor;
                    windStyle.normal.textColor = new Color(1f, 0.45f, 0.35f);
                    Text(new Rect(panel.x, panel.y + panelSize.y + 24f, panel.width, 24f), Ratms.UI.Loc.F("Heridas: {0}", injuries), windStyle);
                    windStyle.normal.textColor = prevCol;
                }
            }

            GUI.matrix = previous;
        }

        /// <summary>Menú de armas de la rata del turno (si es mía).</summary>
        private static WeaponsMenuUI LocalWeaponsMenu()
        {
            var tm = NetworkTurnManager.Instance;
            var rat = tm != null ? tm.CurrentRat : null;
            return rat != null && rat.IsOwner ? rat.GetComponentInChildren<WeaponsMenuUI>() : null;
        }

        // ==============================================================
        // EQUIPOS
        // ==============================================================
        public static Color TeamColor(int team) => team < 0 ? Color.white : (Color)RatAppearance.ColorForTeam(team);

        /// <summary>Color del equipo aclarado para TEXTO (se lee mejor sobre el panel oscuro).</summary>
        public static Color TeamTextColor(int team) => Color.Lerp(TeamColor(team), Color.white, 0.35f);

        /// <summary>¿Partida local? (los equipos tienen nombre propio en vez del del jugador).</summary>
        private static bool IsHotseat(NetworkTurnManager tm) => MatchRules.Mode == MatchMode.Local;

        // 0.96 — PASA EL MANDO: en partida local con mando, al cambiar de equipo sale un
        // cartel grande con el nombre y el color del equipo al que le toca.
        private int passTeam = -1;
        private float passAt = -10f;
        private string passText;
        /// <summary>Para las pruebas: ¿se está viendo el cartel de pasar el mando?</summary>
        public static bool PassPadShowing { get; private set; }

        private void DrawPassPad(NetworkTurnManager tm, float vw, float vh)
        {
            PassPadShowing = false;
            if (!IsHotseat(tm) || !Ratms.UI.Pad.Connected || tm.CurrentRatId.Value == ulong.MaxValue) return;
            int team = tm.CurrentTeam.Value;
            if (team != passTeam)
            {
                bool first = passTeam < 0;
                passTeam = team;
                if (first) return;   // el primer turno no hace falta pasarlo
                passAt = Time.unscaledTime;
                passText = Ratms.UI.Loc.F("¡PASA EL MANDO A {0}!", tm.TeamDisplayName(team).ToUpperInvariant());
                Sfx.Play(Sfx.Id.Whack, 0.35f, 0.2f);
            }
            float t = Time.unscaledTime - passAt;
            if (t > 2.6f || passText == null) return;
            PassPadShowing = true;
            if (Event.current.type != EventType.Repaint) return;
            float a = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((2.6f - t) / 0.35f);
            float pop = 1f + 0.12f * Mathf.Max(0f, 1f - t / 0.25f);
            float w = 900f * pop, h = 120f * pop;
            var r = new Rect((vw - w) * 0.5f, vh * 0.3f - h * 0.5f, w, h);
            var c = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            Box(r);
            Color tc = TeamTextColor(team); tc.a = a;
            GUI.color = tc;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 6f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 6f, r.width, 6f), Texture2D.whiteTexture);
            GUI.color = c;
            int fs = timeStyle.fontSize;
            var col = timeStyle.normal.textColor;
            timeStyle.fontSize = Mathf.RoundToInt(44f * pop);
            timeStyle.normal.textColor = new Color(0f, 0f, 0f, a * 0.8f);
            GUI.Label(new Rect(r.x + 3f, r.y + 3f, r.width, r.height), passText, timeStyle);
            timeStyle.normal.textColor = tc;
            GUI.Label(r, passText, timeStyle);
            timeStyle.fontSize = fs;
            timeStyle.normal.textColor = col;
        }

        private struct TeamInfo { public int hp, max, alive, total; }
        private readonly System.Collections.Generic.SortedDictionary<int, TeamInfo> teamInfo = new();
        // 0.95: copia en lista ordenada (recorrer el SortedDictionary en cada dibujo creaba basura)
        private readonly System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<int, TeamInfo>> teamRows = new();
        private float teamInfoAt = -1f;

        private void RefreshTeamInfo()
        {
            if (Time.unscaledTime - teamInfoAt < 0.25f) return;
            teamInfoAt = Time.unscaledTime;
            teamInfo.Clear();
            foreach (var m in NetworkPlayerMovement.All)   // 0.95: la lista de ratas, sin buscar en la escena
            {
                if (m == null || !m.IsSpawned || m.IsTestDummy || m.TeamIndex.Value < 0) continue;
                var h = m.GetComponent<NetworkHealth>();
                if (h == null) continue;
                teamInfo.TryGetValue(m.TeamIndex.Value, out var ti);
                ti.max += h.MaxHealth;
                ti.total++;
                if (!h.IsDead.Value) { ti.hp += Mathf.Max(0, h.CurrentHealth.Value); ti.alive++; }
                teamInfo[m.TeamIndex.Value] = ti;
            }
            teamRows.Clear();
            foreach (var kv in teamInfo) teamRows.Add(kv);
            teamNames.Clear();   // los nombres se rehacen como mucho 4 veces por segundo
        }

        /// <summary>Una barra por equipo: nombre, vida total que queda y ratas vivas.</summary>
        private void DrawTeamBars(NetworkTurnManager tm, float vw, float vh)
        {
            RefreshTeamInfo();
            if (teamInfo.Count < 2) return;   // práctica: no hace falta
            // 0.31: con más de 5 equipos (hasta 10) van en DOS columnas y barras
            // más cortas: una sola columna de 10 tapaba medio campo de batalla.
            bool twoCols = teamInfo.Count > 5;
            float rowH = twoCols ? 18f : 22f, barW = twoCols ? 150f : 260f, nameW = twoCols ? 130f : 150f;
            float colW = nameW + barW + 90f;
            int rows = twoCols ? (teamInfo.Count + 1) / 2 : teamInfo.Count;
            float totalW = twoCols ? colW * 2f + 20f : colW;
            // Abajo queda la línea de ayudas de controles (ControlHints): dejamos su hueco.
            float top = vh - 40f - rows * (rowH + 4f);
            float left = (vw - totalW) * 0.5f;
            Box(new Rect(left - 10f, top - 8f, totalW + 20f, rows * (rowH + 4f) + 12f));
            float x = left, y = top;
            int drawn = 0;

            var prevAlign = windStyle.alignment;
            var prevCol = windStyle.normal.textColor;
            int prevSize = windStyle.fontSize;
            windStyle.fontSize = twoCols ? 13 : 15;
            foreach (var kv in teamRows)
            {
                if (twoCols && drawn == rows) { x = left + colW + 20f; y = top; }
                drawn++;
                Color c = TeamColor(kv.Key);
                bool dead = kv.Value.alive == 0;
                bool turn = tm.CurrentTeam.Value == kv.Key;
                windStyle.alignment = TextAnchor.MiddleRight;
                windStyle.normal.textColor = dead ? new Color(0.6f, 0.6f, 0.6f, 0.7f) : TeamTextColor(kv.Key);
                Text(new Rect(x, y, nameW - 8f, rowH), TeamNameText(tm, kv.Key, turn), windStyle);

                var bar = new Rect(x + nameW, y + 4f, barW, rowH - 8f);
                GUI.DrawTexture(bar, barBackTex);
                float frac = kv.Value.max > 0 ? Mathf.Clamp01(kv.Value.hp / (float)kv.Value.max) : 0f;
                var pc = GUI.color;
                GUI.color = c;
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * frac, bar.height), barFillTex);
                GUI.color = new Color(1f, 1f, 1f, 0.3f);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * frac, 3f), barFillTex);
                GUI.color = pc;

                windStyle.alignment = TextAnchor.MiddleLeft;
                windStyle.normal.textColor = dead ? new Color(0.6f, 0.6f, 0.6f, 0.7f) : Color.white;
                Text(new Rect(x + nameW + barW + 8f, y, 90f, rowH), dead ? "KO" : TeamBarText(kv.Key, kv.Value.hp, kv.Value.alive), windStyle);
                y += rowH + 4f;
            }
            windStyle.alignment = prevAlign;
            windStyle.normal.textColor = prevCol;
            windStyle.fontSize = prevSize;
        }

        /// <summary>Reloj de partida y cuenta atrás hasta la muerte súbita.</summary>
        private void DrawMatchClock(NetworkTurnManager tm)
        {
            var prevAlign = windStyle.alignment;
            var prevCol = windStyle.normal.textColor;
            windStyle.alignment = TextAnchor.MiddleLeft;
            string text;
            if (tm.SuddenDeath.Value)
            {
                text = Ratms.UI.Loc.T("¡MUERTE SÚBITA!  El agua sube");
                windStyle.normal.textColor = Color.Lerp(warningColor, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
            }
            else
            {
                float t = tm.MatchTime.Value;
                float left = Mathf.Max(0f, tm.SuddenDeathAt.Value - t);
                // 0.95: el reloj se escribe una vez por segundo, no en cada dibujo
                var ckey = (Mathf.FloorToInt(t), tm.SuddenDeathAt.Value > 0f ? Mathf.FloorToInt(left) : -1, Ratms.UI.Loc.English);
                if (clockText == null || !ckey.Equals(clockKey))
                {
                    clockKey = ckey;
                    clockText = Ratms.UI.Loc.T("Partida") + " " + Clock(t);
                    if (tm.SuddenDeathAt.Value > 0f) clockText += "   ·   " + Ratms.UI.Loc.F("Muerte súbita en {0}", Clock(left));
                }
                text = clockText;
                if (tm.SuddenDeathAt.Value > 0f)
                {
                    windStyle.normal.textColor = left < 60f ? warningColor : new Color(1f, 1f, 1f, 0.75f);
                }
                else windStyle.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
            }
            Text(new Rect(12f, 8f, 520f, 24f), text, windStyle);
            windStyle.alignment = prevAlign;
            windStyle.normal.textColor = prevCol;
        }

        // 0.95 — TEXTOS GUARDADOS: el HUD se dibuja dos veces por fotograma y antes
        // montaba todos sus textos cada vez (basura constante en partida).
        private string whoText, weaponText, clockText;
        private (bool, ulong, bool, int, bool) whoKey;
        private (int, int, bool, bool, int) weaponKey;
        private (int, int, bool) clockKey;
        private readonly System.Collections.Generic.Dictionary<int, (int hp, int alive, string text)> teamTexts = new();
        private static readonly string[] nums = new string[256];
        private static string Num(int n) => n >= 0 && n < nums.Length ? nums[n] ??= n.ToString() : n.ToString();

        private readonly System.Collections.Generic.Dictionary<int, (bool turn, string text)> teamNames = new();
        /// <summary>0.95: "> Nombre" del equipo guardado (se vacía al refrescar los equipos).</summary>
        private string TeamNameText(NetworkTurnManager tm, int team, bool turn)
        {
            if (teamNames.TryGetValue(team, out var c) && c.turn == turn) return c.text;
            string s = (turn ? "> " : "") + tm.TeamDisplayName(team);
            teamNames[team] = (turn, s);
            return s;
        }

        private string TeamBarText(int team, int hp, int alive)
        {
            if (teamTexts.TryGetValue(team, out var c) && c.hp == hp && c.alive == alive) return c.text;
            string s = $"{hp}  ({alive})";
            teamTexts[team] = (hp, alive, s);
            return s;
        }

        private static float windFor = float.NaN;
        private static bool windEnglish;
        private static string windText;

        private static string Clock(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        // ==============================================================
        // AVISOS GRANDES
        // ==============================================================
        private string announceText;
        private Color announceColor;
        private float announceUntil;
        private GUIStyle announceStyle;

        private void OnEnable() => NetworkTurnManager.OnAnnouncement += Announce;
        private void OnDisable() => NetworkTurnManager.OnAnnouncement -= Announce;

        /// <summary>Último aviso mostrado (lo lee la prueba automática).</summary>
        public static string LastAnnouncement { get; private set; }

        private void Announce(string text, Color color)
        {
            // Llega en español (o empaquetado con datos): se traduce AQUÍ, en
            // cada PC, para que cada jugador lo lea en su idioma.
            text = Ratms.UI.Loc.Show(text);
            announceText = text;
            LastAnnouncement = text;
            announceColor = color;
            announceUntil = Time.unscaledTime + 3f;
            Sfx.Play(Sfx.Id.TurnStart, 0.8f, 0f);
        }

        private static Texture2D blindTex;

        /// <summary>Viñeta de "un solo ojo": centro despejado, bordes casi negros con tinte de sangre.</summary>
        private static Texture2D BlindTex()
        {
            if (blindTex != null) return blindTex;
            const int N = 128;
            blindTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // Óvalo algo desplazado: el ojo bueno es uno solo
                    float dx = (x - N * 0.52f) / (N * 0.5f), dy = (y - N * 0.5f) / (N * 0.5f);
                    float d = Mathf.Sqrt(dx * dx * 0.9f + dy * dy * 1.25f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.95f, d)) * 0.93f;
                    float red = Mathf.Clamp01(1f - Mathf.Abs(d - 0.6f) * 4f) * 0.35f;
                    px[y * N + x] = new Color32((byte)(20 + red * 160), 4, 4, (byte)(a * 255));
                }
            blindTex.SetPixels32(px);
            blindTex.Apply();
            return blindTex;
        }

        private void DrawAnnouncement(float vw, float vh)
        {
            if (string.IsNullOrEmpty(announceText) || Time.unscaledTime > announceUntil) return;
            if (announceStyle == null)
                announceStyle = new GUIStyle(GUI.skin.label) { font = timeStyle.font, alignment = TextAnchor.MiddleCenter, fontSize = 44, fontStyle = timeStyle.fontStyle };
            float left = announceUntil - Time.unscaledTime;
            float a = Mathf.Clamp01(left / 0.5f);
            var r = new Rect(0f, vh * 0.3f, vw, 120f);
            announceStyle.normal.textColor = new Color(0f, 0f, 0f, 0.8f * a);
            GUI.Label(new Rect(r.x + 3f, r.y + 3f, r.width, r.height), announceText, announceStyle);
            announceStyle.normal.textColor = new Color(announceColor.r, announceColor.g, announceColor.b, a);
            GUI.Label(r, announceText, announceStyle);
        }

        /// <summary>
        ///  Texto del viento: flechas hacia donde sopla. 1 flecha = flojo,
        ///  5 = huracán. "Viento: calma" si es 0.
        /// </summary>
        public static string WindText(float wind)
        {
            if (wind == windFor && windEnglish == Ratms.UI.Loc.English && windText != null) return windText;   // 0.95: mismo viento, mismo texto
            windFor = wind; windEnglish = Ratms.UI.Loc.English;
            return windText = MakeWindText(wind);
        }

        private static string MakeWindText(float wind)
        {
            float mag = Mathf.Abs(wind);
            if (mag < 0.05f) return Ratms.UI.Loc.T("Viento: calma");
            string wordWind = Ratms.UI.Loc.T("Viento");
            int arrows = Mathf.Clamp(Mathf.CeilToInt(mag * 5f), 1, 5);
            // ASCII a propósito: la fuente por defecto de IMGUI no garantiza
            // los caracteres de flecha Unicode en todas las plataformas.
            return wind < 0f
                ? $"{new string('<', arrows)}  {wordWind}  {new string(' ', arrows)}"
                : $"{new string(' ', arrows)}  {wordWind}  {new string('>', arrows)}";
        }

        private void EnsureStyles(float scale)
        {
            if (whoStyle != null && Mathf.Approximately(stylesForScale, scale)) return;
            stylesForScale = scale;

            OnDestroy();   // las de la escala anterior
            panelTex   = MakePanel();
            boxStyle   = new GUIStyle { border = new RectOffset(12, 12, 12, 12) };
            boxStyle.normal.background = panelTex;
            barBackTex = MakeTex(new Color(0f, 0f, 0f, 0.55f));
            barFillTex = MakeTex(Color.white);

            // 0.99.2: la misma letra de los menús (antes, la de por defecto de Unity)
            var font = Ratms.UI.TrenchGUI.Stencil;
            GUIStyle Make(int size) => new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter, fontSize = size, fontStyle = font != null ? FontStyle.Normal : FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            whoStyle = Make(21);
            timeStyle = Make(46);
            windStyle = Make(17);
            announceStyle = null;
            windStyle.normal.textColor = windColor;
        }

        private GUIStyle boxStyle;
        /// <summary>Chapa oscura con filo de latón, de esquinas redondas (no se deforman al estirar).</summary>
        private void Box(Rect r) { if (Event.current.type == EventType.Repaint) boxStyle.Draw(r, false, false, false, false); }

        /// <summary>Texto con sombra: se lee sobre cualquier fondo.</summary>
        private static void Text(Rect r, string text, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            var c = style.normal.textColor;
            style.normal.textColor = new Color(0.04f, 0.03f, 0.02f, c.a * 0.85f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            style.normal.textColor = c;
            GUI.Label(r, text, style);
        }

        private static Texture2D MakePanel()
        {
            const int N = 40; const float R = 9f;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - N * 0.5f) - N * 0.5f + R, qy = Mathf.Abs(y + 0.5f - N * 0.5f) - N * 0.5f + R;
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - R;
                    Color c = d > -2f ? new Color(0.05f, 0.04f, 0.03f, 0.9f) : d > -3.5f ? new Color(0.72f, 0.54f, 0.24f, 0.85f) : new Color(0.09f, 0.08f, 0.06f, 0.74f);
                    c.a *= Mathf.Clamp01(0.5f - d);
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return t;
        }

        private static Texture2D MakeTex(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private void OnDestroy()
        {
            if (panelTex != null) Destroy(panelTex);
            if (barBackTex != null) Destroy(barBackTex);
            if (barFillTex != null) Destroy(barFillTex);
        }
    }
}
