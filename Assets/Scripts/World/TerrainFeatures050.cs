using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.50 — COSAS QUE SE AÑADEN AL TERRENO DESPUÉS DE GENERARLO (justo antes
    ///  de volcarlo a la textura). Son IGUALES en todos los PCs porque solo
    ///  dependen de la semilla, del clima, de la forma y del tamaño del mapa,
    ///  que llegan por red antes de generar.
    ///
    ///  Los materiales se marcan con el ALFA del píxel (ver
    ///  <see cref="DestructibleTerrain.IceAlpha"/> y compañía):
    ///   · ROCA DURA y METAL: rocas y planchas remachadas que no se rompen.
    ///   · BARRO: manchas en la superficie; se anda despacio y se salta poco.
    ///   · ARENAS MOVEDIZAS: hoyos de arena que no son suelo: te hundes.
    ///   · LAVA: charcas que queman (líquida, tampoco es suelo).
    ///   · GÉISERES: bocas en el suelo que escupen agua cada pocos turnos
    ///     (la erupción la decide el servidor; aquí solo se apuntan).
    ///   · HELADA: el mar se congela (hielo de verdad que se rompe).
    /// </summary>
    public static class TerrainFeatures050
    {
        /// <summary>Bocas de géiser de este mapa (mundo), las mismas en todos los PCs.</summary>
        public static readonly List<Vector2> GeyserVents = new();
        /// <summary>Unos cuantos puntos de la superficie de la lava (mundo), para las chispas y el resplandor. Los pone LavaPools.</summary>
        public static readonly List<Vector2> LavaGlow = new();
        /// <summary>SOLO PRUEBAS: pon todos los elementos sí o sí.</summary>
        public static bool TestForceAll;

        /// <summary>Lo llama <see cref="TerrainGenerator"/> antes de <c>ApplyPixels</c>.</summary>
        public static void Apply(Color32[] px, int w, int h, int seed, DestructibleTerrain terrain)
        {
            GeyserVents.Clear();
            LavaGlow.Clear();
            if (px == null || terrain == null) return;
            var rng = new System.Random(seed ^ 0x0505);
            int[] top = SurfaceTops(px, w, h);
            var shape = TerrainGenerator.MatchShape;
            Vector2 origin = terrain.transform.position;
            float ppu = terrain.PixelsPerUnit;

            bool all = TestForceAll;
            PaintStructures(px, w, h, shape, rng);   // madera del barco, hormigón, sillares, tuberías
            HardRocks(px, w, h, top, rng);
            if (all || rng.NextDouble() < 0.55) Mud(px, w, h, top, rng);
            if (all || shape == MapShape.Volcan || rng.NextDouble() < 0.3) Lava(px, w, h, top, rng, origin, ppu, shape == MapShape.Volcan ? 3 : 1);
            if (all || rng.NextDouble() < 0.35) Quicksand(px, w, h, top, rng);
            if (all || rng.NextDouble() < 0.4) Geysers(px, w, h, top, rng, origin, ppu);
            if (Ratms.Networking.WeatherFx.Current == Ratms.Networking.Weather.Helada) FreezeSea(px, w, h, seed, terrain);
        }

        /// <summary>¿Hay lava o arenas movedizas pegadas a este píxel? (para no aparecer ahí)</summary>
        public static bool HazardNear(Color32[] px, int w, int h, int x, int y)
        {
            for (int dy = -3; dy <= 12; dy += 3)
                for (int dx = -6; dx <= 6; dx += 3)
                {
                    int xx = x + dx, yy = y + dy;
                    if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                    byte a = px[yy * w + xx].a;
                    if (a == DestructibleTerrain.LavaAlpha || a == DestructibleTerrain.QuicksandAlpha) return true;
                }
            return false;
        }

        // ------------------------------------------------------------
        private static int[] SurfaceTops(Color32[] px, int w, int h)
        {
            var top = new int[w];
            for (int x = 0; x < w; x++)
            {
                top[x] = -1;
                for (int y = h - 1; y >= 0; y--)
                    if (DestructibleTerrain.IsSolidPixel(px[y * w + x])) { top[x] = y; break; }
            }
            return top;
        }

        /// <summary>Un tramo de superficie más o menos llano de <paramref name="len"/> px (o -1).</summary>
        private static int FlatSpot(int[] top, int w, int len, System.Random rng, int maxBump = 6)
        {
            // 0.90: más intentos (las piezas del escenario dejan menos tramos llanos) y, en el último tercio, algo menos exigente
            for (int tries = 0; tries < 180; tries++)
            {
                if (tries == 120) maxBump += 4;
                int x0 = rng.Next(len + 8, w - len - 8);
                if (top[x0] < 20 || TerrainGenerator.Reserved(x0, x0 + len)) continue;   // 0.99.25: ni lava ni géiseres en la colina o los castillos
                int lo = top[x0], hi = top[x0];
                bool ok = true;
                for (int x = x0; x < x0 + len; x++)
                {
                    if (top[x] < 20) { ok = false; break; }
                    lo = Mathf.Min(lo, top[x]); hi = Mathf.Max(hi, top[x]);
                    if (hi - lo > maxBump) { ok = false; break; }
                }
                if (ok) return x0;
            }
            return -1;
        }

        private static void Set(Color32[] px, int i, Color32 c, byte alpha) { c.a = alpha; px[i] = c; }

        // ---- Materiales de las formas 0.50 ----
        /// <summary>
        ///  Las formas nuevas son "construcciones": se repintan con su material
        ///  (solo color: siguen siendo tierra normal que se rompe).
        /// </summary>
        private static void PaintStructures(Color32[] px, int w, int h, MapShape shape, System.Random rng)
        {
            switch (shape)
            {
                case MapShape.Barco:
                {
                    var plank = new Color32(132, 84, 46, 255); var plankL = new Color32(160, 108, 62, 255);
                    var seam = new Color32(70, 42, 24, 255); var nail = new Color32(190, 180, 150, 255);
                    var deck = new Color32(184, 140, 86, 255);
                    for (int x = 0; x < w; x++)
                    {
                        bool topFound = false;
                        for (int y = h - 1; y >= 0; y--)
                        {
                            int i = y * w + x;
                            if (!DestructibleTerrain.IsSolidPixel(px[i])) { topFound = false; continue; }
                            bool surface = !topFound; topFound = true;
                            Color32 c = (y % 8 == 0) ? seam : ((x + (y / 8) * 13) % 37 == 0 ? seam : ((y / 8) % 2 == 0 ? plank : plankL));
                            if ((x % 37 == 3) && (y % 8 == 4)) c = nail;
                            if (surface || (i + w < px.Length && !DestructibleTerrain.IsSolidPixel(px[i + w]) && y > h * 0.3f)) c = deck;
                            c.a = px[i].a; px[i] = c;
                        }
                    }
                    break;
                }
                case MapShape.Rascacielos:
                {
                    int street = (int)(h * 0.16f);
                    var conc = new Color32(126, 128, 136, 255); var concD = new Color32(96, 98, 106, 255);
                    var glass = new Color32(48, 70, 104, 255); var lit = new Color32(250, 214, 120, 255);
                    for (int y = street; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            int i = y * w + x;
                            if (!DestructibleTerrain.IsSolidPixel(px[i])) continue;
                            int wx = x % 22, wy = y % 32;
                            Color32 c = (wy < 3) ? concD : conc;
                            if (wx >= 7 && wx <= 15 && wy >= 10 && wy <= 22)
                            {
                                int id = (x / 22) * 131 + (y / 32) * 71;
                                c = ((id * 2654435761u) >> 28) % 3 == 0 ? lit : glass;   // unas ventanas encendidas, otras no
                            }
                            c.a = px[i].a; px[i] = c;
                        }
                    break;
                }
                case MapShape.Piramide:
                {
                    var sand = new Color32(214, 178, 116, 255); var sandL = new Color32(232, 200, 140, 255); var mortar = new Color32(160, 124, 76, 255);
                    int baseY = (int)(h * 0.18f);
                    for (int y = baseY; y < h; y++)
                        for (int x = (int)(w * 0.2f); x < (int)(w * 0.8f); x++)
                        {
                            int i = y * w + x;
                            if (!DestructibleTerrain.IsSolidPixel(px[i])) continue;
                            int row = y / 12, off = (row % 2) * 12;
                            bool line = y % 12 == 0 || (x + off) % 24 == 0;
                            Color32 c = line ? mortar : ((y % 12) > 8 ? sandL : sand);
                            c.a = px[i].a; px[i] = c;
                        }
                    break;
                }
                case MapShape.Alcantarilla:
                {
                    var pipe = new Color32(92, 108, 96, 255); var pipeL = new Color32(130, 150, 132, 255); var pipeD = new Color32(58, 70, 62, 255);
                    var rust = new Color32(140, 90, 50, 255); var bolt = new Color32(170, 180, 170, 255);
                    float[] levels = { 0.42f, 0.56f, 0.70f };
                    foreach (float lv in levels)
                    {
                        int y0 = (int)(h * lv) - 2, y1 = y0 + 60;
                        for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++)
                            for (int x = 0; x < w; x++)
                            {
                                int i = y * w + x;
                                if (!DestructibleTerrain.IsSolidPixel(px[i])) continue;
                                int k = y - y0;
                                Color32 c = k < 4 || k > 54 ? pipeD : k < 10 ? pipeL : pipe;
                                if (x % 48 < 3) c = pipeD;                                   // juntas
                                if (x % 48 == 6 && (k % 10 == 5)) c = bolt;                  // tornillos
                                if (((x * 7 + y * 13) % 41) == 0) c = rust;                  // óxido
                                c.a = px[i].a; px[i] = c;
                            }
                    }
                    break;
                }
            }
        }

        // ---- Roca dura y metal ----
        private static void HardRocks(Color32[] px, int w, int h, int[] top, System.Random rng)
        {
            int n = 3 + w / 700;
            var rock = new Color32(118, 116, 122, 255);
            var rockL = new Color32(150, 148, 156, 255);
            var rockD = new Color32(78, 76, 84, 255);
            for (int k = 0; k < n; k++)
            {
                int cx = rng.Next(40, w - 40);
                if (top[cx] < 60) continue;
                int cy = top[cx] - rng.Next(10, 70);
                int rx = rng.Next(12, 26), ry = rng.Next(9, 18);
                for (int y = cy - ry; y <= cy + ry; y++)
                    for (int x = cx - rx; x <= cx + rx; x++)
                    {
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        float nx = (x - cx) / (float)rx, ny = (y - cy) / (float)ry;
                        float d = nx * nx + ny * ny + Mathf.Sin(x * 0.7f + y * 0.4f) * 0.06f;
                        if (d > 1f) continue;
                        int i = y * w + x;
                        if (!DestructibleTerrain.IsSolidPixel(px[i])) continue;
                        Color32 c = d > 0.82f ? rockD : (nx < -0.2f && ny > 0.2f ? rockL : rock);
                        if (((x * 5 + y * 3) % 17) == 0) c = rockD;   // vetas
                        Set(px, i, c, DestructibleTerrain.HardAlpha);
                    }
            }
            // Una plancha de metal remachada en la superficie (un "búnker" improvisado)
            if (rng.NextDouble() < 0.6)
            {
                int len = rng.Next(46, 80);
                int x0 = FlatSpot(top, w, len, rng, 10);
                if (x0 >= 0)
                {
                    var steel = new Color32(126, 134, 142, 255);
                    var steelD = new Color32(84, 90, 98, 255);
                    var rivet = new Color32(186, 192, 198, 255);
                    for (int x = x0; x < x0 + len; x++)
                        for (int dy = 0; dy < 8; dy++)
                        {
                            int y = top[x] - dy;
                            if (y < 0) continue;
                            int i = y * w + x;
                            if (!DestructibleTerrain.IsSolidPixel(px[i])) continue;
                            Color32 c = dy == 0 || dy == 7 ? steelD : steel;
                            if ((x - x0) % 10 == 4 && (dy == 2 || dy == 5)) c = rivet;
                            Set(px, i, c, DestructibleTerrain.HardAlpha);
                        }
                }
            }
        }

        // ---- Barro ----
        private static void Mud(Color32[] px, int w, int h, int[] top, System.Random rng)
        {
            int n = 1 + rng.Next(3);
            var mud = new Color32(78, 56, 34, 255);
            var mudD = new Color32(56, 38, 22, 255);
            var shine = new Color32(128, 100, 70, 255);
            for (int k = 0; k < n; k++)
            {
                int len = rng.Next(40, 90);
                int x0 = FlatSpot(top, w, len, rng, 8);
                if (x0 < 0) continue;
                for (int x = x0; x < x0 + len; x++)
                {
                    float edge = Mathf.Min(x - x0, x0 + len - 1 - x) / 8f;
                    int depth = Mathf.RoundToInt(Mathf.Lerp(3f, 10f, Mathf.Clamp01(edge)));
                    for (int dy = 0; dy < depth; dy++)
                    {
                        int y = top[x] - dy;
                        if (y < 0) continue;
                        int i = y * w + x;
                        if (!DestructibleTerrain.IsSolidPixel(px[i]) || px[i].a == DestructibleTerrain.HardAlpha) continue;
                        Color32 c = dy == 0 ? ((x * 7) % 9 == 0 ? shine : mud) : (dy > depth - 2 ? mudD : mud);
                        if (dy == 1 && (x * 13) % 11 == 0) c = shine;   // charquitos que brillan
                        Set(px, i, c, DestructibleTerrain.MudAlpha);
                    }
                }
            }
        }

        // ---- Lava ----
        private static void Lava(Color32[] px, int w, int h, int[] top, System.Random rng, Vector2 origin, float ppu, int pools)
        {
            var lava = new Color32(255, 110, 20, 255);
            var lavaL = new Color32(255, 204, 70, 255);
            var lavaD = new Color32(196, 52, 12, 255);
            var crust = new Color32(60, 28, 20, 255);
            for (int k = 0; k < pools; k++)
            {
                int len = rng.Next(50, 90);
                int x0 = FlatSpot(top, w, len, rng, 14);
                if (x0 < 0) continue;
                int depth = rng.Next(30, 46);   // 0.99.7: más honda, que ahora corre
                int surf = int.MaxValue;
                for (int x = x0; x < x0 + len; x++) surf = Mathf.Min(surf, top[x]);
                for (int x = x0; x < x0 + len; x++)
                {
                    float u = (x - x0) / (float)(len - 1) * 2f - 1f;       // -1..1
                    int d = Mathf.RoundToInt(depth * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)));
                    for (int dy = 0; dy <= d + 2; dy++)
                    {
                        int y = surf - 2 - dy;
                        if (y < 0) continue;
                        int i = y * w + x;
                        if (dy > d) { if (DestructibleTerrain.IsSolidPixel(px[i])) Set(px, i, crust, px[i].a); continue; }   // borde chamuscado
                        Color32 c = dy < 2 ? lavaL : dy > d - 3 ? lavaD : lava;
                        if (((x * 11 + y * 7) % 23) == 0) c = lavaL;   // burbujas
                        Set(px, i, c, DestructibleTerrain.LavaAlpha);
                    }
                    // y se vacía lo que había encima (la charca queda a la vista)
                    for (int y = surf - 1; y <= top[x]; y++)
                        if (y >= 0 && y < h) px[y * w + x] = new Color32(0, 0, 0, 0);
                }
            }
        }

        // ---- Arenas movedizas ----
        private static void Quicksand(Color32[] px, int w, int h, int[] top, System.Random rng)
        {
            var sand = new Color32(204, 172, 112, 255);
            var sandD = new Color32(170, 138, 84, 255);
            var sandL = new Color32(228, 202, 146, 255);
            int n = 1 + rng.Next(2);
            for (int k = 0; k < n; k++)
            {
                int len = rng.Next(56, 84);
                int depth = rng.Next(29, 38);   // más hondo que una rata: si te quedas, te hundes del todo
                // 0.99.20: solo donde hay tierra de sobra debajo. En una isla fina el hoyo asomaba por abajo como un cucurucho
                int Thick(int x) { int y = top[x], t = 0; while (y - t >= 0 && px[(y - t) * w + x].a > 200) t++; return t; }
                bool Deep(int from) { for (int x = from; x < from + len; x += 4) if (Thick(x) < depth + 14) return false; return true; }
                int x0 = -1;
                for (int tries = 0; tries < 14 && x0 < 0; tries++)
                {
                    if (tries == 8) len = 44;   // mapa muy montañoso: una más corta en terreno menos llano
                    x0 = FlatSpot(top, w, len, rng, tries < 8 ? 6 : 12);
                    if (x0 >= 0 && !Deep(x0)) x0 = -1;
                }
                if (x0 < 0) continue;
                for (int x = x0; x < x0 + len; x++)
                {
                    float u = (x - x0) / (float)(len - 1) * 2f - 1f;
                    // Fondo ancho y bordes empinados y mordidos: una poza, no media luna
                    int d = Mathf.Max(1, Mathf.RoundToInt(depth * Mathf.Pow(Mathf.Max(0f, 1f - u * u * u * u), 0.6f) + Mathf.Sin(x * 0.55f) * 1.4f + Mathf.Sin(x * 0.21f + 2f) * 2f));
                    for (int dy = 0; dy <= d; dy++)
                    {
                        int y = top[x] - dy;
                        if (y < 0) continue;
                        int i = y * w + x;
                        if (px[i].a == DestructibleTerrain.HardAlpha) continue;
                        // Ondas que se hunden hacia el centro y, abajo, arena mojada
                        float ring = Mathf.Sqrt(u * u * 900f + dy * dy * 1.6f); bool wave = (int)(ring * 0.42f + Mathf.Sin(x * 0.3f) * 0.5f) % 3 == 0;
                        Color32 c = dy == 0 ? sandL : d - dy < 2 ? new Color32(120, 92, 58, 255) : Color32.Lerp(wave ? sandD : sand, new Color32(132, 104, 66, 255), Mathf.Clamp01(dy / (float)depth - 0.25f) * 0.8f);
                        Set(px, i, c, DestructibleTerrain.QuicksandAlpha);
                    }
                }
            }
        }

        // ---- Géiseres naturales ----
        private static void Geysers(Color32[] px, int w, int h, int[] top, System.Random rng, Vector2 origin, float ppu)
        {
            int n = 1 + rng.Next(3);
            var stone = new Color32(110, 104, 96, 255);
            var stoneD = new Color32(72, 68, 62, 255);
            for (int k = 0; k < n; k++)
            {
                int x0 = FlatSpot(top, w, 16, rng, 4);
                if (x0 < 0) continue;
                int cx = x0 + 8, ty = top[cx];
                // Boca: un agujero con brocal de piedra dura
                for (int x = cx - 7; x <= cx + 7; x++)
                    for (int dy = -3; dy <= 6; dy++)
                    {
                        int y = ty - dy;
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        int i = y * w + x;
                        bool hole = Mathf.Abs(x - cx) <= 2 && dy >= 0;
                        bool rim = !hole && Mathf.Abs(x - cx) <= 6 && dy <= 2 && dy >= -2 + Mathf.Abs(x - cx) / 3;
                        if (hole) px[i] = new Color32(0, 0, 0, 0);
                        else if (rim) Set(px, i, (x + dy) % 3 == 0 ? stoneD : stone, DestructibleTerrain.HardAlpha);
                    }
                GeyserVents.Add(origin + new Vector2(cx + 0.5f, ty - 4f) / ppu);
            }
        }

        // ---- Helada ----
        /// <summary>Fila (píxeles) de la superficie del mar en este terreno, o -1 si no hay mar.</summary>
        private static int SeaRow(DestructibleTerrain terrain, int h)
        {
            var sea = WaterDeathZone.Current;
            if (sea == null) sea = Object.FindFirstObjectByType<WaterDeathZone>();
            if (sea == null) return -1;
            float ppu = terrain.PixelsPerUnit;
            int row = Mathf.RoundToInt((sea.SurfaceY - terrain.transform.position.y) * ppu);
            return row >= 0 && row < h ? row : -1;
        }

        private static void FreezeSea(Color32[] px, int w, int h, int seed, DestructibleTerrain terrain)
        {
            int top = SeaRow(terrain, h);
            if (top < 0) return;
            const int thick = 14;
            var rng = new System.Random(seed ^ 0x1CE);
            var ice = new Color32(196, 226, 240, 255);
            var iceL = new Color32(232, 246, 255, 255);
            var iceD = new Color32(146, 190, 214, 255);
            var crack = new Color32(110, 150, 178, 255);
            var cracks = new HashSet<int>();
            for (int k = 0; k < w / 40; k++) cracks.Add(rng.Next(w));
            for (int y = Mathf.Max(0, top - thick); y <= Mathf.Min(h - 1, top); y++)
            {
                int depth = top - y;   // 0 = superficie
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (px[i].a != 0) continue;   // solo donde había agua (aire)
                    Color32 c = depth == 0 ? iceL : depth >= thick - 1 ? iceD : ice;
                    if (depth > 2 && ((x * 31 + y * 17) % 29 == 0)) c = iceL;                       // burbujas atrapadas
                    if (cracks.Contains(x + ((depth / 3) % 2 == 0 ? 0 : 1)) && depth > 0) c = crack;  // grieta
                    Set(px, i, c, DestructibleTerrain.IceAlpha);
                }
            }
        }
    }
}
