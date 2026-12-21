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

            // ---- El evento de cada ambiente ----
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
                yield return new WaitForSeconds(type == BiomeType.Fair ? 2.2f : 1.4f);
                if (type == BiomeType.Fair || type == BiomeType.Sewer || type == BiomeType.Desert || type == BiomeType.Bar)
                    yield return Capture($"E{b:00}_evento_{type}");
                bool fxNeeded = type == BiomeType.Sewer || type == BiomeType.Desert || type == BiomeType.Bar || type == BiomeType.Fair;
                bool good = tm.LastMapEvent == type && (!fxNeeded || MapEventFx.Played > fx0);
                if (good) ok++;
                Check($"Evento → {type}: pasa{(fxNeeded ? " y se ve" : "")}", good, $"Evento: el de {type} no pasa o no se ve");
                yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRatId.Value != ulong.MaxValue && tm.CurrentRatId.Value != cur, 30f, "que acabe el evento");
                if (finished || tm.GameEnded.Value) break;
            }
            Check($"Eventos → {ok} de {BiomeManager.BiomeCount} ambientes", ok == BiomeManager.BiomeCount, "Eventos: no salen todos los de los ambientes");

            // ---- Caja legendaria ----
            HealAll();
            var rat = tm.CurrentRat;
            NetworkTurnManager.TestForceLegendary = true;
            tm.DropRandomCrateServer(0f, quiet: true);
            yield return WaitFor(() => FindFirstObjectByType<LegendaryGlow>() != null, 5f, "la caja legendaria");
            if (finished) yield break;
            Vector2? crate = null;
            yield return WaitFor(() => (crate = tm.TestItemPosition(NetworkTurnManager.ItemKind.WeaponCrate)) != null && DestructibleTerrain.IsSolidAtWorld(crate.Value + Vector2.down * 0.05f), 20f, "que aterrice la caja");
            if (finished) yield break;
            CameraFollow.Instance?.FocusOnImpact(crate.Value, 2f);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("E20_caja_legendaria");
            int team = rat.TeamIndex.Value;
            int Loot() => NetworkTurnManager.LegendaryLoot.Sum(w => Mathf.Max(0, tm.AmmoOf(team, w)));
            int loot0 = Loot();
            var rb = rat.GetComponent<Rigidbody2D>();
            rb.position = crate.Value + Vector2.up * 0.5f; rb.linearVelocity = Vector2.zero;
            yield return WaitFor(() => tm.ItemCount(NetworkTurnManager.ItemKind.WeaponCrate) == 0, 8f, "coger la caja legendaria");
            if (finished) yield break;
            yield return new WaitForSeconds(0.3f);
            Check($"Caja legendaria → trae 3 armas bestias (+{Loot() - loot0})", Loot() - loot0 >= 3, "Caja legendaria: no trae sus tres armas");

            // ---- Ficha pirata ----
            NetworkTurnManager.TestForcePirate = true;
            tm.DropRandomCrateServer(0f, quiet: true);
            yield return WaitFor(() => (crate = tm.TestItemPosition(NetworkTurnManager.ItemKind.WeaponCrate) ?? tm.TestItemPosition(NetworkTurnManager.ItemKind.HealthCrate)) != null, 5f, "otra caja");
            if (finished) yield break;
            yield return WaitFor(() => DestructibleTerrain.IsSolidAtWorld(crate.Value + Vector2.down * 0.05f) || (crate = tm.TestItemPosition(NetworkTurnManager.ItemKind.WeaponCrate) ?? tm.TestItemPosition(NetworkTurnManager.ItemKind.HealthCrate)) == null, 20f, "que aterrice");
            int shown0 = PirateTokenFx.Shown;
            crate = tm.TestItemPosition(NetworkTurnManager.ItemKind.WeaponCrate) ?? tm.TestItemPosition(NetworkTurnManager.ItemKind.HealthCrate);
            if (crate != null) { rb.position = crate.Value + Vector2.up * 0.5f; rb.linearVelocity = Vector2.zero; }
            yield return WaitFor(() => PirateTokenFx.Shown > shown0, 8f, "la ficha pirata");
            if (finished) yield break;
            Check("Ficha pirata → sale la animación al abrir la caja", PirateTokenFx.Playing, "Ficha pirata: no sale la animación");
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Capture("E21_ficha_cofre");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Capture("E22_ficha_pirata");
            Check($"Ficha pirata → el presentador lo grita (\"{RatVoice.LastAnnounce}\")", RatVoice.LastAnnounce != null && RatVoice.LastAnnounce.Contains("PIRATA"), "Ficha pirata: el presentador no dice nada");
            MatchRules.OverrideMapEvents = null;
            Finish(problems.Count == 0 ? null : $"{problems.Count} comprobaciones de eventos y cajas fallan");
        }
    }
}
