using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.35 — Pantalla "HOJA DE SERVICIOS": estadísticas de por vida a la
    ///  izquierda y los LOGROS a la derecha (conseguidos en dorado, el resto con
    ///  su barra de progreso y, si lo tienen, el sombrero que desbloquean).
    ///  Se abre desde Jugar → "Logros". ESC o "Volver" la cierran.
    /// </summary>
    public class CareerOverlay : MonoBehaviour
    {
        private static CareerOverlay instance;
        public static bool IsOpen => instance != null;
        private int page;

        public static void Open()
        {
            if (instance != null) return;
            instance = new GameObject("HojaDeServicios").AddComponent<CareerOverlay>();
        }

        public static void Close()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: CareerOverlay.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (Input.GetKeyDown(KeyCode.Escape) || TrenchGUI.PadBack()) Close();
        }

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: CareerOverlay.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            GUI.depth = -40;
            TrenchGUI.Begin(1540f, 1000f);
            TrenchGUI.Dim(0.55f);
            var r = new Rect((TrenchGUI.VW - 1500f) * 0.5f, (TrenchGUI.VH - 960f) * 0.5f, 1500f, 960f);
            TrenchGUI.Panel(r);
            TrenchGUI.Title(new Rect(r.x, r.y + 16f, r.width, 50f), "HOJA DE SERVICIOS");
            var d = Career.Stats;

            // --- Estadísticas ---
            float x = r.x + 40f, y = r.y + 96f, w = 440f;
            TrenchGUI.Heading(new Rect(x, y, w, 34f), "Estadísticas");
            y += 44f;
            void Row(string label, string value)
            {
                TrenchGUI.Small(new Rect(x, y, w - 120f, 30f), label);
                var al = TrenchGUI.LabelStyle.alignment;
                TrenchGUI.LabelStyle.alignment = TextAnchor.MiddleRight;
                TrenchGUI.Label(new Rect(x + w - 160f, y - 3f, 160f, 34f), value);
                TrenchGUI.LabelStyle.alignment = al;
                y += 36f;
            }
            Row("Partidas jugadas", d.matches.ToString());
            Row("Victorias", d.wins.ToString());
            Row("Ratas enemigas reventadas", d.kills.ToString());
            Row("Fuego amigo", d.ownKills.ToString());
            Row("Ratas tuyas caídas", d.deaths.ToString());
            Row("Daño hecho", d.damage.ToString());
            Row("Mejor golpe", d.bestHit.ToString());
            Row("Más bajas en un turno", d.bestTurnKills.ToString());
            Row("Ahogadas", d.killsByType[(int)DamageType.Water].ToString());
            Row("Con fuego", d.killsByType[(int)DamageType.Fire].ToString());
            Row("Con explosiones", d.killsByType[(int)DamageType.Explosion].ToString());
            Row("A golpes", d.killsByType[(int)DamageType.Melee].ToString());
            Row("A balazos", d.killsByType[(int)DamageType.Bullet].ToString());
            Row("Burlas", d.taunts.ToString());
            int got = 0;
            foreach (var a in Career.All) if (Career.IsUnlocked(a.id)) got++;
            y += 10f;
            TrenchGUI.Label(new Rect(x, y, w, 34f), Loc.F("Logros: {0} de {1}", got, Career.All.Length), Flat.Red);

            // --- Logros (2 columnas) ---
            float gx = r.x + 520f, gy = r.y + 96f, gw = r.width - 560f;
            const float cellH = 96f;
            float colW = (gw - 12f) * 0.5f;
            int rows = Mathf.FloorToInt((r.height - 200f) / cellH), per = rows * 2, pages = (Career.All.Length + per - 1) / per;
            page = Mathf.Clamp(page, 0, pages - 1);
            for (int k = 0; k < per && page * per + k < Career.All.Length; k++)
            {
                var a = Career.All[page * per + k];
                bool done = Career.IsUnlocked(a.id);
                var cell = new Rect(gx + k % 2 * (colW + 12f), gy + k / 2 * cellH, colW, cellH - 10f);
                Flat.Fill(cell, done ? Flat.Yellow : Flat.Sand);
                string prize = a.hat.HasValue ? Loc.F("Premio: {0}", Loc.T(RatLook.HatName(a.hat.Value))) : "";
                float pw = prize.Length > 0 ? Mathf.Min(cell.width * 0.45f, Flat.Wide(prize, Flat.Body, 22)) : 0f;
                Flat.Txt(new Rect(cell.x + 14f, cell.y + 6f, cell.width - pw - 40f, 36f), a.name, Flat.Heavy, 28, Flat.Ink, TextAnchor.MiddleLeft);
                if (pw > 0f) Flat.Txt(new Rect(cell.xMax - pw - 12f, cell.y + 8f, pw, 32f), prize, Flat.Body, 22, done ? Flat.Ink : Flat.Red, TextAnchor.MiddleRight);   // el premio, a la derecha del título
                Flat.Txt(new Rect(cell.x + 14f, cell.y + 42f, cell.width - 28f, 28f), a.desc, Flat.Body, 23, done ? Flat.Ink : Flat.Soft, TextAnchor.MiddleLeft);
                if (done) continue;
                var bar = new Rect(cell.x, cell.yMax - 7f, cell.width, 7f);
                Flat.Fill(bar, Flat.SandLo);
                Flat.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Min(a.progress(d), a.goal) / Mathf.Max(1f, a.goal), bar.height), Flat.Red);
            }
            if (pages > 1)
            {
                int step = TrenchGUI.Stepper(new Rect(gx, r.yMax - 84f, 300f, 56f), "", $"{page + 1} / {pages}", 0f);
                float wheel = Event.current.type == EventType.ScrollWheel ? Event.current.delta.y : 0f;
                if (wheel != 0f) { step = wheel > 0f ? 1 : -1; Event.current.Use(); }
                page = Mathf.Clamp(page + step, 0, pages - 1);
            }

            if (TrenchGUI.Button(new Rect(r.xMax - 260f, r.yMax - 84f, 220f, 56f), "Volver", dark: true)) Close();
            TrenchGUI.End();
        }
    }
}
