using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.24 — El cuerpo en los golpes: coge impulso y se va detrás del bate, se agacha y sube en espiral con el puño, estocada, paladas, y tiembla con la lapa o encima de una mina.</summary>
    public partial class RatAppearance
    {
        public enum Move : byte { None, BatBack, BatHit, BatMiss, PunchBack, PunchUp, StabBack, Stab, Dig }
        /// <summary>Pruebas: lo más que se ha movido el cuerpo en un golpe.</summary>
        public static float TestMoveLean; public static int TestMoves;
        private Move move; private float moveAt = -9f, moveLen = 1f, moveSide = 1f, spiral, nextSpiral, nextDigPuff; private Vector2 moveDir;
        private float dreadUntil, nextSweat, nextLimpetFace;

        public void DoMove(Move m, float seconds, Vector2 dir)
        {
            move = m; moveAt = Time.time; moveLen = Mathf.Max(0.05f, seconds); moveDir = dir; if (Mathf.Abs(dir.x) > 0.05f) moveSide = Mathf.Sign(dir.x); else moveSide = movement != null && movement.FacingRight ? 1f : -1f; TestMoves++;
            if (m is Move.BatBack or Move.PunchBack or Move.StabBack) MakeFace(Face.Angry, seconds + 0.5f);
        }
        /// <summary>Lo que el arma se adelanta con el cuerpo (bayoneta y pala).</summary>
        public float ThrustNow
        {
            get
            {
                float t = Time.time - moveAt, k = t / moveLen; if (k > 1f) return 0f;
                return move == Move.StabBack ? -0.16f * k : move == Move.Stab ? 0.42f * Mathf.Sin(Mathf.Clamp01(k * 1.3f) * Mathf.PI) : move == Move.Dig ? 0.2f * Mathf.Sin(t * 34f) : 0f;
            }
        }
        public float DigAngle => move == Move.Dig && Time.time - moveAt < moveLen ? Mathf.Sin((Time.time - moveAt) * 34f + 1f) * 32f : 0f;
        /// <summary>Un susto de los de no moverse: ha pisado algo.</summary>
        public void Dread(float seconds) { dreadUntil = Time.time + seconds; MakeFace(Face.Panic, seconds + 0.1f); RatVoice.Say(this, RatVoice.Kind.Gulp, 0.9f); }

        /// <summary>true = el cuerpo está en un golpe (no se mezcla con lo demás).</summary>
        private bool ArmsTick(float dt)
        {
            var tr = sr.transform; Vector2 feet = tr.position; float t = Time.time;
            // La lapa: de los nervios, y cada vez más
            if (movement.HasLimpet.Value && health != null && !health.IsDead.Value)
            {
                int left = Mathf.Max(1, movement.LimpetTurns.Value); tr.position += Vector3.right * (Mathf.Sin(t * 58f) * (0.006f + 0.018f / left));
                if (t >= nextLimpetFace) { nextLimpetFace = t + 0.9f + left * 0.8f; MakeFace(Face.Panic, left == 1 ? 1.6f : 0.8f); if (left <= 2) Fx.Sweat(feet + Vector2.up * 0.75f * DrawScale); }
            }
            if (t < dreadUntil)
            {
                tr.position += new Vector3(Mathf.Sin(t * 71f) * 0.022f, 0f, 0f); var s = tr.localScale; s.y *= 1.04f; tr.localScale = s;
                if (t >= nextSweat) { nextSweat = t + 0.07f; Fx.Sweat(feet + Vector2.up * 0.78f * DrawScale); }
                return true;
            }
            if (move == Move.None) return false;
            float k = (t - moveAt) / moveLen; if (k >= 1f) { if (move == Move.BatMiss) { MakeFace(Face.Dizzy, 1.2f); stretchVel -= 3f; } if (move is Move.BatHit or Move.BatMiss or Move.PunchUp or Move.Stab or Move.Dig || t - moveAt > moveLen + 0.5f) move = Move.None; if (move == Move.None) return false; k = 1f; }
            var sc = tr.localScale; float lean = 0f, x = 0f, y = 0f;
            switch (move)
            {
                case Move.BatBack:   // echa el cuerpo atrás y se encoge
                    { float e = 1f - (1f - k) * (1f - k); lean = 24f * e; x = -0.13f * e; sc.y *= 1f - 0.13f * e; sc.x *= 1f + 0.08f * e; break; }
                case Move.BatHit:    // gira con todo y se va detrás
                    { float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(k * 2.6f), 3f), back = Mathf.SmoothStep(0f, 1f, (k - 0.55f) / 0.45f); lean = Mathf.Lerp(24f, -34f, e) * (1f - back); x = Mathf.Lerp(-0.13f, 0.34f, e) * (1f - back); y = 0.07f * Mathf.Sin(Mathf.Clamp01(k * 2f) * Mathf.PI); break; }
                case Move.BatMiss:   // no había nadie: vuelta entera
                    { float a = Mathf.SmoothStep(0f, 1f, k) * 720f * Mathf.Deg2Rad, c = Mathf.Cos(a); sc.x *= Mathf.Max(0.2f, Mathf.Abs(c)); if (c < 0f) sr.flipX = !sr.flipX; lean = -12f * Mathf.Sin(k * Mathf.PI); x = 0.4f * Mathf.Sin(k * Mathf.PI * 0.5f) * (1f - Mathf.SmoothStep(0f, 1f, (k - 0.75f) / 0.25f)); break; }
                case Move.PunchBack:
                    { float e = 1f - (1f - k) * (1f - k); sc.y *= 1f - 0.34f * e; sc.x *= 1f + 0.2f * e; lean = 10f * e; tr.position += Vector3.right * (Mathf.Sin(t * 80f) * 0.012f * e); if (t >= nextSpiral) { nextSpiral = t + 0.02f; Fx.FireSpiral(feet, 0.15f, t * 22f, 0.5f * e); } break; }
                case Move.PunchUp:   // sube girando dentro de la llamarada
                {
                    float a = k * 900f * Mathf.Deg2Rad, c = Mathf.Cos(a); sc.x *= Mathf.Max(0.3f, Mathf.Abs(c)); if (c < 0f) sr.flipX = !sr.flipX; sc.y *= 1f + 0.16f * (1f - k); Pose(Frame.Air);
                    if (k < 0.85f && t >= nextSpiral) { nextSpiral = t + 0.012f; spiral += 0.55f; for (int i = 0; i < 2; i++) Fx.FireSpiral(feet, Mathf.Repeat(spiral * 0.16f + i * 0.5f, 1.05f), spiral + i * 1.4f, 1f - 0.5f * k); GameLights.Add(feet + Vector2.up * 0.5f, 3.4f, new Color(1f, 0.5f, 0.15f), 1.6f * (1f - k)); }
                    break;
                }
                case Move.StabBack: { float e = 1f - (1f - k) * (1f - k); lean = 13f * e; x = -0.12f * e; sc.y *= 1f - 0.08f * e; break; }
                case Move.Stab: { float e = Mathf.Sin(Mathf.Clamp01(k * 1.3f) * Mathf.PI); lean = -20f * e; x = 0.36f * e; sc.x *= 1f + 0.1f * e; break; }
                case Move.Dig: { float b = Mathf.Sin((t - moveAt) * 34f); lean = -10f - 13f * b; x = 0.06f * b; y = 0.03f * Mathf.Abs(b); break; }
            }
            if (x > 0.05f && DestructibleTerrain.IsSolidAtWorld(feet + new Vector2(moveSide * (x + 0.2f), 0.45f))) x = 0.05f;   // que no se meta en la pared
            TestMoveLean = Mathf.Max(TestMoveLean, Mathf.Abs(lean)); tr.localScale = sc; tr.position += new Vector3(moveSide * x, y, 0f); tr.rotation = Quaternion.Euler(0f, 0f, moveSide * lean) * tr.rotation;
            return true;
        }
    }
}
