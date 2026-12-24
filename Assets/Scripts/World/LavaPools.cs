using System.Collections.Generic;
using Ratms.Networking;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.7 — LAVA QUE CORRE. La misma idea que <see cref="WaterPools"/> (casillas de 4×4
    ///  píxeles que caen, resbalan y buscan por dónde bajar) pero ESPESA: va a 14 pasos por
    ///  segundo, corre de casilla en casilla y se queda en montón en vez de quedar plana.
    ///
    ///   · Sale de las charcas del mapa (<c>TerrainFeatures050.Lava</c>): al generarlo, esos
    ///     píxeles se quitan del terreno y pasan a ser casillas (<see cref="Load"/>).
    ///   · CALOR por casilla: al rojo mientras se mueve; quieta, le sale costra.
    ///   · Con AGUA al lado se hace ROCA y sale vapor. Eso cambia el terreno, así que lo decide
    ///     el anfitrión (<see cref="NetworkDestructibleTerrain.ServerQuench"/>).
    ///   · Una explosión la salpica: gotas que queman y vuelven a ser lava donde caen.
    ///
    ///  RED: cada PC mueve la suya y al empezar cada turno el anfitrión manda la buena. El
    ///  turno no espera a que se pare: sigue bajando en el siguiente.
    /// </summary>
    [DefaultExecutionOrder(61)]
    public sealed class LavaPools : MonoBehaviour
    {
        private const int Reach = 18;
        private const float StepTime = 1f / 14f;

        private static LavaPools instance;
        private DestructibleTerrain terrain;
        private int W, H;
        private float cell, ox, oy;
        private byte[] lava, heat, fall;
        private bool[] solid, queued;
        private Queue<int> now = new(), next = new();
        private float acc, nextUpload, nextGlow, nextQuench;
        private int scanRow = -1, tick, coolTick, seaRow = -1;
        private bool dirty, shown, warm;

        public static int Count { get; private set; }
        public static int Moving => instance != null ? instance.next.Count : 0;

        private struct Blast { public Vector2 p, v; public float age; }
        private readonly List<Blast> thrown = new();
        /// <summary>Gotas de lava volando (pruebas).</summary>
        public static int Flying => instance != null ? instance.thrown.Count : 0;

        // ------------------------------------------------------------ crear
        /// <summary>Al generar el mapa: saca la lava de los píxeles y la convierte en casillas.</summary>
        public static void Load(DestructibleTerrain t, Color32[] px, int w, int h)
        {
            bool any = false;
            for (int i = 0; i < px.Length && !any; i++) any = px[i].a == DestructibleTerrain.LavaAlpha;
            if (!any && instance == null) return;
            if (instance == null) instance = new GameObject("[Lava]").AddComponent<LavaPools>();
            instance.Init(t, px, w, h);
        }

        private void Init(DestructibleTerrain t, Color32[] px, int w, int h)
        {
            const int C = DestructibleTerrain.WaterCell;
            terrain = t; W = w / C; H = h / C;
            cell = C / t.PixelsPerUnit; ox = t.transform.position.x; oy = t.transform.position.y;
            lava = new byte[W * H]; heat = new byte[W * H]; fall = new byte[W * H]; solid = new bool[W * H]; queued = new bool[W * H];
            now.Clear(); next.Clear(); thrown.Clear(); Count = 0;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int a = y * C * w + x * C, n = 0;
                    for (int j = 0; j < C; j++) for (int k = 0; k < C; k++) if (px[a + j * w + k].a == DestructibleTerrain.LavaAlpha) { n++; px[a + j * w + k] = default; }
                    if (n < 5) continue;
                    lava[y * W + x] = 1; heat[y * W + x] = 90; Count++;
                }
            for (int i = 0; i < px.Length; i++) if (px[i].a == DestructibleTerrain.LavaAlpha) px[i] = default;   // los bordes del mapa
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    solid[i] = t.BlocksWater(x, y);
                    if (solid[i] && lava[i] != 0) { lava[i] = 0; Count--; }
                }
            for (int i = 0; i < lava.Length; i++) Wake(i);
            scanRow = -1; seaRow = -1; warm = true; dirty = true;
            BuildView();
            Glow();
        }

        private void OnEnable() => DestructibleTerrain.ShapeChanged += OnShape;
        private void OnDisable() => DestructibleTerrain.ShapeChanged -= OnShape;
        private void OnShape() => scanRow = 0;
        private void OnDestroy()
        {
            if (instance == this) { instance = null; Count = 0; TerrainFeatures050.LavaGlow.Clear(); }
            DestroyView();
        }

        // ------------------------------------------------------------ consultas
        private bool Cell(Vector2 p, out int i)
        {
            int x = Mathf.FloorToInt((p.x - ox) / cell), y = Mathf.FloorToInt((p.y - oy) / cell);
            i = y * W + x;
            return x >= 0 && y >= 0 && x < W && y < H;
        }
        private Vector2 Center(int i) => new(ox + (i % W + 0.5f) * cell, oy + (i / W + 0.5f) * cell);

        public static bool IsLava(Vector2 p) => Count > 0 && instance.Cell(p, out int i) && instance.lava[i] != 0;
        /// <summary>¿Hay lava en esa casilla? (misma rejilla que el agua)</summary>
        public static bool Has(int i) => Count > 0 && i >= 0 && i < instance.lava.Length && instance.lava[i] != 0;

        /// <summary>Hacia qué lado se sale antes de la lava (-1, 1).</summary>
        public static float WayOut(Vector2 p)
        {
            // Se mira a la altura de la lava, no a la del cuerpo (que asoma por encima)
            for (int k = 0; k < 12 && !IsLava(p); k++) p.y -= 0.1f;
            for (float d = 0.2f; d < 8f; d += 0.2f)
            {
                bool l = IsLava(p + Vector2.left * d), r = IsLava(p + Vector2.right * d);
                if (l != r) return l ? 1f : -1f;
                if (!l) break;
            }
            return Random.value < 0.5f ? -1f : 1f;
        }

        /// <summary>Lo que alumbra la lava (la noche le abre un claro): superficie y gotas en el aire.</summary>
        public static void EachGlow(System.Action<Vector2, float, float> f)
        {
            if (instance == null) return;
            foreach (var g in TerrainFeatures050.LavaGlow) f(g + Vector2.down * 0.15f, 2.4f, 0.75f);
            for (int k = 0; k < instance.thrown.Count; k += 3) f(instance.thrown[k].p, 1.4f, 0.7f);
        }

        public static bool Pour(Vector2 p) => instance != null && instance.lava != null && instance.Cell(p, out int i) && instance.Put(i, 30);

        private bool Put(int i, int up)
        {
            for (int k = 0; k <= up && i < lava.Length; k++, i += W)
            {
                if (solid[i] || lava[i] != 0) continue;
                lava[i] = 1; heat[i] = 255; Count++; warm = true;
                Wake(i); dirty = true;
                return true;
            }
            return false;
        }

        private void Take(int i)
        {
            if (lava[i] == 0) return;
            lava[i] = 0; heat[i] = 0; Count--; dirty = true;
            WakeAround(i);
        }

        /// <summary>Una explosión salpica: parte de la lava sale volando y quema donde cae.</summary>
        public static void Splash(Vector2 at, float radius)
        {
            var w = instance;
            if (w == null || Count == 0) return;
            int r = Mathf.CeilToInt(radius * 0.8f / w.cell), cx = Mathf.FloorToInt((at.x - w.ox) / w.cell), cy = Mathf.FloorToInt((at.y - w.oy) / w.cell);
            int got = 0;
            for (int y = Mathf.Min(w.H - 1, cy + r); y >= Mathf.Max(0, cy - r) && got < 70; y--)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(w.W - 1, cx + r) && got < 70; x++)
                {
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                    int i = y * w.W + x;
                    if (w.lava[i] == 0) continue;
                    Vector2 p = w.Center(i), d = (p - at).normalized + Vector2.up * 1.3f;
                    w.Take(i);
                    w.thrown.Add(new Blast { p = p, v = d.normalized * Random.Range(3.5f, 8f) });
                    got++;
                }
            if (got > 0) Sfx.Play(Sfx.Id.Burn, 0.8f, 0.2f);
        }

        // ------------------------------------------------------------ movimiento
        private void Wake(int i)
        {
            if (i < 0 || i >= lava.Length || lava[i] == 0 || queued[i]) return;
            queued[i] = true; next.Enqueue(i);
        }

        private void WakeAround(int i)
        {
            int x = i % W, up = i + W;
            if (x + 1 < W) Wake(i + 1); if (x > 0) Wake(i - 1);
            if (up >= lava.Length) return;
            for (int k = x; k < W && k <= x + Reach && !solid[up - x + k]; k++) Wake(up - x + k);
            for (int k = x - 1; k >= 0 && k >= x - Reach && !solid[up - x + k]; k--) Wake(up - x + k);
        }

        private bool Free(int x, int y) => x >= 0 && x < W && (y < 0 || (!solid[y * W + x] && lava[y * W + x] == 0));

        private int Move(int from, int x, int y)
        {
            byte f = (byte)(y < from / W && x == from % W ? 3 : 0);
            lava[from] = 0; heat[from] = 0; fall[from] = 0;
            int to = -1;
            if (y < 0) Count--;
            else { to = y * W + x; lava[to] = 1; heat[to] = 255; fall[to] = f; Wake(to); }
            WakeAround(from);
            return to;
        }

        private void Step()
        {
            (now, next) = (next, now);
            tick++;
            int d = (tick & 1) == 0 ? 1 : -1, budget = 2500;
            while (now.Count > 0)
            {
                int i = now.Dequeue();
                queued[i] = false;
                if (lava[i] == 0) continue;
                if (budget-- <= 0) { Wake(i); continue; }
                int x = i % W, y = i / W;
                if (y <= seaRow) { Steam(Center(i)); lava[i] = 0; heat[i] = 0; Count--; WakeAround(i); continue; }   // al mar: se apaga
                if (Free(x, y - 1))
                {
                    int to = Move(i, x, y - 1);   // cae: dos casillas por paso
                    if (to >= 0 && to / W > 0 && Free(x, to / W - 1)) Move(to, x, to / W - 1);
                    continue;
                }
                // Espesa: no todas las casillas se deciden a la vez
                if (((i * 7919 + tick * 104729) & 3) == 0) { Wake(i); continue; }
                if (Free(x + d, y) && Free(x + d, y - 1)) { Move(i, x + d, y - 1); continue; }
                if (Free(x - d, y) && Free(x - d, y - 1)) { Move(i, x - d, y - 1); continue; }
                int a = DropAt(x, y, d), b = DropAt(x, y, -d);
                if (a != 0 || b != 0) { Move(i, x + (b == 0 || (a != 0 && a <= b) ? d : -d), y); continue; }
                // En llano, solo se abre si tiene un montón encima
                if (y + 2 < H && lava[i + W] != 0 && lava[i + 2 * W] != 0)
                {
                    if (Free(x + d, y)) { Move(i, x + d, y); continue; }
                    if (Free(x - d, y)) Move(i, x - d, y);
                }
            }
            dirty = warm = true;
        }

        private int DropAt(int x, int y, int dir)
        {
            for (int k = 1; k <= Reach; k++)
            {
                if (!Free(x + dir * k, y)) return 0;
                if (Free(x + dir * k, y - 1)) return k;
            }
            return 0;
        }

        private static float nextHiss;
        private static void Steam(Vector2 p)
        {
            Fx.Steam(p);
            if (Time.time < nextHiss) return;
            nextHiss = Time.time + 0.25f;
            Sfx.Play(Sfx.Id.Burn, 0.35f, 0.35f);
        }

        /// <summary>Cae agua encima (gota, lluvia): vapor, y a veces costra de roca (lo decide el anfitrión).</summary>
        public static void Wet(Vector2 p, float chance)
        {
            var w = instance;
            if (w == null || !w.Cell(p, out int i) || w.lava[i] == 0) return;
            if (Random.value < 0.5f) Steam(p);
            var ndt = NetworkDestructibleTerrain.Instance;
            if (Random.value >= chance || ndt == null || !ndt.IsServer) return;
            while (i + w.W < w.lava.Length && w.lava[i + w.W] != 0) i += w.W;   // la costra sale arriba
            wet.Add(i);
        }
        private static readonly HashSet<int> wet = new();
        private static readonly List<int> rock = new();

        /// <summary>(Anfitrión) Donde se tocan agua y lava sale roca.</summary>
        private void Quench()
        {
            var ndt = NetworkDestructibleTerrain.Instance;
            if (ndt == null || !ndt.IsServer) { wet.Clear(); return; }
            if (WaterPools.Count > 0)
                for (int i = W; i < lava.Length - W && wet.Count < 24; i++)
                    if (lava[i] != 0 && (WaterPools.Has(i + 1) || WaterPools.Has(i - 1) || WaterPools.Has(i + W) || WaterPools.Has(i - W))) wet.Add(i);
            if (wet.Count == 0) return;
            rock.Clear();
            foreach (int i in wet) if (i < lava.Length && lava[i] != 0 && rock.Count < 24) rock.Add(i);
            wet.Clear();
            for (int k = 0; k < rock.Count; k += 3)
                ndt.ServerQuench(rock[k], k + 1 < rock.Count ? rock[k + 1] : -1, k + 2 < rock.Count ? rock[k + 2] : -1);
        }

        /// <summary>(Todos los PCs) Esa casilla de lava ya es roca: se gasta el agua de al lado.</summary>
        public static void Turned(int i, bool live)
        {
            var w = instance;
            if (w == null || i < 0 || i >= w.lava.Length) return;
            w.solid[i] = true;
            if (w.lava[i] != 0) w.Take(i);
            WaterPools.Drink(i);
            if (live) Steam(w.Center(i));
        }

        private void Update()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: LavaPools.Update");
            if (terrain == null || lava == null) return;
            Fly();
            if (Count == 0 && scanRow < 0) return;
            var sea = WaterDeathZone.Current;
            int row = sea != null ? Mathf.FloorToInt((sea.SurfaceY - oy) / cell) - 1 : -1;
            if (row > seaRow) for (int i = Mathf.Max(0, seaRow) * W; i < Mathf.Min(H, row + 1) * W; i++) if (lava[i] != 0) { if (Random.value < 0.2f) Steam(Center(i)); Take(i); }
            seaRow = row;
            Rescan();
            acc = Mathf.Min(acc + Time.deltaTime, StepTime * 3f);
            while (acc >= StepTime)
            {
                acc -= StepTime;
                if (next.Count > 0) Step();
                Cool();
            }
            if (Time.time >= nextQuench) { nextQuench = Time.time + 0.16f; Quench(); }
            if (Time.time >= nextGlow) { nextGlow = Time.time + 0.25f; Glow(); }
            // El aire caliente dura un fotograma: hay que pedirlo en todos
            var hotAir = TerrainFeatures050.LavaGlow;
            for (int k = 0; k < hotAir.Count; k += 5) Distortion.Heat(hotAir[k] + Vector2.up * 0.7f, 1.3f, 0.8f);
        }

        private void Cool()
        {
            if (!warm || (++coolTick & 1) != 0) return;
            warm = false;
            for (int i = 0; i < heat.Length; i++)
            {
                if (fall[i] > 0) fall[i]--;
                if (lava[i] == 0 || heat[i] <= 90) continue;
                heat[i] = (byte)Mathf.Max(90, heat[i] - 4); warm = true;
            }
            dirty = true;
        }

        private void Rescan()
        {
            if (scanRow < 0) return;
            int end = Mathf.Min(H, scanRow + 48);
            for (int y = scanRow; y < end; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    bool s = terrain.BlocksWater(x, y);
                    if (s == solid[i]) continue;
                    solid[i] = s;
                    if (!s) { WakeAround(i); continue; }
                    if (lava[i] == 0) continue;
                    lava[i] = 0; heat[i] = 0; Count--;
                    Put(i, 80);
                }
            scanRow = end >= H ? -1 : end;
            dirty = true;
        }

        // ------------------------------------------------------------ gotas que saltan
        private float nextBite;
        private void Fly()
        {
            if (thrown.Count == 0) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            var nm = NetworkManager.Singleton;
            bool bite = (nm == null || !nm.IsListening || nm.IsServer) && Time.time >= nextBite;
            for (int k = thrown.Count - 1; k >= 0; k--)
            {
                var b = thrown[k];
                b.age += dt; b.v.y -= 13f * dt;
                Vector2 to = b.p + b.v * dt;
                bool gone = b.age > 6f || (WaterDeathZone.Current != null && to.y < WaterDeathZone.Current.SurfaceY);
                if (gone || DestructibleTerrain.IsSolidAtWorld(to) || (b.v.y < 0f && IsLava(to)))
                {
                    if (!gone) { Pour(b.p); LiquidSpray.Lava.Hit(b.p, b.v, 0.8f); }
                    thrown.RemoveAt(k);
                    continue;
                }
                b.p = to; thrown[k] = b;
                LiquidSpray.Lava.Blob(b.p, b.v, 0.17f);
                if ((k & 3) == 0) GameLights.Add(b.p, 1.5f, GameLights.Lava, 0.6f);
                if (!bite || b.age < 0.1f) continue;
                foreach (var m in NetworkPlayerMovement.All)
                {
                    var h = m != null ? m.Health : null;
                    if (h == null || !h.IsSpawned || h.IsDead.Value || (h.BodyCenter - b.p).sqrMagnitude > 0.2f) continue;
                    int hurt = NetworkTurnManager.Instance != null ? NetworkTurnManager.Instance.LavaBudget(h, 5) : 5;
                    if (hurt > 0) h.ApplyDamageServer(hurt, b.p, DamageType.Fire, b.p - b.v * 0.1f);
                    nextBite = Time.time + 0.35f; bite = false;
                    break;
                }
            }
        }

        /// <summary>SOLO PRUEBAS: fuera la lava de alrededor.</summary>
        public static void TestDrain(Vector2 at, float r)
        {
            var w = instance;
            if (w == null || w.lava == null) return;
            for (int i = 0; i < w.lava.Length; i++) if (w.lava[i] != 0 && (w.Center(i) - at).sqrMagnitude < r * r) w.Take(i);
            w.thrown.Clear(); w.dirty = true;
        }

        // ------------------------------------------------------------ red
        public static byte[] Snapshot()
        {
            var w = instance;
            if (w == null || w.lava == null) return new byte[0];
            var o = new List<byte>(512);
            for (int i = 0; i < w.lava.Length; i++)
            {
                if (w.lava[i] == 0) continue;
                int n = 1;
                while ((i + n) % w.W != 0 && w.lava[i + n] != 0) n++;
                o.Add((byte)i); o.Add((byte)(i >> 8)); o.Add((byte)(i >> 16)); o.Add((byte)n); o.Add((byte)(n >> 8));
                i += n - 1;
            }
            return o.ToArray();
        }

        /// <summary>(Clientes) Deja la lava igual que la del anfitrión. Devuelve las casillas corregidas.</summary>
        public static int Apply(byte[] d)
        {
            var w = instance;
            if (w == null || w.lava == null || d == null) return 0;
            for (int y = 0; y < w.H; y++) for (int x = 0; x < w.W; x++) w.solid[y * w.W + x] = w.terrain.BlocksWater(x, y);
            w.scanRow = -1;
            var want = new byte[w.lava.Length];
            for (int k = 0; k + 4 < d.Length; k += 5)
            {
                int i = d[k] | (d[k + 1] << 8) | (d[k + 2] << 16), n = d[k + 3] | (d[k + 4] << 8);
                for (int j = i; j < i + n && j < want.Length; j++) want[j] = 1;
            }
            int changed = 0;
            for (int i = 0; i < want.Length; i++)
            {
                if (want[i] == w.lava[i]) continue;
                changed++;
                if (want[i] == 0) w.Take(i);
                else if (!w.solid[i]) { w.lava[i] = 1; w.heat[i] = 120; Count++; w.Wake(i); }
            }
            if (changed > 0) w.dirty = true;
            return changed;
        }

        // ------------------------------------------------------------ dibujo
        private Texture2D tex;
        private Color32[] px;
        private Material mat;
        private SpriteRenderer view;
        private readonly List<int> falling = new();

        private void BuildView()
        {
            DestroyView();
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            px = new Color32[W * H];
            var sh = Resources.Load<Shader>("Luz/Lava");
            if (sh == null || !sh.isSupported) { Debug.LogError("[Lava] No se puede usar el shader Luz/Lava"); sh = Shader.Find("Sprites/Default"); }
            mat = new Material(sh) { hideFlags = HideFlags.DontSave };
            mat.SetTexture("_Pools", tex);
            view = new GameObject("Charcas").AddComponent<SpriteRenderer>();
            view.transform.SetParent(transform, false);
            view.sprite = WaterLook.Quad();
            view.sharedMaterial = mat;
            view.sortingLayerName = "Distorsion";
            view.sortingOrder = -11;
            var size = terrain.WorldSize;
            view.transform.position = new Vector3(ox + size.x * 0.5f, oy + size.y * 0.5f, 0f);
            view.transform.localScale = new Vector3(size.x, size.y, 1f);
            mat.SetVector("_Map", new Vector4(ox, oy, size.x, size.y));
            view.enabled = false; shown = false; dirty = true;
        }

        private void DestroyView()
        {
            if (view != null) Destroy(view.gameObject);
            if (tex != null) Destroy(tex);
            if (mat != null) Destroy(mat);
        }

        private bool Falls(int i) => lava[i] != 0 && fall[i] > 0 && i >= W && !solid[i - W] && (lava[i - W] == 0 || fall[i - W] > 0);

        private void LateUpdate()
        {
            if (view == null || terrain == null) return;
            foreach (int i in falling) if (lava[i] != 0) LiquidSpray.Lava.Blob(Center(i), Vector2.down * 5f, 0.19f);
            if (Count > 0) mat.SetTexture("_Terrain", terrain.MapTexture);
            if (!dirty || Time.time < nextUpload || (Count == 0 && !shown)) return;
            using var perfFrame = PerfProbe.Time("cada fotograma: LavaPools.Dibujo");
            nextUpload = Time.time + 1f / 30f;
            dirty = false;
            falling.Clear();
            for (int x = 0; x < W; x++)
            {
                int depth = 0;
                for (int i = (H - 1) * W + x; i >= 0; i -= W)
                {
                    if (lava[i] != 0)
                    {
                        if (Falls(i)) { falling.Add(i); px[i] = default; continue; }
                        depth = Mathf.Min(depth + 1, 31);
                        px[i] = new Color32(255, heat[i], (byte)(depth * 8), 255);
                        continue;
                    }
                    int near = -1;
                    if (solid[i])   // la tierra pegada también se marca: el shader recorta al píxel
                    {
                        if (i + W < lava.Length && lava[i + W] != 0) near = i + W;
                        else if (x > 0 && lava[i - 1] != 0) near = i - 1;
                        else if (x < W - 1 && lava[i + 1] != 0) near = i + 1;
                    }
                    px[i] = near >= 0 ? new Color32(255, heat[near], (byte)(Mathf.Min(depth + 1, 31) * 8), 255) : default;
                    depth = 0;
                }
            }
            tex.SetPixels32(px); tex.Apply(false);
            shown = Count > 0;
            view.enabled = shown;
        }

        /// <summary>Puntos de la superficie para las luces, las chispas y el aire caliente.</summary>
        private void Glow()
        {
            var g = TerrainFeatures050.LavaGlow;
            g.Clear();
            int last = -9;
            for (int x = 0; x < W && Count > 0; x++)
            {
                if (x - last < 3) continue;
                for (int y = H - 2; y > 0; y--)
                {
                    int i = y * W + x;
                    if (lava[i] == 0 || lava[i + W] != 0) continue;
                    g.Add(Center(i) + Vector2.up * cell * 0.5f); last = x;
                    if (g.Count > 240) return;
                    while (y > 0 && lava[y * W + x] != 0) y--;
                }
            }
        }
    }
}
