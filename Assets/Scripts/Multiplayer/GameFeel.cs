using System.Collections.Generic;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.51 — SENSACIÓN DE JUEGO. Que todo lo que haces tenga respuesta:
    ///   • CARGA: un tono que sube mientras mantienes (bazuca, granada y todo lo
    ///     que se carga); al máximo, "¡ting!" y la rata tiembla de fuerza.
    ///   • CAMBIO DE ARMA: su dibujo y nombre saltan encima de la rata (lo ven
    ///     todos: así sabes qué va a sacar el otro) + clac-clac de recargar.
    ///   • DISPARO: empujón de cámara hacia atrás.
    ///   • ACIERTO: "¡tic!" de acierto para el que disparó y golpe de cámara
    ///     según el daño (más fuerte si la mata).
    ///   • ATERRIZAJE FUERTE: polvo en los pies y golpe sordo.
    ///  Todo es local (no manda nada por red): solo mira lo que ya pasa.
    /// </summary>
    public class GameFeel : MonoBehaviour
    {
        private static GameFeel instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("[SensacionDeJuego]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameFeel>();
        }

        private AudioSource chargeSrc;
        private bool maxedThisCharge;
        private ulong lastRatId = ulong.MaxValue;
        private W lastWeapon = W.None;
        private bool wasFired;

        // Cartel de arma equipada
        private Transform popRat;
        private W popWeapon;
        private float popAt = -10f;
        private const float PopLife = 1.5f;

        private void OnEnable() => NetworkHealth.OnDamagedClient += OnDamaged;
        private void OnDisable() => NetworkHealth.OnDamagedClient -= OnDamaged;

        // ==============================================================
        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: GameFeel.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            var tm = NetworkTurnManager.Instance;
            var rat = tm != null && !tm.GameEnded.Value ? tm.CurrentRat : null;
            UpdateEquip(rat);
            UpdateCharge(rat);
            UpdateFire(rat);
            UpdateLandings();
        }

        // ---------------- Cambio de arma ----------------
        private void UpdateEquip(NetworkPlayerMovement rat)
        {
            if (rat == null) { lastRatId = ulong.MaxValue; return; }
            var menu = rat.GetComponentInChildren<WeaponsMenuUI>();
            if (menu == null) return;
            var w = menu.SelectedWeapon;
            if (rat.NetworkObjectId != lastRatId) { lastRatId = rat.NetworkObjectId; lastWeapon = w; return; }   // turno nuevo: no cuenta
            if (w == lastWeapon) return;
            lastWeapon = w;
            if (w == W.None) return;
            popRat = rat.transform; popWeapon = w; popAt = Time.time;
            WeaponFeel.Equip(rat, w);   // 1.0: cada una se carga a su manera
            Sfx.Play(Sfx.Id.Equip, rat.IsOwner ? 0.7f : 0.35f, 0.08f);
        }

        // ---------------- Carga ----------------
        private void UpdateCharge(NetworkPlayerMovement rat)
        {
            float f = -1f;
            if (rat != null && rat.IsOwner)
            {
                var baz = rat.GetComponentInChildren<NetworkBazooka>();
                var gre = rat.GetComponentInChildren<NetworkGrenadeThrower>();
                var tr = rat.GetComponent<NetworkTrenchArsenal>();
                if (baz != null && baz.IsCharging) f = baz.CurrentForce / Mathf.Max(0.01f, baz.MaxForce);
                else if (gre != null && gre.IsCharging) f = gre.CurrentForce / Mathf.Max(0.01f, gre.MaxForce);
                else if (tr != null && tr.IsCharging) f = tr.ChargeFraction;
            }
            if (f < 0f || Application.isBatchMode)
            {
                if (chargeSrc != null && chargeSrc.isPlaying) chargeSrc.Stop();
                maxedThisCharge = false;
                return;
            }
            EnsureChargeSource();
            float vol = 0.22f * PlayerPrefs.GetFloat("opt_master", 0.8f) * PlayerPrefs.GetFloat("opt_sfx", 0.8f);
            chargeSrc.volume = vol;
            chargeSrc.pitch = Mathf.Lerp(0.75f, 2.1f, f);
            if (!chargeSrc.isPlaying) chargeSrc.Play();
            if (f >= 0.995f && !maxedThisCharge)
            {
                maxedThisCharge = true;
                Sfx.Play(Sfx.Id.MaxCharge, 0.6f, 0f);
                CameraFollow.Instance?.Shake(0.03f, 0.25f);
            }
        }

        private void EnsureChargeSource()
        {
            if (chargeSrc != null) return;
            chargeSrc = gameObject.AddComponent<AudioSource>();
            chargeSrc.loop = true; chargeSrc.playOnAwake = false; chargeSrc.spatialBlend = 0f;
            // Zumbido de "muelle que se tensa": dos tonos + vibrato, en bucle limpio
            const int rate = 44100;
            int n = rate / 2;   // 0,5 s exactos (los ciclos cierran: 220 y 330 Hz)
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float vib = 1f + 0.5f * Mathf.Sin(2f * Mathf.PI * 12f * t);
                float s = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.25f
                        + Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 110f * t)) * 0.08f;
                d[i] = s * 0.5f * (0.75f + 0.25f * vib);
            }
            var clip = AudioClip.Create("carga", n, 1, rate, false);
            clip.SetData(d, 0);
            chargeSrc.clip = clip;
        }

        // ---------------- Disparo ----------------
        private void UpdateFire(NetworkPlayerMovement rat)
        {
            bool fired = rat != null && rat.FiredThisTurn;
            if (fired && !wasFired && rat.IsOwner)
            {
                CameraFollow.Instance?.Kick(-rat.WeaponForwardPublic, 0.35f);
                CameraFollow.Instance?.Punch(0.3f);
            }
            wasFired = fired;
        }

        // ---------------- Aciertos ----------------
        private void OnDamaged(NetworkHealth victim, int amount, bool lethal)
        {
            if (victim == null || amount <= 0) return;
            var tm = NetworkTurnManager.Instance;
            var shooter = tm != null ? tm.CurrentRat : null;
            bool mineShot = shooter != null && shooter.IsOwner;
            bool victimMine = victim.IsOwner;
            // Golpe de cámara para todos, más fuerte cuanto más daño
            CameraFollow.Instance?.Punch(Mathf.Clamp01(amount / 45f) + (lethal ? 0.4f : 0f));
            // Al que disparó: confirmación de acierto (si le ha dado a otro)
            if (mineShot && !victimMine)
            {
                float pitch = Mathf.Lerp(0.9f, 1.5f, Mathf.Clamp01(amount / 60f));
                Sfx.PlayPitched(Sfx.Id.HitMark, lethal ? 0.75f : 0.5f, pitch);
                if (lethal) Sfx.PlayPitched(Sfx.Id.Ding, 0.45f, 0.8f);
                hitMarkAt = Time.time; hitMarkBig = lethal || amount >= 30;
                hitMarkPos = victim.BodyCenter;
            }
        }
        private float hitMarkAt = -10f;
        private bool hitMarkBig;
        private Vector2 hitMarkPos;

        // ---------------- Aterrizajes ----------------
        private readonly Dictionary<NetworkPlayerMovement, (Vector2 pos, float vy)> track = new();
        private readonly Dictionary<NetworkPlayerMovement, float> stride = new();   // 0.99.5: lo que lleva corrido desde la última nubecilla
        private float scanAt, trackAt;
        private readonly List<NetworkPlayerMovement> rats = new();

        private void UpdateLandings()
        {
            if (Time.time >= scanAt)
            {
                scanAt = Time.time + 1f;
                rats.Clear();
                rats.AddRange(FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None));
            }
            // 0.99.5: se mide cada 0,05 s, no en cada fotograma: la física va a 50 pasos por segundo y, a
            // muchos FPS, en casi todos los fotogramas la rata "no se mueve" y en el resto va disparada.
            float dt = Time.time - trackAt;
            if (dt < 0.05f) return;
            trackAt = Time.time;
            foreach (var m in rats)
            {
                if (m == null) continue;
                Vector2 p = m.transform.position;
                if (!track.TryGetValue(m, out var prev)) { track[m] = (p, 0f); continue; }
                float vy = (p.y - prev.pos.y) / dt;
                // 0.99.5: polvo al correr (cada medio cuerpo) y al caer de un salto
                float dx = p.x - prev.pos.x;
                if (Mathf.Abs(dx) > 1.2f * dt && Mathf.Abs(dx) < 1f && Mathf.Abs(vy) < 4f)
                {
                    stride.TryGetValue(m, out float run);
                    run += Mathf.Abs(dx);
                    if (run > 0.5f)
                    {
                        run = 0f;
                        if (Feet(m, out var at) && Ratms.World.DestructibleTerrain.IsSolidAtWorld(at + Vector2.down * 0.1f) && !Ratms.World.WaterPools.IsWater(at + Vector2.up * 0.1f)) Fx.RunDust(at, Mathf.Sign(dx));
                    }
                    stride[m] = run;
                }
                if (prev.vy < -3.5f && prev.vy >= -8f && vy > -1f && (p - prev.pos).sqrMagnitude < 4f && Feet(m, out var soft)) Fx.LandDust(soft, 0f);
                // Venía cayendo rápido y se ha parado en seco → aterrizaje
                if (prev.vy < -8f && vy > -1f && (p - prev.pos).sqrMagnitude < 4f)
                {
                    var h = m.GetComponent<NetworkHealth>();
                    if (h == null || !h.IsDead.Value)
                    {
                        float k = Mathf.Clamp01((-prev.vy - 8f) / 10f);
                        Vector2 feet = h != null ? new Vector2(h.BodyCenter.x, h.FeetY) : p;
                        Fx.Dust(feet, Vector2.up, 4 + Mathf.RoundToInt(6 * k));
                        Fx.LandDust(feet, 0.3f + 0.7f * k);
                        Sfx.PlayPitched(Sfx.Id.Whack, 0.2f + 0.25f * k, 0.55f);
                        if (k > 0.4f) CameraFollow.Instance?.Shake(0.05f + 0.1f * k, 0.2f);
                    }
                }
                track[m] = (p, vy);
            }
        }

        private static bool Feet(NetworkPlayerMovement m, out Vector2 at)
        {
            at = default;
            var h = m.GetComponent<NetworkHealth>();
            if (h == null || h.IsDead.Value) return false;
            at = new Vector2(h.BodyCenter.x, h.FeetY);
            return true;
        }

        // ==============================================================
        //  DIBUJO: cartel del arma y marca de acierto
        // ==============================================================
        private GUIStyle nameStyle;

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: GameFeel.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (Event.current.type != EventType.Repaint) return;
            var cam = Camera.main;
            if (cam == null) return;
            float s = Screen.height / 1080f;
            DrawEquipPop(cam, s);
            DrawHitMark(cam, s);
        }

        private void DrawEquipPop(Camera cam, float s)
        {
            float t = Time.time - popAt;
            if (popRat == null || t > PopLife || (WeaponsMenuUI.AnyOpen)) return;   // con el arsenal abierto ya está la ficha
            var icon = WeaponsMenuUI.IconOf(popWeapon);
            string name = WeaponsMenuUI.ShortName(popWeapon);
            Vector3 sp = cam.WorldToScreenPoint(popRat.position + Vector3.up * 1.9f);
            if (sp.z < 0f) return;
            // Salta (rebote) y luego sube y se desvanece
            float pop = t < 0.25f ? EaseOutBack(t / 0.25f) : 1f;
            float alpha = t > PopLife - 0.4f ? (PopLife - t) / 0.4f : 1f;
            float rise = Mathf.Max(0f, t - 0.9f) * 30f * s;
            float sc = s * pop;
            if (nameStyle == null)
                nameStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, font = Ratms.UI.Flat.Heavy.font, clipping = TextClipping.Overflow };
            nameStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(24 * sc));
            float iconBox = 64f * sc;
            float w = Mathf.Max(iconBox, nameStyle.CalcSize(new GUIContent(name)).x) + 24f * sc;
            float h = iconBox + 34f * sc;
            var r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y - h - rise, w, h);
            var c = GUI.color;
            GUI.color = new Color(1f, 0.98f, 0.94f, 0.95f * alpha);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = new Color(0.85f, 0.2f, 0.17f, alpha);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 3f * sc, r.width, 3f * sc), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            if (icon != null)
            {
                var tr = icon.textureRect; var tex = icon.texture;
                float k = Mathf.Min((iconBox - 6f) / tr.width, (iconBox - 6f) / tr.height);
                float iw = tr.width * k, ih = tr.height * k;
                GUI.DrawTextureWithTexCoords(new Rect(r.center.x - iw * 0.5f, r.y + 4f * sc + (iconBox - ih) * 0.5f, iw, ih), tex,
                    new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
            }
            nameStyle.normal.textColor = new Color(0.1f, 0.09f, 0.14f, alpha);
            GUI.Label(new Rect(r.x, r.yMax - 32f * sc, r.width, 28f * sc), name, nameStyle);
            GUI.color = c;
        }

        private void DrawHitMark(Camera cam, float s)
        {
            float t = Time.time - hitMarkAt;
            if (t > 0.35f) return;
            Vector3 sp = cam.WorldToScreenPoint(hitMarkPos);
            if (sp.z < 0f) return;
            float a = 1f - t / 0.35f;
            float size = (hitMarkBig ? 34f : 24f) * s * (1f + t * 1.5f);
            float th = 4f * s;
            var c = GUI.color;
            GUI.color = hitMarkBig ? new Color(1f, 0.3f, 0.2f, a) : new Color(1f, 1f, 1f, a);
            var center = new Vector2(sp.x, Screen.height - sp.y);
            // Cuatro rayitas en X (la "marca de acierto" de los shooters)
            for (int i = 0; i < 4; i++)
            {
                float ang = 45f + 90f * i;
                var m = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang, center);
                GUI.DrawTexture(new Rect(center.x + size * 0.35f, center.y - th * 0.5f, size * 0.45f, th), Texture2D.whiteTexture);
                GUI.matrix = m;
            }
            GUI.color = c;
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
