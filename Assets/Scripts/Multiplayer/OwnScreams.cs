using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — TUS PROPIOS GRITOS: grabas con el micro y tus ratas gritan con TU voz.
    ///
    ///  · Hay cuatro (<see cref="Slot"/>): el ¡ay!, la muerte, el susto y la risa. El que no
    ///    grabes sigue siendo la voz inventada de siempre (<see cref="RatVoice"/>).
    ///  · Se guardan en este PC, en la carpeta «gritos» de los datos del juego, y no salen de
    ///    él salvo hacia la gente que esté en TU sala. No pasan por ninguna web.
    ///  · Pesan poco: 16 kHz comprimidos a la cuarta parte (ADPCM), 2 segundos = 16 KB. Van en
    ///    trocitos y sin prisa para no atascar la partida: del jugador al anfitrión
    ///    («ratms_grito») y del anfitrión a todos («ratms_grito_all»).
    ///  · Cada rata los dice más agudos o más graves según su tamaño.
    ///  · Se pueden callar los de los demás: todos (Opciones) o los de un jugador (en la sala).
    ///
    ///  El micro solo se enciende mientras se graba: eso está en <see cref="Ratms.UI.ScreamStudio"/>.
    /// </summary>
    public class OwnScreams : MonoBehaviour
    {
        public enum Slot : byte { Dolor, Muerte, Susto, Risa }
        public const int Slots = 4, Rate = 16000;
        public const float MaxSeconds = 2f;
        private const int Header = 4, MaxBytes = Header + 2 + Rate, Chunk = 900;

        // ==============================================================
        //  LOS DE ESTE PC
        // ==============================================================
        private static readonly byte[][] mine = new byte[Slots][];
        private static bool loaded;
        private static int localVersion;
        private static string Folder => Path.Combine(Application.persistentDataPath, "gritos");
        private static string FileOf(int slot) => Path.Combine(Folder, $"{(Slot)slot}.grito");
        /// <summary>Solo pruebas: no toca los ficheros de verdad.</summary>
        public static bool TestNoDisk;

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            if (TestNoDisk) return;
            for (int i = 0; i < Slots; i++)
                try { if (File.Exists(FileOf(i))) { var b = File.ReadAllBytes(FileOf(i)); if (Valid(b)) mine[i] = b; } }
                catch (Exception e) { Debug.LogWarning($"[Gritos] No se pudo leer {(Slot)i}: {e.Message}"); }
        }

        public static bool Has(int slot) { Load(); return mine[slot] != null; }
        public static byte[] Mine(int slot) { Load(); return mine[slot]; }

        /// <summary>Guarda un grito (o lo borra, con null). Si hay sala abierta, les llega a los demás.</summary>
        public static bool Save(int slot, byte[] blob)
        {
            Load();
            if (blob != null && !Valid(blob)) return false;
            try
            {
                if (!TestNoDisk)
                {
                    Directory.CreateDirectory(Folder);
                    if (blob == null) File.Delete(FileOf(slot)); else File.WriteAllBytes(FileOf(slot), blob);
                }
            }
            catch (Exception e) { Debug.LogWarning($"[Gritos] No se pudo guardar {(Slot)slot}: {e.Message}"); return false; }
            mine[slot] = blob;
            Forget((LocalKey, slot));
            localVersion++;
            return true;
        }

        // ==============================================================
        //  FORMATO: [versión][tono][muestras, 2 bytes] + ADPCM
        // ==============================================================
        /// <summary>Tonos que se pueden elegir al grabar (el 2 es el natural).</summary>
        public static readonly float[] Pitches = { 0.62f, 0.8f, 1f, 1.3f, 1.7f };

        private static bool Valid(byte[] b)
        {
            if (b == null || b.Length < Header + 8 || b.Length > MaxBytes || b[0] != 1 || b[1] >= Pitches.Length) return false;
            int n = b[2] | (b[3] << 8);
            return n > 100 && n <= Rate * MaxSeconds + 1 && b.Length == Header + (n + 1) / 2;
        }

        public static byte[] Encode(float[] s, int pitch)
        {
            int n = Mathf.Min(s.Length, (int)(Rate * MaxSeconds));
            var b = new byte[Header + (n + 1) / 2];
            b[0] = 1; b[1] = (byte)Mathf.Clamp(pitch, 0, Pitches.Length - 1); b[2] = (byte)(n & 255); b[3] = (byte)(n >> 8);
            int pred = 0, idx = 0;
            for (int i = 0; i < n; i++)
            {
                int step = Steps[idx], diff = Mathf.RoundToInt(Mathf.Clamp(s[i], -1f, 1f) * 32767f) - pred, code = 0;
                if (diff < 0) { code = 8; diff = -diff; }
                if (diff >= step) { code |= 4; diff -= step; }
                if (diff >= step >> 1) { code |= 2; diff -= step >> 1; }
                if (diff >= step >> 2) code |= 1;
                Next(code, ref pred, ref idx);
                b[Header + i / 2] |= (byte)(i % 2 == 0 ? code : code << 4);
            }
            return b;
        }

        public static float[] Decode(byte[] b)
        {
            int n = b[2] | (b[3] << 8), pred = 0, idx = 0;
            var s = new float[n];
            for (int i = 0; i < n; i++)
            {
                int v = b[Header + i / 2];
                Next(i % 2 == 0 ? v & 15 : v >> 4, ref pred, ref idx);
                s[i] = pred / 32768f;
            }
            return s;
        }

        private static void Next(int code, ref int pred, ref int idx)
        {
            int step = Steps[idx], d = step >> 3;
            if ((code & 4) != 0) d += step;
            if ((code & 2) != 0) d += step >> 1;
            if ((code & 1) != 0) d += step >> 2;
            pred = Mathf.Clamp((code & 8) != 0 ? pred - d : pred + d, -32768, 32767);
            idx = Mathf.Clamp(idx + ((code & 7) < 4 ? -1 : ((code & 7) - 3) * 2), 0, 88);
        }

        private static readonly int[] Steps =
        {
            7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253,
            279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026,
            4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767,
        };

        /// <summary>
        ///  De lo que ha oído el micro a un grito listo: a 16 kHz, sin los silencios de los
        ///  lados y a buen volumen. Devuelve null si no se ha oído nada.
        /// </summary>
        public static float[] Clean(float[] raw, int rate)
        {
            if (raw == null || raw.Length < rate / 10) return null;
            int n = (int)((long)raw.Length * Rate / rate);
            var s = new float[n];
            float ratio = rate / (float)Rate, mean = 0f;
            for (int i = 0; i < n; i++)   // media de las muestras que caben: baja de frecuencia sin que silbe
            {
                int from = Mathf.Min(raw.Length - 1, (int)(i * ratio)), to = Mathf.Clamp((int)((i + 1) * ratio), from + 1, raw.Length);
                float v = 0f;
                for (int k = from; k < to; k++) v += raw[k];
                s[i] = v / (to - from); mean += s[i];
            }
            mean /= Mathf.Max(1, n);
            float peak = 0f;
            for (int i = 0; i < n; i++) { s[i] -= mean; peak = Mathf.Max(peak, Mathf.Abs(s[i])); }
            if (peak < 0.01f) return null;

            // Dónde empieza y dónde acaba el grito (ventanas de 10 ms)
            const int win = Rate / 100;
            int wins = n / win, first = -1, last = -1;
            var rms = new float[wins];
            float top = 0f;
            for (int k = 0; k < wins; k++) { float e = 0f; for (int i = 0; i < win; i++) e += s[k * win + i] * s[k * win + i]; rms[k] = Mathf.Sqrt(e / win); top = Mathf.Max(top, rms[k]); }
            for (int k = 0; k < wins; k++) if (rms[k] > top * 0.12f) { if (first < 0) first = k; last = k; }
            if (first < 0) return null;
            int a = Mathf.Max(0, (first - 2) * win), z = Mathf.Min(n, Mathf.Min(a + (int)(Rate * MaxSeconds), (last + 7) * win));
            if (z - a < Rate / 12) return null;
            var o = new float[z - a];
            float g = 0.92f / peak;
            for (int i = 0; i < o.Length; i++)
            {
                float edge = Mathf.Min(1f, Mathf.Min(i / 80f, (o.Length - 1 - i) / 320f));
                o[i] = (float)Math.Tanh(s[a + i] * g * 1.5f) / 0.905f * edge * 0.98f;   // un poco apretado: los gritos flojos también se oyen
            }
            return o;
        }

        // ==============================================================
        //  SONAR
        // ==============================================================
        /// <summary>¿Suenan los gritos de los demás? (Opciones)</summary>
        public static bool OthersOn { get => PlayerPrefs.GetInt("opt_gritos_otros", 1) == 1; set => PlayerPrefs.SetInt("opt_gritos_otros", value ? 1 : 0); }
        /// <summary>Jugadores callados a mano (solo dura mientras no se cierre el juego).</summary>
        public static readonly HashSet<ulong> Muted = new();

        private const ulong LocalKey = ulong.MaxValue;
        private static readonly Dictionary<(ulong who, int slot), byte[]> remote = new();
        private static readonly Dictionary<(ulong who, int slot), AudioClip> clips = new();
        private static readonly AudioSource[] voices = new AudioSource[6];
        private static readonly Dictionary<int, (float until, Slot slot)> busyUntil = new();
        private static int Weight(Slot s) => s switch { Slot.Muerte => 3, Slot.Dolor => 2, Slot.Susto => 1, _ => 0 };
        /// <summary>Para las pruebas: cuántos han sonado y el último.</summary>
        public static int Played { get; private set; }
        public static (ulong who, Slot slot) Last { get; private set; }

        /// <summary>¿Ha mandado gritos este jugador?</summary>
        public static bool HasAny(ulong who) { for (int i = 0; i < Slots; i++) if (remote.ContainsKey((who, i))) return true; return false; }
        public static byte[] Of(ulong who, int slot) => remote.TryGetValue((who, slot), out var b) ? b : null;

        private static void Forget((ulong, int) key) { if (clips.Remove(key, out var c) && c != null) Destroy(c); }

        private static Slot? SlotOf(RatVoice.Kind k) => k switch
        {
            RatVoice.Kind.Ouch or RatVoice.Kind.Hurt => Slot.Dolor,
            RatVoice.Kind.Death or RatVoice.Kind.Splash => Slot.Muerte,
            RatVoice.Kind.Gasp or RatVoice.Kind.Panic => Slot.Susto,
            RatVoice.Kind.Laugh => Slot.Risa,
            _ => null,
        };

        /// <summary>
        ///  Si quien lleva esta rata ha grabado un grito para este momento, suena y devuelve true.
        ///  Si no, false: la rata usa su voz de siempre.
        /// </summary>
        public static bool TryPlay(NetworkPlayerMovement rat, ulong lookCode, RatVoice.Kind kind, float volume)
        {
            var slot = SlotOf(kind);
            if (slot == null || rat == null || rat.IsTestDummy) return false;
            var nm = NetworkManager.Singleton;
            if (nm == null) return false;
            bool own = rat.OwnerClientId == nm.LocalClientId;
            // En el mismo PC solo es «Mi equipo» el primero: los demás equipos son de otra persona.
            if (own && NetworkTurnManager.Instance != null && nm.ConnectedClientsIdsCount() <= 1 && rat.TeamIndex.Value != 0) return false;
            if (!own && (!OthersOn || Muted.Contains(rat.OwnerClientId))) return false;
            var key = (own ? LocalKey : rat.OwnerClientId, (int)slot.Value);
            byte[] blob = own ? Mine(key.Item2) : Of(rat.OwnerClientId, key.Item2);
            if (blob == null) return false;

            // Una rata no grita dos cosas a la vez, salvo que lo nuevo sea más gordo (un «¡ay!» corta una risa)
            int id = rat.GetInstanceID();
            if (busyUntil.TryGetValue(id, out var busy) && Time.unscaledTime < busy.until && Weight(slot.Value) <= Weight(busy.slot)) return true;
            Played++; Last = (rat.OwnerClientId, slot.Value);
            float v = volume * RatVoice.Volume * PlayerPrefs.GetFloat("opt_master", 0.8f);
            if (v <= 0.001f || Application.isBatchMode) return true;   // sin volumen no hay más que hacer
            var clip = ClipOf(key, blob);
            float size = Mathf.Clamp(Mathf.Pow(RatVoice.ProfileOf(lookCode).f0 / 210f, 0.35f), 0.82f, 1.22f);
            Vector3 at = rat.TryGetComponent<NetworkHealth>(out var h) ? (Vector3)h.BodyCenter : rat.transform.position;
            float pan = 0f, far = 1f;
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(at);
                pan = Mathf.Clamp((vp.x - 0.5f) * 1.4f, -0.85f, 0.85f);
                far = vp.x > -0.05f && vp.x < 1.05f && vp.y > -0.05f && vp.y < 1.05f ? 1f : 0.55f;
            }
            Emit(clip, Pitches[blob[1]] * size * UnityEngine.Random.Range(0.97f, 1.03f), v * far * 0.8f, pan);
            busyUntil[id] = (Time.unscaledTime + clip.length * 0.8f, slot.Value);
            return true;
        }

        /// <summary>Escuchar un grito en el menú (antes de guardarlo).</summary>
        public static float Preview(byte[] blob)
        {
            if (!Valid(blob)) return 0f;
            var clip = Wrap(blob, "grito_prueba");
            float p = Pitches[blob[1]];
            Emit(clip, p, Mathf.Max(0.25f, RatVoice.Volume) * PlayerPrefs.GetFloat("opt_master", 0.8f), 0f);
            Destroy(clip, clip.length / p + 1f);
            return clip.length / p;
        }

        private static AudioClip ClipOf((ulong, int) key, byte[] blob)
        {
            if (clips.TryGetValue(key, out var c) && c != null) return c;
            return clips[key] = Wrap(blob, $"grito_{key.Item1}_{key.Item2}");
        }

        private static AudioClip Wrap(byte[] blob, string name)
        {
            var s = Decode(blob);
            var c = AudioClip.Create(name, s.Length, 1, Rate, false);
            c.SetData(s, 0);
            return c;
        }

        private static void Emit(AudioClip clip, float pitch, float volume, float pan)
        {
            if (voices[0] == null)
            {
                var go = new GameObject("GritosGrabados");
                DontDestroyOnLoad(go);
                for (int i = 0; i < voices.Length; i++) { voices[i] = go.AddComponent<AudioSource>(); voices[i].playOnAwake = false; voices[i].spatialBlend = 0f; }
            }
            var src = voices[0];
            foreach (var s in voices) if (!s.isPlaying) { src = s; break; }
            src.Stop(); src.clip = clip; src.pitch = pitch; src.panStereo = pan; src.volume = Mathf.Clamp01(volume);
            src.Play();
        }

        // ==============================================================
        //  RED
        // ==============================================================
        private struct Piece { public ulong to; public ulong who; public byte slot; public byte[] blob; public int at; }
        private static readonly Queue<Piece> outbox = new();
        private static readonly Dictionary<(ulong who, int slot), (byte[] buf, int got)> inbox = new();
        private static OwnScreams instance;
        private NetworkManager registeredFor;
        private int sentVersion = -1;
        private readonly HashSet<ulong> greeted = new();
        private float nextSend;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            instance = new GameObject("[Gritos]").AddComponent<OwnScreams>();
            DontDestroyOnLoad(instance.gameObject);
        }

        private void Update()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || nm.CustomMessagingManager == null)
            {
                if (registeredFor != null)
                {
                    registeredFor = null; sentVersion = -1; greeted.Clear(); outbox.Clear(); inbox.Clear(); Muted.Clear();
                    foreach (var k in new List<(ulong, int)>(remote.Keys)) Forget(k);
                    remote.Clear();
                }
                return;
            }
            if (registeredFor != nm)
            {
                registeredFor = nm;
                nm.CustomMessagingManager.RegisterNamedMessageHandler("ratms_grito", OnFromClient);
                nm.CustomMessagingManager.RegisterNamedMessageHandler("ratms_grito_all", OnFromServer);
            }
            if (nm.IsServer)
            {
                greeted.RemoveWhere(id => !nm.IsConnected(id));
                foreach (var id in nm.ConnectedClientsIds)
                {
                    if (id == nm.LocalClientId || !greeted.Add(id)) continue;
                    for (int s = 0; s < Slots; s++) if (Mine(s) != null) Queue(id, nm.LocalClientId, s, Mine(s));
                    foreach (var kv in remote) if (kv.Key.who != id) Queue(id, kv.Key.who, kv.Key.slot, kv.Value);
                }
                if (sentVersion != localVersion)
                {
                    if (sentVersion >= 0) for (int s = 0; s < Slots; s++) Share(nm.LocalClientId, s, Mine(s));
                    sentVersion = localVersion;
                }
            }
            else if (nm.IsConnectedClient && sentVersion != localVersion)
            {
                bool again = sentVersion >= 0;
                sentVersion = localVersion;
                for (int s = 0; s < Slots; s++) if (Mine(s) != null || again) Queue(NetworkManager.ServerClientId, nm.LocalClientId, s, Mine(s));
            }

            // Sin prisa: dos trocitos cada seis centésimas (unos 30 KB por segundo como mucho)
            if (outbox.Count == 0 || Time.unscaledTime < nextSend) return;
            nextSend = Time.unscaledTime + 0.06f;
            for (int k = 0; k < 2 && outbox.Count > 0; k++) SendNext(nm);
        }

        private static void Queue(ulong to, ulong who, int slot, byte[] blob) => outbox.Enqueue(new Piece { to = to, who = who, slot = (byte)slot, blob = blob });

        /// <summary>(Anfitrión) Reparte el grito de un jugador a todos los demás.</summary>
        private static void Share(ulong who, int slot, byte[] blob)
        {
            var nm = NetworkManager.Singleton;
            foreach (var id in nm.ConnectedClientsIds) if (id != nm.LocalClientId && id != who) Queue(id, who, slot, blob);
        }

        private static readonly Queue<Piece> rest = new();
        private static void SendNext(NetworkManager nm)
        {
            var p = outbox.Dequeue();
            if (nm.IsServer && !nm.IsConnected(p.to)) return;
            int total = p.blob?.Length ?? 0, n = Mathf.Min(Chunk, total - p.at);
            using (var w = new FastBufferWriter(Chunk + 32, Allocator.Temp))
            {
                w.WriteValueSafe(p.who); w.WriteValueSafe(p.slot);
                w.WriteValueSafe((ushort)total); w.WriteValueSafe((ushort)p.at); w.WriteValueSafe((ushort)n);
                if (n > 0) w.WriteBytesSafe(p.blob, n, p.at);
                nm.CustomMessagingManager.SendNamedMessage(nm.IsServer ? "ratms_grito_all" : "ratms_grito", p.to, w, NetworkDelivery.ReliableFragmentedSequenced);
            }
            p.at += n;
            if (p.at >= total) return;
            // El resto, el primero de la cola: los trozos de un grito van seguidos
            rest.Clear(); rest.Enqueue(p);
            while (outbox.Count > 0) rest.Enqueue(outbox.Dequeue());
            while (rest.Count > 0) outbox.Enqueue(rest.Dequeue());
        }

        /// <summary>Junta los trozos. Devuelve true cuando está entero (o borrado). No se fía de nada de lo que llega.</summary>
        private static bool Receive(ulong who, FastBufferReader r, out byte slot)
        {
            slot = 255;
            if (!r.TryBeginRead(7)) return false;
            r.ReadValueSafe(out slot); r.ReadValueSafe(out ushort total); r.ReadValueSafe(out ushort at); r.ReadValueSafe(out ushort n);
            if (slot >= Slots || total > MaxBytes || n > Chunk || at + n > total) return false;
            var key = (who, (int)slot);
            if (total == 0) { inbox.Remove(key); remote.Remove(key); Forget(key); return true; }
            if (at == 0) inbox[key] = (new byte[total], 0);
            if (!inbox.TryGetValue(key, out var box) || box.buf.Length != total || box.got != at || !r.TryBeginRead(n)) { inbox.Remove(key); return false; }
            var part = new byte[n];
            r.ReadBytesSafe(ref part, n);
            Buffer.BlockCopy(part, 0, box.buf, at, n);
            if (at + n < total) { inbox[key] = (box.buf, at + n); return false; }
            inbox.Remove(key);
            if (!Valid(box.buf)) return false;
            remote[key] = box.buf; Forget(key);
            return true;
        }

        private void OnFromClient(ulong sender, FastBufferReader r)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer || !r.TryBeginRead(8)) return;
            r.ReadValueSafe(out ulong _);   // diga lo que diga, el grito es de quien lo manda
            if (Receive(sender, r, out byte slot)) Share(sender, slot, Of(sender, slot));
        }

        private void OnFromServer(ulong sender, FastBufferReader r)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.IsServer || !r.TryBeginRead(8)) return;
            r.ReadValueSafe(out ulong who);
            if (who != nm.LocalClientId) Receive(who, r, out _);
        }
    }

    internal static class ScreamNet
    {
        public static bool IsConnected(this NetworkManager nm, ulong id) { foreach (var c in nm.ConnectedClientsIds) if (c == id) return true; return false; }
        public static int ConnectedClientsIdsCount(this NetworkManager nm) => nm.IsServer ? nm.ConnectedClientsIds.Count : 2;
    }
}
