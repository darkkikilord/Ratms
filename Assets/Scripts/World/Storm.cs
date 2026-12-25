using Ratms.Networking;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.99.23 — EL TEMPORAL de la muerte súbita: se oscurece el cielo, llueve de lado, el mar se encrespa y las
    ///  ratas tiemblan. Todo dibujo y sonido: ni el viento ni lo que sube el agua cambian.
    /// </summary>
    public sealed class Storm : MonoBehaviour
    {
        private static Storm instance;
        /// <summary>0 = calma, 1 = todo encima.</summary>
        public static float Level { get; private set; }
        /// <summary>SOLO PRUEBAS: fuerza el temporal (-1 = lo que toque).</summary>
        public static float TestLevel = -1f;
        private RainFx rain; private float nextThunder; private bool on;

        private static bool Outdoors { get { var b = BiomeManager.Instance; return b != null && b.Current != null && LivingGround.Outdoors(b.Current.type); } }
        /// <summary>Por cuánto se multiplica la luz general, y el tinte del paisaje.</summary>
        public static Color Light => Color.Lerp(Color.white, Outdoors ? new Color(0.50f, 0.57f, 0.70f) : new Color(0.72f, 0.76f, 0.86f), Level);
        public static Color Sky => Color.Lerp(Color.white, Outdoors ? new Color(0.40f, 0.46f, 0.58f) : new Color(0.78f, 0.82f, 0.92f), Level);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() { if (instance != null) return; var go = new GameObject("Temporal"); DontDestroyOnLoad(go); instance = go.AddComponent<Storm>(); }

        private void Update()
        {
            var tm = NetworkTurnManager.Instance; bool live = tm != null && tm.IsSpawned && tm.SuddenDeath.Value && !tm.GameEnded.Value;
            float goal = TestLevel >= 0f ? TestLevel : live ? 1f : 0f; if (tm == null) { Level = 0f; goal = 0f; }
            Level = Mathf.MoveTowards(Level, goal, Time.deltaTime * 0.45f);
            bool now = goal > 0.5f;
            if (now && !on)
            {
                nextThunder = Time.time + 3f; Sfx.Play(Sfx.Id.Thunder, 1f, 0.05f); CameraFollow.Instance?.Shake(0.14f, 0.7f); WaterDeathZone.Current?.Slam();
            }
            on = now;
            bool wet = Level > 0.25f && Outdoors && WeatherFx.Current is not (Weather.Lluvia or Weather.Tormenta or Weather.Acido or Weather.Granizo or Weather.Nieve or Weather.Helada);
            if (wet && rain == null) rain = RainFx.Create(transform, new Color(0.72f, 0.82f, 0.95f, 0.5f), true);
            else if (!wet && rain != null) { Destroy(rain.gameObject); rain = null; }
            if (on && Time.time > nextThunder) { nextThunder = Time.time + Random.Range(7f, 14f); Sfx.Play(Sfx.Id.Thunder, Random.Range(0.25f, 0.5f), 0.25f); }   // truenos lejos, sin fogonazos
        }

        /// <summary>¿Le tiembla todo? Las que están cerca del agua, a ratos.</summary>
        public static bool Nervous(Vector2 body, int id)
        {
            if (Level < 0.5f) return false; var sea = WaterDeathZone.Current;
            return sea != null && body.y - sea.SurfaceY < 6f && Mathf.Sin(Time.time * 1.1f + id * 1.7f) > 0.1f;
        }
    }
}
