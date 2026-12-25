using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — Cómo quedan las ratas después de un desastre: planas, hechas una bola de nieve o con pañuelo contra la arena. Solo dibujo.</summary>
    public partial class RatAppearance
    {
        /// <summary>Pruebas.</summary>
        public static int TestFlat, TestBalls, TestBandanas;
        private SpriteRenderer ball28, scarf28; private float flatFrom = -9f, flatLen = 1f, ballFrom = -9f, ballLen = 1f, ballTurn; private bool unflat = true, scarfWas;

        public void Flatten(float seconds) { flatFrom = Time.time; flatLen = seconds; unflat = false; TestFlat++; }
        public void SnowBall(float seconds) { ballFrom = Time.time; ballLen = seconds; ballTurn = 0f; TestBalls++; RatVoice.Say(movement, RatVoice.Kind.Panic); }
        public void Trashed() { Squash(5f); RatVoice.Say(movement, RatVoice.Kind.Gasp); Sfx.Play(Sfx.Id.Metal, 0.7f, 0.2f); }

        private void DisasterTick(bool alive, float side, Vector2 head)
        {
            float t = Time.time; var tr = sr.transform;
            // Plana como un sello, y de golpe se despega
            float f = t - flatFrom;
            if (alive && f < flatLen) { float k = f < 0.05f ? f / 0.05f : 1f; if (f > flatLen - 0.35f) k = 1f - 0.12f * Mathf.Abs(Mathf.Sin(f * 40f)); var s = tr.localScale; s.y *= Mathf.Lerp(1f, 0.16f, k); s.x *= Mathf.Lerp(1f, 1.65f, k); tr.localScale = s; }
            else if (!unflat) { unflat = true; if (alive) { stretchVel += 8f; Sfx.Play(Sfx.Id.Pop, 0.8f, 0.1f); } }

            // Dentro de la bola
            float b = t - ballFrom; bool balled = alive && b < ballLen;
            if (balled && ball28 == null) ball28 = GadgetArt.New("BolaDeNieve", WeaponArt.SnowBallRat(), sr.sortingOrder + 3);
            if (ball28 != null)
            {
                if (ball28.enabled && !balled && b < ballLen + 1f) Fx.SnowBurst(ball28.transform.position); ball28.enabled = balled;
                if (balled) { ballTurn -= vx * Time.deltaTime * 90f; ball28.sortingOrder = sr.sortingOrder + 3; float z = Mathf.Lerp(0.55f, 1.05f, b / 0.4f) * DrawScale; ball28.transform.SetPositionAndRotation(tr.position + Vector3.up * 0.45f * DrawScale, Quaternion.Euler(0f, 0f, ballTurn)); ball28.transform.localScale = Vector3.one * z; }
            }

            // El pañuelo de la tormenta de arena
            bool sand = alive && MapEventFx.SandOn; if (sand && scarf28 == null) scarf28 = GadgetArt.New("Panuelo", WeaponArt.Bandana(), sr.sortingOrder + 1); if (scarf28 == null) return;
            if (sand != scarfWas) { scarfWas = sand; scarf28.enabled = sand; if (sand) TestBandanas++; } if (!sand) return;
            scarf28.enabled = sr.enabled && !balled; scarf28.sortingOrder = sr.sortingOrder + 1; scarf28.flipX = side < 0f; scarf28.transform.SetPositionAndRotation(head + new Vector2(-side * 0.13f, -0.17f) * DrawScale, tr.rotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 13f) * 3f)); scarf28.transform.localScale = Vector3.one * 0.8f * DrawScale;
        }
        private void DisasterClear() { foreach (var s in new[] { ball28, scarf28 }) if (s != null) Destroy(s.gameObject); }
    }
}
