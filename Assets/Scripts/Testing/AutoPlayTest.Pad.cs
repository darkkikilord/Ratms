using System.Collections;
using System.Collections.Generic;
using Ratms.Networking;
using Ratms.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.96 — Papel "pad" (<c>tools\autotest.ps1 -Role pad</c>): juega con un MANDO
    ///  de mentira. Primero un mando virtual del Input System (comprueba que se lee
    ///  y que vibra) y luego botones "pulsados" a mano: menús con foco, partida local
    ///  de 2 equipos (andar, saltar, apuntar, arsenal, rueda, mira, cámara, pasar el
    ///  mando, pausa) y la ventana de controles con su pestaña de mando.
    /// </summary>
    public partial class AutoPlayTest
    {
        private readonly HashSet<Pad.Btn> padPressed = new();
        private Vector2? padLeft, padRight;

        private float PadFake(Pad.Btn b) => padPressed.Contains(b) ? 1f : 0f;

        private void PadOn()
        {
            Pad.TestValue = PadFake;
            Pad.TestLeftStick = null; Pad.TestRightStick = null;
        }

        private IEnumerator PadTap(Pad.Btn b, float hold = 0.08f)
        {
            padPressed.Add(b);
            yield return new WaitForSecondsRealtime(hold);
            padPressed.Remove(b);
            yield return null;
            yield return null;
        }

        private IEnumerator PadStick(Vector2 left, float seconds)
        {
            Pad.TestLeftStick = left;
            yield return new WaitForSecondsRealtime(seconds);
            Pad.TestLeftStick = Vector2.zero;
            yield return null;
        }

        private IEnumerator RunPad()
        {
            Log("Papel: MANDO");
            MatchRules.OverrideLocalTeams = 2;
            MatchRules.OverrideRatsPerTeam = 2;
            MatchRules.OverrideTurnSeconds = 90;
            MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideWeather = Weather.Despejado;
            MatchRules.OverrideBarrels = 0;
            MatchRules.OverrideCrateChance = 0f;
            MatchRules.OverrideDeathBlast = false;
            MatchRules.Game = GameMode.Normal;

            // ---- 1. Mando virtual del Input System: se lee de verdad y vibra ----
            // La ventana de la prueba no suele tener el foco: que el Input System no ignore el mando por eso
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var dev = InputSystem.AddDevice<Gamepad>();
            yield return null;
            InputSystem.QueueStateEvent(dev, new GamepadState { buttons = 1 << (int)GamepadButton.South, leftStick = new Vector2(0.9f, 0f) });
            InputSystem.Update();
            yield return null;
            yield return null;
            Check("Mando virtual → ✕ / A se lee pulsado", Pad.Held(Pad.Btn.South), "Mando: no se lee el botón de abajo del mando virtual");
            Check($"Mando virtual → stick a la derecha ({Pad.LeftStick.x:0.00})", Pad.LeftStick.x > 0.6f, "Mando: no se lee el stick del mando virtual");
            Check("Mando virtual → el juego pasa a modo mando", Pad.Active, "Mando: al tocar el mando no se activa el modo mando");
            Pad.LastRumble = 0f;
            Pad.Rumble(0.7f, 0.2f);
            Check($"Mando virtual → vibra ({Pad.LastRumble:0.00})", Pad.LastRumble > 0.5f, "Mando: no vibra");
            InputSystem.QueueStateEvent(dev, new GamepadState());
            yield return null;

            // A partir de aquí, botones pulsados "a mano" (el mando virtual sigue, para la vibración)
            PadOn();

            // ---- 2. Menú principal (uGUI) y menú de partida (TrenchGUI) con foco ----
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 30f, "el menú");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);
            yield return PadTap(Pad.Btn.DDown);
            yield return new WaitForSeconds(0.3f);
            var es = UnityEngine.EventSystems.EventSystem.current;
            Check("Menú principal → con el mando hay un botón elegido", es != null && es.currentSelectedGameObject != null, "Mando: el menú principal no elige ningún botón");
            yield return Capture("P00_menu_principal_mando");
            // 0.99.4: la cruceta va de habitación en habitación. Estos botones los mueve Unity (no Pad):
            // se manda el mismo evento que manda su módulo de entrada con un mando de verdad.
            var route = new[]
            {
                (UnityEngine.EventSystems.MoveDirection.Down, "Personalizar"), (UnityEngine.EventSystems.MoveDirection.Right, "Opciones"),
                (UnityEngine.EventSystems.MoveDirection.Right, "Salir"), (UnityEngine.EventSystems.MoveDirection.Up, "Multijugador"),
                (UnityEngine.EventSystems.MoveDirection.Left, "Jugar"),
            };
            string start = es != null && es.currentSelectedGameObject != null ? es.currentSelectedGameObject.name : "(nada)", walked = start;
            bool routeOk = start == "Jugar";
            foreach (var (dir, room) in route)
            {
                if (es != null && es.currentSelectedGameObject != null)
                    UnityEngine.EventSystems.ExecuteEvents.Execute(es.currentSelectedGameObject, new UnityEngine.EventSystems.AxisEventData(es) { moveDir = dir }, UnityEngine.EventSystems.ExecuteEvents.moveHandler);
                yield return new WaitForSeconds(0.25f);
                string at = es != null && es.currentSelectedGameObject != null ? es.currentSelectedGameObject.name : "(nada)";
                walked += " → " + at;
                routeOk &= at == room;
            }
            Check($"Madriguera con la cruceta: {walked}", routeOk, "Mando: la cruceta no recorre bien las habitaciones");
            mm.OnPlay();
            yield return new WaitForSeconds(0.6f);
            yield return PadTap(Pad.Btn.DUp);
            yield return new WaitForSeconds(0.2f);
            string f0 = TrenchGUI.FocusKey;
            Check($"Menú de partida → foco en un botón ({TrenchGUI.NavCount} elegibles)", TrenchGUI.NavCount > 3 && f0 != null, "Mando: el menú de partida no tiene foco");
            yield return PadTap(Pad.Btn.DDown);
            yield return new WaitForSeconds(0.2f);
            Check("Menú de partida → la cruceta mueve el foco", TrenchGUI.FocusKey != f0, "Mando: la cruceta no mueve el foco del menú");
            Check("Menú de partida → no queda un botón de uGUI elegido detrás", es == null || es.currentSelectedGameObject == null, "Mando: el menú de detrás sigue elegido (se pulsarían dos botones)");
            yield return Capture("P01_menu_partida_foco");

            // ---- 3. Partida local ----
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && tm.CurrentRatId.Value != ulong.MaxValue, 40f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(1.5f);
            var rat = tm.CurrentRat;
            var menu = rat.GetComponentInChildren<WeaponsMenuUI>();
            var rb = rat.GetComponent<Rigidbody2D>();
            yield return PlaceOnFlatSpot(rat, 0.3f, 0.7f, "mando", widenIfBumpy: true);
            yield return Capture("P02_partida_mando");

            // Andar (si el sitio resulta ser un hoyo sin salida, se prueba en otra zona del mapa)
            float right = 0f, left = 0f;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (attempt > 0) yield return PlaceOnFlatSpot(rat, attempt == 1 ? 0.1f : 0.6f, attempt == 1 ? 0.4f : 0.9f, "mando (otra zona)");
                float x0 = rb.position.x;
                yield return PadStick(new Vector2(1f, 0f), 1.2f);
                right = rb.position.x - x0;
                x0 = rb.position.x;
                yield return PadStick(new Vector2(-1f, 0f), 1.2f);
                left = x0 - rb.position.x;
                if (right > 0.5f && left > 0.5f) break;
            }
            Check($"Andar → stick a la derecha avanza {right:+0.00;-0.00} u", right > 0.5f, "Mando: el stick no hace andar a la rata");
            Check($"Andar → stick a la izquierda avanza {-left:+0.00;-0.00} u", left > 0.5f, "Mando: el stick a la izquierda no anda");
            yield return Settle(rb);

            // Saltar
            float y0 = rb.position.y, top = y0;
            padPressed.Add(Pad.Btn.South);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) { top = Mathf.Max(top, rb.position.y); yield return null; }
            padPressed.Remove(Pad.Btn.South);
            Check($"Saltar → ✕ / A sube {top - y0:0.00} u", top - y0 > 0.4f, "Mando: el botón de abajo no salta");
            yield return new WaitForSeconds(1f);
            yield return Settle(rb);

            // Apuntar (analógico)
            menu.SelectedIndexNet.Value = (int)W.Bazooka;
            yield return new WaitForSeconds(0.2f);
            rat.TestSetAim(-60f);
            yield return null;
            float a0 = rat.AimDegrees;
            float t0 = Time.time;
            yield return PadStick(new Vector2(0f, 0.5f), 0.2f);
            float slow = (rat.AimDegrees - a0) / Mathf.Max(0.01f, Time.time - t0);
            rat.TestSetAim(-60f);
            yield return null;
            a0 = rat.AimDegrees;
            t0 = Time.time;
            yield return PadStick(new Vector2(0f, 1f), 0.2f);
            float fast = (rat.AimDegrees - a0) / Mathf.Max(0.01f, Time.time - t0);
            Check($"Apuntar → el stick sube la mira ({slow:0}°/s a medias, {fast:0}°/s a tope)", slow > 5f && fast > slow * 1.2f, "Mando: apuntar con el stick no va o no es más rápido a tope");

            // Arsenal: □ abre, R1 salta de grupo, ✕ elige, ○ cierra
            yield return PadTap(Pad.Btn.West);
            yield return new WaitForSeconds(0.3f);
            Check("Arsenal → □ / X lo abre", menu.IsVisible, "Mando: el botón de la izquierda no abre el arsenal");
            yield return PadTap(Pad.Btn.R1);
            yield return PadTap(Pad.Btn.R1);
            yield return new WaitForSeconds(0.2f);
            yield return Capture("P03_arsenal_mando");
            yield return PadTap(Pad.Btn.East);
            yield return new WaitForSeconds(0.2f);
            Check("Arsenal → ○ / B lo cierra", !menu.IsVisible, "Mando: el botón de la derecha no cierra el arsenal");
            yield return PadTap(Pad.Btn.West);
            yield return new WaitForSeconds(0.2f);
            yield return PadTap(Pad.Btn.South);
            yield return new WaitForSeconds(0.3f);
            Check($"Arsenal → ✕ / A elige y cierra (ahora: {menu.SelectedWeapon})", !menu.IsVisible, "Mando: elegir con el botón de abajo no cierra el arsenal");

            // Rueda de favoritas: mantener L1, stick a la derecha, soltar
            menu.SelectedIndexNet.Value = (int)W.None;
            yield return null;
            padPressed.Add(Pad.Btn.L1);
            yield return new WaitForSeconds(0.25f);
            Pad.TestLeftStick = new Vector2(0f, 1f);   // arriba = ranura 1 (la bazuca por defecto)
            yield return new WaitForSeconds(0.25f);
            Check($"Rueda → se abre con L1 y señala la ranura {menu.WheelPick + 1}", menu.WheelOpen && menu.WheelPick == 0, "Mando: la rueda no se abre o no señala con el stick");
            yield return Capture("P04_rueda_favoritas");
            padPressed.Remove(Pad.Btn.L1);
            Pad.TestLeftStick = Vector2.zero;
            yield return new WaitForSeconds(0.25f);
            int fav0 = Controls.Fav(0);
            Check($"Rueda → al soltar saca el arma de esa ranura ({menu.SelectedWeapon})", !menu.WheelOpen && (int)menu.SelectedWeapon == fav0, "Mando: al soltar la rueda no se saca el arma señalada");

            // Mira del mando: ataque aéreo
            tm.TestGiveAmmo(rat.TeamIndex.Value, W.AirStrike, 1);
            menu.SelectedIndexNet.Value = (int)W.AirStrike;
            yield return PadTap(Pad.Btn.DUp);   // un toque cualquiera: seguimos jugando con mando
            yield return new WaitForSeconds(0.3f);
            Check("Mira → sale con un arma de elegir el sitio", ScreenPointer.PadCursor && PadCursor.Wanted, "Mando: no sale la mira con el ataque aéreo");
            Vector2 c0 = ScreenPointer.Screen;
            Pad.TestRightStick = new Vector2(1f, 0.3f);
            yield return new WaitForSecondsRealtime(0.5f);
            Pad.TestRightStick = Vector2.zero;
            Vector2 c1 = ScreenPointer.Screen;
            Check($"Mira → el stick derecho la mueve {Vector2.Distance(c0, c1):0} px", c1.x - c0.x > 100f, "Mando: el stick derecho no mueve la mira");
            yield return Capture("P05_mira_mando");
            yield return PadTap(Pad.Btn.East);
            yield return new WaitForSeconds(0.5f);
            Check("Mira → ○ / B lanza el ataque aéreo", rat.FiredThisTurn, "Mando: disparar con la mira no lanza el ataque aéreo");
            int shooter = rat.TeamIndex.Value;
            bool banner = false;
            for (float t = 0f; t < 4f; t += Time.deltaTime) { banner |= TurnHUD.PassPadShowing; yield return null; }
            Check($"Vibración → las explosiones hacen vibrar ({Pad.LastRumble:0.00})", Pad.LastRumble > 0.1f, "Mando: las explosiones no hacen vibrar el mando");

            // Pasar el mando: al cambiar de equipo sale el cartel
            // (si el turno ya ha pasado al otro equipo, no se corta: el cartel sale en el suyo)
            for (float t = 0f; t < 20f && !banner; t += Time.unscaledDeltaTime)
            {
                if (tm.CurrentTeam.Value == shooter && !tm.InTransition.Value && tm.TurnTimeRemaining.Value > 0.05f) tm.TurnTimeRemaining.Value = 0.05f;
                banner = TurnHUD.PassPadShowing;
                yield return null;
            }
            Check("Pasar el mando → sale el cartel al cambiar de equipo", banner, "Mando: no sale el cartel de pasar el mando");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("P06_pasa_el_mando");
            yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue && !tm.InTransition.Value, 20f, "el turno del otro equipo");
            if (finished) yield break;

            // Cámara con el stick derecho
            var cam = CameraFollow.Instance;
            Pad.TestRightStick = new Vector2(1f, 0f);
            yield return new WaitForSecondsRealtime(0.5f);
            Pad.TestRightStick = Vector2.zero;
            Check("Cámara → el stick derecho la mueve (cámara libre)", cam != null && cam.FreeMode, "Mando: el stick derecho no mueve la cámara");
            yield return PadTap(Pad.Btn.R2);
            yield return new WaitForSeconds(0.2f);
            Check("Cámara → R2 / RT vuelve a la rata", cam != null && !cam.FreeMode, "Mando: R2 no devuelve la cámara a la rata");

            // Pausa
            yield return PadTap(Pad.Btn.Start);
            yield return new WaitForSecondsRealtime(0.3f);
            Check("Pausa → OPTIONS / START la abre", PauseMenu.IsOpen, "Mando: START no abre la pausa");
            yield return Capture("P07_pausa_mando");
            yield return PadTap(Pad.Btn.East);
            yield return new WaitForSecondsRealtime(0.3f);
            Check("Pausa → ○ / B la cierra", !PauseMenu.IsOpen, "Mando: el botón de atrás no cierra la pausa");

            // Ventana de controles con la pestaña del mando, y el modo tele
            ControlsOverlay.Open();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("P08_controles_mando");
            ControlsOverlay.Close();
            Accessibility.TvMode = true;
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("P09_modo_tele");
            Accessibility.TvMode = false;

            Pad.TestValue = null; Pad.TestLeftStick = null; Pad.TestRightStick = null;
            InputSystem.RemoveDevice(dev);
            Finish(problems.Count == 0 ? null : $"{problems.Count} comprobaciones del mando fallan");
        }
    }
}
