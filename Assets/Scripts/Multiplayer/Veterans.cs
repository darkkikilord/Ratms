using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>1.0 — MOTES GANADOS. Los pone lo que le pasa a la rata, no su dueño.</summary>
    public static class Motes
    {
        public const byte Manca = 1, Coja = 2, Tuerta = 3, Rabona = 4, Autogol = 5, TresVidas = 6, Carnicera = 7, Traidora = 8, Chamuscada = 9, Batacazos = 10, Tronco = 11;
        private static readonly (string name, int rank)[] All =
        {
            ("", 0), ("la Manca", 4), ("la Coja", 4), ("la Tuerta", 4), ("la Rabona", 4), ("Autogol", 3), ("Tres Vidas", 5), ("la Carnicera", 6), ("la Traidora", 6), ("la Chamuscada", 2), ("la Batacazos", 2), ("Sin Patas", 5),
        };
        public static string Name(byte id) => id < All.Length ? All[id].name : "";
        public static int Count => All.Length;

        /// <summary>(Servidor) Se lo gana, si no tiene ya uno mejor.</summary>
        public static void Give(NetworkPlayerMovement rat, byte id)
        {
            if (rat == null || !rat.IsSpawned || !rat.IsServer || rat.IsTestDummy || rat.Health == null || rat.Health.IsDead.Value) return;
            byte now = rat.MoteNet.Value;
            if (now == id || id >= All.Length || now < All.Length && All[id].rank < All[now].rank) return;
            rat.MoteNet.Value = id;
        }
    }

    /// <summary>
    ///  1.0 — VETERANAS: las ratas de «Mi equipo» que acaban vivas guardan cicatrices, medallas y mote para la
    ///  siguiente. La que muere, empieza de cero. Solo es aspecto: no dan ninguna ventaja. Se apaga en Opciones.
    ///  Los 16 bits: 0-2 medallas · 3 tajo en la cara · 4 costurón en la barriga · 5 remiendo · 6 mella en el lomo · 7 chapas.
    /// </summary>
    public static class Veterans
    {
        public const int Scar = 1 << 3, Stitch = 1 << 4, Patch = 1 << 5, Notch = 1 << 6, Tags = 1 << 7;
        public static bool Show { get => PlayerPrefs.GetInt("opt_vets", 1) == 1; set => PlayerPrefs.SetInt("opt_vets", value ? 1 : 0); }

        private static readonly Dictionary<int, string> testStore = new();   // las pruebas no tocan las ratas de nadie
        private static string Get(int slot) => Career.TestMode ? testStore.TryGetValue(slot, out var v) ? v : "" : PlayerPrefs.GetString("vet_" + slot, "");
        private static void Put(int slot, string v) { if (Career.TestMode) testStore[slot] = v; else PlayerPrefs.SetString("vet_" + slot, v); }

        /// <summary>Partidas que lleva viva, marcas y mote de la rata de ese hueco (0-3).</summary>
        public static (int lived, ushort marks, byte mote) Of(int slot)
        {
            var p = Get(slot).Split(',');
            return p.Length == 3 && int.TryParse(p[0], out int n) && ushort.TryParse(p[1], out var m) && byte.TryParse(p[2], out var t) ? (n, m, t) : (0, (ushort)0, (byte)0);
        }
        /// <summary>SOLO PRUEBAS.</summary>
        public static void TestPut(int slot, int lived, int marks, byte mote) => testStore[slot] = $"{lived},{marks},{mote}";
        public static void Forget(int slot) => Put(slot, "");
        public static int Medals(int lived) => lived >= 20 ? 6 : lived >= 14 ? 5 : lived >= 9 ? 4 : lived >= 5 ? 3 : lived >= 3 ? 2 : lived >= 1 ? 1 : 0;

        private static int savedFor = -1;
        /// <summary>(En cada PC, al acabar) Apunta cómo ha salido cada una de las mías.</summary>
        public static void OnMatchEnded()
        {
            var tm = NetworkTurnManager.Instance;
            if (tm == null || MatchRules.Mode == MatchMode.Practice || savedFor == tm.GetInstanceID()) return;
            savedFor = tm.GetInstanceID();
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || !m.IsSpawned || !m.IsOwner || m.IsTestDummy || m.ProfileSlot.Value == 0 || m.Health == null) continue;
                int slot = m.ProfileSlot.Value - 1;
                if (m.Health.IsDead.Value) { Forget(slot); continue; }
                var (lived, marks, _) = Of(slot);
                lived++;
                int inj = m.Health.Injuries.Value, k = marks & ~7;
                if ((inj & 16) != 0) k |= Scar;
                if ((inj & 12) != 0) k |= Stitch;
                if ((inj & 3) != 0) k |= Patch;
                if ((inj & 128) != 0) k |= Notch;
                if (lived >= 8) k |= Tags;
                if (m.Health.CurrentHealth.Value < m.Health.MaxHealth / 3) k |= lived % 2 == 0 ? Stitch : Scar;   // por los pelos también deja marca
                Put(slot, $"{lived},{k | Medals(lived)},{m.MoteNet.Value}");
            }
            if (!Career.TestMode) PlayerPrefs.Save();
        }
    }

    public partial class RatAppearance
    {
        /// <summary>1.0: cicatrices y medallas (van en los 16 bits de arriba de lo cosido).</summary>
        private static void DrawVeteran(Pen l, Anat a, float hx, float hy, float by, int v)
        {
            int X(float x) => R(x * K); int cx = X(a.bx), cy = X(by), rx = X(a.brx), ry = X(a.bry);
            const string Skin = "#e79a92", Thread = "#241c18";
            if ((v & Veterans.Patch) != 0)
            {
                int x = cx - rx / 2 - 3, y = cy - 1;
                l.caja(x, y, 7, 6, "#7d8a5a", 0, 's'); l.caja(x + 1, y + 1, 5, 4, "#95a36c", 0, 's');
                for (int i = 0; i < 7; i += 2) { l.px(x + i, y + 6, Thread, 0, 's'); l.px(x + i, y - 1, Thread, 0, 's'); }
            }
            if ((v & Veterans.Stitch) != 0)
                for (int i = 0; i < 9; i++) { l.px(cx - 3 + i, cy - ry / 2 + i / 3, Skin, 0, 's'); if (i % 2 == 0) { l.px(cx - 3 + i, cy - ry / 2 + i / 3 + 1, Thread, 0, 's'); l.px(cx - 3 + i, cy - ry / 2 + i / 3 - 1, Thread, 0, 's'); } }
            if ((v & Veterans.Notch) != 0)
                for (int i = 0; i < 6; i++) l.px(cx - rx / 2 - i / 2, cy + ry / 2 + 2 - i, Skin, i % 2, 's');
            if ((v & Veterans.Scar) != 0)
            {
                int x = X(hx) + 1, y = X(hy) + X(a.hry) / 2 + 1;
                for (int i = 0; i < 7; i++) l.px(x + i / 2, y - i, Skin, 1, 's');
                l.px(x - 1, y - 2, Skin, 0, 's'); l.px(x + 2, y - 1, Skin, 0, 's'); l.px(x + 1, y - 5, Skin, 0, 's'); l.px(x + 4, y - 4, Skin, 0, 's');
            }
            if ((v & Veterans.Tags) != 0)
            {
                int x = cx + rx / 2, y = cy + ry / 2;
                for (int i = 0; i < 5; i++) l.px(x - 2 + i, y + 2 - (i < 3 ? i : 4 - i), "metal", 1, 's');
                l.caja(x - 1, y - 3, 3, 3, "metal", 1); l.px(x, y - 2, "metal", -1);
            }
            string[] ribbon = { "#d8342b", "#3f7bd0", "#5f9a3a", "#d8342b", "#7a4ab0", "#1a1823" };
            for (int i = 0; i < (v & 7) && i < 6; i++)
            {
                int x = cx + rx / 6 - 1 + i % 3 * 4, y = cy + ry / 4 - i / 3 * 6;
                l.caja(x, y + 1, 3, 2, ribbon[i], 0); l.caja(x, y - 2, 3, 3, "oro", 0); l.px(x, y, "oro", 1); l.px(x + 2, y - 2, "oro", -1);
            }
        }
    }
}
