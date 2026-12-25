using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — RATAS RARAS: dibuja las piezas de <see cref="RatBuild"/> (patas, brazos, cabezas y colas
    ///  de más, cuellos, ojos, orejas, dientes, rarezas...). Lo que le sobra es de OTRA rata, cosido por
    ///  el cirujano de la trinchera. Coordenadas: «diseño» = rejilla de 32; «px» = píxeles reales, Y hacia arriba.
    /// </summary>
    public partial class RatAppearance
    {
        // ============================================================
        //  MATERIALES LIBRES: cualquier color, con su sombra y su luz
        // ============================================================
        private const byte FreeBase = 64;
        private static readonly Color32[] freeD = new Color32[256], freeM = new Color32[256], freeL = new Color32[256];
        private static readonly Dictionary<string, byte> matNames = new()
        {
            ["ojo"] = Eye, ["pupila"] = Pupil, ["bigote"] = Whisker, ["diente"] = Teeth, ["cicatriz"] = Scar, ["calva"] = Mange, ["venda"] = Bandage,
            ["sangre"] = Blood, ["ceño"] = Brow, ["uña"] = Claw, ["equipo"] = Band, ["equipoD"] = BandD, ["F0"] = Fur, ["B0"] = Belly, ["P0"] = Pink, [""] = Empty,
        };
        private static byte nextFree = FreeBase;

        private static Color32 Hex(string h) => new((byte)Convert.ToInt32(h.Substring(1, 2), 16), (byte)Convert.ToInt32(h.Substring(3, 2), 16), (byte)Convert.ToInt32(h.Substring(5, 2), 16), 255);
        private static byte NewMat(string name, Color32 d, Color32 m, Color32 l)
        {
            if (nextFree >= 236 && name[0] == '#')
            {
                // 0.99.20: quedan pocos huecos: vale el color más parecido de los que ya hay (los últimos se guardan para partes cosidas de otras ratas)
                byte best = FreeBase; int near = int.MaxValue;
                for (byte i = FreeBase; i < nextFree; i++) { int r = freeM[i].r - m.r, g = freeM[i].g - m.g, b = freeM[i].b - m.b, e = r * r * 3 + g * g * 4 + b * b * 2; if (e < near) { near = e; best = i; } }
                return matNames[name] = best;
            }
            if (nextFree == 255) { Debug.LogError("[RatAppearance] Demasiados colores sueltos: " + name); return Metal; }
            freeD[nextFree] = d; freeM[nextFree] = m; freeL[nextFree] = l;
            matNames[name] = nextFree;
            return nextFree++;
        }
        /// <summary>Material por nombre («metal», «#c22a24»...). Los colores se dan de alta la primera vez.</summary>
        private static byte Mat(string n)
        {
            if (matNames.TryGetValue(n, out byte b)) return b;
            if (n[0] == '#') { var c = Hex(n); return NewMat(n, Darken(c, 0.28f), c, Lighten(c, 0.2f)); }
            var (d, m, l) = n switch
            {
                "madera" => ("#5e4024", "#805832", "#a4783e"), "hueso" => ("#dcd4ba", "#ded4ba", "#f6f0de"), "carne" => ("#84181a", "#ba2222", "#ec3630"),
                "tripa" => ("#9a3c3e", "#c8625e", "#e08a80"), "metal" => ("#6a6c74", "#8c8e96", "#c4c6cc"), "oro" => ("#a87c22", "#cea640", "#f6cc46"),
                "goma" => ("#22222a", "#33333d", "#50505c"), _ => ("#ff00ff", "#ff00ff", "#ff00ff"),
            };
            return NewMat(n, Hex(d), Hex(m), Hex(l));
        }

        /// <summary>Pelo (0), barriga (1) o piel (2) de la rata número <paramref name="k"/>: 0 = la suya; 1-5 = de otras.</summary>
        private static byte Graft(int k, int what)
        {
            if (k <= 0) return what == 0 ? Fur : what == 1 ? Belly : Pink;
            if (k >= DonorK) return Donor(k - DonorK, what);   // 1.0: la parte cosida de otra rata
            string n = "g" + k % GraftFurs.Length + what;
            if (matNames.TryGetValue(n, out byte b)) return b;
            var p = PaletteOf(new RatLook { fur = GraftFurs[k % GraftFurs.Length] });
            return what == 0 ? NewMat(n, p.furD, p.fur, p.furL) : what == 1 ? NewMat(n, p.bellyD, p.belly, p.belly) : NewMat(n, p.pinkD, p.pink, p.pink);
        }
        private static readonly RatLook.FurType[] GraftFurs = { RatLook.FurType.Canosa, RatLook.FurType.Gris, RatLook.FurType.Albina, RatLook.FurType.Negra, RatLook.FurType.Dorada, RatLook.FurType.Zombi };
        private static bool AnyFur(byte m) { if (m == Fur) return true; for (int k = 0; k < GraftFurs.Length; k++) if (matNames.TryGetValue("g" + k + "0", out byte b) && b == m) return true; return false; }

        // Dibujos a mano: una letra por color
        private static readonly Dictionary<char, string> Letter = new()
        {
            ['k'] = "ceño", ['K'] = "#140f10", ['r'] = "sangre", ['R'] = "#e2322a", ['d'] = "#860a10", ['w'] = "hueso", ['W'] = "#f6f0de", ['m'] = "#8c8e96", ['M'] = "#c4c6cc", ['n'] = "#5a5c64",
            ['o'] = "#805832", ['O'] = "#a4783e", ['p'] = "#5e4024", ['y'] = "#cea640", ['Y'] = "#f6cc46", ['z'] = "#8e6a20", ['g'] = "#6a7a48", ['G'] = "#8ea060", ['h'] = "#46522e",
            ['s'] = "#d49aa0", ['S'] = "#f0bcc0", ['t'] = "#a86a74", ['x'] = "#ebe4d2", ['X'] = "#fffaf0", ['f'] = "#ff8028", ['F'] = "#ffd45e", ['j'] = "#33333d", ['J'] = "#50505c",
            ['L'] = "#9ad04a", ['Q'] = "#d08a3a", ['i'] = "#23273a", ['I'] = "#3f4a70", ['c'] = "col", ['D'] = "colD", ['C'] = "colL",
        };

        // ============================================================
        //  EL LÁPIZ: dibuja en píxeles reales
        // ============================================================
        private sealed class Pen
        {
            public byte[] m; public sbyte[] s;
            public byte slot = CosOut, slot2 = CosOut2;   // «col» y «col2»: los colores elegidos para lo que se está dibujando

            private byte M(string n, ref int sh)
            {
                switch (n) { case "col": return slot; case "colD": sh = -1; return slot; case "colL": sh = 1; return slot; case "col2": return slot2; default: return Mat(n); }
            }
            public byte en(int x, int y) { int i = Cell(x, y); return i < 0 ? Empty : m[i]; }
            public void px(int x, int y, byte mat, int sh = 0, char o = ' ', byte[] only = null)
            {
                int i = Cell(x, y); if (i < 0) return;
                if (o == 'e' && m[i] != Empty || o == 's' && m[i] == Empty) return;
                if (only != null && Array.IndexOf(only, m[i]) < 0) return;
                m[i] = mat; s[i] = mat == Empty ? (sbyte)0 : (sbyte)sh;
            }
            public void px(int x, int y, string mat, int sh = 0, char o = ' ', byte[] only = null) { byte b = M(mat, ref sh); px(x, y, b, sh, o, only); }
            public void caja(int x, int y, int w, int h, byte mat, int sh = 0, char o = ' ') { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) px(x + i, y + j, mat, sh, o); }
            public void caja(int x, int y, int w, int h, string mat, int sh = 0, char o = ' ') { byte b = M(mat, ref sh); caja(x, y, w, h, b, sh, o); }
            public void elipse(float cx, float cy, float rx, float ry, byte mat, char o = ' ', Func<float, float, bool> cut = null)
            {
                cx *= K; cy *= K; rx *= K; ry *= K;
                for (int y = Mathf.FloorToInt(cy - ry - 1); y <= cy + ry + 1; y++)
                    for (int x = Mathf.FloorToInt(cx - rx - 1); x <= cx + rx + 1; x++)
                    {
                        float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry, d = nx * nx + ny * ny;
                        if (d > 1f || cut != null && !cut(nx, ny)) continue;
                        float l = -nx * 0.6f + ny * 0.8f;
                        px(x, y, mat, l > 0.45f && d > 0.25f ? 1 : l < -0.35f && d > 0.35f ? -1 : 0, o);
                    }
            }
            public void elipse(float cx, float cy, float rx, float ry, string mat, char o = ' ', Func<float, float, bool> cut = null) { int z = 0; elipse(cx, cy, rx, ry, M(mat, ref z), o, cut); }
            public void punto(float cx, float cy, float r, string mat, char o = ' ') => elipse(cx, cy, Mathf.Max(0.5f, r), Mathf.Max(0.5f, r), mat, o);
            public void punto(float cx, float cy, float r, byte mat, char o = ' ') => elipse(cx, cy, Mathf.Max(0.5f, r), Mathf.Max(0.5f, r), mat, o);
            public void raya(int x0, int y0, int x1, int y1, byte mat, int sh = 0, int g = 1, char o = ' ')
            {
                int n = Mathf.Max(1, Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
                for (int i = 0; i <= n; i++) caja(R(x0 + (x1 - x0) * i / (float)n), R(y0 + (y1 - y0) * i / (float)n), g, g, mat, sh, o);
            }
            public void raya(int x0, int y0, int x1, int y1, string mat, int sh = 0, int g = 1, char o = ' ') { byte b = M(mat, ref sh); raya(x0, y0, x1, y1, b, sh, g, o); }
            public void tubo(float x0, float y0, float x1, float y1, float r0, float r1, byte mat)
            {
                int n = Mathf.CeilToInt(Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) * 1.5f) + 1;
                for (int i = 0; i <= n; i++) { float q = i / (float)n; punto(x0 + (x1 - x0) * q, y0 + (y1 - y0) * q, r0 + (r1 - r0) * q, mat); }
            }
            public void tubo(float x0, float y0, float x1, float y1, float r0, float r1, string mat) { int z = 0; tubo(x0, y0, x1, y1, r0, r1, M(mat, ref z)); }
            /// <summary>Dibujo a mano: filas de arriba abajo; la última apoya en y. «swap»: cambia letras («Es» → la E por la s).</summary>
            public void dib(int x, int y, string rows, char o = ' ', byte[] only = null)
            {
                var f = rows.Split('/');
                for (int j = 0; j < f.Length; j++)
                    for (int i = 0; i < f[j].Length; i++)
                    {
                        char c = f[j][i];
                        if (c != '.' && c != ' ') px(x + i, y + f.Length - 1 - j, Letter[c], 0, o, only);
                    }
            }
            public void chorro(int x, int y, int n, char o = 's') { for (int k = 0; k < n; k++) px(x, y - k, Blood, k == n - 1 ? 1 : -1, o); }
            public void mancha(int x, int y, char o = 's') { caja(x, y, 2, 2, Blood, 0, o); px(x, y + 1, Blood, 1, o); px(x + 2, y, Blood, -1, o); }
            public void costura(int x, int y, int n, bool vert = false)
            {
                for (int i = 0; i < n; i++)
                {
                    int X = vert ? x : x + i, Y = vert ? y + i : y;
                    px(X, Y, Scar, 0, 's');
                    if (i % 2 == 1) { px(X + (vert ? 1 : 0), Y + (vert ? 0 : 1), Brow, 0, 's'); px(X - (vert ? 1 : 0), Y - (vert ? 0 : 1), Brow, 0, 's'); }
                }
            }
        }
        private static int R(float v) => Mathf.FloorToInt(v + 0.5f);
        private static float Azar(int a, int b = 0) { unchecked { uint n = (uint)(a * 374761393 + b * 668265263 + 97); n = (n ^ (n >> 13)) * 1274126177u; return ((n ^ (n >> 16)) & 0xFFFF) / 65536f; } }

        // ============================================================
        //  MEDIDAS
        // ============================================================
        /// <summary>Las medidas de una rata con todo puesto: cuerpo, proporciones y piezas.</summary>
        private static Anat BodyOf(RatLook look, RatStyle st) => Mutate(Proportions(AnatomyOf(look.body), st), st.build);

        private static Anat Mutate(Anat q, RatBuild b)
        {
            if (b.IsNone) return q;
            var a = q;
            float hd = b.head * 0.5f, be = b.belly * 0.5f;
            a.hrx = Mathf.Max(2.6f, q.hrx + hd); a.hry = Mathf.Max(2.2f, q.hry + hd * 0.85f);
            a.brx = Mathf.Max(2.4f, q.brx + b.wide * 0.5f); a.bry = Mathf.Max(2.8f, q.bry + b.tall * 0.5f);
            a.legH = Mathf.Max(1, q.legH + b.legLen);
            a.snoutLen = Mathf.Max(1.6f, q.snoutLen + b.snout * 0.5f);
            float dl = a.legH - q.legH, dt = a.bry - q.bry, dx = a.brx - q.brx;
            a.by += dl + dt; a.hy += dl + dt * 1.8f + b.neck + hd * 0.7f;
            a.hx += Mathf.Max(0f, dx * 0.55f) + b.neck * 0.12f;
            a.armX += dx * 0.9f; a.armY += dl + dt; a.tailX -= dx * 0.8f; a.tailY += dl;
            a.belRx = Mathf.Max(1f, q.belRx + dx * 0.7f + be); a.belRy = Mathf.Max(1f, q.belRy + dt * 0.8f + be);
            int legs = Mathf.RoundToInt(Mathf.Max(0f, dx * 0.7f));
            a.backLegX -= legs; a.frontLegX += legs;
            a.brx += be * 0.5f; a.armX += be * 0.5f;
            return a;
        }

        // ============================================================
        //  PATAS, BRAZOS Y COLAS
        // ============================================================
        /// <summary>Una pata en <paramref name="x"/> (diseño). z = 0 la de más atrás, 1 la de delante; k = de qué rata es.</summary>
        private static void LegB(Pen l, float x, int pie, int sube, Anat a, byte type, int k, int s, float z)
        {
            byte F = Graft(k, 0), P = Graft(k, 2);
            float X = x + pie / 2; int y = 2 + sube, h = a.legH;
            void Thigh(float x0, float y0, float w, float hh, byte m) => l.caja(Hi(x0), Hi(y0), Hi(x0 + w) - Hi(x0), Mathf.Max(1, Hi(y0 + hh) - Hi(y0)), m, s);
            switch (type)
            {
                case RatBuild.LegPeg:
                    Thigh(X, y + 1, 2, Mathf.Max(1, h - 1), F); l.caja(Hi(X + 0.5f), Hi(1f + sube), 2, Hi(y + 1) - Hi(1 + sube), "madera", s); l.caja(Hi(X) - 1, Hi(y + 1), 5, 1, Brow); return;
                case RatBuild.LegChicken:
                {
                    int c = Hi(X + 0.7f), b = Hi(1f + sube), t = Hi((float)(y + h));
                    Thigh(X, y + h - 1.4f, 2, 1.6f, F); l.caja(c, b, 1, t - b, "#e0962e", s); l.caja(c + 1, b, 1, Mathf.Max(1, t - b - 1), "#e0962e", -1); l.caja(c - 2, b, 8, 1, "#e0962e", s); l.px(c + 5, b + 1, "#e0962e"); l.px(c + 2, b + 1, "#e0962e"); return;
                }
                case RatBuild.LegSpider:
                {
                    int b = Hi(1f + sube), top = Hi((float)(y + h)) - 1, c = Hi(X + 1f); float d = (z - 0.5f) * 2f;
                    int kn = c + R(d * 6 + (d < 0 ? -2 : 2)), t2 = top + 7 - R(Mathf.Abs(d) * 3), e = c + R(d * 13 + (d < 0 ? -3 : 3) + pie);
                    l.raya(c, top, kn, t2, "#4a3640", s, 2); l.raya(kn, t2, e, b, "#4a3640", s); l.px(kn, t2 + 2, "#8a6474"); l.px(e + 1, b, Claw); return;
                }
                case RatBuild.LegGoat:
                    Thigh(X, y, 2, h, F); l.caja(Hi(X) - 1, Hi(y) + 2, 5, 2, F, 1); l.caja(Hi(X), Hi(1 + sube), 5, 2, Brow); l.px(Hi(X) + 2, Hi(1 + sube), Empty); return;
                case RatBuild.LegWheel:
                {
                    Thigh(X, y + 1.5f, 2, Mathf.Max(1, h - 1), Mat("metal")); l.punto(X + 1f, y + 0.9f, 2.3f, "goma"); l.punto(X + 1f, y + 0.9f, 1f, "metal");
                    int q = (R(z * 9f + pie) & 1); l.px(Hi(X + 1f) + q, Hi(y + 0.9f), Brow); return;
                }
                case RatBuild.LegTentacle:
                {
                    int top = Hi((float)(y + h)), b = Hi(1f + sube);
                    for (int i = 0; i <= top - b; i++) { float q = 1f - i / (float)Mathf.Max(1, top - b); int u = Hi(X + 0.6f) + R(Mathf.Sin(i * 0.7f + z * 5f + pie * 0.6f) * 1.3f); l.caja(u, b + i, q > 0.7f ? 2 : 3, 1, "#8a5a9a", s); if (i % 3 == 1) l.px(u + 2, b + i, "#e0b0d8"); }
                    l.caja(Hi(X) + 1, b, 5, 1, "#8a5a9a", s); l.px(Hi(X) + 6, b + 1, "#8a5a9a", 1); return;
                }
                case RatBuild.LegSpring:
                {
                    int top = Hi((float)(y + h)), b = Hi(1f + sube), c = Hi(X);
                    for (int i = 0; i <= top - b; i++) { int u = (i % 4) switch { 0 => 0, 1 => 1, 2 => 2, _ => 1 }; l.caja(c + u, b + i, 2, 1, "metal", i % 4 == 2 ? 1 : i % 4 == 0 ? -1 : 0); }
                    l.caja(c - 1, b, 6, 1, "metal", -1); return;
                }
            }
            l.caja(Hi(X), Hi(y), Hi(X + 2) - Hi(X), Hi(y + h) - Hi(y), F, s);
            l.elipse(x + 1.5f + pie, 1.6f + sube, 2.6f, 1.2f, P);
            int ux = Hi(x + 1.5f + pie + 2.3f), uy = Hi(1 + sube);
            l.px(ux, uy, Claw, s); l.px(ux - 2, uy, Claw, s); l.px(ux - 1, uy, P, -1); l.px(ux - 3, uy, P, -1);
        }

        /// <summary>Un brazo (con su mano) desde el hombro. Largo en unidades de diseño.</summary>
        private static void ArmB(Pen l, float x, float y, float r, byte type, int k, float len)
        {
            byte F = Graft(k, 0), P = Graft(k, 2); float X = x + len;
            if (type == RatBuild.HandStump)
            {
                l.elipse(x - 1.2f, y + 0.4f, 1.9f, 1.5f, Bandage); int a = Hi(x), b = Hi(y);
                l.caja(a, b - 1, 1, 4, "carne"); l.caja(a + 1, b, 2, 2, "hueso", 1); l.px(a + 3, b + 1, "hueso"); l.px(a + 1, b - 1, Blood); l.chorro(a, b - 2, 6, ' '); return;
            }
            if (type == RatBuild.HandTentacle)
            {
                for (int i = 0; i < 20; i++) { float q = i / 19f, a = x - 1f + q * (r * 2f + 5f + len), b = y + Mathf.Sin(q * 5.5f) * 1.8f - q; l.punto(a, b, 1.5f - q * 0.9f, "#8a5a9a"); if (i % 4 == 2) l.px(Hi(a), Hi(b - 1f), "#e0b0d8"); }
                return;
            }
            if (type == RatBuild.HandBone)
            {
                int a = Hi(x), b = Hi(y), e = Hi(X + r * 1.6f);
                l.elipse(x - 0.8f, y + 0.2f, 1.7f, 1.4f, F); l.px(a + 1, b + 1, Blood); l.px(a + 1, b - 1, Blood, -1);
                l.caja(a + 1, b, Mathf.Max(2, e - a - 1), 2, "hueso"); l.caja(a + 1, b + 1, Mathf.Max(2, e - a - 1), 1, "hueso", 1);
                for (int i = 0; i < 3; i++) l.raya(e, b + i, e + 3, b - 1 + i * 2 - 1, "hueso", i == 0 ? -1 : 1);
                return;
            }
            if (len > 0.5f) l.tubo(x, y, X, y, r * 0.7f, r * 0.6f, F);
            l.elipse(X, y, r, r * 0.7f, F);
            int u = Hi(X + r), v = Hi(y);
            if (type == RatBuild.HandHook) { l.caja(u - 1, v - 1, 2, 3, "oro"); l.dib(u + 1, v - 5, "MM../..M./...M/...M/m..m/.mm."); return; }
            if (type == RatBuild.HandClaw) { l.dib(u - 1, v - 3, "..rRR.../.rRRr.R./rRRr..RR/rRR..rRR/rRRrrRR./.drRRr../..ddd..."); return; }
            l.punto(X + r, y, r * 0.5f, P); int c = Hi(X + r * 1.5f);
            l.px(c, v + 1, Claw); l.px(c + 1, v - 1, Claw); l.px(c, v, P, -1);
        }

        /// <summary>Una cola. Devuelve la punta (diseño).</summary>
        private static Vector2 TailB(Pen l, Anat a, RatBuild b, float len, int bob, float ang, int k, float sway)
        {
            float n = Mathf.Max(0f, (1f + b.tailLen * 0.1f) * len), g = (a.naked ? 0.5f : 0.9f) + b.tailThick * 0.5f * 0.35f, x = a.tailX, y = a.tailY + bob;
            byte P = Graft(k, 2);
            if (n < 0.05f) { l.punto(a.tailX - 0.5f, y, 0.8f, Scar); return new Vector2(x, y); }
            float seg = Mathf.Max(1f, n);
            for (float t = 0f; t <= 1.0001f; t += 0.02f / seg)
            {
                x = a.tailX - 9f * n * t;
                y = a.tailY + bob + (4f + 9f * ang) * n * t * t + sway * Mathf.Sin(t * 3f) + (t > 0.55f && n > 0.6f ? 1.2f : 0f);
                l.punto(x, y, t < 0.3f ? g : Mathf.Max(0.55f, g * (1f - t * 0.62f) * 0.78f), (int)(t * 14f * seg) % 3 == 0 ? Scar : P);
            }
            int u = Hi(x), v = Hi(y);
            switch (b.tailTip)
            {
                case RatBuild.TipSting: l.punto(x - 0.6f, y + 0.6f, 1.7f, "#8a3a2e"); l.dib(u - 4, v + 2, "W../wW./.wW"); break;
                case RatBuild.TipMace: l.punto(x - 0.8f, y + 0.4f, 2.3f, "metal"); foreach (var (i, j) in new[] { (-6, 1), (-1, 5), (-1, -4), (3, 2), (-5, 5), (-5, -3) }) l.px(u + i, v + j, "metal", 1); break;
                case RatBuild.TipHand: l.dib(u - 6, v - 1, ".s.s.s/.s.s.s/.ssssS/s.ssss/.sssst/..stt."); break;
                case RatBuild.TipEye: l.punto(x - 0.6f, y + 0.6f, 2.4f, Eye); l.caja(u - 3, v, 3, 3, Pupil); l.px(u - 2, v + 1, Brow); l.px(u + 1, v + 2, Blood, 1); break;
                case RatBuild.TipSnake: l.elipse(x - 1.2f, y + 0.8f, 2.6f, 1.7f, "#6f9a3a"); l.px(u - 2, v + 2, "#ffd45e"); l.px(u - 3, v + 2, Brow); l.px(u - 6, v, "#e2322a"); l.px(u - 7, v + 1, "#e2322a"); l.px(u - 7, v - 1, "#e2322a"); l.px(u - 4, v - 1, "hueso", 1); break;
            }
            return new Vector2(x, y);
        }

        // ============================================================
        //  CABEZA: ojos, orejas, dientes, nariz y rarezas
        // ============================================================
        private static void Visor(Pen l, int x, int y, bool thick, int up)
        {
            for (int k = thick ? -5 : -2; k <= (thick ? 8 : 5); k++) l.caja(x + k, y + 3 + up - Mathf.FloorToInt((k + 2) * 0.3f), 1, thick ? 4 : 2, Brow, 0, k < 0 ? 's' : ' ');
        }

        /// <summary>Ojo especial. x, y = esquina de abajo a la izquierda, en píxeles reales.</summary>
        private static void EyeB(Pen l, int x, int y, byte type, bool blink, bool hurt)
        {
            switch (type)
            {
                case RatBuild.EyeEmpty:
                    l.caja(x - 1, y - 1, 5, 5, Brow); l.caja(x - 2, y, 7, 3, Brow); l.px(x + 1, y, "carne", 1);
                    for (int k = 0; k < 6; k++) l.px(x + (k > 2 ? 1 : 0), y - 2 - k, Blood, k == 5 ? 1 : k > 0 ? -1 : 0, 's');
                    Visor(l, x, y, false, 1); return;
                case RatBuild.EyeButton: l.dib(x - 2, y - 2, ".kkkk./kJJJJk/kJXKJk/kJKXJk/kjjjjk/.kkkk."); Visor(l, x, y, false, 2); return;
                case RatBuild.EyeCyclops:
                {
                    float cx = (x + 0.5f) / K, cy = (y + 2) / K;
                    l.elipse(cx, cy, 4.2f, 3.9f, Brow);
                    if (blink || hurt) { l.elipse(cx, cy, 3.4f, 3.1f, Fur); l.raya(x - 4, y + 2, x + 5, y + 1, Brow, 0, 1); }
                    else
                    {
                        l.elipse(cx, cy, 3.4f, 3.1f, Eye); l.caja(x + 1, y + 1, 4, 4, Pupil); l.caja(x + 2, y + 2, 2, 2, Brow); l.px(x + 2, y + 4, "#fffaf0");
                        l.raya(x - 4, y + 1, x - 2, y + 2, Blood, 1); l.px(x - 1, y - 2, Blood, 1);
                    }
                    Visor(l, x, y, true, 3); return;
                }
                case RatBuild.EyeSleepy: l.caja(x, y, 3, 1, blink ? Brow : Eye); l.px(x + 2, y, Pupil); l.caja(x - 1, y + 1, 5, 2, Brow); l.caja(x, y - 2, 3, 1, Scar); return;
                case RatBuild.EyeSnake:
                    if (blink || hurt) l.caja(x - 1, y + 1, 5, 1, Brow);
                    else { l.caja(x - 1, y, 5, 3, "#f0d23c"); l.px(x - 1, y + 2, Brow); l.px(x + 3, y, "#f0d23c", -1); l.caja(x + 1, y, 1, 3, Brow); }
                    Visor(l, x, y, false, 0); return;
            }
        }

        private static void EarB(Pen l, Anat a, float hx, float hy, byte type, float size, int k)
        {
            byte F = Graft(k, 0), P = Graft(k, 2); float er = a.hrx * 0.57f * size, x = hx - a.hrx * 0.87f, y = hy + a.hry * 0.9f;
            switch (type)
            {
                case RatBuild.EarRabbit: l.elipse(x - 1.6f, y + er * 1.3f, er * 0.6f, er * 2.1f, F); l.elipse(x + 1f, y + er * 1.5f, er * 0.62f, er * 2.3f, F); l.elipse(x + 1.1f, y + er * 1.4f, er * 0.28f, er * 1.6f, P); return;
                case RatBuild.EarElephant: l.elipse(x - er * 0.7f, y - er * 0.7f, er * 1.5f, er * 1.8f, F); l.elipse(x - er * 0.6f, y - er * 0.7f, er, er * 1.3f, P); l.raya(Hi(x - er * 1.2f), Hi(y), Hi(x - er * 0.9f), Hi(y - er * 1.6f), P, -1); return;
                case RatBuild.EarCat:
                    foreach (var (dx, s) in new[] { (3.4f, -1), (0f, 0) })
                    {
                        int h = R(er * 3f), w = R(er * 2.6f), bx = Hi(x + dx), by = Hi(y - er * 0.4f);
                        for (int j = 0; j < h; j++) { int half = Mathf.Max(0, R((1f - j / (float)h) * w * 0.5f)); l.caja(bx - half, by + j, half * 2 + 1, 1, F, s); if (half > 1 && j < h - 2) l.caja(bx - half + 2, by + j, Mathf.Max(1, half * 2 - 3), 1, P, s); }
                    }
                    return;
                case RatBuild.EarPig: l.elipse(x + 0.4f, y + er * 0.2f, er * 0.9f, er * 0.8f, F); l.elipse(x + 1.6f, y - er * 0.4f, er * 0.55f, er * 0.75f, P); l.px(Hi(x + 1.6f), Hi(y - er), P, -1); return;
            }
            l.elipse(x, y, er, er, F); l.elipse(x + 0.1f, y - 0.1f, er * 0.52f, er * 0.52f, P);
        }

        private static void TeethB(Pen l, byte type, int x0, int x1, int tx, int ty)
        {
            void Tooth(int x, int w, int h, byte m) { l.caja(x, ty - h + 1, w, h, m); l.caja(x, ty, w, 1, m, -1); }
            switch (type)
            {
                case RatBuild.TeethBuck: Tooth(x1 - 4, 2, 7, Teeth); Tooth(x1 - 2, 2, 6, Teeth); l.px(x1 - 3, ty - 3, Brow); break;
                case RatBuild.TeethFangs: Tooth(x0 + 1, 2, 5, Teeth); l.px(x0 + 1, ty - 5, Teeth); Tooth(x1 - 3, 2, 5, Teeth); l.px(x1 - 3, ty - 5, Teeth); l.px(x0 + 1, ty - 6, Blood, 1); break;
                case RatBuild.TeethPiranha: for (int x = x0; x < x1; x++) { bool e = (x - x0) % 2 == 0; l.px(x, ty, "hueso", 1); l.px(x, ty - 1, e ? Mat("hueso") : Brow); if (e) l.px(x, ty - 2, Brow); else l.px(x, ty - 2, "hueso", -1); l.px(x, ty - 3, Fur, -1); } break;
                case RatBuild.TeethGold: Tooth(tx, 2, 4, Mat("oro")); l.caja(tx, ty - 3, 2, 3, "oro", 1); l.caja(tx + 2, ty - 1, 2, 2, "oro"); l.px(tx, ty - 1, "#fffaf0"); break;
                case RatBuild.TeethSabre: for (int k = 0; k < 11; k++) { l.caja(x1 - 4 - k * k / 30, ty - k, k < 7 ? 2 : 1, 1, "hueso", k == 0 ? -1 : 1); if (k < 9) l.px(x0 + 2 - k * k / 30, ty - k, "hueso", -1); } break;
                case RatBuild.TeethBraces: for (int x = x0 + 1; x < x1; x++) { l.caja(x, ty - 2, 1, 3, Teeth, (x - x0) % 3 == 0 ? -1 : 0); l.px(x, ty - 1, "metal", (x - x0) % 2 == 0 ? 1 : -1); } break;
            }
        }

        private static void NoseB(Pen l, byte type, float noseX, float hy, float t)
        {
            int x = Hi(noseX), y = Hi(hy - 0.8f);
            switch (type)
            {
                case RatBuild.NosePig: l.elipse(noseX, hy - 0.8f, 1.5f, 2f, Pink); l.caja(x, y + 1, 1, 2, Brow); l.caja(x, y - 2, 1, 2, Brow); break;
                case RatBuild.NoseClown: l.punto(noseX + 0.4f, hy - 0.6f, 2.1f, "#d8242a"); l.px(x - 1, y + 2, "#fffaf0"); break;
                case RatBuild.NoseTrunk:
                {
                    float u = noseX - 1f, v = hy - 0.8f;
                    for (int k = 0; k < 16; k++) { float q = k / 15f; u += 0.55f * (1f - q * 1.3f); v -= 0.62f * (1f - Mathf.Abs(q - 0.5f)) * (q > 0.85f ? -0.6f : 1f); l.punto(u + Mathf.Sin(t + q * 3f) * q * 0.5f, v, 1.7f - q * 0.6f, Fur); if (k % 3 == 1) l.px(Hi(u) - 1, Hi(v), Fur, -1); }
                    l.punto(u, v, 0.9f, Pink); break;
                }
                case RatBuild.NoseSkull: l.elipse(noseX - 0.6f, hy - 0.8f, 1.8f, 1.5f, Mat("hueso")); l.caja(x - 1, y - 1, 1, 3, Brow); l.px(x, y - 1, Brow); l.px(x - 4, y, Blood); l.px(x - 3, y - 2, Blood, -1); break;
            }
        }

        private static void ExtraEyes(Pen l, int x, int y, int n)
        {
            var at = new[] { (-6, 1), (5, -4), (-1, 8), (-8, 6), (-4, -5) };
            for (int i = 0; i < Mathf.Min(n, at.Length); i++)
            {
                var (u, v) = at[i];
                l.caja(x + u - 1, y + v - 1, 5, 4, Brow, 0, 's'); l.caja(x + u, y + v, 3, 2, Eye, 0, 's'); l.px(x + u + 2, y + v, Pupil, 0, 's'); l.px(x + u + 2, y + v + 1, Pupil, 0, 's');
            }
        }

        /// <summary>Rarezas de la cabeza que van debajo del gorro.</summary>
        private static void HeadOdds(Pen l, RatBuild b, Anat a, float hx, float hy, int ex, int ey, float t)
        {
            int cx = Hi(hx), top = Hi(hy + a.hry);
            if (b.Has(RatBuild.OddStalks))
                for (int k = 0; k < Mathf.Max(2, b.eyes + 1); k++)
                {
                    int c = ex - 5 + k * 6 + R(Mathf.Sin(t + k * 2f)), y = ey + 13 + k % 2 * 4;
                    l.raya(ex - 3 + k * 3, ey + 3, c, y, Fur, 0, 2); l.punto((c + 1) / K, (y + 2) / K, 2.3f, Brow); l.punto((c + 1) / K, (y + 2) / K, 1.7f, Eye); l.caja(c + 1, y + 1, 2, 2, Pupil);
                }
            if (b.Has(RatBuild.OddHorns))
                foreach (var (u, w) in new[] { (-2, 0), (5, 1) })
                    for (int k = 0; k < 8; k++) l.caja(cx + u + R(k * k / 14f), top - 2 - w + k, k < 3 ? 3 : k < 6 ? 2 : 1, 1, "hueso", k % 3 == 0 ? -1 : 0);
            if (b.Has(RatBuild.OddUnicorn))
                for (int k = 0; k < 14; k++) l.caja(cx + 4 + k * 2 / 3, top - 3 + k, k < 5 ? 3 : k < 10 ? 2 : 1, 1, k % 4 < 2 ? "#f6d8ec" : "#c890d8", k % 4 == 0 ? 1 : 0);
            if (b.Has(RatBuild.OddBrains))
            {
                l.caja(cx - 6, top - 3, 13, 2, Blood); l.elipse(hx + 0.2f, hy + a.hry * 0.75f, a.hrx * 0.8f, 2.6f, "tripa", ' ', (u, v) => v > -0.2f);
                foreach (var (u, v, w) in new[] { (-4, 0, 3), (0, 1, 4), (-2, -1, 3), (3, -1, 2) }) l.caja(cx + u, top + v, w, 1, "tripa", -1);
                foreach (var (u, n) in new[] { (-5, 6), (4, 5), (7, 3) }) l.chorro(cx + u, top - 4, n);
            }
        }

        /// <summary>Cabeza de MÁS, de otra rata, con su costura en el cuello.</summary>
        private static void SpareHead(Pen l, Anat a, RatBuild b, float X, float Y, int k, float bx, float by, bool hurt)
        {
            int g = b.ownParts ? 0 : k; byte F = Graft(g, 0), B = Graft(g, 1), P = Graft(g, 2);
            l.tubo(bx - k, by + a.bry * 0.4f, X, Y - 1f, 3f, 2.6f, F);
            EarB(l, a, X, Y, b.earType, 1f + b.earSize * 0.1f, g);
            float snx = X + a.hrx * 0.93f, nx = snx + a.snoutLen - 0.2f;
            l.elipse(X, Y, a.hrx, a.hry, F); l.elipse(snx, Y - 1.2f, a.snoutLen, a.snoutRy, F); l.elipse(snx + 0.4f, Y - 1.2f - a.snoutRy * 0.55f, a.snoutLen * 0.63f, 1f, B); l.punto(nx, Y - 0.8f, 1.1f, P);
            int y = Hi(Y - 1.2f - a.snoutRy + 0.15f), x0 = Hi(snx - 1.6f), x1 = Hi(nx - 0.6f), ab = hurt ? 3 : 0;
            for (int x = x0; x <= x1; x++) { l.px(x, y, Brow); for (int i = 1; i <= ab && x < x1 - 1; i++) l.px(x, y - i, i == ab ? Mat("carne") : Brow, -1); if (x < x1 - 1) l.px(x, y - 1 - ab, F, -1); }
            int tx = Hi(Mathf.RoundToInt(snx + 1f)), ty = Hi(Mathf.RoundToInt(Y - 1.3f - a.snoutRy)) + 1;
            if (b.teeth == RatBuild.TeethNormal) { l.caja(tx, ty - 3, 2, 4, Teeth); l.caja(tx + 2, ty - 1, 2, 2, Teeth, -1); } else TeethB(l, b.teeth, x0, x1, tx, ty);
            int ex = Hi(Mathf.RoundToInt(X + 2f)), ey = Hi(Mathf.RoundToInt(Y - 0.2f));
            if (k == 1 || hurt)   // la loca
            {
                l.caja(ex - 2, ey - 2, 7, 9, Brow); l.caja(ex - 3, ey - 1, 9, 7, Brow); l.caja(ex - 1, ey - 1, 5, 7, Eye); l.caja(ex - 2, ey, 7, 5, Eye); l.caja(ex + 1, ey + 2, 2, 2, Pupil);
                l.px(ex - 2, ey + 1, Blood); l.px(ex + 3, ey + 4, Blood, 1); Visor(l, ex, ey, false, 4);
            }
            else EyeB(l, ex, ey, RatBuild.EyeSleepy, false, false);
            if (!b.ownParts) l.costura(Hi(X) - 4, Hi(Y - a.hry) - 2, 8);
        }

        // ============================================================
        //  CUERPO: rarezas y piel
        // ============================================================
        private static void BrokenWings(Pen l, Anat a, float by, float t)
        {
            int u = Hi(a.bx - a.brx) + 3, v = Hi(by + a.bry * 0.3f) + R(Mathf.Sin(t) * 1.5f);
            l.dib(u - 15, v - 4, "kkk........../kJJkk......../.kjJJkk....../.kjjJJJkk..../..kjjkjJJkk../..kjk.kjjJJkk/...k...kjjjJJ/........kjjjj/.........k.kj/............k");
        }

        private static void BodyOdds(Pen l, RatBuild b, Anat a, float by)
        {
            if (b.Has(RatBuild.OddHump)) { l.elipse(a.bx - a.brx * 0.55f, by + a.bry * 0.6f, 4.4f, 4f, Fur); l.elipse(a.bx - a.brx * 0.8f, by + a.bry * 0.3f, 2.2f, 2f, Pink); }
            if (b.Has(RatBuild.OddFin)) { int u = Hi(a.bx - a.brx * 0.35f), v = Hi(by + a.bry * 0.75f); for (int k = 0; k < 11; k++) l.caja(u - 4 - k * k / 16, v + k, Mathf.Max(1, 9 - k + k * k / 22), 1, "#6f7f92", k > 7 ? 1 : k % 4 == 0 ? -1 : 0); }
            if (b.Has(RatBuild.OddSpikes))
                for (int k = 0; k < 9; k++) { float w = 1.75f + k * 0.24f; int u = Hi(a.bx + Mathf.Cos(w) * a.brx), v = Hi(by + Mathf.Sin(w) * a.bry); for (int i = 0; i < 6; i++) l.px(u + R(Mathf.Cos(w) * i), v + R(Mathf.Sin(w) * i), "hueso", i > 3 ? 1 : -1); }
        }

        private static void SkinMark(Pen l, byte mark, Anat a, float by)
        {
            switch (mark)
            {
                case RatBuild.MarkPatches:
                    foreach (var (u, v, w, h, k) in new[] { (-0.75f, 0.2f, 5, 5, 2), (-0.1f, 0.55f, 5, 4, 3), (-0.5f, -0.55f, 6, 4, 1) })
                    {
                        int x = Hi(a.bx + u * a.brx), y = Hi(by + v * a.bry); l.caja(x, y, w, h, Graft(k, 0), 0, 's');
                        for (int i = 0; i < w; i += 2) { l.px(x + i, y - 1, Brow, 0, 's'); l.px(x + i, y + h, Brow, 0, 's'); }
                        for (int i = 0; i < h; i += 2) { l.px(x - 1, y + i, Brow, 0, 's'); l.px(x + w, y + i, Brow, 0, 's'); }
                    }
                    break;
                case RatBuild.MarkRibs:
                {
                    int x = Hi(a.bx + a.bdx), y = Hi(by + a.bdy), h = R(a.belRy * 1.3f);
                    l.elipse(a.bx + a.bdx, by + a.bdy, a.belRx, a.belRy, "carne", 's'); l.caja(x, y - h, 1, h * 2, "hueso", -1);
                    for (int k = -h + 1; k < h; k += 3) { l.raya(x - 3, y + k + 1, x, y + k, "hueso", 1); l.raya(x, y + k, x + 3, y + k + 1, "hueso", 1); }
                    break;
                }
                case RatBuild.MarkMould:
                {
                    int i = 0;
                    foreach (var (u, v) in new[] { (-0.8f, 0.5f), (-0.4f, 0.85f), (-0.75f, -0.1f), (0.1f, 0.8f) })
                    {
                        int x = Hi(a.bx + u * a.brx), y = Hi(by + v * a.bry); l.punto(x / K, y / K, 1.5f, "#7f9a4c", 's');
                        if (i < 3) l.dib(x - 2, y + 1, i % 2 == 1 ? ".rRr./rXrrX/..w../..w.." : ".rR./rrXr/.w.."); i++;
                    }
                    break;
                }
                case RatBuild.MarkScales:
                    for (int y = Hi(by - a.bry); y <= Hi(by + a.bry); y++)
                        for (int x = Hi(a.bx - a.brx) - 1; x <= Hi(a.bx + a.brx) + 1; x++)
                            if (l.en(x, y) == Fur && (y % 3 == 0 ? (x + (y / 3 & 1) * 2) % 4 != 0 : y % 3 == 1 && (x + (y / 3 & 1) * 2) % 4 == 0)) l.px(x, y, Fur, -1);
                    break;
            }
        }

        private static void StuckKnife(Pen l, Anat a, float by)
        {
            int x = Hi(a.bx - a.brx * 0.6f), y = Hi(by + a.bry * 0.5f);
            l.dib(x - 11, y - 1, ".oo........./oOOoYMm...../.pooYMMMm.../...pYnmMMr../......nnmr.."); l.chorro(x, y - 1, 4); l.chorro(x + 1, y - 5, 4);
        }
    }
}
