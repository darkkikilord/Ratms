using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ratms.Networking;
using Ratms.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.97 — Papel "showtime" (<c>tools\autotest.ps1 -Role showtime</c>): partida
    ///  local de 2 equipos × 4 ratas. Comprueba el narrador (doble muerte, racha,
    ///  fin de racha), la cámara de muerte, el kill feed, el pantallazo de los golpes
    ///  y el castigo del que pierde (para la revancha).
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunShowtime()
        {
            Log("Papel: ESPECTÁCULO (narrador, kill feed, rachas, castigos)");
            MatchRules.OverrideLocalTeams = 2;
            MatchRules.OverrideRatsPerTeam = 4;   // 2 en la doble muerte, 1 en la racha y aún queda una
            MatchRules.OverrideTurnSeconds = 90;
            MatchRules.OverrideSuddenDeathSeconds = 0f;
            MatchRules.OverrideWeather = Weather.Despejado;
            MatchRules.OverrideBarrels = 0;
            MatchRules.OverrideCrateChance = 0f;
            MatchRules.OverrideDeathBlast = false;
            MatchRules.Game = GameMode.Normal;
            MatchRules.Punish = true;
            Showtime.NarratorOn = true;
            NetworkTurnManager.TestClearRematchPunish();

            Ratms.UI.MainMenuController mm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && (mm = FindFirstObjectByType<Ratms.UI.MainMenuController>()) != null, 30f, "el menú");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);
            mm.OnPlay();
            yield return new WaitForSeconds(0.4f);
            mm.StartLocalMatch();
            NetworkTurnManager tm = null;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == gameScene && (tm = NetworkTurnManager.Instance) != null && tm.CurrentRatId.Value != ulong.MaxValue && !tm.InTransition.Value, 40f, "el primer turno");
            if (finished) yield break;
            yield return new WaitForSeconds(1f);

            var A = tm.CurrentRat;
            int myTeam = A.TeamIndex.Value;
            List<NetworkPlayerMovement> Enemies() => NetworkPlayerMovement.All.Where(m => m != null && m.TeamIndex.Value != myTeam && m.Health != null && !m.Health.IsDead.Value && !m.IsTestDummy).ToList();

            // ---- Doble muerte en el turno de A ----
            int cams0 = Showtime.DeathCams;
            var en = Enemies();
            Check($"Showtime → hay {en.Count} enemigas", en.Count >= 3, "Showtime: no hay 3 ratas enemigas");
            en[0].Health.ApplyDamageServer(9999, en[0].Health.BodyCenter, DamageType.Explosion);
            yield return new WaitForSeconds(0.3f);
            en[1].Health.ApplyDamageServer(9999, en[1].Health.BodyCenter, DamageType.Explosion);
            yield return new WaitForSeconds(0.6f);
            Check($"Narrador → doble muerte (cartel: \"{Showtime.LastBanner}\")", Showtime.LastBanner != null && (Showtime.LastBanner.Contains("DOBLE") || Showtime.LastBanner.Contains("DOS DE") || Showtime.LastBanner.Contains("DOBLETE")), "Narrador: no anuncia la doble muerte");
            Check($"Narrador → el presentador habla (\"{RatVoice.LastAnnounce}\")", RatVoice.LastAnnounce == Showtime.LastBanner, "Narrador: el cartel no va con voz");
            Check("Cámara de muerte → se va a la víctima en la doble muerte", Showtime.DeathCams > cams0, "Cámara de muerte: no salta en la doble muerte");
            var feed = Showtime.FeedTexts.ToList();
            Check($"Kill feed → {feed.Count} líneas (\"{(feed.Count > 0 ? feed[0] : "")}\")", feed.Count >= 2 && feed[0].Contains(A.RatName.Value.ToString()), "Kill feed: no salen las muertes o no dice quién mató");
            yield return Capture("S00_doble_muerte");

            // ---- Pantallazo de golpe gordo ----
            var victimHit = NetworkPlayerMovement.All.FirstOrDefault(m => m != null && m.TeamIndex.Value == myTeam && m != A && !m.Health.IsDead.Value);
            if (victimHit != null)
            {
                victimHit.Health.ApplyDamageServer(70, victimHit.Health.BodyCenter, DamageType.Explosion);
                yield return new WaitForSeconds(0.15f);
                Check($"Golpes → pantallazo blanco con 70 de daño ({Showtime.LastHitFlash:0.00})", Showtime.LastHitFlash > 0.15f, "Golpes: no hay pantallazo con un golpe fuerte");
            }

            // ---- Racha: A vuelve a matar en su siguiente turno ----
            ulong aId = A.NetworkObjectId;
            for (int guard = 0; guard < 12; guard++)
            {
                ulong cur = tm.CurrentRatId.Value;
                tm.TurnTimeRemaining.Value = 0.05f;
                yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRatId.Value != ulong.MaxValue && tm.CurrentRatId.Value != cur, 25f, "el turno siguiente");
                if (finished) yield break;
                if (tm.CurrentRatId.Value == aId) break;
            }
            Check("Racha → A vuelve a tener turno", tm.CurrentRatId.Value == aId, "Racha: no vuelve el turno de la rata A");
            var e2 = Enemies();
            if (e2.Count > 0) e2[0].Health.ApplyDamageServer(9999, e2[0].Health.BodyCenter, DamageType.Water);
            yield return new WaitForSeconds(0.5f);
            ulong curA = tm.CurrentRatId.Value;
            tm.TurnTimeRemaining.Value = 0.05f;
            yield return WaitFor(() => tm.CurrentRatId.Value != curA, 25f, "que acabe el turno de A");
            // La cuenta del turno se cierra cuando empieza el siguiente
            yield return WaitFor(() => !tm.InTransition.Value && tm.CurrentRatId.Value != ulong.MaxValue, 25f, "el turno siguiente");
            yield return new WaitForSeconds(0.3f);
            Check("Racha → dos turnos seguidos matando: A está en racha", Showtime.IsOnFire(aId), "Racha: A no se pone en racha tras matar en dos turnos suyos");
            if (!Showtime.IsOnFire(aId)) Log($"   ↳ A={aId} · " + string.Join(" | ", Showtime.TestTrace));
            yield return new WaitForSeconds(2.5f);
            yield return Capture("S01_racha_kill_feed");
            if (A != null && A.Health != null && !A.Health.IsDead.Value)
            {
                A.Health.ApplyDamageServer(5, A.Health.BodyCenter, DamageType.Generic);
                yield return new WaitForSeconds(0.3f);
                Check("Racha → al hacerle daño se le apaga", !Showtime.IsOnFire(aId), "Racha: no se apaga al recibir daño");
            }

            // ---- Castigo: el otro equipo pierde su última rata (fin de partida → para la revancha) ----
            yield return WaitFor(() => !tm.InTransition.Value, 25f, "que acabe la transición");
            foreach (var m in Enemies()) m.Health.ApplyDamageServer(9999, m.Health.BodyCenter, DamageType.Explosion);
            yield return WaitFor(() => tm.PunishPending || tm.GameEnded.Value, 20f, "el castigo");
            if (finished) yield break;
            yield return new WaitForSeconds(1.5f);
            Check("Castigo → el que pierde elige (para la revancha)", tm.PunishPending && tm.PunishForRematch.Value, "Castigo: al perder no sale la elección de castigo");
            Check("Castigo → le sale la ventana con las tres cartas", PunishPicker.Showing, "Castigo: no se ve la ventana del castigo");
            yield return Capture("S02_castigo");
            var card = NetworkTurnManager.OfferCard(tm.PunishOffer.Value, 1);
            tm.ChoosePunishServerRpc((byte)card);
            yield return new WaitForSeconds(0.5f);
            Check($"Castigo → elegido \"{Chaos.NameEs(card)}\" para la revancha", !tm.PunishPending && NetworkTurnManager.TestRematchPunish == card, "Castigo: la carta elegida no queda guardada para la revancha");
            NetworkTurnManager.TestClearRematchPunish();
            Finish(problems.Count == 0 ? null : $"{problems.Count} comprobaciones del espectáculo fallan");
        }
    }
}
