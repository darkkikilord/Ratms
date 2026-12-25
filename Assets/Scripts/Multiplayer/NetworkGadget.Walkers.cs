using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.20 — CUATRO RATAS, CUATRO MANERAS DE FASTIDIAR (antes las cuatro andaban y explotaban igual):
    ///   · RABIOSA: olfatea a la más cercana, le salta al cuello, muerde y SIGUE con la siguiente. Al final, un petardo.
    ///   · ABUELA: no salta ni se da la vuelta. Atraviesa la tierra andando y aparta a bolsazos a quien estorbe; luego, el bombazo.
    ///   · APESTOSA: no explota: va dejando un reguero de gas por todo el camino.
    ///   · ESTAMPIDA: una manada sin dinamita que pasa por encima de todo y se lleva a la gente por delante.
    ///  La rata bomba de siempre sigue igual: es la que se revienta cuando uno quiere.
    /// </summary>
    public partial class NetworkGadget
    {
        private const int RabidBite = 14, RabidAgain = 6, RabidBites = 4, GrannyBag = 10, TrampleDamage = 4;
        public const int Herd = 9;
        private readonly Dictionary<ulong, float> touched = new();
        private int bites; private float nextPuffGas, nextSniff, nextGrannyDig;

        /// <summary>(Servidor) Lo que hace cada una por el camino.</summary>
        private void WalkerTick()
        {
            float age = Time.time - spawnTime; var own = ownerRat != null ? ownerRat.GetComponent<NetworkHealth>() : null;
            switch (Type)
            {
                case Kind.RabidRat:
                    if (Time.time >= nextSniff)
                    {
                        nextSniff = Time.time + 0.3f; float best = 7f; NetworkHealth prey = null;
                        foreach (var h in Alive(own)) { float d = Vector2.Distance(h.BodyCenter, rb.position); if (d < best && !Bitten(h, 1.3f)) { best = d; prey = h; } }
                        if (prey != null && Mathf.Abs(prey.BodyCenter.x - rb.position.x) > 0.3f) walkDir = prey.BodyCenter.x > rb.position.x ? 1 : -1;
                    }
                    if (age > 0.25f) foreach (var h in Alive(own))
                    {
                        if (Vector2.Distance(h.BodyCenter, rb.position) > 0.85f || Bitten(h, 1.3f)) continue;
                        bool again = touched.ContainsKey(h.NetworkObjectId);   // repetir con la misma hace menos daño: lo suyo es ir de una en otra
                        touched[h.NetworkObjectId] = Time.time; bites++;
                        h.ApplyDamageServer(again ? RabidAgain : RabidBite, h.BodyCenter, DamageType.Melee, rb.position, DamageCause.Mordisco);
                        h.ApplyKnockbackClientRpc(new Vector2(walkDir * 2.5f, 3f), 0.25f);
                        rb.linearVelocity = new Vector2(walkDir * 5f, 5.5f);   // rebota en ella y a por la siguiente
                        WalkerFxClientRpc(0, h.BodyCenter, walkDir);
                        if (bites >= RabidBites) { OnFuseEnd(); return; }
                        break;
                    }
                    break;
                case Kind.GrannyRat:
                    if (age > 0.3f) foreach (var h in Alive(own))
                    {
                        if (Vector2.Distance(h.BodyCenter, rb.position) > 0.95f || Bitten(h, 1.1f)) continue;
                        touched[h.NetworkObjectId] = Time.time;
                        h.ApplyDamageServer(GrannyBag, h.BodyCenter, DamageType.Melee, rb.position, DamageCause.Puno);
                        h.ApplyKnockbackClientRpc(new Vector2(walkDir * 8.5f, 6f), 0.5f);
                        WalkerFxClientRpc(1, h.BodyCenter, walkDir);
                    }
                    // Si tiene tierra delante, la atraviesa: a ella no la para nadie
                    if (Time.time >= nextGrannyDig && stuckTime > 0.08f)
                    {
                        nextGrannyDig = Time.time + 0.22f; stuckTime = 0f;
                        NetworkDestructibleTerrain.Instance?.ServerCarveAt(rb.position + new Vector2(walkDir * 0.42f, 0.22f), 0.5f);
                        WalkerFxClientRpc(2, rb.position + new Vector2(walkDir * 0.5f, 0.3f), walkDir);
                    }
                    break;
                case Kind.StinkRat:
                    if (age > 0.25f && Time.time >= nextPuffGas)
                    {
                        nextPuffGas = Time.time + 0.45f;
                        GasSystem.ServerRelease(rb.position + new Vector2(-walkDir * 0.35f, 0.2f), 2);
                        if (Random.value < 0.4f) WalkerFxClientRpc(3, rb.position, walkDir);
                    }
                    break;
                case Kind.StampedeRat:
                    if (age > 0.12f) foreach (var h in Alive(own))
                    {
                        if (touched.ContainsKey(h.NetworkObjectId) || Vector2.Distance(h.BodyCenter, rb.position) > 0.75f) continue;
                        touched[h.NetworkObjectId] = Time.time;
                        h.ApplyDamageServer(TrampleDamage, h.BodyCenter, DamageType.Melee, rb.position, DamageCause.Aplastada);
                        h.ApplyKnockbackClientRpc(new Vector2(walkDir * 3.6f, 2.6f), 0.3f);
                        WalkerFxClientRpc(4, h.BodyCenter, walkDir);
                    }
                    break;
            }
        }

        private static IEnumerable<NetworkHealth> Alive(NetworkHealth not)
        {
            for (int i = NetworkPlayerMovement.All.Count - 1; i >= 0; i--)
            {
                var m = i < NetworkPlayerMovement.All.Count ? NetworkPlayerMovement.All[i] : null; var h = m != null ? m.Health : null;
                if (h != null && h != not && h.IsSpawned && !h.IsDead.Value && m.gameObject.activeInHierarchy) yield return h;
            }
        }
        private bool Bitten(NetworkHealth h, float again) => touched.TryGetValue(h.NetworkObjectId, out float at) && Time.time - at < again;

        /// <summary>(Servidor) La mecha de las que no explotan de verdad. true = ya está hecho.</summary>
        private bool WalkerEnd(Vector2 at)
        {
            switch (Type)
            {
                case Kind.RabidRat: Explode(at, 1.7f, 22, 7f); return true;
                case Kind.StinkRat: GasSystem.ServerRelease(at + Vector2.up * 0.1f, 12); WalkerFxClientRpc(5, at, walkDir); Shorten(2.2f); Despawn(); return true;
                case Kind.StampedeRat: WalkerFxClientRpc(6, at, walkDir); Shorten(1.4f); Despawn(); return true;
            }
            return false;
        }

        [ClientRpc]
        private void WalkerFxClientRpc(byte kind, Vector2 at, int dir)
        {
            var up = at + Vector2.up;
            switch (kind)
            {
                case 0: Sfx.Play(Sfx.Id.Flesh, 0.8f, 0.15f); Sfx.Play(Sfx.Id.Squelch, 0.5f, 0.2f); if (Fx.GoreOn) Fx.Blood(at, new Vector2(dir, 0.6f), 14f); WorldDamagePopup.SpawnImpact(up, "¡ÑAC!", new Color(1f, 0.35f, 0.3f)); break;
                case 1: bagAt = Time.time; Sfx.Play(Sfx.Id.Flesh, 1f, 0.08f); Fx.Impact(at, 1.3f); CameraFollow.Instance?.Shake(0.15f, 0.2f); WorldDamagePopup.SpawnImpact(up, Random.value < 0.5f ? "¡BOLSAZO!" : "¡QUITA, NIÑA!", new Color(1f, 0.75f, 0.9f)); break;
                case 2: Sfx.Play(Sfx.Id.Dig, 0.45f, 0.15f); Fx.Dust(at, new Vector2(-dir, 0.4f), 5); break;
                case 3: Sfx.PlayPitched(Sfx.Id.Squelch, 0.3f, Random.Range(0.55f, 0.8f)); break;
                case 4: Sfx.Play(Sfx.Id.Thud, 0.4f, 0.25f); Fx.Dust(at + Vector2.down * 0.4f, Vector2.up, 3); TrampleLook(at, dir); break;
                case 5: Sfx.PlayPitched(Sfx.Id.Squelch, 0.9f, 0.6f); WorldDamagePopup.SpawnImpact(up, "¡PRRRRT!", new Color(0.7f, 0.95f, 0.35f)); break;
                default: Fx.Dust(at, Vector2.up, 4); break;
            }
        }
    }
}
