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
        private static readonly Dictionary<string, (double ms, int n, long bytes)> acc = new();
        /// <summary>0.95: memoria reservada en cada parte (la "basura" que luego recoge el GC).</summary>
        /// <remarks>GC.GetAllocatedBytesForCurrentThread devuelve 0 en el Mono de Unity: se mira cuánto crece el montón
        /// (si el GC salta a mitad, la cuenta sale negativa y no se suma).</remarks>
        private static long Allocated() => UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();

        public readonly struct Scope : System.IDisposable
        {
            private readonly string key;
            private readonly long start, bytes0;
            public Scope(string key) { this.key = key; bytes0 = Allocated(); start = Stopwatch.GetTimestamp(); }
            public void Dispose()
            {
                if (key == null) return;
                double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                long b = System.Math.Max(0L, Allocated() - bytes0);
                acc.TryGetValue(key, out var v);
                acc[key] = (v.ms + ms, v.n + 1, v.bytes + b);
            }
        }

        public static Scope Time(string key) => On ? new Scope(key) : default;

        public static void Reset() => acc.Clear();

        public static string Report() => Report(false, 0, 40);

        /// <summary>Reparto: por tiempo o (0.95) por memoria, en KB por fotograma si se dan los fotogramas.</summary>
        public static string Report(bool byBytes, int frames, int max = 40)
        {
            var sb = new System.Text.StringBuilder();
            var list = new List<KeyValuePair<string, (double ms, int n, long bytes)>>(acc);
            if (byBytes) list.Sort((a, b) => b.Value.bytes.CompareTo(a.Value.bytes));
            else list.Sort((a, b) => b.Value.ms.CompareTo(a.Value.ms));
            int shown = 0;
            foreach (var kv in list)
            {
                if (shown++ >= max || (byBytes && kv.Value.bytes <= 0)) break;
                if (byBytes)
                    sb.Append($"\n      {kv.Key}: {kv.Value.bytes / 1024.0 / System.Math.Max(1, frames):F2} KB/fotograma · {kv.Value.ms / System.Math.Max(1, frames):F3} ms/fotograma · {kv.Value.n} llamadas");
                else
                    sb.Append($"\n      {kv.Key}: {kv.Value.ms:F1} ms en total · {kv.Value.n} veces · {kv.Value.ms / kv.Value.n:F2} ms cada una");
            }
            return sb.ToString();
        }
    }
}
