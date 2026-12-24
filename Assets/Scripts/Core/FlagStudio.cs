using System;
using Ratms.Networking;
using UnityEngine;
using static Ratms.UI.Flat;

namespace Ratms.UI
{
    /// <summary>1.0 — «BANDERA Y FRASES»: pinta la bandera del equipo píxel a píxel y escribe lo que dicen tus ratas. Se guarda al salir.</summary>
    public class FlagStudio : MonoBehaviour
    {
        public Action OnClose;
        private byte[] px; private byte color = 4; private bool fill, down; private int preset = -1;
        private readonly string[] line = new string[3];
        private static readonly string[] Titles = { "Al morir", "Al ganar", "Al fallar" };
        private static readonly string[] Hints = { "Decidle a mi queso que lo quería", "¡Ni un queso atrás!", "Era un disparo de aviso" };

        private void OnEnable()
        {
            var f = TeamFlag.LoadLocal(); px = f != null ? (byte[])f.Clone() : TeamFlag.Preset(0);
            for (int i = 0; i < 3; i++) line[i] = TeamFlag.MyLine(i);
        }
        private void Close()
        {
            TeamFlag.SaveLocal(px); for (int i = 0; i < 3; i++) TeamFlag.SetMyLine(i, line[i]);
            PlayerPrefs.Save(); OnClose?.Invoke(); Destroy(this);
        }

        private void Flood(int x, int y, byte to)
        {
            byte from = px[y * TeamFlag.W + x]; if (from == to) return;
            var q = new System.Collections.Generic.Queue<(int, int)>(); q.Enqueue((x, y));
            while (q.Count > 0)
            {
                var (a, b) = q.Dequeue(); if (a < 0 || b < 0 || a >= TeamFlag.W || b >= TeamFlag.H || px[b * TeamFlag.W + a] != from) continue;
                px[b * TeamFlag.W + a] = to; q.Enqueue((a + 1, b)); q.Enqueue((a - 1, b)); q.Enqueue((a, b + 1)); q.Enqueue((a, b - 1));
            }
        }

        private void OnGUI()
        {
            GUI.depth = -26;
            TrenchGUI.Begin(1440f, 1080f); TrenchGUI.Dim(0f); FullScreen();
            float vw = TrenchGUI.VW, vh = TrenchGUI.VH; const float L = 1010f, X = 64f;
            var right = new Rect(L, 0f, vw - L, vh); Cover(right, Back("personalizacion_prado"), 0.2f); DrawPole(right);
            Fill(new Rect(0f, 0f, L, vh), Cream);
            Txt(new Rect(X, 36f, 700f, 96f), "Bandera y frases", Heavy, 78, Ink, TextAnchor.MiddleLeft);
            bool back = Button(new Rect(L - 194f, 52f, 130f, 68f), "Volver", false, 32, "bandera_volver", Tone.Ink);

            // ---- el lienzo ----
            const int W = TeamFlag.W, H = TeamFlag.H; const float C = 33f;
            var cv = new Rect(X, 152f, W * C, H * C); var team = (Color)RatAppearance.ColorForTeam(0); var e = Event.current;
            Fill(new Rect(cv.x - 6f, cv.y - 6f, cv.width + 12f, cv.height + 12f), Ink);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    byte i = px[y * W + x]; var cr = new Rect(cv.x + x * C, cv.y + (H - 1 - y) * C, C - 1f, C - 1f);
                    Fill(cr, i == 0 ? Color.Lerp(team, Color.black, (x + y) % 2 == 0 ? 0f : 0.07f) : (Color)CustomRatArt.Palette[i]);
                }
            if (e.type == EventType.MouseUp) down = false;
            if (e.type == EventType.MouseDown && cv.Contains(e.mousePosition)) { down = true; GUI.FocusControl(null); }
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag && down) && cv.Contains(e.mousePosition))
            {
                int x = Mathf.Clamp((int)((e.mousePosition.x - cv.x) / C), 0, W - 1), y = H - 1 - Mathf.Clamp((int)((e.mousePosition.y - cv.y) / C), 0, H - 1); byte to = e.button == 1 ? (byte)0 : color;
                if (!fill) px[y * W + x] = to; else if (e.type == EventType.MouseDown) Flood(x, y, to);
                e.Use();
            }

            // ---- colores y herramientas ----
            float ax = cv.xMax + 24f, aw = L - X - ax, sw = (aw - 3f * 8f) / 4f, ay = cv.y - 6f;
            for (int i = 0; i < 16; i++)
            {
                var s = new Rect(ax + i % 4 * (sw + 8f), ay + i / 4 * 50f, sw, 42f); Fill(new Rect(s.x - 4f, s.y - 4f, s.width + 8f, s.height + 8f), i == color ? Red : Ink);
                Fill(s, i == 0 ? team : (Color)CustomRatArt.Palette[i]); if (Hit(s, "color" + i, out _)) color = (byte)i;
            }
            ay += 4 * 50f + 6f; float hw = (aw - 8f) * 0.5f;
            if (Button(new Rect(ax, ay, hw, 52f), "Lápiz", !fill, 27, "ban_lapiz")) fill = false;
            if (Button(new Rect(ax + hw + 8f, ay, hw, 52f), "Cubo", fill, 27, "ban_cubo")) fill = true;
            ay += 60f; int step = 0;
            if (ArrowButton(new Rect(ax, ay, 44f, 52f), -1, "ban_menos")) step = -1; if (ArrowButton(new Rect(ax + aw - 44f, ay, 44f, 52f), 1, "ban_mas")) step = 1;
            Txt(new Rect(ax + 44f, ay, aw - 88f, 52f), "Ya hechas", Body, 27, Ink, TextAnchor.MiddleCenter);
            if (step != 0) { preset = ((preset + step) % TeamFlag.Presets + TeamFlag.Presets) % TeamFlag.Presets; px = TeamFlag.Preset(preset); }
            ay += 60f; if (Button(new Rect(ax, ay, aw, 52f), "Borrar todo", false, 27, "ban_borrar", Tone.Ink)) Array.Clear(px, 0, px.Length);
            Txt(new Rect(X, cv.yMax + 10f, cv.width, 34f), "El primer color es el de tu equipo en cada partida.", Body, 25, Soft, TextAnchor.MiddleLeft);

            // ---- frases ----
            float fy = cv.yMax + 58f; Txt(new Rect(X, fy, 800f, 50f), "Qué dicen tus ratas", Heavy, 42, Ink, TextAnchor.MiddleLeft); fy += 58f;
            for (int i = 0; i < 3; i++, fy += 66f)
            {
                Txt(new Rect(X, fy, 150f, 58f), Titles[i], Body, 30, Ink, TextAnchor.MiddleLeft);
                var f = new Rect(X + 156f, fy, L - X * 2f - 156f, 58f); Fill(f, Sand); line[i] = Edit(new Rect(f.x + 16f, f.y, f.width - 32f, f.height), line[i], TeamFlag.MaxLine, Loc.T(Hints[i]), 29);
            }
            // ---- veteranas ----
            fy += 14f; bool show = Veterans.Show, now = TrenchGUI.Toggle(new Rect(X, fy, L - X * 2f, 60f), "Veteranas: cicatrices, medallas y motes", show); if (now != show) Veterans.Show = now;
            fy += 68f; string v = ""; for (int i = 0; i < TeamProfile.Slots; i++) { var (n, _, mote) = Veterans.Of(i); if (n > 0) v += (v.Length > 0 ? "  ·  " : "") + (TeamProfile.RatName(i).Length > 0 ? TeamProfile.RatName(i) : Loc.F("Rata {0}", i + 1)) + (mote > 0 ? " " + Loc.T(Motes.Name(mote)) : "") + ": " + n; }
            if (fy + 40f < vh) Para(new Rect(X, fy, L - X * 2f, vh - fy), v.Length > 0 ? Loc.T("Partidas que llevan vivas:") + " " + v : Loc.T("La que acaba la partida viva guarda sus marcas. La que muere, empieza de cero."), 25, Soft);

            if (back || e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape || TrenchGUI.PadBack()) { if (e.type == EventType.KeyDown) e.Use(); Close(); }
            TrenchGUI.End();
        }

        private void DrawPole(Rect r)
        {
            if (Event.current.type != EventType.Repaint || r.width < 160f) return;
            float w = Mathf.Min(r.width * 0.62f, 420f), h = w * TeamFlag.H / TeamFlag.W, x = r.center.x - w * 0.5f, y = r.height * 0.2f, t = Time.unscaledTime;
            Fill(new Rect(x - 20f, y - 16f, 22f, r.height * 0.78f - y), Ink); Fill(new Rect(x - 16f, y - 12f, 14f, r.height * 0.78f - y - 8f), new Color(0.55f, 0.38f, 0.22f)); Fill(new Rect(x - 26f, y - 38f, 34f, 28f), Yellow);
            var tex = TeamFlag.Tex(px, RatAppearance.ColorForTeam(0));
            for (int i = 0; i < TeamFlag.W; i++)
            {
                float cw = w / TeamFlag.W, a = t * 4f - i * 0.42f, dy = Mathf.Sin(a) * 12f * i / TeamFlag.W, s = 1f - 0.18f * Mathf.Clamp01(Mathf.Sin(a + 1.2f)); var c = GUI.color; GUI.color = new Color(s, s, s, 1f);
                GUI.DrawTextureWithTexCoords(new Rect(x + i * cw, y + dy, cw + 0.8f, h), tex, new Rect(i / (float)TeamFlag.W, 0f, 1f / TeamFlag.W, 1f)); GUI.color = c;
            }
        }
    }
}
