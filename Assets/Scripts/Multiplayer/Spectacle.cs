using System.Collections;
using System.Collections.Generic;
using Ratms.UI;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.27: clima de la partida (se elige en las reglas; viaja por red con el bioma).</summary>
    public enum Weather : byte { Despejado, Lluvia, Niebla, Tormenta, Nieve,
                                 // 0.50 (Weather050.cs)
                                 Acido, Calor, Helada, Granizo, Tornado, Noche }

    /// <summary>
    ///  0.30 — EL CLIMA CAMBIA EL JUEGO (no solo se ve). Todo sale de
    ///  <see cref="WeatherFx.Current"/>, que es igual en todos los PCs:
    ///   • Lluvia: el fuego dura la mitad y el gas se disuelve antes.
    ///   • Nieve: el suelo RESBALA (cuesta arrancar y frenar) y las caídas duelen menos.
    ///   • Niebla: no ves la vida ni el nombre de las ratas enemigas lejanas.
    ///   • Tormenta: el viento sopla siempre fuerte, el fuego dura menos y caen rayos.
    /// </summary>
    public static class WeatherRules
    {
        public static Weather Now => WeatherFx.Current;
        public static float FireLife => Now switch { Weather.Lluvia => 0.5f, Weather.Tormenta => 0.6f, Weather.Nieve => 0.8f, Weather.Helada => 0.7f, Weather.Calor => 2f, Weather.Acido => 0.6f, _ => 1f };
        /// <summary>0.50: con la ola de calor cada fuego suelta más llamas (se extiende).</summary>
        public static float FireSpread => Now == Weather.Calor ? 1.6f : 1f;
        /// <summary>0.50: con la ola de calor el agua se evapora enseguida.</summary>
        public static float WaterLife => Now == Weather.Calor ? 0.45f : 1f;
        public static float GasLife => Now switch { Weather.Lluvia => 0.6f, Weather.Tormenta => 0.75f, _ => 1f };
        public static float FallDamage => Now == Weather.Nieve ? 0.6f : 1f;
        public static bool Slippery => Now == Weather.Nieve;
        public const float FogSight = 10f;

        /// <summary>Texto del aviso al empezar la partida (español; se traduce al mostrarlo).</summary>
        public static string Describe(Weather w) => w switch
        {
            Weather.Lluvia => "LLUVIA\nEl fuego y el gas duran menos, y los hoyos se llenan de agua",
            Weather.Niebla => "NIEBLA\nNo ves la vida de los enemigos lejanos",
            Weather.Tormenta => "TORMENTA\nRayos, viento fuerte y el mapa se va inundando",
            Weather.Nieve => "NIEVE\nEl suelo resbala y las caídas duelen menos",
            Weather.Acido => "LLUVIA ÁCIDA\nAl acabar cada turno quema a las ratas que no tengan techo",
            Weather.Calor => "OLA DE CALOR\nEl fuego dura el doble y se extiende; el agua se evapora",
            Weather.Helada => "HELADA\nEl mar se ha congelado: se anda por encima (resbalando)",
            Weather.Granizo => "GRANIZO\nCuidado ahí fuera: caen piedras de hielo",
            Weather.Tornado => "TORNADO\nCruza el mapa y arrastra a todo el mundo, también en cuevas",
            Weather.Noche => "NOCHE CERRADA\nSolo ves lo que alumbran el fuego, las explosiones y las lámparas",
            _ => null,
        };

        private static int fogFrame = -1;
        private static int fogTeam = -1;
        private static readonly List<Vector2> fogEyes = new();

        /// <summary>
        ///  ¿Esconde la niebla la vida/nombre de esta rata? Solo a las enemigas
        ///  que estén a más de <see cref="FogSight"/> u de TODAS las ratas del
        ///  equipo que mira (el tuyo online; el del turno en partida local).
        /// </summary>
        public static bool FogHides(NetworkPlayerMovement m)
        {
            if (Now != Weather.Niebla || m == null) return false;
            if (fogFrame != Time.frameCount)
            {
                fogFrame = Time.frameCount;
                fogEyes.Clear();
                fogTeam = -1;
                var tm = NetworkTurnManager.Instance;
                var cur = tm != null ? tm.CurrentRat : null;
                var nm = NetworkManager.Singleton;
                bool local = nm != null && nm.IsServer && nm.ConnectedClientsIds.Count <= 1;
                if (cur != null && (local || cur.IsOwner)) fogTeam = cur.TeamIndex.Value;
                var all = Object.FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None);
                if (fogTeam < 0)
                    foreach (var r in all) if (r.IsOwner && !r.IsTestDummy) { fogTeam = r.TeamIndex.Value; break; }
                foreach (var r in all)
                {
                    if (r.TeamIndex.Value != fogTeam || r.IsTestDummy) continue;
                    var h = r.GetComponent<NetworkHealth>();
                    if (h != null && !h.IsDead.Value) fogEyes.Add(h.BodyCenter);
                }
            }
            if (fogTeam < 0 || m.TeamIndex.Value == fogTeam) return false;
            var mh = m.GetComponent<NetworkHealth>();
            Vector2 p = mh != null ? mh.BodyCenter : (Vector2)m.transform.position;
            foreach (var e in fogEyes) if ((e - p).sqrMagnitude < FogSight * FogSight) return false;
            return true;
        }
    }

    // =====================================================================
    //  CÁMARA LENTA
    // =====================================================================
    /// <summary>
    ///  0.27 — CÁMARA LENTA al reventar una rata. Desde la 0.30 no se ralentiza
    ///  el juego en directo: la cámara se acerca y la cámara lenta se ve en el
    ///  GOLPE DE CÓMIC (<see cref="DeathReplay"/>). Se puede quitar en Opciones; en las pruebas está apagada.
    /// </summary>
    public class SlowMotion : MonoBehaviour
    {
        private static SlowMotion instance;
        private static float lastAt = -99f;

        public static bool Enabled => PlayerPrefs.GetInt("opt_slowmo", 1) == 1 && !IsAutoTest;
        private static bool? autoTest;
        private static bool IsAutoTest => autoTest ??= System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ratmsAutoTest") >= 0
                                                        && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autoTestSlowmo") < 0;

        public static void Trigger(Vector2 at)
        {
            if (!Enabled || DeathReplay.OwnsCamera || FinalCut.Active || Time.unscaledTime - lastAt < 5f) return;
            lastAt = Time.unscaledTime;
            if (instance == null) instance = new GameObject("CamaraLenta").AddComponent<SlowMotion>();
            instance.StartCoroutine(instance.Run(at));
        }

        /// <summary>
        ///  0.30: ya NO se ralentiza el juego en directo (con Time.timeScale el
        ///  anfitrión iba lento y descuadraba los turnos). Ahora la cámara se
        ///  acerca a la explosión y la CÁMARA LENTA se ve en <see cref="DeathReplay"/>.
        /// </summary>
        private IEnumerator Run(Vector2 at)
        {
            CameraFollow.Instance?.FocusOnImpact(at, 1.4f);
            yield break;
        }

    }

    // =====================================================================
    //  BOCADILLOS (lo que dicen las ratas)
    // =====================================================================
    /// <summary>0.27 — bocadillos de cómic encima de las ratas (burlas, frases al empezar el turno).</summary>
    public class SpeechBubbles : MonoBehaviour
    {
        private struct Bubble { public Transform who; public string text; public float until, born; }
        private static SpeechBubbles instance;
        private readonly List<Bubble> bubbles = new();
        private GUIStyle style;
        private static Texture2D paper;

        public static void Say(Transform who, string text, float seconds = 2.6f)
        {
            if (who == null || string.IsNullOrEmpty(text)) return;
            if (instance == null) instance = new GameObject("Bocadillos").AddComponent<SpeechBubbles>();
            instance.bubbles.RemoveAll(b => b.who == who);
            instance.bubbles.Add(new Bubble { who = who, text = text, until = Time.unscaledTime + seconds, born = Time.unscaledTime });
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: Spectacle.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (FinalCut.Active) return;   // 0.99.13: el golpe final, limpio
            if (bubbles.Count == 0) return;
            var cam = Camera.main;
            if (cam == null) return;
            float k = Mathf.Max(0.6f, Screen.height / 1080f);
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, font = TrenchGUI.Typewriter };
                style.normal.textColor = new Color(0.12f, 0.08f, 0.05f);
            }
            if (paper == null) { paper = new Texture2D(1, 1); paper.SetPixel(0, 0, Color.white); paper.Apply(); }
            style.fontSize = Mathf.RoundToInt(20 * k);
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var b = bubbles[i];
                if (b.who == null || !b.who.gameObject.activeInHierarchy || Time.unscaledTime > b.until) { bubbles.RemoveAt(i); continue; }
                Vector3 sp = cam.WorldToScreenPoint(new Vector3(b.who.position.x, Mathf.Max(b.who.position.y + 1.35f, RatHealthLabel.TopOf(b.who) + 0.05f), 0f));
                if (sp.z < 0f) continue;
                float pop = Mathf.Clamp01((Time.unscaledTime - b.born) * 8f);
                float fade = Mathf.Clamp01((b.until - Time.unscaledTime) * 3f);
                var size = style.CalcSize(new GUIContent(b.text));
                float w = Mathf.Min(size.x + 26f * k, 360f * k);
                float h = style.CalcHeight(new GUIContent(b.text), w - 20f * k) + 16f * k;
                w *= Mathf.Lerp(0.6f, 1f, pop); h *= Mathf.Lerp(0.6f, 1f, pop);
                var r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y - h - 14f * k, w, h);
                var c = GUI.color;
                GUI.color = new Color(0.1f, 0.07f, 0.05f, fade);   // borde
                GUI.DrawTexture(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), paper);
                GUI.DrawTexture(new Rect(sp.x - 7f * k, r.yMax, 14f * k, 9f * k), paper);
                GUI.color = new Color(1f, 0.97f, 0.88f, fade);   // papel
                GUI.DrawTexture(r, paper);
                GUI.DrawTexture(new Rect(sp.x - 4f * k, r.yMax, 8f * k, 6f * k), paper);
                GUI.color = new Color(1f, 1f, 1f, fade);
                GUI.Label(new Rect(r.x + 10f * k, r.y, r.width - 20f * k, r.height), b.text, style);
                GUI.color = c;
            }
        }
    }

    // =====================================================================
    //  BURLAS (tecla P) y frases
    // =====================================================================
    /// <summary>0.27 — P = provocar: tu rata del turno suelta una burla con su voz.</summary>
    public class TauntInput : MonoBehaviour
    {
        private float next;

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: Spectacle.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (!Controls.Down(Controls.Act.Taunt) || Time.unscaledTime < next) return;
            if (GUIUtility.keyboardControl != 0 || PauseMenu.IsOpen) return;
            var tm = NetworkTurnManager.Instance;
            var nm = NetworkManager.Singleton;
            if (tm == null || nm == null || !tm.IsSpawned) return;
            var rat = tm.CurrentRat;
            if (rat == null || !rat.IsOwner) return;
            next = Time.unscaledTime + 2f;
            tm.TauntServerRpc(rat.NetworkObjectId);
            Career.OnTaunt();   // 0.35
        }
    }

    public static class RatLines
    {
        public static readonly string[] Taunts =
        {
            "¡Ven aquí si tienes bigotes!", "¡Tu madre era un hámster!", "¡Huele a queso rancio!", "¡Te voy a dejar sin cola!",
            "¡Ni con mira láser me das!", "¡Cobarde de alcantarilla!", "¡Soy la reina de la cloaca!", "¡A llorar al desagüe!",
            "¡Ratonzuelo de laboratorio!", "¡Esta trinchera es mía!", "¡Ñiec, ñiec, ñiec!", "¡Apuntas como un topo!",
            // 0.39: juego adulto, sin cortarse
            "¡Me cago en tu queso!", "¡Hijo de rata!", "¡Te reviento el hocico!", "¡Ven aquí, sarnosa de mierda!",
            "¡Te voy a hacer paté!", "¡Vas a acabar en una hamburguesa!", "¡Te arranco la cola y me hago un llavero!",
            "¡Tu familia es de laboratorio y lo sabes!",
            // 0.41: más mala leche
            "¡Te voy a dar más hostias que pelos tienes!", "¡Vas a volar más que un Ryanair!", "¡Tienes la puntería de un borracho a las seis de la mañana!",
            "¡Corre, que te cojo y te hago croquetas!", "¡Eres el eslabón perdido entre la rata y la cucaracha!", "¡Hueles a sobaco de topo!",
            "¡Te parto la cola en tres trozos!", "¡A ti te parió una alcantarilla atascada!", "¡Te mando al hoyo con lazo y todo!",
            "¡Mira cómo tiemblas, gallina!", "¡Ponte a cubierto, que vengo cargadita!", "¡Tu abuela disparaba mejor, y era un queso!",
            "¡Más que una rata eres un fiambre con patas!", "¡Te voy a dejar el hocico como un colador!", "¡Prepárate para el chapuzón!",
            "¡Te pienso usar de alfombra!", "¡Menudo careto de víctima tienes!", "¡Ven a por mí si te quedan patas!",
        };
        public static readonly string[] TurnStart =
        {
            "¡A por ellos!", "¡Por el queso!", "Esto va a doler...", "¡Al ataque!", "¿Quién quiere guerra?",
            "Huele a victoria", "Ni un paso atrás", "¡Que tiemble la cloaca!", "Mamá, ¡mírame!", "Vamos allá...",
            // 0.41
            "Que alguien llame a una ambulancia… pero no para mí.", "Hoy alguien acaba de abono.", "Dejadme, que esto lo hago yo.",
            "Respira hondo… y a reventar.", "Huele a pólvora y a queso. Mi olor favorito.", "¿Quién ha pedido carne picada?",
            "Tranquilos, tengo un plan. Más o menos.", "Uy, qué ganas tenía.", "Esta vez sí que sí.", "Me he levantado con el pie de palo izquierdo.",
            "¿Y si apunto con los ojos cerrados?", "Que empiece la carnicería.", "Voy a hacer una tontería, mirad.",
        };
        // ------------------------------------------------------------
        //  0.39 — FRASES DE MEMES Y POLÍTICA (sátira para todos por igual).
        //  Se pueden apagar en Opciones ("Frases de memes y política", opt_memes):
        //  quien las tenga apagadas ve una frase normal en su lugar.
        // ------------------------------------------------------------
        public static bool MemesOn => PlayerPrefs.GetInt("opt_memes", 1) == 1;

        public static readonly string[] MemeTaunts =
        {
            // Trump
            "¡Nadie sabe más de dinamita que yo, créeme!", "¡Fake news! Esa explosión no ha pasado.",
            "Vamos a construir un muro de sacos terreros… ¡y lo van a pagar los Azules!", "Make Ratms Great Again.",
            "Tremendo misil. El mejor misil. Todos lo dicen.", "Tú estás despedida, rata.",
            // Venezuela
            "¡Exprópiese! Esta colina es del pueblo ratuno.", "Me lo ha dicho un pajarito: vas a palmar.",
            // España
            "Manual de resistencia, capítulo uno: esquivar bazucas.", "Me tomo cinco días de reflexión… y vuelvo con dinamita.",
            "Es el queso el que elige a la rata, y la rata la que elige al queso.", "Somos sentimientos y tenemos ratas.",
            "Esto lo arreglamos con una comisión de investigación.", "¡Viva el vino!",
            // Memes de internet
            "Skill issue.", "Tienes un aura de menos mil.", "Te falta calle, rata.", "Ok, boomer.",
            "Y lo sabes.", "Esto es Esparta… digo, Ratms.", "Literalmente yo cuando dinamita.",
            // más bestias
            "Te dura menos la vida que un gobierno en Italia.", "Más falsa que una promesa electoral.",
            "Eres más inútil que el Senado.", "Esta dinamita la pagas tú con tus impuestos, payasa.",
            "Te voy a dar más palos que a un piñata en campaña electoral.", "Tu puntería da más pena que el precio del alquiler.",
            // 0.41
            "Te veo más perdida que un ministro en el metro.", "Tienes menos futuro que el bipartidismo.",
            "Esto va a escocer más que la factura de la luz.", "Te reviento y luego lo llamo ‘misión de paz’.",
            "Mi bazuca tiene más apoyos que tu partido.", "Tu plan tiene más agujeros que el presupuesto.",
            "Ni con un rescate de la UE te salvas.", "Vas a durar menos que un tuit borrado.",
            "Te pongo un arancel del doscientos por cien en la cara.", "Tú no eres rata, eres un bot ruso.",
            "Esto es más tóxico que un grupo de WhatsApp de padres.", "Menuda chapa me estás dando. Pum.",
            "Ratilla, no te ofendas, pero eres NPC.", "Te falta más aura que a un lunes.", "POV: estás a punto de palmar.",
            "Esto no es un ataque, es contenido.", "Le doy like a tu lápida.", "Cállate, que tú eres de los que ponen la piña en la pizza.",
            "¡SIX SEVEEEN! Ni yo sé qué significa.",   // 0.50
            "Six-seven, six-seven… ¡y tú al suelo!",   // 0.50
            "Tienes menos puntería que un 6-7 explicado por tu tío.",   // 0.50
            "¡Miau! Modo gatito leopardo: tierna por fuera, letal por dentro.",   // 0.50
            "Hasta el gatito leopardo apunta mejor que tú.",   // 0.50
            "Esto lo decide el recuento: gana el que más explote.",   // 0.50
            "En esta trinchera hay más pactos que en el Congreso.",   // 0.50
            "PSOE, PP, Vox, Sumar… me da igual: os reviento a todos por igual.",   // 0.50
            "Moción de censura a tu puntería: aprobada por mayoría absoluta.",   // 0.50
            "Tu estrategia tiene menos apoyos que un tránsfuga en un pleno.",   // 0.50
            "Esto no es un debate electoral: aquí sí se responden las preguntas.",   // 0.50
            "Vas a acabar como el que pierde unas elecciones: diciendo que has ganado.",   // 0.50
            "Me presento a las elecciones de la alcantarilla: más queso, menos ratas vivas.",   // 0.50
            "Ni con un pacto de gobierno te salvas de esta.",   // 0.50
            "Tienes el aura en negativo, bro.",   // 0.50
            "Skibidi rata, tralalero tralalá.",   // 0.50
            "Bombardino crocodilo te manda saludos.",   // 0.50
            "Me como tu turno como un Labubu en oferta.",   // 0.50
            "Mewing activado: mandíbula afilada, puntería afilada.",   // 0.50
            "¿Eso era tu ataque? Literalmente me río.",   // 0.50
            "Sobre esta partida van a rodar una serie… y se titulará… ¡ANOTOP AT!",   // 0.51
        };

        public static readonly string[] MemeTurnStart =
        {
            "Aquí he venido a hablar de mi bazuca.", "Primer decreto: dinamita para todos.",
            "Tranquilos, que esto lo arreglo yo en dos tuits.", "¿Sabe usted con quién está hablando?",
            "Lo que diga el CIS.", "Hoy no toca… ¡bueno, sí toca!", "Modo sigma: activado.",
            "Es mi turno y voy a hacer las cosas… pero bien.", "Esto es un rescate, pero de ratas.",
            // 0.41
            "Rueda de prensa sin preguntas: ¡fuego!", "Lo he consultado con la almohada y la almohada dice que dispare.",
            "Hoy vengo en modo campaña electoral: prometo cráteres.", "Me salto el debate y voy directa a la bazuca.",
            "Esto es una operación militar especial, no una guerra.", "Bienvenidos a mi TED Talk: cómo reventar ratas.",
            "Chat, ¿le disparo? Vale, le disparo.", "Main character energy.", "Vengo a cobrar el IVA en metralla.",
            "Hoy me toca hacer historia… o el ridículo.",
            "Six seven, six seven… ¡me toca!",   // 0.50
            "Se viene el gatito leopardo… ¡miau!",   // 0.50
            "Turno nuevo, pacto nuevo, traición nueva.",   // 0.50
            "Arranca la campaña: prometo cráteres para todos.",   // 0.50
            "Hoy vengo con el aura al máximo.",   // 0.50
            "Tralalero tralalá, empieza el show.",   // 0.50
            "Me toca: paso al próximo presidente de la alcantarilla.",   // 0.50
        };

        public static readonly string[] MemeHurt =
        {
            "¡Esto es lawfare!", "¡Bulo! ¡Bulo!", "Emotional damage.", "¡Me han hackeado la cola!", "¡Esto no estaba en el programa!",
            // 0.41
            "¡Pido una moción de censura!", "¡Esto lo denuncio en Twitter!", "¡Exijo hablar con el encargado!", "Bro, ¿en serio?",
            "¡Que alguien me grabe, que esto va a TikTok!", "¡Mi abogado se va a enterar!", "¡Esto es un ataque a la democracia ratuna!",
            "¡Ay! Eso no estaba en el programa electoral.",   // 0.50
            "¡Mi aura! ¡Me has bajado el aura!",   // 0.50
            "¡Pido recuento!",   // 0.50
            "¡Denuncio fraude en el bombardeo!",   // 0.50
            "¡Seis, siete… puntos de daño como mínimo!",   // 0.50
        };

        public static readonly string[] MemeLaughs =
        {
            "¡Siuuu!", "Gg ez.", "Get rekt.", "¡Mayoría absoluta!", "Ratatouille, pero de verdad.", "¡Sin pruebas, pero sin dudas!",
            "¡Qué gustazo da reventarte!", "¡Mmm, qué crujiente!", "¡Ñam, carne picada!", "¡Eso ha sonado a gloria!",
            // 0.41
            "¡Clip para el TikTok!", "¡Ratio!", "¡Le he hecho un speedrun!", "¡Eso va directo al vídeo de recopilación!",
            "¡Toma, papel mojado!", "¡Lo he votado y ha salido que revientes!", "¡Desmontado más rápido que un mueble de Ikea!",
            "¡Six seveeen, ja ja ja!",   // 0.50
            "¡Aura +1000!",   // 0.50
            "¡Mayoría absoluta de risas!",   // 0.50
            "¡Miau, miau, qué gustazo!",   // 0.50
        };

        public static readonly string[] MemeDeath =
        {
            "F en el chat.", "Dimito.", "Era un montaje.", "Esto es culpa del gobierno.",
            "Hecha puré.", "Al tupper.", "Ahora es abono.", "Pa' hamburguesas.", "Esparcida por toda la trinchera.",
            "Me voy, pero volveré… en la próxima legislatura.", "Se fue a por tabaco.", "Game over, rata.",
            // 0.41
            "Hasta la vista, baby.", "Desconectada del servidor de la vida.", "Respawn en 3… 2… nunca.", "Ha sido un placer, de verdad que no.",
            "Ahora es contenido para el telediario.", "Puré de rata, receta de la abuela.", "La han dejado como un mapa de carreteras.",
            "Se le acabó el aura.",   // 0.50
            "Dimisión irrevocable… por explosión.",   // 0.50
            "Ni en coalición sobrevivía.",   // 0.50
            "Ha perdido las elecciones a la vida.",   // 0.50
        };

        public static readonly string[] MemeVictory =
        {
            "¡Make Ratms Great Again!", "¡Mayoría absoluta!", "¡Viva el vino y vivan las ratas!",
            "Ganamos. Los demás, al Senado.", "¡Exprópiese la victoria!", "Skill issue de los demás.",
            "¡Mayoría absoluta! Sin pactos, sin rivales, sin ratas vivas.",   // 0.50
            "¡SIX SEVEN! ¡Campeones!",   // 0.50
        };

        // ------------------------------------------------------------
        //  0.41 — ÚLTIMAS PALABRAS (con el detonador de TNT en la mano)
        // ------------------------------------------------------------
        public static readonly string[] LastWords =
        {
            "Decidle a mi queso que lo quise.", "Si me voy, me llevo a alguien.", "Adiós, mundo cruel…", "Esto no acaba aquí… bueno, sí.",
            "¡Me llevo a quien pille!", "Apartaos, que voy a hacer una tontería.", "Mi testamento: todo para el gato. Es broma.",
            "Para mí que esto lleva demasiada mecha…", "¡Si caigo, caigo con estilo!", "¿Y este botón para qué era?",
            "Ni un paso atrás… ni uno adelante tampoco.", "Recordadme guapa.", "¡Por el queso eterno!", "Contad hasta tres… ¡no, hasta uno!",
        };
        public static readonly string[] MemeLastWords =
        {
            "Esto es un adiós, no un hasta luego. Dimito.", "F en el chat, chicos.", "Me piro, vampiro.", "Que me entierren con mi bazuca.",
            "Dadle like y suscribíos.", "Me tomo un descanso indefinido de la política.", "Antes de irme: era bulo.", "Siuuuuu… ¡BUM!",
            "Último decreto: ¡que exploten todos!", "Ha sido un placer haceros perder el tiempo.",
            "Votadme en las próximas…",   // 0.50
            "Six… seven… ¡adiós!",   // 0.50
            "Decidle al gatito leopardo que lo quise.",   // 0.50
            "Mi último deseo: un recuento.",   // 0.50
        };

        // ------------------------------------------------------------
        //  0.41 — AHOGÁNDOSE (pistola y globos de agua)
        // ------------------------------------------------------------
        public static readonly string[] DrownQuips =
        {
            "¡Glu, glu, glu!", "¡Que no sé nadar!", "¡Agua no, que encojo!", "¡Me cago en el fontanero!", "¡Que me ahogo, cabrón!",
            "¡Brrr, qué frío!", "¡Me has mojado el bigote!", "¡Mi pelo! ¡Mi precioso pelo!", "¡Ahora huelo a perro mojado!",
        };
        public static readonly string[] MemeDrown =
        {
            "¡Esto es la DANA!", "¡Me han hecho un ice bucket challenge!", "¡Glu, glu… era bulo!", "¡Que alguien llame a Protección Civil!",
            "Modo sirena: activado.", "¡Que esto no es una piscina municipal!",
        };

        /// <summary>
        ///  Texto de un código de frase (lo elige el servidor, todos ven el mismo):
        ///  &lt;100 burla, 100-199 inicio de turno, 200-299 burla meme, ≥300 inicio meme.
        ///  Si este PC tiene los memes apagados, sale una frase normal.
        /// </summary>
        public static string Get(int code)
        {
            if (code >= 300) return MemesOn ? MemeTurnStart[(code - 300) % MemeTurnStart.Length] : TurnStart[(code - 300) % TurnStart.Length];
            if (code >= 200) return MemesOn ? MemeTaunts[(code - 200) % MemeTaunts.Length] : Taunts[(code - 200) % Taunts.Length];
            var arr = code >= 100 ? TurnStart : Taunts;
            return arr[(code % 100) % arr.Length];
        }

        /// <summary>(Servidor) Código al azar: burla o inicio de turno, a veces meme.</summary>
        public static int Pick(bool turnStart)
        {
            bool meme = MemesOn && Random.value < 0.4f;
            if (turnStart) return meme ? 300 + Random.Range(0, MemeTurnStart.Length) : 100 + Random.Range(0, TurnStart.Length);
            return meme ? 200 + Random.Range(0, MemeTaunts.Length) : Random.Range(0, Taunts.Length);
        }

        /// <summary>Elige de la lista normal o, a veces, de la de memes (si están encendidos en este PC).</summary>
        public static string Mix(string[] normal, string[] meme, float memeChance = 0.35f) =>
            MemesOn && Random.value < memeChance ? meme[Random.Range(0, meme.Length)] : normal[Random.Range(0, normal.Length)];
    }

    // =====================================================================
    //  LÁPIDAS con nombre
    // =====================================================================
    /// <summary>0.27 — nombre de la rata sobre su lápida (se ve de cerca).</summary>
    public class GravestoneName : MonoBehaviour
    {
        public string ratName;
        public string epitaph;   // 0.50: frase según cómo murió (en español; se traduce al mostrarla)
        private static GUIStyle style;

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: Spectacle.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (FinalCut.Active) return;   // 0.99.13: el golpe final, limpio
            var cam = Camera.main;
            if (cam == null || string.IsNullOrEmpty(ratName) || cam.orthographicSize > 9f) return;
            Vector3 sp = cam.WorldToScreenPoint(transform.position + Vector3.up * 0.62f);
            if (sp.z < 0f || sp.x < -100 || sp.x > Screen.width + 100) return;
            float k = Mathf.Max(0.6f, Screen.height / 1080f);
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter, font = TrenchGUI.Typewriter };
            style.fontSize = Mathf.RoundToInt(14 * k);
            var r = new Rect(sp.x - 100f, Screen.height - sp.y - 24f * k, 200f, 22f * k);
            style.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), "† " + ratName, style);
            style.normal.textColor = new Color(0.9f, 0.88f, 0.82f);
            GUI.Label(r, "† " + ratName, style);
            if (!string.IsNullOrEmpty(epitaph) && cam.orthographicSize < 6.5f)
            {
                int fs = style.fontSize;
                style.fontSize = Mathf.RoundToInt(11 * k);
                var r2 = new Rect(sp.x - 140f, r.y - 18f * k, 280f, 18f * k);
                style.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
                GUI.Label(new Rect(r2.x + 1, r2.y + 1, r2.width, r2.height), "«" + Ratms.UI.Loc.T(epitaph) + "»", style);
                style.normal.textColor = new Color(0.8f, 0.78f, 0.7f);
                GUI.Label(r2, "«" + Ratms.UI.Loc.T(epitaph) + "»", style);
                style.fontSize = fs;
            }
        }
    }

    /// <summary>0.27 — rayo en zigzag desde el cielo hasta el suelo (se apaga en un momento).</summary>
    public class LightningBolt : MonoBehaviour
    {
        private LineRenderer lr;
        private float life = 0.45f;

        public static void Spawn(Vector2 at)
        {
            // 0.99.2: el rayo ilumina el sitio donde cae (y un poco todo lo que baja)
            Ratms.World.GameLights.Flash(at + Vector2.up * 0.5f, 9f, 0.45f, new Color(0.7f, 0.82f, 1f), 3.2f);
            Ratms.World.GameLights.Flash(at + Vector2.up * 7f, 11f, 0.35f, new Color(0.7f, 0.82f, 1f), 1.6f);
            var go = new GameObject("Rayo");
            var b = go.AddComponent<LightningBolt>();
            b.lr = go.AddComponent<LineRenderer>();
            b.lr.material = new Material(Shader.Find("Sprites/Default"));
            b.lr.widthMultiplier = 0.16f;
            b.lr.sortingOrder = 70;
            const int n = 14;
            b.lr.positionCount = n;
            float top = at.y + 18f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float x = at.x + (i == 0 || i == n - 1 ? 0f : Random.Range(-0.7f, 0.7f));
                b.lr.SetPosition(i, new Vector3(x, Mathf.Lerp(top, at.y, t), 0f));
            }
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: Spectacle.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            life -= Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(life / 0.45f);
            bool on = (int)(life * 30f) % 3 != 0;   // parpadea
            lr.startColor = lr.endColor = new Color(0.85f, 0.92f, 1f, on ? a : a * 0.3f);
            if (life <= 0f) Destroy(gameObject);
        }
    }

    // =====================================================================
    //  CLIMA
    // =====================================================================
    /// <summary>
    ///  0.27 — lo que se VE y se OYE del clima (en cada PC): lluvia, niebla,
    ///  tormenta (lluvia fuerte, cielo oscuro y relámpagos) o nieve. Los rayos
    ///  que caen de verdad los decide el servidor (NetworkTurnManager.Spectacle).
    /// </summary>
    public class WeatherFx : MonoBehaviour
    {
        private struct Drop { public Transform t; public Vector2 vel; public float sway; }
        private static WeatherFx instance;
        private readonly List<Drop> drops = new();
        private Weather built = (Weather)255;
        private Sprite rainSprite, snowSprite, acidSprite, hailSprite;
        private AudioSource rainLoop;
        private float flash;
        private static Texture2D fogTex;

        public static Weather Current = Weather.Despejado;

        public static void Ensure()
        {
            if (instance == null) instance = new GameObject("Clima").AddComponent<WeatherFx>();
        }

        public static void Flash() { if (instance != null) instance.flash = 1f; }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: Spectacle.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (built != Current) Rebuild();
            var cam = Camera.main;
            if (cam == null || (drops.Count == 0 && rain == null)) { flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 3f); return; }
            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            Vector2 c = cam.transform.position;
            float wind = NetworkTurnManager.WindAcceleration;
            bool snow = Current == Weather.Nieve || Current == Weather.Helada;
            foreach (var d in drops)
            {
                Vector3 p = d.t.position;
                Vector2 v = d.vel + new Vector2(wind * (snow ? 0.6f : 0.9f), 0f);
                if (snow) v.x += Mathf.Sin(Time.time * 1.7f + d.sway) * 0.6f;
                p += (Vector3)(v * Time.deltaTime);
                // Envolver alrededor de la cámara (las gotas nunca se acaban)
                if (p.y < c.y - hh - 1f) { p.y += hh * 2f + 2f; p.x = c.x + Random.Range(-hw - 2f, hw + 2f); }
                if (p.x < c.x - hw - 2f) p.x += hw * 2f + 4f;
                if (p.x > c.x + hw + 2f) p.x -= hw * 2f + 4f;
                if (p.y > c.y + hh + 3f) p.y -= hh * 2f + 4f;
                d.t.position = p;
                float s = Mathf.Max(0.6f, hh / 6f);
                d.t.localScale = new Vector3(s, s, 1f);
                if (!snow) d.t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg + 90f);
            }
            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 3f);
            if (Current == Weather.Tormenta && Random.value < Time.deltaTime * 0.05f) { flash = 0.6f; Sfx.Play(Sfx.Id.Thunder, 0.35f, 0.2f); }   // relámpago lejano (solo visual)
        }

        private void Rebuild()
        {
            built = Current;
            foreach (var d in drops) if (d.t != null) Destroy(d.t.gameObject);
            drops.Clear();
            if (rainLoop != null) { Destroy(rainLoop); rainLoop = null; }
            Weather050.Rebuild(Current);   // 0.50: noche, tornado, calima...
            if (rain != null) { Destroy(rain.gameObject); rain = null; }
            int n = Current switch { Weather.Lluvia => 220, Weather.Tormenta => 380, Weather.Nieve => 160,
                                     Weather.Acido => 240, Weather.Granizo => 150, Weather.Helada => 110, _ => 0 };
            if (n == 0) { if (hail != null) { Destroy(hail.gameObject); hail = null; } return; }
            bool snow = Current == Weather.Nieve || Current == Weather.Helada;
            var sprite = snow ? (snowSprite ??= Dot(2, 2, new Color32(240, 244, 255, 230)))
                       : Current == Weather.Acido ? (acidSprite ??= Dot(1, 7, new Color32(150, 235, 70, 170)))
                       : Current == Weather.Granizo ? (hailSprite ??= Dot(2, 2, new Color32(236, 246, 255, 255)))
                       : (rainSprite ??= Dot(1, 7, new Color32(170, 200, 235, 150)));
            // 0.90: el clima se adapta al ambiente — dentro del bar llueve CERVEZA, en el
            // hemiciclo llueven BILLETES, en la cocina nieva HARINA y en la feria, CONFETI.
            var biome = Ratms.World.BiomeManager.Instance != null && Ratms.World.BiomeManager.Instance.Current != null ? Ratms.World.BiomeManager.Instance.Current.type : Ratms.World.BiomeType.Meadow;
            bool slowRain = false, confetti = false;
            if (Current == Weather.Lluvia || Current == Weather.Tormenta)
            {
                if (biome == Ratms.World.BiomeType.Bar) sprite = beerSprite ??= Dot(1, 6, new Color32(236, 168, 48, 200));
                else if (biome == Ratms.World.BiomeType.Sewer) sprite = sewerSprite ??= Dot(1, 6, new Color32(150, 200, 100, 170));
                else if (biome == Ratms.World.BiomeType.Hemicycle) { sprite = moneySprite ??= Bill(); slowRain = true; n /= 3; }
            }
            else if (snow)
            {
                if (biome == Ratms.World.BiomeType.Kitchen) sprite = flourSprite ??= Dot(2, 2, new Color32(252, 246, 232, 230));
                else if (biome == Ratms.World.BiomeType.Fair) { sprite = Dot(2, 3, new Color32(255, 255, 255, 255)); confetti = true; }
                else if (biome == Ratms.World.BiomeType.Bar) sprite = foamSprite ??= Dot(2, 2, new Color32(255, 248, 226, 220));
            }
            // 0.99.3: la lluvia de agua (y de cerveza, cloaca o ácido) choca con el mundo: RainFx
            if (!slowRain && (Current == Weather.Lluvia || Current == Weather.Tormenta || Current == Weather.Acido))
            {
                Color rc = Current == Weather.Acido ? new Color(0.62f, 0.95f, 0.3f, 0.75f)
                         : biome == Ratms.World.BiomeType.Bar ? new Color(0.95f, 0.68f, 0.22f, 0.8f)
                         : biome == Ratms.World.BiomeType.Sewer ? new Color(0.6f, 0.8f, 0.42f, 0.7f) : new Color(0.72f, 0.84f, 0.97f, 0.62f);
                rain = RainFx.Create(transform, rc, Current == Weather.Tormenta);
                n = 0;
            }
            if (hail != null) { Destroy(hail.gameObject); hail = null; }
            if (Current == Weather.Granizo) { hail = HailFx.Create(transform); n = 0; }   // 0.99.21: rebota
            var cam = Camera.main;
            Vector2 c = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
            float hh = cam != null ? cam.orthographicSize : 8f, hw = hh * 1.8f;
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("gota");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = 60;
                if (confetti) sr.color = Color.HSVToRGB(Random.value, 0.65f, 1f);
                go.transform.position = new Vector3(c.x + Random.Range(-hw, hw), c.y + Random.Range(-hh, hh), 0f);
                var vel = snow || slowRain ? new Vector2(0f, -Random.Range(0.9f, 1.8f)) : Current == Weather.Granizo ? new Vector2(0f, -Random.Range(11f, 15f)) : new Vector2(0f, -Random.Range(14f, 19f));
                drops.Add(new Drop { t = go.transform, vel = vel, sway = Random.value * 10f });
            }
            if (!snow && !Application.isBatchMode)
            {
                rainLoop = gameObject.AddComponent<AudioSource>();
                rainLoop.clip = Sfx.Clip(Sfx.Id.Rain);
                rainLoop.loop = true;
                rainLoop.volume = (Current == Weather.Tormenta ? 0.5f : 0.3f) * PlayerPrefs.GetFloat("opt_master", 0.8f) * PlayerPrefs.GetFloat("opt_sfx", 0.8f);
                rainLoop.Play();
            }
        }

        private RainFx rain;
        private HailFx hail;
        private Sprite beerSprite, sewerSprite, moneySprite, flourSprite, foamSprite;

        /// <summary>0.90: billete verde (la lluvia del hemiciclo).</summary>
        private static Sprite Bill()
        {
            var t = new Texture2D(7, 4) { filterMode = FilterMode.Point };
            var px = new Color32[28];
            for (int i = 0; i < 28; i++) { int x = i % 7, y = i / 7; px[i] = x == 0 || x == 6 || y == 0 || y == 3 ? new Color32(70, 122, 72, 255) : x == 3 ? new Color32(70, 122, 72, 255) : new Color32(130, 182, 120, 255); }
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 7, 4), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite Dot(int w, int h, Color32 c)
        {
            var t = new Texture2D(w, h) { filterMode = FilterMode.Point };
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = c;
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: Spectacle.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (Current == Weather.Despejado && flash <= 0f) return;
            GUI.depth = 50;   // 0.30.1: POR DETRÁS de menús, arsenal y marcadores (antes los tapaba)
            var c = GUI.color;
            if (Current == Weather.Niebla)
            {
                if (fogTex == null) fogTex = FogTexture();
                GUI.color = new Color(0.8f, 0.83f, 0.86f, 0.55f);   // más suave
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), fogTex);
            }
            else if (Current == Weather.Tormenta)
            {
                GUI.color = new Color(0.05f, 0.06f, 0.12f, 0.28f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            }
            else if (Weather050.Tint(Current, out var tint))   // 0.50
            {
                GUI.color = tint;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            }
            if (flash > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, flash * 0.55f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            }
            GUI.color = c;
        }

        /// <summary>Niebla: transparente en el centro y espesa hacia los bordes.</summary>
        private static Texture2D FogTexture()
        {
            const int S = 64;
            var t = new Texture2D(S, S) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - S * 0.5f) / (S * 0.5f), dy = (y - S * 0.5f) / (S * 0.5f);
                    float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                    float a = Mathf.Clamp01((d - 0.5f) / 0.6f);   // centro despejado más grande
                    a = a * a * (3f - 2f * a) * (0.85f + 0.15f * Mathf.PerlinNoise(x * 0.15f, y * 0.15f));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }
    }
}
