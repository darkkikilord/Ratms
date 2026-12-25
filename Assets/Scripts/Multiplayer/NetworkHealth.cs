using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  Vida de la rata en MULTIJUGADOR.
    ///
    ///  Claves de diseño:
    ///   • El SERVIDOR es la única autoridad sobre la vida. Nadie más puede
    ///     bajársela (así nadie puede hacer trampa aunque modifique su cliente).
    ///   • <see cref="CurrentHealth"/> e <see cref="IsDead"/> son NetworkVariables:
    ///     el servidor las escribe, todos los clientes las leen y reaccionan.
    ///   • El feedback (popup de daño flotante + numerito de vida) lo gestionan
    ///     <see cref="WorldDamagePopup"/> y <see cref="RatHealthLabel"/>. Ambos
    ///     son scripts programáticos — NO necesitan prefab — así nos quitamos
    ///     de encima los problemas que dieron los TMP_UI dentro de Canvas.
    ///
    ///  Flujo normal de daño:
    ///   1. Un misil/granada (en el servidor) detecta colisión/explosión.
    ///   2. Llama a <see cref="ApplyDamageServer"/> con el tipo de daño.
    ///   3. El servidor actualiza CurrentHealth y dispara el popup en todos
    ///      los clientes vía <see cref="ShowDamagePopupClientRpc"/>.
    ///   4. Si la vida llega a 0, el servidor marca IsDead=true.
    /// </summary>
    public partial class NetworkHealth : NetworkBehaviour
    {
        [Header("Vida")]
        [SerializeField] private int maxHealth = 100;

        [Header("Muerte")]
        [Tooltip("Si está ON, al morir desactiva el GameObject (como el single-player). Si está OFF, solo oculta visuales.")]
        [SerializeField] private bool disableOnDeath = true;

        // ==============================================================
        // Estado sincronizado
        // ==============================================================
        /// <summary>Vida actual. Solo escribible por el servidor.</summary>
        public readonly NetworkVariable<int> CurrentHealth = new(
            value: 100,
            readPerm: NetworkVariableReadPermission.Everyone,
            writePerm: NetworkVariableWritePermission.Server);

        /// <summary>true = rata KO. Al cambiar, todos los clientes la apagan.</summary>
        public readonly NetworkVariable<bool> IsDead = new(
            value: false,
            readPerm: NetworkVariableReadPermission.Everyone,
            writePerm: NetworkVariableWritePermission.Server);

        /// <summary>Vida máxima de ESTA rata (regla de partida; la sabe todo el mundo).</summary>
        public readonly NetworkVariable<int> MaxHealthNet = new(0);

        public int MaxHealth => MaxHealthNet.Value > 0 ? MaxHealthNet.Value : maxHealth;

        // ==============================================================
        // MUTILACIONES (las decide el servidor; todos las ven igual)
        // ==============================================================
        /// <summary>
        ///  Lesiones de la rata, empaquetadas en un byte:
        ///  bits 0-1 = patas perdidas (0-2), bits 2-3 = brazos perdidos (0-2),
        ///  bit 4 = cabeza herida (tuerta), bit 5 = pata de palo (prótesis),
        ///  bit 6 = garfio (prótesis).
        /// </summary>
        public readonly NetworkVariable<byte> Injuries = new(0);

        // ---------------- 0.21: VENENO ----------------
        /// <summary>Turnos de veneno que le quedan (0 = sana). Cada turno de su equipo pierde vida.</summary>
        public readonly NetworkVariable<byte> PoisonTurns = new(0);
        public bool Poisoned => PoisonTurns.Value > 0;
        public const int PoisonDamagePerTurn = 6;

        /// <summary>(Servidor) Envenena <paramref name="turns"/> turnos (no se acumula: se queda el mayor).</summary>
        public void PoisonServer(int turns)
        {
            if (!IsServer || IsDead.Value) return;
            if (PoisonTurns.Value == 0) StatusClientRpc(0);
            PoisonTurns.Value = (byte)Mathf.Clamp(Mathf.Max(PoisonTurns.Value, turns), 0, 9);
        }

        /// <summary>(Servidor) Al empezar el turno de su equipo: el veneno hace su efecto.</summary>
        public void PoisonTickServer()
        {
            if (!IsServer || IsDead.Value || PoisonTurns.Value == 0) return;
            PoisonTurns.Value--;
            ApplyDamageServer(Mathf.Min(PoisonDamagePerTurn, Mathf.Max(1, CurrentHealth.Value - 1)), BodyCenter, DamageType.Poison);
        }

        /// <summary>Aviso de estado sobre la rata: 0 envenenada, 1 quemada, 2 cegada, 3 amputada.</summary>
        [ClientRpc]
        public void StatusClientRpc(byte kind)
        {
            Vector2 b = BodyCenter + Vector2.up * 1.25f;
            switch (kind)
            {
                case 0: WorldDamagePopup.SpawnImpact(b, "¡ENVENENADA!", new Color(0.55f, 0.95f, 0.3f)); Sfx.Play(Sfx.Id.Ouch, 0.7f); break;
                case 1: WorldDamagePopup.SpawnImpact(b, "¡QUEMADA!", new Color(1f, 0.6f, 0.15f)); break;
                case 2: WorldDamagePopup.SpawnImpact(b, "¡CEGADA!", new Color(0.8f, 0.8f, 1f)); break;
                default: WorldDamagePopup.SpawnImpact(b, "¡AMPUTADA!", new Color(1f, 0.3f, 0.25f)); break;
            }
        }

        public const int ZoneLegs = 0, ZoneArms = 1, ZoneHead = 2, ZoneTail = 3;   // 1.0: la cola, bit 7

        public int LegsLost => Injuries.Value & 3;
        public int ArmsLost => (Injuries.Value >> 2) & 3;
        public bool HeadHurt => (Injuries.Value & 16) != 0;
        public bool HasPegLeg => (Injuries.Value & 32) != 0;
        public bool HasHook => (Injuries.Value & 64) != 0;

        /// <summary>Sin patas (y sin pata de palo): va arrastrándose y no salta.</summary>
        public bool Crawling => LegsLost >= 2 && !HasPegLeg;

        /// <summary>¿Puede sujetar armas? Sin brazos solo muerde (el garfio lo arregla a medias).</summary>
        public bool CanUseHands => ArmsLost < 2 || HasHook;

        /// <summary>Multiplicador de la velocidad al andar.</summary>
        public float SpeedFactor => LegsLost == 0 ? 1f : LegsLost == 1 ? (HasPegLeg ? 0.9f : 0.6f) : (HasPegLeg ? 0.55f : 0.35f);

        /// <summary>Multiplicador del salto (0 = no puede saltar).</summary>
        public float JumpFactor => (LegsLost == 0 ? 1f : LegsLost == 1 ? (HasPegLeg ? 0.92f : 0.72f) : (HasPegLeg ? 0.6f : 0f))
                                    * (TailLost ? 0.94f : 1f);   // 1.0: sin cola pierde el equilibrio

        /// <summary>Grados que TIEMBLA la puntería (manca sin garfio, o tuerta).</summary>
        public float AimWobbleDeg =>
            (ArmsLost == 0 || (ArmsLost == 1 && HasHook) ? 0f : 7f) + (HeadHurt ? 5f : 0f);

        /// <summary>¿Le vendría bien una prótesis? (le falta algo sin arreglar)</summary>
        public bool NeedsProsthesis => (LegsLost > 0 && !HasPegLeg) || (ArmsLost > 0 && !HasHook);

        /// <summary>Texto corto de las lesiones (para el HUD). Vacío si está entera.</summary>
        public string InjuryText
        {
            get
            {
                var parts = new System.Collections.Generic.List<string>();
                if (LegsLost == 1) parts.Add(HasPegLeg ? "pata de palo" : "coja");
                else if (LegsLost >= 2) parts.Add(HasPegLeg ? "sin patas (pata de palo)" : "SIN PATAS");
                if (ArmsLost == 1) parts.Add(HasHook ? "garfio" : "manca");
                else if (ArmsLost >= 2) parts.Add(HasHook ? "sin brazos (garfio)" : "SIN BRAZOS");
                if (HeadHurt) parts.Add("tuerta");
                if (TailLost) parts.Add("sin cola");
                for (int i = 0; i < parts.Count; i++) parts[i] = Ratms.UI.Loc.T(parts[i]);
                return string.Join(" · ", parts);
            }
        }

        /// <summary>(Servidor) Arranca/rompe una parte del cuerpo. Devuelve false si ya no quedaba nada que romper ahí.</summary>
        public bool InjureServer(int zone)
        {
            if (!IsServer || IsDead.Value) return false;
            int v = Injuries.Value;
            switch (zone)
            {
                case ZoneLegs: if (LegsLost >= 2) return false; v = (v & ~3) | (LegsLost + 1); break;
                case ZoneArms: if (ArmsLost >= 2) return false; v = (v & ~12) | ((ArmsLost + 1) << 2); break;
                case ZoneTail: if (TailLost || !HasOwnTail) return false; v |= 128; break;
                default: if (HeadHurt) return false; v |= 16; break;
            }
            LoseLimbServer(zone);   // 1.0: se queda suelta en el mapa y cualquiera se la puede coser
            Injuries.Value = (byte)v;
            InjuryClientRpc((byte)zone, (byte)(zone == ZoneLegs ? (v & 3) : zone == ZoneArms ? ((v >> 2) & 3) : 1));

            // Aviso grande con humor negro
            var tm = NetworkTurnManager.Instance;
            var m = GetComponent<NetworkPlayerMovement>();
            if (tm != null && m != null && !m.IsTestDummy)
            {
                string n = m.RatName.Value.ToString();
                string fmt = zone == ZoneLegs ? (LegsLost >= 2 ? "¡{0} SE QUEDA SIN PATAS!\nA rastras por la trinchera" : "¡{0} pierde una pata!")
                           : zone == ZoneArms ? (ArmsLost >= 2 ? "¡{0} SIN BRAZOS!\nAhora pelea a MORDISCOS" : "¡{0} pierde un brazo!")
                           : zone == ZoneTail ? "¡{0} se queda sin cola!"
                           : "¡A {0} LE HAN SALTADO UN OJO!";
                string text = Ratms.UI.Loc.Pack(fmt, n);   // cada PC lo traduce al mostrarlo
                tm.AnnounceServer(text, new Color(1f, 0.35f, 0.25f));
            }
            return true;
        }

        /// <summary>(Servidor) Pone una prótesis si le falta algo: pata de palo o garfio. Devuelve el texto o null.</summary>
        public string GiveProsthesisServer()
        {
            if (!IsServer) return null;
            if (LegsLost > 0 && !HasPegLeg) { Injuries.Value = (byte)(Injuries.Value | 32); return "¡PATA DE PALO!"; }
            if (ArmsLost > 0 && !HasHook) { Injuries.Value = (byte)(Injuries.Value | 64); return "¡GARFIO!"; }
            return null;
        }

        /// <summary>Si es true, el próximo golpe que no mate SIEMPRE arranca algo (prueba automática).</summary>
        public static bool ForceInjuries;

        /// <summary>
        ///  (Servidor) ¿Este golpe arranca algo? Probabilidad según el daño y
        ///  la vida que queda; la ZONA según de dónde venga: por debajo
        ///  (dinamita a los pies, caída) → patas; por arriba → cabeza; de
        ///  lado o a bocajarro → brazos.
        /// </summary>
        private void TryInjureServer(int amount, int newHp, DamageType type, Vector2? source)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Daño: mutilación");   // 0.83: prueba de rendimiento
            if (!MatchRules.EffectiveMutilations || type == DamageType.Water || type == DamageType.Drown || newHp <= 0) return;
            float hpFrac = newHp / (float)Mathf.Max(1, MaxHealth);
            float chance = type == DamageType.Fall ? (amount >= 20 ? 0.5f : 0f)
                         : amount >= 35 ? 0.75f : amount >= 25 ? 0.45f : (amount >= 12 && hpFrac <= 0.4f) ? 0.3f : 0f;
            if (ForceInjuries && amount >= 5) chance = 1f;
            if (Random.value >= chance) return;

            int zone;
            if (type == DamageType.Fall) zone = ZoneLegs;
            else if (source.HasValue)
            {
                Vector2 d = source.Value - BodyCenter;
                zone = d.y < -0.18f ? ZoneLegs : d.y > 0.4f ? ZoneHead : ZoneArms;
            }
            else zone = Random.value < 0.65f ? ZoneArms : ZoneHead;

            if (zone != ZoneHead && Random.value < 0.18f && InjureServer(ZoneTail)) return;   // 1.0: a veces, la cola

            // Si esa parte ya no tiene nada que romper, pasa a la siguiente.
            for (int k = 0; k < 3; k++)
            {
                if (InjureServer(zone)) return;
                zone = (zone + 1) % 3;
            }
        }

        [ClientRpc]
        private void InjuryClientRpc(byte zone, byte lostNow)
        {
            Vector2 b = BodyCenter;
            Vector2 at = zone == ZoneLegs || zone == ZoneTail ? b + Vector2.down * 0.2f : zone == ZoneHead ? b + Vector2.up * 0.25f : b;
            Fx.LimbOff(at, zone);
            // 0.42: la pata o el brazo DE VERDAD sale volando y se queda en el suelo
            var lookL = GetComponent<RatAppearance>();
            if (lookL != null) lookL.DropLimb(zone, lostNow, b + new Vector2(Random.Range(-0.6f, 0.6f), -0.4f));
            Sfx.Play(Sfx.Id.Splat, 0.6f);
            Sfx.PlayPitched(Sfx.Id.Squelch, 0.8f, Random.Range(1f, 1.3f));   // 0.39: ¡chof!
            RatVoice.Say(this, RatVoice.Kind.Hurt);   // 0.33: su propia voz
            if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.15f, 0.25f);
            string t = zone == ZoneLegs ? (LegsLost >= 2 ? "¡MIS PATAS!" : "¡MI PATA!")
                     : zone == ZoneArms ? (ArmsLost >= 2 ? "¡MIS BRAZOS!" : "¡MI BRAZO!")
                     : zone == ZoneTail ? "¡MI COLA!" : "¡MI OJO!";
            WorldDamagePopup.SpawnImpact(b + Vector2.up * 1.15f, t, new Color(1f, 0.3f, 0.25f));
        }

        /// <summary>Vida inicial para la PRÓXIMA rata que se spawnee (servidor). 0 = la del prefab.</summary>
        public static int SpawnNextMaxHealth;

        private Collider2D bodyCollider;

        /// <summary>
        ///  Centro REAL del cuerpo de la rata (centro de su collider).
        ///
        ///  ¡OJO! El pivote del prefab (transform.position) está ~0.8 u POR
        ///  DEBAJO del cuerpo, dentro del suelo. Para distancias de explosión,
        ///  popups, golpes o "¿ha tocado el agua?" hay que usar esto, no
        ///  transform.position.
        /// </summary>
        /// <summary>
        ///  0.30 — Distancia "efectiva" de una explosión a esta rata: se divide
        ///  por el tamaño del cuerpo. A la gigante (×1,3) una explosión a 2 u le
        ///  pega como si estuviera a 1,5 u; a la enana (×0,75), como a 2,7 u.
        /// </summary>
        public float BlastDistance(Vector2 at)
        {
            if (movementRef == null) movementRef = GetComponent<NetworkPlayerMovement>();
            float s = movementRef != null ? Mathf.Max(0.5f, movementRef.Body.HitScale) : 1f;
            return Vector2.Distance(at, BodyCenter) / s;
        }
        private NetworkPlayerMovement movementRef;

        public Vector2 BodyCenter
        {
            get
            {
                if (!gameObject.activeInHierarchy && deadCenter != Vector2.zero) return deadCenter;
                if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
                return bodyCollider != null && bodyCollider.enabled
                    ? (Vector2)bodyCollider.bounds.center
                    : (Vector2)transform.position;
            }
        }

        /// <summary>
        ///  0.41 — Altura de los PIES de la rata (borde de abajo de su collider).
        ///  El agua mata en cuanto los pies se mojan: antes se miraba el centro
        ///  del cuerpo y, en un fondo poco hondo (playa, canal), la rata se
        ///  quedaba de pie "encima del agua" sin morir.
        /// </summary>
        public float FeetY
        {
            get
            {
                if (!gameObject.activeInHierarchy && deadCenter != Vector2.zero) return deadFeet;
                if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
                return bodyCollider != null && bodyCollider.enabled
                    ? bodyCollider.bounds.min.y
                    : transform.position.y;
            }
        }

        /// <summary>
        ///  Evento que se dispara EN EL SERVIDOR cuando la rata muere.
        ///  El NetworkTurnManager lo escucha para sacar al jugador de la rotación
        ///  de turnos sin esperar al siguiente timeout.
        /// </summary>
        public event System.Action<NetworkHealth> OnDiedServer;

        // ==============================================================
        // CICLO DE VIDA
        // ==============================================================
        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                MaxHealthNet.Value = SpawnNextMaxHealth > 0 ? SpawnNextMaxHealth : maxHealth;
                SpawnNextMaxHealth = 0;
                CurrentHealth.Value = MaxHealthNet.Value;
                IsDead.Value = false;
            }

            IsDead.OnValueChanged += OnDeathStateChanged;

            // Auto-añadir el numerito de vida flotante en TODOS los clientes
            // (host incluido). Es solo visual, no toca lógica.
            EnsureHealthLabel();

            // Late-join safety: si un cliente entra y esta rata ya estaba muerta,
            // que no aparezca viva por un frame.
            if (IsDead.Value) ApplyDeathVisual();
        }

        // Rata malherida (< 35 % de vida): va dejando gotas de sangre (local).
        private float nextDrip;
        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: NetworkHealth.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (!IsSpawned || IsDead.Value || MaxHealth <= 0) return;
            float hp = CurrentHealth.Value / (float)MaxHealth;
            if (hp >= 0.35f || Time.time < nextDrip) return;
            nextDrip = Time.time + Mathf.Lerp(0.15f, 0.7f, hp / 0.35f) * Random.Range(0.7f, 1.3f);
            Fx.Drip(BodyCenter + Vector2.down * 0.15f);
        }

        public override void OnNetworkDespawn()
        {
            IsDead.OnValueChanged -= OnDeathStateChanged;
        }

        /// <summary>
        ///  Añade el componente RatHealthLabel si no estaba ya. Así no hay
        ///  que tocar el prefab de la rata para tener el numerito de vida.
        /// </summary>
        private void EnsureHealthLabel()
        {
            var label = GetComponent<RatHealthLabel>();
            if (label == null) label = gameObject.AddComponent<RatHealthLabel>();
            label.Init(this);
        }

        // ==============================================================
        // DAÑO
        // ==============================================================
        /// <summary>
        ///  Aplica daño. SOLO el servidor puede llamarlo.
        ///  Versión por defecto (compatible hacia atrás): tipo = Generic.
        /// </summary>
        public void ApplyDamageServer(int amount, Vector3 hitPoint)
        {
            ApplyDamageServer(amount, hitPoint, DamageType.Generic);
        }

        /// <summary>
        ///  Aplica daño con un tipo específico — explosión, agua, fuego...
        ///  El popup pintará el color/símbolo correspondiente.
        /// </summary>
        public void ApplyDamageServer(int amount, Vector3 hitPoint, DamageType type, DamageCause cause = DamageCause.Ninguna) => ApplyDamageServer(amount, hitPoint, type, null, cause);

        /// <summary>
        ///  Igual, sabiendo DE DÓNDE viene el golpe (<paramref name="source"/>,
        ///  p. ej. el centro de la explosión): sirve para decidir qué parte
        ///  del cuerpo se arranca.
        /// </summary>
        /// <summary>(Servidor) Una rata ha perdido vida: (rata, vida perdida). Lo usan las estadísticas.</summary>
        public static event System.Action<NetworkHealth, int> OnDamagedServer;

        public void ApplyDamageServer(int amount, Vector3 hitPoint, DamageType type, Vector2? source, DamageCause cause = DamageCause.Ninguna)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Daño: aplicar a una rata");   // 0.83: prueba de rendimiento
            if (!IsServer) return;
            if (IsDead.Value || amount <= 0) return;
            if (Chaos.On(ChaosMod.Glass) && type != DamageType.Water && type != DamageType.Drown) amount *= 3;   // 0.84: ratas de cristal

            int newHp = Mathf.Max(0, CurrentHealth.Value - amount);
            int lost = CurrentHealth.Value - newHp;
            CurrentHealth.Value = newHp;
            OnDamagedServer?.Invoke(this, lost);

            // 1.0: CÓMO muere se decide y se avisa antes que nada (hay muertes sin sangre)
            byte style = DeathNormal; bool tnt = false; float fuse = DeathBomb.Fuse;
            if (newHp <= 0)
            {
                var tmS = NetworkTurnManager.Instance;
                style = DecideDeathStyle(type, amount, hitPoint, source, cause);
                tnt = type != DamageType.Water && style == DeathNormal && tmS != null && tmS.DeathBlastNet.Value;
                byte comic = tmS != null ? tmS.NextComicServer(this, type) : ComicHit.None;
                fuse = tnt ? tmS.DeathFuseServer(comic) : DeathBomb.Fuse;
                DeathStyleClientRpc(style, comic, source.HasValue ? source.Value.x - BodyCenter.x : 0f, fuse);
            }

            // Propagamos el popup a todos los clientes (incluido el dueño).
            // Mandamos el tipo como byte para minimizar el tamaño del paquete.
            ShowDamagePopupClientRpc(amount, hitPoint, (byte)type, newHp <= 0);

            if (newHp <= 0)
            {
                // 0.41: como en Worms, la rata que muere en tierra (no en el
                // agua) saca un detonador de TNT y REVIENTA al cabo de un
                // momento, haciendo daño alrededor. Se apunta ANTES de avisar
                // de la muerte: así el turno y la victoria esperan al bombazo.
                var tmD = NetworkTurnManager.Instance;
                // 0.50: CÓMO muere (decapitada, partida, quemada, ahogada, electrocutada...).
                // Se avisa ANTES de IsDead (las RPC llegan antes que las variables de red).
                if (tnt)
                    tmD.ScheduleDeathBlastServer(BodyCenter, fuse);
                IsDead.Value = true;
                OnDiedServer?.Invoke(this);
            }
            else
            {
                StickServer(cause, type, amount, source);   // 1.0: lo que te dan, se te queda
                TryInjureServer(amount, newHp, type, source);
            }
        }

        /// <summary>(Servidor) Cura a la rata (botiquín), sin pasar de su vida máxima.</summary>
        /// <param name="show">0 = solo el alivio y el número; 1 = jeringa, vendas y número; 2 = jeringa y vendas (el número ya sale en otro sitio); 3 = nada (ya lo enseña quien llama).</param>
        public void HealServer(int amount, byte show = 1)
        {
            if (!IsServer || IsDead.Value || amount <= 0) return;
            int was = CurrentHealth.Value; CurrentHealth.Value = Mathf.Min(MaxHealth, was + amount);
            if (show is 1 or 2) Wraps.Value = true;
            if (show < 3) HealShowClientRpc((short)(CurrentHealth.Value - was), show);
        }
        /// <summary>0.99.25: que curarse se note.</summary>
        [ClientRpc]
        private void HealShowClientRpc(short gained, byte show)
        {
            if (TryGetComponent<RatAppearance>(out var look)) look.HealShow(show != 0);
            if (show < 2 && gained > 0) WorldDamagePopup.SpawnImpact(BodyCenter + Vector2.up * 0.9f, "+" + gained, new Color(0.5f, 1f, 0.5f));
        }

        /// <summary>
        ///  ServerRpc para que un cliente pueda pedir daño (no se usa hoy pero
        ///  está disponible por si en el futuro hay armas cliente-autoritativas).
        /// </summary>
        [ServerRpc(RequireOwnership = false)]
        public void TakeDamageServerRpc(int amount, Vector3 hitPoint)
        {
            ApplyDamageServer(amount, hitPoint, DamageType.Generic);
        }

        // ==============================================================
        // KNOCKBACK (empujón de explosión)
        // ==============================================================
        /// <summary>
        ///  Empuja a esta rata aplicando un impulso a su Rigidbody2D.
        ///
        ///  Se llama desde el servidor (misil/granada al explotar) y lo aplica
        ///  SOLO el Owner de la rata — es quien controla la física de su
        ///  personaje; el NetworkTransform sincroniza el "vuelo" al resto de
        ///  clientes como cualquier otro movimiento normal.
        ///
        ///  Si la rata acaba de morir, no aplicamos empuje (para no mandar el
        ///  cadáver volando por toda la pantalla — opinión de diseño;
        ///  cámbialo si prefieres ragdoll).
        ///
        ///  <paramref name="freeFlightSeconds"/>: durante este tiempo el
        ///  <see cref="NetworkPlayerMovement"/> ignora su linearDamping y el
        ///  maxSpeed. Así el empujón "vuela" de verdad en lugar de frenar en
        ///  medio segundo por la fricción aérea que la rata usa para caminar.
        /// </summary>
        [ClientRpc]
        public void ApplyKnockbackClientRpc(Vector2 force, float freeFlightSeconds = 0.5f)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Daño: empujón");   // 0.83: prueba de rendimiento
            TumbleLook(force);   // 0.99.23: en todos los PCs
            if (!IsOwner) return;
            if (IsDead.Value) return;

            var rb = GetComponent<Rigidbody2D>();
            if (rb == null) return;
            // 0.42: primero la soltamos (si estaba clavada en su sitio, FreezeAll se comería el empujón).
            var move = GetComponent<NetworkPlayerMovement>();
            if (move != null) move.BeginKnockbackFlight(freeFlightSeconds);

            // Reseteamos velocidad vertical para que el empujón "suba" de verdad
            // aunque la rata estuviera ya cayendo. Si la rata se movía horizontal,
            // respetamos ese impulso sumándolo en vez de pisar.
            Vector2 v = rb.linearVelocity;
            v.y = 0f;
            rb.linearVelocity = v;

            // 0.24: las ratas pesadas vuelan menos, las enanas más.
            if (move != null) force *= move.Body.knock;
            if (Chaos.On(ChaosMod.Shove)) force *= 1.75f;   // 0.84: √3 de velocidad = el triple de lejos
            rb.AddForce(force, ForceMode2D.Impulse);
            // 0.99.13: varias bombas seguidas (ataque aéreo, racimo) no se suman hasta el infinito
            rb.linearVelocity = Vector2.ClampMagnitude(rb.linearVelocity, Push.Cap * (Chaos.On(ChaosMod.Shove) ? 1.75f : 1f));
        }

        /// <summary>
        ///  0.41 — EMPUJÓN SUAVE Y CONTINUO (chorro y globos de agua). A
        ///  diferencia de <see cref="ApplyKnockbackClientRpc"/> NO pone a cero
        ///  la velocidad vertical: llegan varios seguidos (uno cada pocas
        ///  décimas) y, si la frenasen, la rata se quedaría flotando en el aire.
        ///  Lo aplica solo el dueño, como el resto de la física de la rata.
        /// </summary>
        [ClientRpc]
        public void PushClientRpc(Vector2 force, float freeFlightSeconds = 0.3f)
        {
            if (!IsOwner || IsDead.Value) return;
            var rb = GetComponent<Rigidbody2D>();
            if (rb == null) return;
            var mv = GetComponent<NetworkPlayerMovement>();
            if (mv != null) mv.BeginKnockbackFlight(freeFlightSeconds);   // suelta el clavado antes del empujón
            if (mv != null) force *= mv.Body.knock;
            rb.AddForce(force, ForceMode2D.Impulse);
        }

        /// <summary>0.99.23: el dibujo da vueltas (la física no cambia).</summary>
        private void TumbleLook(Vector2 force)
        {
            if (IsDead.Value) return;
            var look = GetComponent<RatAppearance>(); var mv = GetComponent<NetworkPlayerMovement>();
            if (look != null) look.Tumble(mv != null ? force * mv.Body.knock : force);
        }

        // ==============================================================
        // POPUPS
        // ==============================================================
        /// <summary>
        ///  Spawnea el popup flotante en TODOS los clientes (cada uno lo crea
        ///  en su escena, no es un objeto en red). El "type" llega como byte
        ///  por la red — lo casteamos a DamageType al llegar.
        /// </summary>
        /// <summary>0.51: en cada PC, cuando una rata recibe daño (rata, cantidad, ¿la mata?).</summary>
        public static event System.Action<NetworkHealth, int, bool> OnDamagedClient;
        /// <summary>0.97: en cada PC, cuando una rata muere (la rata, la del turno que la mató o null, cómo).</summary>
        public static event System.Action<NetworkHealth, NetworkPlayerMovement, DamageType> OnDiedClient;

        [ClientRpc]
        private void ShowDamagePopupClientRpc(int amount, Vector3 hitPoint, byte typeByte, bool lethal)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Daño: avisos en cada PC");   // 0.83: prueba de rendimiento
            DamageType type = (DamageType)typeByte;
            lastDamageType = type;
            WorldDamagePopup.Spawn(hitPoint, amount, type, this);
            OnDamagedClient?.Invoke(this, amount, lethal);   // 0.51: sensación de golpe (GameFeel)
            if (type == DamageType.Water) { Fx.Splash(hitPoint); Sfx.Play(Sfx.Id.Splash); RatVoice.Say(this, RatVoice.Kind.Splash); return; }
            if (type == DamageType.Drown)
            {
                // 0.41: el agua de las armas ahoga, pero no hace sangre: gárgaras.
                Career.OnHit(CurrentTurnRat(), GetComponent<NetworkPlayerMovement>(), amount);
                Fx.Splash(BodyCenter + Vector2.up * 0.25f);
                Sfx.Play(Sfx.Id.Splash, 0.35f, 0.2f);
                RatVoice.Say(this, RatVoice.Kind.Splash, 0.7f);
                var lookW = GetComponent<RatAppearance>();
                if (lookW != null) lookW.HitFlash();
                if (!lethal && PlayerPrefs.GetInt("opt_laughs", 1) == 1 && Random.value < 0.3f)
                    WorldDamagePopup.SpawnImpact(BodyCenter + Vector2.up * 0.9f, RatLines.Mix(RatLines.DrownQuips, RatLines.MemeDrown), new Color(0.6f, 0.85f, 1f));
                return;
            }
            bool laughs = PlayerPrefs.GetInt("opt_laughs", 1) == 1;

            Career.OnHit(CurrentTurnRat(), GetComponent<NetworkPlayerMovement>(), amount);   // 0.35

            // GORE: salpicón de sangre hacia fuera del golpe (mancha el suelo).
            Vector2 away = BodyCenter - (Vector2)hitPoint;
            bool dry = lethal && pendingDeathStyle >= DeathAsh && pendingDeathStyle != DeathHoles && pendingDeathStyle != DeathSkewer && pendingDeathStyle != DeathSlices;   // 1.0: su muerte pone lo suyo
            if (!dry) Fx.Blood(BodyCenter, away.sqrMagnitude > 0.0004f ? away : Vector2.up, lethal && pendingDeathStyle >= DeathAsh ? Mathf.Min(amount, 22) : amount);
            var look = GetComponent<RatAppearance>();
            if (look != null) look.HitFlash();
            // Golpe fuerte: salpica a las ratas que estén pegadas.
            if (amount >= 20) RatAppearance.SplatterAround(BodyCenter, amount >= 40 ? 1.8f : 1.3f, gameObject, 1);
            if (!lethal)
            {
                Sfx.Play(Sfx.Id.Ouch, 0.25f, 0.15f);   // golpe sordo; el quejido es la voz de la rata
                RatVoice.Say(this, amount >= 25 ? RatVoice.Kind.Hurt : RatVoice.Kind.Ouch);
                if (laughs && Random.value < 0.35f && Time.time >= nextHurtQuip)   // 0.99.6: a balazos no se amontonan
                {
                    nextHurtQuip = Time.time + 1.1f;
                    WorldDamagePopup.SpawnImpact(BodyCenter + Vector2.up * 0.9f, RatLines.Mix(HurtQuips, RatLines.MemeHurt), new Color(1f, 0.75f, 0.6f));
                }
            }

            // RISA: la rata que tiene el turno se ríe de su víctima (siempre si
            // la mata, a veces si solo la hiere). Humor negro de trinchera.
            var attacker = CurrentTurnRat();
            if (laughs && attacker != null && attacker.gameObject != gameObject && (lethal || (Random.value < 0.45f && Time.time >= nextLaugh)))
            {
                nextLaugh = Time.time + 1.3f;
                var ah = attacker.GetComponent<NetworkHealth>();
                Vector2 at = (ah != null ? ah.BodyCenter : (Vector2)attacker.transform.position) + Vector2.up * 0.95f;
                WorldDamagePopup.SpawnImpact(at, RatLines.Mix(Laughs, RatLines.MemeLaughs), new Color(1f, 0.9f, 0.35f));
                RatVoice.Say(attacker, RatVoice.Kind.Laugh, lethal ? 1f : 0.8f);   // 0.33: se ríe con SU voz
            }
        }

        private float nextHurtQuip;
        private static float nextLaugh;

        private static readonly string[] HurtQuips =
        {
            "¡Mi cola!", "¡Eso escuece!", "¡Mis bigotes!", "¡Que me desangro!", "¡Auch, cabrón!",
            "¡Ratas!", "¡Mamáaa!", "¡Me has dejado tuerta!", "¡Eso no se hace!", "¡Uy, la víscera!",
            // 0.41
            "¡Mis riñones!", "¡Que era nuevo este pellejo!", "¡Me cago en tu estampa!", "¡Eso ha dolido hasta en el alma!",
            "¡Ay, que me desmonto!", "¡Hijo de la gran rata!", "¡Mi cola no, por favor!", "¡Que me pongo de mal humor!",
        };
        private static readonly string[] Laughs =
        {
            "¡JA, JA, JA!", "¡JIJIJIJI!", "¡Chúpate esa!", "¡Toma ya!", "¡Al hoyo!", "¡Ñiec, ñiec!", "¡JE, JE!",
            "¡Qué gustazo!", "¡Toma, guarra!", "¡Revienta, cabrona!",
            // 0.41
            "¡Ahí te quedas!", "¡Por listilla!", "¡Ese ha dolido, eh!", "¡A tomar por saco!", "¡Para que aprendas!", "¡Jo, jo, jo, carnicería!",
        };
        private static readonly string[] DeathQuips =
        {
            "¡Al queso eterno!", "Fiambre de trinchera", "Otra para el foso", "Ratatouille", "Se acabó la guerra para esta",
            "Tanto queso para esto...", "Directa al hoyo", "Requiescat in pizza", "Carne de cañón", "¡Adiós, mundo cruel!",
            // 0.41
            "Esparcida en cómodos trocitos", "Ahora es decoración", "Que la tierra le sea ligera… y explosiva", "Ratita a la plancha",
            "Ya no huele a queso, huele a pólvora", "Murió como vivió: haciendo el idiota",
        };

        private static string Pick(string[] arr) => arr[Random.Range(0, arr.Length)];

        /// <summary>Rata (no diana) del jugador que tiene el turno ahora mismo.</summary>
        private static NetworkPlayerMovement CurrentTurnRat()
        {
            var tm = NetworkTurnManager.Instance;
            if (tm == null) return null;
            var m = tm.CurrentRat;
            if (m != null) return m;
            // Durante la transición (el disparo ya acabó el turno) buscamos la
            // última rata que lo tuvo: la que disparó.
            return tm.LastTurnRat;
        }

        // Último tipo de daño recibido (en cada cliente): para saber si la
        // muerte fue en el agua (salpicadura, sin lápida) o en tierra (lápida).
        private DamageType lastDamageType = DamageType.Generic;
        /// <summary>1.0: de qué ha sido el último daño.</summary>
        public DamageType LastType => lastDamageType;
        /// <summary>1.0: ¿lo último que le ha dado ha sido una explosión? (los oídos que pitan)</summary>
        public bool LastHitWasBlast => lastDamageType == DamageType.Explosion;

        // ==============================================================
        // MUERTE
        // ==============================================================
        private void OnDeathStateChanged(bool oldValue, bool newValue)
        {
            if (!newValue) return;
            // 0.35: hoja de servicios (bajas, muertes, logros) de este PC.
            Career.OnRatDied(GetComponent<NetworkPlayerMovement>(), CurrentTurnRat(), lastDamageType);
            OnDiedClient?.Invoke(this, CurrentTurnRat(), lastDamageType);   // 0.97: narrador, kill feed, rachas
            // 1.0: el golpe de cómic (antes de apagar la rata, que hay que dibujarla)
            {
                deadCenter = BodyCenter; deadFeet = FeetY;
                DeathReplay.NoteDeath(this, CurrentTurnRat(), lastDamageType, pendingComic);
            }
            Sfx.Play(Sfx.Id.Squeak, 0.35f);
            RatVoice.Say(this, RatVoice.Kind.Death);   // 0.33: su último grito
            // 0.99.13: con cómic, la muerte se VE después (antes pasaba debajo). El TNT va por su mecha.
            var tmD = NetworkTurnManager.Instance;
            Vector2 b0 = deadCenter;
            if (lastDamageType != DamageType.Water && pendingDeathStyle == DeathNormal && tmD != null && tmD.DeathBlastNet.Value)
            {
                if (pendingComic == ComicHit.Final) FinalCut.ExpectBlast();
                DeathBomb.Play(this, b0, pendingFuse);
            }
            else if (!DeathReplay.Hold(() => { if (this != null) ShowDeath(b0); })) ShowDeath(b0);
            ApplyDeathVisual();
        }

        private float pendingFuse = DeathBomb.Fuse;
        private Vector2 deadCenter;   // apagada, el collider ya no dice dónde estaba
        private float deadFeet;

        /// <summary>Lo que se ve al morir (sin TNT): muerte especial o reventón.</summary>
        private void ShowDeath(Vector2 b0)
        {
            // Muerte en tierra: REVIENTA (gore) + lápida + frase de humor negro.
            // En el agua no: ya hay salpicadura.
            if (pendingDeathStyle != DeathNormal && GoreDeath050(b0))
            {
                // 0.50: muerte especial (ver NetworkHealth.Gore050.cs)
            }
            else if (lastDamageType != DamageType.Water) BurstGore(b0);
        }

        /// <summary>
        ///  La rata REVIENTA: vísceras, sangre a las vecinas, lápida, cámara
        ///  lenta y frase. Desde 0.41 lo llama <see cref="DeathBomb"/> al
        ///  explotar el TNT (o directamente si la regla está apagada).
        ///  <paramref name="b"/> = centro del cuerpo al morir (la rata ya está apagada).
        /// </summary>
        public void BurstGore(Vector2 b)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Gore: reventar rata");   // 0.83: prueba de rendimiento
            {
                var look = GetComponent<RatAppearance>();
                Fx.Gibs(b, look != null ? look.Team : (Color32?)null);
                // 0.42: ¡A PEDAZOS! cabeza, patas, brazo, cola y medio torso de esta rata, que se quedan tirados
                if (look != null) look.Dismember(b + Vector2.down * 0.35f);
                DropCorpseLimbs(b, 0f);   // 1.0
                // Las vecinas acaban PRINGADAS de la que ha reventado.
                RatAppearance.SplatterAround(b, 3f, gameObject, 2);
                if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.25f, 0.35f);
                Sfx.GoreDeath();   // 0.39: reventón + squelch + lluvia de gotas (¡qué gustazo!)
                var mvD = GetComponent<NetworkPlayerMovement>();
                Fx.Gravestone(b, mvD != null ? mvD.FullName : null, (int)(NetworkObjectId % 3), Epitaph());
                SlowMotion.Trigger(b);   // la cámara se acerca
                if (PlayerPrefs.GetInt("opt_laughs", 1) == 1)
                    WorldDamagePopup.SpawnImpact(b + Vector2.up * 1.3f, RatLines.Mix(DeathQuips, RatLines.MemeDeath), new Color(0.95f, 0.25f, 0.2f));
            }
        }

        private void ApplyDeathVisual()
        {
            Debug.Log($"[NetworkHealth] {gameObject.name} ha muerto.");
            if (disableOnDeath)
            {
                gameObject.SetActive(false);
            }
            else
            {
                // Modo "solo oculta visuales" — útil si más adelante queremos
                // animación de muerte antes de desaparecer.
                foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
                    sr.enabled = false;
                foreach (var col in GetComponentsInChildren<Collider2D>(true))
                    col.enabled = false;
            }
        }
    }
}
