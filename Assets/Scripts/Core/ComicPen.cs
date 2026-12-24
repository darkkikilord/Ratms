using System.Collections.Generic;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  1.0 — PINCEL DE CÓMIC. Dibuja sobre una textura con las medidas de las maquetas:
    ///  180 de alto, el centro en x = 160 y la y hacia abajo (de ancho, lo que dé la
    ///  pantalla: de <see cref="L"/> a <see cref="R"/>). Como el canvas de una página web:
    ///  se apila un giro, un tamaño o un recorte y se dibuja encima.
    ///  Lo usan <see cref="Ratms.Networking.ComicHit"/> y <see cref="Ratms.Networking.DeathReplay"/>.
    /// </summary>
    public static class ComicPen
    {
        public const int Plain = 0, ThreeInks = 1, Grey = 2, Solid = 3, Ghost = 4;
        public static float L { get; private set; }
        public static float R { get; private set; } = 320f;
        public static float W => R - L;

        private struct M { public float a, b, c, d, x, y; }
        private static M m;
        private static readonly Stack<M> stack = new();
        private static Material mat;
        private static Texture tex;
        private static int mode;
        private static float pixels;   // píxeles de la textura por unidad
        private static bool open, dirty;
        private static readonly Vector4 NoEdge = new(0f, 0f, 1f, 0f);
        private static readonly Vector4[] edges = { NoEdge, NoEdge, NoEdge, NoEdge };
        private static readonly int[] edgeIds = { Shader.PropertyToID("_C0"), Shader.PropertyToID("_C1"), Shader.PropertyToID("_C2"), Shader.PropertyToID("_C3") };
        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private static RenderTexture before;

        /// <summary>false = la gráfica no puede con la tinta (entonces no hay cómic).</summary>
        public static bool Ready
        {
            get
            {
                if (mat != null) return true;
                var sh = Resources.Load<Shader>("Luz/Comic");
                if (sh == null || !sh.isSupported) return false;
                mat = new Material(sh) { hideFlags = HideFlags.DontSave };
                return true;
            }
        }

        public static void Begin(RenderTexture target)
        {
            before = RenderTexture.active;
            RenderTexture.active = target;
            float w = 180f * target.width / target.height;
            L = 160f - w * 0.5f; R = 160f + w * 0.5f;
            pixels = target.height / 180f;
            GL.PushMatrix();
            GL.LoadPixelMatrix(L, R, 180f, 0f);
            GL.Clear(true, true, Color.black);
            stack.Clear();
            m = new M { a = 1f, d = 1f };
            tex = null; mode = -1; open = false; dirty = true;
            ClipOff();
        }

        public static void End()
        {
            Flush();
            GL.PopMatrix();
            RenderTexture.active = before;
        }

        private static void Flush() { if (open) GL.End(); open = false; }

        private static void Use(Texture t, int md)
        {
            if (open && t == tex && md == mode && !dirty) return;
            Flush();
            tex = t; mode = md; dirty = false;
            mat.mainTexture = t;
            mat.SetFloat(ModeId, md);
            for (int i = 0; i < 4; i++) mat.SetVector(edgeIds[i], edges[i]);
            mat.SetPass(0);
            GL.Begin(GL.TRIANGLES);
            open = true;
        }

        // ---------------- apilar movimientos ----------------
        public static void Save() => stack.Push(m);
        public static void Restore() => m = stack.Pop();
        public static void Move(float x, float y) { m.x += m.a * x + m.c * y; m.y += m.b * x + m.d * y; }
        public static void Size(float sx, float sy) { m.a *= sx; m.b *= sx; m.c *= sy; m.d *= sy; }
        public static void Size(float s) => Size(s, s);
        public static void Turn(float rad)
        {
            float k = Mathf.Cos(rad), s = Mathf.Sin(rad);
            (m.a, m.b, m.c, m.d) = (m.a * k + m.c * s, m.b * k + m.d * s, m.c * k - m.a * s, m.d * k - m.b * s);
        }
        private static Vector2 At(float x, float y) => new(m.a * x + m.c * y + m.x, m.b * x + m.d * y + m.y);
        private static void Vert(float x, float y, float u, float v) { var p = At(x, y); GL.TexCoord2(u, v); GL.Vertex3(p.x, p.y, 0f); }

        // ---------------- recortes ----------------
        /// <summary>A partir de ahora solo se pinta dentro de esta figura (3 o 4 esquinas, sin entrantes).</summary>
        public static void Clip(params Vector2[] p)
        {
            Vector2 mid = Vector2.zero;
            var q = new Vector2[p.Length];
            for (int i = 0; i < p.Length; i++) { q[i] = At(p[i].x, p[i].y); mid += q[i] / p.Length; }
            for (int i = 0; i < 4; i++)
            {
                if (i >= q.Length) { edges[i] = NoEdge; continue; }
                Vector2 a = q[i], b = q[(i + 1) % q.Length];
                var e = new Vector4(a.y - b.y, b.x - a.x, a.x * b.y - b.x * a.y, 0f);
                if (e.x * mid.x + e.y * mid.y + e.z < 0f) e = -e;
                edges[i] = e;
            }
            dirty = true;
        }
        public static void ClipOff() { for (int i = 0; i < 4; i++) edges[i] = NoEdge; dirty = true; }

        // ---------------- figuras ----------------
        /// <summary>Rectángulo a medidas enteras (píxel gordo).</summary>
        public static void Box(Color32 c, float x, float y, float w, float h) => Raw(c, Mathf.Round(x), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h));

        public static void Raw(Color32 c, float x, float y, float w, float h)
        {
            if (w == 0f || h == 0f) return;
            Use(Texture2D.whiteTexture, Solid);
            GL.Color(c);
            Quad(x, y, w, h, 0f, 0f, 1f, 1f);
        }

        private static void Quad(float x, float y, float w, float h, float u0, float v0, float u1, float v1)
        {
            // v0 = abajo de la textura; la y de pantalla va hacia abajo
            Vert(x, y, u0, v1); Vert(x + w, y, u1, v1); Vert(x + w, y + h, u1, v0);
            Vert(x, y, u0, v1); Vert(x + w, y + h, u1, v0); Vert(x, y + h, u0, v0);
        }

        /// <summary>Tapa la pantalla entera.</summary>
        public static void Sheet(Color32 c) => Raw(c, L - 60f, -60f, W + 120f, 300f);

        public static void Poly(Color32 c, params Vector2[] p)
        {
            Use(Texture2D.whiteTexture, Solid);
            GL.Color(c);
            for (int i = 1; i < p.Length - 1; i++) { Vert(p[0].x, p[0].y, 0f, 0f); Vert(p[i].x, p[i].y, 0f, 0f); Vert(p[i + 1].x, p[i + 1].y, 0f, 0f); }
        }

        public static void Oval(Color32 c, float x, float y, float rx, float ry)
        {
            if (rx <= 0f || ry <= 0f) return;
            Use(Texture2D.whiteTexture, Solid);
            GL.Color(c);
            int n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(rx, ry) * 1.6f), 24, 96);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                Vert(x, y, 0f, 0f); Vert(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry, 0f, 0f); Vert(x + Mathf.Cos(b) * rx, y + Mathf.Sin(b) * ry, 0f, 0f);
            }
        }

        public static void Line(Color32 c, float w, params Vector2[] p)
        {
            Use(Texture2D.whiteTexture, Solid);
            GL.Color(c);
            for (int i = 0; i < p.Length - 1; i++)
            {
                Vector2 d = (p[i + 1] - p[i]).normalized * (w * 0.5f), n = new(-d.y, d.x), a = p[i] - d * 0.6f, b = p[i + 1] + d * 0.6f;
                Vert(a.x + n.x, a.y + n.y, 0f, 0f); Vert(b.x + n.x, b.y + n.y, 0f, 0f); Vert(b.x - n.x, b.y - n.y, 0f, 0f);
                Vert(a.x + n.x, a.y + n.y, 0f, 0f); Vert(b.x - n.x, b.y - n.y, 0f, 0f); Vert(a.x - n.x, a.y - n.y, 0f, 0f);
            }
        }

        public static void Frame(Color32 c, float w, float x, float y, float rw, float rh) =>
            Line(c, w, new Vector2(x, y), new Vector2(x + rw, y), new Vector2(x + rw, y + rh), new Vector2(x, y + rh), new Vector2(x, y));

        /// <summary>Un dibujo con su pivote en (x, y), a una unidad por píxel.</summary>
        public static void Pic(Sprite s, float x, float y, bool flip = false, int md = Plain, Color32? tint = null)
        {
            if (s == null) return;
            Use(s.texture, md);
            GL.Color(tint ?? new Color32(255, 255, 255, 255));
            var r = s.textureRect;
            float tw = s.texture.width, th = s.texture.height, px = s.pivot.x - s.textureRectOffset.x, py = s.pivot.y - s.textureRectOffset.y;
            float x0 = flip ? x + px : x - px, w = flip ? -r.width : r.width;
            Quad(x0, y - (r.height - py), w, r.height, r.x / tw, r.y / th, r.xMax / tw, r.yMax / th);
        }

        /// <summary>Una textura entera (o su trozo <paramref name="uv"/>) en el rectángulo.</summary>
        public static void Tex(Texture t, float x, float y, float w, float h, Rect uv, int md = Plain, float alpha = 1f)
        {
            Use(t, md);
            GL.Color(new Color(1f, 1f, 1f, alpha));
            Quad(x, y, w, h, uv.xMin, uv.yMin, uv.xMax, uv.yMax);
        }

        // ---------------- letras ----------------
        /// <summary>Letra gorda con la línea de base en y. al: -1 izquierda, 0 centro, 1 derecha. <paramref name="edge"/> = borde de tinta. <paramref name="maxW"/> encoge las frases largas.</summary>
        public static void Text(string s, float x, float y, float size, Color32 c, int al = 0, Color32? edge = null, float thick = 4f, float maxW = 0f)
        {
            if (string.IsNullOrEmpty(s)) return;
            var font = Font;
            float zoom = Mathf.Sqrt(Mathf.Abs(m.a * m.d - m.b * m.c));
            int px = Mathf.Clamp(Mathf.RoundToInt(size * zoom * pixels / 4f) * 4, 8, 240);
            Flush();   // pedir letras puede rehacer la textura de la fuente
            font.RequestCharactersInTexture(s, px, FontStyle.Normal);
            float k = size / px, wide = 0f;
            foreach (char ch in s) if (font.GetCharacterInfo(ch, out var ci, px)) wide += ci.advance;
            if (maxW > 0f && wide * k > maxW) k *= maxW / (wide * k);
            float x0 = x - wide * k * (al * 0.5f + 0.5f);
            if (edge.HasValue)
                for (int i = 0; i < 14; i++) { float a = i * Mathf.PI * 2f / 14f; Glyphs(font, s, px, k, x0 + Mathf.Cos(a) * thick * 0.5f, y + Mathf.Sin(a) * thick * 0.5f, edge.Value); }
            Glyphs(font, s, px, k, x0, y, c);
        }

        public static float TextWidth(string s, float size)
        {
            const int px = 64;
            var font = Font;
            Flush();
            font.RequestCharactersInTexture(s, px, FontStyle.Normal);
            float w = 0f;
            foreach (char ch in s) if (font.GetCharacterInfo(ch, out var ci, px)) w += ci.advance;
            return w * size / px;
        }

        private static void Glyphs(Font font, string s, int px, float k, float x, float y, Color32 c)
        {
            Use(font.material.mainTexture, Solid);
            GL.Color(c);
            foreach (char ch in s)
            {
                if (!font.GetCharacterInfo(ch, out var ci, px)) continue;
                float l = x + ci.minX * k, r = x + ci.maxX * k, t = y - ci.maxY * k, b = y - ci.minY * k;
                Vector2 tl = ci.uvTopLeft, tr = ci.uvTopRight, bl = ci.uvBottomLeft, br = ci.uvBottomRight;
                Vert(l, t, tl.x, tl.y); Vert(r, t, tr.x, tr.y); Vert(r, b, br.x, br.y);
                Vert(l, t, tl.x, tl.y); Vert(r, b, br.x, br.y); Vert(l, b, bl.x, bl.y);
                x += ci.advance * k;
            }
        }

        private static Font impact;
        /// <summary>Propia: la de los menús solo se crea al dibujar uno.</summary>
        private static Font Font => impact != null ? impact : impact = Font.CreateDynamicFontFromOSFont(new[] { "Impact", "Arial Black", "Arial" }, 48);
    }
}
