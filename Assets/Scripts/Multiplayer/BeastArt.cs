using System;
using System.Collections.Generic;
using Ratms.World.Scenery;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>1.0 — Los dibujos de los bichos enormes (y sus voces), hechos por código como todo lo demás.</summary>
    public static class BeastArt
    {
        private static readonly Dictionary<string, Sprite> made = new();
        private static Sprite Make(string key, float ppu, Vector2 pivot, Func<Pix> draw)
        {
            if (!made.TryGetValue(key, out var s) || s == null) made[key] = s = SceneryTex.Sprite(draw(), ppu, pivot);
            return s;
        }
        private static Color32 H(int c) => Pix.Hex(c);
        private static readonly Color32 Ink = Pix.Hex(0x140f10), Fur = Pix.Hex(0x2a2138), FurHi = Pix.Hex(0x4b3d62), Bone = Pix.Hex(0xf6f0de);

        // ---------------------------------------------------------------- el gato (de fondo: píxel gordo, como el paisaje)
        public static Sprite CatHead() => Make("gato", 14f, new Vector2(0.5f, 0.5f), () =>
        {
            var p = new Pix(170, 150);
            foreach (int s in new[] { -1, 1 })
            {
                float x = 85 + s * 50;
                p.Poly(Fur, x - 24, 92, x + 24, 92, x + s * 12, 147);
                p.Poly(H(0x7a4354), x - 13, 96, x + 13, 96, x + s * 9, 134);
                for (int i = 0; i < 9; i++) p.Line(x + s * (i * 2 - 8), 96, x + s * (i + 1), 108 + i % 3 * 5, FurHi);   // pelos de la oreja
            }
            p.Ball(85, 22, 84, 40, Fur, false);       // lomo
            p.Ball(85, 72, 78, 52, Fur, false);       // cabeza
            // pelaje: mechones por el borde y rayas en la frente
            for (int i = 0; i < 26; i++)
            {
                float a = Mathf.PI * (1.02f + i / 25f * 0.96f) * -1f, cx = 85 + Mathf.Cos(a) * 76, cy = 72 + Mathf.Sin(a) * 50 * (i % 2 == 0 ? 1f : 0.98f);
                if (Mathf.Abs(cx - 85) > 52) p.Poly(Fur, cx - 6, cy + 5, cx + 6, cy - 2, cx + Mathf.Cos(a) * 10, cy + Mathf.Sin(a) * 8 - 5);
            }
            for (int i = -1; i <= 1; i++) p.Poly(H(0x1c1628), 85 + i * 15 - 3, 119 - Mathf.Abs(i) * 4, 85 + i * 15 + 3, 119 - Mathf.Abs(i) * 4, 85 + i * 11, 100);
            // cuencas, hocico, nariz, boca y colmillos
            foreach (int s in new[] { -1, 1 }) p.Ellipse(85 + s * 32, 76, 23, 18, H(0x1a1424));
            p.Ball(72, 46, 17, 13, H(0x3a2e4c), false); p.Ball(98, 46, 17, 13, H(0x3a2e4c), false);
            p.Poly(H(0xc05a68), 77, 60, 93, 60, 85, 51); p.Line(79, 59, 84, 59, H(0xf0a0a8));
            p.Line(85, 51, 85, 44, Ink, 2); p.Line(85, 44, 72, 37, Ink, 2); p.Line(85, 44, 98, 37, Ink, 2);
            foreach (int s in new[] { -1, 1 })
            {
                p.Poly(Bone, 85 + s * 15 - 3, 39, 85 + s * 15 + 3, 39, 85 + s * 14, 26);
                for (int i = 0; i < 3; i++) p.Line(85 + s * 24, 47 - i * 4, 85 + s * 80, 56 - i * 13, H(0xb4aac2));
            }
            // cicatriz: este gato ya ha visto otras guerras
            p.Line(38, 98, 60, 58, H(0x8a5a6a), 2); for (int i = 0; i < 4; i++) p.Line(38 + i * 6, 91 - i * 10, 45 + i * 6, 95 - i * 10, H(0x8a5a6a));
            return p;
        });

        /// <summary>El cuerpo sentado: cuello, hombros que se abren y el pecho, con mechones por el borde.</summary>
        public static Sprite CatBody() => Make("cuerpo", 14f, new Vector2(0.5f, 1f), () =>
        {
            const int W = 300, Top = 420; var p = new Pix(W, Top);
            Color32 low = H(0x1a1424);
            for (int y = 0; y < Top; y++)
            {
                float d = Top - y, open = Mathf.Clamp01(d / 170f), half = 62f + 74f * Mathf.Sin(open * Mathf.PI * 0.5f) * open + (Pix.Noise(y / 5f, 1f, 3) - 0.5f) * 9f + (y % 9) * 0.6f;
                for (int x = (int)(W / 2 - half); x <= W / 2 + half; x++)
                {
                    float side = Mathf.Abs(x - W / 2) / half, n = Pix.Noise(x / 4f, y / 11f, 7);
                    p.Set(x, y, side > 0.95f ? FurHi : n > 0.74f && side < 0.9f ? H(0x33284a) : side > 0.7f || n < 0.24f ? low : Fur);
                }
            }
            return p;
        });

        public static Sprite CatEye() => Make("ojo", 14f, new Vector2(0.5f, 0.5f), () =>
        {
            var p = new Pix(40, 30);
            p.Ellipse(20, 15, 19, 14, H(0x8a5a10)); p.Ellipse(20, 15, 17.5f, 12.5f, H(0xe0a81c)); p.Ellipse(20, 14, 14, 10, H(0xf8dc48)); p.Ellipse(20, 12, 9, 6, H(0xfff09a));
            return p;
        });
        public static Sprite CatPupil() => Make("pupila", 14f, new Vector2(0.5f, 0.5f), () =>
        {
            var p = new Pix(14, 26);
            p.Ellipse(7, 13, 4.5f, 12, Ink); p.Rect(3, 17, 3, 4, Bone);
            return p;
        });

        /// <summary>La zarpa (32 px por unidad, como las ratas). Pivote: donde pisa.</summary>
        public static Sprite Paw() => Make("zarpa", 32f, new Vector2(0.5f, 0.07f), () =>
        {
            var p = new Pix(150, 104);
            p.Rect(43, 48, 64, 56, Fur); p.Rect(43, 48, 9, 56, FurHi); p.Rect(98, 48, 9, 56, H(0x1a1424));
            for (int i = 0; i < 16; i++) p.Line(56 + i * 7 % 40, 58 + i * 13 % 44, 58 + i * 7 % 40, 52 + i * 13 % 44, i % 3 == 0 ? FurHi : H(0x1f1829));
            p.Ball(75, 40, 66, 34, Fur, false);
            for (int i = 0; i < 4; i++)
            {
                float x = 21 + i * 36;
                p.Poly(Bone, x - 6, 14, x + 6, 14, x + 1, 0); p.Line(x - 3, 13, x, 4, H(0xfffdf4), 2);   // garra
                p.Ball(x, 24, 20, 17, Fur, false);
                p.Line(x - 9, 34, x + 4, 37, FurHi, 2);
            }
            p.Outline(Ink);
            return p;
        });
        public static Sprite PawArm() => Make("brazo", 32f, new Vector2(0.5f, 0f), () =>
        {
            var p = new Pix(66, 64);
            p.Rect(0, 0, 66, 64, Ink); p.Rect(1, 0, 64, 64, Fur); p.Rect(1, 0, 9, 64, FurHi); p.Rect(56, 0, 9, 64, H(0x1a1424));
            for (int i = 0; i < 14; i++) p.Line(14 + i * 11 % 40, 6 + i * 17 % 52, 16 + i * 11 % 40, i * 17 % 52, i % 3 == 0 ? FurHi : H(0x1f1829));
            return p;
        });

        // ---------------------------------------------------------------- el del fondo
        /// <summary>Un trozo de tentáculo del grosor que toque (radio en píxeles), con o sin ventosas.</summary>
        public static Sprite Arm(int r, bool cup) => Make("tentaculo" + r + cup, 32f, new Vector2(0.5f, 0.5f), () =>
        {
            int n = r * 2 + 4; float c = n * 0.5f;
            var p = new Pix(n, n);
            p.Ball(c, c, r + 0.6f, r + 0.6f, H(0xa03a6a), false);   // sin borde: el contorno va en otra capa y queda liso
            if (cup) { p.Ellipse(c, c - r * 0.42f, r * 0.5f, r * 0.42f, H(0x5e1c42)); p.Ellipse(c, c - r * 0.38f, r * 0.38f, r * 0.3f, H(0xf4b4c8)); p.Ellipse(c, c - r * 0.38f, r * 0.16f, r * 0.13f, H(0x8a3560)); }
            return p;
        });

        public static Sprite ArmRim(int r) => Make("borde" + r, 32f, new Vector2(0.5f, 0.5f), () => { int n = r * 2 + 6; var p = new Pix(n, n); p.Ellipse(n * 0.5f, n * 0.5f, r + 2f, r + 2f, H(0x2e0c20)); return p; });

        // ---------------------------------------------------------------- la gaviota
        /// <summary>Tres posturas de ala: arriba, plana y abajo.</summary>
        public static Sprite Gull(int f) => Make("gaviota" + f, 32f, new Vector2(0.5f, 0.42f), () =>
        {
            var p = new Pix(132, 92);
            Color32 w = H(0xf6f4ee), g = H(0xb4bec8), d = H(0x5a6472), o = H(0xffa030);
            float y = 38, a = f == 0 ? 34 : f == 1 ? 8 : -20;
            void Wing(float x, float back, float k)
            {
                p.Poly(Pix.Mul(g, k), x - 12, y + 6, x + 12, y + 8, x - 6 + back, y + 12 + a * 0.62f, x - 22 + back, y + 8 + a * 0.6f);
                p.Poly(Pix.Mul(g, k), x - 4 + back, y + 13 + a * 0.62f, x - 24 + back, y + 7 + a * 0.6f, x - 44 + back, y + 4 + a * 1.1f);
                p.Poly(d, x - 26 + back, y + 7 + a * 0.75f, x - 34 + back, y + 3 + a * 0.85f, x - 50 + back, y + 3 + a * 1.2f);
            }
            Wing(76, 2, 0.8f);
            p.Poly(w, 34, y + 3, 34, y - 5, 12, y - 8, 10, y + 3); p.Rect(10, (int)y - 6, 8, 2, d); p.Rect(12, (int)y - 1, 7, 2, d);   // cola
            p.Ball(62, y, 31, 14, w, false); p.Ball(94, y + 9, 13, 12, w, false);
            Wing(66, 0, 1.06f);
            p.Poly(o, 104, y + 14, 104, y + 4, 128, y + 5, 124, y + 10); p.Line(106, y + 8, 124, y + 7, H(0xc06a10)); p.Rect(118, (int)y + 3, 5, 3, H(0xd8342b));
            p.Ellipse(98, y + 13, 4, 4, H(0xf5d23a)); p.Rect(98, (int)y + 11, 3, 4, Ink); p.Line(92, y + 19, 101, y + 17, Ink, 2);   // mala leche
            foreach (int x in new[] { 54, 70 }) { p.Line(x, y - 11, x + 2, y - 26, o, 4); p.Line(x - 5, y - 28, x + 8, y - 28, o, 3); }
            p.Outline(Ink);
            return p;
        });

        // ---------------------------------------------------------------- el Caracolón
        public static Sprite SnailShell() => Make("concha", 32f, new Vector2(0.5f, 0f), () =>
        {
            var p = new Pix(92, 84);
            float cx = 46, cy = 41;
            p.Ball(cx, cy, 43, 39, H(0xa8603a), false);
            for (float t = 0; t < 19f; t += 0.02f)
            {
                float r = 38f - t * 1.95f; if (r < 2f) break;
                float x = cx + Mathf.Cos(t) * r, y = cy + Mathf.Sin(t) * r * 0.9f;
                p.Rect((int)x - 1, (int)y - 1, 3, 3, t * 3f % 2f < 1f ? H(0x5e2c1c) : H(0x72361f));
                if (((int)(t * 9f)) % 5 == 0) p.Set((int)(cx + Mathf.Cos(t) * (r + 4)), (int)(cy + Mathf.Sin(t) * (r + 4) * 0.9f), H(0xe0a070));
            }
            p.Ellipse(30, 64, 9, 4, H(0xe8b088)); p.Ellipse(28, 65, 4, 2, H(0xfbe0c4));
            // un cascote clavado y una tirita: lleva años en esta guerra
            p.Rect(62, 58, 13, 5, H(0xf0d8a8)); p.Rect(66, 59, 5, 3, H(0xd8b888));
            p.Poly(H(0x8a8e98), 14, 46, 22, 50, 9, 58); p.Outline(Ink);
            return p;
        });
        /// <summary>El pie (repta con dos posturas).</summary>
        public static Sprite SnailFoot(int f) => Make("pie" + f, 32f, new Vector2(0.44f, 0f), () =>
        {
            var p = new Pix(136, 24); var c = H(0xc4b070);
            p.Ball(62, 9 + f, 60, 9 + f, c, false); p.Rect(6, 1, 112, 4, Pix.Mul(c, 0.72f));
            for (int i = 0; i < 13; i++) p.Rect(8 + i * 9 + f * 4, 1, 4, 2, Pix.Mul(c, 0.5f));
            for (int i = 0; i < 18; i++) p.Rect(10 + i * 37 % 104, 7 + i * 5 % 7, 2, 1, Pix.Mul(c, 1.25f));
            p.Outline(Ink);
            return p;
        });
        public static Sprite SnailHead() => Make("cabeza", 32f, new Vector2(0.3f, 0f), () =>
        {
            var p = new Pix(40, 54); var c = H(0xc4b070);
            p.Ball(17, 22, 14, 21, c, false); p.Ball(23, 34, 13, 12, c, false);
            p.Line(24, 28, 34, 27, H(0x5e4a24), 2); p.Line(33, 28, 35, 31, H(0x5e4a24), 2);
            p.Rect(10, 14, 2, 3, Pix.Mul(c, 1.25f)); p.Rect(16, 9, 2, 3, Pix.Mul(c, 1.25f)); p.Outline(Ink);
            return p;
        });
        public static Sprite SnailEye() => Make("ojocaracol", 32f, new Vector2(0.5f, 0f), () =>
        {
            var p = new Pix(16, 34); var c = H(0xc4b070);
            p.Rect(6, 0, 4, 22, c); p.Rect(6, 0, 1, 22, Pix.Mul(c, 1.25f));
            p.Ellipse(8, 26, 6, 6, Bone); p.Rect(9, 24, 3, 5, Ink); p.Rect(2, 27, 11, 5, Pix.Mul(c, 0.85f));   // párpado: va con sueño
            p.Outline(Ink);
            return p;
        });
        public static Sprite Slime(int v) => Make("baba" + v, 32f, new Vector2(0.5f, 0.5f), () =>
        {
            var p = new Pix(16, 5);
            p.Rect(0, 1, 16, 2, Pix.Hex(0xc8e89a, 150)); p.Rect(2 + v * 3, 3, 5, 1, Pix.Hex(0xf4ffdc, 200)); p.Rect(9 - v, 2, 3, 1, Pix.Hex(0xffffff, 220));
            return p;
        });

        // ---------------------------------------------------------------- voces
        private static readonly Dictionary<string, AudioClip> clips = new();
        private static AudioSource voice;
        public static void Say(string who, float volume = 1f, float pitch = 1f)
        {
            float v = volume * PlayerPrefs.GetFloat("opt_master", 0.8f) * PlayerPrefs.GetFloat("opt_sfx", 0.8f);
            if (Application.isBatchMode || v <= 0.001f) return;
            if (!clips.TryGetValue(who, out var c) || c == null) clips[who] = c = Voice(who);
            if (voice == null) { var go = new GameObject("[Voz de los bichos]"); UnityEngine.Object.DontDestroyOnLoad(go); voice = go.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 0f; }
            voice.pitch = pitch;
            voice.PlayOneShot(c, v);
        }

        private static AudioClip Voice(string who)
        {
            var d = Render(who);
            var clip = AudioClip.Create("bicho_" + who, d.Length, 1, 22050, false);
            clip.SetData(d, 0);
            return clip;
        }

        /// <summary>Maullido de monstruo, gaviota y gorgoteo. (Pública para la prueba de sonido.)</summary>
        public static float[] Render(string who)
        {
            const int rate = 22050;
            float secs = who == "gato" ? 1.7f : who == "gaviota" ? 1.25f : who == "caracol" ? 0.5f : 1.5f;
            var d = new float[(int)(rate * secs)]; var rng = new System.Random(5);
            float ph = 0f, lp = 0f, bp1 = 0f, bp2 = 0f, bq1 = 0f, bq2 = 0f, top = 0.001f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)rate, k = t / secs, f, env, form1, form2, noise = (float)rng.NextDouble() * 2f - 1f, rough;
                if (who == "gato")
                {   // «mmmrrrIAAAooou», grave y enorme
                    f = k < 0.3f ? Mathf.Lerp(120f, 250f, k / 0.3f) : Mathf.Lerp(250f, 105f, (k - 0.3f) / 0.7f);
                    form1 = k < 0.3f ? Mathf.Lerp(300f, 950f, k / 0.3f) : Mathf.Lerp(950f, 380f, (k - 0.3f) / 0.7f); form2 = Mathf.Lerp(2300f, 800f, k);
                    env = Mathf.Min(1f, t / 0.12f) * Mathf.Pow(1f - k, 0.6f); rough = 1f + 0.35f * Mathf.Sin(t * 2f * Mathf.PI * 27f) * (1f - k);
                }
                else if (who == "gaviota")
                {   // tres graznidos
                    float q = Mathf.Repeat(t, 0.4f) / 0.4f; f = Mathf.Lerp(1250f, 780f, q) * (t < 0.4f ? 1.15f : 1f); form1 = 1500f; form2 = 2800f;
                    env = Mathf.Sin(Mathf.Min(1f, q * 1.25f) * Mathf.PI); rough = 1f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * 70f);
                }
                else if (who == "caracol") { f = Mathf.Lerp(150f, 95f, k); form1 = 420f; form2 = 900f; env = Mathf.Sin(k * Mathf.PI) * 0.8f; rough = 1f; }
                else
                {   // el del fondo: gorgoteo con burbujas
                    f = 52f + 9f * Mathf.Sin(t * 11f); form1 = 260f + 160f * Mathf.Sin(t * 19f); form2 = 600f + 250f * Mathf.Sin(t * 31f);
                    env = Mathf.Min(1f, t / 0.2f) * (1f - k) * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 23f))); rough = 1f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 14f);
                }
                ph += f / rate; ph -= Mathf.Floor(ph);
                float x = (ph * 2f - 1f) * rough + noise * (who == "gato" ? 0.12f : 0.2f);
                // dos resonadores: la garganta
                float w1 = 2f * Mathf.PI * form1 / rate, w2 = 2f * Mathf.PI * form2 / rate;
                float y1 = x + 2f * 0.972f * Mathf.Cos(w1) * bp1 - 0.945f * bp2; bp2 = bp1; bp1 = y1;
                float y2 = x + 2f * 0.965f * Mathf.Cos(w2) * bq1 - 0.931f * bq2; bq2 = bq1; bq1 = y2;
                lp += (y1 * 0.7f + y2 * 0.35f - lp) * 0.6f;
                d[i] = lp * env; top = Mathf.Max(top, Mathf.Abs(d[i]));
            }
            for (int i = 0; i < d.Length; i++) d[i] = (float)Math.Tanh(d[i] / top * 1.6f) * 0.8f;
            return d;
        }
    }
}
