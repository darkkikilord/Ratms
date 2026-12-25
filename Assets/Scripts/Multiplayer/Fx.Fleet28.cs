using UnityEngine;

namespace Ratms.Networking
{
    public partial class Fx
    {
        /// <summary>0.99.28 — El estampido del reactor: dos aros que se abren y aire empujado a los lados.</summary>
        public static void SonicBoom(Vector2 at)
        {
            for (int i = 0; i < 2; i++)
            {
                ref var r = ref I.New(at, Vector2.zero, 0.45f + i * 0.2f, Ring());
                r.s0 = 0.4f; r.s1 = 5f + i * 2.5f; r.c0 = new Color(1f, 1f, 1f, 0.7f - i * 0.25f); r.c1 = new Color(0.8f, 0.9f, 1f, 0f);
            }
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                ref var p = ref I.New(at + d * 0.8f, d * Random.Range(4f, 7f), Random.Range(0.4f, 0.7f), Cloud(Random.Range(0, 4)));
                p.drag = 3f; p.s0 = 0.3f; p.s1 = 0.9f; p.c0 = new Color(1f, 1f, 1f, 0.5f); p.c1 = new Color(1f, 1f, 1f, 0f);
            }
        }
    }
}
