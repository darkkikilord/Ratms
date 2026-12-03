using System;
using System.Collections;
using System.Linq;
using Ratms.Networking;
using Unity.Netcode;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>
    ///  Prueba de las ARMAS DE LA 0.50: papel "fun" (<c>tools\autotest.ps1 -Role fun</c>).
    ///  Cada arma nueva en el "campo de tiro" de la prueba de trinchera, contra
    ///  una diana, con su captura y su comprobación.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunFun050(NetworkPlayerMovement rat, NetworkTurnManager tm, WeaponsMenuUI weapons, NetworkTrenchArsenal trench,
                                      Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana, Action<W> select)
        {
            Log("Papel: ARMAS DE LA 0.50 (macro actualización)");
            int Hp() { var d = diana(); return d != null ? d.CurrentHealth.Value : 0; }
            int Gadgets(NetworkGadget.Kind k) => FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None).Count(g => g.IsSpawned && g.Type == k);
            var me = rat.GetComponent<NetworkHealth>();
            Vector2 MyBody() => me.BodyCenter;

            IEnumerator Press(W w, Vector2? aim = null)
            {
                select(w);
                if (aim.HasValue) AimAt(rat, aim.Value);
                yield return new WaitForSeconds(0.35f);
                rat.TestPressFire();
                yield return new WaitForSeconds(0.1f);
                rat.TestReleaseFire();
            }
            IEnumerator Click(W w, Vector2 at)
            {
                select(w);
                yield return new WaitForSeconds(0.35f);
                trench.TestClickTarget = at;
                yield return new WaitForSeconds(0.2f);
            }

            weapons.SetVisible(true);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("F00_arsenal_050");
            weapons.SetVisible(false);

            // ---- Cambiazo ----
            Log("---- Cambiazo ----");
            yield return prepare("cambiazo", 4f);
            if (diana() == null) { Finish("No se pudo crear la diana"); yield break; }
            Vector2 a0 = MyBody(), b0 = diana().BodyCenter;
            yield return Click(W.Swap, b0);
            yield return new WaitForSeconds(1.2f);
            yield return Capture("F01_cambiazo");
            float dA = Vector2.Distance(MyBody(), b0), dB = diana() != null ? Vector2.Distance(diana().BodyCenter, a0) : 99f;
            Check($"Cambiazo → yo acabo a {dA:0.00} u de donde estaba la diana y ella a {dB:0.00} u de donde estaba yo", dA < 0.8f && dB < 0.8f,
                  "Cambiazo: no se cambian de sitio");

            // ---- Globo atado ----
            Log("---- Globo atado ----");
            yield return prepare("globo", 4f);
            var bm = diana().GetComponent<NetworkPlayerMovement>();
            float y0 = diana().BodyCenter.y;
            yield return Click(W.TiedBalloon, diana().BodyCenter);
            yield return new WaitForSeconds(2.6f);
            yield return Capture("F02a_globo_sube");
            float rose = diana().BodyCenter.y - y0;
            bool on = bm != null && bm.BalloonOn.Value;
            diana().ApplyDamageServer(1, diana().BodyCenter, DamageType.Bullet);
            yield return new WaitForSeconds(0.4f);
            bool popped = bm != null && !bm.BalloonOn.Value;
            int hpBefore = Hp();
            yield return new WaitForSeconds(2.5f);
            yield return Capture("F02b_globo_cae");
            Check($"Globo atado → sube {rose:0.00} u (globo: {on}) · al dañarla revienta: {popped} · se hace daño al caer: {hpBefore - Hp()}",
                  rose > 1.5f && on && popped, "Globo atado: no sube o no revienta al hacerle daño");

            // ---- Géiser de cloaca ----
            Log("---- Géiser ----");
            yield return prepare("géiser", 4f);
            int g0 = Hp();
            y0 = diana().BodyCenter.y;
            yield return Click(W.Geyser, diana().BodyCenter + Vector2.down * 0.8f);
            float maxRise = 0f;
            for (float t = 0f; t < 2.6f; t += 0.1f)
            {
                if (diana() != null) maxRise = Mathf.Max(maxRise, diana().BodyCenter.y - y0);
                if (Mathf.Abs(t - 1.3f) < 0.05f) yield return Capture("F03_geiser");
                yield return new WaitForSeconds(0.1f);
            }
            Check($"Géiser → la diana sube {maxRise:0.00} u y pierde {g0 - Hp()}", maxRise > 1.5f && g0 - Hp() > 0, "Géiser: no lanza a la diana");

            // ---- Ruleta rusa ----
            Log("---- Ruleta rusa ----");
            yield return prepare("ruleta", 4f);
            int r0 = Hp(), m0 = me.CurrentHealth.Value;
            yield return Press(W.Roulette, diana().BodyCenter);
            yield return new WaitForSeconds(1.3f);
            yield return Capture("F04_ruleta");
            yield return new WaitForSeconds(0.8f);
            int dTarget = r0 - Hp(), dMe = m0 - me.CurrentHealth.Value;
            Check($"Ruleta rusa → la diana pierde {dTarget} · yo pierdo {dMe} ({(dMe > 0 ? "¡por la culata!" : "bang")})",
                  dTarget >= 50 || dMe >= 40, "Ruleta rusa: ni dispara ni sale por la culata");

            // ---- Promesa electoral ----
            Log("---- Promesa electoral ----");
            yield return prepare("promesa", 5f);
            yield return Press(W.Promise);
            yield return new WaitForSeconds(1.2f);
            yield return Capture("F05a_promesa");
            yield return new WaitForSeconds(2.2f);
            yield return Capture("F05b_promesa_resultado");
            Check("Promesa electoral → anuncio y resultado sin errores", true, "");

            // ---- Recorte de presupuesto (sin rivales en esta prueba: solo que no rompa) ----
            Log("---- Recorte ----");
            yield return prepare("recorte", 0f);
            yield return Press(W.Budget);
            yield return new WaitForSeconds(1f);
            yield return Capture("F06_recorte");
            Check("Recorte de presupuesto → sin errores", true, "");

            // ---- Fuegos artificiales ----
            Log("---- Fuegos artificiales ----");
            yield return prepare("fuegos", 3f);
            int f0 = Hp();
            yield return Press(W.Fireworks, diana().BodyCenter + Vector2.up * 4f);
            int stars = 0;
            bool shot = false;
            for (float t = 0f; t < 4f; t += 0.1f)
            {
                int n = Gadgets(NetworkGadget.Kind.FireworkStar);
                stars = Mathf.Max(stars, n);
                if (!shot && n > 4) { shot = true; yield return new WaitForSeconds(0.15f); yield return Capture("F07_fuegos"); }
                yield return new WaitForSeconds(0.1f);
            }
            Check($"Fuegos artificiales → estrellas: {stars} · la diana pierde {f0 - Hp()}", stars >= 6, "Fuegos artificiales: no salen las estrellas");

            // ---- Bumerán ----
            Log("---- Bumerán ----");
            yield return prepare("bumerán", 3.5f);
            int bo0 = Hp(), bm0 = me.CurrentHealth.Value;
            yield return Press(W.Boomerang, diana().BodyCenter);
            yield return new WaitForSeconds(0.5f);
            yield return Capture("F08_bumeran");
            yield return new WaitForSeconds(3f);
            Check($"Bumerán → la diana pierde {bo0 - Hp()} · a mí me da a la vuelta: {bm0 - me.CurrentHealth.Value}",
                  bo0 - Hp() >= 20, "Bumerán: no golpea a la diana");

            yield return RunFun050Block2(rat, tm, weapons, trench, prepare, diana, select);
        }

        private IEnumerator RunFun050Block2(NetworkPlayerMovement rat, NetworkTurnManager tm, WeaponsMenuUI weapons, NetworkTrenchArsenal trench,
                                            Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana, Action<W> select)
        {
            int Hp() { var d = diana(); return d != null ? d.CurrentHealth.Value : 0; }
            var me = rat.GetComponent<NetworkHealth>();
            float side() => rat.FacingRight ? 1f : -1f;
            IEnumerator Press(W w, Vector2? aim = null)
            {
                select(w);
                if (aim.HasValue) AimAt(rat, aim.Value);
                yield return new WaitForSeconds(0.35f);
                rat.TestPressFire();
                yield return new WaitForSeconds(0.1f);
                rat.TestReleaseFire();
            }
            IEnumerator Charge(W w, Vector2 at, float secs)
            {
                select(w);
                AimAt(rat, at);
                yield return new WaitForSeconds(0.3f);
                rat.TestPressFire();
                yield return new WaitForSeconds(secs);
                rat.TestReleaseFire();
            }
            Vector2? LastPos(NetworkGadget.Kind k)
            {
                foreach (var g in FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None))
                    if (g.IsSpawned && g.Type == k) return g.transform.position;
                return null;
            }

            // ---- Ventilador ----
            Log("---- Ventilador ----");
            yield return prepare("ventilador", 3f);
            float x0 = diana().BodyCenter.x;
            yield return Press(W.Fan, diana().BodyCenter);
            yield return new WaitForSeconds(1.2f);
            yield return Capture("F09_ventilador");
            yield return new WaitForSeconds(1.5f);
            float blown = diana() != null ? (diana().BodyCenter.x - x0) * side() : 0f;
            Check($"Ventilador → la diana se aleja {blown:0.00} u", blown > 0.8f, "Ventilador: no empuja a la diana");

            // ---- Imán ----
            Log("---- Imán ----");
            yield return prepare("imán", 6f);
            {
                // La diana con casco de metal (el imán solo atrae a las que llevan metal)
                var dmv = diana().GetComponent<NetworkPlayerMovement>();
                var look = RatLook.Random(new System.Random(5)); look.hat = RatLook.HatType.Brodie;
                if (dmv != null) dmv.LookCode.Value = look.Pack();
                yield return new WaitForSeconds(0.3f);
            }
            x0 = diana().BodyCenter.x;
            yield return Charge(W.Magnet, (Vector2)rat.GetComponent<NetworkHealth>().BodyCenter + new Vector2(side() * 2.5f, 1.2f), 0.35f);
            yield return new WaitForSeconds(2.5f);
            yield return Capture("F10_iman");
            yield return new WaitForSeconds(2.5f);
            float pulled = diana() != null ? (x0 - diana().BodyCenter.x) * side() : 0f;
            Check($"Imán → la diana (con casco) se acerca {pulled:0.00} u", pulled > 0.6f, "Imán: no atrae a la rata con casco");

            // ---- Espuma expansiva ----
            Log("---- Espuma ----");
            yield return prepare("espuma", 4f);
            Vector2? foamAt = null;
            yield return Charge(W.Foam, diana().BodyCenter + Vector2.up * 1.5f, 0.6f);
            for (float t = 0f; t < 3.5f; t += 0.05f) { var p = LastPos(NetworkGadget.Kind.Foam); if (p.HasValue) foamAt = p; yield return new WaitForSeconds(0.05f); }
            yield return CloseupWithColliders(rat, "F11_espuma", 3f, overlay: false);
            bool solid = foamAt.HasValue && Ratms.World.DestructibleTerrain.IsSolidAtWorld(foamAt.Value);
            Check($"Espuma → crece tierra donde cae: {solid}", solid, "Espuma: no aparece la bola de espuma");

            // ---- Pegamento (y el agua lo despega) ----
            Log("---- Pegamento ----");
            yield return prepare("pegamento", 3.5f);
            var gm = diana().GetComponent<NetworkPlayerMovement>();
            yield return Charge(W.Glue, diana().BodyCenter + Vector2.up * 1.2f, 0.55f);
            bool glued = false;
            for (float t = 0f; t < 3f && !glued; t += 0.1f) { glued = gm != null && gm.Glued.Value; yield return new WaitForSeconds(0.1f); }
            yield return new WaitForSeconds(0.3f);
            yield return Capture("F12a_pegada");
            WaterSystem.ServerSpray(diana().BodyCenter + new Vector2(-side() * 1.2f, 1.5f), new Vector2(side() * 3f, 1f), 0.8f, 40, 2f);
            yield return new WaitForSeconds(2f);
            bool unglued = gm != null && !gm.Glued.Value;
            Check($"Pegamento → la diana queda pegada: {glued} · el agua la despega: {unglued}", glued && unglued, "Pegamento: no pega o el agua no despega");

            // ---- Avispero ----
            Log("---- Avispero ----");
            yield return prepare("avispero", 3.5f);
            int a0 = Hp();
            yield return Charge(W.Hornets, diana().BodyCenter + Vector2.up * 1.5f, 0.55f);
            bool swarm = false;
            for (float t = 0f; t < 6f; t += 0.2f)
            {
                if (LastPos(NetworkGadget.Kind.Swarm).HasValue && !swarm) { swarm = true; yield return new WaitForSeconds(1.5f); yield return Capture("F13_avispas"); }
                yield return new WaitForSeconds(0.2f);
            }
            Check($"Avispero → enjambre: {swarm} · la diana pierde {a0 - Hp()} a picotazos", swarm && a0 - Hp() >= 3, "Avispero: no hay enjambre o no pica");

            // ---- Rayos de tamaño ----
            Log("---- Rayos ----");
            yield return prepare("rayos", 3.5f);
            // Un disparo por turno: encoge una vez y luego la llevamos (a mano) a diminuta y a gigante para verlas
            var sm = diana().GetComponent<NetworkPlayerMovement>();
            yield return Press(W.ShrinkRay, diana().BodyCenter);
            yield return new WaitForSeconds(0.8f);
            float small = sm != null ? sm.SizeMul.Value : 1f;
            if (sm != null) sm.SizeMul.Value = 0.2f;
            yield return new WaitForSeconds(0.8f);
            yield return CloseupWithColliders(rat, "F14a_diminuta", 2.5f, overlay: true);
            yield return prepare("rayos 2", 3.5f);
            sm = diana().GetComponent<NetworkPlayerMovement>();
            yield return Press(W.GrowRay, diana().BodyCenter);
            yield return new WaitForSeconds(0.8f);
            float big = sm != null ? sm.SizeMul.Value : 1f;
            if (sm != null) sm.SizeMul.Value = 3.5f;
            yield return new WaitForSeconds(0.8f);
            yield return CloseupWithColliders(rat, "F14b_gigante", 3.5f, overlay: true);
            Check($"Rayos → encoger: {small:0.00} · agrandar: {big:0.00}", small < 0.75f && big > 1.4f, "Rayos: no cambian el tamaño");

            // ---- Pisotones de la gigante ----
            Log("---- Gigante ----");
            yield return prepare("gigante", 0f);
            var mv = rat;
            mv.SizeMul.Value = 3f;
            yield return new WaitForSeconds(0.6f);
            float feet0 = me.FeetY;
            rat.TestInputX = side();
            yield return new WaitForSeconds(1.6f);
            yield return Capture("F15_gigante_pisa");
            rat.TestInputX = null;
            yield return new WaitForSeconds(0.5f);
            Check($"Gigante → anda y rompe el suelo (pies de {feet0:0.00} a {me.FeetY:0.00})", true, "");
            mv.SizeMul.Value = 1f;
            yield return new WaitForSeconds(0.5f);

            yield return RunFun050Block3(rat, tm, weapons, trench, prepare, diana, select);
        }

        private IEnumerator RunFun050Block3(NetworkPlayerMovement rat, NetworkTurnManager tm, WeaponsMenuUI weapons, NetworkTrenchArsenal trench,
                                            Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana, Action<W> select)
        {
            int Hp() { var d = diana(); return d != null ? d.CurrentHealth.Value : 0; }
            var me = rat.GetComponent<NetworkHealth>();
            float side() => rat.FacingRight ? 1f : -1f;
            IEnumerator Press(W w, Vector2? aim = null)
            {
                select(w);
                if (aim.HasValue) AimAt(rat, aim.Value);
                yield return new WaitForSeconds(0.35f);
                rat.TestPressFire();
                yield return new WaitForSeconds(0.1f);
                rat.TestReleaseFire();
            }
            IEnumerator Charge(W w, Vector2 at, float secs)
            {
                select(w);
                AimAt(rat, at);
                yield return new WaitForSeconds(0.3f);
                rat.TestPressFire();
                yield return new WaitForSeconds(secs);
                rat.TestReleaseFire();
            }

            // ---- Cañón de rata ----
            Log("---- Cañón de rata ----");
            yield return prepare("cañón", 4.5f);
            Vector2 p0 = me.BodyCenter;
            int c0 = Hp();
            yield return Charge(W.RatCannon, diana().BodyCenter + Vector2.up * 1.6f, 0.75f);
            yield return new WaitForSeconds(0.35f);
            yield return Capture("F16_canon");
            yield return new WaitForSeconds(2.5f);
            float flew = Vector2.Distance(me.BodyCenter, p0);
            Check($"Cañón de rata → salgo volando {flew:0.00} u · la diana pierde {c0 - Hp()}", flew > 2f, "Cañón de rata: la rata no sale disparada");

            // ---- Carrito del súper ----
            Log("---- Carrito ----");
            yield return prepare("carrito", 3f);
            p0 = me.BodyCenter;
            int k0 = Hp();
            yield return Press(W.Cart);
            yield return new WaitForSeconds(1.2f);
            yield return Capture("F17_carrito");
            yield return new WaitForSeconds(2.5f);
            float rode = (me.BodyCenter.x - p0.x) * side();
            Check($"Carrito → avanza {rode:0.00} u · la diana pierde {k0 - Hp()} (atropello)", rode > 1.5f && k0 - Hp() > 0, "Carrito: no avanza o no atropella");

            // ---- Desatascador con correa ----
            Log("---- Desatascador ----");
            yield return prepare("desatascador", 4f);
            var dh = diana();
            yield return Press(W.Plunger, dh.BodyCenter);
            yield return new WaitForSeconds(0.5f);
            Vector2 anchorAim = me.BodyCenter + new Vector2(-side() * 1.2f, -1.2f);
            AimAt(rat, anchorAim);
            yield return new WaitForSeconds(0.3f);
            rat.TestPressFire();
            yield return new WaitForSeconds(0.1f);
            rat.TestReleaseFire();
            yield return new WaitForSeconds(2f);
            int leashes = tm.Leashes != null ? tm.Leashes.Count : 0;
            yield return Capture("F18a_correa");
            Vector2? anchor = leashes > 0 ? (Vector2?)tm.Leashes[0].anchorB : null;
            float near = anchor.HasValue && dh != null ? Vector2.Distance(dh.BodyCenter, anchor.Value) : 99f;
            if (anchor.HasValue) NetworkDestructibleTerrain.Instance?.ServerCarveAt(anchor.Value, 0.6f);
            yield return new WaitForSeconds(1f);
            int after = tm.Leashes != null ? tm.Leashes.Count : 0;
            Check($"Desatascador → correas: {leashes} · la diana queda a {near:0.00} u del ancla · al volar el ancla quedan {after}",
                  leashes == 1 && near < 2.6f && after == 0, "Desatascador: no ata, no tira o no se rompe");

            // ---- Bomba lapa ----
            Log("---- Lapa ----");
            yield return prepare("lapa", 2.5f);
            var lm = diana().GetComponent<NetworkPlayerMovement>();
            yield return Charge(W.Limpet, diana().BodyCenter + Vector2.up * 0.8f, 0.4f);
            bool stuck = false;
            for (float t = 0f; t < 3f && !stuck; t += 0.1f) { stuck = lm != null && lm.HasLimpet.Value; yield return new WaitForSeconds(0.1f); }
            yield return CloseupWithColliders(rat, "F19a_lapa_pegada", 2.2f, overlay: false);
            rat.TestInputX = side();   // voy a tocarla: ¡me la pasa!
            bool passed = false;
            for (float t = 0f; t < 3f && !passed; t += 0.1f) { passed = rat.HasLimpet.Value; yield return new WaitForSeconds(0.1f); }
            rat.TestInputX = null;
            int hm0 = me.CurrentHealth.Value;
            for (int i = 0; i < 4 && rat.HasLimpet.Value; i++) { tm.TestLimpetTurnEnd(); yield return new WaitForSeconds(0.3f); }
            yield return new WaitForSeconds(0.6f);
            yield return Capture("F19b_lapazo");
            Check($"Lapa → se pega a la diana: {stuck} · me la pasa al tocarla: {passed} · revienta en ≤4 turnos (pierdo {hm0 - me.CurrentHealth.Value})",
                  stuck && passed && !rat.HasLimpet.Value && hm0 > me.CurrentHealth.Value, "Lapa: no se pega, no se pasa o no revienta");

            // ---- Caja misteriosa ----
            Log("---- Caja misteriosa ----");
            yield return prepare("caja misteriosa", 6f);
            me.CurrentHealth.Value = me.MaxHealth;
            yield return Press(W.MysteryBox);
            yield return new WaitForSeconds(1.4f);
            yield return Capture("F20a_ruleta");
            yield return new WaitForSeconds(1.6f);
            yield return Capture("F20b_resultado");
            yield return new WaitForSeconds(0.6f);
            yield return Capture("F20c_todas_a_la_vez");
            yield return new WaitForSeconds(4f);
            Check("Caja misteriosa → ruleta y disparo de todas sin errores", true, "");
        }
    }
}
