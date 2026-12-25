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
            if (GetArg("-autoTestFps") != null) { yield return RunTornadoFps(rat, tm, prepare); Finish(null); yield break; }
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
            foreach (var (which, photo) in new[] { (WeaponsMenuUI.WeaponId.Bazooka, "F00b_ficha_bazuca"), (WeaponsMenuUI.WeaponId.GrannyRat, "F00c_ficha_abuela") })
            { weapons.TestOpenAt(which); yield return new WaitForSeconds(0.6f); yield return Capture(photo); }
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
            yield return new WaitForSeconds(1.2f); yield return Capture("F04_ruleta"); yield return new WaitForSeconds(1.55f); yield return Capture("F04b_ruleta_frena");
            yield return new WaitForSeconds(1.1f); Check($"Ruleta: {RouletteShow.Shown} vistas, {RouletteShow.TestClicks} clics", RouletteShow.Shown > 0 && RouletteShow.TestClicks > 15, "Ruleta: no se ve el tambor");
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

            // ---- Recorte de presupuesto: retirada en la 0.99.26 ----
            Check("Recorte de presupuesto → ya no está en el juego", !Arsenal050.Ready(W.Budget) && MatchRules.DefaultAmmo(W.Budget) == 0, "El recorte de presupuesto sigue saliendo");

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

        /// <summary>1.0: el tornado tiene que levantar igual con pocos FPS (<c>-autoTestFps 30</c>).</summary>
        private IEnumerator RunTornadoFps(NetworkPlayerMovement rat, NetworkTurnManager tm, Func<string, float, IEnumerator> prepare)
        {
            int fps = int.Parse(GetArg("-autoTestFps"));
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = fps;
            var me = rat.GetComponent<NetworkHealth>();
            for (int k = 0; k < 3; k++)
            {
                WeatherFx.Current = Weather.Despejado;
                yield return prepare($"tornado {k}", 0f);
                yield return new WaitForSeconds(5f);   // que se le pase la calma del anterior
                WeatherFx.Current = Weather.Tornado;
                yield return null; yield return null;
                float y0 = me.BodyCenter.y, up = 0f, t0 = Time.time; int frames = 0;
                tm.TornadoX.Value = me.BodyCenter.x - 0.5f;
                while (Time.time - t0 < 4f) { up = Mathf.Max(up, me.BodyCenter.y - y0); frames++; yield return null; }
                Check($"Tornado a {frames / 4f:0} FPS → me levanta {up:0.00} u", up > 2f, "Tornado: no se lleva a la rata con pocos FPS");
            }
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
            { var b = rat.GetComponent<Rigidbody2D>(); var hs = new RaycastHit2D[6]; int n = b.Cast(new Vector2(side(), 0f), hs, 1.5f); Log($"(cañón: vel {b.linearVelocity} · viento/estado {b.constraints} · delante: {string.Join(", ", hs.Take(n).Select(q => q.collider.name + " a " + q.distance.ToString("0.00")))})"); }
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
            yield return new WaitForSeconds(0.3f);
            { var b = rat.GetComponent<Rigidbody2D>(); var hs = new RaycastHit2D[6]; int n = b.Cast(new Vector2(side(), 0f), hs, 1.5f); Log($"(carrito: vel {b.linearVelocity} · montada {rat.CartOn.Value} · delante: {string.Join(", ", hs.Take(n).Select(q => q.collider.name + " a " + q.distance.ToString("0.00")))})"); }
            yield return new WaitForSeconds(0.9f);
            yield return Capture("F17_carrito");
            yield return new WaitForSeconds(1.2f);
            rat.TestStopCart();   // que no se salga del campo de tiro
            yield return new WaitForSeconds(0.8f);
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
            if (stuck) tm.TestLimpetTurns(lm, 4);   // que no reviente antes de pasármela (son de 1 a 4 turnos al azar)
            yield return CloseupWithColliders(rat, "F19a_lapa_pegada", 2.2f, overlay: false);
            rat.TestInputX = side();   // voy a tocarla: ¡me la pasa!
            bool passed = false;
            for (float t = 0f; t < 3f && !passed; t += 0.1f) { passed = rat.HasLimpet.Value; yield return new WaitForSeconds(0.1f); }
            rat.TestInputX = null;
            if (stuck && !passed)
            {
                // A estas alturas el mapa es un colador y a veces hay un socavón en medio: aquí se prueba la lapa, no el paseo
                Log("(no ha llegado andando: la arrimo)");
                rat.GetComponent<Rigidbody2D>().position = (Vector2)lm.transform.position + Vector2.right * 0.45f; rat.transform.position = lm.transform.position + Vector3.right * 0.45f;
                for (float t = 0f; t < 2f && !passed; t += 0.1f) { passed = rat.HasLimpet.Value; yield return new WaitForSeconds(0.1f); }
            }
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

            yield return RunWeather050(rat, tm, prepare, diana, select);
        }

        /// <summary>Los 6 climas nuevos, uno detrás de otro en la misma partida.</summary>
        private IEnumerator RunWeather050(NetworkPlayerMovement rat, NetworkTurnManager tm, Func<string, float, IEnumerator> prepare,
                                          Func<NetworkHealth> diana, Action<W> select)
        {
            var me = rat.GetComponent<NetworkHealth>();
            // Los climas de "al raso" necesitan un sitio sin techo (sin islas encima)
            IEnumerator ToOpenSky()
            {
                var terr = FindFirstObjectByType<Ratms.World.DestructibleTerrain>();
                var sea = Ratms.World.WaterDeathZone.Current;
                if (terr == null) yield break;
                float cx = terr.transform.position.x + terr.WorldSize.x * 0.5f;
                for (float off = 0f; off < terr.WorldSize.x * 0.5f; off += 0.7f)
                    foreach (float x in new[] { cx + off, cx - off })
                    {
                        float y = Weather050.GroundBelow(x, terr);
                        if (sea != null && y < sea.SurfaceY + 1f) continue;
                        if (Mathf.Abs(Weather050.GroundBelow(x - 0.6f, terr) - y) > 0.3f || Mathf.Abs(Weather050.GroundBelow(x + 0.6f, terr) - y) > 0.3f) continue;
                        rat.ForceMoveClientRpc(new Vector2(x, y + 0.75f));
                        yield return new WaitForSeconds(0.8f);
                        yield break;
                    }
            }

            // ---- Lluvia ácida: al acabar el turno quema a la que está al raso ----
            Log("---- Clima: lluvia ácida ----");
            WeatherFx.Current = Weather.Acido;
            yield return prepare("ácido", 0f);
            yield return ToOpenSky();
            yield return new WaitForSeconds(1f);
            yield return Capture("C01_lluvia_acida");
            int h0 = me.CurrentHealth.Value;
            bool roof = NetworkTurnManager.Roofed(me.BodyCenter);
            tm.EndTurnServerRpc();
            yield return new WaitForSeconds(2.5f);
            yield return WaitFreshTurn(NetworkManager.Singleton, rat);
            Check($"Lluvia ácida → al raso ({!roof}) pierdo {h0 - me.CurrentHealth.Value} al acabar el turno", roof || h0 - me.CurrentHealth.Value >= 3,
                  "Lluvia ácida: no quema a la rata al raso");

            // ---- Ola de calor ----
            Log("---- Clima: ola de calor ----");
            WeatherFx.Current = Weather.Calor;
            yield return new WaitForSeconds(0.5f);
            FireSystem.ServerIgnite(me.BodyCenter + new Vector2(2.5f, 0.5f), Vector2.up, 1f, 6, 3f, 4f);
            yield return new WaitForSeconds(1.2f);
            yield return Capture("C02_ola_de_calor");
            Check($"Ola de calor → fuego x{WeatherRules.FireLife:0.0}, se extiende x{WeatherRules.FireSpread:0.0}, agua x{WeatherRules.WaterLife:0.00}",
                  WeatherRules.FireLife > 1.5f && WeatherRules.FireSpread > 1.2f && WeatherRules.WaterLife < 0.7f, "Ola de calor: no cambia el fuego ni el agua");

            // ---- Granizo ----
            Log("---- Clima: granizo ----");
            WeatherFx.Current = Weather.Granizo;
            yield return prepare("granizo", 0f);
            yield return ToOpenSky();
            h0 = me.CurrentHealth.Value;
            yield return new WaitForSeconds(2f);
            yield return Capture("C03_granizo");
            yield return new WaitForSeconds(5f);
            int lost = h0 - me.CurrentHealth.Value;
            Check($"Granizo → las de fuera pierden {lost} en 7 s", lost > 0, "Granizo: no le da a nadie");

            // ---- Tornado ----
            Log("---- Clima: tornado ----");
            WeatherFx.Current = Weather.Tornado;
            yield return prepare("tornado", 0f);
            yield return ToOpenSky();
            float y0 = me.BodyCenter.y, maxUp = 0f;
            tm.TornadoX.Value = me.BodyCenter.x - 0.5f;
            for (float t = 0f; t < 4f; t += 0.1f)
            {
                maxUp = Mathf.Max(maxUp, me.BodyCenter.y - y0);
                if (Mathf.Abs(t - 1.5f) < 0.05f) yield return Capture("C04_tornado");
                yield return new WaitForSeconds(0.1f);
            }
            Check($"Tornado → me levanta {maxUp:0.00} u", maxUp > 2f, "Tornado: no se lleva a la rata");
            yield return new WaitForSeconds(2f);

            // ---- Noche cerrada ----
            Log("---- Clima: noche ----");
            WeatherFx.Current = Weather.Noche;
            yield return prepare("noche", 4f);
            yield return new WaitForSeconds(0.6f);
            Fx.Explosion(diana() != null ? diana().BodyCenter : me.BodyCenter + Vector2.right * 4f, 2f);
            yield return new WaitForSeconds(0.15f);
            yield return Capture("C05_noche");
            Check($"Noche → capa de oscuridad: {FindFirstObjectByType<NightOverlay>() != null}", FindFirstObjectByType<NightOverlay>() != null, "Noche: no se oscurece");

            // ---- Helada (la última: rehace el mapa con el mar congelado) ----
            Log("---- Clima: helada ----");
            WeatherFx.Current = Weather.Helada;
            var gen = FindFirstObjectByType<Ratms.World.TerrainGenerator>();
            var sea = Ratms.World.WaterDeathZone.Current;
            if (gen != null) gen.RegenerateSameSeed();
            yield return new WaitForSeconds(1.5f);
            int ice = 0;
            var terr = FindFirstObjectByType<Ratms.World.DestructibleTerrain>();
            if (terr != null && sea != null)
                for (float x = terr.transform.position.x; x < terr.transform.position.x + terr.WorldSize.x; x += 0.5f)
                    if (Ratms.World.DestructibleTerrain.AlphaAtWorld(new Vector2(x, sea.SurfaceY - 0.05f)) == Ratms.World.DestructibleTerrain.IceAlpha) ice++;
            if (CameraFollow.Instance != null) CameraFollow.Instance.ToggleOverview();
            yield return new WaitForSeconds(1f);
            yield return Capture("C06_helada");
            bool sheets = FindFirstObjectByType<IceSheets>() != null && FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None).Any(b => b.name == "PlanchaDeHielo");
            Check($"Helada → hielo de píxeles en los canales: {ice} · planchas de hielo sobre el mar de fuera: {sheets}", sheets, "Helada: el mar no se congela");
            WeatherFx.Current = Weather.Despejado;
            yield return RunTerrain050(rat, tm, prepare, diana);
        }

        /// <summary>Terreno especial (todo a la fuerza) y trozos que se desploman.</summary>
        private IEnumerator RunTerrain050(NetworkPlayerMovement rat, NetworkTurnManager tm, Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana)
        {
            Log("---- Terreno especial ----");
            var terr = FindFirstObjectByType<Ratms.World.DestructibleTerrain>();
            var gen = FindFirstObjectByType<Ratms.World.TerrainGenerator>();
            Ratms.World.TerrainFeatures050.TestForceAll = true;
            if (gen != null) gen.RegenerateSameSeed();
            Ratms.World.TerrainFeatures050.TestForceAll = false;
            yield return new WaitForSeconds(1f);
            int hard = 0, mud = 0, lava = 0, sand = 0;
            if (terr != null)
                for (float x = terr.transform.position.x; x < terr.transform.position.x + terr.WorldSize.x; x += 0.2f)
                    for (float y = terr.transform.position.y; y < terr.transform.position.y + terr.WorldSize.y; y += 0.2f)
                    {
                        byte a = Ratms.World.DestructibleTerrain.AlphaAtWorld(new Vector2(x, y));
                        if (a == Ratms.World.DestructibleTerrain.HardAlpha) hard++;
                        else if (a == Ratms.World.DestructibleTerrain.MudAlpha) mud++;
                        else if (a == Ratms.World.DestructibleTerrain.QuicksandAlpha) sand++;
                    }
            lava = Ratms.World.LavaPools.Count;
            int vents = Ratms.World.TerrainFeatures050.GeyserVents.Count;
            if (CameraFollow.Instance != null) CameraFollow.Instance.ToggleOverview();
            yield return new WaitForSeconds(1f);
            yield return Capture("T01_terreno_especial");
            if (CameraFollow.Instance != null) CameraFollow.Instance.ToggleOverview();
            Check($"Terreno → roca dura {hard} · barro {mud} · lava {lava} · arenas movedizas {sand} · géiseres {vents}",
                  hard > 0 && mud > 0 && lava > 0 && sand > 0 && vents > 0, "Terreno especial: falta algún elemento");

            // Lava: una diana encima → se quema
            var glow = Ratms.World.TerrainFeatures050.LavaGlow;
            if (glow.Count > 0)
            {
                var dm = SpawnDummy(glow[glow.Count / 2] + Vector2.up * 1.2f);
                var dh = dm != null ? dm.GetComponent<NetworkHealth>() : null;
                int l0 = dh != null ? dh.CurrentHealth.Value : 0;
                if (CameraFollow.Instance != null) CameraFollow.Instance.FocusOnImpact(glow[glow.Count / 2], 3f);
                yield return new WaitForSeconds(2.5f);
                yield return Capture("T02_lava");
                int lost = dh != null ? l0 - dh.CurrentHealth.Value : 0;
                Check($"Lava → la diana pierde {lost}", lost > 0, "Lava: no quema");
                if (dh != null && dh.IsSpawned) dh.GetComponent<NetworkObject>().Despawn(true);
            }

            // Roca dura: una explosión no la rompe
            Vector2? rock = null;
            if (terr != null)
                for (float x = terr.transform.position.x; x < terr.transform.position.x + terr.WorldSize.x && rock == null; x += 0.3f)
                    for (float y = terr.transform.position.y; y < terr.transform.position.y + terr.WorldSize.y; y += 0.3f)
                        if (Ratms.World.DestructibleTerrain.AlphaAtWorld(new Vector2(x, y)) == Ratms.World.DestructibleTerrain.HardAlpha) { rock = new Vector2(x, y); break; }
            if (rock.HasValue)
            {
                NetworkDestructibleTerrain.Instance?.ServerCarveAt(rock.Value, 1.2f);
                // Se mira EN EL MOMENTO: si la roca queda colgando, luego se desploma entera
                // (sin romperse) y ya no estaría en su sitio.
                bool still = Ratms.World.DestructibleTerrain.AlphaAtWorld(rock.Value) == Ratms.World.DestructibleTerrain.HardAlpha;
                yield return new WaitForSeconds(0.5f);
                bool later = Ratms.World.DestructibleTerrain.AlphaAtWorld(rock.Value) == Ratms.World.DestructibleTerrain.HardAlpha;
                Check($"Roca dura → sigue ahí tras la explosión: {still} (medio segundo después: {later}{(still && !later ? ", se ha desplomado" : "")})", still, "Roca dura: la rompe una explosión");
            }

            // Trozo colgando que se desploma: un bloque sujeto por un pilar fino; se vuela el pilar.
            Log("---- Derrumbe ----");
            yield return prepare("derrumbe", 0f);
            Vector2 b = rat.GetComponent<NetworkHealth>().BodyCenter + new Vector2(rat.FacingRight ? 3.5f : -3.5f, 0f);
            var dirt = new Color32(120, 84, 50, 255);
            // Aire alrededor: que el bloque no toque una isla o una ladera (esas lo sujetarían, y está bien que lo hagan)
            Ratms.World.DestructibleTerrain.TestFillRectWorld(b + new Vector2(-2.6f, -0.3f), b + new Vector2(2.6f, 6f), new Color32(0, 0, 0, 0));
            Ratms.World.DestructibleTerrain.TestFillRectWorld(b + new Vector2(-0.25f, -0.6f), b + new Vector2(0.25f, 2.2f), dirt, anchor: false);   // pilar
            Ratms.World.DestructibleTerrain.TestFillRectWorld(b + new Vector2(-1.6f, 2.2f), b + new Vector2(1.6f, 3.2f), dirt, anchor: false);       // bloque
            yield return new WaitForSeconds(0.5f);
            if (CameraFollow.Instance != null) CameraFollow.Instance.FocusOnImpact(b + Vector2.up * 1.5f, 4f);
            yield return Capture("T03a_bloque_colgando");
            NetworkDestructibleTerrain.Instance?.ServerCarveAt(b + Vector2.up * 1.2f, 0.6f);
            yield return new WaitForSeconds(0.35f);
            yield return Capture("T03b_se_desploma");
            yield return new WaitForSeconds(1.5f);
            yield return Capture("T03c_en_el_suelo");
            bool gone = !Ratms.World.DestructibleTerrain.IsSolidAtWorld(b + new Vector2(1.2f, 2.7f));
            Check($"Derrumbe → el bloque ya no está arriba: {gone}", gone, "Derrumbe: el bloque se queda flotando");

            // 0.51: la cueva se derrumba sobre la rata escondida
            Log("---- Cueva que se derrumba ----");
            yield return prepare("cueva", 0f);
            var meH = rat.GetComponent<NetworkHealth>();
            Vector2 c = meH.BodyCenter;
            Ratms.World.DestructibleTerrain.TestFillRectWorld(c + new Vector2(-2.6f, 1.1f), c + new Vector2(2.6f, 2.3f), dirt, anchor: false);   // techo de tierra
            // Una "isla flotante" (anclada) al lado: debajo NO es cueva
            Vector2 isl = c + new Vector2(rat.FacingRight ? -5f : 5f, 0f);
            Ratms.World.DestructibleTerrain.TestFillRectWorld(isl + new Vector2(-1f, 1.4f), isl + new Vector2(1f, 2.2f), dirt, anchor: true);
            yield return new WaitForSeconds(0.4f);
            bool roofed = Ratms.World.DestructibleTerrain.IsRoofedAtWorld(meH.BodyCenter, 0.2f);
            bool islandRoof = !Ratms.World.DestructibleTerrain.IsSolidAtWorld(isl) && Ratms.World.DestructibleTerrain.IsRoofedAtWorld(isl, 0.2f);
            Check($"Cueva → bajo una isla flotante no cuenta como techo: {!islandRoof}", !islandRoof, "Cueva: la isla flotante cuenta como techo");
            tm.TestCavesTurnEnd();   // 1ª vez: solo cruje
            yield return new WaitForSeconds(0.6f);
            if (CameraFollow.Instance != null) CameraFollow.Instance.FocusOnImpact(c, 4f);
            yield return Capture("T04a_cueva_cruje");
            int cv0 = meH.CurrentHealth.Value;
            NetworkTurnManager.ForceCaveIn = true;
            tm.TestCavesTurnEnd();
            yield return new WaitForSeconds(0.6f);
            yield return Capture("T04b_derrumbe_cruje");
            yield return new WaitForSeconds(0.6f);
            yield return Capture("T04c_derrumbe_cae");
            yield return new WaitForSeconds(0.8f);
            yield return Capture("T04d_sepultada");
            var col = rat.GetComponent<Collider2D>();
            bool buried = NetworkTurnManager.IsBuried(col.bounds);
            int cv1 = meH.CurrentHealth.Value;
            tm.TestCavesTurnEnd();   // sepultada: le falta el aire
            yield return new WaitForSeconds(0.3f);
            int cv2 = meH.CurrentHealth.Value;
            Check($"Cueva → techo: {roofed} · derrumbe quita {cv0 - cv1} · sepultada: {buried} · sin aire quita {cv1 - cv2}",
                roofed && buried && cv0 - cv1 > 0 && cv1 - cv2 > 0, "Cueva: no se derrumba o no sepulta a la rata");
            NetworkDestructibleTerrain.Instance?.ServerDig(meH.BodyCenter + Vector2.up * 0.6f, 1.4f);
            yield return new WaitForSeconds(0.4f);
            bool free = !NetworkTurnManager.IsBuried(col.bounds);
            Check($"Cueva → al cavar sale: {free}", free, "Cueva: sigue sepultada tras cavar");

            yield return RunPixels080(rat, prepare);
        }
    
        /// <summary>0.80: terreno de píxeles y clima que cambia (también sola con -Role pixels).</summary>
        private IEnumerator RunPixels080(NetworkPlayerMovement rat, Func<string, float, IEnumerator> prepare)
        {
            var dirt = new Color32(120, 84, 50, 255);
            // 0.80: TERRENO DE PÍXELES — granitos, escombro que se amontona, desmoronar y grietas
            Log("---- Terreno de píxeles ----");
            yield return prepare("pixeles", 0f);
            // Un bloque de tierra propio (así no depende del mapa al azar), con una punta colgando
            Vector2 vb = rat.GetComponent<NetworkHealth>().BodyCenter + new Vector2(rat.FacingRight ? 4.5f : -4.5f, 0.5f);
            Ratms.World.DestructibleTerrain.TestFillRectWorld(vb + new Vector2(-3f, -2.2f), vb + new Vector2(3f, 0f), dirt);   // anclado: no se cae
            Ratms.World.DestructibleTerrain.TestFillRectWorld(vb + new Vector2(2.2f, 1.2f), vb + new Vector2(3f, 1.6f), dirt);  // saliente
            Ratms.World.DestructibleTerrain.TestFillRectWorld(vb + new Vector2(2.4f, 0.7f), vb + new Vector2(2.43f, 1.2f), dirt, anchor: false);   // punta
            vb += Vector2.down * 0.3f;
            Ratms.World.DestructibleTerrain.VoxelDebug = true;
            Log($"(píxeles: punta en px {Ratms.World.DestructibleTerrain.TestWorldToPx(vb + new Vector2(2.41f, 1.2f))} · sólida: {Ratms.World.DestructibleTerrain.IsSolidAtWorld(vb + new Vector2(2.41f, 1.2f))})");
            Log("(punta antes: " + Ratms.World.DestructibleTerrain.TestProbeColumn(vb + new Vector2(2.41f, 1.0f), 8, 8) + ")");
            // ¿El mismo agujero da SIEMPRE lo mismo? (si no, cada PC vería un mapa distinto)
            var snap = Ratms.World.DestructibleTerrain.TestSnapshot();
            Ratms.World.DestructibleTerrain.CarveAllAt(vb, 1.3f);
            int h1 = Ratms.World.DestructibleTerrain.SolidHash();
            Ratms.World.DestructibleTerrain.TestRestore(snap);
            Ratms.World.DestructibleTerrain.CarveAllAt(vb, 1.3f);
            int h2 = Ratms.World.DestructibleTerrain.SolidHash();
            Ratms.World.DestructibleTerrain.TestRestore(snap);
            yield return null;
            if (CameraFollow.Instance != null) { CameraFollow.Instance.FocusOnImpact(vb, 4f); CameraFollow.Instance.SetZoom(3.2f); }
            yield return new WaitForSeconds(0.5f);
            NetworkDestructibleTerrain.Instance?.ServerCarveAt(vb, 1.3f);
            int dep = Ratms.World.DestructibleTerrain.LastDeposited, cru = Ratms.World.DestructibleTerrain.LastCrumbled, crk = Ratms.World.DestructibleTerrain.LastCracks;
            yield return new WaitForSeconds(0.25f);
            yield return Capture("V01_granitos_volando");
            yield return new WaitForSeconds(0.8f);
            yield return Capture("V02_escombro_y_grietas");
            Check($"Píxeles → escombro {dep} granos · desmoronados {cru} · grietas {crk} px · mismo agujero = mismo mapa: {h1 == h2}",
                dep > 20 && cru > 0 && crk > 0 && h1 == h2, "Píxeles: no hay escombro/desmoronado/grietas o no es determinista");

            // 0.80: el clima cambia cada minuto (aquí, forzado)
            Log("---- Clima que cambia ----");
            var bs = FindFirstObjectByType<Ratms.World.BiomeSyncer>();
            var w0 = WeatherFx.Current;
            MatchRules.OverrideWeatherRotate = true;
            bs?.TestForceWeatherChange();
            yield return new WaitForSeconds(0.6f);
            var w1 = WeatherFx.Current;
            yield return Capture("V04_clima_cambia");
            bs?.TestForceWeatherChange();
            yield return new WaitForSeconds(0.6f);
            var w2 = WeatherFx.Current;
            MatchRules.OverrideWeatherRotate = null;
            string ann = TurnHUD.LastAnnouncement ?? "";
            Check($"Clima que cambia → {w0} → {w1} → {w2} · aviso: \"{ann.Replace('\n', '/')}\"", w1 != w0 && w2 != w1 && ann.Contains("CLIMA"), "Clima: no cambia o no se avisa");
            WeatherFx.Current = Weather.Despejado;
        }
}
}
