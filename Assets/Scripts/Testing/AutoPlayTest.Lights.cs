using System.Collections;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99.2 — Prueba de las LUCES (papel "lights"): cada ambiente en calma y con una
    ///  explosión, la noche, el fuego, y lo que cuestan las luces (con y sin).
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunLights(bool perf)
        {
            Log(perf ? "Papel: LUCES (lo que cuestan)" : "Papel: LUCES");
            GameLights.TestLevel(0);   // sin tocar lo guardado en este PC
            MatchRules.OverrideLocalTeams = 2;
            MatchRules.OverrideRatsPerTeam = 3;
            MatchRules.OverrideTurnSeconds = 600;
            MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideCrateChance = 0f;
            MatchRules.Game = GameMode.Normal;
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 30f, "el menú");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);
            yield return Capture("K00_menu");
            mm.OnPlay();
            yield return new WaitForSeconds(0.3f);
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && tm.CurrentRatId.Value != ulong.MaxValue && !tm.InTransition.Value, 40f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(1.5f);

            bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            Check($"Render URP activo: {urp}", urp, "Luces: el juego no está usando URP");

            Vector2 Rat() => tm.CurrentRat != null ? tm.CurrentRat.Health.BodyCenter : Vector2.zero;
            var bm = BiomeManager.Instance;
            for (int i = 0; i < BiomeManager.BiomeCount && !perf; i++)
            {
                var t = (BiomeType)i;
                bm.SetCurrentBiome(t);
                FindFirstObjectByType<TerrainGenerator>()?.RegenerateSameSeed();
                FindFirstObjectByType<WaterDeathZone>()?.RebuildVisuals();
                FindFirstObjectByType<BackgroundManager>()?.RebuildVisuals();
                FindFirstObjectByType<TerrainCaveBackdrop>()?.RebuildBackdrop();
                yield return new WaitForSeconds(1.1f);
                yield return Capture($"K{i + 1:00}a_{t}");
                Fx.Explosion(Rat() + new Vector2(3.2f, 0.4f), 2.2f);
                yield return new WaitForSeconds(0.05f);
                yield return Capture($"K{i + 1:00}b_{t}_explosion");
                Check($"{t}: la explosión enciende luces ({GameLights.Active})", GameLights.Active > 0, $"Luces: la explosión no alumbra en {t}");
                yield return new WaitForSeconds(0.9f);
            }

            if (!perf)
            {
            WeatherFx.Current = Weather.Noche;
            yield return new WaitForSeconds(2f);
            yield return Capture("K20_noche");
            Fx.FireBurst(Rat() + new Vector2(2.6f, 0f), 1.4f);
            yield return new WaitForSeconds(0.9f);
            yield return Capture("K21_noche_fuego");
            WeatherFx.Current = Weather.Despejado;
            GameLights.TestLevel(-1);
            Finish(null);
            yield break;
            }

            // ---- Lo que cuestan: 40 luces y ondas a la vez, con y sin ----
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var stress = StartCoroutine(LightStress(Rat));
            // Los FPS chocan con el tope del driver, así que se pintan N cámaras 4K de más en
            // cada fotograma: lo que sube el tiempo, entre N, es lo que cuesta UNA imagen en 4K.
            const int N = 12;
            for (int lv = 0; lv < 3; lv++)
            {
                GameLights.TestLevel(lv);
                yield return new WaitForSeconds(0.5f);
                var main = Camera.main;
                var rts = new RenderTexture[N]; var cams = new Camera[N];
                for (int i = 0; i < N; i++)
                {
                    rts[i] = new RenderTexture(3840, 2160, 24);
                    cams[i] = new GameObject("camara extra").AddComponent<Camera>();
                    cams[i].CopyFrom(main);
                    cams[i].targetTexture = rts[i];
                    cams[i].transform.position = main.transform.position;
                    UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cams[i]).renderPostProcessing =
                        UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(main).renderPostProcessing;
                }
                yield return new WaitForSeconds(0.5f);
                int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup; int lights = 0;
                while (Time.realtimeSinceStartup - t0 < 4f) { lights = Mathf.Max(lights, GameLights.Active); yield return null; }
                float msFrame = (Time.realtimeSinceStartup - t0) * 1000f / (Time.frameCount - f0);
                Log($"Coste · luces {(lv == 0 ? "todas" : lv == 1 ? "pocas" : "apagadas")} ({lights} a la vez): {msFrame:0.0} ms con {N} imágenes 4K de más → máx. {msFrame / (N + 0.25f):0.00} ms por imagen 4K");
                for (int i = 0; i < N; i++) { Destroy(cams[i].gameObject); rts[i].Release(); Destroy(rts[i]); }
            }
            StopCoroutine(stress);
            GameLights.TestLevel(-1);
            Finish(null);
        }

        private static IEnumerator LightStress(System.Func<Vector2> at)
        {
            while (true)
            {
                for (int i = 0; i < 6; i++) GameLights.Flash(at() + Random.insideUnitCircle * 7f, 5f, 0.6f, GameLights.Fire, 1.5f);
                Distortion.Shockwave(at() + Random.insideUnitCircle * 5f, 4f);
                yield return new WaitForSeconds(0.07f);
            }
        }
    }
}
