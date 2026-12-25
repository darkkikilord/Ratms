using System;
using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;
using static Ratms.UI.Flat;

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

        public const int BodyTab = RatStyle.SlotCount, CreatorTab = BodyTab + 1;
        private const int Cols = 6, Rows = 3, PerPage = Cols * Rows;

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

        /// <summary>El aspecto con el que se enseña la rata <paramref name="i"/> en los menús (si es al azar, una fija).</summary>
        public static ulong ShownLook(int i) => LookOf(i);
        private static ulong LookOf(int i)
        {
            ulong l = TeamProfile.Look(i);
            if (l != 0) return l;
            if (ghost[i] == 0) ghost[i] = RatLook.Random(rng).Pack();
            return ghost[i];
        }

        private float nextTalk;
        /// <summary>1.0: al cambiarle el cuerpo en el creador, dice algo para que oigas la voz que se le ha quedado.</summary>
        private void HearBody(RatStyle was, RatStyle now)
        {
            if (tab != CreatorTab || Time.unscaledTime < nextTalk || was.build.Pack() == now.build.Pack()) return;
            nextTalk = Time.unscaledTime + 0.9f;
            RatVoice.Play(RatVoice.CodeOf(LookOf(rat), now), RatVoice.Kind.Talk, Camera.main != null ? Camera.main.transform.position : Vector3.zero, 0.9f);
        }
        private void SetStyle(RatStyle st) { HearBody(TeamProfile.Style(rat), st); TeamProfile.SetStyle(rat, st); walkUntil = Time.unscaledTime + 1.4f; }
        private void SetLook(RatLook l) { TeamProfile.SetLook(rat, l.Pack()); walkUntil = Time.unscaledTime + 1.4f; }

        // ==============================================================
        //  MINIATURAS: tu rata con cada prenda (pocas por fotograma)
        // ==============================================================
        private struct Thumb { public string sig; public Sprite spr; public RectInt box; public bool close; }   // close: enfocada en la prenda (0.99.20)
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
            if (tab == CreatorTab) { PresetThumbs(); return; }
            if (tab >= RatStyle.SlotCount) return;
            var slot = (RatStyle.Slot)tab;
            Filter();
            page = Mathf.Clamp(page, 0, Pages - 1);
            var st = TeamProfile.Style(rat);
            ulong look = LookOf(rat);
            var bare = st; bare.SetItem(slot, 0);
            string sig = look + "/" + st.Item(slot) + "/" + bare.Pack() + "/" + st.Color(slot) + "/" + st.outfit2Col;
            watch.Restart();
            for (int k = page * PerPage; k < Mathf.Min(list.Count, (page + 1) * PerPage) && watch.ElapsedMilliseconds < 5; k++)
            {
                int idx = list[k];
                if (thumbs.TryGetValue(idx, out var old)) { if (old.sig == sig) continue; Free(old); }
                var one = st; one.SetItem(slot, (byte)idx);
                if (idx != st.Item(slot) && RatAppearance.SuggestedColor(slot, idx) is (byte c1, byte c2)) { one.SetColor(slot, c1); if (slot == RatStyle.Slot.Outfit) one.outfit2Col = c2; }
                var spr = RatAppearance.Thumb(look, RatAppearance.ColorForTeam(0), one);
                bool close = false; RectInt box = default;
                if (idx > 0)
                {
                    if (barePx == null || bareSig != sig) { var b = RatAppearance.Thumb(look, RatAppearance.ColorForTeam(0), bare); barePx = b.texture.GetPixels32(); bareW = b.texture.width; bareOff = Vector2Int.RoundToInt(b.pivot); bareSig = sig; Destroy(b.texture); Destroy(b); }
                    close = Highlight(spr.texture, Vector2Int.RoundToInt(spr.pivot), out box);
                }
                thumbs[idx] = new Thumb { sig = sig, spr = spr, box = close ? box : Opaque(spr), close = close };
            }
        }

        private Color32[] barePx; private int bareW; private Vector2Int bareOff; private string bareSig;
        /// <summary>
        ///  0.99.20: compara la rata con y sin la prenda: encuadra solo lo que cambia y apaga lo demás. Antes la
        ///  miniatura enseñaba media rata y el gorro eran cuatro píxeles.
        /// </summary>
        private bool Highlight(Texture2D t, Vector2Int feet, out RectInt box)
        {
            var px = t.GetPixels32(); int w = t.width, h = t.height, x0 = w, y0 = h, x1 = -1, y1 = -1, n = 0; box = default;
            int bareH = barePx.Length / bareW, ox = bareOff.x - feet.x, oy = bareOff.y - feet.y;   // hay prendas que agrandan el dibujo: se casan por los pies
            for (int i = 0; i < px.Length; i++)
            {
                var a = px[i]; int bx = i % w + ox, by = i / w + oy; Color32 b = bx >= 0 && by >= 0 && bx < bareW && by < bareH ? barePx[by * bareW + bx] : default; if (a.a <= 40 && b.a <= 40) continue;
                if (a.a != b.a || a.a > 40 && (a.r != b.r || a.g != b.g || a.b != b.b)) { int x = i % w, y = i / w; n++; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
                else if (a.a > 40) { byte l = (byte)(a.r * 0.3f + a.g * 0.59f + a.b * 0.11f); px[i] = Color32.Lerp(new Color32(l, l, l, 255), new Color32(222, 208, 180, 255), 0.84f); }   // la rata, en silueta clara
            }
            if (n < 4) return false;
            int cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, bw = Mathf.Max(18, x1 - x0 + 7), bh = Mathf.Max(16, y1 - y0 + 7);
            box = new RectInt(Mathf.Clamp(cx - bw / 2, 0, Mathf.Max(0, w - bw)), Mathf.Clamp(cy - bh / 2, 0, Mathf.Max(0, h - bh)), Mathf.Min(bw, w), Mathf.Min(bh, h));
            t.SetPixels32(px); t.Apply(false); return true;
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
            Flat.S = s;
            Flat.FullScreen();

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
        private Sprite stillOf;           // para no medir el dibujo en cada fotograma
        private RectInt stillBox;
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
            var spr = walking ? RatAppearance.WalkFrames(look, RatAppearance.ColorForTeam(0), st)[(int)(Time.unscaledTime * 7f) % 4] : RatAppearance.IdleNow(look, RatAppearance.ColorForTeam(0), st, Time.unscaledTime);
            // Las altas o con alas se enseñan más de lejos, para que quepan (según la quieta: que no cambie de tamaño al moverse)
            var still = RatAppearance.Preview(look, RatAppearance.ColorForTeam(0), st);
            if (still != stillOf) { stillOf = still; stillBox = Opaque(still); }
            float feet = 812f + baseY, px = Mathf.Min(18f, w / 50f, (feet - 250f) / Mathf.Max(1f, stillBox.yMax - still.pivot.y));
            px = Mathf.Min(px, (w - cx - 10f) / Mathf.Max(1f, stillBox.xMax - still.pivot.x), (cx - 10f) / Mathf.Max(1f, still.pivot.x - stillBox.x));
            px = Mathf.Max(1f, Mathf.Floor(px * s)) / s;
            var sr = spr.rect;
            var c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.28f);
            GUI.DrawTexture(new Rect(cx - 9f * px, feet - 0.5f * px, 18f * px, 1.4f * px), Oval);
            GUI.color = TeamProfile.Look(rat) == 0 ? new Color(1f, 1f, 1f, 0.72f) : Color.white;
            Pic(new Rect(cx - spr.pivot.x * px, feet - (sr.height - spr.pivot.y) * px, sr.width * px, sr.height * px), spr, new Rect(0, 0, sr.width, sr.height));
            GUI.color = c;

            // Título
            string title = Loc.T(Title); title = title.Substring(0, 1) + title.Substring(1).ToLowerInvariant();
            float tw = Mathf.Min(Wide(title, Heavy, 76) + 56f, w - m * 2f);
            Fill(new Rect(m, 40f, tw, 98f), Ink);
            Txt(new Rect(m + 28f, 40f, tw - 56f, 98f), title, Heavy, 76, Color.white, TextAnchor.MiddleLeft);
            // 1.0: los gritos son de todo el equipo, no de una rata: por eso van aquí arriba
            float gw = Wide(Loc.T("Tus gritos"), Body, 32) + 48f, gx = m + tw + 20f;
            if (gx + gw <= w - 16f && Button(new Rect(gx, 54f, gw, 70f), "Tus gritos", false, 32, "tus_gritos", Tone.Red))
            {
                var ss = gameObject.AddComponent<ScreamStudio>();
                ss.RatSlot = rat;
                enabled = false;
                ss.OnClose = () => { enabled = true; };
            }
            // 1.0: bandera, frases y veteranas
            float fw = Wide(Loc.T("Bandera y frases"), Body, 32) + 48f, fx = gx + gw + 12f;
            bool below = fx + fw > w - 16f; var fr = below ? new Rect(m + Mathf.Min(560f, w - m * 2f) + 12f, 161f, fw, 70f) : new Rect(fx, 54f, fw, 70f);
            if (fr.xMax <= w - 8f && Button(fr, "Bandera y frases", false, 32, "tu_bandera", Tone.Red))
            {
                var fs = gameObject.AddComponent<FlagStudio>();
                enabled = false;
                fs.OnClose = () => { enabled = true; };
            }

            // Equipo
            float ew = Mathf.Min(560f, w - m * 2f);
            Fill(new Rect(m, 160f, 128f, 72f), Cream);
            Txt(new Rect(m + 14f, 160f, 100f, 72f), "Equipo", Body, 30, Ink, TextAnchor.MiddleCenter);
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
            var stats = RatBuild.StatsOf(RatLook.Unpack(look), st.build);
            string how = TeamProfile.Look(rat) == 0 ? Loc.T("Aleatoria en cada partida") : string.IsNullOrEmpty(stats.summary) ? "" : Loc.T(stats.summary);
            string size = stats.HitScale >= 1.12f ? Loc.T("blanco grande") : stats.HitScale <= 0.9f ? Loc.T("blanco pequeño") : "";
            if (size.Length > 0 && TeamProfile.Look(rat) != 0) how += (how.Length > 0 ? " · " : "") + size;
            string name = TeamProfile.RatName(rat);
            // De dos en dos por línea, para no tapar a la rata
            var bits = how.Split(new[] { " · " }, StringSplitOptions.RemoveEmptyEntries); int lines = (bits.Length + 1) / 2;
            string Line(int i) => i * 2 + 1 < bits.Length ? bits[i * 2] + " · " + bits[i * 2 + 1] : bits[i * 2];
            float nw = Wide(name.Length > 0 ? name : Loc.T("Nombre al azar"), Heavy, 48) + 70f;
            for (int i = 0; i < lines; i++) nw = Mathf.Max(nw, Wide(Line(i), Body, 28) + 50f);
            nw = Mathf.Clamp(nw, 240f, w - m * 2f);
            float nh = lines == 0 ? 84f : 82f + lines * 32f, ny = 830f - nh + baseY;
            Fill(new Rect(m, ny, nw, nh), Cream);
            string edited = Edit(new Rect(m + 24f, ny + 10f, nw - 40f, 62f), name, 16, "Nombre al azar", 48, Heavy);
            if (edited != name) TeamProfile.SetRatName(rat, edited);
            for (int i = 0; i < lines; i++) Txt(new Rect(m + 24f, ny + 70f + i * 32f, nw - 40f, 34f), Line(i), Body, 28, Ink, TextAnchor.MiddleLeft);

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
                Txt(new Rect(r.x + 8f, r.y + 134f, cw - 16f, 40f), n.Length > 0 ? n : Loc.F("Rata {0}", i + 1), Body, 30, Ink, TextAnchor.MiddleCenter);
            }
        }

        // ---------------------------------------------------------------- derecha
        private void DrawRight(Rect a, ulong look, RatStyle st)
        {
            // Pestañas (saltan de línea solas)
            float x = a.x, y = 48f;
            for (int t = 0; t <= CreatorTab + 1; t++)
            {
                string label = t < RatStyle.SlotCount ? Cosmetics.SlotName((RatStyle.Slot)t) : t == BodyTab ? "Cuerpo" : t == CreatorTab ? "Creador" : "Pintar";
                float bw = Wide(Loc.T(label), Body, 28) + 28f;
                if (x + bw > a.xMax + 1f) { x = a.x; y += 62f; }
                if (Button(new Rect(x, y, bw, 52f), label, t == tab, 28, "pest" + t))
                {
                    if (t <= CreatorTab) SetTab(t);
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

            if (tab == CreatorTab) DrawCreator(a, y, look, st); else if (tab == BodyTab) DrawBody(a, y, look, st); else DrawItems(a, y, st);

            // Abajo del todo: siempre en el mismo sitio
            float b = 3f, g = 12f, w3 = (a.width - g * 2f) / b, by = VH - 304f;
            bool isBody = tab == BodyTab, isBuild = tab == CreatorTab;
            if (Button(new Rect(a.x, by, w3, 64f), isBody ? "Otra rata" : "Al azar", false, 32))
            {
                if (isBody) SetLook(RatLook.Random(rng));
                else if (isBuild) { Fix(look); st.build = RatBuild.Random(rng, 0.28f); SetStyle(st); }
                else { var rs = RatStyle.Random(rng); KeepBody(ref rs, st); SetStyle(rs); }
            }
            bool always = isBody && TeamProfile.Look(rat) == 0;
            if (Button(new Rect(a.x + w3 + g, by, w3, 64f), isBody ? "Distinta cada partida" : isBuild ? "Cuerpo normal" : "Quitar todo", always, 32))
            {
                if (isBuild) { st.build = default; SetStyle(st); }
                else if (!isBody) { var none = RatStyle.None; KeepBody(ref none, st); SetStyle(none); }
                else if (always) TeamProfile.SetLook(rat, look);
                else { TeamProfile.SetLook(rat, 0); ghost[rat] = RatLook.Random(rng).Pack(); }
            }
            if (Button(new Rect(a.x + (w3 + g) * 2f, by, w3, 64f), "Copiar al equipo", false, 32))
            {
                for (int i = 0; i < TeamProfile.Slots; i++) 
                {
                    var other = TeamProfile.Style(i);
                    if (isBody || isBuild) { TeamProfile.SetLook(i, look); KeepBody(ref other, st); TeamProfile.SetStyle(i, other); }   // el cuerpo, y cada una con su ropa
                    else { var same = st; KeepBody(ref same, other); TeamProfile.SetStyle(i, same); }                                // la ropa, y cada una con su cuerpo
                }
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
                    if (saving) { PlayerPrefs.SetString(key, TeamProfile.StyleText(st)); saving = false; Notice("Conjunto guardado"); }
                    else if (has)
                    {
                        var p = PlayerPrefs.GetString(key, "").Split(',');
                        if (p.Length >= 3) SetStyle(TeamProfile.ParseStyle(p));
                    }
                }
                Fill(r, saving ? Yellow : hot && has ? SandHi : Cream);
                Frame(r, saving ? Ink : Sand, 3f);
                Focus(r);
                Txt(r, Loc.F("Conjunto {0}", k + 1) + (has ? "" : " · " + Loc.T("Vacío")), Body, 26, has || saving ? Ink : Soft, TextAnchor.MiddleCenter);
            }
            if (notice != null && Time.unscaledTime < noticeUntil) Txt(new Rect(a.x, by + 54f, a.width, 34f), notice, Body, 26, Red, TextAnchor.MiddleLeft);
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
                    if (open)
                    {
                        // 1.0: al ponérsela por primera vez, del color que mejor le va
                        if (idx != cur && RatAppearance.SuggestedColor(slot, idx) is (byte c1, byte c2)) { st.SetColor(slot, c1); if (slot == RatStyle.Slot.Outfit) st.outfit2Col = c2; }
                        st.SetItem(slot, (byte)idx); SetStyle(st);
                    }
                    else if (Cosmetics.Get(slot, idx) is Cosmetics.Item it) Notice(Loc.F("Se desbloquea con el logro «{0}»", Loc.T(AchievementName(it.unlock))));
                }
                if (hot) over = idx;
                Fill(r, sel ? Yellow : hot ? SandHi : Sand);
                if (sel) Frame(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), Ink, 5f);
                Focus(r);
                if (thumbs.TryGetValue(idx, out var th) && th.spr != null)
                {
                    var box = th.box;
                    bool head = HeadSlot(tab) && !th.close;
                    if (head)   // de cerca: solo la cabeza (la cola, fuera)
                    {
                        if (box.height > 30) { box.y = box.yMax - 30; box.height = 30; }
                        if (box.width > 34) { box.x = box.xMax - 34; box.width = 34; }
                    }
                    float z = Mathf.Max(1f, Mathf.Floor(Mathf.Min((cw - 6f) / box.width, (ch - 6f) / box.height) * s)) / s;
                    var c = GUI.color;
                    if (!open) GUI.color = new Color(0.1f, 0.1f, 0.14f, 0.45f);
                    float pw = box.width * z, ph = box.height * z;
                    Pic(new Rect(r.center.x - pw * 0.5f, head ? r.yMax - ph : r.center.y - ph * 0.5f, pw, ph), th.spr, new Rect(box.x, box.y, box.width, box.height));
                    GUI.color = c;
                }
                if (!open) Txt(r, "?", Heavy, 54, Color.white, TextAnchor.MiddleCenter);
            }
            // Cabecera: cómo se llama, buscador y páginas
            string label = list.Count == 0 ? Loc.T("Sin resultados") : Loc.T(Cosmetics.NameOf(slot, over >= 0 ? over : cur));
            Txt(new Rect(a.x, y, a.width - ctl - 12f, 44f), label.Substring(0, 1).ToUpperInvariant() + label.Substring(1), Heavy, 42, Ink, TextAnchor.MiddleLeft);
            float cxr = a.xMax - ctl;
            Fill(new Rect(cxr, y, 200f, 42f), Sand);
            string q = Edit(new Rect(cxr + 12f, y, 180f, 42f), search, 24, "Buscar prenda", 24);
            if (q != search) { search = q; page = 0; }
            int pages = Pages;
            if (Button(new Rect(cxr + 210f, y, 46f, 42f), "‹", false, 34, "pagA")) page = (page - 1 + pages) % pages;
            Txt(new Rect(cxr + 256f, y, 90f, 42f), $"{page + 1} / {pages}", Body, 26, Ink, TextAnchor.MiddleCenter);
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
            Txt(new Rect(two ? a.x + 364f : a.x, py - 44f, 300f, 36f), cn.Substring(0, 1).ToUpperInvariant() + cn.Substring(1), Body, 26, Soft, TextAnchor.MiddleLeft);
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

        // ---------------------------------------------------------------- creador (1.0)
        private int group;                // 0 cuerpo · 1 cabeza · 2 piel · 3 ratas ya hechas
        private int paint;                // qué color se está cambiando
        private static readonly string[] Groups = { "Cuerpo", "Cabeza", "Piel", "Ratas ya hechas" };

        /// <summary>Para las pruebas: qué parte del creador se ve.</summary>
        public void ShowGroup(int g) { SetTab(CreatorTab); group = g; }

        /// <summary>Si salía al azar, se queda con la que se está viendo.</summary>
        private void Fix(ulong look) { if (TeamProfile.Look(rat) == 0) TeamProfile.SetLook(rat, look); }
        private static void KeepBody(ref RatStyle to, RatStyle from)
        {
            to.build = from.build; to.headSize = from.headSize; to.bellySize = from.bellySize; to.legSize = from.legSize; to.tailSize = from.tailSize;
        }

        private void PresetThumbs()
        {
            if (group != 3) return;
            watch.Restart();
            for (int k = 0; k < RatPresets.All.Length && watch.ElapsedMilliseconds < 5; k++)
            {
                if (thumbs.ContainsKey(k)) continue;
                var (l, st) = RatPresets.Make(RatPresets.All[k], RatLook.Unpack(LookOf(rat)));
                var spr = RatAppearance.Thumb(l.Pack(), RatAppearance.ColorForTeam(0), st);
                thumbs[k] = new Thumb { sig = "", spr = spr, box = Opaque(spr) };
            }
        }

        private void DrawCreator(Rect a, float y, ulong look, RatStyle st)
        {
            float bw = (a.width - 30f) / 4f;
            for (int i = 0; i < 4; i++)
                if (Button(new Rect(a.x + i * (bw + 10f), y, bw, 48f), Groups[i], group == i, 26, "grupo" + i)) { group = i; DropThumbs(); }
            y += 62f;
            float bottom = VH - 304f - 20f;
            if (group == 3) { DrawPresets(a, y, bottom, look); return; }

            int n = 0; foreach (var p in RatBuild.Parts) if ((int)p.group == group && !p.color) n++;
            float g = 20f, w = (a.width - g) * 0.5f, h = Mathf.Min(66f, (bottom - y) / 7f);
            int k = 0;
            foreach (var p in RatBuild.Parts)
            {
                if ((int)p.group != group || p.color) continue;
                int perCol = Mathf.CeilToInt(n / 2f), v = p.get(st.build);
                var r = new Rect(a.x + k / perCol * (w + g), y + k % perCol * h, w, h - 8f); k++;
                Fill(r, Sand);
                int nv = v;
                if (Button(new Rect(r.xMax - 226f, r.y, 40f, r.height), "‹", false, 34, "cmenos" + p.name)) nv = p.options != null ? Wrap(v, -1, p.max + 1) : Mathf.Max(p.min, v - 1);
                if (Button(new Rect(r.xMax - 40f, r.y, 40f, r.height), "›", false, 34, "cmas" + p.name)) nv = p.options != null ? Wrap(v, 1, p.max + 1) : Mathf.Min(p.max, v + 1);
                Txt(new Rect(r.x + 12f, r.y, r.width - 244f, r.height), p.get(default) > 0 ? Loc.T(p.name) + ": " + v : p.name, Body, 26, Soft, TextAnchor.MiddleLeft);
                var vr = new Rect(r.xMax - 184f, r.y, 142f, r.height);
                if (p.options != null) Txt(vr, p.options[Mathf.Clamp(v, 0, p.max)], Body, 26, Ink, TextAnchor.MiddleCenter);
                else
                {
                    // Barra: se puede arrastrar
                    int zero = p.get(default); float cell = vr.width / (p.max - p.min + 1);
                    var bar = new Rect(vr.x, vr.center.y - 9f, vr.width, 18f);
                    Fill(bar, Cream);
                    Fill(new Rect(vr.x + (Mathf.Min(v, zero) - p.min) * cell, bar.y, (Mathf.Abs(v - zero) + 1) * cell, bar.height), v == zero ? Soft : Yellow);
                    Fill(new Rect(vr.x + (v - p.min) * cell, vr.y + 8f, Mathf.Max(6f, cell), vr.height - 16f), Ink);
                    var e = Event.current;
                    if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && vr.Contains(e.mousePosition))
                    { nv = Mathf.Clamp(p.min + Mathf.FloorToInt((e.mousePosition.x - vr.x) / cell), p.min, p.max); e.Use(); }
                }
                if (nv != v) { Fix(look); st.build = p.set(st.build, nv); SetStyle(st); }
            }
            if (group != 2) return;

            // Colores de la piel
            y += Mathf.CeilToInt(n / 2f) * h + 18f;
            var cols = System.Array.FindAll(RatBuild.Parts, p => p.color);
            float cb = (a.width - 20f) / 3f;
            for (int i = 0; i < cols.Length; i++) if (Button(new Rect(a.x + i * (cb + 10f), y, cb, 48f), cols[i].name, paint == i, 26, "pinta" + i)) paint = i;
            y += 64f;
            int have = cols[paint].get(st.build);
            if (Button(new Rect(a.x, y, cb, 48f), "El de su pelaje", have == 0, 26, "natural")) { st.build = cols[paint].set(st.build, 0); SetStyle(st); }
            if (have > 0) { string cn = Loc.T(RatStyle.PaletteNames[have - 1]); Txt(new Rect(a.x + cb + 20f, y, 300f, 48f), cn.Substring(0, 1).ToUpperInvariant() + cn.Substring(1), Body, 26, Soft, TextAnchor.MiddleLeft); }
            y += 64f;
            const int pc = 16; float sg = 8f, sw = (a.width - sg * (pc - 1)) / pc;
            for (int i = 0; i < RatStyle.Palette.Length; i++)
            {
                var r = new Rect(a.x + i % pc * (sw + sg), y + i / pc * 52f, sw, 44f);
                if (Hit(r, "pcolor" + i, out bool hot)) { Fix(look); st.build = cols[paint].set(st.build, i + 1); SetStyle(st); }
                if (i + 1 == have) Frame(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), Ink, 4f);
                else if (hot) Frame(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), Soft, 3f);
                Fill(r, RatStyle.Palette[i]); Frame(r, new Color32(27, 26, 36, 40), 2f); Focus(r);
            }
        }

        private void DrawPresets(Rect a, float y, float bottom, ulong look)
        {
            const int cols = 4; const float gap = 12f;
            float cw = (a.width - gap * (cols - 1)) / cols, ch = Mathf.Min(170f, (bottom - 44f - y - gap * 2f) / 3f); int over = -1;
            for (int k = 0; k < RatPresets.All.Length; k++)
            {
                var r = new Rect(a.x + k % cols * (cw + gap), y + k / cols * (ch + gap), cw, ch);
                if (Hit(r, "hecha" + k, out bool hot))
                {
                    var (l, ps) = RatPresets.Make(RatPresets.All[k], RatLook.Unpack(look));
                    SetLook(l); SetStyle(ps); Notice(RatPresets.All[k].joke);
                }
                if (hot) over = k;
                Fill(r, hot ? SandHi : Sand); Focus(r);
                if (thumbs.TryGetValue(k, out var th) && th.spr != null)
                {
                    var box = th.box; float z = Mathf.Max(1f, Mathf.Floor(Mathf.Min((cw - 8f) / box.width, (ch - 42f) / box.height) * s)) / s;
                    Pic(new Rect(r.center.x - box.width * z * 0.5f, r.yMax - 34f - box.height * z, box.width * z, box.height * z), th.spr, new Rect(box.x, box.y, box.width, box.height));
                }
                Txt(new Rect(r.x + 4f, r.yMax - 34f, r.width - 8f, 32f), RatPresets.All[k].name, Body, 24, Ink, TextAnchor.MiddleCenter);
            }
            Txt(new Rect(a.x, bottom - 40f, a.width, 40f), over >= 0 ? RatPresets.All[over].joke : "Elige una para empezar y cámbiale lo que quieras", Body, 26, Soft, TextAnchor.MiddleLeft);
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
                Txt(new Rect(r.x + 12f, r.y, r.width - 244f, r.height), PartNames[p], Body, 26, Soft, TextAnchor.MiddleLeft);
                var vr = new Rect(r.xMax - 184f, r.y, 142f, r.height);
                if ((p == 10 && l.furHue > 0) || (p == 12 && l.patHue > 0))
                {
                    Fill(new Rect(vr.x + 4f, vr.y + 8f, 26f, vr.height - 16f), p == 10 ? RatLook.HueColor(l.furHue, RatLook.FurHues) : RatLook.HueColor(l.patHue, RatLook.PatHues, 0.7f, 0.7f));
                    vr.x += 32f; vr.width -= 32f;
                }
                Txt(vr, PartValue(l, st, p), Body, 26, Ink, TextAnchor.MiddleCenter);
                if (dir == 0) continue;
                if (p < 13)
                {
                    var nl = Cycle(l, p, dir);
                    SetLook(nl);
                    // 0.40: al cambiar la voz, la rata se presenta para que la oigas
                    if (p == 9) RatVoice.SayText(null, RatVoice.CodeOf(nl.Pack(), st), Loc.T("¡Hola! Soy tu rata y así hablo."));
                }
                else
                {
                    byte Step(byte v) => (byte)Mathf.Clamp(v + dir, 0, 6);
                    if (p == 13) st.headSize = Step(st.headSize); else if (p == 14) st.bellySize = Step(st.bellySize); else if (p == 15) st.legSize = Step(st.legSize); else st.tailSize = Step(st.tailSize);
                    SetStyle(st);
                }
            }
        }
    }
}
