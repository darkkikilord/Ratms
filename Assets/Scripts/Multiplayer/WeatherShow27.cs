using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.27 — La ola de calor se nota: el aire ondula a ras de suelo, la tierra se agrieta y los charcos echan vapor. Solo dibujo.</summary>
    public class HeatFx : MonoBehaviour
    {
        public static int Cracks, Steams; private const int MaxCracks = 240;
        private readonly float[] ground = new float[8]; private float nextScan, nextCrack, nextSteam; private int made;

        internal static bool Surface(float x, float top, float bottom, out float y)
        {
            for (y = top; y > bottom; y -= 0.08f) if (DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y))) return y < top - 0.05f; return false;
        }
        private void Update()
        {
            var cam = Camera.main; if (cam == null) return; float t = Time.time, hh = cam.orthographicSize, hw = hh * cam.aspect; Vector2 c = cam.transform.position; int n = ground.Length;
            float X(int i) => c.x + ((i + 0.5f) / n * 2f - 1f) * hw;
            if (t >= nextScan) { nextScan = t + 0.3f; for (int i = 0; i < n; i++) ground[i] = Surface(X(i), c.y + hh, c.y - hh, out float y) ? y : float.NaN; }
            for (int i = 0; i < n; i++) if (!float.IsNaN(ground[i])) Distortion.Heat(new Vector2(X(i), ground[i] + 0.35f), hw / n * 1.7f, 0.5f + 0.2f * Mathf.Sin(t * 1.3f + i));
            if (t >= nextCrack && made < MaxCracks) { nextCrack = t + (made < 40 ? 0.05f : 0.3f); float x = c.x + Random.Range(-hw, hw); if (Surface(x, c.y + hh, c.y - hh, out float y)) { made++; Crack(new Vector2(x, y)); } }
            if (WaterPools.Count > 0 && t >= nextSteam)
            {
                nextSteam = t + 0.05f; for (int i = 0; i < 4; i++) { float x = c.x + Random.Range(-hw, hw); if (!Surface(x, c.y + hh, c.y - hh, out float y)) continue; var p = new Vector2(x, y + 0.14f); if (!WaterPools.IsWater(p)) continue; Steams++; Fx.PoolSteam(new Vector2(x, WaterPools.SurfaceAt(p) ?? p.y)); break; }
            }
        }
        /// <summary>Una grieta en zigzag, de arriba abajo, con alguna rama.</summary>
        private static void Crack(Vector2 at)
        {
            if (!DestructibleTerrain.TrySampleColorAround(at + Vector2.down * 0.15f, 0.35f, out var c)) return; Cracks++; var dark = new Color32((byte)(c.r * 0.4f), (byte)(c.g * 0.36f), (byte)(c.b * 0.34f), 255); float dir = Random.value < 0.5f ? -1f : 1f; Vector2 p = at;
            for (int k = 0, legs = Random.Range(2, 5); k < legs; k++, dir = -dir) { Vector2 q = p + new Vector2(dir * Random.Range(0.08f, 0.24f), -Random.Range(0.12f, 0.3f)); Scratch(p, q, dark); if (Random.value < 0.4f) Scratch(q, q + new Vector2(dir * Random.Range(0.08f, 0.2f), -Random.Range(0.02f, 0.12f)), dark); p = q; }
        }
        private static void Scratch(Vector2 a, Vector2 b, Color32 c) { int n = Mathf.CeilToInt(Vector2.Distance(a, b) / 0.028f); for (int i = 0; i <= n; i++) DestructibleTerrain.StainAtWorld(Vector2.Lerp(a, b, i / (float)Mathf.Max(1, n)), c, 0, 0.85f); }
    }

    /// <summary>0.99.27 — La lluvia ácida quema: cada gota chisporrotea y deja marca, y en lo llano se hacen charcos verdes. Solo dibujo (el daño, al acabar el turno, como siempre).</summary>
    public class AcidFx : MonoBehaviour
    {
        public static int Marks; public static int Pools => now != null ? now.pools.Count : 0;
        private sealed class Pool { public SpriteRenderer sr; public Vector2 at; public float born; }
        private static AcidFx now; private readonly List<Pool> pools = new(); private int marks; private float nextCheck, nextBubble;
        private void OnEnable() => now = this;
        private void OnDestroy() { if (now == this) now = null; foreach (var p in pools) if (p.sr != null) Destroy(p.sr.gameObject); }

        /// <summary>Lo llama <see cref="RainFx"/> cuando una gota choca.</summary>
        public static void Hit(Vector2 at, bool water)
        {
            if (now == null || Random.value > 0.07f) return; Fx.AcidHiss(at, 1f); if (water) return;
            if (now.marks < 1200) { now.marks++; Marks++; DestructibleTerrain.StainAtWorld(at + Vector2.down * 0.06f, new Color32(62, 72, 24, 255), Random.Range(1, 3), 0.42f); if (Random.value < 0.4f) DestructibleTerrain.StainAtWorld(at + new Vector2(Random.Range(-0.06f, 0.06f), -0.14f), new Color32(150, 190, 50, 255), 0, 0.6f); }
            if (now.pools.Count < 16 && Random.value < 0.35f) now.TryPool(at);
        }
        private static bool Flat(Vector2 at, out float y)
        {
            y = at.y; float lo = 99f, hi = -99f; for (int i = -2; i <= 2; i++) { if (!HeatFx.Surface(at.x + i * 0.2f, at.y + 0.4f, at.y - 0.5f, out float g)) return false; lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); } y = hi; return hi - lo < 0.14f;
        }
        private void TryPool(Vector2 at)
        {
            foreach (var p in pools) if (Mathf.Abs(p.at.x - at.x) < 1.5f && Mathf.Abs(p.at.y - at.y) < 1f) return; if (!Flat(at, out float y)) return;
            var s = GadgetArt.New("CharcoAcido", GadgetArt.AcidPool(pools.Count), 4, transform); s.transform.position = new Vector3(at.x, y + 0.01f, 0f); s.transform.localScale = Vector3.zero; s.flipX = Random.value < 0.5f; pools.Add(new Pool { sr = s, at = new Vector2(at.x, y), born = Time.time });
        }
        private void Update()
        {
            float t = Time.time; foreach (var p in pools) { float k = Mathf.Clamp01((t - p.born) / 12f), w = Mathf.Sqrt(k); p.sr.transform.localScale = new Vector3(0.25f + 0.85f * w, 0.4f + 0.6f * w + 0.04f * Mathf.Sin(t * 3f + p.born), 1f); if (Fxable(p)) GameLights.Add(p.at, 1.1f, new Color(0.7f, 1f, 0.25f), 0.35f * k); }
            if (t >= nextBubble && pools.Count > 0) { nextBubble = t + 0.12f; var p = pools[Random.Range(0, pools.Count)]; Fx.AcidHiss(p.at + new Vector2(Random.Range(-0.35f, 0.35f), 0.04f), 1.2f); }
            if (t < nextCheck) return; nextCheck = t + 0.5f; for (int i = pools.Count - 1; i >= 0; i--) if (!Flat(pools[i].at, out float y) || Mathf.Abs(y - pools[i].at.y) > 0.12f) { Destroy(pools[i].sr.gameObject); pools.RemoveAt(i); }   // le han quitado el suelo
        }
        private static bool Fxable(Pool p) => p.sr.isVisible;
    }

    public partial class NetworkPlayerMovement
    {
        private NetworkTrenchArsenal boostArms;
        /// <summary>0.99.27: la kamikaze corre más.</summary>
        /// <summary>Lo que la arrastra el viento colgada del paracaídas (u/s).</summary>
        public float ChuteDrift { get; set; }
        private float RunBoost { get { if (boostArms == null) boostArms = GetComponent<NetworkTrenchArsenal>(); return boostArms != null ? boostArms.RunBoost : 1f; } }
    }
}
