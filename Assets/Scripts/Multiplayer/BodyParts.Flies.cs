using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.23 — LOS RESTOS ESTÁN AHÍ: se apartan cuando pasas por encima, crían moscas, hacen charco de sangre y flotan un rato en el mar. Local y sin red.</summary>
    public partial class BodyParts
    {
        /// <summary>Pruebas: patadas que se han llevado y espantadas de moscas.</summary>
        public static int Nudges, Scares;
        public static int FlyCount { get { if (instance == null) return 0; int n = 0; foreach (var s in instance.swarms) n += s.flies.Count; return n; } }

        private class FlyBug { public Transform t; public Vector2 at, vel; public float seed; }
        private class Swarm { public Bit on; public readonly List<FlyBug> flies = new(); public float scared; }
        private const int MaxSwarms = 9;
        private readonly List<Swarm> swarms = new();
        private static System.Collections.Generic.IReadOnlyList<NetworkPlayerMovement> rats => NetworkPlayerMovement.All; private float nextSwarm, nextKickSound;

        private void FleshTick(float dt)
        {
            foreach (var r in rats) if (Alive(r)) Walked(r);
            if (Time.time >= nextSwarm && Fx.GoreOn) { nextSwarm = Time.time + 0.7f; NewSwarm(); }
            for (int i = swarms.Count - 1; i >= 0; i--) SwarmTick(i, dt);
        }

        private static bool Alive(NetworkPlayerMovement r) => r != null && r.IsSpawned && r.Health != null && !r.Health.IsDead.Value;

        /// <summary>Una rata andando los aparta con las patas.</summary>
        private void Walked(NetworkPlayerMovement r)
        {
            Vector2 p = r.transform.position; float v = r.transform.position.x - (lastX.TryGetValue(r, out float x) ? x : p.x); lastX[r] = p.x;
            float speed = v / Mathf.Max(Time.deltaTime, 0.001f); if (Mathf.Abs(speed) < 0.6f || Mathf.Abs(speed) > 25f) return;
            float dir = Mathf.Sign(speed);
            foreach (var b in bits)
            {
                if (!b.resting || b.fade >= 0f || Time.time < b.nextNudge) continue;
                Vector2 d = b.pos - p; if (Mathf.Abs(d.y) > 0.55f || d.x * dir < -0.1f || d.x * dir > 0.36f) continue;
                float light = Mathf.InverseLerp(0.34f, 0.05f, b.radius); b.nextNudge = Time.time + 0.35f; Nudges++;
                b.vel = new Vector2(dir * Random.Range(1.4f, 2.2f + light), Random.Range(1.1f, 1.7f + light)); b.spin = -dir * Random.Range(160f, 380f + 260f * light); b.bounces = 1; b.resting = false;
                if (Fx.GoreOn && b.age < 40f) Fx.Drip(b.pos);
                if (Time.time >= nextKickSound) { nextKickSound = Time.time + 0.18f; Sfx.Plop(2.6f); }
            }
        }
        private readonly Dictionary<NetworkPlayerMovement, float> lastX = new();

        /// <summary>El trozo que sangra va haciendo su charquito.</summary>
        private static void Bleeding(Bit b, float dt)
        {
            if (b.bleed <= 0f || !Fx.GoreOn) return;
            b.bleed -= dt; if (Time.time < b.nextStain) return;
            b.nextStain = Time.time + 0.4f; b.stain = Mathf.Min(b.stain + 1, 5);
            DestructibleTerrain.StainAtWorld(b.pos + new Vector2(Random.Range(-0.05f, 0.05f) * b.stain, -b.radius - 0.05f), new Color32(120, 10, 12, 255), 1 + b.stain / 2, 0.8f);
        }

        private void NewSwarm()
        {
            if (swarms.Count >= MaxSwarms || Storm.Level > 0.5f) return;   // con el temporal no hay mosca que aguante
            Bit best = null;
            foreach (var b in bits)
            {
                if (!b.resting || b.fade >= 0f || b.radius < 0.08f || Time.time - b.restFrom < 6f) continue;
                bool near = false; foreach (var s in swarms) if ((s.on.pos - b.pos).sqrMagnitude < 1.4f) { near = true; break; }
                if (!near && (best == null || b.radius > best.radius)) best = b;
            }
            if (best == null) return;
            var w = new Swarm { on = best }; int n = Random.Range(3, 6);
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("mosca"); go.transform.SetParent(transform, false); var sr = go.AddComponent<SpriteRenderer>(); GameLights.Light(sr); sr.sprite = ItemArt.Fly(); sr.sortingOrder = Order + 1;
                w.flies.Add(new FlyBug { t = go.transform, at = best.pos + new Vector2(Random.Range(-2f, 2f), Random.Range(1.2f, 2.2f)), seed = Random.value * 20f });
            }
            swarms.Add(w);
        }

        private void SwarmTick(int i, float dt)
        {
            var w = swarms[i]; bool gone = w.on.sr == null || w.on.fade >= 0f || w.on.sink >= 0f || !Fx.GoreOn || Storm.Level > 0.5f;
            bool shoo = !w.on.resting; if (!gone && !shoo) foreach (var r in rats) if (Alive(r) && ((Vector2)r.transform.position - w.on.pos).sqrMagnitude < 0.8f) { shoo = true; break; }
            if (shoo) { if (w.scared <= 0f) Scares++; w.scared = 1.6f; } else w.scared -= dt;
            foreach (var f in w.flies)
            {
                float t = Time.time * 5f + f.seed * 7f; bool sits = !gone && w.scared <= 0f && Mathf.Repeat(Time.time * 0.23f + f.seed, 1f) < 0.3f;   // de vez en cuando se posan
                Vector2 want = w.on.pos + (gone || w.scared > 0f ? new Vector2(Mathf.Sin(f.seed * 9f) * 1.7f, 1.5f + Mathf.Repeat(f.seed, 1f)) + (gone ? Vector2.up * 6f : Vector2.zero)
                    : sits ? new Vector2(Mathf.Sin(f.seed * 5f) * w.on.radius * 0.6f, w.on.radius * 0.7f) : new Vector2(Mathf.Sin(t) * 0.32f + Mathf.Sin(t * 2.7f) * 0.1f, 0.3f + Mathf.Cos(t * 1.4f) * 0.17f));
                f.vel = Vector2.Lerp(f.vel, (want - f.at) * 7f, 1f - Mathf.Exp(-9f * dt)); f.vel = Vector2.ClampMagnitude(f.vel, 5f); f.at += f.vel * dt;
                f.t.position = f.at + (sits ? Vector2.zero : Random.insideUnitCircle * 0.02f);
            }
            if (gone && (w.scared -= dt) < -2.5f) { foreach (var f in w.flies) Destroy(f.t.gameObject); swarms.RemoveAt(i); }
        }
    }
}
