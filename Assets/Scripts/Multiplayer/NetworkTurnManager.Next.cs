using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.20 — ¿A QUIÉN LE TOCA AHORA? Mientras cambia el turno, el servidor dice qué rata jugará después,
    ///  para que el panel enseñe su cara y su nombre en vez de un «cambiando de turno» vacío. Mira lo mismo que
    ///  <see cref="BeginNextTurnServer"/> pero sin tocar nada, y se repasa cada poco (puede morir esperando).
    /// </summary>
    public partial class NetworkTurnManager
    {
        public readonly NetworkVariable<ulong> NextRatId = new(ulong.MaxValue);
        private float nextLookAt;

        private void NextRatTick()
        {
            if (Time.unscaledTime < nextLookAt) return;
            nextLookAt = Time.unscaledTime + 0.25f;
            var rat = GameEnded.Value || DropOn.Value ? null : PeekNextRat();
            ulong id = rat != null ? rat.NetworkObjectId : ulong.MaxValue;
            if (NextRatId.Value != id) NextRatId.Value = id;
        }

        private NetworkPlayerMovement PeekNextRat()
        {
            for (int k = 1; k <= teams.Count; k++)
            {
                var team = teams[(currentTeamPos + k + teams.Count) % teams.Count];
                if (!TeamAlive(team) || team.awayUntil > 0f) continue;
                if (team.forcedRat != null && IsAlive(team.forcedRat)) return team.forcedRat;
                for (int j = 0; j < team.rats.Count; j++)
                {
                    var rat = team.rats[(team.nextRat + j) % team.rats.Count];
                    if (IsAlive(rat)) return rat;
                }
            }
            return null;
        }

        /// <summary>La rata a la que le va a tocar (null si aún no se sabe).</summary>
        public NetworkPlayerMovement NextRat
        {
            get
            {
                if (!InTransition.Value || NextRatId.Value == ulong.MaxValue) return null;
                foreach (var m in NetworkPlayerMovement.All) if (m != null && m.IsSpawned && m.NetworkObjectId == NextRatId.Value) return m;
                return null;
            }
        }
    }
}
