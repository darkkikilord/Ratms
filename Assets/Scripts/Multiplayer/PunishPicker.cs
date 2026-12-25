using Ratms.UI;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.97 — VENTANA DEL CASTIGO: al equipo que se ha quedado sin ratas le salen
    ///  tres cartas del Caos y elige con cuál fastidiar a los demás (con ratón o
    ///  con el mando). Los demás ven quién está eligiendo y cuánto le queda.
    /// </summary>
    public class PunishPicker : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<PunishPicker>() != null) return;
            var go = new GameObject("[Castigo]");
            DontDestroyOnLoad(go);
            go.AddComponent<PunishPicker>();
        }

        private bool sent;
        private float openedAt;
        private int lastTeam = -1;

        /// <summary>Para las pruebas: ¿le está saliendo la ventana a este PC?</summary>
        public static bool Showing { get; private set; }

        private static float opened0;
        /// <summary>0.99.20: «X está eligiendo el castigo… 8», para quien lo quiera escribir en su sitio (null si nadie elige).</summary>
        public static string Waiting()
        {
            var tm = NetworkTurnManager.Instance;
            if (tm == null || !tm.IsSpawned || !tm.PunishPending) return null;
            return Loc.F("{0} está eligiendo el castigo…  {1}", tm.TeamDisplayName(tm.PunishTeam.Value).ToUpperInvariant(), Mathf.CeilToInt(Mathf.Max(0f, 14f - (Time.unscaledTime - opened0))));
        }
        /// <summary>¿Me toca a mí elegir el castigo? (el cartel de victoria espera a que acabe)</summary>
        public static bool Mine { get { var tm = NetworkTurnManager.Instance; return tm != null && tm.IsSpawned && tm.PunishPending && !sentNow && IChoose(tm); } }
        private static bool sentNow;

        private static bool IChoose(NetworkTurnManager tm)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null) return false;
            foreach (var m in NetworkPlayerMovement.All)
                if (m != null && m.OwnerClientId == nm.LocalClientId && m.TeamIndex.Value == tm.PunishTeam.Value && !m.IsTestDummy) return true;
            return false;
        }

        private void OnGUI()
        {
            Showing = false;
            var tm = NetworkTurnManager.Instance;
            if (tm == null || !tm.IsSpawned || !tm.PunishPending) { sent = sentNow = false; lastTeam = -1; return; }
            if (FinalCut.Active || DeathReplay.OwnsCamera) return;   // 0.99.13: primero, que se vea la muerte
            if (tm.PunishTeam.Value != lastTeam) { lastTeam = tm.PunishTeam.Value; openedAt = opened0 = Time.unscaledTime; sent = sentNow = false; }
            GUI.depth = -40;   // por encima de la pantalla de victoria
            TrenchGUI.Begin(1140f, 510f);
            string team = tm.TeamDisplayName(tm.PunishTeam.Value).ToUpperInvariant();
            float left = Mathf.Max(0f, 14f - (Time.unscaledTime - openedAt));

            if (!IChoose(tm) || sent)
            {
                if (VictoryOverlay.Showing) { TrenchGUI.End(); return; }   // lo dice el propio cartel de victoria
                // Los demás: un cartelito abajo del todo (arriba tapaba quién ha ganado)
                var r0 = new Rect((TrenchGUI.VW - 760f) * 0.5f, TrenchGUI.VH - 72f, 760f, 60f);
                TrenchGUI.Panel(r0);
                TrenchGUI.Label(new Rect(r0.x + 20f, r0.y + 12f, r0.width - 40f, 36f), Loc.F("{0} está eligiendo el castigo…  {1}", team, Mathf.CeilToInt(left)));
                TrenchGUI.End();
                return;
            }

            Showing = true;
            TrenchGUI.Dim(0.5f);
            var r = new Rect((TrenchGUI.VW - 1100f) * 0.5f, (TrenchGUI.VH - 470f) * 0.5f, 1100f, 470f);
            TrenchGUI.Panel(r);
            TrenchGUI.Title(new Rect(r.x, r.y + 16f, r.width, 50f), Loc.F("¡{0}, elige el castigo!", team));
            TrenchGUI.Small(new Rect(r.x + 40f, r.y + 72f, r.width - 80f, 30f),
                tm.PunishForRematch.Value ? Loc.T("Os habéis quedado sin ratas: este modificador fastidiará la primera ronda de la revancha.")
                                          : Loc.T("Os habéis quedado sin ratas: este modificador fastidiará a los que quedan durante una ronda."));
            float cw = (r.width - 80f - 40f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var card = NetworkTurnManager.OfferCard(tm.PunishOffer.Value, i);
                var cr = new Rect(r.x + 40f + i * (cw + 20f), r.y + 116f, cw, 270f);
                var icon = Chaos.Icon(card);
                if (icon != null && Event.current.type == EventType.Repaint)
                {
                    var tr = icon.textureRect;
                    float s = 88f;
                    GUI.DrawTextureWithTexCoords(new Rect(cr.center.x - s * 0.5f, cr.y + 70f, s, s), icon.texture,
                        new Rect(tr.x / icon.texture.width, tr.y / icon.texture.height, tr.width / icon.texture.width, tr.height / icon.texture.height));
                }
                if (TrenchGUI.Button(new Rect(cr.x, cr.y, cw, 56f), Chaos.NameEs(card), big: true))
                {
                    tm.ChoosePunishServerRpc((byte)card);
                    sent = sentNow = true;
                    Sfx.Play(Sfx.Id.Tap, 0.64f, 0.1f);
                }
                TrenchGUI.Small(new Rect(cr.x + 6f, cr.y + 170f, cw - 12f, 100f), Chaos.DescEs(card));
            }
            TrenchGUI.Small(new Rect(r.x + 40f, r.yMax - 52f, r.width - 80f, 30f), Loc.F("Si no eliges, sale uno al azar en {0} s", Mathf.CeilToInt(left)));
            TrenchGUI.End();
        }
    }
}
