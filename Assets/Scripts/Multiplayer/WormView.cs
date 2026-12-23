using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.6 — El gusano que se ve: una cabeza con dientes y un cuerpo de anillos que repite
    ///  el camino de la cabeza. Echa tierra al entrar, al salir y mientras cava. Al dejar a la
    ///  rata se vuelve a enterrar, por detrás de la tierra.
    /// </summary>
    public class WormView : MonoBehaviour
    {
        private const int Rings = 19;
        private const float Gap = 0.4f, Size = 1.12f;
        private readonly List<Vector2> path = new();    // [0] = el más viejo
        private readonly SpriteRenderer[] rings = new SpriteRenderer[Rings];
        private SpriteRenderer head;
        private Vector2 at, vel;
        private float angle, nextDirt, nextRumble, leaveAt = -1f;
        private bool inSoil = true;

        /// <summary>Lo que sigue la cámara.</summary>
        public Transform Eye { get; private set; }

        private SpriteRenderer Part(string n, Sprite s, int order)
        {
            var sr = new GameObject(n).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            GameLights.Light(sr);
            sr.sprite = s; sr.sortingOrder = order;
            return sr;
        }

        public void Begin(Vector2 p, float deg)
        {
            at = p; angle = deg;
            // El cuerpo viene de abajo y de atrás: sale de la tierra debajo de la rata
            Vector2 back = -new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), 0f).normalized;
            for (int i = 60; i >= 0; i--) { float k = i / 60f; path.Add(p + back * (k * 3.6f) + Vector2.down * (k * k * 7f)); }
            for (int i = 0; i < Rings; i++) rings[i] = Part("Anillo", WeaponArt.WormRing(), 1);
            head = Part("Cabeza", WeaponArt.WormHead(0), 2);
            Eye = new GameObject("CamaraGusano").transform;
            Eye.position = p;
            Fx.WormBurst(p, 1.4f);
            Sfx.PlayPitched(Sfx.Id.Rumble, 1f, 0.7f);
            WorldDamagePopup.SpawnImpact(p + Vector2.up * 2f, "¡GUSANOOO!", new Color(1f, 0.8f, 0.45f));
        }

        public void Set(Vector2 p, float deg)
        {
            float dt = Mathf.Max(0.0001f, Time.deltaTime);
            vel = Vector2.Lerp(vel, (p - at) / dt, 1f - Mathf.Exp(-12f * dt));
            at = p;
            angle = Mathf.LerpAngle(angle, deg, 1f - Mathf.Exp(-18f * dt));
            Eye.position = p + Vector2.up * 0.6f;
        }

        public void Leave()
        {
            leaveAt = Time.time;
            if (Eye != null) Destroy(Eye.gameObject);
            head.sortingOrder = -3;                           // por detrás de la tierra
            foreach (var r in rings) r.sortingOrder = -4;
            Fx.WormBurst(at, 0.9f);
        }

        private void OnDestroy() { if (Eye != null) Destroy(Eye.gameObject); }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            float gone = leaveAt < 0f ? 0f : Time.time - leaveAt;
            if (leaveAt >= 0f)
            {
                if (gone > 2.2f) { Destroy(gameObject); return; }
                angle = Mathf.MoveTowardsAngle(angle, -90f, 230f * dt);
                at += new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * 7f * dt;
            }
            if (path.Count == 0 || Vector2.Distance(path[path.Count - 1], at) > 0.06f) path.Add(at);
            if (path.Count > 400) path.RemoveRange(0, path.Count - 400);

            float fade = Mathf.Clamp01((2.2f - gone) / 0.5f);
            // Colocar los anillos por el camino, cada uno a la misma distancia del anterior
            int seg = path.Count - 1; Vector2 from = at; float need = 0.55f;
            for (int i = 0; i < Rings; i++)
            {
                Vector2 p = from; float left = need;
                while (seg >= 0)
                {
                    float d = Vector2.Distance(p, path[seg]);
                    if (d >= left) { p = Vector2.MoveTowards(p, path[seg], left); left = 0f; break; }
                    left -= d; p = path[seg]; seg--;
                }
                Vector2 dir = from - p;
                float thin = Mathf.Lerp(1f, 0.32f, Mathf.Pow(i / (float)(Rings - 1), 1.7f));
                float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 13f - i * 0.9f);   // se contrae al avanzar
                var tr = rings[i].transform;
                tr.position = p;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    float a = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    tr.rotation = Quaternion.Euler(0f, 0f, a);
                    tr.localScale = new Vector3(Size, Size * 1.06f * thin * pulse * (dir.x < 0f ? -1f : 1f), 1f);
                }
                rings[i].enabled = left <= 0f;
                if (leaveAt < 0f) rings[i].sortingOrder = DestructibleTerrain.IsSolidAtWorld(p) ? -4 : 1;   // lo que aún está bajo tierra no se ve
                rings[i].color = new Color(1f, 1f, 1f, fade);
                from = p; need = Gap;
            }
            // Los de delante tapan a los de detrás
            for (int i = 0; i < Rings; i++) rings[i].transform.position += Vector3.forward * (i + 1) * 0.001f;
            bool left2 = Mathf.Cos(angle * Mathf.Deg2Rad) < 0f;
            head.transform.position = at;
            head.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            head.transform.localScale = new Vector3(Size, left2 ? -Size : Size, 1f);
            head.sprite = WeaponArt.WormHead((int)(Time.time * 7f) % 2);
            head.color = new Color(1f, 1f, 1f, fade);
            if (leaveAt >= 0f) return;

            // Tierra que salta por la boca del túnel
            Vector2 fwd = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            bool soil = DestructibleTerrain.IsSolidAtWorld(at + fwd * 1.3f) || DestructibleTerrain.IsSolidAtWorld(at + fwd * 0.9f + new Vector2(-fwd.y, fwd.x)) || DestructibleTerrain.IsSolidAtWorld(at + fwd * 0.9f - new Vector2(-fwd.y, fwd.x));
            if (soil != inSoil) { inSoil = soil; Fx.WormBurst(at + fwd * 0.6f, 1f); CameraFollow.Instance?.Shake(0.25f, 0.3f); Sfx.Play(Sfx.Id.Dig, 1f, 0.15f); }
            if (soil && Time.time >= nextDirt) { nextDirt = Time.time + 0.035f; Fx.WormDirt(at + fwd * 0.8f, fwd); }
            if (Time.time >= nextRumble)
            {
                nextRumble = Time.time + 0.34f;
                if (soil) { Sfx.PlayPitched(Sfx.Id.Rumble, 0.55f, Random.Range(0.85f, 1.1f)); CameraFollow.Instance?.Shake(0.09f, 0.34f); }
            }
        }
    }
}
