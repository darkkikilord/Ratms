using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — RATAS DIBUJADAS A MANO (editor de píxeles de "Mi equipo").
    ///
    ///  · Cada dibujo es una rejilla de 32×32 con 16 colores (0 = vacío), con
    ///    los pies en la fila 1 y el centro del cuerpo en la columna 14-15, como
    ///    las ratas de siempre. Se guarda en este PC (PlayerPrefs <c>team_art_i</c>).
    ///  · En el aspecto de la rata (<see cref="RatLook.art"/>) el número 1-4
    ///    significa "el dibujo de MI rata 1-4". Al entrar en una sala, cada
    ///    jugador manda sus dibujos al anfitrión ("ratms_art"); el anfitrión les
    ///    da un número para toda la partida (1-31) y los reparte a todos
    ///    ("ratms_art_all"). Al aparecer las ratas, el anfitrión cambia el número
    ///    local por el bueno (<see cref="ServerResolve"/>): así todos ven lo mismo.
    ///  · <see cref="RatAppearance"/> pinta los dibujos en vez de la rata por
    ///    piezas (con su contorno, el ribete del equipo y un pasito al andar).
    /// </summary>
    public class CustomRatArt : MonoBehaviour
    {
        public const int S = 32;

        /// <summary>Paleta común (índice 0 = vacío).</summary>
        public static readonly Color32[] Palette =
        {
            new Color32(0, 0, 0, 0),
            new Color32(22, 18, 18, 255),  new Color32(120, 116, 112, 255), new Color32(196, 192, 184, 255), new Color32(250, 248, 240, 255),
            new Color32(112, 86, 62, 255), new Color32(170, 128, 86, 255), new Color32(232, 150, 150, 255), new Color32(196, 40, 40, 255),
            new Color32(244, 140, 40, 255), new Color32(250, 214, 64, 255), new Color32(80, 170, 70, 255), new Color32(40, 96, 60, 255),
            new Color32(70, 130, 220, 255), new Color32(40, 50, 110, 255), new Color32(160, 80, 200, 255),
        };

        // ==============================================================
        //  DIBUJOS DE ESTE PC (los de "Mi equipo")
        // ==============================================================
        public static byte[] LoadSlot(int slot)
        {
            string s = PlayerPrefs.GetString($"team_art_{slot}", "");
            if (s.Length == 0) return null;
            try { return Unpack(Convert.FromBase64String(s)); } catch { return null; }
        }

        public static void SaveSlot(int slot, byte[] idx)
        {
            if (idx == null) { PlayerPrefs.DeleteKey($"team_art_{slot}"); return; }
            PlayerPrefs.SetString($"team_art_{slot}", Convert.ToBase64String(Pack(idx)));
            localVersion++;
        }

        public static bool HasSlot(int slot) => PlayerPrefs.HasKey($"team_art_{slot}");

        /// <summary>4 bits por píxel: 512 bytes.</summary>
        public static byte[] Pack(byte[] idx)
        {
            var b = new byte[S * S / 2];
            for (int i = 0; i < b.Length; i++) b[i] = (byte)((idx[i * 2] & 15) | ((idx[i * 2 + 1] & 15) << 4));
            return b;
        }

        public static byte[] Unpack(byte[] b)
        {
            if (b == null || b.Length < S * S / 2) return null;
            var idx = new byte[S * S];
            for (int i = 0; i < S * S / 2; i++) { idx[i * 2] = (byte)(b[i] & 15); idx[i * 2 + 1] = (byte)(b[i] >> 4); }
            return idx;
        }

        // ==============================================================
        //  REGISTRO DE LA PARTIDA (id 1-31 → dibujo)
        // ==============================================================
        private static readonly Dictionary<int, byte[]> arts = new();
        private static readonly Dictionary<(ulong client, int slot), int> serverIds = new();
        private static readonly Dictionary<(int id, uint team), Sprite[]> frameCache = new();
        private static int nextId = 1;
        private static int localVersion;
        /// <summary>Sube cada vez que llega un dibujo nuevo (las ratas se repintan).</summary>
        public static int Version { get; private set; }

        /// <summary>(Servidor) Cambia "el dibujo de mi rata N" por el número de la partida (o 0 si no llegó).</summary>
        public static ulong ServerResolve(ulong ownerClient, ulong look)
        {
            if (look == 0) return look;
            var l = RatLook.Unpack(look);
            if (l.art == 0) return look;
            l.art = serverIds.TryGetValue((ownerClient, l.art - 1), out int id) ? (byte)id : (byte)0;
            return l.Pack();
        }

        private static int ServerStore(ulong client, int slot, byte[] idx)
        {
            if (!serverIds.TryGetValue((client, slot), out int id))
            {
                if (nextId > 31) return 0;
                id = nextId++;
                serverIds[(client, slot)] = id;
            }
            Put(id, idx);
            return id;
        }

        private static void Put(int id, byte[] idx)
        {
            arts[id] = idx;
            var dead = new List<(int, uint)>();
            foreach (var k in frameCache.Keys) if (k.id == id) dead.Add(k);
            foreach (var k in dead) frameCache.Remove(k);
            Version++;
        }

        /// <summary>SOLO PRUEBAS: mete un dibujo con ese número.</summary>
        public static void TestPut(int id, byte[] idx) => Put(id, idx);

        public static bool Has(int id) => id > 0 && arts.ContainsKey(id);
        public static byte[] Get(int id) => arts.TryGetValue(id, out var a) ? a : null;

        // ==============================================================
        //  FOTOGRAMAS (como los de RatAppearance)
        // ==============================================================
        /// <summary>
        ///  Fotogramas de un dibujo en el orden de <c>RatAppearance.Frame</c>
        ///  (quieta ×2, parpadeo, andar ×4, aire, dolor).
        /// </summary>
        public static Sprite[] Frames(int id, Color32 team, int count, Vector2 pivot)
        {
            var idx = Get(id);
            if (idx == null) return null;
            uint key = (uint)((team.r << 16) | (team.g << 8) | team.b);
            if (frameCache.TryGetValue((id, key), out var cached)) return cached;
            var res = new Sprite[count];
            for (int f = 0; f < count; f++)
            {
                int legShift = f >= 3 && f <= 6 ? (f % 2 == 0 ? 1 : -1) : 0;   // andar: las patas van y vienen
                int bob = (f == 1 || f == 4 || f == 6) ? 1 : 0;                   // respirar / botar
                res[f] = ToSprite(idx, team, legShift, bob, hurt: f == count - 1, pivot);
            }
            frameCache[(id, key)] = res;
            return res;
        }

        /// <summary>Dibujo → sprite con contorno oscuro y ribete del equipo.</summary>
        public static Sprite ToSprite(byte[] idx, Color32 team, int legShift, int bob, bool hurt, Vector2 pivot)
        {
            var src = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int sx = x, sy = y;
                    if (y <= 5) sx = x - legShift;            // patas (6 filas de abajo)
                    else if (y > 6 && bob > 0) sy = y + bob;  // el resto baja un píxel
                    if (sx < 0 || sy < 0 || sx >= S || sy >= S) continue;
                    var c = Palette[idx[sy * S + sx] & 15];
                    if (hurt && c.a > 0) c = Color32.Lerp(c, new Color32(255, 60, 60, 255), 0.35f);
                    src[y * S + x] = c;
                }
            var px = (Color32[])src.Clone();
            var outline = new Color32(20, 15, 16, 255);
            bool Solid(int x, int y) => x >= 0 && y >= 0 && x < S && y < S && src[y * S + x].a > 0;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                    if (src[y * S + x].a == 0 && (Solid(x - 1, y) || Solid(x + 1, y) || Solid(x, y - 1) || Solid(x, y + 1))) px[y * S + x] = outline;
            var rim = new Color32(team.r, team.g, team.b, 150);
            var withRim = (Color32[])px.Clone();
            bool Out(int x, int y) => x >= 0 && y >= 0 && x < S && y < S && px[y * S + x].a == 255 && src[y * S + x].a == 0;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                    if (px[y * S + x].a == 0 && (Out(x - 1, y) || Out(x + 1, y) || Out(x, y - 1) || Out(x, y + 1))) withRim[y * S + x] = rim;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(withRim);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(pivot.x / S, pivot.y / S), 32f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Trozos para reventar una rata dibujada (rejilla 3×2 de lo que haya pintado).</summary>
        public static List<(Sprite sprite, Vector2 offsetPx)> GridChunks(int id, Color32 team, bool right, Vector2 pivot)
        {
            var res = new List<(Sprite, Vector2)>();
            var idx = Get(id);
            if (idx == null) return res;
            for (int gy = 0; gy < 2; gy++)
                for (int gx = 0; gx < 3; gx++)
                {
                    var part = new byte[S * S];
                    int n = 0; float sx = 0f, sy = 0f;
                    for (int y = gy * 16; y < gy * 16 + 16; y++)
                        for (int x = gx * 11; x < Mathf.Min(S, gx * 11 + 11); x++)
                        {
                            int i = y * S + x;
                            if (idx[i] == 0) continue;
                            part[i] = idx[i]; n++; sx += x + 0.5f; sy += y + 0.5f;
                        }
                    if (n < 6) continue;
                    // El borde del corte, en carne viva
                    for (int i = 0; i < S * S; i++)
                    {
                        if (part[i] == 0) continue;
                        int x = i % S, y = i / S;
                        bool edge = (x % 11 == 0 && gx > 0) || (x % 11 == 10 && gx < 2) || (y == 15 && gy == 0) || (y == 16 && gy == 1);
                        if (edge) part[i] = (byte)((x + y) % 3 == 0 ? 7 : 8);
                    }
                    float cx = sx / n, cy = sy / n;
                    if (!right)
                    {
                        for (int y = 0; y < S; y++) for (int x = 0; x < S / 2; x++) { int a = y * S + x, b = y * S + S - 1 - x; (part[a], part[b]) = (part[b], part[a]); }
                        cx = S - cx;
                    }
                    var spr = ToSprite(part, team, 0, 0, false, new Vector2(cx, cy));
                    float pivotX = right ? pivot.x : S - pivot.x;
                    res.Add((spr, new Vector2(cx - pivotX, cy - pivot.y)));
                }
            return res;
        }

        // ==============================================================
        //  RED
        // ==============================================================
        private static CustomRatArt instance;
        private NetworkManager registeredFor;
        private int sentVersion = -1;
        private readonly HashSet<ulong> greeted = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("[DibujosDeRatas]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CustomRatArt>();
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: CustomRatArt.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening)
            {
                if (registeredFor != null) { registeredFor = null; sentVersion = -1; greeted.Clear(); }
                return;
            }
            if (registeredFor != nm)
            {
                registeredFor = nm;
                arts.Clear(); serverIds.Clear(); frameCache.Clear(); nextId = 1; Version++;
                nm.CustomMessagingManager.RegisterNamedMessageHandler("ratms_art", OnArtFromClient);
                nm.CustomMessagingManager.RegisterNamedMessageHandler("ratms_art_all", OnArtFromServer);
            }
            if (nm.IsServer)
            {
                // Los del anfitrión, directamente; y a quien entra, todos los que ya hay.
                if (sentVersion != localVersion)
                {
                    sentVersion = localVersion;
                    for (int s = 0; s < 4; s++) { var a = LoadSlot(s); if (a != null) Broadcast(ServerStore(nm.LocalClientId, s, a), a); }
                }
                foreach (var id in nm.ConnectedClientsIds)
                {
                    if (id == nm.LocalClientId || !greeted.Add(id)) continue;
                    foreach (var kv in arts) SendTo(id, kv.Key, kv.Value);
                }
            }
            else if (nm.IsConnectedClient && sentVersion != localVersion)
            {
                sentVersion = localVersion;
                for (int s = 0; s < 4; s++)
                {
                    var a = LoadSlot(s);
                    if (a == null) continue;
                    using var w = new FastBufferWriter(600, Allocator.Temp);
                    w.WriteValueSafe((byte)s);
                    var packed = Pack(a);
                    w.WriteBytesSafe(packed);
                    nm.CustomMessagingManager.SendNamedMessage("ratms_art", NetworkManager.ServerClientId, w, NetworkDelivery.ReliableFragmentedSequenced);
                }
            }
        }

        private void OnArtFromClient(ulong sender, FastBufferReader r)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;
            r.ReadValueSafe(out byte slot);
            if (slot > 3) return;
            var packed = new byte[S * S / 2];
            r.ReadBytesSafe(ref packed, packed.Length);
            var idx = Unpack(packed);
            if (idx == null) return;
            int id = ServerStore(sender, slot, idx);
            if (id > 0) Broadcast(id, idx);
        }

        private void OnArtFromServer(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out byte id);
            var packed = new byte[S * S / 2];
            r.ReadBytesSafe(ref packed, packed.Length);
            var idx = Unpack(packed);
            if (idx != null && id > 0) Put(id, idx);
        }

        private static void Broadcast(int id, byte[] idx)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || id <= 0) return;
            foreach (var c in nm.ConnectedClientsIds) if (c != nm.LocalClientId) SendTo(c, id, idx);
        }

        private static void SendTo(ulong client, int id, byte[] idx)
        {
            var nm = NetworkManager.Singleton;
            using var w = new FastBufferWriter(600, Allocator.Temp);
            w.WriteValueSafe((byte)id);
            w.WriteBytesSafe(Pack(idx));
            nm.CustomMessagingManager.SendNamedMessage("ratms_art_all", client, w, NetworkDelivery.ReliableFragmentedSequenced);
        }
    }
}
