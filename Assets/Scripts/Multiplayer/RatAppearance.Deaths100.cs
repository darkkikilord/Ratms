using System;
using System.Collections.Generic;
using Ratms.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — CADA ARMA MATA A SU MANERA (dibujo; quién muere cómo lo decide
    ///  <see cref="NetworkHealth"/>). Todo sale del dibujo de ESA rata, píxel a
    ///  píxel: cenizas, hielo en pedazos, charco, tortita, colador, pincho,
    ///  home run, globo, lonchas, estatua de queso y cohete.
    ///  Lo gordo pasa en el primer segundo: es lo que se ve tras el golpe de
    ///  cómic. Lo que queda se lo lleva <see cref="BodyParts"/>.
    /// </summary>
    public partial class RatAppearance
    {
        /// <summary>Tamaño al que se está dibujando (la gigante, más).</summary>
        public float DrawScale => Scale050;

        /// <summary>Un dibujo de esta rata listo para estropearlo píxel a píxel.</summary>
        public class Doll
        {
            public Color32[] px; public int w, h;
            public Vector2 pivot;      // los pies, en píxeles
            public Vector2Int eye;
            public Texture2D tex;
            public Sprite sprite;
            public int Alive(int i) => px[i].a;
            public void Show() { tex.SetPixels32(px); tex.Apply(); }
        }

        private Doll MakeDoll(Frame f, bool right)
        {
            var (mat, shade) = DrawMat(f, Look, wound, splat, inj, Style);
            if (!right) { Mirror(mat); Mirror(shade); }
            float px = PivotX * K + OX;
            var s = ToSprite(mat, shade, Look, Team, new Vector2(right ? px : S - px, PivotY * K + OY), Style);
            var a = BodyOf(Look, Style);
            var d = new Doll { sprite = s, tex = s.texture, w = s.texture.width, h = s.texture.height, pivot = s.pivot };
            d.px = d.tex.GetPixels32();
            float ex = (a.hx + 2.5f - PivotX) * K, ey = (a.hy + 0.5f - PivotY) * K;
            if (((int)inj & 3) >= 2 && (inj & 32) == 0) ey -= a.legH * K;
            d.eye = new Vector2Int(Mathf.RoundToInt(d.pivot.x + (right ? ex : -ex)), Mathf.RoundToInt(d.pivot.y + ey));
            return d;
        }

        /// <summary>(Todos) La muerte del arma. false = que haga la de siempre.</summary>
        public bool WeaponDeath(Vector2 body, byte style, bool sea, float from)
        {
            if (sr == null || sea) return false;
            bool bloody = style == NetworkHealth.DeathHoles || style == NetworkHealth.DeathSkewer || style == NetworkHealth.DeathSlices || style == NetworkHealth.DeathBalloon || style == NetworkHealth.DeathMelt;
            if (bloody && !Fx.GoreOn) return false;
            bool right = Right050;
            var go = new GameObject("MuerteDeArma");
            go.AddComponent<WeaponDeathFx>().Init(this, MakeDoll(style == NetworkHealth.DeathCheese || style == NetworkHealth.DeathSlices ? Frame.Idle0 : Frame.Hurt, right), style, Pivot050, Scale050, right,
                from != 0f ? from : right ? 1f : -1f, Look.variant * 31 + (health != null ? (int)(health.NetworkObjectId % 97) : 0));
            return true;
        }

        /// <summary>Todos los trozos de esta rata saliendo de un sitio (la que revienta en el aire).</summary>
        public void Burst(Vector2 at, float power)
        {
            if (!Fx.GoreOn) return;
            foreach (var c in Slice(Look, Team, 2, splat, inj, true, Style))
            {
                bool limb = c.piece == Piece.FrontLeg || c.piece == Piece.BackLeg || c.piece == Piece.Arm || c.piece == Piece.Tail;
                if (limb && NetworkTurnManager.LimbsOn) { DestroySprite(c.sprite); continue; }
                Vector2 v = (Random.insideUnitCircle + Vector2.up * 0.6f).normalized * Random.Range(0.6f, 1f) * power;
                BodyParts.Throw(c.sprite, at + c.offset * 0.5f, v, Random.Range(300f, 900f) * (Random.value < 0.5f ? -1f : 1f), 3f, Scale050);
            }
        }

        // ============================================================
        //  LO QUE QUEDA EN EL SUELO (dibujos)
        // ============================================================
        public static Sprite Bake(Color32[] px, int w, int h, Vector2 pivot)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(pivot.x / w, pivot.y / h), PPU, 0, SpriteMeshType.FullRect);
        }

        private static readonly string[] Skull = { ".kkkkkk..", "kwwwwwwk.", "kwkkwwwwk", "kwkkwwwwk", "kwwwwkwwk", ".kwwwwwk.", ".kwkwkwk.", "..kkkkk.." };

        private static void Stamp(Color32[] px, int w, int h, int x0, int y0, string[] rows, bool flip, Color32 white)
        {
            for (int j = 0; j < rows.Length; j++) for (int i = 0; i < rows[j].Length; i++)
            {
                char c = rows[j][flip ? rows[j].Length - 1 - i : i]; if (c == '.') continue;
                int x = x0 + i, y = y0 + rows.Length - 1 - j; if (x < 0 || y < 0 || x >= w || y >= h) continue;
                px[y * w + x] = c == 'k' ? new Color32(22, 18, 22, 255) : c == 'r' ? new Color32(214, 44, 40, 255) : white;
            }
        }

        /// <summary>Montón de ceniza (con la calavera asomando) o charco de rata derretida.</summary>
        public static Sprite Remains(bool puddle, int seed, bool flip)
        {
            int w = puddle ? 52 : 40, h = puddle ? 12 : 18;
            var px = new Color32[w * h]; var r = new System.Random(seed);
            if (!puddle) Stamp(px, w, h, 15, 7, Skull, flip, new Color32(196, 190, 180, 255));
            for (int x = 1; x < w - 1; x++)
            {
                float q = (x - w * 0.5f) / (w * 0.5f);
                float top = puddle ? 4.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - q * q)) : 11f * Mathf.Pow(1f - Mathf.Abs(q), 1.25f) + (float)r.NextDouble() * 1.4f;
                for (int y = 0; y < top; y++)
                {
                    bool rim = y + 1 >= top || x <= 1 || x >= w - 2;
                    int n = r.Next(12);
                    px[y * w + x] = puddle ? (rim ? new Color32(196, 255, 92, 255) : n < 2 ? new Color32(150, 226, 60, 255) : new Color32(86, 168, 40, 240))
                                           : rim ? new Color32(150, 146, 144, 255) : n == 0 ? new Color32(255, 128, 40, 255) : n < 4 ? new Color32(70, 66, 68, 255) : new Color32(106, 102, 102, 255);
                }
            }
            if (puddle)
            {
                Stamp(px, w, h, 19, 2, Skull, flip, new Color32(222, 236, 190, 255));
                Stamp(px, w, h, 34, 3, new[] { ".w...w.", "wwwwwww", ".w...w." }, flip, new Color32(222, 236, 190, 255));
                Stamp(px, w, h, 10, 3, new[] { ".kkk.", "kwwwk", "kwrwk", "kwwwk", ".kkk." }, flip, new Color32(250, 246, 230, 255));
            }
            return Bake(px, w, h, new Vector2(w * 0.5f, h * (puddle ? 0.3f : 0.32f)));
        }
    }

    /// <summary>La animación de una muerte de arma (local en cada PC).</summary>
    public class WeaponDeathFx : MonoBehaviour
    {
        private const float P = 1f / 48f;   // un píxel de rata
        private RatAppearance look;
        private RatAppearance.Doll d;
        private Color32[] src;
        private SpriteRenderer sr;
        private byte style;
        private Vector2 pos, start;
        private float scale, from, t, vy, seed0, spare;
        private bool right, over, grounded;
        private int seed, step;
        private System.Random rng;
        private readonly List<(SpriteRenderer sr, Vector2 off, Vector2 vel)> bits = new();
        private SpriteRenderer extra;

        public void Init(RatAppearance look, RatAppearance.Doll doll, byte style, Vector2 at, float scale, bool right, float from, int seed)
        {
            this.look = look; d = doll; this.style = style; pos = start = at; this.scale = scale; this.right = right; this.from = Mathf.Sign(from); this.seed = seed;
            rng = new System.Random(seed);
            src = (Color32[])d.px.Clone();
            sr = gameObject.AddComponent<SpriteRenderer>();
            GameLights.Light(sr);
            sr.sprite = d.sprite; sr.sortingOrder = 63;
            transform.position = pos; transform.localScale = Vector3.one * scale;
            switch (style)
            {
                case NetworkHealth.DeathAsh: Sfx.Play(Sfx.Id.Burn, 1f); Fx.FireBurst(Mid, 0.7f); break;
                case NetworkHealth.DeathIce: Sfx.PlayPitched(Sfx.Id.Ding, 0.8f, 0.7f); break;
                case NetworkHealth.DeathMelt: Sfx.PlayPitched(Sfx.Id.Burn, 0.8f, 0.6f); break;
                case NetworkHealth.DeathFlat: Sfx.GoreDeath(); Say("¡CHOF!"); Fx.Dust(pos, Vector2.up, 10); break;
                case NetworkHealth.DeathHomeRun: Sfx.Play(Sfx.Id.Whack, 1f); Sfx.PlayPitched(Sfx.Id.Whistle, 0.6f, 1.4f); Fx.Impact(Mid, 1.6f); Fx.Blood(Mid, new Vector2(-this.from, 0.6f), 50f); break;
                case NetworkHealth.DeathSlices: Sfx.PlayPitched(Sfx.Id.Swish, 1f, 1.5f); break;
                case NetworkHealth.DeathCheese: Sfx.Play(Sfx.Id.Choir, 0.6f); break;
                case NetworkHealth.DeathRocket: Sfx.Play(Sfx.Id.Launch, 0.9f); break;
                case NetworkHealth.DeathSkewer: Sfx.PlayPitched(Sfx.Id.Twang, 0.9f, 0.7f); Sfx.Play(Sfx.Id.Squelch, 1f); Stake(); break;
            }
        }

        private Vector2 Mid => pos + Vector2.up * (0.34f * scale);
        private void Say(string s) => WorldDamagePopup.SpawnImpact(Mid + Vector2.up * 0.75f, s, new Color(1f, 0.93f, 0.4f));
        private Vector2 At(int x, int y) => pos + new Vector2(x + 0.5f - d.pivot.x, y + 0.5f - d.pivot.y) * (P * scale);
        private static float Ease(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        private void Update()
        {
            using var perfScope = PerfProbe.Time("cada fotograma: muertes de arma");
            float dt = Time.deltaTime;
            if (dt <= 0f || over) return;
            t += dt;
            if (style != NetworkHealth.DeathHomeRun && style != NetworkHealth.DeathRocket && style != NetworkHealth.DeathBalloon) FallToGround(dt);
            switch (style)
            {
                case NetworkHealth.DeathAsh: Ash(); break;
                case NetworkHealth.DeathIce: Ice(); break;
                case NetworkHealth.DeathMelt: Melt(); break;
                case NetworkHealth.DeathFlat: Flat(); break;
                case NetworkHealth.DeathHoles: Holes(); break;
                case NetworkHealth.DeathSkewer: Skewer(); break;
                case NetworkHealth.DeathHomeRun: HomeRun(dt); break;
                case NetworkHealth.DeathBalloon: Balloon(); break;
                case NetworkHealth.DeathSlices: Slices(dt); break;
                case NetworkHealth.DeathCheese: Cheese(); break;
                case NetworkHealth.DeathRocket: Rocket(dt); break;
                default: Finish(); break;
            }
        }

        private void FallToGround(float dt)
        {
            grounded = DestructibleTerrain.IsSolidAtWorld(pos + Vector2.down * 0.05f);
            if (grounded) { vy = 0f; }
            else
            {
                vy -= 14f * dt; float left = -vy * dt;
                while (left > 0f && !DestructibleTerrain.IsSolidAtWorld(pos + Vector2.down * 0.05f)) { pos.y -= Mathf.Min(left, 0.04f); left -= 0.04f; }
                if (pos.y < start.y - 60f) { Finish(); return; }
            }
            transform.position = pos;
        }

        private void Finish()
        {
            over = true;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (d != null && d.sprite != null) { Destroy(d.tex); Destroy(d.sprite); }
        }

        /// <summary>Deja en el suelo un dibujo nuevo (lo que queda de la rata).</summary>
        private void Leave(Sprite s, Vector2 at, float rot = 0f, float smoke = 0f, float bleed = 0f)
        {
            BodyParts.Throw(s, at, Vector2.zero, 0f, bleed, scale, rot, smoke);
            Finish();
        }

        private Color32 Tint(Color32 c, Color32 dark, Color32 light, float k)
        {
            float lum = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / 255f;
            var to = Color32.Lerp(dark, light, Mathf.Clamp01(lum * 1.5f)); to.a = 255;
            return Color32.Lerp(c, to, k);
        }

        // ---------------- CENIZAS: se tuesta, parpadea y se cae ----------------
        private void Ash()
        {
            float heat = t / 0.32f * d.h, gone = (t - 0.68f) / 0.5f;
            for (int i = 0; i < src.Length; i++)
            {
                if (src[i].a == 0) continue;
                int x = i % d.w, y = i / d.w;
                float noise = (float)((x * 7 + y * 13 + seed) % 9);
                if (gone > 0f && (1f - y / (float)d.h) + noise * 0.02f < gone * 1.2f)
                {
                    if (d.px[i].a != 0)
                    {
                        d.px[i] = default;
                        if ((x + y * 3) % 5 == 0) Fx.GrainFlight(At(x, y), pos + new Vector2(Random.Range(-0.35f, 0.35f), 0.05f), 0.3f, new Color32(110, 106, 106, 255), P * scale * 1.6f, false);
                    }
                    continue;
                }
                float edge = heat - y - noise;
                if (edge > 6f) { byte g = (byte)(30 + (x * 5 + y * 3) % 5 * 6); d.px[i] = (x * 11 + y * 17) % 23 == 0 && t < 0.9f ? new Color32(255, 110, 30, 255) : new Color32(g, (byte)(g - 3), g, 255); }
                else if (edge > 0f) d.px[i] = edge > 3f ? new Color32(220, 70, 20, 255) : new Color32(255, 214, 90, 255);
            }
            if (t > 0.34f && t < 0.76f && (int)(t * 11f) % 3 != 0)   // dos ojos que no entienden nada
                for (int dy = 0; dy < 3; dy++) for (int k = 0; k < 8; k++)
                {
                    if (k > 2 && k < 5) continue;
                    int x = d.eye.x + (right ? k - 5 : 5 - k), y = d.eye.y + dy - 1;
                    if (x >= 0 && y >= 0 && x < d.w && y < d.h) d.px[y * d.w + x] = k % 5 == 1 && dy == 1 ? new Color32(20, 16, 20, 255) : new Color32(250, 246, 236, 255);
                }
            d.Show();
            if (step == 0 && t > 0.36f) { step = 1; Fx.Wisp(Mid + Vector2.up * 0.3f, false); }
            if (step == 1 && t > 0.68f) { step = 2; Sfx.PlayPitched(Sfx.Id.Dig, 0.7f, 1.3f); }
            if (t > 1.25f) Leave(RatAppearance.Remains(false, seed, !right), pos + Vector2.up * 0.1f, 0f, 14f);
        }

        // ---------------- HIELO: se congela, se raja y ¡crash! ----------------
        private void Ice()
        {
            float k = Ease(t / 0.22f);
            if (t < 0.3f || step < 3)
            {
                for (int i = 0; i < src.Length; i++)
                {
                    if (src[i].a == 0) continue;
                    int x = i % d.w, y = i / d.w;
                    d.px[i] = Tint(src[i], new Color32(38, 92, 150, 255), new Color32(226, 248, 255, 255), k);
                    if (k > 0.9f && (x - y + seed) % 13 == 0) d.px[i] = new Color32(250, 254, 255, 255);
                }
                // rajas que van saliendo
                int cracks = t > 0.62f ? 5 : t > 0.45f ? 2 : 0;
                for (int c = 0; c < cracks; c++)
                {
                    var r = new System.Random(seed + c * 71);
                    float x = d.pivot.x + r.Next(-8, 9), y = r.Next(8, 26), a = (float)r.NextDouble() * 6.28f;
                    for (int n = 0; n < 22; n++)
                    {
                        int i = Mathf.RoundToInt(y) * d.w + Mathf.RoundToInt(x);
                        if (x > 0 && y > 0 && x < d.w - 1 && y < d.h - 1 && src[i].a != 0) d.px[i] = new Color32(14, 40, 78, 255);
                        a += ((float)r.NextDouble() - 0.5f) * 1.3f; x += Mathf.Cos(a); y += Mathf.Sin(a);
                    }
                }
                d.Show();
            }
            if (step == 0 && t > 0.45f) { step = 1; Sfx.PlayPitched(Sfx.Id.Crackle, 0.9f, 1.5f); }
            if (step == 1 && t > 0.62f) { step = 2; Sfx.PlayPitched(Sfx.Id.Crackle, 1f, 1.2f); }
            if (step >= 1) transform.position = pos + new Vector2(Mathf.Sin(t * 90f) * 0.012f, 0f);
            if (t < 0.85f) return;
            // Pedazos: cada píxel, con la semilla más cercana
            Sfx.PlayPitched(Sfx.Id.Ding, 1f, 1.5f); Sfx.PlayPitched(Sfx.Id.Crackle, 1f, 0.8f);
            const int n0 = 13; var sx = new float[n0]; var sy = new float[n0];
            for (int c = 0; c < n0; c++) { sx[c] = d.pivot.x + rng.Next(-17, 18); sy[c] = rng.Next(2, 34); }
            Shatter(n0, (x, y) => { int b = 0; float m = 1e9f; for (int c = 0; c < n0; c++) { float q = (x - sx[c]) * (x - sx[c]) + (y - sy[c]) * (y - sy[c]); if (q < m) { m = q; b = c; } } return b; },
                (c, at) => { Vector2 v = (at - Mid).normalized * Random.Range(1.5f, 4.5f) + Vector2.up * Random.Range(1f, 4.5f); BodyParts.Throw(lastCut, at, v, Random.Range(-500f, 500f), 0f, scale); });
            for (int i = 0; i < 34; i++) Fx.PixelDebris(Mid + Random.insideUnitCircle * 0.3f, Mid, new Color32(196, 232, 255, DestructibleTerrain.IceAlpha), P * scale * 1.5f);
            Fx.Sparks(Mid, 14, new Color(0.8f, 0.95f, 1f), 2f, 6f);
            CameraFollow.Instance?.Shake(0.12f, 0.2f);
            Finish();
        }

        private Sprite lastCut;
        /// <summary>Parte el muñeco en grupos de píxeles y llama con cada trozo ya hecho (en <see cref="lastCut"/>) y su sitio.</summary>
        private void Shatter(int n, Func<int, int, int> group, Action<int, Vector2> each)
        {
            var own = new int[d.px.Length];
            for (int i = 0; i < own.Length; i++) own[i] = d.px[i].a == 0 ? -1 : group(i % d.w, i / d.w);
            for (int c = 0; c < n; c++)
            {
                int x0 = d.w, y0 = d.h, x1 = -1, y1 = -1;
                for (int i = 0; i < own.Length; i++) { if (own[i] != c) continue; int x = i % d.w, y = i / d.w; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
                if (x1 < 0) continue;
                int w = x1 - x0 + 1, h = y1 - y0 + 1; var cut = new Color32[w * h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = (y + y0) * d.w + x + x0; if (own[i] == c) cut[y * w + x] = d.px[i]; }
                lastCut = RatAppearance.Bake(cut, w, h, new Vector2(w * 0.5f, h * 0.5f));
                each(c, pos + new Vector2(x0 + w * 0.5f - d.pivot.x, y0 + h * 0.5f - d.pivot.y) * (P * scale));
            }
        }

        // ---------------- DERRETIDA: chorrea hasta quedar en charco ----------------
        private void Melt()
        {
            float k = Mathf.Clamp01((t - 0.12f) / 1.05f), green = Ease(t / 0.4f);
            Array.Clear(d.px, 0, d.px.Length);
            for (int x = 0; x < d.w; x++)
            {
                float drip = 0.55f + 0.75f * Mathf.PerlinNoise(x * 0.33f, seed * 0.17f);
                float keep = Mathf.Max(0.07f, 1f - Mathf.Pow(k, 1.4f) * drip * 1.3f);
                for (int y = 0; y < d.h; y++)
                {
                    int i = y * d.w + x; if (src[i].a == 0) continue;
                    int ny = Mathf.FloorToInt(y * keep), nx = x + Mathf.RoundToInt(Mathf.Sin(y * 0.35f + t * 7f) * k * 1.6f);
                    if (nx < 0 || nx >= d.w) continue;
                    d.px[ny * d.w + nx] = Tint(src[i], new Color32(44, 84, 22, 255), new Color32(196, 250, 90, 255), green * (0.35f + 0.55f * k));
                }
            }
            d.Show();
            transform.localScale = new Vector3(1f + k * 0.55f, 1f, 1f) * scale;
            if (Time.time >= spare) { spare = Time.time + 0.09f; Fx.Sparks(Mid + Random.insideUnitCircle * 0.25f, 2, new Color(0.65f, 1f, 0.25f), 0.3f, 1.4f); if (step++ % 4 == 0) Fx.Steam(Mid + Vector2.up * 0.2f); }
            if (t > 1.2f) { Sfx.PlayPitched(Sfx.Id.Squelch, 0.9f, 0.7f); Leave(RatAppearance.Remains(true, seed, !right), pos + Vector2.up * 0.06f); }
        }

        // ---------------- TORTITA: plana, y al rato se despega como un papel ----------------
        private void Flat()
        {
            float sy = Mathf.Lerp(1f, 0.24f, Ease(t / 0.09f)), sx = Mathf.Lerp(1f, 1.7f, Ease(t / 0.09f));
            if (t < 0.35f) sy *= 1f + 0.5f * Mathf.Sin(t * 50f) * (0.35f - t);
            transform.localScale = new Vector3(sx, sy, 1f) * scale;
            if (step == 0 && t > 0.05f) { step = 1; Fx.Blood(pos, Vector2.right, 26f); Fx.Blood(pos, Vector2.left, 26f); CameraFollow.Instance?.Shake(0.18f, 0.2f); }
            if (t < 0.7f) return;
            if (step == 1) { step = 2; Sfx.PlayPitched(Sfx.Id.Pop, 0.7f, 0.8f); }
            float k = Mathf.Clamp01((t - 0.7f) / 0.8f);
            // Se despega y baja planeando como un papel: por delante, la rata entera; de canto, nada
            float face = Mathf.Sin(k * Mathf.PI) * Mathf.Abs(Mathf.Cos(k * 7f));
            transform.localScale = new Vector3(Mathf.Lerp(1.7f, 1.25f, face), Mathf.Lerp(0.24f, 1f, face), 1f) * scale;
            transform.position = pos + new Vector2(Mathf.Sin(k * 9f) * 0.16f, Mathf.Sin(k * Mathf.PI) * 0.75f);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * 9f) * 24f * (1f - k));
            if (k < 1f) return;
            // La plancha, ya dibujada así
            int w = Mathf.RoundToInt(d.w * 1.7f), h = Mathf.Max(6, Mathf.RoundToInt(d.h * 0.24f)); var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int u = Mathf.Min(d.w - 1, (int)(x / 1.7f)), v0 = y * d.h / h;
                for (int v = v0; v < Mathf.Min(d.h, v0 + d.h / h); v++) if (src[v * d.w + u].a != 0) { px[y * w + x] = src[v * d.w + u]; if ((v + u) % 3 == 0) break; }
            }
            Leave(RatAppearance.Bake(px, w, h, new Vector2(w * 0.5f, h * 0.4f)), pos + Vector2.up * 0.08f);
        }

        // ---------------- COLADOR: ratatatá, se mira los agujeros y cae ----------------
        private void Holes()
        {
            const int shots = 9;
            while (step < shots && t > 0.02f + step * 0.065f)
            {
                step++;
                int i = 0; for (int tries = 0; tries < 80; tries++) { i = rng.Next(src.Length); int yy = i / d.w; if (src[i].a != 0 && yy > 8 && yy < 36) break; }
                int cx = i % d.w, cy = i / d.w; float r = 1.7f + rng.Next(3) * 0.5f;
                for (int y = -5; y <= 5; y++) for (int x = -5; x <= 5; x++)
                {
                    int nx = cx + x, ny = cy + y; if (nx < 0 || ny < 0 || nx >= d.w || ny >= d.h) continue;
                    int j = ny * d.w + nx; float q = Mathf.Sqrt(x * x + y * y);
                    if (q <= r) d.px[j] = default; else if (q <= r + 1.3f && d.px[j].a != 0) d.px[j] = y > 0 ? new Color32(110, 10, 14, 255) : new Color32(214, 30, 30, 255);
                }
                for (int k = 1; k < 9; k++) { int j = (cy - (int)r - k) * d.w + cx; if (j >= 0 && d.px[j].a != 0) d.px[j] = new Color32(168, 16, 20, 255); }
                d.Show();
                Vector2 at = At(cx, cy);
                Fx.Spurt(at, new Vector2(-from * Random.Range(2f, 5f), Random.Range(0.5f, 2.5f))); if (step % 3 == 0) Fx.Blood(at, new Vector2(-from, 0.2f), 5f);
                Sfx.PlayPitched(Sfx.Id.Splat, 0.35f, Random.Range(1.1f, 1.5f));
                transform.position = pos + new Vector2(-from * 0.05f, 0f);
            }
            if (t > 0.66f && step == shots) { step++; Say("¿Hay corriente?"); Sfx.PlayPitched(Sfx.Id.Whoosh, 0.35f, 1.6f); }
            if (t < 1f) return;
            float f = Mathf.Clamp01((t - 1f) / 0.3f);
            transform.rotation = Quaternion.Euler(0f, 0f, from * 90f * f * f);
            if (f < 1f) return;
            Sfx.Plop(5f);
            Leave(RatAppearance.Bake(d.px, d.w, d.h, new Vector2(d.w * 0.5f, d.h * 0.36f)), pos + new Vector2(-from * 0.35f, 0.16f), from * 90f, 0f, 3f);
        }

        // ---------------- PINCHO MORUNO ----------------
        private void Stake()
        {
            const int w = 9, h = 74; var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                if (y < h - 8) { px[y * w + 4] = new Color32(150, 104, 56, 255); px[y * w + 5] = new Color32(98, 64, 34, 255); px[y * w + 3] = new Color32(32, 22, 18, 255); px[y * w + 6] = new Color32(32, 22, 18, 255); }
                else { int half = (h - 1 - y) / 2; for (int x = -half; x <= half; x++) px[y * w + 4 + x] = x < 0 ? new Color32(214, 218, 226, 255) : new Color32(136, 140, 150, 255); }
            }
            var go = new GameObject("Pincho");
            go.transform.localScale = Vector3.one * scale;
            extra = go.AddComponent<SpriteRenderer>();
            GameLights.Light(extra);
            extra.sprite = RatAppearance.Bake(px, w, h, new Vector2(4.5f, 5f)); extra.sortingOrder = 62;
        }

        private void Skewer()
        {
            float up = Mathf.Min(1f, t / 0.12f), slide = Mathf.Clamp01((t - 0.35f) / 1.1f);
            slide = Mathf.Floor(slide * 6f) / 6f + Ease(slide * 6f % 1f) / 6f;   // resbala a tironcitos
            float hgt = Mathf.Lerp(0f, 0.8f, up) - slide * 0.74f;
            extra.transform.position = pos + Vector2.down * Mathf.Lerp(1.4f, 0.05f, up) * scale;
            transform.position = pos + Vector2.up * hgt * scale;
            float kick = t < 1.2f ? Mathf.Sin(t * 34f) * 9f * (1.25f - t) : 0f;
            transform.rotation = Quaternion.Euler(0f, 0f, kick + slide * from * 8f);
            if (Time.time >= spare && t < 2.2f) { spare = Time.time + 0.1f; Fx.Drip(pos + Vector2.up * (hgt * scale + 0.05f)); }
            if (step == 0) { step = 1; Fx.Blood(Mid + Vector2.up * 0.5f, Vector2.up, 22f); Fx.GoreCubes(Mid, 5); }
            if (step == 1 && t > 0.3f) { step = 2; Say("Ñiiiic..."); Sfx.PlayPitched(Sfx.Id.Squeak, 0.6f, 0.6f); }
            if (t < 1.6f) return;
            // Se queda ahí clavada hasta que le vuelen el suelo
            if (t < 90f && grounded) return;
            BodyParts.Throw(extra.sprite, extra.transform.position + Vector3.up * 0.7f, Vector2.up, 200f, 0f, scale); Destroy(extra.gameObject);
            Leave(RatAppearance.Bake(d.px, d.w, d.h, new Vector2(d.w * 0.5f, d.h * 0.36f)), Mid, 90f, 0f, 1f);
        }

        // ---------------- HOME RUN: a las estrellas ----------------
        private void HomeRun(float dt)
        {
            const float fly = 0.95f;
            float k = Mathf.Clamp01(t / fly);
            if (extra == null)
            {
                pos = start + new Vector2(-from * 10f * t, 9.5f * t - 2f * t * t);
                transform.position = pos; transform.localScale = Vector3.one * (scale * Mathf.Lerp(1f, 0.08f, k * k)); transform.Rotate(0f, 0f, from * 1100f * dt);
                if (Time.time >= spare) { spare = Time.time + 0.03f; Fx.Drip(pos); Fx.TrailPuff(pos); }
            }
            if (k < 1f) return;
            if (extra == null)
            {
                sr.enabled = false; spare = t;
                string[] f = { ".....w.....", ".....w.....", "....www....", "....www....", "..wwwwwww..", "wwwwwwwwwww", "..wwwwwww..", "....www....", "....www....", ".....w.....", ".....w....." };
                var px = new Color32[121]; for (int i = 0; i < 121; i++) if (f[10 - i / 11][i % 11] == 'w') px[i] = new Color32(255, 250, 214, 255);
                var go = new GameObject("Estrella"); extra = go.AddComponent<SpriteRenderer>(); extra.sprite = RatAppearance.Bake(px, 11, 11, new Vector2(5.5f, 5.5f)); extra.sortingOrder = 95; go.transform.position = pos;
                Sfx.PlayPitched(Sfx.Id.Ding, 0.9f, 1.6f); WorldDamagePopup.SpawnImpact(start + new Vector2(-from * 1.2f, 1.9f), "¡HOME RUN!", new Color(1f, 0.93f, 0.4f));
            }
            float q = (t - spare) / 0.55f;
            extra.transform.localScale = Vector3.one * (Mathf.Sin(Mathf.Clamp01(q) * Mathf.PI) * 2.6f); extra.transform.Rotate(0f, 0f, 160f * dt);
            if (q >= 1f) { var s = extra.sprite; Destroy(extra.gameObject); Destroy(s.texture); Destroy(s); Finish(); }
        }

        // ---------------- GLOBO: se hincha, se hincha... ----------------
        private void Balloon()
        {
            float k = Mathf.Clamp01(t / 1.05f), puff = Mathf.Floor(k * 5f) / 5f + Mathf.Min(1f, k * 5f % 1f * 3f) / 5f;
            float s = 1f + puff * 1.15f, shake = k > 0.75f ? 0.03f : 0f;
            transform.localScale = new Vector3(s * (1f + 0.05f * Mathf.Sin(t * 40f)), s * 0.94f, 1f) * scale;
            pos = start + new Vector2(0f, puff * 0.35f);
            transform.position = pos + Random.insideUnitCircle * shake;
            int n = Mathf.FloorToInt(k * 5f);
            if (n >= step && k < 1f) { step = n + 1; Sfx.PlayPitched(Sfx.Id.Squeak, 0.5f, 0.8f + n * 0.2f); }
            for (int i = 0; i < src.Length; i++) if (src[i].a != 0) d.px[i] = Tint(src[i], new Color32(96, 34, 50, 255), new Color32(222, 236, 120, 255), puff * 0.55f);
            d.Show();
            if (k < 1f) return;
            Vector2 c = pos + Vector2.up * 0.6f * scale;
            Fx.Gibs(c, look != null ? look.Team : (Color32?)null); Fx.Sparks(c, 34, new Color(0.75f, 1f, 0.3f), 2f, 7f); Fx.GoreCubes(c, 14, 1.3f); Fx.Impact(c, 2f);
            Sfx.PlayPitched(Sfx.Id.Pop, 1f, 0.7f); Sfx.GoreDeath(); WorldDamagePopup.SpawnImpact(c + Vector2.up * 0.5f, "¡PLOP!", new Color(0.8f, 1f, 0.4f));
            if (look != null) { look.Burst(c, 8f); RatAppearance.SplatterAround(c, 3f, look.gameObject, 2); }
            CameraFollow.Instance?.Shake(0.25f, 0.3f);
            Finish();
        }

        // ---------------- LONCHAS: un momento de nada... y se escurre ----------------
        private const int Cuts = 5;
        private int Loncha(int x, int y) => Mathf.Clamp(Mathf.FloorToInt((y + (x - d.pivot.x) * 0.22f * (right ? 1f : -1f) - 3f) / 6.4f), 0, Cuts);
        private void Slices(float dt)
        {
            if (step == 0)
            {
                step = 1;
                for (int i = 0; i < src.Length; i++)   // el corte, en carne viva
                {
                    int x = i % d.w, y = i / d.w; if (src[i].a == 0) continue;
                    bool top = y + 1 < d.h && Loncha(x, y + 1) != Loncha(x, y), bot = y > 0 && Loncha(x, y - 1) != Loncha(x, y);
                    if (top || bot) d.px[i] = Mathf.Abs(x - d.pivot.x) < 2f ? new Color32(238, 228, 204, 255) : bot ? new Color32(140, 16, 22, 255) : new Color32(226, 78, 84, 255);
                }
            }
            if (t < 0.4f)   // solo se ven pasar los filos
            {
                int n = Mathf.FloorToInt(t / 0.05f);
                if (n < Cuts && n + 1 != step - 1) { step = n + 2; Fx.Sparks(Mid + new Vector2(from * 0.4f, (n - 2) * 0.13f), 4, Color.white, 3f, 7f); Sfx.PlayPitched(Sfx.Id.Swish, 0.6f, 1.4f + n * 0.1f); }
                return;
            }
            if (bits.Count == 0)
            {
                Shatter(Cuts + 1, Loncha, (c, at) =>
                {
                    var go = new GameObject("Loncha"); go.transform.position = at; go.transform.localScale = Vector3.one * scale;
                    var r = go.AddComponent<SpriteRenderer>(); GameLights.Light(r); r.sprite = lastCut; r.sortingOrder = 63 + c;
                    bits.Add((r, at - pos, new Vector2((c % 2 == 0 ? 1f : -1f) * (0.25f + c * 0.16f), 0f)));
                });
                sr.enabled = false; Sfx.PlayPitched(Sfx.Id.Squelch, 1f, 0.9f);
            }
            float k = (t - 0.4f) / 0.4f;
            foreach (var (r, off, vel) in bits) r.transform.position = pos + off + vel * (k * k * 0.55f);
            if (Time.time >= spare) { spare = Time.time + 0.05f; Fx.Drip(Mid + new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(-0.2f, 0.3f))); }
            if (k < 1f) return;
            foreach (var (r, off, vel) in bits) { BodyParts.Throw(r.sprite, r.transform.position, vel * 2.4f + Vector2.up * Random.Range(0f, 1.5f), vel.x * -160f, 2.5f, scale, 0f, 0f); Destroy(r.gameObject); }
            Fx.Blood(Mid, Vector2.up, 45f); Sfx.GoreDeath();
            Finish();
        }

        // ---------------- ESTATUA DE QUESO ----------------
        private void Cheese()
        {
            if (t < 0.6f)
            {
                float line = t / 0.45f * d.h;
                for (int i = 0; i < src.Length; i++)
                {
                    if (src[i].a == 0) continue;
                    int x = i % d.w, y = i / d.w;
                    if (y > line) continue;
                    var c = Tint(src[i], new Color32(168, 104, 18, 255), new Color32(255, 226, 104, 255), 0.94f);
                    if (line - y < 2f) c = new Color32(255, 252, 214, 255);
                    d.px[i] = c;
                }
                for (int n = 0; n < 11; n++)   // los ojos del queso
                {
                    var r = new System.Random(seed + n * 37); int cx = (int)d.pivot.x + r.Next(-12, 13), cy = r.Next(5, 32), rad = r.Next(1, 4);
                    for (int y = -rad; y <= rad; y++) for (int x = -rad; x <= rad; x++)
                    {
                        int nx = cx + x, ny = cy + y; if (nx < 1 || ny < 1 || nx >= d.w || ny >= d.h || ny > line || x * x + y * y > rad * rad + 1) continue;
                        int j = ny * d.w + nx; if (src[j].a != 0) d.px[j] = y > 0 || x < 0 ? new Color32(176, 112, 20, 255) : new Color32(222, 160, 44, 255);
                    }
                }
                d.Show();
                if (Time.time >= spare) { spare = Time.time + 0.05f; Fx.Sparks(pos + new Vector2(Random.Range(-0.3f, 0.3f), line * P * scale), 2, new Color(1f, 0.9f, 0.4f), 0.5f, 2f); }
            }
            float b = Mathf.Clamp01((t - 0.55f) / 0.35f);
            float q = t > 0.55f ? Mathf.Sin(b * Mathf.PI * 3f) * 0.16f * (1f - b) : 0f;
            transform.localScale = new Vector3(1f + q, 1f - q, 1f) * scale;
            if (step == 0 && t > 0.55f) { step = 1; Sfx.PlayPitched(Sfx.Id.Pop, 0.8f, 0.7f); Say("Curada 12 meses"); }
            if (t > 1f && (!grounded || t > 180f)) Leave(RatAppearance.Bake(d.px, d.w, d.h, new Vector2(d.w * 0.5f, d.h * 0.36f)), Mid, from * 40f);
        }

        // ---------------- COHETE ----------------
        private void Rocket(float dt)
        {
            if (t < 0.16f) { transform.position = start + Random.insideUnitCircle * 0.03f; Fx.JetFlame(start, 0.2f); return; }
            float q = t - 0.16f;
            pos = start + new Vector2(Mathf.Sin(q * 14f) * 0.12f, 2.2f * q + 5.6f * q * q);
            transform.position = pos; transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(q * 14f) * -12f);
            Fx.JetFlame(pos + Vector2.down * 0.05f, 0.24f);
            if (Time.time >= spare) { spare = Time.time + 0.03f; Fx.Sparks(pos, 3, new Color(1f, 0.8f, 0.3f), 0.5f, 2.5f); Fx.TrailPuff(pos); }
            if (q < 0.85f && !DestructibleTerrain.IsSolidAtWorld(pos + Vector2.up * 0.8f)) return;
            Vector2 c = pos + Vector2.up * 0.3f;
            foreach (var col in new[] { new Color(1f, 0.3f, 0.3f), new Color(0.35f, 0.7f, 1f), new Color(1f, 0.9f, 0.3f), new Color(0.5f, 1f, 0.45f), new Color(1f, 0.45f, 0.95f) }) Fx.Sparks(c, 22, col, 3f, 11f);
            Fx.Impact(c, 2.4f); Fx.GoreCubes(c, 12, 1.4f);
            Sfx.Play(Sfx.Id.Explosion, 0.7f); Sfx.Play(Sfx.Id.Crackle, 1f);
            WorldDamagePopup.SpawnImpact(c + Vector2.up * 0.4f, "¡Oooooh!", new Color(1f, 0.9f, 0.5f));
            if (look != null) look.Burst(c, 7f);
            CameraFollow.Instance?.Shake(0.2f, 0.3f);
            Finish();
        }
    }
}
