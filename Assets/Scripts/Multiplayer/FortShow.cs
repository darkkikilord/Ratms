using System.Collections.Generic;
using Ratms.World;
using Ratms.World.Scenery;
using UnityEngine;
using Drw = Ratms.World.Scenery.Pix;

namespace Ratms.Networking
{
    /// <summary>0.99.25 — Lo que cuelga de los castillos (banderas de cada equipo en las torres y pendones en el muro) y los sillares que saltan al darles. Solo dibujo.</summary>
    public class FortShow : MonoBehaviour
    {
        private static FortShow instance;
        /// <summary>Pruebas: pendones puestos y sillares que han saltado.</summary>
        public static int Banners => instance == null ? 0 : instance.cloth.Count; public static int BlocksThrown;
        private readonly List<(SpriteRenderer sr, Vector2 at)> cloth = new(); private readonly HashSet<int> hung = new(); private float next;

        public static void Begin() { if (instance != null) Destroy(instance.gameObject); instance = TerrainGenerator.Forts.Count > 0 ? new GameObject("Castillos").AddComponent<FortShow>() : null; }

        private static Vector2 World(Vector2Int p) { var t = DestructibleTerrain.First; return (Vector2)t.transform.position + new Vector2(p.x + 0.5f, p.y) / t.PixelsPerUnit; }

        private void Update()
        {
            float now = Time.time;
            for (int i = cloth.Count - 1; i >= 0; i--)
            {
                var (sr, at) = cloth[i]; sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 1.7f + i * 1.3f) * (1.5f + 0.5f * Mathf.Abs(NetworkTurnManager.WindAcceleration)));
            }
            if (now < next) return; next = now + 0.3f; if (DestructibleTerrain.First == null || TerrainGenerator.Forts.Count == 0) return;
            for (int i = cloth.Count - 1; i >= 0; i--)
                if (!DestructibleTerrain.IsSolidAtWorld(cloth[i].at + Vector2.down * 0.12f)) { Fx.ClothDrop(cloth[i].at + Vector2.down * 0.3f, cloth[i].sr.sprite); Destroy(cloth[i].sr.gameObject); cloth.RemoveAt(i); }
            // Los equipos pares, en el castillo de la izquierda; los impares, en el otro
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || !m.IsSpawned || m.IsTestDummy || m.TeamIndex.Value < 0 || !hung.Add(m.TeamIndex.Value)) continue;
                int team = m.TeamIndex.Value, k = team / 2; var f = TerrainGenerator.Forts[team % 2];
                if (k < f.towers.Count) FlagPoles.OnFort(team, World(f.towers[k]));
                for (int b = 0; b < f.banners.Count; b++)
                {
                    if (k > 0 && b % 2 != k % 2 || k > 1) continue;
                    var at = World(f.banners[b]); cloth.RemoveAll(c => { bool same = (c.at - at).sqrMagnitude < 0.01f; if (same) Destroy(c.sr.gameObject); return same; });
                    cloth.Add((GadgetArt.New("Pendón", Banner(team), 3, transform), at)); cloth[^1].sr.transform.position = at;
                }
            }
        }

        private static Sprite Banner(int team)
        {
            Color32 c = RatAppearance.ColorForTeam(team), lo = Pix.Mul(c, 0.7f), ink = Pix.Hex(0x1d1917); var idx = TeamFlag.Of(team); var p = new Pix(24, 42);
            for (int x = 2; x < 22; x++) for (int y = 2 + (x < 12 ? 11 - x : x - 12) / 2 * 1; y < 39; y++) p.Set(x, y, x is 2 or 21 ? lo : x % 7 == 3 ? Pix.Mul(c, 0.88f) : c);   // acaba en dos picos
            for (int y = 0; y < TeamFlag.H; y++) for (int x = 0; x < TeamFlag.W; x++) { byte v = idx[y * TeamFlag.W + x]; if (v != 0) p.Set(3 + x, 20 + y, CustomRatArt.Palette[v]); }
            p.Rect(0, 38, 24, 3, Pix.Hex(0xe0b040)); p.Rect(0, 38, 24, 1, Pix.Hex(0x9a7420)); p.Outline(ink);
            return SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 0.95f));
        }

        /// <summary>Se llama antes de abrir el cráter: los sillares que había ahí salen por los aires.</summary>
        public static void Crumble(DestructibleTerrain t, Vector2 at, float r)
        {
            if (TerrainGenerator.Forts.Count == 0 || t == null) return;
            Vector2 lo = t.transform.position; float ppu = t.PixelsPerUnit; int n = 0, max = Mathf.Clamp(Mathf.RoundToInt(r * 13f), 4, 26);
            bool near = false; foreach (var f in TerrainGenerator.Forts) { Vector2 c = lo + new Vector2(f.box.center.x, f.box.center.y) / ppu; if (Mathf.Abs(at.x - c.x) < f.box.width * 0.5f / ppu + r && Mathf.Abs(at.y - c.y) < f.box.height * 0.5f / ppu + r) near = true; }
            if (!near) return;
            for (int i = 0; i < max * 3 && n < max; i++)
            {
                Vector2 p = at + Random.insideUnitCircle * r, q = (p - lo) * ppu; int x = (int)q.x, y = (int)q.y;
                if (!TerrainGenerator.IsFortPx(x, y) || !t.SolidPx(x, y)) continue;
                n++; BlocksThrown++; Fx.Sillar(p, at, r, x < TerrainGenerator.Forts[0].box.xMax + 200);
            }
            if (n > 5) { Sfx.Play(Sfx.Id.Rumble, 0.6f, 0.15f); Sfx.Play(Sfx.Id.Tap, 0.8f, 0.2f); }
        }
    }

    public partial class Fx
    {
        private static readonly Sprite[] sillares = new Sprite[6];
        /// <summary>Un bloque de piedra del castillo, dando tumbos.</summary>
        public static void Sillar(Vector2 at, Vector2 center, float r, bool grey)
        {
            int k = Random.Range(0, 3) + (grey ? 0 : 3);
            if (sillares[k] == null)
            {
                int w = k % 3 == 0 ? 15 : k % 3 == 1 ? 11 : 7, h = k % 3 == 2 ? 6 : 8; Color32 c = Drw.Hex(grey ? 0x8a8478 : 0x9a8a74); var p = new Drw(w, h);
                p.Rect(0, 0, w, h, c); p.Rect(1, h - 3, w - 2, 1, Drw.Mul(c, 1.28f)); p.Rect(1, 1, w - 2, 1, Drw.Mul(c, 0.72f)); p.Set(w / 2, h / 2, Drw.Mul(c, 0.7f)); p.Set(w / 2 + 1, h / 2 - 1, Drw.Mul(c, 0.7f)); p.Outline(Drw.Hex(0x2a2420));
                sillares[k] = SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 0.5f));
            }
            Vector2 d = (at - center) / Mathf.Max(0.2f, r); ref var s = ref I.New(at, d * Random.Range(2.5f, 6.5f) + new Vector2(Random.Range(-1f, 1f), Random.Range(2f, 6.5f)), Random.Range(3.5f, 6f), sillares[k], 52);
            s.gravity = 14f; s.collides = true; s.bounces = 2; s.restitution = 0.28f; s.sticks = true; s.fadeLate = true; s.rot = Random.Range(0f, 360f); s.spin = Random.Range(-420f, 420f); s.s0 = s.s1 = 1f;
            if (Random.value < 0.35f) Dust(at, d + Vector2.up, 2);
        }
        /// <summary>Una tela que se queda sin pared.</summary>
        public static void ClothDrop(Vector2 at, Sprite cloth)
        {
            ref var s = ref I.New(at, new Vector2(Random.Range(-1f, 1f), 0.8f), 3.5f, cloth, 52); s.gravity = 3.2f; s.drag = 0.8f; s.wind = 0.5f; s.collides = true; s.sticks = true; s.fadeLate = true; s.spin = Random.Range(-60f, 60f); s.s0 = s.s1 = 1f;
        }
    }
}
