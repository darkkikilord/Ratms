using System.Collections.Generic;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  1.0 — EL VIENTO SE VE. Hojas, papeles, arena o copos según el ambiente, y rachas finas en el aire:
    ///  cuantas más y más tumbadas, más viento. Todo reciclado y local.
    /// </summary>
    public sealed class WindFx : MonoBehaviour
    {
        private static WindFx instance;
        private struct Bit { public SpriteRenderer sr; public Vector2 p, v; public float age, life, spin, size; public byte kind; public Color c; }   // 0 hoja, 1 racha, 2 copo
        private readonly List<Bit> bits = new(); private readonly Stack<SpriteRenderer> spare = new();
        private float owedLeaf, owedStreak;
        private static Sprite streakArt;
        private const int Most = 90;

        /// <summary>El viento del turno, de -1 a 1 (suavizado: no cambia de golpe).</summary>
        public static float Wind01 { get; private set; }
        /// <summary>Ráfagas: de 0 a 1, sin compás fijo.</summary>
        public static float Gust => Mathf.Clamp01(Mathf.PerlinNoise(Time.time * 0.35f, 4.2f) * 1.6f - 0.3f);
        public static int Count => instance != null ? instance.bits.Count : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("Viento visible"); DontDestroyOnLoad(go); instance = go.AddComponent<WindFx>();
        }

        public static void Leaf(Vector2 at, Vector2 v, Color c) { if (instance != null) instance.Add(0, at, v, Random.Range(1.6f, 3f), Random.Range(0.05f, 0.09f), c); }
        public static void Flake(Vector2 at) { if (instance != null) instance.Add(2, at, new Vector2(Random.Range(-1.4f, 1.4f), Random.Range(0.4f, 1.8f)), Random.Range(0.6f, 1.1f), Random.Range(0.05f, 0.08f), Color.white); }

        private void Add(byte kind, Vector2 at, Vector2 v, float life, float size, Color c)
        {
            if (bits.Count >= Most) return;
            var sr = spare.Count > 0 ? spare.Pop() : null;
            if (sr == null) { sr = new GameObject("brizna").AddComponent<SpriteRenderer>(); sr.transform.SetParent(transform, false); }
            sr.sprite = kind == 1 ? streakArt ??= Streak() : SceneryTex.Square; sr.sharedMaterial = GameLights.Lit;
            sr.sortingOrder = kind == 1 ? 66 : Random.value < 0.5f ? 66 : -3; sr.enabled = true;
            bits.Add(new Bit { sr = sr, p = at, v = v, life = life, size = size, spin = Random.Range(-1f, 1f), kind = kind, c = c });
        }

        private static Color LeafColor(BiomeType b) => b switch
        {
            BiomeType.Desert => new Color(0.90f, 0.76f, 0.48f), BiomeType.Arctic => new Color(0.95f, 0.98f, 1f), BiomeType.Dump => Random.value < 0.5f ? new Color(0.86f, 0.84f, 0.76f) : new Color(0.55f, 0.45f, 0.32f),
            BiomeType.Graveyard => new Color(0.42f, 0.34f, 0.28f), _ => Random.value < 0.4f ? new Color(0.80f, 0.50f, 0.16f) : Random.value < 0.5f ? new Color(0.86f, 0.70f, 0.28f) : new Color(0.46f, 0.66f, 0.26f),
        };

        private void Update()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: WindFx");
            var tm = Ratms.Networking.NetworkTurnManager.Instance; float dt = Time.deltaTime;
            float now = tm != null && tm.IsSpawned ? Mathf.Clamp(tm.Wind.Value, -1f, 1f) : 0f;
            Wind01 = Mathf.MoveTowards(Wind01, now, dt * 0.9f);
            var bm = BiomeManager.Instance; var cam = Camera.main; float k = Mathf.Abs(Wind01);
            if (cam != null && bm != null && bm.Current != null && DestructibleTerrain.First != null && LivingGround.Outdoors(bm.Current.type) && k > 0.12f)
            {
                float hh = cam.orthographicSize, hw = hh * cam.aspect, dir = Mathf.Sign(Wind01); Vector2 c = cam.transform.position;
                owedLeaf += dt * k * (3f + 7f * Gust); owedStreak += dt * k * k * (2f + 9f * Gust);
                while (owedLeaf >= 1f) { owedLeaf -= 1f; Add(0, new Vector2(c.x - dir * (hw * Random.Range(0.2f, 1.1f) + 0.5f), c.y + Random.Range(-0.7f, 1f) * hh), new Vector2(dir * (2f + 6f * k), Random.Range(-1f, 0.4f)), hw * 2f / (2f + 6f * k) + 0.5f, Random.Range(0.06f, 0.12f), LeafColor(bm.Current.type)); }
                while (owedStreak >= 1f) { owedStreak -= 1f; Add(1, new Vector2(c.x + Random.Range(-1.1f, 0.7f) * dir * hw, c.y + Random.Range(-0.6f, 0.95f) * hh), new Vector2(dir * (7f + 9f * k), 0f), Random.Range(0.45f, 0.8f), Random.Range(0.8f, 1.7f) * (0.6f + 0.6f * k), Color.white); }
            }
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i]; b.age += dt;
                if (b.age >= b.life) { b.sr.enabled = false; spare.Push(b.sr); bits.RemoveAt(i); continue; }
                float t = b.age / b.life, a = Mathf.Clamp01(Mathf.Min(t * 6f, (1f - t) * 4f));
                if (b.kind == 0) { b.v.x = Mathf.Lerp(b.v.x, Wind01 * 7f, dt * 0.8f); b.v.y = Mathf.Lerp(b.v.y, -0.6f + Mathf.Sin(b.age * 5f + b.spin * 9f) * 1.1f, dt * 2.5f); }
                else if (b.kind == 2) { b.v.y -= 5f * dt; b.v.x += Wind01 * 2f * dt; }
                b.p += b.v * dt;
                // Una hoja que toca tierra se para y se apaga
                if (b.kind == 0 && DestructibleTerrain.IsSolidAtWorld(b.p)) { b.v = Vector2.zero; b.p.y += 0.03f; b.age = Mathf.Max(b.age, b.life * 0.8f); }
                var tr = b.sr.transform; tr.position = new Vector3(b.p.x, b.p.y, 0f); float unit = 1f / Mathf.Max(0.001f, b.sr.sprite.bounds.size.x);
                if (b.kind == 1) { tr.rotation = Quaternion.identity; tr.localScale = new Vector3(b.size * unit * Mathf.Sign(b.v.x), 1f, 1f); b.c.a = 0.34f * a; }
                else { tr.rotation = Quaternion.Euler(0f, 0f, b.age * b.spin * 420f); float flip = b.kind == 0 ? 0.3f + 0.7f * Mathf.Abs(Mathf.Sin(b.age * 6f + b.spin * 5f)) : 1f; tr.localScale = new Vector3(b.size * unit * 1.5f, b.size * unit * flip, 1f); b.c.a = a; }
                b.sr.color = b.c; bits[i] = b;
            }
        }

        private static Sprite Streak()
        {
            var t = new Texture2D(32, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            for (int x = 0; x < 32; x++) t.SetPixel(x, 0, new Color(1f, 1f, 1f, x / 31f));
            t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, 32, 1), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
        }
    }
}
