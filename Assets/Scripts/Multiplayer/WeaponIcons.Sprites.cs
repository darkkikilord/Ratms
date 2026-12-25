using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  Los iconos de la forja como sprites de Unity (se hacen una vez y se guardan).
    ///  0.99.7: en alta resolución (160×160). Se hornean en segundo plano al arrancar, para que
    ///  abrir el arsenal por primera vez no dé un tirón.
    /// </summary>
    public static partial class WeaponIcons
    {
        private static readonly Dictionary<WeaponsMenuUI.WeaponId, Sprite> sprites = new();
        private static Dictionary<WeaponsMenuUI.WeaponId, Task<Color32[]>> baking;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Preload()
        {
            sprites.Clear();
            baking = new Dictionary<WeaponsMenuUI.WeaponId, Task<Color32[]>>();
            foreach (WeaponsMenuUI.WeaponId id in System.Enum.GetValues(typeof(WeaponsMenuUI.WeaponId)))
            {
                if (baking.ContainsKey(id)) continue;
                var which = id;
                baking[id] = Task.Run(() => Pixels(which));
            }
        }

        /// <summary>Las repintadas (0.99.29) van tal cual, con todo su detalle; las demás, en píxel gordo.</summary>
        private static Color32[] Pixels(WeaponsMenuUI.WeaponId id) => Gore.ContainsKey(id) ? Framed(id, out _) : Chunky(Draw(id)?.Bake(), Size * IconForge.Q);

        public static Sprite Get(WeaponsMenuUI.WeaponId id)
        {
            if (sprites.TryGetValue(id, out var s) && s != null) return s;
            Color32[] px = null;
            if (baking != null && baking.TryGetValue(id, out var job))
            {
                try { px = job.Result; } catch (System.Exception e) { Debug.LogException(e); }
                baking.Remove(id);
            }
            px ??= Pixels(id);
            if (px == null) return null;
            int side = Mathf.RoundToInt(Mathf.Sqrt(px.Length)); s = ToSprite("icono_" + id, px, side, new Vector2(0.5f, 0.5f), 32f * side / Size);
            return sprites[id] = s;
        }

        /// <summary>Textura con versiones reducidas (mipmaps): nítida de cerca y sin dientes de lejos.</summary>
        public static Sprite ToSprite(string name, Color32[] px, int side, Vector2 pivot, float ppu)
        {
            var tex = new Texture2D(side, side, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = name, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            var s = Sprite.Create(tex, new Rect(0, 0, side, side), pivot, ppu, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            return s;
        }
    }
}
