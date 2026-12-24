using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.99.8 — OPCIONES «Primera línea»: dos columnas (sonido, imagen e idioma · partida).
    ///  La usan el menú principal (a la derecha, cómo se ve con las luces elegidas) y la
    ///  pausa (a la derecha se sigue viendo la batalla de verdad). Ratón o mando.
    /// </summary>
    public static class OptionsScreen
    {
        private const float Wide = 1290f;

        /// <summary>Dibuja la pantalla (entre Begin y End). Devuelve true al pulsar Volver.</summary>
        public static bool Draw(bool inMatch)
        {
            float vw = TrenchGUI.VW, vh = TrenchGUI.VH;
            if (!inMatch)
            {
                Flat.FullScreen();
                var right = new Rect(Wide, 0f, vw - Wide, vh);
                // Tres fotos de la misma partida, una por nivel de luces
                Flat.Cover(right, Flat.Back("opciones_luces" + Ratms.World.GameLights.Level), 0.5f);
                if (right.width > 260f) Flat.TxtOver(new Rect(right.x + 40f, vh - 84f, right.width - 60f, 44f), "Así se verá la partida", Flat.Body, 32, Color.white, TextAnchor.MiddleLeft);
            }
            Flat.Fill(new Rect(0f, 0f, Wide, vh), Flat.Cream);
            Flat.Txt(new Rect(72f, 44f, 700f, 104f), "Opciones", Flat.Heavy, 84, Flat.Ink, TextAnchor.MiddleLeft);
            bool back = Flat.Button(new Rect(1088f, 60f, 130f, 68f), "Volver", false, 32, "opt_volver", Flat.Tone.Ink);

            // ---------------- Sonido ----------------
            const float x = 72f, w = 600f, h = 60f;
            float y = 180f;
            Flat.Txt(new Rect(x, y, w, 50f), "Sonido", Flat.Heavy, 40, Flat.Ink, TextAnchor.MiddleLeft); y += 58f;
            float Vol(string label, string key)
            {
                float was = PlayerPrefs.GetFloat(key, 0.8f), v = TrenchGUI.Slider(new Rect(x, y, w, h), label, was, 240f);
                y += 68f;
                if (!Mathf.Approximately(v, was)) { PlayerPrefs.SetFloat(key, v); TrenchGUI.VolumesChanged(); }
                return v;
            }
            Vol("Volumen general", "opt_master");
            Vol("Música", "opt_music");
            Vol("Efectos", "opt_sfx");
            // 0.33: cada rata tiene su voz (RatVoice); se ajusta aparte de los efectos.
            float voice = TrenchGUI.Slider(new Rect(x, y, w, h), "Voces de las ratas", RatVoice.Volume, 240f);
            if (!Mathf.Approximately(voice, RatVoice.Volume)) RatVoice.Volume = voice;

            // ---------------- Imagen e idioma ----------------
            y = 556f;
            Flat.Txt(new Rect(x, y, w, 50f), "Imagen e idioma", Flat.Heavy, 40, Flat.Ink, TextAnchor.MiddleLeft); y += 62f;
            // 0.99.2: luces 2D (GameLights)
            int lights = TrenchGUI.Choice(new Rect(x, y, w, h), "Luces", new[] { "Todas", "Pocas", "Apagadas" }, Ratms.World.GameLights.Level, 170f);
            if (lights != Ratms.World.GameLights.Level) Ratms.World.GameLights.Level = lights;
            y += 78f;
            // La completa va a la resolución elegida, no estira la de la ventana (DisplaySettings)
            int mode = TrenchGUI.Choice(new Rect(x, y, w, h), "Pantalla", new[] { "Ventana", "Completa" }, DisplaySettings.Fullscreen ? 1 : 0, 170f);
            if (mode != (DisplaySettings.Fullscreen ? 1 : 0)) DisplaySettings.Set(mode == 1, DisplaySettings.Chosen);
            y += 78f;
            var list = DisplaySettings.Available();
            var cur = DisplaySettings.Chosen;
            int idx = Mathf.Max(0, list.IndexOf(cur));
            string res = $"{cur.x} × {cur.y}" + (cur == DisplaySettings.Native ? " (" + Loc.T("nativa") + ")" : "");
            int step = TrenchGUI.Stepper(new Rect(x, y, w, h), "Resolución", res, 170f);
            if (step != 0 && list.Count > 0)
                DisplaySettings.Set(DisplaySettings.Fullscreen, list[Mathf.Clamp(idx - step, 0, list.Count - 1)]);   // ▶ = más grande (la lista va de mayor a menor)
            y += 78f;
            int lang = TrenchGUI.Choice(new Rect(x, y, w, h), "Idioma", new[] { "Español", "English" }, (int)Loc.Current, 170f);
            if (lang != (int)Loc.Current) Loc.Current = (Loc.Lang)lang;

            // ---------------- Partida ----------------
            const float x2 = 748f, w2 = 470f;
            y = 180f;
            Flat.Txt(new Rect(x2, y, w2, 50f), "Partida", Flat.Heavy, 40, Flat.Ink, TextAnchor.MiddleLeft); y += 54f;
            bool Sw(string label, bool v) { bool now = TrenchGUI.Toggle(new Rect(x2, y, w2, 70f), label, v); y += 76f; return now; }
            void Pref(string label, string key) { bool was = PlayerPrefs.GetInt(key, 1) == 1, now = Sw(label, was); if (now != was) PlayerPrefs.SetInt(key, now ? 1 : 0); }
            Pref("Sangre y vísceras", "opt_gore");
            Pref("Risas y frases de las ratas", "opt_laughs");
            bool nar = Showtime.NarratorOn, nar2 = Sw("Narrador", nar); if (nar2 != nar) Showtime.NarratorOn = nar2;   // 0.97
            Pref("Frases de memes y política", "opt_memes");   // 0.39
            Pref("Temblor de cámara", "opt_shake");
            Pref("Repetición a cámara lenta", "opt_slowmo");
            // 0.82: estadísticas anónimas de armas (Unity Analytics) para equilibrar
            bool st = WeaponTelemetry.Consent == 1, st2 = Sw("Enviar estadísticas anónimas", st); if (st2 != st) WeaponTelemetry.Consent = st2 ? 1 : 0;
            bool hi = ControlHints.Enabled, hi2 = Sw("Ayudas de controles", hi); if (hi2 != hi) ControlHints.Enabled = hi2;
            y += 24f;
            // 0.30: teclas, armas favoritas y accesibilidad (ventana aparte)
            if (Flat.Button(new Rect(x2, y, w2, 70f), "Controles y accesibilidad", false, 32, "opt_controles", Flat.Tone.Ink)) ControlsOverlay.Open();
            y += 82f;
            if (!inMatch && Flat.Button(new Rect(x2, y, w2, 60f), "Créditos", false, 30, "opt_creditos")) CreditsScreen.Open();
            return back;
        }
    }

    /// <summary>0.99.8 — CRÉDITOS: quién lo ha hecho, con qué y las licencias de las letras.</summary>
    public class CreditsScreen : MonoBehaviour
    {
        private static CreditsScreen instance;
        private static int closedFrame = -10;
        /// <summary>¿Abiertos? (también el fotograma en que se cierran, para que ESC no cierre dos ventanas)</summary>
        public static bool IsOpen => instance != null || Time.frameCount - closedFrame <= 1;

        /// <summary>Apartados (título, líneas). Para añadir nombres, basta con escribirlos aquí.</summary>
        private static readonly (string title, string[] lines)[] Blocks =
        {
            ("Un juego de", new[] { "chemon-fox" }),
            ("Hecho con", new[] { "Unity 6 · Netcode for GameObjects · Unity Relay" }),
            ("Letras", new[] { "Black Ops One, de The Black Ops One Project Authors (SIL Open Font License 1.1)", "Special Elite, de Astigmatic (Apache License 2.0)" }),
            ("Música, voces y efectos", new[] { "Los fabrica el propio juego mientras juegas" }),
            ("Gracias a ti", new[] { "por jugar. Ningún queso ha sufrido daños." }),
        };

        public static void Open() { if (instance == null) instance = new GameObject("Creditos").AddComponent<CreditsScreen>(); }
        private void Close() { closedFrame = Time.frameCount; Destroy(gameObject); instance = null; }

        private void OnGUI()
        {
            GUI.depth = -30;
            TrenchGUI.Begin(1440f, 1080f);
            TrenchGUI.Dim(0f);
            Flat.FullScreen();
            float vw = TrenchGUI.VW, vh = TrenchGUI.VH, w = 900f;
            Flat.Cover(new Rect(w, 0f, vw - w, vh), Flat.Back("personalizacion_prado"), 0.2f);
            Flat.Fill(new Rect(0f, 0f, w, vh), Flat.Cream);
            Flat.Txt(new Rect(72f, 44f, 500f, 104f), "Créditos", Flat.Heavy, 84, Flat.Ink, TextAnchor.MiddleLeft);
            bool back = Flat.Button(new Rect(w - 202f, 60f, 130f, 68f), "Volver", false, 32, "cred_volver", Flat.Tone.Ink);
            float y = 190f;
            foreach (var (title, lines) in Blocks)
            {
                Flat.Txt(new Rect(72f, y, w - 144f, 46f), title, Flat.Heavy, 36, Flat.Red, TextAnchor.MiddleLeft);
                y += 50f;
                foreach (var l in lines)
                {
                    float ph = Flat.ParaHeight(l, w - 144f, 30);
                    Flat.Para(new Rect(72f, y, w - 144f, ph + 4f), l, 30, Flat.Ink);
                    y += ph + 8f;
                }
                y += 26f;
            }
            // Tus cuatro ratas, saludando en el prado
            float cw = (vw - w) / TeamProfile.Slots;
            for (int i = 0; i < TeamProfile.Slots; i++)
                Flat.Rat(w + cw * (i + 0.5f), vh - 210f, Mathf.Clamp(cw / 28f, 4f, 9f), TeamEditor.ShownLook(i), TeamProfile.Style(i), 0, i * 0.7f, walking: true);
            Flat.TxtOver(new Rect(w + 30f, vh - 70f, vw - w - 60f, 44f), "Ratms " + MenuDressing.Version, Flat.Body, 28, Color.white, TextAnchor.MiddleRight);
            var e = Event.current;
            if (back || (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) || TrenchGUI.PadBack()) Close();
            if (e.isMouse || e.type == EventType.KeyDown) e.Use();
            TrenchGUI.End();
        }
    }
}
