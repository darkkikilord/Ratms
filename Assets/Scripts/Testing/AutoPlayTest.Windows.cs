using System.Collections;
using System.IO;
using Ratms.Networking;
using Ratms.UI;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99.8 — Los menús de «Primera línea».
    ///   · "ventanas": pasa por todas las pantallas (menú y partida), en español y en
    ///     inglés, y comprueba que lo que se pulsa cabe en la pantalla.
    ///   · "menufotos": hace las tres fotos de Opciones ("Así se verá la partida").
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Capture(name);
        }

        private IEnumerator RunWindows()
        {
            Log("Papel: VENTANAS");
            yield return new WaitForSeconds(3f);
            var mm = FindFirstObjectByType<MainMenuController>();
            if (mm == null) { Finish("No encuentro MainMenuController"); yield break; }
            var lang = Loc.Current;
            var game = MatchRules.Game;
            float ui = Accessibility.UiScale;
            var mp = MultiplayerMenuController.Instance;
            foreach (var l in new[] { Loc.Lang.Es, Loc.Lang.En })
            {
                Loc.Current = l;
                string p = l == Loc.Lang.Es ? "V_es_" : "V_en_";
                mm.ShowOptions(); yield return Shot(p + "01_opciones");
                CreditsScreen.Open(); yield return Shot(p + "02_creditos");
                Destroy(FindFirstObjectByType<CreditsScreen>()?.gameObject); yield return null;
                ControlsOverlay.Open(); yield return Shot(p + "03_controles");
                Destroy(FindFirstObjectByType<ControlsOverlay>()?.gameObject); yield return null;
                FindFirstObjectByType<OptionsOverlay>()?.OnClose?.Invoke();
                mm.OnMultiplayer(); yield return Shot(p + "04_multijugador");
                mp.HideAllPanels();
                mm.OnPlay(); yield return Shot(p + "05_jugar");
                CareerOverlay.Open(); yield return Shot(p + "06_logros");
                CareerOverlay.Close(); yield return null;
                ChaosPicker.Open(); yield return Shot(p + "07_caos");
                Destroy(FindFirstObjectByType<ChaosPicker>()?.gameObject); yield return null;
                FindFirstObjectByType<PlayModeMenu>()?.OnBack?.Invoke();
                yield return null;
            }
            Loc.Current = Loc.Lang.Es;
            // Con la letra grande todo tiene que seguir cabiendo
            Accessibility.UiScale = 1.3f;
            mm.ShowOptions(); yield return Shot("V_130_opciones");
            FindFirstObjectByType<OptionsOverlay>()?.OnClose?.Invoke();
            mm.OnPlay(); yield return Shot("V_130_jugar");
            CareerOverlay.Open(); yield return Shot("V_130_logros"); CareerOverlay.Close();
            FindFirstObjectByType<PlayModeMenu>()?.OnBack?.Invoke();
            Accessibility.UiScale = ui;

            // ---- En la partida ----
            MatchRules.OverrideLocalTeams = 4; MatchRules.OverrideRatsPerTeam = 2; MatchRules.OverrideBiome = BiomeType.Fair; MatchRules.OverrideTurnSeconds = 90;
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Capture("V_10_cargando");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && !tm.InTransition.Value && tm.CurrentRatId.Value != ulong.MaxValue, 40f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(2f);
            yield return Capture("V_11_marcador");
            var menu = tm.CurrentRat.GetComponentInChildren<WeaponsMenuUI>();
            menu.SelectedIndexNet.Value = (int)WeaponsMenuUI.WeaponId.AirStrike;
            yield return null;
            menu.SetVisible(true); menu.PointAt(WeaponsMenuUI.WeaponId.AirStrike); yield return Shot("V_12_arsenal_cielo");
            menu.PointAt(WeaponsMenuUI.WeaponId.Moab); yield return Shot("V_13_arsenal_sin_municion");
            menu.PointAt(WeaponsMenuUI.WeaponId.Bazooka); yield return Shot("V_14_arsenal_explosivos");
            Loc.Current = Loc.Lang.En; menu.PointAt(WeaponsMenuUI.WeaponId.WaterGun); yield return Shot("V_15_arsenal_ingles"); Loc.Current = Loc.Lang.Es;
            menu.SetVisible(false); yield return null;
            var hud = FindFirstObjectByType<TurnHUD>();
            hud.OpenPause(); yield return Shot("V_20_pausa");
            var pause = FindFirstObjectByType<PauseMenu>();
            for (int i = 1; i <= 4; i++) { pause.TestPage(i); yield return Shot("V_2" + i + "_pausa"); }
            pause.Close();
            ChatSystem.TestOpenEmoteMenu(true); yield return Shot("V_30_emotes"); ChatSystem.TestOpenEmoteMenu(false);
            Loc.Current = lang; MatchRules.Game = game;
            Finish(null);
        }

        private IEnumerator RunMenuPhotos()
        {
            Log("Papel: FOTOS PARA OPCIONES");
            MatchRules.OverrideLocalTeams = 2; MatchRules.OverrideRatsPerTeam = 3; MatchRules.OverrideBiome = forcedBiome ?? BiomeType.Graveyard;
            MatchRules.OverrideWeather = Weather.Despejado; MatchRules.OverrideTurnSeconds = 90;
            yield return new WaitForSeconds(2f);
            var mm = FindFirstObjectByType<MainMenuController>();
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && !tm.InTransition.Value && tm.CurrentRatId.Value != ulong.MaxValue, 40f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(2f);
            int was = GameLights.Level;
            var cam = Camera.main;
            for (int level = 0; level < 3; level++)
            {
                GameLights.Level = level;
                yield return new WaitForSeconds(1f);
                var rt = new RenderTexture(1290, 1080, 24);
                cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                RenderTexture.active = rt;
                var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(outDir, $"opciones_luces{level}.png"), t.EncodeToPNG());
                Destroy(t); rt.Release();
            }
            GameLights.Level = was;
            Finish(null);
        }
    }
}
