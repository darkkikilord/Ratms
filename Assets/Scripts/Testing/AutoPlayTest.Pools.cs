using System.Collections;
using Ratms.Networking;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99.3 — Prueba del AGUA QUIETA y del TORNADO (papel "pools"): un cráter que se
    ///  llena y se queda quieto, no se pierde agua, la rata nada y se ahoga, el chorro
    ///  empuja más de cerca, la explosión la levanta y vuelve, la lluvia encharca, la
    ///  copia para la red es exacta, y capturas del mar, la lluvia y el tornado.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunPools()
        {
            Log("Papel: AGUA QUIETA, LLUVIA Y TORNADO");
            MatchRules.OverrideLocalTeams = 2;
            MatchRules.OverrideRatsPerTeam = 2;
            MatchRules.OverrideTurnSeconds = 600;
            MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideCrateChance = 0f;
            MatchRules.Game = GameMode.Normal;
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 30f, "el menú");
            if (finished) yield break;
            yield return new WaitForSeconds(0.8f);
            mm.OnPlay();
            yield return new WaitForSeconds(0.3f);
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && tm.CurrentRatId.Value != ulong.MaxValue && !tm.InTransition.Value, 60f, "que empiece la partida");
            if (finished) yield break;
            yield return new WaitForSeconds(1.5f);
            WeatherFx.Current = Weather.Despejado;
            var rat = tm.CurrentRat;
            var hp = rat.Health;
            Vector2 Body() => hp.BodyCenter;

            // ---- 1: un cráter lleno, que se queda QUIETO ----
            // Un pilón de tierra con la rata dentro: igual en cualquier mapa
            Vector2 pit = Body();
            DestructibleTerrain.TestFillRectWorld(pit + new Vector2(-3f, -2.6f), pit + new Vector2(3f, 1.3f), new Color32(110, 78, 48, 255));
            DestructibleTerrain.TestFillRectWorld(pit + new Vector2(-2f, -0.4f), pit + new Vector2(2f, 6f), new Color32(0, 0, 0, 0));
            yield return new WaitForSeconds(1.6f);
            yield return Capture("Q01_crater_seco");
            int poured = 0;
            for (int k = 0; k < 40; k++)
            {
                for (int j = 0; j < 6; j++) if (WaterPools.Pour(Body() + new Vector2(Random.Range(-0.8f, 0.8f), 1.6f))) poured++;
                yield return new WaitForSeconds(0.04f);
            }
            yield return Capture("Q02_llenandose");
            yield return WaitFor(() => WaterPools.Moving == 0, 12f, "que el agua se quede quieta", fatal: false);
            int still = WaterPools.Count, version = WaterPools.Version;
            yield return new WaitForSeconds(2f);
            Check($"Agua quieta → echadas {poured} · hay {WaterPools.Count} · moviéndose {WaterPools.Moving}", WaterPools.Moving == 0 && WaterPools.Count == still && WaterPools.Version == version, "Agua: no se queda quieta en el hoyo");
            Check($"Agua → no se pierde: {still} de {poured}", still >= poured * 0.9f, "Agua: se pierde al llenar el hoyo");
            float lo = float.MaxValue, hi = float.MinValue;
            for (float dx = -1.9f; dx <= 1.9f; dx += 0.125f)
                for (float dy = 1.5f; dy > -1.5f; dy -= 0.06f)
                    if (WaterPools.SurfaceAt(Body() + new Vector2(dx, dy)) is float sy && !DestructibleTerrain.IsSolidAtWorld(new Vector2(Body().x + dx, sy + 0.06f))) { lo = Mathf.Min(lo, sy); hi = Mathf.Max(hi, sy); break; }
            Check($"Agua a nivel → diferencia de altura {hi - lo:0.000} u (una casilla = 0,125)", hi - lo < 0.13f, "Agua: la superficie no queda a nivel");
            yield return Capture("Q03_crater_lleno");
            yield return CloseupWithColliders(rat, "Q03b_crater_lleno", 2.2f, overlay: false);

            // ---- 2: nadar y ahogarse ----
            bool inPool = rat.InPool;
            float y0 = Body().y, top = y0;
            for (int k = 0; k < 8; k++) { rat.TestPressJump(); for (float t = 0f; t < 0.35f; t += Time.deltaTime) { top = Mathf.Max(top, Body().y); yield return null; } }
            Check($"Nadar → en el agua: {inPool} · sube {top - y0:0.00} u a brazadas", inPool && top - y0 > 0.4f, "Agua: la rata no puede nadar hacia arriba");
            yield return new WaitForSeconds(1.5f);
            for (int k = 0; k < 60 && !WaterPools.IsWater(Body() + Vector2.up * 0.6f); k++) { for (int j = 0; j < 8; j++) WaterPools.Pour(Body() + new Vector2(Random.Range(-0.8f, 0.8f), 1.8f)); yield return new WaitForSeconds(0.05f); }
            int life = hp.CurrentHealth.Value;
            yield return new WaitForSeconds(NetworkTurnManager.Breath + 2.5f);
            yield return Capture("Q04_ahogandose");
            Check($"Ahogo → pierde {life - hp.CurrentHealth.Value} de vida con la cabeza bajo el agua", life - hp.CurrentHealth.Value > 0, "Agua: la rata sumergida no se ahoga");

            // ---- 3: copia para la red ----
            yield return WaitFor(() => WaterPools.Moving == 0, 10f, "agua quieta", fatal: false);
            var copy = WaterPools.Snapshot();
            int n0 = WaterPools.Count;
            WaterPools.Clear();
            WaterPools.Apply(copy);
            yield return WaitFor(() => WaterPools.Moving == 0, 5f, "agua quieta", fatal: false);
            Check($"Red → copia de {copy.Length} bytes: {WaterPools.Count} de {n0} casillas", WaterPools.Count == n0, "Agua: la copia para los demás PCs no es exacta");

            // ---- 4: sangre y explosión ----
            for (int k = 0; k < 5; k++) { Fx.Blood(Body() + Vector2.up * 1.2f, Vector2.down, 25f); yield return new WaitForSeconds(0.15f); }
            yield return new WaitForSeconds(0.8f);
            yield return Capture("Q05_agua_con_sangre");
            int before = WaterPools.Count;
            Fx.Explosion(Body() + new Vector2(0.4f, 0f), 1.4f);
            yield return new WaitForSeconds(0.18f);
            yield return Capture("Q06_explosion_en_agua");
            int during = WaterPools.Count;
            yield return new WaitForSeconds(4f);
            Check($"Explosión en el agua → {before} casillas, {during} al saltar, {WaterPools.Count} al volver a caer", during < before && WaterPools.Count > during, "Agua: la explosión no la levanta o no vuelve a caer");

            // ---- 5: el chorro empuja más de cerca ----
            WaterPools.Clear();
            float near = 0f, far = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                var other = tm.CurrentRat;
                foreach (var m in NetworkPlayerMovement.All) if (m != rat && !m.Health.IsDead.Value) { other = m; break; }
                // Siempre en LLANO y sin nada delante: en una cuesta sale volando y contra un bordillo ni se mueve
                Vector2 mid = other.Health.BodyCenter;
                DestructibleTerrain.TestFillRectWorld(mid + new Vector2(-4f, -0.4f), mid + new Vector2(5f, 3f), new Color32(0, 0, 0, 0));
                DestructibleTerrain.TestFillRectWorld(mid + new Vector2(-4f, -1.8f), mid + new Vector2(5f, -0.4f), new Color32(110, 78, 48, 255));
                yield return new WaitForSeconds(1.5f);
                float x0 = other.Health.BodyCenter.x, max = 0f;
                float dist = pass == 0 ? 0.45f : 2.2f;
                Vector2 nozzle = other.Health.BodyCenter + new Vector2(-dist, 0.05f + dist * 0.12f);   // quieta, como quien dispara
                for (float t = 0f; t < 1f; t += 0.06f)
                {
                    WaterSystem.ServerSpray(nozzle, new Vector2(9f, 0.5f), 0.4f, 4, 2.6f);
                    max = Mathf.Max(max, Mathf.Abs(other.Health.BodyCenter.x - x0));
                    yield return new WaitForSeconds(0.06f);
                }
                yield return new WaitForSeconds(0.6f);
                max = Mathf.Max(max, Mathf.Abs(other.Health.BodyCenter.x - x0));
                if (pass == 0) near = max; else far = max;
                if (pass == 0) yield return Capture("Q06b_chorro_de_cerca");
            }
            Check($"Chorro → a quemarropa mueve {near:0.00} u · de lejos {far:0.00} u", near > 0.5f && near > far, "Agua: de cerca no empuja más que de lejos");

            // ---- 6: lluvia y tormenta ----
            WaterPools.Clear();
            WeatherFx.Current = Weather.Lluvia;
            yield return new WaitForSeconds(6f);
            yield return Capture("Q07_lluvia");
            int light = WaterPools.Count;
            Check($"Lluvia → {light} casillas de charco en 6 s", light > 20, "Lluvia: no hace charcos");
            WeatherFx.Current = Weather.Tormenta;
            // Se adelanta el equivalente a varios turnos de tormenta
            for (int k = 0; k < 50; k++) { WaterPools.Rain(1000 + k, Mathf.Max(20, WaterPools.Columns / 5)); yield return new WaitForSeconds(0.08f); }
            yield return new WaitForSeconds(3f);
            yield return Capture("Q08_tormenta_inundando");
            if (CameraFollow.Instance != null) CameraFollow.Instance.ToggleOverview();
            yield return new WaitForSeconds(1.5f);
            yield return Capture("Q09_mapa_inundado");
            if (CameraFollow.Instance != null) CameraFollow.Instance.ToggleOverview();
            Log($"Mapa inundado: {WaterPools.Count} casillas · moviéndose {WaterPools.Moving} · tope de lluvia {WaterPools.RainCap}");
            float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount;
            yield return new WaitForSeconds(3f);
            Log($"FPS lloviendo con el mapa inundado: {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):0}");

            WeatherFx.Current = Weather.Despejado;
            yield return WaitFor(() => WaterPools.Moving == 0, 12f, "que se calme la inundación", fatal: false);
            Check($"Inundación en calma → {WaterPools.Count} casillas, moviéndose {WaterPools.Moving}", WaterPools.Moving == 0, "Agua: la inundación no se calma nunca");
            yield return Capture("Q09b_inundado_en_calma");

            // ---- 7: el mar ----
            var sea = WaterDeathZone.Current;
            if (sea != null && CameraFollow.Instance != null)
            {
                WeatherFx.Current = Weather.Despejado;
                for (int k = 0; k < 6; k++) { CameraFollow.Instance.FocusOnImpact(new Vector2(Body().x, sea.SurfaceY + 1.5f), 2f); yield return new WaitForSeconds(0.3f); }
                yield return Capture("Q10_mar");
            }

            // ---- 8: tornado ----
            WeatherFx.Current = Weather.Tornado;
            yield return new WaitForSeconds(1f);
            for (int k = 0; k < 3; k++)
            {
                tm.TornadoX.Value = Body().x + 3f;
                yield return new WaitForSeconds(1.3f);
                yield return Capture($"Q1{k + 1}_tornado");
            }
            if (CameraFollow.Instance != null) CameraFollow.Instance.ToggleOverview();
            yield return new WaitForSeconds(1.2f);
            tm.TornadoX.Value = Body().x + 3f;
            yield return new WaitForSeconds(0.6f);
            yield return Capture("Q14_tornado_entero");
            Finish(null);
        }

        /// <summary>
        ///  (Prueba de red) Cuando el agua se calma, apunta una huella: tiene que salir
        ///  la misma en el anfitrión y en el cliente.
        /// </summary>
        private IEnumerator PoolWatcher(string who)
        {
            yield return WaitFor(() => WaterPools.Count > 0, 60f, "que llueva (red)", fatal: false);
            float calm = 0f, limit = 20f;
            while (calm < 1f && limit > 0f) { calm = WaterPools.Moving == 0 ? calm + Time.deltaTime : 0f; limit -= Time.deltaTime; yield return null; }
            void Print(string when)
            {
                uint h = 2166136261;
                foreach (byte b in WaterPools.Snapshot()) h = (h ^ b) * 16777619;
                Log($"HUELLA DEL AGUA ({who}, {when}): {WaterPools.Count} casillas · {h:X8} · corregidas {NetworkTurnManager.LastPoolFix}");
                if (LavaPools.Count == 0) return;
                h = 2166136261;
                foreach (byte b in LavaPools.Snapshot()) h = (h ^ b) * 16777619;
                Log($"HUELLA DE LA LAVA ({who}, {when}): {LavaPools.Count} casillas · {h:X8} · corregidas {NetworkTurnManager.LastLavaFix} · moviéndose {LavaPools.Moving} · terreno {DestructibleTerrain.SolidHash()}");
            }
            Print("primera calma");
            // Y otra vez al empezar cada turno, justo después de la copia del anfitrión
            var tm = NetworkTurnManager.Instance;
            for (int k = 0; k < 4 && tm != null && !finished; k++)
            {
                ulong was = tm.CurrentRatId.Value;
                while (tm != null && !finished && (tm.CurrentRatId.Value == was || tm.CurrentRatId.Value == ulong.MaxValue || tm.InTransition.Value)) yield return null;
                yield return new WaitForSeconds(0.6f);
                Print($"turno {k + 1}");
                yield return new WaitForSeconds(3f);   // ya con el mapa corregido, si hacía falta
                Print($"turno {k + 1} + 3 s");
                if (k != 0 || !HasArg("-autoTestLava")) continue;
                // 0.99.7: una MOAB lejos de todas las ratas: ¿la ven los dos? ¿queda el mismo mapa?
                if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
                {
                    var t = FindFirstObjectByType<DestructibleTerrain>();
                    float bestX = 0f, far = -1f;
                    for (float x = t.transform.position.x + 6f; x < t.transform.position.x + t.WorldSize.x - 6f; x += 1f)
                    {
                        float near = 999f;
                        foreach (var h in FindObjectsByType<NetworkHealth>(FindObjectsSortMode.None)) near = Mathf.Min(near, Mathf.Abs(h.BodyCenter.x - x));
                        if (near > far) { far = near; bestX = x; }
                    }
                    tm.ServerMoab(new Vector2(bestX, t.transform.position.y + t.WorldSize.y * 0.45f));
                    Log($"MOAB de prueba en x={bestX:0.0}, a {far:0.0} u de la rata más cercana");
                }
                yield return WaitFor(() => MushroomCloud.Age > 0f, 8f, "ver el hongo de la MOAB (red)", fatal: false);
                Log($"HONGO ({who}): {(MushroomCloud.Age > 0f ? "se ve ✓" : "⚠ no se ve")}");
            }
        }
    }
}
