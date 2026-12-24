using System.Collections;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99.7 — Agua en el aire y lava que corre (papel "liquids") y el hongo de la MOAB paso a
    ///  paso (papel "hongo").
    /// </summary>
    public partial class AutoPlayTest
    {
        private static readonly Color32 Clay = new(110, 78, 48, 255), Air = new(0, 0, 0, 0);

        private IEnumerator Look(Vector2 at, float zoom, float seconds = 6f)
        {
            CameraFollow.Instance?.FocusOnImpact(at, seconds, zoom);
            yield return new WaitForSeconds(1.1f);
        }

        private IEnumerator RunLiquids()
        {
            Log("Papel: AGUA EN EL AIRE Y LAVA QUE CORRE");
            MatchRules.OverrideCollapse = false;   // las paredes de la prueba no se desmoronan
            NetworkTurnManager tm = null;
            yield return EnterCalmMatch(t => tm = t);
            if (finished) yield break;
            WeatherFx.Current = Weather.Despejado;
            var rat = tm.CurrentRat;
            var hp = rat.Health;

            // Un escenario de tierra, igual en cualquier mapa: suelo largo, hoyo a la derecha
            Vector2 o = hp.BodyCenter;
            void Fill(float x0, float y0, float x1, float y1, Color32 c) => DestructibleTerrain.TestFillRectWorld(o + new Vector2(x0, y0), o + new Vector2(x1, y1), c);
            Fill(-9f, -0.4f, 13f, 9f, Air);
            Fill(-9f, -5.5f, 13f, -0.45f, Clay);
            Fill(4f, -2.6f, 9f, -0.4f, Air);
            yield return new WaitForSeconds(1f);

            // ---- chorro de la pistola
            yield return Look(o + new Vector2(3f, 1f), 4.5f);
            for (float t = 0f; t < 1.6f; t += 0.06f) { WaterSystem.ServerSpray(o + new Vector2(0.6f, 0.15f), new Vector2(9.5f, 6.5f), 0.55f, 4, 2.6f); yield return new WaitForSeconds(0.06f); if (t is > 0.9f and < 0.97f) yield return Capture("A01_chorro"); }
            Check($"Chorro → {LiquidSpray.Water.Drawn} gotas pintadas", LiquidSpray.Water.Drawn > 30, "Agua: el chorro no se pinta");
            for (float t = 0f; t < 0.7f; t += 0.06f) { WaterSystem.ServerSpray(o + new Vector2(-2f, 0.15f), new Vector2(12.5f, 0.6f), 0.55f, 4, 2.6f); yield return new WaitForSeconds(0.06f); }
            yield return Capture("A02_chorro_llano");
            // ---- globo
            yield return new WaitForSeconds(1.5f);
            WaterSystem.ServerSpray(o + new Vector2(6f, 1f), Vector2.up * 5.5f, 4.2f, 46, 2.8f);
            yield return new WaitForSeconds(0.22f);
            yield return Capture("A03_globo");
            yield return new WaitForSeconds(0.45f);
            yield return Capture("A04_globo_cae");
            // ---- se vacía por un agujero
            for (int k = 0; k < 30; k++) { for (int j = 0; j < 14; j++) WaterPools.Pour(o + new Vector2(Random.Range(4.2f, 8.8f), 0.5f)); yield return new WaitForSeconds(0.03f); }
            Fx.PoolSplash(o + new Vector2(6f, -0.8f), 1f);
            yield return new WaitForSeconds(0.16f);
            yield return Capture("A05_corona");
            Fill(9f, -5f, 12.5f, -2.9f, Air);
            Fill(8.6f, -2.5f, 10f, -1.7f, Air);
            Fill(9.6f, -3f, 10f, -1.7f, Air);
            yield return Look(o + new Vector2(8f, -2f), 3.6f);
            yield return Capture("A06_cascada");
            yield return new WaitForSeconds(0.8f);
            yield return Capture("A07_cascada");
            // ---- géiser
            for (float t = 0f; t < 1.4f; t += 0.03f) { Fx.GeyserJet(o + new Vector2(-4f, -0.4f), 1f); yield return new WaitForSeconds(0.03f); if (t is > 0.06f and < 0.1f) CameraFollow.Instance?.FocusOnImpact(o + new Vector2(-4f, 3f), 6f, 6f); }
            yield return Capture("A08_geiser");
            WeatherFx.Current = Weather.Tormenta;
            yield return Look(o + new Vector2(3f, 0.5f), 4.5f);
            yield return new WaitForSeconds(1.5f);
            yield return Capture("A09_lluvia");
            WeatherFx.Current = Weather.Despejado;
            WaterPools.Clear();

            // ================= LAVA =================
            rat.ForceMoveClientRpc(o);   // fuera del hoyo: si no, gasta antes el tope de daño del turno
            yield return new WaitForSeconds(0.3f);
            Fill(-9f, -5.5f, 13f, -0.45f, Clay);
            Fill(3f, -2f, 7f, -0.4f, Air);
            yield return new WaitForSeconds(0.8f);
            // La charca: la misma vía que un mapa de verdad
            var terr = DestructibleTerrain.First;
            if (LavaPools.Count == 0) LavaPools.Load(terr, LavaMap(terr), terr.WidthPx, terr.HeightPx);
            yield return WaitFor(() => LavaPools.Moving == 0, 12f, "que se apague la lava de muestra", fatal: false);   // cae del cielo al mar
            int before = LavaPools.Count, put = 0;
            for (int k = 0; k < 420; k++) if (LavaPools.Pour(o + new Vector2(Random.Range(3.2f, 6.8f), -0.6f - Random.value * 1.2f))) put++;
            yield return Look(o + new Vector2(5f, -1f), 3.6f, 8f);
            yield return Capture("L01_lava_recien");
            yield return new WaitForSeconds(6f);
            yield return Look(o + new Vector2(5f, -1f), 3.6f, 14f);
            yield return Capture("L02_lava_costra");
            Check($"Lava → echadas {put} · hay {LavaPools.Count - before} · moviéndose {LavaPools.Moving}", put > 200 && Mathf.Abs(LavaPools.Count - before - put) <= 2, "Lava: se pierde al llenar el hoyo");
            // Se abre un túnel al lado: baja despacio
            Fill(7.4f, -4.6f, 12f, -3f, Air);
            Fill(6.8f, -2f, 8f, -1.4f, Air);
            Fill(7.6f, -3.1f, 8f, -1.4f, Air);
            float t0 = Time.time;
            yield return new WaitForSeconds(0.9f);
            yield return Capture("L03_corre");
            yield return new WaitForSeconds(1.6f);
            yield return Capture("L04_corre");
            Vector2 floor = o + new Vector2(8f, -4.5f);
            yield return WaitFor(() => LavaPools.Moving == 0, 25f, "que la lava se pare", fatal: false);
            Check($"Lava → tarda {Time.time - t0:F1} s en pararse · en la cueva: {LavaPools.IsLava(floor)} · hay {LavaPools.Count - before}", Time.time - t0 > 3f && LavaPools.IsLava(floor) && Mathf.Abs(LavaPools.Count - before - put) <= 2, "Lava: no baja al túnel o se pierde");
            yield return Capture("L05_parada");
            // La explosión la salpica
            Fx.Explosion(o + new Vector2(5f, -1.2f), 1.4f);
            yield return new WaitForSeconds(0.25f);
            int flying = LavaPools.Flying;
            yield return Capture("L06_salpica");
            Check($"Lava → {flying} gotas por los aires", flying > 5, "Lava: la explosión no la salpica");
            yield return new WaitForSeconds(2.5f);
            // Quema, con tope, y te saca
            int hp0 = hp.CurrentHealth.Value;
            hp.CurrentHealth.Value = hp0 = 200;
            rat.ForceMoveClientRpc(o + new Vector2(5f, 0.2f));
            yield return new WaitForSeconds(1f);
            yield return Capture("L07_quema");
            yield return new WaitForSeconds(6f);
            int lost = hp0 - hp.CurrentHealth.Value;
            Check($"Lava → en 7 s quita {lost}", lost >= NetworkTurnManager.LavaBite && lost <= NetworkTurnManager.LavaPerTurn + 25, "Lava: no quema, o quema de más");
            Check($"Lava → la rata consigue salir: {!LavaPools.IsLava(new Vector2(hp.BodyCenter.x, hp.FeetY - 0.3f))}", !LavaPools.IsLava(new Vector2(hp.BodyCenter.x, hp.FeetY - 0.3f)), "Lava: la rata se queda botando dentro");
            // Agua encima → vapor y roca
            int lava0 = LavaPools.Count, ops = NetworkDestructibleTerrain.Instance.HistoryCount;
            yield return Look(o + new Vector2(5f, -1f), 3.6f, 8f);
            for (float t = 0f; t < 1.5f; t += 0.06f) { WaterSystem.ServerSpray(o + new Vector2(3.4f, 2.6f), new Vector2(2f, 0.5f), 1.2f, 5, 2.6f); yield return new WaitForSeconds(0.06f); }
            yield return Capture("L08_vapor");
            yield return new WaitForSeconds(2.5f);
            yield return Capture("L09_roca");
            Check($"Agua y lava → {lava0 - LavaPools.Count} casillas hechas roca · {NetworkDestructibleTerrain.Instance.HistoryCount - ops} cambios", lava0 - LavaPools.Count > 5, "Lava: con agua no se hace roca");
            var copy = LavaPools.Snapshot();
            Check($"Lava → la copia para la red ({copy.Length} bytes) corrige {LavaPools.Apply(copy)} casillas", LavaPools.Apply(copy) == 0, "Lava: la copia de red no es exacta");

            // En un mapa de verdad, de día y de noche
            var gen = FindFirstObjectByType<TerrainGenerator>();
            var was = TerrainGenerator.MatchShape;
            TerrainGenerator.MatchShape = MapShape.Volcan;
            gen.GenerateWithSeed(4242);
            FindFirstObjectByType<TerrainCaveBackdrop>()?.RebuildBackdrop();
            TerrainGenerator.MatchShape = was;
            yield return new WaitForSeconds(1.5f);
            Check($"Mapa Volcán → {LavaPools.Count} casillas de lava, {TerrainFeatures050.LavaGlow.Count} puntos de luz", LavaPools.Count > 60 && TerrainFeatures050.LavaGlow.Count > 3, "Lava: el mapa sale sin lava");
            if (TerrainFeatures050.LavaGlow.Count > 0)
            {
                Vector2 g = TerrainFeatures050.LavaGlow[TerrainFeatures050.LavaGlow.Count / 2];
                yield return Look(g + Vector2.up * 0.5f, 4.5f, 10f);
                yield return Capture("L10_volcan");
                WeatherFx.Current = Weather.Noche;
                yield return new WaitForSeconds(2.5f);
                yield return Capture("L11_volcan_noche");
            }
            Finish(null);
        }

        private static Color32[] LavaMap(DestructibleTerrain t)
        {
            // Una sola casilla en una esquina del cielo: basta para que exista el sistema
            var px = new Color32[t.WidthPx * t.HeightPx];
            for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) px[(t.HeightPx - 8 + y) * t.WidthPx + 8 + x] = new Color32(255, 100, 0, DestructibleTerrain.LavaAlpha);
            return px;
        }

        private IEnumerator RunMushroom()
        {
            Log("Papel: EL HONGO DE LA MOAB");
            NetworkTurnManager tm = null;
            yield return EnterCalmMatch(t => tm = t);
            if (finished) yield break;
            WeatherFx.Current = Weather.Despejado;
            var foe = tm.CurrentRat.Health;
            Vector2 at = foe.BodyCenter + new Vector2(6f, 0f);
            for (int k = 0; k < 200 && !DestructibleTerrain.IsSolidAtWorld(at); k++) at.y -= 0.1f;
            tm.ServerMoab(at + Vector2.up * 0.2f);
            float t0 = Time.time, worst = 0f;
            foreach (float when in new[] { 0.35f, 0.8f, 1.5f, 2.3f, 3.3f, 4.8f, 7f, 9.5f, 11.8f })
            {
                while (Time.time - t0 < when) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; }
                if (when > 5f) CameraFollow.Instance?.FocusOnImpact(at + Vector2.up * 4.5f, 4f, 11f);
                yield return Capture($"H{when * 10:000}");
            }
            Check($"MOAB → el hongo lleva {MushroomCloud.Age:F1} s · {Fx.Alive} partículas", MushroomCloud.Age > 9f, "MOAB: el hongo no dura");
            yield return new WaitForSeconds(3f);
            Check("MOAB → el hongo se va", MushroomCloud.Age < 0f, "MOAB: el hongo no se va");
            Finish(null);
        }
    }
}
