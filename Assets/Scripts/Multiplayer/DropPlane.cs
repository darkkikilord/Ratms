using System.Collections.Generic;
using System.Linq;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — La avioneta de un equipo: cruza el mapa con su bandera a remolque y las ratas encima. En el PC de
    ///  quien las lleva, además, manda: ESPACIO suelta a la siguiente y las teclas de andar guían a la última.
    /// </summary>
    public class DropPlane : MonoBehaviour
    {
        /// <summary>La rata que se está guiando en este PC.</summary>
        public static NetworkPlayerMovement Steering { get; private set; }
        public static readonly List<DropPlane> All = new();
        private int team, dir; private double start; private float seconds, x0, x1, alt, nextJump, nextPuff, nextDrone; private bool boarded;
        private readonly List<NetworkPlayerMovement> queue = new(); private readonly List<NetworkPlayerMovement> mine = new();
        private SpriteRenderer body; private readonly SpriteRenderer[] cloth = new SpriteRenderer[9]; private LineRenderer rope;
        /// <summary>SOLO PRUEBAS: salta sola en estos puntos (0..1 del recorrido).</summary>
        public static float[] TestJumps;

        public float Speed => (x1 - x0) / seconds;
        public float K => (float)((NetworkManager.Singleton.ServerTime.Time - start) / seconds);
        public Vector2 Position => new(Mathf.LerpUnclamped(x0, x1, K), alt + Mathf.Sin(Time.time * 2.2f + team) * 0.15f);
        public Vector2 Seat => Position + new Vector2(-dir * 0.1f, 0.48f);
        public int Team => team; public int Waiting => queue.Count;

        public static void Launch(int team, int lane, double start, float seconds, bool right)
        {
            var land = DestructibleTerrain.First; if (land == null) return;
            var p = new GameObject("Avioneta " + team).AddComponent<DropPlane>(); p.team = team; p.dir = right ? 1 : -1; p.start = start; p.seconds = seconds;
            float l = land.transform.position.x, r = l + land.WorldSize.x; p.x0 = right ? l - 7f : r + 7f; p.x1 = right ? r + 7f : l - 7f;
            // Por encima de lo más alto del mapa, y cada equipo a su altura
            float top = land.transform.position.y; for (float x = l + 1f; x < r; x += 0.75f) top = Mathf.Max(top, Weather050.GroundBelow(x, land));
            p.alt = Mathf.Max(top + 6f, land.transform.position.y + land.WorldSize.y * 0.62f) + (MatchRules.Mode == MatchMode.Local ? 0f : lane * 1.3f);
            p.Build(); All.Add(p); FlagPoles.Pull(team);
        }

        private void Build()
        {
            body = gameObject.AddComponent<SpriteRenderer>(); body.sprite = WeaponArt.Plane(); body.flipX = dir < 0; body.sortingOrder = 80; transform.localScale = Vector3.one * 2.7f;
            var t = TeamFlag.Tex(team); int w = TeamFlag.W / cloth.Length;
            for (int i = 0; i < cloth.Length; i++) { cloth[i] = new GameObject("Bandera").AddComponent<SpriteRenderer>(); cloth[i].sprite = Sprite.Create(t, new Rect(i * w, 0, w, TeamFlag.H), new Vector2(0f, 0.5f), 7.5f); cloth[i].sortingOrder = 79; }
            rope = new GameObject("Cuerda").AddComponent<LineRenderer>(); rope.material = new Material(Shader.Find("Sprites/Default")); rope.widthMultiplier = 0.06f; rope.positionCount = 2; rope.startColor = rope.endColor = new Color(0.12f, 0.1f, 0.12f); rope.sortingOrder = 78;
        }

        private void OnDestroy()
        {
            All.Remove(this); foreach (var c in cloth) if (c != null) { if (c.sprite != null) Destroy(c.sprite); Destroy(c.gameObject); }
            if (rope != null) { Destroy(rope.material); Destroy(rope.gameObject); }
            if (All.Count == 0) Steering = null;
        }

        private void Board()
        {
            boarded = true;
            foreach (var m in NetworkPlayerMovement.All.Where(m => m != null && m.IsSpawned && m.IsOwner && !m.IsTestDummy && m.TeamIndex.Value == team && !m.Health.IsDead.Value).OrderBy(m => m.NetworkObjectId)) { m.DropBoard(this); queue.Add(m); mine.Add(m); }
            if (queue.Count > 0) CameraFollow.Instance?.FollowTransform(transform, seconds + 1f, 2.5f);
        }

        private void Jump()
        {
            var m = queue[0]; queue.RemoveAt(0); if (m == null) return;
            m.DropJump(); Steering = m; nextJump = Time.time + 0.35f; Sfx.Play(Sfx.Id.Jump, 0.8f); RatVoice.Say(m, RatVoice.Kind.Panic);
            CameraFollow.Instance?.FollowTransform(m.transform, 14f, 1.2f);
        }

        private void Update()
        {
            float k = K; if (k > 1.05f && queue.Count == 0 || k > 1.3f) { foreach (var m in queue) if (m != null) m.DropGiveUp(); Destroy(gameObject); return; }
            if (!boarded && k >= 0f) Board();
            Vector2 p = Position; transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.3f + team) * 2.5f));
            Drag(p);
            if (k is > 0f and < 1f && Time.time >= nextPuff) { nextPuff = Time.time + 0.07f; Fx.TrailPuff(p - new Vector2(dir * 1.5f, 0f)); }
            if (k is > 0f and < 1f && Time.time >= nextDrone) { nextDrone = Time.time + 1.6f; Sfx.Play(Sfx.Id.Plane, 0.4f, 0f); }
            if (mine.Count == 0) return;

            // Solo sobre el mapa; las que no se deciden, van cayendo solas al final
            float inMap = 7f / Mathf.Abs(x1 - x0) + 0.03f; bool over = k > inMap && k < 1f - inMap;
            if (queue.Count > 0 && Time.time >= nextJump)
            {
                bool forced = k > 1f - inMap - queue.Count * 0.045f;
                bool press = TestJumps != null ? mine.Count - queue.Count < TestJumps.Length && k >= TestJumps[mine.Count - queue.Count]
                           : Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.Fire) || Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.Jump);
                if (over && press || forced) Jump();
            }
            // Cuando la que se guía ya ha caído, se vuelve a la avioneta
            if (Steering != null && Steering.Drop.Value == 0 && mine.Contains(Steering)) { Steering = null; if (queue.Count > 0) CameraFollow.Instance?.FollowTransform(transform, seconds, 2.5f); }
        }

        /// <summary>La bandera va detrás, ondeando.</summary>
        private void Drag(Vector2 p)
        {
            Vector2 tail = p + new Vector2(-dir * 1.65f, 0f); float step = TeamFlag.W / (float)cloth.Length / 7.5f, len = step * cloth.Length, gap = 0.9f;
            rope.SetPosition(0, tail); rope.SetPosition(1, tail + new Vector2(-dir * gap, Wave(0)));
            for (int i = 0; i < cloth.Length; i++)
            {
                // La tela se lee siempre de izquierda a derecha, vuele hacia donde vuele
                float left = dir > 0 ? tail.x - gap - len + i * step : tail.x + gap + i * step; int far = dir > 0 ? cloth.Length - 1 - i : i;
                cloth[i].transform.position = new Vector3(left, p.y + Wave(far), 0f); cloth[i].transform.localScale = new Vector3(1.03f, 1f, 1f);
                float s = 1f - 0.18f * Mathf.Clamp01(Mathf.Sin(Time.time * 9f - far * 0.8f + 1.2f)); cloth[i].color = new Color(s, s, s);
            }
            float Wave(int i) => Mathf.Sin(Time.time * 9f - i * 0.8f) * 0.03f * (i + 1);
        }

        private string cardText; private (string, int, bool, bool) cardKey;
        private void OnGUI()
        {
            if (mine.Count == 0 || K < 0f || Event.current.type != EventType.Repaint) return;
            bool guiding = Steering != null && mine.Contains(Steering) && Steering.Drop.Value == (byte)NetworkPlayerMovement.DropPhase.Falling;
            if (queue.Count == 0 && !guiding) return;
            string next = queue.Count > 0 && queue[0] != null ? queue[0].RatName.Value.ToString() : "";
            var key = (next, queue.Count, guiding, Ratms.UI.Loc.English);
            if (cardText == null || !key.Equals(cardKey)) { cardKey = key; cardText = queue.Count > 0 ? Ratms.UI.Loc.F("ESPACIO: suelta a {0}", next) : Ratms.UI.Loc.T("¡Todas abajo!"); }
            Ratms.UI.TrenchGUI.Begin(1440f, 1080f); float vw = Ratms.UI.TrenchGUI.VW, w = 600f, h = 128f;
            var r = new Rect((vw - w) * 0.5f, 172f, w, h);   // arriba: abajo taparía el sitio donde quieres caer
            Ratms.UI.Flat.Fill(new Rect(r.x + 6f, r.y + 6f, w, h), new Color(0f, 0f, 0f, 0.35f)); Ratms.UI.Flat.Fill(r, Ratms.UI.Flat.Cream); Ratms.UI.Flat.Fill(new Rect(r.x, r.y, w, 8f), RatAppearance.ColorForTeam(team));
            Ratms.UI.Flat.Txt(new Rect(r.x + 24f, r.y + 12f, w - 48f, 64f), cardText, Ratms.UI.Flat.Heavy, 42, Ratms.UI.Flat.Ink, TextAnchor.MiddleCenter);
            Ratms.UI.Flat.Txt(new Rect(r.x + 24f, r.y + 76f, w - 48f, 42f), guiding ? "A y D la guían · S: más deprisa" : "Elige bien el sitio: luego la guías con A y D", Ratms.UI.Flat.Body, 29, guiding ? Ratms.UI.Flat.Red : Ratms.UI.Flat.Soft, TextAnchor.MiddleCenter);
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
        private void Update()
        {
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
