using Unity.Netcode;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.50 — Más estados de la rata (bloque 2 de armas):
    ///   · TAMAÑO (rayo encogedor / agrandador): <see cref="SizeMul"/> SIN LÍMITE
    ///     práctico. Escala el colisionador, el dibujo, cuánto vuela con los
    ///     golpes, la velocidad... Diminuta: el viento se la lleva. Enorme: al
    ///     andar rompe el suelo a cada paso.
    ///   · PEGADA (lanzapegamento): en su próximo turno no anda ni salta. El
    ///     agua la despega.
    ///   · MOJADA: le ha caído agua hace poco (o está en el mar). Las avispas no
    ///     la persiguen y el pegamento se suelta.
    /// </summary>
    public partial class NetworkPlayerMovement
    {
        // ==============================================================
        //  TAMAÑO
        // ==============================================================
        /// <summary>Tamaño de la rata (1 = normal). Lo cambian los rayos.</summary>
        public readonly NetworkVariable<float> SizeMul = new(1f);

        /// <summary>Límites solo para que la física no reviente; para el jugador es "sin límite".</summary>
        public const float MinSize = 0.12f, MaxSize = 7f;

        /// <summary>(Servidor) Multiplica el tamaño.</summary>
        public void ResizeServer(float factor)
        {
            if (!IsServer) return;
            SizeMul.Value = Mathf.Clamp(SizeMul.Value * factor, MinSize, MaxSize);
        }

        /// <summary>Las ventajas del cuerpo, escaladas con el tamaño.</summary>
        private static RatLook.BodyStats ScaleBody(RatLook.BodyStats s, float size)
        {
            if (Mathf.Approximately(size, 1f) || size <= 0f) return s;
            s.hitW = (s.hitW > 0f ? s.hitW : 1f) * size;
            s.hitH = (s.hitH > 0f ? s.hitH : 1f) * size;
            s.visual = (s.visual > 0f ? s.visual : 1f) * size;
            s.knock *= Mathf.Pow(size, -0.6f);                         // las chiquitinas vuelan más
            s.speed *= Mathf.Clamp(Mathf.Pow(size, 0.25f), 0.6f, 1.6f); // zancadas más largas
            s.jump *= Mathf.Clamp(Mathf.Pow(size, 0.2f), 0.7f, 1.4f);
            s.melee *= Mathf.Clamp(size, 0.35f, 3f);
            s.fall *= Mathf.Clamp(size, 0.2f, 2.5f);                    // una hormiga no se hace daño al caer
            return s;
        }

        /// <summary>Diminuta con viento: el viento la arrastra (y no se "aparca").</summary>
        public bool WindBlown
        {
            get
            {
                if (SizeMul.Value >= 0.5f) return false;
                var tm = NetworkTurnManager.Instance;
                return tm != null && Mathf.Abs(tm.Wind.Value) > 0.08f && !BalloonOn.Value;
            }
        }

        private float nextStompAt;

        [ServerRpc]
        private void StompServerRpc(Vector2 feet, float size)
        {
            size = Mathf.Clamp(size, 1f, MaxSize);
            if (SizeMul.Value < 1.8f) return;
            NetworkDestructibleTerrain.Instance?.ServerDig(feet + Vector2.down * 0.1f, 0.16f * size);
            foreach (var m in FindObjectsByType<NetworkPlayerMovement>(FindObjectsSortMode.None))
            {
                if (m == null || m == this || !m.IsSpawned) continue;
                var h = m.GetComponent<NetworkHealth>();
                if (h == null || h.IsDead.Value) continue;
                if (Vector2.Distance(h.BodyCenter, feet) > 0.55f * size) continue;
                h.ApplyDamageServer(Mathf.RoundToInt(3f * size), h.BodyCenter, DamageType.Melee, feet, DamageCause.Aplastada);
                h.ApplyKnockbackClientRpc(new Vector2(Mathf.Sign(h.BodyCenter.x - feet.x) * 3f, 4f), 0.3f);
            }
            StompClientRpc(feet, size);
        }

        [ClientRpc]
        private void StompClientRpc(Vector2 feet, float size)
        {
            Fx.Dust(feet, Vector2.up, Mathf.RoundToInt(3 + size * 2));
            Sfx.Play(Sfx.Id.Thud, Mathf.Clamp01(0.3f + size * 0.1f), 0.1f);
            CameraFollow.Instance?.Shake(Mathf.Min(0.5f, 0.06f * size), 0.25f);
        }

        // ==============================================================
        //  PEGAMENTO Y AGUA
        // ==============================================================
        /// <summary>Pegada: en su próximo turno no anda ni salta.</summary>
        public readonly NetworkVariable<bool> Glued = new(false);
        private float wetUntil;         // servidor
        private float nextGlueMsg;      // dueño
        private SpriteRenderer glueSr;  // todos

        /// <summary>(Servidor) ¡Pringada!</summary>
        public void GlueServer()
        {
            if (!IsServer || (health != null && health.IsDead.Value)) return;
            if (Time.time < wetUntil) return;   // mojada no se pega
            if (!Glued.Value) GlueFxClientRpc(true);
            Glued.Value = true;
        }

        /// <summary>(Servidor) Se despega.</summary>
        public void UnglueServer(bool byWater)
        {
            if (!IsServer || !Glued.Value) return;
            Glued.Value = false;
            if (byWater) GlueFxClientRpc(false);
        }

        [ClientRpc]
        private void GlueFxClientRpc(bool stuck)
        {
            Vector2 at = health != null ? health.BodyCenter : (Vector2)transform.position;
            WorldDamagePopup.SpawnImpact(at + Vector2.up * 1f, stuck ? "¡PRINGADA!" : "¡DESPEGADA!", new Color(1f, 0.92f, 0.45f));
        }

        /// <summary>(Servidor) Le ha caído agua: se despega y las avispas la dejan.</summary>
        public void MarkWetServer(float seconds)
        {
            if (!IsServer) return;
            wetUntil = Mathf.Max(wetUntil, Time.time + seconds);
            if (Glued.Value) UnglueServer(true);
        }

        /// <summary>(Servidor) ¿Está mojada (agua encima hace poco o metida en el mar)?</summary>
        public bool IsWetServer
        {
            get
            {
                if (Time.time < wetUntil) return true;
                var sea = Ratms.World.WaterDeathZone.Current;
                return sea != null && health != null && health.FeetY < sea.SurfaceY + 0.3f;
            }
        }

        /// <summary>(Dueño) ¿No puede saltar porque está pegada? Avisa con un globito.</summary>
        private bool GluedBlocksJump()
        {
            if (!Glued.Value) return false;
            if (Time.time >= nextGlueMsg && health != null)
            {
                nextGlueMsg = Time.time + 1.2f;
                WorldDamagePopup.SpawnImpact(health.BodyCenter + Vector2.up * 0.9f, "¡Estoy pegada!", new Color(1f, 0.92f, 0.45f));
            }
            return true;
        }

        /// <summary>0.50: ¿pisa barro? (despacio y salta poco)</summary>
        private bool OnMud()
        {
            var col = GetComponent<Collider2D>();
            if (col == null) return false;
            Vector2 feet = new Vector2(col.bounds.center.x, col.bounds.min.y);
            return Ratms.World.DestructibleTerrain.AlphaAtWorld(feet + Vector2.down * 0.06f) == Ratms.World.DestructibleTerrain.MudAlpha;
        }

        /// <summary>0.50: ¿está metida en arenas movedizas?</summary>
        public bool InQuicksand
        {
            get
            {
                var col = GetComponent<Collider2D>();
                if (col == null) return false;
                byte q = Ratms.World.DestructibleTerrain.QuicksandAlpha;
                Vector2 c = col.bounds.center;
                return Ratms.World.DestructibleTerrain.AlphaAtWorld(new Vector2(c.x, col.bounds.min.y + 0.05f)) == q
                    || Ratms.World.DestructibleTerrain.AlphaAtWorld(c) == q;
            }
        }

        /// <summary>0.50: ¿pisa el hielo de la helada? (resbala como en la nieve)</summary>
        private bool OnIce()
        {
            var col = GetComponent<Collider2D>();
            if (col == null) return false;
            Vector2 feet = new Vector2(col.bounds.center.x, col.bounds.min.y);
            if (WeatherFx.Current == Weather.Helada && IceSheets.OutsideMap(feet)) return true;   // las planchas de fuera del mapa
            return Ratms.World.DestructibleTerrain.IsIceAtWorld(feet);
        }

        // ==============================================================
        //  TICKS
        // ==============================================================
        private void Status2ServerUpdate()
        {
            if (Glued.Value && health != null && health.IsDead.Value) Glued.Value = false;
            PinServerUpdate();
        }

        /// <summary>(Dueño) Viento sobre la diminuta y pisotones de la gigante. Nunca corta el paso.</summary>
        private bool Status2FixedTick()
        {
            if (Status3FixedTick()) return true;
            if (PinFixedTick()) return true;   // 0.99.22
            // Arenas movedizas: te hundes despacito; andar cuesta y saltar casi no sirve.
            if (InQuicksand && (health == null || !health.IsDead.Value))
            {
                Unpark();
                Vector2 v = rb.linearVelocity;
                v.x = Mathf.MoveTowards(v.x, CanControl() ? inputX * 1.3f : 0f, 6f * Time.fixedDeltaTime);
                v.y = Mathf.Clamp(v.y, -0.55f, 2.4f);
                rb.linearVelocity = v;
                rb.linearDamping = 0f;
                return true;
            }
            if (WindBlown)
            {
                var tm = NetworkTurnManager.Instance;
                float wind = tm != null ? tm.Wind.Value : 0f;
                Unpark();
                bool air = !HasFootContact();
                float k = (0.5f - SizeMul.Value) * 2f;   // 0 (media) → 0.76 (mínima)
                Vector2 v = rb.linearVelocity;
                v.x += wind * k * (air ? 14f : 7f) * Time.fixedDeltaTime;
                rb.linearVelocity = v;
            }
            if (SizeMul.Value >= 1.8f && CanControl() && Mathf.Abs(inputX) > 0.1f && Time.time >= nextStompAt && HasFootContact())
            {
                nextStompAt = Time.time + 0.32f;
                var col = GetComponent<Collider2D>();
                Vector2 feet = col != null ? new Vector2(col.bounds.center.x + Mathf.Sign(inputX) * col.bounds.extents.x * 0.5f, col.bounds.min.y) : (Vector2)transform.position;
                StompServerRpc(feet, SizeMul.Value);
            }
            return false;
        }

        private void Status2LateUpdate()
        {
            Status3LateUpdate(); PinLateUpdate();
            bool glued = Glued.Value && (health == null || !health.IsDead.Value) && !TeleShow.Hides(this);   // 0.99.25: mientras viaja no se ve
            if (glued && glueSr == null)
            {
                var go = new GameObject("Pegamento");
                glueSr = go.AddComponent<SpriteRenderer>();
                Ratms.World.GameLights.Light(glueSr);
                glueSr.sprite = WeaponArt.GluePuddle();   // 0.99.6
                glueSr.sortingOrder = 57;
            }
            GlueStrands(glued);   // 0.99.6
            if (glueSr == null) return;
            if (glueSr.gameObject.activeSelf != glued) glueSr.gameObject.SetActive(glued);
            if (!glued) return;
            var col = GetComponent<Collider2D>();
            Vector2 feet = col != null ? new Vector2(col.bounds.center.x, col.bounds.min.y) : (Vector2)transform.position;
            glueSr.transform.position = new Vector3(feet.x, feet.y, 0f);
            glueSr.transform.localScale = new Vector3(1f + 0.03f * Mathf.Sin(Time.time * 2.2f), 1f - 0.05f * Mathf.Sin(Time.time * 2.2f), 1f) * Mathf.Max(0.6f, SizeMul.Value) * 0.95f;
        }

        // ---- 0.99.6: hilos de cola entre la rata y el suelo; se estiran si algo la empuja ----
        private LineRenderer[] strands; private RatAppearance strainLook;
        private readonly Vector2[] strandFeet = new Vector2[6];
        private static Material strandMat;

        private void GlueStrands(bool on)
        {
            if (!on)
            {
                if (strands != null) { foreach (var l in strands) if (l != null) Destroy(l.gameObject); strands = null; }
                return;
            }
            if (strainLook == null) strainLook = GetComponent<RatAppearance>();
            Vector2 c = (health != null ? health.BodyCenter : (Vector2)transform.position) + Vector2.up * (strainLook != null ? strainLook.StrainNow : 0f);   // 0.99.25: tira de ellos
            float size = Mathf.Max(0.6f, SizeMul.Value), feetY = health != null ? health.FeetY : c.y - 0.4f;
            if (strands == null)
            {
                if (strandMat == null) strandMat = new Material(Shader.Find("Sprites/Default"));
                strands = new LineRenderer[strandFeet.Length];
                for (int i = 0; i < strands.Length; i++)
                {
                    strandFeet[i] = new Vector2(c.x + (i - 2.5f) * 0.2f * size, feetY + 0.03f);
                    var l = new GameObject("HiloDeCola").AddComponent<LineRenderer>();
                    l.sharedMaterial = strandMat; l.positionCount = 7; l.sortingOrder = 58; l.numCapVertices = 2;
                    l.startColor = new Color(0.98f, 0.86f, 0.3f, 0.95f); l.endColor = new Color(1f, 0.95f, 0.55f, 0.85f);
                    strands[i] = l;
                }
            }
            for (int i = 0; i < strands.Length; i++)
            {
                Vector2 b = c + new Vector2((i - 2.5f) * 0.11f, (i % 2 == 0 ? -0.05f : -0.2f)) * size;
                float len = Vector2.Distance(strandFeet[i], b);
                if (len > 2.6f * size) strandFeet[i] = new Vector2(b.x + (i - 2.5f) * 0.09f * size, feetY + 0.03f);   // se rompe y se vuelve a pegar
                float thin = Mathf.Clamp(0.075f / Mathf.Max(0.5f, len * 1.6f), 0.018f, 0.075f);
                strands[i].startWidth = thin * 1.7f; strands[i].endWidth = thin;
                for (int k = 0; k < 7; k++)
                {
                    float t = k / 6f, sag = 4f * t * (1f - t);
                    Vector2 p = Vector2.Lerp(strandFeet[i], b, t);
                    strands[i].SetPosition(k, new Vector3(p.x + sag * 0.05f * Mathf.Sin(Time.time * 3f + i * 1.7f), p.y - sag * 0.1f / Mathf.Max(0.6f, len), 0f));
                }
            }
        }

        private void DestroyStatus2Visuals()
        {
            GlueStrands(false);
            DestroyStatus3Visuals();
            if (glueSr != null) Destroy(glueSr.gameObject);
            PinDestroy();
        }
    }
}
