using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — CLIMAS NUEVOS (lo que se VE; lo que hacen en el juego está en
    ///  <c>NetworkTurnManager.Weather050.cs</c> y en <see cref="WeatherRules"/>):
    ///   · Lluvia ácida: lluvia verde y cielo amarillento.
    ///   · Ola de calor: cielo anaranjado y aire que tiembla.
    ///   · Helada: nieve suave y el mar congelado (hielo de verdad en el terreno).
    ///   · Granizo: piedras de hielo cayendo.
    ///   · Tornado: un remolino de polvo y escombros que cruza el mapa.
    ///   · Noche cerrada: todo a oscuras salvo lo que alumbra (ver <see cref="NightOverlay"/>).
    /// </summary>
    public static class Weather050
    {
        private static GameObject night, tornado, heat, ice;

        /// <summary>Lo llama <see cref="WeatherFx"/> al cambiar el clima.</summary>
        public static void Rebuild(Weather w)
        {
            Toggle(ref night, w == Weather.Noche, "Noche", typeof(NightOverlay));
            Toggle(ref tornado, w == Weather.Tornado, "Tornado", typeof(TornadoFx));
            Toggle(ref heat, w == Weather.Calor, "Calima", typeof(HeatHaze));
            Toggle(ref ice, w == Weather.Helada, "MarHelado", typeof(IceSheets));
        }

        private static void Toggle(ref GameObject go, bool on, string name, System.Type comp)
        {
            if (on && go == null) { go = new GameObject(name); go.AddComponent(comp); }
            else if (!on && go != null) { Object.Destroy(go); go = null; }
        }

        /// <summary>Velo de color del cielo de cada clima nuevo.</summary>
        public static bool Tint(Weather w, out Color c)
        {
            c = w switch
            {
                Weather.Acido => new Color(0.55f, 0.75f, 0.05f, 0.13f),
                Weather.Calor => new Color(1f, 0.55f, 0.1f, 0.13f),
                Weather.Helada => new Color(0.75f, 0.9f, 1f, 0.12f),
                Weather.Granizo => new Color(0.2f, 0.24f, 0.3f, 0.2f),
                Weather.Tornado => new Color(0.35f, 0.3f, 0.22f, 0.2f),
                _ => Color.clear,
            };
            return c.a > 0f;
        }

        /// <summary>Punto blandito (para polvo, luces...).</summary>
        public static Sprite SoftDot()
        {
            if (soft != null) return soft;
            const int S = 16;
            var t = new Texture2D(S, S) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f - S * 0.5f) / (S * 0.5f), dy = (y + 0.5f - S * 0.5f) / (S * 0.5f);
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            t.Apply();
            soft = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 16f);
            return soft;
        }
        private static Sprite soft;

        /// <summary>Suelo bajo un punto (para el tornado): primer píxel sólido bajando desde arriba del mapa.</summary>
        public static float GroundBelow(float x, DestructibleTerrain t)
        {
            if (t == null) return 0f;
            float top = t.transform.position.y + t.WorldSize.y;
            for (float y = top; y > t.transform.position.y; y -= 0.25f)
                if (DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y))) return y;
            var sea = WaterDeathZone.Current;
            return sea != null ? sea.SurfaceY : t.transform.position.y;
        }
    }

    // =====================================================================
    //  NOCHE CERRADA
    // =====================================================================
    /// <summary>
    ///  Capa de oscuridad por encima del mundo (IMGUI, por detrás de los menús)
    ///  con "agujeros" de luz: cada rata (poquita, para no perderla), la del
    ///  turno algo más, las LÁMPARAS del casco de minero (mucha), el fuego, los
    ///  proyectiles en vuelo y los fogonazos de las explosiones. Se calcula en
    ///  una textura pequeña y se estira (queda difuminado, como debe).
    /// </summary>
    public class NightOverlay : MonoBehaviour
    {
        private struct Light { public Vector2 p; public float r, k; }
        private struct FlashL { public Vector2 p; public float r, until, dur; }

        private static readonly List<FlashL> flashes = new();
        private readonly List<Light> lights = new();
        private readonly List<Vector2> flames = new();
        private Texture2D tex;
        private Color32[] px;
        private float[] acc;
        private int W, H;
        private float nextScan;
        private readonly List<Transform> projectiles = new();

        /// <summary>Fogonazo de luz (explosión, rayo...). Se puede llamar aunque no sea de noche.</summary>
        public static void Flash(Vector2 at, float radius, float seconds)
        {
            if (WeatherFx.Current != Weather.Noche) return;
            flashes.Add(new FlashL { p = at, r = radius, until = Time.time + seconds, dur = seconds });
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (tex == null || W != 128)
            {
                W = 128; H = Mathf.Max(32, Mathf.RoundToInt(128f / Mathf.Max(0.5f, cam.aspect)));
                tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                px = new Color32[W * H];
                acc = new float[W * H];
            }
            CollectLights();

            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            Vector2 c = cam.transform.position;
            Vector2 min = c - new Vector2(hw, hh);
            float sx = W / (hw * 2f), sy = H / (hh * 2f);
            System.Array.Clear(acc, 0, acc.Length);
            foreach (var l in lights)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((l.p.x - l.r - min.x) * sx)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt((l.p.x + l.r - min.x) * sx));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((l.p.y - l.r - min.y) * sy)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt((l.p.y + l.r - min.y) * sy));
                if (x0 > x1 || y0 > y1) continue;
                float inv = 1f / l.r;
                for (int y = y0; y <= y1; y++)
                {
                    float wy = min.y + (y + 0.5f) / sy - l.p.y;
                    for (int x = x0; x <= x1; x++)
                    {
                        float wx = min.x + (x + 0.5f) / sx - l.p.x;
                        float d = Mathf.Sqrt(wx * wx + wy * wy) * inv;
                        if (d >= 1f) continue;
                        float f = 1f - d;
                        acc[y * W + x] += f * f * (3f - 2f * f) * l.k;
                    }
                }
            }
            // IMGUI dibuja con la Y hacia abajo: volteamos al copiar.
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float a = 0.9f * (1f - Mathf.Clamp01(acc[y * W + x]));
                    px[(H - 1 - y) * W + x] = new Color32(4, 6, 18, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false);
        }

        private void CollectLights()
        {
            lights.Clear();
            var tm = NetworkTurnManager.Instance;
            ulong cur = tm != null ? tm.CurrentRatId.Value : ulong.MaxValue;
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h == null || h.IsDead.Value) continue;
                Vector2 b = h.BodyCenter;
                bool turn = m.NetworkObjectId == cur;
                lights.Add(new Light { p = b, r = turn ? 3f : 1.7f, k = turn ? 1f : 0.75f });
                // Lámpara del casco de minero: alumbra mucho y hacia donde mira
                if (m.LookCode.Value != 0 && RatLook.Unpack(m.LookCode.Value).hat == RatLook.HatType.Minero)
                    lights.Add(new Light { p = b + new Vector2(m.FacingRight ? 2.2f : -2.2f, 0.3f), r = 4.8f, k = 1.2f });
            }
            FireSystem.CopyFlamePositions(flames);
            for (int i = 0; i < flames.Count; i += flames.Count > 60 ? 2 : 1) lights.Add(new Light { p = flames[i], r = 1.9f, k = 0.8f });
            if (Time.time >= nextScan)
            {
                nextScan = Time.time + 0.2f;
                projectiles.Clear();
                foreach (var g in FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None)) projectiles.Add(g.transform);
                foreach (var g in FindObjectsByType<NetworkMissile>(FindObjectsSortMode.None)) projectiles.Add(g.transform);
                foreach (var g in FindObjectsByType<NetworkGrenade>(FindObjectsSortMode.None)) projectiles.Add(g.transform);
            }
            foreach (var p in projectiles) if (p != null) lights.Add(new Light { p = p.position, r = 1.3f, k = 0.8f });
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var f = flashes[i];
                if (Time.time > f.until) { flashes.RemoveAt(i); continue; }
                float k = (f.until - Time.time) / f.dur;
                lights.Add(new Light { p = f.p, r = f.r * (0.6f + 0.4f * k), k = 1.6f * k });
            }
        }

        private void OnGUI()
        {
            if (tex == null || Event.current.type != EventType.Repaint) return;
            GUI.depth = 55;   // por detrás de los menús, el HUD y el arsenal
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tex, ScaleMode.StretchToFill, true);
        }
    }

    // =====================================================================
    //  TORNADO (dibujo; el empuje lo hace el servidor)
    // =====================================================================
    public class TornadoFx : MonoBehaviour
    {
        private const int N = 90;
        private readonly SpriteRenderer[] dust = new SpriteRenderer[N];
        private readonly float[] h = new float[N], ph = new float[N], sp = new float[N];
        private float x, baseY, nextBase, nextBlow, nextWhoosh;
        private DestructibleTerrain terrain;

        private void Start()
        {
            for (int i = 0; i < N; i++)
            {
                var go = new GameObject("polvo");
                go.transform.SetParent(transform, false);
                dust[i] = go.AddComponent<SpriteRenderer>();
                bool debris = i % 7 == 0;
                dust[i].sprite = debris ? null : Weather050.SoftDot();
                if (debris)
                {
                    var t = new Texture2D(2, 2) { filterMode = FilterMode.Point };
                    var c = new Color(0.35f, 0.25f, 0.15f, 1f);
                    t.SetPixels(new[] { c, c, c, c }); t.Apply();
                    dust[i].sprite = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 32f);
                }
                h[i] = Random.value; ph[i] = Random.value * Mathf.PI * 2f; sp[i] = Random.Range(3.5f, 6f);
            }
        }

        private void Update()
        {
            var tm = NetworkTurnManager.Instance;
            if (tm == null) return;
            if (terrain == null) terrain = FindFirstObjectByType<DestructibleTerrain>();
            float target = tm.TornadoX.Value;
            x = Mathf.Abs(x - target) > 6f ? target : Mathf.Lerp(x, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
            if (Time.time >= nextBase) { nextBase = Time.time + 0.25f; baseY = Weather050.GroundBelow(x, terrain); }
            const float height = 10f;
            for (int i = 0; i < N; i++)
            {
                h[i] += Time.deltaTime * 0.12f;
                if (h[i] > 1f) h[i] -= 1f;
                ph[i] += Time.deltaTime * sp[i];
                float r = 0.35f + h[i] * h[i] * 2.6f;
                float s = Mathf.Sin(ph[i]);
                var p = new Vector3(x + Mathf.Cos(ph[i]) * r + Mathf.Sin(Time.time * 1.3f + h[i] * 4f) * 0.4f * h[i], baseY + h[i] * height, 0f);
                var t = dust[i].transform;
                t.position = p;
                bool debris = i % 7 == 0;
                t.localScale = Vector3.one * (debris ? 1.2f : 0.6f + h[i] * 1.4f);
                float a = debris ? 1f : 0.33f * (1f - h[i] * 0.4f);
                float shade = 0.5f + 0.25f * s;
                dust[i].color = debris ? Color.white : new Color(0.55f * shade + 0.25f, 0.48f * shade + 0.2f, 0.38f * shade + 0.15f, a);
                dust[i].sortingOrder = s > 0f ? 65 : 30;   // delante o detrás de las ratas, según el giro
            }
            // Lo que solo existe en cada PC (trozos, gas, gotas) también se lo lleva
            if (Time.time >= nextBlow)
            {
                nextBlow = Time.time + 0.15f;
                Vector2 o = new Vector2(x, baseY - 0.3f);
                BodyParts.Blow(o, Vector2.up, 6f, 1.6f);
                GasSystem.Blow(o, Vector2.up, 8f, 1f);
                WaterSystem.Blow(o, Vector2.up, 8f, 1.2f);
            }
            var cam = Camera.main;
            if (cam != null && Time.time >= nextWhoosh)
            {
                nextWhoosh = Time.time + 1.3f;
                float vol = Mathf.Clamp01(1.3f - Mathf.Abs(cam.transform.position.x - x) / 20f);
                if (vol > 0.05f) Sfx.Play(Sfx.Id.Whoosh, 0.5f * vol, 0.15f);
            }
        }
    }

    // =====================================================================
    //  OLA DE CALOR: el aire tiembla (rayitas transparentes que suben)
    // =====================================================================
    public class HeatHaze : MonoBehaviour
    {
        private const int N = 40;
        private readonly SpriteRenderer[] wisp = new SpriteRenderer[N];
        private readonly Vector2[] off = new Vector2[N];

        private void Start()
        {
            for (int i = 0; i < N; i++)
            {
                var go = new GameObject("calima");
                go.transform.SetParent(transform, false);
                wisp[i] = go.AddComponent<SpriteRenderer>();
                wisp[i].sprite = Weather050.SoftDot();
                wisp[i].sortingOrder = 61;
                off[i] = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
            }
        }

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null) return;
            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            Vector2 c = cam.transform.position;
            for (int i = 0; i < N; i++)
            {
                off[i].y += Time.deltaTime * 0.08f;
                if (off[i].y > 1f) { off[i].y = -1f; off[i].x = Random.Range(-1f, 1f); }
                var p = c + new Vector2(off[i].x * hw + Mathf.Sin(Time.time * 2f + i) * 0.4f, off[i].y * hh);
                var t = wisp[i].transform;
                t.position = new Vector3(p.x, p.y, 0f);
                t.localScale = new Vector3(0.6f, 3.2f, 1f) * Mathf.Max(0.7f, hh / 7f);
                wisp[i].color = new Color(1f, 0.85f, 0.6f, 0.05f + 0.03f * Mathf.Sin(Time.time * 3f + i));
            }
        }
    }

    // =====================================================================
    //  AMBIENTE DEL TERRENO ESPECIAL (local): chispas de la lava y vapor de los géiseres
    // =====================================================================
    public class TerrainAmbience : MonoBehaviour
    {
        private static TerrainAmbience instance;
        private float nextEmber, nextSteam;

        public static void Ensure()
        {
            if (instance == null) instance = new GameObject("AmbienteTerreno").AddComponent<TerrainAmbience>();
        }

        private void Update()
        {
            var lava = TerrainFeatures050.LavaGlow;
            if (lava.Count > 0 && Time.time >= nextEmber)
            {
                nextEmber = Time.time + 0.12f;
                var p = lava[Random.Range(0, lava.Count)];
                Fx.Sparks(p + new Vector2(Random.Range(-0.3f, 0.3f), 0.05f), 1, new Color(1f, Random.Range(0.4f, 0.8f), 0.1f, 1f), 0.6f, 2f);
                if (WeatherFx.Current == Weather.Noche) NightOverlay.Flash(p, 2.2f, 0.25f);
            }
            var vents = TerrainFeatures050.GeyserVents;
            if (vents.Count > 0 && Time.time >= nextSteam)
            {
                nextSteam = Time.time + 0.35f;
                var v = vents[Random.Range(0, vents.Count)];
                Fx.Dust(v + Vector2.up * 0.1f, Vector2.up, 1);
            }
        }
    }

    // =====================================================================
    //  HELADA: el mar de fuera del mapa también se congela
    // =====================================================================
    /// <summary>
    ///  El mar que se ve a los lados del mapa está FUERA de la textura del
    ///  terreno, así que no puede ser hielo de píxeles. Ahí ponemos dos
    ///  planchas de hielo (sprite + colisionador) a la altura del agua: se anda
    ///  por encima resbalando. Dentro del mapa, el hielo es de píxeles
    ///  (<see cref="TerrainFeatures050"/>) y las explosiones lo rompen.
    /// </summary>
    public class IceSheets : MonoBehaviour
    {
        public static bool OutsideMap(Vector2 p)
        {
            var t = FindFirstObjectByType<DestructibleTerrain>();
            return t != null && (p.x < t.transform.position.x || p.x > t.transform.position.x + t.WorldSize.x);
        }

        private float y;

        private void Start()
        {
            var t = FindFirstObjectByType<DestructibleTerrain>();
            var sea = WaterDeathZone.Current;
            if (t == null || sea == null) { Destroy(this); return; }
            y = sea.SurfaceY;
            float x0 = t.transform.position.x, x1 = x0 + t.WorldSize.x;
            Make(x0 - 30f, x0, y);
            Make(x1, x1 + 30f, y);
        }

        private void Make(float a, float b, float top)
        {
            var go = new GameObject("PlanchaDeHielo");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3((a + b) * 0.5f, top - 0.22f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(b - a, 0.44f);
            var sr = go.AddComponent<SpriteRenderer>();
            var tex = new Texture2D(32, 14) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int yy = 0; yy < 14; yy++)
                for (int xx = 0; xx < 32; xx++)
                {
                    Color32 c = yy == 13 ? new Color32(232, 246, 255, 255) : yy == 0 ? new Color32(146, 190, 214, 255) : new Color32(196, 226, 240, 255);
                    if ((xx * 31 + yy * 17) % 29 == 0) c = new Color32(232, 246, 255, 255);
                    if (xx == 9 && yy > 2 && yy < 12) c = new Color32(110, 150, 178, 255);
                    tex.SetPixel(xx, yy, c);
                }
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 32, 14), new Vector2(0.5f, 0.5f), 32f);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(b - a, 0.44f);
            sr.sortingOrder = 6;
        }
    }
}
