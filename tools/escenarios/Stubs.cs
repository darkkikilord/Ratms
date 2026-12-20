// Imitaciones mínimas para compilar los escenarios FUERA de Unity (solo los usa tools\ver-escenarios.ps1).
namespace UnityEngine
{
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
}
namespace Ratms.World { public enum BiomeType { Meadow = 0, Sewer = 1, Kitchen = 2, Dump = 3, Arctic = 4, Desert = 5, Graveyard = 6, Factory = 7, Hemicycle = 8, Bar = 9, Fair = 10 } }
