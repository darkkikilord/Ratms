using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.2 — LUCES DE VERDAD (URP 2D). Un solo objeto que vive toda la sesión:
    ///
    ///   · LUZ GENERAL de cada ambiente (la feria de noche, violeta y oscura; el
    ///     desierto, cálido...) y de cada clima.
    ///   · LUCES SUELTAS: explosiones, fogonazos, fuego, lava, proyectiles, lámpara
    ///     de minero, cajas legendarias y las farolas y neones cercanos del fondo.
    ///
    ///  Funciona "a pedir": cada fotograma quien quiera alumbrar llama a
    ///  <see cref="Add"/> (o a <see cref="Flash"/> para un destello que se apaga
    ///  solo) y aquí se reparten entre un grupo fijo de luces. Si se piden más de
    ///  las que hay, ganan las más fuertes: 40 explosiones no hunden el juego.
    ///
    ///  Quién recibe luz lo dice su MATERIAL: <see cref="Lit"/> (casi todo),
    ///  <see cref="Ground"/> (terreno, con filo de luz) y <see cref="Rat"/> (nunca
    ///  del todo a oscuras). Lo que brilla solo usa <see cref="Glow"/>. Lo que no se
    ///  toca (marcadores, textos) sigue como siempre. Todo es local y solo visual.
    /// </summary>
    [DefaultExecutionOrder(400)]   // después de la cámara y del fondo
    public sealed partial class GameLights : MonoBehaviour
    {
        private struct Spot { public Vector2 p; public float r, k; public Color c; }
        private struct Burst { public Vector2 p; public float r, k, at, dur; public Color c; }

        private static GameLights instance;
        private static readonly List<Spot> asked = new();
        private static readonly List<Burst> bursts = new();

        // ---------- Ajuste (Opciones → Luces) ----------
        private static int level = -1;
        /// <summary>0 = todas, 1 = pocas, 2 = apagadas.</summary>
        public static int Level
        {
            get { if (level < 0) level = Mathf.Clamp(PlayerPrefs.GetInt("opt_lights", 0), 0, 2); return level; }
            set { level = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("opt_lights", level); }
        }
        /// <summary>Para las pruebas: cambia el nivel sin guardarlo (-1 = volver al guardado).</summary>
        public static void TestLevel(int v) => level = v;
        private static int MaxSpots => Level == 0 ? 48 : 16;

        /// <summary>Luces sueltas encendidas en el último fotograma (pruebas).</summary>
        public static int Active { get; private set; }
        public static Color Ambient { get; private set; } = Color.white;

        // ---------- Materiales ----------
        private static Material lit, ground, rat, glow, smoke, flame, ember, falling;
        public static Material Lit => lit != null ? lit : lit = Make("Luz/Iluminado", "Iluminado");
        public static Material Ground
        {
            get { if (ground == null) { ground = Make("Luz/Iluminado", "Terreno"); ground.SetFloat("_Rim", 1f); ground.SetFloat("_RimPx", 2f); } return ground; }
        }
        public static Material Rat
        {
            get { if (rat == null) { rat = Make("Luz/Iluminado", "Rata"); rat.SetFloat("_Floor", 0.62f); } return rat; }
        }
        public static Material Glow
        {
            get { if (glow == null) { glow = Make("Luz/Brillo", "Brillo"); glow.SetFloat("_Boost", 1.7f); } return glow; }
        }
        /// <summary>0.99.5: humo, polvo y bruma de píxeles (recibe luz).</summary>
        public static Material Smoke => smoke != null ? smoke : smoke = Make("Luz/Humo", "Humo");
        /// <summary>0.99.5: bolas de fuego (como el humo, pero brillan solas).</summary>
        public static Material Flame
        {
            get { if (flame == null) { flame = Make("Luz/Humo", "Llama"); flame.SetFloat("_Fire", 1f); } return flame; }
        }
        /// <summary>0.99.5: tierra al rojo de los cráteres.</summary>
        public static Material Ember => ember != null ? ember : ember = Make("Luz/Brasa", "Brasa");
        /// <summary>0.99.6: tierra que se derrumba.</summary>
        public static Material Falling => falling != null ? falling : falling = Make("Luz/Derrumbe", "Derrumbe");
        /// <summary>1.0: mallas de colores que reciben luz (hierba y nieve).</summary>
        public static Material Plain => plain != null ? plain : plain = Make("Luz/Malla", "Malla");
        private static Material plain;
        private static Material Make(string path, string name)
        {
            var sh = Resources.Load<Shader>(path);
            if (sh == null || !sh.isSupported) { Debug.LogError("[Luces] No se puede usar el shader " + path); sh = Shader.Find("Sprites/Default"); }
            return new Material(sh) { name = name, hideFlags = HideFlags.DontSave };
        }

        /// <summary>Este sprite recibe luz.</summary>
        public static SpriteRenderer Light(SpriteRenderer sr) { if (sr != null) sr.sharedMaterial = Lit; return sr; }

        // ---------- Pedir luz ----------
        /// <summary>Alumbra ESTE fotograma (hay que pedirlo en cada uno).</summary>
        public static void Add(Vector2 at, float radius, Color color, float strength)
        {
            if (radius > 0.05f && strength > 0.02f && asked.Count < 512) asked.Add(new Spot { p = at, r = radius, c = color, k = strength });
        }
        /// <summary>Destello que se apaga solo.</summary>
        public static void Flash(Vector2 at, float radius, float seconds, Color color, float strength)
        {
            if (bursts.Count >= 96) bursts.RemoveAt(0);
            bursts.Add(new Burst { p = at, r = radius, c = color, k = strength, at = Time.time, dur = Mathf.Max(0.02f, seconds) });
        }

        public static readonly Color Fire = new Color(1f, 0.55f, 0.2f), Warm = new Color(1f, 0.8f, 0.5f), Lava = new Color(1f, 0.42f, 0.1f);

        // ------------------------------------------------------------------
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("Luces");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameLights>();
        }

        private Light2D sun;
        private readonly List<Light2D> pool = new();
        private readonly List<Vector2> flames = new();
        private readonly Dictionary<long, (Vector2 sum, int n)> cells = new();
        private readonly List<Transform> shots = new();
        private float nextScan;
        private static readonly System.Comparison<Spot> stronger = (a, b) => (b.k * b.r).CompareTo(a.k * a.r);

        private void Awake()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            var probe = new GameObject("sonda").AddComponent<SpriteRenderer>();
            Debug.Log($"[Luces] Render: {(rp != null ? rp.GetType().Name : "integrado (¡sin luces 2D!)")} · material de serie: {(probe.sharedMaterial != null ? probe.sharedMaterial.name : "ninguno")}");
            Destroy(probe.gameObject);
            sun = NewLight("Luz general", Light2D.LightType.Global);
            sun.color = Color.white; sun.intensity = 1f;
            BuildPost();
        }

        private Light2D NewLight(string name, Light2D.LightType type)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light2D>();
            if (type != Light2D.LightType.Point) l.lightType = type;   // con el objeto ya activo: antes de su Awake, Unity da error
            l.shadowsEnabled = false;
            if (type == Light2D.LightType.Point) { l.pointLightInnerRadius = 0f; l.falloffIntensity = 0.55f; }
            return l;
        }

        /// <summary>Luz general de cada ambiente (en espacio lineal: 0,45 se ve como un 70 %).</summary>
        private static Color AmbientOf(BiomeType b) => b switch
        {
            BiomeType.Sewer => new Color(0.42f, 0.54f, 0.42f),
            BiomeType.Kitchen => new Color(0.92f, 0.84f, 0.74f),
            BiomeType.Dump => new Color(0.86f, 0.78f, 0.72f),
            BiomeType.Arctic => new Color(0.84f, 0.92f, 1f),
            BiomeType.Desert => new Color(1f, 0.93f, 0.82f),
            BiomeType.Graveyard => new Color(0.62f, 0.64f, 0.88f),
            BiomeType.Factory => new Color(0.60f, 0.52f, 0.46f),
            BiomeType.Hemicycle => new Color(0.74f, 0.64f, 0.54f),
            BiomeType.Bar => new Color(0.56f, 0.44f, 0.42f),
            BiomeType.Fair => new Color(0.46f, 0.40f, 0.62f),
            _ => Color.white,
        };
        private static Color WeatherOf(Weather w) => w switch
        {
            Weather.Noche => new Color(0.34f, 0.40f, 0.66f),
            Weather.Tormenta => new Color(0.66f, 0.70f, 0.82f),
            Weather.Lluvia => new Color(0.84f, 0.88f, 0.95f),
            Weather.Granizo => new Color(0.80f, 0.86f, 0.96f),
            Weather.Tornado => new Color(0.80f, 0.76f, 0.70f),
            Weather.Acido => new Color(0.88f, 0.96f, 0.72f),
            _ => Color.white,
        };

        private void LateUpdate()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: GameLights.LateUpdate");
            var bm = BiomeManager.Instance;
            bool playing = bm != null && bm.Current != null;
            bool night = playing && WeatherFx.Current == Weather.Noche;
            Color goal = Color.white;
            if (playing && (Level < 2 || night)) goal = (Level < 2 ? AmbientOf(bm.Current.type) : Color.white) * WeatherOf(WeatherFx.Current) * Storm.Light * (Level < 2 ? SkyLife.Light : Color.white);   // 1.0: y anochece
            if (night) { goal.r = Mathf.Max(goal.r, 0.16f); goal.g = Mathf.Max(goal.g, 0.18f); goal.b = Mathf.Max(goal.b, 0.30f); }   // la negrura la pone NightOverlay
            goal *= Ratms.Networking.RouletteShow.Light;   // 0.99.28: la ruleta se juega a oscuras
            goal.a = 1f;
            Ambient = playing ? Color.Lerp(Ambient, goal, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f)) : goal;
            sun.color = Ambient;
            DressCamera(playing);

            if (playing && (Level < 2 || night)) Collect(night);
            else { asked.Clear(); bursts.Clear(); }
            Spread();
        }

        private void Collect(bool night)
        {
            float now = Time.time;
            // Destellos: golpe de luz y caída rápida
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                var b = bursts[i];
                float t = (now - b.at) / b.dur;
                if (t >= 1f || t < 0f) { bursts.RemoveAt(i); continue; }
                float k = (1f - t) * (1f - t);
                Add(b.p, b.r * (0.75f + 0.25f * k), Color.Lerp(b.c, new Color(1f, 0.95f, 0.85f), k * k * 0.6f), b.k * k);
            }

            // Fuego: una luz por cada charco de llamas, no una por llama
            FireSystem.CopyFlamePositions(flames);
            if (flames.Count > 0)
            {
                cells.Clear();
                foreach (var f in flames)
                {
                    long key = ((long)Mathf.FloorToInt(f.x / 1.3f) << 32) ^ (uint)Mathf.FloorToInt(f.y / 1.3f);
                    cells.TryGetValue(key, out var c);
                    cells[key] = (c.sum + f, c.n + 1);
                }
                foreach (var kv in cells)
                {
                    float flick = 0.85f + 0.15f * Mathf.PerlinNoise(now * 9f, (kv.Key & 1023) * 0.37f);
                    Add(kv.Value.sum / kv.Value.n + Vector2.up * 0.25f, 2.3f + 0.25f * Mathf.Min(6, kv.Value.n), Fire, (0.55f + 0.12f * Mathf.Min(6, kv.Value.n)) * flick);
                    if (kv.Value.n >= 2) Distortion.Heat(kv.Value.sum / kv.Value.n + Vector2.up * 0.9f, 1.5f, 1f);
                }
            }

            // Lava: los puntos van cada 12 px; con uno de cada tres sobra
            var lava = TerrainFeatures050.LavaGlow;
            for (int i = 1; i < lava.Count; i += 3) Add(lava[i], 2.4f, Lava, 0.55f + 0.12f * Mathf.Sin(now * 1.7f + i));

            // Ratas: la del turno se distingue un poco, y el casco de minero alumbra
            var tm = NetworkTurnManager.Instance;
            ulong cur = tm != null && tm.IsSpawned ? tm.CurrentRatId.Value : ulong.MaxValue;
            float dark = 1f - Mathf.Clamp01(Ambient.maxColorComponent);
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || !m.IsSpawned) continue;
                bool turn = m.NetworkObjectId == cur;
                bool miner = m.LookCode.Value != 0 && RatLook.Unpack(m.LookCode.Value).hat == RatLook.HatType.Minero;
                if (!turn && !miner && !night) continue;
                var h = m.GetComponent<NetworkHealth>();
                if (h == null || h.IsDead.Value) continue;
                Vector2 b = h.BodyCenter;
                if (turn || night) Add(b, turn ? 3.2f : 1.8f, Warm, (turn ? 0.55f : 0.35f) * dark);
                if (miner) Add(b + new Vector2(m.FacingRight ? 1.9f : -1.9f, 0.3f), 4.4f, new Color(1f, 0.93f, 0.7f), 0.25f + 0.9f * dark);
            }

            // Proyectiles en vuelo
            if (now >= nextScan)
            {
                nextScan = now + 0.2f;
                shots.Clear();
                foreach (var g in FindObjectsByType<NetworkMissile>(FindObjectsSortMode.None)) shots.Add(g.transform);
                foreach (var g in FindObjectsByType<NetworkGrenade>(FindObjectsSortMode.None)) shots.Add(g.transform);
                if (night) foreach (var g in FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None)) shots.Add(g.transform);
            }
            foreach (var s in shots) if (s != null) Add(s.position, 1.9f, Fire, 0.7f);
        }

        /// <summary>Reparte lo pedido entre las luces que hay (lo que no se ve en pantalla no cuenta).</summary>
        private void Spread()
        {
            var cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                float hh = cam.orthographicSize, hw = hh * cam.aspect;
                Vector2 c = cam.transform.position;
                for (int i = asked.Count - 1; i >= 0; i--)
                {
                    var s = asked[i];
                    if (Mathf.Abs(s.p.x - c.x) > hw + s.r || Mathf.Abs(s.p.y - c.y) > hh + s.r) { asked[i] = asked[asked.Count - 1]; asked.RemoveAt(asked.Count - 1); }
                }
            }
            int max = MaxSpots;
            if (asked.Count > max) asked.Sort(stronger);
            int n = Mathf.Min(asked.Count, max);
            while (pool.Count < n) pool.Add(NewLight("Luz", Light2D.LightType.Point));
            for (int i = 0; i < pool.Count; i++)
            {
                var l = pool[i];
                if (i >= n) { if (l.enabled) l.enabled = false; continue; }
                var s = asked[i];
                l.transform.position = new Vector3(s.p.x, s.p.y, 0f);
                l.pointLightOuterRadius = s.r;
                l.color = s.c;
                l.intensity = s.k;
                if (!l.enabled) l.enabled = true;
            }
            Active = n;
            asked.Clear();
        }
    }
}
