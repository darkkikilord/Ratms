using Ratms.World;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.23 — LA CUERDA: trenzada, se comba con el balanceo y se tensa con el tirón; sale disparada con su garfio y la rata la agarra con las dos patas. Solo dibujo.</summary>
    public partial class NetworkNinjaRope
    {
        public bool Hanging => attachedNet.Value;
        /// <summary>Pruebas: cuánto se ha llegado a combar y si se ve el garfio.</summary>
        public float MaxSag { get; private set; }
        public bool HookShown => hookSr != null && hookSr.enabled;
        private const int Points = 18; private const float FlyTime = 0.13f;
        private static Material braid; private SpriteRenderer hookSr; private WeaponGrip.Rig rig; private RatAppearance look;
        private float flyFrom, sag, sagVel, stretchK, lastLen; private Vector2 lastHand; private bool landed; private readonly Vector3[] pts = new Vector3[Points];

        private static Material Braid()
        {
            if (braid != null) return braid;
            const int w = 16, h = 8; var p = new Pix(w, h); Color32 ink = Pix.Hex(0x2a1d12), lo = Pix.Hex(0x8d6a38), mid = Pix.Hex(0xbf9552), hi = Pix.Hex(0xe8c888);
            for (int x = 0; x < w; x++) for (int y = 0; y < h; y++)
                {
                    int s = (x + y) % 8; p.Set(x, y, y == 0 || y == h - 1 ? ink : s == 0 ? ink : s < 3 ? hi : s < 6 ? mid : lo);
                }
            var tex = SceneryTex.Texture(p, true); tex.filterMode = FilterMode.Point; tex.wrapMode = TextureWrapMode.Repeat;
            return braid = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex, hideFlags = HideFlags.DontSave };
        }

        private void DrawRope()
        {
            bool on = attachedNet.Value;
            if (on && line == null)
            {
                var go = new GameObject("NinjaRope"); line = go.AddComponent<LineRenderer>(); line.sharedMaterial = Braid(); line.textureMode = LineTextureMode.Tile; line.textureScale = new Vector2(2f, 1f);
                line.widthMultiplier = 0.115f; line.positionCount = Points; line.numCornerVertices = 2; line.sortingOrder = 55; go.SetActive(false);
                hookSr = new GameObject("Garfio").AddComponent<SpriteRenderer>(); GameLights.Light(hookSr); hookSr.sprite = ItemArt.Hook(); hookSr.sortingOrder = 56; hookSr.enabled = false;
            }
            if (line == null) return;
            if (look == null) look = GetComponent<RatAppearance>();
            if (!on) { if (line.gameObject.activeSelf) { line.gameObject.SetActive(false); hookSr.enabled = false; WeaponGrip.Hide(rig, look); } return; }
            float dt = Mathf.Max(0.0001f, Mathf.Min(Time.deltaTime, 0.05f)); Vector2 body = Body(), anchor = anchorNet.Value, dir = anchor - body; float len = Mathf.Max(0.05f, dir.magnitude); dir /= len; Vector2 side = new(-dir.y, dir.x), hand = body + dir * Mathf.Min(0.5f, len * 0.6f);
            if (!line.gameObject.activeSelf) { line.gameObject.SetActive(true); hookSr.enabled = true; flyFrom = Time.time; landed = false; sag = 0.35f; sagVel = 0f; lastHand = hand; lastLen = len; }

            // La comba: la curva se queda atrás cuando la rata se balancea, y un tirón la pone tiesa
            Vector2 v = (hand - lastHand) / dt; lastHand = hand; float across = Vector2.Dot(v, side), pull = (len - lastLen) / dt; lastLen = len;
            float slack = Mathf.Clamp(-across * 0.045f, -0.42f, 0.42f) * Mathf.Clamp01(len / 2.5f);
            sagVel += (slack - sag) * 190f * dt; sagVel *= Mathf.Exp(-6f * dt); sag = Mathf.Clamp(sag + sagVel * dt, -0.7f, 0.7f); MaxSag = Mathf.Max(MaxSag, Mathf.Abs(sag));
            stretchK = Mathf.Lerp(stretchK, Mathf.Clamp01(Mathf.Abs(pull) * 0.2f + v.magnitude * 0.05f), 8f * dt);

            float fly = Mathf.Clamp01((Time.time - flyFrom) / FlyTime); Vector2 tip = Vector2.Lerp(hand, anchor, fly);
            if (fly >= 1f && !landed)
            {
                landed = true; sagVel += 9f; Fx.Dust(anchor, -dir, 8); Fx.Pebbles(anchor - dir * 0.05f, 5); Sfx.Play(Sfx.Id.Metal, 0.35f, 0.1f);
            }
            for (int i = 0; i < Points; i++)
            {
                float k = i / (Points - 1f); Vector2 p = Vector2.Lerp(hand, tip, k) + side * (Mathf.Sin(k * Mathf.PI) * sag);
                if (fly < 1f) p += side * (Mathf.Sin(k * 17f + Time.time * 60f) * 0.13f * Mathf.Sin(k * Mathf.PI));   // recién lanzada, culebrea
                pts[i] = new Vector3(p.x, p.y, 0f);
            }
            line.SetPositions(pts); line.widthMultiplier = 0.115f * (1f - 0.22f * stretchK);
            var a = GameLights.Level >= 2 ? Color.white : GameLights.Ambient; var tint = new Color(Mathf.Sqrt(a.r), Mathf.Sqrt(a.g), Mathf.Sqrt(a.b), 1f); line.startColor = line.endColor = tint;
            Vector2 end = pts[Points - 1] - pts[Points - 3]; hookSr.transform.SetPositionAndRotation(tip - dir * 0.34f, Quaternion.Euler(0f, 0f, Mathf.Atan2(end.y, end.x) * Mathf.Rad2Deg - 90f));
            WeaponGrip.Reach(ref rig, look, hand, hand + dir * 0.17f);
        }

        private void RopeGone() { WeaponGrip.Clear(rig); if (hookSr != null) Destroy(hookSr.gameObject); }
    }
}
