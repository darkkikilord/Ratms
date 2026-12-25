using System.Collections;
using System.Collections.Generic;
using Ratms.UI;
using Ratms.World;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — FANTASMAS E HISTORIA (la parte del anfitrión):
    ///   • reparte banderas y frases de cada equipo;
    ///   • pone los MOTES según lo que pasa (<see cref="Motes"/>);
    ///   • avisa cuando una rata falla del todo (suelta su frase);
    ///   • FANTASMAS: quien se queda sin ratas (online, si aún juegan otros) vuela por el mapa y una vez por
    ///     ronda sopla lo que vaya por el aire o le da un susto a la del turno;
    ///   • VOTACIÓN: entre todas las muertas eligen el tiempo de la ronda siguiente.
    ///  Lo que se ve y se maneja está en <see cref="GhostLife"/>.
    /// </summary>
    public partial class NetworkTurnManager
    {
        public const float BlowRange = 3.4f, ScareRange = 3f;
        public static readonly Weather[] VoteChoices = { Weather.Lluvia, Weather.Nieve, Weather.Calor };

        private readonly Dictionary<ulong, int> storyKills = new(), storyBurn = new(), ghostRound = new();
        private readonly Dictionary<ulong, byte> votes = new();
        private int turnDealt, votedRound; private bool turnShot;
        /// <summary>SOLO PRUEBAS: lo último que ha hecho un fantasma, frases dichas y tiempo votado.</summary>
        public static string TestGhost = ""; public static int TestMisses; public static Weather? TestVoted; public static bool TestGhostAnyMode;

        private void StoryOnSpawn()
        {
            NetworkHealth.OnDamagedClient += StoryDamaged;
            TeamFlag.ClearMatch(); Newspaper.NewMatch();
            if (IsServer) GhostsNet.Value = MatchRules.EffectiveGhosts;
            if (IsServer) NetworkManager.OnClientConnectedCallback += StoryNewClient;
        }
        private void StoryOnDespawn()
        {
            NetworkHealth.OnDamagedClient -= StoryDamaged;
            if (NetworkManager != null) NetworkManager.OnClientConnectedCallback -= StoryNewClient;
        }

        private void StoryOnGameStart()
        {
            storyKills.Clear(); storyBurn.Clear(); ghostRound.Clear(); votes.Clear(); turnDealt = 0; votedRound = 0; turnShot = false;
            StartCoroutine(SendExtras(0.3f));
        }
        private void StoryNewClient(ulong _) { if (gameStarted) { StartCoroutine(SendExtras(3f)); StartCoroutine(ResendHangs(3f)); } }   // quien vuelve también las necesita

        // ============================================================== banderas y frases
        private IEnumerator SendExtras(float wait)
        {
            yield return new WaitForSecondsRealtime(wait);
            if (!IsSpawned) yield break;
            foreach (var t in teams)
            {
                TeamProfile.Data d = MatchRules.Mode == MatchMode.Online ? LobbySync.ProfileOf(t.owner) : t.index == 0 ? TeamProfile.Local() : null;
                var l = d?.lines ?? new[] { "", "", "" };
                ExtrasClientRpc(t.index, d?.flag ?? System.Array.Empty<byte>(), TeamFlag.Clean(l[0]), TeamFlag.Clean(l[1]), TeamFlag.Clean(l[2]));
            }
        }

        [ClientRpc]
        private void ExtrasClientRpc(int team, byte[] flag, string death, string win, string miss)
        {
            TeamFlag.SetTeam(team, flag, new[] { death, win, miss });
            if (!DropOn.Value) FlagPoles.Plant(team);   // si caen en paracaídas, donde aterricen
        }

        // ============================================================== motes
        private void StoryDamaged(NetworkHealth h, int amount, bool lethal)
        {
            if (!IsServer || lethal || h == null) return;
            var m = h.GetComponent<NetworkPlayerMovement>();
            if (h.LastType == DamageType.Fire) { storyBurn.TryGetValue(h.NetworkObjectId, out int n); storyBurn[h.NetworkObjectId] = n += amount; if (n >= 20) Motes.Give(m, Motes.Chamuscada); }
            else if (h.LastType == DamageType.Fall && amount >= 12) Motes.Give(m, Motes.Batacazos);
        }
        /// <summary>(Servidor) Desde las estadísticas: quién ha hecho daño a quién.</summary>
        private void StoryHit(NetworkPlayerMovement shooter, NetworkPlayerMovement victim, int amount)
        {
            if (shooter == victim && amount >= 12) Motes.Give(victim, Motes.Autogol);
            if (shooter != null && shooter.TeamIndex.Value != victim.TeamIndex.Value) turnDealt += amount;
        }
        private void StoryKill(NetworkPlayerMovement shooter, NetworkPlayerMovement victim)
        {
            if (shooter == null || shooter == victim) return;
            turnDealt += 1;
            if (shooter.TeamIndex.Value == victim.TeamIndex.Value) { Motes.Give(shooter, Motes.Traidora); return; }
            storyKills.TryGetValue(shooter.NetworkObjectId, out int n); storyKills[shooter.NetworkObjectId] = ++n;
            if (n >= 2) Motes.Give(shooter, Motes.Carnicera);
        }
        /// <summary>(Servidor) Ha perdido una parte del cuerpo.</summary>
        public static void StoryLimb(NetworkHealth h, int kind, int legsLostBefore) =>
            Motes.Give(h.GetComponent<NetworkPlayerMovement>(), kind == 0 ? legsLostBefore > 0 ? Motes.Tronco : Motes.Coja : kind == 1 ? Motes.Manca : kind == 3 ? Motes.Rabona : Motes.Tuerta);

        /// <summary>(Servidor) Cada fotograma: ¿ha disparado la del turno?</summary>
        private void StoryTick() { var r = CurrentRat; if (r != null && r.FiredThisTurn) turnShot = true; }

        private void StoryTurnEnd()
        {
            var rat = CurrentRat;
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.IsSpawned && m.Health != null && !m.Health.IsDead.Value && m.Health.CurrentHealth.Value <= 12 && m.Health.MaxHealth >= 50) Motes.Give(m, Motes.TresVidas);
            if (rat != null && rat.Health != null && !rat.Health.IsDead.Value && turnShot && turnDealt == 0 && Random.value < 0.6f) MissClientRpc(rat.NetworkObjectId);
            turnDealt = 0; turnShot = false;
            TallyVotes();
        }

        /// <summary>SOLO PRUEBAS: como si la del turno hubiera disparado al aire.</summary>
        public void TestStoryMiss() { turnShot = true; turnDealt = 0; }

        [ClientRpc]
        private void MissClientRpc(ulong id)
        {
            var m = FindRat(id); if (m == null) return;
            string s = GhostLife.LineOf(m, TeamFlag.Miss);
            if (s.Length > 0) { TestMisses++; SpeechBubbles.Say(m.transform, s, 3f); }
        }

        // ============================================================== fantasmas
        /// <summary>¿Ese jugador ya no tiene ratas vivas y la partida sigue sin él?</summary>
        public bool IsGhost(ulong client)
        {
            if (!IsSpawned || GameEnded.Value || !GhostsNet.Value || MatchRules.Mode != MatchMode.Online && !TestGhostAnyMode) return false;
            bool had = false; int first = -1; bool rivals = false;
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || !m.IsSpawned || m.IsTestDummy || m.Health == null) continue;
                bool dead = m.Health.IsDead.Value;
                if (m.OwnerClientId == client && !TestGhostAnyMode) { if (!dead) return false; had = true; }
                if (dead) continue;
                if (first < 0) first = m.TeamIndex.Value; else if (m.TeamIndex.Value != first) rivals = true;
            }
            return (had || TestGhostAnyMode) && rivals;
        }
        /// <summary>¿Le queda faena en esta ronda? (el anfitrión manda; en los demás PC se apunta al verlo)</summary>
        public bool GhostReady(ulong client) => !ghostRound.TryGetValue(client, out int r) || r != RoundNet.Value;
        public readonly NetworkVariable<int> RoundNet = new(0);
        /// <summary>La regla «Fantasmas» del anfitrión (cada PC tiene la suya guardada: aquí manda la de la partida).</summary>
        public readonly NetworkVariable<bool> GhostsNet = new(true);
        /// <summary>Votos de lluvia, nieve y calor (un byte cada uno).</summary>
        public readonly NetworkVariable<uint> VotesNet = new(0);

        [ServerRpc(RequireOwnership = false, Delivery = RpcDelivery.Unreliable)]
        public void GhostMoveServerRpc(Vector2 at, ServerRpcParams p = default) { if (IsGhost(p.Receive.SenderClientId)) GhostMoveClientRpc(p.Receive.SenderClientId, at); }
        [ClientRpc(Delivery = RpcDelivery.Unreliable)]
        private void GhostMoveClientRpc(ulong who, Vector2 at) => GhostLife.Moved(who, at);

        /// <summary>El fantasma actúa: si hay algo volando cerca, lo sopla; si no, asusta a la del turno.</summary>
        [ServerRpc(RequireOwnership = false)]
        public void GhostActServerRpc(Vector2 at, Vector2 dir, ServerRpcParams p = default)
        {
            ulong who = p.Receive.SenderClientId;
            if (!IsGhost(who) || !GhostReady(who)) return;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.right;
            int blown = 0;
            foreach (var rb in FlyingNear(at))
            {
                rb.linearVelocity += dir * 5.5f + Vector2.up * 2.2f; blown++;
            }
            if (blown > 0) { Done(1, ulong.MaxValue); return; }
            var rat = CurrentRat;
            if (rat == null || rat.Health == null || rat.Health.IsDead.Value || Vector2.Distance(rat.Health.BodyCenter, at) > ScareRange) return;   // sin nada cerca no gasta la ronda
            Done(2, rat.NetworkObjectId);
            void Done(byte what, ulong id) { ghostRound[who] = RoundNet.Value; TestGhost = what == 1 ? "sopla " + blown : "susto"; GhostActClientRpc(who, what, at, dir, id, RoundNet.Value); }
        }

        /// <summary>Lo que va por el aire cerca de un sitio (cohetes, granadas… lo que se mueve y no es una rata).</summary>
        public static List<Rigidbody2D> FlyingNear(Vector2 at)
        {
            var list = new List<Rigidbody2D>();
            foreach (var c in Physics2D.OverlapCircleAll(at, BlowRange))
            {
                var rb = c.attachedRigidbody;
                if (rb == null || rb.bodyType != RigidbodyType2D.Dynamic || list.Contains(rb) || rb.linearVelocity.sqrMagnitude < 1f) continue;
                if (rb.GetComponentInParent<NetworkObject>() == null || rb.GetComponentInParent<NetworkPlayerMovement>() != null) continue;
                list.Add(rb);
            }
            return list;
        }

        [ClientRpc]
        private void GhostActClientRpc(ulong who, byte what, Vector2 at, Vector2 dir, ulong rat, int round)
        {
            ghostRound[who] = round;
            GhostLife.Acted(who, what, at, dir);
            var m = what == 2 ? FindRat(rat) : null;
            if (m != null) m.ScaredByGhost(at);
        }

        // ============================================================== votación
        [ServerRpc(RequireOwnership = false)]
        public void VoteServerRpc(byte choice, ServerRpcParams p = default)
        {
            if (choice >= VoteChoices.Length || !IsGhost(p.Receive.SenderClientId)) return;
            votes[p.Receive.SenderClientId] = choice; PublishVotes();
        }
        private void PublishVotes() { uint v = 0; foreach (var c in votes.Values) v += 1u << c * 8; VotesNet.Value = v; }
        public static int VotesFor(uint v, int i) => (int)(v >> i * 8 & 255);

        /// <summary>(Servidor) Al acabar cada turno: si empieza ronda nueva, manda lo más votado (en empate, a suertes).</summary>
        private void TallyVotes()
        {
            int round = Round; if (RoundNet.Value != round) RoundNet.Value = round;
            if (votes.Count == 0 || round == votedRound) { votedRound = votes.Count == 0 ? round : votedRound; return; }
            votedRound = round;
            int best = -1; float top = 0f;
            for (int i = 0; i < VoteChoices.Length; i++) { float n = VotesFor(VotesNet.Value, i); if (n > 0f && (n += Random.value * 0.5f) > top) { top = n; best = i; } }
            votes.Clear(); PublishVotes();
            if (best < 0) return;
            var w = VoteChoices[best]; TestVoted = w;
            var sync = FindFirstObjectByType<BiomeSyncer>(); if (sync != null) sync.ServerSetWeather(w);
            AnnounceServer(Loc.Pack("LAS MUERTAS HAN VOTADO\n{0}", WeatherRules.Describe(w) ?? ""), new Color(0.78f, 0.86f, 1f));
        }
    }

    public partial class NetworkPlayerMovement
    {
        /// <summary>(Todos) Un fantasma le ha hecho ¡BU!: da un bote y se le va la puntería.</summary>
        public void ScaredByGhost(Vector2 from)
        {
            RatVoice.Say(this, RatVoice.Kind.Panic);
            WorldDamagePopup.SpawnImpact((Health != null ? Health.BodyCenter : (Vector2)transform.position) + Vector2.up * 1.1f, "¡QUÉ SUSTO!", new Color(0.8f, 0.9f, 1f));
            if (!IsOwner) return;
            aimAngle.Value = Mathf.Clamp(aimAngle.Value + (Random.value < 0.5f ? -1f : 1f) * Random.Range(10f, 18f), -90f, 90f);
            if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic) rb.linearVelocity += new Vector2(0f, 3.6f);
        }
    }
}
