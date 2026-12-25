using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.27 — Lo que llevan encima: el chaleco de la kamikaze, el martillo neumático, el sudor de la ola de calor y el humo de la lluvia ácida. Solo dibujo.</summary>
    public partial class RatAppearance
    {
        /// <summary>Pruebas.</summary>
        public static int TestVests, TestHammers, TestSweat, TestFumes, TestDry;
        private SpriteRenderer vest27, hammer27, tongue27; private WeaponGrip.Rig hammerRig; private bool vestWas, blinkWas, hammerWas, exposed, shelterKnown; private float nextVestFuse, nextScare, nextChip, nextRattle27, nextDrip, nextLook, nextFume, nextGrimace;

        private void ShowTick(float dt)
        {
            bool alive = health != null && !health.IsDead.Value && movement.gameObject.activeInHierarchy; float side = movement.FacingRight ? 1f : -1f; Vector2 feet = sr.transform.position, head = feet + new Vector2(side * 0.28f, 0.72f) * DrawScale;
            VestTick(alive && arms26 != null && arms26.KamikazeRun, side); HammerTick(alive && arms26 != null && arms26.HoldsDrill, side);
            HeatTick(alive && WeatherFx.Current == Weather.Calor && !movement.DropInside, side, head); AcidTick(alive && WeatherFx.Current == Weather.Acido && !movement.DropInside, head); Show28Tick(alive, side, head);
        }
        private void ShowClear()
        {
            foreach (var s in new[] { vest27, hammer27, tongue27 }) if (s != null) Destroy(s.gameObject); WeaponGrip.Clear(hammerRig); Show28Clear();
        }

        // ---- la kamikaze ----
        private void VestTick(bool on, float side)
        {
            if (on && vest27 == null) vest27 = GadgetArt.New("ChalecoKamikaze", GadgetArt.Vest(), sr.sortingOrder + 1);
            if (vest27 == null) return; if (on != vestWas) { vestWas = on; vest27.enabled = on; if (on) TestVests++; } if (!on) return;
            float t = Time.time, k = arms26.KamikazeK, period = Mathf.Lerp(0.44f, 0.08f, k); bool lit = Mathf.Repeat(t, period) < period * 0.5f; var tr = sr.transform;
            tr.rotation = Quaternion.Euler(0f, 0f, -side * 13f + Mathf.Sin(t * 26f) * 4f) * tr.rotation;
            vest27.sortingOrder = sr.sortingOrder + 1; vest27.flipX = side < 0f; vest27.transform.SetPositionAndRotation((Vector2)tr.position + (Vector2)(tr.rotation * new Vector3(-side * 0.06f, 0.3f, 0f)) * DrawScale, tr.rotation); vest27.transform.localScale = Vector3.one * (0.5f * DrawScale * (lit ? 1.08f : 1f)); vest27.color = lit ? new Color(1f, 0.5f, 0.4f) : Color.white;
            Vector2 at = vest27.transform.position; if (lit) GameLights.Add(at, 2.6f + 1.6f * k, new Color(1f, 0.22f, 0.12f), 1.5f + k);
            if (lit && !blinkWas) Sfx.PlayPitched(Sfx.Id.Beep, 0.45f, 1f + 0.9f * k); blinkWas = lit;
            if (t >= nextVestFuse) { nextVestFuse = t + 0.03f; Fx.FuseSpark(at + new Vector2(-side * 0.1f, 0.15f) * DrawScale); if (Mathf.Abs(vx) > 0.6f) Fx.RunDust(new Vector2(tr.position.x, tr.position.y), side); }
            if (t < nextScare) return; nextScare = t + 0.4f; MakeFace(Face.Panic, 0.6f);
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m != movement && Vector2.Distance(m.transform.position, tr.position) < 5.5f && m.TryGetComponent<RatAppearance>(out var o)) o.MakeFace(Face.Panic, 0.7f);
        }

        // ---- el martillo neumático ----
        private void HammerTick(bool on, float side)
        {
            if (on && hammer27 == null) hammer27 = GadgetArt.New("Martillo", GadgetArt.Hammer(), 60);
            if (hammer27 == null) return; if (on != hammerWas) { hammerWas = on; hammer27.enabled = on; if (on) TestHammers++; else WeaponGrip.Hide(hammerRig, this); } if (!on) return;
            bool go = arms26.Drilling; float t = Time.time; var tr = sr.transform; Vector2 shake = go ? new Vector2(Mathf.Sin(t * 121f) * 0.03f, Mathf.Abs(Mathf.Sin(t * 74f)) * 0.075f) : Vector2.up * (0.012f * Mathf.Sin(t * 2.4f));
            Vector2 grip = (Vector2)tr.position + new Vector2(side * 0.36f, 0.8f) * DrawScale + shake; float size = 0.68f * DrawScale; hammer27.transform.SetPositionAndRotation(grip, Quaternion.Euler(0f, 0f, go ? Mathf.Sin(t * 97f) * 2.5f : -side * 5f)); hammer27.transform.localScale = Vector3.one * size;
            WeaponGrip.Reach(ref hammerRig, this, grip + new Vector2(side * 0.34f, 0f) * size, grip + new Vector2(-side * 0.34f, 0f) * size);
            if (!go) return;
            tr.position += new Vector3(Mathf.Sin(t * 133f) * 0.028f, Mathf.Abs(Mathf.Sin(t * 74f)) * 0.035f, 0f); tr.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 88f) * 3.5f) * tr.rotation;
            Vector2 tip = grip + Vector2.down * (GadgetArt.HammerTip * size);
            if (t >= nextChip) { nextChip = t + 0.022f; Fx.DrillChips(tip, DestructibleTerrain.TrySampleColorAround(tip + Vector2.down * 0.3f, 0.6f, out var c) ? (Color)c : new Color(0.49f, 0.31f, 0.2f)); }
            if (t >= nextRattle27) { nextRattle27 = t + 0.055f; Sfx.PlayPitched(Sfx.Id.Wood, 0.34f, Random.Range(0.5f, 0.64f)); Sfx.PlayPitched(Sfx.Id.Metal, 0.12f, Random.Range(1.1f, 1.3f)); CameraFollow.Instance?.Shake(0.07f, 0.1f); MakeFace(Face.Shock, 0.3f); }
        }

        // ---- la ola de calor ----
        private void HeatTick(bool on, float side, Vector2 head)
        {
            float t = Time.time; bool pant = on && move == Move.None && roll == Roll.None && Mathf.Abs(vx) < 0.4f && Mathf.Abs(vy) < 0.6f && !vestWas && Mathf.Repeat(t * 0.16f + movement.NetworkObjectId * 0.37f, 1f) < 0.7f;
            if (pant && tongue27 == null) tongue27 = GadgetArt.New("Lengua", GadgetArt.Tongue(), sr.sortingOrder + 1); if (tongue27 != null && tongue27.enabled != pant) tongue27.enabled = pant;
            if (!on) return; if (Time.time >= flashUntil && sr.color.a > 0.9f) sr.color *= new Color(1f, 0.87f, 0.8f);
            if (pant)
            {
                float p = Mathf.Sin(t * 13f); var tr = sr.transform; var s = tr.localScale; s.y *= 1f + 0.018f * p; tr.localScale = s; tongue27.sortingOrder = sr.sortingOrder + 1; tongue27.flipX = side < 0f;
                tongue27.transform.SetPositionAndRotation(head + new Vector2(side * 0.13f, -0.17f) * DrawScale, Quaternion.Euler(0f, 0f, side * (14f + 9f * p))); tongue27.transform.localScale = new Vector3(0.8f, 0.8f + 0.16f * p, 1f) * DrawScale;
            }
            if (t >= nextDrip) { nextDrip = t + Random.Range(0.25f, 0.7f); TestSweat++; Fx.Sweat(head + new Vector2(Random.Range(-0.3f, 0.1f), Random.Range(0f, 0.16f)) * DrawScale, Random.value < 0.5f ? -1f : 1f); }
        }

        // ---- la lluvia ácida ----
        /// <summary>¿Tiene algo encima que pare la lluvia? (lo mismo que mira el servidor para quemarla)</summary>
        private static bool Sheltered(Vector2 p)
        {
            var land = DestructibleTerrain.First; if (land == null) return false; float top = land.transform.position.y + land.WorldSize.y; for (float y = p.y + 0.55f; y < top; y += 0.2f) if (DestructibleTerrain.IsSolidAtWorld(new Vector2(p.x, y))) return true; return false;
        }
        private void AcidTick(bool on, Vector2 head)
        {
            if (!on) { shelterKnown = false; return; } float t = Time.time;
            if (t >= nextLook) { nextLook = t + 0.4f; bool open = !Sheltered(health.BodyCenter); if (!shelterKnown || open != exposed) { nextGrimace = 0f; if (!open) { TestDry++; MakeFace(Face.Grin, 1.8f); } } exposed = open; shelterKnown = true; }
            if (!exposed) return; if (Time.time >= flashUntil && sr.color.a > 0.9f) sr.color *= Color.Lerp(Color.white, new Color(0.84f, 1f, 0.6f), 0.6f + 0.4f * Mathf.Sin(t * 3.7f));
            if (t >= nextFume) { nextFume = t + Random.Range(0.08f, 0.2f); TestFumes++; Fx.AcidHiss(head + new Vector2(Random.Range(-0.5f, 0.12f), Random.Range(-0.1f, 0.14f)) * DrawScale, 1.5f); }
            if (t >= nextGrimace) { nextGrimace = t + Random.Range(2.2f, 4f); MakeFace(Random.value < 0.5f ? Face.Panic : Face.Angry, 1.1f); }
        }
    }
}
