using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — RULETA DE LA CAJA MISTERIOSA. Una tira de iconos de armas que
    ///  pasa a toda velocidad arriba de la pantalla, frena y se para en la que
    ///  ha tocado (el servidor ya la ha elegido: todos ven lo mismo). Cada icono
    ///  que pasa hace "tic"; al pararse, "¡ding!" y el nombre en grande.
    ///  Solo dibujo (IMGUI), local.
    /// </summary>
    public class MysteryRoulette : MonoBehaviour
    {
        private static MysteryRoulette instance;
        private W result;
        private W[] pool;
        private float start, spin;
        private int lastTick = -1;
        private bool dinged;

        public static void Show(W result, W[] pool, float seconds)
        {
            if (instance == null) instance = new GameObject("RuletaMisteriosa").AddComponent<MysteryRoulette>();
            instance.result = result;
            instance.pool = pool;
            instance.start = Time.unscaledTime;
            instance.spin = seconds;
            instance.lastTick = -1;
            instance.dinged = false;
            instance.enabled = true;
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: MysteryRoulette.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (pool == null || pool.Length == 0) return;
            float t = Time.unscaledTime - start;
            if (t > spin + 2.2f) { enabled = false; return; }

            float s = Mathf.Max(0.6f, Screen.height / 1080f);
            float tile = 86f * s, gap = 10f * s;
            float w = tile * 5f + gap * 4f + 40f * s, h = tile + 90f * s;
            var panel = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.16f, w, h);
            GUI.color = new Color(0.15f, 0.08f, 0.2f, 0.92f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.8f, 0.3f, 1f);
            GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 4f * s), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(panel.x, panel.yMax - 4f * s, panel.width, 4f * s), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // Posición de la tira: rápida al principio y frenando (ease-out) hasta caer en el resultado.
            int resultIdx = System.Array.IndexOf(pool, result);
            if (resultIdx < 0) resultIdx = 0;
            float k = Mathf.Clamp01(t / spin);
            float eased = 1f - Mathf.Pow(1f - k, 3f);
            float total = pool.Length * 6 + resultIdx;          // vueltas y luego la buena
            float pos = eased * total;
            int tick = Mathf.FloorToInt(pos);
            if (tick != lastTick && k < 1f) { lastTick = tick; Sfx.Play(Sfx.Id.Tick, 0.5f, 0.1f); }
            if (k >= 1f && !dinged) { dinged = true; Sfx.Play(Sfx.Id.Ding, 1f); Sfx.Play(Sfx.Id.Choir, 0.4f); }

            float frac = pos - tick;
            float cx = panel.center.x, cy = panel.y + 20f * s + tile * 0.5f;
            for (int i = -3; i <= 3; i++)
            {
                int idx = ((tick + i) % pool.Length + pool.Length) % pool.Length;
                float x = cx + (i - frac) * (tile + gap);
                var r = new Rect(x - tile * 0.5f, cy - tile * 0.5f, tile, tile);
                if (r.xMax < panel.x + 6f || r.x > panel.xMax - 6f) continue;
                bool center = Mathf.Abs(i - frac) < 0.5f;
                GUI.color = center ? new Color(1f, 0.85f, 0.35f, 1f) : new Color(0.3f, 0.22f, 0.35f, 1f);
                GUI.DrawTexture(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), Texture2D.whiteTexture);
                GUI.color = new Color(0.12f, 0.1f, 0.14f, 1f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                var icon = WeaponsMenuUI.IconOf(pool[idx]);
                if (icon != null) DrawSprite(new Rect(r.x + 8f * s, r.y + 8f * s, r.width - 16f * s, r.height - 16f * s), icon);
            }
            GUI.color = Color.white;

            var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(30 * s), fontStyle = FontStyle.Bold };
            st.normal.textColor = k >= 1f ? new Color(1f, 0.9f, 0.4f) : new Color(0.85f, 0.75f, 1f);
            string label = k >= 1f ? WeaponsMenuUI.ShortName(result).ToUpperInvariant() + "  ·  " + Ratms.UI.Loc.T("¡TODAS A LA VEZ!") : Ratms.UI.Loc.T("¡CAJA MISTERIOSA!");
            GUI.Label(new Rect(panel.x, panel.yMax - 58f * s, panel.width, 50f * s), label, st);
        }

        private static void DrawSprite(Rect r, Sprite sp)
        {
            var tex = sp.texture;
            var tr = sp.textureRect;
            float aspect = tr.width / tr.height;
            Rect fit = r;
            if (aspect > 1f) { float hh = r.width / aspect; fit = new Rect(r.x, r.center.y - hh * 0.5f, r.width, hh); }
            else { float ww = r.height * aspect; fit = new Rect(r.center.x - ww * 0.5f, r.y, ww, r.height); }
            GUI.DrawTextureWithTexCoords(fit, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }
    }
}
