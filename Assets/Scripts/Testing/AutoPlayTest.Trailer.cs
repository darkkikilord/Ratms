using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Ratms.Networking;
using Ratms.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Testing
{
    /// <summary>Papel "trailer": graba UNA toma del tráiler (-shot nombre -ffmpeg ruta). Ver tools/trailer.</summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunTrailer()
        {
            string shot = GetArg("-shot") ?? "yunque", ff = GetArg("-ffmpeg");
            Log($"Papel: TRÁILER · toma {shot}");
            if (shot == "musica") { TrailerMusic(); Finish(null); yield break; }
            var film = gameObject.AddComponent<TrailerCam>();
            string file = Path.Combine(outDir, shot);
            var music = FindFirstObjectByType<Music>();
            if (music != null) { music.enabled = false; foreach (var s in music.GetComponents<AudioSource>()) s.Stop(); }

            if (shot == "ropa" || shot == "menu") { yield return TrailerMenu(film, shot, file, ff); yield break; }

            MatchRules.OverrideCollapse = true;
            MatchRules.OverrideLocalTeams = 2; MatchRules.OverrideRatsPerTeam = 4;
            MatchRules.OverrideTurnSeconds = 600; MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideCrateChance = 0f; MatchRules.OverrideWeather = Weather.Despejado;
            MatchRules.OverrideMutilations = true; MatchRules.OverrideBarrels = 0;
            MatchRules.Game = GameMode.Normal;
            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 30f, "el menú");
            if (finished) yield break;
            yield return new WaitForSeconds(0.7f);
            mm.OnPlay();
            yield return new WaitForSeconds(0.3f);
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && tm.CurrentRatId.Value != ulong.MaxValue && !tm.InTransition.Value && tm.CurrentRat != null, 40f, "la partida");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);
            music = FindFirstObjectByType<Music>();
            if (music != null) { music.enabled = false; foreach (var s in music.GetComponents<AudioSource>()) s.Stop(); }

            var gen = FindFirstObjectByType<TerrainGenerator>();
            var terr = DestructibleTerrain.First;
            var ndt = NetworkDestructibleTerrain.Instance;
            Vector2 min = terr.transform.position, size = terr.WorldSize;
            var rat = tm.CurrentRat; var hp = rat.Health;
            var trench = rat.GetComponent<NetworkTrenchArsenal>();
            var weapons = rat.GetComponentInChildren<WeaponsMenuUI>(true);
            var others = FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None).Where(m => m.IsSpawned && m != rat).OrderBy(m => m.TeamIndex.Value == rat.TeamIndex.Value ? 1 : 0).ToList();
            Vector2 G(float x) { Vector2 p = new Vector2(x, min.y + size.y - 0.3f); while (p.y > min.y && !DestructibleTerrain.IsSolidAtWorld(p)) p.y -= 0.05f; return p; }

            // El trozo de suelo más llano del mapa (prueba varias semillas)
            float spot = 0f;
            IEnumerator Map(BiomeType b, float width, float maxRough = 0.7f, MapShape shape = MapShape.Normal)
            {
                BiomeManager.Instance.SetCurrentBiome(b);
                var was = TerrainGenerator.MatchShape;
                TerrainGenerator.MatchShape = shape;
                float best = 99f; int bestSeed = 0;
                for (int k = 0; k < 9 && best > maxRough; k++)
                {
                    int seed = 311 + k * 977;
                    gen.GenerateWithSeed(seed);
                    yield return null;
                    for (float x = min.x + 9f; x < min.x + size.x - 9f - width; x += 0.5f)
                    {
                        float lo = 99f, hi = -99f;
                        for (float d = 0f; d <= width; d += 0.4f) { float y = G(x + d).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
                        float rough = hi - lo + Mathf.Max(0f, min.y + size.y * 0.25f - lo) + Mathf.Max(0f, hi - (min.y + size.y * 0.72f)) * 2f;
                        if (rough < best) { best = rough; bestSeed = seed; spot = x; }
                    }
                }
                gen.GenerateWithSeed(bestSeed);
                TerrainGenerator.MatchShape = was;
                FindFirstObjectByType<WaterDeathZone>()?.RebuildVisuals();
                FindFirstObjectByType<BackgroundManager>()?.RebuildVisuals();
                FindFirstObjectByType<TerrainCaveBackdrop>()?.RebuildBackdrop();
                Log($"Mapa {b}: semilla {bestSeed}, llano en x={spot:F1} (desnivel {best:F2})");
                yield return new WaitForSeconds(0.6f);
            }
            void Put(NetworkPlayerMovement m, float x) { m.ForceMoveClientRpc(G(x) + Vector2.up * 0.6f); m.Health.CurrentHealth.Value = m.Health.MaxHealth; }
            // Mi rata en spot; las demás, donde se diga (el resto, lejos)
            IEnumerator Cast(params float[] dx)
            {
                Put(rat, spot);
                for (int i = 0; i < others.Count; i++)
                    Put(others[i], i < dx.Length ? spot + dx[i] : (spot > min.x + size.x * 0.5f ? min.x + 4f + i * 1.2f : min.x + size.x - 4f - i * 1.2f));
                yield return new WaitForSeconds(1f);
                yield return FaceTowards(rat, spot + (dx.Length > 0 ? Mathf.Sign(dx[0]) : 1f) * 50f);
                for (int i = 0; i < dx.Length && i < others.Count; i++) yield return FaceTowards(others[i], spot);
                tm.Wind.Value = 0f;
            }
            void Hold(W w) { tm.TestGiveAmmo(rat.TeamIndex.Value, w, 3); weapons.SelectedIndexNet.Value = (int)w; }
            void Weak(int n, int v) { for (int i = 0; i < n; i++) others[i].Health.CurrentHealth.Value = v; }
            Vector2 Mid(float dx, float up) => new Vector2(spot + dx, G(spot).y + up);
            void Roll() => film.Begin(file, ff);
            IEnumerator Until(float sec) { while (film.Frames < sec * 60f) yield return null; }

            switch (shot)
            {
                case "yunque":
                    yield return Map(BiomeType.Meadow, 6f);
                    yield return Cast();
                    {
                        var star = others[4];   // una compañera clarita, que se vea bien
                        Put(rat, spot > min.x + size.x * 0.5f ? min.x + 3f : min.x + size.x - 3f);
                        Put(star, spot + 0.5f);
                        star.Health.CurrentHealth.Value = 5;
                        yield return new WaitForSeconds(1f);
                        gen.RegenerateSameSeed();   // el prado, limpio
                        yield return new WaitForSeconds(0.3f);
                        Vector2 c = Mid(0.6f, 1.35f); film.At = () => c;
                        film.Size = 3.6f; film.Smooth = 0.4f;
                        Roll();
                        film.Size = 2.2f; film.SizeSmooth = 0.8f;
                        yield return Until(0.9f); star.TestInputX = 0.6f; yield return Until(1.2f); star.TestInputX = 0f;
                        yield return Until(1.7f); star.TestInputX = -0.6f; yield return Until(1.95f); star.TestInputX = 0f;
                        yield return Until(2.7f);
                        trench.TestSpawnGadget(NetworkGadget.Kind.Anvil, star.Health.BodyCenter + Vector2.up * 4.2f);
                        yield return Until(6f);
                    }
                    break;
                case "grupo":
                    yield return Map(BiomeType.Fair, 9f);
                    yield return Cast(1.3f, 2.6f, 3.9f, -1.3f, -2.6f, 5.2f);
                    WeatherFx.Current = Weather.Noche;
                    Hold(W.Bazooka);
                    { float x = 0f; film.At = () => { x += 0.018f; return Mid(-1.5f + x, 1.3f); }; }
                    film.Size = 2.7f; film.Smooth = 0.05f;
                    yield return new WaitForSeconds(2.5f);
                    film.Cut(); Roll();
                    for (int i = 0; i < 6; i++) { yield return Until(0.3f + i * 0.35f); others[(i * 2) % 6].TestPressJump(); }
                    yield return Until(3.5f);
                    break;
                case "bazuca":
                    yield return Map(BiomeType.Hemicycle, 9f);
                    yield return Cast(6.5f, 7.6f, 5.6f);
                    Hold(W.Bazooka); Weak(3, 15);
                    rat.TestSetAim(14f);
                    { Vector2 c = Mid(1.6f, 1.6f), d = Mid(5.4f, 1.8f); film.At = () => film.Frames < 62 ? c : d; }
                    film.Size = 3f; film.Smooth = 0.14f;
                    yield return new WaitForSeconds(0.5f);
                    Roll();
                    rat.TestPressFire();
                    yield return Until(0.95f); rat.TestReleaseFire();
                    film.Size = 3.6f; film.SizeSmooth = 0.15f;
                    yield return Until(4f);
                    break;
                case "bate":
                    yield return Map(BiomeType.Factory, 3f, 0.25f);
                    yield return Cast(0.62f);
                    Hold(W.Bat); rat.TestSetAim(14f); Weak(1, 100);
                    { Vector2 c = Mid(0.6f, 1.1f); film.At = () => film.Frames < 46 ? c : Vector2.Lerp(c, others[0].Health.BodyCenter, 0.8f); }
                    film.Size = 1.9f; film.Smooth = 0.14f;
                    yield return new WaitForSeconds(0.5f);
                    Roll();
                    yield return Until(0.7f); rat.TestPressFire();
                    yield return Until(0.85f); film.Size = 3.8f; film.SizeSmooth = 0.3f;
                    yield return Until(3f);
                    break;
                case "escopeta":
                    yield return Map(BiomeType.Bar, 6f);
                    yield return Cast(2.1f, 2.9f);
                    Hold(W.Shotgun); Weak(2, 12); AimAt(rat, others[0].Health.BodyCenter);
                    { Vector2 c = Mid(1.3f, 1.1f); film.At = () => c; }
                    film.Size = 2.1f;
                    yield return new WaitForSeconds(0.5f);
                    Roll();
                    yield return Until(0.6f); rat.TestPressFire();
                    yield return Until(1.2f); rat.TestPressFire();
                    yield return Until(3.5f);
                    break;
                case "dinamita":
                    yield return Map(BiomeType.Kitchen, 8f);
                    yield return Cast(1.1f, 1.9f, 0.5f, -0.9f, -1.7f);
                    Hold(W.Dynamite); Weak(5, 20);
                    rat.TestPressFire();
                    yield return new WaitForSeconds(0.4f);
                    rat.TestInputX = -1f;
                    { Vector2 c = Mid(0.3f, 1.6f); film.At = () => c; }
                    film.Size = 2.4f;
                    yield return new WaitForSeconds(3.4f);
                    Roll();
                    film.Size = 3.4f; film.SizeSmooth = 0.5f;
                    yield return Until(3.8f);
                    break;
                case "gusano":
                    yield return Map(BiomeType.Arctic, 13f, 1.2f);
                    yield return Cast(4.5f, 6f, 7.5f, 9f, 10f);
                    Hold(W.Worm);
                    film.At = () => hp.BodyCenter * new Vector2(1f, 0.6f) + new Vector2(1.2f, G(spot).y * 0.4f);
                    film.Size = 4.6f; film.Smooth = 0.25f;
                    yield return new WaitForSeconds(0.5f);
                    { float gy = G(spot).y; film.At = () => new Vector2(hp.BodyCenter.x + 1.2f, Mathf.Lerp(gy, hp.BodyCenter.y, 0.6f)); }
                    film.Cut(); Roll();
                    yield return Until(0.2f); rat.TestPressFire();
                    rat.TestWormInput = new Vector2(1f, -0.9f);
                    yield return Until(1.1f); rat.TestWormInput = new Vector2(1f, 0.8f);
                    yield return Until(1.9f); rat.TestWormInput = new Vector2(1f, 0.15f);
                    yield return Until(2.6f); rat.TestWormInput = new Vector2(1f, -0.9f);
                    yield return Until(3.3f); rat.TestWormInput = new Vector2(1f, 0.7f);
                    yield return Until(8f);
                    break;
                case "lava":
                    TerrainFeatures050.TestForceAll = true;
                    yield return Map(BiomeType.Graveyard, 9f, 0.9f);
                    TerrainFeatures050.TestForceAll = false;
                    WeatherFx.Current = Weather.Noche;
                    {
                        // Una charca en el llano y, debajo, una cueva con dos ratas tan tranquilas
                        float gy = G(spot + 3f).y;
                        Vector2 pool = new Vector2(spot + 2.6f, gy - 0.2f), cave = new Vector2(spot + 6f, gy - 3.1f);
                        for (float d = -1.2f; d <= 1.2f; d += 0.3f) ndt.ServerDig(pool + new Vector2(d, 0f), 0.75f);
                        for (float d = -1.9f; d <= 1.9f; d += 0.4f) ndt.ServerTunnel(cave + new Vector2(d, 0f), 0.95f);
                        yield return new WaitForSeconds(1.5f);
                        int poured = 0;
                        for (int k = 0; k < 90; k++) { for (int j = 0; j < 9; j++) if (LavaPools.Pour(pool + new Vector2(Random.Range(-1.1f, 1.1f), Random.Range(-0.2f, 0.35f)))) poured++; yield return new WaitForSeconds(0.03f); }
                        Log($"Lava echada: {poured} · hay {LavaPools.Count}");
                        yield return Cast(8.4f, 9f);
                        others[0].ForceMoveClientRpc(cave + new Vector2(-0.3f, -0.2f)); others[1].ForceMoveClientRpc(cave + new Vector2(0.9f, -0.2f));
                        others[2].ForceMoveClientRpc(G(spot + 5.4f) + Vector2.up * 0.5f);
                        Put(rat, spot - 0.6f);
                        Weak(2, 60);
                        Vector2 c = new Vector2(spot + 4.2f, gy - 1.2f);
                        film.At = () => c; film.Size = 3.1f;
                        yield return new WaitForSeconds(1.5f);
                        film.Cut(); Roll();
                        Vector2 from = cave + new Vector2(-1.2f, 0.4f), to = pool + new Vector2(0.5f, -0.5f);
                        for (int i = 0; i <= 12; i++) { ndt.ServerTunnel(Vector2.Lerp(from, to, i / 12f), 0.4f); yield return Until(0.1f + i * 0.05f); }
                        yield return Until(8f);
                    }
                    break;
                case "tornado":
                    yield return Map(BiomeType.Fair, 9f, 1.2f);
                    yield return Cast(1.2f, 2.2f, 3.4f, 4.6f, 5.8f);
                    WeatherFx.Current = Weather.Tornado;
                    yield return new WaitForSeconds(0.3f);
                    tm.TornadoX.Value = spot - 4f;
                    { Vector2 c = Mid(2f, 2.7f); film.At = () => c; }
                    film.Size = 4f;
                    yield return new WaitForSeconds(1.8f);
                    tm.TornadoX.Value = spot;
                    yield return new WaitForSeconds(0.6f);
                    film.Cut(); Roll();
                    yield return Until(6f);
                    break;
                case "geiser":
                    yield return Map(BiomeType.Meadow, 6f);
                    yield return Cast(3f, 3.5f, 2.6f);
                    Hold(W.Geyser);
                    { Vector2 c = Mid(2.8f, 2.2f); film.At = () => c; }
                    film.Size = 3f;
                    yield return new WaitForSeconds(0.4f);
                    trench.TestClickTarget = G(spot + 3f) + Vector2.up * 0.3f;
                    Roll();
                    yield return Until(4.5f);
                    break;
                case "heli":
                    yield return Map(BiomeType.Factory, 12f, 1.2f);
                    yield return Cast(8f, 9f, 10f, 7f);
                    WeatherFx.Current = Weather.Noche;
                    Hold(W.HeliGun); Weak(4, 25);
                    yield return new WaitForSeconds(2f);
                    rat.TestPressFire();
                    yield return WaitFor(() => trench.HeliMode.Value != 0, 3f, "el helicóptero", fatal: false);
                    trench.TestHeliInput = new Vector2(1f, 0f);
                    yield return WaitFor(() => trench.HeliPos.x > others[0].Health.BodyCenter.x - 5f, 8f, "llegar", fatal: false);
                    for (float t = 0f; t < 3f; t += Time.deltaTime)
                    {
                        float a = Vector2.SignedAngle(trench.HeliAimDir, others[0].Health.BodyCenter - HeliView.Muzzle(trench.HeliPos, true));
                        trench.TestHeliInput = new Vector2(0f, Mathf.Clamp(a * 0.25f, -1f, 1f));
                        if (Mathf.Abs(a) < 0.7f && t > 0.6f) break;
                        yield return null;
                    }
                    trench.TestHeliInput = Vector2.zero;
                    { Vector2 c = Vector2.Lerp(trench.HeliPos, others[0].Health.BodyCenter, 0.52f); float h = Mathf.Abs(trench.HeliPos.y - others[0].Health.BodyCenter.y); film.At = () => c; film.Size = h * 0.5f + 1.1f; }
                    film.Cut(); Roll();
                    trench.TestHeliFire = true;
                    yield return Until(4f);
                    break;
                case "moab":
                    yield return Map(BiomeType.Desert, 12f, 1.2f);
                    yield return Cast(9f, 10f, 11f, 8f);
                    {
                        Vector2 at = G(spot + 9.5f);
                        Hold(W.Moab); Weak(4, 90);
                        Vector2 c = at + Vector2.up * 1.2f, far = at + Vector2.up * 5.2f;
                        film.At = () => c; film.Size = 2.4f; film.Smooth = 0.9f;
                        yield return new WaitForSeconds(0.5f);
                        trench.TestClickTarget = at + Vector2.up * 0.4f;
                        Roll();
                        yield return WaitFor(() => WhiteFlash.Level > 0.5f, 12f, "el fogonazo", fatal: false);
                        Log($"FOGONAZO en {film.Frames / 60f:F3}");
                        film.At = () => far; film.Cut(); film.Size = 6.4f;
                        yield return null;
                        float s = film.Frames / 60f;
                        film.Size = 8.2f; film.SizeSmooth = 2.2f;
                        yield return Until(s + 6f);
                    }
                    break;
                case "fin":
                    yield return Map(BiomeType.Desert, 7f, 0.8f);
                    yield return Cast();
                    {
                        float mx = spot + 3f; Vector2 floor = G(mx);
                        var last = others[4];
                        Put(rat, spot > min.x + size.x * 0.5f ? min.x + 3f : min.x + size.x - 3f);
                        for (float d = -0.6f; d <= 0.6f; d += 0.6f) tm.ServerBlast(floor + new Vector2(d, 0.35f), 0.95f, 0, 0f, true);
                        yield return new WaitForSeconds(9f);
                        var look = RatLook.Unpack(last.LookCode.Value); look.fur = RatLook.FurType.Chamuscada; look.eye = RatLook.EyeType.Loco; last.LookCode.Value = look.Pack();
                        Log($"Fondo del cráter: {G(mx)} (antes {floor})");
                        last.ForceMoveClientRpc(G(mx) + Vector2.up * 0.5f);
                        yield return new WaitForSeconds(1f);
                        film.At = () => new Vector2(mx, last.Health.BodyCenter.y + 0.75f); film.Size = 2f; film.Smooth = 0.3f;
                        film.Late = () => { foreach (var r in last.GetComponentsInChildren<SpriteRenderer>()) r.color = new Color(0.2f, 0.17f, 0.16f, r.color.a); };
                        IEnumerator Smoke() { for (int k = 0; last != null; k++) { if (k % 3 == 0) Fx.FuseSmoke(last.Health.BodyCenter + Vector2.up * 0.3f); yield return null; } }
                        StartCoroutine(Smoke());
                        yield return new WaitForSeconds(0.5f);
                        Roll();
                        yield return Until(0.7f); last.TestInputX = 0.5f; yield return Until(1f); last.TestInputX = 0f;
                        yield return Until(1.3f); RatVoice.Say(last, RatVoice.Kind.Talk);
                        yield return Until(4f);
                    }
                    break;
                default: Finish("toma desconocida: " + shot); yield break;
            }
            Log($"Toma {shot}: {film.Frames / 60f:F2} s");
            film.End();
            Finish(null);
        }

        private IEnumerator TrailerMenu(TrailerCam film, string shot, string file, string ff)
        {
            film.WholeScreen = true;
            yield return WaitFor(() => FindFirstObjectByType<Ratms.UI.MainMenuController>() != null, 30f, "el menú");
            if (finished) yield break;
            yield return new WaitForSeconds(3f);
            if (shot == "menu") { film.Begin(file, ff); while (film.Frames < 300) yield return null; film.End(); Finish(null); yield break; }
            var saved = new RatStyle[TeamProfile.Slots];
            for (int i = 0; i < saved.Length; i++) saved[i] = TeamProfile.Style(i);
            FindFirstObjectByType<Ratms.UI.MainMenuController>().OnPlay();
            yield return new WaitForSeconds(0.4f);
            FindFirstObjectByType<Ratms.UI.PlayModeMenu>()?.OnTeam?.Invoke();
            yield return new WaitForSeconds(1f);
            var te = FindFirstObjectByType<Ratms.UI.TeamEditor>();
            if (te == null) { Finish("no sale el editor"); yield break; }
            te.Show(0, (int)RatStyle.Slot.Hat);
            yield return new WaitForSeconds(6f);   // que se dibujen las miniaturas
            var rng = new System.Random(20);
            film.Begin(file, ff);
            for (int k = 0; k < 13; k++)
            {
                TeamProfile.SetStyle(0, RatStyle.Random(rng, onlyUnlocked: false));
                Sfx.Play(Sfx.Id.Equip);
                while (film.Frames < (k + 1) * 22.5f) yield return null;
            }
            film.End();
            for (int i = 0; i < saved.Length; i++) TeamProfile.SetStyle(i, saved[i]);
            Finish(null);
        }

        /// <summary>Las canciones del tráiler, tal cual las compone el juego.</summary>
        private void TrailerMusic()
        {
            var songs = (System.Array)typeof(Music).GetField("Songs", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            var compose = typeof(Music).GetMethod("Compose", BindingFlags.NonPublic | BindingFlags.Static);
            for (int i = 0; i < songs.Length; i++)
            {
                object s = songs.GetValue(i);
                string n = (string)s.GetType().GetField("name").GetValue(s);
                if (n != "Polka del obús" && n != "Can-can del queso") continue;
                TrailerCam.WriteWav(Path.Combine(outDir, $"musica_{i}.wav"), (float[])compose.Invoke(null, new[] { s }), 1, 22050);
                Log($"Música {i}: {n}");
            }
        }
    }
}
