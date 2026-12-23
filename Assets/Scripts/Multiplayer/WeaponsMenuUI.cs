using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  Menú RÚSTICO de armas para el dueño de la rata.
    ///
    ///  Se abre/cierra con TAB. Al empezar la partida la rata viene SIN arma
    ///  en las manos. Para sacar el bazooka (o cualquier otra arma) el
    ///  jugador tiene que abrir TAB y seleccionarla.
    ///
    ///  Opciones:
    ///   • 0: Ninguna (guarda el arma)
    ///   • 1: Bazooka                (funciona hoy)
    ///   • 2: Granada  (próximamente)
    ///   • 3: Dinamita (próximamente)
    ///   • 4: Escopeta (próximamente)
    ///
    ///  La selección se sincroniza en red con una NetworkVariable escribible
    ///  por el Owner, así TODOS los clientes ven qué arma lleva cada rata.
    /// </summary>
    public partial class WeaponsMenuUI : NetworkBehaviour
    {
        public enum WeaponId
        {
            None      = -1,
            Bazooka   = 0,
            Grenade   = 1,
            Dynamite  = 2,
            Shotgun   = 3,
            Bat       = 4,
            Teleport  = 5,
            Rope      = 6,
            SelectRat = 7,
            // 0.18 — arsenal ampliado
            Flamethrower = 8,
            MachineGun   = 9,
            ClusterBomb  = 10,
            AirStrike    = 11,
            Napalm       = 12,
            // 0.21 — arsenal de trinchera
            RatBomb      = 13,   // rata kamikaze que corre sola
            Mine         = 14,
            Pigeon       = 15,   // paloma mensajera teledirigida
            Mortar       = 16,
            GasCan       = 17,
            Cheese       = 18,   // queso apestoso: atrae a las ratas
            Bayonet      = 19,
            Shovel       = 20,
            Sandbags     = 21,
            HolyCheese   = 22,   // la bomba bíblica de queso
            Sniper       = 23,
            Bow          = 24,
            // 0.28 — arsenal completo (sin tecla: se eligen en el TAB)
            Banana = 25, Molotov = 26, Fireball = 27, Homing = 28, Anvil = 29, MineStrike = 30, Meteors = 31,
            Earthquake = 32, RabidRat = 33, GrannyRat = 34, StinkRat = 35, Mole = 36, Stampede = 37, Pistol = 38,
            FirePunch = 39, Prod = 40, Kamikaze = 41, Medkit = 42, SuperJump = 43, Parachute = 44, Scales = 45,
            Blowtorch = 46, Drill = 47, Girder = 48,
            // 0.41 — agua
            WaterGun = 49, WaterBalloon = 50,
            // 0.50 — macro actualización (ver Arsenal050: nombre, icono, ayuda y munición)
            Swap = 51, TiedBalloon = 52, Geyser = 53, Roulette = 54, Promise = 55, Budget = 56, Fireworks = 57, Boomerang = 58,
            Fan = 59, Magnet = 60, Foam = 61, Glue = 62, Hornets = 63, ShrinkRay = 64, GrowRay = 65,
            RatCannon = 66, Cart = 67, Plunger = 68, Limpet = 69, MysteryBox = 70,
            // 0.84
            Jetpack = 71,
            // 0.99.6
            HeliGrenade = 72, HeliGun = 73, Moab = 74, Worm = 75,
        }

        /// <summary>Número de armas (tamaño del bloque de munición por equipo en la red).</summary>
        public const int Count = 76;

        private struct WeaponEntry
        {
            public WeaponId id;
            public string   displayName;
            public bool     implemented;
            public KeyCode  shortcut;
        }

        [Header("Panel")]
        [SerializeField] private Vector2 panelSize = new Vector2(300f, 320f);
        [Tooltip("Offset desde la esquina inferior izquierda.")]
        [SerializeField] private Vector2 panelOffset = new Vector2(20f, 20f);

        [Header("Arranque")]
        [Tooltip("Arma equipada al nacer. None = empezar sin arma (el jugador la saca con TAB).")]
        [SerializeField] private WeaponId defaultWeapon = WeaponId.None;

        /// <summary>
        ///  Arma seleccionada por el dueño. Se escribe desde el Owner y la leen
        ///  todos los clientes. -1 = ninguna (desenfundado).
        /// </summary>
        public readonly NetworkVariable<int> SelectedIndexNet = new(
            value: (int)WeaponId.None,
            readPerm: NetworkVariableReadPermission.Everyone,
            writePerm: NetworkVariableWritePermission.Owner);

        // Estado local del menú (solo del dueño)
        private bool visible;

        private readonly WeaponEntry[] weapons = new WeaponEntry[]
        {
            new WeaponEntry { id = WeaponId.None,     displayName = "Ninguna (guardar arma)",     implemented = true,  shortcut = KeyCode.Alpha0 },
            new WeaponEntry { id = WeaponId.Bazooka,  displayName = "Bazooka",                    implemented = true,  shortcut = KeyCode.Alpha1 },
            new WeaponEntry { id = WeaponId.Grenade,  displayName = "Granada",                    implemented = true,  shortcut = KeyCode.Alpha2 },
            new WeaponEntry { id = WeaponId.Dynamite, displayName = "Dinamita (ESPACIO = soltar)", implemented = true,  shortcut = KeyCode.Alpha3 },
            new WeaponEntry { id = WeaponId.Shotgun,  displayName = "Escopeta (2 disparos)",      implemented = true,  shortcut = KeyCode.Alpha4 },
            new WeaponEntry { id = WeaponId.Bat,      displayName = "Bate (ESPACIO = golpear)",   implemented = true,  shortcut = KeyCode.Alpha5 },
            new WeaponEntry { id = WeaponId.Teleport, displayName = "Teletransporte (clic)",      implemented = true,  shortcut = KeyCode.Alpha6 },
            new WeaponEntry { id = WeaponId.Rope,     displayName = "Cuerda ninja",               implemented = true,  shortcut = KeyCode.Alpha7 },
            new WeaponEntry { id = WeaponId.SelectRat, displayName = "Cambiar rata (clic, gasta turno)", implemented = true, shortcut = KeyCode.Alpha8 },
            new WeaponEntry { id = WeaponId.Flamethrower, displayName = "Lanzallamas (mantén ESPACIO)", implemented = true, shortcut = KeyCode.Alpha9 },
            new WeaponEntry { id = WeaponId.MachineGun,   displayName = "Metralleta (ráfaga)",        implemented = true, shortcut = KeyCode.Q },
            new WeaponEntry { id = WeaponId.ClusterBomb,  displayName = "Bomba de racimo",            implemented = true, shortcut = KeyCode.E },
            new WeaponEntry { id = WeaponId.AirStrike,    displayName = "Ataque aéreo (clic)",        implemented = true, shortcut = KeyCode.R },
            new WeaponEntry { id = WeaponId.Napalm,       displayName = "Napalm aéreo (clic)",        implemented = true, shortcut = KeyCode.F },
            new WeaponEntry { id = WeaponId.RatBomb,      displayName = "Rata-bomba",                 implemented = true, shortcut = KeyCode.T },
            new WeaponEntry { id = WeaponId.Mine,         displayName = "Mina",                       implemented = true, shortcut = KeyCode.G },
            new WeaponEntry { id = WeaponId.Pigeon,       displayName = "Paloma bomba",               implemented = true, shortcut = KeyCode.Y },
            new WeaponEntry { id = WeaponId.Mortar,       displayName = "Mortero",                    implemented = true, shortcut = KeyCode.H },
            new WeaponEntry { id = WeaponId.GasCan,       displayName = "Bidón de gas",               implemented = true, shortcut = KeyCode.Z },
            new WeaponEntry { id = WeaponId.Cheese,       displayName = "Queso apestoso",             implemented = true, shortcut = KeyCode.X },
            new WeaponEntry { id = WeaponId.Bayonet,      displayName = "Bayoneta",                   implemented = true, shortcut = KeyCode.B },
            new WeaponEntry { id = WeaponId.Shovel,       displayName = "Pala",                       implemented = true, shortcut = KeyCode.N },
            new WeaponEntry { id = WeaponId.Sandbags,     displayName = "Sacos terreros",             implemented = true, shortcut = KeyCode.M },
            new WeaponEntry { id = WeaponId.HolyCheese,   displayName = "Bomba bíblica de queso",     implemented = true, shortcut = KeyCode.J },
            new WeaponEntry { id = WeaponId.Sniper,       displayName = "Francotirador",              implemented = true, shortcut = KeyCode.K },
            new WeaponEntry { id = WeaponId.Bow,          displayName = "Arco",                       implemented = true, shortcut = KeyCode.L },
            new WeaponEntry { id = WeaponId.Banana,     displayName = "Plátano bomba",        implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Molotov,    displayName = "Cóctel molotov",       implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Fireball,   displayName = "Bola de fuego",        implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Homing,     displayName = "Misil teledirigido",   implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Anvil,      displayName = "Yunque",               implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.MineStrike, displayName = "Lluvia de minas",      implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Meteors,    displayName = "Lluvia de meteoritos", implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Earthquake, displayName = "Terremoto",            implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.RabidRat,   displayName = "Rata rabiosa",         implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.GrannyRat,  displayName = "Abuela rata",          implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.StinkRat,   displayName = "Rata apestosa",        implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Mole,       displayName = "Topo excavador",       implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Stampede,   displayName = "Estampida",            implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Pistol,     displayName = "Pistola",              implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.FirePunch,  displayName = "Puño de fuego",        implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Prod,       displayName = "Empujón",              implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Kamikaze,   displayName = "Kamikaze",             implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Medkit,     displayName = "Botiquín",             implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.SuperJump,  displayName = "Muelle",               implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Parachute,  displayName = "Paracaídas",           implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Scales,     displayName = "Balanza de la justicia", implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Blowtorch,  displayName = "Soplete",              implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Drill,      displayName = "Martillo neumático",   implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.Girder,     displayName = "Pasarela",             implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.WaterGun,     displayName = "Pistola de agua",    implemented = true, shortcut = KeyCode.None },
            new WeaponEntry { id = WeaponId.WaterBalloon, displayName = "Globo de agua",      implemented = true, shortcut = KeyCode.None },
        };

        /// <summary>Tecla que se pinta en el arsenal.</summary>
        /// <summary>
        ///  0.30: la tecla que se pinta es la de su RANURA FAVORITA (1-9, 0) si
        ///  la tiene; si no, nada. Adiós a las letras sueltas (Q, E, R, T...):
        ///  cada uno pone en las ranuras las armas que más usa.
        /// </summary>
        private static string KeyLabel(WeaponEntry w) => KeyLabel(w.id);
        public static string KeyLabel(WeaponId id)
        {
            int slot = Ratms.UI.Controls.SlotOf((int)id);
            return slot < 0 ? "" : Ratms.UI.Controls.Short(Ratms.UI.Controls.Act.Slot1 + slot);
        }

        /// <summary>Nombre corto del arma para el HUD.</summary>
        public static string ShortName(WeaponId id) => Ratms.UI.Loc.T(ShortNameEs(id));

        /// <summary>Nombre corto en español (la clave de traducción).</summary>
        public static string ShortNameEs(WeaponId id) => id switch
        {
            WeaponId.Bazooka  => "Bazooka",
            WeaponId.Grenade  => "Granada",
            WeaponId.Dynamite => "Dinamita",
            WeaponId.Shotgun  => "Escopeta",
            WeaponId.Bat      => "Bate",
            WeaponId.Teleport => "Teletransporte",
            WeaponId.Rope     => "Cuerda ninja",
            WeaponId.SelectRat => "Cambiar rata",
            WeaponId.Flamethrower => "Lanzallamas",
            WeaponId.MachineGun   => "Metralleta",
            WeaponId.ClusterBomb  => "Bomba de racimo",
            WeaponId.AirStrike    => "Ataque aéreo",
            WeaponId.Napalm       => "Napalm aéreo",
            WeaponId.RatBomb      => "Rata-bomba",
            WeaponId.Mine         => "Mina",
            WeaponId.Pigeon       => "Paloma bomba",
            WeaponId.Mortar       => "Mortero",
            WeaponId.GasCan       => "Bidón de gas",
            WeaponId.Cheese       => "Queso apestoso",
            WeaponId.Bayonet      => "Bayoneta",
            WeaponId.Shovel       => "Pala",
            WeaponId.Sandbags     => "Sacos terreros",
            WeaponId.HolyCheese   => "Bomba bíblica de queso",
            WeaponId.Sniper       => "Francotirador",
            WeaponId.Bow          => "Arco",
            WeaponId.Banana     => "Plátano bomba",
            WeaponId.Molotov    => "Cóctel molotov",
            WeaponId.Fireball   => "Bola de fuego",
            WeaponId.Homing     => "Misil teledirigido",
            WeaponId.Anvil      => "Yunque",
            WeaponId.MineStrike => "Lluvia de minas",
            WeaponId.Meteors    => "Lluvia de meteoritos",
            WeaponId.Earthquake => "Terremoto",
            WeaponId.RabidRat   => "Rata rabiosa",
            WeaponId.GrannyRat  => "Abuela rata",
            WeaponId.StinkRat   => "Rata apestosa",
            WeaponId.Mole       => "Topo excavador",
            WeaponId.Stampede   => "Estampida",
            WeaponId.Pistol     => "Pistola",
            WeaponId.FirePunch  => "Puño de fuego",
            WeaponId.Prod       => "Empujón",
            WeaponId.Kamikaze   => "Kamikaze",
            WeaponId.Medkit     => "Botiquín",
            WeaponId.SuperJump  => "Muelle",
            WeaponId.Parachute  => "Paracaídas",
            WeaponId.Scales     => "Balanza de la justicia",
            WeaponId.Blowtorch  => "Soplete",
            WeaponId.Drill      => "Martillo neumático",
            WeaponId.Girder     => "Pasarela",
            WeaponId.WaterGun     => "Pistola de agua",
            WeaponId.WaterBalloon => "Globo de agua",
            _                 => Arsenal050.NameEs(id) ?? "Ninguna",
        };

        /// <summary>Arma actualmente seleccionada (leído por NetworkBazooka y demás).</summary>
        public WeaponId SelectedWeapon => (WeaponId)SelectedIndexNet.Value;
        public bool IsBazookaEquipped => SelectedWeapon == WeaponId.Bazooka;
        public bool IsVisible => visible;

        /// <summary>Abre/cierra el arsenal (prueba automática).</summary>
        public void SetVisible(bool v)
        {
            if (v && !visible) { cursor = SelectedWeapon; cursorByKeys = false; }   // la ficha empieza en el arma que llevas
            visible = v;
        }
        /// <summary>¿Está abierto el panel de armas?</summary>
        public bool IsOpen => visible;

        public override void OnNetworkSpawn()
        {
            if (IsOwner)
            {
                // Empezamos con el arma por defecto (None, por defecto → sin arma)
                SelectedIndexNet.Value = (int)defaultWeapon;
            }
        }

        private NetworkPlayerMovement ownerRat;

        /// <summary>
        ///  Solo atiende teclas/dibuja la rata DEL TURNO: con equipos el
        ///  jugador tiene varias ratas y si no todas abrirían el menú a la vez.
        /// </summary>
        private bool IsMyActiveRat()
        {
            if (!IsOwner) return false;
            if (ownerRat == null) ownerRat = GetComponentInParent<NetworkPlayerMovement>();
            if (ownerRat == null || NetworkTurnManager.Instance == null) return true;
            return ownerRat.IsActiveTurnRat;
        }

        // Aros sobre las compañeras cuando "Cambiar rata" está equipado.
        private readonly System.Collections.Generic.List<SpriteRenderer> mateMarkers = new();

        private void UpdateMateMarkers(bool show)
        {
            int n = 0;
            if (show && ownerRat != null)
            {
                foreach (var r in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
                {
                    if (r == ownerRat || r.TeamIndex.Value != ownerRat.TeamIndex.Value || r.IsTestDummy) continue;
                    var h = r.GetComponent<NetworkHealth>();
                    if (h == null || h.IsDead.Value) continue;
                    if (n >= mateMarkers.Count)
                    {
                        var go = new GameObject("MarcaCompañera");
                        var sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = WeaponSprites.Ring();
                        sr.sortingOrder = 95;
                        mateMarkers.Add(sr);
                    }
                    var m = mateMarkers[n++];
                    m.gameObject.SetActive(true);
                    float pulse = 1.1f + 0.12f * Mathf.Sin(Time.time * 6f);
                    m.transform.position = (Vector3)h.BodyCenter;
                    m.transform.localScale = new Vector3(pulse, pulse, 1f);
                    m.color = new Color(1f, 0.85f, 0.3f, 0.9f);
                }
            }
            for (int i = n; i < mateMarkers.Count; i++) mateMarkers[i].gameObject.SetActive(false);
        }

        public override void OnDestroy()
        {
            foreach (var m in mateMarkers) if (m != null) Destroy(m.gameObject);
            base.OnDestroy();
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: WeaponsMenuUI.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            bool mine = IsMyActiveRat();
            UpdateMateMarkers(mine && SelectedWeapon == WeaponId.SelectRat);
            if (!mine) { visible = false; return; }

            // Sin brazos: se le cae el arma de las manos (que no tiene).
            if (!HandsOk && NeedsHands(SelectedWeapon)) SelectedIndexNet.Value = (int)WeaponId.None;

            if (Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.Arsenal) && !Ratms.UI.PauseMenu.IsOpen)
            {
                visible = !visible;
                if (visible) { cursor = SelectedWeapon; cursorByKeys = false; }
            }
            if (visible && (Input.GetKeyDown(KeyCode.Escape) || Ratms.UI.TrenchGUI.PadBack())) visible = false;   // 0.96: o ○ / B
            if (visible) Ratms.UI.Controls.BlockGameplayThisFrame();   // las flechas mueven el cursor, no la rata

            // 0.30: RANURAS FAVORITAS (1-9 y 0, reasignables). Con el arsenal
            // abierto y un arma señalada (ratón encima o cursor movido con las
            // flechas), el número la GUARDA en esa ranura; si no, la saca.
            int slot = Ratms.UI.Controls.SlotPressed();
            if (slot >= 0)
            {
                if (visible && (hoverId.HasValue || cursorByKeys))
                {
                    var id = hoverId ?? cursor;
                    Ratms.UI.Controls.SetFav(slot, (int)id);
                    Sfx.Play(Sfx.Id.Whack, 0.3f, 0.1f);
                    favFlash = Time.unscaledTime;
                }
                else
                {
                    int fav = Ratms.UI.Controls.Fav(slot);
                    if (fav >= -1 && ((WeaponId)fav == WeaponId.None || Usable((WeaponId)fav))) Choose((WeaponId)fav);
                    else if (fav >= 0) Nope((WeaponId)fav);
                }
            }

            // Arma siguiente / anterior (R1 en el mando). 0.96: con el arsenal abierto, saltan de grupo
            if (Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.NextWeapon)) { if (visible) JumpGroup(+1); else Cycle(+1); }
            if (Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.PrevWeapon)) { if (visible) JumpGroup(-1); else Cycle(-1); }

            if (visible) MenuKeys();
            WheelUpdate();
        }

        // ---------- 0.30: cursor del arsenal con teclado ----------
        private WeaponId cursor = WeaponId.None;
        private bool cursorByKeys;
        private WeaponId? hoverId;
        private float favFlash = -10f;

        // 0.51: respuesta a lo que haces en el arsenal
        private WeaponId nopeId = WeaponId.None;
        private float nopeAt = -10f;
        private WeaponId? lastHoverSound;
        private float selChangedAt = -10f;
        private WeaponId lastSelSeen = WeaponId.None;

        /// <summary>Arma que no se puede usar (sin munición, sin brazos...): zumbido y la casilla tiembla en rojo.</summary>
        private void Nope(WeaponId id)
        {
            nopeId = id; nopeAt = Time.unscaledTime;
            Sfx.Play(Sfx.Id.Nope, 0.5f, 0f);
            if (ownerRat == null) ownerRat = GetComponentInParent<NetworkPlayerMovement>();
            if (ownerRat != null)
                WorldDamagePopup.SpawnImpact(ownerRat.transform.position + Vector3.up * 1.4f,
                    AmmoLeft(id) == 0 ? "¡Sin munición!" : "¡Ahora no puedes usarla!", new Color(1f, 0.45f, 0.35f));
        }

        /// <summary>Elige un arma y cierra el arsenal.</summary>
        public void Choose(WeaponId id)
        {
            SelectedIndexNet.Value = (int)id;
            visible = false;
            Sfx.Play(Sfx.Id.Click, 0.4f, 0.1f);
        }

        /// <summary>Recorre las armas usables en el orden del arsenal.</summary>
        private void Cycle(int dir)
        {
            var all = new System.Collections.Generic.List<WeaponId>();
            foreach (var (_, ids) in ShownGroups()) foreach (var id in ids) if (id == WeaponId.None || Usable(id)) all.Add(id);
            if (all.Count == 0) return;
            int i = all.IndexOf(SelectedWeapon);
            i = ((i < 0 ? 0 : i + dir) % all.Count + all.Count) % all.Count;
            SelectedIndexNet.Value = (int)all[i];
            Sfx.Play(Sfx.Id.Whack, 0.2f, 0.2f);
        }

        /// <summary>Filas del arsenal tal y como se dibujan (cada grupo empieza fila).</summary>
        private static System.Collections.Generic.List<WeaponId[]> Rows()
        {
            var rows = new System.Collections.Generic.List<WeaponId[]>();
            foreach (var (_, ids) in ShownGroups())
                for (int i = 0; i < ids.Length; i += Cols)
                {
                    int n = Mathf.Min(Cols, ids.Length - i);
                    var r = new WeaponId[n];
                    System.Array.Copy(ids, i, r, 0, n);
                    rows.Add(r);
                }
            return rows;
        }

        private void MenuKeys()
        {
            int dx = (Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.MenuRight) ? 1 : 0) - (Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.MenuLeft) ? 1 : 0);
            int dy = (Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.MenuDown) ? 1 : 0) - (Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.MenuUp) ? 1 : 0);
            if (dx != 0 || dy != 0)
            {
                var rows = Rows();
                int ry = 0, rx = 0;
                for (int r = 0; r < rows.Count; r++) { int k = System.Array.IndexOf(rows[r], cursor); if (k >= 0) { ry = r; rx = k; break; } }
                if (dy != 0) { ry = Mathf.Clamp(ry + dy, 0, rows.Count - 1); rx = Mathf.Min(rx, rows[ry].Length - 1); }
                if (dx != 0)
                {
                    rx += dx;
                    if (rx < 0 && ry > 0) { ry--; rx = rows[ry].Length - 1; }
                    else if (rx >= rows[ry].Length && ry < rows.Count - 1) { ry++; rx = 0; }
                    rx = Mathf.Clamp(rx, 0, rows[ry].Length - 1);
                }
                cursor = rows[ry][rx];
                cursorByKeys = true;
                Sfx.Play(Sfx.Id.Whack, 0.08f, 0.5f);
            }
            if (Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.MenuOk))
            {
                if (cursor == WeaponId.None || Usable(cursor)) Choose(cursor);
                else Nope(cursor);
            }
            // 0.96 mando: L1 (la rueda) salta al grupo anterior; △ / Y mete o saca el arma de favoritas
            if (Ratms.UI.Pad.Down(Ratms.UI.Controls.PadKey(Ratms.UI.Controls.Act.Wheel, 0))) JumpGroup(-1);
            if (Ratms.UI.Pad.Down(Ratms.UI.Controls.PadKey(Ratms.UI.Controls.Act.NextWeapon, 0))) JumpGroup(+1);   // R1 (con el arsenal abierto, "arma siguiente" está bloqueada)
            if (Ratms.UI.Pad.Down(Ratms.UI.Controls.PadKey(Ratms.UI.Controls.Act.Taunt, 0))) ToggleFavorite(hoverId ?? cursor);
        }

        /// <summary>0.96: el cursor del arsenal salta al primer arma del grupo siguiente / anterior.</summary>
        private void JumpGroup(int dir)
        {
            var groups = new System.Collections.Generic.List<WeaponId[]>();
            int cur = 0;
            foreach (var (_, ids) in ShownGroups())
            {
                if (System.Array.IndexOf(ids, cursor) >= 0) cur = groups.Count;
                groups.Add(ids);
            }
            if (groups.Count == 0) return;
            int g = (cur + dir + groups.Count) % groups.Count;
            cursor = groups[g][0];
            cursorByKeys = true;
            Sfx.Play(Sfx.Id.Whack, 0.12f, 0.3f);
        }

        /// <summary>0.96: mete el arma en la primera ranura favorita libre (o la saca si ya estaba).</summary>
        private void ToggleFavorite(WeaponId id)
        {
            int at = Ratms.UI.Controls.SlotOf((int)id);
            if (at >= 0) { Ratms.UI.Controls.SetFav(at, -2); Sfx.Play(Sfx.Id.Nope, 0.3f, 0.2f); return; }
            int free = -1;
            for (int i = 0; i < Ratms.UI.Controls.Slots; i++) if (Ratms.UI.Controls.Fav(i) < -1) { free = i; break; }
            if (free < 0) free = Ratms.UI.Controls.Slots - 2;   // llenas: se cambia la penúltima (la última es "manos libres")
            Ratms.UI.Controls.SetFav(free, (int)id);
            Sfx.Play(Sfx.Id.Whack, 0.3f, 0.1f);
            favFlash = Time.unscaledTime;
        }

        // ------------------------------------------------------------------
        //  0.96 — RUEDA DE FAVORITAS (mantener L1 / LB): un anillo con las 10
        //  ranuras; el stick izquierdo señala y al soltar se saca esa arma.
        // ------------------------------------------------------------------
        private bool wheelOpen;
        private int wheelPick = -1;
        private float wheelOpenedAt;

        /// <summary>Para las pruebas: ¿está la rueda abierta y qué ranura señala?</summary>
        public bool WheelOpen => wheelOpen;
        public int WheelPick => wheelPick;

        private void WheelUpdate()
        {
            bool held = !visible && !Ratms.UI.PauseMenu.IsOpen && Ratms.UI.Controls.Held(Ratms.UI.Controls.Act.Wheel)
                        && (ownerRat == null || !ownerRat.FiredThisTurn);
            if (held)
            {
                if (!wheelOpen) { wheelOpen = true; wheelPick = -1; wheelOpenedAt = Time.unscaledTime; Sfx.Play(Sfx.Id.Whack, 0.15f, 0.4f); }
                Ratms.UI.Controls.BlockGameplayThisFrame();   // el stick señala, no anda
                Vector2 v = Ratms.UI.Pad.LeftStick;
                if (v.magnitude > 0.55f)
                {
                    // 0 arriba y en el sentido de las agujas del reloj
                    float ang = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;
                    int n = Ratms.UI.Controls.Slots;
                    int pick = Mathf.RoundToInt(ang / (360f / n)) % n;
                    if (pick != wheelPick) { wheelPick = pick; Sfx.Play(Sfx.Id.Hover, 0.4f, 0.05f); }
                }
                return;
            }
            if (!wheelOpen) return;
            wheelOpen = false;
            if (wheelPick < 0) return;
            int fav = Ratms.UI.Controls.Fav(wheelPick);
            if (fav < -1) return;
            var id = (WeaponId)fav;
            if (id == WeaponId.None || Usable(id)) Choose(id); else Nope(id);
        }

        private void DrawWheel()
        {
            Ratms.UI.TrenchGUI.Begin();
            EnsureStyles(1f);
            float vw = Ratms.UI.TrenchGUI.VW, vh = Ratms.UI.TrenchGUI.VH;
            Vector2 c = new Vector2(vw * 0.5f, vh * 0.5f);
            float open = Mathf.Clamp01((Time.unscaledTime - wheelOpenedAt) / 0.12f);
            float R = 190f * (0.7f + 0.3f * open);
            const float t = 70f;
            var col = GUI.color;
            EnsureTiles();
            float back = R + 190f;   // disco oscuro que se difumina
            Tinted(new Rect(c.x - back, c.y - back, back * 2f, back * 2f), glowTex, new Color(0.03f, 0.02f, 0.02f, 0.95f * open));
            Tinted(new Rect(c.x - back, c.y - back, back * 2f, back * 2f), glowTex, new Color(0.03f, 0.02f, 0.02f, 0.6f * open));
            int n = Ratms.UI.Controls.Slots;
            for (int i = 0; i < n; i++)
            {
                float a = i * (360f / n) * Mathf.Deg2Rad;
                var p = c + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * R;
                var r = new Rect(p.x - t * 0.5f, p.y - t * 0.5f, t, t);
                int fav = Ratms.UI.Controls.Fav(i);
                if (fav < -1)
                {
                    if (Event.current.type == EventType.Repaint)
                    {
                        GUI.color = new Color(0f, 0f, 0f, 0.35f);
                        GUI.DrawTexture(r, Texture2D.whiteTexture);
                        GUI.color = col;
                    }
                    continue;
                }
                DrawTile(r, (WeaponId)fav, i == wheelPick);
            }
            // Nombre del arma señalada en el centro
            string name = wheelPick >= 0 && Ratms.UI.Controls.Fav(wheelPick) >= -1
                ? ((WeaponId)Ratms.UI.Controls.Fav(wheelPick) == WeaponId.None ? Ratms.UI.Loc.T("Manos libres") : ShortName((WeaponId)Ratms.UI.Controls.Fav(wheelPick)))
                : Ratms.UI.Loc.T("Señala con el stick y suelta");
            bigNameStyle.alignment = TextAnchor.MiddleCenter;
            bigNameStyle.fontSize = 24;
            float nameW = bigNameStyle.CalcSize(new GUIContent(name)).x;
            if (nameW > 250f) bigNameStyle.fontSize = Mathf.Max(13, Mathf.FloorToInt(24f * 250f / nameW));
            bigNameStyle.normal.textColor = Ratms.UI.TrenchGUI.Gold;
            GUI.Label(new Rect(c.x - 160f, c.y - 20f, 320f, 40f), name, bigNameStyle);
            bigNameStyle.alignment = TextAnchor.MiddleLeft;
            Ratms.UI.TrenchGUI.End();
        }

        /// <summary>Munición que le queda al equipo de esta rata (-1 = infinita).</summary>
        public int AmmoLeft(WeaponId id)
        {
            var tm = NetworkTurnManager.Instance;
            if (ownerRat == null) ownerRat = GetComponentInParent<NetworkPlayerMovement>();
            if (tm == null || ownerRat == null) return -1;
            return tm.AmmoOf(ownerRat.TeamIndex.Value, id);
        }

        public bool HasAmmo(WeaponId id) => AmmoLeft(id) != 0;

        /// <summary>¿Hace falta tener brazos para usar esta arma?</summary>
        public static bool NeedsHands(WeaponId id) => id != WeaponId.None && id != WeaponId.Teleport && id != WeaponId.SelectRat
                                                      && id != WeaponId.AirStrike && id != WeaponId.Napalm    // el avión se pide por radio
                                                      && id != WeaponId.Pigeon && id != WeaponId.RatBomb      // se van solas
                                                      // 0.28: animales que van solos, desastres y utilidades
                                                      && id != WeaponId.RabidRat && id != WeaponId.GrannyRat && id != WeaponId.StinkRat
                                                      && id != WeaponId.Mole && id != WeaponId.Stampede && id != WeaponId.MineStrike
                                                      && id != WeaponId.Meteors && id != WeaponId.Earthquake && id != WeaponId.Anvil
                                                      && id != WeaponId.Kamikaze && id != WeaponId.Medkit && id != WeaponId.SuperJump
                                                      && id != WeaponId.Parachute && id != WeaponId.Scales
                                                      && !Arsenal050.NoHands(id);   // 0.50

        /// <summary>¿Se apunta con el RATÓN (clic en el mapa) en vez de con W/S?</summary>
        public static bool ClickTargeted(WeaponId id) => id == WeaponId.Teleport || id == WeaponId.SelectRat
                                                         || id == WeaponId.AirStrike || id == WeaponId.Napalm
                                                         || id == WeaponId.Pigeon || id == WeaponId.Sandbags
                                                         || id == WeaponId.Homing || id == WeaponId.Anvil || id == WeaponId.MineStrike || id == WeaponId.Girder
                                                         || Arsenal050.ClickTargeted(id);   // 0.50

        private NetworkHealth ownerHealth;

        /// <summary>false = rata SIN BRAZOS (solo muerde, teletransporta o cambia de rata).</summary>
        public bool HandsOk
        {
            get
            {
                if (ownerHealth == null)
                {
                    if (ownerRat == null) ownerRat = GetComponentInParent<NetworkPlayerMovement>();
                    if (ownerRat != null) ownerHealth = ownerRat.GetComponent<NetworkHealth>();
                }
                return ownerHealth == null || ownerHealth.CanUseHands;
            }
        }

        private bool Usable(WeaponId id) => HasAmmo(id) && (HandsOk || !NeedsHands(id));

        // ==============================================================
        //  ARSENAL (panel de armas) — estilo caja de munición de trinchera
        // ==============================================================
        private GUIStyle rowStyle, rowSel, titleStyle, hintStyle, ammoStyle, keyStyle;
        private Texture2D panelTex, rowTex, rowSelTex, rowOffTex;
        private float stylesScale = -1f;

        /// <summary>Icono grande del arma (0.99.2: los de la forja, ver <see cref="WeaponIcons"/>).</summary>
        public static Sprite IconOf(WeaponId id) => WeaponIcons.Get(id);

        // ---------- 0.20: cuadrícula por grupos + ficha de "cómo se usa" ----------
        // Orden y grupos del panel (como la caja de armas de Worms).
        private static readonly (string group, WeaponId[] ids)[] Groups =
        {
            // 0.50: 10 columnas (hay 70 armas); las de la macro van repartidas por su grupo.
            // Las que aún no están hechas no salen (Arsenal050.Ready).
            ("Explosivos", new[] { WeaponId.Bazooka, WeaponId.Grenade, WeaponId.ClusterBomb, WeaponId.Dynamite, WeaponId.Mortar, WeaponId.Banana, WeaponId.Molotov, WeaponId.Fireworks, WeaponId.Limpet, WeaponId.HolyCheese }),
            ("Armas de fuego", new[] { WeaponId.Shotgun, WeaponId.MachineGun, WeaponId.Pistol, WeaponId.Roulette, WeaponId.Sniper, WeaponId.Bow, WeaponId.Boomerang, WeaponId.Flamethrower, WeaponId.Fireball, WeaponId.Homing }),
            ("Cuerpo a cuerpo", new[] { WeaponId.Bat, WeaponId.Bayonet, WeaponId.FirePunch, WeaponId.Prod, WeaponId.Kamikaze, WeaponId.Cart, WeaponId.RatCannon }),
            ("Animales y trampas", new[] { WeaponId.RatBomb, WeaponId.RabidRat, WeaponId.GrannyRat, WeaponId.StinkRat, WeaponId.Mole, WeaponId.Worm, WeaponId.Stampede, WeaponId.Mine, WeaponId.GasCan, WeaponId.Cheese, WeaponId.Hornets }),
            ("Movimiento y obras", new[] { WeaponId.Rope, WeaponId.Jetpack, WeaponId.Teleport, WeaponId.SuperJump, WeaponId.Parachute, WeaponId.Shovel, WeaponId.Blowtorch, WeaponId.Drill, WeaponId.Sandbags, WeaponId.Girder, WeaponId.Foam }),
            ("Desde el cielo", new[] { WeaponId.AirStrike, WeaponId.Napalm, WeaponId.HeliGrenade, WeaponId.HeliGun, WeaponId.Moab, WeaponId.Pigeon, WeaponId.MineStrike, WeaponId.Anvil, WeaponId.Meteors, WeaponId.Earthquake, WeaponId.Geyser }),
            ("Trucos sucios", new[] { WeaponId.Swap, WeaponId.TiedBalloon, WeaponId.Fan, WeaponId.Magnet, WeaponId.Glue, WeaponId.ShrinkRay, WeaponId.GrowRay, WeaponId.Plunger, WeaponId.MysteryBox }),
            ("Agua, política y utilidades", new[] { WeaponId.WaterGun, WeaponId.WaterBalloon, WeaponId.Promise, WeaponId.Budget, WeaponId.Medkit, WeaponId.Scales, WeaponId.SelectRat, WeaponId.None }),
        };

        /// <summary>0.50: los grupos con solo las armas que ya existen.</summary>
        private static System.Collections.Generic.IEnumerable<(string group, WeaponId[] ids)> ShownGroups()
        {
            foreach (var (g, ids) in Groups)
            {
                var list = new System.Collections.Generic.List<WeaponId>();
                foreach (var id in ids) if (Arsenal050.Ready(id)) list.Add(id);
                if (list.Count > 0) yield return (g, list.ToArray());
            }
        }

        /// <summary>Cómo se usa cada arma (una o dos líneas, en español: se traduce).</summary>
        public static string HowTo(WeaponId id) => id switch
        {
            WeaponId.Bazooka => "W/S apunta. Mantén ESPACIO para cargar y suelta para disparar. El viento lo desvía.",
            WeaponId.Grenade => "W/S apunta. Mantén ESPACIO para la fuerza. Rebota y explota a los 3 segundos.",
            WeaponId.ClusterBomb => "Como la granada, pero al explotar suelta cinco bombetas.",
            WeaponId.Dynamite => "ESPACIO la deja a tus pies. Explota a los 5 segundos: ¡corre!",
            WeaponId.Shotgun => "W/S apunta y ESPACIO dispara. Tienes dos disparos este turno.",
            WeaponId.MachineGun => "W/S apunta y ESPACIO suelta una ráfaga de balas.",
            WeaponId.Flamethrower => "W/S apunta. Mantén ESPACIO para echar fuego.",
            WeaponId.Bat => "Ponte al lado y pulsa ESPACIO: manda a volar a quien tengas delante.",
            WeaponId.Rope => "W/S apunta y ESPACIO la lanza. ← → para balancearte, W/S para subir o bajar, ESPACIO o ↑ la suelta.",
            WeaponId.Teleport => "Haz clic donde quieras aparecer.",
            WeaponId.SelectRat => "Haz clic en otra rata tuya: jugará tu próximo turno (este lo pierdes).",
            WeaponId.AirStrike => "Haz clic en el mapa: caen cinco bombas en fila. Arrastra con el clic derecho para mirar lejos.",
            WeaponId.Napalm => "Haz clic en el mapa: lluvia de fuego. Arrastra con el clic derecho para mirar lejos.",
            WeaponId.RatBomb => "ESPACIO suelta una rata con dinamita que corre sola y salta. Vuelve a pulsar ESPACIO para hacerla estallar.",
            WeaponId.Mine => "ESPACIO la deja a tus pies. Se arma en 2 segundos y explota cuando alguien pasa cerca.",
            WeaponId.Pigeon => "Haz clic en el objetivo: la paloma vuela hacia allí esquivando el terreno por arriba.",
            WeaponId.Mortar => "W/S apunta. Mantén ESPACIO para cargar. El proyectil cae en picado y suelta metralla. No le afecta el viento.",
            WeaponId.GasCan => "W/S apunta. Mantén ESPACIO para lanzarlo. Suelta una nube venenosa que el viento arrastra.",
            WeaponId.Cheese => "W/S apunta. Mantén ESPACIO para lanzarlo. Las ratas de alrededor corren hacia él... y revienta.",
            WeaponId.Bayonet => "Ponte al lado y pulsa ESPACIO: estocada hacia arriba que siempre arranca algo.",
            WeaponId.Shovel => "W/S apunta y ESPACIO cava un túnel en esa dirección para esconderte.",
            WeaponId.Sandbags => "Haz clic donde quieras poner una barricada de sacos. Sirve de cobertura o de puente.",
            WeaponId.HolyCheese => "W/S apunta. Mantén ESPACIO para lanzarla. ¡Aleluya! Explosión enorme. Solo sale en cajas.",
            WeaponId.Sniper => "W/S apunta (la mira láser ayuda) y ESPACIO dispara. Mucho daño y llega muy lejos.",
            WeaponId.Bow => "W/S apunta. Mantén ESPACIO para tensar. Cada flecha hace un efecto al azar: quema, veneno, ceguera o amputación.",
            WeaponId.Banana => "W/S apunta. Mantén ESPACIO para lanzarlo. Rebota, explota y se parte en cinco plátanos más.",
            WeaponId.Molotov => "W/S apunta. Mantén ESPACIO para lanzarlo. Se rompe al tocar algo y lo llena todo de fuego.",
            WeaponId.Fireball => "W/S apunta y ESPACIO la lanza en línea recta. Revienta y quema lo que toca.",
            WeaponId.Homing => "Haz clic en el objetivo: el misil gira solo hasta él (no esquiva el terreno).",
            WeaponId.Anvil => "Haz clic en el mapa: cae un yunque desde el cielo, rebota y aplasta varias veces.",
            WeaponId.MineStrike => "Haz clic en el mapa: caen cinco minas desde el cielo.",
            WeaponId.Meteors => "ESPACIO: caen meteoritos por todo el mapa. ¡Nadie está a salvo!",
            WeaponId.Earthquake => "ESPACIO: tiembla la tierra, todas las ratas salen despedidas y se hacen daño.",
            WeaponId.RabidRat => "ESPACIO la suelta: corre muy rápido y salta mucho. ESPACIO otra vez para reventarla.",
            WeaponId.GrannyRat => "ESPACIO la suelta: anda despacito y explota a lo grande al cabo de un rato.",
            WeaponId.StinkRat => "ESPACIO la suelta: corre y al final suelta una nube enorme de gas venenoso.",
            WeaponId.Mole => "ESPACIO lo suelta: cava hacia abajo y hacia delante por dentro del terreno y explota.",
            WeaponId.Stampede => "ESPACIO suelta TRES ratas-bomba. ESPACIO las revienta una a una.",
            WeaponId.Pistol => "W/S apunta y ESPACIO dispara tres balas seguidas.",
            WeaponId.FirePunch => "Pégate al enemigo y pulsa ESPACIO: un gancho en llamas que lo lanza por los aires.",
            WeaponId.Prod => "Pégate al enemigo y pulsa ESPACIO: un empujoncito... ideal para tirarlo al agua.",
            WeaponId.Kamikaze => "ESPACIO: tu rata se inmola con una gran explosión. Adiós, valiente.",
            WeaponId.Medkit => "ESPACIO: tu rata se cura 30 de vida y se le quita el veneno.",
            WeaponId.SuperJump => "ESPACIO: un muelle te lanza muy alto. Luego puedes seguir moviéndote.",
            WeaponId.Parachute => "ESPACIO: abres el paracaídas y caes despacio el resto del turno.",
            WeaponId.Scales => "ESPACIO: todas las ratas se quedan con la misma vida (la media). ¡Justicia!",
            WeaponId.Blowtorch => "W/S apunta y ESPACIO: abre un túnel largo quemando todo lo que hay delante.",
            WeaponId.Drill => "ESPACIO: el martillo neumático cava un pozo hacia abajo.",
            WeaponId.Girder => "Haz clic para poner una pasarela larga (puente o muro).",
            WeaponId.WaterGun => "W/S apunta. Mantén ESPACIO para echar agua: empuja a las ratas y, si les cae encima, las ahoga. Apaga el fuego.",
            WeaponId.WaterBalloon => "W/S apunta. Mantén ESPACIO para lanzarlo. Revienta al tocar algo: empuja a todos y ahoga a los que pilla debajo.",
            _ => Arsenal050.HowTo(id) ?? "Guarda el arma para andar y saltar con las manos libres.",
        };

        private WeaponEntry EntryOf(WeaponId id)
        {
            foreach (var w in weapons) if (w.id == id) return w;
            return weapons[0];
        }

        /// <summary>0.30: barra rápida de favoritas a la derecha (Opciones → "Barra de armas favoritas").</summary>
        private static Rect quickBarScreen;
        private static int quickBarFrame = -10;

        /// <summary>
        ///  ¿Está el ratón encima de la barra rápida? Las armas de clic
        ///  (teletransporte, avión...) no deben disparar con ese clic.
        /// </summary>
        public static bool MouseOverUI
        {
            get
            {
                if (Time.frameCount - quickBarFrame > 3) return false;
                if (Ratms.UI.ScreenPointer.PadCursor) return false;   // 0.96: con la mira del mando no hay ratón encima de nada
                var m = Input.mousePosition;
                return quickBarScreen.Contains(new Vector2(m.x, Screen.height - m.y));
            }
        }

        public static bool QuickBarEnabled
        {
            get => PlayerPrefs.GetInt("opt_quickbar", 1) == 1;
            set => PlayerPrefs.SetInt("opt_quickbar", value ? 1 : 0);
        }

        /// <summary>
        ///  0.30 — BARRA RÁPIDA: las 10 ranuras favoritas en una columna a la
        ///  derecha (tecla, dibujo y munición). Se ve en tu turno con el arsenal
        ///  cerrado; un clic elige el arma. Así no hace falta recordar nada.
        /// </summary>
        private void DrawQuickBar()
        {
            if (!QuickBarEnabled || Ratms.UI.PauseMenu.IsOpen) return;
            if (ownerRat != null && ownerRat.FiredThisTurn) return;   // ya disparó: que no estorbe
            Ratms.UI.TrenchGUI.Begin();
            EnsureStyles(1f);
            float vw = Ratms.UI.TrenchGUI.VW, vh = Ratms.UI.TrenchGUI.VH;
            const float t = 60f, gap = 5f;
            int n = Ratms.UI.Controls.Slots;
            float H = n * (t + gap) - gap;
            float x = vw - t - 14f, y0 = Mathf.Max(150f, (vh - H) * 0.5f);
            var e = Event.current;
            float S = Ratms.UI.TrenchGUI.Scale;
            quickBarScreen = new Rect((x - 4f) * S, (y0 - 4f) * S, (t + 8f) * S, (H + 8f) * S);
            quickBarFrame = Time.frameCount;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x, y0 + i * (t + gap), t, t);
                int fav = Ratms.UI.Controls.Fav(i);
                bool empty = fav < -1;
                var id = (WeaponId)fav;
                bool hover = r.Contains(e.mousePosition);
                if (e.type == EventType.Repaint)
                {
                    if (empty)
                    {
                        var c = GUI.color;
                        GUI.color = new Color(0f, 0f, 0f, 0.25f);
                        GUI.DrawTexture(r, Texture2D.whiteTexture);
                        GUI.color = c;
                        GUI.Label(new Rect(r.x + 3f, r.y + 3f, 18f, 18f), Ratms.UI.Controls.Short(Ratms.UI.Controls.Act.Slot1 + i), keyStyle);
                    }
                    else DrawTile(r, id, hover);
                }
                if (!empty && GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    if (id == WeaponId.None || Usable(id)) Choose(id);
                    else Nope(id);
                }
                if (hover && !empty)   // nombre al pasar el ratón
                {
                    string name = id == WeaponId.None ? Ratms.UI.Loc.T("Guardar arma") : ShortName(id);
                    var lr = new Rect(x - 260f, r.y + 12f, 250f, 26f);
                    hintStyle.alignment = TextAnchor.MiddleRight;
                    hintStyle.normal.textColor = Color.white;
                    GUI.Label(lr, name, hintStyle);
                    hintStyle.alignment = TextAnchor.MiddleCenter;
                }
            }
            Ratms.UI.TrenchGUI.End();
        }

        // ------------------------------------------------------------------
        //  0.95 — UN SOLO OnGUI PARA TODOS LOS MENÚS. Cada rata lleva su menú y,
        //  con un OnGUI en cada uno, Unity llamaba a 40 OnGUI por evento (cada
        //  llamada crea basura aunque no dibuje nada). Ahora los menús se apuntan
        //  en una lista y un único dibujante pinta solo el de mi rata del turno.
        // ------------------------------------------------------------------
        private static readonly System.Collections.Generic.List<WeaponsMenuUI> menus = new();
        private void OnEnable() { if (!menus.Contains(this)) menus.Add(this); MenuDrawer.Ensure(); }
        private void OnDisable() => menus.Remove(this);

        /// <summary>El único que tiene OnGUI: dibuja el arsenal de mi rata del turno.</summary>
        private sealed class MenuDrawer : MonoBehaviour
        {
            private static MenuDrawer instance;
            public static void Ensure()
            {
                if (instance != null) return;
                instance = new GameObject("[Arsenal]").AddComponent<MenuDrawer>();
                DontDestroyOnLoad(instance.gameObject);
            }

            private void OnGUI()
            {
                using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: WeaponsMenuUI.OnGUI");
                for (int i = 0; i < menus.Count; i++)
                {
                    var m = menus[i];
                    if (m != null && m.isActiveAndEnabled && m.IsMyActiveRat())
                    {
                        if (m.visible || m.wheelOpen) GUI.depth = -3;   // 0.99.2: por encima del HUD (por debajo del chat y la pausa)
                        m.DrawArsenal(); return;
                    }
                }
            }
        }

        private void DrawArsenal()
        {
            if (wheelOpen) { DrawWheel(); return; }   // 0.96
            if (visible && !wasVisible) openedAt = Time.unscaledTime;
            wasVisible = visible;
            if (!visible) { DrawQuickBar(); return; }

            DrawArsenalPanel();
        }

        private void EnsureStyles(float scale)
        {
            if (rowStyle != null && Mathf.Approximately(stylesScale, scale)) return;
            stylesScale = scale;
            panelTex = Tex(new Color(0.14f, 0.11f, 0.08f, 0.94f));
            rowTex = Tex(new Color(0.26f, 0.21f, 0.14f, 1f));
            rowSelTex = Tex(new Color(0.52f, 0.38f, 0.14f, 1f));
            rowOffTex = Tex(new Color(0.18f, 0.15f, 0.12f, 1f));
            rowStyle = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            rowStyle.normal.textColor = new Color(0.9f, 0.86f, 0.76f);
            rowStyle.hover.textColor = Color.white;
            rowSel = new GUIStyle(rowStyle);
            rowSel.normal.textColor = rowSel.hover.textColor = new Color(1f, 0.92f, 0.5f);
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(0.95f, 0.78f, 0.4f);
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            hintStyle.normal.textColor = new Color(0.8f, 0.76f, 0.66f);
            ammoStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, padding = new RectOffset() };
            keyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, padding = new RectOffset() };
            keyStyle.normal.textColor = new Color(1f, 0.93f, 0.7f);
            tagStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, padding = new RectOffset() };
            groupStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow, padding = new RectOffset() };
            bigNameStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Overflow, padding = new RectOffset() };
            if (Ratms.UI.TrenchGUI.Stencil != null) ammoStyle.font = keyStyle.font = tagStyle.font = groupStyle.font = bigNameStyle.font = Ratms.UI.TrenchGUI.Stencil;
            if (Ratms.UI.TrenchGUI.Typewriter != null) hintStyle.font = Ratms.UI.TrenchGUI.Typewriter;
        }

        private static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
