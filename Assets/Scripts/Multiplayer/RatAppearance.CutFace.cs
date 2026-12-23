using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.3 — LA CARA DEL CORTE. Antes los píxeles del corte salían al azar entre
    ///  sangre y carne. Ahora se ordenan como un corte de verdad: el HUESO en el
    ///  centro (con su tuétano), CARNE viva alrededor, borde de SANGRE, una segunda
    ///  fila empapada por dentro y la punta del hueso ASTILLADA asomando.
    /// </summary>
    public partial class RatAppearance
    {
        /// <param name="cut">Píxeles de este trozo que tocan a otro.</param>
        /// <param name="mine">¿Este píxel es de este trozo?</param>
        /// <param name="ribs">Torso: además, costillas a intervalos.</param>
        private static void PaintCut(byte[] pm, sbyte[] ps, List<int> cut, System.Func<int, bool> mine, bool ribs)
        {
            if (cut.Count == 0) return;
            float mx = 0f, my = 0f;
            foreach (int i in cut) { mx += i % S; my += i / S; }
            mx /= cut.Count; my /= cut.Count;
            float reach = 0.5f;
            foreach (int i in cut) reach = Mathf.Max(reach, Dist(i));

            // Segunda fila: el pelo pegado al corte queda empapado
            foreach (int i in cut)
                foreach (int j in new[] { i - 1, i + 1, i - S, i + S })
                    if (j >= 0 && j < S * S && mine(j) && !cut.Contains(j) && (j * 7 + i) % 3 != 0) { pm[j] = Blood; ps[j] = -1; }

            int core = cut[0];
            foreach (int i in cut)
            {
                float d = Dist(i) / reach;
                if (Dist(i) < Dist(core)) core = i;
                if (d < 0.30f) { pm[i] = Bone; ps[i] = 1; }
                else if (d < 0.62f) { pm[i] = Pink; ps[i] = 0; }
                else if (d < 0.85f) { pm[i] = Red; ps[i] = 0; }
                else { pm[i] = Blood; ps[i] = -1; }
                if (ribs && d > 0.35f && (i % S + i / S) % 4 == 0) { pm[i] = Bone; ps[i] = 0; }
            }
            if (cut.Count < 3) return;

            // La punta del hueso, hacia fuera (al lado contrario del centro del trozo)
            float gx = 0f, gy = 0f; int n = 0;
            for (int i = 0; i < S * S; i++) if (mine(i)) { gx += i % S; gy += i / S; n++; }
            if (n == 0) return;
            Vector2 dir = new Vector2(mx - gx / n, my - gy / n);
            if (dir.sqrMagnitude < 0.25f) return;
            dir.Normalize();
            pm[core] = Red; ps[core] = -1;   // tuétano
            for (int k = 1; k <= 3; k++)
            {
                int x = Mathf.RoundToInt(core % S + dir.x * k), y = Mathf.RoundToInt(core / S + dir.y * k);
                if (x < 1 || y < 1 || x >= S - 1 || y >= S - 1) break;
                int i = y * S + x;
                if (mine(i)) continue;
                pm[i] = k == 3 ? Blood : Bone; ps[i] = (sbyte)(k == 1 ? 1 : 0);
            }

            float Dist(int i) { float dx = i % S - mx, dy = i / S - my; return Mathf.Sqrt(dx * dx + dy * dy); }
        }
    }
}
