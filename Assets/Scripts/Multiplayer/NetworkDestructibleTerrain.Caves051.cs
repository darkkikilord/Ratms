using System.Collections;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.51 — DERRUMBE DE CUEVA (red). Primero cruje y cae polvo del techo
    ///  (aviso), y un momento después la tierra se viene abajo encima de la rata
    ///  (<see cref="DestructibleTerrain.FillRubble"/>), igual en todos los PCs.
    /// </summary>
    public partial class NetworkDestructibleTerrain
    {
        public const float CaveInDelay = 0.8f;

        /// <summary>(Servidor) Derrumbe sobre <paramref name="center"/> respetando el hueco de la rata.</summary>
        public void ServerCaveIn(Vector2 center, float r, Vector2 keepMin, Vector2 keepMax)
        {
            if (!IsServer) return;
            CaveRumbleClientRpc(center, r);
            StartCoroutine(CaveInLater(center, r, keepMin, keepMax));
        }

        private IEnumerator CaveInLater(Vector2 center, float r, Vector2 keepMin, Vector2 keepMax)
        {
            yield return new WaitForSeconds(CaveInDelay);
            CaveInClientRpc(center, r, keepMin, keepMax);
        }

        /// <summary>(Servidor) Solo el aviso: la cueva cruje.</summary>
        public void ServerCaveCreak(Vector2 at) { if (IsServer) CaveCreakClientRpc(at); }

        [ClientRpc]
        private void CaveCreakClientRpc(Vector2 at)
        {
            for (int i = 0; i < 3; i++)
                Fx.Dust(RoofAbove(at + new Vector2(Random.Range(-0.8f, 0.8f), 0f)), Vector2.down, 3);
            Sfx.Play(Sfx.Id.Rumble, 0.45f, 0.15f);
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.1f, "La cueva cruje…", new Color(0.85f, 0.72f, 0.5f));
        }

        [ClientRpc]
        private void CaveRumbleClientRpc(Vector2 center, float r)
        {
            for (int i = 0; i < 7; i++)
                Fx.Dust(RoofAbove(center + new Vector2(Random.Range(-r, r), 0f)), Vector2.down, 4);
            Sfx.Play(Sfx.Id.Rumble, 0.9f, 0.1f);
            CameraFollow.Instance?.Shake(0.25f, 0.8f);
            WorldDamagePopup.SpawnImpact(center + Vector2.up * 1.2f, "¡DERRUMBE!", new Color(0.95f, 0.7f, 0.4f));
        }

        [ClientRpc]
        private void CaveInClientRpc(Vector2 center, float r, Vector2 keepMin, Vector2 keepMax)
        {
            DestructibleTerrain.FillRubbleAll(center, r, keepMin, keepMax);
            for (int i = 0; i < 10; i++)
                Fx.Dust(center + Random.insideUnitCircle * r, Vector2.up, 4);
            Sfx.Play(Sfx.Id.BigExplosion, 0.45f, 0.25f);
            CameraFollow.Instance?.Shake(0.45f, 0.5f);
        }

        /// <summary>Primer punto de tierra por encima (para que el polvo caiga del techo).</summary>
        private static Vector2 RoofAbove(Vector2 p)
        {
            for (float d = 0.2f; d < 7f; d += 0.1f)
                if (DestructibleTerrain.IsSolidAtWorld(p + Vector2.up * d)) return p + Vector2.up * (d - 0.1f);
            return p + Vector2.up * 1.5f;
        }
    }
}
