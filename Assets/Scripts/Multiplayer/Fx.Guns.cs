using System.Collections.Generic;
using Ratms.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.22 — CADA COSA EXPLOTA Y DISPARA A SU MANERA: abanico de la bazuca, metralla de la
    ///  granada, surtidor de tierra de la dinamita, chorro del lanzallamas, balas que se ven,
    ///  casquillos, ventoleras y ondas del imán. Solo dibujo: el daño es el de siempre.
    /// </summary>
    public partial class Fx
    {
        public enum Blast : byte { Normal, Rocket, Grenade, Dynamite }
        /// <summary>Pruebas: cuántas de cada, balas dibujadas y casquillos.</summary>
        public static readonly int[] BlastCount = new int[4];
        public static int Tracers, Casings, Holes;

        /// <summary>Hacia dónde está el aire desde aquí (para que el fogonazo salga de la tierra y no hacia ella).</summary>
        private static Vector2 Outward(Vector2 at, float r)
        {
            Vector2 sum = Vector2.up * 0.6f;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (DestructibleTerrain.IsSolidAtWorld(at + d * r * 1.15f)) sum -= d; else sum += d * 0.35f;
            }
            return sum.sqrMagnitude > 0.05f ? sum.normalized : Vector2.up;
        }

        private static void BlastLook(Vector2 at, float r, float k, Color32 dirt, Blast kind)
        {
            BlastCount[(int)kind]++;
            if (kind == Blast.Rocket) RocketFan(at, r, k); else if (kind == Blast.Grenade) Shrapnel(at, r, k); else if (kind == Blast.Dynamite) Geyser(at, r, k, dirt);
        }

        /// <summary>Bazuca: un abanico de lenguas de fuego que sale de la tierra hacia fuera.</summary>
        private static void RocketFan(Vector2 at, float r, float k)
        {
            var fx = I; Vector2 n = Outward(at, r);
            for (int i = 0; i < 11; i++)
            {
                float q = i / 10f * 2f - 1f; Vector2 d = Quaternion.Euler(0f, 0f, q * 68f + Random.Range(-9f, 9f)) * n;
                float far = (1f - Mathf.Abs(q) * 0.3f) * Random.Range(0.55f, 1.15f);
                for (int j = 0; j < 8; j++)
                {
                    ref var p = ref fx.New(at + d * r * 0.15f, d * (r * (1.6f + j * 1.15f) * far), Random.Range(0.24f, 0.38f), Cloud(i + j)); Shine(ref p);
                    p.drag = 4.2f; p.s0 = r * (0.5f - j * 0.046f); p.s1 = r * Mathf.Max(0.07f, 0.52f - j * 0.062f);
                    p.c0 = new Color(1f, 1f, 0.82f, 1f); p.cm = new Color(1f, 0.62f - j * 0.04f, 0.1f, 0.95f); p.c1 = new Color(0.55f, 0.08f, 0.02f, 0f); p.midT = 0.35f;
                    p.rot = Random.Range(0f, 360f);
                }
            }
            for (int i = 0; i < 12; i++)
            {
                Vector2 d = Quaternion.Euler(0f, 0f, Random.Range(-65f, 65f)) * n;
                ref var p = ref fx.New(at, d * Random.Range(9f, 17f) * k, Random.Range(0.25f, 0.5f), square); Shine(ref p);
                p.gravity = 5f; p.drag = 1.5f; p.s0 = 2f / 32f; p.s1 = 1f / 32f; p.stretch = 0.05f; p.c0 = new Color(1f, 0.95f, 0.6f); p.c1 = new Color(1f, 0.4f, 0.05f, 0f);
            }
        }

        /// <summary>Granada: cascos de metal que salen silbando con su raya, y poco humo, gris.</summary>
        private static void Shrapnel(Vector2 at, float r, float k)
        {
            var fx = I;
            for (int i = 0; i < 18; i++)
            {
                float a = (i + Random.Range(-0.3f, 0.3f)) / 18f * Mathf.PI * 2f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a) + 0.12f).normalized;
                ref var p = ref fx.New(at + d * r * 0.2f, d * Random.Range(13f, 22f) * k, Random.Range(0.45f, 0.9f), square, GibOrder); Shine(ref p);
                p.gravity = 7f; p.drag = 0.9f; p.s0 = p.s1 = Random.Range(1.8f, 2.8f) / 32f; p.stretch = 0.075f;
                p.c0 = new Color(1f, 1f, 0.9f); p.cm = new Color(1f, 0.78f, 0.35f); p.c1 = new Color(0.45f, 0.42f, 0.42f, 0f); p.midT = 0.35f;
                p.collides = true; p.bounces = 1; p.restitution = 0.45f; if (i % 3 == 0) { p.trailEvery = 0.022f; p.trailKind = 2; }
            }
            for (int i = 0; i < 8; i++)
            {
                Vector2 d = Random.insideUnitCircle; float g = Random.Range(0.42f, 0.62f);
                ref var p = ref fx.New(at + d * r * 0.25f, d * 1.6f + Vector2.up * 0.5f, Random.Range(0.7f, 1.3f), Cloud(i));
                p.drag = 2.4f; p.wind = 0.3f; p.s0 = r * 0.3f; p.s1 = r * Random.Range(0.6f, 0.85f); p.c0 = new Color(g, g, g * 1.03f, 0.85f); p.c1 = new Color(g, g, g, 0f); p.rot = Random.Range(0f, 360f);
            }
            fx.Later(0.05f, () => Sfx.Play(Sfx.Id.Metal, 0.35f, 0.3f));
        }

        /// <summary>Dinamita: la tierra sube en un chorro alto y luego llueve.</summary>
        private static void Geyser(Vector2 at, float r, float k, Color32 dirt)
        {
            var fx = I; float load = fx.count > 1300 ? 0.5f : 1f; float up = Mathf.Sqrt(2f * 11f * r * 2.6f);   // hasta 2,6 radios de alto
            for (int w = 0; w < 4; w++)
            {
                int wave = w;
                fx.Later(w * 0.06f, () =>
                {
                    for (int i = 0; i < Mathf.RoundToInt(13 * load); i++)
                    {
                        float q = Random.Range(-1f, 1f), v = up * Random.Range(0.55f, 1f) * (1f - wave * 0.12f);
                        ref var p = ref fx.New(at + new Vector2(q * r * 0.28f, 0f), new Vector2(q * r * 0.75f, v), Random.Range(1.5f, 2.6f), i % 3 == 0 ? Rock(i) : square, GibOrder);
                        p.gravity = 11f; p.drag = 0.08f; float s = i % 3 == 0 ? 1.3f : Random.Range(2f, 4.5f) / 32f; p.s0 = p.s1 = s;
                        p.c0 = Shade(dirt, Random.Range(0.6f, 1.15f)); p.fadeLate = true; p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-500f, 500f);
                        p.collides = true; p.sticks = true; p.bounces = 1; p.restitution = 0.2f;
                    }
                    for (int i = 0; i < Mathf.RoundToInt(5 * load); i++)
                    {
                        var c = DustColor(dirt, Random.Range(0.85f, 1.15f));
                        ref var p = ref fx.New(at + new Vector2(Random.Range(-0.2f, 0.2f) * r, r * 0.2f), new Vector2(Random.Range(-0.25f, 0.25f) * r, up * Random.Range(0.45f, 0.85f)), Random.Range(0.9f, 1.7f), Cloud(i + wave));
                        p.gravity = 8f; p.drag = 0.7f; p.s0 = r * 0.28f; p.s1 = r * Random.Range(0.55f, 0.8f); p.c0 = new Color(c.r, c.g, c.b, 0.95f); p.c1 = new Color(c.r, c.g, c.b, 0f); p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-60f, 60f);
                    }
                });
            }
        }

        // ============================================================
        //  LANZALLAMAS
        // ============================================================
        /// <summary>Un trozo de chorro (se llama cada <paramref name="every"/> s): sale grueso, se abre, y lo que toca se queda negro.</summary>
        public static void FlameJet(Vector2 at, Vector2 dir, float every)
        {
            var fx = I; dir = dir.normalized; at -= dir * 0.42f; const float Speed = 12.5f; float reach = 6.2f; bool hit = false;
            for (float d = 0.2f; d < 6.2f; d += 0.16f) if (DestructibleTerrain.IsSolidAtWorld(at + dir * d + Vector2.down * (d * d * 0.012f))) { reach = d; hit = true; break; }
            int n = fx.count > 1500 ? 6 : 12;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * every; Vector2 v = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-5.5f, 5.5f)) * dir) * Speed * Random.Range(0.88f, 1.1f);
                bool core = i % 3 == 0;
                ref var p = ref fx.New(at + v * t, v, Mathf.Min(0.62f, reach / Speed + 0.14f) * Random.Range(0.85f, 1.1f), Cloud(i + (int)(Time.time * 30f)), core ? SortingOrder + 1 : SortingOrder); Shine(ref p);
                p.gravity = -1.4f; p.drag = 1.1f; p.s0 = core ? 0.16f : 0.24f; p.s1 = core ? 0.65f : Random.Range(1.05f, 1.5f); p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-260f, 260f);
                p.c0 = core ? new Color(1f, 1f, 0.9f, 1f) : new Color(1f, 0.9f, 0.45f, 1f); p.cm = core ? new Color(1f, 0.8f, 0.25f, 1f) : new Color(1f, 0.42f, 0.06f, 0.95f); p.c1 = new Color(0.35f, 0.06f, 0.02f, 0f); p.midT = 0.5f;
                p.collides = true; p.sticks = true;
            }
            for (int i = 0; i < 2; i++)   // humo negro por encima
            {
                float d = Random.Range(0.4f, 1f) * reach;
                ref var p = ref fx.New(at + dir * d + Vector2.up * 0.3f, dir * 1.5f + Vector2.up * Random.Range(1f, 2f), Random.Range(0.8f, 1.6f), Cloud(i + 2));
                p.drag = 1f; p.wind = 0.4f; p.s0 = 0.3f; p.s1 = 1.1f; p.c0 = new Color(0.1f, 0.09f, 0.09f, 0f); p.cm = new Color(0.1f, 0.09f, 0.09f, 0.5f); p.c1 = new Color(0.1f, 0.09f, 0.09f, 0f); p.midT = 0.25f; p.rot = Random.Range(0f, 360f);
            }
            for (float d = 0.8f; d < reach; d += 1.5f) GameLights.Flash(at + dir * d, 2.6f, 0.12f, GameLights.Fire, 1.5f);
            if (!hit) return;
            Vector2 end = at + dir * reach;
            for (int i = 0; i < 4; i++) DestructibleTerrain.StainAtWorld(end + Random.insideUnitCircle * 0.5f + dir * 0.08f, new Color32(16, 12, 11, 255), Random.Range(3, 6), 0.7f);
            for (int i = 0; i < 3; i++)   // se desparrama
            {
                Vector2 side = new Vector2(-dir.y, dir.x) * (i % 2 == 0 ? 1f : -1f);
                ref var p = ref fx.New(end - dir * 0.15f, side * Random.Range(2f, 4.5f) - dir * 0.6f + Vector2.up * 0.6f, Random.Range(0.3f, 0.55f), Cloud(i)); Shine(ref p);
                p.gravity = -2f; p.drag = 3f; p.s0 = 0.5f; p.s1 = 0.9f; p.c0 = new Color(1f, 0.8f, 0.3f, 1f); p.cm = new Color(1f, 0.36f, 0.05f, 0.9f); p.c1 = new Color(0.3f, 0.05f, 0.02f, 0f); p.midT = 0.4f; p.rot = Random.Range(0f, 360f);
            }
        }

        // ============================================================
        //  BALAS
        // ============================================================
        /// <summary>Casquillo de latón que salta, rebota y se queda un rato.</summary>
        public static void Casing(Vector2 at, float side)
        {
            Casings++;
            ref var p = ref I.New(at, new Vector2(side * Random.Range(1.4f, 3f), Random.Range(3f, 4.8f)), Random.Range(3f, 4.5f), CasingSprite(), GibOrder);
            p.gravity = 11f; p.s0 = p.s1 = 1.15f; p.fadeLate = true; p.rot = Random.Range(0f, 360f); p.spin = Random.Range(700f, 1200f) * -side;
            p.collides = true; p.bounces = 3; p.restitution = 0.45f; p.sticks = true;
        }
        private static Sprite casing;
        private static Sprite CasingSprite()
        {
            if (casing != null) return casing;
            Color32 o = new(60, 40, 14, 255), l = new(255, 226, 120, 255), m = new(222, 168, 60, 255), d = new(160, 108, 32, 255);
            var t = new Texture2D(5, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(new[] { d, d, d, d, o, m, m, m, m, d, l, l, l, m, o }); t.Apply(false);
            return casing = Sprite.Create(t, new Rect(0, 0, 5, 3), new Vector2(0.5f, 0.5f), 32f);
        }

        /// <summary>El agujero que deja una bala: hueco negro con el borde claro, y un momento al rojo.</summary>
        public static void BulletHole(Vector2 at, Vector2 dir, float size = 1f)
        {
            Holes++;
            Vector2 p0 = at + dir * 0.05f;
            DestructibleTerrain.StainAtWorld(p0, new Color32(205, 178, 138, 255), Mathf.RoundToInt(2f * size), 0.45f);
            DestructibleTerrain.StainAtWorld(p0, new Color32(10, 7, 6, 255), Mathf.Max(1, Mathf.RoundToInt(size)), 0.95f);
            ref var h = ref I.New(p0, Vector2.zero, 0.5f, soft); Shine(ref h);
            h.s0 = 0.22f * size; h.s1 = 0.08f; h.c0 = new Color(1f, 0.75f, 0.35f, 1f); h.c1 = new Color(1f, 0.15f, 0f, 0f);
        }

        /// <summary>Una bala que se ve ir: el trazo corre de la boca al blanco y deja un hilo de humo. Al llegar, <paramref name="arrive"/>.</summary>
        public static void Tracer(Vector2 from, Vector2 to, float width, Color color, System.Action arrive = null)
        {
            Tracers++;
            BulletTracer.Spawn(from, to, width, color, arrive);
        }

        // ============================================================
        //  AIRE: ventilador e imán
        // ============================================================
        private static readonly Color[] GustLeaf = { new(0.45f, 0.6f, 0.22f), new(0.78f, 0.55f, 0.2f), new(0.6f, 0.32f, 0.16f), new(0.92f, 0.9f, 0.82f), new(0.85f, 0.82f, 0.6f) };
        /// <summary>Racha del ventilador: hojas, papeles y polvo que se van con el aire.</summary>
        public static void Gust(Vector2 o, Vector2 dir, float range)
        {
            var fx = I; Vector2 n = new(-dir.y, dir.x);
            for (int i = 0; i < 2; i++)
            {
                bool paper = Random.value < 0.35f;
                ref var p = ref fx.New(o + dir * Random.Range(0.1f, range * 0.45f) + n * Random.Range(-0.8f, 0.8f), dir * Random.Range(8f, 13f) + n * Random.Range(-1.6f, 1.6f), Random.Range(0.5f, 0.95f), square, GibOrder);
                p.gravity = 1.2f; p.drag = 0.5f; p.flip = Random.Range(2f, 5f); p.spin = Random.Range(-500f, 500f); p.sway = 0.8f; p.fadeLate = true;
                p.s0 = p.s1 = (paper ? 5f : Random.Range(2.5f, 4f)) / 32f; p.c0 = GustLeaf[paper ? 3 : Random.Range(0, GustLeaf.Length)];
            }
            ref var c = ref fx.New(o + dir * Random.Range(0f, range * 0.5f) + n * Random.Range(-0.7f, 0.7f), dir * Random.Range(6f, 9f), Random.Range(0.45f, 0.8f), Cloud(Random.Range(0, 6)));
            c.drag = 1f; c.s0 = 0.3f; c.s1 = 1.3f; c.c0 = new Color(0.95f, 0.97f, 1f, 0f); c.cm = new Color(0.95f, 0.97f, 1f, 0.3f); c.c1 = new Color(0.95f, 0.97f, 1f, 0f); c.midT = 0.3f; c.rot = Random.Range(0f, 360f);
            Vector2 g = o + dir * Random.Range(1f, range * 0.8f);
            if (Ground(g, 1.6f, out var floor)) Dust(floor, (dir + Vector2.up * 0.5f).normalized, 2);
        }

        /// <summary>Onda roja que se cierra sobre el imán.</summary>
        public static void MagnetWave(Vector2 at, float range)
        {
            ref var p = ref I.New(at, Vector2.zero, 0.75f, Ring()); Shine(ref p);
            p.s0 = range * 1.1f; p.s1 = 0.4f; p.c0 = new Color(1f, 0.15f, 0.1f, 0f); p.cm = new Color(1f, 0.22f, 0.14f, 0.34f); p.c1 = new Color(1f, 0.6f, 0.4f, 0.75f); p.midT = 0.35f;
        }
        /// <summary>Chatarra enterrada: primero tiembla en el sitio y luego sale disparada al imán.</summary>
        public static void MagnetScrap(Vector2 at, float range)
        {
            var fx = I; Vector2 from = at + new Vector2(Random.Range(0.35f, 0.85f) * range * (Random.value < 0.5f ? -1f : 1f), 1.5f);
            if (!Ground(from, 5f, out var floor)) return;
            int kind = Random.Range(0, 3); float shade = Random.Range(0.55f, 0.95f), size = kind == 0 ? 1.1f : Random.Range(3f, 5f) / 32f; var tint = kind == 0 ? Color.white : new Color(shade, shade, shade * 1.06f);
            Sprite sp = kind == 0 ? CasingSprite() : square;
            for (int i = 0; i < 9; i++)
                fx.Later(i * 0.045f, () => { ref var q = ref fx.New(floor + new Vector2(Random.Range(-0.05f, 0.05f), 0.06f + Random.Range(0f, 0.08f)), Vector2.zero, 0.05f, sp, GibOrder); q.s0 = q.s1 = size; q.c0 = q.c1 = tint; q.rot = Random.Range(-40f, 40f); });
            fx.Later(0.42f, () =>
            {
                Vector2 to = at - floor; float t = Mathf.Clamp(to.magnitude / 13f, 0.12f, 0.6f);
                ref var q = ref fx.New(floor + Vector2.up * 0.1f, to / t, t, sp, GibOrder); q.s0 = q.s1 = size; q.c0 = q.c1 = tint; q.spin = 1400f; q.trailEvery = 0.03f; q.trailKind = 2;
                fx.Later(t, () => Sparks(at, 3, new Color(1f, 0.8f, 0.5f), 1f, 3f));
            });
        }
    }

    /// <summary>0.99.22 — El trazo de una bala. Se reutilizan: una ráfaga no crea nada nuevo.</summary>
    public class BulletTracer : MonoBehaviour
    {
        private static readonly Stack<BulletTracer> free = new();
        private static Material mat;
        private LineRenderer bolt, smoke;
        private Vector2 from, dir; private float len, age, width; private Color color; private System.Action arrive; private bool arrived;
        private const float Speed = 95f, Bolt = 1.7f, Linger = 0.32f;

        public static void Spawn(Vector2 from, Vector2 to, float width, Color color, System.Action arrive)
        {
            BulletTracer t = null;
            while (free.Count > 0 && t == null) t = free.Pop();
            if (t == null)
            {
                if (mat == null) mat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
                t = new GameObject("Bala").AddComponent<BulletTracer>(); t.bolt = Line(t.transform, 301); t.smoke = Line(t.transform, 299);
            }
            t.from = from; t.dir = to - from; t.len = t.dir.magnitude; t.dir = t.len > 0.001f ? t.dir / t.len : Vector2.right; t.age = 0f; t.width = width; t.color = color; t.arrive = arrive; t.arrived = false;
            t.gameObject.SetActive(true); t.LateUpdate();
        }
        private static LineRenderer Line(Transform p, int order)
        {
            var g = new GameObject("trazo"); g.transform.SetParent(p, false);
            var l = g.AddComponent<LineRenderer>(); l.sharedMaterial = mat; l.positionCount = 2; l.sortingOrder = order; l.numCapVertices = 2; l.useWorldSpace = true; return l;
        }
        private void LateUpdate()
        {
            age += Time.deltaTime;
            float head = Mathf.Min(len, age * Speed + 0.6f), tail = Mathf.Clamp(age * Speed - Bolt, 0f, len);
            bolt.enabled = tail < len;
            bolt.SetPosition(0, from + dir * tail); bolt.SetPosition(1, from + dir * head);
            bolt.startWidth = width * 0.25f; bolt.endWidth = width; bolt.startColor = new Color(color.r, color.g * 0.7f, color.b * 0.4f, 0f); bolt.endColor = color;
            float a = 0.4f * (1f - age / (len / Speed + Linger));
            smoke.SetPosition(0, from); smoke.SetPosition(1, from + dir * head); smoke.startWidth = smoke.endWidth = width * (0.35f + age * 1.2f);
            smoke.startColor = new Color(0.9f, 0.88f, 0.82f, Mathf.Max(0f, a * 0.4f)); smoke.endColor = new Color(0.95f, 0.92f, 0.85f, Mathf.Max(0f, a));
            GameLights.Add(from + dir * head, 1.2f, GameLights.Warm, bolt.enabled ? 0.8f : 0f);
            if (!arrived && age * Speed + 0.6f >= len) { arrived = true; var f = arrive; arrive = null; f?.Invoke(); }
            if (a <= 0f) { gameObject.SetActive(false); free.Push(this); }
        }
    }
}
