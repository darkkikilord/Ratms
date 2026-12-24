using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  GENERADOR PROCEDURAL de terreno estilo Worms — versión 0.8, Sesión 2
    ///  (Tanda 1: Perlin + colinas + cuevas + hierba con outline + grano).
    ///
    ///  Qué hace, en plata:
    ///   1) Para CADA columna x, calcula una altura del suelo sumando varias
    ///      octavas de ruido Perlin 1D (una gorda = colinas, una media =
    ///      ondulación, una fina = rugosidad). Resultado: un perfil ondulado
    ///      orgánico, nada matemático (adiós senos).
    ///   2) Para CADA píxel, decide si es AIRE (por encima del suelo) o SÓLIDO
    ///      (por debajo).
    ///   3) Los píxeles sólidos se pintan así:
    ///        · Top 2–3 px → color de outline (el borde amarillo chillón típico
    ///          de Worms que hace que la silueta del mapa se lea de lejos).
    ///        · Siguientes N px → hierba.
    ///        · Resto → tierra con GRANO (mezcla dos tonos con otro Perlin 2D
    ///          + speckle por píxel → no se ve una mancha marrón plana).
    ///   4) Cuevas orgánicas con Perlin 2D: si el ruido en (x,y) supera un
    ///      umbral, ese píxel pasa a aire. Solo se carvean cuevas a cierta
    ///      profundidad para no comerse la hierba.
    ///   5) Al final, llama a <see cref="DestructibleTerrain.ApplyPixels"/>
    ///      con el array entero de un golpe.
    ///
    ///  Uso:
    ///   · Añade este componente al MISMO GameObject que <see cref="DestructibleTerrain"/>.
    ///   · Marca <see cref="generateOnStart"/> si quieres que haga un mapa al empezar.
    ///   · Desde código o menú contextual ("Regenerar") puedes lanzar otro mapa.
    ///
    ///  Semilla:
    ///   · Si <see cref="randomSeedEachGenerate"/> está ON, cada Generate() usa
    ///     un seed distinto → mapa diferente. Si está OFF, siempre sale el
    ///     mismo mapa (útil para depurar).
    ///
    ///  Siguiente paso (Tanda 2): biomas como ScriptableObject, puntos de
    ///  spawn seguros detectados automáticamente, y decoración opcional
    ///  (piedritas / matas de hierba).
    /// </summary>
    [RequireComponent(typeof(DestructibleTerrain))]
    public class TerrainGenerator : MonoBehaviour
    {
        // ============================================================
        //  TAMAÑO
        // ============================================================
        [Header("Tamaño del mapa (píxeles)")]
        [Tooltip("Ancho en píxeles. Con PPU=32 del DestructibleTerrain → 2048 px = 64 unidades de mundo.")]
        [SerializeField] private int width = 2048;

        [Tooltip("Alto en píxeles. Con PPU=32 → 1024 px = 32 unidades de mundo.")]
        [SerializeField] private int height = 1024;

        // ============================================================
        //  SEMILLA
        // ============================================================
        [Header("Semilla")]
        [Tooltip("Semilla para el ruido. Mismo valor = mismo mapa exacto.")]
        [SerializeField] private int seed = 0;

        [Tooltip("Si ON, cada llamada a Generate() elige un seed aleatorio y sale un mapa nuevo.")]
        [SerializeField] private bool randomSeedEachGenerate = true;

        // ============================================================
        //  HIERBA
        // ============================================================
        [Header("Hierba")]
        [SerializeField] private Color32 grassColor = new Color32(75, 150, 65, 255);

        [Tooltip("Grosor (px) de la banda de hierba bajo la superficie.")]
        [SerializeField] private int grassBandPx = 20;

        [Tooltip("Color del contorno brillante en el borde superior — el amarillo chillón típico de Worms.")]
        [SerializeField] private Color32 grassOutlineColor = new Color32(200, 230, 90, 255);

        [Tooltip("Grosor (px) del contorno brillante. 2–3 es suficiente para que se vea de lejos.")]
        [SerializeField] private int grassOutlinePx = 3;

        // ============================================================
        //  TIERRA (con grano)
        // ============================================================
        [Header("Tierra (con grano)")]
        [SerializeField] private Color32 dirtColor = new Color32(135, 90, 55, 255);
        [SerializeField] private Color32 dirtColorMid = new Color32(110, 72, 42, 255);
        [SerializeField] private Color32 dirtColorDark = new Color32(85, 55, 30, 255);

        // ============================================================
        //  ARRANQUE
        // ============================================================
        [Header("Arranque")]
        [Tooltip("Si ON, genera un mapa en Start. En multijugador querremos OFF y que lo lance el host (Sesión 3).")]
        [SerializeField] private bool generateOnStart = true;

        // ============================================================
        //  INTERNO
        // ============================================================
        private DestructibleTerrain terrain;

        // Cacheamos la línea de altura (altura del suelo px por cada columna x)
        // del último mapa generado. La usa GetSurfaceWorldPos para que los
        // spawns se peguen a la superficie actual del mapa.
        private int[] lastHeightLine;
        public bool HasHeightLine => lastHeightLine != null;
        /// <summary>Acceso de solo lectura a la línea de altura (px por columna).
        /// Lo usa TerrainCaveBackdrop para dibujar un fondo oscuro con la forma
        /// exacta del terreno (no un rectángulo).</summary>
        public int[] GetHeightLine() => lastHeightLine;

        // Línea bajo la cual el hueco se ve como "tierra de fondo" (cuevas y
        // túneles). En el estilo Worms NO es la línea de altura: bajo un
        // saliente o una isla flotante debe verse el cielo, no tierra.
        private int[] lastBackdropLine;
        /// <summary>Línea (px por columna) para el fondo oscuro de cuevas. Si es
        /// null, usa <see cref="GetHeightLine"/>.</summary>
        public int[] GetBackdropLine() => lastBackdropLine ?? lastHeightLine;
        public int TextureWidth => width;

        /// <summary>
        ///  Ancho del mapa de ESTA partida (píxeles; 0 = el del Inspector).
        ///  Con muchas ratas el mapa crece (<see cref="Ratms.Networking.MatchRules.MapWidthFor"/>).
        ///  Lo fija <see cref="BiomeSyncer"/> en TODOS los PCs antes de regenerar:
        ///  si un PC usara otro ancho, la misma semilla daría otro mapa.
        /// </summary>
        public static int MatchWidth;

        /// <summary>
        ///  0.32: FORMA del mapa de esta partida (regla "Mapa"). Como el ancho, la
        ///  pone <see cref="BiomeSyncer"/> en todos los PCs antes de generar.
        /// </summary>
        public static MapShape MatchShape = MapShape.Normal;
        private int inspectorWidth;
        public int TextureHeight => height;
        public float PixelsPerUnit => terrain != null ? terrain.PixelsPerUnit : 32f;

        // Cimas de las islas flotantes generadas (posiciones LOCAL en píxeles).
        // Se rellena en cada Generate. Lo usa GameSceneSpawnManager para
        // poder spawnear ratas encima de las islas.
        private readonly System.Collections.Generic.List<Vector2Int> lastIslandTops = new();
        /// <summary>Posiciones (en píxeles del terreno) de las CIMAS de las islas
        /// flotantes del último Generate. Para convertir a mundo:
        /// worldPos = terrain.transform.position + (px + 0.5, py + 0.5) / PPU.</summary>
        public System.Collections.Generic.IReadOnlyList<Vector2Int> GetFloatingIslandTops() => lastIslandTops;

        // Todos los píxeles VÁLIDOS para spawn: aire con tierra sólida debajo,
        // espacio libre suficiente para una rata. Incluye suelo, cuevas e islas.
        private readonly System.Collections.Generic.List<Vector2Int> validSpawnPixels = new();
        /// <summary>Devuelve todos los píxeles donde una rata puede estar de pie
        /// sin caerse ni quedar clipeada. Incluye superficie del suelo principal,
        /// suelo de cuevas navegables y cimas de islas flotantes.</summary>
        public System.Collections.Generic.IReadOnlyList<Vector2Int> GetValidSpawnPixels() => validSpawnPixels;

        /// <summary>Elige un píxel de spawn ALEATORIO del pool. Devuelve WORLD position
        /// listo para spawnear una rata.</summary>
        public Vector3? GetRandomValidSpawnWorld() => GetRandomValidSpawnWorld(null, 0f);

        /// <summary>
        ///  Como <see cref="GetRandomValidSpawnWorld()"/> pero LEJOS de otras
        ///  posiciones (las ratas ya colocadas). Prueba varios puntos al azar y
        ///  se queda con el primero que esté a ≥ <paramref name="minDistance"/>
        ///  de todos; si ninguno lo cumple, con el más alejado. Así dos ratas
        ///  no aparecen una pegada a la otra.
        /// </summary>
        public Vector3? GetRandomValidSpawnWorld(System.Collections.Generic.IList<Vector3> avoid, float minDistance)
            => GetRandomValidSpawnWorld(avoid, minDistance, 0f, 1f);

        /// <summary>0.25: como el anterior pero solo entre las fracciones de ancho [fromFrac, toFrac] (modo Fuertes).</summary>
        public Vector3? GetRandomValidSpawnWorld(System.Collections.Generic.IList<Vector3> avoid, float minDistance, float fromFrac, float toFrac)
        {
            if (validSpawnPixels.Count == 0 || terrain == null) return null;
            float ppu = terrain.PixelsPerUnit;
            Vector3 tPos = terrain.transform.position;
            Vector3 ToWorld(Vector2Int p) => new Vector3(tPos.x + (p.x + 0.5f) / ppu, tPos.y + (p.y + 0.5f) / ppu, tPos.z);
            if (fromFrac > 0f || toFrac < 1f)
            {
                var pool = validSpawnPixels.FindAll(p => p.x >= width * fromFrac && p.x <= width * toFrac);
                if (pool.Count > 0)
                {
                    Vector3 bestP = default; float bestD = -1f;
                    for (int i = 0; i < 40; i++)
                    {
                        Vector3 c = ToWorld(pool[Random.Range(0, pool.Count)]);
                        float d = float.MaxValue;
                        if (avoid != null) foreach (var a in avoid) d = Mathf.Min(d, Vector2.Distance(c, a));
                        if (d >= minDistance) return c;
                        if (d > bestD) { bestD = d; bestP = c; }
                    }
                    return bestP;
                }
            }

            if (avoid == null || avoid.Count == 0)
                return ToWorld(validSpawnPixels[Random.Range(0, validSpawnPixels.Count)]);

            Vector3 best = default;
            float bestDist = -1f;
            for (int i = 0; i < 40; i++)
            {
                Vector3 c = ToWorld(validSpawnPixels[Random.Range(0, validSpawnPixels.Count)]);
                float d = float.MaxValue;
                foreach (var a in avoid) d = Mathf.Min(d, Vector2.Distance(c, a));
                if (d >= minDistance) return c;
                if (d > bestDist) { bestDist = d; best = c; }
            }
            return best;
        }

        private void Awake()
        {
            terrain = GetComponent<DestructibleTerrain>();
            // Que el DestructibleTerrain no construya el terreno de senos
            // por su cuenta — nosotros le damos uno mucho mejor.
            terrain.SuppressTestTerrain();
        }

        private void Start()
        {
            // Auto-instalar TerrainCaveBackdrop si no existe en la escena.
            // Así las cuevas se ven oscuras (no muestran el sky) sin que el
            // usuario tenga que añadir el componente a mano.
            if (Object.FindFirstObjectByType<TerrainCaveBackdrop>() == null)
            {
                gameObject.AddComponent<TerrainCaveBackdrop>();
                Debug.Log("[TerrainGenerator] Auto-añadido TerrainCaveBackdrop al terreno.");
            }

            if (generateOnStart)
                Generate();
        }

        /// <summary>
        ///  Evita que Start() dispare Generate() por su cuenta. Lo usa
        ///  <see cref="Ratms.Networking.NetworkDestructibleTerrain"/> en Awake
        ///  para tomar el control: en multijugador el seed lo decide el host
        ///  y lo manda por red, así que no queremos que el cliente genere
        ///  un mapa random local antes de recibirlo.
        /// </summary>
        public void SuppressGenerateOnStart()
        {
            generateOnStart = false;
        }

        // ============================================================
        //  API PÚBLICA
        // ============================================================

        /// <summary>
        ///  Genera un mapa nuevo. Elige seed aleatorio si el toggle lo pide.
        ///  Expuesto en el menú contextual del Inspector para probar sin Play.
        /// </summary>
        [ContextMenu("Regenerar mapa")]
        public void Generate()
        {
            if (randomSeedEachGenerate)
                seed = Random.Range(int.MinValue, int.MaxValue);
            GenerateWithSeed(seed);
        }

        /// <summary>
        ///  Genera un mapa con una semilla concreta. En multijugador, el host
        ///  elegirá la semilla y la mandará por red → todos generan el mismo mapa.
        /// </summary>
        /// <summary>
        ///  Vuelve a generar EL MISMO mapa (misma semilla), p. ej. para repintarlo
        ///  con los colores de otro bioma. Si aún no se ha generado ninguno no hace
        ///  nada: ya lo generará quien tenga la semilla buena (la red).
        ///  ⚠ No usar <see cref="Generate"/> para esto: elige semilla AL AZAR y en
        ///  multijugador cada PC acabaría con un mapa distinto.
        /// </summary>
        public void RegenerateSameSeed()
        {
            if (!HasHeightLine) return;
            GenerateWithSeed(seed);
        }

        public void GenerateWithSeed(int newSeed)
        {
            seed = newSeed;
            if (terrain == null) terrain = GetComponent<DestructibleTerrain>();
            if (inspectorWidth == 0) inspectorWidth = width;
            width = MatchWidth > 0 ? MatchWidth : inspectorWidth;

            Debug.Log($"[TerrainGenerator] Generate seed={seed}, {width}x{height}, forma {MatchShape}");

            // Si hay un BiomeManager en la escena, sus colores mandan (solo se usan si
            // el ambiente no tuviera escenario: ver PaintWormsShape).
            ApplyBiomeColorsIfAvailable();

            lastIslandTops.Clear();
            Color32[] pixels = PaintWormsShape(out int[] heightLine);

            TerrainFeatures050.Apply(pixels, width, height, seed, terrain);

            // --- 4) Volcar al terreno ---
            terrain.ApplyPixels(pixels, width, height, lastBackdropLine);
            LowerBackdropLine();

            // --- 5) Escanear puntos válidos para spawn ---
            //     Después de que ya tenemos el terreno con superficie, cuevas,
            //     islas y erosión de bordes aplicada, buscamos TODOS los píxeles
            //     donde una rata puede estar de pie sin caerse ni quedar clipeada.
            ScanValidSpawnPixels(pixels);

            // Log del contador de píxeles de piedra — para diagnosticar cuántas
            // piedras se pintan realmente. Si esto es 0, no se pintan piedras.
            Debug.Log($"[TerrainGenerator] Generate terminado: {validSpawnPixels.Count} puntos válidos de spawn");

            // Cacheamos la línea de altura para que el sistema de spawn pueda
            // preguntarnos "¿a qué altura está el suelo en esta X de mundo?"
            // y pegar a las ratas a la superficie actual del mapa procedural.
            lastHeightLine = heightLine;
        }

        /// <summary>
        ///  Estilo Worms: pide la FORMA a <see cref="WormsTerrainShape"/> y la
        ///  colorea. Como ahora hay salientes y túneles, la hierba no se calcula
        ///  con la línea de altura sino columna a columna, bajando desde arriba:
        ///  cada vez que pasamos de aire a tierra empieza una "superficie" (con
        ///  su borde brillante y su banda de hierba). Así también tienen hierba
        ///  el suelo de los túneles, las islas flotantes y lo alto de los arcos.
        /// </summary>

        /// <summary>0.99.7: donde el suelo se ha hundido sobre una cueva, el fondo oscuro baja con él (en cuesta a los lados).</summary>
        private void LowerBackdropLine()
        {
            var (from, to) = terrain.Settled;
            if (to < from || lastBackdropLine == null) return;
            for (int x = from; x <= to; x++)
            {
                int y = height - 1; while (y > 0 && !terrain.SolidPx(x, y)) y--;
                lastBackdropLine[x] = Mathf.Min(lastBackdropLine[x], y - 24);
            }
            for (int x = from + 1; x < width && x <= to + 200; x++) lastBackdropLine[x] = Mathf.Min(lastBackdropLine[x], lastBackdropLine[x - 1] + 2);
            for (int x = to - 1; x >= 0 && x >= from - 200; x--) lastBackdropLine[x] = Mathf.Min(lastBackdropLine[x], lastBackdropLine[x + 1] + 2);
        }

        private Color32[] PaintWormsShape(out int[] heightLine)
        {
            var shape = MatchShape == MapShape.Dibujado ? DrawnMap.Build(DrawnMap.Match ?? DrawnMap.Skull(), width, height, seed) : WormsTerrainShape.Build(width, height, seed, MatchShape);
            if (Ratms.Networking.MatchRules.EffectiveGame == Ratms.Networking.GameMode.Fuertes) FortShape(shape.solid);
            // 0.90 — ESCENARIOS: piezas sólidas plantadas (determinista: misma semilla = mismo mapa)
            // y todo pintado con el tema del ambiente.
            var bmS = BiomeManager.Instance;
            var theme = bmS != null && bmS.Current != null ? Scenery.SceneryThemes.For(bmS.Current.type) : null;
            if (theme != null)
            {
                var pieces = Scenery.SceneryPainter.PlacePieces(shape.solid, width, height, seed, theme, 60);
                var painted = Scenery.SceneryPainter.Paint(shape.solid, width, height, seed, theme, pieces);
                heightLine = new int[width];
                for (int x = 0; x < width; x++)
                    for (int y = height - 1; y >= 0; y--)
                        if (shape.solid[y * width + x]) { heightLine[x] = y; break; }
                lastBackdropLine = new int[width];
                for (int x = 0; x < width; x++)
                    lastBackdropLine[x] = Mathf.Min(shape.backdropLine[x], heightLine[x] - 24);
                return painted;
            }
            var pixels = new Color32[width * height];
            heightLine = new int[width];
            for (int x = 0; x < width; x++)
            {
                int depth = -1;          // -1 = aún no hemos tocado tierra en esta columna
                int top = 0;
                for (int y = height - 1; y >= 0; y--)
                {
                    int idx = y * width + x;
                    if (!shape.solid[idx]) { depth = -1; continue; }
                    if (depth < 0) { depth = 0; if (top == 0) top = y; }
                    else depth++;

                    // 0.95: respaldo sencillo para un ambiente sin escenario (hoy no hay ninguno)
                    pixels[idx] = depth < grassOutlinePx ? grassOutlineColor : depth < grassBandPx ? grassColor : (((x >> 3) + (y >> 3)) & 1) == 0 ? dirtColor : dirtColorMid;
                }
                heightLine[x] = top;
            }
            // El fondo oscuro nunca por ENCIMA de la superficie de verdad: en una
            // cuesta que el ruido ha bajado respecto al perfil, quedaba una franja
            // oscura "flotando" sobre la hierba. Bajo un saliente sigue viéndose cielo.
            lastBackdropLine = new int[width];
            for (int x = 0; x < width; x++)
                lastBackdropLine[x] = Mathf.Min(shape.backdropLine[x], heightLine[x] - 24);
            return pixels;
        }

        /// <summary>
        ///  0.25 — MODO FUERTES: canal de agua en medio y un torreón almenado en
        ///  cada lado (los equipos aparecen cada uno en su mitad).
        /// </summary>
        private void FortShape(bool[] solid)
        {
            float ppu = PixelsPerUnit;
            int seabed = 20;
            // Canal central hasta el agua
            int g0 = Mathf.RoundToInt(width * 0.43f), g1 = Mathf.RoundToInt(width * 0.57f);
            for (int x = g0; x < g1; x++)
                for (int y = seabed; y < height; y++) solid[y * width + x] = false;
            // Torreones
            int half = Mathf.RoundToInt(1.6f * ppu), towerH = Mathf.RoundToInt(3.6f * ppu), merlon = Mathf.Max(4, Mathf.RoundToInt(0.4f * ppu));
            foreach (float fx in new[] { 0.17f, 0.83f })
            {
                int cx = Mathf.RoundToInt(width * fx);
                int top = seabed;
                for (int y = height - 1; y >= 0; y--) if (solid[y * width + cx]) { top = y; break; }
                int roof = Mathf.Min(height - Mathf.RoundToInt(3f * ppu), top + towerH);
                for (int x = cx - half; x <= cx + half; x++)
                {
                    if (x < 0 || x >= width) continue;
                    bool gap = ((x - (cx - half)) / merlon) % 2 == 1;
                    int yTop = gap ? roof - merlon : roof;
                    for (int y = seabed; y <= yTop; y++) solid[y * width + x] = true;
                }
            }
        }

        // ============================================================
        //  CONSULTA DE SUPERFICIE (para spawns)
        // ============================================================

        /// <summary>
        ///  Devuelve la posición del MUNDO (x, y) de la superficie del mapa
        ///  para la X de mundo indicada. Es decir: dado un punto horizontal,
        ///  te dice dónde cae el suelo ahí, justo encima de la hierba.
        ///
        ///  <paramref name="searchRadiusPx"/> > 0 activa una "búsqueda de zona
        ///  plana": en un rango de +/- ese número de píxeles alrededor de la X
        ///  pedida, escogemos la columna cuya altura sea más parecida a la media
        ///  local (para que las ratas no spawneen justo en una pared vertical
        ///  o en la punta de un pico). Si no se pasa, devuelve justo la X dada.
        ///
        ///  Devuelve null si no hay línea de altura cacheada (aún no se ha
        ///  generado ningún mapa) o si la X queda fuera del rango del mapa.
        ///
        ///  NOTA: usa el transform local del GameObject (pivot bottom-left)
        ///  y el PixelsPerUnit del DestructibleTerrain para convertir píxeles
        ///  a unidades de mundo, así que funciona aunque muevas el terreno.
        /// </summary>
        public Vector3? GetSurfaceWorldPos(float worldX, int searchRadiusPx = 0)
        {
            if (lastHeightLine == null) return null;
            if (terrain == null) terrain = GetComponent<DestructibleTerrain>();
            if (terrain == null) return null;

            float ppu = terrain.PixelsPerUnit;
            Vector3 origin = transform.position;

            // Mundo → píxel (redondeado).
            int px = Mathf.RoundToInt((worldX - origin.x) * ppu);
            if (px < 0 || px >= lastHeightLine.Length) return null;

            int chosenX = px;

            // Búsqueda de zona plana: dentro del rango, preferimos la columna
            // cuya altura difiera menos de la media local. Así evitamos spawnear
            // a una rata sobre un pico de aguja o al lado de un muro.
            if (searchRadiusPx > 0)
            {
                int from = Mathf.Max(0, px - searchRadiusPx);
                int to   = Mathf.Min(lastHeightLine.Length - 1, px + searchRadiusPx);

                // Media de alturas en la ventana
                long sum = 0;
                int count = to - from + 1;
                for (int i = from; i <= to; i++) sum += lastHeightLine[i];
                float avg = sum / (float)count;

                // Elegimos la X cuya altura se acerca más a la media
                float bestScore = float.MaxValue;
                for (int i = from; i <= to; i++)
                {
                    float score = Mathf.Abs(lastHeightLine[i] - avg);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        chosenX = i;
                    }
                }
            }

            int surfacePy = lastHeightLine[chosenX];

            // Píxel → mundo. Sumamos 1 píxel extra para quedar justo ENCIMA
            // del outline de hierba, no clavados dentro.
            float wx = origin.x + (chosenX + 0.5f) / ppu;
            float wy = origin.y + (surfacePy + 1f) / ppu;
            return new Vector3(wx, wy, origin.z);
        }

        // ============================================================
        //  ISLAS FLOTANTES
        // ============================================================

        /// <summary>
        ///  Dibuja una isla flotante elíptica con borde perturbado (blob orgánico)
        ///  y le pinta su propio borde de hierba + outline encima. Solo toca
        ///  píxeles que sean AIRE y estén suficientemente lejos del terreno
        ///  principal (para no fundirse con una montaña por casualidad).
        /// </summary>
        private void ApplyBiomeColorsIfAvailable()
        {
            var bm = BiomeManager.Instance;
            if (bm == null || bm.Current == null) return;

            grassColor        = bm.Current.grassColor;
            grassOutlineColor = bm.Current.grassOutlineColor;
            dirtColor         = bm.Current.dirtColor;
            dirtColorMid      = bm.Current.dirtColorMid;
            dirtColorDark     = bm.Current.dirtColorDark;
        }

        /// <summary>
        ///  Recorre el terreno y guarda todos los píxeles donde una rata puede
        ///  aparecer sin problemas:
        ///   · Es AIRE (alpha 0) — la rata no queda enterrada.
        ///   · El píxel de DEBAJO es SÓLIDO — hay suelo donde apoyarse.
        ///   · Los siguientes N píxeles hacia ARRIBA son AIRE — cabe la rata.
        ///   · Los siguientes M píxeles hacia ABAJO son SÓLIDOS — no se cae inmediatamente.
        ///   · No está en la franja lateral erosionada — no cae al vacío/agua.
        ///
        ///  Esto incluye automáticamente:
        ///   · Superficie del suelo principal (top del terreno).
        ///   · Suelo de cuevas navegables (aire dentro de la tierra).
        ///   · Cimas de islas flotantes.
        /// </summary>
        /// <summary>
        ///  ¿Es un sitio DIGNO para aparecer? (0.18 — antes salían ratas en
        ///  fosos de los que no se podía salir, en cuestas resbaladizas o en
        ///  rendijas). Pide tres cosas:
        ///   1. LLANO: el suelo a ±10 px no sube ni baja más de 8 px.
        ///   2. ANCHO: sitio para la rata a lo ancho (±10 px sin techo bajo).
        ///   3. CON SALIDA: andando hacia algún lado (3.5 u) no hay una pared
        ///      más alta de lo que se puede escalar saltando (~2.8 u).
        /// </summary>
        private bool IsGoodSpawn(Color32[] pixels, int x, int y)
        {
            bool Solid(int px, int py) =>
                px >= 0 && py >= 0 && px < width && py < height && DestructibleTerrain.IsSolidPixel(pixels[py * width + px]);

            // Suelo de la columna px cerca de la altura ref: primer aire con tierra debajo (±range).
            int FloorNear(int px, int refY, int range)
            {
                if (Solid(px, refY))
                {
                    for (int k = 1; k <= range; k++) if (!Solid(px, refY + k)) return refY + k;
                    return int.MaxValue;   // muro
                }
                for (int k = 0; k <= range; k++) if (Solid(px, refY - k - 1)) return refY - k;
                return int.MinValue;       // precipicio
            }

            // 1 + 2: llano y ancho
            foreach (int dx in new[] { -10, -5, 5, 10 })
            {
                int f = FloorNear(x + dx, y, 10);
                if (f == int.MaxValue || f == int.MinValue || Mathf.Abs(f - y) > 8) return false;
                for (int dy = 1; dy < 30; dy++) if (Solid(x + dx, f + dy)) return false;
            }

            // 3: ¿se puede salir andando/saltando hacia algún lado?
            float ppu = terrain != null ? terrain.PixelsPerUnit : 32f;
            int walk = Mathf.RoundToInt(3.5f * ppu);
            int climbable = Mathf.RoundToInt(2.8f * ppu);
            bool Escape(int dir)
            {
                int cur = y;
                for (int i = 1; i <= walk; i++)
                {
                    int px = x + dir * i;
                    if (px < 2 || px >= width - 2) return false;
                    int f = FloorNear(px, cur, climbable + 2);
                    if (f == int.MaxValue) return false;          // pared más alta que un salto
                    if (f == int.MinValue) return true;           // un bajón: por ahí se sale
                    cur = f;
                }
                return true;                                      // 3.5 u de camino libre
            }
            return Escape(1) || Escape(-1);
        }

        /// <summary>
        ///  Relleno por inundación del AIRE desde la fila de arriba del mapa:
        ///  true = desde ese píxel se puede llegar al cielo sin atravesar tierra.
        ///  Las bolsas de cueva cerradas quedan a false.
        /// </summary>
        private bool[] SkyConnectedAir(Color32[] pixels)
        {
            var open = new bool[width * height];
            var stack = new int[width * height];
            int sp = 0;
            int top = height - 1;
            for (int x = 0; x < width; x++)
            {
                int i = top * width + x;
                if (!DestructibleTerrain.IsSolidPixel(pixels[i])) { open[i] = true; stack[sp++] = i; }
            }
            while (sp > 0)
            {
                int c = stack[--sp];
                int cx = c % width;
                if (cx > 0) Push(c - 1);
                if (cx < width - 1) Push(c + 1);
                if (c >= width) Push(c - width);
                if (c + width < open.Length) Push(c + width);
            }
            return open;

            void Push(int n)
            {
                if (open[n] || DestructibleTerrain.IsSolidPixel(pixels[n])) return;
                open[n] = true;
                stack[sp++] = n;
            }
        }

        /// <summary>Franja de cada lado donde no aparece nadie (la playa que baja al agua).</summary>
        private const int LateralMarginPx = 210;

        private void ScanValidSpawnPixels(Color32[] pixels)
        {
            validSpawnPixels.Clear();
            // Requisitos: la rata mide ~32 px de alto → dejamos 32 px libres arriba.
            const int RAT_HEIGHT_PX = 32;
            const int GROUND_DEPTH_PX = 8;   // píxeles sólidos debajo del pie
            // Excluir los BORDES del mapa: la franja erosionada y también la
            // mitad exterior de la pendiente que baja al agua (antes las ratas
            // podían aparecer en la "playa", a un paso de ahogarse).
            int lateralMargin = LateralMarginPx;   // 0.95: era max(erosión 120, playa 400 / 2) + 10, de cuando había estilo clásico
            // Y nada demasiado bajo: el agua está ~1 u por encima del fondo del
            // mapa; exigimos al menos 4 u de altura (≈ 3 u por encima del agua).
            int minSpawnY = Mathf.RoundToInt(4f * (terrain != null ? terrain.PixelsPerUnit : 32f));
            // No spawnear más arriba de este límite (evita picos aislados en el cielo)
            int maxY = height - RAT_HEIGHT_PX - 5;

            // 0.18.1: SOLO aire que se comunica con el cielo. Antes valía el
            // suelo de cualquier cueva, y había ratas que empezaban dentro de
            // una bolsa cerrada ("en un cráter") sin forma de salir.
            bool[] open = SkyConnectedAir(pixels);

            for (int x = lateralMargin; x < width - lateralMargin; x++)
            {
                for (int y = Mathf.Max(GROUND_DEPTH_PX, minSpawnY); y < maxY; y++)
                {
                    // Este píxel debe ser AIRE
                    if (DestructibleTerrain.IsSolidPixel(pixels[y * width + x])) continue;
                    if (!open[y * width + x]) continue;
                    // El píxel de debajo debe ser SÓLIDO
                    if (!DestructibleTerrain.IsSolidPixel(pixels[(y - 1) * width + x])) continue;
                    // Espacio libre arriba (para el cuerpo de la rata)
                    bool hasHeadroom = true;
                    for (int dy = 1; dy < RAT_HEIGHT_PX; dy++)
                    {
                        if (y + dy >= height) { hasHeadroom = false; break; }
                        if (DestructibleTerrain.IsSolidPixel(pixels[(y + dy) * width + x])) { hasHeadroom = false; break; }
                    }
                    if (!hasHeadroom) continue;
                    // 0.50: nunca dentro (ni justo encima) de lava o arenas movedizas
                    if (TerrainFeatures050.HazardNear(pixels, width, height, x, y)) continue;
                    // Suelo sólido bajo los pies (para no caer inmediatamente)
                    bool hasGround = true;
                    for (int dy = 1; dy <= GROUND_DEPTH_PX; dy++)
                    {
                        if (y - dy < 0) { hasGround = false; break; }
                        if (!DestructibleTerrain.IsSolidPixel(pixels[(y - dy) * width + x])) { hasGround = false; break; }
                    }
                    if (!hasGround) continue;

                    // 0.18: además, que sea un BUEN sitio (llano, ancho y con salida).
                    if (!IsGoodSpawn(pixels, x, y)) continue;

                    validSpawnPixels.Add(new Vector2Int(x, y));
                    // Saltamos las siguientes filas para no acumular píxeles
                    // adyacentes (el mismo "suelo" ya está representado por este).
                    y += RAT_HEIGHT_PX;
                }
            }
        }
    }

}
