using Ratms.UI;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.13 — LA MUERTE QUE DECIDE LA PARTIDA, a cámara lenta de VERDAD.
    ///
    ///  Aquí sí se frena el juego (<see cref="Time.timeScale"/>): ya no quedan turnos que
    ///  descuadrar, y se ve en directo, a la resolución y los fotogramas de cada PC (la
    ///  repetición de antes era un vídeo a 30 fotos por segundo estirado, y se notaba).
    ///  Dos tiempos: el golpe y, si revienta con TNT, el reventón. El cartel de victoria espera.
    ///  Lo decide el servidor (<see cref="ComicHit.Final"/>). Se salta manteniendo espacio.
    /// </summary>
    public class FinalCut : MonoBehaviour
    {
        private const float Slowest = 0.1f, Still = 1.15f, Ramp = 0.75f, Tail = 0.9f, Zoom = 3.4f;
        private static FinalCut instance;
        public static bool Active => instance != null;
        /// <summary>Para las pruebas: cuántos tiempos lentos lleva y lo más lento que ha ido.</summary>
        public static int Beats { get; private set; }
        public static float Slowed { get; private set; } = 1f;

        private float beatAt, endAt, bornAt, skipHeld = -1f, fixedWas;
        private bool waitBomb;
        private Camera lens;
        private int maskWas;

        public static void Begin(Vector2 at)
        {
            if (!SlowMotion.Enabled || instance != null) return;
            Beats = 0; Slowed = 1f;
            instance = new GameObject("MuerteFinal").AddComponent<FinalCut>();
            instance.fixedWas = Time.fixedDeltaTime;
            instance.bornAt = Time.unscaledTime;
            instance.lens = Camera.main;   // sin letreros encima: solo la muerte
            if (instance.lens != null) { instance.maskWas = instance.lens.cullingMask; instance.lens.cullingMask &= ~(1 << DeathReplay.LabelLayer); }
            instance.Beat(at);
        }

        /// <summary>La rata final va a sacar el TNT: después del golpe hay que esperar al reventón.</summary>
        public static void ExpectBlast() { if (instance != null) instance.waitBomb = true; }
        /// <summary>...y revienta: otra vez despacio.</summary>
        public static void Blast(Vector2 at) { if (instance != null && instance.waitBomb) { instance.waitBomb = false; instance.Beat(at); } }

        private void Beat(Vector2 at)
        {
            Beats++;
            beatAt = Time.unscaledTime;
            endAt = beatAt + Still + Ramp + Tail;
            Sfx.PlayPitched(Sfx.Id.Whoosh, 0.9f, 0.45f);
            var cam = CameraFollow.Instance;
            if (cam != null) { cam.CloseUp(0f); cam.FocusOnImpact(at, 6f); cam.CloseUp(Zoom); }
            Apply();
        }

        private void Apply()
        {
            float t = Time.unscaledTime - beatAt;
            float s = PauseMenu.IsOpen && Time.timeScale == 0f ? 0f : Mathf.Lerp(Slowest, 1f, Mathf.SmoothStep(0f, 1f, (t - Still) / Ramp));
            Time.timeScale = s;
            Time.fixedDeltaTime = Mathf.Max(0.001f, fixedWas * Mathf.Max(0.05f, s));   // la física, igual de suave
            Slowed = Mathf.Min(Slowed, s);
        }

        private void Update()
        {
            Apply();
            bool down = Input.GetKeyDown(KeyCode.Space) || Pad.Down(Pad.Btn.South), on = Input.GetKey(KeyCode.Space) || Pad.Held(Pad.Btn.South);
            if (down) skipHeld = 0f; else if (!on) skipHeld = -1f; else if (skipHeld >= 0f) skipHeld += Time.unscaledDeltaTime;
            bool over = waitBomb ? Time.unscaledTime - bornAt > 8f : Time.unscaledTime >= endAt;
            if (over || skipHeld > 0.35f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (fixedWas > 0f) Time.fixedDeltaTime = fixedWas;
            if (lens != null) lens.cullingMask = maskWas;
            if (CameraFollow.Instance != null) CameraFollow.Instance.CloseUp(0f);
            if (instance == this) instance = null;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.depth = -50;
            TrenchGUI.Begin();
            float k = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - bornAt) / 0.25f) * (waitBomb ? 1f : Mathf.Clamp01((endAt - Time.unscaledTime) / 0.3f)), h = 92f * k;
            Flat.Fill(new Rect(0f, 0f, TrenchGUI.VW, h), Flat.Ink);
            Flat.Fill(new Rect(0f, TrenchGUI.VH - h, TrenchGUI.VW, h + 1f), Flat.Ink);
            if (k > 0.9f) Flat.Txt(new Rect(TrenchGUI.VW - 474f, TrenchGUI.VH - 64f, 440f, 34f), "Mantén ESPACIO: saltar", Flat.Body, 22, Flat.Cream, TextAnchor.MiddleRight);
            TrenchGUI.End();
        }
    }
}
