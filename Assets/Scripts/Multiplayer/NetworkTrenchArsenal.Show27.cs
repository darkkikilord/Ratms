using System.Collections;
using System.Collections.Generic;
using Ratms.UI;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.27 — La kamikaze corre gritando antes de reventar (y las de alrededor pegan un bote para apartarse), el
    ///  martillo neumático vibra y amontona la tierra a los lados, y el paracaídas es el de la entrada.
    /// </summary>
    public partial class NetworkTrenchArsenal
    {
        public const float KamikazeSeconds = 2.4f, DrillStep = 0.16f; public const int DrillSteps = 10;
        /// <summary>Pruebas.</summary>
        public static int KamikazeRuns, Hops, Heaps, ChutesOpen, ChutesDraped;

        // ================================================================= la kamikaze
        private float kamiFrom = -9f, kamiUntil = -9f; private bool kamiGoing, kamiNow;
        /// <summary>Está corriendo con el chaleco puesto (todos los PCs).</summary>
        public bool KamikazeRun => Time.time < kamiUntil && ownHealth != null && !ownHealth.IsDead.Value;
        /// <summary>0 = acaba de salir, 1 = revienta.</summary>
        public float KamikazeK => Mathf.Clamp01((Time.time - kamiFrom) / KamikazeSeconds);
        /// <summary>Con el chaleco se corre que se las pela.</summary>
        public float RunBoost => KamikazeRun ? 1.75f : 1f;

        private IEnumerator KamikazeRoutine()
        {
            if (kamiGoing || ownHealth == null) yield break;
            kamiGoing = true; kamiNow = false; KamikazeClientRpc(); var hopped = new HashSet<ulong>(); float t0 = Time.time;
            while (Time.time - t0 < KamikazeSeconds && !kamiNow)
            {
                if (ownHealth == null || ownHealth.IsDead.Value) { kamiGoing = false; KamikazeOverClientRpc(); yield break; }
                if (Time.time - t0 > 0.35f) foreach (var m in new List<NetworkPlayerMovement>(NetworkPlayerMovement.All)) if (m != null && m != movement && m.Health != null && !m.Health.IsDead.Value && !hopped.Contains(m.NetworkObjectId)) TryHop(m, hopped);
                yield return null;
            }
            kamiGoing = false; KamikazeOverClientRpc(); if (ownHealth == null || ownHealth.IsDead.Value) yield break;
            Vector2 body = ownHealth.BodyCenter; BlastServer(body, 3f, 60, Push.Kamikaze, ownHealth);
            if (!ownHealth.IsDead.Value) ownHealth.ApplyDamageServer(9999, body, DamageType.Explosion, body);
        }

        /// <summary>Al verla venir, un botecito para apartarse. Solo si al otro lado hay suelo: nadie se tira al agua por esto.</summary>
        private void TryHop(NetworkPlayerMovement m, HashSet<ulong> hopped)
        {
            Vector2 me = ownHealth.BodyCenter, b = m.Health.BodyCenter; if (Vector2.Distance(me, b) > 2.3f || m.Glued.Value) return;
            hopped.Add(m.NetworkObjectId); float dir = b.x >= me.x ? 1f : -1f; float feet = m.Health.FeetY; bool Floor(float x) { for (float y = feet + 0.35f; y > feet - 0.6f; y -= 0.06f) if (DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y))) return y < feet + 0.3f && !WaterPools.IsWater(new Vector2(x, y + 0.1f)); return false; }
            if (!Floor(b.x + dir * 0.5f) || !Floor(b.x + dir * 1f) || !Floor(b.x + dir * 1.5f)) return;
            Hops++; m.Health.PushClientRpc(new Vector2(dir * 1.7f, 3f), 0.35f); HopFxClientRpc(m.NetworkObjectId);
        }

        [ClientRpc]
        private void HopFxClientRpc(ulong id)
        {
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.NetworkObjectId == id) { RatVoice.Say(m, RatVoice.Kind.Gasp); if (m.TryGetComponent<RatAppearance>(out var look)) look.MakeFace(RatAppearance.Face.Panic, 2f); Fx.LandDust(new Vector2(m.transform.position.x, m.Health.FeetY), 0.3f); }
        }
        [ClientRpc]
        private void KamikazeClientRpc()
        {
            KamikazeRuns++; kamiFrom = Time.time; kamiUntil = Time.time + KamikazeSeconds + 0.6f; RatVoice.Say(movement, RatVoice.Kind.Panic); Sfx.Play(Sfx.Id.Beep, 0.6f, 0f);
            SpeechBubbles.Say(transform, Loc.T(Pick27("¡AAAAAAAAH!", "¡QUITAAAAOS!", "¡Decidle a mi madre que no fui yooo!", "¡ABRAZO GRUPAAAL!")), KamikazeSeconds); if (ownHealth != null) CameraFollow.Instance?.FollowTransform(transform, KamikazeSeconds);
        }
        [ClientRpc] private void KamikazeOverClientRpc() => kamiUntil = -9f;
        [ServerRpc] private void KamikazeNowServerRpc() => kamiNow = true;
        private static string Pick27(params string[] s) => s[Random.Range(0, s.Length)];

        // ================================================================= el martillo
        private float drillFrom = -9f, drillUntil = -9f;
        /// <summary>Lo tiene sacado (o está dándole).</summary>
        public bool HoldsDrill => Drilling || Equipped == WeaponsMenuUI.WeaponId.Drill && movement != null && !movement.FiredThisTurn && NetworkTurnManager.Instance != null && NetworkTurnManager.Instance.CurrentRatId.Value == movement.NetworkObjectId && !NetworkTurnManager.Instance.InTransition.Value;
        public bool Drilling => Time.time < drillUntil;

        private IEnumerator DrillRoutine()
        {
            var land = NetworkDestructibleTerrain.Instance; if (land == null || ownHealth == null) yield break;
            Vector2 start = ownHealth.BodyCenter; float feet = ownHealth.FeetY; DrillClientRpc(DrillSteps * DrillStep);
            for (int i = 1; i <= DrillSteps; i++)
            {
                land.ServerDig(start + Vector2.down * (0.4f * i), 0.55f);
                if (i == 4 || i == 8) for (int s = -1; s <= 1; s += 2) Heap(land, new Vector2(start.x + s * 1.18f, feet), i == 4 ? 0.22f : 0.42f);
                yield return new WaitForSeconds(DrillStep);
            }
        }
        /// <summary>La tierra que saca, a los lados. Es tierra de verdad; si hay una rata justo ahí, no se la entierra.</summary>
        private void Heap(NetworkDestructibleTerrain land, Vector2 at, float h)
        {
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m != movement && m.Health != null && !m.Health.IsDead.Value && Vector2.Distance(m.Health.BodyCenter, at) < 0.95f) return;
            for (float y = at.y + 0.5f; y > at.y - 0.6f; y -= 0.04f) if (DestructibleTerrain.IsSolidAtWorld(new Vector2(at.x, y))) { if (y > at.y + 0.45f) return; Heaps++; land.ServerMound(new Vector2(at.x, y - 0.03f), 0.95f, h); return; }
        }
        [ClientRpc] private void DrillClientRpc(float seconds) { drillFrom = Time.time; drillUntil = Time.time + seconds; WorldDamagePopup.SpawnImpact((Vector2)transform.position + new Vector2(0.9f, 1.4f), "¡TRRRRRRRR!", new Color(1f, 0.9f, 0.55f)); }

        // ================================================================= el paracaídas
        private float parachuteUntil, chuteVy; private Canopy chute; private Vector2 chuteLast;

        [ClientRpc]
        private void ParachuteClientRpc(float _) { parachuteUntil = Time.time + 9f; Sfx.Play(Sfx.Id.Swish, 0.5f); }

        private void UpdateParachute()
        {
            Vector2 b = ownHealth != null ? ownHealth.BodyCenter : (Vector2)transform.position; float dt = Time.deltaTime; if (dt > 0f) chuteVy = Mathf.Lerp(chuteVy, Mathf.Clamp((b.y - chuteLast.y) / dt, -30f, 30f), 1f - Mathf.Exp(-20f * dt)); chuteLast = b;
            if (movement != null) movement.ChuteDrift = 0f; bool live = Time.time < parachuteUntil && (ownHealth == null || !ownHealth.IsDead.Value); if (!live && chute == null) return;
            float feet = ownHealth != null ? ownHealth.FeetY : b.y - 0.4f; bool floor = DestructibleTerrain.IsSolidAtWorld(new Vector2(b.x, feet - 0.12f)) || DestructibleTerrain.IsSolidAtWorld(new Vector2(b.x - 0.2f, feet - 0.12f)) || DestructibleTerrain.IsSolidAtWorld(new Vector2(b.x + 0.2f, feet - 0.12f));
            bool want = live && !floor && (chute != null || chuteVy < -0.9f);
            if (want && chute == null) { chute = Canopy.Open(movement != null ? movement.TeamIndex.Value : 0); ChutesOpen++; Sfx.Play(Sfx.Id.Swish, 0.9f); Sfx.Play(Sfx.Id.Pop, 0.35f); }
            if (chute != null) { if (want) chute.Hang(b); else { if (floor && live) { chute.Drape(transform, feet - transform.position.y); ChutesDraped++; Fx.LandDust(new Vector2(b.x, feet), 0.5f); } else chute.Fold(); chute = null; } }
            if (!IsOwner || !live) return; var rb = GetComponent<Rigidbody2D>(); if (rb == null || rb.linearVelocity.y > -1.4f) return;
            if (movement != null && chute != null) movement.ChuteDrift = Mathf.Clamp(NetworkTurnManager.WindAcceleration * 0.28f, -2.2f, 2.2f); rb.linearVelocity = new Vector2(rb.linearVelocity.x, -1.4f); movement?.TestResetFallTracking();
        }
    }
}
