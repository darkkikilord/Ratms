using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — TODO lo que la partida le ha hecho a una rata: lo que le falta
    ///  (el byte de <see cref="NetworkHealth.Injuries"/>), las partes de OTRAS
    ///  que se ha cosido (8 bits por hueco con el color de su dueña) y lo que
    ///  lleva clavado (8 cosas de 8 bits: qué es y dónde). Se comporta como el
    ///  byte de siempre en las cuentas (<c>marks &amp; 3</c> = patas perdidas).
    /// </summary>
    public readonly struct RatMarks : IEquatable<RatMarks>
    {
        public const int FrontLeg = 0, BackLeg = 1, FrontArm = 2, BackArm = 3, EyeSlot = 4, TailSlot = 5;
        public readonly byte injuries;
        public readonly ulong sewn, stuck;
        /// <summary>0.99.25: vueltas de venda en la barriga (0-4), de cuando la curaron.</summary>
        public readonly byte wraps;

        public RatMarks(byte injuries, ulong sewn, ulong stuck, byte wraps = 0) { this.wraps = wraps; this.injuries = injuries; this.sewn = sewn; this.stuck = stuck; }
        public static implicit operator RatMarks(int injuries) => new((byte)injuries, 0, 0);
        public static implicit operator int(RatMarks m) => m.injuries;

        /// <summary>Color de la dueña de la parte cosida en ese hueco (0 = es suya).</summary>
        public byte Sewn(int slot) => (byte)(sewn >> slot * 8);
        /// <summary>Lo mismo pero sin nada roto (para recortar una pata que aún estaba entera).</summary>
        public RatMarks Whole => new(0, sewn, 0, wraps);
        public RatMarks With(byte turns) => new(injuries, sewn, stuck, turns);

        public bool Equals(RatMarks o) => injuries == o.injuries && sewn == o.sewn && stuck == o.stuck && wraps == o.wraps;
        public override bool Equals(object o) => o is RatMarks m && Equals(m);
        public override int GetHashCode() => injuries * 397 ^ sewn.GetHashCode() * 31 ^ stuck.GetHashCode() ^ wraps << 24;
    }

    public partial class RatAppearance
    {
        // ============================================================
        //  FOTOGRAMAS QUE SE DIBUJAN CUANDO HACEN FALTA
        // ============================================================
        /// <summary>
        ///  Los dibujos de una rata. Cada uno se pinta la primera vez que se
        ///  mira: así una rata a la que le clavan algo no repinta de golpe los
        ///  diecisiete (era un tirón si una bomba daba a diez a la vez).
        /// </summary>
        private sealed class FrameSet
        {
            private readonly Sprite[] done;
            private readonly Func<int, Sprite> draw;
            public FrameSet(Sprite[] ready) { done = ready; }
            public FrameSet(int count, Func<int, Sprite> draw) { done = new Sprite[count]; this.draw = draw; }
            public int Length => done.Length;
            public Sprite this[int i] { get { if (done[i] == null && draw != null) done[i] = draw(i); return done[i]; } }
        }

        // ============================================================
        //  EL COLOR DE LA DUEÑA
        // ============================================================
        /// <summary>Color del pelo de una rata en un byte: tipo de pelaje + 1, o 64 + tono si lo ha elegido a mano.</summary>
        public static byte DonorCode(RatLook look) => look.furHue > 0 ? (byte)(64 + look.furHue) : (byte)((int)look.fur + 1);

        private const int DonorK = 1000;   // en Graft: de aquí para arriba, el color de una dueña

        private static byte Donor(int code, int what)
        {
            if (what != 0) return what == 1 ? Belly : Pink;
            string n = "d" + code;
            if (matNames.TryGetValue(n, out byte b)) return b;
            var look = code >= 64 ? new RatLook { furHue = (byte)(code - 64) } : new RatLook { fur = (RatLook.FurType)(code - 1) };
            var p = PaletteOf(look);
            return NewMat(n, p.furD, p.fur, p.furL);
        }

        private static readonly string[] DonorEyes = { "#ffd84a", "#7ed957", "#5ab4ff", "#ff6bd0", "#ff9a2e", "#f4f0e0" };

        /// <summary>El ojo de otra: más grande que el suyo, de otro color y cosido con prisas.</summary>
        private static void SewnEye(Pen l, int x, int y, int code, bool closed)
        {
            string iris = DonorEyes[code % DonorEyes.Length];
            l.caja(x - 1, y - 2, 5, 7, Brow); l.caja(x - 2, y - 1, 7, 5, Brow);
            if (closed) { l.caja(x - 1, y, 5, 3, Fur, -1); l.caja(x - 1, y, 5, 1, Brow); }
            else { l.caja(x - 1, y - 1, 5, 5, Eye, 1); l.caja(x, y - 1, 4, 4, iris); l.caja(x + 2, y, 2, 2, Pupil); l.px(x, y + 2, Eye, 1); }
            // puntadas en cruz alrededor
            foreach (var (i, j) in new[] { (-4, 3), (-4, 0), (6, 3), (6, 0), (1, 6), (1, -4) }) { l.px(x + i, y + j, Whisker, 1, 's'); l.px(x + i + (j > 4 || j < -2 ? 0 : 1), y + j + (j > 4 || j < -2 ? 1 : 0), Brow, 0, 's'); }
            l.chorro(x, y - 3, 3);
        }

        // ============================================================
        //  LO QUE LLEVA CLAVADO
        // ============================================================
        /// <summary>Sitios donde se clavan: en qué parte, dónde (grados) y hacia dónde asoman. Todos salen hacia fuera de la silueta.</summary>
        private static readonly (bool head, float deg, float dir)[] StuckSpots =
        {
            (false, 142f, 150f), (false, 166f, 172f), (false, 194f, 190f), (false, 124f, 138f), (false, -8f, -4f), (false, 14f, 8f), (false, 154f, 160f), (false, -36f, -24f), (false, 180f, 178f), (false, 208f, 204f),
            (true, 104f, 112f), (true, 146f, 152f), (true, 58f, 66f), (true, -70f, -58f), (true, 168f, 170f), (true, 82f, 88f),
        };

        /// <summary>¿Ese sitio mira hacia delante? (para clavarlo por el lado del que ha venido)</summary>
        public static bool SpotAhead(int pos) => Mathf.Cos(StuckSpots[pos].deg * Mathf.Deg2Rad) > 0f;
        public static bool SpotOnHead(int pos) => StuckSpots[pos].head;

        private static void DrawStuck(Pen l, Anat a, float hx, float hy, float by, ulong stuck)
        {
            for (int i = 7; i >= 0; i--)   // las más viejas, debajo
            {
                int v = (int)(stuck >> i * 8) & 255;
                if (v < 16) continue;
                var kind = (StuckKind)(v >> 4);
                var (head, deg, dir) = StuckSpots[v & 15];
                float c = Mathf.Cos(deg * Mathf.Deg2Rad), s = Mathf.Sin(deg * Mathf.Deg2Rad);
                float px = (head ? hx + c * a.hrx * 0.72f : a.bx + c * a.brx * 0.74f) * K, py = (head ? hy + s * a.hry * 0.75f : by + s * a.bry * 0.74f) * K;
                Vector2 d = new Vector2(Mathf.Cos(dir * Mathf.Deg2Rad), Mathf.Sin(dir * Mathf.Deg2Rad));
                OneStuck(l, kind, px, py, d, i);
            }
        }

        private static void OneStuck(Pen l, StuckKind kind, float px, float py, Vector2 d, int seed)
        {
            int X = R(px), Y = R(py);
            void S(float t0, float t1, string mat, int sh = 0, float off = 0f, int g = 1)
            {
                for (float t = t0; t <= t1 + 0.01f; t += 0.5f) l.caja(R(px + d.x * t - d.y * off), R(py + d.y * t + d.x * off), g, g, mat, sh);
            }
            void Wide(float t0, float t1, string mat, int sh, float half) { for (float o = -half; o <= half + 0.01f; o += 0.5f) S(t0, t1, mat, sh, o); }
            bool wet = true;
            switch (kind)
            {
                case StuckKind.Flecha:
                    S(-1f, 17f, "madera", 1); S(12f, 17f, "#ece6d6", 0, 1.4f); S(12f, 17f, "#d23a2e", 0, -1.4f); S(13f, 18f, "#ece6d6", 1, 2.4f); S(13f, 18f, "#d23a2e", 1, -2.4f); break;
                case StuckKind.Navaja:
                    Wide(-1f, 6f, "metal", 1, 0.8f); Wide(6f, 7f, "oro", 0, 2.6f); Wide(7.5f, 13f, "#6a3a22", 0, 1f); S(8f, 12f, "#9a5a34", 1); Wide(13f, 14f, "oro", 1, 1f); break;
                case StuckKind.Pala:
                    Wide(-1f, 4f, "metal", 0, 2.4f); Wide(4f, 15f, "madera", 0, 0.6f); Wide(15f, 16f, "madera", -1, 2.8f); break;
                case StuckKind.Desatascador:
                    Wide(-0.5f, 1f, "#8e231c", 0, 3f); Wide(1f, 3f, "#cc3a2e", 0, 2.4f); Wide(3f, 4f, "#e2604e", 1, 1.4f); Wide(4.5f, 16f, "madera", 1, 0.7f); wet = false; break;
                case StuckKind.Bumeran:
                {
                    Wide(-2f, 9f, "#d8a23c", 1, 1.3f); float tx = px + d.x * 8f, ty = py + d.y * 8f;
                    { float w = d.x < 0f ? -1f : 1f; l.raya(R(tx), R(ty), R(tx - d.y * 10f * w + d.x * 4f), R(ty + d.x * 10f * w + d.y * 4f), "#b57a24", 0, 3); } S(2f, 3f, "#c8362c", 0, -0.5f, 2); break;
                }
                case StuckKind.Astilla: Wide(-1f, 7f, "madera", 1, 1.1f); S(7f, 11f, "madera", -1); S(3f, 3f, "metal", 1, 1.6f, 2); break;
                case StuckKind.Metralla: Wide(-1f, 3f, "metal", 0, 1.3f); S(3f, 7f, "metal", 1, seed % 2 == 0 ? 0.6f : -0.6f); l.px(X, Y + 1, "#ff8a2e"); break;
                case StuckKind.Varilla:
                    S(-1f, 17f, "madera", 0); Wide(6f, 13f, seed % 2 == 0 ? "#3f7ad6" : "#c83aa0", 0, 1.2f); S(6f, 6f, "#ffe27a", 1, -1f, 2); S(9f, 9f, "#ffe27a", 1, -1f, 2); Wide(13f, 15f, "#e23a2e", 0, 0.8f); wet = false; break;
                case StuckKind.Aguijon:
                    l.elipse((px + 0.5f) / K, (py + 0.5f) / K, 1.7f, 1.5f, "#e0626a"); S(0.5f, 4f, "#241c18", 0); l.px(R(px + d.x * 4f), R(py + d.y * 4f), "#f4c33a", 1); l.px(R(px + d.x * 3f), R(py + d.y * 3f), "#f4c33a"); wet = false; break;
                case StuckKind.Cristal: Wide(-1f, 3f, "#79cfa6", 0, 1f); S(3f, 6f, "#b6f2d6", 1, 0.5f); S(0f, 4f, "#e4fff2", 1, -0.6f); break;
                case StuckKind.Tirita:
                    l.elipse(px / K, (py + 2f) / K, 2.5f, 2.3f, "#dc7480");
                    for (int k = -3; k <= 3; k++) { l.caja(X + k, Y + 3 + k, 2, 1, "#f2d6a8", 0, 's'); l.caja(X + k, Y + 3 - k, 2, 1, "#e0bd88", 0, 's'); }
                    l.px(X, Y + 3, Blood); wet = false; break;
                case StuckKind.Hueso: Wide(-1f, 8f, "hueso", 0, 0.5f); S(8f, 9f, "hueso", 1, 1.2f, 2); S(8f, 9f, "hueso", 0, -1.2f, 2); break;
                case StuckKind.Dentadura:
                    l.caja(X - 3, Y + 2, 8, 2, "#e2707a"); l.caja(X - 3, Y - 3, 8, 2, "#c4545e");
                    for (int k = 0; k < 4; k++) { l.caja(X - 3 + k * 2, Y, 1, 2, Teeth, 1); l.caja(X - 3 + k * 2, Y - 1, 1, 1, Teeth); l.px(X - 2 + k * 2, Y, Brow); }
                    break;
                case StuckKind.Queso:
                    for (int k = 0; k < 7; k++) l.caja(X - 3 + k, Y, 1, 1 + (k * 5 + 3) / 6, "#f4c53c", k == 0 ? 1 : 0);
                    l.caja(X - 3, Y - 1, 7, 1, "#c88f1e"); l.px(X + 1, Y + 1, "#b87d18"); l.px(X + 2, Y + 3, "#b87d18"); l.chorro(X - 1, Y - 2, 3); wet = false;
                    for (int k = 0; k < 3; k++) l.px(X - 1, Y - 2 - k, "#f4c53c"); break;
                case StuckKind.Platano:
                    l.caja(X - 1, Y + 2, 3, 3, "#f6df4a", 1); l.px(X, Y + 5, "#6a5418");
                    l.raya(X - 1, Y + 3, X - 5, Y - 1, "#f0d23a", 0, 2); l.raya(X + 1, Y + 3, X + 5, Y - 1, "#d8b626", 0, 2); l.raya(X, Y + 2, X, Y - 3, "#f6df4a", 0, 2); wet = false; break;
            }
            if (wet) { l.px(X, Y, Blood); l.px(X + 1, Y, Blood, -1, 's'); l.px(X - 1, Y, Blood, 1, 's'); l.chorro(X, Y - 1, 3 + seed % 3); }
        }

        // ============================================================
        //  LA PARTE SUELTA (para recoger y coserse)
        // ============================================================
        /// <summary>Dibujo de una parte suelta. kind: 0 pata, 1 brazo, 2 ojo, 3 cola. Pivote en su centro.</summary>
        public static Sprite LimbSprite(int kind, byte donor)
        {
            var mat = new byte[S * S]; var shade = new sbyte[S * S];
            var l = new Pen { m = mat, s = shade };
            var look = new RatLook(); var a = BodyOf(look, RatStyle.None);
            int k = DonorK + donor;
            wide = true;
            switch (kind)
            {
                case 0:
                {
                    LegB(l, 14f, 0, 0, a, RatBuild.LegRat, k, 0, 1f);
                    int x = Hi(14f), y = Hi(2f + a.legH);
                    l.caja(x, y - 1, 3, 1, "carne"); l.px(x + 1, y, "hueso", 1); l.px(x + 1, y + 1, "hueso", 1); l.px(x + 2, y + 1, "hueso"); l.px(x, y, Blood); break;
                }
                case 1:
                {
                    ArmB(l, 14f, 14f, a.armR, 0, k, 0f);
                    int x = Hi(14f - a.armR), y = Hi(14f);
                    l.caja(x, y - 1, 1, 3, "carne"); l.caja(x - 2, y, 2, 1, "hueso", 1); l.px(x - 3, y + 1, "hueso", 1); l.px(x - 3, y - 1, "hueso"); l.px(x - 1, y - 1, Blood); break;
                }
                case 2:
                    l.punto(14f, 14f, 2.4f, Eye); l.caja(Hi(14f), Hi(14f) - 1, 3, 3, DonorEyes[donor % DonorEyes.Length]); l.px(Hi(14f) + 1, Hi(14f), Pupil); l.px(Hi(14f) + 2, Hi(14f), Pupil);
                    l.raya(Hi(14f) - 3, Hi(14f) - 1, Hi(14f) - 8, Hi(14f) - 3, "carne", 0, 1); l.px(Hi(14f) - 9, Hi(14f) - 2, Blood); break;
                default:
                    TailB(l, a, default, 1f, 0, 0f, k, 1.4f); l.caja(Hi(a.tailX) - 1, Hi((float)a.tailY) - 1, 2, 3, "carne"); l.px(Hi(a.tailX) + 1, Hi((float)a.tailY), "hueso", 1); break;
            }
            float cx = 0f, cy = 0f; int n = 0;
            for (int i = 0; i < S * S; i++) if (mat[i] != Empty) { cx += i % S + 0.5f; cy += i / S + 0.5f; n++; }
            return ToSprite(mat, shade, look, new Color32(24, 20, 24, 255), new Vector2(cx / Mathf.Max(1, n), cy / Mathf.Max(1, n)), RatStyle.None);
        }

        /// <summary>
        ///  Los trozos de verdad de ESTA rata (con su zapato, su manga...) para
        ///  las partes que se pueden recoger. null donde no haya.
        /// </summary>
        public Sprite[] LimbSpritesOf(byte[] kinds, byte[] colors)
        {
            var r = new Sprite[kinds.Length];
            if (Look.art == 0 && Fx.GoreOn)
            {
                int legs = 0;
                List<Chunk> own = null;
                for (int i = 0; i < kinds.Length; i++)
                {
                    if (kinds[i] == 2) continue;
                    own ??= Slice(Look, Team, wound, splat, inj.Whole, true, Style);
                    Piece want = kinds[i] == 0 ? (legs++ == 0 ? Piece.FrontLeg : Piece.BackLeg) : kinds[i] == 1 ? Piece.Arm : Piece.Tail;
                    int j = own.FindIndex(c => c.piece == want && c.sprite != null);
                    if (j < 0) continue;
                    r[i] = own[j].sprite; own.RemoveAt(j);
                }
                if (own != null) foreach (var c in own) DestroySprite(c.sprite);
            }
            for (int i = 0; i < r.Length; i++) if (r[i] == null) r[i] = LimbSprite(kinds[i], colors[i]);
            return r;
        }

        private static Sprite needle;
        /// <summary>Aguja con hilo: «esto te lo puedes coser».</summary>
        public static Sprite NeedleIcon()
        {
            if (needle != null) return needle;
            string[] f = { "........oo", ".......owo", "......owo.", ".rr..owo..", "r..rowo...", "r..owo....", ".rowro....", ".owo.r....", "owo..r..r.", "oo....rr.." };
            int n = f.Length; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                char c = f[n - 1 - y][x];
                t.SetPixel(x, y, c == 'o' ? new Color32(24, 20, 24, 255) : c == 'w' ? new Color32(236, 238, 244, 255) : c == 'r' ? new Color32(226, 52, 44, 255) : new Color32(0, 0, 0, 0));
            }
            t.Apply();
            return needle = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
