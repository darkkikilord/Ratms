using System.Collections.Generic;
using Ratms.UI;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.97 — ESPECTÁCULO. Todo local (cada PC lo saca de lo que ya le llega por red):
    ///   • NARRADOR: un presentador gritón que habla en ratuno (su voz se fabrica con
    ///     <see cref="RatVoice.Announce"/>) y pone un CARTEL con la frase. Solo en los
    ///     momentos gordos y con descanso entre frase y frase.
    ///   • KILL FEED: arriba a la derecha, quién ha matado a quién y cómo, con frases.
    ///   • CÁMARA DE MUERTE: en las muertes múltiples y los tiros de lejos, la cámara
    ///     se va a la víctima con un golpe de zoom y el cartel lo celebra.
    ///   • RACHAS: una rata que mata en dos turnos suyos seguidos está EN RACHA (echa
    ///     fuego por la cabeza) hasta que le hagan daño o pase un turno sin matar.
    ///   • GOLPES: los golpes gordos dan un pantallazo blanco proporcional al daño.
    /// </summary>
    public class Showtime : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<Showtime>() != null) return;
            var go = new GameObject("[Espectáculo]");
            DontDestroyOnLoad(go);
            go.AddComponent<Showtime>();
        }

        public static Showtime Instance { get; private set; }

        public static bool NarratorOn
        {
            get => PlayerPrefs.GetInt("opt_narrator", 1) == 1;
            set => PlayerPrefs.SetInt("opt_narrator", value ? 1 : 0);
        }

        // ---------------- estado de la partida ----------------
        private ulong turnRat = ulong.MaxValue;   // la última rata que ha tenido el turno (también durante la transición)
        private ulong liveRat = ulong.MaxValue;   // la del turno ahora mismo (MaxValue en la transición)
        private int turnTeam = -1;
        private int turnKills;
        private bool turnFired;
        private float lastTimeLeft;
        private bool firstBlood;
        private readonly Dictionary<int, ulong> lastKillerOfTeam = new();   // equipo → rata que le mató la última
        private readonly Dictionary<ulong, int> streakTurns = new();        // rata → turnos suyos seguidos matando
        private readonly HashSet<ulong> onFire = new();
        private readonly Dictionary<int, float> worstHpOfTeam = new();      // para las remontadas
        private bool comebackSaid;

        /// <summary>Para las pruebas: ¿está esta rata en racha?</summary>
        public static bool IsOnFire(ulong ratId) => Instance != null && Instance.onFire.Contains(ratId);
        /// <summary>Para las pruebas: los textos del kill feed, del más nuevo al más viejo.</summary>
        public static IEnumerable<string> FeedTexts { get { if (Instance != null) for (int i = Instance.feed.Count - 1; i >= 0; i--) yield return Instance.feed[i].text; } }
        /// <summary>Para las pruebas: lo último que ha salido en el cartel del narrador.</summary>
        public static string LastBanner { get; private set; }
        /// <summary>Para las pruebas: cuántas veces se ha ido la cámara a una muerte gorda.</summary>
        public static int DeathCams { get; private set; }

        private void Awake()
        {
            Instance = this;
            NetworkHealth.OnDiedClient += OnDied;
            NetworkHealth.OnDamagedClient += OnDamaged;
        }

        private void OnDestroy()
        {
            NetworkHealth.OnDiedClient -= OnDied;
            NetworkHealth.OnDamagedClient -= OnDamaged;
            if (Instance == this) Instance = null;
        }

        private void ResetMatch()
        {
            turnRat = ulong.MaxValue; liveRat = ulong.MaxValue; turnTeam = -1; turnKills = 0; firstBlood = false;
            lastKillerOfTeam.Clear(); streakTurns.Clear(); onFire.Clear(); worstHpOfTeam.Clear();
            comebackSaid = false; feed.Clear(); queue.Clear();
        }

        private NetworkTurnManager seenTm;

        private void Update()
        {
            var tm = NetworkTurnManager.Instance;
            if (tm != seenTm) { seenTm = tm; ResetMatch(); }
            if (tm == null || !tm.IsSpawned) return;
            SyncTurn(tm);
            NarratorUpdate();
            FireUpdate();
            ComebackWatch(tm);
        }

        /// <summary>Mira si ha cambiado el turno (en Update y también antes de contar una muerte).</summary>
        private void SyncTurn(NetworkTurnManager tm)
        {
            // ---- cambio de turno ----
            // Las muertes de la transición (la granada que revienta después, el ahogado que
            // tarda en hundirse...) son del turno que acaba: la cuenta se cierra cuando EMPIEZA
            // el turno siguiente, y hasta entonces todo se apunta a la última rata que jugó.
            ulong now = tm.InTransition.Value ? ulong.MaxValue : tm.CurrentRatId.Value;
            if (now != ulong.MaxValue && now != liveRat)
            {
                if (turnRat != ulong.MaxValue) TurnEnded(tm);
                turnRat = now;
                turnTeam = tm.CurrentTeam.Value;
                turnKills = 0;
                turnFired = false;
            }
            liveRat = now;
            if (now != ulong.MaxValue)
            {
                lastTimeLeft = tm.TurnTimeRemaining.Value;
                var cur = tm.CurrentRat;
                if (cur != null && cur.FiredThisTurn) turnFired = true;
            }
        }

        /// <summary>Acaba el turno de <see cref="turnRat"/>: rachas y "turno perdido".</summary>
        /// <summary>Para las pruebas: lo último que ha pasado (turnos cerrados y muertes contadas).</summary>
        public static readonly List<string> TestTrace = new();
        private static void Trace(string s) { TestTrace.Add(s); if (TestTrace.Count > 30) TestTrace.RemoveAt(0); }

        private void TurnEnded(NetworkTurnManager tm)
        {
            var rat = Find(turnRat);
            Trace($"fin turno {turnRat} muertes={turnKills} racha={(streakTurns.TryGetValue(turnRat, out int st0) ? st0 : 0)}");
            if (turnKills > 0)
            {
                int n = streakTurns.TryGetValue(turnRat, out int s) ? s + 1 : 1;
                streakTurns[turnRat] = n;
                if (n >= 2 && rat != null && onFire.Add(turnRat))
                    Say(Pick("¡{0} ESTÁ EN RACHA!", "¡{0} ESTÁ QUE ARDE!", "¡QUE ALGUIEN PARE A {0}!"), Name(rat), 2);
            }
            else
            {
                streakTurns.Remove(turnRat);
                onFire.Remove(turnRat);
                // Se le acabó el tiempo sin hacer nada (y sigue viva)
                if (rat != null && !turnFired && lastTimeLeft < 0.6f && rat.Health != null && !rat.Health.IsDead.Value)
                    Say(Pick("¡{0} SE HA QUEDADO EMPANADA!", "¡{0} HA PERDIDO EL TURNO MIRANDO LAS MUSARAÑAS!", "¡DESPIERTA, {0}!"), Name(rat), 0);
            }
        }

        // ---------------- muertes ----------------
        private void OnDied(NetworkHealth victim, NetworkPlayerMovement killer, DamageType type)
        {
            var vm = victim != null ? victim.GetComponent<NetworkPlayerMovement>() : null;
            if (vm == null || vm.IsTestDummy) return;
            var tmNow = NetworkTurnManager.Instance;
            if (tmNow != null && tmNow.IsSpawned) SyncTurn(tmNow);   // por si el turno acaba de cambiar este mismo fotograma
            onFire.Remove(vm.NetworkObjectId);
            streakTurns.Remove(vm.NetworkObjectId);
            string v = Name(vm);
            bool self = killer == null || killer == vm;
            bool friendly = !self && killer.TeamIndex.Value == vm.TeamIndex.Value;
            string k = self ? v : Name(killer);

            // --- kill feed ---
            string line = self ? SelfLine(type) : friendly ? Pick("{0} se ha cargado a {1}… ¡DE SU PROPIO EQUIPO!", "{0} ha hecho limpieza en casa: adiós, {1}") : KillLine(type);
            AddFeed(Loc.F(line, k, v), self || friendly ? new Color(1f, 0.6f, 0.3f) : TurnHUD.TeamTextColor(killer != null ? killer.TeamIndex.Value : vm.TeamIndex.Value));

            // --- narrador y cámara ---
            bool byTurnRat = killer != null && killer.NetworkObjectId == turnRat;
            Trace($"muere {vm.NetworkObjectId} por {(killer != null ? killer.NetworkObjectId.ToString() : "nadie")} (turno de {turnRat}, cuenta={byTurnRat})");
            if (byTurnRat && !self && !friendly) turnKills++;
            float dist = killer != null && !self ? Vector2.Distance(killer.transform.position, victim.BodyCenter) : 0f;

            if (byTurnRat && turnKills == 2) { Say(Pick("¡DOBLE MUERTE!", "¡DOS DE UN GOLPE!", "¡DOBLETE, SEÑORAS Y SEÑORES!"), k, 3); DeathCam(victim.BodyCenter); }
            else if (byTurnRat && turnKills >= 3) { Say(turnKills == 3 ? Pick("¡TRIPLE MUERTE!", "¡TRES PA'L HOYO!") : Pick("¡MASACRE!", "¡CARNICERÍA! ¡{0} NO TIENE PIEDAD!"), k, 4); DeathCam(victim.BodyCenter); }
            else if (self) Say(type == DamageType.Water ? Pick("¡{0} SE HA TIRADO AL AGUA ÉL SOLITO!", "¡{0} SE HA IDO A NADAR SIN FLOTADOR!")
                                                         : Pick("¡{0} SE HA SUICIDADO! ¡APLAUSOS!", "¡{0} SE HA REVENTADO SOLO! ¡QUÉ ARTE!", "¡AUTOGOL DE {0}!"), v, 2);
            else if (friendly) Say(Pick("¡FUEGO AMIGO! ¡{0}, ESO ERA DE LOS TUYOS!", "¡{0} TRAICIONA A LOS SUYOS!"), k, 2);
            else if (lastKillerOfTeam.TryGetValue(killer.TeamIndex.Value, out ulong old) && old == vm.NetworkObjectId)
                Say(Pick("¡VENGANZA! ¡{0} SE LA DEVUELVE!", "¡{0} SE COBRA LA DEUDA!"), k, 2);
            else if (dist > 22f) { Say(Pick("¡TIRO DE PUNTA A PUNTA DE {0}!", "¡{0} LA HA METIDO DESDE SU CASA!"), k, 2); DeathCam(victim.BodyCenter); }
            else if (!firstBlood) Say(Pick("¡PRIMERA SANGRE PARA {0}!", "¡{0} ABRE EL MARCADOR!"), k, 1);
            else if (type == DamageType.Water) Say(Pick("¡AL AGUA, PATOS!", "¡{1} SE VA A DORMIR CON LOS PECES!"), k, 1, v);

            if (!self && !friendly) lastKillerOfTeam[vm.TeamIndex.Value] = killer.NetworkObjectId;
            firstBlood = true;

            // ¿Queda una sola rata en su equipo? (la última en pie)
            int alive = 0;
            NetworkPlayerMovement survivor = null;
            foreach (var m in NetworkPlayerMovement.All)
                if (m != null && m != vm && !m.IsTestDummy && m.TeamIndex.Value == vm.TeamIndex.Value && m.Health != null && !m.Health.IsDead.Value) { alive++; survivor = m; }
            if (alive == 1) Say(Pick("¡{0} ES LA ÚLTIMA DE SU EQUIPO!", "¡A {0} SOLO LE QUEDA REZAR!"), Name(survivor), 1);
        }

        private static string KillLine(DamageType t) => t switch
        {
            DamageType.Water => Pick("{0} ha mandado a {1} a nadar con los peces", "{0} ha ahogado a {1} como a un gatito"),
            DamageType.Drown => Pick("{0} ha ahogado a {1} a manguerazos", "{1} ha tragado demasiada agua de {0}"),
            DamageType.Fire => Pick("{0} ha hecho barbacoa de {1}", "{1} ha salido muy hecha por culpa de {0}"),
            DamageType.Fall => Pick("{1} se ha estampado contra el suelo (gracias, {0})", "{0} ha enseñado a volar a {1}… sin alas"),
            DamageType.Melee => Pick("{0} ha molido a palos a {1}", "{0} le ha dado matarile a {1} a mano"),
            DamageType.Poison => Pick("{0} ha envenenado a {1} poco a poco", "{1} no ha superado el veneno de {0}"),
            DamageType.Bullet => Pick("{0} ha agujereado a {1}", "{0} le ha metido plomo a {1}"),
            DamageType.Acid => Pick("{1} se ha disuelto (gracias, {0})", "{0} ha convertido a {1} en sopa"),
            DamageType.Electric => Pick("{1} ha salido frita (gracias, {0})", "{0} ha electrocutado a {1}"),
            _ => Pick("{0} ha reventado a {1}", "{0} ha esparcido a {1} por todo el mapa", "{0} ha hecho picadillo a {1}", "{0} ha mandado a {1} al otro barrio"),
        };

        private static string SelfLine(DamageType t) => t switch
        {
            DamageType.Water => Pick("{1} se ha tirado al agua solita", "{1} ha olvidado que no sabe nadar"),
            DamageType.Fall => Pick("{1} ha descubierto la gravedad", "{1} se ha caído como una fruta madura"),
            DamageType.Fire => Pick("{1} se ha quemado jugando con fuego", "{1} se ha hecho barbacoa a sí misma"),
            _ => Pick("{1} se ha matado solita", "{1} se ha reventado con lo suyo", "{1} ha confundido la granada con la cena"),
        };

        // ---------------- golpes ----------------
        private float flashAlpha;

        private void OnDamaged(NetworkHealth victim, int amount, bool lethal)
        {
            if (victim == null) return;
            var vm = victim.GetComponent<NetworkPlayerMovement>();
            // Si le hacen daño a una rata en racha, se le apaga el fuego
            if (vm != null && onFire.Remove(vm.NetworkObjectId))
            {
                streakTurns.Remove(vm.NetworkObjectId);
                Say(Pick("¡SE ACABÓ LA RACHA DE {0}!", "¡LE HAN APAGADO EL FUEGO A {0}!"), Name(vm), 1);
            }
            // Pantallazo blanco: a partir de 30 de daño, más fuerte cuanto más
            if (amount >= 30 && ComicHit.Flashes && PlayerPrefs.GetInt("opt_shake", 1) == 1)
                flashAlpha = Mathf.Max(flashAlpha, Mathf.Clamp01((amount - 20f) / 120f) * 0.55f + (lethal ? 0.1f : 0f));
            LastHitFlash = flashAlpha;
        }

        /// <summary>Para las pruebas: la fuerza del último pantallazo blanco.</summary>
        public static float LastHitFlash { get; private set; }

        // ---------------- cámara de muerte ----------------
        private void DeathCam(Vector2 at)
        {
            DeathCams++;
            var cam = CameraFollow.Instance;
            if (cam == null || DeathReplay.OwnsCamera || FinalCut.Active) return;   // 0.99.13: de uno en uno
            cam.FocusOnImpact(at, 1.6f);
            cam.Punch(0.9f);
            cam.Shake(0.3f, 0.4f);
        }

        // ---------------- rachas: fuego en la cabeza ----------------
        private float fireTick;

        private void FireUpdate()
        {
            if (onFire.Count == 0) return;
            fireTick -= Time.deltaTime;
            if (fireTick > 0f) return;
            fireTick = 0.07f;
            foreach (var id in onFire)
            {
                var m = Find(id);
                if (m == null || m.Health == null || m.Health.IsDead.Value || !m.isActiveAndEnabled) continue;
                Vector2 head = m.Health.BodyCenter + Vector2.up * 0.55f;
                Fx.Sparks(head + new Vector2(Random.Range(-0.15f, 0.15f), 0f), 2, Random.value < 0.5f ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.85f, 0.2f), 0.8f, 2f);
            }
        }

        // ---------------- remontadas ----------------
        private float comebackCheck;

        private void ComebackWatch(NetworkTurnManager tm)
        {
            if (comebackSaid || Time.time < comebackCheck) return;
            comebackCheck = Time.time + 1f;
            // Vida por equipo
            var hp = new Dictionary<int, float>();
            var max = new Dictionary<int, float>();
            foreach (var m in NetworkPlayerMovement.All)
            {
                if (m == null || m.IsTestDummy || m.Health == null || m.TeamIndex.Value < 0) continue;
                int t = m.TeamIndex.Value;
                hp.TryGetValue(t, out float h); max.TryGetValue(t, out float mx);
                hp[t] = h + (m.Health.IsDead.Value ? 0f : Mathf.Max(0, m.Health.CurrentHealth.Value));
                max[t] = mx + m.Health.MaxHealth;
            }
            if (hp.Count < 2) return;
            foreach (var kv in hp)
            {
                float frac = max[kv.Key] > 0f ? kv.Value / max[kv.Key] : 0f;
                worstHpOfTeam[kv.Key] = Mathf.Min(worstHpOfTeam.TryGetValue(kv.Key, out float w) ? w : 1f, frac);
            }
            // Remontada: un equipo que estuvo por debajo del 30 % va ahora primero
            int leader = -1; float best = -1f;
            foreach (var kv in hp) if (kv.Value > best) { best = kv.Value; leader = kv.Key; }
            if (leader >= 0 && worstHpOfTeam.TryGetValue(leader, out float worst) && worst < 0.3f && best > 0f)
            {
                bool clear = true;
                foreach (var kv in hp) if (kv.Key != leader && kv.Value > best * 0.8f) clear = false;
                if (clear) { comebackSaid = true; Say(Pick("¡REMONTADA DE {0}! ¡NO LO PUEDO CREER!", "¡{0} HA RESUCITADO!"), tm.TeamDisplayName(leader).ToUpperInvariant(), 2); }
            }
        }

        // =========================================================
        //  NARRADOR
        // =========================================================
        private struct Line { public string text; public int prio; public float at; }
        private readonly List<Line> queue = new();
        private string bannerText;
        private float bannerAt = -10f, lastSpoke = -10f;
        private const float BannerTime = 2.6f, Gap = 3.2f;

        /// <summary>Pone una frase en cola (prioridad 0..4: lo más gordo pasa delante y lo flojo caduca).</summary>
        private void Say(string format, string a, int prio, string b = null)
        {
            if (!NarratorOn) return;
            string text = Loc.F(format, a, b ?? a).ToUpperInvariant();
            // Si ya hay algo más importante esperando, lo flojo ni entra
            queue.Add(new Line { text = text, prio = prio, at = Time.unscaledTime });
            if (queue.Count > 4) { queue.Sort((x, y) => y.prio.CompareTo(x.prio)); queue.RemoveAt(queue.Count - 1); }
        }

        private void NarratorUpdate()
        {
            if (queue.Count == 0) return;
            float now = Time.unscaledTime;
            // Las frases flojas caducan a los 4 s (ya no vienen a cuento)
            queue.RemoveAll(l => l.prio < 2 && now - l.at > 4f);
            if (queue.Count == 0) return;
            // Lo gordo (prio ≥ 3) se salta el descanso
            int bestI = 0;
            for (int i = 1; i < queue.Count; i++) if (queue[i].prio > queue[bestI].prio) bestI = i;
            if (now - lastSpoke < Gap && queue[bestI].prio < 3) return;
            var l = queue[bestI];
            queue.RemoveAt(bestI);
            lastSpoke = now;
            bannerText = l.text;
            bannerAt = now;
            LastBanner = l.text;
            RatVoice.Announce(l.text);
            Sfx.Play(Sfx.Id.Whack, 0.3f, 0.05f);
        }

        // =========================================================
        //  KILL FEED
        // =========================================================
        private struct FeedLine { public string text; public Color color; public float at; }
        private readonly List<FeedLine> feed = new();
        private const float FeedTime = 8f;

        private void AddFeed(string text, Color c)
        {
            feed.Add(new FeedLine { text = text, color = c, at = Time.unscaledTime });
            if (feed.Count > 5) feed.RemoveAt(0);
        }

        // =========================================================
        //  DIBUJO
        // =========================================================
        private GUIStyle bannerStyle, feedStyle;
        private float builtScale = -1f;

        private void OnGUI()
        {
            if (FinalCut.Active) return;   // 0.99.13: el golpe final, limpio
            if (NetworkTurnManager.Instance == null || Event.current.type != EventType.Repaint) return;
            float scale = Mathf.Max(0.6f, Screen.height / 1080f) * Accessibility.HudScale;
            if (bannerStyle == null || !Mathf.Approximately(builtScale, scale))
            {
                builtScale = scale;
                bannerStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(46 * scale), wordWrap = true };
                if (TrenchGUI.Stencil != null) bannerStyle.font = TrenchGUI.Stencil;
                feedStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = Mathf.RoundToInt(17 * scale), wordWrap = false };
                if (TrenchGUI.Typewriter != null) feedStyle.font = TrenchGUI.Typewriter;
            }

            // Pantallazo blanco de los golpes gordos
            if (flashAlpha > 0.01f)
            {
                var c0 = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, flashAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = c0;
                flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.unscaledDeltaTime * 3.5f);
            }

            // Cartel del narrador: entra de golpe, tiembla un poco y se va
            float t = Time.unscaledTime - bannerAt;
            if (bannerText != null && t < BannerTime)
            {
                float a = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((BannerTime - t) / 0.4f);
                float pop = 1f + 0.25f * Mathf.Max(0f, 1f - t / 0.18f);
                float shake = t < 0.35f ? Mathf.Sin(t * 90f) * 4f * scale * (1f - t / 0.35f) : 0f;
                float w = Mathf.Min(Screen.width * 0.9f, 1300f * scale), h = 150f * scale;
                var r = new Rect((Screen.width - w) * 0.5f + shake, Screen.height * 0.2f - h * 0.5f, w, h);
                var m = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), r.center);
                var c0 = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.55f * a);
                GUI.DrawTexture(new Rect(r.x, r.y + h * 0.18f, r.width, h * 0.64f), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.8f, 0.2f, a);
                GUI.DrawTexture(new Rect(r.x, r.y + h * 0.18f, r.width, 4f * scale), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x, r.y + h * 0.82f - 4f * scale, r.width, 4f * scale), Texture2D.whiteTexture);
                GUI.color = c0;
                bannerStyle.normal.textColor = new Color(0f, 0f, 0f, a * 0.9f);
                GUI.Label(new Rect(r.x + 4f * scale, r.y + 4f * scale, r.width, r.height), bannerText, bannerStyle);
                bannerStyle.normal.textColor = new Color(1f, 0.92f, 0.45f, a);
                GUI.Label(r, bannerText, bannerStyle);
                GUI.matrix = m;
            }

            // Kill feed (arriba a la derecha, debajo del aviso de pausa)
            float y = 44f * scale, now = Time.unscaledTime;
            for (int i = feed.Count - 1; i >= 0; i--)
            {
                var f = feed[i];
                float age = now - f.at;
                if (age > FeedTime) continue;
                float a = Mathf.Clamp01(age / 0.2f) * Mathf.Clamp01((FeedTime - age) / 0.8f);
                float slide = (1f - Mathf.Clamp01(age / 0.2f)) * 60f * scale;
                var r = new Rect(Screen.width * 0.35f + slide, y, Screen.width * 0.65f - 18f * scale, 26f * scale);
                var c0 = GUI.color;
                float tw = feedStyle.CalcSize(new GUIContent(f.text)).x;
                GUI.color = new Color(0f, 0f, 0f, 0.45f * a);
                GUI.DrawTexture(new Rect(r.xMax - tw - 12f * scale, r.y, tw + 16f * scale, r.height), Texture2D.whiteTexture);
                GUI.color = c0;
                feedStyle.normal.textColor = new Color(f.color.r, f.color.g, f.color.b, a);
                GUI.Label(r, f.text, feedStyle);
                y += 30f * scale;
            }
        }

        // ---------------- utilidades ----------------
        private static string Pick(params string[] options) => options[Random.Range(0, options.Length)];

        private static string Name(NetworkPlayerMovement m) => m == null ? "?" : m.RatName.Value.IsEmpty ? "?" : m.RatName.Value.ToString();

        private static NetworkPlayerMovement Find(ulong id)
        {
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.NetworkObjectId == id) return m;
            return null;
        }
    }
}
