using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — EL CARACOLÓN. Cruza el mapa despacísimo durante toda la partida y no hace daño a nadie.
    ///  Es macizo: te subes, te escondes detrás y para las balas. Si tiene una rata delante, se para y
    ///  resopla (nunca empuja a nadie). Deja una baba en la que se resbala. Una explosión cerca lo mete
    ///  en la concha un rato. El servidor lleva la X; la altura la saca cada PC de su propio mapa.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // antes que las ratas: así se mueven con él en el mismo paso
    public class SnailView : MonoBehaviour
    {
        public static SnailView Current { get; private set; }
        public const float Speed = 0.13f;          // ~9 minutos de punta a punta
        private const float HalfW = 1.35f, Top = 2.75f;
        private Rigidbody2D rb; private Transform head, shell; private SpriteRenderer foot; private readonly Transform[] eye = new Transform[2];
        private float y, hideUntil, hidden, snortAt, waitSince = -1f; private bool settled;
        private readonly List<(SpriteRenderer sr, Vector2 p, float born)> slime = new(); private float lastSlime = -9999f;
        /// <summary>Lo que se ha movido en este paso de física.</summary>
        public Vector2 Step { get; private set; }
        public bool Hiding => Time.time < hideUntil;
        public int SlimeCount => slime.Count;
        public Vector2 Position => rb != null ? rb.position : (Vector2)transform.position;

        public static void Create(float x)
        {
            var s = new GameObject("Caracolón").AddComponent<SnailView>();
            Current = s;
            s.rb = s.gameObject.AddComponent<Rigidbody2D>(); s.rb.bodyType = RigidbodyType2D.Kinematic; s.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            // La concha: un lomo por el que se puede andar. El pie: un escalón bajito por detrás
            var c = s.gameObject.AddComponent<PolygonCollider2D>();
            var pts = new List<Vector2> { new(-HalfW - 0.1f, 0.05f) };
            for (int i = 0; i <= 14; i++) { float a = Mathf.PI * (1f - i / 14f); pts.Add(new Vector2(Mathf.Cos(a) * HalfW, 1.45f + Mathf.Sin(a) * 1.28f)); }
            pts.Add(new Vector2(HalfW + 0.1f, 0.05f));
            c.points = pts.ToArray();
            c.sharedMaterial = new PhysicsMaterial2D("Concha") { friction = 0.9f, bounciness = 0f };
            s.foot = BeastFx.Part(s.transform, "pie", BeastArt.SnailFoot(0), 6);
            s.shell = BeastFx.Part(s.transform, "concha", BeastArt.SnailShell(), 7).transform; s.shell.localPosition = new Vector3(0f, 0.18f, 0f);
            s.head = BeastFx.Part(s.transform, "cabeza", BeastArt.SnailHead(), 5).transform;
            for (int i = 0; i < 2; i++) s.eye[i] = BeastFx.Part(s.head, "ojo", BeastArt.SnailEye(), 4).transform;
            var sea = WaterDeathZone.Current;
            s.y = sea != null ? sea.SurfaceY - 0.5f : DestructibleTerrain.First != null ? DestructibleTerrain.First.transform.position.y : 0f;
            s.transform.position = s.rb.position = new Vector2(x, s.y);
        }

        private void OnDestroy() { if (Current == this) Current = null; foreach (var z in slime) if (z.sr != null) Destroy(z.sr.gameObject); }

        /// <summary>El suelo bajo sus pies: ni se sube a las islas de arriba ni se cuela por un agujerito.</summary>
        private static float GroundAt(float x, float from)
        {
            var t = DestructibleTerrain.First; var sea = WaterDeathZone.Current;
            float low = sea != null ? sea.SurfaceY - 0.5f : t != null ? t.transform.position.y : from;   // por el mar, flotando
            float y = from + 0.6f;
            if (DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y))) { for (int i = 0; i < 60 && DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y)); i++) y += 0.1f; return Mathf.Max(low, y); }
            while (y > low && !DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y))) y -= 0.1f;
            return Mathf.Max(low, y + 0.05f);
        }

        private float Floor(float x)
        {
            float a = GroundAt(x - 0.8f, y), b = GroundAt(x, y), c = GroundAt(x + 0.8f, y);
            return Mathf.Max(b, (a + b + c) / 3f);
        }

        /// <summary>SOLO PRUEBAS: ponerlo de golpe sobre el suelo que se ve desde arriba.</summary>
        public void TestPlace(float x)
        {
            NetworkTurnManager.Instance.SnailX.Value = x;
            y = Weather050.GroundBelow(x, DestructibleTerrain.First) + 0.1f; y = Floor(x);
            Step = Vector2.zero; rb.position = new Vector2(x, y); transform.position = rb.position;
        }

        /// <summary>(Servidor) ¿Sigue andando? No, si se esconde, si está trepando o si tiene una rata delante.</summary>
        public bool CanAdvance(IEnumerable<NetworkHealth> rats)
        {
            if (Hiding || Mathf.Abs(Floor(rb.position.x) - y) > 0.7f) return false;
            foreach (var h in rats)
            {
                Vector2 d = h.BodyCenter - rb.position;
                if (d.x > HalfW * 0.6f && d.x < HalfW + 1.75f && d.y > -0.6f && d.y < 1.5f) return false;
            }
            return true;
        }

        public void Scare(Vector2 at, float radius)
        {
            if (Vector2.Distance(at, rb.position + Vector2.up * 1.3f) > radius + 2.2f) return;
            if (!Hiding) BeastArt.Say("caracol", 0.8f, 1.3f);
            hideUntil = Time.time + 5f;
        }

        /// <summary>¿Estos pies están sobre la concha?</summary>
        public bool Under(Vector2 feetish)
        {
            Vector2 d = feetish - rb.position;
            return Mathf.Abs(d.x) < HalfW + 0.25f && d.y > 1.2f && d.y < Top + 1.1f;
        }

        public bool Slimy(Vector2 body)
        {
            for (int i = 0; i < slime.Count; i++) if (Mathf.Abs(slime[i].p.x - body.x) < 0.3f && body.y - slime[i].p.y is > -0.3f and < 0.9f) return true;
            return false;
        }

        private void FixedUpdate()
        {
            var tm = NetworkTurnManager.Instance;
            if (tm == null || !tm.SnailHere) { Step = Vector2.zero; return; }
            float dt = Time.fixedDeltaTime, x = Mathf.MoveTowards(rb.position.x, tm.SnailX.Value, Speed * 3f * dt), f = Floor(x);
            if (Mathf.Abs(rb.position.x - tm.SnailX.Value) > 3f) x = tm.SnailX.Value;   // recién llegado a la partida
            y = !settled ? f : Mathf.MoveTowards(y, f, (f < y ? 5f : 0.7f) * dt); settled = true;
            Vector2 to = new Vector2(x, y); Step = to - rb.position;
            if (Step.sqrMagnitude > 4f) { Step = Vector2.zero; rb.position = to; }
            else rb.MovePosition(to);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime, t = Time.time; bool moving = Mathf.Abs(Step.x) > 0.0002f;
            hidden = Mathf.MoveTowards(hidden, Hiding ? 1f : 0f, dt * (Hiding ? 5f : 0.7f));
            float bob = Mathf.Sin(t * 1.7f) * 0.03f;
            head.localPosition = new Vector3(Mathf.Lerp(1.45f, 0.35f, hidden), 0.05f + bob, 0f);
            head.localScale = Vector3.one * Mathf.Lerp(1f, 0.7f, hidden);
            for (int i = 0; i < 2; i++) { eye[i].localPosition = new Vector3(0.05f + i * 0.34f, 1.12f - hidden * 0.7f, 0f); eye[i].localRotation = Quaternion.Euler(0f, 0f, -8f + i * 16f + Mathf.Sin(t * 1.3f + i * 2f) * 7f); }
            foot.sprite = BeastArt.SnailFoot(moving && (int)(t * 1.6f) % 2 == 1 ? 1 : 0);
            foot.transform.localScale = new Vector3(Mathf.Lerp(1f, 0.62f, hidden), 1f, 1f);
            shell.localPosition = new Vector3(0f, Mathf.Lerp(0.18f, 0.02f, hidden) + bob * 0.5f, 0f);
            // Atascado con una rata delante: resopla
            if (moving || Hiding) waitSince = -1f;
            else if (waitSince < 0f) waitSince = t;
            else if (t - waitSince > 2.5f && t > snortAt) { snortAt = t + Random.Range(9f, 16f); BeastArt.Say("caracol", 0.5f); WorldDamagePopup.SpawnImpact(rb.position + new Vector2(1.9f, 2.3f), "pfff…", new Color(0.9f, 0.95f, 0.8f)); }
            SlimeTick();
        }

        private void SlimeTick()
        {
            float x = rb.position.x - 1.5f;
            if (x > lastSlime + 0.45f)
            {
                lastSlime = x; float g = GroundAt(x, y);
                if (DestructibleTerrain.IsSolidAtWorld(new Vector2(x, g - 0.15f)))
                {
                    var sr = BeastFx.Part(null, "baba", BeastArt.Slime(slime.Count % 3), 3); sr.transform.position = new Vector3(x, g - 0.02f, 0f);
                    float l = GroundAt(x - 0.25f, y), r = GroundAt(x + 0.25f, y); sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(Mathf.Atan2(r - l, 0.5f) * Mathf.Rad2Deg, -50f, 50f));
                    slime.Add((sr, new Vector2(x, g), Time.time));
                }
            }
            if (slime.Count == 0) return;
            // Una por fotograma: se seca a los tres minutos, o si le vuelan el suelo
            int i = Time.frameCount % slime.Count; var z = slime[i];
            if (Time.time - z.born > 180f || !DestructibleTerrain.IsSolidAtWorld(z.p + Vector2.down * 0.2f)) { if (z.sr != null) Destroy(z.sr.gameObject); slime.RemoveAt(i); }
        }
    }
}
