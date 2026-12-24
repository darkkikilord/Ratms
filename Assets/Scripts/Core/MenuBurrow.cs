using System.Collections.Generic;
using Ratms.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ratms.UI
{
    /// <summary>
    ///  0.99.4 — LA MADRIGUERA: el menú principal es la base de las ratas cortada
    ///  por la mitad, y cada opción es una HABITACIÓN que se enciende al pasar por
    ///  encima (ratón o mando):
    ///   · JUGAR: la armería, con TU equipo listo para salir.
    ///   · MULTIJUGADOR: la sala de radio, con su antena.
    ///   · PERSONALIZACIÓN: el vestuario; tus ratas se turnan ante el espejo, tal
    ///     como las tengas vestidas (<see cref="TeamProfile"/>).
    ///   · OPCIONES: el taller. · SALIR: la reja de la alcantarilla.
    ///  Arriba, la hierba de noche con ratas de paseo; a ratos cae un obús lejos:
    ///  tiemblan las bombillas y cae tierra del techo.
    ///
    ///  El fondo son dos dibujos (Resources/Menu, PNG con extensión .bytes para que
    ///  Unity no los toque): «noche» = todo a oscuras, 960×270 para que llegue a las
    ///  pantallas ultrapanorámicas, y «luces» = solo las habitaciones encendidas,
    ///  480×270. 1 píxel del dibujo = 4 del menú (1920×1080). Las RATAS no están
    ///  pintadas: son las del juego.
    ///  Los botones son los de la escena (los engancha <see cref="MainMenuController"/>);
    ///  aquí solo se colocan encima de su habitación y se les pone el cartel.
    /// </summary>
    public class MenuBurrow : MonoBehaviour
    {
        private const int S = 4;                       // píxeles de menú por píxel de dibujo
        private const float FloorTop = 176f, FloorTopRight = 172f, FloorBottom = 254f;

        private class Room
        {
            public string button;                      // nombre del botón en la escena
            public Rect px;                            // en píxeles del dibujo, desde arriba a la izquierda
            public float signX, fontSize;
            public Image lit;
            public Button btn;
            public RectTransform sign;
            public Image plank;
            public TMP_Text label;
            public float glow, cheer = -10f, shownWidth;
            public bool wasGold;
            public readonly List<Rat> rats = new();
        }

        private class Rat
        {
            public RectTransform rt;
            public Image img;
            public Sprite[] idle;                      // respira, respira, parpadea
            public Vector2 feet;
            public float phase, nextBlink;
            public bool left;
        }

        private class Walker { public RectTransform rt; public Image img; public Sprite[] frames; public float x, speed, anim; }

        private readonly Room[] rooms =
        {
            new() { button = "Jugar",        px = new Rect(18, 104, 232, 77),  signX = 119, fontSize = 46f },
            new() { button = "Multijugador", px = new Rect(272, 100, 190, 77), signX = 362, fontSize = 46f },
            new() { button = CustomizeName,  px = new Rect(18, 198, 114, 61),  signX = 75,  fontSize = 38f },
            new() { button = "Opciones",     px = new Rect(150, 198, 168, 61), signX = 228, fontSize = 46f },
            new() { button = "Salir",        px = new Rect(340, 196, 122, 63), signX = 394, fontSize = 46f },
        };
        private const string CustomizeName = "Personalizar";
        private const int Play = 0, Online = 1, Dress = 2, Options = 3, Quit = 4;

        private RectTransform canvasRect, stage, buttons;
        private RawImage night;
        private GameObject mainPanel;
        private TMP_Text title, titleShadow, tagline;
        private Image antenna;
        private readonly List<Walker> walkers = new();
        private readonly List<(RectTransform rt, Vector2 vel, float floor)> dust = new();
        private readonly System.Random rng = new();
        private readonly ulong[] looks = new ulong[TeamProfile.Slots];
        private int current, dressed;
        private float nextShell, shake, nextOutfit, spin = 1f;
        private bool panelWasOn;
        private Rat model, reflection;

        /// <summary>El botón por el que empieza el mando (<see cref="PadMenuSelect"/>).</summary>
        public static Selectable First { get; private set; }

        public static void Install(Canvas canvas, Transform oldBackground)
        {
            if (canvas == null || canvas.GetComponent<MenuBurrow>() != null) return;
            var m = canvas.gameObject.AddComponent<MenuBurrow>();
            if (oldBackground != null && oldBackground.GetComponent<Image>() is Image bg) bg.enabled = false;
            m.Build(canvas);
        }

        // ============================================================
        //  MONTAJE
        // ============================================================
        private void Build(Canvas canvas)
        {
            canvasRect = (RectTransform)canvas.transform;
            mainPanel = canvasRect.Find("SafeArea/MainPanel")?.gameObject;
            var nightTex = Load("madriguera_noche");
            var litTex = Load("madriguera_luces");

            // Más cielo por si la pantalla es más alta que 16:9 (16:10, 4:3), y encima el dibujo
            Color skyColor = SkyColor(nightTex);
            var sky = MainMenuLook.NewImage("Cielo", canvasRect, null, skyColor);
            MainMenuLook.Stretch(sky.rectTransform);
            sky.transform.SetSiblingIndex(0);
            stage = MainMenuLook.NewRect("Madriguera", canvasRect);
            stage.SetSiblingIndex(1);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0f);
            stage.sizeDelta = new Vector2(1920f, 1080f);
            night = MainMenuLook.NewRect("Noche", stage).gameObject.AddComponent<RawImage>();
            night.texture = nightTex;
            night.raycastTarget = false;
            Put(night.rectTransform, new Rect(-240, 0, 960, 270));
            for (int i = 0; i < 70; i++)
            {
                var star = MainMenuLook.NewImage("Estrella", stage, null, Color.Lerp(skyColor, new Color(0.9f, 0.88f, 1f), 0.25f + (float)rng.NextDouble() * 0.6f));
                Put(star.rectTransform, new Rect(rng.Next(480), -rng.Next(2, 100), 1, 1));
            }

            // Ratas de paseo por la hierba (detrás del título)
            for (int i = 0; i < 3; i++) walkers.Add(NewWalker((float)rng.NextDouble() * 1920f));

            // Luz roja de la antena
            antenna = MainMenuLook.NewImage("Antena", stage, null, new Color(1f, 0.45f, 0.35f));
            Put(antenna.rectTransform, new Rect(412, 56, 5, 5));

            // Habitaciones encendidas
            foreach (var r in rooms)
            {
                var p = r.px;
                var s = Sprite.Create(litTex, new Rect(p.x, 270 - p.yMax, p.width, p.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                r.lit = MainMenuLook.NewImage("Luz_" + r.button, stage, s, new Color(1f, 1f, 1f, 0f));
                Put(r.lit.rectTransform, p);
            }

            AddRats();

            // Título y lema
            titleShadow = Heading("TituloSombra", "RATMS", 178f, new Color(0.08f, 0.04f, 0.06f, 1f), new Vector2(92f, -30f), MainMenuLook.StencilTMP);
            title = Heading("Titulo", "RATMS", 178f, new Color32(220, 75, 44, 255), new Vector2(84f, -22f), MainMenuLook.StencilTMP);
            tagline = Heading("Lema", "¡Ni un queso atrás!", 38f, new Color32(255, 219, 140, 255), new Vector2(92f, -184f), MainMenuLook.TypewriterTMP);
            tagline.gameObject.AddComponent<LocText>();

            BuildButtons(litTex);
            nextShell = Time.unscaledTime + 5f;
        }

        /// <summary>Color medio de la fila de arriba del dibujo.</summary>
        private static Color SkyColor(Texture2D t)
        {
            Color sum = Color.black;
            for (int x = 0; x < t.width; x++) sum += t.GetPixel(x, t.height - 1);
            sum /= t.width; sum.a = 1f;
            return sum;
        }

        private static Texture2D Load(string name)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var data = Resources.Load<TextAsset>("Menu/" + name);
            if (data == null || !t.LoadImage(data.bytes, false)) Debug.LogError($"[MenuBurrow] Falta el dibujo Resources/Menu/{name}");
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        /// <summary>Coloca algo en el escenario con un rectángulo en píxeles del dibujo (desde arriba a la izquierda).</summary>
        private static void Put(RectTransform rt, Rect px)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(px.x * S, -px.y * S);
            rt.sizeDelta = new Vector2(px.width * S, px.height * S);
        }

        private TMP_Text Heading(string name, string text, float size, Color color, Vector2 pos, TMP_FontAsset font)
        {
            var t = MainMenuLook.NewText(name, stage, text, size, color, font, outline: false);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1100f, size * 1.1f);
            t.alignment = TextAlignmentOptions.Left;
            return t;
        }

        // ---------------------------------------------------------- botones
        private void BuildButtons(Texture2D litTex)
        {
            buttons = canvasRect.Find("SafeArea/MainPanel/Buttons") as RectTransform;
            if (buttons == null) return;
            foreach (var lg in buttons.GetComponents<LayoutGroup>()) lg.enabled = false;
            if (buttons.GetComponent<ContentSizeFitter>() is ContentSizeFitter fit) fit.enabled = false;
            buttons.anchorMin = buttons.anchorMax = new Vector2(0.5f, 0.5f);
            buttons.pivot = new Vector2(0.5f, 0f);
            buttons.sizeDelta = stage.sizeDelta;

            // El de personalización no está en la escena: es una copia del de opciones
            if (buttons.Find("Opciones") is Transform src && buttons.Find(CustomizeName) == null)
            {
                var copy = Instantiate(src.gameObject, buttons);
                copy.name = CustomizeName;
                copy.GetComponent<Button>().onClick = new Button.ButtonClickedEvent();
                copy.GetComponent<Button>().onClick.AddListener(() => FindFirstObjectByType<MainMenuController>()?.ShowCustomize());
                if (copy.GetComponentInChildren<TMP_Text>(true) is TMP_Text t) t.text = "Personalización";
            }

            for (int i = 0; i < rooms.Length; i++)
            {
                var r = rooms[i];
                if (buttons.Find(r.button) is not RectTransform b) continue;
                b.localScale = Vector3.one;
                Put(b, r.px);
                var center = new Vector2(0.5f, 0.5f);   // al pulsar crece desde el centro
                b.anchoredPosition += new Vector2(b.sizeDelta.x * 0.5f, -b.sizeDelta.y * 0.5f);
                b.pivot = center;
                r.btn = b.GetComponent<Button>();
                r.btn.transition = Selectable.Transition.None;
                if (b.GetComponent<Image>() is Image hit)
                {
                    hit.sprite = r.lit.sprite;           // (pixel-art: RestyleButtons ya no lo toca)
                    hit.color = new Color(1f, 1f, 1f, 0f);   // el botón es la habitación entera, invisible
                }
                if (b.GetComponent<ButtonFeel>() == null) b.gameObject.AddComponent<ButtonFeel>();
                var hover = b.gameObject.AddComponent<RoomHover>();
                hover.owner = this; hover.index = i;

                // Cartel de madera
                r.plank = MainMenuLook.NewImage("Cartel", b, null, Color.white);
                r.sign = r.plank.rectTransform;
                r.sign.anchorMin = r.sign.anchorMax = new Vector2(0f, 1f);
                r.sign.pivot = center;
                r.sign.anchoredPosition = new Vector2((r.signX - r.px.x) * S, -9f);
                r.label = b.GetComponentInChildren<TMP_Text>(true);
                if (r.label == null) continue;
                r.label.transform.SetParent(r.sign, false);
                r.label.transform.localScale = Vector3.one;
                MainMenuLook.Stretch(r.label.rectTransform);
                MainMenuLook.SetFont(r.label, MainMenuLook.StencilTMP);
                r.label.enableAutoSizing = false;
                r.label.fontSize = r.fontSize;
                r.label.fontStyle = FontStyles.Normal;
                r.label.textWrappingMode = TextWrappingModes.NoWrap;
                r.label.alignment = TextAlignmentOptions.Center;
                r.label.margin = Vector4.zero;
                r.label.raycastTarget = false;
            }
            First = rooms[Play].btn;
        }

        /// <summary>Con la cruceta se va de habitación en habitación (y desde las de arriba, al idioma).</summary>
        public void LinkNavigation(Selectable language)
        {
            void Link(int i, int up, int down, int left, int right)
            {
                Selectable At(int k) => k >= 0 ? rooms[k].btn : null;
                if (rooms[i].btn == null) return;
                rooms[i].btn.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = up == -2 ? language : At(up), selectOnDown = At(down), selectOnLeft = At(left), selectOnRight = At(right),
                };
            }
            Link(Play, -2, Dress, -1, Online);
            Link(Online, -2, Quit, Play, -1);
            Link(Dress, Play, -1, -1, Options);
            Link(Options, Play, -1, Dress, Quit);
            Link(Quit, Online, -1, Options, -1);
        }

        public void Point(int room)
        {
            if (current != room) rooms[room].cheer = Time.unscaledTime;
            current = room;
        }

        // ---------------------------------------------------------- ratas
        private void AddRats()
        {
            // JUGAR: tu equipo, listo para salir
            float[] squad = { 36f, 67f, 99f, 168f };
            for (int i = 0; i < squad.Length; i++) rooms[Play].rats.Add(NewRat(new Vector2(squad[i], FloorTop), i == 3));
            // PERSONALIZACIÓN: el reflejo (dentro del cristal) y la que se está probando ropa
            var glass = MainMenuLook.NewRect("Cristal", stage);
            Put(glass, new Rect(101, 218, 13, 31));
            glass.gameObject.AddComponent<RectMask2D>();
            reflection = NewRat(new Vector2(98f - 101f, 252f - 218f), true, glass);
            model = NewRat(new Vector2(60f, FloorBottom), false);
            rooms[Dress].rats.Add(model);
            RefreshTeam();
            // Las demás, distintas cada vez que se abre el juego
            AddStranger(Online, new Vector2(344f, FloorTopRight), false, 1);
            AddStranger(Online, new Vector2(427f, FloorTopRight), true, 2);
            AddStranger(Options, new Vector2(196f, FloorBottom), false, 3);
            AddStranger(Quit, new Vector2(364f, FloorBottom), false, 1);
        }

        private void AddStranger(int room, Vector2 at, bool left, int team)
        {
            var r = NewRat(at, left);
            r.idle = RatAppearance.IdleFrames(RatLook.Random(rng).Pack(), RatAppearance.ColorForTeam(team), RatStyle.None);
            rooms[room].rats.Add(r);
        }

        private Rat NewRat(Vector2 at, bool left, RectTransform parent = null)
        {
            var img = MainMenuLook.NewImage("Rata", parent != null ? parent : stage, null, Color.white);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(32f * S, 32f * S);
            return new Rat { rt = rt, img = img, feet = at + new Vector2(16f, 0f), left = left, phase = (float)rng.NextDouble() * 2f, nextBlink = Time.unscaledTime + 1f + (float)rng.NextDouble() * 4f };
        }

        /// <summary>Tus ratas pueden haber cambiado en el editor: se vuelven a vestir.</summary>
        private void RefreshTeam()
        {
            for (int i = 0; i < TeamProfile.Slots; i++)
            {
                ulong fixedLook = TeamProfile.Look(i);
                if (fixedLook != 0) looks[i] = fixedLook;
                else if (looks[i] == 0) looks[i] = RatLook.Random(rng).Pack();   // «al azar»: una cualquiera
                rooms[Play].rats[i].idle = TeamFrames(i);
            }
            model.idle = reflection.idle = TeamFrames(dressed);
        }

        private Sprite[] TeamFrames(int slot) => RatAppearance.IdleFrames(looks[slot], RatAppearance.ColorForTeam(0), TeamProfile.Style(slot));

        private Walker NewWalker(float x)
        {
            var img = MainMenuLook.NewImage("RataPaseo", stage, null, new Color(0.72f, 0.7f, 0.86f));   // luz de luna
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0f, 1f);
            img.rectTransform.pivot = new Vector2(0.5f, 0f);
            img.rectTransform.sizeDelta = new Vector2(32f * S, 32f * S);
            img.transform.SetSiblingIndex(night != null ? night.transform.GetSiblingIndex() + 1 : 0);
            return new Walker
            {
                rt = img.rectTransform, img = img, x = x, speed = 60f + (float)rng.NextDouble() * 50f,
                frames = RatAppearance.WalkFrames(RatLook.Random(rng).Pack(), RatAppearance.ColorForTeam(rng.Next(4))),
            };
        }

        /// <summary>Altura de la hierba (la misma cuenta que el dibujo; a los lados va en espejo).</summary>
        private static float Grass(float px)
        {
            px = Mathf.PingPong(px, 480f);
            return Mathf.Floor(84f + 3f * Mathf.Sin(px / 38f) + 2f * Mathf.Sin(px / 13f + 2f));
        }

        // ============================================================
        //  VIDA
        // ============================================================
        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: MenuBurrow.Update");
            if (stage == null) return;
            float now = Time.unscaledTime, dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            bool on = mainPanel == null || mainPanel.activeInHierarchy;
            if (on && !panelWasOn) RefreshTeam();
            panelWasOn = on;
            title.enabled = titleShadow.enabled = tagline.enabled = on;
            antenna.enabled = Mathf.Repeat(now, 1.6f) < 0.8f;

            // Obús lejano: tiemblan las bombillas y cae tierra
            shake = Mathf.MoveTowards(shake, 0f, dt / 1.2f);
            if (now >= nextShell) { nextShell = now + 6f + (float)rng.NextDouble() * 9f; Shell(); }

            for (int i = 0; i < rooms.Length; i++)
            {
                var r = rooms[i];
                bool sel = on && i == current;
                r.glow = Mathf.MoveTowards(r.glow, sel ? 1f : 0f, dt * 6f);
                float flicker = shake > 0f ? 1f - shake * 0.7f * Mathf.PerlinNoise(now * 22f, i * 7f) : 1f - 0.05f * Mathf.PerlinNoise(now * 3f, i * 7f);
                float light = r.glow * flicker;
                r.lit.color = new Color(1f, 1f, 1f, light);
                var tint = Color.Lerp(new Color(0.5f, 0.44f, 0.5f), new Color(1f, 0.95f, 0.84f), light);
                for (int k = 0; k < r.rats.Count; k++)
                {
                    var rat = r.rats[k];
                    float t = now - r.cheer - k * 0.07f;   // un saltito al encender su habitación
                    float hop = t > 0f && t < 0.3f ? Mathf.Sin(t / 0.3f * Mathf.PI) * 5f : 0f;
                    Pose(rat, hop, tint, now, rat == model ? spin : 1f);
                }
                UpdateSign(r, sel);
            }

            // El vestuario: cada rato sale otra rata de tu equipo (media vuelta y ya es otra)
            if (now >= nextOutfit && on) { nextOutfit = now + 3.6f; spin = -1f; }
            if (spin < 1f)
            {
                float before = spin;
                spin = Mathf.Min(1f, spin + dt * 7f);
                if (before < 0f && spin >= 0f) { dressed = (dressed + 1) % TeamProfile.Slots; model.idle = reflection.idle = TeamFrames(dressed); }
            }
            float mirror = rooms[Dress].glow;
            Pose(reflection, 0f, Color.Lerp(new Color(0.34f, 0.37f, 0.46f, 0.85f), new Color(0.75f, 0.85f, 0.95f, 0.9f), mirror), now, spin);

            float w = canvasRect.rect.width;
            for (int i = 0; i < walkers.Count; i++)
            {
                var k = walkers[i];
                k.x += k.speed * dt;
                k.anim += dt * k.speed / 9f;
                if (k.x > 960f + w * 0.5f + 80f)
                {
                    Destroy(k.rt.gameObject);
                    walkers[i] = k = NewWalker(960f - w * 0.5f - 80f - (float)rng.NextDouble() * 500f);
                }
                k.img.sprite = k.frames[(int)k.anim % k.frames.Length];
                k.rt.anchoredPosition = new Vector2(Mathf.Round(k.x / S) * S, -(Grass(k.x / S) + 1f) * S);
            }

            for (int i = dust.Count - 1; i >= 0; i--)
            {
                var (rt, vel, floor) = dust[i];
                vel.y -= 900f * dt;
                rt.anchoredPosition += vel * dt;
                if (rt.anchoredPosition.y < floor) { Destroy(rt.gameObject); dust.RemoveAt(i); }
                else dust[i] = (rt, vel, floor);
            }
        }

        private void LateUpdate()
        {
            // El panel de la escena es más ancho que la pantalla: los botones siguen al dibujo
            if (buttons != null && stage != null) buttons.position = stage.position;
        }

        /// <summary>1.0: el dibujo puede ser más grande que el de siempre (alas, cuellos largos): se ajusta el cuadro sin mover los pies.</summary>
        private static void Fit(RectTransform rt, Sprite sp)
        {
            const float unit = 32f * S / 48f;
            rt.sizeDelta = sp.rect.size * unit;
            rt.pivot = new Vector2((sp.pivot.x + 2.25f) / sp.rect.width, (sp.pivot.y - 1.5f) / sp.rect.height);
        }

        private static void Pose(Rat r, float hop, Color tint, float now, float turn)
        {
            if (r.idle == null) return;
            if (now > r.nextBlink + 0.12f) r.nextBlink = now + 2f + Mathf.Repeat(r.phase * 7.3f + now, 3f);
            r.img.sprite = now >= r.nextBlink ? r.idle[2] : r.idle[(int)Mathf.Repeat(now * 1.4f + r.phase, 2f)];
            Fit(r.rt, r.img.sprite);
            r.img.color = tint;
            r.rt.anchoredPosition = new Vector2(r.feet.x * S, (-r.feet.y + Mathf.Round(hop)) * S);
            r.rt.localScale = new Vector3((r.left ? -1f : 1f) * Mathf.Max(0.08f, Mathf.Abs(turn)), 1f, 1f);
        }

        private void Shell()
        {
            shake = 1f;
            Sfx.Play(Sfx.Id.Explosion, 0.12f, 0.2f);
            foreach (var r in rooms)
                for (int k = 0; k < 7; k++)
                {
                    var g = MainMenuLook.NewImage("Tierra", stage, null, new Color32(120, 77, 43, 255));
                    int size = rng.Next(1, 3);
                    float x = r.px.x + 12f + (float)rng.NextDouble() * (r.px.width - 24f);
                    Put(g.rectTransform, new Rect(Mathf.Floor(x), r.px.y + 9f, size, size));
                    dust.Add((g.rectTransform, new Vector2(((float)rng.NextDouble() - 0.5f) * 30f, -(float)rng.NextDouble() * 160f), -(r.px.yMax - 6f) * S));
                }
        }

        // ---------------------------------------------------------- carteles
        private void UpdateSign(Room r, bool gold)
        {
            if (r.label == null) return;
            // El ancho depende del texto (y del idioma): el tablón se rehace si cambia
            float want = Mathf.Ceil((r.label.preferredWidth + 48f) / S) * S;
            if (want != r.shownWidth || gold != r.wasGold || r.plank.sprite == null)
            {
                r.shownWidth = want;
                r.wasGold = gold;
                int w = Mathf.Max(8, (int)(want / S)), h = r.fontSize > 40f ? 16 : 14;
                if (r.plank.sprite != null) { Destroy(r.plank.sprite.texture); Destroy(r.plank.sprite); }
                r.plank.sprite = SignSprite(w, h, gold);
                r.sign.sizeDelta = new Vector2(w * S, h * S);
                r.label.color = gold ? new Color32(42, 24, 12, 255) : new Color32(255, 233, 191, 255);
            }
        }

        private static Sprite SignSprite(int w, int h, bool gold)
        {
            Color32 edge = new(42, 24, 12, 255), hi = gold ? new(255, 224, 140, 255) : new(184, 130, 74, 255),
                    lo = gold ? new(196, 140, 44, 255) : new(104, 66, 34, 255), mid = gold ? new(240, 184, 64, 255) : new(140, 92, 48, 255),
                    grain = gold ? new(228, 170, 56, 255) : new(128, 83, 43, 255);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = x == 0 || y == 0 || x == w - 1 || y == h - 1 ? edge
                                  : y == h - 2 ? hi : y == 1 ? lo
                                  : Mathf.PerlinNoise(x * 0.09f + 3f, y * 0.8f) < 0.42f ? grain : mid;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Avisa a la madriguera de qué habitación se señala (ratón o mando).</summary>
        private class RoomHover : MonoBehaviour, IPointerEnterHandler, ISelectHandler
        {
            public MenuBurrow owner;
            public int index;
            public void OnPointerEnter(PointerEventData e) => owner.Point(index);
            public void OnSelect(BaseEventData e) => owner.Point(index);
        }
    }
}
