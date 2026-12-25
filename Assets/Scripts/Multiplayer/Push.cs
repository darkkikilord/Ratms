using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.13 — QUÉ EMPUJA MÁS Y QUÉ MENOS, todo en un sitio (Lucy: «el empujón me gusta, pero hay
    ///  que controlar qué empuja más y qué menos»).
    ///
    ///  Son VELOCIDADES de salida con el golpe de lleno (u/s). A 45° y en llano, más o menos:
    ///  6 → 4 u · 8 → 7 u · 10 → 10 u · 12 → 15 u · 15 → 23 u · 18 → 33 u (el mapa mide 64).
    ///  Antes cada arma lo calculaba a su manera y encima lo multiplicaba por el daño: la dinamita
    ///  mandaba a 72 u, cada bomba del avión empujaba más que el bazuca y casi todo acababa en el agua.
    ///
    ///   MUCHO   las que son para eso: bate, empujón, dinamita, abuela, bomba bíblica, MOAB
    ///   NORMAL  un tiro bien dado: bazuca, granada, ratas bomba, mina, gusano
    ///   POCO    las que caen a puñados o ya hacen otra cosa: avión, racimo, mortero, plátano, queso
    ///   NADA    lo que quema, pica o agujerea: napalm, fuegos artificiales, metralla, balas
    /// </summary>
    public static class Push
    {
        // --- mucho ---
        public const float HolyCheese = 19f, Moab = 17f, Dynamite = 16f, Granny = 15f, Kamikaze = 14f;
        // --- normal ---
        public const float Budget = 13f, Bazooka = 12.5f, HeliGrenade = 11.5f, Grenade = 11f, RatBomb = 11f, Limpet = 11f,
                           Homing = 10.5f, Mine = 10f, Mole = 10f, Barrel = 10f, Worm = 9f;
        // --- poco ---
        public const float Pigeon = 8f, Cluster = 8f, Mortar = 7.5f, AirBomb = 7f, Banana = 7f, Cheese = 6.5f, DeathTnt = 6f, Fireball = 5.5f, Bomblet = 5f, RabidRat = 5f;   // 0.99.20: la rabiosa ya no revienta a lo grande
        // --- casi nada ---
        public const float Firework = 4f, Napalm = 3f, Shrapnel = 3f;

        /// <summary>Lo más rápido que puede salir una rata, aunque le caigan cinco bombas seguidas.</summary>
        public const float Cap = 20f;

        /// <summary>Igual para todas las explosiones: de lleno, todo; en el borde, un tercio.</summary>
        /// <param name="near">1 = en el centro de la explosión, 0 = en el borde.</param>
        public static Vector2 From(Vector2 blast, Vector2 body, float peak, float near, float lift = 0.8f)
        {
            Vector2 away = body - blast;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
            return (away.normalized + Vector2.up * lift).normalized * (peak * Mathf.Lerp(0.33f, 1f, Mathf.Clamp01(near)));
        }

        /// <summary>Lo que empuja cada bicho o cacharro al explotar (0 = lo que diga quien lo llama).</summary>
        public static float Of(NetworkGadget.Kind k, float other) => k switch
        {
            NetworkGadget.Kind.RatBomb => RatBomb, NetworkGadget.Kind.RabidRat => RabidRat, NetworkGadget.Kind.GrannyRat => Granny, NetworkGadget.Kind.Mole => Mole,
            NetworkGadget.Kind.Mine => Mine, NetworkGadget.Kind.HolyCheese => HolyCheese, NetworkGadget.Kind.Cheese => Cheese, NetworkGadget.Kind.Fireball => Fireball,
            NetworkGadget.Kind.Shrapnel => Shrapnel, NetworkGadget.Kind.HeliGrenade => HeliGrenade, NetworkGadget.Kind.Homing => Homing, NetworkGadget.Kind.Pigeon or NetworkGadget.Kind.BirdBomb => Pigeon,
            NetworkGadget.Kind.BananaShard => Bomblet, NetworkGadget.Kind.Banana => Banana, NetworkGadget.Kind.MortarShell => Mortar,
            NetworkGadget.Kind.Firework => Firework, NetworkGadget.Kind.FireworkStar => Firework, _ => other,
        };
    }
}
