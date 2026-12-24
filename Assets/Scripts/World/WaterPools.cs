using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.3 — AGUA QUIETA: charcos, pozas y cráteres inundados.
    ///
    ///  El mapa se divide en casillas de 4×4 píxeles. Cada una tiene agua o no la
    ///  tiene, y el agua hace solo tres cosas: CAE, RESBALA en diagonal y, si no
    ///  puede bajar, busca a los lados el escalón más cercano por el que seguir
    ///  bajando. Si no lo hay, SE DUERME: se queda en su sitio para siempre y no
    ///  gasta ni un cálculo hasta que algo cambie a su lado (un cráter, más agua...).
    ///  Por eso los charcos salen planos, no se evaporan y no se pierde ni una gota.
    ///  Además tiene PRESIÓN (<c>WaterPools.Level.cs</c>): como en los vasos
    ///  comunicantes, la superficie acaba a nivel y el agua sube bajo los salientes.
    ///
    ///  RED: cada PC mueve su agua (las reglas son las mismas y el mapa también) y
    ///  al empezar cada turno el anfitrión manda la suya comprimida
    ///  (<see cref="Snapshot"/> / <see cref="Apply"/>) por si alguna gota ha caído en
    ///  otra casilla. Quién se ahoga lo decide solo el anfitrión
    ///  (NetworkTurnManager.Pools.cs).
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed partial class WaterPools : MonoBehaviour
    {
        private const int Reach = 48;          // casillas que mira a cada lado buscando por dónde bajar
        private const int Rush = 5;            // casillas que corre de golpe hacia allí
        private const float StepTime = 1f / 60f;
        private const int MaxMovesPerStep = 5000;

        private static WaterPools instance;
        private DestructibleTerrain terrain;
        private int W, H;
        private float cell, ox, oy;
        private byte[] water;      // 0 / 1
        private byte[] blood;      // sangre disuelta (0-255)
        private byte[] fall;       // 0.99.7: > 0 = va cayendo (se pinta como chorro, no como charco)
        private bool[] solid, queued;
        private Queue<int> now = new(), next = new();
        private float acc;
        private int scanRow = -1;  // repaso del terreno a trozos (tras cada cráter)
        private bool flip, dirty;

        /// <summary>Casillas con agua ahora mismo.</summary>
        public static int Count { get; private set; }
        /// <summary>Casillas moviéndose (0 = toda el agua está quieta).</summary>
        public static int Moving => instance != null ? instance.next.Count + instance.now.Count + (instance.levelDue ? 1 : 0) : 0;
        /// <summary>Tope: a partir de aquí la lluvia ya no llena más.</summary>
        public static int RainCap => instance != null ? instance.W * 14 : 0;
        public static int Columns => instance != null ? instance.W : 0;
        /// <summary>Cambia cada vez que entra, sale o se mueve agua (para no mandar copias repetidas).</summary>
        public static int Version { get; private set; }

        /// <summary>La crea quien la necesite; se va con la escena.</summary>
        public static WaterPools Ensure()
        {
            if (instance == null) instance = new GameObject("[Charcos]").AddComponent<WaterPools>();
            return instance.Ready() ? instance : null;
        }

        private bool Ready()
        {
            var t = DestructibleTerrain.First;
            if (t == null || !t.HasPixels) return false;
            int w = t.WidthPx / DestructibleTerrain.WaterCell, h = t.HeightPx / DestructibleTerrain.WaterCell;
            if (t == terrain && w == W && h == H) return true;
            terrain = t; W = w; H = h;
            cell = DestructibleTerrain.WaterCell / t.PixelsPerUnit;
            ox = t.transform.position.x; oy = t.transform.position.y;
            water = new byte[W * H]; blood = new byte[W * H]; fall = new byte[W * H]; solid = new bool[W * H]; queued = new bool[W * H];
            now.Clear(); next.Clear();
            Count = 0; Version++;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) solid[y * W + x] = t.BlocksWater(x, y);
            BuildView();
            return true;
        }

        private void OnEnable() => DestructibleTerrain.ShapeChanged += OnShape;
        private void OnDisable() => DestructibleTerrain.ShapeChanged -= OnShape;
        private void OnShape() => scanRow = 0;
        private void OnDestroy()
        {
            if (instance == this) { instance = null; Count = 0; }
            DestroyView();
        }

        // ------------------------------------------------------------ consultas
        private bool Cell(Vector2 p, out int i)
        {
            int x = Mathf.FloorToInt((p.x - ox) / cell), y = Mathf.FloorToInt((p.y - oy) / cell);
            i = y * W + x;
            return x >= 0 && y >= 0 && x < W && y < H;
        }

        /// <summary>¿Hay agua quieta en este punto?</summary>
        public static bool IsWater(Vector2 p) => Count > 0 && instance != null && instance.water != null && instance.Cell(p, out int i) && instance.water[i] != 0;

        /// <summary>Altura de la superficie de la poza que hay en <paramref name="p"/> (null si ahí no hay agua).</summary>
        public static float? SurfaceAt(Vector2 p)
        {
            if (!IsWater(p)) return null;
            instance.Cell(p, out int i);
            while (i + instance.W < instance.water.Length && instance.water[i + instance.W] != 0) i += instance.W;
            return instance.oy + (i / instance.W + 1) * instance.cell;
        }

        // ------------------------------------------------------------ echar y quitar
        /// <summary>Echa agua en un punto (si está ocupado, en el hueco libre más cercano por encima).</summary>
        public static bool Pour(Vector2 p, int cells = 1)
        {
            var w = Ensure();
            if (w == null || !w.Cell(p, out int i)) return false;
            bool any = false;
            for (int k = 0; k < cells; k++) any |= w.Put(i, 24);
            return any;
        }

        private bool Put(int i, int up)
        {
            for (int k = 0; k <= up && i < water.Length; k++, i += W)
            {
                if (solid[i] || water[i] != 0 || LavaPools.Has(i)) continue;
                water[i] = 1; blood[i] = 0; Count++;
                Wake(i); dirty = true; levelDue = true; Version++;
                return true;
            }
            return false;
        }

        /// <summary>
        ///  LLUVIA: <paramref name="drops"/> gotas en columnas al azar (la misma
        ///  semilla en todos los PCs). Caen desde el cielo, así que las cuevas y lo
        ///  que tiene techo se quedan secos.
        /// </summary>
        public static void Rain(int seed, int drops)
        {
            var w = Ensure();
            if (w == null || Count >= RainCap) return;
            var rng = new System.Random(seed);
            for (int k = 0; k < drops; k++)
            {
                int x = rng.Next(w.W), i = (w.H - 1) * w.W + x;
                while (i >= 0 && !w.solid[i] && w.water[i] == 0) i -= w.W;
                if (i < 0) continue;   // columna sin tierra: al mar
                if (i + w.W < w.water.Length && LavaPools.Has(i + w.W)) { LavaPools.Wet(new Vector2(w.ox + (x + 0.5f) * w.cell, w.oy + (i / w.W + 1.5f) * w.cell), 0.5f); continue; }
                w.Put(i + w.W, 0);
            }
        }

        /// <summary>El calor seca los charcos poco a poco, desde arriba.</summary>
        public static void Evaporate(int seed, int tries)
        {
            var w = instance;
            if (w == null || Count == 0) return;
            var rng = new System.Random(seed);
            for (int k = 0; k < tries; k++)
            {
                int x = rng.Next(w.W), i = (w.H - 1) * w.W + x;
                while (i >= 0 && w.water[i] == 0) i -= w.W;
                if (i >= 0) w.Take(i);
            }
        }

        private void Take(int i)
        {
            if (water[i] == 0) return;
            water[i] = 0; blood[i] = 0; Count--;
            WakeAround(i); dirty = true; levelDue = true; Version++;
        }

        /// <summary>
        ///  Una EXPLOSIÓN dentro o cerca del agua la lanza por los aires. Devuelve
        ///  de dónde ha salido cada gota (las pinta y las mueve WaterSystem, y al
        ///  caer vuelven a ser charco).
        /// </summary>
        public static void Scoop(Vector2 at, float radius, int max, List<Vector2> thrown)
        {
            var w = instance;
            if (w == null || Count == 0 || w.water == null) return;
            int r = Mathf.CeilToInt(radius / w.cell), cx = Mathf.FloorToInt((at.x - w.ox) / w.cell), cy = Mathf.FloorToInt((at.y - w.oy) / w.cell);
            for (int y = Mathf.Min(w.H - 1, cy + r); y >= Mathf.Max(0, cy - r); y--)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(w.W - 1, cx + r); x++)
                {
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r) continue;
                    int i = y * w.W + x;
                    if (w.water[i] == 0) continue;
                    if (thrown.Count >= max) return;
                    thrown.Add(new Vector2(w.ox + (x + 0.5f) * w.cell, w.oy + (y + 0.5f) * w.cell));
                    w.Take(i);
                }
        }

        /// <summary>Tiñe de SANGRE el agua que haya en ese punto. false = ahí no hay agua.</summary>
        public static bool Bleed(Vector2 at, int amount)
        {
            if (!IsWater(at)) return false;
            var w = instance;
            w.Cell(at, out int c);
            int cx = c % w.W, cy = c / w.W;
            for (int y = Mathf.Max(0, cy - 2); y <= Mathf.Min(w.H - 1, cy + 2); y++)
                for (int x = Mathf.Max(0, cx - 3); x <= Mathf.Min(w.W - 1, cx + 3); x++)
                {
                    int i = y * w.W + x;
                    if (w.water[i] == 0) continue;
                    int d = Mathf.Abs(x - cx) + Mathf.Abs(y - cy);
                    w.blood[i] = (byte)Mathf.Min(230, w.blood[i] + amount / (1 + d));
                }
            w.dirty = true;
            w.bloodLive = true;
            return true;
        }

        public static void Clear()
        {
            var w = instance;
            if (w == null || w.water == null) return;
            System.Array.Clear(w.water, 0, w.water.Length);
            System.Array.Clear(w.blood, 0, w.blood.Length);
            System.Array.Clear(w.queued, 0, w.queued.Length);
            w.now.Clear(); w.next.Clear();
            Count = 0; Version++; w.dirty = true; w.levelDue = false;
        }

        // ------------------------------------------------------------ movimiento
        private void Wake(int i)
        {
            if (i < 0 || i >= water.Length || water[i] == 0 || queued[i]) return;
            queued[i] = true;
            next.Enqueue(i);
        }

        /// <summary>Se ha abierto un hueco: despierta a quien podría caer en él.</summary>
        private void WakeAround(int i)
        {
            int x = i % W, up = i + W;
            Wake(i + 1); Wake(i - 1);
            if (up >= water.Length) return;
            // La fila de encima, hasta la primera pared: esa agua puede correr hasta aquí
            for (int k = x; k < W && k <= x + Reach && !solid[up - x + k]; k++) Wake(up - x + k);
            for (int k = x - 1; k >= 0 && k >= x - Reach && !solid[up - x + k]; k--) Wake(up - x + k);
        }

        private bool Free(int x, int y) => x >= 0 && x < W && (y < 0 || (!solid[y * W + x] && water[y * W + x] == 0 && !LavaPools.Has(y * W + x)));

        /// <summary>¿Hay agua en esa casilla? (0.99.7: misma rejilla que la lava)</summary>
        public static bool Has(int i) => Count > 0 && i >= 0 && i < instance.water.Length && instance.water[i] != 0;
        /// <summary>0.99.7 — La lava de esa casilla se ha hecho roca: se evapora el agua que la tocaba.</summary>
        public static void Drink(int i)
        {
            var w = instance;
            if (w == null || Count == 0) return;
            foreach (int j in new[] { i + w.W, i - 1, i + 1, i - w.W }) if (Has(j)) { w.Take(j); return; }
        }

        private void Move(int from, int x, int y)
        {
            byte b = blood[from], f = (byte)(y < from / W && x == from % W ? 6 : 0);
            water[from] = 0; blood[from] = 0; fall[from] = 0;
            if (y < 0) Count--;   // se sale por abajo: al mar
            else
            {
                int to = y * W + x;
                water[to] = 1; blood[to] = b; fall[to] = f;
                Wake(to);
            }
            WakeAround(from);
        }

        private void Step()
        {
            (now, next) = (next, now);
            flip = !flip;
            int budget = MaxMovesPerStep;
            while (now.Count > 0)
            {
                int i = now.Dequeue();
                queued[i] = false;
                if (water[i] == 0) continue;
                if (budget-- <= 0) { Wake(i); continue; }
                int x = i % W, y = i / W;
                if (y <= seaRow) { water[i] = 0; blood[i] = 0; Count--; WakeAround(i); continue; }
                if (Free(x, y - 1)) { Move(i, x, y - 1); continue; }
                int d = flip ? 1 : -1;
                if (Free(x + d, y) && Free(x + d, y - 1)) { Move(i, x + d, y - 1); continue; }
                if (Free(x - d, y) && Free(x - d, y - 1)) { Move(i, x - d, y - 1); continue; }
                int a = DropAt(x, y, d), b = DropAt(x, y, -d);
                if (a == 0 && b == 0) continue;   // a dormir
                int dir = b == 0 || (a != 0 && a <= b) ? d : -d, far = dir == d ? a : b;
                Move(i, x + dir * Mathf.Min(Rush, far), y);
            }
            dirty = true; levelDue = true; Version++;
        }

        /// <summary>A cuántas casillas hay un sitio por el que bajar en esa dirección (0 = ninguno).</summary>
        private int DropAt(int x, int y, int dir)
        {
            for (int k = 1; k <= Reach; k++)
            {
                if (!Free(x + dir * k, y)) return 0;
                if (Free(x + dir * k, y - 1)) return k;
            }
            return 0;
        }

        private int seaRow = -1;

        private void Update()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: WaterPools.Update");
            if (!Ready()) return;
            var sea = WaterDeathZone.Current;
            int row = sea != null ? Mathf.FloorToInt((sea.SurfaceY - oy) / cell) - 1 : -1;
            if (row > seaRow && Count > 0)   // el mar sube y se traga los charcos bajos
                for (int i = Mathf.Max(0, seaRow) * W; i < Mathf.Min(H, row + 1) * W; i++) Take(i);
            seaRow = row;
            Rescan();
            acc = Mathf.Min(acc + Time.deltaTime, StepTime * 3f);
            while (acc >= StepTime)
            {
                acc -= StepTime;
                if (next.Count > 0) Step();
                if (levelDue && ++levelTick % 3 == 0) Level();
            }
            BloodTick();
        }

        /// <summary>Tras un cráter o un relleno: vuelve a mirar qué casillas son tierra, a trozos.</summary>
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
                    if (water[i] == 0) continue;
                    // Le ha caído tierra encima: el agua sube a donde quepa
                    water[i] = 0; blood[i] = 0; Count--;
                    Put(i, 60);
                }
            scanRow = end >= H ? -1 : end;
            dirty = true;
        }

        // ------------------------------------------------------------ red
        /// <summary>Copia comprimida: por cada tramo de agua, casilla de inicio (3 bytes) y largo (2).</summary>
        public static byte[] Snapshot()
        {
            var w = instance;
            if (w == null || w.water == null) return new byte[0];
            var o = new List<byte>(1024);
            for (int y = 0; y < w.H; y++)
                for (int x = 0; x < w.W; x++)
                {
                    int i = y * w.W + x;
                    if (w.water[i] == 0) continue;
                    int n = 1;
                    while (x + n < w.W && w.water[i + n] != 0) n++;
                    o.Add((byte)i); o.Add((byte)(i >> 8)); o.Add((byte)(i >> 16)); o.Add((byte)n); o.Add((byte)(n >> 8));
                    x += n;
                }
            return o.ToArray();
        }

        /// <summary>(Clientes) Deja el agua igual que la del anfitrión. Devuelve las casillas corregidas.</summary>
        public static int Apply(byte[] d)
        {
            var w = Ensure();
            if (w == null || d == null) return 0;
            // Con el mapa recién tocado, primero se mira qué es tierra AHORA (sin mover agua: se copia entera)
            if (w.scanRow >= 0)
            {
                for (int y = 0; y < w.H; y++) for (int x = 0; x < w.W; x++) w.solid[y * w.W + x] = w.terrain.BlocksWater(x, y);
                w.scanRow = -1;
            }
            var want = new byte[w.water.Length];
            for (int k = 0; k + 4 < d.Length; k += 5)
            {
                int i = d[k] | (d[k + 1] << 8) | (d[k + 2] << 16), n = d[k + 3] | (d[k + 4] << 8);
                for (int j = i; j < i + n && j < want.Length; j++) want[j] = 1;
            }
            int changed = 0;
            for (int i = 0; i < want.Length; i++)
            {
                if (want[i] == w.water[i]) continue;
                changed++;
                if (want[i] == 0) w.Take(i);
                else if (!w.solid[i]) { w.water[i] = 1; w.blood[i] = 0; Count++; w.Wake(i); }
            }
            if (changed > 0) { w.dirty = true; Version++; }
            return changed;
        }
    }
}
