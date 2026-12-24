using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — LO QUE HACE EL TERRENO ESPECIAL (servidor):
    ///   · LAVA: quema a quien se mete (y le hace saltar).
    ///   · ARENAS MOVEDIZAS: con la cabeza hundida, te ahogas.
    ///   · GÉISERES: cada 3 turnos escupen agua y lanzan lo que tengan encima.
    ///   · MAREAS: en algunos mapas el mar sube y baja con los turnos
    ///     (<see cref="Tide"/>, la usa <see cref="WaterDeathZone"/>).
    ///  El barro, el hielo y la roca dura no necesitan servidor (los mira la
    ///  física de cada rata y el propio terreno).
    /// </summary>
    public partial class NetworkTurnManager
    {
        /// <summary>Marea actual (u): se suma a la altura del mar.</summary>
        public readonly NetworkVariable<float> Tide = new(0f);
        private bool tidesOn, tidesDecided;
        private int tidePhase, turnsSinceGeyser;
        private float nextHazardTick;

        /// <summary>(Servidor) Fin de turno: mareas, géiseres y el barco que se hunde.</summary>
        private void TerrainTurnEnd()
        {
            // 0.50: el BARCO PIRATA hace agua: el mar sube un poco cada turno
            if (TerrainGenerator.MatchShape == MapShape.Barco) WaterRise.Value += 0.28f;
            if (!tidesDecided)
            {
                tidesDecided = true;
                // Mareas en algunos mapas (nunca con el mar congelado)
                tidesOn = WeatherFx.Current != Weather.Helada && Random.value < 0.35f;
                if (tidesOn) AnnounceClientRpc("¡MAREAS!\nEl mar sube y baja cada turno", new Color(0.55f, 0.85f, 1f));
            }
            if (tidesOn && !Chaos.On(ChaosMod.CrazyTide))   // 0.84: en la marea loca manda el Caos
            {
                tidePhase++;
                Tide.Value = Mathf.Sin(tidePhase * 1.05f) * 1.1f;
            }
            if (TerrainFeatures050.GeyserVents.Count > 0 && ++turnsSinceGeyser >= 3)
            {
                turnsSinceGeyser = 0;
                foreach (var v in TerrainFeatures050.GeyserVents) StartCoroutine(NaturalGeyser(v));
            }
        }

        private bool shapeWaterDone;

        /// <summary>(Servidor) Lava y arenas movedizas, cada medio segundo.</summary>
        private void TerrainServerUpdate()
        {
            // 0.50: la ALCANTARILLA INUNDADA empieza con el agua alta
            if (!shapeWaterDone && gameStarted)
            {
                shapeWaterDone = true;
                if (TerrainGenerator.MatchShape == MapShape.Alcantarilla)
                {
                    var t = FindFirstObjectByType<DestructibleTerrain>();
                    if (t != null) WaterRise.Value = Mathf.Max(WaterRise.Value, t.WorldSize.y * 0.36f - 1f);
                    AnnounceClientRpc("¡ALCANTARILLA INUNDADA!\nNo te caigas al agua sucia", new Color(0.6f, 0.75f, 0.45f));
                }
                else if (TerrainGenerator.MatchShape == MapShape.Barco)
                    AnnounceClientRpc("¡EL BARCO HACE AGUA!\nEl mar sube cada turno", new Color(0.55f, 0.8f, 1f));
            }
            if (!gameStarted || GameEnded.Value || DropOn.Value || Time.time < nextHazardTick) return;   // 1.0: nadie muere esperando a que salten las demás
            nextHazardTick = Time.time + 0.5f;
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                Vector2 b = h.BodyCenter;
                float feet = h.FeetY;
                // ¿Toca lava? (pies o cuerpo)
                if (LavaPools.IsLava(new Vector2(b.x, feet + 0.04f)) || LavaPools.IsLava(new Vector2(b.x, feet - 0.10f)) || LavaPools.IsLava(b))
                {
                    // 0.99.7: ahora la lava te persigue, así que quema un poco menos, con tope por
                    // turno, y el salto te saca hacia la orilla más cercana.
                    int bite = LavaBudget(h, LavaBite);
                    if (bite > 0) { h.ApplyDamageServer(bite, b, DamageType.Fire, new Vector2(b.x, feet - 0.3f)); }
                    h.ApplyKnockbackClientRpc(new Vector2(LavaPools.WayOut(b) * Random.Range(2.5f, 4f), 8.5f), 0.4f);
                    TerrainFxClientRpc(0, b);
                    continue;
                }
                // ¿Cabeza dentro de las arenas movedizas? Se ahoga.
                if (DestructibleTerrain.AlphaAtWorld(b + Vector2.up * 0.25f) == DestructibleTerrain.QuicksandAlpha)
                {
                    h.ApplyDamageServer(5, b, DamageType.Drown, b + Vector2.up);
                    if (Random.value < 0.4f) TerrainFxClientRpc(1, b);
                }
            }
        }

        public const int LavaBite = 10, LavaPerTurn = 50;
        private readonly Dictionary<NetworkHealth, int> lavaThisTurn = new();
        /// <summary>(Servidor) Cuánto de ese daño de lava le puede hacer aún en este turno (charca y gotas gastan del mismo tope).</summary>
        public int LavaBudget(NetworkHealth h, int want)
        {
            lavaThisTurn.TryGetValue(h, out int had);
            int n = Mathf.Clamp(want, 0, Mathf.Max(0, LavaPerTurn - had));
            if (n > 0) lavaThisTurn[h] = had + n;
            return n;
        }

        private IEnumerator NaturalGeyser(Vector2 vent)
        {
            TerrainFxClientRpc(2, vent);
            yield return new WaitForSeconds(0.8f);
            TerrainFxClientRpc(3, vent);
            var launched = new HashSet<NetworkHealth>();
            for (float t = 0f; t < 2f; t += 0.12f)
            {
                foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
                {
                    var h = m != null ? m.GetComponent<NetworkHealth>() : null;
                    if (h == null || !h.IsSpawned || h.IsDead.Value) continue;
                    Vector2 b = h.BodyCenter;
                    if (Mathf.Abs(b.x - vent.x) > 0.8f || b.y < vent.y - 0.5f || b.y > vent.y + 8f) continue;
                    if (launched.Add(h))
                    {
                        h.ApplyDamageServer(6, b, DamageType.Generic, vent);
                        h.ApplyKnockbackClientRpc(new Vector2(Random.Range(-1.5f, 1.5f), 10f), 0.6f);
                    }
                    else if (b.y < vent.y + 4f) h.PushClientRpc(new Vector2((vent.x - b.x) * 0.6f, 0.5f), 0.3f);
                }
                WaterSystem.ServerSpray(vent + Vector2.up * 0.3f, Vector2.up * 11f, 1f, 3, 1.6f);
                yield return new WaitForSeconds(0.12f);
            }
        }

        /// <summary>0 = lava quema · 1 = me hundo · 2 = el géiser ruge · 3 = ¡FUUUSH!</summary>
        [ClientRpc]
        private void TerrainFxClientRpc(byte kind, Vector2 at)
        {
            switch (kind)
            {
                case 0:
                    Sfx.Play(Sfx.Id.Burn, 1f, 0.1f);
                    Fx.Sparks(at, 12, new Color(1f, 0.55f, 0.1f, 1f), 2f, 5f);
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.1f, "¡QUEMA, QUEMA!", new Color(1f, 0.5f, 0.15f));
                    break;
                case 1:
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 1f, "¡ME HUNDO!", new Color(0.9f, 0.8f, 0.5f));
                    break;
                case 2:
                    Sfx.Play(Sfx.Id.Rumble, 0.7f);
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 0.6f, "¡BLUB, BLUB!", new Color(0.7f, 0.85f, 1f));
                    break;
                case 3:
                    Sfx.Play(Sfx.Id.Whoosh, 0.9f);
                    Fx.Splash(at);
                    WorldDamagePopup.SpawnImpact(at + Vector2.up * 1.5f, "¡FUUUSH!", new Color(0.7f, 0.85f, 1f));
                    break;
            }
        }
    }
}
