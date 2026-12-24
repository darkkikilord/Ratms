using System.Collections.Generic;
using Ratms.UI;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — CARAS EN EL MARCADOR: las ratas de verdad de cada equipo, con su vida, la cara que llevan puesta
    ///  y una cruz cuando caen. Con muchos equipos (o si no cabe) siguen las barras de siempre.
    /// </summary>
    public partial class TurnHUD
    {
        private readonly SortedDictionary<int, List<NetworkPlayerMovement>> squads = new();
        private float squadsAt = -1f;
        /// <summary>SOLO PRUEBAS: caras y cruces pintadas la última vez.</summary>
        public static (int faces, int crosses) TestFaces { get; private set; }

        private bool DrawFaces(NetworkTurnManager tm, float vw, float vh)
        {
            if (Time.unscaledTime - squadsAt > 0.5f)
            {
                squadsAt = Time.unscaledTime; squads.Clear();
                foreach (var m in NetworkPlayerMovement.All)
                {
                    if (m == null || !m.IsSpawned || m.IsTestDummy || m.TeamIndex.Value < 0 || m.Health == null) continue;
                    if (!squads.TryGetValue(m.TeamIndex.Value, out var l)) squads[m.TeamIndex.Value] = l = new();
                    l.Add(m);
                }
                foreach (var l in squads.Values) l.Sort((a, b) => a.NetworkObjectId.CompareTo(b.NetworkObjectId));
            }
            const float Cell = 48f, Gap = 4f, Name = 24f, Between = 14f;
            if (squads.Count < 2 || squads.Count > 4) return false;
            float total = -Between;
            foreach (var l in squads.Values) { if (l.Count > 6) return false; total += Wide(l.Count) + Between; }
            if (total > vw - 260f) return false;
            float h = Name + Cell + 14f, y = vh - 42f - h, x = (vw - total) * 0.5f;
            int faces = 0, crosses = 0;
            foreach (var kv in squads)
            {
                float w = Wide(kv.Value.Count); bool turn = tm.CurrentTeam.Value == kv.Key; var col = TeamColor(kv.Key);
                Flat.Fill(new Rect(x + 3f, y + 4f, w, h), new Color(0.06f, 0.05f, 0.08f, 0.35f));
                Flat.Fill(new Rect(x, y, w, h), Flat.Cream); Flat.Fill(new Rect(x, y, w, Name), turn ? col : (Color)Flat.Ink);
                if (Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(x + 4f, y + 3f, 27f, 18f), TeamFlag.Tex(kv.Key));
                Flat.Txt(new Rect(x + 36f, y, w - 42f, Name), TeamNameText(tm, kv.Key, false), Flat.Body, 19, Color.white, TextAnchor.MiddleLeft);
                float cx = x + 6f + (w - 12f - (kv.Value.Count * (Cell + Gap) - Gap)) * 0.5f;
                foreach (var m in kv.Value)
                {
                    if (m == null || !m.IsSpawned || m.Health == null) { cx += Cell + Gap; continue; }
                    bool dead = m.Health.IsDead.Value, now = turn && tm.CurrentRatId.Value == m.NetworkObjectId;
                    var r = new Rect(cx, y + Name + 4f, Cell, Cell - 6f);
                    Flat.Fill(r, now ? Flat.Yellow : dead ? Flat.SandLo : Flat.Sand);
                    var look = dead ? null : m.GetComponent<RatAppearance>();
                    var mood = look != null ? look.Mood : RatAppearance.Face.None;
                    var spr = mood == RatAppearance.Face.None ? RatAppearance.Preview(m.LookCode.Value, RatAppearance.ColorForTeam(kv.Key), m.Style)
                                                              : RatAppearance.FaceSprite(m.LookCode.Value, RatAppearance.ColorForTeam(kv.Key), m.Style, mood);
                    var c0 = GUI.color; if (dead) GUI.color = new Color(0.42f, 0.4f, 0.42f, 0.8f);
                    float shake = mood == RatAppearance.Face.Panic ? Mathf.Sin(Time.unscaledTime * 46f) * 1.2f : 0f;
                    Flat.Pic(new Rect(r.x + shake, r.y, r.width, r.height), spr, RatAppearance.HeadCrop(spr, r.width / r.height)); GUI.color = c0; faces++;
                    if (dead) { crosses++; Cross(r); }
                    else
                    {
                        float k = Mathf.Clamp01(m.Health.CurrentHealth.Value / (float)Mathf.Max(1, m.Health.MaxHealth));
                        var bar = new Rect(r.x, r.yMax + 2f, r.width, 6f); Flat.Fill(bar, Flat.SandLo); Flat.Fill(new Rect(bar.x, bar.y, bar.width * k, bar.height), k < 0.3f ? (Color)Flat.Red : col);
                    }
                    cx += Cell + Gap;
                }
                x += w + Between;
            }
            if (Event.current.type == EventType.Repaint) TestFaces = (faces, crosses);
            return true;

            float Wide(int n) => Mathf.Max(168f, n * (Cell + Gap) - Gap + 12f);
        }

        private static void Cross(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return;
            const int N = 9; float s = Mathf.Min(r.width, r.height) * 0.86f / N; Vector2 o = r.center - Vector2.one * s * N * 0.5f;
            for (int p = 0; p < 2; p++) for (int i = 0; i < N; i++) foreach (int j in new[] { i, N - 1 - i })
                Flat.Fill(new Rect(o.x + i * s - (p == 0 ? s * 0.7f : 0f), o.y + j * s - (p == 0 ? s * 0.7f : 0f), s * (p == 0 ? 2.4f : 1.2f), s * (p == 0 ? 2.4f : 1.2f)), p == 0 ? (Color)Flat.Ink : (Color)Flat.Red);
        }
    }

    public partial class RatAppearance
    {
        private static readonly Dictionary<Sprite, Rect> headCrops = new();
        /// <summary>El recorte de la cabeza de un dibujo (lo más alto que tenga, mire como mire), para los retratos.</summary>
        public static Rect HeadCrop(Sprite spr, float aspect)
        {
            if (spr == null) return new Rect(0, 0, 1, 1);
            if (headCrops.TryGetValue(spr, out var done)) return done;
            if (headCrops.Count > 200) headCrops.Clear();
            var full = new Rect(0, 0, spr.rect.width, spr.rect.height); int W = (int)full.width, H = (int)full.height;
            try
            {
                var tr = spr.textureRect; var px = spr.texture.GetPixels((int)tr.x, (int)tr.y, W, H);
                // La cabeza va por delante de los pies: de ahí hacia el hocico
                int from = Mathf.Max(0, (int)spr.pivot.x - 3), top = -1;
                for (int y = H - 1; y >= 0 && top < 0; y--) { int n = 0; for (int x = from; x < W; x++) if (px[y * W + x].a > 0.5f) n++; if (n >= 3) top = y; }
                if (top < 0) return headCrops[spr] = full;
                int size = 27, l = W, r = 0;
                for (int y = Mathf.Max(0, top - size + 6); y <= top; y++) for (int x = from - 4 < 0 ? 0 : from - 4; x < W; x++) if (px[y * W + x].a > 0.5f) { l = Mathf.Min(l, x); r = Mathf.Max(r, x); }
                float w = Mathf.Clamp(r - l + 3, size, size * 1.5f), h = w / aspect, cx = (l + r) * 0.5f;
                return headCrops[spr] = new Rect(Mathf.Clamp(cx - w * 0.5f, 0f, Mathf.Max(0f, W - w)), Mathf.Max(0f, top + 2f - h), Mathf.Min(w, W), Mathf.Min(h, H));
            }
            catch { return headCrops[spr] = full; }
        }
    }
}
