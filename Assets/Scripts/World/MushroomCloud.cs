using Ratms.Networking;
using UnityEngine;

namespace Ratms.World
{
    /// <summary>0.99.7 — El hongo de la MOAB: un solo dibujo (<c>Luz/Hongo</c>) detrás del terreno, con sus luces.</summary>
    public sealed class MushroomCloud : MonoBehaviour
    {
        public const float Life = 13f;
        private Vector2 at;
        private float r, born, lean;
        private Material mat;
        /// <summary>Segundos que lleva el último hongo (pruebas; -1 = no hay).</summary>
        public static float Age { get; private set; } = -1f;

        public static void Show(Vector2 at, float r, Color dust)
        {
            var sh = Resources.Load<Shader>("Luz/Hongo");
            if (sh == null || !sh.isSupported) { Debug.LogError("[MOAB] No se puede usar el shader Luz/Hongo"); return; }
            var m = new GameObject("Hongo").AddComponent<MushroomCloud>();
            m.at = at; m.r = r; m.born = Time.time;
            m.mat = new Material(sh) { hideFlags = HideFlags.DontSave };
            m.mat.SetVector("_At", new Vector4(at.x, at.y, r, Life));
            m.mat.SetColor("_Dust", dust);
            var sr = m.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = WaterLook.Quad();
            sr.sharedMaterial = m.mat;
            sr.sortingOrder = -4;   // delante del fondo de las cuevas, detrás de la tierra y de las ratas
            m.transform.position = new Vector3(at.x, at.y + r * 0.85f, 0f);
            m.transform.localScale = new Vector3(r * 7.4f, r * 4.9f, 1f);
            m.Update();
        }

        private void Update()
        {
            float t = Time.time - born;
            Age = t;
            if (t >= Life) { Age = -1f; Destroy(gameObject); return; }
            lean = Mathf.MoveTowards(lean, NetworkTurnManager.WindAcceleration, Time.deltaTime);
            mat.SetFloat("_T", t);
            mat.SetFloat("_Lean", lean);
            var a = GameLights.Level >= 2 ? Color.white : GameLights.Ambient;
            mat.SetVector("_Amb", new Vector4(a.r, a.g, a.b, 1f));
            // Lo que alumbra: la bola, y luego la panza del sombrero hasta que se enfría
            float hot = Mathf.Clamp01(1f - t / 4.2f), up = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 4.2f), 3f);
            if (hot <= 0f) return;
            float flick = 0.9f + 0.1f * Mathf.PerlinNoise(t * 9f, 1f);
            GameLights.Add(at + Vector2.up * r * Mathf.Lerp(0.3f, 1.8f, up), r * 4.5f, GameLights.Fire, 2.6f * hot * flick);
            GameLights.Add(at + Vector2.up * r * 0.3f, r * 3f, GameLights.Fire, 1.8f * hot * hot * flick);
        }

        private void OnDestroy() { if (mat != null) Destroy(mat); }
    }
}
