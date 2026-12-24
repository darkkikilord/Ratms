using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — LO QUE LE PASA AL OÍDO: dos efectos que solo suenan en ESTE PC y no tocan la partida.
    ///
    ///  · OÍDOS QUE PITAN: si a una rata TUYA le revienta algo fuerte al lado, durante un par de
    ///    segundos todo se oye apagado, como debajo del agua, con un pitido que se va yendo.
    ///    Se puede quitar en Accesibilidad (a quien tiene acúfenos no le hace ninguna gracia).
    ///  · SE OYE VENIR: lo que cae del cielo silba, cada vez más grave y más fuerte, así que se
    ///    sabe por el oído que viene algo y de qué lado.
    /// </summary>
    public class EarSounds : MonoBehaviour
    {
        private const int Rate = 22050;

        /// <summary>¿Pitan los oídos con las explosiones?</summary>
        public static bool RingOn { get => PlayerPrefs.GetInt("opt_pitido", 1) == 1; set => PlayerPrefs.SetInt("opt_pitido", value ? 1 : 0); }

        /// <summary>Para las pruebas.</summary>
        public static int Rings { get; private set; }
        public static int Whistles { get; private set; }
        public static float Deaf { get; private set; }

        private static EarSounds instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null || Application.isBatchMode) return;
            instance = new GameObject("[Oidos]").AddComponent<EarSounds>();
            DontDestroyOnLoad(instance.gameObject);
        }

        private static float Master => PlayerPrefs.GetFloat("opt_master", 0.8f) * PlayerPrefs.GetFloat("opt_sfx", 0.8f);

        private void Awake()
        {
            NetworkHealth.OnDamagedClient += (h, amount, lethal) =>
            {
                if (h == null || !h.IsOwner || amount < 22 || !h.LastHitWasBlast) return;
                Ring(Mathf.InverseLerp(15f, 60f, amount));
            };
        }

        // ==============================================================
        //  EL PITIDO
        // ==============================================================
        private AudioSource beep;
        private AudioLowPassFilter filter;
        private float ringFrom = -99f, ringFor, ringPower, nextRing;

        /// <summary>Deja sorda un momento (0..1).</summary>
        public static void Ring(float power)
        {
            if (instance == null || !RingOn || Time.unscaledTime < instance.nextRing) return;
            instance.nextRing = Time.unscaledTime + 5f;   // no una detrás de otra: cansa
            instance.ringFrom = Time.unscaledTime;
            instance.ringPower = Mathf.Lerp(0.45f, 1f, power);
            instance.ringFor = Mathf.Lerp(1.6f, 3.2f, power);
            Rings++;
        }

        private void RingTick()
        {
            float t = (Time.unscaledTime - ringFrom) / Mathf.Max(0.1f, ringFor);
            bool on = t >= 0f && t < 1f;
            float k = on ? ringPower * Mathf.Min(1f, t * 14f) * (1f - t) * (1f - t * 0.4f) : 0f;
            Deaf = k;
            if (!on) { if (beep != null && beep.isPlaying) beep.Stop(); if (filter != null && filter.enabled) filter.enabled = false; return; }
            if (filter == null)
            {
                // En el «oído» de la escena: apaga todo lo que suena de golpe, música incluida
                var ear = FindFirstObjectByType<AudioListener>();
                if (ear == null) return;
                filter = ear.GetComponent<AudioLowPassFilter>();
                if (filter == null) filter = ear.gameObject.AddComponent<AudioLowPassFilter>();
                filter.lowpassResonanceQ = 1f;
            }
            filter.enabled = true;
            filter.cutoffFrequency = 20000f * Mathf.Pow(420f / 20000f, Mathf.Pow(k, 0.4f));   // el oído va por octavas
            if (beep == null)
            {
                beep = gameObject.AddComponent<AudioSource>();
                beep.loop = true; beep.playOnAwake = false; beep.spatialBlend = 0f; beep.bypassListenerEffects = true;   // el pitido, limpio
                beep.clip = Loop("pitido", 0.5f, (i, n) => 0.5f * Mathf.Sin(6.2832f * 3400f * i / Rate) + 0.18f * Mathf.Sin(6.2832f * 3408f * i / Rate));
            }
            beep.volume = k * 0.09f * PlayerPrefs.GetFloat("opt_master", 0.8f);
            if (!beep.isPlaying) beep.Play();
        }

        // ==============================================================
        //  EL SILBIDO
        // ==============================================================
        private sealed class Fall { public Transform t; public Vector3 last; public float from, lastAt; public AudioSource src; public float vy; }
        private readonly List<Fall> falls = new();
        private readonly List<AudioSource> pool = new();
        private float nextScan;
        private AudioClip whistle;

        private void WhistleTick()
        {
            if (Time.time >= nextScan && NetworkTurnManager.Instance != null)
            {
                nextScan = Time.time + 0.1f;
                foreach (var m in FindObjectsByType<NetworkMissile>(FindObjectsSortMode.None)) Watch(m.transform);
                foreach (var g in FindObjectsByType<NetworkGrenade>(FindObjectsSortMode.None)) Watch(g.transform);
            }
            for (int i = falls.Count - 1; i >= 0; i--)
            {
                var f = falls[i];
                if (f.t == null || !f.t.gameObject.activeInHierarchy) { if (f.src != null) f.src.Stop(); falls.RemoveAt(i); continue; }
                // Cada ocho centésimas: la física va a saltos y fotograma a fotograma daba cero, tirón, cero...
                if (Time.time - f.lastAt >= 0.08f) { f.vy = (f.t.position.y - f.last.y) / (Time.time - f.lastAt); f.last = f.t.position; f.lastAt = Time.time; }
                bool falling = f.vy < -6f;
                if (falling && f.src == null)
                {
                    f.src = Free();
                    if (f.src != null) { f.from = Time.time; f.src.volume = 0f; f.src.Play(); Whistles++; }
                }
                if (f.src == null) continue;
                float age = Time.time - f.from;
                float vol = falling ? Mathf.Clamp01(age / 0.7f) * Mathf.InverseLerp(5f, 18f, -f.vy) : 0f, pan = 0f;
                var cam = Camera.main;
                if (cam != null) pan = Mathf.Clamp((cam.WorldToViewportPoint(f.t.position).x - 0.5f) * 1.5f, -0.9f, 0.9f);
                f.src.panStereo = pan;
                f.src.pitch = Mathf.Lerp(1.5f, 0.6f, age / 2.2f) * Mathf.Max(0.35f, Time.timeScale);
                f.src.volume = Mathf.MoveTowards(f.src.volume, vol * 0.22f * Master, Time.unscaledDeltaTime * 1.5f);
                if (!falling && age > 0.3f && f.src.volume <= 0.001f) { f.src.Stop(); f.src = null; }
            }
        }

        private void Watch(Transform t)
        {
            foreach (var f in falls) if (f.t == t) return;
            falls.Add(new Fall { t = t, last = t.position, lastAt = Time.time });
        }

        /// <summary>Como mucho cuatro a la vez: un bombardeo entero silbando es un dolor.</summary>
        private AudioSource Free()
        {
            foreach (var s in pool) if (!s.isPlaying) return s;
            if (pool.Count >= 4) return null;
            if (whistle == null)
            {
                float air = 0f; var rng = new System.Random(5);
                whistle = Loop("silbido", 0.5f, (i, n) =>
                {
                    air = Mathf.Lerp(air, (float)rng.NextDouble() * 2f - 1f, 0.35f);
                    return 0.62f * Mathf.Sin(6.2832f * 1100f * i / Rate) + 0.16f * Mathf.Sin(6.2832f * 2200f * i / Rate) + 0.1f * Mathf.Sin(6.2832f * 1106f * i / Rate) + air * 0.08f;
                });
            }
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = whistle; src.loop = true; src.playOnAwake = false; src.spatialBlend = 0f;
            pool.Add(src);
            return src;
        }

        private static AudioClip Loop(string name, float seconds, System.Func<int, int, float> wave)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = wave(i, n);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        private void Update() { RingTick(); WhistleTick(); }
    }
}
