using System;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  ESTILO COMÚN de los menús hechos con IMGUI (Jugar, Pausa, Controles, Victoria...).
    ///  0.99.8: rehecho como «PRIMERA LÍNEA» (ver <see cref="Flat"/>): paneles crema lisos,
    ///  rojo para lo elegido, tinta para lo secundario e interruptores.
    ///   · TODO texto que pasa por aquí se TRADUCE solo (<see cref="Loc.T"/>): los menús
    ///     escriben en español y salen en el idioma elegido.
    ///   · Lleva el foco del mando (<see cref="NavItem"/>).
    ///
    ///  Uso: dentro de OnGUI → <c>TrenchGUI.Begin(ancho, alto)</c> (escala a 1080p; con las
    ///  medidas de la ventana, se encoge lo justo para que quepa), dibujar con
    ///  Panel/Title/Button/Choice/Toggle/Slider y <c>End()</c>.
    ///  Sobre fondos oscuros, poner <see cref="OnDark"/> a true después de Begin.
    /// </summary>
    public static class TrenchGUI
    {
        public static float Scale { get; private set; } = 1f;
        public static float VW => Screen.width / Scale;
        public static float VH => Screen.height / Scale;

        /// <summary>Alineación, tamaño y color de los textos (quien los cambie, que los deje como estaban).</summary>
        public static GUIStyle TitleStyle, LabelStyle, SmallStyle, FieldStyle;
        /// <summary>Letras claras: para escribir encima de algo oscuro. Begin() lo apaga.</summary>
        public static bool OnDark;
        private static Matrix4x4 saved;

        public static readonly Color Gold = new Color(0.98f, 0.80f, 0.36f);
        public static readonly Color Paper = new Color(0.94f, 0.90f, 0.80f);
        public static readonly Color Blood = new Color(0.85f, 0.22f, 0.18f);
        // ------------------------------------------------------------------
        //  FUENTES (las comparte el menú principal de uGUI vía MenuDressing)
        // ------------------------------------------------------------------
        private static Font stencil, typewriter;
        private static bool fontsLoaded;

        /// <summary>Fuente militar de plantilla (títulos, botones). Puede ser null.</summary>
        public static Font Stencil { get { LoadFonts(); return stencil; } }
        /// <summary>Fuente de máquina de escribir (textos). Puede ser null.</summary>
        public static Font Typewriter { get { LoadFonts(); return typewriter; } }

        private static void LoadFonts()
        {
            if (fontsLoaded) return;
            fontsLoaded = true;
            stencil = Resources.Load<Font>("Fonts/BlackOpsOne-Regular");
            typewriter = Resources.Load<Font>("Fonts/SpecialElite-Regular");
        }

        /// <summary>
        ///  Empieza a dibujar en unidades de 1080p. Con <paramref name="needW"/> y
        ///  <paramref name="needH"/> (lo que mide la ventana) la escala baja lo justo para que
        ///  quepa entera, también con la letra grande o el modo tele.
        /// </summary>
        public static void Begin(float needW = 0f, float needH = 0f)
        {
            // 0.22: también por ancho, para ventanas estrechas (4:3, 5:4...)
            // donde los paneles anchos (victoria, opciones) se salían por los lados.
            Scale = Mathf.Max(0.5f, Mathf.Min(Screen.height / 1080f, Screen.width / 1440f));
            // 0.30 accesibilidad: "Tamaño de los textos" (80 %-130 %)
            Scale *= Mathf.Max(Accessibility.UiScale, Accessibility.TvMode ? 1.3f : 0f);   // 0.96: modo tele
            if (needW > 0f) Scale = Mathf.Min(Scale, Screen.width / needW);
            if (needH > 0f) Scale = Mathf.Min(Scale, Screen.height / needH);
            Flat.S = Scale;
            OnDark = false;
            Ensure();
            saved = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Scale, Scale, 1f));
        }

        public static void End() => GUI.matrix = saved;

        // ------------------------------------------------------------------
        //  PIEZAS
        // ------------------------------------------------------------------

        /// <summary>Panel crema liso con una sombra debajo.</summary>
        public static void Panel(Rect r)
        {
            Flat.Fill(new Rect(r.x + 8f, r.y + 10f, r.width, r.height), new Color(0.05f, 0.04f, 0.08f, 0.35f));
            Flat.Fill(r, Flat.Cream);
        }

        /// <summary>Oscurece todo lo de detrás (para menús encima de la partida).</summary>
        public static void Dim(float alpha = 0.55f)
        {
            // 0.96: lo de detrás deja de poder elegirse con el mando (la ventana de encima manda)
            if (Event.current.type == EventType.Repaint) { NavTick(); navNow.Clear(); }
            Flat.Fill(new Rect(0f, 0f, VW, VH), new Color(0.05f, 0.04f, 0.08f, alpha));
        }

        private static Color TextColor(GUIStyle st)
        {
            var c = st.normal.textColor;
            return OnDark && c == (Color)Flat.Ink ? Color.white : c;
        }

        /// <summary>"OPCIONES" → "Opciones" (las claves de traducción antiguas van en mayúsculas).</summary>
        private static string Sentence(string t)
        {
            bool letter = false;
            foreach (char ch in t) { if (char.IsLower(ch)) return t; if (char.IsLetter(ch)) letter = true; }
            if (!letter || t.Length < 5) return t;   // siglas y teclas se quedan como están
            var sb = new System.Text.StringBuilder(t.Length);
            bool first = true;
            foreach (char ch in t) { sb.Append(first ? ch : char.ToLowerInvariant(ch)); if (char.IsLetter(ch)) first = false; }
            return sb.ToString();
        }

        /// <summary>Título gordo, a la izquierda (salvo que TitleStyle diga otra cosa).</summary>
        public static void Title(Rect r, string text)
        {
            bool left = TitleStyle.alignment == TextAnchor.MiddleLeft;
            Flat.Txt(new Rect(r.x + 40f, r.y, r.width - 80f, r.height), Sentence(Loc.T(text)), Flat.Heavy, TitleStyle.fontSize, TextColor(TitleStyle), left ? TextAnchor.MiddleLeft : TitleStyle.alignment);
        }

        public static void Label(Rect r, string text)
        {
            if (LabelStyle.wordWrap) Flat.Para(r, text, LabelStyle.fontSize, TextColor(LabelStyle), LabelStyle.alignment);
            else Flat.Txt(r, text, Flat.Body, LabelStyle.fontSize, TextColor(LabelStyle), LabelStyle.alignment);
        }
        public static void Label(Rect r, string text, Color col) => Flat.Txt(r, text, Flat.Body, LabelStyle.fontSize, col, LabelStyle.alignment);

        /// <summary>Texto pequeño, en varias líneas si hace falta.</summary>
        public static void Small(Rect r, string text) => Flat.Para(r, text, SmallStyle.fontSize, TextColor(SmallStyle), SmallStyle.alignment);
        public static void Small(Rect r, string text, Color col) => Flat.Para(r, text, SmallStyle.fontSize, col, SmallStyle.alignment);

        /// <summary>Encabezado de un apartado.</summary>
        public static void Heading(Rect r, string text) => Flat.Txt(r, Sentence(Loc.T(text)), Flat.Heavy, 32, OnDark ? Color.white : (Color)Flat.Ink, TextAnchor.MiddleLeft);

        /// <summary>
        ///  Botón liso. <paramref name="selected"/> o <paramref name="big"/> = rojo (elegido, o lo principal);
        ///  <paramref name="dark"/> = tinta (volver, salir); con <paramref name="check"/>, interruptor a la derecha.
        /// </summary>
        public static bool Button(Rect r, string text, bool selected = false, bool big = false, bool? check = null, bool dark = false)
        {
            text = Sentence(Loc.T(text));
            var e = Event.current;
            string key = text + "@" + (int)r.x + "," + (int)r.y;
            bool focused = NavFocused(key, r, false);
            bool hover = GUI.enabled && (r.Contains(e.mousePosition) && !Pad.Active || focused);
            if (e.type == EventType.Repaint)
            {
                if (hover)
                {
                    // 0.51: "tic" al llegar a un botón nuevo
                    if (key != hoverKey || Time.unscaledTime - hoverSeen > 0.2f) Sfx.Play(Sfx.Id.Hover, 0.45f, 0.05f);
                    hoverKey = key; hoverSeen = Time.unscaledTime;
                }
                bool red = !check.HasValue && (selected || big), ink = !red && dark;
                Color back = red ? hover ? Flat.RedHi : Flat.Red : ink ? hover ? Flat.InkHi : Flat.Ink : hover ? Flat.SandHi : Flat.Sand;
                Color letters = red || ink ? Flat.White : Flat.Ink;
                if (!GUI.enabled) { back = Flat.SandLo; letters = Flat.Soft; }
                Flat.Fill(r, back);
                // 0.51: destello al pulsar
                float ft = Time.unscaledTime - flashAt;
                if (key == flashKey && ft < 0.25f) Flat.Fill(r, new Color(1f, 1f, 1f, 0.6f * (1f - ft / 0.25f)));
                if (hover && !red && !ink) Flat.Frame(r, Flat.Ink, 3f);
                int size = Mathf.RoundToInt(Mathf.Min(big ? 34f : 28f, r.height * 0.66f));
                if (check.HasValue)
                {
                    float sh = Mathf.Min(30f, r.height - 12f), sw = sh * 1.8f;
                    Flat.Switch(new Rect(r.xMax - sw - 10f, r.center.y - sh * 0.5f, sw, sh), check.Value, hover);
                    Flat.Txt(new Rect(r.x + 12f, r.y, r.width - sw - 30f, r.height), text, Flat.Body, size, letters, TextAnchor.MiddleLeft);
                }
                else Flat.Txt(new Rect(r.x + 10f, r.y, r.width - 20f, r.height), text, Flat.Body, size, letters, TextAnchor.MiddleCenter);
                if (focused) FocusFrame(r);
            }
            bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (!clicked && focused && GUI.enabled && NavConfirm()) clicked = true;   // 0.96: ✕ / A con el foco del mando
            if (clicked)
            {
                Sfx.Play(Sfx.Id.Whack, 0.25f, 0.15f);
                Sfx.Play(Sfx.Id.Click, 0.35f, 0.1f);
                flashKey = key; flashAt = Time.unscaledTime;
            }
            return clicked;
        }
        private static string hoverKey, flashKey;
        private static float hoverSeen = -10f, flashAt = -10f;

        /// <summary>Marco que late alrededor de lo que tiene el foco del mando.</summary>
        private static void FocusFrame(Rect r)
            => Flat.Frame(new Rect(r.x - 6f, r.y - 6f, r.width + 12f, r.height + 12f), Color.Lerp(Flat.Ink, Flat.Yellow, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f)), 4f);

        /// <summary>Fila "Etiqueta: [a] [b] [c]" con la opción elegida en rojo. Devuelve la nueva elección.</summary>
        public static int Choice(Rect r, string label, string[] options, int current, float labelWidth = 230f)
        {
            Label(new Rect(r.x, r.y, labelWidth - 8f, r.height), label);
            const float g = 6f;
            float bx = r.x + labelWidth, bw = (r.width - labelWidth - g * (options.Length - 1)) / options.Length;
            int result = current;
            for (int i = 0; i < options.Length; i++)
                if (Button(new Rect(bx + i * (bw + g), r.y, bw, r.height), options[i], i == current))
                    result = i;
            return result;
        }

        /// <summary>Selector "Etiqueta:  ◀  valor  ▶". Devuelve -1, 0 o +1 según la flecha pulsada.</summary>
        public static int Stepper(Rect r, string label, string value, float labelWidth = 230f)
        {
            Label(new Rect(r.x, r.y, labelWidth - 8f, r.height), label);
            float bx = r.x + labelWidth, bw = r.width - labelWidth, aw = Mathf.Min(64f, r.height * 1.3f);
            int result = 0;
            string key = (int)r.x + "," + (int)r.y;
            Flat.Frame(new Rect(bx, r.y, bw, r.height), Flat.Sand, 2f);
            if (Flat.ArrowButton(new Rect(bx, r.y, aw, r.height), -1, "◀@" + key)) result = -1;
            if (Flat.ArrowButton(new Rect(bx + bw - aw, r.y, aw, r.height), 1, "▶@" + key)) result = 1;
            Flat.Txt(new Rect(bx + aw + 8f, r.y, bw - aw * 2f - 16f, r.height), value, Flat.Body, Mathf.RoundToInt(Mathf.Min(28f, r.height * 0.66f)), TextColor(LabelStyle), TextAnchor.MiddleCenter);
            return result;
        }

        /// <summary>Interruptor: el texto a la izquierda y el botón a la derecha del todo, con una raya debajo.</summary>
        public static bool Toggle(Rect r, string label, bool value, float labelWidth = 300f)
        {
            bool ok = Flat.Hit(r, "sw:" + label + "@" + (int)r.x + "," + (int)r.y, out bool hot);
            float sh = Mathf.Min(44f, r.height - 10f), sw = sh * 1.95f;
            Flat.Fill(new Rect(r.x, r.yMax - 1f, r.width, 2f), Flat.Sand);
            Label(new Rect(r.x, r.y, r.width - sw - 16f, r.height), label);
            var box = new Rect(r.xMax - sw, r.center.y - sh * 0.5f, sw, sh);
            Flat.Switch(box, value, hot);
            Flat.Focus(box);
            return ok ? !value : value;
        }

        /// <summary>0.84: interruptor compacto dentro de su propia casilla.</summary>
        public static bool Check(Rect r, string label, bool value)
            => Button(r, label, check: value) ? !value : value;

        /// <summary>Barra deslizante 0..1 con porcentaje.</summary>
        public static float Slider(Rect r, string label, float value, float labelWidth = 230f)
        {
            Label(new Rect(r.x, r.y, labelWidth - 8f, r.height), label);
            var bar = new Rect(r.x + labelWidth, r.y + r.height * 0.5f - 8f, r.width - labelWidth - 90f, 16f);
            float v = Mathf.Clamp01(value);
            Flat.Fill(bar, Flat.SandLo);
            Flat.Fill(new Rect(bar.x, bar.y, bar.width * v, bar.height), Flat.Red);
            Flat.Fill(new Rect(bar.x + bar.width * v - 8f, bar.y - 14f, 16f, 44f), Flat.Ink);
            float nv = GUI.HorizontalSlider(new Rect(bar.x, bar.y - 14f, bar.width, 44f), value, 0f, 1f, GUIStyle.none, GUIStyle.none);
            // 0.96: con el foco del mando, izquierda/derecha mueven la barra
            if (NavFocused("slider:" + label + "@" + (int)r.x + "," + (int)r.y, bar, true))
            {
                if (Event.current.type == EventType.Repaint) FocusFrame(new Rect(bar.x - 6f, bar.y - 14f, bar.width + 12f, 44f));
                int step = NavSlide();
                if (step != 0) { nv = Mathf.Clamp01(Mathf.Round((nv + step * 0.05f) * 20f) / 20f); GUI.changed = true; }
            }
            Flat.Txt(new Rect(bar.xMax + 10f, r.y, 80f, r.height), $"{Mathf.RoundToInt(nv * 100f)}%", Flat.Body, LabelStyle.fontSize, TextColor(LabelStyle), TextAnchor.MiddleRight);
            return nv;
        }

        // ------------------------------------------------------------------
        //  0.96 — MENÚS CON MANDO: foco que se mueve con la cruceta o el stick.
        //  Cada botón que se dibuja se apunta (en coordenadas de pantalla); al
        //  empezar el fotograma siguiente, el foco salta al más cercano en la
        //  dirección pulsada. ✕ / A pulsa el botón con el foco. Solo con el mando
        //  (con teclado y ratón todo sigue como siempre).
        // ------------------------------------------------------------------
        private static readonly System.Collections.Generic.List<(string key, Rect rect, bool slider)> navNow = new(), navPrev = new();
        private static int navFrame = -1, navConfirmFrame = -1, navBackFrame = -1, navSlideFrame = -1;
        private static string focusKey;
        private static int navSlideValue;

        /// <summary>Para las pruebas: la clave del botón con el foco.</summary>
        public static string FocusKey => focusKey;
        /// <summary>Para las pruebas: cuántos botones se pueden elegir ahora.</summary>
        public static int NavCount => Time.frameCount - navFrame <= 2 ? navPrev.Count : 0;

        private static void NavTick()
        {
            if (navFrame == Time.frameCount) return;
            navFrame = Time.frameCount;
            navPrev.Clear(); navPrev.AddRange(navNow); navNow.Clear();
            navSlideValue = 0;
            if (!Pad.Active || navPrev.Count == 0 || NavHeld) return;

            int cur = navPrev.FindIndex(n => n.key == focusKey);
            if (cur < 0) { focusKey = navPrev[0].key; return; }

            Vector2 dir = Vector2.zero;
            if (Controls.Down(Controls.Act.MenuUp)) dir = Vector2.down;        // pantalla: Y hacia abajo
            else if (Controls.Down(Controls.Act.MenuDown)) dir = Vector2.up;
            else if (Controls.Down(Controls.Act.MenuLeft)) dir = Vector2.left;
            else if (Controls.Down(Controls.Act.MenuRight)) dir = Vector2.right;
            if (dir == Vector2.zero) return;
            if (navPrev[cur].slider && dir.y == 0f) { navSlideValue = dir.x > 0f ? 1 : -1; return; }

            Vector2 from = navPrev[cur].rect.center;
            float best = float.MaxValue; int pick = -1;
            for (int i = 0; i < navPrev.Count; i++)
            {
                if (i == cur) continue;
                var rc = navPrev[i].rect;
                // punto del otro botón más cercano a mí (para filas de botones de distinto ancho)
                Vector2 to = new Vector2(Mathf.Clamp(from.x, rc.xMin, rc.xMax), Mathf.Clamp(from.y, rc.yMin, rc.yMax));
                if (dir.x == 0f) to.x = Mathf.Clamp(from.x, rc.xMin, rc.xMax); else to.y = Mathf.Clamp(from.y, rc.yMin, rc.yMax);
                Vector2 d = rc.center - from;
                float along = Vector2.Dot(d, dir);
                if (along <= 4f) continue;
                Vector2 dd = to - from;
                float a = Vector2.Dot(dd, dir), perp = Mathf.Abs(dir.x == 0f ? dd.x : dd.y);
                float score = Mathf.Max(0f, a) + perp * 2.5f + along * 0.15f;
                if (score < best) { best = score; pick = i; }
            }
            if (pick >= 0) { focusKey = navPrev[pick].key; Sfx.Play(Sfx.Id.Hover, 0.45f, 0.05f); }
        }

        /// <summary>¿Tiene el foco del mando este control? (y lo apunta para el fotograma siguiente)</summary>
        private static bool NavFocused(string key, Rect r, bool slider)
        {
            if (!Pad.Active) return false;
            NavTick();
            if (Event.current.type == EventType.Repaint && GUI.enabled)
                navNow.Add((key, GUIUtility.GUIToScreenRect(r), slider));
            return key == focusKey;
        }

        /// <summary>✕ / A pulsado este fotograma (vale una sola vez por fotograma).</summary>
        /// <summary>0.96: mientras se espera a que pulses un botón del mando para asignarlo, el foco no se mueve ni pulsa.</summary>
        public static void HoldNav() => navHoldFrame = Time.frameCount + 1;
        private static int navHoldFrame = -1;
        private static bool NavHeld => Time.frameCount <= navHoldFrame;

        /// <summary>
        ///  0.96: un control propio (no un <see cref="Button"/>) que también se puede elegir con el
        ///  foco del mando. Devuelve true si se ha pulsado con ✕ / A; <paramref name="focused"/> dice si tiene el foco.
        /// </summary>
        public static bool NavItem(Rect r, string key, out bool focused)
        {
            focused = NavFocused(key, r, false);
            return focused && NavConfirm();
        }

        private static bool NavConfirm()
        {
            if (NavHeld) return false;
            if (navConfirmFrame == Time.frameCount || !Controls.Down(Controls.Act.MenuOk) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) return false;
            navConfirmFrame = Time.frameCount;
            return true;
        }

        private static int NavSlide()
        {
            if (navSlideFrame == Time.frameCount) return 0;
            if (navSlideValue == 0) return 0;
            navSlideFrame = Time.frameCount;
            return navSlideValue;
        }

        /// <summary>
        ///  0.96: "atrás" con el mando (○ / B), para cerrar ventanas: true una sola vez
        ///  por pulsación aunque lo pregunten varias ventanas o varios eventos de GUI.
        /// </summary>
        public static bool PadBack()
        {
            if (navBackFrame == Time.frameCount) return false;
            if (!(Pad.Down(Controls.PadKey(Controls.Act.Back, 0)) || Pad.Down(Controls.PadKey(Controls.Act.Back, 1)))) return false;
            navBackFrame = Time.frameCount;
            return true;
        }

        private static int navPauseFrame = -1;
        /// <summary>0.96: OPTIONS / START (pausa) pulsado, una sola vez por pulsación.</summary>
        public static bool PadPause()
        {
            if (navPauseFrame == Time.frameCount) return false;
            if (!(Pad.Down(Controls.PadKey(Controls.Act.Pause, 0)) || Pad.Down(Controls.PadKey(Controls.Act.Pause, 1)))) return false;
            navPauseFrame = Time.frameCount;
            return true;
        }

        // ------------------------------------------------------------------
        private static void Ensure()
        {
            if (TitleStyle != null) return;
            LoadFonts();
            GUIStyle Make(int size, TextAnchor a) { var s = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = a, wordWrap = false }; s.normal.textColor = Flat.Ink; return s; }
            TitleStyle = Make(50, TextAnchor.MiddleLeft);
            LabelStyle = Make(28, TextAnchor.MiddleLeft);
            SmallStyle = Make(22, TextAnchor.UpperLeft);
            var bg = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            bg.SetPixel(0, 0, Flat.Sand); bg.Apply();
            FieldStyle = new GUIStyle(GUI.skin.textField) { font = Flat.Body.font, fontSize = 24, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(14, 14, 4, 4), border = new RectOffset() };
            foreach (var st in new[] { FieldStyle.normal, FieldStyle.focused, FieldStyle.hover, FieldStyle.active }) { st.background = bg; st.textColor = Flat.Ink; }
        }

        // ============================================================
        //  OPCIONES compartidas (menú principal y pausa)
        // ============================================================
        public static bool GoreOn { get => PlayerPrefs.GetInt("opt_gore", 1) == 1; set => PlayerPrefs.SetInt("opt_gore", value ? 1 : 0); }
        public static bool LaughsOn { get => PlayerPrefs.GetInt("opt_laughs", 1) == 1; set => PlayerPrefs.SetInt("opt_laughs", value ? 1 : 0); }
        public static bool ShakeOn { get => PlayerPrefs.GetInt("opt_shake", 1) == 1; set => PlayerPrefs.SetInt("opt_shake", value ? 1 : 0); }

        /// <summary>Se avisa cuando cambian los volúmenes (OptionsMenu lo aplica al mezclador).</summary>
        public static event Action OnVolumesChanged;

        public static void VolumesChanged() => OnVolumesChanged?.Invoke();
    }
}
