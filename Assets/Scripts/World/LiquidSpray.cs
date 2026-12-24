using System.Collections.Generic;
using Ratms.Networking;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.7 — LÍQUIDO EN EL AIRE: chorros, salpicaduras y cortinas de agua (o de lava).
    ///
    ///  Antes cada gota era un cuadradito suelto. Ahora cada una es una mancha blanda que se
    ///  suma a las demás en una textura (<c>Luz/Gota</c>) y luego se recorta y se pinta de una
    ///  vez como un líquido (<c>Luz/Chorro</c>): las que van juntas forman un chorro continuo y
    ///  al separarse se rompe en gotas. Solo es visual: quién se moja lo decide WaterSystem.
    ///
    ///  Dos formas de usarlo:
    ///   · <see cref="Blob"/>: "pinta esta gota en este fotograma" (quien la mueve es otro).
    ///   · <see cref="Drop"/>: suelta una gota que se mueve sola (salpicaduras).
    /// </summary>
    [DefaultExecutionOrder(120)]
    public sealed class LiquidSpray : MonoBehaviour
    {
        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
        private const int Max = 2600, TexW = 1536, TexH = 896;

        private struct Bead { public Vector2 p, v; public float r, life, age, foam, gravity; }

        private static readonly LiquidSpray[] all = new LiquidSpray[2];
        public static LiquidSpray Water => Get(0);
        public static LiquidSpray Lava => Get(1);

        private readonly List<Bead> beads = new();
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct Vert { public Vector3 p; public Vector2 uv; public Vector4 d; }
        private Vert[] vert;
        private int n, hot;
        private Mesh mesh;
        private Material drop, look;
        private RenderTexture field;
        private SpriteRenderer view;
        private CommandBuffer cb;

        /// <summary>Gotas pintadas en el último fotograma (pruebas).</summary>
        public int Drawn { get; private set; }

        private static LiquidSpray Get(int k)
        {
            if (all[k] != null) return all[k];
            var s = new GameObject(k == 0 ? "[Agua en el aire]" : "[Lava en el aire]").AddComponent<LiquidSpray>();
            s.hot = k;
            s.Build();
            return all[k] = s;
        }

        private void Build()
        {
            vert = new Vert[Max * 4];
            var tri = new ushort[Max * 6];
            for (int q = 0; q < Max; q++)
            {
                int a = q * 4, t = q * 6;
                vert[a].uv = new Vector2(-1, -1); vert[a + 1].uv = new Vector2(1, -1); vert[a + 2].uv = new Vector2(-1, 1); vert[a + 3].uv = new Vector2(1, 1);
                tri[t] = (ushort)a; tri[t + 1] = (ushort)(a + 1); tri[t + 2] = (ushort)(a + 2); tri[t + 3] = (ushort)(a + 2); tri[t + 4] = (ushort)(a + 1); tri[t + 5] = (ushort)(a + 3);
            }
            mesh = new Mesh { name = "Gotas", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(Max * 4, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4));
            mesh.SetIndexBufferParams(Max * 6, IndexFormat.UInt16);
            mesh.SetIndexBufferData(tri, 0, 0, tri.Length, Quiet);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, 0), Quiet);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
            drop = new Material(Resources.Load<Shader>("Luz/Gota")) { hideFlags = HideFlags.DontSave };
            look = new Material(Resources.Load<Shader>("Luz/Chorro")) { hideFlags = HideFlags.DontSave };
            if (!drop.shader.isSupported || !look.shader.isSupported) Debug.LogError("[Agua] No se pueden usar los shaders Luz/Gota o Luz/Chorro");
            field = new RenderTexture(TexW, TexH, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave, name = "Campo de gotas" };
            drop.SetFloat("_Flip", SystemInfo.graphicsUVStartsAtTop ? -1f : 1f);
            look.SetTexture("_Field", field);
            look.SetFloat("_Hot", hot);
            view = new GameObject("Chorro").AddComponent<SpriteRenderer>();
            view.transform.SetParent(transform, false);
            view.sprite = WaterLook.Quad();
            view.sharedMaterial = look;
            view.sortingLayerName = "Distorsion";
            view.sortingOrder = -9 + hot;   // por delante de los charcos
            view.enabled = false;
            cb = new CommandBuffer { name = "Gotas" };
        }

        private void OnDestroy()
        {
            if (all[hot] == this) all[hot] = null;
            Destroy(mesh); Destroy(drop); Destroy(look);
            if (field != null) { field.Release(); Destroy(field); }
            cb?.Release();
        }

        // ------------------------------------------------------------ pedir gotas
        /// <summary>
        ///  Pinta una gota en ESTE fotograma. <paramref name="r"/> = medio grosor de la mancha
        ///  (se ve como la mitad); se alarga con la velocidad. <paramref name="foam"/>: 0 agua,
        ///  1 espuma, -1 agua sucia.
        /// </summary>
        public void Blob(Vector2 p, Vector2 v, float r, float foam = 0f, float amount = 1f)
        {
            if (n >= Max) return;
            float sp = v.magnitude;
            Vector2 d = sp > 0.1f ? v / sp : Vector2.right, s = new Vector2(-d.y, d.x) * r;
            d *= r * (1f + Mathf.Min(sp * 0.13f, 1.9f));
            int a = n++ * 4;
            vert[a].p = p - d - s; vert[a + 1].p = p + d - s; vert[a + 2].p = p - d + s; vert[a + 3].p = p + d + s;
            vert[a].d = vert[a + 1].d = vert[a + 2].d = vert[a + 3].d = new Vector4(amount, foam, v.x, v.y);
        }

        /// <summary>Suelta una gota que vuela sola y se deshace al tocar algo.</summary>
        public void Drop(Vector2 p, Vector2 v, float r, float life, float foam = 0f, float gravity = 14f)
        {
            if (beads.Count >= 1400) beads.RemoveAt(0);
            beads.Add(new Bead { p = p, v = v, r = r, life = life, foam = foam, gravity = gravity });
        }

        /// <summary>El chorro da contra algo: rebotan gotitas y se levanta bruma.</summary>
        public void Hit(Vector2 p, Vector2 v, float k = 1f, float foam = 0f)
        {
            float sp = Mathf.Min(v.magnitude, 14f);
            int c = Random.value < 0.5f ? 2 : 3;
            for (int i = 0; i < c; i++)
            {
                Vector2 d = new Vector2(Random.Range(-1f, 1f) - Mathf.Sign(v.x) * 0.25f * Mathf.Min(1f, Mathf.Abs(v.x) * 0.2f), Random.Range(0.35f, 1.2f));
                Drop(p + Vector2.up * 0.05f, d * sp * Random.Range(0.16f, 0.34f) * k, Random.Range(0.06f, 0.11f), Random.Range(0.25f, 0.6f), foam > -0.5f ? Random.Range(0f, 0.6f) : foam);
            }
            if (Random.value < 0.16f * k) Fx.Mist(p + Vector2.up * 0.06f, new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(0.2f, 0.9f)), Random.Range(0.35f, 0.7f) * k, hot == 1);
        }

        /// <summary>CORONA de salpicadura: dos labios que se abren, la columna de rebote y espuma.</summary>
        public void Crown(Vector2 p, float k)
        {
            int c = Mathf.RoundToInt(10 + 34 * k);
            for (int i = 0; i < c; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f, u = Random.value;
                var v = new Vector2(side * Mathf.Lerp(1.1f, 3.6f, u), Mathf.Lerp(5.6f, 2.6f, u) * Random.Range(0.75f, 1.1f)) * (0.45f + 0.6f * k);
                Drop(p + new Vector2(side * Random.Range(0.02f, 0.22f) * k, 0.02f), v, Random.Range(0.08f, 0.17f) * (0.7f + 0.4f * k), Random.Range(0.4f, 0.95f), Random.value < 0.35f ? 0.8f : 0f);
            }
            for (int i = 0; i < Mathf.RoundToInt(9 * k); i++)   // la columna que rebota en el centro
                Drop(p, new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(3f, 8f) * (0.4f + 0.6f * k)), Random.Range(0.10f, 0.18f), Random.Range(0.5f, 1f));
            for (int i = 0; i < Mathf.RoundToInt(1 + 4 * k); i++)
                Fx.Mist(p + new Vector2(Random.Range(-0.3f, 0.3f), 0.08f), new Vector2(Random.Range(-1.4f, 1.4f), Random.Range(0.4f, 1.6f)) * k, Random.Range(0.5f, 1.1f) * (0.4f + 0.6f * k), hot == 1);
        }

        // ------------------------------------------------------------ cada fotograma
        private void LateUpdate()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: LiquidSpray.LateUpdate");
            float dt = Mathf.Min(Time.deltaTime, 0.05f), wind = NetworkTurnManager.WindAcceleration * 0.35f;
            for (int i = beads.Count - 1; i >= 0; i--)
            {
                var b = beads[i];
                b.age += dt;
                b.v.y -= b.gravity * dt; b.v.x += wind * dt;
                Vector2 to = b.p + b.v * dt;
                bool wall = b.age > 0.05f && DestructibleTerrain.IsSolidAtWorld(to);
                if (b.age >= b.life || wall || (b.age > 0.1f && b.v.y < 0f && WaterPools.IsWater(to))) { beads[i] = beads[beads.Count - 1]; beads.RemoveAt(beads.Count - 1); continue; }
                b.p = to;
                beads[i] = b;
                Blob(b.p, b.v, b.r * Mathf.Min(1f, (b.life - b.age) / b.life * 2.5f), b.foam);
            }
            Paint();
        }

        private void Paint()
        {
            Drawn = n;
            var cam = Camera.main;
            if (n == 0 || cam == null) { view.enabled = false; n = 0; return; }
            // Una zona fija alrededor de la cámara, clavada a la rejilla de píxeles del juego
            float hh = cam.orthographicSize, hw = hh * cam.aspect, ppu = 32f;
            while (ppu > 4f && (hw * 2f * ppu > TexW - 4 || hh * 2f * ppu > TexH - 4)) ppu *= 0.5f;
            float w = TexW / ppu, h = TexH / ppu;
            Vector2 c = cam.transform.position;
            float x = Mathf.Floor((c.x - w * 0.5f) * ppu) / ppu, y = Mathf.Floor((c.y - h * 0.5f) * ppu) / ppu;
            var rect = new Vector4(x, y, w, h);
            mesh.SetVertexBufferData(vert, 0, 0, n * 4, 0, Quiet);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * 6), Quiet);
            drop.SetVector("_Rect", rect);
            cb.Clear();
            cb.SetRenderTarget(field);
            cb.ClearRenderTarget(false, true, Color.clear);
            cb.DrawMesh(mesh, Matrix4x4.identity, drop, 0, 0);
            Graphics.ExecuteCommandBuffer(cb);
            look.SetVector("_Rect", rect);
            look.SetVector("_Texel", new Vector4(1f / TexW, 1f / TexH, ppu, 0f));
            if (hot == 0) WaterLook.Tint(look);
            view.transform.position = new Vector3(x + w * 0.5f, y + h * 0.5f, 0f);
            view.transform.localScale = new Vector3(w, h, 1f);
            view.enabled = true;
            n = 0;
        }
    }
}
