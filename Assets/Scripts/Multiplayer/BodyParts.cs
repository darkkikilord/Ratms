using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.42 — TROZOS DE RATA que se quedan en el campo de batalla. Cabezas,
    ///  patas, brazos, colas y medios torsos (ver
    ///  <see cref="RatAppearance.Dismember"/>) salen volando girando, sueltan
    ///  sangre mientras vuelan, rebotan en la tierra, la manchan al caer y se
    ///  QUEDAN tirados toda la partida (a diferencia de las vísceras de
    ///  <see cref="Fx"/>, que se desvanecen). Si les vuelan el suelo vuelven a
    ///  caer, las explosiones los mandan otra vez por los aires y en el agua
    ///  se hunden.
    ///
    ///  100 % local (cada PC tira sus trozos), así que no gasta red. Si hay
    ///  demasiados, los más viejos se desvanecen.
    /// </summary>
    public partial class BodyParts : MonoBehaviour
    {
        private class Bit
        {
            public SpriteRenderer sr;
            public Vector2 pos, vel;
            public float rot, spin, bleed, age, radius, fade = -1f, sink = -1f;
            public float smoke;       // 0.50: cuerpo carbonizado que humea
            public float nextSmoke;
            public int bounces;
            public bool resting;
            public float twitch, nextTwitch;   // 0.99.3: espasmos recién cortado
            public float nextNudge, restFrom, nextStain, afloat; public int stain;   // 0.99.23
        }

        private const int Max = 260;
        private const float Gravity = 11f;
        private const int Order = 61;   // justo encima de las vísceras de Fx

        private static BodyParts instance;
        private readonly List<Bit> bits = new();

        /// <summary>Trozos que hay ahora mismo en el mapa (para las pruebas).</summary>
        public static int ActiveCount => instance != null ? instance.bits.Count : 0;

        /// <summary>Trozos que están ya quietos en el suelo (para las pruebas).</summary>
        public static int RestingCount
        {
            get
            {
                if (instance == null) return 0;
                int n = 0;
                foreach (var b in instance.bits) if (b.resting) n++;
                return n;
            }
        }

        private static BodyParts I
        {
            get
            {
                if (instance == null) instance = new GameObject("[BodyParts]").AddComponent<BodyParts>();
                return instance;
            }
        }

        /// <summary>Lanza un trozo. El sprite pasa a ser del sistema (lo destruye al quitarlo).</summary>
        public static Transform Throw(Sprite sprite, Vector2 at, Vector2 vel, float spin, float bleedSeconds, float scale = 1f)
            => Throw(sprite, at, vel, spin, bleedSeconds, scale, null, 0f);

        /// <summary>0.50: con giro inicial fijo (cuerpos que caen de lado) y humo (carbonizados).</summary>
        public static Transform Throw(Sprite sprite, Vector2 at, Vector2 vel, float spin, float bleedSeconds, float scale, float? rot, float smokeSeconds)
        {
            if (sprite == null) return null;
            var fx = I;
            var go = new GameObject("trozo");
            go.transform.SetParent(fx.transform, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            Ratms.World.GameLights.Light(sr);
            sr.sprite = sprite;
            sr.sortingOrder = Order;
            float r = Mathf.Clamp(EstimateRadius(sprite) * scale, 0.05f, 0.4f);
            var b = new Bit { sr = sr, pos = at, vel = vel, spin = spin, bleed = bleedSeconds, radius = r, bounces = 3, rot = rot ?? Random.Range(0f, 360f), smoke = smokeSeconds, twitch = bleedSeconds > 0f ? Random.Range(2f, 4.5f) : 0f };
            fx.bits.Add(b);
            fx.Apply(b);
            // Demasiados: los más viejos se van desvaneciendo
            int excess = fx.bits.Count - fx.CountFading() - Max;
            for (int i = 0; i < fx.bits.Count && excess > 0; i++)
                if (fx.bits[i].fade < 0f) { fx.bits[i].fade = 1f; excess--; }
            return go.transform;   // 0.99.3: para atarle las tripas
        }

        /// <summary>Una explosión cerca: los trozos tirados salen volando otra vez.</summary>
        public static void Blast(Vector2 at, float radius)
        {
            NetworkTurnManager.BlastLimbs(at, radius);   // 1.0: y las que se pueden coser
            if (instance == null) return;
            foreach (var b in instance.bits)
            {
                Vector2 d = b.pos - at;
                float dist = d.magnitude;
                if (dist > radius || b.sink >= 0f) continue;
                float k = 1f - dist / radius;
                Vector2 dir = dist > 0.01f ? d / dist : Vector2.up;
                b.vel += (dir + Vector2.up * 0.8f).normalized * Mathf.Lerp(3f, 11f, k);
                b.spin = Random.Range(500f, 1100f) * (Random.value < 0.5f ? -1f : 1f);
                b.resting = false;
                b.bounces = 2;
                b.bleed = Mathf.Max(b.bleed, 0.6f);
            }
        }

        /// <summary>0.50 (local) El VENTILADOR sopla: los trozos del cono salen rodando.</summary>
        public static void Blow(Vector2 origin, Vector2 dir, float range, float strength)
        {
            if (instance == null) return;
            foreach (var b in instance.bits)
            {
                if (b.sink >= 0f) continue;
                Vector2 d = b.pos - origin;
                float dist = d.magnitude;
                if (dist > range || dist < 0.01f || Vector2.Dot(d / dist, dir) < 0.75f) continue;
                b.vel += (dir + Vector2.up * 0.25f).normalized * strength * (1f - dist / range);
                b.spin += Random.Range(-200f, 200f);
                b.resting = false;
                b.bounces = Mathf.Max(b.bounces, 1);
            }
        }

        // ------------------------------------------------------------ 1.0: la aspiradora
        private static readonly List<Bit> tank = new();
        public static int CountIn(Vector2 origin, Vector2 dir, float range)
        {
            if (instance == null) return 0;
            int n = 0;
            foreach (var b in instance.bits) { Vector2 d = b.pos - origin; float m = d.magnitude; if (b.fade < 0f && m < range && (m < 0.5f || Vector2.Dot(d / m, dir) > 0.75f)) n++; }
            return n;
        }
        public static void Suck(Vector2 origin, Vector2 dir, float range)
        {
            if (instance == null) return;
            foreach (var b in instance.bits)
            {
                if (b.sink >= 0f || b.fade >= 0f || b.sr == null || !b.sr.enabled) { if (b.sr != null && !b.sr.enabled) { b.pos = origin; b.vel = Vector2.zero; } continue; }
                Vector2 d = origin - b.pos; float m = d.magnitude;
                if (m > range || m > 0.5f && Vector2.Dot(-d / m, dir) < 0.75f) continue;
                if (m < 0.55f) { b.sr.enabled = false; tank.Add(b); continue; }
                b.vel = d / m * 8f + Vector2.up * 0.8f; b.spin = Random.Range(-600f, 600f); b.resting = false;
            }
        }
        public static void Spit(Vector2 origin, Vector2 dir)
        {
            foreach (var b in tank)
            {
                if (b.sr == null) continue;
                b.sr.enabled = true; b.pos = origin + dir * 0.4f; b.vel = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f)) * dir) * Random.Range(8f, 14f);
                b.spin = Random.Range(-900f, 900f); b.resting = false; b.bounces = 2; b.bleed = Mathf.Max(b.bleed, 0.5f);
            }
            tank.Clear();
        }
        /// <summary>SOLO PRUEBAS: suelo limpio.</summary>
        public static void TestClear() { if (instance != null) for (int i = instance.bits.Count - 1; i >= 0; i--) instance.Remove(i); }

        private int CountFading()
        {
            int n = 0;
            foreach (var b in bits) if (b.fade >= 0f) n++;
            return n;
        }

        private static float EstimateRadius(Sprite s)
        {
            // Lo que ocupan los píxeles opacos, no el lienzo de 32×32.
            var tex = s.texture;
            if (tex == null || !tex.isReadable) return 0.12f;
            var px = tex.GetPixels32();
            int w = tex.width, h = tex.height, minX = w, maxX = -1, minY = h, maxY = -1;
            for (int i = 0; i < px.Length; i++)
            {
                if (px[i].a < 200) continue;
                int x = i % w, y = i / w;
                if (x < minX) minX = x; if (x > maxX) maxX = x;
                if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            if (maxX < 0) return 0.12f;
            float ext = Mathf.Min(maxX - minX + 1, maxY - minY + 1) * 0.5f / s.pixelsPerUnit;
            return ext * 0.8f;
        }

        private void LateUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: BodyParts.LateUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var sea = WaterLevel();
            FleshTick(dt);   // 0.99.23: patadas y moscas
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                if (b.sr == null) { bits.RemoveAt(i); continue; }
                b.age += dt;

                if (b.fade >= 0f)
                {
                    b.fade -= dt;
                    if (b.fade <= 0f) { Remove(i); continue; }
                }

                // 0.50: los carbonizados humean un rato
                if (b.smoke > 0f)
                {
                    b.smoke -= dt;
                    if (Time.time >= b.nextSmoke) { b.nextSmoke = Time.time + 0.22f; Fx.TrailPuff(b.pos + Vector2.up * 0.15f); }
                }

                // EN EL AGUA: se hunde despacito y desaparece
                if (b.sink < 0f && sea.HasValue && b.pos.y < sea.Value)
                {
                    b.sink = 2.5f; b.afloat = b.radius > 0.1f ? Random.Range(6f, 10f) : 0f;   // 0.99.23: los grandes flotan un rato
                    b.vel *= 0.2f;
                    b.resting = false;
                    Fx.Splash(new Vector2(b.pos.x, sea.Value));
                }
                if (b.sink >= 0f && b.afloat > 0f && WaterDeathZone.Current != null)
                {
                    b.afloat -= dt; b.vel.x = Mathf.Lerp(b.vel.x, NetworkTurnManager.WindAcceleration * 0.1f - WaterDeathZone.Current.SlopeAt(b.pos.x) * 0.5f, dt);
                    b.pos.x += b.vel.x * dt; b.pos.y = Mathf.Lerp(b.pos.y, WaterDeathZone.Current.WaveAt(b.pos.x) - b.radius * 0.4f, 1f - Mathf.Exp(-5f * dt)); b.rot += Mathf.Sin(Time.time * 1.5f + b.radius * 90f) * 22f * dt;
                    b.vel.y = 0f; Apply(b); continue;
                }
                if (b.sink >= 0f)
                {
                    b.sink -= dt;
                    b.vel = Vector2.Lerp(b.vel, new Vector2(0f, -0.6f), 3f * dt);
                    b.pos += b.vel * dt;
                    b.rot += 40f * dt;
                    if (b.sink <= 0f) { Remove(i); continue; }
                    Apply(b);
                    continue;
                }

                if (b.resting)
                {
                    Bleeding(b, dt);   // 0.99.23
                    // 0.99.3: ESPASMOS: recién cortado, el trozo aún da tirones (cada vez más flojos)
                    if (b.twitch > 0f)
                    {
                        b.twitch -= dt;
                        if (Time.time >= b.nextTwitch)
                        {
                            b.nextTwitch = Time.time + Random.Range(0.12f, 0.6f);
                            b.rot += Random.Range(-13f, 13f) * Mathf.Clamp01(b.twitch * 0.6f);
                            if (Random.value < 0.4f) Fx.Drip(b.pos);
                        }
                    }
                    // ¿Le han volado el suelo? → vuelve a caer
                    bool afloat = WaterPools.Count > 0 && b.radius > 0.1f && WaterPools.IsWater(b.pos);   // 0.99.3: le ha subido el agua
                    if (!afloat && DestructibleTerrain.IsSolidAtWorld(b.pos + Vector2.down * (b.radius + 0.08f))) { Apply(b); continue; }
                    b.resting = false;
                }

                // 0.99.3: en un charco FLOTA (los huesos y trozos chicos, menos) y lo tiñe
                if (WaterPools.Count > 0 && WaterPools.IsWater(b.pos))
                {
                    float up = b.radius > 0.1f ? 7f : 1.5f;
                    b.vel.y += (Gravity + up) * dt;
                    b.vel *= Mathf.Exp(-3.5f * dt);
                    b.spin *= Mathf.Exp(-3f * dt);
                    if (Fx.GoreOn && b.bleed > 0f && Random.value < dt * 8f) WaterPools.Bleed(b.pos, 40);
                }
                b.vel.y -= Gravity * dt;
                b.vel *= 1f / (1f + 0.15f * dt);
                Vector2 prev = b.pos;
                b.pos += b.vel * dt;
                b.rot += b.spin * dt;

                // Va soltando sangre mientras vuela (y un poco en el suelo)
                if (b.bleed > 0f)
                {
                    b.bleed -= dt;
                    if (Random.value < dt * 22f) Fx.Drip(b.pos);
                }

                Vector2 probe = b.pos + (b.vel.sqrMagnitude > 0.01f ? b.vel.normalized : Vector2.down) * b.radius;
                if (b.age > 0.04f && DestructibleTerrain.IsSolidAtWorld(probe))
                {
                    float speed = b.vel.magnitude;
                    if (speed > 2.5f)
                    {
                        Sfx.Plop(speed);
                        if (Fx.GoreOn) DestructibleTerrain.StainAtWorld(probe, new Color32(120, 10, 12, 255), 2, 0.85f);
                    }
                    b.pos = prev;
                    Vector2 n = Normal(probe);
                    float vn = Vector2.Dot(b.vel, n);
                    Vector2 vt = b.vel - vn * n;
                    if (b.bounces > 0 && speed > 2f)
                    {
                        b.vel = vt * 0.55f - vn * 0.32f * n;
                        b.spin *= -0.45f;
                        b.bounces--;
                    }
                    else if (n.y > 0.45f)
                    {
                        b.vel = Vector2.zero; b.spin = 0f; b.resting = true; b.restFrom = Time.time;
                    }
                    else
                    {
                        // Pared o techo: resbala hacia abajo
                        b.vel = vt * 0.4f;
                        b.spin *= 0.5f;
                    }
                }

                if (b.pos.y < -200f) { Remove(i); continue; }
                Apply(b);
            }
        }

        private void Apply(Bit b)
        {
            var tr = b.sr.transform;
            tr.position = new Vector3(b.pos.x, b.pos.y, 0f);
            tr.rotation = Quaternion.Euler(0f, 0f, b.rot);
            float a = 1f;
            if (b.fade >= 0f) a = Mathf.Clamp01(b.fade);
            if (b.sink >= 0f) a = Mathf.Min(a, Mathf.Clamp01(b.sink / 1.2f));
            var c = b.sr.color;
            if (!Mathf.Approximately(c.a, a)) b.sr.color = new Color(1f, 1f, 1f, a);
        }

        private void Remove(int i)
        {
            var b = bits[i];
            bits.RemoveAt(i);
            if (b.sr == null) return;
            var s = b.sr.sprite;
            Destroy(b.sr.gameObject);
            if (s != null)
            {
                var t = s.texture;
                Destroy(s);
                if (t != null) Destroy(t);
            }
        }

        private static Vector2 Normal(Vector2 at)
        {
            const float e = 0.1f;
            Vector2 n = Vector2.zero;
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI / 4f;
                var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                if (!DestructibleTerrain.IsSolidAtWorld(at + d * e)) n += d;
            }
            return n.sqrMagnitude < 0.0001f ? Vector2.up : n.normalized;
        }

        private static WaterDeathZone sea;
        private static float nextSeaLook;

        internal static float? WaterLevel()
        {
            if (sea == null && Time.time >= nextSeaLook)
            {
                nextSeaLook = Time.time + 2f;
                sea = FindFirstObjectByType<WaterDeathZone>();
            }
            return sea != null ? sea.SurfaceY : (float?)null;
        }

        private void OnDestroy()
        {
            for (int i = bits.Count - 1; i >= 0; i--) Remove(i);
            if (instance == this) instance = null;
        }
    }
}
