using System.Collections.Generic;
using Ratms.World;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.23 — FUEGO DE VERDAD. Las llamas crecen cuando están juntas, echan humo, dejan el suelo negro y,
    ///  donde hay hierba, el fuego CORRE: un frente a cada lado que avanza unos pasos y se apaga. Los pasos los
    ///  decide el servidor (cada uno es una llama más, corta) y no puede volver por donde ya ha quemado.
    /// </summary>
    public partial class FireSystem
    {
        /// <summary>Pruebas: pasos que ha dado el frente y el tamaño de la llama más grande.</summary>
        public static int FrontSteps; public static float Tallest;
        private struct Front { public Vector2 pos; public float dir, next; public int left; }
        private readonly List<Front> fronts = new();
        private readonly List<(Vector2 at, float until)> litSpots = new();
        private const float Step = 0.42f;

        /// <summary>(Servidor) Una llama acaba de caer al suelo: si pisa hierba, sale un frente a cada lado.</summary>
        private void StartFront(Vector2 at)
        {
            if (fronts.Count >= 10 || !LivingGround.GrassAt(at, 0.35f)) return;
            litSpots.RemoveAll(s => Time.time > s.until);
            foreach (var s in litSpots) if (Mathf.Abs(s.at.x - at.x) < 1.3f && Mathf.Abs(s.at.y - at.y) < 1.2f) return;
            litSpots.Add((at, Time.time + 5f));
            int left = WeatherRules.FireLife < 0.8f ? 2 : WeatherRules.FireSpread > 1.05f ? 10 : 6;   // la lluvia lo frena, el calor lo aviva
            for (int s = -1; s <= 1; s += 2) fronts.Add(new Front { pos = at, dir = s, left = left, next = Time.time + 0.35f });
        }

        private void FrontsTick()
        {
            for (int i = fronts.Count - 1; i >= 0; i--)
            {
                var f = fronts[i];
                if (Time.time < f.next) continue;
                float wind = NetworkTurnManager.WindAcceleration * f.dir;
                f.next = Time.time + Mathf.Clamp(0.24f - wind * 0.03f, 0.13f, 0.4f);   // a favor del viento, corre más
                Vector2 to = f.pos + new Vector2(f.dir * Step, 0f);
                if (f.left-- <= 0 || !Ground(ref to) || WaterPools.IsWater(to) || !LivingGround.GrassAt(to, 0.3f)) { fronts.RemoveAt(i); continue; }
                f.pos = to; fronts[i] = f; FrontSteps++; litSpots.Add((to, Time.time + 6f));   // y que esa llama no empiece otro
                float life = Random.Range(1.5f, 2.3f) * WeatherRules.FireLife;
                var tm = NetworkTurnManager.Instance;
                if (tm != null && tm.IsSpawned) tm.IgniteClientRpc(new[] { to }, new[] { Vector2.zero }, new[] { life }); else Spawn(to, Vector2.zero, life);
            }
        }

        /// <summary>El suelo de ese lado, si no es un muro ni un barranco.</summary>
        private static bool Ground(ref Vector2 p)
        {
            for (float y = 0.6f; y > -0.8f; y -= 1f / 32f)
                if (!DestructibleTerrain.IsSolidAtWorld(p + Vector2.up * y) && DestructibleTerrain.IsSolidAtWorld(p + Vector2.up * (y - 1f / 32f))) { p.y += y; return true; }
            return false;
        }

        // ---------------------------------------------------------------- dibujo
        private readonly List<SpriteRenderer> back = new();
        private float nextHeat;

        /// <summary>Cuántas arden pegadas a cada una: de ahí sale su altura.</summary>
        private void HeatTick()
        {
            if (Time.time < nextHeat) return;
            nextHeat = Time.time + 0.12f;
            for (int i = 0; i < flames.Count; i++)
            {
                var a = flames[i]; float n = 0f;
                for (int j = 0; j < flames.Count; j++)
                {
                    if (i == j) continue;
                    float dx = Mathf.Abs(flames[j].pos.x - a.pos.x), dy = Mathf.Abs(flames[j].pos.y - a.pos.y);
                    if (dx < 0.6f && dy < 0.6f) n += 1f - dx / 0.6f;
                }
                a.heat = Mathf.Lerp(a.heat, Mathf.Clamp01(n / 4.5f), 0.35f); flames[i] = a;
            }
        }

        private void Draw()
        {
            HeatTick(); Tallest = 0f;
            while (pool.Count < flames.Count) { pool.Add(NewFlame(70)); back.Add(NewFlame(68)); }
            for (int i = 0; i < pool.Count; i++)
            {
                var sr = pool[i]; var bk = back[i];
                if (i >= flames.Count) { if (sr.enabled) sr.enabled = false; if (bk.enabled) bk.enabled = false; continue; }
                var f = flames[i];
                float lifeT = Mathf.Clamp01(f.life / Mathf.Max(0.01f, f.maxLife)), grow = Mathf.Clamp01(f.age * 4f), own = 0.75f + 0.5f * Mathf.PerlinNoise(f.phase * 7f, 3f);
                float s = grow * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(lifeT * 2.5f)) * own;
                int frame = (int)((Time.time + f.phase) * 13f), size = !f.stuck ? 0 : f.heat > 0.55f ? 2 : f.heat > 0.18f ? 1 : 0;
                sr.enabled = true; sr.sprite = FireArt.Get(size, frame);
                sr.transform.position = new Vector3(f.pos.x, f.pos.y - 0.05f, 0f);
                float lean = Mathf.Clamp(-NetworkTurnManager.WindAcceleration * 6f, -28f, 28f) + Mathf.Sin((Time.time + f.phase) * 5f) * 5f;
                if (!f.stuck && f.vel.sqrMagnitude > 1f) lean = Mathf.Atan2(f.vel.y, f.vel.x) * Mathf.Rad2Deg + 90f;   // volando, la cola detrás
                sr.transform.rotation = Quaternion.Euler(0f, 0f, lean);
                sr.transform.localScale = new Vector3(s, s, 1f); sr.flipX = f.phase > 5f;
                sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(lifeT * 5f));
                Tallest = Mathf.Max(Tallest, sr.sprite.bounds.size.y * s);
                // Detrás, otra más grande y más roja: le da cuerpo al frente
                bk.enabled = f.stuck; if (!f.stuck) continue;
                bk.sprite = FireArt.Get(Mathf.Min(2, size + 1), frame + 4);
                bk.transform.position = new Vector3(f.pos.x + Mathf.Sin(f.phase * 9f) * 0.12f, f.pos.y - 0.08f, 0f);
                bk.transform.rotation = Quaternion.Euler(0f, 0f, lean * 1.3f);
                bk.transform.localScale = new Vector3(s * 0.95f, s * (0.75f + 0.3f * f.heat), 1f); bk.flipX = f.phase <= 5f;
                bk.color = new Color(1f, 0.5f, 0.32f, 0.72f * Mathf.Clamp01(lifeT * 5f));
            }
        }

        private SpriteRenderer NewFlame(int order)
        {
            var go = new GameObject("Llama"); go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sortingOrder = order; sr.sharedMaterial = GameLights.Glow; return sr;
        }
    }

    /// <summary>0.99.23 — Lenguas de fuego en tres tamaños, ocho fotogramas cada una.</summary>
    public static class FireArt
    {
        private static readonly Sprite[] art = new Sprite[24];
        private static readonly int[] Ws = { 12, 18, 26 }, Hs = { 15, 27, 44 };

        public static Sprite Get(int size, int frame)
        {
            size = Mathf.Clamp(size, 0, 2); frame = ((frame % 8) + 8) % 8; int k = size * 8 + frame;
            if (art[k] != null) return art[k];
            int w = Ws[size], h = Hs[size]; var p = new Pix(w, h); float a = frame / 8f * Mathf.PI * 2f, cx = (w - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                // La lengua principal culebrea; dos más cortas a los lados
                float mid = Mathf.Sin(v * 4.6f - a) * 0.34f * v, l = -0.42f + Mathf.Sin(v * 6f - a + 2f) * 0.2f * v, r = 0.44f + Mathf.Sin(v * 6f - a + 4f) * 0.2f * v;
                float hl = 0.5f + 0.13f * Mathf.Sin(a), hr = 0.6f + 0.13f * Mathf.Sin(a + 2.4f);
                for (int x = 0; x < w; x++)
                {
                    float u = (x - cx) / (w * 0.5f), n = (Pix.Noise(x * 0.33f, y * 0.24f - frame * 0.75f, 11 + size) - 0.5f) * 0.5f;
                    float heat = Tongue(u - mid, v, 1f, 0.62f);
                    heat = Mathf.Max(heat, Tongue(u - l, v, hl, 0.42f)); heat = Mathf.Max(heat, Tongue(u - r, v, hr, 0.4f));
                    heat += n * (0.35f + v);
                    if (heat <= 0.06f) continue;
                    p.Set(x, y, heat > 0.74f ? Pix.Hex(0xfffbe0) : heat > 0.54f ? Pix.Hex(0xffe066) : heat > 0.35f ? Pix.Hex(0xffa526) : heat > 0.18f ? Pix.Hex(0xf0601a) : Pix.Hex(0xb02c12));
                }
            }
            return art[k] = SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 0f));
        }
        private static float Tongue(float u, float v, float height, float width)
        {
            v /= height; if (v >= 1f) return -1f;
            float half = width * Mathf.Pow(1f - v, 0.75f) * (0.72f + 0.6f * Mathf.Sin(Mathf.Min(1f, v * 2.6f) * Mathf.PI * 0.5f));
            return (1f - Mathf.Abs(u) / Mathf.Max(0.02f, half)) * (1.12f - 0.75f * v);
        }
    }
}
