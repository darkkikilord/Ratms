using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>0.99.20 — FUEGOS ARTIFICIALES DE VERDAD: coronas dobles, palmeras que caen y, a veces, una rata, un queso o una calavera dibujados en el cielo.</summary>
    public partial class Fx
    {
        private static readonly string[][] SkyArt =
        {
            new[] { ".AA.....AA.", "ABBA...ABBA", "ABBAAAAABBA", ".AAAAAAAAA.", "..ACAAACA..", "..AAAAAAA..", "...AABAA...", "....ABA...." },   // rata
            new[] { ".......BB..", ".....BBAAB.", "...BBAAAAAB", ".BBAACAAAAB", "BBBBBBBBBBB", "BAAAAACAAAB", "BACAAAAAACB", "BBBBBBBBBBB" },   // queso
            new[] { "..AAAAAAA..", ".AAAAAAAAA.", "AACCAAACCAA", "AACCAAACCAA", ".AAAACAAAA.", "..AAAAAAA..", "...A.A.A...", "...A.A.A..." },   // calavera
        };

        /// <summary>La estela del cohete al subir: brasas que se quedan colgando.</summary>
        public static void RocketEmbers(Vector2 at)
        {
            for (int i = 0; i < 3; i++)
            {
                ref var p = ref I.New(at + Random.insideUnitCircle * 0.05f, Random.insideUnitCircle * 0.5f + Vector2.down * 0.6f, Random.Range(0.45f, 0.9f), square); Shine(ref p);
                p.gravity = 1.6f; p.drag = 2f; p.s0 = Random.Range(1.4f, 2.4f) / 32f; p.s1 = 0.01f; p.flicker = 0.7f;
                p.c0 = new Color(1f, 0.92f, 0.6f); p.cm = new Color(1f, 0.55f, 0.15f, 0.9f); p.c1 = new Color(0.7f, 0.12f, 0.05f, 0f); p.midT = 0.35f;
            }
            Ratms.World.GameLights.Add(at, 2.6f, new Color(1f, 0.7f, 0.35f), 1.1f);
        }

        /// <summary>El estallido grande.</summary>
        public static void FireworkBloom(Vector2 at, Color[] cols)
        {
            var fx = I; Color a = cols[Random.Range(0, cols.Length)], b = cols[Random.Range(0, cols.Length)];
            Ratms.World.GameLights.Flash(at, 11f, 0.9f, Color.Lerp(a, Color.white, 0.4f), 2.6f);
            ref var f = ref fx.New(at, Vector2.zero, 0.22f, soft); Shine(ref f); f.s0 = 1.2f; f.s1 = 3.4f; f.c0 = new Color(1f, 1f, 0.95f, 0.95f); f.c1 = new Color(a.r, a.g, a.b, 0f);
            // Dos coronas redondas, una dentro de otra
            for (int ring = 0; ring < 2; ring++)
            {
                int n = ring == 0 ? 46 : 26; float sp = ring == 0 ? 8.6f : 4.6f, off = Random.value * 6.28f; var c = ring == 0 ? a : b;
                for (int i = 0; i < n; i++)
                {
                    float an = off + i * Mathf.PI * 2f / n; var v = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * sp * Random.Range(0.95f, 1.05f);
                    Spark(at, v, c, Random.Range(0.9f, 1.35f), 2.4f / 32f, 1.9f, 2.4f);
                }
            }
            // Palmera: brazos de oro que caen despacio
            for (int arm = 0; arm < 9; arm++)
            {
                float an = (arm + Random.value * 0.6f) * Mathf.PI * 2f / 9f; var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an) + 0.25f);
                for (int i = 0; i < 7; i++) Spark(at, d * (3f + i * 0.75f), new Color(1f, 0.82f, 0.42f), 1.3f + i * 0.08f, 2f / 32f, 1.5f, 3.2f, 0.8f);
            }
        }

        /// <summary>Un dibujo hecho de chispas que se abre en el cielo, se queda un momento y se deshace.</summary>
        public static void FireworkPicture(Vector2 at, int which, Color main, Color second)
        {
            var art = SkyArt[Mathf.Abs(which) % SkyArt.Length]; int h = art.Length, w = art[0].Length;
            Ratms.World.GameLights.Flash(at, 9f, 1.2f, main, 2f);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                char c = art[y][x]; if (c == '.' || c == 'C') continue;
                for (int k = 0; k < 2; k++)
                {
                    var goal = new Vector2(x - (w - 1) * 0.5f, (h - 1) * 0.5f - y) * 0.42f + Random.insideUnitCircle * 0.07f;
                    const float drag = 4.2f;   // con este rozamiento llega justo a su sitio y se para
                    ref var p = ref I.New(at, goal * drag, Random.Range(1.5f, 2f), square); Shine(ref p);
                    p.drag = drag; p.gravity = 0.35f; p.s0 = 3f / 32f; p.s1 = 1.2f / 32f; p.flicker = 0.35f;
                    var col = c == 'A' ? main : second; p.c0 = Color.white; p.cm = col; p.c1 = new Color(col.r, col.g, col.b, 0f); p.midT = 0.12f;
                }
            }
        }

        /// <summary>Lo que suelta cada estrella al reventar: un crisantemo pequeño de su color.</summary>
        public static void FireworkStarPop(Vector2 at, Color c)
        {
            Ratms.World.GameLights.Flash(at, 3.6f, 0.3f, c, 1.6f); float off = Random.value * 6.28f;
            for (int i = 0; i < 16; i++) { float an = off + i * Mathf.PI / 8f; Spark(at, new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * Random.Range(3.4f, 4.4f), i % 2 == 0 ? c : Color.Lerp(c, Color.white, 0.6f), Random.Range(0.4f, 0.7f), 2f / 32f, 3f, 3f); }
        }

        /// <summary>Racha de aire que se queda atrás al caer a plomo.</summary>
        public static void AirStreak(Vector2 at)
        {
            ref var p = ref I.New(at + new Vector2(Random.Range(-0.55f, 0.55f), Random.Range(-0.3f, 0.6f)), Vector2.up * Random.Range(1f, 3f), Random.Range(0.18f, 0.32f), square);
            p.s0 = 1.6f / 32f; p.s1 = 0.6f / 32f; p.stretch = 1.6f; p.c0 = new Color(1f, 1f, 1f, 0.75f); p.c1 = new Color(0.85f, 0.95f, 1f, 0f);
        }

        private static void Spark(Vector2 at, Vector2 v, Color c, float life, float size, float drag, float gravity, float flick = 0.45f)
        {
            ref var p = ref I.New(at, v, life, square); Shine(ref p);
            p.drag = drag; p.gravity = gravity; p.wind = 0.3f; p.s0 = size; p.s1 = size * 0.4f; p.stretch = 0.5f; p.flicker = flick;
            p.c0 = Color.Lerp(c, Color.white, 0.55f); p.cm = c; p.c1 = new Color(c.r * 0.6f, c.g * 0.35f, c.b * 0.35f, 0f); p.midT = 0.3f;
        }
    }
}
