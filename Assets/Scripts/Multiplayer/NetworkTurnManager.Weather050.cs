using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — LO QUE HACEN LOS CLIMAS NUEVOS (servidor):
    ///   · Lluvia ácida: al acabar cada turno, las ratas SIN TECHO pierden 3.
    ///   · Granizo: de vez en cuando una piedra de hielo le da a una rata al
    ///     descubierto (1-3 y un empujoncito).
    ///   · Tornado: cruza el mapa por el fondo y arrastra a todas por igual, sin mirar el terreno
    ///     (<see cref="TornadoX"/>) para que todos lo dibujen en el mismo sitio.
    ///  La ola de calor, la helada y la noche no necesitan servidor (ver
    ///  <see cref="WeatherRules"/>, <see cref="Ratms.World.TerrainFeatures050"/>
    ///  y <see cref="NightOverlay"/>).
    /// </summary>
    public partial class NetworkTurnManager
    {
        /// <summary>Posición X del tornado (la mueve el servidor).</summary>
        public readonly NetworkVariable<float> TornadoX = new(0f);
        private float tornadoDir = 1f, nextTornadoTick, lastTornadoTick, nextHail;
        private bool tornadoPlaced;
        private DestructibleTerrain weatherTerrain;
        private readonly Dictionary<NetworkHealth, float> tornadoFling = new();

        /// <summary>¿Hay tierra encima de este punto (techo)? Cuevas, túneles, salientes...</summary>
        public static bool Roofed(Vector2 p)
        {
            var t = Object.FindFirstObjectByType<DestructibleTerrain>();
            float top = t != null ? t.transform.position.y + t.WorldSize.y : p.y + 30f;
            for (float y = p.y + 0.55f; y < top; y += 0.2f)
                if (DestructibleTerrain.IsSolidAtWorld(new Vector2(p.x, y))) return true;
            return false;
        }

        private static IEnumerable<NetworkHealth> LivingRats()
        {
            foreach (var m in Object.FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h != null && h.IsSpawned && !h.IsDead.Value) yield return h;
            }
        }

        /// <summary>(Servidor) Fin de turno: la lluvia ácida quema a las que están al raso.</summary>
        private void WeatherTurnEnd()
        {
            if (WeatherFx.Current != Weather.Acido) return;
            foreach (var h in new List<NetworkHealth>(LivingRats()))
            {
                if (Roofed(h.BodyCenter)) continue;
                h.ApplyDamageServer(3, h.BodyCenter, DamageType.Acid, h.BodyCenter + Vector2.up);
                WeatherFxClientRpc(0, h.BodyCenter);
            }
        }

        /// <summary>(Servidor) Granizo y tornado, mientras se juega.</summary>
        private void WeatherServerUpdate()
        {
            if (!gameStarted || GameEnded.Value) return;
            var w = WeatherFx.Current;
            if (w == Weather.Granizo) HailTick();
            if (w == Weather.Tornado) TornadoTick();
        }

        private void HailTick()
        {
            if (Time.time < nextHail) return;
            nextHail = Time.time + Random.Range(0.7f, 1.4f);
            // 0.99.21: un pedrusco que abolla el suelo, lejos de las ratas
            if (Random.value < 0.5f) StartCoroutine(HailDent());
            var open = new List<NetworkHealth>();
            foreach (var h in LivingRats()) if (!Roofed(h.BodyCenter)) open.Add(h);
            if (open.Count == 0 || Random.value < 0.35f) return;
            StartCoroutine(HailHit(open[Random.Range(0, open.Count)]));
        }

        /// <summary>Pruebas: abolladuras que ha dejado el granizo.</summary>
        public static int HailDents;
        private System.Collections.IEnumerator HailDent()
        {
            var t = DestructibleTerrain.First; if (t == null) yield break;
            float x = t.transform.position.x + Random.Range(0.04f, 0.96f) * t.WorldSize.x, y = Weather050.GroundBelow(x, t);
            var at = new Vector2(x, y); if (!DestructibleTerrain.IsSolidAtWorld(at)) yield break;   // el mar
            foreach (var h in LivingRats()) if (Vector2.Distance(h.BodyCenter, at) < 1.4f) yield break;
            HailAimClientRpc(at, 0.2f);
            yield return new WaitForSeconds(0.35f);
            NetworkDestructibleTerrain.Instance?.ServerTunnel(at + Vector2.up * 0.1f, 0.2f); HailDents++;
        }
        [ClientRpc] private void HailAimClientRpc(Vector2 at, float size) => HailFx.Aim(at, size);

        private System.Collections.IEnumerator HailHit(NetworkHealth hit)
        {
            HailAimClientRpc(hit.BodyCenter + Vector2.up * 0.3f, 0.17f);
            yield return new WaitForSeconds(0.35f);
            if (hit == null || !hit.IsSpawned || hit.IsDead.Value || Roofed(hit.BodyCenter)) yield break;
            hit.ApplyDamageServer(Random.Range(1, 4), hit.BodyCenter, DamageType.Generic, hit.BodyCenter + Vector2.up, DamageCause.Granizo);
            hit.PushClientRpc(new Vector2(Random.Range(-0.8f, 0.8f), -0.3f), 0.15f);
            WeatherFxClientRpc(1, hit.BodyCenter);
        }

        /// <summary>Hasta dónde agarra a cada lado del centro (u). Igual a cualquier altura.</summary>
        public const float TornadoReach = 2.3f;
        private readonly Dictionary<NetworkHealth, float> tornadoSince = new();

        /// <summary>
        ///  0.84 — (Servidor) El tornado va al FONDO: no mira el terreno para nada.
        ///  Cruza el mapa de punta a punta y arrastra igual a la que está en una
        ///  colina que a la del fondo de un hoyo o de una cueva: la levanta, se la
        ///  lleva con él y, al cabo de un rato, la escupe hacia delante.
        /// </summary>
        private void TornadoTick()
        {
            if (weatherTerrain == null) weatherTerrain = FindFirstObjectByType<DestructibleTerrain>();
            var t = weatherTerrain;
            if (t == null) return;
            float x0 = t.transform.position.x + 2f, x1 = t.transform.position.x + t.WorldSize.x - 2f;
            if (!tornadoPlaced) { tornadoPlaced = true; tornadoDir = Random.value < 0.5f ? 1f : -1f; TornadoX.Value = tornadoDir > 0f ? x0 : x1; }
            float x = TornadoX.Value + tornadoDir * 1.9f * Time.deltaTime;
            if (x < x0 || x > x1) tornadoDir = -tornadoDir;   // solo da la vuelta en los bordes: nadie se libra
            TornadoX.Value = Mathf.Clamp(x, x0, x1);

            if (Time.time < nextTornadoTick) return;
            nextTornadoTick = Time.time + 0.1f;
            // 1.0: el empujón va por TIEMPO, no por tic: con pocos FPS los tics llegan tarde y la gravedad ganaba
            float gone = Mathf.Clamp(Time.time - lastTornadoTick, 0.02f, 0.3f);
            lastTornadoTick = Time.time;
            float tx = TornadoX.Value;
            foreach (var h in new List<NetworkHealth>(LivingRats()))
            {
                float dx = h.BodyCenter.x - tx;
                if (Mathf.Abs(dx) > TornadoReach) { tornadoSince.Remove(h); continue; }
                if (tornadoFling.TryGetValue(h, out float calm) && Time.time < calm) continue;
                if (!tornadoSince.TryGetValue(h, out float since)) { tornadoSince[h] = since = Time.time; WeatherFxClientRpc(2, h.BodyCenter); }
                if (Time.time - since > 2.2f)
                {
                    // ¡Fuera! (con un rato de calma para no volver a cogerla al momento)
                    tornadoSince.Remove(h);
                    tornadoFling[h] = Time.time + 4f;
                    h.ApplyKnockbackClientRpc(new Vector2(tornadoDir * Random.Range(5f, 8f), Random.Range(3f, 5f)), 0.9f);
                    continue;
                }
                // Tira hacia el centro, la sube y la lleva en la dirección en que avanza
                h.PushClientRpc(new Vector2((-dx * 5f + tornadoDir * 6f) * gone, 14f * gone), 0.4f);
            }
            var mid = new Vector2(tx, t.transform.position.y + t.WorldSize.y * 0.5f);
            foreach (var col in Physics2D.OverlapBoxAll(mid, new Vector2(TornadoReach * 2f, t.WorldSize.y + 8f), 0f))
            {
                var body = col != null ? col.attachedRigidbody : null;
                if (body == null || body.bodyType != RigidbodyType2D.Dynamic || col.GetComponentInParent<NetworkHealth>() != null) continue;
                body.linearVelocity = new Vector2(body.linearVelocity.x + (tx - body.position.x) * 0.3f + tornadoDir * 0.4f, Mathf.Max(body.linearVelocity.y, 6f));
            }
        }

        /// <summary>0 = ácido quema · 1 = granizo le da · 2 = el tornado la escupe.</summary>
        [ClientRpc]
        private void WeatherFxClientRpc(byte kind, Vector2 at)
        {
            switch (kind)
            {
                case 0:
                    Sfx.Play(Sfx.Id.Burn, 0.6f, 0.2f);
                    Fx.Sparks(at + Vector2.up * 0.3f, 6, new Color(0.7f, 1f, 0.2f, 1f), 0.5f, 2f);
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.2f, "¡ÁCIDO!", new Color(0.75f, 1f, 0.25f));
                    break;
                case 1:
                    NetworkPlayerMovement under = null; foreach (var m in NetworkPlayerMovement.All) if (m != null && Vector2.Distance(m.transform.position, at) < 0.8f) under = m;
                    bool metal = HailFx.MetalHat(under);
                    Sfx.Play(metal ? Sfx.Id.Metal : Sfx.Id.Wood, 0.55f, 0.2f);
                    Fx.Sparks(at + Vector2.up * 0.5f, 8, new Color(0.9f, 0.95f, 1f, 1f), 1f, 3f);
                    if (metal) WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.1f, "¡CLONC!", new Color(0.85f, 0.92f, 1f));
                    else if (Random.value < 0.4f) WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.1f, "¡AY, GRANIZO!", new Color(0.85f, 0.92f, 1f));
                    break;
                case 2:
                    Sfx.Play(Sfx.Id.Whoosh, 0.8f);
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.8f, "¡WIIIIII!", new Color(0.85f, 0.8f, 0.65f));
                    break;
            }
        }
    }
}
