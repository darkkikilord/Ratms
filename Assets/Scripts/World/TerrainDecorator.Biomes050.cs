using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.50 — DECORACIÓN DE LOS AMBIENTES NUEVOS. Tres pasadas, igual que los
    ///  de siempre (todo determinista con la semilla):
    ///   1) PIEL: se repinta la franja de arriba del terreno (la "hierba"):
    ///      mantel de cuadros, nieve, arena con ondas, alfombra roja...
    ///   2) ENTERRADO: cosas dentro de la tierra (pepitas de chocolate, ruedas,
    ///      peces congelados, fósiles, ataúdes, engranajes, sobres...).
    ///   3) SUPERFICIE: decoración sin física sobre el suelo y colgando de los
    ///      techos (cubiertos, latas, pingüinos, cactus, lápidas, charcos de
    ///      aceite, micrófonos...).
    /// </summary>
    public static partial class TerrainDecorator
    {
        // ==============================================================
        //  1) PIEL
        // ==============================================================
        private static void Skin050(Color32[] px, int w, int h, System.Random rng, Settings s)
        {
            int band = Mathf.Max(4, s.grassBandPx + 2);
            for (int x = 0; x < w; x++)
            {
                // Cada "techo" de tierra que da al aire recibe la piel (también en islas)
                for (int y = h - 2; y >= 1; y--)
                {
                    if (!Solid(px, w, x, y) || Solid(px, w, x, y + 1)) continue;
                    for (int d = 0; d < band; d++)
                    {
                        int yy = y - d;
                        if (yy < 0 || !Solid(px, w, x, yy)) break;
                        var c = SkinColor(s.biome, x, yy, d, band, s);
                        c.a = px[yy * w + x].a;
                        px[yy * w + x] = c;
                    }
                }
            }
        }

        private static Color32 SkinColor(BiomeType b, int x, int y, int d, int band, Settings s)
        {
            switch (b)
            {
                case BiomeType.Kitchen:
                {
                    // Mantel de cuadros rojos y blancos con el borde de puntilla
                    if (d == 0) return s.grassOutline;
                    bool red = ((x / 6) + (y / 6)) % 2 == 0;
                    Color32 c = red ? new Color32(196, 46, 46, 255) : new Color32(242, 236, 224, 255);
                    return d == band - 1 ? Darken(c, 0.25f) : c;
                }
                case BiomeType.Arctic:
                    return d == 0 ? new Color32(255, 255, 255, 255) : ((x * 7 + y * 3) % 11 == 0 ? new Color32(206, 224, 244, 255) : new Color32(238, 246, 255, 255));
                case BiomeType.Desert:
                    return d == 0 ? s.grassOutline : (((x + y * 3) % 9) == 0 ? new Color32(214, 180, 116, 255) : s.grass);   // ondas de arena
                case BiomeType.Hemicycle:
                    // Alfombra roja con ribete dorado arriba y abajo
                    if (d == 0 || d == band - 1) return s.grassOutline;
                    return (x % 10 == 0) ? Darken(s.grass, 0.18f) : s.grass;
                case BiomeType.Factory:
                    // Chapa oxidada con remaches
                    if (d == 0) return s.grassOutline;
                    if (x % 12 == 6 && d == band / 2) return new Color32(210, 200, 180, 255);
                    return ((x * 13 + y * 7) % 5 == 0) ? Darken(s.grass, 0.2f) : s.grass;
                case BiomeType.Graveyard:
                    return d == 0 ? s.grassOutline : ((x * 5 + y) % 7 == 0 ? new Color32(70, 60, 44, 255) : s.grass);
                case BiomeType.Dump:
                    // Basura revuelta: trocitos de colores en el barro
                    if (d == 0) return s.grassOutline;
                    int k = (x * 31 + y * 17) % 23;
                    if (k == 0) return new Color32(170, 60, 50, 255);
                    if (k == 1) return new Color32(60, 110, 160, 255);
                    if (k == 2) return new Color32(200, 190, 170, 255);
                    return s.grass;
            }
            return s.grass;
        }

        // ==============================================================
        //  2) ENTERRADO
        // ==============================================================
        private static void PaintBuried050(Color32[] px, int w, int h, int[] heightLine, System.Random rng, Settings s, float d)
        {
            float area = w * (float)h;
            int many = Mathf.RoundToInt(area / 9000f * d);
            int some = Mathf.RoundToInt(area / 60000f * d);
            int few = Mathf.Max(1, Mathf.RoundToInt(area / 160000f * d));
            switch (s.biome)
            {
                case BiomeType.Kitchen:
                    for (int i = 0; i < many; i++) if (Spot(px, w, h, heightLine, rng, s, 10, out int x, out int y)) Blob(px, w, h, x, y, 1 + rng.Next(2), new Color32(86, 50, 28, 255));   // pepitas de chocolate
                    for (int i = 0; i < some; i++) if (Spot(px, w, h, heightLine, rng, s, 14, out int x, out int y)) { Blob(px, w, h, x, y, 3, new Color32(170, 30, 40, 255)); Buried(px, w, h, x - 1, y + 2, new Color32(230, 120, 120, 255)); }   // cerezas
                    for (int i = 0; i < few; i++) if (Spot(px, w, h, heightLine, rng, s, 20, out int x, out int y)) Cheese(px, w, h, x, y, rng);
                    break;
                case BiomeType.Dump:
                    for (int i = 0; i < some; i++) if (Spot(px, w, h, heightLine, rng, s, 12, out int x, out int y)) TireBuried(px, w, h, x, y);
                    for (int i = 0; i < some; i++) if (Spot(px, w, h, heightLine, rng, s, 12, out int x, out int y)) { var c = Junk(rng); for (int k = 0; k < 8; k++) Buried(px, w, h, x + k, y + (k * 3) % 4, c); }
                    for (int i = 0; i < few * 2; i++) if (Spot(px, w, h, heightLine, rng, s, 15, out int x, out int y)) Pipe(px, w, h, x, y, 20 + rng.Next(40), rng);
                    break;
                case BiomeType.Arctic:
                    for (int i = 0; i < some; i++) if (Spot(px, w, h, heightLine, rng, s, 14, out int x, out int y)) FrozenFish(px, w, h, x, y, rng);
                    for (int i = 0; i < many; i++) if (Spot(px, w, h, heightLine, rng, s, 8, out int x, out int y)) Buried(px, w, h, x, y, new Color32(214, 232, 248, 255));   // cristales de hielo
                    break;
                case BiomeType.Desert:
                    // Estratos de arenisca
                    for (int x = 0; x < w; x++)
                        for (int y = 0; y < h; y++)
                            if (Solid(px, w, x, y) && ((y + (int)(Mathf.Sin(x * 0.02f) * 6f)) % 23) < 3) Buried(px, w, h, x, y, Darken(s.dirtDark, -0.05f));
                    for (int i = 0; i < some; i++) if (Spot(px, w, h, heightLine, rng, s, 16, out int x, out int y)) Ammonite(px, w, h, x, y);
                    for (int i = 0; i < some; i++) if (Spot(px, w, h, heightLine, rng, s, 16, out int x, out int y)) Bone(px, w, h, x, y, rng);
                    break;
                case BiomeType.Graveyard:
                    for (int i = 0; i < few * 3; i++) if (Spot(px, w, h, heightLine, rng, s, 18, out int x, out int y)) Coffin(px, w, h, x, y, rng);
                    for (int i = 0; i < some * 2; i++) if (Spot(px, w, h, heightLine, rng, s, 12, out int x, out int y)) Bone(px, w, h, x, y, rng);
                    for (int i = 0; i < some; i++) if (Spot(px, w, h, heightLine, rng, s, 6, out int x, out int y)) { for (int k = 0; k < 6; k++) Buried(px, w, h, x + k, y + (k % 2), new Color32(196, 120, 130, 255)); }   // gusanos
                    break;
                case BiomeType.Factory:
                    for (int i = 0; i < some; i++) if (Spot(px, w, h, heightLine, rng, s, 14, out int x, out int y)) GearBuried(px, w, h, x, y, 4 + rng.Next(4));
                    for (int i = 0; i < few * 3; i++) if (Spot(px, w, h, heightLine, rng, s, 15, out int x, out int y)) Pipe(px, w, h, x, y, 40 + rng.Next(100), rng);
                    for (int i = 0; i < few * 2; i++) if (Spot(px, w, h, heightLine, rng, s, 10, out int x, out int y)) Bricks(px, w, h, x, y, 28 + rng.Next(40), 14 + rng.Next(18), rng);
                    break;
                case BiomeType.Hemicycle:
                    // Vetas del mármol
                    for (int i = 0; i < some * 3; i++)
                        if (Spot(px, w, h, heightLine, rng, s, 6, out int x, out int y))
                        {
                            int len = 20 + rng.Next(40); float a = (float)rng.NextDouble() * 3f;
                            for (int k = 0; k < len; k++) Buried(px, w, h, x + k, y + Mathf.RoundToInt(Mathf.Sin(a + k * 0.15f) * 4f), new Color32(150, 142, 134, 255));
                        }
                    for (int i = 0; i < some; i++) if (Spot(px, w, h, heightLine, rng, s, 14, out int x, out int y)) Envelope(px, w, h, x, y);
                    for (int i = 0; i < many / 3; i++) if (Spot(px, w, h, heightLine, rng, s, 10, out int x, out int y)) Blob(px, w, h, x, y, 1, new Color32(232, 196, 70, 255));   // monedas
                    break;
            }
        }

        private static bool Spot(Color32[] px, int w, int h, int[] heightLine, System.Random rng, Settings s, int minDepth, out int x, out int y) =>
            RandomBuriedSpot(px, w, h, heightLine, rng, s.grassBandPx + minDepth, out x, out y);

        private static Color32 Junk(System.Random r) => r.Next(4) switch
        {
            0 => new Color32(170, 60, 50, 255), 1 => new Color32(60, 110, 160, 255), 2 => new Color32(70, 140, 70, 255), _ => new Color32(200, 190, 170, 255),
        };

        private static void TireBuried(Color32[] px, int w, int h, int x, int y)
        {
            for (int dy = -6; dy <= 6; dy++)
                for (int dx = -6; dx <= 6; dx++)
                {
                    int r2 = dx * dx + dy * dy;
                    if (r2 <= 36 && r2 >= 9) Buried(px, w, h, x + dx, y + dy, r2 > 25 ? new Color32(30, 30, 32, 255) : new Color32(52, 52, 56, 255));
                }
        }

        private static void FrozenFish(Color32[] px, int w, int h, int x, int y, System.Random r)
        {
            var body = new Color32(120, 150, 176, 255); var belly = new Color32(176, 196, 212, 255);
            for (int dx = -5; dx <= 5; dx++)
                for (int dy = -2; dy <= 2; dy++)
                    if (dx * dx / 25f + dy * dy / 5f <= 1f) Buried(px, w, h, x + dx, y + dy, dy < 0 ? belly : body);
            for (int k = 0; k < 3; k++) { Buried(px, w, h, x - 6 - k, y + k, body); Buried(px, w, h, x - 6 - k, y - k, body); }   // cola
            Buried(px, w, h, x + 3, y + 1, new Color32(20, 20, 30, 255));   // ojo
        }

        private static void Ammonite(Color32[] px, int w, int h, int x, int y)
        {
            var c = new Color32(176, 150, 112, 255);
            for (float t = 0f; t < 12f; t += 0.15f)
            {
                float r = 0.5f + t * 0.45f;
                Buried(px, w, h, x + Mathf.RoundToInt(Mathf.Cos(t) * r), y + Mathf.RoundToInt(Mathf.Sin(t) * r), c);
            }
        }

        private static void Coffin(Color32[] px, int w, int h, int x, int y, System.Random r)
        {
            var wood = new Color32(96, 62, 36, 255); var woodD = new Color32(62, 38, 22, 255);
            for (int dx = 0; dx < 24; dx++)
            {
                int half = dx < 6 ? 3 + dx / 2 : 6 - (dx - 6) / 6;
                for (int dy = -half; dy <= half; dy++)
                    Buried(px, w, h, x + dx, y + dy, Mathf.Abs(dy) == half || dx == 0 || dx == 23 ? woodD : wood);
            }
            Buried(px, w, h, x + 11, y, new Color32(200, 180, 120, 255)); Buried(px, w, h, x + 12, y, new Color32(200, 180, 120, 255));   // asa
        }

        private static void GearBuried(Color32[] px, int w, int h, int x, int y, int r)
        {
            var c = new Color32(120, 122, 128, 255); var d = new Color32(80, 82, 88, 255);
            for (int dy = -r - 2; dy <= r + 2; dy++)
                for (int dx = -r - 2; dx <= r + 2; dx++)
                {
                    float rr = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    bool tooth = rr <= r + 2 && Mathf.Sin(ang * 8f) > 0.4f;
                    if ((rr <= r || tooth) && rr > r * 0.35f) Buried(px, w, h, x + dx, y + dy, rr > r - 1 ? d : c);
                }
        }

        private static void Envelope(Color32[] px, int w, int h, int x, int y)
        {
            var paper = new Color32(238, 232, 216, 255); var line = new Color32(180, 170, 150, 255);
            for (int dx = 0; dx < 12; dx++)
                for (int dy = 0; dy < 8; dy++)
                    Buried(px, w, h, x + dx, y + dy, (dy == 7 - dx / 2 || dy == 7 - (11 - dx) / 2) ? line : paper);
            Buried(px, w, h, x + 6, y + 3, new Color32(170, 30, 40, 255));   // lacre
        }

        // ==============================================================
        //  3) SUPERFICIE
        // ==============================================================
        private static void PaintSurfaces050(Color32[] px, int w, int h, System.Random rng, Settings s, float d)
        {
            var floors = new List<Vector2Int>(w * 2);
            var ceilings = new List<Vector2Int>(w);
            for (int x = 1; x < w - 1; x++)
                for (int y = h - 3; y >= 2; y--)
                {
                    bool here = Solid(px, w, x, y);
                    if (here && !Solid(px, w, x, y + 1)) floors.Add(new Vector2Int(x, y));
                    else if (here && !Solid(px, w, x, y - 1) && !Solid(px, w, x, y - 2)) ceilings.Add(new Vector2Int(x, y));
                }

            foreach (var f in floors)
            {
                int x = f.x, y = f.y;
                bool flat = (Solid(px, w, x - 1, y) || Solid(px, w, x - 1, y - 1)) && (Solid(px, w, x + 1, y) || Solid(px, w, x + 1, y - 1)) &&
                            !Solid(px, w, x - 1, y + 2) && !Solid(px, w, x + 1, y + 2);
                if (!flat) continue;
                double r = rng.NextDouble();
                switch (s.biome)
                {
                    case BiomeType.Kitchen:
                        if (r < 0.006 * d) Fork(px, w, h, x, y, rng);
                        else if (r < 0.012 * d) Olive(px, w, h, x, y);
                        else if (r < 0.02 * d) SugarCube(px, w, h, x, y);
                        else if (r < 0.03 * d) Blob2(px, w, h, x, y + 1, 2, new Color32(90, 170, 60, 255));               // guisante
                        else if (r < 0.04 * d) Spill(px, w, h, x, y, rng, new Color32(190, 40, 30, 255));                  // tomate
                        else if (r < 0.2 * d) Decor(px, w, h, x, y + 1, new Color32(226, 190, 130, 255));                   // migas
                        break;
                    case BiomeType.Dump:
                        if (r < 0.006 * d) Tire(px, w, h, x, y);
                        else if (r < 0.016 * d) Can(px, w, h, x, y, rng);
                        else if (r < 0.024 * d) Bottle(px, w, h, x, y, rng);
                        else if (r < 0.03 * d) BananaPeel(px, w, h, x, y);
                        else if (r < 0.036 * d) FishBone(px, w, h, x, y);
                        else if (r < 0.06 * d) Puddle(px, w, h, x, y, rng);
                        break;
                    case BiomeType.Arctic:
                        if (r < 0.004 * d) Penguin(px, w, h, x, y);
                        else if (r < 0.02 * d) Blob2(px, w, h, x, y + 2, 2 + rng.Next(2), new Color32(250, 252, 255, 255));   // montoncitos de nieve
                        else if (r < 0.026 * d) FishBone(px, w, h, x, y);
                        break;
                    case BiomeType.Desert:
                        if (r < 0.005 * d) Cactus(px, w, h, x, y, rng);
                        else if (r < 0.009 * d) CowSkull(px, w, h, x, y);
                        else if (r < 0.014 * d) Tumbleweed(px, w, h, x, y, rng);
                        else if (r < 0.03 * d) Pebble(px, w, h, x, y, rng, new Color32(176, 140, 96, 255));
                        break;
                    case BiomeType.Graveyard:
                        if (r < 0.006 * d) Tombstone(px, w, h, x, y, rng);
                        else if (r < 0.011 * d) WoodCross(px, w, h, x, y);
                        else if (r < 0.017 * d) Candle(px, w, h, x, y);
                        else if (r < 0.021 * d) Rose(px, w, h, x, y);
                        else if (r < 0.025 * d) SkullDecor(px, w, h, x, y);
                        else if (r < 0.4 * d) GrassBlade(px, w, h, x, y, rng, s);
                        break;
                    case BiomeType.Factory:
                        if (r < 0.006 * d) GearDecor(px, w, h, x, y);
                        else if (r < 0.012 * d) WarningSign(px, w, h, x, y);
                        else if (r < 0.03 * d) Spill(px, w, h, x, y, rng, new Color32(30, 30, 36, 255));   // aceite
                        else if (r < 0.04 * d) Decor(px, w, h, x, y + 1, new Color32(150, 150, 156, 255));  // tornillos
                        break;
                    case BiomeType.Hemicycle:
                        if (r < 0.005 * d) Microphone(px, w, h, x, y);
                        else if (r < 0.009 * d) BallotBox(px, w, h, x, y);
                        else if (r < 0.014 * d) WaterGlass(px, w, h, x, y);
                        else if (r < 0.03 * d) Paper(px, w, h, x, y, rng);
                        break;
                }
            }

            foreach (var c in ceilings)
            {
                double r = rng.NextDouble();
                switch (s.biome)
                {
                    case BiomeType.Kitchen: if (r < 0.05 * d) Hanging(px, w, h, c.x, c.y, rng, new Color32(214, 150, 40, 255), 2, 8); break;    // miel
                    case BiomeType.Dump: if (r < 0.06 * d) Hanging(px, w, h, c.x, c.y, rng, new Color32(120, 170, 60, 255), 2, 7); break;       // mejunje
                    case BiomeType.Arctic: if (r < 0.12 * d) Icicle(px, w, h, c.x, c.y, rng); break;
                    case BiomeType.Desert: if (r < 0.04 * d) Hanging(px, w, h, c.x, c.y, rng, new Color32(150, 110, 70, 255), 3, 9); break;     // raíces secas
                    case BiomeType.Graveyard: if (r < 0.03 * d) Cobweb(px, w, h, c.x, c.y); else if (r < 0.08 * d) Hanging(px, w, h, c.x, c.y, rng, new Color32(80, 60, 44, 255), 3, 10); break;
                    case BiomeType.Factory: if (r < 0.04 * d) Hanging(px, w, h, c.x, c.y, rng, new Color32(30, 30, 36, 255), 2, 6); break;     // goteras de aceite
                    case BiomeType.Hemicycle: if (r < 0.03 * d) Tassel(px, w, h, c.x, c.y); break;
                }
            }
        }

        // ---------- piezas de decoración (sin física) ----------
        private static void Blob2(Color32[] px, int w, int h, int x, int y, int r, Color32 c)
        {
            for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) if (dx * dx + dy * dy <= r * r) Decor(px, w, h, x + dx, y + dy, c);
        }
        private static void Spill(Color32[] px, int w, int h, int x, int y, System.Random r, Color32 c)
        {
            int len = 3 + r.Next(6);
            for (int k = -len; k <= len; k++) if (Solid(px, w, x + k, y)) Decor(px, w, h, x + k, y + 1, c);
        }
        private static void Fork(Color32[] px, int w, int h, int x, int y, System.Random r)
        {
            var m = new Color32(190, 194, 204, 255); var md = new Color32(130, 134, 146, 255);
            for (int k = 1; k <= 10; k++) Decor(px, w, h, x, y + k, k > 7 ? md : m);
            for (int t = -1; t <= 1; t += 2) for (int k = 11; k <= 14; k++) Decor(px, w, h, x + t, y + k, m);
            Decor(px, w, h, x, y + 11, m); Decor(px, w, h, x - 1, y + 10, m); Decor(px, w, h, x + 1, y + 10, m);
        }
        private static void Olive(Color32[] px, int w, int h, int x, int y) { Blob2(px, w, h, x, y + 2, 2, new Color32(60, 80, 30, 255)); Decor(px, w, h, x, y + 2, new Color32(200, 60, 40, 255)); }
        private static void SugarCube(Color32[] px, int w, int h, int x, int y) { for (int dx = 0; dx < 3; dx++) for (int dy = 1; dy <= 3; dy++) Decor(px, w, h, x + dx, y + dy, dy == 3 ? new Color32(255, 255, 255, 255) : new Color32(230, 230, 236, 255)); }
        private static void Tire(Color32[] px, int w, int h, int x, int y)
        {
            for (int dy = -4; dy <= 4; dy++) for (int dx = -4; dx <= 4; dx++) { int r2 = dx * dx + dy * dy; if (r2 <= 16 && r2 >= 4) Decor(px, w, h, x + dx, y + 5 + dy, r2 > 10 ? new Color32(28, 28, 30, 255) : new Color32(60, 60, 64, 255)); }
        }
        private static void BananaPeel(Color32[] px, int w, int h, int x, int y)
        {
            var c = new Color32(230, 200, 60, 255);
            Decor(px, w, h, x, y + 1, c); Decor(px, w, h, x - 1, y + 1, c); Decor(px, w, h, x + 1, y + 1, c);
            Decor(px, w, h, x - 2, y + 2, c); Decor(px, w, h, x + 2, y + 2, c); Decor(px, w, h, x, y + 2, new Color32(120, 90, 30, 255));
        }
        private static void FishBone(Color32[] px, int w, int h, int x, int y)
        {
            var c = new Color32(226, 222, 206, 255);
            for (int k = -3; k <= 3; k++) Decor(px, w, h, x + k, y + 2, c);
            for (int k = -2; k <= 2; k += 2) { Decor(px, w, h, x + k, y + 1, c); Decor(px, w, h, x + k, y + 3, c); }
            Decor(px, w, h, x + 4, y + 1, c); Decor(px, w, h, x + 4, y + 3, c);   // cola
            Blob2(px, w, h, x - 4, y + 2, 1, c);                                    // cabeza
        }
        private static void Penguin(Color32[] px, int w, int h, int x, int y)
        {
            var blk = new Color32(30, 30, 40, 255); var wht = new Color32(240, 240, 240, 255); var org = new Color32(240, 150, 40, 255);
            for (int dy = 1; dy <= 7; dy++) for (int dx = -2; dx <= 2; dx++) Decor(px, w, h, x + dx, y + dy, (Mathf.Abs(dx) <= 1 && dy >= 2 && dy <= 5) ? wht : blk);
            Decor(px, w, h, x + 3, y + 6, org); Decor(px, w, h, x - 1, y + 1, org); Decor(px, w, h, x + 1, y + 1, org);
            Decor(px, w, h, x + 1, y + 7, wht);
        }
        private static void Cactus(Color32[] px, int w, int h, int x, int y, System.Random r)
        {
            var g = new Color32(60, 130, 60, 255); var gd = new Color32(40, 96, 44, 255);
            int hh = 9 + r.Next(6);
            for (int k = 1; k <= hh; k++) { Decor(px, w, h, x, y + k, g); Decor(px, w, h, x + 1, y + k, gd); }
            int ay = 4 + r.Next(3);
            for (int k = 1; k <= 3; k++) Decor(px, w, h, x - k, y + ay, g);
            for (int k = 0; k <= 3; k++) Decor(px, w, h, x - 3, y + ay + k, g);
            for (int k = 1; k <= 3; k++) Decor(px, w, h, x + 1 + k, y + ay + 2, gd);
            for (int k = 0; k <= 2; k++) Decor(px, w, h, x + 4, y + ay + 2 + k, gd);
            Decor(px, w, h, x, y + hh + 1, new Color32(240, 120, 160, 255));   // florecita
        }
        private static void CowSkull(Color32[] px, int w, int h, int x, int y)
        {
            var b = new Color32(236, 230, 210, 255); var d = new Color32(60, 50, 40, 255);
            for (int dx = -2; dx <= 2; dx++) for (int dy = 1; dy <= 4; dy++) Decor(px, w, h, x + dx, y + dy, b);
            Decor(px, w, h, x - 1, y + 3, d); Decor(px, w, h, x + 1, y + 3, d);
            for (int k = 0; k < 3; k++) { Decor(px, w, h, x - 3 - k, y + 4 + k / 2, b); Decor(px, w, h, x + 3 + k, y + 4 + k / 2, b); }   // cuernos
        }
        private static void Tumbleweed(Color32[] px, int w, int h, int x, int y, System.Random r)
        {
            var c = new Color32(150, 112, 64, 255);
            for (float t = 0f; t < 6.28f; t += 0.35f)
            {
                float rr = 2.5f + (float)r.NextDouble() * 1.5f;
                Decor(px, w, h, x + Mathf.RoundToInt(Mathf.Cos(t) * rr), y + 4 + Mathf.RoundToInt(Mathf.Sin(t) * rr), c);
            }
        }
        private static void Tombstone(Color32[] px, int w, int h, int x, int y, System.Random r)
        {
            var s1 = new Color32(140, 140, 148, 255); var s2 = new Color32(100, 100, 108, 255); var s3 = new Color32(172, 172, 180, 255);
            int hh = 7 + r.Next(3);
            for (int dy = 1; dy <= hh; dy++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    if (dy == hh && Mathf.Abs(dx) == 3) continue;
                    Decor(px, w, h, x + dx, y + dy, dx == -3 ? s3 : dx == 3 ? s2 : s1);
                }
            Decor(px, w, h, x - 1, y + hh - 3, s2); Decor(px, w, h, x, y + hh - 3, s2); Decor(px, w, h, x + 1, y + hh - 3, s2);   // "R.I.P."
            Decor(px, w, h, x, y + hh - 2, s2);
        }
        private static void WoodCross(Color32[] px, int w, int h, int x, int y)
        {
            var c = new Color32(110, 76, 44, 255);
            for (int k = 1; k <= 10; k++) Decor(px, w, h, x, y + k, c);
            for (int k = -3; k <= 3; k++) Decor(px, w, h, x + k, y + 7, c);
        }
        private static void Candle(Color32[] px, int w, int h, int x, int y)
        {
            for (int k = 1; k <= 4; k++) Decor(px, w, h, x, y + k, new Color32(236, 230, 210, 255));
            Decor(px, w, h, x, y + 5, new Color32(255, 220, 90, 255)); Decor(px, w, h, x, y + 6, new Color32(255, 150, 40, 255));
        }
        private static void Rose(Color32[] px, int w, int h, int x, int y)
        {
            for (int k = 1; k <= 4; k++) Decor(px, w, h, x, y + k, new Color32(50, 100, 50, 255));
            Blob2(px, w, h, x, y + 6, 1, new Color32(190, 20, 40, 255));
        }
        private static void SkullDecor(Color32[] px, int w, int h, int x, int y)
        {
            var b = new Color32(236, 230, 210, 255); var d = new Color32(40, 34, 30, 255);
            Blob2(px, w, h, x, y + 3, 2, b);
            Decor(px, w, h, x - 1, y + 3, d); Decor(px, w, h, x + 1, y + 3, d);
            Decor(px, w, h, x - 1, y + 1, b); Decor(px, w, h, x + 1, y + 1, b);
        }
        private static void GearDecor(Color32[] px, int w, int h, int x, int y)
        {
            var c = new Color32(130, 132, 140, 255);
            for (int dy = -3; dy <= 3; dy++) for (int dx = -3; dx <= 3; dx++) { int r2 = dx * dx + dy * dy; if (r2 <= 9 && r2 >= 2 && (r2 <= 6 || (dx + dy) % 2 == 0)) Decor(px, w, h, x + dx, y + 4 + dy, c); }
        }
        private static void WarningSign(Color32[] px, int w, int h, int x, int y)
        {
            for (int k = 1; k <= 4; k++) Decor(px, w, h, x, y + k, new Color32(120, 120, 126, 255));
            for (int dy = 0; dy < 5; dy++) for (int dx = -dy / 2 - 1; dx <= dy / 2 + 1; dx++) Decor(px, w, h, x + dx, y + 9 - dy, ((dx + dy) % 2 == 0) ? new Color32(240, 200, 40, 255) : new Color32(30, 30, 30, 255));
        }
        private static void Microphone(Color32[] px, int w, int h, int x, int y)
        {
            for (int k = 1; k <= 7; k++) Decor(px, w, h, x, y + k, new Color32(150, 150, 156, 255));
            Decor(px, w, h, x - 1, y + 1, new Color32(110, 110, 116, 255)); Decor(px, w, h, x + 1, y + 1, new Color32(110, 110, 116, 255));
            Blob2(px, w, h, x + 1, y + 9, 1, new Color32(40, 40, 44, 255));
        }
        private static void BallotBox(Color32[] px, int w, int h, int x, int y)
        {
            for (int dx = -3; dx <= 3; dx++) for (int dy = 1; dy <= 6; dy++) Decor(px, w, h, x + dx, y + dy, new Color32(230, 236, 240, 200));
            for (int dx = -1; dx <= 1; dx++) Decor(px, w, h, x + dx, y + 6, new Color32(40, 40, 50, 255));   // ranura
            Decor(px, w, h, x, y + 7, new Color32(240, 236, 220, 255)); Decor(px, w, h, x, y + 8, new Color32(240, 236, 220, 255));   // papeleta entrando
        }
        private static void WaterGlass(Color32[] px, int w, int h, int x, int y)
        {
            for (int dy = 1; dy <= 4; dy++) { Decor(px, w, h, x - 1, y + dy, new Color32(200, 220, 236, 255)); Decor(px, w, h, x + 1, y + dy, new Color32(200, 220, 236, 255)); }
            Decor(px, w, h, x, y + 1, new Color32(120, 170, 220, 255)); Decor(px, w, h, x, y + 2, new Color32(120, 170, 220, 255));
        }
        private static void Paper(Color32[] px, int w, int h, int x, int y, System.Random r)
        {
            for (int dx = 0; dx < 4; dx++) Decor(px, w, h, x + dx, y + 1, new Color32(244, 240, 228, 255));
            Decor(px, w, h, x + 1, y + 2, new Color32(244, 240, 228, 255));
        }
        private static void Icicle(Color32[] px, int w, int h, int x, int y, System.Random r)
        {
            int len = 3 + r.Next(9);
            for (int k = 1; k <= len; k++)
            {
                var c = k < len / 2 ? new Color32(214, 236, 252, 255) : new Color32(180, 214, 244, 255);
                Decor(px, w, h, x, y - k, c);
                if (k < len / 3) Decor(px, w, h, x + 1, y - k, c);
            }
        }
        private static void Cobweb(Color32[] px, int w, int h, int x, int y)
        {
            var c = new Color32(210, 210, 216, 160);
            for (int k = 1; k <= 7; k++) { Decor(px, w, h, x + k, y - k, c); Decor(px, w, h, x, y - k, c); Decor(px, w, h, x + k, y - 1, c); }
            for (int k = 2; k <= 6; k += 2) { Decor(px, w, h, x + k, y - k + 2, c); Decor(px, w, h, x + k - 2, y - k, c); }
        }
        private static void Tassel(Color32[] px, int w, int h, int x, int y)
        {
            var g = new Color32(222, 182, 72, 255);
            for (int k = 1; k <= 5; k++) Decor(px, w, h, x, y - k, g);
            for (int dx = -1; dx <= 1; dx++) for (int k = 6; k <= 9; k++) Decor(px, w, h, x + dx, y - k, g);
        }
    }
}
