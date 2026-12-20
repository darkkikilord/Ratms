using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.84 — Lo que el MODO CAOS le hace al cuerpo de la rata. Todo lo aplica
    ///  el DUEÑO (es quien simula su física) preguntando a <see cref="Chaos.On"/>.
    /// </summary>
    public partial class NetworkPlayerMovement
    {
        /// <summary>Cafeína: anda el doble de rápido.</summary>
        private static float ChaosSpeed => Chaos.On(ChaosMod.Caffeine) ? 2f : 1f;
        /// <summary>Cafeína: salta el doble de ALTO (√2 de velocidad).</summary>
        private static float ChaosJump => Chaos.On(ChaosMod.Caffeine) ? 1.41f : 1f;

        /// <summary>Puntería borracha: balanceo de la mira en grados (dos ondas para que no se aprenda).</summary>
        private static float ChaosAimSway()
        {
            if (!Chaos.On(ChaosMod.DrunkAim)) return 0f;
            float t = Time.time;
            return Mathf.Sin(t * 1.7f) * 13f + Mathf.Sin(t * 3.1f + 0.7f) * 6f;
        }

        /// <summary>Armas que "pegan culatazo": las que disparan o lanzan algo en la dirección apuntada.</summary>
        private static bool KicksBack(WeaponsMenuUI.WeaponId w) => w switch
        {
            WeaponsMenuUI.WeaponId.Bazooka or WeaponsMenuUI.WeaponId.Grenade or WeaponsMenuUI.WeaponId.ClusterBomb
                or WeaponsMenuUI.WeaponId.Shotgun or WeaponsMenuUI.WeaponId.MachineGun or WeaponsMenuUI.WeaponId.Flamethrower
                or WeaponsMenuUI.WeaponId.Mortar or WeaponsMenuUI.WeaponId.GasCan or WeaponsMenuUI.WeaponId.Cheese
                or WeaponsMenuUI.WeaponId.HolyCheese or WeaponsMenuUI.WeaponId.Sniper or WeaponsMenuUI.WeaponId.Bow
                or WeaponsMenuUI.WeaponId.Banana or WeaponsMenuUI.WeaponId.Molotov or WeaponsMenuUI.WeaponId.Fireball
                or WeaponsMenuUI.WeaponId.Pistol or WeaponsMenuUI.WeaponId.WaterGun or WeaponsMenuUI.WeaponId.WaterBalloon
                or WeaponsMenuUI.WeaponId.Roulette or WeaponsMenuUI.WeaponId.Fireworks or WeaponsMenuUI.WeaponId.Boomerang
                or WeaponsMenuUI.WeaponId.Magnet or WeaponsMenuUI.WeaponId.Foam or WeaponsMenuUI.WeaponId.Glue
                or WeaponsMenuUI.WeaponId.Hornets or WeaponsMenuUI.WeaponId.ShrinkRay or WeaponsMenuUI.WeaponId.GrowRay
                or WeaponsMenuUI.WeaponId.Limpet => true,
            _ => false,
        };

        /// <summary>(Dueño) Retroceso bestia: sale despedida en dirección contraria al disparo.</summary>
        private void ChaosRecoil(WeaponsMenuUI.WeaponId w)
        {
            if (!IsOwner || rb == null || !KicksBack(w) || !Chaos.On(ChaosMod.Recoil)) return;
            Vector2 back = -GetWeaponForward();
            BeginKnockbackFlight(0.45f);
            rb.linearVelocity = back * 8.5f + Vector2.up * 2.5f;
            Fx.Dust((Vector2)HandPosition, back, 8);
        }

        private Vector2 velocityBeforeHit;

        /// <summary>Ratas de goma: rebota con la velocidad que traía (Box2D ya la ha frenado cuando avisa del choque).</summary>
        private void OnCollisionEnter2D(Collision2D c)
        {
            if (!IsOwner || rb == null || c.contactCount == 0 || !Chaos.On(ChaosMod.RubberRats)) return;
            if (health != null && health.IsDead.Value) return;
            if (rope != null && rope.IsAttached) return;
            Vector2 n = c.GetContact(0).normal;
            float into = -Vector2.Dot(velocityBeforeHit, n);
            if (into < 5.5f) return;   // andar y los saltitos no rebotan
            BeginKnockbackFlight(0.25f);
            rb.linearVelocity = Vector2.Reflect(velocityBeforeHit, n) * 0.78f;
            BoingServerRpc(c.GetContact(0).point);
        }

        [Unity.Netcode.ServerRpc] private void BoingServerRpc(Vector2 at) => BoingClientRpc(at);

        [Unity.Netcode.ClientRpc]
        private void BoingClientRpc(Vector2 at)
        {
            Sfx.PlayPitched(Sfx.Id.Twang, 0.6f, Random.Range(0.8f, 1.3f));
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.5f, "¡BOING!", new Color(0.6f, 1f, 0.7f));
        }
    }
}
