using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.80 — TERRENO "DE PÍXELES": cada píxel cuenta.
    ///
    ///  Tras abrir un cráter (<see cref="CarveHole"/>):
    ///   1. GRANITOS: los píxeles arrancados salen volando con su color real
    ///      (solo efecto visual, <see cref="Ratms.Networking.Fx.PixelDebris"/>).
    ///   2. ESCOMBRO: una parte de ellos vuela y se AMONTONA alrededor del
    ///      cráter como tierra nueva (resbalando como arena hasta quedar en pila).
    ///   3. DESMORONAR: los píxeles sueltos o en punta que han quedado colgando
    ///      alrededor se caen grano a grano hasta el suelo.
    ///   4. GRIETAS: unas rayas oscuras se abren desde el borde del cráter.
    ///
    ///  ⚠ RED: todo se calcula con el ruido del punto de impacto (sin azar),
    ///  así cada PC obtiene exactamente los mismos píxeles. La tierra nueva no
    ///  se pone al momento sino cuando "llegan" los granitos (<see cref="GrainFlight"/>);
    ///  para que el orden sea el mismo en todos los PCs, CUALQUIER cambio del
    ///  terreno (agujero, sacos, espuma, derrumbe...) pone antes la que esté
    ///  pendiente (<see cref="FlushPending"/>).
    /// </summary>
    public partial class DestructibleTerrain
    {
        /// <summary>¿Granitos, escombro y desmoronar? (si se apaga, cráteres de siempre)</summary>
        public static bool VoxelEnabled = true;
        /// <summary>0.80: cuándo se generó el mapa por última vez (la red espera a que esté quieto).</summary>
        public static float LastRegenTime = -10f;
        public static int RegenCount;
        /// <summary>Pruebas: apunta en el log lo que hace el desmoronar.</summary>
        public static bool VoxelDebug;
        /// <summary>Pruebas: qué ve el desmoronar en una columna (de abajo arriba).</summary>
        public static string TestProbeColumn(Vector2 w, int below, int above)
        {
            var t = s_all[0]; var p = TestWorldToPx(w);
            var sb = new System.Text.StringBuilder();
            for (int y = p.y - below; y <= p.y + above; y++)
                sb.Append($"[{y}:{(t.Solid(p.x - 2, y) ? 1 : 0)}{(t.Solid(p.x - 1, y) ? 1 : 0)}{(t.Solid(p.x, y) ? 1 : 0)}{(t.Solid(p.x + 1, y) ? 1 : 0)}{(t.Solid(p.x + 2, y) ? 1 : 0)}{(t.AnchoredPx(p.x, y) ? "A" : "")}]");
            return sb.ToString();
        }

        /// <summary>Pruebas: píxel del mundo → píxel del mapa.</summary>
        public static Vector2Int TestWorldToPx(Vector2 w) { var t = s_all[0]; Vector3 l = t.transform.InverseTransformPoint(w); return new Vector2Int(Mathf.FloorToInt(l.x * t.pixelsPerUnit), Mathf.FloorToInt(l.y * t.pixelsPerUnit)); }
        /// <summary>Lo que tardan los granitos en volar hasta su sitio.</summary>
        public const float GrainFlight = 0.6f;
        /// <summary>% de los píxeles arrancados que vuelven a caer como escombro.</summary>
        public const int DepositPercent = 14;
        private const int MaxDeposit = 520;

        /// <summary>Para las pruebas: lo que pasó en el último cráter.</summary>
        public static int LastDeposited, LastCrumbled, LastCracks;

        private List<int> carveLog;
        private readonly List<int> carveLogBuf = new();
        private readonly List<Color32> carveLogCol = new();
        private readonly List<int> pendingIdx = new();
        private readonly List<Color32> pendingCol = new();
        private float pendingAt = -1f;

        private static int Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u;
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        /// <summary>Huella de qué píxeles son tierra (para comprobar que todos los PCs tienen el mismo mapa).</summary>
        public static int SolidHash()
        {
            unchecked
            {
                int h = 17;
                foreach (var t in s_all)
                {
                    if (t == null || t.pixels == null) continue;
                    t.FlushPending();
                    int bits = 0, k = 0;
                    for (int i = 0; i < t.pixels.Length; i++)
                    {
                        bits = (bits << 1) | (IsSolidPixel(t.pixels[i]) ? 1 : 0);
                        if (++k == 31) { h = h * 31 + bits; bits = 0; k = 0; }
                    }
                    h = h * 31 + bits;
                }
                return h;
            }
        }

        /// <summary>SOLO PRUEBAS: copia y vuelta atrás del mapa (para ver que el mismo agujero da el mismo resultado).</summary>
        public static Color32[] TestSnapshot() { var t = s_all.Count > 0 ? s_all[0] : null; if (t == null) return null; t.FlushPending(); return (Color32[])t.pixels.Clone(); }
        public static void TestRestore(Color32[] snap)
        {
            var t = s_all.Count > 0 ? s_all[0] : null;
            if (t == null || snap == null) return;
            t.pendingIdx.Clear(); t.pendingCol.Clear(); t.pendingAt = -1f;
            System.Array.Copy(snap, t.pixels, snap.Length);
            t.solidChangedAll = true; t.dirty = true;
        }

        /// <summary>Pone YA toda la tierra que está en el aire: el escombro y la que se derrumba.</summary>
        public void FlushPending()
        {
            DropPlan();
            FlushRubble();
            SettleSlump(float.MaxValue);
        }

        /// <summary>Pone YA la tierra de escombro pendiente (solo donde aún hay aire).</summary>
        private void FlushRubble()
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Terreno: escombro");   // 0.83: prueba de rendimiento
            pendingAt = -1f;
            if (pendingIdx.Count == 0 || pixels == null) return;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int i = 0; i < pendingIdx.Count; i++)
            {
                int idx = pendingIdx[i];
                if (idx < 0 || idx >= pixels.Length || pixels[idx].a != 0) continue;
                pixels[idx] = pendingCol[i];
                int x = idx % textureWidth, y = idx / textureWidth;
                if (x < minX) minX = x; if (x > maxX) maxX = x;
                if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            pendingIdx.Clear(); pendingCol.Clear();
            if (maxX >= 0) { MarkSolidChanged(minX, minY, maxX, maxY); dirty = true; }
        }

        /// <summary>
        ///  ¿Este píxel se desmorona? Punta o grano suelto (nada debajo y casi
        ///  nada alrededor) o punta fina (en su fila la tierra no tiene más de 3
        ///  píxeles de ancho). La roca dura y lo anclado no caen.
        /// </summary>
        private bool IsLooseAt(int x, int y)
        {
            var p = pixels[y * textureWidth + x];
            if (!IsSolidPixel(p) || p.a == HardAlpha || AnchoredPx(x, y)) return false;
            if (Solid(x, y - 1)) return false;   // tiene algo debajo: aguanta
            int n = (Solid(x, y + 1) ? 1 : 0) + (Solid(x - 1, y) ? 1 : 0) + (Solid(x + 1, y) ? 1 : 0);
            if (n <= 1) return true;
            int run = 1;
            for (int k = 1; k <= 3 && Solid(x - k, y); k++) run++;
            for (int k = 1; k <= 3 && Solid(x + k, y); k++) run++;
            return run <= 3;
        }

        private bool Solid(int x, int y) =>
            x >= 0 && y >= 0 && x < textureWidth && y < textureHeight && IsSolidPixel(pixels[y * textureWidth + x]);

        private bool AnchoredPx(int x, int y)
        {
            if (anchored == null) return false;
            int cx = x / Cell, cy = y / Cell;
            return cx < cw && cy < ch && anchored[cy * cw + cx];
        }

        /// <summary>
        ///  Dónde se queda un grano que cae por la columna <paramref name="x"/>
        ///  desde <paramref name="startY"/> (encima de la tierra o de otros granos
        ///  ya apilados). -1 = se sale del mapa o cae al fondo (al agua).
        /// </summary>
        private int LandY(int x, int startY, Dictionary<int, int> stack, int maxClimb = 40)
        {
            if (x < 1 || x >= textureWidth - 1) return -1;
            if (stack.TryGetValue(x, out int top)) return top + 1 < textureHeight ? top + 1 : -1;
            int y = Mathf.Clamp(startY, 1, textureHeight - 1);
            int guard = 0;
            while (Solid(x, y) && y < textureHeight - 1 && guard++ < maxClimb) y++;
            if (Solid(x, y)) return -1;
            while (y > 0 && !Solid(x, y - 1)) y--;
            return y <= 0 ? -1 : y;
        }

        /// <summary>
        ///  Como la tierra suelta: el grano no se queda más de 1 píxel por encima
        ///  de sus vecinos (talud de 45°); si no, resbala hacia el lado más bajo.
        ///  Así se hacen montoncitos y no "torres" de 1 píxel (en las que se
        ///  enganchaba la rata al salir del cráter).
        /// </summary>
        private int Settle(ref int x, int startY, Dictionary<int, int> stack, int seedBits)
        {
            int y = LandY(x, startY, stack);
            if (y < 0) return -1;
            for (int step = 0; step < 12; step++)
            {
                int ya = LandY(x - 1, y, stack), yb = LandY(x + 1, y, stack);
                bool canA = ya >= 0 && ya < y - 1, canB = yb >= 0 && yb < y - 1;
                if (!canA && !canB) break;
                bool goA = canA && (!canB || ya < yb || (ya == yb && ((seedBits >> (step % 24)) & 1) == 0));
                if (goA) { x -= 1; y = ya; } else { x += 1; y = yb; }
            }
            return y;
        }

        private static Color32 Loose(Color32 c, int h)
        {
            float f = 0.8f + (h % 16) / 100f;   // tierra suelta: un poco más oscura y desigual
            return new Color32((byte)(c.r * f), (byte)(c.g * f), (byte)(c.b * f), 255);
        }

        private Vector2 PxWorld(int x, int y) => transform.TransformPoint(new Vector3((x + 0.5f) / pixelsPerUnit, (y + 0.5f) / pixelsPerUnit, 0f));

        /// <summary>
        ///  Las celdas que se han quedado VACÍAS dejan de estar ancladas (una isla
        ///  flotante que vuela por los aires ya no está; si luego cae escombro ahí,
        ///  ese escombro no es "isla").
        /// </summary>
        private void ClearEmptyAnchors(int x0, int y0, int x1, int y1)
        {
            if (anchored == null) return;
            for (int cy = Mathf.Max(0, y0 / Cell); cy <= Mathf.Min(ch - 1, y1 / Cell); cy++)
                for (int cx = Mathf.Max(0, x0 / Cell); cx <= Mathf.Min(cw - 1, x1 / Cell); cx++)
                {
                    int i = cy * cw + cx;
                    if (anchored[i] && !CellSolid(cx, cy)) anchored[i] = false;
                }
        }

        /// <summary>SOLO PRUEBAS: quita el ancla de un rectángulo (píxeles).</summary>
        public void TestUnanchor(int x0, int y0, int x1, int y1)
        {
            if (anchored == null) return;
            for (int cy = Mathf.Max(0, y0 / Cell); cy <= Mathf.Min(ch - 1, y1 / Cell); cy++)
                for (int cx = Mathf.Max(0, x0 / Cell); cx <= Mathf.Min(cw - 1, x1 / Cell); cx++)
                    anchored[cy * cw + cx] = false;
        }

        /// <summary>Lo de después del cráter: escombro, desmoronar, grietas y los granitos que se ven volar.</summary>
        private void AfterCarve(Vector2Int c, int r, int seed)
        {
            var stack = new Dictionary<int, int>();
            var flights = new List<(Vector2 from, Vector2 to, Color col, bool drop)>();
            int depositN = 0, crumbleN = 0;

            // ---- 1. Desmoronar: lo suelto que ha quedado colgando cae ----
            int rx0 = Mathf.Max(1, c.x - r * 3 - 10), rx1 = Mathf.Min(textureWidth - 2, c.x + r * 3 + 10);
            int ry0 = Mathf.Max(1, c.y - r - 6), ry1 = Mathf.Min(textureHeight - 2, c.y + r * 2 + 10);
            ClearEmptyAnchors(rx0, ry0, rx1, ry1);
            var loose = new List<int>();
            // 0.83: tras la 1ª pasada (zona entera) solo pueden soltarse píxeles
            // VECINOS de los que acaban de caer (±3 a los lados, ±1 arriba/abajo:
            // lo que mira la regla). Mismo resultado, sin repasar la zona 14 veces.
            var candidates = new List<int>();
            var seen = new HashSet<int>();
            int cMinX = int.MaxValue, cMinY = int.MaxValue, cMaxX = -1, cMaxY = -1;   // zona desmoronada (para la colisión)
            for (int pass = 0; pass < 14; pass++)   // las puntas finas caen enteras, grano a grano
            {
                loose.Clear();
                if (pass == 0)
                {
                    for (int y = ry0; y <= ry1; y++)
                        for (int x = rx0; x <= rx1; x++)
                            if (IsLooseAt(x, y)) loose.Add(y * textureWidth + x);
                }
                else
                {
                    candidates.Sort();   // mismo orden que el barrido entero (fila a fila): igual en todos los PCs
                    foreach (int idx in candidates)
                        if (IsLooseAt(idx % textureWidth, idx / textureWidth)) loose.Add(idx);
                }
                if (VoxelDebug && pass == 0) Debug.Log($"[Voxel] centro px=({c.x},{c.y}) r={r} zona x {rx0}-{rx1} y {ry0}-{ry1} · sueltos en la 1ª pasada: {loose.Count}");
                if (loose.Count == 0) break;
                candidates.Clear();
                seen.Clear();
                foreach (int idx in loose)
                {
                    int lx = idx % textureWidth, ly = idx / textureWidth;
                    cMinX = Mathf.Min(cMinX, lx); cMaxX = Mathf.Max(cMaxX, lx);
                    cMinY = Mathf.Min(cMinY, ly); cMaxY = Mathf.Max(cMaxY, ly);
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -3; dx <= 3; dx++)
                        {
                            int nx = lx + dx, ny = ly + dy;
                            if (nx < rx0 || nx > rx1 || ny < ry0 || ny > ry1) continue;
                            int ni = ny * textureWidth + nx;
                            if (seen.Add(ni)) candidates.Add(ni);
                        }
                }
                foreach (int idx in loose)
                {
                    int x = idx % textureWidth, y = idx / textureWidth;
                    var col = Loose(pixels[idx], Hash(idx, seed));
                    pixels[idx] = new Color32(0, 0, 0, 0);
                    int tx = x;
                    int ty = Settle(ref tx, y, stack, Hash(idx, seed + 7));
                    crumbleN++;
                    if (ty < 0) { flights.Add((PxWorld(x, y), PxWorld(x, Mathf.Max(0, y - 40)), col, true)); continue; }
                    stack[tx] = ty;
                    pendingIdx.Add(ty * textureWidth + tx); pendingCol.Add(col);
                    flights.Add((PxWorld(x, y), PxWorld(tx, ty), col, true));
                }
            }

            // 0.83: lo desmoronado también cambia la colisión (antes solo se avisaba
            // del círculo del cráter y los granos caídos más lejos dejaban bordes viejos).
            if (cMaxX >= 0) MarkSolidChanged(cMinX, cMinY, cMaxX, cMaxY);

            // ---- 2. Escombro: parte de lo arrancado vuelve a caer alrededor ----
            int removed = carveLogBuf.Count;
            // Desde el centro del cráter (aire): si cae en una pared, sube como mucho un poco
            // (una explosión honda no tira escombro hasta la superficie de arriba).
            int startY = Mathf.Clamp(c.y, 1, textureHeight - 2);
            for (int i = 0; i < removed && depositN < MaxDeposit; i++)
            {
                int idx = carveLogBuf[i];
                int h = Hash(idx, seed);
                if (h % 100 >= DepositPercent) continue;
                int x = idx % textureWidth, y = idx / textureWidth;
                int side = x > c.x ? 1 : x < c.x ? -1 : ((h >> 3) & 1) == 0 ? -1 : 1;
                float u = ((h >> 8) & 1023) / 1023f;
                bool inside = ((h >> 20) % 10) < 3;
                int tx = inside ? c.x + side * Mathf.RoundToInt(r * 0.75f * u) : c.x + side * Mathf.RoundToInt(r * (1.0f + 0.9f * u));
                int ty = Settle(ref tx, startY, stack, h >> 4);
                if (ty < 0) { tx = c.x + side * (r / 3); ty = Settle(ref tx, startY, stack, h >> 5); }   // dentro del cráter
                if (ty < 0) continue;
                stack[tx] = ty;
                var col = Loose(carveLogCol[i], h);
                pendingIdx.Add(ty * textureWidth + tx); pendingCol.Add(col);
                flights.Add((PxWorld(x, y), PxWorld(tx, ty), col, false));
                depositN++;
            }
            if (pendingIdx.Count > 0) pendingAt = Time.time + GrainFlight;

            // ---- 3. Grietas desde el borde ----
            int cracks = 2 + (seed & 3);
            int crackN = 0;
            for (int k = 0; k < cracks; k++)
            {
                int h = Hash(seed, k + 101);
                // Hacia abajo y a los lados (por arriba suele estar el cielo)
                float ang = Mathf.Lerp(190f, 350f, (h & 1023) / 1023f) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float t = r * 0.5f;
                while (t < r * 2f && !Solid(c.x + Mathf.RoundToInt(d.x * t), c.y + Mathf.RoundToInt(d.y * t))) t += 1f;
                int len = 5 + (h >> 10) % 12;
                float wob = 0f;
                for (int s = 0; s < len; s++, t += 1f)
                {
                    wob += (((h >> (s % 20)) & 3) - 1.5f) * 0.35f;
                    int px = c.x + Mathf.RoundToInt(d.x * t - d.y * wob), py = c.y + Mathf.RoundToInt(d.y * t + d.x * wob);
                    if (!Solid(px, py)) { if (s < 3) continue; break; }
                    int idx = py * textureWidth + px;
                    var p = pixels[idx];
                    float k2 = s < len - 3 ? 0.5f : 0.7f;   // la punta, más clarita
                    pixels[idx] = new Color32((byte)(p.r * k2), (byte)(p.g * k2), (byte)(p.b * k2), p.a);
                    crackN++;
                }
            }

            LastDeposited = depositN; LastCrumbled = crumbleN; LastCracks = crackN;

            // ---- 4. Lo que se ve: granitos volando (solo efecto, puede usar azar) ----
            if (Application.isBatchMode) return;
            float px1 = 1f / pixelsPerUnit;
            Vector2 center = PxWorld(c.x, c.y);
            foreach (var f in flights)
                Ratms.Networking.Fx.GrainFlight(f.from, f.to, GrainFlight, f.col, px1, f.drop);
            int debris = Mathf.Min(170, removed / 6);
            for (int i = 0; i < debris && removed > 0; i++)
            {
                int j = Random.Range(0, removed);
                int idx = carveLogBuf[j];
                Ratms.Networking.Fx.PixelDebris(PxWorld(idx % textureWidth, idx / textureWidth), center, carveLogCol[j], px1);
            }
        }
    }
}
