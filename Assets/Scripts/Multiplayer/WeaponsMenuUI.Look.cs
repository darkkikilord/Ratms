using UnityEngine;
using G = Ratms.UI.TrenchGUI;
using Loc = Ratms.UI.Loc;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.2 — ASPECTO DEL ARSENAL. A la izquierda, una fila por grupo (cada uno
    ///  con su color); a la derecha, la FICHA del arma señalada: el dibujo en
    ///  grande, munición, etiquetas y cómo se usa.
    ///
    ///  Las casillas se pintan con cuatro texturas blancas hechas una sola vez
    ///  (fondo, marco, halo y píldora) que se tiñen con GUI.color.
    /// </summary>
    public partial class WeaponsMenuUI
    {
        /// <summary>Armas por fila del arsenal (también para moverse con las flechas).</summary>
        private const int Cols = 11;

        // Color de cada grupo, en el mismo orden que Groups
        private static readonly Color[] GroupTint =
        {
            new Color(0.93f, 0.36f, 0.24f), new Color(0.96f, 0.66f, 0.26f), new Color(0.80f, 0.55f, 0.36f), new Color(0.62f, 0.80f, 0.34f),
            new Color(0.38f, 0.74f, 0.70f), new Color(0.42f, 0.64f, 0.95f), new Color(0.74f, 0.50f, 0.92f), new Color(0.88f, 0.84f, 0.70f),
        };
        private static Color[] tintById;
        private static string[] groupById;

        private static void MapGroups()
        {
            if (tintById != null) return;
            tintById = new Color[Count + 1]; groupById = new string[Count + 1];
            for (int i = 0; i <= Count; i++) { tintById[i] = GroupTint[7]; groupById[i] = ""; }
            for (int g = 0; g < Groups.Length; g++)
                foreach (var id in Groups[g].ids) { tintById[(int)id + 1] = GroupTint[g % GroupTint.Length]; groupById[(int)id + 1] = Groups[g].group; }
        }
        private static Color TintOf(WeaponId id) { MapGroups(); return tintById[Mathf.Clamp((int)id + 1, 0, Count)]; }
        private static string GroupOf(WeaponId id) { MapGroups(); return groupById[Mathf.Clamp((int)id + 1, 0, Count)]; }

        // ------------------------------------------------------------------
        //  TEXTURAS (blancas: el color lo pone quien dibuja)
        // ------------------------------------------------------------------
        private static Texture2D tileTex, frameTex, glowTex, pillTex;
        private static void EnsureTiles()
        {
            if (tileTex != null) return;
            const int n = 96;
            // Fondo: esquinas redondas, más claro arriba y un foco de luz detrás del dibujo
            tileTex = Paint(n, (x, y) =>
            {
                float d = RoundBox(x, y, n, 11f);
                float dx = (x - n * 0.5f) / (n * 0.5f), dy = (y - n * 0.56f) / (n * 0.5f);
                float spot = Mathf.Clamp01(1f - (dx * dx + dy * dy)) * 0.55f;
                float edge = d > -3.5f ? (y > n * 0.5f ? 0.16f : -0.14f) : 0f;   // bisel
                float v = Mathf.Clamp01(0.40f + 0.12f * (y / (float)n) + spot + edge);
                return new Color(v, v, v, Mathf.Clamp01(0.5f - d));
            });
            frameTex = Paint(n, (x, y) => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - RoundBox(x, y, n, 11f)) * Mathf.Clamp01(RoundBox(x, y, n, 11f) + 5.5f)));
            glowTex = Paint(64, (x, y) =>
            {
                float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                float a = Mathf.Clamp01(1f - d);
                return new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
            });
            pillTex = Paint(32, (x, y) => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - RoundBox(x, y, 32, 9f))));
        }
        private static Texture2D Paint(int n, System.Func<int, int, Color> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, f(x, y));
            t.Apply();
            return t;
        }
        private static float RoundBox(float x, float y, float n, float r)
        {
            float qx = Mathf.Abs(x + 0.5f - n * 0.5f) - n * 0.5f + r, qy = Mathf.Abs(y + 0.5f - n * 0.5f) - n * 0.5f + r;
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }
        private static void Tinted(Rect r, Texture2D t, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            GUI.DrawTexture(r, t);
            GUI.color = old;
        }
        private static readonly RectOffset pillBorder = new RectOffset(10, 10, 10, 10);
        private static GUIStyle pillStyle;
        /// <summary>Píldora redondeada con texto. Devuelve su ancho.</summary>
        private float Pill(float x, float y, float h, string text, Color back, Color ink)
        {
            pillStyle ??= new GUIStyle { border = pillBorder };
            pillStyle.normal.background = pillTex;
            float w = tagStyle.CalcSize(new GUIContent(text)).x + 18f;
            if (Event.current.type == EventType.Repaint)
            {
                var old = GUI.color;
                GUI.color = new Color(back.r, back.g, back.b, back.a * old.a);
                pillStyle.Draw(new Rect(x, y, w, h), false, false, false, false);
                GUI.color = old;
                tagStyle.normal.textColor = ink;
                GUI.Label(new Rect(x, y + 1f, w, h), text, tagStyle);
            }
            return w;
        }
        private GUIStyle tagStyle, bigNameStyle, groupStyle;

        /// <summary>Icono de un arma centrado en un cuadrado.</summary>
        private static void DrawIcon(Rect r, WeaponId id, Color c)
        {
            var icon = IconOf(id);
            if (icon == null) return;
            var old = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * old.a);
            GUI.DrawTexture(r, icon.texture, ScaleMode.ScaleToFit, true);
            GUI.color = old;
        }

        // ------------------------------------------------------------------
        //  CASILLA (la usan el arsenal, la barra rápida y la rueda)
        // ------------------------------------------------------------------
        private static readonly string[] ammoTexts = new string[100];
        /// <summary>0.95: "x7" guardado (antes un texto nuevo por casilla y dibujo).</summary>
        private static string AmmoText(int n) => n >= 0 && n < ammoTexts.Length ? ammoTexts[n] ??= "x" + n : "x" + n;

        private void DrawTile(Rect r, WeaponId id, bool hover)
        {
            if (Event.current.type != EventType.Repaint) return;
            EnsureTiles();
            int ammo = id == WeaponId.None ? -1 : AmmoLeft(id);
            bool usable = Usable(id) || id == WeaponId.None;
            bool sel = id == SelectedWeapon;
            Color tint = TintOf(id);
            // 0.51: la casilla responde
            if (SelectedWeapon != lastSelSeen) { lastSelSeen = SelectedWeapon; selChangedAt = Time.unscaledTime; }
            float nt = Time.unscaledTime - nopeAt;
            bool noping = id == nopeId && nt < 0.35f;
            float grow = hover ? 4f : 0f;
            if (sel)
            {
                float bt = Time.unscaledTime - selChangedAt;
                if (bt < 0.3f) grow += Mathf.Sin(bt / 0.3f * Mathf.PI) * 6f;
            }
            r = new Rect(r.x - grow, r.y - grow, r.width + grow * 2f, r.height + grow * 2f);
            if (noping) r.x += Mathf.Sin(nt * 70f) * 4f * (1f - nt / 0.35f);

            Tinted(new Rect(r.x + 2f, r.y + 4f, r.width, r.height), tileTex, new Color(0f, 0f, 0f, 0.45f));   // sombra
            Color back = noping ? new Color(0.75f, 0.2f, 0.16f) : sel ? new Color(0.95f, 0.68f, 0.26f)
                       : usable ? Color.Lerp(new Color(0.40f, 0.35f, 0.28f), tint, 0.30f) : new Color(0.24f, 0.22f, 0.21f);
            if (hover && !noping) back = Color.Lerp(back, Color.white, 0.16f);
            Tinted(r, tileTex, back);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
            Tinted(r, frameTex, noping ? new Color(1f, 0.35f, 0.3f) : sel ? new Color(1f, 0.92f, 0.55f, pulse) : hover ? new Color(1f, 1f, 1f, 0.95f)
                              : usable ? new Color(tint.r, tint.g, tint.b, 0.42f) : new Color(0f, 0f, 0f, 0.45f));

            // El dibujo: con el ratón encima se balancea un poco
            float s = r.width - 8f, bob = hover ? Mathf.Sin(Time.unscaledTime * 6f) * 1.5f : 0f;
            var ir = new Rect(r.center.x - s * 0.5f, r.center.y - s * 0.5f - 1f + bob, s, s);
            if (usable) DrawIcon(new Rect(ir.x + 1.5f, ir.y + 3f, s, s), id, new Color(0f, 0f, 0f, 0.4f));
            DrawIcon(ir, id, usable ? Color.white : new Color(0.42f, 0.42f, 0.46f, 0.75f));

            // Tecla de su ranura (arriba a la izquierda) y munición (abajo a la derecha), con fondo para que se lean
            string key = KeyLabel(id);
            if (key.Length > 0)
            {
                var kr = new Rect(r.x + 3f, r.y + 3f, 18f, 18f);
                Tinted(kr, pillTex, new Color(0.08f, 0.06f, 0.05f, 0.85f));
                keyStyle.normal.textColor = new Color(1f, 0.93f, 0.7f);
                GUI.Label(kr, key, keyStyle);
            }
            if (id != WeaponId.None && ammo >= 0)
            {
                var ar = new Rect(r.xMax - 31f, r.yMax - 21f, 28f, 18f);
                Tinted(ar, pillTex, ammo == 0 ? new Color(0.5f, 0.09f, 0.08f, 0.95f) : new Color(0.08f, 0.06f, 0.05f, 0.85f));
                ammoStyle.normal.textColor = ammo == 0 ? new Color(1f, 0.75f, 0.7f) : new Color(1f, 0.86f, 0.48f);
                GUI.Label(ar, AmmoText(ammo), ammoStyle);
            }
        }

        // ------------------------------------------------------------------
        //  PANEL
        // ------------------------------------------------------------------
        private float openedAt = -10f;
        private bool wasVisible;
        private WeaponId cardId = WeaponId.None;
        private float cardAt;

        private void DrawArsenalPanel()
        {
            G.Begin();
            EnsureStyles(1f);
            EnsureTiles();
            var e = Event.current;
            float vw = G.VW, vh = G.VH;

            // Tamaño de casilla: el mayor que quepa (con letra grande o modo tele la pantalla "mide" menos)
            const float gap = 6f, pad = 22f, headH = 20f, topH = 60f, footH = 34f;
            int groups = 0, rows = 0;
            foreach (var g in ShownGroups()) { groups++; rows += (g.ids.Length + Cols - 1) / Cols; }
            float cardW = Mathf.Clamp(vw * 0.24f, 280f, 350f);
            float tile = Mathf.Min(70f, (vh - 30f - topH - footH - groups * headH) / Mathf.Max(1, rows) - gap,
                                        (vw - 40f - cardW - pad * 3f) / Cols - gap);
            float gridW = Cols * (tile + gap) - gap;
            float W = gridW + cardW + pad * 3f, H = topH + rows * (tile + gap) + groups * headH + footH;

            // Entra deslizándose desde abajo
            float open = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.14f);
            float ease = 1f - (1f - open) * (1f - open);
            float x = (vw - W) * 0.5f, y = (vh - H) * 0.5f + (1f - ease) * 40f;
            if (e.type == EventType.Repaint) Tinted(new Rect(0f, 0f, vw, vh), Texture2D.whiteTexture, new Color(0.02f, 0.02f, 0.04f, 0.45f * ease));

            G.Panel(new Rect(x, y, W, H));
            G.Title(new Rect(x, y + 8f, W, 40f), "ARSENAL");

            WeaponId shown = cursor;   // la ficha: la que tenga el ratón encima, o la del cursor
            if (e.type == EventType.Repaint) hoverId = null;
            float gx = x + pad, gy = y + topH;
            WeaponId late = WeaponId.None; Rect lateRect = default; bool hasLate = false;
            foreach (var (group, ids) in ShownGroups())
            {
                Color tint = TintOf(ids[0]);
                if (e.type == EventType.Repaint)
                {
                    Tinted(new Rect(gx, gy + 3f, 5f, headH - 7f), Texture2D.whiteTexture, tint);
                    groupStyle.normal.textColor = Color.Lerp(tint, Color.white, 0.25f);
                    var gc = new GUIContent(Loc.T(group));
                    GUI.Label(new Rect(gx + 12f, gy - 2f, gridW, headH), gc, groupStyle);
                    float tw = groupStyle.CalcSize(gc).x + 22f;
                    Tinted(new Rect(gx + tw, gy + headH * 0.5f - 1f, gridW - tw, 1f), Texture2D.whiteTexture, new Color(tint.r, tint.g, tint.b, 0.28f));
                }
                gy += headH;
                for (int i = 0; i < ids.Length; i++)
                {
                    var id = ids[i];
                    var r = new Rect(gx + (i % Cols) * (tile + gap), gy + (i / Cols) * (tile + gap), tile, tile);
                    bool hover = r.Contains(e.mousePosition) && !Ratms.UI.Pad.Active;
                    if (hover) { shown = id; if (e.type == EventType.Repaint) { hoverId = id; cursor = id; cursorByKeys = false; } }
                    if (hover || ((cursorByKeys || Ratms.UI.Pad.Active) && id == cursor)) { late = id; lateRect = r; hasLate = true; }   // crece: se pinta la última, por encima
                    else DrawTile(r, id, false);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                    {
                        if (id == WeaponId.None || Usable(id)) Choose(id);   // 0.30: elegir cierra el arsenal
                        else Nope(id);
                    }
                }
                gy += ((ids.Length + Cols - 1) / Cols) * (tile + gap);
            }
            if (hasLate) DrawTile(lateRect, late, true);

            if (e.type == EventType.Repaint && hoverId != lastHoverSound)
            {
                if (hoverId.HasValue) Sfx.Play(Sfx.Id.Hover, 0.5f, 0.05f);
                lastHoverSound = hoverId;
            }

            DrawCard(new Rect(x + pad * 2f + gridW, y + topH, cardW, H - topH - footH - 6f), shown);

            bool flash = Time.unscaledTime - favFlash < 0.8f;
            string hint = flash ? Loc.T("¡Guardada en la ranura!")
                                : Ratms.UI.Pad.Active   // 0.96: con el mando, sus botones
                                    ? Loc.F("Stick o cruceta: moverte  ·  {0}: elegir  ·  {1}/{2}: grupos  ·  {3}: favorita sí/no  ·  {4}: cerrar",
                                        Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.MenuOk), Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.Wheel),
                                        Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.NextWeapon), Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.Taunt),
                                        Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.Back))
                                    : Ratms.UI.Controls.Explain(Loc.T("Clic, flechas + ENTER o 1-0 para elegir  ·  ratón encima + número = guardarla en esa ranura  ·  TAB cierra"));
            hintStyle.normal.textColor = flash ? new Color(1f, 0.9f, 0.4f) : new Color(0.8f, 0.76f, 0.66f);
            hintStyle.wordWrap = false;
            GUI.Label(new Rect(x + 30f, y + H - footH, W - 60f, 26f), hint, hintStyle);
            G.End();
        }

        /// <summary>Ficha del arma: dibujo en grande sobre un foco, nombre, munición, etiquetas y cómo se usa.</summary>
        private void DrawCard(Rect r, WeaponId id)
        {
            if (id != cardId) { cardId = id; cardAt = Time.unscaledTime; }
            if (Event.current.type != EventType.Repaint) return;
            bool none = id == WeaponId.None;
            int ammo = none ? -1 : AmmoLeft(id);
            Color tint = TintOf(id);

            Tinted(r, Texture2D.whiteTexture, new Color(0.05f, 0.04f, 0.03f, 0.55f));
            Tinted(new Rect(r.x, r.y, r.width, 4f), Texture2D.whiteTexture, tint);

            // Escaparate
            float show = Mathf.Min(r.width - 40f, r.height * 0.42f);
            var stage = new Rect(r.x, r.y + 4f, r.width, show + 26f);
            Tinted(stage, Texture2D.whiteTexture, new Color(tint.r * 0.28f, tint.g * 0.28f, tint.b * 0.28f, 0.55f));
            float gl = show * 1.35f;
            GUI.BeginGroup(stage);
            Tinted(new Rect((stage.width - gl) * 0.5f, (stage.height - gl) * 0.5f, gl, gl), glowTex, new Color(tint.r, tint.g, tint.b, 0.55f));
            Tinted(new Rect(stage.width * 0.5f - show * 0.36f, stage.height - 30f, show * 0.72f, 20f), glowTex, new Color(0f, 0f, 0f, 0.6f));   // sombra en el suelo
            float t = Time.unscaledTime - cardAt;
            float pop = t < 0.18f ? 0.82f + 0.18f * Mathf.Sin(t / 0.18f * Mathf.PI * 0.5f) : 1f;
            float s = show * pop, bob = Mathf.Sin(Time.unscaledTime * 2.2f) * 4f;
            DrawIcon(new Rect((stage.width - s) * 0.5f, (stage.height - s) * 0.5f - 2f + bob, s, s), id, ammo == 0 ? new Color(0.5f, 0.5f, 0.54f) : Color.white);
            GUI.EndGroup();

            // Nombre (encoge si es largo) y grupo
            float y = stage.yMax + 10f, inner = r.width - 32f;
            var name = new GUIContent(none ? Loc.T("Guardar arma") : ShortName(id));
            bigNameStyle.fontSize = 30;
            float nw = bigNameStyle.CalcSize(name).x;
            if (nw > inner) bigNameStyle.fontSize = Mathf.Max(15, Mathf.FloorToInt(30f * inner / nw));
            bigNameStyle.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 18f, y + 2f, inner, 36f), name, bigNameStyle);
            bigNameStyle.normal.textColor = G.Gold;
            GUI.Label(new Rect(r.x + 16f, y, inner, 36f), name, bigNameStyle);
            y += 38f;
            groupStyle.normal.textColor = Color.Lerp(tint, Color.white, 0.25f);
            GUI.Label(new Rect(r.x + 16f, y, inner, 22f), Loc.T(GroupOf(id)), groupStyle);
            y += 28f;

            // Etiquetas (solo cosas que el juego sabe seguro)
            float px = r.x + 16f;
            void Tag(string text, Color back, Color ink)
            {
                float w = tagStyle.CalcSize(new GUIContent(text)).x + 18f;
                if (px + w > r.xMax - 12f && px > r.x + 17f) { px = r.x + 16f; y += 30f; }
                px += Pill(px, y, 25f, text, back, ink) + 6f;
            }
            Color dark = new Color(0.12f, 0.09f, 0.06f), paper = new Color(0.93f, 0.89f, 0.78f);
            if (!none) Tag(ammo < 0 ? Loc.T("Infinita") : ammo == 0 ? Loc.T("Sin munición") : Loc.F("Quedan {0}", ammo),
                           ammo == 0 ? new Color(0.72f, 0.16f, 0.13f) : new Color(0.96f, 0.76f, 0.32f), ammo == 0 ? Color.white : dark);
            string key = KeyLabel(id);
            if (key.Length > 0) Tag(Loc.F("Ranura {0}", key), new Color(0.3f, 0.26f, 0.2f), paper);
            if (ClickTargeted(id)) Tag(Loc.T("Se apunta con clic"), new Color(0.22f, 0.36f, 0.52f), paper);
            if (!none && !HandsOk && NeedsHands(id)) Tag(Loc.T("Necesita brazos"), new Color(0.72f, 0.16f, 0.13f), Color.white);
            y += 36f;

            string how = Ratms.UI.Controls.Explain(Loc.T(HowTo(id)));
            if (!HandsOk && NeedsHands(id)) how = Ratms.UI.Controls.Explain(Loc.T("Sin brazos no puedes usarla: con ESPACIO muerdes."));
            else if (ammo == 0) how = Loc.T("Sin munición. Las cajas que caen del cielo traen más.") + "\n\n" + how;
            GUI.Label(new Rect(r.x + 16f, y, inner, r.yMax - y - 8f), how, G.SmallStyle);
        }
    }
}
