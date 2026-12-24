using System.Collections.Generic;
using Ratms.UI;
using Unity.Netcode;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.13 — ARMAS POCO A POCO (Lucy: «siento que todo te mata […] haciendo que te las vayan
    ///  dando poco a poco en cada turno»). Con 70 armas desde el primer turno las partidas duraban 4 minutos.
    ///
    ///   • Se empieza con las ocho de <see cref="Starters"/>.
    ///   • En cada turno, tu equipo recibe UNA más. El orden se baraja al empezar y es EL MISMO para
    ///     todos los equipos: nadie recibe el gusano mientras al otro le toca el paraguas.
    ///   • Rondas 2 y 3: cosas tranquilas; luego, de todo. Las bestias (<see cref="Beasts"/>), desde la 4.ª.
    ///   • Las cajas siguen cayendo, pero tampoco traen bestias antes de esa ronda.
    ///
    ///  Regla «Armas poco a poco» (<see cref="MatchRules.Gradual"/>). No se aplica en Barra libre, Caos,
    ///  Escasez ni Duelo, que ya reparten las armas a su manera.
    /// </summary>
    public partial class NetworkTurnManager
    {
        public static readonly W[] Starters = { W.Bazooka, W.Grenade, W.Shotgun, W.Bat, W.Prod, W.Rope, W.Shovel, W.SelectRat };

        /// <summary>Tranquilas: pican, estorban o ayudan a moverse.</summary>
        private static readonly W[] Mild =
        {
            W.Mine, W.Pistol, W.MachineGun, W.Bayonet, W.Bow, W.Molotov, W.Cheese, W.WaterGun, W.WaterBalloon, W.Teleport, W.Sandbags, W.Girder, W.SuperJump,
            W.Parachute, W.Blowtorch, W.Drill, W.StinkRat, W.Boomerang, W.Fan, W.Foam, W.Glue, W.Plunger, W.Jetpack, W.Magnet, W.Medkit, W.FirePunch,
        };

        /// <summary>Las que cambian la partida de un golpe.</summary>
        private static readonly HashSet<W> Beasts = new()
        {
            W.AirStrike, W.Napalm, W.HolyCheese, W.MineStrike, W.Meteors, W.Earthquake, W.GrannyRat, W.Stampede, W.Scales, W.Promise, W.Budget, W.Fireworks, W.Hornets,
            W.RatCannon, W.MysteryBox, W.HeliGrenade, W.HeliGun, W.Moab, W.Worm, W.Anvil,
        };
        public static bool IsBeast(W w) => Beasts.Contains(w);
        /// <summary>Ronda (turno de cada equipo) desde la que pueden salir las bestias.</summary>
        public const int BeastRound = 4;

        /// <summary>¿Esta partida reparte las armas poco a poco? (lo pone el servidor)</summary>
        public readonly NetworkVariable<bool> GradualNet = new(false);
        /// <summary>La última que ha recibido el equipo del turno (None = ninguna): el menú le pone «NUEVA».</summary>
        public readonly NetworkVariable<short> GiftNet = new((short)W.None);

        private readonly List<W> giftOrder = new();
        private readonly Dictionary<int, int> teamTurns = new();   // cuántos turnos lleva cada equipo
        /// <summary>SOLO PRUEBAS: el orden de reparto de esta partida.</summary>
        public IReadOnlyList<W> TestGiftOrder => giftOrder;

        /// <summary>Munición con la que se empieza de verdad en esta partida.</summary>
        private int StartAmmo(W w) => GradualNet.Value && System.Array.IndexOf(Starters, w) < 0 ? 0 : MatchRules.DefaultAmmo(w);

        private void GradualStartServer()
        {
            GradualNet.Value = MatchRules.EffectiveGradual;
            GiftNet.Value = (short)W.None;
            teamTurns.Clear();
            giftOrder.Clear();
            if (!GradualNet.Value) return;

            // Tres montones barajados: tranquilas, normales y bestias (sin las que solo salen en cajas)
            var mild = new List<W>(Mild); var mid = new List<W>(); var wild = new List<W>();
            for (int i = 0; i < WeaponCount; i++)
            {
                var w = (W)i;
                if (!Arsenal050.Ready(w) || MatchRules.DefaultAmmo(w) == 0 || System.Array.IndexOf(Starters, w) >= 0 || mild.Contains(w)) continue;
                (IsBeast(w) ? wild : mid).Add(w);
            }
            foreach (var pile in new[] { mild, mid, wild })
                for (int i = pile.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (pile[i], pile[j]) = (pile[j], pile[i]); }
            W? Take(List<W> pile) { if (pile.Count == 0) return null; var w = pile[^1]; pile.RemoveAt(pile.Count - 1); return w; }
            int calm = 0;   // rondas seguidas sin bestia
            for (int round = 2; mild.Count + mid.Count + wild.Count > 0; round++)
            {
                float r = Random.value;
                var w = round <= 3 ? Take(round == 2 || r < 0.5f ? mild : mid) : r < 0.35f || calm >= 2 ? Take(wild) : r < 0.75f ? Take(mid) : Take(mild);
                w ??= Take(mid) ?? Take(mild) ?? Take(wild);
                if (!w.HasValue) continue;
                giftOrder.Add(w.Value);
                calm = IsBeast(w.Value) ? 0 : round > 3 ? calm + 1 : 0;
            }
        }

        /// <summary>(Servidor) Empieza el turno de un equipo: su arma nueva.</summary>
        private void GradualTurnBeginServer()
        {
            int team = CurrentTeam.Value;
            if (team < 0) return;
            teamTurns.TryGetValue(team, out int n);
            teamTurns[team] = n + 1;
            if (!GradualNet.Value) return;
            if (n == 0 || n > giftOrder.Count) { GiftNet.Value = (short)W.None; return; }
            var w = giftOrder[n - 1];
            int have = AmmoOf(team, w), give = MatchRules.DefaultAmmo(w);
            if (give < 0) SetAmmoServer(team, w, -1);
            else if (have >= 0) AddAmmoServer(team, w, Mathf.Max(1, give));
            GiftNet.Value = (short)w;
            AnnounceClientRpc(Loc.Pack(IsBeast(w) ? "¡Arma nueva: {0}!\nDe las gordas" : "Arma nueva: {0}", WeaponsMenuUI.ShortNameEs(w)), IsBeast(w) ? new Color(1f, 0.55f, 0.25f) : new Color(1f, 0.85f, 0.3f));
        }

        /// <summary>Ronda por la que va la partida (la del equipo que más turnos lleva).</summary>
        public int Round { get { int m = 0; foreach (var n in teamTurns.Values) m = Mathf.Max(m, n); return m; } }

        /// <summary>¿Puede caer ya esta arma en una caja?</summary>
        private bool CrateAllowed(W w) => !GradualNet.Value || Round >= BeastRound || !IsBeast(w);
    }
}
