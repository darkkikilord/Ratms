using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>1.0 — ¿En esta partida anochece? Lo decide el servidor; el resto lo dibuja <see cref="SkyLife"/> con el reloj de la partida.</summary>
    public partial class NetworkTurnManager
    {
        private const float DuskChance = 0.4f;
        public readonly NetworkVariable<bool> Dusk = new(false);
        /// <summary>SOLO PRUEBAS: que anochezca sí o no.</summary>
        public static bool? TestDusk;

        private void SkyStartServer()
        {
            var bm = BiomeManager.Instance;
            bool can = bm != null && bm.Current != null && SkyLife.CanDusk(bm.Current.type) && WeatherFx.Current != Weather.Noche;
            Dusk.Value = can && (TestDusk ?? Random.value < DuskChance);
        }
    }
}
