using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.98 — CAJA LEGENDARIA: dorada, con un halo que late detrás y chispitas
    ///  doradas. Se ve desde lejos para que haya carrera por ella.
    /// </summary>
    public class LegendaryGlow : MonoBehaviour
    {
        private SpriteRenderer sr, halo;
        private float sparkT;
        private static Sprite haloSprite;

        private void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            var go = new GameObject("Halo");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            halo = go.AddComponent<SpriteRenderer>();
            halo.sprite = HaloSprite();
            halo.sortingOrder = sr != null ? sr.sortingOrder - 1 : 44;
        }

        private void Update()
        {
            float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            if (sr != null) sr.color = Color.Lerp(new Color(1f, 0.82f, 0.3f), new Color(1f, 0.95f, 0.65f), p);
            if (halo != null)
            {
                halo.color = new Color(1f, 0.8f, 0.25f, 0.35f + 0.25f * p);
                halo.transform.localScale = Vector3.one * (1.1f + 0.15f * p);
            }
            Ratms.World.GameLights.Add((Vector2)transform.position + Vector2.up * 0.25f, 2.6f + 0.3f * p, new Color(1f, 0.8f, 0.3f), 0.6f + 0.25f * p);
            sparkT -= Time.deltaTime;
            if (sparkT <= 0f)
            {
                sparkT = 0.18f;
                Fx.Sparks((Vector2)transform.position + new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(0.05f, 0.5f)), 1, new Color(1f, 0.85f, 0.3f), 0.4f, 1.2f);
            }
        }

        private static Sprite HaloSprite()
        {
            if (haloSprite != null) return haloSprite;
            const int n = 32;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d)));
                }
            t.Apply();
            haloSprite = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 32f);
            return haloSprite;
        }
    }
}
