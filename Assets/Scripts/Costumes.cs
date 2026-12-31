using UnityEngine;

namespace Voltaje
{
    /// Piezas en 3D de los asesinos originales: tres animatronicos rotos y cuatro figuras de terror.
    public class Costumes
    {
        /// Mandibula que se abre al atacar y luz de los ojos.
        public Transform jaw; public Light glow; public bool machine; public float jawRest = 5, jawOpen = 32;

        public static bool Machine(string id) => id == "Graznido" || id == "Berrido" || id == "Croador" || id == Boiler.Id;
        public static bool Known(string id) => Machine(id) || id == "Espantajo" || id == "Doctor Peste" || id == "La Viuda" || id == "El Buzo" || id == "Cascanueces" || id == "Muñeca Rota";
        /// Cabezas hechas del todo con piezas: se oculta la del modelo.
        public static bool OwnHead(string id) => Known(id);
        public static Color Cloth(string id) { switch (id) { case "Graznido": return Pal.C(0x33424E); case "Berrido": return Pal.C(0x8E8168); case "Croador": return Pal.C(0x666B34); case "Espantajo": return Pal.C(0x6E5236); case "Doctor Peste": return Pal.C(0x2A2622); case "La Viuda": return Pal.C(0x2B2830); case "El Buzo": return Pal.C(0x7C6C46); case "Cascanueces": return Pal.C(0x9E2A26); case "Muñeca Rota": return Pal.C(0x8C5B72); } return Pal.C(0x343B44); }

        static Material Mt(int c, float smooth = .2f, float wear = .15f) => Anatomy.Fin(Pal.C(c), 0, smooth, wear, 0, .2f);
        static Material Fe(int c) => Anatomy.Metal(Pal.C(c));
        static Material Lit(Color c, float k = 3) => Mats.Solid(c, 0, k * .3f);

        public static Costumes Build(string id, R6 r)
        {
            if (!Known(id)) return null; var K = new Costumes { machine = Machine(id) };
            Bounds hb = R6.BoxOf(0), tb = R6.BoxOf(1), ab = R6.BoxOf(2), lb = R6.BoxOf(4); var H = new GameObject("ropa").transform; H.SetParent(r.Head, false); float hk = hb.extents.x / .18f; H.localScale = new Vector3(hk, hb.size.y / .35f, hk); H.localPosition = new Vector3(0, -.025f * hb.size.y / .35f, 0);
            GameObject Add(Transform t, Mesh m, Material mt, Vector3 at, Vector3 e, Vector3 s) => Geo.Make("ropa", m, mt, t, at, e, s);
            void Box(Transform t, float x, float y, float z, float w, float h, float d, Material m, float rx = 0, float ry = 0, float rz = 0) => Add(t, Geo.Box(new Vector3(w, h, d), Mathf.Min(w, Mathf.Min(h, d)) * .18f), m, new Vector3(x, y, z), new Vector3(rx, ry, rz), Vector3.one);
            void Ball(Transform t, float x, float y, float z, float w, float h, float d, Material m) => Add(t, Geo.Sphere(), m, new Vector3(x, y, z), Vector3.zero, new Vector3(w, h, d));
            void Tube(Transform t, float x, float y, float z, float w, float len, Material m, float rx = 0, float ry = 0) => Add(t, Geo.Tube(), m, new Vector3(x, y, z), new Vector3(rx, ry, 0), new Vector3(w, w, len));
            void Cone(Transform t, Vector3 at, Vector3 e, float a, float b, float len, Material m, float flat = 1) => Add(t, Geo.Taper(new Vector2(a, a * flat), new Vector2(b, b * flat), len, .004f), m, at, e, Vector3.one);
            /// Tubo que sigue una curva y se estrecha.
            void Bend(Transform t, string key, Material m, float r0, float r1, params Vector3[] c) { var rad = new Vector2[c.Length]; for (int i = 0; i < c.Length; i++) rad[i] = Vector2.one * Mathf.Lerp(r0, r1, i / (float)(c.Length - 1)); Add(t, Anatomy.Loft("as" + id + key, c, rad, 10), m, Vector3.zero, Vector3.zero, Vector3.one); }
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z); var fe = Fe(0x6E6A62); var dark = Mt(0x14110F, .3f); var wire = Mt(0x5A1C18, .45f); var wire2 = Mt(0x22364A, .45f);
            void Neck() { Tube(H, 0, .01f, 0, .16f, .1f, fe, 90); for (int i = 0; i < 4; i++) { float a = i * 1.57f + .5f; Bend(H, "cu" + i, i % 2 == 0 ? wire : wire2, .011f, .011f, V(Mathf.Cos(a) * .07f, .07f, Mathf.Sin(a) * .07f), V(Mathf.Cos(a) * .13f, .01f, Mathf.Sin(a) * .13f), V(Mathf.Cos(a) * .1f, -.06f, Mathf.Sin(a) * .1f)); } }
            void Eye(float x, float y, float z, float w, Color c, float k = 3, bool pupil = true) { Ball(H, x, y, z, w, w, w, dark); Ball(H, x, y, z + w * .2f, w * .72f, w * .72f, w * .72f, Lit(c, k)); if (pupil) Ball(H, x, y, z + w * .5f, w * .24f, w * .24f, w * .16f, dark); }
            void Jaw(float y, float z) { K.jaw = new GameObject("mandibula").transform; K.jaw.SetParent(H, false); K.jaw.localPosition = new Vector3(0, y, z); }
            void Claws(Material m, float len) { for (int s = 0; s < 2; s++) { var A = s == 0 ? r.ArmL : r.ArmR; for (int i = 0; i < 3; i++) Cone(A, V(ab.center.x + (i - 1) * .1f, ab.center.y - .06f, R6.ArmMax + len * .42f), V(82, 0, 0), .055f, .008f, len, m); } }
            float T = tb.max.y, F = tb.max.z, B = tb.min.z, W = tb.size.x; var t0 = r.Torso; Color eye = Color.white;
            switch (id)
            {
                case "Graznido":
                {
                    var plume = Mt(0x35495A, .3f); var tip = Mt(0x1F2C36, .3f); var brass = Fe(0xA88644); eye = new Color(1, .62f, .12f); Neck();
                    Ball(H, 0, .21f, -.01f, .42f, .4f, .42f, plume); Cone(H, V(0, .2f, .29f), V(98, 0, 0), .2f, .02f, .34f, brass, .62f); Box(H, 0, .262f, .17f, .17f, .05f, .1f, brass, 12); Jaw(.115f, .12f); Cone(K.jaw, V(0, -.005f, .13f), V(92, 0, 0), .15f, .02f, .25f, brass, .32f); Box(K.jaw, 0, .004f, .06f, .1f, .02f, .12f, Mt(0x4A1512, .5f)); Tube(K.jaw, -.09f, 0, 0, .05f, .03f, fe, 0, 90); Tube(K.jaw, .09f, 0, 0, .05f, .03f, fe, 0, 90);
                    for (int s = -1; s <= 1; s += 2) Tube(H, s * .118f, .27f, .16f, .13f, .05f, brass, 0, s * 26); Eye(-.12f, .27f, .165f, .105f, eye, 4); Ball(H, .12f, .27f, .165f, .09f, .09f, .09f, dark); Ball(H, .125f, .27f, .2f, .03f, .03f, .03f, Lit(new Color(1, .1f, .05f), 4)); // un ojo roto
                    for (int i = 0; i < 5; i++) Cone(H, V((i - 2) * .05f, .41f - Mathf.Abs(i - 2) * .02f, -.06f - i % 2 * .04f), V(-48 - i % 2 * 14, 0, (i - 2) * -13), .075f, .012f, .22f, i % 2 == 0 ? tip : plume, .3f);
                    Box(H, .17f, .16f, .02f, .05f, .13f, .15f, dark, 0, 0, -6); for (int i = 0; i < 3; i++) Tube(H, .197f, .12f + i * .04f, .02f, .02f, .13f, fe);
                    for (int s = 0; s < 2; s++) { var A = s == 0 ? r.ArmL : r.ArmR; float o = s == 0 ? -1 : 1; for (int k = 0; k < 4; k++) for (int j = 0; j < 3; j++) Cone(A, V(ab.center.x + o * (ab.extents.x + .02f + k * .004f), ab.center.y + (j - 1) * .11f, R6.ArmMin + .1f + k * .12f), V(90, 0, o * -8), .125f, .03f, .2f, (k + j) % 2 == 0 ? plume : tip, .22f); }
                    for (int i = 0; i < 5; i++) Cone(t0, V((i - 2) * .085f, tb.min.y - .1f, B - .035f), V(166, 0, (i - 2) * 5), .12f, .04f, .44f, i % 2 == 0 ? tip : plume, .22f); Box(t0, 0, T + .005f, 0, W * .8f, .05f, tb.size.z * 1.04f, tip); Claws(brass, .17f); break;
                }
                case "Berrido":
                {
                    var fur = Mt(0x9A8C72, .12f); var furD = Mt(0x5C4E3C, .12f); var horn = Mt(0x4A4034, .4f, .4f); eye = new Color(.55f, 1, .35f); Neck();
                    Box(H, 0, .22f, -.02f, .32f, .3f, .32f, fur); Box(H, 0, .17f, .2f, .21f, .17f, .26f, fur, 8); Box(H, 0, .19f, .335f, .16f, .08f, .04f, Mt(0x3A2A26, .45f), 8); for (int s = -1; s <= 1; s += 2) Ball(H, s * .04f, .19f, .356f, .028f, .02f, .02f, dark);
                    Jaw(.095f, .06f); Box(K.jaw, 0, -.02f, .13f, .17f, .05f, .24f, furD); for (int i = 0; i < 5; i++) Box(K.jaw, (i - 2) * .031f, .017f, .235f, .025f, .04f, .018f, Mt(0xB8A67C, .4f)); Cone(K.jaw, V(0, -.13f, .19f), V(170, 0, 0), .11f, .015f, .2f, fur, .6f); for (int i = 0; i < 5; i++) Box(H, (i - 2) * .031f, .083f, .315f, .025f, .036f, .018f, Mt(0xB8A67C, .4f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Eye(s * .105f, .285f, .14f, .085f, eye, 4, false); Box(H, s * .105f, .285f, .178f, .05f, .012f, .01f, dark); Box(H, s * .105f, .335f, .15f, .1f, .025f, .05f, furD, 0, 0, s * 14); Cone(H, V(s * .23f, .23f, -.03f), V(0, 0, s * -112), .09f, .02f, .2f, furD, .4f);
                        var c = new Vector3[11]; for (int i = 0; i < 11; i++) { float a = i * .5f - .5f, q = Mathf.Lerp(.17f, .07f, i / 10f); c[i] = new Vector3(s * (.11f + i * .017f), .33f + Mathf.Cos(a) * q, -.09f - Mathf.Sin(a) * q); } if (s < 0) Bend(H, "cuI", horn, .058f, .012f, c); else { Bend(H, "cuD", horn, .058f, .036f, c[0], c[1], c[2], c[3], c[4], c[5]); Cone(H, c[5], V(150, 0, 20), .07f, .03f, .05f, fe); }
                        for (int i = 0; i < (s < 0 ? 9 : 5); i++) Ball(H, c[i].x, c[i].y, c[i].z, .125f - i * .009f, .125f - i * .009f, .03f, horn);
                    }
                    Box(H, -.155f, .13f, .05f, .03f, .1f, .16f, dark); Tube(H, -.17f, .13f, .05f, .018f, .16f, fe); Tube(H, -.17f, .1f, .05f, .018f, .16f, fe);
                    Tube(t0, 0, T - .1f, F + .045f, .12f, .11f, Fe(0xA88A48), 90); Box(t0, 0, T - .02f, F * .3f, W * .72f, .06f, tb.size.z * .9f, Mt(0x3A2418, .3f)); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) Cone(t0, V(s * W * (.2f + i * .09f), T + .01f, 0), V(0, 0, s * -(18 + i * 16)), .11f, .02f, .13f, i % 2 == 0 ? fur : furD, 1.6f); Claws(Mt(0x2A231C, .5f), .1f); break;
                }
                case "Croador":
                {
                    var skin = Mt(0x737A3C, .5f); var belly = Mt(0xB0A070, .35f); var cop = Fe(0x9A6238); eye = new Color(1, .28f, .1f); Neck();
                    Ball(H, 0, .22f, 0, .56f, .3f, .46f, skin); Box(H, 0, .155f, .05f, .5f, .035f, .36f, dark); Jaw(.13f, -.1f); Ball(K.jaw, 0, -.03f, .12f, .54f, .14f, .44f, belly); for (int i = 0; i < 9; i++) { float a = (i - 4) * .3f; Cone(H, V(Mathf.Sin(a) * .23f, .13f, .03f + Mathf.Cos(a) * .185f), V(180, a * 57, 0), .032f, .012f, .055f, fe); if (i % 2 == 0) Cone(K.jaw, V(Mathf.Sin(a + .15f) * .22f, .035f, .13f + Mathf.Cos(a + .15f) * .18f), V(0, a * 57, 0), .032f, .012f, .05f, fe); }
                    for (int s = -1; s <= 1; s += 2) { Ball(H, s * .15f, .37f, .06f, .2f, .19f, .2f, skin); Tube(H, s * .15f, .38f, .145f, .15f, .05f, cop); Eye(s * .15f, .38f, .15f, .115f, eye, s < 0 ? 4 : 1.2f, false); Box(H, s * .15f, .38f, .21f, .075f, .016f, .012f, dark); } Box(H, .16f, .455f, .08f, .19f, .05f, .16f, skin, 24); // parpado caido
                    for (int i = 0; i < 10; i++) Ball(H, Mathf.Sin(i * 2.4f) * .19f, .31f + i % 3 * .012f, -.04f + Mathf.Cos(i * 2.4f) * .13f, .05f, .035f, .05f, i % 2 == 0 ? skin : cop);
                    Tube(t0, 0, T - .3f, F + .03f, .36f, .1f, cop); Tube(t0, 0, T - .3f, F + .075f, .29f, .04f, dark); for (int i = -2; i <= 2; i++) Box(t0, 0, T - .3f + i * .05f, F + .1f, .27f - Mathf.Abs(i) * .04f, .014f, .014f, fe); // altavoz de la panza
                    Tube(t0, 0, T - .26f, B - .1f, .05f, .2f, cop); var key = new GameObject("llave").transform; key.SetParent(t0, false); key.localPosition = V(0, T - .26f, B - .2f); for (int s = -1; s <= 1; s += 2) { Tube(key, s * .1f, 0, 0, .19f, .035f, cop); Tube(key, s * .1f, 0, 0, .1f, .045f, dark); } key.gameObject.AddComponent<Turn>();
                    for (int s = 0; s < 2; s++) { var A = s == 0 ? r.ArmL : r.ArmR; float o = s == 0 ? -1 : 1; Ball(A, ab.center.x + o * .05f, ab.max.y - .06f, R6.ArmMin + .1f, .34f, .3f, .34f, cop); for (int i = 0; i < 3; i++) Ball(A, ab.center.x + (i - 1) * .12f, ab.center.y, R6.ArmMax + .05f, .1f, .07f, .16f, skin); } break;
                }
                case "Espantajo":
                {
                    var sack = Mt(0x9A7C50, .06f); var sackD = Mt(0x6A5434, .06f); var straw = Mt(0xB49A50, .15f); var str2 = Mt(0x8E7638, .15f); var hat = Mt(0x4A3826, .1f); eye = new Color(1, .42f, .08f);
                    Ball(H, 0, .2f, 0, .4f, .43f, .4f, sack); Ball(H, .07f, .1f, .05f, .26f, .2f, .26f, sack); Box(H, 0, .2f, .198f, .012f, .36f, .012f, sackD); Jaw(.1f, .1f);
                    for (int i = 0; i < 9; i++) { float x = (i - 4) * .032f; Box(H, x, .112f + Mathf.Abs(i - 4) * .012f, .19f - Mathf.Abs(i - 4) * .009f, .008f, .055f, .012f, dark, 0, 0, i % 2 == 0 ? 12 : -10); } Box(H, 0, .115f, .186f, .25f, .014f, .02f, dark);
                    for (int s = -1; s <= 1; s += 2) { Ball(H, s * .085f, .235f, .165f, .11f, .095f, .06f, dark); Ball(H, s * .085f, .235f, .185f, .035f, .035f, .03f, Lit(eye, 5)); Box(H, s * .13f, .2f, .165f, .09f, .01f, .012f, sackD, 0, s * 40, s * 30); }
                    for (int i = 0; i < 26; i++) { float a = i * .243f * 1.0f + i % 3 * .1f; Cone(H, V(Mathf.Cos(a) * .15f, -.015f, Mathf.Sin(a) * .15f), V(Mathf.Sin(a) * 118, 0, -Mathf.Cos(a) * 118), .022f, .008f, .2f + i % 4 * .03f, i % 2 == 0 ? straw : str2, .5f); }
                    Add(H, Geo.Tube(), hat, V(0, .37f, 0), V(97, 0, 6), V(.66f, .6f, .025f)); Cone(H, V(.01f, .47f, -.01f), V(-9, 0, 5), .32f, .15f, .22f, hat); Cone(H, V(.05f, .59f, -.05f), V(-38, 0, -30), .15f, .02f, .14f, hat); Tube(H, 0, .4f, 0, .345f, .035f, Mt(0x5E2A20, .1f), 90);
                    Box(t0, 0, T - .06f, B - .06f, W * 2.15f, .09f, .09f, Mt(0x4E3A26, .15f, .3f), 0, 0, 4); Box(t0, .02f, T - .2f, B - .055f, .09f, .78f, .08f, Mt(0x433120, .15f, .3f), 0, 0, -3); Tube(t0, 0, T - .07f, B - .06f, .17f, .1f, str2, 40, 90);
                    for (int s = 0; s < 2; s++) { var A = s == 0 ? r.ArmL : r.ArmR; for (int i = 0; i < 16; i++) { float a = i * .3927f; Cone(A, V(ab.center.x + Mathf.Cos(a) * .15f, ab.center.y + Mathf.Sin(a) * .15f, R6.ArmMax - .06f + i % 3 * .02f), V(90 + Mathf.Sin(a) * -14, Mathf.Cos(a) * 14, 0), .024f, .006f, .22f, i % 2 == 0 ? straw : str2, .5f); } } K.jawRest = K.jawOpen = 0; break;
                }
                case "Doctor Peste":
                {
                    var coat = Mt(0x24201D, .22f); var hide = Mt(0x8A7856, .3f, .35f); var br = Fe(0x8E7440); eye = new Color(.5f, 1, .45f);
                    Ball(H, 0, .2f, -.03f, .43f, .45f, .42f, coat); Ball(H, 0, .19f, .05f, .33f, .35f, .3f, hide); Bend(H, "pico", hide, .105f, .012f, V(0, .16f, .12f), V(0, .165f, .24f), V(0, .145f, .38f), V(0, .09f, .5f), V(0, .02f, .58f)); for (int i = 0; i < 5; i++) for (int s = -1; s <= 1; s += 2) Ball(H, s * (.088f - i * .012f), .155f - i * i * .003f, .2f + i * .055f, .016f, .016f, .016f, br);
                    for (int s = -1; s <= 1; s += 2) { Tube(H, s * .092f, .245f, .165f, .125f, .06f, br, 0, s * 18); Tube(H, s * .096f, .245f, .178f, .095f, .05f, Lit(eye, 2.6f), 0, s * 18); Box(H, s * .19f, .235f, .02f, .02f, .035f, .3f, Mt(0x3B261A, .3f)); }
                    Add(H, Geo.Tube(), coat, V(0, .37f, -.02f), V(93, 0, 0), V(.7f, .7f, .03f)); Cone(H, V(0, .465f, -.02f), Vector3.zero, .34f, .3f, .19f, coat); Tube(H, 0, .4f, -.02f, .36f, .045f, Mt(0x4A1C18, .3f), 90); Box(H, 0, .4f, .165f, .06f, .055f, .02f, br);
                    Cone(t0, V(0, T - .07f, -.01f), Vector3.zero, W * 1.42f, W * .7f, .28f, coat, .72f); for (int i = 0; i < 5; i++) Box(t0, (i - 2) * W * .21f, tb.min.y - .12f, B - .02f, W * .215f, .62f, .035f, coat, 5 + i % 2 * 3, 0, (i - 2) * 2); Bend(t0, "cad", br, .012f, .012f, V(-.16f, T - .2f, F + .02f), V(0, T - .32f, F + .05f), V(.16f, T - .2f, F + .02f));
                    Box(t0, W * .42f, tb.min.y - .08f, F + .04f, .13f, .17f, .13f, br); Box(t0, W * .42f, tb.min.y - .08f, F + .04f, .1f, .12f, .145f, Lit(eye, 1.6f)); for (int i = 0; i < 3; i++) Tube(t0, -W * .36f + i * .07f, tb.min.y + .03f, F + .035f, .05f, .12f, Mats.Solid(i == 1 ? Pal.C(0x6E1A1A) : Pal.C(0x3F5B3A), 0, .25f), 90); K.jawRest = K.jawOpen = 0; break;
                }
                case "La Viuda":
                {
                    var face = Mt(0xC9C1B4, .55f, .1f); var lace = Mt(0x1C1A21, .15f); var lace2 = Mt(0x2C2933, .15f); var hair = Mt(0x100E12, .5f); eye = new Color(.75f, .9f, 1);
                    Ball(H, 0, .19f, 0, .34f, .4f, .34f, face); Ball(H, 0, .25f, -.05f, .4f, .4f, .38f, hair); for (int s = -1; s <= 1; s += 2) { Ball(H, s * .075f, .215f, .135f, .095f, .075f, .06f, dark); Ball(H, s * .075f, .212f, .158f, .03f, .03f, .025f, Lit(eye, 5)); Box(H, s * .08f, .13f, .152f, .008f, .13f, .01f, dark, 0, 0, s * -4); Box(H, s * .13f, .1f, .1f, .012f, .17f, .012f, dark, 0, 0, s * 16); }
                    Jaw(.115f, .08f); Ball(K.jaw, 0, -.03f, .035f, .19f, .09f, .15f, face); Box(H, 0, .112f, .15f, .1f, .03f, .05f, dark); for (int i = 0; i < 6; i++) Cone(H, V((i - 2.5f) * .017f, .11f, .172f), V(180, 0, 0), .012f, .003f, .03f, face); Box(H, .05f, .29f, .152f, .006f, .1f, .012f, dark, 0, 0, 24); Box(H, .075f, .27f, .147f, .006f, .06f, .012f, dark, 0, 0, -40);
                    Ball(H, 0, .33f, -.04f, .46f, .24f, .44f, lace); Box(H, 0, .47f, -.06f, .24f, .14f, .025f, Fe(0x5E5648)); for (int i = 0; i < 7; i++) Cone(H, V((i - 3) * .034f, .56f - Mathf.Abs(i - 3) * .014f, -.06f), Vector3.zero, .026f, .008f, .1f, Fe(0x5E5648)); for (int i = 0; i < 11; i++) { float a = Mathf.Lerp(-1.75f, 1.75f, i / 10f); Cone(H, V(Mathf.Sin(a) * .23f, .06f - i % 3 * .025f, -.03f - Mathf.Cos(a) * .215f), V(180 + Mathf.Cos(a) * 9, 0, Mathf.Sin(a) * 9), .1f, .14f, .62f + i % 3 * .05f, i % 2 == 0 ? lace : lace2, .14f); }
                    for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, x = Mathf.Sin(a), z = Mathf.Cos(a); Cone(t0, V(x * W * .52f, tb.min.y - .24f, tb.center.z + z * (tb.extents.z + .16f)), V(180 - z * 13, 0, x * -13 * -1), .17f, .27f, .72f + i % 2 * .05f, i % 2 == 0 ? lace : lace2, .16f); }
                    Cone(t0, V(0, T - .02f, 0), Vector3.zero, W * 1.12f, W * .55f, .12f, lace2, .6f); Ball(t0, 0, T - .06f, F + .03f, .06f, .075f, .04f, Mats.Solid(Pal.C(0x7A1018), 0, .4f)); Claws(face, .22f); K.jawOpen = 38; break;
                }
                case "Cascanueces":
                {
                    // Soldado de madera: cara pintada, mandibula de palanca, casaca roja y morrion
                    var skin = Mt(0xD9A878, .5f, .3f); var red = Mt(0xA3221F, .45f, .3f); var blk = Mt(0x17181C, .5f, .2f); var gold = Fe(0xCFA03A); var wht = Mt(0xE9E4D6, .3f, .2f); var hair = Mt(0xEDE9DF, .05f); eye = new Color(1, .2f, .1f);
                    Box(H, 0, .25f, 0, .38f, .28f, .36f, skin); Box(H, 0, .06f, -.05f, .34f, .16f, .26f, skin); for (int s = -1; s <= 1; s += 2) { Ball(H, s * .085f, .27f, .17f, .1f, .12f, .06f, wht); Ball(H, s * .085f, .265f, .195f, .045f, .05f, .03f, Lit(eye, 5)); Box(H, s * .09f, .35f, .185f, .12f, .03f, .02f, blk, 0, 0, s * 18); Cone(H, V(s * .06f, .175f, .2f), V(0, 0, s * 100), .035f, .006f, .14f, blk, .6f); Ball(H, s * .13f, .2f, .17f, .07f, .06f, .03f, Mt(0xC8584A, .4f)); Box(H, s * .2f, .2f, -.04f, .05f, .3f, .24f, hair); }
                    Cone(H, V(0, .225f, .215f), V(90, 0, 0), .06f, .03f, .08f, skin); for (int i = 0; i < 5; i++) Box(H, (i - 2) * .036f, .14f, .185f, .032f, .045f, .02f, wht); Jaw(.1f, .02f); Box(K.jaw, 0, -.03f, .13f, .2f, .1f, .09f, skin); for (int i = 0; i < 5; i++) Box(K.jaw, (i - 2) * .036f, .03f, .165f, .032f, .035f, .02f, wht); Box(K.jaw, 0, -.12f, .14f, .16f, .14f, .07f, hair); Box(H, 0, .12f, .14f, .19f, .06f, .03f, dark);
                    Tube(H, 0, .56f, 0, .42f, .36f, blk, 90); Tube(H, 0, .405f, 0, .445f, .05f, gold, 90); Tube(H, 0, .73f, 0, .445f, .04f, gold, 90); Box(H, 0, .4f, .22f, .3f, .02f, .14f, blk, 14); Box(H, 0, .57f, .212f, .13f, .16f, .02f, gold, 0, 0, 45); Cone(H, V(0, .86f, .1f), Vector3.zero, .05f, .11f, .26f, red);
                    Box(t0, 0, tb.center.y, 0, W + .03f, tb.size.y + .02f, tb.size.z + .03f, red); Box(t0, 0, T - .24f, F + .02f, .26f, .44f, .02f, wht); for (int i = 0; i < 4; i++) { Box(t0, 0, T - .09f - i * .1f, F + .034f, .34f, .022f, .012f, gold); for (int s = -1; s <= 1; s += 2) Ball(t0, s * .17f, T - .09f - i * .1f, F + .036f, .035f, .035f, .025f, gold); } Box(t0, 0, tb.min.y + .05f, 0, W + .05f, .09f, tb.size.z + .05f, blk); Box(t0, 0, tb.min.y + .05f, F + .035f, .12f, .11f, .02f, gold); Box(t0, 0, T - .3f, B - .08f, .07f, .5f, .13f, Mt(0x6A4526, .3f), -14);
                    for (int s = 0; s < 2; s++) { var A = s == 0 ? r.ArmL : r.ArmR; Box(A, ab.center.x, ab.center.y, R6.ArmMid - .04f, ab.size.x + .03f, ab.size.y + .03f, R6.ArmMax - R6.ArmMin - .14f, red); Box(A, ab.center.x, ab.center.y, R6.ArmMax - .16f, ab.size.x + .05f, ab.size.y + .05f, .08f, gold); Box(A, ab.center.x, ab.max.y + .02f, R6.ArmMin + .1f, ab.size.x + .1f, .05f, .26f, gold); for (int i = 0; i < 6; i++) Cone(A, V(ab.min.x - .02f + i * (ab.size.x + .04f) / 5, ab.max.y - .03f, R6.ArmMin + .23f), V(130, 0, 0), .02f, .016f, .1f, gold); var L = s == 0 ? r.LegL : r.LegR; Box(L, lb.center.x, lb.center.y + .1f, lb.center.z, lb.size.x + .02f, lb.size.y - .2f, lb.size.z + .02f, wht); Box(L, lb.center.x, lb.min.y + .2f, lb.center.z + .01f, lb.size.x + .05f, .4f, lb.size.z + .06f, blk); Box(L, lb.center.x, lb.min.y + .41f, lb.center.z, lb.size.x + .06f, .04f, lb.size.z + .07f, gold); }
                    K.jawRest = 4; K.jawOpen = 26; break;
                }
                case "Muñeca Rota":
                {
                    // Porcelana agrietada, un ojo de boton y vestido con vuelo
                    var por = Mt(0xEFE6DC, .75f, .05f); var crack = Mt(0x2A2024, .2f); var hair = Mt(0x5A2C1C, .25f); var dress = Mt(0x8C5B72, .15f); var lace = Mt(0xE4D8D2, .12f); var bow = Mt(0x9A1F33, .3f); eye = new Color(.55f, .8f, 1);
                    Ball(H, 0, .2f, 0, .42f, .42f, .4f, por); for (int s = -1; s <= 1; s += 2) Ball(H, s * .125f, .13f, .145f, .09f, .06f, .05f, Mt(0xD98A8E, .5f)); Ball(H, -.08f, .235f, .165f, .12f, .12f, .06f, dark); Ball(H, -.08f, .235f, .185f, .05f, .05f, .03f, Lit(eye, 5)); Tube(H, .085f, .235f, .19f, .1f, .025f, Mt(0x24262C, .6f)); for (int i = 0; i < 4; i++) Ball(H, .085f + (i % 2 - .5f) * .028f, .235f + (i / 2 - .5f) * .028f, .205f, .014f, .014f, .01f, por); for (int i = 0; i < 5; i++) Box(H, -.08f + (i - 2) * .028f, .3f, .182f, .007f, .035f, .01f, dark, 0, 0, (i - 2) * -14);
                    float[] cr = { .03f, .4f, 20, .05f, .34f, -28, .02f, .29f, 34, .13f, .33f, -60, -.02f, .24f, 12, .15f, .17f, 40, .16f, .11f, -20 }; for (int i = 0; i < 7; i++) Box(H, cr[i * 3], cr[i * 3 + 1], .19f - Mathf.Abs(cr[i * 3]) * .32f - Mathf.Max(0, cr[i * 3 + 1] - .28f) * .8f, .008f, .085f, .03f, crack, 0, 0, cr[i * 3 + 2]); Jaw(.09f, .06f); Ball(K.jaw, 0, -.01f, .09f, .16f, .09f, .12f, por); Box(H, 0, .095f, .178f, .09f, .02f, .03f, bow); for (int i = 0; i < 6; i++) Cone(H, V((i - 2.5f) * .015f, .1f, .185f), V(180, 0, 0), .011f, .002f, .03f, por);
                    Ball(H, 0, .27f, -.05f, .47f, .4f, .42f, hair); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++) Ball(H, s * (.22f + i % 2 * .02f), .18f - i * .085f, -.02f + i % 2 * .03f, .12f - i * .012f, .1f, .12f - i * .012f, hair); for (int s = -1; s <= 1; s += 2) Cone(H, V(s * .1f, .47f, .02f), V(0, 0, s * 78), .04f, .15f, .17f, bow, .5f); Ball(H, 0, .47f, .02f, .07f, .07f, .06f, bow);
                    Box(t0, 0, tb.center.y, 0, W + .02f, tb.size.y + .01f, tb.size.z + .02f, dress); Box(t0, 0, T - .2f, F + .02f, .22f, .34f, .02f, lace); for (int i = 0; i < 3; i++) Ball(t0, 0, T - .1f - i * .1f, F + .036f, .03f, .03f, .02f, bow); Cone(t0, V(0, T - .02f, 0), Vector3.zero, W * 1.1f, W * .55f, .1f, lace, .62f); Box(t0, 0, tb.min.y + .06f, 0, W + .05f, .08f, tb.size.z + .05f, bow);
                    Tela.Add(t0, dress, V(0, tb.min.y + .06f, tb.center.z), V(0, tb.min.y - .52f, tb.center.z), new Vector2(W * .52f, tb.extents.z + .02f), new Vector2(W * .86f, tb.extents.z + .3f), .16f, .8f, 0, 360, .3f); Tela.Add(t0, lace, V(0, tb.min.y + .04f, tb.center.z), V(0, tb.min.y - .6f, tb.center.z), new Vector2(W * .5f, tb.extents.z + .01f), new Vector2(W * .8f, tb.extents.z + .26f), .16f, .8f, 0, 360, .3f);
                    for (int s = 0; s < 2; s++) { var A = s == 0 ? r.ArmL : r.ArmR; Ball(A, ab.center.x, ab.center.y, R6.ArmMin + .13f, ab.size.x + .14f, ab.size.y + .14f, .3f, dress); Ball(A, ab.center.x, ab.center.y, R6.ArmMid + .04f, ab.size.x * .8f, ab.size.y * .8f, .2f, crack); var L = s == 0 ? r.LegL : r.LegR; Box(L, lb.center.x, lb.min.y + .1f, lb.center.z + .02f, lb.size.x + .04f, .2f, lb.size.z + .08f, crack); } Claws(por, .2f); K.jawOpen = 34; break;
                }
                case "El Buzo":
                {
                    var cop = Fe(0x9A6A3A); var brs = Fe(0xA88C50); var moss = Mt(0x46583C, .1f); var hose = Mt(0x26241F, .4f); eye = new Color(.25f, 1, .8f);
                    Ball(H, 0, .21f, 0, .52f, .5f, .52f, cop); Tube(H, 0, .0f, 0, .5f, .09f, brs, 90); for (int i = 0; i < 10; i++) { float a = i * .628f; Ball(H, Mathf.Cos(a) * .25f, .02f, Mathf.Sin(a) * .25f, .035f, .03f, .035f, fe); }
                    void Port(float yaw, float w, float k) { var q = new GameObject("ventana").transform; q.SetParent(H, false); q.localPosition = V(0, .215f, 0); q.localRotation = Quaternion.Euler(0, yaw, 0); Tube(q, 0, 0, .245f, w, .06f, brs); Tube(q, 0, 0, .255f, w * .78f, .055f, Lit(eye, k)); for (int i = -1; i <= 1; i++) { Box(q, i * w * .22f, 0, .295f, .014f, w * .8f, .014f, brs); if (i != 0) Box(q, 0, i * w * .2f, .298f, w * .8f, .014f, .014f, brs); } }
                    Port(0, .29f, .8f); Port(-88, .19f, .35f); Port(88, .19f, .35f); for (int s = -1; s <= 1; s += 2) Ball(H, s * .055f, .225f, .275f, .035f, .035f, .02f, Lit(new Color(1, .95f, .75f), 6)); Tube(H, 0, .45f, 0, .13f, .07f, brs, 90); Ball(H, -.13f, .38f, .1f, .13f, .07f, .12f, moss); Ball(H, .15f, .35f, -.12f, .14f, .1f, .13f, moss);
                    Cone(t0, V(0, T - .03f, 0), Vector3.zero, W * 1.16f, W * .7f, .16f, cop, .72f); for (int i = 0; i < 6; i++) Ball(t0, (i - 2.5f) * W * .19f, T - .08f, F + .03f, .04f, .04f, .03f, brs); for (int s = -1; s <= 1; s += 2) { Tube(t0, s * .12f, T - .24f, B - .12f, .21f, .5f, cop, 90); Ball(t0, s * .12f, T + .01f, B - .12f, .2f, .14f, .2f, brs); Box(t0, s * .15f, T - .24f, F + .03f, .16f, .17f, .06f, Mt(0x4E5154, .4f, .5f)); }
                    Bend(t0, "man", hose, .038f, .038f, V(-.12f, T + .05f, B - .12f), V(-.22f, T + .2f, B - .1f), V(-.3f, T + .26f, .02f), V(-.22f, T + .24f, .16f)); Bend(t0, "cade", fe, .022f, .022f, V(-W * .5f, T - .02f, F), V(-.05f, T - .32f, F + .09f), V(W * .5f, tb.min.y + .02f, F)); for (int s = 0; s < 2; s++) { var L = s == 0 ? r.LegL : r.LegR; Box(L, lb.center.x, lb.min.y + .07f, lb.center.z + .03f, lb.size.x + .07f, .15f, lb.size.z + .13f, Mt(0x3C3A38, .45f, .6f)); } K.jawRest = K.jawOpen = 0; break;
                }
            }
            K.glow = new GameObject("ojos").AddComponent<Light>(); K.glow.transform.SetParent(H, false); K.glow.transform.localPosition = new Vector3(0, .26f, .5f); K.glow.type = LightType.Point; K.glow.range = 2.6f; K.glow.intensity = .7f; K.glow.color = eye; K.glow.shadows = LightShadows.None; return K;
        }
    }
    /// Llave de cuerda que gira a la espalda.
    public class Turn : MonoBehaviour { void Update() => transform.Rotate(0, 0, 70 * Time.deltaTime, Space.Self); }
}
