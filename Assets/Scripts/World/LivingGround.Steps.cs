using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  1.0 — HUELLAS. Quien pisa sangre la va llevando (cada pisada, un poco menos). En arena, barro y nieve
    ///  la huella se queda. Se pintan en la propia tierra: si la tierra vuela, se van con ella.
    /// </summary>
    public sealed partial class LivingGround
    {
        private struct Walker { public Transform t; public float px, py, lastX, wet; public bool foot; }
        private readonly List<Walker> walkers = new();
        public static int BloodPrints, SandPrints, SnowPrints;

        private static bool Bloody(Color32 c) => c.r > 60 && c.g < c.r * 0.42f && c.b < c.r * 0.46f;

        private void StepsTick()
        {
            var all = NetworkPlayerMovement.All;
            for (int i = walkers.Count - 1; i >= 0; i--) if (walkers[i].t == null) walkers.RemoveAt(i);
            foreach (var m in all)
            {
                if (m == null || !m.IsSpawned) continue;
                int at = -1; for (int i = 0; i < walkers.Count; i++) if (walkers[i].t == m.transform) { at = i; break; }
                var col = m.GetComponent<Collider2D>(); var h = m.GetComponent<NetworkHealth>();
                bool alive = col != null && col.enabled && h != null && !h.IsDead.Value;
                if (at < 0) { if (!alive) continue; walkers.Add(new Walker { t = m.transform, lastX = m.transform.position.x }); at = walkers.Count - 1; }
                var w = walkers[at];
                if (!alive) { w.px = w.py = -9999f; walkers[at] = w; continue; }
                var b = col.bounds; w.px = (b.center.x - ox) * ppu; w.py = (b.min.y - oy) * ppu;
                float x = b.center.x;
                if (Mathf.Abs(x - w.lastX) > 2f) w.lastX = x;   // la han lanzado o llevado: no hay pisadas por el aire
                else if (Mathf.Abs(x - w.lastX) >= 0.2f)
                {
                    w.lastX = x; w.foot = !w.foot;
                    if (GroundUnder(w.px + (w.foot ? 2f : -2f), w.py, out int gx, out int gy)) Print(ref w, gx, gy);
                }
                walkers[at] = w;
            }
        }

        private bool GroundUnder(float px, float py, out int gx, out int gy)
        {
            gx = Mathf.RoundToInt(px); gy = 0;
            for (int d = 3; d > -7; d--) { int y = Mathf.RoundToInt(py) + d; if (land.SolidPx(gx, y) && !land.SolidPx(gx, y + 1)) { gy = y; return true; } }
            return false;
        }

        private void Print(ref Walker w, int gx, int gy)
        {
            var cur = BiomeManager.Instance != null ? BiomeManager.Instance.Current : null; if (cur == null) return;
            // En la cocina o el hemiciclo el suelo YA es rojo: ahí no se sabe qué es sangre
            bool redFloor = Bloody(cur.grassColor);
            Vector2 at = World(gx + 0.5f, gy + 0.5f);
            if (!redFloor)
            {
                int red = 0; for (int dx = -2; dx <= 2; dx++) for (int dy = 0; dy > -3; dy--) if (Bloody(land.ColorPx(gx + dx, gy + dy))) red++;
                if (red >= 4 && w.wet < 0.7f) w.wet = 1f;
            }
            if (w.wet > 0.08f)
            {
                DestructibleTerrain.StainAtWorld(at, new Color32(120, 8, 10, 255), 1, 0.35f + 0.5f * w.wet);
                DestructibleTerrain.StainAtWorld(at + new Vector2((w.foot ? 2f : -2f) / ppu, 0f), new Color32(120, 8, 10, 255), 0, 0.3f + 0.45f * w.wet);
                w.wet -= 0.075f; BloodPrints++;
            }
            if (SnowAt(at.x) > 0.8f) { TreadSnow(gx, gy + 1); SnowPrints++; }
            else if (biome == BiomeType.Desert || biome == BiomeType.Dump || (biome == BiomeType.Meadow && WeatherFx.Current is Weather.Lluvia or Weather.Tormenta))
            {
                var c = land.ColorPx(gx, gy); DestructibleTerrain.StainAtWorld(at, new Color32((byte)(c.r * 0.6f), (byte)(c.g * 0.58f), (byte)(c.b * 0.56f), 255), 1, 0.45f); SandPrints++;
            }
        }
    }
}
