using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.2 — AIRE QUE SE DEFORMA: la onda expansiva de las explosiones dobla la
    ///  imagen al pasar y el fuego hace temblar lo que tiene encima. Usa la capa de
    ///  dibujo "Distorsion" (por encima de todo lo del mundo) y el shader
    ///  <c>Resources/Luz/Distorsion</c>. Se apaga con Opciones → Luces.
    /// </summary>
    public sealed class Distortion : MonoBehaviour
    {
        private const string Layer = "Distorsion";
        private const int MaxWaves = 6, MaxHeat = 10;
        private struct Wave { public Vector2 p; public float r, at, dur, k; }

        private static Distortion instance;
        private static Material mat;
        private static Sprite quad;
        private readonly List<Wave> waves = new();
        private static readonly List<(Vector2 p, float r, float k)> heat = new();
        private readonly List<SpriteRenderer> pool = new();

        private static bool On => GameLights.Level == 0;

        private static Distortion Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("Distorsion");
            DontDestroyOnLoad(go);
            return instance = go.AddComponent<Distortion>();
        }

        /// <summary>Onda expansiva (radio en unidades).</summary>
        public static void Shockwave(Vector2 at, float radius, float strength = 1f)
        {
            if (!On) return;
            var d = Get();
            if (d.waves.Count >= MaxWaves) d.waves.RemoveAt(0);
            d.waves.Add(new Wave { p = at, r = radius, at = Time.time, dur = 0.38f, k = strength });
        }

        /// <summary>Aire caliente ESTE fotograma (como <see cref="GameLights.Add"/>).</summary>
        public static void Heat(Vector2 at, float radius, float strength)
        {
            if (!On || heat.Count >= MaxHeat) return;
            Get();
            heat.Add((at, radius, strength));
        }

        private void LateUpdate()
        {
            int n = 0;
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                var w = waves[i];
                float t = (Time.time - w.at) / w.dur;
                if (t >= 1f || t < 0f) { waves.RemoveAt(i); continue; }
                float grow = 1f - (1f - t) * (1f - t);
                Put(n++, w.p, w.r, new Color(1f, 0.1f + 0.74f * grow, 0f, w.k * (1f - t)));
            }
            foreach (var h in heat) Put(n++, h.p, h.r, new Color(0f, 0f, 0f, h.k));
            heat.Clear();
            for (int i = n; i < pool.Count; i++) if (pool[i].enabled) pool[i].enabled = false;
        }

        private void Put(int i, Vector2 at, float r, Color c)
        {
            while (pool.Count <= i)
            {
                var sr = new GameObject("onda").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(transform, false);
                sr.sprite = Quad();
                sr.sharedMaterial = Mat();
                sr.sortingLayerName = Layer;
                sr.sortingOrder = -20;   // DEBAJO del agua y la lava: la foto del fondo no las lleva, y encima las borraba
                pool.Add(sr);
            }
            var s = pool[i];
            s.enabled = true;
            s.color = c;
            s.transform.position = new Vector3(at.x, at.y, 0f);
            s.transform.localScale = new Vector3(r * 2f, r * 2f, 1f);
        }

        private static Material Mat()
        {
            if (mat != null) return mat;
            var sh = Resources.Load<Shader>("Luz/Distorsion");
            if (sh == null || !sh.isSupported) Debug.LogError("[Luces] No se puede usar el shader Luz/Distorsion");
            return mat = new Material(sh) { name = "Distorsion", hideFlags = HideFlags.DontSave };
        }
        private static Sprite Quad()
        {
            if (quad != null) return quad;
            var t = new Texture2D(4, 4) { hideFlags = HideFlags.DontSave };
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px); t.Apply();
            return quad = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
        }
    }
}
