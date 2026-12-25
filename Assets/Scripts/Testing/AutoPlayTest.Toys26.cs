using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>0.99.26 — papel "juguetes": globo, cambiazo, gigante, cañón, carrito, correa y promesa (por partes: -toyPart 0..3).</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunToys26() { yield return Toys26Parts(); if (!finished) Finish(null); }
        private IEnumerator Toys26Parts()
        {
            Log("Papel: LAS ARMAS RARAS (0.99.26)");
            MatchRules.OverrideMapEvents = false; MatchRules.OverrideDeathBlast = false; MatchRules.OverrideBarrels = 0; MatchRules.OverrideCollapse = false; MatchRules.OverrideMutilations = false; MatchRules.OverrideParachute = false;
            NetworkTurnManager tm = null; yield return EnterCalmMatch(t => tm = t); if (finished) yield break;
            var land = DestructibleTerrain.First; Vector2 low = land.transform.position, o = low + land.WorldSize * 0.5f; var cam = CameraFollow.Instance;
            float fy = o.y - 2f; var air = new Color32(0, 0, 0, 0); var dirt = new Color32(116, 82, 50, 255);
            void Fill(float x0, float y0, float x1, float y1, Color32 c) => DestructibleTerrain.TestFillRectWorld(o + new Vector2(x0, y0), o + new Vector2(x1, y1), c);
            void Floor() { Fill(-16f, -2f, 16f, 8f, air); Fill(-16f, -7f, 16f, -2f, dirt); WaterPools.Clear(); }
            void Put(NetworkPlayerMovement m, Vector2 at) { var b = m.GetComponent<Rigidbody2D>(); b.position = at; m.transform.position = at; b.linearVelocity = Vector2.zero; m.TestResetFallTracking(); }
            IEnumerator Shot(string n, Vector2 at, float size)
            {
                var c = Camera.main; bool was = cam != null && cam.enabled; if (cam != null) cam.enabled = false; float s0 = c.orthographicSize; var p0 = c.transform.position;
                c.orthographicSize = size; c.transform.position = new Vector3(at.x, at.y, p0.z); yield return Capture(n); c.orthographicSize = s0; c.transform.position = p0; if (cam != null) cam.enabled = was;
            }
            NetworkPlayerMovement me = null, foe = null; WeaponsMenuUI menu = null; NetworkTrenchArsenal arsenal = null;
            IEnumerator Ready(string what, float dist)
            {
                Log($"---- {what} ----"); Floor(); tm.Wind.Value = 0f;
                float calm = 0f, spent = 0f; for (float t = 0f; t < 30f; t += 0.5f) { bool free = !tm.InTransition.Value && tm.CurrentRat != null; if (free && !tm.CurrentRat.FiredThisTurn && !tm.CurrentRat.Health.IsDead.Value) { if (++calm >= 3) break; yield return new WaitForSeconds(0.4f); continue; } calm = 0; if (free && (tm.CurrentRat.Health.IsDead.Value || (spent += 0.5f) > 9f)) { spent = 0f; tm.TestEndTurnServer(); yield return new WaitForSeconds(1f); } yield return new WaitForSeconds(0.5f); }
                tm.Wind.Value = 0f; if (tm.CurrentRat == null) { Problem("Juguetes: la partida se ha acabado antes de tiempo"); Finish(null); yield break; } me = tm.CurrentRat; menu = me.GetComponentInChildren<WeaponsMenuUI>(); arsenal = me.GetComponent<NetworkTrenchArsenal>(); menu.SelectedIndexNet.Value = (int)W.None;
                foreach (var m in NetworkPlayerMovement.All) if (m != null && !m.Health.IsDead.Value) m.Health.CurrentHealth.Value = 100;
                foreach (var w in new[] { W.TiedBalloon, W.Swap, W.GrowRay, W.RatCannon, W.Cart, W.Plunger, W.Promise, W.Pistol, W.Mortar, W.Pigeon, W.HolyCheese, W.Stampede, W.Kamikaze, W.Drill, W.Parachute }) if (tm.AmmoOf(me.TeamIndex.Value, w) == 0) tm.TestGiveAmmo(me.TeamIndex.Value, w, 2);
                var rest = NetworkPlayerMovement.All.Where(m => m != null && m != me && !m.Health.IsDead.Value).OrderBy(m => m.TeamIndex.Value == me.TeamIndex.Value).ToList(); foe = rest[0];
                Put(me, new Vector2(o.x - 4f, fy + 0.4f)); Put(foe, new Vector2(o.x - 4f + dist, fy + 0.4f)); for (int i = 1; i < rest.Count; i++) Put(rest[i], new Vector2(o.x + 11f + i * 0.6f, fy + 0.4f));
                yield return new WaitForSeconds(0.9f); me.TestFace(true); foe.TestFace(false);
            }
            void Hold(W w) => menu.SelectedIndexNet.Value = (int)w;
            IEnumerator Fire(float hold = 0.08f) { me.TestPressFire(); yield return new WaitForSeconds(hold); me.TestReleaseFire(); }
            int Hp(NetworkPlayerMovement m) => m.Health.CurrentHealth.Value;
            int part = -1; var argv = System.Environment.GetCommandLineArgs(); for (int i = 0; i < argv.Length - 1; i++) if (argv[i] == "-toyPart") int.TryParse(argv[i + 1], out part);
            bool P(int n) => part < 0 || part == n;
            RatAppearance Look(NetworkPlayerMovement m) => m.GetComponent<RatAppearance>();

            if (P(0))
            {
                yield return Ready("Cambiazo", 7f); Vector2 a0 = me.Health.BodyCenter, b0 = foe.Health.BodyCenter; int s0 = SwapShow.Swaps, l0 = SwapShow.Landings; Hold(W.Swap); yield return new WaitForSeconds(0.3f); arsenal.TestClickTarget = b0; yield return Fire(); arsenal.TestClickTarget = null;
                for (int i = 0; i < 12; i++) { yield return Shot($"T0_cambio_{i:00}", (a0 + b0) * 0.5f + Vector2.up * 1.2f, 3.4f); yield return new WaitForSeconds(0.09f); }
                yield return new WaitForSeconds(0.4f); bool face = me.FacingRight == foe.transform.position.x > me.transform.position.x && foe.FacingRight == me.transform.position.x > foe.transform.position.x;
                Check($"Cambiazo: yo a {Vector2.Distance(me.Health.BodyCenter, b0):F2} u de su sitio, ella a {Vector2.Distance(foe.Health.BodyCenter, a0):F2} · vuelos {SwapShow.Swaps - s0} · aterrizajes {SwapShow.Landings - l0} · se miran {face} · ocultas {SwapShow.Hides(me) || SwapShow.Hides(foe) || Look(me).BodyRenderer.forceRenderingOff}",
                    Vector2.Distance(me.Health.BodyCenter, b0) < 0.6f && Vector2.Distance(foe.Health.BodyCenter, a0) < 0.6f && SwapShow.Swaps - s0 == 1 && SwapShow.Landings - l0 == 1 && face && !SwapShow.Hides(me) && !Look(me).BodyRenderer.forceRenderingOff, "Cambiazo: no acaban en el sitio de la otra, no se miran o siguen ocultas");

                yield return Ready("Globo", 5f); int hp0 = Hp(foe), p0 = RatAppearance.TestPops; float y0 = foe.Health.BodyCenter.y; Hold(W.TiedBalloon); yield return new WaitForSeconds(0.3f); arsenal.TestClickTarget = foe.Health.BodyCenter; yield return Fire(); arsenal.TestClickTarget = null; tm.Wind.Value = 0.6f;
                for (int i = 0; i < 7; i++) { yield return Shot($"T0_globo_{i}", foe.Health.BodyCenter + Vector2.up * 1f, 2.7f); yield return new WaitForSeconds(i < 3 ? 0.15f : 0.4f); }
                float up = foe.Health.BodyCenter.y - y0; Vector2? b = Look(foe).BalloonAt; Check($"Globo: sube {up:F1} u · globo en {b}", up > 1.2f && b != null, "Globo: no sube o no se ve");
                if (b is Vector2 at) { tm.ServerShotLine(at + Vector2.left * 6f, at + Vector2.right * 6f); yield return null; yield return null; for (int i = 0; i < 4; i++) { yield return Shot($"T0_plop_{i}", foe.Health.BodyCenter + Vector2.up * 1.2f, 2.7f); yield return new WaitForSeconds(0.08f); } }
                yield return new WaitForSeconds(1.5f); Check($"Un tiro lo pincha: reventados {RatAppearance.TestPops - p0} · sigue atada {foe.BalloonOn.Value} · vida {hp0} a {Hp(foe)}", RatAppearance.TestPops - p0 == 1 && !foe.BalloonOn.Value, "Globo: un tiro no lo pincha");
            }

            if (P(1))
            {
                yield return Ready("Gigante", 5f); me.SizeMul.Value = 1.45f * 1.45f; yield return new WaitForSeconds(0.5f); yield return Shot("T1_gigante_quieta", me.Health.BodyCenter, 1.5f); int st = RatAppearance.TestSteps, pr = RatAppearance.TestPrints; float x0 = me.transform.position.x; menu.SelectedIndexNet.Value = (int)W.None; me.TestInputX = 1f;
                for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.2f); yield return Shot($"T1_gigante_{i}", me.Health.BodyCenter + Vector2.right * 0.6f, 2.3f); }
                me.TestInputX = 0f; yield return new WaitForSeconds(0.4f); float went = me.transform.position.x - x0; yield return Shot("T1_huellas", new Vector2(x0 + went * 0.5f, fy + 0.4f), 2.3f); var spr = Look(me).BodyRenderer.sprite;
                Check($"Gigante: anda {went:F1} u · pisadas {RatAppearance.TestSteps - st} · huellas {RatAppearance.TestPrints - pr} · dibujo a {spr.pixelsPerUnit} px/u", went > 1f && RatAppearance.TestSteps - st >= 2 && RatAppearance.TestPrints - pr >= 2 && spr.pixelsPerUnit > 90f, "Gigante: no pisa, no deja huella o se ve a cuadros"); me.SizeMul.Value = 1f; me.TestInputX = null;

                yield return Ready("Cañón", 6.5f); int c0 = RatAppearance.TestCannons, hp0 = Hp(foe); Hold(W.RatCannon); me.TestSetAim(35f); yield return new WaitForSeconds(0.5f); yield return Shot("T1_canon_listo", me.Health.BodyCenter + new Vector2(0.4f, 0.4f), 1.9f);
                me.TestFace(false); me.TestSetAim(60f); yield return new WaitForSeconds(0.4f); yield return Shot("T1_canon_izq", me.Health.BodyCenter + new Vector2(-0.4f, 0.4f), 1.9f); me.TestFace(true); me.TestSetAim(35f); yield return new WaitForSeconds(0.3f);
                me.TestPressFire(); yield return new WaitForSeconds(0.55f); yield return Shot("T1_canon_carga", me.Health.BodyCenter + new Vector2(0.4f, 0.4f), 1.9f); float from = me.transform.position.x; me.TestReleaseFire(); yield return null; yield return null;
                for (int i = 0; i < 8; i++) { yield return Shot($"T1_canonazo_{i}", new Vector2(o.x - 1f, fy + 2f), 3.8f); yield return new WaitForSeconds(0.1f); }
                yield return new WaitForSeconds(1.5f); Check($"Cañón: visto {RatAppearance.TestCannons - c0} · vuela {me.transform.position.x - from:F1} u · la otra {hp0} a {Hp(foe)}", RatAppearance.TestCannons - c0 >= 1 && me.transform.position.x - from > 2f, "Cañón: no se ve o no vuela");
            }

            if (P(2))
            {
                yield return Ready("Correa", 1.2f); while (tm.Leashes.Count > 0) tm.Leashes.RemoveAt(0); tm.AddLeashServer(me.NetworkObjectId, Vector2.zero, foe.NetworkObjectId, Vector2.zero); yield return new WaitForSeconds(0.6f); yield return Shot("T2_correa_floja", (me.Health.BodyCenter + foe.Health.BodyCenter) * 0.5f, 1.7f);
                int y0 = NetworkTurnManager.TestYanks, k0 = NetworkTurnManager.TestClonks; int hp0 = Hp(foe); me.TestInputX = -1f; for (int i = 0; i < 14; i++) { yield return new WaitForSeconds(0.09f); yield return Shot($"T2_correa_{i:00}", (me.Health.BodyCenter + foe.Health.BodyCenter) * 0.5f, 1.7f); } me.TestInputX = null; yield return new WaitForSeconds(0.8f);
                Check($"Correa: tirones {NetworkTurnManager.TestYanks - y0} · coscorrones {NetworkTurnManager.TestClonks - k0} · vida {hp0} a {Hp(foe)}", NetworkTurnManager.TestYanks > y0 && NetworkTurnManager.TestClonks > k0 && Hp(foe) >= hp0 - 6, "Correa: no tira o no hay coscorrón");
                while (tm.Leashes.Count > 0) tm.Leashes.RemoveAt(0);

                yield return Ready("Carrito", 12f); for (int i = 0; i < 160; i++) { float h = Mathf.Lerp(4.4f, 0f, i / 159f); Fill(-10f + i * 0.075f, -2f, -10f + (i + 1) * 0.075f, -2f + h, dirt); }   // un cuestón
                Put(me, new Vector2(o.x - 9.4f, fy + 4.6f)); Put(foe, new Vector2(o.x + 5f, fy + 0.4f)); yield return new WaitForSeconds(0.8f); me.TestFace(true); Hold(W.Cart); yield return new WaitForSeconds(0.3f); hp0 = Hp(foe); int sp = RatAppearance.TestSparks; float top = 0f; yield return Fire(); var body = me.GetComponent<Rigidbody2D>();
                for (int i = 0; i < 14; i++) { for (float t = 0f; t < 0.14f; t += Time.deltaTime) { top = Mathf.Max(top, Mathf.Abs(body.linearVelocity.x)); yield return null; } yield return Shot($"T2_carro_{i:00}", me.Health.BodyCenter + new Vector2(0.4f, 0.2f), 2.6f); }
                yield return new WaitForSeconds(1f); Check($"Carrito: punta {top:F1} u/s · chispas {RatAppearance.TestSparks - sp} · la otra {hp0} a {Hp(foe)}", top > 6.5f && RatAppearance.TestSparks - sp > 10 && Hp(foe) < hp0 && Hp(foe) >= hp0 - 31, "Carrito: no corre más en la cuesta, no atropella o hace demasiado daño"); me.TestStopCart();
            }

            if (P(3))
            {
                foreach (bool keep in new[] { false, true })
                {
                    yield return Ready(keep ? "Promesa que se cumple" : "Promesa rota", 9f); NetworkTrenchArsenal.TestPromise = keep; int h0 = PromiseShow.Hits, hp0 = NetworkPlayerMovement.All.Where(m => m.TeamIndex.Value != me.TeamIndex.Value).Sum(Hp), mine = Hp(me); Hold(W.Promise); yield return new WaitForSeconds(0.3f); yield return Fire(); string k = keep ? "si" : "no";
                    for (int i = 0; i < 14; i++) { yield return new WaitForSeconds(0.3f); yield return Shot($"T3_promesa_{k}_{i:00}", me.Health.BodyCenter + new Vector2(1.7f, 0.7f), 2.6f); if (keep && i > 8) yield return Shot($"T3_misiles_{i:00}", foe.Health.BodyCenter + Vector2.up * 2f, 4f); }
                    yield return new WaitForSeconds(2f); int hp1 = NetworkPlayerMovement.All.Where(m => m.TeamIndex.Value != me.TeamIndex.Value).Sum(Hp);
                    if (keep) Check($"Promesa cumplida: público {PromiseShow.Crowd} · rivales {hp0} a {hp1}", PromiseShow.Crowd >= 3 && hp1 < hp0, "Promesa: no caen misiles o no hay público"); else Check($"Promesa rota: público {PromiseShow.Crowd} · tomates que dan {PromiseShow.Hits - h0} · mi vida {mine} a {Hp(me)}", PromiseShow.Crowd >= 3 && PromiseShow.Hits - h0 >= 8 && Hp(me) == mine, "Promesa: no hay público o no le tiran tomates");
                }
                NetworkTrenchArsenal.TestPromise = null;
            }

            // ======================================================== 0.99.27
            void Sky(Weather w) => FindFirstObjectByType<BiomeSyncer>().ServerSetWeather(w);
            if (P(4))
            {
                yield return Ready("Mortero", 7f); int hp0 = Hp(foe), s0 = NetworkGadget.ShadeFrames; Hold(W.Mortar); me.TestSetAim(72f); yield return new WaitForSeconds(0.4f); me.TestPressFire(); yield return new WaitForSeconds(0.75f); me.TestReleaseFire();
                for (int i = 0; i < 12; i++) { yield return new WaitForSeconds(0.13f); yield return i % 2 == 0 ? Capture($"T4_mortero_{i:00}") : Shot($"T4_mortero_{i:00}", new Vector2(o.x, fy + 2.2f), 4f); }
                yield return new WaitForSeconds(2f); Check($"Mortero: sombra {NetworkGadget.ShadeFrames - s0} · flecha {NetworkGadget.SkyFrames} · la otra {hp0} a {Hp(foe)}", NetworkGadget.ShadeFrames - s0 > 5, "Mortero: no se ve la sombra");

                yield return Ready("Paloma", 8f); hp0 = Hp(foe); int b0 = NetworkGadget.BirdDrops; Hold(W.Pigeon); yield return new WaitForSeconds(0.3f); arsenal.TestClickTarget = foe.Health.BodyCenter; yield return Fire();
                for (int i = 0; i < 16; i++) { yield return new WaitForSeconds(0.1f); var g = FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None).FirstOrDefault(x => x.Type == NetworkGadget.Kind.Pigeon); yield return Shot($"T4_paloma_{i:00}", g != null ? (Vector2)g.transform.position + Vector2.down * 0.7f : foe.Health.BodyCenter + Vector2.up, 2.3f); }
                yield return new WaitForSeconds(3.5f); bool left = FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None).Any(x => x.Type == NetworkGadget.Kind.Pigeon);
                Check($"Paloma: suelta {NetworkGadget.BirdDrops - b0} · la otra {hp0} a {Hp(foe)} · sigue por ahí {left}", NetworkGadget.BirdDrops - b0 == 1 && Hp(foe) < hp0 && Hp(foe) >= hp0 - 46 && !left, "Paloma: no suelta la bomba, no hace daño o no se va");

                yield return Ready("Paloma en la cueva", 6f); Fill(-1f, -0.7f, 6f, 3f, dirt); yield return new WaitForSeconds(0.3f); hp0 = Hp(foe); int c0 = NetworkGadget.BirdCrashes; b0 = NetworkGadget.BirdDrops; Hold(W.Pigeon); yield return new WaitForSeconds(0.3f); arsenal.TestClickTarget = foe.Health.BodyCenter; yield return Fire();
                yield return new WaitForSeconds(6f); Check($"Paloma bajo techo: no suelta ({NetworkGadget.BirdDrops - b0}) · se estampa {NetworkGadget.BirdCrashes - c0} · la otra {hp0} a {Hp(foe)}", NetworkGadget.BirdDrops == b0, "Paloma: suelta la bomba sin sitio");
            }
            if (P(5))
            {
                yield return Ready("Queso santo", 6f); int hp0 = Hp(foe), s0 = HolyShow.Shows; Hold(W.HolyCheese); me.TestSetAim(40f); yield return new WaitForSeconds(0.3f); yield return Fire(0.35f);
                NetworkGadget q = null; for (int i = 0; i < 16; i++) { yield return new WaitForSeconds(0.24f); q = FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None).FirstOrDefault(x => x.Type == NetworkGadget.Kind.HolyCheese); yield return Shot($"T5_queso_{i:00}", (q != null ? (Vector2)q.transform.position : new Vector2(o.x - 1f, fy + 0.4f)) + Vector2.up * 1f, i > 11 ? 4.5f : 3f); }
                yield return new WaitForSeconds(2.5f); Check($"Queso santo: momentos {HolyShow.Shows - s0} · la otra {hp0} a {Hp(foe)} · quedan {FindObjectsByType<HolyShow>(FindObjectsSortMode.None).Length}", HolyShow.Shows - s0 == 1 && FindObjectsByType<HolyShow>(FindObjectsSortMode.None).Length == 0, "Queso santo: no se pone santo o se queda nublado");

                yield return Ready("Estampida", 7f); hp0 = Hp(foe); int p0 = NetworkGadget.HerdPuffs, t0 = NetworkGadget.Tramples; Hold(W.Stampede); yield return new WaitForSeconds(0.3f); yield return Fire();
                for (int i = 0; i < 12; i++) { yield return new WaitForSeconds(0.14f); var h = FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None).Where(x => x.Type == NetworkGadget.Kind.StampedeRat).ToList(); yield return Shot($"T5_manada_{i:00}", new Vector2(h.Count > 0 ? h.Average(x => x.transform.position.x) : foe.transform.position.x, fy + 0.8f), 2.4f); }
                yield return new WaitForSeconds(2.5f); Check($"Estampida: polvo {NetworkGadget.HerdPuffs - p0} · pisotones {NetworkGadget.Tramples - t0} · la otra {hp0} a {Hp(foe)}", NetworkGadget.HerdPuffs - p0 > 30 && NetworkGadget.Tramples > t0 && Hp(foe) < hp0 && Hp(foe) >= hp0 - 45, "Estampida: no pisa o no levanta polvo");
            }
            if (P(6))
            {
                yield return Ready("Martillo", 5f); int h0 = NetworkTrenchArsenal.Heaps; float y0 = me.transform.position.y; Hold(W.Drill); yield return new WaitForSeconds(0.4f); yield return Shot("T6_martillo_listo", me.Health.BodyCenter, 1.7f); yield return Fire(); Vector2 at0 = me.Health.BodyCenter;
                for (int i = 0; i < 9; i++) { yield return new WaitForSeconds(0.12f); yield return Shot($"T6_martillo_{i}", new Vector2(at0.x, me.Health.BodyCenter.y + 0.5f), 2.2f); }
                yield return new WaitForSeconds(1.4f); yield return Shot("T6_martillo_fin", at0 + Vector2.down * 0.9f, 3f); Check($"Martillo: baja {y0 - me.transform.position.y:F1} u · montones {NetworkTrenchArsenal.Heaps - h0} · visto {RatAppearance.TestHammers}", y0 - me.transform.position.y > 2f && NetworkTrenchArsenal.Heaps - h0 >= 2, "Martillo: no baja o no amontona");

                yield return Ready("Paracaídas", 9f); int c0 = NetworkTrenchArsenal.ChutesOpen, d0 = NetworkTrenchArsenal.ChutesDraped, hp0 = Hp(me); Hold(W.Parachute); yield return new WaitForSeconds(0.2f); yield return Fire(); yield return new WaitForSeconds(0.3f); int early = NetworkTrenchArsenal.ChutesOpen - c0; Put(me, new Vector2(o.x - 3f, fy + 5.2f)); tm.Wind.Value = 1f; float x0 = me.transform.position.x;
                bool down = false; for (int i = 0; i < 16; i++) { yield return new WaitForSeconds(down ? 0.1f : 0.26f); yield return Shot($"T6_paracaidas_{i:00}", me.Health.BodyCenter + Vector2.up * 0.8f, 2.4f); down = NetworkTrenchArsenal.ChutesDraped > d0; }
                tm.Wind.Value = 0f; yield return new WaitForSeconds(1.5f); Check($"Paracaídas: en el suelo {early} · abre {NetworkTrenchArsenal.ChutesOpen - c0} · la tapa {NetworkTrenchArsenal.ChutesDraped - d0} · el viento la lleva {me.transform.position.x - x0:F1} u · vida {hp0} a {Hp(me)}", early == 0 && NetworkTrenchArsenal.ChutesOpen - c0 == 1 && NetworkTrenchArsenal.ChutesDraped - d0 == 1 && Mathf.Abs(me.transform.position.x - x0) > 0.4f && Hp(me) == hp0, "Paracaídas: no abre, no tapa, no lo mueve el viento o se hace daño");

                yield return Ready("Kamikaze", 7f); Put(foe, new Vector2(o.x - 2f + 4.6f * Mathf.Clamp(me.Body.speed, 0.6f, 1.1f), fy + 0.4f)); hp0 = Hp(foe); int k0 = NetworkTrenchArsenal.KamikazeRuns, j0 = NetworkTrenchArsenal.Hops; x0 = me.transform.position.x; float fx0 = foe.transform.position.x; Hold(W.Kamikaze); yield return new WaitForSeconds(0.3f); yield return Fire(); me.TestInputX = 1f; bool alive1 = false; float went = 0f;
                for (int i = 0; i < 15; i++) { yield return new WaitForSeconds(0.12f); if (!me.Health.IsDead.Value) { went = me.transform.position.x - x0; alive1 |= i > 8; if (i > 9 && Vector2.Distance(me.transform.position, foe.transform.position) < 1.7f) me.TestPressFire(); } yield return Shot($"T6_kamikaze_{i:00}", new Vector2(x0 + went + 1f, fy + 0.8f), 2.5f); }
                me.TestInputX = 0f; float hop = foe.transform.position.x - fx0; yield return new WaitForSeconds(2.5f); Check($"Kamikaze: corre {went:F1} u · viva a mitad {alive1} · botes {NetworkTrenchArsenal.Hops - j0} · muere {me.Health.IsDead.Value} · la otra {hp0} a {Hp(foe)}", NetworkTrenchArsenal.KamikazeRuns - k0 == 1 && went > 3f && alive1 && me.Health.IsDead.Value && Hp(foe) < hp0, "Kamikaze: no corre, no revienta o no alcanza");
            }
            if (P(7))
            {
                yield return Ready("Ola de calor", 4f); WaterPools.Ensure(); Fill(-1.6f, -2.5f, 0.6f, -2f, air); for (int i = 0; i < 700; i++) WaterPools.Pour(o + new Vector2(Random.Range(-1.4f, 0.4f), -1.8f)); yield return new WaitForSeconds(1.2f); int w0 = WaterPools.Count, g0 = HeatFx.Cracks, s0 = RatAppearance.TestSweat; Sky(Weather.Calor);
                for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.7f); yield return Shot($"T7_calor_{i}", i % 2 == 0 ? me.Health.BodyCenter : new Vector2(o.x - 1.5f, fy + 0.6f), i % 2 == 0 ? 1.6f : 3.4f); }
                Check($"Calor: grietas {HeatFx.Cracks - g0} · sudor {RatAppearance.TestSweat - s0} · vapor {HeatFx.Steams} · agua {w0} a {WaterPools.Count}", HeatFx.Cracks - g0 > 15 && RatAppearance.TestSweat - s0 > 10 && HeatFx.Steams > 5, "Calor: no hay grietas, sudor o vapor");
                yield return Capture("T7_calor_lejos"); Sky(Weather.Despejado);

                yield return Ready("Lluvia ácida", 5f); Fill(-0.6f, 0.6f, 2.6f, 0.9f, dirt); int m0 = AcidFx.Marks, f0 = RatAppearance.TestFumes, d0 = RatAppearance.TestDry; Sky(Weather.Acido);
                for (int i = 0; i < 8; i++) { yield return new WaitForSeconds(0.9f); yield return Shot($"T7_acido_{i}", i % 2 == 0 ? me.Health.BodyCenter : new Vector2(o.x - 1f, fy + 0.8f), i % 2 == 0 ? 1.6f : 3.6f); }
                Check($"Ácido: marcas {AcidFx.Marks - m0} · charcos {AcidFx.Pools} · humo {RatAppearance.TestFumes - f0} · a cubierto {RatAppearance.TestDry - d0}", AcidFx.Marks - m0 > 15 && AcidFx.Pools > 0 && RatAppearance.TestFumes - f0 > 15 && RatAppearance.TestDry > d0, "Ácido: no hay marcas, charcos, humo o cobijo");
                yield return Capture("T7_acido_lejos"); Sky(Weather.Despejado);
            }
        }
    }
}
