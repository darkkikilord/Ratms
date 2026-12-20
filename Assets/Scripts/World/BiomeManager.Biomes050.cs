using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  0.50 — LOS 7 AMBIENTES NUEVOS: colores del terreno, del agua y del cielo.
    ///  Las siluetas del fondo, lo que cuelga del cielo y la decoración del
    ///  terreno de cada uno están en <see cref="BiomeArt050"/> y
    ///  <c>TerrainDecorator.Biomes050.cs</c>.
    /// </summary>
    public partial class BiomeManager
    {
        /// <summary>Nombre en el menú de cada ambiente (español; se traduce al mostrarlo).</summary>
        public static string NameOf(BiomeType t) => t switch
        {
            BiomeType.Meadow => "Pradera",
            BiomeType.Sewer => "Alcantarilla",
            BiomeType.Kitchen => "Cocina gigante",
            BiomeType.Dump => "Vertedero",
            BiomeType.Arctic => "Ártico",
            BiomeType.Desert => "Desierto",
            BiomeType.Graveyard => "Cementerio",
            BiomeType.Factory => "Fábrica",
            BiomeType.Hemicycle => "Hemiciclo",
            BiomeType.Bar => "Almacén del bar",
            BiomeType.Fair => "Feria abandonada",
            _ => "?",
        };

        public const int BiomeCount = 11;

        private static BiomeDefinition BuildKitchen() => new BiomeDefinition
        {
            biomeName = "Cocina gigante", type = BiomeType.Kitchen,
            // Encimera de pan y queso con mantel de cuadros por encima
            grassColor = new Color32(196, 46, 46, 255), grassOutlineColor = new Color32(246, 240, 228, 255),
            dirtColor = new Color32(214, 170, 110, 255), dirtColorMid = new Color32(186, 140, 84, 255), dirtColorDark = new Color32(146, 102, 56, 255),
            // Agua del fregadero con jabón
            waterColor = new Color(0.55f, 0.72f, 0.78f, 0.9f), waterDeepColor = new Color(0.32f, 0.46f, 0.55f, 1f),
            foamColor = new Color(1f, 1f, 1f, 1f), foamAccentColor = new Color(0.9f, 0.95f, 1f, 0.95f),
            // Pared de azulejos cálida
            skyTop = new Color(0.86f, 0.8f, 0.66f, 1f), skyBottom = new Color(0.96f, 0.9f, 0.76f, 1f),
            hasClouds = false,
            silhouetteFar = new Color(0.62f, 0.45f, 0.3f, 0.75f), silhouetteNear = new Color(0.38f, 0.26f, 0.18f, 0.92f),
            parallaxStyle = ParallaxStyle.Buildings,
        };

        private static BiomeDefinition BuildDump() => new BiomeDefinition
        {
            biomeName = "Vertedero", type = BiomeType.Dump,
            grassColor = new Color32(104, 96, 58, 255), grassOutlineColor = new Color32(150, 140, 80, 255),
            dirtColor = new Color32(96, 86, 72, 255), dirtColorMid = new Color32(76, 67, 56, 255), dirtColorDark = new Color32(52, 46, 38, 255),
            waterColor = new Color(0.32f, 0.3f, 0.16f, 0.95f), waterDeepColor = new Color(0.14f, 0.13f, 0.06f, 1f),
            foamColor = new Color(0.8f, 0.78f, 0.6f, 0.9f), foamAccentColor = new Color(0.6f, 0.58f, 0.4f, 0.85f),
            skyTop = new Color(0.5f, 0.47f, 0.42f, 1f), skyBottom = new Color(0.86f, 0.68f, 0.44f, 1f),
            hasClouds = true, cloudColor = new Color(0.52f, 0.46f, 0.38f, 0.8f), cloudDensity = 0.6f,
            silhouetteFar = new Color(0.45f, 0.4f, 0.34f, 0.7f), silhouetteNear = new Color(0.24f, 0.21f, 0.18f, 0.93f),
            parallaxStyle = ParallaxStyle.Hills,
        };

        private static BiomeDefinition BuildArctic() => new BiomeDefinition
        {
            biomeName = "Ártico", type = BiomeType.Arctic,
            grassColor = new Color32(236, 244, 252, 255), grassOutlineColor = new Color32(255, 255, 255, 255),
            dirtColor = new Color32(146, 176, 204, 255), dirtColorMid = new Color32(112, 142, 174, 255), dirtColorDark = new Color32(78, 102, 134, 255),
            waterColor = new Color(0.16f, 0.36f, 0.56f, 0.95f), waterDeepColor = new Color(0.04f, 0.12f, 0.26f, 1f),
            foamColor = new Color(1f, 1f, 1f, 1f), foamAccentColor = new Color(0.8f, 0.92f, 1f, 0.95f),
            skyTop = new Color(0.12f, 0.2f, 0.42f, 1f), skyBottom = new Color(0.66f, 0.8f, 0.92f, 1f),
            hasClouds = true, cloudColor = new Color(0.92f, 0.96f, 1f, 0.7f), cloudDensity = 0.35f,
            silhouetteFar = new Color(0.72f, 0.82f, 0.92f, 0.7f), silhouetteNear = new Color(0.52f, 0.66f, 0.82f, 0.92f),
            parallaxStyle = ParallaxStyle.Hills,
        };

        private static BiomeDefinition BuildDesert() => new BiomeDefinition
        {
            biomeName = "Desierto", type = BiomeType.Desert,
            grassColor = new Color32(236, 204, 138, 255), grassOutlineColor = new Color32(252, 230, 172, 255),
            dirtColor = new Color32(214, 170, 112, 255), dirtColorMid = new Color32(190, 146, 92, 255), dirtColorDark = new Color32(150, 108, 64, 255),
            waterColor = new Color(0.12f, 0.6f, 0.62f, 0.92f), waterDeepColor = new Color(0.04f, 0.3f, 0.36f, 1f),
            foamColor = new Color(1f, 1f, 1f, 1f), foamAccentColor = new Color(0.8f, 1f, 0.95f, 0.9f),
            skyTop = new Color(0.3f, 0.56f, 0.9f, 1f), skyBottom = new Color(0.98f, 0.84f, 0.58f, 1f),
            hasClouds = false,
            silhouetteFar = new Color(0.86f, 0.66f, 0.44f, 0.65f), silhouetteNear = new Color(0.66f, 0.44f, 0.26f, 0.9f),
            parallaxStyle = ParallaxStyle.Hills,
        };

        private static BiomeDefinition BuildGraveyard() => new BiomeDefinition
        {
            biomeName = "Cementerio", type = BiomeType.Graveyard,
            grassColor = new Color32(84, 92, 58, 255), grassOutlineColor = new Color32(126, 132, 80, 255),
            dirtColor = new Color32(72, 56, 50, 255), dirtColorMid = new Color32(56, 43, 39, 255), dirtColorDark = new Color32(38, 28, 26, 255),
            waterColor = new Color(0.1f, 0.2f, 0.18f, 0.95f), waterDeepColor = new Color(0.03f, 0.07f, 0.07f, 1f),
            foamColor = new Color(0.7f, 0.8f, 0.75f, 0.85f), foamAccentColor = new Color(0.45f, 0.6f, 0.55f, 0.8f),
            skyTop = new Color(0.08f, 0.07f, 0.17f, 1f), skyBottom = new Color(0.36f, 0.28f, 0.42f, 1f),
            hasClouds = true, cloudColor = new Color(0.28f, 0.24f, 0.34f, 0.85f), cloudDensity = 0.5f,
            silhouetteFar = new Color(0.2f, 0.17f, 0.28f, 0.85f), silhouetteNear = new Color(0.09f, 0.08f, 0.13f, 0.96f),
            parallaxStyle = ParallaxStyle.Hills,
        };

        private static BiomeDefinition BuildFactory() => new BiomeDefinition
        {
            biomeName = "Fábrica", type = BiomeType.Factory,
            grassColor = new Color32(142, 80, 44, 255), grassOutlineColor = new Color32(194, 122, 60, 255),
            dirtColor = new Color32(112, 106, 100, 255), dirtColorMid = new Color32(88, 84, 80, 255), dirtColorDark = new Color32(60, 57, 54, 255),
            waterColor = new Color(0.1f, 0.12f, 0.09f, 0.96f), waterDeepColor = new Color(0.03f, 0.04f, 0.03f, 1f),
            foamColor = new Color(0.75f, 0.55f, 0.9f, 0.8f), foamAccentColor = new Color(0.4f, 0.8f, 0.7f, 0.75f),   // aceite irisado
            skyTop = new Color(0.36f, 0.34f, 0.33f, 1f), skyBottom = new Color(0.82f, 0.56f, 0.32f, 1f),
            hasClouds = true, cloudColor = new Color(0.34f, 0.32f, 0.3f, 0.88f), cloudDensity = 0.72f,
            silhouetteFar = new Color(0.3f, 0.27f, 0.27f, 0.75f), silhouetteNear = new Color(0.13f, 0.12f, 0.12f, 0.95f),
            parallaxStyle = ParallaxStyle.Buildings,
            hasNeonLights = false,
        };

        // 0.90: el agua del almacén es CERVEZA derramada; la de la feria, el estanque de los patos.
        private static BiomeDefinition BuildBar() => new BiomeDefinition
        {
            biomeName = "Almacén del bar", type = BiomeType.Bar,
            grassColor = new Color32(168, 116, 68, 255), grassOutlineColor = new Color32(224, 176, 120, 255),
            dirtColor = new Color32(138, 90, 52, 255), dirtColorMid = new Color32(110, 70, 40, 255), dirtColorDark = new Color32(70, 44, 26, 255),
            waterColor = new Color(0.78f, 0.52f, 0.12f, 0.93f), waterDeepColor = new Color(0.42f, 0.22f, 0.04f, 1f),
            foamColor = new Color(1f, 0.97f, 0.88f, 1f), foamAccentColor = new Color(0.98f, 0.88f, 0.6f, 0.95f),
            skyTop = new Color(0.1f, 0.06f, 0.08f, 1f), skyBottom = new Color(0.23f, 0.12f, 0.13f, 1f), hasClouds = false,
            silhouetteFar = new Color(0.3f, 0.18f, 0.16f, 0.8f), silhouetteNear = new Color(0.16f, 0.1f, 0.08f, 0.95f), parallaxStyle = ParallaxStyle.Buildings,
        };

        private static BiomeDefinition BuildFair() => new BiomeDefinition
        {
            biomeName = "Feria abandonada", type = BiomeType.Fair,
            grassColor = new Color32(176, 122, 84, 255), grassOutlineColor = new Color32(240, 220, 180, 255),
            dirtColor = new Color32(124, 82, 96, 255), dirtColorMid = new Color32(106, 70, 88, 255), dirtColorDark = new Color32(86, 58, 80, 255),
            waterColor = new Color(0.2f, 0.24f, 0.44f, 0.94f), waterDeepColor = new Color(0.07f, 0.06f, 0.18f, 1f),
            foamColor = new Color(1f, 0.86f, 0.92f, 1f), foamAccentColor = new Color(0.9f, 0.7f, 0.95f, 0.9f),
            skyTop = new Color(0.1f, 0.08f, 0.21f, 1f), skyBottom = new Color(0.94f, 0.59f, 0.35f, 1f), hasClouds = false,
            silhouetteFar = new Color(0.35f, 0.2f, 0.4f, 0.8f), silhouetteNear = new Color(0.18f, 0.1f, 0.2f, 0.95f), parallaxStyle = ParallaxStyle.Hills,
        };

        private static BiomeDefinition BuildHemicycle() => new BiomeDefinition
        {
            biomeName = "Hemiciclo", type = BiomeType.Hemicycle,
            // Suelo de mármol con alfombra roja y ribete dorado
            grassColor = new Color32(166, 28, 40, 255), grassOutlineColor = new Color32(222, 182, 72, 255),
            dirtColor = new Color32(222, 216, 204, 255), dirtColorMid = new Color32(196, 188, 176, 255), dirtColorDark = new Color32(160, 150, 138, 255),
            waterColor = new Color(0.3f, 0.55f, 0.75f, 0.9f), waterDeepColor = new Color(0.1f, 0.22f, 0.4f, 1f),
            foamColor = new Color(1f, 1f, 1f, 1f), foamAccentColor = new Color(0.85f, 0.92f, 1f, 0.9f),
            skyTop = new Color(0.36f, 0.24f, 0.18f, 1f), skyBottom = new Color(0.78f, 0.6f, 0.42f, 1f),
            hasClouds = false,
            silhouetteFar = new Color(0.55f, 0.16f, 0.18f, 0.85f), silhouetteNear = new Color(0.32f, 0.2f, 0.14f, 0.94f),
            parallaxStyle = ParallaxStyle.Buildings,
        };
    }
}
