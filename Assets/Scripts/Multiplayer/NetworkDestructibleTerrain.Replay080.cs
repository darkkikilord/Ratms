using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.80 — HISTORIAL DEL TERRENO para quien entra o RECONECTA a mitad de
    ///  partida. Antes, al reconectar, el cliente generaba el mapa desde la
    ///  semilla y se quedaba sin los agujeros de la partida (veía otro mapa).
    ///
    ///  El servidor apunta EN ORDEN cada cambio del terreno que manda (agujero,
    ///  pala, sacos, espuma, derrumbe de cueva, trozo que se desploma...).
    ///  Un cliente recién generado ignora los cambios en directo, pide el
    ///  historial y lo repite entero: como todo es determinista (también el
    ///  escombro de 0.80), le queda exactamente el mismo mapa. Lo que pase
    ///  después ya le llega en directo (va por el mismo objeto de red, en orden).
    /// </summary>
    public partial class NetworkDestructibleTerrain
    {
        public struct TerrainOp : INetworkSerializable
        {
            public byte k;          // 1 agujero · 2 pala · 3 sacos · 4 espuma · 5 derrumbe de cueva · 8 tierra que se derrumba (0.99.6) · 9 lava que se hace roca (0.99.7)
            public Vector2 a, b, c;
            public float r;
            public int i0, i1, i2;

            public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
            {
                s.SerializeValue(ref k);
                s.SerializeValue(ref a); s.SerializeValue(ref b); s.SerializeValue(ref c);
                s.SerializeValue(ref r);
                s.SerializeValue(ref i0); s.SerializeValue(ref i1); s.SerializeValue(ref i2);
            }
        }

        private readonly List<TerrainOp> history = new();
        /// <summary>¿Este PC ya tiene el terreno al día? (el servidor siempre)</summary>
        private bool terrainReady;
        private int readyForRegen = -1;
        private Coroutine handshake;

        /// <summary>Para las pruebas: cambios apuntados y repetidos.</summary>
        public int HistoryCount => history.Count;
        public static int LastReplayed;

        private bool LiveOk => IsServer || terrainReady;

        private void Record(TerrainOp op) { if (IsServer) history.Add(op); }

        private void StartReplayHandshake()
        {
            if (IsServer) { terrainReady = true; return; }
            terrainReady = false;
            if (handshake != null) StopCoroutine(handshake);
            handshake = StartCoroutine(Handshake());
        }

        private IEnumerator Handshake()
        {
            while (true)
            {
                // Espera a que el mapa esté generado y quieto (el ancho o la forma
                // pueden llegar un poco después y regenerarlo con la misma semilla).
                while (!generatedForCurrentSeed || Time.time - DestructibleTerrain.LastRegenTime < 0.6f) yield return null;
                terrainReady = false;
                readyForRegen = DestructibleTerrain.RegenCount;
                RequestHistoryServerRpc();
                // Si se regenera otra vez (raro), se pide de nuevo
                while (DestructibleTerrain.RegenCount == readyForRegen) yield return null;
                terrainReady = false;
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void RequestHistoryServerRpc(ServerRpcParams rpc = default)
        {
            var target = new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new[] { rpc.Receive.SenderClientId } } };
            const int Batch = 24;
            int n = history.Count;
            if (n == 0) { HistoryClientRpc(new TerrainOp[0], true, target); return; }
            for (int i = 0; i < n; i += Batch)
            {
                int m = Mathf.Min(Batch, n - i);
                var arr = new TerrainOp[m];
                history.CopyTo(i, arr, 0, m);
                HistoryClientRpc(arr, i + m >= n, target);
            }
            Debug.Log($"[NetworkDestructibleTerrain] Historial del terreno enviado al cliente {rpc.Receive.SenderClientId}: {n} cambios");
        }

        private int replayedSoFar;

        [ClientRpc]
        private void HistoryClientRpc(TerrainOp[] ops, bool last, ClientRpcParams p = default)
        {
            if (IsServer) return;
            var t = FindFirstObjectByType<DestructibleTerrain>();
            foreach (var op in ops) Apply(op, t);
            replayedSoFar += ops.Length;
            if (!last) return;
            if (t != null) t.FlushPending();
            LastReplayed = replayedSoFar;
            Debug.Log($"[NetworkDestructibleTerrain] Terreno al día: {replayedSoFar} cambios repetidos");
            replayedSoFar = 0;
            terrainReady = true;
            NetworkTurnManager.AskForPools();   // 0.99.3: y ahora, el agua que haya
        }

        private void Apply(TerrainOp op, DestructibleTerrain t)
        {
            switch (op.k)
            {
                case 1: DestructibleTerrain.CarveAllAt(op.a, op.r); break;
                case 2: DestructibleTerrain.DigAllAt(op.a, op.r); break;
                case 3: DestructibleTerrain.FillSandbagsAll(op.a, op.b.x, op.b.y); break;
                case 4: DestructibleTerrain.FillFoamAll(op.a, op.r); break;
                case 5: DestructibleTerrain.FillRubbleAll(op.a, op.r, op.b, op.c); break;
                case 8: if (t != null) t.Collapse(op.a, op.r, instant: true); break;   // 0.99.6
                case 9: Quenched(t, op.i0, op.i1, op.i2, false); break;
                case 10: DestructibleTerrain.FillMoundAll(op.a, op.b.x, op.b.y); break;   // 0.99.24
            }
        }

        // ---- Lo que se apunta (lo llaman los Server... de siempre) ----
        private void RecordCarve(Vector2 at, float r) => Record(new TerrainOp { k = 1, a = at, r = r });
        private void RecordDig(Vector2 at, float r) => Record(new TerrainOp { k = 2, a = at, r = r });
        private void RecordSandbags(Vector2 at, float w, float h) => Record(new TerrainOp { k = 3, a = at, b = new Vector2(w, h) });
        private void RecordFoam(Vector2 at, float r) => Record(new TerrainOp { k = 4, a = at, r = r });
        private void RecordCaveIn(Vector2 at, float r, Vector2 k0, Vector2 k1) => Record(new TerrainOp { k = 5, a = at, r = r, b = k0, c = k1 });
        private void RecordSlump(Vector2 at, float r) => Record(new TerrainOp { k = 8, a = at, r = r });

        /// <summary>0.99.7 (Servidor) Agua y lava se tocan: hasta tres casillas de lava pasan a ser roca (-1 = ninguna).</summary>
        public void ServerQuench(int a, int b, int c)
        {
            if (!IsServer) return;
            Record(new TerrainOp { k = 9, i0 = a, i1 = b, i2 = c });
            QuenchClientRpc(a, b, c);
        }
        [ClientRpc] private void QuenchClientRpc(int a, int b, int c) { if (LiveOk) Quenched(DestructibleTerrain.First, a, b, c, true); }

        private static void Quenched(DestructibleTerrain t, int a, int b, int c, bool live)
        {
            if (t == null) return;
            t.FillLavaRock(a); t.FillLavaRock(b); t.FillLavaRock(c);
            LavaPools.Turned(a, live); LavaPools.Turned(b, false); LavaPools.Turned(c, false);
        }

        /// <summary>0.99.24 (Servidor) Un montoncito de tierra suelta (lo que saca la pala).</summary>
        public void ServerMound(Vector2 foot, float w, float h)
        {
            if (!IsServer) return;
            Record(new TerrainOp { k = 10, a = foot, b = new Vector2(w, h) }); MoundClientRpc(foot, w, h);
        }
        [ClientRpc] private void MoundClientRpc(Vector2 foot, float w, float h) { if (!LiveOk) return; DestructibleTerrain.FillMoundAll(foot, w, h); Fx.Dust(foot + Vector2.up * h * 0.5f, Vector2.up, 8); }

        /// <summary>(Servidor) Mapa nuevo: el historial empieza de cero.</summary>
        private void ClearHistory() => history.Clear();
    }
}
