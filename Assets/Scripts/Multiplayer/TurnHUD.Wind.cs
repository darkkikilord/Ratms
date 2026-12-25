using Ratms.UI;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.20 — Lo que cambia dentro del panel del turno: la barra del VIENTO y la cara de la que juega DESPUÉS.</summary>
    public partial class TurnHUD
    {
        private static Texture2D chevron;
        /// <summary>
        ///  EL VIENTO, como en los Worms de siempre: una barra que crece desde el centro hacia donde sopla, con
        ///  puntas rojas que corren en esa dirección, más deprisa cuanto más fuerte. Llena = huracán.
        /// </summary>
        private static void DrawWind(Rect r, float wind)
        {
            if (Event.current.type != EventType.Repaint) return;
            float mag = Mathf.Clamp01(Mathf.Abs(wind)); int dir = wind < 0f ? -1 : 1; bool calm = mag < 0.05f;
            const float Word = 78f; float half = (r.width - Word) * 0.5f;
            var left = new Rect(r.x, r.y, half, r.height); var right = new Rect(r.xMax - half, r.y, half, r.height);
            Flat.Fill(left, Flat.Sand); Flat.Fill(right, Flat.Sand);
            Flat.Txt(new Rect(r.center.x - Word * 0.5f, r.y - 3f, Word, r.height + 6f), calm ? "Calma" : "Viento", Flat.Body, 20, calm ? Flat.Soft : Flat.Ink, TextAnchor.MiddleCenter);
            if (calm) return;
            if (chevron == null)
            {
                const int N = 16;
                chevron = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave };
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { int d = (x + (y < N / 2 ? -y : y - N + 1) + N * 2) % N; chevron.SetPixel(x, y, d < 9 ? (Color)Flat.Red : new Color(0.55f, 0.1f, 0.09f)); }
                chevron.Apply();
            }
            float w = Mathf.Max(r.height, half * mag);
            var bar = dir > 0 ? new Rect(right.x, r.y, w, r.height) : new Rect(left.xMax - w, r.y, w, r.height);
            float reps = w / r.height, run = Mathf.Repeat(Time.unscaledTime * Mathf.Lerp(0.7f, 3.4f, mag), 1f);
            GUI.DrawTextureWithTexCoords(bar, chevron, dir > 0 ? new Rect(-run, 0f, reps, 1f) : new Rect(reps - run, 0f, -reps, 1f));
        }

        private void DrawNext(NetworkTurnManager tm, NetworkPlayerMovement rat, Rect panel)
        {
            int team = rat.TeamIndex.Value; var col = TeamColor(team);
            Flat.Fill(new Rect(panel.x, panel.y, panel.width, 7f), col);
            var face = new Rect(panel.x + 16f, panel.y + 16f, 96f, 86f);
            Flat.Fill(face, Color.Lerp(col, Flat.Cream, 0.55f));
            if (Event.current.type == EventType.Repaint)
            {
                var spr = RatAppearance.Preview(rat.LookCode.Value, RatAppearance.ColorForTeam(Mathf.Max(0, team)), rat.Style);
                Flat.Pic(face, spr, RatAppearance.HeadCrop(spr, face.width / face.height));
            }
            float x = face.xMax + 14f, w = panel.xMax - 14f - x;
            bool mine = rat.IsOwner && !IsHotseat(tm);
            Flat.Txt(new Rect(x, panel.y + 16f, w, 28f), mine ? Loc.T("¡Prepárate, te toca!") : Loc.F("Le toca a {0}", tm.TeamDisplayName(team)), Flat.Body, 23, Flat.Soft, TextAnchor.MiddleLeft);
            Flat.Txt(new Rect(x, panel.y + 44f, w, 54f), rat.FullName, Flat.Heavy, 42, Flat.Ink, TextAnchor.MiddleLeft);
        }
    }
}
