using UnityEngine;
using Ratms.World;

namespace Ratms.Networking
{
    /// <summary>0.99.28 — Qué aparato trae la carga.</summary>
    public enum Craft : byte
    {
        /// <summary>El bombardero de cuatro motores: bombas y minas.</summary>
        Bomber,
        /// <summary>El fumigador chamuscado: napalm.</summary>
        Burner,
        /// <summary>El reactor negro: la MOAB.</summary>
        Jet
    }

    /// <summary>
    ///  0.99.28 — EL AVIÓN que cruza la pantalla (solo visual, local; antes, un biplano para todo). Cada uno a su
    ///  manera: el bombardero cabecea y abre la bodega, el fumigador va soltando fuego y el reactor pasa como un rayo,
    ///  con llamarada, estela y estampido. Se destruye solo al salir.
    /// </summary>
    public class PlaneFlyby : MonoBehaviour
    {
        /// <summary>Todos los vuelos empiezan a esta distancia de donde sueltan la carga.</summary>
        public const float RunIn = 18f;
        private const float Px = 1f / 32f;
        public Craft Kind { get; private set; }

        private Vector2 pos;
        private float startX, size, speed, beginAt, dieAt, nextPuff, nextDrone;
        private int dir;
        private SpriteRenderer body, flame, bomb; private int bombKind;
        private SpriteRenderer[] props = System.Array.Empty<SpriteRenderer>();
        private bool acting, boomed;

        /// <param name="wait">Segundos hasta que entra (el reactor es tan rápido que tiene que esperar a su momento).</param>
        public static PlaneFlyby Launch(Craft kind, float targetX, float y, int dir, float speed, float wait = 0f, int bomb = 0)
        {
            var fly = new GameObject("Avion" + kind).AddComponent<PlaneFlyby>();
            fly.bombKind = bomb; fly.Init(kind, new Vector2(targetX - dir * RunIn, y), dir, speed, wait);
            return fly;
        }

        private void Init(Craft kind, Vector2 start, int direction, float spd, float wait)
        {
            Kind = kind; pos = start; startX = start.x; dir = direction; speed = spd;
            size = kind == Craft.Jet ? 1.5f : kind == Craft.Burner ? 1.25f : 1.1f;
            beginAt = Time.time + wait; dieAt = beginAt + (RunIn * 2f + 10f) / spd;
            body = gameObject.AddComponent<SpriteRenderer>(); body.sortingOrder = 80; body.sprite = Look(false);
            transform.localScale = new Vector3(dir * size, size, 1f);   // girado entero: las hélices van con él
            if (kind == Craft.Bomber)
            {
                props = new SpriteRenderer[3];
                for (int i = 0; i < 3; i++) props[i] = Prop(WeaponIcons.BomberProps[i * 2], WeaponIcons.BomberProps[i * 2 + 1], i == 0 ? 0.7f : i == 1 ? 0.82f : 0.95f, i == 0 ? 79 : 81);
            }
            else if (kind == Craft.Burner) props = new[] { Prop(WeaponIcons.BurnerProp[0], WeaponIcons.BurnerProp[1], 0.85f, 81) };
            else
            {
                flame = new GameObject("Llamarada").AddComponent<SpriteRenderer>(); flame.transform.SetParent(transform, false);
                flame.transform.localPosition = new Vector3(-88f, -2.4f, 0f) * Px; flame.sortingOrder = 79; flame.sprite = WeaponArt.JetFlame(0);
                bomb = new GameObject("Carga").AddComponent<SpriteRenderer>(); bomb.transform.SetParent(transform, false); bomb.transform.localPosition = new Vector3(4f, -16f, 0f) * Px; bomb.transform.localScale = Vector3.one * 0.62f; bomb.sortingOrder = 79; bomb.sprite = WeaponArt.Moab(bombKind);
                Sfx.PlayPitched(Sfx.Id.Rumble, 1f, 0.8f);   // se le oye antes de verlo
            }
            transform.position = pos; Show(wait <= 0f);
        }

        private SpriteRenderer Prop(float x, float y, float s, int order)
        {
            var p = new GameObject("Helice").AddComponent<SpriteRenderer>(); p.transform.SetParent(transform, false);
            p.transform.localPosition = new Vector3(x, y, 0f) * Px; p.transform.localScale = Vector3.one * s; p.sortingOrder = order;
            return p;
        }

        private void Show(bool on) { body.enabled = on; if (flame != null) flame.enabled = on; if (bomb != null) bomb.enabled = on; foreach (var p in props) p.enabled = on; }
        private Sprite Look(bool act) => Kind == Craft.Jet ? WeaponArt.Jet() : Kind == Craft.Burner ? WeaponArt.Burner(act) : WeaponArt.Plane(act);
        private Vector2 At(float x, float y) => transform.TransformPoint(new Vector3(x, y, 0f) * Px);

        private void Update()
        {
            using var perfFrame = PerfProbe.Time("cada fotograma: PlaneFlyby.Update");
            if (Time.time < beginAt) return;
            if (!body.enabled) Show(true);
            pos.x += dir * speed * Time.deltaTime;
            float gone = Mathf.Abs(pos.x - startX);
            bool now = Kind == Craft.Bomber ? gone > RunIn - 7f && gone < RunIn + 6f : gone > RunIn;
            if (now != acting)
            {
                acting = now; body.sprite = Look(acting); if (bomb != null) bomb.enabled = !acting;
                Sfx.Play(Sfx.Id.Metal, 0.6f);
                if (Kind == Craft.Bomber && acting) Fx.Dust(At(-22f, -14f), Vector2.down, 4);
            }
            for (int i = 0; i < props.Length; i++) props[i].sprite = WeaponArt.BomberProp((int)(Time.time * 34f + i) % 3);

            if (Kind == Craft.Jet) JetTick(gone);
            else
            {
                // El bombardero cabecea pesado; el fumigador, que va medio ardiendo, a trompicones.
                bool wild = Kind == Craft.Burner;
                transform.position = new Vector3(pos.x, pos.y + Mathf.Sin(Time.time * (wild ? 5.2f : 2.1f)) * (wild ? 0.14f : 0.1f), 0f);
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * (wild ? 3.7f : 1.6f)) * (wild ? 4f : 1.6f));
                if (Time.time >= nextPuff)
                {
                    nextPuff = Time.time + 0.045f;
                    if (wild)
                    {
                        Fx.FireSmoke(At(-58f, 4f), 1f);
                        if (!acting) Fx.Sparks(At(Random.value < 0.5f ? -7f : 14f, -21f), 1, new Color(1f, 0.6f, 0.2f), 0.5f, 2f);
                        GameLights.Add(At(2f, -20f), 3f, GameLights.Fire, 0.8f);
                    }
                    else
                    {
                        int e = Random.Range(0, 3);   // por el escape de uno de los motores
                        Fx.TrailPuff(At(WeaponIcons.BomberProps[e * 2] - 24f, WeaponIcons.BomberProps[e * 2 + 1] - 6f));
                    }
                }
                if (Time.time >= nextDrone) { nextDrone = Time.time + 1.6f; Sfx.PlayPitched(Sfx.Id.Plane, 0.6f, wild ? 1.25f : 0.8f); }
            }
            if (Time.time >= dieAt) Destroy(gameObject);
        }

        private void JetTick(float gone)
        {
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, 0f, dir * Mathf.Clamp((gone - RunIn) * 0.9f, 0f, 16f));   // ya sin la bomba, levanta el morro
            if (gone > RunIn) pos.y += speed * 0.16f * Mathf.Clamp01((gone - RunIn) / 8f) * Time.deltaTime;
            flame.sprite = WeaponArt.JetFlame((int)(Time.time * 26f) % 3);
            Vector2 tail = At(-98f, -2.4f); GameLights.Add(tail, 5f, GameLights.Fire, 1.6f);
            // La estela: a esta velocidad, varias bocanadas por fotograma
            float step = speed * Time.deltaTime; for (float d = 0f; d < step; d += 0.45f) Fx.TrailPuff(tail - new Vector2(dir * d, 0f));
            if (boomed || gone < RunIn - 1f) return;
            boomed = true;
            Sfx.PlayPitched(Sfx.Id.Thunder, 1f, 1.3f); Sfx.PlayPitched(Sfx.Id.Whoosh, 1f, 0.7f);
            Fx.SonicBoom(At(20f, 0f)); CameraFollow.Instance?.Shake(0.35f, 0.4f);
        }
    }
}
