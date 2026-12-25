using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  ECONOMÍA DE ARMAS (parte del NetworkTurnManager):
    ///   • MUNICIÓN por equipo y arma (<see cref="Ammo"/>, -1 = infinita).
    ///   • CAJAS que caen en paracaídas al empezar algunos turnos: armas,
    ///     botiquín o… trampa. Se cogen pasando por encima.
    ///   • BARRILES de gasolina repartidos por el mapa que revientan (en
    ///     cadena) cuando les alcanza una explosión.
    ///   • "CAMBIAR RATA": eliges qué rata de tu equipo juega el próximo
    ///     turno, pero gastas el turno actual.
    ///
    ///  Las cajas y barriles NO son objetos de red: el servidor decide y avisa
    ///  por ClientRpc (aparece / desaparece) y cada cliente los dibuja y los
    ///  deja caer igual (el terreno es idéntico en todos). Las decisiones
    ///  (coger, explotar) solo las toma el servidor.
    /// </summary>
    public partial class NetworkTurnManager
    {
        public const int WeaponCount = WeaponsMenuUI.Count;   // WeaponsMenuUI.WeaponId 0..12

        /// <summary>Munición: índice = equipo × WeaponCount + arma. -1 = infinita.</summary>
        public NetworkList<int> Ammo;

        partial void ItemsAwake() => Ammo = new NetworkList<int>();

        /// <summary>Balas que le quedan a un equipo de un arma (-1 = infinitas).</summary>
        public int AmmoOf(int team, WeaponsMenuUI.WeaponId w)
        {
            if (w == WeaponsMenuUI.WeaponId.None || team < 0) return -1;
            int i = team * WeaponCount + (int)w;
            return Ammo != null && i < Ammo.Count ? Ammo[i] : StartAmmo(w);
        }

        public bool HasAmmo(int team, WeaponsMenuUI.WeaponId w) => AmmoOf(team, w) != 0;

        /// <summary>El dueño de la rata del turno avisa de que ha gastado un arma.</summary>
        [ServerRpc(RequireOwnership = false)]
        public void ConsumeAmmoServerRpc(int weapon, ServerRpcParams rpc = default)
        {
            if (!IsTurnOf(rpc.Receive.SenderClientId) && !(InTransition.Value && LastTurnRat != null && LastTurnRat.OwnerClientId == rpc.Receive.SenderClientId)) return;
            var rat = CurrentRat != null ? CurrentRat : LastTurnRat;
            if (rat == null) return;
            AddAmmoServer(rat.TeamIndex.Value, (WeaponsMenuUI.WeaponId)weapon, -1);
        }

        /// <summary>(Solo PRUEBAS, servidor) Da munición a un equipo.</summary>
        public void TestGiveAmmo(int team, WeaponsMenuUI.WeaponId w, int n) => AddAmmoServer(team, w, n);

        private void AddAmmoServer(int team, WeaponsMenuUI.WeaponId w, int delta)
        {
            if (team < 0 || w == WeaponsMenuUI.WeaponId.None) return;
            int i = team * WeaponCount + (int)w;
            while (Ammo.Count <= i) Ammo.Add(StartAmmo((WeaponsMenuUI.WeaponId)(Ammo.Count % WeaponCount)));
            if (Ammo[i] < 0) return;   // infinita
            Ammo[i] = Mathf.Max(0, Ammo[i] + delta);
        }

        private void InitAmmoServer()
        {
            Ammo.Clear();
            int maxTeam = 0;
            foreach (var t in teams) maxTeam = Mathf.Max(maxTeam, t.index + 1);
            for (int t = 0; t < maxTeam; t++)
                for (int w = 0; w < WeaponCount; w++)
                    Ammo.Add(StartAmmo((WeaponsMenuUI.WeaponId)w));
        }

        // =========================================================
        //  CAMBIAR RATA
        // =========================================================
        /// <summary>
        ///  Usar "Cambiar rata": la rata indicada (o la siguiente del equipo si
        ///  es 0) jugará el PRÓXIMO turno del equipo. Cuesta el turno actual.
        /// </summary>
        [ServerRpc(RequireOwnership = false)]
        public void SelectRatServerRpc(ulong targetRatId, ServerRpcParams rpc = default)
        {
            var cur = CurrentRat;
            if (cur == null || !IsTurnOf(rpc.Receive.SenderClientId)) return;
            var team = teams.Find(t => t.rats.Contains(cur));
            if (team == null || AmmoOf(team.index, WeaponsMenuUI.WeaponId.SelectRat) == 0) return;

            NetworkPlayerMovement target = targetRatId != 0 ? FindRat(targetRatId) : null;
            if (target == null || !team.rats.Contains(target) || target == cur || !IsAlive(target))
            {
                // Sin objetivo válido: la siguiente viva que no sea la actual.
                int start = team.rats.IndexOf(cur);
                for (int k = 1; k < team.rats.Count && target == null; k++)
                {
                    var r = team.rats[(start + k) % team.rats.Count];
                    if (r != cur && IsAlive(r)) target = r;
                }
            }
            if (target == null) return;
            team.forcedRat = target;
            AddAmmoServer(team.index, WeaponsMenuUI.WeaponId.SelectRat, -1);
            AnnounceClientRpc(Ratms.UI.Loc.Pack("¡{0} toma el relevo!", target.RatName.Value), TurnHUD.TeamTextColor(team.index));
            AdvanceTurnServer();
        }

        // =========================================================
        //  CAJAS Y BARRILES
        // =========================================================
        /// <summary>(Servidor) Aviso grande para todos (lo usan otros scripts: mutilaciones...).</summary>
        public void AnnounceServer(string text, Color color)
        {
            if (IsServer) AnnounceClientRpc(text, color);
        }

        public enum ItemKind : byte { WeaponCrate, HealthCrate, Barrel }

        private class Item
        {
            public int id;
            public ItemKind kind;
            public byte content;
            public Vector2 pos;
            public float fall;
            public bool landed, gone;
            public GameObject view;          // dibujo local
            public GameObject chute;
            // 0.99.23: barriles que ruedan y arden, cajas con peso
            public float ang, vx, boomAt, nextFx, nextHiss, squash, squashVel, bornAt; public bool rolling;
            public SpriteRenderer body; public BoxCollider2D box; public NetworkPlayerMovement pusher; public HashSet<NetworkHealth> hit;
        }

        private readonly Dictionary<int, Item> items = new();
        private int nextItemId = 1;
        private readonly List<(float at, Vector2 pos)> pendingBlasts = new();
        private WaterDeathZone waterZone;

        // Contenido de las cajas de armas
        private static readonly (WeaponsMenuUI.WeaponId w, int n, string text)[] CrateLoot =
        {
            (WeaponsMenuUI.WeaponId.Grenade, 2, "+2 Granadas"),
            (WeaponsMenuUI.WeaponId.Dynamite, 1, "+1 Dinamita"),
            (WeaponsMenuUI.WeaponId.Teleport, 1, "+1 Teletransporte"),
            (WeaponsMenuUI.WeaponId.SelectRat, 1, "+1 Cambiar rata"),
            (WeaponsMenuUI.WeaponId.Grenade, 1, "+1 Granada"),
            (WeaponsMenuUI.WeaponId.Flamethrower, 1, "+1 Lanzallamas"),
            (WeaponsMenuUI.WeaponId.ClusterBomb, 1, "+1 Bomba de racimo"),
            (WeaponsMenuUI.WeaponId.AirStrike, 1, "+1 Ataque aéreo"),
            (WeaponsMenuUI.WeaponId.Napalm, 1, "+1 Napalm aéreo"),
            // 0.21 — arsenal de trinchera
            (WeaponsMenuUI.WeaponId.RatBomb, 1, "+1 Rata-bomba"),
            // 0.28
            (WeaponsMenuUI.WeaponId.Meteors, 1, "+1 Lluvia de meteoritos"),
            (WeaponsMenuUI.WeaponId.Stampede, 1, "+1 Estampida"),
            (WeaponsMenuUI.WeaponId.Scales, 1, "+1 Balanza de la justicia"),
            (WeaponsMenuUI.WeaponId.Banana, 1, "+1 Plátano bomba"),
            (WeaponsMenuUI.WeaponId.Homing, 1, "+1 Misil teledirigido"),
            (WeaponsMenuUI.WeaponId.Medkit, 1, "+1 Botiquín"),
            (WeaponsMenuUI.WeaponId.GrannyRat, 1, "+1 Abuela rata"),
            (WeaponsMenuUI.WeaponId.Anvil, 1, "+1 Yunque"),
            (WeaponsMenuUI.WeaponId.Mine, 2, "+2 Minas"),
            (WeaponsMenuUI.WeaponId.Pigeon, 1, "+1 Paloma bomba"),
            (WeaponsMenuUI.WeaponId.Mortar, 1, "+1 Mortero"),
            (WeaponsMenuUI.WeaponId.GasCan, 1, "+1 Bidón de gas"),
            (WeaponsMenuUI.WeaponId.Cheese, 1, "+1 Queso apestoso"),
            (WeaponsMenuUI.WeaponId.Sniper, 1, "+1 Francotirador"),
            (WeaponsMenuUI.WeaponId.Bow, 2, "+2 Flechas"),
            (WeaponsMenuUI.WeaponId.Sandbags, 1, "+1 Sacos terreros"),
            // 0.41 — agua
            (WeaponsMenuUI.WeaponId.WaterGun, 1, "+1 Pistola de agua"),
            (WeaponsMenuUI.WeaponId.WaterBalloon, 2, "+2 Globos de agua"),
            (WeaponsMenuUI.WeaponId.HolyCheese, 1, "¡BOMBA BÍBLICA DE QUESO!"),   // la rara: sale lo mismo que las demás, pero solo hay UNA entrada
        };
        private const byte TrapContent = 250;

        /// <summary>(Prueba) dónde está el primer objeto de ese tipo que siga en el mapa.</summary>
        public Vector2? TestItemPosition(ItemKind kind)
        {
            foreach (var it in items.Values) if (it.kind == kind && !it.gone) return it.pos;
            return null;
        }

        /// <summary>(Prueba) cuántas cajas/barriles quedan.</summary>
        public int ItemCount(ItemKind kind)
        {
            int n = 0;
            foreach (var it in items.Values) if (it.kind == kind && !it.gone) n++;
            return n;
        }

        partial void ItemsOnSpawn()
        {
            if (IsServer) NetworkDestructibleTerrain.OnServerExplosion += OnServerExplosion;
        }

        partial void ItemsOnDespawn()
        {
            NetworkDestructibleTerrain.OnServerExplosion -= OnServerExplosion;
            foreach (var it in items.Values) DestroyView(it);
            items.Clear(); HangsClear();
        }

        partial void ItemsOnGameStart()
        {
            GradualStartServer();   // 0.99.13: antes de repartir la munición
            BeastsStartServer();   // 1.0
            SkyStartServer();
            InitAmmoServer();
            if (MatchRules.Mode == MatchMode.Practice) return;
            // Barriles repartidos por el mapa, lejos de las ratas.
            var gen = FindFirstObjectByType<TerrainGenerator>();
            if (gen == null) return;
            var avoid = new List<Vector3>();
            foreach (var t in teams) foreach (var r in t.rats) if (r != null) avoid.Add(r.transform.position);
            for (int i = 0; i < MatchRules.EffectiveBarrels; i++)
            {
                var p = gen.GetRandomValidSpawnWorld(avoid, 3f);
                if (!p.HasValue) break;
                avoid.Add(p.Value);
                SpawnItemServer(ItemKind.Barrel, 0, (Vector2)p.Value + Vector2.up * 0.05f);
            }
            HangsStartServer(avoid);   // 0.99.21
        }

        partial void ItemsOnTurnBegin()
        {
            if (MatchRules.Mode == MatchMode.Practice) return;
            bool scarce = CurrentGame == GameMode.Escasez;
            // 0.41 ESCASEZ: las armas salen de las cajas → caen casi cada turno,
            // caben más a la vez y a veces llegan dos.
            int maxCrates = scarce ? 6 : 3;
            float chance = scarce ? Mathf.Max(0.85f, MatchRules.CrateChance) : MatchRules.CrateChance;
            if (ItemCount(ItemKind.WeaponCrate) + ItemCount(ItemKind.HealthCrate) >= maxCrates) return;
            if (Random.value > chance) return;
            DropRandomCrateServer();
            if (scarce && Random.value < 0.35f && ItemCount(ItemKind.WeaponCrate) + ItemCount(ItemKind.HealthCrate) < maxCrates)
                DropRandomCrateServer();
        }

        /// <summary>
        ///  0.41 — Caja del modo ESCASEZ: cualquier arma del arsenal (no solo
        ///  las de la lista normal). El contenido va como 100 + arma.
        /// </summary>
        private const byte ScarceContentBase = 100;

        // ------------------------------------------------------------------
        //  0.98 — CAJAS LEGENDARIAS: muy raras, doradas y con chispas; traen TRES
        //  armas bestias y absurdas (una de cada). Contenido 200..249.
        // ------------------------------------------------------------------
        private const byte LegendaryContentBase = 200;
        public const float LegendaryChance = 0.05f;
        public static readonly WeaponsMenuUI.WeaponId[] LegendaryLoot =
        {
            WeaponsMenuUI.WeaponId.HolyCheese, WeaponsMenuUI.WeaponId.Meteors, WeaponsMenuUI.WeaponId.Earthquake,
            WeaponsMenuUI.WeaponId.Stampede, WeaponsMenuUI.WeaponId.MineStrike, WeaponsMenuUI.WeaponId.GrannyRat,
            WeaponsMenuUI.WeaponId.RatCannon, WeaponsMenuUI.WeaponId.Hornets, WeaponsMenuUI.WeaponId.Anvil,
            WeaponsMenuUI.WeaponId.Fireworks, WeaponsMenuUI.WeaponId.Promise, WeaponsMenuUI.WeaponId.Budget,
            WeaponsMenuUI.WeaponId.Moab, WeaponsMenuUI.WeaponId.Worm, WeaponsMenuUI.WeaponId.HeliGun,   // 0.99.6
        };
        public static bool IsLegendary(byte content) => content >= LegendaryContentBase && content < TrapContent;
        /// <summary>Para las pruebas: la próxima caja que caiga será legendaria / la próxima que se abra traerá la ficha pirata.</summary>
        public static bool TestForceLegendary, TestForcePirate;
        /// <summary>Para las pruebas: suelta una caja de armas (normal o legendaria) en un punto.</summary>
        public void TestDropCrateAt(Vector2 at, bool legendary) => SpawnItemServer(ItemKind.WeaponCrate, legendary ? (byte)(LegendaryContentBase + 3) : (byte)0, at);
        private static readonly WeaponsMenuUI.WeaponId[] ScarceLoot =
        {
            // Las de siempre salen más (dos entradas): que haya con qué pelear.
            WeaponsMenuUI.WeaponId.Bazooka, WeaponsMenuUI.WeaponId.Bazooka, WeaponsMenuUI.WeaponId.Grenade, WeaponsMenuUI.WeaponId.Grenade,
            WeaponsMenuUI.WeaponId.Shotgun, WeaponsMenuUI.WeaponId.Shotgun, WeaponsMenuUI.WeaponId.Dynamite, WeaponsMenuUI.WeaponId.Teleport,
            WeaponsMenuUI.WeaponId.ClusterBomb, WeaponsMenuUI.WeaponId.Flamethrower, WeaponsMenuUI.WeaponId.MachineGun,
            WeaponsMenuUI.WeaponId.AirStrike, WeaponsMenuUI.WeaponId.Napalm, WeaponsMenuUI.WeaponId.RatBomb, WeaponsMenuUI.WeaponId.Mine,
            WeaponsMenuUI.WeaponId.Pigeon, WeaponsMenuUI.WeaponId.Mortar, WeaponsMenuUI.WeaponId.GasCan, WeaponsMenuUI.WeaponId.Cheese,
            WeaponsMenuUI.WeaponId.Bayonet, WeaponsMenuUI.WeaponId.Shovel, WeaponsMenuUI.WeaponId.Sandbags, WeaponsMenuUI.WeaponId.Sniper,
            WeaponsMenuUI.WeaponId.Bow, WeaponsMenuUI.WeaponId.Banana, WeaponsMenuUI.WeaponId.Molotov, WeaponsMenuUI.WeaponId.Fireball,
            WeaponsMenuUI.WeaponId.Homing, WeaponsMenuUI.WeaponId.Anvil, WeaponsMenuUI.WeaponId.MineStrike, WeaponsMenuUI.WeaponId.Earthquake,
            WeaponsMenuUI.WeaponId.RabidRat, WeaponsMenuUI.WeaponId.GrannyRat, WeaponsMenuUI.WeaponId.StinkRat, WeaponsMenuUI.WeaponId.Mole,
            WeaponsMenuUI.WeaponId.Pistol, WeaponsMenuUI.WeaponId.FirePunch, WeaponsMenuUI.WeaponId.Kamikaze, WeaponsMenuUI.WeaponId.Medkit,
            WeaponsMenuUI.WeaponId.SuperJump, WeaponsMenuUI.WeaponId.Parachute, WeaponsMenuUI.WeaponId.Blowtorch, WeaponsMenuUI.WeaponId.Drill,
            WeaponsMenuUI.WeaponId.Girder, WeaponsMenuUI.WeaponId.WaterGun, WeaponsMenuUI.WeaponId.WaterBalloon, WeaponsMenuUI.WeaponId.WaterBalloon,
            // Las gordas, una sola vez (raras)
            WeaponsMenuUI.WeaponId.HolyCheese, WeaponsMenuUI.WeaponId.Meteors, WeaponsMenuUI.WeaponId.Stampede, WeaponsMenuUI.WeaponId.Scales,
        };

        /// <summary>0.50: arma al azar para una caja de Escasez (las de siempre y las nuevas ya hechas).</summary>
        private static WeaponsMenuUI.WeaponId PickScarce()
        {
            var all = new List<WeaponsMenuUI.WeaponId>(ScarceLoot);
            foreach (var w in Arsenal050.ReadyIds()) { all.Add(w); if (!Arsenal050.CrateOnly(w)) all.Add(w); }
            return all[Random.Range(0, all.Count)];
        }

        /// <summary>0.50: un arma nueva al azar (la caja misteriosa sale la mitad de veces que las demás).</summary>
        private static WeaponsMenuUI.WeaponId? PickNew050()
        {
            var all = new List<WeaponsMenuUI.WeaponId>();
            foreach (var w in Arsenal050.ReadyIds()) { all.Add(w); if (!Arsenal050.CrateOnly(w)) all.Add(w); }
            return all.Count > 0 ? all[Random.Range(0, all.Count)] : (WeaponsMenuUI.WeaponId?)null;
        }

        /// <summary>Cuántas trae una caja de Escasez: de las de tirar muchas, dos.</summary>
        private static int ScarceAmount(WeaponsMenuUI.WeaponId w) =>
            w == WeaponsMenuUI.WeaponId.Grenade || w == WeaponsMenuUI.WeaponId.Shotgun || w == WeaponsMenuUI.WeaponId.Bazooka
            || w == WeaponsMenuUI.WeaponId.Mine || w == WeaponsMenuUI.WeaponId.Bow || w == WeaponsMenuUI.WeaponId.Pistol
            || w == WeaponsMenuUI.WeaponId.WaterBalloon ? 2 : 1;

        /// <summary>Deja caer una caja al azar desde el cielo sobre un sitio pisable.</summary>
        /// <param name="trapChance">0.84: la "Lluvia de cajas" del Caos trae más trampas.</param>
        /// <param name="quiet">sin cartel (cuando caen varias a la vez).</param>
        public void DropRandomCrateServer(float trapChance = 0.12f, bool quiet = false)
        {
            var gen = FindFirstObjectByType<TerrainGenerator>();
            var terrain = FindFirstObjectByType<DestructibleTerrain>();
            if (gen == null || terrain == null) return;
            var p = gen.GetRandomValidSpawnWorld(null, 0f);
            if (!p.HasValue) return;
            float top = Mathf.Min(terrain.transform.position.y + terrain.WorldSize.y - 0.5f, p.Value.y + 7f);
            bool health = Random.value < 0.3f;
            byte content = health ? (byte)0 : Random.value < trapChance ? TrapContent : (byte)Random.Range(0, CrateLoot.Length);
            for (int i = 0; i < 40 && !health && content != TrapContent && !CrateAllowed(CrateLoot[content].w); i++) content = (byte)Random.Range(0, CrateLoot.Length);
            // 0.98: muy de vez en cuando, legendaria
            bool legendary = !health && (TestForceLegendary || (MatchRules.LegendaryCrates && (!GradualNet.Value || Round >= BeastRound) && Random.value < LegendaryChance));
            TestForceLegendary = false;
            if (legendary) { content = (byte)(LegendaryContentBase + Random.Range(0, 40)); AnnounceClientRpc("¡CAJA LEGENDARIA!", new Color(1f, 0.82f, 0.25f)); }
            if (!legendary && !health && content != TrapContent && CurrentGame == GameMode.Escasez)
                content = (byte)(ScarceContentBase + (int)PickScarce());
            // 0.50: a veces la caja trae una de las armas nuevas (la caja misteriosa, rara)
            else if (!legendary && !health && content != TrapContent && Random.value < 0.35f && PickNew050() is WeaponsMenuUI.WeaponId nw && CrateAllowed(nw))
                content = (byte)(ScarceContentBase + (int)nw);
            SpawnItemServer(health ? ItemKind.HealthCrate : ItemKind.WeaponCrate, content, new Vector2(p.Value.x, top));
            if (!quiet) AnnounceClientRpc(health ? "¡Botiquín en camino!" : "¡Caja de suministros!", new Color(0.95f, 0.85f, 0.5f));
        }

        /// <summary>(Prueba / servidor) Pone una caja o barril en un punto concreto.</summary>
        public int SpawnItemServer(ItemKind kind, byte content, Vector2 at)
        {
            if (!IsServer) return -1;
            int id = nextItemId++;
            SpawnItemClientRpc(id, (byte)kind, content, at);
            return id;
        }

        [ClientRpc]
        private void SpawnItemClientRpc(int id, byte kind, byte content, Vector2 at)
        {
            var it = new Item { id = id, kind = (ItemKind)kind, content = content, pos = at, bornAt = Time.time };
            it.view = new GameObject(it.kind == ItemKind.Barrel ? "Barril" : "Caja");
            it.view.transform.position = at;
            if (it.kind != ItemKind.Barrel)
            {
                var sr = it.view.AddComponent<SpriteRenderer>();
                Ratms.World.GameLights.Light(sr);
                sr.sprite = ItemArt.Crate(it.kind == ItemKind.HealthCrate);
                sr.sortingOrder = 45;
            }
            if (it.kind == ItemKind.WeaponCrate && IsLegendary(content)) it.view.AddComponent<LegendaryGlow>();   // 0.98: dorada y con chispas
            if (it.kind == ItemKind.Barrel)
            {
                // Sólido: las ratas pueden subirse y los misiles chocan contra él.
                DressBarrel(it);
                it.landed = DestructibleTerrain.IsSolidAtWorld(at + Vector2.down * 0.06f);
            }
            else
            {
                it.chute = new GameObject("Paracaídas");
                it.chute.transform.SetParent(it.view.transform, false);
                it.chute.transform.localPosition = new Vector3(0f, 19f / 32f, 0f);
                var csr = it.chute.AddComponent<SpriteRenderer>();
                Ratms.World.GameLights.Light(csr);
                csr.sprite = ItemArt.Chute();
                csr.sortingOrder = 44;
            }
            items[id] = it;
        }

        [ClientRpc]
        private void PirateTokenClientRpc(ulong finderId)
        {
            NetworkPlayerMovement finder = null;
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.NetworkObjectId == finderId) finder = m;
            PirateTokenFx.Play(finder != null ? finder.RatName.Value.ToString() : null);
            if (finder != null && finder.IsOwner) Career.OnPirateToken();
        }

        [ClientRpc]
        private void RemoveItemClientRpc(int id, string popup, Color color)
        {
            if (!items.TryGetValue(id, out var it)) return;
            it.gone = true;
            if (it.kind == ItemKind.Barrel) BarrelGone(it);
            else CrateGone(it, popup, color);
            DestroyView(it);
            items.Remove(id);
        }

        private static void DestroyView(Item it)
        {
            if (it.view != null) Destroy(it.view);
            it.view = null;
        }

        partial void ItemsUpdate()
        {
            HangsUpdate();
            float dt = Time.deltaTime;
            // --- Caída (igual en todos los clientes) ---
            foreach (var it in items.Values)
            {
                if (it.gone) continue;
                if (it.kind == ItemKind.Barrel) { BarrelTick(it, dt); continue; }
                bool ground = DestructibleTerrain.IsSolidAtWorld(it.pos + Vector2.down * 0.04f);
                if (ground)
                {
                    if (!it.landed) { CrateLanded(it); it.landed = true; it.fall = 0f; }
                }
                else
                {
                    it.landed = false;
                    bool chute = it.chute != null;
                    it.fall = chute ? 2.1f : Mathf.Min(it.fall + 15f * dt, 12f);
                    it.pos += Vector2.down * it.fall * dt;
                    if (chute) it.pos.x += WindAcceleration * 0.12f * dt;   // el viento mece el paracaídas
                }
                if (it.view != null)
                {
                    it.view.transform.position = it.pos;
                    CrateSquash(it, dt);
                    if (it.chute != null)
                        it.chute.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.2f + it.id) * 8f);
                }
            }

            PushTick();
            if (!IsServer) return;
            BarrelsServerTick();

            // --- Explosiones pendientes (barriles en cadena) ---
            for (int i = pendingBlasts.Count - 1; i >= 0; i--)
            {
                if (Time.time < pendingBlasts[i].at) continue;
                var p = pendingBlasts[i].pos;
                pendingBlasts.RemoveAt(i);
                ServerBlast(p, 2.6f, 35, Push.Barrel, big: true);
            }

            // --- Recoger cajas / caer al agua ---
            var toRemove = new List<(int id, string text, Color col)>();
            if (waterZone == null) waterZone = FindFirstObjectByType<WaterDeathZone>();
            var water = waterZone;
            foreach (var it in items.Values)
            {
                if (it.gone) continue;
                if (water != null && it.pos.y < water.SurfaceY - 0.3f) { toRemove.Add((it.id, it.kind == ItemKind.Barrel ? "" : "glub", Color.cyan)); continue; }
                if (it.kind == ItemKind.Barrel) continue;
                foreach (var t in teams)
                    foreach (var r in t.rats)
                    {
                        if (!IsAlive(r)) continue;
                        var h = r.GetComponent<NetworkHealth>();
                        if (Vector2.Distance(h.BodyCenter, it.pos + Vector2.up * 0.2f) > 0.6f) continue;
                        toRemove.Add(PickUpServer(it, t, r, h));
                        goto next;
                    }
                next:;
            }
            foreach (var (id, text, col) in toRemove)
                if (items.TryGetValue(id, out var it) && !it.gone)
                {
                    it.gone = true;
                    RemoveItemClientRpc(id, text, col);
                }
        }

        private (int, string, Color) PickUpServer(Item it, Team team, NetworkPlayerMovement rat, NetworkHealth h)
        {
            // 0.98: ACCESO A LA TIENDA PIRATA (1 entre 100.000 cajas). Después, la caja da lo suyo.
            if (it.kind != ItemKind.Barrel && (TestForcePirate || Random.value < PirateTokenFx.Chance))
            {
                TestForcePirate = false;
                PirateTokenClientRpc(rat != null ? rat.NetworkObjectId : ulong.MaxValue);
            }
            if (it.kind == ItemKind.WeaponCrate && IsLegendary(it.content))
            {
                var pool = new List<WeaponsMenuUI.WeaponId>(LegendaryLoot);
                var got = new List<string>();
                for (int i = 0; i < 3 && pool.Count > 0; i++)
                {
                    int k = (it.content - LegendaryContentBase + i * 7) % pool.Count;
                    var w = pool[k];
                    pool.RemoveAt(k);
                    AddAmmoServer(team.index, w, 1);
                    got.Add(WeaponsMenuUI.ShortNameEs(w));
                }
                AnnounceServer(Ratms.UI.Loc.Pack("¡{0} abre una CAJA LEGENDARIA!", rat != null ? rat.RatName.Value.ToString() : "?"), new Color(1f, 0.82f, 0.25f));
                return (it.id, "¡LEGENDARIA! " + string.Join(" · ", got), new Color(1f, 0.82f, 0.25f));   // (la fuente de los rótulos no tiene estrella)
            }
            if (it.kind == ItemKind.HealthCrate)
            {
                h.HealServer(MatchRules.HealthCrateAmount, 2);
                return (it.id, Ratms.UI.Loc.Pack("+{0} vida", MatchRules.HealthCrateAmount), new Color(0.5f, 1f, 0.5f));
            }
            if (it.content == TrapContent)
            {
                pendingBlasts.Add((Time.time + 0.05f, it.pos + Vector2.up * 0.2f));
                return (it.id, "¡TRAMPA!", new Color(1f, 0.3f, 0.2f));
            }
            // PRÓTESIS: si la rata está mutilada, a veces la caja trae una pata de palo o un garfio.
            if (h != null && h.NeedsProsthesis && (Random.value < 0.5f || NetworkHealth.ForceInjuries))
            {
                string pt = h.GiveProsthesisServer();
                if (pt != null) { AnnounceServer(Ratms.UI.Loc.Pack(pt.Contains("PATA") ? "¡{0} se pone una pata de palo!" : "¡{0} se pone un garfio!", rat.RatName.Value), new Color(0.95f, 0.85f, 0.5f)); return (it.id, pt, new Color(1f, 0.9f, 0.4f)); }
            }
            if (it.content >= ScarceContentBase && it.content < TrapContent)
            {
                var w = (WeaponsMenuUI.WeaponId)(it.content - ScarceContentBase);
                int n = Arsenal050.IsNew(w) ? Arsenal050.Crate(w).n : ScarceAmount(w);
                AddAmmoServer(team.index, w, n);
                if (w == WeaponsMenuUI.WeaponId.MysteryBox) return (it.id, "¡CAJA MISTERIOSA!", new Color(1f, 0.75f, 1f));
                if (w == WeaponsMenuUI.WeaponId.Moab) return (it.id, "¡¡UNA MOAB!!", new Color(1f, 0.6f, 0.2f));
                return (it.id, Ratms.UI.Loc.Pack("+{0} {1}", n, WeaponsMenuUI.ShortNameEs(w)), new Color(1f, 0.9f, 0.4f));
            }
            var loot = CrateLoot[it.content % CrateLoot.Length];
            AddAmmoServer(team.index, loot.w, loot.n);
            return (it.id, loot.text, new Color(1f, 0.9f, 0.4f));
        }

        /// <summary>Una explosión en el mundo: los barriles cercanos revientan; las cajas, también.</summary>
        private void OnServerExplosion(Vector2 at, float radius)
        {
            if (GasSystem.Any) ServerSpark(at, radius);   // 0.99.21: el gas arde
            HangsBlast(at, radius);
            var hit = new List<Item>(); var shaken = new List<Item>();
            foreach (var it in items.Values)
            {
                if (it.gone) continue;
                bool drum = it.kind == ItemKind.Barrel; Vector2 c = drum ? BarrelCenter(it) : it.pos + Vector2.up * 0.25f;
                if (Vector2.Distance(c, at) > radius + 0.35f) { if (drum) shaken.Add(it); continue; }
                it.gone = true;
                hit.Add(it);
            }
            // (Los RPC van fuera del bucle: en el host se ejecutan al momento y tocan la lista.)
            foreach (var it in hit)
            {
                if (it.kind == ItemKind.Barrel || it.content == TrapContent)
                    pendingBlasts.Add((Time.time + 0.18f, it.kind == ItemKind.Barrel ? BarrelCenter(it) : it.pos + Vector2.up * 0.2f));   // pausa: reacción en cadena visible
                RemoveItemClientRpc(it.id, it.kind == ItemKind.Barrel ? "" : "¡crash!", Color.white);
            }
            foreach (var it in shaken) NudgeBarrelServer(it, at, radius);
        }

        /// <summary>
        ///  (Servidor) Explosión genérica (barriles, cajas trampa): daño con
        ///  caída lineal, empujón, agujero en el terreno y efectos.
        /// </summary>
        public void ServerBlast(Vector2 at, float radius, int maxDamage, float knockback, bool big = false, DamageCause cause = DamageCause.Ninguna)
        {
            using var perfScope = Ratms.World.PerfProbe.Time("Servidor: explosión (daño)");   // 0.83: prueba de rendimiento
            if (!IsServer) return;
            radius = Chaos.BlastRadius(radius);   // 0.84: modo Caos
            var done = new HashSet<NetworkHealth>();
            foreach (var col in Physics2D.OverlapCircleAll(at, radius + 0.5f))
            {
                var nh = col != null ? col.GetComponentInParent<NetworkHealth>() : null;
                if (nh == null || nh.IsDead.Value || !done.Add(nh)) continue;
                Vector2 body = nh.BodyCenter;
                float t = Mathf.Clamp01(1f - nh.BlastDistance(at) / radius);
                int dmg = Mathf.CeilToInt(maxDamage * t);
                if (dmg <= 0) continue;
                nh.ApplyDamageServer(dmg, body, DamageType.Explosion, at, cause);
                nh.ApplyKnockbackClientRpc(Push.From(at, body, knockback, t), 0.6f);
            }
            BlastFxClientRpc(at, radius, big);
            if (NetworkDestructibleTerrain.Instance != null)
                NetworkDestructibleTerrain.Instance.ServerCarveAt(at, radius * 0.8f);
            // Barril de gasolina: deja FUEGO DE VERDAD alrededor (quema a quien pase).
            if (big) FireSystem.ServerIgnite(at + Vector2.up * 0.2f, Vector2.up * 4.5f, 4f, 9, 4f, 7f);
        }

        [ClientRpc]
        private void BlastFxClientRpc(Vector2 at, float radius, bool big)
        {
            Fx.Explosion(at, radius, big ? Fx.Blast.Rocket : Fx.Blast.Dynamite);
            if (big) Fx.FireBurst(at, radius);
            Sfx.Play(big ? Sfx.Id.BigExplosion : Sfx.Id.Explosion);
            WorldDamagePopup.SpawnImpact(at, big ? "¡BRUUUM!" : "¡BUM!", new Color(1f, 0.45f, 0.15f));
            if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.3f, 0.4f);
        }
    }
}
