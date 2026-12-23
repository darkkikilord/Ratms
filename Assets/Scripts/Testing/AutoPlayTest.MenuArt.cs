using System.Collections;
using System.IO;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99.3 — Exporta ratas (andando y quietas, con su ropa) e iconos de armas en PNG
    ///  transparente y a tamaño real, para maquetar menús y carteles (papel "menuart").
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunMenuArt()
        {
            Log("Papel: EXPORTAR DIBUJOS");
            yield return new WaitForSeconds(2f);
            var rng = new System.Random(7);
            for (int i = 0; i < 28; i++)
            {
                var look = RatLook.Random(rng);
                var st = RatStyle.Random(rng, false);
                var team = RatAppearance.ColorForTeam(i % 4);
                var walk = RatAppearance.WalkFrames(look.Pack(), team, st);
                var idle = RatAppearance.Preview(look.Pack(), team, st);
                SaveStrip($"rata_{i:00}", new[] { idle, walk[0], walk[1], walk[2], walk[3] });
                yield return null;
            }
            foreach (WeaponsMenuUI.WeaponId id in System.Enum.GetValues(typeof(WeaponsMenuUI.WeaponId)))
            {
                var s = WeaponIcons.Get(id);
                if (s != null) SaveStrip($"arma_{id}", new[] { s });
            }
            Finish(null);
        }

        /// <summary>Pega los sprites en fila y los guarda (sin escalar, fondo transparente).</summary>
        private void SaveStrip(string name, Sprite[] sprites)
        {
            int w = 0, h = 0;
            foreach (var s in sprites) { w = Mathf.Max(w, (int)s.textureRect.width); h = Mathf.Max(h, (int)s.textureRect.height); }
            var t = new Texture2D(w * sprites.Length, h, TextureFormat.RGBA32, false);
            t.SetPixels32(new Color32[w * sprites.Length * h]);
            for (int i = 0; i < sprites.Length; i++)
            {
                var r = sprites[i].textureRect;
                var src = sprites[i].texture;
                // Las que solo están en la gráfica se copian pasando por una RenderTexture
                var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(src, rt);
                var old = RenderTexture.active;
                RenderTexture.active = rt;
                var copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                copy.Apply();
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(rt);
                t.SetPixels(i * w, 0, (int)r.width, (int)r.height, copy.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height));
                Destroy(copy);
            }
            t.Apply();
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }
    }
}
