using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ratms.Networking;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.83 — papel "perf": MIDE EL RENDIMIENTO en el peor caso razonable.
    ///  Partida local con 10 equipos × 4 ratas (mapa más grande), tormenta, y
    ///  se mide el tiempo de cada fotograma sin límite de FPS (vsync apagado):
    ///    · quieto con la cámara normal y con la vista general,
    ///    · durante una lluvia de explosiones (terreno, gore, fuego…),
    ///    · después (con escombros, trozos y llamas en el suelo).
    ///  Para cada tramo: FPS medio, el 1 % peor ("tirones"), el peor fotograma
    ///  y la basura de memoria por fotograma (provoca parones del recolector).
    ///  Uso: <c>tools\autotest.ps1 -Role perf -Width 1920 -Height 1080</c>.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunPerf()
        {
            Log("Papel: RENDIMIENTO (10 equipos × 4 ratas, tormenta, explosiones)");
            MatchRules.OverrideLocalTeams = MatchRules.MaxTeams;
            MatchRules.OverrideRatsPerTeam = 4;
            MatchRules.OverrideTurnSeconds = 600;
            MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideWeather = Weather.Tormenta;
            MatchRules.Game = GameMode.Normal;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;

            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 20f, "el menú principal");
            if (finished) yield break;
            yield return new WaitForSeconds(1.5f);
            yield return PerfSample("Menú principal", 4f);
            mm.OnPlay();
            yield return new WaitForSeconds(0.4f);
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null, 30f, "entrar en la partida");
            if (finished) yield break;
            yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue, 25f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(3f);

            Ratms.World.PerfProbe.Reset();
            Ratms.World.PerfProbe.On = true;
            int f0 = Time.frameCount;
            yield return PerfSample("Partida quieta (40 ratas, tormenta)", 6f);
            Ratms.World.PerfProbe.On = false;
            Log($"Rendimiento · quién crea basura en la partida quieta (por fotograma):{Ratms.World.PerfProbe.Report(true, Time.frameCount - f0, 25)}");
            yield return SeamWalk(tm);
            var cam = FindFirstObjectByType<CameraFollow>();
            if (cam != null)
            {
                cam.ToggleOverview();
                yield return new WaitForSeconds(1.5f);
                yield return PerfSample("Vista general (mapa entero)", 5f);
                cam.ToggleOverview();
                yield return new WaitForSeconds(1f);
            }

            // Lluvia de explosiones junto a las ratas: cráter, escombro, gore, despiece…
            var rats = FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None)
                .Where(m => m.IsSpawned && !m.IsTestDummy).ToList();
            var health = rats.Select(r => r.GetComponent<NetworkHealth>()).Where(h => h != null).ToList();
            var blastSpots = new List<Vector2>();
            for (int i = 0; i < 12 && health.Count > 0; i++) blastSpots.Add(health[(i * 7) % health.Count].BodyCenter + new Vector2(0.8f, -0.3f));

            var spikes = new List<float>();
            bool blasting = true;
            Ratms.World.PerfProbe.Reset();
            Ratms.World.PerfProbe.On = true;
            StartCoroutine(PerfBlasts(tm, blastSpots, spikes, () => blasting = false));
            yield return PerfSample("Durante 12 explosiones", 7f);
            yield return WaitFor(() => !blasting, 10f, "las explosiones");
            Ratms.World.PerfProbe.On = false;
            Log($"Rendimiento · reparto del tiempo en las 12 explosiones:{Ratms.World.PerfProbe.Report()}");
            if (spikes.Count > 0)
                Log($"Rendimiento · coste de cada explosión (fotograma siguiente): media {spikes.Average():F1} ms · peor {spikes.Max():F1} ms");
            yield return new WaitForSeconds(2f);
            yield return PerfSample("Después (escombros, trozos y fuego)", 6f);
            Finish(null);
        }

        /// <summary>
        ///  0.83: los bordes del terreno van POR TROZOS. Comprueba que una rata
        ///  cruza andando la junta entre dos trozos sin engancharse: suelo llano
        ///  hecho a mano justo encima de una junta, y a andar.
        /// </summary>
        private IEnumerator SeamWalk(NetworkTurnManager tm)
        {
            var rat = FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None)
                .FirstOrDefault(m => m.NetworkObjectId == tm.CurrentRatId.Value);
            var terrain = FindFirstObjectByType<Ratms.World.DestructibleTerrain>();
            if (rat == null || terrain == null) { Log("Junta de trozos: no hay rata o terreno"); yield break; }
            var rb = rat.GetComponent<Rigidbody2D>();
            float chunkU = Ratms.World.PixelContours.ChunkCells / 32f;
            Vector2 o = terrain.transform.position;
            float bx = o.x + Mathf.Round((rb.position.x - o.x) / chunkU) * chunkU;
            float floor = rb.position.y + 4f;
            for (int pass = 0; pass < 2; pass++)
            {
                // pasada 0: junta vertical (x = bx) · pasada 1: el suelo justo en una junta horizontal
                float fy = pass == 0 ? floor : o.y + Mathf.Round((floor - o.y) / chunkU) * chunkU;
                Ratms.World.DestructibleTerrain.TestFillRectWorld(new Vector2(bx - 5f, fy), new Vector2(bx + 5f, fy + 3.5f), new Color32(0, 0, 0, 0));
                Ratms.World.DestructibleTerrain.TestFillRectWorld(new Vector2(bx - 5f, fy - 1.5f), new Vector2(bx + 5f, fy), new Color32(120, 84, 50, 255));
                yield return new WaitForSeconds(0.3f);
                rb.position = new Vector2(bx - 3f, fy + 0.9f);
                rb.linearVelocity = Vector2.zero;
                yield return new WaitForSeconds(1.2f);
                float x0 = rb.position.x;
                rat.TestInputX = 1f;
                yield return new WaitForSeconds(3.5f);
                rat.TestInputX = null;
                float moved = rb.position.x - x0;
                bool ok = rb.position.x > bx + 1.5f;
                Check($"Junta de trozos ({(pass == 0 ? "vertical" : "suelo en junta horizontal")}) → avanza {moved:F2} u cruzando x={bx:F1} · patas perdidas {rat.Health.LegsLost} · a rastras {rat.Health.Crawling}",
                      ok, $"La rata se engancha en la junta de trozos (avanzó {moved:F2} u)");
                yield return new WaitForSeconds(0.5f);
            }
        }

        private IEnumerator PerfBlasts(NetworkTurnManager tm, List<Vector2> spots, List<float> spikes, System.Action done)
        {
            foreach (var p in spots)
            {
                if (tm == null) break;
                tm.ServerBlast(p, 2.5f, 35, 9f, big: true);
                yield return null;
                spikes.Add(Time.unscaledDeltaTime * 1000f);
                yield return new WaitForSeconds(0.5f);
            }
            done();
        }

        /// <summary>Mide <paramref name="seconds"/> s de fotogramas y apunta el resumen.</summary>
        private IEnumerator PerfSample(string label, float seconds)
        {
            var ms = new List<float>(4096);
            long mem0 = System.GC.GetTotalMemory(false);
            int gc0 = System.GC.CollectionCount(0);
            long allocated = 0, last = mem0;
            float end = Time.realtimeSinceStartup + seconds;
            yield return null;
            while (Time.realtimeSinceStartup < end)
            {
                ms.Add(Time.unscaledDeltaTime * 1000f);
                long now = System.GC.GetTotalMemory(false);
                if (now > last) allocated += now - last;
                last = now;
                yield return null;
            }
            if (ms.Count == 0) yield break;
            ms.Sort();
            float avg = ms.Average();
            float p99 = ms[Mathf.Clamp(Mathf.CeilToInt(ms.Count * 0.99f) - 1, 0, ms.Count - 1)];
            float worst = ms[ms.Count - 1];
            int over33 = ms.Count(v => v > 33.3f);
            int gcs = System.GC.CollectionCount(0) - gc0;
            Log($"Rendimiento · {label}: {1000f / avg:F0} FPS de media ({avg:F1} ms) · 1 % peor {p99:F1} ms · peor {worst:F1} ms · " +
                $"{over33} fotogramas de más de 33 ms · basura {allocated / 1024f / ms.Count:F1} KB/fotograma · {gcs} recolecciones");
        }
    }
}
