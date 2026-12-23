using System.Collections;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99.5 — Prueba de las PARTÍCULAS. "particles": los seis primeros ambientes, el
    ///  polvo y el cráter que se enfría; "particles2": los otros cinco, el agua y la noche.
    ///  Explosiones de verdad (<c>ServerBlast</c>, sin daño), para que haya cráter.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunParticles(bool second)
        {
            Log("Papel: PARTÍCULAS " + (second ? "(2)" : "(1)"));
            GameLights.TestLevel(0);
            MatchRules.OverrideLocalTeams = 2;
            MatchRules.OverrideRatsPerTeam = 2;
            MatchRules.OverrideTurnSeconds = 600;
            MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideCrateChance = 0f;
            MatchRules.OverrideWeather = Weather.Despejado;
            MatchRules.Game = GameMode.Normal;
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 30f, "el menú");
            if (finished) yield break;
            yield return new WaitForSeconds(0.7f);
            mm.OnPlay();
            yield return new WaitForSeconds(0.3f);
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && tm.CurrentRatId.Value != ulong.MaxValue && !tm.InTransition.Value, 40f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(1.5f);
            Vector2 Rat() => tm.CurrentRat != null ? tm.CurrentRat.Health.BodyCenter : Vector2.zero;
            Vector2 Spot()
            {
                Vector2 p = Rat() + new Vector2(4.5f, 5f);
                for (int i = 0; i < 400 && !DestructibleTerrain.IsSolidAtWorld(p); i++) p.y -= 0.05f;
                return p + Vector2.up * 0.1f;
            }

            var rat = tm.CurrentRat;
            if (!second)
            {
                // Suelo llano hecho a mano: el mapa puede ser una isla y la rata se caería
                var rb = rat.GetComponent<Rigidbody2D>();
                Vector2 o = rb.position + Vector2.up * 3f;
                DestructibleTerrain.TestFillRectWorld(o + new Vector2(-5f, 0f), o + new Vector2(5f, 3.5f), new Color32(0, 0, 0, 0));
                DestructibleTerrain.TestFillRectWorld(o + new Vector2(-5f, -1.5f), o + new Vector2(5f, 0f), new Color32(120, 84, 50, 255));
                yield return new WaitForSeconds(0.3f);
                rb.position = o + new Vector2(-3f, 0.9f); rb.linearVelocity = Vector2.zero;
                yield return new WaitForSeconds(1.2f);
                int d0 = Fx.DustPuffs;
                rat.TestInputX = 1f;
                yield return new WaitForSeconds(0.5f);
                yield return Capture("Q00_polvo_al_correr");
                yield return new WaitForSeconds(0.4f);
                rat.TestInputX = null;
                Check($"Correr levanta polvo ({Fx.DustPuffs - d0} nubecillas)", Fx.DustPuffs > d0, "Partículas: correr no levanta polvo");
                yield return new WaitForSeconds(0.8f);
                d0 = Fx.DustPuffs;
                rb.position += Vector2.up * 1.6f;
                for (float t = 0f; t < 2f && Fx.DustPuffs == d0; t += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(0.12f);
                yield return Capture("Q01_polvo_al_caer");
                Check($"Caer levanta polvo ({Fx.DustPuffs - d0})", Fx.DustPuffs > d0, "Partículas: caer no levanta polvo");
            }

            var bm = BiomeManager.Instance;
            Vector2 lastBlast = Vector2.zero;
            int from = second ? 6 : 0, to = second ? BiomeManager.BiomeCount : 6;
            for (int i = from; i < to; i++)
            {
                var t = (BiomeType)i;
                bm.SetCurrentBiome(t);
                FindFirstObjectByType<TerrainGenerator>()?.RegenerateSameSeed();
                FindFirstObjectByType<WaterDeathZone>()?.RebuildVisuals();
                FindFirstObjectByType<BackgroundManager>()?.RebuildVisuals();
                FindFirstObjectByType<TerrainCaveBackdrop>()?.RebuildBackdrop();
                yield return new WaitForSeconds(1f);
                Vector2 at = Spot();
                CameraFollow.Instance?.FocusOnImpact(at + Vector2.up * 0.8f, 5f);
                yield return new WaitForSeconds(0.7f);
                lastBlast = at;
                tm.ServerBlast(at, 2.2f, 0, 0f);
                yield return new WaitForSeconds(0.1f);
                yield return Capture($"Q{i + 2:00}a_{t}");
                yield return new WaitForSeconds(0.35f);
                yield return Capture($"Q{i + 2:00}b_{t}");
                int hot = CraterGlow.Active;
                yield return new WaitForSeconds(1.2f);
                yield return Capture($"Q{i + 2:00}c_{t}");
                Check($"{t}: {Fx.LastScraps} restos del ambiente · cráter al rojo: {hot} · {Fx.Alive} partículas", Fx.LastScraps > 0 && hot > 0, $"Partículas: en {t} faltan restos o el cráter no se pone al rojo");
            }

            if (!second)
            {
                yield return WaitFor(() => CraterGlow.Active == 0, 12f, "que se enfríe el cráter");
                CameraFollow.Instance?.FocusOnImpact(lastBlast + Vector2.up * 0.8f, 3f);
                yield return new WaitForSeconds(0.8f);
                yield return Capture("Q20_crater_frio");
                Check("El cráter se enfría y queda tiznado", CraterGlow.Active == 0, "Partículas: el cráter no se enfría");
            }
            else
            {
                WeatherFx.Current = Weather.Noche;
                yield return new WaitForSeconds(2f);
                Vector2 at = Spot();
                CameraFollow.Instance?.FocusOnImpact(at + Vector2.up * 0.8f, 5f);
                yield return new WaitForSeconds(0.6f);
                tm.ServerBlast(at, 2.2f, 0, 0f);
                yield return new WaitForSeconds(1.3f);
                yield return Capture("Q20_noche_crater");
                WeatherFx.Current = Weather.Despejado;
            }
            GameLights.TestLevel(-1);
            Finish(null);
        }
    }
}
