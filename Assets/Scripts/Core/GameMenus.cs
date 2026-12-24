using System;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  Ventana de OPCIONES (menú principal y pausa): volúmenes, sangre,
    ///  risas, temblor de cámara y pantalla completa. Estilo <see cref="TrenchGUI"/>.
    /// </summary>
    public class OptionsOverlay : MonoBehaviour
    {
        public Action OnClose;

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: GameMenus.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            GUI.depth = -10;
            TrenchGUI.Begin(1440f, 1080f);
            bool front = !ControlsOverlay.IsOpen && !CreditsScreen.IsOpen;   // con otra ventana encima, ESC es suya
            bool back = OptionsScreen.Draw(false);
            if (back || (front && (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape || TrenchGUI.PadBack())))
            {
                PlayerPrefs.Save();
                OnClose?.Invoke();
            }
            TrenchGUI.End();
        }
    }

    /// <summary>
    ///  MENÚ DE PAUSA de la partida (ESC): seguir, opciones, cómo se juega y
    ///  salir al menú (con confirmación). La partida NO se para (es online y
    ///  por turnos); solo tapa la pantalla.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        public Action OnExitToMenu;
        private enum Page { Main, Options, Help, ConfirmExit, Report }
        private Page page;

        public void Open() { IsOpen = true; page = Page.Main; enabled = true; }
        public void Close() { IsOpen = false; enabled = false; }
        /// <summary>Para las pruebas: abre una de las páginas.</summary>
        public void TestPage(int i) => page = (Page)i;

        private void OnDisable() => IsOpen = false;

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: GameMenus.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            GUI.depth = -10;
            TrenchGUI.Begin(1440f, 1080f);
            TrenchGUI.Dim(page == Page.Options ? 0f : 0.3f);   // en Opciones se ve la partida tal cual (luces, temblor...)
            bool esc = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape && !ControlsOverlay.IsOpen;
            if (esc) Event.current.Use();
            // 0.96: con el mando, ○ / B vuelve atrás y OPTIONS / START cierra la pausa
            if (!ControlsOverlay.IsOpen && (TrenchGUI.PadBack() || TrenchGUI.PadPause())) esc = true;

            // 0.99.8: una columna crema a la izquierda; la batalla se sigue viendo a la derecha
            float vh = TrenchGUI.VH;
            void Column(float width, string title)
            {
                Flat.Fill(new Rect(width, 0f, 10f, vh), new Color(0.05f, 0.04f, 0.08f, 0.35f));
                Flat.Fill(new Rect(0f, 0f, width, vh), Flat.Cream);
                Flat.Txt(new Rect(64f, 44f, width - 128f, 104f), title, Flat.Heavy, 84, Flat.Ink, TextAnchor.MiddleLeft);
            }
            switch (page)
            {
                case Page.Main:
                {
                    Column(560f, "Pausa");
                    float y = 190f, x = 64f, w = 432f;
                    if (Flat.Button(new Rect(x, y, w, 96f), "Seguir luchando", false, 40, "pau_seguir", Flat.Tone.Red) || esc) Close(); y += 116f;
                    if (Flat.Button(new Rect(x, y, w, 78f), "Opciones", false, 34, "pau_opciones")) page = Page.Options; y += 92f;
                    if (Flat.Button(new Rect(x, y, w, 78f), "Cómo se juega", false, 34, "pau_ayuda")) page = Page.Help; y += 92f;
                    if (Flat.Button(new Rect(x, y, w, 78f), "Reportar un fallo", false, 34, "pau_fallo")) { reportPath = BugReport.Save(); page = Page.Report; }   // 0.95
                    if (Flat.Button(new Rect(x, vh - 138f, w, 78f), "Salir al menú", false, 34, "pau_salir", Flat.Tone.Ink)) page = Page.ConfirmExit;
                    break;
                }
                case Page.Options:
                    if (OptionsScreen.Draw(true) || esc) { PlayerPrefs.Save(); page = Page.Main; }
                    break;
                case Page.Help:
                    Column(1080f, "Cómo se juega");
                    HelpText(new Rect(64f, 170f, 952f, vh - 170f));
                    if (Flat.Button(new Rect(886f, 60f, 130f, 68f), "Volver", false, 32, "pau_volver", Flat.Tone.Ink) || esc) page = Page.Main;
                    break;
                case Page.Report:
                    Column(700f, "Fallo apuntado");
                    Flat.Para(new Rect(64f, 180f, 572f, 300f),
                        "Se ha guardado un informe y una captura en Documentos → Ratms → Reportes (la ruta ya está copiada). Mándaselo a quien lleve el juego contando qué estabas haciendo.", 32, Flat.Ink);
                    if (Flat.Button(new Rect(64f, 510f, 432f, 78f), "Abrir la carpeta", false, 34, "pau_carpeta")) BugReport.OpenFolder();
                    if (Flat.Button(new Rect(64f, 604f, 432f, 78f), "Volver", false, 34, "pau_volver", Flat.Tone.Ink) || esc) page = Page.Main;
                    break;
                case Page.ConfirmExit:
                    Column(700f, "¿Desertar?");
                    Flat.Para(new Rect(64f, 180f, 572f, 120f), "Si eres el anfitrión, la partida se acaba para todos.", 32, Flat.Ink);
                    if (Flat.Button(new Rect(64f, 310f, 432f, 96f), "No, a luchar", false, 40, "pau_no", Flat.Tone.Red) || esc) page = Page.Main;
                    if (Flat.Button(new Rect(64f, 426f, 432f, 78f), "Sí, me largo", false, 34, "pau_si", Flat.Tone.Ink)) { Close(); OnExitToMenu?.Invoke(); }
                    break;
            }
            TrenchGUI.End();
        }

        private string reportPath;

        /// <summary>Controles y reglas básicas.</summary>
        public static void HelpText(Rect r)
        {
            string[] lines =
            {
                "Flechas IZQ / DER   andar          Flecha ARRIBA   saltar",
                "W / S   apuntar          ESPACIO   disparar (mantén para más fuerza)",
                "1-0 (favoritas) o TAB   elegir arma     P   burla     ESC   pausa",
                "Clic derecho y arrastrar   mover la cámara     V   vista general     C   volver a tu rata",
                "Todas las teclas se cambian en Opciones → Controles y accesibilidad.",
                "",
                "• Cada turno usas UN arma; después aún puedes moverte para huir.",
                "• Las ratas de tu equipo juegan por turnos, una cada vez.",
                "• Munición limitada: granadas, dinamita, teletransporte… Las CAJAS",
                "  que caen en paracaídas dan más (o explotan: ¡trampa!). El BOTIQUÍN cura.",
                "• Los BARRILES revientan en cadena si les alcanza una explosión.",
                "• CAMBIAR RATA: haz clic en otra rata tuya; jugará tu próximo turno.",
                "• MUTILACIONES: los golpes fuertes arrancan patas (por debajo), brazos",
                "  (de lado) u ojos (por arriba). Coja = lenta; SIN PATAS = a rastras y sin",
                "  saltar; SIN BRAZOS = solo MORDISCO; tuerta = ves menos y apuntas peor.",
                "  Las cajas pueden traer PATA DE PALO o GARFIO.",
                "• El agua mata. En MUERTE SÚBITA sube cada turno.",
                "• Gana el último equipo con alguna rata viva.",
            };
            float y = r.y;
            foreach (var l in lines)
            {
                Flat.Txt(new Rect(r.x, y, r.width, 40f), l, Flat.Body, 29, Flat.Ink, TextAnchor.MiddleLeft);
                y += l.Length == 0 ? 20f : 46f;
            }
        }
    }
}
