using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.84 — MODIFICADORES DEL MODO CAOS. El número es el BIT que ocupan en
    ///  <c>NetworkTurnManager.ChaosMask</c> (viaja por red): no reordenar.
    /// </summary>
    public enum ChaosMod : byte
    {
        RubberNades, BigBang, TripleShot, DrunkAim, Recoil, ClusterAll,
        Moon, RubberRats, Caffeine, Reversed, Shove, RandomSizes, Vampires, Glass, Karma, HotPotato,
        CrateRain, Hurricane, Bombing, CrazyTide, ShortTurns, MusicalChairs,
    }

    /// <summary>
    ///  0.84 — CATÁLOGO del modo Caos y preguntas rápidas para el resto del juego.
    ///  Cualquier arma, rata o turno solo tiene que preguntar
    ///  <c>Chaos.On(ChaosMod.X)</c>: fuera del modo Caos siempre es false, así que
    ///  las partidas normales no cambian nada.
    /// </summary>
    public static class Chaos
    {
        public const int Count = 22;
        /// <summary>Cuántos hay activos a la vez.</summary>
        public const int ActiveAtOnce = 2;
        public const uint AllMask = (1u << Count) - 1u;

        /// <summary>¿Está activo AHORA este modificador? (igual en todos los PCs)</summary>
        public static bool On(ChaosMod m)
        {
            var tm = NetworkTurnManager.Instance;
            return tm != null && (tm.ChaosMask.Value & (1u << (int)m)) != 0;
        }

        // ------------------------------------------------------------
        //  Reglas del host: cuáles pueden salir
        // ------------------------------------------------------------
        /// <summary>Modificadores que pueden tocar (bits; se recuerda en "rule_chaos").</summary>
        public static uint EnabledMask
        {
            get => (uint)PlayerPrefs.GetInt("rule_chaos", (int)AllMask) & AllMask;
            set => PlayerPrefs.SetInt("rule_chaos", (int)(value & AllMask));
        }
        /// <summary>(Pruebas) baraja fija sin tocar las preferencias del jugador.</summary>
        public static uint? OverrideEnabled;
        public static uint EffectiveEnabled => OverrideEnabled ?? EnabledMask;

        public static int EnabledCount
        {
            get { int n = 0; for (uint m = EnabledMask; m != 0; m &= m - 1) n++; return n; }
        }

        // ------------------------------------------------------------
        //  Textos (en español: se traducen al pintarlos)
        // ------------------------------------------------------------
        public static string NameEs(ChaosMod m) => m switch
        {
            ChaosMod.RubberNades => "Granadas de goma",
            ChaosMod.BigBang => "Pólvora de más",
            ChaosMod.TripleShot => "Triple ración",
            ChaosMod.DrunkAim => "Puntería borracha",
            ChaosMod.Recoil => "Retroceso bestia",
            ChaosMod.ClusterAll => "Todo es racimo",
            ChaosMod.Moon => "Gravedad lunar",
            ChaosMod.RubberRats => "Ratas de goma",
            ChaosMod.Caffeine => "Cafeína",
            ChaosMod.Reversed => "Controles al revés",
            ChaosMod.Shove => "A tomar viento",
            ChaosMod.RandomSizes => "Tallas al azar",
            ChaosMod.Vampires => "Vampiras",
            ChaosMod.Glass => "Ratas de cristal",
            ChaosMod.Karma => "Karma",
            ChaosMod.HotPotato => "Patata caliente",
            ChaosMod.CrateRain => "Lluvia de cajas",
            ChaosMod.Hurricane => "Huracán",
            ChaosMod.Bombing => "Bombardeo",
            ChaosMod.CrazyTide => "Marea loca",
            ChaosMod.ShortTurns => "Turnos de 10 segundos",
            _ => "Cambiazo general",
        };

        public static string DescEs(ChaosMod m) => m switch
        {
            ChaosMod.RubberNades => "Las granadas rebotan como locas",
            ChaosMod.BigBang => "Explosiones el doble de grandes",
            ChaosMod.TripleShot => "Cada disparo sale por triplicado",
            ChaosMod.DrunkAim => "La mira se balancea sola",
            ChaosMod.Recoil => "Disparar te lanza hacia atrás",
            ChaosMod.ClusterAll => "Cada explosión suelta bombitas",
            ChaosMod.Moon => "Todo pesa menos de la mitad",
            ChaosMod.RubberRats => "Rebotan y no se hacen daño al caer",
            ChaosMod.Caffeine => "Corren y saltan el doble",
            ChaosMod.Reversed => "Izquierda es derecha y arriba es abajo",
            ChaosMod.Shove => "Los golpes mandan el triple de lejos",
            ChaosMod.RandomSizes => "Cada turno cambian de tamaño",
            ChaosMod.Vampires => "Te curas la mitad del daño que haces",
            ChaosMod.Glass => "Todo hace el triple de daño",
            ChaosMod.Karma => "Te llevas parte del daño que haces",
            ChaosMod.HotPotato => "Una lleva una bomba: ¡pásala tocando a otra!",
            ChaosMod.CrateRain => "Caen cajas cada turno... y muchas son trampa",
            ChaosMod.Hurricane => "Viento al máximo, cambia cada turno",
            ChaosMod.Bombing => "Al acabar cada turno cae algo del cielo",
            ChaosMod.CrazyTide => "El agua sube y baja a lo loco",
            ChaosMod.ShortTurns => "¡Corre, que no llegas!",
            _ => "Al empezar cada turno, todas cambian de sitio",
        };

        public static Sprite Icon(ChaosMod m) => m switch
        {
            ChaosMod.RubberNades => WeaponArt.StickGrenade(),
            ChaosMod.BigBang => WeaponArt.HolyCheese(),
            ChaosMod.TripleShot => WeaponArt.ChaosTriple(),
            ChaosMod.DrunkAim => WeaponArt.Molotov(),
            ChaosMod.Recoil => WeaponArt.Bazooka(),
            ChaosMod.ClusterAll => WeaponArt.ClusterBomb(),
            ChaosMod.Moon => WeaponArt.ChaosMoon(),
            ChaosMod.RubberRats => WeaponArt.Spring(),
            ChaosMod.Caffeine => WeaponArt.ChaosCoffee(),
            ChaosMod.Reversed => WeaponArt.ChaosReverse(),
            ChaosMod.Shove => WeaponArt.Fist(),
            ChaosMod.RandomSizes => WeaponArt.RayGun(true),
            ChaosMod.Vampires => WeaponArt.ChaosFangs(),
            ChaosMod.Glass => WeaponArt.ChaosGlass(),
            ChaosMod.Karma => WeaponArt.Scales(),
            ChaosMod.HotPotato => WeaponArt.HotPotato(),
            ChaosMod.CrateRain => WeaponArt.WeaponCrate(),
            ChaosMod.Hurricane => WeaponArt.FanIcon(),
            ChaosMod.Bombing => WeaponArt.AirBomb(),
            ChaosMod.CrazyTide => WeaponArt.WaterBalloon(),
            ChaosMod.ShortTurns => WeaponArt.ChaosClock(),
            _ => WeaponArt.SwapIcon(),
        };

        // ------------------------------------------------------------
        //  Cuentas que usan las armas
        // ------------------------------------------------------------
        /// <summary>
        ///  Radio de una explosión con "Pólvora de más" (×2, con tope para que
        ///  la bomba bíblica no se lleve el mapa entero). Los agujeritos de
        ///  bala (menos de 0,8 u) se quedan igual.
        /// </summary>
        public static float BlastRadius(float r) => r >= 0.8f && On(ChaosMod.BigBang) ? Mathf.Min(r * 2f, Mathf.Max(r, 7f)) : r;

        private static readonly Vector2[] single = new Vector2[1];
        private static readonly Vector2[] triple = new Vector2[3];

        /// <summary>
        ///  Direcciones en las que sale un disparo: una normalmente, tres en
        ///  abanico con "Triple ración" (la primera SIEMPRE es la apuntada).
        ///  Devuelve un array compartido: recórrelo al momento, no lo guardes.
        /// </summary>
        public static Vector2[] Spread(Vector2 dir, float degrees = 8f)
        {
            if (!On(ChaosMod.TripleShot)) { single[0] = dir; return single; }
            triple[0] = dir;
            triple[1] = Quaternion.Euler(0f, 0f, degrees) * dir;
            triple[2] = Quaternion.Euler(0f, 0f, -degrees) * dir;
            return triple;
        }

        /// <summary>Separación del cañón para el proyectil i-ésimo del abanico (que no nazcan uno dentro de otro).</summary>
        /// <remarks>Salen todos del mismo punto: separarlos metía el de abajo dentro del suelo. Como se ignoran entre ellos, no chocan.</remarks>
        public static Vector2 SpreadOffset(int i, Vector2 dir) => Vector2.zero;

        /// <summary>Los proyectiles del mismo abanico no chocan entre ellos (los misiles explotarían al salir).</summary>
        public static void IgnoreEachOther(List<GameObject> shots, GameObject shooter = null)
        {
            // Tampoco empujan a quien dispara al salir (con tres a la vez se notaba)
            if (shooter != null && shots.Count > 1)
                foreach (var s in shots) if (s != null)
                    foreach (var cs in s.GetComponentsInChildren<Collider2D>())
                        foreach (var cr in shooter.GetComponentsInChildren<Collider2D>())
                            Physics2D.IgnoreCollision(cs, cr);
            for (int a = 0; a < shots.Count; a++)
                for (int b = a + 1; b < shots.Count; b++)
                {
                    if (shots[a] == null || shots[b] == null) continue;
                    foreach (var ca in shots[a].GetComponentsInChildren<Collider2D>())
                        foreach (var cb in shots[b].GetComponentsInChildren<Collider2D>())
                            Physics2D.IgnoreCollision(ca, cb);
                }
        }
    }
}
