using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.26 — El MITIN de la promesa electoral: atril, micro y público con carteles. Si la rata no cumple, le llueven tomates.</summary>
    [DefaultExecutionOrder(905)]
    public class PromiseShow : MonoBehaviour
    {
        /// <summary>Pruebas.</summary>
        public static int Crowd, Thrown, Hits;
        private class Fan { public SpriteRenderer sr, sign; public Sprite[] walk; public Vector2 at; public float seed, away; public bool flip; }
        private struct Shot { public SpriteRenderer sr; public Vector2 from; public float t0, time, high; }
        private readonly List<Fan> fans = new(); private readonly List<Shot> shots = new(); private RatAppearance rat; private SpriteRenderer podium, mic; private float t0, nextThrow, nextCheer, endAt; private int left, mood; private float side;   // mood: 0 discurso, 1 cumple, 2 tomates
        private static readonly Dictionary<RatAppearance, PromiseShow> live = new();

        public static void Begin(RatAppearance rat, bool right)
        {
            if (rat == null || rat.BodyRenderer == null) return; if (live.TryGetValue(rat, out var old) && old != null) Destroy(old.gameObject);
            var s = new GameObject("Mitin").AddComponent<PromiseShow>(); live[rat] = s; s.rat = rat; s.t0 = Time.time; s.endAt = Time.time + 9f; s.side = right ? 1f : -1f; s.Setup();
        }
        private void Setup()
        {
            Crowd = 0; Vector2 feet = rat.BodyRenderer.transform.position; float px = feet.x + side * 0.62f, py = Floor(new Vector2(px, feet.y)) ?? feet.y;
            podium = GadgetArt.New("Atril", GadgetArt.Podium(), 58, transform); podium.transform.position = new Vector3(px, py, 0f); podium.transform.localScale = Vector3.one * 0.72f;
            mic = GadgetArt.New("Micro", GadgetArt.Mic(), 59, transform); mic.transform.position = new Vector3(px - side * 0.06f, py + 0.7f, 0f); mic.flipX = side < 0f; mic.transform.localScale = Vector3.one * 0.7f;
            var r = new System.Random((int)(rat.GetComponent<Unity.Netcode.NetworkObject>().NetworkObjectId * 7919 + (ulong)(feet.x * 13f)));
            for (int i = 0; i < 6; i++)
            {
                float x = feet.x + side * (1.75f + i * 0.52f); float? y = Floor(new Vector2(x, feet.y)); if (y == null) continue;
                var look = RatLook.Random(r); var f = new Fan { walk = RatAppearance.WalkFrames(look.Pack(), new Color32((byte)r.Next(90, 230), (byte)r.Next(90, 230), (byte)r.Next(90, 230), 255)), at = new Vector2(x, y.Value), seed = (float)r.NextDouble() * 9f, flip = side > 0f };
                f.sr = GadgetArt.New("Publico", f.walk[0], i % 2 == 0 ? 4 : 6, transform); f.sr.flipX = f.flip; f.sr.transform.localScale = Vector3.one * 0.68f; f.sr.transform.position = f.at + Vector2.right * side * 3f; if (i % 2 == 1) f.sign = GadgetArt.New("Cartel", GadgetArt.Sign(i / 2), 3, transform);
                fans.Add(f); Crowd++;
            }
            Fx.Dust(new Vector2(px, py), Vector2.up, 6); Sfx.Play(Sfx.Id.Wood, 0.6f, 0.1f);
        }
        private static float? Floor(Vector2 at) { bool air = false; for (float y = at.y + 1.6f; y > at.y - 2.2f; y -= 0.05f) { bool s = DestructibleTerrain.IsSolidAtWorld(new Vector2(at.x, y)); if (!s) air = true; else if (air) return y; } return null; }

        /// <summary>El resultado: cumple (vienen los misiles) o no (tomates).</summary>
        public static void Result(RatAppearance rat, bool kept)
        {
            if (rat == null || !live.TryGetValue(rat, out var s) || s == null) return; s.mood = kept ? 1 : 2; s.left = kept ? 0 : 5 + s.fans.Count * 2; s.nextThrow = Time.time + 0.9f; s.endAt = Time.time + (kept ? 3.4f : 4.6f); s.nextCheer = 0f;
            foreach (var f in s.fans) if (f.sign != null && !kept) f.sign.enabled = false;
            if (!kept) rat.MakeFace(RatAppearance.Face.Gulp, 1f);
        }

        private void LateUpdate()
        {
            float now = Time.time, t = now - t0; if (rat == null || now > endAt) { Destroy(gameObject); return; }
            float leave = Mathf.Clamp01((now - (endAt - 0.9f)) / 0.9f); var fade = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(leave * 2f - 1f)); podium.color = mic.color = fade;
            foreach (var f in fans)
            {
                // llegan corriendo, saltan de emoción y se van
                float come = Mathf.Clamp01(t / 0.9f - f.seed * 0.03f), run = (1f - come) * 3f + leave * 3.4f, hop = mood == 1 ? 0.26f : mood == 2 ? 0.1f : 0.08f, beat = mood == 0 ? 6f : 11f; bool moving = come < 1f || leave > 0f;
                float up = moving ? 0f : Mathf.Abs(Mathf.Sin(now * beat + f.seed)) * hop; Vector2 p = f.at + new Vector2(side * run, up); if (run > 0.1f) { var g = Floor(new Vector2(p.x, f.at.y)); if (g != null) p.y = g.Value; }
                f.sr.sprite = f.walk[moving ? (int)(now * 12f + f.seed) % 4 : up > hop * 0.5f ? 1 : 0]; f.sr.flipX = leave > 0f ? !f.flip : f.flip; f.sr.transform.position = p; f.sr.color = fade;
                if (f.sign != null) { f.sign.transform.SetPositionAndRotation(p + new Vector2(-side * 0.12f, 0.4f + up * 0.6f), Quaternion.Euler(0f, 0f, Mathf.Sin(now * 5f + f.seed) * 9f)); f.sign.color = fade; }
            }
            if (now >= nextCheer && fans.Count > 0 && leave <= 0f)
            {
                nextCheer = now + (mood == 0 ? 1.3f : 0.5f); var f = fans[Random.Range(0, fans.Count)]; if (mood != 2) Sfx.PlayPitched(Sfx.Id.Squeak, 0.35f, Random.Range(0.9f, 1.4f)); else Sfx.PlayPitched(Sfx.Id.Laugh, 0.3f, Random.Range(1.1f, 1.5f));
                if (mood == 1) WorldDamagePopup.SpawnImpact(f.at + Vector2.up * 1f, "¡BRAVO!", new Color(0.7f, 1f, 0.55f)); else if (mood == 2 && Random.value < 0.5f) WorldDamagePopup.SpawnImpact(f.at + Vector2.up * 1f, "¡BUUU!", new Color(1f, 0.6f, 0.5f));
            }
            if (left > 0 && now >= nextThrow)
            {
                left--; nextThrow = now + Random.Range(0.08f, 0.2f); Thrown++; Vector2 from = fans.Count > 0 ? fans[Random.Range(0, fans.Count)].at + Vector2.up * 0.5f : (Vector2)rat.transform.position + new Vector2(side * 4f, 1f);
                shots.Add(new Shot { sr = GadgetArt.New("Tomate", GadgetArt.Tomato(), 64, transform), from = from, t0 = now, time = Random.Range(0.45f, 0.65f), high = Random.Range(0.8f, 1.7f) }); Sfx.Play(Sfx.Id.Throw, 0.25f, 0.3f);
            }
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i]; float k = (now - s.t0) / s.time; Vector2 to = (Vector2)rat.BodyRenderer.transform.position + Vector2.up * 0.5f * rat.DrawScale;
                if (k >= 1f) { Hits++; Fx.TomatoBurst(to + Random.insideUnitCircle * 0.15f, s.from); rat.TomatoHit(s.from); Destroy(s.sr.gameObject); shots.RemoveAt(i); continue; }
                s.sr.transform.SetPositionAndRotation(Vector2.Lerp(s.from, to, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * s.high), Quaternion.Euler(0f, 0f, now * 700f * side));
            }
        }
        private void OnDestroy() { if (rat != null && live.TryGetValue(rat, out var s) && s == this) live.Remove(rat); }
    }
}
