using System.Collections;
using System.Collections.Generic;
using Ratms.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — GOLPE DE CÓMIC cuando muere una rata.
    ///
    ///  0.99.13 (Lucy: «se pisan el cómic y la killcam, no da tiempo a ver ninguno, y se ve mal»):
    ///  ya NO se graba vídeo ni se vuelve atrás. Una cosa detrás de otra:
    ///   1. En el fotograma del golpe se hacen dos FOTOS de la cámara, al doble de la pantalla:
    ///      con la rata todavía entera y sin ella (<see cref="Snap"/>). La imagen se congela ahí.
    ///   2. Sale el cómic (<see cref="ComicHit"/>: once, al azar, el mismo en todos los PCs).
    ///   3. Vuelta al directo, y ENTONCES revienta la rata: su muerte espera a que acabe el cómic
    ///      (<see cref="Hold"/>; el TNT, <see cref="FuseFor"/>).
    ///  La muerte que decide la partida no lleva cómic: es la cámara lenta de <see cref="FinalCut"/>.
    ///
    ///  Empieza al momento; pero si la rata del turno es tuya y sigue a lo suyo (ráfagas, el
    ///  helicóptero, el gusano), espera a que acabe para no taparte. El servidor alarga la
    ///  transición lo justo (NetworkTurnManager.Comic.cs). Se salta MANTENIENDO espacio (antes
    ///  cualquier tecla lo cortaba sin querer) y G lo guarda como GIF en Documentos\Ratms Repeticiones.
    ///  Se apaga en Opciones (<c>opt_slowmo</c>) y en las pruebas automáticas (salvo <c>-autoTestSlowmo</c>).
    /// </summary>
    public class DeathReplay : MonoBehaviour, ComicHit.IFilm
    {
        /// <summary>Lo que se ve de la imagen congelada antes del cómic (algunos cuentan ya algo ahí).</summary>
        public static float Lead(byte comic) => comic is ComicHit.Page or ComicHit.Thought ? 1.15f : comic == ComicHit.Shadows ? 0.95f : 0.5f;
        /// <summary>Lo que dura todo (segundos reales).</summary>
        public static float Length(byte comic) => ComicHit.IsAgain(comic) ? Length((byte)(comic - ComicHit.Again)) / ComicHit.AgainSpeed : comic >= ComicHit.Count ? 0f : Lead(comic) + ComicHit.Seconds(comic);
        /// <summary>Lo que se deja ver de la rata reventando, ya en directo, antes del turno siguiente.</summary>
        public const float Aftermath = 1.5f;
        private const float FadeOut = 0.18f, HoldToSkip = 0.35f;

        /// <summary>Capa de los letreros del mundo (daño, frases, nombre y vida): se ven en el juego, pero no se graban.</summary>
        public const int LabelLayer = 1;   // TransparentFX

        private static DeathReplay instance;
        public static bool Playing => instance != null && instance.state == State.Playing;
        /// <summary>Para las pruebas: ¿hay un cómic esperando a que acabe el turno?</summary>
        public static bool HasPending => instance != null && instance.state == State.Waiting;
        /// <summary>Para las pruebas: el último cómic que ha salido entero o a medias (o None).</summary>
        public static byte LastShown { get; private set; } = ComicHit.None;

        private enum State { Idle, Waiting, Playing }
        private State state;

        /// <summary>Las dos fotos del golpe: con la rata y sin ella.</summary>
        private RenderTexture whole, gone;
        private Vector3 camAt;   // desde dónde se hicieron (x, y, zoom)
        private bool cameraFails;

        // El golpe que se está contando
        private ComicHit comic;
        private float hitAt, slow, playT, lastT, lastReal, skipHeld = -1f;   // playT: segundos desde que empezó
        private Vector2 where; private float speed = 1f;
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

        /// <summary>Muertes que esperan a que acabe el cómic para verse.</summary>
        private readonly List<System.Action> held = new();
        private bool releasing;

        public static void Ensure()
        {
            if (instance != null || !SlowMotion.Enabled) return;
            instance = new GameObject("Repeticion").AddComponent<DeathReplay>();
        }

        /// <summary>
        ///  (Todos los PCs) La rata <paramref name="h"/> acaba de morir a manos de <paramref name="by"/>.
        ///  <paramref name="kind"/> = el cómic que ha elegido el servidor (None = sin cómic).
        /// </summary>
        public static void NoteDeath(NetworkHealth h, NetworkPlayerMovement by, DamageType type, byte kind)
        {
            if (kind == ComicHit.Final)
            {
                if (instance != null && instance.state != State.Idle) instance.End();
                FinalCut.Begin(h.BodyCenter);
                return;
            }
            bool again = ComicHit.IsAgain(kind); if (again) kind -= ComicHit.Again;
            if (kind >= ComicHit.Count || !SlowMotion.Enabled || !ComicPen.Ready) return;
            Ensure();
            var me = instance;
            var look = h.GetComponent<RatAppearance>();
            if (me == null || look == null || me.state != State.Idle || me.saving) return;
            var mv = h.GetComponent<NetworkPlayerMovement>();
            if (by == mv) by = null;
            me.speed = again ? ComicHit.AgainSpeed : 1f;
            // Se apunta todo ya: la rata se apaga en este mismo fotograma
            var c = new ComicHit
            {
                kind = ComicHit.ForThisPc(kind), type = type, seed = (int)(h.NetworkObjectId * 7 + kind),
                words = GhostLife.LineOf(mv, TeamFlag.Death),   // 1.0: lo que su dueño ha escrito
                victimName = mv != null ? mv.FullName : "", victimRight = mv == null || mv.FacingRight,
            };
            RatLook vl = look.Look; RatStyle vs = look.Style; Color32 vt = look.Team; int wound = look.WoundLevel; RatMarks inj = h.Marks;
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
            me.slow = Lead(c.kind);
            if (!me.Snap(ref me.whole, first: true)) { me.build = null; return; }
            me.skipHeld = -1f;
            me.state = State.Waiting;
        }

        /// <summary>
        ///  Hay un cómic a punto de salir: la muerte (<paramref name="show"/>) espera a que acabe.
        ///  false = no hay cómic (o su dueño lo verá más tarde): que se vea ya.
        /// </summary>
        public static bool Hold(System.Action show)
        {
            var me = instance;
            if (me == null || me.state == State.Idle || me.releasing || (me.state == State.Waiting && Time.unscaledTime - me.hitAt > 0.1f)) return false;
            me.held.Add(show);
            return true;
        }

        /// <summary>¿Hay un cómic en marcha (o a punto)? La cámara ya está cogida: nadie más la mueve.</summary>
        public static bool OwnsCamera => instance != null && instance.state != State.Idle;

        private void Release()
        {
            if (held.Count == 0) return;
            releasing = true;
            foreach (var show in held) { try { show(); } catch (System.Exception e) { Debug.LogException(e); } }
            held.Clear();
            releasing = false;
        }

        /// <summary>Mecha del TNT de quien acaba de morir: que reviente al volver del cómic, no debajo.</summary>
        public static float FuseFor(float comicLeft) => comicLeft > 0f ? Mathf.Max(DeathBomb.Fuse, comicLeft + 0.35f) : DeathBomb.Fuse;

        private void OnDestroy()
        {
            foreach (var r in new[] { whole, gone, page }) if (r != null) r.Release();
            comic?.Dispose();
            if (instance == this) instance = null;
        }

        /// <summary>
        ///  Foto de la cámara del juego (sin HUD ni letreros) al DOBLE de la pantalla, hasta 4K: el cómic
        ///  se acerca a la víctima unas dos veces y así sigue nítida. Si la víctima cae fuera de la
        ///  imagen (la cámara seguía al proyectil), la foto se centra en ella.
        /// </summary>
        private bool Snap(ref RenderTexture to, bool first)
        {
            var cam = Camera.main;
            if (cam == null || cameraFails) return false;
            using var perf = Ratms.World.PerfProbe.Time("Cómic: foto del golpe");
            int w = Mathf.Min(3840, Screen.width * 2), h = Mathf.RoundToInt(w * (float)Screen.height / Mathf.Max(1, Screen.width));
            if (to == null || to.width != w || to.height != h)
            {
                if (to != null) to.Release();
                to = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear };
                to.Create();
            }
            var tr = cam.transform;
            Vector3 was = tr.position; float zoom = cam.orthographicSize; int mask = cam.cullingMask;
            if (first)
            {
                camAt = new Vector3(was.x, was.y, Mathf.Min(zoom, 9f));
                float hh = camAt.z * 0.55f, hw = camAt.z * cam.aspect * 0.55f;
                camAt.x = Mathf.Clamp(camAt.x, where.x - hw, where.x + hw); camAt.y = Mathf.Clamp(camAt.y, where.y - hh, where.y + hh);
            }
            tr.position = new Vector3(camAt.x, camAt.y, was.z);
            cam.orthographicSize = camAt.z;
            cam.cullingMask = mask & ~(1 << LabelLayer);
            bool ok = RenderCamera(cam, to);
            cam.cullingMask = mask; cam.orthographicSize = zoom; tr.position = was;
            if (!ok) { cameraFails = true; Debug.LogWarning("[Cómic] La cámara no admite fotos: sin cómics."); }
            return ok;
        }

        /// <summary>0 = aún no se sabe, 1 = StandardRequest, 2 = SingleCameraRequest, 3 = Camera.Render.</summary>
        private static int renderWay;

        /// <summary>1.0: foto de la cámara para otros (el Queso Diario).</summary>
        public static bool PhotoOf(Camera cam, RenderTexture to) => RenderCamera(cam, to);

        /// <summary>
        ///  Pinta la cámara en <paramref name="to"/>. Prueba las formas que tiene
        ///  URP (según versión y renderer, unas valen y otras no) y se queda con
        ///  la primera que funcione.
        /// </summary>
        private static bool RenderCamera(Camera cam, RenderTexture to)
        {
            if (renderWay == 0 || renderWay == 1)
            {
                var std = new RenderPipeline.StandardRequest { destination = to };
                if (RenderPipeline.SupportsRenderRequest(cam, std))
                {
                    RenderPipeline.SubmitRenderRequest(cam, std);
                    if (renderWay == 0) Debug.Log("[Cómic] Foto de la cámara (StandardRequest).");
                    renderWay = 1;
                    return true;
                }
            }
            if (renderWay == 0 || renderWay == 2)
            {
                var single = new UniversalRenderPipeline.SingleCameraRequest { destination = to };
                if (RenderPipeline.SupportsRenderRequest(cam, single))
                {
                    RenderPipeline.SubmitRenderRequest(cam, single);
                    if (renderWay == 0) Debug.Log("[Cómic] Foto de la cámara (SingleCameraRequest).");
                    renderWay = 2;
                    return true;
                }
            }
            if (renderWay == 0 || renderWay == 3)
            {
                var prev = cam.targetTexture;
                try
                {
                    cam.targetTexture = to;
                    cam.Render();
                }
                catch (System.Exception e)
                {
                    cam.targetTexture = prev;
                    Debug.Log($"[Repetición] Camera.Render falla: {e.Message}");
                    return false;
                }
                cam.targetTexture = prev;
                if (renderWay == 0) Debug.Log("[Cómic] Foto de la cámara (Camera.Render).");
                renderWay = 3;
                return true;
            }
            return false;
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: DeathReplay.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (state == State.Idle) return;
            var tm = NetworkTurnManager.Instance;
            if (tm == null) { End(); return; }
            if (build != null)
            {
                if (Time.unscaledTime <= hitAt) return;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                comic = build(); build = null;
                Snap(ref gone, first: false);   // la misma foto, ya sin la rata
                Debug.Log($"[Cómic] Dibujos listos en {sw.ElapsedMilliseconds} ms");
                return;
            }
            var cur = tm.CurrentRat;
            bool mine = !tm.InTransition.Value && !tm.GameEnded.Value && cur != null && cur.IsOwner;
            if (tm.InTransition.Value || (cur != null && cur.NetworkObjectId != turnOf)) turnOf = ulong.MaxValue;
            if (state == State.Waiting)
            {
                // Tu rata sigue disparando o conduciendo algo: mejor cuando termine
                if (mine && !cur.TurnEndingWithin(2.3f)) { Release(); if (Time.unscaledTime - hitAt > 15f) End(); return; }
                state = State.Playing;
                playT = 0f; lastT = -slow - 1f;
                lastReal = Time.unscaledTime;
                LastShown = comic.kind;
                CameraFollow.Instance?.FocusOnImpact(where, (Total + slow) / speed + Aftermath);   // al volver, la cámara ya está allí
                Debug.Log($"[Cómic] {comic.kind} para {comic.victimName} ({comic.type}), {Time.unscaledTime - hitAt:0.00} s después del golpe, foto de {whole.width}×{whole.height}");
            }
            playT += Mathf.Min(0.1f, Time.unscaledTime - lastReal) * speed;   // un tirón no se come el golpe
            lastReal = Time.unscaledTime;
            float t = playT - slow;
            foreach (var (at, id, vol, pitch) in comic.Cues()) if (at > lastT && at <= t) Sfx.PlayPitched(id, vol, pitch);
            lastT = t;
            if (Input.GetKeyDown(KeyCode.G) && !saving) StartCoroutine(SaveGif());
            // Mantener espacio (o el botón de abajo del mando), pulsado ya con el cómic en pantalla
            bool down = Input.GetKeyDown(KeyCode.Space) || Ratms.UI.Pad.Down(Ratms.UI.Pad.Btn.South), on = Input.GetKey(KeyCode.Space) || Ratms.UI.Pad.Held(Ratms.UI.Pad.Btn.South);
            if (down && !ChatSystem.Typing) skipHeld = 0f;
            else if (!on) skipHeld = -1f;
            else if (skipHeld >= 0f) skipHeld += Time.unscaledDeltaTime;
            bool skip = skipHeld >= HoldToSkip;
            bool newTurn = mine && turnOf == ulong.MaxValue;   // ya te toca: fuera
            if (t >= Total || skip || newTurn) { End(); return; }
            int ph = Mathf.Clamp(Screen.height, 1080, 2160), pw = Mathf.RoundToInt(ph * Mathf.Max(1f, (float)Screen.width / Screen.height));
            if (page == null || page.height != ph || page.width != pw)
            {
                if (page != null) page.Release();
                page = new RenderTexture(pw, ph, 0, RenderTextureFormat.ARGB32);   // a la resolución de la pantalla (antes, siempre 1080)
                page.Create();
            }
            Render(page, t);
        }

        private float Shown => ComicHit.Seconds(comic.kind);
        private float Total => Shown;

        /// <summary>Dibuja el instante <paramref name="t"/> (segundos desde el golpe) en <paramref name="to"/>.</summary>
        private void Render(RenderTexture to, float t)
        {
            ComicPen.Begin(to);
            comic.Draw(Mathf.Min(t, Shown - 0.001f), slow, this);
            ComicPen.End();
        }

        // ---------------- la película de fondo ----------------
        public Vector2 Victim { get; private set; }
        public float Px { get; private set; } = 1f;

        public void Show(float t, float zoom, int mode = ComicPen.Plain)
        {
            var tex = t < 0f || gone == null ? whole : gone;
            if (tex == null) { ComicPen.Sheet(Color.black); return; }
            float w = ComicPen.W, size = Mathf.Max(0.5f, camAt.z), u = 90f / size;   // u: unidades de viñeta por unidad del mundo
            Vector2 v = new(160f + (where.x - camAt.x) * u, 90f - (where.y - camAt.y) * u);
            Vector2 mid = Vector2.Lerp(new Vector2(160f, 90f), v, Mathf.Clamp01((zoom - 1f) * 1.2f));
            float hw = w * 0.5f / zoom, hh = 90f / zoom;
            mid.x = Mathf.Clamp(mid.x, ComicPen.L + hw, ComicPen.R - hw); mid.y = Mathf.Clamp(mid.y, hh, 180f - hh);
            var uv = new Rect((mid.x - hw - ComicPen.L) / w, 1f - (mid.y + hh) / 180f, 1f / zoom, 1f / zoom);
            ComicPen.Tex(tex, ComicPen.L, 0f, w, 180f, uv, mode);
            Victim = new Vector2(160f, 90f) + (v - mid) * zoom;
            Px = u * zoom / 48f;
        }

        private void End()
        {
            state = State.Idle;
            build = null;
            if (!saving) { comic?.Dispose(); comic = null; }
            Release();   // ahora sí: que reviente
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
        public static bool TestReady => instance != null && instance.comic != null;
        /// <summary>SOLO PRUEBAS: tamaño de la foto y si ya no queda ninguna muerte esperando.</summary>
        public static (int w, int h, int held) TestInfo => instance == null || instance.whole == null ? (0, 0, 0) : (instance.whole.width, instance.whole.height, instance.held.Count);

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: DeathReplay.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (state != State.Playing) { DrawToast(); return; }
            GUI.depth = -50;   // por encima de todo (también del cartel de victoria)
            if (Event.current.type != EventType.Repaint || playT <= 0f || page == null) return;
            var c = GUI.color;
            float left = Total + slow - playT;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / FadeOut));   // se funde con el directo
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), page, ScaleMode.StretchToFill, left < FadeOut);
            TrenchGUI.Begin();
            var r = new Rect(TrenchGUI.VW - 474f, TrenchGUI.VH - 42f, 460f, 34f);
            Flat.Fill(r, new Color(0.1f, 0.09f, 0.14f, 0.6f));
            if (skipHeld > 0f) Flat.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(skipHeld / HoldToSkip), r.height), Flat.Red);
            Flat.Txt(r, saving ? "Guardando GIF…" : "G: guardar GIF  ·  mantén ESPACIO: saltar", Flat.Body, 22, Flat.Cream, TextAnchor.MiddleCenter);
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
            float aspect = whole.width / (float)whole.height;
            int outH = Mathf.RoundToInt(outW / aspect) & ~1;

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
            if (state != State.Playing) { comic?.Dispose(); comic = null; }   // se saltó mientras se guardaba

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
