using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.3 — LO QUE HACE EL AGUA QUIETA (<see cref="WaterPools"/>), decidido por
    ///  el anfitrión:
    ///   · LLUVIA: mientras llueve, cada medio segundo caen gotas que se quedan en
    ///     los hoyos. Con lluvia larga (o tormenta, que echa más del doble) los
    ///     cráteres se llenan y el mapa se va inundando; además el mar sube un poco
    ///     cada turno, con tope.
    ///   · AHOGO: una rata con la cabeza bajo el agua aguanta <see cref="Breath"/> s y
    ///     luego va perdiendo vida, con un máximo por turno: una que esté esperando
    ///     su turno en un hoyo inundado tiene tiempo de que la saquen.
    ///   · CALOR: los charcos se secan.
    ///   · Al empezar cada turno manda su agua a los demás. Además, cada PC la PIDE
    ///     cuando su mapa se rehace (al entrar o reconectar) o se corrige.
    /// </summary>
    public partial class NetworkTurnManager
    {
        public const float Breath = 3f;
        private const int DrownBite = 4, DrownPerTurn = 24;
        private const float RainRiseMax = 1.8f;
        private float nextRain, nextDrown, rainRisen, rainCarry;
        private bool poolSent;
        private readonly Dictionary<NetworkHealth, float> underSince = new();
        private readonly Dictionary<NetworkHealth, int> drownedThisTurn = new();

        /// <summary>¿Está lloviendo AGUA (o cerveza)? En el hemiciclo llueven billetes: no mojan.</summary>
        public static bool RainFills
        {
            get
            {
                var w = WeatherFx.Current;
                if (w != Weather.Lluvia && w != Weather.Tormenta) return false;
                var bm = BiomeManager.Instance;
                return bm == null || bm.Current == null || bm.Current.type != BiomeType.Hemicycle;
            }
        }

        private void PoolsServerUpdate()
        {
            if (!gameStarted || GameEnded.Value) return;
            if (Time.time >= nextRain)
            {
                nextRain = Time.time + 0.5f;
                if (RainFills)
                {
                    WaterPools.Ensure();
                    // Gotas por segundo y por cada 256 columnas de mapa (32 u)
                    float perSecond = (WeatherFx.Current == Weather.Tormenta ? 20f : 9f) * Mathf.Max(1f, WaterPools.Columns / 256f);
                    rainCarry += perSecond * 0.5f;
                    int n = Mathf.FloorToInt(rainCarry);
                    rainCarry -= n;
                    if (n > 0) RainPoolClientRpc(Random.Range(1, int.MaxValue), n);
                }
                else if (WeatherFx.Current == Weather.Calor && WaterPools.Count > 0) DryPoolClientRpc(Random.Range(1, int.MaxValue), 24);
            }
            if (Time.time >= nextDrown) { nextDrown = Time.time + 0.5f; DrownTick(); }
        }

        private void DrownTick()
        {
            if (WaterPools.Count == 0 || DropOn.Value) { underSince.Clear(); return; }
            foreach (var h in new List<NetworkHealth>(LivingRats()))
            {
                Vector2 b = h.BodyCenter;
                bool body = WaterPools.IsWater(b), head = WaterPools.IsWater(b + Vector2.up * 0.22f);
                if (body) { var mv = h.GetComponent<NetworkPlayerMovement>(); if (mv != null) mv.MarkWetServer(1f); FireSystem.Douse(b, 0.5f); }
                if (!head) { underSince.Remove(h); continue; }
                if (!underSince.TryGetValue(h, out float since)) { underSince[h] = Time.time; continue; }
                if (Time.time - since < Breath) { if (Random.value < 0.6f) PoolFxClientRpc(0, b + Vector2.up * 0.25f); continue; }
                drownedThisTurn.TryGetValue(h, out int had);
                if (had >= DrownPerTurn) continue;
                drownedThisTurn[h] = had + DrownBite;
                PoolFxClientRpc(1, b + Vector2.up * 0.25f);
                h.ApplyDamageServer(DrownBite, b + Vector2.up * 0.3f, DamageType.Drown, b + Vector2.up);
            }
        }

        /// <summary>(Servidor) Fin de turno: con lluvia, el mar sube un poquito.</summary>
        private void PoolsTurnEnd()
        {
            drownedThisTurn.Clear(); lavaThisTurn.Clear();
            if (!RainFills || rainRisen >= RainRiseMax) return;
            if (TerrainGenerator.MatchShape == MapShape.Barco || TerrainGenerator.MatchShape == MapShape.Alcantarilla) return;   // esos ya se inundan solos
            float up = WeatherFx.Current == Weather.Tormenta ? 0.16f : 0.08f;
            rainRisen += up;
            WaterRise.Value += up;
        }

        /// <summary>(Servidor) Principio de turno: todos con la misma agua.</summary>
        private void PoolsTurnBegin()
        {
            // Aunque la del anfitrión no haya cambiado: la de otro PC sí puede haberlo hecho
            if (NetworkManager.ConnectedClientsIds.Count < 2) return;
            if (LavaPools.Count > 0 || lavaSent) { lavaSent = LavaPools.Count > 0; LavaCopyClientRpc(LavaPools.Snapshot()); }   // 0.99.7
            if (WaterPools.Count == 0 && !poolSent) return;
            poolSent = WaterPools.Count > 0;
            PoolCopyClientRpc(WaterPools.Snapshot());
        }

        /// <summary>(Cliente) Mi mapa se acaba de rehacer o corregir: mi agua ya no vale, pido la buena.</summary>
        public static void AskForPools() => poolsWanted = true;
        private static bool poolsWanted;

        private void PoolsClientUpdate()
        {
            if (!poolsWanted || !IsSpawned) return;
            poolsWanted = false;
            if (!IsServer) RequestPoolServerRpc();
        }

        [ServerRpc(RequireOwnership = false)]
        private void RequestPoolServerRpc(ServerRpcParams rpc = default)
        {
            var to = new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new[] { rpc.Receive.SenderClientId } } };
            PoolCopyClientRpc(WaterPools.Snapshot(), to);
            LavaCopyClientRpc(LavaPools.Snapshot(), to);
            SendLimbsServer(to);   // 1.0: y las partes sueltas
        }

        private bool lavaSent;
        /// <summary>Casillas de lava corregidas en la última copia (pruebas).</summary>
        public static int LastLavaFix { get; private set; }
        [ClientRpc] private void LavaCopyClientRpc(byte[] cells, ClientRpcParams to = default) { if (!IsServer) LastLavaFix = LavaPools.Apply(cells); }

        [ClientRpc] private void RainPoolClientRpc(int seed, int drops) => WaterPools.Rain(seed, drops);
        [ClientRpc] private void DryPoolClientRpc(int seed, int tries) => WaterPools.Evaporate(seed, tries);

        /// <summary>Casillas que ha habido que corregir en la última copia (pruebas).</summary>
        public static int LastPoolFix { get; private set; }

        [ClientRpc]
        private void PoolCopyClientRpc(byte[] cells, ClientRpcParams to = default)
        {
            if (IsServer) return;
            LastPoolFix = WaterPools.Apply(cells);
        }

        /// <summary>(Pruebas, servidor) Un chaparrón de golpe.</summary>
        public void TestRainServer(int drops) => RainPoolClientRpc(Random.Range(1, int.MaxValue), drops);

        /// <summary>0 = burbujas · 1 = se ahoga (las voces las pone el daño)</summary>
        [ClientRpc]
        private void PoolFxClientRpc(byte kind, Vector2 at)
        {
            Fx.Bubbles(at, kind == 0 ? 2 : 6);
            if (kind != 1) return;
            Sfx.Play(Sfx.Id.Plip, 0.6f, 0.3f);
        }
    }
}
