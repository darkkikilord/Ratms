using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — LA RATA SE VA LLENANDO DE COSAS (ideas votadas por Lucy):
    ///   · «Cóseme el brazo de otra»: al pisar una parte suelta (de quien sea)
    ///     que le falte, se la cose sola. No gasta turno. Conserva el color de
    ///     su dueña (<see cref="SewnNet"/>).
    ///   · «Lo que te dan, se te queda»: flechas, navajas, metralla... se quedan
    ///     clavadas toda la partida (<see cref="StuckNet"/>).
    ///   · «Cada arma mata a su manera»: aquí se decide cómo
    ///     (<see cref="StyleOf"/>); el dibujo está en RatAppearance.Deaths100.cs.
    /// </summary>
    public partial class NetworkHealth
    {
        /// <summary>Partes cosidas: 8 bits por hueco (ver <see cref="RatMarks"/>), 0 = la suya.</summary>
        public readonly NetworkVariable<ulong> SewnNet = new(0);
        /// <summary>Ocho cosas clavadas de 8 bits: qué (4) y dónde (4). La más nueva, en los bits bajos.</summary>
        public readonly NetworkVariable<ulong> StuckNet = new(0);

        /// <summary>Los 16 bits de arriba de lo cosido son sus cicatrices y medallas (<see cref="Veterans"/>): se pueden esconder.</summary>
        public RatMarks Marks => new(Injuries.Value, Veterans.Show ? SewnNet.Value : SewnNet.Value & 0xFFFFFFFFFFFFUL, StuckNet.Value, (byte)(Wraps.Value ? 4 : 0));
        /// <summary>0.99.25: la han curado y lleva las vendas puestas (hasta el final).</summary>
        public readonly NetworkVariable<bool> Wraps = new(false);
        public bool TailLost => (Injuries.Value & 128) != 0;

        private RatAppearance lookRef;
        private RatAppearance LookRef => lookRef != null ? lookRef : lookRef = GetComponent<RatAppearance>();
        private RatLook MyLook => LookRef != null ? LookRef.Look : default;
        private bool HasOwnTail => LookRef != null && MyLook.art == 0 && MyLook.tail != RatLook.TailType.SinCola && LookRef.Style.build.tails >= 0;

        // ==============================================================
        //  PERDER Y COSER PARTES
        // ==============================================================
        /// <summary>Hueco del dibujo que se queda vacío al perder la <paramref name="n"/>-ésima pata o brazo.</summary>
        private int SlotOf(int zone, int n) => zone switch
        {
            ZoneLegs => n >= 2 || MyLook.pegLeg ? RatMarks.BackLeg : RatMarks.FrontLeg,
            ZoneArms => n >= 2 || MyLook.oneArm ? RatMarks.BackArm : RatMarks.FrontArm,
            ZoneTail => RatMarks.TailSlot,
            _ => RatMarks.EyeSlot,
        };

        private static byte KindOf(int zone) => (byte)(zone == ZoneLegs ? 0 : zone == ZoneArms ? 1 : zone == ZoneTail ? 3 : 2);
        private static int ZoneOf(int kind) => kind == 0 ? ZoneLegs : kind == 1 ? ZoneArms : kind == 3 ? ZoneTail : ZoneHead;

        private byte ColorIn(int slot) { byte c = Marks.Sewn(slot); return c != 0 ? c : RatAppearance.DonorCode(MyLook); }
        private void SetSewn(int slot, byte code) => SewnNet.Value = SewnNet.Value & ~(255UL << slot * 8) | (ulong)code << slot * 8;

        /// <summary>(Servidor) Justo antes de apuntar la mutilación: la parte sale volando y se queda en el mapa.</summary>
        private void LoseLimbServer(int zone)
        {
            int slot = SlotOf(zone, zone == ZoneLegs ? LegsLost + 1 : zone == ZoneArms ? ArmsLost + 1 : 1);
            byte color = ColorIn(slot);
            SetSewn(slot, 0);
            NetworkTurnManager.StoryLimb(this, KindOf(zone), LegsLost);   // 1.0: el mote
            NetworkTurnManager.Instance?.DropLimbsServer(this, new[] { KindOf(zone) }, new[] { color }, BodyCenter, 0f);
        }

        /// <summary>¿Le falta eso? (0 pata, 1 brazo, 2 ojo, 3 cola)</summary>
        public bool Misses(int kind) => kind == 0 ? LegsLost > 0 : kind == 1 ? ArmsLost > 0 : kind == 2 ? HeadHurt : TailLost;

        /// <summary>(Servidor) Se cose una parte. Quita la pata de palo o el garfio si ya no hacen falta.</summary>
        public bool SewServer(int kind, byte color)
        {
            if (!IsServer || IsDead.Value || !Misses(kind)) return false;
            int zone = ZoneOf(kind), v = Injuries.Value;
            int slot = SlotOf(zone, zone == ZoneLegs ? LegsLost : zone == ZoneArms ? ArmsLost : 1);
            switch (zone)
            {
                case ZoneLegs: v = v & ~3 | LegsLost - 1; if ((v & 3) == 0) v &= ~32; break;
                case ZoneArms: v = v & ~12 | (ArmsLost - 1) << 2; if ((v & 12) == 0) v &= ~64; break;
                case ZoneTail: v &= ~128; break;
                default: v &= ~16; break;
            }
            SetSewn(slot, color);
            Injuries.Value = (byte)v;
            return true;
        }

        /// <summary>(Servidor) La que ha reventado deja sueltas las partes que aún tenía. <paramref name="delay"/> &lt; 0 = no deja nada.</summary>
        private void DropCorpseLimbs(Vector2 at, float delay)
        {
            if (!IsServer || delay < 0f || MyLook.art != 0) return;
            var kinds = new List<byte>(); var colors = new List<byte>();
            void Add(int zone, int n) { kinds.Add(KindOf(zone)); colors.Add(ColorIn(SlotOf(zone, n))); }
            for (int n = LegsLost + 1; n <= 2; n++) if (n == 2 || !MyLook.pegLeg) Add(ZoneLegs, n);
            if (ArmsLost < 2) Add(ZoneArms, ArmsLost + 1);
            if (!HeadHurt) Add(ZoneHead, 1);
            if (!TailLost && HasOwnTail) Add(ZoneTail, 1);
            if (kinds.Count > 0) NetworkTurnManager.Instance?.DropLimbsServer(this, kinds.ToArray(), colors.ToArray(), at, delay);
        }

        // ==============================================================
        //  LO QUE SE QUEDA CLAVADO
        // ==============================================================
        public int StuckCount { get { int n = 0; for (int i = 0; i < 8; i++) if ((StuckNet.Value >> i * 8 & 255) >= 16) n++; return n; } }
        private int CountStuck(StuckKind k) { int n = 0; for (int i = 0; i < 8; i++) if ((StuckNet.Value >> i * 8 + 4 & 15) == (ulong)k) n++; return n; }

        private void StickServer(DamageCause cause, DamageType type, int amount, Vector2? source)
        {
            switch (cause)
            {
                case DamageCause.Flecha: StickServer(StuckKind.Flecha, source); break;
                case DamageCause.Bayoneta: StickServer(StuckKind.Navaja, source); break;
                case DamageCause.Mordisco: StickServer(StuckKind.Dentadura, source); break;
                case DamageCause.Bate: if (Random.value < 0.6f) StickServer(StuckKind.Astilla, source, 3); break;
                case DamageCause.Carro: StickServer(StuckKind.Astilla, source, 3); break;
                case DamageCause.Aplastada: StickServer(StuckKind.Tirita, source, 2); break;
                case DamageCause.Avispas: if (Random.value < 0.35f) StickServer(StuckKind.Aguijon, null, 3); break;
                case DamageCause.Fuegos: StickServer(StuckKind.Varilla, source, 2); break;
                case DamageCause.Cristal: StickServer(StuckKind.Cristal, source, 2); break;
                case DamageCause.Queso: case DamageCause.QuesoSanto: StickServer(StuckKind.Queso, source, 1); break;
                case DamageCause.Platano: StickServer(StuckKind.Platano, source, 1); break;
                case DamageCause.Huesos: StickServer(StuckKind.Hueso, source, 2); break;
                case DamageCause.Ninguna: if (type == DamageType.Explosion && amount >= 18) StickServer(StuckKind.Metralla, source, 3); break;
            }
        }

        /// <summary>
        ///  (Servidor) Le clava algo por el lado del que viene. Si ya lleva ocho
        ///  cosas se cae la más vieja; <paramref name="max"/> &gt; 0 = de las
        ///  menudas: no pasa de esas y nunca echa a las demás.
        /// </summary>
        public void StickServer(StuckKind kind, Vector2? source, int max = 0)
        {
            if (!IsServer || IsDead.Value || max > 0 && (CountStuck(kind) >= max || StuckCount >= 8)) return;
            var mv = GetComponent<NetworkPlayerMovement>();
            float side = source.HasValue ? source.Value.x - BodyCenter.x : 0f;
            bool ahead = Mathf.Abs(side) < 0.03f ? Random.value < 0.5f : side > 0f == (mv == null || mv.FacingRight);
            bool head = kind == StuckKind.Tirita || kind == StuckKind.Platano || kind == StuckKind.Queso || kind == StuckKind.Desatascador;
            int used = 0;
            for (int i = 0; i < 8; i++) { int v = (int)(StuckNet.Value >> i * 8) & 255; if (v >= 16) used |= 1 << (v & 15); }
            int best = 0; float top = -1f;
            for (int p = 0; p < 16; p++)
            {
                float score = Random.value + (RatAppearance.SpotAhead(p) == ahead ? 1.2f : 0f) + ((used >> p & 1) == 0 ? 3f : 0f) + (head && RatAppearance.SpotOnHead(p) ? 6f : 0f);
                if (score > top) { top = score; best = p; }
            }
            StuckNet.Value = StuckNet.Value << 8 | (uint)((int)kind << 4 | best);
        }

        // ==============================================================
        //  CADA ARMA MATA A SU MANERA
        // ==============================================================
        private float killedFrom;   // de qué lado vino el golpe que la mató (-1 izquierda, +1 derecha)

        /// <summary>La muerte que le toca a esa arma (DeathNormal = la de siempre, con su TNT).</summary>
        private static byte StyleOf(DamageCause cause, DamageType type)
        {
            switch (cause)
            {
                case DamageCause.Flecha: return DeathSkewer;
                case DamageCause.Bayoneta: return Random.value < 0.5f ? DeathSkewer : DeathNormal;
                case DamageCause.Bate: case DamageCause.Puno: return DeathHomeRun;
                case DamageCause.Aplastada: case DamageCause.Gusano: case DamageCause.Carro: return DeathFlat;
                case DamageCause.Bala: case DamageCause.Escopeta: return DeathHoles;
                case DamageCause.Franco: return Random.value < 0.5f ? DeathHoles : DeathNormal;
                case DamageCause.Avispas: return DeathBalloon;
                case DamageCause.Bumeran: case DamageCause.Soplete: return DeathSlices;
                case DamageCause.Queso: case DamageCause.QuesoSanto: return DeathCheese;
                case DamageCause.Fuegos: return DeathRocket;
                case DamageCause.Napalm: case DamageCause.Meteoro: case DamageCause.Moab: case DamageCause.Cristal: return DeathAsh;
                case DamageCause.Radiacion: return DeathMelt;
                case DamageCause.Picana: return DeathFried;
                case DamageCause.Granizo: return DeathIce;
            }
            return type switch
            {
                DamageType.Acid => DeathMelt,
                DamageType.Poison => DeathBalloon,
                DamageType.Fire => Random.value < 0.6f ? DeathAsh : DeathBurned,
                DamageType.Fall => Random.value < 0.6f ? DeathFlat : DeathNormal,
                _ => DeathNormal,
            };
        }

        /// <summary>Con la HELADA, lo que la mate la rompe en pedazos (casi siempre).</summary>
        private static bool Frosty(DamageType type) => WeatherFx.Current == Weather.Helada && type != DamageType.Water && type != DamageType.Drown && Random.value < 0.7f;
    }
}
