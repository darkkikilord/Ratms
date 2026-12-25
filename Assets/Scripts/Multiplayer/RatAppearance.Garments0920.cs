using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.20 — Las prendas antiguas que más se confundían, rehechas: cada una con SU silueta (faldones, capuchas,
    ///  cuernos, plumeros), algo que se mueve y cómo acabó su dueño. Mismos nombres y mismo sitio en el catálogo.
    /// </summary>
    public partial class RatAppearance
    {
        /// <summary>Un faldón que cuelga desde la cintura y se abre hacia abajo.</summary>
        private static void Skirt(Gz z, int from, int to, float half0, float half1, string m, int fold = 5, System.Func<int, int, bool> keep = null)
        {
            for (int y = from; y >= to; y--)
            {
                float q = (from - y) / (float)Mathf.Max(1, from - to); int h = R(Mathf.Lerp(half0, half1, q)), s = R(Mathf.Sin(z.w + q * 2f) * q * (z.air ? 2.4f : 1f));
                for (int x = -h; x <= h; x++) if (keep == null || keep(x, y)) z.l.px(z.X + x + s, y, m, x == -h ? 1 : x >= h - 1 || (x + 60) % fold == 0 ? -1 : 0);
            }
        }

        private static void DrawOutfit0920(Gz z, G g, Phase ph)
        {
            var l = z.l; int X = z.X, Y = z.Y, RX = z.RX, RY = z.RY, cx = z.cx, cy = z.cy, top = z.top; float w = z.w; const string N = "ceño";
            int low = Mathf.Max(2, Y - RY), hem = Mathf.Max(2, low - 4);
            switch (g)
            {
                case G.Esmoquin:
                    if (ph == Phase.Back) foreach (int u in new[] { -RX + 1, -RX + 6 }) for (int k = 0; k < 14; k++) l.caja(X + u - R(k * 0.75f) + Sin(0.12f * k, w), Y - 2 - k, Mathf.Max(1, 5 - k / 4), 1, l.slot, k % 5 == 0 ? -1 : 0);
                    if (ph == Phase.Body)
                    {
                        Cloth(z, "col", 0.4f); for (int y = -RY + 2; y < RY; y++) l.caja(X + 2 - (y > 0 ? y / 3 : 0), Y + y, 4 + (y > 0 ? y / 2 : 0), 1, "#f6f0de", 0, 's');
                        l.raya(X - 1, Y + RY - 2, X + 2, Y - 3, "colL"); for (int k = 0; k < 3; k++) l.px(X + 4, Y + 1 - k * 3, N); l.caja(X - 5, Y + 1, 3, 1, "#f6f0de", 0, 's'); l.dib(X - 5, Y + 2, "R.R/.R.", 's'); l.mancha(X + 4, Y - 3); l.chorro(X + 5, Y - 4, 4);
                    }
                    if (ph == Phase.Head) l.dib(X, Y + RY - 3, "RR...RR/RRRkRRR/RRRkRRR/RR...RR");
                    return;
                case G.Bata:
                    if (ph == Phase.Back) Skirt(z, Y, hem - 1, RX, RX + 7, "colD", 6);
                    if (ph == Phase.Body) { Cloth(z, "col", 0.6f); l.caja(X + 3, low + 2, 2, RY * 2 - 4, l.slot2, 0, 's'); l.raya(X + 1, Y + RY - 1, X + 3, Y + 2, "colD", 0, 1, 's'); }
                    if (ph == Phase.Front)
                    {
                        Skirt(z, low + 2, hem, RX, RX + 4, "col", 6, (x, y) => x < 1 || x > 4);
                        l.caja(X - 7, Y - 4, 6, 1, "colD"); foreach (var (u, c) in new[] { (-6, "#7fd13a"), (-4, "#e2322a"), (-2, "#5cc8ff") }) { l.caja(X + u, Y - 3, 1, 3, c); l.px(X + u, Y, "#dff4ff"); }
                        l.elipse((X - 3) / K, (low - 1) / K, 1.9f, 1.4f, N); l.px(X - 5, low, "#7fd13a"); l.px(X - 1, low - 1, "#7fd13a"); l.px(X - 6 + z.T % 2, Y + 2 + z.T, "#b5e550", 0, 'e'); l.caja(X + 5, Y + 1, 3, 3, "#f6cc46"); l.px(X + 6, Y + 2, N);
                    }
                    return;
                case G.Chubasquero:
                    if (ph == Phase.Back) { l.elipse((cx - 5) / K, (Y + RY + 1) / K, 4.6f, 4f, "colD"); }
                    if (ph == Phase.Body) Cloth(z, "col", 1f);
                    if (ph == Phase.Front)
                    {
                        Skirt(z, Y + 1, hem, RX + 1, RX + 6, "col", 7); l.caja(X + 3, hem + 1, 1, Y - hem + 4, "colD"); for (int k = 0; k < 3; k++) l.caja(X + 1, Y + 3 - k * 4, 4, 1, N);
                        l.caja(X - 8, Y - 4, 6, 1, "colD"); l.caja(X - 8, Y - 7, 6, 3, "colL"); for (int k = 0; k < 5; k++) { int q = (z.T + k * 2) % 6; l.px(X - RX - 2 + k * 5, hem - q, "#7fc8f0", 0, 'e'); }
                    }
                    if (ph == Phase.Head) { l.elipse(z.hx - 1.1f, z.hy + 0.6f, z.a.hrx + 1.9f, z.a.hry + 2.1f, "col", ' ', (u, v) => u < 0.12f || v > 0.62f); l.caja(cx - 1, top + 2, 6, 1, "colL"); foreach (int u in new[] { -5, 0, 4 }) l.px(cx + u, top + 4 + (z.T + u + 6) % 3, "#7fc8f0", 0, 'e'); }
                    return;
                case G.Kimono:
                    if (ph == Phase.Back) { l.caja(X - RX - 6, Y - 5, 8, 9, "col2"); l.caja(X - RX - 6, Y - 1, 8, 1, "#cea640"); l.raya(X - RX - 3, Y - 6, X - RX - 6 + Sin(2f, w), Y - 14, l.slot2, -1, 3); }
                    if (ph == Phase.Body) { Cloth(z, "col", 0.6f); l.raya(X - 3, Y + RY, X + 4, Y - 1, "col2", 0, 2, 's'); l.raya(X + 7, Y + RY - 1, X + 3, Y + 1, "col2", 0, 2, 's'); }
                    if (ph == Phase.Front)
                    {
                        Skirt(z, Y - 4, hem - 1, RX + 1, RX + 2, "col", 9); l.raya(X + 3, Y - 5, X + 6, hem, "col2", 0, 2); l.caja(X - RX - 1, Y - 5, RX * 2 + 3, 5, "col2"); l.caja(X - RX - 1, Y - 3, RX * 2 + 3, 1, "#cea640");
                        foreach (var (u, v) in new[] { (-7, 4), (-3, -9), (-9, -8), (0, 6) }) l.dib(X + u, Y + v, ".x./xYx/.x.", 's', new[] { l.slot });
                        for (int k = 0; k < 11; k++) l.caja(X + 1 - k / 4 + Sin(0.1f * k, w), Y + 2 - k, 7, 1, l.slot, k == 10 ? -1 : k % 4 == 0 ? 1 : 0); l.caja(X - 1 + Sin(1f, w), Y - 9, 7, 2, "col2");
                    }
                    return;
                case G.Delantal:
                    if (ph == Phase.Back) { l.dib(X - RX - 7, Y - 6 + z.T % 2, "CC...CC/CcC.CcC/.CcCcC./..CcC../.C...C./C.....C"); }
                    if (ph == Phase.Body) { l.raya(X - 2, Y + RY, X - 5, Y + 2, "colD", 0, 1, 's'); l.caja(X - RX, Y - 3, RX * 2, 1, "colD", 0, 's'); }
                    if (ph == Phase.Front)
                    {
                        l.caja(X - 3, Y - 2, 11, 7, "col"); l.caja(X - 3, Y + 4, 11, 1, "colL"); for (int y = Y - 3; y >= hem; y--) { int s = R(Mathf.Sin(w + y * 0.3f) * 0.7f); l.caja(X - 6 + s, y, 16, 1, l.slot, y == hem ? -1 : 0); l.px(X - 6 + s, y, "colL"); l.px(X + 9 + s, y, "colD"); }
                        l.elipse((X + 3) / K, (Y - 5) / K, 2.7f, 2.1f, "sangre"); l.dib(X - 4, Y - 1, ".d..d/dRd.d/.d.d./dddd./.dd.."); foreach (var (u, n) in new[] { (0, 7), (3, 9), (6, 5) }) l.chorro(X + u, Y - 7, n);
                        l.dib(X + 7, Y - 9, ".o..../.o..../MMMMn./MMMMn./MRRMn./rRr..."); l.mancha(X + 5, Y + 3);
                    }
                    return;
                case G.Sudadera:
                    if (ph == Phase.Back) l.elipse((cx - 8) / K, (Y + RY) / K, 4.4f, 4.2f, "colD");
                    if (ph == Phase.Body) { Cloth(z, "col", 0.9f); l.caja(X - RX - 1, low + 1, RX * 2 + 3, 2, "colD", 0, 's'); }
                    if (ph == Phase.Front) { l.caja(X - 6, Y - 6, 13, 5, "colD"); l.caja(X - 5, Y - 5, 11, 4, "col"); l.dib(X - 8, Y - 2, ".rr/rkr/.rt"); foreach (int u in new[] { 1, 5 }) { int s = Sin(1f, w + u); l.raya(X + u, Y + RY - 2, X + u + s, Y + 1, l.slot2); l.px(X + u + s, Y, "metal", 1); } l.dib(X - 4, Y + 1, "x.x/.x./x.x"); }
                    if (ph == Phase.Head) { l.elipse(z.hx - 1.4f, z.hy + 0.5f, z.a.hrx + 1.7f, z.a.hry + 1.9f, "col", ' ', (u, v) => u < -0.05f || v > 0.6f); l.elipse(z.hx - 0.2f, z.hy + 0.5f, z.a.hrx + 0.7f, z.a.hry + 1.1f, "colD", ' ', (u, v) => u < -0.42f || v > 0.72f); }
                    return;
                case G.Militar:
                    if (ph == Phase.Back) { l.caja(X - RX - 7, Y - 5, 8, 11, "#5e5a3a"); l.caja(X - RX - 7, Y + 4, 8, 2, "#7a7450"); l.caja(X - RX - 8, Y + 6, 10, 4, "#8a7a52"); l.px(X - RX - 4, Y - 1, "oro", 1); l.caja(X - RX - 5, Y - 8, 4, 4, "metal", -1); }
                    if (ph == Phase.Body) { Cloth(z, "col", 0.5f); l.caja(X + 2, low + 2, 1, RY * 2 - 3, "colD", 0, 's'); foreach (int u in new[] { -5, 5 }) { l.caja(X + u - 1, Y + 1, 5, 4, "colD", 0, 's'); l.caja(X + u - 1, Y + 4, 5, 1, "colL", 0, 's'); } }
                    if (ph == Phase.Front)
                    {
                        l.caja(X - RX - 1, Y - 5, RX * 2 + 3, 3, "#4a3820"); l.caja(X + 1, Y - 6, 4, 5, "oro"); l.px(X + 2, Y - 4, N); l.raya(X - RX + 1, Y + RY - 2, X + RX - 2, Y - 4, "#4a3820", 0, 2);
                        for (int k = 0; k < 5; k++) l.caja(X - RX + 4 + k * 3, Y + RY - 3 - k * 2, 1, 3, "oro", 1); foreach (int u in new[] { -8, -4 }) { l.elipse((X + u) / K, (Y - 7) / K, 1.5f, 1.8f, "#46522e"); l.px(X + u, Y - 4, "oro", 1); }
                        l.dib(X + 6, Y + 1, "RYR/RYR/.Y.", 's'); l.caja(X + 6, Y - 8, 3, 3, "#46522e");
                    }
                    return;
                case G.Toga:
                    if (ph == Phase.Back) { Skirt(z, Y + 2, hem - 1, RX, RX + 5, "colD", 4); l.raya(X - RX - 9, Y + 4, X - RX + 3, Y + 1, "metal", 1, 2); l.caja(X - RX - 9, Y + 2, 2, 6, "oro"); l.caja(X - RX - 13, Y + 4, 4, 2, "#5e4024"); l.mancha(X - RX + 1, Y + 1); }
                    if (ph == Phase.Body) { Cloth(z, "col", 0.7f, 1f, -2f); l.elipse((X + 6) / K, (Y + RY - 2) / K, 3.2f, 2.4f, Fur); }
                    if (ph == Phase.Front)
                    {
                        Skirt(z, Y - 2, hem - 1, RX, RX + 3, "col", 4); for (int k = 0; k < 20; k++) { float q = k / 19f; int x = R(Mathf.Lerp(X - 6, X + RX + 2, q)), y = R(Mathf.Lerp(Y + RY + 1, Y - 7, q)); l.caja(x - 3, y - 2, 5, 5, l.slot, k % 4 == 0 ? -1 : 1); l.caja(x + 1, y + 1, 2, 2, l.slot2); }
                        l.caja(X - RX - 2, hem - 1, RX * 2 + 6, 2, "col2"); l.elipse((X - 6) / K, Y / K, 2f, 1.6f, "sangre"); l.chorro(X - 7, Y - 2, 8); l.chorro(X - 5, Y - 2, 5);
                    }
                    return;
                case G.Poncho:
                    if (ph == Phase.Front)
                    {
                        int t = Y + RY + 1, n = RY + 9;
                        for (int k = 0; k < n; k++)
                        {
                            int h = 4 + R(k * 0.95f), s = R(Mathf.Sin(w + k * 0.2f) * k * 0.08f); bool band = k % 6 == 3 || k % 6 == 4;
                            for (int x = -h; x <= h; x++) { bool zig = k % 12 < 6 && (x + 60 + k) % 4 == 0; l.px(X + x + s, t - k, band ? l.slot2 : l.slot, zig && !band ? 1 : x < -h + 3 ? 1 : x > h - 3 ? -1 : 0); }
                            if (k == n - 1) for (int x = -h; x <= h; x += 2) l.raya(X + x + s, t - k - 1, X + x + s + Sin(1f, w + x), t - k - 3, l.slot2, (x & 3) == 0 ? -1 : 0);
                        }
                        l.dib(X - 3, t - n + 7, "..k..../.kkk.k./k.k.kk./..kkk../.k..k.."); l.elipse((X + 6) / K, (t - 9) / K, 1.1f, 1.1f, N); l.elipse((X - 8) / K, (t - n + 5) / K, 1.1f, 1.1f, N); l.chorro(X + 6, t - 11, 4);
                    }
                    return;
                case G.Carton:
                    if (ph == Phase.Front)
                    {
                        int h = Mathf.Max(9, RX + 3), y0 = low - 2, y1 = Y + RY - 2;
                        l.caja(X - h, y0, h * 2 + 1, y1 - y0, "col"); l.caja(X - h, y0, 3, y1 - y0, "colL"); l.caja(X + h - 3, y0, 4, y1 - y0, "colD"); l.caja(X - h, y0, h * 2 + 1, 1, "colD");
                        l.raya(X - h, y1, X - h - 5, y1 + 4, "colL", 0, 3); l.raya(X + h, y1, X + h + 5, y1 + 3 + z.T / 3, "colD", 0, 3); l.caja(X - 1, y0, 3, y1 - y0, "#d8c89a"); l.caja(X - h, y1 - 1, h * 2 + 1, 1, "colD");
                        l.dib(X - h + 2, Y - 4, "k.k.k/kkkkk/.kkk./..k../.kkk."); l.dib(X + 4, Y - 5, "..k../.kkk./k.k.k/..k../..k.."); l.caja(X - h + 2, y0 + 1, 6, 1, "#c22a24"); l.mancha(X + 5, y0 + 1); l.chorro(X + 4, y0, 4, ' ');
                    }
                    return;
                case G.Bombero:
                    if (ph == Phase.Back) { l.caja(X - RX - 6, Y - 6, 6, 14, "#c22a24"); l.caja(X - RX - 6, Y - 6, 2, 14, "#ee5a48"); l.caja(X - RX - 5, Y + 8, 4, 2, "metal"); for (int k = 0; k < 12; k++) l.caja(X - RX - 7 - R(Mathf.Sin(k * 0.5f + w) * 2f), Y - 7 - k, 2, 1, "#d8c89a", k % 3 == 0 ? -1 : 0); }
                    if (ph == Phase.Body) Cloth(z, "col", 0.8f);
                    if (ph == Phase.Front)
                    {
                        Skirt(z, low + 3, hem, RX + 1, RX + 3, "col", 9); foreach (int y in new[] { Y - 1, hem + 1 }) { l.caja(X - RX - 2, y, RX * 2 + 5, 3, "col2", 0, 's'); l.caja(X - RX - 2, y + 1, RX * 2 + 5, 1, "metal", 1, 's'); }
                        l.caja(X + 2, low, 1, RY * 2 - 2, N); for (int k = 0; k < 3; k++) l.caja(X + 1, Y + 5 - k * 5, 4, 1, "metal", 1); l.dib(X - 8 + z.T % 2, hem, "..R../.RYR./RYWYR/.YWY."); l.px(X - 5, hem + 6 + z.T, "#ff8028", 0, 'e');
                    }
                    return;
                case G.Esqueleto:
                    if (ph == Phase.Body)
                    {
                        Cloth(z, "col", 0.3f); l.caja(X + 1, low + 2, 2, RY * 2 - 3, "#f6f0de", 0, 's'); for (int k = 0; k < 4; k++) { int y = Y + 5 - k * 3, h = 7 - k / 2; l.raya(X + 1, y, X + 1 - h, y - 2, "#f6f0de", 0, 1, 's'); l.raya(X + 2, y, X + 2 + h, y - 2, "#ded4ba", 0, 1, 's'); }
                        l.dib(X - 4, low + 1, "ww...ww/wwwwwww/.wkwkw./..www..", 's'); l.dib(X + 4, Y, "R.R/RRR/.R.", 's');
                    }
                    if (ph == Phase.Front) foreach (int u in new[] { z.a.backLegX, z.a.frontLegX }) { int x = R(u * K); l.caja(x, 3, 2, Mathf.Max(2, low - 4), "#f6f0de", 0, 's'); l.caja(x - 1, 2, 4, 1, "#f6f0de", 0, 's'); }
                    return;
                case G.General:
                    if (ph == Phase.Back) for (int k = 0; k < 20; k++) { int h = 5 + R(k * 0.4f), y = Y + RY - k; if (y < 2) break; for (int i = 0; i < h; i++) l.px(X - RX + 3 - i - R(k * 0.3f + Mathf.Sin(w + k * 0.25f) * k * 0.07f), y, i == h - 1 ? Mat("oro") : l.slot2, i % 4 == 0 ? -1 : 0); }
                    if (ph == Phase.Body) { Cloth(z, "col", 0.6f); l.caja(X + 2, low + 2, 1, RY * 2 - 2, "oro", 0, 's'); }
                    if (ph == Phase.Front)
                    {
                        l.raya(X - 6, Y + RY - 1, X + RX - 1, Y - 5, l.slot2, 0, 3); l.caja(X - RX - 1, Y - 6, RX * 2 + 3, 2, "oro"); int t = Y + RY - 3;
                        foreach (int u in new[] { -RX - 2, RX - 4 }) { l.caja(X + u, t, 8, 3, "oro"); l.caja(X + u, t + 2, 8, 1, "oro", 1); for (int k = 0; k < 4; k++) l.caja(X + u + k * 2, t - 3 + (k + z.T) % 2, 1, 3, "oro", 1); }
                        foreach (var (u, c) in new[] { (-7, "#e2322a"), (-4, "#5cc8ff"), (-1, "#8ea060") }) { l.caja(X + u, Y + 1, 2, 3, c); l.caja(X + u - (u == -4 ? 1 : 0), Y - 2, u == -4 ? 4 : 2, 3, "oro", 1); } l.dib(X - 8, Y - 4, "wkw/www");
                    }
                    return;
                case G.Astronauta:
                    if (ph == Phase.Back) { l.caja(X - RX - 7, Y - 6, 9, 16, "colD"); l.caja(X - RX - 7, Y - 6, 2, 16, "col"); l.caja(X - RX - 6, Y + 5, 5, 2, "col2"); l.px(X - RX - 4, Y + 1, z.T % 2 == 0 ? "#e2322a" : "#7fd13a"); l.raya(X - RX - 4, Y + 10, cx - 6, cy + 4, "metal", 0, 2); }
                    if (ph == Phase.Body) { Cloth(z, "col", 1.1f); foreach (int y in new[] { -5, 3 }) l.caja(X - RX - 1, Y + y, RX * 2 + 3, 1, "colD", 0, 's'); l.caja(X - 1, Y - 3, 8, 5, "metal"); l.px(X + 1, Y, "#e2322a"); l.px(X + 3, Y, "#f6cc46"); l.px(X + 5, Y, "#7fd13a"); l.caja(X, Y - 2, 6, 1, N); l.caja(X - 7, Y - 1, 4, 3, "col2"); }
                    if (ph == Phase.Head)
                    {
                        float r = z.a.hrx + 2.6f; int u = cx + 2, q = R(r * K); var rim = Mat("#c4c6cc");
                        for (int y = -q; y <= q; y++) for (int x = -q; x <= q; x++) { float d = Mathf.Sqrt(x * x + y * y); if (d <= q && d > q - 1.7f) l.px(u + x, cy + y, rim, y > 0 && x < 0 ? 1 : 0); else if (d <= q - 1.7f) l.px(u + x, cy + y, "#1e2c50", 0, 'e'); }
                        l.raya(u - q + 5, cy + 4, u - q + 9, cy + 8, "#ffffff", 0, 2); l.raya(u + 4, cy + 1, u + 9, cy + 6, "#dff4ff"); l.raya(u + 9, cy + 6, u + 6, cy + 9, "#dff4ff"); l.raya(u + 9, cy + 6, u + 11, cy + 4, "#dff4ff"); l.caja(u - 6, cy - q - 1, 13, 3, "metal"); l.px(u + 5, cy - 4 + z.T, "#ffffff");
                    }
                    return;
                case G.Basura:
                    if (ph == Phase.Front)
                    {
                        int y0 = hem, y1 = Y + RY;
                        for (int y = y0; y <= y1; y++) { float q = (y - y0) / (float)(y1 - y0); int h = R((RX + 4) * Mathf.Sqrt(Mathf.Max(0.12f, Mathf.Sin(0.35f + q * 2.35f))) + Mathf.Sin(y * 1.1f) * 0.8f); for (int x = -h; x <= h; x++) l.px(X + x, y, l.slot, (x * 3 + y * 2 + 90) % 11 == 0 ? 1 : (x - y + 90) % 9 == 0 ? -1 : 0); }
                        l.raya(X - 8, Y + 4, X - 5, Y - 4, "#8a8a9a", 1); l.caja(X - 6, y1 - 1, 13, 2, "#e2322a"); l.raya(X + 6, y1, X + 11, y1 + 4, "#e2322a", 0, 2); l.raya(X + 6, y1, X + 11, y1 - 5, "#e2322a", 0, 2);
                        l.dib(X + 3, Y - 6, "..WW/.WW./W.../WW.."); l.dib(X - 3, y0 - 2, "w.w/www/.w./.w./www/w.w"); l.elipse((X + 8) / K, (y0 + 4) / K, 1.6f, 1.2f, "#7fb83a");
                        for (int k = 0; k < 3; k++) { float q = w + k * 2.1f; int x = X + R(Mathf.Cos(q) * (RX + 8)), y = Y + 4 + R(Mathf.Sin(q * 2f) * 5); l.px(x, y, N, 0, 'e'); l.px(x + 1, y + 1, "#c4c6cc", 0, 'e'); }
                    }
                    return;
                case G.Marinero:
                    if (ph == Phase.Back) { l.caja(X - RX - 3, Y + 1, 12, 9, "col2"); l.caja(X - RX - 2, Y + 2, 10, 1, "#f6f0de"); l.caja(X - RX - 2, Y + 2, 1, 7, "#f6f0de"); }
                    if (ph == Phase.Body) { Cloth(z, "col", 0.5f); for (int k = 0; k < 7; k++) l.caja(X + 3 - k / 2, Y + 1 + k, 2 + k, 1, k % 2 == 0 ? l.slot2 : l.slot, 0, 's'); l.raya(X - 4, Y + RY - 1, X + 3, Y + 1, "col2", 0, 3, 's'); }
                    if (ph == Phase.Front) { int s = Sin(1.4f, w); l.caja(X + 1, Y - 1, 5, 4, "#e2322a"); l.raya(X + 2, Y - 2, X - 1 + s, Y - 9, "#e2322a", 0, 2); l.raya(X + 4, Y - 2, X + 6 + s, Y - 8, "#e2322a", -1, 2); l.dib(X - 8, Y - 5, "..k../.kkk./..k../k.k.k/.kkk."); l.dib(X + 5, low, "gg/.G/G./gg", 's'); }
                    return;
            }
        }

        private static void DrawHat0920(Gz z, G g)
        {
            var l = z.l; int cx = z.cx, cy = z.cy, t = z.top, b = z.top - 3; float w = z.w; const string N = "ceño";
            void Plume(int x, int y, int n, float rise, int thick) { for (int k = 0; k < n; k++) l.caja(x - k, y + R(Mathf.Sin(k / (float)n * 3f) * rise) + R(Mathf.Sin(w + k * 0.4f) * k * 0.09f) - k / 3, 2, thick - k / 5, l.slot, k % 3 == 0 ? -1 : k % 3 == 1 ? 1 : 0); }
            switch (g)
            {
                case G.Yelmo:
                    Plume(cx - 1, t + 4, 17, 6f, 6); l.elipse(z.hx - 0.2f, z.hy + 0.5f, z.a.hrx + 1.2f, z.a.hry + 1.6f, "metal"); l.raya(cx - 2, cy - 6, cx - 2, t + 2, "#4a4c54");
                    l.elipse((cx + 7) / K, cy / K, 4.4f, 3.6f, "metal"); l.caja(cx + 1, cy + 1, 13, 2, N); l.px(cx + 5, cy + 1, "#ffd45e"); l.px(cx + 9, cy + 1, "#ffd45e"); for (int k = 0; k < 3; k++) l.caja(cx + 5 + k * 3, cy - 3, 1, 3, N);
                    l.raya(cx - 7, cy + 5, cx - 4, cy + 2, "#4a4c54"); l.mancha(cx + 10, cy - 4); l.chorro(cx + 11, cy - 5, 4, ' '); return;
                case G.CascoBombero:
                    Bowl(z, 1.2f, 5f, "col"); l.caja(cx - 15, b - 2, 12, 2, "colD"); l.caja(cx - 13, b, 26, 2, "col"); l.caja(cx - 13, b + 1, 26, 1, "colL"); for (int k = 0; k < 9; k++) l.px(cx - 6 + k, b + 6 + R(Mathf.Sin(k / 8f * 3.1f) * 3f), "oro", 1);
                    l.dib(cx + 4, b + 2, ".YYYY./YYkkYY/YkYYkY/YYkkYY/.YkkY./..YY.."); l.dib(cx - 7, b + 7, z.T % 2 == 0 ? "..R../.RYR./RYWR." : ".R.../.RYR./.RWYR"); l.px(cx - 5 + z.T % 3, b + 11 + z.T, "#ff8028", 0, 'e'); return;
                case G.Vikingo:
                    foreach (int d in new[] { -1, 1 }) for (int k = 0; k < 13; k++) { int th = Mathf.Max(1, 5 - k / 3); l.caja(cx + d * (7 + R(Mathf.Sin(k * 0.17f) * 7f)) - th / 2, b + 3 + k, th, 2, k > 9 ? "ceño" : "hueso", k % 4 == 0 ? -1 : d < 0 ? 1 : 0); }
                    Bowl(z, 1.15f, 4.6f, "col"); l.caja(cx - 9, b, 19, 2, "oro"); l.caja(cx, b + 1, 2, 6, "oro", 1); for (int k = 0; k < 5; k++) l.px(cx - 8 + k * 4, b, N); l.caja(cx + 6, b - 6, 2, 6, "oro"); l.mancha(cx + 13, b + 12, ' '); l.chorro(cx + 13, b + 11, 4, ' '); return;
                case G.Romano:
                    for (int k = 0; k < 24; k++) { float q = k / 23f * 3.3f - 0.1f; int h = 7 + (k % 2); float u = Mathf.Cos(q), v = Mathf.Sin(q); for (int j = 0; j < h; j++) l.px(cx - 1 + R(u * (8 + j)), b + 1 + R(v * (6 + j)) + Sin(0.12f * j, w + k * 0.5f), l.slot, k % 3 == 0 ? -1 : j > 4 ? 1 : 0); }
                    Bowl(z, 1.12f, 4.4f, "oro"); l.caja(cx - 9, b, 20, 2, "oro", 1); l.caja(cx - 6, cy - 6, 5, b - cy + 6, "oro"); l.caja(cx - 6, cy - 6, 1, b - cy + 6, "oro", 1); l.caja(cx - 10, b - 4, 3, 4, "oro", -1); l.dib(cx + 2, b + 3, "y.y/yyy"); return;
                case G.Helice:
                {
                    Bowl(z, 1.1f, 3.9f, "col"); foreach (var (u, c) in new[] { (-5, "#f6cc46"), (0, "#3a7ad8"), (5, "#4aa84a") }) for (int y = b; y < b + 7; y++) for (int x = 0; x < 3; x++) if (l.en(cx + u + x - 1, y) == l.slot) l.px(cx + u + x - 1, y, c);
                    l.caja(cx + 5, b - 1, 11, 2, "colD"); l.caja(cx, b + 5, 2, 5, "metal"); int h = new[] { 11, 8, 3, 1, 5, 9 }[z.T % 6]; l.caja(cx - h, b + 10, h + 1, 2, "#e2322a"); l.caja(cx + 1, b + 10, h + 1, 2, "#f6cc46"); l.caja(cx, b + 9, 2, 4, "metal", 1);
                    if (z.T % 6 == 2) l.dib(cx + 4, b + 11, "R./.R"); return;
                }
                case G.Chistera:
                    for (int y = 0; y < 21; y++) { int h = y > 17 ? 8 : 7, s = R(y * y * 0.007f * (1f + Mathf.Sin(w) * 0.35f)); l.caja(cx - h - s, b + 2 + y, h * 2, 1, l.slot, y == 20 ? 1 : 0); l.px(cx - h + 1 - s, b + 2 + y, "colL"); l.px(cx + h - 2 - s, b + 2 + y, "colD"); }
                    l.caja(cx - 12, b, 25, 2, "col"); l.caja(cx - 12, b + 1, 25, 1, "colL"); l.caja(cx - 7, b + 2, 14, 3, "#c22a24"); l.caja(cx + 2, b + 6, 7, 5, "#f6f0de"); l.dib(cx + 3, b + 6, "r.r/.rr/rr.");
                    l.elipse((cx - 2) / K, (b + 15) / K, 1.5f, 1.5f, N); l.px(cx - 3, b + 15, "#ffd45e"); l.px(cx - 1, b + 15, "#ffd45e"); return;   // alguien vive dentro
                case G.Bufon:
                    Bowl(z, 1.15f, 3.4f, "col");
                    foreach (var (dx, dy, c, k0) in new[] { (-13, 1, "#f6cc46", 0f), (-3, 13, "#e2322a", 1f), (12, 5, "#3aa88a", 2f) })
                    {
                        int s = Sin(1.6f, w + k0), ex = cx + dx + s, ey = b + 4 + dy; l.tubo(cx / K, (b + 4) / K, (cx + dx * 0.7f) / K, (b + 6 + dy * 0.9f) / K, 2.8f, 1.9f, c); l.tubo((cx + dx * 0.7f) / K, (b + 6 + dy * 0.9f) / K, ex / K, ey / K, 1.9f, 0.9f, c); l.punto(ex / K, (ey - 1) / K, 1.5f, "oro"); l.px(ex, ey - 2, N);
                    }
                    for (int k = 0; k < 6; k++) l.dib(cx - 11 + k * 4, b - 2, k % 2 == 0 ? "ccc/.c." : "YYY/.Y."); return;
                case G.Rey:
                    l.elipse((cx) / K, (b + 6) / K, 5f, 3.4f, "col"); foreach (int u in new[] { -10, -5, 0, 5, 10 }) { int h = u == 0 ? 13 : Mathf.Abs(u) == 5 ? 10 : 11; for (int y = 0; y < h; y++) { int q = Mathf.Max(0, 2 - y / 4); l.caja(cx + u - q, b + 1 + y, q * 2 + 1, 1, "oro", y > 7 ? 1 : 0); } l.punto((cx + u) / K, (b + 1 + h) / K, 1.1f, u % 10 == 0 ? "#e2322a" : "#5cc8ff"); }
                    l.caja(cx - 11, b, 23, 4, "oro"); l.caja(cx - 11, b + 3, 23, 1, "oro", 1); for (int k = 0; k < 5; k++) l.caja(cx - 9 + k * 4, b + 1, 2, 2, k % 2 == 0 ? "#e2322a" : "#7fd13a"); for (int k = 0; k < 8; k++) l.caja(cx - 11 + k * 3, b - 2, 2, 2, "#f6f0de"); for (int k = 0; k < 4; k++) l.px(cx - 9 + k * 6, b - 1, N);
                    { int q = z.T % 5; l.dib(cx - 9 + q * 5, b + 10, q % 2 == 0 ? ".W./WWW/.W." : ".../.W./...", 'e'); } l.mancha(cx + 8, b, ' '); l.chorro(cx + 9, b - 1, 5, ' '); return;
                case G.Mexicano:
                    for (int x = -22; x <= 22; x++) { int up = R(x * x * 0.019f); l.caja(cx + x, b - 1 + up, 1, 3, l.slot, up > 6 ? 1 : 0); l.px(cx + x, b + 2 + up, "#c22a24"); if ((x + 44) % 4 == 0) l.px(cx + x, b + up, "#3aa88a"); if (Mathf.Abs(x) > 5 && (x + 44) % 5 == 0) { int s = Sin(1f, w + x); l.caja(cx + x + s, b - 4 + up, 2, 2, "#f6f0de"); } }
                    for (int y = 0; y < 13; y++) { int h = 7 - R(y * y * 0.028f); l.caja(cx - h, b + 2 + y, h * 2 + 1, 1, l.slot, 0); l.px(cx - h, b + 2 + y, "colL"); l.px(cx + h, b + 2 + y, "colD"); if (y == 2 || y == 3) l.caja(cx - h, b + 2 + y, h * 2 + 1, 1, "#c22a24"); if (y == 6) for (int x = -h; x < h; x += 2) l.px(cx + x, b + 2 + y, "#3aa88a"); } l.dib(cx - 2, b + 9, ".www./wkwkw/wwwww/.wkw."); return;
                case G.Cocinero:
                    l.caja(cx - 8, b, 17, 7, "col"); for (int k = 0; k < 6; k++) l.caja(cx - 6 + k * 3, b, 1, 7, "colD"); { int s = Sin(1f, w); foreach (var (u, v, r) in new[] { (-9, 12, 4.4f), (8, 12, 4.4f), (-4, 17, 4.6f), (5, 17, 4.2f), (0, 12, 5f) }) l.elipse((cx + u + s) / K, (b + v) / K, r, r * 0.9f, "col"); l.caja(cx - 6, b + 9, 1, 5, "colD"); l.caja(cx + 4, b + 9, 1, 6, "colD"); }
                    l.dib(cx + 3, b + 14, "..cc../.cccc./.D.D.."); l.dib(cx - 14, b + 5, "......M./.....MM./oooMMMR./..MMMRR.", ' '); l.mancha(cx - 5, b + 5); l.chorro(cx - 5, b + 4, 6); l.elipse((cx + 6) / K, (b + 3) / K, 1.7f, 1.3f, "#c22a24"); return;
                case G.Bruja:
                    for (int y = 0; y < 22; y++) { float q = y / 21f; int h = R(Mathf.Lerp(8f, 1f, q)), s = R(q * q * (9f + Mathf.Sin(w) * 2f)), dy = q > 0.75f ? R((q - 0.75f) * 14f) : 0; l.caja(cx - h - s, b + 2 + y - dy, h * 2 + 1, 1, l.slot, (y + 2) % 6 == 0 ? -1 : 0); l.px(cx - h - s, b + 2 + y - dy, "colL"); }
                    for (int x = -17; x <= 17; x++) l.caja(cx + x, b - 1 + R(Mathf.Sin(x * 0.3f) * 0.9f) - (Mathf.Abs(x) > 12 ? 1 : 0), 1, 3, l.slot, x % 6 == 0 ? -1 : 1); l.caja(cx - 8, b + 2, 17, 3, "#8ea060"); l.caja(cx + 1, b + 1, 5, 5, "oro", 1); l.caja(cx + 2, b + 2, 3, 3, N);
                    { int d = 3 + z.T % 4; l.raya(cx - 15, b - 2, cx - 15, b - 2 - d, "#c4c6cc"); l.dib(cx - 17, b - 5 - d, "k.k.k/.kRk./k.k.k"); } l.px(cx - 4 + z.T, b + 12 + z.T % 3 * 2, "#b5e550", 0, 'e'); return;
                case G.Pincho:
                    Bowl(z, 1.18f, 4.7f, "col"); l.caja(cx - 9, b - 1, 23, 2, "colD"); l.caja(cx - 9, b + 1, 20, 1, "oro"); l.caja(cx - 2, b + 6, 5, 2, "oro"); for (int k = 0; k < 11; k++) { int th = k < 3 ? 3 : k < 7 ? 2 : 1; l.caja(cx - th / 2, b + 8 + k, th, 1, "oro", k > 5 ? 1 : 0); }
                    l.dib(cx + 3, b + 1, "Y.YYY.Y/YYYkYYY/.YYkYY./..YYY.."); l.dib(cx - 3, b + 12, ".MMMM../MMkMkM./MMMMMMr/.r.rr.."); l.chorro(cx, b + 11, 4, ' '); return;   // algo ensartado
            }
        }
    }
}
