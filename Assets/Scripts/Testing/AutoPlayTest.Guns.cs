using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>0.99.22 — papel "armas": patas que agarran, explosiones distintas, chorro, balas, aire, flechas y números.</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunGuns()
        {
            Log("Papel: ARMAS QUE SE NOTAN (0.99.22)");
            MatchRules.OverrideMapEvents = false; MatchRules.OverrideDeathBlast = false; MatchRules.OverrideBarrels = 0; MatchRules.OverrideCollapse = false; MatchRules.OverrideMutilations = false; NetworkTurnManager.TestSnail = false; NetworkTurnManager.TestHangs = 0;
            NetworkTurnManager tm = null; yield return EnterCalmMatch(t => tm = t); if (finished) yield break;
            var land = DestructibleTerrain.First; Vector2 o = (Vector2)land.transform.position + land.WorldSize * 0.5f; var cam = CameraFollow.Instance;
            float fy = o.y - 2f; var air = new Color32(0, 0, 0, 0); var dirt = new Color32(116, 82, 50, 255);
            void Floor() { DestructibleTerrain.TestFillRectWorld(o + new Vector2(-11f, -2f), o + new Vector2(11f, 7f), air); DestructibleTerrain.TestFillRectWorld(o + new Vector2(-11f, -5f), o + new Vector2(11f, -2f), dirt); }
            void Put(NetworkPlayerMovement m, Vector2 at) { var b = m.GetComponent<Rigidbody2D>(); b.position = at; m.transform.position = at; b.linearVelocity = Vector2.zero; m.TestResetFallTracking(); }
            void Heal() { foreach (var m in NetworkPlayerMovement.All) if (m != null && !m.Health.IsDead.Value) m.Health.CurrentHealth.Value = 100; }
            Floor(); yield return new WaitForSeconds(0.4f);
            NetworkPlayerMovement me = null, foe = null; WeaponsMenuUI menu = null;
            IEnumerator Ready(string what, float dist, bool last = false)
            {
                Log($"---- {what} ----"); Floor();
                yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 15f, "turno libre", fatal: false);
                if (tm.CurrentRat != null && tm.CurrentRat.FiredThisTurn) { tm.TestEndTurnServer(); yield return new WaitForSeconds(1f); yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null && !tm.CurrentRat.FiredThisTurn, 15f, "turno nuevo", fatal: false); }
                me = tm.CurrentRat; menu = me.GetComponentInChildren<WeaponsMenuUI>(); Heal();
                var rest = NetworkPlayerMovement.All.Where(m => m != null && m != me && !m.Health.IsDead.Value).OrderBy(m => m.TeamIndex.Value == me.TeamIndex.Value).ToList(); foe = rest[0];
                Put(me, new Vector2(o.x - 4f, fy + 0.7f)); Put(foe, new Vector2(o.x - 4f + dist, fy + 0.7f)); for (int i = 1; i < rest.Count; i++) Put(rest[i], new Vector2(o.x + 9f + i * 0.8f, fy + 0.7f));
                foreach (var w in new[] { W.Shotgun, W.MachineGun, W.Sniper, W.Bow, W.Mortar, W.Flamethrower, W.Fan, W.Magnet, W.Boomerang, W.Dynamite, W.Pistol, W.Bayonet }) tm.TestGiveAmmo(me.TeamIndex.Value, w, 5);
                yield return new WaitForSeconds(0.9f); me.TestFace(true); me.TestSetAim(0f); cam?.FocusOnImpact(new Vector2(o.x - 1f, fy + 1f), 8f);
            }
            int part = -1; var argv = System.Environment.GetCommandLineArgs(); for (int i = 0; i < argv.Length - 1; i++) if (argv[i] == "-gunsPart") int.TryParse(argv[i + 1], out part);   // en trozos, para lanzarlos a la vez
            bool P(int n) => part < 0 || part == n;
            void Select(W w) => menu.SelectedIndexNet.Value = (int)w;
            IEnumerator Fire(float hold = 0.1f) { me.TestPressFire(); yield return new WaitForSeconds(hold); me.TestReleaseFire(); }

            // ---- las patas ----
            if (P(0))
            {
                yield return Ready("Agarre", 9f);
                var ap = me.GetComponent<RatAppearance>(); int held = 0, two = 0;
                foreach (var w in new[] { W.Bazooka, W.MachineGun, W.Shotgun, W.Sniper, W.Flamethrower, W.Bow, W.Bat, W.Bayonet, W.Pistol, W.Dynamite, W.Grenade, W.Mortar, W.Fan, W.Drill, W.WaterGun, W.Shovel })
                {
                    Select(w); me.TestSetAim(12f); yield return new WaitForSeconds(1.35f);
                    int n = WeaponFeel.TestPaws(me); if (n > 0) held++; if (n > 1) two++;
                    yield return CloseupWithColliders(me, $"G0_{w}", size: 1.25f, overlay: false);
                    if (w == W.Bazooka) { me.TestSetAim(70f); yield return new WaitForSeconds(0.4f); yield return CloseupWithColliders(me, "G0_Bazooka_arriba", size: 1.25f, overlay: false); me.TestSetAim(-45f); yield return new WaitForSeconds(0.4f); yield return CloseupWithColliders(me, "G0_Bazooka_abajo", size: 1.25f, overlay: false); me.TestFace(false); me.TestSetAim(12f); yield return new WaitForSeconds(0.4f); yield return CloseupWithColliders(me, "G0_Bazooka_izq", size: 1.25f, overlay: false); me.TestFace(true); }
                    if (n == 0) Log($"  sin patas: {w}");
                }
                Check($"Armas agarradas: {held} de 16 · a dos patas {two}", held == 16 && two >= 11, "Agarre: hay armas que flotan");
                Select(W.None); yield return new WaitForSeconds(0.4f); Check($"Sin arma → {WeaponFeel.TestPaws(me)} patas sueltas", WeaponFeel.TestPaws(me) == 0, "Agarre: se quedan patas colgando sin arma");
            }

            // ---- explosiones, una al lado de otra ----
            if (P(1))
            {
                yield return Ready("Explosiones", 12f); Put(me, new Vector2(o.x - 10f, fy + 0.7f)); cam?.FocusOnImpact(new Vector2(o.x, fy + 1.5f), 12f); yield return new WaitForSeconds(0.6f);
                foreach (var (kind, r) in new[] { (Fx.Blast.Rocket, 2.5f), (Fx.Blast.Grenade, 2.5f), (Fx.Blast.Dynamite, 3.2f) })
                {
                    Fx.Explosion(new Vector2(o.x, fy + 0.15f), r, kind);
                    yield return new WaitForSeconds(0.06f); yield return Capture($"G1_{kind}_a"); yield return new WaitForSeconds(0.12f); yield return Capture($"G1_{kind}_b"); yield return new WaitForSeconds(0.25f); yield return Capture($"G1_{kind}_c"); yield return new WaitForSeconds(3f);
                }

                // ---- balas ----
                int tr = Fx.Tracers, ca = Fx.Casings, ho = Fx.Holes, nu = WorldDamagePopup.TestNumbers, me0 = WorldDamagePopup.TestMerged;
                yield return Ready("Metralleta", 5f); Select(W.MachineGun); yield return new WaitForSeconds(1.2f); int hp0 = foe.Health.CurrentHealth.Value; yield return Fire();
                yield return new WaitForSeconds(0.25f); yield return Capture("G2_metralleta_a"); yield return new WaitForSeconds(0.3f); yield return Capture("G2_metralleta_b"); yield return new WaitForSeconds(0.5f); yield return Capture("G2_metralleta_c");
                int lost = hp0 - foe.Health.CurrentHealth.Value;
                Check($"Ráfaga → trazos {Fx.Tracers - tr} · casquillos {Fx.Casings - ca} · números nuevos {WorldDamagePopup.TestNumbers - nu}, sumados {WorldDamagePopup.TestMerged - me0} · último «{WorldDamagePopup.TestLast}» · vida perdida {lost}",
                    Fx.Tracers - tr >= 14 && Fx.Casings - ca >= 10 && WorldDamagePopup.TestMerged > me0 && WorldDamagePopup.TestLast == lost.ToString(), "Balas: el número no suma bien la ráfaga");
                yield return new WaitForSeconds(1.5f);
                yield return Ready("Agujeros", 12f); Select(W.MachineGun); me.TestSetAim(-22f); yield return new WaitForSeconds(1.2f); yield return Fire(); yield return new WaitForSeconds(1.6f); cam?.FocusOnImpact(new Vector2(o.x - 1.5f, fy + 0.3f), 3f); yield return new WaitForSeconds(0.6f); yield return Capture("G2_agujeros");
                Check($"Agujeros de bala: {Fx.Holes - ho}", Fx.Holes - ho > 6, "Balas: no dejan agujeros");
                foreach (var w in new[] { W.Shotgun, W.Sniper }) { yield return Ready(w.ToString(), 7f); Select(w); yield return new WaitForSeconds(1.3f); yield return Fire(); yield return new WaitForSeconds(0.03f); yield return Capture($"G2_{w}_a"); yield return new WaitForSeconds(0.05f); yield return Capture($"G2_{w}_b"); yield return new WaitForSeconds(1.5f); }
            }

            // ---- lanzallamas ----
            if (P(2))
            {
                yield return Ready("Lanzallamas", 9f); Select(W.Flamethrower); me.TestSetAim(-6f); yield return new WaitForSeconds(1.1f);
                me.TestPressFire(); yield return new WaitForSeconds(0.45f); yield return Capture("G3_llamas_a"); for (int i = 0; i < 8; i++) { me.TestSetAim(-6f - i * 3f); yield return new WaitForSeconds(0.08f); }
                yield return Capture("G3_llamas_b"); yield return new WaitForSeconds(0.3f); me.TestReleaseFire(); yield return new WaitForSeconds(4.5f); yield return Capture("G3_quemado");

                // ---- ventilador e imán ----
                yield return Ready("Ventilador", 3f); Select(W.Fan); yield return new WaitForSeconds(0.6f); WeaponFeel.TestGaleTilt = 0f; yield return Fire(); yield return new WaitForSeconds(0.5f); yield return Capture("G4_ventilador_a"); yield return new WaitForSeconds(0.6f); yield return Capture("G4_ventilador_b");
                yield return new WaitForSeconds(1.6f); Check($"Ventilador → rata inclinada {WeaponFeel.TestGaleTilt:0}°", WeaponFeel.TestGaleTilt > 12f, "Ventilador: la rata no se inclina");
                yield return Ready("Imán", 9f); Select(W.Magnet); me.TestSetAim(35f); yield return new WaitForSeconds(0.6f); yield return Fire(0.35f); yield return new WaitForSeconds(2f); yield return Capture("G4_iman_a"); yield return new WaitForSeconds(0.5f); yield return Capture("G4_iman_b"); yield return new WaitForSeconds(6f);
            }

            // ---- flechas y bumerán ----
            if (P(3))
            {
                yield return Ready("Bumerán", 7f); Select(W.Boomerang); me.TestSetAim(12f); yield return new WaitForSeconds(0.9f); yield return Fire(); yield return new WaitForSeconds(0.25f); yield return Capture("G5_bumeran_a"); yield return new WaitForSeconds(0.25f); yield return Capture("G5_bumeran_b"); yield return new WaitForSeconds(3f);
                yield return Ready("Flecha al suelo", 12f); Select(W.Bow); me.TestSetAim(20f); yield return new WaitForSeconds(1.1f); yield return Fire(0.7f); yield return new WaitForSeconds(0.3f); yield return Capture("G5_flecha_vuela"); yield return new WaitForSeconds(1.6f); yield return Capture("G5_flecha_clavada"); yield return new WaitForSeconds(1.5f);
                yield return Ready("Flecha y pared", 4f); DestructibleTerrain.TestFillRectWorld(new Vector2(o.x + 1.2f, fy), new Vector2(o.x + 3f, fy + 5f), dirt); yield return new WaitForSeconds(0.3f);
                Select(W.Bow); me.TestSetAim(9f); yield return new WaitForSeconds(1.1f); int pins = NetworkPlayerMovement.TestPins; var victim = foe; yield return Fire(1.1f);
                yield return WaitFor(() => NetworkPlayerMovement.TestPins > pins, 3f, "que la clave", fatal: false); yield return new WaitForSeconds(0.7f); yield return Capture("G5_clavada");
                float y1 = victim.transform.position.y; yield return new WaitForSeconds(1f); float y2 = victim.transform.position.y;
                Check($"Clavada a la pared → {NetworkPlayerMovement.TestPins - pins} · sigue {victim.Pinned.Value} · se mueve {Mathf.Abs(y2 - y1):0.00}", victim.Pinned.Value && Mathf.Abs(y2 - y1) < 0.05f, "Flecha: no deja clavada a la rata");
                yield return new WaitForSeconds(3f); yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 12f, "turno", fatal: false);
                for (int i = 0; i < 6 && tm.CurrentRat != victim; i++) { tm.TestEndTurnServer(); yield return new WaitForSeconds(1.2f); yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 12f, "turno", fatal: false); }
                if (tm.CurrentRat == victim)
                {
                    yield return new WaitForSeconds(0.8f); bool still = victim.Pinned.Value; for (int i = 0; i < 3; i++) { victim.TestPressJump(); yield return new WaitForSeconds(0.35f); if (i == 1) yield return Capture("G5_tirones"); }
                    yield return new WaitForSeconds(1f); Check($"En su turno sigue clavada {still} y tras tres tirones se suelta → {!victim.Pinned.Value} · vida {victim.Health.CurrentHealth.Value}", still && !victim.Pinned.Value, "Flecha: no se puede soltar");
                }

                // ---- bayoneta por la espalda ----
                int Stab(NetworkPlayerMovement v, int from) => from - v.Health.CurrentHealth.Value;
                int[] hit = new int[2];
                for (int k = 0; k < 2; k++)
                {
                    yield return Ready(k == 0 ? "Bayoneta de frente" : "Bayoneta por la espalda", 0.85f); Select(W.Bayonet); yield return new WaitForSeconds(0.8f); foe.TestFace(k == 1); yield return new WaitForSeconds(0.3f);
                    int from = foe.Health.CurrentHealth.Value; yield return Fire(); yield return new WaitForSeconds(0.12f); if (k == 1) yield return Capture("G6_espalda"); yield return new WaitForSeconds(0.3f); hit[k] = Mathf.RoundToInt(Stab(foe, from) / me.Body.melee); yield return new WaitForSeconds(2f);
                }
                Check($"Bayoneta: de frente {hit[0]} · por la espalda {hit[1]}", hit[0] > 0 && Mathf.Abs(hit[1] - hit[0] * 2) <= 1, "Bayoneta: por la espalda no pega el doble");
            }

            // ---- números ----
            yield return Ready("Números", 3f); Put(foe, new Vector2(o.x - 1f, fy + 0.7f)); int q = 0;
            foreach (int d in new[] { 4, 22, 50, 90 }) { WorldDamagePopup.Spawn(new Vector3(o.x - 3f + q * 2f, fy + 2f, 0f), d, DamageType.Explosion); q++; }
            yield return new WaitForSeconds(0.3f); yield return Capture($"G7_numeros{part}");
            Finish(problems.Count == 0 ? null : $"{problems.Count} comprobaciones fallan");
        }
    }
}
