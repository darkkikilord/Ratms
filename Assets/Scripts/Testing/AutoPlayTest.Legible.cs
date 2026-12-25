using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.UI;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>0.99.20 — papel "lectura": que todo se lea y nada se tape (etiquetas, letra gorda, viento, cambio de turno, caja, victoria).</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunLegible()
        {
            Log("Papel: QUE SE LEA (0.99.20)");
            MatchRules.OverrideLocalTeams = 4; MatchRules.OverrideRatsPerTeam = 3; MatchRules.OverrideTurnSeconds = 600;
            MatchRules.OverrideSuddenDeathSeconds = 0f; MatchRules.OverrideCrateChance = 0f; MatchRules.OverrideMapEvents = false; MatchRules.OverrideBarrels = 0;
            MatchRules.OverrideDeathBlast = false; MatchRules.Game = GameMode.Normal; MatchRules.OverrideWeather = Weather.Despejado; MatchRules.Punish = true; NetworkTurnManager.TestSnail = false;
            Veterans.TestPut(0, 6, 3, Motes.Manca);

            MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<MainMenuController>()) != null, 20f, "el menú");
            yield return new WaitForSeconds(1f);
            // ¿Era esto lo de la letra fina? Un estilo cuya fuente no guarda nadie más, tras una limpieza de Unity
            string fonts0 = Flat.TestFonts;
            var loose = new GUIStyle { font = Font.CreateDynamicFontFromOSFont(new[] { "Impact" }, 40) }; bool had = loose.font != null;
            yield return Resources.UnloadUnusedAssets();
            Log($"Letra: una fuente guardada solo en su estilo, tras limpiar → antes {had}, después {loose.font != null} · las del juego: {fonts0} → {Flat.TestFonts}");

            mm.OnPlay(); yield return new WaitForSeconds(0.4f); mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null, 30f, "entrar en la partida");
            yield return WaitFor(() => tm != null && tm.CurrentRatId.Value != ulong.MaxValue && !tm.DropOn.Value, 60f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(1.5f);
            yield return Resources.UnloadUnusedAssets();
            Check($"Letra gorda en partida → {Flat.TestFonts}", !Flat.TestFonts.Contains("PERDIDA") && Flat.TestFonts == fonts0, "La letra gorda se pierde al cambiar de escena");
            yield return Capture("R00_inicio");

            var land = DestructibleTerrain.First; float lx = land.transform.position.x, lw = land.WorldSize.x;
            void Put(NetworkPlayerMovement m, Vector2 at) { var b = m.GetComponent<Rigidbody2D>(); b.position = at; m.transform.position = at; b.linearVelocity = Vector2.zero; m.TestResetFallTracking(); }
            float x0 = lx + lw * 0.5f - 7f, y0 = -99f; for (float d = -1f; d < 15f; d += 0.3f) y0 = Mathf.Max(y0, Weather050.GroundBelow(x0 + d, land));
            for (float d = -0.5f; d < 15f; d += 0.7f) DestructibleTerrain.CarveAllAt(new Vector2(x0 + d, y0 + 1.4f), 1f);
            DestructibleTerrain.TestFillRectWorld(new Vector2(x0 - 1f, y0 - 0.1f), new Vector2(x0 + 15f, y0 + 0.4f), new Color32(150, 118, 84, 255), anchor: true);
            yield return new WaitForSeconds(0.4f);
            var rats = NetworkPlayerMovement.All.Where(m => m != null && !m.IsTestDummy).OrderBy(m => m.NetworkObjectId).ToList();
            var cur = tm.CurrentRat; int k = 0;
            foreach (var m in rats.Where(m => m != cur)) { Put(m, new Vector2(x0 + (k < 6 ? 2f + k * 0.7f : 8f + (k - 6) * 1.5f), y0 + 1.1f)); k++; }
            Put(cur, new Vector2(x0 + 3.6f, y0 + 1.1f));
            rats[1].Health.ApplyDamageServer(60, rats[1].Health.BodyCenter, DamageType.Generic); rats[2].Health.ApplyDamageServer(90, rats[2].Health.BodyCenter, DamageType.Generic);
            yield return new WaitForSeconds(2.2f);
            Check($"Doce ratas muy juntas → {RatHealthLabel.TestOverlaps()} etiquetas pisadas", RatHealthLabel.TestOverlaps() == 0, "Hay etiquetas de vida que se pisan");
            tm.Wind.Value = 1f; yield return new WaitForSeconds(0.3f); yield return Capture("R01_juntas_huracan");
            tm.Wind.Value = -0.35f; SpeechBubbles.Say(cur.transform, "¡Quita, que no veo!"); yield return new WaitForSeconds(0.4f); yield return Capture("R02_bocadillo_viento");

            // ---- caja misteriosa ----
            MysteryRoulette.Show(W.Bazooka, new[] { W.Bazooka, W.Grenade, W.Dynamite, W.Mine, W.Jetpack, W.RatBomb }, 1.6f);
            yield return new WaitForSeconds(0.8f); yield return Capture("R03_caja_girando"); yield return new WaitForSeconds(1.4f); yield return Capture("R04_caja_parada");
            yield return new WaitForSeconds(2f);

            // ---- cambio de turno ----
            tm.TestEndTurnServer(); yield return new WaitForSeconds(0.5f);
            var next = tm.NextRat; ulong said = next != null ? next.NetworkObjectId : 0; yield return Capture("R05_a_quien_le_toca");
            yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRatId.Value != ulong.MaxValue, 25f, "el turno siguiente");
            Check($"A quién le toca → anunciada {said}, juega {tm.CurrentRatId.Value}", said == tm.CurrentRatId.Value, "El panel anuncia a una rata y juega otra");

            // ---- victoria con logro y castigo a la vez ----
            int win = tm.CurrentTeam.Value;
            foreach (var m in rats.Where(m => m != null && m.TeamIndex.Value != win)) m.Health.ApplyDamageServer(9999, m.Health.BodyCenter, DamageType.Generic);
            yield return WaitFor(() => tm.GameEnded.Value, 25f, "el final"); if (finished) yield break;
            CareerToasts.Show(Career.All[0]); CareerToasts.Show(Career.All[1]);
            yield return WaitFor(() => PunishPicker.Showing || VictoryOverlay.Showing, 14f, "el castigo o la victoria");
            bool pickFirst = PunishPicker.Showing && !VictoryOverlay.Showing; yield return new WaitForSeconds(0.6f); yield return Capture("R06_castigo_solo");
            if (tm.PunishPending) tm.ChoosePunishServerRpc((byte)NetworkTurnManager.OfferCard(tm.PunishOffer.Value, 1));
            yield return WaitFor(() => VictoryOverlay.Showing, 8f, "el cartel de victoria"); yield return null; yield return null;
            Check($"Al acabar → primero el castigo ({pickFirst}) y luego el cartel, sin nada encima", pickFirst && !PunishPicker.Showing, "Al final se pisan el castigo y la victoria");
            yield return new WaitForSeconds(2.2f); yield return Capture("R07_victoria");
            NetworkTurnManager.TestClearRematchPunish();
            Finish(problems.Count == 0 ? null : $"{problems.Count} comprobaciones de lectura fallan");
        }
    }
}
