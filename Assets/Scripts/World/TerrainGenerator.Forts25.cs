using System.Collections.Generic;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.25 — MODO FUERTES: canal de agua en medio y un castillo de piedra en cada lado (dos torres
    ///  desiguales y el cuerpo central, con almenas). Sale solo del tamaño del mapa y de la forma, así que es igual en
    ///  todos los PCs. Es tierra normal con otro color: se rompe y se derrumba como siempre.
    /// </summary>
    public partial class TerrainGenerator
    {
        public sealed class Fort { public int side; public RectInt box; public readonly List<Vector2Int> towers = new(); public Vector2Int gate; public readonly List<Vector2Int> banners = new(); }
        /// <summary>Los castillos de este mapa, en píxeles (vacío si no es el modo Fuertes).</summary>
        public static readonly List<Fort> Forts = new();
        private static bool[] fortStone; private static int fortW;
        /// <summary>¿Este píxel era del castillo?</summary>
        public static bool IsFortPx(int x, int y) => fortStone != null && x >= 0 && y >= 0 && x < fortW && y * fortW + x < fortStone.Length && fortStone[y * fortW + x];
        private const int Merlon = 13, GateW = 30, GateH = 40;

        private void FortShape(bool[] solid)
        {
            float ppu = PixelsPerUnit; int seabed = 20;
            int g0 = Mathf.RoundToInt(width * 0.43f), g1 = Mathf.RoundToInt(width * 0.57f);   // canal central hasta el agua
            for (int x = g0; x < g1; x++) for (int y = seabed; y < height; y++) solid[y * width + x] = false;
            fortStone = new bool[width * height]; fortW = width;
            for (int side = 0; side < 2; side++)
            {
                int cx = Mathf.RoundToInt(width * (side == 0 ? 0.17f : 0.83f)), dir = side == 0 ? 1 : -1, top = seabed;   // la torre alta, por fuera
                for (int y = height - 1; y >= 0; y--) if (solid[y * width + cx]) { top = y; break; }
                int roof = height - Mathf.RoundToInt(3f * ppu); var f = new Fort { side = side, gate = new Vector2Int(cx, top) };
                void Block(int a, int b, int tall, bool tower)
                {
                    int x0 = Mathf.Min(cx + a * dir, cx + b * dir), x1 = Mathf.Max(cx + a * dir, cx + b * dir), yTop = Mathf.Min(roof, top + tall);
                    for (int x = Mathf.Max(0, x0); x <= Mathf.Min(width - 1, x1); x++)
                    {
                        int up = ((x - x0) / Merlon) % 2 == 1 ? yTop - Merlon : yTop;
                        for (int y = seabed; y <= up; y++) { int i = y * width + x; if (y >= top - 7 || !solid[i]) fortStone[i] = true; solid[i] = true; }
                    }
                    if (tower) f.towers.Add(new Vector2Int((x0 + x1) / 2, yTop));
                }
                // Cuerpo: 9 huecos de almena (117 px). Torres: 3, más altas y más salidas
                Block(-58, 58, 94, false); Block(-97, -59, 146, true); Block(59, 97, 118, true);
                f.banners.Add(new Vector2Int(cx - 34, top + 74)); f.banners.Add(new Vector2Int(cx + 34, top + 74));
                f.box = new RectInt(cx - 98, top - 8, 197, Mathf.Min(roof, top + 146) - top + 9); Forts.Add(f);
            }
        }

        /// <summary>Donde no se plantan coches ni tanques: encima de los castillos.</summary>
        private static List<RectInt> FortKeepOut()
        {
            if (Forts.Count == 0) return null;
            var l = new List<RectInt>(); foreach (var f in Forts) l.Add(new RectInt(f.box.x - 20, 0, f.box.width + 40, 4000)); return l;
        }

        /// <summary>Sillares, almenas, puerta con su reja y saeteras, por encima de lo que haya pintado el escenario.</summary>
        private void PaintForts(Color32[] px)
        {
            if (Forts.Count == 0 || fortStone == null) return;
            Color32 ink = Pix.Hex(0x1d1917);
            foreach (var f in Forts)
            {
                Color32 stone = Pix.Hex(f.side == 0 ? 0x8a8478 : 0x9a8a74); int x0 = Mathf.Max(1, f.box.x), x1 = Mathf.Min(width - 2, f.box.xMax);
                for (int x = x0; x <= x1; x++)
                    for (int y = 1; y < height - 1; y++)
                    {
                        int i = y * width + x;
                        if (!fortStone[i]) { if (y > f.box.y && px[i].a == DestructibleTerrain.DecorAlpha) px[i] = default; continue; }   // sin hierba en las almenas
                        int row = y / 9, gx = x + (row & 1) * 8, col = gx / 16, mx = gx % 16, my = y % 9;
                        float k = 1f + (Pix.Hash(col, row, 251) - 0.5f) * 0.3f; if (my == 8 || mx == 1) k += 0.13f; if (my == 1 || mx == 15) k -= 0.12f; if (mx == 0 || my == 0) k = 0.55f;
                        if (Pix.Hash(x, y, 252) > 0.94f) k -= 0.12f; if (Pix.Hash(col, row, 253) > 0.93f && my > 2 && my < 6) k -= 0.2f;   // desconchones
                        k *= Mathf.Lerp(0.8f, 1.06f, Mathf.Clamp01((y - f.box.y) / 100f));
                        var c = new Color32((byte)Mathf.Clamp(stone.r * k, 0, 255), (byte)Mathf.Clamp(stone.g * k, 0, 255), (byte)Mathf.Clamp(stone.b * k, 0, 255), 255);
                        bool up = !fortStone[i + width], l = !fortStone[i - 1] && y > f.box.y + 8, r = !fortStone[i + 1] && y > f.box.y + 8;
                        if (l || r || up) c = ink; else if (y + 2 < height && !fortStone[i + 2 * width]) c = Pix.Hex(0xd6cfbe);
                        px[i] = c;
                    }
                void Put(int x, int y, Color32 c) { if (x > 0 && y > 0 && x < width && y < height && fortStone[y * width + x]) px[y * width + x] = c; }
                // La puerta, con arco, tablas y reja
                for (int y = 0; y < GateH; y++)
                    for (int x = -GateW / 2 - 3; x <= GateW / 2 + 3; x++)
                    {
                        float arch = Mathf.Max(0f, y - (GateH - 13)) / 13f, half = GateW * 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - arch * arch)); float d = Mathf.Abs(x);
                        if (d > half + 3f) continue; int wx = f.gate.x + x, wy = f.gate.y + y;
                        if (d > half) { Put(wx, wy, (y / 6 + (x > 0 ? 1 : 0)) % 2 == 0 ? Pix.Hex(0xb8b0a0) : Pix.Hex(0x9c9484)); continue; }
                        var wood = (x + 60) % 6 == 0 ? Pix.Hex(0x2a1810) : Pix.Hash(x / 6, y / 5, 254) > 0.5f ? Pix.Hex(0x5e3c22) : Pix.Hex(0x4e3018);
                        if (y > GateH * 0.45f && ((x + 60) % 7 < 2 || y % 8 < 2)) wood = (x + 60) % 7 == 0 || y % 8 == 1 ? Pix.Hex(0x9a9eaa) : Pix.Hex(0x565a66);   // la reja, a medio bajar
                        if (Mathf.Abs(d - half) < 1.5f) wood = ink; Put(wx, wy, wood);
                    }
                // Saeteras con luz dentro
                foreach (var (sx, sy) in new[] { (f.towers[0].x, f.towers[0].y - 48), (f.towers[0].x, f.towers[0].y - 88), (f.towers[1].x, f.towers[1].y - 46), (f.gate.x - 13, f.gate.y + 58), (f.gate.x + 13, f.gate.y + 58) })
                    for (int y = -7; y <= 7; y++) for (int x = -2; x <= 2; x++) Put(sx + x, sy + y, Mathf.Abs(x) == 2 || Mathf.Abs(y) == 7 ? ink : y > 3 ? Pix.Hex(0xc87a2a) : Pix.Hex(0xffd45e));
            }
        }
    }
}
