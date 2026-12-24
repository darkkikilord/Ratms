using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — GOLPE DE CÓMIC, la parte del servidor: elige cuál sale (para que todos vean el mismo),
    ///  uno por turno, y alarga la transición lo que dura. Lo demás es local (<see cref="DeathReplay"/>).
    /// </summary>
    public partial class NetworkTurnManager
    {
        private float comicAt = -1f;      // cuándo murió la rata del cómic de este turno (-1 = aún no hay)
        private float comicSeconds;
        private readonly List<byte> comicBag = new();
        /// <summary>La MOAB ya tiene su propio espectáculo: sin cómic encima del hongo.</summary>
        private bool noComic;
        /// <summary>SOLO PRUEBAS: el próximo cómic (None = al azar).</summary>
        public static byte TestForceComic = ComicHit.None;

        /// <summary>(Servidor) Acaba de morir una rata: ¿qué cómic toca? (None = ninguno)</summary>
        public byte NextComicServer(DamageType type, bool bomb)
        {
            if (!IsServer || noComic || !SlowMotion.Enabled || (comicAt >= 0f && TestForceComic == ComicHit.None)) return ComicHit.None;
            byte k;
            if (TestForceComic != ComicHit.None) return TestForceComic;
            else if (type == DamageType.Water || type == DamageType.Drown) k = ComicHit.Bloodless[Random.Range(0, ComicHit.Bloodless.Length)];
            else
            {
                // Al azar pero sin repetir hasta que hayan salido todos
                if (comicBag.Count == 0) for (byte i = 0; i < ComicHit.Count; i++) comicBag.Insert(Random.Range(0, comicBag.Count + 1), i);
                k = comicBag[^1];
                comicBag.RemoveAt(comicBag.Count - 1);
            }
            comicAt = Time.time;
            comicSeconds = DeathReplay.Length(k, bomb) + 0.4f;
            if (InTransition.Value) transitionTimer = Mathf.Max(transitionTimer, comicSeconds);
            return k;
        }

        /// <summary>(Servidor) Lo que falta de cómic al acabar el turno. Si la muerte fue hace rato, su dueño lo ve entero ahora.</summary>
        private float ComicLeftServer()
        {
            if (comicAt < 0f) return 0f;
            float gone = Time.time - comicAt;
            return gone < 2.6f ? comicSeconds - gone : comicSeconds;
        }
    }
}
