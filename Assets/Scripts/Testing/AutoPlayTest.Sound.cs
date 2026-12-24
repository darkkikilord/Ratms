using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ratms.Networking;
using Ratms.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>
    ///  1.0 — papel "sonido": gritos grabados, voces por cuerpo, caras, oídos, silbidos y música nerviosa.
    ///  ⚠ No enciende NUNCA el micro de verdad: los gritos de la prueba se fabrican aquí.
    /// </summary>
    public partial class AutoPlayTest
    {
        /// <summary>Un «grito» inventado, siempre igual para el mismo número (con silencio a los lados).</summary>
        private static float[] FakeScream(int seed, int rate = 44100, float seconds = 1.6f)
        {
            var d = new float[(int)(rate * seconds)]; double ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)rate, k = Mathf.InverseLerp(0.4f, 0.45f, t) * Mathf.InverseLerp(1.2f, 1.1f, t);
                ph += (420f + seed * 90f + 60f * Mathf.Sin(t * 40f)) / rate;
                d[i] = (float)(System.Math.Sin(ph * 6.28318) * 0.3 + System.Math.Sin(ph * 12.56636) * 0.1) * k;
            }
            return d;
        }
        private static byte[] FakeBlob(int seed) => OwnScreams.Encode(OwnScreams.Clean(FakeScream(seed), 44100), 2);

        private static void SaveWav(string path, float[] d, int rate)
        {
            using var w = new BinaryWriter(File.Create(path));
            w.Write("RIFF".ToCharArray()); w.Write(36 + d.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(d.Length * 2);
            foreach (var v in d) w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32767f));
        }

        private IEnumerator RunSound()
        {
            Log("Papel: SONIDO Y CARAS (1.0)");
            OwnScreams.TestNoDisk = true;
            // --- 1) comprimir y limpiar ---
            var raw = FakeScream(0); var clean = OwnScreams.Clean(raw, 44100);
            float len = clean.Length / (float)OwnScreams.Rate;
            var blob = OwnScreams.Encode(clean, 2); var back = OwnScreams.Decode(blob);
            double err = 0, sig = 0; for (int i = 0; i < clean.Length; i++) { err += (clean[i] - back[i]) * (clean[i] - back[i]); sig += clean[i] * clean[i]; }
            double db = 10 * System.Math.Log10(sig / System.Math.Max(1e-9, err));
            Check($"Grito de 1,6 s con silencios → {len:0.00} s, {blob.Length} bytes, calidad {db:0} dB", len > 0.7f && len < 1f && blob.Length < 9000 && db > 14, "Gritos: se estropean al comprimir");
            Check("Un silencio no cuenta como grito", OwnScreams.Clean(new float[44100], 44100) == null, "Gritos: acepta silencio");
            Check($"Micros en este PC: {Microphone.devices.Length} (no se enciende) · encendido: {ScreamStudio.MicOn}", !ScreamStudio.MicOn, "Micro encendido sin pedirlo");

            // --- 2) voces por cuerpo ---
            var said = new List<string>(); float[] first = null; int same = 0;
            for (int k = 0; k < RatPresets.All.Length; k++)
            {
                var (look, st) = TeamProfile.TestRat(k);
                if (k == 0) { first = RatVoice.RenderText(look, "¡Que me caigo por la trinchera!"); SaveWav(Path.Combine(outDir, "voz_normal.wav"), first, 22050); }
                ulong code = RatVoice.CodeOf(look, st);
                var plain = RatVoice.ProfileOf(look); var own = RatVoice.ProfileOf(code);
                if (plain.Equals(own)) same++;
                var d = RatVoice.RenderText(code, "¡Que me caigo por la trinchera!");
                if (d.Any(float.IsNaN)) Problem($"Voz {RatPresets.All[k].name}: números rotos");
                SaveWav(Path.Combine(outDir, $"voz_{k}.wav"), d, 22050);
                said.Add($"{RatPresets.All[k].name} {own.f0:0} Hz");
            }
            Check($"Voces por cuerpo: {string.Join(", ", said)} · iguales a la normal: {same}", same == 0, "Hay cuerpos raros con la voz de siempre");
            foreach (RatVoice.Kind kind in new[] { RatVoice.Kind.Gasp, RatVoice.Kind.Panic, RatVoice.Kind.Gulp })
            { var c = RatVoice.Get(TeamProfile.TestRat(0).look, kind, 0); var d = new float[c.samples]; c.GetData(d, 0); SaveWav(Path.Combine(outDir, $"susto_{kind}.wav"), d, 22050); }

            // --- 3) lámina de caras ---
            {
                const int cell = 96, z = 2; int cols = (int)RatAppearance.Face.Count, rows = 6;
                var sheet = new Texture2D(cols * cell * z, rows * cell * z, TextureFormat.RGBA32, false);
                var px = Enumerable.Repeat(new Color32(120, 150, 110, 255), sheet.width * sheet.height).ToArray();
                for (int r = 0; r < rows; r++)
                {
                    ulong look; RatStyle st;
                    if (r < 2) { look = RatLook.Random(new System.Random(40 + r)).Pack(); st = RatStyle.None; } else (look, st) = TeamProfile.TestRat(new[] { 0, 4, 7, 10 }[r - 2]);
                    for (int f = 0; f < cols; f++)
                    {
                        var sp = RatAppearance.FaceSprite(look, RatAppearance.ColorForTeam(r % 4), st, (RatAppearance.Face)f);
                        var t = sp.texture; var tp = t.GetPixels32(); int tw = t.width, ox = (cell - tw) / 2;
                        for (int y = 0; y < Mathf.Min(cell, t.height); y++) for (int x = 0; x < tw; x++)
                            {
                                var c = tp[y * tw + x]; if (c.a < 128 || x + ox < 0 || x + ox >= cell) continue;
                                for (int j = 0; j < z; j++) for (int i = 0; i < z; i++) px[((rows - 1 - r) * cell + y + 4 < rows * cell ? (rows - 1 - r) * cell + y + 4 : 0) * z * sheet.width + j * sheet.width + (f * cell + x + ox) * z + i] = c;
                            }
                    }
                }
                sheet.SetPixels32(px); sheet.Apply();
                File.WriteAllBytes(Path.Combine(outDir, "caras.png"), sheet.EncodeToPNG());
            }

            // --- 4) la pantalla de grabar ---
            MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<MainMenuController>()) != null, 20f, "el menú principal");
            yield return new WaitForSeconds(1.2f);
            OwnScreams.Save(0, FakeBlob(0)); OwnScreams.Save(1, FakeBlob(1));
            var te = new GameObject("prueba_equipo").AddComponent<TeamEditor>();
            yield return new WaitForSeconds(0.6f); yield return Capture("S1_personalizacion");
            te.enabled = false;
            var studio = te.gameObject.AddComponent<ScreamStudio>();
            studio.Take(2, OwnScreams.Clean(FakeScream(2), 44100));
            yield return new WaitForSeconds(0.25f); yield return Capture("S2_gritos");
            Check($"Pantalla de gritos abierta · micro encendido: {ScreamStudio.MicOn}", !ScreamStudio.MicOn, "Gritos: el micro se enciende solo");
            Destroy(te.gameObject);

            // --- 5) en partida ---
            OwnScreams.Save(2, FakeBlob(2)); OwnScreams.Save(3, FakeBlob(3));
            MatchRules.OverrideLocalTeams = 2; MatchRules.OverrideRatsPerTeam = 2; MatchRules.OverrideTurnSeconds = 90; MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideCrateChance = 0f; MatchRules.OverrideMapEvents = false; MatchRules.OverrideBarrels = 0; MatchRules.Game = GameMode.Normal;
            mm.OnPlay(); yield return new WaitForSeconds(0.4f);
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null, 30f, "entrar en la partida");
            yield return WaitFor(() => tm != null && !tm.InTransition.Value && tm.CurrentRatId.Value != ulong.MaxValue, 20f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);
            var rat = tm.CurrentRat; var foe = NetworkPlayerMovement.All.First(m => m.TeamIndex.Value != rat.TeamIndex.Value);
            var rh = rat.GetComponent<NetworkHealth>(); var fh = foe.GetComponent<NetworkHealth>(); var fa = foe.GetComponent<RatAppearance>();
            var menu = rat.GetComponentInChildren<WeaponsMenuUI>();
            yield return PlaceOnFlatSpot(rat, 0.3f, 0.7f, "sonido", widenIfBumpy: true);
            yield return new WaitForSeconds(0.4f);

            // caras por apuntar: enfrente, y cada vez más cerca
            menu.SelectedIndexNet.Value = (int)W.Bazooka;
            foreach (var (dist, want) in new[] { (6.5f, RatAppearance.Face.Alert), (2f, RatAppearance.Face.Panic) })
            {
                var box = foe.GetComponent<Rigidbody2D>(); var at = rh.BodyCenter + new Vector2(rat.FacingRight ? dist : -dist, 0.1f);
                box.bodyType = RigidbodyType2D.Kinematic; box.position = at + (box.position - fh.BodyCenter); foe.transform.position = box.position;
                yield return new WaitForFixedUpdate(); yield return null;
                Vector2 to = fh.BodyCenter - rh.BodyCenter;
                rat.TestSetAim(Mathf.Atan2(to.y, Mathf.Abs(to.x)) * Mathf.Rad2Deg);
                yield return new WaitForSeconds(0.45f);
                bool wall = Ratms.World.DestructibleTerrain.IsSolidAtWorld(Vector2.Lerp(rh.BodyCenter, fh.BodyCenter, 0.33f)) || Ratms.World.DestructibleTerrain.IsSolidAtWorld(Vector2.Lerp(rh.BodyCenter, fh.BodyCenter, 0.66f));
                Check($"Apuntándole a {dist:0.0} u → {fa.Mood}{(wall ? " (hay tierra en medio)" : "")}", wall || fa.Mood == want, $"Caras: a {dist} u esperaba {want}");
                if (CameraFollow.Instance != null) { CameraFollow.Instance.FocusOnImpact(Vector2.Lerp(rh.BodyCenter, fh.BodyCenter, 0.5f), 3f); CameraFollow.Instance.CloseUp(3f); }
                yield return new WaitForSeconds(0.8f); yield return Capture("S3_apuntada_" + want);
            }
            menu.SelectedIndexNet.Value = (int)W.None;
            yield return new WaitForSeconds(0.9f);
            Check($"Deja de apuntarle → {fa.Mood}", fa.Mood == RatAppearance.Face.None, "Caras: se queda asustada");
            foreach (var f in new[] { RatAppearance.Face.Shock, RatAppearance.Face.Grin, RatAppearance.Face.Dizzy, RatAppearance.Face.Angry, RatAppearance.Face.Gulp })
            { RatAppearance.TestFaceOnly = f; yield return new WaitForSeconds(0.75f); yield return Capture("S4_" + f); }
            RatAppearance.TestFaceOnly = RatAppearance.Face.None;
            CameraFollow.Instance?.CloseUp(0f);

            // gritos: los míos suenan en mi equipo y no en el otro
            bool mineFirst = rat.TeamIndex.Value == 0; var a = mineFirst ? rat : foe; var b = mineFirst ? foe : rat;
            int p0 = OwnScreams.Played;
            RatVoice.Say(a, RatVoice.Kind.Hurt); int p1 = OwnScreams.Played;
            RatVoice.Say(b, RatVoice.Kind.Hurt); int p2 = OwnScreams.Played;
            Check($"Grito grabado: en mi equipo {p1 - p0}, en el otro {p2 - p1} · último {OwnScreams.Last.slot}", p1 == p0 + 1 && p2 == p1, "Gritos: no suenan donde toca");
            yield return new WaitForSeconds(1.2f);

            // oídos
            int r0 = EarSounds.Rings; var filt = FindFirstObjectByType<AudioListener>();
            rh.ApplyDamageServer(40, rh.BodyCenter + Vector2.left, DamageType.Explosion, rh.BodyCenter + Vector2.left);
            yield return new WaitForSecondsRealtime(0.25f);
            var lp = filt.GetComponent<AudioLowPassFilter>();
            float cut = lp != null && lp.enabled ? lp.cutoffFrequency : 22000f, deaf = EarSounds.Deaf;
            var ga = rat.GetComponent<RatAppearance>(); yield return new WaitForSecondsRealtime(0.5f);
            Check($"Bombazo de 40 → pitidos {EarSounds.Rings - r0}, sordera {deaf:0.00}, corta a {cut:0} Hz · cara {ga.Mood}", EarSounds.Rings == r0 + 1 && cut < 4000f, "Oídos: no pitan");
            yield return new WaitForSecondsRealtime(3.4f);
            Check($"A los 4 segundos se le pasa: {EarSounds.Deaf:0.00}, filtro {(lp != null && lp.enabled ? "puesto" : "quitado")}", EarSounds.Deaf < 0.01f && (lp == null || !lp.enabled), "Oídos: se queda sorda");

            // silbido: un ataque aéreo
            yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRatId.Value != ulong.MaxValue, 15f, "que se pueda disparar", fatal: false);
            var cur = tm.CurrentRat; var arsenal = cur.GetComponentInChildren<NetworkArsenal>(); var cm = cur.GetComponentInChildren<WeaponsMenuUI>();
            int w0 = EarSounds.Whistles;
            if (arsenal != null)
            {
                cm.SelectedIndexNet.Value = (int)W.AirStrike; yield return new WaitForSeconds(0.3f);
                arsenal.TestStrikeTarget = cur.GetComponent<NetworkHealth>().BodyCenter + new Vector2(9f, 0f);
                yield return WaitFor(() => FindFirstObjectByType<NetworkMissile>() != null, 8f, "que caigan las bombas", fatal: false);
                yield return WaitFor(() => FindFirstObjectByType<NetworkMissile>() == null, 8f, "que exploten", fatal: false);
            }
            Check($"Bombardeo → silbidos {EarSounds.Whistles - w0}", EarSounds.Whistles > w0, "Lo que cae no silba");

            // música
            Music.TestTension = 0f; yield return new WaitForSecondsRealtime(3.2f); float q0 = Music.PitchNow, u0 = Music.PulseNow;
            Music.TestTension = 1f; yield return new WaitForSecondsRealtime(3.2f); float q1 = Music.PitchNow, u1 = Music.PulseNow;
            Music.TestTension = -1f;
            Check($"Música: tranquila ×{q0:0.000} latido {u0:0.00} → nerviosa ×{q1:0.000} latido {u1:0.00}", q0 < 1.005f && q1 > 1.06f && u1 > 0.7f && u0 < 0.05f, "La música no se pone nerviosa");
            Log("Caras vistas: " + string.Join(", ", Enumerable.Range(1, (int)RatAppearance.Face.Count - 1).Select(i => $"{(RatAppearance.Face)i} {RatAppearance.Seen[i]}")));
            Finish(null);
        }
    }
}
