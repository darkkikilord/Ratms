using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.23 — OLEAJE. La ola se calcula igual aquí y en el shader (Luz/Agua): por eso lo que flota sube y baja
    ///  con ella y las que llegan a la tierra ROMPEN. Es solo dibujo: la línea que ahoga sigue siendo recta (SurfaceY).
    /// </summary>
    public partial class WaterDeathZone
    {
        /// <summary>Pruebas: olas rotas contra la tierra.</summary>
        public static int Breakers;
        private float waveT, nextShores, nextRoar;
        private Mesh swell; private GameObject swellGo; private Vector3[] sv; private Color[] sc; private Material swellMat;
        private struct Shore { public float x, away, next; }
        private readonly List<Shore> shores = new();
        private const int Cols = 520;

        private static float Crest(float x, float t) { float s = Mathf.Sin(x * 0.55f + t * 0.9f) * 0.5f + 0.5f; return s * s * s; }
        private static float Lift(float x, float t, float storm) =>
            (Crest(x, t) - 0.31f) * (0.26f + 0.42f * storm) + Mathf.Sin(x * 1.7f - t * 1.5f) * (0.045f + 0.05f * storm) + Mathf.Sin(x * 4.3f + t * 2.7f) * 0.014f;
        /// <summary>A qué altura está el agua ahí, con su ola.</summary>
        public float WaveAt(float x) => SurfaceY + Lift(x, waveT, Storm.Level);
        public float SlopeAt(float x) => (WaveAt(x + 0.2f) - WaveAt(x - 0.2f)) / 0.4f;

        private void WavesTick()
        {
            float storm = Storm.Level, dt = Mathf.Min(Time.deltaTime, 0.05f); waveT += dt * (1f + 0.7f * storm);
            if (waterVisual != null) waterVisual.transform.position += Vector3.down * (0.25f + 0.3f * storm);   // que no asome la capa plana en el valle de la ola
            if (waterDeepVisual != null) waterDeepVisual.transform.position += Vector3.down * (0.25f + 0.3f * storm);
            if (foamVisual != null && foamVisual.activeSelf) foamVisual.SetActive(false);
            frontMat.SetFloat("_WaveT", waveT); frontMat.SetFloat("_Storm", storm);
            var land = DestructibleTerrain.First;
            if (land != null && land.MapTexture != null)
            {
                frontMat.SetTexture("_Terrain", land.MapTexture); var o = land.transform.position; var s = land.WorldSize;
                frontMat.SetVector("_Map", new Vector4(o.x, o.y, s.x, s.y));
            }
            var cam = Camera.main; if (cam == null) return;
            float half = cam.orthographicSize * cam.aspect + 1f, cx = cam.transform.position.x; bool seen = SurfaceY + 1.2f > cam.transform.position.y - cam.orthographicSize;
            if (swellGo != null && swellGo.activeSelf != seen) swellGo.SetActive(seen);
            if (!seen) return;
            Swell(cx, half, storm); Break(cx, half, storm);
        }

        // ---------------------------------------------------------------- las olas de detrás
        private void Swell(float cx, float half, float storm)
        {
            if (swell == null)
            {
                swellGo = new GameObject("Oleaje"); swellGo.transform.SetParent(transform, false); swellGo.transform.position = Vector3.zero;
                swell = new Mesh { name = "Oleaje" }; swell.MarkDynamic(); int quads = Cols * 4; sv = new Vector3[quads * 4]; sc = new Color[quads * 4]; var tri = new int[quads * 6];
                for (int q = 0; q < quads; q++) { int a = q * 4, t = q * 6; tri[t] = a; tri[t + 1] = a + 1; tri[t + 2] = a + 2; tri[t + 3] = a + 2; tri[t + 4] = a + 1; tri[t + 5] = a + 3; }
                swell.vertices = sv; swell.triangles = tri; swell.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
                swellGo.AddComponent<MeshFilter>().sharedMesh = swell; var mr = swellGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = swellMat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave }; mr.sortingOrder = -4;
            }
            var amb = GameLights.Level >= 2 ? Color.white : GameLights.Ambient; amb.r = Mathf.Sqrt(amb.r); amb.g = Mathf.Sqrt(amb.g); amb.b = Mathf.Sqrt(amb.b);
            Color far = Color.Lerp(waterColor, foamAccentColor, 0.32f) * amb, near = Color.Lerp(waterColor, foamAccentColor, 0.10f) * amb, foam = foamColor * amb; far.a = near.a = 1f;
            float w = Mathf.Max(1f / 16f, half * 2f / Cols), x0 = Mathf.Floor((cx - half) / w) * w; int k = 0;
            for (int layer = 0; layer < 2; layer++)   // la lejana y la de en medio
            {
                float up = layer == 0 ? 0.40f + 0.22f * storm : 0.20f + 0.12f * storm, par = cx * (layer == 0 ? 0.35f : 0.18f), speed = layer == 0 ? 0.55f : 0.8f; Color body = layer == 0 ? far : near;
                for (int i = 0; i < Cols; i++)
                {
                    float x = x0 + i * w, u = (x - par) * (layer == 0 ? 1.5f : 1.2f) + layer * 7f, c = Crest(u, waveT * speed), y = SurfaceY + up + Lift(u, waveT * speed, storm) * (layer == 0 ? 0.55f : 0.8f);
                    y = Mathf.Round(y * 32f) / 32f; float line = (c > 0.6f ? 3f : c > 0.25f ? 2f : 1f) / 32f;
                    Bar(k++, x, w, y - line, SurfaceY - 0.7f - storm * 0.4f, body);
                    foam.a = layer == 0 ? 0.45f + 0.4f * c : 0.6f + 0.4f * c; Bar(k++, x, w, y, y - line, foam);
                }
            }
            swell.vertices = sv; swell.colors = sc;
        }
        private void Bar(int q, float x, float w, float top, float low, Color c)
        {
            int a = q * 4; sv[a] = new Vector3(x, low); sv[a + 1] = new Vector3(x, top); sv[a + 2] = new Vector3(x + w, low); sv[a + 3] = new Vector3(x + w, top);
            sc[a] = sc[a + 1] = sc[a + 2] = sc[a + 3] = c;
        }

        // ---------------------------------------------------------------- romper contra la tierra
        private void Break(float cx, float half, float storm)
        {
            if (Time.time >= nextShores)
            {
                nextShores = Time.time + 0.5f; var old = new List<Shore>(shores); shores.Clear(); float y = SurfaceY + 0.06f; bool was = DestructibleTerrain.IsSolidAtWorld(new Vector2(cx - half, y));
                for (float x = cx - half + 0.12f; x < cx + half && shores.Count < 24; x += 0.12f)
                {
                    bool now = DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y)); if (now == was) continue;
                    var s = new Shore { x = x, away = now ? -1f : 1f, next = Time.time + Random.value }; was = now;
                    foreach (var o in old) if (o.away == s.away && Mathf.Abs(o.x - s.x) < 0.3f) { s.next = o.next; break; }
                    shores.Add(s);
                }
            }
            for (int i = 0; i < shores.Count; i++)
            {
                var s = shores[i]; if (Time.time < s.next || Crest(s.x + s.away * 0.25f, waveT) < 0.72f) continue;
                s.next = Time.time + Random.Range(1.6f, 2.6f) / (1f + storm); shores[i] = s; Breakers++;
                Fx.Breaker(new Vector2(s.x + s.away * 0.08f, WaveAt(s.x)), s.away, Mathf.Clamp01(0.22f + 0.78f * storm + Random.Range(-0.08f, 0.12f)));
                if (storm > 0.4f && Time.time > nextRoar) { nextRoar = Time.time + 1.3f; Sfx.Play(Sfx.Id.Splash, 0.22f, 0.3f); }
            }
        }
        /// <summary>Empieza el temporal: rompen todas a la vez.</summary>
        public void Slam() { for (int i = 0; i < shores.Count; i++) { var s = shores[i]; Fx.Breaker(new Vector2(s.x, WaveAt(s.x)), s.away, 1f); } }
        private void WavesGone() { if (swell != null) Destroy(swell); if (swellMat != null) Destroy(swellMat); }
    }
}
