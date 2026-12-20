using Ratms.UI;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.95 — VERSIONES DISTINTAS. Cada PC manda su versión en el saludo de la
    ///  sala (<see cref="LobbySync"/>). Si no coinciden, al que entra se le explica
    ///  qué pasa y se le saca de la sala: con versiones distintas los mapas, las
    ///  armas o las reglas no serían iguales y la partida se rompería a medias.
    /// </summary>
    public class VersionCheck : MonoBehaviour
    {
        private static VersionCheck instance;
        private string mine, theirs;
        private bool hostOlder;

        /// <summary>Muestra el aviso (en el PC que no puede jugar).</summary>
        public static void Show(string hostVersion, bool iAmNewer)
        {
            if (instance == null)
            {
                instance = new GameObject("AvisoVersion").AddComponent<VersionCheck>();
                DontDestroyOnLoad(instance.gameObject);
            }
            instance.mine = MenuDressing.Version;
            instance.theirs = string.IsNullOrEmpty(hostVersion) ? Loc.T("una más antigua") : hostVersion;
            instance.hostOlder = iAmNewer;
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: VersionCheck.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            GUI.depth = -950;
            TrenchGUI.Begin();
            TrenchGUI.Dim(0.75f);
            var r = new Rect((TrenchGUI.VW - 860f) * 0.5f, (TrenchGUI.VH - 420f) * 0.5f, 860f, 420f);
            TrenchGUI.Panel(r);
            TrenchGUI.Title(new Rect(r.x, r.y + 24f, r.width, 50f), "VERSIONES DISTINTAS");
            TrenchGUI.Label(new Rect(r.x + 50f, r.y + 100f, r.width - 100f, 40f), Loc.F("Tú tienes Ratms {0} y el anfitrión tiene {1}.", mine, theirs));
            TrenchGUI.Small(new Rect(r.x + 50f, r.y + 150f, r.width - 100f, 120f), hostOlder
                ? "El anfitrión tiene que actualizar: que abra la app de itch, deje que se baje la versión nueva y vuelva a crear la sala."
                : "Tienes que actualizar: abre la app de itch, deja que se baje la versión nueva y vuelve a entrar con el mismo código.");
            if (TrenchGUI.Button(new Rect(r.center.x - 160f, r.yMax - 100f, 320f, 60f), "Entendido", big: true)) { Destroy(gameObject); instance = null; }
            TrenchGUI.End();
        }

        /// <summary>Compara versiones tipo "v0.95" (true si a es más nueva que b).</summary>
        public static bool Newer(string a, string b)
        {
            float Num(string v) { if (string.IsNullOrEmpty(v)) return 0f; float.TryParse(v.TrimStart('v', 'V'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f); return f; }
            return Num(a) > Num(b);
        }
    }
}
