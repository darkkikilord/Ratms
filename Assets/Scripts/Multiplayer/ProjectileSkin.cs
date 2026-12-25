using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  Viste un proyectil (misil, granada) con su dibujo de <see cref="WeaponArt"/>
    ///  en vez del sprite del prefab. Es solo visual y local: en cada cliente
    ///  el dibujo se orienta según hacia dónde se MUEVE el objeto (el misil
    ///  apunta a su trayectoria, la granada da vueltas), así queda igual de
    ///  suave en el host que en los clientes (que solo reciben la posición).
    /// </summary>
    public class ProjectileSkin : MonoBehaviour
    {
        private Transform art;
        private bool faceVelocity;
        private float spinPerUnit;
        private Vector3 lastPos;
        private float angle;

        public static ProjectileSkin Apply(GameObject host, Sprite sprite, float scale, bool faceVelocity, float spinPerUnit = 0f, int order = 50)
        {
            foreach (var r in host.GetComponentsInChildren<SpriteRenderer>()) r.enabled = false;
            var skin = host.AddComponent<ProjectileSkin>();
            var go = new GameObject("Arte");
            go.transform.SetParent(host.transform, worldPositionStays: false);
            Vector3 ls = host.transform.lossyScale;
            go.transform.localScale = new Vector3(scale / Mathf.Max(0.0001f, Mathf.Abs(ls.x)), scale / Mathf.Max(0.0001f, Mathf.Abs(ls.y)), 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            Ratms.World.GameLights.Light(sr);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            skin.art = go.transform;
            skin.faceVelocity = faceVelocity;
            skin.spinPerUnit = spinPerUnit;
            skin.lastPos = host.transform.position;
            return skin;
        }

        private void LateUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: ProjectileSkin.LateUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (art == null) return;
            Vector3 p = transform.position;
            Vector2 d = p - lastPos;
            lastPos = p;
            if (faceVelocity)
            {
                if (d.sqrMagnitude > 1e-6f)
                    angle = Mathf.LerpAngle(angle, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0.5f);
            }
            else if (turns != 0f) angle += turns * 360f * Time.deltaTime;   // 0.99.22: a su ritmo, para que se le vea girar
            else if (spinPerUnit != 0f)
                angle -= d.x * spinPerUnit;   // rueda hacia donde va
            float q = Time.time - quiverAt;
            art.rotation = Quaternion.Euler(0f, 0f, angle + lean + (q < 1.1f ? Mathf.Sin(q * 70f) * 15f * (1f - q / 1.1f) * (1f - q / 1.1f) : 0f));
        }

        // ---- 0.99.22: flechas y bumeranes que no se pierden ----
        /// <summary>0.99.24: inclinación de más (las que andan).</summary>
        public float lean;
        private float turns, quiverAt = -10f;
        private static Material trailMat;
        public void TurnsPerSecond(float t) => turns = t;
        /// <summary>Se acaba de clavar: tiembla.</summary>
        public void Quiver() => quiverAt = Time.time;
        /// <summary>Estela desde un punto del dibujo.</summary>
        public void Trail(float width, float seconds, Color color, Vector2 from)
        {
            if (trailMat == null) trailMat = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
            var go = new GameObject("Estela"); go.transform.SetParent(art, false); go.transform.localPosition = from;
            var t = go.AddComponent<TrailRenderer>(); t.sharedMaterial = trailMat; t.time = seconds; t.startWidth = width; t.endWidth = 0f; t.minVertexDistance = 0.05f; t.sortingOrder = 49; t.numCapVertices = 1;
            t.startColor = color; t.endColor = new Color(color.r, color.g, color.b, 0f);
        }
    }
}
