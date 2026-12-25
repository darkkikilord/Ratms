using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — ARMAS DE LA MACRO ACTUALIZACIÓN (entrada del dueño + servidor).
    ///  La ficha de cada una (nombre, icono, ayuda, munición) está en
    ///  <see cref="Arsenal050"/>; los proyectiles, en <c>NetworkGadget.Fun.cs</c>;
    ///  los estados de la rata (globo...), en <c>NetworkPlayerMovement.Status.cs</c>.
    /// </summary>
    public partial class NetworkTrenchArsenal
    {
        /// <summary>¿Esta arma nueva la lleva este componente?</summary>
        private static bool HandlesNew(W id) => Arsenal050.IsNew(id) && id != W.Jetpack;   // 0.84: el jetpack va con el movimiento, como la cuerda

        private static Sprite NewHeldSprite(W id) => id switch
        {
            W.Roulette => WeaponArt.Revolver(),
            W.Promise => WeaponArt.Megaphone(),
            W.Budget => WeaponArt.BudgetScissors(),
            W.Fireworks => WeaponArt.Rocket(),
            W.Boomerang => WeaponArt.Boomerang(),
            W.TiedBalloon => WeaponArt.PartyBalloon(),
            W.Fan => WeaponArt.FanIcon(),
            W.Magnet => WeaponArt.MagnetIcon(),
            W.Foam => WeaponArt.FoamCan(),
            W.Glue => WeaponArt.GlueGun(),
            W.Hornets => WeaponArt.HornetNest(),
            W.ShrinkRay => WeaponArt.RayGun(false),
            W.GrowRay => WeaponArt.RayGun(true),
            W.RatCannon => WeaponArt.RatCannonIcon(),
            W.Plunger => WeaponArt.Plunger(),
            W.Limpet => GadgetArt.Limpet(0, false, 0),
            W.MysteryBox => WeaponArt.MysteryBox(),
            W.HeliGrenade or W.HeliGun or W.Moab => WeaponArt.Radio(),
            W.Worm => WeaponArt.WormThumper(),
            W.Vacuum => WeaponArt.Vacuum(), W.Rod => WeaponArt.Rod(),   // 1.0
            _ => null,
        };

        /// <summary>¿Se empuña apuntando (gira con la mira)?</summary>
        private static bool NewHeldAims(W id) => id == W.Roulette || id == W.Fireworks || id == W.Glue || id == W.ShrinkRay || id == W.GrowRay || id == W.Fan
                                                 || id == W.RatCannon || id == W.Plunger || id == W.Vacuum || id == W.Rod;

        /// <summary>Las que se lanzan cargando (parábola de puntos).</summary>
        private static bool NewUsesTrajectory(W id) => id == W.Magnet || id == W.Foam || id == W.Glue || id == W.Hornets || id == W.Limpet || id == W.RatCannon;

        private static NetworkGadget.Kind NewLaunchKind(W id) => id switch
        {
            W.Magnet => NetworkGadget.Kind.Magnet,
            W.Foam => NetworkGadget.Kind.Foam,
            W.Glue => NetworkGadget.Kind.Glue,
            W.Hornets => NetworkGadget.Kind.HornetNest,
            W.Limpet => NetworkGadget.Kind.Limpet,
            _ => NetworkGadget.Kind.Arrow,
        };

        private static float NewLaunchEndTurn(W id) => id switch
        {
            W.Magnet => 9f, W.Foam => 5f, W.Glue => 4f, W.Hornets => 12f, W.Limpet => 4f, _ => 5f,
        };

        // ==============================================================
        //  ENTRADA DEL DUEÑO
        // ==============================================================
        private bool HandleNewInput(W id, bool fireDown, bool fireUp, Vector2 dir, out float endTurnIn)
        {
            endTurnIn = 3f;
            switch (id)
            {
                case W.Swap:
                case W.TiedBalloon:
                {
                    if (!TryClick(out var p)) return false;
                    var target = RatNear(p, 1.3f, id == W.Swap);
                    if (target == null)
                    {
                        WorldDamagePopup.SpawnImpact(p, "¡Haz clic en una rata!", new Color(1f, 0.6f, 0.4f));
                        return false;
                    }
                    if (id == W.Swap) { SwapServerRpc(target.NetworkObjectId); endTurnIn = 2.5f; }
                    else { BalloonServerRpc(target.NetworkObjectId); endTurnIn = 8f; }
                    return true;
                }
                case W.Geyser:
                {
                    if (!TryClick(out var p)) return false;
                    GeyserServerRpc(p);
                    endTurnIn = 5.5f;
                    return true;
                }
                case W.HeliGrenade:
                case W.HeliGun:
                    if (!fireDown) return false;
                    StartHeli((byte)(id == W.HeliGun ? 2 : 1));
                    endTurnIn = HeliSeconds + 3f;   // al irse el helicóptero se acorta
                    return true;
                case W.Moab:
                {
                    if (!TryClick(out var p)) return false;
                    MoabServerRpc(p, movement == null || movement.FacingRight);
                    endTurnIn = 17f;
                    return true;
                }
                case W.Worm:
                    if (!fireDown || movement == null) return false;
                    movement.StartWorm();
                    endTurnIn = NetworkPlayerMovement.WormSeconds + 5f;
                    return true;
                case W.Roulette:
                    if (!fireDown) return false;
                    RouletteServerRpc(dir);
                    endTurnIn = 4f;
                    return true;
                case W.Promise:
                    if (!fireDown) return false;
                    PromiseServerRpc();
                    endTurnIn = 8f;
                    return true;
                case W.Budget:
                    if (!fireDown) return false;
                    BudgetServerRpc();
                    endTurnIn = 3.5f;
                    return true;
                case W.Fireworks:
                    if (!fireDown) return false;
                    FireworksServerRpc(dir);
                    endTurnIn = 7f;
                    return true;
                case W.Boomerang:
                    if (!fireDown) return false;
                    BoomerangServerRpc(dir);
                    endTurnIn = 6f;
                    return true;
                case W.Fan:
                    if (!fireDown) return false;
                    FanServerRpc(dir);
                    endTurnIn = 4f;
                    return true;
                case W.Vacuum:
                    if (!fireDown) return false;
                    VacuumServerRpc(dir); endTurnIn = 5f;
                    return true;
                case W.Rod:
                    if (!fireDown) return false;
                    RodServerRpc(dir); endTurnIn = 5f;
                    return true;
                case W.ShrinkRay:
                case W.GrowRay:
                    if (!fireDown) return false;
                    SizeRayServerRpc(dir, id == W.GrowRay);
                    endTurnIn = 3f;
                    return true;
                case W.Cart:
                    if (!fireDown || movement == null) return false;
                    movement.StartCart();
                    NewFxClientRpcFromOwner(13);
                    endTurnIn = 8f;
                    return true;
                case W.Plunger:
                    if (!fireDown) return false;
                    PlungerServerRpc(dir, plungerStage);
                    if (plungerStage == 0) { plungerStage = 1; return false; }   // falta el otro extremo: no gasta el turno
                    plungerStage = 0;
                    endTurnIn = 3.5f;
                    return true;
                case W.MysteryBox:
                    if (!fireDown) return false;
                    MysteryServerRpc();
                    endTurnIn = 10f;
                    return true;
            }
            return false;
        }

        // ==============================================================
        //  CAÑÓN DE RATA (el dueño se lanza)
        // ==============================================================
        private void FireCannonSelf(Vector2 dir, float force)
        {
            if (movement == null) return;
            CannonFxServerRpc(Hand(dir), dir);
            movement.LaunchCannonball(dir * force * 1.05f);
        }

        [ServerRpc]
        private void CannonFxServerRpc(Vector2 at, Vector2 dir, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            NewFxClientRpc(14, at, dir);
        }

        [ServerRpc]
        private void OwnerFxServerRpc(byte kind, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            NewFxClientRpc(kind, MyBody, Vector2.up);
        }

        private void NewFxClientRpcFromOwner(byte kind) => OwnerFxServerRpc(kind);

        // ==============================================================
        //  DESATASCADOR CON CORREA
        // ==============================================================
        private int plungerStage;                // dueño: 0 = primer extremo, 1 = el otro
        private ulong pendingRat = NetworkTurnManager.NoRat;   // servidor
        private Vector2 pendingAnchor;
        private bool hasPending;

        [ServerRpc]
        private void PlungerServerRpc(Vector2 dir, int stage, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            Vector2 o = Origin(dir);
            ulong rat = NetworkTurnManager.NoRat;
            Vector2 point;
            if (FirstHit(o, dir, 14f, out var h))
            {
                point = h.point;
                var m = h.collider.GetComponentInParent<NetworkPlayerMovement>();
                var mh = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (m != null && mh != null && !mh.IsDead.Value) { rat = m.NetworkObjectId; point = mh.BodyCenter; mh.StickServer(StuckKind.Desatascador, o, 2); }
            }
            else
            {
                NewFxClientRpc(15, o, o + dir * 14f);   // ni rata ni suelo: se pierde
                if (stage == 0) PlungerResetClientRpc(new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } } });
                hasPending = false;
                return;
            }
            NewFxClientRpc(16, o, point);
            if (stage == 0 || !hasPending)
            {
                pendingRat = rat; pendingAnchor = point; hasPending = true;
                return;
            }
            hasPending = false;
            if (rat == pendingRat && rat != NetworkTurnManager.NoRat) return;   // los dos extremos en la misma rata: nada
            NetworkTurnManager.Instance?.AddLeashServer(pendingRat, pendingAnchor, rat, point);
            NewFxClientRpc(17, point, pendingAnchor);
        }

        [ClientRpc]
        private void PlungerResetClientRpc(ClientRpcParams p = default) => plungerStage = 0;

        // ==============================================================
        //  CAJA MISTERIOSA
        // ==============================================================
        /// <summary>Lo que puede tocar en la ruleta (todo lo que se puede disparar a la vez desde el servidor).</summary>
        private static readonly W[] MysteryPool =
        {
            W.Banana, W.Molotov, W.WaterBalloon, W.Fireball, W.Homing, W.Bow, W.Mortar, W.Fireworks, W.Boomerang,
            W.Glue, W.Hornets, W.Sniper, W.Roulette, W.ShrinkRay, W.GrowRay, W.HolyCheese,
        };

        [ServerRpc]
        private void MysteryServerRpc(ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            var pick = MysteryPool[Random.Range(0, MysteryPool.Length)];
            MysteryClientRpc((int)pick);
            StartCoroutine(MysteryRoutine(pick));
        }

        [ClientRpc]
        private void MysteryClientRpc(int weapon) => MysteryRoulette.Show((W)weapon, MysteryPool, 2.4f);

        private IEnumerator MysteryRoutine(W pick)
        {
            yield return new WaitForSeconds(2.7f);
            var all = new List<NetworkPlayerMovement>();
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h != null && m.IsSpawned && !h.IsDead.Value) all.Add(m);
            }
            NewFxClientRpc(18, MyBody, Vector2.up);
            foreach (var m in all)
            {
                var arsenal = m.GetComponent<NetworkTrenchArsenal>();
                if (arsenal == null) continue;
                var target = NearestFoe(m, all);
                arsenal.FireAsMystery(pick, target);
            }
        }

        private static NetworkHealth NearestFoe(NetworkPlayerMovement me, List<NetworkPlayerMovement> all)
        {
            var mh = me.GetComponent<NetworkHealth>();
            NetworkHealth best = null, bestAny = null;
            float bd = float.MaxValue, bdAny = float.MaxValue;
            foreach (var o in all)
            {
                if (o == me) continue;
                var oh = o.GetComponent<NetworkHealth>();
                float d = Vector2.Distance(oh.BodyCenter, mh.BodyCenter);
                if (d < bdAny) { bdAny = d; bestAny = oh; }
                if (o.TeamIndex.Value != me.TeamIndex.Value && d < bd) { bd = d; best = oh; }
            }
            return best != null ? best : bestAny;
        }

        /// <summary>(Servidor) Esta rata dispara el arma de la caja misteriosa contra <paramref name="target"/>.</summary>
        private void FireAsMystery(W w, NetworkHealth target)
        {
            Vector2 me = MyBody;
            Vector2 aim = target != null ? target.BodyCenter : me + new Vector2(movement != null && movement.FacingRight ? 6f : -6f, 0f);
            Vector2 straight = (aim - me).sqrMagnitude > 0.001f ? (aim - me).normalized : Vector2.right;
            Vector2 lob = Ballistic(me + straight * 0.4f, aim, 13f);
            switch (w)
            {
                case W.Banana: SpawnLob(NetworkGadget.Kind.Banana, lob); break;
                case W.Molotov: SpawnLob(NetworkGadget.Kind.Molotov, lob); break;
                case W.WaterBalloon: SpawnLob(NetworkGadget.Kind.WaterBalloon, lob); break;
                case W.Mortar: SpawnLob(NetworkGadget.Kind.MortarShell, lob); break;
                case W.Glue: SpawnLob(NetworkGadget.Kind.Glue, lob); break;
                case W.Hornets: SpawnLob(NetworkGadget.Kind.HornetNest, lob); break;
                case W.HolyCheese: SpawnLob(NetworkGadget.Kind.HolyCheese, lob); break;
                case W.Bow: SpawnLob(NetworkGadget.Kind.Arrow, Ballistic(me + straight * 0.4f, aim, 18f)); break;
                case W.Fireball: { var g = SpawnGadget(NetworkGadget.Kind.Fireball, me + straight * 0.5f); if (g != null) { g.quietSpawn = true; g.ServerInit(straight * 11f); } break; }
                case W.Fireworks: { var g = SpawnGadget(NetworkGadget.Kind.Firework, me + Vector2.up * 0.5f); if (g != null) g.ServerInit((straight + Vector2.up * 1.5f).normalized * 7f); break; }
                case W.Boomerang: { var g = SpawnGadget(NetworkGadget.Kind.Boomerang, me + straight * 0.5f); if (g != null) g.ServerInit(straight * 11.5f); break; }
                case W.Homing: { var g = SpawnGadget(NetworkGadget.Kind.Homing, me + Vector2.up * 0.7f, aim); if (g != null) g.ServerInit(Vector2.up * 4f); break; }
                case W.Sniper:
                case W.Roulette:
                {
                    if (w == W.Roulette && Random.Range(0, 6) == 0 && ownHealth != null)
                    {
                        ownHealth.ApplyDamageServer(45, me, DamageType.Bullet, me + straight * 0.3f);
                        NewFxClientRpc(5, me, straight);
                        break;
                    }
                    Vector2 o = Origin(straight);
                    Vector2 end = o + straight * 45f;
                    bool hitRat = false;
                    if (FirstHit(o, straight, 45f, out var h))
                    {
                        end = h.point;
                        var nh = h.collider.GetComponentInParent<NetworkHealth>();
                        if (nh != null && !nh.IsDead.Value)
                        {
                            hitRat = true;
                            nh.ApplyDamageServer(w == W.Sniper ? sniperDamage : 60, nh.BodyCenter, DamageType.Bullet, o, DamageCause.Franco);
                            nh.ApplyKnockbackClientRpc((straight + Vector2.up * 0.3f).normalized * 7f, 0.4f);
                        }
                        else NetworkDestructibleTerrain.Instance?.ServerCarveAt(h.point, 0.45f);
                    }
                    TracerClientRpc(o, end, hitRat);
                    break;
                }
                case W.ShrinkRay:
                case W.GrowRay:
                {
                    if (target != null)
                    {
                        var tm = target.GetComponent<NetworkPlayerMovement>();
                        if (tm != null) tm.ResizeServer(w == W.GrowRay ? 1.45f : 0.68f);
                        RayFxClientRpc(Origin(straight), target.BodyCenter, w == W.GrowRay, tm != null ? tm.SizeMul.Value : 1f);
                    }
                    break;
                }
            }
        }

        private void SpawnLob(NetworkGadget.Kind kind, Vector2 vel)
        {
            Vector2 dir = vel.sqrMagnitude > 0.01f ? vel.normalized : Vector2.up;
            var g = SpawnGadget(kind, MyBody + dir * 0.45f);
            if (g == null) return;
            g.quietSpawn = true;
            g.ServerInit(vel);
        }

        /// <summary>Velocidad de lanzamiento (a 50°, o lo que haga falta) para caer en <paramref name="to"/>.</summary>
        private static Vector2 Ballistic(Vector2 from, Vector2 to, float maxSpeed)
        {
            float g = Mathf.Abs(Physics2D.gravity.y);
            float dx = to.x - from.x, dy = to.y - from.y;
            float sx = Mathf.Sign(dx == 0f ? 1f : dx);
            dx = Mathf.Abs(dx);
            for (float deg = 50f; deg <= 75f; deg += 5f)
            {
                float a = deg * Mathf.Deg2Rad;
                float denom = 2f * Mathf.Cos(a) * Mathf.Cos(a) * (dx * Mathf.Tan(a) - dy);
                if (denom <= 0.01f) continue;
                float v2 = g * dx * dx / denom;
                if (v2 <= 0f) continue;
                float v = Mathf.Sqrt(v2);
                if (v > maxSpeed) continue;
                return new Vector2(Mathf.Cos(a) * sx, Mathf.Sin(a)) * v;
            }
            return new Vector2(sx * 0.7f, 0.7f).normalized * maxSpeed;
        }

        /// <summary>Clic en el mapa (o el "clic" de la prueba automática).</summary>
        private bool TryClick(out Vector2 p)
        {
            p = default;
            Vector2? t = TestClickTarget;
            TestClickTarget = null;
            if (t == null && (menu == null || !menu.IsVisible) && !WeaponsMenuUI.MouseOverUI && Ratms.UI.ScreenPointer.ClickDown && Camera.main != null)
                t = Camera.main.ScreenToWorldPoint(Ratms.UI.ScreenPointer.Screen);
            if (t == null) return false;
            p = t.Value;
            return true;
        }

        /// <summary>La rata viva más cercana a <paramref name="p"/> (a menos de <paramref name="r"/>).</summary>
        private NetworkPlayerMovement RatNear(Vector2 p, float r, bool notMe)
        {
            NetworkPlayerMovement best = null;
            float bd = r;
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                if (m == null || !m.IsSpawned || (notMe && m == movement)) continue;
                var h = m.GetComponent<NetworkHealth>();
                if (h == null || h.IsDead.Value) continue;
                float d = Vector2.Distance(p, h.BodyCenter);
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }

        private static NetworkPlayerMovement RatById(ulong id)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) || no == null) return null;
            var m = no.GetComponent<NetworkPlayerMovement>();
            var h = m != null ? m.GetComponent<NetworkHealth>() : null;
            return h != null && !h.IsDead.Value ? m : null;
        }

        private Vector2 MyBody => ownHealth != null ? ownHealth.BodyCenter : (Vector2)transform.position;

        // ==============================================================
        //  CAMBIAZO
        // ==============================================================
        [ServerRpc]
        private void SwapServerRpc(ulong targetId, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            var other = RatById(targetId);
            if (other == null || other == movement || movement == null) return;
            Vector2 a = MyBody, b = other.GetComponent<NetworkHealth>().BodyCenter;
            movement.ForceMoveClientRpc(b + Vector2.up * 0.05f);
            other.ForceMoveClientRpc(a + Vector2.up * 0.05f);
            NewFxClientRpc(0, a, b);
        }

        // ==============================================================
        //  GLOBO ATADO
        // ==============================================================
        [ServerRpc]
        private void BalloonServerRpc(ulong targetId, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            var other = RatById(targetId);
            if (other == null) return;
            other.TieBalloonServer(7f);
            NewFxClientRpc(1, other.GetComponent<NetworkHealth>().BodyCenter, Vector2.up);
            FollowRatClientRpc(other.NetworkObjectId, 7f);
        }

        [ClientRpc]
        private void FollowRatClientRpc(ulong ratId, float seconds)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.SpawnManager.SpawnedObjects.TryGetValue(ratId, out var no) || no == null) return;
            CameraFollow.Instance?.FollowTransform(no.transform, seconds);
        }

        // ==============================================================
        //  GÉISER DE CLOACA
        // ==============================================================
        [ServerRpc]
        private void GeyserServerRpc(Vector2 p, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            // Busca el suelo bajo (o sobre) el clic
            Vector2 vent = p;
            if (DestructibleTerrain.IsSolidAtWorld(vent))
            {
                for (int i = 0; i < 160 && DestructibleTerrain.IsSolidAtWorld(vent); i++) vent += Vector2.up * 0.1f;
            }
            else
            {
                int i = 0;
                for (; i < 160 && !DestructibleTerrain.IsSolidAtWorld(vent + Vector2.down * 0.1f); i++) vent += Vector2.down * 0.1f;
                if (i >= 160) return;   // no hay suelo debajo
            }
            StartCoroutine(GeyserRoutine(vent));
        }

        private IEnumerator GeyserRoutine(Vector2 vent)
        {
            NewFxClientRpc(2, vent, Vector2.up);   // rugido y polvo
            yield return new WaitForSeconds(0.7f);
            NetworkDestructibleTerrain.Instance?.ServerDig(vent + Vector2.down * 0.15f, 0.5f);
            NewFxClientRpc(3, vent, Vector2.up);   // ¡FLUSH! (y el chorro que se ve)
            var launched = new HashSet<NetworkHealth>();
            for (float t = 0f; t < 2.4f; t += 0.12f)
            {
                foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
                {
                    var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                    if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                    Vector2 b = h.BodyCenter;
                    if (Mathf.Abs(b.x - vent.x) > 0.9f || b.y < vent.y - 0.4f || b.y > vent.y + 9f) continue;
                    if (launched.Add(h))
                    {
                        h.ApplyDamageServer(10, b, DamageType.Generic, vent);
                        h.ApplyKnockbackClientRpc(new Vector2(Random.Range(-1.5f, 1.5f), 10.5f), 0.6f);
                    }
                    else if (b.y < vent.y + 4.5f) h.PushClientRpc(new Vector2((vent.x - b.x) * 0.6f, 0.55f), 0.3f);   // le mantiene en lo alto del chorro
                }
                // Lo que vuela (granadas, minas...) también sale por los aires
                foreach (var col in Physics2D.OverlapBoxAll(vent + Vector2.up * 4f, new Vector2(1.6f, 8.5f), 0f))
                {
                    var body = col != null ? col.attachedRigidbody : null;
                    if (body == null || body.bodyType != RigidbodyType2D.Dynamic || col.GetComponentInParent<NetworkHealth>() != null) continue;
                    body.linearVelocity = new Vector2(body.linearVelocity.x * 0.8f, Mathf.Max(body.linearVelocity.y, 9f));
                }
                WaterSystem.ServerSpray(vent + Vector2.up * 0.3f, Vector2.up * 12f, 1.1f, 4, 1.8f, dirty: true);
                yield return new WaitForSeconds(0.12f);
            }
        }

        // ==============================================================
        //  RULETA RUSA
        // ==============================================================
        [ServerRpc]
        private void RouletteServerRpc(Vector2 dir, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            StartCoroutine(RouletteRoutine(dir));
        }

        private IEnumerator RouletteRoutine(Vector2 dir)
        {
            NewFxClientRpc(4, MyBody, dir);   // gira el tambor: clic... clic...
            yield return new WaitForSeconds(1.1f);
            if (ownHealth == null || ownHealth.IsDead.Value) yield break;
            if (Random.Range(0, 6) == 0)
            {
                // ¡Por la culata!
                Vector2 b = MyBody;
                ownHealth.ApplyDamageServer(45, b, DamageType.Bullet, b + dir * 0.3f);
                ownHealth.ApplyKnockbackClientRpc((-dir + Vector2.up * 0.6f).normalized * 6f, 0.4f);
                NewFxClientRpc(5, b, dir);
                yield break;
            }
            Vector2 o = Origin(dir);
            Vector2 end = o + dir * 45f;
            bool hitRat = false;
            if (FirstHit(o, dir, 45f, out var h))
            {
                end = h.point;
                var nh = h.collider.GetComponentInParent<NetworkHealth>();
                if (nh != null && !nh.IsDead.Value)
                {
                    hitRat = true;
                    nh.ApplyDamageServer(60, nh.BodyCenter, DamageType.Bullet, o, DamageCause.Franco);
                    nh.ApplyKnockbackClientRpc((dir + Vector2.up * 0.3f).normalized * 9f, 0.45f);
                }
                else NetworkDestructibleTerrain.Instance?.ServerCarveAt(h.point, 0.6f);
            }
            TracerClientRpc(o, end, hitRat);
            NewFxClientRpc(6, o, dir);
        }

        // ==============================================================
        //  PROMESA ELECTORAL
        // ==============================================================
        /// <summary>Excusas de político (casi nunca se cumple). En español: se traducen al mostrarlas.</summary>
        public static readonly string[] PromiseExcuses =
        {
            "Lo haremos la próxima legislatura.",
            "La culpa es del gobierno anterior.",
            "No hay presupuesto, lo siento mucho.",
            "Era una forma de hablar.",
            "Eso lo dijo mi asesor, no yo.",
            "Lo estamos estudiando en comisión.",
            "Dije 'histórico', no 'eficaz'.",
            "Los datos no reflejan la realidad.",
            "Es un bulo de la oposición.",
            "Primero hay que crear una mesa de diálogo.",
        };

        [ServerRpc]
        private void PromiseServerRpc(ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            StartCoroutine(PromiseRoutine());
        }

        private IEnumerator PromiseRoutine()
        {
            var tm = NetworkTurnManager.Instance;
            string me = movement != null ? movement.RatName.Value.ToString() : "?";
            tm?.AnnounceServer(Ratms.UI.Loc.Pack("{0}: ¡PROMETO EL MAYOR ATAQUE DE LA HISTORIA!", me), new Color(1f, 0.85f, 0.4f));
            NewFxClientRpc(7, MyBody, Vector2.up);   // redoble de tambor
            yield return new WaitForSeconds(2.6f);
            if (ownHealth == null || ownHealth.IsDead.Value) yield break;

            if (Random.value < 0.25f)
            {
                // ¡Por una vez la cumple! Meteoritos sobre la rival con más vida.
                NetworkHealth target = null;
                int myTeam = movement != null ? movement.TeamIndex.Value : -1;
                foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
                {
                    var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                    if (h == null || !h.IsSpawned || h.IsDead.Value || m.TeamIndex.Value == myTeam) continue;
                    if (target == null || h.CurrentHealth.Value > target.CurrentHealth.Value) target = h;
                }
                NewFxClientRpc(8, MyBody, Vector2.up);
                if (target != null) StartCoroutine(PromiseStrike(target));
            }
            else NewFxClientRpc(9, MyBody, new Vector2(Random.Range(0, PromiseExcuses.Length), 0f));
        }

        private IEnumerator PromiseStrike(NetworkHealth target)
        {
            var t = FindFirstObjectByType<DestructibleTerrain>();
            float top = t != null ? t.transform.position.y + t.WorldSize.y + 2f : target.BodyCenter.y + 15f;
            for (int i = 0; i < 4; i++)
            {
                if (target == null) yield break;
                Vector2 at = target.BodyCenter;
                var g = SpawnGadget(NetworkGadget.Kind.Meteor, new Vector2(at.x + Random.Range(-0.6f, 0.6f), Mathf.Min(top, at.y + 12f)));
                if (g != null) { if (i > 0) g.quietSpawn = true; g.ServerInit(new Vector2(0f, -9f)); }
                yield return new WaitForSeconds(0.35f);
            }
        }

        // ==============================================================
        //  RECORTE DE PRESUPUESTO
        // ==============================================================
        /// <summary>Lo básico no se recorta (siempre hay con qué pelear).</summary>
        private static bool Untouchable(W w) => w == W.None || w == W.Bat || w == W.Prod || w == W.Rope || w == W.SelectRat;

        [ServerRpc]
        private void BudgetServerRpc(ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            var tm = NetworkTurnManager.Instance;
            if (tm == null || movement == null) return;
            int myTeam = movement.TeamIndex.Value;
            var teamsSeen = new HashSet<int>();
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                int team = m.TeamIndex.Value;
                if (team < 0 || team == myTeam || !teamsSeen.Add(team)) continue;
                var options = new List<W>();
                for (int w = 0; w < WeaponsMenuUI.Count; w++)
                {
                    var id = (W)w;
                    if (Untouchable(id) || !Arsenal050.Ready(id) || tm.AmmoOf(team, id) == 0) continue;
                    options.Add(id);
                }
                if (options.Count == 0) continue;
                var cut = options[Random.Range(0, options.Count)];
                tm.SetAmmoServer(team, cut, 0);
                BudgetCutClientRpc(team, (int)cut);
            }
            tm.AnnounceServer("¡RECORTE DE PRESUPUESTO!\nLos rivales se quedan sin un arma", new Color(1f, 0.75f, 0.35f));
            NewFxClientRpc(10, MyBody, Vector2.up);
        }

        [ClientRpc]
        private void BudgetCutClientRpc(int team, int weapon)
        {
            string name = WeaponsMenuUI.ShortNameEs((W)weapon);
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                if (m == null || m.TeamIndex.Value != team) continue;
                var h = m.GetComponent<NetworkHealth>();
                if (h == null || h.IsDead.Value) continue;
                WorldDamagePopup.SpawnImpact(h.BodyCenter + Vector2.up * 1.1f, Ratms.UI.Loc.Pack("¡Adiós, {0}!", name), new Color(1f, 0.7f, 0.35f));
            }
        }

        // ==============================================================
        //  FUEGOS ARTIFICIALES Y BUMERÁN
        // ==============================================================
        [ServerRpc]
        private void FireworksServerRpc(Vector2 dir, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.up;
            StartCoroutine(FireworkBattery(dir));   // 0.51: una batería de 3 cohetes
        }

        private IEnumerator FireworkBattery(Vector2 dir)
        {
            float[] angles = { 0f, 13f, -13f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vector2 d = (Vector2)(Quaternion.Euler(0f, 0f, angles[i] + Random.Range(-3f, 3f)) * dir);
                var g = SpawnGadget(NetworkGadget.Kind.Firework, Hand(dir));
                if (g != null)
                {
                    g.ServerInit(d * Random.Range(6.4f, 7.6f));
                    g.SetFuseServer(Random.Range(1.0f, 1.55f));
                }
                NewFxClientRpc(11, Hand(dir), d);
                yield return new WaitForSeconds(0.22f);
            }
        }

        [ServerRpc]
        private void BoomerangServerRpc(Vector2 dir, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            var g = SpawnGadget(NetworkGadget.Kind.Boomerang, Hand(dir));
            if (g != null) g.ServerInit(dir * 11.5f);
            NewFxClientRpc(12, Hand(dir), dir);
        }

        // ==============================================================
        //  VENTILADOR
        // ==============================================================
        private const float FanRange = 7.5f, FanTime = 2.2f;

        [ServerRpc]
        private void FanServerRpc(Vector2 dir, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            Vector2 o = Hand(dir);
            FanLocalClientRpc(o, dir);
            StartCoroutine(FanRoutine(o, dir));
        }

        private static bool InCone(Vector2 o, Vector2 dir, Vector2 p, out float k)
        {
            Vector2 d = p - o;
            float dist = d.magnitude;
            k = 0f;
            if (dist > FanRange || dist < 0.05f || Vector2.Dot(d / dist, dir) < 0.78f) return false;
            k = 1f - dist / FanRange;
            return true;
        }

        private IEnumerator FanRoutine(Vector2 o, Vector2 dir)
        {
            for (float t = 0f; t < FanTime; t += 0.1f)
            {
                foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
                {
                    var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                    if (h == null || h == ownHealth || !h.IsSpawned || h.IsDead.Value) continue;
                    if (!InCone(o, dir, h.BodyCenter, out float k)) continue;
                    h.PushClientRpc(dir * 0.75f * (0.35f + k) + Vector2.up * 0.12f, 0.3f);
                }
                foreach (var col in Physics2D.OverlapCircleAll(o, FanRange))
                {
                    var body = col != null ? col.attachedRigidbody : null;
                    if (body == null || body.bodyType != RigidbodyType2D.Dynamic || col.GetComponentInParent<NetworkHealth>() != null) continue;
                    if (!InCone(o, dir, body.position, out float k)) continue;
                    body.AddForce(dir * 0.7f * (0.4f + k) * body.mass, ForceMode2D.Impulse);
                }
                yield return new WaitForSeconds(0.1f);
            }
        }

        [ClientRpc]
        private void FanLocalClientRpc(Vector2 o, Vector2 dir) => StartCoroutine(FanLocal(o, dir));

        /// <summary>(Todos) Lo que solo existe en cada PC (gas, gotas, trozos) y las rachas de viento que se ven.</summary>
        private IEnumerator FanLocal(Vector2 o, Vector2 dir)
        {
            Sfx.Play(Sfx.Id.Whoosh, 1f);
            WeaponFeel.Gale(movement, o, dir, FanRange, FanTime);   // 0.99.22: aspas girando y ratas inclinadas
            for (float t = 0f; t < FanTime; t += 0.05f)
            {
                if (((int)(t * 20f)) % 2 == 0)
                {
                    GasSystem.Blow(o, dir, FanRange, 1.2f);
                    WaterSystem.Blow(o, dir, FanRange, 1.4f);
                    BodyParts.Blow(o, dir, FanRange, 1.6f);
                }
                for (int k = 0; k < 2; k++) WindStreak.Spawn(o + new Vector2(-dir.y, dir.x) * Random.Range(-1f, 1f) + dir * Random.Range(0.2f, 3f), dir);
                Fx.Gust(o, dir, FanRange);   // 0.99.22
                if (((int)(t * 20f)) % 6 == 0) { Sfx.Play(Sfx.Id.Whoosh, 0.35f, 0.2f); Ratms.World.LivingGround.Puff(o + dir * 2f, dir, 4f, 1f); CameraFollow.Instance?.Shake(0.03f, 0.2f); }
                yield return new WaitForSeconds(0.05f);
            }
        }

        // ==============================================================
        //  RAYOS ENCOGEDOR Y AGRANDADOR
        // ==============================================================
        [ServerRpc]
        private void SizeRayServerRpc(Vector2 dir, bool grow, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            Vector2 o = Origin(dir);
            Vector2 end = o + dir * 30f;
            float size = 0f;
            if (FirstHit(o, dir, 30f, out var h))
            {
                end = h.point;
                var m = h.collider.GetComponentInParent<NetworkPlayerMovement>();
                var nh = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (m != null && nh != null && !nh.IsDead.Value)
                {
                    m.ResizeServer(grow ? 1.45f : 0.68f);
                    size = m.SizeMul.Value;
                    end = nh.BodyCenter;
                }
            }
            RayFxClientRpc(o, end, grow, size);
        }

        [ClientRpc]
        private void RayFxClientRpc(Vector2 from, Vector2 to, bool grow, float size)
        {
            Color c = grow ? new Color(0.45f, 1f, 0.45f, 1f) : new Color(1f, 0.5f, 0.85f, 1f);
            var go = new GameObject("Rayo");
            var lr = go.AddComponent<LineRenderer>();
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startWidth = 0.09f; lr.endWidth = 0.05f;
            lr.startColor = c; lr.endColor = new Color(c.r, c.g, c.b, 0.6f);
            int n = 14;
            lr.positionCount = n;
            Vector2 d = to - from, perp = new Vector2(-d.y, d.x).normalized;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float wob = (i == 0 || i == n - 1) ? 0f : Mathf.Sin(t * 40f + Time.time * 30f) * 0.12f;
                lr.SetPosition(i, from + d * t + perp * wob);
            }
            lr.sortingOrder = 300;
            Destroy(go, 0.35f);
            Sfx.Play(Sfx.Id.Teleport, 0.8f, 0.15f);
            Fx.Sparks(to, 14, c, 1.5f, 4f);
            if (size > 0f)
            {
                string txt = size >= 1.8f ? "¡GIGANTE!" : size <= 0.5f ? "¡CHIQUITINA!" : grow ? "¡CRECE!" : "¡ENCOGE!";
                WorldDamagePopup.SpawnImpact(to + Vector2.up * (0.6f + size * 0.6f), txt, c);
                Sfx.Play(grow ? Sfx.Id.Choir : Sfx.Id.Squeak, 0.5f, 0.2f);
            }
        }

        // ==============================================================
        //  EFECTOS (todos)
        // ==============================================================
        [ClientRpc]
        private void NewFxClientRpc(byte kind, Vector2 a, Vector2 b)
        {
            var cam = CameraFollow.Instance;
            switch (kind)
            {
                case 0:   // cambiazo
                    Sfx.Play(Sfx.Id.Teleport, 1f);
                    Fx.Sparks(a, 18, new Color(1f, 0.5f, 0.4f, 1f), 1f, 3.5f);
                    Fx.Sparks(b, 18, new Color(0.45f, 0.7f, 1f, 1f), 1f, 3.5f);
                    WorldDamagePopup.SpawnImpact(Vector2.Lerp(a, b, 0.5f) + Vector2.up * 0.8f, "¡CAMBIAZO!", new Color(1f, 0.85f, 0.5f));
                    break;
                case 1:   // globo atado
                    Sfx.Play(Sfx.Id.Squeak, 0.6f, 0.2f);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.2f, "¡ARRIBA!", new Color(1f, 0.55f, 0.55f));
                    break;
                case 2:   // géiser: ruge la tubería
                    Sfx.Play(Sfx.Id.Rumble, 0.9f);
                    Fx.Dust(a, Vector2.up, 8);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 0.6f, "¡BLUB, BLUB!", new Color(0.75f, 0.65f, 0.4f));
                    cam?.Shake(0.2f, 0.6f);
                    cam?.FocusOnImpact(a + Vector2.up * 2f, 3f);
                    break;
                case 3:   // ¡FLUSH!
                    Sfx.Play(Sfx.Id.Splash, 1f);
                    Sfx.Play(Sfx.Id.Whoosh, 0.8f);
                    Fx.Splash(a);
                    StartCoroutine(GeyserLook(a, 2.4f));
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.6f, "¡FLUSH!", new Color(0.75f, 0.65f, 0.4f));
                    cam?.Shake(0.3f, 0.5f);
                    break;
                case 4:   // ruleta: gira el tambor
                    Sfx.Play(Sfx.Id.Click, 1f);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.1f, "*clic*… *clic*…", new Color(0.85f, 0.85f, 0.85f));
                    StartCoroutine(Clicks());
                    break;
                case 5:   // ¡por la culata!
                    Sfx.Play(Sfx.Id.SniperShot, 1f);
                    Fx.MuzzleFlash(a, -b); WeaponFeel.Shot(a, -b, W.Roulette);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.3f, "¡POR LA CULATA!", new Color(1f, 0.35f, 0.3f));
                    cam?.Shake(0.4f, 0.4f);
                    break;
                case 6:   // ¡BANG!
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 0.8f, "¡BANG!", new Color(1f, 0.85f, 0.4f));
                    cam?.Shake(0.35f, 0.3f);
                    break;
                case 7:   // promesa: redoble
                    Sfx.Play(Sfx.Id.Drumroll, 0.9f);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.3f, "¡SE VIENE!", new Color(1f, 0.85f, 0.4f));
                    break;
                case 8:   // ¡promesa cumplida!
                    Sfx.Play(Sfx.Id.Choir, 0.8f);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.4f, "¡PROMESA CUMPLIDA! (por una vez)", new Color(0.6f, 1f, 0.5f));
                    break;
                case 9:   // excusa
                {
                    Sfx.Play(Sfx.Id.SadTrombone, 0.8f);
                    int i = Mathf.Clamp(Mathf.RoundToInt(b.x), 0, PromiseExcuses.Length - 1);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.4f, "PROMESA INCUMPLIDA", new Color(0.85f, 0.85f, 0.75f));
                    SpeechBubbles.Say(transform, Ratms.UI.Loc.T(PromiseExcuses[i]), 3.5f);
                    break;
                }
                case 10:  // tijeretazo
                    Sfx.Play(Sfx.Id.Swish, 1f);
                    Sfx.Play(Sfx.Id.Ding, 0.5f);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.2f, "¡TIJERETAZO!", new Color(1f, 0.75f, 0.35f));
                    break;
                case 11:  // cohete
                    Sfx.Play(Sfx.Id.Whistle, 0.8f);
                    Fx.MuzzleFlash(a, b);
                    break;
                case 12:  // bumerán
                    Sfx.Play(Sfx.Id.Swish, 1f, 0.1f);
                    break;
                case 13:  // carrito
                    Sfx.Play(Sfx.Id.Rumble, 0.6f);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1f, "¡A LA CARGA!", new Color(1f, 0.85f, 0.5f));
                    break;
                case 14:  // cañonazo de rata
                    Sfx.Play(Sfx.Id.BigExplosion, 0.7f);
                    Fx.MuzzleFlash(a, b);
                    Fx.Dust(a, b, 10);
                    WeaponFeel.Shot(a, b, W.RatCannon);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 0.8f, "¡FUEGO!", new Color(1f, 0.6f, 0.3f));
                    cam?.Shake(0.4f, 0.4f);
                    break;
                case 15:  // desatascador perdido
                case 16:  // ventosa que vuela y se pega
                {
                    Sfx.Play(kind == 15 ? Sfx.Id.Swish : Sfx.Id.Squelch, 0.8f, 0.1f);
                    var go = new GameObject("Tiro");
                    var lr = go.AddComponent<LineRenderer>();
                    lr.material = new Material(Shader.Find("Sprites/Default"));
                    lr.startWidth = lr.endWidth = 0.05f;
                    lr.startColor = lr.endColor = new Color(0.55f, 0.38f, 0.22f, 0.9f);
                    lr.positionCount = 2; lr.SetPosition(0, a); lr.SetPosition(1, b);
                    lr.sortingOrder = 300;
                    Destroy(go, 0.25f);
                    if (kind == 16) WorldDamagePopup.SpawnImpact(b + Vector2.up * 0.6f, "¡CHUPP!", new Color(1f, 0.5f, 0.45f));
                    break;
                }
                case 17:  // correa puesta
                    Sfx.Play(Sfx.Id.Twang, 1f);
                    WorldDamagePopup.SpawnImpact(Vector2.Lerp(a, b, 0.5f) + Vector2.up * 0.8f, "¡ATADAS!", new Color(0.9f, 0.75f, 0.5f));
                    break;
                case 19:  // 0.99.6: por radio
                    Sfx.Play(Sfx.Id.Beep, 0.8f);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.2f, "¡AQUÍ RATA-1, MANDAD EL PÁJARO!", new Color(0.7f, 1f, 0.6f));
                    break;
                case 18:  // ¡todas a la vez!
                    Sfx.Play(Sfx.Id.Choir, 0.6f);
                    WorldDamagePopup.SpawnImpact(a + Vector2.up * 1.6f, "¡TODAS A LA VEZ!", new Color(1f, 0.75f, 1f));
                    cam?.ToggleOverview();
                    break;
            }
        }

        /// <summary>0.99.6: la columna de agua: sube, aguanta y se viene abajo.</summary>
        public static IEnumerator GeyserLook(Vector2 vent, float seconds)
        {
            Distortion.Shockwave(vent, 2.4f, 0.7f);
            float next = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (t >= next)
                {
                    next += 0.028f;
                    Fx.GeyserJet(vent, Mathf.Clamp01(0.25f + t * 3f) * Mathf.Clamp01((seconds - t) * 1.6f + 0.15f));
                }
                Distortion.Heat(vent + Vector2.up * 3f, 1.4f, 0.4f);
                yield return null;
            }
        }

        private IEnumerator Clicks()
        {
            for (int i = 0; i < 2; i++)
            {
                yield return new WaitForSeconds(0.35f);
                Sfx.Play(Sfx.Id.Click, 0.9f, 0.1f);
            }
        }

        // ==============================================================
        //  AYUDAS VISUALES DEL DUEÑO (0.50)
        // ==============================================================
        private void NewLateUpdate(bool mine, W id)
        {
            HeliLateUpdate(mine);   // 0.99.6
            // Si cambias de arma con medio desatascador puesto, se olvida.
            if (IsOwner && id != W.Plunger && plungerStage != 0) plungerStage = 0;
        }
    }
}
