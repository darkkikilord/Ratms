using System.Collections.Generic;
using Ratms.UI;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.84 — Lo que se VE del modo Caos en cada PC:
    ///   • las fichas de los modificadores activos (arriba a la izquierda);
    ///   • la CARTA gigante cuando entra uno nuevo: gira como una tragaperras y
    ///     se planta de golpe;
    ///   • la patata caliente encima de la rata que la lleva.
    /// </summary>
    public class ChaosHud : MonoBehaviour
    {
        private NetworkTurnManager tm;
        private readonly List<ChaosMod> reveal = new();
        private float revealAt = -100f;
        private bool slammed;
        private int lastSpin = -1;
        private uint shown;
        private SpriteRenderer potato;
        private GUIStyle nameStyle, descStyle, bigName, bigDesc, header;

        private const float Spin = 0.9f, Hold = 3.1f, Fade = 0.35f;

        private void Awake() => tm = GetComponent<NetworkTurnManager>();

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: ChaosHud.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (tm == null || !tm.IsSpawned) return;
            uint now = tm.ChaosMask.Value;
            if (now != shown)
            {
                uint fresh = now & ~shown;
                shown = now;
                reveal.Clear();
                for (int i = 0; i < Chaos.Count; i++) if ((fresh & (1u << i)) != 0) reveal.Add((ChaosMod)i);
                if (reveal.Count > 0) { revealAt = Time.unscaledTime; slammed = false; lastSpin = -1; }
            }
            // Ruidito de ruleta y golpe final (aquí y no en OnGUI, que corre varias veces por fotograma)
            float t = Time.unscaledTime - revealAt;
            if (reveal.Count > 0 && t < Spin)
            {
                int step = Mathf.FloorToInt(t / 0.07f);
                if (step != lastSpin) { lastSpin = step; Sfx.Play(Sfx.Id.Tick, 0.5f, 0.2f); }
            }
            else if (reveal.Count > 0 && !slammed)
            {
                slammed = true;
                Sfx.Play(Sfx.Id.BigExplosion, 0.45f, 0f);
                Sfx.Play(Sfx.Id.TurnStart, 0.9f, 0f);
                if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.15f, 0.25f);
            }
            UpdatePotato();
        }

        private void UpdatePotato()
        {
            NetworkHealth h = null;
            ulong id = tm.PotatoRat.Value;
            var nm = NetworkManager.Singleton;
            if (id != NetworkTurnManager.NoRat && nm != null && nm.SpawnManager != null && nm.SpawnManager.SpawnedObjects.TryGetValue(id, out var no))
                h = no.GetComponent<NetworkHealth>();
            bool on = h != null && !h.IsDead.Value;
            if (on && potato == null)
            {
                potato = new GameObject("PatataCaliente").AddComponent<SpriteRenderer>();
                potato.sprite = WeaponArt.HotPotato();
                potato.sortingOrder = 66;
            }
            if (potato == null) return;
            if (potato.gameObject.activeSelf != on) potato.gameObject.SetActive(on);
            if (!on) return;
            float beat = 1f + 0.12f * Mathf.Abs(Mathf.Sin(Time.time * 5f));
            Vector2 p = h.BodyCenter + Vector2.up * 1.25f;
            potato.transform.position = new Vector3(p.x, p.y + Mathf.Sin(Time.time * 3f) * 0.05f, 0f);
            potato.transform.localScale = Vector3.one * 1.25f * beat;
            potato.color = Color.Lerp(Color.white, new Color(1f, 0.6f, 0.5f), Mathf.PingPong(Time.time * 2f, 1f));
            if (Random.value < Time.deltaTime * 14f) Fx.Sparks(p + new Vector2(0.05f, 0.5f), 1, new Color(1f, 0.8f, 0.3f, 1f), 0.5f, 1.4f);
        }

        private void OnDestroy() { if (potato != null) Destroy(potato.gameObject); }

        private void Styles()
        {
            if (nameStyle != null) return;
            GUIStyle S(int size, TextAnchor a, Color c, Font f) => new(GUI.skin.label) { fontSize = size, alignment = a, font = f, wordWrap = true, normal = { textColor = c } };
            nameStyle = S(17, TextAnchor.MiddleLeft, TrenchGUI.Gold, TrenchGUI.Typewriter);
            nameStyle.wordWrap = false;
            descStyle = S(13, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.75f), TrenchGUI.Typewriter);
            descStyle.wordWrap = false;
            bigName = S(34, TextAnchor.MiddleCenter, TrenchGUI.Gold, TrenchGUI.Stencil);
            bigDesc = S(20, TextAnchor.UpperCenter, TrenchGUI.Paper, TrenchGUI.Typewriter);
            header = S(46, TextAnchor.MiddleCenter, TrenchGUI.Blood, TrenchGUI.Stencil);
        }

        private static void Icon(Rect r, Sprite s)
        {
            if (s != null) GUI.DrawTexture(r, s.texture, ScaleMode.ScaleToFit, true);
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: ChaosHud.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (tm == null || !tm.IsSpawned || tm.GameEnded.Value || Event.current.type != EventType.Repaint) return;
            if (shown == 0u && reveal.Count == 0) return;
            TrenchGUI.Begin();
            Styles();
            DrawActive();
            DrawReveal();
            TrenchGUI.End();
        }

        private void DrawActive()
        {
            float y = 66f;
            var old = GUI.color;
            for (int i = 0; i < Chaos.Count; i++)
            {
                if ((shown & (1u << i)) == 0) continue;
                var m = (ChaosMod)i;
                // Mientras gira la ruleta no se chiva la ficha
                if (reveal.Contains(m) && Time.unscaledTime - revealAt < Spin) continue;
                var r = new Rect(12f, y, 360f, 50f);
                GUI.color = new Color(0f, 0f, 0f, 0.5f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = TrenchGUI.Gold;
                GUI.DrawTexture(new Rect(r.x, r.y, 4f, r.height), Texture2D.whiteTexture);
                GUI.color = old;
                Icon(new Rect(r.x + 10f, r.y + 5f, 40f, 40f), Chaos.Icon(m));
                GUI.Label(new Rect(r.x + 58f, r.y + 3f, r.width - 62f, 24f), Loc.T(Chaos.NameEs(m)), nameStyle);
                GUI.Label(new Rect(r.x + 58f, r.y + 25f, r.width - 62f, 20f), Loc.T(Chaos.DescEs(m)), descStyle);
                y += 55f;
            }
        }

        private void DrawReveal()
        {
            float t = Time.unscaledTime - revealAt;
            if (reveal.Count == 0 || t > Spin + Hold + Fade) return;
            float alpha = Mathf.Clamp01((Spin + Hold + Fade - t) / Fade);
            const float W = 330f, H = 300f, Gap = 40f;
            float total = reveal.Count * W + (reveal.Count - 1) * Gap;
            float x = (TrenchGUI.VW - total) * 0.5f, y = TrenchGUI.VH * 0.27f;
            // Golpe: la carta cae grande y se planta
            float punch = t < Spin ? 1f : 1f + 0.35f * Mathf.Exp(-(t - Spin) * 14f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(0f, y - 66f, TrenchGUI.VW, 56f), Loc.T(reveal.Count > 1 ? "¡CAOS!" : "¡CAMBIO DE PLANES!"), header);
            for (int i = 0; i < reveal.Count; i++)
            {
                bool spinning = t < Spin;
                var m = spinning ? (ChaosMod)((Mathf.FloorToInt(t / 0.07f) * 5 + i * 7) % Chaos.Count) : reveal[i];
                float w = W * punch, h = H * punch;
                var r = new Rect(x + i * (W + Gap) - (w - W) * 0.5f, y - (h - H) * 0.5f, w, h);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                TrenchGUI.Panel(r);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                Icon(new Rect(r.center.x - 60f, r.y + 26f, 120f, 120f), Chaos.Icon(m));
                if (spinning) continue;
                GUI.Label(new Rect(r.x + 14f, r.y + 152f, r.width - 28f, 64f), Loc.T(Chaos.NameEs(m)), bigName);
                GUI.Label(new Rect(r.x + 18f, r.y + 218f, r.width - 36f, 76f), Loc.T(Chaos.DescEs(m)), bigDesc);
            }
            GUI.color = old;
        }
    }
}
