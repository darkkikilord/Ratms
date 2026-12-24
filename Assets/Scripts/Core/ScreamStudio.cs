using System;
using Ratms.Networking;
using UnityEngine;
using static Ratms.UI.Flat;

namespace Ratms.UI
{
    /// <summary>
    ///  1.0 — «TUS GRITOS»: la pantalla para grabar los gritos de tus ratas (<see cref="OwnScreams"/>).
    ///  Se abre desde Personalización. Grabas, lo ESCUCHAS, eliges el tono y, si te gusta, lo guardas:
    ///  hasta que no pulsas Guardar no se queda en ningún sitio ni lo oye nadie.
    ///
    ///  ⚠ El micro solo está encendido entre «Grabar» y el final de la grabación (2 segundos, o
    ///  «Parar»). Al cerrar la pantalla, cambiar de ventana o salir, se apaga pase lo que pase.
    /// </summary>
    public class ScreamStudio : MonoBehaviour
    {
        public Action OnClose;
        public int RatSlot;

        private static readonly (string title, string when)[] Rows =
        {
            ("¡Ay!", "Cuando le dan"), ("El último grito", "Cuando revienta"), ("El susto", "Cuando ve venir la granada"), ("La risa", "Cuando acierta"),
        };
        private static readonly string[] Tones = { "De ogro", "Grave", "El tuyo", "Agudo", "De ardilla" };

        private int recording = -1;         // fila que se está grabando
        private float recStart, level, sayUntil;
        private string device, problem;
        private AudioClip mic;
        private readonly float[][] draft = new float[OwnScreams.Slots][];   // grabado y sin guardar
        private readonly int[] tone = { 2, 2, 2, 2 };
        private readonly float[][] shape = new float[OwnScreams.Slots][];   // para dibujar la onda
        private readonly float[] buf = new float[1024];

        /// <summary>¿Está el micro encendido ahora mismo? (para las pruebas y el aviso rojo)</summary>
        public static bool MicOn { get; private set; }

        private void OnEnable()
        {
            for (int i = 0; i < OwnScreams.Slots; i++) Reload(i);
            string want = PlayerPrefs.GetString("mic_device", "");
            foreach (var d in Microphone.devices) if (d == want) device = d;
            if (device == null && Microphone.devices.Length > 0) device = Microphone.devices[0];
        }

        private void Reload(int i)
        {
            var b = OwnScreams.Mine(i);
            draft[i] = null;
            tone[i] = b != null ? b[1] : 2;
            shape[i] = b != null ? Shape(OwnScreams.Decode(b)) : null;
        }

        private static float[] Shape(float[] s)
        {
            var o = new float[56];
            for (int i = 0; i < s.Length; i++) { int k = Mathf.Min(o.Length - 1, i * o.Length / s.Length); o[k] = Mathf.Max(o[k], Mathf.Abs(s[i])); }
            return o;
        }

        // ---------------------------------------------------------------- el micro
        private void StartRec(int row)
        {
            StopMic();
            problem = null;
            if (device == null) { problem = "No encuentro ningún micro."; return; }
            Microphone.GetDeviceCaps(device, out int lo, out int hi);
            int rate = lo == 0 && hi == 0 ? 44100 : Mathf.Clamp(44100, lo, hi);
            mic = Microphone.Start(device, false, 4, rate);
            if (mic == null) { problem = "El micro no se deja usar. Mira si lo tiene otro programa."; return; }
            MicOn = true;
            recording = row; recStart = -1f; level = 0f;
        }

        private void StopMic()
        {
            if (mic != null) { if (device != null && Microphone.IsRecording(device)) Microphone.End(device); Destroy(mic); mic = null; }
            MicOn = false; recording = -1; level = 0f;
        }

        private void FinishRec()
        {
            int row = recording, got = device != null ? Microphone.GetPosition(device) : 0;
            float[] raw = null; int rate = mic != null ? mic.frequency : 0;
            if (mic != null && got > 0)
            {
                var all = new float[got * mic.channels]; mic.GetData(all, 0);
                raw = new float[got];
                for (int i = 0; i < got; i++) raw[i] = all[i * mic.channels];
            }
            StopMic();
            Take(row, OwnScreams.Clean(raw, Mathf.Max(1, rate)));
        }

        /// <summary>Se queda con lo grabado (sin guardar) y lo pone para que lo oigas.</summary>
        public void Take(int row, float[] clean)
        {
            if (clean == null) { problem = "No se ha oído nada. ¿Seguro que es ese micro? Mira también en Windows: Privacidad > Micrófono."; return; }
            draft[row] = clean; shape[row] = Shape(clean);
            Listen(row);
        }

        private byte[] Blob(int row) => draft[row] != null ? OwnScreams.Encode(draft[row], tone[row]) : OwnScreams.Mine(row);
        private void Listen(int row) { var b = Blob(row); if (b != null) sayUntil = Time.unscaledTime + OwnScreams.Preview(b); }

        private void Update()
        {
            if (recording < 0) return;
            int pos = Microphone.GetPosition(device);
            if (recStart < 0f) { if (pos > 0) recStart = Time.unscaledTime; else return; }   // tarda un poco en arrancar
            if (pos > buf.Length && mic.channels == 1)
            {
                mic.GetData(buf, pos - buf.Length);
                float p = 0f; foreach (var v in buf) p = Mathf.Max(p, Mathf.Abs(v));
                level = Mathf.Max(p, level - Time.unscaledDeltaTime * 3f);
            }
            if (Time.unscaledTime - recStart >= OwnScreams.MaxSeconds + 0.1f) FinishRec();
        }

        private void OnApplicationFocus(bool on) { if (!on) StopMic(); }
        private void OnDisable() => StopMic();

        private void Close() { StopMic(); PlayerPrefs.Save(); OnClose?.Invoke(); Destroy(this); }

        // ---------------------------------------------------------------- pantalla
        private void OnGUI()
        {
            GUI.depth = -26;
            TrenchGUI.Begin(1440f, 1080f);
            TrenchGUI.Dim(0f);
            FullScreen();
            float vw = TrenchGUI.VW, vh = TrenchGUI.VH;
            const float W = 1010f, X = 64f;
            var right = new Rect(W, 0f, vw - W, vh);
            Cover(right, Back("personalizacion_prado"), 0.2f);
            DrawRat(right);

            Fill(new Rect(0f, 0f, W, vh), Cream);
            Txt(new Rect(X, 40f, 700f, 100f), "Tus gritos", Heavy, 84, Ink, TextAnchor.MiddleLeft);
            bool back = Button(new Rect(W - 194f, 56f, 130f, 68f), "Volver", false, 32, "grito_volver", Tone.Ink);
            Para(new Rect(X, 146f, W - X * 2f, 74f), "Graba y tus ratas gritarán con tu voz. Tus amigos también lo oirán. El micro solo se enciende mientras grabas.", 28, Soft);

            for (int i = 0; i < Rows.Length; i++) DrawRow(i, new Rect(X, 236f + i * 176f, W - X * 2f, 160f));

            float y = 236f + 4f * 176f + 4f;
            if (problem != null) Para(new Rect(X, y, W - X * 2f, 70f), problem, 27, Red);
            else
            {
                var devs = Microphone.devices;
                if (devs.Length == 0) Para(new Rect(X, y, W - X * 2f, 70f), "No encuentro ningún micro.", 27, Red);
                else
                {
                    int cur = Mathf.Max(0, Array.IndexOf(devs, device));
                    string n = devs[cur]; while (n.Length > 6 && Wide(n, Body, 28) > 560f) n = n.Substring(0, n.Length - 4) + "…";
                    Txt(new Rect(X, y, 130f, 52f), "Micro", Body, 30, Ink, TextAnchor.MiddleLeft);
                    Txt(new Rect(X + 200f, y, 580f, 52f), n, Body, 28, Ink, TextAnchor.MiddleCenter);
                    if (devs.Length > 1)
                    {
                        if (ArrowButton(new Rect(X + 134f, y, 56f, 52f), -1, "mic_menos")) Pick(devs[(cur + devs.Length - 1) % devs.Length]);
                        if (ArrowButton(new Rect(W - X - 56f, y, 56f, 52f), 1, "mic_mas")) Pick(devs[(cur + 1) % devs.Length]);
                    }
                }
            }
            bool others = OwnScreams.OthersOn, now = TrenchGUI.Toggle(new Rect(X, vh - 76f, W - X * 2f, 60f), "Oír los gritos de los demás", others);
            if (now != others) OwnScreams.OthersOn = now;

            var e = Event.current;
            if (back || e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape || TrenchGUI.PadBack()) { if (e.type == EventType.KeyDown) e.Use(); Close(); }
            TrenchGUI.End();
        }

        private void Pick(string d) { StopMic(); device = d; PlayerPrefs.SetString("mic_device", d); }

        private void DrawRow(int i, Rect r)
        {
            bool rec = recording == i, has = OwnScreams.Has(i), dr = draft[i] != null;
            Fill(r, rec ? Yellow : Sand);
            Txt(new Rect(r.x + 24f, r.y + 12f, 330f, 52f), Rows[i].title, Heavy, 42, Ink, TextAnchor.MiddleLeft);
            Txt(new Rect(r.x + 24f, r.y + 62f, 330f, 34f), Rows[i].when, Body, 26, Soft, TextAnchor.MiddleLeft);
            Txt(new Rect(r.x + 24f, r.y + 106f, 330f, 36f), rec ? recStart < 0f ? "Encendiendo…" : "¡GRITA!" : dr ? "Sin guardar" : has ? "Guardado" : "Su voz de siempre",
                Body, 27, rec || dr ? Red : Ink, TextAnchor.MiddleLeft);

            // La onda (o el nivel del micro mientras grabas)
            var wave = new Rect(r.x + 340f, r.y + 16f, r.width - 364f, 58f);
            Fill(wave, Ink);
            if (rec)
            {
                float t = recStart < 0f ? 0f : Mathf.Clamp01((Time.unscaledTime - recStart) / OwnScreams.MaxSeconds);
                Fill(new Rect(wave.x, wave.yMax - 6f, wave.width * t, 6f), Yellow);
                float h = Mathf.Clamp01(level * 1.6f) * (wave.height - 16f);
                Fill(new Rect(wave.x, wave.center.y - h * 0.5f, wave.width, h), Red);
            }
            else if (shape[i] != null)
                for (int k = 0; k < shape[i].Length; k++)
                {
                    float bw = wave.width / shape[i].Length, h = Mathf.Max(3f, shape[i][k] * (wave.height - 10f));
                    Fill(new Rect(wave.x + k * bw + 1.5f, wave.center.y - h * 0.5f, bw - 3f, h), dr ? Yellow : Cream);
                }

            float y = r.y + 88f, x = wave.x; const float H = 56f;
            if (rec) { if (Button(new Rect(x, y, 170f, H), "Parar", false, 30, "grito_parar" + i, Tone.Red)) FinishRec(); return; }
            GUI.enabled = recording < 0;
            if (dr)
            {
                if (Button(new Rect(x, y, 128f, H), "Guardar", true, 28, "grito_si" + i)) { if (OwnScreams.Save(i, Blob(i))) Reload(i); else problem = "No se ha podido guardar."; }
                x += 138f;
                if (Button(new Rect(x, y, 104f, H), "Otra vez", false, 26, "grito_otra" + i, Tone.Ink)) StartRec(i);
                x += 114f;
            }
            else
            {
                if (Button(new Rect(x, y, 128f, H), "Grabar", false, 28, "grito_rec" + i, Tone.Red)) StartRec(i);
                x += 138f;
                if (has && Button(new Rect(x, y, 104f, H), "Borrar", false, 26, "grito_no" + i, Tone.Ink)) { OwnScreams.Save(i, null); Reload(i); }
                x += 114f;
            }
            if (dr || OwnScreams.Has(i))
            {
                if (Button(new Rect(x, y, 104f, H), "Oír", false, 26, "grito_oir" + i, Tone.Ink)) Listen(i);
                x += 114f;
                float end = r.xMax - 24f;
                int d = 0;
                if (ArrowButton(new Rect(x, y, 40f, H), -1, "tono_menos" + i)) d = -1;
                if (ArrowButton(new Rect(end - 40f, y, 40f, H), 1, "tono_mas" + i)) d = 1;
                Txt(new Rect(x + 40f, y, end - x - 80f, H), Tones[tone[i]], Body, 24, Ink, TextAnchor.MiddleCenter);
                if (d != 0)
                {
                    tone[i] = Mathf.Clamp(tone[i] + d, 0, Tones.Length - 1);
                    if (!dr) { var b = (byte[])OwnScreams.Mine(i).Clone(); b[1] = (byte)tone[i]; OwnScreams.Save(i, b); }   // el tono de uno guardado se cambia al momento
                    Listen(i);
                }
            }
            GUI.enabled = true;
        }

        /// <summary>Tu rata a la derecha: bota y abre la boca con lo que gritas.</summary>
        private void DrawRat(Rect r)
        {
            if (Event.current.type != EventType.Repaint || r.width < 200f) return;
            var look = TeamEditor.ShownLook(RatSlot); var st = TeamProfile.Style(RatSlot);
            bool say = Time.unscaledTime < sayUntil;
            float loud = recording >= 0 ? level : say ? 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 23f)) : 0f;
            var size = RatSize(look, st, 0);
            float px = Mathf.Clamp(Mathf.Min((r.height * 0.42f) / size.y, r.width * 0.72f / size.x), 3f, 12f);
            float feet = r.height * 0.8f - loud * 26f;
            if (loud > 0.25f)
            {
                var sp = RatAppearance.FaceSprite(look, RatAppearance.ColorForTeam(0), st, RatAppearance.Face.Panic);
                Pic(new Rect(r.center.x - sp.pivot.x * px, feet - (sp.rect.height - sp.pivot.y) * px, sp.rect.width * px, sp.rect.height * px), sp, new Rect(0, 0, sp.rect.width, sp.rect.height));
            }
            else Rat(r.center.x, feet, px, look, st, 0, 0f, fitBig: false);
            if (recording >= 0)
            {
                Fill(new Rect(r.x + 30f, 56f, 236f, 56f), Red);
                Txt(new Rect(r.x + 30f, 56f, 236f, 56f), "Micro encendido", Body, 28, White, TextAnchor.MiddleCenter);
            }
        }
    }
}
