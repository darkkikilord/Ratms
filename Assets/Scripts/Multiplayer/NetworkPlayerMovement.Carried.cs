using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — SE LA LLEVAN: la gaviota y el tentáculo cargan con una rata. Todos los PCs saben el
    ///  camino; solo su dueño la mueve (como todo lo demás). Al soltarla, vuelve a caer como siempre.
    /// </summary>
    public partial class NetworkPlayerMovement
    {
        private Vector2 carryA, carryB, carryExit;
        private float carryStart = -1f, carryTime, carryArc;
        public bool Carried => carryStart >= 0f && Time.time < carryStart + carryTime;

        public static Vector2 CarryAt(Vector2 a, Vector2 b, float arc, float k)
        {
            float s = Mathf.SmoothStep(0f, 1f, k);
            return Vector2.Lerp(a, b, s) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * arc);
        }

        [ClientRpc]
        public void CarryClientRpc(Vector2 to, float arc, float seconds, Vector2 exit)
        {
            carryA = Health != null ? Health.BodyCenter : (Vector2)transform.position;
            carryB = to; carryArc = arc; carryTime = Mathf.Clamp(seconds, 0.1f, 8f); carryExit = exit;
            carryStart = Time.time;
            RatVoice.Say(this, RatVoice.Kind.Panic);
            if (!IsOwner) return;
            if (rope != null && rope.IsAttached) rope.Release();
            Unpark();
            WormSolid(false);
        }

        /// <summary>(Dueño) true = va colgando: la física de siempre no pinta nada.</summary>
        private bool CarryFixedTick()
        {
            if (carryStart < 0f) return false;
            if (health != null && health.IsDead.Value) { EndCarry(); return false; }
            float k = Mathf.Clamp01((Time.time - carryStart) / carryTime);
            Vector2 off = health != null ? health.BodyCenter - rb.position : Vector2.zero;
            rb.linearVelocity = Vector2.zero;
            rb.position = CarryAt(carryA, carryB, carryArc, k) - off;
            transform.position = new Vector3(rb.position.x, rb.position.y, transform.position.z);
            peakYSinceLastGround = rb.position.y;
            if (k < 1f) return true;
            EndCarry();
            rb.linearVelocity = carryExit;
            BeginKnockbackFlight(0.3f);
            return false;
        }

        private void EndCarry() { carryStart = -1f; WormSolid(true); }

        // ------------------------------------------------------------ el Caracolón
        /// <summary>(Dueño) Si está subida al Caracolón, va con él (aunque esté quieta y clavada).</summary>
        private void SnailRideTick()
        {
            var s = SnailView.Current;
            if (s == null || s.Step == Vector2.zero || !s.Under(transform.position)) return;
            rb.position += s.Step;
            transform.position += (Vector3)s.Step;
            peakYSinceLastGround = rb.position.y;
        }

        private bool OnSlime()
        {
            var s = SnailView.Current;
            return s != null && s.Slimy(transform.position);
        }
    }
}
