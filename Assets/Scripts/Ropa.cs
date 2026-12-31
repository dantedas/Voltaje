using UnityEngine;

namespace Voltaje
{
    /// Ropa por piezas: piel, gorro, polera, pantalon, guantes y zapatos. Cada combinacion cabe en un numero, asi viaja por la red.
    public static class Ropa
    {
        public const int Flag = 1 << 30, Pieces = 9;
        public enum P { Tone, Hat, HatC, Top, TopC, Pants, Gloves, Shoes, Cut }
        static readonly int[] at = { 0, 3, 7, 11, 14, 18, 22, 25, 28 }, size = { 8, 16, 16, 8, 16, 16, 8, 8, 4 };
        public static readonly string[] Hats = { "Solo pelo", "Gorro de lana", "Gorra", "Gorra al revés", "Vaquero", "Casco", "Boina", "Copa", "Audífonos", "Cresta", "Vikingo", "Chef", "Pescador", "Corona", "Hélice", "Rollo de papel" };
        public static readonly string[] Tops = { "Polera", "Polera a franjas", "Polerón", "Chaqueta", "Camisa a cuadros", "Overol", "Con mochila", "De juguete" };
        public static readonly string[] Cuts = { "Rectos", "Baggy", "Cargo baggy", "Cortos anchos" };
        /// Guantes (el primero es sin guantes) y zapatos.
        public static readonly Color[] Few = { Pal.C(0x74797D), Pal.C(0xE6E4DC), Pal.C(0x1E2023), Pal.C(0xB52C26), Pal.C(0x6A482F), Pal.C(0xE0B02E), Pal.C(0x2C5FB8), Pal.C(0x2F6B3E) };
        static readonly string[] kits = { "polera", "franjas", "capucha", "cuero", "lenador", "mono", "mochila", "juguete" };
        public static readonly Color[] Tones = { Pal.C(0xF6DCC2), Pal.C(0xF0C49A), Pal.C(0xDDA377), Pal.C(0xC08254), Pal.C(0x9A6240), Pal.C(0x744629), Pal.C(0x50301E), Pal.C(0x35211A) };
        public static readonly Color[] Colors = { Pal.C(0xE6E4DC), Pal.C(0x1E2023), Pal.C(0x74797D), Pal.C(0xB52C26), Pal.C(0x65202A), Pal.C(0xD9702A), Pal.C(0xE0B02E), Pal.C(0x97BE3C), Pal.C(0x2F6B3E), Pal.C(0x2A9C90), Pal.C(0x6FB4DE), Pal.C(0x2C5FB8), Pal.C(0x22304F), Pal.C(0x6B4396), Pal.C(0xDC7BA4), Pal.C(0x6A482F) };

        public static bool Is(int code) => (code & Flag) != 0 && code > 0;
        public static int Get(int code, P p) => code >> at[(int)p] & size[(int)p] - 1;
        public static int Set(int code, P p, int v) { int i = (int)p, n = size[i]; v = (v % n + n) % n; return code & ~(n - 1 << at[i]) | v << at[i] | Flag; }
        public static int Size(P p) => size[(int)p];
        public static int Make(params int[] v) { int c = Flag; for (int i = 0; i < v.Length; i++) c = Set(c, (P)i, v[i]); return c; }
        public static readonly int Start = Make(1, 2, 3, 0, 3, 12, 0, 1, 1);

        // ---------- Lo que esta escondido en la Zona ----------
        static string Key(P p, int i) => p == P.Hat && i >= 13 ? "gorro_" + i : p == P.Top && i == 7 ? "polera_7" : "";
        public static bool Has(P p, int i) { string k = Key(p, i); return k == "" || !Shop.Lock || PlayerPrefs.GetInt("secreto_" + k, 0) == 1; }
        public static int Step(int code, P p, int dir) { int v = Get(code, p); do v = (v + dir + Size(p)) % Size(p); while (!Has(p, v)); return Set(code, p, v); }
        public static int Roll(int seed = -1)
        {
            int R(int n) => Random.Range(0, n); int c = Make(R(8), R(13), R(16), R(7), R(16), R(16), Random.value < .5f ? 0 : R(8), R(8), Random.value < .35f ? 0 : 1 + R(3)); return c;
        }

        /// Traje unico: solo se lo puede poner el dueño del juego.
        public const int King = 100000;
        static readonly Skins.Skin king = new Skins.Skin { id = King, own = true, name = "Traje de gala", pattern = 9, a = Pal.C(0x17181C), b = Pal.C(0x25272D), c = Pal.C(0x2C2E35), accent = Pal.C(0xD9A93C), pants = Pal.C(0x1B1C21), kit = "rey", smooth = .24f, hat = 16, hatC = Pal.C(0x15161A), tone = Pal.C(0xF0C49A), gloves = Pal.C(0xF2F0EA), shoes = Pal.C(0x0D0E10) };
        static readonly Skins.Skin street = new Skins.Skin { id = King + 1, own = true, name = "Traje Y2K", pattern = 9, a = Pal.C(0xECEDEE), b = Pal.C(0xD3D6DA), c = Pal.C(0xFFFFFF), accent = Pal.C(0xC4242E), pants = Pal.C(0x3B3E44), kit = "y2k", smooth = .12f, hat = 17, hatC = Pal.C(0xF1EFEA), tone = Pal.C(0xF0C49A), bare = true, gloves = Pal.C(0x17171B), shoes = Pal.C(0xE9E9EA), cut = 1 };
        public static readonly string[] Unique = { "GALA", "Y2K" };
        public static bool Mine(int i) => i == King || i == King + 1;
        /// Lo que este equipo puede llevar puesto.
        public static int Allow(int i) => Mine(i) && !Owner.On ? Start : i;

        static readonly System.Collections.Generic.Dictionary<int, Skins.Skin> made = new System.Collections.Generic.Dictionary<int, Skins.Skin>();
        public static Skins.Skin Skin(int code)
        {
            if (code == King) return king; if (code == King + 1) return street; if (made.TryGetValue(code, out var s)) return s; int top = Get(code, P.Top), g = Get(code, P.Gloves); Color a = Colors[Get(code, P.TopC)]; float l = a.grayscale;
            return made[code] = new Skins.Skin { id = code, own = true, name = "propio" + code, pattern = top == 4 ? 8 : 9, a = a, b = l < .16f ? Color.Lerp(a, Color.white, .18f) : a * .55f, c = Color.Lerp(a, Pal.C(0xD8D2C2), .6f), accent = a, pants = Colors[Get(code, P.Pants)], kit = kits[top], smooth = top == 3 ? .36f : .12f, hat = Get(code, P.Hat), hatC = Colors[Get(code, P.HatC)], tone = Tones[Get(code, P.Tone)], bare = g == 0, gloves = Few[g], shoes = Few[Get(code, P.Shoes)], cut = Get(code, P.Cut) };
        }
    }

    public static partial class Anatomy
    {
        /// Manos desnudas o con guantes, y calzado de quien lleva ropa propia.
        public static Material Palm(Color suit) => worn != null && worn.own && !worn.bare ? Rag(worn.gloves, .3f) : Fin(Tone(suit), 0, .34f, 0);
        public static Material Shoe => worn != null && worn.own ? Rag(worn.shoes, .24f) : Rag(Pal.C(0x241C17), .24f);
        public static bool Gloved => worn != null && worn.own && !worn.bare;

        static void Hat(Transform t, Skins.Skin k, Color skin)
        {
            Color hair = Pal.C(k.id % 5 == 0 ? 0x17130F : k.id % 5 == 1 ? 0x4A3220 : k.id % 5 == 2 ? 0x2A1E17 : k.id % 5 == 3 ? 0x8A6234 : 0x6B2F1A); Material m = Rag(k.hatC, .14f), dark = Rag(k.hatC * .5f, .14f), hr = Rag(hair, .22f), pale = Rag(Color.Lerp(k.hatC, Color.white, .6f), .14f);
            void L(string key, Material mt, float[] y, params float[] r) => Geo.Make("ropa", Loft("go" + key, Line(Vector3.up, y), Round(r), 28), mt, t, Vector3.zero, Vector3.zero, Vector3.one); float[] Y(params float[] v) => v;
            void Bx(float x, float y, float z, float w, float h, float d, Material mt, float rx = 0, float ry = 0, float rz = 0, float bv = .006f) => Block(t, new Vector3(x, y, z), new Vector3(w, h, d), mt, bv, new Vector3(rx, ry, rz));
            void Crop() => L("pelo", hr, Y(.328f, .33f, .36f, .385f, .396f, .4f), .18f, .189f, .188f, .172f, .13f, .02f);
            void Cap(float z) { L("gorra", m, Y(.328f, .33f, .36f, .39f, .41f, .415f), .18f, .192f, .191f, .172f, .12f, .02f); Bx(0, .337f, z, .22f, .016f, .16f, dark, z > 0 ? 7 : -7); Geo.Make("ropa", Geo.Sphere(), dark, t, new Vector3(0, .415f, 0), Vector3.zero, new Vector3(.03f, .018f, .03f)); }
            // Detalles propios de los trajes nuevos.
            if (k.name == "Astronauta") { var glass = Fin(Pal.C(0x25384F), .6f, .95f, .4f); Bx(0, .24f, .195f, .3f, .15f, .03f, glass, 0, 0, 0, .014f); Bx(0, .325f, .19f, .33f, .022f, .045f, Gear(k.accent)); Bx(0, .155f, .19f, .33f, .022f, .045f, Gear(k.accent)); Bx(.215f, .42f, 0, .012f, .17f, .012f, Metal(Pal.C(0xA8AAA6))); Geo.Make("ropa", Geo.Sphere(), Mats.Solid(Pal.C(0xFF3B30), 0, 2), t, new Vector3(.215f, .515f, 0), Vector3.zero, Vector3.one * .035f); }
            if (k.name == "Vaquero") { var red = Rag(Pal.C(0xB52C26), .2f); Bx(0, .045f, .175f, .3f, .07f, .035f, red); Bx(0, -.01f, .18f, .12f, .07f, .02f, red, 0, 0, 45); for (int s = -1; s <= 1; s += 2) Bx(s * .045f, .135f, .195f, .1f, .032f, .022f, hr, 0, 0, s * -16); }
            if (k.name == "Chef") { for (int s = -1; s <= 1; s += 2) { Bx(s * .05f, .14f, .195f, .11f, .028f, .024f, hr, 0, 0, s * 18); Bx(s * .105f, .162f, .19f, .03f, .045f, .02f, hr, 0, 0, s * -20); } }
            if (k.name == "Vikingo") { Bx(0, .06f, .17f, .27f, .13f, .07f, hr, 0, 0, 0, .025f); Bx(0, -.04f, .175f, .15f, .12f, .05f, hr, 0, 0, 0, .022f); for (int s = -1; s <= 1; s += 2) Bx(s * .04f, -.1f, .18f, .035f, .09f, .035f, hr); Bx(0, -.135f, .18f, .12f, .018f, .045f, Metal(Pal.C(0xD8A84A))); }
            if (k.name == "Neón") { var glow = Mats.Solid(k.hatC, 0, 2.2f); Bx(0, .235f, .196f, .31f, .045f, .022f, glow); for (int s = -1; s <= 1; s += 2) Bx(s * .19f, .235f, .1f, .018f, .045f, .16f, glow); }
            if (k.name == "Cancha") { var band = Rag(Color.white, .2f); Bx(0, .31f, .184f, .3f, .035f, .02f, band); for (int s = -1; s <= 1; s += 2) Bx(s * .1f, .17f, .188f, .05f, .016f, .012f, Rag(Pal.C(0x1C1C1C)), 0, 0, s * 20); }
            switch (k.hat)
            {
                case 0: Crop(); Bx(.03f, .392f, .09f, .2f, .045f, .12f, hr, -10, 0, 7, .02f); break;
                case 1: L("lana", m, Y(.345f, .37f, .41f, .44f, .447f), .19f, .188f, .15f, .08f, .02f); L("vuelta", pale, Y(.32f, .322f, .345f, .366f, .368f), .186f, .2f, .203f, .2f, .186f); Geo.Make("ropa", Geo.Sphere(), pale, t, new Vector3(0, .462f, 0), Vector3.zero, Vector3.one * .075f); break;
                case 2: Cap(.225f); break;
                case 3: Cap(-.225f); break;
                case 4: L("ala", m, Y(.33f, .332f, .341f, .343f), .2f, .315f, .315f, .2f); L("copav", m, Y(.335f, .36f, .43f, .47f, .474f), .192f, .19f, .165f, .14f, .02f); L("cintav", dark, Y(.343f, .345f, .37f, .372f), .185f, .194f, .191f, .185f); for (int s = -1; s <= 1; s += 2) Bx(s * .27f, .358f, 0, .1f, .016f, .32f, m, 0, 0, s * 34); break;
                case 5: L("casco", Gear(k.hatC), Y(.25f, .252f, .33f, .39f, .43f, .447f, .45f), .19f, .205f, .21f, .195f, .14f, .06f, .01f); Bx(0, .3f, .2f, .25f, .03f, .06f, Gear(k.hatC * .6f), 12); for (int s = -1; s <= 1; s += 2) Bx(s * .19f, .19f, .02f, .016f, .16f, .03f, Rag(Pal.C(0x1C1C1C))); break;
                case 6: L("boinab", dark, Y(.325f, .327f, .345f, .347f), .18f, .191f, .191f, .18f); Geo.Make("ropa", Geo.Sphere(), m, t, new Vector3(.035f, .37f, -.01f), new Vector3(0, 0, -9), new Vector3(.47f, .1f, .45f)); Bx(.04f, .425f, -.01f, .012f, .03f, .012f, dark); break;
                case 7: L("alac", m, Y(.33f, .332f, .342f, .344f), .19f, .27f, .27f, .19f); L("chistera", m, Y(.335f, .34f, .5f, .6f, .604f, .606f), .17f, .18f, .176f, .19f, .186f, .01f); L("cintac", Rag(k.hatC.grayscale < .3f ? Pal.C(0xB52C26) : k.hatC * .35f), Y(.345f, .347f, .385f, .387f), .175f, .185f, .184f, .175f); break;
                case 8: Crop(); for (int s = -1; s <= 1; s += 2) { Pin2(s * .2f, .2f, .14f, .06f, Gear(k.hatC)); Pin2(s * .225f, .2f, .1f, .02f, Gear(k.hatC * .5f)); } { var c = new Vector3[7]; var r = new Vector2[7]; for (int i = 0; i < 7; i++) { float a = i / 6f * Mathf.PI; c[i] = new Vector3(Mathf.Cos(a) * .205f, .22f + Mathf.Sin(a) * .215f, 0); r[i] = Vector2.one * .016f; } Geo.Make("ropa", Loft("diadema", c, r, 8), Gear(k.hatC * .6f), t, Vector3.zero, Vector3.zero, Vector3.one); } break;
                case 9: L("rapado", Rag(Color.Lerp(skin, hair, .35f), .2f), Y(.328f, .33f, .36f, .38f, .386f, .388f), .18f, .184f, .183f, .165f, .12f, .02f); for (int i = 0; i < 7; i++) Bx(0, .42f - Mathf.Abs(i - 2.4f) * .012f, .15f - i * .055f, .035f, .13f, .062f, m, -24 + i * -9, 0, 0, .012f); break;
                case 10: L("yelmo", Metal(Pal.C(0x8C9094)), Y(.325f, .327f, .36f, .41f, .45f, .46f), .19f, .2f, .198f, .165f, .08f, .01f); L("aro", m, Y(.322f, .324f, .35f, .352f), .19f, .208f, .208f, .19f); Bx(0, .28f, .197f, .03f, .11f, .02f, Metal(Pal.C(0x8C9094)));
                    for (int s = -1; s <= 1; s += 2) { var c = new[] { new Vector3(s * .19f, .36f, 0), new Vector3(s * .27f, .37f, 0), new Vector3(s * .325f, .43f, .01f), new Vector3(s * .33f, .53f, .03f) }; Geo.Make("ropa", Loft("cuernov" + s, c, Round(.045f, .042f, .03f, .004f), 12), Fin(Pal.C(0xD9CDAE), 0, .45f, .3f), t, Vector3.zero, Vector3.zero, Vector3.one); } break;
                case 11: L("cintach", pale, Y(.325f, .327f, .42f, .422f), .18f, .194f, .194f, .18f); for (int i = 0; i < 7; i++) { float a = i * .898f; Geo.Make("ropa", Geo.Sphere(), pale, t, new Vector3(Mathf.Cos(a) * .11f, .48f, Mathf.Sin(a) * .11f), Vector3.zero, new Vector3(.21f, .19f, .21f)); } Geo.Make("ropa", Geo.Sphere(), pale, t, new Vector3(0, .53f, 0), Vector3.zero, new Vector3(.24f, .17f, .24f)); break;
                case 12: L("cubo", m, Y(.335f, .34f, .43f, .445f, .447f), .185f, .192f, .16f, .14f, .01f); L("alap", m, Y(.29f, .295f, .345f, .35f), .262f, .268f, .195f, .188f); L("costura", pale, Y(.352f, .354f, .366f, .368f), .185f, .194f, .19f, .18f); break;
                case 13: { var gold = Fin(Pal.C(0xE0AE3C), 1, .78f, .2f); L("corona", gold, Y(.33f, .332f, .4f, .402f, .334f), .19f, .2f, .206f, .19f, .186f); for (int i = 0; i < 8; i++) { float a = i * .7854f; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); Geo.Make("ropa", Geo.Taper(new Vector2(.09f, .016f), new Vector2(.008f, .01f), .1f, .003f), gold, t, d * .197f + Vector3.up * .445f, new Vector3(0, i * 45, 0), Vector3.one); Geo.Make("ropa", Geo.Sphere(), Mats.Solid(i % 2 == 0 ? Pal.C(0xD02B3A) : Pal.C(0x2B7BD0), 0, .5f), t, d * .205f + Vector3.up * .365f, Vector3.zero, Vector3.one * .034f); } Crop(); break; }
                case 14: for (int i = 0; i < 6; i++) Geo.Make("ropa", Loft("gajo" + i, Line(Vector3.up, .328f, .33f, .365f, .4f, .418f, .422f), Round(.18f, .191f, .188f, .155f, .09f, .02f), 6, i * 60, i * 60 + 61), Rag(i % 3 == 0 ? Pal.C(0xC8322B) : i % 3 == 1 ? Pal.C(0xE8BC34) : Pal.C(0x2C6BC0), .2f), t, Vector3.zero, Vector3.zero, Vector3.one); Bx(0, .45f, 0, .014f, .07f, .014f, Metal(Pal.C(0xA8AAA6))); Bx(.075f, .487f, 0, .15f, .012f, .045f, Gear(Pal.C(0xC8322B)), 18); Bx(-.075f, .487f, 0, .15f, .012f, .045f, Gear(Pal.C(0x2C6BC0)), -18); break;
                case 16:
                {
                    var silk = Fin(Pal.C(0x15161A), 0, .62f, .05f); var band = Fin(Pal.C(0x7A1424), 0, .55f, 0); var gold = Fin(Pal.C(0xD9A93C), 1, .8f, .1f);
                    L("galaala", silk, Y(.33f, .331f, .34f, .347f, .349f), .19f, .262f, .272f, .262f, .19f); L("galacopa", silk, Y(.336f, .34f, .42f, .56f, .66f, .668f, .67f), .17f, .184f, .176f, .184f, .2f, .196f, .01f); L("galacinta", band, Y(.346f, .348f, .392f, .394f), .176f, .188f, .184f, .174f);
                    Bx(.186f, .37f, 0, .012f, .05f, .07f, band, 0, 0, 0, .004f); Geo.Make("ropa", Geo.Sphere(), gold, t, new Vector3(.194f, .37f, 0), Vector3.zero, new Vector3(.016f, .03f, .03f)); for (int s = -1; s <= 1; s += 2) Bx(s * .252f, .352f, 0, .06f, .014f, .3f, silk, 0, 0, s * 24);
                    for (int s = -1; s <= 1; s += 2) Bx(s * .172f, .285f, .035f, .02f, .07f, .06f, hr, 0, 0, 0, .008f); break;
                }
                case 17:
                {
                    // Gorra blanca de visera plana estampada, con rayo rojo bordado, pines y pelo que asoma
                    var white = Rag(k.hatC, .14f); var brim = Rag(Pal.C(0x24262A), .2f); var mark = Rag(Pal.C(0x4A4E55), .2f); var red = Rag(Pal.C(0xC4242E), .3f); var gold = Fin(Pal.C(0xD9A93C), 1, .75f, .1f);
                    L("gorray", white, Y(.31f, .312f, .36f, .4f, .43f, .444f, .448f), .186f, .198f, .197f, .188f, .15f, .08f, .01f); Geo.Make("ropa", Geo.Sphere(), white, t, new Vector3(0, .449f, 0), Vector3.zero, new Vector3(.03f, .016f, .03f)); Bx(0, .318f, .25f, .33f, .014f, .2f, brim, 3, 0, 0, .006f); Bx(0, .312f, .35f, .24f, .014f, .05f, brim, 3, 0, 0, .006f);
                    for (int i = 0; i < 12; i++) Bx(-.135f + i % 6 * .054f, .3265f - i / 6 * .003f, .225f + i / 6 * .06f + i % 2 * .018f, i % 3 == 0 ? .036f : .012f, .002f, i % 3 == 0 ? .008f : .034f, mark, 3, 0, 0, .0005f);
                    Bx(.014f, .398f, .196f, .02f, .05f, .012f, red, -8, 0, -26, .002f); Bx(0, .377f, .2f, .05f, .012f, .012f, red, -8, 0, 0, .002f); Bx(-.014f, .355f, .202f, .02f, .05f, .012f, red, -4, 0, -26, .002f);
                    Bx(-.085f, .402f, .172f, .034f, .036f, .012f, Gear(Pal.C(0x6E5FA8)), -10, -26, 45, .004f); Bx(-.045f, .424f, .166f, .034f, .016f, .012f, gold, -20, -12, 8, .003f); Bx(.072f, .412f, .172f, .018f, .042f, .012f, Gear(Pal.C(0x4AA35A)), -14, 22, 0, .004f); Geo.Make("ropa", Geo.Sphere(), Gear(Pal.C(0xE8C45A)), t, new Vector3(.071f, .438f, .162f), Vector3.zero, Vector3.one * .02f); Bx(.118f, .4f, .146f, .028f, .028f, .012f, Gear(Pal.C(0xE4E4E0)), -12, 40, 10, .003f);
                    var lock1 = Rag(Pal.C(0x17120F), .3f); for (int i = 0; i < 13; i++) { float a = Mathf.Lerp(75, 285, i / 12f) * Mathf.Deg2Rad; bool back = i > 1 && i < 11; float len = back ? .3f : .2f; Geo.Make("ropa", Geo.Taper(new Vector2(.09f, .036f), new Vector2(.03f, .016f), len, .006f), lock1, t, new Vector3(Mathf.Sin(a) * .192f, .325f - len / 2, Mathf.Cos(a) * .192f), new Vector3(180, a * Mathf.Rad2Deg, i % 3 * 5 - 5), Vector3.one); } break;
                }
                case 15: { var pp = Fin(Pal.C(0xF3F0E8), 0, .08f, 0); L("rollo", pp, Y(.33f, .332f, .336f, .55f, .554f, .555f, .553f, .49f), .06f, .17f, .178f, .178f, .172f, .072f, .066f, .06f); L("tubo", Rag(Pal.C(0x9A7345)), Y(.49f, .553f, .56f, .561f, .55f, .47f), .062f, .066f, .066f, .058f, .054f, .05f); Bx(0, .2f, -.187f, .2f, .3f, .004f, pp, 4, 0, 0, .001f); break; }
            }
            void Pin2(float x, float y, float w, float len, Material mt) => Geo.Make("ropa", Geo.Tube(), mt, t, new Vector3(x, y, 0), new Vector3(0, 90, 0), new Vector3(w, w, len));
        }
    }
}