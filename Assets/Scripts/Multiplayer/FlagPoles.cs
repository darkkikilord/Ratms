using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>1.0 — LA BANDERA DE CADA EQUIPO, clavada donde empieza su primera rata. Ondea con el viento del turno y, si le vuelan el suelo, cae con él. Solo adorno.</summary>
    public class FlagPoles : MonoBehaviour
    {
        private const int Strips = 9; private const float PoleH = 1.75f, Cell = 0.068f;
        private sealed class Pole { public int team, version; public Transform root; public SpriteRenderer[] cloth; public float y, vy, lean, see = 1f; public bool gone, fort; }
        private static FlagPoles instance;
        private readonly List<Pole> poles = new(); private float nextGround;
        public static int Count { get { int n = 0; if (instance != null) foreach (var p in instance.poles) if (!p.gone && !p.fort) n++; return n; } }
        public static Vector2? PosOf(int team) { if (instance != null) foreach (var p in instance.poles) if (p.team == team && !p.gone && !p.fort) return p.root.position; return null; }

        public static void Plant(int team)
        {
            if (MatchRules.Mode == MatchMode.Practice) return;
            if (instance == null) instance = new GameObject("Banderas").AddComponent<FlagPoles>();
            foreach (var p in instance.poles) if (p.team == team && !p.fort) { instance.Dress(p); return; }
            NetworkPlayerMovement lead = null;
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.IsSpawned && !m.IsTestDummy && m.TeamIndex.Value == team && (lead == null || m.NetworkObjectId < lead.NetworkObjectId)) lead = m;
            if (lead != null) instance.Build(team, lead.transform.position);
        }

        /// <summary>El equipo se va a la avioneta: su bandera se plantará donde caiga.</summary>
        public static void Pull(int team)
        {
            if (instance == null) return;
            for (int i = instance.poles.Count - 1; i >= 0; i--) if (instance.poles[i].team == team && !instance.poles[i].fort) { Destroy(instance.poles[i].root.gameObject); instance.poles.RemoveAt(i); }
        }

        private void Build(int team, Vector2 at)
        {
            // 0.99.20: en el hueco cercano que quede más lejos de cualquier rata (antes, encima de la primera, le tapaba la vida)
            float g = float.NaN, best = -1f, x0 = at.x;
            foreach (float off in new[] { -1.9f, 1.9f, -2.7f, 2.7f, -1.3f, 1.3f, -3.6f, 3.6f, -0.7f, 0f })
            {
                float y = Ground(x0 + off, at.y + 1.2f); if (float.IsNaN(y) || Mathf.Abs(y - at.y) > 2.6f) continue;
                float free = Nearest(new Vector2(x0 + off, y + 0.5f)); var hill = NetworkTurnManager.Instance; if (hill != null && hill.CurrentGame == GameMode.Colina && Vector2.Distance(hill.HillPos.Value, new Vector2(x0 + off, y)) < 2.4f) free *= 0.2f; if (free <= best + 0.05f) continue;
                best = free; g = y; at.x = x0 + off; if (free > 1.7f) break;
            }
            if (float.IsNaN(g)) return;
            Raise(team, at, g, false);
        }

        /// <summary>0.99.25: otra bandera del equipo, en lo alto de su castillo.</summary>
        public static void OnFort(int team, Vector2 top)
        {
            if (instance == null) instance = new GameObject("Banderas").AddComponent<FlagPoles>();
            float g = Ground(top.x, top.y + 0.5f); if (!float.IsNaN(g)) instance.Raise(team, top, g, true);
        }
        /// <summary>Pruebas: banderas en los castillos.</summary>
        public static int OnForts { get { int n = 0; if (instance != null) foreach (var p in instance.poles) if (!p.gone && p.fort) n++; return n; } }

        private void Raise(int team, Vector2 at, float g, bool fort)
        {
            var p = new Pole { team = team, fort = fort, root = new GameObject("Bandera " + team).transform, y = g, cloth = new SpriteRenderer[Strips], lean = Random.Range(-4f, 4f) };
            p.root.SetParent(transform); p.root.position = new Vector3(at.x, g, 0f);
            SpriteRenderer Bit(string n, Vector2 pos, Vector2 size, Color c, int order)
            {
                var s = new GameObject(n).AddComponent<SpriteRenderer>(); s.transform.SetParent(p.root, false); s.transform.localPosition = pos; s.transform.localScale = size; s.sprite = Dot(); s.color = c; s.sortingOrder = order; s.sharedMaterial = GameLights.Lit; return s;
            }
            Bit("Borde", new Vector2(0f, PoleH * 0.5f - 0.1f), new Vector2(0.13f, PoleH + 0.2f), new Color(0.08f, 0.06f, 0.06f), 3); Bit("Palo", new Vector2(0f, PoleH * 0.5f - 0.1f), new Vector2(0.07f, PoleH + 0.14f), new Color(0.52f, 0.36f, 0.2f), 4);
            Bit("Bola", new Vector2(0f, PoleH + 0.03f), new Vector2(0.15f, 0.13f), new Color(0.95f, 0.78f, 0.27f), 5);
            for (int i = 0; i < Strips; i++) { var s = p.cloth[i] = new GameObject("Tela").AddComponent<SpriteRenderer>(); s.transform.SetParent(p.root, false); s.sortingOrder = 4; s.sharedMaterial = GameLights.Lit; }
            poles.Add(p); Dress(p);
        }

        private void Dress(Pole p)
        {
            var t = TeamFlag.Tex(p.team); int w = TeamFlag.W / Strips;
            for (int i = 0; i < Strips; i++) { if (p.cloth[i].sprite != null) Destroy(p.cloth[i].sprite); p.cloth[i].sprite = Sprite.Create(t, new Rect(i * w, 0, w, TeamFlag.H), new Vector2(0f, 1f), 1f / Cell); }
            p.version = TeamFlag.Version;
        }

        private static float Nearest(Vector2 p)
        {
            float d = 9f;
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.gameObject.activeInHierarchy) d = Mathf.Min(d, Vector2.Distance(p, m.transform.position));
            return d;
        }

        private static float Ground(float x, float from)
        {
            for (float y = from; y > from - 9f; y -= 0.06f) if (DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y))) return y;
            return float.NaN;
        }

        private void Update()
        {
            var tm = NetworkTurnManager.Instance; float dt = Time.deltaTime, wind = tm != null ? Mathf.Clamp(tm.Wind.Value / 8f, -1f, 1f) : 0f;
            bool look = Time.time >= nextGround; if (look) nextGround = Time.time + 0.25f;
            float side = wind < -0.05f ? -1f : 1f, k = Mathf.Abs(wind);
            foreach (var p in poles)
            {
                if (p.gone) continue;
                if (p.version != TeamFlag.Version) Dress(p);
                if (look && !DestructibleTerrain.IsSolidAtWorld(new Vector2(p.root.position.x, p.y - 0.08f)) || p.vy < 0f)
                {
                    p.vy -= 14f * dt; p.y += p.vy * dt; p.lean = Mathf.MoveTowards(p.lean, p.lean < 0f ? -24f : 24f, 60f * dt);
                    if (DestructibleTerrain.IsSolidAtWorld(new Vector2(p.root.position.x, p.y))) p.vy = 0f;
                    var sea = WaterDeathZone.Current; if (p.y < (sea != null ? sea.SurfaceY : -60f) - 2f) { p.gone = true; Destroy(p.root.gameObject); continue; }
                }
                p.see = Mathf.MoveTowards(p.see, Nearest(new Vector2(p.root.position.x, p.y + 1f)) < 1.25f ? 0.3f : 1f, 3f * dt);   // si hay una rata delante, se transparenta
                p.root.SetPositionAndRotation(new Vector3(p.root.position.x, p.y, 0f), Quaternion.Euler(0f, 0f, p.lean));
                float step = Cell * TeamFlag.W / Strips, hang = Mathf.Lerp(0.85f, 0.04f, Mathf.Clamp01(k * 2.2f)), x = 0.04f * side, y = PoleH - 0.02f;
                for (int i = 0; i < Strips; i++)
                {
                    float wave = Mathf.Sin(Time.time * Mathf.Lerp(2f, 10f, k) - i * 0.75f + p.team) * (0.02f + 0.05f * k) * i / Strips;
                    p.cloth[i].transform.localPosition = new Vector3(x, y + wave, 0f); p.cloth[i].flipX = side < 0f && false;
                    p.cloth[i].transform.localScale = new Vector3(side * 1.04f, 1f, 1f);
                    float shade = 1f - 0.16f * Mathf.Clamp01(Mathf.Sin(Time.time * Mathf.Lerp(2f, 10f, k) - i * 0.75f + p.team + 1.2f)); p.cloth[i].color = new Color(shade, shade, shade, p.see);
                    x += side * step * Mathf.Cos(hang); y -= step * Mathf.Sin(hang);
                }
            }
        }

        private static Sprite dot;
        private static Sprite Dot()
        {
            if (dot != null) return dot;
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave }; t.SetPixel(0, 0, Color.white); t.Apply(false);
            dot = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f); dot.hideFlags = HideFlags.DontSave; return dot;
        }
    }
}
