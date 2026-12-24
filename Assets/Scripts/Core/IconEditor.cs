using System;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.51 — EDITOR DEL ICONO DE JUGADOR (16×16). Se abre desde "Mi equipo"
    ///  con «Mi icono». Lápiz, cubo, espejo y borrar; al guardar lo verán los
    ///  demás en la sala online (<see cref="PlayerIcon"/>).
    /// </summary>
    public class IconEditor : MonoBehaviour
    {
        public Action OnClose;
        private const int S = PlayerIcon.S;
        private byte[] px = new byte[S * S];
        private byte color = 10;
        private bool fill;
        private Texture2D preview;

        /// <summary>SOLO PRUEBAS: el icono de ejemplo (cabeza de rata).</summary>
        public static byte[] StarterIcon()
        {
            var go = new GameObject("tmp"); var ie = go.AddComponent<IconEditor>(); ie.enabled = false;
            ie.Starter(); var r = (byte[])ie.px.Clone(); Destroy(go); return r;
        }

        private void OnEnable()
        {
            var saved = PlayerIcon.LoadLocal();
            if (saved != null) px = saved; else Starter();
        }

        /// <summary>Un icono para empezar: una cabeza de rata sencilla.</summary>
        public void Starter()
        {
            Array.Clear(px, 0, px.Length);
            string[] art =
            {
                "................",
                "..222......222..",
                ".27772....27772.",
                ".27772....27772.",
                "..222222222222..",
                "..233333333332..",
                ".23333333333332.",
                ".23311333311332.",
                ".23311333311332.",
                ".23333333333332.",
                "..233333333332..",
                "...2333773332...",
                "....23377332....",
                ".....233332.....",
                "......2222......",
                "................",
            };
            for (int row = 0; row < S; row++)
            {
                string line = art[row];
                for (int x = 0; x < S && x < line.Length; x++)
                {
                    char ch = line[x];
                    if (ch == '.') continue;
                    px[(S - 1 - row) * S + x] = (byte)(ch - '0');
                }
            }
        }

        private void Flood(int x, int y, byte to)
        {
            byte from = px[y * S + x];
            if (from == to) return;
            var q = new System.Collections.Generic.Queue<int>();
            q.Enqueue(y * S + x);
            while (q.Count > 0)
            {
                int i = q.Dequeue();
                if (px[i] != from) continue;
                px[i] = to;
                int cx = i % S, cy = i / S;
                if (cx > 0) q.Enqueue(i - 1); if (cx < S - 1) q.Enqueue(i + 1);
                if (cy > 0) q.Enqueue(i - S); if (cy < S - 1) q.Enqueue(i + S);
            }
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: IconEditor.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            TrenchGUI.Begin(1040f, 800f);
            Flat.FullScreen();
            TrenchGUI.Dim(0.35f);
            var r = new Rect((TrenchGUI.VW - 1000f) * 0.5f, (TrenchGUI.VH - 760f) * 0.5f, 1000f, 760f);
            TrenchGUI.Panel(r);
            TrenchGUI.Title(new Rect(r.x, r.y + 14f, r.width, 50f), "MI ICONO");
            TrenchGUI.Small(new Rect(r.x + 40f, r.y + 64f, r.width - 80f, 30f), "Tu marca de jugador: la verán los demás en la sala. Clic izquierdo pinta, clic derecho borra.");

            // ---- Lienzo ----
            const float cell = 34f;
            var canvas = new Rect(r.x + 40f, r.y + 110f, cell * S, cell * S);
            var e = Event.current;
            if (e.type == EventType.Repaint)
            {
                GUI.color = new Color(0.16f, 0.14f, 0.12f, 1f);
                GUI.DrawTexture(canvas, Texture2D.whiteTexture);
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        var cr = new Rect(canvas.x + x * cell, canvas.y + (S - 1 - y) * cell, cell - 1f, cell - 1f);
                        byte i = px[y * S + x];
                        GUI.color = i == 0 ? (((x + y) % 2 == 0) ? new Color(0.24f, 0.22f, 0.2f) : new Color(0.2f, 0.18f, 0.16f)) : (Color)CustomRatArt.Palette[i];
                        GUI.DrawTexture(cr, Texture2D.whiteTexture);
                    }
                GUI.color = Color.white;
            }
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && canvas.Contains(e.mousePosition))
            {
                int x = Mathf.Clamp((int)((e.mousePosition.x - canvas.x) / cell), 0, S - 1);
                int y = S - 1 - Mathf.Clamp((int)((e.mousePosition.y - canvas.y) / cell), 0, S - 1);
                byte to = e.button == 1 ? (byte)0 : color;
                if (fill && e.type == EventType.MouseDown) Flood(x, y, to);
                else if (!fill && px[y * S + x] != to) { px[y * S + x] = to; Sfx.PlayPitched(Sfx.Id.Hover, 0.35f, 0.8f + color * 0.05f); }
                e.Use();
            }

            // ---- Paleta ----
            float px0 = canvas.xMax + 34f, py = canvas.y;
            TrenchGUI.Label(new Rect(px0, py, 300f, 30f), "Colores");
            py += 36f;
            for (int i = 1; i < CustomRatArt.Palette.Length; i++)
            {
                var sw = new Rect(px0 + ((i - 1) % 5) * 54f, py + ((i - 1) / 5) * 54f, 46f, 46f);
                if (e.type == EventType.Repaint)
                {
                    GUI.color = i == color ? (Color)Flat.Red : (Color)Flat.Ink;
                    GUI.DrawTexture(new Rect(sw.x - 3f, sw.y - 3f, sw.width + 6f, sw.height + 6f), Texture2D.whiteTexture);
                    GUI.color = CustomRatArt.Palette[i];
                    GUI.DrawTexture(sw, Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                if (GUI.Button(sw, GUIContent.none, GUIStyle.none)) { color = (byte)i; Sfx.Play(Sfx.Id.Click, 0.3f, 0.1f); }
            }
            py += 3 * 54f + 16f;

            // ---- Herramientas ----
            if (TrenchGUI.Button(new Rect(px0, py, 130f, 44f), "Lápiz", !fill)) fill = false;
            if (TrenchGUI.Button(new Rect(px0 + 140f, py, 130f, 44f), "Cubo", fill)) fill = true;
            py += 52f;
            if (TrenchGUI.Button(new Rect(px0, py, 130f, 44f), "Espejo"))
                for (int y = 0; y < S; y++) for (int x = 0; x < S / 2; x++) { int a = y * S + x, b = y * S + (S - 1 - x); (px[a], px[b]) = (px[b], px[a]); }
            if (TrenchGUI.Button(new Rect(px0 + 140f, py, 130f, 44f), "Borrar todo")) Array.Clear(px, 0, px.Length);
            py += 52f;
            if (TrenchGUI.Button(new Rect(px0, py, 270f, 44f), "Cabeza de rata")) Starter();
            py += 64f;

            // ---- Vista previa (como se verá en la sala) ----
            if (e.type == EventType.Repaint)
            {
                if (preview != null) Destroy(preview);
                preview = PlayerIcon.TextureFromIndices(px);
                TrenchGUI.Small(new Rect(px0, py, 300f, 26f), "Así lo verán:");
                var pr = new Rect(px0, py + 32f, 96f, 96f);
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(new Rect(pr.x - 3f, pr.y - 3f, pr.width + 6f, pr.height + 6f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.DrawTexture(pr, preview);
                GUI.DrawTexture(new Rect(pr.xMax + 24f, pr.y + 32f, 32f, 32f), preview);
                TrenchGUI.Small(new Rect(pr.xMax + 64f, pr.y + 36f, 160f, 26f), PlayerNameRegistry.LocalName ?? "");
            }

            // ---- Guardar / cancelar ----
            float by = r.yMax - 70f;
            if (TrenchGUI.Button(new Rect(r.x + 40f, by, 300f, 52f), "Guardar", big: true))
            {
                PlayerIcon.SaveLocal((byte[])px.Clone());
                Close();
            }
            if (TrenchGUI.Button(new Rect(r.x + 360f, by, 260f, 52f), "Sin icono"))
            {
                PlayerIcon.SaveLocal(null);
                Close();
            }
            if (TrenchGUI.Button(new Rect(r.xMax - 300f, by, 260f, 52f), "Cancelar", dark: true) ||
                (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) || TrenchGUI.PadBack()) { e.Use(); Close(); }
            TrenchGUI.End();
        }

        private void Close()
        {
            if (preview != null) Destroy(preview);
            OnClose?.Invoke();
            Destroy(this);
        }
    }
}
