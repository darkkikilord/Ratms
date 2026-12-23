using System.Collections.Generic;
using Ratms.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.5 — PARTÍCULAS NUEVAS: nubes de humo de píxeles, ascuas que rebotan y se
    ///  apagan en el suelo, polvareda a ras de tierra, RESTOS DISTINTOS en cada
    ///  ambiente (<see cref="ScrapsOf"/>), vapor y polvo al correr y al caer.
    /// </summary>
    public partial class Fx
    {
        /// <summary>Restos del ambiente que soltó la última explosión, polvaredas y partículas vivas (pruebas).</summary>
        public static int LastScraps { get; private set; }
        public static int DustPuffs { get; private set; }
        public static int Alive => instance != null ? instance.count : 0;

        // ============================================================
        //  NUBES: un dibujo con 8 densidades distintas (lo pinta Luz/Humo)
        // ============================================================
        private static void BuildClouds()
        {
            const int N = 64, Cols = 4, Rows = 2;
            var rng = new System.Random(77);
            var px = new Color32[N * Cols * N * Rows];
            clouds = new Sprite[Cols * Rows];
            var blobs = new List<Vector3>();
            for (int v = 0; v < clouds.Length; v++)
            {
                blobs.Clear();
                blobs.Add(new Vector3(32f, 31f, 21f));
                for (int b = 0; b < 8; b++)
                {
                    float ang = (b + (float)rng.NextDouble() * 0.7f) * Mathf.PI / 4f, dist = 11f + (float)rng.NextDouble() * 6f;
                    blobs.Add(new Vector3(32f + Mathf.Cos(ang) * dist, 32f + Mathf.Sin(ang) * dist, 9f + (float)rng.NextDouble() * 5f));
                }
                float ox = (float)rng.NextDouble() * 90f, oy = (float)rng.NextDouble() * 90f;
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float a = 0f;
                        foreach (var bl in blobs)
                        {
                            float dx = x + 0.5f - bl.x, dy = y + 0.5f - bl.y, q = 1f - (dx * dx + dy * dy) / (bl.z * bl.z);
                            if (q > 0f) a = Mathf.Max(a, Mathf.Sqrt(q) * (bl.z > 20f ? 1f : 0.85f));
                        }
                        float n = Mathf.PerlinNoise(ox + x * 0.11f, oy + y * 0.11f) * 0.65f + Mathf.PerlinNoise(oy + x * 0.27f, ox + y * 0.27f) * 0.35f;
                        a = Mathf.Clamp01(a * (0.45f + 0.95f * n));   // el ruido decide por dónde se rompe
                        px[(v / Cols * N + y) * N * Cols + v % Cols * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
            }
            var tex = new Texture2D(N * Cols, N * Rows, TextureFormat.RGBA32, false) { name = "Nubes", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply();
            for (int v = 0; v < clouds.Length; v++)
                clouds[v] = Sprite.Create(tex, new Rect(v % Cols * N, v / Cols * N, N, N), new Vector2(0.5f, 0.5f), N, 0, SpriteMeshType.FullRect);
        }

        // ============================================================
        //  EXPLOSIÓN: lo que se añade a la de siempre
        // ============================================================
        private static void Explosion0995(Vector2 at, float r, float k, Color32 dirt)
        {
            var fx = I;
            float load = fx.count > 1300 ? 0.5f : 1f;   // con muchas a la vez, la mitad de adornos

            // El borde del agujero, al rojo (cuando el terreno ya lo ha abierto)
            if (r >= 0.7f) fx.Later(0.08f, () => CraterGlow.Ignite(at, r));

            // Polvareda a ras de suelo, hacia los dos lados
            bool ground = Ground(at + Vector2.up * 0.3f, r * 1.4f, out var floor);
            if (ground)
                for (int i = 0; i < Mathf.RoundToInt(12 * load); i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f;
                    ref var p = ref fx.New(floor + new Vector2(side * r * Random.Range(0.2f, 0.7f), Random.Range(0.05f, 0.3f) * r),
                                           new Vector2(side * Random.Range(2.5f, 6f) * k, Random.Range(0.2f, 1f)), Random.Range(1.1f, 2.4f), Cloud(i));
                    p.drag = 2.6f; p.gravity = -0.12f; p.wind = 0.2f;
                    p.s0 = r * 0.25f; p.s1 = r * Random.Range(0.55f, 0.95f);
                    Color c = DustColor(dirt, Random.Range(1.05f, 1.35f));
                    p.c0 = new Color(c.r, c.g, c.b, 0.6f); p.c1 = new Color(c.r, c.g, c.b, 0f);
                    p.rot = Random.Range(0f, 360f); p.spin = -side * Random.Range(20f, 90f);
                }

            // Ascuas que caen, rebotan y se apagan en el suelo
            for (int i = 0; i < Mathf.RoundToInt(16 * load); i++)
            {
                Vector2 d = (Random.insideUnitCircle * 0.9f + Vector2.up).normalized;
                ref var p = ref fx.New(at + d * r * 0.3f, d * Random.Range(3f, 8.5f) * k, Random.Range(2.2f, 4.8f), square, GibOrder); Shine(ref p);
                p.gravity = 8f; p.drag = 0.5f; p.s0 = Random.Range(1.4f, 2.6f) / 32f; p.s1 = 1f / 32f;
                p.c0 = new Color(1f, 0.85f, 0.4f, 1f); p.cm = new Color(1f, 0.32f, 0.05f, 1f); p.c1 = new Color(0.25f, 0.02f, 0f, 0.4f); p.midT = 0.4f;
                p.collides = true; p.bounces = 2; p.restitution = 0.4f; p.sticks = true; p.flicker = 0.55f;
            }

            Scraps(at, r, k * load, ground);
        }

        /// <summary>Color del polvo: el del suelo, más apagado (que el de una caja roja no parezca sangre) y sin deslumbrar.</summary>
        private static Color DustColor(Color32 ground, float k)
        {
            float lum = (ground.r * 0.3f + ground.g * 0.59f + ground.b * 0.11f) / 255f;
            var c = Color.Lerp(new Color(ground.r / 255f, ground.g / 255f, ground.b / 255f), new Color(lum * 1.05f, lum, lum * 0.92f), 0.55f) * k;
            float top = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            return top > 0.78f ? c * (0.78f / top) : c;
        }

        /// <summary>El suelo que hay debajo (hasta <paramref name="max"/> u).</summary>
        private static bool Ground(Vector2 from, float max, out Vector2 at)
        {
            at = from;
            for (float d = 0f; d < max; d += 1f / 16f, at.y -= 1f / 16f)
                if (DestructibleTerrain.IsSolidAtWorld(at)) return true;
            return false;
        }

        // ============================================================
        //  RESTOS DE CADA AMBIENTE
        // ============================================================
        private enum Fall : byte { Heavy, Light, Powder, Spark }
        private readonly struct Scrap
        {
            public readonly Sprite art; public readonly int n; public readonly Fall fall; public readonly Color tint;
            public Scrap(Sprite art, int n, Fall fall, Color? tint = null) { this.art = art; this.n = n; this.fall = fall; this.tint = tint ?? Color.white; }
        }
        private static readonly Dictionary<BiomeType, Scrap[]> scraps = new();

        private static void Scraps(Vector2 at, float r, float k, bool ground)
        {
            LastScraps = 0;
            var bm = BiomeManager.Instance;
            if (bm == null || bm.Current == null) return;
            var fx = I;
            foreach (var s in ScrapsOf(bm.Current.type))
            {
                int n = Mathf.RoundToInt(s.n * k * (ground ? 1f : 0.4f));   // en el aire hay poco que romper
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = (Random.insideUnitCircle * 0.8f + Vector2.up * 0.8f).normalized;
                    ref var p = ref fx.New(at + d * r * 0.4f, d * Random.Range(3.5f, 9f) * Mathf.Max(0.7f, k), Random.Range(3f, 6f), s.art, GibOrder);
                    p.c0 = p.c1 = s.tint; p.fadeLate = true; p.rot = Random.Range(0f, 360f);
                    p.collides = true; p.sticks = true;
                    switch (s.fall)
                    {
                        case Fall.Heavy:
                            p.gravity = 11f; p.drag = 0.25f; p.spin = Random.Range(-800f, 800f); p.bounces = 2; p.restitution = 0.35f; break;
                        case Fall.Light:   // papeles, hojas, confeti: suben de golpe y bajan meciéndose
                            p.gravity = 2.6f; p.drag = 1.9f; p.spin = Random.Range(-140f, 140f); p.flip = Random.Range(0.8f, 2.2f); p.sway = Random.Range(0.5f, 1.1f); p.wind = 0.35f; break;
                        case Fall.Powder:  // nieve, arena
                            p.gravity = 5f; p.drag = 1.3f; p.s0 = p.s1 = Random.Range(1f, 2.6f) / 32f; p.wind = 0.4f; p.life *= 0.5f; break;
                        case Fall.Spark:   // chispazos de soldadura: rebotan
                            Shine(ref p); p.gravity = 10f; p.drag = 0.3f; p.s0 = 2f / 32f; p.s1 = 1f / 32f; p.stretch = 0.25f; p.flicker = 0.5f;
                            p.fadeLate = false; p.c1 = new Color(1f, 0.25f, 0.05f, 0f); p.life = Random.Range(0.7f, 1.6f); p.bounces = 3; p.restitution = 0.55f; p.sticks = false; break;
                    }
                    LastScraps++;
                }
            }
        }

        private static Scrap[] ScrapsOf(BiomeType b)
        {
            if (square == null) BuildSprites();
            if (scraps.TryGetValue(b, out var list) && list[0].art != null) return list;
            Color snow = new(0.95f, 0.98f, 1f), sand = new(0.93f, 0.78f, 0.5f), leaf = new(0.45f, 0.68f, 0.3f), dead = new(0.62f, 0.42f, 0.24f);
            return scraps[b] = b switch
            {
                BiomeType.Sewer => new[] { new Scrap(Brick, 6, Fall.Heavy), new Scrap(Concrete, 5, Fall.Heavy), new Scrap(Pipe, 1, Fall.Heavy) },
                BiomeType.Kitchen => new[] { new Scrap(Plate, 5, Fall.Heavy), new Scrap(Cup, 3, Fall.Heavy), new Scrap(Fork, 1, Fall.Heavy), new Scrap(Crumb, 8, Fall.Heavy) },
                BiomeType.Dump => new[] { new Scrap(Can, 2, Fall.Heavy), new Scrap(Bolt, 4, Fall.Heavy), new Scrap(Fishbone, 1, Fall.Heavy), new Scrap(Paper, 5, Fall.Light, new Color(0.8f, 0.76f, 0.66f)) },
                BiomeType.Arctic => new[] { new Scrap(IceShard, 7, Fall.Heavy), new Scrap(square, 34, Fall.Powder, snow) },
                BiomeType.Desert => new[] { new Scrap(square, 40, Fall.Powder, sand), new Scrap(Bone(), 1, Fall.Heavy) },
                BiomeType.Graveyard => new[] { new Scrap(Bone(), 3, Fall.Heavy), new Scrap(Splinter, 4, Fall.Heavy, new Color(0.7f, 0.66f, 0.7f)), new Scrap(Leaf, 7, Fall.Light, dead) },
                BiomeType.Factory => new[] { new Scrap(Gear, 2, Fall.Heavy), new Scrap(Bolt, 6, Fall.Heavy), new Scrap(square, 22, Fall.Spark, new Color(1f, 0.9f, 0.6f)) },
                BiomeType.Hemicycle => new[] { new Scrap(Paper, 14, Fall.Light), new Scrap(Splinter, 4, Fall.Heavy, new Color(0.7f, 0.5f, 0.45f)) },
                BiomeType.Bar => new[] { new Scrap(Splinter, 6, Fall.Heavy), new Scrap(Glass, 7, Fall.Heavy), new Scrap(Cap, 3, Fall.Heavy) },
                BiomeType.Fair => new[]
                {
                    new Scrap(Confetti, 7, Fall.Light, new Color(1f, 0.35f, 0.4f)), new Scrap(Confetti, 7, Fall.Light, new Color(1f, 0.85f, 0.3f)),
                    new Scrap(Confetti, 7, Fall.Light, new Color(0.35f, 0.75f, 1f)), new Scrap(Popcorn, 7, Fall.Heavy),
                },
                _ => new[] { new Scrap(Splinter, 5, Fall.Heavy), new Scrap(Leaf, 9, Fall.Light, leaf) },
            };
        }

        private static readonly Dictionary<char, Color32> scrapPal = new()
        {
            ['k'] = new(44, 32, 30, 255), ['W'] = new(188, 136, 82, 255), ['w'] = new(136, 92, 54, 255), ['s'] = new(204, 212, 220, 255),
            ['S'] = new(134, 144, 158, 255), ['d'] = new(82, 88, 102, 255), ['r'] = new(210, 56, 46, 255), ['y'] = new(252, 212, 88, 255),
            ['Y'] = new(208, 152, 44, 255), ['c'] = new(252, 246, 228, 255), ['C'] = new(214, 200, 172, 255), ['b'] = new(78, 132, 206, 255),
            ['i'] = new(232, 248, 255, 255), ['I'] = new(148, 204, 240, 255), ['B'] = new(182, 90, 66, 255), ['m'] = new(124, 58, 48, 255),
            ['q'] = new(150, 220, 160, 235), ['Q'] = new(76, 146, 96, 235), ['L'] = new(255, 255, 255, 255), ['D'] = new(176, 176, 176, 255),
        };
        private static readonly Dictionary<string, Sprite> scrapArt = new();
        private static Sprite Art(string key, params string[] rows)
        {
            if (scrapArt.TryGetValue(key, out var s) && s != null) return s;
            int h = rows.Length, w = rows[0].Length;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    t.SetPixel(x, y, scrapPal.TryGetValue(rows[h - 1 - y][x], out var c) ? c : new Color32(0, 0, 0, 0));
            t.Apply();
            return scrapArt[key] = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect);
        }
        private static Sprite Splinter => Art("astilla", "WWWWw..", ".wWWWWw", "...www.");
        private static Sprite Leaf => Art("hoja", ".LL.", "LLDL", ".DL.");
        private static Sprite Brick => Art("ladrillo", "BBBBB.", "BBBBBm", "mmmmmm");
        private static Sprite Concrete => Art("hormigon", ".sS.", "sSSd", "SSdd", ".dd.");
        private static Sprite Pipe => Art("tubo", "dSSSSSSd", "dsssssSd", "dSSSSSdd", "ddddddd.");
        private static Sprite Plate => Art("plato", "ccc..", "cbccC", ".cCC.");
        private static Sprite Cup => Art("taza", "ccc.", "ccCc", "cCC.");
        private static Sprite Fork => Art("tenedor", "s.s......", "sss......", ".sSSSSSSs", "sss......", "s.s......");
        private static Sprite Crumb => Art("miga", "yY", "YY");
        private static Sprite Can => Art("lata", "ssssss", "rrrrrS", "rccrrS", "rrrrrS", "SSSSSd");
        private static Sprite Bolt => Art("tornillo", "sS..", "SSSs", "sd..");
        private static Sprite Fishbone => Art("raspa", "cC..c.c.C", "ckCccccCc", "cC..c.c.C");
        private static Sprite Paper => Art("papel", "LLLLL", "LDDDL", "LLLLL", "LDDLL", "LLLLL", "LLLLL");
        private static Sprite IceShard => Art("hielo", "..i.", ".iiI", "iiII", ".iI.", ".I..");
        private static Sprite Gear => Art("engranaje", "..Ss.Ss..", ".SSsssSS.", "SSs...sSS", ".s.....s.", "SSs...sSS", ".SSsssSS.", "..Sd.Sd..");
        private static Sprite Glass => Art("cristal", "q...", "qq..", "LqQ.", "qqQQ");
        private static Sprite Cap => Art("chapa", ".yy.", "yrry", "yrry", ".YY.");
        private static Sprite Confetti => Art("confeti", "LL", "LL", "DD");
        private static Sprite Popcorn => Art("palomita", ".cc.", "cccc", "cCyc", ".Cc.");

        // ============================================================
        //  HUMILLO, VAPOR Y POLVO
        // ============================================================
        /// <summary>Hilo de humo (o de vapor) que sube de algo muy caliente.</summary>
        public static void Wisp(Vector2 at, bool steam)
        {
            float g = steam ? Random.Range(0.8f, 0.95f) : Random.Range(0.28f, 0.45f);
            ref var p = ref I.New(at, new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.6f, 1.2f)), Random.Range(1f, 2f), Cloud(Random.Range(0, 8)));
            p.drag = 0.4f; p.wind = 0.3f; p.s0 = 0.12f; p.s1 = Random.Range(0.4f, 0.65f); p.spin = Random.Range(-50f, 50f); p.rot = Random.Range(0f, 360f);
            p.c0 = new Color(g, g, g, 0.5f); p.c1 = new Color(g, g, g, 0f);
        }

        /// <summary>Bocanada de vapor (algo ardiendo que toca el agua).</summary>
        public static void Steam(Vector2 at, int puffs)
        {
            for (int i = 0; i < puffs; i++) Wisp(at + new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0f, 0.3f)), true);
        }

        /// <summary>Polvo que levanta una rata al correr (<paramref name="dir"/> = hacia dónde va). Del color del suelo.</summary>
        public static void RunDust(Vector2 feet, float dir)
        {
            if (!DestructibleTerrain.TrySampleColorAround(feet + Vector2.down * 0.12f, 0.12f, out var c)) return;
            var fx = I;
            DustPuffs++;
            Color d = DustColor(c, 1.3f);
            ref var p = ref fx.New(feet + new Vector2(-dir * 0.15f, 0.06f), new Vector2(-dir * Random.Range(0.4f, 0.9f), Random.Range(0.25f, 0.6f)), Random.Range(0.55f, 0.9f), Cloud(Random.Range(0, 8)), GibOrder);
            p.drag = 2f; p.wind = 0.1f; p.s0 = 0.26f; p.s1 = Random.Range(0.5f, 0.7f); p.spin = dir * 80f; p.rot = Random.Range(0f, 360f);
            p.c0 = new Color(d.r, d.g, d.b, 0.8f); p.c1 = new Color(d.r, d.g, d.b, 0f);
            for (int i = 0; i < 2; i++)
            {
                ref var q = ref fx.New(feet + Vector2.up * 0.04f, new Vector2(-dir * Random.Range(0.5f, 2f), Random.Range(0.8f, 2f)), Random.Range(0.25f, 0.45f), square, GibOrder);
                q.gravity = 9.8f; q.s0 = q.s1 = 1f / 32f; q.c0 = Shade(c, Random.Range(0.8f, 1.1f)); q.fadeLate = true; q.collides = true;
            }
        }

        /// <summary>Caída: el polvo sale hacia los dos lados (<paramref name="k"/> 0..1 = lo fuerte que ha sido).</summary>
        /// <param name="deep">a qué hondura mira el color (en un derrumbe, la tierra y no la hierba de encima)</param>
        public static void LandDust(Vector2 feet, float k, float deep = 0.12f)
        {
            if (!DestructibleTerrain.TrySampleColorAround(feet + Vector2.down * deep, 0.12f, out var c)) return;
            var fx = I;
            DustPuffs++;
            Color d = DustColor(c, 1.3f);
            int n = 2 + 2 * Mathf.RoundToInt(3f * k);
            for (int i = 0; i < n; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                ref var p = ref fx.New(feet + new Vector2(side * 0.12f, 0.08f), new Vector2(side * Random.Range(0.8f, 1.6f + 3f * k), Random.Range(0.1f, 0.5f)), Random.Range(0.4f, 0.7f + 0.5f * k), Cloud(Random.Range(0, 8)), GibOrder);
                p.drag = 3f; p.s0 = 0.24f + 0.1f * k; p.s1 = Random.Range(0.45f, 0.65f) + 0.45f * k; p.spin = -side * 90f; p.rot = Random.Range(0f, 360f);
                p.c0 = new Color(d.r, d.g, d.b, 0.8f); p.c1 = new Color(d.r, d.g, d.b, 0f);
            }
        }
    }
}
