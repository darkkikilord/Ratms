using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  Movimiento + disparo de la rata en MULTIJUGADOR.
    ///
    ///  Lo que hace:
    ///   • Movimiento horizontal y salto (solo el dueño).
    ///   • Flip y velocidad sincronizados por red (todos los clientes ven al
    ///     dueño girarse y correr igual).
    ///   • Apuntado ↑↓ con ángulo sincronizado por red.
    ///   • Carga de disparo con ESPACIO y disparo del NetworkBazooka.
    ///   • Tras disparar, pide al NetworkTurnManager que acabe el turno.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public partial class NetworkPlayerMovement : NetworkBehaviour
    {
        [Header("Movimiento")]
        [Tooltip("Velocidad tope al andar (unidades/s).")]
        [SerializeField] private float maxSpeed = 2f;

        [Tooltip("Cuánto tarda en acelerar desde 0 hasta maxSpeed al pulsar A/D (unidades/s²). " +
                 "Valores bajos = arranque más suave/gradual (menos brusco). 18 = arranque smooth estilo Worms.")]
        [SerializeField] private float moveAcceleration = 18f;

        [Tooltip("Cuánto tarda en frenar al soltar las teclas (unidades/s²). " +
                 "Ligeramente mayor que la aceleración para que la rata se detenga rápido pero no clavada.")]
        [SerializeField] private float moveDeceleration = 22f;

        // Campos viejos mantenidos por compatibilidad; ya no se usan en la
        // lógica nueva, pero evitan que el Inspector marque valores perdidos
        // si alguien los tenía editados. Suprimimos el warning CS0414 (asignado
        // pero nunca leído) — es intencional.
#pragma warning disable CS0414
        [HideInInspector, SerializeField] private float moveForce = 20f;
        [HideInInspector, SerializeField] private float linearDrag = 4f;
#pragma warning restore CS0414

        [Header("Salto")]
        [Tooltip("Velocidad inicial vertical del salto (unidades/seg). Tunear según tamaño del personaje:\n" +
                 "  · Rata pequeña: 3.5-5 (lo que tenemos ahora)\n" +
                 "  · Personaje humano normal: 8-10\n" +
                 "  · Salto Mario-style alto: 12-15\n" +
                 "Recomendado bajarlo si los saltos parecen poco realistas para el tamaño del personaje.")]
        [SerializeField] private float jumpForce = 2f;

        [Header("Asistencia de cuestas")]
        [Tooltip("Radio de redondeo de las esquinas del BoxCollider2D de la rata. Se aplica EN RUNTIME — no toca el prefab. Las esquinas redondeadas evitan que la rata se enganche en cada bumpcito del polígono procedural y la deja subir cuestas espinadas con suavidad. Valores típicos: 0.04-0.10. Si lo subes mucho, la rata 'flota' un pelín sobre el suelo. Si lo bajas a 0, recuperas el comportamiento original (con enganches).")]
        [SerializeField] private float colliderEdgeRadius = 0.06f;

        [Tooltip("Cuánto BAJAMOS el collider (y el groundCheck) para que su fondo coincida con las PATAS del dibujo (u). " +
                 "Medido con la prueba automática: el dibujo de la rata quedaba ~0.19 u por debajo del collider, así que las " +
                 "patas se metían en la hierba y la rata parecía hundida. Se aplica en runtime; el prefab no se toca. 0 = sin ajuste.")]
        [SerializeField] private float colliderDropToFeet = 0.19f;
        private bool feetAligned;

        [Tooltip("Altura EXTRA (u) que se añade al collider hacia ARRIBA (los pies no se mueven). El dibujo de la rata mide " +
                 "~0.8 u y el collider solo 0.25 u: sin esto, un misil podía atravesar la cabeza sin darle. 0 = sin cambio.")]
        [SerializeField] private float colliderExtraHeight = 0.22f;
        [SerializeField] private Transform groundCheck;
        [SerializeField] private float groundRadius = 0.15f;
        [SerializeField] private LayerMask groundMask;

        [Header("Turnos")]
        [Tooltip("Si está ON, la rata solo responde a input durante SU turno. Desactívalo para modo libre.")]
        [SerializeField] private bool respectTurns = true;

        [Header("Visual")]
        [Tooltip("Si ON, la rata se dibuja con RatAppearance (pixel-art generado por código, contorno, casco del color del equipo, " +
                 "animaciones propias) en vez del sprite .ase antiguo. Desmárcalo para volver a la rata antigua.")]
        [SerializeField] private bool useProceduralRat = true;

        [Tooltip("Sprite de la rata (para hacer flip). Si no se asigna se buscará automáticamente.")]
        [SerializeField] private SpriteRenderer bodySprite;

        [Tooltip("Animator de la rata. Si no se asigna se buscará automáticamente.")]
        [SerializeField] private Animator animator;

        [Tooltip("Nombre del parámetro float del Animator que decide idle/agachada/corriendo.")]
        [SerializeField] private string speedParam = "Speed";

        [Header("Vida / Armas")]
        [Tooltip("Referencia al NetworkHealth de esta rata (se auto-resuelve).")]
        [SerializeField] private NetworkHealth health;

        [Tooltip("Referencia al NetworkBazooka en la propia rata (se auto-resuelve si está vacío).")]
        [SerializeField] private NetworkBazooka bazooka;

        [Tooltip("Referencia al NetworkGrenadeThrower en la propia rata (se auto-resuelve si está vacío).")]
        [SerializeField] private NetworkGrenadeThrower grenadeThrower;

        [Tooltip("Bate (cuerpo a cuerpo) de la propia rata (se auto-resuelve).")]
        [SerializeField] private NetworkBat bat;

        // Armas/herramientas añadidas por RatmsPrefabSetup (se auto-resuelven).
        private NetworkShotgun shotgun;
        private NetworkTeleport teleport;
        private NetworkNinjaRope rope;
        private NetworkArsenal arsenal;
        private NetworkTrenchArsenal trench;   // 0.21: arsenal de trinchera
        private int shotsThisTurn;

        [Tooltip("Menú de armas de la propia rata (se auto-resuelve). Sirve para saber qué arma está equipada y disparar la correcta.")]
        [SerializeField] private WeaponsMenuUI weaponsMenu;

        [Tooltip("Mano de la rata que sujeta el arma. Rota con el ángulo de apuntado.")]
        [SerializeField] private Transform weaponHolder;

        [Tooltip("Velocidad de apuntado (grados por segundo).")]
        [SerializeField] private float aimSpeed = 200f;

        [Tooltip("Segundos MÁXIMOS que esperamos entre el disparo y pasar el turno. Es un fallback: si el misil/granada explota antes, el propio proyectil llama a ShortenEndTurnClientRpc() y acorta este timer a ~1s para que el receptor no pueda huir mientras el proyectil vuela hacia él.")]
        [SerializeField] private float endTurnDelay = 3.5f;

        [Header("Feel del salto")]
        [Tooltip("Multiplicador de gravedad cuando la rata está CAYENDO (velocidad Y negativa). " +
                 "1 = sin cambio. 1.5-2 = cae más rápido que sube → salto se siente con más peso y menos 'flotante'. " +
                 "Técnica clásica de platformer para un salto smooth y satisfactorio.")]
        [SerializeField] private float fallGravityMultiplier = 1.8f;

        [Tooltip("Multiplicador de gravedad cuando la rata está SUBIENDO y sueltas la flecha Up antes de " +
                 "llegar arriba (short jump). Permite saltos cortos o largos según cuánto mantengas la tecla. " +
                 "1 = sin efecto. 2 = corta el salto rápido cuando sueltas.")]
        [SerializeField] private float lowJumpMultiplier = 1.6f;

        [Header("Daño por caída")]
        [Tooltip("Altura mínima (unidades) para empezar a recibir daño al aterrizar. " +
                 "Un salto normal es ~3 unidades, así que 5 es un margen seguro para no dañar por saltar.")]
        [SerializeField] private float fallDamageThreshold = 5f;



        [Tooltip("Si está en KNOCKBACK activo (explosión te tira volando), el peakY solo se cuenta " +
                 "desde el peak REAL alcanzado — así explosión + gran caída = mucho daño.")]
#pragma warning disable CS0414   // reservado: hoy el comportamiento ya es siempre este
        [SerializeField] private bool trackFallDuringKnockback = true;
#pragma warning restore CS0414

        // --- Privadas ---
        private Rigidbody2D rb;
        private float inputX;
        private int speedHash;
        private SpriteRenderer[] allSprites;
        private Vector3 weaponHolderDefaultPos;
        private bool weaponHolderPosCached;
        private float endTurnTimer = -1f;

        // Tracking de caída para daño
        private float peakYSinceLastGround = float.MinValue;
        private bool wasGroundedLastFrame = true;

        // Cooldown para evitar saltos dobles: tras saltar, no se puede volver
        // a saltar hasta que pasa un poquito Y se vuelva a tocar suelo de verdad.
        [Header("Salto — afinado")]
        [Tooltip("Segundos mínimos entre dos saltos consecutivos, por si el groundCheck detecta suelo durante un frame del salto inicial.")]
        [SerializeField] private float jumpCooldown = 0.25f;

        [Tooltip("Colliders con estos tags NO cuentan como 'suelo' aunque estén en la groundMask. Úsalo si la rata tiene algún collider hijo que se superpone al groundCheck.")]
        [SerializeField] private string[] groundCheckIgnoreTags = new string[0];

        [Tooltip("Coyote time: segundos de gracia DESPUÉS de dejar el suelo durante los que aún se puede saltar. Soluciona el bug clásico de pulsar W justo cuando empiezas a caer del borde de un saliente y no salta.")]
        [SerializeField] private float coyoteTime = 0.10f;

        [Tooltip("Jump buffer: si pulsas W/Up hasta este número de segundos ANTES de tocar el suelo, el salto se ejecuta automáticamente al aterrizar. Da una sensación de salto muy responsiva.")]
        [SerializeField] private float jumpBufferTime = 0.10f;

        [Tooltip("Si la velocidad vertical de la rata supera este valor (positivo = subiendo), no se considera 'en el suelo'. Antes era 0.5 — demasiado bajo, los rebotes diminutos del collider procedural anulaban el groundcheck. 2 perdona los micro-rebotes pero detecta de verdad un salto en marcha.")]
        [SerializeField] private float groundCheckMaxRiseVy = 2f;

        [Tooltip("Si está ON, escupe en consola un Debug.Log cada vez que IsGrounded() detecta o pierde suelo, y otro al pulsar saltar con todas las condiciones. Solo para depurar el salto: llena la consola y cuesta rendimiento.")]
        [SerializeField] private bool debugGroundCheck = false;

        [Tooltip("Distancia (unidades de mundo) hacia abajo del raycast de respaldo del groundcheck. " +
                 "Es independiente del groundMask: detecta CUALQUIER collider que no sea de la rata. " +
                 "Sirve de fallback cuando el groundCheck Transform no está bien colocado o el groundMask está mal configurado.")]
        [SerializeField] private float groundRaycastDistance = 0.40f;

        [Header("Quieta en cuestas")]
        [Tooltip("Si ON, cuando la rata está quieta y apoyada en el suelo (sin pulsar nada) se 'aparca': " +
                 "se anula su gravedad para que NO resbale cuesta abajo. Se desactiva sola en cuanto anda, " +
                 "salta, pierde el suelo o recibe un empujón.")]
        [SerializeField] private bool holdOnSlopes = true;

        [Tooltip("Velocidad por debajo de la cual se considera que la rata está 'quieta' y se puede aparcar (u/s).")]
        [SerializeField] private float parkMaxSpeed = 0.5f;

        [Tooltip("Inclinación mínima de la normal del contacto para contar como 'suelo' (0 = pared vertical, 1 = suelo plano).")]
        [SerializeField] private float footNormalMinY = 0.45f;

        [Header("Subir escalones")]
        [Tooltip("Si ON, al andar contra un bordillo bajo (más bajo que stepHeight) la rata lo sube sola con un saltito, " +
                 "en vez de quedarse empujando contra él. Ayuda mucho a salir de cráteres y a moverse por terreno roto.")]
        [SerializeField] private bool stepAssist = true;

        [Tooltip("Altura máxima (u) de escalón que se sube sola. La rata mide ~0.25 u.")]
        [SerializeField] private float stepHeight = 0.2f;

        [Tooltip("Cuestas más empinadas que esto ya no se suben andando (normal.y mínima del suelo: 0.6 ≈ 53°).")]
        [SerializeField] private float maxWalkSlopeNormalY = 0.6f;

        [Tooltip("Velocidad vertical del saltito de escalón (u/s). Ojo: al no pulsar saltar se aplica la gravedad de 'salto corto' " +
                 "(lowJumpMultiplier), así que 2.7 sube ~0.23 u.")]
        [SerializeField] private float stepUpVelocity = 2.7f;

        [Header("Salir de agujeros (0.18)")]
        [Tooltip("Altura máxima (u) de una pared que se puede ESCALAR saltando contra ella. El salto normal sube ~0.75 u y la rata mide ~0.5 u.")]
        [SerializeField] private float maxLedgeClimb = 1.6f;
        [Tooltip("Segundo toque de salto (en estos segundos) = VOLTERETA hacia atrás, más alta.")]
        [SerializeField] private float backflipWindow = 0.35f;
        [Tooltip("Cuánto más alto que un salto normal sube la voltereta (multiplica la velocidad).")]
        [SerializeField] private float backflipBoost = 1.28f;
        [SerializeField] private float backflipBackSpeed = 2.4f;

        private float lastJumpTime = -10f, climbAssistUntil = -10f;
        private bool backflipUsed;

        /// <summary>
        ///  Si delante hay PARED (a la altura del pecho) y su borde está a menos
        ///  de <see cref="maxLedgeClimb"/>, devuelve la velocidad vertical para
        ///  llegar justo por encima del borde. 0 = no hay pared que escalar.
        /// </summary>
        private float LedgeClimbVelocity(float dir)
        {
            var col = GetComponent<Collider2D>();
            if (col == null || rb == null) return 0f;
            Bounds b = col.bounds;
            float frontX = dir > 0f ? b.max.x : b.min.x;
            // ¿Pared delante? (a media altura; los escalones ya los sube stepAssist)
            if (!WallAhead(new Vector2(frontX - dir * 0.01f, b.min.y + 0.3f), dir, 0.35f)) return 0f;

            // Buscamos el borde: el primer hueco de aire (con sitio para la rata) subiendo.
            float probeX = frontX + dir * 0.18f;
            float feet = b.min.y;
            for (float h = 0.3f; h <= maxLedgeClimb; h += 1f / 32f)
            {
                Vector2 p = new Vector2(probeX, feet + h);
                if (Ratms.World.DestructibleTerrain.IsSolidAtWorld(p)) continue;
                // Sitio para la rata encima del borde y sin techo justo encima de ella.
                if (Ratms.World.DestructibleTerrain.IsSolidAtWorld(p + Vector2.up * 0.35f)) continue;
                if (Ratms.World.DestructibleTerrain.IsSolidAtWorld(new Vector2(b.center.x, feet + h + b.size.y))) return 0f;
                float g = Mathf.Abs(Physics2D.gravity.y) * (defaultGravityScale > 0f ? defaultGravityScale : Mathf.Max(0.1f, rb.gravityScale));
                return Mathf.Sqrt(2f * g * (h + 0.6f));
            }
            return 0f;   // demasiado alta: ni con esas
        }

        private float nextStepTime;
        private readonly RaycastHit2D[] stepHits = new RaycastHit2D[6];

        private bool parked;
        private float defaultGravityScale = -1f;
        private readonly ContactPoint2D[] footContacts = new ContactPoint2D[8];

        private float nextJumpAllowedTime = -1f;
        // Buffer reutilizable para el OverlapCircleNonAlloc (evita allocs por frame).
        private readonly Collider2D[] groundHits = new Collider2D[8];
        private readonly RaycastHit2D[] groundRayHits = new RaycastHit2D[8];

        // Estado interno del coyote/buffer.
        private float lastGroundedTime = -10f; // último instante en el que SÍ había suelo
        private float jumpRequestedTime = -10f; // último instante en el que se pulsó saltar
        private bool wasGrounded; // estado anterior, solo para el log de debug

        // Ventana de "vuelo libre" tras un empujón de explosión: durante este
        // tiempo ignoramos linearDamping y maxSpeed para que la rata vuele
        // bonito en vez de frenarse en medio segundo.
        private float knockbackFlightUntil = -1f;
        private bool InKnockbackFlight => Time.time < knockbackFlightUntil;

        /// <summary>
        ///  Variable sincronizada por red: true = mira a la derecha, false = izquierda.
        ///  Así los demás clientes ven al dueño girarse correctamente.
        ///  Escritura permitida solo por el dueño.
        /// </summary>
        private readonly NetworkVariable<bool> facingRight = new(
            value: true,
            readPerm: NetworkVariableReadPermission.Everyone,
            writePerm: NetworkVariableWritePermission.Owner);

        /// <summary>
        ///  Velocidad horizontal sincronizada por red para alimentar la animación.
        ///  El dueño la escribe; todos los clientes la leen y la pasan al Animator.
        ///  Necesario porque en los clientes no-dueños el Rigidbody2D no simula física,
        ///  así que su linearVelocity local sería 0 y la animación no arrancaría.
        /// </summary>
        private readonly NetworkVariable<float> syncedSpeed = new(
            value: 0f,
            readPerm: NetworkVariableReadPermission.Everyone,
            writePerm: NetworkVariableWritePermission.Owner);

        /// <summary>
        ///  Ángulo de apuntado en grados, RELATIVO al lado al que mira la rata:
        ///      0°  = recto hacia adelante (en la dirección que mira la rata)
        ///     +90° = recto arriba
        ///     -90° = recto abajo
        ///  Lo escribe el dueño, lo leen todos los clientes para aplicar la
        ///  rotación del weaponHolder. Así todos ven tu bazooka apuntando al mismo sitio.
        ///
        ///  El ángulo se guarda SIEMPRE en el sistema local del weaponHolder —
        ///  el flip del lado lo hace ApplyFlipVisual invirtiendo la escala local
        ///  del weaponHolder. Con ese truco, "0° adelante" apunta a la derecha
        ///  cuando facingRight=true y a la izquierda cuando facingRight=false,
        ///  sin tocar la variable.
        /// </summary>
        private readonly NetworkVariable<float> aimAngle = new(
            value: 0f,
            readPerm: NetworkVariableReadPermission.Everyone,
            writePerm: NetworkVariableWritePermission.Owner);

        // ==================================================================
        // ENGANCHES PARA LA PRUEBA AUTOMÁTICA (Ratms.Testing.AutoPlayTest)
        // ==================================================================
        // En partidas normales nadie los toca: valen null/false y todo el
        // input viene del teclado como siempre.

        /// <summary>Si tiene valor, sustituye al eje A/D (-1..1). Solo lo usa AutoPlayTest.</summary>
        public float? TestInputX { get; set; }

        /// <summary>Simula mantener pulsada la flecha arriba (salto largo). Solo AutoPlayTest.</summary>
        public bool TestJumpHeld { get; set; }

        /// <summary>Simula W/S colgando de la cuerda (+1 subir, -1 bajar). Solo AutoPlayTest.</summary>
        public float? TestRopeClimb { get; set; }

        private bool testJumpPressed;

        /// <summary>Simula pulsar la flecha arriba este frame. Solo AutoPlayTest.</summary>
        public void TestPressJump() => testJumpPressed = true;

        private bool ConsumeTestJump()
        {
            if (!testJumpPressed) return false;
            testJumpPressed = false;
            return true;
        }

        private bool testFireDown, testFireUp;

        /// <summary>Simula pulsar ESPACIO este frame. Solo AutoPlayTest.</summary>
        public void TestPressFire() => testFireDown = true;

        /// <summary>Simula soltar ESPACIO este frame. Solo AutoPlayTest.</summary>
        public void TestReleaseFire() => testFireUp = true;

        /// <summary>
        ///  Olvida la altura máxima registrada para el daño por caída. Úsalo
        ///  tras TELETRANSPORTAR la rata (si no, un teletransporte hacia abajo
        ///  cuenta como una caída enorme). Solo AutoPlayTest.
        /// </summary>
        public void TestResetFallTracking()
        {
            // rb.position: si acaban de mover el Rigidbody, el transform aún no se ha enterado.
            peakYSinceLastGround = rb != null ? rb.position.y : transform.position.y;
            wasGroundedLastFrame = false;
        }

        /// <summary>Fija el ángulo de apuntado (-90 abajo … +90 arriba). Solo AutoPlayTest.</summary>
        public void FaceTowards(float x) { if (IsOwner && Mathf.Abs(x - transform.position.x) > 0.05f) facingRight.Value = x > transform.position.x; }
        public void TestFace(bool right) { if (IsOwner) facingRight.Value = right; }
        public void TestSetAim(float degrees)
        {
            if (IsOwner) aimAngle.Value = Mathf.Clamp(degrees, -90f, 90f);
        }

        // ==================================================================
        // Lectura pública (armas, HUD, pruebas)
        // ==================================================================
        /// <summary>true = la rata mira a la derecha.</summary>
        public bool FacingRight => facingRight.Value;

        // ---------------- 0.21: QUESO APESTOSO ----------------
        private Vector2 lureTarget;
        private float lureUntil = -1f;

        /// <summary>¿Está corriendo hacia un queso apestoso? (solo tiene sentido en el dueño)</summary>
        public bool Lured => IsOwner && Time.time < lureUntil;

        /// <summary>El servidor avisa: durante unos segundos esta rata corre hacia el queso.</summary>
        [ClientRpc]
        public void LureClientRpc(Vector2 at, float seconds)
        {
            if (!IsOwner) return;
            lureTarget = at;
            lureUntil = Time.time + seconds;
            Unpark();
            if (rb != null) rb.WakeUp();
        }

        private float LureInput()
        {
            float x = health != null ? health.BodyCenter.x : transform.position.x;
            float dx = lureTarget.x - x;
            return Mathf.Abs(dx) < 0.35f ? 0f : Mathf.Sign(dx);
        }

        /// <summary>Ángulo de apuntado (−90 abajo … 90 arriba), visto desde la dirección en que mira.</summary>
        public float AimDegrees => aimAngle.Value;

        /// <summary>Dirección del arma en el mundo (apuntado + lado al que mira).</summary>
        public Vector2 WeaponForward => GetWeaponForward();

        /// <summary>
        ///  Punto de la MANO en el mundo (donde la rata sujeta las armas: el
        ///  weaponHolder). Léelo en un LateUpdate que corra DESPUÉS del de este
        ///  script (ver [DefaultExecutionOrder] de las armas), porque aquí se
        ///  corrige lo que el Animator pisa cada frame.
        /// </summary>
        public Vector3 HandPosition => weaponHolder != null ? weaponHolder.position : transform.position;

        /// <summary>true si ya has usado un arma en este turno (solo se puede una vez por turno).</summary>
        public bool FiredThisTurn => firedThisTurn;

        // Un arma por turno: tras disparar puedes moverte (huir), pero no
        // volver a disparar. Antes, durante los segundos entre el disparo y
        // el fin de turno, se podía disparar OTRA vez.
        private bool firedThisTurn;
        private bool couldControlLastFrame;

        /// <summary>
        ///  Si se pone a true justo antes de spawnear una rata en el servidor,
        ///  esa rata nace como "DIANA" de pruebas: no lee input, no mueve la
        ///  cámara y su muerte NO cuenta para los turnos ni la victoria.
        ///  Solo lo usa AutoPlayTest.
        /// </summary>
        public static bool SpawnNextAsTestDummy;

        /// <summary>true = rata diana de la prueba automática (ver <see cref="SpawnNextAsTestDummy"/>).</summary>
        public bool IsTestDummy { get; private set; }

        // ==================================================================
        // EQUIPO Y NOMBRE (los pone el servidor al crear la rata)
        // ==================================================================
        /// <summary>Equipo de la rata (0-3). -1 = sin equipo (dianas).</summary>
        public readonly NetworkVariable<int> TeamIndex = new(-1);

        /// <summary>Nombre de la rata ("Sarnoso", "Cabo Queso"...).</summary>
        public readonly NetworkVariable<FixedString32Bytes> RatName = new(default);

        /// <summary>Aspecto de la rata (ver <see cref="RatLook"/>): anatomía, pelaje, casco... 0 = al azar.</summary>
        public readonly NetworkVariable<ulong> LookCode = new(0);
        /// <summary>0.99: estilo (objetos de personalización), en tres trozos (ver <see cref="RatStyle.Pack"/>).</summary>
        public readonly NetworkVariable<ulong> StyleA = new(0), StyleB = new(0), StyleC = new(0), StyleD = new(0), StyleE = new(0);
        /// <summary>0.99: estilo para la próxima rata que nazca (lo pone el que reparte las ratas).</summary>
        public static (ulong a, ulong b, ulong c, ulong d, ulong e) SpawnNextStyle;
        public static RatBuild NextBuild => RatBuild.Unpack(SpawnNextStyle.d, SpawnNextStyle.e);
        public RatStyle Style => RatStyle.Unpack(StyleA.Value, StyleB.Value, StyleC.Value, StyleD.Value, StyleE.Value);

        /// <summary>0.24: ventajas del cuerpo de esta rata (vida, velocidad, salto, golpe, caída, empujón).</summary>
        public RatLook.BodyStats Body
        {
            get
            {
                if (bodyCode != LookCode.Value || !bodyKnown || bodySize != SizeMul.Value || buildD != StyleD.Value || buildE != StyleE.Value)
                {
                    bodyCode = LookCode.Value;
                    bodyKnown = true;
                    bodySize = SizeMul.Value;
                    buildD = StyleD.Value; buildE = StyleE.Value;
                    // Las dianas de las pruebas, siempre de tamaño y fuerza normales (resultados comparables)
                    bodyStats = bodyCode != 0 && !IsTestDummy ? RatBuild.StatsOf(RatLook.Unpack(bodyCode), RatBuild.Unpack(buildD, buildE)) : RatLook.StatsOf((RatLook.BodyType)255);
                    bodyStats = ScaleBody(bodyStats, bodySize);   // 0.50: rayo encogedor / agrandador
                }
                return bodyStats;
            }
        }
        private RatLook.BodyStats bodyStats;
        private float bodySize = 1f;
        private ulong bodyCode, buildD, buildE;
        private bool bodyKnown;

        /// <summary>Equipo, nombre y aspecto para la PRÓXIMA rata que se spawnee (servidor). Ver GameSceneSpawnManager.</summary>
        public static int SpawnNextTeam = -1;
        public static string SpawnNextName;
        public static ulong SpawnNextLook;

        /// <summary>¿Es esta la rata que tiene el turno ahora?</summary>
        public bool IsActiveTurnRat =>
            NetworkTurnManager.Instance != null && NetworkTurnManager.Instance.IsActiveRat(NetworkObjectId);

        // ==================================================================
        // CICLO DE VIDA
        // ==================================================================
        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            ResolveVisualReferences();
            speedHash = Animator.StringToHash(speedParam);

            // Auto-resolución de referencias en la propia rata
            if (bazooka == null) bazooka = GetComponentInChildren<NetworkBazooka>();
            if (grenadeThrower == null) grenadeThrower = GetComponentInChildren<NetworkGrenadeThrower>();
            if (bat == null) bat = GetComponentInChildren<NetworkBat>();
            shotgun = GetComponent<NetworkShotgun>();
            teleport = GetComponent<NetworkTeleport>();
            rope = GetComponent<NetworkNinjaRope>();
            arsenal = GetComponent<NetworkArsenal>();
            trench = GetComponent<NetworkTrenchArsenal>();
            if (weaponsMenu == null) weaponsMenu = GetComponentInChildren<WeaponsMenuUI>();
            if (health == null) health = GetComponent<NetworkHealth>();

            // Guardamos la pos local por defecto del weaponHolder para poder
            // reflejarla cuando la rata mire al otro lado.
            if (weaponHolder != null)
            {
                weaponHolderDefaultPos = weaponHolder.localPosition;
                weaponHolderPosCached = true;
            }
        }

        /// <summary>
        ///  Resuelve bodySprite y animator. Lo forzamos también en OnNetworkSpawn
        ///  porque a veces las referencias arrastradas en el prefab apuntan al
        ///  asset del source prefab y no a la instancia — y en runtime se quedan
        ///  sin aplicar. Buscarlos por código es más fiable.
        /// </summary>
        private void ResolveVisualReferences()
        {
            // SpriteRenderer "de verdad" de la rata:
            // primero el propio objeto, luego en hijos EXCLUYENDO el WeaponHolder.
            //
            // OJO: si el prefab tiene bodySprite arrastrado desde el source-prefab
            // externo, esa referencia puede apuntar a un SpriteRenderer que NO
            // pertenece a esta instancia (no es hijo de este transform). Entonces
            // no se renderiza nada cuando lo flipeamos. Lo detectamos y descartamos.
            if (bodySprite != null &&
                bodySprite.transform != transform &&
                !bodySprite.transform.IsChildOf(transform))
            {
                bodySprite = null;
            }

            if (bodySprite == null) bodySprite = GetComponent<SpriteRenderer>();
            if (bodySprite == null)
            {
                foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
                {
                    // Ignoramos sprites que cuelguen del WeaponHolder (armas equipadas)
                    if (weaponHolder != null && sr.transform.IsChildOf(weaponHolder))
                        continue;
                    if (sr.transform.IsChildOf(transform))
                    {
                        bodySprite = sr;
                        break;
                    }
                }
            }

            if (animator == null) animator = GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>();

            // Cacheamos TODOS los sprites que NO cuelguen del weaponHolder.
            // Así el flip del cuerpo no toca a las armas (bazooka, granada, etc.),
            // y el flip del arma se gestiona por separado en ApplyAimRotation.
            var found = GetComponentsInChildren<SpriteRenderer>(true);
            var list = new System.Collections.Generic.List<SpriteRenderer>();
            foreach (var sr in found)
            {
                if (weaponHolder != null && sr.transform.IsChildOf(weaponHolder))
                    continue; // ignoramos sprites que cuelguen del weaponHolder
                list.Add(sr);
            }
            allSprites = list.ToArray();

            if (bodySprite == null)
                Debug.LogWarning($"[NetworkPlayerMovement] {name}: bodySprite no encontrado, el flip no se verá.");
        }

        /// <summary>
        ///  0.95 — Todas las ratas en partida (se apuntan al aparecer y se borran al
        ///  desaparecer). Recorrerla no crea basura, a diferencia de
        ///  FindObjectsByType, que fabrica un array nuevo en cada llamada.
        /// </summary>
        public static readonly System.Collections.Generic.List<NetworkPlayerMovement> All = new();
        /// <summary>0.95: su vida (guardada la primera vez que se pide).</summary>
        public NetworkHealth Health => health != null ? health : (health = GetComponent<NetworkHealth>());

        public override void OnNetworkSpawn()
        {
            if (!All.Contains(this)) All.Add(this);   // 0.95
            Ratms.World.DestructibleTerrain.ShapeChanged += OnTerrainShapeChanged;
            if (IsServer && SpawnNextAsTestDummy)
            {
                IsTestDummy = true;
                SpawnNextAsTestDummy = false;
            }
            if (IsServer && !IsTestDummy)
            {
                // Sin equipo asignado (escena abierta a pelo, etc.): uno por jugador.
                TeamIndex.Value = SpawnNextTeam >= 0 ? SpawnNextTeam : (int)Mathf.Min(OwnerClientId, 3);
                RatName.Value = new FixedString32Bytes(string.IsNullOrEmpty(SpawnNextName)
                    ? MatchRules.RatNames[Random.Range(0, MatchRules.RatNames.Length)] : SpawnNextName);
                SpawnNextTeam = -1;
                SpawnNextName = null;
            }
            if (IsServer)
            {
                LookCode.Value = SpawnNextLook != 0 ? SpawnNextLook : RatLook.Random(new System.Random()).Pack();
                SpawnNextLook = 0;
                (StyleA.Value, StyleB.Value, StyleC.Value, StyleD.Value, StyleE.Value) = SpawnNextStyle;   // 0.99
                SpawnNextStyle = (0, 0, 0, 0, 0);
                // 1.0: su historia (veterana de «Mi equipo»)
                ProfileSlot.Value = SpawnNextStory.slot; MoteNet.Value = SpawnNextStory.mote;
                if (SpawnNextStory.marks != 0 && Health != null) Health.SewnNet.Value |= (ulong)SpawnNextStory.marks << 48;
                SpawnNextStory = default;
            }
            StorySpawn();   // 1.0

            // Re-resuelve las refs visuales por si el prefab las tiene mal cacheadas
            ResolveVisualReferences();

            // ASISTENCIA DE CUESTAS: redondea las esquinas del BoxCollider2D
            // de la rata. Esto se aplica en runtime — el prefab queda intacto.
            // Por qué: nuestro polígono procedural tiene micro-bumps en cada
            // vértice del skyline. Una box collider con esquinas cuadradas se
            // engancha en cada bump y la rata "se atasca" subiendo cuestas.
            // Con edgeRadius > 0 las esquinas son curvas → la rata rueda
            // suavemente sobre los bumps, igual que un personaje de Worms.
            ApplyColliderEdgeRadius();
            AlignColliderWithFeet();
            ApplyBodyHitbox();   // 0.30: la gigante es más grande de verdad (y la enana, más pequeña)
            LookCode.OnValueChanged += (_, _) => ApplyBodyHitbox();
            StyleD.OnValueChanged += (_, _) => ApplyBodyHitbox(); StyleE.OnValueChanged += (_, _) => ApplyBodyHitbox();   // 1.0
            SizeMul.OnValueChanged += (_, _) => ApplyBodyHitbox();   // 0.50: rayos de tamaño

            // SUAVIDAD: el dueño es quien simula la física de su rata.
            //  · Interpolate → Unity dibuja la rata entre dos pasos de física,
            //    así no va "a tirones" cuando los FPS no coinciden con los
            //    50 Hz de la física (la cámara la sigue en LateUpdate y se
            //    notaba mucho el temblor).
            //  · Continuous → a las velocidades de un empujón de explosión la
            //    rata ya no puede atravesar paredes finas del terreno.
            ApplyAuthorityPhysics();
            spawnedAt = Time.time;

            // Aplica el flip inicial al spawnear (importante para clientes que
            // entran después y ven al jugador ya girado)
            ApplyFlipVisual(facingRight.Value);
            ApplyAnimationSpeed(syncedSpeed.Value);
            ApplyAimRotation(aimAngle.Value, facingRight.Value);

            // Cuando los valores cambien por red, actualizamos visuales
            facingRight.OnValueChanged += OnFacingChanged;
            syncedSpeed.OnValueChanged += OnSpeedChanged;
            aimAngle.OnValueChanged += OnAimChanged;

            // Cuando esta rata muera EN EL SERVIDOR, sacarla de los turnos
            // (la diana de pruebas no participa en los turnos).
            if (IsServer && health != null && !IsTestDummy)
                health.OnDiedServer += HandleDiedServer;

            // Etiqueta en la jerarquía para depurar
            gameObject.name = IsTestDummy ? "Rat_DIANA"
                : IsOwner ? $"Rat_{OwnerClientId}_(yo)_E{TeamIndex.Value}_{RatName.Value}"
                : $"Rat_{OwnerClientId}_E{TeamIndex.Value}_{RatName.Value}";

            // Armas de la mano con el arte nuevo (bazuca y granada de palo).
            if (GetComponent<WeaponSkin>() == null) gameObject.AddComponent<WeaponSkin>();

            // Rata dibujada por código (más bonita, casco del color del equipo).
            if (useProceduralRat && GetComponent<RatAppearance>() == null)
            {
                var ap = gameObject.AddComponent<RatAppearance>();
                ap.Init(this, TeamIndex.Value >= 0 ? TeamIndex.Value : (int)(OwnerClientId % MatchRules.MaxTeams), IsTestDummy, LookCode.Value);
                // 0.99: su estilo, y si cambia (llega tarde por red), se redibuja
                if (!IsTestDummy) ap.SetStyle(Style);
                void Restyle(ulong _, ulong __) { if (ap != null && !IsTestDummy) ap.SetStyle(Style); }
                StyleA.OnValueChanged += Restyle; StyleB.OnValueChanged += Restyle; StyleC.OnValueChanged += Restyle; StyleD.OnValueChanged += Restyle; StyleE.OnValueChanged += Restyle;
            }

            // Si SOY yo (y aún no hay turnos repartidos), que la cámara me
            // siga. Luego el TurnManager la pone sobre la rata de cada turno.
            var tmNow = NetworkTurnManager.Instance;
            bool turnsRunning = tmNow != null && tmNow.CurrentRatId.Value != ulong.MaxValue;
            if (IsOwner && !IsTestDummy && !turnsRunning && (CameraFollow.Instance == null || CameraFollow.Instance.target == null))
            {
                var cam = CameraFollow.Instance != null
                    ? CameraFollow.Instance
                    : (Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null);
                if (cam != null) cam.SetTarget(transform);
            }
        }

        public override void OnDestroy()
        {
            All.Remove(this);   // 0.95: por si se destruye sin despawn (cierre de escena)
            base.OnDestroy();
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);   // 0.95
            DestroyStatusVisuals();   // 0.50
            Ratms.World.DestructibleTerrain.ShapeChanged -= OnTerrainShapeChanged;
            facingRight.OnValueChanged -= OnFacingChanged;
            syncedSpeed.OnValueChanged -= OnSpeedChanged;
            aimAngle.OnValueChanged -= OnAimChanged;
            if (health != null) health.OnDiedServer -= HandleDiedServer;
        }

        /// <summary>
        ///  Server-side: cuando esta rata muere, la quitamos del orden de turnos
        ///  para que no se le espere eternamente.
        /// </summary>
        private void HandleDiedServer(NetworkHealth h)
        {
            if (!IsServer) return;
            var tm = NetworkTurnManager.Instance;
            if (tm != null) tm.OnRatDiedServer(this);
        }

        // ==================================================================
        // LOOP
        // ==================================================================
        /// <summary>
        ///  ¿Tengo permiso para controlar la rata ahora mismo?
        ///  - Debo ser el dueño (IsOwner).
        ///  - Si hay TurnManager activo y respectTurns=true, debe ser mi turno.
        /// </summary>
        /// <summary>¿Puede controlar la rata AHORA? (dueño + su turno). Lo leen las armas.</summary>
        public bool CanControlNow => CanControl();
        /// <summary>0.99.23: hacia dónde quiere andar (-1..1), aunque algo la pare.</summary>
        public float WalkInput => inputX;

        /// <summary>
        ///  El terreno ha cambiado de forma (explosión): si estábamos aparcadas
        ///  (gravedad 0, cuerpo dormido) nos soltamos y despertamos. Si sigue
        ///  habiendo suelo, en el siguiente paso de física vuelve a aparcarse;
        ///  si no, cae como debe (antes se quedaba flotando en el aire).
        /// </summary>
        private void OnTerrainShapeChanged()
        {
            if (!IsOwner || rb == null) return;
            Unpark();
            rb.WakeUp();
        }

        /// <summary>Lo llama NetworkTeleport tras mover la rata: sin "caída" falsa y sin aparcar.</summary>
        public void OnTeleported()
        {
            peakYSinceLastGround = rb != null ? rb.position.y : transform.position.y;   // el transform puede ir un paso por detrás
            Unpark();
        }

        /// <summary>Lo llama la cuerda al engancharse o soltarse: reinicia la caída y suelta el aparcado.</summary>
        public void OnRopeAttachChanged()
        {
            peakYSinceLastGround = transform.position.y;
            Unpark();
        }

        private bool CanControl()
        {
            if (!IsOwner || IsTestDummy) return false;
            if (!respectTurns) return true;

            var tm = NetworkTurnManager.Instance;
            if (tm == null) return true; // si no hay manager, jugamos libre
            // Con equipos, el dueño tiene VARIAS ratas: solo manda la del turno.
            return tm.IsActiveRat(NetworkObjectId);
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: NetworkPlayerMovement.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (IsServer) StatusServerUpdate();   // 0.50
            // El timer de "fin de turno tras disparar" corre aunque ya no podamos controlar,
            // para que el servidor efectivamente avance el turno.
            TickEndTurnTimer();

            // Al EMPEZAR un turno nuevo (pasamos de no controlar a controlar),
            // se recupera el derecho a usar un arma.
            bool canControlNow = CanControl();
            if (canControlNow && !couldControlLastFrame) { firedThisTurn = false; shotsThisTurn = 0; JetTurnStart(); }
            couldControlLastFrame = canControlNow;

            // DAÑO POR CAÍDA: lo vigila el DUEÑO para TODAS sus ratas, tengan el
            // turno o no. Antes se medía más abajo (solo la rata del turno), así
            // que una rata lanzada por una explosión en el turno de otro (o la
            // tuya cuando tu turno ya había acabado) caía sin hacerse daño.
            bool groundedForFall = false;
            if (IsOwner)
            {
                groundedForFall = IsGrounded();
                TrackFallDamage(groundedForFall);
            }

            if (!canControlNow)
            {
                // Si pierdo el turno mientras me movía, dejo de empujar y cancelo
                // cualquier carga en curso (bazooka o granada).
                inputX = Lured ? LureInput() : 0f;   // el queso apestoso tira de ella igualmente
                if (bazooka != null && bazooka.IsCharging) bazooka.CancelCharging();
                if (grenadeThrower != null && grenadeThrower.IsCharging) grenadeThrower.CancelCharging();
                if (arsenal != null) arsenal.CancelAll();
                if (trench != null) trench.CancelAll();
                JetOff();   // 0.84
                return;
            }

            if (WormOn.Value || (trench != null && trench.HeliTick())) { inputX = 0f; return; }   // 0.99.6: en el gusano o pilotando

            inputX = TestInputX ?? Ratms.UI.Controls.Horizontal;   // 0.30: teclas reasignables
            if (Chaos.On(ChaosMod.Reversed)) inputX = -inputX;   // 0.84: modo Caos
            if (Lured) inputX = LureInput();   // ¡huele a queso! no hay quien la pare
            if (Glued.Value || Pinned.Value || Rooted) inputX = 0f;      // 0.50: pegada al suelo (lanzapegamento)

            // Salto — acepta W o la flecha arriba (lo que cada quien prefiera).
            // ESPACIO se queda reservado para disparar.
            //
            // Lógica con COYOTE + BUFFER (estándar plataformas modernas):
            //
            //   · Cada frame en el suelo, recordamos lastGroundedTime = ahora.
            //     Estamos "permitidos a saltar" hasta ahora + coyoteTime, aunque
            //     ya no toquemos suelo. Esto cubre dos casos:
            //       (a) Saltas justo cuando caes del borde de una colina.
            //       (b) El collider procedural rebota un milímetro: aunque
            //           IsGrounded devuelva false un frame, lo perdonamos.
            //
            //   · Cuando pulsas W/Up, anotamos jumpRequestedTime = ahora.
            //     El "jump" salta si jumpRequestedTime está dentro de
            //     jumpBufferTime → es decir, si pulsaste hace poco. Cubre:
            //       (a) Pulsas un pelín antes de aterrizar.
            //       (b) Frame raro donde el groundCheck no corre.
            //
            //   · El jumpCooldown sigue ahí para que dos pulsaciones muy
            //     seguidas (incluso por chattering del teclado) no doblen.
            bool grounded = groundedForFall;   // ya calculado arriba (aquí siempre somos dueño)
            if (grounded) lastGroundedTime = Time.time;

            if (debugGroundCheck && grounded != wasGrounded)
            {
                Debug.Log($"[NetworkPlayerMovement] grounded={grounded} vy={rb.linearVelocity.y:F2}");
                wasGrounded = grounded;
            }

            // Salto: SOLO Flecha Arriba. W queda libre para apuntar arriba.
            bool jumpKeyDown = Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.Jump) || ConsumeTestJump();
            if (jumpKeyDown && PinnedTug()) jumpKeyDown = false;   // 0.99.22
            if (jumpKeyDown && (Rooted || GluedBlocksJump())) jumpKeyDown = false;   // 0.50

            // Colgando de la cuerda: la flecha arriba la SUELTA (no salta).
            if (rope != null && rope.IsAttached)
            {
                if (jumpKeyDown) rope.Release();
                jumpKeyDown = false;
                jumpRequestedTime = -10f;
            }
            if (jumpKeyDown && TrySwimStroke(grounded)) jumpKeyDown = false;   // 0.99.3: brazada
            if (jumpKeyDown) jumpRequestedTime = Time.time;

            bool canCoyoteJump = (Time.time - lastGroundedTime) <= coyoteTime;
            bool jumpBuffered  = (Time.time - jumpRequestedTime) <= jumpBufferTime;
            bool cooldownOk    = Time.time >= nextJumpAllowedTime;

            // Log diagnóstico al pulsar saltar — así sabemos exactamente
            // qué condición falla si la rata no salta.
            if (jumpKeyDown && debugGroundCheck)
            {
                Debug.Log($"[Salto] pressed | grounded={grounded} vy={rb.linearVelocity.y:F2} " +
                          $"| coyoteOk={canCoyoteJump} bufferOk={jumpBuffered} cooldownOk={cooldownOk} " +
                          $"| groundCheck={(groundCheck != null ? groundCheck.name : "NULL")} " +
                          $"| groundMask={(int)groundMask.value}");
            }

            // SIN PATAS no se salta (a rastras). Coja: salta menos.
            float jumpMul = health != null ? health.JumpFactor : 1f;
            if (jumpMul > 0f) jumpMul *= Body.jump * ChaosJump;   // 0.24: cada cuerpo salta distinto · 0.84: cafeína
            if (jumpMul > 0f && OnMud()) jumpMul *= 0.5f;   // 0.50: en el barro se salta poco
            if (jumpMul <= 0f && jumpKeyDown && canCoyoteJump && health != null)
            {
                WorldDamagePopup.SpawnImpact(health.BodyCenter + Vector2.up * 0.9f, "¡No tengo patas!", new Color(1f, 0.6f, 0.4f));
                jumpRequestedTime = -10f;
            }
            // VOLTERETA HACIA ATRÁS: segundo toque de salto justo después de
            // saltar (aún subiendo) → salto mucho más alto, hacia atrás. Es la
            // forma "de pro" de salir de un agujero hondo.
            if (jumpKeyDown && !canCoyoteJump && jumpMul > 0f && !backflipUsed
                && Time.time - lastJumpTime < backflipWindow && rb.linearVelocity.y > 0f)
            {
                backflipUsed = true;
                float side = facingRight.Value ? -1f : 1f;
                rb.linearVelocity = new Vector2(side * backflipBackSpeed, Mathf.Max(rb.linearVelocity.y, jumpForce * jumpMul * backflipBoost));
                climbAssistUntil = Time.time + 0.6f;   // que soltar la tecla no corte la voltereta
                jumpRequestedTime = -10f;
                Sfx.Play(Sfx.Id.Jump, 0.8f, 0.02f);
                Sfx.Play(Sfx.Id.Swish, 0.6f);
                var lookFlip = GetComponent<RatAppearance>();
                if (lookFlip != null) lookFlip.Backflip();
                RatVoice.Say(this, RatVoice.Kind.Hup, 0.7f);   // 0.33
                // El giro es solo DIBUJO (la posición ya viaja por el
                // NetworkTransform): hay que avisar a los demás PCs o solo lo
                // ve quien lo hace.
                BackflipServerRpc();
            }

            if (canCoyoteJump && jumpBuffered && cooldownOk && jumpMul > 0f)
            {
                // ESCALAR: si hay una pared delante con borde alcanzable, el
                // salto sale con la fuerza justa para subirla (y un empujoncito
                // hacia ella). Antes, con paredes de ~2.5 u no había manera.
                float vy = jumpForce * jumpMul;
                float dirFace = facingRight.Value ? 1f : -1f;
                float climbVy = LedgeClimbVelocity(dirFace) * Mathf.Max(0.75f, jumpMul);
                float vx = rb.linearVelocity.x;
                if (climbVy > vy)
                {
                    vy = climbVy;
                    vx = 0f;   // nada de empujar contra la pared al despegar (el roce frena)
                    climbAssistUntil = Time.time + 0.7f;
                    Debug.Log($"[NetworkPlayerMovement] {name} ESCALA: salto de {vy:0.0} u/s (normal {jumpForce * jumpMul:0.0})");
                }
                rb.linearVelocity = new Vector2(vx, vy);
                lastJumpTime = Time.time;
                backflipUsed = false;
                nextJumpAllowedTime = Time.time + jumpCooldown;
                Sfx.Play(Sfx.Id.Jump, 0.7f);
                // "Consumimos" la petición y el coyote para que no se ejecuten
                // dos saltos seguidos por el mismo input ni por el mismo
                // contacto de suelo.
                jumpRequestedTime = -10f;
                lastGroundedTime  = -10f;

                if (debugGroundCheck) Debug.Log("[Salto] EJECUTADO ✓");
            }

            // Flip: actualiza la NetworkVariable → se propaga a todos
            if (inputX > 0.01f && !facingRight.Value) facingRight.Value = true;
            else if (inputX < -0.01f && facingRight.Value) facingRight.Value = false;

            // Apuntado ↑ ↓
            HandleAimInput();

            // Disparo (ESPACIO): carga mientras se mantiene, dispara al soltar
            HandleFireInput();

            // Publica la velocidad para que todos los clientes animen correctamente.
            // Sólo actualizamos si cambia "notablemente" para no saturar la red
            // (la NetworkVariable lanzaría un mensaje en cada frame con 0.001
            // de diferencia, cosa que no aporta nada y satura ancho de banda).
            float currentSpeed = Mathf.Abs(rb.linearVelocity.x);
            if (Mathf.Abs(currentSpeed - syncedSpeed.Value) > 0.1f)
                syncedSpeed.Value = currentSpeed;

            // EN EL DUEÑO: alimentamos el Animator local con la velocidad real
            // CADA frame, sin esperar al callback de la NetworkVariable. Así la
            // transición idle → corriendo / agachada se nota instantánea al
            // empezar a andar (antes había un lag hasta que el umbral de 0.1
            // hacía saltar el mensaje de red y volvía a nosotros).
            ApplyAnimationSpeed(currentSpeed);
        }

        // ==================================================================
        // APUNTADO
        // ==================================================================
        private void HandleAimInput()
        {
            // Apuntado: W sube el ángulo, S lo baja. Las flechas arriba/abajo
            // ya NO apuntan — la flecha arriba es saltar, y la flecha abajo
            // queda libre por si en el futuro queremos agacharse o algo así.
            float v = 0f;
            v = Ratms.UI.Controls.Aim;   // 0.30: W/S por defecto, reasignables
            if (Mathf.Abs(v) < 0.1f) return;
            if (Chaos.On(ChaosMod.Reversed)) v = -v;   // 0.84: modo Caos

            // Rango SEMIcírculo del lado al que mira la rata:
            //    -90° = recto abajo
            //      0° = horizontal hacia adelante (en el lado al que mira la rata)
            //    +90° = recto arriba
            // Así NUNCA puede apuntar hacia atrás (y por tanto no se autodaña).
            // Para disparar al otro lado, la rata tiene que girarse moviéndose.
            float next = aimAngle.Value + v * aimSpeed * Time.deltaTime;
            next = Mathf.Clamp(next, -90f, 90f);
            aimAngle.Value = next;
        }

        private void OnAimChanged(float oldValue, float newValue)
        {
            ApplyAimRotation(newValue, facingRight.Value);
        }

        private void ApplyAimRotation(float angle, bool right)
        {
            if (weaponHolder == null) return;

            // El flip de la rata (mirar izquierda) se hace poniendo scale.x=-1
            // en el weaponHolder. Ese flip INVIERTE el eje X local, por lo que
            // la rotación Z acaba invertida visualmente:
            //   · scale.x=+1, Z=+90° → arma apunta arriba (✓ lo esperado).
            //   · scale.x=-1, Z=+90° → arma apunta ABAJO (✗ controles invertidos).
            // Para que ↑ y ↓ se sientan igual en ambos lados, cuando la rata
            // mira a la izquierda APLICAMOS el ángulo negado. Así se cancela
            // el efecto del scale negativo y arriba sigue siendo arriba.
            //
            // Ojo: la variable `aimAngle` sigue siendo la misma en red — la
            // corrección se hace solo al pintar. Si no lo hiciéramos así, al
            // girarte darías tumbos raros en el ángulo sincronizado.
            float applied = right ? angle : -angle;
            weaponHolder.localEulerAngles = new Vector3(0f, 0f, applied);
        }

        // ==================================================================
        // DISPARO
        // ==================================================================
        /// <summary>
        ///  ¿Qué arma está equipada AHORA? Se lee del WeaponsMenuUI sincronizado.
        ///  Si no hay menú o no se puede leer, asumimos bazooka como fallback.
        /// </summary>
        private WeaponsMenuUI.WeaponId CurrentWeapon()
        {
            if (weaponsMenu == null) return WeaponsMenuUI.WeaponId.Bazooka;
            return weaponsMenu.SelectedWeapon;
        }

        /// <summary>
        ///  Enruta el input de carga/disparo al arma correcta según el menú.
        ///  Si tienes bazooka equipada, carga/dispara el bazooka. Si tienes
        ///  granada, carga/dispara el GrenadeThrower. Si no tienes arma
        ///  equipada, ESPACIO no hace nada.
        /// </summary>
        private bool tapHeld;
        private WeaponsMenuUI.WeaponId tapWeapon;

        private void HandleFireInput()
        {
            WeaponsMenuUI.WeaponId equipped = CurrentWeapon();

            bool fireDown = Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.Fire) || testFireDown;
            bool fireUp   = Ratms.UI.Controls.Up(Ratms.UI.Controls.Act.Fire)   || testFireUp;
            testFireDown = testFireUp = false;

            // 0.30 ACCESIBILIDAD — "Cargar sin mantener": con armas de carga (o
            // el lanzallamas) la primera pulsación empieza y la segunda suelta.
            if (Ratms.UI.Accessibility.TapToCharge && TestInputX == null)
            {
                bool chargeable = equipped == WeaponsMenuUI.WeaponId.Bazooka || equipped == WeaponsMenuUI.WeaponId.Grenade
                                  || equipped == WeaponsMenuUI.WeaponId.ClusterBomb || equipped == WeaponsMenuUI.WeaponId.Flamethrower
                                  || equipped == WeaponsMenuUI.WeaponId.WaterGun
                                  || NetworkTrenchArsenal.UsesTrajectory(equipped);
                if (!chargeable || equipped != tapWeapon) tapHeld = false;
                tapWeapon = equipped;
                if (chargeable)
                {
                    bool press = fireDown;
                    fireDown = fireUp = false;
                    if (press && !tapHeld) { fireDown = true; tapHeld = true; }
                    else if (press && tapHeld) { fireUp = true; tapHeld = false; }
                }
            }

            // CUERDA NINJA: herramienta de movimiento, NO gasta el arma del turno.
            bool hands = health == null || health.CanUseHands;
            if (equipped == WeaponsMenuUI.WeaponId.Rope && rope != null && hands)
            {
                if (fireDown)
                {
                    if (rope.IsAttached) rope.Release();
                    else rope.TryAttach(GetWeaponForward());
                }
                return;
            }

            // 0.84 JETPACK: como la cuerda, es para moverse y no gasta el arma del turno.
            if (equipped == WeaponsMenuUI.WeaponId.Jetpack) { JetInput(fireDown); return; }
            if (jetHeld || JetOn.Value) JetOff();   // ha cambiado de arma en pleno vuelo

            // RATA-BOMBA corriendo: ESPACIO la revienta (aunque ya hayas "disparado").
            if (fireDown && trench != null && trench.TryDetonateRatBomb()) return;

            // Ya usaste tu arma este turno → solo puedes moverte (huir).
            if (firedThisTurn) return;

            // SIN BRAZOS: no hay armas que sujetar → MORDISCO (ESPACIO).
            // Teletransporte y cambiar rata no necesitan manos.
            if (!hands && (equipped == WeaponsMenuUI.WeaponId.None || WeaponsMenuUI.NeedsHands(equipped)))
            {
                if (fireDown && bat != null && bat.Bite(GetWeaponForward()))
                {
                    firedThisTurn = true;
                    ScheduleEndTurn();
                }
                return;
            }

            // MUNICIÓN: sin balas de esta arma no se dispara (no gasta el turno).
            if (equipped != WeaponsMenuUI.WeaponId.None && weaponsMenu != null && !weaponsMenu.HasAmmo(equipped))
            {
                if (fireDown && health != null)
                    WorldDamagePopup.SpawnImpact(health.BodyCenter + Vector2.up * 0.9f, "¡Sin munición!", new Color(1f, 0.6f, 0.4f));
                return;
            }

            // CAMBIAR RATA: clic sobre una rata de tu equipo (o ESPACIO = la siguiente).
            // Juega en el próximo turno de tu equipo; este turno se pierde.
            if (equipped == WeaponsMenuUI.WeaponId.SelectRat)
            {
                bool click = Ratms.UI.ScreenPointer.ClickDown && TestInputX == null && !WeaponsMenuUI.MouseOverUI;
                if (fireDown || click)
                {
                    ulong target = 0;
                    if (click && Camera.main != null)
                    {
                        Vector2 m = Camera.main.ScreenToWorldPoint(Ratms.UI.ScreenPointer.Screen);
                        float best = 1.2f;
                        foreach (var r in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
                        {
                            if (r == this || r.TeamIndex.Value != TeamIndex.Value || !r.isActiveAndEnabled) continue;
                            var rh = r.GetComponent<NetworkHealth>();
                            float d = Vector2.Distance(m, rh != null ? rh.BodyCenter : (Vector2)r.transform.position);
                            if (d < best) { best = d; target = r.NetworkObjectId; }
                        }
                        if (target == 0) return;   // clic en el vacío: no gastamos nada
                    }
                    var tmSel = NetworkTurnManager.Instance;
                    if (tmSel != null) tmSel.SelectRatServerRpc(target);
                    firedThisTurn = true;
                }
                return;
            }

            // TELETRANSPORTE: clic izquierdo o ESPACIO.
            if (equipped == WeaponsMenuUI.WeaponId.Teleport && teleport != null)
            {
                bool click = Ratms.UI.ScreenPointer.ClickDown && TestInputX == null && !WeaponsMenuUI.MouseOverUI;
                if ((fireDown || click) && teleport.TryTeleport())
                {
                    firedThisTurn = true;
                    SpendAmmo(equipped);
                    ScheduleEndTurn(1.5f);
                }
                return;
            }

            // ESCOPETA: hasta N disparos por turno, puedes reapuntar entre ellos.
            if (equipped == WeaponsMenuUI.WeaponId.Shotgun && shotgun != null)
            {
                if (fireDown && shotgun.Fire(GetWeaponForward()))
                {
                    ReportWeapon(equipped);   // 0.82: estadísticas de armas
                    shotsThisTurn++;
                    if (shotsThisTurn >= shotgun.ShotsPerTurn)
                    {
                        firedThisTurn = true;
                        ScheduleEndTurn(2f);
                    }
                }
                return;
            }

            // ARSENAL 0.18: lanzallamas (mantener), metralleta (ráfaga) y
            // ataques aéreos (clic en el mapa).
            if (arsenal != null && NetworkArsenal.Handles(equipped))
            {
                if (arsenal.HandleInput(equipped, fireDown, fireUp, GetWeaponForward(), out float endIn))
                {
                    firedThisTurn = true;
                    SpendAmmo(equipped);
                    ScheduleEndTurn(endIn);
                }
                return;
            }

            // ARSENAL DE TRINCHERA 0.21: rata-bomba, mina, paloma, mortero, gas,
            // queso, bayoneta, pala, sacos, bomba bíblica, francotirador y arco.
            if (trench != null && NetworkTrenchArsenal.Handles(equipped))
            {
                if (trench.HandleInput(equipped, fireDown, fireUp, GetWeaponForward(), out float endIn))
                {
                    firedThisTurn = true;
                    SpendAmmo(equipped);
                    ScheduleEndTurn(endIn);
                }
                return;
            }

            // === START: al pulsar ESPACIO, arrancamos la carga del arma correspondiente ===
            if (fireDown)
            {
                if (equipped == WeaponsMenuUI.WeaponId.Bazooka && bazooka != null)
                    bazooka.StartCharging();
                else if ((equipped == WeaponsMenuUI.WeaponId.Grenade || equipped == WeaponsMenuUI.WeaponId.ClusterBomb) && grenadeThrower != null)
                    grenadeThrower.StartCharging();
                // Armas SIN carga: actúan al pulsar.
                else if (equipped == WeaponsMenuUI.WeaponId.Dynamite && grenadeThrower != null)
                {
                    if (grenadeThrower.PlaceDynamite(facingRight.Value))
                    {
                        firedThisTurn = true;
                        SpendAmmo(equipped);
                        // El turno dura lo que la mecha + margen: ese es tu
                        // tiempo para huir. La explosión lo acorta a 1 s.
                        ScheduleEndTurn(grenadeThrower.DynamiteFuse + 1.5f);
                    }
                    return;
                }
                else if (equipped == WeaponsMenuUI.WeaponId.Bat && bat != null)
                {
                    if (bat.Swing(GetWeaponForward()))
                    {
                        ReportWeapon(equipped);   // 0.82: estadísticas de armas
                        firedThisTurn = true;
                        ScheduleEndTurn();
                    }
                    return;
                }
            }

            // === TICK: mientras se mantiene pulsado, sube la fuerza ===
            Vector2 dir = GetWeaponForward();

            if (bazooka != null && bazooka.IsCharging)
                bazooka.TickCharging(Time.deltaTime, dir);
            if (grenadeThrower != null && grenadeThrower.IsCharging)
                grenadeThrower.TickCharging(Time.deltaTime, dir);

            // === RELEASE: al soltar ESPACIO, disparamos ===
            if (fireUp)
            {
                bool fired = false;
                if (bazooka != null && bazooka.IsCharging)
                    fired = bazooka.ReleaseShot(dir);
                if (!fired && grenadeThrower != null && grenadeThrower.IsCharging)
                    fired = grenadeThrower.ReleaseShot(dir);

                if (fired)
                {
                    firedThisTurn = true;
                    SpendAmmo(equipped);
                    ScheduleEndTurn();
                }
            }
        }

        /// <summary>Avisa al servidor de que hemos gastado una unidad de un arma limitada.</summary>
        private void SpendAmmo(WeaponsMenuUI.WeaponId w)
        {
            ReportWeapon(w);   // 0.82: también las infinitas (bazuca, metralleta...)
            var tm = NetworkTurnManager.Instance;
            if (tm == null || weaponsMenu == null || weaponsMenu.AmmoLeft(w) < 0) return;
            tm.ConsumeAmmoServerRpc((int)w);
        }

        /// <summary>
        ///  0.82 — Avisa al servidor de qué arma acabamos de usar, para las
        ///  estadísticas de equilibrio (<c>NetworkTurnManager.Telemetry.cs</c>).
        ///  Se llama al disparar, haya munición infinita o no.
        /// </summary>
        private void ReportWeapon(WeaponsMenuUI.WeaponId w)
        {
            var tm = NetworkTurnManager.Instance;
            if (tm != null && w != WeaponsMenuUI.WeaponId.None && w != WeaponsMenuUI.WeaponId.Jetpack) tm.NoteWeaponUsedServerRpc((int)w);
            ChaosRecoil(w);   // 0.84: modo Caos
        }

        private void ScheduleEndTurn() => ScheduleEndTurn(endTurnDelay);

        /// <summary>0.99.6 (Dueño) El arma larga ha terminado: el turno acaba dentro de <paramref name="seconds"/>.</summary>
        public void EndTurnIn(float seconds) { if (IsOwner && endTurnTimer >= 0f) endTurnTimer = seconds; }

        /// <summary>1.0 (Dueño) ¿Ya ha disparado y el turno acaba en menos de <paramref name="seconds"/>?</summary>
        public bool TurnEndingWithin(float seconds) => endTurnTimer >= 0f && endTurnTimer <= seconds;

        private void ScheduleEndTurn(float seconds)
        {
            endTurnTimer = seconds;
        }

        /// <summary>
        ///  Trackea la altura máxima que alcanza la rata mientras está en el aire.
        ///  Al aterrizar, si ha caído desde muy alto, solicita daño al servidor.
        ///
        ///  Solo lo llama el OWNER (una vez por frame). El servidor confía en el
        ///  cliente para simplicidad — es un juego pequeño, no vale la pena
        ///  server-authoritative para esto. Si en el futuro hay problemas de
        ///  cheating, se podría mover al servidor observando transform.position.
        /// </summary>
        /// <summary>0.99.13: la mitad de antes (6 y 80): caerse duele, pero ya no mata a una rata sana.</summary>
        public const float FallPerUnit = 3f;
        public const int FallMax = 35;

        private void TrackFallDamage(bool grounded)
        {
            if (InPool) peakYSinceLastGround = transform.position.y;   // 0.99.3: el agua amortigua
            // Reset del peak si acabamos de tocar suelo (aterrizaje)
            if (grounded)
            {
                if (!wasGroundedLastFrame && peakYSinceLastGround > float.MinValue)
                {
                    // ATERRIZAJE detectado — calcular caída y solicitar daño
                    float currentY = transform.position.y;
                    float fallHeight = peakYSinceLastGround - currentY;

                    if (fallHeight > fallDamageThreshold && !Chaos.On(ChaosMod.RubberRats))   // 0.84: las de goma no se hacen daño
                    {
                        float rawDmg = (fallHeight - fallDamageThreshold) * FallPerUnit;
                        int dmg = Mathf.Clamp(Mathf.RoundToInt(rawDmg * Body.fall * WeatherRules.FallDamage), 1, FallMax);   // 0.30: la nieve amortigua
                        RequestFallDamageServerRpc(dmg);
                    }
                }
                // Reset — próximo salto empieza a trackear desde aquí
                peakYSinceLastGround = transform.position.y;
            }
            else
            {
                // En el aire — actualiza peak si supera el máximo
                if (transform.position.y > peakYSinceLastGround)
                    peakYSinceLastGround = transform.position.y;
            }

            wasGroundedLastFrame = grounded;
        }

        /// <summary>El dueño ha hecho una voltereta: que la vean todos.</summary>
        [ServerRpc]
        private void BackflipServerRpc() => BackflipClientRpc();

        [ClientRpc]
        private void BackflipClientRpc()
        {
            if (IsOwner) return;   // el dueño ya la ha dibujado al instante
            var look = GetComponent<RatAppearance>();
            if (look != null) look.Backflip();
            Sfx.Play(Sfx.Id.Swish, 0.5f);
            RatVoice.Say(this, RatVoice.Kind.Hup, 0.7f);   // 0.33
        }

        /// <summary>0.99.6 (Servidor) Hasta cuándo no cuenta la caída (la MOAB quita 90 justos, sin el batacazo).</summary>
        [System.NonSerialized] public float NoFallUntil;

        [ServerRpc]
        private void RequestFallDamageServerRpc(int amount)
        {
            if (Time.time < NoFallUntil) return;
            var hp = GetComponent<NetworkHealth>();
            if (hp == null || hp.IsDead.Value) return;
            hp.ApplyDamageServer(amount, transform.position, DamageType.Fall);
            Debug.Log($"[NetworkPlayerMovement] Daño por caída aplicado a clientId={OwnerClientId}: {amount}");
        }

        /// <summary>
        ///  Lo llama el proyectil (desde el servidor) al explotar/impactar, para
        ///  acortar el temporizador de fin de turno. La idea: el fallback largo
        ///  (endTurnDelay = 3.5s) cubre los casos raros (misil perdido, granada
        ///  con fusible), pero cuando el proyectil SÍ impacta, no queremos hacer
        ///  esperar más al siguiente jugador — con 1s (para ver la explosión
        ///  y el focus de cámara) es suficiente.
        ///
        ///  Solo tiene efecto en el Owner (que es quien está corriendo el
        ///  temporizador local). Y solo acorta — nunca alarga.
        /// </summary>
        [ClientRpc]
        public void ShortenEndTurnClientRpc(float seconds)
        {
            if (!IsOwner) return;
            if (endTurnTimer < 0f) return; // no había timer activo, nada que hacer
            if (endTurnTimer > seconds) endTurnTimer = seconds;
        }

        private void TickEndTurnTimer()
        {
            if (endTurnTimer < 0f) return;
            endTurnTimer -= Time.deltaTime;
            if (endTurnTimer <= 0f)
            {
                endTurnTimer = -1f;
                var tm = NetworkTurnManager.Instance;
                if (tm != null && IsOwner) tm.EndTurnServerRpc();
            }
        }

        private void FixedUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: NetworkPlayerMovement.FixedUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (rb == null) return;

            // RED DE SEGURIDAD: el terreno es de bordes (EdgeCollider2D), que no
            // tienen "dentro". Si por lo que sea el cuerpo acaba DENTRO de la
            // tierra, nada lo empujaría fuera y caería a través del mapa.
            velocityBeforeHit = rb.linearVelocity;   // 0.84: para el rebote de las ratas de goma
            if (IsOwner && WormFixedTick()) return;   // 0.99.6: montada en el gusano
            if (IsOwner && DropFixedTick()) return;   // 1.0: en la avioneta o en paracaídas
            if (IsOwner && CarryFixedTick()) return;   // 1.0: se la lleva la gaviota o el tentáculo
            if (IsOwner) SnailRideTick();   // 1.0
            if (IsOwner) { UnstuckFromTerrain(); SwimFixedTick(); }
            // 0.50: estados raros (globo atado, pegada, carrito, cañón...) — NetworkPlayerMovement.Status.cs
            if (IsOwner && StatusFixedTick()) return;
            if (IsOwner && JetFixedTick()) return;   // 0.84: volando con el jetpack

            // APARCADO en cuestas (solo el dueño simula su física).
            if (IsOwner)
            {
                // Con la cuerda enganchada NUNCA se aparca: anularía la gravedad
                // y la velocidad, y la rata ni se columpiaría ni podría trepar.
                bool onRope = rope != null && rope.IsAttached;
                UpdateParking(((CanControl() || Lured) && Mathf.Abs(inputX) > 0.01f) || onRope);
                if (parked) return;   // quieta del todo: nada más que hacer este paso
            }

            // Durante la ventana de "vuelo libre" tras una explosión, quitamos
            // la fricción y NO clampamos la velocidad. Así el empujón se siente
            // de verdad en vez de frenarse en medio segundo.
            if (InKnockbackFlight)
            {
                rb.linearDamping = 0f;
                return;
            }

            // Gestionamos la fricción horizontal manualmente con MoveTowards —
            // así NO queremos linearDamping, o iría en contra y se notaría
            // "lento/pegajoso". Lo dejamos a 0 siempre que la rata controla.
            rb.linearDamping = 0f;

            // COLGANDO DE LA CUERDA: la cuerda manda (balanceo con A/D, subir/
            // bajar con W/S). Nada de frenar en horizontal ni gravedad extra,
            // o mataríamos el columpio.
            if (rope != null && rope.IsAttached)
            {
                float climb = Ratms.UI.Controls.Aim;
                if (TestRopeClimb.HasValue) climb = TestRopeClimb.Value;
                rope.FixedTick(CanControl() ? inputX : 0f, CanControl() ? climb : 0f);
                return;
            }

            if (!CanControl() && !Lured)
            {
                // Sin control (turno ajeno, transición, o tras disparar).
                // Antes no tocábamos nada y pasaban dos cosas raras:
                //  · Si se acababa el turno andando, la rata seguía PATINANDO
                //    con la velocidad que llevaba.
                //  · La caída pesaba distinto dentro y fuera de tu turno (la
                //    gravedad extra solo se aplicaba con control).
                // Solo el dueño simula su física, así que solo él corrige.
                if (IsOwner)
                {
                    Vector2 v = rb.linearVelocity;
                    if (IsGrounded())
                        v.x = Mathf.MoveTowards(v.x, 0f, moveDeceleration * Time.fixedDeltaTime);
                    if (v.y < 0f)
                        v.y += Physics2D.gravity.y * rb.gravityScale * (fallGravityMultiplier - 1f) * Time.fixedDeltaTime;
                    rb.linearVelocity = v;
                }
                return;
            }

            // ----------------------------------------------------------------
            // MOVIMIENTO SMOOTH:
            // En vez de AddForce + clamp duro (brusco al arrancar/parar),
            // usamos Mathf.MoveTowards para interpolar la velocidad horizontal
            // hasta la velocidad objetivo. La aceleración y deceleración son
            // configurables desde el Inspector:
            //   · A/D pulsados → objetivo = ±maxSpeed, interpolamos con
            //     moveAcceleration (u/s²).
            //   · A/D soltados → objetivo = 0, interpolamos con
            //     moveDeceleration (u/s²), un pelín más alto para que no
            //     patine.
            // Este enfoque da un arranque y frenado lineales suaves, se
            // siente mucho más "jugoso" que el impulso+drag.
            // ----------------------------------------------------------------
            // Mutilaciones: coja va más lenta y sin patas, a rastras.
            float targetVx = ChuteDrift + inputX * maxSpeed * Body.speed * ChaosSpeed * RunBoost * (health != null ? health.SpeedFactor : 1f) * (OnMud() ? 0.45f : 1f) * (InPool ? 0.65f : 1f);   // 0.50: barro · 0.99.3: agua
            float accel = Mathf.Abs(targetVx) > 0.01f ? moveAcceleration : moveDeceleration;
            // 0.30 NIEVE: cuesta arrancar y, sobre todo, frenar (la rata patina un poco).
            if ((WeatherRules.Slippery || OnIce() || OnSlime()) && HasFootContact()) accel *= Mathf.Abs(targetVx) > 0.01f ? 0.45f : 0.16f;   // 0.50: el hielo de la helada también
            float newVx = Mathf.MoveTowards(rb.linearVelocity.x, targetVx, accel * Time.fixedDeltaTime);
            Vector2 walkVel = new Vector2(newVx, rb.linearVelocity.y);

            // ANDAR SIGUIENDO EL SUELO: en una cuesta, empujar en horizontal
            // mete la rata CONTRA la pendiente y la fricción se come el
            // avance (en cuestas de 35-45° se quedaba clavada). Si hay suelo
            // bajo los pies y no es demasiado empinado, la velocidad va
            // PARALELA a la superficie: sube y baja cuestas sin atascarse ni
            // ir dando saltitos al bajar.
            // 0.84: primero, la cuesta MEDIA leída en los píxeles (no la del diente de
            // sierra que toca ahora mismo): así no va a tirones en terreno roto y
            // sube las paredes de los cráteres de hasta ~62°.
            bool climbing = false;
            if (Mathf.Abs(inputX) > 0.01f && rb.linearVelocity.y < 2.2f && HasFootContact() && TrySlopeAhead(Mathf.Sign(inputX), out float slope))
            {
                climbing = true;
                float ease = 1f / Mathf.Sqrt(1f + slope * slope * 0.45f);   // cuanto más empinada, más despacio
                float vx = newVx * Mathf.Max(0.5f, ease);
                walkVel = new Vector2(vx, Mathf.Abs(vx) * slope);
            }
            else if (Mathf.Abs(inputX) > 0.01f && walkVel.y < 1f && TryGetGroundNormal(Mathf.Sign(inputX), out Vector2 groundN) && groundN.y >= maxWalkSlopeNormalY)
            {
                Vector2 tangent = new Vector2(groundN.y, -groundN.x);   // a lo largo del suelo, hacia +x
                float along = Mathf.Abs(newVx) * Mathf.Sign(inputX);
                walkVel = tangent * along / Mathf.Max(0.5f, tangent.x);  // misma velocidad horizontal que en llano
                walkVel = Vector2.ClampMagnitude(walkVel, maxSpeed * Body.speed * ChaosSpeed * RunBoost * 1.35f);
            }
            // EN EL AIRE CONTRA UNA PARED: no empujamos hacia ella. Si lo
            // hacemos, el ROZAMIENTO con la pared frena la subida y el salto
            // se queda en nada (por eso no había forma de salir de algunos
            // agujeros: saltabas pegado a la pared y no subías). Al pasar el
            // borde, la pared deja de estar delante y avanza sola encima.
            if (!climbing && Mathf.Abs(inputX) > 0.01f && (!HasFootContact() || rb.linearVelocity.y > 1f) && TouchingWall(Mathf.Sign(inputX)))
                walkVel.x = 0f;
            // Y en el aire, SIN rozamiento: así no se queda pegada a las paredes
            // (subiendo o cayendo). En el suelo vuelve el rozamiento de siempre.
            SetSlippery(climbing || !HasFootContact() || rb.linearVelocity.y > 1f);
            rb.linearVelocity = walkVel;

            if (climbing) return;   // pegada a la cuesta: ni gravedad extra ni saltitos de escalón
            if (stepAssist && Mathf.Abs(inputX) > 0.01f) TryStepUp(Mathf.Sign(inputX));

            // ==========================================================
            //  ASYMMETRIC GRAVITY — hace el salto MUCHO más satisfactorio
            //  · Cayendo → aplicamos gravedad extra → cae rápido, no flota
            //  · Subiendo Y sueltas la tecla → cortamos el salto (short jump)
            // ==========================================================
            Vector2 vel = rb.linearVelocity;
            float extraGravity = Physics2D.gravity.y * rb.gravityScale;   // negativo

            if (vel.y < 0f)
            {
                // Cae con MÁS gravedad que la de subir
                vel.y += extraGravity * (fallGravityMultiplier - 1f) * Time.fixedDeltaTime;
            }
            else if (vel.y > 0.01f && !(Ratms.UI.Controls.Held(Ratms.UI.Controls.Act.Jump) || TestJumpHeld) && Time.time > climbAssistUntil)
            {
                // Sube pero no está pulsando salto → cortar el salto
                vel.y += extraGravity * (lowJumpMultiplier - 1f) * Time.fixedDeltaTime;
            }
            rb.linearVelocity = vel;
        }

        /// <summary>
        ///  Si el CENTRO del cuerpo está dentro de tierra sólida, sube la rata
        ///  hasta el primer hueco libre (máx. 1.5 u) y la para. Lo comprobamos
        ///  cada paso de física: es solo mirar un píxel.
        /// </summary>
        private float spawnedAt = -1f;

        private void UnstuckFromTerrain()
        {
            // Recién aparecida, la física aún puede tener la posición del prefab
            // (antes de colocarla en su sitio): no la "rescatamos" de un sitio falso.
            if (spawnedAt < 0f || Time.time - spawnedAt < 0.5f) return;
            var col = GetComponent<Collider2D>();
            if (col == null) return;
            Vector2 center = col.bounds.center;
            float? up = Ratms.World.DestructibleTerrain.EscapeUpDistance(center, 1.5f) ?? Ratms.World.DestructibleTerrain.EscapeUpDistance(center, 14f);   // 0.32: también si se ha hundido mucho
            if (up == null) return;

            float lift = up.Value + col.bounds.extents.y + 0.03f;
            rb.position += Vector2.up * lift;
            rb.linearVelocity = Vector2.zero;
            Debug.LogWarning($"[NetworkPlayerMovement] {name} estaba DENTRO del terreno en ({center.x:F2},{center.y:F2}) → la saco {lift:F2} u hacia arriba.");
        }

        /// <summary>
        ///  "Aparca" la rata cuando está quieta sobre el suelo: velocidad 0 y
        ///  gravedad 0, para que no resbale por las cuestas (con la fricción
        ///  por defecto, en pendientes de ~25° o más se deslizaba sola, y al
        ///  aterrizar de un salto en cuesta seguía bajando sin parar).
        ///
        ///  Se suelta (gravedad normal) en cuanto: hay input de andar, la
        ///  velocidad sube (salto, empujón), entra en vuelo por knockback o
        ///  deja de tocar suelo (p. ej. le vuelan el terreno de debajo).
        ///
        ///  Usamos los CONTACTOS reales del Rigidbody (no el groundCheck por
        ///  radio) para no aparcarla flotando a unos milímetros del suelo.
        /// </summary>
        private void UpdateParking(bool hasMoveInput)
        {
            if (defaultGravityScale < 0f) defaultGravityScale = rb.gravityScale;

            bool shouldPark = holdOnSlopes
                              && !hasMoveInput
                              && !WindBlown   // 0.50: diminuta, el viento se la lleva
                              && !InKnockbackFlight
                              && rb.linearVelocity.sqrMagnitude < parkMaxSpeed * parkMaxSpeed
                              && HasFootContact();

            if (shouldPark)
            {
                if (!parked)
                {
                    parked = true;
                    rb.gravityScale = 0f;
                }
                rb.linearVelocity = Vector2.zero;
                rb.linearDamping = 0f;
            }
            else if (parked)
            {
                parked = false;
                rb.gravityScale = defaultGravityScale;
            }
            // 0.42: aparcada y sin controlar (turno ajeno) → clavada: chocan con ella pero no la arrastran.
            SetPinned(parked && !CanControl() && !Lured);
        }

        /// <summary>
        ///  SUBIR ESCALONES: si al andar hay una pared justo delante de los
        ///  PIES pero no a la altura de un escalón, es un bordillo bajo → damos
        ///  un saltito vertical para subirlo. Dos rayos cortos hacia delante:
        ///  uno a ras de suelo y otro a <see cref="stepHeight"/> por encima.
        /// </summary>
        private void TryStepUp(float dir)
        {
            if (Time.time < nextStepTime) return;
            if (rb.linearVelocity.y > stepUpVelocity * 0.8f) return;   // ya está saltando (subir una cuesta andando no cuenta)
            if (!HasFootContact()) return;                      // solo apoyada en el suelo

            var col = GetComponent<Collider2D>();
            if (col == null) return;
            Bounds b = col.bounds;
            float frontX = dir > 0f ? b.max.x : b.min.x;
            const float probe = 0.07f;

            bool lowBlocked = WallAhead(new Vector2(frontX - dir * 0.01f, b.min.y + 0.04f), dir, probe);
            if (!lowBlocked) return;
            bool highBlocked = WallAhead(new Vector2(frontX - dir * 0.01f, b.min.y + stepHeight), dir, probe);
            if (highBlocked) return;                            // es una pared de verdad, no un escalón

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, stepUpVelocity);
            nextStepTime = Time.time + 0.18f;
        }

        /// <summary>
        ///  0.84 — CUESTA QUE HAY DELANTE, leída en los píxeles del terreno.
        ///  Mira la altura del suelo en varios puntos por delante de los pies y
        ///  devuelve la pendiente (subida / avance) que hace falta para pasar
        ///  por encima de todos. Los bultitos de 1-2 píxeles casi no cuentan;
        ///  una pared de verdad (más de ~62°) devuelve false y se salta.
        /// </summary>
        private bool TrySlopeAhead(float dir, out float slope)
        {
            slope = 0f;
            var col = GetComponent<Collider2D>();
            if (col == null) return false;
            Bounds b = col.bounds;
            float size = Mathf.Max(0.5f, b.size.x / 0.29f);   // una rata enorme mira más lejos (y sube bultos mayores)
            float feet = b.min.y, front = dir > 0f ? b.max.x : b.min.x;
            float up = float.MinValue, sum = 0f;
            int n = 0;
            for (int i = 1; i <= 4; i++)
            {
                float d = 0.08f * i * size;
                float? y = GroundTop(front + dir * d, feet + 0.62f * size, feet - 0.5f * size);
                if (y == null) { if (n == 0) return false; break; }   // pared alta o hueco
                float s = (y.Value - feet) / (d + 0.1f * size);
                up = Mathf.Max(up, s);
                sum += s;
                n++;
            }
            // Cuesta arriba manda el punto más alto; cuesta abajo, la media (para no despegarse).
            slope = up > 0.12f ? up : sum / n;
            if (slope > 1.9f || slope < -1.6f) return false;
            // Sitio para la cabeza al subir
            return slope < 0.3f || !Ratms.World.DestructibleTerrain.IsSolidAtWorld(new Vector2(front + dir * 0.04f, b.max.y + 0.06f));
        }

        /// <summary>Altura del suelo en una columna, entre dos alturas (null = empieza dentro de tierra, o no hay suelo).</summary>
        private static float? GroundTop(float x, float from, float to)
        {
            const float px = 1f / 32f;
            if (Ratms.World.DestructibleTerrain.IsSolidAtWorld(new Vector2(x, from))) return null;
            for (float y = from - px; y >= to; y -= px)
                if (Ratms.World.DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y))) return y + px * 0.5f;
            return null;
        }

        private static PhysicsMaterial2D slipperyMat;
        private PhysicsMaterial2D groundMat;
        private bool slippery, groundMatCached;

        /// <summary>Quita (o devuelve) el rozamiento del cuerpo de la rata.</summary>
        private void SetSlippery(bool on)
        {
            if (on == slippery) return;
            var col = GetComponent<Collider2D>();
            if (col == null) return;
            if (!groundMatCached) { groundMat = col.sharedMaterial; groundMatCached = true; }
            if (slipperyMat == null) slipperyMat = new PhysicsMaterial2D("RataEnElAire") { friction = 0f, bounciness = 0f };
            col.sharedMaterial = on ? slipperyMat : groundMat;
            slippery = on;
        }

        /// <summary>¿Pegada a una pared por ese lado (a la altura de los pies o del cuerpo)?</summary>
        private bool TouchingWall(float dir)
        {
            var col = GetComponent<Collider2D>();
            if (col == null) return false;
            Bounds b = col.bounds;
            float frontX = (dir > 0f ? b.max.x : b.min.x) - dir * 0.01f;
            return WallAhead(new Vector2(frontX, b.min.y + 0.06f), dir, 0.06f)
                || WallAhead(new Vector2(frontX, b.center.y), dir, 0.06f);
        }

        // ==================================================================
        // 0.42 — LAS RATAS CHOCAN, PERO LA QUE ESTÁ QUIETA NO SE DEJA EMPUJAR
        // ==================================================================
        // En la 0.41 se atravesaban (como en Worms) y no gustó: se quieren
        // chocar. Lo que molestaba era que la del turno, al andar contra otra,
        // la arrastraba "sin querer" (por un barranco, al agua...). Ahora la
        // rata APARCADA que no está controlando (turno ajeno, o ya ha disparado)
        // se CLAVA en su sitio (FreezeAll): chocas con ella, te para, puedes
        // subirte encima, pero no la mueves. En cuanto algo la empuja de
        // verdad (explosión, bate, agua...), le vuelan el suelo, le toca el
        // turno o el queso la atrae, se suelta (ver Unpark) y vuelve a caer
        // y a volar como siempre. Solo el dueño simula su física, así que
        // solo él la clava.
        private bool pinned;
        private RigidbodyConstraints2D unpinnedConstraints = RigidbodyConstraints2D.FreezeRotation;

        /// <summary>¿Está clavada en su sitio (quieta, sin el turno)?</summary>
        public bool IsPinned => pinned;

        private void SetPinned(bool on)
        {
            if (rb == null || pinned == on) return;
            if (on) unpinnedConstraints = rb.constraints;
            pinned = on;
            rb.constraints = on ? RigidbodyConstraints2D.FreezeAll : unpinnedConstraints;
            if (!on) rb.WakeUp();
        }

        /// <summary>Suelta el aparcado (gravedad normal) y el clavado.</summary>
        private void Unpark()
        {
            SetPinned(false);
            if (parked && rb != null)
            {
                parked = false;
                rb.gravityScale = defaultGravityScale >= 0f ? defaultGravityScale : 1f;
            }
        }

        /// <summary>¿Hay una superficie casi vertical (no una cuesta suave) delante, que no sea de esta rata?</summary>
        private bool WallAhead(Vector2 origin, float dir, float dist)
        {
#pragma warning disable CS0618
            int n = Physics2D.RaycastNonAlloc(origin, new Vector2(dir, 0f), stepHits, dist);
#pragma warning restore CS0618
            for (int i = 0; i < n; i++)
            {
                var c = stepHits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (c.transform == transform || c.transform.IsChildOf(transform)) continue;
                if (Mathf.Abs(stepHits[i].normal.x) > 0.6f) return true;   // pared/escalón, no rampa
            }
            return false;
        }

        /// <summary>
        ///  Normal del suelo que toca ahora mismo, eligiendo la del contacto que
        ///  más se OPONE al avance (la cuesta de delante, no la de detrás: en
        ///  una "V" la media salía casi horizontal y la rata se clavaba).
        /// </summary>
        private bool TryGetGroundNormal(float dir, out Vector2 normal)
        {
            normal = Vector2.zero;
            float best = float.MaxValue;
            int n = rb.GetContacts(footContacts);
            for (int i = 0; i < n; i++)
            {
                var c = footContacts[i];
                if (c.collider == null || c.collider.isTrigger) continue;
                if (c.normal.y < footNormalMinY) continue;
                float against = c.normal.x * dir;   // más negativo = cuesta arriba delante
                if (against < best) { best = against; normal = c.normal; }
            }
            return best < float.MaxValue;
        }

        /// <summary>¿Está tocando físicamente algo que hace de suelo (normal hacia arriba)?</summary>
        private bool HasFootContact()
        {
            int n = rb.GetContacts(footContacts);
            for (int i = 0; i < n; i++)
                if (footContacts[i].normal.y >= footNormalMinY) return true;
            return false;
        }

        /// <summary>
        ///  Lo llama <see cref="NetworkHealth.ApplyKnockbackClientRpc"/> justo
        ///  después de aplicar el impulso. Activa una ventana en la que la rata
        ///  "vuela libre" (sin fricción aérea ni tope de velocidad).
        /// </summary>
        public void BeginKnockbackFlight(float seconds)
        {
            PinnedHit();   // 0.99.22
            knockbackFlightUntil = Time.time + Mathf.Max(0.05f, seconds);
            // Si estaba aparcada, la soltamos YA (gravedad normal) para que
            // el empujón la lance en parábola desde el primer paso de física.
            Unpark();
        }

        /// <summary>
        ///  LateUpdate se ejecuta DESPUÉS del Animator. Reaplicamos el flip y
        ///  el ángulo de apuntado aquí para que no los pise ninguna animación.
        /// </summary>
        // Ángulo que se PINTA. En el dueño es el real; en los demás clientes
        // lo seguimos con suavidad (la red manda el ángulo a saltos y el
        // arma temblaba).
        private float shownAim;

        private RatAppearance appearance;

        private void LateUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: NetworkPlayerMovement.LateUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            PoolSplashTick();   // 0.99.3
            ApplyFlipVisual(facingRight.Value);
            // LA MANO DE VERDAD: el weaponHolder era la mano del rig antiguo y
            // las armas flotaban delante de la rata nueva. Ahora lo llevamos a
            // la pata delantera del dibujo (cambia con la anatomía y a rastras).
            // Todo lo que cuelga de él (bazuca, granada, Firepoint) y todo lo
            // que usa HandPosition (escopeta, bate, dinamita...) le sigue.
            if (weaponHolder != null)
            {
                if (appearance == null) appearance = GetComponent<RatAppearance>();
                if (appearance != null && appearance.TryGetHand(out Vector3 hand))
                    weaponHolder.position = new Vector3(hand.x, hand.y, weaponHolder.position.z);
            }
            shownAim = IsOwner ? aimAngle.Value
                               : Mathf.LerpAngle(shownAim, aimAngle.Value, 1f - Mathf.Exp(-18f * Time.deltaTime));
            ApplyAimRotation(shownAim + AimWobble() + ChaosAimSway(), facingRight.Value);
            JetLateUpdate();   // 0.84
            StatusLateUpdate();   // 0.50: globo, pegamento, carrito... (lo ven todos)
        }

        /// <summary>
        ///  Temblor de la puntería (manca o tuerta). Va en el dibujo del arma
        ///  y por tanto también en el disparo: apuntas a lo que ves temblar.
        /// </summary>
        private float AimWobble()
        {
            if (health == null) return 0f;
            float w = health.AimWobbleDeg;
            if (w <= 0f) return 0f;
            float t = Time.time;
            return Mathf.Sin(t * 2.1f) * w + Mathf.Sin(t * 5.3f + 1f) * w * 0.35f;
        }

        // ==================================================================
        // FLIP
        // ==================================================================
        private void OnFacingChanged(bool oldValue, bool newValue)
        {
            ApplyFlipVisual(newValue);
            // El lado ha cambiado → el signo visual del ángulo también, así que
            // repintamos el apuntado inmediatamente para no esperar al LateUpdate.
            ApplyAimRotation(aimAngle.Value, newValue);
        }

        /// <summary>
        ///  Quién mueve la física de esta rata.
        ///  · DUEÑO: Rigidbody2D dinámico (gravedad, saltos, empujones), con
        ///    Interpolate y colisión Continuous.
        ///  · RESTO de PCs: KINEMATIC. Aquí la rata la coloca el NetworkTransform;
        ///    si la dejásemos dinámica, la física local la haría caer a la vez que
        ///    la red la recoloca, y el collider (donde se pinta el cuerpo) y el
        ///    transform (donde va el arma) acababan cada uno por su lado: la rata
        ///    rival se veía "glicheada", con el arma flotando lejos. Kinematic
        ///    sigue chocando con misiles y granadas, pero no cae ni resbala.
        /// </summary>
        private void ApplyAuthorityPhysics()
        {
            if (rb == null) return;
            // (Solo si cambia: reasignar el tipo recrea el cuerpo físico y, justo
            // al aparecer, puede leer una posición vieja.)
            if (IsOwner)
            {
                if (rb.bodyType != RigidbodyType2D.Dynamic) rb.bodyType = RigidbodyType2D.Dynamic;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }
            else
            {
                SetPinned(false);
                if (rb.bodyType != RigidbodyType2D.Kinematic) rb.bodyType = RigidbodyType2D.Kinematic;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.interpolation = RigidbodyInterpolation2D.None;
            }
        }

        public override void OnGainedOwnership() { base.OnGainedOwnership(); ApplyAuthorityPhysics(); }
        public override void OnLostOwnership() { base.OnLostOwnership(); ApplyAuthorityPhysics(); }

        private void ApplyFlipVisual(bool right)
        {
            // Estrategia: root SIEMPRE con escala positiva (no pisamos la escala
            // que NetworkTransform sincroniza, y evitamos efectos raros en
            // Rigidbody2D/Colliders). En su lugar:
            //   1) El cuerpo se flipea con bodySprite.flipX.
            //   2) El weaponHolder se flipea con su PROPIA escala local, así
            //      el lanzamisiles mira al mismo lado que la rata.
            //   3) La posición local del weaponHolder se refleja en X, para
            //      que el arma no aparezca "cruzando" el cuerpo al girarse.
            Vector3 rs = transform.localScale;
            rs.x = Mathf.Abs(rs.x);
            transform.localScale = rs;

            // 1) Cuerpo: flipX en TODOS los sprites que NO cuelgan del weaponHolder.
            //    Así no depende de que la referencia "bodySprite" del inspector
            //    apunte al sprite correcto (a veces queda rota al heredar del
            //    source prefab).
            if (allSprites != null)
            {
                foreach (var sr in allSprites)
                    if (sr != null) sr.flipX = !right;
            }

            // Seguridad: también el bodySprite explícito, por si apunta a uno
            // no incluido en allSprites (p.ej. si quedó fuera del filtro).
            if (bodySprite != null)
                bodySprite.flipX = !right;

            // 2) Weapon holder: escala local en X según lado
            if (weaponHolder != null)
            {
                Vector3 ws = weaponHolder.localScale;
                float absX = Mathf.Abs(ws.x);
                ws.x = right ? absX : -absX;
                weaponHolder.localScale = ws;

                // 3) Posición local reflejada para que no quede "detrás" del cuerpo
                if (weaponHolderPosCached)
                {
                    Vector3 p = weaponHolderDefaultPos;
                    p.x = right ? Mathf.Abs(p.x) : -Mathf.Abs(p.x);
                    weaponHolder.localPosition = p;
                }
            }
        }

        // ==================================================================
        // DIRECCIÓN DE DISPARO / TRAYECTORIA
        // ==================================================================
        /// <summary>
        ///  Dirección "forward" del weaponHolder en world space, TENIENDO EN
        ///  CUENTA la escala local negativa (flip a la izquierda).
        ///  <see cref="Transform.right"/> ignora la escala — solo usa la
        ///  rotación — así que tras flipear scale.x=-1 devolvería el vector
        ///  hacia la derecha, incorrecto. Con localToWorldMatrix sí aplicamos
        ///  rotación + escala y obtenemos el vector que realmente apunta hacia
        ///  el frente del arma flipeada.
        /// </summary>
        /// <summary>Hacia dónde apunta el arma ahora mismo (para las ayudas visuales de otras armas).</summary>
        public Vector2 WeaponForwardPublic => GetWeaponForward();

        private Vector2 GetWeaponForward()
        {
            if (weaponHolder == null) return Vector2.right;
            Vector3 v = weaponHolder.localToWorldMatrix.MultiplyVector(Vector3.right);
            Vector2 r = new Vector2(v.x, v.y);
            if (r.sqrMagnitude < 0.0001f) return Vector2.right;
            return r.normalized;
        }

        // ==================================================================
        // ANIMACIÓN
        // ==================================================================
        private void OnSpeedChanged(float oldValue, float newValue)
        {
            ApplyAnimationSpeed(newValue);
        }

        private void ApplyAnimationSpeed(float speed)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
                animator.SetFloat(speedHash, speed);
        }

        // ==================================================================
        // GROUND CHECK
        // ==================================================================
        /// <summary>
        ///  ¿La rata está pegada a algo que cuenta como suelo?
        ///  Ver comentarios en Update() para la lógica completa.
        /// </summary>
        /// <summary>
        ///  ¿La rata está pegada a algo que cuenta como suelo?
        ///
        ///  Implementación a prueba de balas con DOS estrategias en cascada:
        ///   1) OverlapCircle desde groundCheck (preferido, lo que había antes).
        ///   2) Raycast hacia abajo desde la base del propio collider de la rata
        ///      (FALLBACK). No depende de groundMask ni del groundCheck Transform.
        ///      Acepta cualquier collider que no cuelgue de la rata.
        ///
        ///  Razón del fallback: si el groundMask no incluye la layer del
        ///  terreno procedural, o el groundCheck Transform no está colocado
        ///  exactamente en los pies, el OverlapCircle devuelve "nada" y la
        ///  rata cree que está volando. El raycast es independiente y
        ///  rescata el detect.
        /// </summary>
        private bool IsGrounded()
        {
            // Si va subiendo claramente, no es suelo (anti salto infinito).
            if (rb != null && rb.linearVelocity.y > groundCheckMaxRiseVy) return false;

            // ---------- Estrategia 1: OverlapCircle desde groundCheck ----------
            // Auto-resolución por si el prefab no tiene el groundCheck arrastrado.
            if (groundCheck == null)
            {
                var found = transform.Find("groundcheck");
                if (found == null) found = transform.Find("GroundCheck");
                if (found == null) found = transform.Find("groundCheck");
                if (found != null) groundCheck = found;
            }

            if (groundCheck != null)
            {
                // BULLETPROOF: ignoramos el groundMask del Inspector y miramos
                // TODAS las layers. El filtro de self más abajo descarta los
                // colliders de la propia rata. Así da igual en qué layer esté
                // el terreno procedural — siempre lo detectamos.
                int maskValue = ~0;

                // Unity 6 marcó esta API como deprecated pero funciona perfectamente
                // y hacer el cambio a la nueva (que usa List<T> gestionada) implicaría
                // allocations extra en cada frame. Suprimimos el warning.
#pragma warning disable CS0618
                int count = Physics2D.OverlapCircleNonAlloc(
                    groundCheck.position, groundRadius, groundHits, maskValue);
#pragma warning restore CS0618

                for (int i = 0; i < count; i++)
                {
                    var c = groundHits[i];
                    if (c == null) continue;
                    if (c.transform == transform) continue;
                    if (c.transform.IsChildOf(transform)) continue;
                    if (groundCheckIgnoreTags != null && groundCheckIgnoreTags.Length > 0)
                    {
                        bool ignored = false;
                        foreach (var tag in groundCheckIgnoreTags)
                            if (!string.IsNullOrEmpty(tag) && c.CompareTag(tag)) { ignored = true; break; }
                        if (ignored) continue;
                    }
                    return true;
                }
            }

            // ---------- Estrategia 2 (FALLBACK): raycast hacia abajo ----------
            // Salimos desde justo por encima de la base del collider de la rata
            // (o de su transform si no tiene). Cualquier collider que no sea
            // suyo cuenta como suelo. No usamos máscara: queremos máxima fiabilidad.
            Vector2 origin;
            float startInside = 0.05f; // 5 cm por encima de la base, para no salir DENTRO del suelo si está hundida
            var selfCol = GetComponent<Collider2D>();
            if (selfCol != null)
            {
                Bounds b = selfCol.bounds;
                origin = new Vector2(b.center.x, b.min.y + startInside);
            }
            else
            {
                origin = (Vector2)transform.position + Vector2.up * startInside;
            }

#pragma warning disable CS0618
            int rayCount = Physics2D.RaycastNonAlloc(origin, Vector2.down, groundRayHits, groundRaycastDistance);
#pragma warning restore CS0618
            for (int i = 0; i < rayCount; i++)
            {
                var c = groundRayHits[i].collider;
                if (c == null) continue;
                if (c.transform == transform) continue;
                if (c.transform.IsChildOf(transform)) continue;
                return true;
            }

            return false;
        }

        // ==================================================================
        // ASISTENCIA DE CUESTAS — redondeo de esquinas del BoxCollider2D
        // ==================================================================
        /// <summary>
        ///  Pone un edgeRadius en el BoxCollider2D de la rata. Esto convierte
        ///  las esquinas duras en curvas, evitando que la rata se enganche
        ///  con los micro-vértices del polígono del terreno procedural.
        ///
        ///  Aplica también una pequeña reducción al tamaño del box para
        ///  COMPENSAR el grosor que añade el edgeRadius — así la rata
        ///  conserva las mismas dimensiones efectivas y no flota encima
        ///  del suelo. (Unity infla la caja por edgeRadius en cada lado.)
        /// </summary>
        private void ApplyColliderEdgeRadius()
        {
            if (colliderEdgeRadius <= 0f) return;

            var box = GetComponent<BoxCollider2D>();
            if (box == null) return;

            // Si ya tiene un edgeRadius (porque ya lo aplicamos antes en
            // este ciclo de vida), no hacemos nada para no encoger el box
            // dos veces y quedarnos con un collider minúsculo.
            if (box.edgeRadius > 0.001f) return;

            float r = colliderEdgeRadius;
            // Encogemos el size original por 2*r (uno por cada lado) para
            // que el collider efectivo (size + 2r de halo) coincida con el
            // size original. min size 0.05 para no degenerarlo si la box
            // era muy pequeña.
            Vector2 newSize = box.size - new Vector2(r * 2f, r * 2f);
            newSize.x = Mathf.Max(0.05f, newSize.x);
            newSize.y = Mathf.Max(0.05f, newSize.y);
            box.size = newSize;
            box.edgeRadius = r;
        }

        private Vector2 hitboxBaseSize, hitboxBaseOffset;
        private float hitboxBaseEdge;
        private bool hitboxBaseKnown;

        /// <summary>
        ///  0.30 — TAMAÑO DEL CUERPO: escala el colisionador según el cuerpo
        ///  (<see cref="RatLook.BodyStats.hitW"/>/<c>hitH</c>) dejando los PIES
        ///  donde estaban. Así a la gigante le aciertan más los disparos y las
        ///  explosiones, y a la enana cuesta darle. Se calcula siempre desde el
        ///  tamaño original (se puede llamar varias veces).
        /// </summary>
        private void ApplyBodyHitbox()
        {
            var box = GetComponent<BoxCollider2D>();
            if (box == null) return;
            if (!hitboxBaseKnown) { hitboxBaseSize = box.size; hitboxBaseOffset = box.offset; hitboxBaseEdge = box.edgeRadius; hitboxBaseKnown = true; }
            var b = Body;
            float w = b.hitW > 0f ? b.hitW : 1f, h = b.hitH > 0f ? b.hitH : 1f;
            // El tamaño "de verdad" incluye el halo del edgeRadius; escalamos el total.
            float r = hitboxBaseEdge;
            Vector2 full = hitboxBaseSize + new Vector2(r * 2f, r * 2f);
            Vector2 scaled = new Vector2(full.x * w, full.y * h);
            // En las pequeñas el redondeo de esquinas se come la caja: lo encogemos con ella.
            float r2 = Mathf.Min(r, Mathf.Min(scaled.x, scaled.y) * 0.3f);
            box.edgeRadius = r2;
            box.size = new Vector2(Mathf.Max(0.02f, scaled.x - r2 * 2f), Mathf.Max(0.02f, scaled.y - r2 * 2f));
            // pies quietos: el fondo de la caja no se mueve
            box.offset = new Vector2(hitboxBaseOffset.x, hitboxBaseOffset.y + (scaled.y - full.y) * 0.5f);
        }

        /// <summary>
        ///  Baja el collider (y el groundCheck) <see cref="colliderDropToFeet"/>
        ///  para que la rata se APOYE con las patas del dibujo y no con un
        ///  punto más alto. Solo una vez por rata.
        /// </summary>
        private void AlignColliderWithFeet()
        {
            if (feetAligned || Mathf.Abs(colliderDropToFeet) < 0.0001f) return;
            var box = GetComponent<BoxCollider2D>();
            if (box == null) return;

            float sy = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
            box.offset -= new Vector2(0f, colliderDropToFeet / sy);

            // Más alto hacia arriba (el fondo no se mueve): que la cabeza también reciba.
            if (colliderExtraHeight > 0f)
            {
                float extra = colliderExtraHeight / sy;
                box.size += new Vector2(0f, extra);
                box.offset += new Vector2(0f, extra * 0.5f);
            }

            if (groundCheck == null)
            {
                var found = transform.Find("groundcheck") ?? transform.Find("GroundCheck") ?? transform.Find("groundCheck");
                if (found != null) groundCheck = found;
            }
            if (groundCheck != null)
                groundCheck.position -= new Vector3(0f, colliderDropToFeet, 0f);

            feetAligned = true;
        }

        // ==================================================================
        // GIZMOS (útil para ver el groundCheck en el Editor)
        // ==================================================================
        private void OnDrawGizmosSelected()
        {
            if (groundCheck != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(groundCheck.position, groundRadius);
            }
        }
    }
}
