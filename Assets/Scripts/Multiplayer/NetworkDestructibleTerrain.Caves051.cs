using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.51 — DERRUMBE DE CUEVA (red + espectáculo), en tres tiempos:
    ///   1. CRUJE (<see cref="CaveInDelay"/> s): tiembla cada vez más, se
    ///      desprenden piedrecitas y polvo del techo.
    ///   2. CAE (<see cref="CaveFallTime"/> s): la tierra se ve bajar del techo
    ///      (un sprite con la forma exacta de lo que va a rellenar, detrás del
    ///      terreno, así parece que sale del techo).
    ///   3. GOLPE: se pone la tierra de verdad (<see cref="DestructibleTerrain.FillRubble"/>),
    ///      igual en todos los PCs, con polvareda y temblor.
    ///  Los tres mensajes salen del servidor en orden por este mismo objeto de red.
    /// </summary>
    public partial class NetworkDestructibleTerrain
    {
        public const float CaveInDelay = 1.0f;
        public const float CaveFallTime = 0.42f;
        private readonly Dictionary<int, GameObject> caveFalls = new();
        private int nextCaveId;

        /// <summary>(Servidor) Derrumbe sobre <paramref name="center"/> respetando el hueco de la rata.</summary>
        public void ServerCaveIn(Vector2 center, float r, Vector2 keepMin, Vector2 keepMax)
        {
            if (!IsServer) return;
            int id = nextCaveId++;
            CaveRumbleClientRpc(center, r);
            StartCoroutine(CaveInLater(id, center, r, keepMin, keepMax));
        }

        private IEnumerator CaveInLater(int id, Vector2 center, float r, Vector2 keepMin, Vector2 keepMax)
        {
            yield return new WaitForSeconds(CaveInDelay);
            CaveFallClientRpc(id, center, r, keepMin, keepMax);
            yield return new WaitForSeconds(CaveFallTime);
            RecordCaveIn(center, r, keepMin, keepMax);   // 0.80: historial
            CaveLandClientRpc(id, center, r, keepMin, keepMax);
        }

        /// <summary>(Servidor) Solo el aviso: la cueva cruje.</summary>
        public void ServerCaveCreak(Vector2 at) { if (IsServer) CaveCreakClientRpc(at); }

        [ClientRpc]
        private void CaveCreakClientRpc(Vector2 at)
        {
            StartCoroutine(Trickle(at, 0.9f, 0.6f, 0.5f));
            Sfx.PlayPitched(Sfx.Id.Crackle, 0.5f, 0.55f);
            Sfx.Play(Sfx.Id.Rumble, 0.4f, 0.15f);
            CameraFollow.Instance?.Shake(0.06f, 0.6f);
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.1f, "La cueva cruje…", new Color(0.85f, 0.72f, 0.5f));
        }

        [ClientRpc]
        private void CaveRumbleClientRpc(Vector2 center, float r)
        {
            StartCoroutine(Trickle(center, r, CaveInDelay + CaveFallTime, 1f));
            Sfx.PlayPitched(Sfx.Id.Crackle, 0.8f, 0.5f);
            Sfx.Play(Sfx.Id.Rumble, 1f, 0.1f);
            WorldDamagePopup.SpawnImpact(center + Vector2.up * 1.2f, "¡DERRUMBE!", new Color(0.95f, 0.7f, 0.4f));
        }

        /// <summary>Piedrecitas y polvo cayendo del techo, cada vez más, con temblor que crece.</summary>
        private IEnumerator Trickle(Vector2 center, float r, float seconds, float strength)
        {
            float t0 = Time.time;
            var cam = CameraFollow.Instance;
            while (Time.time - t0 < seconds)
            {
                float k = (Time.time - t0) / seconds;
                int spots = 1 + Mathf.RoundToInt(3f * k * strength);
                for (int i = 0; i < spots; i++)
                    Fx.Pebbles(RoofAbove(center + new Vector2(Random.Range(-r, r), 0f)), 1 + Mathf.RoundToInt(4f * k * strength), 0.12f);
                cam?.Shake(Mathf.Lerp(0.03f, 0.2f, k) * strength, 0.12f);
                yield return new WaitForSeconds(0.07f);
            }
        }

        [ClientRpc]
        private void CaveFallClientRpc(int id, Vector2 center, float r, Vector2 keepMin, Vector2 keepMax)
        {
            var c = DestructibleTerrain.PreviewRubble(center, r, keepMin, keepMax, out var t);
            if (c == null || t == null) return;
            var tex = new Texture2D(c.w, c.h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(c.colors);
            tex.Apply();
            var go = new GameObject("DerrumbeCayendo");
            var sr = go.AddComponent<SpriteRenderer>();
            Ratms.World.GameLights.Light(sr);
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, c.w, c.h), Vector2.zero, t.PixelsPerUnit);
            sr.sortingOrder = t.RendererSortingOrder - 1;   // detrás del terreno: parece que sale del techo
            Vector2 final = t.ChunkWorldMin(c);
            float lift = c.h / t.PixelsPerUnit * 0.85f;
            go.transform.position = final + Vector2.up * lift;
            caveFalls[id] = go;
            StartCoroutine(FallDown(go.transform, final, lift));
            Sfx.Play(Sfx.Id.Whoosh, 0.6f, 0.15f);
            // Cortina de piedras por delante
            float w = c.w / t.PixelsPerUnit;
            for (int i = 0; i < 6; i++)
                Fx.Pebbles(final + new Vector2(Random.Range(0f, w), c.h / t.PixelsPerUnit), 5, 0.2f);
        }

        private IEnumerator FallDown(Transform tr, Vector2 final, float lift)
        {
            for (float t = 0f; t < CaveFallTime && tr != null; t += Time.deltaTime)
            {
                float k = t / CaveFallTime;
                tr.position = final + Vector2.up * lift * (1f - k * k);
                yield return null;
            }
            if (tr != null) tr.position = final;
        }

        [ClientRpc]
        private void CaveLandClientRpc(int id, Vector2 center, float r, Vector2 keepMin, Vector2 keepMax)
        {
            if (!LiveOk) { if (caveFalls.TryGetValue(id, out var g0)) { if (g0 != null) Destroy(g0); caveFalls.Remove(id); } return; }
            DestructibleTerrain.FillRubbleAll(center, r, keepMin, keepMax);
            if (caveFalls.TryGetValue(id, out var go)) { if (go != null) Destroy(go); caveFalls.Remove(id); }
            for (int i = 0; i < 12; i++)
            {
                Vector2 p = center + new Vector2(Random.Range(-r, r), Random.Range(-0.6f, 0.2f));
                Fx.Dust(p, Vector2.up, 4);
            }
            Sfx.PlayPitched(Sfx.Id.BigExplosion, 0.7f, 0.6f);
            Sfx.Play(Sfx.Id.Rumble, 0.7f, 0.1f);
            CameraFollow.Instance?.Shake(0.45f, 0.55f);
            CameraFollow.Instance?.Punch(0.6f);
        }

        /// <summary>Primer punto de tierra por encima (para que el polvo caiga del techo).</summary>
        private static Vector2 RoofAbove(Vector2 p)
        {
            for (float d = 0.2f; d < 7f; d += 0.1f)
                if (DestructibleTerrain.IsSolidAtWorld(p + Vector2.up * d)) return p + Vector2.up * (d - 0.06f);
            return p + Vector2.up * 1.5f;
        }
    }
}
