using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.41 — AGUA DE LAS ARMAS (pistola de agua y globos de agua).
    ///
    ///  Funciona igual que el fuego (<see cref="FireSystem"/>):
    ///   • El SERVIDOR decide de dónde sale el agua y lo manda a todos con
    ///     <see cref="NetworkTurnManager.WaterClientRpc"/> (posiciones y
    ///     velocidades). Cada PC simula las gotas por su cuenta (el terreno es
    ///     idéntico, así que caen casi igual en todos). Son baratas: no son
    ///     objetos de red, solo un SpriteRenderer reciclado cada una.
    ///   • Lo que HACE el agua lo decide solo el servidor, con SUS gotas:
    ///       – EMPUJA: cada gota que choca con una rata le suma un empujoncito
    ///         en la dirección en que iba. Se junta y se manda cada
    ///         <see cref="PushTick"/> s (<see cref="NetworkHealth.PushClientRpc"/>),
    ///         que no frena la caída: un chorro largo te arrastra por el suelo
    ///         o te tira por un barranco.
    ///       – AHOGA: las gotas que le caen ENCIMA (desde arriba y bajando)
    ///         cuentan como tragos de agua → daño de tipo Drown. Si estás
    ///         debajo de un chorro o de un globo que revienta, te ahogas.
    ///   • Apaga el FUEGO que toca (<see cref="FireSystem.Douse"/>).
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class WaterSystem : MonoBehaviour
    {
        private const int MaxDrops = 900;
        private const float Gravity = 14f;
        /// <summary>Cada cuánto el servidor reparte empujones y ahogos (s).</summary>
        private const float PushTick = 0.2f;
        /// <summary>Empujón por gota (impulso). Un chorro entero ≈ 65 gotas/s.</summary>
        private const float PushPerDrop = 0.2f;
        /// <summary>0.99.3: a quemarropa cada gota empuja esto de más (se pierde en medio segundo de vuelo).</summary>
        private const float CloseBoost = 2.4f;
        /// <summary>Tope de empujón por reparto (para que un globo no la mande a la luna).</summary>
        private const float MaxPushPerTick = 7.5f;
        /// <summary>Daño por cada gota que cae encima (trago de agua).</summary>
        private const float DrownPerDrop = 0.35f;

        private struct Drop
        {
            public Vector2 pos, vel;
            public float life, age;
            public bool dirty;   // 0.50: agua de cloaca (géiser), marrón
            public float lag, size;    // 0.99.7: solo dibujo
            public ulong skip;   // 0.99.3: la rata que dispara (su propio chorro no la moja al salir)
        }

        private static WaterSystem instance;
        private readonly List<Drop> drops = new();

        /// <summary>0.50 (local) El VENTILADOR sopla: lo que está en el cono se aleja.</summary>
        public static void Blow(Vector2 origin, Vector2 dir, float range, float strength)
        {
            if (instance == null) return;
            var l = instance.drops;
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
        private static readonly List<Drop> tank = new();
        public static int CountIn(Vector2 origin, Vector2 dir, float range)
        {
            if (instance == null) return 0;
            int n = 0; var l = instance.drops;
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
            SuckPools(origin + dir * 1.6f, 1.3f, 6);
            var l = instance.drops;
            for (int i = l.Count - 1; i >= 0; i--)
            {
                var p = l[i]; Vector2 d = p.pos - origin; float dist = d.magnitude;
                if (dist > range || dist > 0.5f && Vector2.Dot(d / dist, dir) < 0.75f) continue;
                if (dist < 0.55f) { tank.Add(p); l.RemoveAt(i); continue; }
                p.vel = Vector2.Lerp(p.vel, -d / dist * 9f, 0.5f);
                l[i] = p;
            }
        }
        /// <summary>(Todos) Y fuera todo de golpe.</summary>
        public static void Spit(Vector2 origin, Vector2 dir)
        {
            foreach (var p in tank) Spawn(origin + dir * 0.4f, (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-14f, 14f)) * dir) * Random.Range(8f, 14f), p.life, p.dirty);
            tank.Clear();
        }
        private readonly List<NetworkHealth> rats = new();
        private float ratsRefreshAt, nextTick, nextSplashSound;
        private WaterDeathZone sea;

        // Lo que ha recibido cada rata desde el último reparto (servidor).
        private readonly Dictionary<NetworkHealth, Vector2> pushAcc = new();
        private readonly Dictionary<NetworkHealth, float> drownAcc = new();

        /// <summary>Gotas vivas ahora mismo (pruebas).</summary>
        public static int ActiveCount => instance != null ? instance.drops.Count : 0;

        private static WaterSystem I
        {
            get
            {
                if (instance == null)
                {
                    // De la escena (no persistente): al cambiar de escena desaparece.
                    var go = new GameObject("[Agua de las armas]");
                    instance = go.AddComponent<WaterSystem>();
                }
                return instance;
            }
        }

        /// <summary>
        ///  (SERVIDOR) Echa agua: <paramref name="count"/> gotas desde
        ///  <paramref name="at"/> con velocidad <paramref name="baseVel"/> ±
        ///  <paramref name="spread"/>. Las ven y simulan todos los PCs.
        /// </summary>
        public static void ServerSpray(Vector2 at, Vector2 baseVel, float spread, int count, float life = 2.5f, bool dirty = false)
        {
            if (count <= 0) return;
            var pos = new Vector2[count];
            var vel = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                pos[i] = at + Random.insideUnitCircle * 0.1f;
                vel[i] = baseVel + Random.insideUnitCircle * spread;
            }
            var tm = NetworkTurnManager.Instance;
            if (tm != null && tm.IsSpawned) tm.WaterClientRpc(pos, vel, life, dirty);
            else for (int i = 0; i < count; i++) Spawn(pos[i], vel[i], life, dirty);   // sin red (pruebas)
        }

        /// <summary>(Local) Crea una gota. Lo llama el ClientRpc en cada PC.</summary>
        public static void Spawn(Vector2 pos, Vector2 vel, float life, bool dirty = false)
        {
            var w = I;
            if (w.drops.Count >= MaxDrops) w.drops.RemoveAt(0);
            w.drops.Add(new Drop { pos = pos, vel = vel, life = life * Random.Range(0.85f, 1.15f) * WeatherRules.WaterLife, dirty = dirty, lag = Random.Range(0f, 0.065f), size = Random.value, skip = Shooter(pos) });   // 0.50: con calor se evapora
        }

        /// <summary>
        ///  0.99.3 — La rata del turno, si la gota sale de su boquilla. Antes, para que
        ///  el chorro no la mojara a ella, las gotas no chocaban con NADIE en su primera
        ///  décima de segundo: a quemarropa atravesaban a la otra rata sin tocarla.
        /// </summary>
        private static ulong Shooter(Vector2 pos)
        {
            var tm = NetworkTurnManager.Instance;
            if (tm == null || !tm.IsSpawned) return ulong.MaxValue;
            ulong id = tm.CurrentRatId.Value;
            foreach (var m in NetworkPlayerMovement.All)
                if (m != null && m.IsSpawned && m.NetworkObjectId == id && m.Health != null && (m.Health.BodyCenter - pos).sqrMagnitude < 1.1f) return id;
            return ulong.MaxValue;
        }

        private static readonly List<Vector2> scooped = new();

        /// <summary>0.99.3 — Una explosión levanta el agua de los charcos: sale volando en gotas y, al caer, vuelve a encharcar.</summary>
        public static void BlastPools(Vector2 at, float radius)
        {
            if (WaterPools.Count == 0) return;
            scooped.Clear();
            WaterPools.Scoop(at, radius * 0.9f, 260, scooped);
            foreach (var p in scooped)
            {
                Vector2 d = p - at;
                Vector2 dir = (d.sqrMagnitude > 0.001f ? d.normalized : Vector2.up) + Vector2.up * 1.1f;
                Spawn(p, dir.normalized * Random.Range(4f, 10f) + Random.insideUnitCircle, 3.5f);
            }
        }

        /// <summary>0.99.3 — El TORNADO sorbe los charcos por los que pasa.</summary>
        public static void SuckPools(Vector2 at, float radius, int max)
        {
            if (WaterPools.Count == 0) return;
            scooped.Clear();
            WaterPools.Scoop(at, radius, max, scooped);
            foreach (var p in scooped) Spawn(p, new Vector2((at.x - p.x) * 1.5f + Random.Range(-1.5f, 1.5f), Random.Range(7f, 13f)), 3.5f);
        }

        /// <summary>SOLO PRUEBAS: borra todas las gotas.</summary>
        public static void TestClearAll()
        {
            if (instance != null) instance.drops.Clear();
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private static bool IsServerSide
        {
            get
            {
                var nm = NetworkManager.Singleton;
                return nm == null || !nm.IsListening || nm.IsServer;
            }
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: WaterSystem.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (sea == null) sea = FindFirstObjectByType<WaterDeathZone>();
            if (Time.time >= ratsRefreshAt)
            {
                ratsRefreshAt = Time.time + 0.4f;
                rats.Clear();
                foreach (var m in NetworkPlayerMovement.All)   // 0.95: la lista de ratas (solo ellas llevan vida)
                {
                    if (m == null || !m.isActiveAndEnabled) continue;
                    var h = m.Health;
                    if (h != null && h.IsSpawned && !h.IsDead.Value) rats.Add(h);
                }
            }

            bool server = IsServerSide;
            float wind = NetworkTurnManager.WindAcceleration;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.age += dt;
                d.life -= dt;
                if (d.life <= 0f || (sea != null && d.pos.y < sea.SurfaceY)) { drops.RemoveAt(i); continue; }

                d.vel.y -= Gravity * dt;
                d.vel.x += wind * 0.35f * dt;
                Vector2 next = d.pos + d.vel * dt;

                // Contra el terreno: salpica, apaga el fuego de alrededor y se acaba.
                if (DestructibleTerrain.IsSolidAtWorld(next))
                {
                    if (Random.value < 0.55f) LiquidSpray.Water.Hit(d.pos, d.vel, 1f, d.dirty ? -1f : 0f);
                    if (Random.value < 0.15f) DestructibleTerrain.StainAtWorld(next, new Color32(52, 44, 40, 255), 1, 0.25f);   // tierra mojada
                    FireSystem.Douse(d.pos, 0.45f);
                    WaterPools.Pour(d.pos);   // 0.99.3: el agua no desaparece, hace charco
                    drops.RemoveAt(i);
                    continue;
                }
                if (LavaPools.IsLava(next))   // 0.99.7: vapor, y la lava se va haciendo roca
                {
                    LavaPools.Wet(next, 0.45f);
                    drops.RemoveAt(i);
                    continue;
                }
                if (d.age > 0.08f && d.vel.y < 0f && WaterPools.IsWater(next))   // cae en un charco: lo llena
                {
                    if (Random.value < 0.4f) LiquidSpray.Water.Hit(d.pos, d.vel, 0.8f);
                    WaterPools.Pour(next);
                    drops.RemoveAt(i);
                    continue;
                }
                d.pos = next;

                // Contra una rata: se acaba y (en el servidor) cuenta.
                if (HitRat(d, server))
                {
                    drops.RemoveAt(i);
                    continue;
                }
                drops[i] = d;
            }

            Draw();

            if (server && Time.time >= nextTick)
            {
                nextTick = Time.time + PushTick;
                ServerApply();
            }
        }

        /// <summary>¿La gota ha dado a una rata? En el servidor apunta el empujón y el trago.</summary>
        private bool HitRat(in Drop d, bool server)
        {
            foreach (var h in rats)
            {
                if (h == null) continue;
                if (d.age < 0.3f && h.NetworkObjectId == d.skip) continue;
                Vector2 c = h.BodyCenter;
                if (Mathf.Abs(d.pos.x - c.x) > 0.3f || d.pos.y < c.y - 0.38f || d.pos.y > c.y + 0.42f) continue;

                if (Random.value < 0.7f) LiquidSpray.Water.Hit(d.pos, -d.vel * 0.8f, 1f, d.dirty ? -1f : 0f);
                FireSystem.Douse(c, 0.5f);   // a la rata que ardía, se le apaga el fuego de encima
                if (Time.time >= nextSplashSound)
                {
                    nextSplashSound = Time.time + 0.18f;
                    Sfx.Play(Sfx.Id.Plip, 0.35f, 0.25f);
                }
                if (server)
                {
                    pushAcc.TryGetValue(h, out var p);
                    // Cuanto más cerca de la boquilla, más empuja (como en Worms)
                    pushAcc[h] = p + d.vel.normalized * (PushPerDrop * Mathf.Lerp(CloseBoost, 0.8f, d.age / 0.45f));
                    // Desde ARRIBA y bajando = le cae encima → trago de agua.
                    if (d.vel.y < -0.5f && d.pos.y > c.y + 0.05f)
                    {
                        drownAcc.TryGetValue(h, out var a);
                        drownAcc[h] = a + DrownPerDrop;
                    }
                }
                return true;
            }
            return false;
        }

        /// <summary>(SERVIDOR) Reparte lo acumulado: empujones y daño por ahogo.</summary>
        private void ServerApply()
        {
            if (pushAcc.Count == 0 && drownAcc.Count == 0) return;
            foreach (var kv in pushAcc)
            {
                var h = kv.Key;
                if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                Vector2 f = kv.Value;
                if (f.sqrMagnitude < 0.0001f) continue;
                f = Vector2.ClampMagnitude(f, MaxPushPerTick);
                // Un poquito hacia arriba: así la despega del suelo y la arrastra
                // en vez de clavarla contra él.
                if (Mathf.Abs(f.x) > 0.3f) f.y = Mathf.Max(f.y, Mathf.Abs(f.x) * 0.25f);
                h.PushClientRpc(f, 0.3f);
                // 0.50: mojada → se despega del pegamento y las avispas la dejan en paz
                var mv = h.GetComponent<NetworkPlayerMovement>();
                if (mv != null) mv.MarkWetServer(3f);
            }
            foreach (var kv in drownAcc)
            {
                var h = kv.Key;
                if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                int dmg = Mathf.FloorToInt(kv.Value);
                if (dmg <= 0) continue;
                h.ApplyDamageServer(dmg, h.BodyCenter + Vector2.up * 0.3f, DamageType.Drown, h.BodyCenter + Vector2.up);
            }
            // Lo que sobra de daño (decimales) se guarda para el siguiente reparto.
            var keep = new List<(NetworkHealth, float)>();
            foreach (var kv in drownAcc) { float rest = kv.Value - Mathf.Floor(kv.Value); if (rest > 0.01f && kv.Key != null) keep.Add((kv.Key, rest)); }
            pushAcc.Clear();
            drownAcc.Clear();
            foreach (var (h, r) in keep) drownAcc[h] = r;
        }

        // ============================================================
        //  DIBUJO
        // ============================================================
        /// <summary>0.99.7 — Las pinta <see cref="LiquidSpray"/> todas juntas: salen en chorro y se rompen en gotas.</summary>
        private void Draw()
        {
            if (drops.Count == 0) return;
            var spray = LiquidSpray.Water;
            foreach (var d in drops)
            {
                // Salen de cuatro en cuatro: cada una se pinta un poco retrasada y el chorro no tiene huecos
                float lag = Mathf.Min(d.lag, d.age);
                Vector2 p = d.pos - d.vel * lag;
                // Al salir son iguales (chorro liso); al romperse, unas gordas y muchas pequeñas
                float own = Mathf.Lerp(1f, 0.50f + 0.75f * d.size * d.size, Mathf.Clamp01(d.age * 2.2f - 0.25f));
                float r = Mathf.Lerp(0.12f, 0.20f, d.age * 3f) * own * Mathf.Clamp01(d.life * 3f);
                spray.Blob(p, d.vel, r, d.dirty ? -1f : Mathf.Clamp01(d.age * 0.9f - 0.15f) * 0.5f);
            }
        }
    }
}
