using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>0.99.25 — papel "estados": castillos, colina, helada, teletransporte, veneno, fuego, pegamento y cura (por partes: -statePart 0..3).</summary>
    public partial class AutoPlayTest
    {
        private static bool TeleTo(NetworkTeleport t, Vector2 at) { t.TestTarget = at; bool ok = t.TryTeleport(); t.TestTarget = null; return ok; }

        private IEnumerator RunStates25() { yield return States25Parts(); if (!finished) Finish(null); }
        private IEnumerator States25Parts()
        {
            Log("Papel: CASTILLOS, COLINA, HELADA Y LO QUE LES PASA (0.99.25)");
            MatchRules.OverrideMapEvents = false; MatchRules.OverrideDeathBlast = false; MatchRules.OverrideBarrels = 0; MatchRules.OverrideCollapse = false; MatchRules.OverrideMutilations = false; MatchRules.OverrideParachute = false;
            int part = 3; var argv = System.Environment.GetCommandLineArgs(); for (int i = 0; i < argv.Length - 1; i++) if (argv[i] == "-statePart") int.TryParse(argv[i + 1], out part);
            if (part == 2) FrostFx.TestSpeed = 7f;
            NetworkTurnManager tm = null; yield return EnterCalmMatch(t => tm = t, part == 0 ? GameMode.Fuertes : part == 1 ? GameMode.Colina : GameMode.Normal, part == 2 ? Weather.Helada : Weather.Despejado); if (finished) yield break;
            var land = DestructibleTerrain.First; Vector2 low = land.transform.position; var cam = CameraFollow.Instance; float ppu = land.PixelsPerUnit;
            void Put(NetworkPlayerMovement m, Vector2 at) { var b = m.GetComponent<Rigidbody2D>(); b.position = at; m.transform.position = at; b.linearVelocity = Vector2.zero; m.TestResetFallTracking(); }
            IEnumerator Shot(string n, Vector2 at, float size)
            {
                var c = Camera.main; bool was = cam != null && cam.enabled; if (cam != null) cam.enabled = false; float s0 = c.orthographicSize; var p0 = c.transform.position;
                c.orthographicSize = size; c.transform.position = new Vector3(at.x, at.y, p0.z); yield return Capture(n); c.orthographicSize = s0; c.transform.position = p0; if (cam != null) cam.enabled = was;
            }
            float? Floor(float x, float from) { bool air = false; for (float y = from; y > low.y + 1f; y -= 0.04f) { bool s = DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y)); if (!s) air = true; else if (air) return y; } return null; }
            var rats = NetworkPlayerMovement.All.Where(m => m != null && !m.IsTestDummy).ToList();

            if (part == 0)
            {
                yield return new WaitForSeconds(1.5f); Check($"Castillos {TerrainGenerator.Forts.Count} · banderas en las torres {FlagPoles.OnForts} · pendones {FortShow.Banners}", TerrainGenerator.Forts.Count == 2 && FlagPoles.OnForts == 2 && FortShow.Banners == 4, "Castillos: faltan banderas o pendones");
                var f = TerrainGenerator.Forts[0]; var g = TerrainGenerator.Forts[1]; Vector2 C(TerrainGenerator.Fort q) => low + q.box.center / ppu;
                yield return Shot("E0_castillo_izq", C(f), 4.4f); yield return Shot("E0_castillo_der", C(g), 4.4f); yield return Shot("E0_mapa", low + land.WorldSize * 0.5f, land.WorldSize.x * 0.29f);
                int stuck = rats.Count(m => DestructibleTerrain.IsSolidAtWorld(m.Health.BodyCenter)); Check($"Ratas dentro de la piedra: {stuck}", stuck == 0, "Castillos: ratas dentro del muro");
                Vector2 wall = C(g) + new Vector2(0.4f, 0.6f); tm.GetComponent<NetworkDestructibleTerrain>(); int b0 = FortShow.BlocksThrown; NetworkDestructibleTerrain.Instance.ServerCarveAt(wall, 1.1f); Fx.Explosion(wall, 1.1f);
                for (int i = 0; i < 5; i++) { yield return Shot($"E0_golpe_{i}", C(g), 4.4f); yield return new WaitForSeconds(0.12f); }
                Vector2 tower = low + new Vector2(g.towers[0].x, g.towers[0].y - 20) / ppu; int flags = FlagPoles.OnForts; NetworkDestructibleTerrain.Instance.ServerCarveAt(tower, 1f); yield return new WaitForSeconds(1.5f); yield return Shot("E0_torre", C(g), 4.4f);
                Check($"Un bombazo en el muro → sillares {FortShow.BlocksThrown - b0} · pendones {FortShow.Banners}", FortShow.BlocksThrown - b0 > 8, "Castillos: no saltan sillares");
                yield return new WaitForSeconds(3f); yield return Shot("E0_ruina", C(g), 4.4f); yield break;
            }

            if (part == 1)
            {
                yield return new WaitForSeconds(1.2f); Vector2 hill = tm.HillPos.Value; float foot = Floor(hill.x + 5f, hill.y + 4f) ?? hill.y; bool under = DestructibleTerrain.IsSolidAtWorld(hill + Vector2.down * 0.1f);
                Check($"Colina en {hill}: pisa suelo {under} · {hill.y - foot:F1} u sobre lo de al lado · teñido {HillShow.TestTint:P0}", under && HillShow.TestTint > 0.8f, "Colina: la bandera no pisa o no se tiñe"); yield return Shot("E1_colina_libre", hill + Vector2.up * 0.8f, 3.6f);
                int stuck = rats.Count(m => DestructibleTerrain.IsSolidAtWorld(m.Health.BodyCenter)); Check($"Ratas enterradas por la cima: {stuck}", stuck == 0, "Colina: entierra ratas");
                for (int turn = 0; turn < 2; turn++)
                {
                    yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 20f, "turno", fatal: false); var r = tm.CurrentRat; int team = r.TeamIndex.Value, before = tm.HillScore[team], t0 = HillShow.Takeovers; foreach (var m in rats) if (m != r && Vector2.Distance(m.transform.position, hill) < 3.2f && Floor(hill.x + (m.TeamIndex.Value == 0 ? -4f : 4f), hill.y + 5f) is float fl && fl > hill.y - 2.5f) Put(m, new Vector2(hill.x + (m.TeamIndex.Value == 0 ? -4f : 4f) + m.NetworkObjectId % 2, (Floor(hill.x + (m.TeamIndex.Value == 0 ? -4f : 4f) + m.NetworkObjectId % 2, hill.y + 5f) ?? hill.y) + 0.5f));
                    Put(r, tm.HillPos.Value + new Vector2(-0.7f, 0.7f)); yield return new WaitForSeconds(1.3f); yield return Shot($"E1_dentro_{turn}", hill + Vector2.up * 0.8f, 3.6f); tm.TestEndTurnServer();
                    for (int i = 0; i < 7; i++) { yield return Shot($"E1_cambia_{turn}_{i}", hill + Vector2.up * 0.8f, 3.6f); yield return new WaitForSeconds(0.2f); }
                    yield return new WaitForSeconds(1f); Check($"Equipo {team} acaba en la cima → puntos {before} a {tm.HillScore[team]} · dueña {HillShow.Owner} · conquistas {HillShow.Takeovers - t0}", tm.HillScore[team] == before + 1 && HillShow.Owner == team && HillShow.Takeovers == t0 + 1, "Colina: no cambia de dueña"); yield return Shot($"E1_ganada_{turn}", hill + Vector2.up * 0.8f, 3.6f);
                }
                float y0 = tm.HillPos.Value.y; NetworkDestructibleTerrain.Instance.ServerCarveAt(tm.HillPos.Value, 1.2f); yield return new WaitForSeconds(0.5f); yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 20f, "turno", fatal: false); tm.TestEndTurnServer(); yield return new WaitForSeconds(2f);
                Check($"Le vuelo el suelo → la bandera baja {y0 - tm.HillPos.Value.y:F1} u", y0 - tm.HillPos.Value.y > 0.3f, "Colina: la bandera se queda en el aire"); yield return Shot("E1_hundida", tm.HillPos.Value + Vector2.up * 0.8f, 3.6f); yield break;
            }

            if (part == 2)
            {
                var me = tm.CurrentRat; yield return Shot("E2_helada_0", me.Health.BodyCenter + Vector2.up * 0.5f, 3f); yield return new WaitForSeconds(3f); yield return Shot("E2_helada_1", me.Health.BodyCenter + Vector2.up * 0.5f, 3f); yield return new WaitForSeconds(5f);
                for (int i = 0; i < 4; i++) { yield return Shot($"E2_tirita_{i}", me.Health.BodyCenter + Vector2.up * 0.4f, 2f); yield return new WaitForSeconds(0.35f); }
                yield return Shot("E2_mapa", me.Health.BodyCenter, 7f); var fx = FindFirstObjectByType<FrostFx>(); int hp = rats.Sum(m => m.Health.CurrentHealth.Value); var ice = fx.TestIcicle(); int d0 = FrostFx.Dropped;
                if (!ice.HasValue)   // este mapa no tiene techos: hago uno
                    Log("  (sin techos en este mapa: no hay carámbanos)");
                else { yield return Shot("E2_carambanos", ice.Value + Vector2.down * 0.8f, 3f); fx.TestDrop(ice.Value); for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.17f); yield return Shot($"E2_cae_{i}", ice.Value + Vector2.down * 0.8f, 3f); } }
                yield return new WaitForSeconds(0.8f); Check($"Helada → cristales {FrostFx.Crystals} · carámbanos {FrostFx.Icicles} · se han soltado {FrostFx.Dropped - d0} · vaho {RatAppearance.TestBreaths} · vida perdida {hp - rats.Sum(m => m.Health.CurrentHealth.Value)}", FrostFx.Crystals > 20 && RatAppearance.TestBreaths > 2 && (!ice.HasValue || FrostFx.Dropped > d0) && hp == rats.Sum(m => m.Health.CurrentHealth.Value), "Helada: no se nota o hace daño"); yield break;
            }

            {
                Vector2 o = low + land.WorldSize * 0.5f; float fy = o.y - 2f; void Fill(float x0, float y0, float x1, float y1, Color32 c) => DestructibleTerrain.TestFillRectWorld(o + new Vector2(x0, y0), o + new Vector2(x1, y1), c); Fill(-14f, -2f, 14f, 8f, new Color32(0, 0, 0, 0)); Fill(-14f, -5f, 14f, -2f, new Color32(116, 82, 50, 255));
                var me = tm.CurrentRat; var rest = rats.Where(m => m != me).ToList(); Put(me, new Vector2(o.x - 4f, fy + 0.4f)); for (int i = 0; i < rest.Count; i++) Put(rest[i], new Vector2(o.x - 1f + i * 2f, fy + 0.4f)); yield return new WaitForSeconds(1f);
                // ---- estados ----
                rest[0].Health.PoisonServer(3); rest[1].GlueServer(); yield return new WaitForSeconds(0.6f); int hp = rest[2].Health.CurrentHealth.Value; tm.BurningFxClientRpc(rest[2].NetworkObjectId);
                for (int i = 0; i < 8; i++) { if (i == 4) tm.BurningFxClientRpc(rest[2].NetworkObjectId); yield return Shot($"E3_estados_{i}", new Vector2(o.x + 1f, fy + 0.7f), 1.9f); yield return new WaitForSeconds(0.24f); }
                yield return new WaitForSeconds(2.5f); yield return Shot("E3_estados_luego", new Vector2(o.x + 1f, fy + 0.7f), 1.9f);
                Check($"Estados → arden {RatAppearance.TestBurns} · babean {RatAppearance.TestDrools} · tiran del pegamento {RatAppearance.TestStrains}", RatAppearance.TestBurns > 0 && RatAppearance.TestDrools > 0 && RatAppearance.TestStrains > 0, "Estados: alguno no se ve");
                // ---- cura ----
                me.Health.CurrentHealth.Value = 55; me.Health.PoisonServer(2); yield return new WaitForSeconds(0.4f); var menu = me.GetComponentInChildren<WeaponsMenuUI>(); if (tm.AmmoOf(me.TeamIndex.Value, W.Medkit) == 0) tm.TestGiveAmmo(me.TeamIndex.Value, W.Medkit, 1); if (tm.AmmoOf(me.TeamIndex.Value, W.Teleport) == 0) tm.TestGiveAmmo(me.TeamIndex.Value, W.Teleport, 1);
                menu.SelectedIndexNet.Value = (int)W.Medkit; yield return new WaitForSeconds(0.3f); me.TestPressFire(); yield return null; me.TestReleaseFire();
                for (int i = 0; i < 9; i++) { yield return Shot($"E3_cura_{i}", me.Health.BodyCenter + Vector2.up * 0.25f, 1.4f); yield return new WaitForSeconds(0.1f); }
                yield return new WaitForSeconds(1f); yield return Shot("E3_cura_luego", me.Health.BodyCenter + Vector2.up * 0.25f, 1.4f); Check($"Botiquín → vida 55 a {me.Health.CurrentHealth.Value} · vendas {me.Health.Wraps.Value} · veneno {me.Health.PoisonTurns.Value}", me.Health.CurrentHealth.Value == 85 && me.Health.Wraps.Value && me.Health.PoisonTurns.Value == 0, "Cura: no cura o no venda");
                foreach (var m in rest) { m.UnglueServer(false); m.Health.Wraps.Value = true; } yield return new WaitForSeconds(0.6f); yield return Shot("E3_vendadas", new Vector2(o.x + 1f, fy + 0.7f), 1.9f);
                // ---- teletransporte ----
                yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null && !tm.CurrentRat.FiredThisTurn, 25f, "turno para el teletransporte", fatal: false); me = tm.CurrentRat; var tele = me.GetComponent<NetworkTeleport>(); Put(me, new Vector2(o.x - 6f, fy + 0.4f)); yield return new WaitForSeconds(0.7f); if (tm.AmmoOf(me.TeamIndex.Value, W.Teleport) == 0) tm.TestGiveAmmo(me.TeamIndex.Value, W.Teleport, 1);
                me.GetComponentInChildren<WeaponsMenuUI>().SelectedIndexNet.Value = (int)W.Teleport; yield return new WaitForSeconds(0.4f); Vector2 a = me.Health.BodyCenter, dest = a + new Vector2(3.4f, 0.1f); foreach (var m in rats) if (m != me) Put(m, new Vector2(o.x + 6f + m.NetworkObjectId % 4, fy + 0.4f)); yield return new WaitForSeconds(0.3f);
                bool ok = TeleTo(tele, dest); for (int i = 0; i < 9; i++) { yield return Shot($"E3_tele_{i}", (a + dest) * 0.5f + Vector2.up * 0.4f, 2.1f); yield return new WaitForSeconds(0.06f); }
                yield return new WaitForSeconds(0.8f); yield return Shot("E3_tele_luego", (a + dest) * 0.5f + Vector2.up * 0.4f, 2.1f); bool seen = me.GetComponentsInChildren<Renderer>().All(r => !r.forceRenderingOff);
                Check($"Teletransporte → {ok} · cubitos {TeleShow.Cubes} · a {Vector2.Distance(me.Health.BodyCenter, dest):F2} u de donde decía · se vuelve a ver {seen}", ok && TeleShow.Cubes > 20 && seen && Vector2.Distance(me.Health.BodyCenter, dest) < 0.6f, "Teletransporte: no llega o no se vuelve a ver");
            }
        }
    }
}
