using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.41 — EL DETONADOR DE LA RATA MUERTA (solo dibujo, en cada PC).
    ///
    ///  Como en Worms: cuando una rata se queda sin vida no revienta al
    ///  momento. Se queda donde está, saca una caja de TNT, suelta sus
    ///  últimas palabras, tiembla… aprieta el émbolo y ¡BUM!
    ///
    ///  La rata de verdad se apaga al morir (NetworkHealth.ApplyDeathVisual),
    ///  así que aquí se dibuja una COPIA de su último fotograma. Al acabar la
    ///  cuenta se llama a <see cref="NetworkHealth.BurstGore"/> (vísceras,
    ///  lápida, cámara lenta…). El DAÑO de la explosión no se hace aquí: lo
    ///  hace el servidor al mismo tiempo (NetworkTurnManager.DeathBlast).
    /// </summary>
    public class DeathBomb : MonoBehaviour
    {
        /// <summary>Segundos desde que muere hasta que revienta (igual en el servidor).</summary>
        public const float Fuse = 1.7f;

        private NetworkHealth health;
        private Vector2 body;
        private float t;
        private SpriteRenderer ratSr, boxSr, handleSr;
        private Vector3 ratBase;
        private float handleUp;
        private int nextBeep;
        private bool done;

        /// <summary>Empieza la animación para <paramref name="h"/>, que acaba de morir con el cuerpo en <paramref name="bodyCenter"/>.</summary>
        public static void Play(NetworkHealth h, Vector2 bodyCenter, float fuse = Fuse)
        {
            var go = new GameObject("DetonadorTNT");
            var d = go.AddComponent<DeathBomb>();
            d.t = Fuse - fuse;   // 0.99.13: con cómic delante, la cuenta empieza más tarde
            d.Init(h, bodyCenter);
        }

        private void Init(NetworkHealth h, Vector2 bodyCenter)
        {
            health = h;
            body = bodyCenter;
            var look = h != null ? h.GetComponent<RatAppearance>() : null;
            var mv = h != null ? h.GetComponent<NetworkPlayerMovement>() : null;
            bool right = mv == null || mv.FacingRight;
            int order = 50;

            // Copia de la rata tal y como estaba al morir.
            var src = look != null ? look.BodyRenderer : null;
            if (src != null && src.sprite != null)
            {
                var go = new GameObject("RataMoribunda");
                go.transform.SetParent(transform, false);
                ratSr = go.AddComponent<SpriteRenderer>();
                Ratms.World.GameLights.Light(ratSr);
                ratSr.sprite = src.sprite;
                ratSr.flipX = src.flipX;
                ratSr.sortingLayerID = src.sortingLayerID;
                ratSr.sortingOrder = src.sortingOrder;
                order = src.sortingOrder;
                go.transform.position = src.transform.position;
                go.transform.rotation = Quaternion.identity;
                go.transform.localScale = src.transform.lossyScale;
                ratBase = go.transform.position;
            }

            // Caja del TNT a sus pies, delante de la rata, y el émbolo encima.
            float feet = h != null ? h.FeetY : body.y - 0.3f;
            Vector2 boxAt = new Vector2(body.x + (right ? 0.42f : -0.42f), feet);
            var b = new GameObject("CajaTNT");
            b.transform.SetParent(transform, false);
            b.transform.position = boxAt;
            boxSr = b.AddComponent<SpriteRenderer>();
            Ratms.World.GameLights.Light(boxSr);
            boxSr.sprite = WeaponArt.DetonatorBox();
            boxSr.sortingOrder = order + 2;
            var hd = new GameObject("Embolo");
            hd.transform.SetParent(b.transform, false);
            handleSr = hd.AddComponent<SpriteRenderer>();
            Ratms.World.GameLights.Light(handleSr);
            handleSr.sprite = WeaponArt.DetonatorHandle();
            handleSr.sortingOrder = order + 1;   // por detrás de la caja: la barra se mete dentro
            handleUp = 0f;
            PlaceHandle();

            Fx.Dust(boxAt, Vector2.up, 4);
            Sfx.Play(Sfx.Id.Whack, 0.35f, 0.1f);

            // Últimas palabras.
            if (PlayerPrefs.GetInt("opt_laughs", 1) == 1)
                WorldDamagePopup.SpawnImpact(body + Vector2.up * 1.05f,
                    RatLines.Mix(RatLines.LastWords, RatLines.MemeLastWords), new Color(1f, 0.8f, 0.35f));
        }

        private void PlaceHandle()
        {
            // La barra sube 7 px al sacarla y baja de golpe al apretar.
            if (handleSr != null) handleSr.transform.localPosition = new Vector3(0f, (2f + 7f * handleUp) / 32f, 0f);
        }

        private void Update()
        {
            using var perfFrame = Ratms.World.PerfProbe.Time("cada fotograma: DeathBomb.Update");   // 0.95: prueba de rendimiento (no cuesta nada si no está encendida)
            if (done) return;
            t += Time.deltaTime;
            float k = t / Fuse;

            // El émbolo sube al principio y baja de golpe al final.
            float push0 = 0.78f, push1 = 0.9f;
            handleUp = k < 0.2f ? Mathf.Max(0f, k) / 0.2f : k < push0 ? 1f : k < push1 ? 1f - (k - push0) / (push1 - push0) : 0f;
            PlaceHandle();

            // La rata tiembla cada vez más y se pone roja al final.
            if (ratSr != null)
            {
                float shake = Mathf.Lerp(0.005f, 0.05f, k > 0f ? k * k : 0f);
                ratSr.transform.position = ratBase + new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake) * 0.5f, 0f);
                float red = Mathf.Clamp01((k - 0.5f) * 2f) * (0.5f + 0.5f * Mathf.Sin(t * 30f));
                ratSr.color = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), red);
            }

            // Pitidos de la cuenta atrás, cada vez más seguidos.
            int beeps = k < 0.4f ? 0 : k < 0.65f ? 1 : k < 0.8f ? 2 : 3;
            if (beeps > nextBeep)
            {
                nextBeep = beeps;
                if (!DeathReplay.Playing) Sfx.PlayPitched(Sfx.Id.Beep, 0.45f, 1f + beeps * 0.15f);
            }

            if (t >= Fuse) Boom();
        }

        private void Boom()
        {
            done = true;
            FinalCut.Blast(body);
            // La explosión con daño la hace el servidor; aquí, el espectáculo.
            if (health != null) health.BurstGore(body);
            else Fx.Gibs(body);
            // (El fogonazo, el "¡BUM!" y el ruido llegan del servidor: BlastFxClientRpc.)
            Destroy(gameObject);
        }
    }
}
