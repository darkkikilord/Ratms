using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    public partial class NetworkTurnManager
    {
        /// <summary>Pruebas: aterrizajes y aperturas vistos.</summary>
        public static int CrateLandings, CrateOpenings;

        private void CrateLanded(Item it)
        {
            if (it.chute == null) { if (it.fall > 4f) { it.squashVel -= 5f; Fx.LandDust(it.pos, 0.1f); Sfx.Play(Sfx.Id.Wood, 0.4f, 0.1f); } return; }
            CrateLandings++; it.squashVel = -11f;
            Fx.LandDust(it.pos, 0.3f); Fx.Dust(it.pos + Vector2.up * 0.05f, Vector2.up, 9); Sfx.Play(Sfx.Id.Thud, 0.8f, 0.05f); Sfx.Play(Sfx.Id.Wood, 0.5f, 0.1f); CameraFollow.Instance?.Shake(0.06f, 0.15f);
            LivingGround.Puff(it.pos, Vector2.right, 1.6f, 0.8f);
            it.chute.transform.SetParent(null, true); it.chute.AddComponent<ChuteFold>(); it.chute = null;
        }

        private static void CrateSquash(Item it, float dt)
        {
            if (it.landed && it.squashVel == 0f && Mathf.Abs(it.squash) < 0.001f && (int)((Time.time - it.bornAt) * 10f) % 34 == 33) it.squashVel = 2.6f;   // da un saltito de vez en cuando: «ábreme»
            it.squashVel += -it.squash * 420f * dt; it.squashVel *= Mathf.Exp(-9f * dt); it.squash = Mathf.Clamp(it.squash + it.squashVel * dt, -0.45f, 0.35f);
            if (Mathf.Abs(it.squash) < 0.002f && Mathf.Abs(it.squashVel) < 0.02f) { it.squash = 0f; it.squashVel = 0f; }
            it.view.transform.localScale = new Vector3(1f - it.squash * 0.7f, 1f + it.squash, 1f);
        }

        /// <summary>Se la han llevado, la han volado o se ha ahogado.</summary>
        private void CrateGone(Item it, string popup, Color color)
        {
            bool med = it.kind == ItemKind.HealthCrate;
            if (popup is "¡crash!" or "glub" or "¡TRAMPA!")
            {
                WorldDamagePopup.SpawnImpact(it.pos + Vector2.up * 0.7f, popup, color); Sfx.Play(Sfx.Id.Wood, 0.7f, 0.1f);
                if (popup != "glub") Fx.CrateLid(it.pos + Vector2.up * 0.6f, Random.value < 0.5f ? -1f : 1f, ItemArt.CrateLid(med)); else SeaFloaters.Add(ItemArt.CrateLid(med), it.pos.x, 0f, 0f, 40f);
                return;
            }
            NetworkPlayerMovement who = null; float best = 1.6f;
            foreach (var m in NetworkPlayerMovement.All) { if (m == null || m.Health == null) continue; float d = Vector2.Distance(m.Health.BodyCenter, it.pos + Vector2.up * 0.2f); if (d < best) { best = d; who = m; } }
            var art = new List<Sprite>();
            if (med) art.Add(ItemArt.Cross());
            else if (popup != null && !popup.Contains("PATA") && !popup.Contains("GARFIO"))
            {
                if (IsLegendary(it.content))
                {
                    var pool = new List<WeaponsMenuUI.WeaponId>(LegendaryLoot);
                    for (int i = 0; i < 3 && pool.Count > 0; i++) { int k = (it.content - LegendaryContentBase + i * 7) % pool.Count; art.Add(WeaponsMenuUI.IconOf(pool[k])); pool.RemoveAt(k); }
                }
                else art.Add(WeaponsMenuUI.IconOf(it.content >= ScarceContentBase ? (WeaponsMenuUI.WeaponId)(it.content - ScarceContentBase) : CrateLoot[it.content % CrateLoot.Length].w));
            }
            CrateOpenings++; CrateShow.Play(it.pos, med, IsLegendary(it.content) && !med, art, popup, color, who);
        }
    }

    /// <summary>0.99.23 — La lona se queda sin caja: se arruga, se la lleva el aire y desaparece.</summary>
    public class ChuteFold : MonoBehaviour
    {
        private float t; private SpriteRenderer sr; private float side;
        private void Start() { sr = GetComponent<SpriteRenderer>(); side = Mathf.Abs(NetworkTurnManager.WindAcceleration) > 0.1f ? Mathf.Sign(NetworkTurnManager.WindAcceleration) : Random.value < 0.5f ? -1f : 1f; }
        private void Update()
        {
            t += Time.deltaTime; float k = t / 1.7f; if (k >= 1f) { Destroy(gameObject); return; }
            transform.position += new Vector3(side * (0.6f + 1.6f * k), 0.5f * Mathf.Cos(k * 4f), 0f) * Time.deltaTime;
            transform.rotation = Quaternion.Euler(0f, 0f, -side * 95f * Mathf.SmoothStep(0f, 1f, k * 1.4f));
            transform.localScale = new Vector3(1f - 0.55f * k + 0.08f * Mathf.Sin(t * 17f), 1f - 0.35f * k, 1f);
            sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - k) * 3f));
        }
    }

    /// <summary>
    ///  0.99.23 — ABRIR UNA CAJA: patada, salta la tapa, sale luz y el arma sube despacio con su nombre;
    ///  luego se va a la rata que la ha cogido. Solo dibujo: el arma ya es suya desde el primer momento.
    /// </summary>
    public class CrateShow : MonoBehaviour
    {
        private float t; private bool named, taken; private string text; private Color color; private NetworkPlayerMovement who; private Vector2 at;
        private SpriteRenderer box, beam; private readonly List<SpriteRenderer> icons = new(); private readonly List<float> size = new(); private bool gold;
        private const float Up = 0.45f, Hold = 1.45f, Take = 0.32f;

        public static void Play(Vector2 at, bool med, bool gold, List<Sprite> art, string text, Color color, NetworkPlayerMovement who)
        {
            var s = new GameObject("Caja abierta").AddComponent<CrateShow>(); s.at = at; s.text = text; s.color = color; s.who = who; s.gold = gold; s.transform.position = at;
            s.box = s.New("caja", ItemArt.Crate(med), 45); GameLights.Light(s.box); if (gold) s.box.color = new Color(1f, 0.86f, 0.4f);
            s.beam = s.New("luz", ItemArt.Beam(), 46); s.beam.sharedMaterial = GameLights.Glow; s.beam.transform.localPosition = Vector2.up * 0.6f;
            foreach (var a in art) { if (a == null) continue; var i = s.New("arma", a, 225); s.icons.Add(i); s.size.Add(0.95f / Mathf.Max(0.05f, Mathf.Max(a.bounds.size.x, a.bounds.size.y))); }
            float dir = who != null && who.Health != null ? Mathf.Sign(at.x - who.Health.BodyCenter.x) : 1f; if (dir == 0f) dir = 1f;
            if (who != null) { var look = who.GetComponent<RatAppearance>(); if (look != null) look.Kick(dir); }
            Fx.CrateLid(at + Vector2.up * 0.68f, dir, ItemArt.CrateLid(med)); Sfx.Play(Sfx.Id.Wood, 0.8f, 0.05f); Sfx.Play(Sfx.Id.Pop, 0.5f, 0.05f);
        }
        private SpriteRenderer New(string n, Sprite s, int order) { var g = new GameObject(n); g.transform.SetParent(transform, false); var r = g.AddComponent<SpriteRenderer>(); r.sprite = s; r.sortingOrder = order; return r; }

        private void Update()
        {
            t += Time.deltaTime;
            float kick = Mathf.Exp(-t * 9f) * Mathf.Sin(t * 38f); box.transform.localScale = new Vector3(1f + 0.16f * kick, 1f - 0.2f * kick, 1f);
            float glow = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((Up + Hold - t) / 0.3f); beam.color = new Color(1f, 1f, 1f, glow * (0.8f + 0.2f * Mathf.Sin(t * 13f))); beam.transform.localScale = new Vector3(gold ? 1.3f : 1f, 0.9f + 0.1f * glow, 1f);
            if (glow > 0f) GameLights.Add(at + Vector2.up * 0.9f, 3f, new Color(1f, 0.85f, 0.45f), 1.1f * glow);
            if (!named && t > 0.26f) { named = true; if (!string.IsNullOrEmpty(text)) WorldDamagePopup.SpawnImpact(at + Vector2.up * 2.25f, text, color); Sfx.Play(Sfx.Id.Ding, 0.6f, 0.03f); }
            for (int i = 0; i < icons.Count; i++)
            {
                float slot = i - (icons.Count - 1) * 0.5f, rise = Mathf.Clamp01((t - 0.06f) / Up), back = 1f + 2.2f * Mathf.Pow(rise - 1f, 3f) + 1.2f * Mathf.Pow(rise - 1f, 2f);
                Vector2 p = at + new Vector2(slot * 1.0f * rise, 0.4f + 1.05f * back + 0.05f * Mathf.Sin(t * 4f + i)); float s = size[i] * Mathf.Lerp(0.2f, 1f, rise), a = 1f;
                float go = (t - Up - Hold - i * 0.09f) / Take;
                if (go > 0f && who != null && who.Health != null && !who.Health.IsDead.Value)
                {
                    go = Mathf.Clamp01(go); Vector2 to = who.Health.BodyCenter; p = Vector2.Lerp(p, to, go * go) + Vector2.up * (Mathf.Sin(go * Mathf.PI) * 0.35f); s *= 1f - 0.65f * go; if (go >= 1f) a = 0f;
                    if (go >= 1f && !taken) { taken = true; Sfx.Play(Sfx.Id.Equip, 0.6f, 0.05f); Fx.Sparks(to, 8, new Color(1f, 0.9f, 0.5f), 1f, 2.6f); }
                }
                else if (go > 0f) a = 1f - Mathf.Clamp01(go);
                var r = icons[i]; r.transform.position = p; r.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3f + i) * 7f); r.transform.localScale = new Vector3(s, s, 1f); r.color = new Color(1f, 1f, 1f, a);
            }
            box.color = new Color(box.color.r, box.color.g, box.color.b, Mathf.Clamp01((Up + Hold + 0.9f - t) / 0.4f));
            if (t > Up + Hold + 1f) Destroy(gameObject);
        }
    }
}
