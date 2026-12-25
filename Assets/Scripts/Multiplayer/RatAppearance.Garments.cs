using System.Collections.Generic;
using UnityEngine;
using C = Ratms.Networking.Cosmetics;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — PRENDAS CON CHISTE: las que cambian la silueta, se mueven y cuentan cómo acabó su dueño.
    ///  Se dibujan en píxeles reales con <see cref="Pen"/>, por fases (detrás, cuerpo, delante, cabeza).
    ///  El catálogo no cambia de orden: cada prenda se reconoce por su nombre.
    /// </summary>
    public partial class RatAppearance
    {
        private enum G : byte
        {
            None, Obra, Cazador, Nido, Cuervo, Cuernecitos, Peste, Angel, Demonio, Crias, Muertecita, Lapida, Sierra,
            Buzo, Heroe, Tutu, Quimica, Armadura, Barril, Platano, Vaquero, Fuerza, Ataud, Novia, Vudu, Hospital, Kebab,
            Cemento, Gato, Bola, Cepo, Tridente,
            // 0.99.20: las antiguas que se confundían (RatAppearance.Garments0920.cs)
            Esmoquin, Bata, Chubasquero, Kimono, Delantal, Sudadera, Militar, Toga, Poncho, Carton, Bombero, Esqueleto, General, Astronauta, Basura, Marinero,
            Yelmo, CascoBombero, Vikingo, Romano, Helice, Chistera, Bufon, Rey, Mexicano, Cocinero, Bruja, Pincho,
        }
        private enum Phase { Back, Body, Front, Head }

        private sealed class GInfo
        {
            public string leg, sleeve;                          // de qué color van las patas y la manga
            public bool noScarf, hidesHead, noArm, noLookHat, moves;
            public byte col, col2 = 16;                         // colores recomendados (índice de la paleta)
        }

        private static readonly (RatStyle.Slot slot, string name, G g, GInfo info)[] GarmentList =
        {
            (RatStyle.Slot.Hat, "Casco de obra", G.Obra, new GInfo { col = 3 }),
            (RatStyle.Slot.Hat, "Gorro de cazador", G.Cazador, new GInfo { col = 18 }),
            (RatStyle.Slot.Hat, "Nido de pájaro", G.Nido, new GInfo { col = 21, moves = true }),
            (RatStyle.Slot.Hat, "Cuervo posado", G.Cuervo, new GInfo { col = 11, moves = true }),
            (RatStyle.Slot.Hat, "Cuernecitos de demonio", G.Cuernecitos, new GInfo { col = 0, moves = true }),
            (RatStyle.Slot.Face, "Máscara de la peste", G.Peste, new GInfo { col = 23, moves = true }),
            (RatStyle.Slot.Back, "Alas de ángel", G.Angel, new GInfo { col = 16, moves = true }),
            (RatStyle.Slot.Back, "Alas de demonio", G.Demonio, new GInfo { col = 1, moves = true }),
            (RatStyle.Slot.Back, "Las crías", G.Crias, new GInfo { col = 15, moves = true }),
            (RatStyle.Slot.Back, "La muertecita", G.Muertecita, new GInfo { col = 20, moves = true }),
            (RatStyle.Slot.Back, "Lápida a cuestas", G.Lapida, new GInfo { col = 18 }),
            (RatStyle.Slot.Hand, "Sierra de cirujano", G.Sierra, new GInfo { col = 26 }),
            (RatStyle.Slot.Hand, "Tridente", G.Tridente, new GInfo { col = 0 }),
            (RatStyle.Slot.Outfit, "Traje de buzo", G.Buzo, new GInfo { col = 27, leg = "col", sleeve = "col", noScarf = true, noLookHat = true, moves = true }),
            (RatStyle.Slot.Outfit, "Traje de superhéroe", G.Heroe, new GInfo { col = 10, col2 = 0, leg = "col", sleeve = "col", moves = true }),
            (RatStyle.Slot.Outfit, "Tutú", G.Tutu, new GInfo { col = 15, moves = true }),
            (RatStyle.Slot.Outfit, "Traje de protección química", G.Quimica, new GInfo { col = 3, leg = "col", sleeve = "col", noScarf = true, hidesHead = true, noLookHat = true, moves = true }),
            (RatStyle.Slot.Outfit, "Armadura", G.Armadura, new GInfo { col = 0, leg = "#7f828c", sleeve = "#8c8e96", noScarf = true, noLookHat = true, moves = true }),
            (RatStyle.Slot.Outfit, "Metido en un barril", G.Barril, new GInfo { col = 21, moves = true }),
            (RatStyle.Slot.Outfit, "Disfraz de plátano", G.Platano, new GInfo { col = 3, noScarf = true, noLookHat = true }),
            (RatStyle.Slot.Outfit, "Traje de vaquero con estrella", G.Vaquero, new GInfo { col = 21, col2 = 24, leg = "#4a628c", sleeve = "col2" }),
            (RatStyle.Slot.Outfit, "Camisa de fuerza", G.Fuerza, new GInfo { col = 24, noArm = true }),
            (RatStyle.Slot.Outfit, "Su propio ataúd", G.Ataud, new GInfo { col = 21, col2 = 1, noScarf = true }),
            (RatStyle.Slot.Outfit, "Novia cadáver", G.Novia, new GInfo { col = 16, sleeve = "col", noScarf = true, noLookHat = true, moves = true }),
            (RatStyle.Slot.Outfit, "Muñeco de vudú", G.Vudu, new GInfo { col = 23, leg = "col", sleeve = "col" }),
            (RatStyle.Slot.Outfit, "Bata de hospital", G.Hospital, new GInfo { col = 8, sleeve = "col", noScarf = true }),
            (RatStyle.Slot.Outfit, "Traje de kebab", G.Kebab, new GInfo { col = 21, noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Esmoquin", G.Esmoquin, new GInfo { col = 19, col2 = 0, leg = "col", sleeve = "col", noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Bata de laboratorio", G.Bata, new GInfo { col = 16, col2 = 5, sleeve = "col", noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Chubasquero", G.Chubasquero, new GInfo { col = 3, sleeve = "col", noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Kimono", G.Kimono, new GInfo { col = 0, col2 = 16, sleeve = "col", noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Delantal", G.Delantal, new GInfo { col = 16, noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Sudadera con capucha", G.Sudadera, new GInfo { col = 10, col2 = 16, sleeve = "col", noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Uniforme militar", G.Militar, new GInfo { col = 28, leg = "colD", sleeve = "col", noScarf = true }),
            (RatStyle.Slot.Outfit, "Toga romana", G.Toga, new GInfo { col = 16, col2 = 0, noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Poncho", G.Poncho, new GInfo { col = 0, col2 = 3, noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Caja de cartón", G.Carton, new GInfo { col = 23, noScarf = true }),
            (RatStyle.Slot.Outfit, "Traje de bombero", G.Bombero, new GInfo { col = 20, col2 = 3, leg = "col", sleeve = "col", noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Disfraz de esqueleto", G.Esqueleto, new GInfo { col = 19, leg = "col", sleeve = "col", noScarf = true }),
            (RatStyle.Slot.Outfit, "Chaqueta de general con medallas", G.General, new GInfo { col = 0, col2 = 11, sleeve = "col", noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Traje de astronauta", G.Astronauta, new GInfo { col = 16, col2 = 2, leg = "col", sleeve = "col", noScarf = true, noLookHat = true, moves = true }),
            (RatStyle.Slot.Outfit, "Bolsa de basura", G.Basura, new GInfo { col = 19, noScarf = true, moves = true }),
            (RatStyle.Slot.Outfit, "Traje de marinero", G.Marinero, new GInfo { col = 16, col2 = 10, leg = "col", sleeve = "col", noScarf = true, moves = true }),
            (RatStyle.Slot.Hat, "Yelmo de caballero", G.Yelmo, new GInfo { col = 0, moves = true }),
            (RatStyle.Slot.Hat, "Casco de bombero", G.CascoBombero, new GInfo { col = 0, moves = true }),
            (RatStyle.Slot.Hat, "Casco vikingo", G.Vikingo, new GInfo { col = 26 }),
            (RatStyle.Slot.Hat, "Casco romano", G.Romano, new GInfo { col = 0, moves = true }),
            (RatStyle.Slot.Hat, "Gorra con hélice", G.Helice, new GInfo { col = 0, moves = true }),
            (RatStyle.Slot.Hat, "Chistera altísima", G.Chistera, new GInfo { col = 19, moves = true }),
            (RatStyle.Slot.Hat, "Gorro de bufón", G.Bufon, new GInfo { col = 12, moves = true }),
            (RatStyle.Slot.Hat, "Corona de rey", G.Rey, new GInfo { col = 0, moves = true }),
            (RatStyle.Slot.Hat, "Sombrero mexicano", G.Mexicano, new GInfo { col = 24, moves = true }),
            (RatStyle.Slot.Hat, "Gorro de cocinero gigante", G.Cocinero, new GInfo { col = 16, moves = true }),
            (RatStyle.Slot.Hat, "Sombrero de bruja", G.Bruja, new GInfo { col = 12, moves = true }),
            (RatStyle.Slot.Hat, "Casco con pincho", G.Pincho, new GInfo { col = 19 }),
            (RatStyle.Slot.Shoes, "Zapatos de cemento", G.Cemento, new GInfo { col = 18 }),
            (RatStyle.Slot.Shoes, "Pantuflas de gato", G.Gato, new GInfo { col = 2 }),
            (RatStyle.Slot.Tail, "Bola de presidiaria", G.Bola, new GInfo { col = 19 }),
            (RatStyle.Slot.Tail, "Cepo en la cola", G.Cepo, new GInfo { col = 26 }),
        };

        private static Dictionary<(RatStyle.Slot, int), (G g, GInfo info)> garmentIndex;
        private static (G g, GInfo info) GarmentOf(RatStyle.Slot slot, int item)
        {
            if (garmentIndex == null)
            {
                garmentIndex = new();
                foreach (var e in GarmentList)
                {
                    var all = C.Of(e.slot); int at = System.Array.FindIndex(all, i => i.name == e.name);
                    if (at < 0) Debug.LogError("[RatAppearance] Prenda sin catálogo: " + e.name);
                    else garmentIndex[(e.slot, at + 1)] = (e.g, e.info);
                }
            }
            return item != 0 && garmentIndex.TryGetValue((slot, item), out var r) ? r : (G.None, NoGarment);
        }
        private static readonly GInfo NoGarment = new();

        /// <summary>1.0: colores que mejor le van a un objeto (o null si le vale cualquiera).</summary>
        public static (byte col, byte col2)? SuggestedColor(RatStyle.Slot slot, int item)
        {
            var (g, info) = GarmentOf(slot, item);
            return g == G.None ? ((byte, byte)?)null : (info.col, info.col2);
        }

        /// <summary>¿Lleva algo que se mueve aunque esté quieta? (entonces tiene más fotogramas)</summary>
        private static bool Lively(RatStyle st)
        {
            var b = st.build;
            if (b.Has(RatBuild.OddStalks) || b.Has(RatBuild.OddWings) || b.nose == RatBuild.NoseTrunk) return true;
            for (int i = 0; i < RatStyle.SlotCount; i++) if (GarmentOf((RatStyle.Slot)i, st.Item((RatStyle.Slot)i)).info.moves) return true;
            return false;
        }
        private static bool AnyGarment(RatStyle st)
        {
            for (int i = 0; i < RatStyle.SlotCount; i++) if (GarmentOf((RatStyle.Slot)i, st.Item((RatStyle.Slot)i)).g != G.None) return true;
            return false;
        }

        /// <summary>Momento del vaivén de cada fotograma (0..2π). En reposo son 6; andando, 4.</summary>
        private static float Swing(Frame f) => f switch
        {
            Frame.Idle2 => 1f, Frame.Idle3 => 2f, Frame.Idle1 => 3f, Frame.Idle4 => 4f, Frame.Idle5 => 5f,
            Frame.Walk1 => 1.5f, Frame.Walk2 => 3f, Frame.Walk3 => 4.5f, Frame.Air => 1.5f, Frame.Air1 => 4.5f, _ => 0f,
        } * Mathf.PI / 3f;

        /// <summary>La rata a medio vestir: medidas ya en píxeles reales.</summary>
        private sealed class Gz
        {
            public Pen l; public Anat a; public float hx, hy, by, w; public bool air;
            public int X, Y, RX, RY, cx, cy, top, mx, my, ex, ey, mouth; public float noseX; public Vector2Int tip;
            public int T => Mathf.RoundToInt(w / (Mathf.PI / 3f));
        }

        private static void Cloth(Gz z, string m, float more = 0f, float from = 1f, float to = -2f, float side = -9f) =>
            z.l.elipse(z.a.bx, z.by, z.a.brx + 0.5f + more, z.a.bry + 0.35f, m, ' ', (u, v) => v < from && v > to && u > side);
        private static int Bowl(Gz z, float rx, float ry, string m)
        {
            int b = z.top - 3; z.l.elipse(z.hx, b / K, z.a.hrx * rx, ry, m, ' ', (u, v) => v >= -0.02f); return b;
        }
        private static int Sin(float amp, float v) => R(Mathf.Sin(v) * amp);

        // ============================================================
        //  ROPA
        // ============================================================
        private static void DrawOutfit(Gz z, G g, Phase ph)
        {
            var l = z.l; int X = z.X, Y = z.Y, RX = z.RX, RY = z.RY, cx = z.cx, cy = z.cy, top = z.top; float w = z.w;
            const string N = "ceño";
            if (g >= G.Esmoquin) { DrawOutfit0920(z, g, ph); return; }
            switch (g)
            {
                case G.Buzo:
                    if (ph == Phase.Back) { l.raya(X - RX - 2, Y - RY, X - RX - 5, Y + 6, "#5a5c64", 0, 2); l.raya(X - RX - 5, Y + 6, X - 1, cy + 12, "#5a5c64", 0, 2); }
                    if (ph == Phase.Body)
                    {
                        Cloth(z, "col", 0.5f);
                        for (int y = -RY + 2; y < RY; y += 4) l.caja(X - RX, Y + y, RX * 2, 1, "colD", 0, 's');
                        l.caja(X - RX - 1, Y - 4, RX * 2 + 2, 2, "goma", 0, 's'); l.caja(X + 3, Y - 6, 5, 5, "metal"); l.caja(X + 3, Y - 2, 5, 1, "metal", 1); l.caja(X - 5, Y - 6, 4, 5, "metal", -1);
                    }
                    if (ph == Phase.Head)
                    {
                        int u = cx + 2; float r = z.a.hrx + 2.4f; var water = new[] { Mat("#4a9aa6"), Mat("#cfeef0") };
                        l.caja(u - 9, cy - 12, 19, 4, "oro", -1); l.caja(u - 9, cy - 9, 19, 1, "oro", 1); for (int k = 0; k < 5; k++) l.px(u - 8 + k * 4, cy - 11, "oro", 1);
                        l.elipse(u / K, cy / K, r, r * 0.98f, "oro"); l.elipse((u + 3) / K, cy / K, r * 0.72f, r * 0.74f, "oro"); l.elipse((u + 3) / K, cy / K, r * 0.6f, r * 0.62f, "#4a9aa6");
                        for (int x = -8; x < 9; x++) l.px(u + 3 + x, cy + 3 + ((x + 60 + z.T) % 3 == 0 ? 0 : 1), "#cfeef0", 0, ' ', water);
                        l.dib(u + 3 + Sin(2f, w), cy - 4, "..ff.../.ffff.f/fKffFff/.ffff.f/..ff...", ' ', water);
                        l.dib(u - 2, cy - 1, "kkkk/kXXr/.XXr", ' ', water);
                        l.px(u + 1, cy - 6 + z.T, "#fffaf0", 0, ' ', water); l.px(u - 1, cy + 5 - (z.T + 3) % 6, "#fffaf0", 0, ' ', water); l.caja(u - 2, cy + Hi(r) - 1, 5, 3, "oro", 1);
                    }
                    return;
                case G.Heroe:
                    if (ph == Phase.Back)
                        for (int k = 0; k < 22; k++)
                        {
                            float v = Mathf.Sin(w + k * 0.32f) * (k * 0.13f); int x0 = X - 6 - R(k * 0.85f + v), h = 6 + R(k * 0.45f), y = Y + RY + 2 - R(k * 0.62f * (z.air ? 0.1f : 1f) - v);
                            for (int j = 0; j < h; j++) if (!(k > 16 && (j + k) % 5 < k - 16) && !((k - 12) * (k - 12) + (j - 8) * (j - 8) < 5)) l.px(x0, y - j, (k + j) % 7 == 0 ? l.slot2 : l.slot2, (k + j) % 7 == 0 ? -1 : j < 2 ? 1 : 0);
                        }
                    if (ph == Phase.Body)
                    {
                        Cloth(z, "col"); Cloth(z, "col2", 0f, -0.45f); l.caja(X - RX, Y - R(RY * 0.5f), RX * 2 + 1, 2, "oro", 0, 's');
                        l.dib(X, Y - 1, ".YYYYY./YYkYYYY/.YYYkY./..YkY../...Y..."); l.caja(X - 5, Y + 1, 3, 3, Fur); l.px(X - 5, Y + 1, "col"); l.mancha(X - 3, Y - 2);
                    }
                    return;
                case G.Tutu:
                    if (ph == Phase.Body) { Cloth(z, "col", 0f, 1f, -0.35f); l.dib(X - 1, Y + 1, "x.x/.x./x.x/.x."); }
                    if (ph == Phase.Front)
                    {
                        int y = Y - R(RY * 0.55f); int q = 0;
                        foreach (var (s, half, d) in new[] { (-1, 11, 0), (0, 13, 2), (1, 11, 4) })
                        {
                            for (int x = -half; x <= half; x++)
                            {
                                int h = 3 + ((x * 7 + q * 3 + 90) % 5 < 2 ? 1 : 0) + (Mathf.Abs(x) < half - 3 ? 1 : 0), dy = R(Mathf.Sin(x * 0.7f + q + w) * 0.9f - Mathf.Abs(x) * (z.air ? -0.2f : 0.12f));
                                l.caja(X + x, y + d - h + dy, 1, h, l.slot, x % 3 == 0 ? Mathf.Max(-1, s - 1) : s);
                            }
                            q++;
                        }
                        foreach (var (u, n) in new[] { (-8, 4), (5, 6), (9, 3) }) { l.mancha(X + u, y + 1); l.chorro(X + u, y, n); }
                        l.dib(X - 15, y - 1, ".X/XX/X.");
                    }
                    return;
                case G.Quimica:
                    if (ph == Phase.Back) { l.caja(X - RX - 6, Y - 5, 6, 15, "metal"); l.caja(X - RX - 6, Y - 5, 2, 15, "metal", 1); l.caja(X - RX - 5, Y + 10, 4, 2, "metal", -1); l.caja(X - RX - 6, Y + 1, 6, 3, "#c22a24"); }
                    if (ph == Phase.Body) { Cloth(z, "col", 0.6f); l.caja(X - RX, Y - 3, RX * 2 + 1, 2, "goma", 0, 's'); l.dib(X - 5, Y + 1, "..k../.kYk./kkYkk/k.k.k", 's'); }
                    if (ph == Phase.Front)
                    {
                        int s = Sin(1.6f, w); l.elipse((X + 4) / K, (Y - 6) / K, 2f, 1.8f, N); l.tubo((X + 4) / K, (Y - 6) / K, (X + 11) / K, (Y - 8 + s) / K, 1.2f, 0.9f, "#7fb83a");
                        l.dib(X + 11, Y - 11 + s, ".L.L./LLLLL/LLLL./.LLLL"); l.px(X + 8, Y - 10 - z.T % 3, "#b5e550"); l.px(X + 9, Y - 13 - (z.T + 1) % 3, "#b5e550");
                    }
                    if (ph == Phase.Head)
                    {
                        l.elipse(z.hx - 0.6f, z.hy + 0.2f, z.a.hrx + 2.2f, z.a.hry + 2.4f, "col"); l.elipse(z.hx + 2.6f, z.hy - 0.8f, z.a.hrx + 0.2f, z.a.hry + 0.3f, "goma"); l.elipse(z.hx + 2.8f, z.hy - 0.6f, z.a.hrx - 0.8f, z.a.hry - 0.6f, "#8fd0c8");
                        l.dib(cx + 2, cy - 2, "kkkkk../.kkkkkk/.XXr.../.XXr..."); l.dib(cx + 3, cy + 1, "X/X", ' ', new[] { Mat("#8fd0c8") });
                        foreach (int u in new[] { 0, 5 }) { l.elipse((cx + 8 + u) / K, (cy - 7) / K, 1.7f, 1.7f, "metal"); l.px(cx + 8 + u, cy - 7, N); }
                        l.caja(cx - 4, cy - 9, 8, 2, "colD");
                    }
                    return;
                case G.Armadura:
                    if (ph == Phase.Back) foreach (var (y, d) in new[] { (4, 5), (-2, 1) }) { l.raya(X - RX - 12, Y + y + d, X - RX + 2, Y + y, "madera"); l.dib(X - RX - 15, Y + y + d - 1, "XX../.XXo/XX.."); }
                    if (ph == Phase.Body)
                    {
                        Cloth(z, "metal", 0.7f); l.caja(X + 2, Y - 2, 1, RY + 1, "metal", 1, 's'); l.caja(X + 3, Y - 2, 1, RY + 1, "#5a5c64", 0, 's');
                        for (int k = 0; k < 3; k++) { int o = k > 1 ? 1 : 0; l.caja(X - RX - 1 - o, Y - 4 - k * 3, RX * 2 + 3 + k, 3, "metal", k % 2 == 1 ? 0 : 1); l.caja(X - RX - 1 - o, Y - 4 - k * 3, RX * 2 + 3 + k, 1, "#4a4c54"); }
                        l.mancha(X - 6, Y + 3); l.chorro(X - 5, Y + 2, 5); l.mancha(X - 6, Y - 3); l.px(X + 6, Y + 2, "#a2562a"); l.caja(X + 5, Y - 6, 2, 2, "#a2562a");
                    }
                    if (ph == Phase.Head)
                    {
                        int gy = Hi(z.by + z.a.bry * 0.75f); l.caja(X - 5, gy, 13, 3, "metal", 1); l.caja(X - 5, gy - 1, 13, 1, "#4a4c54");
                        l.elipse(z.hx - 0.4f, z.hy + 0.4f, z.a.hrx + 1.1f, z.a.hry + 1.5f, "metal", ' ', (u, v) => u < 0.28f || v > 0.45f);
                        l.raya(cx - 7, cy + 1, cx + 2, cy + 1, "#4a4c54"); for (int k = 0; k < 3; k++) l.px(cx - 5 + k * 3, cy - 2, "#4a4c54");
                        l.raya(cx + 1, top + 1, cx + 11, top + 5, "metal", 1, 2); l.raya(cx + 3, top + 3, cx + 11, top + 7, "metal", 0, 2);
                        for (int k = 0; k < 14; k++) l.caja(cx - 2 - k, top + 5 - R((k - 3) * (k - 3) * 0.13f) + R(Mathf.Sin(w + k * 0.5f) * k * 0.12f), 2, 4, l.slot, k % 3 == 0 ? -1 : 0);
                    }
                    return;
                case G.Barril:
                    if (ph == Phase.Front)
                    {
                        int half = Mathf.Max(8, RX + 2), y0 = Y - RY - 1, h = RY * 2 - 1;
                        int Bulge(float v) => R(Mathf.Sin(v / (h - 1) * Mathf.PI) * 2.4f);
                        for (int y = 0; y < h; y++)
                        {
                            int q = Bulge(y);
                            for (int x = -half - q; x <= half + q; x++) l.px(X + x, y0 + y, l.slot, x < -half * 0.55f ? 1 : x > half * 0.5f ? -1 : 0);
                            foreach (float u in new[] { -0.7f, -0.35f, 0f, 0.35f, 0.7f }) l.px(X + R(u * (half + q)), y0 + y, "#4e3016");
                        }
                        foreach (int v in new[] { 1, R(h * 0.5f), h - 3 }) { int q = Bulge(v); l.caja(X - half - q, y0 + v, (half + q) * 2 + 1, 2, "metal", -1); l.px(X - half - q + 2, y0 + v + 1, "metal", 1); }
                        l.caja(X - half, y0 + h, half * 2 + 1, 1, "#3a2412"); l.dib(X - 3, y0 + 3, ".xx.xx./x.kkk.x/.kxkxk./.kkkkk./xxkxkxx", 's'); l.raya(X - half + 1, y0 + h, X - 3, y0 + h + 5, "#3a2412", 0, 2, 'e');
                        l.raya(X - half - 1, y0 + h - 1, X - half - 5, y0 + h + 4, "#ded4ba"); l.dib(X - half - 8, y0 + h + 3, z.T % 2 == 1 ? "f.F/.X./F.f" : ".f./FXF/.f.");
                        l.px(X - half - 7 + Sin(2f, w), y0 + h + 7 + z.T % 3, "#ffd45e");
                    }
                    return;
                case G.Platano:
                    if (ph == Phase.Back)
                    {
                        var p = new[] { (X - 1, Y - RY + 1), (X - 3, Y + 1), (cx - 6, top - 5), (cx - 2, top + 5), (cx + 4, top + 11) }; var r = new[] { 4f, 5.8f, 5.6f, 4f, 1.4f };
                        for (int k = 0; k < 4; k++) l.tubo(p[k].Item1 / K, p[k].Item2 / K, p[k + 1].Item1 / K, p[k + 1].Item2 / K, r[k], r[k + 1], "col");
                        l.raya(cx + 4, top + 11, cx + 7, top + 15, "#6b5220", 0, 3); l.raya(cx - 8, top - 2, cx - 1, top + 8, "colD");
                    }
                    if (ph == Phase.Body) { Cloth(z, "col", 1.1f); l.raya(X - 5, Y - RY + 1, X - 6, Y + RY - 2, "colD", 0, 1, 's'); foreach (var (u, v, k) in new[] { (-3, 2, 3), (4, -3, 2), (-6, -4, 2), (5, 4, 2) }) l.caja(X + u, Y + v, k, 2, "#7a5a1c", 0, 's'); }
                    if (ph == Phase.Front)
                    {
                        int y = Y - RY + 3;
                        foreach (int d in new[] { -1, 1 }) for (int k = 0; k < 9; k++) { int v = y + R(2 - (k - 3) * (k - 3) * 0.16f), u = X + d * (4 + k); l.caja(u, v - 4, 1, 4, "#fff0b8", k > 6 ? -1 : 0); l.caja(u, v, 1, 2, l.slot, d < 0 ? 1 : 0); }
                        for (int k = 0; k < 9; k++) l.caja(X - 2 + (k >> 2), y - k, Mathf.Max(1, 5 - (k >> 1)), 1, l.slot, k % 3 == 0 ? -1 : 0);
                    }
                    return;
                case G.Vaquero:
                    if (ph == Phase.Body)
                    {
                        Cloth(z, "col2", 0.2f);
                        for (int y = -RY; y <= RY; y++) for (int x = -RX - 1; x <= RX + 1; x++) if (l.en(X + x, Y + y) == l.slot2 && (x < 1 || x > 6)) l.px(X + x, Y + y, l.slot, x < -4 ? 1 : 0);
                        for (int k = 0; k < 7; k++) l.px(X - 7 + k, Y - 4 - k % 2, "colL", 0, 's');
                        l.dib(X - 6, Y, "...Y.../..YYY../YYYkYYY/.YYkYY./.YY.YY.");
                    }
                    if (ph == Phase.Front)
                    {
                        int y = Y - R(RY * 0.72f); l.caja(X - RX, y, RX * 2 + 1, 2, "#3a2416"); l.caja(X + 2, y - 1, 4, 4, "oro", 1); l.px(X + 3, y, "#3a2416"); l.px(X + 4, y + 1, "#3a2416");
                        l.dib(X - 9, y - 9, ".kkk../nMMkk./.ppppp/.pOpp./.pppp./.ppp../..pp..");
                        foreach (var (u, v) in new[] { (3, 3), (5, -1) }) { l.caja(X + u - 1, Y + v - 1, 4, 4, Blood, 0, 's'); l.caja(X + u, Y + v, 2, 2, N); l.chorro(X + u, Y + v - 2, 6); }
                    }
                    return;
                case G.Fuerza:
                    if (ph == Phase.Body) Cloth(z, "col", 0.9f);
                    if (ph == Phase.Front)
                    {
                        void Sleeve(int x0, int y0, int x1, int y1, string c) { l.tubo(x0 / K, y0 / K, x1 / K, y1 / K, 2.9f, 2.5f, N); l.tubo(x0 / K, y0 / K, x1 / K, y1 / K, 2.2f, 1.9f, c); }
                        Sleeve(X + RX, Y + 3, X - 4, Y - 2, "col"); Sleeve(X - RX, Y + 2, X + 5, Y - 2, "col");
                        for (int k = 0; k < 12; k++) l.caja(X + 7 + k, Y - 3 - R(Mathf.Sin(k * 0.5f + w) * 1.4f + k * 0.6f), 1, 3, l.slot, k % 4 == 0 ? -1 : 0);
                        l.caja(X - RX - 1, Y - RY + 1, RX * 2 + 3, 2, "#7a4a26", 0, 's'); l.dib(X - 1, Y - RY, "YYYY/Y..Y/Y..Y/YYYY"); l.caja(X - 5, Y - 1, 3, 2, "#7a4a26"); l.px(X - 4, Y - 1, "oro", 1);
                    }
                    return;
                case G.Ataud:
                    if (ph == Phase.Back)
                    {
                        int c = cx - 4, t2 = top + 4;
                        for (int y = 5; y <= t2; y++)
                        {
                            float q = (y - 5) / (float)(t2 - 5); int h = R(q < 0.72f ? 8 + q / 0.72f * 5 : 13 - (q - 0.72f) / 0.28f * 5);
                            l.caja(c - h, y, h * 2, 1, "colD"); l.caja(c - h, y, 2, 1, "col"); if (y > 7 && y < t2 - 2) l.caja(c - h + 3, y, h * 2 - 6, 1, l.slot2, y % 4 == 0 ? -1 : 0);
                        }
                    }
                    if (ph == Phase.Front)
                    {
                        int y1 = Y + 3;
                        for (int y = 5; y <= y1; y++) { int h = R(9 + (y - 5) / (float)Mathf.Max(1, y1 - 5) * 2); l.caja(X - h, y, h * 2 + 1, 1, l.slot, y == y1 ? 1 : 0); l.px(X - h, y, "colL"); l.px(X + h, y, "colD"); if (y % 5 == 0) l.caja(X - h + 1, y, h * 2 - 1, 1, "colD"); }
                        l.caja(X, 8, 1, Mathf.Max(3, y1 - 9), "oro", 1); l.caja(X - 2, 8 + Mathf.Max(3, y1 - 9) - 3, 5, 1, "oro", 1); l.px(X - 8, y1 - 1, "metal", 1); l.px(X + 8, y1 - 1, "metal", 1);
                    }
                    return;
                case G.Novia:
                    if (ph == Phase.Back)
                        for (int k = 0; k < 30; k++)
                        {
                            int y = top - k, h = 3 + R(k * 0.42f), s = R(Mathf.Sin(w + k * 0.2f) * k * 0.1f) + (z.air ? k / 4 : 0); if (y < 3) break;
                            for (int i = 0; i < h; i++) if (!(k > 20 && (i * 3 + k) % 7 < 2)) l.px(cx - 6 - i - s, y, "#d4d4e4", (i + k) % 5 == 0 ? -1 : 0);
                        }
                    if (ph == Phase.Body) Cloth(z, "col");
                    if (ph == Phase.Front)
                    {
                        int t2 = Y - 2;
                        for (int y = 1; y <= t2; y++)
                        {
                            float q = 1f - (y - 1) / (float)Mathf.Max(1, t2 - 1); int h = R(RX - 1 + q * 7 + Mathf.Sin(q * 3f + w) * 1.2f);
                            for (int x = -h; x <= h; x++) if (!(y < 4 && (x * 5 + 90) % 7 < 4 - y)) l.px(X + x, y, l.slot, (x + R(q * 3f) + 60) % 6 == 0 ? -1 : 0);
                        }
                        l.caja(X - RX, t2 - 1, RX * 2, 2, "#b8b4c4"); l.mancha(X + 1, Y + 2); l.caja(X + 1, Y - 1, 4, 3, Blood); l.chorro(X + 2, Y - 2, 9); l.chorro(X + 4, Y - 2, 5); l.mancha(X - 8, 5);
                    }
                    if (ph == Phase.Head) { l.dib(cx - 8, top - 3, ".r..t..r..t../rkrtztrkrtzt./.hrhthrhthhh."); l.dib(z.mx - 1, z.my - 2, ".r.t../rkrzt./.tkrk./.hhr../..h.../..h..."); }
                    return;
                case G.Vudu:
                    if (ph == Phase.Body)
                    {
                        Cloth(z, "col", 0.4f);
                        for (int y = -RY; y <= RY; y++) for (int x = -RX - 1; x <= RX + 1; x++) if ((x + y * 2 + 60) % 5 == 0 && l.en(X + x, Y + y) == l.slot) l.px(X + x, Y + y, l.slot, -1);
                        l.dib(X + 1, Y - 3, "RR.RR/RRRRR/RRRRR/.RRR./..R..", 's'); l.costura(X - 5, Y - RY + 2, RY * 2 - 5, true);
                    }
                    if (ph == Phase.Front)
                    {
                        foreach (var (x0, y0, x1, y1, c) in new[] { (-2, 3, -11, 12, "#6a96d8"), (3, 0, 14, -5, "#f6cc46"), (-5, -2, -14, -1, "#8ea060"), (-1, -4, -8, -11, "#d49aa0") })
                        { l.raya(X + x0, Y + y0, X + x1, Y + y1, "metal", 1); l.punto((X + x1 + 0.5f) / K, (Y + y1 + 0.5f) / K, 1.5f, c); l.px(X + x0, Y + y0, Blood); }
                    }
                    if (ph == Phase.Head) { l.costura(cx - 6, cy + 2, 7); l.raya(cx - 3, top - 1, cx - 9, top + 9, "metal", 1); l.punto((cx - 9) / K, (top + 10) / K, 1.5f, "#c22a24"); }
                    return;
                case G.Hospital:
                    if (ph == Phase.Back)
                    {
                        int x = X - RX - 9; l.caja(x, 2, 1, top + 3, "metal"); l.caja(x - 4, 1, 9, 1, "metal", -1); l.px(x - 4, 0, "goma"); l.px(x + 4, 0, "goma"); l.caja(x - 2, top + 4, 6, 1, "metal", 1);
                        l.caja(x + 1, top - 6, 6, 9, "#e8d8dc"); l.caja(x + 2, top - 6, 4, 6, Blood); l.caja(x + 2, top, 4, 1, Blood, 1); l.raya(x + 4, top - 7, X - 3, Y + 1, Blood, -1);
                    }
                    if (ph == Phase.Body)
                    {
                        Cloth(z, "col", 0.4f, 1f, -2f, -0.45f); l.elipse((X - RX + 2) / K, (Y - RY * 0.45f) / K, 2.9f, 2.7f, "#d49aa0"); l.raya(X - RX + 1, Y - 2, X - RX + 2, Y - 6, "#a86a74");
                        foreach (int v in new[] { 5, 0 }) { l.caja(X - RX - 1, Y + v, 5, 1, "#e8f4f0"); l.px(X - RX - 2, Y + v - 1, "#e8f4f0"); }
                    }
                    if (ph == Phase.Front)
                    {
                        int y = Y - RY - 3; for (int k = y; k < Y; k++) l.caja(X - 3, k, RX + 6, 1, l.slot, (k + 60) % 6 == 0 ? -1 : 0);
                        for (int k = 0; k < 9; k++) l.px(R(X - 1 + Azar(k) * (RX + 2)), R(y + 2 + Azar(k, 2) * (RY * 2)), "colD", 0, ' ', new[] { l.slot });
                        l.raya(X + 1, Y + 1, X + 6, Y - 6, "carne", 0, 2); l.raya(X + 2, Y + 1, X + 7, Y - 6, Blood, 1); for (int k = 0; k < 3; k++) l.caja(X + 1 + k * 2, Y - k * 3, 3, 1, N);
                        l.dib(X + 6, Y - 9, ".MM/MM./M.M/.MM"); l.chorro(X + 5, Y - 7, 5);
                    }
                    return;
                case G.Kebab:
                    if (ph == Phase.Back) { l.caja(X - 6, 6, 2, top + 8, "metal"); l.px(X - 6, top + 14, "metal", 1); l.caja(X - 7, top + 6, 4, 4, "#d8342b"); l.px(X - 6, top + 9, "#f08a70"); }
                    if (ph == Phase.Front)
                    {
                        int y0 = Y - RY - 2, h = RY * 2 + 2; var meat = new[] { "#8a4a24", "#a86034", "#6e3418" };
                        for (int y = 0; y < h; y++)
                        {
                            int half = R(4 + y / (float)h * (RX + 2) + (y % 4 < 2 ? 1 : 0)), d = R(Mathf.Sin(y * 1.3f) * 0.8f); string m = meat[(y >> 1) % 3];
                            for (int x = -half; x <= half; x++) l.px(X + x + d, y0 + y, m, x < -half * 0.5f ? 1 : x > half * 0.5f ? -1 : 0);
                            if (y % 5 == 2) for (int x = -half + 2 + z.T % 5; x < half; x += 5) l.px(X + x + d, y0 + y, "#e8b070");   // el asador gira
                        }
                        l.caja(X - 2, y0 - 2, 4, 2, "metal"); foreach (var (u, v) in new[] { (-7, 12), (5, 14), (-2, 9) }) { l.caja(X + u, y0 + v, 3, 2, "#fffaf0", 0, 's'); l.caja(X + u + 1, y0 + v - 3, 1, 3, "#fffaf0", 0, 's'); }
                        l.dib(X + 2, y0 + 5, ".s./.s./ss.", 's'); l.dib(X - 9, y0 + h - 3, ".G.G./GgGgG/.g.g.");
                    }
                    return;
            }
        }

        // ============================================================
        //  CABEZA Y CARA
        // ============================================================
        private static void DrawHatG(Gz z, G g)
        {
            var l = z.l; int cx = z.cx; float w = z.w;
            if (g >= G.Yelmo) { DrawHat0920(z, g); return; }
            switch (g)
            {
                case G.Obra:
                {
                    int b = z.top - 3; l.raya(cx - 15, b + 12, cx - 4, b + 6, "metal", 0, 2); for (int k = 0; k < 11; k += 3) l.px(cx - 15 + k, b + 13 - (k >> 1), "metal", 1);
                    Bowl(z, 1.12f, 4.1f, "col"); l.caja(cx - 1, b + 1, 2, 5, "colL"); l.caja(cx - 8, b - 1, 18, 2, "colD"); l.caja(cx - 8, b, 17, 1, "col"); l.mancha(cx - 6, b + 3); l.chorro(cx - 5, b + 2, 4);
                    l.raya(cx + 8, b - 1, cx + 14, b - 4, "metal", 0, 2); l.caja(cx + 7, b - 2, 3, 3, Blood); l.chorro(cx + 8, b - 3, 6, ' '); l.px(cx + 15, b - 5, Blood, 1); l.chorro(cx + 14, b - 6, 3, ' '); return;
                }
                case G.Cazador:
                {
                    int b = Bowl(z, 1.2f, 4.2f, "col"); for (int k = 0; k < 11; k++) l.caja(cx - 10 - Sin(2.2f, k * 0.45f), b + 1 - k, 2, 1, k % 3 == 0 ? Scar : Mat("#a86a74"));
                    foreach (int u in new[] { -7, -1 }) { l.elipse((cx + u) / K, (b + 7.5f) / K, 1.9f, 1.9f, "col"); l.caja(cx + u - 1, b + 7, 2, 2, "#d49aa0"); }
                    l.elipse((cx + 7) / K, (b + 2) / K, 4.2f, 2.3f, "colL"); l.caja(cx + 13, b + 2, 2, 2, "#d49aa0"); l.dib(cx + 3, b + 3, "K.K/.K./K.K"); l.caja(cx + 8, b - 3, 2, 3, Teeth); l.caja(cx + 11, b - 2, 2, 2, "carne", 1);
                    l.caja(cx - 9, b - 5, 4, 6, "colD"); l.mancha(cx - 3, b + 3); return;
                }
                case G.Nido:
                {
                    int b = z.top - 3, s = z.T / 2 % 2; foreach (var (u, e) in new[] { (-5, s), (2, 1 - s) }) l.dib(cx + u, b + 4 + e, "..kk../.YYYf./YkYYff/YYYYrf/.YYYff/.YYY..");
                    l.dib(cx - 9, b, ".O..o....o..O..o./oOooOoooOooOooOo./pOopoOpooOpoOopOo/.popOopoOopopOop./..ppopppoppoppp.."); l.raya(cx + 8, b + 2, cx + 11, b + 5, "madera"); l.raya(cx - 9, b + 3, cx - 12, b + 5, "madera");
                    l.dib(cx + 8, b + 8, ".WWR/WkWR/.WW."); l.chorro(cx + 9, b + 7, 3, ' '); return;
                }
                case G.Cuervo:
                {
                    int b = z.top - 1; bool peck = z.T == 2 || z.air;
                    l.dib(cx - 13, b, (peck ? "................./.........cc....../cc.....cccccc..../.ccc.ccccCccccc../..cccCCccccccccc./...ccCCCcccccFcc./....ccCCCccc.ccc./......ccccc...nnn/.......n..n....nn/......nn.nn.....n"
                        : ".........cccc..../........cCcccc.../........ccFcccnnn/.........cccccnn./.....cccccccc..../cc.cccCCccccc..../.ccccCCCCccc...../..ccccCCCcc....../.......n..n....../......nn.nn......"));
                    if (!peck) l.dib(cx + 3, b + 5, ".WW/WkW/.WR", 'e'); return;
                }
                case G.Cuernecitos:
                {
                    // Dos cuernos curvos, con anillos, la punta clara y una chispa que sube
                    int b = z.top - 3;
                    foreach (var (u, dir, s) in new[] { (7, 1, -1), (0, -1, 0) })
                        for (int k = 0; k < 10; k++)
                        {
                            int x = cx + u + dir * R(Mathf.Sin(k / 9f * 2.6f) * 3.2f), t = k < 3 ? 4 : k < 6 ? 3 : k < 8 ? 2 : 1;
                            l.caja(x - t / 2, b + k + (s < 0 ? 1 : 0), t, 1, l.slot, k > 6 ? 1 : k % 3 == 1 ? -1 : s); if (t > 2) l.px(x - t / 2, b + k + (s < 0 ? 1 : 0), l.slot, 1);
                        }
                    l.caja(cx - 6, b, 5, 1, "colD", 0, 's'); l.caja(cx + 3, b, 5, 1, "colD", 0, 's');
                    l.px(cx + Sin(3f, w), b + 11 + z.T, z.T < 3 ? "#ffd45e" : "#ff8028", 0, 'e'); return;
                }
            }
        }

        private static void DrawPlague(Gz z)
        {
            var l = z.l; int cx = z.cx, cy = z.cy;
            l.elipse(z.hx + 0.2f, z.hy, z.a.hrx + 0.6f, z.a.hry + 0.5f, "#3c3a44");
            int n = 22 + Mathf.Max(0, R((z.noseX - z.hx - 7f) * K));
            for (int k = 0; k <= n; k++)
            {
                float q = k / (float)n; int x = cx + 3 + k, y = cy - 1 - R(q * q * 11), r = R(6 * (1 - q) + 1);
                l.caja(x, y - r + 1, 1, r * 2 - 1, "col"); l.px(x, y + r - 1, "colL"); l.px(x, y - r + 1, "colD"); if (k > 4 && k % 3 == 0) l.px(x, y, Brow);
            }
            l.caja(cx - 9, z.top - 2, 19, 2, "#2a2830"); l.caja(cx - 5, z.top, 11, 6, "#3c3a44"); l.caja(cx - 5, z.top, 11, 1, "#7c1a2a");
            l.punto((z.ex + 1) / K, (z.ey + 1.5f) / K, 2.5f, "oro"); l.punto((z.ex + 1) / K, (z.ey + 1.5f) / K, 1.7f, "#c22a24"); l.px(z.ex, z.ey + 2, "#ffb0a0");
            for (int k = 0; k < 4; k++) l.px(cx + n + 2 + (k + z.T) % 2, cy - 14 - k * 2 - z.T % 2, "#9ad04a", 0, 'e');
        }

        // ============================================================
        //  ESPALDA, MANO, PIES Y COLA
        // ============================================================
        private static void DrawBackG(Gz z, G g)
        {
            var l = z.l; int X = z.X, Y = z.Y, RX = z.RX, RY = z.RY; float w = z.w;
            switch (g)
            {
                case G.Angel:
                {
                    float s = Mathf.Sin(w) * (z.air ? 0.4f : 0.12f); int x = X - RX + 4, y = Y + 3;
                    foreach (var (ang, n) in new[] { (-0.45f, 11), (-0.18f, 14), (0.1f, 17), (0.62f, 21), (0.86f, 20) })
                    {
                        float u = Mathf.Cos(ang + s), v = Mathf.Sin(ang + s);
                        for (int k = 2; k < n; k++) { int t = k > n - 3 ? 1 : k < 6 ? 2 : 3; l.caja(R(x - u * k), R(y + v * k) - (t >> 1), 2, t, l.slot, k > n - 5 || k % 5 == 0 ? -1 : 0); }
                    }
                    for (int k = 2; k < 18; k++) l.px(R(x - Mathf.Cos(0.36f + s) * k), R(y + Mathf.Sin(0.36f + s) * k), "hueso");
                    for (int k = 0; k < 17; k++) l.caja(R(x - Mathf.Cos(1.06f + s) * k), R(y + Mathf.Sin(1.06f + s) * k), 3, 3, l.slot, k > 12 ? 0 : 1);
                    int a = R(x - Mathf.Cos(1.06f + s) * 9), b = R(y + Mathf.Sin(1.06f + s) * 9); l.caja(a - 1, b - 1, 5, 4, Bandage); l.px(a + 1, b, Blood, 1); l.px(a + 2, b + 1, Blood);
                    l.mancha(x - 6, y + 2); l.chorro(x - 4, y, 5);
                    for (int k = 0; k < 3; k++) { float q = ((z.T + k * 2) % 6) / 6f; l.dib(x - 15 + Sin(3f, q * 6.28f + k) + k * 3, R(y - 5 - q * 16), "..X/XX.", 'e'); }
                    return;
                }
                case G.Demonio: DemonWing(z, -0.18f, 0.86f, true); DemonWing(z, 0f, 1f, false); return;
                case G.Crias:
                {
                    int k = 0; foreach (var (u, v) in new[] { (-RX - 2, 3), (-RX - 4, -4), (-RX + 2, RY + 1) }) { l.dib(X + u - 5, Y + v - 2 + (z.T / 3 + k) % 2, ".cc....../cttc.ccc./.cccccJcc/.DccccccR/ccDccDcc./.D.DDD.../D...D.D.."); k++; }
                    return;
                }
                case G.Muertecita:
                {
                    int s = Sin(1.6f, w), x = X - RX - 15, y = Y + 3 + s; l.raya(x + 2, y - 7, x + 2, y + 19, "madera"); l.dib(x + 2, y + 15, "...MMMM../.MMMMMMM./MMn...MMM/........M");
                    l.dib(x + 1, y - 6, "...cccc.../..cccccc../.ccWWWWcc./.cWWWWWWc./.cWkkWkkc./.cWkkWkkc./.ccWWkWWc./..cWkWkWc./.cccccccc./.ccccccccc/cccCcccccc/WWcccCccc./.ccCccccc./..cccccc../..c.cc.c../....c....."); return;
                }
                case G.Lapida:
                {
                    int x = X - RX - 11, y = Y - 7;
                    l.dib(x, y, "....cccccc..../..ccccccccDD../.ccccccccccDD./ccccccccccccDD/ckkcckckkcccDD/ckckckckckccDD/ckkcckckkcccDD/ckckckckccccDD/ckckckckccccDD/cccccccccccDDD/cccckkkkkcccDD/ccccccccccccDD/ccckkkkkkkccDD/cccccccccccDDD/ccGccccccccDDD/GGGGccGccccDDD/gGgGGGgGccDDDD");
                    l.dib(x - 2, y + 11, ".r./rkr/.r./.h."); return;
                }
            }
        }

        /// <summary>Un ala de demonio: huesos, garras y piel tensada con el borde a picos. Aletea.</summary>
        private static void DemonWing(Gz z, float turn, float size, bool far)
        {
            var l = z.l; float flap = Mathf.Sin(z.w) * (z.air ? 0.55f : 0.16f) + turn + (z.air ? 0.1f : 0f); int sh = far ? -1 : 0;
            float sx = z.X - z.RX + 4 + (far ? 3 : 0), sy = z.Y + 4 + (far ? 2 : 0);
            Vector2 Dir(float ang) => new(-Mathf.Cos(ang), Mathf.Sin(ang));
            Vector2 wrist = new Vector2(sx, sy) + Dir(1.05f + flap) * (15f * size);
            var fingers = new[] { (1.25f, 12f), (0.62f, 19f), (0.02f, 21f), (-0.55f, 19f), (-1.05f, 17f) };
            // piel, entre dedo y dedo
            for (int i = 0; i + 1 < fingers.Length; i++)
                for (float u = 0f; u <= 1f; u += 0.03f)
                {
                    float ang = Mathf.Lerp(fingers[i].Item1, fingers[i + 1].Item1, u) + flap * 0.7f, len = Mathf.Lerp(fingers[i].Item2, fingers[i + 1].Item2, u) * size * (1f - 0.34f * Mathf.Sin(u * Mathf.PI));
                    var d = Dir(ang);
                    for (float k = 1f; k < len; k += 0.7f) l.px(R(wrist.x + d.x * k), R(wrist.y + d.y * k), l.slot, u < 0.18f ? -1 : k > len - 2.5f ? -1 : sh < 0 ? -1 : u > 0.55f && u < 0.8f ? 1 : 0);
                }
            // la piel llega hasta el cuerpo
            var last = wrist + Dir(fingers[4].Item1 + flap * 0.7f) * (fingers[4].Item2 * size);
            for (float u = 0f; u <= 1f; u += 0.04f) { var p = Vector2.Lerp(wrist, last, u * 0.8f); l.raya(R(p.x), R(p.y), R(Mathf.Lerp(sx, p.x, 0.15f)), R(Mathf.Lerp(sy, p.y, 0.55f)), l.slot, -1, 1); }
            // huesos y garras
            foreach (var (ang, len) in fingers)
            {
                var t = wrist + Dir(ang + flap * 0.7f) * (len * size); l.raya(R(wrist.x), R(wrist.y), R(t.x), R(t.y), "#2a1216", far ? -1 : 1);
                if (!far) { l.px(R(t.x), R(t.y), "hueso", 1); l.px(R(t.x) - 1, R(t.y) - 1, "hueso"); }
            }
            l.raya(R(sx), R(sy), R(wrist.x), R(wrist.y), "#2a1216", far ? -1 : 1, 2); l.dib(R(wrist.x) - 1, R(wrist.y) + 1, ".W/.W/ww");
            if (far) return;
            // agujeros de bala y ascuas que se desprenden
            var h = wrist + Dir(0.3f + flap * 0.7f) * 12f * size; l.caja(R(h.x), R(h.y), 2, 2, Empty); l.px(R(h.x) - 1, R(h.y), "#ff8028"); l.px(R(h.x) + 2, R(h.y) + 1, "#ff8028"); l.px(R(h.x), R(h.y) - 1, "#ffd45e");
            for (int k = 0; k < 4; k++) { float q = ((z.T + k * 1.5f) % 6f) / 6f; l.px(R(wrist.x - 14 + k * 6 + Mathf.Sin(q * 6.28f + k) * 2f), R(wrist.y - 12 + q * 22), q > 0.5f ? "#ff8028" : "#ffd45e", 0, 'e'); }
        }

        private static void DrawTrident(Gz z)
        {
            var l = z.l; int x = z.mx, y = z.my, t = y + 17; l.raya(x + 1, Mathf.Max(1, y - 12), x + 1, t, "madera", 0, 2); l.caja(x - 3, t, 10, 2, "col");
            foreach (var (u, h) in new[] { (-4, 6), (1, 9), (6, 6) }) { l.caja(x + u, t + 1, 2, h, "col"); l.px(x + u, t + 1 + h, "colL"); l.caja(x + u, t + 1, 1, h, "colL"); }
            l.px(x - 5, t + 5, "col"); l.px(x + 8, t + 5, "col"); l.caja(x + 1, t + 8, 2, 2, Blood); l.chorro(x + 2, t + 7, 6, ' ');
        }

        private static void DrawSaw(Gz z)
        {
            var l = z.l; int mx = z.mx, my = z.my;
            l.dib(mx - 3, my - 3, "............CCCC../........CCCCCCCCC./.oOo.CCCCCCCCCCCCC/oO.oOCCCCCccccRRRR/oO..OccccR.R.rRrR./.oOOO.r.r.r.r...../..ooo............."); l.chorro(mx + 9, my - 3, 6, ' '); l.chorro(mx + 12, my - 2, 4, ' ');
        }

        /// <summary>Calzado nuevo. x, y = centro del pie en píxeles reales.</summary>
        private static bool DrawShoeG(Pen l, G g, int x, int y, bool far)
        {
            string c = far ? "colD" : "col";
            if (g == G.Cemento) { l.dib(x - 5, y - 1, far ? ".ccccccccD./cccDcccccDD/cccccccDcDD/cDcccccccDD/cccccDccDDD/DDDDDDDDDDD" : ".CCCCCCCCc./CCCcCCCCCcc/CCCCCCCcCcc/CcCCCCCCCcc/CCCCCcCCccc/ccccccccccc"); return true; }
            if (g != G.Gato) return false;
            l.elipse((x + 1) / K, (y + 2) / K, 4f, 2.3f, c); foreach (int u in new[] { 1, 5 }) { l.caja(x + u, y + 5, 2, 2, c); l.px(x + u, y + 7, c); }
            l.dib(x + 2, y + 2, "k.k/.k./k.k"); l.px(x + 6, y + 2, "#d49aa0"); foreach (int u in new[] { 3, 5, 7 }) l.px(x + u - 1, y - 1, "hueso", 1); l.caja(x - 4, y + 4, 3, 1, Blood); return true;
        }

        private static bool DrawTailG(Gz z, G g)
        {
            var l = z.l; int x = z.tip.x, y = z.tip.y;
            if (g == G.Bola)
            {
                for (int k = 0; k < y - 5; k++) l.px(x - 1 + k % 2, y - 1 - k, "metal", k % 2 == 1 ? 1 : -1);
                l.caja(x - 1, y - 1, 3, 3, "metal", 1); l.punto((x - 1) / K, 4.4f / K, 3.1f, "col"); l.px(x - 3, 6, "#c4c6cc"); l.px(x - 2, 7, "#c4c6cc"); return true;
            }
            if (g != G.Cepo) return false;
            l.dib(x - 7, y - 5, "...CCCCC.../.CC.....CC./.CWWkWkWWC./DC..WkW..CD/DCrRrRRrrCD/DC..WkW..CD/.CWWkWkWWC./.CC.....CC./...CCCCC..."); l.raya(x - 8, y - 2, x - 11, y - 9, "colD"); l.chorro(x - 2, y - 5, 4, ' '); return true;
        }

        /// <summary>Tiñe el pelo de una zona (mangas y perneras).</summary>
        private static void Dye(Pen l, int x0, int x1, int y0, int y1, string m)
        {
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) if (AnyFur(l.en(x, y))) { int i = Cell(x, y); l.px(x, y, m, l.s[i]); }
        }
    }
}
