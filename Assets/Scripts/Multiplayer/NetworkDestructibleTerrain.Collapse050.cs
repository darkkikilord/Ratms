using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — TERRENO QUE SE DESPLOMA (red). El servidor, un instante después
    ///  de cada agujero, busca trozos colgando (<see cref="DestructibleTerrain.FindFloating"/>).
    ///  Por cada uno manda a todos: "quita el trozo de esta celda" (cada PC lo
    ///  encuentra igual en su terreno idéntico) y lo dibuja cayendo; al llegar,
    ///  otro mensaje: "ponlo N píxeles más abajo". Al ir por el mismo objeto de
    ///  red que los agujeros, todos los PCs lo hacen en el mismo orden.
    ///  Lo que pilla debajo, se lleva un buen golpe.
    /// </summary>
    public partial class NetworkDestructibleTerrain
    {
        private readonly List<(Vector2 at, float r, float when)> collapseQueue = new();
        private readonly Dictionary<int, (DestructibleTerrain.Chunk chunk, SpriteRenderer sr, int drop)> falling = new();
        private int nextChunkId;

        /// <summary>(Servidor) Mira dentro de un momento si el agujero ha dejado algo colgando.</summary>
        private void QueueCollapseCheck(Vector2 at, float r)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Derrumbes: buscar sueltos");   // 0.83: prueba de rendimiento
            if (!IsServer || !MatchRules.Collapse) return;
            collapseQueue.Add((at, r, Time.time + 0.15f));
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: NetworkDestructibleTerrain.Collapse050.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (!IsServer || collapseQueue.Count == 0) return;
            for (int k = collapseQueue.Count - 1; k >= 0; k--)
            {
                var (at, r, when) = collapseQueue[k];
                if (Time.time < when) continue;
                collapseQueue.RemoveAt(k);
                var t = FindFirstObjectByType<DestructibleTerrain>();
                if (t == null) continue;
                foreach (var (seed, cells) in t.FindFloating(at, r))
                {
                    int drop = t.FallDistance(seed);
                    if (drop == 0) continue;                          // ya está apoyado de otra forma
                    int id = nextChunkId++;
                    RecordLift(id, seed, drop);   // 0.80: historial
                    LiftChunkClientRpc(id, seed.x, seed.y, drop);
                    if (cells > 6) StartCoroutine(LandLater(id, seed, drop));
                }
            }
        }

        private static float FallTime(int dropPx, float ppu) =>
            dropPx < 0 ? 1.2f : Mathf.Clamp(Mathf.Sqrt(2f * (dropPx / ppu) / 22f), 0.15f, 1.4f);

        private IEnumerator LandLater(int id, Vector2Int seed, int drop)
        {
            var t = FindFirstObjectByType<DestructibleTerrain>();
            float ppu = t != null ? t.PixelsPerUnit : 32f;
            yield return new WaitForSeconds(FallTime(drop, ppu));
            RecordLand(id, drop);
            LandChunkClientRpc(id);
            // ¡Aplasta lo que pille debajo!
            if (t == null || drop < 0 || !falling.TryGetValue(id, out var f) || f.chunk == null) yield break;
            Vector2 min = t.ChunkWorldMin(f.chunk) + Vector2.down * (drop / ppu);
            Vector2 size = new Vector2(f.chunk.w, f.chunk.h) / ppu;
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                Vector2 b = h.BodyCenter;
                if (b.x < min.x - 0.2f || b.x > min.x + size.x + 0.2f || b.y < min.y - 0.6f || b.y > min.y + size.y) continue;
                int dmg = Mathf.Clamp(Mathf.RoundToInt(10f + f.chunk.pixels.Count / 120f), 10, 45);
                h.ApplyDamageServer(dmg, b, DamageType.Generic, b + Vector2.up);
                h.ApplyKnockbackClientRpc(new Vector2(Mathf.Sign(b.x - (min.x + size.x * 0.5f)) * 4f, 3f), 0.4f);
            }
        }

        [ClientRpc]
        private void LiftChunkClientRpc(int id, int seedX, int seedY, int drop)
        {
            if (!LiveOk) return;
            var t = FindFirstObjectByType<DestructibleTerrain>();
            if (t == null) return;
            var c = t.LiftChunk(new Vector2Int(seedX, seedY));
            if (c == null) return;
            // Migas sueltas: se deshacen en polvo
            if (c.pixels.Count < 6 * DestructibleTerrain.Cell * DestructibleTerrain.Cell)
            {
                Fx.Dust(t.ChunkWorldMin(c) + new Vector2(c.w, c.h) * 0.5f / t.PixelsPerUnit, Vector2.down, 4);
                return;
            }
            var tex = new Texture2D(c.w, c.h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var cols = new Color32[c.colors.Length];
            for (int i = 0; i < cols.Length; i++) { var k = c.colors[i]; if (k.a != 0) k.a = 255; cols[i] = k; }
            tex.SetPixels32(cols);
            tex.Apply();
            var go = new GameObject("TrozoCayendo");
            var sr = go.AddComponent<SpriteRenderer>();
            Ratms.World.GameLights.Light(sr);
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, c.w, c.h), Vector2.zero, t.PixelsPerUnit);
            sr.sortingOrder = 20;
            go.transform.position = t.ChunkWorldMin(c);
            falling[id] = (c, sr, drop);
            StartCoroutine(FallVisual(id, go.transform, drop, t.PixelsPerUnit));
            Sfx.Play(Sfx.Id.Rumble, 0.8f, 0.1f);
            WorldDamagePopup.SpawnImpact((Vector2)go.transform.position + new Vector2(c.w, c.h) * 0.5f / t.PixelsPerUnit + Vector2.up * 0.5f, "¡SE DESPLOMA!", new Color(0.9f, 0.75f, 0.5f));
        }

        private IEnumerator FallVisual(int id, Transform tr, int drop, float ppu)
        {
            Vector3 start = tr.position;
            float dist = drop < 0 ? 30f : drop / ppu;
            float dur = FallTime(drop, ppu);
            for (float t = 0f; t < dur && tr != null; t += Time.deltaTime)
            {
                float k = t / dur;
                tr.position = start + Vector3.down * dist * k * k;
                yield return null;
            }
            // Si se cae al mar, se va sin aterrizar
            if (drop < 0 && tr != null)
            {
                Fx.Splash(tr.position);
                Destroy(tr.gameObject);
                falling.Remove(id);
            }
        }

        [ClientRpc]
        private void LandChunkClientRpc(int id)
        {
            if (!LiveOk) return;
            if (!falling.TryGetValue(id, out var f)) return;
            var t = FindFirstObjectByType<DestructibleTerrain>();
            if (t != null && f.drop >= 0) t.DropChunk(f.chunk, f.drop);
            if (f.sr != null)
            {
                Vector2 center = (Vector2)f.sr.transform.position + new Vector2(f.chunk.w * 0.5f, 0f) / (t != null ? t.PixelsPerUnit : 32f);
                Fx.Dust(center, Vector2.up, 14);
                Sfx.Play(Sfx.Id.BigExplosion, 0.5f, 0.2f);
                CameraFollow.Instance?.Shake(0.5f, 0.5f);
                Destroy(f.sr.gameObject);
            }
            // Lo guardamos un momento más (el servidor lo usa para el aplastamiento)
            StartCoroutine(ForgetLater(id));
        }

        private IEnumerator ForgetLater(int id)
        {
            yield return new WaitForSeconds(0.5f);
            falling.Remove(id);
        }
    }
}
