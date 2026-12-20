using System.Collections.Generic;

namespace Ratms.World.Scenery
{
    /// <summary>0.90 — Qué escenario lleva cada ambiente (uno por ambiente, creado una vez).</summary>
    public static class SceneryThemes
    {
        private static Dictionary<BiomeType, SceneryTheme> all;

        public static IEnumerable<SceneryTheme> All()
        {
            yield return new ThemeMeadow(); yield return new ThemeSewer(); yield return new ThemeKitchen(); yield return new ThemeDump();
            yield return new ThemeArctic(); yield return new ThemeDesert(); yield return new ThemeGraveyard(); yield return new ThemeFactory();
            yield return new ThemeHemicycle(); yield return new ThemeBar(); yield return new ThemeFair();
        }

        /// <summary>El escenario de un ambiente (o null si aún no tiene: se pinta como antes).</summary>
        public static SceneryTheme For(BiomeType t)
        {
            if (all == null) { all = new Dictionary<BiomeType, SceneryTheme>(); foreach (var th in All()) all[th.Type] = th; }
            return all.TryGetValue(t, out var r) ? r : null;
        }
    }
}
