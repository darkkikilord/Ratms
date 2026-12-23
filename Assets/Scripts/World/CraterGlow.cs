using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.5 — CRÁTERES AL ROJO: tras una explosión, el borde del agujero se queda
    ///  incandescente unos segundos, alumbra, humea y se enfría hasta quedar tiznado.
    ///  En el hielo dura poco y suelta vapor; con lluvia, la mitad; bajo el agua, nada.
    ///  Solo se ve (cada PC el suyo): no quema ni cambia la tierra.
    /// </summary>
    [DefaultExecutionOrder(300)]   // antes que GameLights, que es quien reparte las luces
    public sealed class CraterGlow : MonoBehaviour
    {
        private const int Max = 10;
        private class Hot
        {
            public DestructibleTerrain.Rim rim;
            public SpriteRenderer sr;
            public Texture2D tex;
            public Vector2 at;
            public float r, life, age, check, wisp;
            public bool ice;
        }
        private static CraterGlow instance;
        private readonly List<Hot> all = new();

        /// <summary>Cráteres que aún están calientes (pruebas).</summary>
        public static int Active => instance != null ? instance.all.Count : 0;

        /// <summary>Dónde alumbran y cuánto (la noche les abre un claro).</summary>
        public static void EachHot(System.Action<Vector2, float, float> see)
        {
            if (instance == null) return;
            foreach (var h in instance.all) { float k = Mathf.Clamp01(1f - h.age / h.life); see(h.at, h.r * 2.2f, 1.1f * Mathf.Sqrt(k)); }
        }

        public static void Ignite(Vector2 at, float radius)
        {
            var rim = DestructibleTerrain.CollectRim(at, radius);
            if (rim == null) return;
            if (instance == null) instance = new GameObject("[Cráteres]").AddComponent<CraterGlow>();
            instance.Add(rim, at, radius);
        }

        private void Add(DestructibleTerrain.Rim rim, Vector2 at, float radius)
        {
            bool ice = rim.ice * 2 > rim.hot;
            DestructibleTerrain.CharRim(rim, ice ? 0.15f : 0.6f);
            if (WaterPools.IsWater(at)) { Fx.Steam(at, 8); return; }
            if (all.Count >= Max) Remove(0);
            var h = new Hot { rim = rim, at = at, r = radius, ice = ice, life = ice ? 1.6f : Mathf.Lerp(4.5f, 8f, Mathf.InverseLerp(1f, 4f, radius)) };
            h.tex = new Texture2D(rim.w, rim.h, TextureFormat.Alpha8, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            h.tex.SetPixelData(rim.heat, 0);
            h.tex.Apply(false);
            h.sr = new GameObject("cráter al rojo").AddComponent<SpriteRenderer>();
            h.sr.transform.SetParent(transform, false);
            h.sr.transform.position = rim.origin;
            h.sr.sprite = Sprite.Create(h.tex, new Rect(0, 0, rim.w, rim.h), Vector2.zero, rim.terrain.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            h.sr.sharedMaterial = GameLights.Ember;
            h.sr.sortingOrder = 1;   // justo encima del terreno
            all.Add(h);
        }

        private void Remove(int i)
        {
            var h = all[i];
            if (h.sr != null) { Destroy(h.sr.sprite); Destroy(h.sr.gameObject); }
            Destroy(h.tex);
            all.RemoveAt(i);
        }

        private void OnDestroy() { for (int i = all.Count - 1; i >= 0; i--) Remove(i); }

        private void Update()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: CraterGlow.Update");
            var w = WeatherFx.Current;
            bool wet = w == Weather.Lluvia || w == Weather.Tormenta || w == Weather.Nieve || w == Weather.Granizo;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var h = all[i];
                h.age += Time.deltaTime * (wet ? 2f : 1f);
                float k = 1f - h.age / h.life;
                if (k <= 0f) { Remove(i); continue; }
                if ((h.check += Time.deltaTime) > 0.25f)
                {
                    h.check = 0f;
                    if (DestructibleTerrain.RefreshRim(h.rim)) { h.tex.SetPixelData(h.rim.heat, 0); h.tex.Apply(false); }
                    if (h.rim.hot < 6 || WaterPools.IsWater(h.at)) { if (h.rim.hot >= 6) Fx.Steam(h.at, 6); Remove(i); continue; }
                }
                h.sr.color = new Color(1f, 1f, 1f, k);
                GameLights.Add(h.at, h.r * 1.9f, GameLights.Lava, 1.1f * k * k);
                if (k > 0.55f && !h.ice) Distortion.Heat(h.at + Vector2.up * h.r * 0.5f, h.r * 0.8f, k);
                h.wisp -= Time.deltaTime;
                if (h.wisp <= 0f && k > 0.12f)
                {
                    h.wisp = h.ice || wet ? 0.07f : 0.16f;
                    for (int tries = 0; tries < 12; tries++)
                    {
                        int q = Random.Range(0, h.rim.heat.Length);
                        if (h.rim.heat[q] < 130) continue;
                        Fx.Wisp(h.rim.origin + new Vector2(q % h.rim.w, q / h.rim.w + 1f) / h.rim.terrain.PixelsPerUnit, h.ice || wet);
                        break;
                    }
                }
            }
        }
    }
}
