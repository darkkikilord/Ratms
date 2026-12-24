using System;
using System.Collections;
using Ratms.Networking;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Testing
{
    /// <summary>
    ///  Prueba de la 0.41: papel "water" (<c>tools\autotest.ps1 -Role water</c>).
    ///  Pistola de agua (empuja), globo de agua (empuja y ahoga), TNT al
    ///  morir (la diana revienta y daña a la de al lado), ratas que se
    ///  atraviesan y una rata en agua poco honda que ahora SÍ se ahoga.
    ///  Usa el "campo de tiro" de la prueba de trinchera.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunWater(NetworkPlayerMovement rat, NetworkTurnManager tm, WeaponsMenuUI weapons,
                                     Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana,
                                     Action<WeaponsMenuUI.WeaponId> select)
        {
            Log("Papel: AGUA, TNT AL MORIR Y RATAS QUE SE ATRAVIESAN (0.41)");
            int team = rat.TeamIndex.Value;
            tm.TestGiveAmmo(team, WeaponsMenuUI.WeaponId.WaterGun, 9);
            tm.TestGiveAmmo(team, WeaponsMenuUI.WeaponId.WaterBalloon, 9);
            int Hp() { var d = diana(); return d != null ? d.CurrentHealth.Value : 0; }
            float side() => rat.FacingRight ? 1f : -1f;

            // ---- W00: arsenal y pistola en la mano ----
            yield return prepare("mano", 0f);
            select(WeaponsMenuUI.WeaponId.WaterGun);
            rat.TestSetAim(10f);
            yield return new WaitForSeconds(0.4f);
            yield return CloseupWithColliders(rat, "W00a_mano_pistola_agua", 1.2f, overlay: false);
            select(WeaponsMenuUI.WeaponId.None);
            weapons.SetVisible(true);
            yield return new WaitForSeconds(0.4f);
            yield return Capture("W00b_arsenal_agua");
            weapons.SetVisible(false);

            // ---- W01: pistola de agua → empuja ----
            Log("---- Pistola de agua ----");
            yield return prepare("pistola de agua", 3.2f);
            if (diana() == null) { Finish("No se pudo crear la diana"); yield break; }
            select(WeaponsMenuUI.WeaponId.WaterGun);
            AimAt(rat, diana().BodyCenter);
            yield return new WaitForSeconds(0.4f);
            float x0 = diana().BodyCenter.x;
            rat.TestPressFire();
            yield return new WaitForSeconds(1.1f);
            yield return Capture("W01a_chorro");
            yield return new WaitForSeconds(1.2f);
            rat.TestReleaseFire();
            yield return new WaitForSeconds(1.2f);
            float moved = diana() != null ? (diana().BodyCenter.x - x0) * side() : 0f;
            Check($"Pistola de agua → la diana se aleja {moved:0.00} u · gotas vivas {WaterSystem.ActiveCount}", moved > 0.4f, "Pistola de agua: no empuja a la diana");

            // ---- W02: globo de agua → empuja y ahoga ----
            Log("---- Globo de agua ----");
            yield return prepare("globo de agua", 4f);
            int h0 = Hp();
            x0 = diana().BodyCenter.x;
            select(WeaponsMenuUI.WeaponId.WaterBalloon);
            AimAt(rat, diana().BodyCenter + Vector2.up * 1.0f);
            yield return new WaitForSeconds(0.3f);
            rat.TestPressFire();
            yield return new WaitForSeconds(0.4f);
            rat.TestReleaseFire();
            float t0 = Time.time;
            yield return WaitFor(() => WaterSystem.ActiveCount > 10 || Time.time - t0 > 4f, 5f, "que reviente el globo", fatal: false);
            yield return new WaitForSeconds(0.25f);
            yield return Capture("W02a_globo_revienta");
            yield return new WaitForSeconds(2.5f);
            float moved2 = diana() != null ? Mathf.Abs(diana().BodyCenter.x - x0) : 0f;
            Check($"Globo de agua → la diana pierde {h0 - Hp()} (ahogo) y se mueve {moved2:0.00} u", h0 - Hp() > 0, "Globo de agua: no ahoga a la diana");

            // ---- W03: las ratas chocan, pero la quieta no se deja empujar (0.42) ----
            Log("---- Ratas que chocan sin empujarse ----");
            yield return prepare("chocar", 0.9f);
            var dm = diana();
            if (dm != null)
            {
                yield return new WaitForSeconds(0.8f);   // que la diana se asiente
                float dx0 = dm.BodyCenter.x, rx0 = rat.GetComponent<NetworkHealth>().BodyCenter.x;
                rat.TestInputX = side();
                yield return new WaitForSeconds(0.7f);
                yield return Capture("W03_chocando");
                yield return new WaitForSeconds(0.8f);
                rat.TestInputX = 0f;
                yield return new WaitForSeconds(0.3f);
                rat.TestInputX = null;
                float dummyMoved = Mathf.Abs(dm.BodyCenter.x - dx0);
                float ratWent = (rat.GetComponent<NetworkHealth>().BodyCenter.x - rx0) * side();
                float gap = (dm.BodyCenter.x - rat.GetComponent<NetworkHealth>().BodyCenter.x) * side();
                var dmv = dm.GetComponent<NetworkPlayerMovement>();
                Check($"Chocar → la rata avanza {ratWent:0.00} u, se queda delante de la diana (hueco {gap:0.00} u) y la diana se mueve {dummyMoved:0.00} u · clavada: {(dmv != null && dmv.IsPinned)}",
                      dummyMoved < 0.15f && (gap > 0.05f || Mathf.Abs(dm.BodyCenter.y - rat.GetComponent<NetworkHealth>().BodyCenter.y) > 0.4f),
                      "Las ratas se atraviesan o la del turno sigue empujando a la quieta");
            }

            // ---- W04: TNT al morir ----
            Log("---- TNT al morir ----");
            yield return prepare("tnt", 3.6f);
            var victim = diana();
            NetworkHealth neighbour = null;
            if (victim != null)
            {
                var nb = SpawnDummy(victim.BodyCenter + new Vector2(side() * 1.0f, 0.4f));
                neighbour = nb != null ? nb.GetComponent<NetworkHealth>() : null;
                yield return new WaitForSeconds(1.2f);
                int n0 = neighbour != null ? neighbour.CurrentHealth.Value : 0;
                Check($"TNT al morir → regla en red: {tm.DeathBlastNet.Value}", tm.DeathBlastNet.Value, "TNT al morir: la regla no llega encendida");
                // La forma de morir se sortea, y solo la muerte normal saca el detonador: aquí la fijamos.
                NetworkHealth.TestForceDeathStyle = NetworkHealth.DeathNormal;
                victim.ApplyDamageServer(9999, victim.BodyCenter, DamageType.Explosion, victim.BodyCenter + Vector2.up);
                NetworkHealth.TestForceDeathStyle = 255;
                yield return new WaitForSeconds(0.25f);
                bool pending = tm.DeathBlastsPending;
                yield return new WaitForSeconds(0.75f);
                yield return Capture("W04a_tnt_detonador");
                yield return new WaitForSeconds(DeathBomb.Fuse - 0.9f);
                yield return Capture("W04b_tnt_bum");
                yield return WaitFor(() => !tm.DeathBlastsPending, 8f, "que reviente la TNT", fatal: false);   // con el cómic delante, tarda más o menos según cuál toque
                yield return new WaitForSeconds(0.4f);
                int lost = neighbour != null ? n0 - neighbour.CurrentHealth.Value : 0;
                Check($"TNT al morir → pendiente tras morir: {pending} · la vecina pierde {lost}", pending && lost > 0 && !tm.DeathBlastsPending,
                      "TNT al morir: no explota o no daña a la de al lado");
                if (neighbour != null && neighbour.IsSpawned && !neighbour.IsDead.Value) neighbour.GetComponent<NetworkObject>().Despawn(true);

                // ---- W06: A PEDAZOS (0.42): los trozos de la que revienta se quedan en el suelo ----
                Log("---- Despiece ----");
                int flying = BodyParts.ActiveCount;
                if (CameraFollow.Instance != null) CameraFollow.Instance.FocusOnImpact(victim.BodyCenter, 3f);
                yield return new WaitForSeconds(3f);
                yield return CloseupWithColliders(rat, "W06_trozos_en_suelo", 3f, overlay: false);
                int resting = BodyParts.RestingCount;
                Check($"Despiece → trozos de rata: {flying} · quietos en el suelo a los 3 s: {resting}", flying >= 5 && resting >= 3,
                      "Despiece: la rata no suelta sus trozos o no se quedan en el suelo");
            }

            // ---- W07: mutilación → la pata de verdad cae al suelo ----
            Log("---- Pata arrancada ----");
            yield return prepare("pata", 2.2f);
            var cojo = diana();
            if (cojo != null)
            {
                int Loose() => BodyParts.ActiveCount + (NetworkTurnManager.Instance != null ? NetworkTurnManager.Instance.LimbCount : 0);   // 0.99.12: las que se pueden coser van aparte
                int before = Loose();
                cojo.InjureServer(NetworkHealth.ZoneLegs);
                yield return new WaitForSeconds(0.5f);
                yield return Capture("W07a_pata_volando");
                yield return new WaitForSeconds(2f);
                yield return CloseupWithColliders(rat, "W07b_pata_en_suelo", 3f, overlay: false);
                Check($"Pata arrancada → trozos nuevos: {Loose() - before}", Loose() - before >= 1,
                      "Mutilación: la pata no aparece en el suelo");
            }

            // ---- W05: agua poco honda (antes se quedaban de pie sin morir) ----
            Log("---- Agua poco honda ----");
            var sea = FindFirstObjectByType<WaterDeathZone>();
            var terrain = FindFirstObjectByType<DestructibleTerrain>();
            if (sea != null && terrain != null)
            {
                float x = terrain.transform.position.x + 2.5f;
                float s = sea.SurfaceY;
                // Repisa con el suelo 0,3 u BAJO el agua y aire encima.
                DestructibleTerrain.TestFillRectWorld(new Vector2(x - 1.3f, s - 1.6f), new Vector2(x + 1.3f, s - 0.3f), new Color32(120, 84, 50, 255));
                DestructibleTerrain.TestFillRectWorld(new Vector2(x - 1.3f, s - 0.27f), new Vector2(x + 1.3f, s + 4f), new Color32(0, 0, 0, 0));
                yield return new WaitForSeconds(0.3f);
                var wet = SpawnDummy(new Vector2(x, s + 1.4f));
                var wh = wet != null ? wet.GetComponent<NetworkHealth>() : null;
                if (CameraFollow.Instance != null) CameraFollow.Instance.FocusOnImpact(new Vector3(x, s + 0.5f, 0f), 3f);
                float tw = Time.time;
                yield return WaitFor(() => wh == null || wh.IsDead.Value || Time.time - tw > 4f, 5f, "que la diana se moje", fatal: false);
                yield return Capture("W05_agua_poco_honda");
                bool died = wh == null || wh.IsDead.Value;
                Check($"Agua poco honda (suelo 0,3 u bajo la superficie) → se ahoga: {died}", died, "Agua poco honda: la rata se queda de pie en el agua sin morir");
            }
            else Problem("No encuentro el agua o el terreno para la prueba del agua poco honda");
        }
    }
}
