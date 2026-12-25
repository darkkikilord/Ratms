using System.Collections;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.24 — Obras con cadenas y patas, sacos que caen al suelo, la pala que saca tierra de verdad y el puño que se agacha antes.</summary>
    public partial class NetworkTrenchArsenal
    {
        private const float StabBack = 0.12f, PunchBack = 0.2f;
        /// <summary>Pruebas: dónde se ha construido lo último.</summary>
        public static Vector2 LastBuild; public static int Mounds;

        /// <summary>Cuánto le puede el viento a cada cosa que se lanza (lo mismo que usa el servidor al moverla).</summary>
        private static float WindOf(WeaponsMenuUI.WeaponId id) => id switch
        {
            WeaponsMenuUI.WeaponId.Bow => 0.5f, WeaponsMenuUI.WeaponId.Banana or WeaponsMenuUI.WeaponId.Molotov or WeaponsMenuUI.WeaponId.WaterBalloon => 0.25f,
            WeaponsMenuUI.WeaponId.GasCan or WeaponsMenuUI.WeaponId.Cheese or WeaponsMenuUI.WeaponId.HolyCheese => 0.2f, _ => 0f,
        };

        [ClientRpc]
        private void MoveClientRpc(byte move, float seconds, Vector2 dir) { if (TryGetComponent<RatAppearance>(out var look)) look.DoMove((RatAppearance.Move)move, seconds, dir); }

        // ================================================================= sacos y pasarela
        /// <summary>Los sacos bajan hasta que tocan suelo (o se quedan donde están si debajo no hay nada: el servidor dirá que no).</summary>
        private Vector2 Settle(Vector2 p)
        {
            float half = sandbagH * 0.5f; if (Touches(p)) return p;
            for (float y = 0f; y < 14f; y += 0.06f) { var q = p + Vector2.down * y; if (Touches(q)) return q; }
            return new Vector2(p.x, -9999f);
            bool Touches(Vector2 c) { for (int i = -1; i <= 1; i++) if (DestructibleTerrain.IsSolidAtWorld(c + new Vector2(i * sandbagW * 0.36f, -half - 0.05f))) return true; return false; }
        }

        private IEnumerator BuildRoutine(NetworkDestructibleTerrain land, Vector2 at, bool girder)
        {
            LastBuild = at; float w = girder ? GirderW : sandbagW, h = girder ? GirderH : sandbagH;
            yield return new WaitForSeconds(BuildDrop.Seconds);
            land.ServerSandbags(at, w, h);
        }
        [ClientRpc]
        private void BuildClientRpc(Vector2 at, bool girder)
        {
            BuildDrop.Play(at, girder, girder ? GirderW : sandbagW, girder ? GirderH : sandbagH); CameraFollow.Instance?.FocusOnImpact(at, 1.4f);
        }

        // ================================================================= la pala
        private IEnumerator DigRoutine(Vector2 dir)
        {
            Vector2 start = ownHealth != null ? ownHealth.BodyCenter : (Vector2)transform.position, side = new(-dir.y, dir.x); var land = NetworkDestructibleTerrain.Instance; if (land == null) yield break;
            MoveClientRpc((byte)RatAppearance.Move.Dig, 9 * 0.09f + 0.1f, dir); int earth = 0;
            for (int i = 1; i <= 9; i++)
            {
                Vector2 p = start + dir * (0.45f * i) + side * Random.Range(-0.05f, 0.05f); bool solid = false;
                for (int k = 0; k < 6 && !solid; k++) solid = DestructibleTerrain.IsSolidAtWorld(p + (Vector2)(Quaternion.Euler(0f, 0f, k * 60f) * dir) * 0.4f); if (solid) earth++;
                land.ServerDig(p, Random.Range(0.57f, 0.66f));
                if (solid) for (int s = -1; s <= 1; s += 2) if (Random.value < 0.75f) land.ServerTunnel(p + side * (s * Random.Range(0.46f, 0.58f)) + dir * Random.Range(-0.2f, 0.2f), Random.Range(0.17f, 0.3f));   // mordiscos en las paredes
                ShovelFxClientRpc(p, dir, solid);
                yield return new WaitForSeconds(0.09f);
            }
            // Lo que ha sacado se queda en un montón, detrás
            if (earth >= 4)
            {
                float back = dir.x >= 0f ? -1f : 1f; Vector2 foot = start + new Vector2(back * 1.15f, 0f); bool ground = false;
                for (float y = -0.4f; y < 1.6f && !ground; y += 0.05f) if (DestructibleTerrain.IsSolidAtWorld(foot + Vector2.down * y) && !DestructibleTerrain.IsSolidAtWorld(foot + Vector2.down * (y - 0.3f))) { foot += Vector2.down * y; ground = true; }
                foreach (var m in NetworkPlayerMovement.All) if (m != null && m.Health != null && !m.Health.IsDead.Value && Mathf.Abs(m.Health.BodyCenter.x - foot.x) < 0.85f && Mathf.Abs(m.Health.BodyCenter.y - foot.y) < 1.2f) ground = false;
                if (ground) { Mounds++; land.ServerMound(foot, 1.25f, 0.44f); }
            }
            yield return new WaitForSeconds(0.25f); PropsClientRpc(start, dir);
        }
        [ClientRpc]
        private void ShovelFxClientRpc(Vector2 at, Vector2 dir, bool solid)
        {
            Sfx.Play(solid ? Sfx.Id.Dig : Sfx.Id.Swish, 0.6f, 0.15f); if (!solid) return;
            Fx.Clods(at, new Vector2(-dir.x, Mathf.Max(0f, -dir.y) * 0.4f + 0.35f), 7); CameraFollow.Instance?.Shake(0.04f, 0.1f);
        }
        /// <summary>Donde quede techo, un puntal (es dibujo: cada PC mira su terreno, que es el mismo).</summary>
        [ClientRpc]
        private void PropsClientRpc(Vector2 start, Vector2 dir) { if (Mathf.Abs(dir.y) > 0.6f) return; for (int i = 3; i <= 9; i += 3) TunnelProp.Try(start + dir * (0.45f * i)); }

        // ================================================================= el puño de fuego
        private static IEnumerator LateFire(Vector2 at) { yield return new WaitForSeconds(0.3f); FireSystem.ServerIgnite(at, Vector2.up, 0.6f, 3, 2f, 3f); }
        private IEnumerator PunchRoutine(Vector2 dir)
        {
            MoveClientRpc((byte)RatAppearance.Move.PunchBack, PunchBack, dir); yield return new WaitForSeconds(PunchBack);
            if (ownHealth == null || ownHealth.IsDead.Value) yield break;
            MoveClientRpc((byte)RatAppearance.Move.PunchUp, 0.75f, dir); CloseHit(true, dir, ownHealth.BodyCenter, movement != null ? movement.Body.melee : 1f);
        }
    }
}
