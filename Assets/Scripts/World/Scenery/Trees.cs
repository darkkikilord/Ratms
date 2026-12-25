using System;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>
    ///  0.99.21 — ÁRBOLES DISTINTOS. Antes era el mismo repetido por todo el fondo. Ahora hay nueve de campo
    ///  (alguno partido, quemado o con algo colgando) y varias palmeras de desierto.
    /// </summary>
    public static class Trees
    {
        public const int Kinds = 9;
        private static Color32 H(int c) => Pix.Hex(c);
        private static Color32 K(Color32 c, float k) => Pix.Mul(c, k);

        /// <summary>El orden en que salen: no se repite uno hasta haber visto casi todos.</summary>
        public static int[] Deal(System.Random r, int n)
        {
            var o = new int[n]; var bag = new System.Collections.Generic.List<int>(); int plain = Kinds;
            for (int i = 0; i < n; i++)
            {
                if (bag.Count == 0) { for (int k = 0; k < plain; k++) bag.Add(k); plain = 5; }   // los llamativos (roto, quemado, paracaidista, columpio) salen una vez
                int j = r.Next(bag.Count); if (i > 0 && bag[j] == o[i - 1] && bag.Count > 1) j = (j + 1) % bag.Count;
                o[i] = bag[j]; bag.RemoveAt(j);
            }
            return o;
        }

        private static void Trunk(Pix p, int x, int y, int h, float w, Color32 c, float bend = 0f)
        {
            for (int k = 0; k < h; k++)
            {
                float q = k / (float)h; int ww = Math.Max(2, (int)(w * (1f - q * 0.45f) + (k < 4 ? 4 - k : 0))); int cx = x + (int)(Math.Sin(q * 2.2) * bend);
                for (int i = 0; i < ww; i++) p.Set(cx - ww / 2 + i, y + k, i == 0 ? K(c, 1.35f) : i >= ww - Math.Max(1, ww / 3) ? K(c, 0.65f) : Pix.Hash(cx + i, (y + k) / 3, 9) > 0.8f ? K(c, 0.8f) : c);
            }
        }

        /// <summary>Un árbol con el pie en (x, y). <paramref name="leaf"/> y <paramref name="bark"/> mandan en el color.</summary>
        public static void Draw(Pix p, int kind, int x, int y, float s, Color32 leaf, Color32 bark, System.Random r)
        {
            int S(float v) => Math.Max(1, (int)(v * s)); float up = (float)Math.PI / 2;
            switch (kind)
            {
                case 0:   // roble: ancho, con tres copas
                    Trunk(p, x, y, S(34), 8 * s, bark); p.Line(x, y + S(22), x - S(18), y + S(38), K(bark, 0.8f), S(3)); p.Line(x, y + S(24), x + S(18), y + S(40), K(bark, 0.7f), S(3));
                    p.Foliage(x - S(20), y + S(42), 17 * s, 13 * s, K(leaf, 0.85f), r, 12); p.Foliage(x + S(20), y + S(44), 18 * s, 13 * s, K(leaf, 0.92f), r, 12); p.Foliage(x, y + S(56), 23 * s, 17 * s, leaf, r, 16); break;
                case 1:   // abeto: pisos de ramas caídas
                    Trunk(p, x, y, S(16), 5 * s, bark);
                    for (int f = 0; f < 6; f++) { float w = (24 - f * 3.7f) * s; int yy = y + S(10 + f * 11), hh = S(17); for (int k = 0; k < hh; k++) { int ww = (int)(w * (1f - k / (float)hh)); for (int i = -ww; i <= ww; i++) { if (k == 0 && Pix.Hash(x + i, yy, 3) > 0.5f) continue; p.Set(x + i, yy + k, i < -ww / 3 ? K(leaf, 0.98f) : k < 3 ? K(leaf, 0.45f) : K(leaf, 0.66f)); } } }
                    break;
                case 2:   // chopo: alto y estrecho
                    Trunk(p, x, y, S(24), 4 * s, bark); for (int k = 0; k < 6; k++) p.Foliage(x + (k % 2 * 2 - 1) * s, y + S(26 + k * 11), (9.5f - Math.Abs(k - 2) * 1.4f) * s, 10 * s, K(leaf, 1.05f), r, 8); break;
                case 3:   // abedul: tronco blanco con rayas y hoja amarillenta
                    Trunk(p, x, y, S(52), 5 * s, H(0xcfcabc), 3 * s); for (int k = 4; k < S(50); k += 5 + r.Next(4)) p.HLine(x - 2, x + r.Next(3), y + k, H(0x4a443c));
                    for (int k = 0; k < 5; k++) p.Foliage(x + (k % 2 == 0 ? -10 : 11) * s, y + S(44 + k * 7), 10 * s, 7 * s, Pix.Mix(leaf, H(0xb0a040), 0.45f), r, 7); break;
                case 4:   // sauce: melena hasta el suelo
                    Trunk(p, x, y, S(36), 8 * s, bark, 4 * s); p.Foliage(x, y + S(48), 25 * s, 13 * s, leaf, r, 15);
                    for (int i = -S(27); i <= S(27); i += 2) { int l = S(18) + (int)(Pix.Hash(x + i, 4, 6) * 24 * s), t = y + S(50) - (int)(i * i / (55f * s)); for (int k = 0; k < l; k++) if (Pix.Hash(i, k / 3, 8) > 0.16f) p.Set(x + i + (int)(Math.Sin(k * 0.16 + i) * 1.3), t - k, k % 4 == 0 ? K(leaf, 1.2f) : K(leaf, i % 4 == 0 ? 0.7f : 0.9f)); }
                    break;
                case 5:   // partido por un obús: astillas y la copa en el suelo
                    Trunk(p, x, y, S(26), 9 * s, bark); for (int k = -3; k <= 3; k++) p.Line(x + k * s, y + S(24), x + k * s * 1.4f, y + S(30 + (k * k * 5 + 7) % 11), k % 2 == 0 ? H(0xc09a68) : K(bark, 1.2f));
                    p.Line(x + S(3), y + S(24), x + S(34), y + S(5), bark, S(5)); p.Line(x + S(3), y + S(26), x + S(33), y + S(7), K(bark, 1.3f)); p.Foliage(x + S(40), y + S(8), 17 * s, 10 * s, Pix.Mix(leaf, H(0x8a7038), 0.4f), r, 10); break;
                case 6:   // quemado: negro y con brasas
                    p.BareTree(x, y, 25 * s, up + 0.06f, S(8), H(0x1e1816), r, 5); for (int k = 0; k < 16; k++) { int yy = y + r.Next(S(40)); p.Rect(x - S(3) + r.Next(S(7)), yy, 2, 1, H(k % 3 == 0 ? 0xffb040 : 0xd0481c)); } break;
                case 7:   // con un paracaidista que no llegó
                    Trunk(p, x, y, S(40), 7 * s, bark); p.Line(x, y + S(34), x + S(26), y + S(50), K(bark, 0.8f), S(3)); p.Foliage(x - S(6), y + S(54), 20 * s, 15 * s, leaf, r, 14);
                    for (int k = 0; k < 5; k++) p.Ball(x + S(14 + k * 7), y + S(58 - Math.Abs(k - 2) * 2), 4.5f * s, 6 * s, k % 2 == 0 ? H(0xd8d0bc) : H(0xa8483c), false);
                    for (int k = 0; k < 4; k++) p.Line(x + S(13 + k * 9), y + S(52), x + S(27), y + S(33), H(0x3a342c));
                    p.Ball(x + S(27), y + S(28), 3.4f * s, 5 * s, H(0x5e5a4a)); p.Ball(x + S(28), y + S(35), 3 * s, 2.8f * s, H(0x8a7a6a)); p.Line(x + S(26), y + S(24), x + S(25), y + S(17), H(0x3e3a30), 2); p.Line(x + S(29), y + S(24), x + S(30), y + S(18), H(0x3e3a30), 2); break;
                default:   // pelado, con un columpio de neumático y un cuervo
                    p.BareTree(x, y, 24 * s, up - 0.05f, S(7), K(bark, 0.85f), r, 5); p.Line(x + S(2), y + S(34), x + S(24), y + S(40), K(bark, 0.8f), S(3)); p.Line(x + S(21), y + S(39), x + S(21), y + S(19), H(0x8a7a58));
                    p.Ring(x + S(21), y + S(13), 6 * s, 2.6f * s, H(0x1c1a1c)); p.Ball(x + S(13), y + S(42), 3 * s, 2.4f * s, H(0x16141a), false); p.Rect(x + S(16), y + S(43), 2, 1, H(0xd8a030)); break;
            }
        }

        /// <summary>Palmeras del desierto: derecha, tumbada, gemela, con cocos, decapitada y seca.</summary>
        public static void Palm(Pix p, int kind, int x, int y, int h, System.Random r)
        {
            float bend = kind == 1 ? 26f : kind == 2 ? -9f : 8f; bool dry = kind == 5; var wood = dry ? H(0x7a6244) : H(0x8a6a3a);
            int tx = x, ty = y;
            for (int k = 0; k < h; k++) { float q = k / (float)h; tx = x + (int)(bend * q * q); ty = y + k; if (kind == 4 && k > h * 2 / 3) break; int w = k < 4 ? 7 - k / 2 : 4; p.Rect(tx - w / 2, ty, w, 1, k % 4 == 0 ? K(wood, 0.7f) : wood); p.Set(tx - w / 2, ty, K(wood, 1.3f)); }
            if (kind == 4) { for (int k = -2; k <= 2; k++) p.Line(tx + k, ty, tx + k * 2, ty + 3 + (k * k * 3 + 2) % 5, H(0xd0b080)); return; }
            int n = dry ? 6 : 9;
            for (int i = 0; i < n; i++)
            {
                double a = (i + 0.5) / n * Math.PI * 2; int len = dry ? 16 : 21 + r.Next(8); float px = tx, py = ty;
                for (int k = 0; k < len; k++)
                {
                    px = tx + (float)Math.Cos(a) * k; py = ty + (float)Math.Sin(a) * k * 0.55f - k * k * (dry ? 0.055f : 0.024f);
                    var c = dry ? H(0xa08850) : a < Math.PI ? H(0x4e9a38) : H(0x2e6a26); p.Rect((int)px, (int)py, 2, 1, c); if (k > 3 && k % 2 == 0) p.VLine((int)px, (int)py - 1 - (len - k) / 5, (int)py, K(c, 0.75f));
                }
            }
            if (kind == 3 || kind == 0) for (int i = 0; i < 4; i++) p.Ball(tx - 4 + i * 3, ty - 2 - i % 2 * 2, 2, 2, H(0x6a4220));
            if (kind == 2) Palm(p, 3, x + 9, y, h * 2 / 3, r);
        }
    }
}
