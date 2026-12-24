using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.Testing
{
    /// <summary>
    ///  1.0 — papel "marcas": lo que se le queda clavado a la rata, las partes
    ///  de otra que se cose al pisarlas y las once muertes de arma (una tira de
    ///  fotos por muerte). <c>-autoTestPart laminas|coser|muertes</c> hace solo un trozo.
    /// </summary>
    public partial class AutoPlayTest
    {
        /// <summary>Foto cuadrada alrededor de un punto con una cámara aparte (no mueve la del juego).</summary>
        private Texture2D Snap(Vector2 at, float half, int px = 300)
        {
            var main = Camera.main;
            var go = new GameObject("CamaraPrueba"); var cam = go.AddComponent<Camera>();
            cam.CopyFrom(main); cam.orthographicSize = half; go.transform.position = new Vector3(at.x, at.y, main.transform.position.z);
            var rt = RenderTexture.GetTemporary(px, px, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(px, px, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, px, px), 0, 0); t.Apply();
            RenderTexture.active = old; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Destroy(go);
            return t;
        }

        private void SaveStrip(List<Texture2D> shots, string name)
        {
            if (shots.Count == 0) return;
            int s = shots[0].width; var o = new Texture2D(s * shots.Count, s, TextureFormat.RGBA32, false);
            for (int i = 0; i < shots.Count; i++) { o.SetPixels32(i * s, 0, s, s, shots[i].GetPixels32()); Destroy(shots[i]); }
            o.Apply(); File.WriteAllBytes(Path.Combine(outDir, name + ".png"), o.EncodeToPNG()); Destroy(o); shots.Clear();
        }

        /// <summary>Lámina de dibujos sueltos, ampliados.</summary>
        private void SaveSheet(List<Sprite> art, int cols, int cell, int zoom, string name)
        {
            int rows = (art.Count + cols - 1) / cols, W = cols * cell * zoom, H = rows * cell * zoom; var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(118, 128, 116, 255);
            for (int k = 0; k < art.Count; k++)
            {
                var s = art[k]; if (s == null) continue;
                var src = s.texture.GetPixels32(); int w = s.texture.width, h = s.texture.height, cx = k % cols * cell + cell / 2, cy = (rows - 1 - k / cols) * cell + cell / 6;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    var c = src[y * w + x]; if (c.a < 100) continue;
                    int X = cx + x - Mathf.RoundToInt(s.pivot.x), Y = cy + y - Mathf.RoundToInt(s.pivot.y);
                    if (X < 0 || Y < 0 || X >= cols * cell || Y >= rows * cell) continue;
                    for (int b = 0; b < zoom; b++) for (int a = 0; a < zoom; a++) px[(Y * zoom + b) * W + X * zoom + a] = c;
                }
            }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false); t.SetPixels32(px); t.Apply();
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), t.EncodeToPNG()); Destroy(t);
        }

        private IEnumerator RunMarks(NetworkPlayerMovement rat, NetworkTurnManager tm, Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana)
        {
            Log("Papel: MARCAS (1.0)");
            string part = GetArg("-autoTestPart");
            var me = rat.GetComponent<NetworkHealth>();
            var team = RatAppearance.ColorForTeam(0);
            MatchRules.OverrideMutilations = true;
            if (part == null || part == "laminas")
            {
                var look = RatLook.Random(new System.Random(5)); look.fur = RatLook.FurType.Parda; look.oneArm = false; look.pegLeg = false; look.furHue = 0; look.hat = RatLook.HatType.Ninguno; look.acc = RatLook.AccessoryType.Ninguno; look.tail = RatLook.TailType.Normal; look.eye = RatLook.EyeType.Normal; look.body = (RatLook.BodyType)0;
                ulong code = look.Pack(); var art = new List<Sprite>();
                for (int k = 1; k <= 15; k++) art.Add(RatAppearance.PreviewInjured(code, team, new RatMarks(0, 0, (ulong)(k << 4 | (k * 5 + 1) % 16))));
                ulong many = 0; int[] kinds = { 1, 2, 7, 5, 8, 13, 1, 12 }, spots = { 1, 8, 5, 0, 6, 9, 10, 2 };
                for (int i = 0; i < 8; i++) many = many << 8 | (uint)(kinds[i] << 4 | spots[i]);
                art.Add(RatAppearance.PreviewInjured(code, team, new RatMarks(0, 0, many)));
                SaveSheet(art, 8, 84, 3, "M1_clavadas"); art.Clear();
                byte[] donors = { 3, 5, 9, 12, 64 + 20 };
                for (int slot = 0; slot < 6; slot++) art.Add(RatAppearance.PreviewInjured(code, team, new RatMarks(0, (ulong)donors[slot % 5] << slot * 8, 0)));
                ulong all = 0; for (int slot = 0; slot < 6; slot++) all |= (ulong)donors[slot % 5] << slot * 8;
                for (int f = -1; f < 4; f++) art.Add(RatAppearance.PreviewInjured(code, team, new RatMarks(0, all, 0), f));
                art.Add(RatAppearance.PreviewInjured(code, team, new RatMarks(128, 0, 0)));
                art.Add(RatAppearance.PreviewInjured(code, team, new RatMarks(1, all & ~255UL, many)));
                for (int k = 0; k < 4; k++) art.Add(RatAppearance.LimbSprite(k, donors[k]));
                SaveSheet(art, 8, 84, 3, "M2_cosidas");
                foreach (var pr in RatPresets.All) { }
                art.Clear();
                foreach (var pr in RatPresets.All) { var (pl, ps) = RatPresets.Make(pr, look); art.Add(RatAppearance.PreviewInjured(pl.Pack(), team, new RatMarks(0, all, many), -1, ps)); }
                SaveSheet(art, 6, 120, 3, "M3_raras");
                Check("Láminas de marcas guardadas", true, "");
            }
            if (part == null || part == "coser") yield return SewPart(rat, me, tm, prepare, diana);
            if (part == null || part == "muertes") yield return DeathsPart(rat, prepare, diana);
            MatchRules.OverrideMutilations = null;
        }

        /// <summary>Online: el anfitrión le arranca y le clava cosas a cada rata que juega; los dos PC apuntan lo que ven para compararlo.</summary>
        private IEnumerator WatchMarks()
        {
            int seen = -1, done = 0; MatchRules.OverrideMutilations = true;
            while (true)
            {
                yield return new WaitForSeconds(0.1f);
                var tm = NetworkTurnManager.Instance;
                if (tm == null || !tm.IsSpawned || tm.LimbTurn == seen || tm.LimbTurn == 0) continue;
                seen = tm.LimbTurn;
                if (tm.IsServer && done < 4 && tm.CurrentRat != null)
                {
                    var h = tm.CurrentRat.GetComponent<NetworkHealth>();
                    h.StickServer((StuckKind)(1 + done), h.BodyCenter + Vector2.left);
                    h.InjureServer(done == 2 ? NetworkHealth.ZoneHead : done == 1 ? NetworkHealth.ZoneArms : NetworkHealth.ZoneTail); done++;
                }
                yield return new WaitForSeconds(3f);
                tm = NetworkTurnManager.Instance; if (tm == null || tm.LimbTurn != seen) continue;
                var all = new List<string>();
                foreach (var h in FindObjectsByType<NetworkHealth>(FindObjectsSortMode.None)) if (h.IsSpawned && !h.IsDead.Value) all.Add($"{h.NetworkObjectId}={h.Injuries.Value}/{h.SewnNet.Value:X}/{h.StuckNet.Value:X}");
                all.Sort();
                Log($"MARCAS turno {seen}: {string.Join(" ", all)} | sueltas {tm.LimbDigest()}");
            }
        }

        private IEnumerator StandOn(NetworkPlayerMovement rat, NetworkHealth h, Vector2 at)
        {
            var rb = rat.GetComponent<Rigidbody2D>();
            Vector2 d = at + Vector2.up * 0.12f - new Vector2(h.BodyCenter.x, h.FeetY);
            rb.linearVelocity = Vector2.zero; rat.transform.position += (Vector3)d; rb.position = rat.transform.position;
            yield return new WaitForSeconds(0.7f);
        }

        private IEnumerator SewPart(NetworkPlayerMovement rat, NetworkHealth me, NetworkTurnManager tm, Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana)
        {
            // 1) Pierdo una pata: ni pisándola me la coso en el mismo turno; en el siguiente, sí
            yield return prepare("coser lo propio", 0f);
            me.SewnNet.Value = 0; me.StuckNet.Value = 0;
            int before = tm.LimbCount;
            me.InjureServer(NetworkHealth.ZoneLegs);
            yield return new WaitForSeconds(3f);
            var leg = tm.TestLimbAt(0);
            Check($"Pierde una pata → sueltas {tm.LimbCount - before} · quietas {tm.RestingLimbs}", tm.LimbCount == before + 1 && leg.HasValue, "Coser: la pata no se queda en el mapa");
            if (leg.HasValue)
            {
                yield return StandOn(rat, me, leg.Value);
                Check($"La pisa en el mismo turno → le faltan {me.LegsLost}", me.LegsLost == 1, "Coser: se la cose en el mismo turno en que la pierde");
                ulong turn = tm.CurrentRatId.Value;
                tm.EndTurnServerRpc();
                float t0 = Time.time; while (me.LegsLost > 0 && Time.time - t0 < 12f) yield return null;
                Check($"Turno siguiente → le faltan {me.LegsLost} · cosida {me.Marks.Sewn(0)} · {Time.time - t0:0.0} s", me.LegsLost == 0 && me.Marks.Sewn(0) != 0, "Coser: no se la cose en el turno siguiente");
            }
            // 2) Las partes de otra: pata, brazo, ojo y cola, sin gastar turno
            yield return prepare("coser lo ajeno", 2.6f);
            var d = diana();
            var donor = RatLook.Random(new System.Random(8)); donor.fur = RatLook.FurType.Albina; donor.furHue = 0; donor.tail = RatLook.TailType.Normal; donor.oneArm = donor.pegLeg = false; donor.art = 0;
            d.GetComponent<RatAppearance>().SetLook(donor.Pack(), RatStyle.None);
            byte want = RatAppearance.DonorCode(donor); var mine0 = donor; mine0.fur = RatLook.FurType.Negra;
            rat.GetComponent<RatAppearance>().SetLook(mine0.Pack(), RatStyle.None);
            foreach (var z in new[] { NetworkHealth.ZoneLegs, NetworkHealth.ZoneArms, NetworkHealth.ZoneHead, NetworkHealth.ZoneTail }) me.InjureServer(z);
            yield return new WaitForSeconds(0.4f);
            Log($"Lesiones: {me.InjuryText} · salto ×{me.JumpFactor:0.00}");
            before = tm.LimbCount;
            NetworkHealth.TestForceDeathStyle = NetworkHealth.DeathNormal; tm.DeathBlastNet.Value = false;
            d.ApplyDamageServer(999, d.BodyCenter, DamageType.Generic);
            NetworkHealth.TestForceDeathStyle = 255;
            yield return new WaitForSeconds(3.2f);
            int fell = 0; for (int kind = 0; kind < 4; kind++) if (!me.Misses(kind)) fell++;   // le han caído encima y ya se las ha cosido
            Check($"La diana revienta → partes sueltas {tm.LimbCount - before} y {fell} cosidas al caerle encima", tm.LimbCount - before + fell >= 4, "Coser: el cadáver no deja partes");
            var shots = new List<Texture2D> { Snap(me.BodyCenter, 1.1f, 420), Snap(d.BodyCenter, 2.2f, 420) };
            ulong cur = tm.CurrentRatId.Value; float left = tm.TurnTimeRemaining.Value; int sewn = fell;
            for (int kind = 0; kind < 4; kind++)
            {
                var at = tm.TestLimbAt(kind, me.NetworkObjectId);
                if (!at.HasValue || !me.Misses(kind)) continue;
                yield return StandOn(rat, me, at.Value);
                if (!me.Misses(kind)) sewn++;
                shots.Add(Snap(me.BodyCenter, 1.1f, 420));
            }
            SaveStrip(shots, "S1_coser");
            sewn = 0; for (int kind = 0; kind < 4; kind++) if (!me.Misses(kind)) sewn++;
            bool mine = tm.CurrentRatId.Value == cur && !tm.InTransition.Value;
            Check($"Cosidas {sewn}/4 · colores {me.Marks.Sewn(0)} {me.Marks.Sewn(2)} {me.Marks.Sewn(4)} {me.Marks.Sewn(5)} (la diana es {want}) · lesiones {me.Injuries.Value} · sigue su turno: {mine}", sewn == 4 && mine, "Coser: falla con las partes de otra");
            yield return Capture("S2_cosida");
            // 3) Vuelve a perder la pata cosida: sale con el color de la otra
            if (me.Marks.Sewn(0) != 0)
            {
                me.InjureServer(NetworkHealth.ZoneLegs); yield return new WaitForSeconds(0.2f);
                Check($"Pierde la pata cosida → hueco {me.Marks.Sewn(0)} · «{tm.LimbDigest()}»", me.Marks.Sewn(0) == 0 && tm.LimbDigest().Contains($":0:{want}@"), "Coser: la pata cosida no cae con su color");
            }
            // 4) Clavarse cosas de verdad
            me.StuckNet.Value = 0; me.CurrentHealth.Value = me.MaxHealth;
            foreach (var (c, ty, dmg) in new[] { (DamageCause.Flecha, DamageType.Bullet, 5), (DamageCause.Bayoneta, DamageType.Melee, 5), (DamageCause.Mordisco, DamageType.Melee, 4), (DamageCause.Queso, DamageType.Explosion, 4), (DamageCause.Ninguna, DamageType.Explosion, 18), (DamageCause.Fuegos, DamageType.Explosion, 4) })
                me.ApplyDamageServer(dmg, me.BodyCenter, ty, me.BodyCenter + Vector2.right, c);
            Check($"Seis golpes → lleva clavadas {me.StuckCount}", me.StuckCount == 6, "Clavadas: faltan cosas");
            for (int i = 0; i < 5; i++) me.ApplyDamageServer(1, me.BodyCenter, DamageType.Bullet, me.BodyCenter + Vector2.left, DamageCause.Flecha);
            yield return new WaitForSeconds(1.2f);
            Check($"Y cinco flechas más → {me.StuckCount} (tope 8)", me.StuckCount == 8, "Clavadas: el tope no va");
            SaveStrip(new List<Texture2D> { Snap(me.BodyCenter, 1f, 420) }, "S3_alfiletero");
            tm.DeathBlastNet.Value = true;
        }

        private IEnumerator DeathsPart(NetworkPlayerMovement rat, Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana)
        {
            (byte style, DamageCause cause, DamageType type, string name)[] list =
            {
                (6, DamageCause.Napalm, DamageType.Explosion, "cenizas"), (7, DamageCause.Granizo, DamageType.Generic, "hielo"), (8, DamageCause.Radiacion, DamageType.Poison, "derretida"),
                (9, DamageCause.Aplastada, DamageType.Explosion, "tortita"), (10, DamageCause.Bala, DamageType.Bullet, "colador"), (11, DamageCause.Flecha, DamageType.Bullet, "pincho"),
                (12, DamageCause.Bate, DamageType.Melee, "homerun"), (13, DamageCause.Avispas, DamageType.Generic, "globo"), (14, DamageCause.Bumeran, DamageType.Melee, "lonchas"),
                (15, DamageCause.QuesoSanto, DamageType.Explosion, "queso"), (16, DamageCause.Fuegos, DamageType.Explosion, "cohete"),
            };
            string only = GetArg("-autoTestDeath");
            foreach (var (style, cause, type, name) in list)
            {
                if (only != null && Array.IndexOf(only.Split(','), style.ToString()) < 0) continue;
                yield return prepare(name, 2.6f);
                var d = diana(); if (d == null) { Check($"{name}: diana", false, $"Muerte {name}: no hay diana"); continue; }
                Vector2 b = d.BodyCenter;
                CameraFollow.Instance?.FocusOnImpact(b, 6f);
                yield return new WaitForSeconds(0.5f);
                b = d.BodyCenter; int before = BodyParts.ActiveCount;
                d.ApplyDamageServer(d.CurrentHealth.Value, b, type, b + Vector2.left, cause);
                bool ok = d.DeathStyle == style;
                float half = style == 16 || style == 12 ? 2.6f : 1.25f; Vector2 c = b + Vector2.up * (half - 0.85f);
                var shots = new List<Texture2D>(); float t = 0f, worst = 0f;
                foreach (float at in style == 16 ? new[] { 0.1f, 0.45f, 0.8f, 1.02f, 1.2f, 2.8f } : new[] { 0.08f, 0.35f, 0.62f, 0.95f, 1.2f, 2.8f })
                {
                    while (t < at) { yield return null; t += Time.deltaTime; if (t > 0.1f) worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
                    shots.Add(Snap(c, half));
                }
                SaveStrip(shots, $"D{style:00}_{name}");
                Check($"Muerte {name} → estilo {d.DeathStyle} · trozos {BodyParts.ActiveCount - before} · «{d.Epitaph()}»", ok, $"Muerte {name}: sale el estilo {d.DeathStyle}");
            }
        }
    }
}
