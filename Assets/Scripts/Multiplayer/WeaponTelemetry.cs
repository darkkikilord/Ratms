using System.Collections.Generic;
using System.Threading.Tasks;
using Ratms.UI;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.82 — ENVÍO DE ESTADÍSTICAS DE ARMAS A UNITY ANALYTICS.
    ///
    ///  Cómo funciona, de principio a fin:
    ///   1. Durante la partida el HOST apunta qué pasa con cada arma
    ///      (<c>NetworkTurnManager.Telemetry.cs</c>).
    ///   2. Al acabar llama a <see cref="SendMatch"/>, que manda a Unity:
    ///        · 1 evento <c>ratms_partida</c> (versión, modo, mapa, clima, equipos...)
    ///        · 1 evento <c>ratms_arma</c> por cada arma usada (usos, aciertos,
    ///          daño a enemigos, daño propio, bajas y bajas propias).
    ///   3. Unity los guarda y se ven en cloud.unity.com → Analytics. Si no hay
    ///      internet, el paquete los guarda en disco y los manda más tarde.
    ///
    ///  Nada personal: ni nombres, ni chat, ni IP. Unity solo ve un número de
    ///  instalación anónimo. Y SOLO si el jugador ha dicho que sí
    ///  (<see cref="Consent"/>, PlayerPrefs <c>opt_stats</c>): lo pregunta
    ///  <see cref="TelemetryConsent"/> la primera vez y se cambia en Opciones.
    ///
    ///  ⚠ Los dos eventos hay que darlos de ALTA en el panel de Unity (Event
    ///  Manager) con estos mismos nombres de campo; si no, Unity los marca como
    ///  inválidos y no los guarda.
    ///
    ///  En las pruebas automáticas (<c>-ratmsAutoTest</c>) NUNCA se envía nada:
    ///  solo se escribe en el registro, para comprobar que las cuentas salen.
    /// </summary>
    public static class WeaponTelemetry
    {
        /// <summary>Datos generales de la partida.</summary>
        public struct MatchInfo
        {
            public bool online;
            public string mode, map, weather;
            public int teams, players, rats, health, seconds;
        }

        private const string PrefKey = "opt_stats";

        /// <summary>-1 = aún no se ha preguntado · 0 = no · 1 = sí.</summary>
        public static int Consent
        {
            get => PlayerPrefs.GetInt(PrefKey, -1);
            set
            {
                int before = Consent;
                PlayerPrefs.SetInt(PrefKey, value);
                PlayerPrefs.Save();
                if (value == 1 && before != 1) _ = StartAsync();
                else if (value != 1 && collecting) StopCollecting();
            }
        }

        public static bool InTest => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ratmsAutoTest") >= 0;

        private static bool collecting;
        private static Task starting;

        /// <summary>Al abrir el juego: si ya dio permiso, arrancamos (manda lo que quedase pendiente).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!InTest && Consent == 1) _ = StartAsync();
            TelemetryConsent.Ensure();
        }

        /// <summary>Inicia los servicios de Unity (si no lo estaban) y la recogida de datos.</summary>
        private static Task StartAsync()
        {
            if (InTest) return Task.CompletedTask;
            if (collecting) return Task.CompletedTask;
            return starting ??= StartInner();
        }

        private static async Task StartInner()
        {
            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                    await UnityServices.InitializeAsync();
                else
                    while (UnityServices.State == ServicesInitializationState.Initializing) await Task.Yield();
                if (Consent != 1) return;   // dijo que no mientras arrancaba
                AnalyticsService.Instance.StartDataCollection();
                collecting = true;
                Debug.Log("[Estadísticas] Recogida de datos anónimos activada.");
            }
            catch (System.Exception e)
            {
                // Sin internet o servicio caído: no pasa nada, el juego sigue.
                Debug.Log($"[Estadísticas] No se pudo arrancar Analytics: {e.Message}");
            }
            finally { starting = null; }
        }

        private static void StopCollecting()
        {
            try { AnalyticsService.Instance.StopDataCollection(); }
            catch (System.Exception e) { Debug.Log($"[Estadísticas] {e.Message}"); }
            collecting = false;
            Debug.Log("[Estadísticas] Recogida de datos desactivada.");
        }

        /// <summary>(Host) Fin de partida: manda el resumen (o solo lo escribe en el registro en pruebas).</summary>
        public static void SendMatch(MatchInfo m, Dictionary<WeaponsMenuUI.WeaponId, NetworkTurnManager.WeaponTally> weapons)
        {
            string version = Ratms.UI.MenuDressing.Version;
            var sb = new System.Text.StringBuilder();
            sb.Append($"[Estadísticas] Partida {(m.online ? "online" : "local")} {m.mode}/{m.map}/{m.weather}, {m.teams} equipos, {m.seconds} s:");
            foreach (var kv in weapons)
            {
                var t = kv.Value;
                sb.Append($"\n   {kv.Key}: usos {t.uses}, aciertos {t.hits}, daño {t.dmgEnemy} (propio {t.dmgOwn}), bajas {t.kills} (propias {t.ownKills})");
            }
            Debug.Log(sb.ToString());

            if (InTest || Consent != 1) return;
            _ = SendAsync(version, m, new Dictionary<WeaponsMenuUI.WeaponId, NetworkTurnManager.WeaponTally>(weapons));
        }

        private static async Task SendAsync(string version, MatchInfo m, Dictionary<WeaponsMenuUI.WeaponId, NetworkTurnManager.WeaponTally> weapons)
        {
            await StartAsync();
            if (!collecting) return;
            try
            {
                AnalyticsService.Instance.RecordEvent(new CustomEvent("ratms_partida")
                {
                    { "version", version },
                    { "online", m.online },
                    { "modo", m.mode },
                    { "mapa", m.map },
                    { "clima", m.weather },
                    { "equipos", m.teams },
                    { "jugadores", m.players },
                    { "ratas", m.rats },
                    { "vida", m.health },
                    { "duracion", m.seconds },
                });
                foreach (var kv in weapons)
                {
                    var t = kv.Value;
                    if (t.uses <= 0) continue;
                    AnalyticsService.Instance.RecordEvent(new CustomEvent("ratms_arma")
                    {
                        { "version", version },
                        { "online", m.online },
                        { "modo", m.mode },
                        { "arma", kv.Key.ToString() },
                        { "usos", t.uses },
                        { "aciertos", t.hits },
                        { "danoEnemigo", t.dmgEnemy },
                        { "danoPropio", t.dmgOwn },
                        { "bajas", t.kills },
                        { "bajasPropias", t.ownKills },
                    });
                }
                AnalyticsService.Instance.Flush();   // que salga ya, sin esperar al siguiente envío
                Debug.Log($"[Estadísticas] Enviada la partida ({weapons.Count} armas).");
            }
            catch (System.Exception e) { Debug.Log($"[Estadísticas] No se pudo enviar: {e.Message}"); }
        }
    }

    /// <summary>
    ///  0.82 — Cartel de permiso: la PRIMERA vez que se abre el juego, en el menú
    ///  principal, pregunta si se pueden mandar las estadísticas anónimas.
    ///  Se puede cambiar luego en Opciones.
    /// </summary>
    public class TelemetryConsent : MonoBehaviour
    {
        private static TelemetryConsent instance;

        public static void Ensure()
        {
            if (instance != null || WeaponTelemetry.InTest) return;
            var go = new GameObject("TelemetryConsent");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<TelemetryConsent>();
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: WeaponTelemetry.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (WeaponTelemetry.Consent != -1) return;
            if (SceneManager.GetActiveScene().name != "MainMenu") return;

            GUI.depth = -20;   // por encima del resto de menús
            TrenchGUI.Begin();
            TrenchGUI.Dim(0.6f);
            var r = new Rect((TrenchGUI.VW - 820f) * 0.5f, (TrenchGUI.VH - 420f) * 0.5f, 820f, 420f);
            TrenchGUI.Panel(r);
            TrenchGUI.Title(new Rect(r.x, r.y + 18f, r.width, 50f), "¿NOS ECHAS UNA MANO?");
            TrenchGUI.Small(new Rect(r.x + 50f, r.y + 95f, r.width - 100f, 200f),
                "Para equilibrar las armas, el juego puede enviar estadísticas ANÓNIMAS de cada partida: qué armas se usan, cuánto daño hacen y cuántas bajas. " +
                "Nada de nombres, chat ni datos tuyos.\n\nPuedes cambiarlo cuando quieras en Opciones.");
            float bw = 300f, by = r.yMax - 100f;
            if (TrenchGUI.Button(new Rect(r.x + r.width * 0.5f - bw - 20f, by, bw, 60f), "Sí, enviar", big: true))
                WeaponTelemetry.Consent = 1;
            if (TrenchGUI.Button(new Rect(r.x + r.width * 0.5f + 20f, by, bw, 60f), "No, gracias", big: true))
                WeaponTelemetry.Consent = 0;
            TrenchGUI.End();
        }
    }
}
