using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — El calambrazo por rayos X (y salir tiesa con los pelos de punta), coger aire como una dragona, la careta de soldar y el muelle. Solo dibujo.</summary>
    public partial class RatAppearance
    {
        /// <summary>Pruebas.</summary>
        public static int TestXRay, TestMasks;
        private SpriteRenderer frizz28, mask28; private float zapFrom = -9f, zapUntil = -9f, nextBolt, nextSinge, breathFrom = -9f, breathLen = 1f, springFrom = -9f; private Vector2 breathDir; private bool maskWas, gummed = true;

        public void Zap(float seconds) { zapFrom = Time.time; zapUntil = Time.time + seconds; nextBolt = 0f; RatVoice.Say(movement, RatVoice.Kind.Panic); }
        public void Breathe(float seconds, Vector2 dir) { breathFrom = Time.time; breathLen = seconds; breathDir = dir.normalized; MakeFace(Face.Gulp, seconds); }
        public void SpringUp(float _) { springFrom = Time.time; gummed = false; }

        private void Show28Tick(bool alive, float side, Vector2 head)
        {
            float t = Time.time; ZapTick(alive, side, head, t); BreathTick(alive, side, t); MaskTick(alive, side, head); SpringTick(alive, t); DisasterTick(alive, side, head);
        }
        private void Show28Clear() { foreach (var s in new[] { frizz28, mask28 }) if (s != null) Destroy(s.gameObject); DisasterClear(); }

        private void ZapTick(bool alive, float side, Vector2 head, float t)
        {
            bool now = alive && t < zapUntil, after = alive && !now && t < zapUntil + 3.2f; bool puffed = now || after;
            if (puffed && frizz28 == null) frizz28 = GadgetArt.New("PelosDePunta", WeaponArt.Frizz(), sr.sortingOrder + 1); if (frizz28 != null && frizz28.enabled != after) frizz28.enabled = after; if (!puffed) return;
            var tr = sr.transform;
            if (now)
            {
                tr.position += new Vector3(Mathf.Sin(t * 140f) * 0.035f, Mathf.Abs(Mathf.Sin(t * 95f)) * 0.05f, 0f); bool bones = Mathf.Repeat(t - zapFrom, 0.17f) < 0.11f;
                if (bones) { TestXRay++; sr.sprite = WeaponArt.XRayRat((int)(t * 18f)); } else { var f = FaceFrame(Face.Shock, Frame.Air); if (f != null) sr.sprite = f; }
                sr.color = Color.white; Vector2 mid = (Vector2)tr.position + Vector2.up * 0.4f * DrawScale; GameLights.Add(mid, 3.2f, new Color(0.6f, 0.85f, 1f), bones ? 2.4f : 1f);
                if (t >= nextBolt)
                {
                    nextBolt = t + 0.06f; float a = Random.value * Mathf.PI * 2f; var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f); Fx.ZigZap(mid + u * 0.25f * DrawScale, mid + u * Random.Range(0.6f, 0.95f) * DrawScale);
                    Sfx.PlayPitched(Sfx.Id.Crackle, 0.3f, Random.Range(0.8f, 1.5f)); if (Random.value < 0.4f) Fx.Sparks(mid + u * 0.5f, 2, new Color(0.7f, 0.92f, 1f, 1f), 1f, 4f); CameraFollow.Instance?.Shake(0.05f, 0.08f);
                }
                return;
            }
            float left = zapUntil + 3.2f - t; bool air = Mathf.Abs(vy) > 0.6f || Mathf.Abs(vx) > 2.2f;
            if (air && t < zapUntil + 1.6f) { var f = FaceFrame(Face.Shock, Frame.Air); if (f != null) sr.sprite = movement.Body.visual >= FineFrom ? Fine(f) : f; }   // tiesa como un palo
            float soot = Mathf.Clamp01(left / 0.8f); sr.color *= Color.Lerp(Color.white, new Color(0.42f, 0.4f, 0.44f), soot);
            frizz28.sortingOrder = sr.sortingOrder + 1; frizz28.flipX = side < 0f; Vector3 top = tr.position + tr.rotation * new Vector3(side * 0.12f, 0.86f, 0f) * DrawScale; frizz28.transform.SetPositionAndRotation(top, tr.rotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 30f) * 2f)); frizz28.transform.localScale = Vector3.one * (0.8f * DrawScale * Mathf.Clamp01(left / 0.3f));
            if (t >= nextSinge) { nextSinge = t + Random.Range(0.07f, 0.18f); Fx.Singe(head + new Vector2(Random.Range(-0.4f, 0.05f), Random.Range(-0.2f, 0.1f)) * DrawScale); }
        }

        private void BreathTick(bool alive, float side, float t)
        {
            float k = (t - breathFrom) / breathLen; if (!alive || k < 0f || k > 1.35f) return; var tr = sr.transform; Vector2 mouth = (Vector2)tr.position + new Vector2(side * 0.45f, 0.55f) * DrawScale;
            if (k <= 1f)
            {
                float puff = Mathf.SmoothStep(0f, 1f, k); var s = tr.localScale; s.x *= 1f + 0.42f * puff; s.y *= 1f + 0.2f * puff; tr.localScale = s; tr.rotation = Quaternion.Euler(0f, 0f, side * 13f * puff) * tr.rotation; tr.position += new Vector3(-side * 0.1f * puff + Mathf.Sin(t * 60f) * 0.015f * puff, 0f, 0f);
                sr.color *= Color.Lerp(Color.white, new Color(1f, 0.62f, 0.45f), puff); Fx.Inhale(mouth, breathDir, k); GameLights.Add(mouth, 1f + 1.4f * k, GameLights.Fire, 1.8f * k); return;
            }
            float b = 1f - (k - 1f) / 0.35f; tr.rotation = Quaternion.Euler(0f, 0f, -side * 20f * b) * tr.rotation; var q = tr.localScale; q.y *= 1f - 0.14f * b; tr.localScale = q; tr.position += new Vector3(side * 0.1f * b, 0f, 0f); MakeFace(Face.Angry, 0.2f);   // ¡y lo escupe!
        }

        private void MaskTick(bool alive, float side, Vector2 head)
        {
            bool on = alive && arms26 != null && arms26.Torching; if (on && mask28 == null) mask28 = GadgetArt.New("Careta", WeaponArt.WeldMask(), sr.sortingOrder + 2);
            if (mask28 == null) return; if (on != maskWas) { maskWas = on; mask28.enabled = on; if (on) { TestMasks++; Sfx.Play(Sfx.Id.Metal, 0.5f, 0.1f); } } if (!on) return;
            mask28.sortingOrder = sr.sortingOrder + 2; mask28.flipX = side < 0f; mask28.transform.SetPositionAndRotation(head + new Vector2(-side * 0.02f, -0.06f + Mathf.Sin(Time.time * 50f) * 0.008f) * DrawScale, sr.transform.rotation); mask28.transform.localScale = Vector3.one * (0.92f * DrawScale);
            GameLights.Add(head + arms26.TorchDir * 0.6f, 2.2f, new Color(0.55f, 0.78f, 1f), 1.3f + 0.5f * Mathf.Sin(Time.time * 70f));
        }

        private void SpringTick(bool alive, float t)
        {
            float k = t - springFrom; if (!alive || k > 1.2f) return; var tr = sr.transform;
            if (k < NetworkTrenchArsenal.SpringWait) { float h = SpringShow.Height(k), low = Mathf.Clamp01(1f - h / 0.7f); tr.position += Vector3.up * h; var s = tr.localScale; s.y *= 1f - 0.45f * low; s.x *= 1f + 0.35f * low; tr.localScale = s; MakeFace(Face.Gulp, 0.2f); return; }
            if (!gummed) { gummed = true; stretchVel += 9f; RatVoice.Say(movement, RatVoice.Kind.Gasp); } float g = Mathf.Exp(-(k - NetworkTrenchArsenal.SpringWait) * 4.2f); var z = tr.localScale; z.y *= 1f + 0.75f * g; z.x *= 1f - 0.36f * g; tr.localScale = z;   // como un chicle
        }
    }
}
