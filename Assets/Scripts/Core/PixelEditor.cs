using System;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.50 — EDITOR DE PÍXELES: dibuja tu rata a mano (32×32, 15 colores).
    ///  Se abre desde "Mi equipo" con «Pintar». Herramientas: lápiz (clic
    ///  izquierdo), goma (clic derecho), cubo de pintura, espejo, "plantilla"
    ///  (empieza desde la rata que ya tenías) y borrar todo. Las guías marcan
    ///  dónde van los pies y el centro del cuerpo. Al guardar, la rata usa el
    ///  dibujo (ver <see cref="CustomRatArt"/>) y en las partidas online los
    ///  demás también lo ven.
    /// </summary>
    public class PixelEditor : MonoBehaviour
    {
        public Action OnClose;
        private const int S = CustomRatArt.S;
        private int slot;
        private ulong baseLook;
        private byte[] px = new byte[S * S];
        private byte color = 1;
        private bool fill;
        private float animT;

        public void Open(int ratSlot, ulong look)
        {
            slot = ratSlot;
            baseLook = look;
            var saved = CustomRatArt.LoadSlot(slot);
            if (saved != null) px = saved; else Template();
        }

        /// <summary>Empieza desde la rata dibujada por piezas (se pasa a la paleta).</summary>
        private void Template()
        {
            var l = RatLook.Unpack(baseLook == 0 ? RatLook.Random(new System.Random()).Pack() : baseLook);
            l.art = 0;
            var spr = RatAppearance.Preview(l.Pack(), RatAppearance.ColorForTeam(0));
            var tex = spr.texture;
            var r = spr.textureRect;
            Color32[] src;
            try { src = tex.GetPixels32(); } catch { return; }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int sx = (int)r.x + (x * 2 + 1) * (int)r.width / (S * 2), sy = (int)r.y + (y * 2 + 1) * (int)r.height / (S * 2);   // 0.99.9: la rata va a 48
                    var c = src[sy * tex.width + sx];
                    px[y * S + x] = c.a < 200 ? (byte)0 : Nearest(c);
                }
        }

        private static byte Nearest(Color32 c)
        {
            int best = 1, bd = int.MaxValue;
            for (int i = 1; i < CustomRatArt.Palette.Length; i++)
            {
                var p = CustomRatArt.Palette[i];
                int d = (p.r - c.r) * (p.r - c.r) + (p.g - c.g) * (p.g - c.g) + (p.b - c.b) * (p.b - c.b);
                if (d < bd) { bd = d; best = i; }
            }
            return (byte)best;
        }

        private void Flood(int x, int y, byte to)
        {
            byte from = px[y * S + x];
            if (from == to) return;
            var q = new System.Collections.Generic.Queue<int>();
            q.Enqueue(y * S + x);
            while (q.Count > 0)
            {
                int i = q.Dequeue();
                if (px[i] != from) continue;
                px[i] = to;
                int cx = i % S, cy = i / S;
                if (cx > 0) q.Enqueue(i - 1); if (cx < S - 1) q.Enqueue(i + 1);
                if (cy > 0) q.Enqueue(i - S); if (cy < S - 1) q.Enqueue(i + S);
            }
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: PixelEditor.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            TrenchGUI.Begin(1140f, 860f);
            Flat.FullScreen();
            TrenchGUI.Dim(0.35f);
            var r = new Rect((TrenchGUI.VW - 1100f) * 0.5f, (TrenchGUI.VH - 820f) * 0.5f, 1100f, 820f);
            TrenchGUI.Panel(r);
            TrenchGUI.Title(new Rect(r.x, r.y + 14f, r.width, 50f), Loc.F("PINTA TU RATA {0}", slot + 1));
            TrenchGUI.Small(new Rect(r.x + 40f, r.y + 64f, r.width - 80f, 30f), "Clic izquierdo pinta, clic derecho borra. La línea roja son los pies y la azul el centro del cuerpo.");

            // ---- Lienzo ----
            const float cell = 19f;
            var canvas = new Rect(r.x + 40f, r.y + 110f, cell * S, cell * S);
            var e = Event.current;
            GUI.color = new Color(0.16f, 0.14f, 0.12f, 1f);
            GUI.DrawTexture(canvas, Texture2D.whiteTexture);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    var cr = new Rect(canvas.x + x * cell, canvas.y + (S - 1 - y) * cell, cell - 1f, cell - 1f);
                    byte i = px[y * S + x];
                    GUI.color = i == 0 ? (((x + y) % 2 == 0) ? new Color(0.24f, 0.22f, 0.2f) : new Color(0.2f, 0.18f, 0.16f)) : (Color)CustomRatArt.Palette[i];
                    GUI.DrawTexture(cr, Texture2D.whiteTexture);
                }
            // Guías
            GUI.color = new Color(1f, 0.3f, 0.3f, 0.7f);
            GUI.DrawTexture(new Rect(canvas.x, canvas.y + (S - 1) * cell, canvas.width, 2f), Texture2D.whiteTexture);
            GUI.color = new Color(0.4f, 0.7f, 1f, 0.6f);
            GUI.DrawTexture(new Rect(canvas.x + 14.5f * cell, canvas.y, 2f, canvas.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && canvas.Contains(e.mousePosition))
            {
                int x = Mathf.Clamp((int)((e.mousePosition.x - canvas.x) / cell), 0, S - 1);
                int y = S - 1 - Mathf.Clamp((int)((e.mousePosition.y - canvas.y) / cell), 0, S - 1);
                byte to = e.button == 1 ? (byte)0 : color;
                if (fill && e.type == EventType.MouseDown) Flood(x, y, to);
                else if (!fill) px[y * S + x] = to;
                e.Use();
            }

            // ---- Paleta ----
            float px0 = canvas.xMax + 30f, py = canvas.y;
            TrenchGUI.Label(new Rect(px0, py, 300f, 30f), "Colores");
            py += 36f;
            for (int i = 1; i < CustomRatArt.Palette.Length; i++)
            {
                var sw = new Rect(px0 + ((i - 1) % 5) * 52f, py + ((i - 1) / 5) * 52f, 46f, 46f);
                GUI.color = i == color ? (Color)Flat.Red : (Color)Flat.Ink;
                GUI.DrawTexture(new Rect(sw.x - 3f, sw.y - 3f, sw.width + 6f, sw.height + 6f), Texture2D.whiteTexture);
                GUI.color = CustomRatArt.Palette[i];
                GUI.DrawTexture(sw, Texture2D.whiteTexture);
                GUI.color = Color.white;
                if (GUI.Button(sw, GUIContent.none, GUIStyle.none)) color = (byte)i;
            }
            py += 3 * 52f + 16f;

            // ---- Herramientas ----
            if (TrenchGUI.Button(new Rect(px0, py, 125f, 44f), "Lápiz", !fill)) fill = false;
            if (TrenchGUI.Button(new Rect(px0 + 135f, py, 125f, 44f), "Cubo", fill)) fill = true;
            py += 52f;
            if (TrenchGUI.Button(new Rect(px0, py, 125f, 44f), "Espejo"))
                for (int y = 0; y < S; y++) for (int x = 0; x < S / 2; x++) { int a = y * S + x, b = y * S + (S - 1 - x); (px[a], px[b]) = (px[b], px[a]); }
            if (TrenchGUI.Button(new Rect(px0 + 135f, py, 125f, 44f), "Plantilla")) Template();
            py += 52f;
            if (TrenchGUI.Button(new Rect(px0, py, 260f, 44f), "Borrar todo")) Array.Clear(px, 0, px.Length);
            py += 60f;

            // ---- Vista previa animada ----
            if (e.type == EventType.Repaint)
            {
            animT += Time.unscaledDeltaTime;
            int frame = 3 + (int)(animT * 6f) % 4;
            var spr = CustomRatArt.ToSprite(px, RatAppearance.ColorForTeam(0), frame % 2 == 0 ? 1 : -1, frame % 2, false, new Vector2(14.5f, 1f));
            var tr = spr.textureRect;
            GUI.DrawTextureWithTexCoords(new Rect(px0 + 40f, py, 180f, 180f), spr.texture,
                new Rect(tr.x / spr.texture.width, tr.y / spr.texture.height, tr.width / spr.texture.width, tr.height / spr.texture.height));
            Destroy(spr.texture); Destroy(spr);
            }

            // ---- Guardar / quitar / cancelar ----
            float by = r.yMax - 70f;
            if (TrenchGUI.Button(new Rect(r.x + 40f, by, 300f, 52f), "Guardar y usar", big: true))
            {
                CustomRatArt.SaveSlot(slot, (byte[])px.Clone());
                var l = RatLook.Unpack(baseLook == 0 ? RatLook.Random(new System.Random()).Pack() : baseLook);
                l.art = (byte)(slot + 1);   // "el dibujo de mi rata N"
                TeamProfile.SetLook(slot, l.Pack());
                PlayerPrefs.Save();
                Close();
            }
            if (TrenchGUI.Button(new Rect(r.x + 360f, by, 300f, 52f), "No usar dibujo"))
            {
                var l = RatLook.Unpack(baseLook);
                if (baseLook != 0) { l.art = 0; TeamProfile.SetLook(slot, l.Pack()); }
                Close();
            }
            if (TrenchGUI.Button(new Rect(r.xMax - 340f, by, 300f, 52f), "Cancelar", dark: true) ||
                (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) || TrenchGUI.PadBack()) Close();
            TrenchGUI.End();
        }

        private void Close()
        {
            OnClose?.Invoke();
            Destroy(this);
        }
    }
}
