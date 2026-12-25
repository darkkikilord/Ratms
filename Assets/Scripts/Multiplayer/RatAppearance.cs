using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  ASPECTO DE LA RATA — dibujo y animación pixel-art generados por código.
    ///
    ///  Cada rata se construye POR PIEZAS a partir de su <see cref="RatLook"/>
    ///  (anatomía, pelaje, cola, brazo, pata, orejas, ojo, casco, boca,
    ///  marcas). Todas siguen el mismo patrón visual:
    ///   · Escala de píxel del terreno (32 px por unidad), contorno oscuro de
    ///     1 px y luz desde arriba-izquierda (tonos claro/medio/oscuro).
    ///   · El EQUIPO se reconoce por la BUFANDA y el detalle del casco, en
    ///     el color del equipo.
    ///   · Animaciones: respirar, parpadear, andar (4 fotogramas), en el aire
    ///     y mueca de dolor al recibir un golpe.
    ///
    ///  NetworkPlayerMovement lo añade solo al aparecer la rata. El estado
    ///  (quieta/andando/en el aire) se deduce del MOVIMIENTO del transform,
    ///  así funciona igual en el dueño y en los demás clientes.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public partial class RatAppearance : MonoBehaviour
    {
        private static readonly Color32[] TeamColors =
        {
            new Color32(214, 58, 58, 255),    // rojo
            new Color32(60, 118, 226, 255),   // azul
            new Color32(66, 176, 86, 255),    // verde
            new Color32(232, 196, 58, 255),   // amarillo
            // 0.31: hasta 10 equipos
            new Color32(240, 132, 36, 255),   // naranja
            new Color32(146, 82, 206, 255),   // morado
            new Color32(238, 112, 178, 255),  // rosa
            new Color32(72, 206, 220, 255),   // celeste
            new Color32(236, 236, 228, 255),  // blanco
            new Color32(132, 86, 50, 255),    // marrón
        };
        private static readonly Color32 DummyColor = new Color32(120, 128, 96, 255);   // caqui (diana)

        // 0.99.9: el dibujo sube de 32 a 48 píxeles SIN cambiar de medidas. Las anatomías,
        // la ropa y los 421 objetos siguen hablando en la rejilla de siempre (U = 32) y las
        // funciones de dibujo (Set, Ellipse, Rect, Dome) lo pasan al lienzo de S = 48.
        private const int U = 32;              // rejilla en la que se diseña
        private const int S0 = 48;             // píxeles reales de una rata normal
        private const float K = S0 / (float)U; // 1,5
        // 1.0: el lienzo por dentro es MÁS GRANDE (cuellos largos, alas, cadenas...). La rata de
        // siempre ocupa la ventana de S0 × S0 que empieza en (OX, OY) y su dibujo se recorta ahí:
        // sale idéntico. Solo las que llevan algo grande (wide) pintan fuera, y su recorte crece.
        private const int S = 112, OX = (S - S0) / 2, OY = 4;
        private static bool wide;              // ¿la que se está dibujando puede salirse de la ventana?
        private const float PPU = 48f;         // píxeles reales por unidad (ocupa lo mismo que antes)
        private const float PivotX = 14.5f;    // centro del cuerpo
        private const float PivotY = 1f;       // fila de los pies (debajo queda el contorno)

        private enum Frame { Idle0, Idle1, Blink, Walk0, Walk1, Walk2, Walk3, Air, Hurt, Idle2, Idle3, Idle4, Idle5, Air1, Count }   // los cinco últimos, solo para las que llevan algo que se mueve
        private static readonly Dictionary<(ulong, int, int, long, ulong, ulong), FrameSet> cache = new();

        private NetworkPlayerMovement movement;
        private SpriteRenderer originalBody;
        private SpriteRenderer sr;
        private Collider2D col;
        private BoxCollider2D box;
        private FrameSet frames;   // 1.0: se dibujan cuando hacen falta

        private Vector3 lastPos;
        private float vx, vy, airTime, animTime, nextBlink, blinkUntil;

        /// <summary>Color del equipo (bufanda y casco).</summary>
        public Color32 Team { get; private set; }

        /// <summary>Aspecto de esta rata.</summary>
        public RatLook Look { get; private set; }

        /// <summary>0.41: el SpriteRenderer que dibuja la rata (DeathBomb copia su último fotograma).</summary>
        public SpriteRenderer BodyRenderer => sr;

        private float flashUntil;
        private NetworkHealth health;
        private int wound;

        // SALPICADURAS: sangre de OTRAS ratas (reventadas o heridas al lado).
        // 0..3, se queda toda la partida (en la trinchera no hay lavanderia).
        private int splat;
        private float dripUntil, nextSplatDrip;

        // MUTILACIONES (NetworkHealth.Injuries): patas/brazos arrancados,
        // ojo vendado, prótesis. Cambian el dibujo (y sin patas, se arrastra).
        private RatMarks inj;   // 1.0: y las partes de otras cosidas y lo que lleva clavado
        private float nextCrawlDrip;

        private int artVersion = -1;
        private bool lively;
        private static readonly Frame[] IdleOrder = { Frame.Idle0, Frame.Idle2, Frame.Idle3, Frame.Idle1, Frame.Idle4, Frame.Idle5 };
        private void Redraw() => frames = GetFrames(LookNow.Pack(), Team, wound, splat, inj, StyleNow, armed);

        /// <summary>0.99: estilo (objetos de personalización) de esta rata.</summary>
        public RatStyle Style { get; private set; } = RatStyle.None;

        /// <summary>0.99: cambia el estilo (llega por red) y se vuelve a dibujar.</summary>
        /// <summary>1.0: cambia de aspecto entero (lo usan las pruebas).</summary>
        public void SetLook(ulong code, RatStyle st) { Look = RatLook.Unpack(code); SetStyle(st); }
        public void SetStyle(RatStyle st) { Style = st; lively = Lively(st); Redraw(); }

        /// <summary>Cuánta sangre ajena lleva encima (0-3).</summary>
        public int Splat => splat;
        public int WoundLevel => wound;

        /// <summary>
        ///  Mancha a esta rata con sangre ajena (<paramref name="levels"/>
        ///  niveles más, hasta 3) y la deja goteando unos segundos.
        ///  Solo visual y local: cada cliente lo calcula igual a partir del
        ///  mismo golpe/muerte, así que no gasta red.
        /// </summary>
        public void Splatter(int levels)
        {
            if (!Fx.GoreOn || levels <= 0 || frames == null) return;
            int s = Mathf.Clamp(splat + levels, 0, 3);
            dripUntil = Time.time + 2.5f + levels;
            if (s == splat) return;
            splat = s;
            Redraw();
        }

        /// <summary>
        ///  Salpica a todas las ratas vivas a menos de <paramref name="radius"/>
        ///  de <paramref name="at"/> (menos <paramref name="except"/>): las
        ///  más cercanas se llevan más sangre y les vuelan gotas encima.
        /// </summary>
        public static void SplatterAround(Vector2 at, float radius, GameObject except, int maxLevels = 2)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Daño: salpicar vecinas");   // 0.83: prueba de rendimiento
            if (!Fx.GoreOn) return;
            foreach (var ra in FindObjectsByType<RatAppearance>(FindObjectsSortMode.None))
            {
                if (ra == null || ra.gameObject == except || ra.sr == null || !ra.isActiveAndEnabled) continue;
                Vector2 c = ra.sr.bounds.center;
                float d = Vector2.Distance(at, c);
                if (d > radius) continue;
                int lv = d < radius * 0.45f ? maxLevels : Mathf.Max(1, maxLevels - 1);
                ra.Splatter(lv);
                Fx.BloodToward(at, c, lv * 7);
            }
        }

        /// <summary>Al recibir un golpe: parpadeo rojo, mueca y "aplastón" un instante.</summary>
        public void HitFlash() => flashUntil = Time.time + 0.32f;

        private float flipStart = -10f;
        private const float FlipSeconds = 0.45f;

        /// <summary>Voltereta hacia atrás (el salto doble): el dibujo da una vuelta entera.</summary>
        public void Backflip() => flipStart = Time.time;

        /// <summary>0.37: gestos de los emotes (<see cref="ChatSystem.Emotes"/>).</summary>
        public enum EmoteAnim { Cheer, Laugh, Dance, Wave, Cry, Angry, Fart, Dab, Smug, Facepalm, Cap, SixSeven, Flex, Sleep, Kitty }   // 0.50: + 4
        private EmoteAnim emoteAnim;
        private float emoteStart = -10f;
        private const float EmoteSeconds = 2.2f;

        /// <summary>La rata hace un gesto (lo llama el chat/emotes en todos los PCs).</summary>
        public void PlayEmote(EmoteAnim a)
        {
            emoteAnim = a;
            emoteStart = Time.time;
            if (a == EmoteAnim.Cheer || a == EmoteAnim.Wave || a == EmoteAnim.Dance || a == EmoteAnim.Cap) stretchVel += 3.6f;   // saltito
            if (a == EmoteAnim.Fart) stretchVel -= 3f;                                                     // se encoge
        }

        /// <summary>
        ///  Aplica el gesto encima de la animación normal (solo dibujo: no toca
        ///  la física, así se ve igual en todos los PCs).
        /// </summary>
        private void ApplyEmote()
        {
            float t = Time.time - emoteStart;
            float len = emoteAnim == EmoteAnim.Dance ? DanceTunes.Seconds : EmoteSeconds;   // 0.39: baila toda la canción
            if (t < 0f || t > len || sr == null) return;
            float fade = Mathf.Clamp01((len - t) / 0.3f);
            float dir = movement.FacingRight ? 1f : -1f;
            var tr = sr.transform;
            Vector3 pos = tr.position, scale = tr.localScale;
            float rot = 0f;
            switch (emoteAnim)
            {
                case EmoteAnim.Cheer:   // botes de alegría
                    pos.y += Mathf.Abs(Mathf.Sin(t * 9f)) * 0.18f * fade;
                    rot = Mathf.Sin(t * 9f) * 6f * fade;
                    break;
                case EmoteAnim.Laugh:   // se parte de risa: tiembla y se dobla
                    pos.x += Mathf.Sin(t * 55f) * 0.025f * fade;
                    scale.y *= 1f - 0.07f * Mathf.Abs(Mathf.Sin(t * 14f)) * fade;
                    rot = -8f * dir * fade;
                    break;
                case EmoteAnim.Dance:   // baile: mira a un lado y a otro al ritmo, con botecitos
                    sr.flipX = ((int)(t * 4f) % 2 == 0) ? !movement.FacingRight : movement.FacingRight;
                    pos.y += Mathf.Abs(Mathf.Sin(t * 4f * Mathf.PI)) * 0.12f * fade;
                    rot = Mathf.Sin(t * 8f) * 12f * fade;
                    scale.y *= 1f + 0.08f * Mathf.Sin(t * 16f) * fade;
                    break;
                case EmoteAnim.Wave:    // saludo: se balancea adelante y atrás
                    rot = Mathf.Sin(t * 12f) * 14f * fade;
                    break;
                case EmoteAnim.Cry:     // hundida, cabizbaja, sollozando
                    scale.y *= 1f - (0.08f + 0.03f * Mathf.Sin(t * 18f)) * fade;
                    rot = -10f * dir * fade;
                    break;
                case EmoteAnim.Angry:   // roja de rabia, temblando
                    pos.x += Mathf.Sin(t * 70f) * 0.03f * fade;
                    sr.color = Color.Lerp(sr.color, new Color(1f, 0.45f, 0.4f), 0.6f * fade * (0.6f + 0.4f * Mathf.Sin(t * 20f)));
                    scale *= 1f + 0.05f * fade;
                    break;
                case EmoteAnim.Dab:     // ¡DAB! se lanza de lado de golpe, aguanta la pose y vuelve
                {
                    float inT = Mathf.Clamp01((t - 0.05f) / 0.12f);
                    float outT = Mathf.Clamp01((t - 1.5f) / 0.25f);
                    float pose = inT * (1f - outT);
                    rot = 34f * dir * pose;
                    pos.x += 0.06f * dir * pose;
                    scale.y *= 1f - 0.06f * pose;
                    break;
                }
                case EmoteAnim.Smug:    // chulería: echada hacia atrás, balanceándose tranquila
                    rot = -9f * dir * fade + Mathf.Sin(t * 3f) * 2f;
                    scale.y *= 1f + 0.03f * Mathf.Sin(t * 3f) * fade;
                    break;
                case EmoteAnim.Facepalm: // mano a la cara: cabizbaja y suspirando
                    rot = 12f * dir * fade;
                    scale.y *= 1f - (0.05f + 0.02f * Mathf.Sin(t * 4f)) * fade;
                    break;
                case EmoteAnim.Cap:     // se pone la gorra y saca pecho
                    scale.y *= 1f + 0.06f * fade;
                    rot = -4f * dir * fade;
                    break;
                // 0.50
                case EmoteAnim.SixSeven:   // "6-7": balanceo de un lado a otro como sopesando con las manos
                    rot = (((int)(t * 6f)) % 2 == 0 ? 9f : -9f) * fade;
                    pos.y += (((int)(t * 6f)) % 2 == 0 ? 0.05f : 0f) * fade;
                    break;
                case EmoteAnim.Flex:       // saca bíceps: se hincha a golpes
                    scale *= 1f + 0.1f * Mathf.Abs(Mathf.Sin(t * 7f)) * fade;
                    rot = -5f * dir * fade;
                    break;
                case EmoteAnim.Sleep:      // siesta: tumbada respirando despacito
                    rot = 70f * dir * fade;
                    scale.y *= 1f + 0.05f * Mathf.Sin(t * 2.2f) * fade;
                    break;
                case EmoteAnim.Kitty:      // gatito: se hace una bola y se estira
                    scale.y *= 1f - 0.12f * Mathf.Abs(Mathf.Sin(t * 3f)) * fade;
                    scale.x *= 1f + 0.08f * Mathf.Abs(Mathf.Sin(t * 3f)) * fade;
                    rot = Mathf.Sin(t * 3f) * 6f * fade;
                    break;
                case EmoteAnim.Fart:    // aprieta... y suelta
                    float k = t < 0.35f ? t / 0.35f : Mathf.Clamp01(1f - (t - 0.35f) * 3f);
                    scale.y *= 1f - 0.15f * k;
                    scale.x *= 1f + 0.12f * k;
                    pos.x += t > 0.35f && t < 0.9f ? Mathf.Sin(t * 80f) * 0.02f : 0f;
                    break;
            }
            tr.position = pos;
            tr.localScale = scale;
            if (Mathf.Abs(rot) > 0.01f) tr.rotation = Quaternion.Euler(0f, 0f, tr.rotation.eulerAngles.z + rot);
        }

        /// <summary>
        ///  Punto de la MANO de esta rata en el mundo (donde agarra las armas),
        ///  calculado con SU anatomía: la flaca la tiene más alta, la topo casi
        ///  en el suelo... Antes las armas iban a la mano del rig antiguo y
        ///  flotaban delante de la rata. Se puede llamar en cualquier momento
        ///  (no depende de que este LateUpdate haya corrido).
        /// </summary>
        public bool TryGetHand(out Vector3 world)
        {
            world = default;
            if (movement == null || box == null || !box.enabled) return false;
            var a = BodyOf(Look, Style);
            bool crawl = health != null && health.Crawling;
            // Punta del brazo (la "pata" con la que agarra), un pelín hacia dentro.
            float ax = a.armX + Style.build.armLen + a.armR * 0.4f;
            float ay = a.armY;
            if (crawl) { ax = a.armX + 1f; ay = 2.4f; }   // a rastras todo va pegado al suelo
            Vector3 feet = FeetPoint();
            float side = movement.FacingRight ? 1f : -1f;
            world = new Vector3(feet.x + side * (ax - PivotX) / U, feet.y + (ay - PivotY) / U, transform.position.z);
            return true;
        }

        /// <summary>Pies del dibujo (centro del collider, abajo), desde el transform.</summary>
        private Vector3 FeetPoint()
        {
            Vector2 localBottom = box.offset - new Vector2(0f, box.size.y * 0.5f);
            Vector3 wb = transform.TransformPoint(localBottom);
            Vector3 wc = transform.TransformPoint(box.offset);
            return new Vector3(wc.x, wb.y - box.edgeRadius, transform.position.z);
        }

        /// <summary>Color de un equipo (0-9).</summary>
        public static Color32 ColorForTeam(int teamIndex) =>
            ColorForTeamIn(Ratms.UI.Accessibility.ColorBlind ? ColorBlindTeams : TeamColors, teamIndex);
        private static Color32 ColorForTeamIn(Color32[] pal, int teamIndex) => pal[Mathf.Abs(teamIndex) % pal.Length];

        /// <summary>
        ///  0.30 — paleta para DALTÓNICOS (Okabe-Ito): bermellón, azul,
        ///  morado rosado y amarillo. Se distinguen con cualquier tipo de
        ///  daltonismo (rojo y verde se confundían).
        /// </summary>
        private static readonly Color32[] ColorBlindTeams =
        {
            new Color32(213, 94, 0, 255),     // bermellón
            new Color32(0, 114, 178, 255),    // azul
            new Color32(204, 121, 167, 255),  // morado rosado
            new Color32(240, 228, 66, 255),   // amarillo
            // 0.31: el resto de Okabe-Ito + grises (claro/oscuro se distinguen sin color)
            new Color32(230, 159, 0, 255),    // naranja
            new Color32(0, 158, 115, 255),    // verde azulado
            new Color32(86, 180, 233, 255),   // celeste
            new Color32(245, 245, 245, 255),  // blanco
            new Color32(70, 70, 70, 255),     // gris oscuro
            new Color32(150, 150, 150, 255),  // gris
        };

        public void Init(NetworkPlayerMovement m, int teamIndex, bool isDummy, ulong lookCode)
        {
            if (!isDummy) RatVoice.Prewarm(lookCode);   // 0.83: sus voces, en segundo plano
            movement = m;
            col = m.GetComponent<Collider2D>();
            box = m.GetComponent<BoxCollider2D>();
            originalBody = m.GetComponent<SpriteRenderer>();

            var team = isDummy ? DummyColor : ColorForTeam(teamIndex);
            Team = team;
            if (lookCode == 0) lookCode = RatLook.Random(new System.Random((int)m.NetworkObjectId * 7919)).Pack();
            Look = RatLook.Unpack(lookCode);
            frames = GetFrames(lookCode, team);
            if (GetComponent<StatusBadges>() == null) gameObject.AddComponent<StatusBadges>();   // 0.29: iconos de estado

            var go = new GameObject("RatBody");
            go.transform.SetParent(transform, worldPositionStays: false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = Ratms.World.GameLights.Rat;
            if (originalBody != null)
            {
                sr.sortingLayerID = originalBody.sortingLayerID;
                sr.sortingOrder = originalBody.sortingOrder;
            }
            lastPos = transform.position;
            nextBlink = Time.time + Random.Range(2f, 4f);
            animTime = Random.Range(0f, 2f);   // que no respiren todas a la vez
        }

        /// <summary>Los 4 fotogramas de andar de un aspecto (desfile del menú principal).</summary>
        public static Sprite[] WalkFrames(ulong lookCode, Color32 team)
        {
            var f = GetFrames(lookCode, team);
            return new[] { f[(int)Frame.Walk0], f[(int)Frame.Walk1], f[(int)Frame.Walk2], f[(int)Frame.Walk3] };
        }

        /// <summary>Muestra con LESIONES (galería de la prueba). <paramref name="walkFrame"/> 0-3 = andando, -1 = quieta.</summary>
        public static Sprite PreviewInjured(ulong lookCode, Color32 team, RatMarks injuries, int walkFrame = -1, RatStyle? style = null)
        {
            var f = GetFrames(lookCode, team, 0, 0, injuries, style);
            return f[walkFrame >= 0 ? (int)Frame.Walk0 + (walkFrame % 4) : (int)Frame.Idle0];
        }

        /// <summary>Sprite de muestra (quieta) de un aspecto: para menús y pruebas.</summary>
        public static Sprite Preview(ulong lookCode, Color32 team) => GetFrames(lookCode, team)[(int)Frame.Idle0];

        /// <summary>0.99: muestra con su estilo (objetos de personalización).</summary>
        public static Sprite Preview(ulong lookCode, Color32 team, RatStyle style) => GetFrames(lookCode, team, 0, 0, 0, style)[(int)Frame.Idle0];

        /// <summary>0.99.7: un solo dibujo SUELTO (no se guarda: quien lo pide borra el sprite y su textura). Para las miniaturas.</summary>
        public static Sprite Thumb(ulong lookCode, Color32 team, RatStyle style)
        {
            var l = RatLook.Unpack(lookCode); l.art = 0;
            return Draw(Frame.Idle0, l, team, 0, 0, 0, style);
        }

        /// <summary>0.99.4: quieta (respira, respira, parpadea), para el menú principal.</summary>
        public static Sprite[] IdleFrames(ulong lookCode, Color32 team, RatStyle style)
        {
            var f = GetFrames(lookCode, team, 0, 0, 0, style);
            return new[] { f[(int)Frame.Idle0], f[(int)Frame.Idle1], f[(int)Frame.Blink] };
        }

        /// <summary>1.0: el fotograma que toca en reposo (respira, y se le mueve lo que lleve puesto).</summary>
        public static Sprite IdleNow(ulong lookCode, Color32 team, RatStyle style, float time)
        {
            var f = GetFrames(lookCode, team, 0, 0, 0, style);
            return f[(int)IdleOrder[(int)(time * 5f) % 6]];
        }

        /// <summary>0.99: los 4 fotogramas de andar, con estilo.</summary>
        public static Sprite[] WalkFrames(ulong lookCode, Color32 team, RatStyle style)
        {
            var f = GetFrames(lookCode, team, 0, 0, 0, style);
            return new[] { f[(int)Frame.Walk0], f[(int)Frame.Walk1], f[(int)Frame.Walk2], f[(int)Frame.Walk3] };
        }

        private void LateUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: RatAppearance.LateUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (sr == null || movement == null) return;
            if (originalBody != null && originalBody.enabled) originalBody.enabled = false;
            if (artVersion != CustomRatArt.Version) { artVersion = CustomRatArt.Version; if (Look.art != 0) Redraw(); }   // 0.50: ha llegado su dibujo

            // --- Velocidad a partir del movimiento real (sirve en todos los clientes) ---
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 p = transform.position;
            vx = Mathf.Lerp(vx, (p.x - lastPos.x) / dt, 0.35f);
            vy = Mathf.Lerp(vy, (p.y - lastPos.y) / dt, 0.35f);
            lastPos = p;
            airTime = Mathf.Abs(vy) > 0.9f ? airTime + dt : 0f;

            float flash = Mathf.Clamp01((flashUntil - Time.time) / 0.32f);

            // --- Fotograma ---
            Frame f;
            if (flash > 0f) f = Frame.Hurt;
            else if (airTime > 0.08f) f = (int)(Time.time * 9f) % 2 == 0 ? Frame.Air : Frame.Air1;
            else if (Mathf.Abs(vx) > 0.3f)
            {
                // La pata de palo cojea: paso más lento.
                bool crawl = health != null && health.Crawling;
                float speed = crawl ? 0.7f : Look.pegLeg || (health != null && health.LegsLost > 0) ? 0.8f : 1f;
                animTime += dt * Mathf.Lerp(7f, 12f, Mathf.Clamp01(Mathf.Abs(vx) / 2f)) * (crawl ? speed : GaitPace());   // 0.99.21: cada una a su ritmo
                f = Frame.Walk0 + ((int)animTime % 4);
            }
            else
            {
                animTime += dt * 1.6f;
                if (Time.time > nextBlink) { blinkUntil = Time.time + 0.12f; nextBlink = Time.time + Random.Range(2.2f, 4.5f); }
                f = Time.time < blinkUntil && !lively ? Frame.Blink : IdleOrder[(int)(animTime * 3f) % 6];   // 1.0: seis fotogramas (en las normales son los dos de siempre)
            }
            // Heridas: el dibujo se ensucia de sangre según la vida que le queda.
            if (health == null) health = movement.GetComponent<NetworkHealth>();
            if (health != null && health.MaxHealth > 0)
            {
                float hp = health.CurrentHealth.Value / (float)health.MaxHealth;
                int w = hp > 0.66f ? 0 : hp > 0.33f ? 1 : 2;
                if (w != wound) { wound = w; Redraw(); }
                if (!health.Marks.Equals(inj)) { inj = health.Marks; Redraw(); }
                // A rastras: deja un reguero de sangre al avanzar.
                if (health.Crawling && Mathf.Abs(vx) > 0.3f && Time.time > nextCrawlDrip)
                {
                    nextCrawlDrip = Time.time + Random.Range(0.08f, 0.18f);
                    Fx.Drip((Vector2)sr.bounds.center + new Vector2(-Mathf.Sign(vx) * 0.15f, -0.08f));
                }
            }
            // Recién salpicada: le chorrea la sangre ajena un rato.
            if (Time.time < dripUntil && Time.time > nextSplatDrip)
            {
                nextSplatDrip = Time.time + Random.Range(0.12f, 0.35f);
                Fx.Drip((Vector2)sr.bounds.center + new Vector2(Random.Range(-0.2f, 0.2f), -0.2f));
            }
            sr.sprite = FaceTick(f) ?? frames[(int)f];   // 1.0: la cara de susto, si toca
            sr.flipX = !movement.FacingRight;

            // --- Golpe: parpadeo rojo/blanco ---
            sr.color = flash > 0f && ((int)(Time.time * 28f) % 2 == 0) ? new Color(1f, 0.3f, 0.3f, 1f) : Color.white;

            // --- Posición: los PIES del dibujo sobre el fondo del collider ---
            if (col != null && col.enabled)
            {
                // Con BoxCollider2D calculamos los pies desde el TRANSFORM (no
                // desde col.bounds): los bounds solo se actualizan en el paso de
                // física, y en las ratas rivales (las mueve la red) iban un paso
                // por detrás → el dibujo se separaba del arma.
                Bounds b = col.bounds;
                float bottom;
                if (box != null)
                {
                    Vector2 localBottom = box.offset - new Vector2(0f, box.size.y * 0.5f);
                    Vector3 wb = transform.TransformPoint(localBottom);
                    Vector3 wc = transform.TransformPoint(box.offset);
                    b.center = new Vector3(wc.x, b.center.y, b.center.z);
                    bottom = wb.y - box.edgeRadius;
                }
                else bottom = b.min.y;
                sr.transform.position = new Vector3(b.center.x, bottom, transform.position.z);
                GaitTick(f >= Frame.Walk0 && f <= Frame.Walk3 && !(health != null && health.Crawling));   // 0.99.21
                sr.transform.position += Vector3.up * gaitLift;
            }
            // VOLTERETA: una vuelta entera alrededor del CENTRO del cuerpo
            // (no de los pies, o daría la vuelta como una noria).
            float ft = (Time.time - flipStart) / FlipSeconds;
            if (ft >= 0f && ft < 1f)
            {
                float ang = Mathf.SmoothStep(0f, 360f, ft) * (movement.FacingRight ? 1f : -1f);
                var rot = Quaternion.Euler(0f, 0f, ang);
                Vector3 up = new Vector3(0f, 0.4f, 0f);
                sr.transform.rotation = rot;
                sr.transform.position += up - rot * up;
            }
            else if (sr.transform.rotation != Quaternion.identity) sr.transform.rotation = Quaternion.identity;

            // --- ANIMACIÓN "DE GOMA" (0.20): estirar, aplastar, inclinar y respirar ---
            bool flipping = ft >= 0f && ft < 1f;
            float sx, sy;
            Juice(dt, f, out sx, out sy, out float tilt, flipping);
            if (!flipping && Mathf.Abs(tilt) > 0.01f)
                sr.transform.rotation = Quaternion.Euler(0f, 0f, tilt);

            Vector3 ls = transform.lossyScale;
            float squash = flash * flash;
            // 0.30: la gigante se dibuja más grande y la enana más pequeña (desde los pies).
            float vis = movement != null ? movement.Body.visual : Look.Stats.visual;   // 0.50: con el rayo encogedor/agrandador
            if (vis <= 0f) vis = 1f;
            sr.transform.localScale = new Vector3((1f + 0.22f * squash) * sx * vis / Mathf.Max(0.0001f, Mathf.Abs(ls.x)),
                                                  (1f - 0.18f * squash) * sy * vis / Mathf.Max(0.0001f, Mathf.Abs(ls.y)), 1f);
            HatTick(); WeaponFeel.PoseBody(movement, sr.transform);   // 1.0: la coz
            ApplyEmote();   // 0.37
            Gore050Tick();  // 0.50: reguero, charco y tripas
        }

        // Muelle del estirado/aplastado: 1 = normal, >1 = estirada en vertical.
        private float stretch = 1f, stretchVel;
        private bool wasAir;
        private float airPeakVy;
        private bool wasTurn;
        private float tiltNow;

        /// <summary>
        ///  Animación por escala y giro (sirve en todos los PCs: sale de la
        ///  velocidad medida, no de la física, que en los rivales es cinemática):
        ///   · al despegar se ESTIRA y al aterrizar se APLASTA (más cuanto más
        ///     fuerte cae; si cae fuerte, además levanta polvo);
        ///   · en el aire se INCLINA hacia donde va;
        ///   · andando se balancea un poco y quieta RESPIRA;
        ///   · cuando le toca el turno da un saltito de "¡firmes!".
        ///  Se escala desde los PIES (el sprite tiene el pivote abajo).
        /// </summary>
        private void Juice(float dt, Frame f, out float sx, out float sy, out float tilt, bool flipping)
        {
            bool air = f == Frame.Air || f == Frame.Air1;
            if (air && !wasAir) { stretchVel += 2.6f; airPeakVy = 0f; }                 // despegue
            if (air) airPeakVy = Mathf.Min(airPeakVy, vy);                               // la caída más rápida
            if (!air && wasAir)
            {
                float impact = Mathf.Clamp01(-airPeakVy / 12f);
                stretchVel -= 3f + 7f * impact;                                           // aterrizaje
                if (impact > 0.55f && sr != null)   // solo caídas de verdad, no cada saltito
                    Fx.Dust(new Vector2(sr.transform.position.x, sr.transform.position.y + 0.05f), Vector2.up, Mathf.RoundToInt(4 + 6 * impact));
            }
            wasAir = air;

            // ¡Firmes!: al empezar su turno
            var tm = NetworkTurnManager.Instance;
            bool turn = tm != null && !tm.InTransition.Value && tm.CurrentRatId.Value == movement.NetworkObjectId;
            if (turn && !wasTurn) stretchVel += 3.2f;
            wasTurn = turn;

            // Muelle amortiguado hacia 1
            stretchVel += (1f - stretch) * 260f * dt;
            stretchVel *= Mathf.Exp(-14f * dt);
            stretch = Mathf.Clamp(stretch + stretchVel * dt, 0.7f, 1.35f);

            float breathe = 1f;
            float sway = 0f;
            if (f == Frame.Idle0 || f == Frame.Idle1 || f == Frame.Blink || f > Frame.Hurt)
                breathe = 1f + 0.018f * Mathf.Sin(Time.time * 2.4f + movement.NetworkObjectId);
            else if (f >= Frame.Walk0 && f <= Frame.Walk3)
                sway = gaitLean != 0f ? gaitLean : 3f * Mathf.Sin(animTime * Mathf.PI * 0.5f);

            float s = stretch * breathe;
            sy = s;
            sx = 1f / Mathf.Sqrt(s);   // conserva el "volumen": si se estira, adelgaza

            // Inclinación: en el aire, según la velocidad; andando, el balanceo.
            float dir = movement.FacingRight ? 1f : -1f;
            float target = air ? Mathf.Clamp(vy * 2.2f, -14f, 14f) * dir : sway * dir;
            if (flipping) target = 0f;
            tiltNow = Mathf.Lerp(tiltNow, target, 1f - Mathf.Exp(-10f * dt));
            tilt = tiltNow;
        }

        private void OnDisable()
        {
            if (originalBody != null && sr != null) originalBody.enabled = false;
        }

        // ============================================================
        //  ANATOMÍAS
        // ============================================================
        /// <summary>Medidas de cada tipo de cuerpo (en píxeles del lienzo, pies en y≈1).</summary>
        private struct Anat
        {
            public float bx, by, brx, bry;          // cuerpo
            public float bdx, bdy, belRx, belRy;    // barriga (relativa al cuerpo)
            public float hx, hy, hrx, hry;          // cabeza
            public float snoutLen, snoutRy;         // hocico
            public int legH, backLegX, frontLegX;   // patas
            public float armX, armY, armR;          // brazo de delante
            public float tailX, tailY, tailLen;     // cola
            public bool hump, naked;
        }

        private static Anat AnatomyOf(RatLook.BodyType b) => b switch
        {
            RatLook.BodyType.Flaca => new Anat
            {
                bx = 14f, by = 11f, brx = 3.6f, bry = 6.2f, bdx = 1.5f, bdy = -1f, belRx = 1.7f, belRy = 4.2f,
                hx = 17.6f, hy = 20.2f, hrx = 4.3f, hry = 3.4f, snoutLen = 4.9f, snoutRy = 1.8f,
                legH = 5, backLegX = 11, frontLegX = 15, armX = 17.8f, armY = 12.8f, armR = 1.8f,
                tailX = 11f, tailY = 6f, tailLen = 1.1f,
            },
            RatLook.BodyType.Jorobada => new Anat
            {
                bx = 13f, by = 8.6f, brx = 6.1f, bry = 5.4f, bdx = 3f, bdy = -1.6f, belRx = 2.6f, belRy = 3.2f,
                hx = 19.8f, hy = 13.6f, hrx = 4.7f, hry = 3.9f, snoutLen = 4.1f, snoutRy = 2.0f,
                legH = 3, backLegX = 9, frontLegX = 15, armX = 19.6f, armY = 8.4f, armR = 2.1f,
                tailX = 8f, tailY = 4f, tailLen = 1f, hump = true,
            },
            RatLook.BodyType.Musculosa => new Anat
            {
                bx = 14.6f, by = 10.2f, brx = 6.5f, bry = 7.1f, bdx = 2.6f, bdy = 0.4f, belRx = 3.4f, belRy = 4.6f,
                hx = 18.6f, hy = 19.8f, hrx = 4.1f, hry = 3.5f, snoutLen = 3.4f, snoutRy = 2.0f,
                legH = 3, backLegX = 10, frontLegX = 16, armX = 20.6f, armY = 11f, armR = 2.9f,
                tailX = 9f, tailY = 4.5f, tailLen = 0.9f,
            },
            RatLook.BodyType.Topo => new Anat
            {
                bx = 13.4f, by = 6.8f, brx = 7.4f, bry = 4.6f, bdx = 1f, bdy = -1.7f, belRx = 5.2f, belRy = 2.1f,
                hx = 21f, hy = 9.4f, hrx = 4.4f, hry = 3.7f, snoutLen = 2.6f, snoutRy = 2.4f,
                legH = 2, backLegX = 9, frontLegX = 17, armX = 19.6f, armY = 5.6f, armR = 1.7f,
                tailX = 6.4f, tailY = 5f, tailLen = 0.45f, naked = true,
            },
            RatLook.BodyType.Gigante => new Anat   // 0.24: mastodonte de cloaca
            {
                bx = 13.4f, by = 10.4f, brx = 7.4f, bry = 8.0f, bdx = 2.8f, bdy = -1.2f, belRx = 3.6f, belRy = 5.2f,
                hx = 18.4f, hy = 20.4f, hrx = 5.8f, hry = 4.6f, snoutLen = 4.0f, snoutRy = 2.5f,
                legH = 3, backLegX = 9, frontLegX = 16, armX = 20.6f, armY = 11.4f, armR = 2.7f,
                tailX = 7.5f, tailY = 4.5f, tailLen = 0.85f,
            },
            RatLook.BodyType.Enana => new Anat   // ratoncillo: cuerpo chico, cabeza grande
            {
                bx = 14.2f, by = 6.6f, brx = 4.0f, bry = 4.4f, bdx = 1.6f, bdy = -0.8f, belRx = 2.0f, belRy = 2.8f,
                hx = 17.2f, hy = 12.6f, hrx = 4.6f, hry = 3.9f, snoutLen = 2.8f, snoutRy = 1.8f,
                legH = 2, backLegX = 11, frontLegX = 15, armX = 18f, armY = 7.2f, armR = 1.6f,
                tailX = 10.5f, tailY = 3.6f, tailLen = 0.85f,
            },
            RatLook.BodyType.Salchicha => new Anat   // larguísima y bajita
            {
                bx = 12.6f, by = 7.0f, brx = 8.2f, bry = 4.2f, bdx = 1.2f, bdy = -1.2f, belRx = 6.0f, belRy = 2.2f,
                hx = 21.6f, hy = 11.2f, hrx = 4.2f, hry = 3.5f, snoutLen = 3.2f, snoutRy = 1.9f,
                legH = 2, backLegX = 6, frontLegX = 18, armX = 21f, armY = 6.4f, armR = 1.8f,
                tailX = 5f, tailY = 5.5f, tailLen = 0.55f,
            },
            RatLook.BodyType.Cabezona => new Anat   // cabeza enorme, cuerpo chico
            {
                bx = 13.4f, by = 7.6f, brx = 4.8f, bry = 5.2f, bdx = 2f, bdy = -0.9f, belRx = 2.4f, belRy = 3.2f,
                hx = 17.4f, hy = 16.6f, hrx = 6.6f, hry = 5.4f, snoutLen = 3.4f, snoutRy = 2.4f,
                legH = 2, backLegX = 10, frontLegX = 15, armX = 18.6f, armY = 8.2f, armR = 1.9f,
                tailX = 9f, tailY = 4f, tailLen = 0.9f,
            },
            RatLook.BodyType.Erguida => new Anat   // de pie como un suricato
            {
                bx = 14.4f, by = 11.6f, brx = 4.2f, bry = 7.4f, bdx = 1.6f, bdy = 0f, belRx = 2.2f, belRy = 5.4f,
                hx = 16.6f, hy = 22.0f, hrx = 4.4f, hry = 3.6f, snoutLen = 3.6f, snoutRy = 1.9f,
                legH = 4, backLegX = 12, frontLegX = 15, armX = 18.2f, armY = 14.2f, armR = 1.9f,
                tailX = 11f, tailY = 5f, tailLen = 1.05f,
            },
            // 0.50
            RatLook.BodyType.Bola => new Anat   // redonda como una pelota
            {
                bx = 14f, by = 9.6f, brx = 7.2f, bry = 7.4f, bdx = 2f, bdy = -1f, belRx = 3.6f, belRy = 5f,
                hx = 18.6f, hy = 15.8f, hrx = 4.6f, hry = 3.8f, snoutLen = 2.8f, snoutRy = 2f,
                legH = 2, backLegX = 10, frontLegX = 16, armX = 20.6f, armY = 10.2f, armR = 1.9f,
                tailX = 7.4f, tailY = 6f, tailLen = 0.7f,
            },
            RatLook.BodyType.Patilarga => new Anat   // zancuda: patas larguísimas
            {
                bx = 14f, by = 13.6f, brx = 4.8f, bry = 5f, bdx = 1.8f, bdy = -0.8f, belRx = 2.4f, belRy = 3.2f,
                hx = 17.8f, hy = 20.6f, hrx = 4.4f, hry = 3.5f, snoutLen = 4.2f, snoutRy = 1.9f,
                legH = 8, backLegX = 11, frontLegX = 16, armX = 18.8f, armY = 14.6f, armR = 1.8f,
                tailX = 10f, tailY = 11f, tailLen = 1f,
            },
            _ => new Anat   // GORDA (la de siempre)
            {
                bx = 13.8f, by = 9.3f, brx = 5.8f, bry = 6.8f, bdx = 2.4f, bdy = -1.1f, belRx = 2.8f, belRy = 4.4f,
                hx = 17f, hy = 18.3f, hrx = 5.4f, hry = 4.4f, snoutLen = 3.8f, snoutRy = 2.3f,
                legH = 3, backLegX = 10, frontLegX = 15, armX = 19f, armY = 10.5f, armR = 2.2f,
                tailX = 9.5f, tailY = 4f, tailLen = 1f,
            },
        };

        private struct Palette { public Color32 fur, furL, furD, belly, bellyD, pink, pinkD, spot; }

        private static Palette PaletteOf(RatLook look)
        {
            if (look.body == RatLook.BodyType.Topo)   // rata topo desnuda: piel rosa arrugada
                return new Palette
                {
                    fur = new Color32(204, 146, 136, 255), furL = new Color32(226, 176, 164, 255), furD = new Color32(156, 102, 98, 255),
                    belly = new Color32(222, 172, 160, 255), bellyD = new Color32(184, 132, 124, 255),
                    pink = new Color32(214, 120, 120, 255), pinkD = new Color32(166, 86, 88, 255),
                };
            var p = new Palette { pink = new Color32(190, 124, 116, 255), pinkD = new Color32(146, 88, 84, 255) };
            p.spot = new Color32(60, 50, 46, 255);
            switch (look.fur)
            {
                case RatLook.FurType.Gris:
                    p.fur = new Color32(112, 112, 116, 255); p.furL = new Color32(144, 144, 148, 255); p.furD = new Color32(74, 74, 80, 255);
                    p.belly = new Color32(164, 158, 150, 255); p.bellyD = new Color32(128, 124, 118, 255); break;
                case RatLook.FurType.Negra:
                    p.fur = new Color32(60, 54, 58, 255); p.furL = new Color32(88, 82, 86, 255); p.furD = new Color32(38, 33, 37, 255);
                    p.belly = new Color32(104, 96, 94, 255); p.bellyD = new Color32(78, 72, 72, 255); break;
                case RatLook.FurType.Pelirroja:
                    p.fur = new Color32(152, 102, 58, 255); p.furL = new Color32(186, 134, 82, 255); p.furD = new Color32(106, 68, 38, 255);
                    p.belly = new Color32(204, 172, 128, 255); p.bellyD = new Color32(164, 136, 98, 255); break;
                case RatLook.FurType.Albina:
                    p.fur = new Color32(214, 206, 196, 255); p.furL = new Color32(238, 234, 226, 255); p.furD = new Color32(168, 158, 150, 255);
                    p.belly = new Color32(234, 226, 216, 255); p.bellyD = new Color32(200, 190, 180, 255);
                    p.pink = new Color32(230, 140, 146, 255); p.pinkD = new Color32(186, 100, 110, 255); break;
                case RatLook.FurType.Atigrada:
                    p.fur = new Color32(138, 112, 80, 255); p.furL = new Color32(170, 142, 104, 255); p.furD = new Color32(92, 72, 50, 255);
                    p.belly = new Color32(190, 168, 130, 255); p.bellyD = new Color32(156, 136, 102, 255); p.spot = new Color32(60, 46, 34, 255); break;
                case RatLook.FurType.Manchada:
                    p.fur = new Color32(218, 212, 202, 255); p.furL = new Color32(240, 236, 228, 255); p.furD = new Color32(176, 168, 158, 255);
                    p.belly = new Color32(236, 230, 220, 255); p.bellyD = new Color32(202, 194, 184, 255); p.spot = new Color32(44, 38, 40, 255); break;
                case RatLook.FurType.Zombi:
                    p.fur = new Color32(110, 128, 92, 255); p.furL = new Color32(138, 158, 116, 255); p.furD = new Color32(74, 90, 62, 255);
                    p.belly = new Color32(150, 160, 118, 255); p.bellyD = new Color32(118, 128, 92, 255); p.spot = new Color32(132, 40, 44, 255);
                    p.pink = new Color32(150, 120, 118, 255); p.pinkD = new Color32(110, 86, 86, 255); break;
                case RatLook.FurType.Chamuscada:
                    p.fur = new Color32(48, 40, 38, 255); p.furL = new Color32(74, 62, 56, 255); p.furD = new Color32(28, 22, 22, 255);
                    p.belly = new Color32(84, 70, 62, 255); p.bellyD = new Color32(60, 50, 46, 255); p.spot = new Color32(240, 120, 40, 255); break;
                case RatLook.FurType.Dorada:
                    p.fur = new Color32(196, 150, 70, 255); p.furL = new Color32(230, 190, 104, 255); p.furD = new Color32(146, 104, 44, 255);
                    p.belly = new Color32(236, 206, 148, 255); p.bellyD = new Color32(204, 170, 112, 255); break;
                case RatLook.FurType.Azulada:
                    p.fur = new Color32(96, 112, 140, 255); p.furL = new Color32(126, 144, 172, 255); p.furD = new Color32(64, 76, 100, 255);
                    p.belly = new Color32(160, 170, 186, 255); p.bellyD = new Color32(126, 136, 154, 255); break;
                case RatLook.FurType.Rosa:
                    p.fur = new Color32(206, 112, 150, 255); p.furL = new Color32(232, 146, 180, 255); p.furD = new Color32(156, 74, 110, 255);
                    p.belly = new Color32(236, 182, 198, 255); p.bellyD = new Color32(204, 146, 166, 255); break;
                case RatLook.FurType.Canosa:
                    p.fur = new Color32(168, 166, 162, 255); p.furL = new Color32(204, 202, 198, 255); p.furD = new Color32(122, 120, 118, 255);
                    p.belly = new Color32(206, 202, 196, 255); p.bellyD = new Color32(172, 168, 162, 255); break;
                case RatLook.FurType.Leopardo:   // 0.50: con rosetas (¡como cierto gatito famoso!)
                    p.fur = new Color32(214, 168, 88, 255); p.furL = new Color32(238, 198, 120, 255); p.furD = new Color32(168, 124, 58, 255);
                    p.belly = new Color32(242, 222, 180, 255); p.bellyD = new Color32(214, 192, 150, 255); p.spot = new Color32(58, 38, 22, 255); break;
                case RatLook.FurType.Cebra:
                    p.fur = new Color32(236, 236, 232, 255); p.furL = new Color32(252, 252, 250, 255); p.furD = new Color32(190, 190, 188, 255);
                    p.belly = new Color32(246, 246, 242, 255); p.bellyD = new Color32(214, 214, 210, 255); p.spot = new Color32(26, 24, 28, 255); break;
                default:   // Parda y Sarnosa
                    p.fur = new Color32(112, 100, 88, 255); p.furL = new Color32(142, 128, 110, 255); p.furD = new Color32(76, 66, 58, 255);
                    p.belly = new Color32(158, 142, 118, 255); p.bellyD = new Color32(126, 112, 92, 255); break;
            }
            return Paint050(p, look);   // 0.50: color del pelaje y del patrón elegidos
        }

        // ============================================================
        //  DIBUJO
        // ============================================================
        private static FrameSet GetFrames(ulong lookCode, Color32 team, int wound = 0, int splat = 0, RatMarks inj = default, RatStyle? style = null, bool noArm = false)
        {
            // 0.50: rata dibujada a mano (editor de píxeles)
            var lk = RatLook.Unpack(lookCode);
            if (lk.art != 0)
            {
                var custom = CustomRatArt.Frames(lk.art, team, (int)Frame.Count, new Vector2(PivotX, PivotY));
                if (custom != null) return new FrameSet(custom);
            }
            var st = style ?? RatStyle.None;
            var key = (lookCode, (noArm ? 1 << 24 : 0) | (team.r << 16) | (team.g << 8) | team.b, wound + splat * 4 + inj * 16, st.Hash, inj.sewn, inj.stuck);
            if (cache.TryGetValue(key, out var cached)) return cached;
            var look = RatLook.Unpack(lookCode);
            bool lively = Lively(st);
            FrameSet result = null;
            result = new FrameSet((int)Frame.Count, i =>
            {
                var f = (Frame)i;
                if (!lively && f > Frame.Hurt) return result[(int)(f == Frame.Air1 ? Frame.Air : f == Frame.Idle2 || f == Frame.Idle3 ? Frame.Idle0 : Frame.Idle1)];
                armless = noArm;
                try { return Draw(f, look, team, wound, splat, inj, st); } finally { armless = false; }
            });
            cache[key] = result;
            return result;
        }

        // Índices de "material" del dibujo (luego se convierten a color con luz)
        private const byte Empty = 0, Fur = 1, Belly = 2, Pink = 3, Eye = 4, Pupil = 5, Helmet = 6, Whisker = 7,
                           Band = 8, Teeth = 9, Scar = 10, Mange = 11, Bandage = 12, Blood = 13, Cig = 14, Ember = 15,
                           Brow = 16, Claw = 17, Wood = 18, Brass = 19, Leather = 20, Rubber = 21, Glass = 22, Gold = 23,
                           Wrinkle = 24, Cigar = 25, Patch = 26, BandD = 27,
                           // 0.24
                           Spot = 28, Bone = 29, Lamp = 30, Red = 31, Hide = 32, Felt = 33, Metal = 34;

        private static Sprite Draw(Frame frame, RatLook look, Color32 team, int wound = 0, int splat = 0, RatMarks inj = default, RatStyle? style = null)
        {
            var (mat, shade) = DrawMat(frame, look, wound, splat, inj, style);
            return ToSprite(mat, shade, look, team, null, style);
        }

        /// <summary>El dibujo en "materiales" (antes de pasarlo a color). 0.42: también lo usa el despiece.</summary>
        private static (byte[] mat, sbyte[] shade) DrawMat(Frame frame, RatLook look, int wound = 0, int splat = 0, RatMarks inj = default, RatStyle? style0 = null)
        {
            var style = style0 ?? RatStyle.None;   // 0.99
            // --- Mutilaciones (ver NetworkHealth.Injuries) ---
            int legsLost = inj & 3, armsLost = (inj >> 2) & 3;
            bool headHurt = (inj & 16) != 0, peg = (inj & 32) != 0, hook = (inj & 64) != 0;
            // La pata de delante es la primera que se pierde; si ya era de
            // palo "de nacimiento", la que se pierde es la de atrás.
            bool frontLegGone = legsLost >= 1;
            bool backLegGone = legsLost >= 2 || (legsLost == 1 && look.pegLeg);
            bool crawl = legsLost >= 2 && !peg;
            bool frontPeg = look.pegLeg || (frontLegGone && peg);
            bool frontArmGone = armsLost >= 1 || look.oneArm;
            bool backArmGone = armsLost >= 2 || (armsLost == 1 && look.oneArm);
            bool hookShown = hook && armsLost >= 1;
            // 1.0: partes de otras ratas (0 = la suya) y la cola perdida
            int sFront = inj.Sewn(RatMarks.FrontLeg), sBack = inj.Sewn(RatMarks.BackLeg), sArm = inj.Sewn(RatMarks.FrontArm), sArm2 = inj.Sewn(RatMarks.BackArm),
                sEye = inj.Sewn(RatMarks.EyeSlot), sTail = inj.Sewn(RatMarks.TailSlot);
            bool tailGone = (inj & 128) != 0;

            var mat = new byte[S * S];
            var shade = new sbyte[S * S];     // -1 sombra, 0 medio, +1 luz
            var a = BodyOf(look, style);   // 0.99: cabeza, barriga, patas y cola a tu gusto · 1.0: y las piezas
            var b = style.build; bool weird = !b.IsNone;
            wide = weird || AnyGarment(style) || inj.stuck != 0 || inj.sewn != 0;
            float w = Swing(frame);
            var pen = new Pen { m = mat, s = shade };
            var rng = new System.Random(look.variant * 31 + 7);

            // --- Pose ---
            int bob = 0, headBob = 0, frontFoot = 0, backFoot = 0, footLift = 0;
            float tailUp = 0f;
            bool blink = frame == Frame.Blink, air = frame == Frame.Air || frame == Frame.Air1, hurt = frame == Frame.Hurt;
            switch (frame)
            {
                case Frame.Idle1: case Frame.Idle4: case Frame.Idle5: headBob = -1; break;
                case Frame.Walk0: frontFoot = 2; backFoot = -2; break;
                case Frame.Walk1: bob = 1; break;
                case Frame.Walk2: frontFoot = -2; backFoot = 2; break;
                case Frame.Walk3: bob = 1; break;
                case Frame.Air: case Frame.Air1: footLift = 2; tailUp = 1f; break;
                case Frame.Hurt: headBob = -1; tailUp = 0.6f; break;
            }
            float tailSway = frame >= Frame.Walk0 && frame <= Frame.Walk3 ? ((int)frame % 2 == 0 ? 1f : -1f) : 0f;
            float hx = a.hx, hy = a.hy + bob + headBob;
            // 1.0: prendas nuevas (ver RatAppearance.Garments.cs)
            var (gOut, iOut) = GarmentOf(RatStyle.Slot.Outfit, style.outfit); var (gHat, _) = GarmentOf(RatStyle.Slot.Hat, style.hat); var (gFace, _) = GarmentOf(RatStyle.Slot.Face, style.face);
            var (gBack, _) = GarmentOf(RatStyle.Slot.Back, style.back); var (gHand, _) = GarmentOf(RatStyle.Slot.Hand, style.hand); var (gShoe, _) = GarmentOf(RatStyle.Slot.Shoes, style.shoes); var (gTail, _) = GarmentOf(RatStyle.Slot.Tail, style.tail);
            var z = new Gz { l = pen, a = a, hx = hx, hy = hy, by = a.by + bob, w = w, air = air, X = Hi(a.bx), Y = Hi(a.by + bob), RX = R(a.brx * K), RY = R(a.bry * K), cx = Hi(hx), cy = Hi(hy), top = Hi(hy + a.hry),
                             ex = Hi(Mathf.RoundToInt(hx + 2f)), ey = Hi(Mathf.RoundToInt(hy - 0.2f)), noseX = hx + a.hrx * 0.93f + a.snoutLen - 0.2f };
            void Wear(RatStyle.Slot s) { pen.slot = s switch { RatStyle.Slot.Hat => CosHat, RatStyle.Slot.Face => CosFace, RatStyle.Slot.Back => CosBack, RatStyle.Slot.Hand => CosHand, RatStyle.Slot.Shoes => CosShoe, RatStyle.Slot.Tail => CosTail, _ => CosOut }; }

            // --- Cola ---
            float tailLen = look.tail switch
            {
                RatLook.TailType.Larga => 1.35f, RatLook.TailType.Munon => 0.28f, RatLook.TailType.SinCola => 0f, _ => 1f,
            } * a.tailLen;
            if (tailGone) tailLen = 0f; else if (sTail > 0) tailLen = 1f;
            bool newTail = !tailGone && sTail == 0 && weird && (b.tails != 0 || b.tailLen != 0 || b.tailThick != 0 || b.tailTip != 0);
            if (newTail)
            {
                int tails = b.tails + 1; Vector2 end = new(a.tailX, a.tailY + bob);
                for (int k = tails - 1; k >= 0; k--) end = TailB(pen, a, b, tailLen, bob, tailUp * 0.55f + k * (tails > 3 ? 0.8f : 1.1f) * (k % 2 == 1 ? 1f : 0.75f), b.ownParts ? 0 : k, tailSway + (k > 0 ? Mathf.Sin(w + k) * 0.6f : 0f));
                if (tails == 0) pen.punto(a.tailX - 0.5f, a.tailY + bob, 0.8f, Scar);
                z.tip = new Vector2Int(Hi(end.x), Hi(end.y));
            }
            else if (sTail > 0)   // 1.0: la cola de otra, cosida
            {
                TailB(pen, a, default, tailLen, bob, tailUp * 0.55f, DonorK + sTail, tailSway);
                pen.punto(a.tailX - 1.4f, a.tailY + bob + 0.1f, 1.3f, Donor(sTail, 0)); pen.costura(Hi(a.tailX - 0.6f), Hi(a.tailY + bob) - 2, 6, true);
            }
            else if (tailLen > 0f)
            {
                float thick = a.naked ? 0.5f : 0.9f;
                for (float t = 0f; t <= 1f; t += 0.02f)
                {
                    float x = a.tailX - 9f * tailLen * t;
                    float y = a.tailY + bob + (4f + 5f * tailUp) * tailLen * t * t + tailSway * Mathf.Sin(t * 3f) +
                              (t > 0.55f && tailLen > 0.6f ? 1.2f : 0f);
                    Dot(mat, shade, x, y, t < 0.3f ? thick : 0.55f, ((int)(t * 14) % 3 == 0) ? Scar : Pink);
                }
                if (look.tail == RatLook.TailType.Munon)   // punta vendada con sangre
                {
                    float tex2 = a.tailX - 9f * tailLen, tey = a.tailY + bob + (4f + 5f * tailUp) * tailLen;
                    Dot(mat, shade, tex2, tey, 1.1f, Bandage);
                    Set(mat, shade, Mathf.RoundToInt(tex2) - 1, Mathf.RoundToInt(tey), Blood, 0);
                }
            }
            else Dot(mat, shade, a.tailX - 0.5f, a.tailY + bob, 0.8f, Scar);   // sin cola: cicatriz
            if (tailGone) { pen.caja(Hi(a.tailX) - 3, Hi(a.tailY + bob) - 1, 3, 3, "carne"); pen.px(Hi(a.tailX) - 4, Hi(a.tailY + bob), "hueso", 1); pen.chorro(Hi(a.tailX) - 3, Hi(a.tailY + bob) - 2, 5, ' '); }
            if (!newTail && sTail == 0 && tailLen > 0f && (look.tail == RatLook.TailType.Rizada || look.tail == RatLook.TailType.Bifurcada))
            {
                float tex2 = a.tailX - 9f * tailLen, tey = a.tailY + bob + (4f + 5f * tailUp) * tailLen + (tailLen > 0.6f ? 1.2f : 0f);
                if (look.tail == RatLook.TailType.Rizada)   // tirabuzón en la punta
                    for (float t = 0f; t < 5.6f; t += 0.35f)
                    {
                        float r = 2.2f - t * 0.3f;
                        Dot(mat, shade, tex2 - 0.5f + Mathf.Cos(t) * r, tey + 1.2f + Mathf.Sin(t) * r, 0.5f, Pink);
                    }
                else   // bífida: dos puntas
                    for (int k = 1; k <= 3; k++)
                    {
                        Set(mat, shade, Mathf.RoundToInt(tex2) - k, Mathf.RoundToInt(tey) + k, Pink, 0);
                        Set(mat, shade, Mathf.RoundToInt(tex2) - k, Mathf.RoundToInt(tey) - k + 1, Pink, -1);
                    }
            }

            // 0.99: adorno en la cola
            if (!newTail) z.tip = new Vector2Int(Hi(a.tailX - 9f * tailLen), Hi(a.tailY + bob + (4f + 5f * tailUp) * tailLen + (tailLen > 0.6f ? 1.2f : 0f)));
            if (gTail != G.None) { Wear(RatStyle.Slot.Tail); DrawTailG(z, gTail); }
            else if (newTail) DrawTail099(mat, shade, style, z.tip.x / K, z.tip.y / K, a.tailX, a.tailY + bob);
            else if (tailLen > 0f)
                DrawTail099(mat, shade, style, a.tailX - 9f * tailLen, a.tailY + bob + (4f + 5f * tailUp) * tailLen + (tailLen > 0.6f ? 1.2f : 0f), a.tailX, a.tailY + bob);

            // --- 0.24: CAPA del color del equipo, ondeando por detrás ---
            if (look.acc == RatLook.AccessoryType.Capa)
            {
                float neckY = hy - a.hry * 0.6f;
                float wave = air ? 2f : tailSway * 0.8f;
                for (int y = 3 + bob; y <= Mathf.RoundToInt(neckY); y++)
                {
                    float k = (neckY - y) / Mathf.Max(1f, neckY - 3f);
                    int x0 = Mathf.RoundToInt(a.bx - a.brx - 1.5f - k * 2.5f + wave * k);
                    int x1 = Mathf.RoundToInt(hx - a.hrx * 0.4f);
                    for (int x = x0; x <= x1; x++) Set(mat, shade, x, y, x == x0 ? BandD : Band, (sbyte)(x == x0 ? -1 : 0), onlyEmpty: true);
                }
            }

            if (gOut != G.None) { Wear(RatStyle.Slot.Outfit); DrawOutfit(z, gOut, Phase.Back); }
            if (gBack != G.None) { Wear(RatStyle.Slot.Back); DrawBackG(z, gBack); }
            else DrawBack099(mat, shade, style, a, hx, hy, bob, tailSway, air);   // 0.99: alas, mochilas...
            if (b.Has(RatBuild.OddWings)) BrokenWings(pen, a, a.by + bob, w);

            // --- Pata de atrás ---
            int legN = b.legs + 2;
            bool newLegs = weird && (b.legs != 0 || b.legType != 0);
            void Shoe(int k, float fx, bool far) { if (gShoe != G.None) { Wear(RatStyle.Slot.Shoes); DrawShoeG(pen, gShoe, Hi(fx), Hi(1f + footLift), far); } }
            if (newLegs)
            {
                for (int i = 0; i < legN - 1; i++)
                {
                    float q = i / (float)(legN - 1), x = a.backLegX + (a.frontLegX - a.backLegX) * q - (legN > 2 ? (0.8f + legN * 0.7f) * (1f - q) : 0f);
                    if (i == 0 && backLegGone) { if (!crawl) LegStump(mat, shade, a.backLegX, a.legH, footLift); continue; }
                    if (crawl) continue;
                    if (i == 0 && sBack > 0) { LegB(pen, x, backFoot, footLift, a, RatBuild.LegRat, DonorK + sBack, 0, 0f); pen.costura(Hi(x) - 1, Hi(1.6f + footLift + a.legH), 6); continue; }
                    int step = i % 2 == 1 ? frontFoot : backFoot;
                    LegB(pen, x, step, footLift, a, b.legType, i > 0 && legN > 2 && !b.ownParts ? (i - 1) % 5 + 1 : 0, -1, q);
                    if (b.legType == RatBuild.LegRat || b.legType == RatBuild.LegGoat) Shoe(i, x + 1.5f + step, true);
                }
            }
            else if (backLegGone) LegStump(mat, shade, a.backLegX, a.legH, footLift);
            else if (sBack > 0) { LegB(pen, a.backLegX, backFoot, footLift, a, RatBuild.LegRat, DonorK + sBack, 0, 0f); pen.costura(Hi(a.backLegX + backFoot / 2) - 1, Hi(1.6f + footLift + a.legH), 6); }   // 1.0
            else
            {
                Rect(mat, shade, a.backLegX + backFoot / 2, 2 + footLift, 2, a.legH, Fur, -1);
                Ellipse(mat, shade, a.backLegX + 1.5f + backFoot, 1.6f + footLift, 2.6f, 1.2f, Pink);
                Toes(mat, shade, a.backLegX + 1.5f + backFoot, footLift, -1);
            }

            // --- 1.0: brazos y cabezas de más (de otras ratas), joroba y cuello, por detrás del cuerpo ---
            if (weird)
            {
                for (int k = b.arms; k >= 1; k--) ArmB(pen, a.armX - 0.6f - k * 0.3f, a.armY + bob + k * 3.1f * (k % 2 == 1 ? 1f : -0.9f), a.armR, b.handType, b.ownParts ? 0 : k, b.armLen + k * 0.4f);
                for (int k = b.heads; k >= 1; k--) SpareHead(pen, a, b, hx - k * 7.4f + (k == 1 ? 1.4f : 0f), hy + (k == 1 ? 7f : 1.8f) + (z.T + k) / 3 % 2, k, a.bx, a.by + bob, hurt);
                BodyOdds(pen, b, a, a.by + bob);
                if (b.neck > 1) pen.tubo(a.bx + 0.6f, a.by + bob + a.bry * 0.5f, hx - a.hrx * 0.25f, hy - 1.5f, 3.6f, 3f, Fur);
            }

            // --- Cuerpo ---
            if (a.hump) Ellipse(mat, shade, a.bx - 1.8f, a.by + 3.2f + bob, 4.2f, 3.6f, Fur);
            Ellipse(mat, shade, a.bx, a.by + bob, a.brx, a.bry, Fur);
            if (b.belly > 0) pen.elipse(a.bx + a.bdx, a.by + a.bdy + bob, a.belRx, a.belRy, Belly, 's');
            else Ellipse(mat, shade, a.bx + a.bdx, a.by + a.bdy + bob, a.belRx, a.belRy, Belly);
            if (look.body == RatLook.BodyType.Musculosa)   // pectorales marcados
            {
                for (int k = -2; k <= 2; k++) Set(mat, shade, Mathf.RoundToInt(a.bx + a.bdx + k * 0.5f), Mathf.RoundToInt(a.by + bob + 1.2f), Fur, -1);
                Set(mat, shade, Mathf.RoundToInt(a.bx + a.bdx), Mathf.RoundToInt(a.by + bob - 0.5f), Fur, -1);
            }
            if (a.naked)   // arrugas de rata topo
                for (int k = -2; k <= 2; k++)
                {
                    int wx = Mathf.RoundToInt(a.bx + k * 2.6f);
                    for (int dy = -2; dy <= 2; dy++)
                        if ((dy + k) % 2 == 0) Set(mat, shade, wx + (dy > 0 ? 1 : 0), Mathf.RoundToInt(a.by + bob) + dy, Wrinkle, 0, onlyIf: Fur);
                }

            // Sarna (calvas) y sangre seca: según la "variante"
            int mangeSpots = look.fur == RatLook.FurType.Sarnosa ? 7 : 2;
            if (!a.naked)
                for (int k = 0; k < mangeSpots; k++)
                {
                    int mx = Mathf.RoundToInt(a.bx - a.brx * 0.7f + (float)rng.NextDouble() * a.brx * 1.2f);
                    int my = Mathf.RoundToInt(a.by + bob - a.bry * 0.4f + (float)rng.NextDouble() * a.bry * 1.1f);
                    Set(mat, shade, mx, my, Mange, 0, onlyIf: Fur);
                    if (look.fur == RatLook.FurType.Sarnosa) Set(mat, shade, mx + 1, my, Mange, 0, onlyIf: Fur);
                }
            for (int k = 0; k < 2; k++)
            {
                int mx = Mathf.RoundToInt(a.bx - 2f + (float)rng.NextDouble() * 4f);
                int my = Mathf.RoundToInt(a.by + bob - a.bry * 0.5f + (float)rng.NextDouble() * 2f);
                Set(mat, shade, mx, my, Blood, 0, onlyIf: Fur);
            }
            if (look.mark == RatLook.MarkType.Venda)   // venda alrededor de la barriga
                for (int x = Mathf.RoundToInt(a.bx - a.brx); x <= Mathf.RoundToInt(a.bx + a.brx); x++)
                {
                    Set(mat, shade, x, Mathf.RoundToInt(a.by + bob - 1), Bandage, 0, onlyIfSolid: true);
                    Set(mat, shade, x, Mathf.RoundToInt(a.by + bob - 2), (x % 4 == 0) ? Blood : Bandage, 0, onlyIfSolid: true);
                }

            // 0.99: tatuaje (debajo de la ropa) y ropa
            DrawTattoo099(mat, shade, style, a, bob);
            if (weird)
            {
                SkinMark(pen, b.mark, a, a.by + bob);
                if (!b.ownParts && b.legs > 0) pen.costura(Hi(a.bx - a.brx * 0.7f), Hi(a.by + bob - a.bry * 0.5f), R(a.brx * 2f));
                if (!b.ownParts && b.arms > 0) pen.costura(Hi(a.armX - a.armR) - 1, Hi(a.by + bob - 1f), 8, true);
            }
            if (gOut != G.None) { Wear(RatStyle.Slot.Outfit); DrawOutfit(z, gOut, Phase.Body); }
            else DrawOutfit099(mat, shade, style, a, bob);

            // --- Pata de delante (o pata de palo) ---
            if (frontLegGone && !frontPeg) LegStump(mat, shade, a.frontLegX, a.legH, footLift);
            else if (sFront > 0 && !frontLegGone) { LegB(pen, a.frontLegX, frontFoot, footLift, a, RatBuild.LegRat, DonorK + sFront, 0, 1f); pen.costura(Hi(a.frontLegX + frontFoot / 2) - 1, Hi(1.6f + footLift + a.legH), 6); }   // 1.0
            else if (newLegs && !(frontLegGone && peg)) LegB(pen, a.frontLegX, frontFoot, footLift, a, b.legType, 0, 0, 1f);
            else if (frontPeg)
            {
                int px = a.frontLegX + frontFoot / 2;
                Rect(mat, shade, px, 3 + footLift, 2, Mathf.Max(1, a.legH - 1), Fur, 0);   // muslo
                for (int y = 1 + footLift; y <= 2 + footLift; y++) Set(mat, shade, px + 1, y, Wood, 0);
                Set(mat, shade, px, 3 + footLift, Leather, 0);                             // correa
            }
            else
            {
                Rect(mat, shade, a.frontLegX + frontFoot / 2, 2 + footLift, 2, a.legH, Fur, 0);
                Ellipse(mat, shade, a.frontLegX + 1.5f + frontFoot, 1.6f + footLift, 2.6f, 1.2f, Pink);
                Toes(mat, shade, a.frontLegX + 1.5f + frontFoot, footLift, 0);
            }

            // 0.99: calzado
            bool footed = !newLegs || b.legType == RatBuild.LegRat || b.legType == RatBuild.LegGoat;
            if (iOut.leg != null) { Wear(RatStyle.Slot.Outfit); Dye(pen, -OX, S - OX, Hi(3 + footLift), Hi(2f + footLift + a.legH) + 1, iOut.leg); }
            if (gShoe != G.None)
            {
                if (!newLegs && !backLegGone) Shoe(0, a.backLegX + 1.5f + backFoot, true);
                if (!frontLegGone && !frontPeg && footed) Shoe(1, a.frontLegX + 1.5f + frontFoot, false);
            }
            if (!backLegGone && !newLegs && gShoe == G.None) DrawShoe099(mat, shade, style, a.backLegX + 1.5f + backFoot, 1.6f + footLift);
            if (!frontLegGone && !frontPeg && footed && gShoe == G.None) DrawShoe099(mat, shade, style, a.frontLegX + 1.5f + frontFoot, 1.6f + footLift);

            // --- Brazo de delante (o muñón vendado) ---
            float ay = a.armY + bob + (air ? 2.5f : 0f) + (hurt ? 1.5f : 0f);
            float armX = a.armX;
            if (crawl && !air)
            {
                // A RASTRAS: el brazo va por el suelo tirando del cuerpo
                // (alterna delante/detrás al "andar").
                ay = a.legH + 1.4f;
                armX += frontFoot * 0.9f + 1f;
            }
            z.mx = Hi(armX + b.armLen + a.armR * 1.3f); z.my = Hi(ay);
            if (gOut != G.None) { Wear(RatStyle.Slot.Outfit); DrawOutfit(z, gOut, Phase.Front); }
            bool noArm = iOut.noArm || b.arms < 0 || armless;
            // Hombro de atrás vendado si también ha perdido ese brazo
            if (backArmGone)
            {
                Dot(mat, shade, armX - 3.4f, ay + 1.2f, 1.1f, Bandage);
                Set(mat, shade, Mathf.RoundToInt(armX - 3.4f), Mathf.RoundToInt(ay), Blood, 0);
            }
            if (sArm2 > 0 && !backArmGone) { ArmB(pen, armX - 2.6f, ay - 2.2f, a.armR * 0.9f, 0, DonorK + sArm2, -0.4f); pen.costura(Hi(armX - 2.6f - a.armR * 0.6f), Hi(ay - 2.2f) - 2, 5, true); }   // 1.0
            if (sArm > 0 && !frontArmGone && !armless) { ArmB(pen, armX, ay, a.armR, 0, DonorK + sArm, b.armLen); pen.costura(Hi(armX - a.armR * 0.55f), Hi(ay) - 3, 6, true); }
            else if (noArm) { if (b.arms < 0 && !iOut.noArm) { pen.punto(armX - 1f, ay + 0.4f, 1.3f, Scar); pen.costura(Hi(armX - 1f), Hi(ay) - 2, 5, true); } }
            else if (frontArmGone)
            {
                ArmStump(mat, shade, armX, ay, fresh: !hookShown && armsLost >= 1);
                if (hookShown)
                {
                    // GARFIO de metal saliendo del muñón
                    int hx0 = Mathf.RoundToInt(armX + 0.6f), hy0 = Mathf.RoundToInt(ay);
                    Rect(mat, shade, hx0, hy0 - 1, 2, 2, Brass, 0);                       // abrazadera
                    Set(mat, shade, hx0 + 2, hy0, Whisker, 0); Set(mat, shade, hx0 + 3, hy0, Whisker, 0);
                    Set(mat, shade, hx0 + 4, hy0 - 1, Whisker, 0); Set(mat, shade, hx0 + 4, hy0 - 2, Whisker, 0);
                    Set(mat, shade, hx0 + 4, hy0 - 3, Whisker, -1); Set(mat, shade, hx0 + 3, hy0 - 4, Whisker, -1);
                    Set(mat, shade, hx0 + 2, hy0 - 3, Whisker, 0);
                }
            }
            else if (weird && (b.handType != 0 || b.armLen != 0)) ArmB(pen, armX, ay, a.armR, b.handType, 0, b.armLen);
            else
            {
                Ellipse(mat, shade, armX, ay, a.armR, a.armR * 0.7f, Fur);
                Dot(mat, shade, armX + a.armR, ay, a.armR * 0.5f, Pink);
                Claws(mat, shade, armX + a.armR * 1.5f, ay);
            }

            if (iOut.sleeve != null && !noArm && !frontArmGone) { Wear(RatStyle.Slot.Outfit); Dye(pen, Hi(armX - 3f), Hi(armX + b.armLen + a.armR * 0.75f), Hi(ay - 3f), Hi(ay + 3f), iOut.sleeve); }
            if (!frontArmGone && !noArm && gHand != G.None) { Wear(RatStyle.Slot.Hand); if (gHand == G.Tridente) DrawTrident(z); else DrawSaw(z); }

            // --- Bufanda del equipo (se reconoce el equipo en todas las ratas) ---
            if (!iOut.noScarf)
            {
                float nx = hx - a.hrx * 0.55f, ny = hy - a.hry * 0.8f;
                if (a.naked || look.body == RatLook.BodyType.Jorobada)
                    Ellipse(mat, shade, nx - 0.5f, ny + 0.6f, 1.6f, 2.4f, Band);
                else
                    Ellipse(mat, shade, nx, ny, 2.8f, 1.3f, Band);
                ScarfTail(mat, shade, nx, ny, tailSway, air, a.naked || look.body == RatLook.BodyType.Jorobada);
            }
            if (gOut == G.None) DrawAccessory(mat, shade, look, a, hx, hy, bob);
            if (!frontArmGone && !noArm && gHand == G.None) DrawHand099(mat, shade, style, armX + b.armLen + a.armR + 0.4f, ay);   // 0.99: lo que lleva en la mano
            DrawNeck099(mat, shade, style, a, hx, hy);   // 0.99

            // --- Oreja de atrás ---
            var (keepM, keepS) = iOut.hidesHead ? ((byte[])mat.Clone(), (sbyte[])shade.Clone()) : (null, null);
            if (weird && (b.earType != 0 || (b.earSize != 0 && look.ear != RatLook.EarType.Arrancada))) EarB(pen, a, hx, hy, b.earType, 1f + b.earSize * 0.1f, 0);
            else if (look.ear != RatLook.EarType.Arrancada && !a.naked)
            {
                float er = a.hrx * 0.57f * (look.ear == RatLook.EarType.Grande ? 1.4f : 1f);
                float earX = hx - a.hrx * 0.87f, earY = hy + a.hry * 0.9f;
                if (look.ear == RatLook.EarType.Puntiaguda)   // orejas de punta (de murciélago)
                {
                    Ellipse(mat, shade, earX, earY + er * 0.5f, er * 0.62f, er * 1.45f, Fur);
                    Ellipse(mat, shade, earX + 0.1f, earY + er * 0.4f, er * 0.3f, er * 0.9f, Pink);
                }
                else
                {
                    Ellipse(mat, shade, earX, earY, er, er, Fur);
                    Ellipse(mat, shade, earX + 0.1f, earY - 0.1f, er * 0.52f, er * 0.52f, Pink);
                }
                if (look.ear == RatLook.EarType.Pendiente)   // aro de oro
                {
                    int ex0 = Mathf.RoundToInt(earX + er * 0.3f), ey0 = Mathf.RoundToInt(earY - er * 0.9f);
                    Set(mat, shade, ex0, ey0, Gold, 0); Set(mat, shade, ex0, ey0 - 1, Gold, 0); Set(mat, shade, ex0 + 1, ey0 - 1, Gold, 1);
                }
                if (look.ear == RatLook.EarType.Rota)
                {
                    // mordisco en pico, arriba
                    int bx0 = Hi(earX + er * 0.35f), by0 = Mathf.CeilToInt((earY + er) * K);
                    for (int d = 0; d < 4; d++) PxRect(mat, shade, bx0 - (3 - d) / 2, by0 - d, 4 - d, 1, Empty);
                    Px(mat, shade, bx0, by0 - 4, Blood, 0, onlyIfSolid: true);
                }
            }
            else if (!a.naked)   // oreja arrancada: muñón con costra
                Dot(mat, shade, hx - a.hrx * 0.8f, hy + a.hry * 0.75f, 1f, Scar);

            // --- Cabeza y hocico ---
            float snx = hx + a.hrx * 0.93f;
            Ellipse(mat, shade, hx, hy, a.hrx, a.hry, Fur);
            Ellipse(mat, shade, snx, hy - 1.2f, a.snoutLen, a.snoutRy, Fur);
            Ellipse(mat, shade, snx + 0.4f, hy - 1.2f - a.snoutRy * 0.55f, a.snoutLen * 0.63f, 1.0f, Belly);   // mentón
            float noseX = snx + a.snoutLen - 0.2f;
            Dot(mat, shade, noseX, hy - 0.8f, a.naked ? 1.3f : 1.1f, Pink);
            if (hurt)   // boca abierta gritando
            {
                int my = Mathf.RoundToInt(hy - 2.2f);
                Set(mat, shade, Mathf.RoundToInt(snx + 1), my, Brow, 0); Set(mat, shade, Mathf.RoundToInt(snx + 2), my, Brow, 0);
                Set(mat, shade, Mathf.RoundToInt(snx + 2), my - 1, Blood, 0);
            }
            if (a.naked)   // arrugas en la cara
            {
                Set(mat, shade, Mathf.RoundToInt(hx - 1), Mathf.RoundToInt(hy + 1), Wrinkle, 0);
                Set(mat, shade, Mathf.RoundToInt(hx - 2), Mathf.RoundToInt(hy), Wrinkle, 0);
                Set(mat, shade, Mathf.RoundToInt(hx - 1), Mathf.RoundToInt(hy - 2), Wrinkle, 0);
            }

            // --- Dientes ---
            if (!a.naked && !hurt) Mouth(mat, shade, a, snx, hy, noseX);   // 0.99.9: la raja de la boca y la quijada
            int ty = Mathf.RoundToInt(hy - 1.2f - a.snoutRy - 0.1f);
            int tx = Mathf.RoundToInt(snx + 1);
            if (b.teeth != RatBuild.TeethNormal) TeethB(pen, b.teeth, Hi(snx - 1.6f), Hi(noseX - 0.6f), Hi(tx), Hi(ty) + 1);
            else if (a.naked)
            {
                // Rata topo: paletas ENORMES que salen del hocico
                int fx = Mathf.RoundToInt(noseX) - 1;
                for (int k = 0; k < 4; k++) { Set(mat, shade, fx, ty + 1 - k, Teeth, 0); Set(mat, shade, fx + 1, ty + 1 - k, Teeth, 0); }
                if (look.goldTooth) { Set(mat, shade, fx + 1, ty - 1, Gold, 0); Set(mat, shade, fx + 1, ty - 2, Gold, 0); }
            }
            else if (look.mouth == RatLook.MouthType.Mellada)
            {
                Fang(mat, shade, Hi(tx), Hi(ty) + 1, 2, 4, Teeth);
                Fang(mat, shade, Hi(tx + 3), Hi(ty) + 1, 2, 2, look.goldTooth ? Gold : Teeth);
            }
            else
            {
                Fang(mat, shade, Hi(tx), Hi(ty) + 1, 2, 4, Teeth);
                Fang(mat, shade, Hi(tx) + 2, Hi(ty) + 1, 2, 2, look.goldTooth ? Gold : Teeth);
            }

            // --- Marcas en la cara ---
            int sy = Mathf.RoundToInt(hy - 1f);
            int cheekX = Mathf.RoundToInt(hx - 1);
            if (look.mark == RatLook.MarkType.Cicatriz)
            {
                Set(mat, shade, cheekX, sy + 1, Scar, 0); Set(mat, shade, cheekX + 1, sy, Scar, 0); Set(mat, shade, cheekX + 2, sy - 1, Scar, 0);
            }
            else if (look.mark == RatLook.MarkType.PinturaGuerra)   // dos rayas del color del equipo
            {
                for (int k = 0; k < 3; k++) { Set(mat, shade, cheekX + k, sy, Band, 0, onlyIfSolid: true); Set(mat, shade, cheekX + k, sy - 2, Band, 0, onlyIfSolid: true); }
            }
            else if (look.mark == RatLook.MarkType.Quemadura)
            {
                Set(mat, shade, cheekX - 1, sy, Spot, 0, onlyIfSolid: true); Set(mat, shade, cheekX, sy, Scar, 0, onlyIfSolid: true);
                Set(mat, shade, cheekX, sy + 1, Spot, 0, onlyIfSolid: true); Set(mat, shade, cheekX - 1, sy - 1, Scar, 0, onlyIfSolid: true);
                Set(mat, shade, cheekX + 1, sy - 1, Spot, 0, onlyIfSolid: true);
            }
            else if (look.mark == RatLook.MarkType.Puntos)   // costura de Frankenstein
            {
                for (int k = 0; k < 4; k++)
                {
                    Set(mat, shade, cheekX - 1 + k, sy + 2 - (k / 2), Scar, 0);
                    if (k % 2 == 0) { Set(mat, shade, cheekX - 1 + k, sy + 3 - (k / 2), Brow, 0); Set(mat, shade, cheekX - 1 + k, sy + 1 - (k / 2), Brow, 0); }
                }
            }

            // --- Boca: cigarro / puro ---
            bool masked = look.hat == RatLook.HatType.MascaraGas;
            if (!masked && !a.naked && !hurt)
            {
                int cy = Mathf.RoundToInt(hy - 1.2f - a.snoutRy * 0.6f);
                int cx = Mathf.RoundToInt(noseX - 1);
                if (look.mouth == RatLook.MouthType.Cigarro)
                {
                    for (int k = 0; k < 4; k++) Set(mat, shade, cx + k, cy - (k >= 2 ? 1 : 0), Cig, 0);
                    Set(mat, shade, cx + 4, cy - 1, Ember, 0);
                }
                else if (look.mouth == RatLook.MouthType.Puro)
                {
                    for (int k = 0; k < 4; k++) { Set(mat, shade, cx + k, cy, Cigar, 0); Set(mat, shade, cx + k, cy - 1, Cigar, -1); }
                    Set(mat, shade, cx + 4, cy, Ember, 0); Set(mat, shade, cx + 4, cy - 1, Ember, 0);
                    Set(mat, shade, cx + 1, cy, Band, 0);   // anilla del puro (color de equipo)
                }
                else if (look.mouth == RatLook.MouthType.Pipa)
                {
                    for (int k = 0; k < 3; k++) Set(mat, shade, cx + k, cy, Wood, 0);
                    Rect(mat, shade, cx + 3, cy, 2, 3, Wood, -1);
                    Set(mat, shade, cx + 3, cy + 3, Ember, 0); Set(mat, shade, cx + 4, cy + 3, Brow, 0);
                }
                else if (look.mouth == RatLook.MouthType.Espiga)   // brizna de trigo
                {
                    for (int k = 0; k < 5; k++) Set(mat, shade, cx + k, cy - 1 + k / 2, Brass, 0);
                    Set(mat, shade, cx + 5, cy + 2, Brass, 1); Set(mat, shade, cx + 5, cy + 1, Brass, 1);
                }
                else if (look.mouth == RatLook.MouthType.Lengua)   // lengua fuera
                {
                    Set(mat, shade, cx, cy - 1, Red, 0); Set(mat, shade, cx, cy - 2, Red, -1); Set(mat, shade, cx + 1, cy - 1, Red, 0);
                }
                else if (look.mouth == RatLook.MouthType.Mostacho)   // mostacho de general
                {
                    int my0 = Mathf.RoundToInt(hy - 1.4f);
                    for (int k = -2; k <= 2; k++) Set(mat, shade, Mathf.RoundToInt(noseX) - 1 + k, my0 - (Mathf.Abs(k) == 2 ? 1 : 0), Brow, 0);
                    Set(mat, shade, Mathf.RoundToInt(noseX) - 4, my0 - 2, Brow, 0); Set(mat, shade, Mathf.RoundToInt(noseX) + 2, my0 - 2, Brow, 0);
                }
            }

            if (weird) NoseB(pen, b.nose, noseX, hy, w);
            DrawMouth099(mat, shade, style, a, hx, hy, noseX);   // 0.99: bigotes, barbas, cosas en la boca

            // --- Ojo ---
            int ey = Mathf.RoundToInt(hy - 0.2f + (a.naked ? 0.8f : 0f));
            int exx = Mathf.RoundToInt(hx + 2f - (a.naked ? 0.5f : 0f));
            if (masked)
            {
                // MÁSCARA DE GAS: goma sobre el hocico, ojo de cristal y filtro colgando
                Ellipse(mat, shade, snx + 0.6f, hy - 1.4f, a.snoutLen * 0.85f, a.snoutRy + 0.4f, Rubber);
                Dot(mat, shade, exx + 0.4f, ey + 0.2f, 1.6f, Brass);
                Dot(mat, shade, exx + 0.4f, ey + 0.2f, 1.0f, Glass);
                if (hurt) Set(mat, shade, exx, ey, Blood, 0);
                int fx = Mathf.RoundToInt(snx + 1), fy = Mathf.RoundToInt(hy - 1.2f - a.snoutRy - 1.5f);
                Rect(mat, shade, fx, fy - 2, 3, 3, Leather, 0);
                Set(mat, shade, fx + 1, fy - 3, Brass, 0);
            }
            else if (b.Has(RatBuild.OddStalks)) { }   // los lleva en antenas
            else if (b.eyeType != RatBuild.EyeLook) EyeB(pen, Hi(exx), Hi(ey), b.eyeType, blink, hurt);
            else if (a.naked)
            {
                Set(mat, shade, exx, ey, blink || hurt ? Wrinkle : Brow, 0);   // ojillos diminutos
            }
            else if (look.eye == RatLook.EyeType.Parche)
            {
                Set(mat, shade, exx, ey, Patch, 0); Set(mat, shade, exx + 1, ey, Patch, 0);
                Set(mat, shade, exx, ey + 1, Patch, 0); Set(mat, shade, exx + 1, ey + 1, Patch, 0);
                for (int k = 1; k <= 4; k++) Set(mat, shade, exx - k, ey + 1 + (k > 2 ? 1 : 0), Patch, 0);   // cinta
            }
            else
            {
                int e0 = Hi(exx), e1 = Hi(ey);   // el ojo ocupa 3×3 píxeles reales (2×2 casillas)
                if (look.eye != RatLook.EyeType.Loco) Scowl(mat, shade, e0, e1, look.eye == RatLook.EyeType.Cejijunta);
                if (blink || hurt)
                {
                    PxRect(mat, shade, e0 - 1, e1 + (hurt ? 0 : 1), 5, 1, Brow);
                    if (hurt) { Px(mat, shade, e0, e1 + 1, Brow); Px(mat, shade, e0 + 1, e1 + 2, Brow); Px(mat, shade, e0 + 2, e1 + 1, Brow); Px(mat, shade, e0 + 4, e1, Fur, -1, onlyIfSolid: true); }
                }
                else if (look.eye == RatLook.EyeType.Demonio)   // ojos rojos que brillan
                {
                    PxRect(mat, shade, e0, e1, 3, 2, Red, 1); PxRect(mat, shade, e0, e1 + 2, 2, 1, Red);
                    Px(mat, shade, e0 + 1, e1 + 1, Lamp, 1); Px(mat, shade, e0 - 1, e1, Red, -1);
                }
                else if (look.eye == RatLook.EyeType.Loco)   // ojo saltón de loco
                {
                    // ojo como un plato, con su cerco negro, venillas y la pupila bailando
                    PxRect(mat, shade, e0 - 2, e1 - 2, 7, 9, Brow); PxRect(mat, shade, e0 - 3, e1 - 1, 9, 7, Brow);
                    PxRect(mat, shade, e0 - 1, e1 - 1, 5, 7, Eye); PxRect(mat, shade, e0 - 2, e1, 7, 5, Eye);
                    PxRect(mat, shade, e0 + 1, e1 + 2, 2, 2, Pupil);
                    Px(mat, shade, e0 - 2, e1 + 1, Blood); Px(mat, shade, e0 - 1, e1 + 1, Blood, 1); Px(mat, shade, e0 + 3, e1 + 4, Blood, 1); Px(mat, shade, e0, e1 + 5, Blood, 1);
                    Scowl(mat, shade, e0, e1 + 4, false);
                }
                else
                {
                    PxRect(mat, shade, e0, e1, 3, 2, Eye); PxRect(mat, shade, e0, e1 + 2, 2, 1, Eye);
                    PxRect(mat, shade, e0 + 2, e1, 1, 2, Pupil);
                    Px(mat, shade, e0 - 1, e1, Blood); Px(mat, shade, e0 + 3, e1, Blood, -1, onlyIfSolid: true);
                    if (look.eye == RatLook.EyeType.Monoculo)
                    {
                        Set(mat, shade, exx + 2, ey, Gold, 0); Set(mat, shade, exx + 2, ey + 1, Gold, 0);
                        Set(mat, shade, exx - 1, ey + 1, Gold, 0); Set(mat, shade, exx, ey - 1, Gold, 0); Set(mat, shade, exx + 1, ey - 1, Gold, 0);
                        for (int k = 1; k <= 3; k++) Set(mat, shade, exx - 1, ey - k - 1, Gold, 0, onlyEmpty: true);   // cadenita
                    }
                }
            }

            if (sEye > 0 && !headHurt && !masked && !b.Has(RatBuild.OddStalks)) SewnEye(pen, Hi(exx), Hi(ey), sEye, blink || hurt);   // 1.0
            if (drawFace != Face.None && !masked && gFace == G.None)   // 1.0: la cara que está poniendo
            {
                if (!a.naked && !headHurt && !b.Has(RatBuild.OddStalks)) FaceEyes(mat, shade, Hi(exx), Hi(ey), drawFace);
                FaceMouth(mat, shade, Hi(snx), Hi(hy - 2.2f), drawFace);
            }

            // --- 0.24: más ojos (sobre lo anterior) ---
            if (!masked && !a.naked)
            {
                if (look.eye == RatLook.EyeType.Gafas)   // gafas de aviador
                {
                    for (int dx = -1; dx <= 2; dx++) { Set(mat, shade, exx + dx, ey + 2, Brass, 0); Set(mat, shade, exx + dx, ey - 1, Brass, -1); }
                    Set(mat, shade, exx - 1, ey, Brass, 0); Set(mat, shade, exx - 1, ey + 1, Brass, 0); Set(mat, shade, exx + 2, ey, Brass, 0); Set(mat, shade, exx + 2, ey + 1, Brass, 0);
                    Set(mat, shade, exx, ey, Glass, 1); Set(mat, shade, exx + 1, ey, Glass, 0); Set(mat, shade, exx, ey + 1, Glass, 0); Set(mat, shade, exx + 1, ey + 1, Glass, 0);
                    for (int x = Mathf.RoundToInt(hx - a.hrx); x < exx - 1; x++) Set(mat, shade, x, ey + 1, Leather, 0, onlyIfSolid: true);
                }
            }

            if (weird)
            {
                if (b.eyes > 0 && !masked && !b.Has(RatBuild.OddStalks)) ExtraEyes(pen, Hi(exx), Hi(ey), b.eyes);
                HeadOdds(pen, b, a, hx, hy, Hi(exx), Hi(ey), w);
            }
            if (iOut.hidesHead) { System.Array.Copy(keepM, mat, mat.Length); System.Array.Copy(keepS, shade, shade.Length); }
            if (gOut != G.None) { Wear(RatStyle.Slot.Outfit); DrawOutfit(z, gOut, Phase.Head); }
            if (gFace != G.None) { Wear(RatStyle.Slot.Face); DrawPlague(z); }
            else if (!masked && !iOut.hidesHead) DrawFace099(mat, shade, style, a, hx, hy, exx, ey, noseX);   // 0.99: gafas, máscaras...

            // --- 0.24: estampados del pelaje ---
            FurPattern(mat, shade, look, rng);
            DrawPattern099(mat, shade, style, a, bob);   // 0.99

            // --- Casco / gorro ---
            // 1.0: ni casco de serie si la ropa ya tapa la cabeza o si lo taparía (cuernos, sesos...)
            bool bare = iOut.noLookHat || gFace == G.Peste || b.Has(RatBuild.OddHorns) || b.Has(RatBuild.OddBrains) || b.Has(RatBuild.OddUnicorn) || b.Has(RatBuild.OddStalks);
            if (gHat != G.None) { Wear(RatStyle.Slot.Hat); DrawHatG(z, gHat); }
            else if (!DrawHat099(mat, shade, style, a, hx, hy) && !bare) DrawHat(mat, shade, look, a, hx, hy);   // 0.99: el nuevo manda
            if (b.Has(RatBuild.OddKnife)) StuckKnife(pen, a, a.by + bob);

            // --- Bigotes ---
            if (!masked && !iOut.hidesHead && gOut != G.Buzo && gFace != G.Peste && b.nose != RatBuild.NoseTrunk)
                Whiskers(mat, shade, noseX, hy, a.naked ? 3 : 5);

            // --- TUERTA: venda ensangrentada cruzando la cabeza sobre el ojo ---
            if (headHurt)
            {
                int x0 = Mathf.RoundToInt(hx - a.hrx - 0.5f);
                for (int x = x0; x <= exx + 1; x++)
                {
                    Set(mat, shade, x, ey + 1, Bandage, 0, onlyIfSolid: true);
                    Set(mat, shade, x, ey, Bandage, (sbyte)(x % 3 == 0 ? -1 : 0), onlyIfSolid: true);
                }
                Set(mat, shade, exx, ey, Blood, 0); Set(mat, shade, exx + 1, ey, Blood, 0); Set(mat, shade, exx, ey + 1, Blood, -1);
                Set(mat, shade, exx, ey - 1, Blood, 0, onlyIfSolid: true); Set(mat, shade, exx, ey - 2, Blood, -1, onlyIfSolid: true);
                Set(mat, shade, x0 - 1, ey, Bandage, 0); Set(mat, shade, x0 - 2, ey - 1, Bandage, 0);   // nudo que cuelga
            }

            // --- HERIDAS y SALPICADURAS (0.99.9: ver RatAppearance.Wounds.cs) ---
            if (wound > 0) DrawWounds(mat, shade, look, a, bob, snx, hy, wound);
            if (splat > 0) DrawSplatter(mat, shade, look, splat);

            if (inj.sewn >> 48 != 0) DrawVeteran(pen, a, hx, hy, a.by + bob, (int)(inj.sewn >> 48));   // 1.0: cicatrices y medallas
            if (inj.stuck != 0) DrawStuck(pen, a, hx, hy, a.by + bob, inj.stuck);   // 1.0: lo que lleva clavado

            // --- A RASTRAS: sin patas, la panza va pegada al suelo ---
            if (crawl)
            {
                int drop = Mathf.RoundToInt(Mathf.Max(1, a.legH) * K);
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        int src = (y + drop) * S + x, dst = y * S + x;
                        bool inside = y + drop < S && y >= OY;
                        mat[dst] = inside ? mat[src] : Empty;
                        shade[dst] = inside ? shade[src] : (sbyte)0;
                    }
            }

            return (mat, shade);
        }

        /// <summary>0.24: rayas, manchas, carne de zombi o brasas sobre el pelaje.</summary>
        private static void FurPattern(byte[] mat, sbyte[] shade, RatLook look, System.Random rng)
        {
            if (look.body == RatLook.BodyType.Topo) return;
            switch (look.fur)
            {
                case RatLook.FurType.Atigrada:
                    for (int y = 0; y < U; y++)
                        for (int x = 0; x < U; x++)
                            if (At(mat, x, y) == Fur && ((x * 2 + y) % 7 == 0 || (x * 2 + y) % 7 == 1)) Set(mat, shade, x, y, Spot, 0);
                    break;
                case RatLook.FurType.Manchada:
                    for (int k = 0; k < 5; k++)
                    {
                        int cx = 6 + rng.Next(20), cy = 4 + rng.Next(20);
                        float r = 1.4f + (float)rng.NextDouble() * 1.8f;
                        for (int y = cy - 3; y <= cy + 3; y++)
                            for (int x = cx - 3; x <= cx + 3; x++)
                                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) Set(mat, shade, x, y, Spot, 0, onlyIf: Fur);
                    }
                    break;
                case RatLook.FurType.Zombi:   // carne al aire y algún hueso
                    for (int k = 0, tries = 0; k < 6 && tries < 300; tries++)
                    {
                        int x = rng.Next(U), y = rng.Next(3, U);
                        if (At(mat, x, y) != Fur) continue;
                        Set(mat, shade, x, y, k % 3 == 0 ? Bone : Spot, 0);
                        if (k % 2 == 0) Set(mat, shade, x + 1, y, Spot, -1, onlyIf: Fur);
                        k++;
                    }
                    break;
                case RatLook.FurType.Leopardo:   // 0.50: rosetas (anillo oscuro con el centro claro)
                    for (int k = 0; k < 9; k++)
                    {
                        int cx = 5 + rng.Next(22), cy = 3 + rng.Next(22);
                        for (int y = cy - 2; y <= cy + 2; y++)
                            for (int x = cx - 2; x <= cx + 2; x++)
                            {
                                int d2 = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                                if (d2 >= 2 && d2 <= 5 && (x + y) % 3 != 0) Set(mat, shade, x, y, Spot, 0, onlyIf: Fur);
                            }
                    }
                    break;
                case RatLook.FurType.Cebra:   // rayas negras onduladas
                    for (int y = 0; y < U; y++)
                        for (int x = 0; x < U; x++)
                            if (At(mat, x, y) == Fur && ((x + Mathf.RoundToInt(Mathf.Sin(y * 0.6f) * 1.5f)) % 4 == 0)) Set(mat, shade, x, y, Spot, 0);
                    break;
                case RatLook.FurType.Chamuscada:   // brasas que aún brillan
                    for (int k = 0, tries = 0; k < 4 && tries < 300; tries++)
                    {
                        int x = rng.Next(U), y = rng.Next(3, U);
                        if (At(mat, x, y) != Fur) continue;
                        Set(mat, shade, x, y, Spot, 0);
                        k++;
                    }
                    break;
            }
            Pattern050(mat, shade, look, rng);   // 0.50: el patrón pintado
        }

        /// <summary>0.24: medalla, cartuchera, mochila, collar, pajarita o cantimplora.</summary>
        private static void DrawAccessory(byte[] mat, sbyte[] shade, RatLook look, Anat a, float hx, float hy, int bob)
        {
            float cxB = a.bx + a.bdx, cyB = a.by + bob;
            float nx = hx - a.hrx * 0.55f, ny = hy - a.hry * 0.8f;
            switch (look.acc)
            {
                case RatLook.AccessoryType.Medalla:
                    {
                        int mx = Mathf.RoundToInt(cxB + 0.5f), my = Mathf.RoundToInt(cyB + a.bry * 0.35f);
                        Set(mat, shade, mx, my + 1, Band, 0); Set(mat, shade, mx + 1, my + 1, BandD, 0);
                        Set(mat, shade, mx, my, Gold, 1); Set(mat, shade, mx + 1, my, Gold, 0); Set(mat, shade, mx, my - 1, Gold, -1);
                    }
                    break;
                case RatLook.AccessoryType.Cartuchera:   // bandolera cruzada con balas
                    for (float t = 0f; t <= 1f; t += 0.06f)
                    {
                        float x = Mathf.Lerp(a.bx + a.brx * 0.55f, a.bx - a.brx * 0.65f, t);
                        float y = Mathf.Lerp(cyB + a.bry * 0.75f, cyB - a.bry * 0.55f, t);
                        int ix = Mathf.RoundToInt(x), iy = Mathf.RoundToInt(y);
                        Set(mat, shade, ix, iy, Leather, 0, onlyIfSolid: true);
                        if (Mathf.RoundToInt(t * 16) % 3 == 0) Set(mat, shade, ix, iy + 1, Brass, 1, onlyIfSolid: true);
                    }
                    break;
                case RatLook.AccessoryType.Mochila:
                    {
                        int x0 = Mathf.RoundToInt(a.bx - a.brx - 1.5f), y0 = Mathf.RoundToInt(cyB - 1f);
                        Rect(mat, shade, x0, y0, 4, 5, Hide, 0);
                        for (int y = y0; y < y0 + 5; y++) Set(mat, shade, x0, y, Hide, -1);
                        for (int x = x0; x < x0 + 4; x++) Set(mat, shade, x, y0 + 3, Leather, 0);
                        Set(mat, shade, x0 + 2, y0 + 2, Brass, 0);
                    }
                    break;
                case RatLook.AccessoryType.Collar:   // collar de pinchos
                    for (int k = -2; k <= 2; k++)
                    {
                        int x = Mathf.RoundToInt(nx + k), y = Mathf.RoundToInt(ny + 0.4f);
                        Set(mat, shade, x, y, Leather, 0);
                        if (k % 2 == 0) Set(mat, shade, x, y - 1, Metal, 1);
                    }
                    break;
                case RatLook.AccessoryType.Pajarita:
                    {
                        int px = Mathf.RoundToInt(nx + 2.2f), py = Mathf.RoundToInt(ny - 0.6f);
                        Set(mat, shade, px, py, BandD, 0);
                        Set(mat, shade, px - 1, py, Band, 0); Set(mat, shade, px - 2, py + 1, Band, 0); Set(mat, shade, px - 2, py - 1, Band, 0); Set(mat, shade, px - 2, py, Band, 0);
                        Set(mat, shade, px + 1, py, Band, 0); Set(mat, shade, px + 2, py + 1, Band, 0); Set(mat, shade, px + 2, py - 1, Band, 0); Set(mat, shade, px + 2, py, Band, 0);
                    }
                    break;
                case RatLook.AccessoryType.Cantimplora:
                    Dot(mat, shade, a.bx - a.brx * 0.3f, cyB - a.bry * 0.55f, 1.6f, Metal);
                    Set(mat, shade, Mathf.RoundToInt(a.bx - a.brx * 0.3f), Mathf.RoundToInt(cyB - a.bry * 0.55f + 1.6f), Leather, 0);
                    break;
            }
        }

        /// <summary>Muñón de pata: un trocito de muslo con venda empapada.</summary>
        private static void LegStump(byte[] mat, sbyte[] shade, int x, int legH, int footLift)
        {
            // 0.99.9: hueso astillado en el centro, carne alrededor y goteo
            int x0 = Hi(x), w = Hi(x + 2) - x0, top = Hi(2 + footLift + legH);
            PxRect(mat, shade, x0, top - 3, w, 3, Fur);
            PxRect(mat, shade, x0 - 1, top - 4, w + 2, 2, Bandage);
            Px(mat, shade, x0, top - 4, Blood, 1); Px(mat, shade, x0 + 2, top - 3, Blood);
            PxRect(mat, shade, x0, top - 5, w, 1, Red);
            PxRect(mat, shade, x0 + 1, top - 7, 1, 3, Bone, 1);
            Px(mat, shade, x0, top - 6, Blood, 0, onlyEmpty: true);
            for (int k = 0; k < 3; k++) Px(mat, shade, x0 + w - 1, top - 6 - k, Blood, (sbyte)(k == 2 ? 1 : 0), onlyEmpty: true);
        }

        private static void DrawHat(byte[] mat, sbyte[] shade, RatLook look, Anat a, float hx, float hy)
        {
            float domeX = hx - 0.4f, domeY = hy + a.hry * 0.55f;
            float rx = Mathf.Max(a.hrx, 4.6f);
            switch (look.hat)
            {
                case RatLook.HatType.Adrian:   // francés: más alto, con cresta
                    Dome(mat, shade, domeX, domeY, rx * 0.95f, 3.6f, Helmet);
                    for (float x = domeX - rx * 0.6f; x <= domeX + rx * 0.5f; x += 1f)
                    {
                        float dx = (x - domeX) / (rx * 0.95f);
                        int top = Mathf.RoundToInt(domeY + 3.6f * Mathf.Sqrt(Mathf.Max(0f, 1f - dx * dx)));
                        Set(mat, shade, Mathf.RoundToInt(x), top, Helmet, 1);
                    }
                    for (int x = Mathf.RoundToInt(domeX - rx - 1); x <= Mathf.RoundToInt(domeX + rx + 2); x++) Set(mat, shade, x, Mathf.RoundToInt(domeY), Helmet, -1);
                    for (int x = Mathf.RoundToInt(domeX - rx * 0.6f); x <= Mathf.RoundToInt(domeX + rx * 0.6f); x++) Set(mat, shade, x, Mathf.RoundToInt(domeY) + 1, Band, 0);
                    break;
                case RatLook.HatType.Pickelhaube:   // alemán de cuero con pincho (ridículo)
                    Dome(mat, shade, domeX, domeY, rx * 0.9f, 3.2f, Leather);
                    {
                        int sx = Mathf.RoundToInt(domeX), top = Mathf.RoundToInt(domeY + 3.2f);
                        for (int k = 1; k <= 4; k++) Set(mat, shade, sx, top + k, Brass, k == 4 ? (sbyte)1 : (sbyte)0);
                        Set(mat, shade, sx - 1, top + 1, Brass, 0); Set(mat, shade, sx + 1, top + 1, Brass, 0);
                        Set(mat, shade, Mathf.RoundToInt(domeX + rx * 0.6f), Mathf.RoundToInt(domeY + 1.5f), Brass, 0);   // placa
                    }
                    for (int x = Mathf.RoundToInt(domeX + rx * 0.3f); x <= Mathf.RoundToInt(domeX + rx + 2); x++) Set(mat, shade, x, Mathf.RoundToInt(domeY), Leather, -1);   // visera
                    for (int x = Mathf.RoundToInt(domeX - rx * 0.8f); x <= Mathf.RoundToInt(domeX + rx * 0.4f); x++) Set(mat, shade, x, Mathf.RoundToInt(domeY) + 1, Band, 0);
                    break;
                case RatLook.HatType.Gorra:   // gorra de plato, con la parte de arriba del color del equipo
                    {
                        int by = Mathf.RoundToInt(domeY);
                        for (int x = Mathf.RoundToInt(domeX - rx * 0.8f); x <= Mathf.RoundToInt(domeX + rx * 0.7f); x++)
                        {
                            Set(mat, shade, x, by, Helmet, -1); Set(mat, shade, x, by + 1, Helmet, 0);
                        }
                        for (int x = Mathf.RoundToInt(domeX - rx * 1.05f); x <= Mathf.RoundToInt(domeX + rx * 0.9f); x++)
                        {
                            Set(mat, shade, x, by + 2, Band, 0); Set(mat, shade, x, by + 3, x < domeX ? Band : BandD, 0);
                        }
                        for (int x = Mathf.RoundToInt(domeX + rx * 0.7f); x <= Mathf.RoundToInt(domeX + rx + 2); x++) Set(mat, shade, x, by - 1, Leather, 0);   // visera
                        Set(mat, shade, Mathf.RoundToInt(domeX + rx * 0.5f), by + 1, Brass, 0);   // insignia
                    }
                    break;
                case RatLook.HatType.Panuelo:   // pañuelo atado del color del equipo
                    Dome(mat, shade, domeX, domeY - 0.3f, rx * 0.95f, 2.6f, Band);
                    {
                        int kx = Mathf.RoundToInt(domeX - rx * 0.95f), ky = Mathf.RoundToInt(domeY);
                        Set(mat, shade, kx - 1, ky, BandD, 0); Set(mat, shade, kx - 2, ky - 1, BandD, 0); Set(mat, shade, kx - 2, ky + 1, Band, 0);
                        Set(mat, shade, kx - 3, ky - 2, Band, 0);
                        for (int k = 0; k < 3; k++) Set(mat, shade, Mathf.RoundToInt(domeX - 1 + k * 2), ky + 1, BandD, 0);   // lunares
                    }
                    break;
                case RatLook.HatType.Ninguno: break;
                case RatLook.HatType.Boina:   // boina del color del equipo, ladeada
                    Dome(mat, shade, domeX - 0.6f, domeY - 0.2f, rx * 1.05f, 2.2f, Band);
                    Set(mat, shade, Mathf.RoundToInt(domeX - 0.6f), Mathf.RoundToInt(domeY + 2.2f), BandD, 0);   // rabito
                    for (int x = Mathf.RoundToInt(domeX - rx * 1.1f); x <= Mathf.RoundToInt(domeX + rx * 0.6f); x++) Set(mat, shade, x, Mathf.RoundToInt(domeY - 0.2f), BandD, -1);
                    break;
                case RatLook.HatType.Chistera:   // sombrero de copa
                    {
                        int by = Mathf.RoundToInt(domeY);
                        int x0 = Mathf.RoundToInt(domeX - rx * 0.62f), x1 = Mathf.RoundToInt(domeX + rx * 0.62f);
                        for (int x = Mathf.RoundToInt(domeX - rx * 1.05f); x <= Mathf.RoundToInt(domeX + rx * 1.05f); x++) Set(mat, shade, x, by, Felt, -1);
                        for (int y = by + 1; y <= by + 6; y++)
                            for (int x = x0; x <= x1; x++) Set(mat, shade, x, y, y == by + 1 ? Band : Felt, (sbyte)(x == x0 ? 1 : x == x1 ? -1 : 0));
                    }
                    break;
                case RatLook.HatType.Bicornio:   // de Napoleón
                    Dome(mat, shade, domeX, domeY, rx * 1.45f, 3.0f, Felt);
                    for (int x = Mathf.RoundToInt(domeX - rx * 1.4f); x <= Mathf.RoundToInt(domeX + rx * 1.4f); x++) Set(mat, shade, x, Mathf.RoundToInt(domeY), Gold, 0);
                    Set(mat, shade, Mathf.RoundToInt(domeX), Mathf.RoundToInt(domeY + 1.5f), Band, 0);   // escarapela
                    break;
                case RatLook.HatType.Minero:   // casco de minero con lámpara
                    Dome(mat, shade, domeX, domeY, rx * 0.95f, 3.2f, Helmet);
                    for (int x = Mathf.RoundToInt(domeX - rx - 1); x <= Mathf.RoundToInt(domeX + rx + 1); x++) Set(mat, shade, x, Mathf.RoundToInt(domeY), Helmet, -1);
                    {
                        int lx = Mathf.RoundToInt(domeX + rx * 0.7f), ly = Mathf.RoundToInt(domeY + 1.4f);
                        Set(mat, shade, lx, ly, Metal, 0); Set(mat, shade, lx + 1, ly, Lamp, 1); Set(mat, shade, lx + 1, ly + 1, Lamp, 0);
                    }
                    break;
                case RatLook.HatType.Corona:   // corona de oro con rubí
                    {
                        int by = Mathf.RoundToInt(domeY);
                        int x0 = Mathf.RoundToInt(domeX - rx * 0.75f), x1 = Mathf.RoundToInt(domeX + rx * 0.75f);
                        for (int x = x0; x <= x1; x++)
                        {
                            Set(mat, shade, x, by, Gold, -1); Set(mat, shade, x, by + 1, Gold, 0);
                            if ((x - x0) % 2 == 0) { Set(mat, shade, x, by + 2, Gold, 1); Set(mat, shade, x, by + 3, Gold, 1); }
                        }
                        Set(mat, shade, Mathf.RoundToInt(domeX), by + 1, Red, 1);
                    }
                    break;
                case RatLook.HatType.Vaquero:   // sombrero vaquero
                    Dome(mat, shade, domeX, domeY + 0.4f, rx * 0.8f, 3.4f, Hide);
                    Set(mat, shade, Mathf.RoundToInt(domeX), Mathf.RoundToInt(domeY + 3.6f), Empty, 0);   // hundido
                    for (int x = Mathf.RoundToInt(domeX - rx * 1.7f); x <= Mathf.RoundToInt(domeX + rx * 1.7f); x++)
                    {
                        float dx = Mathf.Abs(x - domeX) / (rx * 1.7f);
                        Set(mat, shade, x, Mathf.RoundToInt(domeY + (dx > 0.8f ? 1 : 0)), Hide, -1);
                    }
                    for (int x = Mathf.RoundToInt(domeX - rx * 0.75f); x <= Mathf.RoundToInt(domeX + rx * 0.75f); x++) Set(mat, shade, x, Mathf.RoundToInt(domeY) + 1, Band, 0);
                    break;
                case RatLook.HatType.Fez:   // fez rojo con borla
                    {
                        int by = Mathf.RoundToInt(domeY);
                        for (int y = 0; y < 4; y++)
                        {
                            int half = Mathf.RoundToInt(rx * 0.6f) - y / 2;
                            for (int x = -half; x <= half; x++) Set(mat, shade, Mathf.RoundToInt(domeX) + x, by + y, Red, (sbyte)(x < 0 ? 1 : x == half ? -1 : 0));
                        }
                        Set(mat, shade, Mathf.RoundToInt(domeX), by + 4, Felt, 0);
                        Set(mat, shade, Mathf.RoundToInt(domeX) - 1, by + 4, Felt, 0); Set(mat, shade, Mathf.RoundToInt(domeX) - 2, by + 3, Felt, 0); Set(mat, shade, Mathf.RoundToInt(domeX) - 2, by + 2, Felt, 0);
                    }
                    break;
                case RatLook.HatType.Vikingo:   // casco con cuernos
                    Dome(mat, shade, domeX, domeY, rx * 0.95f, 3.2f, Helmet);
                    {
                        int by = Mathf.RoundToInt(domeY + 1.5f);
                        int lx = Mathf.RoundToInt(domeX - rx * 0.95f), rxx = Mathf.RoundToInt(domeX + rx * 0.95f);
                        for (int k = 0; k < 4; k++)
                        {
                            Set(mat, shade, lx - 1 - (k > 1 ? 1 : 0), by + k, Bone, (sbyte)(k == 3 ? 1 : 0));
                            Set(mat, shade, rxx + 1 + (k > 1 ? 1 : 0), by + k, Bone, (sbyte)(k == 3 ? 1 : -1));
                        }
                        for (int x = lx; x <= rxx; x++) Set(mat, shade, x, Mathf.RoundToInt(domeY), Brass, 0);
                    }
                    break;
                // 0.50
                case RatLook.HatType.Fiesta: case RatLook.HatType.Chef: case RatLook.HatType.Auriculares:
                case RatLook.HatType.Cono: case RatLook.HatType.Tiara:
                    DrawHat050(mat, shade, look, a, hx, hy, domeX, domeY, rx);
                    break;
                case RatLook.HatType.Lana:   // gorro de lana a rayas con pompón
                    Dome(mat, shade, domeX, domeY - 0.3f, rx * 0.95f, 3.4f, Band);
                    for (int x = Mathf.RoundToInt(domeX - rx); x <= Mathf.RoundToInt(domeX + rx); x++)
                    {
                        Set(mat, shade, x, Mathf.RoundToInt(domeY - 0.3f), Bandage, 0, onlyIf: Band);
                        Set(mat, shade, x, Mathf.RoundToInt(domeY + 1.7f), BandD, 0, onlyIf: Band);
                    }
                    Dot(mat, shade, domeX, domeY + 3.8f, 1.3f, Bandage);
                    break;
                default:   // BRODIE inglés (y el que lleva la máscara de gas): ala muy ancha
                    Dome(mat, shade, domeX + 0.2f, domeY, rx, 3.0f, Helmet);
                    {
                        int brimY = Mathf.RoundToInt(domeY);
                        int half = Mathf.RoundToInt(rx * 1.6f);
                        for (int x = Mathf.RoundToInt(hx) - half; x <= Mathf.RoundToInt(hx) + half - 1; x++) Set(mat, shade, x, brimY, Helmet, -1);
                        for (int x = Mathf.RoundToInt(hx - rx * 0.9f); x <= Mathf.RoundToInt(hx + rx * 0.8f); x++) Set(mat, shade, x, brimY + 1, Band, 0);
                        Set(mat, shade, Mathf.RoundToInt(hx - 1), brimY + 2, Empty, 0);   // abolladura
                    }
                    break;
            }
        }

        /// <summary>Media elipse (casco) con luz arriba-izquierda.</summary>
        private static void Dome(byte[] mat, sbyte[] shade, float cx, float cy, float rx, float ry, byte m)
        {
            cx *= K; cy *= K; rx *= K; ry *= K;
            for (int y = Mathf.FloorToInt(cy); y <= cy + ry + 1f; y++)
                for (int x = Mathf.FloorToInt(cx - rx - 1f); x <= cx + rx + 1f; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dy >= 0f && dx * dx + dy * dy <= 1f)
                        Px(mat, shade, x, y, m, (sbyte)(dx < -0.25f && dy > 0.4f ? 1 : dx > 0.4f ? -1 : 0));
                }
        }

        // ============================================================
        //  A COLOR
        // ============================================================
        private static Sprite ToSprite(byte[] mat, sbyte[] shade, RatLook look, Color32 team, Vector2? pivotPx = null, RatStyle? style = null)
        {
            return Crop(Colorize(mat, shade, look, team, style), pivotPx ?? new Vector2(PivotX * K + OX, PivotY * K + OY));
        }

        /// <summary>Del lienzo grande a un sprite: la ventana de siempre, estirada solo si hay dibujo fuera. <paramref name="pv"/> = pivote en píxeles del lienzo.</summary>
        private static Sprite Crop(Color32[] px, Vector2 pv)
        {
            int x0 = OX, y0 = OY, x1 = OX + S0, y1 = OY + S0;
            for (int y = 0; y < S && wide; y++)   // las normales, siempre del mismo tamaño
                for (int x = 0; x < S; x++)
                {
                    if (px[y * S + x].a == 0) continue;
                    if (x < x0) x0 = x; else if (x >= x1) x1 = x + 1;
                    if (y < y0) y0 = y; else if (y >= y1) y1 = y + 1;
                }
            int w = x1 - x0, h = y1 - y0;
            var cut = new Color32[w * h];
            for (int y = 0; y < h; y++) System.Array.Copy(px, (y + y0) * S + x0, cut, y * w, w);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(cut);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2((pv.x - x0) / w, (pv.y - y0) / h), PPU, 0, SpriteMeshType.FullRect);
        }

        /// <summary>De materiales a colores, con el contorno oscuro y el ribete del equipo.</summary>
        private static Color32[] Colorize(byte[] mat, sbyte[] shade, RatLook look, Color32 team, RatStyle? style = null)
        {
            var p = PaletteOf(look);
            var styleColors = style ?? RatStyle.None;   // 0.99
            // 1.0: colores de la barriga, la piel y los ojos
            var bc = styleColors.build;
            if (bc.bellyCol > 0) { p.belly = RatStyle.Palette[bc.bellyCol - 1]; p.bellyD = Darken(p.belly, 0.2f); }
            if (bc.skinCol > 0) { p.pink = RatStyle.Palette[bc.skinCol - 1]; p.pinkD = Darken(p.pink, 0.25f); }
            bool albino = look.fur == RatLook.FurType.Albina;
            Color32 eye = new Color32(226, 214, 160, 255), pupil = albino ? new Color32(220, 30, 40, 255) : new Color32(150, 18, 18, 255);
            if (bc.eyeCol > 0) eye = RatStyle.Palette[bc.eyeCol - 1];
            Color32 whisker = new Color32(176, 166, 150, 190);
            Color32 helmet, helmetL, helmetD;
            if (look.hat == RatLook.HatType.Adrian) { helmet = new Color32(98, 110, 130, 255); helmetL = new Color32(130, 142, 162, 255); helmetD = new Color32(66, 76, 94, 255); }
            else if (look.hat == RatLook.HatType.Minero) { helmet = new Color32(206, 170, 58, 255); helmetL = new Color32(236, 204, 92, 255); helmetD = new Color32(156, 122, 36, 255); }
            else if (look.hat == RatLook.HatType.Vikingo) { helmet = new Color32(130, 132, 138, 255); helmetL = new Color32(168, 170, 176, 255); helmetD = new Color32(90, 92, 98, 255); }
            else if (look.hat == RatLook.HatType.Gorra) { helmet = new Color32(104, 92, 64, 255); helmetL = new Color32(134, 120, 86, 255); helmetD = new Color32(72, 62, 42, 255); }
            else { helmet = new Color32(96, 96, 62, 255); helmetL = new Color32(126, 126, 84, 255); helmetD = new Color32(66, 66, 44, 255); }
            Color32 teeth = new Color32(226, 200, 96, 255), scar = new Color32(112, 42, 40, 255), mange = new Color32(176, 126, 116, 255);
            Color32 bandage = new Color32(204, 194, 164, 255), blood = new Color32(186, 20, 24, 255), bloodL = new Color32(226, 50, 42, 255), bloodD = new Color32(134, 10, 16, 255);
            Color32 cig = new Color32(230, 226, 214, 255), ember = new Color32(255, 128, 40, 255);
            Color32 brow = new Color32(36, 26, 24, 255), claw = new Color32(214, 204, 180, 255);
            Color32 wood = new Color32(128, 88, 50, 255), brass = new Color32(206, 166, 64, 255), leather = new Color32(52, 40, 34, 255);
            Color32 rubber = new Color32(92, 104, 80, 255), rubberL = new Color32(124, 136, 106, 255), glass = new Color32(170, 220, 214, 255);
            Color32 gold = new Color32(246, 204, 70, 255), wrinkle = new Color32(150, 96, 92, 255), cigar = new Color32(96, 60, 34, 255), cigarD = new Color32(70, 42, 24, 255);
            Color32 patch = new Color32(24, 20, 20, 255);
            Color32 band = team, bandD = Darken(team, 0.35f);
            Color32 outline = new Color32(20, 15, 16, 255);

            // 1.0: solo donde hay dibujo (el lienzo es grande y casi siempre va medio vacío)
            int bx0 = S, by0 = S, bx1 = -1, by1 = -1;
            for (int y = 0, i = 0; y < S; y++) for (int x = 0; x < S; x++, i++) if (mat[i] != Empty) { if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; if (y < by0) by0 = y; by1 = y; }
            bx0 = Mathf.Max(0, bx0 - 2); by0 = Mathf.Max(0, by0 - 2); bx1 = Mathf.Min(S - 1, bx1 + 2); by1 = Mathf.Min(S - 1, by1 + 2);

            var px = new Color32[S * S];
            for (int y = by0; y <= by1; y++)
            for (int i = y * S + bx0; i <= y * S + bx1; i++)
            {
                sbyte s = shade[i];
                px[i] = mat[i] switch
                {
                    Fur => s > 0 ? p.furL : s < 0 ? p.furD : p.fur,
                    Belly => s < 0 ? p.bellyD : p.belly,
                    Pink => s < 0 ? p.pinkD : p.pink,
                    Eye => eye,
                    Pupil => pupil,
                    Helmet => s > 0 ? helmetL : s < 0 ? helmetD : helmet,
                    Whisker => whisker,
                    Band => s < 0 ? bandD : band,
                    BandD => bandD,
                    Teeth => s < 0 ? new Color32(184, 146, 58, 255) : teeth,
                    Scar => scar,
                    Mange => mange,
                    Bandage => bandage,
                    Blood => s > 0 ? bloodL : s < 0 ? bloodD : blood,
                    Cig => cig,
                    Ember => ember,
                    Brow => brow,
                    Claw => claw,
                    Wood => wood,
                    Brass => s > 0 ? Lighten(brass, 0.3f) : brass,
                    Leather => s > 0 ? Lighten(leather, 0.25f) : leather,
                    Rubber => s > 0 ? rubberL : rubber,
                    Glass => glass,
                    Gold => gold,
                    Wrinkle => wrinkle,
                    Cigar => s < 0 ? cigarD : cigar,
                    Patch => patch,
                    Spot => s < 0 ? Darken(p.spot, 0.2f) : p.spot,
                    Bone => s > 0 ? new Color32(246, 240, 222, 255) : new Color32(222, 212, 186, 255),
                    Lamp => s > 0 ? new Color32(255, 250, 190, 255) : new Color32(255, 220, 110, 255),
                    Red => s > 0 ? new Color32(236, 54, 48, 255) : s < 0 ? new Color32(132, 24, 26, 255) : new Color32(186, 34, 34, 255),
                    Hide => s > 0 ? new Color32(176, 132, 82, 255) : s < 0 ? new Color32(112, 80, 48, 255) : new Color32(146, 106, 64, 255),
                    Felt => s > 0 ? new Color32(64, 58, 62, 255) : s < 0 ? new Color32(20, 18, 20, 255) : new Color32(38, 34, 38, 255),
                    Metal => s > 0 ? new Color32(196, 198, 204, 255) : new Color32(140, 142, 150, 255),
                    >= FreeBase => s > 0 ? freeL[mat[i]] : s < 0 ? freeD[mat[i]] : freeM[mat[i]],   // 1.0
                    _ => CosColor(mat[i], s, styleColors) ?? new Color32(0, 0, 0, 0),   // 0.99: objetos con su color
                };
            }
            // Contorno: todo píxel vacío que toca a uno relleno (no bigote)
            var outlined = (Color32[])px.Clone();
            for (int y = by0; y <= by1; y++)
                for (int x = bx0; x <= bx1; x++)
                {
                    int i = y * S + x;
                    if (mat[i] != Empty) continue;
                    if (Solid(mat, x - 1, y) || Solid(mat, x + 1, y) || Solid(mat, x, y - 1) || Solid(mat, x, y + 1))
                        outlined[i] = outline;
                }
            // 0.29: RIBETE del color del equipo por fuera del contorno: la rata se
            // separa del fondo (las oscuras ya no se pierden en la tierra) y se
            // sabe de qué equipo es de un vistazo.
            var rim = new Color32(Lighten(team, 0.15f).r, Lighten(team, 0.15f).g, Lighten(team, 0.15f).b, 150);
            var withRim = (Color32[])outlined.Clone();
            for (int y = by0; y <= by1; y++)
                for (int x = bx0; x <= bx1; x++)
                {
                    int i = y * S + x;
                    if (outlined[i].a != 0) continue;
                    bool near = (x > 0 && outlined[i - 1].a == 255 && mat[i - 1] == Empty) || (x < S - 1 && outlined[i + 1].a == 255 && mat[i + 1] == Empty) ||
                                (y > 0 && outlined[i - S].a == 255 && mat[i - S] == Empty) || (y < S - 1 && outlined[i + S].a == 255 && mat[i + S] == Empty);
                    if (near) withRim[i] = rim;
                }
            return withRim;
        }

        private static bool Solid(byte[] mat, int x, int y) =>
            x >= 0 && y >= 0 && x < S && y < S && mat[y * S + x] != Empty && mat[y * S + x] != Whisker;

        /// <summary>Primer píxel real de la casilla <paramref name="v"/> de la rejilla de diseño (las casillas miden 1 o 2 píxeles: de dos en dos, siempre 3).</summary>
        private static int Hi(int v) => v >= 0 ? v * 3 / 2 : -((-v * 3 + 1) / 2);
        private static int Hi(float v) => Mathf.FloorToInt(v * K);

        /// <summary>Material en una casilla de la rejilla de diseño.</summary>
        private static byte At(byte[] mat, int x, int y) { int i = Cell(Hi(x), Hi(y)); return i < 0 ? Empty : mat[i]; }
        private static sbyte ShadeAt(sbyte[] sh, int x, int y) { int i = Cell(Hi(x), Hi(y)); return i < 0 ? (sbyte)0 : sh[i]; }

        /// <summary>Índice en el lienzo del píxel real (x, y), o -1 si no se puede pintar ahí.</summary>
        private static int Cell(int x, int y)
        {
            if (!wide && (x < 0 || y < 0 || x >= S0 || y >= S0)) return -1;
            x += OX; y += OY;
            return x < 0 || y < 0 || x >= S || y >= S ? -1 : y * S + x;
        }

        /// <summary>Pinta una casilla de la rejilla de diseño (1 o 2 píxeles reales de lado).</summary>
        private static void Set(byte[] mat, sbyte[] shade, int x, int y, byte m, sbyte s,
                                bool onlyEmpty = false, byte onlyIf = 255, bool onlyIfSolid = false)
        {
            int x1 = Hi(x + 1), y1 = Hi(y + 1);
            for (int yy = Hi(y); yy < y1; yy++)
                for (int xx = Hi(x); xx < x1; xx++)
                    Px(mat, shade, xx, yy, m, s, onlyEmpty, onlyIf, onlyIfSolid);
        }

        /// <summary>0.99.9: pinta UN píxel real (para lo que se dibuja a mano a la definición nueva).</summary>
        private static void Px(byte[] mat, sbyte[] shade, int x, int y, byte m, sbyte s = 0,
                               bool onlyEmpty = false, byte onlyIf = 255, bool onlyIfSolid = false)
        {
            int i = Cell(x, y);
            if (i < 0) return;
            if (onlyEmpty && mat[i] != Empty) return;
            if (onlyIf != 255 && mat[i] != onlyIf) return;
            if (onlyIfSolid && mat[i] == Empty) return;
            mat[i] = m;
            shade[i] = s;
        }
        private static void PxRect(byte[] mat, sbyte[] shade, int x, int y, int w, int h, byte m, sbyte s = 0, bool onlyEmpty = false, bool onlyIfSolid = false)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++) Px(mat, shade, xx, yy, m, s, onlyEmpty, 255, onlyIfSolid);
        }

        /// <summary>Elipse rellena con sombreado por luz desde arriba-izquierda (medidas de diseño, borde a píxel real).</summary>
        private static void Ellipse(byte[] mat, sbyte[] shade, float cx, float cy, float rx, float ry, byte m)
        {
            cx *= K; cy *= K; rx *= K; ry *= K;
            int x0 = Mathf.FloorToInt(cx - rx - 1), x1 = Mathf.CeilToInt(cx + rx + 1);
            int y0 = Mathf.FloorToInt(cy - ry - 1), y1 = Mathf.CeilToInt(cy + ry + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    float d = nx * nx + ny * ny;
                    if (d > 1f) continue;
                    float light = -nx * 0.6f + ny * 0.8f;
                    sbyte s = (sbyte)(light > 0.45f && d > 0.25f ? 1 : light < -0.35f && d > 0.35f ? -1 : 0);
                    Px(mat, shade, x, y, m, s);
                }
        }

        private static void Rect(byte[] mat, sbyte[] shade, int x, int y, int w, int h, byte m, sbyte s) =>
            PxRect(mat, shade, Hi(x), Hi(y), Hi(x + w) - Hi(x), Hi(y + h) - Hi(y), m, s);

        private static void Dot(byte[] mat, sbyte[] shade, float cx, float cy, float r, byte m) =>
            Ellipse(mat, shade, cx, cy, Mathf.Max(0.5f, r), Mathf.Max(0.5f, r), m);

        private static Color32 Lighten(Color32 c, float k) =>
            new Color32((byte)Mathf.Min(255, c.r + (255 - c.r) * k), (byte)Mathf.Min(255, c.g + (255 - c.g) * k), (byte)Mathf.Min(255, c.b + (255 - c.b) * k), c.a);
        private static Color32 Darken(Color32 c, float k) =>
            new Color32((byte)(c.r * (1 - k)), (byte)(c.g * (1 - k)), (byte)(c.b * (1 - k)), c.a);
    }
}
