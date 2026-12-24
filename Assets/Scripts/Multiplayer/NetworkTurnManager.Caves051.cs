using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.51 — LAS CUEVAS SE DERRUMBAN (regla "Derrumbes"). Como los rayos de la
    ///  tormenta: al acabar cada turno, la rata que sigue con TECHO encima
    ///  (cueva, mina, túnel, cámara de la pirámide...) se la juega:
    ///   • la primera vez la cueva solo CRUJE (aviso);
    ///   • después, cada turno más probable (16 %, 24 %... hasta 50 %) que le
    ///     caiga la tierra encima: 10 de daño y queda SEPULTADA en su hueco;
    ///   • sepultada, pierde vida al acabar cada turno hasta que salga (cavar,
    ///     explosión, teletransporte...).
    ///  Así a nadie le sale a cuenta esconderse bajo tierra toda la partida.
    /// </summary>
    public partial class NetworkTurnManager
    {
        public const int CaveInDamage = 10;
        public const int BuriedDamage = 6;
        private readonly Dictionary<ulong, int> roofedTurns = new();

        /// <summary>(Solo PRUEBAS) fuerza el derrumbe sobre esta rata.</summary>
        public static bool ForceCaveIn;

        private void CavesTurnEnd()
        {
            if (!IsServer || !MatchRules.Collapse) return;
            var ndt = NetworkDestructibleTerrain.Instance;
            if (ndt == null) return;
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                ulong id = m.NetworkObjectId;
                var bounds = RatBounds(m, h);

                // ¿Ya sepultada? Le falta el aire.
                if (IsBuried(bounds))
                {
                    BuriedClientRpc(id);
                    h.ApplyDamageServer(BuriedDamage, h.BodyCenter, DamageType.Generic, h.BodyCenter + Vector2.up, DamageCause.Aplastada);
                    continue;
                }

                if (!DestructibleTerrain.IsRoofedAtWorld(bounds.center, Mathf.Max(0.15f, bounds.extents.x * 0.8f)))
                {
                    roofedTurns.Remove(id);
                    continue;
                }
                roofedTurns.TryGetValue(id, out int n);
                n++;
                roofedTurns[id] = n;
                bool force = ForceCaveIn; ForceCaveIn = false;
                if (!force && n == 1) { ndt.ServerCaveCreak(bounds.center); continue; }
                float p = Mathf.Min(0.08f + 0.08f * n, 0.5f);
                if (!force && Random.value > p) { if (Random.value < 0.5f) ndt.ServerCaveCreak(bounds.center); continue; }

                // ¡Derrumbe! La tierra cae alrededor, la rata queda en su hueco.
                Vector2 keepMin = (Vector2)bounds.min - Vector2.one * 0.1f;
                Vector2 keepMax = (Vector2)bounds.max + Vector2.one * 0.1f;
                float r = 1.6f + bounds.extents.x;
                ndt.ServerCaveIn(bounds.center, r, keepMin, keepMax);
                StartCoroutine(CaveInHit(h));
                roofedTurns[id] = 0;
            }
        }

        private IEnumerator CaveInHit(NetworkHealth h)
        {
            yield return new WaitForSeconds(NetworkDestructibleTerrain.CaveInDelay + NetworkDestructibleTerrain.CaveFallTime + 0.05f);
            if (h == null || !h.IsSpawned || h.IsDead.Value) yield break;
            h.ApplyDamageServer(CaveInDamage, h.BodyCenter, DamageType.Generic, h.BodyCenter + Vector2.up, DamageCause.Aplastada);
        }

        private static Bounds RatBounds(NetworkPlayerMovement m, NetworkHealth h)
        {
            foreach (var c in m.GetComponents<Collider2D>())
                if (c != null && c.enabled && !c.isTrigger) return c.bounds;
            return new Bounds(h.BodyCenter, new Vector3(0.6f, 0.6f, 0f));
        }

        /// <summary>¿Está metida en un hueco poco más grande que ella? (sepultada)</summary>
        public static bool IsBuried(Bounds b)
        {
            float cell = DestructibleTerrain.Cell / 32f;
            int body = Mathf.CeilToInt(b.size.x / cell + 3) * Mathf.CeilToInt(b.size.y / cell + 3);
            int cap = body * 3;
            return DestructibleTerrain.AirPocketCells(b.center, cap) < cap;
        }

        [ClientRpc]
        private void BuriedClientRpc(ulong ratId)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.SpawnManager == null || !nm.SpawnManager.SpawnedObjects.TryGetValue(ratId, out var no)) return;
            WorldDamagePopup.SpawnImpact((Vector2)no.transform.position + Vector2.up * 1.3f, "¡SEPULTADA! Sin aire", new Color(0.8f, 0.65f, 0.45f));
            Fx.Dust((Vector2)no.transform.position + Vector2.up * 0.3f, Vector2.up, 5);
        }

        /// <summary>SOLO PRUEBAS: aplica ya la regla de las cuevas (como al acabar un turno).</summary>
        public void TestCavesTurnEnd() => CavesTurnEnd();
    }
}
