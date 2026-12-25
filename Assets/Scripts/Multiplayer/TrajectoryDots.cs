using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.24 — EL PARTE DE GUERRA (el apuntado que eligió Lucy): bloques gordos que se llenan de rojo al cargar, el
    ///  ángulo y la fuerza en números, una cruz donde va a caer y un cartelito con lo que opina el general del tiro.
    ///  La cuenta lleva el viento de cada arma, así que la cruz no miente: ahí da (o ahí da el primer bote).
    ///
    ///  Los bloques viven en el MUNDO (sin padre) para no heredar la escala diminuta del arma, y se destruyen con ella.
    ///  API: Show(fuerza, dirección, viento, cuánto lleva cargado de 0 a 1, o -1 si solo apunta) · Hide().
    /// </summary>
    public class TrajectoryDots : MonoBehaviour
    {
        [Header("Origen")]
        [Tooltip("Desde qué Transform calcular la parábola (normalmente la punta del arma).")]
        public Transform firePoint;

        private const int Blocks = 46, Steps = 170; private const float Dt = 0.035f;
        /// <summary>Pruebas: dónde dice que cae, si dice algo y qué.</summary>
        public static Vector2 TestLanding; public static bool TestLands; public static string TestPhrase = "";

        private readonly List<SpriteRenderer> blocks = new(); private SpriteRenderer cross; private readonly List<Vector2> path = new(Steps + 1);
        private readonly RaycastHit2D[] segmentHits = new RaycastHit2D[6];
        private Transform ownerRoot; private NetworkHealth ownerHealth; private NetworkPlayerMovement ownerMove;
        private float force, wind, charge = -1f, phraseAt, angle; private Vector2 dir = Vector2.right, start; private bool visible, lands; private Vector2 land;
        private string phrase = ""; private bool phraseRed; private int phraseSeed;

        private void Awake()
        {
            if (firePoint == null)   // todas las armas comparten la salida de disparo
            {
                var bazooka = GetComponentInParent<NetworkBazooka>(); if (bazooka == null) bazooka = GetComponentInChildren<NetworkBazooka>(includeInactive: true);
                if (bazooka != null) firePoint = bazooka.FirePoint;
            }
            for (int i = 0; i < Blocks; i++) { var b = GadgetArt.New($"Parte_{i}", GadgetArt.AimBlock(false), 1000, lit: false); b.gameObject.SetActive(false); blocks.Add(b); }
            cross = GadgetArt.New("Parte_cruz", GadgetArt.AimCross(), 1001, lit: false); cross.gameObject.SetActive(false);
        }
        private void OnDestroy() { foreach (var b in blocks) if (b != null) Destroy(b.gameObject); if (cross != null) Destroy(cross.gameObject); }
        private void OnDisable() => Hide();

        public void Show(float f, Vector2 d, float windFactor, float charge01 = -1f)
        {
            if (charge01 >= 0f && charge < 0f) { phraseSeed++; phrase = ""; phraseAt = 0f; }
            visible = true; force = Mathf.Max(0.01f, f); dir = d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right; wind = windFactor; charge = charge01;
        }
        public void Hide()
        {
            if (visible) { TestLands = false; TestPhrase = ""; } visible = lands = false; charge = -1f;
            foreach (var b in blocks) if (b != null && b.gameObject.activeSelf) b.gameObject.SetActive(false); if (cross != null) cross.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: TrajectoryDots.LateUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (!visible || firePoint == null) return;
            if (ownerRoot == null)
            {
                var no = GetComponentInParent<Unity.Netcode.NetworkObject>(); ownerRoot = no != null ? no.transform : transform.root;
                ownerHealth = ownerRoot.GetComponent<NetworkHealth>(); ownerMove = ownerRoot.GetComponent<NetworkPlayerMovement>();
            }
            Fly(out var victim);
            bool blind = ownerHealth != null && ownerHealth.HeadHurt, charging = charge >= 0f;   // TUERTA: solo ve el principio
            angle = Mathf.Atan2(dir.y, Mathf.Abs(dir.x)) * Mathf.Rad2Deg;

            // Bloques a la misma distancia unos de otros; en los tiros largos, más separados
            float total = 0f; for (int i = 1; i < path.Count; i++) total += Vector2.Distance(path[i - 1], path[i]);
            float gap = Mathf.Max(0.5f, total / (Blocks - 1)), next = 0.3f, run = 0f, end = total - (lands ? 0.3f : 0f); int n = 0;
            for (int i = 1; i < path.Count && n < Blocks; i++)
            {
                Vector2 a = path[i - 1], b = path[i]; float len = Vector2.Distance(a, b); if (len < 1e-5f) continue;
                while (next <= run + len && next <= end && n < (blind ? 3 : Blocks))
                {
                    float u = next / Mathf.Max(0.01f, total); bool full = charging && u < charge; var sr = blocks[n++];
                    if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
                    sr.sprite = GadgetArt.AimBlock(full); sr.color = new Color(1f, 1f, 1f, charging ? 1f : 0.85f);
                    sr.transform.SetPositionAndRotation(Vector2.Lerp(a, b, (next - run) / len), Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg));
                    sr.transform.localScale = Vector3.one * ((full ? 1.12f + 0.12f * Mathf.Sin(Time.time * 18f - n) * charge : Mathf.Lerp(0.86f, 0.62f, u)) * (blind ? 0.8f : 1f)); next += gap;
                }
                run += len;
            }
            for (int i = n; i < Blocks; i++) if (blocks[i].gameObject.activeSelf) blocks[i].gameObject.SetActive(false);

            bool mark = lands && !blind; if (cross.gameObject.activeSelf != mark) cross.gameObject.SetActive(mark);
            if (mark) { cross.transform.position = land; cross.transform.localScale = Vector3.one * (charging ? 0.78f + 0.12f * charge + (victim != null ? 0.12f * Mathf.Sin(Time.time * 14f) : 0f) : 0.55f); cross.color = new Color(1f, 1f, 1f, charging ? 1f : 0.6f); }
            if (charging && !blind) Opine(victim); else { phrase = ""; }
            TestLanding = land; TestLands = lands; TestPhrase = phrase;
        }

        /// <summary>El vuelo, con el viento del arma, hasta lo primero que toque.</summary>
        private void Fly(out NetworkHealth victim)
        {
            victim = null; lands = false; path.Clear(); start = firePoint.position; Vector2 p = start, v = dir * force, g = new(NetworkTurnManager.WindAcceleration * wind, Physics2D.gravity.y); path.Add(p);
            var sea = Ratms.World.WaterDeathZone.Current; float bottom = sea != null ? sea.SurfaceY : start.y - 40f;
            for (int i = 0; i < Steps; i++)
            {
                Vector2 q = p + v * Dt + g * (0.5f * Dt * Dt); v += g * Dt;
                if (Blocked(p, q, out var hit)) { path.Add(hit.point); land = hit.point; lands = true; victim = hit.collider.GetComponentInParent<NetworkHealth>(); return; }
                path.Add(q); p = q; if (p.y < bottom) { land = p; lands = sea != null; return; }
            }
        }
        private bool Blocked(Vector2 a, Vector2 b, out RaycastHit2D hit)
        {
            var filter = new ContactFilter2D(); filter.NoFilter(); filter.useTriggers = false; hit = default;
            int n = Physics2D.Linecast(a, b, filter, segmentHits);
            for (int k = 0; k < n; k++) { var c = segmentHits[k].collider; if (c == null || c.isTrigger || ownerRoot != null && c.transform.IsChildOf(ownerRoot)) continue; hit = segmentHits[k]; return true; }
            return false;
        }

        // ================================================================= el general opina
        private static readonly string[] Bury = { "ENTIERRO AQUÍ", "RESERVA DE NICHO", "QUE AVISEN A SU MADRE" }, Own = { "ESA ES DE LAS NUESTRAS", "FUEGO AMIGO, DICE" }, Near = { "CASI, GENERAL", "SUSTO GARANTIZADO" }, Suicide = { "ESTO ES SUICIDIO", "ADIÓS, MUNDO CRUEL" },
            Short = { "CORTO, COMO SIEMPRE", "MÁS BRÍO, SOLDADO" }, Far = { "MATA A UNA VACA", "SE HA PASADO TRES PUEBLOS" }, Sea = { "A DAR DE COMER A LOS PECES", "TOCADO Y HUNDIDO, PERO TÚ" }, Away = { "ESO YA ES OTRO PAÍS", "CORREO INTERNACIONAL" }, Nobody = { "AQUÍ NO HAY NADIE", "GUERRA A LAS PIEDRAS" };
        /// <summary>Todas (para comprobar que están traducidas).</summary>
        public static IEnumerable<string> AllPhrases() { foreach (var a in new[] { Bury, Own, Near, Suicide, Short, Far, Sea, Away, Nobody }) foreach (var s in a) yield return s; }

        private void Opine(NetworkHealth victim)
        {
            if (Time.time < phraseAt) return;   // que dé tiempo a leerlo mientras carga
            string[] say; bool red = false; Vector2 me = ownerHealth != null ? ownerHealth.BodyCenter : start; int team = ownerMove != null ? ownerMove.TeamIndex.Value : -1;
            var sea = Ratms.World.WaterDeathZone.Current; var t = Ratms.World.DestructibleTerrain.First; NetworkHealth foe = null; float best = 1e9f, near = 1e9f;
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || m.Health == null || m == ownerMove || m.Health.IsDead.Value || !m.gameObject.activeInHierarchy || m.TeamIndex.Value == team) continue;
                float dx = (m.Health.BodyCenter.x - me.x) * Mathf.Sign(dir.x); near = Mathf.Min(near, Vector2.Distance(m.Health.BodyCenter, land)); if (dx > 0f && dx < best) { best = dx; foe = m.Health; }
            }
            bool outside = !lands || t != null && (land.x < t.transform.position.x || land.x > t.transform.position.x + t.WorldSize.x);
            if (outside) say = Away;
            else if (victim != null && !victim.IsDead.Value) { bool ours = victim.TryGetComponent<NetworkPlayerMovement>(out var vm) && vm.TeamIndex.Value == team; say = ours ? Own : Bury; red = !ours; }
            else if (Vector2.Distance(land, me) < 1.5f) say = Suicide;
            else if (near < 1.3f) say = Near;
            else if (sea != null && land.y < sea.SurfaceY + 0.1f) say = Sea;
            else if (foe == null) say = Nobody;
            else say = Mathf.Abs(land.x - me.x) < best ? Short : Far;
            string s = say[phraseSeed % say.Length]; if (s == phrase) return; phrase = s; phraseRed = red; phraseAt = Time.time + 0.22f;
        }

        private static GUIStyle letters; private static readonly Color Ink = new Color32(23, 17, 15, 255), Cream = new Color32(255, 250, 240, 255), Red = new Color32(210, 58, 44, 255);
        private void OnGUI()
        {
            if (!visible || Event.current.type != EventType.Repaint || Camera.main == null || firePoint == null) return;
            letters ??= new GUIStyle(); letters.font = Ratms.UI.Flat.Heavy.font; letters.alignment = TextAnchor.MiddleCenter; letters.clipping = TextClipping.Overflow;
            var cam = Camera.main; float s = Mathf.Max(0.6f, Screen.height / 1080f); Vector2 me = ownerHealth != null ? ownerHealth.BodyCenter : start; Vector3 at = cam.WorldToScreenPoint(me + new Vector2(-Mathf.Sign(dir.x) * 1.05f, 0.3f));
            Vector2 a = new(at.x, Screen.height - at.y); Outlined(a, Mathf.RoundToInt(angle) + "°", 34f * s, Cream);
            if (charge >= 0f) Outlined(a + Vector2.down * (42f + 8f * charge) * s, Mathf.RoundToInt(charge * 100f).ToString(), (38f + 18f * charge) * s, charge > 0.9f ? Red : Cream);
            if (phrase.Length == 0) return;
            string say = Ratms.UI.Loc.T(phrase); letters.fontSize = Mathf.RoundToInt(22f * s); var size = letters.CalcSize(new GUIContent(say)); float w = size.x + 18f * s, h = 32f * s;
            Vector3 l = cam.WorldToScreenPoint(land); Vector2 c = new(Mathf.Clamp(l.x, w * 0.5f + 8f, Screen.width - w * 0.5f - 8f), Mathf.Clamp(Screen.height - l.y + 40f * s, h, Screen.height - 150f * s));
            var was = GUI.matrix; GUIUtility.RotateAroundPivot(-2.5f, c); Box(new Rect(c.x - w * 0.5f - 3f * s, c.y - h * 0.5f - 3f * s, w + 6f * s, h + 6f * s), Ink); Box(new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h), phraseRed ? Red : Cream);
            letters.normal.textColor = phraseRed ? Cream : Ink; GUI.Label(new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h), say, letters); GUI.matrix = was;
        }
        private static void Box(Rect r, Color c) { var k = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = k; }
        private static void Outlined(Vector2 at, string t, float size, Color c)
        {
            letters.fontSize = Mathf.RoundToInt(size); float o = Mathf.Max(1.5f, size * 0.09f); var r = new Rect(at.x - 100f, at.y - 40f, 200f, 80f); letters.normal.textColor = Ink;
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; GUI.Label(new Rect(r.x + Mathf.Cos(a) * o, r.y + Mathf.Sin(a) * o, r.width, r.height), t, letters); }
            letters.normal.textColor = c; GUI.Label(r, t, letters);
        }
    }
}
