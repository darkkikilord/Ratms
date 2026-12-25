using System.Collections.Generic;
using System.Linq;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.20 — EL CARGUERO: un solo avión para todo el mundo, con las banderas de los equipos a remolque. Cruza el
    ///  mapa y cada cual salta cuando quiere: online, cada jugador suelta a las suyas a su aire; en el mismo PC, ESPACIO
    ///  suelta a la siguiente (un equipo cada vez) y se puede volver a saltar sin esperar a que aterrice la anterior.
    ///  (Antes cada equipo tenía su avioneta y en un PC iban de una en una: se hacía cola.)
    /// </summary>
    public class DropPlane : MonoBehaviour
    {
        /// <summary>La rata que se está guiando en este PC.</summary>
        public static NetworkPlayerMovement Steering { get; private set; }
        public static readonly List<DropPlane> All = new();
        private const float Size = 1.55f; private const int MaxFlags = 6;
        private int dir; private double start; private float seconds, x0, x1, alt, nextJump, nextPuff, nextDrone; private bool boarded;
        private readonly List<NetworkPlayerMovement> queue = new(); private readonly List<NetworkPlayerMovement> mine = new();
        private SpriteRenderer body, prop; private readonly List<(SpriteRenderer[] cloth, LineRenderer rope)> flags = new();
        /// <summary>SOLO PRUEBAS: salta sola en estos puntos (0..1 del recorrido).</summary>
        public static float[] TestJumps;

        public float Speed => (x1 - x0) / seconds;
        public float K => (float)((NetworkManager.Singleton.ServerTime.Time - start) / seconds);
        public Vector2 Position => new(Mathf.LerpUnclamped(x0, x1, K), alt + Mathf.Sin(Time.time * 1.7f) * 0.18f);
        /// <summary>El portón: de ahí salen.</summary>
        public Vector2 Door => Position + new Vector2(dir * -8f, -3f) * (Size / 32f);
        public int Waiting => queue.Count;

        public static void Launch(double start, float seconds, bool right)
        {
            var land = DestructibleTerrain.First; if (land == null) return;
            var p = new GameObject("Carguero").AddComponent<DropPlane>(); p.dir = right ? 1 : -1; p.start = start; p.seconds = seconds;
            float l = land.transform.position.x, r = l + land.WorldSize.x; p.x0 = right ? l - 9f : r + 9f; p.x1 = right ? r + 9f : l - 9f;
            // Bien por encima de lo más alto del mapa: hay que tener caída para dirigirla
            float top = land.transform.position.y; for (float x = l + 1f; x < r; x += 0.75f) top = Mathf.Max(top, Weather050.GroundBelow(x, land));
            p.alt = Mathf.Max(top + 9f, land.transform.position.y + land.WorldSize.y * 0.75f);
            p.Build(); All.Add(p);
        }

        private static List<int> Teams() => NetworkPlayerMovement.All.Where(m => m != null && m.IsSpawned && !m.IsTestDummy && m.TeamIndex.Value >= 0).Select(m => m.TeamIndex.Value).Distinct().OrderBy(t => t).ToList();

        private void Build()
        {
            body = gameObject.AddComponent<SpriteRenderer>(); body.sprite = WeaponArt.Cargo(); body.sortingOrder = 80;
            transform.localScale = new Vector3(dir * Size, Size, 1f); transform.position = Position;
            prop = new GameObject("Helice").AddComponent<SpriteRenderer>(); prop.transform.SetParent(transform, false); prop.transform.localPosition = new Vector3(37.5f, 20f, 0f) / 32f; prop.sortingOrder = 81;
            foreach (int team in Teams())
            {
                FlagPoles.Pull(team); if (flags.Count >= MaxFlags) continue;
                var cloth = new SpriteRenderer[9]; var t = TeamFlag.Tex(team); int w = TeamFlag.W / cloth.Length;
                for (int i = 0; i < cloth.Length; i++) { cloth[i] = new GameObject("Bandera").AddComponent<SpriteRenderer>(); cloth[i].sprite = Sprite.Create(t, new Rect(i * w, 0, w, TeamFlag.H), new Vector2(0f, 0.5f), 10f); cloth[i].sortingOrder = 78; }
                var rope = new GameObject("Cuerda").AddComponent<LineRenderer>(); rope.material = new Material(Shader.Find("Sprites/Default")); rope.widthMultiplier = 0.05f; rope.positionCount = 2;
                rope.startColor = rope.endColor = new Color(0.12f, 0.1f, 0.12f); rope.sortingOrder = 77; flags.Add((cloth, rope));
            }
        }

        private void OnDestroy()
        {
            All.Remove(this);
            foreach (var (cloth, rope) in flags)
            {
                foreach (var c in cloth) if (c != null) { if (c.sprite != null) Destroy(c.sprite); Destroy(c.gameObject); }
                if (rope != null) { Destroy(rope.material); Destroy(rope.gameObject); }
            }
            if (All.Count == 0) Steering = null;
        }

        private void Board()
        {
            boarded = true;
            // Una de cada equipo, por turnos: así en el mismo PC nadie espera a que salte entero el de delante
            var groups = NetworkPlayerMovement.All.Where(m => m != null && m.IsSpawned && m.IsOwner && !m.IsTestDummy && !m.Health.IsDead.Value)
                .GroupBy(m => m.TeamIndex.Value).OrderBy(g => g.Key).Select(g => g.OrderBy(m => m.NetworkObjectId).ToList()).ToList();
            for (int i = 0; groups.Any(g => i < g.Count); i++) foreach (var g in groups) if (i < g.Count) mine.Add(g[i]);
            foreach (var m in mine) { m.DropBoard(this); queue.Add(m); }
            if (queue.Count > 0) Watch();
        }

        private void Watch() => CameraFollow.Instance?.FollowTransform(transform, seconds + 1f, 3f);

        private void Jump()
        {
            var m = queue[0]; queue.RemoveAt(0); if (m == null) return;
            m.DropJump(); Steer(m); nextJump = Time.time + 0.3f; Sfx.Play(Sfx.Id.Jump, 0.8f); RatVoice.Say(m, RatVoice.Kind.Panic);
        }

        private static void Steer(NetworkPlayerMovement m) { Steering = m; if (m != null) CameraFollow.Instance?.FollowTransform(m.transform, 14f, 1.8f); }

        private void Update()
        {
            float k = K; bool flying = false; foreach (var m in mine) if (m != null && m.Drop.Value != 0) { flying = true; break; }
            if (k > 1.05f && queue.Count == 0 && !flying || k * seconds > seconds + 24f) { foreach (var m in queue) if (m != null) m.DropGiveUp(); Destroy(gameObject); return; }
            if (!boarded && k >= 0f) Board();
            Vector2 p = Position; transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.9f) * 1.8f)); prop.sprite = WeaponArt.Prop((int)(Time.time * 32f) % 3);
            for (int i = 0; i < flags.Count; i++) Drag(p, i);
            if (k is > 0f and < 1.05f && Time.time >= nextPuff) { nextPuff = Time.time + 0.06f; Fx.TrailPuff(p + new Vector2(dir * -12f, 15f) * (Size / 32f)); }   // el motor tose humo
            if (k is > 0f and < 1f && Time.time >= nextDrone) { nextDrone = Time.time + 1.6f; Sfx.PlayPitched(Sfx.Id.Plane, 0.45f, 0.72f); }
            if (mine.Count == 0) return;

            // Solo sobre el mapa; las que no se deciden, van cayendo solas al final
            float inMap = 9f / Mathf.Abs(x1 - x0) + 0.03f; bool over = k > inMap && k < 1f - inMap;
            bool press = TestJumps == null && (Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.Fire) || Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.Jump));
            if (press && Steering != null && Steering.Drop.Value == (byte)NetworkPlayerMovement.DropPhase.Diving) { Steering.DropOpen(); press = false; }   // primero, la lona
            if (queue.Count > 0 && Time.time >= nextJump)
            {
                int gone = mine.Count - queue.Count; bool forced = k > 1f - inMap - queue.Count * 0.035f;
                if (TestJumps != null) press = gone < TestJumps.Length && k >= TestJumps[gone];
                if (over && press || forced) Jump();
            }
            // Cuando la que se guía ya ha caído: a por otra de las mías que siga en el aire y, si no, al avión
            if (Steering != null && Steering.Drop.Value == 0 && mine.Contains(Steering))
            {
                NetworkPlayerMovement other = null; foreach (var m in mine) if (m != null && m.Drop.Value >= (byte)NetworkPlayerMovement.DropPhase.Falling) other = m;
                if (other != null) Steer(other); else { Steering = null; if (queue.Count > 0) Watch(); }
            }
        }

        /// <summary>Las banderas van detrás, en fila y ondeando.</summary>
        private void Drag(Vector2 p, int n)
        {
            var (cloth, rope) = flags[n]; float step = TeamFlag.W / (float)cloth.Length / 10f, len = step * cloth.Length, gap = 0.55f;
            Vector2 tail = p + new Vector2(-dir * (74f * Size / 32f + n * (len + gap)), 0.1f);
            rope.SetPosition(0, tail + new Vector2(0f, n == 0 ? 0f : Wave(8, n - 1))); rope.SetPosition(1, tail + new Vector2(-dir * gap, Wave(0, n)));
            for (int i = 0; i < cloth.Length; i++)
            {
                // La tela se lee siempre de izquierda a derecha, vuele hacia donde vuele
                float left = dir > 0 ? tail.x - gap - len + i * step : tail.x + gap + i * step; int far = dir > 0 ? cloth.Length - 1 - i : i;
                cloth[i].transform.position = new Vector3(left, tail.y + Wave(far, n), 0f); cloth[i].transform.localScale = new Vector3(1.03f, 1f, 1f);
                float s = 1f - 0.18f * Mathf.Clamp01(Mathf.Sin(Time.time * 9f - (far + n * 9) * 0.8f + 1.2f)); cloth[i].color = new Color(s, s, s);
            }
            static float Wave(int i, int n) => Mathf.Sin(Time.time * 9f - (i + n * 9) * 0.8f) * 0.024f * (i + 1 + n * 3);
        }

        private string cardText; private (string, int, int, bool) cardKey;
        private void OnGUI()
        {
            if (mine.Count == 0 || K < 0f || Event.current.type != EventType.Repaint) return;
            int phase = Steering != null && mine.Contains(Steering) ? Steering.Drop.Value : 0;
            if (queue.Count == 0 && phase == 0) return;
            var who = queue.Count > 0 ? queue[0] : null; string next = who != null ? who.RatName.Value.ToString() : "";
            var key = (next, queue.Count, phase, Ratms.UI.Loc.English);
            if (cardText == null || !key.Equals(cardKey))
            {
                cardKey = key;
                cardText = phase == (byte)NetworkPlayerMovement.DropPhase.Diving ? Ratms.UI.Loc.T("ESPACIO: abre la lona") : queue.Count > 0 ? Ratms.UI.Loc.F("ESPACIO: suelta a {0}", next) : Ratms.UI.Loc.T("¡Todas abajo!");
                if (queue.Count > 1) cardText += $"  ({queue.Count})";
            }
            string help = phase == 0 ? "Elige bien el sitio: luego la guías con A y D" : "A y D la guían · S: más deprisa";
            Ratms.UI.TrenchGUI.Begin(1440f, 1080f); float vw = Ratms.UI.TrenchGUI.VW, w = 520f, h = 104f;
            var r = new Rect(28f, 1080f - h - 34f, w, h);   // en una esquina: arriba tapaba el avión y en el centro, el sitio donde quieres caer
            int team = phase != 0 ? Steering.TeamIndex.Value : who != null ? who.TeamIndex.Value : 0;
            Ratms.UI.Flat.Fill(new Rect(r.x + 6f, r.y + 6f, w, h), new Color(0f, 0f, 0f, 0.35f)); Ratms.UI.Flat.Fill(r, Ratms.UI.Flat.Cream); Ratms.UI.Flat.Fill(new Rect(r.x, r.y, w, 8f), RatAppearance.ColorForTeam(Mathf.Max(0, team)));
            Ratms.UI.Flat.Txt(new Rect(r.x + 20f, r.y + 10f, w - 40f, 52f), cardText, Ratms.UI.Flat.Heavy, 36, Ratms.UI.Flat.Ink, TextAnchor.MiddleCenter);
            Ratms.UI.Flat.Txt(new Rect(r.x + 20f, r.y + 62f, w - 40f, 34f), help, Ratms.UI.Flat.Body, 25, phase != 0 ? Ratms.UI.Flat.Red : Ratms.UI.Flat.Ink, TextAnchor.MiddleCenter);
            Ratms.UI.TrenchGUI.End();
        }
    }

    /// <summary>La lona del paracaídas: la bandera del equipo en forma de cúpula, con sus cuerdas.</summary>
    public class Canopy : MonoBehaviour
    {
        private SpriteRenderer sr; private Vector2 last; private float tilt, born, fold = -1f;
        public static Canopy Open(int team) { var c = new GameObject("Lona").AddComponent<Canopy>(); c.sr = c.gameObject.AddComponent<SpriteRenderer>(); c.sr.sprite = Art(team); c.sr.sortingOrder = 56; GameLights.Light(c.sr); c.born = Time.time; c.transform.localScale = Vector3.zero; return c; }

        public void Hang(Vector2 rat)
        {
            float vx = Time.deltaTime > 0f && last != Vector2.zero ? (rat.x - last.x) / Time.deltaTime : 0f; last = rat;
            tilt = Mathf.Lerp(tilt, Mathf.Clamp(-vx * 3.2f, -26f, 26f) + Mathf.Sin(Time.time * 2.6f) * 4f, 1f - Mathf.Exp(-6f * Time.deltaTime));
            float k = Mathf.Clamp01((Time.time - born) / 0.28f), pop = k < 1f ? k * (1.35f - 0.35f * k) : 1f; transform.localScale = new Vector3(pop, 0.4f + 0.6f * pop, 1f);
            transform.SetPositionAndRotation(rat + Vector2.up * 0.12f, Quaternion.Euler(0f, 0f, tilt));
        }
        public void Fold() => fold = Time.time;
        private Transform under; private float drape = -1f, footY; private Sprite cloth; private void OnDestroy() { if (cloth != null) Destroy(cloth); }
        /// <summary>0.99.27: al posarse, la lona se le cae encima y la tapa un momento.</summary>
        public void Drape(Transform rat, float foot)
        {
            under = rat; footY = foot; drape = Time.time; const int cut = 32; var t = sr.sprite.texture; if (t == null) return;   // solo la tela, sin cuerdas
            cloth = Sprite.Create(t, new Rect(0, cut, t.width, t.height - cut), new Vector2(0.5f, 0f), 24f); sr.sprite = cloth;
        }
        private void Update()
        {
            if (drape >= 0f)
            {
                float d = Time.time - drape, down = Mathf.Clamp01(d / 0.22f), off = Mathf.Clamp01((d - 0.95f) / 0.4f); if (d > 1.4f || under == null) { Destroy(gameObject); return; }
                float w = Mathf.Sin(d * 17f) * 0.06f * (1f - off); transform.localScale = new Vector3(0.8f - 0.12f * down + w, Mathf.Lerp(1f, 0.92f, down * down) - w - 0.55f * off, 1f);
                transform.SetPositionAndRotation((Vector2)under.position + new Vector2(off * 0.9f, footY + Mathf.Lerp(1.5f, -0.04f, down * down) + 0.1f * off), Quaternion.Euler(0f, 0f, Mathf.Lerp(tilt, 0f, down) - 24f * off)); sr.color = new Color(1f, 1f, 1f, 1f - off); return;
            }
            if (fold < 0f) { if (Time.time - born > 30f) Destroy(gameObject); return; }
            float k = (Time.time - fold) / 0.9f; if (k >= 1f) { Destroy(gameObject); return; }
            transform.localScale = new Vector3(1f + k * 0.35f, Mathf.Max(0.05f, 1f - k * 1.3f), 1f); transform.position += new Vector3(0.6f * Time.deltaTime, 0f, 0f); sr.color = new Color(1f, 1f, 1f, k < 0.6f ? 1f : (1f - k) / 0.4f);
        }

        private static readonly Dictionary<(int, int), Sprite> arts = new();
        private static Sprite Art(int team)
        {
            var key = (team, TeamFlag.Version); if (arts.TryGetValue(key, out var s) && s != null) return s;
            foreach (var o in arts.Values) if (o != null) { Destroy(o.texture); Destroy(o); } arts.Clear();
            const int W = 54, H = 58, Dome = 26, Base = H - Dome; var px = new Color32[W * H]; var flag = TeamFlag.Of(team); Color32 back = RatAppearance.ColorForTeam(Mathf.Max(0, team)), ink = new(26, 24, 35, 255), cord = new(222, 212, 186, 255);
            // Cuerdas: de seis puntos de la lona a los hombros
            for (int i = 0; i < 6; i++) { float x = 3 + i * (W - 7) / 5f; for (int y = 0; y < Base + 2; y++) px[y * W + Mathf.RoundToInt(Mathf.Lerp(W * 0.5f, x, y / (float)(Base + 1)))] = i is 0 or 5 ? ink : cord; }
            bool In(int x, int y) { float u = (x + 0.5f - W * 0.5f) / (W * 0.5f - 1f), v = (y - Base) / (float)(Dome - 1); if (v < 0f || u * u + v * v > 1f) return false; float g = Mathf.Repeat((u + 1f) * 3f, 1f) * 2f - 1f; return y - Base >= (1f - g * g) * 3.2f; }   // por abajo, a gajos
            for (int y = Base; y < H; y++) for (int x = 0; x < W; x++)
                {
                    if (!In(x, y)) continue;
                    if (!In(x - 1, y) || !In(x + 1, y) || !In(x, y + 1) || !In(x, y - 1)) { px[y * W + x] = ink; continue; }
                    byte c = flag[Mathf.Clamp((y - Base) * TeamFlag.H / Dome, 0, TeamFlag.H - 1) * TeamFlag.W + Mathf.Clamp(x * TeamFlag.W / W, 0, TeamFlag.W - 1)]; Color col = c == 0 ? back : CustomRatArt.Palette[c]; col.a = 1f;
                    float rib = Mathf.Repeat((x + 0.5f - 1f) / (W - 2f) * 6f, 1f), shade = 1f - 0.28f * Mathf.Abs(rib - 0.42f) * 2f * 0.8f - (x > W * 0.72f ? 0.12f : 0f) + (y > H - 7 ? 0.06f : 0f);
                    px[y * W + x] = new Color(col.r * shade, col.g * shade, col.b * shade, 1f);
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave }; t.SetPixels32(px); t.Apply(false);
            return arts[key] = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 24f);
        }
    }
}
