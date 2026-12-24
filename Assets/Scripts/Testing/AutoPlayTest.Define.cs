using System;
using System.Collections;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.Testing
{
    /// <summary>
    ///  0.99.9 — papel "define": la rata a la definición nueva EN PARTIDA (quieta,
    ///  andando, saltando, con arma, con gorro) y cada paso de la sangre.
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunDefine(NetworkPlayerMovement rat, Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana, Action<WeaponsMenuUI.WeaponId> select)
        {
            Log("Papel: DEFINICIÓN DE LA RATA (0.99.9)");
            var me = rat.GetComponent<NetworkHealth>();
            var ra = rat.GetComponent<RatAppearance>();
            var hat = RatStyle.None; hat.SetItem(RatStyle.Slot.Hat, 7); hat.SetColor(RatStyle.Slot.Hat, 4);
            yield return prepare("definicion", 3f);
            var tex = ra.BodyRenderer.sprite.texture;
            float h = ra.BodyRenderer.sprite.bounds.size.y;
            Check($"Rata → lienzo de {tex.width}×{tex.height}, mide {h:0.###} u", tex.width == 48 && Mathf.Abs(h - 1f) < 0.001f, "Rata: el lienzo no es de 48 o ha cambiado de tamaño");
            yield return CloseupWithColliders(rat, "D01_quieta", 1.1f);

            select(WeaponsMenuUI.WeaponId.Bazooka);
            yield return new WaitForSeconds(0.4f);
            yield return CloseupWithColliders(rat, "D02_bazuca", 1.1f, overlay: false);
            ra.SetStyle(hat);
            yield return CloseupWithColliders(rat, "D03_gorro_y_arma", 1.1f, overlay: false);

            float dir = rat.FacingRight ? 1f : -1f;
            for (int k = 0; k < 3; k++)
            {
                rat.TestInputX = dir;
                yield return new WaitForSeconds(0.2f + k * 0.07f);
                yield return CloseupWithColliders(rat, $"D04_andando_{k}", 1.1f, overlay: false);
            }
            rat.TestInputX = null;
            yield return new WaitForSeconds(0.4f);
            rat.TestPressJump();
            yield return new WaitForSeconds(0.05f);
            yield return CloseupWithColliders(rat, "D05_salto", 1.4f, overlay: false);
            yield return new WaitForSeconds(1.2f);
            ra.SetStyle(RatStyle.None);

            // La sangre, paso a paso
            foreach (var (frac, name) in new[] { (0.55f, "tocada"), (0.2f, "muy_malherida") })
            {
                me.CurrentHealth.Value = Mathf.Max(1, Mathf.RoundToInt(me.MaxHealth * frac));
                yield return new WaitForSeconds(3.2f);
                yield return CloseupWithColliders(rat, "D06_" + name, 1.2f, overlay: false);
            }
            me.CurrentHealth.Value = me.MaxHealth;
            ra.Splatter(3);
            yield return new WaitForSeconds(0.3f);
            yield return CloseupWithColliders(rat, "D07_salpicada", 1.1f, overlay: false);

            // Un golpe fuerte y una muerte de las que revientan, vistas en el momento
            yield return prepare("golpe", 2f);
            var d = diana();
            if (d != null)
            {
                if (CameraFollow.Instance != null) CameraFollow.Instance.FocusOnImpact(d.BodyCenter, 4f);
                d.ApplyDamageServer(40, d.BodyCenter + Vector2.up * 0.2f, DamageType.Bullet, d.BodyCenter + Vector2.left * 0.5f);
                yield return new WaitForSeconds(0.18f);
                yield return Capture("D08_golpe");
                yield return new WaitForSeconds(1.5f);
                NetworkHealth.TestForceDeathStyle = 0;
                d.ApplyDamageServer(999, d.BodyCenter, DamageType.Explosion, d.BodyCenter + Vector2.down * 0.4f);
                NetworkHealth.TestForceDeathStyle = 255;
                yield return new WaitForSeconds(0.25f);
                yield return Capture("D09_revienta");
                yield return new WaitForSeconds(2.5f);
                yield return Capture("D10_lo_que_queda");
            }
        }
    }
}
