using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.23 — EL CUERPO ENTERO: si la mandan volando da vueltas, rebota, derrapa y se levanta mareada; cuelga
    ///  de la cuerda con todo su peso, tose en el gas, da patadas a las cajas y tiembla en el temporal; y los
    ///  gestos se hacen con el cuerpo. Es solo dibujo: cae exactamente donde diga la física.
    /// </summary>
    public partial class RatAppearance
    {
        // ================================================================= por los aires
        /// <summary>Pruebas: vuelos, vueltas de más y derrapes.</summary>
        public static int Tumbles, Skids;
        private enum Roll : byte { None, Fly, Slide, Up }
        private Roll roll; private float rollAng, rollSpin, rollAt, rollGround, hopH, lieAng, nextSkid, rollPeak;
        public bool Tumbling => roll == Roll.Fly || roll == Roll.Slide;
        public float RollAngle => rollAng;

        /// <summary>(Todos) Un golpe la manda por los aires.</summary>
        public void Tumble(Vector2 push)
        {
            float m = push.magnitude; if (m < 5f || health != null && health.Crawling) return;
            if (roll == Roll.None || roll == Roll.Up) { Tumbles++; rollAng = Mathf.DeltaAngle(0f, rollAng); }
            roll = Roll.Fly; rollAt = Time.time; rollGround = 0f; rollPeak = 0f;
            rollSpin = -(Mathf.Abs(push.x) < 0.3f ? movement.FacingRight ? -1f : 1f : Mathf.Sign(push.x)) * Mathf.Min(900f, 230f + 52f * m);
            if (m > 9f) HatOff(push * 0.45f + Vector2.up * 2.5f);
        }

        /// <summary>Gira el dibujo alrededor del centro del cuerpo (no de los pies).</summary>
        private void Turn(float ang, float lift = 0f, float middle = 0.4f)
        {
            var rot = Quaternion.Euler(0f, 0f, ang); Vector3 up = Vector3.up * (middle * DrawScale);
            sr.transform.position += up - rot * up + Vector3.up * lift; sr.transform.rotation = rot * sr.transform.rotation;
        }

        private void RollTick(float dt)
        {
            if (roll == Roll.None) return;
            float t = Time.time - rollAt; bool still = Mathf.Abs(vy) < 0.9f; Vector2 feet = sr.transform.position; rollPeak = Mathf.Min(rollPeak, vy);
            float low = -0.19f * DrawScale * Mathf.Abs(Mathf.Sin(rollAng * Mathf.Deg2Rad));   // tumbada, pegada al suelo
            switch (roll)
            {
                case Roll.Fly:
                    rollAng += rollSpin * dt; rollSpin *= Mathf.Exp(-0.25f * dt); rollGround = still ? rollGround + dt : 0f;
                    if (t > 0.2f && rollGround > 0.05f || t > 5f)
                    {
                        roll = Roll.Slide; rollAt = Time.time; hopH = Mathf.Clamp(-rollPeak * 0.035f, 0.05f, 0.4f); Skids++;
                        lieAng = Mathf.Round((rollAng - 90f) / 180f) * 180f + 90f; if ((lieAng - rollAng) * rollSpin < 0f) lieAng += 180f * Mathf.Sign(rollSpin);   // sigue para el mismo lado
                        stretchVel -= 5f; Fx.LandDust(feet, 0.12f); Sfx.Play(Sfx.Id.Thud, 0.45f, 0.15f);
                    }
                    Turn(rollAng, 0f); break;
                case Roll.Slide:
                {
                    float hop = Mathf.Clamp01(t / 0.34f); rollAng = Mathf.Lerp(rollAng, lieAng, 1f - Mathf.Exp(-13f * dt));
                    if (Mathf.Abs(vx) > 1f && Time.time > nextSkid && hop >= 1f)
                    {
                        nextSkid = Time.time + 0.06f; Fx.RunDust(feet, Mathf.Sign(vx));
                        DestructibleTerrain.StainAtWorld(feet + Vector2.down * 0.04f, Fx.GoreOn && wound > 0 ? new Color32(110, 14, 16, 255) : new Color32(60, 42, 28, 255), 1, 0.5f);
                    }
                    if (!still && t > 0.3f && Mathf.Abs(vy) > 3f) { roll = Roll.Fly; rollAt = Time.time; rollGround = 0f; rollSpin *= 0.6f; }
                    else if (t > 0.75f && Mathf.Abs(vx) < 0.7f || t > 3f) { roll = Roll.Up; rollAt = Time.time; rollAng = Mathf.DeltaAngle(0f, rollAng); MakeFace(Face.Dizzy, 1.7f); }
                    Turn(rollAng, low + Mathf.Sin(hop * Mathf.PI) * hopH); break;
                }
                case Roll.Up:
                {
                    float k = Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.3f); if (movement.CanControlNow && Mathf.Abs(vx) > 0.4f) k = 1f;
                    Turn(Mathf.Lerp(rollAng, 0f, k) + (k >= 1f ? Mathf.Sin(t * 6f) * 5f * Mathf.Clamp01(1.9f - t) : 0f), low * (1f - k));
                    if (Time.frameCount % 2 == 0) for (int i = 0; i < 3; i++) { float a = Time.time * 5f + i * 2.1f; Fx.DizzyStar(feet + new Vector2(Mathf.Cos(a) * 0.3f, 0.95f * DrawScale + Mathf.Sin(a) * 0.07f)); }
                    if (t > 1.9f || k >= 1f && Mathf.Abs(vx) > 0.4f) { roll = Roll.None; rollAng = 0f; }
                    break;
                }
            }
        }

        // ================================================================= la cuerda
        private NetworkNinjaRope rope; private bool ropeLooked; private float hangAng, hangVel;
        public float HangAngle => hangAng;
        private bool HangTick(float dt)
        {
            if (!ropeLooked) { ropeLooked = true; rope = movement.GetComponent<NetworkNinjaRope>(); }
            bool on = rope != null && rope.Hanging && health != null;
            if (!on) { if (Mathf.Abs(hangAng) > 0.5f) { hangAng = Mathf.Lerp(hangAng, 0f, 1f - Mathf.Exp(-9f * dt)); hangVel = 0f; Turn(hangAng); return true; } hangAng = 0f; return false; }
            Vector2 d = rope.Anchor - health.BodyCenter; float want = Mathf.Clamp(-Mathf.Atan2(d.x, Mathf.Max(0.05f, d.y)) * Mathf.Rad2Deg, -80f, 80f) + Mathf.Clamp(vx * 3.2f, -24f, 24f);   // los pies van con retraso
            hangVel += (want - hangAng) * 120f * dt; hangVel *= Mathf.Exp(-9f * dt); hangAng += hangVel * dt;
            Turn(hangAng, -0.05f); return true;
        }

        // ================================================================= patada, tos y tembleque
        private float kickAt = -9f, kickDir = 1f, coughAt = -9f; private int coughs;
        public void Kick(float dir) { kickAt = Time.time; kickDir = dir; stretchVel += 2f; }
        /// <summary>Se dobla y tose tres veces.</summary>
        public void Cough()
        {
            coughAt = Time.time; coughs = 0; MakeFace(Face.Dizzy, 1.1f);
            WorldDamagePopup.SpawnImpact((Vector2)sr.transform.position + Vector2.up * 1.15f * DrawScale, "¡Cof, cof!", new Color(0.8f, 0.95f, 0.45f));
        }

        private void MovesTick(float dt)
        {
            if (sr == null) return;
            bool hang = HangTick(dt); if (hang && roll != Roll.None) { roll = Roll.None; rollAng = 0f; }
            RollTick(dt); if (hang || roll != Roll.None) return;
            if (ArmsTick(dt)) return;   // 0.99.24
            float side = movement.FacingRight ? 1f : -1f, k = (Time.time - kickAt) / 0.32f;
            if (k < 1f) { float p = Mathf.Sin(k * Mathf.PI); sr.transform.rotation = Quaternion.Euler(0f, 0f, kickDir * 26f * p) * sr.transform.rotation; sr.transform.position += new Vector3(kickDir * 0.16f * p, 0.05f * p, 0f); }
            float c = Time.time - coughAt;
            if (c < 0.95f)
            {
                float beat = Mathf.Repeat(c, 0.31f) / 0.31f, p = Mathf.Exp(-beat * 4f); int n = (int)(c / 0.31f);
                if (n >= coughs) { coughs = n + 1; RatVoice.Say(this, RatVoice.Kind.Gulp, 0.7f); Fx.Toot((Vector2)sr.transform.position + new Vector2(side * 0.3f, 0.55f) * DrawScale, side); }
                sr.transform.rotation = Quaternion.Euler(0f, 0f, -side * (8f + 17f * p)) * sr.transform.rotation; var s = sr.transform.localScale; s.y *= 1f - 0.13f * p; sr.transform.localScale = s;
            }
            if (health != null && Mathf.Abs(vx) < 0.3f && Storm.Nervous(health.BodyCenter, (int)movement.NetworkObjectId)) sr.transform.position += Vector3.right * (Mathf.Sin(Time.time * 62f) * 0.014f);
        }

        // ================================================================= los gestos, con el cuerpo
        private float nextAct; private int actStep;
        private bool Beat(float t, float every) { int s = (int)(t / every); if (s == actStep) return false; actStep = s; return true; }
        private void Pose(Frame f) { if (frames != null) sr.sprite = frames[(int)f]; }
        private void FacePose(Face face, Frame f = Frame.Idle0) { var s = FaceFrame(face, f); if (s != null) sr.sprite = s; }

        /// <summary>Los que se actúan de arriba abajo. false = los de siempre.</summary>
        private bool Act(float t, float len, float fade, float dir)
        {
            var tr = sr.transform; Vector2 feet = tr.position; float big = DrawScale; var scale = tr.localScale; bool tick = Time.time >= nextAct;
            switch (emoteAnim)
            {
                case EmoteAnim.Dance:
                {
                    const float B = 0.34f; int move = (int)(t / (B * 4f)) % 4; float b = Mathf.Repeat(t, B) / B, bounce = Mathf.Abs(Mathf.Sin(t / B * Mathf.PI)); bool even = (int)(t / B) % 2 == 0;
                    if (Beat(t, B))
                    {
                        Fx.LandDust(feet, 0.02f); stretchVel -= 1.6f;
                        GameLights.Flash(feet + Vector2.up * 0.6f, 3.2f, B, Color.HSVToRGB(Mathf.Repeat(actStep * 0.23f, 1f), 0.6f, 1f), 1.1f * fade);
                    }
                    if (move == 0)        // paso a los lados
                    {
                        float x = Mathf.Sin(t / B * Mathf.PI * 0.5f); Pose(Frame.Walk0 + (int)(t * 11f) % 4); sr.flipX = Mathf.Cos(t / B * Mathf.PI * 0.5f) < 0f;
                        tr.position += new Vector3(x * 0.26f, bounce * 0.07f, 0f) * fade; tr.rotation = Quaternion.Euler(0f, 0f, -x * 15f * fade);
                    }
                    else if (move == 1)   // saltos con las patas al aire
                    {
                        Pose(even ? Frame.Air : Frame.Air1); tr.position += Vector3.up * (bounce * 0.3f * fade); tr.rotation = Quaternion.Euler(0f, 0f, (even ? 17f : -17f) * bounce * fade); sr.flipX = even;
                    }
                    else if (move == 2)   // pirueta
                    {
                        float c = Mathf.Cos(t * 15f); scale.x *= Mathf.Max(0.22f, Mathf.Abs(c)); sr.flipX = c < 0f; FacePose(Face.Grin); tr.position += Vector3.up * (0.05f * fade); scale.y *= 1.08f; tr.localScale = scale;
                    }
                    else                  // hacia atrás deslizándose
                    {
                        float u = Mathf.Repeat(t, B * 4f) / (B * 4f); Pose(Frame.Walk3 - (int)(t * 9f) % 4); tr.position += new Vector3(-dir * (0.32f - Mathf.Abs(u - 0.5f) * 0.64f) * fade, 0f, 0f); tr.rotation = Quaternion.Euler(0f, 0f, dir * 13f * fade);
                        if (tick) { nextAct = Time.time + 0.1f; Fx.RunDust(feet, -dir); }
                    }
                    return true;
                }
                case EmoteAnim.Cry:
                {
                    float sob = Mathf.Abs(Mathf.Sin(t * 8.5f)); FacePose(Face.Panic, (int)(t * 6f) % 2 == 0 ? Frame.Idle0 : Frame.Idle1);
                    scale.y *= 1f - (0.15f + 0.07f * sob) * fade; scale.x *= 1f + 0.08f * fade; tr.localScale = scale; tr.rotation = Quaternion.Euler(0f, 0f, dir * (13f + 5f * sob) * fade); tr.position += Vector3.right * (Mathf.Sin(t * 47f) * 0.012f * fade);
                    if (tick && t < len - 0.3f) { nextAct = Time.time + 0.035f; Fx.Tears(feet + new Vector2(dir * 0.16f, 0.52f) * big); }
                    return true;
                }
                case EmoteAnim.Fart:
                {
                    if (t < 0.5f) { FacePose(Face.Gulp); scale.y *= 1f - 0.2f * (t / 0.5f); scale.x *= 1f + 0.14f * (t / 0.5f); tr.localScale = scale; tr.position += Vector3.right * (Mathf.Sin(t * 90f) * 0.015f); actStep = -1; return true; }
                    float g = Mathf.Clamp01((t - 0.5f) / 0.2f) * Mathf.Clamp01((1.65f - t) / 0.25f); FacePose(Face.Grin, Frame.Air);
                    if (actStep < 0) { actStep = 0; stretchVel += 4f; LivingGround.Puff(feet, new Vector2(-dir, 0f), 2.4f, 1.2f); Fx.LandDust(feet, 0.1f); }
                    tr.position += new Vector3(dir * 0.3f * g + Mathf.Sin(t * 85f) * 0.02f * g, 0.2f * g, 0f); tr.rotation = Quaternion.Euler(0f, 0f, -dir * 27f * g);
                    if (tick && t < 1.6f) { nextAct = Time.time + 0.025f; Fx.Toot((Vector2)tr.position + new Vector2(-dir * 0.26f, 0.26f) * big, -dir); }
                    return true;
                }
                case EmoteAnim.Laugh:   // se tira de espaldas y patalea
                {
                    float down = Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.25f) * fade; FacePose(Face.Grin, down > 0.5f ? (int)(t * 13f) % 2 == 0 ? Frame.Air : Frame.Idle0 : Frame.Idle0);
                    Turn(dir * 88f * down + Mathf.Sin(t * 24f) * (down > 0.5f ? 5f : 9f) * fade, -0.19f * big * down);
                    if (down > 0.9f && Beat(t, 0.24f)) { Fx.LandDust(feet, 0.02f); Sfx.Play(Sfx.Id.Tap, 0.25f, 0.2f); }
                    return true;
                }
                case EmoteAnim.Angry:   // pisotones
                {
                    float b = Mathf.Repeat(t, 0.26f) / 0.26f; FacePose(Face.Angry); tr.position += new Vector3(Mathf.Sin(t * 70f) * 0.02f, Mathf.Sin(b * Mathf.PI) * 0.13f, 0f) * fade; tr.rotation = Quaternion.Euler(0f, 0f, ((int)(t / 0.26f) % 2 == 0 ? 10f : -10f) * fade);
                    sr.color = Color.Lerp(sr.color, new Color(1f, 0.45f, 0.4f), 0.55f * fade);
                    if (Beat(t, 0.26f)) { stretchVel -= 3.5f; Fx.LandDust(feet, 0.06f); Sfx.Play(Sfx.Id.Thud, 0.3f, 0.2f); }
                    return true;
                }
                case EmoteAnim.Cheer:   // dos saltos, y el segundo con mortal
                {
                    float u = t / 0.62f; int n = (int)u; float a = u - n; if (n > 2) { FacePose(Face.Grin); return true; }
                    FacePose(Face.Grin, Frame.Air); float h = Mathf.Sin(a * Mathf.PI) * (n == 1 ? 0.62f : 0.32f);
                    if (n == 1) Turn(-dir * 360f * Mathf.SmoothStep(0f, 1f, a), h); else tr.position += Vector3.up * h;
                    if (Beat(t, 0.62f)) { stretchVel -= 4f; Fx.LandDust(feet, 0.07f); }
                    return true;
                }
            }
            return false;
        }
    }
}
