using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Ratms.UI
{
    /// <summary>
    ///  0.96 — EL MANDO. Lee el mando con el Input System (PS4, Xbox y cualquier
    ///  mando que Windows reconozca como "gamepad") y, si es un mando raro que
    ///  solo sale como "joystick" (el de Stadia, por ejemplo), con los botones
    ///  que el jugador le haya enseñado en Opciones → Controles → Configurar mando.
    ///
    ///  Todo el juego sigue preguntando a <see cref="Controls"/>; Controls pregunta
    ///  también aquí. Los botones se nombran por su POSICIÓN (abajo, derecha...),
    ///  como en el Input System, y cada mando les pone su dibujo (✕ ○ □ △ o A B X Y).
    ///
    ///  <see cref="Active"/> dice si lo último que se ha tocado es el mando: con él
    ///  las ayudas enseñan botones del mando, los menús se recorren con foco y las
    ///  armas de "elegir el sitio" sacan un cursor que se mueve con el stick derecho.
    /// </summary>
    public static class Pad
    {
        public enum Btn
        {
            None,
            South, East, West, North,          // ✕ ○ □ △  /  A B X Y
            L1, R1, L2, R2, L3, R3,
            Start, Select,
            DUp, DDown, DLeft, DRight,
            LUp, LDown, LLeft, LRight,         // stick izquierdo empujado
            RUp, RDown, RLeft, RRight,         // stick derecho empujado
        }
        public const int BtnCount = (int)Btn.RRight + 1;

        // ------------------------------------------------------------------
        //  Estado por fotograma
        // ------------------------------------------------------------------
        private static readonly float[] val = new float[BtnCount];
        private static readonly bool[] held = new bool[BtnCount], prev = new bool[BtnCount];
        private static readonly float[] heldSince = new float[BtnCount], lastRepeat = new float[BtnCount];
        private static int frame = -1;
        private static bool active;
        private static Vector2 leftStick, rightStick;

        /// <summary>Para las pruebas automáticas: si no es null, el mando "pulsa" esto en vez de leer el de verdad.</summary>
        public static System.Func<Btn, float> TestValue;
        public static Vector2? TestLeftStick, TestRightStick;

        /// <summary>¿Hay algún mando conectado?</summary>
        public static bool Connected => TestValue != null || Gamepad.current != null || GenericJoystick != null;

        /// <summary>true si lo último que se ha tocado es el mando (y no el teclado o el ratón).</summary>
        public static bool Active { get { Tick(); return active; } }

        public static Vector2 LeftStick { get { Tick(); return leftStick; } }
        public static Vector2 RightStick { get { Tick(); return rightStick; } }

        public static bool Held(Btn b) { Tick(); return b != Btn.None && held[(int)b]; }
        public static bool Down(Btn b) { Tick(); return b != Btn.None && held[(int)b] && !prev[(int)b]; }
        public static bool Up(Btn b) { Tick(); return b != Btn.None && !held[(int)b] && prev[(int)b]; }
        public static float Value(Btn b) { Tick(); return b == Btn.None ? 0f : val[(int)b]; }

        /// <summary>Como <see cref="Down"/> pero, si se mantiene, se repite (para moverse por menús).</summary>
        public static bool DownRepeat(Btn b)
        {
            Tick();
            if (b == Btn.None || !held[(int)b]) return false;
            int i = (int)b;
            if (!prev[i]) return true;
            float now = Time.unscaledTime;
            if (now - heldSince[i] < 0.38f || now - lastRepeat[i] < 0.11f) return false;
            lastRepeat[i] = now;
            return true;
        }

        /// <summary>¿Se ha pulsado este fotograma cualquier botón del mando? (para "pulsa un botón")</summary>
        public static Btn AnyDown()
        {
            Tick();
            for (int i = 1; i < BtnCount; i++) if (held[i] && !prev[i]) return (Btn)i;
            return Btn.None;
        }

        private static void Tick()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            System.Array.Copy(held, prev, BtnCount);
            Read();
            float now = Time.unscaledTime;
            bool touched = false;
            for (int i = 1; i < BtnCount; i++)
            {
                bool h = val[i] > 0.5f;
                if (h && !prev[i]) { heldSince[i] = now; lastRepeat[i] = now; touched = true; }
                held[i] = h;
            }
            if (leftStick.sqrMagnitude > 0.25f || rightStick.sqrMagnitude > 0.25f) touched = true;

            // ¿Teclado o ratón? Entonces ya no "manda" el mando.
            bool kbm = false;
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) kbm = true;
            var mouse = Mouse.current;
            // Movimiento DE VERDAD del ratón (su delta), no saltos de posición al cambiar de escena o de ventana
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame
                                  || mouse.scroll.ReadValue().sqrMagnitude > 0.01f || mouse.delta.ReadValue().sqrMagnitude > 36f)) kbm = true;

            if (touched && !active) { active = true; Changed?.Invoke(); }
            else if (kbm && !touched && active) { active = false; Changed?.Invoke(); }
        }

        /// <summary>Salta cuando se pasa de teclado a mando o al revés.</summary>
        public static event System.Action Changed;

        private static void Read()
        {
            System.Array.Clear(val, 0, BtnCount);
            leftStick = rightStick = Vector2.zero;
            if (TestValue != null)
            {
                for (int i = 1; i < BtnCount; i++) val[i] = TestValue((Btn)i);
                leftStick = TestLeftStick ?? new Vector2(val[(int)Btn.LRight] - val[(int)Btn.LLeft], val[(int)Btn.LUp] - val[(int)Btn.LDown]);
                rightStick = TestRightStick ?? new Vector2(val[(int)Btn.RRight] - val[(int)Btn.RLeft], val[(int)Btn.RUp] - val[(int)Btn.RDown]);
                FillStickDirections();
                return;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                val[(int)Btn.South] = g.buttonSouth.ReadValue();
                val[(int)Btn.East] = g.buttonEast.ReadValue();
                val[(int)Btn.West] = g.buttonWest.ReadValue();
                val[(int)Btn.North] = g.buttonNorth.ReadValue();
                val[(int)Btn.L1] = g.leftShoulder.ReadValue();
                val[(int)Btn.R1] = g.rightShoulder.ReadValue();
                val[(int)Btn.L2] = g.leftTrigger.ReadValue();
                val[(int)Btn.R2] = g.rightTrigger.ReadValue();
                val[(int)Btn.L3] = g.leftStickButton.ReadValue();
                val[(int)Btn.R3] = g.rightStickButton.ReadValue();
                val[(int)Btn.Start] = g.startButton.ReadValue();
                val[(int)Btn.Select] = g.selectButton.ReadValue();
                val[(int)Btn.DUp] = g.dpad.up.ReadValue();
                val[(int)Btn.DDown] = g.dpad.down.ReadValue();
                val[(int)Btn.DLeft] = g.dpad.left.ReadValue();
                val[(int)Btn.DRight] = g.dpad.right.ReadValue();
                leftStick = DeadZone(g.leftStick.ReadValue());
                rightStick = DeadZone(g.rightStick.ReadValue());
                FillStickDirections();
                return;
            }
            var j = GenericJoystick;
            if (j != null && GenericMap.Count > 0)
            {
                for (int i = 1; i < BtnCount; i++) val[i] = GenericRead(j, (Btn)i);
                leftStick = DeadZone(new Vector2(val[(int)Btn.LRight] - val[(int)Btn.LLeft], val[(int)Btn.LUp] - val[(int)Btn.LDown]));
                rightStick = DeadZone(new Vector2(val[(int)Btn.RRight] - val[(int)Btn.RLeft], val[(int)Btn.RUp] - val[(int)Btn.RDown]));
                FillStickDirections();
            }
        }

        private static Vector2 DeadZone(Vector2 v)
        {
            float m = v.magnitude;
            if (m < 0.2f) return Vector2.zero;
            return v / m * Mathf.Clamp01((m - 0.2f) / 0.75f);
        }

        /// <summary>Los sticks también cuentan como "botones" de dirección (para menús y para andar).</summary>
        private static void FillStickDirections()
        {
            val[(int)Btn.LLeft] = Mathf.Max(0f, -leftStick.x) * 1.25f;
            val[(int)Btn.LRight] = Mathf.Max(0f, leftStick.x) * 1.25f;
            val[(int)Btn.LUp] = Mathf.Max(0f, leftStick.y) * 1.25f;
            val[(int)Btn.LDown] = Mathf.Max(0f, -leftStick.y) * 1.25f;
            val[(int)Btn.RLeft] = Mathf.Max(0f, -rightStick.x) * 1.25f;
            val[(int)Btn.RRight] = Mathf.Max(0f, rightStick.x) * 1.25f;
            val[(int)Btn.RUp] = Mathf.Max(0f, rightStick.y) * 1.25f;
            val[(int)Btn.RDown] = Mathf.Max(0f, -rightStick.y) * 1.25f;
        }

        // ------------------------------------------------------------------
        //  Mandos genéricos (Stadia y compañía): botones aprendidos
        // ------------------------------------------------------------------
        /// <summary>Un joystick que no es "gamepad" (si no hay gamepad de verdad).</summary>
        public static Joystick GenericJoystick => Gamepad.current == null ? Joystick.current : null;

        /// <summary>Qué control del joystick es cada botón (ruta del control y signo, para ejes).</summary>
        private static readonly Dictionary<Btn, (string path, float sign, float rest)> GenericMap = LoadGeneric();

        private static Dictionary<Btn, (string, float, float)> LoadGeneric()
        {
            var d = new Dictionary<Btn, (string, float, float)>();
            string s = PlayerPrefs.GetString("pad_generic", "");
            foreach (var part in s.Split('|'))
            {
                var f = part.Split(';');
                if (f.Length != 4 || !System.Enum.TryParse(f[0], out Btn b)) continue;
                d[b] = (f[1], float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(f[3], System.Globalization.CultureInfo.InvariantCulture));
            }
            return d;
        }

        private static void SaveGeneric()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in GenericMap)
                sb.Append(kv.Key).Append(';').Append(kv.Value.path).Append(';')
                  .Append(kv.Value.sign.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(';')
                  .Append(kv.Value.rest.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('|');
            PlayerPrefs.SetString("pad_generic", sb.ToString());
            PlayerPrefs.Save();
        }

        public static bool GenericConfigured => GenericMap.Count >= 6;

        private static float GenericRead(Joystick j, Btn b)
        {
            if (!GenericMap.TryGetValue(b, out var m)) return 0f;
            var c = j.TryGetChildControl(m.path);
            if (c is ButtonControl bc) return bc.ReadValue();
            if (c is AxisControl ac) return Mathf.Clamp01((ac.ReadValue() - m.rest) * m.sign);
            return 0f;
        }

        // Aprendizaje: se guarda el reposo de todos los ejes y se busca el control que más se mueve.
        private static Dictionary<string, float> learnRest;

        /// <summary>Empieza a aprender un botón (llamar una vez, con el mando quieto).</summary>
        public static void LearnBegin()
        {
            learnRest = new Dictionary<string, float>();
            var j = Joystick.current;
            if (j == null) return;
            foreach (var c in j.allControls)
                if (c is AxisControl ac && !(c is ButtonControl)) learnRest[RelPath(j, c)] = ac.ReadValue();
        }

        /// <summary>Mira si se ha pulsado algo para <paramref name="b"/>; si sí, lo guarda y devuelve true.</summary>
        public static bool LearnPoll(Btn b)
        {
            var j = Joystick.current;
            if (j == null || learnRest == null) return false;
            foreach (var c in j.allControls)
            {
                if (c.synthetic || c.noisy) continue;
                string p = RelPath(j, c);
                if (c is ButtonControl bc)
                {
                    if (bc.wasPressedThisFrame && !UsedByOther(b, p)) { GenericMap[b] = (p, 1f, 0f); SaveGeneric(); return true; }
                }
                else if (c is AxisControl ac && learnRest.TryGetValue(p, out float rest))
                {
                    float d = ac.ReadValue() - rest;
                    if (Mathf.Abs(d) > 0.6f && !UsedByOther(b, p, Mathf.Sign(d)))
                    {
                        GenericMap[b] = (p, Mathf.Sign(d) / Mathf.Max(0.3f, Mathf.Abs(d)), rest);
                        SaveGeneric();
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool UsedByOther(Btn b, string path, float sign = 1f)
        {
            foreach (var kv in GenericMap)
                if (kv.Key != b && kv.Value.path == path && Mathf.Sign(kv.Value.sign) == sign) return true;
            return false;
        }

        public static void ForgetGeneric() { GenericMap.Clear(); PlayerPrefs.DeleteKey("pad_generic"); }

        private static string RelPath(InputDevice d, InputControl c) => c.path.Substring(d.path.Length + 1);

        // ------------------------------------------------------------------
        //  Vibración
        // ------------------------------------------------------------------
        public static bool RumbleOn
        {
            get => PlayerPrefs.GetInt("opt_rumble", 1) == 1;
            set => PlayerPrefs.SetInt("opt_rumble", value ? 1 : 0);
        }
        private static float rumbleUntil, rumbleLow, rumbleHigh;

        /// <summary>Hace vibrar el mando (fuerza 0..1, segundos). Se queda la vibración más fuerte.</summary>
        public static void Rumble(float strength, float seconds)
        {
            if (!RumbleOn || Gamepad.current == null) return;
            strength = Mathf.Clamp01(strength);
            float now = Time.unscaledTime;
            if (now < rumbleUntil && strength < rumbleLow) return;
            rumbleLow = strength; rumbleHigh = strength * 0.6f;
            rumbleUntil = now + seconds;
            Gamepad.current.SetMotorSpeeds(rumbleLow, rumbleHigh);
            LastRumble = strength;
        }
        /// <summary>Para las pruebas: la última vibración pedida.</summary>
        public static float LastRumble { get; set; }

        /// <summary>Lo llama <see cref="PadDriver"/> cada fotograma: apaga la vibración a su hora.</summary>
        internal static void RumbleTick()
        {
            if (rumbleUntil <= 0f || Time.unscaledTime < rumbleUntil) return;
            rumbleUntil = 0f;
            Gamepad.current?.SetMotorSpeeds(0f, 0f);
        }

        internal static void StopRumble() { rumbleUntil = 0f; Gamepad.current?.ResetHaptics(); }

        // ------------------------------------------------------------------
        //  Nombres de los botones (cada mando los suyos)
        // ------------------------------------------------------------------
        public static bool IsPlayStation => Gamepad.current is UnityEngine.InputSystem.DualShock.DualShockGamepad;

        private static int psGlyphs = -1;
        /// <summary>¿La fuente del juego tiene ✕ ○ □ △? Si no, se escriben con palabras.</summary>
        private static bool PsGlyphs
        {
            get
            {
                if (psGlyphs < 0)
                {
                    var f = TrenchGUI.Typewriter;
                    psGlyphs = f != null && f.HasCharacter('✕') && f.HasCharacter('○') && f.HasCharacter('□') && f.HasCharacter('△') ? 1 : 0;
                }
                return psGlyphs == 1;
            }
        }

        public static string Name(Btn b)
        {
            bool ps = IsPlayStation;
            return b switch
            {
                Btn.None => "—",
                Btn.South => ps ? (PsGlyphs ? "✕" : Loc.T("Cruz")) : "A",
                Btn.East => ps ? (PsGlyphs ? "○" : Loc.T("Círculo")) : "B",
                Btn.West => ps ? (PsGlyphs ? "□" : Loc.T("Cuadrado")) : "X",
                Btn.North => ps ? (PsGlyphs ? "△" : Loc.T("Triángulo")) : "Y",
                Btn.L1 => ps ? "L1" : "LB",
                Btn.R1 => ps ? "R1" : "RB",
                Btn.L2 => ps ? "L2" : "LT",
                Btn.R2 => ps ? "R2" : "RT",
                Btn.L3 => ps ? "L3" : "LS",
                Btn.R3 => ps ? "R3" : "RS",
                Btn.Start => ps ? "OPTIONS" : "MENU",
                Btn.Select => ps ? "SHARE" : Loc.T("VISTA"),
                Btn.DUp => Loc.T("Cruceta") + " ↑",
                Btn.DDown => Loc.T("Cruceta") + " ↓",
                Btn.DLeft => Loc.T("Cruceta") + " ←",
                Btn.DRight => Loc.T("Cruceta") + " →",
                Btn.LUp => Loc.T("Stick izq.") + " ↑",
                Btn.LDown => Loc.T("Stick izq.") + " ↓",
                Btn.LLeft => Loc.T("Stick izq.") + " ←",
                Btn.LRight => Loc.T("Stick izq.") + " →",
                Btn.RUp => Loc.T("Stick der.") + " ↑",
                Btn.RDown => Loc.T("Stick der.") + " ↓",
                Btn.RLeft => Loc.T("Stick der.") + " ←",
                Btn.RRight => Loc.T("Stick der.") + " →",
                _ => b.ToString(),
            };
        }

        /// <summary>Lo que se pide pulsar al configurar un mando genérico, en orden.</summary>
        public static readonly (Btn b, string ask)[] LearnSteps =
        {
            (Btn.South, "Pulsa el botón de ABAJO (✕ / A)"),
            (Btn.East, "Pulsa el botón de la DERECHA (○ / B)"),
            (Btn.West, "Pulsa el botón de la IZQUIERDA (□ / X)"),
            (Btn.North, "Pulsa el botón de ARRIBA (△ / Y)"),
            (Btn.L1, "Pulsa el gatillo de hombro IZQUIERDO (L1 / LB)"),
            (Btn.R1, "Pulsa el gatillo de hombro DERECHO (R1 / RB)"),
            (Btn.L2, "Aprieta el gatillo IZQUIERDO de abajo (L2 / LT)"),
            (Btn.R2, "Aprieta el gatillo DERECHO de abajo (R2 / RT)"),
            (Btn.Start, "Pulsa el botón de MENÚ / START"),
            (Btn.Select, "Pulsa el botón de VISTA / SELECT"),
            (Btn.LLeft, "Empuja el stick IZQUIERDO a la izquierda"),
            (Btn.LRight, "Empuja el stick IZQUIERDO a la derecha"),
            (Btn.LUp, "Empuja el stick IZQUIERDO hacia arriba"),
            (Btn.LDown, "Empuja el stick IZQUIERDO hacia abajo"),
            (Btn.RLeft, "Empuja el stick DERECHO a la izquierda"),
            (Btn.RRight, "Empuja el stick DERECHO a la derecha"),
            (Btn.RUp, "Empuja el stick DERECHO hacia arriba"),
            (Btn.RDown, "Empuja el stick DERECHO hacia abajo"),
            (Btn.R3, "Pulsa (hunde) el stick DERECHO"),
            (Btn.DUp, "Pulsa la cruceta hacia ARRIBA"),
            (Btn.DDown, "Pulsa la cruceta hacia ABAJO"),
            (Btn.DLeft, "Pulsa la cruceta a la IZQUIERDA"),
            (Btn.DRight, "Pulsa la cruceta a la DERECHA"),
        };
    }

    /// <summary>
    ///  0.96 — Vive siempre (no se destruye al cambiar de escena): apaga la
    ///  vibración a su hora, la corta al perder el foco y avisa de mandos
    ///  genéricos sin configurar.
    /// </summary>
    public class PadDriver : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<PadDriver>() != null) return;
            var go = new GameObject("[Mando]");
            DontDestroyOnLoad(go);
            go.AddComponent<PadDriver>();
        }

        private void Update() => Pad.RumbleTick();
        private void OnApplicationFocus(bool focus) { if (!focus) Pad.StopRumble(); }
        private void OnDestroy() => Pad.StopRumble();
    }
}
