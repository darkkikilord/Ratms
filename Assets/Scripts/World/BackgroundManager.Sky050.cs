using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.50 — Capa de "lo que cuelga del cielo" de los ambientes nuevos (sol,
    ///  luna, aurora, azulejos, lámparas): entre el cielo y las siluetas, con
    ///  muy poco parallax (parece lejísimos). Ver <see cref="BiomeArt050.SkyFeature"/>.
    /// </summary>
    public partial class BackgroundManager
    {
        private GameObject skyFeatureGO;
        private float skyFeatureY;

        private void BuildSkyFeature()
        {
            var f = BiomeArt050.SkyFeature(biome.type);
            if (f == null || f.tex == null) return;
            skyFeatureGO = new GameObject("SkyFeature");
            skyFeatureGO.transform.SetParent(transform, worldPositionStays: false);
            var sr = skyFeatureGO.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(f.tex, new Rect(0, 0, f.tex.width, f.tex.height), new Vector2(0.5f, 0.5f), f.ppu, 0, SpriteMeshType.FullRect);
            sr.color = f.tint;
            sr.sortingOrder = skySortingOrder + 2;
            sr.sortingLayerName = "Default";
            if (f.tiled)
            {
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(f.tiledWidth, f.tex.height / f.ppu * (f.yFrac < 0.5f ? 6f : 1f));   // los azulejos cubren toda la pared
            }
            skyFeatureY = f.yFrac;
            skyFeatureGO.transform.localPosition = new Vector3(0f, GetCameraHalfHeight() * f.yFrac, 0f);
        }
    }
}
