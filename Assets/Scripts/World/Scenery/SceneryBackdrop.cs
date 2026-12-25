using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — EL FONDO DE VERDAD de cada ambiente: cielo, 2-4 capas que se
    ///  mueven a distinta velocidad (parallax bien hecho: lo lejano casi no se
    ///  mueve, lo cercano casi va con el terreno), piezas animadas, rayos de luz,
    ///  velo de color y partículas de ambiente.
    ///
    ///  Lo crea <see cref="BackgroundManager"/> cuando el ambiente tiene escenario
    ///  (<see cref="SceneryThemes"/>). Todo es local: cada PC lo pinta solo y no
    ///  gasta red (las piezas se mueven con el reloj de cada PC).
    ///
    ///  Cuentas de cada capa (u = posición en la capa que queda en el centro de la
    ///  pantalla): <c>u = (camX − anclaX) · (1 − profundidad)</c>. Con zoom, las
    ///  capas lejanas se escalan para seguir ocupando la misma parte de la pantalla.
    /// </summary>
    [DefaultExecutionOrder(300)]   // después de la cámara: sin un fotograma de retraso
    public sealed class SceneryBackdrop : MonoBehaviour
    {
        private sealed class PropView { public PropArt art; public Transform t; public SpriteRenderer sr; public Sprite[] frames; public float x, y; public int frame = -1; public float lampR; public Color lamp; }
        private sealed class LayerView { public LayerArt art; public Transform root; public float tileW; public readonly List<PropView> props = new List<PropView>(); }

        private readonly List<LayerView> layers = new List<LayerView>();
        private SpriteRenderer sky, grade;
        private readonly List<SpriteRenderer> shafts = new List<SpriteRenderer>();
        private Camera cam;
        private float anchorX, horizonY, refHalf = 5.6f, mapW = 64f;
        private SceneryTheme theme;
        private SceneryAir air;
        /// <summary>Texturas de ESTE fondo (cielo, capas y todos los fotogramas de sus piezas): se liberan al quitarlo.</summary>
        private readonly List<Texture2D> owned = new List<Texture2D>();
        private Sprite Own(Sprite s) { if (s != null && s.texture != null) owned.Add(s.texture); return s; }

        /// <summary>Orden de dibujo: cielo −30, capas desde −28, rayos −15, velo −14 (el terreno va en 0).</summary>
        public const int SkyOrder = -30, FirstLayerOrder = -28, ShaftOrder = -15, GradeOrder = -14;

        public static SceneryBackdrop Create(Transform parent, BiomeType type)
        {
            var t = SceneryThemes.For(type);
            if (t == null) return null;
            var go = new GameObject("Escenario");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<SceneryBackdrop>();
            b.Build(t);
            shown = b;
            return b;
        }

        private void Build(SceneryTheme t)
        {
            theme = t;
            cam = Camera.main;
            if (cam != null && cam.orthographic) refHalf = Mathf.Clamp(cam.orthographicSize, 3f, 9f);
            MeasureMap();

            // ---- Cielo (o pared del fondo), pegado a la cámara ----
            sky = NewRenderer("Cielo", SkyOrder);
            var heaven = t.Sky(); airTone = SceneryPolish.Air(heaven);
            sky.sprite = Own(SceneryTex.Sprite(SceneryPolish.WideSky(heaven), 1f, new Vector2(0.5f, 0.5f)));

            // ---- Capas ----
            var rng = new System.Random((int)t.Type * 7919 + 13);
            var arts = t.Layers(rng);
            for (int i = 0; i < arts.Count; i++) layers.Add(BuildLayer(arts[i], FirstLayerOrder + i * 3, i == arts.Count - 1));

            // ---- Rayos de luz y velo de color ----
            if (t.Shafts.a > 0)
            {
                var beam = BeamSprite();
                for (int i = 0; i < 4; i++)
                {
                    var sr = NewRenderer("Rayo", ShaftOrder);
                    sr.sprite = beam;
                    var c = t.Shafts; sr.color = c;
                    shafts.Add(sr);
                }
            }
            if (t.Grade.a > 0) { grade = NewRenderer("Velo", GradeOrder); grade.sprite = SceneryTex.White; grade.color = t.Grade; }

            air = gameObject.AddComponent<SceneryAir>();
            air.Init(t);
        }

        /// <summary>Ancla horizontal (centro del mapa) y altura del "horizonte" (suelo típico del mapa).</summary>
        private void MeasureMap()
        {
            var terrain = FindFirstObjectByType<DestructibleTerrain>();
            var gen = FindFirstObjectByType<TerrainGenerator>();
            if (terrain == null) return;
            Vector3 p = terrain.transform.position;
            mapW = terrain.WorldSize.x;
            anchorX = p.x + mapW * 0.5f;
            horizonY = p.y + terrain.WorldSize.y * 0.4f;
            var line = gen != null ? gen.GetHeightLine() : null;
            if (line != null && line.Length > 0)
            {
                var sorted = (int[])line.Clone();
                System.Array.Sort(sorted);
                horizonY = p.y + sorted[sorted.Length / 2] / terrain.PixelsPerUnit;   // mediana: no la mueven picos ni canales
            }
        }

        // ------------------------------------------------------------ 1.0: anochece
        private readonly List<(SpriteRenderer sr, Color c)> plain = new List<(SpriteRenderer, Color)>();
        private Color tint = Color.white;
        /// <summary>Tiñe el paisaje (que no recibe luz). Las lámparas y los halos se quedan como están.</summary>
        public static void SetTint(Color c)
        {
            if (shown == null || shown.sky == null || shown.tint == c) return;
            shown.tint = c; shown.sky.color = c;
            foreach (var (sr, own) in shown.plain) if (sr != null) sr.color = own * c;
            foreach (var v in shown.layers) foreach (var p in v.props) if (p.sr != null && p.art.motion != Motion.Pulse && p.art.motion != Motion.Flicker) { var k = c; k.a = p.sr.color.a; p.sr.color = k; }
        }

        private SpriteRenderer NewRenderer(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            return sr;
        }

        private Color32 airTone;
        private LayerView BuildLayer(LayerArt a, int order, bool nearest)
        {
            // 0.99.20: el fondo, más apagado que lo que se juega
            SceneryPolish.Amounts(a.depth, theme.Indoor, out float gray, out float haze);
            SceneryPolish.Calm(a.tex, airTone, gray, haze); a.fill = SceneryPolish.Calm(a.fill, airTone, gray, haze); a.fillTop = SceneryPolish.Calm(a.fillTop, airTone, gray, haze);
            var calmed = new HashSet<Pix>();
            foreach (var pa in a.props) if (pa.motion != Motion.Pulse && pa.motion != Motion.Flicker) foreach (var f in pa.frames) if (calmed.Add(f)) SceneryPolish.Calm(f, airTone, gray, haze);
            var v = new LayerView { art = a, tileW = a.tex.W / a.ppu };
            v.root = new GameObject("Capa_" + a.name).transform;
            v.root.SetParent(transform, false);
            var sprite = Own(SceneryTex.Sprite(a.tex, a.ppu, Vector2.zero));
            // Copias del dibujo una al lado de otra: cubren lo que se puede ver de esta capa
            float reach = (mapW * 0.5f + 40f) * (1f - a.depth) + 80f;
            int k0 = Mathf.FloorToInt(-reach / v.tileW) - 1, k1 = Mathf.CeilToInt(reach / v.tileW) + 1;
            float texH = a.tex.H / a.ppu;
            for (int k = k0; k <= k1; k++)
            {
                var sr = NewRenderer("tramo", order, v.root);
                sr.sprite = sprite; plain.Add((sr, Color.white));
                sr.transform.localPosition = new Vector3(k * v.tileW, 0f, 0f);
            }
            float span = (k1 - k0 + 1) * v.tileW;
            if (a.fill.a > 0 && nearest && !theme.Indoor)
            {
                // 0.99.20: debajo de la colina hay cosas
                var soil = SceneryPolish.Subsoil(SceneryPolish.Foot(a.tex, a.fill), (int)theme.Type * 31 + 5, out Color32 deep); var cut = Own(SceneryTex.Sprite(soil, a.ppu, new Vector2(0f, 1f)));
                float sw = soil.W / a.ppu, sh = soil.H / a.ppu;
                for (float x = k0 * v.tileW; x < k0 * v.tileW + span; x += sw) { var sr = NewRenderer("subsuelo", order, v.root); sr.sprite = cut; plain.Add((sr, Color.white)); sr.transform.localPosition = new Vector3(x, 0f, 0f); }
                Fill(v.root, deep, order, k0 * v.tileW, span, -300f, 300f - sh + 0.02f);
            }
            else if (a.fill.a > 0) Fill(v.root, a.fill, order, k0 * v.tileW, span, -300f, 300f);
            if (a.fillTop.a > 0) Fill(v.root, a.fillTop, order, k0 * v.tileW, span, texH, 300f);
            // Piezas animadas (una por copia del dibujo)
            foreach (var pa in a.props)
            {
                var frames = new Sprite[pa.frames.Length];
                for (int f = 0; f < frames.Length; f++) frames[f] = Own(SceneryTex.Sprite(pa.frames[f], a.ppu, new Vector2(pa.px, pa.py)));
                float lampR = LampOf(a, pa, out Color lamp);
                for (int k = k0; k <= k1; k++)
                {
                    var sr = NewRenderer("pieza", order + (pa.front ? 1 : -1), v.root);
                    sr.sprite = frames[0];
                    sr.flipX = pa.flip;
                    var pv = new PropView { art = pa, t = sr.transform, sr = sr, frames = frames, x = k * v.tileW + pa.x / a.ppu, y = pa.y / a.ppu };
                    pv.t.localPosition = new Vector3(pv.x, pv.y, 0f);
                    pv.lampR = lampR; pv.lamp = lamp;
                    v.props.Add(pv);
                }
            }
            return v;
        }

        /// <summary>
        ///  0.99.2: ¿esta pieza es una luz cercana? Los halos de farolas, neones y
        ///  bombillas (los que laten o parpadean) alumbran el terreno de verdad. Las
        ///  capas lejanas no: su luz no llegaría. Devuelve el radio (0 = no).
        /// </summary>
        private static float LampOf(LayerArt a, PropArt p, out Color c)
        {
            c = Color.white;
            if (a.depth > 0.5f || (p.motion != Motion.Pulse && p.motion != Motion.Flicker)) return 0f;
            var px = p.frames[0];
            if (px.W < 48) return 0f;   // ojos, pilotos: demasiado pequeños
            var mid = px.P[(px.H / 2) * px.W + px.W / 2];
            if (mid.a == 0 || mid.a > 200) return 0f;   // un halo es translúcido
            Color.RGBToHSV(mid, out float h, out float s, out _);
            c = Color.HSVToRGB(h, s * 0.85f, 1f);
            return px.W / a.ppu * 0.9f * (1f - a.depth * 0.5f);
        }

        private void Fill(Transform parent, Color32 c, int order, float x, float w, float y, float h)
        {
            var sr = NewRenderer("relleno", order, parent);
            sr.sprite = SceneryTex.White;
            sr.color = c; plain.Add((sr, c));
            sr.transform.localPosition = new Vector3(x + w * 0.5f, y, 0f);
            sr.transform.localScale = new Vector3(w, h, 1f);
        }

        // ------------------------------------------------------------ 1.0: asomarse por detrás del monte
        private static SceneryBackdrop shown;
        private float ridge = -1f;
        /// <summary>
        ///  Un sitio entre las capas del paisaje para algo enorme que asoma: justo detrás del monte de
        ///  delante. Da la altura de su cresta en el mundo, la escala de esa capa y el orden de dibujo.
        /// </summary>
        public static bool BehindHill(out float crestY, out float scale, out int order)
        {
            crestY = 0f; scale = 1f; order = FirstLayerOrder + 2;
            if (shown == null || shown.layers.Count == 0) return false;
            int i = Mathf.Min(2, shown.layers.Count - 1);
            var v = shown.layers[i];
            if (shown.ridge < 0f)
            {
                // La altura de la mitad de las columnas: ni un árbol ni un hueco cuentan
                var tex = v.art.tex; var tops = new List<int>();
                for (int x = 0; x < tex.W; x += 3) { int y = tex.H - 1; while (y > 0 && tex.P[y * tex.W + x].a < 128) y--; tops.Add(y); }
                tops.Sort(); shown.ridge = tops[tops.Count / 3] / v.art.ppu;
            }
            scale = v.root.localScale.x;
            crestY = v.root.position.y + shown.ridge * scale;
            order = FirstLayerOrder + i * 3 - 1;
            return true;
        }

        private static Sprite beam;
        private static Sprite BeamSprite()
        {
            if (beam != null) return beam;
            var p = new Pix(24, 64);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 24; x++)
                {
                    float edge = 1f - Mathf.Abs(x - 11.5f) / 12f, len = y / 63f;
                    float a = edge * edge * (0.25f + 0.75f * len);
                    a = Mathf.Floor(a * 6f + Pix.Bayer(x, y)) / 6f;
                    if (a > 0f) p.P[y * 24 + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            return beam = SceneryTex.Sprite(p, 4f, new Vector2(0.5f, 1f));
        }

        /// <summary>1.0: para fotos con la cámara movida a mitad de fotograma (la postal): el cielo mide lo que mide la cámara.</summary>
        public void FitNow() => LateUpdate();

        private void LateUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: SceneryBackdrop.LateUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            Vector3 c = cam.transform.position;
            float half = cam.orthographic ? cam.orthographicSize : 6f;
            float halfW = half * cam.aspect;
            float t = Time.time;

            sky.transform.position = new Vector3(c.x, c.y, 0f);
            sky.transform.localScale = new Vector3(halfW * 2.4f / sky.sprite.bounds.size.x, half * 2.4f / sky.sprite.bounds.size.y, 1f);

            foreach (var v in layers)
            {
                float d = v.art.depth, dy = d * 0.8f;
                float s = Mathf.Clamp(Mathf.Pow(half / refHalf, d * 0.9f), 0.6f, 4f);
                float u = (c.x - anchorX) * (1f - d);
                float baseY = horizonY + v.art.baseY;
                v.root.position = new Vector3(c.x - u * s, c.y - (c.y - baseY) * (1f - dy) * s, 0f);
                v.root.localScale = new Vector3(s, s, 1f);
                foreach (var p in v.props)
                {
                    Animate(p, v.tileW, t);
                    if (p.lampR > 0f) GameLights.Add(p.t.position, p.lampR * s, p.lamp, 1.4f * (1f - v.art.depth) * p.sr.color.a);
                }
            }

            for (int i = 0; i < shafts.Count; i++)
            {
                var sr = shafts[i];
                float x = c.x - halfW + (i + 0.5f) / shafts.Count * halfW * 2f + Mathf.Sin(t * 0.07f + i * 2f) * 2f - (c.x - anchorX) * 0.15f;
                sr.transform.position = new Vector3(x, c.y + half * 1.15f, 0f);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, 18f + Mathf.Sin(t * 0.05f + i) * 4f);
                sr.transform.localScale = new Vector3(1.2f + (i % 2) * 0.8f, half * 0.55f / 1f, 1f) * (half / refHalf);
                var col = theme.Shafts; col.a = (byte)(col.a * (1f - Ratms.World.SkyLife.Night) * (0.6f + 0.4f * Mathf.Sin(t * 0.3f + i * 1.7f)));
                sr.color = col;
            }
            if (grade != null)
            {
                grade.transform.position = new Vector3(c.x, c.y - half * 1.2f, 0f);
                grade.transform.localScale = new Vector3(halfW * 2.4f, half * 2.4f, 1f);
            }
        }

        private static void Animate(PropView p, float tileW, float t)
        {
            var a = p.art;
            switch (a.motion)
            {
                case Motion.Spin: p.t.localRotation = Quaternion.Euler(0f, 0f, t * a.speed + a.phase); break;
                case Motion.Swing: p.t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * a.speed * Mathf.PI * 2f + a.phase) * a.amp); break;
                case Motion.Bob: p.t.localPosition = new Vector3(p.x, p.y + Mathf.Sin(t * a.speed * Mathf.PI * 2f + a.phase) * a.amp, 0f); break;
                case Motion.Drift:
                {
                    float off = Mathf.Repeat(t * a.speed + a.phase * 3f, tileW);
                    p.t.localPosition = new Vector3(p.x + off - (a.speed >= 0f ? 0f : tileW), p.y, 0f);
                    break;
                }
                case Motion.Pulse:
                {
                    var col = p.sr.color; col.a = 1f - a.amp * (0.5f + 0.5f * Mathf.Sin(t * a.speed * 2.2f + a.phase)); p.sr.color = col;
                    break;
                }
                case Motion.Flicker:
                {
                    // Fluorescente viejo: casi siempre encendido; a ratos, tartamudea
                    int step = Mathf.FloorToInt(t * 14f + a.phase * 7f);
                    float h = Pix.Hash(step, (int)(a.phase * 100f), 77);
                    var col = p.sr.color; col.a = h < a.amp ? 0.12f : 0.85f + 0.15f * Pix.Hash(step, 3, 5); p.sr.color = col;
                    break;
                }
                case Motion.Frames:
                {
                    int f = Mathf.FloorToInt(t * a.speed + a.phase) % p.frames.Length;
                    if (f < 0) f += p.frames.Length;
                    if (f != p.frame) { p.frame = f; p.sr.sprite = p.frames[f]; }
                    break;
                }
            }
        }

        private void OnDestroy()
        {
            // Las texturas son de este fondo (también los fotogramas que no se veían en ese momento):
            // fuera, para no acumular memoria al cambiar de ambiente. Las compartidas no están en la lista.
            foreach (var tex in owned) if (tex != null) Destroy(tex);
            owned.Clear();
        }
    }
}
