using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  1.0 — EL SUELO ESTÁ VIVO (votado por Lucy). Todo es local y solo visual:
    ///   · HIERBA que se inclina con el viento, se aparta al paso, se tumba con las explosiones y arde;
    ///   · NIEVE que cuaja donde se ve el cielo, se pisa y se derrite (LivingGround.Snow.cs);
    ///   · HUELLAS de sangre, de arena y de nieve (LivingGround.Steps.cs);
    ///   · SOL que entra por los agujeros (LivingGround.Sun.cs).
    ///  Trabaja por columnas de <see cref="Step"/> píxeles: de cada una apunta sus suelos (tierra con aire encima).
    /// </summary>
    [DefaultExecutionOrder(350)]
    public sealed partial class LivingGround : MonoBehaviour
    {
        private const int Step = 3;
        private static LivingGround instance;
        private DestructibleTerrain land;
        private float ppu, ox, oy; private int wPx, hPx;
        private float nextShape; private bool shapeDirty;
        private BiomeType biome;
        private readonly List<Vector2> flames = new();
        private float nextFire;
        public static bool Outdoors(BiomeType b) => b is BiomeType.Meadow or BiomeType.Dump or BiomeType.Arctic or BiomeType.Desert or BiomeType.Graveyard;

        // Para las pruebas
        public static bool Ready(DestructibleTerrain t) => instance != null && instance.land == t;
        public static int Blades => instance != null ? instance.grass.Count : 0;
        public static int BladesAlive { get { int n = 0; if (instance != null) foreach (var b in instance.grass) if (b.alive) n++; return n; } }
        /// <summary>Cuánto se inclina, de media, la que se ve.</summary>
        public static float MeanBend { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("Suelo vivo"); DontDestroyOnLoad(go);
            instance = go.AddComponent<LivingGround>();
        }
        private void OnEnable() => DestructibleTerrain.ShapeChanged += OnShape;
        private void OnDisable() => DestructibleTerrain.ShapeChanged -= OnShape;
        // Lo caro se reparte: nunca en el fotograma de la explosión, y un trozo en cada uno de los siguientes
        private void OnShape() { if (!shapeDirty) nextShape = Mathf.Max(nextShape, Time.time + 0.05f); shapeDirty = true; }
        private int shapeStep;
        private void ShapeTick()
        {
            if (shapeStep == 0)
            {
                if (!shapeDirty || Time.time < nextShape) return;
                shapeDirty = false; nextShape = Time.time + 0.2f; CheckRoots(); shapeStep = 1; return;
            }
            if (SnowShape(shapeStep - 1)) { shapeStep = 0; sunDirty = true; nextSun = Mathf.Max(nextSun, Time.time + 0.02f); } else shapeStep++;
        }

        private void LateUpdate()
        {
            var t = DestructibleTerrain.First;
            var bm = BiomeManager.Instance;
            if (t == null || !t.HasPixels || bm == null || bm.Current == null) { if (land != null || grassView != null) Clear(); return; }
            using var perfFrame = PerfProbe.Time("cada fotograma: LivingGround");
            if (t != land || bm.Current.type != biome || t.MapWidth != wPx) { if (!Settled(t)) return; Build(t, bm.Current.type); }
            ShapeTick();
            if (Time.time >= nextFire) { nextFire = Time.time + 0.15f; FireSystem.CopyFlamePositions(flames); Burn(); MeltByFire(); }
            GrassTick(); SnowTick(); StepsTick(); SunTick();
        }

        // El mapa se pinta en varios pasos: se espera a que lleve un momento quieto
        private DestructibleTerrain seen; private float seenAt; private int seenVersion;
        private bool Settled(DestructibleTerrain t)
        {
            if (seen != t || seenVersion != t.SolidVersion) { seen = t; seenVersion = t.SolidVersion; seenAt = Time.time; return false; }
            return Time.time > seenAt + 0.4f;
        }

        private void Clear()
        {
            land = null; wPx = 0;
            grass.Clear(); if (grassView != null) Destroy(grassView); if (grassMesh != null) Destroy(grassMesh); grassView = null; grassMesh = null;
            ClearSnow(); ClearSun(); walkers.Clear();
        }

        private void Build(DestructibleTerrain t, BiomeType b)
        {
            Clear();
            land = t; biome = b; ppu = t.PixelsPerUnit; wPx = t.MapWidth; hPx = Mathf.RoundToInt(t.WorldSize.y * ppu);
            ox = t.transform.position.x; oy = t.transform.position.y;
            Sow(); BuildSnow(); BuildSun();
            shapeDirty = false; shapeStep = 0;
        }

        private Vector2 World(float x, float y) => new(ox + x / ppu, oy + y / ppu);

        /// <summary>Una explosión: tumba la hierba, funde la nieve. Lo llama <c>Fx.Explosion</c>.</summary>
        public static void Blast(Vector2 at, float radius)
        {
            var g = instance; if (g == null || g.land == null) return;
            float reach = radius * 3.2f + 1f;
            for (int i = 0; i < g.grass.Count; i++)
            {
                var s = g.grass[i]; if (!s.alive) continue;
                Vector2 d = g.World(s.x, s.y) - at; float m = d.magnitude;
                if (m > reach) continue;
                float k = 1f - m / reach;
                s.vel += Mathf.Sign(d.x) * k * 26f; if (m < radius * 1.5f) s.burn = Mathf.Max(s.burn, 0.01f);
                g.grass[i] = s;
            }
            g.MeltAt(at, radius * 1.7f, 1f);
        }

        /// <summary>Un golpe de aire (disparo, aspiradora): tumba la hierba hacia ese lado y no quema nada.</summary>
        public static void Puff(Vector2 at, Vector2 dir, float reach, float k)
        {
            var g = instance; if (g == null || g.land == null) return;
            for (int i = 0; i < g.grass.Count; i++)
            {
                var s = g.grass[i]; if (!s.alive) continue;
                float m = (g.World(s.x, s.y) - at).magnitude; if (m > reach) continue;
                s.vel += (dir.x >= 0f ? 1f : -1f) * (1f - m / reach) * 22f * k; g.grass[i] = s;
            }
        }

        // ================================================================= hierba
        private struct Blade { public float x, y, h, lean, bend, vel, burn, wide; public Color32 c; public bool alive; }
        private readonly List<Blade> grass = new();
        private GameObject grassView; private Mesh grassMesh;
        private Vector3[] gv; private Color32[] gc;

        private void Sow()
        {
            // Solo donde el ambiente tiene verde (y solo sobre lo verde: ni en los sacos ni en el tanque)
            float dens = biome switch { BiomeType.Meadow => 1f, BiomeType.Graveyard => 0.75f, BiomeType.Dump => 0.5f, BiomeType.Sewer => 0.35f, _ => 0f };
            if (dens <= 0f) return;
            var rng = new System.Random(1234);
            float R() => (float)rng.NextDouble();
            for (int x = 2; x < wPx - 2 && grass.Count < 5200; x += 2)
            {
                bool under = false;
                for (int y = hPx - 2; y > 2; y--)
                {
                    if (!land.SolidPx(x, y)) continue;
                    // suelo: hueco de verdad por encima
                    int free = 0; while (free < 14 && y + 1 + free < hPx && !land.SolidPx(x, y + 1 + free)) free++;
                    var c = land.ColorPx(x, y);
                    bool green = c.g > c.r * 0.98f && c.g > c.b * 1.12f && c.g > 44;
                    if (free >= 9 && green && R() < dens)
                    {
                        // a matas: unas zonas altas, otras casi peladas
                        float tuft = Mathf.PerlinNoise(x * 0.021f, 3.7f) * 0.75f + Mathf.PerlinNoise(x * 0.11f, 9.1f) * 0.25f;
                        float h = Mathf.Lerp(3f, 11.5f, Mathf.Clamp01(tuft * 1.5f - 0.35f)) * (0.65f + 0.6f * R()) * (under ? 0.6f : 1f);
                        float k = 0.78f + 0.5f * R();
                        var tip = new Color32((byte)Mathf.Min(255, c.r * k + 14 * R()), (byte)Mathf.Min(255, c.g * k + 16), (byte)Mathf.Min(255, c.b * k), 255);
                        grass.Add(new Blade { x = x + R() * 2f, y = y + 1, h = Mathf.Min(h, free), lean = (R() - 0.5f) * 0.5f, wide = 1.1f + R() * 0.7f, c = tip, alive = true });
                    }
                    under = true;
                    while (y > 2 && land.SolidPx(x, y)) y--;   // al siguiente hueco
                }
            }
            if (grass.Count == 0) return;
            int n = grass.Count; gv = new Vector3[n * 5]; gc = new Color32[n * 5]; var tri = new int[n * 9];
            for (int i = 0; i < n; i++)
            {
                int k = i * 5, q = i * 9; var b = grass[i];
                Color32 low = Color32.Lerp(b.c, new Color32(20, 30, 14, 255), 0.45f), mid = Color32.Lerp(b.c, low, 0.4f), top = Color32.Lerp(b.c, new Color32(236, 246, 170, 255), 0.22f);
                gc[k] = gc[k + 1] = low; gc[k + 2] = gc[k + 3] = mid; gc[k + 4] = top;
                tri[q] = k; tri[q + 1] = k + 2; tri[q + 2] = k + 1; tri[q + 3] = k + 1; tri[q + 4] = k + 2; tri[q + 5] = k + 3; tri[q + 6] = k + 2; tri[q + 7] = k + 4; tri[q + 8] = k + 3;
            }
            (grassView, grassMesh) = MeshView("Hierba", 3);   // delante de la tierra y detrás de las ratas
            grassMesh.vertices = gv; grassMesh.colors32 = gc; grassMesh.triangles = tri; grassMesh.bounds = AllMap();
        }

        private Bounds AllMap() => new(new Vector3(ox + wPx / ppu * 0.5f, oy + hPx / ppu * 0.5f, 0f), new Vector3(wPx / ppu + 20f, hPx / ppu + 40f, 1f));

        private (GameObject, Mesh) MeshView(string name, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = GameLights.Plain; r.sortingOrder = order;
            return (go, m);
        }

        private void CheckRoots()
        {
            int flying = 0;
            for (int i = 0; i < grass.Count; i++)
            {
                var b = grass[i]; if (!b.alive) continue;
                int x = (int)b.x, y = (int)b.y;
                if (land.SolidPx(x, y - 1) || land.SolidPx(x, y - 2)) { if (!land.SolidPx(x, y + 2)) continue; }   // si no, la ha tapado la tierra
                b.alive = false; grass[i] = b;
                if (flying++ < 26 && Random.value < 0.4f) WindFx.Leaf(World(b.x, b.y), new Vector2(Random.Range(-2f, 2f), Random.Range(1f, 4f)), b.c);
            }
        }

        /// <summary>0.99.23 — ¿Queda hierba viva a menos de <paramref name="reach"/> de ese punto? (el fuego corre por ella)</summary>
        public static bool GrassAt(Vector2 at, float reach)
        {
            var g = instance; if (g == null || g.land == null) return false;
            float x = (at.x - g.ox) * g.ppu, y = (at.y - g.oy) * g.ppu, r = reach * g.ppu;
            foreach (var b in g.grass) if (b.alive && b.burn <= 0f && Mathf.Abs(b.x - x) < r && Mathf.Abs(b.y - y) < r * 1.4f) return true;
            return false;
        }

        private void Burn()
        {
            if (flames.Count == 0 || grass.Count == 0) return;
            for (int i = 0; i < grass.Count; i++)
            {
                var b = grass[i]; if (!b.alive || b.burn > 0f) continue;
                Vector2 p = World(b.x, b.y);
                foreach (var f in flames) if (Mathf.Abs(f.x - p.x) < 0.3f && Mathf.Abs(f.y - p.y) < 0.6f) { b.burn = 0.01f + Random.value * 0.15f; grass[i] = b; break; }
            }
        }

        private void GrassTick()
        {
            if (grassMesh == null) return;
            var cam = Camera.main; if (cam == null) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime), t = Time.time, wind = WindFx.Wind01, gust = WindFx.Gust;
            float half = cam.orthographicSize * cam.aspect + 1f, left = (cam.transform.position.x - half - ox) * ppu, right = (cam.transform.position.x + half - ox) * ppu;
            float goal = wind * (0.85f + 0.35f * gust), shake = 0.07f + 0.2f * Mathf.Abs(wind), speed = 1.7f + 4.5f * Mathf.Abs(wind);
            float sum = 0f; int seenN = 0;
            for (int i = 0; i < grass.Count; i++)
            {
                var b = grass[i]; int k = i * 5;
                if (!b.alive) { if (gv[k].x != 0f || gv[k + 4].x != 0f) for (int j = 0; j < 5; j++) gv[k + j] = Vector3.zero; continue; }
                if (b.x < left || b.x > right) continue;   // fuera de la vista no se mueve
                // La ráfaga recorre el campo: la fase depende del sitio
                float want = goal + Mathf.Sin(t * speed - b.x * 0.028f * Mathf.Sign(wind + 0.001f)) * shake + b.lean;
                foreach (var w in walkers)
                {
                    float dx = b.x - w.px; if (Mathf.Abs(dx) > 11f || Mathf.Abs(b.y - w.py) > 14f) continue;
                    want += Mathf.Sign(dx) * (1f - Mathf.Abs(dx) / 11f) * 1.3f;
                }
                b.vel += ((want - b.bend) * 60f - b.vel * 7f) * dt; b.bend = Mathf.Clamp(b.bend + b.vel * dt, -2.2f, 2.2f);
                sum += b.bend; seenN++;
                float h = b.h;
                if (b.burn > 0f)
                {
                    b.burn += dt * 0.8f; h *= Mathf.Lerp(1f, 0.28f, b.burn);
                    var hot = b.burn < 0.5f ? new Color32(255, 150, 40, 255) : new Color32(30, 24, 22, 255);
                    gc[k + 4] = hot; gc[k + 2] = gc[k + 3] = Color32.Lerp(gc[k + 2], new Color32(34, 27, 24, 255), dt * 5f); burnt = true;
                    if (b.burn >= 1f) b.burn = 1f;
                }
                grass[i] = b;
                // Tallo de dos tramos: la punta se dobla el doble y baja (no se estira)
                float a = b.bend, mx = Mathf.Sin(a * 0.45f) * h * 0.55f, my = Mathf.Cos(a * 0.45f) * h * 0.55f, tx = mx + Mathf.Sin(a) * h * 0.5f, ty = Mathf.Max(0.6f, my + Mathf.Cos(a) * h * 0.5f);
                float x0 = ox + b.x / ppu, y0 = oy + (b.y - 1f) / ppu, u = 1f / ppu, hw = b.wide * 0.5f * u;
                gv[k] = new Vector3(x0 - hw, y0); gv[k + 1] = new Vector3(x0 + hw, y0);
                gv[k + 2] = new Vector3(x0 + mx * u - hw * 0.8f, y0 + my * u); gv[k + 3] = new Vector3(x0 + mx * u + hw * 0.8f, y0 + my * u);
                gv[k + 4] = new Vector3(x0 + tx * u, y0 + ty * u);
            }
            MeanBend = seenN > 0 ? sum / seenN : 0f;
            grassMesh.SetVertices(gv);
            if (burnt) { grassMesh.SetColors(gc); burnt = false; }
        }
        private bool burnt;
    }
}
