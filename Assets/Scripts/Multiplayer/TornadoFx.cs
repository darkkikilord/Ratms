using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.3 — TORNADO (dibujo; el arrastre lo decide el servidor en
    ///  <c>NetworkTurnManager.TornadoTick</c>).
    ///
    ///  Es un embudo enorme al FONDO del mapa, del agua al cielo, que pasa por
    ///  detrás de todo (0.84: así no parece un objeto que choca con las colinas).
    ///   · EMBUDO, nube de arriba y falda de polvo: shader <c>Luz/Tornado</c>.
    ///   · CHATARRA girando alrededor: tablas, señales, cubos... y una vaca.
    ///   · CINTAS de viento en espiral y RÁFAGAS por delante, de arriba abajo: que se
    ///     note que en los hoyos y en las cuevas también tira.
    ///   · Arranca polvo y briznas del suelo por donde pasa, SORBE los charcos, dobla
    ///     el aire, suelta relámpagos por dentro y la cámara tiembla si está cerca.
    ///  El color del polvo sale del suelo del mapa (nieve en el ártico, arena en el desierto...).
    /// </summary>
    public class TornadoFx : MonoBehaviour
    {
        private const int Debris = 150, Gusts = 46, Puffs = 70, Ribbons = 7, RibbonSteps = 26, Kinds = 8;

        private readonly SpriteRenderer[] bits = new SpriteRenderer[Debris];
        private readonly float[] h = new float[Debris], ph = new float[Debris], sp = new float[Debris], rr = new float[Debris];
        private readonly SpriteRenderer[] gust = new SpriteRenderer[Gusts];
        private readonly float[] gy = new float[Gusts], gp = new float[Gusts], gs = new float[Gusts];
        private readonly SpriteRenderer[] puff = new SpriteRenderer[Puffs];
        private readonly float[] pa = new float[Puffs], pl = new float[Puffs], pr = new float[Puffs];
        private SpriteRenderer funnel;
        private Material funnelMat, ribbonMat;
        private Mesh ribbonMesh;
        private Vector3[] rv;
        private Color[] rc;
        private float x, nextBlow, nextWhoosh, born, nextScrape, nextBolt, bolt, boltK, nextTint;
        private Color dust = new Color(0.72f, 0.66f, 0.56f);
        private DestructibleTerrain terrain;

        private void Start()
        {
            born = Time.time;
            nextBolt = Time.time + 2f;
            var sh = Resources.Load<Shader>("Luz/Tornado");
            if (sh == null || !sh.isSupported) Debug.LogError("[Tornado] No se puede usar el shader Luz/Tornado");
            else
            {
                funnelMat = new Material(sh) { hideFlags = HideFlags.DontSave };
                funnel = new GameObject("Embudo").AddComponent<SpriteRenderer>();
                funnel.transform.SetParent(transform, false);
                funnel.sprite = WaterLook.Quad();
                funnel.sharedMaterial = funnelMat;
                funnel.sortingOrder = -9;   // detrás del terreno y de las cuevas, delante del paisaje
            }
            for (int i = 0; i < Debris; i++)
            {
                bits[i] = Piece("escombro", DebrisSprite(i == 0 ? 7 : i % 7), -7);   // UNA vaca
                h[i] = Random.value; ph[i] = Random.value * Mathf.PI * 2f; sp[i] = Random.Range(2.2f, 4.8f); rr[i] = Random.Range(0.7f, 1.5f);
            }
            for (int i = 0; i < Gusts; i++)
            {
                gust[i] = Piece("rafaga", Weather050.SoftDot(), 64);
                gy[i] = Random.value; gp[i] = Random.value * Mathf.PI * 2f; gs[i] = Random.Range(2.2f, 3.8f);
            }
            for (int i = 0; i < Puffs; i++)
            {
                puff[i] = Piece("polvareda", Weather050.SoftDot(), i % 2 == 0 ? -6 : -10);
                pa[i] = Random.value * Mathf.PI * 2f; pl[i] = Random.value; pr[i] = Random.Range(0.8f, 1.3f);
            }
            MakeRibbons();
        }

        private SpriteRenderer Piece(string n, Sprite s, int order)
        {
            var sr = new GameObject(n).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.sprite = s;
            sr.sortingOrder = order;
            GameLights.Light(sr);
            sr.color = Color.clear;
            return sr;
        }

        private void MakeRibbons()
        {
            var go = new GameObject("Cintas");
            go.transform.SetParent(transform, false);
            int n = Ribbons * (RibbonSteps + 1);
            rv = new Vector3[n * 2]; rc = new Color[n * 2];
            var tri = new int[Ribbons * RibbonSteps * 6];
            for (int r = 0, t = 0; r < Ribbons; r++)
                for (int s = 0; s < RibbonSteps; s++)
                {
                    int a = (r * (RibbonSteps + 1) + s) * 2;
                    tri[t++] = a; tri[t++] = a + 1; tri[t++] = a + 2; tri[t++] = a + 2; tri[t++] = a + 1; tri[t++] = a + 3;
                }
            ribbonMesh = new Mesh { name = "Cintas", vertices = rv, colors = rc, triangles = tri };
            ribbonMesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = ribbonMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ribbonMat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
            mr.sortingOrder = -7;
        }

        private static readonly Sprite[] debrisCache = new Sprite[Kinds];
        private static Sprite DebrisSprite(int kind)
        {
            if (debrisCache[kind] != null) return debrisCache[kind];
            // tabla, hoja, ladrillo, piedra, un cubo (que nunca falte), señal, neumático y... una vaca
            string[][] art =
            {
                new[] { "wwwwwww", "WWWWWWw" },
                new[] { ".gg.", "gGGg", ".gg." },
                new[] { "rrrr", "rKKr", "rrrr" },
                new[] { ".mm.", "mMMm", ".mm." },
                new[] { "MMMMM", "mMMMm", ".mMm.", ".mmm." },
                new[] { ".RRRR.", "RyyyyR", "RyRRyR", "RyyyyR", ".RRRR.", "..mm..", "..mm..", "..mm.." },
                new[] { ".kkk.", "kkmkk", "km.mk", "kkmkk", ".kkk." },
                new[] { ".........mm.", "oookoooookko", "okkooookooPP", "okkoookkooPP", "ooooooookoo.", ".o.o...o.o..", ".k.k...k.k.." },
            };
            var rows = art[kind];
            var t = new Texture2D(rows[0].Length, rows.Length) { filterMode = FilterMode.Point };
            for (int y = 0; y < rows.Length; y++)
                for (int xx = 0; xx < rows[0].Length; xx++)
                    t.SetPixel(xx, rows.Length - 1 - y, rows[y][xx] switch
                    {
                        'w' => new Color(0.32f, 0.21f, 0.12f), 'W' => new Color(0.5f, 0.34f, 0.2f), 'g' => new Color(0.25f, 0.33f, 0.15f), 'G' => new Color(0.4f, 0.5f, 0.22f),
                        'r' => new Color(0.38f, 0.16f, 0.12f), 'K' => new Color(0.6f, 0.27f, 0.2f), 'm' => new Color(0.28f, 0.29f, 0.32f), 'M' => new Color(0.48f, 0.5f, 0.54f),
                        'R' => new Color(0.75f, 0.16f, 0.13f), 'y' => new Color(0.93f, 0.9f, 0.82f), 'k' => new Color(0.13f, 0.12f, 0.14f), 'o' => new Color(0.92f, 0.9f, 0.86f), 'P' => new Color(0.92f, 0.62f, 0.62f),
                        _ => Color.clear,
                    });
            t.Apply();
            return debrisCache[kind] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 24f);
        }

        /// <summary>Medio ancho del embudo a una altura (0 = abajo, 1 = arriba). Igual que en el shader.</summary>
        private static float HalfWidth(float k) => 1.0f + 2.3f * k + 5.0f * k * k * k;
        /// <summary>Serpentea: más cuanto más arriba. Igual que en el shader (mismo reloj: _Time.y).</summary>
        private static float Sway(float k) { float t = Time.timeSinceLevelLoad; return Mathf.Sin(t * 0.9f + k * 4.2f) * (0.25f + 1.5f * k) + Mathf.Sin(t * 2.1f + k * 9f) * 0.22f * k; }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: TornadoFx.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            var tm = NetworkTurnManager.Instance;
            if (tm == null || ribbonMesh == null) return;
            if (terrain == null) terrain = FindFirstObjectByType<DestructibleTerrain>();
            if (terrain == null) return;
            float dt = Time.deltaTime, target = tm.TornadoX.Value;
            x = Mathf.Abs(x - target) > 6f ? target : Mathf.Lerp(x, target, 1f - Mathf.Exp(-4f * dt));
            var sea = WaterDeathZone.Current;
            float y0 = sea != null ? sea.SurfaceY - 0.6f : terrain.transform.position.y - 1f;
            float height = terrain.transform.position.y + terrain.WorldSize.y + 8f - y0;
            float appear = Mathf.Clamp01((Time.time - born) / 1.5f);
            PickDust();
            Bolt(y0, height, dt);
            var amb = Color.Lerp(GameLights.Level >= 2 ? Color.white : GameLights.Ambient, Color.white, 0.3f);   // de noche también se tiene que ver venir

            if (funnel != null)
            {
                funnel.transform.position = new Vector3(x, y0 + height * 0.5f, 0f);
                funnel.transform.localScale = new Vector3(30f, height, 1f);
                funnelMat.SetVector("_Shape", new Vector4(x, y0, height, appear));
                funnelMat.SetVector("_Amb", new Vector4(amb.r, amb.g, amb.b, 1f));
                funnelMat.SetVector("_Flash", new Vector4(boltK, bolt, 0f, 0f));
                funnelMat.SetColor("_Light", dust);
                funnelMat.SetColor("_Dark", new Color(dust.r * 0.34f, dust.g * 0.33f, dust.b * 0.36f, 1f));
            }

            for (int i = 0; i < Debris; i++)
            {
                h[i] += dt * (0.05f + 0.05f * rr[i]); if (h[i] > 0.92f) { h[i] = 0f; ph[i] = Random.value * 6.28f; }
                ph[i] += dt * sp[i];
                float s = Mathf.Sin(ph[i]), w = HalfWidth(h[i]) * rr[i];
                var t = bits[i].transform;
                t.position = new Vector3(x + Sway(h[i]) + Mathf.Cos(ph[i]) * w, y0 + h[i] * height + s * 0.25f, 0f);
                t.rotation = Quaternion.Euler(0f, 0f, i == 0 ? Mathf.Sin(ph[i] * 0.7f) * 50f : ph[i] * 140f);
                t.localScale = Vector3.one * ((i == 0 ? 1.7f : 0.7f + h[i] * 1.0f) * (1f + 0.25f * s));
                float shade = 0.72f + 0.28f * s;
                bits[i].color = new Color(shade, shade, shade, appear * Mathf.Clamp01(h[i] * 14f) * Mathf.Clamp01((0.92f - h[i]) * 9f));
                bits[i].sortingOrder = s > 0f ? -7 : -10;   // gira alrededor del embudo, siempre al fondo
            }

            // Polvareda del pie: ruedan hacia fuera y suben
            for (int i = 0; i < Puffs; i++)
            {
                pl[i] += dt * 0.55f * pr[i]; if (pl[i] > 1f) { pl[i] = 0f; pa[i] = Random.value * 6.28f; }
                pa[i] += dt * 2.4f;
                float l = pl[i], reach = (1.2f + 4.2f * l) * pr[i], s = Mathf.Sin(pa[i]);
                puff[i].transform.position = new Vector3(x + Mathf.Cos(pa[i]) * reach, y0 + 0.5f + l * 2.6f * pr[i] + s * 0.3f, 0f);
                puff[i].transform.localScale = Vector3.one * (1.2f + 2.6f * l);
                float g = 0.75f + 0.25f * s;
                puff[i].color = new Color(dust.r * g, dust.g * g, dust.b * g, 0.34f * Mathf.Sin(l * Mathf.PI) * appear);
            }

            // Ráfagas por DELANTE, en toda la altura: así se ve que en los hoyos y en las cuevas también tira
            for (int i = 0; i < Gusts; i++)
            {
                gp[i] += dt * gs[i];
                float k = gy[i], c = Mathf.Cos(gp[i]), s = Mathf.Sin(gp[i]);
                float reach = NetworkTurnManager.TornadoReach;
                gust[i].transform.position = new Vector3(x + c * reach, y0 + 1f + k * (height - 8f) + s * 0.3f, 0f);
                gust[i].transform.localScale = new Vector3(2.8f, 0.16f + 0.1f * k, 1f);
                gust[i].color = new Color(Mathf.Lerp(dust.r, 1f, 0.45f), Mathf.Lerp(dust.g, 1f, 0.45f), Mathf.Lerp(dust.b, 1f, 0.45f), s > 0f ? 0.2f * s * appear : 0f);
            }
            DrawRibbons(y0, height, appear, amb);

            for (int i = 0; i < 3; i++) Distortion.Heat(new Vector2(x + Sway(0.15f * i), y0 + height * (0.12f + 0.17f * i)), 2.6f + i, 0.75f * appear);
            Scrape();

            // Lo que solo existe en cada PC (trozos, gas, gotas) también se lo lleva
            if (Time.time >= nextBlow)
            {
                nextBlow = Time.time + 0.15f;
                for (float y = y0 + 1f; y < y0 + height - 8f; y += 2.5f) WaterSystem.SuckPools(new Vector2(x, y), 1.4f, 5);
                for (float y = y0 + 2f; y < y0 + height - 8f; y += 5f)
                {
                    var o = new Vector2(x, y);
                    BodyParts.Blow(o, Vector2.up, 6f, 1.6f);
                    GasSystem.Blow(o, Vector2.up, 6f, 1f);
                    WaterSystem.Blow(o, Vector2.up, 6f, 1.2f);
                }
            }
            var cam = Camera.main;
            if (cam == null) return;
            float near = Mathf.Clamp01(1.3f - Mathf.Abs(cam.transform.position.x - x) / 22f);
            if (Time.time >= nextWhoosh)
            {
                nextWhoosh = Time.time + 1.3f;
                if (near > 0.05f) Sfx.PlayPitched(Sfx.Id.Whoosh, 0.6f * near, Random.Range(0.55f, 0.75f));
                if (near > 0.75f && CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.05f * near, 0.9f);
            }
        }

        /// <summary>El polvo es del color del suelo por el que pasa.</summary>
        private void PickDust()
        {
            if (Time.time < nextTint) return;
            nextTint = Time.time + 0.4f;
            if (Ground(x, out var at) && DestructibleTerrain.TrySampleColorAround(at + Vector2.down * 0.5f, 0.2f, out var c))
            {
                Color.RGBToHSV(c, out float hue, out float sat, out float val);
                var goal = Color.HSVToRGB(hue, sat * 0.5f, Mathf.Clamp(val * 1.25f, 0.58f, 0.9f));
                dust = Color.Lerp(dust, goal, 0.25f);
            }
        }

        /// <summary>Relámpago por dentro del embudo: lo enciende un instante y alumbra alrededor.</summary>
        private void Bolt(float y0, float height, float dt)
        {
            bolt = Mathf.MoveTowards(bolt, 0f, dt * 5f);
            if (Time.time < nextBolt) return;
            nextBolt = Time.time + (Random.value < 0.35f ? 0.12f : Random.Range(1.8f, 5f));   // a veces, doble
            bolt = Random.Range(0.8f, 1.3f);
            boltK = Random.Range(0.35f, 0.85f);
            GameLights.Flash(new Vector2(x, y0 + boltK * height), 11f, 0.25f, new Color(0.7f, 0.82f, 1f), 1.2f);
        }

        /// <summary>Primera tierra bajando desde el cielo en esa columna.</summary>
        private bool Ground(float gx, out Vector2 at)
        {
            float y = terrain.transform.position.y + terrain.WorldSize.y;
            for (; y > terrain.transform.position.y; y -= 0.25f)
                if (DestructibleTerrain.IsSolidAtWorld(new Vector2(gx, y))) { at = new Vector2(gx, y); return true; }
            at = default;
            return false;
        }

        /// <summary>Arranca polvo y piedrecitas del suelo por donde pasa.</summary>
        private void Scrape()
        {
            if (Time.time < nextScrape) return;
            nextScrape = Time.time + 0.07f;
            float gx = x + Random.Range(-NetworkTurnManager.TornadoReach, NetworkTurnManager.TornadoReach);
            if (!Ground(gx, out var at)) return;
            at.y += 0.3f;
            Fx.Whirl(at, x, dust);
        }

        private void DrawRibbons(float y0, float height, float appear, Color amb)
        {
            int i = 0;
            var tint = new Color(Mathf.Lerp(dust.r, 1f, 0.5f) * amb.r, Mathf.Lerp(dust.g, 1f, 0.5f) * amb.g, Mathf.Lerp(dust.b, 1f, 0.5f) * amb.b);
            for (int r = 0; r < Ribbons; r++)
            {
                float k0 = Mathf.Repeat(r / (float)Ribbons + Time.time * 0.11f, 1f) * 0.8f, start = r * 2.4f + Time.time * (3.2f + 0.3f * r);
                for (int s = 0; s <= RibbonSteps; s++, i += 2)
                {
                    float f = s / (float)RibbonSteps, k = k0 + f * 0.10f, a = start + f * 5.2f;
                    var p = new Vector3(x + Sway(k) + Mathf.Cos(a) * HalfWidth(k) * 1.12f, y0 + k * height + Mathf.Sin(a) * 0.22f, 0f);
                    float front = Mathf.Clamp01(Mathf.Sin(a) * 1.6f + 0.25f), w = 0.05f + 0.05f * Mathf.Sin(f * Mathf.PI);
                    rv[i] = p + Vector3.down * w; rv[i + 1] = p + Vector3.up * w;
                    rc[i] = rc[i + 1] = new Color(tint.r, tint.g, tint.b, 0.5f * front * Mathf.Sin(f * Mathf.PI) * Mathf.Clamp01(k * 10f) * appear);
                }
            }
            ribbonMesh.vertices = rv;
            ribbonMesh.colors = rc;
            ribbonMesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (ribbonMesh != null) Destroy(ribbonMesh);
            if (ribbonMat != null) Destroy(ribbonMat);
            if (funnelMat != null) Destroy(funnelMat);
        }
    }
}
