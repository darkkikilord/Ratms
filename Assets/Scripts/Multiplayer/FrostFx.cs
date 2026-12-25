using System.Collections.Generic;
using Ratms.World;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.25 — LA HELADA se nota: la escarcha crece en el suelo, cuelgan carámbanos de los techos y de vez en cuando
    ///  se suelta uno. Solo dibujo y susto: no quitan vida. Las ratas tiritan y echan vaho (RatAppearance.States25).
    /// </summary>
    public class FrostFx : MonoBehaviour
    {
        private sealed class Bit { public SpriteRenderer sr; public Vector2 at; public float born, grow; public bool hang; public float shake = -1f, vy; public bool falling; }
        /// <summary>Pruebas: cristales, carámbanos y los que se han soltado.</summary>
        public static int Crystals, Icicles, Dropped; public static float TestSpeed = 1f;
        private readonly List<Bit> bits = new(); private float next, nextDrop; private int part; private float age;
        /// <summary>De 0 a 1: cuánto frío se nota ya.</summary>
        public static float Cold { get; private set; }

        private void Start() { Plant(); nextDrop = Time.time + 9f; }
        private void OnDestroy() { foreach (var b in bits) if (b.sr != null) Destroy(b.sr.gameObject); Cold = 0f; Crystals = Icicles = 0; }

        private void Plant()
        {
            var t = DestructibleTerrain.First; if (t == null) return; Vector2 o = t.transform.position; float ppu = t.PixelsPerUnit; int w = Mathf.RoundToInt(t.WorldSize.x * ppu), h = Mathf.RoundToInt(t.WorldSize.y * ppu);
            float sea = WaterDeathZone.Current != null ? WaterDeathZone.Current.SurfaceY : -999f; int crystals = 0, ice = 0;
            for (int x = 6; x < w - 6; x += 9)
            {
                int px = x + (int)(Pix.Hash(x, 1, 61) * 7f), air = 60; bool solid = false;
                for (int y = h - 2; y > 2; y--)
                {
                    bool s = t.SolidPx(px, y); Vector2 at = o + new Vector2(px + 0.5f, y + 1f) / ppu; if (at.y < sea + 0.15f) break;
                    if (s && !solid && air > 22 && crystals < 260 && Pix.Hash(px, y, 62) < 0.62f) { crystals++; Add(Crystal((int)(Pix.Hash(px, y, 63) * 4f)), at + Vector2.down * 0.03f, false, 0.6f + 0.6f * Pix.Hash(px, y, 64)); }
                    if (!s && solid && ice < 90 && Pix.Hash(px, y, 65) < 0.55f)   // techo: ¿hay sitio debajo?
                    {
                        int free = 0; while (free < 50 && y - free > 2 && !t.SolidPx(px, y - free)) free++;
                        if (free > 26) { ice++; Add(Icicle((int)(Pix.Hash(px, y, 66) * 4f)), at, true, (0.55f + 0.7f * Pix.Hash(px, y, 67)) * Mathf.Clamp(free / 40f, 0.6f, 1f)); }
                    }
                    air = s ? 0 : air + 1; solid = s;
                }
            }
            void Add(Sprite s, Vector2 at, bool hang, float grow)
            {
                var sr = GadgetArt.New(hang ? "Carámbano" : "Escarcha", s, hang ? 6 : 4, transform); sr.transform.position = at; sr.transform.localScale = Vector3.zero; if (Pix.Hash((int)(at.x * 50f), 2, 9) > 0.5f) sr.flipX = true;
                bits.Add(new Bit { sr = sr, at = at, hang = hang, grow = grow, born = Random.Range(0f, 26f) });
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime, now = Time.time; age += dt * TestSpeed; Cold = Mathf.Clamp01(age / 12f);
            bool look = now >= next; if (look) { next = now + 0.08f; part = (part + 1) % 4; Crystals = Icicles = 0; }
            if (now >= nextDrop) { nextDrop = now + Random.Range(5f, 11f); var full = bits.FindAll(b => b.hang && !b.falling && b.shake < 0f && age - b.born > 24f); if (full.Count > 0) full[Random.Range(0, full.Count)].shake = now; }
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                if (b.falling)
                {
                    b.vy -= 17f * dt; b.at.y += b.vy * dt; b.sr.transform.position = b.at; Vector2 tip = b.at + Vector2.down * 0.45f; NetworkPlayerMovement hit = null;
                    foreach (var m in NetworkPlayerMovement.All) if (m != null && m.Health != null && !m.Health.IsDead.Value && Mathf.Abs(m.Health.BodyCenter.x - tip.x) < 0.32f && Mathf.Abs(m.Health.BodyCenter.y + 0.3f - tip.y) < 0.35f) hit = m;
                    if (hit == null && !DestructibleTerrain.IsSolidAtWorld(tip) && b.at.y > -80f) continue;
                    Fx.IceShards(tip, 9); Sfx.PlayPitched(Sfx.Id.Tap, 0.7f, 1.7f);
                    foreach (var m in NetworkPlayerMovement.All) if (m != null && m.Health != null && !m.Health.IsDead.Value && Vector2.Distance(m.Health.BodyCenter, tip) < 1.6f && m.TryGetComponent<RatAppearance>(out var r)) r.MakeFace(RatAppearance.Face.Panic, 1.2f);
                    if (hit != null) WorldDamagePopup.SpawnImpact(tip + Vector2.up * 0.6f, "¡Crac!", new Color(0.75f, 0.93f, 1f));
                    Destroy(b.sr.gameObject); bits.RemoveAt(i); continue;
                }
                if (look) { if (b.hang) Icicles++; else Crystals++; }
                float k = Mathf.SmoothStep(0f, 1f, (age - b.born) / 22f) * b.grow, wob = b.shake >= 0f ? Mathf.Sin(now * 60f) * 0.02f : 0f;
                if (look && i % 4 == part || b.shake >= 0f) { b.sr.transform.localScale = new Vector3(Mathf.Lerp(0.55f, 1f, Mathf.Min(1f, k * 1.4f)) * (k > 0.02f ? 1f : 0f), k, 1f); b.sr.transform.position = b.at + Vector2.right * wob; }
                if (b.shake >= 0f && now - b.shake > 0.6f || look && i % 4 == part && b.hang && !DestructibleTerrain.IsSolidAtWorld(b.at + Vector2.up * 0.06f)) { b.falling = true; Dropped++; Sfx.PlayPitched(Sfx.Id.Tap, 0.35f, 2f); continue; }
                if (look && i % 4 == part && !b.hang && !DestructibleTerrain.IsSolidAtWorld(b.at + Vector2.down * 0.08f)) { if (k > 0.3f) Fx.IceShards(b.at, 3); Destroy(b.sr.gameObject); bits.RemoveAt(i); }
            }
        }

        /// <summary>Pruebas: suelta ya el más cercano a un punto.</summary>
        public void TestDrop(Vector2 near) { Bit best = null; foreach (var b in bits) if (b.hang && !b.falling && (best == null || (b.at - near).sqrMagnitude < (best.at - near).sqrMagnitude)) best = b; if (best != null) best.shake = Time.time; }
        public Vector2? TestIcicle() { foreach (var b in bits) if (b.hang && !b.falling) return b.at; return null; }

        private static readonly Sprite[] art = new Sprite[8];
        private static readonly Color32 Hi = Pix.Hex(0xffffff), Mid = Pix.Hex(0xc4e8fa), Lo = Pix.Hex(0x8cbede), Edge = Pix.Hex(0x5c8cb4);
        private static Sprite Crystal(int k)
        {
            k = Mathf.Clamp(k, 0, 3); if (art[k] != null) return art[k]; var p = new Pix(15, 11);
            for (int s = 0; s < 4; s++)
            {
                float a = (s - 1.5f) * 0.42f + (Pix.Hash(k, s, 71) - 0.5f) * 0.4f, len = 4f + Pix.Hash(k, s, 72) * 5f; float x0 = 7f + (s - 1.5f) * 2.4f;
                for (float d = 0f; d < len; d += 0.5f) { int x = Mathf.RoundToInt(x0 + Mathf.Sin(a) * d), y = Mathf.RoundToInt(Mathf.Cos(a) * d); p.Set(x, y, d > len - 2f ? Hi : Mid); if (d < len * 0.6f) p.Set(x + 1, y, Lo); }
            }
            return art[k] = SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 0f));
        }
        private static Sprite Icicle(int k)
        {
            k = Mathf.Clamp(k, 0, 3); if (art[4 + k] != null) return art[4 + k]; int h = 16 + k * 5; var p = new Pix(8, h);
            for (int y = 0; y < h; y++) { float u = y / (h - 1f), half = 0.4f + 2.8f * u * (0.8f + 0.2f * Mathf.Sin(y * 0.9f + k)); for (int x = 0; x < 8; x++) { float d = x - 3.5f; if (Mathf.Abs(d) > half) continue; p.Set(x, y, d < -half + 1.1f ? Hi : d > half - 1.1f ? Edge : y % 5 == 0 ? Hi : Mid); } }
            return art[4 + k] = SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 1f));
        }
    }
}
