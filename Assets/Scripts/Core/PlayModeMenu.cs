using System;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  Panel del botón "Jugar": PRÁCTICA (tú solo contra dianas) o PARTIDA
    ///  LOCAL en el mismo PC, con todas sus reglas. Estilo <see cref="TrenchGUI"/>.
    ///  Las reglas se guardan en <see cref="MatchRules"/> (se recuerdan).
    /// </summary>
    public class PlayModeMenu : MonoBehaviour
    {
        public Action OnPractice;
        public Action OnLocal;
        public Action OnBack;
        public Action OnTeam;

        private void OnGUI()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: PlayModeMenu.OnGUI");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            TrenchGUI.Begin(1440f, 1080f);
            Flat.FullScreen();
            float vw = TrenchGUI.VW, vh = TrenchGUI.VH, pw = 900f;
            // ---------------- Reglas ----------------
            Flat.Fill(new Rect(0f, 0f, pw, vh), Flat.Cream);
            float x = 56f, w = pw - 112f, y = 34f;
            Flat.Txt(new Rect(x, y, w - 150f, 96f), "¿A qué jugamos?", Flat.Heavy, 76, Flat.Ink, TextAnchor.MiddleLeft);
            bool back = Flat.Button(new Rect(x + w - 130f, y + 14f, 130f, 68f), "Volver", false, 32, "jug_volver", Flat.Tone.Ink);
            Flat.Txt(new Rect(x, 128f, w, 36f), "Partida local: todos en este PC, os pasáis el teclado o el mando", Flat.Body, 28, Flat.Soft, TextAnchor.MiddleLeft);
            y = 182f;
            // 0.31: de 2 a 10 equipos (◀ ▶; nueve botones no cabían en una fila).
            {
                int teams = MatchRules.LocalTeams;
                int step = TrenchGUI.Stepper(new Rect(x, y, w, 48f), "Equipos", teams.ToString());
                if (step != 0) MatchRules.LocalTeams = 2 + ((teams - 2 + step + (MatchRules.MaxTeams - 1)) % (MatchRules.MaxTeams - 1));
            }
            y += 60f;
            RulesEditor.Draw(new Rect(x, y, w, 0f), 48f, 56f);

            // ---------------- La feria, tus ratas y los botones ----------------
            float rw = vw - pw, m = Mathf.Min(56f, rw * 0.07f), bw = Mathf.Min(620f, rw - m * 2f), bx = pw + (rw - bw) * 0.5f;
            Flat.Cover(new Rect(pw, 0f, rw, vh), Flat.Back("jugar_feria"), 0.5f);
            var card = new Rect(bx, 48f, bw, 190f);
            TrenchGUI.Panel(card);
            Flat.Txt(new Rect(card.x + 28f, card.y + 14f, bw - 56f, 50f), "Práctica", Flat.Heavy, 42, Flat.Ink, TextAnchor.MiddleLeft);
            Flat.Txt(new Rect(card.x + 28f, card.y + 62f, bw - 56f, 36f), "Tú solo contra ratas diana, sin prisas", Flat.Body, 28, Flat.Soft, TextAnchor.MiddleLeft);
            if (Flat.Button(new Rect(card.x + 28f, card.y + 108f, bw - 56f, 62f), "Practicar", false, 32, "jug_practica", Flat.Tone.Ink)) OnPractice?.Invoke();
            int n = MatchRules.Game == GameMode.Duelo ? 1 : MatchRules.RatsPerTeam;
            float cw = Mathf.Min(220f, bw / n), feet = vh - 296f;
            for (int i = 0; i < n; i++)
                Flat.Rat(vw - rw * 0.5f + (i - (n - 1) * 0.5f) * cw, feet, Mathf.Min(10f, cw / 20f), TeamEditor.ShownLook(i), TeamProfile.Style(i), 0, i * 0.8f);
            if (Flat.Button(new Rect(bx, vh - 256f, bw * 0.62f - 8f, 72f), "Mi equipo", false, 34, "jug_equipo")) OnTeam?.Invoke();
            if (Flat.Button(new Rect(bx + bw * 0.62f + 8f, vh - 256f, bw * 0.38f - 8f, 72f), "Logros", false, 34, "jug_logros")) CareerOverlay.Open();   // 0.35
            if (Flat.Button(new Rect(bx, vh - 166f, bw, 118f), "¡A la trinchera!", false, 56, "jug_local", Flat.Tone.Red)) { PlayerPrefs.Save(); OnLocal?.Invoke(); }

            if (back || (!CareerOverlay.IsOpen && !ChaosPicker.IsOpen && !MapStudio.IsOpen && (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape || TrenchGUI.PadBack()))) { PlayerPrefs.Save(); OnBack?.Invoke(); }
            TrenchGUI.End();
        }
    }

    /// <summary>
    ///  Editor de REGLAS de partida (ratas, vida, turno, muerte súbita,
    ///  barriles, cajas). Lo usan la partida local y el lobby online (host).
    /// </summary>
    public static class RulesEditor
    {
        private static readonly int[] Hp = { 50, 100, 150, 200 };
        private static readonly int[] Turn = { 20, 30, 45, 60 };
        private static readonly float[] Sd = { 5f, 10f, 15f, 0f };
        private static readonly int[] Barrels = { 0, 3, 5, 8 };
        private static readonly float[] Crates = { 0f, 0.2f, 0.4f, 0.7f };

        /// <summary>Dibuja las reglas en filas; devuelve la altura usada. Sin <paramref name="ambience"/>, el ambiente se elige en otro sitio (la sala).</summary>
        public static float Draw(Rect r, float rowH = 44f, float gap = 54f, bool ambience = true)
        {
            float y = r.y;
            // 0.25: modo de juego
            {
                int step = TrenchGUI.Stepper(new Rect(r.x, y, r.width, rowH), "Modo", Loc.T(MatchRules.GameName(MatchRules.Game)));
                if (step != 0)
                    MatchRules.SaveGame((GameMode)(((int)MatchRules.Game + step + MatchRules.GameModeCount) % MatchRules.GameModeCount));
                y += rowH + 2f;
                Flat.Txt(new Rect(r.x + 230f, y, r.width - 230f, 28f), MatchRules.GameDescription(MatchRules.Game), Flat.Body, 22, Flat.Red, TextAnchor.MiddleLeft);
                // 0.84: qué puede salir en el Caos (en el hueco de la izquierda, bajo "Modo")
                if (MatchRules.Game == GameMode.Caos && TrenchGUI.Button(new Rect(r.x, y - 2f, 222f, 30f), Loc.F("Modificadores: {0}", Chaos.EnabledCount)))
                    ChaosPicker.Open();
                y += gap - rowH + 26f;
            }
            // 0.32: forma del mapa
            {
                int sh = MatchRules.MapShapeSetting;
                int step = TrenchGUI.Stepper(new Rect(r.x, y, r.width, rowH), "Mapa", Loc.T(MatchRules.MapShapeName(sh)));
                if (step != 0) MatchRules.MapShapeSetting = (sh + step + MatchRules.MapShapeChoices) % MatchRules.MapShapeChoices;
                y += rowH + 2f;
                Flat.Txt(new Rect(r.x + 230f, y, r.width - 230f, 28f), MatchRules.MapShapeDescription(MatchRules.MapShapeSetting), Flat.Body, 22, Flat.Red, TextAnchor.MiddleLeft);
                if (TrenchGUI.Button(new Rect(r.x, y - 2f, 222f, 30f), "Dibuja el tuyo")) MapStudio.Open();   // 1.0
                y += gap - rowH + 26f;
            }
            if (ambience)
            {
                // 0.50: ambiente (pradera, alcantarilla, cocina, vertedero, ártico, desierto, cementerio, fábrica, hemiciclo o al azar)
                int bs = MatchRules.BiomeSetting;
                int st = TrenchGUI.Stepper(new Rect(r.x, y, r.width, rowH), "Ambiente", Loc.T(MatchRules.BiomeName(bs)));
                if (st != 0) MatchRules.BiomeSetting = (bs + st + MatchRules.BiomeChoices) % MatchRules.BiomeChoices;
                y += gap;
            }
            MatchRules.RatsPerTeam = TrenchGUI.Choice(new Rect(r.x, y, r.width, rowH), "Ratas por equipo", new[] { "1", "2", "3", "4" }, MatchRules.RatsPerTeam - 1) + 1; y += gap;
            MatchRules.StartHealth = Hp[TrenchGUI.Choice(new Rect(r.x, y, r.width, rowH), "Vida inicial", new[] { "50", "100", "150", "200" }, Idx(Hp, MatchRules.StartHealth, 1))]; y += gap;
            MatchRules.TurnSeconds = Turn[TrenchGUI.Choice(new Rect(r.x, y, r.width, rowH), "Tiempo de turno", new[] { "20 s", "30 s", "45 s", "60 s" }, Idx(Turn, MatchRules.TurnSeconds, 1))]; y += gap;
            MatchRules.SuddenDeathMinutes = Sd[TrenchGUI.Choice(new Rect(r.x, y, r.width, rowH), "Muerte súbita", new[] { "5 min", "10 min", "15 min", "Nunca" }, Idx(Sd, MatchRules.SuddenDeathMinutes, 1))]; y += gap;
            MatchRules.Barrels = Barrels[TrenchGUI.Choice(new Rect(r.x, y, r.width, rowH), "Barriles", new[] { "Ninguno", "Pocos", "Normal", "Muchos" }, Idx(Barrels, MatchRules.Barrels, 2))]; y += gap;
            MatchRules.CrateChance = Crates[TrenchGUI.Choice(new Rect(r.x, y, r.width, rowH), "Cajas", new[] { "Nunca", "Pocas", "Normal", "Muchas" }, Idx(Crates, MatchRules.CrateChance, 2))]; y += gap;
            {
                // 0.41: "TNT al morir" en la misma fila que las mutilaciones (no cabe otra fila)
                // 0.50: y "Derrumbes" (lo que queda colgando se cae), en tercios
                // 0.97: y "Castigos", en cuartos
                float third = (r.width - 30f) / 4f;
                // 0.84: casillas (tablón dorado y marcado = activado); los "Sí/No" no cabían y se veían como palitos
                MatchRules.Mutilations = TrenchGUI.Check(new Rect(r.x, y, third, rowH), "Mutilaciones", MatchRules.Mutilations);
                MatchRules.DeathBlast = TrenchGUI.Check(new Rect(r.x + third + 10f, y, third, rowH), "TNT al morir", MatchRules.DeathBlast);
                MatchRules.CollapseSetting = TrenchGUI.Check(new Rect(r.x + (third + 10f) * 2f, y, third, rowH), "Derrumbes", MatchRules.CollapseSetting);
                MatchRules.Punish = TrenchGUI.Check(new Rect(r.x + (third + 10f) * 3f, y, third, rowH), "Castigos", MatchRules.Punish);
                y += gap;
                // 0.98: eventos de cada mapa y cajas legendarias
                float half = (r.width - 30f) / 4f;
                MatchRules.MapEvents = TrenchGUI.Check(new Rect(r.x, y, half, rowH), "Eventos del mapa", MatchRules.MapEvents);
                MatchRules.LegendaryCrates = TrenchGUI.Check(new Rect(r.x + half + 10f, y, half, rowH), "Cajas legendarias", MatchRules.LegendaryCrates);
                // 0.99.13: en los modos que reparten las armas a su manera sale sin marcar
                bool fits = MatchRules.GradualFits(MatchRules.Game), was = fits && MatchRules.Gradual;
                bool now = TrenchGUI.Check(new Rect(r.x + (half + 10f) * 2f, y, half, rowH), "Armas poco a poco", was);
                if (fits && now != was) MatchRules.Gradual = now;
                MatchRules.Ghosts = TrenchGUI.Check(new Rect(r.x + (half + 10f) * 3f, y, half, rowH), "Fantasmas", MatchRules.Ghosts);   // 1.0
                y += gap;
            }
            {
                // 0.30.2: la niebla, debajo (apagada por defecto) · 1.0: y a su lado, el paracaídas
                float fw = (r.width - 10f) * 0.5f;
                int ws = TrenchGUI.Stepper(new Rect(r.x, y, r.width, rowH), "Clima", Loc.T(MatchRules.WeatherName(MatchRules.EffectiveWeatherSetting)));
                if (ws != 0) MatchRules.WeatherSetting = MatchRules.NextWeatherSetting(ws);
                y += gap;
                MatchRules.Parachute = TrenchGUI.Check(new Rect(r.x, y, fw, rowH), "Entrada en paracaídas", MatchRules.Parachute);
                bool fog = MatchRules.FogAllowed;
                if (TrenchGUI.Check(new Rect(r.xMax - fw, y, fw, rowH), "Niebla", fog) != fog)
                {
                    MatchRules.FogAllowed = !fog;
                    if (fog && MatchRules.WeatherSetting == 2) MatchRules.WeatherSetting = 0;
                }
                y += gap;
            }
            return y - r.y;
        }

        /// <summary>Resumen de una línea (lo ven los clientes en el lobby).</summary>
        /// <remarks>Viaja por red EMPAQUETADO (<see cref="Loc.Pack"/>): cada cliente
        /// lo lee en su idioma con <see cref="Loc.Show"/>.</remarks>
        public static string Summary() => Loc.Pack(
            "Modo {7} · mapa {9} · clima {8} · {0} ratas · {1} vida · turnos de {2} s · muerte súbita {3} · {4} barriles · cajas {5} · mutilaciones {6}",
            MatchRules.Game == GameMode.Duelo ? 1 : MatchRules.RatsPerTeam, MatchRules.StartHealth, MatchRules.TurnSeconds,
            MatchRules.SuddenDeathMinutes > 0 ? MatchRules.SuddenDeathMinutes + " min" : "nunca",
            MatchRules.Barrels,
            MatchRules.CrateChance <= 0f ? "nunca" : MatchRules.CrateChance < 0.3f ? "pocas" : MatchRules.CrateChance < 0.5f ? "normal" : "muchas",
            MatchRules.Mutilations ? "sí" : "no",
            MatchRules.GameName(MatchRules.Game),
            MatchRules.WeatherName(MatchRules.EffectiveWeatherSetting).ToLower(),
            MatchRules.MapShapeName(MatchRules.MapShapeSetting).ToLower());

        private static int Idx(int[] arr, int v, int def) { int i = Array.IndexOf(arr, v); return i < 0 ? def : i; }
        private static int Idx(float[] arr, float v, int def)
        {
            for (int i = 0; i < arr.Length; i++) if (Mathf.Abs(arr[i] - v) < 0.01f) return i;
            return def;
        }
    }
}
