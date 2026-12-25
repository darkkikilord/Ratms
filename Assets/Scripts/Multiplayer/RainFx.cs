using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.3 — LLUVIA que choca con el mundo. Antes era una cortina pegada a la
    ///  pantalla que atravesaba la tierra; ahora cada gota de delante cae hasta que
    ///  toca suelo, techo, rata o agua, y ahí salpica. Dentro de una cueva no llueve.
    ///   · Dos planos: delante (gotas largas, chocan) y detrás del terreno (finas,
    ///     lentas y apagadas): da profundidad.
    ///   · Todo en UNA malla (900 gotas = un dibujo), sin un objeto por gota.
    ///  Es solo visual: el agua que se queda la pone WaterPools.
    /// </summary>
    public sealed class RainFx : MonoBehaviour
    {
        private struct Drop { public Vector2 p; public float speed, len, fat; }
        private struct Splash { public Vector2 p; public float t; public bool onWater; }

        private Mesh frontMesh, backMesh;
        private Material mat;
        private Drop[] front, back;
        private readonly Splash[] splash = new Splash[220];
        private int nextSplash;
        private Vector3[] fv, bv;
        private Color[] fc, bc;
        private Color color;
        private float slantBase;
        private Vector2 lastCam;

        public static RainFx Create(Transform parent, Color c, bool storm)
        {
            var go = new GameObject("Lluvia");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<RainFx>();
            r.color = c;
            r.slantBase = storm ? -3.2f : -0.8f;
            r.Make(storm ? 620 : 340, storm ? 380 : 220);
            return r;
        }

        private void Make(int nFront, int nBack)
        {
            mat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
            front = new Drop[nFront]; back = new Drop[nBack];
            frontMesh = Layer("Delante", nFront + splash.Length * 3, 59, out fv, out fc);
            backMesh = Layer("Detras", nBack, -6, out bv, out bc);
            for (int i = 0; i < splash.Length; i++) splash[i].t = 1f;
            View(out var c, out float hw, out float hh);
            lastCam = c;
            for (int i = 0; i < nFront; i++) front[i] = New(c, hw, hh, true, false);
            for (int i = 0; i < nBack; i++) back[i] = New(c, hw, hh, true, true);
        }

        private Mesh Layer(string n, int quads, int order, out Vector3[] v, out Color[] c)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var m = new Mesh { name = n };
            m.MarkDynamic();
            v = new Vector3[quads * 4]; c = new Color[quads * 4];
            var tri = new int[quads * 6];
            for (int q = 0; q < quads; q++)
            {
                int a = q * 4, t = q * 6;
                tri[t] = a; tri[t + 1] = a + 1; tri[t + 2] = a + 2; tri[t + 3] = a + 2; tri[t + 4] = a + 1; tri[t + 5] = a + 3;
            }
            m.vertices = v; m.colors = c; m.triangles = tri;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            return m;
        }

        private static void View(out Vector2 c, out float hw, out float hh)
        {
            var cam = Camera.main;
            hh = cam != null ? cam.orthographicSize : 8f;
            hw = cam != null ? hh * cam.aspect : 14f;
            c = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
        }

        private static Drop New(Vector2 c, float hw, float hh, bool anywhere, bool far) => new Drop
        {
            p = new Vector2(c.x + Random.Range(-hw - 4f, hw + 4f), anywhere ? c.y + Random.Range(-hh, hh) : c.y + hh + Random.Range(0.2f, 3f)),
            speed = far ? Random.Range(9f, 12f) : Random.Range(17f, 23f),
            len = far ? Random.Range(0.18f, 0.32f) : Random.Range(0.35f, 0.75f),
            fat = far ? 1f : Random.value < 0.22f ? Random.Range(1.6f, 2.3f) : Random.Range(0.8f, 1.2f),   // 0.99.7: unas pocas, gordas
        };

        private void LateUpdate()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: RainFx.LateUpdate");
            if (front == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            View(out var c, out float hw, out float hh);
            var amb = GameLights.Level >= 2 ? Color.white : GameLights.Ambient;
            var lit = new Color(color.r * Mathf.Lerp(0.45f, 1f, amb.r), color.g * Mathf.Lerp(0.45f, 1f, amb.g), color.b * Mathf.Lerp(0.45f, 1f, amb.b), color.a);
            float slant = slantBase + NetworkTurnManager.WindAcceleration * 1.6f;
            var sea = WaterDeathZone.Current;
            float seaY = sea != null ? sea.SurfaceY : -999f;
            float px = Mathf.Max(1f / 32f, hh / 270f);   // nunca más fina que un píxel de pantalla
            int q = 0;

            for (int i = 0; i < front.Length; i++)
            {
                ref var d = ref front[i];
                var v = new Vector2(slant, -d.speed);
                Vector2 to = d.p + v * dt;
                bool water = to.y < seaY || WaterPools.IsWater(to);
                if (water || DestructibleTerrain.IsSolidAtWorld(to))
                {
                    // Las que nacen ya dentro de la tierra (al mover la cámara) no salpican
                    if (!DestructibleTerrain.IsSolidAtWorld(d.p) && to.y > c.y - hh - 0.5f) { splash[nextSplash] = new Splash { p = new Vector2(to.x, water && to.y < seaY ? seaY : d.p.y), t = 0f, onWater = water }; nextSplash = (nextSplash + 1) % splash.Length; if (WeatherFx.Current == Weather.Acido) AcidFx.Hit(new Vector2(to.x, d.p.y), water); if (d.fat > 1.5f) Burst(splash[(nextSplash + splash.Length - 1) % splash.Length].p, water); }
                    d = New(c, hw, hh, false, false);
                }
                else
                {
                    d.p = to;
                    if (to.y < c.y - hh - 1f || to.y > c.y + hh + 5f || Mathf.Abs(to.x - c.x) > hw + 7f) d = New(c, hw, hh, false, false);
                }
                Streak(fv, fc, q++, d.p, v, d.len, px * d.fat, lit);
            }
            for (int i = 0; i < splash.Length; i++)
            {
                ref var s = ref splash[i];
                if (s.t < 1f) s.t += dt * (s.onWater ? 3.2f : 5f);
                float a = Mathf.Clamp01(1f - s.t);
                var col = new Color(lit.r, lit.g, lit.b, a * 0.9f);
                if (s.t >= 1f) { Quad(fv, fc, q++, Vector2.zero, Vector2.zero, default); Quad(fv, fc, q++, Vector2.zero, Vector2.zero, default); Quad(fv, fc, q++, Vector2.zero, Vector2.zero, default); }
                else if (s.onWater)
                {
                    // Anillo que se abre sobre el agua (dos rayitas) y la gota que salta
                    float w = 0.05f + s.t * 0.42f;
                    Quad(fv, fc, q++, s.p + new Vector2(-w, 0.02f), new Vector2(0.09f, px), col);
                    Quad(fv, fc, q++, s.p + new Vector2(w, 0.02f), new Vector2(0.09f, px), col);
                    Quad(fv, fc, q++, s.p + new Vector2(0f, 0.05f + Mathf.Sin(s.t * Mathf.PI) * 0.16f), new Vector2(px, px * 1.6f), col);
                }
                else
                {
                    // Corona: tres gotitas que saltan
                    float up = Mathf.Sin(s.t * Mathf.PI) * 0.12f;
                    Quad(fv, fc, q++, s.p + new Vector2(-0.12f * s.t - 0.02f, up), new Vector2(px, px), col);
                    Quad(fv, fc, q++, s.p + new Vector2(0.12f * s.t + 0.02f, up), new Vector2(px, px), col);
                    Quad(fv, fc, q++, s.p + new Vector2(0.02f, up * 1.6f), new Vector2(px, px), col);
                }
            }
            frontMesh.vertices = fv; frontMesh.colors = fc;

            // El plano de atrás acompaña un poco a la cámara: parece más lejos
            Vector2 cam = (c - lastCam) * 0.35f;
            lastCam = c;
            var dim = new Color(lit.r * 0.75f, lit.g * 0.78f, lit.b * 0.85f, lit.a * 0.4f);
            for (int i = 0; i < back.Length; i++)
            {
                ref var d = ref back[i];
                var v = new Vector2(slant * 0.6f, -d.speed);
                d.p += v * dt + cam;
                if (d.p.y < c.y - hh - 1f || d.p.y > c.y + hh + 5f || Mathf.Abs(d.p.x - c.x) > hw + 7f) d = New(c, hw, hh, false, true);
                Streak(bv, bc, i, d.p, v, d.len, px * 0.8f, dim);
            }
            backMesh.vertices = bv; backMesh.colors = bc;
        }

        /// <summary>0.99.7: las gotas gordas salpican agua de verdad (la misma que los chorros).</summary>
        private static void Burst(Vector2 p, bool water)
        {
            int n = water ? 3 : 2;
            for (int i = 0; i < n; i++)
                LiquidSpray.Water.Drop(p + Vector2.up * 0.04f, new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(1.2f, water ? 3.2f : 2.4f)), Random.Range(0.05f, 0.08f), Random.Range(0.18f, 0.36f), Random.Range(0f, 0.5f));
        }

        /// <summary>Gota alargada: transparente por la cola y clara en la punta.</summary>
        private static void Streak(Vector3[] v, Color[] c, int q, Vector2 p, Vector2 vel, float len, float w, Color col)
        {
            Vector2 d = vel.normalized, n = new Vector2(-d.y, d.x) * (w * 0.5f), tail = p - d * len;
            int a = q * 4;
            v[a] = p - n; v[a + 1] = p + n; v[a + 2] = tail - n; v[a + 3] = tail + n;
            c[a] = c[a + 1] = col;
            c[a + 2] = c[a + 3] = new Color(col.r, col.g, col.b, 0f);
        }

        private static void Quad(Vector3[] v, Color[] c, int q, Vector2 p, Vector2 size, Color col)
        {
            int a = q * 4;
            float x = size.x * 0.5f, y = size.y * 0.5f;
            v[a] = new Vector3(p.x - x, p.y - y); v[a + 1] = new Vector3(p.x + x, p.y - y); v[a + 2] = new Vector3(p.x - x, p.y + y); v[a + 3] = new Vector3(p.x + x, p.y + y);
            c[a] = c[a + 1] = c[a + 2] = c[a + 3] = col;
        }

        private void OnDestroy()
        {
            if (frontMesh != null) Destroy(frontMesh);
            if (backMesh != null) Destroy(backMesh);
            if (mat != null) Destroy(mat);
        }
    }
}
