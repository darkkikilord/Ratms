using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>0.99.6 — Prueba de las armas grandes ("big"): los dos helicópteros, la MOAB con su radiación y el gusano. Con "bigfx", géiser, pegamento, espuma, bazuca y dinamita.</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunBig(bool effects)
        {
            Log(effects ? "Papel: EFECTOS DE ARMAS (0.99.6)" : "Papel: ARMAS GRANDES (0.99.6)");
            MatchRules.OverrideCollapse = true;
            NetworkTurnManager tm = null;
            yield return EnterCalmMatch(t => tm = t);
            if (finished) yield break;
            var terr = DestructibleTerrain.First;
            var ndt = NetworkDestructibleTerrain.Instance;
            var gen = FindFirstObjectByType<TerrainGenerator>();
            Vector2 min = terr.transform.position, size = terr.WorldSize;
            NetworkPlayerMovement rat = null; NetworkTrenchArsenal trench = null; WeaponsMenuUI weapons = null; NetworkHealth me = null, foe = null;
            var tan = new Color32(168, 124, 78, 255); var grass = new Color32(96, 156, 62, 255);

            Vector2 Ground(float x) { Vector2 p = new Vector2(x, min.y + size.y - 0.3f); while (p.y > min.y && !DestructibleTerrain.IsSolidAtWorld(p)) p.y -= 0.05f; return p; }

            // Mapa nuevo, llano de lado a lado, con mi rata y la diana en su sitio
            IEnumerator Stage(W w, float foeDx)
            {
                gen.RegenerateSameSeed();
                DestructibleTerrain.SlumpMovedSum = DestructibleTerrain.SlumpFallenSum = 0;
                DestructibleTerrain.TestFillRectWorld(min, min + size, new Color32(0, 0, 0, 0));
                DestructibleTerrain.TestFillRectWorld(min + new Vector2(1f, 0f), min + new Vector2(size.x - 1f, size.y * 0.42f), tan, anchor: false);
                DestructibleTerrain.TestFillRectWorld(min + new Vector2(1f, size.y * 0.42f), min + new Vector2(size.x - 1f, size.y * 0.42f + 0.25f), grass, anchor: false);
                yield return new WaitForSeconds(0.2f);
                yield return WaitFor(() => tm.CurrentRat != null && !tm.InTransition.Value && !tm.CurrentRat.FiredThisTurn, 40f, "un turno libre", fatal: false);
                rat = tm.CurrentRat; me = rat.GetComponent<NetworkHealth>();
                trench = rat.GetComponent<NetworkTrenchArsenal>(); weapons = rat.GetComponentInChildren<WeaponsMenuUI>(true);
                foe = null;
                float cx = min.x + size.x * 0.5f, side = 0f;
                foreach (var h in FindObjectsByType<NetworkHealth>(FindObjectsSortMode.None))
                {
                    if (!h.IsSpawned || h.IsDead.Value) continue;
                    var mv = h.GetComponent<NetworkPlayerMovement>();
                    float x;
                    if (mv == rat) x = cx - 6f;
                    else if (mv.TeamIndex.Value != rat.TeamIndex.Value && foe == null) { foe = h; x = cx - 6f + foeDx; }
                    else { x = min.x + 4f + side; side += 2f; }
                    mv.ForceMoveClientRpc(Ground(x) + Vector2.up * 0.6f);
                    h.CurrentHealth.Value = 150;
                }
                yield return new WaitForSeconds(0.9f);
                tm.TestGiveAmmo(rat.TeamIndex.Value, w, 1);
                rat.TestInputX = 0.02f; yield return null; rat.TestInputX = 0f;
                weapons.SelectedIndexNet.Value = (int)w;
                yield return new WaitForSeconds(0.4f);
            }
            IEnumerator TurnOver(string what, float max)
            {
                float t0 = Time.time; ulong id = rat.NetworkObjectId;
                yield return WaitFor(() => tm.CurrentRatId.Value != id || tm.InTransition.Value, max, "que acabe el turno de " + what, fatal: false);
                Log($"{what}: el turno acaba a los {Time.time - t0:F1} s");
                rat.TestInputX = null;
            }
            float worst = 0f; int frames = 0; float sum = 0f; bool meter = false;
            // Los tirones, con culpable: qué partes medidas se llevaron el tiempo de ese fotograma
            string lastPerf = ""; int gc0 = 0;
            IEnumerator Hitches()
            {
                PerfProbe.On = true;
                while (!finished)
                {
                    PerfProbe.Reset(); gc0 = System.GC.CollectionCount(0);
                    yield return null;
                    string now = PerfProbe.Report(false, 1, 5);
                    if (Time.unscaledDeltaTime > 0.15f) Log($"TIRÓN de {Time.unscaledDeltaTime * 1000f:F0} ms (medido: {meter}, basura: {System.GC.CollectionCount(0) - gc0}) · este:{now}\n   · el de antes:{lastPerf}");
                    lastPerf = now;
                }
            }
            StartCoroutine(Hitches());
            IEnumerator Meter() { while (!finished) { if (meter) { float d = Time.unscaledDeltaTime; worst = Mathf.Max(worst, d); sum += d; frames++; } yield return null; } }
            StartCoroutine(Meter());
            void Begin() { worst = 0f; sum = 0f; frames = 0; meter = true; }
            string End() { meter = false; return $"{frames / Mathf.Max(0.001f, sum):F0} FPS, peor fotograma {worst * 1000f:F0} ms"; }

            if (effects) { yield return BigEffects(tm, Stage, () => rat, () => trench, () => foe, Ground); yield break; }

            // ---- Helicóptero con granada ----
            yield return Stage(W.HeliGrenade, 9f);
            int ammo = tm.AmmoOf(rat.TeamIndex.Value, W.HeliGrenade);
            rat.TestPressFire();
            yield return WaitFor(() => trench.HeliMode.Value == 1, 2f, "el helicóptero", fatal: false);
            yield return new WaitForSeconds(1.6f);
            trench.TestHeliInput = Vector2.zero;
            yield return Capture("H01_heli_llega");
            trench.TestHeliInput = new Vector2(1f, 0f);
            yield return WaitFor(() => trench.HeliPos.x > foe.BodyCenter.x - 5.5f, 6f, "llegar a la diana", fatal: false);
            for (float t = 0f; t < 3f; t += Time.deltaTime)   // corrige hasta que la parábola caiga en la diana
            {
                float dx = foe.BodyCenter.x - trench.TestHeliLanding().x;
                trench.TestHeliInput = new Vector2(0f, Mathf.Clamp(dx, -1f, 1f));
                if (Mathf.Abs(dx) < 0.3f && t > 0.7f) break;
                yield return null;
            }
            trench.TestHeliInput = Vector2.zero;
            yield return Capture("H02_heli_apunta");
            int hp = foe.CurrentHealth.Value;
            Vector2 heliAt = trench.HeliPos;
            trench.TestHeliFire = true;
            yield return new WaitForSeconds(0.7f);
            yield return Capture("H03_granada_cae");
            Check($"Helicóptero → vuela {heliAt.x - me.BodyCenter.x:F1} u desde la rata y gasta {ammo - tm.AmmoOf(rat.TeamIndex.Value, W.HeliGrenade)}", heliAt.x - me.BodyCenter.x > 3f && ammo - tm.AmmoOf(rat.TeamIndex.Value, W.HeliGrenade) == 1, "Helicóptero: no vuela o no gasta munición");
            yield return WaitFor(() => foe.CurrentHealth.Value < hp, 4f, "la explosión", fatal: false);
            yield return new WaitForSeconds(0.1f);
            yield return Capture("H04_granada_bum");
            Check($"Granada del helicóptero → quita {hp - foe.CurrentHealth.Value}", hp - foe.CurrentHealth.Value > 0, "Helicóptero: la granada no hace daño");
            yield return TurnOver("Helicóptero con granada", 12f);

            // ---- Helicóptero con metralleta ----
            yield return Stage(W.HeliGun, 9f);
            rat.TestPressFire();
            yield return new WaitForSeconds(1.6f);
            trench.TestHeliInput = new Vector2(1f, 0f);
            yield return WaitFor(() => trench.HeliPos.x > foe.BodyCenter.x - 5f, 6f, "llegar a la diana", fatal: false);
            // Corrige la puntería hasta tener la diana en la mira
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                float a = Vector2.SignedAngle(trench.HeliAimDir, foe.BodyCenter - HeliView.Muzzle(trench.HeliPos, true));
                trench.TestHeliInput = new Vector2(0f, Mathf.Clamp(a * 0.25f, -1f, 1f));
                if (Mathf.Abs(a) < 0.7f && t > 0.8f) break;
                yield return null;
            }
            trench.TestHeliInput = Vector2.zero;
            hp = foe.CurrentHealth.Value;
            Begin();
            trench.TestHeliFire = true;
            yield return new WaitForSeconds(0.8f);
            yield return Capture("H05_metralla");
            yield return WaitFor(() => trench.HeliMode.Value == 0, 8f, "vaciar el cargador", fatal: false);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("H06_se_va");
            Check($"Metralleta del helicóptero → quita {hp - foe.CurrentHealth.Value} (tope 60) · {End()}", hp - foe.CurrentHealth.Value >= 8 && hp - foe.CurrentHealth.Value <= 60, "Helicóptero: la metralleta no hace daño o hace de más");
            yield return TurnOver("Helicóptero con metralleta", 8f);

            // ---- Gusano ----
            yield return Stage(W.Worm, 8f);
            hp = foe.CurrentHealth.Value;
            int solid0 = DestructibleTerrain.TestSnapshot().Count(c => c.a == 255);
            Vector2 start = me.BodyCenter;
            Begin();
            rat.TestPressFire();
            yield return WaitFor(() => rat.WormOn.Value, 2f, "el gusano", fatal: false);
            rat.TestWormInput = new Vector2(1f, -0.8f);
            yield return new WaitForSeconds(0.55f);
            yield return Capture("G01_gusano_entra");
            rat.TestWormInput = new Vector2(1f, 0.9f);
            yield return new WaitForSeconds(0.4f);
            yield return Capture("G02_gusano_cava");
            for (float t = 0f; t < 1.4f && foe.CurrentHealth.Value == hp && rat.WormOn.Value; t += Time.deltaTime) { rat.TestWormInput = (foe.BodyCenter - me.BodyCenter).normalized; yield return null; }
            yield return Capture("G03_gusano_embiste");
            rat.TestWormInput = new Vector2(1f, -0.3f);
            yield return new WaitForSeconds(0.9f);
            yield return Capture("G04_gusano_salta");
            rat.TestWormInput = new Vector2(-1f, -0.25f);
            yield return WaitFor(() => !rat.WormOn.Value, 6f, "que acabe el gusano", fatal: false);
            string perf = End();
            Vector2 stop = me.BodyCenter;
            yield return new WaitForSeconds(0.35f);
            yield return Capture("G05_se_baja");
            Check($"Gusano → quita {hp - foe.CurrentHealth.Value} a quien embiste · {perf}", hp - foe.CurrentHealth.Value >= 24, "Gusano: no hace daño");
            yield return WaitFor(() => !ndt.CollapseBusy, 8f, "el derrumbe", fatal: false);
            yield return new WaitForSeconds(0.6f);
            yield return Capture("G06_derrumbe");
            int eaten = solid0 - DestructibleTerrain.TestSnapshot().Count(c => c.a == 255);
            Check($"Gusano → se ha comido {eaten} píxeles, avanza {Mathf.Abs(stop.x - start.x):F1} u · tierra sin apoyo al acabar: {terr.TestLoose()} celdas · derrumbe de {DestructibleTerrain.SlumpMovedSum}", eaten > 20000 && terr.TestLoose() <= 6, "Gusano: no deja túnel o queda tierra en el aire");
            Check($"Gusano → la rata queda bien (en tierra firme: {!DestructibleTerrain.IsSolidAtWorld(me.BodyCenter)}, viva: {!me.IsDead.Value}, choca: {!rat.GetComponent<Collider2D>().isTrigger})", !DestructibleTerrain.IsSolidAtWorld(me.BodyCenter) && !me.IsDead.Value && !rat.GetComponent<Collider2D>().isTrigger, "Gusano: la rata se queda enterrada o sin chocar");
            yield return TurnOver("Gusano", 10f);

            // ---- Gusano a ras de suelo: el techo del túnel se tiene que hundir ----
            yield return Stage(W.Worm, 25f);
            float roof = min.y + size.y * 0.42f - 2.6f;
            rat.TestPressFire();
            yield return WaitFor(() => rat.WormOn.Value, 2f, "el gusano", fatal: false);
            while (rat.WormOn.Value)
            {
                rat.TestWormInput = new Vector2(1f, Mathf.Clamp((roof - me.BodyCenter.y) * 0.8f, -1f, 1f));
                yield return null;
            }
            yield return Capture("G07_tunel_ras");
            yield return WaitFor(() => terr.Slumping, 3f, "que ceda el techo", fatal: false);
            yield return new WaitForSeconds(0.3f);
            yield return Capture("G08_cede");
            yield return WaitFor(() => !ndt.CollapseBusy, 8f, "que se pose", fatal: false);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("G09_hundido");
            Check($"Gusano a ras de suelo → se hunden {DestructibleTerrain.SlumpFallenSum} píxeles · la rata: viva {!me.IsDead.Value}, enterrada {DestructibleTerrain.IsSolidAtWorld(me.BodyCenter)}", DestructibleTerrain.SlumpFallenSum > 5000 && !DestructibleTerrain.IsSolidAtWorld(me.BodyCenter), "Gusano: el techo del túnel no se hunde o entierra a la rata");
            yield return TurnOver("Gusano a ras de suelo", 10f);

            // ---- MOAB ----
            yield return Stage(W.Moab, 13f);
            // Las cuatro bombas, cayendo a la vez (solo dibujo)
            for (int i = 0; i < 4; i++) { Vector2 c = Camera.main.transform.position; MoabBomb.Drop(c + new Vector2(-7.5f + i * 5f, 8f), c + new Vector2(-7.5f + i * 5f, -6f), 1, 0f, 3f, i); }
            yield return new WaitForSeconds(1.2f); yield return Capture("M00_las_cuatro"); yield return new WaitForSeconds(2f);
            hp = foe.CurrentHealth.Value;
            float gx = foe.BodyCenter.x;
            trench.TestClickTarget = foe.BodyCenter;
            yield return WaitFor(() => FindFirstObjectByType<PlaneFlyby>() is { } j && j.GetComponent<SpriteRenderer>().enabled && Mathf.Abs(j.transform.position.x - gx) < 5f, 3f, "el reactor", fatal: false);
            yield return Capture("M00_reactor");
            yield return new WaitForSeconds(0.9f);
            yield return Capture("M01_moab_cae");
            yield return WaitFor(() => WhiteFlash.Level > 0.5f, 6f, "el fogonazo", fatal: false);
            Begin();
            yield return Capture("M02_fogonazo");
            Check($"MOAB → de lleno quita {hp - foe.CurrentHealth.Value}", hp - foe.CurrentHealth.Value == 90, "MOAB: no quita 90");
            yield return new WaitForSeconds(0.9f);
            yield return Capture("M03_bola");
            yield return new WaitForSeconds(1.2f);
            yield return Capture("M04_hongo");
            yield return new WaitForSeconds(1.4f);
            yield return Capture("M05_hongo_grande");
            string mp = End();
            yield return new WaitForSeconds(0.8f);
            Check($"MOAB → en total ha quitado {hp - foe.CurrentHealth.Value}", hp - foe.CurrentHealth.Value is >= 90 and <= 100, "MOAB: la caída suma daño");
            Vector2 bottom = Ground(gx);
            Check($"MOAB → cráter de {min.y + size.y * 0.42f - bottom.y:F1} u de hondo · {mp} · {Fx.Alive} partículas", min.y + size.y * 0.42f - bottom.y > 3f, "MOAB: el cráter es pequeño");
            yield return TurnOver("MOAB", 14f);
            Check($"Radiación → {tm.RadiationZones} zona", tm.RadiationZones == 1, "MOAB: no deja radiación");
            foe = FindObjectsByType<NetworkHealth>(FindObjectsSortMode.None).First(h => h.IsSpawned && !h.IsDead.Value);
            foe.CurrentHealth.Value = 150;
            foe.GetComponent<NetworkPlayerMovement>().ForceMoveClientRpc(Ground(gx) + Vector2.up * 0.6f);
            yield return new WaitForSeconds(2.2f);
            CameraFollow.Instance?.FocusOnImpact(new Vector3(gx, bottom.y + 2f, 0f), 6f, 8f);
            yield return new WaitForSeconds(1.2f);
            yield return Capture("M06_radiacion");
            hp = foe.CurrentHealth.Value;
            tm.TestRadiationTurnEnd();
            yield return new WaitForSeconds(0.2f);
            Check($"Radiación → quita {hp - foe.CurrentHealth.Value} al acabar el turno", hp - foe.CurrentHealth.Value == NetworkTurnManager.RadDamage, "MOAB: la radiación no hace daño");
            for (int i = 0; i < 5; i++) tm.TestRadiationTurnEnd();
            Check($"Radiación → se acaba ({tm.RadiationZones} zonas)", tm.RadiationZones == 0, "MOAB: la radiación no se va");
            int crate = Arsenal050.ReadyIds().Count(w => w == W.Moab);
            Check($"MOAB → munición de serie {MatchRules.DefaultAmmo(W.Moab)}, en cajas {crate}", MatchRules.DefaultAmmo(W.Moab) == 0 && crate == 1, "MOAB: no sale solo en cajas");
            Finish(null);
        }

        // ==============================================================
        //  ONLINE: el cliente usa el gusano y el helicóptero; el anfitrión los tiene que ver
        // ==============================================================
        private int bigTurn, resyncsBefore;

        private IEnumerator ClientBigWeapon(NetworkPlayerMovement rat, int which)
        {
            var weapons = rat.GetComponentInChildren<WeaponsMenuUI>(true);
            var trench = rat.GetComponent<NetworkTrenchArsenal>();
            weapons.SelectedIndexNet.Value = (int)(which == 0 ? W.Worm : W.HeliGun);
            yield return new WaitForSeconds(0.5f);
            rat.TestPressFire();
            if (which == 0)
            {
                resyncsBefore = NetworkDestructibleTerrain.Resyncs;
                yield return WaitFor(() => rat.WormOn.Value, 2f, "el gusano (cliente)", fatal: false);
                rat.TestWormInput = new Vector2(rat.FacingRight ? 1f : -1f, -0.35f);
                yield return new WaitForSeconds(2f);
                yield return Capture("C06_cliente_gusano");
                yield return WaitFor(() => !rat.WormOn.Value, 6f, "que acabe el gusano (cliente)", fatal: false);
                yield return new WaitForSeconds(1.5f);
                bool buried = DestructibleTerrain.IsSolidAtWorld(rat.GetComponent<NetworkHealth>().BodyCenter);
                Check($"Cliente: gusano → al bajar no quedo enterrada: {!buried}", !buried, "Online: el gusano deja enterrada a la rata del cliente");
                yield break;
            }
            Check($"Cliente: tras el gusano mi mapa es el del anfitrión (correcciones: {NetworkDestructibleTerrain.Resyncs - resyncsBefore})", NetworkDestructibleTerrain.Resyncs == resyncsBefore, "Online: el túnel del gusano no sale igual en los dos PCs");
            yield return new WaitForSeconds(1.6f);
            trench.TestHeliInput = new Vector2(1f, 0.2f);
            trench.TestHeliFire = true;
            yield return new WaitForSeconds(1.2f);
            yield return Capture("C07_cliente_helicoptero");
            yield return WaitFor(() => trench.HeliMode.Value == 0, 16f, "que se vaya el helicóptero (cliente)", fatal: false);
            trench.TestHeliInput = null;
        }

        /// <summary>(Anfitrión) Apunta que ve el gusano y el helicóptero del otro PC.</summary>
        private IEnumerator BigWatcher()
        {
            bool worm = false, heli = false;
            while (!finished && !(worm && heli))
            {
                foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
                {
                    if (!m.IsSpawned || m.IsOwner) continue;
                    var tr = m.GetComponent<NetworkTrenchArsenal>();
                    if (!worm && m.WormOn.Value)
                    {
                        worm = true;
                        yield return new WaitForSeconds(2f);
                        yield return Capture("M06_host_ve_gusano");
                        Check("Anfitrión: veo el gusano del cliente", FindFirstObjectByType<WormView>() != null, "Online: el anfitrión no ve el gusano");
                    }
                    if (!heli && tr != null && tr.HeliMode.Value != 0)
                    {
                        heli = true;
                        yield return new WaitForSeconds(2.6f);
                        yield return Capture("M07_host_ve_helicoptero");
                        Check("Anfitrión: veo el helicóptero del cliente", FindFirstObjectByType<HeliView>() != null, "Online: el anfitrión no ve el helicóptero");
                    }
                }
                yield return null;
            }
        }

        private IEnumerator BigEffects(NetworkTurnManager tm, System.Func<W, float, IEnumerator> stage, System.Func<NetworkPlayerMovement> rat, System.Func<NetworkTrenchArsenal> trench, System.Func<NetworkHealth> foe, System.Func<float, Vector2> ground)
        {
            yield return stage(W.Geyser, 7f);
            trench().TestClickTarget = foe().BodyCenter;
            yield return new WaitForSeconds(1.15f);
            yield return Capture("E01_geiser");
            yield return new WaitForSeconds(0.9f);
            yield return Capture("E02_geiser_alto");
            yield return new WaitForSeconds(2.4f);
            yield return Capture("E03_geiser_fin");
            yield return stage(W.Glue, 4f);
            NetworkGadget Throw(NetworkGadget.Kind k, Vector2 at, Vector2 v)
            {
                var g = trench().TestSpawnGadget(k, at);
                if (g != null) g.ServerInit(v);
                return g;
            }
            Throw(NetworkGadget.Kind.Glue, foe().BodyCenter + new Vector2(-0.4f, 2f), Vector2.down * 3f);
            yield return WaitFor(() => foe().GetComponent<NetworkPlayerMovement>().Glued.Value, 4f, "pringar a la diana", fatal: false);
            CameraFollow.Instance?.FocusOnImpact(foe().BodyCenter, 5f);
            yield return new WaitForSeconds(0.25f);
            yield return Capture("E04_pega");
            yield return new WaitForSeconds(1.1f);
            foe().PushClientRpc(new Vector2(2.2f, 3.2f), 0.5f);
            yield return new WaitForSeconds(0.22f);
            yield return Capture("E05_pega_estira");
            yield return new WaitForSeconds(1.5f);
            Vector2 at = ground(foe().BodyCenter.x + 5f);
            Throw(NetworkGadget.Kind.Foam, at + Vector2.up * 1.2f, Vector2.down * 2f);
            CameraFollow.Instance?.FocusOnImpact(at + Vector2.up, 5f);
            yield return new WaitForSeconds(0.95f);
            yield return Capture("E06_espuma_crece");
            yield return new WaitForSeconds(1.5f);
            yield return Capture("E07_espuma");
            yield return stage(W.Bazooka, 9f);
            rat().TestSetAim(38f);
            rat().TestPressFire();
            yield return new WaitForSeconds(0.75f);
            rat().TestReleaseFire();
            yield return new WaitForSeconds(0.55f);
            yield return Capture("E08_bazuca");
            yield return WaitFor(() => tm.InTransition.Value, 12f, "que acabe el turno", fatal: false);
            yield return stage(W.Dynamite, 9f);
            rat().TestPressFire();
            yield return new WaitForSeconds(1.4f);
            yield return Capture("E09_dinamita");
            Finish(null);
        }
    }
}
