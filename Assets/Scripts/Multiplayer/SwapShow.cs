using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.26 — El CAMBIAZO: las dos salen volando, se cruzan en el aire y caen mirándose sin entender nada.
    ///  Como en el teletransporte, las ratas ya están en su sitio nuevo; solo se las esconde hasta que aterriza el dibujo.
    /// </summary>
    [DefaultExecutionOrder(900)]
    public class SwapShow : MonoBehaviour
    {
        public const float Warm = 0.42f, Fly = 0.85f;
        /// <summary>Pruebas.</summary>
        public static int Swaps, Landings;
        private class Side { public RatAppearance rat; public SpriteRenderer ghost; public Vector2 from, to; public Color c; public float arc, spin; public bool flip; public readonly List<Renderer> hidden = new(); }
        private readonly Side[] s = new Side[2]; private float t0; private int stage;
        private static readonly List<SwapShow> live = new();
        public static bool Hides(NetworkPlayerMovement m) { foreach (var w in live) if (w != null) foreach (var q in w.s) if (q?.rat != null && q.rat.gameObject == m.gameObject) return true; return false; }

        public static void Play(RatAppearance a, RatAppearance b, Vector2 fromA, Vector2 fromB)
        {
            if (a == null || b == null || a.BodyRenderer == null || b.BodyRenderer == null) return;
            var w = new GameObject("Cambiazo").AddComponent<SwapShow>(); w.t0 = Time.time; live.Add(w); Swaps++;
            w.s[0] = w.Make(a, fromA, fromB, new Color(1f, 0.38f, 0.3f), 1f); w.s[1] = w.Make(b, fromB, fromA, new Color(0.35f, 0.6f, 1f), -0.35f); w.LateUpdate();
            Sfx.Play(Sfx.Id.Drumroll, 0.35f); a.MakeFace(RatAppearance.Face.Grin, Warm); b.MakeFace(RatAppearance.Face.Alert, Warm);
        }
        private Side Make(RatAppearance rat, Vector2 from, Vector2 to, Color c, float arc)
        {
            var body = rat.BodyRenderer; var q = new Side { rat = rat, from = from, to = to, c = c, arc = arc, flip = body.flipX, spin = arc > 0f ? 1f : -1f };
            q.ghost = GadgetArt.New("Volando", body.sprite, 66, transform); q.ghost.flipX = q.flip; float k = Mathf.Abs(body.transform.lossyScale.y); q.ghost.transform.localScale = new Vector3(k, k, 1f);
            foreach (var r in rat.GetComponentsInChildren<Renderer>()) if (!r.forceRenderingOff) { r.forceRenderingOff = true; q.hidden.Add(r); }
            return q;
        }

        private void LateUpdate()
        {
            float t = Time.time - t0; if (s[0]?.rat == null || s[1]?.rat == null) { Destroy(gameObject); return; }
            float f = Mathf.Clamp01((t - Warm) / Fly), dist = Vector2.Distance(s[0].from, s[0].to), high = Mathf.Clamp(1.3f + dist * 0.22f, 1.6f, 4.5f);
            if (stage == 0 && t >= Warm)
            {
                stage = 1; Sfx.Play(Sfx.Id.Whoosh, 0.9f); Sfx.Play(Sfx.Id.Teleport, 0.7f);
                foreach (var q in s) { Fx.Dust(q.from + Vector2.down * 0.4f, Vector2.up, 6); GameLights.Flash(q.from, 2f, 0.7f, q.c, 0.4f); }
            }
            foreach (var q in s)
            {
                float d = q.rat.DrawScale, mid = 0.4f * d; if (!q.ghost.enabled) continue;
                if (f <= 0f)
                {
                    // tiemblan y les giran chispas de su color
                    float w = t / Warm; q.ghost.transform.position = q.from + Vector2.down * mid + Random.insideUnitCircle * (0.05f * w); q.ghost.transform.rotation = Quaternion.identity;
                    if (Random.value < Time.deltaTime * 60f) { float a = t * 16f + Random.value * 6.28f; Fx.SwapTrail(q.from + new Vector2(Mathf.Cos(a) * 0.55f, Mathf.Lerp(-0.45f, 0.6f, Random.value)) * d, q.c); }
                    continue;
                }
                Vector2 c = At(q, f, high); var rot = Quaternion.Euler(0f, 0f, -q.spin * 720f * Mathf.SmoothStep(0f, 1f, f)); q.ghost.transform.SetPositionAndRotation(c - (Vector2)(rot * Vector3.up * mid), rot);
                if (f < 1f) for (int i = 0; i < 2; i++) Fx.SwapTrail(At(q, Mathf.Max(0f, f - Random.value * 0.05f), high), q.c);
            }
            if (stage == 1 && f >= 0.5f) { stage = 2; Vector2 m = (At(s[0], 0.5f, high) + At(s[1], 0.5f, high)) * 0.5f; WorldDamagePopup.SpawnImpact(m + Vector2.up * 0.7f, "¡CAMBIAZO!", new Color(1f, 0.85f, 0.5f)); Sfx.Play(Sfx.Id.Swish, 0.8f); Fx.Sparks(m, 16, new Color(1f, 0.9f, 0.6f, 1f), 1.5f, 5f); }
            if (stage == 2 && f >= 1f) { stage = 3; Destroy(gameObject); }
        }
        private static Vector2 At(Side q, float f, float high)
        {
            float e = Mathf.SmoothStep(0f, 1f, f); return Vector2.Lerp(q.from, q.to, e) + Vector2.up * (Mathf.Sin(f * Mathf.PI) * high * (q.arc > 0f ? 1f : 0.42f));
        }

        private void OnDestroy()
        {
            live.Remove(this); foreach (var q in s) if (q != null) foreach (var r in q.hidden) if (r != null) r.forceRenderingOff = false;
            if (stage < 3) return; Landings++;
            for (int i = 0; i < 2; i++)
            {
                var q = s[i]; if (q.rat == null) continue; Vector2 feet = q.rat.BodyRenderer.transform.position; Fx.LandDust(feet, 0.4f); Sfx.Play(Sfx.Id.Thud, 0.5f, 0.15f); q.rat.Squash(4f);
                q.rat.MakeFace(i == 0 ? RatAppearance.Face.Dizzy : RatAppearance.Face.Shock, 1.8f, 0.05f); q.rat.LookAt(s[1 - i].rat.transform.position.x);
            }
            SpeechBubbles.Say(s[1].rat.transform, UI.Loc.T("¿Eh?"), 1.6f);
        }
    }
}
