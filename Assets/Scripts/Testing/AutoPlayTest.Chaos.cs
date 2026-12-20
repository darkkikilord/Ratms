using System.Collections;
using System.Linq;
using Ratms.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.84 — Papel "chaos" (<c>tools\autotest.ps1 -Role chaos</c>): una partida
    ///  local en modo Caos; enciende los modificadores uno a uno y comprueba con
    ///  números que cada uno HACE lo que dice su carta. Al final, jetpack.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunChaos()
        {
            Log("Papel: MODO CAOS");
            MatchRules.OverrideLocalTeams = 2;
            MatchRules.OverrideRatsPerTeam = 2;
            MatchRules.OverrideTurnSeconds = 60;
            MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideWeather = Weather.Despejado;
            MatchRules.OverrideBarrels = 0;
            MatchRules.OverrideCrateChance = 0f;
            MatchRules.OverrideDeathBlast = false;
            MatchRules.Game = GameMode.Caos;
            // Baraja sin nada que mueva a las ratas solo: la primera carta no debe estropear las medidas
            Chaos.OverrideEnabled = 1u << (int)ChaosMod.Vampires | 1u << (int)ChaosMod.Karma | 1u << (int)ChaosMod.Glass | 1u << (int)ChaosMod.Shove;
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 30f, "el menú");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);
            mm.OnPlay();
            yield return new WaitForSeconds(0.5f);
            yield return Capture("K00_reglas_caos");
            Ratms.UI.ChaosPicker.Open();
            yield return new WaitForSeconds(0.4f);
            yield return Capture("K01_elegir_modificadores");
            Ratms.UI.ChaosPicker.Close();
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && tm.ChaosMask.Value != 0u, 40f, "las cartas del Caos");
            if (finished) yield break;
            yield return new WaitForSeconds(1.9f);
            yield return Capture("K02_cartas");
            int Bits(uint m) { int n = 0; for (; m != 0; m &= m - 1) n++; return n; }
            Check($"Caos → empieza con {Bits(tm.ChaosMask.Value)} modificadores", Bits(tm.ChaosMask.Value) == 2, "Caos: no empieza con dos modificadores");
            yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue, 20f, "el primer turno");
            if (finished) yield break;

            // ---- Cambio por ronda: con 2 equipos, al acabar 2 turnos cambia uno ----
            uint first = tm.ChaosMask.Value;
            for (int k = 0; k < 2; k++)
            {
                yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue, 20f, "el turno");
                if (k == 1) Check("Caos → tras UN turno no cambia", tm.ChaosMask.Value == first, "Caos: cambia antes de acabar la ronda");
                tm.TurnTimeRemaining.Value = 0.05f;
                yield return WaitFor(() => tm.InTransition.Value, 5f, "el fin del turno");
            }
            yield return new WaitForSeconds(1.6f);
            yield return Capture("K03_cambio_de_planes");
            uint second = tm.ChaosMask.Value;
            Check($"Caos → al acabar la ronda cambia uno y solo uno (siguen {Bits(second)})", Bits(second) == 2 && Bits(first & second) == 1, "Caos: el cambio de ronda no es de uno");
            Chaos.OverrideEnabled = 0u;   // a partir de aquí los enciende la prueba
            yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue, 20f, "el turno");
            if (finished) yield break;

            NetworkPlayerMovement rat = FindLocalRatOfTurn(tm);
            NetworkHealth me = rat.GetComponent<NetworkHealth>();
            var foe = FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None).First(m => m.IsSpawned && m.TeamIndex.Value != rat.TeamIndex.Value && !m.GetComponent<NetworkHealth>().IsDead.Value);
            var fh = foe.GetComponent<NetworkHealth>();
            var weapons = rat.GetComponentInChildren<WeaponsMenuUI>();
            var rb = rat.GetComponent<Rigidbody2D>();
            var gen = FindFirstObjectByType<Ratms.World.TerrainGenerator>();
            void Refill() { tm.TurnTimeRemaining.Value = 60f; me.CurrentHealth.Value = me.MaxHealth; fh.CurrentHealth.Value = fh.MaxHealth; }
            IEnumerator Set(string name, params ChaosMod[] mods) { Log($"---- {name} ----"); Refill(); tm.TestSetChaos(mods); yield return new WaitForSeconds(0.1f); }
            // Plataforma ancha y plana en el aire: misma pista para todas las medidas
            var terrain = FindFirstObjectByType<Ratms.World.DestructibleTerrain>();
            Vector2 pad = new Vector2(terrain.transform.position.x + terrain.WorldSize.x * 0.5f, terrain.transform.position.y + terrain.WorldSize.y - 5f);
            NetworkDestructibleTerrain.Instance.ServerSandbags(pad, 22f, 1f);
            IEnumerator Home(float x = 0f)
            {
                rat.TestInputX = 0f;
                rat.ForceMoveClientRpc(pad + new Vector2(x, 1.6f));
                yield return new WaitForSeconds(0.7f);
                rat.TestResetFallTracking();
            }
            yield return Home();

            // ---- Cafeína ----
            IEnumerator Walk(System.Action<float> result)
            {
                yield return Home(-4f);
                float x0 = me.BodyCenter.x;
                rat.TestInputX = 1f;
                yield return new WaitForSeconds(1.2f);
                rat.TestInputX = 0f;
                result(me.BodyCenter.x - x0);
            }
            float normal = 0f, fast = 0f, reversed = 0f;
            yield return Set("Cafeína y controles al revés");
            yield return Walk(v => normal = v);
            yield return Set("Cafeína", ChaosMod.Caffeine);
            yield return Walk(v => fast = v);
            yield return Set("Controles al revés", ChaosMod.Reversed);
            yield return Walk(v => reversed = v);
            Check($"Cafeína → anda {normal:0.00} u normal y {fast:0.00} u con café", fast > normal * 1.6f, "Cafeína: no corre el doble");
            Check($"Al revés → pulsando derecha anda {reversed:0.00} u", reversed < -0.5f, "Controles al revés: no se invierten");

            // ---- Gravedad lunar ----
            IEnumerator Jump(System.Action<float> result)
            {
                yield return Home();
                float y0 = me.BodyCenter.y, top = 0f;
                rat.TestJumpHeld = true; rat.TestPressJump();
                for (float t = 0f; t < 1.8f; t += Time.deltaTime) { top = Mathf.Max(top, me.BodyCenter.y - y0); yield return null; }
                rat.TestJumpHeld = false;
                result(top);
            }
            float j0 = 0f, j1 = 0f;
            yield return Set("Gravedad normal");
            yield return Jump(v => j0 = v);
            yield return Set("Gravedad lunar", ChaosMod.Moon);
            yield return Jump(v => j1 = v);
            Check($"Luna → salta {j0:0.00} u normal y {j1:0.00} u en la luna", j1 > j0 * 1.7f, "Gravedad lunar: no salta más");
            yield return Set("Sin luna");
            Check($"Al irse la luna la gravedad vuelve ({Physics2D.gravity.y:0.00})", Physics2D.gravity.y < -9f, "La gravedad se queda en la luna");

            // ---- Ratas de goma ----
            yield return Set("Ratas de goma", ChaosMod.RubberRats);
            yield return Home();
            int h0 = me.CurrentHealth.Value;
            rat.ForceMoveClientRpc(pad + Vector2.up * 11f);
            yield return WaitFor(() => rb.linearVelocity.y < -6f, 3f, "que caiga", fatal: false);
            yield return WaitFor(() => rb.linearVelocity.y > 2f, 3f, "que rebote", fatal: false);
            float bounce = rb.linearVelocity.y;
            yield return new WaitForSeconds(1.5f);
            Check($"Goma → rebota a {bounce:0.0} u/s y pierde {h0 - me.CurrentHealth.Value} de vida", bounce > 2f && me.CurrentHealth.Value == h0, "Ratas de goma: no rebotan o se hacen daño");

            // ---- Daño: cristal, vampiras y karma ----
            yield return Set("Cristal", ChaosMod.Glass);
            fh.ApplyDamageServer(10, fh.BodyCenter, DamageType.Bullet);
            int glass = fh.MaxHealth - fh.CurrentHealth.Value;
            Check($"Cristal → un golpe de 10 quita {glass}", glass == 30, "Ratas de cristal: no triplica el daño");
            yield return Set("Vampiras", ChaosMod.Vampires);
            me.CurrentHealth.Value = 40;
            fh.ApplyDamageServer(20, fh.BodyCenter, DamageType.Bullet);
            Check($"Vampiras → de 40 a {me.CurrentHealth.Value} tras quitar 20", me.CurrentHealth.Value == 50, "Vampiras: no cura la mitad");
            yield return Set("Karma", ChaosMod.Karma);
            yield return Home();   // que no cuente un aterrizaje de la prueba anterior
            me.CurrentHealth.Value = me.MaxHealth;
            h0 = me.CurrentHealth.Value;
            fh.ApplyDamageServer(20, fh.BodyCenter, DamageType.Bullet);
            yield return new WaitForSeconds(0.3f);
            Check($"Karma → yo pierdo {h0 - me.CurrentHealth.Value} tras quitar 20", h0 - me.CurrentHealth.Value == 6, "Karma: no devuelve el daño");

            // ---- Empujón ×3 ----
            // Se mide la velocidad con la que sale: en el aire, √3 de velocidad = el triple de distancia
            IEnumerator Push(System.Action<float> result)
            {
                yield return Home(-8f);
                me.ApplyKnockbackClientRpc(new Vector2(3.2f, 2.2f) * rb.mass, 0.6f);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                result(rb.linearVelocity.magnitude);
                yield return new WaitForSeconds(1.5f);
            }
            float p0 = 0f, p1 = 0f;
            yield return Set("Empujón normal");
            yield return Push(v => p0 = v);
            yield return Set("A tomar viento", ChaosMod.Shove);
            yield return Push(v => p1 = v);
            Check($"A tomar viento → sale a {p0:0.0} u/s normal y a {p1:0.0} u/s (×{p1 / Mathf.Max(0.01f, p0):0.00}: en el aire, {p1 * p1 / Mathf.Max(0.01f, p0 * p0):0.0} veces más lejos)", p1 > p0 * 1.6f, "A tomar viento: no manda más lejos");

            // ---- Tallas, cambiazo, cajas, patata y marea: pasan al empezar el turno ----
            IEnumerator NextTurn()
            {
                tm.TurnTimeRemaining.Value = 0.05f;
                yield return WaitFor(() => tm.InTransition.Value, 5f, "el fin del turno");
                yield return WaitFor(() => tm.CurrentRatId.Value != ulong.MaxValue, 20f, "el turno");
                rat = FindLocalRatOfTurn(tm); me = rat.GetComponent<NetworkHealth>(); weapons = rat.GetComponentInChildren<WeaponsMenuUI>(); rb = rat.GetComponent<Rigidbody2D>();
                foe = FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None).First(m => m.IsSpawned && m.TeamIndex.Value != rat.TeamIndex.Value && !m.GetComponent<NetworkHealth>().IsDead.Value);
                fh = foe.GetComponent<NetworkHealth>();
            }
            System.Collections.Generic.List<NetworkPlayerMovement> Rats() => FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None).Where(m => m.IsSpawned && !m.GetComponent<NetworkHealth>().IsDead.Value).OrderBy(m => m.NetworkObjectId).ToList();

            yield return Set("Tallas al azar", ChaosMod.RandomSizes);
            yield return NextTurn(); if (finished) yield break;
            var sizes = Rats().Select(r => r.SizeMul.Value).ToList();
            yield return new WaitForSeconds(0.5f);
            yield return Capture("K04_tallas");
            Check($"Tallas → {string.Join(" / ", sizes.Select(s => s.ToString("0.00")))}", sizes.All(s => Mathf.Abs(s - 1f) > 0.05f) && sizes.Distinct().Count() > 1, "Tallas: no cambian");
            yield return Set("Fuera tallas");
            Check("Al irse las tallas, todas miden 1", Rats().All(r => Mathf.Approximately(r.SizeMul.Value, 1f)), "Tallas: no vuelven a su tamaño");

            yield return Set("Cambiazo general", ChaosMod.MusicalChairs);
            var before = Rats().ToDictionary(r => r.NetworkObjectId, r => r.GetComponent<NetworkHealth>().BodyCenter);
            yield return NextTurn(); if (finished) yield break;
            int moved = Rats().Count(r => before.TryGetValue(r.NetworkObjectId, out var p) && Vector2.Distance(p, r.GetComponent<NetworkHealth>().BodyCenter) > 1f);
            Check($"Cambiazo general → cambian de sitio {moved} de {before.Count}", moved >= before.Count - 1, "Cambiazo general: no se mueven");

            yield return Set("Lluvia de cajas", ChaosMod.CrateRain);
            yield return NextTurn(); if (finished) yield break;
            int crates = tm.ItemCount(NetworkTurnManager.ItemKind.WeaponCrate) + tm.ItemCount(NetworkTurnManager.ItemKind.HealthCrate);
            Check($"Lluvia de cajas → {crates} cajas", crates >= 1, "Lluvia de cajas: no caen");

            yield return Set("Patata caliente", ChaosMod.HotPotato);
            yield return NextTurn(); if (finished) yield break;
            yield return new WaitForSeconds(1.2f);
            var holder = Rats().FirstOrDefault(r => r.NetworkObjectId == tm.PotatoRat.Value);
            bool passed = false;
            if (holder != null)
            {
                CameraFollow.Instance?.SetTarget(holder.transform);
                yield return new WaitForSeconds(0.8f);
                yield return Capture("K05_patata");
                var other = Rats().First(r => r != holder);
                other.ForceMoveClientRpc(holder.GetComponent<NetworkHealth>().BodyCenter + Vector2.up * 0.6f);
                yield return WaitFor(() => tm.PotatoRat.Value != holder.NetworkObjectId, 3f, "que pase la patata", fatal: false);
                passed = tm.PotatoRat.Value != holder.NetworkObjectId && tm.PotatoRat.Value != NetworkTurnManager.NoRat;
            }
            Check($"Patata → la tiene {holder?.RatName.Value} · se pasa al tocar: {passed}", holder != null && passed, "Patata caliente: no se pasa");

            yield return Set("Huracán y turnos cortos", ChaosMod.Hurricane, ChaosMod.ShortTurns);
            yield return NextTurn(); if (finished) yield break;
            Check($"Huracán → viento {tm.Wind.Value:0.0} · turno de {tm.TurnDuration:0} s", Mathf.Abs(tm.Wind.Value) > 0.99f && tm.TurnDuration <= 10f, "Huracán o turnos cortos: no se aplican");

            yield return Set("Marea loca", ChaosMod.CrazyTide);
            yield return NextTurn(); if (finished) yield break;
            float tide0 = tm.Tide.Value;
            yield return NextTurn(); if (finished) yield break;
            Check($"Marea loca → {tide0:0.0} y luego {tm.Tide.Value:0.0}", Mathf.Abs(tm.Tide.Value - tide0) > 0.8f, "Marea loca: no sube ni baja");
            yield return Set("Bombardeo", ChaosMod.Bombing);
            Check($"Al irse la marea el agua vuelve ({tm.Tide.Value:0.0})", Mathf.Abs(tm.Tide.Value) < 0.01f, "Marea loca: se queda alta");
            int fell = 0;
            tm.TurnTimeRemaining.Value = 0.05f;
            for (float t = 0f; t < 4f; t += 0.05f)
            {
                fell = Mathf.Max(fell, FindObjectsByType<NetworkMissile>(FindObjectsSortMode.None).Length + FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None).Count(g => g.Type == NetworkGadget.Kind.Anvil));
                yield return new WaitForSeconds(0.05f);
            }
            Check($"Bombardeo → caen {fell} cosas a la vez", fell >= 1, "Bombardeo: no cae nada");

            // ---- Disparos: triple, goma, racimo, retroceso, pólvora ----
            IEnumerator Shoot(W w, Vector2 aimAt, float hold)
            {
                weapons.SelectedIndexNet.Value = (int)w;
                yield return new WaitForSeconds(0.2f);
                AimAt(rat, aimAt);
                yield return new WaitForSeconds(0.2f);
                rat.TestPressFire();
                yield return new WaitForSeconds(hold);
                rat.TestReleaseFire();
                yield return new WaitForSeconds(0.08f);
            }
            int Missiles() => FindObjectsByType<NetworkMissile>(FindObjectsSortMode.None).Count(m => m.IsSpawned);
            int Grenades() => FindObjectsByType<NetworkGrenade>(FindObjectsSortMode.None).Count(m => m.IsSpawned);

            yield return Set("Triple ración y retroceso", ChaosMod.TripleShot, ChaosMod.Recoil);
            yield return NextTurn(); if (finished) yield break;
            yield return Home();
            float face = rat.FacingRight ? 1f : -1f;
            yield return Shoot(W.Bazooka, me.BodyCenter + new Vector2(face * 6f, 3f), 0.8f);
            int three = Missiles();
            float kick = 0f;
            for (float tk = 0f; tk < 0.3f; tk += Time.deltaTime) { kick = Mathf.Max(kick, rb.linearVelocity.x * -face); yield return null; }
            yield return Capture("K06_triple");
            Check($"Triple ración → {three} misiles · retroceso {kick:0.0} u/s", three == 3 && kick > 3f, "Triple ración o retroceso: no salen");
            yield return WaitFor(() => Missiles() == 0, 9f, "que exploten", fatal: false);

            yield return Set("Granadas de goma", ChaosMod.RubberNades, ChaosMod.BigBang);
            yield return NextTurn(); if (finished) yield break;
            yield return Home();
            face = rat.FacingRight ? 1f : -1f;
            yield return Shoot(W.Grenade, me.BodyCenter + new Vector2(face * 2f, 4f), 0.35f);
            var nade = FindObjectsByType<NetworkGrenade>(FindObjectsSortMode.None).FirstOrDefault();
            float slowest = 99f;
            if (nade != null)
            {
                var nrb = nade.GetComponent<Rigidbody2D>();
                yield return new WaitForSeconds(1.6f);
                for (float t = 0f; t < 0.8f && nade != null; t += Time.deltaTime) { slowest = Mathf.Min(slowest, nrb.linearVelocity.magnitude); yield return null; }
            }
            Check($"Granadas de goma → tras 2 s sigue a {slowest:0.0} u/s como mínimo", nade != null && slowest < 90f && slowest > 2f, "Granadas de goma: se paran");
            Check($"Pólvora de más → radio 3 pasa a {Chaos.BlastRadius(3f):0.0} y un agujerito de 0,3 sigue en {Chaos.BlastRadius(0.3f):0.0}", Mathf.Approximately(Chaos.BlastRadius(3f), 6f) && Mathf.Approximately(Chaos.BlastRadius(0.3f), 0.3f), "Pólvora de más: radios mal");
            yield return WaitFor(() => Grenades() == 0, 6f, "la explosión", fatal: false);

            yield return Set("Todo es racimo", ChaosMod.ClusterAll);
            yield return new WaitForSeconds(0.3f);
            tm.ServerBlast050(pad + new Vector2(6f, 1f), 2f, 5, 2f);
            yield return new WaitForSeconds(0.35f);
            int bomblets = Grenades();
            yield return new WaitForSeconds(2.2f);
            Check($"Todo es racimo → {bomblets} bombitas y luego quedan {Grenades()} (no se multiplican)", bomblets == 3 && Grenades() == 0, "Todo es racimo: no salen tres o no paran");

            // ---- Jetpack ----
            yield return Set("Jetpack");
            yield return NextTurn(); if (finished) yield break;
            NetworkDestructibleTerrain.Instance.ServerSandbags(pad, 22f, 1f);
            yield return Home();
            int ammo0 = tm.AmmoOf(rat.TeamIndex.Value, W.Jetpack);
            weapons.SelectedIndexNet.Value = (int)W.Jetpack;
            yield return new WaitForSeconds(0.3f);
            float jy = me.BodyCenter.y, jx = me.BodyCenter.x, up = 0f;
            rat.TestInputX = 1f;
            rat.TestJetHeld = true;
            for (float t = 0f; t < 1.3f; t += Time.deltaTime) { up = Mathf.Max(up, me.BodyCenter.y - jy); yield return null; }
            yield return Capture("K07_jetpack");
            float fuel = rat.JetFuel01;
            rat.TestJetHeld = false;
            rat.TestInputX = 0f;
            yield return new WaitForSeconds(2.5f);
            Check($"Jetpack → sube {up:0.0} u, avanza {me.BodyCenter.x - jx:0.0} u, queda {fuel:P0} de depósito, gasta {ammo0 - tm.AmmoOf(rat.TeamIndex.Value, W.Jetpack)} · puede disparar después: {!rat.FiredThisTurn}",
                  up > 2.5f && fuel < 0.9f && fuel > 0.2f && ammo0 - tm.AmmoOf(rat.TeamIndex.Value, W.Jetpack) == 1 && !rat.FiredThisTurn, "Jetpack: no vuela bien o gasta el turno");

            MatchRules.Game = GameMode.Normal;
            Chaos.OverrideEnabled = null;
            Log("Modo Caos: fin ✓");
            Finish(null);
        }
    }
}
