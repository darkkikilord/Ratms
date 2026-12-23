using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ratms.UI
{
    /// <summary>
    ///  0.96 — MENÚ PRINCIPAL CON MANDO. Los menús de uGUI ya se recorren con la
    ///  cruceta (el módulo de entrada del Input System lo hace solo), pero hace
    ///  falta que haya algo elegido: en cuanto se toca el mando, se elige el botón
    ///  de más arriba que se vea; y si el elegido desaparece (cambio de panel), otro.
    ///  Con ratón, la selección se quita para que no quede un botón "encendido".
    /// </summary>
    public class PadMenuSelect : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindFirstObjectByType<PadMenuSelect>() != null) return;
            var go = new GameObject("[Menú con mando]");
            DontDestroyOnLoad(go);
            go.AddComponent<PadMenuSelect>();
        }

        private void Update()
        {
            var es = EventSystem.current;
            if (es == null) return;
            var sel = es.currentSelectedGameObject;
            if (!Pad.Active) return;
            // Hay un menú de los dibujados por código (TrenchGUI) encima: manda ese, no el de detrás
            if (TrenchGUI.NavCount > 0) { if (sel != null) es.SetSelectedGameObject(null); return; }
            if (sel != null && sel.activeInHierarchy && sel.GetComponent<Selectable>() is Selectable s && s.IsInteractable()) return;
            var pick = MenuBurrow.First != null && MenuBurrow.First.isActiveAndEnabled ? MenuBurrow.First : TopMost();   // 0.99.4: en la madriguera, Jugar
            if (pick != null) es.SetSelectedGameObject(pick.gameObject);
        }

        /// <summary>El botón visible e interactuable más alto de la pantalla (y más a la izquierda si empatan).</summary>
        private static Selectable TopMost()
        {
            Selectable best = null;
            float bestY = float.MinValue, bestX = float.MaxValue;
            foreach (var s in Selectable.allSelectablesArray)
            {
                if (s == null || !s.IsInteractable() || !s.isActiveAndEnabled || s.navigation.mode == Navigation.Mode.None) continue;
                var rt = s.transform as RectTransform;
                if (rt == null) continue;
                var cg = s.GetComponentInParent<CanvasGroup>();
                if (cg != null && (!cg.interactable || cg.alpha < 0.05f)) continue;
                Vector3 p = rt.position;
                if (p.y > bestY + 1f || (Mathf.Abs(p.y - bestY) <= 1f && p.x < bestX)) { best = s; bestY = p.y; bestX = p.x; }
            }
            return best;
        }
    }
}
