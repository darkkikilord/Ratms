using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    // =====================================================================
    //  0.99.28 — LO QUE SE VE DE LOS DESASTRES DEL MAPA. Solo dibujo: el daño lo pone el servidor
    //  (NetworkTurnManager.Disasters28.cs), y los tiempos de los dos salen de las constantes de aquí.
    // =====================================================================
    public static partial class MapEventFx
    {
        public const byte Mole = 4, Croc = 5, Dead = 6, Press = 7, Trash = 8, Snow = 9, Pan = 10, SandEnd = 11;
        public const float MoleWait = 0.95f, CrocWait = 1.35f, DeadWait = 1.3f, PressWait = 1.15f, PanWait = 1.25f, SweepSeconds = 3.4f;
        /// <summary>Pruebas: cuántas veces ha salido cada uno.</summary>
        public static readonly int[] Seen = new int[12];

        private static NetworkTurnManager sandOf;
        /// <summary>Mientras dura la tormenta de arena, las ratas van con pañuelo.</summary>
        public static bool SandOn => sandOf != null && sandOf == NetworkTurnManager.Instance;

        private static bool PlayDisaster(byte kind, Vector2 at, float value)
        {
            if (kind < Seen.Length) Seen[kind]++;
            switch (kind)
            {
                case 1: sandOf = NetworkTurnManager.Instance; New<SandWall>("Tormenta").Begin(value >= 0f ? 1f : -1f); return true;
                case SandEnd: sandOf = null; return true;
                case Mole: New<MoleShow>("Topo").Begin(at, value); return true;
                case Croc: New<CrocShow>("Cocodrilo").Begin(at); return true;
                case Dead: New<DeadShow>("Muerta").Begin(at, value); return true;
                case Press: New<PressShow>("Prensa").Begin(at); return true;
                case Trash: case Snow: New<SweepShow>(kind == Snow ? "Avalancha" : "Alud").Begin(at.x, value, kind == Snow); return true;
                case Pan: New<PanShow>("Sarten").Begin(at, value); return true;
            }
            return false;
        }
        private static float lastLook = -9f;
        /// <summary>La cámara va a verlo (si acaba de ir a otro, se queda en ese).</summary>
        private static void Look(Vector2 at, float seconds) { if (Time.time - lastLook < 0.9f) return; lastLook = Time.time; CameraFollow.Instance?.FocusOnImpact(new Vector3(at.x, at.y, 0f), seconds); }
        private static T New<T>(string name) where T : MonoBehaviour => new GameObject(name).AddComponent<T>();

        /// <summary>La superficie en x: cerca de la altura de antes si se puede, y si no, de arriba abajo.</summary>
        private static bool Floor(float x, ref float level)
        {
            var land = DestructibleTerrain.First; if (land == null) return false; float bottom = land.transform.position.y, top = bottom + land.WorldSize.y;
            if (HeatFx.Surface(x, Mathf.Min(top, level + 2f), level - 3f, out float y) || HeatFx.Surface(x, top, bottom, out y)) { level = y; return true; }
            return false;
        }

        // ------------------------------------------------------------------ los topos
        private class MoleShow : MonoBehaviour
        {
            private Vector2 at; private float dir, t, level, nextClod; private SpriteRenderer mound, mole; private bool popped;
            public void Begin(Vector2 p, float d)
            {
                at = p; dir = d; level = p.y; Look(p, 2.2f); mound = GadgetArt.New("Monticulo", GadgetArt.Mound(), 3, transform); Sfx.PlayPitched(Sfx.Id.Dig, 0.7f, Random.Range(0.8f, 1.1f));
            }
            private void Update()
            {
                float before = t; t += Time.deltaTime;
                if (t < MoleWait)
                {
                    float x = at.x - dir * 5.5f * (1f - t / MoleWait); if (Floor(x, ref level)) { mound.enabled = true; mound.transform.position = new Vector3(x, level + 0.02f, 0f); } else mound.enabled = false;
                    mound.transform.localScale = new Vector3(1.25f, 1.1f + Mathf.Sin(t * 60f) * 0.18f, 1f);
                    if (mound.enabled && t >= nextClod) { nextClod = t + 0.05f; Fx.Clods(new Vector2(x, level), new Vector2(-dir, 1.2f), 2); }
                    return;
                }
                if (!popped)
                {
                    popped = true; mound.enabled = false; mole = GadgetArt.New("Topazo", WeaponArt.MolePop(0), -1, transform); mole.transform.localScale = new Vector3(1.35f * dir, 1.35f, 1f);
                    Fx.Clods(at, Vector2.up, 14); Fx.Dust(at, Vector2.up, 8); Sfx.PlayPitched(Sfx.Id.Thud, 0.9f, 1.1f); Sfx.PlayPitched(Sfx.Id.Squeak, 0.9f, 0.45f); CameraFollow.Instance?.Shake(0.18f, 0.18f);
                }
                float k = t - MoleWait, up = k < 0.12f ? k / 0.12f : k < 1.1f ? 1f : 1f - (k - 1.1f) / 0.35f; if (up <= 0f) { Destroy(gameObject); return; }
                mole.sprite = WeaponArt.MolePop(k < 0.1f || Mathf.Repeat(k, 0.3f) < 0.15f && k > 0.4f ? 0 : 1); mole.transform.position = new Vector3(at.x, at.y - 0.95f - (1f - up) * 1.9f, 0f);
                GameLights.Add(new Vector2(at.x, at.y + 0.1f), 2.6f * up, new Color(1f, 0.85f, 0.5f), 1.1f * up); if (Random.value < 0.15f) Fx.Clods(at + new Vector2(Random.Range(-0.6f, 0.6f), -0.4f), Vector2.up, 1);
            }
        }

        // ------------------------------------------------------------------ el cocodrilo
        private class CrocShow : MonoBehaviour
        {
            private const float Eyes = 0.85f, Size = 1.05f, Bite = CrocWait, Shake = CrocWait + 0.75f, Back = CrocWait + 1.2f;
            private Vector2 at, wet; private float t, dir, nextDrop; private SpriteRenderer eyes, body; private int step;
            public void Begin(Vector2 p)
            {
                at = p; var sea = WaterDeathZone.Current; float wy = sea != null ? sea.SurfaceY : p.y - 1.5f; wet = new Vector2(p.x - 2.5f, wy);
                bool open = false; for (float d = 1.6f; d < 8f && !open; d += 0.3f) { bool found = false; foreach (float s in new[] { -1f, 1f }) { var q = new Vector2(p.x + s * d, wy); if (!DestructibleTerrain.IsSolidAtWorld(q + Vector2.up * 0.15f) && !DestructibleTerrain.IsSolidAtWorld(q + Vector2.down * 0.5f)) { wet = q; found = true; break; } } open = found; }
                if (!open) { var q = new Vector2(p.x, wy); if (!DestructibleTerrain.IsSolidAtWorld(q + Vector2.up * 0.15f)) wet = q; else Fx.Clods(wet, Vector2.up, 10); }   // un canal estrecho: sube a pico; y si no hay agua, sale de la tierra
                dir = p.x >= wet.x ? 1f : -1f; Look((wet + p) * 0.5f, 3f); eyes = GadgetArt.New("Ojos", WeaponArt.CrocEyes(), 46, transform); eyes.transform.localScale = new Vector3(dir * 1.2f, 1.2f, 1f); body = GadgetArt.New("Cuerpo", WeaponArt.Crocodile(0), 63, transform); body.enabled = false;
            }
            private void Update()
            {
                t += Time.deltaTime; var tr = body.transform;
                if (t < Eyes)
                {
                    float k = t / Eyes; eyes.transform.position = wet + new Vector2(-dir * 1.6f * (1f - k), Mathf.Lerp(-0.7f, 0.05f, Mathf.Clamp01(k * 3f)) - Mathf.Clamp01((k - 0.85f) / 0.15f) * 0.8f); if (t >= nextDrop) { nextDrop = t + 0.16f; Fx.Bubbles(eyes.transform.position, 2); Sfx.Play(Sfx.Id.Plip, 0.4f, 0.2f); }
                    return;
                }
                if (step == 0) { step = 1; eyes.enabled = false; body.enabled = true; Fx.Splash(wet); Sfx.Play(Sfx.Id.Splash, 1f); Sfx.PlayPitched(Sfx.Id.Rumble, 1f, 1.3f); }
                Vector2 mouth; float ang;
                if (t < Bite)
                {
                    float k = (t - Eyes) / (Bite - Eyes); Vector2 a = wet + Vector2.down * 1.2f, m = (a + at) * 0.5f + Vector2.up * 2.6f; mouth = Vector2.Lerp(Vector2.Lerp(a, m, k), Vector2.Lerp(m, at, k), k); Vector2 v = Vector2.Lerp(m - a, at - m, k); ang = Mathf.Atan2(v.y, Mathf.Abs(v.x)) * Mathf.Rad2Deg * 0.8f;
                }
                else if (t < Shake) { mouth = at + new Vector2(Mathf.Sin(t * 38f) * 0.22f, Mathf.Abs(Mathf.Sin(t * 25f)) * 0.14f); ang = -14f + Mathf.Sin(t * 38f) * 13f; }
                else { float k = (t - Shake) / (Back - Shake); mouth = Vector2.Lerp(at, wet + Vector2.down * 2.4f, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 0.9f; ang = -14f - 34f * k; }
                if (step == 1 && t >= Bite)
                {
                    step = 2; body.sprite = WeaponArt.Crocodile(1); Sfx.PlayPitched(Sfx.Id.Wood, 1f, 0.6f); Sfx.Play(Sfx.Id.Squelch, 1f, 0.1f); Fx.Blood(at, new Vector2(dir, 1f), 1.6f); CameraFollow.Instance?.Shake(0.35f, 0.3f);
                }
                if (step >= 2 && t < Shake && t >= nextDrop) { nextDrop = t + 0.1f; Fx.Blood(mouth, new Vector2(Mathf.Sin(t * 38f), 0.7f), 0.5f); Sfx.Play(Sfx.Id.Flesh, 0.5f, 0.2f); }
                tr.localScale = new Vector3(dir * Size, Size, 1f); tr.rotation = Quaternion.Euler(0f, 0f, ang * dir); tr.position = mouth - (Vector2)(tr.rotation * new Vector3(dir * 1.35f, 0f, 0f)) * Size;
                if (step < 2 && Random.value < 0.6f) Fx.Mist((Vector2)tr.position, Random.insideUnitCircle, 0.6f);
                if (step == 2 && t >= Back) { step = 3; body.enabled = false; Fx.Splash(wet); Sfx.Play(Sfx.Id.Splash, 0.9f); }
                if (step == 3 && t >= Back + 0.6f) { step = 4; Fx.Bubbles(wet, 14); Fx.GoreCubes(wet + Vector2.up * 0.3f, 3, 0.6f); Sfx.PlayPitched(Sfx.Id.Squelch, 0.8f, 0.4f); WorldDamagePopup.SpawnImpact(wet + Vector2.up * 0.8f, "Burp.", new Color(0.75f, 0.85f, 0.6f)); Destroy(gameObject); }
            }
        }

        // ------------------------------------------------------------------ los muertos
        private class DeadShow : MonoBehaviour
        {
            private static readonly string[] Moans = { "Dame lo mío…", "¿Quién me ha enterrado?", "Aún me debes queso…" };
            private Vector2 at; private float dir, t, nextClod; private SpriteRenderer stone, hand, rat; private bool said, ended; private const float End = 3.4f;
            public void Begin(Vector2 p, float d)
            {
                at = p; dir = d; Look(p, 2.4f); stone = GadgetArt.New("Lapida", WeaponArt.DeadStone(), -1, transform); hand = GadgetArt.New("Mano", WeaponArt.DeadHand(), -1, transform); rat = GadgetArt.New("Muerta", WeaponArt.DeadRat(0), -1, transform); rat.transform.localScale = new Vector3(dir, 1f, 1f) * 0.95f;
                Sfx.PlayPitched(Sfx.Id.Rumble, 0.8f, 0.7f); Update();
            }
            private float Y(float x) { float l = at.y; return Floor(x, ref l) ? l : at.y; }
            private void Update()
            {
                t += Time.deltaTime; float sx = at.x - dir * 1.15f, shake = Mathf.Sin(t * 70f) * (t < 1.2f ? 2.5f : 0f), sink = Mathf.Clamp01((t - End + 0.3f) / 0.5f);
                stone.transform.SetPositionAndRotation(new Vector3(sx, Y(sx) - 0.05f - (1f - Mathf.Clamp01(t / 0.45f)) * 1.3f - sink * 1.4f, 0f), Quaternion.Euler(0f, 0f, dir * 9f + shake));
                float grab = Mathf.Clamp01((t - 0.2f) / 0.25f); hand.enabled = t > 0.2f && t < 0.95f; hand.transform.SetPositionAndRotation(new Vector3(at.x, Y(at.x) - 0.9f * (1f - grab), 0f), Quaternion.Euler(0f, 0f, Mathf.Sin(t * 26f) * 14f));
                float rise = Mathf.Clamp01((t - 0.75f) / 0.5f); rat.enabled = t > 0.75f && !ended; float walk = Mathf.Max(0f, t - DeadWait) * 0.42f, rx = at.x + dir * walk;
                rat.sortingOrder = rise < 1f ? -1 : 4; rat.sprite = WeaponArt.DeadRat((int)(t * 4.5f) % 2); rat.transform.SetPositionAndRotation(new Vector3(rx, Y(rx) - 1.35f * (1f - rise), 0f), Quaternion.Euler(0f, 0f, Mathf.Sin(t * 7f) * 5f));
                if (t < 1.25f && t >= nextClod) { nextClod = t + 0.06f; Fx.Clods(new Vector2(t < 0.4f ? sx : at.x, Y(at.x)), Vector2.up, 2); CameraFollow.Instance?.Shake(0.06f, 0.1f); }
                if (!ended && rise >= 1f) { GameLights.Add((Vector2)rat.transform.position + new Vector2(dir * 0.25f, 0.9f), 1.6f, new Color(1f, 0.2f, 0.15f), 1f); if (Random.value < 0.12f) Fx.Drip((Vector2)rat.transform.position + new Vector2(dir * 0.1f, 0.4f)); }
                if (!said && t >= DeadWait) { said = true; Sfx.PlayPitched(Sfx.Id.Squeak, 0.9f, 0.32f); WorldDamagePopup.SpawnImpact((Vector2)rat.transform.position + Vector2.up * 1.8f, Moans[Random.Range(0, Moans.Length)], new Color(0.7f, 0.85f, 0.6f)); }
                if (!ended && t >= End - 0.4f) { ended = true; var c = (Vector2)rat.transform.position + Vector2.up * 0.5f; Fx.GoreCubes(c, 9, 0.7f); Fx.Blood(c, Vector2.up, 1f); Fx.Dust(c, Vector2.up, 5); Sfx.Play(Sfx.Id.GoreBurst, 0.7f); }
                if (t >= End + 0.4f) Destroy(gameObject);
            }
        }

        // ------------------------------------------------------------------ la prensa
        private class PressShow : MonoBehaviour
        {
            private const float Hang = 6.5f, Slam = 0.13f; private Vector2 at; private float t, nextBeep; private SpriteRenderer head, mark; private bool hit; private static Sprite white;
            public void Begin(Vector2 p)
            {
                at = p; Look(p + Vector2.up * 1.2f, 1.9f); head = GadgetArt.New("Plancha", WeaponArt.PressHead(), 64, transform); for (int i = 0; i < 16; i++) { var rod = GadgetArt.New("Piston", WeaponArt.PressRod(), 62, head.transform); rod.transform.localPosition = new Vector3(0f, 1.35f + i * 0.99f, 0f); }
                if (white == null) { var tx = Texture2D.whiteTexture; white = Sprite.Create(tx, new Rect(0f, 0f, tx.width, tx.height), new Vector2(0.5f, 0.5f), tx.width); }
                mark = GadgetArt.New("Marca", white, 57, transform, lit: false); mark.transform.position = p + Vector2.up * 0.05f; Sfx.PlayPitched(Sfx.Id.Metal, 0.8f, 0.5f); Update();
            }
            private void Update()
            {
                t += Time.deltaTime; float y;
                if (t < PressWait - Slam)
                {
                    float k = t / (PressWait - Slam); y = Mathf.Lerp(Hang + 7f, Hang, Mathf.SmoothStep(0f, 1f, k * 2.2f)) + Mathf.Sin(t * 50f) * 0.03f; bool on = Mathf.Repeat(t, 0.2f) < 0.12f;
                    mark.transform.localScale = new Vector3(3f, 0.1f + 0.05f * k, 1f); mark.color = new Color(1f, 0.08f, 0.05f, on ? 0.95f : 0.35f); GameLights.Add(at + Vector2.up * 0.5f, 3f, new Color(1f, 0.12f, 0.08f), on ? 1.8f : 0.5f);
                    if (t >= nextBeep) { nextBeep = t + 0.2f; Sfx.PlayPitched(Sfx.Id.Beep, 0.5f, 0.7f); }
                }
                else if (t < PressWait) { float k = 1f - (PressWait - t) / Slam; y = Hang * (1f - k * k); }
                else
                {
                    if (!hit)
                    {
                        hit = true; mark.enabled = false; Sfx.PlayPitched(Sfx.Id.Thud, 1f, 0.5f); Sfx.PlayPitched(Sfx.Id.Metal, 1f, 0.45f); Sfx.Play(Sfx.Id.Squelch, 0.8f); CameraFollow.Instance?.Shake(0.6f, 0.4f);
                        for (int s = -1; s <= 1; s += 2) { Fx.Dust(at + new Vector2(s * 1.5f, 0.1f), new Vector2(s, 0.4f), 9); Fx.Sparks(at + new Vector2(s * 1.4f, 0.15f), 10, new Color(1f, 0.75f, 0.35f), 2f, 7f); Fx.Rubble(at + new Vector2(s * 1.6f, 0.2f), 0.7f, new Color32(120, 110, 100, 255)); } Distortion.Shockwave(at, 3f, 0.3f);
                    }
                    float k = t - PressWait; y = -0.32f + (k < 0.65f ? 0f : (k - 0.65f) * (k - 0.65f) * 14f); if (k < 0.65f && Random.value < 0.3f) Fx.Steam(at + new Vector2(Random.Range(-1.4f, 1.4f), 1.1f)); if (k > 1.9f) { Destroy(gameObject); return; }
                }
                head.transform.position = at + Vector2.up * y;
            }
        }

        // ------------------------------------------------------------------ la avalancha y el alud
        private class SweepShow : MonoBehaviour
        {
            private sealed class Bit { public SpriteRenderer sr; public float off, r, hop, phase, level, spin; }
            private readonly List<Bit> bits = new(); private float xs, v, t, dir, level, done, nextNoise, end; private bool snow;
            public void Begin(float x, float speed, bool white)
            {
                xs = x; v = speed; dir = Mathf.Sign(speed); snow = white; var land = DestructibleTerrain.First; level = land != null ? land.transform.position.y + land.WorldSize.y * 0.6f : 0f; end = SweepSeconds + 0.5f;
                if (!white) for (int i = 0; i < 26; i++)
                {
                    int k = i % 5; var s = k == 0 ? WeaponArt.Fridge() : k == 1 ? WeaponArt.TyreBig() : k == 2 ? WeaponArt.TrashBag() : k == 3 ? WeaponArt.Washer() : WeaponArt.TrashBox(); float size = Random.Range(0.75f, 1.15f);
                    var b = new Bit { sr = GadgetArt.New("Basura", s, 60 + i % 4, transform), off = i * 0.27f + Random.value * 0.4f, r = (k == 0 ? 0.62f : 0.5f) * size, hop = Random.Range(0.1f, 1.5f), phase = Random.value * 9f, level = level, spin = Random.Range(0.7f, 1.3f) }; b.sr.transform.localScale = Vector3.one * size; bits.Add(b);
                }
                transform.position = new Vector3(x, level, 0f); CameraFollow.Instance?.FollowTransform(transform, SweepSeconds, 2.5f); Sfx.PlayPitched(Sfx.Id.Rumble, 1f, snow ? 0.7f : 1f);
            }
            private void Update()
            {
                t += Time.deltaTime; float front = xs + v * t, reach = Mathf.Abs(v) * t; bool ground = Floor(front, ref level); transform.position = new Vector3(front, level + 1f, 0f);
                while (done < reach)
                {
                    done += snow ? 0.22f : 0.4f; float x = xs + dir * done, l = level; if (!Floor(x, ref l)) continue;
                    if (snow) Fx.SnowWall(new Vector2(x, l), dir); else Fx.HerdDust(new Vector2(x, l), dir, new Color(0.42f, 0.38f, 0.3f), 1.5f);
                }
                foreach (var b in bits)
                {
                    float x = front - dir * b.off; b.sr.enabled = Floor(x, ref b.level); float hop = Mathf.Abs(Mathf.Sin(t * 5.5f + b.phase)) * b.hop, turn = -dir * (reach / b.r * 0.35f * b.spin + b.phase) * Mathf.Rad2Deg;
                    b.sr.transform.SetPositionAndRotation(new Vector3(x, b.level + b.r + hop, 0f), Quaternion.Euler(0f, 0f, turn));
                }
                if (t >= nextNoise && t < SweepSeconds) { nextNoise = t + 0.13f; CameraFollow.Instance?.Shake(0.22f, 0.2f); Sfx.PlayPitched(snow ? Sfx.Id.Whoosh : Random.value < 0.5f ? Sfx.Id.Metal : Sfx.Id.Wood, 0.45f, Random.Range(0.45f, 0.9f)); if (!snow && ground) Fx.Rubble(new Vector2(front, level + 0.4f), 0.5f, new Color32(96, 90, 78, 255)); }
                if (t >= end) Destroy(gameObject);
            }
        }

        // ------------------------------------------------------------------ la sartén
        private class PanShow : MonoBehaviour
        {
            private const float High = 4.6f, Size = 1.15f; private Vector2 at; private float dir, t, nextFlame, level; private SpriteRenderer pan; private bool poured;
            public void Begin(Vector2 p, float d) { at = p; dir = d; level = p.y; Look(p + Vector2.up * 1.6f, 3.2f); pan = GadgetArt.New("Sarten", WeaponArt.Pan(), 64, transform); pan.transform.localScale = new Vector3(d * Size, Size, 1f); Sfx.PlayPitched(Sfx.Id.Metal, 0.9f, 0.4f); Update(); }
            private void Update()
            {
                t += Time.deltaTime; float come = Mathf.SmoothStep(0f, 1f, t / 0.5f), tilt = Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.4f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 2.1f) / 0.4f)), go = Mathf.Clamp01((t - 2.4f) / 0.7f);
                var rot = Quaternion.Euler(0f, 0f, -dir * (34f * tilt + Mathf.Sin(t * 9f) * 1.5f)); Vector2 lip = at + new Vector2(0f, High + (1f - come) * 8f + go * go * 10f); Vector2 local = new Vector2(dir * 88f, 13f) / 32f * Size;
                pan.transform.SetPositionAndRotation(lip - (Vector2)(rot * local), rot); GameLights.Add(lip, 4f, GameLights.Fire, 1.4f * tilt);
                if (t > 0.8f && t < 2.2f)
                {
                    if (!poured) { poured = true; Sfx.Play(Sfx.Id.Burn, 1f); Sfx.Play(Sfx.Id.Splat, 0.8f); }
                    for (int i = 0; i < 3; i++) Fx.HotOil(lip + new Vector2(Random.Range(-0.12f, 0.12f), -0.05f - i * 0.12f), new Vector2(dir * Random.Range(0f, 0.7f), Random.Range(-3f, -1f)));
                    if (t > PanWait) GameLights.Add(at + Vector2.up, 5f, GameLights.Fire, 1.5f);
                }
                // El aceite corre por el suelo, ardiendo
                if (t > PanWait && t < 3f && t >= nextFlame) { nextFlame = t + 0.03f; float w = Mathf.Min(3.6f, (t - PanWait) * 4.2f), x = at.x + Random.Range(-w * (dir > 0f ? 0.5f : 1f), w * (dir > 0f ? 1f : 0.5f)), l = level; if (Floor(x, ref l)) { Fx.ScorchFlame(new Vector2(x, l)); if (Random.value < 0.3f) DestructibleTerrain.StainAtWorld(new Vector2(x, l - 0.03f), new Color32(40, 28, 18, 255), 1); } }
                if (t > 3.4f) Destroy(gameObject);
            }
        }

        // ------------------------------------------------------------------ la tormenta de arena
        private class SandWall : MonoBehaviour
        {
            private const float Cross = 3f, Last = 7f; private sealed class Weed { public SpriteRenderer sr; public float x, v, y, vy, level, size; }
            private readonly List<Weed> weeds = new(); private float dir, t, x0, x1, bottom, top, done, nextHowl;
            public void Begin(float d)
            {
                dir = d; var land = DestructibleTerrain.First; if (land == null) { Destroy(gameObject); return; } var c0 = Camera.main; if (c0 != null) CameraFollow.Instance?.FocusOnImpact(new Vector3(land.transform.position.x + land.WorldSize.x * 0.5f, c0.transform.position.y, 0f), 4f); bottom = land.transform.position.y; top = bottom + land.WorldSize.y; x0 = land.transform.position.x - 6f; x1 = x0 + land.WorldSize.x + 12f;
                for (int i = 0; i < 7; i++) { var w = new Weed { sr = GadgetArt.New("Matojo", WeaponArt.Tumbleweed(), 58, transform), x = (d > 0f ? x0 : x1) - d * i * 5f, v = d * Random.Range(8f, 13f), size = Random.Range(0.7f, 1.2f), level = top, y = bottom }; w.sr.transform.localScale = Vector3.one * w.size; weeds.Add(w); }
            }
            private void Update()
            {
                t += Time.deltaTime; if (t > Last) { Destroy(gameObject); return; }
                float w = x1 - x0, reach = Mathf.Min(w, w * t / Cross);
                while (done < reach) { done += 0.32f; float x = (dir > 0f ? x0 : x1) + dir * done, l = (top + bottom) * 0.5f; if (!Floor(x, ref l)) l = bottom; for (int i = 0; i < 6; i++) Fx.SandCloud(new Vector2(x, l + Random.Range(-0.3f, 1f) + i * 1.5f), dir, Random.Range(2.4f, 4.6f), i / 6f); }
                var cam = Camera.main; if (cam != null) { float hh = cam.orthographicSize, hw = hh * cam.aspect; for (int i = 0; i < 2; i++) Fx.SandGrain((Vector2)cam.transform.position + new Vector2(-dir * hw * Random.Range(0.2f, 1.1f), Random.Range(-hh, hh)), dir); }
                foreach (var b in weeds)
                {
                    b.x += b.v * Time.deltaTime; if (!Floor(b.x, ref b.level)) { b.sr.enabled = false; continue; } b.sr.enabled = true; float r = 0.45f * b.size, floor = b.level + r; b.vy -= 14f * Time.deltaTime; b.y += b.vy * Time.deltaTime;
                    if (b.y < floor) { b.y = floor; b.vy = Random.Range(1.5f, 4.5f); Fx.Dust(new Vector2(b.x, b.level), Vector2.up, 1); } b.sr.transform.SetPositionAndRotation(new Vector3(b.x, b.y, 0f), Quaternion.Euler(0f, 0f, -b.x / r * Mathf.Rad2Deg * 0.7f));
                }
                if (t >= nextHowl && t < 5f) { nextHowl = t + 0.7f; Sfx.PlayPitched(Sfx.Id.Whoosh, 0.9f, Random.Range(0.4f, 0.65f)); }
            }
        }
    }
}
