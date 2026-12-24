using System;
using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.99.7 — PERSONALIZACIÓN «Primera línea»: a la izquierda, la rata en grande sobre el
    ///  prado, el nombre del equipo y las cuatro ratas; a la derecha, la ropa CON DIBUJO (cada
    ///  casilla es tu rata con esa prenda puesta), los colores y los conjuntos.
    ///  Junta lo que antes eran dos ventanas (Mi equipo y Vestir). Ratón o mando.
    ///  Se guarda en <see cref="TeamProfile"/>.
    /// </summary>
    public class TeamEditor : MonoBehaviour
    {
        public Action OnClose;
        /// <summary>0.99.4: desde el menú principal se llama «PERSONALIZACIÓN».</summary>
        public string Title = "MI EQUIPO";

        public const int BodyTab = RatStyle.SlotCount;
        private const int Cols = 6, Rows = 3, PerPage = Cols * Rows;

        private static readonly Color32 Cream = new(255, 250, 240, 255), Sand = new(235, 228, 210, 255), SandHi = new(246, 240, 224, 255),
                                        Ink = new(27, 26, 36, 255), Soft = new(110, 104, 100, 255), Red = new(216, 52, 43, 255), RedHi = new(236, 78, 62, 255), Yellow = new(255, 210, 63, 255);

        private static readonly System.Random rng = new();
        private static readonly ulong[] ghost = new ulong[TeamProfile.Slots];   // la que se enseña cuando sale al azar
        private int rat, tab, page;
        private bool second, saving;      // segundo color de la ropa · eligiendo dónde guardar
        private string search = "", notice;
        private float noticeUntil, walkUntil;
        private float s = 1f, VW, VH;     // escala y tamaño de la pantalla en unidades del diseño (1080 de alto)

        /// <summary>Para las pruebas: rata y pestaña.</summary>
        public void Show(int ratSlot, int tabIndex) { rat = ratSlot; SetTab(tabIndex); }
        /// <summary>Para las pruebas: miniaturas dibujadas.</summary>
        public int ThumbsReady => thumbs.Count;

        private void OnEnable() { saving = false; notice = null; }
        private void OnDisable() { DropThumbs(); }
        private void OnDestroy()
        {
            DropThumbs();
            if (meadow != null) Destroy(meadow);
            if (iconTex != null) Destroy(iconTex);
        }

        private void SetTab(int t)
        {
            if (t != tab) { DropThumbs(); page = 0; search = ""; second = false; }
            tab = t; saving = false;
        }

        private void Notice(string t) { notice = Loc.T(t); noticeUntil = Time.unscaledTime + 3.5f; }

        private ulong LookOf(int i)
        {
            ulong l = TeamProfile.Look(i);
            if (l != 0) return l;
            if (ghost[i] == 0) ghost[i] = RatLook.Random(rng).Pack();
            return ghost[i];
        }

        private void SetStyle(RatStyle st) { TeamProfile.SetStyle(rat, st); walkUntil = Time.unscaledTime + 1.4f; }
        private void SetLook(RatLook l) { TeamProfile.SetLook(rat, l.Pack()); walkUntil = Time.unscaledTime + 1.4f; }

        // ==============================================================
        //  MINIATURAS: tu rata con cada prenda (pocas por fotograma)
        // ==============================================================
        private struct Thumb { public string sig; public Sprite spr; public RectInt box; }
        private readonly Dictionary<int, Thumb> thumbs = new();
        private readonly List<int> list = new();
        private readonly System.Diagnostics.Stopwatch watch = new();

        private void DropThumbs()
        {
            foreach (var t in thumbs.Values) Free(t);
            thumbs.Clear();
        }
        private static void Free(Thumb t) { if (t.spr != null) { Destroy(t.spr.texture); Destroy(t.spr); } }

        private static bool HeadSlot(int t) => t is (int)RatStyle.Slot.Hat or (int)RatStyle.Slot.Face or (int)RatStyle.Slot.Mouth or (int)RatStyle.Slot.Neck;

        private void Filter()
        {
            list.Clear();
            var items = Cosmetics.Of((RatStyle.Slot)tab);
            string want = search.Trim().ToLowerInvariant();
            if (want.Length == 0) list.Add(0);
            for (int i = 0; i < items.Length; i++)
                if (want.Length == 0 || Loc.T(items[i].name).ToLowerInvariant().Contains(want)) list.Add(i + 1);
        }
        private int Pages => Mathf.Max(1, Mathf.CeilToInt(list.Count / (float)PerPage));

        private void Update()
        {
            Controls.BlockGameplayThisFrame();
            if (tab >= RatStyle.SlotCount) return;
            var slot = (RatStyle.Slot)tab;
            Filter();
            page = Mathf.Clamp(page, 0, Pages - 1);
            var st = TeamProfile.Style(rat);
            ulong look = LookOf(rat);
            var bare = st; bare.SetItem(slot, 0);
            string sig = look + "/" + bare.Pack() + "/" + st.Color(slot) + "/" + st.outfit2Col;
            watch.Restart();
            for (int k = page * PerPage; k < Mathf.Min(list.Count, (page + 1) * PerPage) && watch.ElapsedMilliseconds < 5; k++)
            {
                int idx = list[k];
                if (thumbs.TryGetValue(idx, out var old)) { if (old.sig == sig) continue; Free(old); }
                var one = st; one.SetItem(slot, (byte)idx);
                var spr = RatAppearance.Thumb(look, RatAppearance.ColorForTeam(0), one);
                thumbs[idx] = new Thumb { sig = sig, spr = spr, box = Opaque(spr) };
            }
        }

        private static RectInt Opaque(Sprite spr)
        {
            var px = spr.texture.GetPixels32(); int w = spr.texture.width, h = spr.texture.height, x0 = w, y0 = h, x1 = 0, y1 = 0;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[y * w + x].a > 40) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            return x1 < x0 ? new RectInt(0, 0, w, h) : new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        // ==============================================================
        //  DIBUJO
        // ==============================================================
        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: TeamEditor.OnGUI");
            GUI.depth = -25;
            TrenchGUI.Begin();
            TrenchGUI.Dim(0f);      // lo de detrás no se puede elegir con el mando
            TrenchGUI.End();
            var keep = GUI.matrix;
            s = Mathf.Min(Screen.height / 1080f, Screen.width / 1440f);
            VW = Screen.width / s; VH = Screen.height / s;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            MakeStyles();

            float pw = Mathf.Clamp(VW * 0.5f, 800f, 960f), left = VW - pw;
            var st = TeamProfile.Style(rat);
            ulong look = LookOf(rat);
            DrawLeft(left, look, st);
            Fill(new Rect(left, 0f, pw, VH), Cream);
            DrawRight(new Rect(left + 48f, 0f, pw - 96f, VH), look, st);

            bool esc = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape;
            if (esc || TrenchGUI.PadBack())
            {
                if (esc) Event.current.Use();
                if (saving) saving = false; else Leave();
            }
            GUI.matrix = keep;
        }

        private void Leave() { PlayerPrefs.Save(); OnClose?.Invoke(); }

        // ---------------------------------------------------------------- izquierda
        private Texture2D meadow, iconTex;
        private string iconSig;

        private void DrawLeft(float w, ulong look, RatStyle st)
        {
            if (meadow == null)
            {
                meadow = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                var data = Resources.Load<TextAsset>("Menu/personalizacion_prado");
                if (data == null || !meadow.LoadImage(data.bytes, false)) Debug.LogError("[TeamEditor] Falta Resources/Menu/personalizacion_prado");
                meadow.filterMode = FilterMode.Point; meadow.wrapMode = TextureWrapMode.Clamp;
            }
            // El prado llena el hueco; el montículo queda bajo la rata
            float k = Mathf.Max(VH / meadow.height, w / meadow.width), uw = w / (meadow.width * k), uh = VH / (meadow.height * k);
            const float moundU = 0.29f;
            float cx = w * 0.62f, u0 = Mathf.Clamp(moundU - cx / (meadow.width * k), 0f, 1f - uw);
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, w, VH), meadow, new Rect(u0, 0f, uw, uh));

            const float m = 56f;
            float baseY = VH - 1080f;   // en pantallas altas, lo de abajo se queda abajo
            // La rata
            bool walking = Time.unscaledTime < walkUntil;
            var frames = walking ? RatAppearance.WalkFrames(look, RatAppearance.ColorForTeam(0), st) : RatAppearance.IdleFrames(look, RatAppearance.ColorForTeam(0), st);
            int fi = walking ? (int)(Time.unscaledTime * 7f) % 4 : Mathf.Repeat(Time.unscaledTime, 4.2f) > 4.05f ? 2 : (int)(Time.unscaledTime * 1.6f) % 2;
            var spr = frames[Mathf.Min(fi, frames.Length - 1)];
            float px = Mathf.Floor(Mathf.Min(18f, w / 50f) * s) / s, feet = 812f + baseY;
            var sr = spr.rect;
            var c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.28f);
            GUI.DrawTexture(new Rect(cx - 9f * px, feet - 0.5f * px, 18f * px, 1.4f * px), Soft2);
            GUI.color = TeamProfile.Look(rat) == 0 ? new Color(1f, 1f, 1f, 0.72f) : Color.white;
            Pic(new Rect(cx - spr.pivot.x * px, feet - (sr.height - spr.pivot.y) * px, sr.width * px, sr.height * px), spr, new Rect(0, 0, sr.width, sr.height));
            GUI.color = c;

            // Título
            string title = Loc.T(Title); title = title.Substring(0, 1) + title.Substring(1).ToLowerInvariant();
            float tw = Mathf.Min(Wide(title, heavy, 76) + 56f, w - m * 2f);
            Fill(new Rect(m, 40f, tw, 98f), Ink);
            Txt(new Rect(m + 28f, 40f, tw - 56f, 98f), title, heavy, 76, Color.white, TextAnchor.MiddleLeft);

            // Equipo
            float ew = Mathf.Min(560f, w - m * 2f);
            Fill(new Rect(m, 160f, 128f, 72f), Cream);
            Txt(new Rect(m + 14f, 160f, 100f, 72f), "Equipo", body, 30, Ink, TextAnchor.MiddleCenter);
            Fill(new Rect(m + 128f, 160f, ew - 128f, 72f), Sand);
            var mine = PlayerIcon.LoadLocal();
            float room = ew - 128f - 36f - (mine != null ? 70f : 0f);
            string team = Edit(new Rect(m + 146f, 160f, room, 72f), TeamProfile.TeamName, 20, "Tu equipo", 40);
            if (team != TeamProfile.TeamName) TeamProfile.TeamName = team;
            if (mine != null)
            {
                if (iconTex == null || iconSig != PlayerIcon.LocalSig) { if (iconTex != null) Destroy(iconTex); iconTex = PlayerIcon.TextureFromIndices(mine); iconSig = PlayerIcon.LocalSig; }
                GUI.DrawTexture(new Rect(m + ew - 66f, 166f, 60f, 60f), iconTex);
            }

            // Nombre y cómo es
            var stats = RatLook.Unpack(look).Stats;
            string how = TeamProfile.Look(rat) == 0 ? Loc.T("Aleatoria en cada partida") : string.IsNullOrEmpty(stats.summary) ? "" : Loc.T(stats.summary);
            string size = stats.HitScale >= 1.12f ? Loc.T("blanco grande") : stats.HitScale <= 0.9f ? Loc.T("blanco pequeño") : "";
            if (size.Length > 0 && TeamProfile.Look(rat) != 0) how += (how.Length > 0 ? " · " : "") + size;
            string name = TeamProfile.RatName(rat);
            string how2 = "";
            int cut = how.IndexOf(" · ", StringComparison.Ordinal);
            if (cut > 0) cut = how.IndexOf(" · ", cut + 3, StringComparison.Ordinal);
            if (cut > 0) { how2 = how.Substring(cut + 3); how = how.Substring(0, cut); }   // largo: en dos líneas, para no tapar a la rata
            float nw = Mathf.Clamp(Mathf.Max(Wide(how2, body, 28) + 50f, Wide(name.Length > 0 ? name : Loc.T("Nombre al azar"), heavy, 48) + 70f, Wide(how, body, 28) + 50f), 240f, w - m * 2f);
            float ny = (how2.Length > 0 ? 684f : 716f) + baseY;
            Fill(new Rect(m, ny, nw, how2.Length > 0 ? 146f : how.Length > 0 ? 114f : 84f), Cream);
            Txt(new Rect(m + 24f, ny + 102f, nw - 40f, 34f), how2, body, 28, Ink, TextAnchor.MiddleLeft);
            string edited = Edit(new Rect(m + 24f, ny + 10f, nw - 40f, 62f), name, 16, "Nombre al azar", 48, heavy);
            if (edited != name) TeamProfile.SetRatName(rat, edited);
            if (how.Length > 0) Txt(new Rect(m + 24f, ny + 70f, nw - 40f, 34f), how, body, 28, Ink, TextAnchor.MiddleLeft);

            // Las cuatro
            float gap = 16f, cw = Mathf.Min(170f, (w - m * 2f - gap * 3f) / 4f), cy = 856f + baseY;
            for (int i = 0; i < TeamProfile.Slots; i++)
            {
                var r = new Rect(m + i * (cw + gap), cy, cw, 180f);
                if (Hit(r, "rata" + i, out bool hot)) { rat = i; saving = false; DropThumbs(); }
                Fill(r, i == rat ? Yellow : hot ? SandHi : Cream);
                Focus(r);
                var sp = RatAppearance.Preview(LookOf(i), RatAppearance.ColorForTeam(0), TeamProfile.Style(i));
                float z = Mathf.Max(1f, Mathf.Floor(Mathf.Min((cw - 8f) / sp.rect.width, 132f / sp.rect.height) * s)) / s;
                if (TeamProfile.Look(i) == 0) GUI.color = new Color(1f, 1f, 1f, 0.5f);
                Pic(new Rect(r.center.x - sp.rect.width * z * 0.5f, r.y + 134f - sp.rect.height * z, sp.rect.width * z, sp.rect.height * z), sp, new Rect(0, 0, sp.rect.width, sp.rect.height));
                GUI.color = c;
                string n = TeamProfile.RatName(i);
                Txt(new Rect(r.x + 8f, r.y + 134f, cw - 16f, 40f), n.Length > 0 ? n : Loc.F("Rata {0}", i + 1), body, 30, Ink, TextAnchor.MiddleCenter);
            }
        }

        // ---------------------------------------------------------------- derecha
        private void DrawRight(Rect a, ulong look, RatStyle st)
        {
            // Pestañas (saltan de línea solas)
            float x = a.x, y = 48f;
            for (int t = 0; t <= RatStyle.SlotCount + 1; t++)
            {
                string label = t < RatStyle.SlotCount ? Cosmetics.SlotName((RatStyle.Slot)t) : t == BodyTab ? "Cuerpo" : "Pintar";
                float bw = Wide(Loc.T(label), body, 28) + 28f;
                if (x + bw > a.xMax + 1f) { x = a.x; y += 62f; }
                if (Button(new Rect(x, y, bw, 52f), label, t == tab, 28, "pest" + t))
                {
                    if (t <= BodyTab) SetTab(t);
                    else
                    {
                        var pe = gameObject.AddComponent<PixelEditor>();
                        pe.Open(rat, look);
                        enabled = false;
                        pe.OnClose = () => { enabled = true; };
                        return;
                    }
                }
                x += bw + 10f;
            }
            y += 52f + 22f;

            if (tab == BodyTab) DrawBody(a, y, look, st); else DrawItems(a, y, st);

            // Abajo del todo: siempre en el mismo sitio
            float b = 3f, g = 12f, w3 = (a.width - g * 2f) / b, by = VH - 304f;
            bool isBody = tab == BodyTab;
            if (Button(new Rect(a.x, by, w3, 64f), isBody ? "Otra rata" : "Al azar", false, 32))
            {
                if (isBody) SetLook(RatLook.Random(rng)); else SetStyle(RatStyle.Random(rng));
            }
            bool always = isBody && TeamProfile.Look(rat) == 0;
            if (Button(new Rect(a.x + w3 + g, by, w3, 64f), isBody ? "Distinta cada partida" : "Quitar todo", always, 32))
            {
                if (!isBody) SetStyle(RatStyle.None);
                else if (always) TeamProfile.SetLook(rat, look);
                else { TeamProfile.SetLook(rat, 0); ghost[rat] = RatLook.Random(rng).Pack(); }
            }
            if (Button(new Rect(a.x + (w3 + g) * 2f, by, w3, 64f), "Copiar al equipo", false, 32))
            {
                for (int i = 0; i < TeamProfile.Slots; i++) { if (isBody) TeamProfile.SetLook(i, look); else TeamProfile.SetStyle(i, st); }
                Notice("¡Todo el equipo va igual!");
            }
            by += 76f;
            if (Button(new Rect(a.x, by, w3, 64f), "Guardar conjunto", saving, 32)) { saving = !saving; if (saving) Notice("¿En cuál lo guardo?"); }
            if (Button(new Rect(a.x + w3 + g, by, w3, 64f), "Icono", false, 32))
            {
                var ie = gameObject.AddComponent<IconEditor>();
                enabled = false;
                ie.OnClose = () => { enabled = true; };
            }
            if (Button(new Rect(a.x + (w3 + g) * 2f, by, w3, 64f), "Listo", true, 34)) Leave();
            by += 76f;
            for (int k = 0; k < 3; k++)
            {
                string key = $"style_preset_{k}";
                bool has = PlayerPrefs.HasKey(key);
                var r = new Rect(a.x + k * (w3 + g), by, w3, 50f);
                if (Hit(r, "conj" + k, out bool hot))
                {
                    if (saving) { var (p0, p1, p2) = st.Pack(); PlayerPrefs.SetString(key, $"{p0},{p1},{p2}"); saving = false; Notice("Conjunto guardado"); }
                    else if (has)
                    {
                        var p = PlayerPrefs.GetString(key, "").Split(',');
                        if (p.Length == 3 && ulong.TryParse(p[0], out var p0) && ulong.TryParse(p[1], out var p1) && ulong.TryParse(p[2], out var p2)) SetStyle(RatStyle.Unpack(p0, p1, p2));
                    }
                }
                Fill(r, saving ? Yellow : hot && has ? SandHi : Cream);
                Frame(r, saving ? Ink : Sand, 3f);
                Focus(r);
                Txt(r, Loc.F("Conjunto {0}", k + 1) + (has ? "" : " · " + Loc.T("Vacío")), body, 26, has || saving ? Ink : Soft, TextAnchor.MiddleCenter);
            }
            if (notice != null && Time.unscaledTime < noticeUntil) Txt(new Rect(a.x, by + 54f, a.width, 34f), notice, body, 26, Red, TextAnchor.MiddleLeft);
        }

        private void DrawItems(Rect a, float y, RatStyle st)
        {
            var slot = (RatStyle.Slot)tab;
            if (list.Count == 0 && search.Length == 0) return;   // aún no ha pasado Update
            int cur = st.Item(slot), over = -1;
            const float ctl = 392f;
            // Rejilla
            float gy = y + 52f, gap = 12f, cw = (a.width - gap * (Cols - 1)) / Cols, bottom = VH - 304f - 24f - 98f - 46f;
            float ch = Mathf.Min(116f, (bottom - gy - gap * (Rows - 1)) / Rows);
            for (int k = 0; k < PerPage; k++)
            {
                int li = page * PerPage + k;
                if (li >= list.Count) break;
                int idx = list[li];
                bool open = Cosmetics.Unlocked(slot, idx), sel = idx == cur;
                var r = new Rect(a.x + k % Cols * (cw + gap), gy + k / Cols * (ch + gap), cw, ch);
                if (Hit(r, "prenda" + k, out bool hot))
                {
                    if (open) { st.SetItem(slot, (byte)idx); SetStyle(st); }
                    else if (Cosmetics.Get(slot, idx) is Cosmetics.Item it) Notice(Loc.F("Se desbloquea con el logro «{0}»", Loc.T(AchievementName(it.unlock))));
                }
                if (hot) over = idx;
                Fill(r, sel ? Yellow : hot ? SandHi : Sand);
                if (sel) Frame(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), Ink, 5f);
                Focus(r);
                if (thumbs.TryGetValue(idx, out var th) && th.spr != null)
                {
                    var box = th.box;
                    if (HeadSlot(tab))   // de cerca: solo la cabeza (la cola, fuera)
                    {
                        if (box.height > 30) { box.y = box.yMax - 30; box.height = 30; }
                        if (box.width > 34) { box.x = box.xMax - 34; box.width = 34; }
                    }
                    float z = Mathf.Max(1f, Mathf.Floor(Mathf.Min((cw - 6f) / box.width, (ch - 6f) / box.height) * s)) / s;
                    var c = GUI.color;
                    if (!open) GUI.color = new Color(0.1f, 0.1f, 0.14f, 0.45f);
                    float pw = box.width * z, ph = box.height * z;
                    Pic(new Rect(r.center.x - pw * 0.5f, HeadSlot(tab) ? r.yMax - ph : r.center.y - ph * 0.5f, pw, ph), th.spr, new Rect(box.x, box.y, box.width, box.height));
                    GUI.color = c;
                }
                if (!open) Txt(r, "?", heavy, 54, Color.white, TextAnchor.MiddleCenter);
            }
            // Cabecera: cómo se llama, buscador y páginas
            string label = list.Count == 0 ? Loc.T("Sin resultados") : Loc.T(Cosmetics.NameOf(slot, over >= 0 ? over : cur));
            Txt(new Rect(a.x, y, a.width - ctl - 12f, 44f), label.Substring(0, 1).ToUpperInvariant() + label.Substring(1), heavy, 42, Ink, TextAnchor.MiddleLeft);
            float cxr = a.xMax - ctl;
            Fill(new Rect(cxr, y, 200f, 42f), Sand);
            string q = Edit(new Rect(cxr + 12f, y, 180f, 42f), search, 24, "Buscar prenda", 24);
            if (q != search) { search = q; page = 0; }
            int pages = Pages;
            if (Button(new Rect(cxr + 210f, y, 46f, 42f), "‹", false, 34, "pagA")) page = (page - 1 + pages) % pages;
            Txt(new Rect(cxr + 256f, y, 90f, 42f), $"{page + 1} / {pages}", body, 26, Ink, TextAnchor.MiddleCenter);
            if (Button(new Rect(cxr + 346f, y, 46f, 42f), "›", false, 34, "pagB")) page = (page + 1) % pages;
            if (Event.current.type == EventType.ScrollWheel && new Rect(a.x, gy, a.width, ch * Rows + gap * 2f).Contains(Event.current.mousePosition))
            { page = (page + (Event.current.delta.y > 0f ? 1 : -1) + pages) % pages; Event.current.Use(); }

            // Colores
            float py = VH - 304f - 24f - 98f;
            bool two = slot == RatStyle.Slot.Outfit;
            byte have = two && second ? st.outfit2Col : st.Color(slot);
            if (two)
            {
                if (Button(new Rect(a.x, py - 44f, 170f, 36f), "Primer color", !second, 22, "col1")) second = false;
                if (Button(new Rect(a.x + 180f, py - 44f, 170f, 36f), "Segundo color", second, 22, "col2")) second = true;
            }
            string cn = Loc.T(RatStyle.PaletteNames[have]);
            Txt(new Rect(two ? a.x + 364f : a.x, py - 44f, 300f, 36f), cn.Substring(0, 1).ToUpperInvariant() + cn.Substring(1), body, 26, Soft, TextAnchor.MiddleLeft);
            const int pc = 16; float sg = 8f, sw = (a.width - sg * (pc - 1)) / pc;
            for (int i = 0; i < RatStyle.Palette.Length; i++)
            {
                var r = new Rect(a.x + i % pc * (sw + sg), py + i / pc * 52f, sw, 44f);
                if (Hit(r, "color" + i, out bool hot))
                {
                    if (two && second) st.outfit2Col = (byte)i; else st.SetColor(slot, (byte)i);
                    SetStyle(st);
                }
                if (i == have) { Frame(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), Ink, 4f); }
                else if (hot) Frame(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), Soft, 3f);
                Fill(r, RatStyle.Palette[i]);
                Frame(r, new Color32(27, 26, 36, 40), 2f);
                Focus(r);
            }
        }

        private static string AchievementName(string id)
        {
            foreach (var a in Career.All) if (a.id == id) return a.name;
            return id;
        }

        // ---------------------------------------------------------------- cuerpo
        private static readonly string[] PartNames =
        {
            "Constitución", "Pelaje", "Gorro", "Cola", "Ojos", "Boca", "Orejas", "Marcas", "Accesorio", "Voz", "Color del pelo", "Manchas", "Color de las manchas",
            "Tamaño: cabeza", "Tamaño: barriga", "Tamaño: patas", "Tamaño: cola",
        };
        private static readonly int[] PartOrder = { 0, 1, 10, 11, 12, 6, 4, 5, 3, 7, 2, 8, 9, 13, 14, 15, 16 };

        private static string PartValue(RatLook l, RatStyle st, int p)
        {
            string Size(byte v) => v == 3 ? "normal" : v < 3 ? new string('−', 3 - v) : new string('+', v - 3);
            return p switch
            {
                0 => RatLook.BodyName(l.body), 1 => RatLook.FurName(l.fur), 2 => RatLook.HatName(l.hat), 3 => RatLook.TailName(l.tail), 4 => RatLook.EyeName(l.eye),
                5 => RatLook.MouthName(l.mouth), 6 => RatLook.EarName(l.ear), 7 => RatLook.MarkName(l.mark), 8 => RatLook.AccName(l.acc), 9 => RatLook.VoiceName(l.voice),
                10 => l.furHue == 0 ? "Natural" : Loc.F("Tono {0}", l.furHue), 11 => RatLook.PatternName(l.pattern), 12 => l.patHue == 0 ? "Natural" : Loc.F("Tono {0}", l.patHue),
                13 => Size(st.headSize), 14 => Size(st.bellySize), 15 => Size(st.legSize), _ => Size(st.tailSize),
            };
        }

        private static int Wrap(int v, int dir, int n) => ((v + dir) % n + n) % n;

        private static RatLook Cycle(RatLook l, int part, int dir)
        {
            switch (part)
            {
                case 0: l.body = (RatLook.BodyType)Wrap((int)l.body, dir, RatLook.Bodies); break;
                case 1: l.fur = (RatLook.FurType)Wrap((int)l.fur, dir, RatLook.Furs); break;
                case 2:
                    // 0.35: los sombreros de logro no salen hasta conseguirlo (Career).
                    for (int k = 0; k < RatLook.Hats; k++)
                    {
                        l.hat = (RatLook.HatType)Wrap((int)l.hat, dir, RatLook.Hats);
                        if (!Career.IsHatLocked(l.hat)) break;
                    }
                    break;
                case 3: l.tail = (RatLook.TailType)Wrap((int)l.tail, dir, RatLook.Tails); break;
                case 4: l.eye = (RatLook.EyeType)Wrap((int)l.eye, dir, RatLook.Eyes); break;
                case 5: l.mouth = (RatLook.MouthType)Wrap((int)l.mouth, dir, RatLook.Mouths); break;
                case 6: l.ear = (RatLook.EarType)Wrap((int)l.ear, dir, RatLook.Ears); break;
                case 7: l.mark = (RatLook.MarkType)Wrap((int)l.mark, dir, RatLook.Marks); break;
                case 9: l.voice = (RatLook.VoiceType)Wrap((int)l.voice, dir, RatLook.Voices); break;
                case 10: l.furHue = (byte)Wrap(l.furHue, dir, RatLook.FurHues); break;
                case 11: l.pattern = (RatLook.PatternType)Wrap((int)l.pattern, dir, RatLook.Patterns); break;
                case 12: l.patHue = (byte)Wrap(l.patHue, dir, RatLook.PatHues); break;
                default: l.acc = (RatLook.AccessoryType)Wrap((int)l.acc, dir, RatLook.Accessories); break;
            }
            return l;
        }

        private void DrawBody(Rect a, float y, ulong look, RatStyle st)
        {
            var l = RatLook.Unpack(look);
            float g = 20f, w = (a.width - g) * 0.5f, h = Mathf.Min(62f, (VH - 304f - 20f - y) / 9f);
            for (int k = 0; k < PartOrder.Length; k++)
            {
                int p = PartOrder[k];
                var r = new Rect(a.x + k / 9 * (w + g), y + k % 9 * h, w, h - 8f);
                Fill(r, Sand);
                int dir = 0;
                if (Button(new Rect(r.xMax - 226f, r.y, 40f, r.height), "‹", false, 34, "menos" + p)) dir = -1;
                if (Button(new Rect(r.xMax - 40f, r.y, 40f, r.height), "›", false, 34, "mas" + p)) dir = 1;
                Txt(new Rect(r.x + 12f, r.y, r.width - 244f, r.height), PartNames[p], body, 26, Soft, TextAnchor.MiddleLeft);
                var vr = new Rect(r.xMax - 184f, r.y, 142f, r.height);
                if ((p == 10 && l.furHue > 0) || (p == 12 && l.patHue > 0))
                {
                    Fill(new Rect(vr.x + 4f, vr.y + 8f, 26f, vr.height - 16f), p == 10 ? RatLook.HueColor(l.furHue, RatLook.FurHues) : RatLook.HueColor(l.patHue, RatLook.PatHues, 0.7f, 0.7f));
                    vr.x += 32f; vr.width -= 32f;
                }
                Txt(vr, PartValue(l, st, p), body, 26, Ink, TextAnchor.MiddleCenter);
                if (dir == 0) continue;
                if (p < 13)
                {
                    var nl = Cycle(l, p, dir);
                    SetLook(nl);
                    // 0.40: al cambiar la voz, la rata se presenta para que la oigas
                    if (p == 9) RatVoice.SayText(null, nl.Pack(), Loc.T("¡Hola! Soy tu rata y así hablo."));
                }
                else
                {
                    byte Step(byte v) => (byte)Mathf.Clamp(v + dir, 0, 6);
                    if (p == 13) st.headSize = Step(st.headSize); else if (p == 14) st.bellySize = Step(st.bellySize); else if (p == 15) st.legSize = Step(st.legSize); else st.tailSize = Step(st.tailSize);
                    SetStyle(st);
                }
            }
        }

        // ==============================================================
        //  PIEZAS PLANAS
        // ==============================================================
        private static Font bodyFont, heavyFont;
        private static GUIStyle body, heavy, field;
        private static Texture2D soft2;
        private const float Squeeze = 0.84f;   // letra estrecha

        private static void MakeStyles()
        {
            if (body != null) return;
            // ⚠ Nada de Bahnschrift: es una fuente variable y Unity no la dibuja (repite el texto anterior)
            bodyFont = Font.CreateDynamicFontFromOSFont(new[] { "Franklin Gothic Medium", "Arial" }, 32);
            heavyFont = Font.CreateDynamicFontFromOSFont(new[] { "Impact", "Arial Black", "Arial" }, 48);
            body = new GUIStyle { font = bodyFont, wordWrap = false, clipping = TextClipping.Overflow };
            heavy = new GUIStyle { font = heavyFont, wordWrap = false, clipping = TextClipping.Overflow };
            field = new GUIStyle(GUI.skin.textField) { wordWrap = false, border = new RectOffset(), padding = new RectOffset(), margin = new RectOffset(), alignment = TextAnchor.MiddleLeft };
            foreach (var sx in new[] { field.normal, field.hover, field.focused, field.active, field.onNormal, field.onFocused }) { sx.background = null; sx.textColor = Ink; }
        }

        private static Texture2D Soft2
        {
            get
            {
                if (soft2 != null) return soft2;
                soft2 = new Texture2D(32, 16, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
                for (int y = 0; y < 16; y++) for (int x = 0; x < 32; x++) { float dx = (x - 15.5f) / 16f, dy = (y - 7.5f) / 8f; soft2.SetPixel(x, y, new Color(1f, 1f, 1f, dx * dx + dy * dy < 1f ? 1f : 0f)); }
                soft2.filterMode = FilterMode.Point; soft2.Apply();
                return soft2;
            }
        }

        private static void Fill(Rect r, Color32 col)
        {
            if (Event.current.type != EventType.Repaint) return;
            var c = GUI.color; GUI.color = col; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = c;
        }
        private static void Frame(Rect r, Color32 col, float t)
        {
            Fill(new Rect(r.x, r.y, r.width, t), col); Fill(new Rect(r.x, r.yMax - t, r.width, t), col);
            Fill(new Rect(r.x, r.y + t, t, r.height - t * 2f), col); Fill(new Rect(r.xMax - t, r.y + t, t, r.height - t * 2f), col);
        }

        private static void Pic(Rect r, Sprite spr, Rect part)
        {
            if (spr == null || Event.current.type != EventType.Repaint) return;
            var t = spr.texture; var o = spr.rect;
            GUI.DrawTextureWithTexCoords(r, t, new Rect((o.x + part.x) / t.width, (o.y + part.y) / t.height, part.width / t.width, part.height / t.height));
        }

        private float Wide(string t, GUIStyle st, int size)
        {
            st.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * s));
            return st.CalcSize(new GUIContent(t)).x / s * Squeeze + 2f;
        }

        /// <summary>Texto a la resolución de la pantalla, estrechado; si no cabe, se estrecha más.</summary>
        private void Txt(Rect r, string t, GUIStyle st, int size, Color32 col, TextAnchor align)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(t)) return;
            t = Loc.T(t);
            float full = Wide(t, st, size), k = Squeeze * Mathf.Min(1f, r.width / Mathf.Max(1f, full));
            st.alignment = align; st.normal.textColor = col;
            var m = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(r.x * s, r.y * s, 0f), Quaternion.identity, new Vector3(k, 1f, 1f));
            GUI.Label(new Rect(0f, 0f, r.width * s / k, r.height * s), t, st);
            GUI.matrix = m;
        }

        private string Edit(Rect r, string value, int max, string placeholder, int size, GUIStyle look = null)
        {
            var st = look ?? body;
            field.font = st.font; field.fontStyle = st.fontStyle; field.fontSize = Mathf.Max(6, Mathf.RoundToInt(size * s));
            var m = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(r.x * s, r.y * s, 0f), Quaternion.identity, new Vector3(Squeeze, 1f, 1f));
            var cc = GUI.skin.settings.cursorColor; GUI.skin.settings.cursorColor = Ink;
            string v = GUI.TextField(new Rect(0f, 0f, r.width * s / Squeeze, r.height * s), value ?? "", max, field);
            GUI.skin.settings.cursorColor = cc;
            GUI.matrix = m;
            if (string.IsNullOrEmpty(v)) Txt(r, placeholder, st, size, new Color32(27, 26, 36, 110), TextAnchor.MiddleLeft);
            return v;
        }

        private static string lastHot; private bool padFocus;
        /// <summary>Zona que se pulsa con ratón o mando. Después de pintar el fondo hay que llamar a <see cref="Focus"/>.</summary>
        private bool Hit(Rect r, string key, out bool hot)
        {
            bool ok = TrenchGUI.NavItem(r, "te_" + key, out padFocus);
            hot = padFocus || (!Pad.Active && r.Contains(Event.current.mousePosition));
            if (hot && Event.current.type == EventType.Repaint && lastHot != key) { lastHot = key; Sfx.Play(Sfx.Id.Hover, 0.4f, 0.05f); }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) ok = true;
            if (ok) { Sfx.Play(Sfx.Id.Click, 0.4f, 0.1f); GUI.FocusControl(null); }
            return ok;
        }
        private void Focus(Rect r) { if (padFocus) Frame(new Rect(r.x - 7f, r.y - 7f, r.width + 14f, r.height + 14f), Red, 5f); }

        private bool Button(Rect r, string text, bool on, int size, string key = null)
        {
            bool ok = Hit(r, key ?? text, out bool hot);
            Fill(r, on ? hot ? RedHi : Red : hot ? SandHi : Sand);
            if (hot && !on) Frame(r, Ink, 3f);
            Focus(r);
            Txt(new Rect(r.x + 8f, r.y, r.width - 16f, r.height), text, body, size, on ? Color.white : (Color)Ink, TextAnchor.MiddleCenter);
            return ok;
        }
    }
}
