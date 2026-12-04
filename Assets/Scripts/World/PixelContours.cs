using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>Cómo construye <see cref="DestructibleTerrain"/> su collider.</summary>
    public enum TerrainColliderMode
    {
        /// <summary>Contornos exactos píxel a píxel (EdgeCollider2D por bucle). Recomendado.</summary>
        PixelContours = 0,
        /// <summary>Sistema antiguo: línea superior suavizada + cuevas cerradas (PolygonCollider2D).</summary>
        LegacySkyline = 1,
    }

    /// <summary>
    ///  Saca los CONTORNOS EXACTOS de la parte sólida de una imagen de píxeles
    ///  (algoritmo "marching squares"). Devuelve una lista de bucles cerrados:
    ///  el borde exterior del terreno, el de cada cueva, cráter, isla, etc.
    ///
    ///  Por qué existe: el collider antiguo ("skyline") solo seguía la línea
    ///  más alta de cada columna y la suavizaba. Eso hacía que:
    ///   · en los bultos el suelo físico quedase POR DEBAJO de la hierba (la
    ///     rata se hundía) y en los valles por encima (flotaba);
    ///   · cualquier hueco bajo un saliente (p. ej. un cráter abierto de lado)
    ///     contase como TIERRA MACIZA para la física aunque se viese vacío.
    ///  Con contornos exactos, lo que ves es lo que pisas.
    ///
    ///  Cómo funciona, en corto:
    ///   1) Cada píxel es sólido o aire (<see cref="DestructibleTerrain.IsSolidPixel"/>).
    ///   2) Miramos cada cuadradito de 2×2 píxeles. Según cuáles sean sólidos
    ///      (16 casos), el borde pasa por el medio de ciertos lados del
    ///      cuadradito → trozos de línea con dirección (sólido a la izquierda).
    ///   3) Encadenamos los trozos: cada punto tiene exactamente un trozo que
    ///      sale y otro que entra → salen bucles cerrados.
    ///   4) Simplificamos cada bucle (Ramer–Douglas–Peucker) para que no tenga
    ///      miles de vértices, sin desviarnos más de ~1 píxel del dibujo.
    ///
    ///  Coste: recorre el mapa entero (~2 M de celdas en un mapa de 2048×1024).
    ///  Son unos milisegundos; solo se hace al generar el mapa y tras cada
    ///  explosión. Reutiliza buffers para no generar basura.
    /// </summary>
    public static class PixelContours
    {
        private static byte[] solid;
        private static int[] next;
        private static readonly List<int> starts = new();
        private static readonly List<Vector2> loopPts = new();

        /// <summary>
        ///  Contornos en UNIDADES LOCALES del terreno (píxel / ppu, origen en
        ///  la esquina inferior izquierda). Cada array viene CERRADO (el último
        ///  punto repite el primero), listo para un EdgeCollider2D.
        /// </summary>
        /// <param name="simplifyPx">Desviación máxima permitida al simplificar, en píxeles.</param>
        /// <param name="minLoopPoints">Bucles con menos puntos (motas sueltas de 1-3 px) se descartan.</param>
        public static List<Vector2[]> Build(Color32[] pixels, int w, int h, float ppu,
                                            float simplifyPx, int minLoopPoints)
            => Build(pixels, w, h, ppu, simplifyPx, minLoopPoints, null);

        // De qué imagen es la rejilla guardada (si cambia, se rehace entera).
        private static Color32[] gridOf;
        private static int gridW, gridH;

        /// <param name="changed">Zona (en píxeles) que ha cambiado desde la última
        /// llamada con la MISMA imagen. null = recalcular toda la rejilla.
        /// (0.19) La rejilla sólido/aire se guarda entre explosiones y solo se
        /// actualiza el trozo del cráter: antes se rehacían 2 millones de píxeles.</param>
        public static List<Vector2[]> Build(Color32[] pixels, int w, int h, float ppu,
                                            float simplifyPx, int minLoopPoints, RectInt? changed)
        {
            var result = new List<Vector2[]>();
            if (pixels == null || w <= 0 || h <= 0) return result;

            // ---- 1) Rejilla sólido/aire CON BORDE ----
            // La rejilla mide (w+2)×(h+2): un marco de aire alrededor. Así
            // leemos vecinos sin comprobar límites (lo que antes era una
            // función por esquina, ~8 M de llamadas por explosión).
            // De paso clasificamos cada fila: toda aire / toda sólida / mixta.
            int W = w + 2, H = h + 2;
            int n = W * H;
            bool full = changed == null || gridOf != pixels || gridW != w || gridH != h || solid == null || solid.Length < n;
            if (solid == null || solid.Length < n) solid = new byte[n];
            if (rowKind == null || rowKind.Length < H) rowKind = new byte[H];
            int y0 = 0, y1 = h - 1, x0 = 0, x1 = w - 1;
            if (full)
            {
                System.Array.Clear(solid, 0, W);                      // fila de borde inferior
                System.Array.Clear(solid, (H - 1) * W, W);            // fila de borde superior
                rowKind[0] = rowKind[H - 1] = RowEmpty;
            }
            else
            {
                var c = changed.Value;
                x0 = Mathf.Clamp(c.xMin, 0, w - 1); x1 = Mathf.Clamp(c.xMax, 0, w - 1);
                y0 = Mathf.Clamp(c.yMin, 0, h - 1); y1 = Mathf.Clamp(c.yMax, 0, h - 1);
            }
            for (int y = y0; y <= y1; y++)
            {
                int dst = (y + 1) * W, src = y * w;
                solid[dst] = 0;
                solid[dst + W - 1] = 0;
                for (int x = x0; x <= x1; x++)
                {
                    var c = pixels[src + x];
                    solid[dst + 1 + x] = DestructibleTerrain.IsSolidPixel(c) ? (byte)1 : (byte)0;   // 0.50: lava y arenas movedizas no tienen colisión
                }
                int count = 0;
                for (int x = 1; x <= w; x++) count += solid[dst + x];
                rowKind[y + 1] = count == 0 ? RowEmpty : count == w ? RowFull : RowMixed;
            }
            gridOf = pixels; gridW = w; gridH = h;

            // ---- 2) Trozos de borde dirigidos ----
            // Las esquinas de cada celda son CENTROS de píxel. Las celdas van de
            // -1 a w-1 / h-1 para cerrar también contra el borde de la imagen
            // (fuera de la imagen = aire).
            int hCount = (w + 1) * (h + 2);          // aristas horizontales
            int vCount = (w + 2) * (h + 1);          // aristas verticales
            int total = hCount + vCount;
            if (next == null || next.Length < total)
            {
                next = new int[total];
                for (int i = 0; i < total; i++) next[i] = -1;
            }
            starts.Clear();

            // jp = fila de esquinas (en la rejilla con borde) de abajo de la celda.
            for (int jp = 0; jp < H - 1; jp++)
            {
                byte kLow = rowKind[jp], kHigh = rowKind[jp + 1];
                // Dos filas de cielo puro → ninguna celda tiene borde. Fuera.
                if (kLow == RowEmpty && kHigh == RowEmpty) continue;
                // Dos filas de tierra maciza → solo hay borde en los extremos
                // (contra el marco de aire): miramos solo la primera y la última celda.
                bool onlyEnds = kLow == RowFull && kHigh == RowFull;

                int rowLow = jp * W, rowHigh = (jp + 1) * W;
                for (int ip = 0; ip < W - 1; ip++)
                {
                    if (onlyEnds && ip > 0 && ip < W - 2) { ip = W - 3; continue; }

                    // SALTO RÁPIDO: si 9 esquinas seguidas de las dos filas son
                    // iguales (todo tierra o todo aire), las 8 celdas no tienen
                    // borde. Se comparan de 8 en 8 bytes de una vez.
                    if (ip + 9 < W)
                    {
                        ulong lo = System.BitConverter.ToUInt64(solid, rowLow + ip);
                        if (lo == System.BitConverter.ToUInt64(solid, rowHigh + ip) && (lo == 0UL || lo == AllOnes) &&
                            solid[rowLow + ip + 8] == solid[rowLow + ip] && solid[rowHigh + ip + 8] == solid[rowLow + ip])
                        {
                            ip += 7;
                            continue;
                        }
                    }

                    int bl = solid[rowLow + ip], br = solid[rowLow + ip + 1];
                    int tl = solid[rowHigh + ip], tr = solid[rowHigh + ip + 1];
                    int c = bl | (br << 1) | (tr << 2) | (tl << 3);
                    if (c == 0 || c == 15) continue;

                    int i = ip - 1, j = jp - 1;                        // coordenadas de píxel de la esquina inf-izq
                    int B = (j + 1) * (w + 1) + (i + 1);              // arista inferior
                    int T = (j + 2) * (w + 1) + (i + 1);              // arista superior
                    int L = hCount + (j + 1) * (w + 2) + (i + 1);     // arista izquierda
                    int R = hCount + (j + 1) * (w + 2) + (i + 2);     // arista derecha

                    // Dirección: el sólido queda SIEMPRE a la izquierda del avance.
                    switch (c)
                    {
                        case 1:  Link(B, L); break;
                        case 2:  Link(R, B); break;
                        case 3:  Link(R, L); break;
                        case 4:  Link(T, R); break;
                        case 5:  Link(B, L); Link(T, R); break;   // silla: dos esquinas sueltas
                        case 6:  Link(T, B); break;
                        case 7:  Link(T, L); break;
                        case 8:  Link(L, T); break;
                        case 9:  Link(B, T); break;
                        case 10: Link(R, B); Link(L, T); break;   // silla
                        case 11: Link(R, T); break;
                        case 12: Link(L, R); break;
                        case 13: Link(B, R); break;
                        case 14: Link(L, B); break;
                    }
                }
            }

            // ---- 3) Encadenar en bucles ----
            float eps = Mathf.Max(0.01f, simplifyPx);
            foreach (int start in starts)
            {
                if (next[start] < 0) continue;          // ya recorrido
                loopPts.Clear();
                int cur = start;
                int guard = total;
                while (cur >= 0 && guard-- > 0)
                {
                    loopPts.Add(Position(cur, w, hCount));
                    int nx = next[cur];
                    next[cur] = -1;                      // visitado (y de paso, buffer limpio)
                    cur = nx;
                    if (cur == start) break;
                }
                if (loopPts.Count < minLoopPoints) continue;

                // ---- 4) Simplificar y pasar a unidades ----
                var simplified = SimplifyClosed(loopPts, eps);
                if (simplified.Count < 3) continue;
                var arr = new Vector2[simplified.Count + 1];
                for (int k = 0; k < simplified.Count; k++) arr[k] = simplified[k] / ppu;
                arr[simplified.Count] = arr[0];         // cerrado
                result.Add(arr);
            }
            return result;
        }

        // ============================================================
        //  0.83 — CONTORNOS POR TROZOS (para que una explosión sea barata)
        // ============================================================
        //  Antes, cada explosión rehacía los bordes de TODO el mapa (~30 ms en
        //  uno de 3584×1024, y dos veces: agujero + escombro). Ahora el mapa se
        //  parte en trozos de ChunkCells×ChunkCells celdas y cada trozo tiene
        //  sus propios bordes. Como el collider son LÍNEAS (EdgeCollider2D, sin
        //  "dentro"), cortarlas en el límite de un trozo no cambia nada para la
        //  física: la línea de un trozo acaba justo en el punto donde empieza la
        //  del vecino. Una explosión solo rehace los 1-4 trozos que toca.

        /// <summary>Lado de un trozo, en celdas (≈ píxeles).</summary>
        public const int ChunkCells = 256;

        /// <summary>Trozos a lo ancho / alto para una imagen de w×h (las celdas son w+1 × h+1).</summary>
        public static int ChunkCols(int w) => (w + 1 + ChunkCells - 1) / ChunkCells;
        public static int ChunkRows(int h) => (h + 1 + ChunkCells - 1) / ChunkCells;

        private static byte[] incoming;
        private static readonly List<int> targets = new();

        /// <summary>
        ///  Actualiza la rejilla sólido/aire guardada (toda, o solo la zona
        ///  <paramref name="changed"/> en píxeles). Devuelve false si ha tenido
        ///  que rehacerla ENTERA (entonces hay que rehacer todos los trozos).
        /// </summary>
        public static bool UpdateGrid(Color32[] pixels, int w, int h, RectInt? changed)
        {
            int W = w + 2, H = h + 2, n = W * H;
            bool full = changed == null || gridOf != pixels || gridW != w || gridH != h || solid == null || solid.Length < n;
            if (solid == null || solid.Length < n) solid = new byte[n];
            if (rowKind == null || rowKind.Length < H) rowKind = new byte[H];
            int y0 = 0, y1 = h - 1, x0 = 0, x1 = w - 1;
            if (full)
            {
                System.Array.Clear(solid, 0, W);
                System.Array.Clear(solid, (H - 1) * W, W);
                rowKind[0] = rowKind[H - 1] = RowEmpty;
            }
            else
            {
                var c = changed.Value;
                x0 = Mathf.Clamp(c.xMin, 0, w - 1); x1 = Mathf.Clamp(c.xMax, 0, w - 1);
                y0 = Mathf.Clamp(c.yMin, 0, h - 1); y1 = Mathf.Clamp(c.yMax, 0, h - 1);
            }
            for (int y = y0; y <= y1; y++)
            {
                int dst = (y + 1) * W, src = y * w;
                solid[dst] = 0;
                solid[dst + W - 1] = 0;
                for (int x = x0; x <= x1; x++)
                    solid[dst + 1 + x] = DestructibleTerrain.IsSolidPixel(pixels[src + x]) ? (byte)1 : (byte)0;
                int count = 0;
                for (int x = 1; x <= w; x++) count += solid[dst + x];
                rowKind[y + 1] = count == 0 ? RowEmpty : count == w ? RowFull : RowMixed;
            }
            gridOf = pixels; gridW = w; gridH = h;
            return !full;
        }

        /// <summary>
        ///  Bordes de UN trozo (cx, cy), en unidades locales del terreno. Las
        ///  líneas que salen del trozo quedan ABIERTAS (acaban en su límite);
        ///  las que se cierran dentro, cerradas (último punto = primero).
        ///  Requiere <see cref="UpdateGrid"/> antes.
        /// </summary>
        public static void BuildChunk(int w, int h, float ppu, float simplifyPx, int minLoopPoints,
                                      int cx, int cy, List<Vector2[]> result, List<Vector4> adjacent)
        {
            result.Clear();
            adjacent.Clear();
            if (solid == null || w <= 0 || h <= 0) return;
            int W = w + 2, H = h + 2;
            int hCount = (w + 1) * (h + 2);
            int vCount = (w + 2) * (h + 1);
            int total = hCount + vCount;
            if (next == null || next.Length < total)
            {
                next = new int[total];
                for (int i = 0; i < total; i++) next[i] = -1;
            }
            if (incoming == null || incoming.Length < total) incoming = new byte[total];
            starts.Clear();
            targets.Clear();

            int ip0 = cx * ChunkCells, ip1 = Mathf.Min(ip0 + ChunkCells, W - 1);   // celdas [ip0, ip1)
            int jp0 = cy * ChunkCells, jp1 = Mathf.Min(jp0 + ChunkCells, H - 1);

            for (int jp = jp0; jp < jp1; jp++)
            {
                byte kLow = rowKind[jp], kHigh = rowKind[jp + 1];
                if (kLow == RowEmpty && kHigh == RowEmpty) continue;
                bool onlyEnds = kLow == RowFull && kHigh == RowFull;   // tierra maciza: borde solo contra el marco
                int rowLow = jp * W, rowHigh = (jp + 1) * W;
                for (int ip = ip0; ip < ip1; ip++)
                {
                    if (onlyEnds && ip > 0 && ip < W - 2) { if (W - 2 >= ip1) break; ip = W - 3; continue; }
                    if (ip + 9 < W && ip + 8 < ip1)
                    {
                        ulong lo = System.BitConverter.ToUInt64(solid, rowLow + ip);
                        if (lo == System.BitConverter.ToUInt64(solid, rowHigh + ip) && (lo == 0UL || lo == AllOnes) &&
                            solid[rowLow + ip + 8] == solid[rowLow + ip] && solid[rowHigh + ip + 8] == solid[rowLow + ip])
                        {
                            ip += 7;
                            continue;
                        }
                    }
                    int bl = solid[rowLow + ip], br = solid[rowLow + ip + 1];
                    int tl = solid[rowHigh + ip], tr = solid[rowHigh + ip + 1];
                    int c = bl | (br << 1) | (tr << 2) | (tl << 3);
                    if (c == 0 || c == 15) continue;
                    int i = ip - 1, j = jp - 1;
                    int B = (j + 1) * (w + 1) + (i + 1);
                    int T = (j + 2) * (w + 1) + (i + 1);
                    int L = hCount + (j + 1) * (w + 2) + (i + 1);
                    int R = hCount + (j + 1) * (w + 2) + (i + 2);
                    switch (c)
                    {
                        case 1:  LinkC(B, L); break;
                        case 2:  LinkC(R, B); break;
                        case 3:  LinkC(R, L); break;
                        case 4:  LinkC(T, R); break;
                        case 5:  LinkC(B, L); LinkC(T, R); break;
                        case 6:  LinkC(T, B); break;
                        case 7:  LinkC(T, L); break;
                        case 8:  LinkC(L, T); break;
                        case 9:  LinkC(B, T); break;
                        case 10: LinkC(R, B); LinkC(L, T); break;
                        case 11: LinkC(R, T); break;
                        case 12: LinkC(L, R); break;
                        case 13: LinkC(B, R); break;
                        case 14: LinkC(L, B); break;
                    }
                }
            }

            float eps = Mathf.Max(0.01f, simplifyPx);
            int guardMax = starts.Count + 2;

            // a) Líneas ABIERTAS: empiezan en una arista a la que no llega nada
            //    desde este trozo (viene del vecino) y acaban en una que no sigue.
            foreach (int s in starts)
            {
                if (next[s] < 0 || incoming[s] != 0) continue;
                loopPts.Clear();
                int cur = s, guard = guardMax, last = s;
                while (cur >= 0 && guard-- > 0)
                {
                    loopPts.Add(Position(cur, w, hCount));
                    last = cur;
                    int nx = next[cur];
                    next[cur] = -1;
                    cur = nx;
                }
                if (loopPts.Count < 2) continue;
                var simplified = SimplifyOpen(loopPts, eps);
                var arr = new Vector2[simplified.Count];
                for (int k = 0; k < simplified.Count; k++) arr[k] = simplified[k] / ppu;
                result.Add(arr);
                // Puntos "fantasma" del trozo vecino: Box2D los usa para que la
                // junta entre dos líneas no sea un escalón donde se engancha la rata.
                int prev = NeighbourLink(s, true, w, hCount, ip0, ip1, jp0, jp1);
                int nextE = NeighbourLink(last, false, w, hCount, ip0, ip1, jp0, jp1);
                Vector2 a = prev >= 0 ? Position(prev, w, hCount) / ppu : new Vector2(float.NaN, float.NaN);
                Vector2 b = nextE >= 0 ? Position(nextE, w, hCount) / ppu : new Vector2(float.NaN, float.NaN);
                adjacent.Add(new Vector4(a.x, a.y, b.x, b.y));
            }

            // b) Bucles CERRADOS enteros dentro del trozo (islas, cuevas pequeñas…).
            foreach (int s in starts)
            {
                if (next[s] < 0) continue;
                loopPts.Clear();
                int cur = s, guard = guardMax;
                while (cur >= 0 && guard-- > 0)
                {
                    loopPts.Add(Position(cur, w, hCount));
                    int nx = next[cur];
                    next[cur] = -1;
                    cur = nx;
                    if (cur == s) break;
                }
                if (loopPts.Count < minLoopPoints) continue;
                var simplified = SimplifyClosed(loopPts, eps);
                if (simplified.Count < 3) continue;
                var arr = new Vector2[simplified.Count + 1];
                for (int k = 0; k < simplified.Count; k++) arr[k] = simplified[k] / ppu;
                arr[simplified.Count] = arr[0];
                result.Add(arr);
                // Bucle cerrado: la junta del primer/último punto también lleva vecinos.
                Vector2 a = arr[arr.Length - 2], b = arr[1];
                adjacent.Add(new Vector4(a.x, a.y, b.x, b.y));
            }

            // Buffers limpios para el siguiente trozo.
            foreach (int s in starts) next[s] = -1;
            foreach (int t in targets) incoming[t] = 0;
        }

        /// <summary>
        ///  Arista que va ANTES (<paramref name="before"/>) o DESPUÉS de
        ///  <paramref name="edge"/> según la celda del trozo VECINO (la que está
        ///  al otro lado de la arista, fuera de [ip0, ip1) × [jp0, jp1)). -1 si no hay.
        /// </summary>
        private static int NeighbourLink(int edge, bool before, int w, int hCount, int ip0, int ip1, int jp0, int jp1)
        {
            int ca, ra, cb, rb;   // las dos celdas que comparten la arista
            if (edge < hCount) { int r = edge / (w + 1), c = edge % (w + 1); ca = c; ra = r; cb = c; rb = r - 1; }
            else { int k = edge - hCount, r = k / (w + 2), c = k % (w + 2); ca = c; ra = r; cb = c - 1; rb = r; }
            bool aIn = ca >= ip0 && ca < ip1 && ra >= jp0 && ra < jp1;
            int ip = aIn ? cb : ca, jp = aIn ? rb : ra;
            int W = w + 2, H = gridH + 2;
            if (ip < 0 || jp < 0 || ip > W - 2 || jp > H - 2) return -1;
            int bl = solid[jp * W + ip], br = solid[jp * W + ip + 1];
            int tl = solid[(jp + 1) * W + ip], tr = solid[(jp + 1) * W + ip + 1];
            int cs = bl | (br << 1) | (tr << 2) | (tl << 3);
            int i = ip - 1, j = jp - 1;
            int B = (j + 1) * (w + 1) + (i + 1), T = (j + 2) * (w + 1) + (i + 1);
            int L = hCount + (j + 1) * (w + 2) + (i + 1), R = hCount + (j + 1) * (w + 2) + (i + 2);
            int f0 = -1, t0 = -1, f1 = -1, t1 = -1;
            switch (cs)
            {
                case 1:  f0 = B; t0 = L; break;
                case 2:  f0 = R; t0 = B; break;
                case 3:  f0 = R; t0 = L; break;
                case 4:  f0 = T; t0 = R; break;
                case 5:  f0 = B; t0 = L; f1 = T; t1 = R; break;
                case 6:  f0 = T; t0 = B; break;
                case 7:  f0 = T; t0 = L; break;
                case 8:  f0 = L; t0 = T; break;
                case 9:  f0 = B; t0 = T; break;
                case 10: f0 = R; t0 = B; f1 = L; t1 = T; break;
                case 11: f0 = R; t0 = T; break;
                case 12: f0 = L; t0 = R; break;
                case 13: f0 = B; t0 = R; break;
                case 14: f0 = L; t0 = B; break;
            }
            if (before) return t0 == edge ? f0 : t1 == edge ? f1 : -1;
            return f0 == edge ? t0 : f1 == edge ? t1 : -1;
        }

        private static void LinkC(int from, int to)
        {
            next[from] = to;
            starts.Add(from);
            incoming[to] = 1;
            targets.Add(to);
        }

        /// <summary>RDP de una línea abierta: se conservan siempre los dos extremos (empalman con el trozo vecino).</summary>
        private static List<Vector2> SimplifyOpen(List<Vector2> pts, float eps)
        {
            int count = pts.Count;
            var keep = new bool[count];
            keep[0] = keep[count - 1] = true;
            Rdp(pts, 0, count - 1, eps, keep);
            var outList = new List<Vector2>(32);
            for (int i = 0; i < count; i++) if (keep[i]) outList.Add(pts[i]);
            return outList;
        }

        private const byte RowEmpty = 0, RowFull = 2, RowMixed = 1;
        private const ulong AllOnes = 0x0101010101010101UL;
        private static byte[] rowKind;

        private static void Link(int from, int to)
        {
            next[from] = to;
            starts.Add(from);
        }

        /// <summary>Punto medio de una arista, en coordenadas de PÍXEL (0,0 = esquina inf-izq de la imagen).</summary>
        private static Vector2 Position(int id, int w, int hCount)
        {
            if (id < hCount)
            {
                int hj = id / (w + 1), hi = id % (w + 1);
                // Entre los centros de los píxeles (i,j) e (i+1,j) → (i+1, j+0.5)
                return new Vector2(hi, hj - 0.5f);
            }
            int k = id - hCount;
            int vj = k / (w + 2), vi = k % (w + 2);
            // Entre los centros (i,j) e (i,j+1) → (i+0.5, j+1)
            return new Vector2(vi - 0.5f, vj);
        }

        // ============================================================
        //  Simplificación (Ramer–Douglas–Peucker) para bucles cerrados
        // ============================================================
        private static List<Vector2> SimplifyClosed(List<Vector2> pts, float eps)
        {
            int count = pts.Count;
            // Partimos el bucle en dos por el punto más lejano al primero y
            // simplificamos cada mitad como una línea abierta.
            int far = 0;
            float best = -1f;
            for (int i = 1; i < count; i++)
            {
                float d = (pts[i] - pts[0]).sqrMagnitude;
                if (d > best) { best = d; far = i; }
            }
            var keep = new bool[count];
            keep[0] = keep[far] = true;
            Rdp(pts, 0, far, eps, keep);
            RdpWrap(pts, far, count, eps, keep);

            var outList = new List<Vector2>(64);
            for (int i = 0; i < count; i++) if (keep[i]) outList.Add(pts[i]);
            return outList;
        }

        private static readonly Stack<(int a, int b)> rdpStack = new();

        private static void Rdp(List<Vector2> p, int first, int last, float eps, bool[] keep)
        {
            rdpStack.Clear();
            rdpStack.Push((first, last));
            while (rdpStack.Count > 0)
            {
                var (a, b) = rdpStack.Pop();
                if (b - a < 2) continue;
                float maxD = 0f; int idx = -1;
                for (int i = a + 1; i < b; i++)
                {
                    float d = SegDist(p[i], p[a], p[b]);
                    if (d > maxD) { maxD = d; idx = i; }
                }
                if (idx >= 0 && maxD > eps)
                {
                    keep[idx] = true;
                    rdpStack.Push((a, idx));
                    rdpStack.Push((idx, b));
                }
            }
        }

        /// <summary>Segunda mitad del bucle: de 'far' hasta el final y vuelta al índice 0.</summary>
        private static void RdpWrap(List<Vector2> p, int far, int count, float eps, bool[] keep)
        {
            // Copiamos la mitad a una lista temporal [far .. count-1, 0] y mapeamos índices.
            var tmp = new List<Vector2>(count - far + 1);
            for (int i = far; i < count; i++) tmp.Add(p[i]);
            tmp.Add(p[0]);
            var k2 = new bool[tmp.Count];
            Rdp(tmp, 0, tmp.Count - 1, eps, k2);
            for (int i = 1; i < tmp.Count - 1; i++) if (k2[i]) keep[far + i] = true;
        }

        private static float SegDist(Vector2 pt, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-6f) return (pt - a).magnitude;
            float t = Mathf.Clamp01(Vector2.Dot(pt - a, ab) / len2);
            return (pt - (a + ab * t)).magnitude;
        }
    }
}
