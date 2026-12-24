using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — TU BANDERA (18×12, pintada a mano) y TUS ÚLTIMAS PALABRAS (qué dicen tus ratas al morir,
    ///  al ganar y al fallar). Se guardan en este PC, viajan con «Mi equipo» y al empezar la partida el
    ///  anfitrión reparte las de todos (<see cref="NetworkTurnManager"/>, Story). El hueco sin pintar es
    ///  del color del equipo: así, juegues con el que juegues, la bandera sigue siendo de los tuyos.
    /// </summary>
    public static class TeamFlag
    {
        public const int W = 18, H = 12, Bytes = W * H / 2, MaxLine = 44;
        public const int Death = 0, Win = 1, Miss = 2;

        // ---------------------------------------------------------------- lo mío
        /// <summary>SOLO PRUEBAS: se usa en vez de lo guardado (no toca lo de Lucy).</summary>
        public static byte[] TestFlag; public static string[] TestLines;

        public static byte[] LoadLocal()
        {
            if (TestFlag != null) return TestFlag;
            string s = PlayerPrefs.GetString("team_flag", "");
            if (s.Length == 0) return null;
            try { return Unpack(Convert.FromBase64String(s)); } catch { return null; }
        }
        public static void SaveLocal(byte[] idx)
        {
            if (Career.TestMode) return;
            if (idx == null || Array.TrueForAll(idx, b => b == 0)) PlayerPrefs.DeleteKey("team_flag");
            else PlayerPrefs.SetString("team_flag", Convert.ToBase64String(Pack(idx)));
        }
        public static string MyLine(int which) => TestLines != null ? TestLines[which] : PlayerPrefs.GetString("team_line" + which, "");
        public static void SetMyLine(int which, string v) { if (!Career.TestMode) PlayerPrefs.SetString("team_line" + which, Clean(v)); }
        /// <summary>Sin saltos ni marcas raras, y corta.</summary>
        public static string Clean(string s)
        {
            s = (s ?? "").Replace('\n', ' ').Replace('\r', ' ').Replace("<", "").Replace(">", "").Trim();
            return s.Length > MaxLine ? s.Substring(0, MaxLine) : s;
        }

        public static byte[] Pack(byte[] idx)
        {
            var b = new byte[Bytes];
            for (int i = 0; i < Bytes; i++) b[i] = (byte)(idx[i * 2] & 15 | (idx[i * 2 + 1] & 15) << 4);
            return b;
        }
        public static byte[] Unpack(byte[] b)
        {
            if (b == null || b.Length != Bytes) return null;
            var idx = new byte[W * H];
            for (int i = 0; i < Bytes; i++) { idx[i * 2] = (byte)(b[i] & 15); idx[i * 2 + 1] = (byte)(b[i] >> 4); }
            return idx;
        }

        // ---------------------------------------------------------------- las de la partida
        private static readonly Dictionary<int, byte[]> flags = new();
        private static readonly Dictionary<int, string[]> lines = new();
        public static int Version { get; private set; }
        public static void ClearMatch() { flags.Clear(); lines.Clear(); Version++; }
        public static void SetTeam(int team, byte[] packed, string[] said) { flags[team] = Unpack(packed); lines[team] = said; Version++; }
        public static bool HasTeam(int team) => lines.ContainsKey(team);
        public static string Line(int team, int which) => lines.TryGetValue(team, out var l) && l != null && which < l.Length ? l[which] ?? "" : "";
        /// <summary>La bandera de un equipo; quien no ha pintado ninguna lleva una de las de siempre.</summary>
        public static byte[] Of(int team) => flags.TryGetValue(team, out var f) && f != null ? f : Preset(team);

        // ---------------------------------------------------------------- dibujo
        private static readonly Dictionary<(int, int), Texture2D> cache = new();
        public static Texture2D Tex(int team) => Tex(Of(team), RatAppearance.ColorForTeam(Mathf.Max(0, team)));
        public static Texture2D Tex(byte[] idx, Color32 back)
        {
            int h = 17; foreach (var b in idx) h = unchecked(h * 31 + b);
            var key = (h, back.r << 16 | back.g << 8 | back.b);
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            if (cache.Count > 40) { foreach (var o in cache.Values) if (o != null) UnityEngine.Object.Destroy(o); cache.Clear(); }
            t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) { px[i] = idx[i] == 0 ? back : CustomRatArt.Palette[idx[i]]; px[i].a = 255; }
            t.SetPixels32(px); t.Apply(false);
            return cache[key] = t;
        }

        // ---------------------------------------------------------------- las de siempre
        public const int Presets = 8;
        public static byte[] Preset(int k)
        {
            const byte Ink = 1, Bone = 4, Red = 8, Gold = 10, Pink = 7;
            var p = new byte[W * H];
            void Box(int x, int y, int w, int h, byte c) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if (i >= 0 && j >= 0 && i < W && j < H) p[j * W + i] = c; }
            void Oval(float cx, float cy, float rx, float ry, byte c) { for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { float u = (i - cx) / rx, v = (j - cy) / ry; if (u * u + v * v <= 1f) p[j * W + i] = c; } }
            switch (((k % Presets) + Presets) % Presets)
            {
                case 0:   // calavera de rata
                    Oval(5, 9, 2.3f, 2.3f, Bone); Oval(12, 9, 2.3f, 2.3f, Bone); Oval(8.5f, 6, 4.6f, 3.7f, Bone); Box(7, 1, 4, 2, Bone);
                    Box(6, 6, 2, 2, Ink); Box(10, 6, 2, 2, Ink); Box(8, 4, 2, 1, Ink); Box(8, 1, 2, 1, Ink); Box(5, 9, 1, 1, Pink); Box(12, 9, 1, 1, Pink); break;
                case 1:   // queso
                    for (int i = 0; i < 12; i++) Box(3 + i, 2, 1, 2 + i / 2, Gold);
                    Box(3, 2, 12, 1, 9); Oval(8, 4, 1.1f, 1.1f, 9); Oval(12, 6, 1.4f, 1.4f, 9); Box(11, 3, 1, 1, 9); break;
                case 2:   // huesos cruzados
                    for (int i = 0; i < 10; i++) { Box(4 + i, 1 + i, 2, 1, Bone); Box(12 - i, 1 + i, 2, 1, Bone); }
                    foreach (var (x, y) in new[] { (3, 1), (4, 0), (13, 0), (14, 1), (3, 10), (4, 11), (13, 11), (14, 10) }) Box(x, y, 2, 1, Bone); break;
                case 3:   // franjas
                    for (int j = 0; j < H; j += 4) Box(0, j, W, 2, Bone); break;
                case 4:   // el zarpazo
                    for (int c = 0; c < 3; c++) for (int j = 0; j < 9; j++) Box(4 + c * 4 + j / 3, 10 - j, 2, 1, Ink); break;
                case 5:   // diana
                    Oval(8.5f, 5.5f, 5.4f, 5.4f, Bone); Oval(8.5f, 5.5f, 3.6f, 3.6f, Red); Oval(8.5f, 5.5f, 1.7f, 1.7f, Bone); break;
                case 6:   // un ojo que no se cierra
                    Oval(8.5f, 5.5f, 7f, 3.6f, Bone); Oval(8.5f, 5.5f, 2.8f, 2.8f, Gold); Box(8, 4, 2, 4, Ink); break;
                default:  // cruz
                    Box(7, 0, 4, H, Bone); Box(0, 4, W, 4, Bone); break;
            }
            return p;
        }
    }
}
