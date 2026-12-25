using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — Estados del bloque 3 de armas:
    ///   · CAÑÓN DE RATA: el dueño se lanza a sí mismo; si choca con otra rata
    ///     volando rápido, el servidor le hace daño.
    ///   · CARRITO DEL SÚPER: la rata va montada, cuesta abajo acelera, arrolla
    ///     a quien pille y al estamparse sale volando.
    ///   · CORREA (desatascador): cada dueño tira de SU rata hacia el otro
    ///     extremo cuando la correa se tensa (ver <see cref="NetworkTurnManager.Leashes"/>).
    ///   · LAPA: la lleva pegada a la espalda (el servidor sabe cuándo explota;
    ///     nadie más).
    /// </summary>
    public partial class NetworkPlayerMovement
    {
        // ==============================================================
        //  CAÑÓN DE RATA
        // ==============================================================
        private float cannonUntil;                                  // dueño
        private readonly HashSet<ulong> cannonHits = new();        // dueño

        /// <summary>(Dueño) ¡Al cañón! La rata sale disparada.</summary>
        public void LaunchCannonball(Vector2 velocity)
        {
            if (!IsOwner || rb == null) return;
            Unpark();
            rb.linearVelocity = velocity;
            BeginKnockbackFlight(1.4f);
            cannonUntil = Time.time + 3f;
            cannonHits.Clear();
            var look = GetComponent<RatAppearance>();
            if (look != null) look.Backflip();
        }

        [ServerRpc]
        private void CannonHitServerRpc(ulong otherId, Vector2 vel)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.SpawnManager.SpawnedObjects.TryGetValue(otherId, out var no) || no == null) return;
            var h = no.GetComponent<NetworkHealth>();
            if (h == null || h.IsDead.Value) return;
            float speed = Mathf.Min(vel.magnitude, 22f);
            int dmg = Mathf.RoundToInt(Mathf.Lerp(14f, 40f, Mathf.InverseLerp(5f, 18f, speed)));
            h.ApplyDamageServer(dmg, h.BodyCenter, DamageType.Melee, h.BodyCenter - vel.normalized);
            h.ApplyKnockbackClientRpc((vel.normalized + Vector2.up * 0.5f).normalized * Mathf.Clamp(speed * 0.6f, 5f, 12f), 0.5f);
            HitFxClientRpc(h.BodyCenter, 0);
        }

        // ==============================================================
        //  CARRITO DEL SÚPER
        // ==============================================================
        /// <summary>¿Va montada en el carrito? (lo ven todos)</summary>
        public readonly NetworkVariable<bool> CartOn = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private float cartUntil, cartSlowFor, cartDir = 1f;
        private readonly HashSet<ulong> cartHits = new();
        private float cartHill;   // dueño: metros de cuesta abajo seguidos

        /// <summary>(Dueño) Se sube al carrito.</summary>
        public void StartCart()
        {
            if (!IsOwner) return;
            Unpark();
            CartOn.Value = true;
            cartUntil = Time.time + 7f;
            cartSlowFor = cartHill = 0f;
            cartDir = FacingRight ? 1f : -1f;
            cartHits.Clear();
            if (rb != null) rb.linearVelocity = new Vector2(cartDir * 3f, rb.linearVelocity.y);
        }

        /// <summary>Cuánto baja el suelo en el próximo metro (seno del ángulo; >0 = cuesta abajo).</summary>
        private float SlopeAhead(float dir)
        {
            if (health == null) return 0f; Vector2 c = health.BodyCenter; float? a = FloorAt(c + Vector2.left * (dir * 0.4f)), b = FloorAt(c + Vector2.right * (dir * 0.6f)); if (a == null || b == null) return 0f;
            return Mathf.Clamp((a.Value - b.Value) / Mathf.Sqrt(1f + (a.Value - b.Value) * (a.Value - b.Value)), -0.8f, 0.8f);
            static float? FloorAt(Vector2 p) { for (float y = p.y + 0.5f; y > p.y - 1.4f; y -= 0.05f) if (Ratms.World.DestructibleTerrain.IsSolidAtWorld(new Vector2(p.x, y))) return y; return null; }
        }

        /// <summary>SOLO PRUEBAS: baja del carrito.</summary>
        public void TestStopCart() => EndCart(false);

        private void EndCart(bool crash)
        {
            if (!IsOwner || !CartOn.Value) return;
            CartOn.Value = false;
            if (crash && rb != null)
            {
                // ¡Se estampa! Sale despedida hacia delante.
                rb.linearVelocity = new Vector2(cartDir * 6f, 7f);
                BeginKnockbackFlight(0.8f);
                CartCrashServerRpc();
            }
        }

        [ClientRpc] private void CartWreckClientRpc(float dir) => Fx.CartWreck((Vector2)transform.position, dir);

        [ServerRpc]
        private void CartCrashServerRpc()
        {
            float cartDirNow = FacingRight ? 1f : -1f;
            if (health != null && !health.IsDead.Value) health.ApplyDamageServer(8, health.BodyCenter, DamageType.Melee, health.BodyCenter + Vector2.right * cartDir);
            HitFxClientRpc(health != null ? health.BodyCenter : (Vector2)transform.position, 1); CartWreckClientRpc(cartDirNow);
        }

        [ServerRpc]
        private void CartHitServerRpc(ulong otherId, Vector2 vel)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.SpawnManager.SpawnedObjects.TryGetValue(otherId, out var no) || no == null) return;
            var h = no.GetComponent<NetworkHealth>();
            if (h == null || h.IsDead.Value) return;
            float speed = Mathf.Min(Mathf.Abs(vel.x), 8.5f);
            h.ApplyDamageServer(Mathf.RoundToInt(10f + speed * 2.5f), h.BodyCenter, DamageType.Melee, h.BodyCenter - new Vector2(Mathf.Sign(vel.x), 0f), DamageCause.Carro);
            h.ApplyKnockbackClientRpc(new Vector2(Mathf.Sign(vel.x) * (4f + speed * 0.7f), 5.5f), 0.5f);
            HitFxClientRpc(h.BodyCenter, 2);
        }

        /// <summary>0 = cañonazo, 1 = el carrito se estampa, 2 = atropello.</summary>
        [ClientRpc]
        private void HitFxClientRpc(Vector2 at, byte kind)
        {
            Sfx.Play(kind == 0 ? Sfx.Id.Flesh : Sfx.Id.Metal, 1f, 0.05f); if (kind == 2) Sfx.Play(Sfx.Id.Flesh, 0.8f);
            Fx.Sparks(at, 10, new Color(1f, 0.85f, 0.5f, 1f), 2f, 5f);
            CameraFollow.Instance?.Shake(0.3f, 0.3f);
            string t = kind == 0 ? "¡CAÑONAZO!" : kind == 1 ? "¡CATAPLOF!" : "¡ATROPELLO!";
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 1f, t, new Color(1f, 0.7f, 0.35f));
        }

        // ==============================================================
        //  LAPA (la lleva en la espalda)
        // ==============================================================
        public readonly NetworkVariable<bool> HasLimpet = new(false);
        /// <summary>0.99.24: turnos que le quedan a la lapa que lleva (lo pone en su pantallita).</summary>
        public readonly NetworkVariable<byte> LimpetTurns = new(0);
        private float rootedUntil, nextLimpetBeep;
        /// <summary>0.99.24 (Dueño) ha pisado una mina: ni un paso.</summary>
        public bool Rooted => Time.time < rootedUntil;
        /// <summary>«Clic»: se queda clavada y con cara de saberlo.</summary>
        [ClientRpc]
        public void RootClientRpc(float seconds)
        {
            rootedUntil = Time.time + seconds; if (TryGetComponent<RatAppearance>(out var look)) look.Dread(seconds);
            if (IsOwner && rb != null) { Unpark(); rb.linearVelocity = new Vector2(0f, Mathf.Min(0f, rb.linearVelocity.y)); }
        }
        private SpriteRenderer limpetSr;
        private float limpetBlink;

        // ==============================================================
        //  TICKS (los llama Status2)
        // ==============================================================
        /// <summary>(Dueño) true = este paso de física ya está hecho.</summary>
        private bool Status3FixedTick()
        {
            LeashFixedTick();

            // --- Cañón: ¿choca con otra rata a toda velocidad? ---
            if (Time.time < cannonUntil)
            {
                Vector2 v = rb.linearVelocity;
                if (v.magnitude > 5f && health != null)
                {
                    foreach (var c in Physics2D.OverlapCircleAll(health.BodyCenter, 0.65f))
                    {
                        var other = c != null ? c.GetComponentInParent<NetworkPlayerMovement>() : null;
                        if (other == null || other == this || !cannonHits.Add(other.NetworkObjectId)) continue;
                        var oh = other.GetComponent<NetworkHealth>();
                        if (oh == null || oh.IsDead.Value) continue;
                        CannonHitServerRpc(other.NetworkObjectId, v);
                    }
                }
                else if (Time.time > cannonUntil - 2.4f && HasFootContact()) cannonUntil = 0f;   // ya ha aterrizado
            }

            // --- Carrito ---
            if (CartOn.Value)
            {
                if (!CanControl() || Time.time > cartUntil || (health != null && health.IsDead.Value)) { EndCart(false); return false; }
                Unpark();
                Vector2 v = rb.linearVelocity;
                bool ground = HasFootContact();
                if (ground)
                {
                    // Cuesta abajo acelera, cuesta arriba frena; ← → acelera o frena un poco.
                    float slope = TryGetGroundNormal(cartDir, out Vector2 n) ? -n.x * cartDir : 0f;   // >0 = baja
                    slope = Mathf.Max(slope, SlopeAhead(cartDir));   // 0.99.26: la cuesta de verdad, no el escalón que pisa
                    float push = 1.2f + slope * 12f + inputX * cartDir * 2f;
                    // 0.99.26: cuanto más larga la cuesta, más corre (el daño no pasa del de siempre)
                    if (slope > 0.12f) cartHill = Mathf.Min(14f, cartHill + Mathf.Abs(v.x) * Time.fixedDeltaTime); else cartHill = Mathf.MoveTowards(cartHill, 0f, 5f * Time.fixedDeltaTime);
                    float top = 8.5f + cartHill * 0.32f; v.x = Mathf.Clamp(v.x + cartDir * push * Time.fixedDeltaTime, -top, top);
                    if (v.x * cartDir < 0f) v.x = 0f;
                }
                // ¿Se estampa contra una pared yendo rápido?
                if (Mathf.Abs(v.x) > 4.5f && TouchingWall(cartDir)) { EndCart(true); return false; }
                if (Mathf.Abs(v.x) < 0.5f) cartSlowFor += Time.fixedDeltaTime; else cartSlowFor = 0f;
                if (cartSlowFor > 1.2f) { EndCart(false); return false; }
                rb.linearVelocity = v;
                rb.linearDamping = 0f;
                SetSlippery(true);
                // Arrolla a quien pille delante
                if (Mathf.Abs(v.x) > 3f && health != null)
                    foreach (var c in Physics2D.OverlapCircleAll(health.BodyCenter + new Vector2(cartDir * 0.45f, -0.1f), 0.5f))
                    {
                        var other = c != null ? c.GetComponentInParent<NetworkPlayerMovement>() : null;
                        if (other == null || other == this || !cartHits.Add(other.NetworkObjectId)) continue;
                        var oh = other.GetComponent<NetworkHealth>();
                        if (oh == null || oh.IsDead.Value) continue;
                        CartHitServerRpc(other.NetworkObjectId, v);
                    }
                return true;
            }
            return false;
        }

        private void Status3LateUpdate()
        {
            // Lapa en la espalda (con su piloto que parpadea... sin decir cuándo)
            bool limpet = HasLimpet.Value && (health == null || !health.IsDead.Value);
            if (limpet && limpetSr == null)
            {
                var go = new GameObject("Lapa");
                limpetSr = go.AddComponent<SpriteRenderer>();
                Ratms.World.GameLights.Light(limpetSr);
                limpetSr.sortingOrder = 62;
            }
            if (limpetSr != null)
            {
                if (limpetSr.gameObject.activeSelf != limpet) limpetSr.gameObject.SetActive(limpet);
                if (limpet && health != null)
                {
                    limpetBlink += Time.deltaTime;
                    int left = Mathf.Max(1, LimpetTurns.Value); float hurry = left == 1 ? 7f : left == 2 ? 3.6f : 2f; bool lit = Mathf.Repeat(limpetBlink * hurry * 0.5f, 1f) < 0.5f;
                    limpetSr.sprite = GadgetArt.Limpet((int)(limpetBlink * hurry), lit, left);   // 0.99.24
                    if (lit) Ratms.World.GameLights.Add(limpetSr.transform.position, 1.2f, new Color(1f, 0.25f, 0.15f), 0.8f);
                    if (left == 1 && Time.time >= nextLimpetBeep) { nextLimpetBeep = Time.time + 1.1f; Sfx.PlayPitched(Sfx.Id.Beep, 0.18f, 1.3f); }
                    float back = FacingRight ? -0.22f : 0.22f;
                    limpetSr.transform.position = new Vector3(health.BodyCenter.x + back * SizeMul.Value, health.BodyCenter.y + 0.12f * SizeMul.Value, 0f);
                    limpetSr.transform.localScale = Vector3.one * (0.72f * Mathf.Max(0.7f, SizeMul.Value) * (1f + 0.05f * Mathf.Sin(limpetBlink * 9f)));
                }
            }
        }

        private void DestroyStatus3Visuals()
        {
            if (limpetSr != null) Destroy(limpetSr.gameObject);
        }

        // ==============================================================
        //  CORREA (desatascador)
        // ==============================================================
        private float leashStrain;
        [ServerRpc] private void LeashYankServerRpc() => NetworkTurnManager.Instance?.LeashYankServer(NetworkObjectId);

        /// <summary>(Dueño) Si la correa está tensa, tira de la rata hacia el otro extremo.</summary>
        private void LeashFixedTick()
        {
            var tm = NetworkTurnManager.Instance;
            if (tm == null || tm.Leashes == null || health == null || health.IsDead.Value) return;
            ulong me = NetworkObjectId;
            for (int i = 0; i < tm.Leashes.Count; i++)
            {
                var l = tm.Leashes[i];
                Vector2? other = null;
                if (l.ratA == me) other = tm.LeashEnd(l, false);
                else if (l.ratB == me) other = tm.LeashEnd(l, true);
                if (!other.HasValue) continue;
                Vector2 d = health.BodyCenter - other.Value;
                float dist = d.magnitude; if (dist < 0.01f) continue;
                Vector2 outDir = d / dist;
                // 0.99.26: si se empeña en tirar con la correa tensa, vuelve de golpe
                bool pull = CanControl() && Mathf.Abs(inputX) > 0.1f && inputX * outDir.x > 0.2f && dist > l.length * 0.95f; leashStrain = pull ? leashStrain + Time.fixedDeltaTime : Mathf.Max(0f, leashStrain - Time.fixedDeltaTime * 2f);
                if (leashStrain > 0.65f) { leashStrain = -0.8f; LeashYankServerRpc(); }
                if (dist <= l.length) continue;
                Unpark();
                Vector2 v = rb.linearVelocity;
                float outward = Vector2.Dot(v, outDir);
                if (outward > 0f) v -= outDir * outward;                       // no se aleja más
                v -= outDir * Mathf.Min(12f, (dist - l.length) * 7f) * Time.fixedDeltaTime * 10f;   // tira de vuelta
                rb.linearVelocity = Vector2.ClampMagnitude(v, 14f);
                if (dist - l.length > 0.4f) BeginKnockbackFlight(0.15f);
            }
        }
    }
}
