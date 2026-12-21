using Ratms.UI;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.98 — "ACCESO A LA TIENDA PIRATA" (parodia de la ficha pirata de Fortnite,
    ///  nov 2026). Al abrir una caja hay un 0,001 % (1 entre 100.000) de que pase:
    ///  todo se para, el cofre tiembla, se abre con un destello dorado y sale girando
    ///  una FICHA DORADA con una F, con el rótulo gigante. El presentador se vuelve
    ///  loco. Después la caja da lo de siempre. Dibujo y nombre hechos aquí, en
    ///  píxeles, sin nada de Fortnite.
    /// </summary>
    public class PirateTokenFx : MonoBehaviour
    {
        /// <summary>1 entre 100.000 cajas.</summary>
        public const float Chance = 0.00001f;

        private static PirateTokenFx instance;
        private float t0 = -100f;
        private string finder;
        private Texture2D chestClosed, chestOpen, coin, rays, spark;
        private GUIStyle title, sub;
        private bool fanfare, said;

        /// <summary>Para las pruebas: ¿se está viendo la animación?</summary>
        public static bool Playing => instance != null && Time.unscaledTime - instance.t0 < Duration;
        /// <summary>Para las pruebas: cuántas veces ha salido en este PC.</summary>
        public static int Shown { get; private set; }
        private const float Duration = 6f;

        public static void Play(string finderName)
        {
            if (instance == null)
            {
                instance = new GameObject("[Ficha pirata]").AddComponent<PirateTokenFx>();
                DontDestroyOnLoad(instance.gameObject);
            }
            instance.t0 = Time.unscaledTime;
            instance.finder = finderName;
            instance.fanfare = instance.said = false;
            Shown++;
        }

        private void Update()
        {
            float t = Time.unscaledTime - t0;
            if (t < 0f || t > Duration) return;
            if (!said && t > 0.2f)
            {
                said = true;
                RatVoice.Announce(Loc.T("¡ACCESO A LA TIENDA PIRATA!"));
                Sfx.Play(Sfx.Id.Choir, 0.8f, 0f);
            }
            if (!fanfare && t > 1.25f)
            {
                fanfare = true;
                Sfx.Play(Sfx.Id.Victory, 1f, 0f);
                Sfx.Play(Sfx.Id.BigExplosion, 0.35f, 0.2f);
                Pad.Rumble(0.9f, 0.5f);
            }
        }

        private void OnGUI()
        {
            float t = Time.unscaledTime - t0;
            if (t < 0f || t > Duration) return;
            GUI.depth = -50;
            if (Event.current.type != EventType.Repaint) return;
            Ensure();
            float S = Mathf.Max(0.6f, Screen.height / 1080f);
            float W = Screen.width, H = Screen.height;
            float fadeIn = Mathf.Clamp01(t / 0.3f), fadeOut = Mathf.Clamp01((Duration - t) / 0.6f);
            float a = fadeIn * fadeOut;
            var c0 = GUI.color;

            // Fondo oscuro
            GUI.color = new Color(0f, 0f, 0f, 0.6f * a);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);

            Vector2 center = new Vector2(W * 0.5f, H * 0.55f);
            bool open = t > 1.2f;

            // Rayos dorados girando (tras abrirse)
            if (open)
            {
                float ra = Mathf.Clamp01((t - 1.2f) / 0.4f) * a;
                float rs = 760f * S * (1f + 0.05f * Mathf.Sin(t * 3f));
                var m0 = GUI.matrix;
                GUIUtility.RotateAroundPivot(t * 25f, new Vector2(center.x, center.y - 120f * S));
                GUI.color = new Color(1f, 0.85f, 0.3f, 0.55f * ra);
                GUI.DrawTexture(new Rect(center.x - rs * 0.5f, center.y - 120f * S - rs * 0.5f, rs, rs), rays);
                GUI.matrix = m0;
            }

            // El cofre: tiembla cada vez más hasta que se abre
            float shake = !open ? Mathf.Sin(t * 70f) * 9f * S * Mathf.Clamp01(t / 1.2f) : 0f;
            float cw = 300f * S, ch = 225f * S;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.DrawTexture(new Rect(center.x - cw * 0.5f + shake, center.y - ch * 0.3f, cw, ch), open ? chestOpen : chestClosed);

            // Destello blanco al abrirse
            if (t > 1.2f && t < 1.6f)
            {
                GUI.color = new Color(1f, 0.97f, 0.85f, (1f - (t - 1.2f) / 0.4f) * 0.9f);
                GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            }

            // La ficha sale del cofre y gira
            if (open)
            {
                float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 1.2f) / 0.9f));
                float size = Mathf.Lerp(80f, 260f, up) * S;
                float spinX = Mathf.Abs(Mathf.Cos((t - 1.2f) * 5.5f));
                float cy = Mathf.Lerp(center.y - 20f * S, center.y - 250f * S, up);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(new Rect(center.x - size * spinX * 0.5f, cy - size * 0.5f, size * Mathf.Max(0.08f, spinX), size), coin);
                // Chispitas alrededor
                for (int i = 0; i < 10; i++)
                {
                    float ang = i * 36f * Mathf.Deg2Rad + t * 1.7f;
                    float rr = size * (0.62f + 0.12f * Mathf.Sin(t * 4f + i));
                    float ss = (10f + 8f * Mathf.Abs(Mathf.Sin(t * 6f + i * 1.3f))) * S;
                    GUI.color = new Color(1f, 0.95f, 0.6f, a * 0.9f);
                    GUI.DrawTexture(new Rect(center.x + Mathf.Cos(ang) * rr - ss * 0.5f, cy + Mathf.Sin(ang) * rr - ss * 0.5f, ss, ss), spark);
                }

                // Rótulo gigante
                float ta = Mathf.Clamp01((t - 1.5f) / 0.3f) * a;
                if (ta > 0f)
                {
                    float pop = 1f + 0.3f * Mathf.Max(0f, 1f - (t - 1.5f) / 0.2f);
                    title.fontSize = Mathf.RoundToInt(78f * S * pop);
                    var tr = new Rect(0, H * 0.1f, W, 110f * S);
                    title.normal.textColor = new Color(0.25f, 0.12f, 0f, ta);
                    GUI.Label(new Rect(tr.x + 5f * S, tr.y + 5f * S, tr.width, tr.height), Loc.T("ACCESO A LA TIENDA PIRATA"), title);
                    float shimmer = 0.85f + 0.15f * Mathf.Sin(t * 8f);
                    title.normal.textColor = new Color(1f, 0.82f * shimmer, 0.25f, ta);
                    GUI.Label(tr, Loc.T("ACCESO A LA TIENDA PIRATA"), title);
                    if (!string.IsNullOrEmpty(finder))
                    {
                        sub.fontSize = Mathf.RoundToInt(30f * S);
                        sub.normal.textColor = new Color(1f, 1f, 1f, ta);
                        GUI.Label(new Rect(0, H * 0.1f + 110f * S, W, 50f * S), Loc.F("¡{0} ha encontrado la ficha pirata! (1 entre 100.000)", finder), sub);
                    }
                }
            }
            GUI.color = c0;
        }

        // ------------------------------------------------------------------
        //  Dibujos (píxeles hechos aquí)
        // ------------------------------------------------------------------
        private void Ensure()
        {
            if (coin != null) return;
            chestClosed = Chest(false);
            chestOpen = Chest(true);
            coin = Coin();
            rays = Rays();
            spark = Spark();
            title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            if (TrenchGUI.Stencil != null) title.font = TrenchGUI.Stencil;
            sub = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            if (TrenchGUI.Typewriter != null) sub.font = TrenchGUI.Typewriter;
        }

        private static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var clear = new Color32[w * h];
            t.SetPixels32(clear);
            return t;
        }

        private static void Rect(Texture2D t, int x0, int y0, int w, int h, Color32 c)
        {
            for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++)
                    if (x >= 0 && y >= 0 && x < t.width && y < t.height) t.SetPixel(x, y, c);
        }

        /// <summary>Cofre pirata de madera con herrajes dorados (40×30). Abierto: la tapa echada atrás y luz dentro.</summary>
        private static Texture2D Chest(bool open)
        {
            var t = NewTex(40, 30);
            Color32 dark = new(70, 38, 18, 255), wood = new(128, 74, 34, 255), woodHi = new(160, 98, 48, 255), gold = new(240, 190, 60, 255), goldDk = new(170, 120, 30, 255), black = new(20, 12, 6, 255);
            // Cuerpo
            Rect(t, 2, 0, 36, 16, black);
            Rect(t, 3, 1, 34, 14, wood);
            for (int y = 3; y < 15; y += 4) Rect(t, 3, y, 34, 1, dark);   // tablones
            Rect(t, 3, 13, 34, 2, woodHi);
            Rect(t, 3, 1, 3, 14, goldDk); Rect(t, 34, 1, 3, 14, goldDk);   // esquinas
            Rect(t, 4, 2, 1, 12, gold); Rect(t, 35, 2, 1, 12, gold);
            if (!open)
            {
                // Tapa curva cerrada
                Rect(t, 2, 16, 36, 10, black);
                Rect(t, 3, 16, 34, 9, wood);
                Rect(t, 5, 25, 30, 2, black); Rect(t, 6, 24, 28, 1, woodHi);
                Rect(t, 3, 16, 34, 1, dark);
                Rect(t, 3, 17, 3, 8, goldDk); Rect(t, 34, 17, 3, 8, goldDk);
                // Cerradura
                Rect(t, 17, 12, 6, 7, goldDk); Rect(t, 18, 13, 4, 5, gold); Rect(t, 19, 14, 2, 2, black);
            }
            else
            {
                // Dentro brilla y la tapa está echada hacia atrás
                Rect(t, 4, 14, 32, 3, new Color32(255, 230, 140, 255));
                Rect(t, 6, 16, 28, 2, new Color32(255, 245, 200, 255));
                Rect(t, 2, 18, 36, 10, black);
                Rect(t, 3, 19, 34, 8, dark);
                Rect(t, 3, 19, 3, 8, goldDk); Rect(t, 34, 19, 3, 8, goldDk);
                Rect(t, 17, 12, 6, 3, goldDk);
            }
            t.Apply();
            return t;
        }

        /// <summary>Ficha DORADA con una F grande en el centro (32×32), borde y brillo.</summary>
        private static Texture2D Coin()
        {
            const int n = 32;
            var t = NewTex(n, n);
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - c, dy = y - c, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 15.5f) continue;
                    Color32 col;
                    if (d > 14.2f) col = new Color32(120, 75, 10, 255);                 // canto oscuro
                    else if (d > 12.5f) col = new Color32(250, 205, 70, 255);           // aro claro
                    else if (d > 11.5f) col = new Color32(175, 120, 25, 255);           // surco
                    else
                    {
                        float light = Mathf.Clamp01(0.55f + (dy - dx) / 26f);          // luz arriba a la izquierda
                        col = Color32.Lerp(new Color32(215, 150, 30, 255), new Color32(255, 225, 105, 255), light);
                    }
                    t.SetPixel(x, y, col);
                }
            // La F (nuestra, en píxeles): palo y dos brazos, con sombra
            Color32 fDark = new(120, 70, 5, 255), fLight = new(255, 240, 170, 255);
            void F(int ox, int oy, Color32 col)
            {
                Rect(t, 11 + ox, 7 + oy, 4, 18, col);    // palo
                Rect(t, 11 + ox, 21 + oy, 11, 4, col);   // brazo de arriba
                Rect(t, 11 + ox, 14 + oy, 8, 4, col);    // brazo del medio
            }
            F(1, -1, fDark);
            F(0, 0, fLight);
            // Brillo
            Rect(t, 7, 20, 2, 4, new Color32(255, 255, 230, 255));
            Rect(t, 9, 23, 2, 2, new Color32(255, 255, 230, 255));
            t.Apply();
            return t;
        }

        private static Texture2D Rays()
        {
            const int n = 128;
            var t = NewTex(n, n);
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - c, dy = y - c, d = Mathf.Sqrt(dx * dx + dy * dy) / c;
                    if (d > 1f) continue;
                    float ang = Mathf.Atan2(dy, dx);
                    float ray = Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 6f)), 6f);
                    float a = ray * (1f - d) * 1.4f + (1f - d) * 0.25f;
                    if (a < 0.03f) continue;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
                }
            t.filterMode = FilterMode.Bilinear;
            t.Apply();
            return t;
        }

        private static Texture2D Spark()
        {
            var t = NewTex(5, 5);
            Color32 w = new(255, 255, 255, 255);
            Rect(t, 2, 0, 1, 5, w); Rect(t, 0, 2, 5, 1, w);
            t.Apply();
            return t;
        }
    }
}
