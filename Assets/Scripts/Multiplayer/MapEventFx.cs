using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.98 — LO QUE SE VE DE LOS EVENTOS DEL MAPA en cada PC (las explosiones,
    ///  el fuego y el gas ya los pone el servidor): 2 = barril de cerveza que se hincha, 3 = la noria
    ///  rodando; los demás, en Disasters28.cs. Todo dibujado aquí en píxeles.
    /// </summary>
    public static partial class MapEventFx
    {
        public static int Played { get; private set; }

        public static void Play(byte kind, Vector2 at, float value)
        {
            Played++;
            if (PlayDisaster(kind, at, value)) return;   // 0.99.28: Disasters28.cs
            var go = new GameObject("Evento del mapa");
            switch (kind)
            {
                case 2: go.AddComponent<BeerKeg>().at = at; break;
                case 3: { var w = go.AddComponent<RollingWheel>(); w.x = at.x; w.vx = value; break; }
            }
        }

        // ------------------------------------------------------------------
        internal static Texture2D Tex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(new Color32[w * h]);
            return t;
        }

        internal static Sprite Spr(Texture2D t, Vector2 pivot, float ppu = 32f) => Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, ppu);

        /// <summary>Barril de cerveza enorme que se hincha y revienta (la explosión la pone el servidor).</summary>
        private class BeerKeg : MonoBehaviour
        {
            public Vector2 at;
            private float t;
            private SpriteRenderer sr;
            private static Sprite keg;

            private void Start()
            {
                if (keg == null) keg = Spr(Keg(), new Vector2(0.5f, 0f), 16f);
                sr = gameObject.AddComponent<SpriteRenderer>();
                Ratms.World.GameLights.Light(sr);
                sr.sprite = keg; sr.sortingOrder = 46;
                transform.position = at;
            }

            private void Update()
            {
                t += Time.deltaTime;
                float swell = 1f + t * 0.5f + Mathf.Sin(t * 30f) * 0.04f * t;
                transform.localScale = new Vector3(swell, 1f / Mathf.Sqrt(swell) + t * 0.2f, 1f);
                if (t > 0.55f)
                {
                    for (int i = 0; i < 4; i++) Fx.Sparks(at + Vector2.up * 0.8f, 6, new Color(1f, 0.85f, 0.35f), 3f, 7f);
                    Destroy(gameObject);
                }
            }

            private static Texture2D Keg()
            {
                var tx = Tex(20, 24);
                Color32 wood = new(140, 85, 40, 255), dark = new(80, 45, 20, 255), hoop = new(110, 110, 120, 255), foam = new(250, 245, 220, 255);
                for (int y = 0; y < 22; y++)
                {
                    int bulge = (int)(Mathf.Sin(y / 21f * Mathf.PI) * 3f);
                    for (int x = 3 - bulge; x < 17 + bulge; x++) tx.SetPixel(Mathf.Clamp(x, 0, 19), y, (x % 4 == 0) ? dark : wood);
                    if (y == 3 || y == 18) for (int x = 2 - bulge; x < 18 + bulge; x++) tx.SetPixel(Mathf.Clamp(x, 0, 19), y, hoop);
                }
                for (int x = 5; x < 15; x++) { tx.SetPixel(x, 22, foam); if (x % 3 != 0) tx.SetPixel(x, 23, foam); }
                tx.Apply();
                return tx;
            }
        }

        /// <summary>La noria suelta: una rueda enorme que cruza el mapa rodando por el suelo.</summary>
        private class RollingWheel : MonoBehaviour
        {
            public float x, vx;
            private float t, angle;
            private SpriteRenderer sr;
            private DestructibleTerrain terrain;
            private static Sprite wheel;
            private const float Radius = 2.2f;

            private void Start()
            {
                if (wheel == null) wheel = Spr(Wheel(), new Vector2(0.5f, 0.5f), 64f / (Radius * 2f));
                sr = gameObject.AddComponent<SpriteRenderer>();
                Ratms.World.GameLights.Light(sr);
                sr.sprite = wheel; sr.sortingOrder = 47;
                terrain = Object.FindFirstObjectByType<DestructibleTerrain>();
                Sfx.Play(Sfx.Id.Twang, 0.8f, 0.1f);
            }

            private void Update()
            {
                t += Time.deltaTime;
                x += vx * Time.deltaTime;
                angle -= vx * Time.deltaTime / Radius * Mathf.Rad2Deg;
                float gy = terrain != null ? Weather050.GroundBelow(x, terrain) : 0f;
                transform.position = new Vector3(x, gy + Radius - 0.2f, 0f);
                transform.rotation = Quaternion.Euler(0, 0, angle);
                if (Random.value < 0.3f) Fx.Sparks(new Vector2(x, gy), 1, new Color(0.7f, 0.55f, 0.4f), 1f, 3f);
                if (terrain != null && (x < terrain.transform.position.x - 6f || x > terrain.transform.position.x + terrain.WorldSize.x + 6f) || t > 20f) Destroy(gameObject);
            }

            /// <summary>Noria de feria: aro, radios, cabinas de colores y luces (64×64).</summary>
            private static Texture2D Wheel()
            {
                const int n = 64;
                var tx = Tex(n, n);
                float c = (n - 1) * 0.5f;
                Color32 steel = new(200, 200, 215, 255), dark = new(90, 90, 110, 255), bulb = new(255, 230, 120, 255);
                Color32[] cabins = { new(220, 60, 60, 255), new(60, 140, 220, 255), new(240, 200, 50, 255), new(80, 190, 90, 255) };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = x - c, dy = y - c, d = Mathf.Sqrt(dx * dx + dy * dy);
                        float ang = Mathf.Atan2(dy, dx);
                        if (d > 24f && d < 27f) tx.SetPixel(x, y, (Mathf.RoundToInt(ang * 16f / Mathf.PI) % 2 == 0) ? bulb : steel);
                        else if (d < 24f && Mathf.Abs(Mathf.Sin(ang * 4f)) * d < 1.2f) tx.SetPixel(x, y, dark);
                        else if (d < 4f) tx.SetPixel(x, y, dark);
                    }
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    int cx = Mathf.RoundToInt(c + Mathf.Cos(a) * 27f), cy = Mathf.RoundToInt(c + Mathf.Sin(a) * 27f);
                    for (int yy = -3; yy <= 3; yy++) for (int xx = -3; xx <= 3; xx++)
                        {
                            int px = cx + xx, py = cy + yy;
                            if (px >= 0 && py >= 0 && px < n && py < n) tx.SetPixel(px, py, cabins[i % cabins.Length]);
                        }
                }
                tx.Apply();
                return tx;
            }
        }
    }
}
