using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  MI EQUIPO: nombre del equipo, nombres de las 4 ratas y su aspecto
    ///  (<see cref="RatLook"/> empaquetado; 0 = al azar en cada partida).
    ///  Se guarda en PlayerPrefs. Es el primer paso del editor de cosméticos:
    ///  más adelante se podrá elegir pieza a pieza (casco, cola...).
    ///
    ///  En partida LOCAL lo usa el primer equipo; ONLINE cada jugador manda el
    ///  suyo al host en la sala de espera (<see cref="LobbySync"/>).
    /// </summary>
    public static class TeamProfile
    {
        public const int Slots = 4;

        public static string TeamName
        {
            get => PlayerPrefs.GetString("team_name", "");
            set => PlayerPrefs.SetString("team_name", Clean(value, 20));
        }

        public static string RatName(int i) => PlayerPrefs.GetString($"team_rat{i}", "");
        public static void SetRatName(int i, string v) => PlayerPrefs.SetString($"team_rat{i}", Clean(v, 16));

        /// <summary>Aspecto fijo de la rata i (0 = al azar).</summary>
        public static ulong Look(int i)
        {
            // 0.24: se guarda como texto (64 bits). Los equipos de antes (int de
            // 32 bits) se siguen leyendo: RatLook.Unpack entiende el formato viejo.
            string s = PlayerPrefs.GetString($"team_look64_{i}", "");
            if (s.Length > 0 && ulong.TryParse(s, out var v)) return v;
            return (uint)PlayerPrefs.GetInt($"team_look{i}", 0);
        }
        public static void SetLook(int i, ulong code)
        {
            PlayerPrefs.SetString($"team_look64_{i}", code.ToString());
            PlayerPrefs.DeleteKey($"team_look{i}");
        }

        /// <summary>0.99: estilo (objetos de personalización) de la rata i.</summary>
        public static RatStyle Style(int i)
        {
            var p = PlayerPrefs.GetString($"team_style_{i}", "").Split(',');
            if (p.Length == 3 && ulong.TryParse(p[0], out var a) && ulong.TryParse(p[1], out var b) && ulong.TryParse(p[2], out var c))
                return RatStyle.Unpack(a, b, c);
            return RatStyle.None;
        }
        public static void SetStyle(int i, RatStyle st)
        {
            var (a, b, c) = st.Pack();
            PlayerPrefs.SetString($"team_style_{i}", $"{a},{b},{c}");
        }

        private static string Clean(string s, int max)
        {
            s = (s ?? "").Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }

        /// <summary>Perfil en memoria (el que llega por red de otro jugador, o el propio).</summary>
        public class Data
        {
            public string team = "";
            public readonly string[] names = new string[Slots];
            public readonly ulong[] looks = new ulong[Slots];
            public readonly (ulong a, ulong b, ulong c)[] styles = new (ulong, ulong, ulong)[Slots];   // 0.99
        }

        public static Data Local()
        {
            var d = new Data { team = TeamName };
            for (int i = 0; i < Slots; i++) { d.names[i] = RatName(i); d.looks[i] = Look(i); d.styles[i] = Style(i).Pack(); }
            return d;
        }
    }
}
