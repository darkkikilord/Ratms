using System.Collections.Generic;
using Ratms.UI;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — La onda del terremoto: sale de la rata hacia los dos lados levantando la tierra y abriendo grietas. Solo dibujo.</summary>
    public class QuakeShow : MonoBehaviour
    {
        /// <summary>Pruebas.</summary>
        public static int Waves, Cracked;
        private Vector2 from; private float speed, born, nextShake; private readonly float[] done = new float[2], level = new float[2]; private readonly bool[] over = new bool[2]; private float next = 0.9f; private readonly float[] nextCrack = { 0.6f, 0.6f };

        public static void Begin(Vector2 at, float speed) { var q = new GameObject("Terremoto").AddComponent<QuakeShow>(); q.from = at; q.speed = speed; q.born = Time.time; q.level[0] = q.level[1] = at.y; Waves++; }

        private void Update()
        {
            float reach = (Time.time - born) * speed; var land = DestructibleTerrain.First; if (land == null) { Destroy(gameObject); return; }
            float x0 = land.transform.position.x, x1 = x0 + land.WorldSize.x;
            for (int s = 0; s < 2; s++)
            {
                float dir = s == 0 ? -1f : 1f; if (over[s]) continue;
                while (done[s] < reach)
                {
                    done[s] += 0.32f; float x = from.x + dir * done[s]; if (x < x0 - 0.5f || x > x1 + 0.5f) { over[s] = true; break; }
                    // Sigue la superficie: se busca cerca de por donde iba, y si no, de arriba abajo
                    if (!HeatFx.Surface(x, level[s] + 1.6f, level[s] - 2.4f, out float y) && !HeatFx.Surface(x, land.transform.position.y + land.WorldSize.y, land.transform.position.y, out y)) continue;
                    level[s] = y; var at = new Vector2(x, y); Fx.QuakeHeave(at, dir);
                    if (done[s] >= nextCrack[s]) { nextCrack[s] = done[s] + Random.Range(0.7f, 1.5f); Cracked++; Fissure(at, dir); }
                }
                if (!over[s] && Mathf.Abs(done[s] - reach) < 1f) Distortion.Heat(new Vector2(from.x + dir * reach, level[s] + 0.1f), 1.3f, 1.2f);
            }
            if (Time.time >= nextShake) { nextShake = Time.time + 0.12f; CameraFollow.Instance?.Shake(0.34f, 0.2f); Sfx.PlayPitched(Sfx.Id.Thud, 0.35f, Random.Range(0.5f, 0.8f)); }
            if (over[0] && over[1] || Time.time - born > 6f) Destroy(gameObject);
        }

        /// <summary>Una grieta honda en la tierra, con ramas. Va pintada, así que se va con ella.</summary>
        internal static void Fissure(Vector2 at, float dir)
        {
            if (!DestructibleTerrain.TrySampleColorAround(at + Vector2.down * 0.15f, 0.35f, out var c)) return; var dark = new Color32((byte)(c.r * 0.3f), (byte)(c.g * 0.27f), (byte)(c.b * 0.27f), 255);
            Vector2 p = at + Vector2.up * 0.02f; float lean = Random.Range(-0.5f, 0.5f) + dir * 0.3f; int legs = Random.Range(4, 8);
            for (int k = 0; k < legs; k++)
            {
                Vector2 q = p + new Vector2(lean * 0.2f + Random.Range(-0.2f, 0.2f), -Random.Range(0.16f, 0.34f)); int w = k < legs / 2 ? 1 : 0; Cut(p, q, dark, w);
                if (Random.value < 0.5f) Cut(q, q + new Vector2(Random.Range(-0.35f, 0.35f), -Random.Range(0.08f, 0.26f)), dark, 0); p = q;
            }
        }
        private static void Cut(Vector2 a, Vector2 b, Color32 c, int px) { int n = Mathf.CeilToInt(Vector2.Distance(a, b) / 0.028f); for (int i = 0; i <= n; i++) DestructibleTerrain.StainAtWorld(Vector2.Lerp(a, b, i / (float)Mathf.Max(1, n)), c, px, 0.88f); }
    }

    /// <summary>0.99.28 — La balanza de la justicia: baja del cielo, los corazones de las que tienen de más caen en un plato, se pasan al otro y vuelan a las que tienen de menos. Solo dibujo.</summary>
    public class ScalesShow : MonoBehaviour
    {
        /// <summary>Pruebas.</summary>
        public static int Shown, Hearts;
        private const float Size = 1.3f, Down = 0.45f, Up = 0.95f, Pass = 1.7f, Out = NetworkTrenchArsenal.ScalesWait, End = 3.3f;
        private sealed class Heart { public SpriteRenderer sr; public Vector3 from; public Transform to; public float lag, side; public Vector2 slot; public bool dinged; }
        private readonly List<Heart> hearts = new(); private SpriteRenderer stand, beam, left, right, ray; private Vector2 at; private float born, tilt, tiltV; private bool landed, judged;

        public static void Begin(Vector2 body, ulong[] ids, short[] diff)
        {
            var s = new GameObject("Balanza").AddComponent<ScalesShow>(); s.at = body + Vector2.up * 3.7f; s.born = Time.time; Shown++;
            s.ray = GadgetArt.New("Rayo", GadgetArt.Ray(), 69, s.transform, lit: false); s.stand = GadgetArt.New("Pie", WeaponArt.ScaleStand(), 72, s.transform); s.left = GadgetArt.New("PlatoIzq", WeaponArt.ScalePan(), 73, s.transform); s.right = GadgetArt.New("PlatoDer", WeaponArt.ScalePan(), 73, s.transform); s.beam = GadgetArt.New("Cruz", WeaponArt.ScaleBeam(), 75, s.transform);
            s.Collect(ids, diff); Sfx.Play(Sfx.Id.Choir, 0.6f); CameraFollow.Instance?.FocusOnImpact(body + Vector2.up * 2f, End); s.Place(0f);
        }
        private void Collect(ulong[] ids, short[] diff)
        {
            var rich = new List<(Transform t, int n)>(); var poor = new List<(Transform t, int n)>();
            foreach (var m in NetworkPlayerMovement.All) { if (m == null) continue; int i = System.Array.IndexOf(ids, m.NetworkObjectId); if (i < 0 || i >= diff.Length || diff[i] == 0) continue; (diff[i] > 0 ? rich : poor).Add((m.transform, Mathf.Abs(diff[i]))); }
            // Un corazón cada 8 de vida, y como mucho 18
            var src = Share(rich); var dst = Share(poor); int n = Mathf.Min(18, Mathf.Max(src.Count, dst.Count)); if (src.Count == 0 || dst.Count == 0) n = 0;
            for (int i = 0; i < n; i++)
            {
                var h = new Heart { sr = GadgetArt.New("Corazon", WeaponArt.HeartBit(), 74, transform), from = src[i * src.Count / n].position + Vector3.up * 0.4f, to = dst[i * dst.Count / n], lag = i / (float)n, slot = new Vector2((i % 5 - 2) * 0.19f + (i / 5 % 2) * 0.09f, 0.12f + i / 5 * 0.16f) };
                h.sr.enabled = false; hearts.Add(h); Hearts++;
            }
        }
        private static List<Transform> Share(List<(Transform t, int n)> of) { var o = new List<Transform>(); foreach (var (t, n) in of) for (int i = 0; i < Mathf.Max(1, n / 8); i++) o.Add(t); return o; }

        private Vector2 PanOf(int side, Vector2 c) { float a = tilt * Mathf.Deg2Rad, arm = 25f / 32f * Size * side; return c + new Vector2(0f, 18f / 32f * Size) + new Vector2(Mathf.Cos(a) * arm, Mathf.Sin(a) * arm - 0.05f * Size); }

        private void Place(float t)
        {
            float drop = t < Down ? Mathf.Pow(1f - t / Down, 2f) * 9f : t > End - 0.55f ? Mathf.Pow((t - End + 0.55f) / 0.55f, 2f) * 11f : 0f; Vector2 c = at + Vector2.up * (drop + 0.05f * Mathf.Sin(t * 3f)); float bang = landed ? Mathf.Exp(-(t - Down) * 7f) * 0.12f * Mathf.Cos((t - Down) * 30f) : 0f;
            stand.transform.position = c; stand.transform.localScale = new Vector3(Size * (1f + bang), Size * (1f - bang), 1f); beam.transform.SetPositionAndRotation(c + new Vector2(0f, 18f / 32f * Size), Quaternion.Euler(0f, 0f, tilt)); beam.transform.localScale = Vector3.one * Size;
            for (int s = -1; s <= 1; s += 2) { var p = s < 0 ? left : right; p.transform.SetPositionAndRotation(PanOf(s, c), Quaternion.Euler(0f, 0f, -tiltV * 0.06f)); p.transform.localScale = Vector3.one * Size; }
            ray.transform.position = c + Vector2.down * 1.5f; ray.transform.localScale = new Vector3(2.6f, 1.6f, 1f); ray.color = new Color(1f, 1f, 1f, 0.55f * Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((End - t) / 0.5f));
            GameLights.Add(c, 5f, new Color(1f, 0.86f, 0.45f), 1.3f * Mathf.Clamp01(t * 3f) * Mathf.Clamp01((End - t) * 2f));
        }
        private void Update()
        {
            float t = Time.time - born, dt = Mathf.Min(Time.deltaTime, 0.05f); if (t > End) { Destroy(gameObject); return; }
            if (!landed && t >= Down) { landed = true; Sfx.Play(Sfx.Id.Metal, 1f, 0f); CameraFollow.Instance?.Shake(0.2f, 0.25f); }
            int l = 0, r = 0; Vector2 c = stand.transform.position;
            foreach (var h in hearts)
            {
                float a = Mathf.Clamp01((t - Down - h.lag * 0.25f) / 0.45f), b = Mathf.Clamp01((t - Up - 0.15f - h.lag * 0.45f) / 0.3f), e = Mathf.Clamp01((t - Pass - 0.1f - h.lag * 0.2f) / 0.32f);
                bool on = a > 0f && e < 1f; if (h.sr.enabled != on) h.sr.enabled = on; if (b >= 1f && e <= 0f) r++; else if (a >= 1f && b <= 0f) l++;
                if (!on) { if (e >= 1f && !h.dinged) { h.dinged = true; if (h.to != null) Fx.HeartPop((Vector2)h.to.position + Vector2.up * 0.3f); Sfx.PlayPitched(Sfx.Id.Ding, 0.3f, 1.2f + h.lag); } continue; }
                Vector3 pl = PanOf(-1, c) + new Vector2(h.slot.x, h.slot.y - 24f / 32f) * Size, pr = PanOf(1, c) + new Vector2(h.slot.x, h.slot.y - 24f / 32f) * Size, p = Arc(h.from, pl, a, 1.4f);
                if (b > 0f) p = Arc(pl, pr, b, 0.8f); if (e > 0f) p = Arc(pr, h.to != null ? h.to.position + Vector3.up * 0.4f : pr, e, 1.2f);
                h.sr.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, Mathf.Sin(t * 9f + h.lag * 20f) * 10f)); h.sr.transform.localScale = Vector3.one * (0.75f * Mathf.Min(1f, a * 4f) * (1f + 0.08f * Mathf.Sin(t * 14f + h.lag * 9f)));
            }
            float n = Mathf.Max(1, hearts.Count), want = 19f * (l - r) / n; if (t > Pass) want = 0f; tiltV += ((want - tilt) * 70f - tiltV * 7f) * dt; tilt += tiltV * dt;   // positivo: el plato izquierdo, abajo
            if (!judged && t >= Out) { judged = true; Sfx.Play(Sfx.Id.Ding, 1f, 0f); WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.9f, "¡JUSTICIA!", new Color(1f, 0.9f, 0.5f)); }
            Place(t);
        }
        private static Vector3 Arc(Vector3 a, Vector3 b, float k, float h) { float s = k * k * (3f - 2f * k); return Vector3.Lerp(a, b, s) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * h); }
    }

    /// <summary>0.99.28 — La ruleta: se va la luz, queda un foco sobre ella y el tambor frena bala a bala. Solo dibujo (la suerte la decide el servidor).</summary>
    public class RouletteShow : MonoBehaviour
    {
        /// <summary>Pruebas.</summary>
        public static int Shown, TestClicks;
        private static RouletteShow now; private Transform who; private float born, secs, seenAngle; private int total, last = -1; private bool self, stopped; private SpriteRenderer drum, arrow, gloom; private static Sprite black;
        /// <summary>Cuánta luz queda en el mundo (1 = toda). Lo multiplica <see cref="GameLights"/>.</summary>
        public static float Light { get { if (now == null) return 1f; float t = Time.time - now.born; return Mathf.Lerp(1f, 0.22f, Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((now.secs + 0.1f - t) / 0.1f)); } }

        public static void Begin(Transform rat, bool self, float seconds)
        {
            if (now != null) Destroy(now.gameObject); var r = now = new GameObject("Ruleta").AddComponent<RouletteShow>(); r.who = rat; r.self = self; r.born = Time.time; r.secs = seconds; Shown++;
            r.total = 24 + (self ? 0 : Random.Range(1, 6)); r.drum = GadgetArt.New("Tambor", WeaponArt.Drum(), 72, r.transform); r.arrow = GadgetArt.New("Flecha", WeaponArt.DrumPointer(), 73, r.transform);
            if (black == null) { var tx = Texture2D.whiteTexture; black = Sprite.Create(tx, new Rect(0f, 0f, tx.width, tx.height), new Vector2(0.5f, 0.5f), tx.width); }
            r.gloom = GadgetArt.New("Penumbra", black, -6, r.transform, lit: false);   // el paisaje no recibe luz: se le echa la noche encima, por detrás de la tierra
            Sfx.Play(Sfx.Id.Drumroll, 0.6f, 0f); Sfx.PlayPitched(Sfx.Id.Rumble, 0.4f, 0.6f); CameraFollow.Instance?.FollowTransform(rat, seconds + 0.6f); r.Place(0f);
        }
        private void OnDestroy() { if (now == this) now = null; }
        private void Update()
        {
            float t = Time.time - born; if (t > secs + 0.55f || who == null) { Destroy(gameObject); return; } Place(t);
        }
        private void Place(float t)
        {
            // Pasa «total» recámaras; las últimas, una a una y cada vez más despacio
            float k = Mathf.Clamp01(t / (secs - 0.3f)), s = total * (1f - Mathf.Pow(1f - k, 2.7f)); int step = Mathf.FloorToInt(s); float f = s - step, left = total - s; if (left < 5f) f = Mathf.Pow(f, Mathf.Lerp(5f, 1f, left / 5f)); float turn = (Mathf.Min(step + f, total)) * 60f;
            if (step != last) { last = step; TestClicks++; Sfx.PlayPitched(Sfx.Id.Click, left < 6f ? 1f : 0.5f, left < 6f ? 0.8f + left * 0.05f : 1.3f); if (left < 4f) CameraFollow.Instance?.Shake(0.05f, 0.08f); }
            if (!stopped && k >= 1f) { stopped = true; Sfx.Play(Sfx.Id.Metal, 0.8f, 0f); if (who.TryGetComponent<RatAppearance>(out var look)) look.MakeFace(self ? RatAppearance.Face.Shock : RatAppearance.Face.Grin, 1f); }
            else if (!stopped && t > 0.4f && who.TryGetComponent<RatAppearance>(out var o)) o.MakeFace(RatAppearance.Face.Panic, 0.3f);
            float pop = Mathf.Clamp01(t / 0.18f), size = 0.72f * (pop < 1f ? pop * 1.15f : 1f) * Mathf.Clamp01((secs + 0.55f - t) / 0.2f), beat = left < 6f ? 1f + 0.05f * Mathf.Exp(-f * 6f) : 1f; Vector2 c = (Vector2)who.position + Vector2.up * 2.75f + (stopped ? Vector2.zero : Random.insideUnitCircle * 0.012f);
            drum.transform.SetPositionAndRotation(c, Quaternion.Euler(0f, 0f, turn)); drum.transform.localScale = Vector3.one * size * beat; arrow.transform.position = c + Vector2.up * (size * 1.12f + 0.03f * Mathf.Sin(t * 20f)); arrow.transform.localScale = Vector3.one * size;
            var cam = Camera.main; if (cam != null) { float h = cam.orthographicSize * 2.3f; gloom.transform.position = (Vector2)cam.transform.position; gloom.transform.localScale = new Vector3(h * cam.aspect, h, 1f); gloom.color = new Color(0.02f, 0.02f, 0.05f, (1f - Light) * 0.95f); }
            float dark = Mathf.Clamp01(t * 4f); GameLights.Add((Vector2)who.position + Vector2.up * 0.3f, 2.4f, new Color(1f, 0.92f, 0.75f), 1.6f * dark); GameLights.Add(c, 2.2f, self && stopped ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.92f, 0.8f), 1.7f * dark);
        }
    }

    /// <summary>0.99.28 — El muelle: se aplasta bajo la rata, la suelta y se queda temblando. Solo dibujo.</summary>
    public class SpringShow : MonoBehaviour
    {
        private const float Life = 2.1f, Size = 0.72f; private SpriteRenderer sr; private float born; private bool shot; private Vector2 at;
        /// <summary>Lo alto que está la tapa, <paramref name="t"/> segundos después de sacarlo.</summary>
        public static float Height(float t)
        {
            float w = NetworkTrenchArsenal.SpringWait; if (t < w) { float k = t / w; return Size * WeaponArt.SpringTall * (k < 0.3f ? Mathf.Lerp(0.2f, 0.85f, k / 0.3f) : Mathf.Lerp(0.85f, 0.26f, Mathf.SmoothStep(0f, 1f, (k - 0.3f) / 0.7f))); }
            return Size * WeaponArt.SpringTall * (1f + 0.85f * Mathf.Exp(-(t - w) * 3.4f) * Mathf.Cos((t - w) * 34f));
        }
        public static void Begin(Vector2 feet)
        {
            var s = new GameObject("Muelle").AddComponent<SpringShow>(); s.at = feet; s.born = Time.time; s.sr = GadgetArt.New("Muelle", WeaponArt.SpringToy(), 4, s.transform); Sfx.PlayPitched(Sfx.Id.Wood, 0.5f, 1.4f); s.Update();
        }
        private void Update()
        {
            float t = Time.time - born; if (t > Life) { Fx.LandDust(at, 0.1f); Sfx.Play(Sfx.Id.Pop, 0.35f); Destroy(gameObject); return; }
            if (!shot && t >= NetworkTrenchArsenal.SpringWait) { shot = true; Sfx.Play(Sfx.Id.Twang, 1f, 0.05f); Fx.LandDust(at, 0.7f); Distortion.Shockwave(at + Vector2.up * 0.3f, 0.9f, 0.4f); }
            float h = Mathf.Max(0.06f, Height(t)) / WeaponArt.SpringTall, end = Mathf.Clamp01((Life - t) / 0.15f), wide = Size * (1f + 0.35f * Mathf.Clamp01(1f - h / Size)); float sway = shot ? Mathf.Exp(-(t - NetworkTrenchArsenal.SpringWait) * 2.6f) * Mathf.Sin(t * 27f) * 9f : 0f;
            sr.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, sway)); sr.transform.localScale = new Vector3(wide * end, h * end, 1f);
        }
    }
}
