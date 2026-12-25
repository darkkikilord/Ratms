using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.25 — El teletransporte: se deshace en cubitos, cruzan el aire y se vuelve a montar al otro lado. La rata ya está allí (la física no espera); solo se la esconde hasta que acaba.</summary>
    [DefaultExecutionOrder(900)]
    public class TeleShow : MonoBehaviour
    {
        public const float Seconds = 1f; private const int Side = 6;
        /// <summary>Pruebas: cubitos del último viaje.</summary>
        public static int Cubes, Trips;
        private struct Cube { public SpriteRenderer sr; public Vector2 off; public float delay; public Vector2 curl; }
        private readonly List<Cube> cubes = new(); private readonly List<Renderer> hidden = new(); private RatAppearance rat; private Vector2 from, to; private float t0; private bool flip, done;

        private static readonly List<TeleShow> live = new();
        /// <summary>¿Está esta rata a medio viaje?</summary>
        public static bool Hides(NetworkPlayerMovement m) { foreach (var s in live) if (s != null && s.rat != null && s.rat.gameObject == m.gameObject) return true; return SwapShow.Hides(m); }

        public static void Play(RatAppearance rat, SpriteRenderer body, Vector2 from, Vector2 to)
        {
            if (rat == null || body == null || body.sprite == null || !body.sprite.texture.isReadable) return;
            var s = new GameObject("Teletransporte").AddComponent<TeleShow>(); s.rat = rat; s.from = from; s.to = to; s.t0 = Time.time; s.flip = body.flipX; live.Add(s); Trips++; Cubes = 0;
            var sp = body.sprite; var tex = sp.texture; var r = sp.rect; var px = tex.GetPixels32(); float ppu = sp.pixelsPerUnit, sc = Mathf.Abs(body.transform.lossyScale.y); Vector2 feet = (Vector2)body.transform.position - from;
            for (int y = 0; y < (int)r.height; y += Side)
                for (int x = 0; x < (int)r.width; x += Side)
                {
                    int w = Mathf.Min(Side, (int)r.width - x), h = Mathf.Min(Side, (int)r.height - y), n = 0;
                    for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) if (px[(y + j + (int)r.y) * tex.width + x + i + (int)r.x].a > 20) n++;
                    if (n < 3) continue; Cubes++;
                    var sr = new GameObject("Cubito").AddComponent<SpriteRenderer>(); sr.transform.SetParent(s.transform, false); sr.sprite = Sprite.Create(tex, new Rect(r.x + x, r.y + y, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
                    sr.sharedMaterial = GameLights.Lit; sr.sortingOrder = 61; sr.flipX = s.flip; Vector2 o = new Vector2(x + w * 0.5f, y + h * 0.5f) - sp.pivot; if (s.flip) o.x = -o.x;
                    s.cubes.Add(new Cube { sr = sr, off = feet + o / ppu * sc, delay = 0.34f * (1f - y / r.height) + Random.Range(0f, 0.08f), curl = Random.insideUnitCircle * 0.7f + Vector2.up * 0.5f });
                }
            foreach (var c in s.cubes) c.sr.transform.localScale = new Vector3(sc, sc, 1f);
            foreach (var q in rat.GetComponentsInChildren<Renderer>()) if (!q.forceRenderingOff) { q.forceRenderingOff = true; s.hidden.Add(q); }
            GameLights.Flash(from, 2.6f, 0.6f, new Color(0.45f, 0.95f, 1f), 1f);
        }

        private void LateUpdate()
        {
            float t = (Time.time - t0) / Seconds;
            if (t >= 1f || rat == null) { Destroy(gameObject); return; }
            if (!done && t > 0.5f) { done = true; GameLights.Flash(to, 2.8f, 0.6f, new Color(0.5f, 1f, 0.95f), 1f); }
            foreach (var c in cubes)
            {
                float k = Mathf.Clamp01((t - c.delay) / 0.56f), e = Mathf.SmoothStep(0f, 1f, k), mid = Mathf.Sin(k * Mathf.PI);
                Vector2 p = Vector2.Lerp(from, to, e) + c.off * Mathf.Lerp(1f, 0.45f, mid) + (c.curl + Vector2.up * 0.7f) * mid; c.sr.transform.position = p; c.sr.transform.rotation = Quaternion.Euler(0f, 0f, mid * 220f * c.curl.x);
                float s = Mathf.Lerp(1f, 0.6f, mid) * Mathf.Abs(rat.DrawScale); c.sr.color = Color.Lerp(Color.white, new Color(0.45f, 0.95f, 1f), mid * 0.75f); c.sr.transform.localScale = new Vector3(s, s, 1f);
            }
            if (Time.frameCount % 2 == 0) for (int i = 0; i < 2; i++) { Vector2 at = t < 0.4f ? from : to; if (t < 0.4f || t > 0.5f) Fx.TeleSpark(at + new Vector2(Random.Range(-0.5f, 0.5f), -0.42f)); }
        }

        private void OnDestroy()
        {
            live.Remove(this);
            foreach (var r in hidden) if (r != null) r.forceRenderingOff = false;
            foreach (var c in cubes) if (c.sr != null && c.sr.sprite != null) Destroy(c.sr.sprite);
            if (rat != null) { rat.MakeFace(RatAppearance.Face.Grin, 1f); WorldDamagePopup.SpawnImpact(to + Vector2.up * 0.5f, "¡ZAS!", new Color(0.6f, 0.95f, 1f)); Fx.Sparks(to, 14, new Color(0.7f, 1f, 0.95f, 1f), 1f, 3.5f); }
        }
    }
}
