using System.Collections.Generic;
using Ratms.Networking;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  1.0 — EL CIELO SE MUEVE (votado por Lucy):
    ///   · SOMBRAS DE NUBES que recorren el mapa y las ratas (lo pintan los shaders con <c>_RatmsNubes</c>);
    ///   · ANOCHECE: en algunas partidas empieza de día y acaba con las farolas encendidas. Lo decide el
    ///     servidor (<see cref="NetworkTurnManager.Dusk"/>) y avanza con el reloj de la partida, igual en todos.
    ///  Es solo ambiente: nunca se pone tan oscuro que no se vea. La «Noche cerrada» del clima es otra cosa.
    /// </summary>
    [DefaultExecutionOrder(390)]   // antes que las luces
    public sealed class SkyLife : MonoBehaviour
    {
        private static SkyLife instance;
        private static readonly int CloudId = Shader.PropertyToID("_RatmsNubes");
        private float drift, power;
        private readonly List<SpriteRenderer> stars = new();
        private readonly List<Lamp> lamps = new();
        private DestructibleTerrain lampsOf;
        private class Lamp { public GameObject go; public SpriteRenderer bulb; public Vector2 foot; public float fall, spin, vy; public bool falling; }

        /// <summary>0 = pleno día, 0,5 = se pone el sol, 1 = noche.</summary>
        public static float Night { get; private set; }
        public static float Clouds => instance != null ? instance.power : 0f;
        public static int LampsLit { get; private set; }
        public static int LampCount => instance != null ? instance.lamps.Count : 0;
        /// <summary>SOLO PRUEBAS: a qué altura del día estamos (-1 = la de verdad).</summary>
        public static float TestNight = -1f;

        private static BiomeType? Biome => BiomeManager.Instance != null && BiomeManager.Instance.Current != null ? BiomeManager.Instance.Current.type : null;
        public static bool CanDusk(BiomeType b) => b is BiomeType.Meadow or BiomeType.Dump or BiomeType.Desert or BiomeType.Arctic;

        /// <summary>Por cuánto se multiplica la luz general.</summary>
        public static Color Light => Night <= 0f ? Color.white
            : Night < 0.5f ? Color.Lerp(Color.white, new Color(1f, 0.70f, 0.50f), Night * 2f)
            : Color.Lerp(new Color(1f, 0.70f, 0.50f), new Color(0.46f, 0.48f, 0.74f), Night * 2f - 1f);
        /// <summary>El tinte del paisaje del fondo (no recibe luz).</summary>
        public static Color Scenery => Night <= 0f ? Color.white
            : Night < 0.5f ? Color.Lerp(Color.white, new Color(1f, 0.74f, 0.60f), Night * 2f)
            : Color.Lerp(new Color(1f, 0.74f, 0.60f), new Color(0.30f, 0.32f, 0.54f), Night * 2f - 1f);

        /// <summary>El color de lo que entra por los agujeros: sol, atardecer o luna (el cementerio y el Ártico siempre son de noche).</summary>
        public static Color SunTint => Biome is BiomeType.Graveyard or BiomeType.Arctic ? new Color(0.55f, 0.68f, 1f) : Night < 0.5f ? Color.Lerp(new Color(1f, 0.88f, 0.55f), new Color(1f, 0.55f, 0.25f), Night * 2f) : Color.Lerp(new Color(1f, 0.55f, 0.25f), new Color(0.45f, 0.58f, 1f), Night * 2f - 1f);
        public static float SunPower
        {
            get
            {
                float w = WeatherFx.Current switch { Weather.Despejado => 1f, Weather.Calor => 1.15f, Weather.Nieve => 0.55f, Weather.Helada => 0.7f, Weather.Niebla => 0.5f, Weather.Noche => 0.3f, _ => 0.25f };
                return w * Mathf.Lerp(1f, 0.45f, Night) * (Biome == BiomeType.Graveyard ? 0.6f : 1f);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("Cielo vivo"); DontDestroyOnLoad(go); instance = go.AddComponent<SkyLife>();
        }

        private void LateUpdate()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: SkyLife");
            var b = Biome; var tm = NetworkTurnManager.Instance;
            bool outdoors = b.HasValue && LivingGround.Outdoors(b.Value) && DestructibleTerrain.First != null;

            // ---- Nubes: van con el viento, y siempre algo aunque no sople ----
            float wind = WindFx.Wind01;
            drift += (0.55f + Mathf.Abs(wind) * 2.4f) * (wind < -0.02f ? -1f : 1f) * Time.deltaTime;
            float want = !outdoors || GameLights.Level >= 2 ? 0f : WeatherFx.Current switch { Weather.Despejado => 0.85f, Weather.Calor => 0.45f, Weather.Nieve => 0.4f, Weather.Helada => 0.5f, _ => 0f };
            want *= (1f - Mathf.Clamp01(Night * 1.6f - 0.4f)) * (1f - Storm.Level);
            power = Mathf.MoveTowards(power, want, Time.deltaTime * 0.4f);
            Shader.SetGlobalVector(CloudId, new Vector4(drift, power, power * (1f - Night), 0.19f));

            // ---- Anochecer ----
            float goal = 0f;
            if (TestNight >= 0f) goal = outdoors ? TestNight : 0f;
            else if (outdoors && tm != null && tm.IsSpawned && tm.Dusk.Value)
            {
                float whole = tm.SuddenDeathAt.Value > 0f ? Mathf.Min(tm.SuddenDeathAt.Value, 600f) : 480f;   // de noche cuando la cosa se pone fea
                goal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.95f, tm.MatchTime.Value / whole));
            }
            Night = outdoors ? (TestNight >= 0f ? goal : Mathf.MoveTowards(Night, goal, Time.deltaTime * 0.25f)) : 0f;
            SceneryBackdrop.SetTint(Scenery * Storm.Sky);
            Stars(outdoors); Lamps(outdoors && (TestNight >= 0f || (tm != null && tm.IsSpawned && tm.Dusk.Value)) && CanDusk(b.Value));
        }

        // ---------------------------------------------------------------- estrellas
        private void Stars(bool on)
        {
            float a = Mathf.Clamp01((Night - 0.55f) / 0.35f); var cam = Camera.main;
            if (!on || a <= 0f || cam == null) { foreach (var s in stars) if (s != null && s.enabled) s.enabled = false; return; }
            while (stars.Count < 70)
            {
                var s = new GameObject("estrella").AddComponent<SpriteRenderer>(); s.transform.SetParent(transform, false);
                s.sprite = SceneryTex.Square; s.sortingOrder = SceneryBackdrop.SkyOrder + 1; stars.Add(s);
            }
            float hh = cam.orthographicSize, hw = hh * cam.aspect; Vector3 c = cam.transform.position;
            for (int i = 0; i < stars.Count; i++)
            {
                float x = Pix.Hash(i, 1, 5) * 2f - 1f, y = Pix.Hash(i, 2, 5) * 1.15f - 0.15f, z = Pix.Hash(i, 3, 5);
                var s = stars[i]; s.enabled = true;
                s.transform.position = new Vector3(c.x + x * hw, c.y + y * hh, 0f);
                float px = hh / 270f * (z > 0.8f ? 2.2f : 1.3f) / Mathf.Max(0.001f, s.sprite.bounds.size.x); s.transform.localScale = new Vector3(px, px, 1f);
                s.color = new Color(1f, 0.97f, 0.86f, a * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.time * (0.6f + z) + i * 1.7f))));
            }
        }

        // ---------------------------------------------------------------- farolas
        private void Lamps(bool on)
        {
            var land = DestructibleTerrain.First;
            if (!on || land == null) { if (lamps.Count > 0) { foreach (var l in lamps) if (l.go != null) Destroy(l.go); lamps.Clear(); } lampsOf = null; LampsLit = 0; return; }
            if (lampsOf != land) { if (LivingGround.Ready(land)) { lampsOf = land; Plant(land); } else return; }
            int lit = 0; float glow = Mathf.Clamp01((Night - 0.38f) / 0.12f);
            for (int i = lamps.Count - 1; i >= 0; i--)
            {
                var l = lamps[i];
                if (!l.falling && !DestructibleTerrain.IsSolidAtWorld(l.foot + Vector2.down * 0.12f)) { l.falling = true; l.spin = Random.Range(-90f, 90f); l.vy = 1.5f; }
                if (l.falling)
                {
                    l.fall += Time.deltaTime; l.vy -= 14f * Time.deltaTime;
                    l.go.transform.position += new Vector3(l.spin * 0.01f, l.vy, 0f) * Time.deltaTime; l.go.transform.Rotate(0f, 0f, l.spin * Time.deltaTime);
                    if (l.fall > 4f) { Destroy(l.go); lamps.RemoveAt(i); continue; }
                }
                // Se encienden una detrás de otra, tartamudeando
                float mine = Mathf.Clamp01(glow * 2.2f - i * 0.22f), k = l.falling ? 0f : mine < 1f && mine > 0f ? (Pix.Hash((int)(Time.time * 16f), i, 9) < mine ? 1f : 0.1f) : mine;
                l.bulb.color = new Color(1f, 0.82f, 0.45f, k * 0.6f);
                if (k > 0.2f) { lit++; GameLights.Add(l.bulb.transform.position, 5.2f, GameLights.Warm, 1.35f * k * Mathf.Clamp01(Night * 1.4f)); }
            }
            LampsLit = lit;
        }

        private void Plant(DestructibleTerrain land)
        {
            float x0 = land.transform.position.x, w = land.WorldSize.x, top = land.transform.position.y + land.WorldSize.y;
            float sea = WaterDeathZone.Current != null ? WaterDeathZone.Current.SurfaceY + 0.8f : -999f;
            for (float x = x0 + 5f; x < x0 + w - 4f; x += 8.5f)
                for (int tries = 0; tries < 12; tries++)
                {
                    float px = x + (tries % 2 == 0 ? 1f : -1f) * tries * 0.3f, y = top;
                    while (y > sea && !DestructibleTerrain.IsSolidAtWorld(new Vector2(px, y))) y -= 0.05f;
                    if (y <= sea) continue;
                    // Llano y con sitio
                    if (!DestructibleTerrain.IsSolidAtWorld(new Vector2(px - 0.35f, y - 0.25f)) || !DestructibleTerrain.IsSolidAtWorld(new Vector2(px + 0.35f, y - 0.25f))
                        || DestructibleTerrain.IsSolidAtWorld(new Vector2(px - 0.5f, y + 0.45f)) || DestructibleTerrain.IsSolidAtWorld(new Vector2(px + 0.5f, y + 0.45f))) continue;
                    var go = new GameObject("Farola"); go.transform.SetParent(transform, false); go.transform.position = new Vector3(px, y - 0.06f, 0f);
                    var post = go.AddComponent<SpriteRenderer>(); post.sprite = PostArt(); post.sortingOrder = -2; GameLights.Light(post);   // detrás de la tierra y de las ratas
                    var bulb = new GameObject("luz").AddComponent<SpriteRenderer>(); bulb.transform.SetParent(go.transform, false); bulb.sprite = Weather050.SoftDot(); bulb.sharedMaterial = GameLights.Glow;
                    bulb.sortingOrder = -1; bulb.transform.localPosition = new Vector3(0f, 58f / 32f, 0f); float s = 0.95f / Mathf.Max(0.01f, bulb.sprite.bounds.size.x); bulb.transform.localScale = new Vector3(s, s, 1f);
                    lamps.Add(new Lamp { go = go, bulb = bulb, foot = new Vector2(px, y) });
                    break;
                }
        }

        private static Sprite postArt;
        private static Sprite PostArt()
        {
            if (postArt != null) return postArt;
            var p = new Pix(20, 70); Color32 ink = Pix.Hex(0x15120f), iron = Pix.Hex(0x3d3a42), hi = Pix.Hex(0x6d6a78), glass = Pix.Hex(0xe8d49a);
            p.Rect(6, 0, 8, 3, ink); p.Rect(7, 0, 6, 5, iron); p.Rect(8, 5, 4, 42, ink); p.Rect(9, 5, 2, 42, iron); p.VLine(9, 5, 46, hi);
            p.Rect(6, 20, 8, 2, ink); p.Rect(4, 46, 12, 2, ink); p.Rect(5, 48, 10, 15, ink); p.Rect(6, 49, 8, 13, glass); p.VLine(9, 49, 61, iron); p.VLine(10, 49, 61, iron);
            p.Poly(ink, 2, 63, 18, 63, 12, 69, 8, 69); p.Rect(5, 64, 9, 1, hi);
            return postArt = SceneryTex.Sprite(p, 32f, new Vector2(0.5f, 0f));
        }
    }
}
