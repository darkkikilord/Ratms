using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.98 — LO QUE SE VE DE LOS EVENTOS DEL MAPA en cada PC (las explosiones,
    ///  el fuego y el gas ya los pone el servidor): 0 = mordisco de cocodrilo,
    ///  1 = tormenta de arena, 2 = barril de cerveza que se hincha, 3 = la noria
    ///  rodando. Todo dibujado aquí en píxeles.
    /// </summary>
    public static class MapEventFx
    {
        public static int Played { get; private set; }

        public static void Play(byte kind, Vector2 at, float value)
        {
            Played++;
            var go = new GameObject("Evento del mapa");
            switch (kind)
            {
                case 0: go.AddComponent<CrocBite>().at = at; break;
                case 1: go.AddComponent<Sandstorm>().dir = value; break;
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

        /// <summary>Mandíbulas de cocodrilo que salen del agua y se cierran.</summary>
        private class CrocBite : MonoBehaviour
        {
            public Vector2 at;
            private float t;
            private SpriteRenderer top, bottom;
            private static Sprite jawTop, jawBottom;

            private void Start()
            {
                if (jawTop == null) { jawTop = Spr(Jaw(true), new Vector2(0.5f, 0f)); jawBottom = Spr(Jaw(false), new Vector2(0.5f, 1f)); }
                top = Make("arriba", jawTop); bottom = Make("abajo", jawBottom);
                transform.position = at;
                Sfx.Play(Sfx.Id.Splash, 0.8f, 0.1f);
            }

            private SpriteRenderer Make(string n, Sprite s)
            {
                var g = new GameObject(n); g.transform.SetParent(transform, false);
                var r = g.AddComponent<SpriteRenderer>(); r.sprite = s; r.sortingOrder = 46;
                return r;
            }

            private void Update()
            {
                t += Time.deltaTime;
                float open = t < 0.35f ? Mathf.Lerp(0f, 1f, t / 0.35f) : Mathf.Max(0f, 1f - (t - 0.35f) / 0.08f);
                top.transform.localPosition = new Vector3(0f, open * 0.5f, 0f);
                top.transform.localRotation = Quaternion.Euler(0, 0, open * 18f);
                bottom.transform.localPosition = new Vector3(0f, -open * 0.15f, 0f);
                if (t > 0.43f && t - Time.deltaTime <= 0.43f) { Sfx.Play(Sfx.Id.Whack, 0.9f, 0f); Fx.Sparks(at, 6, new Color(0.8f, 0.1f, 0.1f), 1.5f, 3f); }
                float a = Mathf.Clamp01((1.4f - t) / 0.4f);
                top.color = bottom.color = new Color(1f, 1f, 1f, a);
                if (t > 1.4f) Destroy(gameObject);
            }

            private static Texture2D Jaw(bool upper)
            {
                var tx = Tex(40, 16);
                Color32 green = new(60, 110, 50, 255), dark = new(30, 60, 25, 255), tooth = new(240, 235, 210, 255), eye = new(240, 200, 40, 255);
                for (int x = 0; x < 40; x++)
                {
                    int h = upper ? 6 + (x < 10 ? x / 3 : 3) : 5;
                    for (int y = 0; y < h; y++)
                    {
                        int yy = upper ? 4 + y : 15 - 4 - y;
                        tx.SetPixel(x, Mathf.Clamp(yy, 0, 15), y == h - 1 ? dark : green);
                    }
                    // dientes
                    if (x % 4 == 1) tx.SetPixel(x, upper ? 3 : 12, tooth);
                    if (x % 4 == 1) tx.SetPixel(x, upper ? 2 : 13, tooth);
                }
                if (upper) { tx.SetPixel(30, 12, eye); tx.SetPixel(31, 12, eye); tx.SetPixel(30, 13, dark); }
                tx.Apply();
                return tx;
            }
        }

        /// <summary>Tormenta de arena: polvo que cruza la pantalla unos segundos.</summary>
        private class Sandstorm : MonoBehaviour
        {
            public float dir = 1f;
            private float t;
            private void Update() { t += Time.deltaTime; if (t > 6f) Destroy(gameObject); }
            private void OnGUI()
            {
                if (Event.current.type != EventType.Repaint) return;
                float a = Mathf.Clamp01(t / 0.6f) * Mathf.Clamp01((6f - t) / 1f);
                var c = GUI.color;
                GUI.color = new Color(0.85f, 0.7f, 0.45f, 0.28f * a);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                // Rayas de arena volando
                for (int i = 0; i < 60; i++)
                {
                    float y = (i * 97.3f) % Screen.height;
                    float x = ((i * 211.7f + t * 900f * dir) % (Screen.width + 200f) + Screen.width + 200f) % (Screen.width + 200f) - 100f;
                    GUI.color = new Color(0.95f, 0.85f, 0.6f, 0.5f * a);
                    GUI.DrawTexture(new Rect(x, y, 40f + (i % 5) * 12f, 2f), Texture2D.whiteTexture);
                }
                GUI.color = c;
            }
        }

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
