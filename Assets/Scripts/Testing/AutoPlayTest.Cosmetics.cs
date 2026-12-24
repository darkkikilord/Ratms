using System.Collections;
using System.Collections.Generic;
using System.IO;
using Ratms.Networking;
using Ratms.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99 — Papel "cosmetics" (<c>tools\autotest.ps1 -Role cosmetics</c>):
    ///  empaquetado del estilo, que CADA objeto del catálogo se vea (cambia el dibujo),
    ///  una galería por ranura (PNG), el editor de vestir y ratas vestidas en partida.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunCosmetics()
        {
            Log($"Papel: PERSONALIZACIÓN ({Cosmetics.Total} objetos)");
            Career.ResetForTest();   // todo desbloqueado en la prueba
            Check($"Catálogo → {Cosmetics.Total} objetos (pedidos: 400)", Cosmetics.Total >= 400, "Catálogo: menos de 400 objetos");

            // ---- Empaquetado ida y vuelta ----
            var rng = new System.Random(1234);
            int bad = 0;
            for (int k = 0; k < 300; k++)
            {
                var s = RatStyle.Random(rng, onlyUnlocked: false);
                s.headSize = (byte)rng.Next(7); s.legSize = (byte)rng.Next(7);
                if (k % 4 != 0) s.build = RatBuild.Random(rng, k % 2 == 0 ? 0.3f : 1f);   // 1.0
                var (a, b, c, d, e) = s.Pack();
                var u = RatStyle.Unpack(a, b, c, d, e);
                if (u.Pack() != s.Pack()) bad++;
            }
            Check($"Estilo → empaqueta y desempaqueta igual (300 al azar, {bad} mal)", bad == 0, "Estilo: el empaquetado pierde datos");

            // ---- 1.0: las piezas ----
            int badParts = 0;
            foreach (var part in RatBuild.Parts)
                for (int v = part.min; v <= part.max; v++)
                {
                    var s = RatStyle.None; s.build = part.set(default, v);
                    var (a, b, c, d, e) = s.Pack();
                    if (part.get(RatStyle.Unpack(a, b, c, d, e).build) != v) { badParts++; Log($"   ↳ {part.name} {v} → {part.get(RatStyle.Unpack(a, b, c, d, e).build)}"); }
                }
            Check($"Creador → las {RatBuild.Parts.Length} piezas se guardan bien ({badParts} mal)", badParts == 0, "Creador: alguna pieza no se guarda");
            var hatOnly = RatStyle.None; hatOnly.hat = 5; var oldPack = hatOnly.Pack();
            var old = TeamProfile.ParseStyle($"{oldPack.a},{oldPack.b},{oldPack.c}".Split(','));   // un equipo guardado con la 0.99 (tres números)
            Check($"Creador → un conjunto de la 0.99 se carga (gorro {old.hat}, cuerpo normal {old.build.IsNone})", old.hat == 5 && old.build.IsNone, "Creador: los conjuntos de antes no se cargan");
            float hpMin = 999f, hpMax = -999f, spMin = 9f, spMax = 0f;
            for (int k = 0; k < 2000; k++)
            {
                var bs = RatBuild.Random(rng, 0.5f).Apply(RatLook.StatsOf((RatLook.BodyType)(k % RatLook.Bodies)));
                hpMin = Mathf.Min(hpMin, bs.hp); hpMax = Mathf.Max(hpMax, bs.hp); spMin = Mathf.Min(spMin, bs.speed); spMax = Mathf.Max(spMax, bs.speed);
            }
            Check($"Creador → 2000 cuerpos al azar: vida {hpMin:+0;-0}..{hpMax:+0;-0}, velocidad ×{spMin:0.00}..×{spMax:0.00}", hpMin >= -30 && hpMax <= 40 && spMin >= 0.72f && spMax <= 1.35f, "Creador: hay cuerpos que se pasan de la raya");

            // ---- Cada objeto se ve ----
            var baseLook = RatLook.Random(new System.Random(77));
            baseLook.tail = RatLook.TailType.Normal; baseLook.hat = RatLook.HatType.Ninguno; baseLook.acc = RatLook.AccessoryType.Ninguno;   // una rata "lisa" para que se vea todo
            ulong look = baseLook.Pack();
            var team = RatAppearance.ColorForTeam(0);
            byte[] Pixels(RatStyle st) => RatAppearance.Preview(look, team, st).texture.GetRawTextureData();
            // (la textura del sprite es solo de este dibujo: se compara entera)
            var none = Pixels(RatStyle.None);
            var invisible = new List<string>();
            for (int si = 0; si < RatStyle.SlotCount; si++)
            {
                var slot = (RatStyle.Slot)si;
                int n = Cosmetics.CountOf(slot);
                int cols = 12, rows = Mathf.CeilToInt(n / (float)cols);
                const int cell = 100, scale = 1;   // 1.0: las hay grandes
                var sheet = new Texture2D(cols * cell * scale, rows * cell * scale, TextureFormat.RGBA32, false);
                var fill = new Color32[sheet.width * sheet.height];
                for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(40, 36, 32, 255);
                sheet.SetPixels32(fill);
                for (int i = 1; i <= n; i++)
                {
                    var st = RatStyle.None;
                    st.SetItem(slot, (byte)i);
                    st.SetColor(slot, (byte)((i * 7) % RatStyle.Palette.Length));
                    st.outfit2Col = (byte)((i * 11 + 5) % RatStyle.Palette.Length);
                    var spr = RatAppearance.Preview(look, team, st);
                    var px = spr.texture.GetRawTextureData();
                    bool same = px.Length == none.Length;
                    if (same) for (int p = 0; p < px.Length; p++) if (px[p] != none[p]) { same = false; break; }
                    if (same) invisible.Add($"{Cosmetics.SlotName(slot)}: {Cosmetics.NameOf(slot, i)}");
                    // A la galería (×3)
                    var tr = spr.textureRect;
                    var src = spr.texture.GetPixels32();
                    int ox = ((i - 1) % cols) * cell * scale, oy = (rows - 1 - (i - 1) / cols) * cell * scale;
                    for (int y = 0; y < (int)tr.height; y++)
                        for (int x = 0; x < (int)tr.width; x++)
                        {
                            var c = src[((int)tr.y + y) * spr.texture.width + (int)tr.x + x];
                            if (c.a < 8) continue;
                            for (int dy = 0; dy < scale; dy++) for (int dx = 0; dx < scale; dx++)
                                    sheet.SetPixel(ox + (x + 1) * scale + dx, oy + (y + 1) * scale + dy, c);
                        }
                    if (i % 30 == 0) yield return null;
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(outDir, $"C{si:00}_galeria_{slot}.png"), sheet.EncodeToPNG());
                Destroy(sheet);
                yield return null;
            }
            Check($"Objetos → todos se ven ({Cosmetics.Total - invisible.Count} de {Cosmetics.Total})", invisible.Count == 0,
                  "Objetos: alguno no cambia el dibujo: " + string.Join(", ", invisible.GetRange(0, Mathf.Min(12, invisible.Count))));
            if (invisible.Count > 0) Log("   ↳ invisibles: " + string.Join(" · ", invisible));

            // ---- El editor de vestir ----
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 30f, "el menú");
            if (finished) yield break;
            var saved = new RatStyle[TeamProfile.Slots];
            for (int i = 0; i < TeamProfile.Slots; i++) { saved[i] = TeamProfile.Style(i); TeamProfile.SetStyle(i, RatStyle.Random(new System.Random(900 + i), onlyUnlocked: false)); }
            ulong keepLook = 0;
            var host = new GameObject("PruebaEditor");
            var te = host.AddComponent<TeamEditor>();
            yield return new WaitForSecondsRealtime(1.2f);
            Check($"Editor → se abre con {te.ThumbsReady} miniaturas", te.ThumbsReady >= 18, "Editor: faltan miniaturas");
            yield return Capture("C20_editor_vestir");
            te.Show(1, (int)RatStyle.Slot.Outfit);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capture("C20b_ropa");
            te.Show(2, (int)RatStyle.Slot.Shoes);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capture("C20c_calzado");
            for (int g = 0; g < 4; g++)
            {
                var (pl, ps) = RatPresets.Make(RatPresets.All[g == 0 ? 0 : g * 2], RatLook.Unpack(TeamEditor.ShownLook(0)));
                if (g == 0) keepLook = TeamProfile.Look(0);
                TeamProfile.SetLook(0, pl.Pack()); TeamProfile.SetStyle(0, ps);
                te.Show(0, 0); te.ShowGroup(g);
                yield return new WaitForSecondsRealtime(1f);
                yield return Capture($"C22_creador_{g}");
            }
            TeamProfile.SetLook(0, keepLook);
            te.Show(3, TeamEditor.BodyTab);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture("C20d_cuerpo");
            Loc.Current = Loc.Lang.En;
            te.Show(0, 0);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("C20e_ingles");
            Loc.Current = Loc.Lang.Es;
            Destroy(host);
            yield return null;

            // ---- Ratas vestidas en partida ----
            MatchRules.OverrideLocalTeams = 2;
            MatchRules.OverrideRatsPerTeam = 4;
            MatchRules.OverrideTurnSeconds = 60;
            MatchRules.OverrideWeather = Weather.Despejado;
            MatchRules.OverrideBarrels = 0;
            MatchRules.OverrideCrateChance = 0f;
            MatchRules.OverrideMapEvents = false;
            mm.OnPlay();
            yield return new WaitForSeconds(0.3f);
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && tm.CurrentRatId.Value != ulong.MaxValue, 40f, "la partida");
            if (finished) yield break;
            yield return new WaitForSeconds(1.5f);
            int dressed = 0;
            foreach (var m in NetworkPlayerMovement.All) if (m != null && !m.Style.IsNone) dressed++;
            Check($"Partida → {dressed} ratas vestidas", dressed >= 4, "Partida: las ratas no llevan su ropa");
            // Juntar a las de mi equipo para la foto
            var mine = new List<NetworkPlayerMovement>();
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.TeamIndex.Value == 0) mine.Add(m);
            if (mine.Count > 0)
            {
                yield return PlaceOnFlatSpot(mine[0], 0.3f, 0.7f, "foto", widenIfBumpy: true);
                for (int i = 1; i < mine.Count; i++)
                {
                    var rb = mine[i].GetComponent<Rigidbody2D>();
                    rb.position = mine[0].GetComponent<Rigidbody2D>().position + new Vector2(i * 1.1f, 0.4f);
                    rb.linearVelocity = Vector2.zero;
                }
                CameraFollow.Instance?.FocusOnImpact(mine[0].transform.position + Vector3.right * 1.6f, 3f);
                CameraFollow.Instance?.SetZoom(3.2f);
                yield return new WaitForSeconds(1.2f);
                yield return Capture("C21_ratas_vestidas");
            }
            // ---- 1.0: las ratas ya hechas, en la partida: se ven, andan, tienen su vida y se despiezan ----
            var sceneRats = new List<NetworkPlayerMovement>();
            foreach (var m in NetworkPlayerMovement.All) if (m != null && !m.GetComponent<NetworkHealth>().IsDead.Value) sceneRats.Add(m);
            for (int from = 0; from < RatPresets.All.Length; from += 4)
            {
                for (int i = 0; i < 4 && i < sceneRats.Count; i++)
                {
                    var pr = RatPresets.All[(from + i) % RatPresets.All.Length];
                    var (pl, ps) = RatPresets.Make(pr, RatLook.Unpack(sceneRats[i].LookCode.Value));
                    sceneRats[i].LookCode.Value = pl.Pack();
                    (sceneRats[i].StyleA.Value, sceneRats[i].StyleB.Value, sceneRats[i].StyleC.Value, sceneRats[i].StyleD.Value, sceneRats[i].StyleE.Value) = ps.Pack();
                    var rb = sceneRats[i].GetComponent<Rigidbody2D>();
                    if (i > 0) { rb.position = sceneRats[0].GetComponent<Rigidbody2D>().position + new Vector2(i * 1.25f, 0.6f); rb.linearVelocity = Vector2.zero; }
                    sceneRats[i].GetComponent<RatAppearance>().SetLook(pl.Pack(), ps);
                    Log($"   {pr.name}: {sceneRats[i].Body.summary} · blanco ×{sceneRats[i].Body.hitW:0.00}/×{sceneRats[i].Body.hitH:0.00}");
                }
                CameraFollow.Instance?.FocusOnImpact(sceneRats[0].transform.position + Vector3.right * 1.9f, 3f);
                CameraFollow.Instance?.SetZoom(3f);
                yield return new WaitForSeconds(1.1f);
                yield return Capture($"C23_hechas_{from / 4}");
            }
            foreach (var pr in RatPresets.All)
            {
                var (pl, ps) = RatPresets.Make(pr, baseLook);
                var pieces = RatAppearance.Slice(pl, team, 0, 0, 0, true, ps);
                Check($"Despiece de {pr.name} → {pieces.Count} trozos", pieces.Count >= 4, $"Despiece: {pr.name} no se rompe en trozos");
                foreach (var pc in pieces) if (pc.sprite != null) { Destroy(pc.sprite.texture); Destroy(pc.sprite); }
            }
            for (int i = 0; i < TeamProfile.Slots; i++) TeamProfile.SetStyle(i, saved[i]);
            MatchRules.OverrideMapEvents = null;
            Finish(problems.Count == 0 ? null : $"{problems.Count} comprobaciones de personalización fallan");
        }
    }
}
