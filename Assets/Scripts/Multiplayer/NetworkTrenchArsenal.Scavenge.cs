using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — LO QUE HAY POR EL SUELO SIRVE.
    ///   • ASPIRADORA: se traga brazos, sangre, agua, fuego, gas y nieve, y lo escupe todo de golpe. El daño
    ///     lo pone el servidor según lo que ha tragado (<see cref="DirtFull"/> = depósito lleno).
    ///   • CAÑA: engancha una rata, una caja o una parte suelta y tira. Si entre medias hay agua, la rata cae en ella.
    /// </summary>
    public partial class NetworkTrenchArsenal
    {
        private const float SuckRange = 6.5f, SuckTime = 2.2f, SpitRange = 7f, DirtFull = 28f, RodRange = 11f;
        /// <summary>Lo último que ha pasado (pruebas).</summary>
        public static float TestDirt = -1f; public static int TestSpitHits; public static string TestHook = "";

        // ============================================================== ASPIRADORA
        [ServerRpc]
        private void VacuumServerRpc(Vector2 dir, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc) || NetworkTurnManager.Instance == null) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            Vector2 o = Hand(dir);
            VacuumClientRpc(o, dir);
            NetworkTurnManager.Instance.StartCoroutine(VacuumServer(o, dir));
        }

        /// <summary>(Servidor) Cuenta la porquería y, al final, reparte.</summary>
        private IEnumerator VacuumServer(Vector2 o, Vector2 dir)
        {
            // Lo que hay delante en el momento de encenderla (las cuentas, solo aquí: así cuadran para todos)
            float dirt = BodyParts.CountIn(o, dir, SuckRange) * 2.5f + NetworkTurnManager.Instance.LimbsIn(o, dir, SuckRange) * 5f
                       + FireSystem.CountIn(o, dir, SuckRange) * 0.8f + GasSystem.CountIn(o, dir, SuckRange) * 1.2f + WaterSystem.CountIn(o, dir, SuckRange) * 0.12f
                       + Mathf.Min(12f, LivingGround.SnowAt(o.x + dir.x * 2.5f) * 1.5f);
            float k = Mathf.Clamp01(dirt / DirtFull);
            TestDirt = k; TestSpitHits = 0;
            yield return new WaitForSeconds(SuckTime + 0.35f);
            if (this == null || !IsSpawned || (ownHealth != null && ownHealth.IsDead.Value)) yield break;
            SpitClientRpc(o, dir, k);
            yield return new WaitForSeconds(0.12f);
            foreach (var m in NetworkPlayerMovement.All)
            {
                var h = m != null ? m.Health : null;
                if (h == null || h == ownHealth || !h.IsSpawned || h.IsDead.Value) continue;
                Vector2 d = h.BodyCenter - o; float dist = d.magnitude;
                if (dist > SpitRange || dist > 0.6f && Vector2.Dot(d / dist, dir) < 0.8f) continue;
                bool wall = false; for (float t = 0.4f; t < dist - 0.4f; t += 0.2f) if (DestructibleTerrain.IsSolidAtWorld(o + d / dist * t)) { wall = true; break; }
                if (wall) continue;
                float near = 1f - dist / SpitRange;
                TestSpitHits++;
                h.ApplyDamageServer(Mathf.RoundToInt((10f + 34f * k) * Mathf.Lerp(0.55f, 1f, near)), h.BodyCenter, DamageType.Generic, o);
                h.ApplyKnockbackClientRpc((dir + Vector2.up * 0.45f).normalized * Mathf.Lerp(4f, 11.5f, k) * Mathf.Lerp(0.6f, 1f, near), 0.4f);
            }
        }

        [ClientRpc]
        private void VacuumClientRpc(Vector2 o, Vector2 dir)
        {
            var tm = NetworkTurnManager.Instance;
            if (tm != null) tm.StartCoroutine(VacuumLook(o, dir));
        }

        private IEnumerator VacuumLook(Vector2 o, Vector2 dir)
        {
            Sfx.PlayPitched(Sfx.Id.Rumble, 0.7f, 1.6f); Sfx.Play(Sfx.Id.Whoosh, 0.8f);
            CameraFollow.Instance?.Shake(0.06f, SuckTime);
            var red = new Color32(140, 12, 14, 255);
            for (float t = 0f; t < SuckTime; t += 0.05f)
            {
                BodyParts.Suck(o, dir, SuckRange); NetworkTurnManager.Instance?.SuckLimbs(o, dir, SuckRange);
                WaterSystem.Suck(o, dir, SuckRange); FireSystem.Suck(o, dir, SuckRange); GasSystem.Suck(o, dir, SuckRange);
                Vector2 side = new Vector2(-dir.y, dir.x);
                float far = Random.Range(2f, SuckRange);
                WindStreak.Spawn(o + dir * far + side * Random.Range(-0.4f, 0.4f) * far * 0.6f, -dir);
                // De la tierra se despegan la sangre y el polvo
                Vector2 p = o + dir * Random.Range(1f, SuckRange) + side * Random.Range(-1.2f, 1.2f); float g = Weather050.GroundBelow(p.x, FindFirstLand());
                if (Mathf.Abs(g - o.y) < 2.5f) Fx.GrainFlight(new Vector2(p.x, g + 0.05f), o, Random.Range(0.25f, 0.5f), Random.value < 0.4f && Fx.GoreOn ? red : new Color32(150, 120, 84, 255), 0.05f, false);
                if (((int)(t * 20f)) % 5 == 0) LivingGround.Puff(o + dir * 2.5f, -dir, 3.5f, 0.5f);
                foreach (var m in NetworkPlayerMovement.All)   // y los sombreros
                {
                    if (m == null || m.Health == null || m.Health == ownHealth || !InSuck(o, dir, m.Health.BodyCenter)) continue;
                    var look = m.GetComponent<RatAppearance>(); if (look != null) look.HatOff(-dir * 6f + Vector2.up * 1.5f);
                }
                yield return new WaitForSeconds(0.05f);
            }
            Sfx.Play(Sfx.Id.Squelch, 0.8f);
            WorldDamagePopup.SpawnImpact(o + Vector2.up * 0.8f, "¡PROT, PROT!", new Color(0.85f, 0.8f, 0.6f));
        }

        private static bool InSuck(Vector2 o, Vector2 dir, Vector2 p) { Vector2 d = p - o; float m = d.magnitude; return m < SuckRange && m > 0.05f && Vector2.Dot(d / m, dir) > 0.8f; }
        private static DestructibleTerrain firstLand;
        private static DestructibleTerrain FindFirstLand() { if (firstLand == null) firstLand = FindFirstObjectByType<DestructibleTerrain>(); return firstLand; }

        [ClientRpc]
        private void SpitClientRpc(Vector2 o, Vector2 dir, float k)
        {
            Sfx.Play(Sfx.Id.Splat, 1f); Sfx.PlayPitched(Sfx.Id.BigExplosion, 0.35f + 0.4f * k, 1.5f);
            CameraFollow.Instance?.Shake(0.15f + 0.3f * k, 0.35f);
            BodyParts.Spit(o, dir); NetworkTurnManager.Instance?.SpitLimbs(o, dir); WaterSystem.Spit(o, dir); FireSystem.Spit(o, dir); GasSystem.Spit(o, dir);
            WeaponFeel.Shot(o, dir, WeaponsMenuUI.WeaponId.RatCannon);
            int n = 14 + Mathf.RoundToInt(46f * k);
            for (int i = 0; i < n; i++)
            {
                Vector2 v = Quaternion.Euler(0f, 0f, Random.Range(-16f, 16f)) * dir;
                Vector2 to = o + v * Random.Range(2f, SpitRange) + Vector2.down * Random.Range(0f, 1.4f);
                Fx.GrainFlight(o, to, Random.Range(0.25f, 0.6f), Random.value < 0.35f + 0.4f * k && Fx.GoreOn ? new Color32(136, 10, 14, 255) : new Color32(120, 96, 66, 255), Random.Range(0.045f, 0.1f), false);
            }
            if (k > 0.25f) Fx.Blood(o + dir * 0.4f, dir, 10f + 26f * k);
            for (int i = 0; i < 5; i++) Fx.TrailPuff(o + dir * (0.4f + i * 0.4f));
            WorldDamagePopup.SpawnImpact(o + dir * 1.2f + Vector2.up * 0.6f, k > 0.75f ? "¡¡BLOOOORG!!" : k > 0.3f ? "¡BLORG!" : "pfff…", Color.Lerp(new Color(0.85f, 0.8f, 0.6f), new Color(1f, 0.3f, 0.25f), k));
        }

        // ============================================================== CAÑA DE PESCAR
        [ServerRpc]
        private void RodServerRpc(Vector2 dir, ServerRpcParams rpc = default)
        {
            var tm = NetworkTurnManager.Instance;
            if (!CanAct(rpc) || tm == null) return;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            Vector2 o = Origin(dir);
            float reach = RodRange; NetworkPlayerMovement prey = null;
            if (FirstHit(o, dir, RodRange, out var h))
            {
                reach = h.distance;
                var m = h.collider.GetComponentInParent<NetworkPlayerMovement>();
                if (m != null && m.Health != null && !m.Health.IsDead.Value) prey = m;
            }
            // Una caja o un brazo que esté en el camino, antes que lo del fondo
            byte kind = 0; ulong id = 0; Vector2 at = o + dir * reach;
            if (prey != null) { kind = 1; id = prey.NetworkObjectId; at = prey.Health.BodyCenter; }
            else if (tm.HookableNear(o, dir, reach, RodRange, out kind, out id, out var p)) at = p;
            TestHook = kind switch { 1 => "rata", 2 => "caja", 3 => "parte", _ => $"nada (alcance {reach:0.0}, da en {(reach < RodRange && h.collider != null ? h.collider.name : "-")}, {tm.TestNearestItem(o, dir)})" };
            float back = 0.45f + (at - o).magnitude * 0.11f;   // lo que tarda en volver
            CastClientRpc(at, back, kind, id);
            if (kind == 0) return;
            tm.StartCoroutine(ReelServer(tm, o, dir, at, back, kind, id));
        }

        private const float CastTime = 0.45f, BiteTime = 0.3f;

        private IEnumerator ReelServer(NetworkTurnManager tm, Vector2 o, Vector2 dir, Vector2 at, float back, byte kind, ulong id)
        {
            yield return new WaitForSeconds(CastTime + BiteTime);
            Vector2 to = o + new Vector2(Mathf.Sign(at.x - o.x) * 1.1f, 0.35f);
            if (kind == 2) { tm.PullItemServer((int)id, o, back); yield break; }
            if (kind == 3) { tm.PullLimbServer((ushort)id, o, back); yield break; }
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) || no == null) yield break;
            var m = no.GetComponent<NetworkPlayerMovement>(); var h = no.GetComponent<NetworkHealth>();
            if (m == null || h == null || h.IsDead.Value) yield break;
            h.ApplyDamageServer(6, h.BodyCenter, DamageType.Generic, o);
            if (h.IsDead.Value) yield break;
            // ¿Hay agua por el camino? Ahí se le rompe el hilo
            var land = FindFirstLand(); float? sea = BodyParts.WaterLevel(); bool splash = false;
            if (sea is float s && land != null)
                for (float x = Mathf.Min(at.x, o.x) + 0.5f; x < Mathf.Max(at.x, o.x) - 0.5f; x += 0.3f)
                    if (Weather050.GroundBelow(x, land) <= s + 0.05f && Weather050.GroundBelow(x + 0.6f, land) <= s + 0.05f) { to = new Vector2(x + 0.3f, Mathf.Max(o.y, s + 1.2f)); splash = true; break; }   // (sin suelo, GroundBelow da justo el nivel del mar)
            if (splash) TestHook = "rata al agua";
            m.CarryClientRpc(to, Mathf.Clamp((at - o).magnitude * 0.16f, 0.5f, 1.6f), splash ? back * 0.7f : back, splash ? Vector2.down * 2f : new Vector2(-Mathf.Sign(at.x - o.x) * 0.5f, 0.5f));
        }

        [ClientRpc]
        private void CastClientRpc(Vector2 at, float back, byte kind, ulong id)
        {
            var tm = NetworkTurnManager.Instance; if (tm != null) tm.StartCoroutine(CastLook(at, back, kind, id));
        }

        private Vector2 RodTip()
        {
            if (heldSr != null && heldId == WeaponsMenuUI.WeaponId.Rod && heldSr.gameObject.activeInHierarchy)
                return heldSr.transform.TransformPoint(new Vector3(heldSr.sprite.bounds.max.x, heldSr.sprite.bounds.max.y * (heldSr.flipY ? -0.7f : 0.7f), 0f));
            return movement != null ? (Vector2)movement.HandPosition + movement.WeaponForward * 0.6f : (Vector2)transform.position;
        }

        /// <summary>(Todos) El hilo: sale, pica y vuelve con lo que haya.</summary>
        private IEnumerator CastLook(Vector2 at, float back, byte kind, ulong id)
        {
            var go = new GameObject("Hilo"); var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = LineMaterial(); lr.startWidth = lr.endWidth = 0.035f; lr.sortingOrder = 64; lr.positionCount = 12;
            lr.startColor = lr.endColor = new Color(0.93f, 0.93f, 0.86f, 0.95f);
            var hook = new GameObject("Anzuelo").AddComponent<SpriteRenderer>(); hook.sprite = HookSprite(); hook.sortingOrder = 65; hook.transform.SetParent(go.transform);
            Sfx.Play(Sfx.Id.Swish, 0.9f, 0.1f);
            Vector2 tip = RodTip(), end = tip;
            float total = CastTime + BiteTime + back; bool bit = false;
            for (float t = 0f; t < total + (kind == 0 ? 0f : 0.15f); t += Time.deltaTime)
            {
                if (this != null) tip = RodTip();
                float sag;
                if (t < CastTime) { float k = t / CastTime; end = Vector2.Lerp(tip, at, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 0.9f; sag = 0.5f * (1f - k); }
                else
                {
                    if (!bit)
                    {
                        bit = true;
                        if (kind == 0) { Fx.Dust(at, Vector2.up, 3); WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.4f, "No pica…", new Color(0.8f, 0.85f, 0.9f)); }
                        else
                        {
                            Sfx.Play(Sfx.Id.Squelch, 0.9f, 0.1f); Sfx.Play(Sfx.Id.Rope, 0.7f);
                            if (kind == 1) Fx.Blood(at, (tip - at).normalized, 10f);
                            WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.7f, "¡PICÓ!", new Color(1f, 0.85f, 0.35f));
                        }
                    }
                    var now = NetworkTurnManager.Instance != null ? NetworkTurnManager.Instance.HookedAt(kind, id) : null;
                    end = kind == 0 ? Vector2.Lerp(at, tip, Mathf.Clamp01((t - CastTime - BiteTime) / back)) : now ?? end;
                    sag = t < CastTime + BiteTime ? 0.12f : 0.02f;
                }
                for (int i = 0; i < 12; i++) { float k = i / 11f; lr.SetPosition(i, Vector2.Lerp(tip, end, k) + Vector2.down * Mathf.Sin(k * Mathf.PI) * sag); }
                hook.transform.SetPositionAndRotation(end, Quaternion.Euler(0f, 0f, Mathf.Atan2(end.y - tip.y, end.x - tip.x) * Mathf.Rad2Deg + 90f));
                yield return null;
            }
            Destroy(go);
        }

        private static Material lineMat; private static Sprite hookSprite;
        private static Material LineMaterial() => lineMat != null ? lineMat : lineMat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
        private static Sprite HookSprite()
        {
            if (hookSprite != null) return hookSprite;
            string[] r = { "..o..", "..m..", "..m..", "..m.o", "m.m.m", "ommmo", ".ooo." };
            var t = new Texture2D(5, 7, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < 7; y++) for (int x = 0; x < 5; x++) t.SetPixel(x, 6 - y, r[y][x] == 'm' ? new Color(0.82f, 0.86f, 0.92f) : r[y][x] == 'o' ? new Color(0.2f, 0.2f, 0.26f) : Color.clear);
            t.Apply(false); hookSprite = Sprite.Create(t, new Rect(0, 0, 5, 7), new Vector2(0.5f, 0.3f), 32f); hookSprite.hideFlags = HideFlags.DontSave;
            return hookSprite;
        }
    }
}
