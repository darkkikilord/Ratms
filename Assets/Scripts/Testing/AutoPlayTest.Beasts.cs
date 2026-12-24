using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using Beast = Ratms.Networking.NetworkTurnManager.Beast;

namespace Ratms.Testing
{
    /// <summary>1.0 — papel "bichos": el gato, el del fondo, la gaviota y el Caracolón en una partida local.</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunBeasts()
        {
            Log("Papel: BICHOS ENORMES (1.0)");
            MatchRules.OverrideLocalTeams = 2; MatchRules.OverrideRatsPerTeam = 3; MatchRules.OverrideTurnSeconds = 60;
            MatchRules.OverrideSuddenDeathSeconds = 0f; MatchRules.OverrideCrateChance = 0f; MatchRules.OverrideMapEvents = false; MatchRules.OverrideBarrels = 0;
            MatchRules.OverrideDeathBlast = false; MatchRules.Game = GameMode.Normal;
            NetworkTurnManager.TestSnail = true;
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 20f, "el menú principal");
            yield return new WaitForSeconds(1.5f);
            mm.OnPlay(); yield return new WaitForSeconds(0.4f); mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null, 30f, "entrar en la partida");
            yield return WaitFor(() => tm != null && tm.CurrentRatId.Value != ulong.MaxValue, 20f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);
            var cam = CameraFollow.Instance; var land = DestructibleTerrain.First;
            NetworkPlayerMovement[] Alive() => NetworkPlayerMovement.All.Where(m => m != null && m.IsSpawned && !m.IsTestDummy && !m.Health.IsDead.Value).ToArray();
            void Put(NetworkPlayerMovement m, Vector2 at) { var b = m.GetComponent<Rigidbody2D>(); b.position = at; m.transform.position = at; b.linearVelocity = Vector2.zero; m.BeginKnockbackFlight(0.05f); }
            IEnumerator NextTurn()
            {
                ulong id = tm.CurrentRatId.Value; tm.EndTurnServerRpc();
                yield return WaitFor(() => tm.CurrentRatId.Value != id, 5f, "que acabe el turno");
            }
            float WaterY() => WaterDeathZone.Current != null ? WaterDeathZone.Current.SurfaceY : -99f;
            IEnumerator TurnStarts() { yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue, 25f, "el turno siguiente"); }

            // ---- el Caracolón ----
            Log("---- Caracolón ----");
            yield return WaitFor(() => SnailView.Current != null, 5f, "el caracol");
            var snail = SnailView.Current;
            var rider = Alive()[0];
            // El tramo más llano del mapa y sin ratas
            float lx = land.transform.position.x, flat = lx + 30f, rough = 99f;
            for (float x = lx + 6f; x < lx + land.WorldSize.x - 6f; x += 1f)
            {
                float lo = 99f, hi = -99f; for (float d = -2.5f; d <= 4.5f; d += 0.5f) { float g = Weather050.GroundBelow(x + d, land); lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); }
                float w = hi - lo + (Alive().Any(m => Mathf.Abs(m.transform.position.x - x) < 5f) ? 3f : 0f) + (lo < WaterY() + 1f ? 9f : 0f);
                if (w < rough) { rough = w; flat = x; }
            }
            Log($"(caracol en x={flat:0.0}, desnivel {rough:0.00})");
            snail.TestPlace(flat);
            yield return new WaitForSeconds(1.5f);
            float s0 = snail.Position.x;
            Put(rider, snail.Position + new Vector2(0f, 3.4f));
            yield return new WaitForSeconds(1.5f);
            float r0 = rider.transform.position.x, x0 = snail.Position.x; int hp0 = rider.Health.CurrentHealth.Value;
            cam.FocusOnImpact(snail.Position + Vector2.up * 1.5f, 6f);
            yield return new WaitForSeconds(4f);
            yield return Capture("B1_caracol");
            float rode = rider.transform.position.x - r0, went = snail.Position.x - x0;
            Check($"Montada en el caracol: él avanza {went:0.00} u y ella {rode:0.00} u · encima: {snail.Under(rider.transform.position)} · pierde {hp0 - rider.Health.CurrentHealth.Value} de vida",
                  went > 0.25f && Mathf.Abs(rode - went) < 0.2f && snail.Under(rider.transform.position), "Caracol: no lleva a la rata");
            var block = Alive()[1];
            Put(block, snail.Position + new Vector2(2.4f, 1.2f));
            yield return new WaitForSeconds(1f);
            float b0 = snail.Position.x, bx = block.transform.position.x; yield return new WaitForSeconds(2f);
            bool front = block.Health.BodyCenter.x - snail.Position.x < 3.1f && Mathf.Abs(block.Health.BodyCenter.y - snail.Position.y - 0.4f) < 1f;
            if (front) Check($"Con una rata delante: avanza {snail.Position.x - b0:0.00} u y a ella la mueve {block.transform.position.x - bx:0.00} u", snail.Position.x - b0 < 0.05f && Mathf.Abs(block.transform.position.x - bx) < 0.05f, "Caracol: empuja a la de delante");
            else Log("(la rata de delante ha rodado cuesta abajo: no se mide)");
            tm.ServerBlast(snail.Position + new Vector2(-2.6f, 0.6f), 1f, 1, 1f);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("B2_caracol_escondido");
            Check($"Explosión al lado → se esconde: {snail.Hiding} · baba: {snail.SlimeCount}", snail.Hiding, "Caracol: no se asusta");

            // ---- el gato ----
            Log("---- Gato ----");
            foreach (var m in Alive()) m.Health.HealServer(300);
            tm.TestBeast = Beast.Cat; int done = tm.BeastsDone;
            yield return NextTurn(); yield return TurnStarts();
            yield return new WaitForSeconds(3f);
            yield return Capture("B3_gato_mira");
            var before = Alive().ToDictionary(m => m, m => m.Health.CurrentHealth.Value);
            yield return NextTurn();
            yield return new WaitForSeconds(0.9f); yield return Capture("B4_gato_sombra");
            yield return WaitFor(() => tm.BeastsDone > done, 3f, "la zarpa");
            yield return new WaitForSeconds(0.55f); yield return Capture("B5_gato_zarpa");
            yield return new WaitForSeconds(1.8f);
            var hurt = before.Where(kv => kv.Key != null && kv.Value - kv.Key.Health.CurrentHealth.Value > 0).Select(kv => kv.Value - kv.Key.Health.CurrentHealth.Value).ToList();
            Check($"Zarpazo → {hurt.Count} ratas, daños {string.Join(", ", hurt)}", hurt.Count >= 1 && hurt[0] < 80, "Gato: no acierta o pega demasiado");
            yield return TurnStarts();

            // ---- la gaviota ----
            Log("---- Gaviota ----");
            var prey = Alive().OrderByDescending(m => m.transform.position.y).First(m => m.NetworkObjectId != tm.CurrentRatId.Value);
            tm.TestBeast = Beast.Gull;
            yield return NextTurn(); yield return TurnStarts();
            tm.TestBeastVictim = prey.NetworkObjectId;
            float gx = prey.transform.position.x; int gh = prey.Health.CurrentHealth.Value;
            yield return NextTurn();
            yield return new WaitForSeconds(BeastFx.GullPick + 0.9f);
            bool up = prey.Carried; yield return Capture("B6_gaviota");
            yield return new WaitForSeconds(BeastFx.GullFlight + 1.4f);
            float trip = Mathf.Abs(prey.transform.position.x - gx);
            Check($"Gaviota → la lleva: {up} · {trip:0.0} u · pierde {gh - prey.Health.CurrentHealth.Value} de vida · acaba en tierra: {!DestructibleTerrain.IsSolidAtWorld(prey.Health.BodyCenter)}", up && trip > 6f, "Gaviota: no se la lleva");
            yield return Capture("B7_gaviota_suelta");
            yield return TurnStarts();

            // ---- el del fondo ----
            Log("---- El del fondo ----");
            var sea = WaterDeathZone.Current;
            if (sea == null) Log("(este mapa no tiene mar)");
            else
            {
                // Una rata en una balda pegada al agua, en el borde del mapa
                var fish = Alive().First(m => m.NetworkObjectId != tm.CurrentRatId.Value);
                tm.TestBeast = Beast.Tentacle;
                yield return NextTurn(); yield return TurnStarts();
                if (fish.NetworkObjectId == tm.CurrentRatId.Value) fish = Alive().First(m => m != fish);
                float ex = land.transform.position.x + land.WorldSize.x - 1.2f;
                float wy = sea.SurfaceY;
                DestructibleTerrain.CarveAllAt(new Vector2(ex, wy + 3.4f), 2.6f);
                DestructibleTerrain.TestFillRectWorld(new Vector2(ex - 2.2f, wy + 0.5f), new Vector2(ex + 0.9f, wy + 1.1f), new Color32(120, 80, 50, 255), anchor: true);
                yield return new WaitForSeconds(0.3f);
                Put(fish, new Vector2(ex - 0.2f, wy + 1.9f));
                yield return new WaitForSeconds(1f);
                tm.TestBeastVictim = fish.NetworkObjectId;
                yield return NextTurn();
                yield return new WaitForSeconds(1f); yield return Capture("B8_tentaculo_tantea");
                yield return new WaitForSeconds(BeastFx.GrabAt - 0.4f); bool held = fish != null && fish.Carried; yield return Capture("B9_tentaculo_agarra");
                yield return new WaitForSeconds(BeastFx.DragSeconds + 1.2f);
                bool dead = fish == null || !fish.IsSpawned || fish.Health.IsDead.Value;
                Check($"Tentáculo → la agarra: {held} · se ahoga: {dead}", held && dead, "Tentáculo: no agarra o no la hunde");
            }
            Check($"Bichos que han salido: {tm.BeastsDone} · dibujados: {BeastFx.Played}", tm.BeastsDone >= 3 && BeastFx.Played == tm.BeastsDone, "Bichos: alguno no sale");

            // Los sonidos, para mirarlos fuera
            foreach (var who in new[] { "gato", "gaviota", "caracol", "fondo" }) SaveWav(System.IO.Path.Combine(outDir, "bicho_" + who + ".wav"), BeastArt.Render(who), 22050);
            Finish(null);
        }
    }
}
