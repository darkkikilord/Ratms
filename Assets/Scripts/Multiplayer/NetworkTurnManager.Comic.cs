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
        private static readonly List<byte> comicBag = new();   // sigue de una partida a otra
        private static int seenMask = -1;
        private static int comicsSeen { get { if (seenMask < 0) seenMask = Career.TestMode ? 0 : PlayerPrefs.GetInt("comics_seen", 0); return seenMask; } set => seenMask = value; }
        /// <summary>La MOAB ya tiene su propio espectáculo: sin cómic encima del hongo.</summary>
        private bool noComic;
        /// <summary>SOLO PRUEBAS: el próximo cómic (None = al azar).</summary>
        public static byte TestForceComic = ComicHit.None;

        /// <summary>(Servidor) Acaba de morir una rata: ¿qué cómic toca? (None = ninguno)</summary>
        public byte NextComicServer(NetworkHealth who, DamageType type)
        {
            if (!IsServer || !SlowMotion.Enabled) return ComicHit.None;
            if (DecidesServer(who)) return ComicHit.Final;
            if (noComic || (comicAt >= 0f && TestForceComic == ComicHit.None)) return ComicHit.None;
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
            // 0.99.20: los que ya han salido alguna vez, en versión corta
            bool again = (comicsSeen & 1 << k) != 0; comicsSeen |= 1 << k; if (!Career.TestMode) PlayerPrefs.SetInt("comics_seen", comicsSeen);
            if (again) k |= ComicHit.Again;
            comicSeconds = DeathReplay.Length(k) + 0.1f;
            if (InTransition.Value) transitionTimer = Mathf.Max(transitionTimer, comicSeconds + DeathReplay.Aftermath);
            return k;
        }

        /// <summary>(Servidor) ¿Con esta muerte se queda un solo equipo en pie (o ninguno)?</summary>
        private bool DecidesServer(NetworkHealth who)
        {
            if (!gameStarted || GameEnded.Value || teams.Count < 2) return false;
            int alive = 0;
            foreach (var t in teams)
                if (!t.eliminated && t.rats.Exists(r => IsAlive(r) && r.gameObject != who.gameObject)) alive++;
            return alive < 2 && !who.GetComponent<NetworkPlayerMovement>().IsTestDummy;
        }

        /// <summary>(Servidor) Mecha del TNT de quien muere ahora: si hay cómic en marcha, revienta al acabar.</summary>
        public float DeathFuseServer(byte comic)
        {
            if (comic == ComicHit.Final || comicAt < 0f) return DeathBomb.Fuse;
            float left = comicAt + comicSeconds - Time.time;
            return DeathReplay.FuseFor(left);
        }

        /// <summary>(Servidor) Lo que falta de cómic al acabar el turno. Si la muerte fue hace rato, su dueño lo ve entero ahora.</summary>
        private float ComicLeftServer()
        {
            if (comicAt < 0f) return 0f;
            float gone = Time.time - comicAt;
            return (gone < 2.6f ? comicSeconds - gone : comicSeconds) + DeathReplay.Aftermath;
        }
    }
}
