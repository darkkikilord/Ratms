using Ratms.World;
using Ratms.World.Scenery;
using UnityEngine;
using Drw = Ratms.World.Scenery.Pix;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.25 — QUÉ LE PASA se ve en todo el cuerpo: envenenada (verde, mareada y babeando), ardiendo (corre en
    ///  el sitio en llamas y se queda chamuscada), pegada (tira y no puede), helada (tirita y echa vaho) y curándose
    ///  (jeringa, vendas alrededor y saltito). Es solo dibujo: no mueve la física.
    /// </summary>
    public partial class RatAppearance
    {
        /// <summary>Pruebas: lo que se ha visto.</summary>
        public static int TestBurns, TestBreaths, TestHeals, TestStrains, TestDrools;
        private float burnUntil, sootUntil, nextFlame, nextBubble, nextSick, nextBreath, healAt = -9f; private bool healFull, wasBurning, strainUp; private int hopSeen;
        private const float HealSeconds = 1.15f;
        /// <summary>Lo que se separa del suelo tirando del pegamento.</summary>
        public float StrainNow { get; private set; }
        public bool Burning => Time.time < burnUntil;

        public void Teleport(Vector2 from, Vector2 to) => TeleShow.Play(this, sr, from, to);
        public void Burn(float seconds) { if (Time.time > burnUntil) TestBurns++; burnUntil = Mathf.Max(burnUntil, Time.time + seconds); MakeFace(Face.Panic, seconds); }

        /// <summary>(Todos) Se cura. <paramref name="full"/>: con jeringa y vendas; si no, solo el alivio.</summary>
        public void HealShow(bool full)
        {
            TestHeals++; healAt = Time.time; healFull = full; hopSeen = 0;
            if (full && sr != null) HealProps.Play(this, sr);
        }
        /// <summary>Las vueltas de venda que se ven ya (0-4).</summary>
        private byte WrapsNow()
        {
            int on = health.Wraps.Value ? 4 : 0; float t = Time.time - healAt; if (!healFull || t > HealSeconds) return (byte)on;
            return (byte)Mathf.Min(on, t < 0.45f ? 0 : t < 0.85f ? 2 : 4);
        }
        private RatMarks MarksNow() => health.Marks.With(WrapsNow());

        private static void DrawWraps(Gz z, int turns)
        {
            if (turns <= 0) return; float lim = 0.82f - turns * 0.4f;   // de arriba abajo
            z.l.elipse(z.a.bx, z.by, z.a.brx + 0.5f, z.a.bry + 0.35f, "venda", 's', (u, v) => v > lim && v < 0.8f && Mathf.Repeat((v + u * 0.16f + 2f) * 2.5f, 1f) < 0.66f);
            if (turns < 4) return;
            int x = z.X - z.RX / 4, y = z.Y; z.l.caja(x - 3, y - 1, 7, 3, "sangre", 0, 's'); z.l.caja(x - 1, y - 3, 3, 7, "sangre", 0, 's');
        }

        private void StatesTick()
        {
            StrainNow = 0f; if (sr == null || health == null || health.IsDead.Value) return;
            var tr = sr.transform; float t = Time.time, side = movement.FacingRight ? 1f : -1f; Vector2 feet = tr.position, head = feet + new Vector2(side * 0.28f, 0.72f) * DrawScale; bool calm = roll == Roll.None && move == Move.None && Mathf.Abs(vy) < 0.9f, still = calm && Mathf.Abs(vx) < 0.3f, hurt = Time.time < flashUntil;
            // ---- ardiendo ----
            if (Burning)
            {
                wasBurning = true; sootUntil = t + 5f; float f = 0.5f + 0.5f * Mathf.Sin(t * 31f); sr.color = Color.Lerp(new Color(1f, 0.62f, 0.32f), new Color(1f, 0.9f, 0.6f), f);
                if (still) { float w = Mathf.Sin(t * 11f); if (!DestructibleTerrain.IsSolidAtWorld(feet + new Vector2(Mathf.Sign(w) * 0.42f, 0.35f))) tr.position += Vector3.right * (w * 0.17f); if (frames != null) sr.sprite = FaceFrame(Face.Panic, Frame.Walk0 + (int)(t * 18f) % 4) ?? frames[(int)Frame.Walk0 + (int)(t * 18f) % 4]; sr.flipX = Mathf.Cos(t * 11f) < 0f; }
                nextFlame = Mathf.Max(nextFlame, t - 0.12f); while (t >= nextFlame) { nextFlame += 0.022f; Fx.BodyFlame((Vector2)tr.position + new Vector2(Random.Range(-0.26f, 0.26f), Random.Range(0.08f, 0.85f)) * DrawScale, DrawScale); }   // por tiempo, no por fotograma
                GameLights.Add(feet + Vector2.up * 0.4f, 2.2f, new Color(1f, 0.6f, 0.25f), 0.8f);
                return;
            }
            if (wasBurning) { wasBurning = false; Fx.Wisp(head, false); Fx.Wisp(feet + Vector2.up * 0.4f, false); }
            Color body = Color.white;
            if (t < sootUntil) { float k = Mathf.Clamp01((sootUntil - t) / 3.5f); body = Color.Lerp(body, new Color(0.42f, 0.38f, 0.37f), k); if (Random.value < Time.deltaTime * 3f * k) Fx.Wisp(head, false); }
            // ---- helada ----
            float cold = FrostFx.Cold;
            if (cold > 0f)
            {
                body = Color.Lerp(body, body * new Color(0.74f, 0.9f, 1f), cold); if (still) tr.position += Vector3.right * (Mathf.Sin(t * 57f + movement.NetworkObjectId) * 0.013f * cold * (Mathf.Repeat(t + movement.NetworkObjectId, 3f) < 2f ? 1f : 0.2f));
                if (t >= nextBreath) { nextBreath = t + Random.Range(1.3f, 2.4f); TestBreaths++; Fx.Breath(head + new Vector2(side * 0.16f, -0.08f) * DrawScale, side); }
            }
            // ---- veneno ----
            if (health.Poisoned)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(t * 3.1f); body *= Color.Lerp(new Color(0.76f, 1f, 0.52f), new Color(0.6f, 0.92f, 0.36f), p);
                if (still) tr.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.1f) * 6.5f) * tr.rotation;
                if (t >= nextBubble) { nextBubble = t + Random.Range(0.18f, 0.4f); Fx.SickBubble(head + new Vector2(Random.Range(-0.35f, 0.1f), Random.Range(-0.1f, 0.2f))); }
                if (t >= nextSick) { nextSick = t + Random.Range(2.6f, 4.6f); if (still) MakeFace(Face.Dizzy, 1.3f); TestDrools++; Fx.Drool(head + new Vector2(side * 0.14f, -0.12f) * DrawScale); }
            }
            if (!hurt && sr.color.a > 0.9f) sr.color = body;
            // ---- pegamento ----
            if (movement.Glued.Value && still)
            {
                float c = Mathf.Repeat(t + movement.NetworkObjectId * 0.7f, 2.6f), e = c < 1.1f ? Mathf.SmoothStep(0f, 1f, c / 1.1f) : c < 1.28f ? 1f - (c - 1.1f) / 0.18f : 0f;   // tira, tira... y vuelve de golpe
                StrainNow = 0.2f * e * DrawScale; tr.position += new Vector3(e > 0.6f ? Mathf.Sin(t * 60f) * 0.012f : 0f, StrainNow * 0.75f, 0f); var s = tr.localScale; s.y *= 1f + 0.13f * e; s.x *= 1f - 0.07f * e; tr.localScale = s;
                if (e > 0.5f && !strainUp) { strainUp = true; TestStrains++; MakeFace(Face.Angry, 0.6f); } else if (c > 1.28f && strainUp) { strainUp = false; stretchVel -= 3.5f; Sfx.Play(Sfx.Id.Squelch, 0.2f, 0.3f); }
            }
            // ---- el alivio ----
            float h = t - healAt - (healFull ? HealSeconds : 0f);
            if (h >= 0f && h < 0.85f && calm)
            {
                float b = h / 0.42f; tr.position += Vector3.up * (Mathf.Abs(Mathf.Sin(b * Mathf.PI)) * (healFull ? 0.24f : 0.12f)); if ((int)b + 1 > hopSeen) { hopSeen = (int)b + 1; MakeFace(Face.Grin, 1.1f); }
                if (Random.value < Time.deltaTime * 7f) Fx.HealCross(feet + new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(0f, 0.7f)) * DrawScale);
            }
        }
    }

    /// <summary>0.99.25 — La jeringa que se clava y el rollo de venda que le da vueltas.</summary>
    [DefaultExecutionOrder(910)]
    public class HealProps : MonoBehaviour
    {
        private Transform body; private RatAppearance rat; private SpriteRenderer needle, rollo; private float t0, side; private bool stuck;
        public static void Play(RatAppearance r, SpriteRenderer sr)
        {
            var h = new GameObject("Cura").AddComponent<HealProps>(); h.rat = r; h.body = sr.transform; h.t0 = Time.time; h.side = sr.flipX ? 1f : -1f;   // por detrás, a traición
            h.needle = GadgetArt.New("Jeringa", Syringe(), 62, h.transform); h.rollo = GadgetArt.New("Venda", Roll(), 62, h.transform); h.rollo.enabled = false; h.LateUpdate();
        }
        private void LateUpdate()
        {
            float t = Time.time - t0; if (body == null || t > 1.3f) { Destroy(gameObject); return; }
            float s = rat.DrawScale; Vector2 c = (Vector2)body.position + Vector2.up * 0.36f * s;
            float into = t < 0.22f ? Mathf.Lerp(1.5f, 0.62f, t / 0.22f * (t / 0.22f)) : t < 0.42f ? 0.62f : Mathf.Lerp(0.62f, 1.9f, (t - 0.42f) / 0.25f);
            needle.transform.SetPositionAndRotation(c + new Vector2(side * into * s, 0.05f + (t > 0.42f ? (t - 0.42f) * 2f : 0f)), Quaternion.Euler(0f, 0f, t > 0.42f ? side * (t - 0.42f) * -500f : 0f)); needle.flipX = side < 0f; needle.enabled = t < 0.67f;
            if (!stuck && t >= 0.22f) { stuck = true; Sfx.PlayPitched(Sfx.Id.Squeak, 0.6f, 1.3f); rat.MakeFace(RatAppearance.Face.Shock, 0.45f); for (int i = 0; i < 4; i++) Fx.HealCross(c + Random.insideUnitCircle * 0.3f); }
            float w = Mathf.Clamp01((t - 0.4f) / 0.8f), a = w * Mathf.PI * 6f; rollo.enabled = t > 0.4f && w < 1f; rollo.transform.position = c + new Vector2(Mathf.Cos(a) * 0.42f, 0.16f - 0.3f * w + Mathf.Sin(a) * 0.08f) * s; rollo.sortingOrder = Mathf.Sin(a) > 0f ? 4 : 62; rollo.transform.rotation = Quaternion.Euler(0f, 0f, a * 60f);
        }
        private static Sprite syringe, roll;
        private static Sprite Syringe()
        {
            if (syringe != null) return syringe; var p = new Pix(30, 11); Color32 ink = Pix.Hex(0x17110f), iron = Pix.Hex(0xaab0bd);
            p.Rect(0, 5, 7, 1, iron); p.Rect(7, 2, 14, 7, Pix.Hex(0xe8f4fa)); p.Rect(8, 3, 9, 5, Pix.Hex(0x5ad06a)); p.Rect(8, 6, 9, 1, Pix.Hex(0xa4f0a8)); for (int x = 10; x < 20; x += 3) p.Rect(x, 7, 1, 2, ink); p.Rect(21, 4, 5, 3, iron); p.Rect(26, 1, 2, 9, iron); p.Outline(ink);
            return syringe = SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 0.5f));
        }
        private static Sprite Roll()
        {
            if (roll != null) return roll; var p = new Pix(13, 13); p.Ball(6f, 6f, 5f, 5f, Pix.Hex(0xfffaf0)); p.Ellipse(6f, 6f, 2.6f, 2.6f, Pix.Hex(0xc8c0ac)); p.Set(6, 6, Pix.Hex(0x6a6458)); p.Outline(Pix.Hex(0x17110f)); return roll = SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 0.5f));
        }
    }

    public partial class Fx
    {
        private static Sprite cross;
        public static void HealCross(Vector2 at)
        {
            if (cross == null) { var q = new Drw(9, 9); q.Rect(3, 1, 3, 7, Drw.Hex(0x5ad06a)); q.Rect(1, 3, 7, 3, Drw.Hex(0x5ad06a)); q.Rect(3, 6, 2, 2, Drw.Hex(0xb8f8bc)); q.Outline(Drw.Hex(0x1c4a24)); cross = SceneryTex.Sprite(q, 32f, new Vector2(0.5f, 0.5f)); }
            ref var p = ref I.New(at, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.7f, 1.4f)), Random.Range(0.7f, 1.2f), cross, 63); p.drag = 0.6f; p.s0 = 0.5f; p.s1 = Random.Range(0.8f, 1.15f); p.fadeLate = true; p.c1 = new Color(1f, 1f, 1f, 0f);
        }
        public static void BodyFlame(Vector2 at, float size)
        {
            if (Random.value < 0.6f)   // lenguas: suben pegadas al cuerpo
            {
                ref var l = ref I.New(at, new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.9f, 1.7f)), Random.Range(0.28f, 0.5f), WeaponArt.Flame(Random.Range(0, 3)), Random.value < 0.35f ? 4 : 61); Shine(ref l);
                l.drag = 0.5f; l.s0 = Random.Range(0.8f, 1.25f) * size; l.s1 = 0.25f; l.rot = Random.Range(-14f, 14f); l.flicker = 0.3f; l.c0 = Color.white; l.cm = new Color(1f, 0.75f, 0.4f, 0.95f); l.c1 = new Color(0.9f, 0.2f, 0.05f, 0f); return;
            }
            ref var p = ref I.New(at, new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(1f, 2.2f)), Random.Range(0.25f, 0.45f), Cloud(Random.Range(0, 8)), Random.value < 0.35f ? 4 : 61); Shine(ref p);
            p.drag = 0.8f; p.s0 = Random.Range(0.28f, 0.42f) * size; p.s1 = 0.05f; p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-240f, 240f); p.c0 = new Color(1f, 0.93f, 0.5f, 0.95f); p.cm = new Color(1f, 0.5f, 0.12f, 0.9f); p.c1 = new Color(0.8f, 0.12f, 0.04f, 0f); p.midT = 0.35f;
        }
        public static void Breath(Vector2 at, float side)
        {
            for (int i = 0; i < 4; i++)
            {
                ref var p = ref I.New(at, new Vector2(side * Random.Range(0.35f, 0.85f), Random.Range(0.1f, 0.35f)), Random.Range(0.6f, 1.1f), Cloud(Random.Range(0, 8)), 61);
                p.drag = 1.2f; p.wind = 0.3f; p.s0 = 0.06f; p.s1 = Random.Range(0.2f, 0.34f); p.rot = Random.Range(0f, 360f); p.c0 = new Color(1f, 1f, 1f, 0.6f); p.c1 = new Color(0.9f, 0.96f, 1f, 0f);
            }
        }
        public static void SickBubble(Vector2 at)
        {
            ref var p = ref I.New(at, new Vector2(Random.Range(-0.12f, 0.12f), Random.Range(0.4f, 0.9f)), Random.Range(0.6f, 1.1f), Ring(), 61); p.s0 = 0.05f; p.s1 = Random.Range(0.1f, 0.2f); p.c0 = new Color(0.62f, 0.92f, 0.3f, 0.95f); p.c1 = new Color(0.62f, 0.92f, 0.3f, 0f);
        }
        public static void Drool(Vector2 at)
        {
            for (int i = 0; i < 3; i++) { ref var p = ref I.New(at, new Vector2(Random.Range(-0.1f, 0.1f), -0.1f - i * 0.25f), 1.5f, square, 61); p.gravity = 5f; p.collides = true; p.sticks = true; p.fadeLate = true; p.s0 = p.s1 = (3f - i * 0.6f) / 32f; p.c0 = p.c1 = new Color(0.55f, 0.85f, 0.25f, 0.95f); }
        }
        public static void IceShards(Vector2 at, int n)
        {
            for (int i = 0; i < n; i++)
            {
                ref var p = ref I.New(at, new Vector2(Random.Range(-2.6f, 2.6f), Random.Range(0.6f, 3.6f)), Random.Range(0.8f, 1.8f), square, 61); p.gravity = 12f; p.collides = true; p.bounces = 1; p.restitution = 0.35f; p.sticks = true; p.fadeLate = true; p.spin = Random.Range(-700f, 700f); p.s0 = p.s1 = Random.Range(1.6f, 3.4f) / 32f;
                p.c0 = p.c1 = Random.value < 0.5f ? new Color(0.77f, 0.91f, 0.98f) : Color.white;
            }
        }
        public static void TeleSpark(Vector2 at)
        {
            ref var p = ref I.New(at, new Vector2(0f, Random.Range(1.6f, 3.4f)), Random.Range(0.3f, 0.6f), square, 60); Shine(ref p); p.s0 = Random.Range(2f, 3.4f) / 32f; p.s1 = 1f / 32f; p.stretch = 0.25f; p.c0 = Random.value < 0.4f ? Color.white : new Color(0.5f, 0.95f, 1f); p.c1 = new Color(0.3f, 0.8f, 1f, 0f);
        }
    }
}
