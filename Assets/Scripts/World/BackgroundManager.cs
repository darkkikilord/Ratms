using UnityEngine;

namespace Ratms.World
{
    /// <summary>
    ///  FONDO DE LA PARTIDA. Desde la 0.90 todo lo dibuja el ESCENARIO del ambiente
    ///  (<see cref="Scenery.SceneryBackdrop"/>: cielo, capas con parallax, piezas
    ///  animadas, luz y partículas). Este componente solo lo crea al empezar y lo
    ///  rehace si cambia el ambiente (<see cref="RebuildVisuals"/>, lo llama
    ///  <see cref="BiomeSyncer"/>). Si algún día un ambiente no tuviera escenario,
    ///  se pinta un cielo liso con sus colores para que no quede negro.
    ///
    ///  (Hasta la 0.83 aquí había colinas y edificios de siluetas, nubes y un
    ///  parallax con las cuentas al revés: lo lejano se movía casi como el terreno.)
    /// </summary>
    [DisallowMultipleComponent]
    public class BackgroundManager : MonoBehaviour
    {
        private Scenery.SceneryBackdrop scenery;
        private SpriteRenderer plainSky;

        private void Start()
        {
            // Un fotograma de espera: el terreno se genera en su Start y el
            // escenario necesita su tamaño para colocar las capas.
            StartCoroutine(BuildNextFrame());
        }

        private System.Collections.IEnumerator BuildNextFrame()
        {
            yield return null;
            Build();
        }

        /// <summary>Vuelve a montar el fondo con el ambiente actual.</summary>
        public void RebuildVisuals() => Build();

        private void Build()
        {
            if (scenery != null) { Destroy(scenery.gameObject); scenery = null; }
            if (plainSky != null) { Destroy(plainSky.gameObject); plainSky = null; }
            transform.position = Vector3.zero;

            var bm = BiomeManager.Instance;
            var biome = bm != null && bm.Current != null ? bm.Current : new BiomeDefinition();
            scenery = Scenery.SceneryBackdrop.Create(transform, biome.type);
            if (scenery != null) return;

            // Respaldo: cielo liso del color del ambiente, pegado a la cámara
            plainSky = new GameObject("CieloLiso").AddComponent<SpriteRenderer>();
            plainSky.transform.SetParent(transform, false);
            plainSky.sprite = Scenery.SceneryTex.White;
            plainSky.color = Color.Lerp(biome.skyBottom, biome.skyTop, 0.5f);
            plainSky.sortingOrder = Scenery.SceneryBackdrop.SkyOrder;
        }

        /// <summary>1.0: ver <see cref="Scenery.SceneryBackdrop.FitNow"/>.</summary>
        public void FitNow() => LateUpdate();

        private void LateUpdate()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: BackgroundManager.LateUpdate");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (plainSky == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            float h = cam.orthographic ? cam.orthographicSize : 8f;
            plainSky.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y - h * 1.2f, 0f);
            plainSky.transform.localScale = new Vector3(h * cam.aspect * 2.4f, h * 2.4f, 1f);
        }
    }
}
