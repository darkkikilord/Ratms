using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.21 — MEZCLAS QUE REVIENTAN. El gas arde si le llega fuego (una llama, un bombazo o un rayo) y va
    ///  prendiendo nube a nube; el agua pasa la corriente a toda la que tenga las patas dentro, incluida la que
    ///  ha tenido la idea. Lo decide el servidor.
    /// </summary>
    public partial class NetworkTurnManager
    {
        /// <summary>Pruebas: nubes prendidas y ratas electrocutadas por el agua.</summary>
        public static int GasFires, WaterShocks;
        private const int GasDamage = 14, ShockDamage = 14;
        private float gasSince; private readonly HashSet<NetworkHealth> gasHurt = new();

        /// <summary>(Servidor) Hay fuego en <paramref name="at"/>: si toca gas, arde.</summary>
        public void ServerSpark(Vector2 at, float reach = 0f)
        {
            if (!IsServer || !GasSystem.FindBurnable(at, reach, out var puff)) return;
            GasFires++;
            if (Time.time - gasSince > 1.2f) gasHurt.Clear();   // la misma nube solo hace daño una vez a cada una
            gasSince = Time.time;
            GasBurnClientRpc(puff);
            foreach (var h in new List<NetworkHealth>(LivingRats()))
            {
                float d = Vector2.Distance(h.BodyCenter, puff); if (d > 1.7f || !gasHurt.Add(h)) continue;
                h.ApplyDamageServer(Mathf.CeilToInt(GasDamage * Mathf.Lerp(1f, 0.5f, d / 1.7f)), h.BodyCenter, DamageType.Fire, puff);
                h.ApplyKnockbackClientRpc(((h.BodyCenter - puff).normalized + Vector2.up) * 2.6f, 0.3f);
            }
            FireSystem.ServerIgnite(puff, Vector2.up * 1.5f, 2.6f, 3, 1.2f, 2.4f);   // y sigue por la nube de al lado
        }

        [ClientRpc]
        private void GasBurnClientRpc(Vector2 at)
        {
            int n = GasSystem.Burn(at, 1.1f);
            Fx.GasFire(at, 0.8f + 0.12f * Mathf.Min(6, n));
            Sfx.Play(Sfx.Id.Flame, 0.8f, 0.15f);
            CameraFollow.Instance?.Shake(0.1f, 0.18f);
        }

        /// <summary>(Servidor) Corriente en <paramref name="at"/>: si hay agua cerca, la recorre entera.</summary>
        public void ServerShock(Vector2 at, float near = 0.5f)
        {
            if (!IsServer) return;
            var spots = new List<Vector2>();
            if (WaterPools.Connect(at, near, spots) < 6 || spots.Count == 0) return;
            var hit = new List<NetworkHealth>();
            foreach (var h in LivingRats())
                if (WaterPools.InShocked(h.BodyCenter + Vector2.down * 0.3f) || WaterPools.InShocked(h.BodyCenter)) hit.Add(h);
            var show = new Vector2[Mathf.Min(28, spots.Count)];
            for (int i = 0; i < show.Length; i++) show[i] = spots[Random.Range(0, spots.Count)];
            var rats = new Vector2[hit.Count]; for (int i = 0; i < rats.Length; i++) rats[i] = hit[i].BodyCenter;
            ShockClientRpc(show, rats);
            foreach (var h in hit)
            {
                WaterShocks++;
                h.ApplyDamageServer(ShockDamage, h.BodyCenter, DamageType.Electric, h.BodyCenter + Vector2.down * 0.4f, DamageCause.Picana);
                h.ApplyKnockbackClientRpc(new Vector2(Random.Range(-1.5f, 1.5f), 5f), 0.3f);
            }
        }

        [ClientRpc]
        private void ShockClientRpc(Vector2[] water, Vector2[] rats)
        {
            Fx.WaterShock(water);
            Sfx.Play(Sfx.Id.Crackle, 1f, 0.1f); Sfx.Play(Sfx.Id.Buzz, 0.7f, 0.1f);
            foreach (var r in rats) WorldDamagePopup.SpawnImpact(r + Vector2.up * 0.8f, "¡BZZZZT!", new Color(0.7f, 0.9f, 1f));
            CameraFollow.Instance?.Shake(0.12f, 0.3f);
        }
    }
}
