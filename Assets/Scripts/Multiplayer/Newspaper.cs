using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Ratms.UI;
using UnityEngine;
using static Ratms.UI.Flat;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — EL QUESO DIARIO y LA POSTAL. Cada PC apunta las muertes de la partida, puntúa lo tontas que
    ///  han sido y guarda una foto de la mejor (solo una a la vez). Al acabar, desde el cartel de victoria:
    ///  la portada con esa muerte, o la postal del equipo que ha ganado con el mapa detrás. Se guardan en
    ///  Documentos\Ratms\Recuerdos.
    /// </summary>
    public class Newspaper : MonoBehaviour
    {
        private const int PhotoW = 640, PhotoH = 480, ViewW = 1280, ViewH = 720;
        private struct Story { public string head, sub; public float score; public string who; }

        private static Newspaper instance;
        private Story best; private bool any; private int deaths; private RenderTexture photo, view; private Texture2D grey;
        private int page; private float openedAt, savedAt = -99f; private string saved; private bool shooting; private int adSeed;
        private int winner = -1; private ulong matchId;

        /// <summary>¿Está abierta la portada o la postal?</summary>
        public static bool IsOpen => instance != null && instance.page != 0;
        /// <summary>SOLO PRUEBAS.</summary>
        public static (int deaths, string head, bool photo) TestState => instance == null ? default : (instance.deaths, instance.any ? instance.best.head : "", instance.photo != null);
        public static string TestSaved => instance != null ? instance.saved : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("[Queso Diario]"); DontDestroyOnLoad(go); instance = go.AddComponent<Newspaper>();
        }
        private void OnEnable() => NetworkHealth.OnDiedClient += OnDied;
        private void OnDisable() => NetworkHealth.OnDiedClient -= OnDied;

        /// <summary>Empieza otra partida: periódico en blanco.</summary>
        public static void NewMatch()
        {
            if (instance == null) return;
            var n = instance; n.any = false; n.deaths = 0; n.best = default; n.page = 0; n.saved = null; n.winner = -1; n.adSeed = UnityEngine.Random.Range(0, 9999);
            Free(ref n.photo); Free(ref n.view); if (n.grey != null) Destroy(n.grey); n.grey = null;
        }
        private static void Free(ref RenderTexture t) { if (t != null) { t.Release(); Destroy(t); t = null; } }

        // ============================================================== la noticia
        private void OnDied(NetworkHealth h, NetworkPlayerMovement by, DamageType type)
        {
            var m = h != null ? h.GetComponent<NetworkPlayerMovement>() : null;
            if (m == null || m.IsTestDummy) return;
            deaths++;
            var s = Write(m, by, type);
            if (any && s.score <= best.score) return;
            best = s; any = true;
            // La foto: de cerca, con la rata aún de cuerpo presente
            var cam = Camera.main; if (cam == null) return;
            if (photo == null) photo = new RenderTexture(PhotoW, PhotoH, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear };
            Snap(cam, h.BodyCenter + Vector2.up * 0.4f, 3.4f, photo);
            if (grey != null) Destroy(grey); grey = null;
        }

        private static void Snap(Camera cam, Vector2 at, float size, RenderTexture to)
        {
            var tr = cam.transform; Vector3 was = tr.position; float zoom = cam.orthographicSize, asp = cam.aspect; int mask = cam.cullingMask;
            tr.position = new Vector3(at.x, at.y, was.z); cam.orthographicSize = size; cam.aspect = to.width / (float)to.height; cam.cullingMask = mask & ~(1 << DeathReplay.LabelLayer);
            // El fondo se ajusta a la cámara una vez por fotograma: si no se le avisa, en la foto sale un recuadro de cielo
            var sky = UnityEngine.Object.FindFirstObjectByType<Ratms.World.Scenery.SceneryBackdrop>(); var plain = UnityEngine.Object.FindFirstObjectByType<Ratms.World.BackgroundManager>();
            void Fit() { if (sky != null) sky.FitNow(); if (plain != null) plain.FitNow(); }
            try { Fit(); DeathReplay.PhotoOf(cam, to); }
            catch (Exception e) { Debug.LogWarning("[Queso Diario] Sin foto: " + e.Message); }
            finally { tr.position = was; cam.orthographicSize = zoom; cam.ResetAspect(); if (!Mathf.Approximately(cam.aspect, asp)) cam.aspect = asp; cam.cullingMask = mask; Fit(); }
        }

        private static Story Write(NetworkPlayerMovement m, NetworkPlayerMovement by, DamageType type)
        {
            string a = m.FullName, b = by != null ? by.FullName : "?"; int seed = (int)(m.NetworkObjectId % 97);
            string P(params string[] l) => l[seed % l.Length];
            Story S(float score, string head, string sub) => new() { score = score + seed * 0.001f, head = Loc.F(head, a, b), sub = Loc.F(sub, a, b), who = a };
            bool self = by == m, mate = by != null && !self && by.TeamIndex.Value == m.TeamIndex.Value;
            if (type is DamageType.Water or DamageType.Drown)
                return self ? S(8, P("{0} recuerda tarde que no sabe nadar", "{0} se va a por tabaco y se cae al mar"), P("El mar no ha querido hacer declaraciones.", "Deja los calcetines secos."))
                     : mate ? S(8.5f, P("{1} invita a {0} a la playa", "{1} tira a {0} al agua «para que espabile»"), "Eran del mismo equipo. Eran.")
                     : S(5, P("{0} se da un baño del que no vuelve", "{0} aprende a nadar: suspende"), P("El agua está bien.", "Los peces, encantados."));
            if (self)
                return type == DamageType.Fall ? S(9.5f, "{0} pierde un duelo contra el suelo", "El suelo está bien.")
                     : type == DamageType.Fire ? S(9, "{0} se enciende sola y pide un aplauso", "Lo tuvo. Fue corto.")
                     : S(9.8f, P("{0} elimina a su peor enemiga: {0}", "{0} se gana a sí misma por goleada"), P("La culpa, dicen, es del viento.", "«Apuntaba a otra cosa», asegura un trozo."));
            if (mate) return S(9.2f, P("{1} confunde a {0} con el enemigo", "{1} hace limpieza en su propio equipo"), P("«De espaldas son iguales», declara.", "La cena de equipo se cancela."));
            return type switch
            {
                DamageType.Fall => S(6.5f, "{0} comprueba la gravedad: funciona", "La ciencia le da las gracias."),
                DamageType.Fire => S(5.5f, P("{0}, al punto", "{0} entra en calor para siempre"), "Se ruega no traer pan."),
                DamageType.Poison => S(6, "{0} no se encontraba bien y ya no se encuentra", "El médico llegó, miró y se fue."),
                DamageType.Melee => S(6.2f, P("{0} recibe un golpe de atención", "{1} le quita a {0} las tonterías. Y lo demás"), "El golpe se oyó en el pueblo de al lado."),
                DamageType.Bullet => S(4.6f, P("{0} se queda con el plomo", "{0}, más ventilada que nunca"), "Ahora silba cuando sopla el viento."),
                DamageType.Electric => S(7.5f, "{0} atrae todas las miradas y un rayo", "Sigue dando la luz de la escalera."),
                DamageType.Acid => S(7, "Se busca a {0}. Traer cubo", "Es más bien un charco."),
                DamageType.Explosion => S(4, P("{0} está en todas partes", "{0} deja huella en todo el vecindario"), P("Hay trozos para todos.", "Se recoge por turnos.")),
                _ => S(6.8f, P("{0} sale perdiendo y además sale volando", "A {0} se le acaba el día antes de tiempo"), "Nadie vio nada. Todos se rieron."),
            };
        }

        private static readonly string[] Ads =
        {
            "SE VENDE pata trasera. Poco uso.", "PERDIDO ojo izquierdo. Si te mira, es ese.", "SE ALQUILA cráter con vistas.", "CLASES de natación. Plazas libres, siempre.",
            "COMPRO dientes. No pregunto.", "SE REGALA cuñado. Entero, de momento.", "SEGUROS DE VIDA. Cerrado por defunción.", "CAMBIO medalla por queso.",
        };

        // ============================================================== abrir y cerrar
        public static void Open(int which, int winnerTeam)
        {
            if (instance == null) return;
            var n = instance; n.page = which; n.openedAt = Time.unscaledTime; n.winner = winnerTeam; n.saved = null;
            Sfx.Play(Sfx.Id.Whoosh, 0.6f);
            if (which == 2 && n.view == null && Camera.main != null)
            {
                n.view = new RenderTexture(ViewW, ViewH, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear };
                var land = Ratms.World.DestructibleTerrain.First; Vector2 at = Camera.main.transform.position; float size = 9f;
                if (land != null) { size = Mathf.Clamp(land.WorldSize.x * 0.2f, 7f, 14f); at = new Vector2(land.transform.position.x + land.WorldSize.x * 0.5f, Weather050.GroundBelow(land.transform.position.x + land.WorldSize.x * 0.5f, land) + size * 0.35f); }
                Snap(Camera.main, at, size, n.view);
            }
        }
        public static void Close() { if (instance != null) instance.page = 0; }
        public static void Save() { if (instance != null && !instance.shooting && instance.page != 0) instance.StartCoroutine(instance.Shoot()); }

        private Rect sheet;
        private IEnumerator Shoot()
        {
            shooting = true; yield return null;   // un dibujo sin botones encima
            yield return new WaitForEndOfFrame();
            string path = null;
            try
            {
                var r = sheet; int x = Mathf.Clamp(Mathf.RoundToInt(r.x), 0, Screen.width - 2), w = Mathf.Min(Mathf.RoundToInt(r.width), Screen.width - x), h = Mathf.Min(Mathf.RoundToInt(r.height), Screen.height), y = Mathf.Clamp(Screen.height - Mathf.RoundToInt(r.yMax), 0, Screen.height - h);
                var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(x, y, w, h), 0, 0); t.Apply(false);
                string dir = Career.TestMode ? Path.Combine(Application.temporaryCachePath, "Recuerdos") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Ratms", "Recuerdos");
                Directory.CreateDirectory(dir);
                path = Path.Combine(dir, (page == 1 ? "Queso_Diario_" : "Postal_") + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".png");
                File.WriteAllBytes(path, t.EncodeToPNG()); Destroy(t);
            }
            catch (Exception e) { path = null; Debug.LogWarning("[Queso Diario] No se ha podido guardar: " + e.Message); }
            saved = path ?? ""; savedAt = Time.unscaledTime; shooting = false;
            Sfx.Play(Sfx.Id.Click, 0.8f);
        }

        // ============================================================== dibujo
        private void OnGUI()
        {
            if (page == 0) return;
            GUI.depth = -40;
            TrenchGUI.Begin(1440f, 1000f);
            float vw = TrenchGUI.VW, vh = TrenchGUI.VH, age = Time.unscaledTime - openedAt, k = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / 0.55f), 3f);
            Fill(new Rect(0f, 0f, vw, vh), new Color(0.2f, 0.12f, 0.09f, 0.94f * k));
            for (int i = 0; i < 12; i++) if (i % 2 == 0) Fill(new Rect(0f, vh / 12f * i, vw, vh / 12f), new Color(0.27f, 0.17f, 0.12f, 0.7f * k));
            var r = page == 1 ? new Rect((vw - 1240f) * 0.5f, 34f, 1240f, 820f) : new Rect((vw - 1240f) * 0.5f, 54f, 1240f, 770f);
            sheet = new Rect(r.x * TrenchGUI.Scale, r.y * TrenchGUI.Scale, r.width * TrenchGUI.Scale, r.height * TrenchGUI.Scale);
            var m = GUI.matrix;
            if (k < 1f)
            {
                var c = r.center * TrenchGUI.Scale; float s = page == 1 ? 0.15f + 0.85f * k : 1f;
                GUIUtility.ScaleAroundPivot(new Vector2(s, s), c); GUIUtility.RotateAroundPivot((1f - k) * (page == 1 ? -400f : 24f), c);
                if (page == 2) GUI.matrix = GUI.matrix * Matrix4x4.Translate(new Vector3(0f, (1f - k) * 900f * TrenchGUI.Scale, 0f));
            }
            if (page == 1) DrawPaper(r); else DrawCard(r, age);
            GUI.matrix = m;
            if (!shooting && k >= 1f)
            {
                float y = vh - 92f;
                if (Button(new Rect(vw * 0.5f - 420f, y, 400f, 66f), Time.unscaledTime - savedAt < 4f && saved != null ? saved.Length > 0 ? "¡Guardada!" : "No se ha podido" : "Guardar la foto", true, 32, "recuerdo_si")) Save();
                if (Button(new Rect(vw * 0.5f + 20f, y, 400f, 66f), "Volver", false, 32, "recuerdo_no", Tone.Ink)) page = 0;
                if (!string.IsNullOrEmpty(saved)) Txt(new Rect(0f, vh - 26f, vw, 24f), Career.TestMode ? "" : "Documentos › Ratms › Recuerdos", Body, 20, Cream, TextAnchor.MiddleCenter);
                var e = Event.current; if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape || TrenchGUI.PadBack()) { if (e.type == EventType.KeyDown) e.Use(); page = 0; }
            }
            TrenchGUI.End();
        }

        private void DrawPaper(Rect r)
        {
            var paper = new Color(0.925f, 0.895f, 0.82f); Color ink = Ink;
            Fill(new Rect(r.x + 10f, r.y + 12f, r.width, r.height), new Color(0f, 0f, 0f, 0.4f)); Fill(r, paper);
            float x = r.x + 36f, w = r.width - 72f;
            Txt(new Rect(x, r.y + 10f, w, 116f), "EL QUESO DIARIO", Heavy, 112, ink, TextAnchor.MiddleCenter);
            Fill(new Rect(x, r.y + 132f, w, 4f), ink);
            Txt(new Rect(x, r.y + 138f, w, 38f), "Edición de trinchera", Body, 27, ink, TextAnchor.MiddleLeft);
            Txt(new Rect(x, r.y + 138f, w, 38f), Loc.F(deaths == 1 ? "Hoy, 1 muerta" : "Hoy, {0} muertas", deaths), Body, 27, ink, TextAnchor.MiddleCenter);
            Txt(new Rect(x, r.y + 138f, w, 38f), DateTime.Now.ToString("dd/MM/yyyy") + "  ·  " + Loc.T("Gratis y ni por esas"), Body, 27, ink, TextAnchor.MiddleRight);
            Fill(new Rect(x, r.y + 178f, w, 4f), ink);

            string head = any ? best.head : Loc.T("Hoy no se ha muerto nadie"), sub = any ? best.sub : Loc.T("La redacción, muy decepcionada.");
            float lw = 500f, y = r.y + 196f;
            int size = 76; float hh; while ((hh = Tall(head, Heavy, size, lw)) > 400f && size > 34) size -= 4;
            Para(new Rect(x, y, lw, hh + 10f), head, size, ink, TextAnchor.UpperLeft, Heavy); y += hh + 16f;
            Fill(new Rect(x, y, 90f, 7f), Red); y += 20f;
            Para(new Rect(x, y, lw, 90f), sub, 34, ink);

            // La foto, en blanco y negro
            var ph = new Rect(x + lw + 30f, r.y + 200f, w - lw - 30f, (w - lw - 30f) * 0.72f);
            Fill(new Rect(ph.x - 4f, ph.y - 4f, ph.width + 8f, ph.height + 8f), ink);
            var g = Grey(); if (g != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(ph, g, ScaleMode.ScaleAndCrop);
            if (g == null) Txt(ph, "(el fotógrafo ha salido corriendo)", Body, 28, Cream, TextAnchor.MiddleCenter);
            Txt(new Rect(ph.x, ph.yMax + 6f, ph.width, 32f), any ? Loc.F("{0}, momentos antes de dejar de estarlo.", best.who) : "", Body, 25, Soft, TextAnchor.MiddleLeft);

            // Anuncios por palabras
            float ay = r.yMax - 84f; Fill(new Rect(x, ay, w, 3f), ink);
            for (int i = 0; i < 3; i++)
            {
                var ar = new Rect(x + i * (w / 3f) + (i > 0 ? 16f : 0f), ay + 10f, w / 3f - 26f, 62f);
                if (i > 0) Fill(new Rect(ar.x - 14f, ay + 10f, 2f, 60f), ink);
                Para(ar, Loc.T(Ads[(adSeed + i * 3) % Ads.Length]), 25, ink);
            }
        }

        private static readonly GUIContent content = new();
        private static float Tall(string s, GUIStyle look, int size, float w)
        {
            // Cuenta de renglones por palabras: no depende de cómo recorte la letra cada escala
            float line = 0f; int rows = 1; foreach (var word in s.Split(' ')) { float ww = Wide(word + " ", look, size); if (line > 0f && line + ww > w) { rows++; line = 0f; } line += ww; }
            return rows * size * 1.32f;
        }

        private Texture2D Grey()
        {
            if (grey != null || photo == null) return grey;
            var act = RenderTexture.active; RenderTexture.active = photo;
            grey = new Texture2D(photo.width, photo.height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave }; grey.ReadPixels(new Rect(0, 0, photo.width, photo.height), 0, 0); RenderTexture.active = act;
            var px = grey.GetPixels32(); int w = photo.width;
            for (int i = 0; i < px.Length; i++)
            {
                float v = (px[i].r * 0.35f + px[i].g * 0.5f + px[i].b * 0.15f) / 255f; bool blood = px[i].r > 95 && px[i].g < 60 && px[i].b < 60;
                v = Mathf.Clamp01((v - 0.5f) * 1.25f + 0.55f); if (((i % w) / 2 + i / w / 2) % 2 == 0) v *= 0.9f;   // trama de imprenta
                px[i] = blood ? new Color32((byte)(150 + v * 60f), 28, 26, 255) : new Color32((byte)(v * 236f), (byte)(v * 228f), (byte)(v * 208f), 255);
            }
            grey.SetPixels32(px); grey.Apply(false); return grey;
        }

        private void DrawCard(Rect r, float age)
        {
            var tm = NetworkTurnManager.Instance;
            Fill(new Rect(r.x + 10f, r.y + 14f, r.width, r.height), new Color(0f, 0f, 0f, 0.4f)); Fill(r, Cream);
            var ph = new Rect(r.x + 28f, r.y + 28f, r.width - 56f, r.height - 150f);
            Fill(ph, Ink); if (view != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(ph, view, ScaleMode.ScaleAndCrop);
            // Las que han ganado, en primer plano (las caídas, medio transparentes: también salen)
            var team = new List<NetworkPlayerMovement>();
            foreach (var m in NetworkPlayerMovement.All) if (m != null && m.IsSpawned && !m.IsTestDummy && m.TeamIndex.Value == winner) team.Add(m);
            team.Sort((a, b) => a.NetworkObjectId.CompareTo(b.NetworkObjectId)); int n = Mathf.Min(team.Count, 6);
            Fill(new Rect(ph.x, ph.yMax - 70f, ph.width, 70f), new Color(0.2f, 0.14f, 0.09f)); Fill(new Rect(ph.x, ph.yMax - 74f, ph.width, 12f), new Color(0.36f, 0.5f, 0.22f));
            float slot = Mathf.Min(260f, (ph.width - 80f) / Mathf.Max(1, n));
            for (int i = 0; i < n; i++)
            {
                var m = team[i]; bool dead = m.Health == null || m.Health.IsDead.Value; var col = RatAppearance.ColorForTeam(winner);
                var spr = dead ? RatAppearance.Preview(m.LookCode.Value, col, m.Style) : RatAppearance.FaceSprite(m.LookCode.Value, col, m.Style, RatAppearance.Face.Grin);
                float px = Mathf.Min(7f, slot * 0.95f / spr.rect.width * 1.25f, (ph.height - 90f) / spr.rect.height), cx = ph.center.x + (i - (n - 1) * 0.5f) * slot, feet = ph.yMax - 40f - (dead ? 26f : Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f + i)) * 14f);
                bool flip = i > (n - 1) * 0.5f; var c = GUI.color; if (dead) GUI.color = new Color(0.8f, 0.9f, 1f, 0.45f);
                float back = flip ? spr.rect.width - spr.pivot.x : spr.pivot.x;
                Pic(new Rect(cx - back * px, feet - (spr.rect.height - spr.pivot.y) * px, spr.rect.width * px, spr.rect.height * px), spr, flip ? new Rect(spr.rect.width, 0, -spr.rect.width, spr.rect.height) : new Rect(0, 0, spr.rect.width, spr.rect.height));
                GUI.color = c; TxtOver(new Rect(cx - slot * 0.5f, ph.yMax - 36f, slot, 32f), dead ? "† " + m.FullName : m.FullName, Body, 25, Cream, TextAnchor.MiddleCenter);
            }
            string win = TeamFlag.Line(winner, TeamFlag.Win); if (win.Length == 0) win = Loc.T("¡Ni un queso atrás!");
            int hs = 58; while (hs > 28 && Wide(win, Heavy, hs) > 760f) hs -= 3;
            Txt(new Rect(r.x + 32f, r.yMax - 114f, 780f, 74f), win, Heavy, hs, Ink, TextAnchor.MiddleLeft);
            var bm = Ratms.World.BiomeManager.Instance; string where = bm != null && bm.Current != null ? Loc.T(bm.Current.biomeName) : "";
            Txt(new Rect(r.x + 34f, r.yMax - 44f, 780f, 34f), tm != null && winner >= 0 ? tm.TeamDisplayName(winner) : "", Body, 28, Soft, TextAnchor.MiddleLeft);
            Txt(new Rect(r.xMax - 432f, r.yMax - 104f, 400f, 40f), where, Body, 32, Ink, TextAnchor.MiddleRight);
            Txt(new Rect(r.xMax - 432f, r.yMax - 66f, 400f, 36f), DateTime.Now.ToString("dd/MM/yyyy") + (tm != null ? "  ·  " + Loc.F("{0} rondas", Mathf.Max(1, tm.RoundNet.Value)) : ""), Body, 28, Soft, TextAnchor.MiddleRight);
            // El sello: su bandera, y encima el matasellos
            var st = new Rect(ph.xMax - 236f, ph.y + 22f, 210f, 150f); Fill(st, Cream); for (int i = 0; i < 12; i++) { Fill(new Rect(st.x + i * 18f + 4f, st.y - 4f, 9f, 6f), Cream); Fill(new Rect(st.x + i * 18f + 4f, st.yMax - 2f, 9f, 6f), Cream); }
            if (winner >= 0 && Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(st.x + 14f, st.y + 14f, 182f, 121f), TeamFlag.Tex(winner));
            float q = shooting ? 1f : Mathf.Clamp01((age - 0.9f) / 0.18f);
            if (q > 0f)
            {
                var mm = GUI.matrix; var c = new Vector2(st.x + 20f, st.yMax + 4f); GUIUtility.ScaleAroundPivot(Vector2.one * (1f + 2f * (1f - q)), c * TrenchGUI.Scale); GUIUtility.RotateAroundPivot(-13f, c * TrenchGUI.Scale);
                var b = new Rect(c.x - 125f, c.y - 36f, 250f, 72f); Fill(b, new Color(1f, 0.98f, 0.94f, 0.9f)); Frame(b, Red, 6f); Txt(b, "VICTORIA", Heavy, 52, Red, TextAnchor.MiddleCenter); GUI.matrix = mm;
            }
            if (!shooting && age > 0.55f && age < 0.75f) Fill(new Rect(0f, 0f, TrenchGUI.VW, TrenchGUI.VH), new Color(1f, 1f, 1f, 1f - (age - 0.55f) / 0.2f));
        }
    }
}
