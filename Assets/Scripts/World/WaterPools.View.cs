using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.3 — Dibujo de los charcos: UNA textura con una casilla por píxel
    ///  (R = agua, G = sangre, B = profundidad) y el shader <c>Luz/Agua</c>, que la
    ///  recorta al píxel con la textura del terreno y pinta ondas, reflejo y fondo
    ///  temblando. Va en la capa "Distorsion": por delante de las ratas.
    /// </summary>
    public sealed partial class WaterPools
    {
        private Texture2D tex;
        private Color32[] px;
        private Material mat;
        private SpriteRenderer view;
        private float nextUpload, nextBlood;
        private bool bloodLive;
        private bool shown;

        private void BuildView()
        {
            DestroyView();
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            px = new Color32[W * H];
            tex.SetPixels32(px); tex.Apply(false);
            mat = WaterLook.NewMaterial(false);
            mat.SetTexture("_Pools", tex);
            view = new GameObject("Charcos").AddComponent<SpriteRenderer>();
            view.transform.SetParent(transform, false);
            view.sprite = WaterLook.Quad();
            view.sharedMaterial = mat;
            view.sortingLayerName = "Distorsion";
            view.sortingOrder = -10;   // debajo de las ondas expansivas
            var size = terrain.WorldSize;
            view.transform.position = new Vector3(ox + size.x * 0.5f, oy + size.y * 0.5f, 0f);
            view.transform.localScale = new Vector3(size.x, size.y, 1f);
            mat.SetVector("_Map", new Vector4(ox, oy, size.x, size.y));
            view.enabled = false;
            shown = false;
            dirty = true;
        }

        private void DestroyView()
        {
            if (view != null) Destroy(view.gameObject);
            if (tex != null) Destroy(tex);
            if (mat != null) Destroy(mat);
        }

        private void LateUpdate()
        {
            if (view == null || terrain == null) return;
            Curtain();
            if (Count > 0 || shown)
            {
                WaterLook.Tint(mat);
                mat.SetTexture("_Terrain", terrain.MapTexture);
            }
            if (!dirty || Time.time < nextUpload) return;
            using var perfFrame = PerfProbe.Time("cada fotograma: WaterPools.Dibujo");
            nextUpload = Time.time + 1f / 45f;
            dirty = false;
            if (Count == 0 && !shown) return;
            foreach (int i in falling) if (fall[i] > 0) fall[i]--;
            falling.Clear();
            for (int x = 0; x < W; x++)
            {
                int depth = 0;
                for (int i = (H - 1) * W + x; i >= 0; i -= W)
                {
                    if (Falls(i)) { falling.Add(i); px[i] = default; continue; }
                    if (water[i] != 0) { depth = Mathf.Min(depth + 1, 31); px[i] = new Color32(255, blood[i], (byte)(depth * 8), 255); }
                    else
                    {
                        // La tierra pegada al agua también se marca: el shader recorta al
                        // píxel y así no queda una rendija seca entre el charco y el suelo.
                        int around = -1;
                        if (solid[i])
                        {
                            if (i + W < water.Length && water[i + W] != 0) around = i + W;
                            else if (x > 0 && water[i - 1] != 0) around = i - 1;
                            else if (x < W - 1 && water[i + 1] != 0) around = i + 1;
                        }
                        if (around >= 0) px[i] = new Color32(255, blood[around], (byte)(Mathf.Min(depth + 1, 31) * 8), 255);
                        else px[i] = default;
                        depth = 0;
                    }
                }
            }
            if (Count > 0) SmoothSurface();
            tex.SetPixels32(px);
            tex.Apply(false);
            shown = Count > 0;
            view.enabled = shown;
            if (falling.Count > 0) dirty = true;
        }

        private readonly System.Collections.Generic.List<int> falling = new();
        private bool Falls(int i) => water[i] != 0 && fall[i] > 0 && i >= W && !solid[i - W] && (water[i - W] == 0 || fall[i - W] > 0);

        /// <summary>0.99.7 — El agua que cae (un charco que se vacía por un agujero) es una cortina, con su salpicadura abajo.</summary>
        private void Curtain()
        {
            int hits = 0;
            foreach (int i in falling)
            {
                if (water[i] == 0) continue;
                var p = new Vector2(ox + (i % W + 0.5f) * cell, oy + (i / W + 0.5f) * cell);
                LiquidSpray.Water.Blob(p, Vector2.down * 7.5f, 0.17f, 0.12f);
                int b = i - 2 * W;
                if (hits < 5 && b >= 0 && (solid[b] || (water[b] != 0 && !Falls(b))) && Random.value < 0.22f) { hits++; LiquidSpray.Water.Hit(p + Vector2.down * cell * 1.2f, Vector2.down * 7f, 0.9f); }
            }
        }

        /// <summary>La sangre se extiende por el agua y se va aclarando.</summary>
        private void BloodTick()
        {
            if (!bloodLive || Time.time < nextBlood) return;
            nextBlood = Time.time + 0.12f;
            bool any = false;
            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    int i = y * W + x;
                    if (water[i] == 0) continue;
                    int sum = blood[i] * 4, n = 4;
                    if (water[i - 1] != 0) { sum += blood[i - 1]; n++; }
                    if (water[i + 1] != 0) { sum += blood[i + 1]; n++; }
                    if (water[i - W] != 0) { sum += blood[i - W]; n++; }
                    if (water[i + W] != 0) { sum += blood[i + W]; n++; }
                    if (sum == 0) continue;
                    int v = sum / n;
                    if (v > 0 && Random.value < 0.06f) v--;
                    blood[i] = (byte)v;
                    if (v > 0) any = true;
                }
            bloodLive = any;
            dirty = true;
        }
    }

    /// <summary>0.99.3 — Material y colores del agua, compartidos por los charcos y el mar.</summary>
    public static class WaterLook
    {
        private static Sprite quad;

        public static Sprite Quad()
        {
            if (quad != null) return quad;
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, Color.white); t.Apply();
            return quad = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        }

        public static Material NewMaterial(bool sea)
        {
            var sh = Resources.Load<Shader>("Luz/Agua");
            if (sh == null || !sh.isSupported) { Debug.LogError("[Agua] No se puede usar el shader Luz/Agua"); sh = Shader.Find("Sprites/Default"); }
            var m = new Material(sh) { hideFlags = HideFlags.DontSave };
            m.SetFloat("_Sea", sea ? 1f : 0f);
            return m;
        }

        /// <summary>Colores del ambiente (en el bar el agua es cerveza) y luz general.</summary>
        public static void Tint(Material m)
        {
            var bm = BiomeManager.Instance;
            var b = bm != null ? bm.Current : null;
            Color shallow = b != null ? b.waterColor : new Color(0.08f, 0.42f, 0.48f), deep = b != null ? b.waterDeepColor : new Color(0.02f, 0.15f, 0.25f), foam = b != null ? b.foamColor : Color.white;
            m.SetColor("_Shallow", shallow); m.SetColor("_Deep", deep); m.SetColor("_Foam", foam);
            var a = GameLights.Level >= 2 ? Color.white : GameLights.Ambient;
            m.SetVector("_Amb", new Vector4(a.r, a.g, a.b, 1f));   // la luz ya va en lineal
        }
    }
}
