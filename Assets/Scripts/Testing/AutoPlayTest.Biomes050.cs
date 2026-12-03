using System;
using System.Collections;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;

namespace Ratms.Testing
{
    /// <summary>
    ///  Prueba de los AMBIENTES (0.50): papel "biomes". Repinta el mismo mapa
    ///  con cada ambiente (como hace BiomeSyncer) y saca una vista general y
    ///  otra cerca de la rata.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunBiomes050(NetworkPlayerMovement rat, Func<string, float, IEnumerator> prepare)
        {
            Log("Papel: AMBIENTES (0.50)");
            var bm = BiomeManager.Instance;
            for (int i = 0; i < BiomeManager.BiomeCount; i++)
            {
                var t = (BiomeType)i;
                if (bm != null) bm.SetCurrentBiome(t);
                FindFirstObjectByType<TerrainGenerator>()?.RegenerateSameSeed();
                FindFirstObjectByType<WaterDeathZone>()?.RebuildVisuals();
                FindFirstObjectByType<BackgroundManager>()?.RebuildVisuals();
                FindFirstObjectByType<TerrainCaveBackdrop>()?.RebuildBackdrop();
                yield return prepare(BiomeManager.NameOf(t), 0f);
                yield return new WaitForSeconds(0.6f);
                yield return Capture($"B{i:00}a_{t}_cerca");
                if (CameraFollow.Instance != null) CameraFollow.Instance.ToggleOverview();
                yield return new WaitForSeconds(1.2f);
                yield return Capture($"B{i:00}b_{t}_general");
                if (CameraFollow.Instance != null) CameraFollow.Instance.ToggleOverview();
                bool ok = bm != null && bm.Current != null && bm.Current.type == t;
                Check($"Ambiente {BiomeManager.NameOf(t)} → activo: {ok}", ok, $"Ambiente {t}: no se aplica");
            }
        }
    }
}
