using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;

namespace Ratms.Testing
{
    /// <summary>0.99.21 — papel "mezclas": andares, gas que arde, agua con corriente, cosas colgadas, espuma, derrumbe y granizo.</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunMixes()
        {
            Log("Papel: MEZCLAS, COLGADOS Y DEMÁS (0.99.21)");
            MatchRules.OverrideCollapse = true; MatchRules.OverrideMapEvents = false; MatchRules.OverrideDeathBlast = false; MatchRules.OverrideBarrels = 0;
            NetworkTurnManager.TestHangs = 4; NetworkTurnManager.TestSnail = false;
            NetworkTurnManager tm = null; yield return EnterCalmMatch(t => tm = t); if (finished) yield break;
            var land = DestructibleTerrain.First; Vector2 min = land.transform.position, size = land.WorldSize; var cam = CameraFollow.Instance;
            var bio = BiomeManager.Instance.Current.type;
            var list = tm.TestHangList();
            Log($"Colgados al empezar en {bio}: {list.Count} ({string.Join(", ", list.Select(h => h.kind))})");
            Check($"Colgados puestos → {list.Count}", list.Count > 0, "Colgados: no hay ninguno en el mapa (puede ser el mapa)");
            for (int i = 0; i < Mathf.Min(3, list.Count); i++) { cam?.FocusOnImpact(list[i].load, 3f); yield return new WaitForSeconds(1.2f); yield return Capture($"M0{i}_colgado_{list[i].kind}"); }

            // Un escenario llano, con pared de fondo a la vista
            var air = new Color32(0, 0, 0, 0); Vector2 o = min + size * 0.5f;
            DestructibleTerrain.TestFillRectWorld(o + new Vector2(-11f, -2f), o + new Vector2(11f, 7f), air);
            DestructibleTerrain.TestFillRectWorld(o + new Vector2(-11f, -4f), o + new Vector2(11f, -2f), new Color32(116, 82, 50, 255));
            yield return new WaitForSeconds(0.4f);
            void Put(NetworkPlayerMovement m, Vector2 at) { var b = m.GetComponent<Rigidbody2D>(); b.position = at; m.transform.position = at; b.linearVelocity = Vector2.zero; m.TestResetFallTracking(); }
            void Heal() { foreach (var m in NetworkPlayerMovement.All) if (m != null && !m.Health.IsDead.Value) m.Health.CurrentHealth.Value = 100; }
            var me = tm.CurrentRat; var rest = NetworkPlayerMovement.All.Where(m => m != null && m != me && !m.IsTestDummy).OrderBy(m => m.NetworkObjectId).ToList();
            float fy = o.y - 2f; for (int i = 0; i < rest.Count; i++) Put(rest[i], new Vector2(o.x + 6f + i * 1.2f, fy + 0.7f));

            // ---- andares ----
            Log("---- Andares ----");
            var ap = me.GetComponent<RatAppearance>(); var st0 = ap.Style; ulong look0 = ap.Look.Pack();
            foreach (var (name, body, peg, want) in new[] { ("gorda", RatLook.BodyType.Gorda, false, RatAppearance.Gait.Heavy), ("coja", RatLook.BodyType.Flaca, true, RatAppearance.Gait.Hop), ("enana", RatLook.BodyType.Enana, false, RatAppearance.Gait.Scurry) })
            {
                var l = RatLook.Unpack(look0); l.body = body; l.pegLeg = peg; ap.SetLook(l.Pack(), RatStyle.None);
                Put(me, new Vector2(o.x - 5f, fy + 0.7f)); yield return new WaitForSeconds(0.7f); cam?.FocusOnImpact(new Vector2(o.x - 3.5f, fy + 1f), 4f);
                int s0 = RatAppearance.Stomps, h0 = RatAppearance.Hops; float x0 = me.transform.position.x; me.TestInputX = 1f;
                yield return new WaitForSeconds(0.55f); yield return Capture($"M1_{name}_a"); yield return new WaitForSeconds(0.12f); yield return Capture($"M1_{name}_b"); yield return new WaitForSeconds(0.6f);
                me.TestInputX = 0f; int st = RatAppearance.Stomps - s0, hp = RatAppearance.Hops - h0; var g = ap.GaitNow;
                Check($"Anda la {name} → {g} · pisotones {st} · saltitos {hp} · avanza {me.transform.position.x - x0:0.0} u", g == want && (want != RatAppearance.Gait.Heavy || st > 1) && (want != RatAppearance.Gait.Hop || hp > 1) && me.transform.position.x - x0 > 0.8f, $"Andares: la {name} no anda a su manera");
            }
            me.TestInputX = null; ap.SetLook(look0, st0);

            // ---- gas + fuego ----
            Log("---- Gas y fuego ----");
            Heal(); Put(me, new Vector2(o.x - 8f, fy + 0.7f)); Put(rest[0], new Vector2(o.x, fy + 0.7f)); tm.Wind.Value = 0f;
            GasSystem.ServerRelease(new Vector2(o.x, fy + 0.8f), 12); yield return new WaitForSeconds(1.4f);
            cam?.FocusOnImpact(new Vector2(o.x, fy + 1f), 4f); yield return Capture("M2_gas"); int f0 = NetworkTurnManager.GasFires, v0 = rest[0].Health.CurrentHealth.Value;
            FireSystem.ServerIgnite(new Vector2(o.x - 0.8f, fy + 0.8f), Vector2.zero, 0.5f, 3); yield return new WaitForSeconds(0.55f); yield return Capture("M2_gas_arde"); yield return new WaitForSeconds(0.25f); yield return Capture("M2_gas_arde2"); yield return new WaitForSeconds(2.5f);
            Check($"Gas + fuego → {NetworkTurnManager.GasFires - f0} nubes prendidas · rata {v0} → {rest[0].Health.CurrentHealth.Value} · queda gas {GasSystem.Any}", NetworkTurnManager.GasFires > f0 && rest[0].Health.CurrentHealth.Value < v0, "Mezclas: el gas no arde");
            yield return new WaitForSeconds(4f);

            // ---- agua + corriente ----
            Log("---- Agua y corriente ----");
            Heal(); DestructibleTerrain.TestFillRectWorld(new Vector2(o.x - 3f, fy - 0.8f), new Vector2(o.x + 3f, fy + 0.02f), air); yield return new WaitForSeconds(0.3f);
            Put(rest[0], new Vector2(o.x - 1.5f, fy - 0.1f)); Put(rest[1], new Vector2(o.x + 1.8f, fy - 0.1f)); Put(rest[2], new Vector2(o.x + 5f, fy + 0.7f));
            for (int k = 0; k < 70 && !WaterPools.IsWater(new Vector2(o.x, fy - 0.45f)); k++) { for (int j = 0; j < 10; j++) WaterPools.Pour(new Vector2(o.x + Random.Range(-2.6f, 2.6f), fy + 0.3f)); yield return null; }
            yield return new WaitForSeconds(1.2f); Heal(); yield return null;
            int w0 = NetworkTurnManager.WaterShocks, a = rest[0].Health.CurrentHealth.Value, b2 = rest[1].Health.CurrentHealth.Value, c2 = rest[2].Health.CurrentHealth.Value;
            cam?.FocusOnImpact(new Vector2(o.x, fy), 3f); yield return new WaitForSeconds(0.4f);
            tm.ServerShock(new Vector2(o.x, fy - 0.4f)); yield return new WaitForSeconds(0.14f); yield return Capture("M3_calambre"); yield return new WaitForSeconds(0.8f);
            Check($"Calambre → {NetworkTurnManager.WaterShocks - w0} ratas · dentro {a}→{rest[0].Health.CurrentHealth.Value} y {b2}→{rest[1].Health.CurrentHealth.Value} · en seco {c2}→{rest[2].Health.CurrentHealth.Value}",
                rest[0].Health.CurrentHealth.Value < a && rest[1].Health.CurrentHealth.Value < b2 && rest[2].Health.CurrentHealth.Value == c2, "Mezclas: el agua no pasa bien la corriente");
            WaterPools.Clear(); DestructibleTerrain.TestFillRectWorld(new Vector2(o.x - 3f, fy - 0.8f), new Vector2(o.x + 3f, fy), new Color32(116, 82, 50, 255)); yield return new WaitForSeconds(0.4f);

            // ---- colgados ----
            Log("---- Colgados ----");
            Heal(); DestructibleTerrain.TestFillRectWorld(o + new Vector2(-6f, 3.2f), o + new Vector2(2f, 4.4f), new Color32(104, 74, 46, 255)); yield return new WaitForSeconds(0.4f);
            Put(me, new Vector2(o.x - 9f, fy + 0.7f)); Put(rest[0], new Vector2(o.x - 4f, fy + 0.7f)); Put(rest[1], new Vector2(o.x, fy + 0.7f)); Put(rest[2], new Vector2(o.x + 7f, fy + 0.7f));
            tm.TestAddHang(NetworkTurnManager.HangKind.Lamp, o + new Vector2(-4f, 3.3f), 1.3f, 1); tm.TestAddHang(NetworkTurnManager.HangKind.Rock, o + new Vector2(0f, 3.3f), 1.1f, 1); tm.TestAddHang(NetworkTurnManager.HangKind.Crane, new Vector2(o.x + 5.25f, fy), 0.9f, 1);
            yield return new WaitForSeconds(1f); cam?.FocusOnImpact(o + new Vector2(1f, 0.6f), 9f); yield return new WaitForSeconds(0.8f); yield return Capture("M4_colgados");
            int n0 = tm.HangCount, hit0 = NetworkTurnManager.HangsHit, l0 = NetworkTurnManager.HangsLanded; int r0 = rest[0].Health.CurrentHealth.Value, r1 = rest[1].Health.CurrentHealth.Value, r2 = rest[2].Health.CurrentHealth.Value;
            tm.ServerShotLine(o + new Vector2(-9f, 2.6f), o + new Vector2(-3f, 2.6f)); yield return new WaitForSeconds(0.28f); yield return Capture("M4_cae_lampara"); yield return new WaitForSeconds(0.5f); yield return Capture("M4_lampara_rota"); yield return new WaitForSeconds(1f);
            tm.ServerShotLine(o + new Vector2(-2f, 2.7f), o + new Vector2(2f, 2.7f)); tm.ServerShotLine(o + new Vector2(5.5f, 1.4f), o + new Vector2(9f, 1.4f)); yield return new WaitForSeconds(0.75f); yield return Capture("M4_cae_roca_y_caja"); yield return new WaitForSeconds(2.5f); yield return Capture("M4_despues");
            Check($"Colgados: {n0} → {tm.HangCount} · caen {NetworkTurnManager.HangsLanded - l0} · golpean {NetworkTurnManager.HangsHit - hit0} · vidas {r0}→{rest[0].Health.CurrentHealth.Value}, {r1}→{rest[1].Health.CurrentHealth.Value}, {r2}→{rest[2].Health.CurrentHealth.Value}",
                NetworkTurnManager.HangsLanded - l0 == 3 && rest[0].Health.CurrentHealth.Value < r0 && rest[1].Health.CurrentHealth.Value < r1 && rest[2].Health.CurrentHealth.Value < r2, "Colgados: no caen o no aplastan");

            // ---- espuma en un túnel ----
            Log("---- Espuma ----");
            Heal(); foreach (var m in rest) if (m != null && !m.Health.IsDead.Value) Put(m, new Vector2(o.x + 8f, fy + 0.8f)); Put(me, new Vector2(o.x - 9f, fy + 0.8f));
            DestructibleTerrain.TestFillRectWorld(o + new Vector2(-6f, -3.8f), o + new Vector2(6f, 4.6f), air); DestructibleTerrain.TestFillRectWorld(o + new Vector2(-6f, -3.8f), o + new Vector2(6f, 2f), new Color32(104, 74, 46, 255));
            DestructibleTerrain.TestFillRectWorld(o + new Vector2(-5f, -1.2f), o + new Vector2(5f, 0.1f), air); yield return new WaitForSeconds(0.5f);
            var snap = DestructibleTerrain.TestSnapshot(); Vector2 fc = o + new Vector2(0f, -0.7f); int[] hash = new int[2]; float ms = 0f;
            for (int k = 0; k < 2; k++) { DestructibleTerrain.TestRestore(snap); var sw = System.Diagnostics.Stopwatch.StartNew(); for (int s = 0; s < 8; s++) DestructibleTerrain.FillFoamAll(fc, 0.35f + s * 0.22f); ms = (float)sw.Elapsed.TotalMilliseconds / 8f; hash[k] = DestructibleTerrain.SolidHash(); }
            DestructibleTerrain.TestRestore(snap); yield return new WaitForSeconds(0.2f); cam?.FocusOnImpact(fc, 6f);
            for (int s = 0; s < 8; s++) { NetworkDestructibleTerrain.Instance.ServerFoam(fc, 0.35f + s * 0.22f); yield return new WaitForSeconds(0.16f); if (s == 4) yield return Capture("M5_espuma_creciendo"); }
            yield return Capture("M5_espuma_tunel"); yield return new WaitForSeconds(1.2f);
            bool side = DestructibleTerrain.IsSolidAtWorld(fc + Vector2.right * 2.2f), wall = hash[0] == hash[1];
            Check($"Espuma en túnel → se alarga {side} · dos veces igual {wall} · {ms:0.0} ms por paso", side && wall, "Espuma: no se adapta al hueco o no sale siempre igual");
            NetworkDestructibleTerrain.Instance.ServerFoam(o + new Vector2(-2f, 3.2f), 1.6f); yield return new WaitForSeconds(0.5f); yield return Capture("M5_espuma_al_aire");

            // ---- derrumbe ----
            Log("---- Derrumbe ----");
            DestructibleTerrain.TestFillRectWorld(o + new Vector2(-6f, -2f), o + new Vector2(6f, 6.5f), air);
            for (int i = 0; i < 10; i++) DestructibleTerrain.TestFillRectWorld(o + new Vector2(-2.4f, -2f + i * 0.6f), o + new Vector2(2.4f, -1.4f + i * 0.6f), i % 2 == 0 ? new Color32(132, 94, 56, 255) : new Color32(112, 78, 46, 255), anchor: false);
            yield return new WaitForSeconds(0.5f); cam?.FocusOnImpact(o, 8f); int bo = Fx.Boulders;
            tm.ServerBlast(o + new Vector2(-1.8f, -1.2f), 2.2f, 0, 0f); yield return WaitFor(() => land.Slumping, 3f, "que se derrumbe", fatal: false);
            for (int i = 0; i < 5; i++) { yield return new WaitForSeconds(i == 0 ? 0.2f : 0.22f); yield return Capture($"M6_derrumbe{i}"); }
            yield return new WaitForSeconds(1.5f); Check($"Derrumbe → {Fx.Boulders - bo} pedruscos sueltos", Fx.Boulders > bo, "Derrumbe: no suelta pedruscos");

            // ---- granizo ----
            Log("---- Granizo ----");
            Heal(); foreach (var m in rest) if (m != null && !m.Health.IsDead.Value) { var q = m.GetComponent<RatAppearance>(); var l = q.Look; l.hat = RatLook.HatType.Brodie; q.SetLook(l.Pack(), q.Style); }
            int b0 = HailFx.Bounces, d0 = NetworkTurnManager.HailDents, k0 = HailFx.Bonks; FindFirstObjectByType<BiomeSyncer>().ServerSetWeather(Weather.Granizo);
            cam?.FocusOnImpact(new Vector2(o.x + 7f, fy + 1f), 14f); yield return new WaitForSeconds(2.5f); yield return Capture("M7_granizo_a"); yield return new WaitForSeconds(3f); yield return Capture("M7_granizo_b");
            yield return WaitFor(() => NetworkTurnManager.HailDents > d0, 14f, "una abolladura", fatal: false);
            Check($"Granizo → botes {HailFx.Bounces - b0} · en ratas {HailFx.Bonks - k0} · abolladuras {NetworkTurnManager.HailDents - d0}", HailFx.Bounces - b0 > 20 && NetworkTurnManager.HailDents > d0, "Granizo: no rebota o no abolla");
            Finish(problems.Count == 0 ? null : $"{problems.Count} comprobaciones fallan");
        }
    }
}
