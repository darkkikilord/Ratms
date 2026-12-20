using System;
using System.IO;
using System.Text;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.95 — REPORTAR UN FALLO (Pausa → "Reportar un fallo"). Guarda en
    ///  Documentos\Ratms\Reportes una captura y un informe con todo lo que hace
    ///  falta para entender qué ha pasado (versión, partida, mapa, turno, red y
    ///  las últimas líneas del registro del juego) y abre la carpeta para
    ///  mandárselo a quien lo vaya a arreglar.
    /// </summary>
    public static class BugReport
    {
        public static string LastFolder { get; private set; }

        public static string Save()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Ratms", "Reportes");
            Directory.CreateDirectory(dir);
            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string txt = Path.Combine(dir, $"Fallo_{stamp}.txt");
            var sb = new StringBuilder();
            sb.AppendLine($"Ratms {MenuDressing.Version} · {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
            sb.AppendLine($"Sistema: {SystemInfo.operatingSystem} · {SystemInfo.processorType} · {SystemInfo.graphicsDeviceName} · {SystemInfo.systemMemorySize} MB");
            sb.AppendLine($"Pantalla: {Screen.width}×{Screen.height} · {(1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)):0} FPS");
            sb.AppendLine($"Escena: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} · tipo de partida: {MatchRules.Mode} · modo: {MatchRules.Game}");
            var bm = Ratms.World.BiomeManager.Instance;
            sb.AppendLine($"Ambiente: {(bm != null && bm.Current != null ? bm.Current.biomeName : "?")} · forma: {Ratms.World.TerrainGenerator.MatchShape} · clima: {WeatherFx.Current}");
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm != null && nm.IsListening)
                sb.AppendLine($"Red: {(nm.IsHost ? "anfitrión" : nm.IsServer ? "servidor" : "cliente")} · jugadores: {(nm.IsServer ? nm.ConnectedClientsIds.Count.ToString() : "?")} · id local {nm.LocalClientId} · código {RelayManager.LastJoinedCode}");
            var tm = NetworkTurnManager.Instance;
            if (tm != null)
                sb.AppendLine($"Turno: equipo {tm.CurrentTeam.Value} · rata {tm.CurrentRatId.Value} · {tm.TurnTimeRemaining.Value:0.0} s · partida {tm.MatchTime.Value:0} s · terminada: {tm.GameEnded.Value} · Caos: {tm.ChaosMask.Value}");
            sb.AppendLine($"Huella del mapa: {Ratms.World.DestructibleTerrain.SolidHash()} · correcciones del mapa: {NetworkDestructibleTerrain.Resyncs}");
            sb.AppendLine();
            sb.AppendLine("---- Últimas líneas del registro ----");
            try
            {
                string log = Application.consoleLogPath;
                if (!string.IsNullOrEmpty(log) && File.Exists(log))
                {
                    using var fs = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    using var rd = new StreamReader(fs);
                    var all = rd.ReadToEnd().Split('\n');
                    for (int i = Math.Max(0, all.Length - 400); i < all.Length; i++) sb.AppendLine(all[i].TrimEnd('\r'));
                }
                else sb.AppendLine("(no se encuentra el registro)");
            }
            catch (Exception e) { sb.AppendLine("(no se pudo leer el registro: " + e.Message + ")"); }
            File.WriteAllText(txt, sb.ToString(), new UTF8Encoding(false));
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"Fallo_{stamp}.png"));
            LastFolder = dir;
            GUIUtility.systemCopyBuffer = dir;
            Debug.Log($"[BugReport] Informe guardado en {txt}");
            return txt;
        }

        /// <summary>Abre la carpeta de los informes.</summary>
        public static void OpenFolder()
        {
            if (!string.IsNullOrEmpty(LastFolder)) Application.OpenURL("file:///" + LastFolder.Replace('\\', '/'));
        }
    }
}
