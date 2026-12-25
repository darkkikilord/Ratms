using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.24 — Los que no se veían: el misil con su estela y su mira que se cierra, la mina medio enterrada que hace
    ///  «clic», el meteorito con cola, la lapa con patas y contador, la abuela con bolso y bastón, la rabiosa echando
    ///  espuma y la rata bomba con chaleco y mecha. Es dibujo, menos el «clic»: quien pisa la mina se queda clavada en el sitio.
    /// </summary>
    public partial class NetworkGadget
    {
        /// <summary>Lo que tarda la mina en reventar después del «clic».</summary>
        public const float ClickSeconds = 0.85f;
        /// <summary>Pruebas.</summary>
        public static int MineClicks; public static float TestLock;

        /// <summary>A dónde va el teledirigido (para la mira, en todos los PCs).</summary>
        private readonly NetworkVariable<Vector2> targetNet = new(Vector2.zero);
        /// <summary>Turnos que le quedan a la lapa del suelo (0 = todavía por el aire).</summary>
        private readonly NetworkVariable<byte> turnsNet = new(0);
        private float clickedAt = -9f, bagAt = -9f, nextFroth, firstDist = -1f; private Vector2 trailLast; private bool trailHas, resting;
        private SpriteRenderer mound, bag, cane, vest, foam; private readonly SpriteRenderer[] rope = new SpriteRenderer[4]; private readonly SpriteRenderer[] corners = new SpriteRenderer[4];
        private ProjectileSkin skinNow;

        // ================================================================= la mina
        /// <summary>(Servidor) Alguien la ha pisado: «clic», y de ahí no se mueve.</summary>
        private void StepOnMine()
        {
            triggerAt = Time.time + ClickSeconds;
            foreach (var h in Alive(null)) if (Vector2.Distance(h.BodyCenter, transform.position) < 0.95f && h.TryGetComponent<NetworkPlayerMovement>(out var m)) m.RootClientRpc(ClickSeconds + 0.1f);
            ClickClientRpc();
        }
        [ClientRpc]
        private void ClickClientRpc()
        {
            clickedAt = Time.time; MineClicks++; Sfx.Play(Sfx.Id.Click, 1f, 0f); Sfx.Play(Sfx.Id.Metal, 0.4f, 0.05f);
            WorldDamagePopup.SpawnImpact((Vector2)transform.position + Vector2.up * 1.3f, "clic", new Color(0.95f, 0.95f, 0.9f));
            CameraFollow.Instance?.FocusOnImpact((Vector2)transform.position + Vector2.up * 0.4f, ClickSeconds + 0.3f);
        }

        // ================================================================= vestir
        private void DressArms(ProjectileSkin skin)
        {
            skinNow = skin; if (art == null) return;
            switch (Type)
            {
                case Kind.Mine: mound = GadgetArt.New("Tierra", GadgetArt.Mound(), art.sortingOrder + 1, transform); mound.enabled = false; break;
                case Kind.GrannyRat: cane = Part("Baston", GadgetArt.Cane(), 1); bag = Part("Bolso", GadgetArt.Bag(), 2); break;
                case Kind.RabidRat: foam = Part("Babas", GadgetArt.Foam(0), 1); break;
                case Kind.RatBomb: vest = Part("Chaleco", GadgetArt.Vest(), 1); for (int i = 0; i < 4; i++) { rope[i] = Part("Mecha", GadgetArt.Rope(), 1); rope[i].drawMode = SpriteDrawMode.Tiled; } break;
                case Kind.Homing:
                    for (int i = 0; i < 4; i++) { corners[i] = GadgetArt.New("Mira", GadgetArt.Corner(), 901, lit: false); corners[i].enabled = false; }
                    break;
            }
        }
        private SpriteRenderer Part(string n, Sprite s, int over) => GadgetArt.New(n, s, art.sortingOrder + over, art.transform);
        private void UndressArms()
        {
            Undress27(); Undress28();
            foreach (var p in new[] { mound, bag, cane, vest, foam, rope[0], rope[1], rope[2], rope[3] }) if (p != null) Destroy(p.gameObject);
            foreach (var c in corners) if (c != null) Destroy(c.gameObject);
        }
        public override void OnDestroy() { UndressArms(); base.OnDestroy(); }

        // ================================================================= cada fotograma
        private void DrawArms(Vector3 d)
        {
            float t = Time.time, dt = Time.deltaTime; Vector2 p = transform.position; float side = art.flipX ? -1f : 1f;
            switch (Type)
            {
                case Kind.Homing:
                {
                    Vector2 back = d.sqrMagnitude > 1e-7f ? -(Vector2)d.normalized : Vector2.down, tail = p + back * 0.55f;
                    Fx.RocketTrail(tail, ref trailLast, ref trailHas); Fx.JetFlame(tail, 0.75f + 0.2f * Mathf.Sin(t * 50f)); GameLights.Add(tail, 2.4f, new Color(1f, 0.55f, 0.2f), 1.2f);
                    if (targetNet.Value == Vector2.zero || corners[0] == null) break;
                    float dist = Vector2.Distance(p, targetNet.Value); if (firstDist < 0f) firstDist = Mathf.Max(1f, dist);
                    float k = 1f - Mathf.Clamp01(dist / firstDist), r = Mathf.Lerp(1.7f, 0.42f, k * k); bool lockOn = k > 0.55f; TestLock = Mathf.Max(TestLock, k);
                    for (int i = 0; i < 4; i++)
                    {
                        var rot = Quaternion.Euler(0f, 0f, 90f * i + (1f - k) * 160f); corners[i].enabled = !lockOn || Mathf.Repeat(t * 9f, 1f) < 0.7f;
                        corners[i].transform.SetPositionAndRotation(targetNet.Value + (Vector2)(rot * new Vector3(-r, r, 0f)), rot); corners[i].color = lockOn ? Color.white : new Color(1f, 1f, 1f, 0.8f);
                    }
                    if (t >= nextSpark) { nextSpark = t + Mathf.Lerp(0.42f, 0.07f, k); Sfx.PlayPitched(Sfx.Id.Beep, 0.22f + 0.2f * k, 0.9f + 0.7f * k); }
                    break;
                }
                case Kind.Meteor:
                    if (!trailHas) { trailHas = true; trailLast = p; }
                    Fx.MeteorTail(trailLast, p); trailLast = p; GameLights.Add(p, 4.2f, new Color(1f, 0.5f, 0.18f), 1.5f); break;
                case Kind.Mine: DrawMine(p, d, dt); break;
                case Kind.GrannyRat:
                {
                    float step = Mathf.Sin(animT * 7f); if (skinNow != null) skinNow.lean = -side * (13f + 4f * step);
                    float hit = (t - bagAt) / 0.42f, a = hit < 1f ? -side * 400f * Mathf.SmoothStep(0f, 1f, hit) : Mathf.Sin(animT * 7f + 0.8f) * 24f;
                    bag.transform.localPosition = new Vector3(side * (hit < 1f ? 0.3f : -0.2f), hit < 1f ? 0.42f : 0.4f, 0f); bag.transform.localRotation = Quaternion.Euler(0f, 0f, a); bag.transform.localScale = Vector3.one * (hit < 1f ? 1f : 0.62f);
                    cane.flipX = side < 0f; cane.transform.localPosition = new Vector3(side * (0.4f + 0.05f * step), -0.02f, 0f); cane.transform.localRotation = Quaternion.Euler(0f, 0f, side * (12f + 12f * step)); cane.transform.localScale = Vector3.one * 0.85f;
                    if (step > 0.9f && t >= nextSpark) { nextSpark = t + 0.5f; Sfx.PlayPitched(Sfx.Id.Tap, 0.3f, 0.8f); }
                    break;
                }
                case Kind.RabidRat:
                    if (skinNow != null) skinNow.lean = -side * 9f + Mathf.Sin(t * 47f) * 5f;
                    foam.sprite = GadgetArt.Foam((int)(t * 7f)); foam.flipX = side < 0f; foam.transform.localPosition = new Vector3(side * 0.33f, 0.6f + 0.015f * Mathf.Sin(t * 31f), 0f);
                    if (t >= nextFroth) { nextFroth = t + 0.035f; Fx.Froth((Vector2)art.transform.position + new Vector2(side * 0.33f, 0.6f), side); }
                    if (t >= nextSpark) { nextSpark = t + 0.11f; Fx.RunDust(p + Vector2.down * 0.2f, side); }
                    break;
                case Kind.RatBomb:
                {
                    float left = fuseNet.Value > 0f ? Mathf.Clamp01(1f - (t - spawnTime) / fuseNet.Value) : 1f, len = (0.06f + 0.5f * left) * 0.25f, sway = Mathf.Sin(animT * 12f) * 5f; Vector3 at = new(-side * 0.1f, 0.5f, 0f); float bend = -side * 8f;
                    vest.transform.localPosition = new Vector3(-side * 0.02f, 0.2f, 0f); vest.transform.localScale = Vector3.one * 0.72f;
                    for (int i = 0; i < 4; i++, bend += side * 30f + sway) { var rot = Quaternion.Euler(0f, 0f, bend); rope[i].size = new Vector2(2f / 32f, len + 0.02f); rope[i].transform.localPosition = at; rope[i].transform.localRotation = rot; at += rot * new Vector3(0f, len, 0f); }   // se arquea y se acorta
                    Vector2 tip = art.transform.TransformPoint(at); GameLights.Add(tip, 1.3f + 0.4f * Mathf.Sin(t * 41f), new Color(1f, 0.75f, 0.3f), 0.9f);
                    if (t >= nextSpark) { nextSpark = t + 0.05f; Fx.Sparks(tip, 2, new Color(1f, 0.85f, 0.35f, 1f), 0.8f, 2.4f); Fx.FuseSmoke(tip); }
                    break;
                }
            }
        }

        private void DrawMine(Vector2 p, Vector3 d, float dt)
        {
            bool clicked = Time.time - clickedAt < 3f, on = Armed.Value && (clicked ? (int)(Time.time * 14f) % 2 == 0 : Mathf.Repeat(Time.time, 1.1f) < 0.22f);
            on |= JustLanded; art.sprite = GadgetArt.Mine(on, clicked); art.color = Color.white; if (on) GameLights.Add(p + Vector2.up * 0.1f, clicked ? 2.2f : 1.1f, new Color(1f, 0.25f, 0.15f), clicked ? 1.4f : 0.7f);
            float down = -1f; for (float y = -0.1f; y < 0.55f; y += 0.03f) if (DestructibleTerrain.IsSolidAtWorld(p + Vector2.down * y)) { down = y; break; }
            bool rest = down > -0.5f && d.sqrMagnitude < 1e-6f;
            if (rest && !resting) { mound.color = DestructibleTerrain.TrySampleColorAround(p + Vector2.down * (down + 0.1f), 0.4f, out var c) ? c : new Color32(120, 86, 52, 255); Fx.LandDust(p + Vector2.down * down, 0.05f); }
            MineAir(p, d, rest); resting = rest; mound.enabled = rest;
            float y0 = rest ? -down : -0.2f; art.transform.position = new Vector3(p.x + (clicked ? Mathf.Sin(Time.time * 90f) * 0.012f : 0f), Mathf.MoveTowards(art.transform.position.y, p.y + y0 - (rest ? 0.02f : 0f), rest ? dt * 1.5f : 99f), 0f);
            mound.transform.position = new Vector3(p.x, p.y + y0 - 0.08f, 0f); mound.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, transform.lossyScale.x), 1f / Mathf.Max(0.01f, transform.lossyScale.y), 1f);
        }

        /// <summary>La lapa, volando o esperando en el suelo.</summary>
        private void DrawLimpet()
        {
            int left = turnsNet.Value; float speed = left == 0 ? 8f : Mathf.Lerp(7f, 2.2f, (left - 1) / 3f);
            art.sprite = GadgetArt.Limpet((int)(Time.time * (left == 0 ? 14f : speed)), Mathf.Repeat(Time.time * speed * 0.5f, 1f) < 0.5f, left);
            if (left > 0 && skinNow != null) { skinNow.TurnsPerSecond(0.0001f); art.transform.localPosition = Vector3.up * (0.02f * Mathf.Sin(Time.time * speed * 3f)); }
        }
    }
}
