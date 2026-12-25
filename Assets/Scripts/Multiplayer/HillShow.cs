using Ratms.World;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.25 — LA COLINA: el suelo que cuenta está teñido del color de quien manda y la bandera es la suya. Al
    ///  conquistarla, la vieja baja, sube la nueva y el color se extiende desde el palo. Si la rata del turno
    ///  está dentro, los bordes parpadean en su color: si acaba ahí, puntúa.
    /// </summary>
    public class HillShow : MonoBehaviour
    {
        private const float R = NetworkTurnManager.HillRadius, PoleH = 2.3f, Cell = 0.078f, Change = 1.7f;
        private const int N = 84, Strips = 9;
        /// <summary>Pruebas: conquistas vistas y dueña de ahora.</summary>
        public static int Takeovers, Owner = -1; public static float TestTint;
        private NetworkTurnManager tm; private Transform pole; private readonly SpriteRenderer[] cloth = new SpriteRenderer[Strips];
        private Mesh mesh; private readonly Vector3[] v = new Vector3[N * 4]; private readonly Color32[] col = new Color32[N * 4]; private readonly float[] top = new float[N];
        private int owner = -1, old = -1, dressed = -9, version = -1; private float changeAt = -9f, nextGround, y; private int[] seen; private bool cheered = true;
        private static readonly Color Neutral = new(0.93f, 0.88f, 0.74f);

        public static HillShow Create(NetworkTurnManager tm)
        {
            var h = new GameObject("Colina").AddComponent<HillShow>(); h.tm = tm; h.Build(); return h;
        }

        private void Build()
        {
            pole = new GameObject("Mástil").transform; pole.SetParent(transform, false); y = tm.HillPos.Value.y;
            var p = new Pix(9, 78); p.Rect(3, 0, 3, 74, Pix.Hex(0x8a5a30)); p.Rect(3, 0, 1, 74, Pix.Hex(0xb07a44)); p.Rect(5, 0, 1, 74, Pix.Hex(0x5a3a1e)); p.Ball(4f, 74f, 3f, 3f, Pix.Hex(0xe8b83a)); p.Outline(Pix.Hex(0x17110f));
            GadgetArt.New("Palo", SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 0.04f)), 3, pole);
            for (int i = 0; i < Strips; i++) { cloth[i] = GadgetArt.New("Tela", null, 4, pole); }
            mesh = new Mesh { name = "Suelo teñido" }; mesh.MarkDynamic(); var tri = new int[N * 6];
            for (int i = 0; i < N; i++) { int k = i * 4, q = i * 6; tri[q] = k; tri[q + 1] = k + 1; tri[q + 2] = k + 2; tri[q + 3] = k; tri[q + 4] = k + 2; tri[q + 5] = k + 3; }
            mesh.vertices = v; mesh.colors32 = col; mesh.triangles = tri;
            var g = new GameObject("Suelo teñido"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = GameLights.Plain; mr.sortingOrder = 4;
        }

        private void OnDestroy() { if (mesh != null) Destroy(mesh); foreach (var c in cloth) if (c != null && c.sprite != null) Destroy(c.sprite); Owner = -1; }

        private void Ground(Vector2 hill)
        {
            for (int i = 0; i < N; i++)
            {
                float x = hill.x - R + (i + 0.5f) * 2f * R / N, dx = x - hill.x, up = Mathf.Sqrt(Mathf.Max(0f, R * R - dx * dx)); top[i] = float.NaN;
                // Desde lo alto del círculo hacia abajo: el primer suelo con aire encima
                bool air = false; for (float yy = hill.y + Mathf.Min(up, 1.9f); yy > hill.y - up; yy -= 1f / 32f) { bool s = DestructibleTerrain.IsSolidAtWorld(new Vector2(x, yy)); if (!s) air = true; else if (air) { top[i] = yy; break; } }
            }
        }

        private void Watch()
        {
            var s = tm.HillScore; if (s == null) return; bool first = seen == null || seen.Length != s.Count; int up = -1, best = 0, lead = -1;
            for (int i = 0; i < s.Count; i++) { if (!first && s[i] > seen[i]) up = i; if (s[i] > best) { best = s[i]; lead = i; } }
            if (first) { seen = new int[s.Count]; owner = lead; }
            for (int i = 0; i < s.Count; i++) seen[i] = s[i];
            if (up >= 0)
            {
                Vector2 c = tm.HillPos.Value; cheered = false; if (up != owner) { old = owner; owner = up; changeAt = Time.time; Takeovers++; Sfx.Play(Sfx.Id.Rope, 0.6f, 0.1f); } else changeAt = Time.time - Change * 0.75f;
                WorldDamagePopup.SpawnImpact(c + Vector2.up * (PoleH + 0.5f), "+1", RatAppearance.ColorForTeam(up));
                foreach (var m in NetworkPlayerMovement.All) if (m != null && m.Health != null && !m.Health.IsDead.Value && m.TeamIndex.Value == up && Vector2.Distance(m.Health.BodyCenter, c) <= R && m.TryGetComponent<RatAppearance>(out var look)) look.MakeFace(RatAppearance.Face.Grin, 2.2f);
            }
            Owner = owner;
        }

        private void Dress(int team)
        {
            var t = team >= 0 ? TeamFlag.Tex(team) : TeamFlag.Tex(new byte[TeamFlag.W * TeamFlag.H], Neutral); int w = TeamFlag.W / Strips;
            for (int i = 0; i < Strips; i++) { if (cloth[i].sprite != null) Destroy(cloth[i].sprite); cloth[i].sprite = Sprite.Create(t, new Rect(i * w, 0, w, TeamFlag.H), new Vector2(0f, 1f), 1f / Cell); }
            dressed = team; version = TeamFlag.Version;
        }

        private void LateUpdate()
        {
            if (tm == null) { Destroy(gameObject); return; }
            Watch(); Vector2 hill = tm.HillPos.Value; float now = Time.time, k = Mathf.Clamp01((now - changeAt) / Change);
            y = Mathf.Lerp(y, hill.y, 1f - Mathf.Exp(-8f * Time.deltaTime)); pole.position = new Vector3(hill.x, y, 0f);
            if (now >= nextGround) { nextGround = now + 0.25f; Ground(hill); }
            // La bandera: baja la vieja, sube la nueva
            int show = k < 0.5f ? old : owner; if (dressed != show || version != TeamFlag.Version) Dress(show);
            float down = k < 0.5f ? Mathf.SmoothStep(0f, 1f, k * 2f) : 1f - Mathf.SmoothStep(0f, 1f, k * 2f - 1f), wind = Mathf.Clamp(tm.Wind.Value / 8f, -1f, 1f), side = wind < -0.05f ? -1f : 1f, a = Mathf.Abs(wind);
            float step = Cell * TeamFlag.W / Strips, hang = Mathf.Lerp(0.7f, 0.04f, Mathf.Clamp01(a * 2.2f)), x = 0.06f * side, yy = PoleH - 0.05f - down * 1.15f;
            for (int i = 0; i < Strips; i++)
            {
                float ph = now * Mathf.Lerp(2.4f, 10f, a) - i * 0.75f, wave = Mathf.Sin(ph) * (0.025f + 0.05f * a) * i / Strips, sh = 1f - 0.18f * Mathf.Clamp01(Mathf.Sin(ph + 1.2f));
                cloth[i].transform.localPosition = new Vector3(x, yy + wave, 0f); cloth[i].transform.localScale = new Vector3(side * 1.04f, 1f, 1f); cloth[i].color = new Color(sh, sh, sh, 1f); x += side * step * Mathf.Cos(hang); yy -= step * Mathf.Sin(hang);
            }
            if (!cheered && k > 0.9f) { cheered = true; var c = (Color)RatAppearance.ColorForTeam(Mathf.Max(0, owner)); Fx.HillConfetti(hill + Vector2.up * (PoleH - 0.2f), c, 34); Sfx.Play(Sfx.Id.Ding, 0.9f, 0.05f); }
            // El suelo
            Color on = owner >= 0 ? (Color)RatAppearance.ColorForTeam(owner) : Neutral, was = old >= 0 ? (Color)RatAppearance.ColorForTeam(old) : Neutral; float spread = Mathf.SmoothStep(0f, 1f, k) * R * 1.05f;
            var cur = tm.CurrentRat; int inside = cur != null && !tm.InTransition.Value && cur.Health != null && Vector2.Distance(cur.Health.BodyCenter, hill) <= R ? cur.TeamIndex.Value : -1;
            Color hint = inside >= 0 ? (Color)RatAppearance.ColorForTeam(inside) : on; float blink = inside >= 0 ? 0.5f + 0.5f * Mathf.Sin(now * 6f) : 0f; int painted = 0;
            for (int i = 0; i < N; i++)
            {
                int q = i * 4; if (float.IsNaN(top[i])) { v[q] = v[q + 1] = v[q + 2] = v[q + 3] = Vector3.zero; continue; }
                float x0 = hill.x - R + i * 2f * R / N, x1 = x0 + 2f * R / N, d = Mathf.Abs((x0 + x1) * 0.5f - hill.x), rough = Pix.Hash(i, 3, 77); Color c = d < spread - rough * 0.25f ? on : was; painted++;
                float edge = Mathf.Clamp01((d - R * 0.62f) / (R * 0.38f)); c = Color.Lerp(c, hint, blink * edge); float tuft = i % 3 == 0 ? 3f : rough > 0.6f ? 2f : 1f, deep = 4f + rough * 4f;
                v[q] = new Vector3(x0, top[i] - deep / 32f); v[q + 1] = new Vector3(x0, top[i] + tuft / 32f); v[q + 2] = new Vector3(x1, top[i] + tuft / 32f); v[q + 3] = new Vector3(x1, top[i] - deep / 32f);
                Color lo = c * 0.62f, hi = Color.Lerp(c, Color.white, i % 3 == 0 ? 0.35f : 0.12f); lo.a = 0.9f; hi.a = 1f; col[q] = col[q + 3] = lo; col[q + 1] = col[q + 2] = hi;
            }
            TestTint = painted / (float)N; mesh.vertices = v; mesh.colors32 = col; mesh.RecalculateBounds();
        }
    }

    public partial class Fx
    {
        public static void HillConfetti(Vector2 at, Color team, int n)
        {
            for (int i = 0; i < n; i++)
            {
                ref var p = ref I.New(at + Random.insideUnitCircle * 0.3f, new Vector2(Random.Range(-3f, 3f), Random.Range(1.5f, 5.5f)), Random.Range(1.6f, 3f), square, 62);
                p.gravity = 4.5f; p.drag = 1.1f; p.wind = 0.5f; p.collides = true; p.sticks = true; p.fadeLate = true; p.spin = Random.Range(-500f, 500f); p.s0 = p.s1 = Random.Range(2f, 3.6f) / 32f;
                p.c0 = p.c1 = i % 3 == 0 ? new Color(0.98f, 0.8f, 0.28f) : i % 3 == 1 ? team : Color.Lerp(team, Color.white, 0.75f);
            }
        }
    }
}
