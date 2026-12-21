using Ratms.UI;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.96 — LA MIRA DEL MANDO. Jugando con mando y con un arma de "elegir el
    ///  sitio" en la mano (ataque aéreo, teletransporte, sacos terreros...), sale
    ///  una mira junto a tu rata que se mueve con el stick derecho; disparar (○ / B)
    ///  confirma el sitio. Cerca del borde, la cámara la sigue (como con el ratón).
    /// </summary>
    public class PadCursor : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<PadCursor>() != null) return;
            var go = new GameObject("[Mira del mando]");
            DontDestroyOnLoad(go);
            go.AddComponent<PadCursor>();
        }

        private Vector2 pos;
        private bool wasShown;
        private ulong forRat = ulong.MaxValue;
        private WeaponsMenuUI.WeaponId forWeapon;
        private Texture2D tex;

        /// <summary>Para las pruebas: ¿quiere la mira ahora?</summary>
        public static bool Wanted { get; private set; }

        private void Update()
        {
            Wanted = Want(out var rat, out var weapon);
            if (!Wanted) { wasShown = false; return; }
            var cam = Camera.main;
            if (!wasShown || rat.NetworkObjectId != forRat || weapon != forWeapon)
            {
                // Empieza un poco por delante de la rata, hacia donde mira
                Vector3 sp = cam.WorldToScreenPoint(rat.transform.position);
                pos = new Vector2(sp.x + (rat.FacingRight ? 1f : -1f) * Screen.height * 0.12f, sp.y + Screen.height * 0.08f);
                forRat = rat.NetworkObjectId; forWeapon = weapon;
            }
            wasShown = true;
            Vector2 stick = Pad.RightStick;
            // 0.96: también con la cruceta, para afinar
            if (Pad.Held(Pad.Btn.DLeft)) stick.x -= 0.35f;
            if (Pad.Held(Pad.Btn.DRight)) stick.x += 0.35f;
            if (Pad.Held(Pad.Btn.DUp)) stick.y += 0.35f;
            if (Pad.Held(Pad.Btn.DDown)) stick.y -= 0.35f;
            float speed = Screen.height * 0.95f;
            pos += stick * speed * Time.unscaledDeltaTime;
            pos.x = Mathf.Clamp(pos.x, 0f, Screen.width);
            pos.y = Mathf.Clamp(pos.y, 0f, Screen.height);
            ScreenPointer.Keep(pos);
        }

        private static bool Want(out NetworkPlayerMovement rat, out WeaponsMenuUI.WeaponId weapon)
        {
            rat = null; weapon = WeaponsMenuUI.WeaponId.None;
            if (!Pad.Active || Camera.main == null || PauseMenu.IsOpen) return false;
            var tm = NetworkTurnManager.Instance;
            if (tm == null || tm.InTransition.Value) return false;
            rat = tm.CurrentRat;
            if (rat == null || !rat.IsOwner || rat.FiredThisTurn) return false;
            var menu = rat.GetComponentInChildren<WeaponsMenuUI>();
            if (menu == null || menu.IsVisible) return false;
            weapon = menu.SelectedWeapon;
            return WeaponsMenuUI.ClickTargeted(weapon);
        }

        private void OnGUI()
        {
            if (!ScreenPointer.PadCursor || Event.current.type != EventType.Repaint) return;
            if (tex == null) tex = MakeTex();
            float s = Mathf.Max(28f, Screen.height / 22f);
            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 7f);
            var p = ScreenPointer.CursorRaw;
            var r = new Rect(p.x - s * pulse * 0.5f, Screen.height - p.y - s * pulse * 0.5f, s * pulse, s * pulse);
            var c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), tex);
            GUI.color = new Color(1f, 0.85f, 0.35f, 1f);
            GUI.DrawTexture(r, tex);
            GUI.color = c;
        }

        /// <summary>Mira en píxeles: círculo con cuatro marcas y punto en el centro.</summary>
        private static Texture2D MakeTex()
        {
            const int n = 33;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - c, dy = y - c, d = Mathf.Sqrt(dx * dx + dy * dy);
                    bool ring = d > 11f && d < 13.5f;
                    bool ticks = (Mathf.Abs(dx) < 1.2f && Mathf.Abs(dy) > 5f && Mathf.Abs(dy) < 16f) || (Mathf.Abs(dy) < 1.2f && Mathf.Abs(dx) > 5f && Mathf.Abs(dx) < 16f);
                    bool dot = d < 2f;
                    px[y * n + x] = ring || ticks || dot ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
    }
}
