using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using UnityEngine;
using Ratms.World;
using Ratms.World.Scenery;

/// <summary>Visor fuera de Unity: compone cada escenario como se vería en el juego y lo guarda en PNG.</summary>
public static class Preview
{
    const int W = 960, H = 540;          // pantalla virtual
    const float Unit = 32f;              // píxeles de pantalla por unidad (zoom normal del juego)

    public static void Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : ".";
        string only = args.Length > 1 ? args[1] : null;
        foreach (var t in SceneryThemes.All())
        {
            if (only != null && !t.Type.ToString().Equals(only, StringComparison.OrdinalIgnoreCase)) continue;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var layers = t.Layers(new System.Random(7));
            var sky = t.Sky(); var air = SceneryPolish.Air(sky); Pix soil = null; Color32 deep = default;
            for (int li = 0; li < layers.Count; li++)
            {
                var l = layers[li]; SceneryPolish.Amounts(l.depth, t.Indoor, out float gray, out float haze); SceneryPolish.Calm(l.tex, air, gray, haze); l.fill = SceneryPolish.Calm(l.fill, air, gray, haze); l.fillTop = SceneryPolish.Calm(l.fillTop, air, gray, haze);
                foreach (var pa in l.props) if (pa.motion != Motion.Pulse && pa.motion != Motion.Flicker) foreach (var f in pa.frames) SceneryPolish.Calm(f, air, gray, haze);
                if (li == layers.Count - 1 && !t.Indoor && l.fill.a > 0) soil = SceneryPolish.Subsoil(SceneryPolish.Foot(l.tex, l.fill), (int)t.Type * 31 + 5, out deep);
            }
            long tl = sw.ElapsedMilliseconds;
            var g = t.Ground(new System.Random(3)); var skin = t.Skin(new System.Random(4)); var cave = t.Cave(new System.Random(5));
            var pieces = t.SetPieces(new System.Random(6)); var decor = t.Decor(new System.Random(8)); var buried = t.Buried(new System.Random(9));
            long tg = sw.ElapsedMilliseconds - tl;
            // Dos vistas: cámara a la izquierda y desplazada 14 u a la derecha (se nota el parallax)
            for (int view = 0; view < 2; view++)
            {
                var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
                var px = new Color32[W * H];
                float camX = view * 14f, camY = view * -9f;   // la segunda, mirando hacia abajo
                // cielo
                for (int y = 0; y < H; y++) { var c = sky.P[Math.Min(sky.H - 1, (int)((y / (float)H) * sky.H)) * sky.W]; for (int x = 0; x < W; x++) px[(H - 1 - y) * W + x] = c; }
                foreach (var l in layers)
                {
                    bool last = l == layers[layers.Count - 1] && soil != null;
                    float s = Unit / l.ppu;   // píxeles de pantalla por píxel de la capa
                    float ox = -camX * (1f - l.depth) * Unit;   // desplazamiento de la capa en pantalla
                    float baseScreenY = H * 0.36f + (l.baseY - camY * (1f - l.depth)) * Unit;
                    for (int y = 0; y < H; y++)
                    {
                        float ly = (y - baseScreenY) / s;   // y de pantalla desde abajo
                        for (int x = 0; x < W; x++)
                        {
                            Color32 c;
                            if (ly < 0 && last) { int sy = soil.H - 1 + (int)Math.Floor(ly); int sxx = (int)Math.Floor((x - W / 2f - ox) / s); sxx = ((sxx % soil.W) + soil.W) % soil.W; c = sy < 0 ? deep : soil.P[sy * soil.W + sxx]; }
                            else if (ly < 0) c = l.fill;
                            else if (ly >= l.tex.H) c = l.fillTop;
                            else
                            {
                                int lx = (int)Math.Floor((x - W / 2f - ox) / s); lx = ((lx % l.tex.W) + l.tex.W) % l.tex.W;
                                c = l.tex.P[(int)ly * l.tex.W + lx];
                            }
                            Blend(px, x, H - 1 - y, c);
                        }
                    }
                    foreach (var p in l.props)
                    {
                        var f = p.frames[0];
                        if (p.motion == Motion.Spin) f = Rotate(f, 17f);
                        for (int rep = -2; rep <= 2; rep++)
                        {
                            float cx = W / 2f + ox + (p.x + rep * l.tex.W) * s - f.W * p.px * s, cy = baseScreenY + p.y * s - f.H * p.py * s;
                            for (int j = 0; j < f.H * s; j++) for (int i = 0; i < f.W * s; i++)
                                {
                                    int sx = (int)(cx + i), sy = (int)(cy + j); if (sx < 0 || sx >= W || sy < 0 || sy >= H) continue;
                                    var c = f.P[(int)(j / s) * f.W + (p.flip ? f.W - 1 - (int)(i / s) : (int)(i / s))];
                                    Blend(px, sx, H - 1 - sy, c);
                                }
                        }
                    }
                }
                // Terreno de muestra: colina con cueva, piel, borde, piezas y adornos
                var solid = new bool[W * H];
                for (int x = 0; x < W; x++)
                {
                    float hgt = H * 0.2f + 70f * (float)Math.Sin((x + camX * Unit) * 0.006f) + 30f * (float)Math.Sin((x + camX * Unit) * 0.021f);
                    for (int y = 0; y < hgt; y++) solid[y * W + x] = true;
                }
                // una cueva
                for (int y = 30; y < 100; y++) for (int x = 380; x < 620; x++) if (((x - 500) * (x - 500)) / 14000f + ((y - 64) * (y - 64)) / 1100f < 1f) solid[y * W + x] = false;
                // piezas sólidas encima
                int pxp = 60;
                foreach (var piece in pieces)
                {
                    int top = 0; while (top < H && solid[top * W + pxp + piece.W / 2]) top++;
                    for (int j = 0; j < piece.H; j++) for (int i = 0; i < piece.W; i++) { var c = piece.P[j * piece.W + i]; if (c.a > 100 && pxp + i < W && top + j < H) { solid[(top + j) * W + pxp + i] = true; } }
                    PieceAt(px, piece, pxp, top);
                    pxp += piece.W + 40; if (pxp > W - 100) break;
                }
                PaintTerrain(px, solid, g, skin, cave, t.Edge, buried);
                // adornos
                var r = new System.Random(11);
                for (int x = 6; x < W - 20; x += 9)
                {
                    if (r.NextDouble() > 0.33) continue;
                    int top = 0; while (top < H - 1 && solid[top * W + x]) top++;
                    if (top < 4 || solid[Math.Min(H - 1, top + 2) * W + x]) continue;
                    var d = decor[r.Next(decor.Count)];
                    PieceAt(px, d, x, top);
                }
                // rata de referencia (0.29 × 0.77 u)
                for (int y = 0; y < 25; y++) for (int x = 0; x < 9; x++) Blend(px, W / 2 + x, H - 1 - ((int)(H * 0.2f + 140) + y), Pix.C(240, 60, 200, 200));
                for (int i = 0; i < W * H; i++) { var c = px[i]; bmp.SetPixel(i % W, i / W, System.Drawing.Color.FromArgb(255, c.r, c.g, c.b)); }
                bmp.Save(System.IO.Path.Combine(outDir, $"esc_{t.Type}_{view}.png"), ImageFormat.Png);
            }
            Console.WriteLine($"{t.Type}: capas {tl} ms · terreno {tg} ms · {layers.Count} capas, {pieces.Count} piezas");
        }
    }

    static Pix Rotate(Pix f, float deg)
    {
        var o = new Pix(f.W, f.H); double a = deg * Math.PI / 180, ca = Math.Cos(a), sa = Math.Sin(a);
        for (int y = 0; y < f.H; y++) for (int x = 0; x < f.W; x++) { double dx = x - f.W / 2.0, dy = y - f.H / 2.0; int sx = (int)(dx * ca + dy * sa + f.W / 2.0), sy = (int)(-dx * sa + dy * ca + f.H / 2.0); if (sx >= 0 && sy >= 0 && sx < f.W && sy < f.H) o.P[y * f.W + x] = f.P[sy * f.W + sx]; }
        return o;
    }

    static void PieceAt(Color32[] px, Pix p, int x0, int y0)
    {
        for (int j = 0; j < p.H; j++) for (int i = 0; i < p.W; i++) { int x = x0 + i, y = y0 + j; if (x < 0 || x >= W || y < 0 || y >= H) continue; Blend(px, x, H - 1 - y, p.P[j * p.W + i]); }
    }

    static void Blend(Color32[] px, int x, int y, Color32 c)
    {
        if (c.a == 0) return;
        int i = y * W + x; var d = px[i]; float a = c.a / 255f;
        px[i] = new Color32((byte)(c.r * a + d.r * (1 - a)), (byte)(c.g * a + d.g * (1 - a)), (byte)(c.b * a + d.b * (1 - a)), 255);
    }

    /// <summary>Igual que hará el juego: interior con la textura, piel en los techos, borde oscuro, sombra en los bordes y cosas enterradas.</summary>
    static void PaintTerrain(Color32[] px, bool[] solid, Pix g, Pix skin, Pix cave, Color32 edge, List<Pix> buried)
    {
        var dist = TerrainSkin.DistanceToAir(solid, W, H, 12);
        var depthFromTop = new int[W * H];
        for (int x = 0; x < W; x++) { int d = 99; for (int y = H - 1; y >= 0; y--) { if (!solid[y * W + x]) { d = -1; continue; } d = d < 0 ? 0 : d + 1; depthFromTop[y * W + x] = d; } }
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (!solid[i]) { if (y < 100 && x > 380 && x < 620) Blend(px, x, H - 1 - y, cave.P[(y % cave.H) * cave.W + (x % cave.W)]); continue; }
                if (px[(H - 1 - y) * W + x].a == 255 && false) continue;
                var c = TerrainSkin.Shade(g.P[(y & 255) * 256 + (x & 255)], skin, x, depthFromTop[i], dist[i], edge);
                Blend(px, x, H - 1 - y, c);
            }
    }
}
