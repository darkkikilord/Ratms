using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — ENTRADA EN PARACAÍDAS. Antes del primer turno cada equipo cruza el mapa en su avioneta y suelta
    ///  a sus ratas donde quiere. El servidor solo dice qué avioneta sale y cuándo; cada dueño mueve las suyas
    ///  (<see cref="NetworkPlayerMovement.Drop"/>), como todo lo demás. Online van todas a la vez; en el mismo
    ///  PC, una detrás de otra, que el teclado es uno. Si algo se tuerce, la rata aparece donde le tocaba.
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
            var order = teams.Where(t => !t.eliminated).Select(t => t.index).ToList();
            bool shared = MatchRules.Mode == MatchMode.Local; float pass = shared && order.Count > 3 ? 7.5f : 10f;   // con muchos equipos en un PC, más ligeras
            for (int i = 0; i < order.Count; i++)
            {
                DropPassClientRpc(order[i], i, NetworkManager.ServerTime.Time + (shared ? 0.3 : 0.3 + i * 0.7), pass, i % 2 == 0);
                if (!shared && i < order.Count - 1) continue;
                float end = Time.time + pass + MaxFall; yield return new WaitForSeconds(1.5f);
                while (Time.time < end && NetworkPlayerMovement.All.Any(m => m != null && m.IsSpawned && !m.IsTestDummy && m.Drop.Value != 0 && (!shared || m.TeamIndex.Value == order[i]))) yield return null;
                yield return new WaitForSeconds(shared ? 0.5f : 0.8f);
            }
            DropOn.Value = false; DropEndClientRpc();
            yield return new WaitForSeconds(0.4f);
            if (!GameEnded.Value) AdvanceTurnServer();
        }

        [ClientRpc]
        private void DropPassClientRpc(int team, int lane, double start, float seconds, bool right) => DropPlane.Launch(team, lane, start, seconds, right);

        [ClientRpc]
        private void DropEndClientRpc()
        {
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.IsSpawned && m.IsOwner) { m.DropGiveUp(); CameraFollow.Instance?.FollowTransform(m.transform, 0.05f); }   // y la cámara, libre para el primer turno
            foreach (var t in NetworkPlayerMovement.All.Where(m => m != null && !m.IsTestDummy && m.TeamIndex.Value >= 0).Select(m => m.TeamIndex.Value).Distinct().ToList()) FlagPoles.Plant(t);
        }
    }
}
