using UnityEngine;

namespace Ratms.UI
{
    /// <summary>
    ///  0.96 — EL PUNTERO: el ratón o, jugando con mando, una mira que se mueve
    ///  con el stick derecho. Las armas de "elegir el sitio" (ataque aéreo,
    ///  teletransporte, palomas...) leen aquí en vez de leer el ratón a pelo.
    ///  La mira la enciende y la mueve <c>PadCursor</c> mientras haga falta.
    /// </summary>
    public static class ScreenPointer
    {
        private static Vector2 cursor;
        private static int shownFrame = -10;

        /// <summary>¿Está la mira del mando en pantalla (en vez del ratón)?</summary>
        public static bool PadCursor => Time.frameCount - shownFrame <= 1;

        /// <summary>Posición en pantalla (píxeles, Y hacia arriba, como Input.mousePosition).</summary>
        public static Vector3 Screen => PadCursor ? (Vector3)cursor : Input.mousePosition;

        /// <summary>Clic de "elegir el sitio": clic izquierdo, o disparar con la mira del mando.</summary>
        public static bool ClickDown => Input.GetMouseButtonDown(0)
            || (PadCursor && (Pad.Down(Controls.PadKey(Controls.Act.Fire, 0)) || Pad.Down(Controls.PadKey(Controls.Act.Fire, 1))));

        /// <summary>Lo llama la mira cada fotograma para seguir en pantalla.</summary>
        public static void Keep(Vector2 screenPos)
        {
            cursor = new Vector2(Mathf.Clamp(screenPos.x, 0f, UnityEngine.Screen.width), Mathf.Clamp(screenPos.y, 0f, UnityEngine.Screen.height));
            shownFrame = Time.frameCount;
        }

        public static Vector2 CursorRaw => cursor;
    }
}
