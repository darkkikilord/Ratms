using B = Ratms.Networking.RatBuild;
using L = Ratms.Networking.RatLook;

namespace Ratms.Networking
{
    /// <summary>1.0 — Ratas ya hechas con las piezas del creador: para empezar por una y trastear.</summary>
    public static class RatPresets
    {
        public sealed class Preset
        {
            public string name, joke; public L.BodyType body; public L.FurType fur; public L.EyeType eye; public L.EarType ear;
            public B build; public (RatStyle.Slot slot, string item, int col)[] wear = System.Array.Empty<(RatStyle.Slot, string, int)>();
        }

        public static readonly Preset[] All =
        {
            new() { name = "Lucifer ratuno", joke = "Cayó del cielo. Rebotó dos veces.", body = L.BodyType.Musculosa, fur = L.FurType.Chamuscada, eye = L.EyeType.Demonio, ear = L.EarType.Puntiaguda,
                build = new B { legType = B.LegGoat, legLen = 1, tailLen = 5, teeth = B.TeethFangs, skinCol = 1, bellyCol = 2 },
                wear = new[] { (RatStyle.Slot.Hat, "Cuernecitos de demonio", 0), (RatStyle.Slot.Back, "Alas de demonio", 1), (RatStyle.Slot.Tail, "Punta de diablo", 0), (RatStyle.Slot.Hand, "Tridente", 0) } },
            new() { name = "Cienpiés", joke = "Cada pata es de alguien que ya no la necesita.", body = L.BodyType.Salchicha, fur = L.FurType.Gris,
                build = new B { legs = 4, wide = 9, legLen = 3, eyes = 3, teeth = B.TeethPiranha, tailTip = B.TipSting } },
            new() { name = "Doña Pescuezo", joke = "Ve venir las bazucas desde el lunes.", body = L.BodyType.Gorda, fur = L.FurType.Dorada,
                build = new B { neck = 11, earType = B.EarRabbit, eyeType = B.EyeSleepy, teeth = B.TeethBuck }, wear = new[] { (RatStyle.Slot.Pattern, "", 22) } },
            new() { name = "El pulpo", joke = "Abraza mucho. Suelta poco.", body = L.BodyType.Bola, fur = L.FurType.Azulada, ear = L.EarType.Puntiaguda,
                build = new B { arms = 3, handType = B.HandTentacle, eyeType = B.EyeCyclops, head = 2, legs = 2, legLen = -1, legType = B.LegTentacle } },
            new() { name = "Cadáver con prisa", joke = "La enterraron ayer. Tenía cosas que hacer.", body = L.BodyType.Flaca, fur = L.FurType.Zombi, ear = L.EarType.Arrancada,
                build = new B { mark = B.MarkRibs, eyeType = B.EyeEmpty, handType = B.HandStump, odd = B.OddBrains, teeth = B.TeethFangs } },
            new() { name = "Gallinácea", joke = "El injerto era de lo que había en la cocina.", body = L.BodyType.Bola, fur = L.FurType.Albina, eye = L.EyeType.Loco,
                build = new B { legType = B.LegChicken, legLen = 5, tailLen = -6, neck = 4, odd = B.OddWings, teeth = B.TeethNone, earSize = -4 } },
            new() { name = "Tía Araña", joke = "Teje jerséis. No preguntes de qué.", body = L.BodyType.Cabezona, fur = L.FurType.Negra, eye = L.EyeType.Demonio,
                build = new B { legType = B.LegSpider, legs = 4, legLen = 5, eyes = 5, teeth = B.TeethFangs, tails = -1, arms = 1 } },
            new() { name = "Remiendos", joke = "Queda poco de la original.", body = L.BodyType.Musculosa, fur = L.FurType.Canosa, ear = L.EarType.Rota,
                build = new B { mark = B.MarkPatches, eyeType = B.EyeButton, handType = B.HandHook, arms = 1 } },
            new() { name = "Marquesa de Alcantarilla", joke = "El título es robado. El moho, propio.", body = L.BodyType.Erguida, fur = L.FurType.Rosa,
                build = new B { earType = B.EarElephant, teeth = B.TeethGold, mark = B.MarkMould, tailTip = B.TipHand, tails = 1, eyeType = B.EyeSleepy } },
            new() { name = "Tanqueta", joke = "Frena mal, pero siempre encima de alguien.", body = L.BodyType.Gigante, fur = L.FurType.Chamuscada, eye = L.EyeType.Demonio,
                build = new B { legType = B.LegWheel, wide = 4, handType = B.HandClaw, odd = B.OddSpikes, teeth = B.TeethPiranha, head = -2 } },
            new() { name = "Caracola", joke = "Tiene ojos hasta en la cola. Y le lloran.", body = L.BodyType.Jorobada, fur = L.FurType.Pelirroja,
                build = new B { odd = B.OddStalks, eyes = 2, snout = 6, tailTip = B.TipEye, tailLen = 5, tails = 1, mark = B.MarkScales } },
        };

        /// <summary>El aspecto y el estilo de una rata hecha. Conserva la voz de <paramref name="from"/>.</summary>
        public static (RatLook look, RatStyle style) Make(Preset p, RatLook from)
        {
            var l = from;
            l.art = 0; l.body = p.body; l.fur = p.fur; l.eye = p.eye; l.ear = p.ear; l.furHue = 0; l.pattern = 0; l.patHue = 0;
            l.hat = L.HatType.Ninguno; l.acc = L.AccessoryType.Ninguno; l.mark = L.MarkType.Ninguna; l.mouth = L.MouthType.Nada; l.tail = L.TailType.Normal; l.pegLeg = l.oneArm = l.goldTooth = false;
            var st = RatStyle.None; st.build = p.build;
            foreach (var (slot, item, col) in p.wear)
            {
                var all = Cosmetics.Of(slot); int at = item.Length == 0 ? 5 : System.Array.FindIndex(all, i => i.name == item);
                if (at < 0) { UnityEngine.Debug.LogError("[RatPresets] No existe: " + item); continue; }
                st.SetItem(slot, (byte)(at + 1)); st.SetColor(slot, (byte)col);
            }
            return (l, st);
        }
    }
}
