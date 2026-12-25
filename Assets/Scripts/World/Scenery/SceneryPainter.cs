using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.90 — PINTA EL MAPA con el escenario de su ambiente:
    ///   1) <see cref="PlacePieces"/> planta las PIEZAS SÓLIDAS (sofá, coche,
    ///      tanque, ataúdes de pie...) en sitios llanos. Cambia qué es sólido, así
    ///      que sale de la semilla y es IGUAL en todos los PCs.
    ///   2) <see cref="Paint"/> colorea: interior, piel, borde oscuro, sombra,
    ///      cosas enterradas, las piezas y los adornos de superficie (estos sin
    ///      física: alfa <see cref="DestructibleTerrain.DecorAlpha"/>).
    /// </summary>
    public static class SceneryPainter
    {
        public struct Placed { public Pix art; public int x, y; }

        /// <summary>
        ///  Busca sitios llanos sobre el agua y planta piezas. <paramref name="waterPx"/>:
        ///  altura del mar en píxeles (no se planta nada que se moje).
        /// </summary>
        public static List<Placed> PlacePieces(bool[] solid, int w, int h, int seed, SceneryTheme theme, int waterPx, List<RectInt> keepOut = null)
        {
            var list = new List<Placed>();
            var arts = theme.SetPieces(new System.Random(seed ^ 0x51ECE));
            if (arts.Count == 0) return list;
            var rng = new System.Random(seed ^ 0x9A1ACE);
            int count = Mathf.Max(3, Mathf.RoundToInt(w / 440f));
            var used = new List<RectInt>(); if (keepOut != null) used.AddRange(keepOut);   // 0.99.25: los castillos
            int next = rng.Next(arts.Count);
            for (int n = 0; n < count; n++)
            {
                var art = arts[(next + n) % arts.Count];
                for (int tries = 0; tries < 40; tries++)
                {
                    int x = (int)(w * 0.05f) + rng.Next(Mathf.Max(1, (int)(w * 0.9f) - art.W));
                    // Superficie de cada columna (de arriba abajo: lo primero sólido)
                    int lo = int.MaxValue, hi = int.MinValue;
                    bool ok = true;
                    for (int c = 0; c < art.W && ok; c += 2)
                    {
                        int top = -1;
                        for (int y = h - 2; y > 0; y--) if (solid[y * w + x + c]) { top = y; break; }
                        if (top < 0) { ok = false; break; }
                        lo = Mathf.Min(lo, top); hi = Mathf.Max(hi, top);
                    }
                    if (!ok || hi - lo > 10 || lo < waterPx + 24 || hi + art.H > h - 40) continue;
                    var rect = new RectInt(x - 40, hi - 10, art.W + 80, art.H + 40);
                    bool clash = false;
                    foreach (var u in used) if (u.Overlaps(rect)) { clash = true; break; }
                    if (clash) continue;
                    int baseY = hi - 1;
                    // Calza la pieza: rellena el hueco entre el suelo y su base (nada flota)
                    for (int c = 0; c < art.W; c++)
                    {
                        int col = x + c;
                        for (int y = baseY; y > 0 && !solid[y * w + col]; y--) solid[y * w + col] = true;
                    }
                    for (int j = 0; j < art.H; j++)
                        for (int i = 0; i < art.W; i++)
                            if (art.P[j * art.W + i].a > 100) solid[(baseY + j) * w + x + i] = true;
                    used.Add(rect);
                    list.Add(new Placed { art = art, x = x, y = baseY });
                    break;
                }
            }
            return list;
        }

        /// <summary>
        ///  1.0 — La tierra es una baldosa de 256×256 que se repite. En algunos ambientes un borde no
        ///  casaba con el de enfrente y se veía un escalón de tono recto de lado a lado del mapa. Donde
        ///  no casa (y solo ahí: los ladrillos ya encajan), el final se va deshaciendo a manchas en
        ///  el reflejo del principio, como el resto de la tierra.
        /// </summary>
        public static void CloseSeams(Color32[] p)
        {
            const int N = 256, Band = 44;
            if (p == null || p.Length != N * N) return;
            static int Diff(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
            for (int axis = 0; axis < 2; axis++)
            {
                int At(int along, int across) => axis == 0 ? across * N + along : along * N + across;
                long seam = 0, normal = 0;
                for (int i = 0; i < N; i++)
                {
                    seam += Diff(p[At(i, N - 1)], p[At(i, 0)]);
                    for (int k = 1; k < 9; k++) normal += Diff(p[At(i, k * 28)], p[At(i, k * 28 - 1)]);
                }
                if (seam * 8 < normal * 1.5f + N * 8 * 3) continue;
                for (int d = 1; d < Band; d++)
                    for (int i = 0; i < N; i++)
                    {
                        uint h = unchecked((uint)((i >> 1) * 73856093 ^ (d >> 1) * 19349663)); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                        float blot = Mathf.PerlinNoise(i * 0.09f + axis * 31f, d * 0.13f + 7f);
                        if (blot * 0.8f + (h & 1023) / 1024f * 0.2f > 0.15f + 0.7f * d / Band) p[At(i, N - d)] = p[At(i, d)];
                    }
            }
        }

        /// <summary>Colorea el mapa entero. Devuelve los colores (sólido = alfa 255, adornos = 254, aire = 0).</summary>
        public static Color32[] Paint(bool[] solid, int w, int h, int seed, SceneryTheme theme, List<Placed> pieces)
        {
            var px = new Color32[w * h];
            var ground = SceneryPolish.Ground(theme, seed ^ 0x6A0, CloseSeams);   // 0.99.20: varias baldosas que encajan, para que no se repita
            var skin = theme.Skin(new System.Random(seed ^ 0x5C1));
            var edge = theme.Edge;
            var dist = TerrainSkin.DistanceToAir(solid, w, h, 6);
            // Profundidad desde la superficie de arriba, columna a columna
            for (int x = 0; x < w; x++)
            {
                int depth = -1;
                for (int y = h - 1; y >= 0; y--)
                {
                    int i = y * w + x;
                    if (!solid[i]) { depth = -1; continue; }
                    depth = depth < 0 ? 0 : depth + 1;
                    var c = TerrainSkin.Shade(SceneryPolish.Pick(ground, x, y, seed), skin, x, depth, dist[i], edge);
                    c.a = 255;
                    px[i] = c;
                }
            }
            // Cosas enterradas: se ven en los cortes y al abrir cráteres
            var buried = theme.Buried(new System.Random(seed ^ 0xB0E));
            if (buried.Count > 0)
            {
                var rng = new System.Random(seed ^ 0xD16);
                int n = w * h / 26000;
                for (int k = 0; k < n; k++)
                {
                    var art = buried[rng.Next(buried.Count)];
                    int x0 = rng.Next(w - art.W), y0 = rng.Next(h - art.H);
                    if (dist[(y0 + art.H / 2) * w + x0 + art.W / 2] < 6 || !solid[(y0 + art.H + skin.H) % h * w + x0]) continue;
                    for (int j = 0; j < art.H; j++)
                        for (int i = 0; i < art.W; i++)
                        {
                            var c = art.P[j * art.W + i];
                            int idx = (y0 + j) * w + x0 + i;
                            if (c.a > 100 && solid[idx] && dist[idx] >= 4) { c = Pix.Mix(c, px[idx], 0.25f); c.a = 255; px[idx] = c; }
                        }
                }
            }
            // Las piezas, encima de todo
            foreach (var p in pieces)
                for (int j = 0; j < p.art.H; j++)
                    for (int i = 0; i < p.art.W; i++)
                    {
                        var c = p.art.P[j * p.art.W + i];
                        if (c.a <= 100) continue;
                        c.a = 255;
                        px[(p.y + j) * w + p.x + i] = c;
                    }
            // Adornos de superficie (sin física)
            var decor = theme.Decor(new System.Random(seed ^ 0xDEC));
            if (decor.Count > 0)
            {
                var rng = new System.Random(seed ^ 0xF10);
                for (int x = 4; x < w - 24; x += 3)
                {
                    if (rng.NextDouble() > 0.12) continue;
                    var art = decor[rng.Next(decor.Count)];
                    for (int y = h - art.H - 2; y > 1; y--)
                    {
                        int i = y * w + x;
                        if (!solid[i]) continue;
                        if (solid[(y + 1) * w + x]) break;
                        // Solo sobre suelo más o menos plano
                        if (!solid[y * w + x + art.W - 1] || solid[(y + 2) * w + x + art.W - 1]) break;
                        for (int j = 0; j < art.H; j++)
                            for (int k = 0; k < art.W; k++)
                            {
                                var c = art.P[j * art.W + k];
                                int idx = (y + 1 + j) * w + x + k;
                                if (c.a == 0 || solid[idx]) continue;
                                c.a = DestructibleTerrain.DecorAlpha;
                                px[idx] = c;
                            }
                        break;
                    }
                }
            }
            return px;
        }
    }
}
