using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.24 — La pasarela baja colgada de cadenas y los sacos caen uno a uno. Solo dibujo: la tierra de verdad la pone el servidor al llegar.</summary>
    public class BuildDrop : MonoBehaviour
    {
        /// <summary>Lo que tarda en llegar al sitio (s).</summary>
        public const float Seconds = 0.8f;
        /// <summary>Pruebas: obras vistas.</summary>
        public static int Drops;
        private Vector2 at; private bool girder; private float t0; private bool landed;
        private readonly List<(SpriteRenderer sr, Vector2 to, float when, bool down)> sacks = new();
        private SpriteRenderer beam, ca, cb;

        public static void Play(Vector2 at, bool girder, float w, float h)
        {
            Drops++; var d = new GameObject("Obra").AddComponent<BuildDrop>(); d.at = at; d.girder = girder; d.t0 = Time.time;
            if (girder)
            {
                d.beam = GadgetArt.New("Pasarela", GadgetArt.Girder(Mathf.RoundToInt(w * 32f) + 1, Mathf.RoundToInt(h * 32f) + 1), 46, d.transform);
                d.ca = GadgetArt.New("Cadena", GadgetArt.Chain(), 45, d.transform, true); d.cb = GadgetArt.New("Cadena", GadgetArt.Chain(), 45, d.transform, true); d.ca.size = d.cb.size = new Vector2(5f / 32f, 14f);
                Sfx.PlayPitched(Sfx.Id.Metal, 0.35f, 0.7f); d.Place();
                return;
            }
            int rows = Mathf.Max(1, Mathf.RoundToInt(h * 32f / 8f)), cols = Mathf.CeilToInt(w * 32f / 14f), n = rows * cols, i = 0;
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++, i++)
                {
                    float x = -w * 0.5f + (c + 0.5f + (r % 2) * 0.5f) * 14f / 32f; if (x > w * 0.5f - 0.1f) continue;
                    var sr = GadgetArt.New("Saco", GadgetArt.Sack(), 46 + r, d.transform); d.sacks.Add((sr, at + new Vector2(x, -h * 0.5f + (r + 0.5f) * 8f / 32f), 0.22f + (Seconds - 0.24f) * i / n, false));
                }
            d.Place();
        }

        private void LateUpdate() => Place();
        private void Place()
        {
            float t = Time.time - t0;
            if (girder)
            {
                float k = Mathf.Clamp01(t / Seconds), y = Mathf.Lerp(3.8f, 0f, k * k * (0.55f + 0.45f * k)), sway = Mathf.Sin(t * 7f) * 3f * (1f - k), up = Mathf.Max(0f, t - Seconds) * 16f;
                beam.transform.SetPositionAndRotation(at + Vector2.up * y, Quaternion.Euler(0f, 0f, sway)); beam.enabled = t < Seconds + 0.12f;
                ca.transform.position = beam.transform.TransformPoint(new Vector3(-1.7f, 0.15f, 0f)) + Vector3.up * up; cb.transform.position = beam.transform.TransformPoint(new Vector3(1.7f, 0.15f, 0f)) + Vector3.up * up;
                if (!landed && t >= Seconds)
                {
                    landed = true; Sfx.Play(Sfx.Id.Metal, 1f, 0.05f); Sfx.Play(Sfx.Id.Thud, 0.8f, 0.05f); CameraFollow.Instance?.Shake(0.14f, 0.25f); LivingGround.Puff(at, Vector2.right, 2.4f, 1f);
                    for (int s = -1; s <= 1; s += 2) { Fx.Dust(at + new Vector2(s * 2.1f, 0.1f), Vector2.up, 6); Fx.Sparks(at + new Vector2(s * 1.7f, 0.2f), 5, new Color(1f, 0.8f, 0.4f, 1f), 1.5f, 4f); }
                }
                if (t > Seconds + 1f) Destroy(gameObject);
                return;
            }
            for (int i = 0; i < sacks.Count; i++)
            {
                var s = sacks[i]; float left = Mathf.Max(0f, s.when - t), over = t - s.when, sq = over > 0f ? Mathf.Max(0f, 1f - over * 7f) : 0f;
                s.sr.transform.position = s.to + Vector2.up * (left * 9f + left * left * 16f); s.sr.transform.rotation = Quaternion.Euler(0f, 0f, left * (i % 2 == 0 ? 260f : -230f)); s.sr.transform.localScale = new Vector3(1f + sq * 0.25f, 1f - sq * 0.35f, 1f); s.sr.enabled = left < 0.5f;
                if (over >= 0f && !s.down) { s.down = true; sacks[i] = s; Fx.Dust(s.to + Vector2.down * 0.1f, Vector2.up, 2); if (i % 2 == 0) Sfx.Play(Sfx.Id.Thud, 0.35f, 0.25f); }
            }
            if (t > Seconds + 0.15f) Destroy(gameObject);
        }
    }

    /// <summary>
    ///  0.99.24 — Lo que sujeta la pasarela: dos patas de hierro hasta el suelo o, si debajo no hay nada, un globo
    ///  haciendo fuerza. Se ajustan si cambia el terreno. Las apunta el propio terreno, así que también le salen a quien entra tarde.
    /// </summary>
    public class GirderLegs : MonoBehaviour
    {
        private const float Reach = 7f, Side = 1.75f;
        private class End { public Vector2 top; public float len, want; public bool balloon, gone; public SpriteRenderer strut, foot, ball, rope; }
        private readonly End[] ends = new End[2]; private float next;
        private static readonly List<GirderLegs> all = new();
        /// <summary>Pruebas: patas y globos puestos.</summary>
        public static (int legs, int balloons) TestCount { get { int l = 0, b = 0; foreach (var g in all) if (g != null) foreach (var e in g.ends) { if (e.gone) continue; if (e.balloon) b++; else if (e.want > 0.2f) l++; } return (l, b); } }

        public static void Add(Vector2 at)
        {
            var g = new GameObject("PatasPasarela").AddComponent<GirderLegs>(); all.Add(g);
            for (int i = 0; i < 2; i++)
            {
                var e = g.ends[i] = new End { top = at + new Vector2(i == 0 ? -Side : Side, -0.17f) };
                e.strut = GadgetArt.New("Pata", GadgetArt.Strut(), 2, g.transform, true); e.foot = GadgetArt.New("Pie", GadgetArt.Foot(), 3, g.transform);
                e.ball = GadgetArt.New("Globo", GadgetArt.Balloon(i), 4, g.transform); e.rope = GadgetArt.New("Cordel", GadgetArt.Rope(), 3, g.transform, true); e.rope.size = new Vector2(2f / 32f, 0.75f);
            }
            g.Look();
        }

        private void OnDestroy() => all.Remove(this);
        private void Look()
        {
            next = Time.time + 0.3f; bool any = false;
            foreach (var e in ends)
            {
                if (e.gone) continue;
                if (!DestructibleTerrain.IsSolidAtWorld(e.top + Vector2.up * 0.17f)) { Drop(e); continue; }   // se han cargado ese trozo de pasarela
                any = true; float d = -1f; for (float y = 0.06f; y < Reach; y += 0.06f) if (DestructibleTerrain.IsSolidAtWorld(e.top + Vector2.down * y)) { d = y; break; }
                e.balloon = d < 0f; if (d >= 0f) e.want = d;
            }
            if (!any) Destroy(gameObject, 0.1f);
        }
        private void Drop(End e)
        {
            e.gone = true; e.strut.enabled = e.foot.enabled = e.ball.enabled = e.rope.enabled = false;
            if (e.balloon) { Sfx.Play(Sfx.Id.Pop, 0.6f, 0.1f); Fx.Sparks(e.top + Vector2.up * 1.5f, 8, new Color(0.9f, 0.3f, 0.25f, 1f), 2f, 4f); }
            else { Sfx.Play(Sfx.Id.Metal, 0.4f, 0.2f); Fx.Sparks(e.top, 6, new Color(0.8f, 0.8f, 0.85f, 1f), 1f, 3f); }
        }

        private void Update()
        {
            if (Time.time >= next) Look();
            for (int i = 0; i < 2; i++)
            {
                var e = ends[i]; if (e == null || e.gone) continue; bool leg = !e.balloon && e.want > 0.14f;
                float was = e.len; e.len = Mathf.MoveTowards(e.len, leg ? e.want : 0f, Time.deltaTime * 9f); if (leg && was < e.want && e.len >= e.want) { Fx.LandDust(e.top + Vector2.down * e.want, 0.04f); Sfx.Play(Sfx.Id.Metal, 0.3f, 0.2f); }
                e.strut.enabled = e.foot.enabled = leg && e.len > 0.05f; e.strut.size = new Vector2(9f / 32f, Mathf.Max(0.05f, e.len)); e.strut.transform.position = e.top; e.foot.transform.position = e.top + Vector2.down * e.len;
                e.ball.enabled = e.rope.enabled = e.balloon; if (!e.balloon) continue;
                float bob = Mathf.Sin(Time.time * 2.1f + i * 1.7f), lean = -Mathf.Clamp(NetworkTurnManager.WindAcceleration, -4f, 4f) * 4f + bob * 3f; Vector2 knot = e.top + Vector2.up * 0.36f; var rot = Quaternion.Euler(0f, 0f, lean);
                e.rope.transform.SetPositionAndRotation(knot, rot); e.ball.transform.SetPositionAndRotation(knot + (Vector2)(rot * Vector3.up * 0.72f), rot); e.ball.transform.localScale = new Vector3(1f - bob * 0.03f, 1f + bob * 0.03f, 1f);
            }
        }
    }

    /// <summary>0.99.24 — Puntales del túnel de la pala: del suelo al techo, donde los haya.</summary>
    public class TunnelProp : MonoBehaviour
    {
        public static int Built; private static readonly List<TunnelProp> all = new();
        private Vector2 floor, roof; private float next, born;

        public static bool Try(Vector2 mid)
        {
            float up = -1f, down = -1f; for (float y = 0.05f; y < 1.35f; y += 0.05f) { if (up < 0f && DestructibleTerrain.IsSolidAtWorld(mid + Vector2.up * y)) up = y; if (down < 0f && DestructibleTerrain.IsSolidAtWorld(mid + Vector2.down * y)) down = y; }
            if (up < 0.2f || down < 0.2f || DestructibleTerrain.IsSolidAtWorld(mid)) return false;
            foreach (var o in all) if (o != null && Vector2.Distance(o.floor, mid + Vector2.down * down) < 0.8f) return false;
            if (all.Count > 24 && all[0] != null) Destroy(all[0].gameObject);
            var g = new GameObject("Puntal").AddComponent<TunnelProp>(); g.floor = mid + Vector2.down * (down + 0.05f); g.roof = mid + Vector2.up * (up + 0.04f); g.born = Time.time; all.Add(g); Built++;
            float h = g.roof.y - g.floor.y - 0.16f;
            for (int s = -1; s <= 1; s += 2) { var p = GadgetArt.New("Palo", GadgetArt.Post(), 2, g.transform, true); p.size = new Vector2(7f / 32f, h); p.transform.position = g.floor + new Vector2(s * 0.42f, 0f); p.color = new Color(0.82f, 0.82f, 0.85f); }
            GadgetArt.New("Travesano", GadgetArt.Beam(), 3, g.transform).transform.position = g.roof; g.transform.localScale = Vector3.one;
            Sfx.Play(Sfx.Id.Wood, 0.4f, 0.2f); Fx.Dust(g.roof, Vector2.down, 3); return true;
        }
        private void OnDestroy() => all.Remove(this);
        private void Update()
        {
            if (Time.time < next) return; next = Time.time + 0.4f; if (Time.time - born < 0.5f) return;
            if (DestructibleTerrain.IsSolidAtWorld(floor + Vector2.down * 0.06f) && DestructibleTerrain.IsSolidAtWorld(roof + Vector2.up * 0.08f) && !DestructibleTerrain.IsSolidAtWorld((floor + roof) * 0.5f)) return;
            for (int i = 0; i < 3; i++) Fx.PlankFly(Vector2.Lerp(floor, roof, i * 0.5f)); Sfx.Play(Sfx.Id.Wood, 0.5f, 0.2f); Destroy(gameObject);
        }
    }

    /// <summary>0.99.24 — El pedrusco del meteorito, al rojo en su cráter: humea, se enfría, y si le quitan el suelo, cae.</summary>
    public class MeteorRock : MonoBehaviour
    {
        public static int Landed; private static readonly List<MeteorRock> all = new();
        private const float Hot = 16f, Life = 70f;
        private SpriteRenderer sr, glow; private float born, vy, nextPuff, size; private bool down;

        public static void Drop(Vector2 at)
        {
            if (all.Count >= 12 && all[0] != null) Destroy(all[0].gameObject);
            var r = new GameObject("Meteorito").AddComponent<MeteorRock>(); all.Add(r); Landed++;
            r.size = Random.Range(0.62f, 0.8f); r.transform.position = at; r.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)); r.transform.localScale = Vector3.one * r.size; r.born = Time.time;
            r.sr = GadgetArt.New("Roca", GadgetArt.Meteor(0), 3, r.transform); r.glow = GadgetArt.New("Ascua", GadgetArt.Meteor(0), 4, r.transform); r.glow.sharedMaterial = GameLights.Glow;
        }
        private void OnDestroy() => all.Remove(this);
        private void Update()
        {
            float t = Time.time - born, heat = Mathf.Clamp01(1f - t / Hot); Vector2 p = transform.position;
            sr.sprite = GadgetArt.Meteor(heat > 0.45f ? 0 : heat > 0.05f ? 1 : 2); glow.enabled = heat > 0.02f; glow.color = new Color(1f, 0.55f + 0.3f * heat, 0.35f, heat * (0.6f + 0.15f * Mathf.Sin(Time.time * 9f)));
            if (heat > 0.02f) GameLights.Add(p, 1.6f + 1.2f * heat, new Color(1f, 0.45f, 0.15f), 1.3f * heat);
            if (t < Hot + 6f && Time.time >= nextPuff) { nextPuff = Time.time + Mathf.Lerp(0.5f, 0.12f, heat); if (heat > 0.3f) Fx.FireSmoke(p + Vector2.up * 0.2f, heat * 0.5f); else Fx.FuseSmoke(p + Vector2.up * 0.3f); }
            // Se asienta: medio hundido en el fondo del cráter
            bool ground = DestructibleTerrain.IsSolidAtWorld(p + Vector2.down * (0.34f * size));
            if (!ground) { vy -= 14f * Time.deltaTime; transform.position = p + Vector2.up * (vy * Time.deltaTime); down = false; }
            else { if (!down && vy < -2f) { Fx.LandDust(p + Vector2.down * 0.3f * size, 0.08f); Sfx.Play(Sfx.Id.Thud, 0.45f, 0.2f); } down = true; vy = 0f; }
            var sea = WaterDeathZone.Current; if (sea != null && p.y < sea.SurfaceY - 0.1f) { if (heat > 0.05f) Fx.Steam(p, 8); Fx.Splash(p); Destroy(gameObject); return; }
            if (t > Life - 2f) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((Life - t) / 2f)); if (t > Life) Destroy(gameObject);
        }
    }
}
