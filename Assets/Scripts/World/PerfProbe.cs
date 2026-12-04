using System.Collections.Generic;
using System.Diagnostics;

namespace Ratms.World
{
    /// <summary>
    ///  0.83 — CRONÓMETRO DE PARTES DEL JUEGO para la prueba de rendimiento.
    ///  Uso: <c>using (PerfProbe.Time("Cráter")) { ... }</c> al principio de un
    ///  método. Solo mide si <see cref="On"/> está encendido (lo enciende la
    ///  prueba <c>-Role perf</c>); apagado no cuesta casi nada.
    ///  <see cref="Report"/> devuelve el total y las veces de cada parte.
    /// </summary>
    public static class PerfProbe
    {
        public static bool On;
        private static readonly Dictionary<string, (double ms, int n)> acc = new();

        public readonly struct Scope : System.IDisposable
        {
            private readonly string key;
            private readonly long start;
            public Scope(string key) { this.key = key; start = Stopwatch.GetTimestamp(); }
            public void Dispose()
            {
                if (key == null) return;
                double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                acc.TryGetValue(key, out var v);
                acc[key] = (v.ms + ms, v.n + 1);
            }
        }

        public static Scope Time(string key) => On ? new Scope(key) : default;

        public static void Reset() => acc.Clear();

        public static string Report()
        {
            var sb = new System.Text.StringBuilder();
            var list = new List<KeyValuePair<string, (double ms, int n)>>(acc);
            list.Sort((a, b) => b.Value.ms.CompareTo(a.Value.ms));
            foreach (var kv in list)
                sb.Append($"\n      {kv.Key}: {kv.Value.ms:F1} ms en total · {kv.Value.n} veces · {kv.Value.ms / kv.Value.n:F2} ms cada una");
            return sb.ToString();
        }
    }
}
