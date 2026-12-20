using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;
using UnityEngine.UI;

namespace Ratms.UI
{
    /// <summary>
    ///  0.50 — FONDO NUEVO DEL MENÚ PRINCIPAL: una escena de trinchera al
    ///  atardecer pintada en pixel-art (480×270, ×4) y animada:
    ///   · cielo de fuego a noche con estrellas y una LUNA DE QUESO,
    ///   · reflectores que barren el cielo y un biplano que cruza de vez en cuando,
    ///   · un pueblo en ruinas a lo lejos con ventanas encendidas, colinas con
    ///     árboles secos y postes de telégrafo,
    ///   · delante, la trinchera: sacos terreros, alambre de espino, cajas, un
    ///     farol y la bandera de la rata, con las ratas desfilando por el parapeto,
    ///   · pavesas que suben (y los obuses y el humo de siempre, de MenuDressing).
    ///  Todo por código, sin assets. Sustituye a la imagen de fondo de la escena.
    /// </summary>
    public class MenuScene050 : MonoBehaviour
    {
        private const int W = 480, H = 270;
        private RectTransform root;
        private RectTransform beamA, beamB, plane;
        private Image flag;
        private Sprite[] flagFrames;
        private readonly List<(RectTransform rt, Image img, float speed, float phase)> embers = new();
        private float planeX = -1f, nextPlane;
        private readonly System.Random rng = new(7);

        public static void Build(RectTransform layer, Transform background)
        {
            if (layer == null || layer.GetComponent<MenuScene050>() != null) return;
            var s = layer.gameObject.AddComponent<MenuScene050>();
            s.root = layer;
            if (background != null && background.GetComponent<Image>() is Image bg) bg.enabled = false;
            s.Make();
        }

        // ------------------------------------------------------------
        private static Sprite ToSprite(Color32[] px, int w, int h, Vector2 pivot)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(pivot.x / w, pivot.y / h), 100f);   // pivote en píxeles → normalizado
        }

        private Image Full(string name, Sprite s, int index)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            go.transform.SetSiblingIndex(index);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = s; img.raycastTarget = false;
            return img;
        }

        private Image Spot(string name, Sprite s, Vector2 anchor, Vector2 size, int index)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            go.transform.SetSiblingIndex(index);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            rt.pivot = s.pivot / s.rect.size;
            var img = go.AddComponent<Image>();
            img.sprite = s; img.raycastTarget = false;
            return img;
        }

        private void Make()
        {
            // Apagamos el tinte y el cielo viejos (la escena ya trae su luz)
            foreach (Transform c in root)
                if (c.name == "Tinte" || c.name == "CieloHumo") c.gameObject.SetActive(false);

            int i = 0;
            Full("Cielo", Sky(), i++);
            Spot("LunaDeQueso", CheeseMoon(), new Vector2(0.66f, 0.83f), new Vector2(230f, 230f), i++);
            var beam = Beam();
            beamA = Spot("Reflector1", beam, new Vector2(0.33f, 0.2f), new Vector2(160f, 900f), i++).rectTransform;
            beamB = Spot("Reflector2", beam, new Vector2(0.74f, 0.2f), new Vector2(160f, 900f), i++).rectTransform;
            var p = Spot("Biplano", WeaponArt.Plane(), new Vector2(0f, 0.86f), new Vector2(150f, 60f), i++);
            p.color = new Color(0.12f, 0.08f, 0.1f, 0.85f);   // a contraluz
            plane = p.rectTransform;
            Full("Lejos", FarLayer(), i++);
            Full("Medio", MidLayer(), i++);
            Full("Trinchera", FrontLayer(), i++);
            flagFrames = new[] { FlagFrame(0), FlagFrame(1), FlagFrame(2) };
            flag = Spot("Bandera", flagFrames[0], new Vector2(0.955f, 0.125f), new Vector2(28f * 4f, 36f * 4f), i++);
            var dot = SoftDot();
            for (int k = 0; k < 34; k++)
            {
                var e = Spot("Pavesa", dot, new Vector2((float)rng.NextDouble(), 0f), new Vector2(10f, 10f), root.childCount);
                embers.Add((e.rectTransform, e, 30f + (float)rng.NextDouble() * 60f, (float)rng.NextDouble() * 20f));
            }
            nextPlane = Time.time + 4f;

            // El LOGO (antes iba pintado en la imagen de fondo): letras de plantilla con sombra
            var shadow = MainMenuLook.NewText("TituloSombra", root, "RATMS", 250, new Color(0.08f, 0.04f, 0.03f, 0.85f), MainMenuLook.StencilTMP, outline: false);
            shadow.rectTransform.anchorMin = shadow.rectTransform.anchorMax = new Vector2(0.37f, 0.8f);
            shadow.rectTransform.anchoredPosition = new Vector2(10f, -12f);
            shadow.rectTransform.sizeDelta = new Vector2(1200f, 300f);
            title = MainMenuLook.NewText("Titulo", root, "RATMS", 250, new Color(0.86f, 0.3f, 0.18f, 1f), MainMenuLook.StencilTMP);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.37f, 0.8f);
            title.rectTransform.sizeDelta = new Vector2(1200f, 300f);
            title.characterSpacing = 6f; shadow.characterSpacing = 6f;
            titleShadow = shadow;
        }

        private TMPro.TextMeshProUGUI title, titleShadow;

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: MenuScene050.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            float t = Time.time;
            if (title != null)
            {
                float k = 1f + Mathf.Sin(t * 1.6f) * 0.015f;
                title.rectTransform.localScale = new Vector3(k, k, 1f);
                titleShadow.rectTransform.localScale = title.rectTransform.localScale;
                title.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 1.2f);
                titleShadow.rectTransform.localRotation = title.rectTransform.localRotation;
            }
            if (beamA != null) beamA.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.35f) * 32f + 8f);
            if (beamB != null) beamB.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.27f + 2f) * 30f - 10f);
            if (flag != null) flag.sprite = flagFrames[(int)(t * 6f) % flagFrames.Length];
            float h = root.rect.height, w = root.rect.width;
            foreach (var (rt, img, speed, phase) in embers)
            {
                float y = Mathf.Repeat(t * speed + phase * 40f, h * 0.7f);
                rt.anchoredPosition = new Vector2(Mathf.Sin(t * 0.8f + phase) * 40f, h * 0.12f + y);
                float a = Mathf.Clamp01(1f - y / (h * 0.7f));
                img.color = new Color(1f, 0.55f + 0.3f * Mathf.Sin(phase), 0.2f, a * 0.85f);
            }
            // Biplano cruzando el cielo de vez en cuando
            if (planeX < 0f && t >= nextPlane) planeX = 0f;
            if (planeX >= 0f && plane != null)
            {
                planeX += Time.deltaTime * 0.06f;
                plane.anchorMin = plane.anchorMax = new Vector2(planeX * 1.2f - 0.1f, 0.84f + Mathf.Sin(t * 2f) * 0.01f);
                if (planeX > 1f) { planeX = -1f; nextPlane = t + 12f + (float)rng.NextDouble() * 10f; }
            }
            else if (plane != null) plane.anchorMin = plane.anchorMax = new Vector2(-0.3f, 0.84f);
        }

        // ==============================================================
        //  PINTURA
        // ==============================================================
        private static Color32 L(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, Mathf.Clamp01(t));

        private Sprite Sky()
        {
            var px = new Color32[W * H];
            var c0 = new Color32(250, 150, 60, 255);   // horizonte en llamas
            var c1 = new Color32(200, 70, 60, 255);
            var c2 = new Color32(92, 40, 84, 255);
            var c3 = new Color32(26, 22, 52, 255);     // noche arriba
            for (int y = 0; y < H; y++)
            {
                float u = y / (float)(H - 1);
                Color32 c = u < 0.25f ? L(c0, c1, u / 0.25f) : u < 0.55f ? L(c1, c2, (u - 0.25f) / 0.3f) : L(c2, c3, (u - 0.55f) / 0.45f);
                // bandas de color (pixel-art: degradado a escalones)
                if (((y / 3) + 0) % 7 == 0 && u > 0.2f) c = L(c, c3, 0.04f);
                for (int x = 0; x < W; x++) px[y * W + x] = c;
            }
            var r = new System.Random(11);
            for (int k = 0; k < 140; k++)
            {
                int x = r.Next(W), y = (int)(H * (0.55f + 0.45f * (float)r.NextDouble()));
                px[y * W + x] = new Color32(255, 246, 220, (byte)(140 + r.Next(115)));
            }
            return ToSprite(px, W, H, Vector2.zero);
        }

        private static Sprite CheeseMoon()
        {
            const int S = 64;
            var px = new Color32[S * S];
            var r = new System.Random(3);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32f, 32f));
                    if (d < 22f) px[y * S + x] = (x + y) < 50 ? new Color32(255, 230, 120, 255) : new Color32(240, 196, 80, 255);
                    else if (d < 31f) px[y * S + x] = new Color32(255, 220, 140, (byte)(70 * (1f - (d - 22f) / 9f)));
                }
            for (int k = 0; k < 7; k++)   // agujeros del queso
            {
                int cx = 18 + r.Next(28), cy = 18 + r.Next(28), rr = 2 + r.Next(3);
                for (int y = cy - rr; y <= cy + rr; y++)
                    for (int x = cx - rr; x <= cx + rr; x++)
                        if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= rr * rr && Vector2.Distance(new Vector2(x, y), new Vector2(32, 32)) < 21f)
                            px[y * S + x] = (x - cx + y - cy) > 0 ? new Color32(210, 160, 50, 255) : new Color32(190, 140, 40, 255);
            }
            return ToSprite(px, S, S, new Vector2(32f, 32f));
        }

        private static Sprite Beam()
        {
            const int BW = 40, BH = 200;
            var px = new Color32[BW * BH];
            for (int y = 0; y < BH; y++)
            {
                float half = 2f + y * 0.09f;
                for (int x = 0; x < BW; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - BW * 0.5f) / half;
                    if (d > 1f) continue;
                    float a = (1f - d) * (1f - y / (float)BH) * 0.35f;
                    px[y * BW + x] = new Color32(255, 246, 200, (byte)(a * 255f));
                }
            }
            return ToSprite(px, BW, BH, new Vector2(BW * 0.5f, 0f));
        }

        private static Sprite SoftDot()
        {
            const int S = 8;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(4f, 4f)) / 4f;
                px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(1f - d) * 255f));
            }
            return ToSprite(px, S, S, new Vector2(4f, 4f));
        }

        private static int Hill(int x, float baseH, float amp, float f, float seed) =>
            Mathf.RoundToInt(baseH + amp * (Mathf.PerlinNoise(x * f + seed, seed * 0.3f) - 0.5f) * 2f);

        private Sprite FarLayer()
        {
            var px = new Color32[W * H];
            var hill = new Color32(84, 46, 78, 255);
            var town = new Color32(62, 34, 62, 255);
            var win = new Color32(255, 190, 90, 255);
            for (int x = 0; x < W; x++) { int top = Hill(x, 78, 14, 0.012f, 4f); for (int y = 0; y < top; y++) px[y * W + x] = hill; }
            // Pueblo en ruinas: casas con tejados rotos, campanario y ventanas encendidas
            var r = new System.Random(21);
            int bx = 40;
            while (bx < W - 40)
            {
                int bw = 14 + r.Next(18), bh = 16 + r.Next(26);
                int ground = Hill(bx + bw / 2, 78, 14, 0.012f, 4f) - 2;
                for (int x = bx; x < bx + bw; x++)
                {
                    int top = ground + bh - (r.Next(4) == 0 ? r.Next(6) : 0);   // tejado mellado
                    for (int y = ground; y < top; y++) px[y * W + x] = town;
                }
                for (int wy = ground + 4; wy < ground + bh - 4; wy += 7)
                    for (int wx = bx + 3; wx < bx + bw - 3; wx += 6)
                        if (r.Next(3) == 0) { px[wy * W + wx] = win; px[wy * W + wx + 1] = win; px[(wy + 1) * W + wx] = win; px[(wy + 1) * W + wx + 1] = win; }
                if (r.Next(5) == 0)   // campanario con su cruz
                {
                    int cx = bx + bw / 2;
                    for (int y = ground + bh; y < ground + bh + 22; y++) for (int x = cx - 3; x <= cx + 3 - (y - ground - bh) / 8; x++) px[y * W + x] = town;
                }
                bx += bw + 6 + r.Next(30);
            }
            return ToSprite(px, W, H, Vector2.zero);
        }

        private Sprite MidLayer()
        {
            var px = new Color32[W * H];
            var hill = new Color32(46, 26, 42, 255);
            for (int x = 0; x < W; x++) { int top = Hill(x, 56, 10, 0.02f, 9f); for (int y = 0; y < top; y++) px[y * W + x] = hill; }
            var r = new System.Random(33);
            // Árboles secos
            for (int k = 0; k < 6; k++)
            {
                int x0 = 20 + r.Next(W - 40), g = Hill(x0, 56, 10, 0.02f, 9f);
                for (int y = g; y < g + 26; y++) { px[y * W + x0] = hill; px[y * W + x0 + 1] = hill; }
                for (int b = 0; b < 4; b++)
                {
                    int by = g + 12 + b * 4, dir = b % 2 == 0 ? 1 : -1;
                    for (int s = 0; s < 8; s++) px[(by + s / 2) * W + x0 + dir * s] = hill;
                }
            }
            // Postes de telégrafo con su cable
            int prevX = -1, prevY = 0;
            for (int x0 = 10; x0 < W; x0 += 70)
            {
                int g = Hill(x0, 56, 10, 0.02f, 9f), top = g + 30;
                for (int y = g; y < top; y++) px[y * W + x0] = hill;
                for (int x = x0 - 4; x <= x0 + 4; x++) px[(top - 3) * W + x] = hill;
                if (prevX >= 0)
                    for (int x = prevX; x <= x0; x++)
                    {
                        float u = (x - prevX) / (float)(x0 - prevX);
                        int y = Mathf.RoundToInt(Mathf.Lerp(prevY, top - 3, u) - Mathf.Sin(u * Mathf.PI) * 5f);
                        px[y * W + x] = new Color32(30, 18, 28, 255);
                    }
                prevX = x0; prevY = top - 3;
            }
            return ToSprite(px, W, H, Vector2.zero);
        }

        private Sprite FrontLayer()
        {
            var px = new Color32[W * H];
            var dirt = new Color32(58, 36, 26, 255); var dirtD = new Color32(40, 24, 18, 255); var dirtL = new Color32(84, 54, 36, 255);
            var bag = new Color32(176, 148, 98, 255); var bagD = new Color32(122, 98, 62, 255); var bagL = new Color32(204, 178, 126, 255);
            var wood = new Color32(110, 72, 42, 255); var woodD = new Color32(70, 44, 26, 255);
            var wire = new Color32(36, 30, 30, 255);
            const int parapet = 36;   // donde andan las ratas del desfile (13,5 % del alto)
            var r = new System.Random(55);
            // Tierra de la trinchera
            for (int x = 0; x < W; x++)
            {
                int top = parapet - 4 + (int)(Mathf.PerlinNoise(x * 0.08f, 1f) * 3f);
                for (int y = 0; y < top; y++)
                {
                    Color32 c = (r.Next(9) == 0) ? dirtD : (r.Next(14) == 0 ? dirtL : dirt);
                    px[y * W + x] = c;
                }
            }
            // Fila de sacos terreros a lo largo del parapeto
            for (int x0 = -6; x0 < W; x0 += 14)
            {
                int off = ((x0 / 14) % 2) * 3;
                for (int y = parapet - 8; y < parapet; y++)
                    for (int x = x0 + off; x < x0 + off + 13; x++)
                    {
                        if (x < 0 || x >= W) continue;
                        float nx = (x - (x0 + off + 6.5f)) / 6.5f, ny = (y - (parapet - 4f)) / 4f;
                        if (nx * nx + ny * ny > 1.05f) continue;
                        px[y * W + x] = ny > 0.4f ? bagL : (nx * nx + ny * ny > 0.75f ? bagD : bag);
                    }
            }
            // Revestimiento de tablones bajo los sacos
            for (int x = 0; x < W; x++)
                for (int y = parapet - 20; y < parapet - 8; y++)
                    if (y >= 0) px[y * W + x] = (y % 4 == 0 || x % 23 == 0) ? woodD : wood;
            // Postes con alambre de espino
            for (int x0 = 12; x0 < W; x0 += 46)
            {
                for (int y = parapet; y < parapet + 16; y++) { px[y * W + x0] = woodD; px[y * W + x0 + 1] = woodD; }
                for (int x = x0; x < Mathf.Min(W, x0 + 46); x++)
                {
                    int y1 = parapet + 13 + Mathf.RoundToInt(Mathf.Sin((x - x0) * 0.3f) * 1.5f);
                    int y2 = parapet + 7 + Mathf.RoundToInt(Mathf.Cos((x - x0) * 0.35f) * 1.5f);
                    px[y1 * W + x] = wire; px[y2 * W + x] = wire;
                    if ((x - x0) % 6 == 3) { px[(y1 + 1) * W + x] = wire; px[(y1 - 1) * W + x] = wire; px[(y2 + 1) * W + x] = wire; }
                }
            }
            // Cajas de munición (una con queso) y un farol encendido
            void Box(int x0, int y0, int bw, int bh, Color32 c, Color32 d)
            {
                for (int y = y0; y < y0 + bh; y++) for (int x = x0; x < x0 + bw; x++)
                    px[y * W + x] = (x == x0 || x == x0 + bw - 1 || y == y0 || y == y0 + bh - 1 || (x - x0) == bw / 2) ? d : c;
            }
            Box(30, 6, 22, 12, wood, woodD);
            Box(56, 6, 16, 10, new Color32(96, 104, 62, 255), new Color32(60, 66, 40, 255));
            for (int y = 18; y < 24; y++) for (int x = 34 + (y - 18); x < 48; x++) px[y * W + x] = new Color32(250, 204, 70, 255);   // cuña de queso encima
            int lx = 120;
            for (int y = 6; y < 16; y++) for (int x = lx; x < lx + 6; x++) px[y * W + x] = (x == lx || x == lx + 5) ? woodD : new Color32(255, 214, 110, 255);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)   // halo del farol
            {
                if (px[y * W + x].a != 0) continue;
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(lx + 3, 11)) / 22f;
                if (d < 1f) px[y * W + x] = new Color32(255, 200, 100, (byte)((1f - d) * (1f - d) * 90f));
            }
            return ToSprite(px, W, H, Vector2.zero);
        }

        private static Sprite FlagFrame(int f)
        {
            const int FW = 28, FH = 36;
            var px = new Color32[FW * FH];
            for (int y = 0; y < FH; y++) { px[y * FW + 1] = new Color32(70, 44, 26, 255); px[y * FW + 2] = new Color32(70, 44, 26, 255); }
            var red = new Color32(200, 50, 46, 255); var redD = new Color32(150, 34, 32, 255); var cheese = new Color32(250, 204, 70, 255);
            for (int x = 3; x < 25; x++)
            {
                int wave = Mathf.RoundToInt(Mathf.Sin((x * 0.35f) + f * 2.1f) * 1.5f);
                for (int y = 22; y < 34; y++)
                {
                    int yy = y + wave;
                    if (yy < 0 || yy >= FH) continue;
                    bool emblem = Mathf.Abs(x - 13) + Mathf.Abs(y - 28) < 4;
                    px[yy * FW + x] = emblem ? cheese : ((x + f) % 7 == 0 ? redD : red);
                }
            }
            return ToSprite(px, FW, FH, new Vector2(1.5f, 0f));
        }
    }
}
