using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  AYUDAS DE CONTROLES (0.20): una sola línea, pequeña y semitransparente,
    ///  abajo a la izquierda y solo en TU turno. Dice lo justo para lo que
    ///  estás haciendo ahora mismo (sin arma, apuntando, arma de clic, colgado
    ///  de la cuerda, ya has disparado...). Se va atenuando con los turnos que
    ///  llevas jugados y se apaga del todo en Opciones ("Ayudas de controles",
    ///  PlayerPrefs <c>opt_hints</c>). La añade <see cref="CameraFollow"/>.
    /// </summary>
    public class ControlHints : MonoBehaviour
    {
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt("opt_hints", 1) == 1;
            set => PlayerPrefs.SetInt("opt_hints", value ? 1 : 0);
        }

        private GUIStyle style;
        private float builtScale = -1f;
        private bool wasMyTurn;

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: ControlHints.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (FinalCut.Active) return;   // 0.99.13: el golpe final, limpio
            if (Event.current.type != EventType.Repaint || !Enabled) return;
            var tm = NetworkTurnManager.Instance;
            if (tm == null || tm.GameEnded.Value || tm.InTransition.Value || Ratms.UI.PauseMenu.IsOpen) return;
            var rat = tm.CurrentRat;
            bool myTurn = rat != null && rat.IsOwner && rat.CanControlNow;

            // Cuántos turnos llevas (para ir atenuando la ayuda poco a poco).
            if (myTurn && !wasMyTurn) PlayerPrefs.SetInt("hint_turns", PlayerPrefs.GetInt("hint_turns", 0) + 1);
            wasMyTurn = myTurn;
            if (!myTurn) return;

            var menu = rat.GetComponentInChildren<WeaponsMenuUI>();
            if (menu != null && menu.IsOpen) return;   // el arsenal ya explica lo suyo

            // 0.95: la frase solo se rehace cuando cambia algo de lo que dice (antes, en cada dibujo)
            var rope = rat.GetComponent<NetworkNinjaRope>();
            bool roped = rope != null && rope.IsAttached;
            bool kami = rat.TryGetComponent<NetworkTrenchArsenal>(out var ars) && ars.KamikazeRun, bomb = kami || rat.FiredThisTurn && NetworkGadget.ActiveRatBombOf(rat.NetworkObjectId) != null;
            var key = (roped, rat.FiredThisTurn, bomb, menu != null ? (int)menu.SelectedWeapon : -1, Ratms.UI.Loc.English, Ratms.UI.Controls.Version * 2 + (Ratms.UI.Pad.Active ? 1 : 0));
            if (hintText == null || !key.Equals(hintKey))
            {
                hintKey = key;
                hintText = Ratms.UI.Pad.Active ? PadHintFor(rat, menu) : Ratms.UI.Controls.Explain(HintFor(rat, menu));   // 0.30: con las teclas que tenga puestas · 0.96: o los botones del mando
            }
            string text = hintText;
            if (string.IsNullOrEmpty(text)) return;

            float scale = Mathf.Max(0.6f, Screen.height / 1080f) * Ratms.UI.Accessibility.HudScale;   // 0.96: modo tele
            Ensure(scale);
            float turns = PlayerPrefs.GetInt("hint_turns", 0);
            float alpha = Mathf.Lerp(1f, 0.78f, Mathf.Clamp01(turns / 40f));   // 0.99.20: se lee siempre (antes bajaba a 0,32)
            if (text != wideFor || !Mathf.Approximately(wideScale, scale)) { wideFor = text; wideScale = scale; wide = style.CalcSize(new GUIContent(text)).x; }
            var r = new Rect(24f * scale, Screen.height - 38f * scale, wide + 4f, 28f * scale);
            var plate = new Rect(12f * scale, r.y - 1f * scale, wide + 26f * scale, 31f * scale);
            Ratms.UI.Flat.Fill(plate, new Color(0.1f, 0.09f, 0.13f, 0.72f * alpha));
            Ratms.UI.Flat.Fill(new Rect(plate.x, plate.y, 4f * scale, plate.height), new Color(0.85f, 0.2f, 0.17f, alpha));
            style.normal.textColor = new Color(1f, 0.96f, 0.86f, alpha);
            GUI.Label(r, text, style);
        }

        private string hintText, wideFor; private float wide, wideScale;
        private (bool, bool, bool, int, bool, int) hintKey;

        /// <summary>0.96: las mismas ayudas, pero con los botones del mando.</summary>
        private static bool Running(NetworkPlayerMovement rat) => rat.TryGetComponent<NetworkTrenchArsenal>(out var a) && a.KamikazeRun;   // 0.99.27
        private static string PadHintFor(NetworkPlayerMovement rat, WeaponsMenuUI menu)
        {
            string B(Ratms.UI.Controls.Act a) => Ratms.UI.Controls.PadShort(a);
            var A = Ratms.UI.Controls.Act.Fire;
            string fire = B(A), jump = B(Ratms.UI.Controls.Act.Jump), arsenal = B(Ratms.UI.Controls.Act.Arsenal);
            var rope = rat.GetComponent<NetworkNinjaRope>();
            if (rope != null && rope.IsAttached)
                return Ratms.UI.Loc.F("Stick: balancearte, subir y bajar  ·  {0}: soltarte", jump);
            if (Running(rat)) return Ratms.UI.Loc.F("¡Corre hacia ellas!  ·  {0}: reventar ya", fire);
            if (rat.FiredThisTurn)
                return NetworkGadget.ActiveRatBombOf(rat.NetworkObjectId) != null
                    ? Ratms.UI.Loc.F("{0}: ¡revienta la rata-bomba!", fire)
                    : Ratms.UI.Loc.T("Ya has usado tu arma: ¡corre a cubrirte!");
            var w = menu != null ? menu.SelectedWeapon : WeaponsMenuUI.WeaponId.None;
            if (w == WeaponsMenuUI.WeaponId.None)
                return Ratms.UI.Loc.F("{0}: arsenal  ·  {1} (mantener): rueda  ·  Stick: andar  ·  {2}: saltar (dos veces: voltereta)  ·  Stick der.: cámara",
                                      arsenal, B(Ratms.UI.Controls.Act.Wheel), jump);
            if (WeaponsMenuUI.ClickTargeted(w))
                return Ratms.UI.Loc.F("Stick der.: mover la mira  ·  {0}: elegir el sitio  ·  {1}: vista general", fire, B(Ratms.UI.Controls.Act.Overview));
            if (Riding(rat, out bool worm, out bool gun))
                return worm ? Ratms.UI.Loc.T("Stick: dirigir el gusano")
                            : Ratms.UI.Loc.F(gun ? "Stick: volar y apuntar  ·  {0}: mantén para disparar" : "Stick: volar y apuntar  ·  {0}: soltar la granada", fire);
            if (w == WeaponsMenuUI.WeaponId.Jetpack)
                return Ratms.UI.Loc.F("{0}: mantén para volar  ·  Stick: dirigir  ·  {1}: cambiar de arma", fire, arsenal);
            string kb = HintFor(rat, menu);   // la frase de disparar, cambiando ESPACIO por el botón
            int cut = kb.IndexOf("ESPACIO", System.StringComparison.Ordinal);
            if (cut < 0) cut = kb.IndexOf("SPACE", System.StringComparison.Ordinal);
            string firePart = cut >= 0 ? kb.Substring(cut) : kb;
            int end = firePart.IndexOf("  ·  ", System.StringComparison.Ordinal);
            if (end > 0) firePart = firePart.Substring(0, end);
            firePart = firePart.Replace("ESPACIO", fire).Replace("SPACE", fire);
            bool noAim = w == WeaponsMenuUI.WeaponId.Dynamite || w == WeaponsMenuUI.WeaponId.Mine || w == WeaponsMenuUI.WeaponId.RatBomb;
            return (noAim ? "" : Ratms.UI.Loc.T("Stick ↑↓: apuntar") + "  ·  ") + firePart + "  ·  " + Ratms.UI.Loc.F("{0}: cambiar de arma", arsenal);
        }

        /// <summary>0.99.6: ¿va en el gusano o pilota el helicóptero?</summary>
        private static bool Riding(NetworkPlayerMovement rat, out bool worm, out bool gun)
        {
            var trench = rat.GetComponent<NetworkTrenchArsenal>();
            byte heli = trench != null ? trench.HeliMode.Value : (byte)0;
            worm = rat.WormOn.Value; gun = heli == 2;
            return worm || heli != 0;
        }

        private static string HintFor(NetworkPlayerMovement rat, WeaponsMenuUI menu)
        {
            string T(string s) => Ratms.UI.Loc.T(s);
            if (Riding(rat, out bool worm, out bool gun))
                return worm ? T("← → y W/S: dirigir el gusano (en el aire solo caes)")
                            : gun ? T("← →: volar  ·  W/S: apuntar  ·  ESPACIO: mantén para disparar") : T("← →: volar  ·  W/S: apuntar  ·  ESPACIO: soltar la granada");
            var rope = rat.GetComponent<NetworkNinjaRope>();
            if (rope != null && rope.IsAttached)
                return T("← →: balancearte  ·  W/S: subir y bajar  ·  ESPACIO o ↑: soltarte");
            if (Running(rat)) return T("← →: ¡corre hacia ellas!  ·  ESPACIO: reventar ya");
            if (rat.FiredThisTurn)
                return NetworkGadget.ActiveRatBombOf(rat.NetworkObjectId) != null
                    ? T("ESPACIO: ¡revienta la rata-bomba!")
                    : T("Ya has usado tu arma: ¡corre a cubrirte!");

            var w = menu != null ? menu.SelectedWeapon : WeaponsMenuUI.WeaponId.None;
            if (w == WeaponsMenuUI.WeaponId.None)
                return T("TAB o 1-0: armas  ·  ← →: andar  ·  ↑: saltar (dos veces: voltereta)  ·  clic derecho: mover la cámara");
            if (WeaponsMenuUI.ClickTargeted(w))
                return T("Clic: elegir el sitio  ·  clic derecho y arrastrar: mirar lejos  ·  V: vista general");
            if (w == WeaponsMenuUI.WeaponId.Jetpack)
                return T("ESPACIO: mantén para volar  ·  ← →: dirigir  ·  TAB: cambiar de arma");   // 0.84
            bool charge = w == WeaponsMenuUI.WeaponId.Bazooka || w == WeaponsMenuUI.WeaponId.Grenade || w == WeaponsMenuUI.WeaponId.ClusterBomb
                          || NetworkTrenchArsenal.UsesTrajectory(w);
            bool hold = w == WeaponsMenuUI.WeaponId.Flamethrower;
            string fire = charge ? T("ESPACIO: mantén para cargar, suelta para disparar")
                        : hold ? T("ESPACIO: mantén para echar fuego")
                        : w == WeaponsMenuUI.WeaponId.WaterGun ? T("ESPACIO: mantén para echar agua")
                        : w == WeaponsMenuUI.WeaponId.Dynamite ? T("ESPACIO: soltarla y ¡a correr!")
                        : w == WeaponsMenuUI.WeaponId.Rope ? T("ESPACIO: lanzar la cuerda")
                        : w == WeaponsMenuUI.WeaponId.Bat ? T("ESPACIO: batazo")
                        : w == WeaponsMenuUI.WeaponId.Bayonet ? T("ESPACIO: estocada")
                        : w == WeaponsMenuUI.WeaponId.Shovel ? T("ESPACIO: cavar")
                        : w == WeaponsMenuUI.WeaponId.Mine ? T("ESPACIO: dejar la mina")
                        : w == WeaponsMenuUI.WeaponId.RatBomb ? T("ESPACIO: soltar la rata-bomba")
                        : w == WeaponsMenuUI.WeaponId.HeliGrenade || w == WeaponsMenuUI.WeaponId.HeliGun ? T("ESPACIO: llamar al helicóptero")
                        : w == WeaponsMenuUI.WeaponId.Worm ? T("ESPACIO: llamar al gusano")
                        : w == WeaponsMenuUI.WeaponId.Vacuum ? T("ESPACIO: aspirar y escupir")
                        : w == WeaponsMenuUI.WeaponId.Rod ? T("ESPACIO: lanzar el anzuelo")
                        : T("ESPACIO: disparar");
            bool noAim = w == WeaponsMenuUI.WeaponId.Dynamite || w == WeaponsMenuUI.WeaponId.Mine || w == WeaponsMenuUI.WeaponId.RatBomb;
            noAim |= w == WeaponsMenuUI.WeaponId.HeliGrenade || w == WeaponsMenuUI.WeaponId.HeliGun || w == WeaponsMenuUI.WeaponId.Worm;
            string aim = noAim ? "" : T("W/S: apuntar") + "  ·  ";
            return aim + fire + "  ·  " + T("TAB: cambiar de arma");
        }

        private void Ensure(float scale)
        {
            if (style != null && Mathf.Approximately(builtScale, scale)) return;
            builtScale = scale;
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(18 * scale), wordWrap = false, clipping = TextClipping.Overflow };
            style.font = Ratms.UI.Flat.Body.font;
        }
    }
}
