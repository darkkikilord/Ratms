using System.Collections.Generic;
using Ratms.World;
using Ratms.World.Scenery;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.21 — COSAS QUE SE CAEN. Lámparas y rocas colgadas del techo de las cuevas, y grúas con una caja fuerte.
    ///  Si le das a la cadena (bala, flecha, bombazo) o se queda sin techo, se cae y aplasta lo que pille. El
    ///  servidor decide dónde van, cuándo se sueltan y a quién dan; cada PC las dibuja y las deja caer igual.
    /// </summary>
    public partial class NetworkTurnManager
    {
        public enum HangKind : byte { Lamp, Rock, Crane }
        private sealed class Hang
        {
            public int id, dir; public HangKind kind; public Vector2 top, foot, load; public float len, half, tall, fall, swing, kick, cutAt; public bool falling, sent;
            public GameObject root; public Transform chain, body; public SpriteRenderer chainSr;
            public Vector2 Bottom => load + Vector2.down * tall;
        }
        private readonly Dictionary<int, Hang> hangs = new();
        private int nextHang;
        private readonly List<GameObject> hangRoots = new();
        private Collider2D[] hangHits;
        /// <summary>SOLO PRUEBAS: null = según las reglas (van con los barriles); si no, cuántas.</summary>
        public static int? TestHangs;
        public static int HangsLanded, HangsHit;
        public int HangCount => hangs.Count;
        public List<(HangKind kind, Vector2 top, Vector2 load)> TestHangList() { var l = new List<(HangKind, Vector2, Vector2)>(); foreach (var h in hangs.Values) l.Add((h.kind, h.top, h.load)); return l; }
        public void TestAddHang(HangKind k, Vector2 top, float len, int dir) => SpawnHangClientRpc(++nextHang, (byte)k, top, len, dir);

        // ============================================================== dónde van
        private void HangsStartServer(List<Vector3> avoid)
        {
            int want = TestHangs ?? (MatchRules.EffectiveBarrels <= 0 ? 0 : 4);
            var t = DestructibleTerrain.First; if (want <= 0 || t == null) return;
            float ox = t.transform.position.x, w = t.WorldSize.x, top = t.transform.position.y + t.WorldSize.y, sea = WaterDeathZone.Current != null ? WaterDeathZone.Current.SurfaceY : t.transform.position.y;
            var used = new List<float>(); int roof = 0;
            bool Far(float x) { foreach (float u in used) if (Mathf.Abs(u - x) < 5f) return false; foreach (var a in avoid) if (Mathf.Abs(a.x - x) < 1.6f) return false; return true; }
            // Del techo de las cuevas
            for (int n = 0; n < 160 && roof < Mathf.Max(1, want - 1); n++)
            {
                float x = ox + Random.Range(0.05f, 0.95f) * w; if (!Far(x)) continue;
                bool solid = false;
                for (float y = top; y > sea + 2.6f; y -= 0.12f)
                {
                    bool s = DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y));
                    if (solid && !s)
                    {
                        float gap = 0f; while (gap < 9f && !DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y - gap))) gap += 0.12f;
                        if (gap > 2.6f && gap < 8.9f)
                        {
                            float len = Mathf.Min(gap - 1.9f, Random.Range(0.5f, 1.6f));
                            SpawnHangClientRpc(++nextHang, (byte)(Random.value < 0.55f ? HangKind.Lamp : HangKind.Rock), new Vector2(x, y + 0.14f), len, 1);
                            used.Add(x); roof++; break;
                        }
                    }
                    solid = s;
                }
            }
            // Y las grúas, al aire libre
            int cranes = Mathf.Min(want, roof + 2);   // dos grúas como mucho: es un mapa, no una obra
            for (int n = 0; n < 120 && roof < cranes; n++)
            {
                float x = ox + Random.Range(0.08f, 0.92f) * w; int dir = Random.value < 0.5f ? -1 : 1; if (!Far(x) || !Far(x + dir * CraneArm)) continue;
                float y = Weather050.GroundBelow(x, t), y2 = Weather050.GroundBelow(x + dir * CraneArm, t);
                for (int k = 0; k < 8 && !DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y)); k++) y -= 0.05f;
                if (y < sea + 1f || y2 < sea + 0.6f || y2 > y + 0.6f || y2 < y - 2.5f || y + CraneTall > top - 0.5f) continue;
                if (!DestructibleTerrain.IsSolidAtWorld(new Vector2(x - 0.25f, y - 0.35f)) || !DestructibleTerrain.IsSolidAtWorld(new Vector2(x + 0.25f, y - 0.35f))) continue;
                SpawnHangClientRpc(++nextHang, (byte)HangKind.Crane, new Vector2(x, y), 0.9f, dir);
                used.Add(x); roof++;
            }
        }
        /// <summary>(Servidor) Alguien ha entrado o ha vuelto: que vea las que quedan.</summary>
        private System.Collections.IEnumerator ResendHangs(float wait)
        {
            yield return new WaitForSecondsRealtime(wait);
            if (IsSpawned) foreach (var h in new List<Hang>(hangs.Values)) if (!h.falling && !h.sent) SpawnHangClientRpc(h.id, (byte)h.kind, h.kind == HangKind.Crane ? h.foot : h.top, h.len, h.dir);
        }
        private const float CraneTall = 3.9f, CraneArm = 1.75f;

        [ClientRpc]
        private void SpawnHangClientRpc(int id, byte kind, Vector2 at, float len, int dir)
        {
            if (hangs.ContainsKey(id)) return;   // ya la tenía (se reenvían cuando alguien vuelve a la partida)
            var h = new Hang { id = id, kind = (HangKind)kind, len = len, foot = at, top = at, dir = dir };
            if (h.kind == HangKind.Crane) h.top = at + new Vector2(dir * CraneArm, CraneTall - 0.18f);
            (h.half, h.tall) = h.kind switch { HangKind.Lamp => (0.42f, 0.62f), HangKind.Rock => (0.5f, 0.9f), _ => (0.42f, 0.8f) };
            h.load = h.top + Vector2.down * len;
            h.root = new GameObject("Colgando " + h.kind); h.root.transform.position = h.top;
            SpriteRenderer Sr(string n, Sprite s, int order, Transform dad) { var g = new GameObject(n); g.transform.SetParent(dad, false); var r = g.AddComponent<SpriteRenderer>(); GameLights.Light(r); r.sprite = s; r.sortingOrder = order; return r; }
            if (h.kind == HangKind.Crane) { var c = Sr("grúa", HangArt.Crane(), 6, h.root.transform); c.transform.position = at + Vector2.down * 0.12f; c.flipX = dir < 0; }
            h.chainSr = Sr("cadena", HangArt.Chain(), 7, h.root.transform); h.chain = h.chainSr.transform;
            h.chainSr.drawMode = SpriteDrawMode.Tiled; h.chainSr.tileMode = SpriteTileMode.Continuous; h.chainSr.size = new Vector2(HangArt.Chain().bounds.size.x, len);
            h.body = Sr("peso", h.kind switch { HangKind.Lamp => HangArt.Lamp(), HangKind.Rock => HangArt.Rock(), _ => HangArt.Safe() }, 46, h.root.transform).transform;
            if (h.kind == HangKind.Lamp) h.body.gameObject.AddComponent<LampGlow>();
            hangs[id] = h; hangRoots.Add(h.root); PlaceHang(h);
        }

        // ============================================================== cada fotograma (todos)
        private static void PlaceHang(Hang h)
        {
            if (h.root == null) return;
            var rot = Quaternion.Euler(0f, 0f, h.swing);
            if (!h.falling) h.load = h.top + (Vector2)(rot * new Vector3(0f, -h.len, 0f));
            if (h.chain == null || h.body == null) { if (h.body != null) h.body.position = h.load; return; }
            h.chain.position = h.top; h.chain.rotation = rot;
            h.body.position = new Vector3(h.load.x, h.load.y, 0f); h.body.rotation = h.falling ? Quaternion.Euler(0f, 0f, h.swing + h.fall * 1.5f) : rot;
        }

        private void HangsUpdate()
        {
            if (hangs.Count == 0) return;
            float dt = Time.deltaTime; List<Hang> landed = null;
            foreach (var h in hangs.Values)
            {
                h.kick = Mathf.Lerp(h.kick, 0f, 1f - Mathf.Exp(-0.9f * dt));
                if (!h.falling) h.swing = Mathf.Sin(Time.time * 1.5f + h.id * 1.7f) * (2.2f + h.kick) + Mathf.Clamp(WindAcceleration, -6f, 6f) * 1.2f;
                else
                {
                    h.fall = Mathf.Min(h.fall + 19f * dt, 16f); h.load += Vector2.down * h.fall * dt;
                    if (IsServer && !h.sent && HangTouches(h)) { h.sent = true; (landed ??= new List<Hang>()).Add(h); }
                }
                PlaceHang(h);
                // ¿Se ha quedado sin techo (o la grúa sin suelo)?
                if (IsServer && !h.falling && !h.sent && Time.time > h.cutAt)
                {
                    h.cutAt = Time.time + 0.25f;
                    bool held = h.kind == HangKind.Crane ? DestructibleTerrain.IsSolidAtWorld(h.foot + Vector2.down * 0.3f) : DestructibleTerrain.IsSolidAtWorld(h.top + Vector2.up * 0.08f) || DestructibleTerrain.IsSolidAtWorld(h.top + Vector2.up * 0.25f);
                    if (!held) (cutting ??= new List<int>()).Add(h.id);
                }
            }
            if (cutting != null) { foreach (int id in cutting) CutHang(id); cutting = null; }
            if (landed != null) foreach (var h in landed) HangLands(h);
        }
        private List<int> cutting;

        private bool HangTouches(Hang h)
        {
            Vector2 b = h.Bottom; var sea = WaterDeathZone.Current;
            if (sea != null && b.y < sea.SurfaceY) return true;
            for (float x = -h.half * 0.7f; x <= h.half * 0.71f; x += h.half * 0.35f) if (DestructibleTerrain.IsSolidAtWorld(b + new Vector2(x, 0f))) return true;
            foreach (var r in LivingRats()) { Vector2 c = r.BodyCenter; if (Mathf.Abs(c.x - b.x) < h.half + 0.22f && c.y + 0.3f > b.y && c.y < h.load.y) return true; }
            return false;
        }

        private void HangLands(Hang h)
        {
            Vector2 at = h.Bottom; HangsLanded++;
            var sea = WaterDeathZone.Current; bool wet = sea != null && at.y < sea.SurfaceY + 0.05f;
            HangLandClientRpc(h.id, at, wet);
            if (wet) return;
            int dmg = h.kind == HangKind.Lamp ? 12 : h.kind == HangKind.Rock ? 35 : 30;   // la lámpara además quema
            foreach (var r in new List<NetworkHealth>(LivingRats()))
            {
                Vector2 c = r.BodyCenter; float dx = Mathf.Abs(c.x - at.x), dy = c.y - at.y;
                bool under = dx < h.half + 0.24f && dy > -0.9f && dy < h.tall + 0.4f; if (!under && (dx > 1.3f || Mathf.Abs(dy) > 1f)) continue;
                HangsHit++;
                r.ApplyDamageServer(under ? dmg : dmg / 4, c, DamageType.Generic, c + Vector2.up, DamageCause.Aplastada);
                r.ApplyKnockbackClientRpc(new Vector2(Mathf.Sign(c.x - at.x) * (under ? 1.5f : 3f), under ? 1.5f : 3.5f), 0.3f);
            }
            if (h.kind == HangKind.Lamp) FireSystem.ServerIgnite(at + Vector2.up * 0.2f, Vector2.up * 2f, 3.4f, 4, 1f, 1.8f);
            else NetworkDestructibleTerrain.Instance?.ServerCarveAt(at + Vector2.up * 0.15f, h.kind == HangKind.Rock ? 0.75f : 0.55f);
        }

        // ============================================================== soltarlas
        private void CutHang(int id)
        {
            if (!IsServer || !hangs.TryGetValue(id, out var h) || h.falling || h.sent) return;
            CutHangClientRpc(id);
        }

        [ClientRpc]
        private void CutHangClientRpc(int id)
        {
            if (!hangs.TryGetValue(id, out var h) || h.falling) return;
            h.falling = true; h.root.AddComponent<HangStub>().at = h.kind == HangKind.Crane ? h.foot + Vector2.down * 0.3f : h.top + Vector2.up * 0.12f;
            h.chainSr.size = new Vector2(h.chainSr.size.x, h.len * 0.45f);   // el trozo de cadena que queda arriba
            Fx.Sparks(h.top + Vector2.down * h.len * 0.5f, 10, new Color(1f, 0.85f, 0.4f, 1f), 1.5f, 4f);
            Sfx.Play(Sfx.Id.Metal, 0.8f, 0.1f); Sfx.Play(Sfx.Id.Whistle, 0.35f, 0.1f);
        }

        [ClientRpc]
        private void HangLandClientRpc(int id, Vector2 at, bool wet)
        {
            if (!hangs.TryGetValue(id, out var h)) return;
            hangs.Remove(id);
            if (h.body != null) Destroy(h.body.gameObject);
            if (wet) { Sfx.Play(Sfx.Id.Splash, 0.8f); return; }
            DestructibleTerrain.TrySampleColorAround(at + Vector2.down * 0.4f, 0.3f, out var dirt);
            if (h.kind == HangKind.Lamp) { Fx.Sparks(at + Vector2.up * 0.2f, 26, new Color(1f, 0.92f, 0.6f, 1f), 2f, 6f); Sfx.Play(Sfx.Id.Crackle, 1f, 0.1f); }
            else if (h.kind == HangKind.Rock) Fx.Rubble(at + Vector2.up * 0.2f, 1f, new Color32(134, 128, 124, 255));
            else { Fx.Rubble(at + Vector2.up * 0.1f, 0.5f, dirt); Fx.Sparks(at + Vector2.up * 0.3f, 16, new Color(1f, 0.85f, 0.35f, 1f), 2f, 5f); Sfx.Play(Sfx.Id.Metal, 1f, 0.05f); }
            for (int i = -1; i <= 1; i++) Fx.LandDust(at + new Vector2(i * 0.4f, 0.1f), 1.2f, 0.4f);
            Sfx.Play(Sfx.Id.Thud, 1f, 0.1f);
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.2f, h.kind == HangKind.Crane ? "¡CLONC!" : "¡CATACLONC!", new Color(1f, 0.85f, 0.45f));
            CameraFollow.Instance?.Shake(h.kind == HangKind.Lamp ? 0.15f : 0.3f, 0.35f);
        }

        /// <summary>(Servidor) Bombazo: corta la cadena si la pilla; si no, la balancea.</summary>
        private void HangsBlast(Vector2 at, float radius)
        {
            List<int> cut = null;
            foreach (var h in hangs.Values)
            {
                if (h.falling) continue;
                float d = Mathf.Min(SegDist(at, h.top, h.load), Vector2.Distance(at, h.load + Vector2.down * h.tall * 0.5f) - h.half);
                if (d < radius + 0.2f) (cut ??= new List<int>()).Add(h.id); else if (d < radius + 4f) h.kick = 14f;
            }
            if (cut != null) foreach (int id in cut) CutHang(id);
        }

        /// <summary>(Servidor) Una bala o una flecha ha pasado de <paramref name="a"/> a <paramref name="b"/>.</summary>
        public void ServerShotLine(Vector2 a, Vector2 b)
        {
            if (IsServer) NetworkPlayerMovement.PopBalloonsOnLine(a, b);   // 0.99.26: globos
            if (!IsServer || hangs.Count == 0) return;
            List<int> cut = null; float len = Vector2.Distance(a, b);
            foreach (var h in hangs.Values)
            {
                if (h.falling) continue;
                for (float q = 0f; q <= len + 0.05f; q += 0.08f)
                {
                    Vector2 p = Vector2.MoveTowards(a, b, q), c = h.load + Vector2.down * h.tall * 0.5f;
                    if (SegDist(p, h.top, h.load) > 0.13f && (Mathf.Abs(p.x - c.x) > h.half || Mathf.Abs(p.y - c.y) > h.tall * 0.5f)) continue;
                    (cut ??= new List<int>()).Add(h.id); break;
                }
            }
            if (cut != null) foreach (int id in cut) CutHang(id);
        }

        private static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a; float t = d.sqrMagnitude < 1e-5f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return Vector2.Distance(p, a + d * t);
        }

        private void HangsClear() { foreach (var g in hangRoots) if (g != null) Destroy(g); hangRoots.Clear(); hangs.Clear(); }
    }

    /// <summary>Lo que queda al soltarse (el trozo de cadena, la grúa): si se queda sin apoyo, se va también.</summary>
    public sealed class HangStub : MonoBehaviour
    {
        public Vector2 at; private float next;
        private void Update()
        {
            if (Time.time < next) return; next = Time.time + 0.3f;
            if (DestructibleTerrain.IsSolidAtWorld(at) || DestructibleTerrain.IsSolidAtWorld(at + Vector2.up * 0.15f)) return;
            foreach (Transform t in transform) if (t.name != "peso") { Fx.Sparks(t.position, 8, new Color(0.8f, 0.7f, 0.5f, 1f), 1f, 3f); Destroy(t.gameObject); }
            enabled = false;
        }
    }

    /// <summary>La lámpara alumbra y parpadea un poco.</summary>
    public sealed class LampGlow : MonoBehaviour
    {
        private SpriteRenderer glow;
        private void Start()
        {
            glow = new GameObject("luz").AddComponent<SpriteRenderer>(); glow.transform.SetParent(transform, false); glow.transform.localPosition = new Vector3(0f, -0.42f, 0f);
            glow.sprite = HangArt.Halo(); glow.sharedMaterial = GameLights.Glow; glow.sortingOrder = 45;
        }
        private void Update()
        {
            float k = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 4f, GetInstanceID() * 0.13f);
            glow.color = new Color(1f, 0.82f, 0.42f, 0.42f * k); GameLights.Add(glow.transform.position, 4.2f, new Color(1f, 0.8f, 0.45f), 0.85f * k);
        }
    }

    /// <summary>Los dibujos: cadena, lámpara, roca, caja fuerte y grúa (32 px por unidad, como el terreno).</summary>
    internal static class HangArt
    {
        private static readonly Dictionary<string, Sprite> made = new();
        private static Sprite Make(string key, int w, int h, Vector2 pivot, System.Action<Pix> draw)
        {
            if (made.TryGetValue(key, out var s) && s != null) return s;
            var p = new Pix(w, h); draw(p); return made[key] = SceneryTex.Sprite(p, 32f, pivot);
        }
        private static Color32 H(int c) => Pix.Hex(c);
        private static readonly Color32 Ink = new(28, 22, 24, 255);

        public static Sprite Halo() => Make("halo", 104, 104, new Vector2(0.5f, 0.5f), p =>
        {
            for (int y = 0; y < 104; y++) for (int x = 0; x < 104; x++)
                { float d = Mathf.Sqrt((x - 51.5f) * (x - 51.5f) + (y - 51.5f) * (y - 51.5f)) / 52f; if (d < 1f) p.P[y * 104 + x] = new Color32(255, 255, 255, (byte)((1f - d) * (1f - d) * 255f)); }
        });
        public static Sprite Chain() => Make("cadena", 6, 8, new Vector2(0.5f, 1f), p =>
        {
            p.Rect(1, 0, 4, 5, Ink); p.Rect(2, 1, 2, 3, H(0x9a9ca6)); p.Rect(2, 2, 1, 1, H(0xd8dae0)); p.Rect(2, 5, 2, 3, Ink); p.Rect(2, 5, 1, 3, H(0x6c6e78));
        });
        public static Sprite Lamp() => Make("lampara", 28, 20, new Vector2(0.5f, 1f), p =>
        {
            p.Poly(Ink, 0, 7, 27, 7, 18, 19, 9, 19); p.Poly(H(0x3e6a4e), 2, 8, 25, 8, 17, 18, 10, 18); p.Poly(H(0x5c9470), 4, 9, 12, 9, 13, 17, 11, 17); p.Rect(1, 6, 26, 2, Ink); p.Rect(3, 7, 22, 1, H(0x88b89a));
            p.Ball(14, 4, 5, 4, H(0xffe28a)); p.Rect(12, 4, 2, 2, H(0xffffff)); p.Rect(12, 18, 4, 2, H(0x8a8c96));
        });
        public static Sprite Rock() => Make("roca", 34, 30, new Vector2(0.5f, 1f), p =>
        {
            p.Poly(Ink, 4, 8, 14, 0, 27, 3, 33, 14, 29, 26, 16, 29, 5, 24, 0, 15); p.Poly(H(0x6e6a6c), 5, 9, 14, 2, 26, 4, 31, 14, 28, 24, 16, 27, 6, 23, 2, 15);
            p.Poly(H(0x928c8a), 5, 14, 14, 11, 20, 18, 16, 26, 7, 22, 3, 16); p.Poly(H(0xb4aca6), 7, 18, 14, 16, 17, 21, 15, 25, 8, 22); p.Line(20, 18, 26, 9, H(0x4a4648)); p.Line(26, 9, 23, 5, H(0x4a4648)); p.Line(14, 11, 16, 4, H(0x4a4648));
            p.Rect(0, 19, 34, 3, H(0x5a5c66)); p.HLine(0, 33, 21, H(0x9a9ca6)); p.Rect(14, 18, 6, 11, H(0x5a5c66)); p.VLine(15, 18, 28, H(0x9a9ca6));
        });
        public static Sprite Safe() => Make("cajafuerte", 28, 26, new Vector2(0.5f, 1f), p =>
        {
            p.Rect(0, 1, 28, 22, Ink); p.Rect(1, 2, 26, 20, H(0x46505e)); p.Rect(1, 19, 26, 3, H(0x74808f)); p.Rect(1, 2, 2, 20, H(0x5e6a78)); p.Frame(4, 4, 20, 14, H(0x2c3440)); p.Rect(5, 5, 18, 12, H(0x566272));
            p.Ball(14, 11, 4, 4, H(0xd8b04a)); p.Line(14, 7, 14, 15, H(0x8a6a20)); p.Line(10, 11, 18, 11, H(0x8a6a20)); p.Rect(3, 0, 5, 2, Ink); p.Rect(20, 0, 5, 2, Ink); p.Rect(11, 22, 6, 4, H(0x8a8c96)); p.Rect(5, 14, 2, 2, H(0xc4342c));
        });
        public static Sprite Crane() => Make("grua", 80, 130, new Vector2(12f / 80f, 0f), p =>
        {
            var y = H(0xd8a030); var d = H(0x9a6a1c); var l = H(0xf4cc62);
            void Beam(int x, int yy, int w, int h) { p.Rect(x - 1, yy - 1, w + 2, h + 2, Ink); p.Rect(x, yy, w, h, y); }
            Beam(1, 0, 22, 6); p.HLine(1, 22, 5, l); Beam(8, 7, 8, 110); p.VLine(8, 7, 116, l); p.VLine(15, 7, 116, d);
            for (int k = 12; k < 114; k += 12) { p.Line(8, k, 15, k + 7, d, 2); p.HLine(8, 15, k + 9, Ink); }
            Beam(2, 116, 72, 8); p.HLine(2, 73, 123, l); p.HLine(2, 73, 116, d); for (int k = 6; k < 72; k += 10) p.Line(k, 117, k + 5, 122, d, 2);
            p.Line(16, 96, 36, 115, Ink, 5); p.Line(16, 97, 35, 115, y, 3); p.Rect(0, 110, 7, 14, Ink); p.Rect(1, 111, 5, 12, H(0x5a5c66)); p.Rect(64, 111, 8, 6, Ink); p.Rect(65, 112, 6, 4, H(0x8a8c96));
            for (int k = 0; k < 20; k += 8) p.Poly(Ink, 1 + k, 0, 5 + k, 0, 8 + k, 5, 4 + k, 5);
        });
    }
}
