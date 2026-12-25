using Ratms.UI;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  MODOS DE JUEGO (0.25) — la parte de la partida.
    ///   • Fuertes: lo hacen el terreno (TerrainGenerator.FortShape) y las
    ///     apariciones (cada equipo en su mitad).
    ///   • Colina: bandera en el centro; quien ACABA su turno con una rata
    ///     junto a ella suma un punto. Gana quien llegue a <see cref="HillTarget"/>.
    ///   • Duelo: una rata por equipo y, cada turno, un arma al azar (la única con munición).
    ///   • Minas: al empezar, el mapa se siembra de minas.
    ///   • Barra libre: munición infinita (MatchRules.DefaultAmmo).
    /// </summary>
    public partial class NetworkTurnManager
    {
        public const float HillRadius = 2.6f;
        public const int HillTarget = 5;

        /// <summary>Modo de esta partida (lo ven todos).</summary>
        public readonly NetworkVariable<byte> GameModeNet = new(0);
        public GameMode CurrentGame => (GameMode)GameModeNet.Value;
        /// <summary>Colina: dónde está la bandera.</summary>
        public readonly NetworkVariable<Vector2> HillPos = new(Vector2.zero);
        /// <summary>Colina: puntos por equipo (índice = TeamIndex).</summary>
        public NetworkList<int> HillScore;

        private static readonly WeaponsMenuUI.WeaponId[] DuelPool =
        {
            WeaponsMenuUI.WeaponId.Bazooka, WeaponsMenuUI.WeaponId.Grenade, WeaponsMenuUI.WeaponId.Dynamite,
            WeaponsMenuUI.WeaponId.Shotgun, WeaponsMenuUI.WeaponId.ClusterBomb, WeaponsMenuUI.WeaponId.AirStrike,
            WeaponsMenuUI.WeaponId.Napalm, WeaponsMenuUI.WeaponId.Flamethrower, WeaponsMenuUI.WeaponId.MachineGun,
            WeaponsMenuUI.WeaponId.Sniper, WeaponsMenuUI.WeaponId.Bow, WeaponsMenuUI.WeaponId.Mortar,
            WeaponsMenuUI.WeaponId.Pigeon, WeaponsMenuUI.WeaponId.RatBomb, WeaponsMenuUI.WeaponId.Bat,
            WeaponsMenuUI.WeaponId.Bayonet, WeaponsMenuUI.WeaponId.GasCan, WeaponsMenuUI.WeaponId.HolyCheese,
            WeaponsMenuUI.WeaponId.Banana, WeaponsMenuUI.WeaponId.Molotov, WeaponsMenuUI.WeaponId.Fireball, WeaponsMenuUI.WeaponId.Homing,
            WeaponsMenuUI.WeaponId.Anvil, WeaponsMenuUI.WeaponId.RabidRat, WeaponsMenuUI.WeaponId.GrannyRat, WeaponsMenuUI.WeaponId.Pistol,
            WeaponsMenuUI.WeaponId.FirePunch, WeaponsMenuUI.WeaponId.Mole,
            WeaponsMenuUI.WeaponId.WaterGun, WeaponsMenuUI.WeaponId.WaterBalloon,   // 0.41
        };

        partial void ModesAwake() => HillScore = new NetworkList<int>();

        partial void ModesOnSpawn()
        {
            if (GetComponent<ModeVisuals>() == null) gameObject.AddComponent<ModeVisuals>();
            if (IsServer) GameModeNet.Value = (byte)MatchRules.EffectiveGame;
            if (IsServer) DeathBlastNet.Value = MatchRules.EffectiveDeathBlast;   // 0.41
        }

        partial void ModesOnGameStart()
        {
            HillScore.Clear();
            for (int i = 0; i < MatchRules.MaxTeams; i++) HillScore.Add(0);
            var gen = FindFirstObjectByType<TerrainGenerator>();
            var terrain = FindFirstObjectByType<DestructibleTerrain>();
            switch (CurrentGame)
            {
                case GameMode.Colina:
                    if (gen != null && terrain != null)
                    {
                        float cx = terrain.transform.position.x + terrain.WorldSize.x * 0.5f;
                        var s = gen.GetSurfaceWorldPos(cx, 60);
                        // 0.99.17: si el centro es una charca, la bandera va a la orilla más cercana (salía bajo el agua y ahogaba)
                        float dry = (WaterDeathZone.Current != null ? WaterDeathZone.Current.SurfaceY : -999f) + 1.5f;
                        for (float d = 1.5f; d < terrain.WorldSize.x * 0.45f && (!s.HasValue || s.Value.y < dry); d += 1.5f)
                        {
                            var a = gen.GetSurfaceWorldPos(cx - d, 20); if (a.HasValue && a.Value.y >= dry) { s = a; break; }
                            var b = gen.GetSurfaceWorldPos(cx + d, 20); if (b.HasValue && b.Value.y >= dry) { s = b; break; }
                        }
                        if (TerrainGenerator.HillSpot is Vector2Int hs) s = terrain.transform.position + new Vector3(hs.x + 0.5f, hs.y + 1f) / terrain.PixelsPerUnit;   // 0.99.25: el llano que se guardó al hacer el mapa
                        HillPos.Value = s.HasValue ? (Vector2)s.Value : new Vector2(cx, terrain.transform.position.y + terrain.WorldSize.y * 0.5f);
                        if (s.HasValue) StartCoroutine(HillBuild((Vector2)s.Value));   // 0.99.25: una cima con sacos
                    }
                    AnnounceClientRpc(Loc.Pack("¡REY DE LA COLINA!\nAcaba tu turno junto a la bandera ({0} puntos para ganar)", HillTarget), new Color(1f, 0.85f, 0.3f));
                    break;
                case GameMode.Minas:
                    PlantMinesServer(gen, terrain);
                    AnnounceClientRpc("¡CAMPO DE MINAS!\nPisa con cuidado", new Color(1f, 0.55f, 0.3f));
                    break;
                case GameMode.Duelo:
                    AnnounceClientRpc("¡DUELO!\nUn arma al azar en cada turno", new Color(1f, 0.85f, 0.3f));
                    break;
                case GameMode.Fuertes:
                    AnnounceClientRpc("¡FUERTES!\nCada equipo en su castillo", new Color(1f, 0.85f, 0.3f));
                    break;
                case GameMode.BarraLibre:
                    AnnounceClientRpc("¡BARRA LIBRE!\nMunición infinita", new Color(1f, 0.85f, 0.3f));
                    break;
                case GameMode.Caos:
                    ChaosStartServer();   // 0.84: las cartas hacen de cartel
                    break;
                case GameMode.Escasez:
                    // 0.41: un par de cajas ya en el suelo para que haya carrera desde el principio.
                    for (int i = 0; i < 2; i++) DropRandomCrateServer();
                    AnnounceClientRpc("¡ESCASEZ!\nLas armas caen del cielo: ¡a por las cajas!", new Color(1f, 0.85f, 0.3f));
                    break;
            }
            PunishStartServer();   // 0.97: el castigo que eligió el que perdió la partida anterior
        }

        private void PlantMinesServer(TerrainGenerator gen, DestructibleTerrain terrain)
        {
            if (gen == null || terrain == null) return;
            var avoid = new System.Collections.Generic.List<Vector3>();
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None)) avoid.Add(m.transform.position);
            int count = Mathf.Clamp(Mathf.RoundToInt(terrain.WorldSize.x / 3.2f), 6, 18);
            for (int i = 0; i < count; i++)
            {
                var p = gen.GetRandomValidSpawnWorld(avoid, 2.6f);
                if (!p.HasValue) break;
                avoid.Add(p.Value);
                NetworkTrenchArsenal.SpawnLooseServer(NetworkGadget.Kind.Mine, (Vector2)p.Value + Vector2.up * 0.25f);
            }
        }

        partial void ModesOnTurnBegin()
        {
            ChaosTurnBeginServer();   // 0.84
            GradualTurnBeginServer();   // 0.99.13
            if (CurrentGame != GameMode.Duelo || CurrentTeam.Value < 0) return;
            int team = CurrentTeam.Value;
            var pick = DuelPool[Random.Range(0, DuelPool.Length)];
            if (pick == WeaponsMenuUI.WeaponId.HolyCheese && Random.value < 0.6f) pick = WeaponsMenuUI.WeaponId.Bazooka;   // rarita
            for (int w = 0; w < WeaponCount; w++)
            {
                var id = (WeaponsMenuUI.WeaponId)w;
                bool movement = id == WeaponsMenuUI.WeaponId.Rope || id == WeaponsMenuUI.WeaponId.Shovel;
                SetAmmoServer(team, id, id == pick ? 1 : movement ? -1 : 0);
            }
            AnnounceClientRpc(Loc.Pack("Arma del duelo: {0}", WeaponsMenuUI.ShortNameEs(pick)), new Color(1f, 0.85f, 0.3f));
            DuelWeaponClientRpc((int)pick, CurrentRatId.Value);
        }

        public void SetAmmoServer(int team, WeaponsMenuUI.WeaponId w, int n)   // 0.50: también lo usa el Recorte de presupuesto
        {
            if (team < 0 || w == WeaponsMenuUI.WeaponId.None) return;
            int i = team * WeaponCount + (int)w;
            while (Ammo.Count <= i) Ammo.Add(StartAmmo((WeaponsMenuUI.WeaponId)(Ammo.Count % WeaponCount)));
            Ammo[i] = n;
        }

        /// <summary>Duelo: el dueño de la rata del turno se pone el arma sorteada en la mano.</summary>
        [ClientRpc]
        private void DuelWeaponClientRpc(int weapon, ulong ratId)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.SpawnManager == null || !nm.SpawnManager.SpawnedObjects.TryGetValue(ratId, out var no) || !no.IsOwner) return;
            var menu = no.GetComponentInChildren<WeaponsMenuUI>();
            if (menu != null) menu.SelectedIndexNet.Value = weapon;
        }

        /// <summary>0.99.25: levanta la cima, le pone sacos a los lados y clava la bandera arriba.</summary>
        private System.Collections.IEnumerator HillBuild(Vector2 foot)
        {
            var land = NetworkDestructibleTerrain.Instance; if (land == null) yield break;
            land.ServerMound(foot, HillRadius * 2f + 0.6f, 1.05f); yield return new WaitForSeconds(0.3f);
            for (int s = -1; s <= 1; s += 2) { float? g = GroundBelow(new Vector2(foot.x + s * 1.75f, foot.y + 2f), 3f); if (g.HasValue) land.ServerSandbags(new Vector2(foot.x + s * 1.75f, g.Value + 0.14f), 0.9f, 0.5f); }
            HillSettle();
        }
        /// <summary>La bandera baja con el suelo si se lo vuelan (nunca hasta el agua).</summary>
        private void HillSettle()
        {
            float? g = GroundBelow(HillPos.Value + Vector2.up * 1.6f, 9f); float sea = WaterDeathZone.Current != null ? WaterDeathZone.Current.SurfaceY : -999f;
            if (g.HasValue && g.Value > sea + 0.3f && Mathf.Abs(g.Value - HillPos.Value.y) > 0.05f) HillPos.Value = new Vector2(HillPos.Value.x, g.Value);
        }
        private static float? GroundBelow(Vector2 from, float reach) { for (float d = 0f; d < reach; d += 0.05f) if (DestructibleTerrain.IsSolidAtWorld(from + Vector2.down * d)) return from.y - d; return null; }

        /// <summary>Colina: al acabar el turno de un equipo, punto si tiene una rata junto a la bandera.</summary>
        private bool ModesOnTurnEnd(int teamIndex)
        {
            if (CurrentGame != GameMode.Colina || teamIndex < 0 || GameEnded.Value) return false;
            var team = teams.Find(t => t.index == teamIndex);
            if (team == null || !TeamAlive(team)) return false;
            HillSettle(); bool onHill = false;
            foreach (var r in team.rats)
            {
                if (!IsAlive(r)) continue;
                var h = r.GetComponent<NetworkHealth>();
                if (h != null && Vector2.Distance(h.BodyCenter, HillPos.Value) <= HillRadius) { onHill = true; break; }
            }
            if (!onHill) return false;
            while (HillScore.Count <= teamIndex) HillScore.Add(0);
            HillScore[teamIndex] = HillScore[teamIndex] + 1;
            int pts = HillScore[teamIndex];
            AnnounceClientRpc(Loc.Pack("¡{0} domina la colina! ({1}/{2})", TeamDisplayName(teamIndex, translate: false), pts, HillTarget), new Color(1f, 0.85f, 0.3f));
            if (pts >= HillTarget) { EndWithWinnerServer(team); return true; }
            return false;
        }

        /// <summary>Fin de partida con un ganador concreto (lo usa la Colina).</summary>
        private void EndWithWinnerServer(Team t)
        {
            if (GameEnded.Value) return;
            CurrentTurnClientId.Value = ulong.MaxValue;
            CurrentRatId.Value = ulong.MaxValue;
            CurrentTeam.Value = -1;
            TurnTimeRemaining.Value = 0f;
            InTransition.Value = false;
            gameStarted = false;
            WinnerTeam.Value = t.index;
            WinnerClientId.Value = t.owner;
            StatsSendServer();
            GameEnded.Value = true;
        }
    }

    /// <summary>
    ///  Lo que se VE de los modos en cada PC: la bandera y su círculo en la
    ///  Colina, el marcador y una etiqueta con el modo.
    /// </summary>
    public class ModeVisuals : MonoBehaviour
    {
        private NetworkTurnManager tm;
        private HillShow show;   // 0.99.25
        private GUIStyle style;

        private void Awake() => tm = GetComponent<NetworkTurnManager>();

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: NetworkTurnManager.Modes.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (tm == null || !tm.IsSpawned) return;
            bool hill = tm.CurrentGame == GameMode.Colina && tm.HillPos.Value != Vector2.zero;
            if (hill && show == null) show = HillShow.Create(tm); else if (!hill && show != null) Destroy(show.gameObject);
        }
        private void OnDestroy() { if (show != null) Destroy(show.gameObject); }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: NetworkTurnManager.Modes.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (FinalCut.Active) return;   // 0.99.13: el golpe final, limpio
            if (tm == null || !tm.IsSpawned || tm.CurrentGame == GameMode.Normal || tm.GameEnded.Value) return;
            TrenchGUI.Begin();
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { fontSize = 21, alignment = TextAnchor.UpperLeft, font = Flat.Body.font, normal = { textColor = Color.white } };
            string text = Loc.T("Modo") + ": " + Loc.T(MatchRules.GameName(tm.CurrentGame));
            if (tm.CurrentGame == GameMode.Colina)
            {
                var sb = new System.Text.StringBuilder(text).Append("   ·   ");
                for (int i = 0; i < tm.HillScore.Count; i++)
                {
                    if (i >= tm.TeamNames.Count) break;
                    sb.Append(tm.TeamDisplayName(i)).Append(' ').Append(tm.HillScore[i]).Append("   ");
                }
                sb.Append(Loc.F("(meta {0})", NetworkTurnManager.HillTarget));
                text = sb.ToString();
            }
            GUI.Label(new Rect(14f, 34f, 900f, 30f), text, style);
            TrenchGUI.End();
        }
    }
}
