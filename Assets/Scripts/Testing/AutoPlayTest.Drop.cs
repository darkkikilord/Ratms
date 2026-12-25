using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.UI;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>1.0 — papel "paracaidas": el editor de mapas, sus códigos, una partida en el mapa dibujado y la entrada en paracaídas.</summary>
    public partial class AutoPlayTest
    {
        /// <summary>Huella del terreno: si sale igual en dos PCs, tienen el mismo mapa.</summary>
        private static string LandHash()
        {
            var t = DestructibleTerrain.First; if (t == null) return "sin mapa"; int h = 17, n = 0; Vector2 o = t.transform.position;
            for (float y = 0.25f; y < t.WorldSize.y; y += 0.25f) for (float x = 0.25f; x < t.WorldSize.x; x += 0.25f) { bool s = DestructibleTerrain.IsSolidAtWorld(o + new Vector2(x, y)); if (s) n++; h = unchecked(h * 31 + (s ? 1 : 0)); }
            return $"{h:X8}/{n}";
        }

        /// <summary>Online: ¿mismo mapa dibujado en los dos PCs, y cada uno suelta a la suya?</summary>
        private IEnumerator WatchDrop(string who)
        {
            DropPlane.TestJumps = new[] { 0.35f }; float t0 = Time.realtimeSinceStartup;
            while (DropPlane.All.Count < 1 && Time.realtimeSinceStartup - t0 < 40f) yield return null;
            Log($"MAPA ({who}) {TerrainGenerator.MatchShape} {LandHash()}"); int planes = DropPlane.All.Count, falling = 0; bool shot = false; t0 = Time.realtimeSinceStartup;
            var tm = NetworkTurnManager.Instance;
            while (tm != null && tm.CurrentRatId.Value == ulong.MaxValue && Time.realtimeSinceStartup - t0 < 40f)
            {
                int n = NetworkPlayerMovement.All.Count(m => m != null && m.Drop.Value >= 2); falling = Mathf.Max(falling, n);
                if (n > 0 && !shot) { shot = true; StartCoroutine(CaptureLater($"R05_{who}_paracaidas", 0.7f)); }
                yield return null;
            }
            int bad = NetworkPlayerMovement.All.Count(m => m != null && (m.Drop.Value != 0 || m.Health.IsDead.Value));
            Check($"Paracaídas online ({who}) → avionetas {planes} · a la vez en el aire {falling} · mal: {bad} · en {string.Join(" / ", NetworkPlayerMovement.All.Where(m => m != null).OrderBy(m => m.NetworkObjectId).Select(m => m.transform.position.x.ToString("0.0")))}",
                  TerrainGenerator.MatchShape == MapShape.Dibujado && planes == 1 && falling >= 1 && bad == 0, $"Paracaídas online: falla en el {who}");
        }

        private IEnumerator RunDrop()
        {
            Log("Papel: MAPA DIBUJADO Y PARACAÍDAS (1.0)");
            MatchRules.OverrideLocalTeams = 3; MatchRules.OverrideRatsPerTeam = 3; MatchRules.OverrideTurnSeconds = 600; MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideCrateChance = 0f; MatchRules.OverrideBarrels = 0; MatchRules.Game = GameMode.Normal; NetworkTurnManager.TestSnail = false;
            MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<MainMenuController>()) != null, 20f, "el menú");
            yield return new WaitForSeconds(1.2f);
            int shape0 = MatchRules.MapShapeSetting;
            mm.OnPlay(); yield return new WaitForSeconds(0.6f); yield return Capture("P00_reglas");

            // ---- el editor ----
            MapStudio.Open(); yield return new WaitForSeconds(0.6f); yield return Capture("P01_editor_calavera");
            var skull = (bool[])MapStudio.TestMap.Clone();
            MapStudio.TestTool(false, true, 1); MapStudio.TestStroke(new Vector2Int(4, 50), new Vector2Int(20, 56)); MapStudio.TestTool(true, false, 2); MapStudio.TestStroke(new Vector2Int(64, 30), new Vector2Int(64, 50));
            var m = MapStudio.TestMap; yield return new WaitForSeconds(0.3f); yield return Capture("P02_editor_pintado");
            bool mirror = m[50 * DrawnMap.W + 5] && m[50 * DrawnMap.W + DrawnMap.W - 6], hole = !m[40 * DrawnMap.W + 64];
            string code = DrawnMap.Pack(m); var again = DrawnMap.Unpack(" " + code.Insert(20, "\n") + " ");
            Check($"Editor → espejo {mirror} · goma {hole} · código de {code.Length} letras, vuelve igual: {again != null && again.SequenceEqual(m)}", mirror && hole && again != null && again.SequenceEqual(m), "Editor de mapas: el pincel o el código no van");
            var rnd = new System.Random(5); var noise = new bool[DrawnMap.W * DrawnMap.H]; for (int i = 0; i < noise.Length; i++) noise[i] = rnd.Next(2) == 0;
            int worst = DrawnMap.Pack(noise).Length; string[] junk = { null, "", "hola", "RATMAP1-", "RATMAP1-????", "RATMAP1-" + new string('A', 400), code.Substring(0, code.Length / 2), new string('x', 9000), "RATMAP1-7cEBDQAAAMKg909tDwcU" };
            int fooled = junk.Count(j => DrawnMap.Unpack(j) != null);
            Check($"Códigos → el más largo posible: {worst} letras · basura aceptada: {fooled}", worst < 4000 && fooled == 0, "Editor de mapas: traga códigos malos o no caben por la red");
            Check($"Mapa vacío no se puede jugar: {!DrawnMap.Playable(new bool[noise.Length])} · lleno: {!DrawnMap.Playable(Enumerable.Repeat(true, noise.Length).ToArray())}", !DrawnMap.Playable(new bool[noise.Length]) && DrawnMap.Playable(skull), "Editor: deja jugar sin suelo");
            foreach (var s in new[] { MapShape.Montana, MapShape.Cielo, MapShape.Laberinto }) if (!DrawnMap.Playable(DrawnMap.From(s, 77))) Problem($"Editor: {s} reducida se queda sin suelo");
            MapStudio.TestMap = DrawnMap.From(MapShape.Cavernas, 77); yield return new WaitForSeconds(0.3f); yield return Capture("P03_editor_cavernas");
            MapStudio.TestMap = m; MapStudio.TestClose(true); yield return new WaitForSeconds(0.3f);
            Check($"Elegido: «{MatchRules.MapShapeName(MatchRules.MapShapeSetting)}» · guardado igual: {DrawnMap.Load(DrawnMap.Selected).SequenceEqual(m)}", MatchRules.MapShapeSetting == MatchRules.MapShapeDrawn && DrawnMap.Load(DrawnMap.Selected).SequenceEqual(m), "Editor: no guarda o no elige el mapa");
            yield return Capture("P04_reglas_el_tuyo"); MatchRules.MapShapeSetting = shape0;   // lo del jugador, como estaba

            // ---- la partida ----
            MatchRules.OverrideMapShape = MapShape.Dibujado; MatchRules.OverrideParachute = true;
            DropPlane.TestJumps = new[] { 0.22f, 0.235f, 0.25f, 0.42f, 0.44f, 0.46f, 0.6f, 0.68f, 0.72f };   // de tres en tres: una de cada equipo
            mm.StartLocalMatch(); NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null, 30f, "entrar en la partida");
            yield return WaitFor(() => tm != null && tm.DropOn.Value && DropPlane.All.Count > 0, 20f, "la avioneta"); if (finished) yield break;
            Log($"Mapa {LandHash()} · sin apoyo recién hecho: {DestructibleTerrain.First.TestLoose()}");
            float steered = 0f; int together = 0; float t1 = Time.time;
            yield return WaitFor(() => DropPlane.All.Any(p => p.K > 0.12f), 20f, "que el carguero entre"); if (finished) yield break;
            int shown = NetworkPlayerMovement.All.Count(m => m != null && m.DropInside && m.GetComponentsInChildren<SpriteRenderer>().Any(q => q.enabled && !q.forceRenderingOff));
            Check($"Un avión para todos: {DropPlane.All.Count} · dentro {DropPlane.All[0].Waiting} · se ven desde fuera {shown}", DropPlane.All.Count == 1 && DropPlane.All[0].Waiting == 9 && shown == 0, "Paracaídas: más de un avión o ratas a la vista");
            yield return Capture("P10_carguero");
            yield return WaitFor(() => DropPlane.Steering != null && DropPlane.Steering.Drop.Value == 3, 10f, "el primer salto", fatal: false);
            var r0 = DropPlane.Steering;
            if (r0 == null) Problem("Paracaídas: nadie salta");
            else
            {
                float x0 = r0.transform.position.x; yield return new WaitForSeconds(0.35f); yield return Capture("P11_a_plomo");
                // El mando pasa a la que acaba de saltar: se mide a quien lo tenga en cada momento
                for (float left = 0.6f; left > 0f; left -= Time.deltaTime)
                {
                    var now = DropPlane.Steering; if (now != null) { if (now != r0) { if (r0 != null) r0.TestInputX = null; r0 = now; x0 = now.transform.position.x; } now.TestInputX = 1f; }
                    yield return null; if (r0 != null) { float d = r0.transform.position.x - x0; x0 = r0.transform.position.x; steered += Mathf.Abs(d); }
                }
                if (r0 != null) r0.TestInputX = null;
                var teamsUp = new System.Collections.Generic.HashSet<int>(); bool lona = false; float t2 = Time.time;
                while (Time.time - t2 < 14f && tm.CurrentRatId.Value == ulong.MaxValue)
                {
                    int air = 0; foreach (var q in NetworkPlayerMovement.All) if (q != null && q.Drop.Value >= 2) { air++; teamsUp.Add(q.TeamIndex.Value); }
                    together = Mathf.Max(together, air);
                    if (!lona && NetworkPlayerMovement.All.Count(q => q != null && q.Drop.Value == 2) >= 2) { lona = true; yield return new WaitForSeconds(0.4f); yield return Capture("P12_lonas"); }
                    yield return null;
                }
                Check($"Saltan a la vez: {together} en el aire · equipos {teamsUp.Count}", together >= 3 && teamsUp.Count == 3, "Paracaídas: siguen haciendo cola");
            }
            yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue, 40f, "el primer turno tras caer"); if (finished) yield break;
            Log($"Entrada entera: {Time.time - t1:0.0} s"); DropPlane.TestJumps = null; yield return new WaitForSeconds(1.2f); yield return Capture("P20_primer_turno");
            int ghosts = NetworkPlayerMovement.All.Count(m => m != null && m.GetComponentsInChildren<Renderer>().Any(q => q.forceRenderingOff)); if (ghosts > 0) Problem($"Paracaídas: {ghosts} ratas se quedan invisibles");
            var rats = NetworkPlayerMovement.All.Where(r => r != null && r.IsSpawned && !r.IsTestDummy).ToList(); int dead = rats.Count(r => r.Health.IsDead.Value), hurt = rats.Count(r => r.Health.CurrentHealth.Value < r.Health.MaxHealth), hanging = rats.Count(r => r.Drop.Value != 0), buried = rats.Count(r => DestructibleTerrain.IsSolidAtWorld(r.Health.BodyCenter)), wet = rats.Count(r => r.Health.FeetY < WaterDeathZone.Current.SurfaceY);
            Check($"Caídas → {rats.Count} ratas · muertas {dead} · heridas {hurt} · colgando {hanging} · enterradas {buried} · en el agua {wet} · guiada {steered:0.0} u · ráfagas {rats.Sum(r => r.TestGusts)} · banderas {FlagPoles.Count}", rats.Count == 9 && dead + hurt + hanging + buried + wet == 0 && steered > 1f && FlagPoles.Count == 3, "Paracaídas: alguna rata no aterriza bien");
            var turn = tm.CurrentRat; float tx = turn.transform.position.x; turn.TestInputX = 1f; yield return new WaitForSeconds(0.8f); turn.TestInputX = -1f; float far = Mathf.Abs(turn.transform.position.x - tx); yield return new WaitForSeconds(0.8f); turn.TestInputX = null;
            Check($"Después se mueve: {Mathf.Max(far, Mathf.Abs(turn.transform.position.x - tx)):0.0} u", Mathf.Max(far, Mathf.Abs(turn.transform.position.x - tx)) > 0.3f, "Paracaídas: la rata del turno no se mueve tras caer");
            CameraFollow.Instance?.ToggleOverview(); yield return new WaitForSeconds(1.8f); yield return Capture("P21_mapa_dibujado"); CameraFollow.Instance?.ToggleOverview();

            // ---- la peor caída: sobre el mar ----
            var land = DestructibleTerrain.First; float lx = land.transform.position.x, sea = WaterDeathZone.Current.SurfaceY, wx = float.NaN;
            for (float x = lx + 4f; x < lx + land.WorldSize.x - 4f && float.IsNaN(wx); x += 0.5f) if (Weather050.GroundBelow(x, land) <= sea + 0.2f) wx = x;
            Log(float.IsNaN(wx) ? "Este mapa no tiene mar en medio" : $"Hay mar en x={wx:0.0}");
            if (!float.IsNaN(wx))
            {
                var r = rats.First(q => q != turn); int g0 = r.TestGusts; r.TestDropFrom(new Vector2(wx, sea + 9f)); yield return new WaitForSeconds(1.6f); yield return Capture("P22_rafaga");
                yield return WaitFor(() => r.Drop.Value == 0, 16f, "que aterrice la del mar", fatal: false); yield return new WaitForSeconds(0.5f);
                Check($"Sobre el mar → ráfagas {r.TestGusts - g0} · viva {!r.Health.IsDead.Value} · en tierra {r.Health.FeetY > sea}", !r.Health.IsDead.Value && r.Health.FeetY > sea && r.Drop.Value == 0, "Paracaídas: la que cae al mar no se salva");
            }
            MatchRules.OverrideParachute = false; MatchRules.OverrideMapShape = null; Finish(null);
        }
    }
}
