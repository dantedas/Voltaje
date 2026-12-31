using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Asesinos mecanicos con cuerpo propio: esqueleto de acero, pistones que siguen a las articulaciones y la piel hecha jirones.
    /// El cuerpo de bloques sigue debajo, oculto, para las zonas de impacto y las armas.
    public class Robot : MonoBehaviour
    {
        public static bool Is(string id) => Costumes.Machine(id);

        class Spec { public float thigh = .6f, shin = .6f, upper = .5f, fore = .52f, hipY = 1.26f, hipX = .15f, shX = .29f, claw = .26f, tall = 2.55f, hunch = 10, head = 1; public bool birdLeg, slam; public Color eye; }
        class Piece3 { public string bone; public Material mat; public Mesh mesh; }
        class Rod2 { public string a, b; public Vector3 pa, pb; public float r; }
        class EyeDef { public Vector3 at; public float w; public Color c; public float k; public bool slit; }
        class Kit { public Spec s = new Spec(); public List<Piece3> parts = new List<Piece3>(); public List<Rod2> rods = new List<Rod2>(); public List<EyeDef> eyes = new List<EyeDef>(); public Vector3 jawAt, headAt; }
        static readonly Dictionary<string, Kit> kits = new Dictionary<string, Kit>(); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static Material Mt(string tex, int color, float scale, float metal = 1, float tint = 0)
        {
            string k = tex + color + "_" + scale + "_" + metal + "_" + tint; if (mats.TryGetValue(k, out var m)) return m; m = new Material(Resources.Load<Shader>("Robot")) { color = Pal.C(color) };
            m.mainTexture = Resources.Load<Texture2D>("Robot/" + tex); m.SetTexture("_Nor", Resources.Load<Texture2D>("Robot/" + tex + "_n")); m.SetFloat("_Scale", scale); m.SetFloat("_Metal", metal); m.SetFloat("_Tint", tint); return mats[k] = m;
        }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // ---------- Taller: se monta una vez por modelo y se funde una malla por hueso y material ----------
        class Shop
        {
            public Kit K = new Kit(); readonly string id; readonly Dictionary<string, Dictionary<Material, List<CombineInstance>>> bag = new Dictionary<string, Dictionary<Material, List<CombineInstance>>>();
            public readonly Material fe = Mt("acero", 0x8C8A84, 1.7f), dk = Mt("acero", 0x45443F, 1.7f, .8f, 1), br = Mt("acero", 0xB08A48, 2, 1, 1), red = Mt("goma", 0x6E1F1A, 5, 0), blue = Mt("goma", 0x22384E, 5, 0), blk = Mt("goma", 0x1B1A19, 4, 0), hole = Mt("goma", 0x0C0B0A, 3, 0);
            public Shop(string id) { this.id = id; }

            public void P(string b, Mesh m, Material mt, Vector3 at, Quaternion q, Vector3 s)
            {
                if (!bag.TryGetValue(b, out var d)) bag[b] = d = new Dictionary<Material, List<CombineInstance>>(); if (!d.TryGetValue(mt, out var l)) d[mt] = l = new List<CombineInstance>(); l.Add(new CombineInstance { mesh = m, transform = Matrix4x4.TRS(at, q, s) });
            }
            public void Box(string b, Vector3 at, Vector3 s, Material m, Vector3 e = default) => P(b, Geo.Box(s, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * .2f), m, at, Quaternion.Euler(e), Vector3.one);
            public void Ball(string b, Vector3 at, Vector3 s, Material m) => P(b, Geo.Sphere(), m, at, Quaternion.identity, s);
            public void Rod(string b, Vector3 from, Vector3 to, float r, Material m) => P(b, Geo.Tube(), m, (from + to) / 2, Quaternion.LookRotation(to - from), new Vector3(r * 2, r * 2, (to - from).magnitude));
            /// Eje de giro: tambor, tapas y tornillos.
            public void Axle(string b, Vector3 at, float r, float w, Material m, bool side = true)
            {
                Vector3 x = side ? Vector3.right : Vector3.forward; Rod(b, at - x * w / 2, at + x * w / 2, r, m); Rod(b, at - x * (w / 2 + .012f), at + x * (w / 2 + .012f), r * .7f, dk); Rod(b, at - x * (w / 2 + .022f), at + x * (w / 2 + .022f), r * .26f, br);
                for (int i = 0; i < 5; i++) { float a = i * 1.2566f; Vector3 o = side ? V(0, Mathf.Cos(a), Mathf.Sin(a)) : V(Mathf.Cos(a), Mathf.Sin(a), 0); Rod(b, at + o * r * .5f - x * (w / 2 + .019f), at + o * r * .5f + x * (w / 2 + .019f), r * .11f, fe); }
            }
            public void Gear(string b, Vector3 at, Vector3 e, float r, float w, Material m)
            {
                var q = Quaternion.Euler(e); P(b, Geo.Tube(), m, at, q, new Vector3(r * 1.7f, r * 1.7f, w)); P(b, Geo.Tube(), hole, at, q, new Vector3(r * 1.15f, r * 1.15f, w * 1.05f)); P(b, Geo.Tube(), br, at, q, new Vector3(r * .5f, r * .5f, w * 1.5f)); for (int i = 0; i < 3; i++) P(b, Geo.Box(new Vector3(r * 1.3f, r * .2f, w * .8f), .002f), m, at, q * Quaternion.Euler(0, 0, i * 60), Vector3.one);
                for (int i = 0; i < 12; i++) { var k = q * Quaternion.Euler(0, 0, i * 30); P(b, Geo.Taper(new Vector2(r * .3f, w), new Vector2(r * .16f, w * .9f), r * .26f, .001f), m, at + k * Vector3.up * r * .95f, k, Vector3.one); }
            }
            static Vector2[] Rr(float[] r) { var o = new Vector2[r.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = new Vector2(r[i * 2], r[i * 2 + 1]); return o; }
            public void Cable(string b, string key, Material m, float r, params Vector3[] c) { var a = new Vector2[c.Length]; for (int i = 0; i < a.Length; i++) a[i] = Vector2.one * r; P(b, Anatomy.Loft("rb" + id + b + key, c, a, 7), m, Vector3.zero, Quaternion.identity, Vector3.one); }
            /// Forma cerrada que sigue una curva. r: pares ancho y alto.
            public void Form(string b, string key, Material m, Vector3[] c, float[] r, int sides = 18, float rag = 0) => P(b, Anatomy.Loft("rb" + id + b + key, c, Rr(r), sides, 0, 360, false, rag), m, Vector3.zero, Quaternion.identity, Vector3.one);
            /// Cascara rota: por fuera la piel, por dentro la armadura oscura.
            public void Skin(string b, string key, Material m, Vector3[] c, float[] r, float a0, float a1, float rag, float thick = .012f)
            {
                P(b, Anatomy.Loft("rb" + id + b + key, c, Rr(r), 26, a0, a1, false, rag), m, Vector3.zero, Quaternion.identity, Vector3.one); var s = (float[])r.Clone(); for (int i = 0; i < s.Length; i++) s[i] = Mathf.Max(.002f, s[i] - thick); P(b, Anatomy.Loft("rb" + id + b + key + "i", c, Rr(s), 26, a0, a1, true, rag), hole, Vector3.zero, Quaternion.identity, Vector3.one);
            }
            static Mesh quill, claw; public static Mesh Claw => claw ? claw : claw = Anatomy.Loft("rbgarra", new[] { V(0, .04f, 0), V(0, -.2f, .05f), V(0, -.5f, .06f), V(0, -.8f, -.04f), V(0, -1, -.2f) }, new[] { new Vector2(.1f, .11f), new Vector2(.115f, .15f), new Vector2(.09f, .13f), new Vector2(.05f, .075f), new Vector2(.006f, .01f) }, 10);
            /// Pluma o jiron: mide 1 hacia abajo y se escala.
            public void Quill(string b, Material m, Vector3 at, Vector3 e, float w, float len, float t = .5f) { if (!quill) quill = Anatomy.Loft("rbpluma", new[] { V(0, 0, 0), V(0, -.15f, .02f), V(0, -.6f, .03f), V(0, -.9f, 0), V(0, -1, -.02f) }, new[] { new Vector2(.16f, .05f), new Vector2(.46f, .045f), new Vector2(.5f, .04f), new Vector2(.3f, .03f), new Vector2(.02f, .02f) }, 8); P(b, quill, m, at, Quaternion.Euler(e), new Vector3(w, len, w * t)); }
            public void Tooth(string b, Vector3 at, Vector3 e, float w, float len, Material m) => P(b, Geo.Taper(new Vector2(w, w * .8f), new Vector2(w * .14f, w * .14f), len, .0008f), m, at, Quaternion.Euler(e), Vector3.one);
            public void Link(string a, Vector3 pa, string b, Vector3 pb, float r) => K.rods.Add(new Rod2 { a = a, pa = pa, b = b, pb = pb, r = r });

            // ---------- Esqueleto comun ----------
            public void Frame(float wide, float deep)
            {
                var S = K.s;
                Box("pelvis", V(0, .02f, 0), V(.2f, .11f, .15f), dk); Axle("pelvis", Vector3.zero, .062f, S.hipX * 2 - .06f, fe); Gear("pelvis", V(0, .01f, .095f), Vector3.zero, .062f, .022f, br); Box("pelvis", V(0, -.075f, .0f), V(.07f, .09f, .11f), fe); for (int i = -1; i <= 1; i += 2) { Rod("pelvis", V(i * .07f, .05f, -.04f), V(i * .1f, .13f, -.05f), .014f, fe); Box("pelvis", V(i * (S.hipX - .03f), .05f, 0), V(.05f, .1f, .13f), dk, V(0, 0, i * -18)); }
                void Bone1(string b, float y, float z, float k) { P(b, Geo.Tube(), fe, V(0, y, z), Quaternion.Euler(90, 0, 0), V(.095f * k, .085f * k, .032f)); P(b, Geo.Tube(), blk, V(0, y + .024f, z), Quaternion.Euler(90, 0, 0), V(.075f * k, .068f * k, .018f)); Box(b, V(0, y - .004f, z - .06f * k), V(.018f, .026f, .07f * k), fe, V(-28, 0, 0)); for (int i = -1; i <= 1; i += 2) Box(b, V(i * .06f * k, y, z - .012f), V(.05f * k, .017f, .024f), dk, V(0, i * 18, i * 10)); }
                for (int i = 0; i < 6; i++) Bone1("cintura", i * .047f, -.02f, 1.05f - i * .02f);
                for (int i = -1; i <= 1; i += 2) { Cable("cintura", "a" + i, i < 0 ? red : blue, .011f, V(i * .07f, -.07f, .02f), V(i * .12f, .06f, .05f), V(i * .09f, .18f, .03f), V(i * .07f, .32f, .02f)); Cable("cintura", "b" + i, blk, .016f, V(i * .05f, -.08f, .04f), V(i * .055f, .08f, .085f), V(i * .075f, .2f, .06f), V(i * .05f, .33f, .03f)); Cable("cintura", "c" + i, i < 0 ? blk : red, .008f, V(i * .03f, -.06f, .05f), V(i * .1f, .02f, .1f), V(i * .05f, .16f, .1f), V(i * .1f, .32f, .05f)); }
                Cable("cintura", "suelto", blue, .008f, V(.05f, .1f, .07f), V(.09f, .02f, .12f), V(.1f, -.12f, .13f), V(.085f, -.22f, .12f)); // cable arrancado que cuelga
                for (int i = 0; i < 9; i++) Bone1("pecho", i * .052f, -deep * .62f, 1);
                for (int i = 0; i < 6; i++) for (int s = -1; s <= 1; s += 2)
                {
                    float k = Mathf.Sin((i + 1.7f) / 7.4f * Mathf.PI), rx = wide * (.72f + k * .24f), rz = deep * (.72f + k * .24f), y = .03f + i * .07f; int cut = s > 0 && i == 2 ? 5 : 8; var c = new Vector3[cut]; var r = new Vector2[cut]; for (int j = 0; j < cut; j++) { float a = Mathf.Lerp(8, 168, j / 7f) * Mathf.Deg2Rad; c[j] = V(s * Mathf.Sin(a) * rx, y - Mathf.Sin(a * .8f) * .035f, -Mathf.Cos(a) * rz); r[j] = new Vector2(.0085f, .015f); }
                    P("pecho", Anatomy.Loft("rb" + id + "cos" + i + s, c, r, 8, 0, 360, false, cut < 8 ? .02f : 0), fe, Vector3.zero, Quaternion.identity, Vector3.one);
                }
                Box("pecho", V(0, .22f, deep * .93f), V(.05f, .36f, .018f), fe); for (int i = 0; i < 5; i++) Ball("pecho", V(0, .07f + i * .075f, deep * .93f + .011f), Vector3.one * .02f, br);
                // Motor, ventilador y mazo de cables tras las costillas
                Rod("pecho", V(0, .04f, 0), V(0, .36f, 0), .075f, dk); for (int i = 0; i < 6; i++) Rod("pecho", V(0, .07f + i * .05f, 0), V(0, .085f + i * .05f, 0), .086f, i % 2 == 0 ? br : fe); Gear("pecho", V(.07f, .16f, .07f), V(0, 24, 0), .06f, .02f, fe); Gear("pecho", V(-.06f, .27f, .075f), V(0, -18, 0), .05f, .02f, br); Gear("pecho", V(.02f, .33f, .085f), V(0, 0, 0), .035f, .018f, fe); Box("pecho", V(-.1f, .12f, .03f), V(.07f, .12f, .09f), dk); Box("pecho", V(.11f, .3f, .01f), V(.06f, .1f, .08f), dk);
                for (int i = 0; i < 6; i++) { float a = i * 1.05f; Cable("pecho", "m" + i, i % 3 == 0 ? red : i % 3 == 1 ? blue : blk, .008f + i % 2 * .004f, V(Mathf.Cos(a) * .06f, .0f, Mathf.Sin(a) * .05f), V(Mathf.Cos(a) * wide * .55f, .14f, Mathf.Sin(a) * deep * .55f), V(Mathf.Cos(a + .5f) * wide * .5f, .32f, Mathf.Sin(a + .5f) * deep * .5f), V(Mathf.Cos(a) * .05f, .47f, Mathf.Sin(a) * .04f)); }
                for (int s = -1; s <= 1; s += 2) { Rod("pecho", V(s * .03f, .42f, deep * .85f), V(s * S.shX * .92f, .43f, 0), .017f, fe); Rod("pecho", V(s * .03f, .4f, -deep * .6f), V(s * S.shX * .92f, .42f, -.01f), .02f, dk); Ball("pecho", V(s * S.shX, .4f, 0), Vector3.one * .125f, dk); Axle("pecho", V(s * S.shX, .4f, 0), .045f, .15f, fe, false); }
                for (int i = 0; i < 4; i++) Bone1("cuello", i * .044f, -.01f, .8f); for (int i = 0; i < 5; i++) { float a = i * 1.257f + .4f; Cable("cuello", "n" + i, i % 3 == 0 ? red : i % 3 == 1 ? blk : blue, .009f, V(Mathf.Cos(a) * .07f, -.05f, Mathf.Sin(a) * .06f), V(Mathf.Cos(a) * .085f, .05f, Mathf.Sin(a) * .08f), V(Mathf.Cos(a) * .05f, .17f, Mathf.Sin(a) * .05f)); }
                for (int i = 0; i < 2; i++)
                {
                    string h = "hombro" + i, c = "codo" + i, m = "mano" + i, d = "dedos" + i, t = "muslo" + i, n = "tibia" + i; float o = i == 0 ? -1 : 1;
                    Rod(h, V(0, .02f, 0), V(0, -S.upper, 0), .024f, fe); Rod(h, V(o * .035f, -.06f, 0), V(o * .035f, -S.upper + .05f, 0), .013f, dk); Rod(h, V(0, -.07f, 0), V(0, -S.upper * .55f, 0), .046f, dk); Rod(h, V(0, -.1f, 0), V(0, -.13f, 0), .053f, br); Rod(h, V(0, -S.upper * .5f, 0), V(0, -S.upper * .55f, 0), .053f, fe); Cable(h, "u", o < 0 ? red : blue, .008f, V(o * .03f, -.02f, -.05f), V(o * .06f, -S.upper * .4f, -.05f), V(o * .03f, -S.upper * .95f, -.045f));
                    Axle(c, Vector3.zero, .05f, .1f, fe); for (int s = -1; s <= 1; s += 2) Rod(c, V(s * .028f, -.02f, 0), V(s * .022f, -S.fore + .02f, 0), .0165f, fe); Rod(c, V(0, -.06f, -.02f), V(0, -S.fore * .55f, -.02f), .034f, dk); Rod(c, V(0, -S.fore * .5f, -.02f), V(0, -S.fore + .03f, -.01f), .012f, br); Box(c, V(0, -S.fore * .32f, .03f), V(.075f, .14f, .03f), dk); Cable(c, "f", blk, .009f, V(o * .03f, .03f, -.05f), V(o * .06f, -.14f, -.05f), V(o * .03f, -S.fore, -.03f)); Gear(c, V(o * -.07f, 0, 0), V(0, 90, 0), .042f, .016f, br);
                    Axle(m, Vector3.zero, .034f, .08f, dk); Box(m, V(0, -.07f, 0), V(.1f, .11f, .035f), fe); Box(m, V(0, -.065f, .02f), V(.075f, .08f, .016f), dk); for (int j = -1; j <= 1; j++) Rod(m, V(j * .03f, -.02f, .03f), V(j * .034f, -.12f, .024f), .005f, br);
                    for (int j = 0; j < 4; j++) { bool th = j == 3; float x = th ? o * -.062f : (j - 1) * .036f, y = th ? .05f : 0; var q = Quaternion.Euler(0, 0, th ? o * -34 : (j - 1) * 9); Vector3 at = V(x, y, 0), k1 = at + q * V(0, -.085f, .012f); Ball(d, at, Vector3.one * .034f, dk); Rod(d, at, k1, .011f, fe); Ball(d, k1, Vector3.one * .029f, br); float L = S.claw * (th ? .72f : 1 - Mathf.Abs(j - 1) * .08f); P(d, Claw, fe, k1, q * Quaternion.Euler(8, 0, 0), V(L * .75f, L, L * .9f)); }
                    Axle(t, Vector3.zero, .064f, .11f, dk); Rod(t, V(0, -.03f, 0), V(0, -S.thigh, 0), .029f, fe); for (int s = -1; s <= 1; s += 2) Rod(t, V(s * .045f, -.05f, .01f), V(s * .04f, -S.thigh + .03f, 0), .013f, fe); Rod(t, V(0, -.09f, 0), V(0, -S.thigh * .52f, 0), .055f, dk); Rod(t, V(0, -.12f, 0), V(0, -.15f, 0), .063f, br); Cable(t, "g", blk, .012f, V(o * .04f, .0f, -.06f), V(o * .08f, -S.thigh * .45f, -.06f), V(o * .04f, -S.thigh, -.05f)); Cable(t, "g2", red, .007f, V(o * .05f, .0f, .05f), V(o * .085f, -S.thigh * .4f, .04f), V(o * .05f, -S.thigh * .95f, .04f));
                    Axle(n, Vector3.zero, .056f, .12f, fe); Rod(n, V(0, -.02f, 0), V(0, -S.shin, 0), .026f, fe); Rod(n, V(0, -.05f, -.045f), V(0, -S.shin * .6f, -.05f), .027f, dk); Rod(n, V(0, -S.shin * .55f, -.05f), V(0, -S.shin + .03f, -.03f), .011f, br); for (int s = -1; s <= 1; s += 2) Box(n, V(s * .035f, -S.shin * .4f, .01f), V(.012f, S.shin * .55f, .05f), dk); Gear(n, V(o * .085f, 0, 0), V(0, 90, 0), .045f, .016f, br); Axle("pie" + i, Vector3.zero, .038f, .1f, dk);
                    Link(t, V(0, -S.thigh * .38f, S.birdLeg ? .075f : -.075f), n, V(0, -S.shin * .26f, S.birdLeg ? .07f : -.075f), .02f); Link(h, V(0, -S.upper * .4f, .058f), c, V(0, -S.fore * .3f, .055f), .016f); Link("pelvis", V(o * .1f, .04f, .02f), "pecho", V(o * wide * .62f, .06f, .0f), .017f); Link("pecho", V(o * .09f, .45f, .05f), "cabeza", V(o * .06f, .02f, .02f), .0105f); Link(n, V(0, -S.shin * .5f, -.075f), "pie" + i, V(0, -.03f, -.09f), .013f);
                }
            }
            /// Pie de tres garras o pezuña.
            public void Foot(int i, bool hoof, Material m)
            {
                string b = "pie" + i; if (hoof) { for (int s = -1; s <= 1; s += 2) Form(b, "h" + s, m, new[] { V(s * .032f, .0f, .0f), V(s * .036f, -.04f, .03f), V(s * .04f, -.085f, .055f), V(s * .04f, -.1f, .06f) }, new[] { .028f, .045f, .034f, .07f, .042f, .09f, .042f, .09f }, 12); Rod(b, V(0, .0f, 0), V(0, -.05f, .02f), .04f, dk); return; }
                Box(b, V(0, -.055f, .02f), V(.1f, .045f, .15f), dk); Box(b, V(0, -.04f, .03f), V(.07f, .05f, .1f), fe); for (int j = -1; j <= 2; j++) { bool back = j == 2; var q = Quaternion.Euler(0, back ? 180 : j * 24, 0); Vector3 a = V(back ? 0 : j * .035f, -.055f, back ? -.05f : .08f), k = a + q * V(0, -.01f, .1f); Rod(b, a, k, .019f, m); Ball(b, k, Vector3.one * .045f, br); P(b, Claw, fe, k, q * Quaternion.Euler(-78, 0, 0), V(.13f, back ? .11f : .17f, .15f)); }
            }
            public Kit Done()
            {
                foreach (var b in bag) foreach (var m in b.Value) { var me = new Mesh { name = id + " " + b.Key }; int n = 0; foreach (var c in m.Value) n += c.mesh.vertexCount; if (n > 65000) me.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; me.CombineMeshes(m.Value.ToArray(), true, true); me.RecalculateBounds(); K.parts.Add(new Piece3 { bone = b.Key, mat = m.Key, mesh = me }); }
                return K;
            }
        }

        static Kit Get(string id)
        {
            if (kits.TryGetValue(id, out var old)) return old; var h = new Shop(id); var K = h.K; var S = K.s; var fe = h.fe; var dk = h.dk; var br = h.br; Material hole = h.hole; void Eye(float x, float y, float z, float w, Color c, float k, bool slit = false) { K.eyes.Add(new EyeDef { at = V(x, y, z), w = w, c = c, k = k, slit = slit }); }
            float[] F(params float[] f) => f; Vector3[] C(params Vector3[] c) => c;
            /// Cuenca de camara: anillos y tornillos alrededor del ojo.
            void Socket(float x, float y, float z, float r, Material m) { h.Rod("cabeza", V(x, y, z - .05f), V(x, y, z + .004f), r * 1.25f, m); h.Rod("cabeza", V(x, y, z - .05f), V(x, y, z + .012f), r * 1.08f, dk); h.Rod("cabeza", V(x, y, z - .06f), V(x, y, z + .0135f), r * .98f, hole); for (int i = 0; i < 6; i++) { float a = i * 1.047f; h.Ball("cabeza", V(x + Mathf.Cos(a) * r * 1.16f, y + Mathf.Sin(a) * r * 1.16f, z + .005f), Vector3.one * r * .2f, br); } }
            switch (id)
            {
                case "Graznido":
                {
                    S.birdLeg = true; S.thigh = .62f; S.shin = .66f; S.hipY = 1.3f; S.claw = .3f; S.tall = 2.7f; S.hunch = 13; S.eye = new Color(1, .55f, .1f); K.jawAt = V(0, .035f, .07f); K.headAt = V(0, .17f, .03f); h.Frame(.21f, .165f);
                    var pl = Mt("plumas", 0x3C4A5A, 1.5f); var pd = Mt("plumas", 0x20262E, 1.5f); var beak = Mt("chapa", 0xB58528, 1.5f); var leg = Mt("chapa", 0x8F6D2A, 1.7f);
                    h.Skin("pecho", "espalda", pl, C(V(0, -.1f, -.01f), V(0, .02f, 0), V(0, .16f, 0), V(0, .3f, 0), V(0, .42f, 0), V(0, .5f, -.01f), V(0, .54f, -.01f)), F(.17f, .14f, .225f, .18f, .262f, .21f, .285f, .222f, .27f, .2f, .19f, .15f, .11f, .1f), -62, 214, .085f);
                    h.Skin("pecho", "jiron", pd, C(V(0, .26f, 0), V(0, .36f, 0), V(0, .45f, 0), V(0, .5f, 0)), F(.292f, .23f, .285f, .222f, .24f, .18f, .18f, .14f), 222, 292, .09f); h.Skin("pelvis", "falda", pd, C(V(0, .13f, -.01f), V(0, .05f, -.01f), V(0, -.05f, -.01f), V(0, -.15f, -.01f)), F(.15f, .12f, .2f, .15f, .22f, .17f, .2f, .16f), -8, 205, .1f);
                    for (int i = 0; i < 9; i++) h.Quill("pelvis", i % 2 == 0 ? pd : pl, V((i - 4) * .034f, .02f - i % 2 * .03f, -.15f), V(34 + i % 3 * 7, 0, (i - 4) * 7), .1f, .5f - Mathf.Abs(i - 4) * .03f + i % 3 * .04f); for (int r = 0; r < 2; r++) for (int i = 0; i < 13; i++) { float a = Mathf.Lerp(-1.9f, 1.9f, i / 12f) + Mathf.PI; h.Quill("pecho", (i + r) % 3 == 0 ? pd : pl, V(Mathf.Sin(a) * (.13f + r * .07f), .52f - r * .075f, Mathf.Cos(a) * (.11f + r * .05f)), V(-30 + r * 8, a * Mathf.Rad2Deg + 180, 0), .085f, .17f + i % 3 * .035f); }
                    for (int i = 0; i < 2; i++)
                    {
                        float o = i == 0 ? -1 : 1; string u = "hombro" + i, c = "codo" + i; h.Skin(u, "manga", pl, C(V(0, .07f, 0), V(0, .02f, 0), V(0, -.12f, 0), V(0, -.24f, 0), V(0, -.33f, 0)), F(.04f, .05f, .1f, .105f, .105f, .11f, .085f, .09f, .075f, .08f), i == 0 ? 0 : -60, i == 0 ? 260 : 190, .08f);
                        for (int j = 0; j < 9; j++) h.Quill(c, j % 3 == 0 ? pl : pd, V(o * .035f, -.02f - j * .052f, -.045f), V(24 + j * 2.5f, o * 38, o * (12 - j)), .095f, .46f - j * .028f + j % 2 * .05f); for (int j = 0; j < 5; j++) h.Quill(u, j % 2 == 0 ? pd : pl, V(o * .06f, -.05f - j * .07f, -.04f), V(18, o * 50, o * 14), .1f, .27f + j % 2 * .05f); h.Skin("muslo" + i, "muslo", pl, C(V(0, .04f, 0), V(0, -.08f, 0), V(0, -.2f, 0), V(0, -.33f, 0), V(0, -.42f, 0)), F(.1f, .11f, .125f, .14f, .115f, .125f, .085f, .09f, .07f, .075f), i == 0 ? -50 : 20, i == 0 ? 220 : 320, .09f);
                        h.Skin("tibia" + i, "canilla", leg, C(V(0, -.08f, 0), V(0, -.2f, 0), V(0, -.4f, 0), V(0, -.55f, 0)), F(.062f, .068f, .06f, .066f, .05f, .056f, .047f, .05f), 190, 350, .03f); h.Foot(i, false, leg);
                    }
                    // Cabeza de cuervo: el lado derecho perdio la piel
                    h.Form("cabeza", "craneo", fe, C(V(0, .07f, -.12f), V(0, .085f, -.09f), V(0, .09f, 0), V(0, .08f, .08f), V(0, .07f, .12f)), F(.03f, .04f, .095f, .1f, .118f, .122f, .1f, .1f, .06f, .06f), 20); h.Skin("cabeza", "piel", pl, C(V(0, .06f, -.19f), V(0, .08f, -.15f), V(0, .095f, -.06f), V(0, .095f, .03f), V(0, .085f, .11f), V(0, .07f, .15f)), F(.04f, .05f, .11f, .12f, .148f, .152f, .146f, .146f, .11f, .11f, .08f, .075f), 62, 268, .055f); h.Skin("cabeza", "parche", pd, C(V(0, .06f, -.19f), V(0, .08f, -.15f), V(0, .095f, -.08f), V(0, .095f, -.03f)), F(.04f, .05f, .111f, .121f, .149f, .153f, .149f, .153f), -70, 60, .05f);
                    h.Form("cabeza", "pico", beak, C(V(0, .08f, .07f), V(0, .1f, .15f), V(0, .1f, .27f), V(0, .07f, .4f), V(0, .0f, .5f), V(0, -.045f, .525f)), F(.085f, .06f, .08f, .062f, .06f, .052f, .042f, .04f, .02f, .024f, .003f, .005f), 18); h.Rod("cabeza", V(-.11f, .035f, .07f), V(.11f, .035f, .07f), .024f, dk); h.Rod("cabeza", V(-.118f, .035f, .07f), V(.118f, .035f, .07f), .01f, br); for (int s = -1; s <= 1; s += 2) { h.Ball("cabeza", V(s * .05f, .13f, .2f), V(.012f, .012f, .04f), hole); for (int i = 0; i < 7; i++) h.Tooth("cabeza", V(s * (.066f - i * .0065f), .048f - i * i * .0008f, .16f + i * .037f), V(180, 0, s * -6), .016f, .034f, fe); }
                    h.Form("mandibula", "bajo", beak, C(V(0, 0, .0f), V(0, .0f, .1f), V(0, .002f, .22f), V(0, -.01f, .36f), V(0, -.025f, .42f)), F(.07f, .026f, .068f, .027f, .05f, .023f, .024f, .015f, .003f, .003f), 16); h.Form("mandibula", "lengua", h.red, C(V(0, .02f, .05f), V(0, .032f, .15f), V(0, .03f, .26f), V(0, .04f, .31f)), F(.03f, .01f, .028f, .01f, .018f, .008f, .003f, .003f), 10); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 6; i++) h.Tooth("mandibula", V(s * (.056f - i * .0075f), .03f, .11f + i * .037f), V(0, 0, s * 6), .013f, .028f, fe);
                    Socket(-.105f, .125f, .1f, .04f, br); Eye(-.105f, .125f, .1f, .07f, S.eye, 3); Socket(.09f, .12f, .11f, .034f, fe); Eye(.09f, .12f, .11f, .052f, new Color(1, .12f, .05f), 3); for (int i = 0; i < 4; i++) h.Cable("cabeza", "ojo" + i, i % 2 == 0 ? h.red : h.blue, .005f, V(.09f, .1f + i * .012f, .07f), V(.13f, .1f + i * .014f, .03f), V(.11f, .06f + i * .02f, -.04f));
                    for (int i = 0; i < 8; i++) h.Quill("cabeza", i % 2 == 0 ? pd : pl, V((i - 3.5f) * .022f, .225f - Mathf.Abs(i - 3.5f) * .008f, .02f - i % 3 * .05f), V(118 + i % 3 * 13, 0, (i - 3.5f) * 6), .065f, .24f + i % 3 * .06f); break;
                }
                case "Berrido":
                {
                    S.thigh = .6f; S.shin = .62f; S.hipY = 1.27f; S.shX = .34f; S.claw = .24f; S.upper = .52f; S.tall = 2.65f; S.hunch = 12; S.eye = new Color(.5f, 1, .3f); K.jawAt = V(0, .03f, .06f); K.headAt = V(0, .17f, .07f); h.Frame(.25f, .19f);
                    var fur = Mt("pelo", 0xA08C6A, 1.25f); var fd = Mt("pelo", 0x5B4A36, 1.25f); var mask = Mt("chapa", 0xB09A74, 1.4f); var horn = Mt("goma", 0x54483A, 1.6f, 0);
                    h.Skin("pecho", "lomo", fur, C(V(0, -.16f, -.01f), V(0, 0, 0), V(0, .15f, 0), V(0, .3f, 0), V(0, .43f, 0), V(0, .52f, -.02f), V(0, .57f, -.02f)), F(.19f, .15f, .27f, .21f, .305f, .24f, .335f, .25f, .32f, .23f, .22f, .17f, .13f, .12f), -48, 232, .1f); h.Skin("pecho", "tira", fd, C(V(0, .02f, 0), V(0, .12f, 0), V(0, .2f, 0)), F(.29f, .23f, .3f, .24f, .31f, .245f), 236, 308, .1f); h.Skin("pelvis", "ancas", fur, C(V(0, .16f, 0), V(0, .06f, 0), V(0, -.05f, 0), V(0, -.14f, 0)), F(.17f, .14f, .225f, .175f, .235f, .185f, .2f, .16f), -30, 236, .1f);
                    for (int r = 0; r < 2; r++) for (int i = 0; i < 15; i++) { float a = Mathf.Lerp(-2.5f, 2.5f, i / 14f) + Mathf.PI; h.Quill("pecho", (i + r) % 3 == 0 ? fd : fur, V(Mathf.Sin(a) * (.15f + r * .08f), .56f - r * .07f, Mathf.Cos(a) * (.13f + r * .06f)), V(-34 + r * 12, a * Mathf.Rad2Deg + 180, i % 2 * 8), .1f, .2f + i % 3 * .05f, 1.1f); }
                    for (int i = 0; i < 2; i++)
                    {
                        float o = i == 0 ? -1 : 1; string u = "hombro" + i, c = "codo" + i; h.Skin(u, "manga", fur, C(V(0, .09f, 0), V(0, .04f, 0), V(0, -.1f, 0), V(0, -.24f, 0), V(0, -.36f, 0)), F(.05f, .06f, .125f, .135f, .13f, .14f, .105f, .11f, .09f, .095f), i == 0 ? -40 : 30, i == 0 ? 230 : 330, .1f); h.Skin(c, "puño", fd, C(V(0, -.1f, 0), V(0, -.2f, 0), V(0, -.36f, 0), V(0, -.46f, 0)), F(.085f, .09f, .095f, .1f, .085f, .09f, .1f, .105f), i == 0 ? 20 : -80, i == 0 ? 330 : 170, .09f); for (int j = 0; j < 6; j++) h.Quill(c, j % 2 == 0 ? fur : fd, V(Mathf.Cos(j) * .07f, -.4f, Mathf.Sin(j) * .07f), V(Mathf.Sin(j) * -16, 0, Mathf.Cos(j) * 16), .07f, .14f, 1);
                        h.Skin("muslo" + i, "muslo", fur, C(V(0, .06f, 0), V(0, -.08f, 0), V(0, -.22f, 0), V(0, -.36f, 0), V(0, -.45f, 0)), F(.11f, .12f, .15f, .165f, .135f, .15f, .1f, .11f, .085f, .09f), i == 0 ? 10 : -100, i == 0 ? 300 : 165, .1f); h.Skin("tibia" + i, "pata", fd, C(V(0, -.22f, 0), V(0, -.34f, 0), V(0, -.48f, 0), V(0, -.6f, .01f)), F(.075f, .08f, .075f, .085f, .08f, .09f, .1f, .115f), i == 0 ? -40 : 60, i == 0 ? 250 : 350, .09f); h.Foot(i, true, horn);
                    }
                    // Mascara de carnero: placa pintada en el morro y pelo arrancado
                    h.Form("cabeza", "craneo", fe, C(V(0, .09f, -.13f), V(0, .1f, -.1f), V(0, .11f, 0), V(0, .095f, .1f), V(0, .08f, .2f), V(0, .07f, .27f)), F(.03f, .04f, .1f, .105f, .12f, .125f, .095f, .095f, .07f, .06f, .045f, .035f), 20); h.Skin("cabeza", "pelo", fur, C(V(0, .08f, -.18f), V(0, .1f, -.14f), V(0, .12f, -.03f), V(0, .115f, .07f), V(0, .1f, .13f)), F(.05f, .06f, .13f, .14f, .165f, .17f, .145f, .145f, .12f, .11f), -18, 176, .06f);
                    h.Skin("cabeza", "morro", mask, C(V(0, .1f, .09f), V(0, .09f, .16f), V(0, .075f, .26f), V(0, .068f, .33f), V(0, .066f, .36f)), F(.118f, .1f, .1f, .085f, .085f, .07f, .078f, .062f, .05f, .038f), -30, 196, .022f); h.Form("cabeza", "nariz", h.blk, C(V(0, .09f, .335f), V(0, .092f, .365f), V(0, .088f, .385f)), F(.05f, .03f, .046f, .028f, .015f, .01f), 14); for (int s = -1; s <= 1; s += 2) h.Ball("cabeza", V(s * .02f, .09f, .378f), V(.016f, .011f, .02f), hole); for (int i = 0; i < 5; i++) for (int s = -1; s <= 1; s += 2) h.Ball("cabeza", V(s * (.1f - i * .008f), .055f, .13f + i * .045f), Vector3.one * .012f, br);
                    h.Rod("cabeza", V(-.12f, .03f, .06f), V(.12f, .03f, .06f), .028f, dk); h.Rod("cabeza", V(-.13f, .03f, .06f), V(.13f, .03f, .06f), .012f, br); for (int i = 0; i < 6; i++) { h.Box("cabeza", V((i - 2.5f) * .02f, .018f, .32f - Mathf.Abs(i - 2.5f) * .012f), V(.018f, .045f, .014f), Mt("goma", 0xB7A67C, 6, 0), V(0, (i - 2.5f) * 12, 0)); h.Box("mandibula", V((i - 2.5f) * .019f, .025f, .255f - Mathf.Abs(i - 2.5f) * .012f), V(.017f, .045f, .013f), Mt("goma", 0xA8986E, 6, 0), V(0, (i - 2.5f) * 12, i % 2 * 5)); }
                    for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) h.Tooth("mandibula", V(s * .06f, .025f, .1f + i * .034f), Vector3.zero, .018f, .035f, fe); h.Form("mandibula", "bajo", mask, C(V(0, -.005f, .0f), V(0, -.012f, .1f), V(0, -.008f, .2f), V(0, 0, .28f)), F(.085f, .03f, .08f, .032f, .07f, .028f, .04f, .018f), 16); h.Form("mandibula", "lengua", h.red, C(V(0, .022f, .03f), V(0, .034f, .13f), V(0, .03f, .23f)), F(.04f, .012f, .036f, .012f, .01f, .005f), 10); for (int i = 0; i < 7; i++) h.Quill("mandibula", i % 2 == 0 ? fd : fur, V((i - 3) * .014f, -.02f, .23f - i % 2 * .04f), V(-8 + i % 3 * 6, 0, (i - 3) * 5), .045f, .2f + i % 3 * .05f, 1);
                    for (int s = -1; s <= 1; s += 2) { Socket(s * .092f, .15f, .125f, .036f, s < 0 ? fe : dk); Eye(s * .092f, .15f, .125f, .064f, s < 0 ? S.eye : new Color(.9f, 1, .5f), s < 0 ? 3 : 1.1f, true); h.Quill("cabeza", fd, V(s * .15f, .15f, -.02f), V(-12, s * 20, s * 74), .1f, .26f, .7f); h.Box("cabeza", V(s * .092f, .205f, .11f), V(.1f, .022f, .07f), mask, V(-12, 0, s * 17)); }
                    for (int s = -1; s <= 1; s += 2) { int n = s < 0 ? 15 : 8; var c = new Vector3[n]; var r = new Vector2[n]; for (int i = 0; i < n; i++) { float a = i * .44f - .35f, q = Mathf.Lerp(.19f, .07f, i / 14f); c[i] = V(s * (.08f + i * .017f), .22f + Mathf.Cos(a) * q - .06f, -.05f - Mathf.Sin(a) * q); float w = Mathf.Lerp(.058f, .008f, i / 14f) * (i % 2 == 0 ? 1.1f : .95f); r[i] = new Vector2(w, w); } h.P("cabeza", Anatomy.Loft("rbcuerno" + s, c, r, 14, 0, 360, false, s > 0 ? .03f : 0), horn, Vector3.zero, Quaternion.identity, Vector3.one); h.Rod("cabeza", V(s * .07f, .2f, -.04f), V(s * .1f, .24f, -.045f), .07f, dk); }
                    h.Form("cuello", "cencerro", Mt("chapa", 0x9A7A34, 2), C(V(0, .02f, .16f), V(0, .0f, .165f), V(0, -.09f, .17f), V(0, -.11f, .17f)), F(.02f, .02f, .045f, .035f, .065f, .05f, .07f, .055f), 16); h.Rod("cuello", V(-.13f, .03f, .06f), V(0, .025f, .16f), .012f, h.blk); h.Rod("cuello", V(.13f, .03f, .06f), V(0, .025f, .16f), .012f, h.blk); break;
                }
                case "Croador":
                {
                    S.slam = true; S.thigh = .56f; S.shin = .54f; S.hipY = 1.08f; S.hipX = .2f; S.shX = .43f; S.upper = .54f; S.fore = .62f; S.claw = .16f; S.tall = 2.35f; S.hunch = 17; S.eye = new Color(1, .3f, .1f); K.jawAt = V(0, .02f, -.08f); K.headAt = V(0, .13f, .08f); h.Frame(.32f, .25f);
                    var sk = Mt("goma", 0x6E7B34, 1.1f, 0); var be = Mt("goma", 0xB0A468, 1.1f, 0); var cop = Mt("chapa", 0x9A5E36, 1.5f);
                    h.Skin("pecho", "lomo", sk, C(V(0, -.2f, 0), V(0, -.06f, 0), V(0, .1f, 0), V(0, .27f, 0), V(0, .42f, 0), V(0, .53f, -.01f), V(0, .58f, -.01f)), F(.25f, .22f, .35f, .3f, .4f, .335f, .41f, .32f, .37f, .28f, .25f, .2f, .14f, .13f), -32, 212, .07f); h.Skin("pecho", "panza", be, C(V(0, -.19f, .01f), V(0, -.09f, .01f), V(0, -.03f, .01f)), F(.27f, .24f, .34f, .3f, .365f, .32f), 214, 326, .06f); h.Skin("pecho", "cuello", be, C(V(0, .37f, 0), V(0, .46f, 0), V(0, .53f, 0)), F(.385f, .29f, .33f, .25f, .24f, .19f), 214, 326, .05f); h.Skin("pelvis", "cadera", sk, C(V(0, .18f, 0), V(0, .06f, 0), V(0, -.07f, 0), V(0, -.17f, 0)), F(.22f, .19f, .28f, .24f, .28f, .24f, .21f, .18f), -50, 250, .08f);
                    h.Rod("pecho", V(0, .17f, .23f), V(0, .17f, .335f), .16f, cop); h.Rod("pecho", V(0, .17f, .25f), V(0, .17f, .342f), .135f, hole); h.Rod("pecho", V(0, .17f, .3f), V(0, .17f, .325f), .06f, dk); for (int i = -3; i <= 3; i++) h.Box("pecho", V(0, .17f + i * .036f, .343f), V(2 * Mathf.Sqrt(.0182f - i * i * .0013f), .009f, .012f), fe, V(0, 0, i == 1 ? 9 : 0)); for (int i = 0; i < 10; i++) { float a = i * .628f; h.Ball("pecho", V(Mathf.Cos(a) * .147f, .17f + Mathf.Sin(a) * .147f, .336f), Vector3.one * .02f, br); }
                    h.Rod("pecho", V(0, .24f, -.3f), V(0, .24f, -.5f), .02f, br); for (int s = -1; s <= 1; s += 2) { h.P("pecho", Geo.Tube(), cop, V(s * .1f, .24f, -.49f), Quaternion.identity, V(.19f, .19f, .03f)); h.P("pecho", Geo.Tube(), hole, V(s * .1f, .24f, -.49f), Quaternion.identity, V(.1f, .1f, .034f)); }
                    for (int i = 0; i < 2; i++)
                    {
                        float o = i == 0 ? -1 : 1; string u = "hombro" + i, c = "codo" + i; h.Skin(u, "hombrera", cop, C(V(0, .13f, 0), V(0, .09f, 0), V(0, 0, 0), V(0, -.09f, 0)), F(.03f, .03f, .11f, .12f, .15f, .16f, .15f, .16f), i == 0 ? 60 : -120, i == 0 ? 300 : 120, .02f); h.Skin(u, "brazo", sk, C(V(0, .05f, 0), V(0, -.08f, 0), V(0, -.24f, 0), V(0, -.38f, 0), V(0, -.46f, 0)), F(.1f, .11f, .125f, .13f, .115f, .12f, .095f, .1f, .085f, .09f), i == 0 ? -30 : 0, i == 0 ? 225 : 270, .07f);
                        h.Skin(c, "antebrazo", sk, C(V(0, -.05f, 0), V(0, -.16f, 0), V(0, -.36f, 0), V(0, -.52f, 0), V(0, -.6f, 0)), F(.09f, .095f, .125f, .13f, .145f, .15f, .125f, .125f, .1f, .1f), i == 0 ? 0 : -90, i == 0 ? 285 : 190, .07f); h.Rod(c, V(0, -.5f, 0), V(0, -.54f, 0), .115f, cop); h.Ball("mano" + i, V(0, -.07f, 0), V(.17f, .17f, .1f), sk); for (int j = -1; j <= 1; j++) h.Ball("dedos" + i, V(j * .05f, -.07f, .0f), V(.06f, .13f, .06f), sk);
                        h.Skin("muslo" + i, "muslo", sk, C(V(0, .07f, 0), V(0, -.06f, 0), V(0, -.2f, 0), V(0, -.36f, 0), V(0, -.46f, 0)), F(.12f, .13f, .165f, .18f, .155f, .17f, .115f, .125f, .1f, .105f), i == 0 ? -20 : 40, i == 0 ? 265 : 340, .08f); h.Skin("tibia" + i, "pata", sk, C(V(0, -.12f, 0), V(0, -.24f, 0), V(0, -.4f, 0), V(0, -.5f, 0)), F(.095f, .1f, .1f, .11f, .085f, .09f, .1f, .11f), i == 0 ? 30 : -60, i == 0 ? 330 : 200, .07f); h.Foot(i, false, sk); h.Form("pie" + i, "aleta", sk, C(V(0, -.075f, .02f), V(0, -.078f, .12f), V(0, -.085f, .22f), V(0, -.088f, .26f)), F(.06f, .025f, .11f, .018f, .15f, .01f, .13f, .004f), 16);
                    }
                    // Boca enorme con dientes de chatarra
                    h.Form("cabeza", "craneo", fe, C(V(0, .1f, -.2f), V(0, .11f, -.15f), V(0, .115f, 0), V(0, .1f, .13f), V(0, .09f, .2f)), F(.08f, .04f, .2f, .075f, .245f, .09f, .2f, .07f, .1f, .03f), 22); h.Skin("cabeza", "techo", sk, C(V(0, .07f, -.26f), V(0, .085f, -.21f), V(0, .1f, -.06f), V(0, .09f, .1f), V(0, .07f, .2f), V(0, .055f, .245f)), F(.1f, .06f, .23f, .12f, .3f, .15f, .275f, .13f, .17f, .085f, .05f, .03f), -14, 194, .02f); h.Form("cabeza", "paladar", hole, C(V(0, .05f, -.2f), V(0, .055f, -.05f), V(0, .055f, .1f), V(0, .055f, .19f)), F(.18f, .02f, .25f, .025f, .22f, .02f, .11f, .012f), 18);
                    h.Skin("mandibula", "bajo", be, C(V(0, .02f, -.16f), V(0, .01f, -.1f), V(0, 0, .04f), V(0, .005f, .2f), V(0, .015f, .29f), V(0, .025f, .33f)), F(.12f, .05f, .24f, .09f, .3f, .11f, .27f, .1f, .16f, .06f, .04f, .02f), 172, 368, .015f); h.Form("mandibula", "suelo", h.red, C(V(0, .0f, -.1f), V(0, -.01f, .05f), V(0, 0, .2f), V(0, .01f, .27f)), F(.18f, .02f, .26f, .03f, .22f, .025f, .1f, .01f), 18); h.Form("mandibula", "lengua", h.red, C(V(0, .02f, -.05f), V(0, .045f, .08f), V(0, .04f, .2f), V(0, .055f, .26f)), F(.08f, .02f, .09f, .025f, .07f, .018f, .02f, .008f), 14); h.Rod("mandibula", V(-.27f, .02f, 0), V(.27f, .02f, 0), .022f, dk); for (int s = -1; s <= 1; s += 2) h.Rod("mandibula", V(s * .27f, .02f, 0), V(s * .3f, .02f, 0), .045f, cop);
                    for (int i = 0; i < 17; i++) { float a = (i - 8) * .185f; h.Tooth("cabeza", V(Mathf.Sin(a) * .265f, .03f, -.03f + Mathf.Cos(a) * .24f), V(180 + i % 3 * 5, a * 57, i % 2 * 7), .024f, .055f + i % 3 * .014f, i % 5 == 0 ? br : fe); if (i > 0) h.Tooth("mandibula", V(Mathf.Sin(a - .09f) * .258f, .045f, .05f + Mathf.Cos(a - .09f) * .23f), V(i % 3 * 5, a * 57, i % 2 * -7), .023f, .05f + i % 2 * .018f, fe); }
                    for (int s = -1; s <= 1; s += 2) { h.Form("cabeza", "ojera" + s, sk, C(V(s * .15f, .14f, .0f), V(s * .155f, .2f, .02f), V(s * .16f, .27f, .02f), V(s * .16f, .295f, .02f)), F(.1f, .1f, .092f, .092f, .06f, .065f, .02f, .02f), 16); Socket(s * .155f, .21f, .105f, .055f, cop); Eye(s * .155f, .21f, .105f, .1f, S.eye, s < 0 ? 3 : 1.2f, true); } h.Skin("cabeza", "parpado", sk, C(V(.155f, .222f, .066f), V(.155f, .245f, .063f), V(.155f, .27f, .05f), V(.155f, .29f, .04f)), F(.085f, .085f, .077f, .077f, .06f, .06f, .02f, .02f), 195, 345, .012f);
                    for (int i = 0; i < 14; i++) { float a = i * 2.4f, q = Mathf.Sqrt(i / 14f) * .2f; h.Ball("cabeza", V(Mathf.Sin(a) * q, .235f - q * q * 2.2f, -.08f + Mathf.Cos(a) * q * .8f), V(.05f, .03f, .05f), i % 3 == 0 ? be : sk); } break;
                }
            }
            return kits[id] = h.Done();
        }

        // ---------- Uno por asesino ----------
        public string id; protected Fighter me; Kit K; Spec S; readonly Dictionary<string, Transform> B = new Dictionary<string, Transform>(); class Live { public Transform outer, inner, a, b; public Rod2 d; } readonly List<Live> rods = new List<Live>(); class LiveEye { public Renderer r; public Material on, off; } readonly List<LiveEye> eyes = new List<LiveEye>(); Light glow;
        Transform pelvis, waist, chest, neck, head, jaw; readonly Transform[] sh = new Transform[2], el = new Transform[2], ha = new Transform[2], fi = new Transform[2], th = new Transform[2], kn = new Transform[2], fo = new Transform[2];
        public Transform Bone(string n) => B[n]; public IEnumerable<KeyValuePair<string, Transform>> Bones => B; public virtual Transform Head => head; public virtual Vector3 Palm => ha[0].position;

        public static Robot Make(Fighter f, Transform body, string id)
        {
            if (id == Boiler.Id) return Boiler.Build(f, body); var o = new GameObject("robot"); o.transform.SetParent(body, false); var r = o.AddComponent<Robot>(); r.me = f; r.id = id; r.K = Get(id); r.S = r.K.s; r.Setup(); return r;
        }
        void Setup()
        {
            Transform J(string n, Transform p, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = at; B[n] = t; return t; }
            pelvis = J("pelvis", transform, V(0, S.hipY, 0)); waist = J("cintura", pelvis, V(0, .13f, -.02f)); chest = J("pecho", waist, V(0, .3f, .02f)); neck = J("cuello", chest, V(0, .5f, .0f)); head = J("cabeza", neck, K.headAt); jaw = J("mandibula", head, K.jawAt);
            for (int i = 0; i < 2; i++) { float o = i == 0 ? -1 : 1; sh[i] = J("hombro" + i, chest, V(o * S.shX, .4f, 0)); el[i] = J("codo" + i, sh[i], V(0, -S.upper, 0)); ha[i] = J("mano" + i, el[i], V(0, -S.fore, 0)); fi[i] = J("dedos" + i, ha[i], V(0, -.13f, 0)); th[i] = J("muslo" + i, pelvis, V(o * S.hipX, 0, 0)); kn[i] = J("tibia" + i, th[i], V(0, -S.thigh, 0)); fo[i] = J("pie" + i, kn[i], V(0, -S.shin, 0)); }
            foreach (var p in K.parts) Geo.Make("chapa", p.mesh, p.mat, B[p.bone], Vector3.zero, Vector3.zero, Vector3.one);
            var fe = Mt("acero", 0xC9C8C2, 2); var dk = Mt("acero", 0x45443F, 1.7f, .8f, 1); foreach (var d in K.rods) rods.Add(new Live { d = d, a = B[d.a], b = B[d.b], outer = Geo.Make("piston", Geo.Tube(), dk, transform, Vector3.zero, Vector3.zero, Vector3.one).transform, inner = Geo.Make("vastago", Geo.Tube(), fe, transform, Vector3.zero, Vector3.zero, Vector3.one).transform });
            var off = Mats.Solid(Pal.C(0x0B0A0A)); foreach (var e in K.eyes)
            {
                void Eb(Vector3 at, Vector3 s, Material on) { var g = Geo.Make("ojo", Geo.Sphere(), on, head, at, Vector3.zero, s, false); eyes.Add(new LiveEye { r = g.GetComponent<Renderer>(), on = on, off = off }); }
                Eb(e.at + V(0, 0, -.012f), Vector3.one * e.w, Mats.Solid(e.c * .55f, 0, e.k * .16f)); Eb(e.at + V(0, 0, e.w * .17f), V(e.w * .56f, e.w * .56f, e.w * .4f), Mats.Solid(e.c, 0, e.k * .42f)); var pu = Geo.Make("pupila", Geo.Sphere(), off, head, e.at + V(0, 0, e.w * .33f), Vector3.zero, e.slit ? V(e.w * .42f, e.w * .1f, e.w * .1f) : V(e.w * .2f, e.w * .2f, e.w * .1f), false);
            }
            glow = new GameObject("brillo").AddComponent<Light>(); glow.transform.SetParent(head, false); glow.transform.localPosition = V(0, .14f, .34f); glow.type = LightType.Point; glow.range = 2.8f; glow.intensity = .7f; glow.color = S.eye; glow.shadows = LightShadows.None;
        }
        public Renderer[] Pieces(Transform bone) { var l = new List<Renderer>(); foreach (Transform c in bone) { var r = c.GetComponent<MeshRenderer>(); if (r) l.Add(r); } return l.ToArray(); }

        /// Antebrazo y garras para la vista en primera persona. El origen es la muñeca y +Z va hacia los dedos.
        public static void Arm(string id, int side, Transform t, int layer, float curl)
        {
            var k = Get(id); void Put(string b, Vector3 at, Quaternion q) { var o = new GameObject(b).transform; o.SetParent(t, false); o.localPosition = at; o.localRotation = q; foreach (var p in k.parts) if (p.bone == b) Geo.Make("chapa", p.mesh, p.mat, o, Vector3.zero, Vector3.zero, Vector3.one, false); Geo.SetLayer(o, layer); }
            var r = Quaternion.Euler(-90, 0, 0); Put("codo" + side, V(0, 0, -k.s.fore), r); Put("mano" + side, Vector3.zero, r); Put("dedos" + side, V(0, 0, .13f), r * Quaternion.Euler(curl, 0, 0));
        }

        // ---------- Movimiento ----------
        float phase, prone, low, run, atkT = 9, atkLen = .5f, land, airT, twT = 2, twK, twA, twB, jawK, charge, slump, talk; int side = 1; bool first = true, dark, air; readonly float[] was = new float[4]; Vector3 off, moveDir = Vector3.forward; Quaternion rot = Quaternion.identity, headRot = Quaternion.identity; readonly Vector3[] hand = new Vector3[2];

        public virtual void Snap() { first = true; atkT = 9; charge = prone = low = run = slump = land = 0; }
        public virtual void Fire(WeaponDef d) { atkLen = Mathf.Clamp(60 / d.rpm * .92f, .34f, .8f); atkT = .14f; side = -side; if (!me.plain) Sfx.At("servo", chest.position, .35f, me); }
        public virtual void Scream() { talk = 1; }

        static void Two(Transform up, Transform lo, Vector3 goal, float A, float Bl, Vector3 pole, Vector3 front)
        {
            Vector3 d = goal - up.position; float l = Mathf.Clamp(d.magnitude, Mathf.Abs(A - Bl) + .03f, A + Bl - .004f); d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.down; float c = Mathf.Clamp((A * A + l * l - Bl * Bl) / (2 * A * l), -1, 1); Vector3 n = Vector3.ProjectOnPlane(pole, d).normalized, e = up.position + (d * c + n * Mathf.Sqrt(1 - c * c)) * A, w = up.position + d * l;
            Quaternion Down(Vector3 dir) { Vector3 f = Vector3.ProjectOnPlane(front, dir); if (f.sqrMagnitude < 1e-4f) f = Vector3.ProjectOnPlane(Vector3.up, dir); return Quaternion.LookRotation(f, -dir); }
            up.rotation = Down((e - up.position).normalized); lo.rotation = Down((w - e).normalized);
        }

        /// Lo llama el luchador cada fotograma.
        public virtual void Step(float dt)
        {
            var m = me.motor; Vector3 pos = me.transform.position; bool ceil = m.ceil, climb = m.act >= Act.Climb && m.act <= Act.Vault && m.wallN.sqrMagnitude > .1f; float sm(float k) => first ? 1 : 1 - Mathf.Exp(-k * dt); var yaw = Quaternion.Euler(0, me.yaw, 0);
            // ---- plano por el que anda: suelo, pared o techo
            Quaternion want = yaw; Vector3 at = Vector3.zero; if (ceil) { want = yaw * Quaternion.Euler(0, 0, 180); at = Vector3.up * (Motor.Low + .06f); } else if (climb) { Vector3 wn = new Vector3(m.wallN.x, 0, m.wallN.z).normalized; want = Quaternion.LookRotation(Vector3.up, wn); at = -wn * .42f + Vector3.up * .75f; }
            rot = Quaternion.Slerp(rot, want, sm(ceil || climb ? 9 : 13)); off = Vector3.Lerp(off, at, sm(13)); transform.SetPositionAndRotation(pos + off, rot); transform.localScale = Vector3.one; bool onAll = ceil || climb; prone = first ? (onAll ? 1 : 0) : Mathf.MoveTowards(prone, onAll ? 1 : 0, dt * 5); float P = Mathf.SmoothStep(0, 1, prone);
            Vector3 lv = Quaternion.Inverse(want) * m.vel; lv.y = 0; float sp = lv.magnitude; bool grounded = m.grounded || onAll; if (sp > .4f) moveDir = Vector3.Slerp(moveDir, lv / sp, sm(12)); run = Mathf.Lerp(run, grounded ? Mathf.Clamp01(sp / 9) : 0, sm(8)); float walk = Mathf.Clamp01(sp / 1.6f);
            if (!grounded) { airT += dt; air = true; } else { if (air && airT > .25f) { land = Mathf.Min(1, airT); if (!me.plain && !me.Quiet) { Sfx.At("paso_m", pos, .9f, me); } } air = false; airT = 0; } land = Mathf.MoveTowards(land, 0, dt * 3); float fly = Mathf.Clamp01(airT * 6);
            // ---- altura: se encoge bajo techos bajos y al agacharse
            float clear = onAll ? 9 : Physics.Raycast(pos + Vector3.up * .9f, Vector3.up, out var hc, 2.4f, Lay.WorldMask) ? .9f + hc.distance : 9; float ahead = 9; if (!onAll && sp > 1 && Physics.Raycast(pos + yaw * moveDir * .8f + Vector3.up * .9f, Vector3.up, out var ha2, 2.4f, Lay.WorldMask)) ahead = .9f + ha2.distance;
            float goLow = Mathf.Max(!ceil && m.cc.height < 1.5f ? 1 : 0, Mathf.InverseLerp(S.tall + .08f, 1.75f, Mathf.Min(clear, ahead))); low = Mathf.Lerp(low, goLow, sm(10)); charge = Mathf.MoveTowards(charge, m.chargeT > 0 ? 1 : 0, dt * 6); slump = Mathf.MoveTowards(slump, me.stun > 0 ? 1 : 0, dt * 5);
            // ---- tirones de maquina vieja
            twT -= dt; if (twT <= 0) { twT = twK > 0 ? Random.Range(1.4f, 4.2f) : Random.Range(.07f, .22f); twK = twK > 0 ? 0 : 1; twA = Random.Range(-30f, 30f); twB = Random.Range(-28f, 28f); if (twK > 0 && !me.plain && !me.Quiet && Random.value < .5f) Sfx.At("servo", head.position, .14f, me); }
            float t = Time.time + me.id * 3.1f, tick = Mathf.Floor(t * 12) / 12, jit = (Mathf.PerlinNoise(tick * 7, 3) - .5f) * 4; atkT += dt / atkLen; bool hit = atkT < 1;
            // ---- zancada
            float L = Mathf.Lerp(1.25f, 3.5f, run) * (S.thigh + S.shin) / 1.2f * Mathf.Lerp(1, .62f, P), duty = Mathf.Lerp(.64f, .38f, run); duty = Mathf.Lerp(duty, .6f, P); if (grounded) phase += sp / L * dt; float half = L * duty / 2;
            Vector3 Gait(float ph, int id, out float lift)
            {
                float p = Mathf.Repeat(phase + ph, 1), s; lift = 0; if (p < duty) s = Mathf.Lerp(half, -half, p / duty); else { float k = (p - duty) / (1 - duty); s = Mathf.Lerp(-half, half, Mathf.SmoothStep(0, 1, k)); lift = Mathf.Sin(k * Mathf.PI); }
                if (grounded && walk > .5f && was[id] > duty && p < duty && !me.plain && !me.Quiet && (id < 2 || P > .5f)) Sfx.At(P > .5f ? "garra_m" : "paso_m", transform.TransformPoint(0, 0, 0), P > .5f ? .35f : Mathf.Lerp(.35f, .75f, run), me); was[id] = p; return moveDir * s;
            }
            float cy = Mathf.Cos(phase * Mathf.PI * 4), sy = Mathf.Sin(phase * Mathf.PI * 2);
            // ---- pelvis y torso
            float py = S.hipY * Mathf.Lerp(.97f, .9f, run); py = Mathf.Lerp(py, S.hipY * .56f, low) - land * .22f - slump * .16f - charge * .16f + cy * .035f * walk * (1 - P) + Mathf.Sin(t * 1.5f) * .008f; py = Mathf.Lerp(py, .5f + cy * .02f * walk, P); float lean = S.hunch * .5f + run * 13 + low * 26 + charge * 26 + slump * 16; pelvis.localPosition = V(0, py, Mathf.Lerp(-.06f - low * .22f - run * .05f, -.45f, P)); pelvis.localRotation = Quaternion.Euler(Mathf.Lerp(lean, 82, P), sy * 7 * walk, Mathf.Lerp(-sy * 4 * walk, sy * 9 * walk, P));
            float strike = hit ? Mathf.Sin(Mathf.Clamp01(atkT) * Mathf.PI) : 0, wind = hit && atkT < .32f ? 1 - atkT / .32f : 0, swing = hit ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, .58f, atkT)) * (1 - Mathf.InverseLerp(.72f, 1, atkT)) : 0; float tw = S.slam ? 0 : side * (wind * 30 - swing * 42);
            waist.localRotation = Quaternion.Euler(Mathf.Lerp(S.hunch * .7f + run * 9 + low * 22 + charge * 14 + strike * 13 + slump * 18, -14, P) + (S.slam ? -wind * 26 + swing * 20 : 0), tw * .5f - sy * 8 * walk, 0); chest.localRotation = Quaternion.Euler(Mathf.Lerp(S.hunch * .5f + run * 5 + low * 12 + strike * 9 + slump * 14, -12, P) + jit * .3f, tw * .6f - sy * 9 * walk, sy * 3 * walk);
            // ---- cabeza: siempre busca donde mira
            Vector3 look = Quaternion.Euler(me.pitch + slump * 50, me.yaw, 0) * Vector3.forward; var hq = Quaternion.LookRotation(climb ? Vector3.Slerp(look, Vector3.up, .5f) : look, ceil ? Vector3.Slerp(transform.up, transform.right, .2f) : climb ? transform.up : Vector3.up) * Quaternion.Euler(jit + charge * 28, twK * twB * .6f + jit, twK * twA + jit + slump * Mathf.Sin(t * 21) * 16); headRot = Quaternion.Slerp(headRot, hq, sm(15)); neck.rotation = Quaternion.Slerp(chest.rotation, headRot, .45f); head.rotation = headRot;
            float near = 0; if (me.Role == 1) foreach (var f in Game.I.fighters) if (f.alive && f.Role == 2 && (f.transform.position - pos).sqrMagnitude < 30) near = 1; talk = Mathf.MoveTowards(talk, 0, dt * .9f); jawK = Mathf.Lerp(jawK, Mathf.Clamp01(Mathf.Max(strike * 1.4f, Mathf.Max(talk * (.8f + .2f * Mathf.Sin(t * 40)), me.Dark ? 0 : near * (.35f + .3f * Mathf.Sin(t * 12)))) + charge * .5f), sm(18)); jaw.localRotation = Quaternion.Euler(2 + jawK * 34, 0, 0);
            // ---- piernas
            Vector3 fw = rot * Vector3.forward, upw = rot * Vector3.up;
            for (int i = 0; i < 2; i++)
            {
                float o = i == 0 ? -1 : 1; Vector3 g = Gait(i * .5f, i, out float lift); float x = o * (S.hipX + .05f + P * .24f); Vector3 idle = V(x, .1f, (i == 0 ? .1f : -.12f) - P * .55f), go = V(x, .1f, -.03f - P * .55f) + g + Vector3.up * (lift * Mathf.Lerp(.16f, .34f, run) * Mathf.Lerp(1, .5f, P)); Vector3 f = Vector3.Lerp(idle, go, walk); if (fly > 0 && !onAll) f = Vector3.Lerp(f, V(x, py - (S.thigh + S.shin) * (i == 0 ? .74f : .88f), i == 0 ? .28f : -.22f), fly);
                Vector3 goal = transform.TransformPoint(f), kp = S.birdLeg && P < .5f ? -fw + upw * .1f : fw + upw * P * 1.2f + rot * Vector3.right * (o * (P * 1.5f + .12f)); Two(th[i], kn[i], goal, S.thigh, S.shin, kp, fw); float toe = lift * walk * Mathf.Lerp(28, 50, run) + fly * 34; fo[i].rotation = rot * Quaternion.Euler(toe, o * 9, 0);
            }
            // ---- brazos
            float shy = transform.InverseTransformPoint(chest.TransformPoint(0, .4f, 0)).y, chz = transform.InverseTransformPoint(chest.position).z;
            for (int i = 0; i < 2; i++)
            {
                float o = i == 0 ? -1 : 1; Vector3 g = Gait(.5f + i * .5f, 2 + i, out float lift); float s = Mathf.Sin((phase + i * .5f) * Mathf.PI * 2), sw = Mathf.Sin(t * .9f + i * 2) * .03f; bool mine = S.slam || (side > 0) == (i == 1);
                Vector3 idle = V(o * (S.shX + .16f), py - .22f + sw, .16f + S.hunch * .012f + sw), rn = V(o * (S.shX + .1f), py + .16f + s * .14f, .42f + s * .34f), h = Vector3.Lerp(idle, rn, run); if (low > .1f) h = Vector3.Lerp(h, V(o * (S.shX + .12f), py + .05f, .62f), low); if (fly > 0) h = Vector3.Lerp(h, V(o * .62f, shy + .3f, .5f), fly * (m.pounce ? 1 : .55f)); h = Vector3.Lerp(h, V(o * .6f, py + .22f, -.42f), charge); h = Vector3.Lerp(h, V(o * (S.shX + .1f), py - .42f, .22f), slump);
                if (P > 0) { Vector3 pg = V(o * (S.shX + .24f), .05f, chz + .42f) + (g + Vector3.up * lift * .2f) * walk; h = Vector3.Lerp(h, pg, P); }
                float rate = 16; if (hit && mine)
                {
                    rate = 42; Vector3 up1 = V(o * (S.slam ? .34f : .78f), shy + (S.slam ? .72f : .5f), S.slam ? .1f : -.02f), dn = V(o * (S.slam ? .16f : -.3f), S.slam ? py - .35f : py + .12f, S.slam ? .85f : .8f), mid = V(o * .45f, shy + .1f, 1.05f); if (P > .5f) { up1 = V(o * .5f, .5f, chz + .2f); mid = V(o * .3f, .95f, chz + .8f); dn = V(-o * .1f, 1, chz + .45f); }
                    float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, .6f, atkT)); Vector3 arc = Vector3.Lerp(Vector3.Lerp(up1, mid, k), Vector3.Lerp(mid, dn, k), k); h = Vector3.Lerp(h, arc, Mathf.Min(1, atkT / .12f) * (1 - Mathf.InverseLerp(.74f, 1, atkT)));
                }
                if (first) hand[i] = h; else hand[i] = Vector3.Lerp(hand[i], h, sm(P > .8f && !hit ? 60 : rate)); Vector3 pole = rot * V(o * .75f, P > .5f ? 1.3f : -.35f, P > .5f ? -.2f : -1); Two(sh[i], el[i], transform.TransformPoint(hand[i]), S.upper, S.fore, pole, -pole + rot * V(0, 0, .3f));
                float curl = hit && mine ? Mathf.Lerp(-14, 42, swing) : 22 + sw * 200 + twK * 8 - near * 14; var hr = el[i].rotation * Quaternion.Euler(12 + strike * (mine ? 14 : 0), 0, 0); if (P > 0) { hr = Quaternion.Slerp(hr, Quaternion.LookRotation(upw, -(fw + rot * Vector3.right * o * .3f)), P * (hit && mine ? .2f : 1)); curl = Mathf.Lerp(curl, 26, P); } ha[i].rotation = hr; fi[i].localRotation = Quaternion.Euler(curl, 0, 0);
            }
            // ---- pistones: cada uno sigue a sus dos articulaciones
            foreach (var r in rods) { Vector3 a = r.a.TransformPoint(r.d.pa), b = r.b.TransformPoint(r.d.pb), d = b - a; float l = Mathf.Max(.02f, d.magnitude); var q = Quaternion.LookRotation(d); float hl = l * .56f; r.outer.SetPositionAndRotation(a + d / l * hl / 2, q); r.outer.localScale = V(r.d.r * 2, r.d.r * 2, hl); r.inner.SetPositionAndRotation(b - d / l * (l * .7f) / 2, q); r.inner.localScale = V(r.d.r * 1.15f, r.d.r * 1.15f, l * .7f); }
            // ---- ojos
            bool dim = me.Dark || slump > .5f && Mathf.PerlinNoise(t * 14, 2) > .4f; if (dim != dark) { dark = dim; foreach (var e in eyes) e.r.sharedMaterial = dark ? e.off : e.on; } glow.enabled = !dark && !me.FirstPerson; glow.intensity = Mathf.PerlinNoise(tick * 5, 9) > .3f ? .75f : .15f; if (slump > .5f && Random.value < dt * 7) Fx.I.Sparks(head.position + Random.insideUnitSphere * .2f, Pal.Gold, 4); first = false;
        }
    }
}