using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.97 — CASTIGOS. El equipo que pierde su última rata elige un modificador
    ///  del Caos (de 3 al azar) para fastidiar a los que quedan:
    ///   • con 3 equipos o más, para la SIGUIENTE RONDA de esta partida;
    ///   • si con eso se acaba la partida, para la primera ronda de la REVANCHA.
    ///  Fuera del modo Caos la carta dura una ronda y se va; en el Caos entra como
    ///  una carta más (sale la más vieja). Regla de la sala: <see cref="MatchRules.Punish"/>.
    /// </summary>
    public partial class NetworkTurnManager
    {
        /// <summary>Equipo que está eligiendo castigo (-1 = nadie).</summary>
        public readonly NetworkVariable<int> PunishTeam = new(-1);
        /// <summary>Las tres cartas que puede elegir (bytes de ChaosMod, 255 = ninguna).</summary>
        public readonly NetworkVariable<uint> PunishOffer = new(0xFFFFFFu);
        /// <summary>true = el castigo es para la revancha (la partida ya ha acabado).</summary>
        public readonly NetworkVariable<bool> PunishForRematch = new(false);

        private float punishDeadline;
        private ChaosMod? punishCard;
        private int punishTurnsLeft;
        /// <summary>Castigo elegido al acabar la partida: se aplica al empezar la revancha (solo en el host).</summary>
        private static ChaosMod? rematchPunish;
        private static string rematchPunisher;

        /// <summary>¿Hay un castigo por elegir? (la transición espera, con un tope de tiempo)</summary>
        public bool PunishPending => PunishTeam.Value >= 0;

        public static ChaosMod OfferCard(uint offer, int i) => (ChaosMod)((offer >> (i * 8)) & 0xFF);

        /// <summary>(Servidor) Un equipo acaba de quedarse sin ratas.</summary>
        private void PunishOnEliminatedServer(Team t, bool matchOver)
        {
            if (!MatchRules.Punish || teams.Count < 2 || MatchRules.Mode == MatchMode.Practice) return;
            // Las dianas de práctica no eligen nada (nadie las maneja)
            if (t.rats.TrueForAll(r => r == null || r.IsTestDummy)) return;
            // Tres cartas al azar que no estén ya en juego
            var pool = new List<ChaosMod>();
            for (int i = 0; i < Chaos.Count; i++)
            {
                var m = (ChaosMod)i;
                if (!chaosActive.Contains(m)) pool.Add(m);
            }
            if (pool.Count < 3) return;
            uint offer = 0;
            for (int i = 0; i < 3; i++)
            {
                int k = Random.Range(0, pool.Count);
                offer |= (uint)pool[k] << (i * 8);
                pool.RemoveAt(k);
            }
            PunishOffer.Value = offer;
            PunishForRematch.Value = matchOver;
            PunishTeam.Value = t.index;
            punishDeadline = Time.time + 14f;
            AnnounceClientRpc(Ratms.UI.Loc.Pack("¡{0} ELIGE EL CASTIGO!", TeamDisplayName(t.index, translate: false)), new Color(1f, 0.5f, 0.2f));
        }

        /// <summary>Cada fotograma en el servidor: si nadie elige a tiempo, el castigo sale al azar.</summary>
        private void PunishUpdateServer()
        {
            if (!IsServer || !PunishPending || Time.time < punishDeadline) return;
            ChoosePunishServer(OfferCard(PunishOffer.Value, Random.Range(0, 3)));
        }

        [ServerRpc(RequireOwnership = false)]
        public void ChoosePunishServerRpc(byte card, ServerRpcParams p = default)
        {
            if (!PunishPending) return;
            // Solo vale una de las tres cartas ofrecidas, y solo si eres del equipo castigador (o el host)
            bool offered = false;
            for (int i = 0; i < 3; i++) if ((byte)OfferCard(PunishOffer.Value, i) == card) offered = true;
            if (!offered) return;
            ulong who = p.Receive.SenderClientId;
            bool mine = who == NetworkManager.ServerClientId;
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.OwnerClientId == who && m.TeamIndex.Value == PunishTeam.Value) mine = true;
            if (!mine) return;
            ChoosePunishServer((ChaosMod)card);
        }

        private void ChoosePunishServer(ChaosMod card)
        {
            int team = PunishTeam.Value;
            bool rematch = PunishForRematch.Value;
            PunishTeam.Value = -1;
            string who = TeamDisplayName(team, translate: false);
            if (rematch)
            {
                rematchPunish = card;
                rematchPunisher = who;
                AnnounceClientRpc(Ratms.UI.Loc.Pack("CASTIGO PARA LA REVANCHA: {0}", Chaos.NameEs(card).ToUpperInvariant()), new Color(1f, 0.5f, 0.2f));
                return;
            }
            ApplyPunishServer(card, who);
        }

        /// <summary>Mete la carta de castigo: en el Caos sustituye a la más vieja; si no, dura una ronda.</summary>
        private void ApplyPunishServer(ChaosMod card, string who)
        {
            if (CurrentGame == GameMode.Caos)
            {
                if (chaosActive.Count >= Chaos.ActiveAtOnce) { chaosJustLeft = chaosActive[0]; chaosActive.RemoveAt(0); }
                chaosActive.Add(card);
            }
            else
            {
                if (punishCard.HasValue) chaosActive.Remove(punishCard.Value);
                chaosActive.Add(card);
                punishCard = card;
                int alive = 0;
                foreach (var t in teams) if (TeamAlive(t)) alive++;
                punishTurnsLeft = Mathf.Max(1, alive);
            }
            PublishChaos();
            chaosExtraTransition += 2.6f;
            AnnounceClientRpc(Ratms.UI.Loc.Pack("¡CASTIGO DE {0}!", who), new Color(1f, 0.5f, 0.2f));
        }

        /// <summary>Al acabar cada turno: la carta de castigo (fuera del Caos) se va tras una ronda.</summary>
        private void PunishTurnEndServer()
        {
            if (!punishCard.HasValue || CurrentGame == GameMode.Caos) return;
            if (--punishTurnsLeft > 0) return;
            chaosActive.Remove(punishCard.Value);
            punishCard = null;
            PublishChaos();
        }

        /// <summary>Al empezar una partida: si en la anterior se eligió castigo para la revancha, entra ya.</summary>
        private void PunishStartServer()
        {
            punishCard = null;
            PunishTeam.Value = -1;
            if (!rematchPunish.HasValue) return;
            var card = rematchPunish.Value;
            rematchPunish = null;
            ApplyPunishServer(card, rematchPunisher ?? "?");
        }

        /// <summary>Para las pruebas: elimina el castigo pendiente de la revancha.</summary>
        public static void TestClearRematchPunish() => rematchPunish = null;
        public static ChaosMod? TestRematchPunish => rematchPunish;
    }
}
