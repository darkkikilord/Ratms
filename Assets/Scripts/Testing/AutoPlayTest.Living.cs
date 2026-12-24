using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>1.0 — papel "vivo": hierba, viento, nieve, huellas, sol por los agujeros, nubes y anochecer.</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunLiving()
        {
            Log("Papel: MUNDO VIVO (1.0)");
            MatchRules.OverrideLocalTeams = 2; MatchRules.OverrideRatsPerTeam = 3; MatchRules.OverrideTurnSeconds = 120;
            MatchRules.OverrideSuddenDeathSeconds = 0f; MatchRules.OverrideCrateChance = 0f; MatchRules.OverrideMapEvents = false; MatchRules.OverrideBarrels = 0;
            MatchRules.OverrideDeathBlast = false; MatchRules.Game = GameMode.Normal; NetworkTurnManager.TestSnail = false;
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 20f, "el menú");
            yield return new WaitForSeconds(1.5f);
            mm.OnPlay(); yield return new WaitForSeconds(0.4f); mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null, 30f, "entrar en la partida");
            yield return WaitFor(() => tm != null && tm.CurrentRatId.Value != ulong.MaxValue, 20f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);
            var land = DestructibleTerrain.First; float lx = land.transform.position.x, lw = land.WorldSize.x; var biome = BiomeManager.Instance.Current.type;
            var me = tm.CurrentRat; bool outdoors = LivingGround.Outdoors(biome);
            void Put(NetworkPlayerMovement m, Vector2 at) { var b = m.GetComponent<Rigidbody2D>(); b.position = at; m.transform.position = at; b.linearVelocity = Vector2.zero; }
            bool Rats(float x, float r) => NetworkPlayerMovement.All.Any(m => m != null && m != me && Mathf.Abs(m.transform.position.x - x) < r);
            float wy = WaterDeathZone.Current != null ? WaterDeathZone.Current.SurfaceY : -99f;
            // Un tramo llano y otro con mucha tierra debajo
            float Flat(float half, float deep, float far = -999f)
            {
                float best = lx + lw * 0.5f, rough = 99f;
                for (float x = lx + 7f; x < lx + lw - 7f; x += 0.75f)
                {
                    float lo = 99f, hi = -99f; for (float d = -half; d <= half; d += 0.4f) { float g = Weather050.GroundBelow(x + d, land); lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); }
                    float w = hi - lo + (Rats(x, half + 2f) ? 4f : 0f) + (lo < wy + deep ? 9f : 0f) + (Mathf.Abs(x - far) < 12f ? 50f : 0f); if (w < rough) { rough = w; best = x; }
                }
                return best;
            }

            // ---- hierba y viento ----
            Log($"---- Hierba y viento ({biome}) ---- briznas: {LivingGround.Blades}");
            float fx = Flat(3f, 1.5f); Put(me, new Vector2(fx - 1.5f, Weather050.GroundBelow(fx - 1.5f, land) + 0.7f));
            tm.Wind.Value = 0f; yield return new WaitForSeconds(2.5f); float calm = LivingGround.MeanBend; int still = WindFx.Count; yield return Capture("V1_calma");
            tm.Wind.Value = 1f; yield return new WaitForSeconds(3.5f); float blown = LivingGround.MeanBend; int busy = WindFx.Count; yield return Capture("V2_ventolera");
            tm.Wind.Value = -0.6f; yield return new WaitForSeconds(3.5f); float back = LivingGround.MeanBend;
            if (LivingGround.Blades > 0) Check($"Hierba → quieta {calm:0.00} · viento a la derecha {blown:0.00} · a la izquierda {back:0.00}", blown > calm + 0.4f && back < calm - 0.2f, "Hierba: no sigue al viento");
            if (outdoors) Check($"Hojas y rachas: sin viento {still} · con viento {busy}", busy > still + 3, "Viento: no se ve");
            Check($"Sombras de nubes: {SkyLife.Clouds:0.00}", outdoors ? SkyLife.Clouds > 0.3f : SkyLife.Clouds < 0.01f, "Nubes: no salen (o salen bajo techo)");
            tm.Wind.Value = 0.3f;

            // ---- huellas de sangre ----
            Log("---- Huellas ----");
            // Un tablado llano: aquí se miran las pisadas, no las cuestas
            float px = fx - 2.5f, py = -99f; for (float d = -0.6f; d < 6.4f; d += 0.2f) py = Mathf.Max(py, Weather050.GroundBelow(px + d, land));
            DestructibleTerrain.CarveAllAt(new Vector2(px + 5.8f, py + 1.2f), 0.9f);
            DestructibleTerrain.TestFillRectWorld(new Vector2(px - 0.6f, py - 0.1f), new Vector2(px + 6.2f, py + 0.35f), new Color32(150, 118, 84, 255), anchor: true);
            yield return new WaitForSeconds(0.4f); Put(me, new Vector2(px, py + 1f)); yield return new WaitForSeconds(1f);
            int before = LivingGround.BloodPrints;
            for (float d = 0f; d < 0.9f; d += 0.03f) DestructibleTerrain.StainAtWorld(new Vector2(px + 0.6f + d, py + 0.33f), new Color32(130, 8, 10, 255), 2, 0.95f);
            me.TestInputX = 1f; yield return new WaitForSeconds(2f); me.TestInputX = 0f; yield return new WaitForSeconds(0.4f); yield return Capture("V3_huellas");
            Log($"(pisadas: sangre {LivingGround.BloodPrints - before}, arena {LivingGround.SandPrints}, nieve {LivingGround.SnowPrints})");
            if (biome != BiomeType.Kitchen && biome != BiomeType.Hemicycle) Check($"Huellas de sangre: {LivingGround.BloodPrints - before}", LivingGround.BloodPrints - before >= 4, "Huellas: no deja rastro");

            // ---- explosión y fuego en la hierba ----
            int alive = LivingGround.BladesAlive; Vector2 bang = new(fx + 6.5f, Weather050.GroundBelow(fx + 6.5f, land));
            NetworkDestructibleTerrain.Instance.ServerCarveAt(bang, 1.2f); Fx.Explosion(bang, 1.2f);
            yield return new WaitForSeconds(0.12f); yield return Capture("V4_explosion"); yield return new WaitForSeconds(1.5f);
            if (alive > 0) Check($"Explosión → briznas {alive} → {LivingGround.BladesAlive}", LivingGround.BladesAlive < alive, "Hierba: sigue flotando sobre el cráter");

            // ---- sol por los agujeros ----
            if (outdoors)
            {
                Log("---- Sol por un agujero ----");
                float cx = Flat(3.2f, 5.5f, px + 3f), top = 99f, roof = -99f; for (float d = -3f; d <= 3f; d += 0.4f) { float g = Weather050.GroundBelow(cx + d, land); top = Mathf.Min(top, g); roof = Mathf.Max(roof, g); }
                Vector2 cave = new(cx, top - 3.1f);
                for (float d = -2.2f; d <= 2.2f; d += 0.55f) DestructibleTerrain.CarveAllAt(cave + Vector2.right * d, 1.5f);
                yield return new WaitForSeconds(1.5f); int shut = LivingGround.SunCells;
                Put(me, cave + new Vector2(0.6f, 0f)); yield return new WaitForSeconds(1f); yield return Capture("V5_cueva_cerrada");
                for (float y = roof + 0.5f; y > cave.y; y -= 0.2f) DestructibleTerrain.CarveAllAt(new Vector2(cx - 0.6f - (y - cave.y) * 0.1f, y), 0.75f);
                yield return new WaitForSeconds(1.8f); yield return Capture("V6_sol_entra");
                Check($"Sol → cueva cerrada {shut} casillas · abierta {LivingGround.SunCells} · charcos de luz {LivingGround.SunPools}", LivingGround.SunCells > shut + 60, "Sol: no entra por el agujero");
            }

            // ---- nieve ----
            Log("---- Nieve ----");
            Put(me, new Vector2(px, py + 1f)); yield return new WaitForSeconds(1.2f);
            float s0 = LivingGround.SnowMean; LivingGround.TestSnowSpeed = 14f; WeatherFx.Current = Weather.Nieve;
            yield return new WaitForSeconds(11f); float s1 = LivingGround.SnowMean; int caps = LivingGround.SnowCaps; yield return Capture("V7_nieve");
            if (outdoors)
            {
                Check($"Nieve → {s0:0.0} a {s1:0.0} px · cabezas nevadas: {caps}", s1 > s0 + 1.5f && caps > 0, "Nieve: no cuaja");
                LivingGround.TestSnowSpeed = 0f; int prints = LivingGround.SnowPrints; me.TestInputX = 1f; yield return new WaitForSeconds(1.8f); me.TestInputX = 0f;
                float mx = me.transform.position.x + 3f, a = LivingGround.SnowAt(mx); Fx.Explosion(new Vector2(mx, Weather050.GroundBelow(mx, land)), 1.2f);
                yield return new WaitForSeconds(1.5f); yield return Capture("V8_nieve_pisada");
                Check($"Pisadas en la nieve: {LivingGround.SnowPrints - prints} · tras la explosión {a:0.0} → {LivingGround.SnowAt(mx):0.0} px", LivingGround.SnowPrints > prints && LivingGround.SnowAt(mx) < Mathf.Max(0.5f, a * 0.5f), "Nieve: no se pisa o no se funde");
            }
            else Check($"Bajo techo no cuaja: {LivingGround.SnowMean:0.0}", LivingGround.SnowMean < 0.1f, "Nieve: cuaja dentro de casa");
            WeatherFx.Current = Weather.Despejado; LivingGround.TestSnowSpeed = 1f;

            // ---- anochecer ----
            if (SkyLife.CanDusk(biome))
            {
                Log("---- Anochece ----");
                SkyLife.TestNight = 0.45f; yield return new WaitForSeconds(1.5f); yield return Capture("V9_atardecer");
                SkyLife.TestNight = 1f; yield return new WaitForSeconds(3f); yield return Capture("VA_noche");
                Check($"Anochecer → farolas {SkyLife.LampCount}, encendidas {SkyLife.LampsLit} · luz general {GameLights.Ambient}", SkyLife.LampCount > 0 && SkyLife.LampsLit == SkyLife.LampCount && GameLights.Ambient.b > 0.3f, "Anochecer: farolas apagadas o demasiado oscuro");
                SkyLife.TestNight = -1f;
            }
            Finish(null);
        }
    }
}
