using TMPro;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  Popup flotante de DAÑO en mundo (NO usa Canvas).
    ///
    ///  Diferencia clave con el viejo DamagePopup.cs:
    ///   · Aquel necesitaba un prefab con TextMeshProUGUI dentro de un
    ///     Canvas. Si el prefab perdía la referencia o tenía texto basura,
    ///     se veía mal (de ahí la "T" fantasma).
    ///   · Este se construye programáticamente con un TextMeshPro de mundo
    ///     (3D, sin Canvas). No hace falta prefab. Lo crea NetworkHealth
    ///     directamente cuando hay daño.
    ///
    ///  Cómo se usa:
    ///     WorldDamagePopup.Spawn(worldPos, amount, DamageType.Explosion);
    ///
    ///  El método Spawn es estático, así que no hay que asignar nada en el
    ///  inspector — invocas y listo.
    /// </summary>
    public class WorldDamagePopup : MonoBehaviour
    {
        // -----------------------
        // Configuración del look
        // -----------------------
        // Cuánto sube el texto en su segundo de vida (unidades de mundo).
        private const float FloatDistance = 0.8f;
        // Cuánto vive (segundos) — luego se autodestruye.
        private const float Lifetime = 1.0f;
        // Tamaño base del texto.
        private const float FontSize = 4f;
        // Z fija para que se vea por delante del terreno y la rata.
        private const float ZPosition = -4f;

        private TextMeshPro tmp;
        private float startTime;
        private Vector3 startPos;

        /// <summary>
        ///  Crea un popup en worldPos mostrando "amount" con el color/prefijo
        ///  correspondiente al tipo de daño. Se autodestruye solo.
        /// </summary>
        /// <summary>
        ///  Popup genérico de impacto — para FX que NO son daño a una rata
        ///  (p. ej. el "BOOM!" cuando un misil cae en el terreno sin pegar a
        ///  nadie). Útil para que el jugador siempre tenga feedback visual
        ///  de sus disparos, aunque haya fallado.
        /// </summary>
        public static WorldDamagePopup SpawnImpact(Vector3 worldPos, string text, Color color)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Cartel de texto (popup)");   // 0.83: prueba de rendimiento
            text = Ratms.UI.Loc.Show(text);   // "¡PAM!", "¡Sin munición!"... en el idioma de este PC
            // Z FIJA (-4): el popup es 2D ortográfico y el sortingOrder=32000
            // ya garantiza que se pinte por DELANTE de todo. Antes ponía la Z
            // basándome en Camera.main al spawnear, pero si la cámara se movía
            // luego (sigue al misil, focus de impacto…) el popup se quedaba en
            // una Z que pasaba a estar DETRÁS de la cámara → invisible.
            float z = ZPosition;

            var go = new GameObject("WorldImpactPopup") { layer = DeathReplay.LabelLayer };
            go.SetActive(false);
            // 0.99.22: si ya hay otro cartel ahí, este se pone encima en vez de pisarlo
            float y = worldPos.y + 0.4f; words.RemoveAll(o => o == null || Time.time - o.startTime > 0.8f);
            for (int pass = 0; pass < 4; pass++) foreach (var o in words) if (Mathf.Abs(o.startPos.x - worldPos.x) < 2.2f && Mathf.Abs(o.startPos.y - y) < 0.42f) y = o.startPos.y + 0.44f;
            go.transform.position = new Vector3(worldPos.x, y, z);

            var pop = go.AddComponent<WorldDamagePopup>();
            pop.BuildRaw(text, color); words.Add(pop);

            go.SetActive(true);
            return pop;
        }

        private static readonly System.Collections.Generic.List<WorldDamagePopup> words = new();
        private void BuildRaw(string text, Color color)
        {
            tmp = gameObject.AddComponent<TextMeshPro>();
            // Apagamos el componente TMP de inmediato — así no puede pintar
            // ningún placeholder mientras configuramos el text de verdad.
            tmp.enabled = false;

            if (tmp.font == null)
            {
                var defaultFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                if (defaultFont != null) tmp.font = defaultFont;
            }
            tmp.text = text;
            tmp.color = color;
            tmp.fontSize = FontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.enableAutoSizing = false;
            tmp.outlineWidth = 0.2f;
            tmp.outlineColor = Color.black;
            tmp.rectTransform.sizeDelta = new Vector2(8f, 2f);

            var mr = GetComponent<MeshRenderer>();
            if (mr != null) { mr.sortingOrder = 32000; mr.sortingLayerName = "Default"; }

            // Volvemos a encender TMP — ya con el text correcto puesto.
            tmp.enabled = true;

            startTime = Time.time;
            startPos = transform.position;
        }

        // ---- 0.99.22: el número, a secas ----
        // Solo la cifra. Si llegan varios golpes seguidos a la misma rata, se suman en el mismo número,
        // y cuanto más duele, más grande y más rojo.
        private static readonly System.Collections.Generic.Dictionary<Object, WorldDamagePopup> running = new();
        private int total; private bool number; private float life = Lifetime, size = FontSize, firstAt;
        public static int TestNumbers, TestMerged; public static string TestLast;

        public static WorldDamagePopup Spawn(Vector3 worldPos, int amount, DamageType type, Object who = null)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Daño: número de daño");   // 0.83: prueba de rendimiento
            if (who != null && type != DamageType.Water && running.TryGetValue(who, out var old) && old != null && Time.time - old.startTime < 0.75f && Time.time - old.firstAt < 6f)
            {
                old.Add(amount, type, worldPos); TestMerged++; return old;
            }
            // Desactivado hasta tener el texto puesto: si no, TextMeshPro enseña una «T» de relleno un instante.
            var go = new GameObject("WorldDamagePopup") { layer = DeathReplay.LabelLayer };
            go.SetActive(false);
            go.transform.position = new Vector3(worldPos.x, worldPos.y + 0.45f, ZPosition);
            var pop = go.AddComponent<WorldDamagePopup>();
            pop.BuildRaw(type == DamageType.Water ? Ratms.UI.Loc.T("¡AGUA!") : amount.ToString(), GetColor(type));
            if (type != DamageType.Water)
            {
                pop.number = true; pop.total = 0; pop.firstAt = Time.time; TestNumbers++;
                pop.Add(amount, type, worldPos);
                if (who != null) { if (running.Count > 32) running.Clear(); running[who] = pop; }
            }
            go.SetActive(true);
            return pop;
        }

        private void Add(int amount, DamageType type, Vector3 at)
        {
            total += amount; startTime = Time.time;
            float k = Mathf.Clamp01((total - 4f) / 86f);                      // 4 o menos: pequeño · 90: enorme
            size = Mathf.Lerp(3.2f, 9f, Mathf.Pow(k, 0.75f)); life = Mathf.Lerp(0.9f, 1.8f, k);
            tmp.text = TestLast = total.ToString(); tmp.fontSize = size;
            tmp.color = Color.Lerp(GetColor(type), new Color(1f, 0.12f, 0.08f), Mathf.Clamp01((total - 35f) / 40f));
            startPos = new Vector3(at.x + 0.85f, Mathf.Max(at.y + 0.45f, startPos.y - 0.1f), ZPosition);
            if (startPos.y > at.y + 1.6f) startPos.y = at.y + 1.6f;
        }

        private void OnEnable()
        {
            // Al activar el GameObject (después de Build) forzamos un refresh
            // de la malla para que TMP no se quede con residuos del estado
            // por defecto que tenía antes de configurar.
            if (tmp != null) tmp.ForceMeshUpdate(true, true);
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: WorldDamagePopup.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            float t = (Time.time - startTime) / life;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            // Sube con curva ease-out (más rápido al principio, frena al final)
            float ease = 1f - Mathf.Pow(1f - t, 2f);
            transform.position = startPos + Vector3.up * FloatDistance * ease;
            if (number)
            {
                // Entra de golpe (más, cuanto más grande) y se asienta; los gordos, además, tiemblan
                float e = Time.time - startTime, big = Mathf.Clamp01((total - 25f) / 60f), pop = 1f + (0.35f + 0.9f * big) * Mathf.Exp(-e * 13f);
                transform.localScale = Vector3.one * pop;
                if (big > 0f && e < 0.35f) transform.position += (Vector3)(Random.insideUnitCircle * (0.1f * big * (1f - e / 0.35f)));
            }

            // Fade alpha hacia 0 en la segunda mitad de la vida
            if (tmp != null)
            {
                float alpha = t < 0.5f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.5f) / 0.5f);
                Color c = tmp.color;
                c.a = alpha;
                tmp.color = c;
            }
        }

        private static Color GetColor(DamageType type)
        {
            return type switch
            {
                DamageType.Explosion => new Color(1f, 0.35f, 0.15f), // naranja-rojo
                DamageType.Fire      => new Color(1f, 0.6f, 0.1f),   // naranja
                DamageType.Fall      => new Color(0.85f, 0.85f, 0.4f), // amarillo
                DamageType.Water     => new Color(0.3f, 0.7f, 1f),   // azul
                DamageType.Drown     => new Color(0.45f, 0.8f, 1f),  // azul claro (0.41: agua de las armas)
                DamageType.Poison    => new Color(0.55f, 0.95f, 0.3f), // verde veneno
                DamageType.Acid      => new Color(0.7f, 1f, 0.2f),    // 0.50: verde ácido
                DamageType.Electric  => new Color(0.7f, 0.85f, 1f),   // 0.50: azul eléctrico
                DamageType.Melee     => new Color(1f, 0.9f, 0.3f),   // amarillo cálido
                _                    => new Color(1f, 0.2f, 0.2f),   // rojo genérico
            };
        }
    }
}
