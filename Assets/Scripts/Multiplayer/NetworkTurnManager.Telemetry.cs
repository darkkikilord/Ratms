using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.82 — ESTADÍSTICAS DE ARMAS PARA EQUILIBRAR EL JUEGO.
    ///
    ///  El SERVIDOR (host) apunta, por arma, qué pasa cada vez que se usa:
    ///  cuántas veces, cuántas de esas hicieron daño a un enemigo, el daño a
    ///  enemigos, el daño a uno mismo o a su equipo y las bajas. Al acabar la
    ///  partida se lo pasa a <see cref="WeaponTelemetry"/>, que lo manda a Unity
    ///  Analytics (solo si el jugador dio permiso).
    ///
    ///  ¿Por qué solo el host? Porque es quien decide el daño y los turnos: así
    ///  cada partida se cuenta UNA vez aunque haya 10 jugadores.
    ///
    ///  ¿Cómo sabe el arma? El dueño de la rata del turno avisa con
    ///  <see cref="NoteWeaponUsedServerRpc"/> al disparar (lo llama
    ///  <c>NetworkPlayerMovement.ReportWeapon</c>). Todo el daño que haya hasta
    ///  el turno siguiente (explosión, caída, agua, fuego...) cuenta para esa
    ///  arma: es lo que ha provocado. Lo que pasa SIN arma en el turno (veneno
    ///  al empezar, derrumbes, rayos...) no se apunta.
    /// </summary>
    public partial class NetworkTurnManager
    {
        /// <summary>Cifras de un arma en esta partida.</summary>
        public class WeaponTally
        {
            public int uses, hits, dmgEnemy, dmgOwn, kills, ownKills;
        }

        private readonly Dictionary<WeaponsMenuUI.WeaponId, WeaponTally> weaponTally = new();
        private WeaponsMenuUI.WeaponId turnWeapon = WeaponsMenuUI.WeaponId.None;
        private int turnTeam = -1;
        private int turnEnemyDamage;
        private bool telemetrySent;

        private WeaponTally TallyOf(WeaponsMenuUI.WeaponId w)
        {
            if (!weaponTally.TryGetValue(w, out var t)) weaponTally[w] = t = new WeaponTally();
            return t;
        }

        /// <summary>(Servidor) Al empezar la partida: todo a cero.</summary>
        private void TelemetryOnGameStart()
        {
            weaponTally.Clear();
            turnWeapon = WeaponsMenuUI.WeaponId.None;
            turnTeam = -1;
            turnEnemyDamage = 0;
            telemetrySent = false;
        }

        /// <summary>(Servidor) Empieza otro turno: se cierra la cuenta del arma del anterior.</summary>
        private void TelemetryOnTurnBegin()
        {
            CloseTurnTally();
            turnWeapon = WeaponsMenuUI.WeaponId.None;
            turnTeam = -1;
        }

        /// <summary>Si el arma del turno hizo daño a algún enemigo, cuenta como "acierto".</summary>
        private void CloseTurnTally()
        {
            if (turnWeapon != WeaponsMenuUI.WeaponId.None && turnEnemyDamage > 0) TallyOf(turnWeapon).hits++;
            turnEnemyDamage = 0;
        }

        /// <summary>
        ///  El dueño de la rata del turno avisa de que acaba de usar un arma.
        ///  Varias veces la misma en un turno (escopeta) = un solo uso.
        /// </summary>
        [ServerRpc(RequireOwnership = false)]
        public void NoteWeaponUsedServerRpc(int weapon, ServerRpcParams rpc = default)
        {
            if (!gameStarted || weapon < 0 || weapon >= WeaponsMenuUI.Count) return;
            if (!IsTurnOf(rpc.Receive.SenderClientId) && !(InTransition.Value && LastTurnRat != null && LastTurnRat.OwnerClientId == rpc.Receive.SenderClientId)) return;
            var rat = CurrentRat != null ? CurrentRat : LastTurnRat;
            if (rat == null || rat.IsTestDummy) return;
            var w = (WeaponsMenuUI.WeaponId)weapon;
            if (w == turnWeapon) return;
            CloseTurnTally();   // cambiar de arma en el mismo turno (raro): cerramos la anterior
            turnWeapon = w;
            turnTeam = rat.TeamIndex.Value;
            TallyOf(w).uses++;
        }

        /// <summary>(Servidor) Una rata ha perdido vida: se lo apuntamos al arma del turno.</summary>
        private void TelemetryOnDamaged(NetworkPlayerMovement victim, int amount)
        {
            if (turnWeapon == WeaponsMenuUI.WeaponId.None || victim == null || amount <= 0) return;
            var t = TallyOf(turnWeapon);
            if (victim.TeamIndex.Value == turnTeam) t.dmgOwn += amount;
            else { t.dmgEnemy += amount; turnEnemyDamage += amount; }
        }

        /// <summary>(Servidor) Una rata ha muerto: baja (o baja propia) del arma del turno.</summary>
        private void TelemetryOnKill(NetworkPlayerMovement victim)
        {
            if (turnWeapon == WeaponsMenuUI.WeaponId.None || victim == null || victim.IsTestDummy) return;
            if (victim.TeamIndex.Value == turnTeam) TallyOf(turnWeapon).ownKills++;
            else TallyOf(turnWeapon).kills++;
        }

        /// <summary>(Servidor) Fin de la partida: se manda el resumen (una vez).</summary>
        private void TelemetrySendServer()
        {
            if (telemetrySent) return;
            telemetrySent = true;
            CloseTurnTally();
            if (MatchRules.Mode == MatchMode.Practice) return;   // la práctica no cuenta

            int ratsTotal = 0;
            foreach (var t in teams) ratsTotal += t.rats.Count;
            int players = NetworkManager != null ? NetworkManager.ConnectedClientsIds.Count : 1;

            WeaponTelemetry.SendMatch(new WeaponTelemetry.MatchInfo
            {
                online = MatchRules.Mode == MatchMode.Online,
                mode = MatchRules.EffectiveGame.ToString(),
                map = Ratms.World.TerrainGenerator.MatchShape.ToString(),
                weather = WeatherFx.Current.ToString(),
                teams = teams.Count,
                players = players,
                rats = ratsTotal,
                health = MatchRules.StartHealth,
                seconds = Mathf.RoundToInt(MatchTime.Value),
            }, weaponTally);
        }
    }
}
