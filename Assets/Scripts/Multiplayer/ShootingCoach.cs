using UnityEngine;
using Ctl = Ratms.UI.Controls;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — INSTRUCTOR DE TIRO para los que empiezan. En tu turno, con un
    ///  arma en la mano, enseña junto a la rata los PASOS de esa arma con teclas
    ///  grandes (las que tengas puestas) y resalta el paso en el que estás:
    ///   · Armas de carga (bazuca, granada...): 1) W/S apunta  2) MANTÉN ESPACIO
    ///     (barra de fuerza)  3) SUELTA.
    ///   · Mantener (lanzallamas, pistola de agua): MANTÉN ESPACIO.
    ///   · Clic (ataque aéreo, teletransporte...): mueve el ratón y HAZ CLIC (con
    ///     un aro que late donde apuntas).
    ///   · Al instante: W/S apunta y PULSA ESPACIO. · Soltar (dinamita): PULSA y ¡CORRE!
    ///  Además pinta una FLECHA amarilla que sale de la rata hacia donde apuntas.
    ///  Cada TIPO de arma deja de explicarse cuando ya la has usado 3 veces
    ///  (PlayerPrefs "coach_tipo"). Se apaga con la opción de ayudas (opt_hints).
    /// </summary>
    public class ShootingCoach : MonoBehaviour
    {
        private enum Kind { None, Charge, Hold, Click, Instant, Drop }

        private static ShootingCoach instance;
        private LineRenderer arrow, head;
        private bool aimedThisTurn, wasFired;
        private Kind lastKind;
        private int lastTurnFrame;
        private GUIStyle key, txt;
        private float builtScale = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("[InstructorDeTiro]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ShootingCoach>();
        }

        private static Kind KindOf(W w)
        {
            if (w == W.None || w == W.Rope || w == W.SelectRat) return Kind.None;
            if (WeaponsMenuUI.ClickTargeted(w)) return Kind.Click;
            if (w == W.Flamethrower || w == W.WaterGun || w == W.Jetpack) return Kind.Hold;
            if (w == W.Bazooka || w == W.Grenade || w == W.ClusterBomb || NetworkTrenchArsenal.UsesTrajectory(w)) return Kind.Charge;
            if (w == W.Dynamite || w == W.Mine || w == W.RatBomb || w == W.RabidRat || w == W.GrannyRat || w == W.StinkRat
                || w == W.Mole || w == W.Stampede || w == W.Cart || w == W.Worm || w == W.HeliGrenade || w == W.HeliGun) return Kind.Drop;
            return Kind.Instant;
        }

        /// <summary>Las pruebas automáticas usan las preferencias de este PC: no deben "enseñar" al instructor.</summary>
        private static readonly bool InTest = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ratmsAutoTest") >= 0;

        /// <summary>Solo en la prueba de menús (U05b) se ve el instructor.</summary>
        public static bool ShowInTest;
        private static string Pref(Kind k) => "coach_" + k;
        private static bool Learned(Kind k) => PlayerPrefs.GetInt(Pref(k), 0) >= 3;

        private bool TryContext(out NetworkPlayerMovement rat, out W weapon, out Kind kind)
        {
            rat = null; weapon = W.None; kind = Kind.None;
            if (!ControlHints.Enabled || (InTest && !ShowInTest)) return false;   // en las pruebas tapaba las capturas
            var tm = NetworkTurnManager.Instance;
            if (tm == null || tm.GameEnded.Value || tm.InTransition.Value || Ratms.UI.PauseMenu.IsOpen) return false;
            rat = tm.CurrentRat;
            if (rat == null || !rat.IsOwner || !rat.CanControlNow) return false;
            var menu = rat.GetComponentInChildren<WeaponsMenuUI>();
            if (menu == null || menu.IsOpen) return false;
            weapon = menu.SelectedWeapon;
            kind = KindOf(weapon);
            return kind != Kind.None;
        }

        private void LateUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: ShootingCoach.LateUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            bool on = TryContext(out var rat, out var w, out var kind) && !rat.FiredThisTurn && !Learned(kind);
            // ¿Ha disparado? Cuenta como un uso de ese tipo de arma.
            if (rat != null && rat.FiredThisTurn && !wasFired && lastKind != Kind.None && !InTest)
                PlayerPrefs.SetInt(Pref(lastKind), PlayerPrefs.GetInt(Pref(lastKind), 0) + 1);
            wasFired = rat != null && rat.FiredThisTurn;
            if (rat == null || !rat.CanControlNow) aimedThisTurn = false;
            lastKind = kind;
            if (Ctl.Held(Ctl.Act.AimUp) || Ctl.Held(Ctl.Act.AimDown)) aimedThisTurn = true;

            // Flecha de apuntado
            bool showArrow = on && kind != Kind.Click && kind != Kind.Drop;
            if (showArrow && arrow == null) { arrow = MakeLine(0.07f); head = MakeLine(0.07f); }
            if (arrow != null) { arrow.enabled = showArrow; head.enabled = showArrow; }
            if (!showArrow) return;
            var h = rat.GetComponent<NetworkHealth>();
            Vector2 o = h != null ? h.BodyCenter : (Vector2)rat.transform.position;
            Vector2 d = rat.WeaponForwardPublic;
            float pulse = 1.6f + Mathf.Sin(Time.time * 6f) * 0.12f;
            Vector2 a = o + d * 0.55f, b = o + d * pulse;
            arrow.SetPosition(0, a); arrow.SetPosition(1, b);
            Vector2 side = new Vector2(-d.y, d.x) * 0.22f;
            head.positionCount = 3;
            head.SetPosition(0, b - d * 0.3f + side); head.SetPosition(1, b); head.SetPosition(2, b - d * 0.3f - side);
        }

        private static LineRenderer MakeLine(float width)
        {
            var go = new GameObject("FlechaApuntado");
            DontDestroyOnLoad(go);
            var lr = go.AddComponent<LineRenderer>();
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startWidth = lr.endWidth = width;
            lr.startColor = new Color(1f, 0.9f, 0.3f, 0.35f); lr.endColor = new Color(1f, 0.9f, 0.3f, 0.95f);
            lr.positionCount = 2;
            lr.sortingOrder = 450;
            lr.useWorldSpace = true;
            return lr;
        }

        // ==============================================================
        //  PANEL DE PASOS (junto a la rata)
        // ==============================================================
        private void Ensure(float s)
        {
            if (key != null && Mathf.Approximately(s, builtScale)) return;
            builtScale = s;
            key = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(18 * s), fontStyle = FontStyle.Bold, font = Ratms.UI.TrenchGUI.Stencil };
            key.normal.background = Texture2D.whiteTexture;
            key.normal.textColor = new Color(0.12f, 0.1f, 0.08f);
            txt = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(17 * s), font = Ratms.UI.TrenchGUI.Typewriter, wordWrap = false };
        }

        private static string K(Ctl.Act a) => Ctl.KeyName(Ctl.Key(a, 0));

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: ShootingCoach.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (FinalCut.Active) return;   // 0.99.13: el golpe final, limpio
            if (Event.current.type != EventType.Repaint) return;
            if (!TryContext(out var rat, out var w, out var kind) || rat.FiredThisTurn || Learned(kind)) return;
            var cam = Camera.main;
            var h = rat.GetComponent<NetworkHealth>();
            if (cam == null || h == null) return;
            float s = Mathf.Max(0.65f, Screen.height / 1080f);
            Ensure(s);

            bool charging = Ctl.Held(Ctl.Act.Fire);
            // Los pasos de este tipo de arma: (teclas, texto, ¿es el paso actual?)
            var steps = new System.Collections.Generic.List<(string keys, string text, bool now)>();
            string T(string x) => Ratms.UI.Loc.T(x);
            switch (kind)
            {
                case Kind.Charge:
                    steps.Add((K(Ctl.Act.AimUp) + " " + K(Ctl.Act.AimDown), T("APUNTA (mira la flecha)"), !aimedThisTurn && !charging));
                    steps.Add((K(Ctl.Act.Fire), T("MANTÉN para cargar fuerza"), aimedThisTurn && !charging));
                    steps.Add((K(Ctl.Act.Fire), T("¡SUELTA para disparar!"), charging));
                    break;
                case Kind.Hold:
                    steps.Add((K(Ctl.Act.AimUp) + " " + K(Ctl.Act.AimDown), T("APUNTA (mira la flecha)"), !aimedThisTurn && !charging));
                    steps.Add((K(Ctl.Act.Fire), T("MANTÉN pulsado: sale sin parar"), !(!aimedThisTurn && !charging)));
                    break;
                case Kind.Click:
                    steps.Add((T("RATÓN"), T("Mueve el ratón hasta el objetivo"), true));
                    steps.Add((T("CLIC"), T("HAZ CLIC para lanzarlo ahí"), true));
                    steps.Add((T("CLIC DCHO"), T("arrastra para mirar lejos"), false));
                    break;
                case Kind.Instant:
                    steps.Add((K(Ctl.Act.AimUp) + " " + K(Ctl.Act.AimDown), T("APUNTA (mira la flecha)"), !aimedThisTurn));
                    steps.Add((K(Ctl.Act.Fire), T("PULSA para usarla"), aimedThisTurn));
                    break;
                case Kind.Drop:
                    steps.Add((K(Ctl.Act.Fire), T("PULSA para soltarla"), true));
                    steps.Add((K(Ctl.Act.Left) + " " + K(Ctl.Act.Right), T("¡y CORRE a cubrirte!"), false));
                    break;
            }

            Vector3 sp = cam.WorldToScreenPoint(h.BodyCenter + Vector2.up * 1.6f);
            if (sp.z < 0f) return;
            float rowH = 34f * s, w0 = 380f * s;
            float x = Mathf.Clamp(sp.x + 60f * s, 10f, Screen.width - w0 - 10f);
            float y = Mathf.Clamp(Screen.height - sp.y - steps.Count * rowH * 0.5f, 10f, Screen.height - steps.Count * rowH - 60f * s);
            var c0 = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(x - 8f * s, y - 30f * s, w0, steps.Count * rowH + 38f * s), Texture2D.whiteTexture);
            GUI.color = c0;
            txt.normal.textColor = new Color(1f, 0.85f, 0.4f);
            GUI.Label(new Rect(x, y - 28f * s, w0, 24f * s), WeaponsMenuUI.ShortName(w).ToUpperInvariant() + "  ·  " + T("cómo se usa"), txt);
            for (int i = 0; i < steps.Count; i++)
            {
                var (keys, text, now) = steps[i];
                float ry = y + i * rowH;
                float blink = now ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 8f) : 0.45f;
                float kw = Mathf.Max(60f * s, keys.Length * 16f * s);
                GUI.color = now ? new Color(1f, 0.85f, 0.35f, blink) : new Color(0.8f, 0.78f, 0.7f, 0.6f);
                GUI.Box(new Rect(x, ry + 2f * s, kw, rowH - 6f * s), keys, key);
                GUI.color = c0;
                txt.normal.textColor = now ? new Color(1f, 1f, 1f, 1f) : new Color(0.8f, 0.78f, 0.72f, 0.75f);
                GUI.Label(new Rect(x + kw + 10f * s, ry, w0 - kw - 14f * s, rowH), (i + 1) + ". " + text, txt);
            }
            // Barra de fuerza mientras se carga
            if (kind == Kind.Charge && charging)
            {
                float f = Mathf.PingPong(Time.unscaledTime * 0.9f, 1f);
                var bz = rat.GetComponent<NetworkBazooka>();
                var gr = rat.GetComponent<NetworkGrenadeThrower>();
                if (bz != null && bz.IsCharging) f = Mathf.Clamp01(bz.CurrentForce / 22f);
                else if (gr != null && gr.IsCharging) f = Mathf.Clamp01(gr.CurrentForce / 16f);
                var bar = new Rect(x, y + steps.Count * rowH + 2f * s, w0 - 16f * s, 10f * s);
                GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(bar, Texture2D.whiteTexture);
                GUI.color = Color.Lerp(new Color(0.4f, 1f, 0.4f), new Color(1f, 0.3f, 0.2f), f);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * f, bar.height), Texture2D.whiteTexture);
                GUI.color = c0;
            }
            // Aro que late en el ratón (armas de clic)
            if (kind == Kind.Click)
            {
                Vector2 m = Event.current.mousePosition;
                float r = (22f + 6f * Mathf.Sin(Time.unscaledTime * 7f)) * s;
                GUI.color = new Color(1f, 0.9f, 0.3f, 0.8f);
                for (int k = 0; k < 24; k++)
                {
                    float ang = k / 24f * Mathf.PI * 2f;
                    GUI.DrawTexture(new Rect(m.x + Mathf.Cos(ang) * r - 2f, m.y + Mathf.Sin(ang) * r - 2f, 4f, 4f), Texture2D.whiteTexture);
                }
                GUI.color = c0;
            }
        }
    }
}
