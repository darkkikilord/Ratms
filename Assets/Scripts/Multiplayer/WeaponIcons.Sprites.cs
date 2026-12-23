using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  Los iconos de la forja como sprites de Unity (se hacen una vez y se guardan).
    ///  Cada píxel del dibujo ocupa 4×4 en la textura y el filtro es bilineal: así se
    ///  ven nítidos a CUALQUIER tamaño, sin los píxeles desiguales que salen al
    ///  estirar pixel-art a escalas que no son enteras.
    /// </summary>
    public static partial class WeaponIcons
    {
        private const int Up = 4;
        private static readonly Dictionary<WeaponsMenuUI.WeaponId, Sprite> sprites = new();

        public static Sprite Get(WeaponsMenuUI.WeaponId id)
        {
            if (sprites.TryGetValue(id, out var s) && s != null) return s;
            var forge = Draw(id);
            if (forge == null) return null;
            var small = forge.Bake();
            int n = forge.N, w = n * Up;
            var px = new Color32[w * w];
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = small[(y / Up) * n + x / Up];
                    px[y * w + x] = c.a > 0 ? c : new Color32(20, 13, 20, 0);   // transparente pero oscuro: sin halo claro en el borde
                }
            var tex = new Texture2D(w, w, TextureFormat.RGBA32, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "icono_" + id, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            s = Sprite.Create(tex, new Rect(0, 0, w, w), new Vector2(0.5f, 0.5f), 32f * Up);
            s.hideFlags = HideFlags.DontSave;
            return sprites[id] = s;
        }
    }
}
