using Ratms.UI;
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
            var panel = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.225f, w, h);   // debajo del panel del turno y de «Arma:»
            // 0.99.20: como los demás carteles (crema, tinta y rojo)
            GUI.color = Color.white;
            Flat.Fill(new Rect(panel.x + 4f * s, panel.y + 5f * s, panel.width, panel.height), new Color(0.05f, 0.04f, 0.08f, 0.35f));
            Flat.Fill(panel, Flat.Cream);
            Flat.Fill(new Rect(panel.x, panel.y, panel.width, 7f * s), Flat.Red);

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
                GUI.BeginClip(panel); r.position -= panel.position;   // las de los lados entran y salen por el borde
                if (center) Flat.Fill(new Rect(r.x - 5f * s, r.y - 5f * s, r.width + 10f * s, r.height + 10f * s), Flat.Red);
                Flat.Fill(r, center ? Flat.Yellow : Flat.Sand);
                var icon = WeaponsMenuUI.IconOf(pool[idx]);
                if (icon != null) DrawSprite(new Rect(r.x + 8f * s, r.y + 8f * s, r.width - 16f * s, r.height - 16f * s), icon);
                GUI.EndClip();
            }
            GUI.color = Color.white;

            string label = k >= 1f ? WeaponsMenuUI.ShortName(result).ToUpperInvariant() + "  ·  " + Ratms.UI.Loc.T("¡TODAS A LA VEZ!") : Ratms.UI.Loc.T("¡CAJA MISTERIOSA!");
            float was = Flat.S; Flat.S = 1f;
            Flat.Txt(new Rect(panel.x + 14f * s, panel.yMax - 62f * s, panel.width - 28f * s, 54f * s), label, Flat.Heavy, Mathf.RoundToInt(38 * s), k >= 1f ? Flat.Red : Flat.Ink, TextAnchor.MiddleCenter);
            Flat.S = was;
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
