using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.84 — Iconos de los modificadores del modo Caos, la patata caliente y el jetpack (mismo estilo y letras que <see cref="WeaponArt"/>).</summary>
    public static partial class WeaponArt
    {
        /// <summary>Luna de queso con cráteres (gravedad lunar).</summary>
        public static Sprite ChaosMoon() => Make("chaos_moon", new Vector2(6f, 6f), 32f,
            "....oooo....",
            "..ooXXXXoo..",
            ".oXXXXXXXXo.",
            ".oXxxXXXXXo.",
            "oXXxxXXXXXXo",
            "oXXXXXXxXXXo",
            "oXXXXXxxxXXo",
            "oXXXXXXxXXxo",
            ".oXxXXXXXxo.",
            ".oXXXXXXxxo.",
            "..ooXxxxoo..",
            "....oooo....");

        /// <summary>Taza de café humeante (cafeína).</summary>
        public static Sprite ChaosCoffee() => Make("chaos_coffee", new Vector2(6f, 5f), 32f,
            "...h..h.....",
            "..h..h......",
            "...h..h.....",
            "............",
            "ooooooooo...",
            "oWwwwwwWooo.",
            "ofWWWWWfo.oo",
            "offffffho..o",
            "offffffho.oo",
            "offffffhooo.",
            ".offffhho...",
            "..oooooo....");

        /// <summary>Boca de vampira: colmillos y sangre.</summary>
        public static Sprite ChaosFangs() => Make("chaos_fangs", new Vector2(6f, 5f), 32f,
            "............",
            ".oooooooooo.",
            "oRRRRRRRRRRo",
            "oRffrrrrffRo",
            "oRffrrrrffRo",
            "orffrrrrffro",
            ".offoooofFo.".Replace('F', 'f'),
            "..fo....of..",
            "..R......R..",
            "..R......R..",
            ".........R..");

        /// <summary>Copa rota (ratas de cristal).</summary>
        public static Sprite ChaosGlass() => Make("chaos_glass", new Vector2(5f, 6f), 32f,
            "o.o....o.o",
            "oio.oo.oio",
            "oiIoIIoIIo",
            "oiIIIIIIIo",
            "oiIIIIIIIo",
            ".oiIIIIIo.",
            "..oIIIIo..",
            "...oIIo...",
            "....oo....",
            "....oo....",
            "...oIIo...",
            "..oooooo..");

        /// <summary>Reloj con prisa (turnos de 10 segundos).</summary>
        public static Sprite ChaosClock() => Make("chaos_clock", new Vector2(6f, 6f), 32f,
            ".oo......oo.",
            "oRRooooooRRo",
            "oRoffffffoRo",
            ".offfffoffo.",
            "offfffoffffo",
            "offffoffhffo",
            "offffooooffo",
            "offffffffhfo",
            "ohffffffffho",
            ".ohffffffho.",
            "..oohhhhoo..",
            ".oo.oooo.oo.");

        /// <summary>Tres balas en abanico (triple ración).</summary>
        public static Sprite ChaosTriple() => Make("chaos_triple", new Vector2(6f, 5f), 32f,
            "........ooo.",
            "....ooooRRo.",
            "ooooMMMmRo..",
            "oSSoooooo...",
            "oooooooooo..",
            "oSMMMMMMRRo.",
            "oSMmmmmmRRRo",
            "oooooooooo..",
            "oSSoooooo...",
            "ooooMMMmRo..",
            "....ooooRRo.",
            "........ooo.");

        /// <summary>Flechas izquierda/derecha cambiadas (controles al revés).</summary>
        public static Sprite ChaosReverse() => Make("chaos_reverse", new Vector2(6f, 5f), 32f,
            "...oo..oo...",
            "..oRo..oAo..",
            ".oRRooooAAo.",
            "oRRRRooAAAAo",
            "oRRRRooAAAAo",
            ".orrooooaao.",
            "..oro..oao..",
            "...oo..oo...");

        /// <summary>Patata con mecha, ojos y cara de pocos amigos.</summary>
        public static Sprite HotPotato() => Make("hot_potato", new Vector2(6f, 0f), 32f,
            ".......QO...",
            "......QF....",
            ".......F....",
            "...ooooFoo..",
            "..oTTTTTTTo.",
            ".oTTTtTTTTTo",
            "oTTToTToTTTo",
            "oTtToTToTTto",
            "oTTTTTTTTTto",
            "oTTTooooTtto",
            ".oTtTTTTttto",
            "..otTTttto..",
            "...oooooo...");

        /// <summary>Mochila cohete: dos bombonas rojas, correas y toberas (para la espalda y el arsenal).</summary>
        public static Sprite Jetpack() => Make("jetpack", new Vector2(6f, 6f), 32f,
            "..oo....oo..",
            ".oMMo..oMMo.",
            "oBBfBooBBfBo",
            "oBfBBwwBfBBo",
            "oBfBBLLBfBBo",
            "oBBBrooBBBro",
            "oCCCcwwCCCco",
            "oBBBrLLBBBro",
            "oBBBrooBBBro",
            ".orro..orro.",
            ".ommo..ommo.",
            "ommmmoommmmo",
            "oo..oooo..oo");
    }
}
