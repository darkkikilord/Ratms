using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ratms.World.Scenery
{
    /// <summary>Cómo se mueve una pieza animada del fondo.</summary>
    public enum Motion : byte
    {
        None,
        /// <summary>Gira sin parar (noria, molino, ventilador). speed = grados/s.</summary>
        Spin,
        /// <summary>Se balancea como un péndulo (lámparas, columpios, carteles). amp = grados, speed = vueltas/s.</summary>
        Swing,
        /// <summary>Parpadea a lo loco, como un fluorescente viejo. amp = probabilidad de apagón.</summary>
        Flicker,
        /// <summary>Late suave (neones, brasas, luna). amp = cuánto baja.</summary>
        Pulse,
        /// <summary>Sube y baja (barcos, boyas, fantasmas). amp = unidades.</summary>
        Bob,
        /// <summary>Cruza el escenario y vuelve a empezar (nubes, pájaros, murciélagos). speed = unidades/s.</summary>
        Drift,
        /// <summary>Pasa por los fotogramas (fuego, banderas, televisores). speed = fotogramas/s.</summary>
        Frames,
    }

    /// <summary>Una pieza suelta del fondo: un dibujo con su movimiento, pegado a una capa.</summary>
    public sealed class PropArt
    {
        public Pix[] frames;
        /// <summary>Sitio del pivote en píxeles de la capa (x desde la izquierda, y desde abajo).</summary>
        public float x, y;
        /// <summary>Pivote del dibujo (0..1).</summary>
        public float px = 0.5f, py = 0.5f;
        public Motion motion = Motion.None;
        public float speed = 1f, amp = 1f, phase;
        /// <summary>true = delante de su capa; false = detrás (entre esta capa y la anterior).</summary>
        public bool front = true;
        public bool flip;
    }

    /// <summary>Una capa del fondo: dibujo que se repite en horizontal + sus piezas animadas.</summary>
    public sealed class LayerArt
    {
        public string name;
        public Pix tex;
        /// <summary>Píxeles por unidad. Las lejanas llevan píxeles más gordos.</summary>
        public float ppu = 24f;
        /// <summary>0 = pegada al terreno · 1 = infinitamente lejos (no se mueve con la cámara).</summary>
        public float depth = 0.5f;
        /// <summary>Altura de la base del dibujo respecto a la línea de horizonte del mapa, en unidades.</summary>
        public float baseY;
        /// <summary>Color con el que se rellena por debajo del dibujo.</summary>
        public Color32 fill;
        /// <summary>Si tiene color, también se rellena por ENCIMA (paredes y techos de los interiores).</summary>
        public Color32 fillTop;
        public readonly List<PropArt> props = new List<PropArt>();

        public PropArt Add(float x, float y, Motion m, params Pix[] frames)
        {
            var p = new PropArt { frames = frames, x = x, y = y, motion = m };
            props.Add(p);
            return p;
        }
    }

    /// <summary>Lo que flota en el aire del escenario.</summary>
    public enum Ambient : byte { None, Leaves, Dust, Embers, Snow, Fireflies, Drips, Steam, Flour, Paper, Confetti, Spores, Sand }

    /// <summary>
    ///  0.90 — UN ESCENARIO. Cada ambiente del juego es una clase que sabe
    ///  dibujar su cielo, sus capas, sus piezas animadas y su terreno. Todo es
    ///  código puro (ver <see cref="Pix"/>): mismo resultado siempre y en cualquier PC.
    /// </summary>
    public abstract class SceneryTheme
    {
        public abstract BiomeType Type { get; }
        /// <summary>Interior (cocina, almacén, hemiciclo...): sin nubes ni pájaros, y el clima se cuela por goteras.</summary>
        public virtual bool Indoor => false;

        /// <summary>Cielo o pared del fondo: se estira a lo ancho, así que solo importa la vertical.</summary>
        public abstract Pix Sky();
        /// <summary>Capas de atrás adelante.</summary>
        public abstract List<LayerArt> Layers(System.Random r);

        /// <summary>Partículas de ambiente: qué, cuántas y de qué color.</summary>
        public virtual Ambient Air => Ambient.Dust;
        public virtual int AirCount => 40;
        public virtual Color32 AirColor => Pix.C(255, 255, 255, 120);

        /// <summary>Rayos de luz que entran por arriba (alfa 0 = no hay).</summary>
        public virtual Color32 Shafts => default;
        /// <summary>Velo de color sobre todo el fondo, para dar ambiente (alfa bajo).</summary>
        public virtual Color32 Grade => default;

        // ------------------------------------------------------------
        //  Terreno
        // ------------------------------------------------------------
        /// <summary>Textura de dentro de la tierra: 256×256, se repite sin costura.</summary>
        public abstract Pix Ground(System.Random r);
        /// <summary>Piel de la superficie: 128 de ancho; la fila de ARRIBA es la que da al aire.</summary>
        public abstract Pix Skin(System.Random r);
        /// <summary>Color del borde oscuro que recorta el terreno contra el fondo.</summary>
        public abstract Color32 Edge { get; }
        /// <summary>Fondo de las cuevas: 128×128, oscuro, se repite.</summary>
        public virtual Pix Cave(System.Random r)
        {
            var g = Ground(r);
            var p = new Pix(128, 128, true);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    var c = Pix.Mul(g.P[y * g.W + x], 0.34f);
                    p.P[y * 128 + x] = c;
                }
            return p;
        }
        /// <summary>Cosas enterradas (se ven en el corte de la tierra). Dibujos pequeños, sin contorno fuerte.</summary>
        public virtual List<Pix> Buried(System.Random r) => new List<Pix>();
        /// <summary>
        ///  PIEZAS SÓLIDAS que se plantan en el suelo: dan cobertura, se pisan y se
        ///  rompen como el resto del terreno. La base del dibujo va apoyada.
        /// </summary>
        public virtual List<Pix> SetPieces(System.Random r) => new List<Pix>();
        /// <summary>Adornos de superficie sin física (hierba, flores, latas...).</summary>
        public virtual List<Pix> Decor(System.Random r) => new List<Pix>();

        // ------------------------------------------------------------
        //  Ayudas
        // ------------------------------------------------------------
        protected static Color32 H(int rgb, int a = 255) => Pix.Hex(rgb, a);
        protected static Color32 K(Color32 c, float k) => Pix.Mul(c, k);
        protected static float F(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        /// <summary>Crea un dibujo suelto.</summary>
        protected static Pix Art(int w, int h, Action<Pix> draw) { var p = new Pix(w, h); draw(p); return p; }

        /// <summary>Halo suave de luz para pegar a lámparas y neones.</summary>
        protected static Pix Halo(int r, Color32 c, float strength = 0.55f) => Art(r * 2, r * 2, p => p.Glow(r, r, r, c, strength));
    }
}
