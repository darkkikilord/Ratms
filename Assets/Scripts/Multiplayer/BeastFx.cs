using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>1.0 — Lo que se ve de los bichos en cada PC. Lo que hacen lo decide el servidor (NetworkTurnManager.Beasts.cs).</summary>
    public static class BeastFx
    {
        // Tiempos que comparten el dibujo y el servidor
        public const float PawHit = 1.35f, GrabAt = 1.7f, DragSeconds = 2.1f, GullPick = 1.25f, GullFlight = 2.6f;
        public static float GullArc(Vector2 a, Vector2 b) => 3.2f + Mathf.Abs(b.x - a.x) * 0.05f;
        public static int Played { get; private set; }
        private static CatView cat;

        public static void Omen(NetworkTurnManager.Beast b, Vector2 at)
        {
            if (b == NetworkTurnManager.Beast.Cat) { if (cat == null) cat = CatView.Create(at.x); BeastArt.Say("gato", 0.45f, 0.8f); }
            else if (b == NetworkTurnManager.Beast.Tentacle) { BeastArt.Say("fondo", 0.7f); }
            else BeastArt.Say("gaviota", 0.4f, 0.92f);
        }

        public static void Play(NetworkTurnManager.Beast b, Vector2 a, Vector2 c, Transform rat, byte extra)
        {
            Played++;
            switch (b)
            {
                case NetworkTurnManager.Beast.Cat:
                    if (cat == null) cat = CatView.Create(a.x);
                    cat.Strike(a); PawView.Create(a);
                    CameraFollow.Instance?.FocusOnImpact(a + Vector2.up * 2f, PawHit + 1.6f, 8f);
                    break;
                case NetworkTurnManager.Beast.Tentacle: TentacleView.Create(a, c, rat); CameraFollow.Instance?.FocusOnImpact((a + c) * 0.5f + Vector2.up, GrabAt + DragSeconds + 0.4f, 6.5f); break;
                case NetworkTurnManager.Beast.Gull: GullView.Create(a, c, rat, extra); break;
            }
        }

        internal static SpriteRenderer Part(Transform root, string n, Sprite s, int order, bool lit = true)
        {
            var r = new GameObject(n).AddComponent<SpriteRenderer>();
            r.transform.SetParent(root, false);
            if (lit) GameLights.Light(r);
            r.sprite = s; r.sortingOrder = order;
            return r;
        }
        internal static float Ease(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
    }

    /// <summary>El gato: asoma entre los montes un turno entero, mira a las ratas y, cuando toca, ataca.</summary>
    public class CatView : MonoBehaviour
    {
        private SpriteRenderer head, back; private readonly SpriteRenderer[] eye = new SpriteRenderer[2], pupil = new SpriteRenderer[2];
        private float t, blinkAt = 2f, x, strikeAt = -1f; private Vector2 look, prey; private float up;

        public static CatView Create(float x)
        {
            var c = new GameObject("El gato").AddComponent<CatView>();
            c.x = x;
            c.head = BeastFx.Part(c.transform, "cabeza", BeastArt.CatHead(), -23, false);
            c.back = BeastFx.Part(c.transform, "lomo", BeastArt.CatBody(), -23, false);
            c.back.transform.localPosition = new Vector3(0f, -2.2f, 0.01f);   // cuelga de la cabeza: en interiores (muro entero) se ve el cuerpo
            for (int i = 0; i < 2; i++)
            {
                c.eye[i] = BeastFx.Part(c.transform, "ojo", BeastArt.CatEye(), -23, false); c.eye[i].transform.localPosition = new Vector3((i == 0 ? -32f : 32f) / 14f, 1f / 14f, -0.01f);
                c.pupil[i] = BeastFx.Part(c.eye[i].transform, "pupila", BeastArt.CatPupil(), -23, false);
            }
            return c;
        }

        public void Strike(Vector2 at) { strikeAt = t; prey = at; }

        private void LateUpdate()
        {
            t += Time.deltaTime;
            var cam = Camera.main; if (cam == null) return;
            float ago = strikeAt < 0f ? -1f : t - strikeAt;
            bool leave = ago > 2.6f || t > 200f;
            up = Mathf.MoveTowards(up, leave ? 0f : ago >= 0f ? 1f : 0.76f + 0.05f * Mathf.Sin(t * 0.8f), Time.deltaTime * (leave ? 0.9f : 0.45f));
            if (leave && up <= 0f) { Destroy(gameObject); return; }
            // De fondo: lo acompaña casi todo a la cámara, y se asoma por el horizonte
            Vector3 c = cam.transform.position;
            float half = cam.orthographicSize, wide = half * cam.aspect, k = Mathf.Clamp(half / 6.5f, 0.75f, 2.2f);
            float px = Mathf.Clamp(Mathf.Lerp(x, c.x, 0.72f), c.x - wide * 0.6f, c.x + wide * 0.6f);
            // Asoma por la cresta del monte; si la cámara mira muy abajo o muy arriba, no se va del todo de la vista
            if (!Ratms.World.Scenery.SceneryBackdrop.BehindHill(out float crest, out _, out int order)) crest = c.y - half * 0.4f;
            crest = Mathf.Clamp(crest, c.y - half * 0.75f, c.y + half * 0.35f);
            transform.position = new Vector3(px, crest + (up * 7.4f - 5.3f) * k, 0f);
            transform.localScale = Vector3.one * k;
            if (head.sortingOrder != order) { head.sortingOrder = back.sortingOrder = order; for (int i = 0; i < 2; i++) eye[i].sortingOrder = pupil[i].sortingOrder = order; }
            // Mira a quien juega (o a quien va a aplastar)
            Vector2 to = prey;
            if (ago < 0f) { var tm = NetworkTurnManager.Instance; var r = tm != null ? tm.CurrentRat : null; to = r != null ? (Vector2)r.transform.position : (Vector2)c; }
            Vector2 d = to - (Vector2)transform.position; d = Vector2.ClampMagnitude(d * 0.08f, 0.42f);
            look = Vector2.Lerp(look, d, 1f - Mathf.Exp(-3f * Time.deltaTime));
            if (t > blinkAt + 0.16f) blinkAt = t + Random.Range(1.6f, 4.5f);
            float lid = t > blinkAt ? 0.08f : ago >= 0f ? 1.12f : 0.8f;
            for (int i = 0; i < 2; i++)
            {
                eye[i].transform.localScale = new Vector3(1f, lid, 1f);
                pupil[i].transform.localPosition = new Vector3(look.x, look.y * 0.4f, -0.01f);
                pupil[i].transform.localScale = new Vector3(ago >= 0f ? 1.9f : 1f, 1f, 1f);   // de caza se le hacen enormes
            }
        }
    }

    /// <summary>La zarpa: primero la sombra (para que duela verla venir) y luego el zarpazo.</summary>
    public class PawView : MonoBehaviour
    {
        private Vector2 at; private float t; private bool hit; private SpriteRenderer paw, arm, shade;

        public static PawView Create(Vector2 at)
        {
            var v = new GameObject("Zarpa").AddComponent<PawView>();
            v.at = at + Vector2.down * 0.45f;
            v.arm = BeastFx.Part(v.transform, "brazo", BeastArt.PawArm(), 58); v.paw = BeastFx.Part(v.transform, "zarpa", BeastArt.Paw(), 59);
            v.arm.transform.localPosition = new Vector3(0f, 2.9f, 0f); v.arm.transform.localScale = new Vector3(1f, 11f, 1f);
            v.shade = BeastFx.Part(null, "sombra", Weather050.SoftDot(), 4, false);
            v.shade.transform.position = v.at + Vector2.up * 0.25f; v.shade.color = new Color(0f, 0f, 0f, 0f);
            v.transform.position = v.at + Vector2.up * 30f;
            return v;
        }

        private void Update()
        {
            t += Time.deltaTime;
            float s = Mathf.Clamp01(t / BeastFx.PawHit), fall = Mathf.InverseLerp(BeastFx.PawHit - 0.2f, BeastFx.PawHit, t), back = BeastFx.Ease(BeastFx.PawHit + 0.75f, BeastFx.PawHit + 1.5f, t);
            shade.color = new Color(0f, 0f, 0f, (hit ? 1f - back : s) * 0.55f);
            shade.transform.localScale = new Vector3(Mathf.Lerp(0.8f, 4.6f, s), 0.6f, 1f);
            // Amaga una vez antes de soltarla
            float feint = Mathf.Sin(Mathf.InverseLerp(0.35f, 1.05f, t) * Mathf.PI) * 13f;
            float y = hit ? back * 24f : Mathf.Lerp(24f - feint, 0f, fall * fall);
            transform.position = at + new Vector2(hit && t < BeastFx.PawHit + 0.75f ? Mathf.Sin(t * 26f) * 0.05f : 0f, y);
            float squash = hit ? Mathf.Exp(-(t - BeastFx.PawHit) * 9f) * 0.25f : 0f;
            paw.transform.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            if (!hit && t >= BeastFx.PawHit)
            {
                hit = true;
                Sfx.PlayPitched(Sfx.Id.BigExplosion, 0.75f, 0.7f); Sfx.Play(Sfx.Id.Whack, 1f); BeastArt.Say("gato", 0.9f);
                CameraFollow.Instance?.Shake(0.7f, 0.5f);
                for (int i = -2; i <= 2; i++) { Fx.Dust(at + new Vector2(i * 0.9f, 0.2f), new Vector2(i * 0.5f, 1f).normalized, 7); Fx.Pebbles(at + new Vector2(i * 0.8f, 0.3f), 4, 0.5f); }
                WorldDamagePopup.SpawnImpact(at + Vector2.up * 3.6f, "¡ZARPAZO!", new Color(1f, 0.82f, 0.3f));
            }
            if (t > BeastFx.PawHit + 1.6f) Destroy(gameObject);
        }
        private void OnDestroy() { if (shade != null) Destroy(shade.gameObject); }
    }

    /// <summary>El tentáculo: sale, tantea, agarra y tira. Si hay rata, la punta va con ella.</summary>
    public class TentacleView : MonoBehaviour
    {
        private const int N = 52, Coil = 9;
        private readonly SpriteRenderer[] seg = new SpriteRenderer[N], rim = new SpriteRenderer[N], coil = new SpriteRenderer[Coil];
        private Vector2 prey, sea, tip; private Transform rat; private float t, side; private int splashes;

        public static TentacleView Create(Vector2 prey, Vector2 sea, Transform rat)
        {
            var v = new GameObject("El del fondo").AddComponent<TentacleView>();
            v.prey = prey; v.sea = sea; v.rat = rat; v.side = Mathf.Sign(prey.x - sea.x + 0.01f); v.tip = sea + Vector2.down * 1.5f;
            for (int i = 0; i < N; i++) v.seg[i] = BeastFx.Part(v.transform, "trozo", BeastArt.Arm(Mathf.RoundToInt(Mathf.Lerp(17f, 5f, i / (N - 1f))), i % 5 == 2), 44);
            for (int i = 0; i < N; i++) v.rim[i] = BeastFx.Part(v.transform, "borde", BeastArt.ArmRim(Mathf.RoundToInt(Mathf.Lerp(17f, 5f, i / (N - 1f)))), 43);
            for (int i = 0; i < Coil; i++) { v.coil[i] = BeastFx.Part(v.transform, "anillo", BeastArt.Arm(5, i % 2 == 0), 48); v.coil[i].enabled = false; }
            Sfx.Play(Sfx.Id.Splash, 1f); BeastArt.Say("fondo", 1f);
            return v;
        }

        private void LateUpdate()
        {
            t += Time.deltaTime;
            float grab = BeastFx.GrabAt, end = grab + BeastFx.DragSeconds;
            bool has = rat != null && t > grab && t < end + 0.3f;
            Vector2 want;
            if (has) { var h = rat.GetComponent<NetworkHealth>(); want = h != null ? h.BodyCenter : (Vector2)rat.position; }
            else if (t < grab - 0.45f) want = prey + new Vector2(Mathf.Sin(t * 4.2f) * 1.3f - side * 0.5f, 2.1f + Mathf.Sin(t * 6.5f) * 0.4f);   // tantea
            else if (t < grab + (rat == null ? 0.5f : 0f)) want = prey;
            else want = sea + Vector2.down * 3f;
            tip = has ? want : Vector2.Lerp(tip, want, 1f - Mathf.Exp(-(t < grab - 0.45f ? 4f : rat == null && t > grab ? 3f : 13f) * Time.deltaTime));

            float rise = Mathf.Min(1f, t / 0.9f), sink = t > end - 0.2f || (rat == null && t > grab + 0.5f) ? 1f - Mathf.Clamp01((t - Mathf.Min(end - 0.2f, rat == null ? grab + 0.5f : 99f)) / 1f) : 1f;
            Vector2 root = sea + Vector2.down * 1.6f, mid = new Vector2(Mathf.Lerp(sea.x, tip.x, 0.25f) - side * (0.8f + Mathf.Sin(t * 2.6f) * 0.5f), Mathf.Max(tip.y, sea.y) + 2.4f * rise * sink);
            for (int i = 0; i < N; i++)
            {
                float q = i / (N - 1f), a = 1f - q;
                Vector2 p = a * a * root + 2f * a * q * mid + q * q * tip;
                p += new Vector2(Mathf.Sin(t * 5f + q * 9f), Mathf.Cos(t * 4f + q * 7f)) * (0.07f * Mathf.Sin(q * Mathf.PI));
                seg[i].transform.position = p;
                rim[i].transform.position = p;
                seg[i].enabled = rim[i].enabled = p.y > sea.y - 0.15f;   // lo de debajo, no se ve
            }
            for (int i = 0; i < Coil; i++)
            {
                coil[i].enabled = has && t < end;
                float a = i / (float)Coil * Mathf.PI * 3.2f + t * 1.5f;
                coil[i].transform.position = tip + new Vector2(Mathf.Cos(a) * 0.44f, (i / (float)Coil - 0.5f) * 0.62f);
                coil[i].sortingOrder = Mathf.Sin(a) > -0.2f ? 48 : 1;
            }
            // Agua donde sale
            if (Random.value < Time.deltaTime * 14f) Fx.Mist(sea + new Vector2(Random.Range(-0.6f, 0.6f), 0.1f), new Vector2(Random.Range(-0.6f, 0.6f), 1.2f), 0.6f);
            if (splashes == 0 && t > 0.1f || splashes == 1 && t > grab || splashes == 2 && t > end - 0.15f)
            {
                if (splashes == 1) { Sfx.Play(Sfx.Id.Squelch, 1f); if (rat != null) WorldDamagePopup.SpawnImpact(prey + Vector2.up * 1.6f, "¡VEN AQUÍ!", new Color(1f, 0.6f, 0.8f)); }
                else { Fx.Splash(sea); Fx.PoolSplash(sea, 1f); CameraFollow.Instance?.Shake(0.25f, 0.3f); }
                splashes++;
            }
            if (t > end + 1.2f) Destroy(gameObject);
        }
    }

    /// <summary>La gaviota: entra en picado, engancha, cruza el mapa y suelta.</summary>
    public class GullView : MonoBehaviour
    {
        private Vector2 a, b; private Transform rat; private float t, dir, arc; private SpriteRenderer body, crate; private int step; private Vector2 last;

        public static GullView Create(Vector2 a, Vector2 b, Transform rat, byte extra)
        {
            var v = new GameObject("Gaviota").AddComponent<GullView>();
            v.a = a; v.b = b; v.rat = rat; v.dir = Mathf.Sign(b.x - a.x); v.arc = BeastFx.GullArc(a, b);
            v.body = BeastFx.Part(v.transform, "gaviota", BeastArt.Gull(0), 57);
            if (extra > 0) { v.crate = BeastFx.Part(v.transform, "caja", extra == 2 ? WeaponArt.HealthCrate() : WeaponArt.WeaponCrate(), 56); v.crate.enabled = false; }
            v.transform.position = v.last = v.Where(0f);
            BeastArt.Say("gaviota", 1f);
            CameraFollow.Instance?.FollowTransform(v.transform, BeastFx.GullPick + BeastFx.GullFlight + 0.6f, 3f);
            return v;
        }

        private const float Hang = 1.3f;   // lo que cuelga va por debajo, que se vea bien
        private Vector2 Where(float time)
        {
            Vector2 hang = Vector2.up * Hang; float p = BeastFx.GullPick, f = BeastFx.GullFlight;
            if (time < p) { float k = time / p; return a + hang + new Vector2(-dir * 13f * (1f - k), 9f * (1f - k) * (1f - k)); }
            if (time < p + f) return NetworkPlayerMovement.CarryAt(a, b, arc, (time - p) / f) + hang;
            float o = time - p - f; return b + hang + new Vector2(dir * o * (5f + o * 4f), o * o * 5f);
        }

        private void LateUpdate()
        {
            t += Time.deltaTime;
            float p = BeastFx.GullPick, f = BeastFx.GullFlight; bool carrying = t > p && t < p + f;
            Vector2 at = Where(t);
            if (carrying && rat != null) { var h = rat.GetComponent<NetworkHealth>(); if (h != null && !h.IsDead.Value) at = h.BodyCenter + Vector2.up * Hang; }   // online, pegada a lo que lleva
            transform.position = at;
            Vector2 v = (at - last) / Mathf.Max(0.0001f, Time.deltaTime); last = at;
            body.flipX = dir < 0f;
            float beat = t * (carrying ? 15f : t < p ? 3f : 10f);   // en picado casi no aletea; cargada, sufre
            body.sprite = BeastArt.Gull(t < p * 0.85f ? 0 : (int)Mathf.PingPong(beat, 2.99f));
            body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(v.y * 2.2f, -38f, 28f) * dir);
            if (crate != null) { crate.enabled = carrying; crate.transform.localPosition = new Vector3(0f, -Hang - 0.4f, 0f); }
            if (step == 0 && t > p) { step = 1; Sfx.Play(Sfx.Id.Swish, 1f); BeastArt.Say("gaviota", 0.9f, 1.1f); Fx.Dust(a, Vector2.up, 8); WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.8f, "¡MÍO!", new Color(1f, 0.95f, 0.8f)); }
            if (step == 1 && t > p + f) { step = 2; BeastArt.Say("gaviota", 0.7f, 0.95f); }
            if (carrying && Random.value < Time.deltaTime * 5f) Fx.Sparks(at, 1, Color.white, 0.3f, 1f);   // plumas
            if (t > p + f + 2.2f) Destroy(gameObject);
        }
    }
}
