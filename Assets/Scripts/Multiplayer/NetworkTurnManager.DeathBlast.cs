using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.41 — LA RATA MUERTA REVIENTA CON TNT (como los gusanos de Worms).
    ///
    ///  Cuando una rata muere en tierra (no ahogada en el mar), en todos los
    ///  PCs sale un detonador junto a ella (<see cref="DeathBomb"/>, solo
    ///  dibujo) y, al cabo de <see cref="DeathBomb.Fuse"/> segundos, el
    ///  SERVIDOR hace una explosión pequeña en ese sitio: daño, empujón y
    ///  cráter (<see cref="ServerBlast"/>). Si esa explosión mata a otra rata,
    ///  esa también saca su TNT: ¡reacción en cadena!
    ///
    ///  Mientras quede alguna por explotar:
    ///   • el turno siguiente NO empieza (la transición espera),
    ///   • la victoria se comprueba después del bombazo (puede acabar en
    ///     empate si el TNT se lleva a la última rata del que iba ganando).
    ///
    ///  Regla "TNT al morir" (<see cref="MatchRules.DeathBlast"/>); viaja por
    ///  red en <see cref="DeathBlastNet"/> para que los clientes sepan si
    ///  dibujar el detonador.
    /// </summary>
    public partial class NetworkTurnManager
    {
        /// <summary>¿Las ratas revientan con TNT al morir? (lo pone el servidor al empezar).</summary>
        public readonly NetworkVariable<bool> DeathBlastNet = new(true);

        [Header("TNT al morir (0.41)")]
        [Tooltip("Radio de la explosión de una rata muerta (u).")]
        [SerializeField] private float deathBlastRadius = 2.1f;
        [Tooltip("Daño máximo de esa explosión (en el centro).")]
        [SerializeField] private int deathBlastDamage = 22;
        [Tooltip("Empujón de esa explosión.")]
        [SerializeField] private float deathBlastKnockback = 7f;

        private readonly List<(float at, Vector2 pos)> pendingDeathBlasts = new();

        /// <summary>¿Queda alguna rata muerta por reventar? (el turno espera).</summary>
        public bool DeathBlastsPending => pendingDeathBlasts.Count > 0;

        /// <summary>(Servidor) Una rata acaba de morir en <paramref name="at"/>: revienta dentro de un momento.</summary>
        public void ScheduleDeathBlastServer(Vector2 at)
        {
            if (!IsServer) return;
            pendingDeathBlasts.Add((Time.time + DeathBomb.Fuse, at));
        }

        /// <summary>(Servidor) Lo llama Update: hace las explosiones que ya tocan.</summary>
        private void DeathBlastUpdate()
        {
            if (!IsServer || pendingDeathBlasts.Count == 0) return;
            bool any = false;
            for (int i = pendingDeathBlasts.Count - 1; i >= 0; i--)
            {
                if (Time.time < pendingDeathBlasts[i].at) continue;
                var p = pendingDeathBlasts[i].pos;
                pendingDeathBlasts.RemoveAt(i);
                ServerBlast(p, deathBlastRadius, deathBlastDamage, deathBlastKnockback, cause: DamageCause.Huesos);   // 1.0: te puede clavar un hueso
                any = true;
            }

            // Ya no queda ninguna: ¿se ha acabado la partida con el bombazo?
            if (any && pendingDeathBlasts.Count == 0 && gameStarted && !GameEnded.Value)
            {
                foreach (var t in teams) if (!t.eliminated && !TeamAlive(t)) EliminateTeam(t);
                CheckVictoryServer();
            }
        }
    }
}
