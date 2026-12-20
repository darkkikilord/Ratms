using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.84 — TORNADO (dibujo; el arrastre lo decide el servidor en
    ///  <c>NetworkTurnManager.TornadoTick</c>).
    ///
    ///  Antes era un remolino apoyado en lo más alto del terreno: parecía un
    ///  objeto que chocaba con las colinas y no llegaba a las que estaban en un
    ///  hoyo. Ahora es un EMBUDO enorme al FONDO del mapa, del agua al cielo,
    ///  que pasa por detrás de todo. Para que se note que también arrastra
    ///  dentro de las cuevas, por delante van ráfagas de polvo de arriba abajo.
    ///
    ///  El embudo son dos mallas (dentro y fuera) con una textura de vetas que
    ///  gira: la coordenada U sigue el arcoseno del ancho, así que parece un
    ///  cilindro dando vueltas y no un dibujo plano que se desliza.
    /// </summary>
    public class TornadoFx : MonoBehaviour
    {
        private const int Rows = 44, Cols = 10;
        private const int Debris = 70, Gusts = 34;

        private struct Layer { public Mesh mesh; public Vector3[] v; public Vector2[] uv; public Color[] c; public float width, spin, alpha; public Color tint; }
        private Layer[] layers;
        private readonly SpriteRenderer[] bits = new SpriteRenderer[Debris];
        private readonly float[] h = new float[Debris], ph = new float[Debris], sp = new float[Debris], rr = new float[Debris];
        private readonly SpriteRenderer[] gust = new SpriteRenderer[Gusts];
        private readonly float[] gy = new float[Gusts], gp = new float[Gusts], gs = new float[Gusts];
        private float x, nextBlow, nextWhoosh, born;
        private DestructibleTerrain terrain;
        private static Texture2D streaks;

        private void Start()
        {
            born = Time.time;
            layers = new[]
            {
                MakeLayer("EmbudoFuera", 1f, 0.55f, 0.75f, new Color(0.60f, 0.55f, 0.47f), -9),
                MakeLayer("EmbudoDentro", 0.62f, 0.95f, 0.85f, new Color(0.36f, 0.32f, 0.28f), -8),
            };
            for (int i = 0; i < Debris; i++)
            {
                bits[i] = new GameObject("escombro").AddComponent<SpriteRenderer>();
                bits[i].transform.SetParent(transform, false);
                bits[i].sprite = DebrisSprite(i % 5);
                h[i] = Random.value; ph[i] = Random.value * Mathf.PI * 2f; sp[i] = Random.Range(2.4f, 4.4f); rr[i] = Random.Range(0.75f, 1.3f);
            }
            for (int i = 0; i < Gusts; i++)
            {
                gust[i] = new GameObject("rafaga").AddComponent<SpriteRenderer>();
                gust[i].transform.SetParent(transform, false);
                gust[i].sprite = Weather050.SoftDot();
                gust[i].sortingOrder = 64;
                gy[i] = Random.value; gp[i] = Random.value * Mathf.PI * 2f; gs[i] = Random.Range(2.2f, 3.6f);
            }
        }

        private Layer MakeLayer(string n, float width, float spin, float alpha, Color tint, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var l = new Layer { mesh = new Mesh { name = n }, width = width, spin = spin, alpha = alpha, tint = tint };
            int nv = (Rows + 1) * (Cols + 1);
            l.v = new Vector3[nv]; l.uv = new Vector2[nv]; l.c = new Color[nv];
            var tri = new int[Rows * Cols * 6];
            for (int r = 0, t = 0; r < Rows; r++)
                for (int k = 0; k < Cols; k++)
                {
                    int a = r * (Cols + 1) + k, b = a + Cols + 1;
                    tri[t++] = a; tri[t++] = b; tri[t++] = a + 1; tri[t++] = a + 1; tri[t++] = b; tri[t++] = b + 1;
                }
            l.mesh.MarkDynamic();
            l.mesh.vertices = l.v;
            l.mesh.triangles = tri;
            go.AddComponent<MeshFilter>().sharedMesh = l.mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = Streaks() };
            mr.sortingOrder = order;   // detrás del terreno y del fondo de las cuevas, delante del paisaje
            return l;
        }

        /// <summary>Vetas de polvo inclinadas, sin costura en horizontal (la textura da la vuelta al embudo).</summary>
        private static Texture2D Streaks()
        {
            if (streaks != null) return streaks;
            const int W = 128, H = 64;
            streaks = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int xx = 0; xx < W; xx++)
                {
                    float a = (xx / (float)W) * Mathf.PI * 2f, b = (y / (float)H) * Mathf.PI * 2f;
                    float n = 0.5f + 0.22f * Mathf.Sin(a * 2f + b) + 0.16f * Mathf.Sin(a * 5f + b * 2f + 1f) + 0.12f * Mathf.Sin(a * 9f - b + 2f) + 0.08f * Mathf.Sin(a * 14f + b * 4f);
                    n = Mathf.Round(Mathf.Clamp01(n) * 5f) / 5f;   // a escalones: pixel-art
                    byte g = (byte)(150 + n * 105f);
                    px[y * W + xx] = new Color32(g, g, g, (byte)(70 + n * 185f));
                }
            streaks.SetPixels32(px);
            streaks.Apply();
            return streaks;
        }

        private static readonly Sprite[] debrisCache = new Sprite[5];
        private static Sprite DebrisSprite(int kind)
        {
            if (debrisCache[kind] != null) return debrisCache[kind];
            // tabla, hoja, ladrillo, piedra y... un cubo (que nunca falte)
            string[][] art =
            {
                new[] { "wwwwwww", "WWWWWWw" },
                new[] { ".gg.", "gGGg", ".gg." },
                new[] { "rrrr", "rKKr", "rrrr" },
                new[] { ".mm.", "mMMm", ".mm." },
                new[] { "MMMMM", "mMMMm", ".mMm.", ".mmm." },
            };
            var rows = art[kind];
            var t = new Texture2D(rows[0].Length, rows.Length) { filterMode = FilterMode.Point };
            for (int y = 0; y < rows.Length; y++)
                for (int xx = 0; xx < rows[0].Length; xx++)
                    t.SetPixel(xx, rows.Length - 1 - y, rows[y][xx] switch
                    {
                        'w' => new Color(0.32f, 0.21f, 0.12f), 'W' => new Color(0.5f, 0.34f, 0.2f), 'g' => new Color(0.25f, 0.33f, 0.15f), 'G' => new Color(0.4f, 0.5f, 0.22f),
                        'r' => new Color(0.38f, 0.16f, 0.12f), 'K' => new Color(0.6f, 0.27f, 0.2f), 'm' => new Color(0.28f, 0.29f, 0.32f), 'M' => new Color(0.48f, 0.5f, 0.54f),
                        _ => Color.clear,
                    });
            t.Apply();
            return debrisCache[kind] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 24f);
        }

        /// <summary>Medio ancho del embudo a una altura (0 = abajo, 1 = arriba).</summary>
        private static float HalfWidth(float k) => 0.9f + 1.3f * k + 5.2f * k * k * k;
        /// <summary>Serpentea: más cuanto más arriba.</summary>
        private static float Sway(float k) => Mathf.Sin(Time.time * 0.9f + k * 4.2f) * (0.25f + 1.5f * k) + Mathf.Sin(Time.time * 2.1f + k * 9f) * 0.22f * k;

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: TornadoFx.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            var tm = NetworkTurnManager.Instance;
            if (tm == null || layers == null) return;
            if (terrain == null) terrain = FindFirstObjectByType<DestructibleTerrain>();
            if (terrain == null) return;
            float target = tm.TornadoX.Value;
            x = Mathf.Abs(x - target) > 6f ? target : Mathf.Lerp(x, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
            float y0 = terrain.transform.position.y - 1f, height = terrain.WorldSize.y + 9f;
            float appear = Mathf.Clamp01((Time.time - born) / 1.5f);

            for (int i = 0; i < layers.Length; i++) DrawLayer(ref layers[i], y0, height, appear);

            for (int i = 0; i < Debris; i++)
            {
                h[i] += Time.deltaTime * 0.09f; if (h[i] > 1f) h[i] -= 1f;
                ph[i] += Time.deltaTime * sp[i];
                float s = Mathf.Sin(ph[i]), w = HalfWidth(h[i]) * rr[i];
                var t = bits[i].transform;
                t.position = new Vector3(x + Sway(h[i]) + Mathf.Cos(ph[i]) * w, y0 + h[i] * height + s * 0.25f, 0f);
                t.rotation = Quaternion.Euler(0f, 0f, ph[i] * 140f);
                t.localScale = Vector3.one * (0.8f + h[i] * 1.1f) * (1f + 0.25f * s);
                bits[i].color = new Color(0.75f + 0.25f * s, 0.75f + 0.25f * s, 0.75f + 0.25f * s, appear);
                bits[i].sortingOrder = s > 0f ? -7 : -10;   // gira alrededor del embudo, siempre al fondo
            }

            // Ráfagas por DELANTE, en toda la altura: así se ve que en los hoyos y en las cuevas también tira
            for (int i = 0; i < Gusts; i++)
            {
                gp[i] += Time.deltaTime * gs[i];
                float k = gy[i], c = Mathf.Cos(gp[i]), s = Mathf.Sin(gp[i]);
                float reach = NetworkTurnManager.TornadoReach;
                gust[i].transform.position = new Vector3(x + c * reach, y0 + 1f + k * (height - 8f) + s * 0.3f, 0f);
                gust[i].transform.localScale = new Vector3(2.6f, 0.22f, 1f);
                gust[i].color = new Color(0.86f, 0.8f, 0.68f, s > 0f ? 0.26f * s * appear : 0f);
            }

            // Lo que solo existe en cada PC (trozos, gas, gotas) también se lo lleva
            if (Time.time >= nextBlow)
            {
                nextBlow = Time.time + 0.15f;
                for (float y = y0 + 2f; y < y0 + height - 8f; y += 5f)
                {
                    var o = new Vector2(x, y);
                    BodyParts.Blow(o, Vector2.up, 6f, 1.6f);
                    GasSystem.Blow(o, Vector2.up, 6f, 1f);
                    WaterSystem.Blow(o, Vector2.up, 6f, 1.2f);
                }
            }
            var cam = Camera.main;
            if (cam != null && Time.time >= nextWhoosh)
            {
                nextWhoosh = Time.time + 1.3f;
                float vol = Mathf.Clamp01(1.3f - Mathf.Abs(cam.transform.position.x - x) / 22f);
                if (vol > 0.05f) Sfx.PlayPitched(Sfx.Id.Whoosh, 0.6f * vol, Random.Range(0.55f, 0.75f));
            }
        }

        private void DrawLayer(ref Layer l, float y0, float height, float appear)
        {
            int i = 0;
            for (int r = 0; r <= Rows; r++)
            {
                float k = r / (float)Rows;
                float w = HalfWidth(k) * l.width, cx = x + Sway(k);
                // Se deshace al llegar a las nubes y nace del suelo
                float fade = Mathf.Clamp01(k * 9f) * Mathf.Clamp01((1f - k) * 4.5f) * l.alpha * appear;
                for (int c = 0; c <= Cols; c++, i++)
                {
                    float ang = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, c / (float)Cols);
                    float side = Mathf.Sin(ang), front = Mathf.Cos(ang);
                    l.v[i] = new Vector3(cx + side * w, y0 + k * height, 0f);
                    l.uv[i] = new Vector2(ang / Mathf.PI + Time.time * l.spin + k * 0.6f, k * 4f - Time.time * 0.25f);
                    float light = 0.62f + 0.38f * front - 0.16f * side;   // luz desde la izquierda: volumen
                    l.c[i] = new Color(l.tint.r * light, l.tint.g * light, l.tint.b * light, fade * Mathf.Clamp01(front * 2.2f));
                }
            }
            l.mesh.vertices = l.v;
            l.mesh.uv = l.uv;
            l.mesh.colors = l.c;
            l.mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (layers == null) return;
            foreach (var l in layers) if (l.mesh != null) Destroy(l.mesh);
        }
    }
}
