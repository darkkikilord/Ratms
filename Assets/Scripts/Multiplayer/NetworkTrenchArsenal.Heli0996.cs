using System.Collections;
using System.Collections.Generic;
using Ratms.World;
using Unity.Netcode;
using UnityEngine;
using W = Ratms.Networking.WeaponsMenuUI.WeaponId;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99.6 — LO QUE SE PIDE POR RADIO.
    ///   · HELICÓPTERO: llega por detrás de la rata y la cámara se va con él. El dueño lo
    ///     pilota (← → volar, W/S apuntar, ESPACIO disparar): una granada, o un cargador de
    ///     metralleta. Al acabar, se marcha solo.
    ///   · MOAB: un avión suelta la bomba donde has hecho clic (solo sale en cajas).
    ///  La posición la lleva el dueño; las balas, la granada y el daño, el servidor.
    /// </summary>
    public partial class NetworkTrenchArsenal
    {
        public const int HeliBullets = 42;
        public const float HeliSeconds = 14f;
        private const float HeliHover = 2.2f;
        private const int HeliGunCap = 60;      // lo máximo que le quita un cargador a una rata

        /// <summary>0 = nada, 1 = granada, 2 = metralleta. Lo escribe el dueño y lo ven todos.</summary>
        public readonly NetworkVariable<byte> HeliMode = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<Vector2> heliPos = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>Hacia dónde apunta (grados, 0 = derecha).</summary>
        private readonly NetworkVariable<float> heliAim = new(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<bool> heliRight = new(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Dueño
        private float heliUntil, heliReadyAt, heliVx, heliTilt, heliSky, nextHeliSky, nextHeliShot;
        private int heliAmmo;
        private HeliView heliView;

        /// <summary>SOLO PRUEBAS: volar (x), apuntar (y) y disparar.</summary>
        public Vector2? TestHeliInput;
        public bool TestHeliFire;
        public int HeliAmmo => heliAmmo;
        /// <summary>SOLO PRUEBAS: dónde tocaría el suelo la granada si se suelta ahora.</summary>
        public Vector2 TestHeliLanding()
        {
            Vector2 p = HeliView.Muzzle(heliPos.Value, heliRight.Value), v = HeliThrow();
            for (int i = 0; i < 400 && !DestructibleTerrain.IsSolidAtWorld(p); i++) { v += Physics2D.gravity * 0.02f; p += v * 0.02f; }
            return p;
        }
        public NetworkGadget TestSpawnGadget(NetworkGadget.Kind k, Vector2 at) => SpawnGadget(k, at);

        public Vector2 HeliPos => heliPos.Value;
        public Vector2 HeliAimDir { get { float a = heliAim.Value * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); } }

        /// <summary>Barrita del HUD (dueño): balas que quedan, o el tiempo.</summary>
        public float HeliGauge01 => HeliMode.Value == 2 ? heliAmmo / (float)HeliBullets : Mathf.Clamp01((heliUntil - Time.time) / HeliSeconds);

        private void StartHeli(byte mode)
        {
            bool right = movement == null || movement.FacingRight;
            Vector2 me = MyBody;
            heliSky = NetworkArsenal.SkyY(me.x, 3f) + HeliHover;
            heliPos.Value = new Vector2(me.x - (right ? 17f : -17f), heliSky + 1.5f);
            heliRight.Value = right;
            heliTilt = 50f;
            heliAim.Value = right ? -heliTilt : 180f + heliTilt;
            heliVx = right ? 11f : -11f;
            heliUntil = Time.time + HeliSeconds;
            heliReadyAt = Time.time + 1.35f;
            heliAmmo = mode == 2 ? HeliBullets : 1;
            nextHeliShot = 0f;
            HeliMode.Value = mode;
            HeliCallServerRpc();
        }

        /// <summary>
        ///  (Dueño, cada fotograma de su turno) Pilotar. true = la rata se queda quieta,
        ///  con la radio en la mano.
        /// </summary>
        public bool HeliTick()
        {
            if (!IsOwner || HeliMode.Value == 0) return false;
            if (Time.time > heliUntil || ownHealth == null || ownHealth.IsDead.Value) { HeliLeave(2f); return true; }
            float dt = Time.deltaTime;
            bool ready = Time.time >= heliReadyAt;
            float h = !ready ? 0f : TestHeliInput?.x ?? Ratms.UI.Controls.Horizontal;
            float aim = !ready ? 0f : TestHeliInput?.y ?? Ratms.UI.Controls.Aim;
            if (Chaos.On(ChaosMod.Reversed)) h = -h;

            heliVx = ready ? Mathf.MoveTowards(heliVx, h * 8.5f, (h == 0f ? 9f : 17f) * dt) : heliVx * (1f - 0.55f * dt);
            Vector2 p = heliPos.Value;
            p.x += heliVx * dt;
            var t = DestructibleTerrain.First;
            if (t != null) p.x = Mathf.Clamp(p.x, t.transform.position.x - 18f, t.transform.position.x + t.WorldSize.x + 18f);
            if (Time.time >= nextHeliSky) { nextHeliSky = Time.time + 0.2f; heliSky = NetworkArsenal.SkyY(p.x + heliVx * 0.6f, 3f) + HeliHover; }
            p.y = Mathf.Lerp(p.y, heliSky, 1f - Mathf.Exp(-2.2f * dt));
            heliPos.Value = p;

            if (Mathf.Abs(h) > 0.3f) heliRight.Value = h > 0f;
            heliTilt = Mathf.Clamp(heliTilt - aim * 85f * dt, 5f, 100f);   // de casi de frente a un poco hacia atrás
            heliAim.Value = heliRight.Value ? -heliTilt : 180f + heliTilt;
            if (!ready) return true;

            bool down = TestHeliFire || Ratms.UI.Controls.Down(Ratms.UI.Controls.Act.Fire);
            bool held = TestHeliFire || Ratms.UI.Controls.Held(Ratms.UI.Controls.Act.Fire);
            if (HeliMode.Value == 1)
            {
                if (!down) return true;
                HeliGrenadeServerRpc(HeliView.Muzzle(p, heliRight.Value), HeliThrow());
                heliAmmo = 0;
                HeliLeave(6f);
            }
            else if (held && Time.time >= nextHeliShot)
            {
                nextHeliShot = Time.time + 0.075f;
                heliAmmo--;
                HeliShotServerRpc(HeliView.Muzzle(p, heliRight.Value), HeliAimDir);
                if (heliAmmo <= 0) HeliLeave(2.6f);
            }
            return true;
        }

        /// <summary>Velocidad con la que sale la granada (hereda la del helicóptero).</summary>
        private Vector2 HeliThrow() => HeliAimDir * 7f + new Vector2(heliVx * 0.7f, 0f);

        private void HeliLeave(float endTurnIn)
        {
            if (!IsOwner || HeliMode.Value == 0) return;
            HeliMode.Value = 0;
            TestHeliFire = false;
            movement?.EndTurnIn(endTurnIn);
        }

        [ServerRpc]
        private void HeliCallServerRpc(ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            NetworkTurnManager.Instance?.HoldTurnServer(HeliSeconds + 3f);
            NewFxClientRpc(19, MyBody, Vector2.up);
        }

        [ServerRpc]
        private void HeliGrenadeServerRpc(Vector2 at, Vector2 vel, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            var g = SpawnGadget(NetworkGadget.Kind.HeliGrenade, at);
            if (g != null) g.ServerInit(Vector2.ClampMagnitude(vel, 16f));
        }

        private readonly Dictionary<NetworkHealth, int> heliHurt = new();
        private int heliShots;
        private float lastHeliShot = -99f;

        [ServerRpc]
        private void HeliShotServerRpc(Vector2 at, Vector2 dir, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            if (Time.time - lastHeliShot > 6f) { heliHurt.Clear(); heliShots = 0; }   // otro helicóptero
            if (heliShots >= HeliBullets) return;
            lastHeliShot = Time.time;
            heliShots++;
            dir = Quaternion.Euler(0f, 0f, Random.Range(-2.6f, 2.6f)) * dir.normalized;
            Vector2 end = at + dir * 45f;
            bool rat = false;
            if (FirstHit(at, dir, 45f, out var hit))
            {
                end = hit.point;
                var nh = hit.collider.GetComponentInParent<NetworkHealth>();
                if (nh != null && !nh.IsDead.Value)
                {
                    rat = true;
                    heliHurt.TryGetValue(nh, out int had);
                    int dmg = Mathf.Min(4, HeliGunCap - had);
                    if (dmg > 0) { heliHurt[nh] = had + dmg; nh.ApplyDamageServer(dmg, nh.BodyCenter, DamageType.Bullet, at, DamageCause.Bala); }
                    nh.PushClientRpc((dir + Vector2.up * 0.7f).normalized * 1.1f, 0.12f);
                }
                else if (heliShots % 3 == 0) NetworkDestructibleTerrain.Instance?.ServerCarveAt(hit.point, 0.3f);
            }
            HeliShotClientRpc(at, end, rat);
        }

        [ClientRpc]
        private void HeliShotClientRpc(Vector2 from, Vector2 to, bool rat)
        {
            NetworkArsenal.BulletFx(from, to, rat);
            Fx.Casing(from, to.x > from.x ? -1f : 1f);
            GameLights.Flash(from, 3f, 0.07f, GameLights.Warm, 1.6f);
        }

        // ==============================================================
        //  MOAB
        // ==============================================================
        [ServerRpc]
        private void MoabServerRpc(Vector2 p, bool fromLeft, ServerRpcParams rpc = default)
        {
            if (!CanAct(rpc)) return;
            NetworkTurnManager.Instance?.HoldTurnServer(18f);
            StartCoroutine(MoabRoutine(p.x, fromLeft ? 1 : -1));
        }

        private const float MoabWait = 2f, JetSpeed = 27f, MoabFall = 8.5f;

        /// <summary>Pruebas: -1 = al azar.</summary>
        public static int TestMoabKind = -1; private static int lastMoab = -1;
        /// <summary>Una de las cuatro, sin repetir la de la última vez.</summary>
        private static int MoabKind() { if (TestMoabKind >= 0) return TestMoabKind & 3; lastMoab = lastMoab < 0 ? Random.Range(0, 4) : (lastMoab + Random.Range(1, 4)) & 3; return lastMoab; }

        private IEnumerator MoabRoutine(float x, int dir)
        {
            float sky = NetworkArsenal.SkyY(x, 6f) + 2.5f;
            var sea = WaterDeathZone.Current;
            float floor = sea != null ? sea.SurfaceY : sky - 40f;
            Vector2 hit = new Vector2(x, sky - 1.2f);
            while (hit.y > floor && !DestructibleTerrain.IsSolidAtWorld(hit)) hit.y -= 0.1f;
            hit.y = Mathf.Max(hit.y, floor);
            sky = Mathf.Max(sky, hit.y + 13f);   // que se la vea caer
            float arrive = MoabWait, fall = (sky - 1f - hit.y) / MoabFall;
            MoabClientRpc(new Vector2(x, sky), dir, hit, arrive, fall, (byte)MoabKind());
            yield return new WaitForSeconds(arrive + fall);
            NetworkTurnManager.Instance?.ServerMoab(hit);
            movement?.ShortenEndTurnClientRpc(7.5f);
        }

        [ClientRpc]
        private void MoabClientRpc(Vector2 drop, int dir, Vector2 hit, float arrive, float fall, byte kind)
        {
            // 0.99.28: el reactor. Se le oye venir y, cuando lo ves, ya ha pasado
            PlaneFlyby.Launch(Craft.Jet, drop.x, drop.y, dir, JetSpeed, arrive - PlaneFlyby.RunIn / JetSpeed, kind);
            WorldDamagePopup.SpawnImpact(drop + Vector2.down * 1.5f, "¡MOAB EN CAMINO!", new Color(1f, 0.65f, 0.2f));
            CameraFollow.Instance?.FocusOnImpact(new Vector3(drop.x, drop.y - 3f, 0f), arrive + 0.1f);
            MoabBomb.Drop(drop + Vector2.down * 1f, hit, dir, arrive, fall, kind);
        }

        // ==============================================================
        //  Los ven todos
        // ==============================================================
        private void HeliLateUpdate(bool mine)
        {
            byte mode = HeliMode.Value;
            if (mode != 0 && heliView == null)
            {
                heliView = new GameObject("Helicoptero").AddComponent<HeliView>();
                heliView.Begin(heliPos.Value, mode == 2);
            }
            if (heliView == null) return;
            if (mode == 0) { heliView.Leave(); heliView = null; return; }
            heliView.Set(heliPos.Value, HeliAimDir, heliRight.Value, mode, IsOwner);
            if (IsOwner && mode == 1) heliView.Arc(HeliView.Muzzle(heliPos.Value, heliRight.Value), HeliThrow());
        }
    }
}
