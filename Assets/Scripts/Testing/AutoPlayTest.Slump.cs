using System.Collections;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99.6 — Prueba de los DERRUMBES ("slump"): un montículo volado por la base, una
    ///  ladera, un túnel que deja medio mapa sin apoyo y una isla flotante, que no se mueve.
    /// </summary>
    public partial class AutoPlayTest
    {
        /// <summary>Entra en una partida local tranquila (sin cajas, viento ni prisas).</summary>
        private IEnumerator EnterCalmMatch(System.Action<NetworkTurnManager> got, GameMode game = GameMode.Normal, Weather weather = Weather.Despejado)
        {
            MatchRules.OverrideLocalTeams = 2;
            MatchRules.OverrideRatsPerTeam = 2;
            MatchRules.OverrideTurnSeconds = 600;
            MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideCrateChance = 0f;
            MatchRules.OverrideWeather = weather;
            MatchRules.Game = game;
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
            got(tm);
        }

        /// <summary>"lava": ¿choca una rata con algo que no se ve encima de las charcas? (suelo fantasma)</summary>
        private IEnumerator RunLava()
        {
            Log("Papel: SUELO FANTASMA SOBRE LA LAVA");
            NetworkTurnManager tm = null;
            yield return EnterCalmMatch(t => tm = t);
            if (finished) yield break;
            var gen = FindFirstObjectByType<TerrainGenerator>();
            int bad = 0, seen = 0;
            for (int k = 0; k < 14; k++)
            {
                TerrainFeatures050.TestForceAll = true;
                gen.GenerateWithSeed(1000 + k * 77);
                TerrainFeatures050.TestForceAll = false;
                yield return new WaitForSeconds(0.8f);
                foreach (var g in TerrainFeatures050.LavaGlow.ToArray())
                {
                    seen++;
                    foreach (var hit in Physics2D.RaycastAll(g + Vector2.up * 1.6f, Vector2.down, 1.55f))
                    {
                        if (hit.collider.isTrigger || hit.collider.GetComponentInParent<NetworkHealth>() != null) continue;
                        bool real = false;
                        for (int a = 0; a < 8; a++) real |= DestructibleTerrain.IsSolidAtWorld(hit.point + new Vector2(Mathf.Cos(a * 0.785f), Mathf.Sin(a * 0.785f)) * 0.08f);
                        if (real) continue;
                        bad++;
                        if (bad < 8) { Log($"  mapa {k}: {hit.collider.GetType().Name} '{hit.collider.name}' (padre '{hit.collider.transform.parent?.name}') a {hit.point.y - g.y:F2} u sobre la lava, en {hit.point}"); CameraFollow.Instance?.FocusOnImpact(g, 2f); yield return new WaitForSeconds(0.6f); yield return Capture($"V{bad:00}_fantasma"); }
                    }
                }
            }
            Check($"Lava → {bad} suelos fantasma en {seen} puntos", bad == 0 && seen > 0, "Lava: hay un suelo invisible encima");
            Finish(null);
        }

        private IEnumerator RunSlump()
        {
            void Regen() => FindFirstObjectByType<TerrainGenerator>().RegenerateSameSeed();   // también limpia lo anclado
            Log("Papel: DERRUMBES");
            MatchRules.OverrideCollapse = true;
            NetworkTurnManager tm = null;
            yield return EnterCalmMatch(t => tm = t);
            if (finished) yield break;
            var ndt = NetworkDestructibleTerrain.Instance;
            var terr = DestructibleTerrain.First;
            Vector2 min = terr.transform.position, size = terr.WorldSize;
            var fresh = DestructibleTerrain.TestSnapshot();

            Check($"Mapa recién hecho: {terr.TestLoose()} celdas sin apoyo", terr.TestLoose() == 0, "Derrumbes: el mapa se cae solo");

            IEnumerator Settle(string what)
            {
                float t0 = Time.realtimeSinceStartup;
                yield return null;
                yield return WaitFor(() => !ndt.CollapseBusy, 12f, what, fatal: false);
                yield return new WaitForSeconds(0.4f);
                Log($"{what}: {DestructibleTerrain.LastSlumpMoved} píxeles movidos ({DestructibleTerrain.LastSlumpFallen} caídos) · cálculo {DestructibleTerrain.LastSlumpMs:F1} ms, {DestructibleTerrain.LastSlumpSteps} pasos · {Time.realtimeSinceStartup - t0:F1} s");
            }

            DestructibleTerrain.SlumpMovedSum = 0;
            // ---- Montículo: torre de tierra con vetas; se vuela un lado de la base ----
            var air = new Color32(0, 0, 0, 0);
            Vector2 c = min + size * 0.5f;
            DestructibleTerrain.TestFillRectWorld(c + new Vector2(-9f, -3f), c + new Vector2(9f, 9f), air);
            DestructibleTerrain.TestFillRectWorld(c + new Vector2(-9f, -4f), c + new Vector2(9f, -2f), new Color32(96, 70, 44, 255));
            for (int i = 0; i < 12; i++)
            {
                float half = 3.2f - i * 0.12f;
                DestructibleTerrain.TestFillRectWorld(c + new Vector2(-half, -2f + i * 0.5f), c + new Vector2(half, -1.5f + i * 0.5f),
                    i == 11 ? new Color32(90, 150, 60, 255) : i % 2 == 0 ? new Color32(132, 94, 56, 255) : new Color32(112, 78, 46, 255), anchor: false);
            }
            yield return new WaitForSeconds(0.4f);
            CameraFollow.Instance?.FocusOnImpact(c, 9f);
            yield return new WaitForSeconds(0.8f);
            yield return Capture("D00_monticulo");
            tm.ServerBlast(c + new Vector2(-2.6f, -1f), 2.6f, 0, 0f);
            yield return new WaitForSeconds(0.45f);
            yield return Capture("D01_explota");
            yield return WaitFor(() => terr.Slumping, 3f, "que se derrumbe", fatal: false);
            yield return new WaitForSeconds(0.25f);
            yield return Capture("D02_cae");
            yield return new WaitForSeconds(0.25f);
            yield return Capture("D03_cae_mas");
            yield return Settle("Montículo");
            yield return Capture("D04_monton");
            Check($"Montículo → se derrumba ({DestructibleTerrain.SlumpMovedSum} píxeles)", DestructibleTerrain.SlumpMovedSum > 1000, "Derrumbes: el montículo no se cae");
            Check("Montículo → no queda nada sin apoyo", terr.TestLoose() == 0, "Derrumbes: queda tierra en el aire");

            // ---- El mismo golpe da el mismo resultado ----
            DestructibleTerrain.TestRestore(fresh);
            yield return new WaitForSeconds(0.3f);
            int h1 = 0, h2 = 0, m1 = 0;
            Vector2 at = c;
            for (int i = 0; i < 300 && !DestructibleTerrain.IsSolidAtWorld(at); i++) at.y -= 0.1f;
            for (int k = 0; k < 2; k++)
            {
                DestructibleTerrain.TestRestore(fresh);
                DestructibleTerrain.CarveAllAt(at + Vector2.down * 0.6f, 3f);
                terr.Collapse(at + Vector2.down * 0.6f, 3f, instant: k == 1);   // una viéndolo caer y otra de golpe
                m1 = DestructibleTerrain.LastSlumpMoved;
                if (k == 0) h1 = DestructibleTerrain.SolidHash(); else h2 = DestructibleTerrain.SolidHash();
            }
            Check($"Mismo golpe, mismo mapa: {h1} = {h2} ({m1} píxeles movidos)", h1 == h2, "Derrumbes: el resultado no es siempre el mismo (el online se separaría)");

            // ---- Laderas de verdad ----
            for (int k = 0; k < 2; k++)
            {
                Regen();
                Vector2 p = min + new Vector2(size.x * (k == 0 ? 0.3f : 0.68f), size.y);
                for (int i = 0; i < 400 && !DestructibleTerrain.IsSolidAtWorld(p); i++) p.y -= 0.1f;
                CameraFollow.Instance?.FocusOnImpact(p, 7f);
                yield return new WaitForSeconds(0.8f);
                tm.ServerBlast(p + Vector2.down * 1.2f, 3f, 0, 0f);
                yield return new WaitForSeconds(0.5f);
                yield return Capture($"D1{k}a_ladera");
                yield return Settle($"Ladera {k}");
                yield return Capture($"D1{k}b_ladera");
            }

            // ---- Isla flotante: se queda donde está aunque le den ----
            Regen();
            Vector2? isl = terr.TestIsland();
            if (isl.HasValue)
            {
                CameraFollow.Instance?.FocusOnImpact(isl.Value, 7f);
                yield return new WaitForSeconds(0.8f);
                yield return Capture("D20a_isla");
                DestructibleTerrain.CarveAllAt(isl.Value, 1.2f);   // el mismo agujero, sin derrumbe
                yield return new WaitForSeconds(0.8f);
                var before = terr.TestIslandPixels();
                ndt.QueueCollapseCheck(isl.Value, 1.2f);
                yield return Settle("Isla");
                int gone = terr.TestMissing(before);
                yield return Capture("D20b_isla");
                Check($"Isla flotante → le faltan {gone} de {before.Count} píxeles", gone == 0, "Derrumbes: la isla flotante se ha movido");
            }
            else Log("(este mapa no tiene islas flotantes)");

            // ---- Medio mapa sin apoyo: un túnel largo a media altura ----
            Regen();
            yield return new WaitForSeconds(0.3f);
            CameraFollow.Instance?.ToggleOverview();
            yield return new WaitForSeconds(1.4f);
            yield return Capture("D30_antes");
            DestructibleTerrain.SlumpFallenSum = 0;
            var path = new System.Collections.Generic.List<Vector2>();
            for (float x = size.x * 0.12f; x < size.x * 0.62f; x += 0.3f)
            {
                Vector2 q = min + new Vector2(x, size.y);
                for (int i = 0; i < 600 && !DestructibleTerrain.IsSolidAtWorld(q); i++) q.y -= 0.1f;
                path.Add(q + Vector2.down * 2.2f);
            }
            foreach (var q in path) DestructibleTerrain.DigAllAt(q, 0.95f);
            yield return new WaitForSeconds(0.3f);
            yield return Capture("D31_tunel");
            ndt.QueueCollapseCheck(path[path.Count / 2], 0f);
            float worst = 0f; int frames = 0; float tf = 0f;
            yield return WaitFor(() => { if (terr.Slumping) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); frames++; tf += Time.unscaledDeltaTime; } return terr.Slumping && Time.time - 0f > 0f && frames > 12; }, 6f, "que se hunda el túnel", fatal: false);
            yield return Capture("D32_se_hunde");
            yield return WaitFor(() => { worst = Mathf.Max(worst, Time.unscaledDeltaTime); frames++; tf += Time.unscaledDeltaTime; return !ndt.CollapseBusy; }, 8f, "que se pose", fatal: false);
            Log($"Túnel: {DestructibleTerrain.LastSlumpMoved} píxeles · cálculo {DestructibleTerrain.LastSlumpMs:F1} ms · {frames / Mathf.Max(0.01f, tf):F0} FPS mientras cae · peor fotograma {worst * 1000f:F0} ms (incluye capturas)");
            yield return new WaitForSeconds(0.6f);
            yield return Capture("D33_hundido");
            Check($"Túnel largo → el techo se hunde ({DestructibleTerrain.SlumpFallenSum} píxeles)", DestructibleTerrain.SlumpFallenSum > 5000, "Derrumbes: el techo del túnel se queda flotando");
            Check($"Lava en el aire: {terr.TestFloatingLava()} píxeles", terr.TestFloatingLava() < 20, "Derrumbes: la lava se queda flotando");
            Finish(null);
        }
    }
}
