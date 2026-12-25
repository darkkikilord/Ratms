using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.UI;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>1.0 — papel "historia": bandera, frases, motes, veteranas, caras del marcador, fantasmas, votación, periódico y postal.</summary>
    public partial class AutoPlayTest
    {
        private static void FakeTeam(int preset)
        {
            TeamFlag.TestFlag = TeamFlag.Preset(preset);
            TeamFlag.TestLines = new[] { "Decidle a mi queso que lo quería", "¡Esto por la abuela!", "Era un tiro de aviso" };
        }

        /// <summary>Online: ¿ha llegado la bandera y las frases del otro equipo?</summary>
        private void CheckExtras(int otherTeam, int preset)
        {
            var hung = NetworkTurnManager.Instance.TestHangList(); Log("COLGADOS " + hung.Count + ": " + string.Join(" · ", hung.Select(h => $"{h.kind} {h.top.x:0.0},{h.top.y:0.0}")));   // tienen que salir iguales en los dos PCs
            bool flag = TeamFlag.HasTeam(otherTeam) && TeamFlag.Of(otherTeam).SequenceEqual(TeamFlag.Preset(preset));
            Check($"Bandera del otro: {flag} · su frase: «{TeamFlag.Line(otherTeam, TeamFlag.Death)}» · clavadas: {FlagPoles.Count}", flag && TeamFlag.Line(otherTeam, TeamFlag.Death).Length > 5 && FlagPoles.Count == 2, "Bandera o frases: no llegan al otro PC");
        }

        private IEnumerator RunStory()
        {
            Log("Papel: FANTASMAS E HISTORIA (1.0)");
            MatchRules.OverrideLocalTeams = 3; MatchRules.OverrideRatsPerTeam = 3; MatchRules.OverrideTurnSeconds = 600;
            MatchRules.OverrideSuddenDeathSeconds = 0f; MatchRules.OverrideCrateChance = 0f; MatchRules.OverrideMapEvents = false; MatchRules.OverrideBarrels = 0;
            MatchRules.OverrideDeathBlast = false; MatchRules.OverrideMutilations = true; MatchRules.Game = GameMode.Normal; NetworkTurnManager.TestSnail = false;
            FakeTeam(0); Veterans.TestPut(0, 6, Veterans.Scar | Veterans.Stitch | 3, Motes.Manca); Veterans.TestPut(1, 21, Veterans.Scar | Veterans.Patch | Veterans.Notch | Veterans.Tags | 6, Motes.TresVidas);

            // ---- pantallas del menú ----
            MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<MainMenuController>()) != null, 20f, "el menú");
            yield return new WaitForSeconds(1.5f);
            var te = new GameObject("prueba_equipo").AddComponent<TeamEditor>(); yield return new WaitForSeconds(0.8f); yield return Capture("H00_mi_equipo");
            var fs = te.gameObject.AddComponent<FlagStudio>(); te.enabled = false; yield return new WaitForSeconds(0.6f); yield return Capture("H01_bandera"); Destroy(te.gameObject);
            for (int i = 0; i < TeamFlag.Presets; i++) { var back = TeamFlag.Unpack(TeamFlag.Pack(TeamFlag.Preset(i))); if (!back.SequenceEqual(TeamFlag.Preset(i))) Problem("Bandera: se estropea al empaquetar"); }
            yield return new WaitForSeconds(0.3f);

            mm.OnPlay(); yield return new WaitForSeconds(0.4f); mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null, 30f, "entrar en la partida");
            yield return WaitFor(() => tm != null && tm.CurrentRatId.Value != ulong.MaxValue, 20f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(2f);
            var land = DestructibleTerrain.First; float lx = land.transform.position.x, lw = land.WorldSize.x;
            void Put(NetworkPlayerMovement m, Vector2 at) { var b = m.GetComponent<Rigidbody2D>(); b.position = at; m.transform.position = at; b.linearVelocity = Vector2.zero; m.TestResetFallTracking(); }
            float x0 = lx + lw * 0.5f - 7f, y0 = -99f; for (float d = -1f; d < 15f; d += 0.3f) y0 = Mathf.Max(y0, Weather050.GroundBelow(x0 + d, land));
            for (float d = -0.5f; d < 15f; d += 0.7f) DestructibleTerrain.CarveAllAt(new Vector2(x0 + d, y0 + 1.4f), 1f);
            DestructibleTerrain.TestFillRectWorld(new Vector2(x0 - 1f, y0 - 0.1f), new Vector2(x0 + 15f, y0 + 0.4f), new Color32(150, 118, 84, 255), anchor: true); yield return new WaitForSeconds(0.4f);

            // ---- veteranas, bandera y caras ----
            var mine = NetworkPlayerMovement.All.Where(m => m != null && m.TeamIndex.Value == 0).OrderBy(m => m.NetworkObjectId).ToList();
            Check($"Veteranas → {string.Join(" · ", mine.Select(m => m.FullName + " [" + (m.Health.SewnNet.Value >> 48) + "]"))}", mine[0].FullName.EndsWith("la Manca") && mine[1].Health.SewnNet.Value >> 48 != 0 && mine[2].ProfileSlot.Value == 3, "Veteranas: no llevan sus marcas");
            Check($"Banderas clavadas: {FlagPoles.Count} · frase del equipo 0: «{TeamFlag.Line(0, 0)}» · del 1: «{TeamFlag.Line(1, 0)}»", FlagPoles.Count == 3 && TeamFlag.Line(0, 0).Length > 0 && TeamFlag.Line(1, 0).Length == 0, "Banderas: no salen");
            Put(mine[0], new Vector2(x0 + 3f, y0 + 0.6f)); Put(mine[1], new Vector2(x0 + 4.6f, y0 + 0.6f)); yield return new WaitForSeconds(1f);
            yield return CloseupWithColliders(mine[0], "H02_veteranas", size: 1.7f, overlay: false);
            if (FlagPoles.PosOf(0) is Vector2 fp) { mine[2].transform.position = fp + new Vector2(0.9f, 0.6f); Put(mine[2], fp + new Vector2(0.9f, 0.6f)); yield return new WaitForSeconds(0.8f); yield return CloseupWithColliders(mine[2], "H03_bandera_clavada", size: 1.8f, overlay: false); }
            yield return new WaitForSeconds(0.4f); yield return Capture("H04_marcador");
            Check($"Marcador → {TurnHUD.TestFaces.faces} caras, {TurnHUD.TestFaces.crosses} cruces", TurnHUD.TestFaces.faces == 9 && TurnHUD.TestFaces.crosses == 0, "Marcador: no salen las caras");

            // ---- motes ----
            var foe = NetworkPlayerMovement.All.Where(m => m != null && m.TeamIndex.Value == 1).OrderByDescending(m => m.Health.CurrentHealth.Value).First();
            Put(foe, new Vector2(x0 + 8f, y0 + 0.6f)); yield return new WaitForSeconds(0.6f); string before = foe.FullName; Vector2 b0 = foe.Health.BodyCenter;
            foe.Health.InjureServer(NetworkHealth.ZoneLegs); yield return new WaitForSeconds(0.7f); yield return Capture("H05_mote");
            Check($"Mote → {before} pasa a ser {foe.FullName} (patas perdidas: {foe.Health.LegsLost})", foe.MoteNet.Value == Motes.Coja, "Motes: perder una pata no da mote");

            // ---- fallar ----
            yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 10f, "turno", fatal: false);
            for (int i = 0; i < 20 && NetworkTurnManager.TestMisses == 0; i++)   // sale el 60 % de las veces
            {
                yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 12f, "turno", fatal: false);
                if (tm.CurrentTeam.Value == 0) { tm.TestStoryMiss(); }
                tm.TestEndTurnServer(); yield return new WaitForSeconds(0.6f); if (NetworkTurnManager.TestMisses > 0) yield return Capture("H06_fallo");
            }
            Check($"Frase al fallar: {NetworkTurnManager.TestMisses}", NetworkTurnManager.TestMisses > 0, "Frases: al fallar no dice nada");

            // ---- fantasma: susto, soplido y voto ----
            yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 12f, "turno", fatal: false);
            NetworkTurnManager.TestGhostAnyMode = true; var cur = tm.CurrentRat; Put(cur, new Vector2(x0 + 3f, y0 + 0.6f)); yield return new WaitForSeconds(0.8f);
            GhostLife.TestMouse = cur.Health.BodyCenter + new Vector2(1.6f, 1.2f); yield return new WaitForSeconds(3f); yield return Capture("H07_fantasma");
            float aim = cur.AimDegrees; GhostLife.Act(); yield return new WaitForSeconds(0.35f); yield return Capture("H08_susto");
            Check($"Fantasma: {GhostLife.Mine} · {NetworkTurnManager.TestGhost} · puntería {aim:0} → {cur.AimDegrees:0}", GhostLife.Mine && NetworkTurnManager.TestGhost == "susto" && Mathf.Abs(cur.AimDegrees - aim) > 5f, "Fantasma: el susto no hace nada");
            NetworkTurnManager.TestGhost = ""; GhostLife.Act(); yield return new WaitForSeconds(0.3f);
            Check($"Segundo intento en la misma ronda: «{NetworkTurnManager.TestGhost}»", NetworkTurnManager.TestGhost == "", "Fantasma: puede actuar más de una vez por ronda");
            GhostLife.Vote(1); yield return new WaitForSeconds(0.4f); yield return Capture("H09_voto");
            int round = tm.Round; for (int i = 0; i < 5 && NetworkTurnManager.TestVoted == null; i++) { tm.TestEndTurnServer(); yield return new WaitForSeconds(1f); yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 12f, "turno", fatal: false); }
            yield return new WaitForSeconds(1f); yield return Capture("H10_votado");
            Check($"Votación → ronda {round} a {tm.Round} · {NetworkTurnManager.TestVoted} · tiempo: {WeatherFx.Current}", NetworkTurnManager.TestVoted == Weather.Nieve && WeatherFx.Current == Weather.Nieve, "Votación: no cambia el tiempo");
            // soplar una granada en el aire
            cur = tm.CurrentRat; Put(cur, new Vector2(x0 + 2f, y0 + 0.6f)); tm.TestGiveAmmo(cur.TeamIndex.Value, W.Grenade, 3); yield return new WaitForSeconds(0.6f);
            GhostLife.TestMouse = new Vector2(x0 + 5f, y0 + 3f); yield return new WaitForSeconds(2f);
            cur.GetComponentInChildren<WeaponsMenuUI>().SelectedIndexNet.Value = (int)W.Grenade; cur.TestFace(true); cur.TestSetAim(48f); yield return new WaitForSeconds(0.4f);
            cur.TestPressFire(); yield return new WaitForSeconds(0.55f); cur.TestReleaseFire(); string air = "nada";
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                var fly = NetworkTurnManager.FlyingNear(GhostLife.MyPos); if (fly.Count > 0) { var v = fly[0].linearVelocity; GhostLife.TestMouse = GhostLife.MyPos + Vector2.left * 3f; yield return null; GhostLife.Act(); yield return new WaitForSeconds(0.12f); air = fly[0] != null ? $"{v.x:0.0} → {fly[0].linearVelocity.x:0.0}" : "ya no está"; yield return Capture("H11_soplido"); break; }
                yield return null;
            }
            Check($"Soplido: {NetworkTurnManager.TestGhost} · la granada cambia de {air} u/s", NetworkTurnManager.TestGhost.StartsWith("sopla"), "Fantasma: no sopla la granada");
            NetworkTurnManager.TestGhostAnyMode = false; GhostLife.TestMouse = null; yield return new WaitForSeconds(3f);

            // ---- últimas palabras, cruz y periódico ----
            var die = mine[2]; Put(die, new Vector2(x0 + 6f, y0 + 0.6f)); yield return new WaitForSeconds(0.8f);
            die.Health.ApplyDamageServer(500, die.Health.BodyCenter, DamageType.Explosion, die.Health.BodyCenter + Vector2.right);
            yield return WaitFor(() => GhostLife.TestLastWords.Length > 0, 14f, "las últimas palabras", fatal: false); yield return new WaitForSeconds(0.4f); yield return Capture("H12_ultimas_palabras");
            Check($"Últimas palabras: «{GhostLife.TestLastWords}» · cruces: {TurnHUD.TestFaces.crosses}", GhostLife.TestLastWords.Length > 0 && TurnHUD.TestFaces.crosses == 1, "Últimas palabras: no las dice");
            // el de mi equipo acaba con los demás
            foreach (var m in NetworkPlayerMovement.All.ToList()) if (m != null && m.TeamIndex.Value != 0 && !m.Health.IsDead.Value) { m.Health.ApplyDamageServer(900, m.Health.BodyCenter, m.TeamIndex.Value == 1 ? DamageType.Fire : DamageType.Fall, m.Health.BodyCenter + Vector2.right); yield return new WaitForSeconds(0.5f); }
            yield return WaitFor(() => tm.GameEnded.Value, 40f, "el final", fatal: false); yield return WaitFor(() => FindFirstObjectByType<VictoryOverlay>() != null, 20f, "el cartel", fatal: false); yield return new WaitForSeconds(3f); yield return Capture("H13_cartel");
            var st = Newspaper.TestState; Newspaper.Open(1, 0); yield return new WaitForSeconds(1f); yield return Capture("H14_queso_diario"); Newspaper.Save(); yield return new WaitForSeconds(1f); string p1 = Newspaper.TestSaved;
            Newspaper.Open(2, 0); yield return new WaitForSeconds(1.6f); yield return Capture("H15_postal"); Newspaper.Save(); yield return new WaitForSeconds(1f); string p2 = Newspaper.TestSaved; Newspaper.Close();
            Check($"Queso Diario: {st.deaths} muertas · «{st.head}» · foto {st.photo} · guardados: {System.IO.File.Exists(p1 ?? "")} {System.IO.File.Exists(p2 ?? "")}", st.deaths == 7 && st.photo && System.IO.File.Exists(p1 ?? "") && System.IO.File.Exists(p2 ?? ""), "Queso Diario o postal: fallan");
            foreach (var p in new[] { p1, p2 }) if (System.IO.File.Exists(p ?? "")) System.IO.File.Copy(p, System.IO.Path.Combine(outDir, "H16_" + System.IO.Path.GetFileName(p)), true);
            var v0 = Veterans.Of(0); var v2 = Veterans.Of(2);
            Check($"Al acabar: la viva lleva {v0.lived} partidas ({v0.marks}) · la muerta, {v2.lived}", v0.lived == 7 && v2.lived == 0, "Veteranas: no se apunta el final");
            Finish(null);
        }
    }
}
