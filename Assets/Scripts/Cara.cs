using UnityEngine;

namespace Voltaje
{
    /// Corte de pelo, color y cara. Los tres caben en un numero: corte | color<<4 | cara<<7.
    public static class Cara
    {
        public static readonly string[] Cortes = { "El de siempre", "Rapado", "Con raya", "Despeinado", "Largo", "Cola de caballo", "Moño", "Afro", "Mohicano", "Mullet", "Trenzas", "Calvo" };
        public static readonly string[] Caras = { "Tranquila", "Sonrisa", "Enojada", "Sorprendida", "Guiño", "Con sueño", "Seria", "Gran risa", "Lengua afuera", "Pecas", "Con lentes", "Con bigote" };
        public static readonly Color[] Tintes = { Pal.C(0x17130F), Pal.C(0x3A281A), Pal.C(0x7A4E2A), Pal.C(0xD9AE55), Pal.C(0xA8391E), Pal.C(0xE8E6E0), Pal.C(0x2C6BD8), Pal.C(0xE06AA8) };
        public static int Hair(int c) => (c & 15) % Cortes.Length;
        public static int Tint(int c) => c >> 4 & 7;
        public static int Face(int c) => (c >> 7 & 15) % Caras.Length;
        public static int Make(int hair, int tint, int face) => (hair + Cortes.Length) % Cortes.Length | (tint & 7) << 4 | (face + Caras.Length) % Caras.Length << 7;
        public static int Clean(int c) => Make(Hair(c), Tint(c), Face(c));
        public static int Roll() => Make(Random.Range(0, Cortes.Length), Random.Range(0, 6), Random.Range(0, Caras.Length));
    }

    public static partial class Anatomy
    {
        public static int Semblante;

        /// full: cabeza descubierta. Si lleva gorro solo asoma lo que cuelga.
        static void Peinado(Transform t, int style, Color color, Color skin, bool full)
        {
            var m = Rag(color, .24f);
            void Bx(float x, float y, float z, float w, float h, float d, float rx = 0, float ry = 0, float rz = 0, float bv = .012f) => Block(t, new Vector3(x, y, z), new Vector3(w, h, d), m, bv, new Vector3(rx, ry, rz));
            void Ball(float x, float y, float z, float w, float h, float d) => Geo.Make("ropa", Geo.Sphere(), m, t, new Vector3(x, y, z), Vector3.zero, new Vector3(w, h, d));
            void Cap(Material mt, string key, float k) => Geo.Make("ropa", Loft(key, Line(Vector3.up, .328f, .33f, .36f, .385f, .398f, .402f), Round(.18f * k, .189f * k, .188f * k, .172f * k, .13f * k, .02f), 24), mt, t, Vector3.zero, Vector3.zero, Vector3.one);
            void Back(float y0, float y1) => Geo.Make("ropa", Loft("melena" + y0, Line(Vector3.up, y0, y0 + .01f, y1 - .01f, y1), Round(.182f, .192f, .193f, .184f), 24, 70, 290), m, t, Vector3.zero, new Vector3(0, -90, 0), Vector3.one);
            if (style == 11) return;
            if (full && style != 1 && style != 8) Cap(m, "pelo" + style, style == 7 ? 1.03f : 1);
            switch (style)
            {
                case 1: if (full) Cap(Rag(Color.Lerp(skin, color, .45f), .15f), "rapado", .98f); break;
                case 2: if (full) { Bx(.05f, .4f, .05f, .22f, .045f, .2f, -6, 0, 10, .02f); Bx(-.11f, .385f, .08f, .11f, .035f, .16f, -4, 0, -16); } break;
                case 3: if (full) for (int i = 0; i < 13; i++) { float a = i * 2.4f, q = .03f + i * .01f; Geo.Make("ropa", Geo.Taper(new Vector2(.08f, .065f), new Vector2(.012f, .01f), .13f, .004f), m, t, new Vector3(Mathf.Cos(a) * q, .43f - q * .2f, Mathf.Sin(a) * q), new Vector3(Mathf.Sin(a) * 50, 0, -Mathf.Cos(a) * 50), Vector3.one); } break;
                case 4: Back(.02f, .34f); for (int s = -1; s <= 1; s += 2) Bx(s * .178f, .18f, .075f, .035f, .32f, .09f); if (full) Bx(.03f, .385f, .1f, .24f, .04f, .13f, -10, 0, 6, .02f); break;
                case 5: Back(.2f, .34f); Ball(0, .3f, -.215f, .1f, .1f, .09f); Bx(0, .18f, -.25f, .1f, .22f, .07f, 12, 0, 0, .03f); Bx(0, .045f, -.25f, .065f, .12f, .045f, -8, 0, 0, .02f); break;
                case 6: Back(.22f, .34f); if (full) { Ball(0, .455f, -.05f, .15f, .12f, .15f); Bx(0, .41f, -.05f, .08f, .03f, .08f); } else Ball(0, .24f, -.21f, .13f, .12f, .1f); break;
                case 7: if (full) { Ball(0, .47f, -.02f, .46f, .26f, .44f); for (int i = 0; i < 9; i++) { float a = i * .698f; Ball(Mathf.Sin(a) * .18f, .41f, Mathf.Cos(a) * .17f - .03f, .15f, .14f, .15f); } } for (int s = -1; s <= 1; s += 2) Ball(s * .18f, .31f, -.05f, .12f, .16f, .2f); Ball(0, .3f, -.17f, .3f, .2f, .12f); break;
                case 8: if (full) { Cap(Rag(Color.Lerp(skin, color, .3f), .15f), "rapado", .98f); for (int i = 0; i < 7; i++) Bx(0, .435f - Mathf.Abs(i - 2.4f) * .012f, .15f - i * .055f, .04f, .14f, .062f, -24 - i * 9); } break;
                case 9: Back(.07f, .34f); if (full) for (int i = 0; i < 4; i++) Bx(-.09f + i * .06f, .405f, .08f, .07f, .05f, .14f, -16, 0, (i - 1.5f) * -10, .02f); break;
                case 10: Back(.24f, .34f); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 6; i++) Ball(s * (.19f + i * .004f), .27f - i * .052f, -.03f, .08f - i * .006f, .065f, .08f - i * .006f); break;
                default: if (full) Bx(.03f, .392f, .09f, .2f, .045f, .12f, -10, 0, 7, .02f); break;
            }
        }

        static void Gesto(Transform t, Color c, int face)
        {
            var ink = Gear(Pal.C(0x101418)); var lip = Gear(Pal.C(0x2A1214)); var white = Gear(Pal.C(0xEDEBE4));
            void B(float x, float y, float z, float w, float h, Material m, float yaw = 0, float roll = 0, float d = .014f) => Block(t, new Vector3(x, y, z), new Vector3(w, h, d), m, Mathf.Min(w, h) * .3f, new Vector3(0, yaw, roll));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .062f, yaw = s * 20; bool shut = face == 5 || face == 4 && s == 1 || face == 7;
                if (shut) B(x, face == 7 ? .215f : .205f, .172f, .048f, .013f, ink, yaw, face == 7 ? -s * 14 : face == 4 ? -12 : 0);
                else
                {
                    float h = face == 3 ? .082f : face == 2 ? .048f : face == 6 ? .045f : .07f; B(x, .212f, .17f, face == 3 ? .046f : .034f, h, ink, yaw, 0, .016f);
                    Block(t, new Vector3(x - .006f, .212f + h * .26f, .1785f), new Vector3(.011f, .016f, .006f), Glow(Color.white, .5f), .002f, new Vector3(0, yaw, 0));
                }
                float roll = face == 2 ? s * 30 : face == 6 ? 0 : face == 1 || face == 7 ? s * -6 : s * 13;
                B(x + s * .002f, face == 3 ? .285f : face == 2 ? .253f : .262f, .17f, .056f, face == 2 ? .019f : .013f, Gear(c * .35f), yaw, roll);
            }
            switch (face)
            {
                case 1: case 4: case 9: B(0, .108f, .179f, .05f, .013f, lip); for (int s = -1; s <= 1; s += 2) B(s * .033f, .119f, .175f, .028f, .013f, lip, s * 12, s * 32); break;
                case 2: B(0, .124f, .178f, .05f, .013f, lip); for (int s = -1; s <= 1; s += 2) B(s * .033f, .113f, .175f, .028f, .013f, lip, s * 12, s * -32); break;
                case 3: B(0, .108f, .176f, .046f, .052f, lip); break;
                case 5: case 6: B(0, .116f, .178f, .06f, .012f, lip); break;
                case 7: B(0, .11f, .175f, .1f, .055f, lip); B(0, .128f, .183f, .082f, .016f, white, 0, 0, .006f); break;
                case 8: B(0, .122f, .178f, .08f, .014f, lip); B(.008f, .1f, .182f, .042f, .034f, Gear(Pal.C(0xD8606A))); break;
                default: B(.004f, .118f, .178f, .07f, .013f, lip, 0, 7); B(.045f, .126f, .173f, .022f, .012f, lip, 14, 34); break;
            }
            if (face == 9) for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) B(s * (.075f + i % 2 * .022f), .165f - i / 2 * .017f, .166f - i % 2 * .006f, .008f, .008f, Gear(c * .55f), s * 26);
            if (face == 10) { var rim = Metal(Pal.C(0x2A2D33)); for (int s = -1; s <= 1; s += 2) { float x = s * .065f, yaw = s * 20; B(x, .248f, .185f, .09f, .009f, rim, yaw); B(x, .178f, .185f, .09f, .009f, rim, yaw); B(x - .044f, .213f, .188f - .002f, .009f, .075f, rim, yaw); B(x + .044f, .213f, .188f - .002f, .009f, .075f, rim, yaw); } B(0, .225f, .192f, .03f, .008f, rim); }
            if (face == 11) for (int s = -1; s <= 1; s += 2) B(s * .034f, .142f, .18f, .07f, .024f, Rag(Pal.C(0x2A1E17), .1f), s * 14, s * -14, .018f);
        }
    }
}