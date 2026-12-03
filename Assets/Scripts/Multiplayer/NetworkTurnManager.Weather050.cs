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
    ///   · Tornado: cruza el mapa de lado a lado; lo que pilla sube dando
    ///     vueltas y sale despedido por arriba. La X viaja por red
    ///     (<see cref="TornadoX"/>) para que todos lo dibujen en el mismo sitio.
    ///  La ola de calor, la helada y la noche no necesitan servidor (ver
    ///  <see cref="WeatherRules"/>, <see cref="Ratms.World.TerrainFeatures050"/>
    ///  y <see cref="NightOverlay"/>).
    /// </summary>
    public partial class NetworkTurnManager
    {
        /// <summary>Posición X del tornado (la mueve el servidor).</summary>
        public readonly NetworkVariable<float> TornadoX = new(0f);
        private float tornadoDir = 1f, nextTornadoTick, nextHail;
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
            var open = new List<NetworkHealth>();
            foreach (var h in LivingRats()) if (!Roofed(h.BodyCenter)) open.Add(h);
            if (open.Count == 0 || Random.value < 0.35f) return;
            var hit = open[Random.Range(0, open.Count)];
            hit.ApplyDamageServer(Random.Range(1, 4), hit.BodyCenter, DamageType.Generic, hit.BodyCenter + Vector2.up);
            hit.PushClientRpc(new Vector2(Random.Range(-0.8f, 0.8f), -0.3f), 0.15f);
            WeatherFxClientRpc(1, hit.BodyCenter);
        }

        private void TornadoTick()
        {
            if (weatherTerrain == null) weatherTerrain = FindFirstObjectByType<DestructibleTerrain>();
            var t = weatherTerrain;
            if (t == null) return;
            float x0 = t.transform.position.x + 3f, x1 = t.transform.position.x + t.WorldSize.x - 3f;
            if (!tornadoPlaced) { tornadoPlaced = true; TornadoX.Value = Mathf.Lerp(x0, x1, Random.Range(0.15f, 0.35f)); tornadoDir = 1f; }
            // Anda despacito (y a veces cambia de idea)
            float x = TornadoX.Value + tornadoDir * 1.15f * Time.deltaTime;
            if (x < x0 || x > x1 || Random.value < Time.deltaTime * 0.03f) tornadoDir = -tornadoDir;
            TornadoX.Value = Mathf.Clamp(x, x0, x1);

            if (Time.time < nextTornadoTick) return;
            nextTornadoTick = Time.time + 0.1f;
            float tx = TornadoX.Value;
            float baseY = Weather050.GroundBelow(tx, t);
            foreach (var h in new List<NetworkHealth>(LivingRats()))
            {
                Vector2 b = h.BodyCenter;
                float dx = b.x - tx;
                if (Mathf.Abs(dx) > 1.7f || b.y > baseY + 11f || b.y < baseY - 2f) continue;
                if (b.y > baseY + 7.5f)
                {
                    // Arriba del todo: ¡fuera! (con un rato de calma para no volver a cogerla al momento)
                    if (tornadoFling.TryGetValue(h, out float until) && Time.time < until) continue;
                    tornadoFling[h] = Time.time + 2.5f;
                    h.ApplyKnockbackClientRpc(new Vector2((dx >= 0f ? 1f : -1f) * Random.Range(6f, 9f), Random.Range(3f, 6f)), 0.9f);
                    WeatherFxClientRpc(2, b);
                    continue;
                }
                if (tornadoFling.TryGetValue(h, out float cd) && Time.time < cd) continue;
                h.PushClientRpc(new Vector2(-dx * 0.45f + tornadoDir * 0.35f, 1.15f), 0.3f);
            }
            foreach (var col in Physics2D.OverlapBoxAll(new Vector2(tx, baseY + 5f), new Vector2(3.2f, 10f), 0f))
            {
                var body = col != null ? col.attachedRigidbody : null;
                if (body == null || body.bodyType != RigidbodyType2D.Dynamic || col.GetComponentInParent<NetworkHealth>() != null) continue;
                body.linearVelocity = new Vector2(body.linearVelocity.x + (tx - body.position.x) * 0.3f, Mathf.Max(body.linearVelocity.y, 6f));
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
                    Sfx.Play(Sfx.Id.Whack, 0.5f, 0.2f);
                    Fx.Sparks(at + Vector2.up * 0.5f, 8, new Color(0.9f, 0.95f, 1f, 1f), 1f, 3f);
                    if (Random.value < 0.4f) WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.1f, "¡AY, GRANIZO!", new Color(0.85f, 0.92f, 1f));
                    break;
                case 2:
                    Sfx.Play(Sfx.Id.Whoosh, 0.8f);
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.8f, "¡WIIIIII!", new Color(0.85f, 0.8f, 0.65f));
                    break;
            }
        }
    }
}
