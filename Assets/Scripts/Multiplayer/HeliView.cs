using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.6 — El helicóptero que se ve: cuerpo, rotores, foco, polvareda y la cámara que lo sigue.</summary>
    public class HeliView : MonoBehaviour
    {
        private const float Scale = 1.25f;
        private SpriteRenderer body, rotor, tail;
        private LineRenderer laser;
        private readonly SpriteRenderer[] dots = new SpriteRenderer[26];
        private Transform cam;
        private Vector2 pos, last, vel, aim = Vector2.down;
        private bool right = true, leaving;
        private float leaveAt, nextChop, nextDust, tilt;

        /// <summary>De dónde salen las balas y la granada.</summary>
        public static Vector2 Muzzle(Vector2 at, bool right) => at + new Vector2(right ? 1.15f : -1.15f, -0.65f);

        private SpriteRenderer Part(string name, int order, Sprite s)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            GameLights.Light(sr);
            sr.sprite = s; sr.sortingOrder = order;
            return sr;
        }

        public void Begin(Vector2 at)
        {
            pos = last = at;
            transform.position = at;
            transform.localScale = Vector3.one * Scale;
            body = Part("Cuerpo", 80, WeaponArt.Helicopter());
            rotor = Part("Rotor", 82, WeaponArt.HeliRotor(0));
            tail = Part("RotorCola", 81, WeaponArt.HeliRotor(2));
            tail.transform.localScale = Vector3.one * 0.62f;
            cam = new GameObject("CamaraHelicoptero").transform;
            cam.position = at + Vector2.down * 3f;
            CameraFollow.Instance?.FollowTransform(cam, NetworkTrenchArsenal.HeliSeconds + 1f, 2.4f);
            Sfx.Play(Sfx.Id.Whoosh, 0.7f);
        }

        public void Set(Vector2 at, Vector2 dir, bool toRight, byte mode, bool mine)
        {
            // El dueño lo ve exacto; los demás, suavizado (la posición llega a saltos por la red)
            float k = mine ? 1f : 1f - Mathf.Exp(-14f * Time.deltaTime);
            pos = Vector2.Lerp(pos, at, k);
            aim = Vector2.Lerp(aim, dir, mine ? 1f : k);
            right = toRight;
            cam.position = (Vector3)(pos + Vector2.down * 3.4f + aim * 1.8f);
            if (mode != 2) return;
            // Metralleta: mira láser
            if (laser == null)
            {
                laser = new GameObject("MiraHelicoptero").AddComponent<LineRenderer>();
                laser.sharedMaterial = SharedLine;
                laser.startWidth = 0.03f; laser.endWidth = 0.02f; laser.positionCount = 2; laser.sortingOrder = 400;
                laser.startColor = new Color(1f, 0.25f, 0.15f, 0.7f); laser.endColor = new Color(1f, 0.25f, 0.15f, 0.2f);
            }
            Vector2 m = Muzzle(pos, right), e = m;
            for (int i = 0; i < 225 && !DestructibleTerrain.IsSolidAtWorld(e); i++) e += aim * 0.2f;
            laser.SetPosition(0, m); laser.SetPosition(1, e);
        }

        private static Material line;
        private static Material SharedLine => line != null ? line : line = new Material(Shader.Find("Sprites/Default"));

        /// <summary>(Dueño) Por dónde va a caer la granada.</summary>
        public void Arc(Vector2 from, Vector2 v)
        {
            float g = Physics2D.gravity.y;
            bool stop = false;
            for (int i = 0; i < dots.Length; i++)
            {
                if (dots[i] == null)
                {
                    dots[i] = new GameObject("PuntoGranada").AddComponent<SpriteRenderer>();
                    dots[i].sprite = WeaponSprites.Dot(); dots[i].sortingOrder = 400;
                }
                float t = (i + 1) * 0.07f;
                Vector2 p = from + v * t + new Vector2(0f, 0.5f * g * t * t);
                if (!stop && DestructibleTerrain.IsSolidAtWorld(p)) stop = true;
                dots[i].enabled = !stop;
                dots[i].transform.position = p;
                float f = 1f - i / (float)dots.Length;
                dots[i].transform.localScale = Vector3.one * Mathf.Lerp(0.1f, 0.2f, f);
                dots[i].color = new Color(1f, 0.95f, 0.6f, 0.35f + 0.6f * f);
            }
        }

        /// <summary>Se marcha: la cámara lo suelta y él se va solo.</summary>
        public void Leave()
        {
            leaving = true;
            leaveAt = Time.time;
            if (cam != null) Destroy(cam.gameObject);
            if (laser != null) Destroy(laser.gameObject);
            foreach (var d in dots) if (d != null) Destroy(d.gameObject);
        }

        private void OnDestroy()
        {
            if (cam != null) Destroy(cam.gameObject);
            if (laser != null) Destroy(laser.gameObject);
            foreach (var d in dots) if (d != null) Destroy(d.gameObject);
        }

        private void LateUpdate()
        {
            float dt = Mathf.Max(0.0001f, Time.deltaTime);
            if (leaving)
            {
                float t = Time.time - leaveAt;
                pos += new Vector2((right ? 1f : -1f) * Mathf.Min(15f, 4f + t * 9f), 1f + t * 2f) * dt;
                if (t > 4f) { Destroy(gameObject); return; }
            }
            vel = Vector2.Lerp(vel, (pos - last) / dt, 1f - Mathf.Exp(-8f * dt));
            last = pos;
            // Se inclina hacia donde vuela y se mece un poco
            tilt = Mathf.Lerp(tilt, Mathf.Clamp(-vel.x * 1.9f, -20f, 20f) + Mathf.Sin(Time.time * 2.1f) * 1.6f, 1f - Mathf.Exp(-6f * dt));
            transform.position = pos + Vector2.up * Mathf.Sin(Time.time * 2.7f) * 0.07f;
            transform.rotation = Quaternion.Euler(0f, 0f, tilt);
            transform.localScale = new Vector3(right ? Scale : -Scale, Scale, 1f);
            rotor.sprite = WeaponArt.HeliRotor((int)(Time.time * 34f) % 3);
            rotor.transform.localPosition = new Vector3(0.16f, 0.62f, 0f);
            tail.transform.localPosition = new Vector3(-1.13f, 0.36f, 0f);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 1900f % 360f);

            // Luces: el piloto rojo y el foco, que alumbra donde apunta
            if (Time.time % 1f < 0.12f) GameLights.Add(pos + new Vector2(right ? -1.5f : 1.5f, 0.6f), 1.6f, new Color(1f, 0.2f, 0.15f), 1.4f);
            if (!leaving)
            {
                Vector2 p = Muzzle(pos, right);
                for (int i = 0; i < 60 && !DestructibleTerrain.IsSolidAtWorld(p); i++) p += aim * 0.3f;
                GameLights.Add(p, 3.4f, new Color(1f, 0.95f, 0.8f), 0.9f);
            }

            var camPos = Camera.main != null ? (Vector2)Camera.main.transform.position : pos;
            float vol = Mathf.Clamp01(1.25f - Vector2.Distance(camPos, pos) / 20f);
            if (Time.time >= nextChop && vol > 0.03f)
            {
                nextChop = Time.time + 0.085f;
                Sfx.PlayPitched(Sfx.Id.Swish, 0.34f * vol, 0.5f + Random.Range(-0.03f, 0.03f));
            }
            // El aire de las palas levanta polvo si el suelo está cerca
            if (Time.time >= nextDust)
            {
                nextDust = Time.time + 0.07f;
                Vector2 g = pos + new Vector2(Random.Range(-1.4f, 1.4f), -1f);
                for (int i = 0; i < 28; i++, g.y -= 0.2f)
                    if (DestructibleTerrain.IsSolidAtWorld(g)) { Fx.LandDust(g + Vector2.up * 0.2f, Mathf.Lerp(0.7f, 0.15f, i / 28f), 0.5f); break; }
            }
        }
    }

    /// <summary>0.99.6 — La MOAB cayendo, con su paracaídas y su silbido (solo dibujo: la explosión la da el servidor).</summary>
    public class MoabBomb : MonoBehaviour
    {
        private Vector2 from, to;
        private float startAt, fall, nextPuff, nextBeep;
        private int dir;
        private SpriteRenderer sr, chute;
        private bool falling;

        public static void Drop(Vector2 from, Vector2 to, int dir, float wait, float fall)
        {
            var b = new GameObject("Moab").AddComponent<MoabBomb>();
            b.from = from; b.to = to; b.dir = dir; b.startAt = Time.time + wait; b.fall = Mathf.Max(0.1f, fall);
            b.sr = b.gameObject.AddComponent<SpriteRenderer>();
            GameLights.Light(b.sr);
            b.sr.sprite = WeaponArt.Moab(); b.sr.sortingOrder = 79; b.sr.enabled = false;
            b.transform.localScale = Vector3.one * 1.25f;
        }

        private void Update()
        {
            float t = (Time.time - startAt) / fall;
            if (t < 0f) return;
            if (!falling)
            {
                falling = true;
                sr.enabled = true;
                transform.position = from;
                chute = new GameObject("Paracaidas").AddComponent<SpriteRenderer>();
                GameLights.Light(chute);
                chute.sprite = WeaponArt.ParachuteIcon(); chute.sortingOrder = 78;
                chute.transform.SetParent(transform, false);
                Sfx.Play(Sfx.Id.Whistle, 1f, 0f);
                CameraFollow.Instance?.FollowTransform(transform, fall + 0.5f, 2.5f);
            }
            if (t >= 1f) { Destroy(gameObject); return; }
            transform.position = Vector2.Lerp(from, to, t);
            float a = Mathf.LerpAngle(dir > 0 ? 0f : 180f, -90f, Mathf.Clamp01(t * 3f)) + Mathf.Sin(Time.time * 3f) * 4f;
            transform.rotation = Quaternion.Euler(0f, 0f, a);
            chute.transform.localPosition = new Vector3(-2f, 0f, 0f);
            chute.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            chute.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 4.5f, Mathf.Clamp01(t * 4f));
            if (Time.time >= nextPuff) { nextPuff = Time.time + 0.05f; Fx.TrailPuff((Vector2)transform.position + Vector2.up * 0.8f); }
            if (Time.time >= nextBeep) { nextBeep = Time.time + Mathf.Lerp(0.4f, 0.08f, t); Sfx.PlayPitched(Sfx.Id.Beep, 0.5f, 1f + t * 0.8f); }
            GameLights.Add(transform.position, 2f, GameLights.Fire, 0.6f);
        }
    }
}
