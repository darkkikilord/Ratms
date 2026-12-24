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
        private static Color32 FoamPixel(int x, int y, Color32 light, Color32 mid, Color32 dark, Color32 hole)
        {
            const int S = 9;
            int gx = x / S, gy = y / S, best = int.MaxValue, second = int.MaxValue, bx = 0, by = 0, big = 0;
            for (int j = gy - 1; j <= gy + 1; j++)
                for (int i = gx - 1; i <= gx + 1; i++)
                {
                    int h = ((i * 73856093) ^ (j * 19349663)) & 0x7fffffff;
                    int cx = i * S + h % S, cy = j * S + h / 11 % S, rr = h / 131 % 14;
                    int d = (x - cx) * (x - cx) + (y - cy) * (y - cy) - rr;
                    if (d < best) { second = best; best = d; bx = x - cx; by = y - cy; big = rr; }
                    else if (d < second) second = d;
                }
            if (second - best < 4) return Color32.Lerp(mid, dark, 0.7f);   // la junta entre dos burbujas
            if (big == 13 && best < -4) return hole;                  // alguna ha reventado
            int l = by - bx;                                          // luz de arriba a la izquierda
            if (bx < 0 && by > 0 && l >= 4 && l <= 6 && best < 8) return new Color32(255, 252, 232, 255);
            return l > 2 ? light : l < -4 ? Color32.Lerp(mid, dark, 0.45f) : mid;
        }

        /// <summary>Bola de espuma de poliuretano (crema con burbujas) de radio <paramref name="worldR"/>.</summary>
        public void FillFoam(Vector2 center, float worldR)
        {
            if (pixels == null || worldR <= 0f) return;
            FlushPending();
            Vector3 lc = transform.InverseTransformPoint(center);
            int cx = Mathf.RoundToInt(lc.x * pixelsPerUnit), cy = Mathf.RoundToInt(lc.y * pixelsPerUnit);
            int r = Mathf.Max(1, Mathf.RoundToInt(worldR * pixelsPerUnit));
            int x0 = Mathf.Max(0, cx - r), x1 = Mathf.Min(textureWidth - 1, cx + r);
            int y0 = Mathf.Max(0, cy - r), y1 = Mathf.Min(textureHeight - 1, cy + r);
            var light = new Color32(244, 232, 178, 255);
            var mid = new Color32(228, 210, 146, 255);
            var dark = new Color32(190, 168, 108, 255);
            var hole = new Color32(170, 146, 90, 255);
            int r2 = r * r;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int dx = x - cx, dy = y - cy;
                    int d2 = dx * dx + dy * dy;
                    // borde irregular (grumos de espuma)
                    int wob = ((x * 73856093) ^ (y * 19349663)) & 7;
                    if (d2 > r2 + wob * r) continue;
                    int idx = y * textureWidth + x;
                    if (IsSolidPixel(pixels[idx])) continue;
                    pixels[idx] = FoamPixel(x, y, light, mid, dark, hole);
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
