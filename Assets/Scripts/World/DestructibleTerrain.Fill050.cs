using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.50 — Tierra NUEVA con forma redonda: la espuma expansiva. Igual que
    ///  los sacos terreros (<see cref="FillSandbags"/>): solo rellena píxeles
    ///  vacíos (no pisa la tierra que ya hay) y lo hace cada PC a la vez por un
    ///  ClientRpc, así el mapa sigue siendo idéntico en todos.
    /// </summary>
    public partial class DestructibleTerrain
    {
        // ------------------------------------------------------------
        //  0.50 — MATERIALES ESPECIALES (marcados con el ALFA del píxel,
        //  como la decoración usa 254): son tierra sólida a todos los
        //  efectos, pero el juego sabe qué son.
        // ------------------------------------------------------------
        /// <summary>Hielo (el mar congelado de la helada): resbala.</summary>
        public const byte IceAlpha = 251;
        /// <summary>Barro: se anda despacio y se salta poco.</summary>
        public const byte MudAlpha = 252;
        /// <summary>Roca dura / metal: las explosiones no la rompen.</summary>
        public const byte HardAlpha = 253;
        /// <summary>Lava (líquida: NO es suelo; quema a quien se mete).</summary>
        public const byte LavaAlpha = 250;
        /// <summary>Arenas movedizas (NO es suelo: te hundes despacito).</summary>
        public const byte QuicksandAlpha = 249;

        /// <summary>Alfa del píxel en ese punto (0 = aire). Sirve para saber el material.</summary>
        public static byte AlphaAtWorld(Vector2 worldPos)
        {
            for (int i = 0; i < s_all.Count; i++)
            {
                var t = s_all[i];
                if (t == null || t.pixels == null) continue;
                Vector3 local = t.transform.InverseTransformPoint(worldPos);
                int x = Mathf.FloorToInt(local.x * t.pixelsPerUnit);
                int y = Mathf.FloorToInt(local.y * t.pixelsPerUnit);
                if (x < 0 || y < 0 || x >= t.textureWidth || y >= t.textureHeight) continue;
                return t.pixels[y * t.textureWidth + x].a;
            }
            return 0;
        }

        /// <summary>¿Pisa hielo? (mira un poco por debajo de los pies)</summary>
        public static bool IsIceAtWorld(Vector2 feet) => AlphaAtWorld(feet + Vector2.down * 0.06f) == IceAlpha;

        /// <summary>
        ///  0.99.6 — Color de la espuma en un píxel: burbujas redondas pegadas unas a otras, cada
        ///  una con su luz arriba a la izquierda. Depende solo del sitio (no del tamaño de la
        ///  bola): al crecer por pasos el dibujo casa.
        /// </summary>
        private static Color32 FoamPixel(int x, int y)
        {
            // Burbujas redondas y blandas, unas encima de otras: manda la que queda más arriba en el montón
            const int S = FoamSize; int gx = x / S, gy = y / S, top = -1, bx = 0, by = 0, br = 1, bh = 0;
            for (int j = gy - 2; j <= gy + 2; j++)
                for (int i = gx - 2; i <= gx + 2; i++)
                {
                    FoamBubble(i, j, out int cx, out int cy, out int r, out int h); int a = x - cx, b = y - cy;
                    if (a * a + b * b > r * r + r / 2) continue;
                    int z = (h >> 9) % 1000; if (z > top) { top = z; bx = a; by = b; br = r; bh = h; }
                }
            if (top < 0) return new Color32(206, 186, 128, FoamAlpha);                       // el hueco entre burbujas
            int q = (bx * bx + by * by) * 100 / (br * br), l = (by - bx) * 100 / br;       // lo cerca del borde y la luz de arriba a la izquierda
            if (br > 3 && l > 75 && l < 125 && q > 30 && q < 62 && System.Math.Abs(bx + by) < 2) return new Color32(255, 255, 250, FoamAlpha);
            if (q > 78) return l > 40 ? new Color32(240, 226, 178, FoamAlpha) : new Color32(212, 192, 136, FoamAlpha);
            int k = l > 30 ? 6 : l > -50 ? 0 : -14; if (bh % 5 == 0) k -= 5;
            return new Color32((byte)(247 + k), (byte)(236 + k), (byte)(196 + k * 3 / 2), FoamAlpha);
        }

        /// <summary>0.99.21 — La espuma se marca con su propia opacidad (igual a la vista): así sigue creciendo por dentro de sí misma.</summary>
        public const byte FoamAlpha = 248;
        private const int FoamSize = 6;
        /// <summary>La burbuja de cada casilla: centro, radio (3 a 8 px) y su número de la suerte.</summary>
        private static void FoamBubble(int i, int j, out int cx, out int cy, out int r, out int h)
        {
            h = Hash(i, j * 7 + 3); cx = i * FoamSize + h % FoamSize; cy = j * FoamSize + h / 11 % FoamSize;
            int s = (h >> 5) % 10; r = s < 4 ? 4 : s < 7 ? 5 : s < 9 ? 6 : 8;
        }

        /// <summary>¿Es espuma este punto del mapa?</summary>
        public static bool IsFoamAt(Vector2 p)
        {
            var t = First; if (t == null || t.pixels == null) return false;
            Vector3 l = t.transform.InverseTransformPoint(p);
            return t.ColorPx(Mathf.FloorToInt(l.x * t.pixelsPerUnit), Mathf.FloorToInt(l.y * t.pixelsPerUnit)).a == FoamAlpha;
        }

        /// <summary>Bola de espuma de poliuretano (crema con burbujas) de radio <paramref name="worldR"/>.</summary>
        public void FillFoam(Vector2 center, float worldR)
        {
            if (pixels == null || worldR <= 0f) return;
            FlushPending();
            Vector3 lc = transform.InverseTransformPoint(center);
            int cx = Mathf.RoundToInt(lc.x * pixelsPerUnit), cy = Mathf.RoundToInt(lc.y * pixelsPerUnit);
            int r = Mathf.Max(1, Mathf.RoundToInt(worldR * pixelsPerUnit));
            // 0.99.21: crece por donde hay hueco (en un túnel se alarga en vez de atravesar la pared) y el borde
            // son burbujas enteras. Solo cuentas con enteros: sale igual en todos los PCs.
            int R = r * 21 / 10 + 8, side = R * 2 + 1;
            int x0 = Mathf.Max(0, cx - R), x1 = Mathf.Min(textureWidth - 1, cx + R);
            int y0 = Mathf.Max(0, cy - R), y1 = Mathf.Min(textureHeight - 1, cy + R);
            bool Open(int x, int y) { if (x < x0 || x > x1 || y < y0 || y > y1) return false; int i = y * textureWidth + x; return !IsSolidPixel(pixels[i]) || pixels[i].a == FoamAlpha; }
            for (int up = 0; up < 24 && !Open(cx, cy); up++) cy++;   // ha caído dentro del suelo: sube al aire
            if (!Open(cx, cy)) return;
            var dist = new int[side * side]; var ring = new System.Collections.Generic.List<int>[3 * R + 4];   // distancia andando por el hueco, en tercios
            int At(int x, int y) => (y - cy + R) * side + x - cx + R;
            void Push(int x, int y, int d)
            {
                if (d >= ring.Length || x < cx - R || x > cx + R || y < cy - R || y > cy + R || !Open(x, y)) return;
                int k = At(x, y); if (dist[k] != 0 && dist[k] <= d) return;
                dist[k] = d; (ring[d] ??= new System.Collections.Generic.List<int>()).Add(k);
            }
            Push(cx, cy, 1);
            int want = (int)(3.14159f * r * r), got = 0, reach = 1;
            for (int d = 1; d < ring.Length; d++)
            {
                if (ring[d] == null) continue;
                for (int n = 0; n < ring[d].Count; n++)
                {
                    int k = ring[d][n]; if (dist[k] != d) continue;
                    int x = k % side - R + cx, y = k / side - R + cy; if (got < want) { got++; reach = d; }
                    Push(x + 1, y, d + 3); Push(x - 1, y, d + 3); Push(x, y + 1, d + 3); Push(x, y - 1, d + 3);
                    Push(x + 1, y + 1, d + 4); Push(x - 1, y + 1, d + 4); Push(x + 1, y - 1, d + 4); Push(x - 1, y - 1, d + 4);
                }
                if (d > reach + 27 && got >= want) break;
            }
            // El borde: burbujas enteras cuyo centro ha quedado dentro
            bool Rim(int x, int y)
            {
                int gx = x / FoamSize, gy = y / FoamSize;
                for (int j = gy - 2; j <= gy + 2; j++)
                    for (int i = gx - 2; i <= gx + 2; i++)
                    {
                        FoamBubble(i, j, out int bx, out int by, out int br, out _); int a = x - bx, b = y - by;
                        if (a * a + b * b > br * br + br / 2 || bx < cx - R || bx > cx + R || by < cy - R || by > cy + R) continue;
                        int c = dist[At(bx, by)]; if (c != 0 && c <= reach - 9) return true;
                    }
                return false;
            }
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int d = dist[At(x, y)]; if (d == 0 || d > reach + 24) continue;
                    if (d > reach - 15 && reach > 20 && !Rim(x, y)) continue;
                    int idx = y * textureWidth + x;
                    if (IsSolidPixel(pixels[idx])) continue;
                    pixels[idx] = FoamPixel(x, y);
                    Built(x, y);
                }
            MarkSolidChanged(x0, y0, x1, y1);
            AnchorBuilt();   // 0.50: la espuma no se desploma
            dirty = true;
        }

        /// <summary>0.99.7 — Lava apagada con agua: una casilla (4×4 px) de roca negra con vetas.</summary>
        public void FillLavaRock(int waterCell)
        {
            if (pixels == null || waterCell < 0) return;
            FlushPending();
            int cols = textureWidth / WaterCell, x0 = waterCell % cols * WaterCell, y0 = waterCell / cols * WaterCell;
            for (int y = y0; y < y0 + WaterCell && y < textureHeight; y++)
                for (int x = x0; x < x0 + WaterCell; x++)
                {
                    int i = y * textureWidth + x;
                    if (IsSolidPixel(pixels[i])) continue;
                    int h = ((x / 3 * 73856093) ^ (y / 2 * 19349663)) & 15, v = 38 + h * 2 + (y == y0 + WaterCell - 1 ? 16 : 0);
                    pixels[i] = h == 3 ? new Color32(104, 44, 30, 255) : new Color32((byte)(v + 6), (byte)v, (byte)(v + 4), 255);
                    Built(x, y);
                }
            MarkSolidChanged(x0, y0, Mathf.Min(textureWidth - 1, x0 + WaterCell - 1), Mathf.Min(textureHeight - 1, y0 + WaterCell - 1));
            AnchorBuilt();
            dirty = true;
        }

        public static void FillFoamAll(Vector2 center, float worldR)
        {
            for (int i = s_all.Count - 1; i >= 0; i--)
                if (s_all[i] != null) s_all[i].FillFoam(center, worldR);
        }
    }
}
