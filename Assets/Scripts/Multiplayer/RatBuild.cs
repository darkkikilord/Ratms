using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — LAS PIEZAS DEL CUERPO: lo que el creador cambia encima de <see cref="RatLook"/>
    ///  (medidas, patas, brazos, cabezas, colas, ojos, orejas, dientes, rarezas y colores).
    ///  Todo a 0 = la rata de siempre. Va dentro de <see cref="RatStyle"/> y viaja en dos
    ///  <c>ulong</c>. Las piezas dan VENTAJAS Y PEGAS (<see cref="Apply"/>).
    /// </summary>
    public struct RatBuild
    {
        // Medidas (0 = normal). wide/tall/head/snout/belly/tailThick van en medios puntos.
        public sbyte wide, tall, belly, legLen, armLen, tailLen, tailThick, head, neck, snout, earSize;
        // Cuántas de MÁS (o de menos): patas -1..6 (sobre 2) · brazos -1..3 (sobre 1) · colas -1..4 (sobre 1) · cabezas 0..2 · ojos 0..5
        public sbyte legs, arms, tails, heads, eyes;
        // Tipos: ver los nombres de Parts
        public byte legType, handType, tailTip, eyeType, earType, teeth, nose, mark, odd, odd2;
        // Colores: 0 = el de su pelaje · 1..32 = RatStyle.Palette
        public byte bellyCol, eyeCol, skinCol;
        /// <summary>Las partes de más son del mismo pelaje (si no, son de OTRAS ratas y van cosidas).</summary>
        public bool ownParts;

        public const byte LegRat = 0, LegPeg = 1, LegChicken = 2, LegSpider = 3, LegGoat = 4, LegWheel = 5, LegTentacle = 6, LegSpring = 7;
        public const byte HandRat = 0, HandHook = 1, HandClaw = 2, HandTentacle = 3, HandStump = 4, HandBone = 5;
        public const byte TipNone = 0, TipSting = 1, TipMace = 2, TipHand = 3, TipEye = 4, TipSnake = 5;
        public const byte EyeLook = 0, EyeCyclops = 1, EyeButton = 2, EyeEmpty = 3, EyeSleepy = 4, EyeSnake = 5;
        public const byte EarLook = 0, EarRabbit = 1, EarElephant = 2, EarCat = 3, EarPig = 4;
        public const byte TeethNormal = 0, TeethBuck = 1, TeethFangs = 2, TeethPiranha = 3, TeethGold = 4, TeethNone = 5, TeethSabre = 6, TeethBraces = 7;
        public const byte NoseNormal = 0, NosePig = 1, NoseClown = 2, NoseTrunk = 3, NoseSkull = 4;
        public const byte MarkNone = 0, MarkPatches = 1, MarkRibs = 2, MarkMould = 3, MarkScales = 4;
        public const byte OddNone = 0, OddBrains = 1, OddStalks = 2, OddHorns = 3, OddKnife = 4, OddSpikes = 5, OddHump = 6, OddWings = 7, OddFin = 8, OddUnicorn = 9;

        // ------------------------------------------------------------
        //  LO QUE SE PUEDE TOCAR (lo usan el menú, el azar y las pruebas)
        // ------------------------------------------------------------
        public enum Group { Cuerpo, Cabeza, Piel }
        public sealed class Part
        {
            public string name; public Group group; public int min, max; public string[] options;   // options != null: se elige de una lista
            public System.Func<RatBuild, int> get; public System.Func<RatBuild, int, RatBuild> set;
            public bool color;
        }
        private static Part Num(Group g, string n, int min, int max, System.Func<RatBuild, int> get, System.Func<RatBuild, int, RatBuild> set) => new() { name = n, group = g, min = min, max = max, get = get, set = set };
        private static Part Pick(Group g, string n, System.Func<RatBuild, int> get, System.Func<RatBuild, int, RatBuild> set, params string[] o) => new() { name = n, group = g, max = o.Length - 1, options = o, get = get, set = set };
        private static Part Col(string n, System.Func<RatBuild, int> get, System.Func<RatBuild, int, RatBuild> set) => new() { name = n, group = Group.Piel, max = RatStyle.Palette.Length, color = true, get = get, set = set };

        private static readonly string[] Odds = { "Ninguna", "Sesos al aire", "Ojos en antenas", "Cuernos", "Cuchillo clavado", "Púas", "Joroba", "Alas rotas", "Aleta de tiburón", "Cuerno de unicornio" };
        public static readonly Part[] Parts =
        {
            Num(Group.Cuerpo, "Ancho", -4, 10, b => b.wide, (b, v) => { b.wide = (sbyte)v; return b; }),
            Num(Group.Cuerpo, "Alto", -4, 10, b => b.tall, (b, v) => { b.tall = (sbyte)v; return b; }),
            Num(Group.Cuerpo, "Barriga", 0, 6, b => b.belly, (b, v) => { b.belly = (sbyte)v; return b; }),
            Num(Group.Cuerpo, "Patas", 1, 8, b => b.legs + 2, (b, v) => { b.legs = (sbyte)(v - 2); return b; }),
            Num(Group.Cuerpo, "Largo de las patas", -2, 8, b => b.legLen, (b, v) => { b.legLen = (sbyte)v; return b; }),
            Pick(Group.Cuerpo, "Tipo de pata", b => b.legType, (b, v) => { b.legType = (byte)v; return b; }, "De rata", "De palo", "De pollo", "De araña", "De cabra", "Ruedas", "Tentáculos", "Muelles"),
            Num(Group.Cuerpo, "Brazos", 0, 4, b => b.arms + 1, (b, v) => { b.arms = (sbyte)(v - 1); return b; }),
            Num(Group.Cuerpo, "Largo de los brazos", 0, 7, b => b.armLen, (b, v) => { b.armLen = (sbyte)v; return b; }),
            Pick(Group.Cuerpo, "Tipo de brazo", b => b.handType, (b, v) => { b.handType = (byte)v; return b; }, "De rata", "Garfio", "Pinza", "Tentáculo", "Muñón", "Hueso pelado"),
            Num(Group.Cuerpo, "Colas", 0, 5, b => b.tails + 1, (b, v) => { b.tails = (sbyte)(v - 1); return b; }),
            Num(Group.Cuerpo, "Largo de la cola", -9, 10, b => b.tailLen, (b, v) => { b.tailLen = (sbyte)v; return b; }),
            Num(Group.Cuerpo, "Grosor de la cola", 0, 6, b => b.tailThick, (b, v) => { b.tailThick = (sbyte)v; return b; }),
            Pick(Group.Cuerpo, "Punta de la cola", b => b.tailTip, (b, v) => { b.tailTip = (byte)v; return b; }, "Normal", "Aguijón", "Maza", "Una mano", "Un ojo", "Una serpiente"),

            Num(Group.Cabeza, "Cabezas", 1, 3, b => b.heads + 1, (b, v) => { b.heads = (sbyte)(v - 1); return b; }),
            Num(Group.Cabeza, "Tamaño de la cabeza", -3, 6, b => b.head, (b, v) => { b.head = (sbyte)v; return b; }),
            Num(Group.Cabeza, "Cuello", 0, 14, b => b.neck, (b, v) => { b.neck = (sbyte)v; return b; }),
            Num(Group.Cabeza, "Hocico", -5, 16, b => b.snout, (b, v) => { b.snout = (sbyte)v; return b; }),
            Pick(Group.Cabeza, "Nariz", b => b.nose, (b, v) => { b.nose = (byte)v; return b; }, "De rata", "De cerdo", "De payaso", "Trompa", "De calavera"),
            Num(Group.Cabeza, "Cuántos ojos", 1, 6, b => b.eyes + 1, (b, v) => { b.eyes = (sbyte)(v - 1); return b; }),
            Pick(Group.Cabeza, "Ojo especial", b => b.eyeType, (b, v) => { b.eyeType = (byte)v; return b; }, "No", "Cíclope", "Botón cosido", "Cuenca vacía", "De resaca", "De serpiente"),
            Pick(Group.Cabeza, "Orejas especiales", b => b.earType, (b, v) => { b.earType = (byte)v; return b; }, "No", "De conejo", "De elefante", "De gato", "De cerdo"),
            Num(Group.Cabeza, "Tamaño de las orejas", -5, 8, b => b.earSize, (b, v) => { b.earSize = (sbyte)v; return b; }),
            Pick(Group.Cabeza, "Dientes", b => b.teeth, (b, v) => { b.teeth = (byte)v; return b; }, "Torcidos", "Paletas", "Colmillos", "De piraña", "De oro", "Ninguno", "De sable", "Con aparato"),
            Pick(Group.Cabeza, "Rareza", b => b.odd, (b, v) => { b.odd = (byte)v; return b; }, Odds),
            Pick(Group.Cabeza, "Otra rareza", b => b.odd2, (b, v) => { b.odd2 = (byte)v; return b; }, Odds),

            Pick(Group.Piel, "En la piel", b => b.mark, (b, v) => { b.mark = (byte)v; return b; }, "Nada", "Remiendos", "Costillas al aire", "Moho y setas", "Escamas"),
            Pick(Group.Piel, "Las partes de más", b => b.ownParts ? 1 : 0, (b, v) => { b.ownParts = v == 1; return b; }, "De otras, cosidas", "Suyas"),
            Col("Color de la barriga", b => b.bellyCol, (b, v) => { b.bellyCol = (byte)v; return b; }),
            Col("Color de la piel", b => b.skinCol, (b, v) => { b.skinCol = (byte)v; return b; }),
            Col("Color de los ojos", b => b.eyeCol, (b, v) => { b.eyeCol = (byte)v; return b; }),
        };

        public bool Has(byte rarity) => odd == rarity || odd2 == rarity;

        // ------------------------------------------------------------
        //  Empaquetado: cada pieza ocupa lo justo, según Parts. ¡No reordenar Parts ni cambiar sus
        //  topes sin subir la versión! (los equipos guardados y la red dependen de ello). Lo nuevo, al final.
        // ------------------------------------------------------------
        private const int FirstWord = 14;   // las del cuerpo y las cabezas, en D; el resto en E
        private static int Bits(Part p) { int n = p.max - p.min + 1, b = 0; while ((1 << b) < n) b++; return b; }

        public (ulong d, ulong e) Pack()
        {
            ulong d = 0, e = 0; int s = 0; var none = default(RatBuild); bool any = false;
            for (int i = 0; i < Parts.Length; i++)
            {
                if (i == FirstWord) s = 0;
                var p = Parts[i]; int n = p.max - p.min + 1, bits = Bits(p);
                // Se guarda la diferencia con lo normal, para que 0,0 sea la rata de siempre
                int v = ((Mathf.Clamp(p.get(this), p.min, p.max) - p.get(none)) % n + n) % n;
                if (v != 0) any = true;
                if (i < FirstWord) d |= (ulong)v << s; else e |= (ulong)v << s;
                s += bits;
            }
            return any ? (d, e) : (0UL, 0UL);
        }

        public static RatBuild Unpack(ulong d, ulong e)
        {
            var b = default(RatBuild); if (d == 0 && e == 0) return b;
            var none = b; int s = 0;
            for (int i = 0; i < Parts.Length; i++)
            {
                if (i == FirstWord) s = 0;
                var p = Parts[i]; int n = p.max - p.min + 1, bits = Bits(p);
                int v = (int)(((i < FirstWord ? d : e) >> s) & ((1UL << bits) - 1)); s += bits;
                b = p.set(b, p.min + ((v % n) + p.get(none) - p.min) % n);
            }
            return b;
        }

        public bool IsNone { get { var (d, e) = Pack(); return d == 0 && e == 0; } }

        /// <summary>Un cuerpo raro al azar: pocas cosas a la vez, para que se entienda.</summary>
        public static RatBuild Random(System.Random r, float weird = 0.3f)
        {
            var b = default(RatBuild);
            foreach (var p in Parts)
            {
                if (p.name == "Cabezas" ? r.NextDouble() > 0.12 : r.NextDouble() > weird) continue;
                // Las medidas, tirando al centro; las listas y los colores, cualquiera
                int v = p.options != null || p.color ? r.Next(p.min, p.max + 1) : Mathf.RoundToInt(Mathf.Lerp(p.min, p.max, (float)(r.NextDouble() + r.NextDouble()) * 0.5f));
                b = p.set(b, v);
            }
            if (b.odd2 == b.odd) b.odd2 = 0;
            return b;
        }

        // ============================================================
        //  VENTAJAS Y PEGAS
        // ============================================================
        /// <summary>
        ///  Suma las piezas a las ventajas del cuerpo. Cada pieza da algo y quita algo; lo que es
        ///  solo cara (ojos, orejas, colores, rarezas de adorno) no cambia nada.
        /// </summary>
        public static RatLook.BodyStats StatsOf(RatLook look, RatBuild b) => look.art != 0 ? look.Stats : b.Apply(look.Stats);   // las dibujadas a mano no enseñan las piezas: tampoco cuentan

        public RatLook.BodyStats Apply(RatLook.BodyStats s)
        {
            if (IsNone) return s;
            float w = wide * 0.5f, t = tall * 0.5f, be = belly * 0.5f;
            float hp = s.hp + w * 3f + t * 2f + be * 3f, speed = 1f - w * 0.015f - be * 0.03f, jump = 1f - w * 0.01f - be * 0.02f, melee = 1f, fall = 1f, knock = 1f - w * 0.03f - be * 0.04f;
            float hw = 1f + w * 0.035f + be * 0.03f, hh = 1f + t * 0.03f + legLen * 0.03f + neck * 0.02f + head * 0.012f;
            if (legs > 0) { speed += 0.025f * legs; jump -= 0.03f * legs; knock -= 0.03f * legs; }
            if (legs < 0) { speed -= 0.15f; jump += 0.12f; hp += 5f; }
            speed += legLen * 0.015f; jump += legLen * 0.015f; fall += legLen * 0.05f;
            switch (legType)
            {
                case LegPeg: speed -= 0.06f; fall -= 0.25f; hp += 4f; break;
                case LegChicken: jump += 0.1f; hp -= 6f; break;
                case LegSpider: speed += 0.06f; fall -= 0.35f; hp -= 8f; break;
                case LegGoat: jump += 0.12f; speed -= 0.05f; break;
                case LegWheel: speed += 0.18f; jump -= 0.2f; break;
                case LegTentacle: fall -= 0.3f; speed -= 0.06f; break;
                case LegSpring: jump += 0.2f; speed -= 0.1f; fall -= 0.15f; hp -= 4f; break;
            }
            if (arms > 0) { melee += 0.07f * arms; hp -= 2f * arms; }
            if (arms < 0) { melee -= 0.25f; speed += 0.08f; }
            switch (handType)
            {
                case HandHook: melee += 0.12f; hp -= 5f; break;
                case HandClaw: melee += 0.18f; speed -= 0.05f; break;
                case HandTentacle: melee += 0.06f; jump -= 0.03f; break;
                case HandStump: melee -= 0.2f; speed += 0.06f; break;
                case HandBone: melee += 0.08f; hp -= 3f; break;
            }
            hp += heads * 6f; speed -= heads * 0.05f; jump -= heads * 0.04f; hw += heads * 0.06f; hh += heads * 0.04f;
            if (head > 0) { melee += head * 0.015f; speed -= head * 0.008f; }
            fall += neck * 0.02f; melee += neck * 0.012f;
            if (teeth is TeethFangs or TeethPiranha or TeethSabre) { melee += 0.1f; hp -= 4f; }
            if (teeth == TeethNone) { melee -= 0.1f; hp += 4f; }
            if (tailTip is TipSting or TipMace) { melee += 0.06f; speed -= 0.03f; }
            if (Has(OddWings)) { fall -= 0.25f; hp -= 4f; }
            if (Has(OddSpikes)) { hp += 4f; speed -= 0.03f; }
            if (Has(OddHump)) { fall -= 0.1f; jump -= 0.03f; }

            // Topes: ninguna mezcla se pasa de la raya
            s.hp = Mathf.RoundToInt(Mathf.Clamp(hp, -30f, 40f));
            s.speed = Mathf.Clamp(s.speed * speed, 0.72f, 1.35f);
            s.jump = Mathf.Clamp(s.jump * jump, 0.75f, 1.35f);
            s.melee = Mathf.Clamp(s.melee * melee, 0.6f, 1.7f);
            s.fall = Mathf.Clamp(s.fall * fall, 0.35f, 1.6f);
            s.knock = Mathf.Clamp(s.knock * knock, 0.6f, 1.4f);
            s.hitW = Mathf.Clamp(s.hitW * hw, 0.7f, 1.45f);
            s.hitH = Mathf.Clamp(s.hitH * hh, 0.7f, 1.5f);
            s.summary = Summary(s);
            return s;
        }

        /// <summary>«+12 vida · rápida · salta poco»: solo lo que se nota.</summary>
        private static string Summary(RatLook.BodyStats s)
        {
            string T(string x) => Ratms.UI.Loc.T(x);
            var l = new List<string>();
            if (s.hp != 0) l.Add((s.hp > 0 ? "+" : "") + s.hp + " " + T("vida"));
            if (s.speed >= 1.06f) l.Add(T("rápida")); else if (s.speed <= 0.94f) l.Add(T("lenta"));
            if (s.jump >= 1.06f) l.Add(T("salta mucho")); else if (s.jump <= 0.94f) l.Add(T("salta poco"));
            if (s.melee >= 1.08f) l.Add(T("pega fuerte")); else if (s.melee <= 0.92f) l.Add(T("pega flojo"));
            if (s.fall <= 0.8f) l.Add(T("cae bien")); else if (s.fall >= 1.2f) l.Add(T("cae fatal"));
            if (s.knock <= 0.85f) l.Add(T("cuesta moverla")); else if (s.knock >= 1.15f) l.Add(T("sale volando"));
            return l.Count == 0 ? T("equilibrada") : string.Join(" · ", l);
        }
    }
}
