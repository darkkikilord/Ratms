using System;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.30 — OPCIONES → CONTROLES Y ACCESIBILIDAD.
    ///
    ///  · Cambiar las teclas de cada acción (dos por acción): clic en la
    ///    casilla y pulsa la tecla nueva (ESC cancela, RETROCESO la borra).
    ///    Si esa tecla ya la usaba otra acción, se le quita a la otra.
    ///  · Las 10 armas favoritas (ranuras 1-0) con ◀ ▶.
    ///  · Barra rápida de favoritas, colores para daltónicos y tamaño de los
    ///    textos.
    ///
    ///  Se abre encima de cualquier ventana de opciones (menú principal o
    ///  pausa) y se come los clics y teclas mientras está abierta.
    /// </summary>
    public class ControlsOverlay : MonoBehaviour
    {
        public static bool IsOpen => instance != null && instance.enabled;
        private static ControlsOverlay instance;

        private Controls.Act? waitAct;
        private int waitSlot;
        private string notice;
        private float noticeUntil;
        private Vector2 scroll;
        private static KeyCode[] allKeys;
        private int cancelFrame = -1;
        // 0.96: pestaña del mando, espera de botón y asistente de mandos genéricos
        private bool padTab;
        private bool waitPad;
        private int assignedFrame = -1;
        private int learnStep = -1;
        private float learnReadyAt;

        public static void Open()
        {
            if (instance == null)
            {
                instance = new GameObject("ControlesYAccesibilidad").AddComponent<ControlsOverlay>();
                DontDestroyOnLoad(instance.gameObject);
            }
            instance.enabled = true;
            instance.waitAct = null;
            instance.padTab = Pad.Active;   // 0.96: si se abre con el mando, empieza en su pestaña
            instance.learnStep = -1;
        }

        public static void Close()
        {
            if (instance != null) instance.enabled = false;
            PlayerPrefs.Save();
        }

        /// <summary>
        ///  Captura de tecla en Update (más fiable que los eventos de IMGUI
        ///  para MAYÚS, CTRL y los botones laterales del ratón).
        /// </summary>
        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: ControlsOverlay.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            Controls.BlockGameplayThisFrame();   // que al probar teclas no se mueva la rata
            if (learnStep >= 0) { LearnUpdate(); return; }
            if (waitAct != null && waitPad) { PadWaitUpdate(); return; }
            if (waitAct == null) return;
            if (allKeys == null)
            {
                var list = new System.Collections.Generic.List<KeyCode>();
                foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
                    if (k != KeyCode.None && k < KeyCode.JoystickButton0 && k != KeyCode.Mouse0 && k != KeyCode.Mouse1) list.Add(k);
                allKeys = list.ToArray();
            }
            foreach (var k in allKeys)
            {
                if (!Input.GetKeyDown(k)) continue;
                var a = waitAct.Value;
                waitAct = null;
                if (k == KeyCode.Escape) { cancelFrame = Time.frameCount; return; }   // cancelar (sin cerrar la ventana)
                if (k == KeyCode.Backspace || k == KeyCode.Delete) { Controls.SetKey(a, waitSlot, KeyCode.None); return; }
                var stolen = Controls.SetKey(a, waitSlot, k);
                if (stolen.HasValue)
                {
                    notice = Loc.F("{0} ya no tiene esa tecla", Loc.T(Controls.ActName(stolen.Value)));
                    noticeUntil = Time.unscaledTime + 3f;
                }
                Sfx.Play(Sfx.Id.Whack, 0.25f, 0.1f);
                return;
            }
        }

        /// <summary>0.96: esperando a que pulses un botón del mando para la acción elegida.</summary>
        private void PadWaitUpdate()
        {
            TrenchGUI.HoldNav();
            var a = waitAct.Value;
            if (Input.GetKeyDown(KeyCode.Escape)) { waitAct = null; cancelFrame = Time.frameCount; return; }
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)) { Controls.SetPadKey(a, waitSlot, Pad.Btn.None); waitAct = null; return; }
            var b = Pad.AnyDown();
            if (b == Pad.Btn.None) return;
            waitAct = null;
            assignedFrame = Time.frameCount;
            var stolen = Controls.SetPadKey(a, waitSlot, b);
            if (stolen.HasValue)
            {
                notice = Loc.F("{0} ya no tiene ese botón", Loc.T(Controls.ActName(stolen.Value)));
                noticeUntil = Time.unscaledTime + 3f;
            }
            Sfx.Play(Sfx.Id.Whack, 0.25f, 0.1f);
        }

        /// <summary>0.96: asistente de mandos genéricos (Stadia...): pide cada botón por orden.</summary>
        private void LearnUpdate()
        {
            TrenchGUI.HoldNav();
            if (Input.GetKeyDown(KeyCode.Escape)) { learnStep = -1; cancelFrame = Time.frameCount; return; }
            if (Input.GetKeyDown(KeyCode.Backspace)) { NextLearnStep(); return; }   // saltar este botón
            if (Time.unscaledTime < learnReadyAt) return;
            if (Pad.LearnPoll(Pad.LearnSteps[learnStep].b)) { Sfx.Play(Sfx.Id.Whack, 0.3f, 0.1f); NextLearnStep(); }
        }

        private void NextLearnStep()
        {
            learnStep++;
            if (learnStep >= Pad.LearnSteps.Length)
            {
                learnStep = -1;
                notice = Loc.T("¡Mando configurado!");
                noticeUntil = Time.unscaledTime + 3f;
                return;
            }
            learnReadyAt = Time.unscaledTime + 0.45f;   // que dé tiempo a soltar el stick
            Pad.LearnBegin();
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: ControlsOverlay.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            GUI.depth = -30;   // por encima de Opciones y de la pausa
            TrenchGUI.Begin();
            TrenchGUI.Dim(0.6f);
            var e = Event.current;
            bool esc = e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape || TrenchGUI.PadBack();

            float W = Mathf.Min(1180f, TrenchGUI.VW - 20f), H = Mathf.Min(900f, TrenchGUI.VH - 20f);
            var r = new Rect((TrenchGUI.VW - W) * 0.5f, (TrenchGUI.VH - H) * 0.5f, W, H);
            TrenchGUI.Panel(r);
            TrenchGUI.Title(new Rect(r.x, r.y + 14f, r.width, 50f), "CONTROLES Y ACCESIBILIDAD");

            float colW = (W - 120f) * 0.5f;
            float lx = r.x + 40f, rx = lx + colW + 40f, top = r.y + 76f;

            // 0.96: pestañas Teclado / Mando
            {
                int tab = TrenchGUI.Choice(new Rect(lx, top - 8f, colW, 36f), "", new[] { "Teclado", "Mando" }, padTab ? 1 : 0, 0f);
                if ((tab == 1) != padTab) { padTab = tab == 1; waitAct = null; }
            }
            if (learnStep >= 0) { DrawLearn(r); TrenchGUI.End(); return; }

            // ---------------- Teclas (o botones del mando) ----------------
            float y = top + 34f;
            const float keyW = 120f;
            // 0.96: con las acciones del mando ya no caben a 32 px: las filas se ajustan al hueco
            int rowsN = 0; foreach (var (_, acts0) in Controls.Sections) foreach (var a0 in acts0) if (!(padTab && a0 == Controls.Act.Chat)) rowsN++;
            float room = (r.yMax - 84f) - (y + 22f) - Controls.Sections.Length * 30f - 30f;
            float rowH = Mathf.Clamp(room / Mathf.Max(1, rowsN), 22f, 32f);
            TrenchGUI.Small(new Rect(lx + colW - keyW * 2f - 8f, y, keyW, 24f), padTab ? "Botón" : "Tecla");
            TrenchGUI.Small(new Rect(lx + colW - keyW, y, keyW, 24f), padTab ? "Otro botón" : "Otra tecla");
            y += 22f;
            foreach (var (title, acts) in Controls.Sections)
            {
                var c0 = GUI.color; GUI.color = new Color(1f, 0.85f, 0.45f);
                TrenchGUI.Small(new Rect(lx, y, colW, 26f), title);
                GUI.color = c0;
                y += 26f;
                foreach (var a in acts)
                {
                    if (padTab && a == Controls.Act.Chat) continue;   // escribir en el chat es cosa del teclado
                    TrenchGUI.Small(new Rect(lx + 12f, y + 2f, colW - keyW * 2f - 20f, 28f), Controls.ActName(a));
                    for (int s = 0; s < 2; s++)
                    {
                        var kr = new Rect(lx + colW - keyW * (2 - s) - (s == 0 ? 8f : 0f), y, keyW - 6f, rowH - 4f);
                        bool waiting = waitAct == a && waitSlot == s;
                        string label = waiting ? "..." : padTab ? Pad.Name(Controls.PadKey(a, s)) : Controls.KeyName(Controls.Key(a, s));
                        if (KeyButton(kr, label, waiting, (padTab ? "pad" : "key") + a + s) && Time.frameCount != assignedFrame)
                        { waitAct = a; waitSlot = s; waitPad = padTab; }
                    }
                    y += rowH;
                }
                y += 4f;
            }
            if (waitAct != null)
                TrenchGUI.Small(new Rect(lx, y + 4f, colW, 28f), waitPad ? "Pulsa el botón nuevo en el mando (ESC cancela, RETROCESO lo quita)" : "Pulsa la tecla nueva (ESC cancela, RETROCESO la quita)");
            else if (Time.unscaledTime < noticeUntil && notice != null)
            {
                var c0 = GUI.color; GUI.color = new Color(1f, 0.7f, 0.4f);
                TrenchGUI.Small(new Rect(lx, y + 4f, colW, 28f), notice);
                GUI.color = c0;
            }

            // ---------------- Favoritas ----------------
            y = top + 34f;
            if (padTab) { DrawPadColumn(rx, y, colW); goto Accessib; }
            {
                var c0 = GUI.color; GUI.color = new Color(1f, 0.85f, 0.45f);
                TrenchGUI.Small(new Rect(rx, y, colW, 26f), "Armas favoritas (teclas 1-0)");
                GUI.color = new Color(1f, 1f, 1f, 0.6f);
                TrenchGUI.Small(new Rect(rx, y + 24f, colW, 26f), "También en el arsenal: ratón encima + número");
                GUI.color = c0;
            }
            y += 54f;
            for (int i = 0; i < Controls.Slots; i++)
            {
                int fav = Controls.Fav(i);
                string name = fav < -1 ? "—" : fav == -1 ? Loc.T("Guardar arma") : Ratms.Networking.WeaponsMenuUI.ShortName((Ratms.Networking.WeaponsMenuUI.WeaponId)fav);
                int step = TrenchGUI.Stepper(new Rect(rx, y, colW, 34f), Controls.KeyName(Controls.Key(Controls.Act.Slot1 + i, 0)), name, 110f);
                if (step != 0) Controls.SetFav(i, NextWeapon(fav, step));
                y += 36f;
            }
            y += 6f;
            Accessib:
            if (padTab) y = top + 34f + 250f;

            // ---------------- Accesibilidad ----------------
            {
                var c0 = GUI.color; GUI.color = new Color(1f, 0.85f, 0.45f);
                TrenchGUI.Small(new Rect(rx, y, colW, 26f), "Accesibilidad");
                GUI.color = c0;
            }
            y += 30f;
            const float tw = 330f;
            Ratms.Networking.WeaponsMenuUI.QuickBarEnabled = TrenchGUI.Toggle(new Rect(rx, y, colW, 38f), "Barra de armas favoritas", Ratms.Networking.WeaponsMenuUI.QuickBarEnabled, tw); y += 44f;
            bool cb = TrenchGUI.Toggle(new Rect(rx, y, colW, 38f), "Colores para daltónicos", Accessibility.ColorBlind, tw);
            if (cb != Accessibility.ColorBlind) Accessibility.ColorBlind = cb;
            y += 44f;
            int st = TrenchGUI.Stepper(new Rect(rx, y, colW, 38f), "Tamaño de los textos", Mathf.RoundToInt(Accessibility.UiScale * 100f) + " %", tw);
            if (st != 0) Accessibility.UiScale = Mathf.Clamp(Accessibility.UiScale + st * 0.1f, 0.8f, 1.3f);
            y += 44f;
            bool hold = TrenchGUI.Toggle(new Rect(rx, y, colW, 38f), "Cargar sin mantener", Accessibility.TapToCharge, tw);
            if (hold != Accessibility.TapToCharge) Accessibility.TapToCharge = hold;
            y += 44f;
            // 0.96: modo tele (todo más grande para jugar desde el sofá)
            bool tvm = TrenchGUI.Toggle(new Rect(rx, y, colW, 38f), "Modo tele (todo más grande)", Accessibility.TvMode, tw);
            if (tvm != Accessibility.TvMode) Accessibility.TvMode = tvm;

            // ---------------- Botones ----------------
            if (TrenchGUI.Button(new Rect(r.x + 40f, r.yMax - 70f, 300f, 52f), "Restablecer todo"))
            {
                Controls.ResetAll();
                notice = Loc.T("Teclas y favoritas como al principio");
                noticeUntil = Time.unscaledTime + 3f;
            }
            if (TrenchGUI.Button(new Rect(r.xMax - 340f, r.yMax - 70f, 300f, 52f), "Volver", big: true) || (esc && waitAct == null && Time.frameCount != cancelFrame))
                Close();

            // Que la ventana de debajo no reciba nada mientras esta está abierta
            if (e.type == EventType.KeyDown || e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.ScrollWheel)
                e.Use();
            TrenchGUI.End();
        }

        /// <summary>0.96: columna del mando: cuál hay conectado, vibración y asistente para mandos genéricos.</summary>
        private void DrawPadColumn(float rx, float y, float colW)
        {
            var c0 = GUI.color; GUI.color = new Color(1f, 0.85f, 0.45f);
            TrenchGUI.Small(new Rect(rx, y, colW, 26f), "Mando");
            GUI.color = c0;
            y += 30f;
            var g = UnityEngine.InputSystem.Gamepad.current;
            var j = Pad.GenericJoystick;
            string what = g != null ? Loc.F("Conectado: {0}", g.displayName)
                        : j != null ? Loc.F("Conectado: {0} (mando genérico{1})", j.displayName, Pad.GenericConfigured ? "" : Loc.T(", sin configurar"))
                        : Loc.T("No hay ningún mando conectado");
            TrenchGUI.Small(new Rect(rx + 12f, y, colW - 12f, 28f), what);
            y += 36f;
            Pad.RumbleOn = TrenchGUI.Toggle(new Rect(rx, y, colW, 38f), "Vibración", Pad.RumbleOn, 330f);
            y += 48f;
            GUI.enabled = j != null;
            if (TrenchGUI.Button(new Rect(rx, y, colW, 46f), "Configurar mando genérico (Stadia…)")) { learnStep = -1; NextLearnStep(); }
            GUI.enabled = true;
            y += 52f;
            TrenchGUI.Small(new Rect(rx + 12f, y, colW - 12f, 56f), "Los mandos de PlayStation y Xbox van solos. Los demás (Stadia, mandos chinos...) se configuran una vez aquí.");
        }

        private void DrawLearn(Rect r)
        {
            var box = new Rect(r.x + 120f, r.y + r.height * 0.3f, r.width - 240f, 220f);
            TrenchGUI.Panel(box);
            var step = Pad.LearnSteps[Mathf.Clamp(learnStep, 0, Pad.LearnSteps.Length - 1)];
            TrenchGUI.Title(new Rect(box.x, box.y + 20f, box.width, 50f), Loc.F("Botón {0} de {1}", learnStep + 1, Pad.LearnSteps.Length));
            TrenchGUI.Label(new Rect(box.x + 30f, box.y + 90f, box.width - 60f, 40f), step.ask);
            TrenchGUI.Small(new Rect(box.x + 30f, box.y + 150f, box.width - 60f, 30f), "ESC: salir  ·  RETROCESO: saltar este botón");
        }

        private static bool KeyButton(Rect r, string label, bool waiting, string navKey = null)
        {
            bool focused = false, navHit = navKey != null && TrenchGUI.NavItem(r, navKey, out focused);
            if (Event.current.type == EventType.Repaint)
            {
                var c = GUI.color;
                bool hover = r.Contains(Event.current.mousePosition) && !Pad.Active || focused;
                GUI.color = waiting ? new Color(0.9f, 0.7f, 0.25f) : hover ? new Color(0.45f, 0.38f, 0.25f) : new Color(0.2f, 0.17f, 0.12f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 3f, r.width, 3f), Texture2D.whiteTexture);
                GUI.color = c;
            }
            var st = TrenchGUI.SmallStyle;
            var al = st.alignment;
            int fs = st.fontSize; bool ww = st.wordWrap;
            st.alignment = TextAnchor.MiddleCenter;
            st.wordWrap = false;
            // 0.96: los nombres largos ("Stick izq. ←") se encogen para caber en la casilla
            if (fs > 0) { float w = st.CalcSize(new GUIContent(label)).x; if (w > r.width - 6f) st.fontSize = Mathf.Max(9, Mathf.FloorToInt(fs * (r.width - 6f) / w)); }
            GUI.Label(r, label, st);
            st.alignment = al; st.fontSize = fs; st.wordWrap = ww;
            return GUI.Button(r, GUIContent.none, GUIStyle.none) || navHit;
        }

        /// <summary>Arma siguiente/anterior para una ranura (vacía → guardar arma → 0..48 → vacía).</summary>
        private static int NextWeapon(int cur, int step)
        {
            int n = Ratms.Networking.WeaponsMenuUI.Count;
            int i = cur + 2;                    // -2 → 0, -1 → 1, 0 → 2 ...
            i = ((i + step) % (n + 2) + n + 2) % (n + 2);
            return i - 2;
        }
    }

    /// <summary>
    ///  0.30 — opciones de ACCESIBILIDAD (PlayerPrefs), leídas por el resto del juego.
    /// </summary>
    public static class Accessibility
    {
        private static int cb = -1;
        /// <summary>Paleta de equipos que se distingue con daltonismo (naranja, azul, amarillo, morado).</summary>
        public static bool ColorBlind
        {
            get { if (cb < 0) cb = PlayerPrefs.GetInt("opt_colorblind", 0); return cb == 1; }
            set { cb = value ? 1 : 0; PlayerPrefs.SetInt("opt_colorblind", cb); }
        }

        private static float ui = -1f;
        /// <summary>Multiplica el tamaño de todos los menús y paneles (TrenchGUI).</summary>
        public static float UiScale
        {
            get { if (ui < 0f) ui = PlayerPrefs.GetFloat("opt_uiscale", 1f); return ui; }
            set { ui = value; PlayerPrefs.SetFloat("opt_uiscale", value); }
        }

        private static int tv = -1;
        /// <summary>0.96 — MODO TELE: menús y marcador más grandes, para jugar desde el sofá.</summary>
        public static bool TvMode
        {
            get { if (tv < 0) tv = PlayerPrefs.GetInt("opt_tv", 0); return tv == 1; }
            set { tv = value ? 1 : 0; PlayerPrefs.SetInt("opt_tv", tv); }
        }
        /// <summary>Lo que crecen el marcador, las ayudas y los nombres en modo tele.</summary>
        public static float HudScale => TvMode ? 1.3f : 1f;

        private static int tap = -1;
        /// <summary>Armas de carga: pulsar una vez empieza a cargar y otra vez dispara (sin mantener).</summary>
        public static bool TapToCharge
        {
            get { if (tap < 0) tap = PlayerPrefs.GetInt("opt_tapcharge", 0); return tap == 1; }
            set { tap = value ? 1 : 0; PlayerPrefs.SetInt("opt_tapcharge", tap); }
        }
    }
}
