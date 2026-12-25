using Ratms.World;
using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>1.0 — la rata en la avioneta y colgando del paracaídas (ver NetworkTurnManager.Drop.cs).</summary>
    public partial class NetworkPlayerMovement
    {
        public enum DropPhase : byte { None, Aboard, Falling, Diving }   // Falling = con la lona abierta; Diving = a plomo (0.99.20)
        /// <summary>La escribe su dueño, que es quien la mueve. Mientras no sea None, el mar no la mata.</summary>
        public readonly NetworkVariable<byte> Drop = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private DropPlane dropPlane; private Vector2 dropHome; private float dropAt, dropSafeX = float.NaN, dropLook; private Canopy canopyView;
        /// <summary>SOLO PRUEBAS: cuántas veces ha tenido que salvarla el viento.</summary>
        public int TestGusts { get; private set; }
        /// <summary>SOLO PRUEBAS: cuántas veces se rindió y volvió a su sitio de salida.</summary>
        public int TestGaveUp { get; private set; }

        /// <summary>(Dueño) Sube a la avioneta.</summary>
        public void DropBoard(DropPlane p) { if (!IsOwner) return; dropPlane = p; dropHome = rb.position; Drop.Value = (byte)DropPhase.Aboard; Unpark(); WormSolid(false); }

        /// <summary>(Dueño) ¡Salta!</summary>
        public void DropJump()
        {
            if (!IsOwner || Drop.Value != (byte)DropPhase.Aboard) return;
            Drop.Value = (byte)DropPhase.Diving; dropAt = Time.time; stuckFor = restFor = 0f; dropSafeX = float.NaN; WormSolid(true);
            rb.linearVelocity = new Vector2(dropPlane != null ? dropPlane.Speed * 0.6f : 0f, -1f);
        }

        /// <summary>(Dueño) ¡Lona!</summary>
        public void DropOpen() { if (IsOwner && Drop.Value == (byte)DropPhase.Diving) Drop.Value = (byte)DropPhase.Falling; }
        private const float OpenHeight = 6.5f;

        /// <summary>(Dueño) Se acabó el tiempo y sigue por ahí: a su sitio de siempre.</summary>
        public void DropGiveUp()
        {
            if (!IsOwner || Drop.Value == 0) return;
            TestGaveUp++; WormSolid(true); rb.linearVelocity = Vector2.zero; rb.position = dropHome; transform.position = dropHome; DropDone();
        }

        /// <summary>SOLO PRUEBAS: la suelta en paracaídas desde ese punto.</summary>
        public void TestDropFrom(Vector2 at) { dropHome = rb.position; rb.position = at; transform.position = at; Unpark(); Drop.Value = (byte)DropPhase.Aboard; DropJump(); }

        private void DropDone() { Drop.Value = 0; dropPlane = null; peakYSinceLastGround = rb.position.y; }

        /// <summary>(Dueño) true = va por el aire: la física de siempre no pinta nada.</summary>
        private bool DropFixedTick()
        {
            if (Drop.Value == 0) return false;
            if (health != null && health.IsDead.Value) { WormSolid(true); DropDone(); return false; }
            peakYSinceLastGround = rb.position.y;
            if (DestructibleTerrain.First == null) { DropGiveUp(); return false; }
            if (Drop.Value == (byte)DropPhase.Aboard)
            {
                if (dropPlane == null) { DropGiveUp(); return false; }
                rb.linearVelocity = Vector2.zero; rb.position = dropPlane.Door; transform.position = new Vector3(rb.position.x, rb.position.y, transform.position.z); return true;
            }

            float age = Time.time - dropAt; if (age > MaxDrop) { DropGiveUp(); return false; }
            var land = DestructibleTerrain.First; float x = rb.position.x, y = health != null ? health.FeetY : rb.position.y; Vector2 v = rb.linearVelocity;
            if (!float.IsNaN(dropSafeX))
            {
                // LA RÁFAGA: primero la sube por encima de todo lo que haya de camino y luego la lleva. Va sin
                // chocar con la tierra: si no, se quedaba atascada debajo de un saliente.
                float d = dropSafeX - x; bool high = y > gustTop;
                if (Mathf.Abs(d) < 0.2f && high) { dropSafeX = float.NaN; WormSolid(true); rb.linearVelocity = new Vector2(0f, -1f); stuckFor = 0f; return true; }
                rb.linearVelocity = new Vector2(high ? Mathf.Clamp(d * 5f, -11f, 11f) : 0f, high ? 0.6f : 9f); return true;
            }
            bool mine = DropPlane.Steering == this;
            float want = mine ? (TestInputX ?? Ratms.UI.Controls.Horizontal) : 0f; bool fast = mine && Ratms.UI.Controls.Held(Ratms.UI.Controls.Act.AimDown);
            float under = Under(x, y), high2 = y - (float.IsNaN(under) ? SeaY() : under);
            // A plomo hasta que se abre la lona (ella, o sola cerca del suelo); con lona, despacio, para poder afinar
            bool dive = Drop.Value == (byte)DropPhase.Diving; if (dive && high2 < OpenHeight + (fast ? 1f : 0f)) { DropOpen(); dive = false; }
            float vx = want * (dive ? 7.2f : 4.6f) + NetworkTurnManager.WindAcceleration * (dive ? 0.12f : 0.25f), vy = dive ? -(10f + (fast ? 4.5f : 0f)) : -(3.3f + Mathf.Clamp((high2 - 7f) * 0.2f, 0f, 2.5f)) - (fast ? 3.7f : 0f);
            float left = land.transform.position.x + 2f, rightX = left + land.WorldSize.x - 4f;
            if (x < left) vx = Mathf.Max(vx, 4f); else if (x > rightX) vx = Mathf.Min(vx, -4f);
            // Si debajo solo hay mar, lava, arenas o una cuesta que acaba en el agua, una ráfaga la lleva a
            // tierra buena: empezar la partida ahogada no tiene gracia
            stuckFor = age > 0.6f && Mathf.Abs(rb.position.y - lastDropY) < 0.012f ? stuckFor + Time.fixedDeltaTime : 0f; lastDropY = rb.position.y;
            bool bad = BadGround(x, under), stuck = stuckFor > 0.5f;
            if (bad && high2 < 5f || stuck && (bad || high2 > 0.9f))
            {
                dropSafeX = SafeColumn(x, land); TestGusts++; Gust(); WormSolid(false);
                float top = land.transform.position.y + land.WorldSize.y; gustTop = SeaY() + 1.5f;
                for (float c = Mathf.Min(x, dropSafeX) - 0.5f; c <= Mathf.Max(x, dropSafeX) + 0.5f; c += 0.4f) { float g = Under(c, top); if (!float.IsNaN(g)) gustTop = Mathf.Max(gustTop, g + 1.1f); }
                return true;
            }
            // En el suelo: la lona no se cierra hasta que se queda quieta de verdad. Antes bastaba con rozar el
            // borde de un barranco y se despeñaba ya sin paracaídas.
            bool floor = age > 0.4f && !bad && IsGrounded(); SetSlippery(!floor);
            restFor = floor && (rb.position - lastDropPos).sqrMagnitude < 0.0001f ? restFor + Time.fixedDeltaTime : 0f; lastDropPos = rb.position;
            if (restFor > 0.25f || !bad && stuck) { rb.linearVelocity = Vector2.zero; DropDone(); LandedServerRpc(); return false; }
            if (floor) { rb.linearVelocity = new Vector2(want * 2f, Mathf.Clamp(v.y, -3f, 0f)); return true; }   // que decida el rozamiento
            rb.linearVelocity = new Vector2(Mathf.MoveTowards(v.x, vx, 22f * Time.fixedDeltaTime), Mathf.MoveTowards(v.y, vy, (dive ? 24f : 52f) * Time.fixedDeltaTime));
            if (Mathf.Abs(want) > 0.1f && want > 0f != FacingRight) facingRight.Value = want > 0f;
            return true;
        }

        private const float MaxDrop = 18f;
        private float gustTop, stuckFor, lastDropY, restFor; private Vector2 lastDropPos;
        /// <summary>¿Ese suelo es para echarse a llorar? (mar, lava, charco, arenas, la orilla o una cuesta que da al agua)</summary>
        private static bool BadGround(float x, float g)
        {
            if (float.IsNaN(g) || g < SeaY() + 0.8f || Nasty(new Vector2(x, g))) return true;
            if (g > SeaY() + 5f) return false;
            float a = Under(x - 0.6f, g + 1f), b = Under(x + 0.6f, g + 1f); return float.IsNaN(a) || float.IsNaN(b) || a < g - 1.1f || b < g - 1.1f;
        }

        private static float SeaY() { var s = WaterDeathZone.Current; return s != null ? s.SurfaceY : -999f; }
        /// <summary>El primer suelo por debajo de ese punto (NaN = solo mar).</summary>
        private static float Under(float x, float from)
        {
            float sea = SeaY(); for (float y = from + 0.1f; y > sea + 0.15f; y -= 0.2f) if (DestructibleTerrain.IsSolidAtWorld(new Vector2(x, y)) || Sand(new Vector2(x, y))) return y;
            return float.NaN;
        }
        private static bool Sand(Vector2 p) => DestructibleTerrain.AlphaAtWorld(p) == DestructibleTerrain.QuicksandAlpha;
        /// <summary>Lava, charco hondo o arenas movedizas: ahí no se deja a nadie.</summary>
        private static bool Nasty(Vector2 g) => LavaPools.IsLava(g) || LavaPools.IsLava(g + Vector2.up * 0.25f) || WaterPools.IsWater(g + Vector2.up * 0.5f) || Sand(g) || Sand(g + Vector2.down * 0.25f);
        /// <summary>La columna más cercana con tierra firme, llana y por encima del agua (si no hay, la que sea con tierra).</summary>
        private static float SafeColumn(float x, DestructibleTerrain t)
        {
            float left = t.transform.position.x + 2f, right = left + t.WorldSize.x - 4f, top = t.transform.position.y + t.WorldSize.y;
            bool Good(float c, float slope)
            {
                if (c < left || c > right) return false; float a = Under(c, top), b = Under(c + 0.7f, top), d = Under(c - 0.7f, top);
                return !float.IsNaN(a + b + d) && a > SeaY() + 1f && !BadGround(c, a) && Mathf.Abs(a - b) < slope && Mathf.Abs(a - d) < slope && !Nasty(new Vector2(c, a)) && !Nasty(new Vector2(c + 0.7f, b)) && !Nasty(new Vector2(c - 0.7f, d));
            }
            foreach (float slope in new[] { 0.65f, 3f, 99f }) for (float r = 0f; r < t.WorldSize.x; r += 0.5f) { if (Good(x - r, slope)) return x - r; if (Good(x + r, slope)) return x + r; }
            return (left + right) * 0.5f;
        }

        private void Gust()
        {
            WorldDamagePopup.SpawnImpact((health != null ? health.BodyCenter : (Vector2)transform.position) + Vector2.up * 1.6f, Ratms.UI.Loc.T("¡Ahí no!"), new Color(0.75f, 0.9f, 1f));
            Sfx.Play(Sfx.Id.Whoosh, 0.7f);
        }

        [ServerRpc] private void LandedServerRpc() => LandedClientRpc();
        [ClientRpc]
        private void LandedClientRpc()
        {
            float feet = health != null ? health.FeetY : transform.position.y;
            Fx.LandDust(new Vector2(transform.position.x, feet), 0.7f); Sfx.Play(Sfx.Id.Squeak, 0.5f);
        }

        private bool dropHidden, wasDiving; private float nextHide, nextStreak;
        /// <summary>Va dentro del avión: ni rata ni nombre.</summary>
        public bool DropInside => Drop.Value == (byte)DropPhase.Aboard;

        /// <summary>(Todos los PCs) La lona, con la bandera del equipo.</summary>
        private void DropVisualTick()
        {
            // 0.99.20: dentro del avión no se la ve; al saltar, voltereta y rachas de aire
            bool alive = health == null || !health.IsDead.Value, inside = alive && Drop.Value == (byte)DropPhase.Aboard, dive = alive && Drop.Value == (byte)DropPhase.Diving;
            if (inside && Time.time >= nextHide) { nextHide = Time.time + 0.15f; dropHidden = true; foreach (var r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true; }
            else if (!inside && dropHidden) { dropHidden = false; nextHide = 0f; foreach (var r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false; }
            if (dive && !wasDiving) { var look = GetComponent<RatAppearance>(); if (look != null) look.Backflip(); }
            wasDiving = dive;
            if (dive && Time.time >= nextStreak) { nextStreak = Time.time + 0.03f; Fx.AirStreak(health != null ? health.BodyCenter : (Vector2)transform.position); }
            bool on = alive && Drop.Value == (byte)DropPhase.Falling;
            if (on && canopyView == null) { canopyView = Canopy.Open(TeamIndex.Value); Sfx.Play(Sfx.Id.Swish, 0.6f); }
            if (canopyView == null) return;
            if (on) canopyView.Hang(health != null ? health.BodyCenter : (Vector2)transform.position); else { canopyView.Fold(); canopyView = null; }
        }
    }
}
