using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.21 — GRANIZO DE VERDAD: bolas de hielo que caen, rebotan en el suelo y en las ratas, ruedan y se
    ///  derriten. De vez en cuando, un pedrusco. Es dibujo local; el daño y las abolladuras
    ///  del suelo los decide el servidor (NetworkTurnManager.Weather050).
    /// </summary>
    public sealed class HailFx : MonoBehaviour
    {
        private struct Ball { public Vector2 p, v; public float r, rest; public SpriteRenderer sr; public bool target; }
        private const int Count = 90;
        private readonly List<Ball> balls = new();
        private static HailFx live;
        private static Sprite[] art;
        private float nextTap;
        /// <summary>Pruebas: botes en el suelo y en ratas.</summary>
        public static int Bounces, Bonks;

        public static HailFx Create(Transform parent)
        {
            var go = new GameObject("Granizo"); go.transform.SetParent(parent, false);
            live = go.AddComponent<HailFx>();
            for (int i = 0; i < Count; i++) live.balls.Add(live.New(true));
            return live;
        }
        private void OnDestroy() { if (live == this) live = null; }

        /// <summary>(Todos) Esta cae justo ahí: es la que le da a la rata o abolla el suelo.</summary>
        public static void Aim(Vector2 at, float size)
        {
            if (live == null) return;
            var b = live.Make(size); b.target = true;
            b.v = new Vector2(-1.5f, -16f); b.p = at - b.v * 0.35f;   // llega en 0,35 s
            live.balls.Add(b);
        }

        private static Sprite Art(int i)
        {
            if (art == null || art[0] == null)
            {
                art = new Sprite[3];
                for (int k = 0; k < 3; k++)
                {
                    int n = 5 + k * 3; var p = new World.Scenery.Pix(n, n); float c = (n - 1) * 0.5f;
                    p.Ball(c, c, c, c, World.Scenery.Pix.Hex(0xb8d4ec)); p.Set(Mathf.RoundToInt(c * 0.6f), Mathf.RoundToInt(c * 1.4f), World.Scenery.Pix.Hex(0xffffff));
                    art[k] = World.Scenery.SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 0.5f));
                }
            }
            return art[i];
        }

        private Ball Make(float size)
        {
            var sr = new GameObject("hielo").AddComponent<SpriteRenderer>(); sr.transform.SetParent(transform, false);
            int k = size > 0.15f ? 2 : size > 0.09f ? 1 : 0; sr.sprite = Art(k); sr.sortingOrder = 60; GameLights.Light(sr);
            return new Ball { sr = sr, r = size, rest = 0f };
        }
        private Ball New(bool anywhere) { var b = Make(Random.value < 0.07f ? 0.17f : Random.value < 0.35f ? 0.11f : 0.07f); Place(ref b, anywhere); return b; }

        private static void Place(ref Ball b, bool anywhere)
        {
            var cam = Camera.main; float hh = cam != null ? cam.orthographicSize : 8f, hw = cam != null ? hh * cam.aspect : 14f; Vector2 c = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
            b.rest = 0f; b.v = new Vector2(Random.Range(-2.2f, -0.6f), -Random.Range(12f, 17f));
            b.p = new Vector2(c.x + Random.Range(-hw, hw + 3f), anywhere ? c.y + Random.Range(0f, hh) : c.y + hh + Random.Range(0.3f, 5f));
            // Con techo encima no graniza: se queda esperando fuera de la vista
            for (int i = 0; i < 4 && Covered(b.p); i++) b.p = new Vector2(c.x + Random.Range(-hw, hw + 3f), c.y + hh + Random.Range(0.3f, 5f));
            if (Covered(b.p)) b.rest = 1.2f;
        }
        private static bool Covered(Vector2 p)
        {
            var t = DestructibleTerrain.First; if (t == null) return false;
            float top = t.transform.position.y + t.WorldSize.y;
            for (float y = p.y; y < top; y += 0.4f) if (DestructibleTerrain.IsSolidAtWorld(new Vector2(p.x, y))) return true;
            return false;
        }

        private void Update()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: HailFx.Update");
            float dt = Mathf.Min(Time.deltaTime, 0.04f), wind = NetworkTurnManager.WindAcceleration;
            var cam = Camera.main; float low = cam != null ? cam.transform.position.y - cam.orthographicSize - 1f : -20f;
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var b = balls[i];
                if (b.rest > 0f)
                {
                    b.rest += dt;
                    if (b.rest > 2.6f) { if (b.target) { Destroy(b.sr.gameObject); balls.RemoveAt(i); continue; } Place(ref b, false); }
                }
                else
                {
                    b.v.y -= 14f * dt; b.v.x += wind * 0.3f * dt;
                    Vector2 next = b.p + b.v * dt;
                    if (next.y < low) { if (b.target) { Destroy(b.sr.gameObject); balls.RemoveAt(i); continue; } Place(ref b, false); next = b.p; }
                    else if (DestructibleTerrain.IsSolidAtWorld(next)) next = Bounce(ref b, 0.38f, false);
                    else if (WaterPools.IsWater(next)) { Fx.Sparks(next, 2, new Color(0.8f, 0.9f, 1f, 0.9f), 0.6f, 1.6f); b.rest = 2.4f; }
                    else if (b.v.y < -4f && HitsRat(next, out var rat)) { next = Bounce(ref b, 0.5f, true); if (Near(rat)) Bonk(rat); }
                    b.p = next;
                }
                float melt = b.rest > 0f ? Mathf.Clamp01((2.6f - b.rest) / 1.2f) : 1f;
                b.sr.transform.position = new Vector3(b.p.x, b.p.y, 0f);
                b.sr.transform.Rotate(0f, 0f, -b.v.x * 200f * dt * (b.rest > 0f ? 0f : 1f));
                b.sr.transform.localScale = Vector3.one * Mathf.Max(0.05f, melt);
                balls[i] = b;
            }
        }

        private Vector2 Bounce(ref Ball b, float keep, bool rat)
        {
            float hit = -b.v.y;
            if (hit < 1.6f && !rat) { b.v = Vector2.zero; b.rest = 0.01f; return b.p; }
            // Hacia dónde cae la cuesta: rueda para abajo
            float s = 0f; if (DestructibleTerrain.IsSolidAtWorld(b.p + new Vector2(0.15f, -0.05f))) s -= 1f; if (DestructibleTerrain.IsSolidAtWorld(b.p + new Vector2(-0.15f, -0.05f))) s += 1f;
            b.v = new Vector2(b.v.x * 0.6f + s * hit * 0.2f + Random.Range(-1.2f, 1.2f), Mathf.Abs(b.v.y) * keep * Random.Range(0.7f, 1.1f));
            if (hit > 6f)
            {
                Bounces++;
                if (Time.time > nextTap) { nextTap = Time.time + Random.Range(0.07f, 0.16f); Sfx.Play(Sfx.Id.Tap, 0.1f + b.r, 0.35f); }
                if (b.r > 0.1f) Fx.Sparks(b.p, b.r > 0.15f ? 6 : 2, new Color(0.88f, 0.95f, 1f, 1f), 1f, 2.6f);
            }
            return b.p;
        }

        private static bool HitsRat(Vector2 p, out NetworkPlayerMovement rat)
        {
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || m.Health == null || m.Health.IsDead.Value) continue;
                Vector2 c = m.Health.BodyCenter; if (Mathf.Abs(p.x - c.x) < 0.24f && p.y > c.y && p.y < c.y + 0.45f) { rat = m; return true; }
            }
            rat = null; return false;
        }
        private static bool Near(NetworkPlayerMovement m) { var c = Camera.main; return c == null || Vector2.Distance(c.transform.position, m.transform.position) < c.orthographicSize * 2f; }

        /// <summary>¿Lleva algo de metal en la cabeza?</summary>
        public static bool MetalHat(NetworkPlayerMovement m)
        {
            var a = m != null ? m.GetComponent<RatAppearance>() : null;
            return a != null && a.Look.hat is RatLook.HatType.Brodie or RatLook.HatType.Adrian or RatLook.HatType.Pickelhaube or RatLook.HatType.Minero or RatLook.HatType.Vikingo or RatLook.HatType.Corona;
        }
        private float nextBonk;
        private void Bonk(NetworkPlayerMovement m)
        {
            Bonks++;
            if (Time.time < nextBonk) return; nextBonk = Time.time + 0.18f;
            Sfx.Play(MetalHat(m) ? Sfx.Id.Metal : Sfx.Id.Tap, 0.28f, 0.3f);
        }
    }
}
