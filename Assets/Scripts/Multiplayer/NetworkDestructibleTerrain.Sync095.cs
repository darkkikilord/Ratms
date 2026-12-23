using System.Collections.Generic;
using Ratms.World;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.95 — EL MISMO MAPA EN TODOS LOS PCs, SIEMPRE. Al empezar cada turno el
    ///  anfitrión manda la huella de su mapa (<see cref="DestructibleTerrain.SolidHash"/>).
    ///  Si a un PC no le cuadra, pide el mapa entero (comprimido) y lo copia. Antes,
    ///  un mapa distinto se quedaba así toda la partida: ratas flotando, misiles que
    ///  explotaban en el aire o atravesaban paredes.
    /// </summary>
    public partial class NetworkDestructibleTerrain
    {
        private const string MaskMessage = "ratms_mask";
        private const int ChunkBytes = 24 * 1024;
        /// <summary>Veces que este PC ha tenido que corregir su mapa (pruebas e informe de fallos).</summary>
        public static int Resyncs { get; private set; }
        public static int LastResyncPixels { get; private set; }
        private byte[] maskBuffer;
        private int maskReceived;
        private float lastMaskRequest = -100f;

        private void SyncSpawn()
        {
            var cmm = NetworkManager != null ? NetworkManager.CustomMessagingManager : null;
            if (cmm != null && !IsServer) cmm.RegisterNamedMessageHandler(MaskMessage, OnMaskChunk);
        }

        private void SyncDespawn()
        {
            var cmm = NetworkManager != null ? NetworkManager.CustomMessagingManager : null;
            if (cmm != null && !IsServer) cmm.UnregisterNamedMessageHandler(MaskMessage);
        }

        /// <summary>(Servidor) Lo llama el TurnManager al empezar cada turno.</summary>
        public void BroadcastHashServer()
        {
            if (!IsServer || NetworkManager.ConnectedClientsIds.Count < 2) return;
            HashClientRpc(DestructibleTerrain.SolidHash());
        }

        [ClientRpc]
        private void HashClientRpc(int hostHash)
        {
            if (IsServer || !LiveOk) return;
            int mine = DestructibleTerrain.SolidHash();
            if (mine == hostHash) return;
            if (Time.unscaledTime - lastMaskRequest < 5f) return;   // ya está pedido
            lastMaskRequest = Time.unscaledTime;
            Debug.LogWarning($"[NetworkDestructibleTerrain] Mi mapa no es el del anfitrión (huella {mine} ≠ {hostHash}): pido el suyo.");
            RequestMaskServerRpc();
        }

        [ServerRpc(RequireOwnership = false)]
        private void RequestMaskServerRpc(ServerRpcParams rpc = default)
        {
            var mask = DestructibleTerrain.SolidMaskRle();
            if (mask == null) return;
            ulong to = rpc.Receive.SenderClientId;
            int chunks = (mask.Length + ChunkBytes - 1) / ChunkBytes;
            for (int c = 0; c < chunks; c++)
            {
                int off = c * ChunkBytes, n = Mathf.Min(ChunkBytes, mask.Length - off);
                using var w = new FastBufferWriter(n + 16, Allocator.Temp);
                w.WriteValueSafe(mask.Length);
                w.WriteValueSafe(off);
                w.WriteValueSafe(n);
                w.WriteBytesSafe(mask, n, off);
                NetworkManager.CustomMessagingManager.SendNamedMessage(MaskMessage, to, w, NetworkDelivery.ReliableFragmentedSequenced);
            }
            Debug.Log($"[NetworkDestructibleTerrain] Mapa de referencia enviado al cliente {to}: {mask.Length / 1024} KB en {chunks} trozos");
        }

        private void OnMaskChunk(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out int total);
            r.ReadValueSafe(out int off);
            r.ReadValueSafe(out int n);
            if (maskBuffer == null || maskBuffer.Length != total) { maskBuffer = new byte[total]; maskReceived = 0; }
            var tmp = new byte[n];
            r.ReadBytesSafe(ref tmp, n);
            System.Buffer.BlockCopy(tmp, 0, maskBuffer, off, n);
            maskReceived += n;
            if (maskReceived < total) return;
            int fixedPx = DestructibleTerrain.ApplySolidMaskRle(maskBuffer);
            maskBuffer = null;
            Resyncs++;
            LastResyncPixels = fixedPx;
            NetworkTurnManager.AskForPools();   // 0.99.3: con el mapa mal, el agua se había ido a otro sitio
            Debug.LogWarning($"[NetworkDestructibleTerrain] Mapa corregido con el del anfitrión: {fixedPx} píxeles cambiados.");
        }

        /// <summary>SOLO PRUEBAS: estropea a propósito el mapa de ESTE PC (un agujero que nadie más tiene).</summary>
        public static void TestBreakLocalMap(Vector2 at, float r) => DestructibleTerrain.CarveAllAt(at, r);
    }
}
