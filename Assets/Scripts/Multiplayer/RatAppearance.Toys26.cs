using System.Collections.Generic;
using Ratms.World;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.26 — Lo que lleva la rata encima (o debajo): el globo gordo que la sube, el cañón de circo con ella
    ///  asomando, el carro del súper a toda velocidad y la GIGANTE, con más detalle y pisando de verdad.
    ///  Es solo dibujo: la física sigue en NetworkPlayerMovement.Status*.cs.
    /// </summary>
    public partial class RatAppearance
    {
        /// <summary>Pruebas: lo que se ha visto.</summary>
        public static int TestSteps, TestPrints, TestSparks, TestCannons, TestPops;
        private NetworkTrenchArsenal arms26;

        private void ToyTick(float dt)
        {
            if (sr == null || movement == null) return;
            if (arms26 == null) arms26 = movement.GetComponent<NetworkTrenchArsenal>();
            bool alive = health != null && !health.IsDead.Value;
            GiantTick(alive); BalloonTick(alive, dt); CartTick(alive, dt); CannonTick(alive, dt); TomatoTick(dt); ShowTick(dt);
            float rise = Mathf.Max(0f, movement.Body.visual - 1.15f) * 0.85f; if (cannonWas) rise += 0.35f + 0.75f * Mathf.Clamp01(movement.WeaponForwardPublic.y); else if (cartWas) rise += 0.42f; LabelRise = Mathf.MoveTowards(LabelRise, rise, dt * 4f);
        }
        private void OnDestroy() => ToyClear();
        /// <summary>Lo que tiene que subir el cartel de vida para no taparle la cara (gigante, en el cañón o en el carro).</summary>
        public float LabelRise { get; private set; }
        private void ToyClear()
        {
            ShowClear();
            foreach (var o in new Object[] { bal, balLine, cartBack, cartFront, cannon, cannonTrail, cannonWheel }) if (o is Component c && c != null) Destroy(c.gameObject);
            foreach (var w in cartWheels) if (w != null) Destroy(w.gameObject);
            foreach (var s in splats) if (s.sr != null) Destroy(s.sr.gameObject);
            splats.Clear();
        }

        // ==============================================================
        //  LA GIGANTE
        // ==============================================================
        private float lastStepX, quakeAt = -9f, quakeK; private bool stepFoot;
        /// <summary>Desde qué tamaño se dibuja con más detalle.</summary>
        private const float FineFrom = 1.4f;
        private static readonly Dictionary<Sprite, (Sprite s, float used)> fine = new();
        private static readonly List<Sprite> stale = new();

        /// <summary>El mismo dibujo al doble de resolución: contornos sin escalones y pelo a pelo.</summary>
        private static Sprite Fine(Sprite s)
        {
            if (s == null || !s.texture.isReadable) return s;
            if (fine.TryGetValue(s, out var e) && e.s != null) { fine[s] = (e.s, Time.time); return e.s; }
            if (fine.Count > 70)
            {
                stale.Clear(); foreach (var kv in fine) if (kv.Key == null || Time.time - kv.Value.used > 4f) stale.Add(kv.Key);
                foreach (var k in stale) { var old = fine[k].s; fine.Remove(k); if (old != null) { Destroy(old.texture); Destroy(old); } }
            }
            var tex = s.texture; var r = s.rect; int w = (int)r.width, h = (int)r.height, W2 = w * 2, H2 = h * 2; var all = tex.GetPixels32(); var o = new Color32[W2 * H2];
            Color32 P(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? default : all[(y + (int)r.y) * tex.width + x + (int)r.x];
            static bool Eq(Color32 a, Color32 b) => a.a < 20 && b.a < 20 || a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
            static int Far(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    Color32 c = P(x, y), up = P(x, y + 1), dn = P(x, y - 1), lf = P(x - 1, y), rt = P(x + 1, y), a = c, b = c, d = c, e2 = c;   // a b arriba, d e2 abajo
                    if (!Eq(up, dn) && !Eq(lf, rt)) { if (Eq(lf, up)) a = up; if (Eq(up, rt)) b = rt; if (Eq(lf, dn)) d = lf; if (Eq(dn, rt)) e2 = rt; }
                    // pelo: solo donde el dibujo es liso (ni ojos, ni contornos, ni letras)
                    if (c.a > 200 && c.r + c.g + c.b > 110 && Far(c, up) < 70 && Far(c, dn) < 70 && Far(c, lf) < 70 && Far(c, rt) < 70)
                    {
                        float n = World.Scenery.Pix.Hash(x, y / 2, 7); if (n < 0.2f) { a = Tone(a, 1.2f); d = Tone(d, 1.12f); } else if (n > 0.8f) { b = Tone(b, 0.8f); e2 = Tone(e2, 0.88f); }
                    }
                    int q = y * 2 * W2 + x * 2; o[q] = d; o[q + 1] = e2; o[q + W2] = a; o[q + W2 + 1] = b;
                }
            var t2 = new Texture2D(W2, H2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; t2.SetPixels32(o); t2.Apply();
            var made = Sprite.Create(t2, new Rect(0, 0, W2, H2), new Vector2(s.pivot.x / w, s.pivot.y / h), s.pixelsPerUnit * 2f, 0, SpriteMeshType.FullRect); fine[s] = (made, Time.time); return made;
        }
        private static Color32 Tone(Color32 c, float k) => new((byte)Mathf.Clamp(c.r * k, 0f, 255f), (byte)Mathf.Clamp(c.g * k, 0f, 255f), (byte)Mathf.Clamp(c.b * k, 0f, 255f), c.a);

        /// <summary>El suelo ha temblado cerca: da un botecito.</summary>
        private void Quake(float k) { if (Time.time - quakeAt < 0.2f) return; quakeAt = Time.time; quakeK = k; if (k > 0.05f) MakeFace(Face.Alert, 0.5f); }

        private void GiantTick(bool alive)
        {
            float size = movement.SizeMul.Value, vis = movement.Body.visual; if (vis >= FineFrom) sr.sprite = Fine(sr.sprite);
            float q = (Time.time - quakeAt) / 0.24f; if (q < 1f && roll == Roll.None && Mathf.Abs(vy) < 1f) sr.transform.position += Vector3.up * (Mathf.Sin(q * Mathf.PI) * quakeK);
            if (!alive || size < 1.3f || roll != Roll.None) { lastStepX = transform.position.x; return; }
            float x = transform.position.x, stride = 0.42f * size; if (Mathf.Abs(x - lastStepX) > stride * 3f || Mathf.Abs(vy) > 2.5f) { lastStepX = x; return; }
            // entre pisada y pisada se balancea; al apoyar, se hunde
            if (Mathf.Abs(vx) > 0.3f) { float k = Mathf.Clamp01(Mathf.Abs(x - lastStepX) / stride), lift = Mathf.Sin(k * Mathf.PI); sr.transform.position += Vector3.up * (lift * 0.07f * size); sr.transform.rotation = Quaternion.Euler(0f, 0f, (stepFoot ? 4.5f : -4.5f) * lift) * sr.transform.rotation; }
            if (Mathf.Abs(x - lastStepX) < stride) return;
            lastStepX = x; stepFoot = !stepFoot; TestSteps++; stretchVel -= 2.2f;
            Vector2 feet = sr.transform.position; feet.x += (movement.FacingRight ? 0.18f : -0.18f) * size;
            Fx.LandDust(feet, Mathf.Min(0.6f, 0.12f * size)); Sfx.Play(Sfx.Id.Thud, Mathf.Clamp01(0.2f + size * 0.1f), 0.1f); CameraFollow.Instance?.Shake(Mathf.Min(0.22f, 0.045f * size), 0.16f);
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m != movement && m.IsSpawned && m.TryGetComponent<RatAppearance>(out var o)) { float d = Vector2.Distance(m.transform.position, feet); if (d < 1.6f * size + 1.5f) o.Quake(0.055f * size * (1f - d / (1.6f * size + 1.7f))); }
            Footprint(feet, size);
        }

        /// <summary>La huella: una pisada oscura con grietas. Se pinta en la tierra, así que vuela con ella.</summary>
        private static void Footprint(Vector2 feet, float size)
        {
            float gy = float.NaN; for (float y = feet.y + 0.25f; y > feet.y - 0.4f; y -= 0.03f) if (DestructibleTerrain.IsSolidAtWorld(new Vector2(feet.x, y))) { gy = y; break; }
            if (float.IsNaN(gy) || !DestructibleTerrain.TrySampleColorAround(new Vector2(feet.x, gy - 0.05f), 0.3f, out var c)) return;
            TestPrints++; var dark = new Color32((byte)(c.r * 0.42f), (byte)(c.g * 0.4f), (byte)(c.b * 0.4f), 255); float w = 0.19f * size;
            for (float dx = -w; dx <= w; dx += 0.055f) DestructibleTerrain.StainAtWorld(new Vector2(feet.x + dx, gy - 0.02f), dark, 1, 0.7f);
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Lerp(-155f, -25f, k / 4f) * Mathf.Deg2Rad, len = (0.16f + 0.1f * Random.value) * size; Vector2 p = new(feet.x + Mathf.Cos(a) * w * 0.8f, gy);
                for (float s = 0f; s < len; s += 0.045f) { a += Random.Range(-0.3f, 0.3f); p += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.045f; DestructibleTerrain.StainAtWorld(p, dark, 0, 0.75f * (1f - s / len * 0.6f)); }
            }
        }

        /// <summary>Se aplasta al caer (dibujo).</summary>
        public void Squash(float k) => stretchVel -= k;
        /// <summary>Se gira hacia <paramref name="x"/> (solo su dueño puede).</summary>
        public void LookAt(float x) { if (movement != null) movement.FaceTowards(x); }

        // ==============================================================
        //  EL GLOBO
        // ==============================================================
        private SpriteRenderer bal; private LineRenderer balLine; private float balAt = -9f, balSway, balSwayV, balLow; private bool balOn;
        /// <summary>El centro del globo ahora mismo (null: no lleva). Lo usa el servidor para pincharlo.</summary>
        public Vector2? BalloonAt => balOn && bal != null ? (Vector2)bal.transform.position + Vector2.up * 0.8f : null;

        private void BalloonTick(bool alive, float dt)
        {
            bool on = alive && movement.BalloonOn.Value;
            if (on != balOn)
            {
                balOn = on; if (on) { balAt = Time.time; balSway = 0f; balLow = 0f; MakeFace(Face.Shock, 1.2f); }
                if (bal != null) { bal.enabled = on; balLine.enabled = on; }
            }
            if (!on) return;
            if (bal == null) { bal = GadgetArt.New("GloboAtado", GadgetArt.Balloon(), 63); balLine = Rope("CordelGlobo", 0.045f, new Color(1f, 0.97f, 0.9f), 57, 9); }
            float t = Time.time - balAt, inf = Mathf.Clamp01(t / 0.75f), grow = Mathf.Lerp(0.16f, 1f, 1f - (1f - inf) * (1f - inf)) + (inf < 1f ? Mathf.Sin(t * 34f) * 0.04f : 0f);
            float wind = NetworkTurnManager.Instance != null ? NetworkTurnManager.Instance.Wind.Value : 0f, want = Mathf.Clamp(wind * 26f - vx * 7f, -32f, 32f) + Mathf.Sin(Time.time * 1.9f) * 6f; balSwayV += ((want - balSway) * 14f - balSwayV * 3.2f) * dt; balSway += balSwayV * dt;
            Vector2 neck = (Vector2)sr.transform.position + Vector2.up * 0.5f * DrawScale; float a = (90f - balSway) * Mathf.Deg2Rad; Vector2 up = new(Mathf.Cos(a), Mathf.Sin(a));
            float len = 0.35f + 0.95f * inf; bool roof = DestructibleTerrain.IsSolidAtWorld(neck + up * (len + 1.45f * grow)); balLow = Mathf.MoveTowards(balLow, roof ? 0.85f : 0f, dt * 2.5f); len = Mathf.Max(0.2f, len - balLow);   // con techo, se pega a la rata
            Vector2 knot = neck + up * len; float puls = Mathf.Sin(Time.time * 5f) * 0.02f; bal.transform.SetPositionAndRotation(knot, Quaternion.Euler(0f, 0f, -balSway * 0.8f)); bal.transform.localScale = new Vector3(grow * (1f + puls), grow * (1f - puls), 1f);
            for (int i = 0; i < 9; i++) { float k = i / 8f; Vector2 p = Vector2.Lerp(neck, knot, k) + new Vector2(Mathf.Sin(k * Mathf.PI) * (0.07f * Mathf.Sin(Time.time * 3f) + balSwayV * 0.0006f), 0f); balLine.SetPosition(i, p); }
            // cuelga y patalea
            if (Mathf.Abs(vy) > 0.25f || inf >= 1f && !Ground(sr.transform.position).HasValue)
            {
                var tr = sr.transform; Vector3 hook = neck; var rot = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 5.2f) * 11f + balSway * 0.35f); tr.position = hook + rot * (tr.position - hook); tr.rotation = rot * tr.rotation;
                var kick = FaceFrame(Face.Panic, Frame.Walk0 + (int)(Time.time * 11f) % 4); if (kick != null) sr.sprite = movement.Body.visual >= FineFrom ? Fine(kick) : kick;
            }
        }
        /// <summary>¡Plop!</summary>
        public void BalloonPop() { Vector2 at = BalloonAt ?? (Vector2)transform.position + Vector2.up * 2f; TestPops++; Fx.BalloonPop(at); MakeFace(Face.Panic, 1.4f); }

        private static LineRenderer Rope(string name, float width, Color c, int order, int points)
        {
            var lr = new GameObject(name).AddComponent<LineRenderer>(); lr.sharedMaterial = GameLights.Lit; lr.startWidth = lr.endWidth = width; lr.startColor = lr.endColor = c; lr.positionCount = points; lr.sortingOrder = order; lr.numCapVertices = 2; return lr;
        }

        // ==============================================================
        //  EL CARRO
        // ==============================================================
        private SpriteRenderer cartBack, cartFront; private readonly SpriteRenderer[] cartWheels = new SpriteRenderer[2]; private bool cartWas; private float cartAng, cartRoll, nextSpark, nextStreak, nextRattle;

        private void CartTick(bool alive, float dt)
        {
            bool on = alive && movement.CartOn.Value;
            if (on && cartFront == null)
            {
                cartBack = GadgetArt.New("CarroDetras", GadgetArt.Cart(false), 4); cartFront = GadgetArt.New("Carro", GadgetArt.Cart(true), 59);
                for (int i = 0; i < 2; i++) cartWheels[i] = GadgetArt.New("Rueda", GadgetArt.CartWheel(), 60);
            }
            if (cartFront == null) return;
            if (on != cartWas) { cartWas = on; cartAng = 0f; cartBack.enabled = cartFront.enabled = cartWheels[0].enabled = cartWheels[1].enabled = on; if (on) MakeFace(Face.Grin, 7f); }
            if (!on) return;
            float side = movement.FacingRight ? 1f : -1f, speed = Mathf.Abs(vx), k = Mathf.InverseLerp(2.5f, 9f, speed); Vector2 feet = sr.transform.position;
            float? gl = Ground(feet + Vector2.left * 0.42f), gr = Ground(feet + Vector2.right * 0.42f); float want = gl.HasValue && gr.HasValue ? Mathf.Atan2(gr.Value - gl.Value, 0.84f) * Mathf.Rad2Deg : side * Mathf.Clamp(vy * 4f, -35f, 25f); cartAng = Mathf.LerpAngle(cartAng, want, 1f - Mathf.Exp(-14f * dt));
            var rot = Quaternion.Euler(0f, 0f, cartAng); Vector2 at = feet + Random.insideUnitCircle * (0.018f * k) + Vector2.up * 0.02f;
            cartBack.sortingOrder = sr.sortingOrder - 4;   // la carga, siempre detrás de la rata
            foreach (var c in new[] { cartBack, cartFront }) { c.transform.SetPositionAndRotation(at, rot); c.flipX = side < 0f; }
            cartRoll -= vx * dt / 0.17f * Mathf.Rad2Deg; for (int i = 0; i < 2; i++) cartWheels[i].transform.SetPositionAndRotation(at + (Vector2)(rot * new Vector3(i == 0 ? -0.46f : 0.46f, 0.15f, 0f)), Quaternion.Euler(0f, 0f, cartRoll));
            var tr = sr.transform; tr.rotation = rot * Quaternion.Euler(0f, 0f, -side * 5f * k) * tr.rotation; tr.position = at + (Vector2)(rot * new Vector3(-side * 0.02f, 0.66f + 0.03f * Mathf.Abs(Mathf.Sin(Time.time * 17f)) * k, 0f));
            if (k <= 0f) return;
            float now = Time.time;
            if (now >= nextSpark && gl.HasValue && speed > 3.5f) { nextSpark = now + Mathf.Lerp(0.06f, 0.016f, k); TestSparks++; Fx.WheelSpark(at + (Vector2)(rot * new Vector3(-side * (Random.value < 0.5f ? 0.5f : -0.45f), 0.03f, 0f)), -side, k); }
            if (now >= nextStreak) { nextStreak = now + Mathf.Lerp(0.09f, 0.022f, k); Fx.SpeedLine(at + new Vector2(-side * Random.Range(0.5f, 1.2f), Random.Range(0.1f, 1.15f)), new Vector2(vx, vy) * 0.45f, k); }
            if (now >= nextRattle) { nextRattle = now + Mathf.Lerp(0.2f, 0.08f, k); Sfx.PlayPitched(Sfx.Id.Metal, 0.06f + 0.1f * k, 1.5f + 0.7f * k); }
        }
        private static float? Ground(Vector2 at) { for (float y = at.y + 0.55f; y > at.y - 0.55f; y -= 0.04f) if (DestructibleTerrain.IsSolidAtWorld(new Vector2(at.x, y))) return y; return null; }

        // ==============================================================
        //  EL CAÑÓN DE CIRCO
        // ==============================================================
        private SpriteRenderer cannon, cannonWheel, cannonTrail; private bool cannonWas; private float cannonRoll, cannonLastX, shotUntil, nextShotPuff, nextFuse; private bool cannonSpent; private Vector2 lastPuff;
        private static readonly Dictionary<Sprite, Sprite> busts = new();

        /// <summary>De la cintura para arriba (lo demás va dentro del cañón).</summary>
        private static Sprite Bust(Sprite s)
        {
            if (s == null) return null; if (busts.TryGetValue(s, out var b) && b != null) return b;
            if (busts.Count > 60) { foreach (var v in busts.Values) if (v != null) Destroy(v); busts.Clear(); }
            var r = s.rect; float cut = Mathf.Floor(s.pivot.y + 0.36f * s.pixelsPerUnit); if (cut >= r.height - 4f) return s;
            return busts[s] = Sprite.Create(s.texture, new Rect(r.x, r.y + cut, r.width, r.height - cut), new Vector2(s.pivot.x / r.width, (s.pivot.y - cut) / (r.height - cut)), s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private void CannonTick(bool alive, float dt)
        {
            bool held = alive && arms26 != null && arms26.HoldsCannon; if (!held) cannonSpent = false; bool on = held && !cannonSpent;
            if (on && cannon == null) { cannonTrail = GadgetArt.New("Cureña", GadgetArt.CannonTrail(), 56); cannon = GadgetArt.New("Cañon", GadgetArt.CannonBarrel(), 57); cannonWheel = GadgetArt.New("RuedaCañon", GadgetArt.CannonWheel(), 58); }
            if (on != cannonWas) { cannonWas = on; if (cannon != null) cannon.enabled = cannonWheel.enabled = cannonTrail.enabled = on; cannonLastX = transform.position.x; if (on) { TestCannons++; Fx.Dust(sr.transform.position, Vector2.up, 6); Sfx.Play(Sfx.Id.Metal, 0.5f, 0.1f); } }
            if (on)
            {
                Vector2 feet = sr.transform.position, dir = movement.WeaponForwardPublic; float side = dir.x < 0f ? -1f : 1f, x = transform.position.x, load = arms26.ChargeFraction;
                Vector2 axle = CannonAxle(feet, side) + (load > 0f ? Random.insideUnitCircle * (0.012f + 0.03f * load) : Vector2.zero); cannonRoll -= (x - cannonLastX) / 0.45f * Mathf.Rad2Deg; cannonLastX = x;
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg; cannon.transform.SetPositionAndRotation(axle, Quaternion.Euler(0f, 0f, ang)); cannon.flipY = side < 0f; cannonWheel.transform.SetPositionAndRotation(axle, Quaternion.Euler(0f, 0f, cannonRoll)); cannonTrail.transform.SetPositionAndRotation(axle, Quaternion.identity); cannonTrail.flipX = side < 0f;
                // ella, asomando por la boca
                var tr = sr.transform; float peek = 0.02f * Mathf.Sin(Time.time * 3f) - 0.13f * load; tr.SetPositionAndRotation(axle + dir * (GadgetArt.CannonMouth - 0.29f * DrawScale + peek), Quaternion.Euler(0f, 0f, ang - 90f)); sr.sprite = Bust(sr.sprite); if (load > 0f) MakeFace(Face.Panic, 0.2f);
                // la mecha
                if (Time.time >= nextFuse) { nextFuse = Time.time + (load > 0f ? 0.03f : 0.09f); Fx.FuseSpark(axle - dir * (0.5f - 0.2f * load) + new Vector2(-dir.y, dir.x) * (side * 0.42f)); }
                return;
            }
            // disparada: estela de humo hasta que se para
            if (Time.time > shotUntil) return; float v = new Vector2(vx, vy).magnitude; if (!alive || Time.time > shotUntil - 2.6f && v < 2.5f) { shotUntil = 0f; return; }
            Vector2 c = (Vector2)sr.transform.position + Vector2.up * 0.4f * DrawScale; if ((c - lastPuff).sqrMagnitude > 0.05f) { Fx.CannonTrail(lastPuff == Vector2.zero ? c : lastPuff, c); lastPuff = c; }
        }
        private static Vector2 CannonAxle(Vector2 feet, float side) => feet + new Vector2(-side * 0.12f, 0.45f);

        /// <summary>(Todos) ¡Fuego!: el cañón se queda ahí humeando y ella sale volando.</summary>
        public void CannonShot(Vector2 dir)
        {
            Vector2 feet = sr != null ? (Vector2)sr.transform.position : (Vector2)transform.position; if (cannonWas && cannon != null) feet = (Vector2)cannonTrail.transform.position - CannonAxle(Vector2.zero, dir.x < 0f ? -1f : 1f);
            cannonSpent = true; shotUntil = Time.time + 3f; lastPuff = Vector2.zero; CannonLeft.Leave(CannonAxle(feet, dir.x < 0f ? -1f : 1f), dir); MakeFace(Face.Panic, 2.2f);
            if (cannon != null) { cannon.enabled = cannonWheel.enabled = cannonTrail.enabled = false; cannonWas = false; }
        }

        // ==============================================================
        //  TOMATAZOS
        // ==============================================================
        private struct Stuck { public SpriteRenderer sr; public Vector2 off; public float t0; }
        private readonly List<Stuck> splats = new();
        /// <summary>Le acaban de estampar un tomate.</summary>
        public void TomatoHit(Vector2 from)
        {
            stretchVel -= 1.6f; MakeFace(Random.value < 0.5f ? Face.Shock : Face.Gulp, 1f); if (splats.Count > 9 || sr == null) return;
            var s = GadgetArt.New("Tomatazo", GadgetArt.Splat(Random.Range(0, 4)), sr.sortingOrder + 1); s.transform.localScale = Vector3.one * Random.Range(0.5f, 0.75f); splats.Add(new Stuck { sr = s, off = new Vector2(Mathf.Sign(from.x - transform.position.x) * Random.Range(-0.05f, 0.24f), Random.Range(0.22f, 0.78f)), t0 = Time.time });
        }
        private void TomatoTick(float dt)
        {
            for (int i = splats.Count - 1; i >= 0; i--)
            {
                var s = splats[i]; float t = Time.time - s.t0; if (t > 6f || s.sr == null) { if (s.sr != null) Destroy(s.sr.gameObject); splats.RemoveAt(i); continue; }
                s.sr.transform.position = sr.transform.TransformPoint(new Vector3(s.off.x, Mathf.Max(0.08f, s.off.y - t * 0.05f), 0f)); s.sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((6f - t) / 1.2f));
            }
        }
    }

    /// <summary>0.99.26 — El cañón vacío: recula, humea y se desmonta.</summary>
    public class CannonLeft : MonoBehaviour
    {
        private SpriteRenderer barrel, wheel, trail; private Vector2 axle, dir; private float t0, nextSmoke, side, fall; private const float Life = 3.4f;
        public static void Leave(Vector2 axle, Vector2 dir)
        {
            var c = new GameObject("CañonVacio").AddComponent<CannonLeft>(); c.axle = axle; c.dir = dir; c.t0 = Time.time; c.side = dir.x < 0f ? -1f : 1f;
            c.trail = GadgetArt.New("Cureña", GadgetArt.CannonTrail(), 56, c.transform); c.barrel = GadgetArt.New("Tubo", GadgetArt.CannonBarrel(), 57, c.transform); c.wheel = GadgetArt.New("Rueda", GadgetArt.CannonWheel(), 58, c.transform); c.LateUpdate();
            Fx.CannonBlast(axle + dir * GadgetArt.CannonMouth, dir);
        }
        private void LateUpdate()
        {
            float t = Time.time - t0; if (t > Life) { Fx.Dust(axle, Vector2.up, 8); Destroy(gameObject); return; }
            float r = Mathf.Exp(-3.2f * t) * Mathf.Sin(Mathf.Min(1f, t * 9f) * Mathf.PI * 0.5f) * 0.55f; Vector2 at = axle - new Vector2(side * r, 0f);
            // si le quitan el suelo, cae
            if (!DestructibleTerrain.IsSolidAtWorld(at + Vector2.down * 0.52f) && !DestructibleTerrain.IsSolidAtWorld(at + new Vector2(0.2f, -0.52f))) { fall += 12f * Time.deltaTime; axle.y -= fall * Time.deltaTime; } else fall = 0f;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + side * 16f * Mathf.Exp(-4f * t) * Mathf.Cos(t * 15f); barrel.flipY = side < 0f; trail.flipX = side < 0f;
            barrel.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, ang)); wheel.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, side * r / 0.45f * Mathf.Rad2Deg)); trail.transform.position = at;
            if (t > Life - 0.5f) { var c = new Color(1f, 1f, 1f, (Life - t) / 0.5f); barrel.color = wheel.color = trail.color = c; }
            if (Time.time >= nextSmoke && t < 2.6f) { nextSmoke = Time.time + 0.07f + t * 0.05f; Fx.MuzzleSmoke(at + (Vector2)(barrel.transform.rotation * Vector3.right) * GadgetArt.CannonMouth, 1f - t / 2.8f); }
        }
    }
}
