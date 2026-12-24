using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ratms.UI
{
    /// <summary>
    ///  Monta el aspecto del menú principal por código: el fondo y las
    ///  habitaciones (<see cref="MenuBurrow"/>, 0.99.4), el selector de idioma, los
    ///  paneles del multijugador y el número de versión.
    /// </summary>
    public class MenuDressing : MonoBehaviour
    {
        public const string Version = "v0.99.19";

        public static void Install(Canvas canvas, Transform background)
        {
            if (canvas == null || canvas.GetComponent<MenuDressing>() != null) return;
            var d = canvas.gameObject.AddComponent<MenuDressing>();
            d.Build(canvas, background);
        }

        private void Build(Canvas canvas, Transform background)
        {
            // 0.22: en pantallas más anchas que 16:9 (ultrapanorámicas) el menú se
            // salía por arriba (escalaba a medias entre ancho y alto). "Expand"
            // garantiza que el diseño de 1920×1080 cabe entero en cualquier proporción.
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null) scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            MenuBurrow.Install(canvas, background);
            var ver = NewText("Version", canvas.transform, $"Ratms {Version}", 22, new Color(1f, 1f, 1f, 0.55f));
            ver.rectTransform.anchorMin = ver.rectTransform.anchorMax = new Vector2(1f, 0f);
            ver.rectTransform.pivot = new Vector2(1f, 0f);
            ver.rectTransform.anchoredPosition = new Vector2(-16f, 10f);
            ver.alignment = TextAlignmentOptions.BottomRight;

            MainMenuLook.BuildLanguageSelector(canvas.transform);
            canvas.GetComponent<MenuBurrow>()?.LinkNavigation(canvas.transform.Find("Idioma/Idioma_ES")?.GetComponent<Selectable>());
            languages = canvas.transform.Find("Idioma")?.gameObject;
            RestyleButtons(canvas.transform);   // los que queden (panel de opciones antiguo...)
        }

        // 0.99.8: el selector de idioma queda debajo de los menús a pantalla completa y se llevaba sus clics
        private GameObject languages;
        private void Update()
        {
            if (languages == null) return;
            bool free = Time.frameCount - Flat.FullFrame > 2;
            if (languages.activeSelf != free) languages.SetActive(free);
        }

        /// <summary>Botones de madera de caja de munición con letras de plantilla
        /// (los que no ha vestido ya <see cref="MainMenuLook"/>).</summary>
        private static void RestyleButtons(Transform root)
        {
            foreach (var b in root.GetComponentsInChildren<Button>(true))
            {
                if (b.GetComponent<Image>() is Image already && already.sprite != null && already.sprite.texture != null &&
                    already.sprite.texture.filterMode == FilterMode.Point) continue;   // ya es un tablón pixel-art
                if (b.GetComponent<Image>() is Image img)
                {
                    img.color = new Color(0.30f, 0.23f, 0.14f, 0.95f);
                    var cb = b.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.35f, 1.25f, 1.05f);
                    cb.pressedColor = new Color(0.8f, 0.7f, 0.5f);
                    cb.selectedColor = Color.white;
                    b.colors = cb;
                }
                foreach (var t in b.GetComponentsInChildren<TMP_Text>(true))
                {
                    t.color = new Color(0.96f, 0.86f, 0.62f);
                    t.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
                    t.characterSpacing = 2f;
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    t.enableAutoSizing = true;
                    t.fontSizeMax = t.fontSize;
                    t.fontSizeMin = 10f;
                }
                if (b.GetComponent<Outline>() == null)
                {
                    var o = b.gameObject.AddComponent<Outline>();
                    o.effectColor = new Color(0.62f, 0.46f, 0.18f, 1f);
                    o.effectDistance = new Vector2(2f, -2f);
                }
            }
        }

        // ============================================================
        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(30, 20, 12, 255);
            return t;
        }
    }
}
