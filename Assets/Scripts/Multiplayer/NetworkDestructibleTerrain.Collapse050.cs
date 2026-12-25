using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  DERRUMBES (red). Un momento después de cada agujero, el servidor mira en otro
    ///  hilo qué tierra se ha quedado sin apoyo (<see cref="DestructibleTerrain.Unsupported"/>)
    ///  y, si se cae algo, manda a todos "derrumbe en este punto". Cada PC hace la misma
    ///  cuenta sobre su mapa, que es idéntico. Va por el mismo objeto de red que los
    ///  agujeros: todos lo hacen en el mismo orden. Lo que pilla debajo se lleva un golpe.
    /// </summary>
    public partial class NetworkDestructibleTerrain
    {
        private readonly List<(Vector2 at, float r, float when)> collapseQueue = new();
        private int slumpsInRow;
        private Task<List<int>> looking;
        private DestructibleTerrain.Snapshot lookingAt;
        private (Vector2 at, float r) lookingFor;

        /// <summary>Pruebas: derrumbes mandados en esta partida, y lo que tardó la última cuenta.</summary>
        public static int Slumps;

        /// <summary>¿Queda algo por mirar o por caer? (pruebas)</summary>
        public bool CollapseBusy => collapseQueue.Count > 0 || looking != null || (terrain != null && terrain.Slumping);

        /// <summary>(Servidor) Mira dentro de un momento si el agujero ha dejado algo colgando. <paramref name="r"/> 0 = sin tierra removida.</summary>
        public void QueueCollapseCheck(Vector2 at, float r)
        {
            if (!IsServer || !MatchRules.Collapse) return;
            // Muchos agujeros seguidos (racimo, túnel): con unos pocos basta, cada uno mira el mapa entero
            if (collapseQueue.Count >= 4) collapseQueue.RemoveAt(0);
            // Después de que se pose el escombro de la explosión
            collapseQueue.Add((at, r, Time.time + DestructibleTerrain.GrainFlight + 0.05f));
        }

        private void Update()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: NetworkDestructibleTerrain.Collapse050.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (!IsServer || terrain == null) return;
            if (looking != null) { if (looking.IsCompleted) CollapseLooked(); return; }
            if (collapseQueue.Count == 0 || terrain.Slumping || Time.time < collapseQueue[0].when) return;
            var (at, r, _) = collapseQueue[0];
            collapseQueue.RemoveAt(0);
            using var perfScope = PerfProbe.Time("Derrumbes: foto del mapa");
            var snap = terrain.TakeSnapshot(at, r);
            if (snap == null) return;
            lookingAt = snap; lookingFor = (at, r);
            looking = Task.Run(() => DestructibleTerrain.Unsupported(snap));
        }

        private void CollapseLooked()
        {
            using var perfScope = PerfProbe.Time("Derrumbes: calcular la caída");
            var task = looking; looking = null;
            var (at, r) = lookingFor;
            if (task.IsFaulted) { Debug.LogException(task.Exception); return; }
            // El mapa ha cambiado mientras tanto: se vuelve a mirar
            if (lookingAt.version != terrain.SolidVersion) { collapseQueue.Insert(0, (at, r, Time.time + 0.1f)); return; }
            if (task.Result.Count == 0 && r <= 0f) { slumpsInRow = 0; return; }
            var plan = terrain.PlanCollapse(at, r, task.Result);
            if (plan.moved < DestructibleTerrain.MinSlump) { terrain.DropPlan(); slumpsInRow = 0; return; }
            Slumps++;
            RecordSlump(at, r);
            SlumpClientRpc(at, r);
            // Lo que ha caído puede haber dejado otra cosa en el aire: se vuelve a mirar cuando se pose
            if (++slumpsInRow <= 4) collapseQueue.Add((at, 0f, Time.time + 0.2f)); else slumpsInRow = 0;
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                int px = terrain.CrushAt(plan, h.BodyCenter, 0.25f * Mathf.Max(0.5f, m.SizeMul.Value), out float when);
                if (px >= 60) StartCoroutine(Crush(h, px, when));
            }
        }

        /// <summary>¡Le cae la tierra encima! Más daño cuanta más.</summary>
        private IEnumerator Crush(NetworkHealth h, int px, float when)
        {
            yield return new WaitForSeconds(when);
            if (h == null || !h.IsSpawned || h.IsDead.Value) yield break;
            Vector2 b = h.BodyCenter;
            h.ApplyDamageServer(Mathf.Clamp(8 + px / 85, 8, 45), b, DamageType.Generic, b + Vector2.up, DamageCause.Aplastada);
        }

        [ClientRpc]
        private void SlumpClientRpc(Vector2 at, float r)
        {
            if (!LiveOk) return;
            var t = terrain != null ? terrain : FindFirstObjectByType<DestructibleTerrain>();
            var s = t != null ? t.Collapse(at, r) : null;
            if (s == null || s.moved < DestructibleTerrain.MinSlump) return;
            float big = Mathf.Clamp01(s.moved / 40000f);
            if (s.fallen > 300) { DestructibleTerrain.TrySampleColorAround(at + Vector2.down * (r + 0.3f), 0.4f, out var dirt); Fx.CollapseWarning(at + Vector2.up * r, Mathf.Clamp(s.w / 64f, 0.5f, 4f), dirt); }   // 0.99.21
            Sfx.Play(Sfx.Id.Rumble, Mathf.Lerp(0.35f, 1f, big * 3f), 0.1f);
            CameraFollow.Instance?.Shake(Mathf.Lerp(0.06f, 0.5f, big), Mathf.Min(1.6f, s.seconds));
            if (s.fallen > 2500) WorldDamagePopup.SpawnImpact(at + Vector2.up * (r + 0.5f), "¡SE DESPLOMA!", new Color(0.9f, 0.75f, 0.5f));
        }

        private void OnEnable() => DestructibleTerrain.SlumpLanded += SlumpDust;
        private void OnDisable() => DestructibleTerrain.SlumpLanded -= SlumpDust;

        /// <summary>Polvo donde se posa cada tanda de tierra.</summary>
        private void SlumpDust(DestructibleTerrain.Slump s, Rect zone, int px)
        {
            int n = Mathf.Clamp(px / 260, 1, 14);
            for (int i = 0; i < n; i++)
            {
                // Se busca la superficie: el polvo sale de donde pega la tierra, no de dentro
                Vector2 p = new Vector2(Random.Range(zone.xMin, zone.xMax), zone.yMax + 0.1f);
                for (int k = 0; k < 60 && p.y > zone.yMin && !DestructibleTerrain.IsSolidAtWorld(p); k++) p.y -= 0.12f;
                Fx.LandDust(p + Vector2.up * 0.08f, Mathf.Clamp(px / 900f, 0.5f, 2.2f), 0.6f);
                if (i % 2 == 0 && px > 200 && DestructibleTerrain.TrySampleColorAround(p + Vector2.down * 0.5f, 0.2f, out var dirt)) Fx.Rubble(p, Mathf.Clamp01(px / 2500f), dirt);   // 0.99.21
            }
            if (px < 1500) return;
            float big = Mathf.Clamp01(px / 15000f);
            Sfx.Play(Sfx.Id.BigExplosion, Mathf.Lerp(0.15f, 0.5f, big), 0.25f);
            CameraFollow.Instance?.Shake(Mathf.Lerp(0.12f, 0.5f, big), 0.3f);
        }
    }
}
