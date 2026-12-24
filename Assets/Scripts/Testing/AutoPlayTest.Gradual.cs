using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ratms.Networking;
using UnityEngine;
using UnityEngine.SceneManagement;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99.13 — papel "poco" (con <c>-autoTestSlowmo</c>): una partida local de verdad para comprobar
    ///  el reparto de armas poco a poco, lo que empuja cada cosa y la muerte que decide la partida.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunGradual()
        {
            Log("Papel: ARMAS POCO A POCO (0.99.13)");
            MatchRules.OverrideLocalTeams = 2; MatchRules.OverrideRatsPerTeam = 2; MatchRules.OverrideTurnSeconds = 60;
            MatchRules.OverrideSuddenDeathSeconds = 0f; MatchRules.OverrideCrateChance = 0f; MatchRules.OverrideMapEvents = false;
            MatchRules.OverrideGradual = true; MatchRules.OverrideDeathBlast = true; MatchRules.OverrideBarrels = 0;
            MatchRules.Game = GameMode.Normal;
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 20f, "el menú principal");
            yield return new WaitForSeconds(1.5f);
            mm.OnPlay();
            yield return new WaitForSeconds(0.4f);
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null, 30f, "entrar en la partida");
            yield return WaitFor(() => tm != null && tm.CurrentRatId.Value != ulong.MaxValue, 20f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);

            // --- con qué se empieza ---
            List<W> Has(int team) => Enumerable.Range(0, WeaponsMenuUI.Count).Select(i => (W)i).Where(w => tm.AmmoOf(team, w) != 0).ToList();
            var first = Has(0);
            Check($"Se empieza con {first.Count}: {string.Join(", ", first)}", tm.GradualNet.Value && first.Count == NetworkTurnManager.Starters.Length && first.All(w => NetworkTurnManager.Starters.Contains(w)), "Poco a poco: no se empieza con las ocho de siempre");

            // --- una por turno, igual para todos y las bestias desde la ronda 4 ---
            var got = new Dictionary<int, List<W>> { [0] = new(), [1] = new() };
            bool oneEach = true;
            for (int i = 0; i < 14 && !finished; i++)
            {
                int team = tm.CurrentTeam.Value; ulong id = tm.CurrentRatId.Value;
                var gift = (W)tm.GiftNet.Value;
                if (i < 2) oneEach &= gift == W.None; else { oneEach &= gift != W.None && tm.AmmoOf(team, gift) != 0; got[team].Add(gift); }
                if (i == 6)
                {
                    var menu = tm.CurrentRat.GetComponentInChildren<WeaponsMenuUI>();
                    yield return new WaitForSeconds(0.5f);
                    yield return Capture("G1_arma_nueva");
                    if (menu != null) { menu.TestOpenAt(gift); yield return new WaitForSeconds(0.5f); yield return Capture("G2_menu_nueva"); menu.TestOpenAt(W.Moab); yield return new WaitForSeconds(0.4f); yield return Capture("G3_aun_no"); menu.TestClose(); }
                }
                tm.EndTurnServerRpc();
                yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue && tm.CurrentRatId.Value != id, 12f, "el turno siguiente");
            }
            int beastAt = tm.TestGiftOrder.ToList().FindIndex(NetworkTurnManager.IsBeast) + 2;
            Check($"Un arma por turno: {oneEach} · equipo 0: {string.Join(", ", got[0])} · equipo 1: {string.Join(", ", got[1])}", oneEach && got[0].SequenceEqual(got[1]), "Poco a poco: el reparto no es uno por turno e igual para todos");
            Check($"Primera bestia en la ronda {beastAt} (4 a 6) · quedan por llegar hasta {tm.TestGiftOrder.Count} armas · no hay MOAB de regalo: {!tm.TestGiftOrder.Contains(W.Moab)}", beastAt >= NetworkTurnManager.BeastRound && beastAt <= NetworkTurnManager.BeastRound + 2 && !tm.TestGiftOrder.Contains(W.Moab), "Poco a poco: las bestias llegan demasiado pronto");

            // --- lo que empuja cada cosa (de lleno, medido en la rata) ---
            var target = FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None).First(m => !m.IsTestDummy && m.IsSpawned && m.NetworkObjectId != tm.CurrentRatId.Value && m.TeamIndex.Value != tm.CurrentTeam.Value);
            var th = target.GetComponent<NetworkHealth>(); var trb = target.GetComponent<Rigidbody2D>();
            float knock = target.Body.knock;
            foreach (var (name, peak) in new[] { ("bazuca", Push.Bazooka), ("dinamita", Push.Dynamite), ("bomba de avión", Push.AirBomb) })
            {
                yield return new WaitForSeconds(0.4f);
                for (int bombs = name == "bomba de avión" ? 5 : 1; bombs > 0; bombs--) { th.ApplyKnockbackClientRpc(Push.From(th.BodyCenter, th.BodyCenter, peak, 1f), 0.1f); yield return new WaitForFixedUpdate(); }
                float v = trb.linearVelocity.magnitude;
                Check($"Empujón de {name}: {v:0.0} u/s (tabla {peak}, cuerpo ×{knock:0.00}, tope {Push.Cap})", v > 2f && v <= Push.Cap + 0.5f, $"Empujón de {name}: fuera de la tabla");
                th.HealServer(200);
                yield return new WaitForSeconds(2.2f);
                if (th.IsDead.Value) { Log("(la diana se ha ido al agua)"); break; }
            }

            // --- la muerte que decide ---
            int foe = 1 - tm.CurrentTeam.Value;
            var foes = FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None).Where(m => !m.IsTestDummy && m.IsSpawned && m.TeamIndex.Value == foe && !m.GetComponent<NetworkHealth>().IsDead.Value).ToList();
            Log($"Quedan {foes.Count} del equipo {foe}");
            if (foes.Count > 1)
            {
                var a = foes[0].GetComponent<NetworkHealth>();
                a.ApplyDamageServer(999, a.BodyCenter, DamageType.Explosion, a.BodyCenter + Vector2.left);
                yield return new WaitForSecondsRealtime(0.4f);
                Check($"Penúltima → cómic pendiente o en marcha: {DeathReplay.OwnsCamera}, cámara lenta: {FinalCut.Active}", DeathReplay.OwnsCamera && !FinalCut.Active, "Muerte normal: tenía que salir el cómic");
                tm.EndTurnServerRpc();
                float w0 = Time.unscaledTime;
                while ((DeathReplay.OwnsCamera || tm.CurrentTeam.Value == foe || tm.CurrentRatId.Value == ulong.MaxValue || tm.DeathBlastsPending) && Time.unscaledTime - w0 < 40f)
                {
                    if (tm.CurrentTeam.Value == foe && !DeathReplay.OwnsCamera) tm.EndTurnServerRpc();
                    yield return new WaitForSeconds(0.2f);
                }
            }
            var last = foes[^1].GetComponent<NetworkHealth>();
            Vector2 lb = last.BodyCenter;
            NetworkHealth.TestForceDeathStyle = NetworkHealth.DeathNormal;   // con su TNT: dos tiempos
            last.ApplyDamageServer(999, lb, DamageType.Explosion, lb + Vector2.left);
            NetworkHealth.TestForceDeathStyle = 255;
            yield return null; yield return null;
            Check($"La que decide → cámara lenta: {FinalCut.Active}, sin cómic: {!DeathReplay.OwnsCamera}, a {Time.timeScale:0.00}", FinalCut.Active && !DeathReplay.OwnsCamera && Time.timeScale < 0.3f, "Muerte final: no va a cámara lenta");
            yield return new WaitForSecondsRealtime(0.7f);
            {
                var c = Camera.main; Vector2 off = (Vector2)c.transform.position - last.BodyCenter;
                Check($"Cámara del final: a {off.x:0.0},{off.y:0.0} u de la rata, zoom {c.orthographicSize:0.0} (rata en {last.BodyCenter}, murió en {lb}, cámara {c.transform.position}, suelo del mapa {FindFirstObjectByType<Ratms.World.DestructibleTerrain>().transform.position.y:0.0})", Mathf.Abs(off.x) < 1.2f && Mathf.Abs(off.y) < 1.2f, "Muerte final: la cámara no centra a la rata");
            }
            yield return Capture("F1_golpe_final");
            var overlay = FindFirstObjectByType<VictoryOverlay>();
            bool early = overlay != null && overlay.enabled;
            float f0 = Time.unscaledTime;
            while (FinalCut.Active && FinalCut.Beats < 2 && Time.unscaledTime - f0 < 9f) yield return null;
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Capture("F2_revienta");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("F3_revienta");
            while (FinalCut.Active && Time.unscaledTime - f0 < 12f) yield return null;
            float took = Time.unscaledTime - f0;
            yield return new WaitForSecondsRealtime(0.5f);
            overlay = FindFirstObjectByType<VictoryOverlay>();
            bool shown = overlay != null && overlay.enabled;
            Check($"Final → tiempos lentos {FinalCut.Beats}, lo más lento {FinalCut.Slowed:0.00}, dura {took:0.0} s, luego a ×{Time.timeScale:0.0} y el cartel sale después: {!early && shown} (física {Time.fixedDeltaTime:0.000})",
                  FinalCut.Beats == 2 && Time.timeScale == 1f && shown && !early && tm.GameEnded.Value, "Muerte final: no encaja con el cartel de victoria");
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("F4_victoria");
            Finish(null);
        }
    }
}
