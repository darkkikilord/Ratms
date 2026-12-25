using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — Racha de viento que se ve (rayita blanca que vuela y se
    ///  desvanece). La usa el VENTILADOR. Solo dibujo, local.
    /// </summary>
    public class WindStreak : MonoBehaviour
    {
        private static Sprite line;
        private SpriteRenderer sr;
        private Vector2 vel;
        private float age, life;

        public static void Spawn(Vector2 at, Vector2 dir)
        {
            if (line == null)
            {
                var t = new Texture2D(8, 1) { filterMode = FilterMode.Point };
                for (int x = 0; x < 8; x++) t.SetPixel(x, 0, new Color(1f, 1f, 1f, x / 7f));
                t.Apply();
                line = Sprite.Create(t, new Rect(0, 0, 8, 1), new Vector2(0.5f, 0.5f), 32f);
            }
            var go = new GameObject("Racha");
            var w = go.AddComponent<WindStreak>();
            w.sr = go.AddComponent<SpriteRenderer>();
            w.sr.sprite = line;
            w.sr.sortingOrder = 250;
            w.sr.color = new Color(1f, 1f, 1f, 0.8f);
            w.vel = dir.normalized * Random.Range(12f, 18f);
            w.life = Random.Range(0.35f, 0.6f);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(Random.Range(3.5f, 8f), Random.Range(1.4f, 2.4f), 1f);
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: WindStreak.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            age += Time.deltaTime;
            if (age >= life) { Destroy(gameObject); return; }
            transform.position += (Vector3)(vel * Time.deltaTime);
            var c = sr.color;
            c.a = 0.8f * (1f - age / life);
            sr.color = c;
        }
    }
}
