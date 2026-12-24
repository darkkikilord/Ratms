using System.Collections;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99.7 — Prueba "soplete": el mapa donde un cerro cortado se quedó flotando (lo sujetaba
    ///  un pedrusco suelto dentro de una cueva), y muchos mapas de todas las formas: nada
    ///  puede empezar en el aire salvo las islas del cielo.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunTorch()
        {
            Log("Papel: SOPLETE Y TIERRA FLOTANTE");
            MatchRules.OverrideCollapse = true;
            NetworkTurnManager tm = null;
            yield return EnterCalmMatch(t => tm = t);
            if (finished) yield break;
            var ndt = NetworkDestructibleTerrain.Instance;
            var terr = DestructibleTerrain.First;
            var gen = FindFirstObjectByType<TerrainGenerator>();
            gen.GenerateWithSeed(-850509992);
            FindFirstObjectByType<TerrainCaveBackdrop>()?.RebuildBackdrop();
            yield return new WaitForSeconds(1f);
            terr.TestXRay(System.IO.Path.Combine(outDir, "rx0.png"));
            Check($"Mapa del fallo → {terr.TestFloating().floating} celdas en el aire, {terr.TestFloating().islands} de isla", terr.TestFloating().floating == 0 && terr.TestFloating().islands > 0, "Terreno: hay tierra flotando al empezar");
            var island = terr.TestIslandPixels();
            Vector2 mid = new Vector2(12f, 4f);
            CameraFollow.Instance?.FocusOnImpact(mid, 30f, 10f);
            yield return new WaitForSeconds(1.2f);
            yield return Capture("S0_mapa");
            // Se corta el cerro por la base, de lado a lado, en varias pasadas de soplete
            var cuts = new (Vector2 from, Vector2 dir)[]
            {
                (new Vector2(6f, 4.5f), new Vector2(1f, -0.1f)), (new Vector2(11.5f, 4f), new Vector2(1f, -0.1f)),
                (new Vector2(17f, 3.4f), new Vector2(1f, 0.1f)), (new Vector2(20f, 9f), new Vector2(0.15f, -1f)),
            };
            int k = 0;
            foreach (var (from, dir) in cuts)
            {
                k++;
                for (int i = 1; i <= 14; i++) { ndt.ServerDig(from + dir.normalized * 0.42f * i, 0.5f); yield return new WaitForSeconds(0.1f); }
                yield return new WaitForSeconds(0.3f);
                yield return WaitFor(() => !ndt.CollapseBusy, 12f, "que se pose", fatal: false);
                yield return new WaitForSeconds(0.3f);
                var (fl, isl) = terr.TestFloating();
                Check($"Corte {k} → {fl} celdas en el aire · último derrumbe {DestructibleTerrain.LastSlumpMoved} px", fl < 12, "Terreno: el soplete deja tierra flotando");
                yield return Capture($"S{k}_corte");
            }
            terr.TestXRay(System.IO.Path.Combine(outDir, "rx1.png"));
            Check($"Isla del cielo → le faltan {terr.TestMissing(island)} de {island.Count} píxeles", terr.TestMissing(island) == 0, "Terreno: la isla flotante se ha movido");

            // Muchos mapas: todas las formas
            var was = TerrainGenerator.MatchShape;
            int maps = 0, bad = 0, moved = 0, withIslands = 0; float worst = 0f;
            foreach (MapShape shape in System.Enum.GetValues(typeof(MapShape)))
                for (int s = 0; s < 5; s++)
                {
                    TerrainGenerator.MatchShape = shape;
                    float t0 = Time.realtimeSinceStartup;
                    gen.GenerateWithSeed(4000 + s * 991 + (int)shape * 37);
                    worst = Mathf.Max(worst, Time.realtimeSinceStartup - t0);
                    maps++;
                    var (fl, isl) = terr.TestFloating();
                    if (isl > 0) withIslands++;
                    if (terr.Settled.to >= 0) moved++;
                    if (fl > 0 || terr.TestLoose() > 0) { bad++; Log($"  {shape} #{s}: {fl} en el aire, {terr.TestLoose()} sin apoyo"); }
                    if (s == 0) terr.TestXRay(System.IO.Path.Combine(outDir, $"rx_{shape}.png"));
                    yield return null;
                }
            TerrainGenerator.MatchShape = was;
            Check($"{maps} mapas → {bad} con tierra flotando · en {moved} había pedruscos de cueva · {withIslands} con islas · el más lento {worst * 1000f:F0} ms", bad == 0 && withIslands > 0, "Terreno: algún mapa empieza con tierra flotando");
            Finish(null);
        }
    }
}
