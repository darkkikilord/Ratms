using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — MÚSICA QUE SE PONE NERVIOSA: la misma canción, pero con el corazón en la boca.
    ///
    ///  Según la <see cref="Tension"/> (se acaba el turno, queda poca vida, quedan pocas ratas, hay
    ///  algo volando) la canción se acelera un poco y sube de tono, y por debajo entra una capa de
    ///  latido y tictac que va a su compás. No cambia de canción ni corta nada: sube y baja sola.
    /// </summary>
    public partial class Music
    {
        /// <summary>Lo nerviosa que está la música ahora, de 0 a 1.</summary>
        public static float Tension { get; private set; }
        /// <summary>Solo pruebas: obliga a una tensión (menos de 0 = la de verdad).</summary>
        public static float TestTension = -1f;
        public static float PitchNow { get; private set; } = 1f;
        public static float PulseNow { get; private set; }

        private AudioSource pulse;
        private float wantTension, nextTension, pulseTime;
        private const float PulseBpm = 120f;

        private float MeasureTension()
        {
            if (TestTension >= 0f) return TestTension;
            var tm = NetworkTurnManager.Instance;
            if (tm == null || !tm.IsSpawned || tm.GameEnded.Value || FinalCut.Active || mood == Mood.Menu) return 0f;
            float t = 0f;
            var rat = tm.InTransition.Value ? null : tm.CurrentRat;
            if (rat != null)
            {
                // Los últimos doce segundos del turno, y peor si aún no ha disparado
                t += Mathf.InverseLerp(12f, 2f, tm.TurnTimeRemaining.Value) * (rat.FiredThisTurn ? 0.25f : 0.55f);
                if (rat.TryGetComponent<NetworkHealth>(out var h) && h.MaxHealth > 0 && h.CurrentHealth.Value < h.MaxHealth * 0.3f) t += 0.2f;
            }
            int all = 0, alive = 0; var teams = new HashSet<int>();
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || m.IsTestDummy || !m.TryGetComponent<NetworkHealth>(out var h)) continue;
                all++;
                if (!h.IsDead.Value) { alive++; teams.Add(m.TeamIndex.Value); }
            }
            // Contra más vacío el campo, más se oye el corazón
            if (all > 2 && teams.Count > 1) t += Mathf.InverseLerp(all * 0.6f, 2f, alive) * 0.35f;
            if (tm.SuddenDeath.Value) t += 0.2f;
            return Mathf.Clamp01(t);
        }

        private void NervousTick(float volume)
        {
            if (Time.unscaledTime >= nextTension) { nextTension = Time.unscaledTime + 0.25f; wantTension = MeasureTension(); }
            Tension = Mathf.MoveTowards(Tension, wantTension, Time.unscaledDeltaTime * (wantTension > Tension ? 0.5f : 0.35f));
            PitchNow = 1f + 0.075f * Mathf.SmoothStep(0f, 1f, Tension);
            a.pitch = b.pitch = PitchNow;
            if (current < 0 || Tension <= 0.02f) { if (pulse != null && pulse.isPlaying) pulse.Stop(); PulseNow = 0f; return; }
            if (pulse == null)
            {
                pulse = gameObject.AddComponent<AudioSource>();
                pulse.loop = true; pulse.playOnAwake = false; pulse.spatialBlend = 0f; pulse.clip = PulseClip();
            }
            // Al compás de la canción: mismo pulso y misma fase
            float beats = a.time * Songs[current].bpm / 60f;
            float want = beats % 4f * 60f / PulseBpm;
            pulse.pitch = PitchNow * Songs[current].bpm / PulseBpm;
            if (!pulse.isPlaying) { pulse.time = Mathf.Min(want, pulse.clip.length - 0.01f); pulse.Play(); pulseTime = Time.unscaledTime; }
            else if (Time.unscaledTime - pulseTime > 4f)
            {
                pulseTime = Time.unscaledTime;
                float off = Mathf.Abs(want - pulse.time); off = Mathf.Min(off, pulse.clip.length - off);
                if (off > 0.03f) pulse.time = Mathf.Min(want, pulse.clip.length - 0.01f);
            }
            PulseNow = Mathf.SmoothStep(0f, 1f, Tension) * 0.9f;
            pulse.volume = volume * PulseNow;
        }

        /// <summary>Cuatro tiempos de latido (pum-pum) y tictac.</summary>
        private static AudioClip PulseClip()
        {
            float beat = 60f / PulseBpm;
            int n = Mathf.RoundToInt(beat * 4f * Rate);
            var d = new float[n + Rate];   // lo que sobre del último golpe da la vuelta al principio
            for (int i = 0; i < 4; i++)
            {
                Timpani(d, i * beat, 0.62f);
                Timpani(d, i * beat + beat * 0.3f, 0.34f);
                Tick(d, i * beat, 0.2f, 2300f); Tick(d, i * beat + beat * 0.5f, 0.13f, 1750f);
            }
            var o = new float[n];
            for (int i = 0; i < d.Length; i++) o[i % n] += d[i];
            for (int i = 0; i < n; i++) o[i] = (float)System.Math.Tanh(o[i] * 1.2f) * 0.85f;
            var c = AudioClip.Create("musica_nervios", n, 1, Rate, false);
            c.SetData(o, 0);
            return c;
        }

        private static void Tick(float[] d, float start, float vol, float freq)
        {
            int s0 = (int)(start * Rate), len = Rate / 40;
            for (int i = 0; i < len && s0 + i < d.Length; i++) d[s0 + i] += Mathf.Sin(6.2832f * freq * i / Rate) * Mathf.Exp(-i / (float)Rate * 260f) * vol;
        }
    }
}
