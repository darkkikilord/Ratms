using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.3 — TRIPAS ELÁSTICAS: una cuerda blanda que une dos trozos de rata. Se
    ///  estira cuando salen volando, cuelga, se arrastra por el suelo y, si tiran
    ///  demasiado, SE PARTE y cada mitad cae por su lado. Es una cuerda de puntos
    ///  (Verlet) que choca con la tierra; solo visual y local.
    /// </summary>
    public sealed class GutRope : MonoBehaviour
    {
        private const int N = 15;
        private const int MaxRopes = 8;
        private const float Seg = 0.11f, Snap = 3.4f;
        private static readonly List<GutRope> all = new();

        private readonly Vector2[] p = new Vector2[N], old = new Vector2[N];
        private Transform a, b;
        private LineRenderer dark, lightLine;
        private float t, nextDrip;
        private bool cut;
        private static Material mat;

        public static void Tie(Transform a, Transform b)
        {
            if (!Fx.GoreOn || a == null || b == null) return;
            if (all.Count >= MaxRopes && all[0] != null) Destroy(all[0].gameObject);
            var r = new GameObject("Tripas").AddComponent<GutRope>();
            r.a = a; r.b = b;
            for (int i = 0; i < N; i++) r.p[i] = r.old[i] = Vector2.Lerp(a.position, b.position, i / (N - 1f)) + Random.insideUnitCircle * 0.02f;
            r.dark = r.Line("Borde", 3.4f / 32f, new Color(0.40f, 0.05f, 0.07f), 60);
            r.lightLine = r.Line("Carne", 1.7f / 32f, new Color(0.90f, 0.46f, 0.50f), 61);
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private LineRenderer Line(string n, float w, Color c, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = mat != null ? mat : mat = new Material(Shader.Find("Sprites/Default"));
            l.positionCount = N; l.widthMultiplier = w; l.startColor = l.endColor = c; l.sortingOrder = order;
            l.numCornerVertices = 1;
            return l;
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (dt <= 0f) return;
            t += dt;
            if (!cut && (a == null || b == null || ((Vector2)(a.position - b.position)).magnitude > Snap))
            {
                cut = true;
                Fx.Blood(p[N / 2], Vector2.up, 12f);
                Sfx.Plop(5f);
            }
            for (int i = 0; i < N; i++)
            {
                Vector2 v = (p[i] - old[i]) * 0.985f;
                old[i] = p[i];
                Vector2 to = p[i] + v + Vector2.down * (11f * dt * dt);
                if (DestructibleTerrain.IsSolidAtWorld(to)) { old[i] = p[i]; to = new Vector2(p[i].x + v.x * 0.3f, p[i].y); if (DestructibleTerrain.IsSolidAtWorld(to)) to = p[i]; }
                p[i] = to;
            }
            for (int it = 0; it < 6; it++)
            {
                if (a != null) p[0] = a.position;
                if (b != null) p[N - 1] = b.position;
                for (int i = 0; i < N - 1; i++)
                {
                    if (cut && i == N / 2) continue;   // por aquí se ha partido
                    Vector2 d = p[i + 1] - p[i];
                    float len = d.magnitude;
                    if (len < Seg || len < 0.0001f) continue;
                    Vector2 fix = d * (0.5f * (len - Seg) / len);
                    p[i] += fix; p[i + 1] -= fix;
                }
            }
            if (t < 5f && Time.time >= nextDrip) { nextDrip = Time.time + 0.16f; Fx.Drip(p[Random.Range(1, N - 1)]); }

            float fade = Mathf.Clamp01((30f - t) / 3f);
            if (fade <= 0f || (a == null && b == null)) { Destroy(gameObject); return; }
            Draw(dark, fade); Draw(lightLine, fade);
        }

        private void Draw(LineRenderer l, float fade)
        {
            var amb = GameLights.Level >= 2 ? Color.white : GameLights.Ambient;
            var c = l == dark ? new Color(0.40f, 0.05f, 0.07f) : new Color(0.90f, 0.46f, 0.50f);
            c = new Color(c.r * Mathf.Lerp(0.5f, 1f, amb.r), c.g * Mathf.Lerp(0.5f, 1f, amb.g), c.b * Mathf.Lerp(0.5f, 1f, amb.b), fade);
            if (!cut) { l.positionCount = N; l.startColor = l.endColor = c; for (int i = 0; i < N; i++) l.SetPosition(i, p[i]); return; }
            // Partida: cada línea pinta un trozo (el que aún tenga dueño)
            bool left = l == dark ? a != null : b == null;
            int from = left ? 0 : N / 2 + 1, n = left ? N / 2 + 1 : N - N / 2 - 1;
            l.positionCount = n;
            l.startColor = l.endColor = new Color(0.72f * amb.r, 0.26f * amb.g, 0.30f * amb.b, fade);
            l.widthMultiplier = 2.4f / 32f;
            for (int i = 0; i < n; i++) l.SetPosition(i, p[from + i]);
        }
    }

    /// <summary>
    ///  0.99.3 — MUÑÓN: al perder una pata o un brazo (o la cabeza), sale sangre A
    ///  PULSOS, cada latido más floja, siguiendo a la rata.
    /// </summary>
    public sealed class StumpSpurt : MonoBehaviour
    {
        private Transform body;
        private Vector2 offset, dir;
        private float t, life, nextDrop, power;

        public static void Attach(Transform body, Vector2 worldAt, Vector2 dir, float seconds, float power = 1f)
        {
            if (!Fx.GoreOn || body == null) return;
            var s = new GameObject("Muñón").AddComponent<StumpSpurt>();
            s.body = body; s.offset = worldAt - (Vector2)body.position; s.dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.up; s.life = seconds; s.power = power;
        }

        private void Update()
        {
            t += Time.deltaTime;
            if (body == null || t > life) { Destroy(gameObject); return; }
            float fade = 1f - t / life;
            float beat = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(t * 9f)), 3f);   // latidos
            if (Time.time < nextDrop) return;
            nextDrop = Time.time + 0.022f;
            Vector2 at = (Vector2)body.position + offset;
            if (beat > 0.25f) Fx.Spurt(at, (dir + Random.insideUnitCircle * 0.16f) * (power * (1.6f + 4.4f * beat * fade)));
            else if (Random.value < 0.25f) Fx.Drip(at);
        }
    }
}
