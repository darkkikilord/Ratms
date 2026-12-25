using Ratms.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ratms.Networking
{
    /// <summary>0.99.21 — Gas ardiendo, agua con corriente, pedruscos de los derrumbes y espuma viva.</summary>
    public partial class Fx
    {
        /// <summary>Pruebas: pedruscos soltados y goterones de espuma.</summary>
        public static int Boulders, FoamDrips;

        /// <summary>La nube de gas prende: bola verde que se vuelve naranja.</summary>
        public static void GasFire(Vector2 at, float r)
        {
            var fx = I;
            for (int i = 0; i < 9; i++)
            {
                Vector2 d = Random.insideUnitCircle;
                ref var p = ref fx.New(at + d * r * 0.6f, d * 2.4f + Vector2.up * 0.8f, Random.Range(0.35f, 0.7f), Cloud(i)); Shine(ref p);
                p.drag = 2.2f; p.gravity = -1.2f; p.s0 = r * 0.5f; p.s1 = r * Random.Range(0.9f, 1.3f); p.rot = Random.Range(0f, 360f); p.spin = Random.Range(-90f, 90f);
                p.c0 = new Color(0.85f, 1f, 0.45f, 1f); p.cm = new Color(1f, 0.62f, 0.12f, 0.95f); p.c1 = new Color(0.5f, 0.12f, 0.02f, 0f); p.midT = 0.35f; if (i == 0) p.light = r * 3f;
            }
            for (int i = 0; i < 3; i++)
            {
                ref var p = ref fx.New(at + Random.insideUnitCircle * r * 0.5f, Vector2.up * Random.Range(0.8f, 1.5f), Random.Range(0.9f, 1.5f), Cloud(i + 3));
                p.drag = 1f; p.wind = 0.4f; p.s0 = r * 0.4f; p.s1 = r * 1.1f; p.c0 = new Color(0.2f, 0.2f, 0.18f, 0.55f); p.c1 = new Color(0.2f, 0.2f, 0.18f, 0f); p.rot = Random.Range(0f, 360f);
            }
            Sparks(at, 8, new Color(1f, 0.85f, 0.3f, 1f), 2f, 5f);
        }

        /// <summary>Chispazos que saltan por toda la superficie del agua.</summary>
        public static void WaterShock(Vector2[] at)
        {
            var fx = I;
            for (int k = 0; k < 4; k++)
            {
                int pass = k;
                fx.Later(k * 0.11f, () =>
                {
                    for (int i = pass; i < at.Length; i += 2)
                    {
                        Vector2 a = at[i]; float ang = Random.Range(20f, 160f);
                        for (int s = 0; s < 4; s++)   // un rayito a codos
                        {
                            Vector2 d = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)); float len = Random.Range(0.12f, 0.26f);
                            for (float q = 0f; q < len; q += 1f / 20f)
                            {
                                ref var p = ref fx.New(a + d * q, Vector2.zero, 0.12f, square, 230); Shine(ref p);
                                p.s0 = p.s1 = 2f / 32f; p.c0 = s < 2 ? Color.white : new Color(0.55f, 0.85f, 1f, 1f); p.c1 = p.c0; if (q == 0f && s == 0) p.light = 1.2f;
                            }
                            a += d * len; ang += Random.Range(-75f, 75f);
                        }
                    }
                });
            }
            for (int i = 0; i < at.Length; i += 3) Sparks(at[i], 3, new Color(0.7f, 0.92f, 1f, 1f), 1.5f, 4f);
        }

        /// <summary>
        ///  Pedruscos del derrumbe: grandes, medianos y chinas. Los grandes se parten en dos al dar en el suelo.
        /// </summary>
        public static void Rubble(Vector2 at, float k, Color32 dirt)
        {
            var fx = I; if (fx.count > 1300) return;
            int big = Mathf.RoundToInt(1f + 2f * k);
            for (int i = 0; i < big; i++)
            {
                int side = Random.value < 0.5f ? -1 : 1; float size = Random.Range(0.22f, 0.4f) * (0.7f + 0.5f * k); Vector2 from = at + new Vector2(Random.Range(-0.4f, 0.4f), size);
                Boulders++;
                // Las dos mitades salen cada una por su lado
                for (int h = -1; h <= 1; h += 2)
                    Stone(from + Vector2.right * h * size * 0.3f, new Vector2(h * Random.Range(1f, 2.6f) + side, Random.Range(1.6f, 3.6f)), size, Random.Range(1.6f, 2.8f), dirt, i + h + 1, 2);
            }
            for (int i = 0; i < 4 + Mathf.RoundToInt(6f * k); i++)
                Stone(at + new Vector2(Random.Range(-0.6f, 0.6f), 0.1f), new Vector2(Random.Range(-3.4f, 3.4f), Random.Range(1.5f, 5f)), Random.Range(0.06f, 0.15f), Random.Range(0.8f, 1.8f), dirt, i, 1);
        }

        private static void Stone(Vector2 at, Vector2 vel, float size, float life, Color32 dirt, int art, int bounces)
        {
            ref var p = ref I.New(at, vel, life, Rock(art), GibOrder);
            p.gravity = 13f; p.s0 = p.s1 = size * 3.4f; p.rot = Random.Range(0, 4) * 90f; p.spin = -vel.x * 130f; p.collides = true; p.bounces = bounces; p.restitution = 0.3f; p.sticks = true; p.fadeLate = true;
            float s = Random.Range(0.85f, 1.2f); p.c0 = new Color(dirt.r / 255f * s, dirt.g / 255f * s, dirt.b / 255f * s, 1f); p.c1 = p.c0;
        }

        /// <summary>Hilillos de tierra que caen un momento antes del derrumbe.</summary>
        public static void CollapseWarning(Vector2 at, float w, Color32 dirt)
        {
            var fx = I; Color d = DustColor(dirt, 1.2f);
            for (int i = 0; i < 16; i++)
            {
                ref var p = ref fx.New(at + new Vector2(Random.Range(-w, w), Random.Range(-0.3f, 0.6f)), new Vector2(0f, -0.4f), Random.Range(0.4f, 0.8f), square, GibOrder);
                p.gravity = 8f; p.s0 = p.s1 = Random.Range(1f, 2.4f) / 32f; p.c0 = d; p.c1 = d; p.fadeLate = true;
            }
        }

        private static Sprite foamBubble;
        /// <summary>La espuma viva: burbujas que se hinchan en el borde y revientan, y goterones que cuelgan.</summary>
        public static void FoamLive(Vector2 center, float r)
        {
            var fx = I;
            if (foamBubble == null)
            {
                var b = new World.Scenery.Pix(15, 15); b.Ball(7, 7, 7, 7, World.Scenery.Pix.Hex(0xf6ebbe), false); b.Rect(4, 9, 2, 2, World.Scenery.Pix.Hex(0xffffff)); b.Set(6, 11, World.Scenery.Pix.Hex(0xffffff));
                foamBubble = World.Scenery.SceneryTex.Sprite(b, 32f, new Vector2(0.5f, 0.5f));
            }
            for (int i = 0; i < 22; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f); Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a)), at = center;
                float q = 0f; while (q < r * 2.2f && DestructibleTerrain.IsSolidAtWorld(center + d * q)) q += 0.06f;
                if (q >= r * 2.2f || q < 0.1f || !DestructibleTerrain.IsFoamAt(center + d * (q - 0.09f))) continue; at = center + d * q;   // solo del borde de la espuma, no a través de la roca
                ref var p = ref fx.New(at, d * Random.Range(0.02f, 0.2f), Random.Range(0.3f, 0.9f), foamBubble, GibOrder);
                p.drag = 2f; p.s0 = 0.2f; p.s1 = Random.Range(0.6f, 1.25f); p.fadeLate = true;
                if (d.y > -0.3f || i % 2 != 0) continue;
                // Goterón: cuelga del borde de abajo y se escurre despacio
                FoamDrips++;
                ref var g = ref fx.New(at, Vector2.down * 0.15f, Random.Range(0.9f, 1.6f), foamBubble, GibOrder);
                g.gravity = 1.6f; g.drag = 1.4f; g.s0 = 0.5f; g.s1 = 0.28f; g.stretch = 0.25f; g.fadeLate = true; g.collides = true; g.sticks = true;
            }
        }
    }
}
