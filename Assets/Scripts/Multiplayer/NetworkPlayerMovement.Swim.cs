using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.3 — NADAR en el agua quieta (<see cref="WaterPools"/>; el mar sigue
    ///  matando). Con el cuerpo dentro la rata va más lenta y se hunde despacio; cada
    ///  toque de salto es una BRAZADA hacia arriba, así que se puede salir de un hoyo
    ///  inundado. Si no nada, se va al fondo y se ahoga.
    ///  Solo lo calcula el dueño de la rata, como el resto de su física.
    /// </summary>
    public partial class NetworkPlayerMovement
    {
        private const float StrokeSpeed = 3.6f, StrokeEvery = 0.3f, SinkSpeed = 1.5f;
        private float nextStroke, nextRipple;
        private bool wasInPool;

        /// <summary>¿Tiene el cuerpo metido en un charco hondo?</summary>
        public bool InPool => WaterPools.Count > 0 && health != null && WaterPools.IsWater(health.BodyCenter);

        /// <summary>Lo llama Update al pulsar salto: true = ha sido una brazada (no un salto).</summary>
        private bool TrySwimStroke(bool grounded)
        {
            if (rb == null || Time.time < nextStroke || !InPool) return false;
            if (grounded && !WaterPools.IsWater(health.BodyCenter + Vector2.up * 0.3f)) return false;   // hace pie: salto normal
            nextStroke = Time.time + StrokeEvery;
            var v = rb.linearVelocity;
            bool top = !WaterPools.IsWater(health.BodyCenter + Vector2.up * 0.35f);
            v.y = Mathf.Max(v.y, top ? StrokeSpeed * 1.45f : StrokeSpeed);   // en la superficie coge impulso para salir
            rb.linearVelocity = v;
            climbAssistUntil = Time.time + 0.25f;
            Fx.Bubbles(health.BodyCenter + Vector2.down * 0.2f, 4);
            Sfx.Play(Sfx.Id.Plip, 0.5f, 0.2f);
            return true;
        }

        /// <summary>Freno del agua (después del movimiento normal).</summary>
        private void SwimFixedTick()
        {
            if (!InPool) return;
            var v = rb.linearVelocity;
            v.x *= Mathf.Exp(-3.2f * Time.fixedDeltaTime);
            if (v.y < -SinkSpeed) v.y = Mathf.Lerp(v.y, -SinkSpeed, 1f - Mathf.Exp(-14f * Time.fixedDeltaTime));
            rb.linearVelocity = v;
        }

        /// <summary>(Todos) Chapoteo al entrar y al salir, y ondas al moverse.</summary>
        private void PoolSplashTick()
        {
            if (WaterPools.Count == 0 && !wasInPool) return;
            if (health == null) return;
            bool now = WaterPools.IsWater(health.BodyCenter + Vector2.down * 0.15f);
            if (now != wasInPool)
            {
                wasInPool = now;
                Fx.PoolSplash(health.BodyCenter + Vector2.down * 0.1f, now ? 1f : 0.6f);
            }
            else if (now && rb != null && Mathf.Abs(rb.linearVelocity.x) > 0.6f && Time.time >= nextRipple)
            {
                nextRipple = Time.time + 0.18f;
                Fx.PoolSplash(health.BodyCenter + Vector2.down * 0.1f, 0.2f);
            }
        }
    }
}
