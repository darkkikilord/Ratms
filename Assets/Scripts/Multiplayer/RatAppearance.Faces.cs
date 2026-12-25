using System.Collections.Generic;
using Ratms.World;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — CARAS: las ratas se enteran de lo que pasa.
    ///
    ///  · Si les APUNTAN de cerca se ponen en alerta, y si es a bocajarro, les entra el pánico.
    ///  · Si les cae algo que explota al lado, igual: cuanto más cerca, más susto.
    ///  · Tras un golpe fuerte quedan mareadas; tras uno flojo, cabreadas.
    ///  · La que acierta sonríe con mala leche, y las que ven morir a otra se quedan de piedra.
    ///  · La que empieza su turno con poca vida traga saliva.
    ///
    ///  No frenan nada ni tocan la partida: es solo dibujo y sonido, y cada PC lo calcula por
    ///  su cuenta con lo que ya sabe (hacia dónde apunta cada una y qué hay volando). No tiene
    ///  nada que ver con la cámara lenta ni con el golpe de cómic (lo pidió así Lucy).
    /// </summary>
    public partial class RatAppearance
    {
        public enum Face : byte { None, Alert, Panic, Shock, Grin, Dizzy, Angry, Gulp, Count }

        // ==============================================================
        //  DIBUJO
        // ==============================================================
        [System.ThreadStatic] private static Face drawFace;   // la que lleva el dibujo que se está haciendo
        private static readonly Dictionary<FrameSet, Sprite[]> faceSprites = new();

        /// <summary>El fotograma con esa cara (se dibuja la primera vez). null si esta rata no puede poner caras.</summary>
        private Sprite FaceFrame(Face face, Frame f)
        {
            if (Look.art != 0) return null;   // pintada a mano: solo los signos de encima
            if (!faceSprites.TryGetValue(frames, out var set))
            {
                if (faceSprites.Count > 160) faceSprites.Clear();
                faceSprites[frames] = set = new Sprite[(int)Face.Count * 3];
            }
            int k = (int)face * 3 + (f == Frame.Air || f == Frame.Air1 ? 2 : f == Frame.Idle1 ? 1 : 0);
            if (set[k] == null) { armless = armed; try { set[k] = DrawWithFace(face, f, Look, Team, wound, splat, inj, Style); } finally { armless = false; } }
            return set[k];
        }

        private static Sprite DrawWithFace(Face face, Frame f, RatLook look, Color32 team, int wound, int splat, RatMarks inj, RatStyle style)
        {
            drawFace = face;
            try { return Draw(f, look, team, wound, splat, inj, style); }
            finally { drawFace = Face.None; }
        }

        private static readonly Dictionary<(ulong, int, long, Face), Sprite> facePreviews = new();
        /// <summary>Una rata poniendo una cara, para los menús.</summary>
        public static Sprite FaceSprite(ulong lookCode, Color32 team, RatStyle style, Face face)
        {
            var key = (lookCode, (team.r << 16) | (team.g << 8) | team.b, style.Hash, face);
            if (facePreviews.TryGetValue(key, out var sp) && sp != null) return sp;
            if (facePreviews.Count > 60) facePreviews.Clear();
            var look = RatLook.Unpack(lookCode);
            return facePreviews[key] = look.art != 0 ? Preview(lookCode, team, style) : DrawWithFace(face, Frame.Idle0, look, team, 0, 0, default, style);
        }

        /// <summary>Los ojos de la cara (encima de los suyos). (x, y) = esquina de abajo del ojo, en píxeles.</summary>
        private static void FaceEyes(byte[] m, sbyte[] s, int x, int y, Face face)
        {
            void R(int dx, int dy, int w, int h, byte c, sbyte sh = 0) => PxRect(m, s, x + dx, y + dy, w, h, c, sh);
            void Plate(int dx, int dy, int w, int h)   // ojo como un plato, con su cerco
            {
                R(dx - 1, dy, w + 2, h, Brow); R(dx, dy - 1, w, h + 2, Brow);
                R(dx, dy, w, h, Eye);
            }
            switch (face)
            {
                case Face.Alert:   // muy abiertos, mirando de frente
                    Plate(-1, -1, 5, 5); R(2, 1, 2, 2, Brow); R(-1, 6, 5, 1, Brow);
                    break;
                case Face.Panic:   // se le salen
                    Plate(-2, 0, 7, 6); R(1, 2, 2, 2, Brow); R(-2, 4, 1, 1, Blood); R(-1, 4, 1, 1, Blood, 1); R(4, 1, 1, 1, Blood, 1);
                    R(-3, 8, 3, 1, Brow); R(0, 9, 4, 1, Brow);
                    break;
                case Face.Shock:   // de piedra: en blanco
                    Plate(-1, -1, 5, 7); R(1, 2, 1, 1, Brow); R(0, 8, 4, 1, Brow);
                    break;
                case Face.Grin:    // entrecerrados y brillando
                    R(-2, -1, 7, 4, Brow); R(-1, -0, 5, 2, Lamp, 1); R(2, 0, 1, 2, Brow); R(-3, 4, 3, 2, Brow); R(0, 3, 3, 2, Brow); R(3, 2, 3, 2, Brow);
                    break;
                case Face.Dizzy:   // en cruz
                    Plate(-1, -1, 5, 5);
                    for (int k = 0; k < 5; k++) { R(-1 + k, -1 + k, 1, 1, Brow); R(-1 + k, 3 - k, 1, 1, Brow); }
                    break;
                case Face.Angry:   // rojos y con el ceño por el suelo
                    R(-1, -1, 5, 4, Brow); R(0, 0, 3, 2, Red, 1); R(1, 0, 1, 1, Lamp, 1);
                    R(-4, 5, 3, 2, Brow); R(-2, 4, 3, 2, Brow); R(0, 3, 3, 2, Brow); R(3, 2, 3, 2, Brow);
                    break;
                case Face.Gulp:    // de reojo
                    Plate(-1, 0, 5, 4); R(-1, 1, 2, 2, Brow); R(-2, 5, 3, 1, Brow); R(1, 6, 3, 1, Brow);
                    break;
            }
        }

        /// <summary>La boca de la cara. (x, y) = debajo del hocico, por delante.</summary>
        private static void FaceMouth(byte[] m, sbyte[] s, int x, int y, Face face)
        {
            void R(int dx, int dy, int w, int h, byte c, sbyte sh = 0) => PxRect(m, s, x + dx, y + dy, w, h, c, sh);
            switch (face)
            {
                case Face.Alert: R(0, -1, 3, 3, Brow); R(1, 0, 1, 1, Blood, -1); break;
                case Face.Panic:   // ¡AAAAH!, con la campanilla
                    R(-1, -7, 7, 7, Brow); R(-2, -6, 9, 5, Brow); R(-1, -6, 7, 5, Blood, -1); R(0, -6, 5, 1, Pink); R(0, -1, 5, 1, Teeth); R(2, -3, 1, 2, Pink);
                    break;
                case Face.Shock: R(1, -5, 4, 4, Brow); R(2, -4, 2, 2, Blood, -1); break;
                case Face.Grin:    // de oreja a oreja, con los dientes apretados
                    R(-6, -1, 11, 3, Brow); R(-7, 1, 2, 2, Brow);
                    for (int k = 0; k < 5; k++) R(-5 + k * 2, 0, 1, 1, Teeth);
                    for (int k = 0; k < 5; k++) R(-6 + k * 2, 0, 1, 1, Teeth, -1);
                    break;
                case Face.Dizzy: for (int k = 0; k < 7; k++) R(-3 + k, k % 2 == 0 ? 0 : -1, 1, 1, Brow); R(1, -3, 2, 2, Pink); break;   // con la lengua fuera
                case Face.Angry: R(-4, -1, 8, 2, Brow); for (int k = 0; k < 4; k++) R(-3 + k * 2, 0, 1, 1, Teeth); break;
                case Face.Gulp: for (int k = 0; k < 6; k++) R(-2 + k, k % 4 < 2 ? 0 : 1, 1, 1, Brow); break;
            }
        }

        // ==============================================================
        //  CUÁNDO
        // ==============================================================
        /// <summary>La cara que tiene puesta ahora.</summary>
        public Face Mood { get; private set; }
        /// <summary>Para las pruebas: cuántas veces se ha puesto cada cara en esta partida.</summary>
        public static readonly int[] Seen = new int[(int)Face.Count];
        /// <summary>Solo pruebas: obliga a todas a poner esta cara.</summary>
        public static Face TestFaceOnly;

        private Face eventFace;                 // por algo que ha pasado (un golpe, una muerte...)
        private float eventFrom, eventUntil, moodUntil, nextLookAround, nextFaceSound;
        private bool wasMyTurn;
        private static float nextAnyFaceSound;
        private static bool facesHooked;

        /// <summary>Pone una cara durante un rato (después de <paramref name="delay"/> segundos).</summary>
        public void MakeFace(Face f, float seconds, float delay = 0f) { eventFace = f; eventFrom = Time.time + delay; eventUntil = eventFrom + seconds; }

        private static void HookFaces()
        {
            if (facesHooked) return;
            facesHooked = true;
            NetworkHealth.OnDamagedClient += (h, amount, lethal) =>
            {
                var tm = NetworkTurnManager.Instance;
                var by = tm != null ? tm.CurrentRat : null;
                if (by != null && by.gameObject != h.gameObject && by.TryGetComponent<RatAppearance>(out var ba)) ba.MakeFace(Face.Grin, lethal ? 2.4f : 1.5f, 0.25f);
                if (!lethal && h.TryGetComponent<RatAppearance>(out var a)) a.MakeFace(amount >= 25 ? Face.Dizzy : Face.Angry, amount >= 25 ? 2.2f : 1.5f, 0.35f);
            };
            NetworkHealth.OnDiedClient += (h, by, type) =>
            {
                Vector2 at = h.BodyCenter;
                foreach (var m in NetworkPlayerMovement.All)
                {
                    if (m == null || m == by || m.gameObject == h.gameObject || !m.isActiveAndEnabled || !m.TryGetComponent<RatAppearance>(out var a)) continue;
                    if (Vector2.Distance(m.transform.position, at) < 9f) a.MakeFace(Face.Shock, 1.8f, 0.2f);
                }
            };
        }

        // Lo que hay volando o a punto de reventar. Se mira unas diez veces por segundo para todas a la vez.
        private static readonly List<(Vector2 at, Vector2 vel, float reach)> dangers = new();
        private static float dangersAt = -1f;
        private static NetworkPlayerMovement aimer;
        private static Vector2 aimFrom, aimDir;

        private static void ScanDangers()
        {
            if (Time.time < dangersAt && dangersAt - Time.time < 0.2f) return;
            dangersAt = Time.time + 0.1f;
            dangers.Clear();
            void Add(Component c, float reach) { if (c != null) dangers.Add((c.transform.position, c.TryGetComponent<Rigidbody2D>(out var rb) ? rb.linearVelocity : Vector2.zero, reach)); }
            foreach (var g in FindObjectsByType<NetworkGrenade>(FindObjectsSortMode.None)) Add(g, 4.2f);
            foreach (var g in FindObjectsByType<NetworkMissile>(FindObjectsSortMode.None)) Add(g, 6.5f);
            foreach (var g in FindObjectsByType<NetworkGadget>(FindObjectsSortMode.None)) Add(g, 3.2f);

            // ¿Está apuntando la del turno? Solo con un arma de las que se apuntan, y antes de disparar.
            aimer = null;
            var tm = NetworkTurnManager.Instance;
            var rat = tm != null && !tm.InTransition.Value ? tm.CurrentRat : null;
            if (rat == null || rat.FiredThisTurn || !rat.TryGetComponent<NetworkHealth>(out var h)) return;
            var menu = rat.GetComponentInChildren<WeaponsMenuUI>();
            if (menu == null || !Aimed(menu.SelectedWeapon)) return;
            aimer = rat; aimFrom = h.BodyCenter; aimDir = rat.WeaponForward.normalized;
        }

        private static bool Aimed(WeaponsMenuUI.WeaponId w) => w switch
        {
            WeaponsMenuUI.WeaponId.Bazooka or WeaponsMenuUI.WeaponId.Grenade or WeaponsMenuUI.WeaponId.Shotgun or WeaponsMenuUI.WeaponId.Bat or WeaponsMenuUI.WeaponId.MachineGun
                or WeaponsMenuUI.WeaponId.Flamethrower or WeaponsMenuUI.WeaponId.Sniper or WeaponsMenuUI.WeaponId.Mortar or WeaponsMenuUI.WeaponId.Bow or WeaponsMenuUI.WeaponId.ClusterBomb
                or WeaponsMenuUI.WeaponId.Blowtorch or WeaponsMenuUI.WeaponId.Molotov or WeaponsMenuUI.WeaponId.Banana or WeaponsMenuUI.WeaponId.Bayonet or WeaponsMenuUI.WeaponId.Pistol
                or WeaponsMenuUI.WeaponId.WaterGun or WeaponsMenuUI.WeaponId.WaterBalloon or WeaponsMenuUI.WeaponId.Boomerang or WeaponsMenuUI.WeaponId.Plunger or WeaponsMenuUI.WeaponId.Limpet
                or WeaponsMenuUI.WeaponId.Fireball or WeaponsMenuUI.WeaponId.HolyCheese or WeaponsMenuUI.WeaponId.Hornets or WeaponsMenuUI.WeaponId.ShrinkRay or WeaponsMenuUI.WeaponId.Fireworks
                or WeaponsMenuUI.WeaponId.RatCannon or WeaponsMenuUI.WeaponId.FirePunch => true,
            _ => false,
        };

        /// <summary>El miedo que tiene ahora mismo, de 0 (tan tranquila) a 1 (me muero).</summary>
        private float Fear(Vector2 me)
        {
            float fear = 0f;
            foreach (var (at, vel, reach) in dangers)
            {
                float d = Vector2.Distance(at, me);
                // Si viene hacia ella, asusta desde más lejos
                float come = vel.sqrMagnitude > 4f ? Vector2.Dot(vel.normalized, (me - at).normalized) : 0f;
                float r = reach * (1f + 0.6f * Mathf.Max(0f, come)) * (come < -0.4f ? 0.5f : 1f);
                if (d < r) fear = Mathf.Max(fear, 1.1f - d / r);
            }
            if (aimer != null && aimer != movement)
            {
                Vector2 to = me - aimFrom; float along = Vector2.Dot(to, aimDir);
                if (along > 0f && along < 10f && Mathf.Abs(to.x * aimDir.y - to.y * aimDir.x) < 0.45f + along * 0.06f && !DestructibleTerrain.IsSolidAtWorld(aimFrom + to * 0.33f) && !DestructibleTerrain.IsSolidAtWorld(aimFrom + to * 0.66f))
                    fear = Mathf.Max(fear, 1.05f - along / 10f);
            }
            return fear;
        }

        /// <summary>Elige la cara y devuelve el fotograma (o null para dejar el de siempre).</summary>
        private Sprite FaceTick(Frame f)
        {
            HookFaces();
            bool busy = f == Frame.Hurt || f >= Frame.Walk0 && f <= Frame.Walk3 || health == null || health.IsDead.Value;
            var tm = NetworkTurnManager.Instance;
            bool turn = tm != null && !tm.InTransition.Value && tm.CurrentRatId.Value == movement.NetworkObjectId;
            if (turn && !wasMyTurn && health != null && health.CurrentHealth.Value <= health.MaxHealth * 0.3f) { MakeFace(Face.Gulp, 2f, 0.4f); FaceSound(Face.Gulp); }
            wasMyTurn = turn;

            if (Time.time >= nextLookAround)
            {
                nextLookAround = Time.time + 0.1f;
                ScanDangers();
                float fear = health != null ? Fear(health.BodyCenter) : 0f;
                Face want = TestFaceOnly != Face.None ? TestFaceOnly
                    : fear > 0.55f ? Face.Panic : fear > 0.08f ? Face.Alert
                    : Time.time >= eventFrom && Time.time < eventUntil ? eventFace
                    : health != null && Ratms.World.Storm.Nervous(health.BodyCenter, (int)movement.NetworkObjectId) ? Face.Gulp : Face.None;   // 0.99.23: el temporal
                // El miedo entra al momento; para quitarse, espera un poco (que no parpadee)
                bool worse = want == Face.Panic || Mood == Face.None || want != Face.None && want != Face.Alert;
                if (want != Mood && (worse || Time.time > moodUntil))
                {
                    if (want == Face.Alert || want == Face.Panic) FaceSound(want);
                    if (want != Face.None) Seen[(int)want]++;
                    Mood = want;
                    moodUntil = Time.time + 0.6f;
                }
                else if (want == Mood) moodUntil = Time.time + 0.6f;
            }
            DrawMark(busy ? Face.None : Mood);
            if (busy || Mood == Face.None) return null;
            Frame g = f == Frame.Air || f == Frame.Air1 ? Frame.Air : (int)(Time.time * (Mood == Face.Panic ? 11f : 3f)) % 2 == 0 ? Frame.Idle0 : Frame.Idle1;
            return FaceFrame(Mood, g);
        }

        private void FaceSound(Face face)
        {
            if (Time.time < nextFaceSound || Time.time < nextAnyFaceSound && face != Face.Panic || PlayerPrefs.GetInt("opt_laughs", 1) == 0) return;
            nextFaceSound = Time.time + 3.5f; nextAnyFaceSound = Time.time + 0.45f;
            RatVoice.Say(this, face == Face.Panic ? RatVoice.Kind.Panic : face == Face.Gulp ? RatVoice.Kind.Gulp : RatVoice.Kind.Gasp, face == Face.Panic ? 0.85f : 0.6f);
        }

        // ==============================================================
        //  LOS SIGNOS DE ENCIMA (para que se lea de lejos)
        // ==============================================================
        private SpriteRenderer mark;
        private Face markOf;
        private float markAt;
        private static readonly Dictionary<Face, Sprite> markArt = new();

        private static readonly Dictionary<Face, string[]> MarkRows = new()
        {
            [Face.Alert] = new[] { ".YY.", ".YY.", ".YY.", ".YY.", "....", ".YY." },
            [Face.Panic] = new[] { "RR.RR", "RR.RR", "RR.RR", "RR.RR", ".....", "RR.RR" },
            [Face.Shock] = new[] { "W..W..W", "WW.WW.W", ".W..W..", "......." },
            [Face.Angry] = new[] { ".R.R.", "RR.RR", ".....", "RR.RR", ".R.R." },
            [Face.Dizzy] = new[] { "..Y....", ".YYY..Y", "..Y..YYY", "......Y." },
            [Face.Gulp] = new[] { ".B..", ".B..", "BBB.", "BWB.", ".B.." },
        };

        private static Sprite MarkSprite(Face f)
        {
            if (markArt.TryGetValue(f, out var sp) && sp != null) return sp;
            if (!MarkRows.TryGetValue(f, out var rows)) return null;
            int w = 0; foreach (var r in rows) w = Mathf.Max(w, r.Length);
            int W = w + 2, H = rows.Length + 2;
            var px = new Color32[W * H];
            Color32 Of(char c) => c switch { 'Y' => new Color32(255, 210, 63, 255), 'R' => new Color32(236, 52, 43, 255), 'B' => new Color32(120, 190, 240, 255), 'W' => new Color32(245, 240, 226, 255), _ => new Color32(0, 0, 0, 0) };
            for (int y = 0; y < rows.Length; y++) for (int x = 0; x < rows[y].Length; x++) px[(H - 2 - y) * W + x + 1] = Of(rows[y][x]);
            var o = (Color32[])px.Clone();   // con su contorno, como las ratas
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    if (px[y * W + x].a > 0) continue;
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++) for (int dx = -1; dx <= 1; dx++) { int u = x + dx, v = y + dy; if (u >= 0 && v >= 0 && u < W && v < H && px[v * W + u].a > 0) { near = true; break; } }
                    if (near) o[y * W + x] = new Color32(27, 26, 36, 255);
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(o); t.Apply();
            return markArt[f] = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 26f, 0, SpriteMeshType.FullRect);
        }

        private void DrawMark(Face f)
        {
            var art = f == Face.None ? null : MarkSprite(f);
            if (art == null) { if (mark != null && mark.enabled) mark.enabled = false; markOf = Face.None; return; }
            if (mark == null)
            {
                var go = new GameObject("SignoDeSusto") { layer = DeathReplay.LabelLayer };
                go.transform.SetParent(transform, false);
                mark = go.AddComponent<SpriteRenderer>();
                mark.sortingLayerID = sr.sortingLayerID; mark.sortingOrder = sr.sortingOrder + 6;
            }
            if (markOf != f) { markOf = f; markAt = Time.time; mark.sprite = art; }
            mark.enabled = sr.enabled;
            float t = Time.time - markAt, pop = t < 0.12f ? Mathf.Lerp(0.3f, 1.35f, t / 0.12f) : Mathf.Lerp(1.35f, 1f, (t - 0.12f) / 0.1f);
            // Por delante de la cara y a media altura del cartel de vida, para no taparlo
            float dir = movement.FacingRight ? 1f : -1f;
            Vector3 at = sr.transform.position + new Vector3(dir * 0.62f, 0.72f, 0f);
            float rot = 0f;
            switch (f)
            {
                case Face.Panic: at += (Vector3)(Random.insideUnitCircle * 0.025f); break;
                case Face.Dizzy: at = sr.transform.position + new Vector3(Mathf.Cos(Time.time * 5f) * 0.3f, 1.02f + Mathf.Sin(Time.time * 5f) * 0.07f, 0f); break;
                case Face.Gulp: at.x -= dir * 0.95f; at.y -= Mathf.Repeat(t, 0.8f) * 0.3f; break;
                case Face.Angry: pop *= 1f + 0.12f * Mathf.Sin(Time.time * 16f); break;
                case Face.Shock: rot = -8f * dir; break;
            }
            mark.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, rot));
            Vector3 ls = transform.lossyScale;
            mark.transform.localScale = new Vector3(pop / Mathf.Max(0.0001f, Mathf.Abs(ls.x)), pop / Mathf.Max(0.0001f, Mathf.Abs(ls.y)), 1f);
        }
    }
}
