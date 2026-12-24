using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.6 — EL GUSANO. La rata monta en un gusano enorme 5 segundos: bajo tierra lo
    ///  dirige a donde quiera; en el aire salta como un delfín y vuelve a hundirse. El dueño
    ///  lleva la posición; el servidor abre el túnel por donde pasa y arrolla a quien pilla.
    ///  Al acabar se mira UNA vez si el mapa aguanta con todo lo que se ha comido.
    /// </summary>
    public partial class NetworkPlayerMovement
    {
        public const float WormSeconds = 5f;
        private const float WormSpeed = 8.5f, WormTunnel = 1.15f, WormSeat = 0.72f;
        private const int WormDamage = 24, WormAgain = 8;   // 0.99.13: 30 y 10 (Lucy: «bajar un poco el daño del gusano»)

        public readonly NetworkVariable<bool> WormOn = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>Hacia dónde va la cabeza (grados).</summary>
        private readonly NetworkVariable<float> wormAngle = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Dueño
        private float wormUntil, wormFreeUntil = -1f;
        private Vector2 wormHead, wormVel;
        private bool wormInSoil;
        /// <summary>SOLO PRUEBAS: hacia dónde tira del gusano.</summary>
        public Vector2? TestWormInput;

        public float WormTime01 => Mathf.Clamp01((wormUntil - Time.time) / WormSeconds);

        /// <summary>La cabeza, un poco por debajo de la rata.</summary>
        private Vector2 WormHeadOf(Vector2 body) => body + Vector2.down * WormSeat;

        /// <summary>(Dueño) ¡Arriba!</summary>
        public void StartWorm()
        {
            if (!IsOwner || rb == null) return;
            Unpark();
            wormHead = WormHeadOf(health != null ? health.BodyCenter : rb.position);
            wormVel = new Vector2(FacingRight ? 1f : -1f, 0.15f).normalized * 5f;
            wormAngle.Value = Mathf.Atan2(wormVel.y, wormVel.x) * Mathf.Rad2Deg;
            wormUntil = Time.time + WormSeconds;
            WormSolid(false);
            WormOn.Value = true;
        }

        private void WormSolid(bool on)
        {
            foreach (var c in GetComponentsInChildren<Collider2D>()) if (c.attachedRigidbody == rb) c.isTrigger = !on;
        }

        /// <summary>¿Cuánta tierra hay alrededor de la cabeza? (0..8)</summary>
        private static int SoilAround(Vector2 at)
        {
            int n = 0;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                if (DestructibleTerrain.IsSolidAtWorld(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (WormTunnel + 0.25f))) n++;
            }
            return n;
        }

        /// <summary>(Dueño) Un paso montada en el gusano. true = la física de siempre no pinta nada.</summary>
        private bool WormFixedTick()
        {
            float dt = Time.fixedDeltaTime;
            if (!WormOn.Value)
            {
                if (wormFreeUntil < 0f) return false;
                // Recién bajada: hasta que el túnel no esté abierto aquí, no se choca con nada
                Vector2 b = health != null ? health.BodyCenter : rb.position;
                if (Time.time < wormFreeUntil && DestructibleTerrain.IsSolidAtWorld(b)) { rb.linearVelocity = Vector2.zero; return true; }
                wormFreeUntil = -1f;
                WormSolid(true);
                peakYSinceLastGround = rb.position.y;
                rb.linearVelocity = new Vector2(Mathf.Clamp(wormVel.x, -3f, 3f), 5.5f);
                BeginKnockbackFlight(0.3f);
                return false;
            }
            if (Time.time > wormUntil || !CanControl() || (health != null && health.IsDead.Value)) { EndWorm(); return true; }

            Vector2 want = TestWormInput ?? new Vector2(Ratms.UI.Controls.Horizontal,
                Mathf.Clamp(Ratms.UI.Controls.Aim + (Ratms.UI.Controls.Held(Ratms.UI.Controls.Act.Jump) ? 1f : 0f), -1f, 1f));
            if (Chaos.On(ChaosMod.Reversed)) want = -want;
            wormInSoil = SoilAround(wormHead) >= 2;
            if (wormInSoil)
            {
                float ang = Mathf.Atan2(wormVel.y, wormVel.x) * Mathf.Rad2Deg;
                if (want.sqrMagnitude > 0.05f) ang = Mathf.MoveTowardsAngle(ang, Mathf.Atan2(want.y, want.x) * Mathf.Rad2Deg, 270f * dt);
                float speed = Mathf.MoveTowards(wormVel.magnitude, WormSpeed, 26f * dt);
                wormVel = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * speed;
            }
            else
            {
                wormVel.y -= 17f * dt;
                wormVel.x = Mathf.MoveTowards(wormVel.x, Mathf.Clamp(wormVel.x + want.x * 4f, -WormSpeed, WormSpeed), 7f * dt);
                wormVel = Vector2.ClampMagnitude(wormVel, 13f);
            }
            wormHead += wormVel * dt;

            // Ni se sale del mapa ni se mete en el mar
            var t = DestructibleTerrain.First;
            if (t != null)
            {
                float x0 = t.transform.position.x + 1.2f, x1 = t.transform.position.x + t.WorldSize.x - 1.2f;
                if (wormHead.x < x0) { wormHead.x = x0; wormVel.x = Mathf.Abs(wormVel.x); }
                if (wormHead.x > x1) { wormHead.x = x1; wormVel.x = -Mathf.Abs(wormVel.x); }
            }
            var sea = WaterDeathZone.Current;
            float low = (sea != null ? sea.SurfaceY : t != null ? t.transform.position.y : -99f) + 1.3f;
            if (wormHead.y < low) { wormHead.y = low; wormVel.y = Mathf.Max(3f, Mathf.Abs(wormVel.y)); }

            wormAngle.Value = Mathf.Atan2(wormVel.y, wormVel.x) * Mathf.Rad2Deg;
            Vector2 bodyOff = health != null ? health.BodyCenter - rb.position : Vector2.zero;
            rb.linearVelocity = Vector2.zero;
            rb.position = wormHead + Vector2.up * WormSeat - bodyOff;
            transform.position = new Vector3(rb.position.x, rb.position.y, transform.position.z);
            if (Mathf.Abs(wormVel.x) > 1.5f) facingRight.Value = wormVel.x > 0f;
            peakYSinceLastGround = rb.position.y;
            return true;
        }

        private void EndWorm()
        {
            if (!IsOwner || !WormOn.Value) return;
            WormOn.Value = false;
            TestWormInput = null;
            wormFreeUntil = Time.time + 0.6f;
            EndTurnIn(3f);
        }

        // ==============================================================
        //  SERVIDOR: túnel y atropellos
        // ==============================================================
        private bool wormWas;
        private Vector2 lastTunnel, wormDir;
        private readonly Dictionary<ulong, float> wormHits = new();

        private void WormServerUpdate()
        {
            Vector2 body = health != null ? health.BodyCenter : (Vector2)transform.position;
            Vector2 head = WormHeadOf(body);
            var land = NetworkDestructibleTerrain.Instance;
            if (!WormOn.Value)
            {
                if (!wormWas) return;
                wormWas = false;
                land?.ServerTunnel(head + Vector2.up * 0.3f, WormTunnel);
                land?.QueueCollapseCheck(head, 0f);   // ¿aguanta el mapa con todo lo que se ha comido?
                return;
            }
            if (!wormWas)
            {
                wormWas = true;
                wormHits.Clear();
                lastTunnel = head + Vector2.one * 99f;
                NetworkTurnManager.Instance?.HoldTurnServer(WormSeconds + 5f);
            }
            float moved = Vector2.Distance(head, lastTunnel);
            if (moved < 0.45f) return;
            if (moved < 5f) wormDir = (head - lastTunnel).normalized;
            // Si ha avanzado mucho de golpe (red), se rellena el hueco para que no queden tabiques
            int steps = moved < 5f ? Mathf.CeilToInt(moved / 0.8f) : 1;
            for (int i = 1; i <= steps; i++) land?.ServerTunnel(Vector2.Lerp(moved < 5f ? lastTunnel : head, head, i / (float)steps), WormTunnel);
            lastTunnel = head;

            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                if (m == null || m == this || !m.IsSpawned) continue;
                var h = m.GetComponent<NetworkHealth>();
                if (h == null || h.IsDead.Value) continue;
                if (Vector2.Distance(h.BodyCenter, head + wormDir * 0.5f) > 1.55f) continue;
                if (wormHits.TryGetValue(m.NetworkObjectId, out float when) && Time.time < when + 1.2f) continue;
                bool first = !wormHits.ContainsKey(m.NetworkObjectId);
                wormHits[m.NetworkObjectId] = Time.time;
                h.ApplyDamageServer(first ? WormDamage : WormAgain, h.BodyCenter, DamageType.Melee, head, DamageCause.Gusano);
                h.ApplyKnockbackClientRpc((wormDir + Vector2.up * 0.7f).normalized * Push.Worm, 0.6f);
                WormHitClientRpc(h.BodyCenter);
            }
        }

        [ClientRpc]
        private void WormHitClientRpc(Vector2 at)
        {
            Sfx.Play(Sfx.Id.GoreBurst, 0.8f);
            Fx.Impact(at, 1.3f);
            CameraFollow.Instance?.Shake(0.35f, 0.3f);
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.9f, "¡ÑAM!", new Color(1f, 0.6f, 0.4f));
        }

        // ==============================================================
        //  TODOS: el gusano que se ve
        // ==============================================================
        private WormView wormView;

        private void WormLateUpdate()
        {
            if (!WormOn.Value)
            {
                if (wormView != null) { wormView.Leave(); wormView = null; }
                return;
            }
            Vector2 head = WormHeadOf(health != null ? health.BodyCenter : (Vector2)transform.position);
            if (wormView == null)
            {
                wormView = new GameObject("Gusano").AddComponent<WormView>();
                wormView.Begin(head, wormAngle.Value);
                CameraFollow.Instance?.FollowTransform(wormView.Eye, WormSeconds + 0.4f, 1.6f);
            }
            wormView.Set(head, wormAngle.Value);
        }
    }
}
