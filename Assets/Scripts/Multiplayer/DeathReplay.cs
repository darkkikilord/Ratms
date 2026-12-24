using System.Collections;
using System.Collections.Generic;
using Ratms.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — GOLPE DE CÓMIC cuando muere una rata (antes, la repetición de la 0.30).
    ///
    ///  El juego NO se frena: con Time.timeScale el anfitrión iba lento y descuadraba los
    ///  turnos. Se frena solo lo que se VE, como la tele cuando la pausas y luego sigue:
    ///   1. Grabamos SIEMPRE los últimos segundos de la cámara del juego en un anillo de
    ///      RenderTextures (30 fotos por segundo, sin marcadores).
    ///   2. Al morir una rata (<see cref="NoteDeath"/>) la imagen vuelve atrás un momento y llega
    ///      al golpe cada vez más despacio (<see cref="SlowPlain"/>).
    ///   3. Sale el cómic (<see cref="ComicHit"/>: once, al azar, el mismo en todos los PCs).
    ///   4. Sigue la grabación desde el golpe (<see cref="AfterSeconds"/>) y volvemos al directo.
    ///  Si la rata revienta con TNT, lo que se ve después del cómic es el reventón.
    ///
    ///  Empieza al momento; pero si la rata del turno es tuya y sigue a lo suyo (ráfagas, el
    ///  helicóptero, el gusano), espera a que acabe para no taparte. El servidor alarga la
    ///  transición lo justo (NetworkTurnManager.Comic.cs). Cualquier tecla lo salta y G lo guarda
    ///  como GIF en Documentos\Ratms Repeticiones. Se apaga en Opciones (<c>opt_slowmo</c>) y en
    ///  las pruebas automáticas (salvo <c>-autoTestSlowmo</c>).
    /// </summary>
    public class DeathReplay : MonoBehaviour, ComicHit.IFilm
    {
        /// <summary>Lo que dura la cámara lenta (con TNT, algo más: hay que esperar a que reviente para enseñarlo).</summary>
        public const float SlowPlain = 1.15f, SlowBomb = DeathBomb.Fuse + 0.05f;
        /// <summary>Lo que se ve de después del golpe, sumando lo que ya haya salido de fondo.</summary>
        public const float AfterSeconds = 1.2f;
        private const float Before = 1f;   // lo que se vuelve atrás, como mucho

        /// <summary>Lo que dura todo (segundos reales).</summary>
        public static float Length(byte comic, bool bomb) => comic >= ComicHit.Count ? 0f : (bomb ? SlowBomb : SlowPlain) + ComicHit.Seconds(comic) + Mathf.Max(0.3f, AfterSeconds - ComicHit.Used(comic));

        /// <summary>Capa de los letreros del mundo (daño, frases, nombre y vida): se ven en el juego, pero no se graban.</summary>
        public const int LabelLayer = 1;   // TransparentFX

        private const int Fps = 30;
        private const int Frames = (int)((Before + AfterSeconds + 0.4f) * Fps);
        /// <summary>Ancho mínimo y máximo de la grabación (px).</summary>
        private const int MinWidth = 800, MaxWidth = 1920;

        private static DeathReplay instance;
        public static bool Playing => instance != null && instance.state == State.Playing;
        /// <summary>Para las pruebas: ¿hay un cómic esperando a que acabe el turno?</summary>
        public static bool HasPending => instance != null && instance.state == State.Waiting;
        /// <summary>Para las pruebas: el último cómic que ha salido entero o a medias (o None).</summary>
        public static byte LastShown { get; private set; } = ComicHit.None;

        private enum State { Recording, Waiting, Playing }
        private State state;

        private RenderTexture[] ring;
        private float[] times;
        /// <summary>Dónde estaba la cámara en cada foto (x, y, zoom): solo se funden fotos casi iguales.</summary>
        private Vector3[] camAt;
        private int head, count;
        private RenderTexture grab;
        /// <summary>Destino del render de la cámara (con profundidad); luego se copia al anillo.</summary>
        private RenderTexture camTarget;
        private bool cameraPath = true;
        private float nextCapture;

        // El golpe que se está contando
        private ComicHit comic;
        private float hitAt, slow, playT, lastT, lastReal;   // playT: segundos desde que empezó
        private Vector2 where;
        private bool bomb;
        private ulong turnOf;   // de quién era el turno en el golpe (MaxValue: ya había acabado)
        private System.Func<ComicHit> build;   // se dibuja al fotograma siguiente
        private RenderTexture page;

        // Guardar GIF
        private bool saving;
        private string toast;
        private float toastUntil;
        /// <summary>Para las pruebas: ruta del último GIF guardado (o null).</summary>
        public static string LastGifPath { get; private set; }
        public static bool SavingGif => instance != null && instance.saving;

        private bool flip;

        private static float holdUntil;
        /// <summary>No graba durante un momento (la prueba automática hace sus propias capturas).</summary>
        public static void HoldRecording(float seconds) => holdUntil = Time.unscaledTime + seconds;

        public static void Ensure()
        {
            if (instance != null || !SlowMotion.Enabled) return;
            instance = new GameObject("Repeticion").AddComponent<DeathReplay>();
        }

        /// <summary>
        ///  (Todos los PCs) La rata <paramref name="h"/> acaba de morir a manos de <paramref name="by"/>.
        ///  <paramref name="kind"/> = el cómic que ha elegido el servidor (None = sin cómic).
        /// </summary>
        public static void NoteDeath(NetworkHealth h, NetworkPlayerMovement by, DamageType type, byte kind, bool bomb)
        {
            if (kind >= ComicHit.Count || !SlowMotion.Enabled || !ComicPen.Ready) return;
            Ensure();
            var me = instance;
            var look = h.GetComponent<RatAppearance>();
            if (me == null || look == null || me.state != State.Recording || me.saving || me.count < 6) return;
            var mv = h.GetComponent<NetworkPlayerMovement>();
            if (by == mv) by = null;
            // Se apunta todo ya: la rata se apaga en este mismo fotograma
            var c = new ComicHit
            {
                kind = ComicHit.ForThisPc(kind), type = type, seed = (int)(h.NetworkObjectId * 7 + kind),
                victimName = mv != null ? mv.RatName.Value.ToString() : "", victimRight = mv == null || mv.FacingRight,
            };
            RatLook vl = look.Look; RatStyle vs = look.Style; Color32 vt = look.Team; int wound = look.WoundLevel; byte inj = h.Injuries.Value;
            var kl = by != null ? by.GetComponent<RatAppearance>() : null;
            RatLook al = default; RatStyle ast = RatStyle.None; Color32 at = default;
            if (kl != null)
            {
                al = kl.Look; ast = kl.Style; at = kl.Team;
                var menu = by.GetComponent<WeaponsMenuUI>();
                var id = menu != null ? menu.SelectedWeapon : WeaponsMenuUI.WeaponId.None;
                if (id != WeaponsMenuUI.WeaponId.None) { c.weapon = WeaponsMenuUI.IconOf(id); c.weaponName = menu.PlainName(id); }
            }
            bool hasKiller = kl != null;
            me.build = () =>
            {
                c.victim = RatAppearance.ForComic(vl, vs, vt, wound, inj, parts: true);
                if (hasKiller) c.killer = RatAppearance.ForComic(al, ast, at, 0, 0, parts: false);
                if (c.kind == ComicHit.Jury)
                {
                    var r = new System.Random(c.seed);
                    var tall = new[] { RatLook.BodyType.Flaca, RatLook.BodyType.Gigante, RatLook.BodyType.Musculosa, RatLook.BodyType.Flaca };   // las bajitas no asoman por la mesa
                    c.jury = new ComicRat[3];
                    for (int i = 0; i < 3; i++) c.jury[i] = RatAppearance.ForComic(RatLook.Random(r, (int)tall[(i + c.seed) & 3]), RatStyle.None, new Color32(245, 194, 58, 255), 0, 0, parts: false);
                }
                return c;
            };
            var tm = NetworkTurnManager.Instance;
            me.turnOf = tm != null && !tm.InTransition.Value ? tm.CurrentRatId.Value : ulong.MaxValue;
            me.hitAt = Time.unscaledTime;
            me.where = h.BodyCenter;
            me.bomb = bomb;
            me.slow = bomb ? SlowBomb : SlowPlain;
            me.state = State.Waiting;
        }

        private void Awake()
        {
            ring = new RenderTexture[Frames];
            times = new float[Frames];
            camAt = new Vector3[Frames];
            float aspect = Mathf.Max(1f, (float)Screen.width / Mathf.Max(1, Screen.height));
            int width = PickWidth(aspect);
            int h = Mathf.RoundToInt(width / aspect);
            Debug.Log($"[Repetición] Grabando a {width}×{h}, {Fps} fps ({Frames} fotos, ~{Frames * (long)width * h * 4 / (1024 * 1024)} MB de vídeo)");
            for (int i = 0; i < Frames; i++)
            {
                ring[i] = new RenderTexture(width, h, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear };
                ring[i].Create();
            }
            camTarget = new RenderTexture(width, h, 24, RenderTextureFormat.ARGB32);
            camTarget.Create();
            page = new RenderTexture(Mathf.RoundToInt(1080 * aspect), 1080, 0, RenderTextureFormat.ARGB32);
            page.Create();
            // En Direct3D la foto de la pantalla sale boca abajo.
            flip = SystemInfo.graphicsUVStartsAtTop;
            StartCoroutine(Record());
        }

        /// <summary>
        ///  Ancho de la grabación: el de la pantalla (nítido), salvo que el anillo
        ///  entero no quepa en ~15 % de la memoria de la gráfica (tope 512 MB):
        ///  entonces el mayor que quepa. Un PC con gráfica de 8 GB a 1080p graba
        ///  a ~1570 px; uno de 2 GB, a ~1200 px. Nunca baja de 800.
        /// </summary>
        private static int PickWidth(float aspect)
        {
            long vram = Mathf.Max(1024, SystemInfo.graphicsMemorySize);   // MB (0 si no se sabe)
            double budget = Mathf.Clamp(vram * 0.15f, 96f, 512f) * 1024.0 * 1024.0;
            // bytes = Frames × w × (w / aspect) × 4  →  w = √(bytes × aspect / (Frames × 4))
            int fit = (int)System.Math.Sqrt(budget * aspect / (Frames * 4.0));
            int w = Mathf.Min(Screen.width, MaxWidth, fit);
            return Mathf.Max(MinWidth, w & ~1);
        }

        private void OnDestroy()
        {
            if (ring != null) foreach (var r in ring) if (r != null) r.Release();
            if (grab != null) grab.Release();
            if (camTarget != null) camTarget.Release();
            if (page != null) page.Release();
            comic?.Dispose();
            if (instance == this) instance = null;
        }

        private IEnumerator Record()
        {
            var eof = new WaitForEndOfFrame();
            while (true)
            {
                yield return eof;
                if (cameraPath) continue;   // se graba en LateUpdate (render de la cámara)
                if (!Wanted(Time.unscaledTime)) continue;
                if (Time.unscaledTime < nextCapture || Time.unscaledTime < holdUntil) continue;
                var tm = NetworkTurnManager.Instance;
                if (tm == null || !tm.IsSpawned) continue;
                nextCapture = Time.unscaledTime + 1f / Fps;
                if (grab == null || grab.width != Screen.width || grab.height != Screen.height)
                {
                    if (grab != null) grab.Release();
                    grab = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
                }
                ScreenCapture.CaptureScreenshotIntoRenderTexture(grab);
                if (flip) Graphics.Blit(grab, ring[head], new Vector2(1f, -1f), new Vector2(0f, 1f)); else Graphics.Blit(grab, ring[head]);
                times[head] = Time.unscaledTime;
                var cam = Camera.main;
                camAt[head] = cam != null ? new Vector3(cam.transform.position.x, cam.transform.position.y, cam.orthographicSize) : Vector3.zero;
                head = (head + 1) % Frames;
                count = Mathf.Min(count + 1, Frames);
            }
        }

        /// <summary>¿Hace falta esta foto? Tras el golpe solo se guarda lo que luego se va a ver.</summary>
        private bool Wanted(float now)
        {
            if (saving && state == State.Recording) return false;
            if (state == State.Recording) return true;
            float h = now - hitAt, from = bomb ? DeathBomb.Fuse - 0.1f : 0f;
            return h <= 0.06f || (h >= from && h <= from + AfterSeconds + 0.2f);
        }

        /// <summary>
        ///  0.34: graba la CÁMARA DEL JUEGO a una textura (sin el HUD, que se
        ///  dibuja después encima de la pantalla).
        /// </summary>
        private void LateUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: DeathReplay.LateUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (!cameraPath) return;
            if (!Wanted(Time.unscaledTime)) return;
            if (Time.unscaledTime < nextCapture || Time.unscaledTime < holdUntil) return;
            var tm = NetworkTurnManager.Instance;
            if (tm == null || !tm.IsSpawned) return;
            var cam = Camera.main;
            if (cam == null) return;
            nextCapture = Time.unscaledTime + 1f / Fps;
            int mask = cam.cullingMask;
            cam.cullingMask = mask & ~(1 << LabelLayer);
            bool drawn = RenderCamera(cam);
            cam.cullingMask = mask;
            if (!drawn)
            {
                cameraPath = false;   // a la antigua: foto de la pantalla
                Debug.Log("[Repetición] La cámara no admite render a textura: grabo la pantalla.");
                return;
            }
            Graphics.Blit(camTarget, ring[head]);
            times[head] = Time.unscaledTime;
            camAt[head] = new Vector3(cam.transform.position.x, cam.transform.position.y, cam.orthographicSize);
            head = (head + 1) % Frames;
            count = Mathf.Min(count + 1, Frames);
        }

        /// <summary>0 = aún no se sabe, 1 = StandardRequest, 2 = SingleCameraRequest, 3 = Camera.Render.</summary>
        private int renderWay;

        /// <summary>
        ///  Pinta la cámara en <see cref="camTarget"/>. Prueba las formas que tiene
        ///  URP (según versión y renderer, unas valen y otras no) y se queda con
        ///  la primera que funcione.
        /// </summary>
        private bool RenderCamera(Camera cam)
        {
            if (renderWay == 0 || renderWay == 1)
            {
                var std = new RenderPipeline.StandardRequest { destination = camTarget };
                if (RenderPipeline.SupportsRenderRequest(cam, std))
                {
                    RenderPipeline.SubmitRenderRequest(cam, std);
                    if (renderWay == 0) Debug.Log("[Repetición] Grabo la cámara (StandardRequest).");
                    renderWay = 1;
                    return true;
                }
            }
            if (renderWay == 0 || renderWay == 2)
            {
                var single = new UniversalRenderPipeline.SingleCameraRequest { destination = camTarget };
                if (RenderPipeline.SupportsRenderRequest(cam, single))
                {
                    RenderPipeline.SubmitRenderRequest(cam, single);
                    if (renderWay == 0) Debug.Log("[Repetición] Grabo la cámara (SingleCameraRequest).");
                    renderWay = 2;
                    return true;
                }
            }
            if (renderWay == 0 || renderWay == 3)
            {
                var prev = cam.targetTexture;
                try
                {
                    cam.targetTexture = camTarget;
                    cam.Render();
                }
                catch (System.Exception e)
                {
                    cam.targetTexture = prev;
                    Debug.Log($"[Repetición] Camera.Render falla: {e.Message}");
                    return false;
                }
                cam.targetTexture = prev;
                if (renderWay == 0) Debug.Log("[Repetición] Grabo la cámara (Camera.Render).");
                renderWay = 3;
                return true;
            }
            return false;
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: DeathReplay.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (state == State.Recording) return;
            var tm = NetworkTurnManager.Instance;
            if (tm == null) { End(); return; }
            if (build != null)
            {
                if (Time.unscaledTime <= hitAt) return;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                comic = build(); build = null;
                Debug.Log($"[Cómic] Dibujos listos en {sw.ElapsedMilliseconds} ms");
                return;
            }
            var cur = tm.CurrentRat;
            bool mine = !tm.InTransition.Value && !tm.GameEnded.Value && cur != null && cur.IsOwner;
            if (tm.InTransition.Value || (cur != null && cur.NetworkObjectId != turnOf)) turnOf = ulong.MaxValue;
            if (state == State.Waiting)
            {
                // Tu rata sigue disparando o conduciendo algo: mejor cuando termine
                if (mine && !cur.TurnEndingWithin(2.3f)) { if (Time.unscaledTime - hitAt > 15f) End(); return; }
                state = State.Playing;
                playT = 0f; lastT = -slow - 1f;
                lastReal = Time.unscaledTime;
                LastShown = comic.kind;
                Debug.Log($"[Cómic] {comic.kind} para {comic.victimName} ({comic.type}, TNT={bomb}), {Time.unscaledTime - hitAt:0.00} s después del golpe");
            }
            playT += Mathf.Min(0.1f, Time.unscaledTime - lastReal);   // un tirón no se come el golpe
            lastReal = Time.unscaledTime;
            float t = playT - slow;
            foreach (var (at, id, vol, pitch) in comic.Cues()) if (at > lastT && at <= t) Sfx.PlayPitched(id, vol, pitch);
            if (bomb && lastT < Shown && t >= Shown) Sfx.PlayPitched(Sfx.Id.BigExplosion, 0.6f, 0.8f);
            lastT = t;
            if (Input.GetKeyDown(KeyCode.G) && !saving) StartCoroutine(SaveGif());
            bool skip = playT > 1f && !Input.GetKeyDown(KeyCode.G) && (Input.anyKeyDown || Ratms.UI.Pad.AnyDown() != Ratms.UI.Pad.Btn.None);
            bool newTurn = mine && turnOf == ulong.MaxValue;   // ya te toca: fuera
            if (t >= Total || skip || newTurn) { End(); return; }
            Render(page, t);
        }

        private float Shown => ComicHit.Seconds(comic.kind);
        private float Total => Shown + Mathf.Max(0.3f, AfterSeconds - ComicHit.Used(comic.kind));

        /// <summary>Dibuja el instante <paramref name="t"/> (segundos desde el golpe) en <paramref name="to"/>.</summary>
        private void Render(RenderTexture to, float t)
        {
            ComicPen.Begin(to);
            if (t < Shown) comic.Draw(t, slow, this);
            else Show(ComicHit.Used(comic.kind) + t - Shown, 1f);
            ComicPen.End();
        }

        // ---------------- la película de fondo ----------------
        public Vector2 Victim { get; private set; }
        public float Px { get; private set; } = 1f;

        public void Show(float t, float zoom, int mode = ComicPen.Plain)
        {
            // Antes del golpe: se frena poco a poco hasta casi pararse. Después: a velocidad normal
            float at = t < 0f ? hitAt - 0.01f - Before * Mathf.Pow(Mathf.Clamp01(-t / slow), 1.7f) : hitAt + (bomb ? DeathBomb.Fuse + 0.04f : 0.03f) + t;
            var tex = FrameAt(at, out var next, out float blend, out int k);
            if (tex == null) { ComicPen.Sheet(Color.black); return; }
            float w = ComicPen.W, size = Mathf.Max(0.5f, camAt[k].z), u = 90f / size;   // u: unidades de viñeta por unidad del mundo
            Vector2 v = new(160f + (where.x - camAt[k].x) * u, 90f - (where.y - camAt[k].y) * u);
            Vector2 mid = Vector2.Lerp(new Vector2(160f, 90f), v, Mathf.Clamp01((zoom - 1f) * 1.2f));
            float hw = w * 0.5f / zoom, hh = 90f / zoom;
            mid.x = Mathf.Clamp(mid.x, ComicPen.L + hw, ComicPen.R - hw); mid.y = Mathf.Clamp(mid.y, hh, 180f - hh);
            var uv = new Rect((mid.x - hw - ComicPen.L) / w, 1f - (mid.y + hh) / 180f, 1f / zoom, 1f / zoom);
            ComicPen.Tex(tex, ComicPen.L, 0f, w, 180f, uv, mode);
            if (next != null && blend > 0.02f) ComicPen.Tex(next, ComicPen.L, 0f, w, 180f, uv, mode, blend);
            Victim = new Vector2(160f, 90f) + (v - mid) * zoom;
            Px = u * zoom / 48f;
        }

        private void End()
        {
            state = State.Recording;
            build = null;
            if (!saving) { comic?.Dispose(); comic = null; count = 0; }   // lo grabado ya no vale
        }

        /// <summary>SOLO PRUEBAS: el cómic que se está viendo, en el instante t.</summary>
        public static Texture2D TestShot(float t)
        {
            var me = instance;
            if (me == null || me.comic == null) return null;
            var rt = RenderTexture.GetTemporary(960, 540, 0, RenderTextureFormat.ARGB32);
            me.Render(rt, t);
            var was = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply();
            RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt);
            return tex;
        }
        /// <summary>SOLO PRUEBAS: deja el cómic quieto (para fotografiarlo) o lo suelta.</summary>
        public static void TestFreeze(bool on) { if (instance != null) { instance.enabled = !on; instance.lastReal = Time.unscaledTime; } }
        public static void TestEnd() { if (instance != null) instance.End(); }
        public static bool TestReady => instance != null && instance.comic != null && Time.unscaledTime - instance.hitAt > (instance.bomb ? DeathBomb.Fuse : 0f) + AfterSeconds + 0.1f;

        /// <summary>
        ///  Foto grabada más cercana (por detrás) al instante t, la SIGUIENTE y
        ///  cuánto falta para llegar a ella (0-1): se dibujan las dos fundidas.
        /// </summary>
        private RenderTexture FrameAt(float t, out RenderTexture next, out float blend, out int index)
        {
            RenderTexture best = null, first = null;
            float bestT = float.MinValue, firstT = float.MaxValue;
            next = null; blend = 0f; index = -1;
            float nextT = float.MaxValue;
            int bestK = -1, nextK = -1, firstK = -1;
            for (int i = 0; i < count; i++)
            {
                int k = (head - 1 - i + Frames) % Frames;
                float ft = times[k];
                if (ft <= t && ft > bestT) { bestT = ft; best = ring[k]; bestK = k; }
                if (ft > t && ft < nextT) { nextT = ft; next = ring[k]; nextK = k; }
                if (ft < firstT) { firstT = ft; first = ring[k]; firstK = k; }
            }
            if (best == null) { next = null; index = firstK; return first; }
            index = bestK;
            // Si hay un hueco grande (p. ej. HoldRecording de las pruebas), no fundir.
            // Y si la CÁMARA se movió mucho entre las dos (un corte, un zoom brusco),
            // fundirlas dejaría una imagen fantasma: entonces se pone la foto tal cual.
            bool similar = false;
            if (next != null && bestK >= 0 && nextK >= 0)
            {
                Vector3 a = camAt[bestK], b = camAt[nextK];
                float z = Mathf.Max(0.5f, a.z);
                similar = Vector2.Distance(a, b) < z * 0.02f && Mathf.Abs(a.z - b.z) < z * 0.02f;
            }
            if (next != null && similar && nextT - bestT < 3f / Fps) blend = Mathf.Clamp01((t - bestT) / (nextT - bestT));
            else next = null;
            return best;
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: DeathReplay.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (state != State.Playing) { DrawToast(); return; }
            GUI.depth = -50;   // por encima de todo (también del cartel de victoria)
            if (Event.current.type != EventType.Repaint || playT <= 0f) return;
            var c = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), page, ScaleMode.StretchToFill, false);
            TrenchGUI.Begin();
            var r = new Rect(TrenchGUI.VW - 474f, TrenchGUI.VH - 42f, 460f, 34f);
            Flat.Fill(r, new Color(0.1f, 0.09f, 0.14f, 0.6f));
            Flat.Txt(r, saving ? "Guardando GIF…" : "G: guardar GIF  ·  otra tecla: saltar", Flat.Body, 22, Flat.Cream, TextAnchor.MiddleCenter);
            GUI.color = c;
            TrenchGUI.End();
            DrawToast();
        }

        private void DrawToast()
        {
            if (string.IsNullOrEmpty(toast) || Time.unscaledTime > toastUntil) return;
            GUI.depth = -50;
            TrenchGUI.Begin();
            var c = GUI.color;
            var r = new Rect(TrenchGUI.VW * 0.5f - 520f, 96f, 1040f, 48f);
            TrenchGUI.Panel(r);
            Flat.Txt(new Rect(r.x + 16f, r.y, r.width - 32f, r.height), toast, Flat.Body, 26, Flat.Ink, TextAnchor.MiddleCenter);
            GUI.color = c;
            TrenchGUI.End();
        }

        // ------------------------------------------------------------
        //  0.34 — GUARDAR COMO GIF
        // ------------------------------------------------------------
        /// <summary>Para las pruebas: guarda la repetición que se está viendo.</summary>
        public static void SaveGifForTest() { if (instance != null && instance.state == State.Playing && !instance.saving) instance.StartCoroutine(instance.SaveGif()); }

        /// <summary>
        ///  Guarda el cómic entero en un GIF de 480 px a 20 fps: se vuelve a dibujar en pequeño (unas
        ///  pocas fotos por fotograma) y, en OTRO HILO, se codifica y se escribe a disco.
        /// </summary>
        private IEnumerator SaveGif()
        {
            saving = true;
            const int outW = 480;
            const float outStep = 0.05f;   // 20 fps
            float aspect = ring[0].width / (float)ring[0].height;
            int outH = Mathf.RoundToInt(outW / aspect) & ~1;

            // Lo grabado de después del golpe tiene que haber llegado
            while (Time.unscaledTime < hitAt + (bomb ? DeathBomb.Fuse : 0f) + AfterSeconds + 0.15f) yield return null;
            var data = new SortedDictionary<int, byte[]>();
            var temps = new List<RenderTexture>();
            int pending = 0, n = 0;
            for (float t = -slow; t < Total; t += outStep)
            {
                var small = RenderTexture.GetTemporary(outW, outH, 0, RenderTextureFormat.ARGB32);
                Render(small, t);
                temps.Add(small);
                int key = n++;
                pending++;
                UnityEngine.Rendering.AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, req =>
                {
                    pending--;
                    if (req.hasError) return;
                    var src = req.GetData<byte>();
                    var bytes = new byte[outW * outH * 4];
                    int row = outW * 4;
                    for (int y = 0; y < outH; y++) Unity.Collections.NativeArray<byte>.Copy(src, (outH - 1 - y) * row, bytes, y * row, row);
                    data[key] = bytes;
                });
                if (n % 3 == 0) yield return null;   // poco a poco: no congela el juego
            }
            float waitUntil = Time.unscaledTime + 5f;
            while (pending > 0 && Time.unscaledTime < waitUntil) yield return null;
            foreach (var r in temps) RenderTexture.ReleaseTemporary(r);
            if (state != State.Playing) { comic?.Dispose(); comic = null; count = 0; }   // se saltó mientras se guardaba

            string dir = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "Ratms Repeticiones");
            string path = System.IO.Path.Combine(dir, $"ratms_{System.DateTime.Now:yyyy-MM-dd_HH-mm-ss-fff}.gif");
            var frames = new List<byte[]>();
            frames.AddRange(data.Values);
            string error = null;
            var task = System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    System.IO.Directory.CreateDirectory(dir);
                    using var gif = new GifWriter(path, outW, outH);
                    foreach (var f in frames) gif.AddFrame(f, 5);
                }
                catch (System.Exception e) { error = e.Message; }
            });
            while (!task.IsCompleted) yield return null;
            saving = false;
            if (error == null && frames.Count > 0)
            {
                LastGifPath = path;
                Career.OnGifSaved();   // 0.35
                toast = Loc.F("Repetición guardada: {0}", path);
                Debug.Log($"[Repetición] GIF guardado ({frames.Count} fotogramas): {path}");
            }
            else
            {
                toast = Loc.T("No se pudo guardar la repetición.");
                Debug.LogWarning($"[Repetición] No se pudo guardar el GIF: {error ?? "sin fotogramas"}");
            }
            toastUntil = Time.unscaledTime + 6f;
        }
    }
}
