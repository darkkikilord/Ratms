using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.27 — La paloma que suelta la bomba y se larga, el obús que se ve venir (flecha arriba y sombra abajo), la
    ///  manada de ratas distintas y el queso que se pone santo. El daño y el empujón son los de siempre.
    /// </summary>
    public partial class NetworkGadget
    {
        /// <summary>Pruebas.</summary>
        public static int BirdDrops, BirdCrashes, ShadeFrames, SkyFrames, HerdPuffs, Tramples;

        // ================================================================= la paloma (servidor)
        private bool birdPlanned, birdBombs; private Vector2 birdAt; private float birdLeft = -1f, birdExit = 1f;

        /// <summary>Vuela hasta encima del blanco, suelta la bomba y se va. Si no hay sitio por encima (cuevas), se estampa ella, como antes.</summary>
        private void PigeonTick()
        {
            if (birdLeft > 0f)
            {
                rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, new Vector2(birdExit * 5.4f, 3.8f), 1f - Mathf.Exp(-3f * Time.fixedDeltaTime));
                if (Time.time - birdLeft > 2.4f) Despawn(); return;
            }
            if (!birdPlanned)
            {
                birdPlanned = true; float h = 0f; while (h < 2.6f && !DestructibleTerrain.IsSolidAtWorld(target + Vector2.up * (h + 0.7f))) h += 0.1f;
                birdBombs = h > 1f; birdAt = birdBombs ? target + Vector2.up * h : target;
            }
            Vector2 to = birdAt - rb.position;
            if (birdBombs ? Mathf.Abs(to.x) < 0.22f && Mathf.Abs(to.y) < 0.7f : to.magnitude < 0.45f)
            {
                if (!birdBombs) { BirdCrashes++; Explode(rb.position, 2.2f, 40, 9f); return; }
                BirdDrops++; birdLeft = Time.time; birdExit = rb.linearVelocity.x < 0f ? -1f : 1f; foreach (var c in myCols) if (c != null) c.isTrigger = true;
                DropBirdBomb(new Vector2(birdAt.x, rb.position.y - 0.42f)); BirdDropClientRpc(); return;
            }
            FlyToward(birdAt);
        }
        private void DropBirdBomb(Vector2 at)
        {
            if (gadgetPrefab == null) return; var go = Instantiate(gadgetPrefab, at, Quaternion.identity); var g = go.GetComponent<NetworkGadget>(); var no = go.GetComponent<NetworkObject>(); if (g == null || no == null) { Destroy(go); return; }
            g.Prepare(Kind.BirdBomb, ownerRat, gadgetPrefab, target); no.Spawn(destroyWithScene: true); g.ServerInit(Vector2.down * 2.5f);
        }
        [ClientRpc]
        private void BirdDropClientRpc()
        {
            birdGone = true; if (birdLoad != null) birdLoad.enabled = false; Sfx.Play(Sfx.Id.Coo, 1f, 0.05f); Sfx.Play(Sfx.Id.Whistle, 0.35f, 0.05f); Fx.Plumes(transform.position, 7, 1.6f);
            WorldDamagePopup.SpawnImpact((Vector2)transform.position + Vector2.up * 0.9f, Ratms.UI.Loc.T("Currú."), new Color(0.93f, 0.95f, 1f));
        }

        // ================================================================= lo que se ve
        private SpriteRenderer birdLoad, shade, skyArrow; private HolyShow holy; private bool birdGone, whistled; private Vector2 lastAt, estVel; private float nextFx27, herdSize = 1f; private Collider2D herdBox;
        private static float nextRumble;

        private void Dress27()
        {
            switch (Type)
            {
                case Kind.Pigeon: birdLoad = Part("Bomba", GadgetArt.BirdBomb(), -1); birdLoad.transform.localPosition = new Vector3(0f, -0.5f, 0f); break;
                case Kind.MortarShell: shade = GadgetArt.New("Sombra", GadgetArt.Shade(), 4, lit: false); shade.enabled = false; skyArrow = GadgetArt.New("PorArriba", GadgetArt.SkyArrow(), 902, lit: false); skyArrow.enabled = false; lastAt = transform.position; break;
            }
        }
        private void Undress27() { foreach (var p in new[] { birdLoad, shade, skyArrow }) if (p != null) Destroy(p.gameObject); }

        /// <summary>Cada rata de la manada, de su tamaño: de canija a mostrenca.</summary>
        private float HerdSize() => herdSize = 0.95f + 0.6f * Mathf.Repeat(NetworkObjectId * 0.61803f, 1f);

        private void Draw27(Vector3 d)
        {
            float t = Time.time; Vector2 p = transform.position;
            switch (Type)
            {
                case Kind.Pigeon:
                    art.sprite = GadgetArt.FatPigeon(birdGone ? (int)(animT * 16f) : (int)(animT * 10f)); if (birdLoad != null) birdLoad.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 6f) * 9f);
                    if (t >= nextFx27) { nextFx27 = t + 0.24f; Fx.Plumes(p, 1, 0.5f); if (Random.value < 0.25f) Sfx.PlayPitched(Sfx.Id.Swish, 0.12f, 1.6f); }
                    break;
                case Kind.MortarShell: DrawShell(p); break;
                case Kind.StampedeRat:
                {
                    float dir = art.flipX ? -1f : 1f; Vector3 ls = transform.lossyScale; float sx = Mathf.Max(0.0001f, Mathf.Abs(ls.x)), sy = Mathf.Max(0.0001f, Mathf.Abs(ls.y)); art.transform.localScale = new Vector3(herdSize / sx, herdSize / sy * (1f + 0.1f * Mathf.Sin(animT * 21f)), 1f);
                    if (herdBox == null) herdBox = GetComponent<Collider2D>(); float down = herdBox != null && herdBox.enabled ? herdBox.bounds.min.y - p.y : -0.25f; art.transform.localPosition = new Vector3(0f, down / sy, 0f);   // los pies, en el suelo
                    if (Mathf.Abs(d.x) > 0.0005f && t >= nextFx27)
                    {
                        nextFx27 = t + 0.055f; HerdPuffs++; Vector2 feet = p + Vector2.up * down; Fx.HerdDust(feet, dir, DestructibleTerrain.TrySampleColorAround(feet + Vector2.down * 0.2f, 0.4f, out var c) ? c : new Color32(140, 104, 66, 255), herdSize);
                        if (t >= nextRumble) { nextRumble = t + 0.1f; CameraFollow.Instance?.Shake(0.09f, 0.16f); Sfx.PlayPitched(Sfx.Id.Thud, 0.28f, Random.Range(0.7f, 1.1f)); }
                    }
                    break;
                }
                case Kind.HolyCheese:
                    if (holy == null && fuseNet.Value > 0f && t - spawnTime > fuseNet.Value - HolyShow.Seconds) { holy = HolyShow.Begin(this, art); art.enabled = false; }
                    break;
            }
        }

        private void DrawShell(Vector2 p)
        {
            float dt = Time.deltaTime; if (dt > 0f) estVel = Vector2.Lerp(estVel, (p - lastAt) / dt, 1f - Mathf.Exp(-18f * dt)); lastAt = p;
            if (Time.time >= nextFx27) { nextFx27 = Time.time + 0.025f; Fx.ShellTrail(p - estVel.normalized * 0.4f); }
            // dónde va a caer (sin viento: al mortero no le afecta)
            Vector2 a = p, v = estVel; float g = Physics2D.gravity.y, left = 0f; bool lands = false; const float Step = 0.04f;
            if (Time.time - spawnTime > 0.12f) for (; left < 5f && !lands; left += Step) { v.y += g * Step; a += v * Step; lands = DestructibleTerrain.IsSolidAtWorld(a); }
            shade.enabled = lands; if (lands) { ShadeFrames++; float k = 1f - Mathf.Clamp01(left / 1.8f); shade.transform.position = new Vector3(a.x, a.y + 0.05f, 0f); shade.transform.localScale = new Vector3(Mathf.Lerp(0.6f, 2.5f, k), Mathf.Lerp(0.8f, 1.4f, k), 1f); shade.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.2f, 0.85f, k)); }
            if (!whistled && estVel.y < -1.5f) { whistled = true; Sfx.Play(Sfx.Id.Whistle, 0.6f, 0.05f); }
            var cam = Camera.main; float top = cam != null ? cam.transform.position.y + cam.orthographicSize : 999f; bool above = p.y > top + 0.2f; skyArrow.enabled = above;
            if (above) { SkyFrames++; float s = cam.orthographicSize / 7f; skyArrow.transform.position = new Vector3(p.x, top - 0.25f * s - 0.12f * s * Mathf.Abs(Mathf.Sin(Time.time * 7f)), 0f); skyArrow.transform.localScale = Vector3.one * (s * 1.3f); }
        }

        /// <summary>El pisotón: la pisada se queda hecha un sello.</summary>
        private void TrampleLook(Vector2 at, int dir)
        {
            Tramples++; Fx.Impact(at, 0.8f); if (Fx.GoreOn) Fx.Blood(at, new Vector2(dir * 0.7f, 0.7f), 5f);
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.Health != null && Vector2.Distance(m.Health.BodyCenter, at) < 0.3f && m.TryGetComponent<RatAppearance>(out var look)) { look.Squash(6f); look.MakeFace(RatAppearance.Face.Dizzy, 1.2f); }
        }
    }

    /// <summary>El momento santo: se nubla, bajan los rayos, el queso sube con su aureola, suena el coro... y desastre.</summary>
    public class HolyShow : MonoBehaviour
    {
        public const float Seconds = 2.3f; public static int Shows;
        private NetworkGadget cheese; private SpriteRenderer dark, body, halo; private readonly SpriteRenderer[] rays = new SpriteRenderer[7]; private float from, gone = -1f, nextMote, nextCloud, k0; private Vector2 at; private int clouds;
        private static Sprite dot;

        public static HolyShow Begin(NetworkGadget g, SpriteRenderer art)
        {
            Shows++; var h = new GameObject("QuesoSanto").AddComponent<HolyShow>(); h.cheese = g; h.from = Time.time; h.at = g.transform.position;
            if (dot == null) { var tx = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave }; tx.SetPixel(0, 0, Color.white); tx.Apply(); dot = Sprite.Create(tx, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1f); dot.hideFlags = HideFlags.DontSave; }
            h.dark = GadgetArt.New("Nublado", dot, 4, h.transform, lit: false); h.dark.color = Color.clear;
            for (int i = 0; i < 7; i++) { h.rays[i] = GadgetArt.New("Rayo", GadgetArt.Ray(), 49, h.transform, lit: false); h.rays[i].color = Color.clear; }
            h.body = GadgetArt.New("Queso", GadgetArt.BigCheese(), 62, h.transform, lit: false); h.halo = GadgetArt.New("Aureola", GadgetArt.Halo(), 63, h.transform, lit: false); h.halo.color = Color.clear; return h;
        }

        private void LateUpdate()
        {
            float t = Time.time, k = Mathf.Clamp01((t - from) / 0.7f), up = Mathf.SmoothStep(0f, 1f, (t - from - 0.35f) / 1.4f) * 0.95f; bool live = cheese != null && cheese.IsSpawned;
            if (live) at = cheese.transform.position; else if (gone < 0f) { gone = t; k0 = k; body.enabled = halo.enabled = false; if (t - from > 1f) Fx.CheeseBits(at); }
            float fade = gone < 0f ? k : k0 * (1f - (t - gone) / 0.7f); if (gone > 0f && t - gone > 0.7f || t - from > 8f) { Destroy(gameObject); return; }
            var cam = Camera.main; if (cam != null) { dark.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f); dark.transform.localScale = new Vector3(cam.orthographicSize * cam.aspect * 2.4f, cam.orthographicSize * 2.4f, 1f); }
            dark.color = new Color(0.07f, 0.05f, 0.16f, 0.58f * fade); Vector2 c = at + Vector2.up * up;
            for (int i = 0; i < 7; i++) { rays[i].transform.SetPositionAndRotation(c, Quaternion.Euler(0f, 0f, (i - 3) * 11f + Mathf.Sin(t * 0.9f + i) * 2.5f)); rays[i].transform.localScale = new Vector3(i % 2 == 0 ? 1.1f : 0.7f, 1.7f, 1f); rays[i].color = new Color(1f, 1f, 1f, fade * (gone < 0f ? 0.75f + 0.25f * Mathf.Sin(t * 3f + i * 2f) : 0.6f)); }
            if (gone > 0f) return;
            body.transform.SetPositionAndRotation(c, Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.2f) * 4f)); body.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.15f, k);
            halo.transform.position = c + Vector2.up * (0.78f + 0.03f * Mathf.Sin(t * 4f)); halo.color = new Color(1f, 1f, 1f, Mathf.Clamp01((t - from - 0.5f) * 3f)); GameLights.Add(c, 5.5f, new Color(1f, 0.88f, 0.5f), 1.6f * k);
            if (t >= nextMote) { nextMote = t + 0.035f; float a = Random.value * Mathf.PI * 2f; Fx.HolyMote(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(0.6f, 1.5f)); }
            if (clouds < 14 && t >= nextCloud) { nextCloud = t + 0.045f; clouds++; Fx.HolyCloud(at + new Vector2(Random.Range(-6f, 6f), Random.Range(3.4f, 5f))); }
        }
    }
}
