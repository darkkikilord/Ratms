using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.6 — LA TIERRA SE DERRUMBA COMO TIERRA. Antes, lo que quedaba colgando
    ///  bajaba entero, como un ladrillo, y solo si estaba suelto del todo. Ahora:
    ///
    ///   1. ¿QUÉ AGUANTA? (<see cref="Unsupported"/>) El apoyo sale del fondo del mapa
    ///      y sube gratis; hacia los lados se va gastando, más deprisa cuanto más fina
    ///      es la capa. Si llega gastado del todo, ese trozo se cae aunque siga tocando
    ///      la pared: un techo largo y fino se hunde, uno grueso aguanta.
    ///   2. CAE por columnas de píxeles hasta lo que haya debajo, y conserva sus vetas
    ///      y su hierba.
    ///   3. SE DESPARRAMA: lo que queda demasiado empinado resbala hasta hacer un montón
    ///      (también las paredes que deja cortadas a pico una explosión).
    ///
    ///  ⚠ Las ISLAS FLOTANTES (ancladas al generar el mapa) no cambian: son apoyo, no
    ///  se caen. Y cada cueva o voladizo del mapa recuerda cuánto colgaba de nacimiento
    ///  (<see cref="allow"/>): solo se hunde si ha perdido bastante más apoyo.
    ///
    ///  ⚠ RED: solo cuentas con enteros y sin azar, así que la misma orden da los mismos
    ///  píxeles en todos los PCs. La tierra que cae queda "pendiente" y se va posando;
    ///  cualquier otro cambio del terreno la posa antes de golpe (<see cref="FlushPending"/>).
    /// </summary>
    public partial class DestructibleTerrain
    {
        // ---- Cuánto aguanta la tierra (en veinteavos de celda) ----
        private const int Side = 20, Hang = 8;
        /// <summary>Voladizo que aguanta la tierra fina: 20 celdas ≈ 1,9 u (la gruesa, 2,5 veces más).</summary>
        private const int Strength = 400;
        /// <summary>Junto a una explosión la tierra queda removida y aguanta mucho menos.</summary>
        private const int ShakenStrength = 80;
        /// <summary>Con menos píxeles que estos no merece la pena mover nada.</summary>
        public const int MinSlump = 60;

        private byte[] cells;          // 0 aire · 1 tierra · 2 roca dura
        private int[] allow;           // cuánto puede colgar cada celda sin caerse
        private readonly List<RectInt> cellRects = new();
        private bool cellsAll = true;
        /// <summary>Cambia cada vez que cambia la forma de la tierra.</summary>
        public int SolidVersion { get; private set; }

        private void NoteCells(int x0, int y0, int x1, int y1)
        {
            SolidVersion++;
            if (cellsAll) return;
            if (cellRects.Count > 200) { cellsAll = true; cellRects.Clear(); return; }
            cellRects.Add(new RectInt(x0 / Cell, y0 / Cell, x1 / Cell - x0 / Cell, y1 / Cell - y0 / Cell));
        }

        private void NoteAllCells() { SolidVersion++; cellsAll = true; cellRects.Clear(); }

        private byte CellState(int cx, int cy)
        {
            int x0 = cx * Cell, y0 = cy * Cell;
            int x1 = Mathf.Min(textureWidth, x0 + Cell), y1 = Mathf.Min(textureHeight, y0 + Cell);
            byte s = 0;
            for (int y = y0; y < y1; y++)
                for (int i = y * textureWidth + x0, e = y * textureWidth + x1; i < e; i++)
                {
                    byte a = pixels[i].a;
                    if (a == HardAlpha) return 2;
                    if (a != 0 && a != DecorAlpha && a != LavaAlpha && a != QuicksandAlpha) s = 1;
                }
            return s;
        }

        private void RefreshCells()
        {
            if (cells == null || cells.Length != cw * ch) { cells = new byte[cw * ch]; cellsAll = true; }
            if (cellsAll)
            {
                for (int cy = 0; cy < ch; cy++) for (int cx = 0; cx < cw; cx++) cells[cy * cw + cx] = CellState(cx, cy);
            }
            else
                foreach (var r in cellRects)
                    for (int cy = Mathf.Max(0, r.yMin); cy <= Mathf.Min(ch - 1, r.yMax); cy++)
                        for (int cx = Mathf.Max(0, r.xMin); cx <= Mathf.Min(cw - 1, r.xMax); cx++)
                            cells[cy * cw + cx] = CellState(cx, cy);
            cellsAll = false;
            cellRects.Clear();
        }

        /// <summary>Mapa nuevo: se apunta cuánto cuelga ya cada celda, para que nada de lo que venía así se caiga solo.</summary>
        private void MeasureStrength()
        {
            RefreshCells();
            allow = new int[cw * ch];
            var d = Support(cells, anchored, null, cw, ch, 0, 0, 0);
            for (int i = 0; i < d.Length; i++)
                allow[i] = cells[i] == 0 || d[i] == int.MaxValue ? Strength : Mathf.Max(Strength, d[i] + d[i] / 5 + 8 * Side);
        }

        /// <summary>Foto de lo que hace falta para mirar qué se cae (la cuenta puede ir en otro hilo).</summary>
        public class Snapshot { public byte[] cells; public bool[] anchored; public int[] allow; public int w, h, bx, by, br, version; }

        public Snapshot TakeSnapshot(Vector2 at, float radius)
        {
            if (pixels == null || anchored == null || allow == null) return null;
            FlushPending();
            RefreshCells();
            Vector3 l = transform.InverseTransformPoint(at);
            return new Snapshot
            {
                cells = (byte[])cells.Clone(), anchored = (bool[])anchored.Clone(), allow = allow, w = cw, h = ch, version = SolidVersion,
                bx = Mathf.RoundToInt(l.x * pixelsPerUnit / Cell), by = Mathf.RoundToInt(l.y * pixelsPerUnit / Cell),
                br = Mathf.RoundToInt(radius * 1.5f * pixelsPerUnit / Cell),
            };
        }

        /// <summary>Celdas de tierra que se han quedado sin apoyo suficiente (de abajo arriba). Vale en cualquier hilo.</summary>
        public static List<int> Unsupported(Snapshot s)
        {
            var d = Support(s.cells, s.anchored, s.allow, s.w, s.h, s.bx, s.by, s.br);
            var o = new List<int>();
            for (int i = 0; i < d.Length; i++) if (s.cells[i] != 0 && d[i] == int.MaxValue) o.Add(i);
            return o;
        }

        /// <summary>
        ///  Lo gastado que llega el apoyo a cada celda (int.MaxValue = no llega).
        ///  <paramref name="limit"/> null = solo medir. (bx, by, br) = zona removida por una explosión.
        /// </summary>
        private static int[] Support(byte[] st, bool[] anch, int[] limit, int w, int h, int bx, int by, int br)
        {
            int n = w * h;
            var dist = new int[n];
            // Grosor de la capa en vertical: lo grueso aguanta más
            var side = new byte[n];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h;)
                {
                    if (st[y * w + x] == 0) { y++; continue; }
                    int y0 = y; while (y < h && st[y * w + x] != 0) y++;
                    int t = y - y0;
                    int c = t <= 8 ? Side : t >= 20 ? Side * 2 / 5 : Side * 8 / t;
                    for (int k = y0; k < y; k++) side[k * w + x] = (byte)(st[k * w + x] == 2 ? 5 : c);
                }
            const int Ring = 32;   // mayor que cualquier paso
            var ring = new List<int>[Ring];
            for (int i = 0; i < Ring; i++) ring[i] = new List<int>();
            int left = 0;
            for (int i = 0; i < n; i++)
            {
                dist[i] = int.MaxValue;
                if (st[i] != 0 && (i < w || anch[i])) { dist[i] = 0; ring[0].Add(i); left++; }
            }
            int br2 = br * br;
            for (int now = 0; left > 0; now++)
            {
                var q = ring[now % Ring];
                for (int k = 0; k < q.Count; k++)   // puede crecer mientras (subir es gratis)
                {
                    int i = q[k]; left--;
                    if (dist[i] != now) continue;
                    int x = i % w, y = i / w;
                    if (y + 1 < h)
                    {
                        To(i + w, now);
                        if (x > 0) To(i + w - 1, now + side[i + w - 1] * 3 / 5);
                        if (x + 1 < w) To(i + w + 1, now + side[i + w + 1] * 3 / 5);
                    }
                    if (x > 0) To(i - 1, now + side[i - 1]);
                    if (x + 1 < w) To(i + 1, now + side[i + 1]);
                    if (y > 0) To(i - w, now + Hang);
                }
                q.Clear();
            }
            return dist;

            void To(int j, int d)
            {
                if (st[j] == 0 || d >= dist[j]) return;
                if (limit != null)
                {
                    int max = limit[j];
                    if (br > 0)
                    {
                        int dx = j % w - bx, dy = j / w - by;
                        // Lo que ya colgaba de nacimiento conserva casi lo suyo
                        // La zona removida es una chimenea: también lo que quedaba encima de la explosión
                        if (dx * dx < br2 && dy > -br && dy < br * 7 / 4) max = Mathf.Max(ShakenStrength, max > Strength ? max - 5 * Side : 0);
                    }
                    if (d > max) return;
                }
                dist[j] = d;
                ring[d % Ring].Add(j); left++;
            }
        }

        // ==============================================================
        //  CAER Y DESPARRAMARSE
        // ==============================================================
        internal struct Seg { public int sx, sy, len; public bool loose; }
        private class Pile
        {
            public int x, y, h;              // desde qué píxel y cuánto levanta
            public readonly List<Seg> segs = new();
            public Seg decor;                // la hierba de encima (se pierde si resbala)
            public bool fell, queued;
        }
        internal struct Move { public int sx, sy, len, dx, dy; public bool loose, decor; public float t0, t1; }

        /// <summary>Un derrumbe ya calculado: qué se mueve, adónde y cuándo llega.</summary>
        public class Slump
        {
            internal int x0, y0, w, h;           // caja de lo que se ha levantado
            internal Color32[] src;
            internal List<Move> moves = new();
            internal Vector2 at; internal float radius;
            internal int next, version;
            internal GameObject view; internal Mesh mesh; internal Texture2D tex; internal Material mat;
            internal float started;
            /// <summary>Píxeles que cambian de sitio, y cuántos de ellos caían (no resbalaban).</summary>
            public int moved, fallen;
            /// <summary>Segundos hasta que se posa el último grano.</summary>
            public float seconds;
        }

        private Slump held;       // calculado, sin confirmar (el servidor lo mira antes de mandarlo)
        private Slump slump;      // cayendo ahora mismo
        /// <summary>¿Hay tierra cayendo?</summary>
        public bool Slumping => slump != null;
        /// <summary>Pruebas: el último derrumbe.</summary>
        public static int LastSlumpMoved, LastSlumpFallen, LastSlumpSteps;
        /// <summary>Suma de los derrumbes seguidos (las pruebas la ponen a 0).</summary>
        public static int SlumpMovedSum, SlumpFallenSum;
        public static float LastSlumpMs;

        private const float SlumpG = 26f;
        /// <summary>Lo que viaja encima de la tierra que cae sin ser tierra: hierba, lava, arenas (y hasta qué altura).</summary>
        private const int Cargo = 120;
        private static bool IsCargo(Color32 c) => c.a != 0 && !IsSolidPixel(c);

        /// <summary>SOLO PRUEBAS: celdas que se caerían ahora mismo.</summary>
        public int TestLoose() => Unsupported(TakeSnapshot(Vector2.zero, 0f)).Count;
        /// <summary>SOLO PRUEBAS: el centro de una isla flotante (null si no hay).</summary>
        public Vector2? TestIsland()
        {
            for (int i = anchored.Length - 1; i >= 0; i--)
            {
                if (!anchored[i]) continue;
                int x = i % cw, y = i / cw, x1 = x, y1 = y;
                while (x1 + 1 < cw && anchored[y * cw + x1 + 1]) x1++;
                x = (x + x1) / 2;
                while (y1 > 0 && anchored[(y1 - 1) * cw + x]) y1--;
                if (y - y1 > 8) return PxWorld(x * Cell, (y + y1) / 2 * Cell);
            }
            return null;
        }
        /// <summary>SOLO PRUEBAS: qué píxeles son tierra de una isla; y cuántos de esos faltan ahora.</summary>
        public List<int> TestIslandPixels()
        {
            FlushPending();
            var o = new List<int>();
            for (int i = 0; i < pixels.Length; i++) if (IsSolidPixel(pixels[i]) && AnchoredPx(i % textureWidth, i / textureWidth)) o.Add(i);
            return o;
        }
        public int TestMissing(List<int> px) { FlushPending(); int n = 0; foreach (int i in px) if (!IsSolidPixel(pixels[i])) n++; return n; }
        /// <summary>SOLO PRUEBAS: lava que ha quedado en el aire.</summary>
        public int TestFloatingLava()
        {
            FlushPending();
            int n = 0;
            for (int i = textureWidth; i < pixels.Length; i++) if (pixels[i].a == LavaAlpha && pixels[i - textureWidth].a == 0) n++;
            return n;
        }

        /// <summary>
        ///  Calcula el derrumbe y LEVANTA esa tierra del mapa (sin avisar todavía a nadie).
        ///  Después, <see cref="Collapse"/> lo confirma o <see cref="DropPlan"/> la devuelve.
        /// </summary>
        public Slump PlanCollapse(Vector2 at, float radius, List<int> falling)
        {
            FlushPending();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Vector3 l = transform.InverseTransformPoint(at);
            int bx = Mathf.RoundToInt(l.x * pixelsPerUnit), by = Mathf.RoundToInt(l.y * pixelsPerUnit);
            int br = Mathf.CeilToInt(radius * craterRadiusScale * pixelsPerUnit);
            int seed = unchecked(bx * 73856093 ^ by * 19349663);

            // ---- Caja de trabajo ----
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            foreach (int c in falling)
            {
                int cx = c % cw, cy = c / cw;
                if (cx < minX) minX = cx; if (cx > maxX) maxX = cx;
                if (cy < minY) minY = cy; if (cy > maxY) maxY = cy;
            }
            if (maxX >= 0) { minX *= Cell; minY *= Cell; maxX = Mathf.Min(textureWidth - 1, maxX * Cell + Cell - 1); maxY = Mathf.Min(textureHeight - 1, maxY * Cell + Cell - 1 + Cargo); }
            int lx0 = Mathf.Clamp(bx - br * 8 / 5, 1, textureWidth - 2), lx1 = Mathf.Clamp(bx + br * 8 / 5, 1, textureWidth - 2);
            int lTop = Mathf.Clamp(by + br * 5 / 2, 0, textureHeight - 1), lBot = Mathf.Clamp(by - br * 6 / 5, 1, textureHeight - 1);
            if (br > 0)
            {
                minX = Mathf.Min(minX, lx0); maxX = Mathf.Max(maxX, lx1);
                minY = Mathf.Min(minY, Mathf.Max(0, lBot - br)); maxY = Mathf.Max(maxY, Mathf.Min(textureHeight - 1, lTop + Cargo));
            }
            var s = new Slump { at = at, radius = radius };
            if (maxX < 0) { s.version = SolidVersion; return held = s; }
            s.x0 = minX; s.y0 = minY; s.w = maxX - minX + 1; s.h = maxY - minY + 1;
            s.src = new Color32[s.w * s.h];

            var piles = new List<Pile>[textureWidth];
            var order = new List<Pile>();
            var air = new Color32(0, 0, 0, 0);
            Color32 Take(int x, int y) { int i = y * textureWidth + x; var c = pixels[i]; s.src[(y - s.y0) * s.w + x - s.x0] = c; pixels[i] = air; return c; }

            // ---- 1. Lo que se ha quedado sin apoyo, a trozos de columna ----
            var runs = new List<(int x, int y, int len, int decor)>();
            if (falling.Count > 0)
            {
                var mark = new bool[cw * ch];
                foreach (int c in falling) mark[c] = true;
                for (int x = minX; x <= maxX; x++)
                    for (int y = minY; y <= maxY;)
                    {
                        if (!mark[y / Cell * cw + x / Cell] || !Solid(x, y)) { y++; continue; }
                        int y0 = y;
                        while (y <= maxY && mark[y / Cell * cw + x / Cell] && Solid(x, y)) { Take(x, y); y++; }
                        int len = y - y0, d = 0;
                        while (y + d <= maxY && d < Cargo && IsCargo(pixels[(y + d) * textureWidth + x])) { Take(x, y + d); d++; }
                        runs.Add((x, y0, len, d));
                    }
            }
            // Lava o arenas que se han quedado sin fondo: también bajan
            for (int x = minX; x <= maxX; x++)
                for (int y = Mathf.Max(1, minY); y <= maxY; y++)
                {
                    byte a = pixels[y * textureWidth + x].a, u = pixels[(y - 1) * textureWidth + x].a;
                    if ((a != LavaAlpha && a != QuicksandAlpha) || (u != 0 && u != DecorAlpha)) continue;
                    int d = 0;
                    while (y + d <= maxY && d < Cargo && IsCargo(pixels[(y + d) * textureWidth + x])) { Take(x, y + d); d++; }
                    runs.Add((x, y, 0, d));
                    s.moved += d;   // 0.99.7: cuenta como derrumbe; si no, las arenas sin fondo se quedaban en el aire
                    y += d;
                }
            // Hasta dónde baja el aire en cada columna (se recuerda para no volver a mirarlo)
            var airLow = new int[textureWidth]; var airHigh = new int[textureWidth];
            for (int i = 0; i < textureWidth; i++) airHigh[i] = -1;

            // Primer píxel libre al bajar desde (x, y). -1 = está ocupado · 0 = no hay fondo
            int Floor(int x, int y)
            {
                if (y < 0) return -1;
                if (y >= textureHeight) y = textureHeight - 1;
                if (!(airHigh[x] >= y && airLow[x] <= y))
                {
                    if (Solid(x, y)) return -1;
                    int k = y; while (k > 0 && !Solid(x, k - 1)) k--;
                    airLow[x] = k; airHigh[x] = y;
                }
                int best = airLow[x];
                var ps = piles[x];
                if (ps != null)
                    foreach (var p in ps)
                    {
                        if (y >= p.y && y < p.y + p.h) return -1;
                        int top = p.y + p.h;
                        if (top <= y && top > best) best = top;
                    }
                return best;
            }
            Pile At(int x, int y)   // el montón cuya cima es y (o uno nuevo)
            {
                var ps = piles[x] ??= new List<Pile>();
                foreach (var p in ps) if (p.y + p.h == y) return p;
                var q = new Pile { x = x, y = y };
                ps.Add(q); order.Add(q);
                return q;
            }

            var lost = new List<Move>();
            foreach (var (x, y0, len, d) in runs)   // de abajo arriba en cada columna
            {
                s.fallen += len;
                int f = y0 == 0 ? 0 : Floor(x, y0);
                if (f <= 0) { lost.Add(new Move { sx = x, sy = y0, len = len + d, dy = -y0 - len - d - 64 }); continue; }
                var p = At(x, f);
                if (len == 0) { p.decor = new Seg { sx = x, sy = y0, len = d }; continue; }
                p.segs.Add(new Seg { sx = x, sy = y0, len = len });
                p.h += len; p.fell = true;
                p.decor = new Seg { sx = x, sy = y0 + len, len = d };
            }

            // ---- 2. Las paredes a pico que deja la explosión: su capa de fuera también resbala ----
            if (br > 0)
                for (int x = lx0; x <= lx1; x++)
                {
                    if (Solid(x, lTop)) continue;      // muy por debajo de la superficie
                    int y = lTop; while (y > lBot && !Solid(x, y - 1)) y--;
                    if (y <= lBot || Floor(x, y) != y) continue;   // no hay suelo cerca, o ya le ha caído algo encima
                    int depth = br * 9 / 10, n = 0;
                    while (n < depth && y - 1 - n > 0 && Solid(x, y - 1 - n) && pixels[(y - 1 - n) * textureWidth + x].a != HardAlpha && !AnchoredPx(x, y - 1 - n)) n++;
                    if (n < 3) continue;
                    var p = new Pile { x = x, y = y - n, h = n };
                    p.segs.Add(new Seg { sx = x, sy = y - n, len = n });
                    int dn = 0;
                    while (y + dn < textureHeight && dn < Cargo && IsCargo(pixels[(y + dn) * textureWidth + x])) { Take(x, y + dn); dn++; }
                    p.decor = new Seg { sx = x, sy = y, len = dn };
                    for (int k = 0; k < n; k++) Take(x, y - n + k);
                    airHigh[x] = -1;
                    (piles[x] ??= new List<Pile>()).Add(p); order.Add(p);
                }

            // ---- 3. Desparramarse: lo que está más empinado de la cuenta rueda cuesta abajo ----
            var queue = new Queue<Pile>();
            void Wake(Pile p) { if (p != null && !p.queued && p.h > 0) { p.queued = true; queue.Enqueue(p); } }
            void WakeColumn(int x) { if (x > 0 && x < textureWidth && piles[x] != null) foreach (var p in piles[x]) Wake(p); }
            foreach (var p in order) Wake(p);
            var hand = new List<Seg>();
            int steps = 0;
            while (queue.Count > 0 && steps < 600000)
            {
                var p = queue.Dequeue(); p.queued = false;
                int was = p.y + p.h;
                for (int guard = 0; guard < 64 && p.h > 0; guard++)
                {
                    steps++;
                    int top = p.y + p.h;
                    // Tierra removida: 45°. En bloque: más empinada (63°).
                    int limit = p.segs[p.segs.Count - 1].loose ? 1 : 2;
                    int fa = p.x > 1 ? Floor(p.x - 1, top - 1) : 0, fb = p.x < textureWidth - 2 ? Floor(p.x + 1, top - 1) : 0;
                    int da = fa < 0 ? 0 : top - fa, db = fb < 0 ? 0 : top - fb;
                    if (da <= limit && db <= limit) break;
                    int dir = da > db || (da == db && (Hash(p.x, seed + top) & 1) == 0) ? -1 : 1;
                    int n = Mathf.Clamp((Mathf.Max(da, db) - limit + 1) / 2, 1, Mathf.Min(p.h, 24));
                    // Se cogen n píxeles de la cima...
                    hand.Clear(); p.decor = default;
                    for (int need = n; need > 0;)
                    {
                        var g = p.segs[p.segs.Count - 1]; p.segs.RemoveAt(p.segs.Count - 1);
                        int take = Mathf.Min(need, g.len);
                        hand.Add(new Seg { sx = g.sx, sy = g.sy + g.len - take, len = take, loose = true });
                        if (take < g.len) { g.len -= take; p.segs.Add(g); }
                        need -= take;
                    }
                    p.h -= n;
                    // ...y ruedan mientras encuentren cuesta abajo
                    int cur = p.x + dir, y = dir < 0 ? fa : fb;
                    while (y > 0 && steps++ < 600000)
                    {
                        int nx = cur + dir;
                        if (nx < 1 || nx > textureWidth - 2) { y = 0; break; }
                        int ny = Floor(nx, y);
                        if (ny < 0 || y - ny <= 1) break;
                        cur = nx; y = ny;
                    }
                    if (y <= 0)
                        foreach (var g in hand) lost.Add(new Move { sx = g.sx, sy = g.sy, len = g.len, dx = cur - g.sx, dy = -g.sy - g.len - 64, loose = true });
                    else
                    {
                        var q = At(cur, y);
                        for (int i = hand.Count - 1; i >= 0; i--) q.segs.Add(hand[i]);
                        q.h += n; q.decor = default;
                        Wake(q); WakeColumn(cur - 1); WakeColumn(cur + 1);
                    }
                    WakeColumn(p.x - dir);
                }
                if (p.h > 0 && p.y + p.h != was) { WakeColumn(p.x - 1); WakeColumn(p.x + 1); Wake(p); }
            }
            LastSlumpSteps = steps;

            // ---- 4. Qué acaba dónde, y cuándo ----
            int low = int.MaxValue;
            foreach (var r in runs) if (r.y < low) low = r.y;
            if (low == int.MaxValue) low = by;
            float ppu = pixelsPerUnit;
            Move Timed(Move m)
            {
                int hb = BlockOf(m.sx, m.sy, seed, out int mid);   // 0.99.21: cae a pedruscos de varios tamaños, y antes tiembla
                m.t0 = Warning + Mathf.Clamp((mid - low) / ppu * 0.05f, 0f, 0.6f) + (hb & 63) / 63f * 0.26f + (m.loose ? 0.08f : 0f);
                float fall = Mathf.Sqrt(2f * Mathf.Max(1, -m.dy) / ppu / SlumpG);
                m.t1 = m.t0 + Mathf.Min(1.3f, fall + Mathf.Abs(m.dx) / ppu * 0.12f);
                return m;
            }
            const int Slice = 40;   // cada tira se parte por donde se parten los pedruscos
            foreach (var p in order)
            {
                int y = p.y; float last = 0f;
                foreach (var g in p.segs)
                {
                    if (g.sx == p.x && g.sy == y) { PutBack(p.x, y, g.len); y += g.len; continue; }
                    s.moved += g.len;
                    for (int k = 0, cut; k < g.len; k += cut)
                    {
                        int id = BlockOf(g.sx, g.sy + k, seed, out _); cut = 1;
                        while (k + cut < g.len && cut < Slice && BlockOf(g.sx, g.sy + k + cut, seed, out _) == id) cut++;
                        var m = Timed(new Move { sx = g.sx, sy = g.sy + k, len = cut, dx = p.x - g.sx, dy = y - g.sy, loose = g.loose });
                        if (m.t1 < last) m.t1 = last;   // no se posa antes que lo de debajo
                        last = m.t1;
                        s.moves.Add(m);
                    }
                    y += g.len;
                }
                if (p.decor.len <= 0) continue;
                if (p.decor.sx == p.x && p.decor.sy == y) { PutBack(p.x, y, p.decor.len); continue; }
                var dm = Timed(new Move { sx = p.decor.sx, sy = p.decor.sy, len = p.decor.len, dx = p.x - p.decor.sx, dy = y - p.decor.sy, decor = true });
                dm.t1 = Mathf.Max(dm.t1, last);
                s.moves.Add(dm);
            }
            foreach (var m in lost) { s.moved += m.len; s.moves.Add(Timed(m)); }
            s.moves.Sort((a, b) => a.t1 != b.t1 ? a.t1.CompareTo(b.t1) : a.sx != b.sx ? a.sx.CompareTo(b.sx) : a.sy.CompareTo(b.sy));
            s.seconds = s.moves.Count > 0 ? s.moves[s.moves.Count - 1].t1 : 0f;
            s.version = SolidVersion;
            LastSlumpMs = (float)sw.Elapsed.TotalMilliseconds;
            return held = s;

            void PutBack(int x, int y, int len)
            {
                for (int k = 0; k < len; k++) pixels[(y + k) * textureWidth + x] = s.src[(y + k - s.y0) * s.w + x - s.x0];
            }
        }

        /// <summary>El plan no interesa: la tierra vuelve a su sitio, como si nada.</summary>
        public void DropPlan()
        {
            var s = held; held = null;
            if (s == null || s.src == null) return;
            for (int y = 0; y < s.h; y++)
                for (int x = 0; x < s.w; x++)
                {
                    var c = s.src[y * s.w + x];
                    if (c.a != 0) pixels[(s.y0 + y) * textureWidth + s.x0 + x] = c;
                }
        }

        /// <summary>
        ///  (Todos) ¡Se derrumba! Mismo mapa + misma orden = mismo resultado.
        ///  <paramref name="instant"/> = sin verlo caer (historial de quien entra tarde).
        /// </summary>
        public Slump Collapse(Vector2 at, float radius, bool instant = false)
        {
            if (pixels == null || anchored == null || allow == null) return null;
            Slump s;
            if (held != null && held.version == SolidVersion && held.at == at && held.radius == radius) s = held;
            else
            {
                DropPlan();
                s = PlanCollapse(at, radius, Unsupported(TakeSnapshot(at, radius)));
            }
            held = null;
            LastSlumpMoved = s.moved; LastSlumpFallen = s.fallen;
            SlumpMovedSum += s.moved; SlumpFallenSum += s.fallen;
            if (s.moves.Count == 0) return s;
            slump = s; s.next = 0; s.started = Time.time;
            int ax = int.MaxValue, ay = int.MaxValue, zx = -1, zy = -1;
            foreach (var m in s.moves)
            {
                if (m.sx < ax) ax = m.sx; if (m.sx > zx) zx = m.sx;
                if (m.sy < ay) ay = m.sy; if (m.sy + m.len > zy) zy = m.sy + m.len;
            }
            MarkSolidChanged(ax, ay, zx, Mathf.Min(textureHeight - 1, zy));
            ClearEmptyAnchors(ax, ay, zx, zy);
            dirty = true;
            if (instant || Application.isBatchMode) { SettleSlump(float.MaxValue); return s; }
            BuildSlumpView(s);
            return s;
        }

        /// <summary>Posa lo que ya ha llegado (o todo). Va por tandas para no rehacer los bordes en cada fotograma.</summary>
        private void SettleSlump(float until)
        {
            var s = slump;
            if (s == null) return;
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1, solid = 0;
            while (s.next < s.moves.Count && s.moves[s.next].t1 <= until)
            {
                var m = s.moves[s.next++];
                int tx = m.sx + m.dx;
                if (tx < 0 || tx >= textureWidth) continue;
                // Alguna columna queda más oscura: son las fisuras del bloque que ha bajado
                bool crack = !m.loose && !m.decor && (Hash(m.sx, m.dy) % 9) == 0;
                for (int k = 0; k < m.len; k++)
                {
                    int ty = m.sy + m.dy + k;
                    if (ty < 0 || ty >= textureHeight) continue;
                    int i = ty * textureWidth + tx;
                    if (IsSolidPixel(pixels[i])) continue;
                    var c = s.src[(m.sy + k - s.y0) * s.w + m.sx - s.x0];
                    if (m.loose && c.a == 255) c = Loose(c, Hash(tx, ty));
                    else if (crack) c = new Color32((byte)(c.r * 3 / 4), (byte)(c.g * 3 / 4), (byte)(c.b * 3 / 4), c.a);
                    pixels[i] = c;
                }
                if (!m.decor) solid += m.len;
                if (tx < x0) x0 = tx; if (tx > x1) x1 = tx;
                if (m.sy + m.dy < y0) y0 = Mathf.Max(0, m.sy + m.dy);
                if (m.sy + m.dy + m.len > y1) y1 = Mathf.Min(textureHeight - 1, m.sy + m.dy + m.len);
            }
            if (x1 >= 0 && y1 >= 0) { MarkSolidChanged(x0, y0, x1, y1); dirty = true; }
            if (s.next < s.moves.Count)
            {
                if (solid > 0) SlumpLanded?.Invoke(s, new Rect(PxWorld(x0, y0), new Vector2(x1 - x0, y1 - y0) / pixelsPerUnit), solid);
                return;
            }
            slump = null;
            if (s.fallen > 400 || newMap) SlumpDone(s);
            if (s.view != null) { Destroy(s.view); Destroy(s.mesh); Destroy(s.tex); Destroy(s.mat); }
            if (until < float.MaxValue && solid > 0) SlumpLanded?.Invoke(s, new Rect(PxWorld(x0, y0), new Vector2(x1 - x0, y1 - y0) / pixelsPerUnit), solid);
        }

        private void SlumpDone(Slump s)
        {
            int a = textureWidth, b = -1;
            foreach (var m in s.moves) { if (m.loose || m.decor) continue; if (m.sx < a) a = m.sx; if (m.sx > b) b = m.sx; }
            if (b >= a && !newMap) TerrainCaveBackdrop.Lower(this, a, b);
        }

        /// <summary>Se ha posado una tanda (zona del mundo, píxeles): polvo y ruido.</summary>
        public static event System.Action<Slump, Rect, int> SlumpLanded;

        private float nextSettle;
        private void SlumpTick()
        {
            if (slump == null) return;
            float t = Time.time - slump.started;
            if (slump.mat != null) slump.mat.SetFloat("_T", t);
            if (Time.time < nextSettle) return;
            nextSettle = Time.time + 0.12f;
            SettleSlump(t);
        }

        /// <summary>Lo que tiembla la tierra antes de soltarse (s).</summary>
        public const float Warning = 0.34f;

        /// <summary>A qué pedrusco pertenece un píxel: trozos irregulares, de un puño a una rata entera.</summary>
        private static int BlockOf(int x, int y, int seed, out int mid)
        {
            const int C = 17; int gx = x / C, gy = y / C, best = int.MaxValue, id = 0; mid = y;
            for (int j = gy - 1; j <= gy + 1; j++)
                for (int i = gx - 1; i <= gx + 1; i++)
                {
                    int h = Hash(i + seed % 9973, j * 31 + seed / 9973), cy = j * C + h / 23 % C, a = x - i * C - h % C, b = y - cy;
                    int d = a * a + b * b - (h >> 12) % 170;   // unos se comen a los vecinos
                    if (d < best) { best = d; id = h; mid = cy; }
                }
            return id;
        }

        /// <summary>El dibujo de lo que cae, con las grietas entre pedruscos (en el suelo se posa sin ellas).</summary>
        private Color32[] Cracked(Slump s)
        {
            Vector3 l = transform.InverseTransformPoint(s.at); int W = s.w;
            int seed = unchecked(Mathf.RoundToInt(l.x * pixelsPerUnit) * 73856093 ^ Mathf.RoundToInt(l.y * pixelsPerUnit) * 19349663);   // la misma que usa Timed
            var px = (Color32[])s.src.Clone(); var ids = new int[px.Length];
            for (int i = 0; i < px.Length; i++) if (px[i].a != 0) ids[i] = BlockOf(s.x0 + i % W, s.y0 + i / W, seed, out _);
            for (int y = 1; y < s.h - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    int i = y * W + x; var c = px[i]; if (c.a == 0) continue;
                    int b = ids[i]; bool edge = b != ids[i + 1] || b != ids[i - W], lit = !edge && (b != ids[i - 1] || b != ids[i + W]);
                    if (edge) px[i] = new Color32((byte)(c.r / 2), (byte)(c.g / 2), (byte)(c.b / 2), c.a);
                    else if (lit) px[i] = new Color32((byte)Mathf.Min(255, c.r * 5 / 4), (byte)Mathf.Min(255, c.g * 5 / 4), (byte)Mathf.Min(255, c.b * 5 / 4), c.a);
                }
            return px;
        }

        private void BuildSlumpView(Slump s)
        {
            s.tex = new Texture2D(s.w, s.h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            s.tex.SetPixelData(Cracked(s), 0);
            s.tex.Apply(false, true);
            int n = s.moves.Count;
            var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var mv = new Vector4[n * 4]; var tri = new int[n * 6];
            float u = 1f / pixelsPerUnit, iw = 1f / s.w, ih = 1f / s.h;
            for (int i = 0; i < n; i++)
            {
                var m = s.moves[i]; int k = i * 4, q = i * 6;
                float x = m.sx * u, y = m.sy * u, X = x + u, Y = y + m.len * u;
                v[k] = new Vector3(x, y); v[k + 1] = new Vector3(X, y); v[k + 2] = new Vector3(X, Y); v[k + 3] = new Vector3(x, Y);
                float a = (m.sx - s.x0) * iw, b = (m.sy - s.y0) * ih, A = a + iw, B = b + m.len * ih;
                uv[k] = new Vector2(a, b); uv[k + 1] = new Vector2(A, b); uv[k + 2] = new Vector2(A, B); uv[k + 3] = new Vector2(a, B);
                mv[k] = mv[k + 1] = mv[k + 2] = mv[k + 3] = new Vector4(m.dx * u, m.dy * u, m.t0, m.t1);
                tri[q] = k; tri[q + 1] = k + 1; tri[q + 2] = k + 2; tri[q + 3] = k; tri[q + 4] = k + 2; tri[q + 5] = k + 3;
            }
            s.mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            s.mesh.SetVertices(v); s.mesh.SetUVs(0, uv); s.mesh.SetUVs(1, mv); s.mesh.SetTriangles(tri, 0, false);
            s.mesh.bounds = new Bounds(new Vector3(textureWidth, textureHeight) * 0.5f * u, new Vector3(textureWidth * 2, textureHeight * 3) * u);
            s.mat = new Material(GameLights.Falling) { mainTexture = s.tex };
            s.view = new GameObject("tierra cayendo");
            s.view.transform.SetParent(transform, false);
            s.view.AddComponent<MeshFilter>().sharedMesh = s.mesh;
            var mr = s.view.AddComponent<MeshRenderer>();
            mr.sharedMaterial = s.mat;
            mr.sortingLayerID = sr.sortingLayerID;
            mr.sortingOrder = sr.sortingOrder + 1;
        }

        /// <summary>
        ///  (Servidor) Píxeles de tierra que le caen encima a un cuerpo, y en cuánto
        ///  tiempo. 0 = no le da.
        /// </summary>
        public int CrushAt(Slump s, Vector2 body, float halfWidth, out float when)
        {
            when = 0f;
            Vector3 l = transform.InverseTransformPoint(body);
            int x = Mathf.RoundToInt(l.x * pixelsPerUnit), y = Mathf.RoundToInt(l.y * pixelsPerUnit), hw = Mathf.RoundToInt(halfWidth * pixelsPerUnit);
            int px = 0; when = float.MaxValue;
            foreach (var m in s.moves)
            {
                int tx = m.sx + m.dx;
                if (m.decor || tx < x - hw || tx > x + hw || m.sy <= y || m.sy + m.dy > y + 6 || -m.dy < 12) continue;
                px += m.len;
                if (m.t1 < when) when = m.t1;
            }
            return px;
        }
    }
}
