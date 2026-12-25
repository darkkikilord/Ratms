using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  EFECTOS DE SONIDO generados por código (síntesis sencilla: ruido
    ///  filtrado, senos con barrido de tono, envolventes). Cero archivos de
    ///  audio. Cada clip se crea una vez y se reutiliza.
    ///
    ///  Volumen = "General" × "Efectos" del menú de Opciones (PlayerPrefs
    ///  opt_master / opt_sfx). Sonido 2D: se oye igual esté donde esté la
    ///  cámara (el mapa es pequeño).
    ///
    ///  Si algún día queréis sonidos "de verdad", basta con asignar los
    ///  AudioClip en los campos explosionSfx, etc. de cada arma: se oirán
    ///  además de estos (o quitad la llamada a Sfx).
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public enum Id { Explosion, BigExplosion, Shot, Whack, Swish, Launch, Throw, Splash, Teleport, Rope, Jump, TurnStart, Tick, Victory, Squeak, Laugh, Splat, Ouch, Flame, Burn, MachineGun, Plane, Whistle,
                         Choir, Beep, Twang, SniperShot, Coo, Dig,
                         // 0.27
                         Voice, Thunder, Rain,
                         // 0.39: gore jugoso
                         GoreBurst, Squelch, Plip,
                         // 0.50: macro actualización
                         Drumroll, Click, Crackle, Pop, Buzz, Whoosh, Rumble, SadTrombone, Ding,
                         // 0.51: sensación de juego
                         Nope, Hover, Equip, HitMark, MaxCharge,
                         // 0.99.20: cada golpe suena a lo que es (antes casi todo era Whack)
                         Wood, Metal, Flesh, Thud, Tap }

        private const int Rate = 44100;
        private static Sfx instance;
        private static readonly Dictionary<Id, AudioClip> clips = new();
        private readonly List<AudioSource> sources = new();
        private int next;

        private static Sfx I
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[Sfx]");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<Sfx>();
                    for (int i = 0; i < 10; i++)
                    {
                        var s = go.AddComponent<AudioSource>();
                        s.playOnAwake = false;
                        s.spatialBlend = 0f;
                        instance.sources.Add(s);
                    }
                }
                return instance;
            }
        }

        /// <summary>Reproduce un efecto. <paramref name="volume"/> relativo (1 = normal).</summary>
        public static void Play(Id id, float volume = 1f, float pitchJitter = 0.06f)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Sonido: efecto");   // 0.83: prueba de rendimiento
            if (Application.isBatchMode) return;
            var fx = I;
            var clip = Get(id);
            if (clip == null) return;
            float v = volume * PlayerPrefs.GetFloat("opt_master", 0.8f) * PlayerPrefs.GetFloat("opt_sfx", 0.8f);
            if (v <= 0.001f) return;
            var src = fx.sources[fx.next];
            fx.next = (fx.next + 1) % fx.sources.Count;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.PlayOneShot(clip, v);
        }

        /// <summary>0.27: el clip de un efecto (para bucles como la lluvia).</summary>
        public static AudioClip Clip(Id id) => Get(id);

        /// <summary>0.27: como Play pero con tono fijo (cada rata con su voz).</summary>
        public static void PlayPitched(Id id, float volume, float pitch)
        {
            if (Application.isBatchMode) return;
            var fx = I;
            var clip = Get(id);
            if (clip == null) return;
            float v = volume * PlayerPrefs.GetFloat("opt_master", 0.8f) * PlayerPrefs.GetFloat("opt_sfx", 0.8f);
            if (v <= 0.001f) return;
            var src = fx.sources[fx.next];
            fx.next = (fx.next + 1) % fx.sources.Count;
            src.pitch = pitch;
            src.PlayOneShot(clip, v);
        }

        /// <summary>Genera todos los clips por adelantado (evita un tirón la primera vez). Devuelve cuántos.</summary>
        public static int Warmup()
        {
            int n = 0;
            foreach (Id id in System.Enum.GetValues(typeof(Id))) if (Get(id) != null) n++;
            return n;
        }

        private static AudioClip Get(Id id)
        {
            if (clips.TryGetValue(id, out var c)) return c;
            float[] d = id switch
            {
                Id.Explosion => Boom(0.9f, 60f, 0.75f),
                Id.BigExplosion => Boom(1.4f, 45f, 0.95f),
                Id.Shot => Mix(Noise(0.22f, 18f, 0.9f, lowpass: 0.5f), Sine(0.08f, 140f, 60f, 0.6f)),
                Id.Whack => Mix(Noise(0.12f, 30f, 0.6f, lowpass: 0.25f), Sine(0.12f, 220f, 110f, 0.8f)),
                Id.Swish => Sweep(0.18f, 0.08f, 0.5f),
                Id.Launch => Sweep(0.4f, 0.03f, 0.6f),
                Id.Throw => Sweep(0.15f, 0.12f, 0.4f),
                Id.Splash => Splash(),
                Id.Teleport => Mix(Sine(0.4f, 400f, 1600f, 0.45f, tremolo: 30f), Sine(0.4f, 600f, 2400f, 0.2f)),
                Id.Rope => Mix(Sweep(0.12f, 0.2f, 0.45f), Sine(0.06f, 900f, 500f, 0.3f)),
                Id.Jump => Sine(0.11f, 320f, 640f, 0.25f),
                Id.TurnStart => Mix(Sine(0.3f, 880f, 880f, 0.35f), Delay(Sine(0.3f, 1320f, 1320f, 0.3f), 0.08f)),
                Id.Tick => Sine(0.04f, 1200f, 1100f, 0.35f),
                Id.Victory => Arpeggio(new[] { 523f, 659f, 784f, 1047f }, 0.13f, 0.4f),
                Id.Squeak => Sine(0.3f, 1100f, 380f, 0.4f, tremolo: 18f),
                // Risa de rata: "ji-ji-ji-ji" agudo y descendente
                Id.Laugh => Chain(new[] { 1500f, 1380f, 1260f, 1150f, 1050f }, 0.075f, 0.035f, 0.35f),
                // Chof húmedo: ruido grave y corto + golpe
                Id.Splat => Mix(Mix(Noise(0.32f, 12f, 0.9f, lowpass: 0.12f), Sine(0.14f, 130f, 45f, 0.7f)),
                                Delay(Chain(new[] { 300f, 240f, 200f }, 0.04f, 0.03f, 0.25f), 0.06f)),   // chof + chapoteo
                // Quejido corto al recibir daño
                // 0.18: lanzallamas (soplido grave), fuego que crepita, ráfaga de
                // metralleta, motor del avión y silbido de la bomba que cae.
                Id.Flame => Noise(0.32f, 3f, 0.45f, lowpass: 0.07f),
                Id.Burn => Mix(Noise(0.25f, 9f, 0.3f, lowpass: 0.3f), Delay(Noise(0.08f, 40f, 0.25f, lowpass: 0.6f), 0.11f)),
                Id.MachineGun => Mix(Noise(0.09f, 40f, 0.8f, lowpass: 0.55f), Sine(0.05f, 180f, 70f, 0.5f)),
                Id.Plane => Sine(2.2f, 95f, 80f, 0.35f, tremolo: 22f),
                Id.Whistle => Sine(0.9f, 1600f, 500f, 0.22f),
                Id.Ouch => Sine(0.14f, 900f, 600f, 0.3f, tremolo: 25f),
                // 0.21: coro celestial ("¡aaaah!") de la bomba bíblica de queso, pitido
                // de la mina, cuerda del arco, estampido del francotirador, zureo de la
                // paloma y pala cavando.
                Id.Choir => Mix(Mix(Sine(1.8f, 523f, 523f, 0.18f, tremolo: 5f), Sine(1.8f, 659f, 659f, 0.15f, tremolo: 6f)),
                                Mix(Sine(1.8f, 784f, 784f, 0.13f, tremolo: 7f), Sine(1.8f, 1047f, 1047f, 0.08f, tremolo: 5.5f))),
                Id.Beep => Sine(0.1f, 1900f, 1900f, 0.3f),
                Id.Twang => Mix(Sine(0.28f, 230f, 190f, 0.4f, tremolo: 45f), Noise(0.05f, 40f, 0.3f, lowpass: 0.6f)),
                Id.SniperShot => Mix(Noise(0.4f, 9f, 1f, lowpass: 0.7f), Sine(0.12f, 200f, 55f, 0.8f)),
                Id.Coo => Chain(new[] { 420f, 360f, 410f }, 0.13f, 0.05f, 0.3f),
                Id.Dig => Mix(Noise(0.2f, 18f, 0.55f, lowpass: 0.15f), Sine(0.06f, 300f, 200f, 0.3f)),
                // 0.27: "voz" de rata (sílabas en chino de dibujos animados), trueno y lluvia
                Id.Voice => Chain(new[] { 900f, 1180f, 760f, 1040f, 860f, 1260f }, 0.07f, 0.03f, 0.32f),
                Id.Thunder => Mix(Noise(1.6f, 1.6f, 0.9f, lowpass: 0.06f), Noise(0.25f, 10f, 0.6f, lowpass: 0.35f)),
                Id.Rain => Noise(2.0f, 0.2f, 0.12f, lowpass: 0.5f),
                // 0.39: REVENTÓN (golpe grave + chapoteo), SQUELCH viscoso y PLIP de gota
                Id.GoreBurst => Mix(Mix(Sine(0.45f, 95f, 32f, 0.95f), Noise(0.5f, 7f, 0.75f, lowpass: 0.1f)), Delay(Squelch(0.42f, 1.0f), 0.04f)),
                Id.Squelch => Squelch(0.38f, 0.85f),
                Id.Plip => Plip(),
                // 0.50
                Id.Drumroll => Noise(2.4f, 0.35f, 0.5f, lowpass: 0.45f, roll: 26f),
                Id.Click => Mix(Noise(0.03f, 90f, 0.7f, lowpass: 0.9f), Sine(0.03f, 2400f, 1800f, 0.3f)),
                Id.Crackle => Mix(Noise(0.9f, 3f, 0.55f, lowpass: 0.8f, roll: 38f), Sine(0.5f, 1900f, 600f, 0.12f)),
                Id.Pop => Mix(Noise(0.07f, 60f, 0.9f, lowpass: 0.7f), Sine(0.06f, 500f, 180f, 0.6f)),
                Id.Buzz => Sine(1.6f, 210f, 230f, 0.22f, tremolo: 95f),
                Id.Whoosh => Noise(1.4f, 0.6f, 0.45f, lowpass: 0.18f),
                Id.Rumble => Mix(Noise(1.2f, 1.5f, 0.6f, lowpass: 0.05f), Sine(1.2f, 55f, 40f, 0.5f, tremolo: 9f)),
                Id.SadTrombone => Chain(new[] { 392f, 370f, 349f, 262f }, 0.32f, 0.06f, 0.35f),
                Id.Ding => Mix(Sine(0.6f, 1568f, 1568f, 0.3f), Sine(0.6f, 2093f, 2093f, 0.15f)),
                Id.Nope => Mix(Sine(0.09f, 180f, 160f, 0.45f, tremolo: 60f), Delay(Sine(0.1f, 150f, 130f, 0.45f, tremolo: 60f), 0.11f)),
                Id.Hover => Sine(0.03f, 3000f, 2600f, 0.1f),
                Id.Equip => Mix(Noise(0.05f, 70f, 0.6f, lowpass: 0.8f), Delay(Mix(Noise(0.06f, 60f, 0.7f, lowpass: 0.6f), Sine(0.09f, 900f, 650f, 0.25f)), 0.07f)),
                Id.HitMark => Mix(Sine(0.2f, 1900f, 1750f, 0.32f), Noise(0.04f, 90f, 0.5f, lowpass: 0.9f)),
                Id.MaxCharge => Mix(Sine(0.25f, 1320f, 1320f, 0.25f), Delay(Sine(0.3f, 1760f, 1760f, 0.25f), 0.07f)),
                Id.Wood => Mix(Mix(Sine(0.17f, 640f, 560f, 0.6f), Sine(0.09f, 1240f, 1080f, 0.35f)), Mix(Noise(0.03f, 90f, 0.8f, lowpass: 0.9f), Sine(0.12f, 210f, 150f, 0.45f))),
                Id.Metal => Mix(Mix(Sine(0.95f, 523f, 519f, 0.32f), Sine(0.7f, 1444f, 1438f, 0.24f)), Mix(Sine(0.4f, 2825f, 2810f, 0.16f), Noise(0.03f, 100f, 0.8f, lowpass: 0.95f))),
                Id.Flesh => Mix(Mix(Sine(0.17f, 160f, 52f, 0.95f), Noise(0.07f, 42f, 0.9f, lowpass: 0.4f)), Delay(Noise(0.05f, 60f, 0.35f, lowpass: 0.7f), 0.012f)),
                Id.Thud => Mix(Sine(0.22f, 92f, 38f, 0.95f), Noise(0.17f, 24f, 0.7f, lowpass: 0.09f)),
                Id.Tap => Mix(Noise(0.025f, 130f, 0.55f, lowpass: 0.6f), Sine(0.035f, 720f, 480f, 0.3f)),
                _ => null,
            };
            if (d == null) return null;
            c = AudioClip.Create("sfx_" + id, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            clips[id] = c;
            return c;
        }

        // ============================================================
        //  Síntesis
        // ============================================================
        private static System.Random rng = new System.Random(1234);
        private static float Rnd() => (float)(rng.NextDouble() * 2.0 - 1.0);

        /// <summary>
        ///  0.39 — SQUELCH: el "chof" viscoso de carne y sangre. Ruido por un
        ///  RESONADOR que baja de tono (como un líquido espeso que se aplasta)
        ///  con burbujeo (la amplitud tiembla a 25-40 Hz) y cola húmeda.
        /// </summary>
        private static float[] Squelch(float seconds, float gain)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            float y1 = 0f, y2 = 0f, lp = 0f;
            float bub = 28f + (float)rng.NextDouble() * 12f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float k = t / seconds;
                float f = Mathf.Lerp(1500f, 220f, Mathf.Sqrt(k));          // baja de tono
                float r = 0.985f;
                float b1 = 2f * r * Mathf.Cos(2f * Mathf.PI * f / Rate), b2 = r * r;
                lp += (Rnd() - lp) * 0.5f;
                float y = (1f - r) * lp * 6f + b1 * y1 - b2 * y2;
                y2 = y1; y1 = y;
                float bubble = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * bub * t + Mathf.Sin(t * 60f));
                float env = Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 7f);
                d[i] = (float)System.Math.Tanh(y * 3f) * bubble * env * gain;
            }
            return d;
        }

        /// <summary>0.39 — PLIP: gota espesa que cae (golpecito grave + "plic" que baja de tono).</summary>
        private static float[] Plip()
        {
            int n = (int)(0.09f * Rate);
            var d = new float[n];
            float ph = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = 1100f * Mathf.Exp(-t * 38f) + 160f;
                ph += f / Rate;
                lp += (Rnd() - lp) * 0.25f;
                d[i] = (Mathf.Sin(ph * 2f * Mathf.PI) * 0.7f + lp * 0.6f * Mathf.Exp(-t * 90f)) * Mathf.Exp(-t * 32f) * 0.55f;
            }
            return d;
        }

        /// <summary>
        ///  0.39 — REVENTAR UNA RATA: la secuencia jugosa entera. Reventón, squelch
        ///  y una lluvia de gotas cayendo durante un segundo (cada una con su tono).
        ///  Con la sangre apagada (opt_gore 0) suena el chof de siempre.
        /// </summary>
        public static void GoreDeath()
        {
            if (Application.isBatchMode) return;
            if (PlayerPrefs.GetInt("opt_gore", 1) == 0) { Play(Id.Splat); return; }
            PlayPitched(Id.GoreBurst, 1f, Random.Range(0.9f, 1.08f));
            I.StartCoroutine(I.GoreTail());
        }

        private System.Collections.IEnumerator GoreTail()
        {
            yield return new WaitForSeconds(0.07f);
            PlayPitched(Id.Squelch, 0.9f, Random.Range(0.85f, 1.1f));
            yield return new WaitForSeconds(0.12f);
            PlayPitched(Id.Squelch, 0.55f, Random.Range(1.2f, 1.5f));
            for (int i = 0; i < 9; i++)
            {
                yield return new WaitForSeconds(Random.Range(0.05f, 0.14f));
                PlayPitched(Id.Plip, Random.Range(0.35f, 0.7f), Random.Range(0.75f, 1.45f));
            }
        }

        private static float plipBudget = 18f, plipBudgetAt;
        /// <summary>0.39: una gota o víscera golpea el suelo (lo llama Fx). Con tope por segundo.</summary>
        public static void Plop(float speed)
        {
            if (Application.isBatchMode || speed < 2.5f) return;
            float now = Time.unscaledTime;
            plipBudget = Mathf.Min(18f, plipBudget + (now - plipBudgetAt) * 18f);
            plipBudgetAt = now;
            if (plipBudget < 1f) return;
            plipBudget -= 1f;
            PlayPitched(Id.Plip, Mathf.Clamp(speed / 14f, 0.12f, 0.55f), Random.Range(0.7f, 1.5f));
        }

        /// <summary>Explosión: ruido grave filtrado + golpe sinusoidal, caída exponencial.</summary>
        private static float[] Boom(float seconds, float thumpHz, float gain)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 4.5f) * Mathf.Clamp01(t * 200f);
                float cutoff = Mathf.Lerp(0.35f, 0.04f, t / seconds);        // se va apagando (más grave)
                lp += (Rnd() - lp) * cutoff;
                float thump = Mathf.Sin(2f * Mathf.PI * thumpHz * t * (1f - t * 0.4f)) * Mathf.Exp(-t * 7f);
                // Sub-grave que cae de tono (el "pecho" de la explosión)
                float sub = Mathf.Sin(2f * Mathf.PI * (thumpHz * 0.55f) * t * (1f - t * 0.6f)) * Mathf.Exp(-t * 3.5f);
                d[i] = (lp * 1.8f + thump * 0.9f + sub * 0.5f) * env * gain;
            }
            // Crepitar de cascotes cayendo en la cola
            for (int k = 0; k < 40; k++)
            {
                float t0 = 0.12f + (float)rng.NextDouble() * (seconds - 0.2f);
                int off = (int)(t0 * Rate), len = (int)(0.012f * Rate);
                float amp = 0.35f * gain * Mathf.Exp(-t0 * 2.5f);
                for (int i = 0; i < len && off + i < n; i++) d[off + i] += Rnd() * amp * (1f - i / (float)len);
            }
            // Saturación suave (más "gordo" sin clipear)
            for (int i = 0; i < n; i++) d[i] = (float)System.Math.Tanh(d[i] * 1.4f);
            return d;
        }

        private static float[] Noise(float seconds, float decay, float gain, float lowpass = 1f, float roll = 0f)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                lp += (Rnd() - lp) * lowpass;
                // 0.50: "roll" = golpes por segundo (redoble de tambor, chisporroteo)
                float env = roll > 0f ? Mathf.Pow(1f - (t * roll % 1f), 3f) : 1f;
                d[i] = lp * Mathf.Exp(-t * decay) * gain * env;
            }
            return d;
        }

        /// <summary>Tono con barrido de frecuencia (de f0 a f1) y envolvente suave.</summary>
        private static float[] Sine(float seconds, float f0, float f1, float gain, float tremolo = 0f)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, k = t / seconds;
                float f = Mathf.Lerp(f0, f1, k);
                phase += 2.0 * Mathf.PI * f / Rate;
                float env = Mathf.Clamp01(t * 300f) * (1f - k) * (1f - k);
                float trem = tremolo > 0f ? 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * tremolo * t) : 1f;
                d[i] = (float)System.Math.Sin(phase) * env * trem * gain;
            }
            return d;
        }

        /// <summary>"Fiuu": ruido con filtro que se abre y se cierra (paso de aire).</summary>
        private static float[] Sweep(float seconds, float brightness, float gain)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float bell = Mathf.Sin(k * Mathf.PI);
                float cutoff = brightness * (0.3f + bell);
                lp += (Rnd() - lp) * cutoff;
                lp2 += (lp - lp2) * cutoff;
                d[i] = (lp - lp2) * 3f * bell * gain;
            }
            return d;
        }

        private static float[] Splash()
        {
            var d = Noise(0.6f, 5f, 0.5f, lowpass: 0.3f);
            for (int b = 0; b < 7; b++)   // burbujitas
            {
                var bub = Sine(0.05f, 600f + b * 140f, 1200f + b * 160f, 0.25f);
                int off = (int)((0.08f + b * 0.06f) * Rate);
                for (int i = 0; i < bub.Length && off + i < d.Length; i++) d[off + i] += bub[i];
            }
            return d;
        }

        private static float[] Arpeggio(float[] notes, float step, float gain)
        {
            int n = (int)((step * notes.Length + 0.4f) * Rate);
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                var s = Sine(k == notes.Length - 1 ? 0.5f : step * 1.6f, notes[k], notes[k], gain);
                int off = (int)(k * step * Rate);
                for (int i = 0; i < s.Length && off + i < n; i++) d[off + i] += s[i];
            }
            return d;
        }

        /// <summary>Sílabas cortas seguidas (para la risa).</summary>
        private static float[] Chain(float[] pitches, float syllable, float gap, float gain)
        {
            float step = syllable + gap;
            int n = (int)((step * pitches.Length + 0.05f) * Rate);
            var d = new float[n];
            for (int k = 0; k < pitches.Length; k++)
            {
                var s = Sine(syllable, pitches[k] * 1.15f, pitches[k] * 0.85f, gain, tremolo: 45f);
                int off = (int)(k * step * Rate);
                for (int i = 0; i < s.Length && off + i < n; i++) d[off + i] += s[i];
            }
            return d;
        }

        private static float[] Delay(float[] a, float seconds)
        {
            int off = (int)(seconds * Rate);
            var d = new float[a.Length + off];
            System.Array.Copy(a, 0, d, off, a.Length);
            return d;
        }

        private static float[] Mix(float[] a, float[] b)
        {
            var d = new float[Mathf.Max(a.Length, b.Length)];
            for (int i = 0; i < d.Length; i++)
                d[i] = Mathf.Clamp((i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f), -1f, 1f);
            return d;
        }
    }
}
