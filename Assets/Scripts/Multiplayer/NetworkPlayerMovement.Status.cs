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
        private SpriteRenderer balloonSr;               // todos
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
            Vector2 at = balloonSr != null ? (Vector2)balloonSr.transform.position + Vector2.up * 0.35f : (Vector2)transform.position + Vector2.up * 1.5f;
            Sfx.Play(Sfx.Id.Pop, 1f, 0.05f);
            Fx.Sparks(at, 10, new Color(0.95f, 0.25f, 0.3f, 1f), 1.5f, 4f);
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.3f, "¡PLOF!", new Color(1f, 0.45f, 0.45f));
            RatVoice.Say(this, RatVoice.Kind.Hey, 0.8f);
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
                else if (Time.time > balloonUntil || tooHigh) PopBalloonServer();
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
            bool balloon = BalloonOn.Value && (health == null || !health.IsDead.Value);
            if (balloon && balloonSr == null)
            {
                var go = new GameObject("GloboAtado");
                balloonSr = go.AddComponent<SpriteRenderer>();
                Ratms.World.GameLights.Light(balloonSr);
                balloonSr.sprite = WeaponArt.PartyBalloon();
                balloonSr.sortingOrder = 58;
            }
            if (balloonSr != null)
            {
                if (balloonSr.gameObject.activeSelf != balloon) balloonSr.gameObject.SetActive(balloon);
                if (balloon)
                {
                    Vector2 top = health != null ? health.BodyCenter + Vector2.up * 0.3f : (Vector2)transform.position + Vector2.up;
                    balloonSr.transform.position = new Vector3(top.x, top.y, 0f);
                    balloonSr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.3f) * 9f);
                    balloonSr.transform.localScale = Vector3.one * 1.5f;
                }
            }
        }

        private void DestroyStatusVisuals()
        {
            DestroyStatus2Visuals();
            if (balloonSr != null) Destroy(balloonSr.gameObject);
            if (jetSr != null) Destroy(jetSr.gameObject);   // 0.84
        }
    }
}
