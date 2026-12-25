using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.23 — LO QUE FLOTA EN EL MAR: barriles, tapas y ratas panza arriba. Suben con las olas, van a la deriva y al rato se hunden. Local y sin red.</summary>
    public class SeaFloaters : MonoBehaviour
    {
        private class Floater { public Transform t; public SpriteRenderer sr; public float x, vx, deep, rot, rise, until, seed; }
        private static SeaFloaters instance; private readonly List<Floater> all = new();
        public static int Count => instance != null ? instance.all.Count : 0;
        public static Vector2 First => Count > 0 ? instance.all[0].t.position : Vector2.zero;

        /// <param name="deep">cuánto se hunde bajo la ola (u)</param>
        public static void Add(Sprite sprite, float x, float vx, float deep, float seconds, float rot = 0f, float scale = 1f, bool flip = false)
        {
            if (sprite == null || WaterDeathZone.Current == null) return;
            if (instance == null) instance = new GameObject("[Flotando]").AddComponent<SeaFloaters>();
            var l = instance.all; if (l.Count >= 14) { Destroy(l[0].t.gameObject); l.RemoveAt(0); }
            var go = new GameObject("flota"); go.transform.SetParent(instance.transform, false);
            var pic = new GameObject("dibujo"); pic.transform.SetParent(go.transform, false); pic.transform.localPosition = -sprite.bounds.center * scale; pic.transform.localScale = Vector3.one * scale;
            var sr = pic.AddComponent<SpriteRenderer>(); GameLights.Light(sr); sr.sprite = sprite; sr.sortingOrder = 40; sr.flipX = flip;
            l.Add(new Floater { t = go.transform, sr = sr, x = x, vx = Mathf.Clamp(vx, -1f, 1f), deep = deep, rot = rot, rise = 1.6f, until = Time.time + seconds, seed = Random.value * 10f });
            instance.Tick(l[^1], 0f);
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var f = all[i]; Tick(f, dt);
                if (Time.time > f.until + 4f) { Destroy(f.t.gameObject); all.RemoveAt(i); }
            }
        }

        private void Tick(Floater f, float dt)
        {
            var sea = WaterDeathZone.Current; if (sea == null) { f.until = -99f; return; }
            f.rise = Mathf.MoveTowards(f.rise, 0f, dt * 1.1f);   // sale a flote después del chapuzón
            float sink = Mathf.Max(0f, Time.time - f.until), drift = 0.10f + 0.12f * Storm.Level + NetworkTurnManager.WindAcceleration * 0.12f;
            f.vx = Mathf.Lerp(f.vx, drift * (f.seed > 5f ? 1f : -1f) - sea.SlopeAt(f.x) * 0.35f, dt * 0.8f);
            float nx = f.x + f.vx * dt; float y = sea.WaveAt(nx) - f.deep;
            if (DestructibleTerrain.IsSolidAtWorld(new Vector2(nx + Mathf.Sign(f.vx) * 0.4f, y))) { f.vx *= -0.6f; f.seed = f.seed > 5f ? 2f : 8f; } else f.x = nx;
            f.t.position = new Vector3(f.x, y - f.rise * f.rise * 0.6f - sink * 0.45f, 0f);
            f.t.rotation = Quaternion.Euler(0f, 0f, f.rot + Mathf.Atan(sea.SlopeAt(f.x)) * Mathf.Rad2Deg * 1.1f + Mathf.Sin(Time.time * 1.3f + f.seed) * 6f);
            f.sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - sink / 3.5f));
            if (f.rise > 0.1f && Random.value < dt * 9f) Fx.Bubbles(new Vector2(f.x, sea.SurfaceY - 0.1f), 1);
        }
        private void OnDestroy() { if (instance == this) instance = null; }
    }
}
