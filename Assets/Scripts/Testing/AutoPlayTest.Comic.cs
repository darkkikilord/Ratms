using System;
using System.Collections;
using System.IO;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.Testing
{
    /// <summary>
    ///  1.0 — papel "comic" (con <c>-autoTestSlowmo</c>): mata una diana con cada uno de los once golpes
    ///  de cómic y fotografía varios momentos; luego comprueba el turno entero con uno de verdad.
    /// </summary>
    public partial class AutoPlayTest
    {
        /// <summary>En las pruebas online: apunta y fotografía el primer cómic que salga en este PC.</summary>
        private IEnumerator WatchComic()
        {
            while (!DeathReplay.Playing) yield return null;
            float t0 = Time.unscaledTime;
            Log($"Cómic en pantalla: {DeathReplay.LastShown}");
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Capture("W1_comic_online");
            while (DeathReplay.Playing) yield return null;
            Log($"Cómic terminado: {Time.unscaledTime - t0:0.0} s");
        }

        private bool countStalls;
        private float stalls;
        private IEnumerator CountStalls()
        {
            stalls = 0f; countStalls = true;
            yield return null;
            while (countStalls) { stalls += Mathf.Max(0f, Time.unscaledDeltaTime - 0.1f); yield return null; }
        }

        private IEnumerator RunComic(NetworkPlayerMovement rat, NetworkTurnManager tm, Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana, Action<WeaponsMenuUI.WeaponId> select)
        {
            Log("Papel: GOLPE DE CÓMIC (1.0)");
            Check($"Cómics encendidos: {SlowMotion.Enabled}", SlowMotion.Enabled, "Cómic: hay que lanzar la prueba con -autoTestSlowmo");
            string only = GetArg("-autoTestComic");
            (DamageType type, byte style, WeaponsMenuUI.WeaponId weapon)[] hits =
            {
                (DamageType.Melee, NetworkHealth.DeathDecap, WeaponsMenuUI.WeaponId.Bat), (DamageType.Explosion, NetworkHealth.DeathNormal, WeaponsMenuUI.WeaponId.Bazooka),
                (DamageType.Bullet, NetworkHealth.DeathSplit, WeaponsMenuUI.WeaponId.Shotgun), (DamageType.Explosion, NetworkHealth.DeathNormal, WeaponsMenuUI.WeaponId.Grenade),
            };
            float[][] at =
            {
                new[] { -0.4f, 0.05f, 0.8f }, new[] { -0.4f, 0.1f, 0.9f }, new[] { -0.05f, 0.4f, 1.3f }, new[] { 0.2f, 0.7f, 1.8f }, new[] { -0.3f, 0.1f, 0.5f }, new[] { 0.2f, 0.8f, 1.5f },
                new[] { 0.3f, 1.1f, 1.9f }, new[] { 0.05f, 0.6f, 2f }, new[] { 1f, 1.8f, 2.3f }, new[] { -0.4f, 0.5f, 1.5f }, new[] { 0.6f, 1.2f, 2.2f },
            };
            Ratms.World.PerfProbe.On = true;   // si hay un tirón, que diga de quién es
            for (byte k = 0; k < ComicHit.Count; k++)
            {
                if (only != null && Array.IndexOf(only.Split(','), k.ToString()) < 0) continue;
                var (type, style, weapon) = hits[k % hits.Length];
                yield return prepare($"cómic {k}", 2.6f);
                var d = diana();
                if (d != null && d.TryGetComponent<NetworkPlayerMovement>(out var dm)) dm.RatName.Value = new Unity.Collections.FixedString32Bytes(k == 6 ? "Marquesa de Alcantarilla" : "Doña Pescuezo");
                if (d == null) { Check($"Cómic {k}: diana", false, $"Cómic {k}: no hay diana"); continue; }
                select(weapon);
                var dl = d.GetComponent<RatAppearance>();
                if (dl != null && k % 3 != 0) { var (look, st) = TeamProfile.TestRat(k); dl.SetLook(look, st); }   // también las raras y vestidas
                if (CameraFollow.Instance != null) CameraFollow.Instance.FocusOnImpact(d.BodyCenter, 5f);
                yield return new WaitForSeconds(0.9f);
                NetworkTurnManager.TestForceComic = k;
                NetworkHealth.TestForceDeathStyle = style;
                Vector2 b = d.BodyCenter;
                d.ApplyDamageServer(999, b + Vector2.up * 0.2f, type, (Vector2)rat.transform.position);
                NetworkTurnManager.TestForceComic = ComicHit.None;
                NetworkHealth.TestForceDeathStyle = 255;
                float t0 = Time.unscaledTime, worst = 0f, first = 0f; int nf = 0;
                while (!DeathReplay.TestReady && Time.unscaledTime - t0 < (SlowMotion.Enabled ? 6f : 3.2f))
                {
                    Ratms.World.PerfProbe.Reset();
                    yield return null;
                    if (Time.unscaledDeltaTime > 0.15f) Log($"Tirón de {Time.unscaledDeltaTime * 1000f:0} ms a los {Time.unscaledTime - t0:0.00} s:{Ratms.World.PerfProbe.Report(false, 0, 3)} · GC {System.GC.CollectionCount(0)} · memoria {System.GC.GetTotalMemory(false) / 1048576} MB");
                    worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (nf++ < 3) first = Mathf.Max(first, Time.unscaledDeltaTime);
                }
                if (!SlowMotion.Enabled) { Log($"Sin cómic {k} ({type}): tirón más largo {worst * 1000f:0} ms"); continue; }   // para comparar
                bool ok = DeathReplay.TestReady;
                Check($"Cómic {k} ({type}, muerte {style}) → listo: {ok} · tirón más largo {worst * 1000f:0} ms (al morir {first * 1000f:0})", ok, $"Cómic {k}: no se prepara");
                if (!ok) continue;
                DeathReplay.TestFreeze(true);
                for (int i = 0; i < 3; i++)
                {
                    var tex = DeathReplay.TestShot(at[k][i]);
                    File.WriteAllBytes(Path.Combine(outDir, $"C{k:00}_{i}.png"), tex.EncodeToPNG());
                    Destroy(tex);
                    yield return null;
                }
                DeathReplay.TestFreeze(false);
                DeathReplay.TestEnd();
            }

            Ratms.World.PerfProbe.On = false;
            // --- uno de verdad, con su turno ---
            yield return prepare("cómic en su turno", 2.6f);
            var v = diana();
            if (v != null)
            {
                if (CameraFollow.Instance != null) CameraFollow.Instance.FocusOnImpact(v.BodyCenter, 3f);
                yield return new WaitForSeconds(0.8f);
                tm.DeathBlastNet.Value = true;
                NetworkHealth.TestForceDeathStyle = NetworkHealth.DeathNormal;   // con su TNT
                v.ApplyDamageServer(999, v.BodyCenter, DamageType.Explosion, v.BodyCenter + Vector2.left);
                NetworkHealth.TestForceDeathStyle = 255;
                tm.EndTurnServerRpc();
                float t0 = Time.unscaledTime;
                while (!DeathReplay.Playing && Time.unscaledTime - t0 < 3f) yield return null;
                float wait = Time.unscaledTime - t0;
                bool played = DeathReplay.Playing;
                StartCoroutine(CountStalls());
                float want = played ? DeathReplay.Length(DeathReplay.LastShown) : 0f;
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Capture("D1_en_pantalla");
                DeathReplay.SaveGifForTest();
                yield return new WaitForSecondsRealtime(1.1f);
                yield return Capture("D2_en_pantalla");
                bool early = false;
                while (DeathReplay.Playing && Time.unscaledTime - t0 < 14f) { if (!tm.InTransition.Value && !tm.GameEnded.Value) early = true; yield return null; }
                countStalls = false;
                float took = Time.unscaledTime - t0 - wait - stalls;   // los parones de las capturas no cuentan (el cómic tampoco los cuenta)
                Check($"En su turno → empieza a los {wait:0.00} s, dura {took:0.0} s (previsto {want:0.0}, parones {stalls:0.0}) y el turno siguiente espera: {!early}",
                      played && wait < 0.5f && !early && Mathf.Abs(took - want) < 0.5f, "Cómic: no encaja con el turno");
                var info = DeathReplay.TestInfo;
                Check($"Al volver del cómic: foto de {info.w}×{info.h}, muertes en espera {info.held}", info.w >= Screen.width && info.held == 0, "Cómic: la foto no va a toda resolución o hay muertes sin enseñar");
                yield return Capture("D4_de_vuelta");
                yield return new WaitForSecondsRealtime(0.35f);
                yield return Capture("D5_revienta");
                t0 = Time.unscaledTime;
                while (tm.InTransition.Value && Time.unscaledTime - t0 < 8f) yield return null;
                Check($"Después empieza el turno siguiente a los {Time.unscaledTime - t0:0.0} s", !tm.InTransition.Value, "Cómic: el turno siguiente no empieza");
                t0 = Time.unscaledTime;
                while (DeathReplay.SavingGif && Time.unscaledTime - t0 < 20f) yield return null;
                string gif = DeathReplay.LastGifPath;
                long size = gif != null && File.Exists(gif) ? new FileInfo(gif).Length : 0;
                if (size > 0) File.Copy(gif, Path.Combine(outDir, "D3_comic.gif"), true);
                Check($"GIF del cómic: {size / 1024} KB", size > 20 * 1024, "Cómic: no se guarda el GIF");
            }
            Log("Golpe de cómic: fin ✓");
        }
    }
}
