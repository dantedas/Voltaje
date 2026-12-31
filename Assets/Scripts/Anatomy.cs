using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Modelos organicos propios: cuerpo humano vestido, esqueleto, musculo y organos. Todo son mallas generadas.
    public static partial class Anatomy
    {
        public static readonly Color Ink = Pal.C(0x23282B), BoneC = Pal.C(0xE6D7B4), FleshC = Pal.C(0xA3222A), BloodC = Pal.C(0x7A0810), DarkC = Pal.C(0x3D0408), FatC = Pal.C(0xD9A85C);
        public const float UpperLen = .3f, LowerLen = .28f;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Shader shader;

        // ---------- Materiales ----------
        public static Material Fin(Color c, float metal, float smooth, float wear, float brush = 0, float fiber = 0)
        {
            string k = "fin" + ColorUtility.ToHtmlStringRGB(c) + metal + "_" + smooth + "_" + wear + "_" + brush + "_" + fiber;
            if (mats.TryGetValue(k, out var m)) return m;
            if (!shader) shader = Resources.Load<Shader>("Organic");
            m = new Material(shader) { color = c }; m.SetFloat("_Metal", metal); m.SetFloat("_Smooth", smooth); m.SetFloat("_Wear", wear); m.SetFloat("_Brush", brush); m.SetFloat("_Fiber", fiber);
            return mats[k] = m;
        }
        /// Acabado de skin. part 1 = tono oscuro para la segunda pieza.
        public static Material Skin(Skins.Skin s, int part, float fiber = 0)
        {
            string k = "skin" + s.name + part + fiber; if (mats.TryGetValue(k, out var m)) return m;
            float d = part == 1 ? .55f : 1; m = new Material(Fin(s.a, s.metal, s.smooth, .5f)) { color = s.a * d };
            m.SetColor("_ColorB", s.b * (s.glow > 0 ? 1 : d)); m.SetColor("_ColorC", s.c * d); m.SetFloat("_Patron", s.pattern); m.SetFloat("_Glow", s.glow); m.SetFloat("_Fiber", fiber);
            return mats[k] = m;
        }
        /// Tela del traje: si el color pertenece a una skin de luchador usa su dibujo.
        static Skins.Skin worn; public static void Wear(int suit) => worn = suit > 0 ? Skins.Suit(suit) : null;
        public static Material Cloth(Color c) => worn != null ? Skin(worn, 0, .35f) : Fin(c, 0, .16f, .05f, 0, 1);
        /// Ropa de superviviente que lleva puesta, o null.
        public static Skins.Skin Kit => worn != null && worn.kit != "" ? worn : null;
        public static Material Rag(Color c, float smooth = .1f) { string k = "trapo" + ColorUtility.ToHtmlStringRGB(c) + smooth; if (mats.TryGetValue(k, out var m)) return m; m = new Material(Fin(c, 0, smooth, 0, 0, .35f)); m.SetFloat("_Patron", c.grayscale > .78f ? 0 : 9); return mats[k] = m; }
        public static Material Legs(Color suit) => Kit != null ? Rag(Kit.pants) : Cloth(Pants(suit));
        public static Material Gear(Color c) => Fin(c, 0, .42f, .45f);
        public static Material Metal(Color c) => Fin(c, .85f, .6f, .6f, 1);
        static Material Raw(string k, string tex, Color c, Color fat, float scale, float wet, float vein, float fatK, float blood, float lump)
        {
            k += ColorUtility.ToHtmlStringRGB(c); if (mats.TryGetValue(k, out var m)) return m;
            m = new Material(Resources.Load<Shader>("Humedo")) { color = c }; m.SetTexture("_Mask", Resources.Load<Texture2D>("Gore/hd_" + tex)); m.SetTexture("_Nor", Resources.Load<Texture2D>("Gore/hd_" + tex + "_n"));
            m.SetColor("_Fat", fat); m.SetFloat("_Scale", scale); m.SetFloat("_Wet", wet); m.SetFloat("_Bump", 1); m.SetFloat("_Vein", vein); m.SetFloat("_FatK", fatK); m.SetFloat("_Blood", blood); m.SetFloat("_Lump", lump);
            return mats[k] = m;
        }
        public static Material Wet(Color c) => Raw("viscera", "viscera", c, Pal.C(0xC9A878), 4.2f, .9f, .75f, .45f, .6f, .002f);
        public static Material Gut => Raw("tripa", "viscera", Pal.C(0xA8685A), Pal.C(0xD0B088), 4.2f, .9f, .8f, .55f, .5f, 0);
        public static Material Muscle => Raw("musculo", "musculo", Pal.C(0x761A18), Pal.C(0xC9A878), 3.1f, .82f, .6f, .85f, .7f, .003f);
        public static Material Bone => Raw("hueso", "hueso", Pal.C(0xCFC0A0), Pal.C(0xA88A58), 3.3f, .48f, .85f, .45f, .45f, .0012f);
        public static Material EyeWet(Color c) => Raw("ojo", "viscera", c, Pal.C(0xC8A888), 13, .97f, .45f, .1f, .12f, 0);
        // ---------- Mallas ----------
        public static Vector3 Cr(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

        /// Tubo de seccion eliptica que sigue una curva. a0..a1 permite cascaras abiertas; inward muestra la cara interior.
        public static Mesh Loft(string key, Vector3[] c, Vector2[] r, int sides = 14, float a0 = 0, float a1 = 360, bool inward = false, float rag = 0)
        {
            if (meshes.TryGetValue(key, out var old) && old) return old;
            const int Sub = 3; int n = c.Length, rows = (n - 1) * Sub + 1; bool closed = a1 - a0 > 359;
            var C = new Vector3[rows]; var R = new Vector2[rows];
            for (int i = 0; i < rows; i++)
            {
                int k = Mathf.Min(i / Sub, n - 2); float t = i / (float)Sub - k;
                int p = Mathf.Max(0, k - 1), q = Mathf.Min(n - 1, k + 2);
                C[i] = Cr(c[p], c[k], c[k + 1], c[q], t); R[i] = Vector2.Max(Vector2.one * .0005f, Cr(r[p], r[k], r[k + 1], r[q], t));
            }
            var v = new List<Vector3>(); var tr = new List<int>(); var rnd = new System.Random(key.GetHashCode());
            Vector3 x = Vector3.right; int W = sides + 1;
            for (int i = 0; i < rows; i++)
            {
                Vector3 t = (C[Mathf.Min(rows - 1, i + 1)] - C[Mathf.Max(0, i - 1)]).normalized;
                if (i == 0 && Mathf.Abs(t.x) > .9f) x = Vector3.forward;
                x = Vector3.ProjectOnPlane(x, t).normalized; Vector3 y = Vector3.Cross(t, x);
                for (int j = 0; j <= sides; j++)
                {
                    float a = Mathf.Lerp(a0, a1, j / (float)sides) * Mathf.Deg2Rad;
                    Vector3 e = x * (Mathf.Cos(a) * R[i].x) + y * (Mathf.Sin(a) * R[i].y);
                    if (rag > 0 && (i == 0 || i == rows - 1 || !closed && (j == 0 || j == sides))) e += (t * (i == 0 ? -1 : 1) + e.normalized * .4f) * ((float)rnd.NextDouble() - .35f) * rag;
                    v.Add(C[i] + e);
                }
            }
            for (int i = 0; i < rows - 1; i++) for (int j = 0; j < sides; j++)
            {
                int a = i * W + j, b = a + 1, d = a + W, f = d + 1;
                if (inward) tr.AddRange(new[] { a, d, b, b, d, f }); else tr.AddRange(new[] { a, b, d, b, f, d });
            }
            var m = new Mesh { name = key };
            m.SetVertices(v); m.SetTriangles(tr, 0); m.RecalculateNormals();
            var nn = m.normals; float vote = 0;
            for (int i = 0; i < rows; i++) for (int j = 0; j <= sides; j++) vote += Vector3.Dot(nn[i * W + j], v[i * W + j] - C[i]);
            if (vote < 0 != inward) { tr.Reverse(); for (int i = 0; i < nn.Length; i++) nn[i] = -nn[i]; }
            if (closed) for (int i = 0; i < rows; i++) nn[i * W] = nn[i * W + sides] = (nn[i * W] + nn[i * W + sides]).normalized;
            var ns = new List<Vector3>(nn);
            if (closed) for (int e = 0; e < 2; e++)
            {
                int row = e == 0 ? 0 : rows - 1, b = v.Count; Vector3 t = (e == 0 ? C[0] - C[1] : C[rows - 1] - C[rows - 2]).normalized;
                v.Add(C[row]); ns.Add(t); for (int j = 0; j <= sides; j++) { v.Add(v[row * W + j]); ns.Add(t); }
                for (int j = 0; j < sides; j++)
                {
                    int p = b + 1 + j; bool ok = Vector3.Dot(Vector3.Cross(v[p] - v[b], v[p + 1] - v[b]), t) > 0;
                    tr.Add(b); tr.Add(ok ? p : p + 1); tr.Add(ok ? p + 1 : p);
                }
            }
            m.SetVertices(v); m.SetNormals(ns); m.SetTriangles(tr, 0); m.RecalculateBounds(); Geo.Tan(m);
            return meshes[key] = m;
        }

        /// Masa irregular (organos, sesos). fold crea surcos.
        public static Mesh Lump(string key, float amp, float freq, float fold)
        {
            if (meshes.TryGetValue(key, out var old) && old) return old;
            var m = Object.Instantiate(Geo.Sphere()); m.name = key; var v = m.vertices; float s = Mathf.Abs(key.GetHashCode() % 97);
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 d = v[i].normalized;
                float k = Mathf.PerlinNoise(d.x * freq + s + 9, d.y * freq + d.z * freq * .7f + 9) - .5f + fold * Mathf.Abs(Mathf.Sin(d.z * 11 + Mathf.Sin(d.y * 9) * 1.5f));
                v[i] = d * (.5f + amp * k);
            }
            m.vertices = v; m.RecalculateNormals(); m.RecalculateBounds(); Geo.Tan(m);
            return meshes[key] = m;
        }

        static Vector3[] Line(Vector3 dir, params float[] t) { var a = new Vector3[t.Length]; for (int i = 0; i < a.Length; i++) a[i] = dir * t[i]; return a; }
        static Vector2[] Rad(params float[] f) { var a = new Vector2[f.Length / 2]; for (int i = 0; i < a.Length; i++) a[i] = new Vector2(f[i * 2], f[i * 2 + 1]); return a; }
        static Vector2[] Round(params float[] f) { var a = new Vector2[f.Length]; for (int i = 0; i < a.Length; i++) a[i] = Vector2.one * f[i]; return a; }

        static GameObject Put(Transform p, Mesh m, Material mat, Vector3 at = default, Vector3 euler = default, string name = "ropa") => Geo.Make(name, m, mat, p, at, euler, Vector3.one);
        static GameObject Blob(Transform p, string key, Vector3 at, Vector3 size, Material mat, Vector3 euler = default, float amp = .16f, float fold = 0) => Geo.Make("organo", Lump(key, amp, 2.2f, fold), mat, p, at, euler, size);
        static void Plate(Transform p, Vector3 at, Vector3 size, Color c, Vector3 euler = default, float emit = 0, float bevel = .014f) => Geo.Make("ropa", Geo.Box(size, bevel), emit > 0 ? Mats.Solid(c, 0, emit) : Gear(c), p, at, euler, Vector3.one);

        // ---------- Cuerpo vestido ----------
        static readonly float[] TY = { -.09f, 0, .08f, .16f, .26f, .36f, .44f, .5f, .545f };
        static Vector2[] TR(float g) => Rad(.13f + g, .1f + g, .172f + g, .122f + g, .166f + g, .118f + g, .148f + g, .106f + g, .168f + g, .118f + g, .196f + g, .128f + g, .192f + g, .118f + g, .125f + g, .088f + g, .062f + g, .06f + g);

        static void Wedge(Transform t, Vector3 at, Vector2 low, Vector2 top, float h, Material m, float bevel = .02f, Vector3 euler = default) => Geo.Make("ropa", Geo.Taper(low, top, h, bevel), m, t, at, euler, Vector3.one);
        static void Block(Transform t, Vector3 at, Vector3 size, Material m, float bevel = .02f, Vector3 euler = default) => Geo.Make("ropa", Geo.Box(size, bevel), m, t, at, euler, Vector3.one);
        static Material Glow(Color c, float k = .25f) => Mats.Solid(c, 0, k);

        /// Pecho: bloque recto. y0 = altura del origen de la pieza respecto a la cintura.
        public static void Torso(Transform t, Color suit, Color tint, float y0)
        {
            Vector3 o = Vector3.down * y0;
            Block(t, o + new Vector3(0, .325f, 0), new Vector3(.56f, .43f, .3f), Cloth(suit), .022f);
            Block(t, o + new Vector3(0, .085f, 0), new Vector3(.5f, .07f, .26f), Gear(Ink), .012f);                                              // junta de la cintura
            if (Kit != null) Outfit(t, new Bounds(o + new Vector3(0, .325f, 0), new Vector3(.56f, .43f, .3f)), tint); else { Bolt(t, o + new Vector3(0, .35f, .153f), tint, 1); Bolt(t, o + new Vector3(0, .35f, -.153f), tint, 1.5f); }
        }

        /// Emblema de la casa: un rayo.
        public static void Bolt(Transform t, Vector3 at, Color tint, float k)
        {
            Block(t, at + new Vector3(.022f, .045f, 0) * k, new Vector3(.034f * k, .11f * k, .012f), Glow(tint), .003f, new Vector3(0, 0, -24)); Block(t, at, new Vector3(.1f * k, .026f * k, .012f), Glow(tint), .003f, new Vector3(0, 0, -14)); Block(t, at + new Vector3(-.022f, -.045f, 0) * k, new Vector3(.034f * k, .11f * k, .012f), Glow(tint), .003f, new Vector3(0, 0, -24));
        }

        /// Prendas del pecho. b: caja de la pieza; se colocan desde el borde de arriba.
        public static void Outfit(Transform t, Bounds b, Color tint)
        {
            Hem(t, b);
            var k = Kit; float Y = b.max.y, F = b.max.z, B = b.min.z, W = b.size.x, D = b.size.z; void P(float x, float dy, float z, float sx, float sy, float sz, Material m, float roll = 0, float bevel = .006f) => Block(t, new Vector3(x, Y + dy, z), new Vector3(sx, sy, sz), m, bevel, new Vector3(0, 0, roll));
            Material main = Rag(k.a, k.smooth), dark = Rag(k.b), light = Rag(k.c), steel = Metal(Pal.C(0x6E7276));
            switch (k.kit)
            {
                case "rey":
                {
                    // Traje de gala: camisa blanca, corbatin, chaleco, solapas de raso, chaqueta con cola y reloj de cadena
                    var coat = Fin(Pal.C(0x17181C), 0, .22f, 0, 0, .5f); var satin = Fin(Pal.C(0x22242A), 0, .7f, 0); var white = Fin(Pal.C(0xF2F0EA), 0, .2f, 0, 0, .3f); var vest = Fin(Pal.C(0x6E1424), 0, .5f, 0, 0, .3f); var gold = Fin(Pal.C(0xD9A93C), 1, .8f, .1f); var bow = Fin(Pal.C(0x0F1013), 0, .75f, 0);
                    P(0, -.13f, F + .001f, .2f, .27f, .012f, white, 0, .003f); P(0, -.325f, F + .002f, .23f, .19f, .014f, vest, 0, .004f); for (int s = -1; s <= 1; s += 2) { P(s * .05f, -.245f, F + .004f, .12f, .05f, .012f, vest, s * 34, .003f); P(s * .045f, -.425f, F + .003f, .11f, .045f, .013f, vest, s * -20, .003f); }
                    for (int i = 0; i < 3; i++) P(0, -.1f - i * .055f, F + .009f, .014f, .014f, .008f, Fin(Pal.C(0x101114), 0, .8f, 0), 0, .004f); for (int i = 0; i < 3; i++) P(0, -.285f - i * .05f, F + .012f, .02f, .02f, .009f, gold, 0, .006f);
                    // Cuello y corbatin
                    for (int s = -1; s <= 1; s += 2) { P(s * .05f, -.012f, F - .004f, .085f, .05f, .03f, white, s * -20, .005f); Block(t, new Vector3(s * .052f, Y - .047f, F + .024f), new Vector3(.075f, .066f, .028f), bow, .012f, new Vector3(0, s * -14, s * 7)); Block(t, new Vector3(s * .083f, Y - .047f, F + .02f), new Vector3(.028f, .088f, .026f), bow, .01f, new Vector3(0, s * -14, 0)); } P(0, -.047f, F + .032f, .032f, .04f, .026f, bow, 0, .01f);
                    // Solapas, frente abierto, pañuelo y flor
                    for (int s = -1; s <= 1; s += 2) { P(s * .125f, -.15f, F + .008f, .06f, .3f, .022f, satin, s * -13, .006f); P(s * .158f, -.075f, F + .009f, .08f, .045f, .022f, satin, s * 26, .005f); P(s * .185f, -.24f, F + .001f, .15f, .46f, .016f, coat, 0, .006f); P(s * .17f, -.35f, F + .01f, .09f, .022f, .012f, satin, 0, .004f); }
                    P(-.2f, -.165f, F + .013f, .075f, .012f, .01f, satin); P(-.21f, -.148f, F + .012f, .03f, .036f, .01f, white, 30, .002f); P(-.187f, -.146f, F + .012f, .03f, .036f, .01f, white, -24, .002f); for (int i = 0; i < 5; i++) { float a = i * 1.257f; Geo.Make("ropa", Geo.Sphere(), Fin(Pal.C(0xB3182C), 0, .35f, 0), t, new Vector3(.152f + Mathf.Cos(a) * .014f, Y - .1f + Mathf.Sin(a) * .014f, F + .026f), Vector3.zero, new Vector3(.024f, .024f, .016f)); }
                    // Cadena del reloj
                    for (int i = 0; i < 9; i++) { float q = i / 8f; Geo.Make("ropa", Geo.Sphere(), gold, t, new Vector3(Mathf.Lerp(0, .105f, q), Y - .335f - Mathf.Sin(q * Mathf.PI) * .032f, F + .017f), Vector3.zero, new Vector3(.012f, .009f, .007f)); } Geo.Make("ropa", Geo.Tube(), gold, t, new Vector3(.108f, Y - .35f, F + .019f), Vector3.zero, new Vector3(.042f, .042f, .012f));
                    // Hombros, espalda y cola partida
                    for (int s = -1; s <= 1; s += 2) { P(s * W * .4f, .002f, 0, W * .22f, .018f, D * .96f, coat, s * -4, .007f); Tela.Add(t, coat, new Vector3(0, Y - .37f, 0), new Vector3(0, Y - 1.0f, -.05f), new Vector2(W / 2 + .012f, D / 2 + .014f), new Vector2(W / 2 - .02f, D / 2 + .045f), .26f, .8f, s < 0 ? 186 : 273, s < 0 ? 267 : 354, .8f); Block(t, new Vector3(s * .075f, Y - .37f, B - .008f), new Vector3(.024f, .024f, .012f), gold, .007f); } P(0, -.37f, B - .002f, W * .94f, .03f, .012f, satin, 0, .004f); P(0, -.02f, B - .004f, .24f, .05f, .02f, satin, 0, .006f); break;
                }
                case "y2k":
                {
                    // Estilo Y2K: polera blanca ancha con parche redondo y collar de cordon con colgante de madera
                    var navy = Rag(Pal.C(0x1D2433), .2f); var cord = Rag(Pal.C(0x141416), .2f); var wood = Fin(Pal.C(0x5A2E22), 0, .5f, .2f); P(0, -.012f, F - .03f, .22f, .035f, .07f, light, 0, .012f);
                    void Dot(float x, float y, float r, float z, Material mt) => Geo.Make("ropa", Geo.Tube(), mt, t, new Vector3(x, Y - y, F + z), Vector3.zero, new Vector3(r, r, .012f)); Dot(.15f, .15f, .13f, .002f, navy); Dot(.15f, .15f, .108f, .005f, light); Dot(.15f, .15f, .098f, .008f, navy); foreach (int g in new[] { -1, 1 }) P(.15f + g * .012f, -.15f - g * .016f, F + .016f, .014f, .044f, .008f, light, -24, .002f);
                    Vector3 last = Vector3.zero; for (int i = 0; i <= 16; i++) { float q = i / 16f * Mathf.PI; var at = new Vector3(Mathf.Cos(q) * .115f, Y + .005f - Mathf.Pow(Mathf.Sin(q), .7f) * .33f, F + .022f); if (i > 0) { var dv = at - last; Geo.Make("ropa", Geo.Tube(), cord, t, (at + last) / 2, Quaternion.LookRotation(dv).eulerAngles, new Vector3(.009f, .009f, dv.magnitude + .004f)); } last = at; }
                    float[] bead = { 0, .026f, .026f, .036f, .06f, .03f, .09f, .042f }; for (int i = 0; i < 4; i++) Geo.Make("ropa", Geo.Sphere(), wood, t, new Vector3(0, Y - .335f - bead[i * 2], F + .03f), Vector3.zero, new Vector3(bead[i * 2 + 1], .036f, bead[i * 2 + 1])); break;
                }
                case "polera":
                    P(0, -.012f, F - .03f, .2f, .035f, .07f, light, 0, .012f); P(.14f, -.15f, F, .1f, .1f, .01f, light); break;
                case "franjas":
                    for (int i = 0; i < 3; i++) { P(0, -.1f - i * .12f, F - .001f, W + .004f, .05f, .008f, light, 0, .002f); P(0, -.1f - i * .12f, B + .001f, W + .004f, .05f, .008f, light, 0, .002f); for (int s = -1; s <= 1; s += 2) P(s * (W / 2 - .001f), -.1f - i * .12f, 0, .008f, .05f, D + .004f, light, 0, .002f); } P(0, -.012f, F - .03f, .2f, .035f, .07f, dark, 0, .012f); break;
                case "juguete":
                    { int[] tc = { 0xC8322B, 0xE8BC34, 0x2C6BC0, 0x3B9A48 }; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { var mt = Gear(Pal.C(tc[(i + j) % 4])); P((i - 1.5f) * W * .235f, -.07f - j * .115f, F + .002f, W * .225f, .108f, .03f, mt, 0, .008f); Geo.Make("ropa", Geo.Tube(), mt, t, new Vector3((i - 1.5f) * W * .235f, Y - .07f - j * .115f, F + .024f), Vector3.zero, new Vector3(.06f, .06f, .025f)); P((i - 1.5f) * W * .235f, -.07f - j * .115f, B - .002f, W * .225f, .108f, .03f, mt, 0, .008f); } P(0, -.24f, B - .07f, .05f, .05f, .12f, steel); Geo.Make("ropa", Geo.Tube(), steel, t, new Vector3(0, Y - .24f, B - .13f), new Vector3(0, 90, 0), new Vector3(.12f, .12f, .02f)); break; }
                case "cuero":
                    P(0, -.1f, F, .15f, .2f, .012f, light); P(0, -.31f, F, .012f, .24f, .014f, steel); for (int s = -1; s <= 1; s += 2) { P(s * .1f, -.11f, F + .006f, .075f, .2f, .018f, dark, s * -17); P(s * W * .32f, -.005f, 0, .13f, .022f, D * .7f, dark); P(s * .15f, -.34f, F, .1f, .012f, .012f, steel, s * 24); } P(0, .012f, B + .05f, .3f, .05f, .07f, dark, 0, .015f); break;
                case "capucha":
                    P(0, -.03f, B - .02f, .34f, .2f, .1f, main, 0, .04f); P(0, .012f, F - .05f, .26f, .05f, .08f, main, 0, .02f); for (int s = -1; s <= 1; s += 2) { P(s * .15f, .012f, 0, .06f, .05f, D * .8f, main, 0, .02f); P(s * .04f, -.12f, F + .003f, .011f, .17f + s * .02f, .01f, light); } P(0, -.38f, F, .32f, .13f, .016f, dark); break;
                case "lenador":
                    P(0, -.23f, F, .12f, .44f, .01f, Rag(Pal.C(0x2A2A2B))); for (int s = -1; s <= 1; s += 2) { P(s * .068f, -.22f, F + .004f, .022f, .42f, .014f, dark); P(s * .085f, -.02f, F + .003f, .09f, .05f, .02f, main, s * -22); P(s * .17f, -.17f, F, .11f, .1f, .014f, dark); } break;
                case "mono":
                    P(0, -.31f, F, .34f, .26f, .018f, dark); P(0, -.29f, F + .01f, .18f, .1f, .012f, dark); for (int s = -1; s <= 1; s += 2) { P(s * .14f, -.1f, F, .055f, .2f, .02f, dark); P(s * .14f, .003f, 0, .055f, .02f, D, dark); P(s * .1f, -.17f, B, .055f, .36f, .02f, dark, s * 16); P(s * .14f, -.19f, F + .012f, .04f, .03f, .012f, steel); } P(.1f, -.225f, F + .012f, .09f, .03f, .008f, light); P(-.05f, -.3f, F + .02f, .014f, .11f, .014f, steel, 6); break;
                case "sanitario":
                    P(0, -.05f, F, .09f, .09f, .008f, Fin(Tone(k.a), 0, .3f, 0)); for (int s = -1; s <= 1; s += 2) P(s * .045f, -.06f, F + .004f, .024f, .16f, .014f, dark, s * -28); P(.15f, -.18f, F, .12f, .11f, .014f, dark); P(-.15f, -.17f, F + .003f, .07f, .1f, .01f, light); P(-.15f, -.15f, F + .009f, .05f, .02f, .004f, Rag(Pal.C(0x6B2323))); break;
                case "remiendos":
                    P(-.14f, -.14f, F, .15f, .13f, .012f, dark, 8); P(.12f, -.31f, F, .17f, .12f, .012f, light, -11); P(.15f, -.08f, F, .1f, .09f, .012f, Rag(Pal.C(0x59332A)), 4); P(-.1f, -.2f, B, .2f, .17f, .012f, light, -7); P(.13f, -.1f, B, .13f, .12f, .012f, dark, 12); P(0, -.2f, F + .008f, .035f, .56f, .014f, Rag(Pal.C(0x8A7B5C)), 48); P(0, .008f, B + .06f, .32f, .06f, .1f, dark, 0, .02f); break;
                case "mochila":
                    P(0, -.24f, B - .07f, .38f, .4f, .15f, dark, 0, .035f); P(0, -.34f, B - .155f, .26f, .15f, .05f, dark, 0, .02f); Geo.Make("ropa", Geo.Tube(), light, t, new Vector3(0, Y - .005f, B - .08f), new Vector3(0, 90, 0), new Vector3(.13f, .13f, .42f)); for (int s = -1; s <= 1; s += 2) { P(s * .15f, -.17f, F, .05f, .36f, .018f, dark); P(s * .15f, .003f, 0, .05f, .02f, D, dark); P(s * .15f, -.2f, F + .011f, .035f, .025f, .01f, steel); P(s * .17f, -.35f, F + .004f, .12f, .1f, .03f, light); } P(0, -.13f, F + .004f, .26f, .022f, .014f, dark); break;
                case "camisa":
                    for (int s = -1; s <= 1; s += 2) P(s * .055f, -.025f, F + .004f, .09f, .045f, .018f, main, s * -26); P(.012f, -.075f, F + .012f, .05f, .05f, .016f, dark); P(.022f, -.24f, F + .008f, .058f, .29f, .01f, dark, 6); P(-.16f, -.17f, F, .1f, .1f, .01f, light); break;
            }
        }
        /// Pelo, gorro o gorra, y barba de quien lleva dias sin afeitarse.
        static void Hair(Transform t, Color skin)
        {
            var k = Kit; int st = Ropa.Mine(k.id) ? 0 : Cara.Hair(Semblante);
            if (st > 0) { bool bare = k.own ? k.hat == 0 : !(k.kit == "capucha" || k.kit == "mochila" || k.kit == "mono" || k.kit == "remiendos"); Peinado(t, st, Cara.Tintes[Cara.Tint(Semblante)], skin, bare); if (bare) return; }
            if (k.own) { Hat(t, k, skin); return; } bool cap = k.kit == "mono" || k.kit == "remiendos", hat = k.kit == "capucha" || k.kit == "mochila"; Color hc = Pal.C(k.id % 3 == 0 ? 0x2A1E17 : k.id % 3 == 1 ? 0x17130F : 0x4A3220); var m = hat || cap ? Rag(k.b) : Rag(hc, .22f);
            if (hat) Geo.Make("ropa", Loft("gorro", Line(Vector3.up, .328f, .33f, .36f, .4f, .425f, .43f), Round(.18f, .194f, .193f, .165f, .1f, .02f), 24), m, t, Vector3.zero, Vector3.zero, Vector3.one);
            else Geo.Make("ropa", Loft(cap ? "gorra" : "pelo", Line(Vector3.up, .328f, .33f, .36f, .385f, .396f, .4f), Round(.18f, .189f, .188f, .172f, .13f, .02f), 24), m, t, Vector3.zero, Vector3.zero, Vector3.one);
            if (cap) Block(t, new Vector3(0, .336f, .22f), new Vector3(.2f, .016f, .15f), m, .006f, new Vector3(7, 0, 0));
            if (k.kit == "cuero" || k.kit == "lenador" || k.kit == "remiendos") Geo.Make("ropa", Loft("barba", Line(Vector3.up, .03f, .04f, .07f, .1f, .102f), Round(.13f, .158f, .1815f, .1815f, .178f), 24, -70, 70), Rag(Color.Lerp(hc, skin, .25f), .1f), t, Vector3.zero, new Vector3(0, -90, 0), Vector3.one);
        }

        public static void Pelvis(Transform t, Color suit)
        {
            Block(t, new Vector3(0, .0f, 0), new Vector3(.555f, .15f, .295f), Legs(suit), .02f); Block(t, new Vector3(0, .055f, 0), new Vector3(.566f, .035f, .306f), Gear(Ink * .8f), .008f);
            Block(t, new Vector3(0, .055f, .155f), new Vector3(.08f, .045f, .014f), Metal(Pal.C(0xA8AAA6)), .006f);
        }
        public static Color Pants(Color suit) => Color.Lerp(suit, Pal.C(0x3B4147), .62f);

        static readonly Color[] Tones = { Pal.C(0xF0C49A), Pal.C(0xD79A6B), Pal.C(0x9A6240), Pal.C(0x6A4028), Pal.C(0xF2D6B8) };
        public static Color Tone(Color suit) => worn != null && worn.own ? worn.tone : Tones[Mathf.Abs(Mathf.RoundToInt(suit.r * 255) * 7 + Mathf.RoundToInt(suit.b * 255) * 3) % Tones.Length];

        /// Cabeza: cilindro de canto redondo con cara propia y banda del equipo.
        public static void Head(Transform t, Color suit, Color tint)
        {
            Color c = Tone(suit); Geo.Make("ropa", Geo.Tube(), Gear(Ink), t, new Vector3(0, .012f, 0), new Vector3(90, 0, 0), new Vector3(.2f, .2f, .05f));
            Geo.Make("ropa", Loft("cabezacil", Line(Vector3.up, .025f, .03f, .045f, .07f, .2f, .33f, .355f, .37f, .375f), Round(.13f, .152f, .172f, .18f, .18f, .18f, .172f, .152f, .13f), 32), Fin(c, 0, .38f, 0), t, Vector3.zero, Vector3.zero, Vector3.one);
            Face(t, c, tint);
        }

        public static void Face(Transform t, Color c, Color tint)
        {
            if (Kit != null) Hair(t, c);
            Geo.Make("ropa", Loft("bandacil", Line(Vector3.up, .283f, .285f, .3f, .325f, .327f), Round(.18f, .187f, .188f, .187f, .18f), 32), Kit != null ? Rag(tint * .55f) : Fin(tint * .8f, 0, .16f, .05f, 0, 1), t, Vector3.zero, Vector3.zero, Vector3.one);
            Gesto(t, c, Cara.Face(Semblante));
        }

        // Extremidades: bloques rectos partidos por juntas oscuras que doblan de verdad.
        static void Hinge(Transform t, float w, float r) => Geo.Make("ropa", Geo.Tube(), Metal(Pal.C(0x4A5359)), t, Vector3.zero, new Vector3(0, 90, 0), new Vector3(r, r, w));
        public static void Thigh(Transform t, Color suit) => Block(t, new Vector3(0, -.185f, 0), new Vector3(.268f, .33f, .285f), Legs(suit), .02f);
        public static void Shin(Transform t, Color suit, Color tint)
        {
            Hinge(t, .262f, .15f); Block(t, new Vector3(0, -.175f, 0), new Vector3(.266f, .28f, .28f), Legs(suit), .02f); Block(t, new Vector3(0, -.09f, .143f), new Vector3(.17f, .1f, .014f), Gear(tint * .85f), .006f);
        }
        public static void Foot(Transform t, Color tint)
        {
            Block(t, new Vector3(0, -.035f, .018f), new Vector3(.272f, .1f, .325f), worn != null && worn.own ? Shoe : Gear(Ink), .02f); Block(t, new Vector3(0, -.09f, .018f), new Vector3(.28f, .024f, .335f), Glow(tint * .8f, .15f), .008f);
        }
        public static void UpperArm(Transform t, Color suit, Color tint)
        {
            Block(t, new Vector3(0, -.005f, .08f), new Vector3(.236f, .236f, .39f), Cloth(suit), .02f); Block(t, new Vector3(0, -.005f, .17f), new Vector3(.246f, .246f, .035f), Glow(tint, .45f), .006f);
        }
        public static void ForeArm(Transform t, Color suit)
        {
            Hinge(t, .22f, .16f); Block(t, new Vector3(0, 0, .105f), new Vector3(.228f, .228f, .16f), Cloth(suit), .018f);
        }
        /// Mano de bloque para el cuerpo entero; en primera persona se usa el guante con dedos.
        public static void Mitt(Transform t, Color suit) { var m = Palm(suit); Block(t, new Vector3(0, 0, .06f), new Vector3(.222f, .222f, .13f), m, .025f); Block(t, new Vector3(-.075f, .085f, .1f), new Vector3(.06f, .06f, .1f), m, .02f); }
        /// Antebrazo fino de primera persona, para no tapar la mira.
        public static void Sleeve(Transform t, Color suit) { Block(t, new Vector3(0, 0, .085f), new Vector3(.135f, .135f, .18f), Cloth(suit), .016f); Block(t, new Vector3(0, .0f, .165f), new Vector3(.145f, .145f, .03f), Gear(Ink), .008f); }
        /// Guantelete: puño cuadrado con cuatro dedos y pulgar.
        public static void Hand(Transform t)
        {
            Block(t, new Vector3(0, 0, .045f), new Vector3(.12f, .1f, .1f), Gear(Ink), .018f); Block(t, new Vector3(0, .052f, .05f), new Vector3(.1f, .02f, .07f), Metal(Pal.C(0x7D878C)), .008f);
            for (int i = 0; i < 4; i++) Block(t, new Vector3(-.0435f + i * .029f, -.018f, .1f), new Vector3(.025f, .07f, .04f), Gear(Ink * 1.35f), .008f);
            Block(t, new Vector3(-.066f, -.02f, .065f), new Vector3(.03f, .035f, .07f), Gear(Ink * 1.35f), .008f, new Vector3(0, 14, 0));
        }

        // Volumen interior algo mas ancho para que costillas y organos llenen el pecho.
        public static void Shell(Transform t, Color suit, Color tint, float y0)
        {
            Vector3 o = Vector3.down * y0;
            Block(t, o + new Vector3(0, .325f, -.128f), new Vector3(.56f, .43f, .045f), Cloth(suit), .015f); Block(t, o + new Vector3(0, .085f, -.02f), new Vector3(.5f, .06f, .22f), Gear(Ink), .012f);
            for (int s = -1; s <= 1; s += 2) { Block(t, o + new Vector3(s * .258f, .325f, -.01f), new Vector3(.044f, .43f, .27f), Cloth(suit), .012f); Block(t, o + new Vector3(s * .185f, .51f, 0), new Vector3(.19f, .055f, .3f), Cloth(suit), .015f); }
            Bolt(t, o + new Vector3(0, .35f, -.153f), tint, 1.5f);
        }        // ---------- Por dentro ----------

        /// Corte de un miembro: grasa, musculo desgarrado y hueso astillado. +Z hacia fuera.
        public static void StumpModel(Transform s, float r)
        {
            string k = "corte" + r.ToString("0.000") + Random.Range(0, 3);
            Geo.Make("carne", Loft(k + "p", Line(Vector3.forward, -.05f, -.01f, .012f), Round(r * .98f, r * 1.02f, r), 16, 0, 360, false, .035f), Wet(FatC * .85f), s, Vector3.zero, Vector3.zero, Vector3.one);
            Geo.Make("carne", Loft(k + "m", Line(Vector3.forward, -.04f, .005f, .03f, .045f), Round(r * .92f, r * .9f, r * .72f, r * .4f), 16, 0, 360, false, .05f), Muscle, s, Vector3.zero, Vector3.zero, Vector3.one);
            LongBone(s, r * .3f, .1f + Random.value * .05f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 51 + Random.Range(-15, 15), l = Random.Range(.05f, .12f); int q = i % 4;
                var f = Geo.Make("carne", Loft("tira" + q, new[] { Vector3.zero, new Vector3(0, .006f, .03f), new Vector3(0, -.006f * q, .07f), new Vector3(0, -.02f - .01f * q, .1f) }, Rad(.016f, .006f, .014f, .006f, .009f, .004f, .002f, .002f), 7), i % 3 == 0 ? Wet(BloodC) : Muscle, s, Quaternion.Euler(0, 0, a) * new Vector3(0, r * .8f, 0), Vector3.zero, new Vector3(1, 1, l / .1f));
                f.transform.localRotation = Quaternion.Euler(0, 0, a) * Quaternion.Euler(Random.Range(-30, 15), Random.Range(-15, 15), 0);
            }
        }

        static void LongBone(Transform s, float r, float len)
        {
            string k = "hueso" + r.ToString("0.000") + Random.Range(0, 3);
            Geo.Make("hueso", Loft(k, Line(Vector3.forward, -.02f, .02f, .06f, .1f), Rad(r * 1.1f, r, r * .95f, r * .9f, r, r * .92f, r * 1.02f, r * .95f), 10, 0, 360, false, .045f), Bone, s, Vector3.zero, Vector3.zero, new Vector3(1, 1, len / .1f));
            Geo.Make("hueso", Geo.Tube(), Wet(BloodC), s, new Vector3(0, 0, len - .003f), Vector3.zero, new Vector3(r * 1.1f, r * 1.1f, .012f));
            for (int i = 0; i < 3; i++) Geo.Make("hueso", Loft("astilla", Line(Vector3.forward, 0, .02f, .045f), Rad(.006f, .003f, .005f, .003f, .0008f, .0008f), 5), Bone, s, Quaternion.Euler(0, 0, i * 120 + 20) * new Vector3(r * .7f, 0, len - .01f), new Vector3(Random.Range(-20, 20), Random.Range(-20, 20), 0), Vector3.one);
        }

        /// Hueso suelto con dos cabezas articulares (femur, humero).
        public static void WholeBone(Transform p, Vector3 at, float len, Vector3 euler) => Geo.Make("hueso", Loft("femur", new[] { Vector3.back * .5f, Vector3.back * .47f, Vector3.back * .38f, Vector3.zero, Vector3.forward * .38f, Vector3.forward * .47f, Vector3.forward * .5f }, Rad(.4f, .3f, 1.05f, .8f, .5f, .5f, .42f, .42f, .5f, .5f, 1.1f, .85f, .4f, .3f), 12), Bone, p, at, euler, new Vector3(len * .13f, len * .13f, len));

        static Mesh Rib(int i, int side, int cut)
        {
            float w = 1 - Mathf.Abs(i - 4.2f) * .055f, rx = .138f * w, rz = .098f * w; float[] ends = { 158, 100, 78, 55 };
            var c = new Vector3[8]; var r = new Vector2[8];
            for (int k = 0; k < 8; k++)
            {
                float a = Mathf.Lerp(8, ends[cut], k / 7f) * Mathf.Deg2Rad, open = cut > 0 ? k / 7f * .014f * cut : 0;
                c[k] = new Vector3(side * (Mathf.Sin(a) * (rx + open) + .006f), -Mathf.Sin(a * .75f) * .05f, -Mathf.Cos(a) * rz + .004f + open);
                r[k] = new Vector2(.0058f, .0105f) * (k == 0 ? 1.25f : 1);
            }
            return Loft($"costilla{i}{side}{cut}", c, r, 8, 0, 360, false, cut > 0 ? .03f : 0);
        }

        /// Caja toracica abierta. hit es el impacto en coordenadas de la pieza; las costillas cercanas se parten.
        public static void OpenChest(Transform t, Color suit, Color tint, float y0, Vector3 hit)
        {
            Vector3 o = Vector3.down * y0; int v = Random.Range(0, 3);
            Shell(t, suit, tint, y0); var wide = new GameObject("caja").transform; wide.SetParent(t, false); wide.localScale = new Vector3(1.4f, 1, 1.12f); t = wide; hit = new Vector3(hit.x / 1.4f, hit.y, hit.z / 1.12f);
            Geo.Make("dentro", Loft("grasa" + v, Line(Vector3.up, TY), TR(-.006f), 18, -36, 216, true, .06f), Wet(FatC), t, o, Vector3.zero, Vector3.one);
            Geo.Make("dentro", Loft("musculoespalda" + v, Line(Vector3.up, TY), TR(-.016f), 18, -46, 226, true, .07f), Muscle, t, o, Vector3.zero, Vector3.one);
            for (int s = -1; s <= 1; s += 2) Geo.Make("hueso", Loft("clavicula" + s, new[] { new Vector3(s * .02f, .45f, .098f), new Vector3(s * .07f, .462f, .108f), new Vector3(s * .12f, .465f, .085f), new Vector3(s * .165f, .46f, .05f) }, Round(.011f, .008f, .008f, .01f), 8), Bone, t, o, Vector3.zero, Vector3.one);
            // Columna
            for (int i = 0; i < 12; i++)
            {
                Vector3 p = o + new Vector3(0, -.02f + i * .041f, -.085f + Mathf.Sin(i * .35f) * .008f);
                Geo.Make("hueso", Loft("vertebra", Line(Vector3.up, -.015f, -.011f, 0, .011f, .015f), Rad(.021f, .017f, .023f, .019f, .017f, .014f, .023f, .019f, .021f, .017f), 12), Bone, t, p, Vector3.zero, Vector3.one);
                Geo.Make("hueso", Geo.Tube(), Wet(Pal.C(0x9A6A60)), t, p + Vector3.up * .0205f, new Vector3(90, 0, 0), new Vector3(.04f, .034f, .011f)); Geo.Part(t, p, new Vector3(.062f, .01f, .012f), BoneC * .92f, .004f);
            }
            // Costillas y esternon
            Vector3 h = hit + Vector3.up * y0; bool center = Mathf.Abs(h.x) < .07f;
            for (int i = 0; i < 9; i++) for (int s = -1; s <= 1; s += 2)
            {
                float y = .165f + i * .034f, near = Mathf.Abs(y - .03f - h.y) + (s * h.x < -.03f ? .1f : 0);
                int cut = near < .06f ? 3 : near < .1f ? 2 : near < .15f && Random.value < .6f ? 1 : 0; if (i < 2 && cut == 0) cut = 1;
                var g = Geo.Make("hueso", Rib(i, s, cut), Bone, t, o + new Vector3(0, y, 0), cut > 1 ? new Vector3(Random.Range(-9, 9), Random.Range(-6, 12) * -s, Random.Range(-8, 8)) : Vector3.zero, Vector3.one);
                if (cut < 2) Geo.Make("dentro", Loft($"intercostal{i}{s}", new[] { new Vector3(s * .05f, -.03f, -.085f), new Vector3(s * .118f, -.052f, -.03f), new Vector3(s * .125f, -.06f, .03f) }, Rad(.004f, .014f, .004f, .015f, .003f, .01f), 6, 0, 360, false, .02f), Muscle, t, o + new Vector3(0, y + .012f, 0), Vector3.zero, Vector3.one);
            }
            if (!center) Geo.Make("hueso", Loft("esternon", new[] { new Vector3(0, .44f, .094f), new Vector3(0, .41f, .102f), new Vector3(0, .32f, .106f), new Vector3(0, .24f, .1f), new Vector3(0, .205f, .092f) }, Rad(.024f, .007f, .028f, .009f, .017f, .008f, .018f, .007f, .003f, .003f), 10), Bone, t, o, Vector3.zero, Vector3.one);
            else Geo.Make("hueso", Loft("esternonroto", new[] { new Vector3(0, .44f, .094f), new Vector3(.004f, .4f, .106f), new Vector3(.012f, .36f, .122f) }, Rad(.024f, .007f, .026f, .009f, .012f, .006f), 10, 0, 360, false, .04f), Bone, t, o, Vector3.zero, Vector3.one);
            // Organos
            var lung = Pal.C(0xC9706E);
            for (int s = -1; s <= 1; s += 2)
            {
                bool holed = Mathf.Abs(h.y - .33f) < .1f && s * h.x > -.02f;
                Geo.Make("organo", Loft("pulmon" + s, new[] { new Vector3(s * .068f, .2f, -.005f), new Vector3(s * .076f, .24f, 0), new Vector3(s * .072f, .32f, -.004f), new Vector3(s * .058f, .4f, -.012f), new Vector3(s * .045f, .435f, -.016f) }, Rad(.03f, .045f, .046f, .06f, .045f, .056f, .03f, .038f, .004f, .006f), 14), Wet(lung), t, o, Vector3.zero, holed ? new Vector3(1, .86f, .8f) : Vector3.one);
                if (holed) Blob(t, "desgarro", o + new Vector3(s * .07f, .31f, .035f), new Vector3(.05f, .07f, .035f), Wet(DarkC), default, .3f);
            }
            Heart(t, o + new Vector3(.014f, .285f, .045f), 1);
            Blob(t, "higado", o + new Vector3(.05f, .168f, .02f), new Vector3(.19f, .085f, .13f), Wet(Pal.C(0x5E1A18)), new Vector3(0, 0, 12)); Blob(t, "estomago", o + new Vector3(-.065f, .155f, .025f), new Vector3(.12f, .085f, .09f), Wet(Pal.C(0xC98078)), new Vector3(0, 20, -25));
            Coil(t, o + new Vector3(0, .055f, .03f));
            // Labios de la herida
            for (int i = 0; i < 12; i++)
            {
                float s = i % 2 == 0 ? 1 : -1, y = .03f + i / 2 * .075f;
                var f = Geo.Make("carne", Loft("colgajo" + i % 4, new[] { Vector3.zero, new Vector3(0, .004f, .025f), new Vector3(0, .02f, .05f), new Vector3(.004f, .045f, .066f) }, Rad(.034f, .006f, .032f, .007f, .024f, .005f, .004f, .002f), 9, 0, 360, false, .02f), i % 4 < 2 ? Muscle : Wet(FleshC), t, o + new Vector3(s * (.135f + (y > .3f ? .025f : 0)), y, .055f), Vector3.zero, Vector3.one);
                f.transform.localRotation = Quaternion.Euler(Random.Range(-15, 15), s * Random.Range(-12, 40), s * 90);
            }
        }

        static void Coil(Transform t, Vector3 at)
        {
            var c = new Vector3[26]; var r = new Vector2[26];
            for (int i = 0; i < 26; i++)
            {
                int row = i / 6; float k = i % 6 / 5f; if (row % 2 == 1) k = 1 - k;
                c[i] = new Vector3(Mathf.Lerp(-.095f, .095f, k), -.055f + row * .028f + Mathf.Sin(i * 2.1f) * .008f, .03f + Mathf.Sin(k * Mathf.PI) * .025f + Mathf.Sin(i * 1.7f) * .01f); r[i] = Vector2.one * (i % 2 == 0 ? .02f : .0155f);
            }
            Geo.Make("organo", Loft("asas", c, r, 10), Wet(Pal.C(0xCB7F76)), t, at, Vector3.zero, Vector3.one);
        }

        public static void Heart(Transform p, Vector3 at, float k)
        {
            var h = new GameObject("corazon").transform; h.SetParent(p, false); h.localPosition = at; h.localEulerAngles = new Vector3(0, 0, 24); h.localScale = Vector3.one * k;
            Geo.Make("organo", Loft("ventriculo", new[] { new Vector3(.004f, -.055f, .008f), new Vector3(.002f, -.035f, .006f), new Vector3(0, 0, 0), new Vector3(0, .028f, 0), new Vector3(0, .042f, 0) }, Rad(.004f, .004f, .023f, .021f, .038f, .033f, .034f, .03f, .015f, .013f), 14), Wet(Pal.C(0x8E1A20)), h, Vector3.zero, Vector3.zero, Vector3.one);
            Blob(h, "auricula", new Vector3(-.026f, .03f, .008f), new Vector3(.04f, .036f, .036f), Wet(Pal.C(0x7A2228)));
            Geo.Make("organo", Loft("aorta", new[] { new Vector3(.004f, .03f, 0), new Vector3(.006f, .062f, 0), new Vector3(-.01f, .08f, -.008f), new Vector3(-.026f, .064f, -.02f) }, Round(.013f, .012f, .011f, .01f), 9), Wet(Pal.C(0xB5403C)), h, Vector3.zero, Vector3.zero, Vector3.one);
            Geo.Make("organo", Loft("cava", new[] { new Vector3(.022f, .025f, 0), new Vector3(.026f, .07f, -.004f) }, Round(.01f, .009f), 8), Wet(Pal.C(0x4B4F86)), h, Vector3.zero, Vector3.zero, Vector3.one);
            for (int i = 0; i < 3; i++) Geo.Make("organo", Loft("coronaria" + i, new[] { new Vector3(-.014f + i * .013f, .026f, .029f), new Vector3(-.01f + i * .012f, 0, .035f), new Vector3(-.004f + i * .006f, -.03f, .027f) }, Round(.0032f, .0026f, .0015f), 6), Wet(i == 1 ? Pal.C(0x4B4F86) : Pal.C(0xC9A24E)), h, Vector3.zero, Vector3.zero, Vector3.one);
        }

        public static void Liver(Transform t) => Blob(t, "higado", Vector3.zero, new Vector3(.19f, .08f, .12f), Wet(Pal.C(0x5E1A18)));
        public static void Kidney(Transform t) => Geo.Make("organo", Loft("riñon", new[] { new Vector3(0, -.045f, 0), new Vector3(.008f, -.035f, 0), new Vector3(.018f, 0, 0), new Vector3(.008f, .035f, 0), new Vector3(0, .045f, 0) }, Rad(.004f, .004f, .021f, .018f, .023f, .02f, .021f, .018f, .004f, .004f), 10), Wet(Pal.C(0x6E2320)), t, Vector3.zero, Vector3.zero, Vector3.one);
        public static void Brain(Transform t, bool half) { for (int s = -1; s <= (half ? -1 : 1); s += 2) Blob(t, "sesos" + s, new Vector3(s * .028f, 0, 0), new Vector3(.068f, .085f, .13f), Wet(Pal.C(0xCF9692)), default, .11f, .9f); }

        public static void Jaw(Transform t, Vector3 l)
        {
            Geo.Make("hueso", Loft("mandibula", new[] { new Vector3(-.055f, .1f, -.01f), new Vector3(-.054f, .06f, .005f), new Vector3(-.038f, .045f, .06f), new Vector3(0, .042f, .085f), new Vector3(.038f, .045f, .06f), new Vector3(.054f, .06f, .005f), new Vector3(.055f, .1f, -.01f) }, Rad(.006f, .01f, .007f, .013f, .009f, .014f, .011f, .015f, .009f, .014f, .007f, .013f, .006f, .01f), 9), Bone, t, l, Vector3.zero, Vector3.one);
            for (int i = 0; i < 12; i++) { float a = Mathf.Lerp(-72, 72, i / 11f) * Mathf.Deg2Rad; Geo.Make("hueso", Geo.Box(new Vector3(.0085f, .016f, .007f), .002f), Gear(Pal.C(0xEFE6CC)), t, l + new Vector3(Mathf.Sin(a) * .045f, .064f, .012f + Mathf.Cos(a) * .07f), new Vector3(0, a * Mathf.Rad2Deg, 0), Vector3.one); }
            Geo.Make("organo", Loft("lengua", new[] { new Vector3(0, .055f, -.01f), new Vector3(0, .066f, .03f), new Vector3(0, .066f, .06f), new Vector3(0, .058f, .078f) }, Rad(.018f, .012f, .022f, .012f, .02f, .009f, .006f, .004f), 10), Wet(Pal.C(0xB0545A)), t, l, Vector3.zero, Vector3.one);
            Geo.Make("carne", Loft("mejillas", new[] { new Vector3(0, -.01f, .005f), new Vector3(0, .02f, .012f), new Vector3(0, .055f, .015f) }, Rad(.055f, .06f, .06f, .068f, .066f, .08f), 18, 0, 360, false, .045f), Muscle, t, l, Vector3.zero, new Vector3(.98f, .9f, .95f));
        }

        /// Fragmento curvo de craneo: casco roto por fuera, hueso por dentro.
        public static void SkullShard(Transform t, int i, Color suit)
        {
            float a = i * 90; Vector3[] c = Line(Vector3.up, 0, .04f, .08f, .105f); Vector2[] R(float g) => Rad(.08f + g, .1f + g, .074f + g, .094f + g, .05f + g, .066f + g, .02f + g, .03f + g);
            Vector3 mid = Quaternion.Euler(0, a + 40, 0) * new Vector3(-.07f, -.05f, 0);
            Geo.Make("hueso", Loft("craneo" + i, c, R(0), 8, a, a + 80, false, .03f), Bone, t, mid, Vector3.zero, Vector3.one); Geo.Make("hueso", Loft("craneoin" + i, c, R(-.007f), 8, a, a + 80, true, .03f), Wet(Pal.C(0xB4574C)), t, mid, Vector3.zero, Vector3.one);
            Geo.Make("hueso", Loft("cilroto" + i, Line(Vector3.up, 0, .05f, .1f, .13f), Round(.18f, .18f, .178f, .165f), 10, a, a + 80, false, .03f), Fin(Tone(suit), 0, .38f, 0), t, mid * 2.1f, Vector3.zero, Vector3.one);
        }

        public static void Eye(Transform t)
        {
            Geo.Make("organo", Geo.Sphere(), EyeWet(Pal.C(0xEDE6DC)), t, Vector3.zero, Vector3.zero, Vector3.one * .034f); Geo.Make("organo", Geo.Sphere(), EyeWet(Pal.C(0x4C7A6A)), t, Vector3.forward * .0105f, Vector3.zero, Vector3.one * .017f); Geo.Make("organo", Geo.Sphere(), Gear(Color.black), t, Vector3.forward * .0165f, Vector3.zero, Vector3.one * .008f);
            Geo.Make("organo", Loft("nervio", new[] { Vector3.back * .014f, new Vector3(.004f, -.006f, -.035f), new Vector3(-.004f, -.02f, -.06f) }, Round(.0045f, .004f, .002f), 6), Wet(FleshC), t, Vector3.zero, Vector3.zero, Vector3.one);
        }

        public static void Gib(Transform t, bool bone) { Blob(t, "trozo" + Random.Range(0, 4), Vector3.zero, new Vector3(.12f, .08f, .1f), Random.value < .5f ? Muscle : Wet(FleshC), default, .35f); if (bone) WholeBone(t, new Vector3(0, .015f, .03f), .17f, new Vector3(Random.Range(-20, 20), 0, 0)); }

        public static void Hole(Transform t, float r)
        {
            Geo.Make("carne", Loft("orificio", Line(Vector3.forward, -.012f, 0, .005f), Round(1, 1.05f, .8f), 10, 0, 360, false, .25f), Wet(FleshC), t, Vector3.zero, new Vector3(0, 0, Random.value * 360), new Vector3(r, r, 1)); Geo.Make("carne", Geo.Tube(), Wet(DarkC * .5f), t, Vector3.forward * .004f, Vector3.zero, new Vector3(r * 1.15f, r, .008f));
        }
    }
}
