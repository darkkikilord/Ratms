using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — GORE: las muertes especiales (dibujadas con el dibujo de ESTA
    ///  rata) y lo que le pasa a la malherida:
    ///   · Decapitada / partida en dos (ver <see cref="NetworkHealth"/>).
    ///   · Carbonizada (y en rayos X si fue un rayo), ahogada (flota hinchada).
    ///   · Reguero y charco de sangre que crece bajo la rata herida.
    ///   · Tripas colgando cuando le queda muy poca vida.
    ///  Todo local (cada PC lo pinta igual a partir de la misma muerte).
    /// </summary>
    public partial class RatAppearance
    {
        // ==============================================================
        //  CORTAR EN DOS GRUPOS (cabeza/resto, arriba/abajo)
        // ==============================================================
        private struct Half { public Sprite sprite; public Vector2 offset; }

        /// <summary>
        ///  Parte el dibujo en dos: A = píxeles que cumplen <paramref name="inA"/>
        ///  (en coordenadas del lienzo y su trozo), B = el resto. El corte queda en
        ///  carne viva (sangre, carne y hueso).
        /// </summary>
        private (Half a, Half b) SplitTwo(System.Func<Piece, float, float, bool> inA, bool right)
        {
            var (mat, shade) = DrawMat(Frame.Idle0, Look, wound, splat, inj);
            var an = AnatomyOf(Look.body);
            int legsLost = inj & 3, armsLost = (inj >> 2) & 3;
            bool peg = (inj & 32) != 0;
            int yShift = legsLost >= 2 && !peg ? Mathf.Max(1, an.legH) : 0;
            var group = new sbyte[S * S];
            for (int i = 0; i < S * S; i++)
            {
                group[i] = -1;
                if (mat[i] == Empty) continue;
                float x = (i % S + 0.5f) / K, y = (i / S + 0.5f) / K + yShift;
                var p = Classify(an, x, y, legsLost >= 1, legsLost >= 2, armsLost >= 1 || Look.oneArm);
                group[i] = (sbyte)(inA(p, x, y) ? 0 : 1);
            }
            Half Build(int g)
            {
                var pm = new byte[S * S]; var ps = new sbyte[S * S];
                int n = 0; float sx = 0f, sy = 0f;
                var cutAt = new List<int>();
                for (int i = 0; i < S * S; i++)
                {
                    if (group[i] != g) continue;
                    pm[i] = mat[i]; ps[i] = shade[i];
                    int x = i % S, y = i / S;
                    bool edge = Other2(group, x - 1, y, g) || Other2(group, x + 1, y, g) || Other2(group, x, y - 1, g) || Other2(group, x, y + 1, g);
                    if (edge) cutAt.Add(i);
                    n++; sx += x + 0.5f; sy += y + 0.5f;
                }
                if (n == 0) return default;
                PaintCut(pm, ps, cutAt, i => group[i] == g, ribs: false);   // 0.99.3
                float cx = sx / n, cy = sy / n;
                if (!right) { Mirror(pm); Mirror(ps); cx = S - cx; }
                float pivotX = right ? PivotX * K : S - PivotX * K;
                return new Half { sprite = ToSprite(pm, ps, Look, Team, new Vector2(cx, cy)), offset = new Vector2((cx - pivotX) / PPU, (cy - PivotY * K) / PPU) };
            }
            return (Build(0), Build(1));
        }

        private static bool Other2(sbyte[] g, int x, int y, int me)
        {
            if (x < 0 || y < 0 || x >= S || y >= S) return false;
            sbyte o = g[y * S + x];
            return o >= 0 && o != me;
        }

        private float Scale050 => sr != null ? Mathf.Max(0.3f, (Mathf.Abs(sr.transform.lossyScale.x) + Mathf.Abs(sr.transform.lossyScale.y)) * 0.5f) : 1f;
        private Vector2 Pivot050 => sr != null ? (Vector2)sr.transform.position : (Vector2)transform.position;
        private bool Right050 => movement == null || movement.FacingRight;

        // ==============================================================
        //  DECAPITADA
        // ==============================================================
        public void GoreDecap(Vector2 body)
        {
            bool right = Right050;
            var (head, rest) = SplitTwo((p, x, y) => p == Piece.Head, right);
            float sc = Scale050;
            Vector2 pivot = Pivot050;
            // 0.99.3: la mitad de las veces la cabeza no vuela: REVIENTA (igual en todos los PCs)
            bool burst = health != null && ((health.NetworkObjectId * 7 + (ulong)health.MaxHealth) & 1) == 0;
            if (burst && head.sprite != null) { Fx.HeadBurst(pivot + head.offset * sc); DestroySprite(head.sprite); }
            else if (head.sprite != null)
                BodyParts.Throw(head.sprite, pivot + head.offset * sc, new Vector2((right ? 1f : -1f) * Random.Range(1.5f, 3.5f), Random.Range(7f, 10f)),
                                Random.Range(500f, 900f) * (right ? -1f : 1f), 3f, sc);
            if (rest.sprite == null) return;
            var go = new GameObject("SinCabeza");
            var run = go.AddComponent<HeadlessRun>();
            run.Init(rest.sprite, pivot + rest.offset * sc, sc, right ? 1f : -1f, pivot + head.offset * sc);
            Fx.Blood(pivot + head.offset * sc, Vector2.up, 60f);
            StumpSpurt.Attach(go.transform, pivot + rest.offset * sc + (head.offset - rest.offset) * (sc * 0.55f), Vector2.up, 1.8f, 1.35f);
            Fx.GoreCubes(pivot + head.offset * sc, 8);   // 0.99.9
            Fx.BloodRun(pivot, 6);
        }

        // ==============================================================
        //  PARTIDA POR LA MITAD
        // ==============================================================
        public void GoreSplit(Vector2 body)
        {
            bool right = Right050;
            var an = AnatomyOf(Look.body);
            float cut = an.by + 0.5f;
            // 0.99.3: el tajo no siempre es recto: va inclinado, distinto en cada rata
            float slope = health != null ? ((health.NetworkObjectId * 13 % 9) - 4f) * 0.16f : 0f;
            var (top, bottom) = SplitTwo((p, x, y) => y > cut + (x - an.bx) * slope || p == Piece.Head || p == Piece.Arm, right);
            float sc = Scale050;
            Vector2 pivot = Pivot050;
            Transform legs = null;
            if (bottom.sprite != null)
                legs = BodyParts.Throw(bottom.sprite, pivot + bottom.offset * sc, new Vector2((right ? -1f : 1f) * Random.Range(0.5f, 1.5f), 2f), Random.Range(-120f, 120f), 3f, sc);
            if (top.sprite == null) return;
            var go = new GameObject("MediaRata");
            go.AddComponent<CrawlingHalf>().Init(top.sprite, pivot + top.offset * sc, sc, right ? 1f : -1f);
            Fx.Blood(pivot + new Vector2(0f, (cut - PivotY) / U) * sc, Vector2.up, 50f);
            Fx.GoreCubes(pivot + new Vector2(0f, (cut - PivotY) / U) * sc, 12);   // 0.99.9
            GutRope.Tie(go.transform, legs);   // 0.99.3: se arrastra tirando de sus tripas
            Fx.BloodRun(pivot, 8);
        }

        // ==============================================================
        //  CARBONIZADA (y rayos X)
        // ==============================================================
        public void GoreCharred(Vector2 body, bool xray)
        {
            bool right = Right050;
            var charred = CharredSprite(right);
            float sc = Scale050;
            Vector2 center = body;
            if (xray)
            {
                var go = new GameObject("RayosX");
                go.AddComponent<XrayFlash>().Init(XraySprite(right), charred, center, sc, right);
                return;
            }
            Fx.Sparks(center, 12, new Color(1f, 0.55f, 0.15f, 1f), 1f, 4f);
            BodyParts.Throw(charred, center, new Vector2(0f, 1.5f), 0f, 0f, sc, right ? 90f : -90f, 25f);
        }

        /// <summary>El dibujo de la rata, negro de hollín, con brasas y las costillas asomando.</summary>
        private Sprite CharredSprite(bool right)
        {
            var (mat, shade) = DrawMat(Frame.Hurt, Look, 0, 0, inj);
            var an = AnatomyOf(Look.body);
            var rng = new System.Random(Look.variant * 11 + 5);
            for (int i = 0; i < S * S; i++)
            {
                if (mat[i] == Empty || mat[i] == Whisker) { if (mat[i] == Whisker) mat[i] = Empty; continue; }
                float x = (i % S + 0.5f) / K, y = (i / S + 0.5f) / K;
                bool ribs = Mathf.Abs(x - an.bx) < an.brx * 0.55f && (Mathf.Abs(i / S - Mathf.RoundToInt(an.by * K)) % 3 == 0) && Mathf.Abs(y - an.by) < an.bry * 0.5f;
                mat[i] = ribs ? Bone : (mat[i] == Eye || mat[i] == Pupil) ? Teeth : rng.Next(18) == 0 ? Ember : Felt;
                shade[i] = (sbyte)(rng.Next(3) - 1);
            }
            if (!right) { Mirror(mat); Mirror(shade); }
            return ToSprite(mat, shade, Look, new Color32(40, 34, 32, 255), new Vector2(S * 0.5f, S * 0.35f));
        }

        /// <summary>Radiografía: la silueta azul oscuro y los huesos blancos.</summary>
        private Sprite XraySprite(bool right)
        {
            var (mat, _) = DrawMat(Frame.Hurt, Look, 0, 0, inj);
            var an = AnatomyOf(Look.body);
            var px = new Color32[S * S];
            var blue = new Color32(26, 46, 110, 230);
            var bone = new Color32(236, 244, 255, 255);
            for (int i = 0; i < S * S; i++) if (mat[i] != Empty && mat[i] != Whisker) px[i] = blue;
            void P(float x, float y) { int ix = Mathf.RoundToInt(x * K), iy = Mathf.RoundToInt(y * K); if (ix >= 0 && iy >= 0 && ix < S && iy < S) px[iy * S + ix] = bone; }
            // Cráneo y ojo
            for (float t = 0f; t < Mathf.PI * 2f; t += 0.2f) P(an.hx + Mathf.Cos(t) * (an.hrx - 0.8f), an.hy + Mathf.Sin(t) * (an.hry - 0.8f));
            P(an.hx + 2f, an.hy); P(an.hx + 2f, an.hy + 1f);
            for (float x = an.hx + an.hrx * 0.5f; x < an.hx + an.hrx + an.snoutLen - 1f; x += 0.7f) P(x, an.hy - 1.3f);   // mandíbula
            // Columna, costillas, pelvis
            for (float t = 0f; t <= 1f; t += 0.06f) P(Mathf.Lerp(an.hx - 1f, an.tailX, t), Mathf.Lerp(an.hy - an.hry, an.tailY + 1f, t));
            for (int k = -2; k <= 2; k++) for (float d = -an.brx * 0.6f; d <= an.brx * 0.6f; d += 0.8f) P(an.bx + d, an.by + k * 1.6f + 0.5f);
            // Patas
            for (int y = 1; y <= 1 + an.legH; y++) { P(an.backLegX + 1, y); P(an.frontLegX + 1, y); }
            // Cola
            for (float t = 0f; t <= 1f; t += 0.08f) P(an.tailX - 8f * t, an.tailY + 3f * t * t);
            if (!right)
                for (int y = 0; y < S; y++) for (int x = 0; x < S / 2; x++) { int a = y * S + x, b = y * S + S - 1 - x; (px[a], px[b]) = (px[b], px[a]); }
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.35f), PPU, 0, SpriteMeshType.FullRect);
        }

        // ==============================================================
        //  AHOGADA
        // ==============================================================
        public void GoreDrowned(Vector2 body, bool sea)
        {
            bool right = Right050;
            var (mat, shade) = DrawMat(Frame.Hurt, Look, wound, splat, inj);
            // Ojos en X y piel pálida (se tiñe al dibujar)
            for (int i = 0; i < S * S; i++) if (mat[i] == Eye || mat[i] == Pupil) mat[i] = Brow;
            if (!right) { Mirror(mat); Mirror(shade); }
            var sprite = ToSprite(mat, shade, Look, Team, new Vector2(S * 0.5f, S * 0.35f));
            float sc = Scale050;
            if (sea)
            {
                var go = new GameObject("Ahogada");
                go.AddComponent<FloatingCorpse>().Init(sprite, body.x, sc);
            }
            else BodyParts.Throw(sprite, body, new Vector2(0f, 2f), 0f, 0f, sc * 1.1f, 180f, 0f);   // patas arriba
        }

        // ==============================================================
        //  RATA MALHERIDA: reguero, charco y tripas
        // ==============================================================
        private float nextTrail, nextPool, poolGrow, nextPulse;
        private Vector2 poolAt;
        private SpriteRenderer guts;

        /// <summary>Lo llama <c>LateUpdate</c> cada fotograma.</summary>
        private void Gore050Tick()
        {
            if (health == null) health = GetComponent<NetworkHealth>();
            bool dead = health == null || health.IsDead.Value;
            float frac = dead || health.MaxHealth <= 0 ? 1f : health.CurrentHealth.Value / (float)health.MaxHealth;
            bool gore = Fx.GoreOn && !dead;
            var col = GetComponent<Collider2D>();
            Vector2 feet = col != null ? new Vector2(col.bounds.center.x, col.bounds.min.y) : (Vector2)transform.position;

            if (gore && frac < 0.5f)
            {
                bool moving = Mathf.Abs(vx) > 0.4f;
                var bloodC = new Color32(148, 12, 16, 255);
                if (moving && Time.time >= nextTrail)
                {
                    nextTrail = Time.time + 0.22f;
                    Ratms.World.DestructibleTerrain.StainAtWorld(feet + Vector2.down * 0.05f, bloodC, 1, 0.8f);
                    poolGrow = 0f;
                }
                else if (!moving && frac < 0.35f && Time.time >= nextPool)
                {
                    // Quieta y sangrando: el charco crece poco a poco
                    nextPool = Time.time + 1.1f;
                    if (Vector2.Distance(poolAt, feet) > 0.3f) { poolAt = feet; poolGrow = 0f; }
                    poolGrow = Mathf.Min(poolGrow + 1f, 5f);
                    Ratms.World.DestructibleTerrain.StainAtWorld(poolAt + Vector2.down * 0.05f + new Vector2(Random.Range(-0.1f, 0.1f), 0f), bloodC, Mathf.RoundToInt(poolGrow), 0.6f);
                    if (poolGrow >= 2f) Ratms.World.DestructibleTerrain.StainAtWorld(poolAt + new Vector2(Random.Range(-0.08f, 0.04f), -0.02f), new Color32(212, 34, 32, 255), 1, 0.8f);   // 0.99.9: brillo del charco
                }
            }

            // 0.99.9: muy malherida, la barriga suelta un chorrito a pulsos cada poco
            if (gore && frac < 0.25f && sr != null && sr.enabled && Time.time >= nextPulse)
            {
                if (nextPulse > 0f)
                {
                    var an = AnatomyOf(Look.body);
                    float side = Right050 ? 1f : -1f;
                    Vector2 wound0 = Pivot050 + new Vector2(side * (an.bx + an.bdx - PivotX), an.by - PivotY) / U * Scale050;
                    StumpSpurt.Attach(transform, wound0, new Vector2(side, 0.9f), 0.8f, 0.5f);
                }
                nextPulse = Time.time + Random.Range(2.2f, 3.6f);
            }

            // Tripas colgando por debajo de la barriga con menos del 25 %
            bool showGuts = gore && frac < 0.25f && sr != null && sr.enabled;
            if (showGuts && guts == null)
            {
                var go = new GameObject("Tripas");
                go.transform.SetParent(sr.transform, false);
                guts = go.AddComponent<SpriteRenderer>();
                Ratms.World.GameLights.Light(guts);
                guts.sprite = GutsSprite();
                guts.sortingOrder = sr.sortingOrder + 1;
            }
            if (guts != null)
            {
                if (guts.gameObject.activeSelf != showGuts) guts.gameObject.SetActive(showGuts);
                if (showGuts)
                {
                    var an = AnatomyOf(Look.body);
                    bool right = Right050;
                    float bx = (an.bx + an.bdx - PivotX) / U, by = (an.by - an.bry * 0.55f - PivotY) / U;
                    guts.transform.localPosition = new Vector3(right ? bx : -bx, by, 0f);
                    guts.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 4f) * 14f - vx * 6f);
                    guts.flipX = !right;
                }
            }
        }

        private static Sprite gutsSprite;
        private static Sprite GutsSprite()
        {
            if (gutsSprite != null) return gutsSprite;
            string[] rows =
            {
                "..rrr....",
                ".rPPPr...",
                ".rPpPPr..",
                "..rrPPPr.",
                "...rrPpPr",
                "..rPPPPr.",
                ".rPpPPr..",
                ".rPPrr...",
                ".rPpPr...",
                "..rPPPr..",
                "...rPpr..",
                "...rPr...",
                "....r....",
            };
            int H = rows.Length, W = rows[0].Length;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char ch = rows[H - 1 - y][x];
                    Color32 c = ch == 'P' ? new Color32(214, 112, 120, 255) : ch == 'p' ? new Color32(240, 150, 156, 255) : ch == 'r' ? new Color32(120, 16, 20, 255) : new Color32(0, 0, 0, 0);
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return gutsSprite = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.4f, 1f), PPU);
        }
    }

    // =====================================================================
    //  COMPORTAMIENTOS DE LOS CADÁVERES (locales)
    // =====================================================================
    /// <summary>El cuerpo sin cabeza da unos pasos echando sangre y se desploma.</summary>
    public class HeadlessRun : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Vector2 start, neck;
        private float dir, scale, t;

        public void Init(Sprite s, Vector2 at, float sc, float d, Vector2 neckAt)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            Ratms.World.GameLights.Light(sr);
            sr.sprite = s; sr.sortingOrder = 61;
            transform.position = at; transform.localScale = Vector3.one * sc;
            start = at; dir = d; scale = sc; neck = neckAt - at;
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: RatAppearance.Gore050.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            t += Time.deltaTime;
            const float walk = 1.5f, fall = 0.35f;
            float k = Mathf.Min(t, walk);
            Vector2 p = start + new Vector2(dir * k * 0.8f, Mathf.Abs(Mathf.Sin(k * 9f)) * 0.06f);
            if (Ratms.World.DestructibleTerrain.IsSolidAtWorld(p + new Vector2(dir * 0.3f, 0f))) p.x = transform.position.x;   // choca: se queda
            transform.position = p;
            if (t < walk && Fx.GoreOn && Random.value < Time.deltaTime * 20f)
                Fx.Blood(p + neck, Vector2.up + new Vector2(Random.Range(-0.3f, 0.3f), 0f), 14f);   // surtidor
            if (t >= walk)
            {
                float f = Mathf.Clamp01((t - walk) / fall);
                transform.rotation = Quaternion.Euler(0f, 0f, -dir * 90f * f);
                if (f >= 1f)
                {
                    BodyParts.Throw(sr.sprite, transform.position, Vector2.zero, 0f, 3f, scale, -dir * 90f, 0f);
                    sr.sprite = null;
                    Destroy(gameObject);
                }
            }
        }
    }

    /// <summary>La mitad de arriba se arrastra a tirones con los brazos y se queda quieta.</summary>
    public class CrawlingHalf : MonoBehaviour
    {
        private SpriteRenderer sr;
        private float dir, scale, t, nextPull;

        public void Init(Sprite s, Vector2 at, float sc, float d)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            Ratms.World.GameLights.Light(sr);
            sr.sprite = s; sr.sortingOrder = 61;
            transform.position = at; transform.localScale = Vector3.one * sc;
            dir = d; scale = sc;
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: RatAppearance.Gore050.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            t += Time.deltaTime;
            // Cae hasta el suelo
            Vector2 p = transform.position;
            if (!Ratms.World.DestructibleTerrain.IsSolidAtWorld(p + Vector2.down * 0.15f)) p.y -= 4f * Time.deltaTime;
            if (t < 1.8f && Time.time >= nextPull)
            {
                nextPull = Time.time + 0.4f;
                if (!Ratms.World.DestructibleTerrain.IsSolidAtWorld(p + new Vector2(dir * 0.35f, 0.05f))) p.x += dir * 0.12f;   // ¡un tirón!
                if (Fx.GoreOn) { Fx.Drip(p + new Vector2(-dir * 0.2f, -0.1f)); Ratms.World.DestructibleTerrain.StainAtWorld(p + new Vector2(-dir * 0.2f, -0.18f), new Color32(118, 10, 12, 255), 1, 0.9f); }
                transform.rotation = Quaternion.Euler(0f, 0f, dir * Random.Range(-6f, 6f));
            }
            transform.position = p;
            if (t >= 2.4f)
            {
                BodyParts.Throw(sr.sprite, transform.position, Vector2.zero, 0f, 2f, scale, transform.eulerAngles.z, 0f);
                sr.sprite = null;
                Destroy(gameObject);
            }
        }
    }

    /// <summary>Rayos X: parpadea el esqueleto con chispas y queda la rata frita.</summary>
    public class XrayFlash : MonoBehaviour
    {
        private SpriteRenderer sr;
        private Sprite xray, charred;
        private float t, scale;
        private bool right;

        public void Init(Sprite xr, Sprite ch, Vector2 at, float sc, bool r)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            Ratms.World.GameLights.Light(sr);
            sr.sortingOrder = 62;
            transform.position = at; transform.localScale = Vector3.one * sc;
            xray = xr; charred = ch; scale = sc; right = r;
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: RatAppearance.Gore050.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            t += Time.deltaTime;
            bool on = ((int)(t * 14f)) % 2 == 0;
            sr.sprite = on ? xray : charred;
            if (Random.value < Time.deltaTime * 25f) Fx.Sparks((Vector2)transform.position + Random.insideUnitCircle * 0.4f, 2, new Color(0.7f, 0.9f, 1f, 1f), 1f, 4f);
            if (t >= 1.1f)
            {
                BodyParts.Throw(charred, transform.position, new Vector2(0f, 1f), 0f, 0f, scale, right ? 90f : -90f, 25f);
                Destroy(gameObject);
            }
        }
    }

    /// <summary>La ahogada flota hinchada boca arriba, mecida por las olas y el viento, toda la partida.</summary>
    public class FloatingCorpse : MonoBehaviour
    {
        private SpriteRenderer sr;
        private float x, phase, nextBubble;

        public void Init(Sprite s, float atX, float sc)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            Ratms.World.GameLights.Light(sr);
            sr.sprite = s; sr.sortingOrder = 6;
            sr.color = new Color(0.82f, 0.9f, 0.95f, 1f);
            transform.localScale = new Vector3(sc * 1.18f, sc * 1.1f, 1f);   // hinchada
            transform.rotation = Quaternion.Euler(0f, 0f, 180f);             // boca arriba
            x = atX; phase = Random.value * 6f;
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: RatAppearance.Gore050.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            var sea = Ratms.World.WaterDeathZone.Current;
            if (sea == null) return;
            x += NetworkTurnManager.WindAcceleration * 0.03f * Time.deltaTime;
            float bob = Mathf.Sin(Time.time * 1.6f + phase) * 0.06f;
            transform.position = new Vector3(x, sea.SurfaceY + 0.05f + bob, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, 180f + Mathf.Sin(Time.time * 1.1f + phase) * 6f);
            if (Time.time >= nextBubble) { nextBubble = Time.time + Random.Range(1.5f, 4f); Fx.Sparks((Vector2)transform.position + Vector2.up * 0.1f, 1, new Color(0.8f, 0.9f, 1f, 0.8f), 0.3f, 0.8f); }
        }
    }
}
