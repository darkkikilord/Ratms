using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — UNA RATA PARA EL GOLPE DE CÓMIC (<see cref="ComicHit"/>): sus dibujos, con su ropa y sus
    ///  piezas raras, todos con el pivote en los pies y mirando a la derecha. Las medidas van
    ///  en píxeles desde los pies (x hacia delante, y hacia arriba).
    /// </summary>
    public class ComicRat
    {
        public Sprite calm, hurt, head, rest, legs, tail, torso, bones, bonesRest;
        public readonly Sprite[] skull = new Sprite[3];
        public Vector2 headAt, eye, neck, hand;
        /// <summary>Lo que hay que encogerla para que ocupe como una normal.</summary>
        public float fit = 1f;
        private readonly HashSet<Texture2D> own = new();

        public Sprite Keep(Sprite s) { if (s != null) own.Add(s.texture); return s; }
        public void Dispose()
        {
            foreach (var s in new[] { calm, hurt, head, rest, legs, tail, torso, bones, bonesRest, skull[0], skull[1], skull[2] })
                if (s != null && own.Contains(s.texture)) Object.Destroy(s);
            foreach (var t in own) if (t != null) Object.Destroy(t);
            own.Clear();
        }
    }

    public partial class RatAppearance
    {
        /// <summary>Dibuja todo lo que el cómic necesita de una rata. <paramref name="parts"/>: también cortada en trozos y en radiografía (la víctima).</summary>
        public static ComicRat ForComic(RatLook look, RatStyle style, Color32 team, int wound, RatMarks inj, bool parts)
        {
            var r = new ComicRat();
            if (look.art != 0 && CustomRatArt.Has(look.art)) return HandDrawn(r, look.art, team, parts);
            var a = BodyOf(look, style);
            Vector2 Px(float x, float y) => new((x - PivotX) * K, (y - PivotY) * K);
            r.headAt = Px(a.hx, a.hy); r.eye = Px(a.hx + 2f, a.hy + 0.6f); r.neck = Px(a.hx - 1.5f, a.hy - a.hry * 0.8f); r.hand = Px(a.armX + 1f, a.armY);

            var (hm, hs) = DrawMat(Frame.Hurt, look, wound, 0, inj, style);
            r.hurt = r.Keep(ToSprite(hm, hs, look, team, null, style));
            var (mat, shade) = DrawMat(Frame.Idle0, look, wound, 0, inj, style);
            r.calm = r.Keep(ToSprite(mat, shade, look, team, null, style));
            r.fit = Mathf.Min(1f, 44f / Mathf.Max(1f, Top(mat) - PivotY * K - OY));
            if (!parts) return r;

            int legsLost = inj & 3;
            int yShift = legsLost >= 2 && (inj & 32) == 0 ? Mathf.Max(1, a.legH) : 0;
            var piece = new sbyte[S * S];
            for (int i = 0; i < S * S; i++)
                piece[i] = mat[i] == Empty ? (sbyte)-1
                    : (sbyte)Classify(a, (i % S - OX + 0.5f) / K, (i / S - OY + 0.5f) / K + yShift, legsLost >= 1, legsLost >= 2, ((inj >> 2) & 3) >= 1 || look.oneArm);

            Sprite Cut(System.Func<Piece, bool> want)
            {
                var pm = new byte[S * S]; var ps = new sbyte[S * S];
                var raw = new List<int>();
                bool In(int x, int y) => x >= 0 && y >= 0 && x < S && y < S && piece[y * S + x] >= 0;
                bool Mine(int i) => piece[i] >= 0 && want((Piece)piece[i]);
                int n = 0;
                for (int i = 0; i < S * S; i++)
                {
                    if (!Mine(i)) continue;
                    n++; pm[i] = mat[i]; ps[i] = shade[i];
                    int x = i % S, y = i / S;
                    if ((In(x - 1, y) && !Mine(i - 1)) || (In(x + 1, y) && !Mine(i + 1)) || (In(x, y - 1) && !Mine(i - S)) || (In(x, y + 1) && !Mine(i + S))) raw.Add(i);
                }
                if (n < 6) return null;
                if (Fx.GoreOn) PaintCut(pm, ps, raw, Mine, ribs: false);
                return r.Keep(ToSprite(pm, ps, look, team, null, style));
            }
            r.head = Cut(p => p == Piece.Head);
            r.rest = Cut(p => p != Piece.Head);
            r.legs = Cut(p => p == Piece.FrontLeg || p == Piece.BackLeg);
            r.tail = Cut(p => p == Piece.Tail);
            r.torso = Cut(p => p == Piece.TorsoFront || p == Piece.TorsoBack || p == Piece.Arm);

            // ---- radiografía: huesos sueltos (la silueta azul la pone el cómic con hurt) ----
            var bone = new Color32(217, 243, 255, 255); var soft = new Color32(127, 180, 204, 255); var hole = new Color32(7, 16, 24, 255); var glow = new Color32(159, 216, 240, 255);
            var gold = new Color32(255, 226, 138, 255);
            var px = new Color32[S * S]; var skull = new Color32[S * S];
            Color32[] on = px;
            void Dot(float x, float y, Color32 c) { int X = Mathf.RoundToInt(x * K) + OX, Y = Mathf.RoundToInt(y * K) + OY; if (X >= 0 && Y >= 0 && X < S && Y < S) on[Y * S + X] = c; }
            void Bone(float x0, float y0, float x1, float y1, Color32 c, float fat = 0f)
            {
                int n = Mathf.CeilToInt(Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)) * 3f) + 1;
                for (int i = 0; i <= n; i++) { float t = i / (float)n; for (float f = 0f; f <= fat; f += 0.5f) Dot(Mathf.Lerp(x0, x1, t) + f, Mathf.Lerp(y0, y1, t), c); }
                Dot(x0 - 0.6f, y0, c); Dot(x1 + fat + 0.6f, y1, c);
            }
            void Blob(float cx, float cy, float rx, float ry, Color32 c) { for (float y = -ry; y <= ry; y += 0.4f) for (float x = -rx; x <= rx; x += 0.4f) if (Sq(x / rx) + Sq(y / ry) <= 1f) Dot(cx + x, cy + y, c); }
            for (int i = 0; i <= 8; i++) { float t = i / 8f; float x = Mathf.Lerp(a.bx - a.brx * 0.35f, a.hx - 2f, t * t), y = Mathf.Lerp(a.by - a.bry * 0.8f, a.hy - a.hry * 0.8f, t); Bone(x - 0.5f, y, x + 0.7f, y, i % 2 == 0 ? bone : soft); }
            for (int i = 0; i < 4; i++) for (float t = -0.2f; t <= 1f; t += 0.08f) Dot(a.bx - a.brx * 0.3f + a.brx * 0.95f * t, a.by + a.bry * 0.5f - i * a.bry * 0.33f - 1.1f * Mathf.Sin(Mathf.Max(0f, t) * 3f), bone);
            Blob(a.bx - a.brx * 0.2f, a.by - a.bry * 0.75f, 2.2f, 1.1f, soft);
            foreach (int lx in new[] { a.backLegX, a.frontLegX }) { Bone(lx + 1f, a.legH + 2.5f, lx + 1.6f, 1.6f + a.legH * 0.4f, bone, 0.5f); Bone(lx + 1.6f, 1.6f + a.legH * 0.4f, lx + 1f, 1f, soft); Bone(lx + 1f, 1f, lx + 3.6f, 1f, bone); }
            Bone(a.armX - 2.5f, a.armY + 1.2f, a.armX, a.armY - 0.8f, bone); Bone(a.armX, a.armY - 0.8f, a.armX + 2.2f, a.armY + 0.4f, soft);
            for (int i = -1; i <= 1; i++) Bone(a.armX + 2.4f, a.armY + 0.4f, a.armX + 4f, a.armY + 0.4f + i * 1.1f, soft);
            for (int i = 0; i < 11; i++) Dot(a.tailX - i * 0.95f, a.tailY + i * i * 0.05f, i % 2 == 0 ? bone : soft);
            on = skull;
            Blob(a.hx, a.hy + 0.4f, a.hrx * 0.86f, a.hry * 0.82f, bone);
            for (float x = 0f; x <= a.snoutLen; x += 0.4f) for (float y = 0f; y <= 2.6f - x * 1.4f / Mathf.Max(1f, a.snoutLen); y += 0.4f) Dot(a.hx + a.hrx * 0.6f + x, a.hy - 0.9f + y, bone);
            for (float x = a.hx; x < a.hx + a.hrx * 0.6f + a.snoutLen - 0.6f; x += 0.4f) Dot(x, a.hy - 2.6f, soft);
            for (int i = 0; i < 4; i++) Bone(a.hx + a.hrx * 0.6f + a.snoutLen - 0.8f - i * 1.4f, a.hy - 1.2f, a.hx + a.hrx * 0.6f + a.snoutLen - 0.8f - i * 1.4f, a.hy - (i == 0 ? 2.6f : 1.7f), i == 0 ? gold : bone);
            Blob(a.hx + 1.8f, a.hy + 0.6f, 1.5f, 1.6f, hole); Dot(a.hx + 1.8f, a.hy + 0.6f, glow); Dot(a.hx + 2.4f, a.hy + 0.6f, glow);
            Dot(a.hx + a.hrx * 0.6f + a.snoutLen - 0.8f, a.hy + 0.4f, hole);
            r.bonesRest = r.Keep(Crop(px, new Vector2(PivotX * K + OX, PivotY * K + OY)));
            for (int g = 0; g < 3; g++)
            {
                var part = new Color32[S * S];
                for (int i = 0; i < S * S; i++)
                {
                    if (skull[i].a == 0) continue;
                    float x = (i % S - OX) / K - a.hx, y = (i / S - OY) / K - a.hy;
                    int k = y < -2.2f ? 2 : x > a.hrx * 0.45f + Mathf.Sin(y * 3f) * 0.8f ? 1 : 0;
                    if (k == g) part[i] = skull[i];
                }
                r.skull[g] = r.Keep(Crop(part, new Vector2(PivotX * K + OX, PivotY * K + OY)));
            }
            return r;
        }

        private static int Top(byte[] mat)
        {
            for (int y = S - 1; y >= 0; y--) for (int x = 0; x < S; x++) if (mat[y * S + x] != Empty && mat[y * S + x] != Whisker) return y + 1;
            return OY + S0;
        }

        /// <summary>Las dibujadas a mano no tienen anatomía: se cortan por alturas.</summary>
        private static ComicRat HandDrawn(ComicRat r, int art, Color32 team, bool parts)
        {
            var frames = CustomRatArt.Frames(art, team, (int)Frame.Count, new Vector2(PivotX, PivotY));
            r.calm = frames[(int)Frame.Idle0]; r.hurt = frames[(int)Frame.Hurt];
            var src = r.calm; var tr = src.textureRect;
            int w = (int)tr.width, h = (int)tr.height;
            float up = h - src.pivot.y, sc = 44f / Mathf.Max(1f, up);
            r.fit = sc;   // van a otra definición
            r.headAt = new Vector2(w * 0.1f, up * 0.7f); r.eye = new Vector2(w * 0.16f, up * 0.74f); r.neck = new Vector2(0f, up * 0.5f); r.hand = new Vector2(w * 0.2f, up * 0.35f);
            if (!parts) return r;
            var px = src.texture.GetPixels32(); int tw = src.texture.width;
            Sprite Band(float y0, float y1)
            {
                var cut = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    float k = (y - src.pivot.y) / up;
                    if (k < y0 || k >= y1) continue;
                    for (int x = 0; x < w; x++) cut[y * w + x] = px[(y + (int)tr.y) * tw + x + (int)tr.x];
                }
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(cut); t.Apply();
                return r.Keep(Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(src.pivot.x / w, src.pivot.y / h), PPU, 0, SpriteMeshType.FullRect));
            }
            r.head = Band(0.5f, 9f); r.rest = Band(-9f, 0.5f); r.legs = Band(-9f, 0.18f); r.torso = Band(0.18f, 0.5f);
            return r;
        }
    }
}
