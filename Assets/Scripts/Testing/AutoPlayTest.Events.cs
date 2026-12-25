using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.UI;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.98 — Papel "events" (<c>tools\autotest.ps1 -Role events</c>): una partida
    ///  local en la que se fuerza el EVENTO de cada uno de los 11 ambientes (aviso y,
    ///  al turno siguiente, el evento), una CAJA LEGENDARIA y la FICHA PIRATA.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunEvents()
        {
            Log("Papel: EVENTOS DEL MAPA, CAJAS LEGENDARIAS Y FICHA PIRATA");
            MatchRules.OverrideLocalTeams = 2;
            MatchRules.OverrideRatsPerTeam = 2;
            MatchRules.OverrideTurnSeconds = 90;
            MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideWeather = Weather.Despejado;
            MatchRules.OverrideBarrels = 0;
            MatchRules.OverrideCrateChance = 0f;
            MatchRules.OverrideDeathBlast = false;
            MatchRules.OverrideMapEvents = false;   // solo los que forcemos
            MatchRules.Game = GameMode.Normal;

            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 30f, "el menú");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);
            mm.OnPlay();
            yield return new WaitForSeconds(0.3f);
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && tm.CurrentRatId.Value != ulong.MaxValue && !tm.InTransition.Value, 40f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(0.8f);

            IEnumerator NextTurn()
            {
                ulong cur = tm.CurrentRatId.Value;
                tm.TurnTimeRemaining.Value = 0.05f;
                yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRatId.Value != ulong.MaxValue && tm.CurrentRatId.Value != cur, 30f, "el turno siguiente");
            }
            void HealAll() { foreach (var m in NetworkPlayerMovement.All) if (m != null && m.Health != null && !m.Health.IsDead.Value) m.Health.HealServer(300); }

            NetworkTurnManager.TestDisasterOnRat = true;   // ---- El evento de cada ambiente ----
            var bm = BiomeManager.Instance;
            int ok = 0;
            for (int b = 0; b < BiomeManager.BiomeCount; b++)
            {
                var type = (BiomeType)b;
                if (bm != null) bm.SetCurrentBiome(type);
                HealAll();
                int before = tm.MapEventsDone, fx0 = MapEventFx.Played;
                tm.TestForceMapEvent = true;
                yield return NextTurn();   // aviso
                if (finished) yield break;
                ulong cur = tm.CurrentRatId.Value;
                tm.TurnTimeRemaining.Value = 0.05f;   // al acabar este, el evento
                yield return WaitFor(() => tm.MapEventsDone > before, 20f, $"el evento de {type}");
                if (finished) yield break;
                bool old = type == BiomeType.Fair || type == BiomeType.Bar || type == BiomeType.Hemicycle;   // los que no cambian
                int alive0 = NetworkPlayerMovement.All.Count(m => m != null && m.Health != null && !m.Health.IsDead.Value);
                if (old) { yield return new WaitForSeconds(type == BiomeType.Fair ? 2.2f : 1.4f); if (type != BiomeType.Hemicycle) yield return Capture($"E{b:00}_evento_{type}"); }
                else for (int shot = 0; shot < 6; shot++) { yield return new WaitForSeconds(shot == 0 ? 1.35f : 0.45f); yield return Capture($"E{b:00}{"abcdef"[shot]}_evento_{type}"); }
                Log($"Desastre {type}: había {alive0} vivas y quedan {NetworkPlayerMovement.All.Count(m => m != null && m.Health != null && !m.Health.IsDead.Value)} · vistos {string.Join(",", MapEventFx.Seen)} · planas {RatAppearance.TestFlat} · bolas {RatAppearance.TestBalls} · pañuelos {RatAppearance.TestBandanas} · {Fx.Alive} partículas");
                bool fxNeeded = type != BiomeType.Hemicycle;
                bool good = tm.LastMapEvent == type && (!fxNeeded || MapEventFx.Played > fx0);
                if (good) ok++;
                Check($"Evento → {type}: pasa{(fxNeeded ? " y se ve" : "")}", good, $"Evento: el de {type} no pasa o no se ve");
                yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRatId.Value != ulong.MaxValue && tm.CurrentRatId.Value != cur, 30f, "que acabe el evento");
                if (finished || tm.GameEnded.Value) break;
            }
            Check($"Eventos → {ok} de {BiomeManager.BiomeCount} ambientes", ok == BiomeManager.BiomeCount, "Eventos: no salen todos los de los ambientes");

            // ---- Caja legendaria: cae justo encima de la rata del turno y la coge ----
            HealAll();
            var rat = tm.CurrentRat;
            var rb = rat.GetComponent<Rigidbody2D>();
            yield return PlaceOnFlatSpot(rat, 0.3f, 0.7f, "caja legendaria", widenIfBumpy: true);
            int team = rat.TeamIndex.Value;
            int Loot() => NetworkTurnManager.LegendaryLoot.Sum(w => Mathf.Max(0, tm.AmmoOf(team, w)));
            int loot0 = Loot();
            tm.TestDropCrateAt(rat.Health.BodyCenter + Vector2.up * 3.5f, legendary: true);
            yield return WaitFor(() => FindFirstObjectByType<LegendaryGlow>() != null, 5f, "la caja legendaria");
            if (finished) yield break;
            yield return new WaitForSeconds(0.6f);
            yield return Capture("E20_caja_legendaria");
            yield return WaitFor(() => tm.ItemCount(NetworkTurnManager.ItemKind.WeaponCrate) == 0, 12f, "coger la caja legendaria");
            if (finished) yield break;
            yield return new WaitForSeconds(0.3f);
            Check($"Caja legendaria → trae 3 armas bestias (+{Loot() - loot0})", Loot() - loot0 >= 3, "Caja legendaria: no trae sus tres armas");

            // ---- Ficha pirata: otra caja encima de la rata, con la ficha forzada ----
            NetworkTurnManager.TestForcePirate = true;
            int shown0 = PirateTokenFx.Shown;
            tm.TestDropCrateAt(rat.Health.BodyCenter + Vector2.up * 3.5f, legendary: false);
            yield return WaitFor(() => PirateTokenFx.Shown > shown0, 12f, "la ficha pirata");
            if (finished) yield break;
            Check("Ficha pirata → sale la animación al abrir la caja", PirateTokenFx.Playing, "Ficha pirata: no sale la animación");
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Capture("E21_ficha_cofre");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Capture("E22_ficha_pirata");
            Check($"Ficha pirata → el presentador lo grita (\"{RatVoice.LastAnnounce}\")", RatVoice.LastAnnounce != null && RatVoice.LastAnnounce.Contains("PIRATA"), "Ficha pirata: el presentador no dice nada");
            NetworkTurnManager.TestDisasterOnRat = false; MatchRules.OverrideMapEvents = null;
            Finish(problems.Count == 0 ? null : $"{problems.Count} comprobaciones de eventos y cajas fallan");
        }
    }
}
