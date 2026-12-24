using System.Collections.Generic;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using static Ratms.UI.Flat;

namespace Ratms.UI
{
    /// <summary>1.0 — «DIBUJA TU MAPA»: se pinta la tierra con el ratón, se guarda en uno de cinco huecos y se comparte con un código. Se abre desde las reglas.</summary>
    public class MapStudio : MonoBehaviour
    {
        private static MapStudio instance;
        public static bool IsOpen => instance != null;
        public static void Open() { if (instance == null) instance = new GameObject("DibujarMapa").AddComponent<MapStudio>(); }

        private const int W = DrawnMap.W, H = DrawnMap.H;
        private bool[] m; private int slot, from = -1; private bool erase, fill, mirror, down, dirty = true, changed; private int brush = 1;
        private readonly List<bool[]> undo = new(); private Vector2Int last; private string note = ""; private float noteUntil;
        private Texture2D tex; private static readonly int[] Sizes = { 2, 5, 10 };
        private static readonly MapShape[] Starts = { MapShape.Normal, MapShape.Archipielago, MapShape.Montana, MapShape.Cavernas, MapShape.Cielo, MapShape.Queso, MapShape.Torres, MapShape.Puente, MapShape.Laberinto, MapShape.Volcan, MapShape.Piramide };

        private void OnEnable() { slot = DrawnMap.Selected; m = DrawnMap.Load(slot); }
        private void OnDestroy() { if (tex != null) Destroy(tex); if (instance == this) instance = null; }
        private void Save() { if (changed || !DrawnMap.Has(slot)) DrawnMap.Save(slot, m); changed = false; }
        private void Close(bool play)
        {
            Save(); DrawnMap.Selected = slot; if (play) MatchRules.MapShapeSetting = MatchRules.MapShapeDrawn;
            PlayerPrefs.Save(); instance = null; Destroy(gameObject);
        }
        private void Say(string s) { note = s; noteUntil = Time.unscaledTime + 4f; }
        private void Remember() { undo.Add((bool[])m.Clone()); if (undo.Count > 40) undo.RemoveAt(0); changed = true; }
        private void Swap(bool[] to) { Remember(); m = to; dirty = true; }

        // ---------------------------------------------------------------- pintar
        private void Dab(int cx, int cy, bool on)
        {
            float r = Sizes[brush] * 0.5f;
            for (int y = Mathf.FloorToInt(cy - r); y <= cy + r; y++) for (int x = Mathf.FloorToInt(cx - r); x <= cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= W || y >= H || (x - cx + 0.5f) * (x - cx + 0.5f) + (y - cy + 0.5f) * (y - cy + 0.5f) > r * r + 0.3f) continue;
                    m[y * W + x] = on; if (mirror) m[y * W + W - 1 - x] = on;
                }
            dirty = true;
        }
        private void Stroke(Vector2Int a, Vector2Int b, bool on) { int n = Mathf.Max(1, Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y))); for (int i = 0; i <= n; i++) Dab(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, i / (float)n)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, i / (float)n)), on); }
        private void Flood(int x, int y, bool to)
        {
            if (m[y * W + x] == to) return; var q = new Queue<int>(); q.Enqueue(y * W + x); m[y * W + x] = to;
            void Try(int a, int b) { if (a < 0 || b < 0 || a >= W || b >= H || m[b * W + a] == to) return; m[b * W + a] = to; q.Enqueue(b * W + a); }
            while (q.Count > 0) { int i = q.Dequeue(), a = i % W, b = i / W; Try(a + 1, b); Try(a - 1, b); Try(a, b + 1); Try(a, b - 1); }
            dirty = true;
        }

        private void Redraw()
        {
            dirty = false; const int K = 4;
            if (tex == null) tex = new Texture2D(W * K, H * K, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            var px = new Color32[W * K * H * K];
            Color32 dirt = new(122, 79, 48, 255), dark = new(92, 58, 36, 255), grass = new(107, 176, 60, 255), lip = new(169, 220, 90, 255), deep = new(75, 139, 44, 255);
            for (int y = 0; y < H * K; y++) for (int x = 0; x < W * K; x++)
                {
                    int cx = x / K, cy = y / K; Color32 c;
                    if (m[cy * W + cx])
                    {
                        int up = 0; while (up < 12 && (y + up + 1) / K < H && m[(y + up + 1) / K * W + cx]) up++;   // cuánto falta para salir al aire
                        int g = 5 + (x * 7 + cy * 3) % 3;
                        c = up == 0 ? lip : up < g - 2 ? grass : up < g ? deep : (x * 5 + y * 11) % 37 < 3 || (x / 3 + y / 5) % 13 == 0 ? dark : dirt;
                    }
                    else { float k = y / (float)(H * K); c = Color.Lerp(new Color(0.78f, 0.88f, 0.86f), new Color(0.45f, 0.66f, 0.84f), k); if (cx % 16 == 0 && x % K == 0 || cy % 16 == 0 && y % K == 0) c = Color.Lerp(c, Color.white, 0.25f); }
                    px[y * W * K + x] = c;
                }
            tex.SetPixels32(px); tex.Apply(false);
        }

        // ---------------------------------------------------------------- pantalla
        private void OnGUI()
        {
            GUI.depth = -42; TrenchGUI.Begin(1440f, 1080f); FullScreen(); var e = Event.current;
            float vw = TrenchGUI.VW, vh = TrenchGUI.VH; Fill(new Rect(0f, 0f, vw, vh), Cream);
            float cell = Mathf.Min((vw - 112f) / W, (vh - 400f) / H), X = (vw - cell * W) * 0.5f; float right = X + cell * W;
            Txt(new Rect(X, 24f, 700f, 84f), "Dibuja tu mapa", Heavy, 68, Ink, TextAnchor.MiddleLeft);
            bool back = Button(new Rect(right - 150f, 34f, 150f, 62f), "Volver", false, 30, "map_volver", Tone.Ink);
            if (Button(new Rect(right - 470f, 34f, 306f, 62f), "Jugar en este mapa", false, 30, "map_jugar", Tone.Red)) { if (DrawnMap.Playable(m)) { Close(true); TrenchGUI.End(); return; } Say("Falta suelo donde poner las ratas"); }

            // ---- el lienzo y el mar ----
            var cv = new Rect(X, 118f, cell * W, cell * H); Fill(new Rect(cv.x - 5f, cv.y - 5f, cv.width + 10f, cv.height + 34f), Ink);
            Fill(new Rect(cv.x, cv.yMax, cv.width, 24f), new Color(0.2f, 0.47f, 0.68f));
            for (int i = 0; i < 40; i++) Fill(new Rect(cv.x + cv.width * i / 40f, cv.yMax + 4f + Mathf.Sin(Time.unscaledTime * 2f + i) * 2.5f, cv.width / 40f * 0.55f, 4f), new Color(0.72f, 0.88f, 0.94f));
            if (dirty && e.type == EventType.Repaint) Redraw();
            if (e.type == EventType.Repaint && tex != null) GUI.DrawTexture(cv, tex, ScaleMode.StretchToFill, false);
            if (e.type == EventType.MouseUp) down = false;
            var at = new Vector2Int(Mathf.FloorToInt((e.mousePosition.x - cv.x) / cell), H - 1 - Mathf.FloorToInt((e.mousePosition.y - cv.y) / cell));
            bool inside = cv.Contains(e.mousePosition), on = !(erase ^ e.button == 1);
            if (e.type == EventType.MouseDown && inside) { Remember(); if (fill) { Flood(at.x, at.y, on); if (mirror) Flood(W - 1 - at.x, at.y, on); } else { down = true; last = at; Dab(at.x, at.y, on); } e.Use(); }
            else if (e.type == EventType.MouseDrag && down) { Stroke(last, at, on); last = at; e.Use(); }
            if (e.type == EventType.Repaint && inside && !fill)
            {
                float d = Sizes[brush] * cell; var c = erase ? (Color)Red : (Color)Ink; var o = new Rect(e.mousePosition.x - d * 0.5f, e.mousePosition.y - d * 0.5f, d, d);
                Fill(new Rect(o.x, o.y, d, 3f), c); Fill(new Rect(o.x, o.yMax - 3f, d, 3f), c); Fill(new Rect(o.x, o.y, 3f, d), c); Fill(new Rect(o.xMax - 3f, o.y, 3f, d), c);
            }

            // ---- herramientas ----
            float y = cv.yMax + 48f, x = X, bh = 58f;
            bool B(float w, string s, bool sel, string key, Tone t = Tone.Sand) { var r = new Rect(x, y, w, bh); x += w + 10f; return Button(r, s, sel, 27, key, t); }
            if (B(130f, "Tierra", !erase && !fill, "map_tierra")) { erase = false; fill = false; }
            if (B(130f, "Borrar", erase && !fill, "map_borrar")) { erase = true; fill = false; }
            if (B(130f, "Rellenar", fill, "map_cubo")) fill = !fill;
            x += 16f; for (int i = 0; i < 3; i++) if (B(100f, i == 0 ? "Fino" : i == 1 ? "Medio" : "Gordo", brush == i, "map_t" + i)) brush = i;
            x += 16f; if (B(130f, "Espejo", mirror, "map_espejo")) mirror = !mirror;
            if (B(150f, "Deshacer", false, "map_deshacer") || e.type == EventType.KeyDown && e.keyCode == KeyCode.Z && (e.control || e.command)) { if (undo.Count > 0) { m = undo[^1]; undo.RemoveAt(undo.Count - 1); dirty = changed = true; } }
            if (B(150f, "Vaciar", false, "map_vaciar", Tone.Ink)) Swap(new bool[W * H]);
            y += bh + 14f; x = X;

            // ---- empezar desde, huecos y código ----
            var st = new Rect(x, y, 400f, bh); Fill(st, Sand); int step = 0;
            if (ArrowButton(new Rect(st.x, y, 50f, bh), -1, "map_de_menos")) step = -1; if (ArrowButton(new Rect(st.xMax - 50f, y, 50f, bh), 1, "map_de_mas")) step = 1;
            Txt(new Rect(st.x + 50f, y, 300f, bh), from < 0 ? Loc.T("Empezar desde…") : from == 0 ? Loc.T("Calavera") : Loc.T(MatchRules.MapShapeName((int)Starts[from - 1])), Body, 27, Ink, TextAnchor.MiddleCenter);
            if (step != 0) { from = ((from < 0 ? step > 0 ? 0 : Starts.Length : from + step) + Starts.Length + 1) % (Starts.Length + 1); Swap(from == 0 ? DrawnMap.Skull() : DrawnMap.From(Starts[from - 1], Random.Range(1, 99999))); }
            x = st.xMax + 26f;
            for (int i = 0; i < DrawnMap.Slots; i++) if (B(62f, (i + 1).ToString(), slot == i, "map_h" + i) && slot != i) { Save(); slot = i; m = DrawnMap.Load(i); undo.Clear(); dirty = true; }
            x += 16f;
            if (B(200f, "Copiar código", false, "map_copiar")) { GUIUtility.systemCopyBuffer = DrawnMap.Pack(m); Say("Copiado: pégaselo a quien quieras"); }
            if (B(200f, "Pegar código", false, "map_pegar")) { var got = DrawnMap.Unpack(GUIUtility.systemCopyBuffer); if (got != null) { Swap(got); Say("¡Mapa pegado!"); } else Say("Lo que has copiado no es un mapa"); }
            y += bh + 12f;
            bool ok = DrawnMap.Playable(m); string tip = Time.unscaledTime < noteUntil ? note : !ok ? "Falta suelo donde poner las ratas" : "Clic: pintar. Clic derecho: borrar. Lo que dejes flotando se queda flotando, y donde no haya nada, mar.";
            Txt(new Rect(X, y, cv.width, 38f), tip, Body, 27, Time.unscaledTime < noteUntil || !ok ? Red : Soft, TextAnchor.MiddleLeft);

            if (back || e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape || TrenchGUI.PadBack()) { if (e.type == EventType.KeyDown) e.Use(); Close(false); }
            if (e.isMouse || e.type == EventType.ScrollWheel) e.Use();   // lo de debajo no se entera
            TrenchGUI.End();
        }

        /// <summary>SOLO PRUEBAS.</summary>
        public static bool[] TestMap { get => instance.m; set { instance.Swap(value); } }
        public static void TestTool(bool er, bool mir, int size) { instance.erase = er; instance.mirror = mir; instance.brush = size; }
        public static void TestStroke(Vector2Int a, Vector2Int b) { instance.Remember(); instance.Stroke(a, b, !instance.erase); }
        public static void TestClose(bool play) => instance.Close(play);
    }
}
