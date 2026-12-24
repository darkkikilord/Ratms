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
            return ParseStyle(p);
        }
        /// <summary>«a,b,c» (0.99) o «a,b,c,d,e» (1.0, con las piezas del cuerpo).</summary>
        public static RatStyle ParseStyle(string[] p)
        {
            if (p.Length < 3 || !ulong.TryParse(p[0], out var a) || !ulong.TryParse(p[1], out var b) || !ulong.TryParse(p[2], out var c)) return RatStyle.None;
            ulong d = 0, e = 0;
            if (p.Length >= 5 && (!ulong.TryParse(p[3], out d) || !ulong.TryParse(p[4], out e))) { d = 0; e = 0; }
            return RatStyle.Unpack(a, b, c, d, e);
        }
        public static string StyleText(RatStyle st) { var (a, b, c, d, e) = st.Pack(); return $"{a},{b},{c},{d},{e}"; }
        public static void SetStyle(int i, RatStyle st)
        {
            PlayerPrefs.SetString($"team_style_{i}", StyleText(st));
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
            public readonly (ulong a, ulong b, ulong c, ulong d, ulong e)[] styles = new (ulong, ulong, ulong, ulong, ulong)[Slots];   // 0.99
            /// <summary>1.0: marcas y mote de cada una, bandera (null = la de siempre) y frases (morir, ganar, fallar).</summary>
            public readonly (ushort marks, byte mote)[] story = new (ushort, byte)[Slots];
            public byte[] flag;
            public readonly string[] lines = { "", "", "" };
        }

        /// <summary>1.0 (pruebas): si es 0 o más, el equipo local sale con las ratas ya hechas, a partir de esa.</summary>
        public static int TestPresets = -1;
        public static (ulong look, RatStyle style) TestRat(int k)
        {
            var (l, s) = RatPresets.Make(RatPresets.All[k % RatPresets.All.Length], RatLook.Random(new System.Random(500 + k)));
            return (l.Pack(), s);
        }

        public static Data Local()
        {
            var d = new Data { team = TeamName };
            for (int i = 0; i < Slots; i++) { d.names[i] = RatName(i); d.looks[i] = Look(i); d.styles[i] = Style(i).Pack(); if (Veterans.Show) { var v = Veterans.Of(i); d.story[i] = (v.marks, v.mote); } }
            var f = TeamFlag.LoadLocal(); d.flag = f != null ? TeamFlag.Pack(f) : null; for (int i = 0; i < 3; i++) d.lines[i] = TeamFlag.MyLine(i);   // 1.0
            if (TestPresets >= 0)   // solo en las pruebas: el equipo lleva ratas del creador
                for (int i = 0; i < Slots; i++) { var (l, s) = TestRat(TestPresets + i); d.looks[i] = l; d.styles[i] = s.Pack(); }
            return d;
        }
    }
}
