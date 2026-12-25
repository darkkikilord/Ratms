using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.23 — BARRILES DE VERDAD. Miden como una rata, RUEDAN si los empujas (o les pilla la onda de una
    ///  explosión), avisan ARDIENDO antes de reventar y se hacen pedazos. El servidor dice cuándo empiezan a rodar
    ///  y dónde se paran; entre medias cada PC los mueve igual, porque la tierra es la misma.
    /// </summary>
    public partial class NetworkTurnManager
    {
        /// <summary>Pruebas: empujones, barriles que han ardido y ratas atropelladas.</summary>
        public static int BarrelRolls, BarrelFires, BarrelHits;
        private const float HalfW = 0.36f, HalfH = 0.42f, BurnTime = 1.35f, RollSpeed = 2.7f;
        private float nextPush; private readonly List<Item> rollers = new();

        private static float Extent(float ang) { float r = ang * Mathf.Deg2Rad; return Mathf.Abs(Mathf.Cos(r)) * HalfH + Mathf.Abs(Mathf.Sin(r)) * HalfW; }
        private static Vector2 BarrelCenter(Item it) => it.pos + Vector2.up * Extent(it.ang);
        /// <summary>¿Hay barriles a punto de reventar? (el turno espera)</summary>
        private bool BarrelsPending { get { if (pendingBlasts.Count > 0) return true; foreach (var it in items.Values) if (!it.gone && it.boomAt > 0f) return true; return false; } }

        private void DressBarrel(Item it)
        {
            var go = new GameObject("dibujo"); go.transform.SetParent(it.view.transform, false);
            it.body = go.AddComponent<SpriteRenderer>(); GameLights.Light(it.body); it.body.sprite = ItemArt.Barrel(); it.body.sortingOrder = 45;
            it.box = it.view.AddComponent<BoxCollider2D>(); BarrelBox(it); BarrelPose(it);
        }
        private static void BarrelBox(Item it)
        {
            bool lying = Mathf.Abs(Mathf.Sin(it.ang * Mathf.Deg2Rad)) > 0.5f; Vector2 s = lying ? new Vector2(HalfH, HalfW) : new Vector2(HalfW, HalfH);
            it.box.size = s * 2f - new Vector2(0.1f, 0.06f); it.box.offset = new Vector2(0f, s.y);
        }
        private static void BarrelPose(Item it)
        {
            if (it.view == null || it.body == null) return;
            it.view.transform.position = it.pos;
            float hot = it.boomAt > 0f ? 1f - Mathf.Clamp01((it.boomAt - Time.time) / BurnTime) : 0f;
            Vector2 shake = hot > 0f ? Random.insideUnitCircle * (0.012f + 0.035f * hot) : Vector2.zero; float puff = 1f + 0.14f * hot * hot;
            it.body.transform.localPosition = Vector2.up * Extent(it.ang) + shake; it.body.transform.localRotation = Quaternion.Euler(0f, 0f, it.ang); it.body.transform.localScale = new Vector3(puff, puff, 1f);
            it.body.color = hot > 0f && (int)(Time.time * (8f + 14f * hot)) % 2 == 0 ? new Color(1f, 0.62f, 0.42f) : Color.white;
        }

        private static bool Surface(float x, float from, float to, out float y)
        {
            y = from; if (DestructibleTerrain.IsSolidAtWorld(new Vector2(x, from))) return false;
            for (; y > to; y -= 1f / 32f) if (DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y - 1f / 32f))) return true;
            return false;
        }

        private void BarrelTick(Item it, float dt)
        {
            bool ground = DestructibleTerrain.IsSolidAtWorld(it.pos + Vector2.down * 0.04f);
            if (!ground)
            {
                it.landed = false; it.fall = Mathf.Min(it.fall + 15f * dt, 12f); it.pos.y -= it.fall * dt;
                if (Mathf.Abs(it.vx) > 0.01f && !DestructibleTerrain.IsSolidAtWorld(BarrelCenter(it) + Vector2.right * (Mathf.Sign(it.vx) * HalfW))) it.pos.x += it.vx * dt;
                for (int k = 0; k < 16 && DestructibleTerrain.IsSolidAtWorld(it.pos); k++) it.pos.y += 1f / 32f;
            }
            else if (!it.landed)
            {
                if (it.fall > 3f) { Sfx.Play(Sfx.Id.Metal, 0.5f, 0.1f); Fx.LandDust(it.pos, 0.12f); }
                it.landed = true; it.fall = 0f;
            }
            if (it.rolling)
            {
                if (it.landed)
                {
                    float slope = 0f;
                    if (Surface(it.pos.x - 0.28f, it.pos.y + 0.4f, it.pos.y - 0.4f, out float l) && Surface(it.pos.x + 0.28f, it.pos.y + 0.4f, it.pos.y - 0.4f, out float r)) slope = Mathf.Clamp((l - r) / 0.56f, -1f, 1f);
                    it.vx = Mathf.Clamp(it.vx + slope * 7f * dt, -5.5f, 5.5f); it.vx = Mathf.MoveTowards(it.vx, 0f, 1.5f * dt);
                    float x = it.pos.x + it.vx * dt;
                    if (DestructibleTerrain.IsSolidAtWorld(new Vector2(x + Mathf.Sign(it.vx) * HalfW, it.pos.y + 0.55f))) { it.vx *= -0.35f; if (Mathf.Abs(it.vx) > 0.4f) Sfx.Play(Sfx.Id.Metal, 0.35f, 0.15f); }
                    else if (Surface(x, it.pos.y + 0.3f, it.pos.y - 0.14f, out float y)) it.pos = new Vector2(x, y);
                    else if (!DestructibleTerrain.IsSolidAtWorld(new Vector2(x, it.pos.y + 0.3f))) it.pos.x = x;   // se acaba el suelo: cae
                    else it.vx *= -0.35f;
                    if (Mathf.Abs(it.vx) > 1f && Time.time > it.nextFx) { it.nextFx = Time.time + 0.16f; Fx.RunDust(it.pos, Mathf.Sign(it.vx)); Sfx.Play(Sfx.Id.Rumble, 0.07f, 0.2f); }
                }
                it.ang -= it.vx * dt / 0.4f * Mathf.Rad2Deg;
                if (it.landed && Mathf.Abs(it.vx) < 0.3f)
                {
                    float rest = Mathf.Round(it.ang / 90f) * 90f; it.ang = Mathf.MoveTowards(it.ang, rest, 200f * dt);
                    if (Mathf.Abs(it.ang - rest) < 0.5f) { it.ang = Mathf.Repeat(rest, 360f); it.vx = 0f; it.rolling = false; BarrelBox(it); if (IsServer) BarrelRestClientRpc(it.id, it.pos, it.ang); }
                }
            }
            // Vuelve a ser macizo cuando ya no pilla a nadie dentro
            if (it.box != null && it.box.isTrigger && !it.rolling) { bool free = true; foreach (var m in NetworkPlayerMovement.All) if (m != null && m.Health != null && !m.Health.IsDead.Value && Vector2.Distance(m.Health.BodyCenter, BarrelCenter(it)) < 0.62f) free = false; if (free) it.box.isTrigger = false; }
            if (it.boomAt > 0f)
            {
                float k = 1f - Mathf.Clamp01((it.boomAt - Time.time) / BurnTime); Vector2 c = BarrelCenter(it);
                if (Time.time > it.nextHiss) { it.nextHiss = Time.time + 0.045f; Fx.BarrelHiss(c + new Vector2(Random.Range(-0.12f, 0.12f), HalfH * 0.7f), k); }
                GameLights.Add(c, 2.6f + 1.6f * k, GameLights.Fire, 0.9f + 0.6f * k);
            }
            BarrelPose(it);
        }

        // ---------------------------------------------------------------- empujar
        /// <summary>(Cada PC) ¿La rata que llevo va andando contra un barril?</summary>
        private void PushTick()
        {
            if (Time.time < nextPush) return;
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || !m.IsOwner || !m.CanControlNow || Mathf.Abs(m.WalkInput) < 0.3f || m.Health == null) continue;
                Vector2 b = m.Health.BodyCenter; float s = Mathf.Sign(m.WalkInput);
                foreach (var it in items.Values)
                {
                    if (it.gone || it.kind != ItemKind.Barrel) continue;
                    Vector2 d = BarrelCenter(it) - b;
                    if (d.x * s < 0.1f || d.x * s > 0.86f || Mathf.Abs(d.y) > 0.5f) continue;
                    nextPush = Time.time + 0.18f; PushBarrelServerRpc(it.id, s > 0f); return;
                }
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void PushBarrelServerRpc(int id, bool right, ServerRpcParams rpc = default)
        {
            var cur = CurrentRat;
            if (cur == null || !IsTurnOf(rpc.Receive.SenderClientId) || !items.TryGetValue(id, out var it) || it.gone || it.kind != ItemKind.Barrel || cur.Health == null) return;
            if (Vector2.Distance(cur.Health.BodyCenter, BarrelCenter(it)) > 1.5f) return;
            it.pusher = cur; RollServer(it, Mathf.MoveTowards(it.vx, right ? RollSpeed : -RollSpeed, 1.5f));
        }

        private void RollServer(Item it, float vx) { it.hit ??= new HashSet<NetworkHealth>(); if (!it.rolling) it.hit.Clear(); BarrelRolls++; BarrelRollClientRpc(it.id, it.pos, vx, it.ang); }

        [ClientRpc]
        private void BarrelRollClientRpc(int id, Vector2 pos, float vx, float ang)
        {
            if (!items.TryGetValue(id, out var it) || it.gone) return;
            if (!it.rolling) { Sfx.Play(Sfx.Id.Metal, 0.3f, 0.1f); it.ang = ang; it.pos = pos; } else if (Vector2.Distance(it.pos, pos) > 0.35f) it.pos = pos;
            it.vx = vx; it.rolling = true; if (it.box != null) it.box.isTrigger = true;
        }
        [ClientRpc]
        private void BarrelRestClientRpc(int id, Vector2 pos, float ang)
        {
            if (!items.TryGetValue(id, out var it) || it.gone) return;
            it.pos = pos; it.ang = ang; it.vx = 0f; it.rolling = false; if (it.box != null) BarrelBox(it);
        }

        // ---------------------------------------------------------------- arder y atropellar (servidor)
        private void BarrelsServerTick()
        {
            Item boom = null;
            foreach (var it in items.Values)
            {
                if (it.gone || it.kind != ItemKind.Barrel) continue;
                if (it.boomAt > 0f && Time.time >= it.boomAt) { boom = it; continue; }
                if (!it.rolling || Mathf.Abs(it.vx) < 2f || it.hit == null) continue;
                rollers.Add(it);
            }
            foreach (var it in rollers)
            {
                Vector2 c = BarrelCenter(it);
                foreach (var h in LivingRats())
                {
                    Vector2 d = h.BodyCenter - c; if (d.x * it.vx <= 0f || Mathf.Abs(d.x) > 0.66f || Mathf.Abs(d.y) > 0.6f || it.pusher != null && h == it.pusher.Health || !it.hit.Add(h)) continue;
                    BarrelHits++; h.ApplyDamageServer(6, h.BodyCenter, DamageType.Generic, c); h.ApplyKnockbackClientRpc(new Vector2(it.vx * 1.2f, 3.4f), 0.3f); it.vx *= 0.6f; break;
                }
            }
            rollers.Clear();
            if (boom == null) return;
            boom.gone = true; pendingBlasts.Add((Time.time, BarrelCenter(boom))); RemoveItemClientRpc(boom.id, "", Color.white);
        }

        private void IgniteBarrelServer(Item it) { if (it.boomAt > 0f) return; BarrelFires++; BarrelBurnClientRpc(it.id); }
        [ClientRpc]
        private void BarrelBurnClientRpc(int id)
        {
            if (!items.TryGetValue(id, out var it) || it.gone) return;
            it.boomAt = Time.time + BurnTime; Sfx.Play(Sfx.Id.Flame, 0.7f, 0.1f);
        }

        /// <summary>(Servidor) La onda de una explosión que no llega a reventarlo lo echa a rodar.</summary>
        private void NudgeBarrelServer(Item it, Vector2 from, float radius)
        {
            Vector2 d = BarrelCenter(it) - from; float far = radius * 1.9f + 0.8f, m = d.magnitude; if (m > far) return;
            it.pusher = null; RollServer(it, Mathf.Sign(d.x == 0f ? 1f : d.x) * Mathf.Lerp(4.2f, 1.2f, m / far));
        }

        /// <summary>Lo que se ve al desaparecer: al agua, flota; si no, a pedazos.</summary>
        private void BarrelGone(Item it)
        {
            var sea = WaterDeathZone.Current;
            if (sea != null && it.pos.y < sea.SurfaceY) { Fx.Splash(new Vector2(it.pos.x, sea.SurfaceY)); SeaFloaters.Add(ItemArt.Barrel(), it.pos.x, it.vx, 0.1f, 75f); }
            else Fx.BarrelBurst(BarrelCenter(it));
        }

        // Para las pruebas
        public Vector2? TestBarrel(int id) => items.TryGetValue(id, out var it) && !it.gone ? it.pos : null;
        public bool TestBarrelBurning(int id) => items.TryGetValue(id, out var it) && it.boomAt > 0f;
        public void TestIgniteBarrel(int id) { if (items.TryGetValue(id, out var it)) IgniteBarrelServer(it); }
        public void TestRoll(int id, float vx) { if (items.TryGetValue(id, out var it)) RollServer(it, vx); }
    }
}
