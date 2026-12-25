using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — ESTADOS RAROS DE LA RATA que traen las armas de la macro
    ///  actualización. Los decide el SERVIDOR (NetworkVariables) y la física la
    ///  aplica el DUEÑO (como siempre); el dibujo lo ven todos.
    ///
    ///   · Globo atado: sube flotando, el viento la lleva; revienta si le hacen
    ///     daño o a los 7 s (y entonces cae: daño por caída normal).
    ///   · Recolocar (cambiazo): el servidor manda al dueño "ponte aquí".
    /// </summary>
    public partial class NetworkPlayerMovement
    {
        // ==============================================================
        //  RECOLOCAR (cambiazo)
        // ==============================================================
        /// <summary>El servidor pide al dueño que ponga el CUERPO de la rata en <paramref name="body"/>.</summary>
        [ClientRpc]
        public void ForceMoveClientRpc(Vector2 body)
        {
            if (!IsOwner || rb == null) return;
            if (health == null) health = GetComponent<NetworkHealth>();
            Vector2 pivotToBody = health != null ? health.BodyCenter - (Vector2)transform.position : Vector2.zero;
            rb.position = body - pivotToBody;
            rb.linearVelocity = Vector2.zero;
            transform.position = rb.position;
            OnTeleported();
        }

        // ==============================================================
        //  GLOBO ATADO
        // ==============================================================
        /// <summary>¿Lleva un globo atado? (la sube flotando)</summary>
        public readonly NetworkVariable<bool> BalloonOn = new(false);
        private float balloonUntil, balloonSafeUntil;   // servidor
        private bool balloonPhys;                       // dueño
        private Ratms.World.DestructibleTerrain terrainRef;

        /// <summary>(Servidor) Le ata un globo durante <paramref name="seconds"/> s.</summary>
        public void TieBalloonServer(float seconds)
        {
            if (!IsServer) return;
            BalloonOn.Value = true;
            balloonUntil = Time.time + seconds;
            balloonSafeUntil = Time.time + 0.6f;   // que el propio "atar" no lo reviente
        }

        /// <summary>(Servidor) ¡PLOF! El globo revienta y la rata cae.</summary>
        public void PopBalloonServer()
        {
            if (!IsServer || !BalloonOn.Value) return;
            BalloonOn.Value = false;
            BalloonPopClientRpc();
        }

        [ClientRpc]
        private void BalloonPopClientRpc()
        {
            var look = GetComponent<RatAppearance>(); Vector2 at = look != null && look.BalloonAt is Vector2 q ? q : (Vector2)transform.position + Vector2.up * 2f;
            if (look != null) look.BalloonPop();
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.3f, "¡PLOP!", new Color(1f, 0.45f, 0.45f));
            RatVoice.Say(this, RatVoice.Kind.Hey, 0.8f);
        }

        /// <summary>0.99.26 (Servidor) Una bala que pasa por el globo lo pincha.</summary>
        public static void PopBalloonsOnLine(Vector2 a, Vector2 b)
        {
            foreach (var m in All)
            {
                if (m == null || !m.BalloonOn.Value || Time.time < m.balloonSafeUntil || !m.TryGetComponent<RatAppearance>(out var look) || look.BalloonAt is not Vector2 c) continue;
                Vector2 d = b - a; float k = d.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(c - a, d) / d.sqrMagnitude) : 0f;
                if (Vector2.Distance(a + d * k, c) < 0.62f) m.PopBalloonServer();
            }
        }
        private static readonly Collider2D[] balloonHits = new Collider2D[12];
        /// <summary>(Servidor) ¿Le ha dado un cohete, una granada o una flecha?</summary>
        private bool BalloonStruck()
        {
            if (Time.time < balloonSafeUntil || !TryGetComponent<RatAppearance>(out var look) || look.BalloonAt is not Vector2 c) return false;
            int n = Physics2D.OverlapCircleNonAlloc(c, 0.55f, balloonHits);
            for (int i = 0; i < n; i++) { var o = balloonHits[i]; if (o != null && (o.GetComponentInParent<NetworkMissile>() != null || o.GetComponentInParent<NetworkGrenade>() != null || o.GetComponentInParent<NetworkGadget>() != null)) return true; }
            return false;
        }

        /// <summary>Al hacerle daño a una rata con globo, el globo revienta.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void HookStatusEvents()
        {
            NetworkHealth.OnDamagedServer -= OnAnyRatDamaged;
            NetworkHealth.OnDamagedServer += OnAnyRatDamaged;
        }

        private static void OnAnyRatDamaged(NetworkHealth h, int lost)
        {
            if (h == null || lost <= 0) return;
            var m = h.GetComponent<NetworkPlayerMovement>();
            if (m != null && m.BalloonOn.Value && Time.time > m.balloonSafeUntil) m.PopBalloonServer();
        }

        // ==============================================================
        //  TICKS
        // ==============================================================
        /// <summary>(Servidor) caducidad de los estados.</summary>
        private void StatusServerUpdate()
        {
            Status2ServerUpdate();
            WormServerUpdate();   // 0.99.6
            if (BalloonOn.Value)
            {
                bool dead = health != null && health.IsDead.Value;
                if (terrainRef == null) terrainRef = FindFirstObjectByType<Ratms.World.DestructibleTerrain>();
                var t = terrainRef;
                bool tooHigh = t != null && health != null && health.BodyCenter.y > t.transform.position.y + t.WorldSize.y + 4f;
                if (dead) BalloonOn.Value = false;
                else if (Time.time > balloonUntil || tooHigh || BalloonStruck()) PopBalloonServer();
            }
        }

        /// <summary>(Dueño) Física de los estados. true = ya está, no hagas el resto del paso.</summary>
        private bool StatusFixedTick()
        {
            if (Status2FixedTick()) return true;
            if (BalloonOn.Value && (health == null || !health.IsDead.Value))
            {
                if (!balloonPhys)
                {
                    balloonPhys = true;
                    Unpark();
                    if (defaultGravityScale < 0f) defaultGravityScale = rb.gravityScale;
                    BeginKnockbackFlight(0.2f);
                }
                rb.gravityScale = 0f;
                float wind = NetworkTurnManager.Instance != null ? NetworkTurnManager.Instance.Wind.Value : 0f;
                Vector2 v = rb.linearVelocity;
                v.y = Mathf.MoveTowards(v.y, 1.8f, 7f * Time.fixedDeltaTime);
                float steer = CanControl() ? inputX * 0.9f : 0f;   // la suya puede patalear un poco
                v.x = Mathf.MoveTowards(v.x, wind * 2.2f + steer, 3f * Time.fixedDeltaTime);
                rb.linearVelocity = v;
                rb.linearDamping = 0f;
                return true;
            }
            if (balloonPhys)
            {
                balloonPhys = false;
                rb.gravityScale = defaultGravityScale >= 0f ? defaultGravityScale : 1f;
            }
            return false;
        }

        /// <summary>(Todos) Dibujo de los estados.</summary>
        private void StatusLateUpdate()
        {
            Status2LateUpdate();
            WormLateUpdate();   // 0.99.6
            DropVisualTick();   // 1.0
        }

        private void DestroyStatusVisuals()
        {
            DestroyStatus2Visuals();
            if (jetSr != null) Destroy(jetSr.gameObject);   // 0.84
        }
    }
}
