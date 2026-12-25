using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.22 — CLAVADA A LA PARED: si una flecha le da y detrás hay pared, se la lleva y la deja
    ///  colgando de ella. En su turno puede disparar, pero para bajar hay que dar tres tirones
    ///  (saltar). También se suelta con un golpe, si desaparece la pared o al acabar su turno.
    /// </summary>
    public partial class NetworkPlayerMovement
    {
        public readonly NetworkVariable<bool> Pinned = new(false);
        private readonly NetworkVariable<Vector2> pinAt = new(), pinDir = new();   // dónde queda el centro del cuerpo y hacia dónde iba la flecha
        private float pinnedSince, nextPinCheck; private int pinTugs; private bool pinThere;
        private SpriteRenderer pinSr;
        public static int TestPins;

        /// <summary>(Servidor) ¿Hay pared detrás? Pues clavada.</summary>
        public bool PinServer(Vector2 dir)
        {
            if (!IsServer || health == null || health.IsDead.Value || Pinned.Value || dir.sqrMagnitude < 0.01f) return false;
            dir.Normalize(); if (dir.y < -0.75f) return false;   // al suelo no tiene gracia
            Vector2 c = health.BodyCenter;
            for (float d = 0.3f; d < 2.6f; d += 0.08f)
            {
                if (!Ratms.World.DestructibleTerrain.IsSolidAtWorld(c + dir * d)) continue;
                var col = GetComponent<Collider2D>(); float half = col != null ? col.bounds.extents.x + 0.06f : 0.4f;
                pinDir.Value = dir; pinAt.Value = c + dir * Mathf.Max(0f, d - half); Pinned.Value = true; TestPins++;
                PinFxClientRpc(true); return true;
            }
            return false;
        }

        public void UnpinServer() { if (!IsServer || !Pinned.Value) return; Pinned.Value = false; PinFxClientRpc(false); }
        [ServerRpc] private void UnpinServerRpc() => UnpinServer();

        [ClientRpc]
        private void PinFxClientRpc(bool on)
        {
            pinnedSince = Time.time; pinTugs = 0; pinThere = false;
            Vector2 at = health != null ? health.BodyCenter : (Vector2)transform.position;
            if (on) { WorldDamagePopup.SpawnImpact(at + Vector2.up * 1f, "¡CLAVADA!", new Color(1f, 0.9f, 0.6f)); Sfx.Play(Sfx.Id.Thud, 1f, 0.05f); Sfx.Play(Sfx.Id.Twang, 0.5f, 0.1f); }
            else { Sfx.Play(Sfx.Id.Pop, 0.8f, 0.1f); Fx.Dust(at, -pinDir.Value, 5); }
        }

        /// <summary>(Dueño) Clavada, saltar es dar tirones. true = la tecla ya se ha gastado.</summary>
        private bool PinnedTug()
        {
            if (!Pinned.Value) return false;
            pinTugs++;
            Sfx.Play(Sfx.Id.Squeak, 0.6f, 0.2f);
            if (health != null) WorldDamagePopup.SpawnImpact(health.BodyCenter + Vector2.up * 0.9f, pinTugs == 1 ? "¡Ñññg!" : pinTugs == 2 ? "¡Casi, casi!" : "¡Suelta!", new Color(1f, 0.9f, 0.6f));
            if (pinTugs >= 3) UnpinServerRpc();
            return true;
        }

        /// <summary>(Dueño) Un golpe la desclava (pero no el del propio flechazo).</summary>
        private void PinnedHit() { if (IsOwner && Pinned.Value && Time.time - pinnedSince > 0.5f) UnpinServerRpc(); }

        private bool PinFixedTick()
        {
            if (!Pinned.Value || health == null || health.IsDead.Value) return false;
            Vector2 to = rb.position + (pinAt.Value - health.BodyCenter);
            float far = (to - rb.position).magnitude;
            if (pinThere && far > 2.5f) { UnpinServerRpc(); return false; }   // se ha teletransportado o se la han llevado
            if (rope != null && rope.IsAttached) { UnpinServerRpc(); return false; }
            Unpark();
            float shake = pinTugs > 0 && CanControl() ? Mathf.Sin(Time.time * 40f) * 0.012f : 0f;
            rb.linearVelocity = Vector2.zero; rb.position = Vector2.MoveTowards(rb.position, to + Vector2.right * shake, 20f * Time.fixedDeltaTime);
            if (far < 0.05f) pinThere = true;
            TestResetFallTracking();   // colgada no cae
            return true;
        }

        private void PinServerUpdate()
        {
            if (!Pinned.Value || Time.time < nextPinCheck) return;
            nextPinCheck = Time.time + 0.2f;
            if (health != null && health.IsDead.Value) { Pinned.Value = false; return; }
            bool wall = false; for (float d = 0.2f; d < 1f && !wall; d += 0.1f) wall = Ratms.World.DestructibleTerrain.IsSolidAtWorld(pinAt.Value + pinDir.Value * d);
            if (!wall) UnpinServer();
        }

        private void PinLateUpdate()
        {
            bool on = Pinned.Value && health != null && !health.IsDead.Value;
            if (!on) { if (pinSr != null) pinSr.enabled = false; return; }
            if (pinSr == null) { pinSr = new GameObject("FlechaQueClava").AddComponent<SpriteRenderer>(); Ratms.World.GameLights.Light(pinSr); pinSr.sprite = WeaponArt.ArrowBody(); pinSr.sortingOrder = 62; }
            pinSr.enabled = true; Vector2 d = pinDir.Value; float q = Time.time - pinnedSince, wob = q < 1.2f ? Mathf.Sin(q * 65f) * 11f * (1f - q / 1.2f) : 0f;
            pinSr.transform.SetPositionAndRotation(health.BodyCenter - d * 0.05f, Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + wob)); pinSr.transform.localScale = Vector3.one * 1.6f;
        }
        private void PinDestroy() { if (pinSr != null) Destroy(pinSr.gameObject); }
    }
}
