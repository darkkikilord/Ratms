using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.99.8 — PIEZAS DE «PRIMERA LÍNEA»: el aspecto de todos los menús (paneles crema
    ///  lisos, rojo para lo elegido, tinta para lo secundario y letra estrecha).
    ///  Aquí están los colores, las letras y lo que se dibuja; las ventanas de siempre lo
    ///  usan a través de <see cref="TrenchGUI"/> y las grandes (Opciones, Multijugador,
    ///  Personalización, Arsenal) directamente.
    ///
    ///  Las letras se dibujan a la resolución real de la pantalla: por eso hay que
    ///  poner <see cref="S"/> con la misma escala que lleve GUI.matrix.
    /// </summary>
    public static class Flat
    {
        public static readonly Color32 Cream = new(255, 250, 240, 255), Sand = new(235, 228, 210, 255), SandHi = new(246, 240, 224, 255), SandLo = new(214, 204, 180, 255),
                                       Ink = new(27, 26, 36, 255), InkHi = new(58, 56, 74, 255), Soft = new(110, 104, 100, 255),
                                       Red = new(216, 52, 43, 255), RedHi = new(236, 78, 62, 255), Yellow = new(255, 210, 63, 255), White = new(255, 255, 255, 255);

        /// <summary>Escala con la que se está dibujando (la de GUI.matrix).</summary>
        public static float S = 1f;

        private static GUIStyle body, heavy, field;
        // 0.99.20: las fuentes se guardan AQUÍ. Un GUIStyle no cuenta como dueño de su fuente: al cambiar de
        // escena Unity la tiraba por «no usada» y la letra gorda pasaba a ser Arial fina sin avisar.
        private static Font bodyFont, heavyFont;
        /// <summary>SOLO PRUEBAS: ¿siguen puestas las letras buenas?</summary>
        public static string TestFonts { get { Make(); return (body.font != null ? body.font.name : "PERDIDA") + " / " + (heavy.font != null ? heavy.font.name : "PERDIDA"); } }
        public static GUIStyle Body { get { Make(); return body; } }
        public static GUIStyle Heavy { get { Make(); return heavy; } }
        private const float Squeeze = 0.84f;   // letra estrecha
        private static readonly GUIContent tmp = new();

        private static void Make()
        {
            if (body != null && bodyFont != null && heavyFont != null) return;
            // ⚠ Nada de Bahnschrift: es una fuente variable y Unity no la dibuja (repite el texto anterior)
            bodyFont = Font.CreateDynamicFontFromOSFont(new[] { "Franklin Gothic Medium", "Arial" }, 32);
            heavyFont = Font.CreateDynamicFontFromOSFont(new[] { "Impact", "Arial Black", "Arial" }, 48);
            bodyFont.hideFlags = heavyFont.hideFlags = HideFlags.DontSave;
            body = new GUIStyle { font = bodyFont, wordWrap = false, clipping = TextClipping.Overflow };
            heavy = new GUIStyle { font = heavyFont, wordWrap = false, clipping = TextClipping.Overflow };
            field = new GUIStyle(GUI.skin.textField) { wordWrap = false, border = new RectOffset(), padding = new RectOffset(), margin = new RectOffset(), alignment = TextAnchor.MiddleLeft };
            foreach (var sx in new[] { field.normal, field.hover, field.focused, field.active, field.onNormal, field.onFocused }) { sx.background = null; sx.textColor = Ink; }
        }

        // ------------------------------------------------------------------
        //  COLOR Y DIBUJO
        // ------------------------------------------------------------------
        /// <summary>Rectángulo liso (respeta la transparencia de GUI.color, para los fundidos).</summary>
        public static void Fill(Rect r, Color col)
        {
            if (Event.current.type != EventType.Repaint) return;
            var c = GUI.color; col.a *= c.a;
            GUI.color = col; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = c;
        }

        public static void Frame(Rect r, Color col, float t)
        {
            Fill(new Rect(r.x, r.y, r.width, t), col); Fill(new Rect(r.x, r.yMax - t, r.width, t), col);
            Fill(new Rect(r.x, r.y + t, t, r.height - t * 2f), col); Fill(new Rect(r.xMax - t, r.y + t, t, r.height - t * 2f), col);
        }

        /// <summary>Un trozo de un sprite (en píxeles del sprite).</summary>
        public static void Pic(Rect r, Sprite spr, Rect part)
        {
            if (spr == null || Event.current.type != EventType.Repaint) return;
            var t = spr.texture; var o = spr.rect;
            GUI.DrawTextureWithTexCoords(r, t, new Rect((o.x + part.x) / t.width, (o.y + part.y) / t.height, part.width / t.width, part.height / t.height));
        }

        private static Texture2D oval, tri;
        /// <summary>Óvalo pixelado (la sombra de las ratas).</summary>
        public static Texture2D Oval
        {
            get
            {
                if (oval != null) return oval;
                oval = new Texture2D(32, 16, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
                for (int y = 0; y < 16; y++) for (int x = 0; x < 32; x++) { float dx = (x - 15.5f) / 16f, dy = (y - 7.5f) / 8f; oval.SetPixel(x, y, new Color(1f, 1f, 1f, dx * dx + dy * dy < 1f ? 1f : 0f)); }
                oval.filterMode = FilterMode.Point; oval.Apply();
                return oval;
            }
        }

        /// <summary>Triángulo: <paramref name="dir"/> -1 = a la izquierda, +1 = a la derecha.</summary>
        public static void Arrow(Rect r, int dir, Color col)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (tri == null)
            {
                const int n = 64;
                tri = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) tri.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((n - 1 - x) * 0.5f - Mathf.Abs(y - (n - 1) * 0.5f) + 0.5f)));
                tri.Apply();
            }
            var c = GUI.color; col.a *= c.a; GUI.color = col;
            GUI.DrawTextureWithTexCoords(r, tri, dir > 0 ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 0f, -1f, 1f));
            GUI.color = c;
        }

        private static readonly Dictionary<string, Texture2D> backs = new();
        /// <summary>Fondo pixelado de Resources/Menu (PNG guardado como .bytes).</summary>
        public static Texture2D Back(string name)
        {
            if (backs.TryGetValue(name, out var t) && t != null) return t;
            t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            var data = Resources.Load<TextAsset>("Menu/" + name);
            if (data == null || !t.LoadImage(data.bytes, false)) Debug.LogError("[Flat] Falta Resources/Menu/" + name);
            t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp;
            return backs[name] = t;
        }

        /// <summary>Suelta los fondos (al empezar la partida ya no hacen falta).</summary>
        public static void DropBacks()
        {
            foreach (var t in backs.Values) if (t != null) Object.Destroy(t);
            backs.Clear();
        }

        /// <summary>Llena el hueco con la imagen sin deformarla; <paramref name="u"/> = qué parte se ve (0 izquierda, 1 derecha).</summary>
        public static void Cover(Rect r, Texture2D t, float u = 0.5f, float v = 0f)
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = Mathf.Max(r.height / t.height, r.width / t.width), uw = r.width / (t.width * k), uh = r.height / (t.height * k);
            GUI.DrawTextureWithTexCoords(r, t, new Rect(u * (1f - uw), v * (1f - uh), uw, uh));
        }

        // ------------------------------------------------------------------
        //  LETRA
        // ------------------------------------------------------------------
        /// <summary>Lo que ocupa el texto en una línea (en unidades del diseño).</summary>
        public static float Wide(string t, GUIStyle st, int size)
        {
            st.wordWrap = false;
            st.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * S));
            tmp.text = t;
            return st.CalcSize(tmp).x / S * Squeeze + 2f;
        }

        /// <summary>Matriz para escribir en <paramref name="r"/> a la resolución de la pantalla, estrechado <paramref name="k"/>.</summary>
        private static Matrix4x4 TextMatrix(Rect r, float k)
            => GUI.matrix * Matrix4x4.TRS(new Vector3(r.x, r.y, 0f), Quaternion.identity, new Vector3(k / S, 1f / S, 1f));

        /// <summary>Una línea. Se traduce sola; si no cabe, se estrecha más.</summary>
        public static void Txt(Rect r, string t, GUIStyle st, int size, Color col, TextAnchor align)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(t)) return;
            t = Loc.T(t);
            float full = Wide(t, st, size), k = Squeeze * Mathf.Min(1f, r.width / Mathf.Max(1f, full));
            st.alignment = align; st.normal.textColor = col;
            var m = GUI.matrix;
            GUI.matrix = TextMatrix(r, k);
            GUI.Label(new Rect(0f, 0f, r.width * S / k, r.height * S), t, st);
            GUI.matrix = m;
        }

        /// <summary>Una línea con sombra, para escribir encima del mapa.</summary>
        public static void TxtOver(Rect r, string t, GUIStyle st, int size, Color col, TextAnchor align)
        {
            float d = Mathf.Max(1.5f, size * 0.06f);
            Txt(new Rect(r.x + d, r.y + d, r.width, r.height), t, st, size, new Color(0.06f, 0.05f, 0.09f, 0.85f * col.a), align);
            Txt(r, t, st, size, col, align);
        }

        /// <summary>Párrafo: salta de línea y, si aún no cabe de alto, la letra se hace más pequeña.</summary>
        public static void Para(Rect r, string t, int size, Color col, TextAnchor align = TextAnchor.UpperLeft, GUIStyle look = null)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(t)) return;
            var st = look ?? Body;
            t = Loc.T(t); tmp.text = t;
            st.wordWrap = true;
            int min = Mathf.RoundToInt(size * 0.6f);
            for (; ; size--)
            {
                st.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * S));
                if (size <= min || st.CalcHeight(tmp, r.width * S / Squeeze) <= r.height * S + 2f) break;
            }
            st.alignment = align; st.normal.textColor = col;
            var m = GUI.matrix;
            GUI.matrix = TextMatrix(r, Squeeze);
            GUI.Label(new Rect(0f, 0f, r.width * S / Squeeze, r.height * S), t, st);
            GUI.matrix = m;
            st.wordWrap = false;
        }

        /// <summary>Alto que necesita un párrafo.</summary>
        public static float ParaHeight(string t, float width, int size, GUIStyle look = null)
        {
            var st = look ?? Body;
            tmp.text = Loc.T(t);
            st.wordWrap = true; st.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * S));
            float h = st.CalcHeight(tmp, width * S / Squeeze) / S;
            st.wordWrap = false;
            return h;
        }

        /// <summary>Texto que se puede escribir (sin fondo: lo pinta quien llama).</summary>
        public static string Edit(Rect r, string value, int max, string placeholder, int size, GUIStyle look = null, string name = null)
        {
            var st = look ?? Body;
            field.font = st.font; field.fontStyle = st.fontStyle; field.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * S));
            var m = GUI.matrix;
            GUI.matrix = TextMatrix(r, Squeeze);
            var cc = GUI.skin.settings.cursorColor; GUI.skin.settings.cursorColor = Ink;
            if (name != null) GUI.SetNextControlName(name);
            string v = GUI.TextField(new Rect(0f, 0f, r.width * S / Squeeze, r.height * S), value ?? "", max, field);
            GUI.skin.settings.cursorColor = cc;
            GUI.matrix = m;
            if (string.IsNullOrEmpty(v)) Txt(r, placeholder, st, size, new Color32(27, 26, 36, 110), TextAnchor.MiddleLeft);
            return v;
        }

        // ------------------------------------------------------------------
        //  LO QUE SE PULSA (ratón o mando)
        // ------------------------------------------------------------------
        private static string lastHot; private static bool padFocus;
        /// <summary>Zona que se pulsa. Después de pintar el fondo hay que llamar a <see cref="Focus"/>.</summary>
        public static bool Hit(Rect r, string key, out bool hot)
        {
            bool ok = TrenchGUI.NavItem(r, "fl_" + key, out padFocus);
            hot = GUI.enabled && (padFocus || (!Pad.Active && r.Contains(Event.current.mousePosition)));
            if (hot && Event.current.type == EventType.Repaint && lastHot != key) { lastHot = key; Sfx.Play(Sfx.Id.Hover, 0.4f, 0.05f); }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) ok = true;
            if (ok) { Sfx.Play(Sfx.Id.Click, 0.4f, 0.1f); GUI.FocusControl(null); }
            return ok;
        }
        /// <summary>Marco rojo si lo último que se ha preguntado con <see cref="Hit"/> tiene el foco del mando.</summary>
        public static void Focus(Rect r) { if (padFocus) Frame(new Rect(r.x - 7f, r.y - 7f, r.width + 14f, r.height + 14f), Red, 5f); }

        public enum Tone { Sand, Red, Ink }

        public static bool Button(Rect r, string text, bool on, int size, string key = null, Tone tone = Tone.Sand)
        {
            bool ok = Hit(r, key ?? text + "@" + (int)r.x + "," + (int)r.y, out bool hot);
            if (on) tone = Tone.Red;
            var back = tone == Tone.Red ? hot ? RedHi : Red : tone == Tone.Ink ? hot ? InkHi : Ink : hot ? SandHi : Sand;
            var ink = tone == Tone.Sand ? Ink : White;
            if (!GUI.enabled) { back = SandLo; ink = Soft; }
            Fill(r, back);
            if (hot && tone == Tone.Sand) Frame(r, Ink, 3f);
            Focus(r);
            Txt(new Rect(r.x + 8f, r.y, r.width - 16f, r.height), text, Body, size, ink, TextAnchor.MiddleCenter);
            return ok;
        }

        /// <summary>Casilla con una flecha dentro.</summary>
        public static bool ArrowButton(Rect r, int dir, string key)
        {
            bool ok = Hit(r, key, out bool hot);
            Fill(r, hot ? Red : Sand);
            Focus(r);
            float a = Mathf.Min(22f, r.height * 0.42f);
            Arrow(new Rect(r.center.x - a * 0.5f, r.center.y - a * 0.5f, a, a), dir, hot ? White : Ink);
            return ok;
        }

        /// <summary>Interruptor (solo el dibujo): rojo con el tope a la derecha = encendido.</summary>
        public static void Switch(Rect r, bool on, bool hot)
        {
            Fill(r, on ? hot ? RedHi : Red : hot ? Soft : new Color32(184, 175, 152, 255));
            float p = 4f, w = r.width * 0.44f;
            Fill(new Rect(on ? r.xMax - p - w : r.x + p, r.y + p, w, r.height - p * 2f), Cream);
        }

        // ------------------------------------------------------------------
        //  RATAS
        // ------------------------------------------------------------------
        private static readonly System.Collections.Generic.Dictionary<int, Vector2> sizes = new();
        /// <summary>1.0: lo que ocupa de verdad el dibujo de una rata, en píxeles: (hacia el lado que más sobresale, hacia arriba desde los pies).</summary>
        public static Vector2 RatSize(ulong look, RatStyle st, int team)
        {
            var sp = RatAppearance.IdleFrames(look, RatAppearance.ColorForTeam(team), st)[0];
            if (sizes.TryGetValue(sp.GetInstanceID(), out var v)) return v;
            if (sizes.Count > 200) sizes.Clear();
            var px = sp.texture.GetPixels32();
            int w = sp.texture.width, h = sp.texture.height, x0 = w, x1 = 0, y1 = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[y * w + x].a > 40) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x + 1); y1 = y + 1; }
            return sizes[sp.GetInstanceID()] = new Vector2(Mathf.Max(8f, sp.pivot.x - x0, x1 - sp.pivot.x), Mathf.Max(8f, y1 - sp.pivot.y));
        }

        /// <summary>Una rata de pie en (cx, feet), con <paramref name="px"/> unidades por píxel, respirando.</summary>
        public static void Rat(float cx, float feet, float px, ulong look, RatStyle st, int team, float phase = 0f, bool walking = false, bool shadow = true, bool fitBig = true)
        {
            if (Event.current.type != EventType.Repaint) return;
            float now = Time.unscaledTime + phase;
            var spr = walking ? RatAppearance.WalkFrames(look, RatAppearance.ColorForTeam(team), st)[(int)(now * 7f) % 4]
                : Mathf.Repeat(now, 4.2f) > 4.05f ? RatAppearance.IdleFrames(look, RatAppearance.ColorForTeam(team), st)[2] : RatAppearance.IdleNow(look, RatAppearance.ColorForTeam(team), st, now);
            // 1.0: las grandes (alas, cuellos, cienpiés) se encogen para no tapar los carteles ni al de al lado. Se mide siempre el mismo dibujo: al aletear no cambia de tamaño
            var fit = RatAppearance.IdleFrames(look, RatAppearance.ColorForTeam(team), st)[0];
            if (fitBig && fit.rect.height > 50f) px *= Mathf.Min(1f, 40f / (fit.rect.height - fit.pivot.y));
            if (fitBig && fit.rect.width > 50f) px *= Mathf.Min(1f, 26f / Mathf.Max(fit.pivot.x, fit.rect.width - fit.pivot.x));
            px = Mathf.Max(1f, Mathf.Floor(px * S)) / S;   // píxeles enteros
            var sr = spr.rect;
            if (shadow)
            {
                var c = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.28f * c.a);
                GUI.DrawTexture(new Rect(cx - 9f * px, feet - 0.5f * px, 18f * px, 1.4f * px), Oval);
                GUI.color = c;
            }
            Pic(new Rect(cx - spr.pivot.x * px, feet - (sr.height - spr.pivot.y) * px, sr.width * px, sr.height * px), spr, new Rect(0, 0, sr.width, sr.height));
        }

        // ------------------------------------------------------------------
        /// <summary>
        ///  Fotograma en que se dibujó un menú a pantalla completa: mientras haya uno, los
        ///  botones de la escena que queden debajo (el selector de idioma) se esconden.
        /// </summary>
        public static int FullFrame { get; private set; } = -10;
        public static void FullScreen() => FullFrame = Time.frameCount;
    }
}
