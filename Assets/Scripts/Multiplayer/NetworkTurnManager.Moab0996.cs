using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.6 — MOAB y RADIACIÓN. La explosión quita 90 de lleno y abre un cráter enorme. La
    ///  zona queda envenenada varios turnos: quien acaba un turno dentro pierde vida. Lo lleva
    ///  el servidor y se manda otra vez en cada turno, así que quien se reconecta también la ve.
    /// </summary>
    public partial class NetworkTurnManager
    {
        public const int MoabDamage = 90, RadDamage = 10, RadTurns = 4;
        public const float MoabCrater = 5.2f, RadRadius = 7.5f;
        private const float MoabFull = 4.4f, MoabReach = 9.5f;

        private struct RadZone { public int id; public Vector2 at; public int turns; }
        private readonly List<RadZone> radZones = new();
        private int nextRad;

        /// <summary>(Servidor) Que el reloj no corte a medias un arma larga.</summary>
        public void HoldTurnServer(float seconds)
        {
            if (IsServer && !InTransition.Value && TurnTimeRemaining.Value > 0f && TurnTimeRemaining.Value < seconds) TurnTimeRemaining.Value = seconds;
        }

        public void ServerMoab(Vector2 at)
        {
            if (!IsServer) return;
            noComic = true;
            foreach (var h in new List<NetworkHealth>(LivingRats()))
            {
                float d = h.BlastDistance(at);
                if (d > MoabReach) continue;
                float k = 1f - Mathf.InverseLerp(MoabFull, MoabReach, d);
                Vector2 b = h.BodyCenter, away = b - at;
                var mv = h.GetComponent<NetworkPlayerMovement>();
                if (mv != null) mv.NoFallUntil = Time.time + 6f;
                h.ApplyDamageServer(Mathf.CeilToInt(MoabDamage * k), b, DamageType.Explosion, at, DamageCause.Moab);
                h.ApplyKnockbackClientRpc((away.normalized + Vector2.up * 0.8f).normalized * Mathf.Lerp(5f, 12f, k), 0.8f);
            }
            noComic = false;
            MoabBoomClientRpc(at);
            NetworkDestructibleTerrain.Instance?.ServerCarveAt(at + Vector2.down * 1.8f, MoabCrater);   // hondo: luego las paredes se desmoronan
            var z = new RadZone { id = ++nextRad, at = at + Vector2.down * 2.4f, turns = RadTurns + 1 };   // centrada en el cráter
              // el turno en que cae no cuenta
            radZones.Add(z);
            RadClientRpc(z.id, z.at, z.turns);
        }

        [ClientRpc]
        private void MoabBoomClientRpc(Vector2 at)
        {
            Fx.Nuke(at, MoabCrater);
            Sfx.PlayPitched(Sfx.Id.BigExplosion, 1f, 0.6f);
            Sfx.PlayPitched(Sfx.Id.BigExplosion, 1f, 0.95f);
            Sfx.PlayPitched(Sfx.Id.Thunder, 1f, 0.6f);
            Sfx.PlayPitched(Sfx.Id.Rumble, 1f, 0.5f);
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 2f, "¡¡BOOOOOM!!", new Color(1f, 0.5f, 0.15f));
            var cam = CameraFollow.Instance;
            if (cam == null) return;
            cam.FocusOnImpact(at + Vector2.up * 4.5f, 6f, 11f);
            cam.Shake(1f, 1.6f);
        }

        private void RadiationTurnEnd()
        {
            for (int i = radZones.Count - 1; i >= 0; i--)
            {
                var z = radZones[i];
                z.turns--;
                if (z.turns < RadTurns)
                    foreach (var h in new List<NetworkHealth>(LivingRats()))
                        if (Vector2.Distance(h.BodyCenter, z.at) < RadRadius) h.ApplyDamageServer(RadDamage, h.BodyCenter, DamageType.Poison, z.at, DamageCause.Radiacion);
                RadClientRpc(z.id, z.at, z.turns);
                if (z.turns <= 0) radZones.RemoveAt(i); else radZones[i] = z;
            }
        }

        /// <summary>SOLO PRUEBAS: como si acabara un turno.</summary>
        public void TestRadiationTurnEnd() => RadiationTurnEnd();
        public int RadiationZones => radZones.Count;

        [ClientRpc]
        private void RadClientRpc(int id, Vector2 at, int turns) => RadiationView.Show(id, at, RadRadius, turns);
    }

    /// <summary>La zona radiactiva que se ve: resplandor, neblina, motas verdes, el contador y su señal.</summary>
    public class RadiationView : MonoBehaviour
    {
        private static readonly Dictionary<int, RadiationView> all = new();
        private Vector2 at;
        private float r, nextMote, nextHaze, nextClick, k;
        private int turns;
        private Transform sign;

        public static void Show(int id, Vector2 at, float r, int turns)
        {
            all.TryGetValue(id, out var v);
            if (turns <= 0) { if (v != null) { v.turns = 0; all.Remove(id); } return; }
            if (v == null) { v = new GameObject("Radiacion").AddComponent<RadiationView>(); all[id] = v; }
            v.at = at; v.r = r; v.turns = turns;
        }

        private static Vector2 Floor(Vector2 p, float max)
        {
            for (float d = 0f; d < max; d += 0.12f, p.y -= 0.12f) if (DestructibleTerrain.IsSolidAtWorld(p)) return p;
            return new Vector2(p.x, -999f);
        }

        private void Update()
        {
            k = Mathf.MoveTowards(k, turns > 0 ? Mathf.Lerp(0.45f, 1f, turns / (float)NetworkTurnManager.RadTurns) : 0f, Time.deltaTime * 0.6f);
            if (turns <= 0 && k <= 0f) { Destroy(gameObject); return; }
            float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 2.4f);
            GameLights.Add(at, r * 1.15f, new Color(0.45f, 1f, 0.2f), 0.95f * k * pulse);
            if (Time.time >= nextMote)
            {
                nextMote = Time.time + 0.05f / Mathf.Max(0.3f, k);
                Vector2 p = Floor(at + new Vector2(Random.Range(-r, r) * 0.95f, 5f), 13f);
                if (p.y > -900f && Vector2.Distance(p, at) < r + 1f) Fx.RadMote(p + Vector2.up * 0.1f);
            }
            if (Time.time >= nextHaze)
            {
                nextHaze = Time.time + 0.24f;
                Vector2 p = Floor(at + new Vector2(Random.Range(-r, r) * 0.85f, 5f), 13f);
                if (p.y > -900f && Vector2.Distance(p, at) < r + 1f) Fx.RadHaze(p + Vector2.up * 0.5f, Random.Range(1.8f, 3.2f) * k);
            }
            var cam = Camera.main;
            if (Time.time >= nextClick && cam != null)
            {
                float near = Mathf.Clamp01(1.3f - Vector2.Distance(cam.transform.position, at) / 11f);
                nextClick = Time.time + Random.Range(0.04f, 0.5f);
                if (near > 0.05f) Sfx.PlayPitched(Sfx.Id.Click, 0.22f * near * k, Random.Range(1.6f, 2f));   // contador Geiger
            }
            // La señal, en el borde del cráter (baja si se le va el suelo)
            if (sign == null)
            {
                var sr = new GameObject("SenalRadiacion").AddComponent<SpriteRenderer>();
                GameLights.Light(sr);
                sr.sprite = WeaponArt.RadSign(); sr.sortingOrder = 4;
                sign = sr.transform;
                sign.SetParent(transform, false);
                sign.position = at + new Vector2(NetworkTurnManager.MoabCrater + 0.7f, 6f);
                sign.gameObject.SetActive(false);
            }
            if (Time.frameCount % 20 == 0)
            {
                Vector2 f = Floor(new Vector2(sign.position.x, at.y + 7f), 14f);
                sign.gameObject.SetActive(f.y > -900f);
                if (f.y > -900f) sign.position = f + Vector2.down * 0.08f;
            }
        }
    }
}
