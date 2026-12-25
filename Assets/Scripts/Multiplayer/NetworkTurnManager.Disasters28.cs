using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — LOS DESASTRES DEL MAPA, la parte del servidor: a quién pillan y cuánto quitan (lo mismo que antes). Lo que se ve está en Disasters28.cs.</summary>
    public partial class NetworkTurnManager
    {
        private const int SweepDamage = 12, TrashDamage = 10, PressDamage = 40, CrocDamage = 25;

        private IEnumerator MoleServer(Vector2 p)
        {
            MapEventFxClientRpc(MapEventFx.Mole, p, Random.value < 0.5f ? -1f : 1f);
            yield return new WaitForSeconds(MapEventFx.MoleWait);
            ServerBlast050(p + Vector2.down * 0.15f, 1.25f, 15, 6f);
        }

        private IEnumerator CrocServer(NetworkHealth h)
        {
            MapEventFxClientRpc(MapEventFx.Croc, h.BodyCenter, 0f);
            yield return new WaitForSeconds(MapEventFx.CrocWait);
            if (h != null && h.IsSpawned && !h.IsDead.Value) h.ApplyDamageServer(CrocDamage, h.BodyCenter, DamageType.Melee, DamageCause.Mordisco);
        }

        private IEnumerator DeadServer(Vector2 p)
        {
            MapEventFxClientRpc(MapEventFx.Dead, p, Random.value < 0.5f ? -1f : 1f);
            yield return new WaitForSeconds(MapEventFx.DeadWait);
            GasSystem.ServerRelease(p + Vector2.up * 0.4f, 10);
        }

        private IEnumerator PressServer(Vector2 p)
        {
            MapEventFxClientRpc(MapEventFx.Press, p, 0f);
            yield return new WaitForSeconds(MapEventFx.PressWait);
            foreach (var h in new List<NetworkHealth>(LivingRats()))
            {
                Vector2 d = h.BodyCenter - p; if (Mathf.Abs(d.x) > 1.5f || d.y < -0.8f || d.y > 3.5f) continue;
                DisasterRatClientRpc(h.NetworkObjectId, 0);
                h.ApplyDamageServer(PressDamage, h.BodyCenter, DamageType.Explosion, h.BodyCenter + Vector2.up, DamageCause.Aplastada);
            }
            for (int i = -1; i <= 1; i++) NetworkDestructibleTerrain.Instance?.ServerCarveAt(p + new Vector2(i * 0.95f, 0.05f), 0.5f);   // la marca de la plancha
        }

        /// <summary>El aceite: cae en un punto y corre hacia los lados.</summary>
        private IEnumerator PanServer(Vector2 p, System.Func<float, Vector2> ground)
        {
            float dir = Random.value < 0.5f ? -1f : 1f;
            MapEventFxClientRpc(MapEventFx.Pan, p, dir);
            yield return new WaitForSeconds(MapEventFx.PanWait);
            foreach (float off in new[] { 0f, 1.6f, -1.6f, 3.2f })
            {
                FireSystem.ServerIgnite(ground(p.x + off * dir) + Vector2.up * 0.3f, Vector2.up * 1.2f, 1.2f, 8);
                yield return new WaitForSeconds(0.22f);
            }
        }

        /// <summary>Algo muy grande cruza el mapa de punta a punta: la nieve o la basura. A cubierto no te pilla.</summary>
        private IEnumerator SweepServer(byte kind, float x0, float x1, System.Func<float, Vector2> ground)
        {
            float dir = Random.value < 0.5f ? 1f : -1f, xs = dir > 0f ? x0 - 5f : x1 + 5f, speed = (x1 - x0 + 10f) / MapEventFx.SweepSeconds;
            MapEventFxClientRpc(kind, new Vector2(xs, 0f), dir * speed);
            var left = new List<NetworkHealth>(LivingRats());
            for (float t = 0f; t < MapEventFx.SweepSeconds && left.Count > 0; t += Time.deltaTime)
            {
                float front = xs + dir * speed * t;
                for (int i = left.Count - 1; i >= 0; i--)
                {
                    var h = left[i]; if (h == null || !h.IsSpawned || h.IsDead.Value) { left.RemoveAt(i); continue; }
                    Vector2 b = h.BodyCenter; if ((front - b.x) * dir < 0f) continue;
                    left.RemoveAt(i);
                    if (b.y < ground(b.x).y - 1f) continue;   // en una cueva
                    // Empuja en su sentido, pero no tira al mar a la que ya está en la orilla
                    float room = dir > 0f ? x1 + 2.5f - b.x : b.x - (x0 - 2.5f);
                    DisasterRatClientRpc(h.NetworkObjectId, kind == MapEventFx.Snow ? (byte)1 : (byte)2);
                    h.ApplyDamageServer(kind == MapEventFx.Snow ? SweepDamage : TrashDamage, b, DamageType.Melee, b - new Vector2(dir, 0f), DamageCause.Aplastada);
                    if (!h.IsDead.Value) h.ApplyKnockbackClientRpc(new Vector2(dir * (room < 9f ? 0.15f : 0.8f), 0.6f).normalized * (room < 9f ? 4f : 7f), 0.5f);
                }
                yield return null;
            }
        }

        [ClientRpc]
        private void DisasterRatClientRpc(ulong id, byte what)
        {
            var rat = FindRat(id); var look = rat != null ? rat.GetComponentInChildren<RatAppearance>() : null; if (look == null) return;
            if (what == 0) look.Flatten(1.5f); else if (what == 1) look.SnowBall(1.9f); else look.Trashed();
        }
    }
}
