using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.51 — ICONO DE JUGADOR dibujado a mano (16×16, con la paleta de
    ///  <see cref="CustomRatArt"/>). Se dibuja en "Mi equipo" → «Mi icono» y se
    ///  guarda en este PC. En la sala online viaja con el saludo de cada
    ///  jugador (<see cref="LobbySync"/>) y todos lo ven junto a su nombre.
    /// </summary>
    public static class PlayerIcon
    {
        public const int S = 16;
        public const int PackedBytes = S * S / 2;   // 4 bits por píxel = 128 bytes
        private const string Pref = "player_icon";

        private static readonly Dictionary<ulong, byte[]> byClient = new();
        private static readonly Dictionary<string, Texture2D> texCache = new();

        // ---------------- El mío ----------------
        /// <summary>SOLO PRUEBAS: icono que se usa en vez del guardado (no toca las preferencias de Lucy).</summary>
        public static byte[] TestOverride;

        public static byte[] LoadLocal()
        {
            if (TestOverride != null) return TestOverride;
            string s = PlayerPrefs.GetString(Pref, "");
            if (s.Length == 0) return null;
            try { return Unpack(Convert.FromBase64String(s)); } catch { return null; }
        }

        public static void SaveLocal(byte[] idx)
        {
            if (idx == null || IsEmpty(idx)) PlayerPrefs.DeleteKey(Pref);
            else PlayerPrefs.SetString(Pref, Convert.ToBase64String(Pack(idx)));
            PlayerPrefs.Save();
        }

        /// <summary>Firma corta del icono (para reenviarlo si cambia).</summary>
        public static string LocalSig => TestOverride != null ? "test" : PlayerPrefs.GetString(Pref, "");

        public static bool IsEmpty(byte[] idx)
        {
            if (idx == null) return true;
            foreach (var b in idx) if (b != 0) return false;
            return true;
        }

        // ---------------- Empaquetado ----------------
        public static byte[] Pack(byte[] idx)
        {
            var b = new byte[PackedBytes];
            for (int i = 0; i < b.Length; i++) b[i] = (byte)((idx[i * 2] & 15) | ((idx[i * 2 + 1] & 15) << 4));
            return b;
        }

        public static byte[] Unpack(byte[] b)
        {
            if (b == null || b.Length < PackedBytes) return null;
            var idx = new byte[S * S];
            for (int i = 0; i < PackedBytes; i++) { idx[i * 2] = (byte)(b[i] & 15); idx[i * 2 + 1] = (byte)(b[i] >> 4); }
            return idx;
        }

        // ---------------- Los de la sala ----------------
        public static void Set(ulong clientId, byte[] packed)
        {
            if (packed == null || packed.Length < PackedBytes) byClient.Remove(clientId);
            else byClient[clientId] = packed;
        }

        public static byte[] PackedOf(ulong clientId) => byClient.TryGetValue(clientId, out var p) ? p : null;

        public static void ClearAll() => byClient.Clear();

        /// <summary>Textura del icono de ese jugador (null si no tiene).</summary>
        public static Texture2D TextureOf(ulong clientId)
        {
            var p = PackedOf(clientId);
            return p == null ? null : TextureFromPacked(p);
        }

        public static Texture2D TextureFromPacked(byte[] packed)
        {
            string key = Convert.ToBase64String(packed);
            if (texCache.TryGetValue(key, out var t) && t != null) return t;
            var idx = Unpack(packed);
            if (idx == null) return null;
            t = TextureFromIndices(idx);
            texCache[key] = t;
            return t;
        }

        public static Texture2D TextureFromIndices(byte[] idx)
        {
            var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var cols = new Color32[S * S];
            for (int i = 0; i < cols.Length; i++) cols[i] = CustomRatArt.Palette[idx[i] & 15];
            t.SetPixels32(cols);
            t.Apply();
            return t;
        }

        /// <summary>Dibuja el icono (con marquito) en IMGUI. Devuelve false si ese jugador no tiene.</summary>
        public static bool Draw(Rect r, ulong clientId)
        {
            var t = TextureOf(clientId);
            if (t == null) return false;
            if (Event.current.type != EventType.Repaint) return true;
            var c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(r.x - 2f, r.y - 2f, r.width + 4f, r.height + 4f), Texture2D.whiteTexture);
            GUI.color = c;
            GUI.DrawTexture(r, t);
            return true;
        }
    }
}
