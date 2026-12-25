using System.Collections;
using System.Linq;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;
using Anim = Ratms.Networking.RatAppearance.EmoteAnim;
using Kind = Ratms.Networking.NetworkTurnManager.ItemKind;

namespace Ratms.Testing
{
    /// <summary>0.99.23 — papel "mapa": fuego, gas, barriles, cajas, cuerda, volteretas, gestos, restos, mar y temporal (por partes: -mapPart 0..4).</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunMap23()
        {
            Log("Papel: EL MAPA Y LAS RATAS (0.99.23)");
            MatchRules.OverrideMapEvents = false; MatchRules.OverrideDeathBlast = false; MatchRules.OverrideBarrels = 0; MatchRules.OverrideCollapse = false; MatchRules.OverrideMutilations = false; NetworkTurnManager.TestSnail = false; NetworkTurnManager.TestHangs = 0;
            NetworkTurnManager tm = null; yield return EnterCalmMatch(t => tm = t); if (finished) yield break;
            var land = DestructibleTerrain.First; Vector2 low = land.transform.position, o = low + land.WorldSize * 0.5f; var cam = CameraFollow.Instance;
            float fy = o.y - 2f; var air = new Color32(0, 0, 0, 0); var dirt = new Color32(116, 82, 50, 255);
            void Fill(float x0, float y0, float x1, float y1, Color32 c) => DestructibleTerrain.TestFillRectWorld(o + new Vector2(x0, y0), o + new Vector2(x1, y1), c);
            void Floor() { Fill(-11f, -2f, 11f, 7f, air); Fill(-11f, -5f, 11f, -2f, dirt); }
            void Put(NetworkPlayerMovement m, Vector2 at) { var b = m.GetComponent<Rigidbody2D>(); b.position = at; m.transform.position = at; b.linearVelocity = Vector2.zero; m.TestResetFallTracking(); }
            void Look(Vector2 at, float size) => cam?.FocusOnImpact(at, 9f, size);
            IEnumerator Shot(string n, Vector2 at, float size, float hold = 0f)   // foto de cerca sin esperar
            {
                var c = Camera.main; bool was = cam != null && cam.enabled; if (cam != null) cam.enabled = false; float s0 = c.orthographicSize; var p0 = c.transform.position;
                c.orthographicSize = size; c.transform.position = new Vector3(at.x, at.y, p0.z); yield return hold > 0f ? new WaitForSeconds(hold) : null; yield return Capture(n); c.orthographicSize = s0; c.transform.position = p0; if (cam != null) cam.enabled = was;
            }
            NetworkPlayerMovement me = null, foe = null, third = null; WeaponsMenuUI menu = null;
            IEnumerator Ready(string what, float dist, bool floor = true)
            {
                Log($"---- {what} ----"); if (floor) Floor();
                yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 20f, "turno libre", fatal: false);
                me = tm.CurrentRat; menu = me.GetComponentInChildren<WeaponsMenuUI>(); menu.SelectedIndexNet.Value = (int)W.None;
                foreach (var m in NetworkPlayerMovement.All) if (m != null && !m.Health.IsDead.Value) m.Health.CurrentHealth.Value = 100;
                var rest = NetworkPlayerMovement.All.Where(m => m != null && m != me && !m.Health.IsDead.Value).OrderBy(m => m.TeamIndex.Value == me.TeamIndex.Value).ToList(); foe = rest[0]; third = rest[^1];
                if (floor) { Put(me, new Vector2(o.x - 4f, fy + 0.4f)); Put(foe, new Vector2(o.x - 4f + dist, fy + 0.4f)); for (int i = 1; i < rest.Count; i++) Put(rest[i], new Vector2(o.x + 8f + i * 0.8f, fy + 0.4f)); }
                yield return new WaitForSeconds(0.9f); me.TestFace(true);
            }
            int part = -1; var argv = System.Environment.GetCommandLineArgs(); for (int i = 0; i < argv.Length - 1; i++) if (argv[i] == "-mapPart") int.TryParse(argv[i + 1], out part);
            bool P(int n) => part < 0 || part == n;

            if (P(0))
            {
                // ---- el fuego corre por la hierba ----
                yield return Ready("Fuego", 3f, floor: false);
                Vector2 spot = Vector2.zero; float best = -1f;
                for (float x = low.x + 4f; x < low.x + land.WorldSize.x - 4f; x += 0.7f)
                {
                    float y = low.y + land.WorldSize.y - 0.5f; while (y > low.y + 1f && !DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y))) y -= 0.1f;
                    int n = 0; for (int k = -5; k <= 5; k++) if (LivingGround.GrassAt(new Vector2(x + k * 0.45f, y), 0.35f)) n++;
                    if (n > best) { best = n; spot = new Vector2(x, y); }
                }
                foreach (var m in NetworkPlayerMovement.All) if (m != null && Mathf.Abs(m.transform.position.x - spot.x) < 5f) Put(m, new Vector2(spot.x > o.x ? low.x + 6f : low.x + land.WorldSize.x - 6f, o.y + 6f));
                Look(spot, 4f); yield return new WaitForSeconds(0.8f); yield return Shot("M0_fuego_antes", spot + Vector2.up, 3f);
                int f0 = FireSystem.FrontSteps; FireSystem.Tallest = 0f; FireSystem.ServerIgnite(spot + Vector2.up * 0.4f, Vector2.zero, 0.8f, 5);
                yield return new WaitForSeconds(1.0f); yield return Shot("M0_fuego_a", spot + Vector2.up, 3f); yield return new WaitForSeconds(1.0f); yield return Shot("M0_fuego_b", spot + Vector2.up, 3f);
                int steps = FireSystem.FrontSteps - f0; float tall = FireSystem.Tallest; yield return WaitFor(() => FireSystem.ActiveCount == 0, 15f, "que se apague", fatal: false); yield return Shot("M0_fuego_despues", spot + Vector2.up, 3f);
                Check($"Fuego → {steps} pasos por la hierba ({best} matas cerca) · llama más alta {tall:F2} · se apaga: {FireSystem.ActiveCount == 0}", steps >= 3 && tall > 0.3f && FireSystem.ActiveCount == 0, "Fuego: no corre por la hierba o no se apaga");

                // ---- la niebla pesa ----
                yield return Ready("Gas", 6.5f); Fill(1f, -4.2f, 4f, -2f, air); yield return new WaitForSeconds(0.5f); int c0 = GasSystem.Coughs; float hp = foe.Health.CurrentHealth.Value;
                GasSystem.ServerRelease(new Vector2(o.x + 0.6f, fy + 0.8f), 14); Look(new Vector2(o.x + 1.5f, fy), 5f);
                for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(0.9f); yield return Shot($"M0_gas_{i}", new Vector2(o.x + 1.6f, fy + 0.2f), 3.4f); }
                Check($"Gas → altura media {GasSystem.MeanY - fy:F2} u sobre el suelo · toses {GasSystem.Coughs - c0} · vida {hp:F0}→{foe.Health.CurrentHealth.Value:F0}", GasSystem.MeanY < fy - 0.2f && GasSystem.Coughs > c0, "Gas: no baja al agujero o nadie tose");
            }

            if (P(1))
            {
                // ---- barriles ----
                yield return Ready("Barriles", 7f); int id = tm.SpawnItemServer(Kind.Barrel, 0, new Vector2(o.x - 2.6f, fy + 0.1f)); yield return new WaitForSeconds(0.8f);
                yield return Shot("M1_barril", new Vector2(o.x - 3.2f, fy + 0.8f), 1.8f); float x0 = tm.TestBarrel(id)?.x ?? 0f; int r0 = NetworkTurnManager.BarrelRolls;
                me.TestInputX = 1f; yield return new WaitForSeconds(1.4f); yield return Shot("M1_rodando", me.Health.BodyCenter, 1.8f); me.TestInputX = 0f; yield return new WaitForSeconds(1.2f);
                float x1 = tm.TestBarrel(id)?.x ?? -99f; Check($"Barril empujado → {x1 - x0:F1} u · rodadas {NetworkTurnManager.BarrelRolls - r0}", x1 - x0 > 0.7f, "Barril: no rueda al empujarlo");
                int h0 = NetworkTurnManager.BarrelHits; int hp = (int)foe.Health.CurrentHealth.Value; Put(foe, new Vector2(x1 + 2.2f, fy + 0.4f)); yield return new WaitForSeconds(0.4f); tm.TestRoll(id, 6f); yield return new WaitForSeconds(0.9f); yield return Shot("M1_atropella", foe.Health.BodyCenter, 2.2f); yield return new WaitForSeconds(0.8f);
                Check($"Barril contra una rata → golpes {NetworkTurnManager.BarrelHits - h0} · vida {hp}→{foe.Health.CurrentHealth.Value}", NetworkTurnManager.BarrelHits > h0 && foe.Health.CurrentHealth.Value < hp && foe.Health.CurrentHealth.Value > hp - 25, "Barril: no atropella (o se pasa de daño)");
                Vector2 bp = tm.TestBarrel(id) ?? Vector2.zero; Put(foe, new Vector2(o.x + 7f, fy + 0.4f)); Put(me, new Vector2(o.x - 8f, fy + 0.4f)); int b0 = NetworkTurnManager.BarrelFires;
                tm.TestIgniteBarrel(id); yield return new WaitForSeconds(0.6f); bool burning = tm.TestBarrelBurning(id); yield return Shot("M1_ardiendo", bp + Vector2.up * 0.6f, 1.8f); yield return WaitFor(() => tm.TestBarrel(id) == null, 4f, "que reviente", fatal: false); yield return new WaitForSeconds(0.12f); yield return Shot("M1_revienta", bp + Vector2.up, 3.2f);
                Check($"Barril ardiendo → avisa: {burning} · revienta: {tm.TestBarrel(id) == null}", burning && tm.TestBarrel(id) == null && NetworkTurnManager.BarrelFires > b0, "Barril: no avisa o no revienta");

                // ---- cajas ----
                yield return Ready("Cajas", 8f); int l0 = NetworkTurnManager.CrateLandings, k0 = NetworkTurnManager.CrateOpenings; tm.SpawnItemServer(Kind.WeaponCrate, (byte)W.Shotgun, new Vector2(o.x - 1.6f, fy + 4.5f));
                yield return new WaitForSeconds(0.8f); yield return Shot("M1_caja_baja", new Vector2(o.x - 2f, fy + 2f), 3f); yield return WaitFor(() => NetworkTurnManager.CrateLandings > l0, 8f, "que aterrice la caja", fatal: false); yield return new WaitForSeconds(0.08f); yield return Shot("M1_caja_cae", new Vector2(o.x - 2f, fy + 0.9f), 2f);
                yield return new WaitForSeconds(0.8f); me.TestInputX = 1f; yield return WaitFor(() => NetworkTurnManager.CrateOpenings > k0, 6f, "que la abra", fatal: false); me.TestInputX = 0f;
                for (int i = 0; i < 4; i++) { yield return new WaitForSeconds(0.17f); yield return Shot($"M1_caja_abre{i}", new Vector2(o.x - 1.9f, fy + 1f), 2f); }
                Check($"Caja → aterriza {NetworkTurnManager.CrateLandings - l0} · se abre {NetworkTurnManager.CrateOpenings - k0}", NetworkTurnManager.CrateLandings > l0 && NetworkTurnManager.CrateOpenings > k0, "Caja: no aterriza o no se abre");
            }

            if (P(2))
            {
                // ---- cuerda ----
                yield return Ready("Cuerda", 9f); Fill(-6f, 2.6f, 6f, 3.6f, dirt); yield return new WaitForSeconds(0.4f); var rope = me.GetComponent<NetworkNinjaRope>(); var lk = me.GetComponent<RatAppearance>();
                menu.SelectedIndexNet.Value = (int)W.Rope; me.TestFace(true); me.TestSetAim(58f); yield return new WaitForSeconds(0.3f); me.TestPressFire(); yield return new WaitForSeconds(0.06f); me.TestReleaseFire(); yield return Shot("M2_cuerda_sale", new Vector2(o.x - 3f, fy + 2.3f), 3f);
                yield return new WaitForSeconds(0.25f); float lean = 0f; bool hung = rope.Hanging, hook = rope.HookShown; me.TestRopeClimb = 1f;
                for (int i = 0; i < 4; i++) { me.TestInputX = i % 2 == 0 ? 1f : -1f; for (float t = 0f; t < 0.7f; t += Time.deltaTime) { lean = Mathf.Max(lean, Mathf.Abs(lk.HangAngle)); yield return null; } if (i == 0) me.TestRopeClimb = 0f; yield return Shot($"M2_cuerda_{i}", me.Health.BodyCenter + Vector2.up * 0.9f, 2.3f); }
                me.TestInputX = 0f; me.TestRopeClimb = null; Check($"Cuerda → colgada: {hung} · garfio: {hook} · comba {rope.MaxSag:F2} u · inclinación {lean:F0}°", hung && hook && rope.MaxSag > 0.03f && lean > 8f, "Cuerda: no se comba, no cuelga o falta el garfio");
                me.TestPressJump(); yield return new WaitForSeconds(0.5f); menu.SelectedIndexNet.Value = (int)W.None;

                // ---- por los aires ----
                yield return Ready("Volteretas", 4f); int t0 = RatAppearance.Tumbles, s0 = RatAppearance.Skids; var fl = foe.GetComponent<RatAppearance>(); float land0 = foe.transform.position.x; bool spun = false;
                foe.Health.ApplyKnockbackClientRpc(new Vector2(5.5f, 7.5f)); for (int i = 0; i < 7; i++) { for (float t = 0f; t < 0.2f; t += Time.deltaTime) { spun |= fl.Tumbling && Mathf.Abs(fl.RollAngle) > 60f; yield return null; } yield return Shot($"M2_vuelo_{i}", foe.Health.BodyCenter + Vector2.up * 0.2f, 1.7f); }
                yield return new WaitForSeconds(4f); float left = Mathf.Abs(Mathf.DeltaAngle(0f, fl.BodyRenderer.transform.eulerAngles.z)); yield return Shot("M2_vuelo_fin", foe.Health.BodyCenter, 1.7f);
                Check($"Volteretas → vuelos {RatAppearance.Tumbles - t0} · derrapes {RatAppearance.Skids - s0} · gira: {spun} · acaba a {left:F0}° · recorre {foe.transform.position.x - land0:F1} u", RatAppearance.Tumbles > t0 && RatAppearance.Skids > s0 && spun && left < 30f, "Volteretas: no gira, no derrapa o se queda torcida");
            }

            if (P(3))
            {
                // ---- gestos ----
                yield return Ready("Gestos", 6f); var g = me.GetComponent<RatAppearance>(); Vector2 h = g.BodyRenderer.transform.position; float most = 0f;
                foreach (var (a, n, gap) in new[] { (Anim.Dance, 8, 0.6f), (Anim.Cry, 3, 0.4f), (Anim.Fart, 4, 0.36f), (Anim.Laugh, 3, 0.45f), (Anim.Angry, 3, 0.33f), (Anim.Cheer, 4, 0.3f) })
                {
                    g.PlayEmote(a); float move = 0f; for (int i = 0; i < n; i++) { for (float t = 0f; t < gap; t += Time.deltaTime) { move = Mathf.Max(move, ((Vector2)g.BodyRenderer.transform.position - h).magnitude + Mathf.Abs(Mathf.DeltaAngle(0f, g.BodyRenderer.transform.eulerAngles.z)) / 60f); yield return null; } yield return Shot($"M3_{a}_{i}", h + Vector2.up * 0.7f, 1.25f); }
                    if (a != Anim.Cry) Check($"Gesto {a} → se mueve {move:F2}", move > 0.12f, $"Gesto {a}: casi no se mueve"); most = Mathf.Max(most, move); yield return new WaitForSeconds(1.2f);
                }
                yield return new WaitForSeconds(1.5f); float off = ((Vector2)g.BodyRenderer.transform.position - h).magnitude; Check($"Tras los gestos, en su sitio: a {off:F2} u", off < 0.12f, "Gestos: el dibujo se queda descolocado");

                // ---- restos ----
                yield return Ready("Restos", 4f); BodyParts.TestClear(); Vector2 gore = foe.Health.BodyCenter; foe.Health.ApplyDamageServer(9999, gore + Vector2.left, DamageType.Explosion); yield return new WaitForSeconds(1f);
                yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRat != null, 30f, "turno tras la muerte", fatal: false); yield return new WaitForSeconds(4f); yield return WaitFor(() => BodyParts.FlyCount > 0, 9f, "moscas", fatal: false); yield return new WaitForSeconds(1.2f);
                yield return Shot("M3_moscas", gore + Vector2.up * 0.1f, 1.7f); int flies = BodyParts.FlyCount, n0 = BodyParts.Nudges, sc = BodyParts.Scares; me = tm.CurrentRat; if (me != null) { Put(me, new Vector2(gore.x - 2.2f, fy + 0.4f)); yield return new WaitForSeconds(0.4f); me.TestInputX = 1f; yield return new WaitForSeconds(0.9f); yield return Shot("M3_aparta", me.Health.BodyCenter, 1.7f); yield return new WaitForSeconds(0.6f); me.TestInputX = 0f; }
                Check($"Restos → trozos {BodyParts.ActiveCount} · moscas {flies} · apartados {BodyParts.Nudges - n0} · espantadas {BodyParts.Scares - sc}", flies > 0 && BodyParts.Nudges > n0, "Restos: sin moscas o no se apartan");
            }

            if (P(4))
            {
                // ---- mar y temporal ----
                yield return Ready("Mar", 5f, floor: false); var sea = WaterDeathZone.Current; float edge = low.x - 2.5f; float sy = sea.SurfaceY;
                yield return Shot("M4_mar_calma", new Vector2(low.x + 2f, sy + 1.6f), 4f); float lo = 9f, hi = -9f; for (float t = 0f; t < 3f; t += Time.deltaTime) { float w = sea.WaveAt(edge) - sy; lo = Mathf.Min(lo, w); hi = Mathf.Max(hi, w); yield return null; }
                tm.SpawnItemServer(Kind.Barrel, 0, new Vector2(edge, sy + 2f)); yield return new WaitForSeconds(2.2f); int fl = SeaFloaters.Count; yield return Shot("M4_flota", new Vector2(edge, sy + 0.5f), 2.4f);
                Put(foe, new Vector2(low.x - 1.2f, sy + 1.5f)); yield return new WaitForSeconds(3.5f); yield return Shot("M4_ahogada", new Vector2(low.x - 1.2f, sy + 0.5f), 2.4f);
                Color day = Storm.Light; Storm.TestLevel = 1f; yield return new WaitForSeconds(3f); float lo2 = 9f, hi2 = -9f; for (float t = 0f; t < 3f; t += Time.deltaTime) { float w = sea.WaveAt(edge) - sy; lo2 = Mathf.Min(lo2, w); hi2 = Mathf.Max(hi2, w); yield return null; }
                yield return Shot("M4_temporal", new Vector2(low.x + 2f, sy + 1.6f), 4f, 0.7f); yield return Shot("M4_temporal_lejos", new Vector2(o.x, o.y), 9f, 0.9f);
                Check($"Mar → olas {hi - lo:F2} u · temporal {hi2 - lo2:F2} u · rompen {WaterDeathZone.Breakers} · flotan {fl} · luz {day.r:F2}→{Storm.Light.r:F2} · ahogada: {foe == null || foe.Health.IsDead.Value}", hi - lo > 0.03f && hi2 - lo2 > (hi - lo) * 1.4f && WaterDeathZone.Breakers > 0 && fl > 0 && Storm.Light.r < day.r - 0.2f, "Mar: sin olas, sin rompientes, nada flota o el temporal no se nota");
                Storm.TestLevel = -1f; yield return new WaitForSeconds(3f);
            }
            Finish(problems.Count == 0 ? null : $"{problems.Count} comprobaciones fallan");
        }
    }
}
