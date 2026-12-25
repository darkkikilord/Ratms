using TMPro;
using UnityEngine;
using Unity.Netcode;

namespace Ratms.Networking
{
    /// <summary>
    ///  Etiqueta de VIDA encima de cada rata (estilo Worms).
    ///
    ///  Placa de mundo (no UI, no Canvas) con la vida actual, el color del equipo
    ///  y el nombre. Cambia de color según porcentaje:
    ///    · verde   > 60%
    ///    · amarillo 30-60%
    ///    · rojo    < 30%
    ///
    ///  Se auto-instancia desde NetworkHealth.OnNetworkSpawn() — no hace falta
    ///  añadir nada al prefab de la rata. Si quieres ajustar la posición o el
    ///  tamaño, edita las constantes de aquí abajo.
    /// </summary>
    public class RatHealthLabel : MonoBehaviour
    {
        // Constantes de presentación (en unidades de mundo)
        private const float HeightAboveRat = 1.7f;   // a qué altura sale el número sobre la rata
        private const float ZPosition = -4f;

        private NetworkHealth health;
        private TextMeshPro tmp, nameTmp;
        private SpriteRenderer edge, plate, chip, thread;
        private GameObject labelGO;

        /// <summary>
        ///  Llamado por NetworkHealth justo después de OnNetworkSpawn.
        ///  Crea el GameObject hijo con el TextMeshPro y se suscribe a los
        ///  cambios de vida.
        /// </summary>
        public void Init(NetworkHealth nh)
        {
            health = nh;

            // Todo cuelga de un objeto SUELTO (no hijo de la rata: al girarse se vería del revés) y se crea
            // apagado, para que TMP no pinte su «T» de relleno antes de tener el texto bueno.
            labelGO = new GameObject("HealthLabel") { layer = DeathReplay.LabelLayer };
            labelGO.SetActive(false);
            edge = Plate("Borde", new Color(0.07f, 0.06f, 0.09f, 1f), 88);
            plate = Plate("Placa", new Color(0.13f, 0.12f, 0.17f, 1f), 89);
            chip = Plate("Equipo", Color.white, 90);
            thread = Plate("Hilo", new Color(1f, 0.97f, 0.9f, 0.75f), 87);
            tmp = Words("Vida", 3.3f, TextAlignmentOptions.Center);
            nameTmp = Words("Nombre", 2.35f, TextAlignmentOptions.Bottom);
            nameTmp.color = Cream;
            Refresh(health.CurrentHealth.Value);

            // Suscripción al NetworkVariable de vida
            health.CurrentHealth.OnValueChanged += OnHealthChanged;
            health.IsDead.OnValueChanged += OnDeathChanged;

            labelGO.SetActive(true);
            all.Add(this);
        }

        private static readonly Color Cream = new(1f, 0.98f, 0.93f);
        private static Sprite dot;
        private SpriteRenderer Plate(string n, Color c, int order)
        {
            if (dot == null)
            {
                var tx = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave }; tx.SetPixel(0, 0, Color.white); tx.Apply(false);
                dot = Sprite.Create(tx, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f); dot.hideFlags = HideFlags.DontSave;
            }
            var s = new GameObject(n) { layer = labelGO.layer }.AddComponent<SpriteRenderer>();
            s.transform.SetParent(labelGO.transform, false); s.sprite = dot; s.color = c; s.sortingOrder = order;
            return s;
        }

        private TextMeshPro Words(string n, float size, TextAlignmentOptions align)
        {
            var go = new GameObject(n) { layer = labelGO.layer }; go.transform.SetParent(labelGO.transform, false);
            var w = go.AddComponent<TextMeshPro>();
            if (w.font == null) { var f = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"); if (f != null) w.font = f; }
            w.text = ""; w.alignment = align; w.fontSize = size; w.fontStyle = FontStyles.Bold; w.enableAutoSizing = false;
            w.textWrappingMode = TextWrappingModes.NoWrap; w.outlineWidth = 0.26f; w.outlineColor = new Color32(18, 14, 20, 255);
            w.rectTransform.sizeDelta = new Vector2(6f, 1f);
            go.GetComponent<MeshRenderer>().sortingOrder = 91;
            return w;
        }

        // ---------------------------------------------------------------- 0.99.20: QUE NO SE PISEN
        private static readonly System.Collections.Generic.List<RatHealthLabel> all = new();
        private static readonly System.Collections.Generic.List<RatHealthLabel> placed = new();
        private static int laidFrame = -1;
        private float halfW = 0.4f, tall = 0.9f, lift, wantLift, scale = 1f;
        private Vector2 baseAt;
        /// <summary>Lo más alto de lo que lleva escrito encima una rata: la flecha del turno y los bocadillos van por encima.</summary>
        public float Top => labelGO != null && labelGO.activeInHierarchy ? labelGO.transform.position.y + (tall - 0.25f) * scale : transform.position.y + 1.5f;
        public static float TopOf(Transform rat) { var l = rat != null ? rat.GetComponent<RatHealthLabel>() : null; return l != null ? l.Top : rat != null ? rat.position.y + 1.35f : 0f; }
        /// <summary>SOLO PRUEBAS: cuántas parejas de etiquetas visibles se pisan ahora mismo.</summary>
        public static int TestOverlaps()
        {
            int n = 0;
            for (int i = 0; i < all.Count; i++) for (int j = i + 1; j < all.Count; j++)
                if (all[i].Shown && all[j].Shown && all[i].Hits(all[j], all[i].labelGO.transform.position.y, all[j].labelGO.transform.position.y, -0.04f)) n++;
            return n;
        }
        private bool Shown => labelGO != null && labelGO.activeSelf && gameObject.activeInHierarchy;
        private bool Hits(RatHealthLabel o, float y, float oy, float gap)
            => Mathf.Abs(baseAt.x - o.baseAt.x) < halfW * scale + o.halfW * o.scale + gap
               && y - 0.25f * scale < oy + (o.tall - 0.25f) * o.scale + gap && oy - 0.25f * o.scale < y + (tall - 0.25f) * scale + gap;

        /// <summary>Una vez por fotograma: la rata del turno se queda en su sitio y las demás suben lo justo para no taparse.</summary>
        private static void LayOut()
        {
            if (laidFrame == Time.frameCount) return;
            laidFrame = Time.frameCount;
            var cam = Camera.main; float k = cam != null ? Mathf.Clamp(cam.orthographicSize / 7f, 1f, 1.55f) : 1f;   // de lejos, un poco más grandes
            var tm = NetworkTurnManager.Instance; ulong now = tm != null && tm.IsSpawned ? tm.CurrentRatId.Value : ulong.MaxValue;
            placed.Clear();
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var l = all[i]; if (l == null || l.labelGO == null) { all.RemoveAt(i); continue; }
                l.scale = k; l.baseAt = new Vector2(l.transform.position.x, l.transform.position.y + HeightAboveRat - 0.16f + 0.16f * k + (l.TryGetComponent<RatAppearance>(out var look) ? look.LabelRise : 0f));
            }
            for (int pass = 0; pass < 2; pass++)
                foreach (var l in all)
                {
                    if (!l.Shown || l.FogMove != null && l.FogMove.NetworkObjectId == now != (pass == 0)) continue;
                    float y = l.baseAt.y;
                    for (int tries = 0; tries < 8; tries++)
                    {
                        RatHealthLabel bump = null;
                        foreach (var o in placed) if (l.Hits(o, y, o.baseAt.y + o.wantLift, 0.05f)) { bump = o; break; }
                        if (bump == null) break;
                        y = bump.baseAt.y + bump.wantLift + (bump.tall - 0.25f) * bump.scale + 0.25f * l.scale + 0.08f;
                    }
                    l.wantLift = y - l.baseAt.y; placed.Add(l);
                }
        }

        /// <summary>
        ///  Pegamos el label a la posición de la rata cada frame. Al no ser
        ///  hijo, no hereda el flip ni la rotación — sale siempre bien puesto
        ///  encima de la cabeza. Usamos LateUpdate para que se sincronice DESPUÉS
        ///  de que el movimiento/NetworkTransform haya actualizado la rata.
        /// </summary>
        // Cacheamos el nombre para no rebuild el texto cada frame
        private string cachedName;
        private Unity.Collections.FixedString32Bytes cachedRaw;
        private NetworkPlayerMovement nameMove;
        private float nameCheckAt;
        private NetworkPlayerMovement FogMove => fogMoveCache != null ? fogMoveCache : (fogMoveCache = GetComponent<NetworkPlayerMovement>());
        private NetworkPlayerMovement fogMoveCache;

        private void LateUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: RatHealthLabel.LateUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (labelGO == null) return;
            // Si la rata muere (transform desactivado), ocultamos el label.
            if (transform == null || !gameObject.activeInHierarchy)
            {
                if (labelGO.activeSelf) labelGO.SetActive(false);
                return;
            }
            // 0.30: la NIEBLA esconde la vida de las enemigas lejanas
            bool fog = FogMove != null && (FogMove.DropInside || WeatherRules.FogHides(FogMove) || SwapShow.Hides(FogMove));   // 0.99.20: ni dentro del avión
            if (fog == labelGO.activeSelf) labelGO.SetActive(!fog);
            LayOut();
            lift = Mathf.Abs(wantLift - lift) < 0.01f ? wantLift : Mathf.Lerp(lift, wantLift, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            labelGO.transform.position = new Vector3(baseAt.x, baseAt.y + lift, ZPosition);
            labelGO.transform.localScale = new Vector3(scale, scale, 1f);
            bool far = lift > 0.35f;   // si ha subido mucho, un hilo dice de quién es
            if (thread.enabled != far) thread.enabled = far;
            if (far) { float len = lift / scale - 0.1f; thread.transform.localPosition = new Vector3(0f, -0.25f - len * 0.5f, 0f); thread.transform.localScale = new Vector3(0.035f, len, 1f); }

            // Si el nombre del jugador cambia (por ejemplo llegó por red DESPUÉS
            // de crear el label), refrescamos el texto. Muy poco coste.
            // 0.95: solo se mira dos veces por segundo y sin crear texto (antes, el nombre
            // se convertía a texto en cada fotograma por cada rata)
            if (Time.unscaledTime < nameCheckAt) return;
            nameCheckAt = Time.unscaledTime + 0.5f;
            if (nameMove == null) nameMove = GetComponent<NetworkPlayerMovement>();
            var raw = nameMove != null ? nameMove.RatName.Value : default;
            // 1.0: el mote también cuenta (y si se ven o no)
            byte mote = nameMove != null && Veterans.Show ? nameMove.MoteNet.Value : (byte)0;
            if (cachedName != null && raw.Equals(cachedRaw) && mote == cachedMote) return;
            cachedRaw = raw; cachedMote = mote;
            string currentName = DisplayName();
            if (currentName != cachedName)
            {
                cachedName = currentName;
                if (health != null) Refresh(health.CurrentHealth.Value);
            }
        }

        private void OnDestroy()
        {
            all.Remove(this);
            // Al destruir la rata (o desconectar el cliente), tenemos que
            // destruir también el label porque ya no es hijo suyo y se quedaría
            // huérfano en la escena.
            if (labelGO != null) Destroy(labelGO);

            if (health != null)
            {
                health.CurrentHealth.OnValueChanged -= OnHealthChanged;
                health.IsDead.OnValueChanged -= OnDeathChanged;
            }
        }

        private void OnHealthChanged(int oldValue, int newValue)
        {
            Refresh(newValue);
        }

        private void OnDeathChanged(bool oldValue, bool newValue)
        {
            // Al morir ocultamos el número (queda feo "0" en una rata muerta).
            if (newValue && labelGO != null) labelGO.SetActive(false);
        }

        /// <summary>
        ///  0.99.20: la vida va en una placa oscura con el color del equipo debajo, y el nombre encima en crema
        ///  con borde negro (antes iba en el color del equipo y sobre el campo no se leía). El mote, pequeño, arriba del todo.
        /// </summary>
        private void Refresh(int hp)
        {
            if (tmp == null || health == null) return;
            var move = FogMove; bool dummy = move == null || move.IsTestDummy;
            tmp.text = hp.ToString();
            tmp.color = GetColorForHealth(hp, health.MaxHealth);
            string mote = !dummy && move.MoteNet.Value > 0 && Veterans.Show ? Ratms.UI.Loc.T(Motes.Name(move.MoteNet.Value)) : null;
            nameTmp.text = mote == null ? DisplayName() : $"<size=68%>{mote}</size>\n{DisplayName()}";
            chip.color = dummy || move.TeamIndex.Value < 0 ? new Color(0.75f, 0.72f, 0.66f) : (Color)RatAppearance.ColorForTeam(move.TeamIndex.Value);

            float w = Mathf.Max(0.62f, tmp.GetPreferredValues(tmp.text).x + 0.2f);
            void Put(SpriteRenderer s, float x, float y, float ww, float hh) { s.transform.localPosition = new Vector3(x, y, 0f); s.transform.localScale = new Vector3(ww, hh, 1f); }
            Put(edge, 0f, 0f, w + 0.1f, 0.5f); Put(plate, 0f, 0.05f, w, 0.31f); Put(chip, 0f, -0.155f, w, 0.1f);
            tmp.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            nameTmp.rectTransform.sizeDelta = new Vector2(6f, 1f); nameTmp.transform.localPosition = new Vector3(0f, 0.25f + 0.5f, 0f);
            var size = nameTmp.GetPreferredValues(nameTmp.text);
            halfW = Mathf.Max(w + 0.1f, size.x) * 0.5f; tall = 0.5f + size.y;
        }

        /// <summary>Nombre que se muestra: el de la rata; si no tiene, el del jugador.</summary>
        private byte cachedMote;
        private string DisplayName()
        {
            var move = GetComponent<NetworkPlayerMovement>();
            if (move != null && move.IsTestDummy) return "Diana";
            if (move != null && !move.RatName.Value.IsEmpty) return move.RatName.Value.ToString();
            var netObj = GetComponent<NetworkObject>();
            return PlayerNameRegistry.GetName(netObj != null ? netObj.OwnerClientId : 0);
        }

        private static Color GetColorForHealth(int hp, int maxHp)
        {
            if (maxHp <= 0) return Color.white;
            float pct = (float)hp / maxHp;

            if (pct > 0.6f) return new Color(0.4f, 1f, 0.4f);   // verde
            if (pct > 0.3f) return new Color(1f, 0.95f, 0.3f);  // amarillo
            return new Color(1f, 0.3f, 0.3f);                   // rojo
        }
    }
}
