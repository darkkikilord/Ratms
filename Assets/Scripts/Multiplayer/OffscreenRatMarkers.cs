using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  FLECHITAS en el borde de la pantalla hacia las ratas que no se ven
    ///  (0.20), con el color de su equipo, su nombre y su vida. Discretas:
    ///  pequeñas y semitransparentes; la de la rata del turno late un poco.
    ///  En cámara libre, además, una línea muy tenue recuerda los controles.
    ///  Lo añade <see cref="CameraFollow"/> a la cámara.
    /// </summary>
    public class OffscreenRatMarkers : MonoBehaviour
    {
        private Camera cam;
        private Texture2D arrow;
        private GUIStyle label, hint;
        private float builtScale = -1f;
        private readonly System.Collections.Generic.List<Rect> labelRects = new();

        private static readonly System.Collections.Generic.List<NetworkPlayerMovement> all = new();
        // 0.95: "Nombre vida" de cada rata, rehecho solo cuando cambia su vida
        private static readonly System.Collections.Generic.Dictionary<ulong, (int hp, string text)> tags = new();
        private static string Tag(NetworkPlayerMovement m, int hp)
        {
            if (tags.TryGetValue(m.NetworkObjectId, out var t) && t.hp == hp) return t.text;
            string s = m.RatName.Value + " " + hp;
            tags[m.NetworkObjectId] = (hp, s);
            return s;
        }
        private static ulong sortTurn;
        private static Vector2 sortCam;
        private static System.Comparison<NetworkPlayerMovement> byTurnThenDistance;
        /// <summary>La rata del turno primero; luego, de la más cercana a la cámara a la más lejana.</summary>
        private static int ByTurnThenDistance(NetworkPlayerMovement a, NetworkPlayerMovement b)
        {
            bool ta = a != null && sortTurn == a.NetworkObjectId, tb = b != null && sortTurn == b.NetworkObjectId;
            if (ta != tb) return ta ? -1 : 1;
            float da = a != null ? ((Vector2)a.transform.position - sortCam).sqrMagnitude : float.MaxValue;
            float db = b != null ? ((Vector2)b.transform.position - sortCam).sqrMagnitude : float.MaxValue;
            return da.CompareTo(db);
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: OffscreenRatMarkers.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            GUI.depth = 10;   // por DEBAJO de menús y paneles (más profundidad = más al fondo)
            if (Event.current.type != EventType.Repaint) return;
            if (cam == null) cam = GetComponent<Camera>() != null ? GetComponent<Camera>() : Camera.main;
            if (cam == null) return;
            var tm = NetworkTurnManager.Instance;
            if (tm == null || tm.GameEnded.Value || Ratms.UI.PauseMenu.IsOpen) return;

            float scale = Mathf.Max(0.6f, Screen.height / 1080f) * Ratms.UI.Accessibility.HudScale;   // 0.96: modo tele
            Ensure(scale);
            float margin = 34f * scale;
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            // 0.31: con muchas ratas (hasta 40) los nombres del borde se montaban
            // unos encima de otros. La rata del turno va primero y luego las más
            // cercanas; un NOMBRE que pisaría a otro ya dibujado no se pone (la
            // flecha sí, para saber que por ahí hay alguien).
            labelRects.Clear();
            // 0.95: lista de ratas compartida y comparador guardado (antes, un array y una
            // función nuevos en cada llamada de dibujo: basura en cada fotograma)
            all.Clear();
            all.AddRange(NetworkPlayerMovement.All);
            sortTurn = tm.CurrentRatId.Value;
            sortCam = (Vector2)cam.transform.position;
            all.Sort(byTurnThenDistance ??= ByTurnThenDistance);
            foreach (var m in all)
            {
                if (m == null || !m.IsSpawned || m.IsTestDummy) continue;
                if (WeatherRules.FogHides(m)) continue;   // 0.30: perdidas en la niebla
                var h = m.GetComponent<NetworkHealth>();
                if (h == null || h.IsDead.Value) continue;
                Vector3 sp = cam.WorldToScreenPoint(h.BodyCenter);
                if (sp.z < 0f) continue;
                var gp = new Vector2(sp.x, Screen.height - sp.y);   // coordenadas de GUI (Y hacia abajo)
                if (gp.x > 0f && gp.x < Screen.width && gp.y > 0f && gp.y < Screen.height) continue;   // se ve: nada

                // Punto del borde en la dirección de la rata.
                Vector2 dir = (gp - center).normalized;
                float tx = dir.x != 0f ? ((dir.x > 0 ? Screen.width - margin : margin) - center.x) / dir.x : float.MaxValue;
                float ty = dir.y != 0f ? ((dir.y > 0 ? Screen.height - margin : margin) - center.y) / dir.y : float.MaxValue;
                Vector2 edge = center + dir * Mathf.Min(Mathf.Abs(tx), Mathf.Abs(ty));

                bool turn = tm.CurrentRatId.Value == m.NetworkObjectId;
                Color col = TurnHUD.TeamTextColor(m.TeamIndex.Value);
                col.a = turn ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f) : 0.7f;
                float size = (turn ? 26f : 20f) * scale;
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

                var prevM = GUI.matrix;
                var prevC = GUI.color;
                GUIUtility.RotateAroundPivot(ang, edge);
                GUI.color = col;
                GUI.DrawTexture(new Rect(edge.x - size * 0.5f, edge.y - size * 0.5f, size, size), arrow);
                GUI.matrix = prevM;

                // Nombre y vida, hacia dentro de la pantalla.
                Vector2 tp = edge - dir * (size + 26f * scale);
                var r = new Rect(tp.x - 90f * scale, tp.y - 12f * scale, 180f * scale, 24f * scale);
                bool overlaps = false;
                foreach (var o in labelRects) if (o.Overlaps(r)) { overlaps = true; break; }
                if (overlaps) { GUI.color = prevC; continue; }
                labelRects.Add(r);
                label.normal.textColor = new Color(0f, 0f, 0f, col.a * 0.8f);
                string tag = Tag(m, h.CurrentHealth.Value);
                GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), tag, label);
                label.normal.textColor = col;
                GUI.Label(r, tag, label);
                GUI.color = prevC;
            }

            // Recordatorio muy tenue en cámara libre.
            var follow = CameraFollow.Instance;
            if (follow != null && follow.FreeMode)
            {
                string t = Ratms.UI.Loc.T(follow.Overview ? "Vista general  ·  V o C: volver a tu rata" : "Cámara libre  ·  C: volver a tu rata  ·  V: vista general");
                // Bajo el panel del turno (abajo están las barras de vida)
                GUI.Label(new Rect(0f, 190f * scale, Screen.width, 24f * scale), t, hint);
            }
        }

        private void Ensure(float scale)
        {
            if (arrow == null)
            {
                const int n = 32;
                arrow = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        // Triángulo que apunta a la derecha (+X), con borde oscuro.
                        float fx = x / (float)(n - 1), fy = Mathf.Abs(y / (float)(n - 1) - 0.5f) * 2f;
                        bool inside = fy <= 1f - fx;
                        bool rim = inside && fy > 1f - fx - 0.16f;
                        arrow.SetPixel(x, y, inside ? (rim ? new Color(0.2f, 0.2f, 0.2f, 1f) : Color.white) : Color.clear);
                    }
                arrow.Apply();
            }
            if (Mathf.Approximately(builtScale, scale) && label != null) return;
            builtScale = scale;
            label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(15 * scale), fontStyle = FontStyle.Bold };
            if (Ratms.UI.TrenchGUI.Stencil != null) label.font = Ratms.UI.TrenchGUI.Stencil;
            hint = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(16 * scale) };
            if (Ratms.UI.TrenchGUI.Typewriter != null) hint.font = Ratms.UI.TrenchGUI.Typewriter;
            hint.normal.textColor = new Color(1f, 1f, 1f, 0.5f);
        }
    }
}
