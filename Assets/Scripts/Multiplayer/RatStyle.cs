using UnityEngine;

namespace Ratms.Networking
{
    /// <summary>
    ///  0.99 — EL ESTILO DE UNA RATA (lo nuevo de la personalización, encima de
    ///  <see cref="RatLook"/>): una ranura por sitio del cuerpo, cada una con su
    ///  objeto (0 = nada, se queda lo de <see cref="RatLook"/>) y su COLOR (de una
    ///  paleta de 32), más las proporciones (cabeza, barriga, patas y cola).
    ///  Viaja por red en cinco <c>ulong</c> (<see cref="Pack"/>); 0,0,0 = sin estilo.
    /// </summary>
    public struct RatStyle
    {
        public enum Slot { Hat, Face, Mouth, Neck, Back, Hand, Outfit, Shoes, Tail, Tattoo, Pattern }
        public const int SlotCount = 11;

        // Objeto y color de cada ranura (índices de Cosmetics)
        public byte hat, face, mouth, neck, back, hand, outfit, shoes, tail, tattoo, pattern;
        public byte hatCol, faceCol, mouthCol, neckCol, backCol, handCol, outfitCol, outfit2Col, shoesCol, tailCol, tattooCol, patternCol;
        // Proporciones: 0..6, 3 = normal
        public byte headSize, bellySize, legSize, tailSize;
        /// <summary>1.0: las piezas del cuerpo (creador de ratas). Por defecto, la de siempre.</summary>
        public RatBuild build;

        public static RatStyle None => new RatStyle { headSize = 3, bellySize = 3, legSize = 3, tailSize = 3 };

        public bool IsNone => hat == 0 && face == 0 && mouth == 0 && neck == 0 && back == 0 && hand == 0 && outfit == 0
                              && shoes == 0 && tail == 0 && tattoo == 0 && pattern == 0 && headSize == 3 && bellySize == 3 && legSize == 3 && tailSize == 3 && build.IsNone;

        public byte Item(Slot s) => s switch
        {
            Slot.Hat => hat, Slot.Face => face, Slot.Mouth => mouth, Slot.Neck => neck, Slot.Back => back, Slot.Hand => hand,
            Slot.Outfit => outfit, Slot.Shoes => shoes, Slot.Tail => tail, Slot.Tattoo => tattoo, _ => pattern,
        };

        public void SetItem(Slot s, byte v)
        {
            switch (s)
            {
                case Slot.Hat: hat = v; break; case Slot.Face: face = v; break; case Slot.Mouth: mouth = v; break;
                case Slot.Neck: neck = v; break; case Slot.Back: back = v; break; case Slot.Hand: hand = v; break;
                case Slot.Outfit: outfit = v; break; case Slot.Shoes: shoes = v; break; case Slot.Tail: tail = v; break;
                case Slot.Tattoo: tattoo = v; break; default: pattern = v; break;
            }
        }

        public byte Color(Slot s) => s switch
        {
            Slot.Hat => hatCol, Slot.Face => faceCol, Slot.Mouth => mouthCol, Slot.Neck => neckCol, Slot.Back => backCol, Slot.Hand => handCol,
            Slot.Outfit => outfitCol, Slot.Shoes => shoesCol, Slot.Tail => tailCol, Slot.Tattoo => tattooCol, _ => patternCol,
        };

        public void SetColor(Slot s, byte v)
        {
            v = (byte)(v % Palette.Length);
            switch (s)
            {
                case Slot.Hat: hatCol = v; break; case Slot.Face: faceCol = v; break; case Slot.Mouth: mouthCol = v; break;
                case Slot.Neck: neckCol = v; break; case Slot.Back: backCol = v; break; case Slot.Hand: handCol = v; break;
                case Slot.Outfit: outfitCol = v; break; case Slot.Shoes: shoesCol = v; break; case Slot.Tail: tailCol = v; break;
                case Slot.Tattoo: tattooCol = v; break; default: patternCol = v; break;
            }
        }

        // ------------------------------------------------------------
        //  Paleta (32 colores con nombre)
        // ------------------------------------------------------------
        public static readonly Color32[] Palette =
        {
            new(214, 50, 46, 255), new(150, 24, 30, 255), new(236, 120, 40, 255), new(250, 200, 50, 255),
            new(246, 232, 120, 255), new(120, 190, 60, 255), new(40, 120, 50, 255), new(30, 70, 40, 255),
            new(60, 200, 180, 255), new(40, 140, 220, 255), new(30, 60, 150, 255), new(20, 30, 80, 255),
            new(140, 80, 200, 255), new(90, 40, 130, 255), new(236, 110, 180, 255), new(250, 190, 210, 255),
            new(250, 250, 248, 255), new(200, 200, 204, 255), new(130, 130, 138, 255), new(70, 70, 76, 255),
            new(26, 24, 28, 255), new(130, 80, 40, 255), new(90, 54, 30, 255), new(200, 160, 110, 255),
            new(230, 200, 150, 255), new(230, 180, 60, 255), new(196, 198, 210, 255), new(180, 110, 60, 255),
            new(110, 120, 60, 255), new(160, 60, 90, 255), new(80, 200, 250, 255), new(255, 90, 60, 255),
        };

        public static readonly string[] PaletteNames =
        {
            "rojo", "granate", "naranja", "amarillo", "limón", "verde hierba", "verde botella", "verde militar",
            "turquesa", "azul cielo", "azul marino", "azul noche", "morado", "berenjena", "rosa chicle", "rosa palo",
            "blanco", "gris claro", "gris", "gris oscuro", "negro", "marrón", "chocolate", "beige",
            "crema", "oro", "plata", "cobre", "caqui", "burdeos", "celeste neón", "coral",
        };

        // ------------------------------------------------------------
        //  Empaquetado: A = gorro, cara, boca, cuello, espalda (+ colores)
        //               B = mano, ropa (2 colores), zapatos, cola, tatuaje (+ colores)
        //               C = estampado (+ color) y proporciones. Bit 63 de C = hay estilo.
        // ------------------------------------------------------------
        private const ulong HasStyle = 1UL << 63;

        public (ulong a, ulong b, ulong c, ulong d, ulong e) Pack()
        {
            if (IsNone) return (0, 0, 0, 0, 0);
            ulong A = 0, B = 0, C = 0; int s;
            void Put(ref ulong w, uint v, int bits) { w |= ((ulong)v & ((1UL << bits) - 1)) << s; s += bits; }
            s = 0;
            Put(ref A, hat, 8); Put(ref A, hatCol, 5); Put(ref A, face, 7); Put(ref A, faceCol, 5); Put(ref A, mouth, 7); Put(ref A, mouthCol, 5);
            Put(ref A, neck, 7); Put(ref A, neckCol, 5); Put(ref A, back, 7); Put(ref A, backCol, 5);
            s = 0;
            Put(ref B, hand, 7); Put(ref B, handCol, 5); Put(ref B, outfit, 7); Put(ref B, outfitCol, 5); Put(ref B, outfit2Col, 5);
            Put(ref B, shoes, 6); Put(ref B, shoesCol, 5); Put(ref B, tail, 6); Put(ref B, tailCol, 5); Put(ref B, tattoo, 6); Put(ref B, tattooCol, 5);
            s = 0;
            Put(ref C, pattern, 7); Put(ref C, patternCol, 5); Put(ref C, headSize, 3); Put(ref C, bellySize, 3); Put(ref C, legSize, 3); Put(ref C, tailSize, 3);
            var (D, E) = build.Pack();   // 1.0
            return (A, B, C | HasStyle, D, E);
        }

        public static RatStyle Unpack(ulong A, ulong B, ulong C, ulong D = 0, ulong E = 0)
        {
            if ((C & HasStyle) == 0) return None;
            var r = new RatStyle(); int s;
            uint Get(ulong w, int bits) { uint v = (uint)((w >> s) & ((1UL << bits) - 1)); s += bits; return v; }
            s = 0;
            r.hat = (byte)Get(A, 8); r.hatCol = (byte)Get(A, 5); r.face = (byte)Get(A, 7); r.faceCol = (byte)Get(A, 5); r.mouth = (byte)Get(A, 7); r.mouthCol = (byte)Get(A, 5);
            r.neck = (byte)Get(A, 7); r.neckCol = (byte)Get(A, 5); r.back = (byte)Get(A, 7); r.backCol = (byte)Get(A, 5);
            s = 0;
            r.hand = (byte)Get(B, 7); r.handCol = (byte)Get(B, 5); r.outfit = (byte)Get(B, 7); r.outfitCol = (byte)Get(B, 5); r.outfit2Col = (byte)Get(B, 5);
            r.shoes = (byte)Get(B, 6); r.shoesCol = (byte)Get(B, 5); r.tail = (byte)Get(B, 6); r.tailCol = (byte)Get(B, 5); r.tattoo = (byte)Get(B, 6); r.tattooCol = (byte)Get(B, 5);
            s = 0;
            r.pattern = (byte)Get(C, 7); r.patternCol = (byte)Get(C, 5);
            r.headSize = (byte)Mathf.Min(6, (int)Get(C, 3)); r.bellySize = (byte)Mathf.Min(6, (int)Get(C, 3));
            r.legSize = (byte)Mathf.Min(6, (int)Get(C, 3)); r.tailSize = (byte)Mathf.Min(6, (int)Get(C, 3));
            r.build = RatBuild.Unpack(D, E);
            // Objetos fuera de catálogo (de una versión más nueva): nada
            for (int i = 0; i < SlotCount; i++) if (r.Item((Slot)i) > Cosmetics.CountOf((Slot)i)) r.SetItem((Slot)i, 0);
            return r;
        }

        /// <summary>Clave corta para cachés de dibujo.</summary>
        public long Hash { get { var (a, b, c, d, e) = Pack(); return (long)(a * 31 ^ b * 1000003 ^ c * 7919 ^ d * 0x9E3779B97F4A7C15UL ^ (e * 0xC2B2AE3D27D4EB4FUL + (e >> 29))); } }

        /// <summary>Un estilo al azar (solo con objetos desbloqueados).</summary>
        public static RatStyle Random(System.Random rng, bool onlyUnlocked = true)
        {
            var r = None;
            for (int i = 0; i < SlotCount; i++)
            {
                var slot = (Slot)i;
                int n = Cosmetics.CountOf(slot);
                // Unas ranuras más vacías que otras, para que no salgan árboles de Navidad
                float chance = slot switch { Slot.Hat => 0.75f, Slot.Outfit => 0.6f, Slot.Face => 0.35f, Slot.Hand => 0.3f, Slot.Tattoo => 0.25f, _ => 0.35f };
                if (n == 0 || rng.NextDouble() > chance) continue;
                for (int tries = 0; tries < 8; tries++)
                {
                    byte it = (byte)(1 + rng.Next(n));
                    if (onlyUnlocked && !Cosmetics.Unlocked(slot, it)) continue;
                    r.SetItem(slot, it);
                    break;
                }
                r.SetColor(slot, (byte)rng.Next(Palette.Length));
                if (rng.NextDouble() < 0.6 && RatAppearance.SuggestedColor(slot, r.Item(slot)) is (byte c1, byte _)) r.SetColor(slot, c1);   // 1.0: casi siempre, del color que mejor le va
            }
            r.outfit2Col = (byte)rng.Next(Palette.Length);
            return r;
        }
    }
}
