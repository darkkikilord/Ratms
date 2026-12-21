using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>0.90 — Del lienzo (<see cref="Pix"/>) a texturas y sprites de Unity, con píxeles nítidos.</summary>
    public static class SceneryTex
    {
        public static Texture2D Texture(Pix p, bool repeat = false)
        {
            var t = new Texture2D(p.W, p.H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            t.SetPixels32(p.P);
            t.Apply(false, true);   // sin copia en CPU: ahorra memoria
            return t;
        }

        public static Sprite Sprite(Pix p, float ppu, Vector2 pivot) =>
            UnityEngine.Sprite.Create(Texture(p), new Rect(0, 0, p.W, p.H), pivot, ppu, 0, SpriteMeshType.FullRect);

        private static Sprite white;
        /// <summary>Píxel blanco (para rellenos y velos).</summary>
        public static Sprite White
        {
            get
            {
                if (white != null) return white;
                var t = new Texture2D(1, 1) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };   // compartida: no la destruye ningún fondo
                t.SetPixel(0, 0, Color.white); t.Apply();
                return white = UnityEngine.Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0f), 1f);
            }
        }

        private static Sprite soft;
        /// <summary>Punto suave redondo (partículas de ambiente).</summary>
        public static Sprite Soft
        {
            get
            {
                if (soft != null) return soft;
                var p = new Pix(8, 8);
                for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) { float d = ((x - 3.5f) * (x - 3.5f) + (y - 3.5f) * (y - 3.5f)) / 16f; if (d < 1f) p.P[y * 8 + x] = new Color32(255, 255, 255, (byte)((1f - d) * 255)); }
                soft = Sprite(p, 32f, new Vector2(0.5f, 0.5f));
                soft.texture.hideFlags = HideFlags.HideAndDontSave;   // compartida: la usan todos los fondos
                return soft;
            }
        }

        private static Sprite square;
        public static Sprite Square
        {
            get
            {
                if (square != null) return square;
                var p = new Pix(2, 2); for (int i = 0; i < 4; i++) p.P[i] = new Color32(255, 255, 255, 255);
                square = Sprite(p, 32f, new Vector2(0.5f, 0.5f));
                square.texture.hideFlags = HideFlags.HideAndDontSave;
                return square;
            }
        }
    }
}
