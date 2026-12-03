using System;
using System.Collections;
using Ratms.Networking;
using UnityEngine;

namespace Ratms.Testing
{
    /// <summary>
    ///  Prueba del GORE de la 0.50: papel "gore". Fuerza cada muerte especial en
    ///  una diana (decapitada, partida, quemada, electrocutada, ahogada) y saca
    ///  el momento y cómo queda; luego la rata malherida (reguero y tripas).
    /// </summary>
    public partial class AutoPlayTest
    {
        private IEnumerator RunGore050(NetworkPlayerMovement rat, Func<string, float, IEnumerator> prepare, Func<NetworkHealth> diana)
        {
            Log("Papel: GORE (0.50)");
            var me = rat.GetComponent<NetworkHealth>();
            (byte style, DamageType type, string name)[] deaths =
            {
                (NetworkHealth.DeathDecap, DamageType.Bullet, "decapitada"),
                (NetworkHealth.DeathSplit, DamageType.Explosion, "partida"),
                (NetworkHealth.DeathBurned, DamageType.Fire, "quemada"),
                (NetworkHealth.DeathFried, DamageType.Electric, "electrocutada"),
                (NetworkHealth.DeathDrowned, DamageType.Drown, "ahogada"),
            };
            int i = 0;
            foreach (var (style, type, name) in deaths)
            {
                i++;
                yield return prepare(name, 2.5f);
                var d = diana();
                if (d == null) continue;
                if (CameraFollow.Instance != null) CameraFollow.Instance.FocusOnImpact(d.BodyCenter, 3f);
                NetworkHealth.TestForceDeathStyle = style;
                int before = BodyParts.ActiveCount;
                d.ApplyDamageServer(999, d.BodyCenter + Vector2.up * 0.3f, type, d.BodyCenter + Vector2.up * 0.6f);
                NetworkHealth.TestForceDeathStyle = 255;
                yield return new WaitForSeconds(0.45f);
                yield return Capture($"G{i}a_{name}");
                yield return new WaitForSeconds(2.2f);
                yield return CloseupWithColliders(rat, $"G{i}b_{name}_queda", 3f, overlay: false);
                bool ok = d.DeathStyle == style && (BodyParts.ActiveCount > before || style == NetworkHealth.DeathDrowned || style == NetworkHealth.DeathFried);
                Check($"Muerte {name} → estilo {d.DeathStyle} · trozos nuevos {BodyParts.ActiveCount - before} · epitafio «{d.Epitaph()}»", ok, $"Gore: la muerte {name} no sale");
            }

            // Malherida: reguero al andar y tripas colgando
            yield return prepare("malherida", 0f);
            me.CurrentHealth.Value = Mathf.Max(1, me.MaxHealth / 6);
            rat.TestInputX = rat.FacingRight ? 1f : -1f;
            yield return new WaitForSeconds(1.5f);
            rat.TestInputX = null;
            yield return new WaitForSeconds(0.5f);
            yield return CloseupWithColliders(rat, "G6_malherida_tripas", 1.6f, overlay: false);
            bool guts = rat.GetComponentInChildren<SpriteRenderer>() != null && GameObject.Find("Tripas") != null;
            Check($"Malherida → tripas colgando: {guts}", guts, "Gore: no salen las tripas");
            me.CurrentHealth.Value = me.MaxHealth;
        }
    }
}
