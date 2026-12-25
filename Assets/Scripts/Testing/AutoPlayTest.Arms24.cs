using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;
using GK = Ratms.Networking.NetworkGadget.Kind;

namespace Ratms.Testing
{
    /// <summary>0.99.24 — papel "golpes": apuntado, misil, mina, meteoritos, lapa, compañeras, pasarela, sacos, pala, puño, bate y bayoneta (por partes: -hitPart 0..5).</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunHits24()
        {
            Log("Papel: ARMAS QUE SE NOTAN (0.99.24)");
            MatchRules.OverrideMapEvents = false; MatchRules.OverrideDeathBlast = false; MatchRules.OverrideBarrels = 0; MatchRules.OverrideCollapse = false; MatchRules.OverrideMutilations = false;
            NetworkTurnManager tm = null; yield return EnterCalmMatch(t => tm = t); if (finished) yield break;
            var land = DestructibleTerrain.First; Vector2 low = land.transform.position, o = low + land.WorldSize * 0.5f; var cam = CameraFollow.Instance;
            float fy = o.y - 2f; var air = new Color32(0, 0, 0, 0); var dirt = new Color32(116, 82, 50, 255);
            void Fill(float x0, float y0, float x1, float y1, Color32 c) => DestructibleTerrain.TestFillRectWorld(o + new Vector2(x0, y0), o + new Vector2(x1, y1), c);
            void Floor() { Fill(-14f, -2f, 14f, 8f, air); Fill(-14f, -5f, 14f, -2f, dirt); }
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
                float calm = 0f; for (float t = 0f; t < 25f; t += 0.5f) { bool free = !tm.InTransition.Value && tm.CurrentRat != null; if (free && !tm.CurrentRat.FiredThisTurn && !tm.CurrentRat.Health.IsDead.Value) { if (++calm >= 3) break; yield return new WaitForSeconds(0.4f); continue; } calm = 0; if (free) { tm.TestEndTurnServer(); yield return new WaitForSeconds(1f); } yield return new WaitForSeconds(0.5f); }
                tm.Wind.Value = 0f; me = tm.CurrentRat; menu = me.GetComponentInChildren<WeaponsMenuUI>(); arsenal = me.GetComponent<NetworkTrenchArsenal>(); menu.SelectedIndexNet.Value = (int)W.None;
                foreach (var m in NetworkPlayerMovement.All) if (m != null && !m.Health.IsDead.Value) m.Health.CurrentHealth.Value = 100;
                foreach (var w in new[] { W.Bazooka, W.Bow, W.Molotov, W.Homing, W.Mine, W.Meteors, W.Limpet, W.GrannyRat, W.RabidRat, W.RatBomb, W.Girder, W.Sandbags, W.Shovel, W.FirePunch, W.Bat, W.Bayonet }) if (tm.AmmoOf(me.TeamIndex.Value, w) == 0) tm.TestGiveAmmo(me.TeamIndex.Value, w, 2);
                var rest = NetworkPlayerMovement.All.Where(m => m != null && m != me && !m.Health.IsDead.Value).OrderBy(m => m.TeamIndex.Value == me.TeamIndex.Value).ToList(); foe = rest[0];
                Put(me, new Vector2(o.x - 4f, fy + 0.4f)); Put(foe, new Vector2(o.x - 4f + dist, fy + 0.4f)); for (int i = 1; i < rest.Count; i++) Put(rest[i], new Vector2(o.x + 11f + i * 0.6f, fy + 0.4f));
                yield return new WaitForSeconds(0.9f); me.TestFace(true); foe.TestFace(false);
            }
            void Hold(W w) => menu.SelectedIndexNet.Value = (int)w;
            IEnumerator Fire(float hold = 0.08f) { me.TestPressFire(); yield return new WaitForSeconds(hold); me.TestReleaseFire(); }
            NetworkGadget Find(GK k) => FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None).FirstOrDefault(g => g.IsSpawned && g.Type == k);
            int Hp(NetworkPlayerMovement m) => m.Health.CurrentHealth.Value;
            int part = -1; var argv = System.Environment.GetCommandLineArgs(); for (int i = 0; i < argv.Length - 1; i++) if (argv[i] == "-hitPart") int.TryParse(argv[i + 1], out part);
            bool P(int n) => part < 0 || part == n;

            if (P(0))
            {
                // ---- el parte de guerra: ¿la cruz dice la verdad? ----
                foreach (var (w, aim, secs, wind, kind) in new[] { (W.Bazooka, 40f, 0.75f, 0f, GK.None), (W.Bazooka, 55f, 0.8f, 1f, GK.None), (W.Bazooka, 55f, 0.8f, -1f, GK.None), (W.Bow, 30f, 0.5f, 1f, GK.Arrow), (W.Molotov, 45f, 0.6f, -1f, GK.Molotov) })
                {
                    yield return Ready($"Apuntado {w} viento {wind}", 9f); tm.Wind.Value = wind; Hold(w); me.TestSetAim(aim); yield return new WaitForSeconds(0.5f);
                    if (w == W.Bazooka && wind == 0f) yield return Capture("H0_apunta");
                    me.TestPressFire(); yield return new WaitForSeconds(secs * 0.5f); yield return Capture($"H0_{w}_{wind}_carga"); yield return new WaitForSeconds(secs * 0.5f); yield return Capture($"H0_{w}_{wind}_lista");
                    yield return new WaitForEndOfFrame(); Vector2 said = TrajectoryDots.TestLanding; string phrase = TrajectoryDots.TestPhrase; me.TestReleaseFire(); yield return null; Vector2 last = me.Health.BodyCenter; float t0 = Time.time, still = 0f; bool seen = false;
                    while (Time.time - t0 < 7f)
                    {
                        Transform pr = null; if (kind == GK.None) { var ms = FindFirstObjectByType<NetworkMissile>(); if (ms != null) pr = ms.transform; } else { var g = Find(kind); if (g != null) pr = g.transform; }
                        if (pr != null) { if (kind == GK.Arrow && seen && ((Vector2)pr.position - last).magnitude < 0.0005f) { still += Time.deltaTime; if (still > 0.3f) break; } else still = 0f; seen = true; last = pr.position; } else if (seen) break; yield return null;
                    }
                    float off = Vector2.Distance(said, last); Check($"{w} con viento {wind}: la cruz en ({said.x - o.x:F1}, {said.y - o.y:F1}) y cae en ({last.x - o.x:F1}, {last.y - o.y:F1}) → {off:F2} u · «{phrase}»", seen && off < 1.1f && phrase.Length > 0, $"Apuntado: {w} con viento {wind} no cae donde dice la cruz"); yield return new WaitForSeconds(2f);
                }
                var es = TrajectoryDots.AllPhrases().Where(x => !Ratms.UI.Loc.TestHas(x)).ToList(); Check($"Frases del general sin traducir: {es.Count}", es.Count == 0, "Apuntado: frases sin traducir: " + string.Join(", ", es));
            }

            if (P(1))
            {
                // ---- teledirigido ----
                yield return Ready("Misil", 9f); Hold(W.Homing); yield return new WaitForSeconds(0.4f); NetworkGadget.TestLock = 0f; int h0 = Hp(foe); arsenal.TestClickTarget = foe.Health.BodyCenter;
                for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.2f); yield return Shot($"H1_misil_{i}", o + new Vector2(0.5f, 0.6f), 4.2f); }
                yield return new WaitForSeconds(1.5f); Check($"Misil → la mira se cierra hasta {NetworkGadget.TestLock:F2} · quita {h0 - Hp(foe)}", NetworkGadget.TestLock > 0.8f && h0 - Hp(foe) > 20, "Misil: no se cierra la mira o no da");

                // ---- mina: la pisa la otra andando ----
                yield return Ready("Mina", 8f); Hold(W.Mine); yield return new WaitForSeconds(0.3f); yield return Fire(); yield return new WaitForSeconds(0.2f); Put(me, new Vector2(o.x - 9f, fy + 0.4f)); yield return new WaitForSeconds(2.4f);
                var mine = Find(GK.Mine); if (mine != null) yield return Shot("H1_mina_espera", (Vector2)mine.transform.position + Vector2.up * 0.5f, 1.4f); int k0 = NetworkGadget.MineClicks; h0 = Hp(foe);
                if (mine != null)
                {
                    Vector2 mp = mine.transform.position; Put(foe, mp + Vector2.up * 0.4f); yield return WaitFor(() => NetworkGadget.MineClicks > k0, 3f, "el clic", fatal: false); float t1 = Time.time, x0 = foe.transform.position.x; bool rooted = foe.Rooted;
                    for (int i = 0; i < 3; i++) { yield return new WaitForSeconds(0.14f); yield return Shot($"H1_mina_clic{i}", mp + Vector2.up * 0.6f, 1.5f); }
                    yield return WaitFor(() => mine == null || !mine.IsSpawned, 3f, "que reviente", fatal: false); float wait = Time.time - t1; yield return Shot("H1_mina_bum", mp + Vector2.up, 3f);
                    Check($"Mina → clic: {NetworkGadget.MineClicks > k0} · clavada: {rooted} · tarda {wait:F2} s · quita {h0 - Hp(foe)}", rooted && wait > 0.6f && wait < 1.6f && h0 - Hp(foe) is > 25 and < 50, "Mina: no hace clic, no la deja clavada o el daño ha cambiado");
                }
                else Check("Mina → no hay mina", false, "Mina: no aparece");

                // ---- meteoritos ----
                yield return Ready("Meteoritos", 7f); Hold(W.Meteors); yield return new WaitForSeconds(0.3f); int r0 = MeteorRock.Landed; yield return Fire();
                for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(0.55f); var g = Find(GK.Meteor); Vector2 at = g != null ? (Vector2)g.transform.position : o; yield return Shot($"H1_meteoro_{i}", at, i < 2 ? 3f : 6f); }
                yield return new WaitForSeconds(3.5f); var rock = FindFirstObjectByType<MeteorRock>(); if (rock != null) yield return Shot("H1_roca", rock.transform.position, 1.8f);
                Check($"Meteoritos → pedruscos en su cráter {MeteorRock.Landed - r0}", MeteorRock.Landed - r0 >= 5, "Meteoritos: no dejan pedrusco"); yield return new WaitForSeconds(4f); if (rock != null) yield return Shot("H1_roca_luego", rock.transform.position, 1.8f);
            }

            if (P(2))
            {
                // ---- lapa ----
                yield return Ready("Lapa", 7f); Hold(W.Limpet); yield return new WaitForSeconds(0.6f); yield return Shot("H2_lapa_mano", me.Health.BodyCenter, 1.2f);
                foreach (var n in new[] { 4, 2, 1 }) { tm.AttachLimpetServer(foe, n); yield return new WaitForSeconds(0.9f); yield return Shot($"H2_lapa_{n}", foe.Health.BodyCenter, 1.2f); }
                int shown = foe.LimpetTurns.Value; tm.TestLimpetTurns(foe, 3); yield return null; bool three = foe.LimpetTurns.Value == 3; tm.TestLimpetTurnEnd(); yield return null; bool two = foe.LimpetTurns.Value == 2; int h0 = Hp(foe); tm.TestLimpetTurnEnd(); tm.TestLimpetTurnEnd(); yield return new WaitForSeconds(0.5f);
                Check($"Lapa → marca {shown}, luego 3: {three}, luego 2: {two} · revienta y quita {h0 - Hp(foe)}", shown == 1 && three && two && !foe.HasLimpet.Value && h0 - Hp(foe) > 30, "Lapa: la cuenta no cuadra o no revienta"); yield return new WaitForSeconds(1.5f);

                // ---- las tres compañeras ----
                foreach (var (w, k, n) in new[] { (W.GrannyRat, GK.GrannyRat, "abuela"), (W.RabidRat, GK.RabidRat, "rabiosa"), (W.RatBomb, GK.RatBomb, "bomba") })
                {
                    yield return Ready(n, 5f); Hold(w); yield return new WaitForSeconds(0.3f); h0 = Hp(foe); yield return Fire(); int shots = 0; float t0 = Time.time;
                    while (Time.time - t0 < 10f) { yield return new WaitForSeconds(shots < 3 ? 0.35f : 0.25f); var g = Find(k); if (g == null) { if (Time.time - t0 > 1f) break; continue; } if (shots < 9) yield return Shot($"H2_{n}_{shots}", (Vector2)g.transform.position + Vector2.up * 0.3f, 1.3f); shots++; if (k == GK.RatBomb && shots == 9) { me.TestPressFire(); yield return null; me.TestReleaseFire(); } }
                    yield return new WaitForSeconds(0.6f); Check($"{n} → quita {h0 - Hp(foe)}", shots > 2, $"{n}: no sale"); yield return new WaitForSeconds(1f);
                }
            }

            if (P(3))
            {
                // ---- pasarela con suelo debajo, y sin nada debajo ----
                yield return Ready("Pasarela", 12f); Hold(W.Girder); yield return new WaitForSeconds(0.3f); Vector2 gp = new(o.x, fy + 2.4f); int d0 = BuildDrop.Drops; arsenal.TestClickTarget = gp;
                for (int i = 0; i < 5; i++) { yield return new WaitForSeconds(0.13f); yield return Shot($"H3_pasarela_{i}", gp + Vector2.up * 0.2f, 3.2f); } yield return new WaitForSeconds(1.4f); yield return Shot("H3_pasarela_puesta", gp + Vector2.down * 0.6f, 2.6f);
                var (legs, balls) = GirderLegs.TestCount; bool solid = DestructibleTerrain.IsSolidAtWorld(gp); Check($"Pasarela → sólida: {solid} · patas {legs} · globos {balls}", solid && legs == 2 && balls == 0 && BuildDrop.Drops > d0, "Pasarela: sin patas o no aparece");
                Fill(-1f, 0.1f, 14f, 0.8f, air); yield return new WaitForSeconds(1f); yield return Shot("H3_pasarela_rota", gp + Vector2.down * 0.6f, 2.6f); Check($"Le quito media pasarela → patas {GirderLegs.TestCount.legs}", GirderLegs.TestCount.legs == 1, "Pasarela: la pata se queda flotando");
                yield return Ready("Pasarela en el aire", 14f); Fill(-1.6f, -9f, 8f, -2f, air); yield return new WaitForSeconds(0.3f); Hold(W.Girder); yield return new WaitForSeconds(0.3f); gp = new(o.x + 3f, fy + 1.4f); arsenal.TestClickTarget = gp; yield return new WaitForSeconds(2.2f); yield return Shot("H3_pasarela_globos", gp + Vector2.up * 0.4f, 3f);
                Check($"Sin nada debajo → globos {GirderLegs.TestCount.balloons}", GirderLegs.TestCount.balloons == 2, "Pasarela: sin globos en el vacío"); Fill(-14f, -9f, 14f, -2f, dirt);

                // ---- sacos: pinchando en el aire, bajan al suelo ----
                yield return Ready("Sacos", 12f); Hold(W.Sandbags); yield return new WaitForSeconds(0.3f); Vector2 sp = new(o.x, fy + 2.5f); arsenal.TestClickTarget = sp;
                for (int i = 0; i < 5; i++) { yield return new WaitForSeconds(0.12f); yield return Shot($"H3_sacos_{i}", new Vector2(o.x, fy + 0.7f), 1.8f); } yield return new WaitForSeconds(0.8f); yield return Shot("H3_sacos_puestos", new Vector2(o.x, fy + 0.7f), 1.8f);
                Check($"Sacos → a {NetworkTrenchArsenal.LastBuild.y - fy:F2} u del suelo · sólidos: {DestructibleTerrain.IsSolidAtWorld(new Vector2(o.x, fy + 0.3f))}", NetworkTrenchArsenal.LastBuild.y - fy < 0.6f && DestructibleTerrain.IsSolidAtWorld(new Vector2(o.x, fy + 0.3f)), "Sacos: se quedan flotando");

                // ---- pala: de lado, contra una pared con techo ----
                yield return Ready("Pala", 12f); Fill(-3.2f, -2f, 6f, 2.5f, dirt); yield return new WaitForSeconds(0.4f); Hold(W.Shovel); me.TestSetAim(0f); yield return new WaitForSeconds(0.4f); int c0 = Fx.ClodsThrown, b0 = TunnelProp.Built, m0 = NetworkTrenchArsenal.Mounds; yield return Fire();
                for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(0.1f); yield return Shot($"H3_pala_{i}", new Vector2(o.x - 2.5f, fy + 0.6f), 2.4f); } yield return new WaitForSeconds(1.4f); yield return Shot("H3_pala_tunel", new Vector2(o.x - 2.2f, fy + 0.6f), 3f);
                Check($"Pala → terrones {Fx.ClodsThrown - c0} · puntales {TunnelProp.Built - b0} · montones {NetworkTrenchArsenal.Mounds - m0}", Fx.ClodsThrown - c0 > 20 && TunnelProp.Built > b0 && NetworkTrenchArsenal.Mounds > m0, "Pala: sin terrones, puntales o montón");
                Vector2 mouth = me.transform.position; yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null && tm.CurrentRat != me, 15f, "turno de otra", fatal: false); yield return new WaitForSeconds(0.8f); Put(me, new Vector2(o.x - 9f, fy + 0.4f)); me = tm.CurrentRat; Put(me, mouth + Vector2.up * 0.1f); menu = me.GetComponentInChildren<WeaponsMenuUI>(); yield return new WaitForSeconds(0.6f);
                float px = me.transform.position.x; menu.SelectedIndexNet.Value = (int)W.None; me.TestInputX = 1f; yield return new WaitForSeconds(2.2f); me.TestInputX = 0f; Check($"Por el túnel se anda: {me.transform.position.x - px:F1} u", me.transform.position.x - px > 1.5f, "Pala: por el túnel no se cabe"); yield return Shot("H3_pala_dentro", me.Health.BodyCenter, 2f);
            }

            if (P(4))
            {
                // ---- puño de fuego ----
                yield return Ready("Puño", 0.9f); Hold(W.FirePunch); yield return new WaitForSeconds(0.4f); int h0 = Hp(foe); float y0 = me.transform.position.y, top = 0f, ftop = 0f; me.TestPressFire(); yield return null; me.TestReleaseFire();
                for (int i = 0; i < 7; i++) { for (float t = 0f; t < 0.06f; t += Time.deltaTime) { top = Mathf.Max(top, me.transform.position.y - y0); ftop = Mathf.Max(ftop, foe.transform.position.y - y0); yield return null; } yield return Shot($"H4_puno_{i}", new Vector2(o.x - 3.4f, fy + 1.6f), 2.4f); top = Mathf.Max(top, me.transform.position.y - y0); }
                for (float t = 0f; t < 0.7f; t += Time.deltaTime) { top = Mathf.Max(top, me.transform.position.y - y0); ftop = Mathf.Max(ftop, foe.transform.position.y - y0); yield return null; }
                Check($"Puño → quita {h0 - Hp(foe)} · subo {top:F1} u · la otra sube {ftop:F1} u", h0 - Hp(foe) >= 20 && top > 1f && ftop > 1.5f, "Puño: no da o no suben"); yield return new WaitForSeconds(2f);

                // ---- bate, dando y fallando ----
                yield return Ready("Bate", 0.5f); Hold(W.Bat); me.TestSetAim(12f); yield return new WaitForSeconds(0.4f); h0 = Hp(foe); RatAppearance.TestMoveLean = 0f; float x0 = foe.transform.position.x; me.TestPressFire(); yield return null; me.TestReleaseFire();
                for (int i = 0; i < 7; i++) { yield return new WaitForSeconds(0.045f); yield return Shot($"H4_bate_{i}", new Vector2(o.x - 3.6f, fy + 0.7f), 1.5f); }
                yield return new WaitForSeconds(1.2f); Check($"Bate → quita {h0 - Hp(foe)} · la manda a {foe.transform.position.x - x0:F1} u · el cuerpo gira {RatAppearance.TestMoveLean:F0}°", h0 - Hp(foe) > 30 && RatAppearance.TestMoveLean > 22f && foe.transform.position.x - x0 > 3f, "Bate: no da o el cuerpo no acompaña"); yield return new WaitForSeconds(1.5f);
                yield return Ready("Bate al aire", 6f); Hold(W.Bat); me.TestSetAim(5f); yield return new WaitForSeconds(0.4f); me.TestPressFire(); yield return null; me.TestReleaseFire(); for (int i = 0; i < 6; i++) { yield return new WaitForSeconds(0.08f); yield return Shot($"H4_fallo_{i}", new Vector2(o.x - 3.8f, fy + 0.7f), 1.5f); }
                yield return new WaitForSeconds(1f); float left = Mathf.Abs(Mathf.DeltaAngle(0f, me.GetComponent<RatAppearance>().BodyRenderer.transform.eulerAngles.z)); Check($"Tras el fallo acaba de pie: a {left:F0}°", left < 14f, "Bate: se queda torcida");

                // ---- bayoneta ----
                yield return Ready("Bayoneta", 0.85f); Hold(W.Bayonet); me.TestSetAim(0f); yield return new WaitForSeconds(0.4f); h0 = Hp(foe); me.TestPressFire(); yield return null; me.TestReleaseFire(); for (int i = 0; i < 5; i++) { yield return new WaitForSeconds(0.04f); yield return Shot($"H4_bayoneta_{i}", new Vector2(o.x - 3.6f, fy + 0.7f), 1.5f); }
                yield return new WaitForSeconds(0.5f); Check($"Bayoneta → quita {h0 - Hp(foe)}", h0 - Hp(foe) > 10, "Bayoneta: no da");
            }
            Finish(null);
        }
    }
}
