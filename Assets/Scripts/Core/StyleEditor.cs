using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.99 — VESTIR A UNA RATA: las 11 ranuras de objetos (cabeza, cara, boca,
    ///  cuello, espalda, mano, ropa, calzado, cola, tatuaje y estampado), su color,
    ///  y las proporciones del cuerpo. Vista previa grande y andando, buscador,
    ///  al azar, copiar a todo el equipo y 3 conjuntos guardados. Ratón o mando.
    /// </summary>
    public class StyleEditor : MonoBehaviour
    {
        public System.Action OnClose;
        private int rat;
        private int tab;                 // 0..10 = ranuras · 11 = cuerpo
        private int page;
        private string search = "";
        private string notice;
        private float noticeUntil;
        private const int PerPage = 24;

        /// <summary>Para las pruebas: la ventana está abierta.</summary>
        public static bool IsOpen { get; private set; }

        public void Open(int ratSlot) { rat = ratSlot; tab = 0; page = 0; search = ""; IsOpen = true; enabled = true; }

        private void Close() { PlayerPrefs.Save(); IsOpen = false; enabled = false; OnClose?.Invoke(); Destroy(this); }

        private void Update()
        {
            Controls.BlockGameplayThisFrame();
            if (TrenchGUI.PadBack() || Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        private void Notice(string s) { notice = Loc.T(s); noticeUntil = Time.unscaledTime + 3f; }

        private void OnGUI()
        {
            GUI.depth = -25;
            TrenchGUI.Begin();
            TrenchGUI.Dim(0.65f);
            float W = Mathf.Min(1500f, TrenchGUI.VW - 20f), H = Mathf.Min(980f, TrenchGUI.VH - 20f);
            var r = new Rect((TrenchGUI.VW - W) * 0.5f, (TrenchGUI.VH - H) * 0.5f, W, H);
            TrenchGUI.Panel(r);
            string name = TeamProfile.RatName(rat);
            TrenchGUI.Title(new Rect(r.x, r.y + 12f, r.width, 50f), Loc.F("VESTIR A {0}", string.IsNullOrWhiteSpace(name) ? Loc.F("LA RATA {0}", rat + 1) : name.ToUpperInvariant()));

            var st = TeamProfile.Style(rat);
            ulong look = TeamProfile.Look(rat);
            if (look == 0) { look = RatLook.Random(new System.Random(rat * 977 + 3)).Pack(); }

            // ---------------- Vista previa ----------------
            float px = r.x + 30f, py = r.y + 80f, ps = 330f;
            GUI.DrawTexture(new Rect(px - 4f, py - 4f, ps + 8f, ps + 8f), Texture2D.blackTexture);
            var walk = RatAppearance.WalkFrames(look, RatAppearance.ColorForTeam(0), st);
            var spr = walk[(int)(Time.unscaledTime * 6f) % walk.Length];
            DrawSprite(new Rect(px, py, ps, ps), spr);
            TrenchGUI.Small(new Rect(px, py + ps + 10f, ps, 26f), Loc.F("{0} objetos en el catálogo", Cosmetics.Total));

            // Botones de abajo a la izquierda
            float bx = px, by = py + ps + 46f, bw = ps;
            if (TrenchGUI.Button(new Rect(bx, by, bw * 0.49f, 46f), "Al azar")) { TeamProfile.SetStyle(rat, RatStyle.Random(new System.Random())); }
            if (TrenchGUI.Button(new Rect(bx + bw * 0.51f, by, bw * 0.49f, 46f), "Quitar todo")) TeamProfile.SetStyle(rat, RatStyle.None);
            by += 54f;
            if (TrenchGUI.Button(new Rect(bx, by, bw, 46f), "Copiar a todo el equipo"))
            {
                for (int i = 0; i < TeamProfile.Slots; i++) TeamProfile.SetStyle(i, st);
                Notice("¡Todo el equipo va igual!");
            }
            by += 54f;
            TrenchGUI.Small(new Rect(bx, by, bw, 26f), "Conjuntos guardados");
            by += 28f;
            for (int k = 0; k < 3; k++)
            {
                string key = $"style_preset_{k}";
                bool has = PlayerPrefs.HasKey(key);
                if (TrenchGUI.Button(new Rect(bx + k * (bw / 3f), by, bw / 3f - 6f, 42f), Loc.F("Guardar {0}", k + 1)))
                {
                    var (a, b, c) = st.Pack();
                    PlayerPrefs.SetString(key, $"{a},{b},{c}");
                    Notice("Conjunto guardado");
                }
                GUI.enabled = has;
                if (TrenchGUI.Button(new Rect(bx + k * (bw / 3f), by + 48f, bw / 3f - 6f, 42f), Loc.F("Poner {0}", k + 1)))
                {
                    var p = PlayerPrefs.GetString(key, "").Split(',');
                    if (p.Length == 3 && ulong.TryParse(p[0], out var a) && ulong.TryParse(p[1], out var b) && ulong.TryParse(p[2], out var c))
                        TeamProfile.SetStyle(rat, RatStyle.Unpack(a, b, c));
                }
                GUI.enabled = true;
            }

            // ---------------- Pestañas ----------------
            float rx = px + ps + 40f, rw = r.xMax - 30f - rx;
            int tabs = RatStyle.SlotCount + 1;
            float tw = rw / 6f;
            for (int t = 0; t < tabs; t++)
            {
                string label = t < RatStyle.SlotCount ? Cosmetics.SlotName((RatStyle.Slot)t) : "Cuerpo";
                var tr = new Rect(rx + (t % 6) * tw, r.y + 80f + (t / 6) * 50f, tw - 6f, 44f);
                if (TrenchGUI.Button(tr, label, t == tab)) { tab = t; page = 0; search = ""; }
            }
            float y = r.y + 190f;

            if (tab == RatStyle.SlotCount) DrawBodyTab(ref st, rx, y, rw);
            else DrawSlotTab(ref st, (RatStyle.Slot)tab, rx, y, rw, r.yMax - 90f - y);

            // ---------------- Listo ----------------
            if (Time.unscaledTime < noticeUntil && notice != null)
            {
                var c0 = GUI.color; GUI.color = new Color(1f, 0.85f, 0.45f);
                TrenchGUI.Small(new Rect(rx, r.yMax - 70f, rw - 300f, 30f), notice);
                GUI.color = c0;
            }
            if (TrenchGUI.Button(new Rect(r.xMax - 310f, r.yMax - 76f, 280f, 56f), "Listo", big: true)) Close();
            TrenchGUI.End();
        }

        private void DrawSlotTab(ref RatStyle st, RatStyle.Slot slot, float x, float y, float w, float h)
        {
            var items = Cosmetics.Of(slot);
            // Buscador
            search = TrenchGUI.Field(new Rect(x, y, w * 0.5f, 40f), search, 24, "Buscar…");
            // Lista filtrada (0 = "Nada")
            var list = new System.Collections.Generic.List<int> { 0 };
            for (int i = 0; i < items.Length; i++)
                if (search.Length == 0 || Loc.T(items[i].name).ToLowerInvariant().Contains(search.ToLowerInvariant())) list.Add(i + 1);
            int pages = Mathf.Max(1, Mathf.CeilToInt(list.Count / (float)PerPage));
            page = Mathf.Clamp(page, 0, pages - 1);
            if (TrenchGUI.Button(new Rect(x + w * 0.52f, y, 60f, 40f), "◀")) page = (page - 1 + pages) % pages;
            TrenchGUI.Small(new Rect(x + w * 0.52f + 66f, y + 6f, 140f, 30f), Loc.F("Página {0}/{1}", page + 1, pages));
            if (TrenchGUI.Button(new Rect(x + w * 0.52f + 200f, y, 60f, 40f), "▶")) page = (page + 1) % pages;
            y += 50f;

            int cur = st.Item(slot);
            const int cols = 4;
            float cw = w / cols, chh = 44f;
            for (int k = 0; k < PerPage; k++)
            {
                int li = page * PerPage + k;
                if (li >= list.Count) break;
                int idx = list[li];
                bool unlocked = Cosmetics.Unlocked(slot, idx);
                string label = idx == 0 ? "Nada" : Cosmetics.NameOf(slot, idx);
                if (!unlocked) label = Loc.T(label) + " (?)";
                var br = new Rect(x + (k % cols) * cw, y + (k / cols) * (chh + 6f), cw - 6f, chh);
                var c0 = GUI.color;
                if (!unlocked) GUI.color = new Color(1f, 1f, 1f, 0.45f);
                if (TrenchGUI.Button(br, label, idx == cur))
                {
                    if (unlocked) { st.SetItem(slot, (byte)idx); TeamProfile.SetStyle(rat, st); }
                    else if (Cosmetics.Get(slot, idx) is Cosmetics.Item it) Notice(Loc.F("Se desbloquea con el logro «{0}»", Loc.T(AchievementName(it.unlock))));
                }
                GUI.color = c0;
            }
            y += Mathf.Ceil(PerPage / (float)cols) * (chh + 6f) + 10f;

            // Colores
            TrenchGUI.Small(new Rect(x, y, w, 26f), slot == RatStyle.Slot.Outfit ? "Color principal" : "Color");
            y += 28f;
            byte col = DrawPalette(new Rect(x, y, w, 34f), st.Color(slot), "pal" + (int)slot);
            if (col != st.Color(slot)) { st.SetColor(slot, col); TeamProfile.SetStyle(rat, st); }
            if (slot == RatStyle.Slot.Outfit)
            {
                y += 42f;
                TrenchGUI.Small(new Rect(x, y, w, 26f), "Segundo color (rayas, cuadros, detalles…)");
                y += 28f;
                byte c2 = DrawPalette(new Rect(x, y, w, 34f), st.outfit2Col, "pal2");
                if (c2 != st.outfit2Col) { st.outfit2Col = c2; TeamProfile.SetStyle(rat, st); }
            }
        }

        private void DrawBodyTab(ref RatStyle st, float x, float y, float w)
        {
            string Size(byte v) => v == 3 ? Loc.T("normal") : v < 3 ? new string('−', 3 - v) : new string('+', v - 3);
            byte Step(string label, byte v, float yy)
            {
                int s = TrenchGUI.Stepper(new Rect(x, yy, w * 0.7f, 46f), label, Size(v), 260f);
                return (byte)Mathf.Clamp(v + s, 0, 6);
            }
            var before = st;
            st.headSize = Step("Cabeza", st.headSize, y);
            st.bellySize = Step("Barriga", st.bellySize, y + 60f);
            st.legSize = Step("Patas", st.legSize, y + 120f);
            st.tailSize = Step("Cola", st.tailSize, y + 180f);
            if (st.headSize != before.headSize || st.bellySize != before.bellySize || st.legSize != before.legSize || st.tailSize != before.tailSize)
                TeamProfile.SetStyle(rat, st);
            TrenchGUI.Small(new Rect(x, y + 250f, w, 60f), "Las proporciones solo cambian el dibujo: el tamaño del blanco depende del tipo de cuerpo.");
        }

        /// <summary>Fila de 32 colores; devuelve el elegido.</summary>
        private static byte DrawPalette(Rect r, byte current, string key)
        {
            int n = RatStyle.Palette.Length;
            float sw = r.width / n;
            byte result = current;
            for (int i = 0; i < n; i++)
            {
                var cr = new Rect(r.x + i * sw, r.y, sw - 3f, r.height);
                bool hit = TrenchGUI.NavItem(cr, key + i, out bool focused) | GUI.Button(cr, GUIContent.none, GUIStyle.none);
                if (Event.current.type == EventType.Repaint)
                {
                    var c = GUI.color;
                    if (i == current || focused) { GUI.color = i == current ? TrenchGUI.Gold : Color.white; GUI.DrawTexture(new Rect(cr.x - 3f, cr.y - 3f, cr.width + 6f, cr.height + 6f), Texture2D.whiteTexture); }
                    GUI.color = RatStyle.Palette[i];
                    GUI.DrawTexture(cr, Texture2D.whiteTexture);
                    GUI.color = c;
                }
                if (hit) result = (byte)i;
            }
            return result;
        }

        private static void DrawSprite(Rect r, Sprite spr)
        {
            if (spr == null) return;
            var tr = spr.textureRect;
            GUI.DrawTextureWithTexCoords(r, spr.texture, new Rect(tr.x / spr.texture.width, tr.y / spr.texture.height, tr.width / spr.texture.width, tr.height / spr.texture.height));
        }

        private static string AchievementName(string id)
        {
            foreach (var a in Career.All) if (a.id == id) return a.name;
            return id;
        }
    }
}
