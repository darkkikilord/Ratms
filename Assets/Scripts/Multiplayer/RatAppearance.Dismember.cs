using System.Collections.Generic;
using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.42 — DESPIECE. La rata que revienta (o pierde una extremidad) suelta
    ///  trozos de SU PROPIO dibujo: cabeza (con su casco, sus orejas y su
    ///  cigarro), patas, brazo, cola y el torso partido en dos. Cada trozo
    ///  lleva su pelaje, el ribete de su equipo, la sangre que ya tenía encima
    ///  y un corte en carne viva (sangre y hueso) por donde se ha separado.
    ///  Los trozos los mueve <see cref="BodyParts"/> y se quedan tirados por
    ///  el suelo el resto de la partida.
    ///
    ///  Es solo visual y local: cada PC lo calcula al recibir la muerte o la
    ///  mutilación, así no gasta red.
    /// </summary>
    public partial class RatAppearance
    {
        public enum Piece { Head, TorsoFront, TorsoBack, FrontLeg, BackLeg, Arm, Tail, Count }

        /// <summary>Un trozo ya listo: su sprite (pivote en su centro) y dónde estaba respecto al pivote de la rata (en unidades, sin escala).</summary>
        public struct Chunk
        {
            public Piece piece;
            public Sprite sprite;
            public Vector2 offset;
            public int pixels;
        }

        /// <summary>
        ///  ¡A PEDAZOS! Lanza todos los trozos de la rata desde donde está
        ///  ahora, alejándose de <paramref name="from"/>. Lo llama
        ///  <see cref="NetworkHealth.BurstGore"/> en cada PC.
        /// </summary>
        public void Dismember(Vector2 from)
        {
            if (!Fx.GoreOn || sr == null) return;
            bool right = movement == null || movement.FacingRight;
            if (Look.art != 0 && CustomRatArt.Has(Look.art))
            {
                // 0.50: rata dibujada a mano: trozos de su propio dibujo
                foreach (var (spr, off) in CustomRatArt.GridChunks(Look.art, Team, right, new Vector2(PivotX, PivotY)))
                {
                    Vector2 at = (Vector2)sr.transform.position + off / CustomRatArt.S * Scale050;
                    Vector2 dir = ((at - from).normalized * 0.9f + Vector2.up * 1.1f + Random.insideUnitCircle * 0.45f).normalized;
                    BodyParts.Throw(spr, at, dir * Random.Range(6f, 10f), Random.Range(300f, 900f) * (Random.value < 0.5f ? -1f : 1f), 2f, Scale050);
                }
                return;
            }
            var chunks = Slice(Look, Team, wound, splat, inj, right, Style);
            Vector3 origin = sr.transform.position;
            Vector3 sc = sr.transform.lossyScale;
            float scale = Mathf.Max(0.3f, (Mathf.Abs(sc.x) + Mathf.Abs(sc.y)) * 0.5f);
            Transform front = null, back = null;
            bool loose = NetworkTurnManager.LimbsOn;   // 1.0: patas, brazo y cola se quedan sueltos de verdad (NetworkTurnManager.Limbs.cs)
            foreach (var c in chunks)
            {
                if (loose && (c.piece == Piece.FrontLeg || c.piece == Piece.BackLeg || c.piece == Piece.Arm || c.piece == Piece.Tail)) { DestroySprite(c.sprite); continue; }
                Vector2 at = (Vector2)origin + c.offset * scale;
                Vector2 away = at - from;
                if (away.sqrMagnitude < 0.0004f) away = Random.insideUnitCircle;
                Vector2 dir = (away.normalized * 0.9f + Vector2.up * 1.1f + Random.insideUnitCircle * 0.45f).normalized;
                float speed = c.piece == Piece.TorsoFront || c.piece == Piece.TorsoBack ? Random.Range(4f, 7f) : Random.Range(6f, 10.5f);
                float bleed = c.piece == Piece.TorsoFront || c.piece == Piece.TorsoBack ? 4f : c.piece == Piece.Head ? 3f : 2f;
                var thrown = BodyParts.Throw(c.sprite, at, dir * speed, Random.Range(300f, 900f) * (Random.value < 0.5f ? -1f : 1f), bleed, scale);
                if (c.piece == Piece.TorsoFront) front = thrown; else if (c.piece == Piece.TorsoBack) back = thrown;
            }
            GutRope.Tie(front, back);   // 0.99.3: las dos mitades del torso, unidas por las tripas
            Fx.BloodRun(origin, 10);
        }

        /// <summary>
        ///  Mutilación: suelta la extremidad que acaba de perder (la pata o el
        ///  brazo de verdad, con su pie rosa y sus uñas), sacada de su dibujo
        ///  entero. <paramref name="zone"/> como en <see cref="NetworkHealth.ZoneLegs"/>.
        /// </summary>
        public void DropLimb(int zone, int lostSoFar, Vector2 from)
        {
            if (!Fx.GoreOn || sr == null) return;
            Piece want = zone == NetworkHealth.ZoneLegs ? (lostSoFar >= 2 || Look.pegLeg ? Piece.BackLeg : Piece.FrontLeg)
                       : zone == NetworkHealth.ZoneArms ? Piece.Arm : Piece.Count;
            if (want == Piece.Count) return;   // la cabeza (ojo) ya la pinta Fx.LimbOff
            bool right = movement == null || movement.FacingRight;
            // Del dibujo SIN mutilaciones: la extremidad que se cae aún estaba entera.
            foreach (var c in Slice(Look, Team, wound, splat, inj.Whole, right, Style))
            {
                if (c.piece != want) { if (c.sprite != null) DestroySprite(c.sprite); continue; }
                Vector3 sc = sr.transform.lossyScale;
                float scale = Mathf.Max(0.3f, (Mathf.Abs(sc.x) + Mathf.Abs(sc.y)) * 0.5f);
                Vector2 at = (Vector2)sr.transform.position + c.offset * scale;
                Vector2 away = at - from;
                if (away.sqrMagnitude < 0.0004f) away = Vector2.right * (right ? 1f : -1f);
                Vector2 v = (away.normalized + Vector2.up * 1.3f + Random.insideUnitCircle * 0.3f).normalized * Random.Range(5f, 8f);
                if (NetworkTurnManager.LimbsOn) DestroySprite(c.sprite);   // 1.0: la que vuela es la que se puede recoger
                else BodyParts.Throw(c.sprite, at, v, Random.Range(400f, 900f) * (Random.value < 0.5f ? -1f : 1f), 2.5f, scale);
                StumpSpurt.Attach(transform, at, away.normalized + Vector2.up * 0.6f, 3.2f);   // 0.99.3: el muñón sangra a pulsos
            }
        }

        private static void DestroySprite(Sprite s)
        {
            if (s == null) return;
            var t = s.texture;
            Object.Destroy(s);
            if (t != null) Object.Destroy(t);
        }

        /// <summary>
        ///  Corta el dibujo (fotograma quieto) en trozos. Cada píxel va al trozo
        ///  cuya forma de la anatomía le queda más cerca; donde dos trozos se
        ///  tocan queda el corte: sangre, carne viva y la punta del hueso.
        /// </summary>
        public static List<Chunk> Slice(RatLook look, Color32 team, int wound, int splat, RatMarks inj, bool facingRight, RatStyle? style = null)
        {
            var (mat, shade) = DrawMat(Frame.Idle0, look, wound, splat, inj, style);   // 1.0: con su ropa y sus piezas
            var a = BodyOf(look, style ?? RatStyle.None);
            int legsLost = inj & 3, armsLost = (inj >> 2) & 3;
            bool peg = (inj & 32) != 0;
            bool frontLegGone = legsLost >= 1 && !(peg || look.pegLeg);   // pata de palo: sale volando igual
            bool backLegGone = legsLost >= 2 || (legsLost == 1 && look.pegLeg);
            bool armGone = armsLost >= 1 || look.oneArm;
            int yShift = legsLost >= 2 && !peg ? Mathf.Max(1, a.legH) : 0;   // a rastras: el dibujo va más abajo

            var owner = new byte[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int i = y * S + x;
                    owner[i] = 255;
                    if (mat[i] == Empty) continue;
                    owner[i] = (byte)Classify(a, (x - OX + 0.5f) / K, (y - OY + 0.5f) / K + yShift, frontLegGone, backLegGone, armGone);
                }

            var result = new List<Chunk>();
            for (int k = 0; k < (int)Piece.Count; k++)
            {
                var pm = new byte[S * S];
                var ps = new sbyte[S * S];
                int n = 0; float sx = 0f, sy = 0f;
                for (int i = 0; i < S * S; i++)
                {
                    if (owner[i] != k) continue;
                    pm[i] = mat[i]; ps[i] = shade[i];
                    n++; sx += i % S + 0.5f; sy += i / S + 0.5f;
                }
                if (n < 9) continue;

                // EL CORTE: los píxeles de este trozo que tocan otro trozo se
                // vuelven carne viva; en las extremidades asoma el hueso.
                var cut = new List<int>();
                for (int i = 0; i < S * S; i++)
                {
                    if (owner[i] != k) continue;
                    int x = i % S, y = i / S;
                    if (Other(owner, x - 1, y, k) || Other(owner, x + 1, y, k) || Other(owner, x, y - 1, k) || Other(owner, x, y + 1, k))
                        cut.Add(i);
                }
                bool limb = k == (int)Piece.FrontLeg || k == (int)Piece.BackLeg || k == (int)Piece.Arm || k == (int)Piece.Head;
                int me = k;
                PaintCut(pm, ps, cut, i => owner[i] == me, ribs: !limb);   // 0.99.3

                float cx = sx / n, cy = sy / n;
                if (!facingRight)
                {
                    Mirror(pm); Mirror(ps);
                    cx = S - cx;
                }
                var sprite = ToSprite(pm, ps, look, team, new Vector2(cx, cy), style);
                float pivotX = facingRight ? PivotX * K + OX : S - PivotX * K - OX;
                result.Add(new Chunk
                {
                    piece = (Piece)k,
                    sprite = sprite,
                    offset = new Vector2((cx - pivotX) / PPU, (cy - PivotY * K - OY) / PPU),
                    pixels = n,
                });
            }
            return result;
        }

        private static bool Other(byte[] owner, int x, int y, int k)
        {
            if (x < 0 || y < 0 || x >= S || y >= S) return false;
            byte o = owner[y * S + x];
            return o != 255 && o != k;
        }

        private static void Mirror<T>(T[] m)
        {
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S / 2; x++)
                {
                    int i = y * S + x, j = y * S + (S - 1 - x);
                    (m[i], m[j]) = (m[j], m[i]);
                }
        }

        /// <summary>¿A qué trozo pertenece el punto (x, y) del lienzo (sin mirar a la izquierda)?</summary>
        private static Piece Classify(Anat a, float x, float y, bool frontLegGone, bool backLegGone, bool armGone)
        {
            float dBody = Sq((x - a.bx) / a.brx) + Sq((y - a.by) / a.bry);
            if (a.hump) dBody = Mathf.Min(dBody, Sq((x - (a.bx - 1.8f)) / 4.4f) + Sq((y - (a.by + 3.2f)) / 3.8f));
            float hcx = a.hx + a.snoutLen * 0.35f;
            float dHead = Sq((x - hcx) / (a.hrx + a.snoutLen * 0.75f)) + Sq((y - (a.hy - 0.3f)) / (a.hry + 1.2f));

            // Patas: lo de abajo, cerca de cada una
            if (y <= 1.5f + a.legH && (y <= 2.6f || dBody > 0.8f))
            {
                float dB = Mathf.Abs(x - (a.backLegX + 1.8f)), dF = Mathf.Abs(x - (a.frontLegX + 1.8f));
                if (Mathf.Min(dB, dF) <= 3.2f)
                {
                    Piece leg = dF <= dB ? Piece.FrontLeg : Piece.BackLeg;
                    bool gone = leg == Piece.FrontLeg ? frontLegGone : backLegGone;
                    if (!gone) return leg;   // el muñón vendado se queda en el torso
                }
            }

            // Brazo de delante (y el puño)
            if (!armGone)
            {
                float dArm = Sq((x - a.armX) / (a.armR + 1.3f)) + Sq((y - a.armY) / (a.armR * 0.7f + 1.2f));
                if (dArm <= 1f && x >= a.armX - a.armR * 0.5f && dHead > 0.8f) return Piece.Arm;
            }

            // Cola (y la capa, que cuelga por detrás)
            if (x < a.bx - a.brx * 0.55f && dBody > 1.05f && dHead > 1f) return Piece.Tail;

            // Cabeza: casco, orejas, hocico, bigotes...
            if (y > a.hy + a.hry * 0.4f && dBody > 1f) return Piece.Head;
            if (dHead < dBody && dHead <= 1.6f) return Piece.Head;
            if (dBody > 1.6f && dHead < dBody) return Piece.Head;

            // El torso, partido por la mitad
            return x >= a.bx + 0.5f ? Piece.TorsoFront : Piece.TorsoBack;
        }

        private static float Sq(float v) => v * v;
    }
}
