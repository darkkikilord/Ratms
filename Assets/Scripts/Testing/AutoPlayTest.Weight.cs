using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>1.0 — papel "peso": coz, cañón al rojo, recargas, sombreros al viento, aspiradora y caña.</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunWeight()
        {
            Log("Papel: ARMAS QUE PESAN (1.0)");
            MatchRules.OverrideLocalTeams = 2; MatchRules.OverrideRatsPerTeam = 3; MatchRules.OverrideTurnSeconds = 600;
            MatchRules.OverrideSuddenDeathSeconds = 0f; MatchRules.OverrideCrateChance = 0f; MatchRules.OverrideMapEvents = false; MatchRules.OverrideBarrels = 0;
            MatchRules.OverrideDeathBlast = false; MatchRules.OverrideMutilations = true; MatchRules.Game = GameMode.Normal; NetworkTurnManager.TestSnail = false;
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 20f, "el menú");
            yield return new WaitForSeconds(1.5f);
            mm.OnPlay(); yield return new WaitForSeconds(0.4f); mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null, 30f, "entrar en la partida");
            yield return WaitFor(() => tm != null && tm.CurrentRatId.Value != ulong.MaxValue, 20f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);
            var land = DestructibleTerrain.First; float lx = land.transform.position.x, lw = land.WorldSize.x;
            void Put(NetworkPlayerMovement m, Vector2 at) { var b = m.GetComponent<Rigidbody2D>(); b.position = at; m.transform.position = at; b.linearVelocity = Vector2.zero; }
            // Un tablado llano en lo alto, con sitio a los dos lados
            float x0 = lx + lw * 0.5f - 7f, y0 = -99f; for (float d = -1f; d < 15f; d += 0.3f) y0 = Mathf.Max(y0, Weather050.GroundBelow(x0 + d, land));
            void Floor() { for (float d = -0.5f; d < 15f; d += 0.7f) DestructibleTerrain.CarveAllAt(new Vector2(x0 + d, y0 + 1.4f), 1f); DestructibleTerrain.TestFillRectWorld(new Vector2(x0 - 1f, y0 - 0.1f), new Vector2(x0 + 15f, y0 + 0.4f), new Color32(150, 118, 84, 255), anchor: true); }
            Floor(); yield return new WaitForSeconds(0.4f);

            var home = NetworkPlayerMovement.All.Where(m => m != null).ToDictionary(m => m, m => (Vector2)m.transform.position);
            NetworkPlayerMovement me = null, foe = null; WeaponsMenuUI menu = null; NetworkHealth fh = null;
            IEnumerator Ready(string what, float dist, bool small = false)
            {
                Log($"---- {what} ----");
                yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null && !tm.CurrentRat.FiredThisTurn, 15f, "turno libre", fatal: false);
                if (tm.CurrentRat != null && tm.CurrentRat.FiredThisTurn) { tm.TestEndTurnServer(); yield return new WaitForSeconds(1f); yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 15f, "otro turno", fatal: false); }
                me = tm.CurrentRat; menu = me.GetComponentInChildren<WeaponsMenuUI>();
                foe = NetworkPlayerMovement.All.Where(m => m != null && m != me && m.TeamIndex.Value != me.TeamIndex.Value && !m.Health.IsDead.Value).OrderByDescending(m => m.Health.CurrentHealth.Value).First(); fh = foe.Health;
                foreach (var w in new[] { W.Shotgun, W.MachineGun, W.Sniper, W.Bow, W.Mortar, W.Vacuum, W.Rod }) tm.TestGiveAmmo(me.TeamIndex.Value, w, 5);
                var l = RatLook.Random(new System.Random(5)); l.hat = RatLook.HatType.Chistera; if (small) l.body = RatLook.BodyType.Enana;
                me.LookCode.Value = l.Pack();
                foreach (var kv in home) if (kv.Key != null && kv.Key != me && kv.Key != foe && !kv.Key.Health.IsDead.Value) Put(kv.Key, kv.Value + Vector2.up * 0.3f);   // las demás, a su casa: amontonadas picaban ellas
                Put(me, new Vector2(x0 + 2f, y0 + 1f)); Put(foe, new Vector2(x0 + 2f + dist, y0 + 1f)); yield return new WaitForSeconds(1.2f);
                me.TestFace(true); AimAt(me, fh.BodyCenter);
            }
            IEnumerator Fire(float hold = 0.1f) { me.TestPressFire(); yield return new WaitForSeconds(hold); me.TestReleaseFire(); }
            void Select(W w) => menu.SelectedIndexNet.Value = (int)w;

            // ---- recargas: todas, una detrás de otra ----
            yield return Ready("Recargas", 9f);
            int loads0 = WeaponFeel.TestLoads; var list = new[] { W.Bazooka, W.Shotgun, W.Bow, W.MachineGun, W.Sniper, W.Mortar, W.Grenade, W.Bat, W.Pistol };
            foreach (var w in list)
            {
                Select(w); yield return new WaitForSeconds(0.45f);
                if (w is W.Bazooka or W.Shotgun or W.Bow or W.Grenade) yield return CloseupWithColliders(me, $"P0_{w}", size: 1.6f, overlay: false);
                yield return new WaitForSeconds(0.5f);
            }
            Check($"Recargas → {WeaponFeel.TestLoads - loads0} de {list.Length}", WeaponFeel.TestLoads - loads0 >= list.Length, "Recargas: alguna no sale");

            // ---- coz y sombrero ----
            yield return Ready("Escopeta: coz y sombrero", 1.7f);
            { var l = RatLook.Random(new System.Random(8)); l.hat = RatLook.HatType.Chistera; foe.LookCode.Value = l.Pack(); }
            Select(W.Shotgun); yield return new WaitForSeconds(1.4f); WeaponFeel.TestBack = 0f; int hats = WeaponFeel.TestHats; Vector2 was = me.transform.position;
            AimAt(me, fh.BodyCenter + Vector2.up * 1.3f); yield return Fire(); yield return new WaitForSeconds(0.12f); yield return CloseupWithColliders(me, "P1_coz", size: 2.4f, overlay: false);
            yield return new WaitForSeconds(1f); yield return Capture("P1b_sombrero");
            Check($"Coz → el dibujo retrocede {WeaponFeel.TestBack:0.00} u y la rata de verdad se mueve {Mathf.Abs(me.transform.position.x - was.x):0.00}", WeaponFeel.TestBack > 0.08f && Mathf.Abs(me.transform.position.x - was.x) < 0.1f, "Coz: no se ve, o mueve a la rata de verdad");
            Check($"Sombreros que vuelan: {WeaponFeel.TestHats - hats}", WeaponFeel.TestHats > hats, "Sombrero: no vuela");

            // ---- pequeña con francotirador ----
            yield return Ready("La enana y el fusil", 8f, small: true);
            int sat = WeaponFeel.TestSat; Select(W.Sniper); yield return new WaitForSeconds(1.2f); AimAt(me, fh.BodyCenter + Vector2.up * 3f);
            yield return Fire(); yield return new WaitForSeconds(0.3f); yield return CloseupWithColliders(me, "P2_de_culo", size: 1.6f, overlay: false);
            Check($"La pequeña acaba de culo: {WeaponFeel.TestSat - sat}", WeaponFeel.TestSat > sat, "Coz: la pequeña ni se inmuta");

            // ---- metralleta al rojo ----
            yield return Ready("Cañón al rojo", 9f);
            WeaponFeel.TestHeat = 0f; Select(W.MachineGun); yield return new WaitForSeconds(1.2f); AimAt(me, fh.BodyCenter + Vector2.up * 4f);
            yield return Fire(1.5f); yield return new WaitForSeconds(0.5f); yield return CloseupWithColliders(me, "P3_al_rojo", size: 1.8f, overlay: false);
            Check($"Cañón al rojo → {WeaponFeel.TestHeat:0.00}", WeaponFeel.TestHeat > 0.5f, "Cañón: no se calienta");

            // ---- aspiradora: vacía y llena ----
            for (int pass = 0; pass < 2; pass++)
            {
                yield return Ready(pass == 0 ? "Aspiradora, suelo limpio" : "Aspiradora, suelo hecho un asco", 5f); Floor();
                BodyParts.TestClear(); FireSystem.TestClearAll(); WaterSystem.TestClearAll(); yield return new WaitForSeconds(0.5f);
                Select(W.Vacuum); int limbs = tm.LimbCount;
                if (pass == 1)
                {
                    tm.DropLimbsServer(fh, new byte[] { 0, 1, 2, 3 }, new byte[] { 1, 2, 3, 0 }, new Vector2(x0 + 4.5f, y0 + 1.5f), 0f);
                    for (int i = 0; i < 5; i++) Fx.Gibs(new Vector2(x0 + 4f + i * 0.5f, y0 + 1.5f));
                    WaterSystem.ServerSpray(new Vector2(x0 + 4.5f, y0 + 1.5f), Vector2.zero, 1f, 60); FireSystem.ServerIgnite(new Vector2(x0 + 5f, y0 + 1f), Vector2.zero, 1.5f, 10);
                    yield return new WaitForSeconds(1.2f); limbs = tm.LimbCount;
                }
                AimAt(me, fh.BodyCenter); yield return new WaitForSeconds(0.3f); int hp = fh.CurrentHealth.Value; float fx0 = fh.BodyCenter.x;
                yield return Fire(); yield return new WaitForSeconds(1.2f); yield return Capture($"P4_{pass}_traga"); yield return new WaitForSeconds(1.45f); yield return Capture($"P5_{pass}_escupe"); yield return new WaitForSeconds(1.5f);
                int lost = hp - fh.CurrentHealth.Value;
                Check($"Aspiradora → depósito {NetworkTrenchArsenal.TestDirt * 100f:0} % · quita {lost} · la empuja {Mathf.Abs(fh.BodyCenter.x - fx0):0.0} u · partes {limbs} → {tm.LimbCount}",
                      pass == 0 ? lost is > 3 and < 20 : lost >= 15 && NetworkTrenchArsenal.TestDirt > 0.4f && tm.LimbCount > 0, "Aspiradora: el daño no va con la porquería");
            }

            // ---- caña: rata, caja y parte ----
            yield return Ready("Caña: a una rata", 7f); Floor(); fh.HealServer(100);
            Select(W.Rod); AimAt(me, fh.BodyCenter); yield return new WaitForSeconds(0.4f); float far = Vector2.Distance(fh.BodyCenter, me.Health.BodyCenter);
            yield return Fire(); yield return new WaitForSeconds(0.55f); yield return Capture("P6_pica"); yield return new WaitForSeconds(0.6f); yield return Capture("P7_tira"); yield return new WaitForSeconds(1.6f);
            float near = Vector2.Distance(fh.BodyCenter, me.Health.BodyCenter);
            Check($"Caña → engancha {NetworkTrenchArsenal.TestHook}: de {far:0.0} a {near:0.0} u", near < 2.4f && far > 5f, "Caña: no trae a la rata");
            yield return Ready("Caña: a una caja", 13f);
            tm.SpawnItemServer(NetworkTurnManager.ItemKind.HealthCrate, 0, new Vector2(x0 + 8f, y0 + 0.6f)); yield return new WaitForSeconds(1.2f);
            int boxes = tm.ItemCount(NetworkTurnManager.ItemKind.HealthCrate); Select(W.Rod); AimAt(me, new Vector2(x0 + 8f, y0 + 0.3f)); yield return new WaitForSeconds(0.4f);
            yield return Fire(); yield return new WaitForSeconds(3f);
            Check($"Caña → engancha {NetworkTrenchArsenal.TestHook}: cajas {boxes} → {tm.ItemCount(NetworkTurnManager.ItemKind.HealthCrate)}", tm.ItemCount(NetworkTurnManager.ItemKind.HealthCrate) < boxes, "Caña: no trae la caja");
            // Con agua en medio: se rompe el hilo encima
            if (WaterDeathZone.Current != null)
            {
                yield return Ready("Caña: con agua en medio", 9f); float sea = WaterDeathZone.Current.SurfaceY;
                for (float x = x0 + 5f; x < x0 + 8f; x += 0.5f) for (float y = y0 + 1f; y > sea - 1.5f; y -= 0.6f) DestructibleTerrain.CarveAllAt(new Vector2(x, y), 0.8f);
                Put(foe, new Vector2(x0 + 11f, y0 + 1f)); yield return new WaitForSeconds(1.5f);
                Select(W.Rod); AimAt(me, fh.BodyCenter); yield return new WaitForSeconds(0.4f); yield return Fire(); yield return new WaitForSeconds(1.3f); yield return Capture("P8_al_agua"); yield return new WaitForSeconds(3f);
                Check($"Caña → {NetworkTrenchArsenal.TestHook} · muerta: {fh == null || fh.IsDead.Value}", fh == null || fh.IsDead.Value, "Caña: la rata no cae al agua");
            }
            Finish(null);
        }
    }
}
