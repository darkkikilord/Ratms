using UnityEngine;
using Flat = Ratms.UI.Flat;
using G = Ratms.UI.TrenchGUI;
using Loc = Ratms.UI.Loc;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.8 — ASPECTO DEL ARSENAL «Primera línea»: un cajón abajo del todo (pestañas por
    ///  grupo y las armas del grupo en tarjetas) y, encima, la ficha del arma señalada.
    ///  La batalla se sigue viendo. También las casillas de la barra rápida y de la rueda.
    /// </summary>
    public partial class WeaponsMenuUI
    {
        /// <summary>Armas por fila del arsenal: cada grupo cabe en una (también para moverse con las flechas).</summary>
        private const int Cols = 11;

        private static string[] groupById;
        private static string GroupOf(WeaponId id)
        {
            if (groupById == null)
            {
                groupById = new string[Count + 1];
                for (int i = 0; i <= Count; i++) groupById[i] = "";
                foreach (var (g, ids) in Groups) foreach (var w in ids) groupById[(int)w + 1] = g;
            }
            return groupById[Mathf.Clamp((int)id + 1, 0, Count)];
        }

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
        private static readonly Color Ghost = new Color(0.1f, 0.09f, 0.13f, 0.28f);   // silueta de lo que no se puede usar

        // ------------------------------------------------------------------
        //  CASILLA (la usan el arsenal, la barra rápida y la rueda)
        // ------------------------------------------------------------------
        private static readonly string[] ammoTexts = new string[100];
        /// <summary>0.95: "×7" guardado (antes un texto nuevo por casilla y dibujo).</summary>
        private static string AmmoText(int n) => n >= 0 && n < ammoTexts.Length ? ammoTexts[n] ??= "×" + n : "×" + n;

        /// <param name="named">Con el nombre debajo del dibujo (tarjeta del arsenal).</param>
        private void DrawTile(Rect r, WeaponId id, bool hover, bool named = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            int ammo = id == WeaponId.None ? -1 : AmmoLeft(id);
            bool usable = Usable(id) || id == WeaponId.None, sel = id == SelectedWeapon;
            // 0.51: la casilla responde
            if (SelectedWeapon != lastSelSeen) { lastSelSeen = SelectedWeapon; selChangedAt = Time.unscaledTime; }
            float nt = Time.unscaledTime - nopeAt;
            bool noping = id == nopeId && nt < 0.35f;
            float bt = Time.unscaledTime - selChangedAt, grow = sel && bt < 0.3f ? Mathf.Sin(bt / 0.3f * Mathf.PI) * 6f : 0f;
            r = new Rect(r.x - grow, r.y - grow, r.width + grow * 2f, r.height + grow * 2f);
            if (noping) r.x += Mathf.Sin(nt * 70f) * 4f * (1f - nt / 0.35f);

            if (!named) Flat.Fill(new Rect(r.x + 3f, r.y + 4f, r.width, r.height), new Color(0.05f, 0.04f, 0.08f, 0.35f));   // encima del mapa, con sombra
            Flat.Fill(r, noping ? Flat.RedHi : sel ? Flat.Yellow : hover ? Flat.SandHi : named ? Flat.Sand : Flat.Cream);
            if (hover) Flat.Frame(r, Flat.Ink, named ? 4f : 3f);

            // El dibujo: con el ratón encima se balancea un poco
            float s = named ? Mathf.Min(r.width - 20f, r.height - 84f) : r.width - 8f, bob = hover ? Mathf.Sin(Time.unscaledTime * 6f) * 2f : 0f;
            DrawIcon(new Rect(r.center.x - s * 0.5f, (named ? r.y + 14f : r.center.y - s * 0.5f) + bob, s, s), id, usable ? Color.white : Ghost);
            if (named) Flat.Para(new Rect(r.x + 6f, r.yMax - 68f, r.width - 12f, 62f), id == WeaponId.None ? "Guardar arma" : ShortNameEs(id), 25, usable ? Flat.Ink : Flat.Soft, TextAnchor.MiddleCenter);

            // Tecla de su ranura (arriba a la izquierda) y munición (arriba a la derecha en las tarjetas, abajo en las casillas)
            float bh = named ? 34f : 22f; int fs = named ? 24 : 18;
            string key = KeyLabel(id);
            if (key.Length > 0)
            {
                var kr = new Rect(r.x, r.y, named ? 32f : 20f, bh);
                Flat.Fill(kr, named ? Flat.Cream : Flat.Sand);
                Flat.Txt(kr, key, Flat.Body, fs, Flat.Ink, TextAnchor.MiddleCenter);
            }
            if (id != WeaponId.None && ammo >= 0)
            {
                float aw = named ? 46f : 30f;
                var ar = new Rect(r.xMax - aw, named ? r.y : r.yMax - bh, aw, bh);
                Flat.Fill(ar, ammo == 0 ? Flat.Red : Flat.Ink);
                Flat.Txt(ar, AmmoText(ammo), Flat.Body, fs, Color.white, TextAnchor.MiddleCenter);
            }
            // 0.99.13: la que acaba de llegar
            if (named && IsGift(id))
            {
                var nr = new Rect(r.x - 6f, r.y + 44f + Mathf.Sin(Time.unscaledTime * 5f) * 2f, 92f, 32f);
                Flat.Fill(nr, Flat.Red);
                Flat.Txt(nr, "¡NUEVA!", Flat.Body, 22, Color.white, TextAnchor.MiddleCenter);
            }
        }

        // ------------------------------------------------------------------
        //  CAJÓN
        // ------------------------------------------------------------------
        private float openedAt = -10f;
        private bool wasVisible;
        private WeaponId cardId = WeaponId.None;
        private float cardAt;

        private static bool IsGift(WeaponId id) => id != WeaponId.None && NetworkTurnManager.Instance != null && NetworkTurnManager.Instance.GiftNet.Value == (short)id;
        private static bool NotYet(WeaponId id) => NetworkTurnManager.Instance != null && NetworkTurnManager.Instance.GradualNet.Value && System.Array.IndexOf(NetworkTurnManager.Starters, id) < 0;

        private void DrawArsenalPanel()
        {
            G.Begin(1440f, 900f);
            var e = Event.current;
            float vw = G.VW, vh = G.VH;
            const float m = 60f, stripH = 80f, shelfH = 292f, gap = 12f;

            // Entra deslizándose desde abajo
            float open = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.16f);
            float slide = (1f - open) * (1f - open) * (stripH + shelfH);
            float y = vh - stripH - shelfH + slide;
            var drawer = new Rect(0f, y, vw, stripH + shelfH);
            float S = G.Scale;
            quickBarScreen = new Rect(0f, y * S, Screen.width, Screen.height - y * S);   // los clics del cajón no son para el mapa
            quickBarFrame = drawerFrame = Time.frameCount;

            // ---------------- Pestañas ----------------
            Flat.Fill(new Rect(0f, y, vw, stripH), Flat.Ink);
            string open1 = GroupOf(cursor);
            float total = 0f; int tabs = 0;
            foreach (var (g, _) in ShownGroups()) { total += Flat.Wide(Loc.T(g), Flat.Body, 28) + 40f; tabs++; }
            float k = Mathf.Min(1f, (vw - m * 2f - (tabs - 1) * 8f) / total), tx = m;
            foreach (var (g, ids) in ShownGroups())
            {
                float tw = (Flat.Wide(Loc.T(g), Flat.Body, 28) + 40f) * k;
                if (Flat.Button(new Rect(tx, y + 11f, tw, stripH - 22f), g, g == open1, 28, "ars_" + g)) { cursor = System.Array.IndexOf(ids, SelectedWeapon) >= 0 ? SelectedWeapon : ids[0]; cursorByKeys = true; }
                tx += tw + 8f;
            }

            // ---------------- Tarjetas del grupo ----------------
            float sy = y + stripH;
            Flat.Fill(new Rect(0f, sy, vw, shelfH + slide), Flat.Cream);
            if (e.type == EventType.Repaint) hoverId = null;
            foreach (var (g, ids) in ShownGroups())
            {
                if (g != open1) continue;
                float cw = Mathf.Min(170f, (vw - m * 2f - (Cols - 1) * gap) / Cols), ch = shelfH - 72f;
                for (int i = 0; i < ids.Length; i++)
                {
                    var id = ids[i];
                    var r = new Rect(m + i * (cw + gap), sy + 24f, cw, ch);
                    bool over = r.Contains(e.mousePosition) && !Ratms.UI.Pad.Active;
                    if (over && e.type == EventType.Repaint) { hoverId = id; cursor = id; cursorByKeys = false; }
                    DrawTile(r, id, over || ((cursorByKeys || Ratms.UI.Pad.Active) && id == cursor), named: true);
                    if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                    {
                        if (id == WeaponId.None || Usable(id)) Choose(id);   // 0.30: elegir cierra el arsenal
                        else Nope(id);
                    }
                }
            }
            if (e.type == EventType.Repaint && hoverId != lastHoverSound)
            {
                if (hoverId.HasValue) Sfx.Play(Sfx.Id.Hover, 0.5f, 0.05f);
                lastHoverSound = hoverId;
            }

            bool flash = Time.unscaledTime - favFlash < 0.8f;
            string hint = flash ? Loc.T("¡Guardada en la ranura!")
                                : Ratms.UI.Pad.Active   // 0.96: con el mando, sus botones
                                    ? Loc.F("Stick o cruceta: moverte  ·  {0}: elegir  ·  {1}/{2}: grupos  ·  {3}: favorita sí/no  ·  {4}: cerrar",
                                        Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.MenuOk), Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.Wheel),
                                        Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.NextWeapon), Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.Taunt),
                                        Ratms.UI.Controls.PadShort(Ratms.UI.Controls.Act.Back))
                                    : Ratms.UI.Controls.Explain(Loc.T("Clic, flechas + ENTER o 1-0 para elegir  ·  ratón encima + número = guardarla en esa ranura  ·  TAB cierra"));
            Flat.Txt(new Rect(m, sy + shelfH - 42f, vw - m * 2f, 34f), hint, Flat.Body, 23, flash ? Flat.Red : Flat.Soft, TextAnchor.MiddleLeft);

            DrawCard(m, y - 36f, Mathf.Min(780f, vw - m * 2f), cursor);
            G.End();
        }

        /// <summary>Ficha del arma, apoyada en <paramref name="bottom"/>: dibujo en grande, nombre, usos y cómo se usa.</summary>
        private void DrawCard(float x, float bottom, float w, WeaponId id)
        {
            if (id != cardId) { cardId = id; cardAt = Time.unscaledTime; }
            if (Event.current.type != EventType.Repaint) return;
            bool none = id == WeaponId.None;
            int ammo = none ? -1 : AmmoLeft(id);
            string how = Ratms.UI.Controls.Explain(Loc.T(HowTo(id)));
            bool noHands = !none && !HandsOk && NeedsHands(id);
            if (noHands) how = Ratms.UI.Controls.Explain(Loc.T("Sin brazos no puedes usarla: con ESPACIO muerdes."));
            else if (ammo == 0) how = Loc.T(NotYet(id) ? "Aún no os ha llegado: cada turno trae un arma nueva. También sale en las cajas." : "Sin munición. Las cajas que caen del cielo traen más.") + "\n" + how;

            const float pic = 230f;
            bool stats = WeaponStats.Of(id, out var data);   // 0.99.20: daño, zona y empuje, a la vista
            float extra = stats ? 62f : 0f;
            float tx = x + pic + 40f, tw = w - pic - 70f, th = Flat.ParaHeight(how, tw, 28), h = Mathf.Max(pic + 40f, 150f + extra + th);
            var r = new Rect(x, bottom - h, w, h);
            G.Panel(r);
            float t = Time.unscaledTime - cardAt, pop = t < 0.18f ? 0.82f + 0.18f * Mathf.Sin(t / 0.18f * Mathf.PI * 0.5f) : 1f;
            float s = pic * pop, bob = Mathf.Sin(Time.unscaledTime * 2.2f) * 4f;
            DrawIcon(new Rect(x + 20f + (pic - s) * 0.5f, r.center.y - s * 0.5f + bob, s, s), id, ammo == 0 ? Ghost : Color.white);

            Flat.Txt(new Rect(tx, r.y + 20f, tw, 62f), none ? "Guardar arma" : ShortNameEs(id), Flat.Heavy, 52, Flat.Ink, TextAnchor.MiddleLeft);
            // Solo cosas que el juego sabe seguro
            string line = Loc.T(GroupOf(id));
            if (!none) line += " · " + (ammo < 0 ? Loc.T("sin límite") : ammo == 0 ? Loc.T("sin munición") : ammo == 1 ? Loc.T("1 uso") : Loc.F("{0} usos", ammo));
            string key = KeyLabel(id);
            if (key.Length > 0) line += " · " + Loc.F("tecla {0}", key);
            if (ClickTargeted(id)) line += " · " + Loc.T("se apunta con clic");
            if (stats && data.wind) line += " · " + Loc.T("le afecta el viento");
            if (noHands) line += " · " + Loc.T("necesita brazos");
            Flat.Txt(new Rect(tx, r.y + 84f, tw, 36f), line, Flat.Body, 27, Flat.Red, TextAnchor.MiddleLeft);
            if (stats)
            {
                float bw = (tw - 40f) / 3f;
                Bar(new Rect(tx, r.y + 126f, bw, 48f), "Daño", data.damage, data.power / 100f);
                Bar(new Rect(tx + bw + 20f, r.y + 126f, bw, 48f), "Zona", data.zone <= 0f ? "—" : null, data.zone / 6f);
                Bar(new Rect(tx + (bw + 20f) * 2f, r.y + 126f, bw, 48f), "Empuje", null, data.push / Push.Cap);
            }
            Flat.Para(new Rect(tx, r.y + 124f + extra, tw, th + 6f), how, 28, Flat.Ink);
        }

        /// <summary>Barra de diez cuadros: nombre a la izquierda, número (si lo hay) a la derecha.</summary>
        private static void Bar(Rect r, string name, string value, float k)
        {
            Flat.Txt(new Rect(r.x, r.y, r.width, 26f), Loc.T(name), Flat.Body, 22, Flat.Ink, TextAnchor.MiddleLeft);
            if (value != null) Flat.Txt(new Rect(r.x, r.y, r.width, 26f), value, Flat.Heavy, 22, Flat.Red, TextAnchor.MiddleRight);
            int on = k <= 0f ? 0 : Mathf.Clamp(Mathf.RoundToInt(k * 10f), 1, 10); float step = r.width / 10f;
            for (int i = 0; i < 10; i++) Flat.Fill(new Rect(r.x + i * step, r.y + 29f, step - 3f, 13f), i < on ? Flat.Red : new Color(Flat.Ink.r, Flat.Ink.g, Flat.Ink.b, 0.18f));
        }
    }
}
