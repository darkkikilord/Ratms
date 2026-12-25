using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — Los dibujos de los desastres del mapa, listos para poner. El pivote está donde tocan el suelo.</summary>
    public static partial class WeaponArt
    {
        public static Sprite MolePop(int frame) => Forged("topazo" + frame % 2, () => WeaponIcons.MolePop(frame % 2), 0.5f, 18f / 64f);
        public static Sprite Crocodile(int frame) => Forged("cocodrilo" + frame % 2, () => WeaponIcons.Crocodile(frame % 2), 0.5f, 0.5f);
        public static Sprite CrocEyes() => Forged("ojoscoco", WeaponIcons.CrocEyes, 0.5f, 20f / 52f);
        public static Sprite DeadRat(int frame) => Forged("muerta" + frame % 2, () => WeaponIcons.DeadRat(frame % 2), 0.5f, 8f / 56f);
        public static Sprite DeadHand() => Forged("manomuerta", WeaponIcons.DeadHand, 0.5f, 2f / 32f);
        public static Sprite DeadStone() => Forged("lapidadesastre", WeaponIcons.Gravestone, 0.5f, 4f / 44f);
        public static Sprite PressHead() => Forged("prensa", WeaponIcons.PressHead, 0.5f, 32f / 104f);
        public static Sprite PressRod() => Forged("piston", WeaponIcons.PressRod, 0.5f, 0f);
        public static Sprite Fridge() => Forged("nevera", WeaponIcons.Fridge, 0.5f, 0.5f);
        public static Sprite Washer() => Forged("lavadora", WeaponIcons.Washer, 0.5f, 0.5f);
        public static Sprite TyreBig() => Forged("ruedaca", WeaponIcons.TyreBig, 0.5f, 0.5f);
        public static Sprite TrashBag() => Forged("bolsabasura", WeaponIcons.Bin, 0.5f, 0.5f);
        public static Sprite TrashBox() => Forged("cajarestos", WeaponIcons.Crate29, 0.5f, 0.5f);
        public static Sprite SnowBallRat() => Forged("boladenieve", WeaponIcons.SnowBallRat, 0.5f, 0.5f);
        public static Sprite Pan() => Forged("sarten", WeaponIcons.Pan, 0.5f, 0.5f);
        public static Sprite Tumbleweed() => Forged("matojo", WeaponIcons.Tumbleweed, 0.5f, 0.5f);
        public static Sprite Bandana() => Forged("panuelo", WeaponIcons.Bandana, 0.5f, 0.5f);
    }
}
