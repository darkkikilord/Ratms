using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>1.0 — SOMBRERO AL VIENTO: sale volando y, al rato, se saca otro igual de no se sabe dónde. Solo dibujo.</summary>
    public partial class RatAppearance
    {
        private float hatBackAt = -1f;
        public bool Hatless => hatBackAt >= 0f;

        private RatLook LookNow { get { var l = Look; if (Hatless) l.hat = RatLook.HatType.Ninguno; return l; } }
        private RatStyle StyleNow { get { var s = Style; if (Hatless) s.hat = 0; return s; } }

        /// <summary>Le vuela el sombrero. false = no llevaba (o ya iba sin él).</summary>
        public bool HatOff(Vector2 vel)
        {
            if (Hatless || Look.art != 0 || frames == null || sr == null || (Look.hat == RatLook.HatType.Ninguno && Style.hat == 0)) return false;
            var with = frames[(int)Frame.Idle0];
            hatBackAt = Time.time + 9f; Redraw();
            var hat = Difference(with, frames[(int)Frame.Idle0]);
            if (hat == null) return true;
            Vector2 at = (Vector2)sr.transform.position + Vector2.up * 0.75f * DrawScale;
            BodyParts.Throw(hat, at, vel + Random.insideUnitCircle, Random.Range(-420f, 420f), 0f, DrawScale, 0f, 0f);
            RatVoice.Say(movement, RatVoice.Kind.Panic);
            return true;
        }

        private void HatTick()
        {
            if (hatBackAt < 0f || Time.time < hatBackAt) return;
            hatBackAt = -1f; Redraw(); stretchVel += 2.4f;
            Sfx.Play(Sfx.Id.Pop, 0.35f, 0.1f);
            Fx.Sparks((Vector2)sr.transform.position + Vector2.up * 0.8f, 5, new Color(1f, 0.95f, 0.8f), 0.6f, 1.6f);
        }

        /// <summary>Los píxeles que tiene una y no la otra: el sombrero solo.</summary>
        private static Sprite Difference(Sprite a, Sprite b)
        {
            if (a == null || b == null || !a.texture.isReadable || !b.texture.isReadable) return null;
            var ra = a.textureRect; var rb = b.textureRect; int w = (int)ra.width, h = (int)ra.height;
            if ((int)rb.width != w || (int)rb.height != h) return null;
            var pa = a.texture.GetPixels((int)ra.x, (int)ra.y, w, h); var pb = b.texture.GetPixels((int)rb.x, (int)rb.y, w, h);
            int x0 = w, x1 = -1, y0 = h, y1 = -1;
            for (int i = 0; i < pa.Length; i++)
            {
                Color p = pa[i], q = pb[i];
                bool same = p.a < 0.1f || Mathf.Abs(p.a - q.a) + Mathf.Abs(p.r - q.r) + Mathf.Abs(p.g - q.g) + Mathf.Abs(p.b - q.b) < 0.06f;
                if (same) { pa[i] = Color.clear; continue; }
                int x = i % w, y = i / w; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            if (x1 - x0 < 2 || y1 - y0 < 1) return null;
            int cw = x1 - x0 + 1, ch = y1 - y0 + 1; var cut = new Color[cw * ch];
            for (int y = 0; y < ch; y++) System.Array.Copy(pa, (y + y0) * w + x0, cut, y * cw, cw);
            var tex = new Texture2D(cw, ch, TextureFormat.RGBA32, false) { filterMode = a.texture.filterMode };
            tex.SetPixels(cut); tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, cw, ch), new Vector2(0.5f, 0.5f), a.pixelsPerUnit);
        }
    }
}
