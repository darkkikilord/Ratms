using System.Collections.Generic;
using Ratms.World;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.22 — LAS PATAS QUE SUJETAN EL ARMA. Cada fotograma, con el arma ya colocada
    ///  (<see cref="WeaponFeel"/>), dobla dos brazos del hombro a su sitio en el arma: la de
    ///  delante en el gatillo y la de atrás más adelante, por detrás del cuerpo. Es solo dibujo:
    ///  no cambia de dónde sale el tiro.
    /// </summary>
    public static class WeaponGrip
    {
        internal sealed class Arm { public SpriteRenderer upper, fore, paw; }
        public sealed class Rig
        {
            internal readonly Arm[] arms = { new(), new() };
            internal bool shown;
            public int paws;   // cuántas se ven (pruebas)
        }

        /// <summary>Dónde se agarra (en píxeles del dibujo del arma, contados desde su pivote) y cuánto se arrima al cuerpo.</summary>
        private readonly struct Hold
        {
            public readonly float main, fore, pull, lift; public readonly bool two;
            public Hold(float main, float fore, float pull = 0f, float lift = 0f) { this.main = main; this.fore = fore; this.pull = pull; this.lift = lift; two = !float.IsNaN(fore); }
        }
        private const float One = float.NaN;
        private static Hold HoldOf(W w) => w switch
        {
            W.Bazooka => new(-1f, 9f, 0.30f, 0.13f),   // al hombro
            W.MachineGun => new(0f, 11f, 0.12f), W.Shotgun => new(-3f, 6f, 0.08f), W.Sniper => new(0f, 12f, 0.14f), W.Flamethrower => new(0f, 11f, 0.10f), W.WaterGun => new(0f, 9f, 0.08f),
            W.Mortar => new(0f, 7f), W.Blowtorch => new(0f, One), W.Drill => new(0f, 7f), W.Fireworks => new(0f, 8f), W.RatCannon => new(0f, 8f), W.ShrinkRay or W.GrowRay => new(0f, 8f, 0.05f), W.Glue => new(0f, 8f, 0.05f),
            W.Bow => new(-6f, 0f),   // una sujeta el arco y la otra tira de la cuerda
            W.Bat => new(1f, 6f), W.Shovel => new(0f, 7f), W.Bayonet => new(-3f, 5f), W.Prod => new(0f, One), W.Fan => new(0f, 5f), W.Sandbags or W.Medkit or W.GasCan => new(-4f, 4f),
            _ => new(0f, One),
        };

        /// <summary>Lo que se echa atrás y arriba el arma para que vaya pegada a la rata (antes de colocar las patas).</summary>
        public static Vector2 Tuck(W w, Vector2 fwd) { var h = HoldOf(w); return -fwd * h.pull + Vector2.up * h.lift; }
        public static bool TwoHands(W w) => HoldOf(w).two;

        public static void Place(ref Rig rig, RatAppearance look, SpriteRenderer gun, W w)
        {
            if (look == null || gun == null || !look.TryArms(out var a) || !a.front && !a.back) { Hide(rig, look); return; }
            rig ??= new Rig(); rig.shown = true; rig.paws = 0;
            look.SetArmed(a.front);
            var h = HoldOf(w); var t = gun.transform;
            Vector2 Spot(float px) => t.TransformPoint(new Vector3(px / 32f * (gun.flipX ? -1f : 1f), 0f, 0f));
            float side = look.BodyRenderer.flipX ? -1f : 1f, ang = t.eulerAngles.z;
            int body = look.BodyRenderer.sortingOrder, over = gun.sortingOrder;
            // Si solo le queda una pata, esa va al gatillo
            if (a.front) Draw(rig, rig.arms[0], a.frontAt, Spot(h.main), a.fur, a.paw, a.size, side, ang, over + 2, over + 3, a.hook);
            else Off(rig.arms[0]);
            if (a.back && (h.two || !a.front)) Draw(rig, rig.arms[1], a.backAt, Spot(a.front ? h.fore : h.main), a.furBack, a.pawBack, a.size * 0.94f, side, ang, body - 1, over + 1, false);
            else Off(rig.arms[1]);
        }

        /// <summary>0.99.23 — Las dos patas a dos puntos del mundo (la cuerda).</summary>
        public static void Reach(ref Rig rig, RatAppearance look, Vector2 first, Vector2 second)
        {
            if (look == null || !look.TryArms(out var a) || !a.front && !a.back) { Hide(rig, look); return; }
            rig ??= new Rig(); rig.shown = true; rig.paws = 0; look.SetArmed(a.front);
            float side = look.BodyRenderer.flipX ? -1f : 1f; int body = look.BodyRenderer.sortingOrder;
            if (a.front) Draw(rig, rig.arms[0], a.frontAt, first, a.fur, a.paw, a.size, side, 90f, body + 2, 58, a.hook); else Off(rig.arms[0]);
            if (a.back) Draw(rig, rig.arms[1], a.backAt, second, a.furBack, a.pawBack, a.size * 0.94f, side, 90f, body - 1, 57, false); else Off(rig.arms[1]);
        }

        public static void Hide(Rig rig, RatAppearance look)
        {
            if (rig == null || !rig.shown) return;
            rig.shown = false; rig.paws = 0; Off(rig.arms[0]); Off(rig.arms[1]);
            if (look != null) look.SetArmed(false);
        }
        public static void Clear(Rig rig)
        {
            if (rig == null) return;
            foreach (var a in rig.arms) { if (a.upper != null) Object.Destroy(a.upper.gameObject); if (a.fore != null) Object.Destroy(a.fore.gameObject); if (a.paw != null) Object.Destroy(a.paw.gameObject); }
        }

        private static void Off(Arm a) { if (a.upper == null) return; a.upper.enabled = a.fore.enabled = a.paw.enabled = false; }

        private static void Draw(Rig rig, Arm a, Vector2 from, Vector2 to, Color32 fur, Color32 paw, float size, float side, float gunAngle, int order, int pawOrder, bool hook)
        {
            if (a.upper == null) { a.upper = New("Brazo"); a.fore = New("Antebrazo"); a.paw = New("Zarpa"); }
            // Codo: los dos huesos miden lo mismo; si el arma está cerca, se dobla hacia abajo y atrás
            Vector2 d = to - from; float len = Mathf.Max(0.02f, d.magnitude), bone = Mathf.Max(0.2f * size, len * 0.52f);
            float bend = Mathf.Sqrt(Mathf.Max(0f, bone * bone - len * len * 0.25f));
            Vector2 n = new Vector2(d.y, -d.x) / len; if (n.y > 0f || Mathf.Abs(n.y) < 0.15f && n.x * side > 0f) n = -n;
            Vector2 elbow = (from + to) * 0.5f + n * bend;
            Bone(a.upper, from, elbow, fur, size * 1.1f, order); Bone(a.fore, elbow, to, fur, size * 0.92f, order);
            a.paw.enabled = true; a.paw.sprite = hook ? HookSprite() : PawSprite(); a.paw.color = paw; a.paw.sortingOrder = pawOrder;
            a.paw.transform.SetPositionAndRotation(new Vector3(to.x, to.y, 0f), Quaternion.Euler(0f, 0f, gunAngle));
            a.paw.transform.localScale = new Vector3(size, size * side, 1f);
            rig.paws++;
        }

        private static void Bone(SpriteRenderer sr, Vector2 a, Vector2 b, Color32 c, float thick, int order)
        {
            Vector2 d = b - a; float len = d.magnitude + 3f / 48f;
            sr.enabled = true; sr.sprite = BoneSprite(); sr.color = c; sr.sortingOrder = order;
            sr.flipY = d.x < 0f;   // la luz, siempre por arriba
            sr.transform.SetPositionAndRotation((a + b) * 0.5f, Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
            sr.size = new Vector2(Mathf.Max(8f / 48f, len / thick), 6f / 48f); sr.transform.localScale = new Vector3(thick, thick, 1f);
        }

        private static SpriteRenderer New(string name)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>(); sr.sharedMaterial = GameLights.Rat;
            if (name != "Zarpa") sr.drawMode = SpriteDrawMode.Sliced;
            return sr;
        }

        // ---- Dibujos en gris (se tiñen del color de la rata) ----
        private static Sprite bone, pawS, hookS;
        private static Sprite Make(string[] rows, Vector4 border)
        {
            int h = rows.Length, w = rows[0].Length;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                t.SetPixel(x, h - 1 - y, rows[y][x] switch { 'k' => new Color32(38, 30, 32, 255), 'L' => new Color32(255, 255, 255, 255), 'M' => new Color32(222, 222, 222, 255), 'D' => new Color32(168, 168, 168, 255), _ => new Color32(0, 0, 0, 0) });
            t.Apply(false);
            var s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 48f, 0, SpriteMeshType.FullRect, border); s.hideFlags = HideFlags.DontSave;
            return s;
        }
        private static Sprite BoneSprite() => bone != null ? bone : bone = Make(new[] { ".kkkkkk.", "kLLLLLLk", "kMMMMMMk", "kMMMMMMk", "kDDDDDDk", ".kkkkkk." }, new Vector4(3, 0, 3, 0));
        private static Sprite PawSprite() => pawS != null ? pawS : pawS = Make(new[] { ".kkkkk.", "kLLkLLk", "kMMkMMk", "kMMMMMk", "kDDDDDk", ".kkkkk." }, Vector4.zero);
        private static Sprite HookSprite() => hookS != null ? hookS : hookS = Make(new[] { "..kkkk.", ".kLLLLk", ".kLkkLk", "..k.kLk", "kk..kMk", "kMkkMDk", ".kDDDk.", "..kkk.." }, Vector4.zero);
    }
}
