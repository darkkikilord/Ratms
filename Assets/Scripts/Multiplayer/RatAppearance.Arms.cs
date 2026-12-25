using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.22 — LAS ARMAS YA NO FLOTAN: mientras lleva un arma, el brazo del dibujo se quita y
    ///  <see cref="WeaponGrip"/> pone en su sitio dos patas de verdad que la agarran. Aquí se dice
    ///  de dónde salen y de qué color son (mangas, partes cosidas, garfios y muñones incluidos).
    /// </summary>
    public partial class RatAppearance
    {
        private bool armed;                                  // su brazo lo pinta WeaponGrip
        [System.ThreadStatic] private static bool armless;   // el dibujo que se está haciendo va sin él

        public struct ArmLook
        {
            public bool front, back;          // ¿tiene esa pata?
            public Vector2 frontAt, backAt;   // hombros, en el mundo
            public Color32 fur, furBack, paw, pawBack;
            public bool hook, bone;           // garfio o solo el hueso
            public float size;                // lo grande que se dibuja la rata
        }

        /// <summary>Quita o pone el brazo del dibujo.</summary>
        public void SetArmed(bool on) { if (armed == on) return; armed = on; Redraw(); }

        /// <summary>De dónde salen sus patas de delante ahora mismo. false = esta rata no agarra nada (a rastras, camisa de fuerza, pintada a mano...).</summary>
        public bool TryArms(out ArmLook r)
        {
            r = default;
            if (sr == null || movement == null || Look.art != 0 || health != null && (health.Crawling || health.IsDead.Value)) return false;
            var st = Style; var b = st.build; var (_, outfit) = GarmentOf(RatStyle.Slot.Outfit, st.outfit);
            if (outfit.noArm || b.arms < 0 || b.handType == RatBuild.HandStump) return false;
            var a = BodyOf(Look, st);
            int lost = health != null ? health.ArmsLost : 0;
            r.front = !(lost >= 1 || Look.oneArm); r.back = !(lost >= 2 || lost == 1 && Look.oneArm);
            r.hook = b.handType == RatBuild.HandHook; r.bone = b.handType == RatBuild.HandBone;
            var p = PaletteOf(Look);
            if (b.skinCol > 0) p.pink = RatStyle.Palette[b.skinCol - 1];
            int sFront = inj.Sewn(RatMarks.FrontArm), sBack = inj.Sewn(RatMarks.BackArm);
            Color32 fur = p.fur;
            if (b.handType == RatBuild.HandTentacle) { fur = Hex("#8a5a9a"); p.pink = Hex("#b888c4"); }
            else if (r.bone) { fur = Hex("#ded4ba"); p.pink = Hex("#f6f0de"); }
            if (outfit.sleeve != null)
                fur = outfit.sleeve[0] == '#' ? Hex(outfit.sleeve) : CosColor(outfit.sleeve == "col2" ? CosOut2 : CosOut, 0, st) ?? fur;
            r.fur = sFront > 0 ? DonorFur(sFront) : fur; r.furBack = Darken(sBack > 0 ? DonorFur(sBack) : fur, 0.22f);
            r.paw = r.hook ? Hex("#cea640") : p.pink; r.pawBack = Darken(p.pink, 0.16f);
            float side = movement.FacingRight ? 1f : -1f;
            Vector2 At(float x, float y) => sr.transform.TransformPoint(new Vector3(side * (x - PivotX) / U, (y - PivotY) / U, 0f));
            r.frontAt = At(a.armX - a.armR * 1.5f, a.armY + 0.6f);
            r.backAt = At(a.armX - a.armR * 0.5f, a.armY + 1.4f);
            r.size = Mathf.Abs(sr.transform.lossyScale.y) * Mathf.Clamp(a.armR / 2.1f, 0.8f, 1.25f);
            return true;
        }

        private static Color32 DonorFur(int code) => PaletteOf(code >= 64 ? new RatLook { furHue = (byte)(code - 64) } : new RatLook { fur = (RatLook.FurType)(code - 1) }).fur;
    }
}
