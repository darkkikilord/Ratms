using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — El topo minero (taladro, linterna y la tierra que se abulta por encima), las minas en paracaídas que se encienden al tocar suelo y la cola de la bola de fuego. Solo dibujo.</summary>
    public partial class NetworkGadget
    {
        /// <summary>Pruebas.</summary>
        public static int MineChutes, MineLights, MoleHeaves;
        private SpriteRenderer chute28; private float next28, chuteGone = -1f, chuteOpen = -1f, litUntil28 = -9f, scorchX = float.NaN, nextWarn; private bool landed28;

        private void Undress28() { if (chute28 != null) Destroy(chute28.gameObject); }
        private static float Floor28(Vector2 p, float max) { for (float d = 0f; d < max; d += 0.08f) if (DestructibleTerrain.IsSolidAtWorld(p + Vector2.down * d)) return d; return max; }

        // ---- la mina ----
        /// <summary>(Servidor) Baja en paracaídas: despacio los primeros <paramref name="seconds"/> segundos; luego pesa como siempre.</summary>
        public void ServerFloat(float seconds) { if (rb == null) return; rb.linearDamping = 3.1f; Invoke(nameof(Heavy28), seconds); }
        private void Heavy28() { if (rb != null) rb.linearDamping = 1.5f; }
        /// <summary>¿Tiene la luz encendida por acabar de posarse?</summary>
        private bool JustLanded => Time.time < litUntil28;
        private void MineAir(Vector2 p, Vector3 d, bool rest)
        {
            float t = Time.time, dt = Time.deltaTime; if (rest && !landed28) { landed28 = true; litUntil28 = t + 0.7f; MineLights++; Sfx.PlayPitched(Sfx.Id.Beep, 0.6f, 1.5f); GameLights.Flash(p + Vector2.up * 0.15f, 2.6f, 0.5f, new Color(1f, 0.25f, 0.15f), 2f); if (chute28 != null) chuteGone = t; }
            if (chute28 == null)
            {
                if (landed28 || chuteOpen >= 0f || t - spawnTime > 1.2f || dt <= 0f || d.y / dt > -0.6f || Floor28(p, 1.3f) < 1.3f) return;   // la de mano no lleva
                chuteOpen = t; MineChutes++; chute28 = GadgetArt.New("ParacaMina", WeaponArt.MineChute(), art.sortingOrder - 1); Sfx.PlayPitched(Sfx.Id.Swish, 0.4f, 1.3f);
            }
            float open = Mathf.Clamp01((t - chuteOpen) / 0.3f), sway = Mathf.Sin(t * 2.6f + p.x) * 9f;
            if (chuteGone < 0f) { chute28.transform.SetPositionAndRotation(art.transform.position + Vector3.up * 0.22f, Quaternion.Euler(0f, 0f, sway)); chute28.transform.localScale = new Vector3(0.75f * Mathf.Lerp(0.25f, 1f, open), 0.75f * (1f + 0.25f * (1f - open)), 1f); art.transform.rotation = Quaternion.Euler(0f, 0f, sway * 0.6f); return; }
            float g = (t - chuteGone) / 0.8f; if (g >= 1f) { Destroy(chute28.gameObject); chuteOpen = 0f; chuteGone = -1f; return; }   // se desinfla y se va con el viento
            art.transform.rotation = Quaternion.identity; float w = NetworkTurnManager.WindAcceleration >= 0f ? 1f : -1f; chute28.transform.SetPositionAndRotation((Vector3)p + new Vector3(w * g * 0.8f, 0.2f - 0.1f * g, 0f), Quaternion.Euler(0f, 0f, -w * 75f * Mathf.Sqrt(g))); chute28.transform.localScale = new Vector3(0.75f, 0.75f * (1f - 0.6f * g), 1f); chute28.color = new Color(1f, 1f, 1f, 1f - g * g);
        }

        // ---- el topo ----
        private void DrawMole(Vector3 d)
        {
            float t = Time.time; Vector2 p = art.transform.position; if (Mathf.Abs(d.x) > 0.0005f) art.flipX = d.x < 0f; float side = art.flipX ? -1f : 1f; art.sprite = WeaponArt.MoleDigger((int)(t * 24f));
            art.transform.localRotation = Quaternion.Euler(0f, 0f, side * (-30f + Mathf.Sin(t * 47f) * 2.5f)); art.transform.localPosition = new Vector3(Mathf.Sin(t * 83f) * 0.012f, Mathf.Sin(t * 61f) * 0.012f, 0f);
            Vector2 ahead = (Vector2)(Quaternion.Euler(0f, 0f, side * -30f) * new Vector2(side, 0f)); GameLights.Add(p + ahead * 0.9f, 2.6f, new Color(1f, 0.92f, 0.6f), 1.8f); GameLights.Add(p, 1.2f, new Color(1f, 0.88f, 0.6f), 0.9f);
            if (t < next28) return; next28 = t + 0.07f; Vector2 tip = p + ahead * 0.55f; Fx.DrillChips(tip, DestructibleTerrain.TrySampleColorAround(tip + ahead * 0.2f, 0.5f, out var c) ? (Color)c : new Color(0.49f, 0.31f, 0.2f)); Sfx.PlayPitched(Sfx.Id.Dig, 0.3f, Random.Range(1.1f, 1.5f));
            // Arriba, la tierra se mueve
            Vector2 q = p + Vector2.up * 0.5f; bool roof = false; float top = 0f; for (float y = 0f; y < 9f; y += 0.1f) { bool solid = DestructibleTerrain.IsSolidAtWorld(q + Vector2.up * y); if (solid) roof = true; else if (roof) { top = q.y + y; break; } }
            if (!roof || top == 0f) return; MoleHeaves++; var at = new Vector2(p.x + Random.Range(-0.35f, 0.35f), top); Fx.QuakeHeave(at, side); CameraFollow.Instance?.Shake(0.05f, 0.1f);
            if (t < nextWarn) return; nextWarn = t + 0.5f;
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.Health != null && !m.Health.IsDead.Value && Mathf.Abs(m.Health.BodyCenter.x - p.x) < 1.6f && m.Health.BodyCenter.y > p.y + 0.4f && m.Health.BodyCenter.y - top < 1.4f && m.TryGetComponent<RatAppearance>(out var o)) { o.MakeFace(RatAppearance.Face.Panic, 0.8f); o.Squash(1.2f); }
        }

        // ---- la bola de fuego ----
        private void DrawFireball(Vector3 d)
        {
            float t = Time.time; Vector2 p = art.transform.position, back = d.sqrMagnitude > 1e-8f ? -(Vector2)d.normalized : Vector2.zero; art.transform.localScale = Vector3.one * (1.15f + 0.12f * Mathf.Sin(t * 37f)); GameLights.Add(p, 4f, GameLights.Fire, 2f);
            if (t >= next28) { next28 = t + 0.02f; Fx.DragonTail(p, back); }
            if (!float.IsNaN(scorchX) && Mathf.Abs(p.x - scorchX) < 0.42f) return; scorchX = p.x; float f = Floor28(p, 1.7f); if (f < 1.7f && f > 0.05f) Fx.ScorchFlame(p + Vector2.down * f);
        }
    }
}
