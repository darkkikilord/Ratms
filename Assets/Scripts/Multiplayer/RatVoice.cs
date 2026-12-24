using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.33 — VOZ PROPIA DE CADA RATA (estilo "galimatías" de dibujos animados).
    ///
    ///  Antes todas las ratas usaban el mismo clip (<c>Sfx.Id.Voice</c>) más
    ///  agudo o más grave. Ahora cada una tiene una VOZ sintetizada a partir de
    ///  su aspecto (<see cref="RatLook"/>, que es igual en todos los PCs):
    ///   • TONO según el cuerpo (gigante grave, enana aguda) ± un poco al azar.
    ///   • TAMAÑO DE GARGANTA (formantes): cambia el "color" de las vocales.
    ///   • ASPEREZA (ruido), VIBRATO y VELOCIDAD al hablar.
    ///   • ONDA: más "zumbido" (diente de sierra) o más "pito" (pulso).
    ///
    ///  Cómo se sintetiza una sílaba: una onda a la frecuencia de la voz pasa por
    ///  dos RESONADORES (los formantes F1 y F2 de la vocal: a, e, i, o, u) — es
    ///  lo que hace la garganta de verdad — y delante va un chasquido de ruido
    ///  corto (la "consonante"). Varias sílabas con una entonación = una frase.
    ///
    ///  Clips por rata y tipo de frase (<see cref="Kind"/>), generados la primera
    ///  vez que hacen falta (~1 ms) y guardados. Se oyen a la IZQUIERDA o a la
    ///  DERECHA según dónde esté la rata en la pantalla, y más flojo si no se ve.
    ///  Volumen: general × "Voces de las ratas" (<c>opt_voices</c>).
    /// </summary>
    public static class RatVoice
    {
        public enum Kind : byte
        {
            /// <summary>Galimatías: burla (P) o frase al empezar el turno.</summary>
            Talk,
            /// <summary>"¡Ay!" de un golpe flojo.</summary>
            Ouch,
            /// <summary>"¡Aaagh!" de un golpe fuerte o una amputación.</summary>
            Hurt,
            /// <summary>"¡Ja, ja, ja!"</summary>
            Laugh,
            /// <summary>Grito largo al reventar.</summary>
            Death,
            /// <summary>"¡Hup!" de la voltereta.</summary>
            Hup,
            /// <summary>"¡Eh!" al empezar su turno.</summary>
            Hey,
            /// <summary>Grito y gorgoteo al caer al agua.</summary>
            Splash,
            /// <summary>1.0: "¡hiii!", el susto de ver que le apuntan.</summary>
            Gasp,
            /// <summary>1.0: "¡aaaaaah!" temblando, con la granada al lado.</summary>
            Panic,
            /// <summary>1.0: traga saliva.</summary>
            Gulp,
        }

        private const int Rate = 22050;
        private const int Variants = 4;

        /// <summary>Volumen de las voces (Opciones), 0-1.</summary>
        public static float Volume
        {
            get => PlayerPrefs.GetFloat("opt_voices", 0.8f);
            set => PlayerPrefs.SetFloat("opt_voices", Mathf.Clamp01(value));
        }

        /// <summary>Para las pruebas: cuántas frases se han dicho y cuántos clips distintos hay.</summary>
        public static int Said;
        public static int ClipCount => clips.Count;

        private static readonly Dictionary<(ulong, Kind, int), AudioClip> clips = new();
        private static readonly List<AudioSource> sources = new();
        private static int next;

        // ------------------------------------------------------------
        //  PERFIL DE VOZ
        // ------------------------------------------------------------
        public struct Profile
        {
            public float f0;         // tono base (Hz)
            public float throat;     // escala de formantes (garganta pequeña > 1)
            public float rasp;       // ruido (0-0.4)
            public float vibDepth;   // vibrato (fracción del tono)
            public float vibRate;    // Hz
            public float syllable;   // segundos por sílaba
            public float buzz;       // 0 = pulso (pito), 1 = sierra (zumbido)
            // 0.40: efectos del TIPO de voz
            public RatLook.VoiceType type;
            public bool whisper;     // sin tono: solo aire (susurro)
            public float ring;       // modulación en anillo en Hz (robot), 0 = no
            public int crush;        // niveles de cuantización (robot), 0 = no
            public float sub;        // octava grave añadida (demonio)
            public float drive;      // saturación (ogro, demonio)
            public float wobble;     // el tono se tambalea (borracha)
            public float nasal;      // tercer formante agudo (pito)
            public float monotone;   // 1 = sin entonación (robot)
            // 1.0: lo que pone el CUERPO (creador de ratas), encima del tipo de voz
            public float bleat, bleatRate;   // la voz tiembla a golpes: cabra, cerdo, araña...
            public float bubble;             // burbujea (tentáculos)
            public float hiss;               // sisea (serpiente, sin dientes, aparato)
            public float chorus;             // hablan varias a la vez (más de una cabeza)
            public float spring;             // rebota (muelles)
            public float meow;               // sube y baja en cada sílaba (gata)
            public float cluck;              // sílabas cortadas con un gallo al final (pollo)
        }

        /// <summary>El tipo de voz real (si es "automática", sale del aspecto: casi siempre normal).</summary>
        public static RatLook.VoiceType TypeOf(ulong lookCode)
        {
            var look = RatLook.Unpack(lookCode);
            if (look.voice != RatLook.VoiceType.Auto) return look.voice;
            int h = (int)((lookCode * 2654435761UL) >> 7) & 0xFF;
            // 45 % normal; el resto repartido entre los tipos raros
            if (h < 115) return RatLook.VoiceType.Normal;
            return (RatLook.VoiceType)(2 + (h % (RatLook.Voices - 2)));
        }

        /// <summary>La voz de un aspecto. Determinista: el mismo código suena igual en todos los PCs.</summary>
        public static Profile ProfileOf(ulong lookCode)
        {
            RatBuild? body = null; bool demon = false;
            if (bodies.TryGetValue(lookCode, out var known)) { lookCode = known.look; body = known.build; demon = known.demon; }
            var look = RatLook.Unpack(lookCode);
            var rng = new System.Random((int)(lookCode ^ (lookCode >> 32)) * 31 + 7);
            float R() => (float)rng.NextDouble();
            float f0 = look.body switch
            {
                RatLook.BodyType.Enana => 330f, RatLook.BodyType.Flaca => 265f, RatLook.BodyType.Cabezona => 240f,
                RatLook.BodyType.Erguida => 225f, RatLook.BodyType.Salchicha => 215f, RatLook.BodyType.Jorobada => 200f,
                RatLook.BodyType.Topo => 190f, RatLook.BodyType.Gorda => 165f, RatLook.BodyType.Musculosa => 145f,
                RatLook.BodyType.Gigante => 118f, _ => 210f,
            };
            float throat = Mathf.Lerp(0.82f, 1.25f, Mathf.InverseLerp(110f, 340f, f0)) * (0.92f + R() * 0.16f);
            var p = new Profile
            {
                f0 = f0 * (0.86f + R() * 0.28f),
                throat = throat,
                rasp = look.fur == RatLook.FurType.Sarnosa || look.fur == RatLook.FurType.Zombi || look.fur == RatLook.FurType.Canosa
                       ? 0.22f + R() * 0.18f : R() * 0.14f,
                vibDepth = 0.005f + R() * 0.03f,
                vibRate = 4.5f + R() * 3f,
                syllable = 0.065f + R() * 0.045f,
                buzz = R(),
            };
            // 0.40: TIPO de voz encima del aspecto
            p.type = TypeOf(lookCode);
            switch (p.type)
            {
                case RatLook.VoiceType.Ardilla: p.f0 *= 1.85f; p.throat *= 1.35f; p.syllable *= 0.7f; break;
                case RatLook.VoiceType.Ogro: p.f0 *= 0.58f; p.throat *= 0.78f; p.rasp = 0.35f; p.drive = 2.5f; p.syllable *= 1.25f; break;
                case RatLook.VoiceType.Robot: p.ring = 70f; p.crush = 7; p.monotone = 1f; p.vibDepth = 0f; p.buzz = 0f; break;
                case RatLook.VoiceType.Abuela: p.f0 *= 1.2f; p.vibDepth = 0.075f; p.vibRate = 5.2f; p.rasp = 0.28f; p.throat *= 1.08f; p.syllable *= 1.15f; break;
                case RatLook.VoiceType.Susurro: p.whisper = true; p.syllable *= 1.1f; break;
                case RatLook.VoiceType.Demonio: p.f0 *= 0.5f; p.throat *= 0.72f; p.sub = 0.8f; p.drive = 4f; p.rasp = 0.3f; break;
                case RatLook.VoiceType.Tenor: p.vibDepth = 0.05f; p.vibRate = 6f; p.syllable *= 1.6f; p.rasp = 0f; p.buzz = 0.35f; break;
                case RatLook.VoiceType.Pito: p.f0 *= 1.35f; p.nasal = 0.9f; p.throat *= 1.25f; break;
                case RatLook.VoiceType.Borracha: p.wobble = 0.14f; p.syllable *= 1.35f; p.rasp += 0.1f; break;
                // 0.50
                case RatLook.VoiceType.Locutor: p.f0 *= 0.72f; p.throat *= 0.86f; p.sub = 0.3f; p.crush = 14; p.vibDepth = 0.004f; p.syllable *= 1.2f; p.rasp = 0.05f; break;   // radio de madrugada
                case RatLook.VoiceType.Pato: p.f0 *= 1.15f; p.nasal = 1.4f; p.rasp = 0.3f; p.buzz = 0.1f; p.syllable *= 0.85f; break;
                case RatLook.VoiceType.Mafioso: p.f0 *= 0.68f; p.throat *= 0.82f; p.rasp = 0.32f; p.drive = 1.6f; p.syllable *= 1.45f; p.vibDepth = 0.01f; break;
                case RatLook.VoiceType.Helio: p.f0 *= 2.3f; p.throat *= 1.6f; p.syllable *= 0.62f; break;
            }
            if (body.HasValue) BodyVoice(ref p, body.Value, look.voice == RatLook.VoiceType.Auto, demon);
            return p;
        }

        // ------------------------------------------------------------
        //  1.0 — CADA CUERPO, SU VOZ (creador de ratas)
        // ------------------------------------------------------------
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<ulong, (ulong look, RatBuild build, bool demon)> bodies = new();
        private static int hornsItem = -1;

        /// <summary>El código de voz de una rata: su aspecto y, si tiene un cuerpo raro, también el cuerpo.</summary>
        public static ulong CodeOf(ulong lookCode, RatStyle style)
        {
            var (_, _, _, d, e) = style.Pack();
            // Los cuernecitos de demonio también le ponen voz: un Lucifer con voz de pito no asusta a nadie
            if (hornsItem < 0) hornsItem = 1 + System.Array.FindIndex(Cosmetics.Of(RatStyle.Slot.Hat), i => i.name == "Cuernecitos de demonio");   // las prendas cuentan desde 1
            bool demon = hornsItem > 0 && style.Item(RatStyle.Slot.Hat) == hornsItem;
            if (d == 0 && e == 0 && !demon || lookCode == 0) return lookCode;
            ulong code = lookCode ^ (d * 0x9E3779B97F4A7C15UL) ^ (e * 0xC2B2AE3D27D4EB4FUL) ^ (demon ? 0x666UL << 20 : 0UL) | 1UL;
            bodies[code] = (lookCode, style.build, demon);
            return code;
        }

        /// <summary>Lo que le hace el cuerpo a la voz. Se acumula: una cabra con tres cabezas bala a coro.</summary>
        private static void BodyVoice(ref Profile p, RatBuild b, bool free, bool demon)
        {
            // Más grande, más grave; con cuello de jirafa, además, retumba
            float size = b.wide + b.tall + b.belly * 0.5f;
            p.f0 *= Mathf.Clamp(1f - size * 0.028f, 0.62f, 1.3f);
            p.throat *= Mathf.Clamp(1f - b.neck * 0.014f - b.head * 0.02f, 0.72f, 1.12f);
            if (b.heads > 0) p.chorus = Mathf.Max(p.chorus, 0.5f + 0.25f * b.heads);

            void Shake(ref Profile q, float depth, float rate) { if (depth > q.bleat) { q.bleat = depth; q.bleatRate = rate; } }
            switch (b.legType)
            {
                case RatBuild.LegGoat: Shake(ref p, 0.85f, 9.5f); p.nasal = Mathf.Max(p.nasal, 0.5f); break;
                case RatBuild.LegChicken: p.cluck = 1f; p.f0 *= 1.25f; p.nasal = Mathf.Max(p.nasal, 0.6f); break;
                case RatBuild.LegSpider: Shake(ref p, 0.6f, 34f); p.hiss = Mathf.Max(p.hiss, 0.3f); break;
                case RatBuild.LegSpring: p.spring = 0.3f; break;
                case RatBuild.LegTentacle: p.bubble = 0.8f; break;
                case RatBuild.LegWheel: Shake(ref p, 0.5f, 26f); p.buzz = 1f; break;
            }
            if (b.handType == RatBuild.HandTentacle) p.bubble = Mathf.Max(p.bubble, 0.8f);
            if (b.tailTip == RatBuild.TipSnake || b.eyeType == RatBuild.EyeSnake || b.mark == RatBuild.MarkScales) p.hiss = Mathf.Max(p.hiss, 0.55f);
            switch (b.nose)
            {
                case RatBuild.NosePig: Shake(ref p, 0.8f, 27f); p.rasp = Mathf.Max(p.rasp, 0.4f); p.f0 *= 0.85f; break;
                case RatBuild.NoseClown: p.nasal = Mathf.Max(p.nasal, 1.3f); p.f0 *= 1.3f; p.spring = Mathf.Max(p.spring, 0.12f); break;
                case RatBuild.NoseTrunk: p.f0 *= 0.75f; p.throat *= 0.75f; p.buzz = 1f; p.drive = Mathf.Max(p.drive, 3f); p.nasal = Mathf.Max(p.nasal, 0.7f); break;
                case RatBuild.NoseSkull: Shake(ref p, 0.7f, 41f); p.rasp = Mathf.Max(p.rasp, 0.35f); break;
            }
            if (b.earType == RatBuild.EarCat) p.meow = 0.4f;
            if (b.earType == RatBuild.EarRabbit) p.f0 *= 1.2f;
            if (b.eyeType == RatBuild.EyeSleepy) { p.syllable *= 1.35f; p.wobble = Mathf.Max(p.wobble, 0.1f); }
            if (b.teeth == RatBuild.TeethNone || b.teeth == RatBuild.TeethBraces || b.teeth == RatBuild.TeethBuck) p.hiss = Mathf.Max(p.hiss, 0.35f);
            // Los que solo cambian la piel también suenan distinto
            if (b.mark == RatBuild.MarkRibs || b.eyeType == RatBuild.EyeEmpty) { p.rasp = Mathf.Max(p.rasp, 0.45f); p.f0 *= 0.88f; Shake(ref p, 0.35f, 38f); }   // medio muerta: carraspera
            if (b.mark == RatBuild.MarkPatches || b.eyeType == RatBuild.EyeButton) p.chorus = Mathf.Max(p.chorus, 0.4f);   // está hecha de varias, y se nota
            if (b.mark == RatBuild.MarkMould) p.bubble = Mathf.Max(p.bubble, 0.35f);
            // Cuernos: habla desde el infierno
            if (b.Has(RatBuild.OddHorns) || demon) { p.f0 *= 0.7f; p.throat *= 0.86f; p.sub = Mathf.Max(p.sub, 0.7f); p.drive = Mathf.Max(p.drive, 2.6f); p.f0 = Mathf.Min(p.f0, free ? 135f : 190f); }
            if (b.Has(RatBuild.OddUnicorn)) { p.vibDepth = Mathf.Max(p.vibDepth, 0.05f); p.f0 *= 1.15f; }
            if (b.Has(RatBuild.OddFin)) p.bubble = Mathf.Max(p.bubble, 0.45f);
        }

        // ------------------------------------------------------------
        //  REPRODUCIR
        // ------------------------------------------------------------
        /// <summary>
        ///  La rata dice algo (solo en ESTE PC; quien lo llama ya se encarga de
        ///  que pase en todos, p. ej. desde un ClientRpc).
        /// </summary>
        // ------------------------------------------------------------
        //  0.83 — VOCES PREPARADAS EN SEGUNDO PLANO
        // ------------------------------------------------------------
        //  Fabricar un sonido cuesta ~2 ms. Antes se hacía en el momento del
        //  golpe (varias ratas por explosión → tirón). Ahora, en cuanto se
        //  conoce el aspecto de una rata, se fabrican TODAS sus voces en otro
        //  hilo (Synth solo hace cuentas, como la música) y Get solo las envuelve.

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<(ulong, Kind, int), float[]> ready = new();
        private static readonly HashSet<ulong> warmed = new();

        private static System.Random SeedOf(ulong lookCode, Kind kind, int variant) =>
            new System.Random((int)lookCode * 17 + (int)kind * 101 + variant * 7919);

        /// <summary>Empieza a fabricar en otro hilo todas las voces de este aspecto (una vez por aspecto).</summary>
        public static void Prewarm(ulong lookCode)
        {
            if (lookCode == 0 || Application.isBatchMode || !warmed.Add(lookCode)) return;
            if (warmed.Count > 200) { warmed.Clear(); warmed.Add(lookCode); }
            var p = ProfileOf(lookCode);
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    foreach (Kind kind in System.Enum.GetValues(typeof(Kind)))
                        for (int v = 0; v < Variants; v++)
                        {
                            var key = (lookCode, kind, v);
                            if (!ready.ContainsKey(key)) ready[key] = Synth(p, kind, SeedOf(lookCode, kind, v));
                        }
                }
                catch (System.Exception e) { Debug.LogWarning($"[RatVoice] No se pudieron preparar las voces: {e.Message}"); }
            });
        }

        public static void Say(Component rat, Kind kind, float volume = 1f)
        {
            if (rat == null || Application.isBatchMode) return;
            var mv = rat.GetComponent<NetworkPlayerMovement>();
            if (mv == null) return;
            ulong code = mv.LookCode.Value;
            if (code == 0) code = mv.NetworkObjectId * 2654435761UL + 1;
            else code = CodeOf(code, mv.Style);
            if (OwnScreams.TryPlay(mv, code, kind, volume)) { Said++; return; }   // 1.0: con tu propia voz, si la has grabado
            var hp = rat.GetComponent<NetworkHealth>();
            Vector3 at = hp != null ? (Vector3)hp.BodyCenter : rat.transform.position;
            Play(code, kind, at, volume);
        }

        /// <summary>Reproduce la voz de un aspecto en un punto del mundo.</summary>
        public static void Play(ulong lookCode, Kind kind, Vector3 worldPos, float volume = 1f)
        {
            if (Application.isBatchMode) return;
            float v = volume * Volume * PlayerPrefs.GetFloat("opt_master", 0.8f);
            if (v <= 0.001f) return;
            Prewarm(lookCode);   // 0.83: las demás voces de esta rata, ya en segundo plano
            int variant = Random.Range(0, Variants);
            var clip = Get(lookCode, kind, variant);
            var src = Source();

            // Izquierda/derecha según la pantalla; más flojo si no se ve.
            float pan = 0f, far = 1f;
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                pan = Mathf.Clamp((vp.x - 0.5f) * 1.4f, -0.85f, 0.85f);
                bool onScreen = vp.x > -0.05f && vp.x < 1.05f && vp.y > -0.05f && vp.y < 1.05f;
                far = onScreen ? 1f : 0.55f;
            }
            src.panStereo = pan;
            src.pitch = 1f + Random.Range(-0.025f, 0.025f);
            src.PlayOneShot(clip, v * far);
            Said++;
        }

        private static AudioSource Source()
        {
            sources.RemoveAll(s => s == null);
            if (sources.Count == 0)
            {
                var go = new GameObject("VocesDeRatas");
                Object.DontDestroyOnLoad(go);
                for (int i = 0; i < 8; i++)
                {
                    var s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.spatialBlend = 0f;
                    sources.Add(s);
                }
            }
            var src = sources[next % sources.Count];
            next++;
            return src;
        }

        /// <summary>Clip de una voz (lo genera la primera vez).</summary>
        public static AudioClip Get(ulong lookCode, Kind kind, int variant)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Voz: obtener sonido");   // 0.83: prueba de rendimiento
            var key = (lookCode, kind, variant);
            if (clips.TryGetValue(key, out var c) && c != null) return c;
            // 0.83: si ya está fabricada en segundo plano (Prewarm), solo hay que envolverla.
            if (!ready.TryRemove(key, out float[] data))
                data = Synth(ProfileOf(lookCode), kind, SeedOf(lookCode, kind, variant));
            c = AudioClip.Create($"voz_{lookCode:X}_{kind}_{variant}", data.Length, 1, Rate, false);
            c.SetData(data, 0);
            if (clips.Count > 900) clips.Clear();   // tope de memoria (40 ratas × 8 tipos × 4 variantes cabe de sobra)
            clips[key] = c;
            return c;
        }

        // ------------------------------------------------------------
        //  0.37 — LEER UN TEXTO (chat): la rata "pronuncia" lo que escribes
        // ------------------------------------------------------------
        /// <summary>
        ///  La rata dice <paramref name="text"/> en ratuno: cada VOCAL del texto
        ///  es una sílaba con esa vocal (a, e, i, o, u), la consonante de delante
        ///  pone el chasquido (p, t, k, b, d, g, c, q, r) o el soplido (s, z, f,
        ///  j, x, h, ch); m, n, l, y, v... entran suaves. Los espacios son pausas,
        ///  "?" sube el tono al final, "!" y las MAYÚSCULAS lo suben y lo hacen
        ///  más fuerte. "hola" suena a "jo-la" dicho por una rata.
        ///  <paramref name="rat"/> puede ser null (en la sala de espera): entonces
        ///  suena centrada con la voz de <paramref name="lookCode"/>.
        /// </summary>
        public static void SayText(Component rat, ulong lookCode, string text, float volume = 1f)
        {
            if (Application.isBatchMode || string.IsNullOrWhiteSpace(text)) return;
            float v = volume * Volume * PlayerPrefs.GetFloat("opt_master", 0.8f);
            if (v <= 0.001f) return;
            Vector3 at = Vector3.zero;
            bool positional = false;
            if (rat != null)
            {
                var mv = rat.GetComponent<NetworkPlayerMovement>();
                if (mv != null && mv.LookCode.Value != 0) lookCode = CodeOf(mv.LookCode.Value, mv.Style);
                var hp = rat.GetComponent<NetworkHealth>();
                at = hp != null ? (Vector3)hp.BodyCenter : rat.transform.position;
                positional = true;
            }
            if (lookCode == 0) lookCode = (ulong)text.GetHashCode() | 1UL;
            var p = ProfileOf(lookCode);
            var data = Render(p, TextSyllables(p, text), 0.012f, 1f, new System.Random(text.GetHashCode()));
            var clip = AudioClip.Create("voz_texto", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            var src = Source();
            float pan = 0f, far = 1f;
            var cam = Camera.main;
            if (positional && cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(at);
                pan = Mathf.Clamp((vp.x - 0.5f) * 1.4f, -0.85f, 0.85f);
                far = vp.x > -0.05f && vp.x < 1.05f && vp.y > -0.05f && vp.y < 1.05f ? 1f : 0.55f;
            }
            src.panStereo = pan;
            src.pitch = 1f;
            src.PlayOneShot(clip, v * far);
            Said++;
            Object.Destroy(clip, data.Length / (float)Rate + 1f);   // clip de un solo uso
        }

        // ------------------------------------------------------------
        //  0.97 — EL PRESENTADOR: el narrador de la partida habla en ratuno con
        //  voz de comentarista de lucha libre (grave, lento, saturado y con eco
        //  de estadio). Suena en el centro, por encima de todo.
        // ------------------------------------------------------------
        public static Profile AnnouncerProfile => new Profile
        {
            f0 = 112f, throat = 0.86f, rasp = 0.1f, vibDepth = 0.025f, vibRate = 5.5f,
            syllable = 0.105f, buzz = 0.85f, sub = 0.25f, drive = 0.35f,
        };

        /// <summary>Lo último que ha dicho el presentador (para las pruebas).</summary>
        public static string LastAnnounce { get; private set; }

        public static void Announce(string text, float volume = 1f)
        {
            LastAnnounce = text;
            if (Application.isBatchMode || string.IsNullOrWhiteSpace(text)) return;
            float v = volume * Volume * PlayerPrefs.GetFloat("opt_master", 0.8f);
            if (v <= 0.001f) return;
            var data = AnnouncerData(text);
            var clip = AudioClip.Create("presentador", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            var src = Source();
            src.panStereo = 0f;
            src.pitch = 1f;
            src.PlayOneShot(clip, Mathf.Min(1f, v * 1.2f));
            Said++;
            Object.Destroy(clip, data.Length / (float)Rate + 1f);
        }

        /// <summary>El sonido del presentador diciendo un texto (con el eco del estadio).</summary>
        public static float[] AnnouncerData(string text)
        {
            var p = AnnouncerProfile;
            var dry = Render(p, TextSyllables(p, text.ToUpperInvariant()), 0.02f, 1f, new System.Random(text.GetHashCode()));
            int d1 = (int)(Rate * 0.16f), d2 = (int)(Rate * 0.33f);
            var wet = new float[dry.Length + d2];
            for (int i = 0; i < wet.Length; i++)
            {
                float s = i < dry.Length ? dry[i] : 0f;
                if (i >= d1 && i - d1 < dry.Length) s += dry[i - d1] * 0.32f;
                if (i >= d2 && i - d2 < dry.Length) s += dry[i - d2] * 0.14f;
                wet[i] = Mathf.Clamp(s, -1f, 1f);
            }
            return wet;
        }

        /// <summary>Para las pruebas: el sonido de un texto dicho con la voz de <paramref name="lookCode"/>.</summary>
        public static float[] RenderText(ulong lookCode, string text) =>
            Render(ProfileOf(lookCode), TextSyllables(ProfileOf(lookCode), text), 0.012f, 1f, new System.Random(text.GetHashCode()));

        /// <summary>Sílabas de un texto (para <see cref="SayText"/> y las pruebas).</summary>
        public static int SyllablesOf(string text) => TextSyllables(ProfileOf(1), text).Count;

        private static List<Syl> TextSyllables(Profile p, string text)
        {
            var syl = new List<Syl>();
            if (text.Length > 140) text = text.Substring(0, 140);
            bool question = text.TrimEnd().EndsWith("?");
            bool shout = text.Contains("!");
            int letters = 0, upper = 0;
            foreach (char ch in text) if (char.IsLetter(ch)) { letters++; if (char.IsUpper(ch)) upper++; }
            bool caps = letters >= 3 && upper > letters * 0.6f;
            float baseP = (shout ? 1.12f : 1f) * (caps ? 1.12f : 1f);
            float gain = caps || shout ? 1f : 0.85f;

            float cons = 0f;           // consonante pendiente para la próxima vocal
            float s = p.syllable * 0.85f;
            int vowels = 0;
            foreach (char raw in text) if (VowelOf(raw) >= 0) vowels++;
            int idx = 0;
            for (int i = 0; i < text.Length && syl.Count < 28; i++)
            {
                char ch = char.ToLowerInvariant(text[i]);
                int v = VowelOf(ch);
                if (v >= 0)
                {
                    float t = vowels > 1 ? idx / (float)(vowels - 1) : 0f;
                    idx++;
                    // Entonación: baja poco a poco; en preguntas, sube al final.
                    float contour = question ? 0.95f + Mathf.Max(0f, t - 0.6f) * 1.1f : 1.1f - t * 0.22f;
                    // Diptongos ("ue", "ia"...): la vocal se desliza hacia la siguiente.
                    int next = i + 1 < text.Length ? VowelOf(char.ToLowerInvariant(text[i + 1])) : -1;
                    bool accent = "áéíóú".IndexOf(ch) >= 0;
                    float wob = 0.94f + (float)((ch * 7 + i * 13) % 11) / 100f;
                    syl.Add(new Syl
                    {
                        v0 = v, v1 = next >= 0 ? next : v,
                        len = s * (accent ? 1.4f : 1f) * (next >= 0 ? 1.3f : 1f),
                        p0 = contour * baseP * wob * (accent ? 1.12f : 1f), p1 = contour * baseP * wob * 0.97f,
                        gain = gain, cons = cons,
                    });
                    cons = 0f;
                    if (next >= 0) i++;   // el diptongo ya se ha comido la siguiente vocal
                    continue;
                }
                if (char.IsLetter(ch))
                {
                    cons = "ptkbdgcqr".IndexOf(ch) >= 0 ? 1f : "szfjxhç".IndexOf(ch) >= 0 ? 2f : Mathf.Max(cons, 0f);
                    continue;
                }
                // Espacio y signos: pausa tras la última sílaba
                if (syl.Count > 0)
                {
                    var last = syl[syl.Count - 1];
                    float add = ch == ' ' ? 0.05f : ".,;:!?…".IndexOf(ch) >= 0 ? 0.14f : 0f;
                    last.pause = Mathf.Max(last.pause, add);
                    syl[syl.Count - 1] = last;
                }
            }
            if (syl.Count == 0)   // "jajaja"-sin-vocales, "xd", emoticonos...: un gruñido corto
                syl.Add(new Syl { v0 = U, v1 = O, len = 0.12f, p0 = 1f, p1 = 0.9f, gain = 0.8f, cons = 1 });
            return syl;
        }

        /// <summary>a/e/i/o/u (con tildes y la y final) → índice de vocal; si no, -1.</summary>
        private static int VowelOf(char c)
        {
            switch (char.ToLowerInvariant(c))
            {
                case 'a': case 'á': case 'à': return A;
                case 'e': case 'é': case 'è': return E;
                case 'i': case 'í': case 'ï': return I;
                case 'o': case 'ó': case 'ò': return O;
                case 'u': case 'ú': case 'ü': return U;
                default: return -1;
            }
        }

        // ------------------------------------------------------------
        //  SÍNTESIS
        // ------------------------------------------------------------
        // Formantes (Hz) de cada vocal: F1, F2.
        private static readonly Vector2[] Vowels =
        {
            new Vector2(800f, 1200f),   // a
            new Vector2(500f, 1850f),   // e
            new Vector2(320f, 2300f),   // i
            new Vector2(520f, 900f),    // o
            new Vector2(330f, 780f),    // u
        };
        private const int A = 0, E = 1, I = 2, O = 3, U = 4;

        /// <summary>Una sílaba: vocal (o deslizamiento de una vocal a otra), tono de principio a fin, consonante delante.</summary>
        private struct Syl
        {
            public int v0, v1;
            public float len, p0, p1, gain, cons;   // cons: 0 = sin consonante, 1 = chasquido, 2 = "h" (aire)
            public float pause;                      // 0.37: silencio extra DESPUÉS (entre palabras)
        }

        private static float[] Synth(Profile p, Kind kind, System.Random rng)
        {
            float R() => (float)rng.NextDouble();
            var syl = new List<Syl>();
            float s = p.syllable;
            switch (kind)
            {
                case Kind.Talk:
                {
                    int n = 3 + rng.Next(5);
                    bool question = R() < 0.35f;
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / (float)Mathf.Max(1, n - 1);
                        float contour = question ? 0.95f + t * 0.35f : 1.12f - t * 0.25f;
                        float wob = 0.9f + R() * 0.25f;
                        syl.Add(new Syl { v0 = rng.Next(5), v1 = rng.Next(5), len = s * (0.8f + R() * 0.7f), p0 = contour * wob, p1 = contour * wob * (0.95f + R() * 0.1f), gain = 0.8f + R() * 0.2f, cons = R() < 0.8f ? 1 : 0 });
                    }
                    break;
                }
                case Kind.Ouch:
                    syl.Add(new Syl { v0 = A, v1 = I, len = 0.2f + R() * 0.08f, p0 = 1.55f, p1 = 1.15f, gain = 1f, cons = 0 });
                    break;
                case Kind.Hurt:
                    syl.Add(new Syl { v0 = A, v1 = A, len = 0.42f + R() * 0.15f, p0 = 1.4f, p1 = 0.9f, gain = 1f, cons = 2 });
                    syl.Add(new Syl { v0 = O, v1 = U, len = 0.12f, p0 = 0.9f, p1 = 0.7f, gain = 0.6f, cons = 0 });
                    break;
                case Kind.Laugh:
                {
                    int n = 4 + rng.Next(3);
                    for (int i = 0; i < n; i++)
                    {
                        float k = 1.35f - i * 0.07f;
                        syl.Add(new Syl { v0 = R() < 0.7f ? A : E, v1 = A, len = s * 0.9f, p0 = k, p1 = k * 0.95f, gain = 1f - i * 0.08f, cons = 2 });
                    }
                    break;
                }
                case Kind.Death:
                    syl.Add(new Syl { v0 = A, v1 = I, len = 0.7f + R() * 0.25f, p0 = 1.7f, p1 = 0.75f, gain = 1f, cons = 0 });
                    break;
                case Kind.Hup:
                    syl.Add(new Syl { v0 = U, v1 = U, len = 0.11f, p0 = 1.15f, p1 = 1.45f, gain = 0.9f, cons = 2 });
                    break;
                case Kind.Hey:
                    syl.Add(new Syl { v0 = E, v1 = E, len = 0.14f, p0 = 1.2f, p1 = 1.35f, gain = 0.9f, cons = 2 });
                    syl.Add(new Syl { v0 = O, v1 = O, len = 0.12f, p0 = 1.1f, p1 = 0.95f, gain = 0.7f, cons = 1 });
                    break;
                case Kind.Splash:
                    syl.Add(new Syl { v0 = A, v1 = A, len = 0.45f, p0 = 1.6f, p1 = 1.3f, gain = 1f, cons = 0 });
                    for (int i = 0; i < 4; i++)
                        syl.Add(new Syl { v0 = U, v1 = O, len = 0.06f, p0 = 0.8f + R() * 0.3f, p1 = 0.7f, gain = 0.45f, cons = 1 });
                    break;
                case Kind.Gasp:
                    syl.Add(new Syl { v0 = I, v1 = I, len = 0.16f + R() * 0.06f, p0 = 1.35f, p1 = 1.95f + R() * 0.3f, gain = 0.9f, cons = 2 });
                    if (R() < 0.5f) syl.Add(new Syl { v0 = U, v1 = O, len = 0.13f, p0 = 1.3f, p1 = 1.05f, gain = 0.6f, cons = 0 });
                    break;
                case Kind.Panic:
                {
                    int n = 5 + rng.Next(4);   // un grito que tiembla
                    for (int i = 0; i < n; i++)
                        syl.Add(new Syl { v0 = A, v1 = R() < 0.5f ? A : I, len = 0.085f, p0 = 1.7f + (i % 2) * 0.22f + R() * 0.1f, p1 = 1.85f - (i % 2) * 0.2f, gain = 1f, cons = i == 0 ? 2 : 0 });
                    break;
                }
                case Kind.Gulp:
                    syl.Add(new Syl { v0 = U, v1 = U, len = 0.07f, p0 = 0.95f, p1 = 0.55f, gain = 1f, cons = 1, pause = 0.05f });
                    syl.Add(new Syl { v0 = O, v1 = U, len = 0.05f, p0 = 0.6f, p1 = 1.05f, gain = 0.5f, cons = 0 });
                    break;
            }

            // Duración total (+ pequeños silencios entre sílabas de la charla).
            float gap = kind == Kind.Talk ? 0.025f : kind == Kind.Laugh ? 0.03f : 0.008f;
            return Render(p, syl, gap, kind == Kind.Death ? 3f : 1f, rng);
        }

        /// <summary>Convierte sílabas en sonido (fuente → formantes), normalizado.</summary>
        private static float[] Render(Profile p, List<Syl> syl, float gap, float vibMul, System.Random rng)
        {
            float total = 0.02f;
            foreach (var sy in syl) total += sy.len + gap + sy.pause;
            var buf = new float[Mathf.CeilToInt(total * Rate)];

            float phase = 0f, vibPh = (float)rng.NextDouble() * 6.28f;
            // Estado de los dos resonadores (formantes) — continuo entre sílabas.
            float y1a = 0, y2a = 0, y1b = 0, y2b = 0, y1c = 0, y2c = 0, subPh = 0f, ch1 = 0.3f, ch2 = 0.7f, prevN = 0f;
            int pos = (int)(0.01f * Rate);
            uint noise = (uint)rng.Next() | 1u;
            float Noise() { noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5; return (noise / (float)uint.MaxValue) * 2f - 1f; }

            foreach (var sy in syl)
            {
                int n = Mathf.Max(1, (int)(sy.len * Rate));
                int consN = sy.cons > 0 ? (int)((sy.cons == 2 ? 0.035f : 0.018f) * Rate) : 0;
                for (int i = 0; i < n && pos < buf.Length; i++, pos++)
                {
                    float t = i / (float)n;
                    // Envolvente: ataque rápido, caída suave.
                    float env = Mathf.Min(1f, t * 14f) * Mathf.Min(1f, (1f - t) * 5f) * sy.gain;
                    // Tono con entonación + vibrato (más vibrato en los gritos largos).
                    float vib = 1f + p.vibDepth * vibMul * Mathf.Sin(vibPh);
                    vibPh += 6.2832f * p.vibRate / Rate;
                    float contour = Mathf.Lerp(Mathf.Lerp(sy.p0, sy.p1, t), 1f, p.monotone);
                    // 0.40: borracha → el tono se tambalea despacio
                    float wob = p.wobble > 0f ? 1f + p.wobble * Mathf.Sin(pos * 6.2832f * 1.3f / Rate) * Mathf.Sin(pos * 6.2832f * 0.37f / Rate) : 1f;
                    float f = p.f0 * contour * vib * wob;
                    // 1.0: el cuerpo
                    float sec = pos / (float)Rate;
                    if (p.spring > 0f) f *= 1f + p.spring * Mathf.Exp(-t * 2f) * Mathf.Sin(sec * 75f);
                    if (p.meow > 0f) f *= 1f + p.meow * Mathf.Sin(t * Mathf.PI);
                    if (p.bubble > 0f) f *= 1f + 0.16f * p.bubble * Mathf.Sin(sec * 107f + 2.5f * Mathf.Sin(sec * 31f));
                    if (p.cluck > 0f) { f *= t > 0.62f ? 1.45f : 1f; env *= t > 0.5f && t < 0.62f ? 0.12f : 1f; }
                    phase += f / Rate; if (phase >= 1f) phase -= 1f;
                    subPh += f * 0.5f / Rate; if (subPh >= 1f) subPh -= 1f;
                    // Fuente: mezcla de diente de sierra y pulso estrecho, más aire.
                    float saw = 2f * phase - 1f;
                    float pulse = phase < 0.18f ? 1f : -0.22f;
                    float src = p.whisper ? Noise() * 0.9f : Mathf.Lerp(pulse, saw, p.buzz) + Noise() * p.rasp;
                    if (p.chorus > 0f)
                    {
                        ch1 += f * 1.06f / Rate; if (ch1 >= 1f) ch1 -= 1f;
                        ch2 += f * 0.79f / Rate; if (ch2 >= 1f) ch2 -= 1f;
                        src = src * 0.7f + ((ch1 < 0.2f ? 1f : -0.25f) * 0.6f + (2f * ch2 - 1f) * 0.45f) * p.chorus;
                    }
                    if (p.sub > 0f && !p.whisper) src += (subPh < 0.5f ? 1f : -1f) * p.sub * 0.6f;   // demonio: octava grave
                    // Consonante: ráfaga de ruido al principio de la sílaba.
                    if (i < consN)
                    {
                        float ck = 1f - i / (float)consN;
                        src = Mathf.Lerp(src, Noise() * (sy.cons == 2 ? 0.7f : 1.2f), ck);
                    }
                    // Formantes de la vocal (desliza de v0 a v1).
                    Vector2 fm = Vector2.Lerp(Vowels[sy.v0], Vowels[sy.v1], t) * p.throat;
                    float a = Resonate(src, fm.x, p.whisper ? 160f : 90f, ref y1a, ref y2a);
                    float b = Resonate(src, fm.y, p.whisper ? 220f : 140f, ref y1b, ref y2b);
                    float o = a * 1.0f + b * 0.55f + src * 0.04f;
                    if (p.nasal > 0f) o += Resonate(src, 2900f * p.throat, 120f, ref y1c, ref y2c) * p.nasal;   // pito: nasal
                    if (p.drive > 0f) o = (float)System.Math.Tanh(o * p.drive) / Mathf.Min(1f, p.drive * 0.5f);
                    if (p.ring > 0f) o *= 0.35f + 0.65f * Mathf.Sin(pos * 6.2832f * p.ring / Rate);   // robot: anillo
                    if (p.crush > 0) o = Mathf.Round(o * p.crush) / p.crush;                          // y "bits" gordos
                    if (p.bleat > 0f) o *= 1f - p.bleat * (0.5f + 0.5f * Mathf.Sin(sec * 6.2832f * p.bleatRate));
                    if (p.bubble > 0f) o *= 1f - 0.6f * p.bubble * Mathf.Max(0f, Mathf.Sin(sec * 98f));
                    if (p.hiss > 0f) { float nz = Noise(); o += (nz - prevN) * p.hiss * 0.5f * (0.35f + Mathf.Abs(o)); prevN = nz; }
                    buf[pos] = o * env;
                }
                pos += (int)((gap + sy.pause) * Rate);
            }

            // Normaliza a un pico de ~0.55 (todas las voces igual de fuertes).
            float peak = 0.0001f;
            for (int i = 0; i < buf.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
            float g = 0.55f / peak;
            for (int i = 0; i < buf.Length; i++) buf[i] *= g;
            return buf;
        }

        /// <summary>Resonador de 2 polos (un formante) en <paramref name="freq"/> Hz con ancho <paramref name="bw"/>.</summary>
        private static float Resonate(float x, float freq, float bw, ref float y1, ref float y2)
        {
            freq = Mathf.Min(freq, Rate * 0.45f);
            float r = Mathf.Exp(-Mathf.PI * bw / Rate);
            float b1 = 2f * r * Mathf.Cos(2f * Mathf.PI * freq / Rate);
            float b2 = r * r;
            float y = (1f - r) * x + b1 * y1 - b2 * y2;
            y2 = y1; y1 = y;
            return y;
        }
    }
}
