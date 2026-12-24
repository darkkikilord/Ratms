using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  1.0 — LA NIEVE CUAJA. Con nieve o helada sube poco a poco donde se ve el cielo (y en el Ártico ya
    ///  está puesta). Se pisa, las explosiones y el fuego la funden y se amontona en la cabeza de quien no
    ///  se mueve. No cambia la física: las ratas se hunden un poco en ella y ya está.
    /// </summary>
    public sealed partial class LivingGround
    {
        private const int SnowStep = 2;
        private const float SnowMax = 9f, SnowPerSecond = 0.055f;   // píxeles: cuaja del todo en unos 2 min y medio
        private short[] snowTop; private float[] snow, snowShown;
        private GameObject snowView; private Mesh snowMesh; private Vector3[] sv; private Color32[] sc;
        private float nextSnow;
        private readonly Dictionary<Transform, SpriteRenderer> caps = new();
        private static Sprite capArt;

        public static float SnowMean { get { var g = instance; if (g == null || g.snow == null) return 0f; float s = 0f; int n = 0; for (int i = 0; i < g.snow.Length; i++) if (g.snowTop[i] > 0) { s += g.snow[i]; n++; } return n > 0 ? s / n : 0f; } }
        public static float SnowAt(float worldX) { var g = instance; if (g == null || g.snow == null) return 0f; int i = Mathf.RoundToInt((worldX - g.ox) * g.ppu) / SnowStep; return i < 0 || i >= g.snow.Length ? 0f : g.snow[i]; }
        public static int SnowCaps => instance != null ? instance.caps.Count : 0;
        /// <summary>SOLO PRUEBAS: cuaja más deprisa.</summary>
        public static float TestSnowSpeed = 1f;

        private static bool Snowing => WeatherFx.Current == Weather.Nieve || WeatherFx.Current == Weather.Helada;
        // En interiores "nieva" harina, confeti o billetes: ahí no cuaja
        private bool SnowBiome => Outdoors(biome);

        private void BuildSnow()
        {
            if (!SnowBiome) return;
            int n = wPx / SnowStep; snowTop = new short[n]; snow = new float[n]; snowShown = new float[n];
            for (int i = 0; i < n; i++) { snowTop[i] = TopOf(i * SnowStep); snow[i] = biome == BiomeType.Arctic ? 3.5f + 2.5f * Mathf.PerlinNoise(i * 0.06f, 2f) : 0f; }
            sv = new Vector3[n * 4]; sc = new Color32[n * 4]; var tri = new int[(n - 1) * 12];
            Color32 hi = new(252, 254, 255, 255), mid = new(226, 236, 250, 255), low = new(164, 188, 222, 255);
            for (int i = 0; i < n; i++)
            {
                int k = i * 4; sc[k] = low; sc[k + 1] = mid; sc[k + 2] = mid; sc[k + 3] = hi;   // sombra azulada abajo, filo blanco arriba
                if (i == n - 1) continue;
                int q = i * 12;
                for (int j = 0; j < 2; j++) { int a = k + j * 2, b = a + 1, c = a + 4, d = a + 5, z = q + j * 6; tri[z] = a; tri[z + 1] = b; tri[z + 2] = d; tri[z + 3] = a; tri[z + 4] = d; tri[z + 5] = c; }
            }
            (snowView, snowMesh) = MeshView("Nieve cuajada", 4);
            snowMesh.vertices = sv; snowMesh.colors32 = sc; snowMesh.triangles = tri; snowMesh.bounds = AllMap();
            nextSnow = 0f; snowView.SetActive(false);
        }

        private void ClearSnow()
        {
            if (snowView != null) Destroy(snowView); if (snowMesh != null) Destroy(snowMesh);
            snowView = null; snowMesh = null; snow = null; snowTop = null;
            foreach (var c in caps.Values) if (c != null) Destroy(c.gameObject);
            caps.Clear();
        }

        private short TopOf(int x) { for (int y = hPx - 2; y > 2; y--) if (land.SolidPx(x, y)) return (short)(y + 1); return 0; }

        private const int SnowParts = 8;
        private bool snowStale;   // sin nieve no se mira dónde está el suelo: se mirará cuando nieve
        /// <summary>Vuelve a mirar dónde está el suelo, por octavos. true = ya está todo.</summary>
        private bool SnowShape(int part)
        {
            if (snow == null) return true;
            if (part == 0 && !Snowing && !snowView.activeSelf) { snowStale = true; return true; }
            int a = snow.Length * part / SnowParts, b = snow.Length * (part + 1) / SnowParts;
            for (int i = a; i < b; i++)
            {
                short top = TopOf(i * SnowStep);
                if (Mathf.Abs(top - snowTop[i]) > 3) snow[i] = 0f;   // tierra recién abierta o recién caída: limpia
                snowTop[i] = top;
            }
            if (part < SnowParts - 1) return false;
            snowStale = false; nextSnow = Mathf.Min(nextSnow, Time.time); return true;
        }

        private void MeltAt(Vector2 at, float radius, float how)
        {
            if (snow == null) return;
            int a = Mathf.Max(0, (int)((at.x - radius - ox) * ppu) / SnowStep), b = Mathf.Min(snow.Length - 1, (int)((at.x + radius - ox) * ppu) / SnowStep);
            for (int i = a; i <= b; i++)
            {
                float d = Vector2.Distance(World(i * SnowStep, snowTop[i]), at) / radius;
                if (d < 1f) snow[i] *= 1f - how * Mathf.Clamp01((1f - d) * 2.2f);
            }
        }
        private void MeltByFire() { if (snow != null) foreach (var f in flames) MeltAt(f, 0.7f, 0.35f); }

        /// <summary>Una pisada: hunde la nieve bajo ese pie.</summary>
        private void TreadSnow(int px, float feetY)
        {
            if (snow == null) return;
            int c = px / SnowStep;
            for (int i = c - 2; i <= c + 1; i++) if (i >= 0 && i < snow.Length && Mathf.Abs(snowTop[i] - feetY) < 8f) snow[i] = Mathf.Min(snow[i], snow[i] * 0.45f + 0.3f);
        }

        private void SnowTick()
        {
            if (snow == null || Time.time < nextSnow) return;
            if (snowStale && Snowing) { snowStale = false; shapeDirty = true; }
            float dt = Mathf.Min(0.5f, nextSnow <= 0f ? 0.1f : Time.time - nextSnow + 0.1f); nextSnow = Time.time + 0.1f;
            bool falling = Snowing, any = false; int n = snow.Length;
            float max = biome == BiomeType.Arctic ? SnowMax + 2f : SnowMax, thaw = biome == BiomeType.Arctic ? 0f : WeatherFx.Current == Weather.Calor ? 0.12f : 0.02f;
            for (int i = 0; i < n; i++)
            {
                if (snowTop[i] <= 0) { snow[i] = 0f; continue; }
                if (falling)
                {
                    // Se amontona en los hoyos y en lo llano; en las paredes no se aguanta
                    int l = Mathf.Max(0, i - 4), r = Mathf.Min(n - 1, i + 4); float slope = Mathf.Abs(snowTop[r] - snowTop[l]) / 16f;
                    float top = max * Mathf.Clamp01(1.25f - slope * 0.8f) * (0.72f + 0.5f * Mathf.PerlinNoise(i * 0.05f, 7f));
                    snow[i] = snow[i] < top ? Mathf.Min(top, snow[i] + SnowPerSecond * TestSnowSpeed * dt) : snow[i];
                }
                else if (thaw > 0f) snow[i] = Mathf.Max(0f, snow[i] - thaw * dt);
                if (snow[i] > 0.25f) any = true;
            }
            Caps(falling, dt);
            if (snowView.activeSelf != any) snowView.SetActive(any);
            if (!any) return;
            for (int i = 0; i < n; i++)
            {
                int l = Mathf.Max(0, i - 1), r = Mathf.Min(n - 1, i + 1);
                // En un escalón cada lado se queda con su altura (si no, la nieve taparía la pared)
                float h = snow[i];
                h = (h * 2f + (Mathf.Abs(snowTop[l] - snowTop[i]) < 5 ? snow[l] : 0f) + (Mathf.Abs(snowTop[r] - snowTop[i]) < 5 ? snow[r] : 0f)) * 0.25f;
                if (h < 0.3f) h = 0f;
                snowShown[i] = h;
                float x = ox + i * SnowStep / ppu, y = oy + snowTop[i] / ppu, u = 1f / ppu; int k = i * 4;
                float bite = h > 0f ? Mathf.Min(2f, h * 0.5f) : 0f;   // muerde un poco la tierra: sin rendija
                sv[k] = new Vector3(x, y - bite * u); sv[k + 1] = sv[k + 2] = new Vector3(x, y + Mathf.Max(0f, h - 1.6f) * u); sv[k + 3] = new Vector3(x, y + h * u);
            }
            // Los escalones: se aplastan los tramos que cruzarían una pared
            for (int i = 0; i < n - 1; i++) if (Mathf.Abs(snowTop[i] - snowTop[i + 1]) > 7) { int k = (snowTop[i] > snowTop[i + 1] ? i + 1 : i) * 4; var f = sv[k]; sv[k + 1] = sv[k + 2] = sv[k + 3] = f; }
            snowMesh.SetVertices(sv);
        }

        // ---------- El montoncito en la cabeza ----------
        private readonly Dictionary<Transform, (Vector3 at, float still)> sitting = new();
        private static readonly List<Transform> gone = new();
        private void Caps(bool falling, float dt)
        {
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || !m.IsSpawned) continue;
                var h = m.GetComponent<NetworkHealth>(); var t = m.transform;
                sitting.TryGetValue(t, out var s);
                bool moved = (t.position - s.at).sqrMagnitude > 0.01f || h == null || h.IsDead.Value;
                float still = moved ? 0f : falling && !DestructibleTerrain.IsRoofedAtWorld(h.BodyCenter, 0.2f) ? Mathf.Min(1f, s.still + dt * 0.02f * TestSnowSpeed) : Mathf.Max(0f, s.still - dt * 0.05f);
                if (moved && s.still > 0.35f) for (int i = 0; i < 7; i++) WindFx.Flake((Vector2)t.position + Vector2.up * 0.4f + Random.insideUnitCircle * 0.2f);   // se la sacude
                sitting[t] = (t.position, still);
                caps.TryGetValue(t, out var cap);
                if (still <= 0.12f) { if (cap != null) Destroy(cap.gameObject); caps.Remove(t); continue; }
                var col = m.GetComponent<Collider2D>(); if (col == null) continue;
                if (cap == null)
                {
                    cap = new GameObject("Nieve en la cabeza").AddComponent<SpriteRenderer>(); cap.sprite = capArt ??= Cap(); cap.sharedMaterial = GameLights.Lit;
                    cap.sortingOrder = 60; caps[t] = cap;
                }
                float k = Mathf.Clamp01((still - 0.12f) / 0.6f);
                cap.transform.position = new Vector3(col.bounds.center.x + (m.FacingRight ? 0.06f : -0.06f), col.bounds.max.y - 0.05f, 0f);
                cap.transform.localScale = new Vector3(0.7f + 0.3f * k, 0.35f + 0.65f * k, 1f);
            }
            gone.Clear();
            foreach (var kv in sitting) if (kv.Key == null) gone.Add(kv.Key);
            foreach (var g in gone) { sitting.Remove(g); if (caps.TryGetValue(g, out var c)) { if (c != null) Destroy(c.gameObject); caps.Remove(g); } }
        }

        private static Sprite Cap()
        {
            const int W = 14, H = 7; var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave }; var p = new Color32[W * H];
            for (int x = 0; x < W; x++)
            {
                float d = (x - 6.5f) / 7f; int h = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f, 1f - d * d)) * 6f + (x % 5 == 2 ? 0.6f : 0f));
                for (int y = 0; y < h && y < H; y++) p[y * W + x] = y == 0 ? new Color32(170, 192, 226, 255) : y >= h - 2 ? new Color32(255, 255, 255, 255) : new Color32(228, 238, 252, 255);
            }
            t.SetPixels32(p); t.Apply(false, true);
            return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 32f, 0, SpriteMeshType.FullRect);
        }
    }
}
