using System.Collections.Generic;
using Ratms.World;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — ARMAS QUE PESAN. Todo es dibujo y local: no cambia ni dónde acaba la rata ni a dónde va el tiro.
    ///   • COZ: cada disparo echa a la rata hacia atrás; las pequeñas acaban de culo.
    ///   • CAÑÓN AL ROJO: la metralleta se pone roja, humea y se enfría poco a poco.
    ///   • CADA UNA SE CARGA A SU MANERA al sacarla (la bazuca a patadas, la escopeta cartucho a cartucho...).
    ///   • EL DISPARO MUEVE EL AIRE: tumba la hierba, levanta polvo y le vuela el sombrero a quien esté al lado.
    ///  Quien dibuja un arma en la mano llama a <see cref="Held"/>; quien dispara, a <see cref="Shot"/> (en todos los PC).
    /// </summary>
    [DefaultExecutionOrder(200)]   // después de colocar el arma (0) y la granada (100)
    public class WeaponFeel : MonoBehaviour
    {
        private class State
        {
            public NetworkPlayerMovement rat;
            public SpriteRenderer sr; public W id; public int seen = -1;   // arma en la mano este fotograma
            public float back, backVel, tilt, side = 1f;                   // coz
            public float sitUntil; public int burst; public float lastShot = -9f;
            public float heat, nextSmoke, nextOuch;                        // al rojo
            public SpriteRenderer glow; public Sprite glowOf;
            public float loadAt = -9f; public W loading = W.None; public int step;   // recarga
            public SpriteRenderer prop;
            public WeaponGrip.Rig grip; public RatAppearance look; public float lean;   // 0.99.22: las patas que la agarran
            public Vector3 homePos; public Quaternion homeRot; public bool hasHome;   // las que cuelgan del prefab
        }

        private static WeaponFeel instance;
        private static readonly Dictionary<NetworkPlayerMovement, State> all = new();
        private static readonly Dictionary<Sprite, Sprite> hot = new();
        private static readonly List<NetworkPlayerMovement> dead = new();
        private static readonly Color Ember = new(1f, 0.42f, 0.12f);

        /// <summary>Para las pruebas: lo máximo que se ha visto.</summary>
        public static float TestBack, TestHeat; public static int TestSat, TestHats, TestLoads;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("[ArmasQuePesan]"); DontDestroyOnLoad(go);
            instance = go.AddComponent<WeaponFeel>();
        }

        /// <summary>Pruebas: cuántas patas se le ven agarrando el arma.</summary>
        public static int TestPaws(NetworkPlayerMovement r) => all.TryGetValue(r, out var s) && s.grip != null ? s.grip.paws : 0;
        private static State Of(NetworkPlayerMovement r)
        {
            if (!all.TryGetValue(r, out var s)) all[r] = s = new State { rat = r };
            return s;
        }

        /// <summary>El arma que esta rata lleva en la mano, recién colocada (se llama en cada LateUpdate).</summary>
        public static void Held(NetworkPlayerMovement rat, SpriteRenderer sr, W id)
        {
            if (rat == null || sr == null) return;
            var s = Of(rat); s.sr = sr; s.id = id; s.seen = Time.frameCount;
        }

        // ==============================================================
        //  COZ
        // ==============================================================
        /// <summary>Lo que pega la coz de cada arma (0 = nada).</summary>
        private static float KickOf(W w) => w switch
        {
            W.MachineGun => 0.24f, W.Pistol => 0.5f, W.Roulette => 0.9f, W.Shotgun => 1f, W.Bazooka => 1f, W.Mortar => 0.8f, W.Sniper => 1.35f, W.RatCannon => 1.6f, W.Flamethrower => 0.05f, _ => 0.5f,
        };

        /// <summary>(Todos) Alguien ha disparado desde <paramref name="at"/>. Si no es de una rata (helicóptero), no pasa nada.</summary>
        public static void Shot(Vector2 at, Vector2 dir, W w)
        {
            var tm = NetworkTurnManager.Instance;
            var rat = tm != null ? tm.CurrentRat : null;
            if (rat == null || rat.Health == null || (rat.Health.BodyCenter - at).sqrMagnitude > 4f) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : rat.WeaponForward;
            var s = Of(rat);
            float k = KickOf(w), light = 1f / Mathf.Clamp(rat.Body.visual <= 0f ? 1f : rat.Body.visual, 0.6f, 1.6f);
            s.side = dir.x >= 0f ? 1f : -1f;
            s.backVel += k * 5.2f * light;
            s.loading = W.None;
            s.burst = Time.time - s.lastShot < 0.5f ? s.burst + 1 : 1; s.lastShot = Time.time;
            if (w == W.MachineGun)
            {
                s.heat = Mathf.Min(1f, s.heat + 0.075f);
                TestHeat = Mathf.Max(TestHeat, s.heat);
            }
            // Las pequeñas no aguantan: de culo (con la metralleta, al final de la ráfaga)
            if (light > 1.12f && (k >= 0.9f || s.burst == 9) && Time.time > s.sitUntil)
            {
                s.sitUntil = Time.time + 1.1f; TestSat++;
                RatVoice.Say(rat, RatVoice.Kind.Ouch);
                Fx.Dust((Vector2)rat.transform.position + Vector2.down * 0.3f, Vector2.up, 6);
            }
            if (k >= 0.8f) Air(rat, at, dir, k);
        }

        /// <summary>El cuerpo entero: lo llama <see cref="RatAppearance"/> después de colocar los pies.</summary>
        public static void PoseBody(NetworkPlayerMovement rat, Transform body)
        {
            GaleTilt(rat, body);
            if (rat == null || !all.TryGetValue(rat, out var s)) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            s.backVel += (-s.back * 30f - s.backVel * 9f) * dt;
            s.back = Mathf.Clamp(s.back + s.backVel * dt, 0f, 0.42f);
            if (s.back <= 0f && s.backVel < 0f) s.backVel = 0f;
            TestBack = Mathf.Max(TestBack, s.back);
            float sit = Time.time < s.sitUntil ? Mathf.Clamp01((s.sitUntil - Time.time) / 0.25f) * Mathf.Clamp01((1.1f - (s.sitUntil - Time.time)) / 0.12f) : 0f;
            // 0.99.22: con el arma en la mano, el cuerpo acompaña a la puntería
            bool aiming = s.seen >= Time.frameCount - 1;
            if (aiming && s.back < 0.02f && sit <= 0f) s.side = rat.FacingRight ? 1f : -1f;
            s.lean = Mathf.Lerp(s.lean, aiming ? Mathf.Clamp(rat.AimDegrees, -70f, 85f) * 0.15f - (WeaponGrip.TwoHands(s.id) ? 3f : 0f) : 0f, 1f - Mathf.Exp(-12f * dt));
            float want = s.back * 38f + sit * 48f + LoadTilt(s) + s.lean;
            s.tilt = Mathf.Lerp(s.tilt, want, 1f - Mathf.Exp(-22f * dt));
            if (s.back < 0.002f && Mathf.Abs(s.tilt) < 0.1f) return;
            float x = -s.side * s.back;
            // Que no atraviese una pared por detrás: es solo dibujo, pero cantaría
            if (s.back > 0.05f && DestructibleTerrain.IsSolidAtWorld((Vector2)body.position + new Vector2(x - s.side * 0.2f, 0.45f))) x = 0f;
            body.position += new Vector3(x, sit * -0.06f, 0f);
            body.rotation = body.rotation * Quaternion.Euler(0f, 0f, s.side * s.tilt);
        }

        // ==============================================================
        //  EL DISPARO MUEVE EL AIRE
        // ==============================================================
        private static void Air(NetworkPlayerMovement shooter, Vector2 at, Vector2 dir, float k)
        {
            LivingGround.Puff(at + dir * 0.6f, dir, 1.6f + k * 1.2f, k);
            Distortion.Shockwave(at + dir * 0.25f, 0.7f + 0.5f * k, 0.35f * k);
            float g = Weather050.GroundBelow(at.x + dir.x * 0.5f, FindLand());
            if (at.y - g < 1.6f && at.y > g) for (int i = -1; i <= 1; i++) Fx.Dust(new Vector2(at.x + dir.x * 0.5f + i * 0.35f, g + 0.05f), new Vector2(dir.x * 0.6f + i * 0.4f, 0.7f), 3);
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || m == shooter || m.Health == null || m.Health.IsDead.Value) continue;
                Vector2 d = m.Health.BodyCenter - at;
                if (d.magnitude > 1.5f + k * 0.8f || Vector2.Dot(d.normalized, dir) < -0.2f) continue;
                var look = m.GetComponent<RatAppearance>();
                if (look != null && look.HatOff(dir * 3.5f + Vector2.up * 4.5f)) TestHats++;
            }
        }

        // ==============================================================
        //  0.99.22: VENTILADOR (aspas girando y ratas inclinadas)
        // ==============================================================
        private static NetworkPlayerMovement galeRat; private static Vector2 galeAt, galeDir; private static float galeRange, galeFrom = -10f, galeUntil = -10f;
        private static SpriteRenderer fanSr, blades; private static Sprite bladeSprite; private static float bladeTurn;
        public static float TestGaleTilt;

        public static void Gale(NetworkPlayerMovement who, Vector2 at, Vector2 dir, float range, float seconds) { galeRat = who; galeAt = at; galeDir = dir.normalized; galeRange = range; galeFrom = Time.time; galeUntil = Time.time + seconds; }

        private static void GaleTilt(NetworkPlayerMovement rat, Transform body)
        {
            if (rat == null || rat == galeRat || Time.time > galeUntil || rat.Health == null) return;
            Vector2 d = rat.Health.BodyCenter - galeAt; float m = d.magnitude;
            if (m > galeRange || m < 0.05f || Vector2.Dot(d / m, galeDir) < 0.7f) return;
            float k = (1f - m / galeRange) * Mathf.Clamp01((galeUntil - Time.time) * 4f) * Mathf.Clamp01((Time.time - galeFrom) * 6f);
            float deg = -Mathf.Sign(galeDir.x) * (12f + 22f * k + Mathf.Sin(Time.time * 31f) * 4f) * Mathf.Clamp01(k * 3f);
            body.rotation = body.rotation * Quaternion.Euler(0f, 0f, deg); TestGaleTilt = Mathf.Max(TestGaleTilt, Mathf.Abs(deg));
        }

        private static void DrawFan()
        {
            bool on = Time.time < galeUntil + 0.5f && galeRat != null;
            if (!on) { if (blades != null) { blades.enabled = false; fanSr.enabled = false; } return; }
            if (blades == null)
            {
                fanSr = new GameObject("Ventilador").AddComponent<SpriteRenderer>(); GameLights.Light(fanSr); fanSr.sprite = WeaponArt.FanIcon(); fanSr.sortingOrder = 60;
                blades = new GameObject("Aspas").AddComponent<SpriteRenderer>(); GameLights.Light(blades); blades.sprite = Blades(); blades.sortingOrder = 61;
            }
            Transform t = fanSr.transform; bool mine = all.TryGetValue(galeRat, out var s) && s.sr != null && s.id == W.Fan && s.seen == Time.frameCount && s.sr.enabled;
            fanSr.enabled = !mine; blades.enabled = true;
            if (mine) t = s.sr.transform; else { t.position = galeAt - galeDir * 0.35f; t.localScale = Vector3.one; t.rotation = Quaternion.identity; }
            var b = fanSr.sprite.bounds; float flip = mine && s.sr.flipY ? -1f : 1f;
            Vector3 c = t.TransformPoint(new Vector3(b.center.x, flip * (b.max.y - 5.5f / 32f), 0f));
            bladeTurn += 1500f * Mathf.Clamp01((galeUntil + 0.5f - Time.time) / 0.5f) * Time.deltaTime;
            blades.transform.SetPositionAndRotation(c, Quaternion.Euler(0f, 0f, -bladeTurn)); blades.transform.localScale = t.lossyScale;
        }
        private static Sprite Blades()
        {
            if (bladeSprite != null) return bladeSprite;
            string[] r = { "...LL....", "..LMM....", "...MM..L.", "....oMMML", ".MMooo.ML", "LMMMo....", ".L..MM...", "....MML..", "....LL..." };
            var x = new Texture2D(9, 9, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int j = 0; j < 9; j++) for (int i = 0; i < 9; i++) x.SetPixel(i, 8 - j, r[j][i] switch { 'L' => new Color(0.95f, 0.97f, 1f), 'M' => new Color(0.62f, 0.72f, 0.82f), 'o' => new Color(0.75f, 0.2f, 0.18f), _ => Color.clear });
            x.Apply(false); bladeSprite = Sprite.Create(x, new Rect(0, 0, 9, 9), new Vector2(0.5f, 0.5f), 32f); bladeSprite.hideFlags = HideFlags.DontSave; return bladeSprite;
        }

        private static DestructibleTerrain land;
        private static DestructibleTerrain FindLand() { if (land == null) land = FindFirstObjectByType<DestructibleTerrain>(); return land; }

        // ==============================================================
        //  CADA FOTOGRAMA: el arma en la mano
        // ==============================================================
        private void LateUpdate()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: WeaponFeel");
            var tm = NetworkTurnManager.Instance;
            var turn = tm != null && !tm.GameEnded.Value ? tm.CurrentRat : null;
            if (turn != null) FindPrefabGun(turn);
            foreach (var kv in all)
            {
                var s = kv.Value;
                if (kv.Key == null) { dead.Add(kv.Key); continue; }
                bool held = s.sr != null && s.seen == Time.frameCount && s.sr.enabled && s.sr.gameObject.activeInHierarchy;
                s.heat = Mathf.Max(0f, s.heat - Time.deltaTime * (Time.time - s.lastShot < 0.4f ? 0f : 0.14f));
                if (held) PoseGun(s);
                if (s.look == null) s.look = s.rat.GetComponent<RatAppearance>();
                if (held) WeaponGrip.Place(ref s.grip, s.look, s.sr, s.id); else WeaponGrip.Hide(s.grip, s.look);
                Heat(s, held);
                if (s.prop != null && (!held || s.loading == W.None)) s.prop.enabled = false;
            }
            foreach (var d in dead) { WeaponGrip.Clear(all[d].grip); if (all[d].glow != null) Destroy(all[d].glow.gameObject); if (all[d].prop != null) Destroy(all[d].prop.gameObject); all.Remove(d); }
            dead.Clear();
            DrawFan();
        }

        /// <summary>La bazuca y la granada no se colocan solas: cuelgan del prefab. Se parte siempre de su sitio.</summary>
        private static void FindPrefabGun(NetworkPlayerMovement rat)
        {
            var skin = rat.GetComponent<WeaponSkin>(); if (skin == null) return;
            var menu = rat.GetComponentInChildren<WeaponsMenuUI>(); if (menu == null) return;
            var w = menu.SelectedWeapon;
            var sr = w == W.Bazooka ? skin.Bazooka : w is W.Grenade or W.ClusterBomb ? skin.Grenade : null;
            if (sr == null || !sr.enabled || !sr.gameObject.activeInHierarchy) return;
            var s = Of(rat);
            if (s.sr != sr || !s.hasHome) { if (s.hasHome && s.sr != null) s.sr.transform.SetLocalPositionAndRotation(s.homePos, s.homeRot); s.homePos = sr.transform.localPosition; s.homeRot = sr.transform.localRotation; s.hasHome = true; }
            sr.transform.SetLocalPositionAndRotation(s.homePos, s.homeRot);
            Held(rat, sr, w);
        }

        private static void PoseGun(State s)
        {
            var t = s.sr.transform;
            t.position += (Vector3)WeaponGrip.Tuck(s.id, s.rat.WeaponForward);   // 0.99.22: arrimada al cuerpo (la bazuca, al hombro)
            // El arma va con el cuerpo: si la coz lo echa atrás, ella también
            if (s.back > 0.002f) t.position += new Vector3(-s.side * s.back, 0f, 0f);
            if (Time.time < s.sitUntil) t.rotation = t.rotation * Quaternion.Euler(0f, 0f, (s.rat.WeaponForward.x >= 0f ? 1f : -1f) * 30f * Mathf.Clamp01((s.sitUntil - Time.time) * 4f));
            if (s.loading != W.None) Load(s, t);
        }

        // ==============================================================
        //  CAÑÓN AL ROJO
        // ==============================================================
        private static void Heat(State s, bool held)
        {
            bool on = held && s.id == W.MachineGun && s.heat > 0.04f;
            if (!on) { if (s.glow != null) s.glow.enabled = false; return; }
            if (s.glow == null)
            {
                s.glow = new GameObject("CanonAlRojo").AddComponent<SpriteRenderer>();
                s.glow.sharedMaterial = GameLights.Glow;
            }
            if (s.glowOf != s.sr.sprite) { s.glowOf = s.sr.sprite; s.glow.sprite = HotPart(s.sr.sprite); }
            var t = s.sr.transform;
            s.glow.enabled = true; s.glow.flipY = s.sr.flipY; s.glow.flipX = s.sr.flipX;
            s.glow.sortingLayerID = s.sr.sortingLayerID; s.glow.sortingOrder = s.sr.sortingOrder + 1;
            s.glow.transform.SetPositionAndRotation(t.position, t.rotation); s.glow.transform.localScale = t.lossyScale;
            float k = s.heat * (0.9f + 0.1f * Mathf.Sin(Time.time * 17f));
            s.glow.color = Color.Lerp(new Color(0.9f, 0.1f, 0.02f, k), new Color(1f, 0.62f, 0.25f, k), s.heat * s.heat);
            Vector2 muzzle = t.TransformPoint(new Vector3(s.sr.sprite.bounds.max.x * 0.9f, 0f, 0f));
            GameLights.Add(muzzle, 1.6f, Ember, 0.7f * k);
            if (s.heat > 0.2f && Time.time > s.nextSmoke)
            {
                s.nextSmoke = Time.time + Mathf.Lerp(0.3f, 0.07f, s.heat);
                Fx.TrailPuff(muzzle + Random.insideUnitCircle * 0.05f);
            }
            if (s.heat > 0.55f && Time.time - s.lastShot > 0.45f && Time.time > s.nextOuch)   // se quema las manos
            {
                s.nextOuch = Time.time + 6f;
                SpeechBubbles.Say(s.rat.transform, Ratms.UI.Loc.T(HotQuips[Random.Range(0, HotQuips.Length)]), 1.8f);
                RatVoice.Say(s.rat, RatVoice.Kind.Ouch);
            }
            if (Time.time < s.nextOuch - 4.6f && s.heat > 0.3f) t.position += new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 16f)) * 0.09f, 0f);
        }

        private static readonly string[] HotQuips = { "¡Quema, quema, quema!", "¡Mis manitas!", "¿Alguien tiene pan?", "Huele a rata a la plancha" };

        /// <summary>Solo la mitad de delante del arma, que se apaga hacia la culata.</summary>
        private static Sprite HotPart(Sprite src)
        {
            if (hot.TryGetValue(src, out var h) && h != null) return h;
            var r = src.textureRect; int w = (int)r.width, hh = (int)r.height;
            var from = src.texture.GetPixels((int)r.x, (int)r.y, w, hh);
            for (int i = 0; i < from.Length; i++)
            {
                float x = (i % w) / (float)w, a = Mathf.Clamp01((x - 0.42f) / 0.45f) * from[i].a;
                float lum = 0.55f + 0.45f * from[i].grayscale;
                from[i] = new Color(lum, lum, lum, a);
            }
            var tex = new Texture2D(w, hh, TextureFormat.RGBA32, false) { filterMode = src.texture.filterMode, hideFlags = HideFlags.DontSave };
            tex.SetPixels(from); tex.Apply(false);
            h = Sprite.Create(tex, new Rect(0, 0, w, hh), new Vector2(src.pivot.x / src.rect.width, src.pivot.y / src.rect.height), src.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            h.hideFlags = HideFlags.DontSave;
            return hot[src] = h;
        }

        // ==============================================================
        //  CADA UNA SE CARGA A SU MANERA
        // ==============================================================
        /// <summary>(Todos) Acaba de sacar esta arma. Solo se ve: se puede disparar en cualquier momento.</summary>
        public static void Equip(NetworkPlayerMovement rat, W w)
        {
            if (rat == null || LoadTime(w) <= 0f) return;
            var s = Of(rat); s.loading = w; s.loadAt = Time.time; s.step = 0; TestLoads++;
            s.side = rat.WeaponForward.x >= 0f ? 1f : -1f;
        }

        private static float LoadTime(W w) => w switch
        {
            W.Bazooka => 1.15f, W.Shotgun => 1.2f, W.Bow => 1f, W.MachineGun => 1f, W.Sniper => 0.95f, W.Mortar => 0.9f, W.Flamethrower => 0.9f, W.WaterGun => 0.9f,
            W.Pistol or W.Roulette => 0.7f,
            W.Grenade or W.ClusterBomb or W.HolyCheese or W.Banana or W.Molotov or W.WaterBalloon or W.Cheese or W.Boomerang or W.Limpet or W.GasCan => 0.75f,
            W.Bat or W.Shovel or W.Bayonet or W.Prod => 0.6f,
            _ => 0f,
        };

        private static float LoadTilt(State s)
        {
            if (s.loading != W.Bazooka) return 0f;
            float t = Time.time - s.loadAt;   // las dos patadas
            return Bump(t, 0.5f, 0.12f) * 14f + Bump(t, 0.82f, 0.12f) * 20f;
        }

        private static float Bump(float t, float at, float w) => Mathf.Clamp01(1f - Mathf.Abs(t - at) / w);
        private static bool Step(State s, float t, int n, float at) { if (s.step != n || t < at) return false; s.step = n + 1; return true; }

        private static void Load(State s, Transform t)
        {
            float e = Time.time - s.loadAt, T = LoadTime(s.id);
            if (s.id != s.loading || e > T) { s.loading = W.None; return; }
            float f = s.rat.WeaponForward.x >= 0f ? 1f : -1f, k = e / T, vol = s.rat.IsOwner ? 0.6f : 0.35f;
            Vector2 fwd = s.rat.WeaponForward; Vector2 up = new Vector2(-fwd.y, fwd.x) * f;
            void Turn(float deg) => t.rotation = t.rotation * Quaternion.Euler(0f, 0f, f * deg);
            void Move(Vector2 d) => t.position += (Vector3)d;
            switch (s.loading)
            {
                case W.Bazooka:   // el cohete no entra: dos patadas
                {
                    float inn = e < 0.3f ? Mathf.Lerp(0.55f, 0.34f, e / 0.3f) : e < 0.5f ? 0.34f : e < 0.82f ? 0.2f : 0f;
                    if (inn > 0f) Prop(s, WeaponArt.RocketBody(), (Vector2)t.position - fwd * (0.42f + inn), fwd, 0.6f, -1);
                    else if (s.prop != null) s.prop.enabled = false;
                    Move(fwd * (0.05f * (Bump(e, 0.5f, 0.1f) + Bump(e, 0.82f, 0.1f))));
                    if (Step(s, e, 0, 0.5f) || Step(s, e, 1, 0.82f)) { Sfx.Play(Sfx.Id.Metal, vol * 0.35f, 0.1f); Fx.Sparks((Vector2)t.position - fwd * 0.45f, 3, new Color(1f, 0.85f, 0.5f), 1f, 2f); }
                    break;
                }
                case W.Shotgun:   // abierta, un cartucho, otro, ¡clac!
                {
                    Turn(-32f * Mathf.Clamp01(e / 0.15f) * Mathf.Clamp01((T - 0.12f - e) / 0.08f));
                    float c = e < 0.55f ? (e - 0.2f) / 0.35f : (e - 0.55f) / 0.35f;
                    if (e > 0.2f && e < 0.9f) Prop(s, Shell(), (Vector2)t.position + up * (0.35f * (1f - c)) - fwd * 0.05f, up, 1f, 1);
                    else if (s.prop != null) s.prop.enabled = false;
                    if (Step(s, e, 0, 0.55f) || Step(s, e, 1, 0.9f)) Sfx.Play(Sfx.Id.Click, vol, 0.1f);
                    if (Step(s, e, 2, T - 0.1f)) Sfx.Play(Sfx.Id.Equip, vol);
                    break;
                }
                case W.Bow:   // tira de la cuerda con los dientes: tiembla y se arrima al hocico
                    Move(up * (0.16f * Mathf.Sin(k * Mathf.PI)) - fwd * (0.1f * Mathf.Sin(k * Mathf.PI)) + Random.insideUnitCircle * (0.012f * k));
                    if (Step(s, e, 0, 0.75f)) Sfx.Play(Sfx.Id.Twang, vol * 0.5f, 0.1f);
                    break;
                case W.MachineGun:   // la cinta entra a tirones
                    for (int i = 0; i < 4; i++) { Move(up * (0.035f * Bump(e, 0.2f + i * 0.17f, 0.07f))); if (Step(s, e, i, 0.2f + i * 0.17f)) { Sfx.Play(Sfx.Id.Click, vol * 0.8f, 0.15f); Fx.Sparks((Vector2)t.position + up * 0.12f, 1, new Color(1f, 0.85f, 0.4f), 0.5f, 1.2f); } }
                    break;
                case W.Sniper:   // cerrojo atrás, adelante y sopla la mira
                    Move(-fwd * (0.09f * Bump(e, 0.3f, 0.18f))); Turn(10f * Bump(e, 0.3f, 0.2f));
                    if (Step(s, e, 0, 0.25f)) { Sfx.Play(Sfx.Id.Click, vol); Fx.Casing((Vector2)t.position + up * 0.1f, -f); }
                    if (Step(s, e, 1, 0.55f)) Sfx.Play(Sfx.Id.Equip, vol);
                    if (Step(s, e, 2, 0.75f)) Fx.TrailPuff((Vector2)t.position + up * 0.18f);
                    break;
                case W.Mortar:
                    Prop(s, WeaponArt.ShellBody(), (Vector2)t.position + Vector2.up * (0.95f - 0.75f * Mathf.Clamp01(e / 0.5f)), Vector2.down, 0.45f, -1);
                    if (e > 0.5f && s.prop != null) s.prop.enabled = false;
                    if (Step(s, e, 0, 0.5f)) { Sfx.Play(Sfx.Id.Thud, vol * 0.5f, 0.1f); Fx.TrailPuff((Vector2)t.position + Vector2.up * 0.25f); }
                    break;
                case W.Flamethrower: case W.WaterGun:   // a bombear
                    for (int i = 0; i < 3; i++) { Move(-fwd * (0.07f * Bump(e, 0.2f + i * 0.24f, 0.1f))); if (Step(s, e, i, 0.2f + i * 0.24f)) Sfx.Play(Sfx.Id.Squeak, vol * 0.35f, 0.2f); }
                    break;
                case W.Pistol: case W.Roulette:   // giro de vaquero
                    Turn(-360f * Mathf.SmoothStep(0f, 1f, k));
                    if (Step(s, e, 0, 0.05f)) Sfx.Play(Sfx.Id.Swish, vol * 0.6f, 0.1f);
                    if (Step(s, e, 1, T - 0.08f)) Sfx.Play(Sfx.Id.Click, vol);
                    break;
                case W.Bat: case W.Shovel: case W.Bayonet: case W.Prod:   // un par de amagos
                    Turn(26f * Mathf.Sin(k * Mathf.PI * 4f) * (1f - k));
                    if (Step(s, e, 0, 0.05f)) Sfx.Play(Sfx.Id.Swish, vol * 0.5f, 0.15f);
                    break;
                default:   // lo que se lanza: al aire y a la mano
                    Move(Vector2.up * (0.55f * 4f * k * (1f - k))); t.rotation = t.rotation * Quaternion.Euler(0f, 0f, -f * 360f * k);
                    if (Step(s, e, 0, T - 0.06f)) Sfx.Play(Sfx.Id.Pop, vol * 0.4f, 0.1f);
                    break;
            }
        }

        private static void Prop(State s, Sprite sp, Vector2 at, Vector2 dir, float scale, int over)
        {
            if (s.prop == null) { s.prop = new GameObject("Municion").AddComponent<SpriteRenderer>(); GameLights.Light(s.prop); }
            s.prop.enabled = true; s.prop.sprite = sp; s.prop.sortingLayerID = s.sr.sortingLayerID; s.prop.sortingOrder = s.sr.sortingOrder + over;
            s.prop.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg)); s.prop.transform.localScale = Vector3.one * scale;
        }

        private static Sprite shell;
        private static Sprite Shell()
        {
            if (shell != null) return shell;
            var t = new Texture2D(6, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            Color32 r = new(206, 44, 38, 255), d = new(150, 24, 30, 255), b = new(224, 176, 70, 255);
            for (int y = 0; y < 3; y++) for (int x = 0; x < 6; x++) t.SetPixel(x, y, x < 2 ? b : y == 0 ? d : r);
            t.Apply(false); shell = Sprite.Create(t, new Rect(0, 0, 6, 3), new Vector2(0.5f, 0.5f), 32f); shell.hideFlags = HideFlags.DontSave;
            return shell;
        }
    }
}
