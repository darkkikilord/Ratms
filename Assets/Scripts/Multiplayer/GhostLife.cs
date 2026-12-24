using System.Collections;
using System.Collections.Generic;
using Ratms.UI;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — FANTASMAS (lo que se ve y se maneja) y ÚLTIMAS PALABRAS.
    ///  Tu fantasma vuela detrás del ratón; un clic y sopla lo que pase cerca o asusta a la del turno.
    ///  Abajo a la derecha, el recuadro para votar el tiempo. Las reglas las lleva el anfitrión
    ///  (<see cref="NetworkTurnManager"/>, Story).
    /// </summary>
    public class GhostLife : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("[Fantasmas]"); DontDestroyOnLoad(go); instance = go.AddComponent<GhostLife>();
        }

        private sealed class Ghost { public GameObject go; public SpriteRenderer body, halo; public Vector2 pos, goal, vel; public float seen, busy; public bool right = true; }
        private static GhostLife instance;
        private readonly Dictionary<ulong, Ghost> ghosts = new();
        private float nextSend, nextLook; private bool mine; private int myVote = -1, voteRound = -1;
        private Rect panel;
        /// <summary>¿Soy un fantasma ahora mismo? (pruebas y ayudas)</summary>
        public static bool Mine => instance != null && instance.mine;
        public static int Count => instance != null ? instance.ghosts.Count : 0;
        /// <summary>SOLO PRUEBAS: dónde está «el ratón».</summary>
        public static Vector2? TestMouse;

        private void OnEnable() => NetworkHealth.OnDiedClient += OnDied;
        private void OnDisable() => NetworkHealth.OnDiedClient -= OnDied;

        // ============================================================== últimas palabras
        /// <summary>Lo que dice esa rata (vacío si su dueño no ha escrito nada o lo tienes silenciado).</summary>
        public static string LineOf(NetworkPlayerMovement m, int which) =>
            m == null || m.IsTestDummy || PlayerPrefs.GetInt("opt_laughs", 1) == 0 || !m.IsOwner && OwnScreams.Muted.Contains(m.OwnerClientId) ? "" : TeamFlag.Line(m.TeamIndex.Value, which);

        /// <summary>SOLO PRUEBAS: últimas palabras dichas.</summary>
        public static string TestLastWords = "";

        private void OnDied(NetworkHealth h, NetworkPlayerMovement by, DamageType type)
        {
            var m = h != null ? h.GetComponent<NetworkPlayerMovement>() : null;
            string s = LineOf(m, TeamFlag.Death);
            if (s.Length > 0) StartCoroutine(LastWords(h.BodyCenter, s));
        }

        /// <summary>Se leen donde cayó, cuando acaban el cómic y la cámara lenta (si no, no daba tiempo).</summary>
        private IEnumerator LastWords(Vector2 at, string s)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            for (float t = 0f; t < 9f && (FinalCut.Active || DeathReplay.OwnsCamera); t += Time.unscaledDeltaTime) yield return null;
            var go = new GameObject("Últimas palabras"); go.transform.position = at;
            TestLastWords = s; SpeechBubbles.Say(go.transform, "« " + s + " »", 3.4f);
            yield return new WaitForSecondsRealtime(3.6f);
            Destroy(go);
        }

        // ============================================================== el fantasma
        private Ghost Of(ulong who, Vector2 at)
        {
            if (ghosts.TryGetValue(who, out var g) && g.go != null) return g;
            ulong look = 0; RatStyle st = RatStyle.None;
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.IsSpawned && m.OwnerClientId == who && !m.IsTestDummy) { look = m.LookCode.Value; st = m.Style; break; }
            g = new Ghost { go = new GameObject("Fantasma " + who), pos = at, goal = at };
            g.body = g.go.AddComponent<SpriteRenderer>(); g.body.sprite = RatAppearance.Preview(look, new Color32(235, 240, 255, 255), st); g.body.sortingOrder = 62;
            g.halo = new GameObject("Aureola").AddComponent<SpriteRenderer>(); g.halo.transform.SetParent(g.go.transform, false); g.halo.sprite = Halo(); g.halo.sortingOrder = 63;
            g.halo.transform.localPosition = new Vector3(0.12f, g.body.sprite.bounds.max.y + 0.12f, 0f);
            ghosts[who] = g;
            return g;
        }
        public static void Moved(ulong who, Vector2 at)
        {
            if (instance == null) return;
            var g = instance.Of(who, at); g.seen = Time.unscaledTime;
            if (NetworkManager.Singleton == null || who != NetworkManager.Singleton.LocalClientId) g.goal = at;
        }
        public static void Acted(ulong who, byte what, Vector2 at, Vector2 dir)
        {
            if (instance == null) return;
            var g = instance.Of(who, at); g.seen = Time.unscaledTime; g.busy = Time.unscaledTime + 0.9f; g.right = dir.x >= 0f;
            if (what == 1)
            {
                Sfx.PlayPitched(Sfx.Id.Whoosh, 0.9f, 0.8f);
                for (int i = 0; i < 9; i++) WindStreak.Spawn(at + new Vector2(-dir.y, dir.x) * Random.Range(-0.9f, 0.9f) + dir * Random.Range(0.2f, 1.4f), dir);
                WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.9f, "¡FUUUUU!", new Color(0.82f, 0.92f, 1f));
            }
            else { Sfx.PlayPitched(Sfx.Id.Squeak, 0.8f, 0.5f); WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.9f, "¡BUUU!", new Color(0.82f, 0.92f, 1f)); }
        }

        private void Update()
        {
            var tm = NetworkTurnManager.Instance; var nm = NetworkManager.Singleton;
            if (tm == null || nm == null || !tm.IsSpawned || tm.GameEnded.Value)
            {
                mine = false; if (ghosts.Count > 0) { foreach (var g in ghosts.Values) if (g.go != null) Destroy(g.go); ghosts.Clear(); }
                return;
            }
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (now >= nextLook) { nextLook = now + 0.4f; bool was = mine; mine = tm.IsGhost(nm.LocalClientId); if (mine && !was) voteRound = -1; }
            var cam = Camera.main;
            if (mine && cam != null)
            {
                Vector2 mouse = TestMouse ?? (Vector2)cam.ScreenToWorldPoint(Input.mousePosition);
                var g = Of(nm.LocalClientId, cam.transform.position); g.seen = now; g.goal = mouse;
                if (now >= nextSend) { nextSend = now + 0.1f; tm.GhostMoveServerRpc(g.pos); }
                if (Input.GetMouseButtonDown(0) && !panel.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y)) && !PauseMenu.IsOpen) Act();
                if (voteRound != tm.RoundNet.Value) { voteRound = tm.RoundNet.Value; myVote = -1; }
            }
            foreach (var kv in ghosts)
            {
                var g = kv.Value; if (g.go == null) continue;
                g.vel = Vector2.Lerp(g.vel, Vector2.ClampMagnitude((g.goal - g.pos) * 3f, 11f), 1f - Mathf.Exp(-5f * dt));
                g.pos += g.vel * dt;
                if (now > g.busy && Mathf.Abs(g.vel.x) > 0.4f) g.right = g.vel.x > 0f;
                bool on = now - g.seen < 4f; g.go.SetActive(on); if (!on) continue;
                float puff = now < g.busy ? 1f + 0.22f * Mathf.Sin((g.busy - now) / 0.9f * Mathf.PI) : 1f;
                g.go.transform.SetPositionAndRotation(new Vector3(g.pos.x, g.pos.y - 0.5f + Mathf.Sin(now * 2.2f) * 0.12f, -2f), Quaternion.Euler(0f, 0f, Mathf.Clamp(-g.vel.x * 2.2f, -20f, 20f)));
                g.go.transform.localScale = new Vector3((g.right ? 1f : -1f) * puff, (1f + 0.04f * Mathf.Sin(now * 3.1f)) * puff, 1f);
                bool ready = tm.GhostReady(kv.Key);
                g.body.color = new Color(0.84f, 0.92f, 1f, (ready ? 0.62f : 0.34f) + 0.06f * Mathf.Sin(now * 4f)); g.halo.color = new Color(1f, 1f, 1f, ready ? 0.95f : 0.4f);
            }
        }

        /// <summary>Clic: el anfitrión decide si había algo cerca.</summary>
        public static void Act()
        {
            var tm = NetworkTurnManager.Instance; var nm = NetworkManager.Singleton;
            if (instance == null || tm == null || nm == null || !instance.ghosts.TryGetValue(nm.LocalClientId, out var g)) return;
            Vector2 dir = g.goal - g.pos; if (dir.magnitude < 0.4f) dir = new Vector2(g.right ? 1f : -1f, 0.25f);
            tm.GhostActServerRpc(g.pos, dir);
        }
        /// <summary>Dónde está mi fantasma (pruebas).</summary>
        public static Vector2 MyPos => instance != null && NetworkManager.Singleton != null && instance.ghosts.TryGetValue(NetworkManager.Singleton.LocalClientId, out var g) ? g.pos : default;

        // ============================================================== el recuadro
        private static readonly string[] VoteNames = { "Lluvia", "Nieve", "Calor" };
        public static void Vote(int i) { if (instance == null || NetworkTurnManager.Instance == null) return; instance.myVote = i; NetworkTurnManager.Instance.VoteServerRpc((byte)i); }

        private void OnGUI()
        {
            panel = default;
            var tm = NetworkTurnManager.Instance; var nm = NetworkManager.Singleton;
            if (!mine || tm == null || nm == null || tm.GameEnded.Value || tm.PunishPending || FinalCut.Active || DeathReplay.OwnsCamera || PauseMenu.IsOpen) return;
            TrenchGUI.Begin(1440f, 900f);
            var r = new Rect(TrenchGUI.VW - 404f, TrenchGUI.VH - 262f, 380f, 212f);
            Flat.Fill(r, Flat.Cream); Flat.Fill(new Rect(r.x, r.y, r.width, 46f), Flat.Ink);
            Flat.Txt(new Rect(r.x + 16f, r.y, r.width - 32f, 46f), "Muerta, pero no callada", Flat.Heavy, 28, Color.white, TextAnchor.MiddleLeft);
            bool ready = tm.GhostReady(nm.LocalClientId);
            Flat.Txt(new Rect(r.x + 16f, r.y + 52f, r.width - 32f, 32f), ready ? "Clic: soplar un proyectil o dar un susto" : "Ya has hecho tu faena. Otra, en la ronda siguiente", Flat.Body, 22, ready ? Flat.Red : Flat.Soft, TextAnchor.MiddleLeft);
            Flat.Txt(new Rect(r.x + 16f, r.y + 88f, r.width - 32f, 30f), "¿Qué cae en la próxima ronda?", Flat.Body, 23, Flat.Ink, TextAnchor.MiddleLeft);
            uint v = tm.VotesNet.Value; float bw = (r.width - 32f - 20f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                int n = NetworkTurnManager.VotesFor(v, i);
                if (Flat.Button(new Rect(r.x + 16f + i * (bw + 10f), r.y + 124f, bw, 54f), n > 0 ? Loc.T(VoteNames[i]) + "  " + n : VoteNames[i], myVote == i, 24, "voto" + i)) Vote(i);
            }
            panel = new Rect(r.x * TrenchGUI.Scale, r.y * TrenchGUI.Scale, r.width * TrenchGUI.Scale, r.height * TrenchGUI.Scale);
            TrenchGUI.End();
        }

        private static Sprite halo;
        private static Sprite Halo()
        {
            if (halo != null) return halo;
            var t = new Texture2D(17, 7, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < 7; y++) for (int x = 0; x < 17; x++) { float u = (x - 8f) / 8.3f, w = (y - 3f) / 3.3f, d = u * u + w * w, e = u * u / 0.5f + w * w / 0.22f; t.SetPixel(x, y, d <= 1f && e > 1f ? y > 3 ? new Color(0.96f, 0.8f, 0.27f) : new Color(1f, 0.93f, 0.55f) : Color.clear); }
            t.Apply(false); halo = Sprite.Create(t, new Rect(0, 0, 17, 7), new Vector2(0.5f, 0.5f), 32f); halo.hideFlags = HideFlags.DontSave;
            return halo;
        }
    }
}
