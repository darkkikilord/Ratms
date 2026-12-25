using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  1.0 — EL SOL ENTRA POR LOS AGUJEROS. Se tiran rayos inclinados desde el cielo por casillas de 4
    ///  píxeles: donde llega el sol y al lado hay aire en sombra, se ve el chorro de luz con su polvo.
    ///  Se recalcula por filas en unos pocos fotogramas cuando cambia el terreno.
    /// </summary>
    public sealed partial class LivingGround
    {
        private const float Slant = 0.42f;   // cuánto se corre el rayo por cada casilla que baja
        private int cw, ch, sunRow = -1; private bool sunDirty; private float nextSun;
        private byte[] air;                  // 0 tierra, 1 aire en sombra, 2 aire al sol
        private bool shadeDue; private bool[] stopped; private Color32[] sunPx; private Texture2D sunTex; private Material sunMat; private SpriteRenderer sunView;
        private readonly List<(Vector2 p, float k)> pools = new();
        public static int SunPools => instance != null ? instance.pools.Count : 0;
        public static int SunCells { get; private set; }

        private void BuildSun()
        {
            if (!Outdoors(biome)) return;
            cw = wPx / DestructibleTerrain.WaterCell; ch = hPx / DestructibleTerrain.WaterCell;
            air = new byte[cw * ch]; stopped = new bool[cw + Mathf.CeilToInt(ch * Slant) + 2]; sunPx = new Color32[cw * ch];
            sunTex = new Texture2D(cw, ch, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            sunTex.SetPixels32(sunPx); sunTex.Apply(false);
            sunMat = new Material(Resources.Load<Shader>("Luz/Sol")) { hideFlags = HideFlags.DontSave };
            sunMat.SetTexture("_Rayos", sunTex); sunMat.SetFloat("_Slant", Slant);
            sunView = new GameObject("Sol por los agujeros").AddComponent<SpriteRenderer>(); sunView.transform.SetParent(transform, false);
            sunView.sprite = WaterLook.Quad(); sunView.sharedMaterial = sunMat; sunView.sortingOrder = 64;
            var size = land.WorldSize;
            sunView.transform.position = new Vector3(ox + size.x * 0.5f, oy + size.y * 0.5f, 0f); sunView.transform.localScale = new Vector3(size.x, size.y, 1f);
            sunMat.SetVector("_Map", new Vector4(ox, oy, size.x, size.y)); sunView.enabled = false;
            sunDirty = true; sunRow = -1;
        }
        private void ClearSun()
        {
            if (sunView != null) Destroy(sunView.gameObject); if (sunTex != null) Destroy(sunTex); if (sunMat != null) Destroy(sunMat);
            sunView = null; sunTex = null; sunMat = null; air = null; pools.Clear(); SunCells = 0;
        }

        private void SunTick()
        {
            if (sunView == null) return;
            // Color e intensidad: de día dorado, al anochecer naranja y de noche un hilo de luna
            float power = GameLights.Level >= 2 ? 0f : SkyLife.SunPower * (1f - Storm.Level); var tint = SkyLife.SunTint;
            sunMat.SetColor("_Color", tint); sunMat.SetFloat("_Power", power);
            sunView.enabled = power > 0.02f && SunCells > 0;
            if (sunView.enabled) foreach (var (p, k) in pools) GameLights.Add(p, 2.6f, tint, 0.55f * k * power);
            if (shadeDue) { shadeDue = false; Shade(); return; }   // en su propio fotograma
            if (sunRow < 0) { if (!sunDirty || Time.time < nextSun) return; sunDirty = false; nextSun = Time.time + 0.35f; sunRow = ch - 1; System.Array.Clear(stopped, 0, stopped.Length); }
            int until = Mathf.Max(-1, sunRow - 18);
            for (int y = sunRow; y > until; y--)
            {
                int shift = Mathf.RoundToInt((ch - 1 - y) * Slant);
                for (int x = 0; x < cw; x++)
                {
                    // El rayo baja hacia la derecha: viene de arriba a la izquierda
                    int ray = x - shift + (stopped.Length - cw); bool earth = land.BlocksWater(x, y);
                    bool free = ray < 0 || !stopped[ray];
                    air[y * cw + x] = earth ? (byte)0 : free ? (byte)2 : (byte)1;
                    if (earth && ray >= 0) stopped[ray] = true;
                }
            }
            sunRow = until;
            if (sunRow < 0) shadeDue = true;
        }

        private void Shade()
        {
            pools.Clear(); int lit = 0; const int R = 16;
            var inside = new int[cw]; for (int x = 0; x < cw; x++) inside[x] = TerrainCaveBackdrop.InsideUpTo(x * 4 + 2);
            for (int y = 0; y < ch; y++)
            {
                int dark = 0, row = y * cw;
                for (int x = 0; x < Mathf.Min(R, cw); x++) if (air[row + x] == 1) dark++;
                for (int x = 0; x < cw; x++)
                {
                    if (x + R < cw && air[row + x + R] == 1) dark++;
                    if (x - R - 1 >= 0 && air[row + x - R - 1] == 1) dark--;
                    // Solo se nota la luz si al lado hay sombra
                    // y solo bajo tierra: a cielo abierto, junto a un acantilado, no pinta nada
                    float k = air[row + x] == 2 && y * 4 < inside[x] ? Mathf.Clamp01((dark - 3) / 9f) : 0f;
                    // El último trozo antes del suelo se apaga un pelo
                    sunPx[row + x] = new Color32((byte)(k * 255f), (byte)(air[row + x] == 0 ? 255 : 0), 0, 255);
                    if (k > 0.4f) lit++;
                    if (k > 0.55f && y > 0 && air[row - cw + x] == 0 && pools.Count < 10)
                    {
                        var p = World((x + 0.5f) * 4f, (y + 1f) * 4f); bool near = false;
                        foreach (var q in pools) if ((q.p - p).sqrMagnitude < 2.2f) { near = true; break; }
                        if (!near) pools.Add((p, k));
                    }
                }
            }
            // Bordes suaves: media de tres a lo ancho
            for (int y = 0; y < ch; y++) { byte prev = 0; for (int x = 0; x < cw; x++) { int i = y * cw + x; byte me = sunPx[i].r, next = x + 1 < cw ? sunPx[i + 1].r : (byte)0; sunPx[i].r = (byte)((prev + me * 2 + next) / 4); prev = me; } }
            SunCells = lit; sunTex.SetPixels32(sunPx); sunTex.Apply(false);
        }
    }
}
