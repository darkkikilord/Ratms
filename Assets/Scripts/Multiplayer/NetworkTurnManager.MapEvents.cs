using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.98 — EVENTOS DEL MAPA: cada ambiente tiene el suyo. De vez en cuando se
    ///  AVISA al acabar un turno ("se oyen topos...") y al acabar el SIGUIENTE pasa,
    ///  durante la transición (nunca en mitad del turno de nadie). Regla de la sala:
    ///  <see cref="MatchRules.MapEvents"/>.
    /// </summary>
    public partial class NetworkTurnManager
    {
        private bool mapEventArmed;
        private int mapEventCooldown = 4;
        private int sandstormTurns;
        /// <summary>Para las pruebas: cuántos eventos han pasado y el último ambiente.</summary>
        public int MapEventsDone { get; private set; }
        public BiomeType? LastMapEvent { get; private set; }
        /// <summary>Para las pruebas: el próximo final de turno avisa seguro.</summary>
        public bool TestForceMapEvent;
        /// <summary>Para las pruebas: los desastres caen justo encima de una rata.</summary>
        public static bool TestDisasterOnRat;

        private static BiomeType CurrentBiomeType => BiomeManager.Instance != null && BiomeManager.Instance.Current != null ? BiomeManager.Instance.Current.type : BiomeType.Meadow;

        /// <summary>Al acabar cada turno (servidor).</summary>
        private void MapEventsTurnEndServer()
        {
            if (sandstormTurns > 0 && --sandstormTurns == 0) MapEventFxClientRpc(MapEventFx.SandEnd, Vector2.zero, 0f);
            // Un evento ya avisado pasa siempre (aunque luego se apague la regla)
            if (mapEventArmed)
            {
                mapEventArmed = false;
                var biome = CurrentBiomeType;
                LastMapEvent = biome;
                MapEventsDone++;
                AnnounceClientRpc(Ratms.UI.Loc.Pack(EventName(biome)), new Color(1f, 0.55f, 0.15f));
                StartCoroutine(MapEventRoutine(biome));
                chaosExtraTransition += biome == BiomeType.Factory || biome == BiomeType.Graveyard ? 6f : 5f;
                int alive = 0;
                foreach (var t in teams) if (TeamAlive(t)) alive++;
                mapEventCooldown = Mathf.Max(3, alive * 2 + Random.Range(0, 3));
                return;
            }
            if (!MatchRules.EffectiveMapEvents && !TestForceMapEvent) return;
            if (--mapEventCooldown > 0 && !TestForceMapEvent) return;
            if (!TestForceMapEvent && Random.value > 0.35f) return;
            TestForceMapEvent = false;
            mapEventArmed = true;
            AnnounceClientRpc(Ratms.UI.Loc.Pack(EventWarning(CurrentBiomeType)), new Color(1f, 0.8f, 0.4f));
        }

        private static string EventWarning(BiomeType b) => b switch
        {
            BiomeType.Meadow => "Se oye escarbar bajo tierra…",
            BiomeType.Sewer => "Algo se mueve en el agua…",
            BiomeType.Kitchen => "Huele a quemado…",
            BiomeType.Dump => "La montaña de basura cruje…",
            BiomeType.Arctic => "La nieve de arriba no aguanta más…",
            BiomeType.Desert => "Se levanta el viento del desierto…",
            BiomeType.Graveyard => "Las tumbas tiemblan…",
            BiomeType.Factory => "La prensa hidráulica se ha vuelto loca…",
            BiomeType.Hemicycle => "Se convoca una votación sorpresa…",
            BiomeType.Bar => "Un barril de cerveza se hincha…",
            BiomeType.Fair => "La noria chirría…",
            _ => "Algo se acerca…",
        };

        private static string EventName(BiomeType b) => b switch
        {
            BiomeType.Meadow => "¡TOPOS!",
            BiomeType.Sewer => "¡COCODRILOS!",
            BiomeType.Kitchen => "¡SE QUEMA LA COCINA!",
            BiomeType.Dump => "¡ALUD DE BASURA!",
            BiomeType.Arctic => "¡AVALANCHA!",
            BiomeType.Desert => "¡TORMENTA DE ARENA!",
            BiomeType.Graveyard => "¡LOS MUERTOS SE LEVANTAN!",
            BiomeType.Factory => "¡PRENSA HIDRÁULICA!",
            BiomeType.Hemicycle => "¡VOTACIÓN SORPRESA!",
            BiomeType.Bar => "¡REVIENTA EL BARRIL DE CERVEZA!",
            BiomeType.Fair => "¡SE SUELTA LA NORIA!",
            _ => "¡EVENTO!",
        };

        private IEnumerator MapEventRoutine(BiomeType b)
        {
            var t = FindFirstObjectByType<DestructibleTerrain>();
            if (t == null) yield break;
            float x0 = t.transform.position.x + 2.5f, x1 = t.transform.position.x + t.WorldSize.x - 2.5f;
            Vector2 Ground(float x) => new Vector2(x, Weather050.GroundBelow(x, t));
            Vector2 NearRat() { var r = new List<NetworkHealth>(LivingRats()); float x = r.Count > 0 ? r[Random.Range(0, r.Count)].BodyCenter.x + (TestDisasterOnRat ? 0f : Random.Range(-4f, 4f)) : Random.Range(x0, x1); return Ground(Mathf.Clamp(x, x0, x1)); }
            yield return new WaitForSeconds(0.6f);
            switch (b)
            {
                case BiomeType.Meadow:   // topos: corren bajo la hierba y salen de golpe
                    for (int i = 0; i < 6; i++) { StartCoroutine(MoleServer(NearRat())); yield return new WaitForSeconds(0.35f); }
                    break;
                case BiomeType.Sewer:    // cocodrilos: saltan del agua a por las ratas de la orilla
                {
                    var sea = WaterDeathZone.Current;
                    float wy = sea != null ? sea.SurfaceY : t.transform.position.y;
                    int bites = 0;
                    foreach (var h in new List<NetworkHealth>(LivingRats()))
                        if (h.BodyCenter.y < wy + 2.4f) { StartCoroutine(CrocServer(h)); bites++; yield return new WaitForSeconds(0.3f); }
                    if (bites == 0)   // nadie a mano: salta en mar abierto, a dar el susto
                    {
                        var low = new List<NetworkHealth>(LivingRats()); low.Sort((a, c) => a.BodyCenter.y.CompareTo(c.BodyCenter.y));
                        if (TestDisasterOnRat && low.Count > 0) { yield return CrocServer(low[0]); break; }
                        float x = Random.Range(x0, x1); for (int i = 0; i < 40 && DestructibleTerrain.IsSolidAtWorld(new Vector2(x, wy + 0.3f)); i++) x = Random.Range(x0 - 4f, x1 + 4f);
                        MapEventFxClientRpc(MapEventFx.Croc, new Vector2(x, wy + 1.6f), 0f);
                    }
                    break;
                }
                case BiomeType.Kitchen:  // se vuelca una sartén gigante
                    yield return PanServer(NearRat(), Ground);
                    break;
                case BiomeType.Dump:     // alud: neveras, ruedas y bolsas de punta a punta, y algún barril de propina
                {
                    float top = t.transform.position.y + t.WorldSize.y + 1f;
                    StartCoroutine(SweepServer(MapEventFx.Trash, x0, x1, Ground));
                    for (int i = 0; i < 2; i++) { yield return new WaitForSeconds(0.8f); var p = NearRat(); SpawnItemServer(ItemKind.Barrel, 0, new Vector2(p.x, Mathf.Min(top, p.y + 12f))); }
                    break;
                }
                case BiomeType.Arctic:   // avalancha: una pared de nieve de un lado a otro
                    yield return SweepServer(MapEventFx.Snow, x0, x1, Ground);
                    break;
                case BiomeType.Desert:   // tormenta de arena: viento a tope dos rondas
                {
                    int alive = 0;
                    foreach (var tt in teams) if (TeamAlive(tt)) alive++;
                    sandstormTurns = Mathf.Max(2, alive * 2);
                    Wind.Value = Random.value < 0.5f ? -1f : 1f;
                    MapEventFxClientRpc(1, Vector2.zero, Wind.Value);
                    break;
                }
                case BiomeType.Graveyard:   // los muertos se levantan, y huelen
                    for (int i = 0; i < 3; i++) { StartCoroutine(DeadServer(NearRat())); yield return new WaitForSeconds(0.95f); }
                    break;
                case BiomeType.Factory:  // la prensa: marca el sitio y baja
                    for (int i = 0; i < 3; i++) { StartCoroutine(PressServer(NearRat())); yield return new WaitForSeconds(1.25f); }
                    break;
                case BiomeType.Hemicycle:   // votación sorpresa: sale una de tres
                {
                    int vote = Random.Range(0, 3);
                    yield return new WaitForSeconds(0.8f);
                    if (vote == 0) { AnnounceClientRpc("Resultado: ¡TODOS CAMBIAN DE ESCAÑO!", new Color(1f, 0.85f, 0.3f)); SwapEveryoneServer(); }
                    else if (vote == 1)
                    {
                        AnnounceClientRpc("Resultado: ¡RECORTES! Todas pierden 15 de vida", new Color(1f, 0.5f, 0.3f));
                        foreach (var h in new List<NetworkHealth>(LivingRats())) h.ApplyDamageServer(Mathf.Min(15, Mathf.Max(0, h.CurrentHealth.Value - 1)), h.BodyCenter, DamageType.Generic);
                    }
                    else
                    {
                        AnnounceClientRpc("Resultado: ¡SUBVENCIÓN! Todas ganan 20 de vida", new Color(0.5f, 1f, 0.5f));
                        foreach (var h in new List<NetworkHealth>(LivingRats())) h.HealServer(20);
                    }
                    break;
                }
                case BiomeType.Bar:      // revienta un barril de cerveza enorme
                {
                    var p = NearRat();
                    MapEventFxClientRpc(2, p, 0f);
                    yield return new WaitForSeconds(0.5f);
                    ServerBlast(p, 3f, 35, 12f, big: true);
                    break;
                }
                case BiomeType.Fair:     // la noria suelta cruza el mapa rodando
                {
                    bool fromLeft = Random.value < 0.5f;
                    float speed = 7f, dir = fromLeft ? 1f : -1f;
                    float xs = fromLeft ? x0 - 1f : x1 + 1f, xe = fromLeft ? x1 + 1f : x0 - 1f;
                    float duration = Mathf.Abs(xe - xs) / speed;
                    MapEventFxClientRpc(3, new Vector2(xs, 0f), dir * speed);
                    float lastHit = xs;
                    for (float tt = 0f; tt < duration; tt += Time.deltaTime)
                    {
                        float x = xs + dir * speed * tt;
                        if (Mathf.Abs(x - lastHit) > 0.9f && x > x0 - 0.5f && x < x1 + 0.5f)
                        {
                            lastHit = x;
                            ServerBlast(Ground(x) + Vector2.up * 0.6f, 1.3f, 10, 9f);
                        }
                        yield return null;
                    }
                    break;
                }
            }
        }

        /// <summary>Lo que se ve de los eventos en cada PC (lo que no es una explosión normal).</summary>
        [ClientRpc]
        private void MapEventFxClientRpc(byte kind, Vector2 at, float value)
        {
            MapEventFx.Play(kind, at, value);
        }

        /// <summary>Viento de la tormenta de arena: mientras dure, siempre a tope.</summary>
        private bool SandstormWind(out float wind)
        {
            wind = Wind.Value >= 0f ? 1f : -1f;
            return sandstormTurns > 0;
        }
    }
}
