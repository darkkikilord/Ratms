using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.84 — Ventana para elegir QUÉ modificadores pueden salir en el modo
    ///  Caos (Reglas → Modo: Caos → "Modificadores"). Se guarda en
    ///  <see cref="Chaos.EnabledMask"/>; en online manda la del anfitrión.
    /// </summary>
    public class ChaosPicker : MonoBehaviour
    {
        private static ChaosPicker instance;
        public static bool IsOpen => instance != null;

        private static readonly (string title, ChaosMod from, ChaosMod to)[] Groups =
        {
            ("Armas", ChaosMod.RubberNades, ChaosMod.ClusterAll),
            ("Ratas", ChaosMod.Moon, ChaosMod.HotPotato),
            ("Mapa y turnos", ChaosMod.CrateRain, ChaosMod.MusicalChairs),
        };

        public static void Open()
        {
            if (instance == null) instance = new GameObject("ElegirCaos").AddComponent<ChaosPicker>();
        }

        public static void Close()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
            PlayerPrefs.Save();
        }

        private void Update() { if (Input.GetKeyDown(KeyCode.Escape) || TrenchGUI.PadBack()) Close(); }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: ChaosPicker.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            GUI.depth = -40;
            TrenchGUI.Begin(1420f, 890f);
            TrenchGUI.Dim(0.6f);
            var r = new Rect((TrenchGUI.VW - 1380f) * 0.5f, (TrenchGUI.VH - 850f) * 0.5f, 1380f, 850f);
            TrenchGUI.Panel(r);
            TrenchGUI.Title(new Rect(r.x, r.y + 16f, r.width, 50f), "MODIFICADORES DEL CAOS");
            uint mask = Chaos.EnabledMask;
            float colW = (r.width - 80f - 40f) / 3f;
            for (int g = 0; g < Groups.Length; g++)
            {
                float x = r.x + 40f + g * (colW + 20f), y = r.y + 88f;
                TrenchGUI.Heading(new Rect(x, y, colW, 34f), Groups[g].title);
                y += 40f;
                for (int i = (int)Groups[g].from; i <= (int)Groups[g].to; i++)
                {
                    var m = (ChaosMod)i;
                    bool on = (mask & (1u << i)) != 0;
                    var icon = Chaos.Icon(m);
                    if (icon != null) GUI.DrawTexture(new Rect(x, y + 2f, 34f, 34f), icon.texture, ScaleMode.ScaleToFit, true);
                    if (TrenchGUI.Check(new Rect(x + 42f, y, colW - 42f, 38f), Chaos.NameEs(m), on) != on) mask ^= 1u << i;
                    y += 40f;
                    TrenchGUI.Small(new Rect(x + 46f, y - 1f, colW - 46f, 22f), Chaos.DescEs(m));
                    y += 24f;
                }
            }
            if (mask != Chaos.EnabledMask) Chaos.EnabledMask = mask;
            float by = r.yMax - 66f;
            if (TrenchGUI.Button(new Rect(r.x + 40f, by, 240f, 46f), "Todos")) Chaos.EnabledMask = Chaos.AllMask;
            if (TrenchGUI.Button(new Rect(r.x + 300f, by, 240f, 46f), "Ninguno")) Chaos.EnabledMask = 0u;
            if (Chaos.EnabledCount < Chaos.ActiveAtOnce)
                TrenchGUI.Small(new Rect(r.x + 560f, by + 8f, 480f, 30f), "Con menos de dos, el Caos se queda en nada.");
            if (TrenchGUI.Button(new Rect(r.xMax - 280f, by, 240f, 46f), "Listo", big: true)) Close();
            if (Event.current.isMouse) Event.current.Use();   // que el clic no llegue al menú de detrás
            TrenchGUI.End();
        }
    }
}
