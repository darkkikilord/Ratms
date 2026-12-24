using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — PARTÍCULAS DE AMBIENTE alrededor de la cámara: hojas, polvo que
    ///  brilla en la luz, pavesas, nieve, luciérnagas, goteras, harina,
    ///  papeles, confeti, arena... Son locales, baratas (un puñado de sprites que
    ///  se reciclan al salir de la vista) y el viento del turno las empuja.
    /// </summary>
    public sealed class SceneryAir : MonoBehaviour
    {
        private Ambient kind;
        private Color32 color;
        private Transform[] t;
        private SpriteRenderer[] sr;
        private Vector2[] pos, vel;
        private float[] ph, sz;
        private Camera cam;

        public void Init(SceneryTheme theme)
        {
            kind = theme.Air;
            color = theme.AirColor;
            int n = kind == Ambient.None ? 0 : Mathf.Clamp(theme.AirCount, 0, 120);
            t = new Transform[n]; sr = new SpriteRenderer[n]; pos = new Vector2[n]; vel = new Vector2[n]; ph = new float[n]; sz = new float[n];
            cam = Camera.main;
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("aire");
                go.transform.SetParent(transform, false);
                sr[i] = go.AddComponent<SpriteRenderer>();
                bool chunky = kind == Ambient.Leaves || kind == Ambient.Paper || kind == Ambient.Confetti;
                sr[i].sprite = chunky ? SceneryTex.Square : SceneryTex.Soft;
                sr[i].sortingOrder = Random.value < 0.35f ? 66 : -13;   // unas delante del terreno, otras detrás
                t[i] = go.transform;
                ph[i] = Random.value * 100f;
                sz[i] = Random.Range(0.6f, 1.4f);
                Respawn(i, true);
            }
        }

        private void View(out Vector2 c, out float hw, out float hh)
        {
            if (cam == null) cam = Camera.main;
            c = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
            hh = cam != null && cam.orthographic ? cam.orthographicSize : 6f;
            hw = hh * (cam != null ? cam.aspect : 1.7f);
        }

        private void Respawn(int i, bool anywhere)
        {
            View(out var c, out float hw, out float hh);
            float x = c.x + Random.Range(-hw, hw) * 1.1f, y = c.y + Random.Range(-hh, hh) * 1.1f;
            if (!anywhere)
            {
                // Entra por el borde por el que vienen
                switch (kind)
                {
                    case Ambient.Embers: case Ambient.Steam: case Ambient.Spores: y = c.y - hh * 1.1f; break;
                    case Ambient.Sand: x = c.x - Mathf.Sign(Wind() + 0.3f) * hw * 1.1f; break;
                    case Ambient.Dust: case Ambient.Fireflies: break;
                    default: y = c.y + hh * 1.1f; break;
                }
            }
            pos[i] = new Vector2(x, y);
            vel[i] = kind switch
            {
                Ambient.Leaves => new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.7f, -0.35f)),
                Ambient.Snow => new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(-1.1f, -0.5f)),
                Ambient.Drips => new Vector2(0f, Random.Range(-7f, -5f)),
                Ambient.Embers => new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.5f, 1.2f)),
                Ambient.Steam => new Vector2(Random.Range(-0.1f, 0.1f), Random.Range(0.3f, 0.6f)),
                Ambient.Flour => new Vector2(Random.Range(-0.1f, 0.1f), Random.Range(-0.25f, -0.1f)),
                Ambient.Paper or Ambient.Confetti => new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.8f, -0.4f)),
                Ambient.Sand => new Vector2(Random.Range(2f, 4f), Random.Range(-0.2f, 0.2f)),
                _ => new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(-0.1f, 0.1f)),
            };
        }

        private static float Wind()
        {
            var tm = Ratms.Networking.NetworkTurnManager.Instance;
            return tm != null ? tm.Wind.Value : 0f;
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: SceneryAir.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (t == null || t.Length == 0) return;
            View(out var c, out float hw, out float hh);
            float dt = Time.deltaTime, time = Time.time, wind = Wind();
            float zoom = hh / 5.6f;
            for (int i = 0; i < t.Length; i++)
            {
                float p = ph[i];
                Vector2 v = vel[i];
                switch (kind)
                {
                    case Ambient.Leaves: v.x += Mathf.Sin(time * 2f + p) * 0.8f * dt; break;
                    case Ambient.Snow: case Ambient.Flour: v.x += Mathf.Sin(time * 1.3f + p) * 0.3f * dt; break;
                    case Ambient.Fireflies: case Ambient.Dust: case Ambient.Spores: v = new Vector2(Mathf.Sin(time * 0.7f + p) * 0.25f, Mathf.Cos(time * 0.53f + p * 1.3f) * 0.18f); break;
                    case Ambient.Embers: v.x += Mathf.Sin(time * 3f + p) * 0.5f * dt; break;
                    case Ambient.Paper: case Ambient.Confetti: v.x += Mathf.Sin(time * 1.7f + p) * 0.6f * dt; break;
                }
                vel[i] = v;
                float windK = kind == Ambient.Drips ? 0f : kind == Ambient.Sand ? 1.5f : 0.8f;
                pos[i] += (v + new Vector2(wind * windK, 0f)) * dt;
                Vector2 d = pos[i] - c;
                if (Mathf.Abs(d.x) > hw * 1.25f || Mathf.Abs(d.y) > hh * 1.25f) { Respawn(i, false); d = pos[i] - c; }
                t[i].position = new Vector3(pos[i].x, pos[i].y, 0f);

                float size = sz[i] * Mathf.Clamp(zoom * 0.35f, 0.7f, 1.6f);   // en la vista general no deben parecer cuadrados gordos
                var col = (Color)color;
                switch (kind)
                {
                    case Ambient.Leaves:
                        t[i].localScale = new Vector3(size * 1.6f, size * 0.9f * Mathf.Abs(Mathf.Sin(time * 2.4f + p)), 1f);
                        t[i].rotation = Quaternion.Euler(0f, 0f, time * 60f + p * 50f);
                        break;
                    case Ambient.Paper:
                        t[i].localScale = new Vector3(size * 2.4f, size * 1.6f * Mathf.Abs(Mathf.Cos(time * 1.8f + p)), 1f);
                        t[i].rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time + p) * 40f);
                        break;
                    case Ambient.Confetti:
                        t[i].localScale = new Vector3(size, size * 1.8f * Mathf.Abs(Mathf.Sin(time * 4f + p)), 1f);
                        t[i].rotation = Quaternion.Euler(0f, 0f, time * 120f + p * 30f);
                        col = Color.HSVToRGB(Mathf.Repeat(p * 0.137f, 1f), 0.6f, 1f); col.a = color.a / 255f;
                        break;
                    case Ambient.Drips:
                        t[i].localScale = new Vector3(size * 0.5f, size * 2.2f, 1f);
                        break;
                    case Ambient.Fireflies:
                        t[i].localScale = Vector3.one * size * 0.75f;
                        col.a *= 0.35f + 0.65f * Mathf.Max(0f, Mathf.Sin(time * 2.1f + p));
                        break;
                    case Ambient.Embers:
                        t[i].localScale = Vector3.one * size * 0.8f;
                        col.a *= 0.5f + 0.5f * Mathf.Sin(time * 9f + p);
                        break;
                    case Ambient.Steam:
                        t[i].localScale = Vector3.one * size * (2f + Mathf.Repeat(time * 0.2f + p, 1f) * 3f);
                        col.a *= 0.4f;
                        break;
                    case Ambient.Sand:
                        t[i].localScale = new Vector3(size * 2.5f, size * 0.5f, 1f);
                        break;
                    default:
                        t[i].localScale = Vector3.one * size;
                        if (kind == Ambient.Dust) col.a *= 0.4f + 0.6f * Mathf.Max(0f, Mathf.Sin(time * 0.9f + p));
                        break;
                }
                if (kind is not (Ambient.Embers or Ambient.Fireflies)) { float al = col.a; col *= Ratms.World.SkyLife.Scenery; col.a = al; }   // 1.0: anochece
                sr[i].color = col;
            }
        }
    }
}
