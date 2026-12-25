using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  NUBES DE GAS VENENOSO (0.21, bidón de gas). Como el fuego
    ///  (<see cref="FireSystem"/>), no son objetos de red: el servidor dice
    ///  dónde nacen (<see cref="NetworkTurnManager.GasClientRpc"/>) y cada PC
    ///  las simula igual: suben un poco, se frenan y el VIENTO las arrastra.
    ///  El daño lo decide SOLO el servidor (<see cref="ServerTick"/>): quien
    ///  respire el gas queda envenenado unos turnos y pierde algo de vida.
    /// </summary>
    public class GasSystem : MonoBehaviour
    {
        private struct Puff { public Vector2 pos, vel; public float life, maxLife, size; public SpriteRenderer sr; }

        private static GasSystem instance;
        private readonly List<Puff> puffs = new();

        /// <summary>0.50 (local) El VENTILADOR sopla: lo que está en el cono se aleja.</summary>
        public static void Blow(Vector2 origin, Vector2 dir, float range, float strength)
        {
            if (instance == null) return;
            var l = instance.puffs;
            for (int i = 0; i < l.Count; i++)
            {
                var p = l[i];
                Vector2 d = p.pos - origin;
                float dist = d.magnitude;
                if (dist > range || dist < 0.01f || Vector2.Dot(d / dist, dir) < 0.75f) continue;
                p.vel += dir * strength * (1f - dist / range);
                l[i] = p;
            }
        }

        // ------------------------------------------------------------ 1.0: la aspiradora
        private static readonly List<Puff> tank = new();
        public static int CountIn(Vector2 origin, Vector2 dir, float range)
        {
            if (instance == null) return 0;
            int n = 0; var l = instance.puffs;
            for (int i = 0; i < l.Count; i++)
            {
                var p = l[i]; Vector2 d = p.pos - origin; float dist = d.magnitude;
                if (dist > range || dist > 0.5f && Vector2.Dot(d / dist, dir) < 0.75f) continue;
                n++;
            }
            return n;
        }
        /// <summary>(Todos) Lo de delante va hacia la boquilla; lo que llega, al depósito.</summary>
        public static void Suck(Vector2 origin, Vector2 dir, float range)
        {
            if (instance == null) return;
            var l = instance.puffs;
            for (int i = l.Count - 1; i >= 0; i--)
            {
                var p = l[i]; Vector2 d = p.pos - origin; float dist = d.magnitude;
                if (dist > range || dist > 0.5f && Vector2.Dot(d / dist, dir) < 0.75f) continue;
                if (dist < 0.55f) { if (p.sr != null) Destroy(p.sr.gameObject); tank.Add(p); l.RemoveAt(i); continue; }
                p.vel = Vector2.Lerp(p.vel, -d / dist * 6f, 0.5f);
                l[i] = p;
            }
        }
        /// <summary>(Todos) Y fuera todo de golpe.</summary>
        public static void Spit(Vector2 origin, Vector2 dir)
        {
            foreach (var p in tank) Spawn(origin + dir * 0.4f, (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-14f, 14f)) * dir) * Random.Range(4f, 8f), p.life, p.size);
            tank.Clear();
        }
        private Sprite soft;
        private float nextServerTick;
        private readonly Dictionary<NetworkHealth, float> lastHurt = new();

        private static GasSystem I
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[Gas]");
                    instance = go.AddComponent<GasSystem>();
                }
                return instance;
            }
        }

        /// <summary>0.99.21 — ¿Hay una nube que prender junto a <paramref name="at"/>? La recién soltada aún no arde.</summary>
        public static bool FindBurnable(Vector2 at, float reach, out Vector2 puff)
        {
            puff = at; if (instance == null) return false;
            float best = float.MaxValue;
            foreach (var p in instance.puffs)
            {
                if (p.maxLife - p.life < 0.5f || p.life < 0.3f) continue;
                float d = (p.pos - at).magnitude; if (d > reach + p.size * 0.95f || d >= best) continue;
                best = d; puff = p.pos;
            }
            return best < float.MaxValue;
        }
        /// <summary>(Todos) Arden las nubes de alrededor: desaparecen. Devuelve cuántas.</summary>
        public static int Burn(Vector2 at, float radius)
        {
            if (instance == null) return 0;
            int n = 0; var l = instance.puffs;
            for (int i = l.Count - 1; i >= 0; i--)
                if ((l[i].pos - at).sqrMagnitude < radius * radius) { if (l[i].sr != null) Destroy(l[i].sr.gameObject); l.RemoveAt(i); n++; }
            return n;
        }

        /// <summary>¿Hay gas en el mapa? (el turno espera un poco a que se disipe la nube recién soltada).</summary>
        public static bool Any => instance != null && instance.puffs.Count > 0;

        /// <summary>(Todos los PCs) Nace una nube.</summary>
        public static void Spawn(Vector2 pos, Vector2 vel, float life, float size)
        {
            var g = I;
            life *= WeatherRules.GasLife;   // 0.30: la lluvia disuelve el gas (igual en todos los PCs)
            if (g.soft == null) g.soft = SoftCircle();
            var go = new GameObject("Gas");
            go.transform.SetParent(g.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = g.soft;
            sr.sortingOrder = 220;
            g.puffs.Add(new Puff { pos = pos, vel = vel, life = life, maxLife = life, size = size, sr = sr });
        }

        /// <summary>(Servidor) Crea una nube grande en <paramref name="at"/> y la reparte a todos.</summary>
        public static void ServerRelease(Vector2 at, int count = 10)
        {
            var tm = NetworkTurnManager.Instance;
            if (tm == null || !tm.IsServer) return;
            var pos = new Vector2[count];
            var vel = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                pos[i] = at + Random.insideUnitCircle * 0.5f;
                vel[i] = Random.insideUnitCircle * 1.8f + Vector2.up * 0.15f;   // 0.28: la nube se queda a la altura de las ratas
            }
            tm.GasClientRpc(pos, vel);
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: GasSystem.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            float dt = Time.deltaTime;
            float wind = NetworkTurnManager.WindAcceleration;
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var p = puffs[i];
                p.life -= dt;
                if (p.life <= 0f || p.sr == null)
                {
                    if (p.sr != null) Destroy(p.sr.gameObject);
                    puffs.RemoveAt(i);
                    continue;
                }
                p.vel += new Vector2(wind * 0.35f, 0.04f) * dt;   // el viento lo arrastra, sube despacio
                p.vel *= Mathf.Exp(-1.2f * dt);
                p.pos += p.vel * dt;
                float age = 1f - p.life / p.maxLife;
                float grow = Mathf.Lerp(0.6f, 1.25f, Mathf.Clamp01(age * 3f));
                float alpha = Mathf.Clamp01(p.life / 1.5f) * Mathf.Clamp01(age * 8f) * 0.55f;
                p.sr.transform.position = new Vector3(p.pos.x, p.pos.y, -1f);
                p.sr.transform.localScale = Vector3.one * p.size * grow * 2.2f;
                p.sr.color = new Color(0.45f, 0.75f, 0.25f, alpha);
                puffs[i] = p;
            }
            if (puffs.Count == 0 && instance == this && lastHurt.Count > 0) lastHurt.Clear();

            var tm = NetworkTurnManager.Instance;
            if (tm != null && tm.IsServer && puffs.Count > 0 && Time.time >= nextServerTick)
            {
                nextServerTick = Time.time + 0.4f;
                ServerTick();
            }
        }

        /// <summary>(Servidor) Quien esté dentro de una nube: envenenada y un poco de daño (una vez por segundo como mucho).</summary>
        private void ServerTick()
        {
            foreach (var h in FindObjectsByType<NetworkHealth>(FindObjectsSortMode.None))
            {
                if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                Vector2 b = h.BodyCenter;
                bool inside = false;
                foreach (var p in puffs)
                {
                    float r = p.size * 1.15f;   // 0.22: casi lo que se ve (antes 0.9: la nube "no hacía nada")
                    if ((p.pos - b).sqrMagnitude < r * r && p.life > 0.4f) { inside = true; break; }
                }
                if (!inside) continue;
                if (lastHurt.TryGetValue(h, out float t) && Time.time - t < 1f) continue;
                lastHurt[h] = Time.time;
                h.PoisonServer(3);
                h.ApplyDamageServer(3, b, DamageType.Poison);
            }
        }

        private static Sprite SoftCircle()
        {
            const int n = 48;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    float wobble = 0.8f + 0.2f * Mathf.PerlinNoise(x * 0.2f, y * 0.2f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * wobble));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }
    }
}
