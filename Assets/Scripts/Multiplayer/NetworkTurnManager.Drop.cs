using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — ENTRADA EN PARACAÍDAS. Antes del primer turno un carguero cruza el mapa con todas las ratas
    ///  dentro y cada jugador suelta a las suyas donde quiere. El servidor solo dice cuándo sale; cada dueño mueve las suyas
    ///  (<see cref="NetworkPlayerMovement.Drop"/>), como todo lo demás. Primero caen a plomo (se
    ///  va lejos y deprisa) y luego abren la lona, a mano o solas cerca del suelo. Si algo se tuerce, la rata aparece donde le tocaba.
    /// </summary>
    public partial class NetworkTurnManager
    {
        public readonly NetworkVariable<bool> DropOn = new(false);
        private const float MaxFall = 19f;

        /// <summary>(Servidor) true = hay entrada; el primer turno empieza cuando estén todas en el suelo.</summary>
        private bool DropOnGameStart()
        {
            if (!MatchRules.EffectiveParachute || DestructibleTerrain.First == null) return false;
            DropOn.Value = true; StartCoroutine(DropRoutine()); return true;
        }

        private IEnumerator DropRoutine()
        {
            yield return new WaitForSeconds(0.8f);
            // 0.99.20: un avión para todos. Cuantas más ratas tenga que soltar una misma persona, más despacio cruza
            int most = 1; foreach (var g in NetworkPlayerMovement.All.Where(m => m != null && m.IsSpawned && !m.IsTestDummy).GroupBy(m => m.OwnerClientId)) most = Mathf.Max(most, g.Count());
            float pass = Mathf.Min(20f, 11f + most * 0.7f);
            DropPassClientRpc(NetworkManager.ServerTime.Time + 0.4, pass, Random.value < 0.5f);
            float end = Time.time + pass + MaxFall; yield return new WaitForSeconds(1.8f);
            while (Time.time < end && NetworkPlayerMovement.All.Any(m => m != null && m.IsSpawned && !m.IsTestDummy && m.Drop.Value != 0)) yield return null;
            yield return new WaitForSeconds(0.7f);
            DropOn.Value = false; DropEndClientRpc();
            yield return new WaitForSeconds(0.4f);
            if (!GameEnded.Value) AdvanceTurnServer();
        }

        [ClientRpc]
        private void DropPassClientRpc(double start, float seconds, bool right) => DropPlane.Launch(start, seconds, right);

        [ClientRpc]
        private void DropEndClientRpc()
        {
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.IsSpawned && m.IsOwner) { m.DropGiveUp(); CameraFollow.Instance?.FollowTransform(m.transform, 0.05f); }   // y la cámara, libre para el primer turno
            foreach (var t in NetworkPlayerMovement.All.Where(m => m != null && !m.IsTestDummy && m.TeamIndex.Value >= 0).Select(m => m.TeamIndex.Value).Distinct().ToList()) FlagPoles.Plant(t);
        }
    }
}
