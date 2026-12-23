using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.2 — ACABADO DE CÁMARA: resplandor (bloom) solo en lo que pasa de blanco
    ///  (fuego, chispas, luz fuerte; el dibujo normal no se emborrona) y una viñeta
    ///  suave, más marcada en los ambientes oscuros. IMGUI se pinta después: los
    ///  menús y el HUD quedan nítidos.
    /// </summary>
    public sealed partial class GameLights
    {
        private Volume volume;
        private Bloom bloom;
        private Vignette vignette;
        private Camera dressed;

        private void BuildPost()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.hideFlags = HideFlags.DontSave;
            bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.85f);
            bloom.scatter.Override(0.62f);
            bloom.clamp.Override(6f);
            bloom.highQualityFiltering.Override(true);
            vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0f);
            vignette.smoothness.Override(0.55f);
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
        }

        private void DressCamera(bool playing)
        {
            var cam = Camera.main;
            if (cam != null && cam != dressed)
            {
                dressed = cam;
                cam.allowHDR = true;
            }
            if (cam != null)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                bool on = playing && Level < 2;
                if (data.renderPostProcessing != on) data.renderPostProcessing = on;
            }
            float dark = 1f - Mathf.Clamp01(Ambient.maxColorComponent);
            vignette.intensity.value = 0.16f + 0.2f * dark;
        }
    }
}
