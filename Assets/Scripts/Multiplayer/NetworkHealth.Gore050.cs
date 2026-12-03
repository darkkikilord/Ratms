using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — MUERTES ESPECIALES. El SERVIDOR decide cómo muere la rata en el
    ///  golpe que la mata (<see cref="DecideDeathStyle"/>) y lo avisa a todos
    ///  con una RPC justo antes de marcarla muerta:
    ///   · DECAPITADA: solo si el golpe que la MATA viene a la cabeza (bala,
    ///     golpe o explosión por arriba). La cabeza sale volando y el cuerpo da
    ///     unos pasos echando sangre a chorro antes de caer.
    ///   · PARTIDA POR LA MITAD: solo si un golpe fuerte de lado la MATA. La
    ///     mitad de arriba se arrastra con los brazos un momento.
    ///   · QUEMADA: queda un cuerpo carbonizado que humea un buen rato.
    ///   · AHOGADA: en el mar flota hinchada boca arriba; en tierra (agua de
    ///     las armas) se queda patas arriba.
    ///   · ELECTROCUTADA (rayo): se le ve el esqueleto en rayos X y queda frita.
    ///  Estas muertes no sacan el TNT (ya son bastante espectáculo). Todas dejan
    ///  lápida con un EPITAFIO según cómo murió.
    /// </summary>
    public partial class NetworkHealth
    {
        public const byte DeathNormal = 0, DeathDecap = 1, DeathSplit = 2, DeathBurned = 3, DeathDrowned = 4, DeathFried = 5;
        private byte pendingDeathStyle;

        /// <summary>Cómo murió (lo sabe cada PC).</summary>
        public byte DeathStyle => pendingDeathStyle;

        /// <summary>(Servidor) Decide la muerte según el golpe que la mata.</summary>
        /// <summary>SOLO PRUEBAS: fuerza la próxima muerte (255 = sin forzar).</summary>
        public static byte TestForceDeathStyle = 255;

        private byte DecideDeathStyle(DamageType type, int amount, Vector3 hitPoint, Vector2? source)
        {
            if (TestForceDeathStyle != 255) return TestForceDeathStyle;
            switch (type)
            {
                case DamageType.Fire: return DeathBurned;
                case DamageType.Electric: return DeathFried;
                case DamageType.Water:
                case DamageType.Drown: return DeathDrowned;
            }
            Vector2 b = BodyCenter;
            Vector2 src = source ?? (Vector2)hitPoint;
            float dy = src.y - b.y;
            bool hard = type == DamageType.Bullet || type == DamageType.Melee || type == DamageType.Explosion;
            if (hard && dy > 0.22f && Random.value < 0.6f) return DeathDecap;                                  // a la cabeza
            if ((type == DamageType.Melee || type == DamageType.Explosion) && amount >= 30 && Mathf.Abs(dy) < 0.35f && Random.value < 0.45f)
                return DeathSplit;                                                                                  // de lado y fuerte
            return DeathNormal;
        }

        [ClientRpc]
        private void DeathStyleClientRpc(byte style) => pendingDeathStyle = style;

        /// <summary>(Todos) Dibuja la muerte especial. false = que haga la de siempre.</summary>
        private bool GoreDeath050(Vector2 b)
        {
            var look = GetComponent<RatAppearance>();
            if (look == null) return false;
            if (look.Look.art != 0) return false;   // las dibujadas a mano revientan en trozos de su dibujo
            byte st = pendingDeathStyle;
            if (!Fx.GoreOn && (st == DeathDecap || st == DeathSplit)) return false;   // sin gore: pelusa, como siempre
            bool sea = lastDamageType == DamageType.Water;
            switch (st)
            {
                case DeathDecap: look.GoreDecap(b); Sfx.GoreDeath(); break;
                case DeathSplit: look.GoreSplit(b); Sfx.GoreDeath(); break;
                case DeathBurned: look.GoreCharred(b, xray: false); Sfx.Play(Sfx.Id.Burn, 1f); break;
                case DeathFried: look.GoreCharred(b, xray: true); Sfx.Play(Sfx.Id.Thunder, 0.6f, 0.2f); break;
                case DeathDrowned: look.GoreDrowned(b, sea); break;
                default: return false;
            }
            DeathExtras050(b, st, sea);
            return true;
        }

        /// <summary>Lápida con epitafio, rótulo de la repetición, cámara lenta y frase.</summary>
        private void DeathExtras050(Vector2 b, byte st, bool sea)
        {
            var mv = GetComponent<NetworkPlayerMovement>();
            string victim = mv != null ? mv.RatName.Value.ToString() : "";
            if (!sea) Fx.Gravestone(b, victim, (int)(NetworkObjectId % 3), Epitaph());
            var killer = CurrentTurnRat();
            bool other = killer != null && killer.gameObject != gameObject;
            string k = other ? killer.RatName.Value.ToString() : null;
            string cap = st switch
            {
                DeathDecap => other ? Ratms.UI.Loc.F("¡{0} decapita a {1}!", k, victim) : Ratms.UI.Loc.F("¡{0} pierde la cabeza!", victim),
                DeathSplit => other ? Ratms.UI.Loc.F("¡{0} parte en dos a {1}!", k, victim) : Ratms.UI.Loc.F("¡{0}, partida en dos!", victim),
                DeathBurned => other ? Ratms.UI.Loc.F("¡{0} achicharra a {1}!", k, victim) : Ratms.UI.Loc.F("¡{0}, a la parrilla!", victim),
                DeathFried => Ratms.UI.Loc.F("¡{0}, frita por un rayo!", victim),
                _ => other ? Ratms.UI.Loc.F("¡{0} ahoga a {1}!", k, victim) : Ratms.UI.Loc.F("¡{0} se ahoga!", victim),
            };
            DeathReplay.SetNextCaption(cap);
            if (st == DeathDecap || st == DeathSplit || st == DeathFried) SlowMotion.Trigger(b);
            if (PlayerPrefs.GetInt("opt_laughs", 1) == 1 && st != DeathDrowned)
                WorldDamagePopup.SpawnImpact(b + Vector2.up * 1.3f, RatLines.Mix(DeathQuips, RatLines.MemeDeath), new Color(0.95f, 0.25f, 0.2f));
            if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.25f, 0.35f);
        }

        /// <summary>Epitafio de la lápida según cómo murió (español; se traduce al mostrarlo).</summary>
        public string Epitaph()
        {
            string[] list = pendingDeathStyle switch
            {
                DeathDecap => new[] { "Perdió la cabeza por esta guerra", "Siempre tuvo la cabeza en otra parte", "Aquí yace casi entera" },
                DeathSplit => new[] { "Siempre fue de dos opiniones", "La mitad de lo que era", "Murió a medias, como todo lo que hacía" },
                DeathBurned => new[] { "Muy hecha, como le gustaba", "Ahora huele a barbacoa", "Le gustaba jugar con fuego" },
                DeathFried => new[] { "Tenía una chispa especial", "Le cayó un rayo... de esperanza", "Murió electrizante" },
                DeathDrowned => new[] { "Nunca aprendió a nadar", "Se la llevó la corriente", "Bebió más de la cuenta" },
                _ => lastDamageType switch
                {
                    DamageType.Fall => new[] { "Pensaba que volaba", "Se tiró a la piscina... sin agua" },
                    DamageType.Bullet => new[] { "Le dieron donde más duele", "Paró las balas con la cara" },
                    DamageType.Melee => new[] { "Murió a palos, como en las bodas", "Recibió más que una piñata" },
                    DamageType.Poison or DamageType.Acid => new[] { "Algo le sentó mal", "Ni el ibuprofeno la salvó" },
                    _ => new[] { "Esparcida en cómodos trocitos", "Murió como vivió: haciendo el idiota", "Ahora es decoración" },
                },
            };
            return list[(int)(NetworkObjectId % (ulong)list.Length)];
        }
    }
}
