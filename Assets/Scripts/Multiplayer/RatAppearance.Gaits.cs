using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.21 — CADA UNA ANDA A SU MANERA. La gorda retumba, la coja va a saltitos, la enana corre
    ///  como si debiera dinero, la patilarga da zancadas y la salchicha culebrea. Es solo dibujo:
    ///  la velocidad de verdad la sigue poniendo <see cref="RatLook.BodyStats"/>.
    /// </summary>
    public partial class RatAppearance
    {
        public enum Gait : byte { Normal, Heavy, Hop, Scurry, Stride, Wiggle }
        /// <summary>Pruebas: pisotones, saltitos.</summary>
        public static int Stomps, Hops;
        private int lastStep = -1;
        private float gaitLift, gaitLean;

        public Gait GaitNow
        {
            get
            {
                var b = Style.build;
                if (Look.pegLeg || b.legs == -1 || (health != null && health.LegsLost == 1)) return Gait.Hop;
                float size = movement != null ? movement.Body.visual : Look.Stats.visual;
                if (size > 0f && size < 0.85f) return Gait.Scurry;
                if (size > 1.15f || b.wide + b.belly >= 7) return Gait.Heavy;
                if (b.legLen >= 4) return Gait.Stride;
                return Look.body switch
                {
                    RatLook.BodyType.Gorda or RatLook.BodyType.Bola or RatLook.BodyType.Gigante => Gait.Heavy,
                    RatLook.BodyType.Enana => Gait.Scurry,
                    RatLook.BodyType.Patilarga => Gait.Stride,
                    RatLook.BodyType.Salchicha => Gait.Wiggle,
                    _ => Gait.Normal,
                };
            }
        }

        /// <summary>A qué ritmo mueve las patas.</summary>
        private float GaitPace() => GaitNow switch { Gait.Heavy => 0.72f, Gait.Hop => 0.85f, Gait.Scurry => 1.9f, Gait.Stride => 0.68f, _ => 1f } * (movement != null && movement.SizeMul.Value > 1.2f ? 1f / Mathf.Sqrt(movement.SizeMul.Value) : 1f);   // 0.99.26: las grandes, a paso lento

        /// <summary>Andando: cuánto sube el cuerpo, cuánto se inclina y qué pasa en cada pisada.</summary>
        private void GaitTick(bool walking)
        {
            gaitLift = gaitLean = 0f;
            if (!walking) { lastStep = -1; return; }
            float t = animTime * 0.5f, side = Mathf.Sin(t * Mathf.PI);   // t: una pisada por unidad
            int step = Mathf.FloorToInt(t); bool foot = step != lastStep && lastStep >= 0; lastStep = step;
            Vector2 feet = sr != null ? (Vector2)sr.transform.position : (Vector2)transform.position;
            switch (GaitNow)
            {
                case Gait.Heavy:
                    gaitLift = Mathf.Abs(side) * 0.035f; gaitLean = side * 7f;
                    if (!foot) break;
                    stretchVel -= 2.4f; Stomps++;
                    Fx.LandDust(feet, 0.05f);
                    Sfx.Play(Sfx.Id.Thud, 0.16f, 0.15f);
                    var tm = NetworkTurnManager.Instance;
                    if (tm != null && tm.CurrentRatId.Value == movement.NetworkObjectId) CameraFollow.Instance?.Shake(0.025f, 0.1f);
                    break;
                case Gait.Hop:
                    gaitLift = Mathf.Abs(side) * 0.13f; gaitLean = -5f + Mathf.Abs(side) * 9f;
                    if (foot) { stretchVel -= 1.9f; Hops++; Sfx.Play(Sfx.Id.Tap, 0.18f, 0.2f); }
                    break;
                case Gait.Scurry: gaitLean = -11f; gaitLift = Mathf.Abs(side) * 0.02f; if (foot && step % 3 == 0) Fx.LandDust(feet, 0f); break;
                case Gait.Stride: gaitLift = Mathf.Abs(side) * 0.075f; gaitLean = side * 3f; break;
                case Gait.Wiggle: gaitLean = side * 6f; gaitLift = Mathf.Abs(Mathf.Cos(t * Mathf.PI)) * 0.025f; break;
            }
        }
    }
}
