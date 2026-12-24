using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>1.0 — LA HISTORIA de cada rata: de qué hueco de «Mi equipo» viene y el mote que se ha ganado.</summary>
    public partial class NetworkPlayerMovement
    {
        /// <summary>1-4 = esa rata de «Mi equipo» de su dueño; 0 = de relleno.</summary>
        public readonly NetworkVariable<byte> ProfileSlot = new(0);
        public readonly NetworkVariable<byte> MoteNet = new(0);
        /// <summary>(Servidor) Lo que trae la próxima rata que nazca.</summary>
        public static (byte slot, ushort marks, byte mote) SpawnNextStory;

        private void StorySpawn() => MoteNet.OnValueChanged += OnMote;
        private void OnMote(byte was, byte now)
        {
            if (now == 0 || !Veterans.Show || Health == null || Health.IsDead.Value) return;
            WorldDamagePopup.SpawnImpact(Health.BodyCenter + Vector2.up * 1.5f, Ratms.UI.Loc.F("Desde hoy, {0}", FullName), new Color(1f, 0.42f, 0.36f));
        }

        private string fullName; private (Unity.Collections.FixedString32Bytes, byte, bool, bool) fullKey;
        /// <summary>Nombre y mote: «Paqui la Manca».</summary>
        public string FullName
        {
            get
            {
                var key = (RatName.Value, MoteNet.Value, Ratms.UI.Loc.English, Veterans.Show);
                if (fullName != null && key.Equals(fullKey)) return fullName;
                fullKey = key;
                string n = RatName.Value.ToString();
                return fullName = MoteNet.Value > 0 && Veterans.Show ? n + " " + Ratms.UI.Loc.T(Motes.Name(MoteNet.Value)) : n;
            }
        }
    }
}
