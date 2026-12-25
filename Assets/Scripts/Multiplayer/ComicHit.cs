using System.Collections.Generic;
using Ratms.UI;
using UnityEngine;
using static Ratms.UI.ComicPen;

namespace Ratms.Networking
{
    /// <summary>
    ///  1.0 — GOLPE DE CÓMIC: las once formas de enseñar el golpe que mata. Las eligió Lucy
    ///  («podemos añadir todas y que sean aleatorias») sobre maquetas animadas.
    ///
    ///  Solo dibuja: el tiempo, la película de fondo y los sonidos los lleva <see cref="DeathReplay"/>.
    ///  En <see cref="Draw"/>, t = segundos desde el golpe (negativo: la cámara lenta de antes).
    ///  Medidas: 180 de alto y el centro en x = 160 (ver <see cref="ComicPen"/>).
    /// </summary>
    public class ComicHit
    {
        public const byte Inks = 0, Page = 1, Bones = 2, Glass = 3, Thought = 4, BloodWord = 5, Obituary = 6, Butcher = 7, Soul = 8, Shadows = 9, Jury = 10, Count = 11;
        public const byte None = 255;
        /// <summary>0.99.20: marca de «este ya lo has visto»: va casi el doble de rápido.</summary>
        public const byte Again = 64; public const float AgainSpeed = 1.75f;
        public static bool IsAgain(byte kind) => kind >= Again && kind < Again + Count;
        /// <summary>0.99.13: la muerte que decide la partida: sin cómic, a cámara lenta (<see cref="FinalCut"/>).</summary>
        public const byte Final = 254;

        /// <summary>Lo que dura cada una y cuánto de «después del golpe» se ve ya de fondo mientras tanto.</summary>
        private static readonly (float len, float used)[] Times =
            { (1.15f, 0f), (1.6f, 0f), (1.6f, 0f), (2.1f, 1f), (1.15f, 1f), (1.9f, 1f), (2.3f, 0.1f), (2.5f, 0f), (3.1f, 0.5f), (2.6f, 0f), (2.8f, 0.6f) };
        public static float Seconds(byte kind) => kind < Count ? Times[kind].len : 0f;
        public static float Used(byte kind) => kind < Count ? Times[kind].used : 0f;

        /// <summary>Para quien ha quitado la sangre (o si se ha ahogado): las que no la necesitan.</summary>
        public static readonly byte[] Bloodless = { Thought, Obituary, Soul, Jury };
        public static byte ForThisPc(byte kind) => kind >= Count || Fx.GoreOn || kind == Inks || kind == Bones || System.Array.IndexOf(Bloodless, kind) >= 0 ? kind : Bloodless[kind % Bloodless.Length];

        /// <summary>Destellos y temblores (Controles y accesibilidad).</summary>
        public static bool Flashes { get => PlayerPrefs.GetInt("opt_flashes", 1) == 1; set => PlayerPrefs.SetInt("opt_flashes", value ? 1 : 0); }

        /// <summary>La película: enseña lo que se grabó y dice dónde ha quedado la víctima.</summary>
        public interface IFilm
        {
            /// <param name="t">Segundos desde el golpe (negativo = antes, ya a cámara lenta).</param>
            void Show(float t, float zoom, int mode = Plain);
            Vector2 Victim { get; }
            /// <summary>Unidades por píxel de rata, tal y como se ve.</summary>
            float Px { get; }
        }

        public byte kind;
        public ComicRat victim, killer;       // killer = null si se ha matado sola
        public ComicRat[] jury;
        public string victimName = "", weaponName;
        /// <summary>1.0: sus últimas palabras (vacío = una de las del juego).</summary>
        public string words;
        public Sprite weapon;
        public bool victimRight = true;
        public DamageType type;
        public int seed;

        private static readonly Color32 Ink = new(26, 24, 35, 255), Cream = new(255, 250, 240, 255), Red = new(216, 52, 43, 255), Black = new(20, 15, 18, 255), Bone = new(246, 236, 214, 255),
                                        Yellow = new(255, 210, 74, 255), Dry = new(138, 14, 21, 255), Wet = new(184, 22, 29, 255), White = new(255, 255, 255, 255);
        private const float S = 150f, AX = 128f, VX = 188f;

        public void Dispose() { victim?.Dispose(); killer?.Dispose(); if (jury != null) foreach (var j in jury) j?.Dispose(); }

        // ---------------- cuentas ----------------
        private static float De(float a, float b, float v) => Mathf.Clamp01((v - a) / (b - a));
        private static float Soft(float k) => k * k * (3f - 2f * k);
        private static float Out(float k) => 1f - (1f - k) * (1f - k) * (1f - k);
        private static float Az(int i, int j = 0) => Mathf.Repeat(Mathf.Sin(i * 127.1f + j * 311.7f + 74.7f) * 43758.547f, 1f);
        private static Color32 C(int r, int g, int b, float a = 1f) => new((byte)r, (byte)g, (byte)b, (byte)(Mathf.Clamp01(a) * 255f));
        private static Vector2 P(float x, float y) => new(x, y);
        private T Pick<T>(T[] list, int salt = 0) => list[(int)((uint)(seed * 31 + salt * 17 + kind) % (uint)list.Length)];
        private static bool Gore => Fx.GoreOn;

        // ---------------- piezas comunes ----------------
        /// <summary>Un cubito de sangre (o de pelusa, sin gore).</summary>
        private static void Cube(float x, float y, float s)
        {
            x = Mathf.Round(x); y = Mathf.Round(y); s = Mathf.Max(1f, Mathf.Round(s));
            Raw(Gore ? C(168, 18, 25) : C(226, 214, 190), x, y, s, s);
            if (s <= 1f) return;
            Raw(Gore ? C(226, 50, 42) : C(250, 244, 228), x, y, s, Mathf.Ceil(s / 3f));
            Raw(Gore ? C(108, 8, 14) : C(176, 160, 134), x + s - 1f, y + 1f, 1f, s - 1f);
        }

        private static void Put(Sprite s, float x, float y, float size, bool flip, int mode = Plain, Color32? tint = null, float turn = 0f)
        {
            if (s == null) return;
            Save(); Move(x, y); if (turn != 0f) Turn(turn); Size(size); Pic(s, 0f, 0f, flip, mode, tint); Restore();
        }

        /// <summary>La cabeza suelta, girando sobre su centro.</summary>
        private void Head(float x, float y, float size, float turn, bool flip, int mode = Plain, Color32? tint = null, float squash = 1f)
        {
            var h = victim.head != null ? victim.head : victim.hurt;
            Save(); Move(x, y); Turn(turn); Size(size * squash, size / squash);
            Pic(h, flip ? victim.headAt.x : -victim.headAt.x, victim.headAt.y, flip, mode, tint);
            Restore();
        }
        private Sprite Rest => victim.rest != null ? victim.rest : victim.calm;
        private float VF => victim.fit;
        private Vector2 VHead => new(VX - victim.headAt.x * VF, S - victim.headAt.y * VF);

        private static void Bands(float t, float slow, float outAt = 0.5f)
        {
            float q = Mathf.Min(Soft(De(-slow, -slow + 0.25f, t)), 1f - Soft(De(outAt, outAt + 0.25f, t))) * 15f;
            if (q <= 0f) return;
            Raw(Ink, L - 5f, 0f, W + 10f, q); Raw(Ink, L - 5f, 180f - q, W + 10f, q + 1f);
        }

        private bool Melee => type == DamageType.Melee;

        /// <summary>El arma en la mano de quien mata. k = 0..1 antes del golpe; h = segundos después.</summary>
        private void Weapon(float x, float y, float size, float k, float h, int mode = Plain, Color32? tint = null)
        {
            if (weapon == null) return;
            var r = weapon.textureRect;
            float z = 34f / Mathf.Max(8f, Mathf.Max(r.width, r.height)) * size;
            float turn = Melee ? (h > 0f ? 0.25f + Out(De(0f, 0.25f, h)) * 0.35f : Mathf.Lerp(-1.9f, 0.15f, k * k)) : h > 0f ? -0.35f * Mathf.Exp(-h * 5f) : 0f;
            Save(); Move(x, y); Turn(turn); Size(z);
            // cogida por el extremo de atrás (cuerpo a cuerpo) o por el centro
            Pic(weapon, (Melee ? 0.1f : -0.2f) * r.width + (weapon.pivot.x - weapon.textureRectOffset.x), weapon.pivot.y - weapon.textureRectOffset.y - r.height * 0.5f, false, mode, tint);
            Restore();
        }

        /// <summary>Quien mata a la izquierda y la víctima a la derecha, en el escenario de las viñetas. h &lt; 0 = todavía entera.</summary>
        private void Stage(float k, float h, float headX, float headY, float headTurn, int mode = Plain, Color32? tint = null)
        {
            if (killer != null)
            {
                Put(killer.calm, AX, S, killer.fit, false, mode, tint);
                Weapon(AX + killer.hand.x * killer.fit, S - killer.hand.y * killer.fit, 1f, k, h, mode, tint);
            }
            if (h < 0f) { Put(victim.hurt, VX, S, VF, true, mode, tint); return; }
            Put(Rest, VX, S, VF, true, mode, tint);
            Head(headX, headY, VF, headTurn, true, mode, tint);
        }

        private static string WordFor(DamageType t) => t switch
        {
            DamageType.Explosion => "¡BUM!", DamageType.Bullet => "¡PUM!", DamageType.Fire => "¡FUS!", DamageType.Electric => "¡ZAS!",
            DamageType.Water or DamageType.Drown => "¡GLUP!", DamageType.Fall => "¡CHOF!", DamageType.Poison or DamageType.Acid => "¡PUAJ!", _ => "¡CRAC!",
        };

        // ==============================================================
        public void Draw(float t, float slow, IFilm film)
        {
            bool shake = Flashes && PlayerPrefs.GetInt("opt_shake", 1) == 1;
            float jolt = shake && t > 0f ? kind switch { Thought => De(0.3f, 0f, t) * 5f, BloodWord => De(0.25f, 0f, t) * 6f, _ => 0f } : 0f;
            Save();
            if (jolt > 0f) Move((Az(Mathf.FloorToInt(t * 30f)) - 0.5f) * jolt, (Az(Mathf.FloorToInt(t * 30f), 2) - 0.5f) * jolt);
            // cámara lenta: se va acercando a la víctima
            float near = 1f + 1.1f * Soft(De(-slow, -slow * 0.35f, t));
            if (t < 0f) film.Show(t, near);
            switch (kind)
            {
                case Inks: DrawInks(t); break;
                case Page: DrawPage(t, slow); break;
                case Bones: DrawBones(t); break;
                case Glass: DrawGlass(t, film); break;
                case Thought: DrawThought(t, slow, film); break;
                case BloodWord: DrawWord(t, film); break;
                case Obituary: DrawObituary(t, film); break;
                case Butcher: DrawButcher(t); break;
                case Soul: DrawSoul(t, film); break;
                case Shadows: DrawShadows(t, slow); break;
                case Jury: DrawJury(t, film); break;
            }
            Restore();
            if (kind != Page && kind != Shadows && t < 0f) Bands(t, slow);
        }

        // 1. Se congela en negro, hueso y rojo
        private void DrawInks(float t)
        {
            if (t < 0f) return;
            const float cx = 138f, cy = 84f;
            Sheet(C(200, 31, 31));
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * 6.283f + Az(i) * 0.16f, w = 0.03f + Az(i, 2) * 0.05f, r = 50f + Az(i, 3) * 26f;
                Poly(Black, P(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r), P(cx + Mathf.Cos(a - w) * 400f, cy + Mathf.Sin(a - w) * 400f), P(cx + Mathf.Cos(a + w) * 400f, cy + Mathf.Sin(a + w) * 400f));
            }
            float h = 0.05f + t * 0.03f;
            var hd = VHead;
            Save(); Move(160f, 90f); Size(killer != null ? 2.2f : 2.6f); Move(killer != null ? -(hd.x - 16f) : -(hd.x + 4f), -(hd.y + 12f));
            Stage(1f, 0.4f, hd.x + 9f + h * 60f, hd.y - 8f - h * 40f, 0.45f + h, ThreeInks);
            Restore();
            for (int i = 0; i < 46; i++)
            {
                float a = -1.5f + Az(i) * 2.2f, r = 26f + Az(i, 1) * 105f + t * 10f, z = 2f + Az(i, 2) * 6f;
                Box(i % 4 != 0 ? Bone : Black, cx + 26f + Mathf.Cos(a) * r, cy - 6f + Mathf.Sin(a) * r, z, z);
            }
            float e = 1f + (1f - Out(De(0f, 0.12f, t))) * 0.8f;
            Save(); Move(240f, 150f); Turn(-0.1f); Size(e); Text(Loc.T(WordFor(type)), 0f, 14f, 46f, Bone, 0, Black, 9f, 130f); Restore();
        }

        // 2. La pantalla se parte en viñetas
        private void DrawPage(float t, float slow)
        {
            float gone = Soft(De(1.3f, 1.6f, t)), t0 = -slow * 0.9f, t1 = -slow * 0.5f, t2 = -slow * 0.14f;
            if (t < t0) return;
            Sheet(C(26, 24, 35, t > 0f ? 1f : 0.75f * De(t0, t0 + 0.2f, t)));
            void Panel(float at, float side, Vector2[] p, System.Action inside)
            {
                float q = Out(De(at, at + 0.18f, t));
                if (q <= 0f) return;
                Save(); Move(side * (1f - q) * 200f, (side == 0f ? 1f - q : 0f) * 110f + gone * 190f);
                Clip(p); inside(); ClipOff();
                Line(Cream, 5f, p[0], p[1], p[2], p[3], p[0]); Line(Ink, 2f, p[0], p[1], p[2], p[3], p[0]);
                Restore();
            }
            float l = Mathf.Max(6f, L + 6f), r = Mathf.Min(314f, R - 6f);
            var a = killer ?? victim;
            Panel(t0, -1f, new[] { P(l, 6f), P(150f, 6f), P(124f, 86f), P(l, 86f) }, () =>
            {
                Raw(C(224, 160, 48), l - 5f, 0f, 160f, 90f);
                Save(); Move(70f, 50f); Size(4f * a.fit); Put(a.calm, -a.eye.x - 2f, a.eye.y, 1f, false); Restore();
                if (weapon != null) { var wr = weapon.textureRect; Put(weapon, 34f, 74f, 52f / Mathf.Max(wr.width, wr.height), false, Plain, null, -0.5f); }
            });
            Panel(t1, 1f, new[] { P(157f, 6f), P(r, 6f), P(r, 86f), P(131f, 86f) }, () =>
            {
                Raw(C(74, 127, 192), 120f, 0f, 210f, 90f);
                for (int y = 6; y < 90; y += 5) for (int x = 126 + y % 2 * 2; x < 320; x += 5) Raw(C(107, 156, 216), x, y, 2f, 2f);
                Save(); Move(224f + Mathf.Sin(t * 40f), 48f); Size(5f * VF); Put(victim.hurt, victim.eye.x + 1f, victim.eye.y, 1f, true); Restore();
                for (int i = 0; i < 3; i++) Box(C(214, 240, 252), 176f + i * 50f, 16f + Mathf.Repeat(t * 34f + i * 17f, 52f), 5f, 8f);
            });
            Panel(t2, 0f, new[] { P(l, 93f), P(r, 93f), P(r, 174f), P(l, 174f) }, () =>
            {
                Raw(t < 0f ? C(239, 228, 200) : C(200, 31, 31), l - 5f, 88f, r - l + 10f, 95f);
                for (int i = 0; i < 24; i++) { float w = i / 24f * 6.283f; Line(t < 0f ? C(205, 191, 156) : C(232, 85, 60), 2f, P(170f + Mathf.Cos(w) * 45f, 134f + Mathf.Sin(w) * 30f), P(170f + Mathf.Cos(w) * 330f, 134f + Mathf.Sin(w) * 330f)); }
                var hd = VHead; float h = 0.04f + Mathf.Max(0f, t) * 0.12f;
                Save(); Move(178f, 178f); Size(1.75f); Move(-166f, -S);
                Stage(De(t2, 0f, t), t < 0f ? -1f : 0.3f, hd.x + h * 90f, hd.y - h * 60f, h * 5f);
                Restore();
            });
            if (t <= 0f || gone >= 1f) return;
            Save(); Move(0f, gone * 190f);
            for (int i = 0; i < 90; i++) { float w = Az(i) * 6.283f, d = (16f + Az(i, 1) * 150f) * Out(De(0f, 0.22f, t)); Cube(200f + Mathf.Cos(w) * d, 122f + Mathf.Sin(w) * d * 0.7f + t * t * 30f * Az(i, 4), 2f + Az(i, 2) * 6f); }
            Move(66f, 150f); Turn(-0.1f); Text(Loc.T(WordFor(type)), 0f, 0f, 40f, Yellow, 0, Ink, 7f, 100f);
            Restore();
        }

        // 3. Se le ven los huesos
        private void DrawBones(float t)
        {
            if (t < -0.12f) return;
            bool hit = t > 0f;
            float s = De(0f, 0.9f, t), z = 3.3f * VF;
            Sheet(C(7, 16, 24));
            for (int y = 0; y < 180; y += 3) Raw(C(11, 26, 38), L, y, W, 1f);
            const float fx = 166f, fy = 177f;
            var blue = C(23, 64, 90);
            Vector2 to = P(7f, -5f) * (s * z);
            if (!hit) Put(victim.hurt, fx, fy, z, true, Solid, blue);
            else { Put(Rest, fx, fy, z, true, Solid, blue); Put(victim.head, fx + to.x, fy + to.y, z, true, Solid, blue); }
            var hd = P(fx - victim.headAt.x * z, fy - victim.headAt.y * z);
            Put(victim.bonesRest, fx, fy, z, true);
            var d = new[] { P(9f, -9f), P(15f, 2f), P(4f, 7f) };
            for (int i = 0; i < 3; i++) { var q = hit ? d[i] * (Out(s) * 0.9f * z) : Vector2.zero; Put(victim.skull[i], fx + q.x, fy + q.y, z, true); }
            if (victim.bonesRest == null) Put(victim.hurt, fx, fy, z, true, Ghost);
            if (!hit) return;
            Line(C(226, 50, 42), 2.4f, hd + P(-3f, -26f), hd + P(6f, -13f), hd + P(-3f, -3f), hd + P(9f, 10f));
            for (int i = 0; i < 30; i++) { float a = Az(i) * 6.283f, r = Out(s) * (26f + Az(i, 1) * 110f); Raw(i % 3 != 0 ? C(217, 243, 255) : C(226, 50, 42), hd.x + Mathf.Cos(a) * r + s * 28f, hd.y + Mathf.Sin(a) * r, 3f + Az(i, 2) * 5f, 3f); }
            if (t < 0.07f && Flashes) Sheet(C(217, 243, 255));
            var lines = new[] { Loc.T("Cráneo: 3 trozos"), Loc.T(Pick(new[] { "Dientes: volando", "Dientes: los justos", "Columna: opcional", "Corazón: no consta" })), Loc.T(Pick(new[] { "Ideas: ninguna", "Cerebro: no se encuentra", "Pronóstico: queso", "Seguro médico: tampoco" }, 1)) };
            for (int i = 0; i < 3; i++) if (t > 0.2f + i * 0.17f) Text(lines[i], Mathf.Min(R - 10f, 308f), 26f + i * 19f, 15f, i == 2 ? C(255, 90, 74) : C(191, 233, 251), 1, C(7, 16, 24), 4f);
        }

        // 4. Estampada contra tu pantalla
        private void DrawGlass(float t, IFilm film)
        {
            if (t < 0f) return;
            film.Show(t, 1f + 1.1f * (1f - Soft(De(0f, 0.3f, t))));
            float v = De(0f, 0.3f, t), b = t - 0.3f;
            bool stuck = b > 0f;
            float drop = stuck ? Mathf.Pow(Mathf.Max(0f, b - 0.55f), 2f) * 62f : 0f, size = 0.8f + v * v * v * 5.4f;
            float x = Mathf.Lerp(film.Victim.x, 166f, v), y = Mathf.Lerp(film.Victim.y, 76f, v) - Mathf.Sin(v * 3.14f) * 30f + drop;
            if (stuck)
            {
                for (int i = 0; i < 13; i++)
                {
                    float a = i / 13f * 6.283f + Az(i) * 0.3f, r = 20f;
                    var p = P(166f + Mathf.Cos(a) * r, 76f + Mathf.Sin(a) * r);
                    for (int j = 0; j < 4; j++) { r += 20f + Az(i, j) * 24f; float q = a + (Az(j, i) - 0.5f) * 0.3f; var n = P(166f + Mathf.Cos(q) * r, 76f + Mathf.Sin(q) * r); Line(C(255, 255, 255, 0.85f), 0.9f, p, n); p = n; }
                }
                for (int i = 0; i < 80; i++)
                {
                    float a = Az(i, 3) * 6.283f, r = 38f + Az(i, 4) * Az(i, 4) * 120f, z = 2f + Az(i, 5) * 7f, X = 166f + Mathf.Cos(a) * r, Y = 76f + Mathf.Sin(a) * r * 0.75f;
                    Cube(X, Y, z);
                    if (i % 4 == 0) Box(C(168, 18, 25), X + z / 3f, Y + z, Mathf.Max(1f, z / 3f), Mathf.Min(46f, Mathf.Max(0f, b - 0.2f) * 26f * Az(i, 6)));
                }
                if (drop > 0f)
                    for (int i = 0; i < 17; i++)
                    {
                        float X = 104f + i * 7.4f, top = 56f + (i - 8) * (i - 8) * 0.55f + Az(i, 8) * 16f;
                        Box(i % 3 != 0 ? C(140, 12, 20, 0.5f + Az(i, 10) * 0.4f) : C(200, 30, 34, 0.8f), X, top, 5f + Az(i, 9) * 5f, Mathf.Max(0f, y + 8f - top));
                    }
            }
            float sq = stuck ? 1.1f + 0.22f * Mathf.Exp(-b * 9f) * Mathf.Cos(b * 30f) : 1f;
            Head(x, y, size * VF, stuck ? 0.16f + Mathf.Min(0.5f, drop * 0.006f) : t * 14f, true, Plain, null, sq);
            if (stuck && b < 0.9f) Text(Loc.T("¡PLAF!"), 56f, 160f, 34f, Yellow, 0, Ink, 7f, 88f);
            if (drop > 4f) Text(Loc.T("ñiiiiiic"), 278f, 44f, 17f, Cream, 0, Ink, 4f, 60f);
        }

        private static readonly string[] Thoughts =
        {
            "¿He cerrado el gas?", "Hoy libraba yo", "Aún debo 20 pavos", "Tenía que haber meado", "¿Eso viene hacia mí?", "Mi madre tenía razón", "Me he dejado el queso fuera",
            "Pues no ha sido para tanto", "¿Y si me agacho?", "Con lo bien que iba yo", "Que me entierren con jamón", "Seguro que falla",
        };

        // 5. Le da tiempo a pensar una última cosa
        private void DrawThought(float t, float slow, IFilm film)
        {
            string s = string.IsNullOrEmpty(words) ? Loc.T(Pick(Thoughts)) : words, cut = s.Substring(0, Mathf.Max(3, Mathf.RoundToInt(s.Length * 0.6f))).TrimEnd() + "—";
            bool broken = t > 0f;
            if (broken) film.Show(t, 1f + 1.1f * (1f - Soft(De(0.4f, 1f, t))));
            float q = Out(De(-slow * 0.75f, -slow * 0.75f + 0.2f, t));
            if (q <= 0f) return;
            float x = 190f, y = 54f;
            if (!broken)
            {
                void Cloud(Color32 c, float d) { foreach (var (u, v, r) in new[] { (-62f, 2f, 19f), (-36f, -9f, 21f), (-4f, -12f, 23f), (30f, -10f, 22f), (60f, 0f, 20f), (36f, 11f, 18f), (0f, 13f, 20f), (-36f, 12f, 18f) }) Oval(c, x + u * q * 1.12f, y + v * q, r * q + d, r * q + d); Oval(c, x, y + q, 74f * q, 22f * q); }
                Cloud(Ink, 3f); Cloud(Cream, 0f);
                var to = film.Victim + P(4f, -16f); var from = P(x - 14f, y + 32f);
                foreach (var (k, r) in new[] { (0.2f, 6f), (0.6f, 4f) }) { var p = Vector2.Lerp(from, to, k); Oval(Ink, p.x, p.y, r + 2f, r + 2f); Oval(Cream, p.x, p.y, r, r); }
                int n = Mathf.CeilToInt(De(-slow * 0.65f, -slow * 0.25f, t) * s.Length);
                Text(s.Substring(0, n), x, y + 7f, 17f, Ink, 0, null, 0f, 140f);
                return;
            }
            for (int i = 0; i < 44; i++)
            {
                float u = Az(i, 1) * 160f - 80f, v = Az(i, 2) * 44f - 22f, z = 4f + Az(i, 3) * 8f;
                Box(i % 5 != 0 ? Cream : C(200, 31, 31), x + u + u * t * 1.6f, y + v - Az(i, 4) * 60f * t + 210f * t * t, z, z);
            }
            if (t < 0.85f) Text(cut, x, y + 9f, 20f, Red, 0, Cream, 5f, 150f);
        }

        // 6. La palabra se escribe con su sangre
        private static readonly Dictionary<char, string> Letters = new()
        {
            ['¡'] = "010010000010010010010", ['!'] = "010010010010000010010", ['A'] = "01110100011000111111100011000110001", ['B'] = "11110100011000111110100011000111110", ['C'] = "01111100001000010000100001000001111",
            ['F'] = "11111100001000011110100001000010000", ['G'] = "01111100001000010011100011000101111", ['H'] = "10001100011000111111100011000110001", ['J'] = "00111000100001000010000101001001100", ['L'] = "10000100001000010000100001000011111",
            ['M'] = "10001110111010110101100011000110001", ['O'] = "01110100011000110001100011000101110", ['P'] = "11110100011000111110100001000010000", ['R'] = "11110100011000111110101001001010001", ['S'] = "01111100001000001110000010000111110",
            ['U'] = "10001100011000110001100011000101110", ['Z'] = "11111000010001000100010001000011111", ['K'] = "10001100101010011000101001001010001", ['E'] = "11111100001000011110100001000011111", ['N'] = "10001110011010110011100011000110001",
            ['T'] = "11111001000010000100001000010000100", ['Y'] = "10001100010101000100001000010000100", ['W'] = "10001100011000110101101011101110001", ['I'] = "111010010010010010111",
        };
        private List<Vector2> dots;

        private void DrawWord(float t, IFilm film)
        {
            if (t < 0f) return;
            film.Show(t * 0.7f, 1f + 1.1f * (1f - Soft(De(0f, 0.25f, t))));
            if (dots == null)
            {
                dots = new List<Vector2>();
                string w = Loc.T(WordFor(type)).ToUpperInvariant();
                int cols = 0; foreach (char ch in w) if (Letters.TryGetValue(ch, out var g)) cols += g.Length / 7 + 1;
                float cell = Mathf.Min(10f, 260f / Mathf.Max(1, cols)), x = 160f - (cols - 1) * cell * 0.5f;
                foreach (char ch in w)
                {
                    if (!Letters.TryGetValue(ch, out var g)) continue;
                    int cw = g.Length / 7;
                    for (int i = 0; i < g.Length; i++) if (g[i] == '1') for (int s = 0; s < 4; s++) dots.Add(P(x + (i % cw + (s & 1) * 0.5f) * cell, 36f + (i / cw + (s >> 1) * 0.5f) * cell));
                    x += (cw + 1) * cell;
                }
            }
            var from = film.Victim;
            for (int pass = 0; pass < 2; pass++)   // primero el borde de tinta, para que se lea encima de cualquier fondo
            for (int i = 0; i < dots.Count; i++)
            {
                var p = dots[i];
                float s = Az(i, 1) * 0.1f, k = Out(De(s, s + 0.34f, t)), c = 1.05f + Az(i, 2) * 0.3f + p.x / 900f, d = Mathf.Max(0f, t - c);
                float X = Mathf.Lerp(from.x, p.x, k), Y = Mathf.Lerp(from.y, p.y, k) - Mathf.Sin(k * 3.14f) * 24f;
                if (d > 0f) { Y += 260f * d * d; X += (Az(i, 3) - 0.5f) * 16f * d; }
                if (Y > 184f) continue;
                if (pass == 0) { Raw(Ink, Mathf.Round(X) - 2.5f, Mathf.Round(Y) - 2.5f, 10f, 10f); continue; }
                Cube(X, Y, 5f);
                float drip = d > 0f || Az(i, 5) < 0.86f ? 0f : Mathf.Max(0f, t - 0.5f) * 14f;
                if (drip > 1f) Box(Dry, X + 1f, Y + 5f, 2f, drip);
            }
        }

        private static readonly string[] Epitaphs =
        {
            "Deja tres crías y una deuda", "No enviéis flores, enviad queso", "Tampoco es que hiciera mucho", "Su sitio ya está alquilado", "La recordaremos hasta el martes", "Debía dinero a todas",
            "Su madre ya lo avisó", "Se reparte la herencia: un calcetín", "Olía así de antes", "Muy querida por sus pulgas",
        };
        private string Cause()
        {
            if (killer != null && !string.IsNullOrEmpty(weaponName) && type is DamageType.Explosion or DamageType.Bullet or DamageType.Melee && weaponName != null) return Loc.F("Causa: {0}", weaponName.ToLowerInvariant());
            return Loc.T(type switch
            {
                DamageType.Fire => "Causa: demasiado hecha", DamageType.Fall => "Causa: el suelo", DamageType.Water => "Causa: no sabía nadar", DamageType.Drown => "Causa: beber agua",
                DamageType.Poison or DamageType.Acid => "Causa: algo que comió", DamageType.Electric => "Causa: meter los dedos", _ => killer == null ? "Causa: ella solita" : "Causa: mirar para otro lado",
            });
        }

        // 7. La esquela
        private void DrawObituary(float t, IFilm film)
        {
            if (t < 0f) return;
            film.Show(0.1f, 2.1f, Grey);
            if (t < 0.06f && Flashes) Sheet(Cream);
            float end = De(2f, 2.3f, t), x = (R + 10f) * (1f - Out(De(0.18f, 0.4f, t))) - end * end * (W + 20f);
            Save(); Move(x, 0f);
            float l = L - 2f, r = R + 2f, sl = -12f / 320f;
            float Y(float yy, float xx) => yy + xx * sl;
            Poly(Ink, P(l, Y(104f, l)), P(r, Y(104f, r)), P(r, 170f + r * -0.025f), P(l, 172f)); Poly(Cream, P(l, Y(108f, l)), P(r, Y(108f, r)), P(r, 166f + r * -0.025f), P(l, 168f));
            // la foto, con su crespón
            Save(); Move(48f, 128f); Turn(-0.07f);
            Raw(Ink, -34f, -42f, 68f, 80f); Raw(C(201, 185, 142), -30f, -38f, 60f, 64f);
            Clip(P(-30f, -38f), P(30f, -38f), P(30f, 26f), P(-30f, 26f));
            Put(victim.calm, -(victim.headAt.x + 1f) * 2.1f * VF, (victim.headAt.y + 3f) * 2.1f * VF, 2.1f * VF, false);
            ClipOff();
            Save(); Move(26f, -34f); Turn(0.78f); Raw(Ink, -26f, -5f, 52f, 9f); Restore();
            Text(Loc.T("† hoy"), 0f, 36f, 9f, Cream);
            Restore();
            Text(victimName, 94f, 131f, 28f, Ink, -1, null, 0f, 150f);
            if (t > 0.55f) Text(Cause(), 95f, 145f, 12f, Red, -1, null, 0f, 190f);
            if (t > 0.9f) Text(Loc.T(Pick(Epitaphs)), 95f, 159f, 11f, C(91, 85, 96), -1, null, 0f, 200f);
            if (t > 1.25f)
            {
                float e = 1f + (1f - Out(De(1.25f, 1.37f, t))) * 2f;
                Save(); Move(282f, 119f); Turn(-0.2f); Size(e); Frame(Red, 2f, -30f, -11f, 60f, 21f); Text(Loc.T("DIFUNTA"), 0f, 6f, 15f, Red); Restore();
            }
            Restore();
        }

        // 8. Aprovechamiento integral de la rata
        private void DrawButcher(float t)
        {
            if (t < 0f) return;
            Sheet(C(239, 226, 194));
            for (int i = 0; i < 160; i++) Box(C(226, 210, 171), L + Az(i) * W, Az(i, 1) * 180f, 2f + Az(i, 2) * 7f, 1f);
            Frame(Red, 3f, L + 7f, 7f, W - 14f, 166f); Frame(Red, 1f, L + 11f, 11f, W - 22f, 158f);
            float q = Out(De(0.08f, 0.5f, t)), z = 2.3f * VF;
            if (t < 0.1f) for (int i = 0; i < 30; i++) Cube(150f + (Az(i) - 0.5f) * 190f, 90f + (Az(i, 1) - 0.5f) * 110f, 3f + Az(i, 2) * 6f);
            Put(victim.tail, 168f + 19f * q, 147f - 3f * q, z, true); Put(victim.legs, 168f, 147f + 12f * q, z, true); Put(victim.torso, 168f, 147f, z, true); Put(victim.head, 168f - 17f * q, 147f - 13f * q, z, true);
            var hd = P(168f - victim.headAt.x * z - 17f * q, 147f - victim.headAt.y * z - 13f * q);
            for (int i = 0; i < 10; i++) { float s = Mathf.Repeat(t * 0.9f + Az(i), 1f); Cube(hd.x - 6f + Az(i, 3) * 60f, hd.y + 12f + s * s * 72f, 3f); }
            Text(Loc.T("CARNICERÍA RATMS"), 160f, 34f, 20f, Red);
            float lx = Mathf.Max(66f, L + 62f), rx = 246f;
            var tag = new[]
            {
                (P(lx, 62f), "Morro", Pick(new[] { "0,90 €", "de oferta", "para untar" }), hd + P(-20f, 6f), 1),
                (P(rx, 62f), "Sesos", Pick(new[] { "no quedan", "sin estrenar", "tamaño muestra" }, 1), hd + P(14f, -10f), -1),
                (P(lx, 128f), "Pata", Pick(new[] { "2 × 1", "sin uñas", "la izquierda" }, 2), P(158f, 156f), 1),
                (P(rx + 4f, 116f), "Rabo", Pick(new[] { "para caldo", "de regalo", "con pelo" }, 3), P(168f + 19f * q + 34f, 128f), -1),
            };
            for (int i = 0; i < tag.Length; i++)
            {
                if (t < 0.5f + i * 0.22f) continue;
                var (p, name, price, to, al) = tag[i];
                var from = p + P(al > 0 ? 4f : -4f, -4f);
                float len = Vector2.Distance(from, to);
                for (float d = 0f; d < len; d += 5f) Line(Ink, 0.9f, Vector2.MoveTowards(from, to, d), Vector2.MoveTowards(from, to, Mathf.Min(len, d + 3f)));
                Text(Loc.T(name), p.x, p.y, 17f, Ink, al, null, 0f, 56f); Text(Loc.T(price), p.x, p.y + 14f, 12f, Red, al, null, 0f, 48f);
            }
        }

        // 9. El alma sube... un rato
        private void DrawSoul(float t, IFilm film)
        {
            if (t < 0f) return;
            film.Show(Mathf.Min(0.5f, t * 0.6f), Mathf.Lerp(2.1f, 2.5f, Soft(De(0f, 0.5f, t))));
            Sheet(C(12, 14, 30, 0.5f * De(0f, 0.4f, t)));
            const float grab = 1.6f, gy = 158f;
            float x0 = Mathf.Clamp(film.Victim.x, L + 60f, R - 60f), z = 1.15f * VF, u = Mathf.Max(0f, t - 0.15f), pull = Mathf.Max(0f, t - grab - 0.45f);
            float light = De(0.05f, 0.4f, t) * (1f - De(grab, grab + 0.15f, t));
            if (light > 0f) { Poly(C(255, 246, 190, 0.28f * light), P(x0 - 16f, -2f), P(x0 + 16f, -2f), P(x0 + 46f, gy), P(x0 - 46f, gy)); Oval(C(255, 246, 190, 0.35f * light), x0, gy, 46f, 5f); }
            float crack = De(grab - 0.25f, grab, t) * (1f - De(2.85f, 3.1f, t));
            if (crack > 0f)
            {
                Box(C(90, 12, 16), x0 - 34f * crack, gy - 2f, 68f * crack, 9f); Box(C(255, 122, 42), x0 - 27f * crack, gy, 54f * crack, 5f); Box(C(255, 212, 94), x0 - 16f * crack, gy + 1f, 32f * crack, 3f);
                for (int i = 0; i < 26; i++) { float s = Mathf.Repeat(t * 1.8f + Az(i), 1f); Box(s < 0.4f ? C(255, 212, 94) : s < 0.7f ? C(255, 122, 42) : C(138, 26, 26), x0 + (Az(i, 1) - 0.5f) * 60f * crack, gy - s * 34f * crack, 4f, 4f); }
            }
            float up = Mathf.Min(62f, u * 52f), y = gy - 8f - up + pull * pull * 420f, x = x0 + Mathf.Sin(u * 3f) * 5f * (t < grab ? 1f : 0f);
            bool got = t > grab + 0.12f;
            if (y < gy + 70f)
            {
                Clip(P(L - 10f, -60f), P(R + 10f, -60f), P(R + 10f, gy + 2f), P(L - 10f, gy + 2f));
                float hand = got ? y - 9f : gy + 26f - De(grab, grab + 0.12f, t) * (gy + 26f - y + 9f);
                if (t > grab)
                {
                    for (float q = hand + 10f; q < gy + 6f; q += 1f) Raw(C(20, 15, 16), x - 9f + Mathf.Sin(q * 0.12f) * 3f, q, 19f, 1.2f);
                    for (float q = hand + 10f; q < gy + 6f; q += 1f) Raw(Mathf.Repeat(Mathf.Round(q), 6f) < 1f ? C(108, 8, 14) : C(168, 18, 25), x - 7.5f + Mathf.Sin(q * 0.12f) * 3f, q, 16f, 1.2f);
                }
                float al = got ? 0.95f : Mathf.Min(0.9f, u * 3f);
                if (t < grab) { float f = Mathf.Sin(t * 11f) * 5f; foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) Box(i % 2 != 0 ? C(220, 239, 255, al) : C(246, 251, 255, al), x + s * (9f + i * 6f) - 3f, y - 32f - i * 3.4f - f * (i / 3f), 7f, 7f + (3 - i)); }
                Put(got || t > grab - 0.2f ? victim.hurt : victim.calm, x, y, z, true, Ghost, C(255, 255, 255, al));
                if (t < grab) { float hx = x - victim.headAt.x * z, hy = y - victim.headAt.y * z - 17f + Mathf.Sin(t * 5f); for (int i = 0; i < 16; i++) { float a = i * 0.3927f, b = a + 0.3927f; Line(C(255, 224, 122), 2.2f, P(hx + Mathf.Cos(a) * 11f, hy + Mathf.Sin(a) * 3.4f), P(hx + Mathf.Cos(b) * 11f, hy + Mathf.Sin(b) * 3.4f)); } }
                if (t > grab)
                {
                    Box(C(20, 15, 16), x - 23f, hand - 7f, 47f, 19f); Box(C(168, 18, 25), x - 21f, hand - 5f, 43f, 15f); Box(C(226, 50, 42), x - 21f, hand - 5f, 43f, 4f);
                    for (int i = 0; i < 4; i++) { Box(C(20, 15, 16), x - 23f + i * 12f, hand - 19f, 10f, 15f); Box(C(200, 31, 34), x - 21f + i * 12f, hand - 17f, 6f, 16f); Box(C(246, 217, 138), x - 20f + i * 12f, hand - 22f, 4f, 6f); }
                }
                ClipOff();
            }
            float side = x0 > 170f ? -1f : 1f;
            if (t > 0.35f && t < grab - 0.15f) Text(Loc.T("la, la, laaa…"), x0 + side * 74f, 52f, 17f, C(223, 242, 255), 0, C(42, 74, 102), 4f);
            if (got) { Save(); Move(x0 + side * 88f, 80f); Turn(-0.08f); Text(Loc.T("¡TÚ NO!"), 0f, 0f, 38f, Yellow, 0, C(90, 12, 16), 7f); Restore(); }
        }

        // 10. Silencio... y chorro
        private void DrawShadows(float t, float slow)
        {
            float q = Soft(De(-slow * 0.85f, -slow * 0.6f, t)) * (1f - Soft(De(2.35f, 2.6f, t)));
            if (q <= 0f && t < 0f) return;
            var night = C(22, 10, 16);
            for (int i = 0; i < 18; i++) { var c = Color.Lerp(C(122, 15, 24), C(240, 138, 58), i / 17f); c.a = t > 0f ? 1f : q; Raw(c, L, i * 9f, W, 9.5f); }
            float al = t > 0f ? 1f : q;
            Oval(C(255, 226, 168, al), 178f, 84f, 60f, 60f);
            foreach (var (x, y, r) in new[] { (156f, 62f, 9f), (200f, 100f, 13f), (196f, 54f, 5f) }) Oval(C(255, 208, 131, al), x, y, r, r);
            for (int i = 0; i < 5; i++) Box(C(122, 15, 24, 0.45f * al), L + Mathf.Repeat(i * 83f + (t + 5f) * 7f, W + 60f) - 50f, 48f + i * 17f, 62f, 3f);
            const float gy = 154f, Z = 1.7f;
            float drop = Mathf.Max(0f, t - 0.75f), open = Mathf.Min(1f, drop * 1.6f), fall = Mathf.Max(0f, drop - 0.62f), lie = Soft(De(1.75f, 2.1f, t));
            var hd = VHead;
            float cx = killer != null ? 160f : VX - 16f;
            Save(); Move(160f, gy); Size(Z); Move(-cx, -S);
            var sh = C(22, 10, 16, al);
            if (killer != null) { Put(killer.calm, AX, S, killer.fit, false, Solid, sh); Weapon(AX + killer.hand.x * killer.fit, S - killer.hand.y * killer.fit, 1f, De(-slow * 0.6f, 0f, t), t, Solid, sh); }
            if (t < 0f) Put(victim.hurt, VX, S, VF, true, Solid, sh);
            else
            {
                Put(Rest, VX, S - lie * 13f, VF, true, Solid, sh, lie * 1.5f);
                float X = hd.x - open * 10f - fall * 16f, Y = hd.y + open * 5f + fall * fall * 160f, a = -open * 0.25f - fall * 3f;
                if (Y > S - 8f) { float k = Mathf.Sqrt(Mathf.Max(0f, S - 13f - hd.y) / 160f); Y = S - 8f; X = hd.x - 10f - k * 16f; a = -0.25f - k * 3f; }
                Head(X, Y, VF, a, true, Solid, sh);
            }
            Restore();
            Raw(sh, L, gy - 1f, W, 32f);
            for (int i = 0; i < W / 2.7f; i++) { float x = L + i * 2.7f, h = 5f + Az(i) * 10f, w = Mathf.Sin(t * 1.6f + x * 0.05f) * 2.4f; Poly(sh, P(x - 0.8f, gy), P(x + 0.8f, gy), P(x + w, gy - h)); }
            Vector2 On(float px, float py) => P(160f + (px - cx) * Z, gy + (py - S) * Z);
            if (killer != null) { var e = On(AX + killer.eye.x * killer.fit, S - killer.eye.y * killer.fit); Box(C(255, 90, 58, al), e.x - 2f, e.y - 1f, 5f, 3f); }
            if (open <= 0f) { var e = On(VX - victim.eye.x * VF, S - victim.eye.y * VF); Box(C(255, 243, 208, al), e.x - 3f, e.y - 1f, 6f, 3f); }
            if (drop > 0.3f)
            {
                float f = 1f - De(1.7f, 2f, t) * 0.85f; var n = On(VX - victim.neck.x * VF, S - victim.neck.y * VF);
                for (int i = 0; i < 90; i++) { float s = Mathf.Repeat(drop * 1.5f + i / 90f, 1f); if (s > (drop - 0.3f) * 1.5f) continue; Cube(n.x + (Az(i, 5) - 0.5f) * 88f * s, n.y - (190f * s - 215f * s * s) * f * (0.65f + Az(i, 6) * 0.45f), 2f + Az(i, 7) * 4f); }
                for (int i = 0; i < 40; i++) if (Az(i) < (drop - 0.6f) * 0.8f) Box(C(168, 18, 25), n.x + (Az(i, 1) - 0.5f) * 100f, gy - 1f + Az(i, 2) * 5f, 5f, 2f);
            }
            if (t > 0f && t < 0.11f) { Save(); Move(On(hd.x, hd.y).x, 74f); Turn(-0.16f); Raw(White, -300f, -2f, 600f, 4f); Restore(); }
            if (t > 0.2f && t < 0.75f) for (int i = 0; i < 7; i++) Box(night, L + Mathf.Repeat(Az(i) * 400f + t * 90f, W), 30f + Az(i, 1) * 90f + Mathf.Sin(t * 5f + i) * 6f, 4f, 2f);
            if (t > 0.3f && t < 0.75f) Text("…", 252f, 58f, 30f, night);
        }

        private static readonly (string high, string mid, string low, string why)[] Scores =
        {
            ("9,5", "10", "2", "No me ha salpicado"), ("8", "9", "3", "Le ha faltado giro"), ("10", "10", "1", "Era mi cuñada"), ("7,5", "9", "0", "Yo miraba el móvil"),
            ("9", "8,5", "2", "Mucho ruido y pocas tripas"), ("10", "9,5", "1", "Me debía dinero"), ("8", "10", "3", "En mi época se moría mejor"),
        };

        // 11. El jurado puntúa
        private void DrawJury(float t, IFilm film)
        {
            if (t < 0f) return;
            film.Show(Mathf.Min(0.6f, t * 0.8f), 1f + 1.1f * (1f - Soft(De(0.1f, 0.5f, t))));
            float up = Out(De(0.3f, 0.6f, t)) * (1f - Soft(De(2.55f, 2.8f, t))), y = (1f - up) * 140f;
            if (up > 0f) Sheet(C(26, 24, 35, 0.72f * up));
            if (t < 0.75f) Text(Loc.T(Pick(new[] { "Mortal hacia atrás", "Salto del angelito", "Triple sin red", "Caída libre" }, 5)), 160f, 34f, 22f, Cream, 0, Ink, 5f);
            if (up <= 0f) return;
            var n = Pick(Scores);
            var note = new[] { n.high, n.mid, n.low };
            for (int i = 0; i < 3; i++)
            {
                float x = 62f + i * 98f, s = t - 0.75f - i * 0.36f, k = Out(De(0f, 0.16f, s));
                var j = jury != null && i < jury.Length ? jury[i] : null;
                if (j != null) Put(i == 2 && s > 0f ? j.hurt : j.calm, x - 6f, 172f + y - (i == 1 ? 8f : 0f) + Mathf.Sin(t * 5f + i) * 0.8f, 2f * j.fit, false);
                if (k <= 0f) continue;
                float X = x + 24f, Y = 62f + y + (1f - k) * 70f;
                Raw(Ink, X - 2f, Y + 20f, 5f, 60f);
                Save(); Move(X, Y); Turn(new[] { -0.08f, 0.04f, 0.1f }[i] * k); Raw(Ink, -23f, -20f, 46f, 42f); Raw(i == 2 ? Red : Cream, -20f, -17f, 40f, 36f); Text(note[i], 0f, 13f, 29f, i == 2 ? Cream : Ink, 0, null, 0f, 36f); Restore();
            }
            Raw(Ink, L, 137f + y, W, 60f); Raw(Red, L, 140f + y, W, 60f); Raw(C(240, 86, 74), L, 140f + y, W, 3f);
            Text(Loc.T("JURADO"), 160f, 168f + y, 24f, Cream);
            for (int i = 0; i < 26; i++) { float s = Az(i, 2); Cube(L + Az(i) * W, 139f + y + Az(i, 1) * 6f, 2f + s * 4f); if (i % 3 == 0) Box(Dry, L + Az(i) * W + 1f, 144f + y, 2f, Mathf.Min(22f, t * 14f * s)); }
            if (t > 1.7f && up > 0.9f)
            {
                string why = Loc.T(n.why); float w = TextWidth(why, 13f) + 16f, r = 306f;
                Raw(Ink, r - w - 2f, 12f, w + 4f, 24f); Raw(Cream, r - w, 14f, w, 20f); Raw(Cream, 278f, 34f, 6f, 5f);
                Text(why, r - w * 0.5f, 29f, 13f, Ink);
            }
        }

        // ---------------- sonidos ----------------
        /// <summary>Qué suena y cuándo (segundos desde el golpe): efecto, volumen y tono.</summary>
        public (float at, Sfx.Id id, float vol, float pitch)[] Cues() => kind switch
        {
            Inks => new[] { (0f, Sfx.Id.Whack, 1f, 0.7f), (0f, Sfx.Id.BigExplosion, 0.5f, 0.7f), (0.02f, Sfx.Id.Squelch, 0.9f, 0.8f) },
            Page => new[] { (-0.95f, Sfx.Id.Swish, 0.6f, 1f), (-0.55f, Sfx.Id.Swish, 0.6f, 1.2f), (-0.15f, Sfx.Id.Swish, 0.6f, 1.4f), (0f, Sfx.Id.GoreBurst, 1f, 0.9f), (0f, Sfx.Id.Whack, 0.9f, 0.8f) },
            Bones => new[] { (-0.1f, Sfx.Id.Buzz, 0.5f, 1.3f), (0f, Sfx.Id.Crackle, 1f, 0.8f), (0f, Sfx.Id.Whack, 1f, 1.3f), (0.2f, Sfx.Id.Beep, 0.35f, 1f), (0.37f, Sfx.Id.Beep, 0.35f, 1f), (0.54f, Sfx.Id.Beep, 0.45f, 0.6f) },
            Glass => new[] { (0f, Sfx.Id.Whoosh, 0.8f, 1.2f), (0.3f, Sfx.Id.Splat, 1f, 0.8f), (0.3f, Sfx.Id.Crackle, 1f, 1.4f), (0.95f, Sfx.Id.Squeak, 0.5f, 0.5f) },
            Thought => new[] { (-0.8f, Sfx.Id.Pop, 0.5f, 1.2f), (0f, Sfx.Id.GoreBurst, 1f, 1f), (0f, Sfx.Id.Whack, 0.9f, 0.9f) },
            BloodWord => new[] { (0f, Sfx.Id.GoreBurst, 1f, 0.8f), (0.05f, Sfx.Id.Squelch, 0.9f, 1f), (1.2f, Sfx.Id.Splat, 0.7f, 0.9f), (1.45f, Sfx.Id.Plip, 0.8f, 0.8f) },
            Obituary => new[] { (0f, Sfx.Id.Click, 1f, 0.8f), (0.05f, Sfx.Id.SadTrombone, 0.7f, 1f), (1.27f, Sfx.Id.Whack, 0.9f, 0.7f) },
            Butcher => new[] { (0f, Sfx.Id.GoreBurst, 0.9f, 1f), (0.08f, Sfx.Id.Whack, 1f, 1.1f), (0.5f, Sfx.Id.Ding, 0.4f, 1f), (0.72f, Sfx.Id.Ding, 0.4f, 1.1f), (0.94f, Sfx.Id.Ding, 0.4f, 1.2f), (1.16f, Sfx.Id.Ding, 0.5f, 1.4f) },
            Soul => new[] { (0.05f, Sfx.Id.Choir, 0.7f, 1f), (1.4f, Sfx.Id.Rumble, 0.9f, 0.8f), (1.68f, Sfx.Id.Squelch, 0.9f, 0.8f), (1.75f, Sfx.Id.Squeak, 0.9f, 0.9f), (2.2f, Sfx.Id.Laugh, 0.6f, 0.55f) },
            Shadows => new[] { (0f, Sfx.Id.Swish, 1f, 1.5f), (0.9f, Sfx.Id.Squelch, 0.9f, 0.8f), (1.1f, Sfx.Id.GoreBurst, 1f, 1f), (1.9f, Sfx.Id.Plip, 0.9f, 0.7f) },
            Jury => new[] { (0f, Sfx.Id.Whack, 1f, 0.9f), (0.35f, Sfx.Id.Drumroll, 0.5f, 1f), (0.77f, Sfx.Id.Ding, 0.6f, 1f), (1.13f, Sfx.Id.Ding, 0.6f, 1.2f), (1.5f, Sfx.Id.Nope, 0.9f, 0.9f) },
            _ => System.Array.Empty<(float, Sfx.Id, float, float)>(),
        };
    }
}
