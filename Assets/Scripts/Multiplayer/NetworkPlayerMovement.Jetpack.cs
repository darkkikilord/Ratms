using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.84 — JETPACK. Mantener ESPACIO quema combustible y empuja hacia
    ///  arriba; ← → mandan en el aire. NO gasta el arma del turno: se puede
    ///  volar, aterrizar y disparar. El depósito es por turno; la unidad de
    ///  munición se gasta al encenderlo por primera vez.
    ///
    ///  La física la lleva el dueño; los demás PCs solo ven <see cref="JetOn"/>
    ///  (llamas, humo y ruido) y la mochila a la espalda.
    /// </summary>
    public partial class NetworkPlayerMovement
    {
        /// <summary>¿Está quemando ahora mismo? Lo escribe el dueño y lo ven todos.</summary>
        public readonly NetworkVariable<bool> JetOn = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>Segundos de vuelo por turno.</summary>
        public const float JetSeconds = 3.2f;
        private float jetFuel = JetSeconds;
        private bool jetLit;          // ya encendido este turno (munición gastada)
        private bool jetHeld;         // ESPACIO mantenido ahora
        private bool testJetHeld;
        private SpriteRenderer jetSr;
        private float nextJetPuff, nextJetSound;

        /// <summary>Combustible que queda (0..1), para el medidor.</summary>
        public float JetFuel01 => Mathf.Clamp01(jetFuel / JetSeconds);
        /// <summary>Medidor bajo el marcador: jetpack, gusano o helicóptero.</summary>
        public bool TryGauge(WeaponsMenuUI menu, out float k, out string label)
        {
            k = 0f; label = "";
            if (IsOwner && WormOn.Value) { k = WormTime01; label = "Gusano"; return true; }
            if (IsOwner && trench != null && trench.HeliMode.Value != 0) { k = trench.HeliGauge01; label = trench.HeliMode.Value == 2 ? "Balas" : "Tiempo"; return true; }
            if (menu == null || menu.SelectedWeapon != WeaponsMenuUI.WeaponId.Jetpack) return false;
            k = JetFuel01; label = "Combustible";
            return true;
        }
        /// <summary>Simula mantener ESPACIO con el jetpack. Solo AutoPlayTest.</summary>
        public bool TestJetHeld { set => testJetHeld = value; }

        private void JetTurnStart() { jetFuel = JetSeconds; jetLit = false; jetHeld = false; }

        private void JetOff()
        {
            jetHeld = false;
            if (IsOwner && IsSpawned && JetOn.Value) JetOn.Value = false;
        }

        /// <summary>(Dueño, en su turno) Entrada del jetpack. Devuelve true: esta arma no pasa por el resto del disparo.</summary>
        private bool JetInput(bool fireDown)
        {
            bool want = testJetHeld || Ratms.UI.Controls.Held(Ratms.UI.Controls.Act.Fire);
            if (!jetLit)
            {
                if (!fireDown && !testJetHeld) return true;
                if (weaponsMenu != null && !weaponsMenu.HasAmmo(WeaponsMenuUI.WeaponId.Jetpack))
                {
                    if (health != null) WorldDamagePopup.SpawnImpact(health.BodyCenter + Vector2.up * 0.9f, "¡Sin combustible!", new Color(1f, 0.6f, 0.4f));
                    return true;
                }
                jetLit = true;
                SpendAmmo(WeaponsMenuUI.WeaponId.Jetpack);
            }
            else if (fireDown && jetFuel <= 0f && health != null)
                WorldDamagePopup.SpawnImpact(health.BodyCenter + Vector2.up * 0.9f, "¡Sin combustible!", new Color(1f, 0.6f, 0.4f));
            jetHeld = want && jetFuel > 0f;
            if (JetOn.Value != jetHeld) JetOn.Value = jetHeld;
            return true;
        }

        /// <summary>
        ///  Un paso de física volando. true = él manda (no se aplica el andar).
        ///  El empuje es un poco mayor que el peso y la subida tiene tope: se
        ///  puede quedar suspendida dando toquecitos.
        /// </summary>
        private bool JetFixedTick()
        {
            if (!jetHeld || !CanControl() || (health != null && health.IsDead.Value)) return false;
            if (rope != null && rope.IsAttached) return false;
            Unpark();
            jetFuel -= Time.fixedDeltaTime;
            if (jetFuel <= 0f) { jetFuel = 0f; JetOff(); }
            SetSlippery(true);
            rb.linearDamping = 0f;
            float g = Mathf.Abs(Physics2D.gravity.y) * (defaultGravityScale > 0f ? defaultGravityScale : rb.gravityScale);
            Vector2 v = rb.linearVelocity;
            v.y = Mathf.Min(v.y + (g + 13f) * Time.fixedDeltaTime, Mathf.Max(v.y, 4.6f));
            v.x = Mathf.MoveTowards(v.x, inputX * 4.2f, 11f * Time.fixedDeltaTime);
            rb.linearVelocity = v;
            // Volando, la caída se cuenta desde donde se apaga (si no, aterrizar siempre haría daño)
            peakYSinceLastGround = transform.position.y;
            return true;
        }

        /// <summary>(Todos) La mochila a la espalda con sus llamas.</summary>
        private void JetLateUpdate()
        {
            bool alive = health == null || !health.IsDead.Value;
            bool show = alive && (JetOn.Value || (IsActiveTurnRat && weaponsMenu != null && weaponsMenu.SelectedWeapon == WeaponsMenuUI.WeaponId.Jetpack));
            if (show && jetSr == null)
            {
                jetSr = new GameObject("Jetpack").AddComponent<SpriteRenderer>();
                Ratms.World.GameLights.Light(jetSr);
                jetSr.sprite = WeaponArt.Jetpack();
                jetSr.sortingOrder = 4;    // el cuerpo va en la 5: a la espalda
            }
            if (jetSr == null) return;
            if (jetSr.gameObject.activeSelf != show) jetSr.gameObject.SetActive(show);
            if (!show) return;
            float side = facingRight.Value ? -1f : 1f;
            float size = Mathf.Clamp(SizeMul.Value, 0.4f, 3f);
            Vector2 body = health != null ? health.BodyCenter : (Vector2)transform.position;
            Vector2 at = body + new Vector2(side * 0.24f, 0.04f) * size;
            jetSr.transform.position = new Vector3(at.x, at.y, 0f);
            jetSr.transform.localScale = Vector3.one * 1.15f * size;
            if (!JetOn.Value) return;
            if (Time.time >= nextJetPuff)
            {
                nextJetPuff = Time.time + 0.03f;
                for (int i = -1; i <= 1; i += 2)
                    Fx.JetFlame(at + new Vector2(i * 0.11f, -0.22f) * size, size);
            }
            if (Time.time >= nextJetSound)
            {
                nextJetSound = Time.time + 0.16f;
                Sfx.PlayPitched(Sfx.Id.Flame, 0.55f, Random.Range(0.75f, 0.9f));
            }
        }
    }
}
