using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — PROYECTILES DE LA MACRO ACTUALIZACIÓN (mismo prefab Gadget.network,
    ///  otro <see cref="Kind"/>). Como el resto: el servidor simula y decide; los
    ///  demás PCs solo dibujan.
    ///
    ///   · Firework     — cohete que sube haciendo eses y revienta en estrellas.
    ///   · FireworkStar — estrella de colores que cae y estalla al tocar algo.
    ///   · Boomerang    — va, golpea, vuelve (y te da si no te apartas).
    /// </summary>
    public partial class NetworkGadget
    {
        // ---------- Servidor ----------
        private Vector2 funDir;
        private Vector2 throwOrigin;
        private bool funInit, returning;
        private readonly HashSet<NetworkHealth> funHit = new();

        /// <summary>Colores de las estrellas (se elige por el id: igual en todos los PCs).</summary>
        private static readonly Color[] StarColors =
        {
            new Color(1f, 0.35f, 0.3f), new Color(0.35f, 0.85f, 1f), new Color(0.45f, 1f, 0.4f),
            new Color(1f, 0.9f, 0.3f), new Color(1f, 0.45f, 0.95f), new Color(1f, 0.65f, 0.2f), new Color(0.75f, 0.55f, 1f),
        };

        private Color StarColor => StarColors[(int)(NetworkObjectId % (ulong)StarColors.Length)];

        /// <summary>0.51 (Servidor) Cambia la mecha (cada cohete de la batería revienta a una altura).</summary>
        public void SetFuseServer(float seconds) { if (IsServer) fuseNet.Value = seconds; }

        private static float FunFuse(Kind k) => k switch
        {
            Kind.Firework => 1.25f,
            Kind.FireworkStar => 1.6f,
            Kind.Boomerang => 5.5f,
            Kind.Magnet => 7.5f,
            Kind.Foam => 3f,
            Kind.Glue => 6f,
            Kind.HornetNest => 2.5f,
            Kind.Swarm => 10f,
            Kind.HeliGrenade => 2.4f,
            _ => 0f,
        };

        private PhysicsMaterial2D FunPhysics(Kind k)
        {
            switch (k)
            {
                case Kind.Firework:
                    rb.gravityScale = 0.12f;
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                    return new PhysicsMaterial2D("Cohete") { friction = 0f, bounciness = 0f };
                case Kind.FireworkStar:
                    rb.gravityScale = 0.45f;
                    rb.mass = 0.3f;
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                    return new PhysicsMaterial2D("Estrella") { friction = 0f, bounciness = 0f };
                case Kind.Boomerang:
                    // Lo mueve el servidor a mano (cinemático): así vuelve sin que la física lo frene.
                    rb.bodyType = RigidbodyType2D.Kinematic;
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                    if (myCols != null) foreach (var c in myCols) c.isTrigger = true;
                    return new PhysicsMaterial2D("Bumeran") { friction = 0f, bounciness = 0f };
                case Kind.Magnet:
                    return new PhysicsMaterial2D("Iman") { friction = 1f, bounciness = 0.1f };
                case Kind.Foam:
                case Kind.Glue:
                    return new PhysicsMaterial2D("Pringue") { friction = 1f, bounciness = 0f };
                case Kind.HeliGrenade:
                    return new PhysicsMaterial2D("GranadaAerea") { friction = 0.95f, bounciness = 0.18f };
                case Kind.HornetNest:
                    return new PhysicsMaterial2D("Avispero") { friction = 0.5f, bounciness = 0.2f };
                case Kind.Limpet:
                    return new PhysicsMaterial2D("Lapa") { friction = 1f, bounciness = 0f };
                case Kind.Swarm:
                    rb.bodyType = RigidbodyType2D.Kinematic;
                    rb.gravityScale = 0f;
                    if (myCols != null) foreach (var c in myCols) c.isTrigger = true;
                    return new PhysicsMaterial2D("Enjambre") { friction = 0f, bounciness = 0f };
            }
            return null;
        }

        private static readonly ContactPoint2D[] heliTouch = new ContactPoint2D[1];

        private void FunFixedTick()
        {
            float age = Time.time - spawnTime;
            switch (Type)
            {
                case Kind.Firework:
                {
                    // Sube haciendo eses (como los cohetes de feria de verdad)
                    if (!funInit) { funInit = true; funDir = rb.linearVelocity.sqrMagnitude > 0.01f ? rb.linearVelocity.normalized : Vector2.up; }
                    Vector2 perp = new Vector2(-funDir.y, funDir.x);
                    float speed = Mathf.Lerp(7f, 11f, Mathf.Clamp01(age * 2f));
                    rb.linearVelocity = funDir * speed + perp * Mathf.Sin(age * 13f) * 3.2f + new Vector2(NetworkTurnManager.WindAcceleration * 0.25f * age, 0f);
                    break;
                }
                case Kind.FireworkStar:
                    rb.AddForce(new Vector2(NetworkTurnManager.WindAcceleration * 0.12f, 0f));
                    rb.linearVelocity *= 1f - 0.6f * Time.fixedDeltaTime;   // aire: caen despacito
                    break;
                case Kind.Boomerang:
                    BoomerangTick(age);
                    break;
                case Kind.Magnet:
                    if (age > 0.7f) MagnetTick();
                    break;
                case Kind.HeliGrenade:   // en el suelo no se va rodando
                    if (age > 0.3f && Physics2D.GetContacts(rb, heliTouch) > 0) { rb.angularVelocity *= 0.85f; rb.linearVelocity = new Vector2(rb.linearVelocity.x * 0.88f, rb.linearVelocity.y); }
                    break;
                case Kind.Foam:
                    if (foamCenter.HasValue) FoamTick();
                    break;
                case Kind.Swarm:
                    SwarmTick(age);
                    break;
                case Kind.Limpet:
                    if (limpetStuck) LimpetWaitTick();
                    break;
            }
        }

        // ==============================================================
        //  LAPA (en el suelo, esperando a que pase alguien)
        // ==============================================================
        private bool limpetStuck;
        private int limpetTurnsLeft;

        private void StickLimpet(Vector2 at)
        {
            if (limpetStuck || exploded) return;
            limpetStuck = true;
            limpetTurnsLeft = Random.Range(1, 5); turnsNet.Value = (byte)limpetTurnsLeft;
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            if (myCols != null) foreach (var c in myCols) c.isTrigger = true;
            Shorten(1f);
        }

        private void LimpetWaitTick()
        {
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h == null || !h.IsSpawned || h.IsDead.Value || m.HasLimpet.Value) continue;
                if (Vector2.Distance(h.BodyCenter, rb.position) > 0.8f) continue;
                exploded = true;
                NetworkTurnManager.Instance?.AttachLimpetServer(m, limpetTurnsLeft);
                Despawn();
                return;
            }
        }

        /// <summary>(Servidor) Fin de turno: las lapas del suelo también cuentan (y revientan).</summary>
        public static void LimpetTurnTickServer()
        {
            foreach (var g in live.ToArray())
            {
                if (g == null || !g.IsSpawned || g.Type != Kind.Limpet || !g.limpetStuck || g.exploded) continue;
                if (--g.limpetTurnsLeft > 0) { g.turnsNet.Value = (byte)g.limpetTurnsLeft; continue; }
                g.Explode(g.rb.position, 2.6f, 55, Push.Budget, big: true);
            }
        }

        // ==============================================================
        //  IMÁN
        // ==============================================================
        private float nextMagnetPush;
        private const float MagnetRange = 8f;

        /// <summary>¿Lleva metal encima? (cascos de metal, corona, garfio, medalla, cartuchera, cantimplora)</summary>
        public static bool HasMetal(NetworkPlayerMovement m)
        {
            if (m == null) return false;
            var h = m.GetComponent<NetworkHealth>();
            if (h != null && h.HasHook) return true;
            if (m.LookCode.Value == 0) return true;   // diana / rata sin aspecto: casco de siempre
            var l = RatLook.Unpack(m.LookCode.Value);
            switch (l.hat)
            {
                case RatLook.HatType.Brodie: case RatLook.HatType.Adrian: case RatLook.HatType.Pickelhaube:
                case RatLook.HatType.Minero: case RatLook.HatType.Corona: case RatLook.HatType.Vikingo:
                    return true;
            }
            return l.acc == RatLook.AccessoryType.Medalla || l.acc == RatLook.AccessoryType.Cartuchera || l.acc == RatLook.AccessoryType.Cantimplora;
        }

        private void MagnetTick()
        {
            Vector2 at = rb.position;
            // Granadas, minas, misiles... todo lo de metal que vuela o rueda
            foreach (var col in Physics2D.OverlapCircleAll(at, MagnetRange))
            {
                var body = col != null ? col.attachedRigidbody : null;
                if (body == null || body == rb || body.bodyType != RigidbodyType2D.Dynamic) continue;
                if (col.GetComponentInParent<NetworkHealth>() != null) continue;
                Vector2 to = at - body.position;
                float d = to.magnitude;
                if (d < 0.3f) continue;
                body.AddForce(to / d * 26f * (1f - d / MagnetRange) * body.mass);
            }
            if (Time.time < nextMagnetPush) return;
            nextMagnetPush = Time.time + 0.22f;
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h == null || !h.IsSpawned || h.IsDead.Value || !HasMetal(m)) continue;
                Vector2 to = at - h.BodyCenter;
                float d = to.magnitude;
                if (d > MagnetRange - 1f || d < 0.6f) continue;
                h.PushClientRpc((to / d) * 1.7f * (1.2f - d / MagnetRange) + Vector2.up * 0.4f, 0.3f);
            }
        }

        // ==============================================================
        //  ESPUMA EXPANSIVA
        // ==============================================================
        private Vector2? foamCenter;
        private int foamStep;
        private float nextFoam;

        private void StartFoam(Vector2 at)
        {
            if (foamCenter.HasValue || exploded) return;
            foamCenter = at;
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            if (myCols != null) foreach (var c in myCols) c.enabled = false;
            FunFxClientRpc(6, at, Vector2.up);
        }

        private void FoamTick()
        {
            if (Time.time < nextFoam) return;
            nextFoam = Time.time + 0.16f;
            foamStep++;
            float r = 0.35f + foamStep * 0.22f;
            NetworkDestructibleTerrain.Instance?.ServerFoam(foamCenter.Value, r);
            if (foamStep >= 8)
            {
                exploded = true;
                Shorten(1.2f);
                Despawn();
            }
        }

        // ==============================================================
        //  PEGAMENTO
        // ==============================================================
        private void GlueSplash(Vector2 at)
        {
            if (exploded) return;
            exploded = true;
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                if (h.BlastDistance(at) > 1.5f) continue;
                m.GlueServer();
            }
            FunFxClientRpc(7, at, Vector2.up);
            Shorten(1.5f);
            Despawn();
        }

        // ==============================================================
        //  AVISPERO Y ENJAMBRE
        // ==============================================================
        private NetworkHealth swarmTarget;
        private float nextRetarget, nextSting;
        private Vector2 swarmJitter;

        private void BreakNest(Vector2 at)
        {
            if (exploded || gadgetPrefab == null) return;
            exploded = true;
            var go = Instantiate(gadgetPrefab, (Vector3)(at + Vector2.up * 0.3f), Quaternion.identity);
            var g = go.GetComponent<NetworkGadget>();
            var no = go.GetComponent<NetworkObject>();
            if (g != null && no != null)
            {
                g.Prepare(Kind.Swarm, ownerRat, gadgetPrefab);
                no.Spawn(destroyWithScene: true);
            }
            else Destroy(go);
            FunFxClientRpc(8, at, Vector2.up);
            Shorten(10.5f);
            Despawn();
        }

        private void SwarmTick(float age)
        {
            if (Time.time >= nextRetarget || swarmTarget == null || swarmTarget.IsDead.Value)
            {
                nextRetarget = Time.time + 0.8f;
                var old = swarmTarget;
                swarmTarget = null;
                float best = 14f;
                foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
                {
                    var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                    if (h == null || !h.IsSpawned || h.IsDead.Value || m.IsWetServer) continue;
                    float d = Vector2.Distance(h.BodyCenter, rb.position);
                    if (d < best) { best = d; swarmTarget = h; }
                }
                if (old != null && swarmTarget != old && !old.IsDead.Value) FunFxClientRpc(9, old.BodyCenter, Vector2.up);   // ¡al agua no!
                swarmJitter = Random.insideUnitCircle * 0.5f;
            }
            Vector2 goal = swarmTarget != null ? swarmTarget.BodyCenter + swarmJitter : rb.position + Vector2.up;
            Vector2 next = Vector2.MoveTowards(rb.position, goal, 3.9f * Time.fixedDeltaTime);
            rb.MovePosition(next);
            if (swarmTarget != null && Vector2.Distance(swarmTarget.BodyCenter, next) < 0.9f && Time.time >= nextSting)
            {
                nextSting = Time.time + 0.45f;
                swarmTarget.ApplyDamageServer(3, swarmTarget.BodyCenter, DamageType.Generic, next, DamageCause.Avispas);
                swarmTarget.PushClientRpc(new Vector2(Random.Range(-0.6f, 0.6f), 0.4f), 0.2f);
                if (Random.value < 0.35f) FunFxClientRpc(10, swarmTarget.BodyCenter, Vector2.up);
            }
        }

        // ==============================================================
        //  BUMERÁN
        // ==============================================================
        private Vector2 boomVel;

        private void BoomerangTick(float age)
        {
            var ownerH = ownerRat != null ? ownerRat.GetComponent<NetworkHealth>() : null;
            if (!funInit)
            {
                funInit = true;
                boomVel = rb.linearVelocity.sqrMagnitude > 0.01f ? rb.linearVelocity : Vector2.right * 11f;
                throwOrigin = ownerH != null ? ownerH.BodyCenter : rb.position;
            }
            Vector2 home = ownerH != null && !ownerH.IsDead.Value ? ownerH.BodyCenter : throwOrigin;
            if (age > 0.35f)
            {
                // Tira de vuelta hacia quien lo lanzó
                Vector2 to = home - rb.position;
                boomVel += to.normalized * 17f * Time.fixedDeltaTime;
                boomVel = Vector2.ClampMagnitude(boomVel, 12.5f);
                bool nowReturning = Vector2.Dot(boomVel, to) > 0f;
                if (nowReturning && !returning) { returning = true; funHit.Clear(); }   // a la vuelta puede volver a dar a la misma
            }
            Vector2 next = rb.position + boomVel * Time.fixedDeltaTime;

            // Contra la tierra: ¡clonc! y se queda clavado
            if (age > 0.05f && DestructibleTerrain.IsSolidAtWorld(next))
            {
                NetworkDestructibleTerrain.Instance?.ServerDig(next, 0.25f);
                FunFxClientRpc(2, rb.position, boomVel.normalized);
                Shorten(1.2f);
                Despawn();
                return;
            }
            rb.MovePosition(next);

            // Golpea a todo lo que toca (a la vuelta, también a quien lo lanzó)
            foreach (var col in Physics2D.OverlapCircleAll(next, 0.42f))
            {
                var nh = col != null ? col.GetComponentInParent<NetworkHealth>() : null;
                if (nh == null || nh.IsDead.Value || funHit.Contains(nh)) continue;
                bool isOwner = nh == ownerH;
                if (isOwner && (!returning || age < 0.6f)) continue;
                funHit.Add(nh);
                if (isOwner)
                {
                    // ¿Se ha apartado de donde lo tiró? Lo caza al vuelo. Si no, ¡zasca!
                    if (Vector2.Distance(nh.BodyCenter, throwOrigin) > 1.2f)
                    {
                        FunFxClientRpc(3, nh.BodyCenter, Vector2.up);
                        Shorten(1f);
                        Despawn();
                        return;
                    }
                    nh.ApplyDamageServer(14, nh.BodyCenter, DamageType.Melee, next, DamageCause.Bumeran);
                    nh.StickServer(StuckKind.Bumeran, next);   // 1.0: se lo queda puesto
                    nh.ApplyKnockbackClientRpc((boomVel.normalized + Vector2.up * 0.6f).normalized * 5f, 0.35f);
                    FunFxClientRpc(4, nh.BodyCenter, Vector2.up);
                    Shorten(1.5f);
                    Despawn();
                    return;
                }
                nh.ApplyDamageServer(22, nh.BodyCenter, DamageType.Melee, next, DamageCause.Bumeran);
                nh.ApplyKnockbackClientRpc((boomVel.normalized + Vector2.up * 0.5f).normalized * 6.5f, 0.4f);
                FunFxClientRpc(5, nh.BodyCenter, boomVel.normalized);
            }
        }

        // ==============================================================
        //  MECHA Y CHOQUES
        // ==============================================================
        private bool FunFuseEnd(Vector2 at)
        {
            switch (Type)
            {
                case Kind.Firework: FireworkBurst(at); return true;
                case Kind.HeliGrenade: Explode(at, 2.9f, 55, 12f); return true;
                case Kind.FireworkStar: StarPop(at); return true;
                case Kind.Boomerang:
                    FunFxClientRpc(2, at, Vector2.down);
                    Shorten(1f);
                    Despawn();
                    return true;
                case Kind.Magnet:
                    FunFxClientRpc(11, at, Vector2.up);
                    Explode(at, 1.3f, 15, 5f, quiet: true);
                    return true;
                case Kind.Foam: StartFoam(at); return true;
                case Kind.Glue: GlueSplash(at); return true;
                case Kind.HornetNest: BreakNest(at); return true;
                case Kind.Swarm:
                    FunFxClientRpc(12, at, Vector2.up);
                    exploded = true;
                    Despawn();
                    return true;
            }
            return false;
        }

        private void FunCollision(Collision2D c, Vector2 at, NetworkHealth nh)
        {
            float age = Time.time - spawnTime;
            switch (Type)
            {
                case Kind.Firework:
                    if (age > 0.12f) FireworkBurst(at);
                    break;
                case Kind.FireworkStar:
                    if (age > 0.1f) StarPop(at);
                    break;
                case Kind.Foam:
                    if (age > 0.08f) StartFoam(at);
                    break;
                case Kind.Glue:
                    if (age > 0.06f) GlueSplash(at);
                    break;
                case Kind.HornetNest:
                    if (age > 0.1f) BreakNest(at);
                    break;
                case Kind.Limpet:
                    if (exploded || limpetStuck) break;
                    var lm = nh != null ? nh.GetComponent<NetworkPlayerMovement>() : null;
                    if (lm != null && !nh.IsDead.Value && !lm.HasLimpet.Value)
                    {
                        exploded = true;
                        NetworkTurnManager.Instance?.AttachLimpetServer(lm, Random.Range(1, 5));
                        Shorten(1f);
                        Despawn();
                    }
                    else if (nh == null) StickLimpet(at);
                    break;
            }
        }

        /// <summary>El cohete revienta: un pequeño estallido y una corona de estrellas.</summary>
        private void FireworkBurst(Vector2 at)
        {
            if (exploded) return;
            FireworkFxClientRpc(at);
            int n = 13;   // 0.51: más estrellas (y ahora salen 3 cohetes)
            float a0 = Random.Range(0f, 360f);
            for (int i = 0; i < n && gadgetPrefab != null; i++)
            {
                float a = a0 + i * 360f / n + Random.Range(-10f, 10f);
                Vector2 v = (Vector2)(Quaternion.Euler(0f, 0f, a) * Vector2.right) * Random.Range(4.5f, 6.8f) + Vector2.up * 1.2f;
                var go = Instantiate(gadgetPrefab, (Vector3)at, Quaternion.identity);
                var g = go.GetComponent<NetworkGadget>();
                var no = go.GetComponent<NetworkObject>();
                if (g == null || no == null) { Destroy(go); continue; }
                g.Prepare(Kind.FireworkStar, ownerRat, gadgetPrefab);
                g.quietSpawn = true;
                no.Spawn(destroyWithScene: true);
                g.ServerInit(v * 0.3f);   // masa 0.3: impulso = velocidad × masa
                if (g.fuseNet != null) g.fuseNet.Value = Random.Range(1.2f, 2.3f);
            }
            QuietBlast(at, 1.3f, 14, 5f, 0f);
            Shorten(3f);
        }

        /// <summary>Estrella que estalla: poco daño, mucho color.</summary>
        private void StarPop(Vector2 at)
        {
            if (exploded) return;
            StarFxClientRpc(at, StarColor);
            QuietBlast(at, 0.9f, 8, 3.5f, DestructibleTerrain.IsSolidAtWorld(at + Vector2.down * 0.15f) ? 0.35f : 0f);   // 0.51: 8 (hay el triple)
        }

        /// <summary>
        ///  (Servidor) Daño y empujón SIN la explosión de siempre (ni humo ni
        ///  tierra): para los fuegos artificiales, que ya pintan sus chispas.
        /// </summary>
        private void QuietBlast(Vector2 at, float radius, int maxDamage, float knockback, float carve)
        {
            if (!IsServer || exploded) return;
            exploded = true;
            var done = new HashSet<NetworkHealth>();
            foreach (var col in Physics2D.OverlapCircleAll(at, radius))
            {
                var nh = col != null ? col.GetComponentInParent<NetworkHealth>() : null;
                if (nh == null || !done.Add(nh) || nh.IsDead.Value) continue;
                float t = Mathf.Clamp01(1f - nh.BlastDistance(at) / radius);
                if (t <= 0f) continue;
                nh.ApplyDamageServer(Mathf.Max(1, Mathf.CeilToInt(maxDamage * t)), nh.BodyCenter, DamageType.Explosion, at, CauseOf(Type));
                Vector2 away = nh.BodyCenter - at;
                if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
                nh.ApplyKnockbackClientRpc((away.normalized + Vector2.up * 0.6f).normalized * knockback * Mathf.Max(0.4f, t), 0.35f);
            }
            if (carve > 0f) NetworkDestructibleTerrain.Instance?.ServerCarveAt(at, carve);
            Despawn();
        }

        // ==============================================================
        //  EFECTOS
        // ==============================================================
        /// <summary>2 = clavado en la tierra · 3 = cazado al vuelo · 4 = le da a quien lo lanzó · 5 = golpe.</summary>
        [ClientRpc]
        private void FunFxClientRpc(byte kind, Vector2 at, Vector2 dir)
        {
            switch (kind)
            {
                case 2: Sfx.Play(Sfx.Id.Wood, 0.6f, 0.1f); Fx.Dust(at, -dir, 6); WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.4f, "¡CLONC!", new Color(0.9f, 0.8f, 0.6f)); break;
                case 3: Sfx.Play(Sfx.Id.Ding, 0.7f); WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.9f, "¡CAZADO!", new Color(0.7f, 1f, 0.6f)); break;
                case 4: Sfx.Play(Sfx.Id.Wood, 1f); WorldDamagePopup.SpawnImpact(at + Vector2.up * 1f, "¡AY, MI BUMERÁN!", new Color(1f, 0.55f, 0.4f)); CameraFollow.Instance?.Shake(0.2f, 0.25f); break;
                case 5: Sfx.Play(Sfx.Id.Wood, 0.9f, 0.08f); Fx.Sparks(at, 6, new Color(1f, 0.9f, 0.6f, 1f), 1.5f, 4f); CameraFollow.Instance?.Shake(0.15f, 0.2f); break;
                case 6: Sfx.Play(Sfx.Id.Squelch, 0.7f); WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.6f, "¡FSSSSHH!", new Color(1f, 0.95f, 0.7f)); break;
                case 7:
                    Sfx.Play(Sfx.Id.Squelch, 1f, 0.1f);
                    Fx.GlueBurst(at);
                    Fx.GlueCoat(at, 1.5f);
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.5f, "¡SPLOTCH!", new Color(1f, 0.92f, 0.45f));
                    break;
                case 8:
                    Sfx.Play(Sfx.Id.Buzz, 1f);
                    Fx.Dust(at, Vector2.up, 6);
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.6f, "¡BZZZZZ!", new Color(1f, 0.85f, 0.2f));
                    break;
                case 9: WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.1f, "¡Al agua no!", new Color(0.6f, 0.85f, 1f)); break;
                case 10: WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.9f, "¡PIC!", new Color(1f, 0.85f, 0.2f)); break;
                case 11: Sfx.Play(Sfx.Id.Thunder, 0.4f, 0.2f); Fx.Sparks(at, 16, new Color(0.55f, 0.8f, 1f, 1f), 2f, 6f);
                         WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.6f, "¡ZZZAP!", new Color(0.6f, 0.85f, 1f)); break;
                case 12: WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.4f, "Las avispas se aburren…", new Color(1f, 0.85f, 0.4f)); break;
            }
        }

        private static int pictures;
        [ClientRpc]
        private void FireworkFxClientRpc(Vector2 at)
        {
            Sfx.Play(Sfx.Id.Crackle, 1f, 0.1f);
            Sfx.Play(Sfx.Id.Pop, 0.8f);
            // 0.51: muchos más trocitos — corona grande, purpurina que cae despacio y destellos
            Fx.FireworkBloom(at, StarColors);   // 0.99.20: coronas, palmera y, de vez en cuando, un dibujo
            Color ca = StarColors[Random.Range(0, StarColors.Length)], cb = StarColors[Random.Range(0, StarColors.Length)];
            if (++pictures % 2 == 1) Fx.FireworkPicture(at + Vector2.up * 1.6f, pictures / 2, ca, cb);
            Sfx.PlayPitched(Sfx.Id.Explosion, 0.35f, 1.5f);
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.6f, Random.value < 0.5f ? "¡OOOOOH!" : "¡AAAAAH!", new Color(1f, 0.85f, 1f));
            if (CameraFollow.Instance != null) { CameraFollow.Instance.Shake(0.2f, 0.3f); CameraFollow.Instance.FocusOnImpact(at, 2f); }
        }

        [ClientRpc]
        private void StarFxClientRpc(Vector2 at, Color c)
        {
            Fx.FireworkStarPop(at, c);
            Sfx.Play(Sfx.Id.Pop, 0.35f, 0.25f);
        }

        // ==============================================================
        //  ASPECTO
        // ==============================================================
        private bool FunLook(out Sprite s, out float size, out bool face, out float spin)
        {
            s = null; size = 0.8f; face = false; spin = 0f;
            switch (Type)
            {
                case Kind.Firework: s = WeaponArt.Rocket(); size = 0.85f; face = true; return true;
                case Kind.FireworkStar: s = WeaponArt.FireworkStar(); size = 1.9f; spin = 200f; return true;
                case Kind.Boomerang: s = WeaponArt.Boomerang(); size = 1.35f; return true;
                case Kind.Magnet: s = WeaponArt.MagnetIcon(); size = 0.9f; return true;
                case Kind.HeliGrenade: s = WeaponArt.HeliGrenade(); size = 1.1f; spin = 420f; return true;
                case Kind.Foam: s = WeaponArt.FoamBlob(); size = 1f; spin = 180f; return true;
                case Kind.Glue: s = WeaponArt.GlueBlob(); size = 1f; spin = 120f; return true;
                case Kind.HornetNest: s = WeaponArt.HornetNest(); size = 1f; spin = 150f; return true;
                case Kind.Swarm: s = WeaponArt.Bee(0); size = 1f; return true;
                case Kind.Limpet: s = GadgetArt.Limpet(0, false, 0); size = 0.8f; spin = 200f; return true;
            }
            return false;
        }

        private int magnetBeat;
        private void FunDraw()
        {
            switch (Type)
            {
                case Kind.HeliGrenade:
                    if (Time.time >= nextSpark) { nextSpark = Time.time + 0.04f; Fx.TrailPuff(art.transform.position); }
                    if (Mathf.Repeat((Time.time - spawnTime) * (1.5f + (Time.time - spawnTime) * 2f), 1f) < 0.3f) Ratms.World.GameLights.Add(art.transform.position, 1.4f, new Color(1f, 0.25f, 0.15f), 1.3f);
                    break;
                case Kind.Firework:
                    if (Time.time >= nextSpark) { nextSpark = Time.time + 0.025f; Fx.RocketEmbers(art.transform.position); }
                    break;
                case Kind.FireworkStar:
                    art.color = StarColor;
                    if (Time.time >= nextSpark) { nextSpark = Time.time + 0.035f; Fx.Sparks(art.transform.position, 1, StarColor, 0.2f, 0.8f); }
                    Ratms.World.GameLights.Add(art.transform.position, 1.5f, StarColor, 0.8f);
                    break;
                case Kind.Magnet:
                    if (Time.time - spawnTime > 0.25f && Time.time >= nextSpark)
                    {
                        nextSpark = Time.time + 0.14f; Fx.MagnetScrap(art.transform.position, MagnetRange);   // 0.99.22: la chatarra tiembla y sale disparada
                        if (++magnetBeat % 2 == 0) Fx.MagnetWave(art.transform.position, MagnetRange);
                        Ratms.World.GameLights.Flash(art.transform.position, 3f, 0.25f, new Color(1f, 0.2f, 0.12f), 0.9f);
                        Vector2 p = (Vector2)art.transform.position + Random.insideUnitCircle.normalized * Random.Range(1.5f, 4f);
                        Fx.Sparks(p, 1, new Color(0.55f, 0.8f, 1f, 0.8f), 0.3f, 1f);
                    }
                    break;
                case Kind.Swarm:
                    DrawSwarm();
                    break;
                case Kind.Limpet:
                    DrawLimpet();
                    break;
            }
        }

        // ---- Enjambre: unas cuantas avispas zumbando alrededor del punto ----
        private SpriteRenderer[] bees; private Vector2[] beeAt, beeVel;
        private float nextBuzz;

        private void DrawSwarm()
        {
            if (bees == null)
            {
                art.enabled = false;
                bees = new SpriteRenderer[24]; beeAt = new Vector2[bees.Length]; beeVel = new Vector2[bees.Length];
                for (int i = 0; i < bees.Length; i++)
                {
                    var go = new GameObject("Avispa");
                    go.transform.SetParent(transform, false);
                    bees[i] = go.AddComponent<SpriteRenderer>();
                    bool front = i % 3 != 0;   // un tercio, detrás de las ratas y más oscuras: se ve el bulto del enjambre
                    bees[i].sortingOrder = front ? 70 : 4; bees[i].color = front ? Color.white : new Color(0.55f, 0.5f, 0.5f);
                    bees[i].transform.localScale = Vector3.one * (front ? Random.Range(0.85f, 1.15f) : 0.8f);
                    beeAt[i] = (Vector2)transform.position + Random.insideUnitCircle * 0.3f;
                }
            }
            // 0.99.20: cada una vuela por su cuenta: persigue su sitio en la nube, con tirones; de vez en cuando una se lanza en picado al centro
            Vector2 c = transform.position; float dt = Mathf.Min(0.04f, Time.deltaTime);
            for (int i = 0; i < bees.Length; i++)
            {
                float t = Time.time * (1.1f + i % 5 * 0.21f) + i * 2.4f; bool dive = Mathf.Repeat(Time.time * 0.8f + i * 0.37f, 3f) < 0.45f;
                Vector2 seat = dive ? c : c + new Vector2(Mathf.Sin(t) * (0.45f + 0.035f * i), Mathf.Cos(t * 1.37f) * (0.32f + 0.022f * i) + 0.12f);
                beeVel[i] += ((seat - beeAt[i]) * (dive ? 90f : 42f) + Random.insideUnitCircle * 26f) * dt; beeVel[i] *= Mathf.Exp(-6f * dt); beeAt[i] += beeVel[i] * dt;
                if ((beeAt[i] - c).sqrMagnitude > 9f) beeAt[i] = c;
                bees[i].transform.SetPositionAndRotation(beeAt[i], Quaternion.Euler(0f, 0f, Mathf.Clamp(beeVel[i].y * 9f, -40f, 40f) * (beeVel[i].x < 0f ? -1f : 1f)));
                bees[i].sprite = WeaponArt.Bee((int)(Time.time * 26f + i * 3)); bees[i].flipX = beeVel[i].x < 0f;
            }
            if (Time.time >= nextBuzz)
            {
                nextBuzz = Time.time + 1.4f;
                var cam = Camera.main;
                float vol = cam != null ? Mathf.Clamp01(1.2f - Vector2.Distance(cam.transform.position, c) / 14f) : 0.5f;
                if (vol > 0.05f) Sfx.Play(Sfx.Id.Buzz, 0.7f * vol, 0.1f);
            }
        }
    }
}
