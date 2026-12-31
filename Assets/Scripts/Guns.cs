using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Armero: modelos detallados hechos con perfiles recortados, piezas torneadas y miras con cristal.
    public class Guns
    {
        class Model { public List<(Mesh mesh, Material mat)> parts = new List<(Mesh, Material)>(); public List<(Vector3 p, Vector2 s, int type, bool round, Color c)> lenses = new List<(Vector3, Vector2, int, bool, Color)>(); public Vector3 tip, sight; public bool hasSight; }
        static readonly Dictionary<string, Model> cache = new Dictionary<string, Model>();
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, Material> lensMats = new Dictionary<string, Material>();
        static Mesh quad;

        // ---------- Agarre: que parte del arma queda dentro del extremo del brazo ----------
        static readonly Dictionary<string, Vector3> grips = new Dictionary<string, Vector3> { { "sentencia", new Vector3(0, -.075f, -.062f) }, { "mordisco", new Vector3(0, -.068f, -.082f) }, { "filo", new Vector3(0, 0, -.045f) }, { "mazo", new Vector3(0, 0, -.06f) }, { "garras", Vector3.zero }, { "segadora", new Vector3(0, 0, -.02f) }, { "colmillo", new Vector3(0, 0, -.02f) }, { "tala", new Vector3(0, 0, -.08f) }, { "machete", new Vector3(0, 0, -.04f) }, { "susurro", new Vector3(0, 0, -.075f) }, { "rugido", new Vector3(0, 0, -.14f) }, { "aguijon", new Vector3(0, 0, -.02f) }, { "clavos", new Vector3(0, 0, -.07f) } };
        public static float SizeOf(WeaponDef d) => d.killer ? 1.25f : d.slot == 0 ? 1.4f : d.slot == 1 ? 1.8f : d.slot == 3 ? 1.5f : d.id == "colmillo" || d.id == "garras" ? 1.6f : 1.3f;
        /// Escala el arma y mete la empuñadura en la mano. at: ajuste desde el hueso del arma.
        public static void Seat(WeaponDef d, Transform w, Vector3 at, float k = 1)
        {
            float s = SizeOf(d) * k; w.localScale = Vector3.one * s; w.localRotation = R6.Grip(d); grips.TryGetValue(d.id, out var g); if (d.slot == 3) g = Vector3.zero; w.localPosition = at - w.localRotation * (g * s);
        }

        /// Coloca el arma en parent. Devuelve la punta del cañon; la mira queda en un hijo "mira".
        public static Transform Build(WeaponDef d, Transform parent, bool shadow, int skin)
        {
            if (Cuchillos.Is(d.id)) return Cuchillos.Build(d.id, parent, shadow);
            string k = d.id + skin; if (!cache.TryGetValue(k, out var m)) cache[k] = m = new Guns(d, Skins.Arm(skin)).Make();
            foreach (var p in m.parts) Geo.Make("pieza", p.mesh, p.mat, parent, Vector3.zero, Vector3.zero, Vector3.one, shadow);
            foreach (var l in m.lenses) { var o = Geo.Make("lente", Quad(), Lens(l.type, l.round, l.c), parent, l.p, Vector3.zero, new Vector3(l.s.x, l.s.y, 1), false); }
            Transform Mark(string n, Vector3 p) { var t = new GameObject(n).transform; t.SetParent(parent, false); t.localPosition = p; return t; }
            if (m.hasSight) Mark("mira", m.sight);
            return Mark("punta", m.tip);
        }

        static Material Lens(int type, bool round, Color c)
        {
            string k = type + "_" + round + ColorUtility.ToHtmlStringRGB(c); if (lensMats.TryGetValue(k, out var m)) return m;
            m = new Material(Resources.Load<Shader>("Reticula")); m.SetFloat("_Tipo", type); m.SetFloat("_Forma", round ? 1 : 0); m.SetColor("_Color", c); m.SetColor("_Tinte", type == 2 ? new Color(.02f, .05f, .08f, .05f) : new Color(.04f, .12f, .13f, .1f)); if (type < 0) { m.SetFloat("_Tipo", 0); m.SetFloat("_Fuerza", 0); m.SetColor("_Color", new Color(0, 0, 0, 0)); m.SetColor("_Tinte", new Color(.05f, .02f, .1f, .35f)); }
            return lensMats[k] = m;
        }
        static Mesh Quad()
        {
            if (quad) return quad; quad = new Mesh { name = "cristal" };
            quad.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }; quad.triangles = new[] { 0, 2, 1, 0, 3, 2 }; quad.RecalculateNormals(); quad.RecalculateBounds(); return quad;
        }

        // ---------- Taller ----------
        readonly WeaponDef d; readonly Skins.Skin sk; readonly Model m = new Model(); readonly Dictionary<Material, List<CombineInstance>> bag = new Dictionary<Material, List<CombineInstance>>();
        readonly Material blk, stl, brt, body, body2, acc, wood, rub, dark, brass, glow, glass, matte;

        Guns(WeaponDef d, Skins.Skin s)
        {
            this.d = d; sk = s;
            blk = Anatomy.Fin(Pal.C(0x1E2023), 0, .44f, .55f); stl = Anatomy.Fin(Pal.C(0x33373B), .8f, .58f, .8f, 1); brt = Anatomy.Fin(Pal.C(0xC3C6C8), 1, .72f, .3f, 1); rub = Anatomy.Fin(Pal.C(0x141516), 0, .2f, .1f); dark = Anatomy.Fin(Pal.C(0x050506), 0, .15f, 0); glass = Anatomy.Fin(Pal.C(0x1B1230), .6f, .95f, 0); matte = Anatomy.Fin(Pal.C(0x17181A), 0, .3f, 0); brass = Anatomy.Fin(Pal.C(0xC79A45), 1, .7f, .3f, 1);
            wood = s.id == 0 ? Anatomy.Fin(Pal.C(0x6A3B1E), 0, .55f, .15f, 1.6f) : Anatomy.Skin(s, 1);
            body = s.id == 0 ? Anatomy.Fin(Color.Lerp(d.color, Pal.C(0x4A4E52), .42f), .15f, .5f, .9f) : Anatomy.Skin(s, 0);
            body2 = s.id == 0 ? Anatomy.Fin(Pal.C(0x3A3F44), .35f, .5f, .8f) : Anatomy.Skin(s, 1);
            acc = Anatomy.Fin(s.id == 0 ? d.color : s.accent, .1f, .6f, .6f); glow = Mats.Solid(s.id == 0 ? d.color : s.accent, 0, 1);
        }

        void Put(Mesh me, Material ma, Vector3 p, Vector3 e, Vector3 s)
        {
            if (me.colors32.Length == 0) { var c = new Color32[me.vertexCount]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, 255); me.colors32 = c; }
            if (!bag.TryGetValue(ma, out var l)) bag[ma] = l = new List<CombineInstance>();
            l.Add(new CombineInstance { mesh = me, transform = Matrix4x4.TRS(p, Quaternion.Euler(e), s) });
        }
        void Box(Material ma, float x, float y, float z, float w, float h, float l, float rx = 0, float ry = 0, float rz = 0, float bevel = .003f) => Put(Geo.Box(new Vector3(w, h, l), bevel), ma, new Vector3(x, y, z), new Vector3(rx, ry, rz), Vector3.one);

        class Mb
        {
            public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Color32> c = new List<Color32>(); public List<int> t = new List<int>();
            public int V(Vector3 p, Vector3 nn, bool wear) { v.Add(p); n.Add(nn); c.Add(wear ? new Color32(0, 255, 255, 255) : new Color32(255, 255, 255, 255)); return v.Count - 1; }
            public void T(int a, int b, int d) { bool ok = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[d] - v[a]), n[a] + n[b] + n[d]) > 0; t.Add(a); t.Add(ok ? b : d); t.Add(ok ? d : b); }
            public Mesh Done(string k) { var m = new Mesh { name = k }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); Geo.Tan(m); return m; }
        }

        /// Perfil lateral recortado en chapa: puntos (z,y), grosor w y canto biselado.
        void Plate(Material ma, float w, float inset, float depth, float x, params float[] zy)
        {
            string k = "pl" + w + "_" + inset + "_" + depth + string.Join(",", zy); if (!meshes.TryGetValue(k, out var me)) meshes[k] = me = MakePlate(k, w, inset, depth, zy);
            Put(me, ma, new Vector3(x, 0, 0), Vector3.zero, Vector3.one);
        }
        static Mesh MakePlate(string k, float w, float inset, float depth, float[] zy)
        {
            int n = zy.Length / 2; var p = new List<Vector2>(); for (int i = 0; i < n; i++) p.Add(new Vector2(zy[i * 2], zy[i * 2 + 1]));
            float ar = 0; for (int i = 0; i < n; i++) { var a = p[i]; var b = p[(i + 1) % n]; ar += a.x * b.y - b.x * a.y; } if (ar < 0) p.Reverse();
            var en = new Vector2[n]; for (int i = 0; i < n; i++) { var e = (p[(i + 1) % n] - p[i]).normalized; en[i] = new Vector2(e.y, -e.x); } // hacia fuera
            var q = new Vector2[n]; for (int i = 0; i < n; i++) { var a = en[(i + n - 1) % n]; var b = en[i]; var s = (a + b).normalized; q[i] = p[i] - s * Mathf.Min(inset / Mathf.Max(.35f, Vector2.Dot(s, b)), inset * 2); }
            var o = new Mb(); float h = w / 2, r = h - depth; Vector3 P(Vector2 a, float x) => new Vector3(x, a.y, a.x);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; Vector2 pr = en[(i + n - 1) % n], nx = en[j], c = en[i]; Vector2 na = Vector2.Dot(pr, c) > .8f ? (pr + c).normalized : c, nb = Vector2.Dot(nx, c) > .8f ? (nx + c).normalized : c;
                if (r > .0004f) { int a0 = o.V(P(p[i], -r), P(na, 0), false), a1 = o.V(P(p[j], -r), P(nb, 0), false), a2 = o.V(P(p[j], r), P(nb, 0), false), a3 = o.V(P(p[i], r), P(na, 0), false); o.T(a0, a1, a2); o.T(a0, a2, a3); }
                for (int s = -1; s <= 1; s += 2) { Vector3 X = Vector3.right * s * inset, m0 = (P(na, 0) * depth + X).normalized, m1 = (P(nb, 0) * depth + X).normalized; int b0 = o.V(P(p[i], r * s), m0, true), b1 = o.V(P(p[j], r * s), m1, true), b2 = o.V(P(q[j], h * s), m1, true), b3 = o.V(P(q[i], h * s), m0, true); o.T(b0, b1, b2); o.T(b0, b2, b3); }
            }
            // Orejas
            var id = new List<int>(); for (int i = 0; i < n; i++) id.Add(i); var tr = new List<int>(); int guard = 0; float Cr(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            while (id.Count > 2 && guard++ < 4000)
            {
                bool cut = false;
                for (int i = 0; i < id.Count; i++)
                {
                    int a = id[(i + id.Count - 1) % id.Count], b = id[i], c = id[(i + 1) % id.Count]; if (Cr(q[a], q[b], q[c]) <= 1e-9f && id.Count > 3) continue;
                    bool ear = true; foreach (int z in id) if (z != a && z != b && z != c && Cr(q[a], q[b], q[z]) > 0 && Cr(q[b], q[c], q[z]) > 0 && Cr(q[c], q[a], q[z]) > 0) { ear = false; break; }
                    if (!ear) continue; tr.Add(a); tr.Add(b); tr.Add(c); id.RemoveAt(i); cut = true; break;
                }
                if (!cut) id.RemoveAt(0);
            }
            for (int s = -1; s <= 1; s += 2) { int b = o.v.Count; for (int i = 0; i < n; i++) o.V(P(q[i], h * s), Vector3.right * s, false); for (int i = 0; i < tr.Count; i += 3) o.T(b + tr[i], b + tr[i + 1], b + tr[i + 2]); }
            return o.Done(k);
        }

        /// Pieza torneada: puntos (z, radio) de atras hacia delante; si vuelve hacia atras se ve el interior.
        void Lathe(Material ma, float x, float y, params float[] zr) => Put(LatheMesh(zr), ma, new Vector3(x, y, 0), Vector3.zero, Vector3.one);
        static Mesh LatheMesh(float[] zr)
        {
            string k = "to" + string.Join(",", zr); if (meshes.TryGetValue(k, out var me)) return me;
            const int S = 28; int n = zr.Length / 2; var o = new Mb(); var sn = new Vector2[n - 1]; for (int i = 0; i < n - 1; i++) { var e = new Vector2(zr[i * 2 + 2] - zr[i * 2], zr[i * 2 + 3] - zr[i * 2 + 1]).normalized; sn[i] = new Vector2(-e.y, e.x); }
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 c = sn[i], a = i > 0 && Vector2.Dot(sn[i - 1], c) > .85f ? (sn[i - 1] + c).normalized : c, b = i < n - 2 && Vector2.Dot(sn[i + 1], c) > .85f ? (sn[i + 1] + c).normalized : c;
                float z0 = zr[i * 2], r0 = zr[i * 2 + 1], z1 = zr[i * 2 + 2], r1 = zr[i * 2 + 3]; bool wear = z0 != z1 && r0 != r1 && Mathf.Abs(r0 - r1) < .005f && Mathf.Abs(z0 - z1) < .005f; int st = o.v.Count;
                for (int j = 0; j <= S; j++) { float t = j * Mathf.PI * 2 / S; var u = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0); o.V(u * r0 + Vector3.forward * z0, u * a.y + Vector3.forward * a.x, wear); o.V(u * r1 + Vector3.forward * z1, u * b.y + Vector3.forward * b.x, wear); }
                for (int j = 0; j < S; j++) { int q = st + j * 2; if (r0 > 1e-6f) o.T(q, q + 2, q + 1); if (r1 > 1e-6f) o.T(q + 1, q + 2, q + 3); }
            }
            return meshes[k] = o.Done(k);
        }
        void Rod(Material ma, float x, float y, float z0, float z1, float r, float c = .0015f) => Lathe(ma, x, y, z0, 0, z0, r - c, z0 + c, r, z1 - c, r, z1, r - c, z1, 0);
        void Hollow(Material ma, float x, float y, float z0, float z1, float ro, float ri) => Lathe(ma, x, y, z0, ri, z0, ro - .001f, z0 + .001f, ro, z1 - .001f, ro, z1, ro - .001f, z1, ri, z0, ri);
        /// Cilindro en cualquier eje: a lo ancho (X) con ry=90, vertical con rx=90.
        void Pin(Material ma, float x, float y, float z, float r, float l, float rx = 0, float ry = 90) { float h = l / 2, c = Mathf.Min(.001f, r * .3f); Put(LatheMesh(new[] { -h, 0, -h, r - c, -h + c, r, h - c, r, h, r - c, h, 0 }), ma, new Vector3(x, y, z), new Vector3(rx, ry, 0), Vector3.one); }
        void Wire(Material ma, float r, params float[] xyz)
        {
            var c = new Vector3[xyz.Length / 3]; var rr = new Vector2[c.Length]; for (int i = 0; i < c.Length; i++) { c[i] = new Vector3(xyz[i * 3], xyz[i * 3 + 1], xyz[i * 3 + 2]); rr[i] = Vector2.one * r; }
            Put(Anatomy.Loft("hilo" + r + string.Join(",", xyz), c, rr, 8), ma, Vector3.zero, Vector3.zero, Vector3.one);
        }

        // ---------- Piezas comunes ----------
        void Rail(float z0, float z1, float y, Material ma = null)
        {
            ma = ma ?? matte; Box(ma, 0, y - .003f, (z0 + z1) / 2, .016f, .007f, z1 - z0); int n = Mathf.RoundToInt((z1 - z0) / .0105f);
            for (int i = 0; i < n; i++) Box(ma, 0, y + .002f, z0 + (i + .5f) * (z1 - z0) / n, .0215f, .0055f, .0056f, 0, 0, 0, .0012f);
        }
        void Grip(float z, float y = -.03f, Material ma = null)
        { grips[d.id] = new Vector3(0, y - .058f, z - .018f);
            ma = ma ?? rub; Plate(ma, .034f, .009f, .009f, 0, z - .032f, y, z + .026f, y, z + .02f, y - .03f, z + .013f, y - .045f, z + .012f, y - .06f, z + .002f, y - .078f, z - .008f, y - .112f, z - .052f, y - .106f, z - .046f, y - .07f, z - .034f, y - .034f);
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 6; i++) Box(blk, s * .0168f, y - .035f - i * .011f, z - .013f - i * .004f, .002f, .0042f, .03f, 0, 0, 0, .001f);
            Pin(stl, .0175f, y - .012f, z - .006f, .0035f, .003f); Pin(stl, -.0175f, y - .012f, z - .006f, .0035f, .003f);
        }
        void Trigger(float z, float y = -.03f, float len = .062f)
        {
            Wire(stl, .0028f, 0, y + .004f, z - .002f, 0, y - .022f, z + .002f, 0, y - .034f, z + .016f, 0, y - .035f, z + len - .016f, 0, y - .024f, z + len - .002f, 0, y + .004f, z + len);
            Wire(brt, .0026f, 0, y + .003f, z + .024f, 0, y - .008f, z + .028f, 0, y - .017f, z + .026f, 0, y - .024f, z + .032f);
        }
        void Mag(Material ma, float z, float y, float w, float len, float dep, float curve, float lean = 0)
        {
            const int N = 7; var pts = new float[N * 4]; float Z(float t) => z + curve * t * t + lean * t;
            for (int i = 0; i < N; i++) { float t = i / (N - 1f); pts[i * 2] = Z(t) - dep / 2; pts[i * 2 + 1] = y - len * t; int j = N * 2 - 1 - i; pts[j * 2] = Z(t) + dep / 2; pts[j * 2 + 1] = y - len * t + curve * t * .55f; }
            Plate(ma, w, .004f, .004f, 0, pts);
            for (int i = 1; i < 6; i++) { float t = i / 6.4f; for (int s = -1; s <= 1; s += 2) Box(ma, s * w * .5f, y - len * t + curve * t * .27f, Z(t), .003f, .006f, dep * .74f, -Mathf.Atan(2 * curve * t / len) * 40, 0, 0, .0012f); }
            Box(rub, 0, y - len - .003f + curve * .27f, Z(1), w + .006f, .012f, dep + .008f, -Mathf.Atan(curve / len) * 50, 0, 0, .004f); Pin(brass, 0, y + .002f, z, .0042f, dep * .8f, 0, 0);
        }
        void Port(float z, float y, float x = .0255f, float len = .062f)
        {
            Box(dark, x, y, z, .003f, .021f, len); Box(brt, x + .0006f, y - .001f, z - .007f, .003f, .016f, len - .02f, 0, 0, 0, .001f); Box(stl, x + .003f, y - .015f, z, .004f, .003f, len + .006f, 0, 0, 0, .001f);
            for (int i = 0; i < 4; i++) Box(dark, x + .0022f, y - .001f, z - .02f + i * .006f, .001f, .012f, .0016f, 0, 0, 0, .0002f);
        }
        void Pins(float y, float x, params float[] z) { foreach (float q in z) for (int s = -1; s <= 1; s += 2) { Pin(stl, s * x, y, q, .0042f, .003f); Pin(dark, s * (x + .0013f), y, q, .0019f, .0012f); } }
        void Guard(Material ma, float z0, float z1, float y, float w, float h, int slots = -1)
        {
            float l = z1 - z0, mid = (z0 + z1) / 2; Box(ma, 0, y, mid, w, h, l, 0, 0, 0, Mathf.Min(w, h) * .24f); int n = slots < 0 ? Mathf.FloorToInt((l - .02f) / .046f) : slots; float st = l / Mathf.Max(1, n);
            for (int i = 0; i < n; i++) { float z = z0 + (i + .5f) * st; for (int s = -1; s <= 1; s += 2) { Box(dark, s * w * .5f, y, z, .0025f, h * .2f, st * .68f, 0, 0, 0, .001f); Box(dark, s * w * .37f, y + h * .37f, z, .012f, .0025f, st * .5f, 0, 0, s * -45, .001f); } Box(dark, 0, y - h * .5f, z, w * .22f, .0025f, st * .68f, 0, 0, 0, .001f); }
            Pins(y - h * .28f, w * .47f, z0 + .012f, z1 - .012f);
        }
        void Barrel(float y, float z0, float z1, float r, int end, Material ma = null)
        {
            ma = ma ?? stl; Rod(ma, 0, y, z0, z1, r); 
            if (end == 1) { Lathe(stl, 0, y, z1 - .012f, 0, z1 - .012f, r * 1.5f, z1 - .008f, r * 1.65f, z1 + .036f, r * 1.65f, z1 + .04f, r * 1.4f, z1 + .04f, r * .62f, z1 + .008f, r * .62f, z1 + .008f, 0); for (int i = 0; i < 3; i++) for (int s = -1; s <= 1; s += 2) { Box(dark, s * r * 1.5f, y, z1 + .004f + i * .011f, r * .6f, r * 1.4f, .0055f, 0, 0, 0, .001f); } }
            else if (end == 2) { Rod(stl, 0, y, z1 - .02f, z1 - .004f, r * 1.4f); Lathe(blk, 0, y, z1 - .004f, 0, z1 - .004f, r * 2.1f, z1, r * 2.35f, z1 + .13f, r * 2.35f, z1 + .134f, r * 2.1f, z1 + .134f, r * .6f, z1 + .1f, r * .6f, z1 + .1f, 0); for (int i = 0; i < 6; i++) Hollow(blk, 0, y, z1 + .01f + i * .02f, z1 + .016f + i * .02f, r * 2.45f, r * 2.2f); }
            else Lathe(ma, 0, y, z1 - .004f, r, z1, r * 1.12f, z1 + .006f, r * 1.12f, z1 + .007f, r, z1 + .007f, r * .62f, z1 - .03f, r * .62f, z1 - .03f, 0);
        }
        void Stock(int type, Material ma)
        {
            if (type == 0)
            {
                Rod(stl, 0, .03f, -.29f, -.12f, .0135f); for (int i = 0; i < 5; i++) Box(dark, 0, .0165f, -.17f - i * .022f, .006f, .002f, .008f, 0, 0, 0, .0005f);
                Plate(ma, .036f, .007f, .008f, 0, -.19f, .05f, -.185f, .012f, -.225f, .004f, -.275f, -.045f, -.297f, -.072f, -.325f, -.074f, -.33f, .056f, -.3f, .056f); Plate(rub, .038f, .004f, .005f, 0, -.327f, .057f, -.325f, -.076f, -.34f, -.074f, -.343f, .054f);
                for (int s = -1; s <= 1; s += 2) { Plate(dark, .003f, .001f, .001f, s * .0175f, -.225f, .002f, -.3f, .002f, -.3f, -.05f); Box(ma, s * .017f, .048f, -.25f, .008f, .012f, .1f); }
            }
            else if (type == 1) { Plate(ma, .044f, .011f, .012f, 0, -.1f, .045f, -.1f, -.02f, -.16f, -.045f, -.34f, -.095f, -.365f, -.09f, -.36f, .035f, -.2f, .036f); Plate(rub, .046f, .005f, .006f, 0, -.358f, .036f, -.363f, -.092f, -.38f, -.088f, -.375f, .033f); Pins(-.03f, .021f, -.24f); }
            else { Wire(stl, .0055f, .016f, .03f, -.12f, .016f, .03f, -.29f, .016f, .01f, -.31f, .016f, -.06f, -.31f); Wire(stl, .0055f, -.016f, .03f, -.12f, -.016f, .03f, -.29f, -.016f, .01f, -.31f, -.016f, -.06f, -.31f); Box(rub, 0, -.02f, -.314f, .04f, .1f, .014f, 0, 0, 0, .005f); Box(rub, 0, .038f, -.2f, .042f, .012f, .08f); }
        }

        // ---------- Miras ----------
        void Sight(float y, float z) { m.sight = new Vector3(0, y, z); m.hasSight = true; }
        void Irons(float zr, float zf, float y, float h = .03f)
        {
            Box(stl, 0, y + .004f, zr, .024f, .009f, .02f); for (int s = -1; s <= 1; s += 2) Plate(stl, .004f, .001f, .001f, s * .0095f, zr - .008f, y, zr + .008f, y, zr + .004f, y + h + .008f, zr - .004f, y + h + .008f);
            Hollow(stl, 0, y + h, zr - .002f, zr + .002f, .0085f, .0042f);
            Box(stl, 0, y + .004f, zf, .02f, .009f, .018f); for (int s = -1; s <= 1; s += 2) Plate(stl, .003f, .001f, .001f, s * .009f, zf - .007f, y, zf + .007f, y, zf + .003f, y + h + .008f, zf - .003f, y + h + .008f);
            Pin(stl, 0, y + h * .5f, zf, .0016f, h, 90, 0); Box(glow, 0, y + h, zf - .0018f, .0022f, .0022f, .001f, 0, 0, 0, .0002f); Sight(y + h, zr);
        }
        /// Punto rojo abierto.
        void Reflex(float z, float y, Color c)
        {
            float g = y + .029f; Box(blk, 0, y + .004f, z, .03f, .01f, .056f); Box(blk, 0, y + .0115f, z - .012f, .026f, .008f, .026f); Pin(stl, .0155f, y + .005f, z - .012f, .0045f, .004f); Pin(brt, -.0155f, y + .006f, z + .006f, .0035f, .003f);
            Plate(blk, .0035f, .001f, .001f, .0165f, z - .004f, y, z + .026f, y, z + .022f, g + .017f, z + .012f, g + .017f); Plate(blk, .0035f, .001f, .001f, -.0165f, z - .004f, y, z + .026f, y, z + .022f, g + .017f, z + .012f, g + .017f);
            Box(blk, 0, g + .0185f, z + .0165f, .0365f, .0042f, .012f, 0, 0, 0, .0015f); m.lenses.Add((new Vector3(0, g + .001f, z + .016f), new Vector2(.031f, .034f), 0, false, c)); Box(glow, 0, y + .0165f, z - .012f, .003f, .002f, .003f, 0, 0, 0, .0003f); Sight(g + .001f, z - .02f);
        }
        /// Tubo de punto rojo.
        void Dot(float z, float y, Color c)
        {
            float g = y + .033f; Box(blk, 0, y + .004f, z, .026f, .011f, .036f); Plate(blk, .014f, .003f, .003f, 0, z - .012f, y, z + .012f, y, z + .008f, g - .016f, z - .008f, g - .016f); Pin(stl, .015f, y + .004f, z, .005f, .006f);
            Lathe(blk, 0, g, z - .036f, .0165f, z - .036f, .0195f, z - .034f, .0205f, z - .02f, .0205f, z - .018f, .0185f, z + .018f, .0185f, z + .02f, .0215f, z + .036f, .0215f, z + .038f, .0205f, z + .038f, .0178f); Lathe(glass, 0, g, z + .036f, .018f, z + .036f, 0);
            Pin(blk, 0, g + .022f, z, .0075f, .01f, 90, 0); Pin(stl, 0, g + .0275f, z, .0055f, .003f, 90, 0); Pin(blk, .022f, g, z, .0085f, .013f); for (int i = 0; i < 8; i++) Box(stl, .0245f, g + Mathf.Sin(i * .785f) * .0084f, z + Mathf.Cos(i * .785f) * .0084f, .007f, .0016f, .0016f, 0, 0, 0, .0004f);
            m.lenses.Add((new Vector3(0, g, z + .034f), Vector2.one * .034f, 0, true, c)); Sight(g, z - .036f);
        }
        /// Holografica de ventana.
        void Holo(float z, float y, Color c)
        {
            float g = y + .036f; Box(blk, 0, y + .006f, z, .04f, .014f, .092f, 0, 0, 0, .004f); Box(blk, 0, y + .016f, z - .026f, .036f, .014f, .036f, 0, 0, 0, .003f); for (int i = 0; i < 2; i++) Pin(rub, -.0195f, y + .016f, z - .034f + i * .016f, .0045f, .003f); Pin(stl, .021f, y + .004f, z + .015f, .006f, .006f);
            for (int s = -1; s <= 1; s += 2) Plate(body2, .004f, .0015f, .0015f, s * .0225f, z - .012f, y + .006f, z + .044f, y + .006f, z + .044f, g + .014f, z + .036f, g + .022f, z + .0f, g + .022f, z - .008f, g + .01f);
            Box(body2, 0, g + .022f, z + .018f, .048f, .0045f, .037f, 0, 0, 0, .0015f); m.lenses.Add((new Vector3(0, g + .002f, z + .03f), new Vector2(.041f, .037f), 1, false, c)); m.lenses.Add((new Vector3(0, g + .002f, z + .002f), new Vector2(.041f, .037f), -1, false, Color.black)); m.lenses.RemoveAt(m.lenses.Count - 1); Sight(g + .002f, z - .03f);
        }
        /// Visor telescopico; type 2 = milimetrada, 3 = punta de flecha.
        void Scope(float z, float y, float len, float r, int type, Color c)
        {
            float g = y + r + .014f, a = z - len / 2, b = z + len / 2, t = r * .7f;
            Lathe(blk, 0, g, a, r * .86f, a, r * .98f, a + .003f, r, a + .034f, r, a + .042f, t, b - .055f, t, b - .035f, r * 1.12f, b - .002f, r * 1.12f, b, r * 1.08f, b, r * .97f);
            for (int i = 0; i < 14; i++) { float q = i * 6.2832f / 14; Box(rub, Mathf.Cos(q) * r, g + Mathf.Sin(q) * r, a + .02f, .0022f, .0022f, .02f, 0, 0, q * Mathf.Rad2Deg, .0006f); }
            Pin(blk, 0, g + t + .008f, z, .0095f, .018f, 90, 0); Pin(stl, 0, g + t + .0175f, z, .0085f, .003f, 90, 0); Pin(blk, t + .008f, g, z, .0095f, .018f); Pin(stl, t + .0175f, g, z, .0085f, .003f); Pin(blk, -t - .006f, g, z, .011f, .012f); Lathe(blk, 0, g, z - .017f, t, z - .015f, t * 1.14f, z + .015f, t * 1.14f, z + .017f, t); Lathe(glass, 0, g, b - .004f, r * .97f, b - .004f, 0);
            for (int s = -1; s <= 1; s += 2) { float q = z + s * len * .19f; Hollow(stl, 0, g, q - .008f, q + .008f, t + .0045f, t); Plate(stl, .02f, .003f, .003f, 0, q - .009f, y - .002f, q + .009f, y - .002f, q + .007f, g - t, q - .007f, g - t); Box(stl, 0, y + .003f, q, .03f, .009f, .018f); Pin(brt, .017f, y + .004f, q, .0045f, .006f); }
            m.lenses.Add((new Vector3(0, g, b - .006f), Vector2.one * r * 1.96f, -1, true, Color.black)); m.lenses.Add((new Vector3(0, g, a + .004f), Vector2.one * r * 1.74f, type, true, c)); Sight(g, a);
            if (!open) { m.lenses.RemoveAt(m.lenses.Count - 2); }
        }
        const bool open = false; // la lente delantera taparia la vista al apuntar

        static readonly Color Red = new Color(1, .06f, .03f), Green = new Color(.1f, 1, .15f), Amber = new Color(1, .45f, .03f), Cyan = new Color(.1f, .8f, 1);

        void Upper(Material ma, float z0, float z1, float w = .05f) { Plate(ma, w, .007f, .008f, 0, z0, -.002f, z0, .05f, z0 + .008f, .06f, z1 - .004f, .06f, z1, .054f, z1, -.002f); for (int s = -1; s <= 1; s += 2) { Plate(ma, .004f, .002f, .002f, s * w * .5f, z0 + .02f, .004f, z1 - .015f, .004f, z1 - .025f, .014f, z0 + .03f, .014f); } }
        void Lower(Material ma, float zm = .062f, float w = .044f)
        {
            Plate(ma, w, .005f, .006f, 0, -.13f, .004f, zm + .045f, .004f, zm + .043f, -.068f, zm - .036f, -.062f, zm - .04f, -.032f, -.03f, -.032f, -.09f, -.034f, -.13f, -.016f);
            Pins(-.008f, w * .5f, -.11f, zm + .03f); Pin(stl, w * .5f + .002f, -.016f, -.052f, .006f, .004f); Box(stl, w * .5f + .004f, -.013f, -.045f, .003f, .005f, .018f, -20, 0, 0, .001f); Box(stl, w * .5f + .002f, -.03f, zm - .028f, .004f, .012f, .01f); Box(stl, -w * .5f - .002f, -.018f, zm - .024f, .004f, .022f, .01f);
            for (int i = 0; i < 5; i++) for (int s = -1; s <= 1; s += 2) Box(ma, s * w * .5f, -.05f + i * .007f, zm + .004f, .0022f, .003f, .05f, 0, 0, 0, .0008f);
        }
        void Charging(float z, float y = .056f) { Box(stl, 0, y, z, .038f, .009f, .012f); Box(stl, -.02f, y, z + .004f, .012f, .01f, .016f); }

        Model Make()
        {
            float tip = .6f, ty = .02f; var th = d.id;
            switch (th)
            {
                case "tandem":
                    Upper(body, -.13f, .165f); Lower(body2); Port(.05f, .032f); Rail(-.125f, .455f, .063f); Guard(body, .168f, .46f, .026f, .05f, .056f); Barrel(.026f, .4f, .6f, .0095f, 1); Rod(stl, 0, .05f, .44f, .5f, .006f);
                    Mag(blk, .062f, -.06f, .026f, .16f, .062f, .055f); Grip(-.06f); Trigger(-.03f); Stock(0, body2); Charging(-.135f); Plate(rub, .022f, .006f, .006f, 0, .27f, -.002f, .31f, -.002f, .3f, -.075f, .275f, -.078f); Holo(-.01f, .069f, Red); tip = .64f; ty = .026f; break;
                case "avispa":
                    Plate(body, .048f, .009f, .01f, 0, -.12f, -.02f, -.125f, .045f, -.1f, .06f, .2f, .06f, .23f, .045f, .23f, -.012f, .13f, -.03f, -.05f, -.032f); Port(.06f, .03f, .0245f, .05f); Rail(-.1f, .2f, .063f); Guard(body2, .12f, .235f, .018f, .054f, .05f, 2);
                    Barrel(.024f, .2f, .27f, .009f, 2); Mag(blk, .055f, -.03f, .022f, .2f, .038f, .018f); Grip(-.05f); Trigger(-.022f); Stock(2, blk); Plate(rub, .026f, .007f, .007f, 0, .165f, -.02f, .205f, -.02f, .196f, -.088f, .172f, -.088f); Pin(stl, -.03f, .042f, .15f, .005f, .02f); for (int i = 0; i < 6; i++) Box(dark, .024f, .044f, -.09f + i * .014f, .003f, .014f, .005f, 25, 0, 0, .001f); Reflex(.02f, .068f, Green); tip = .41f; ty = .024f; break;
                case "trueno":
                    Plate(stl, .046f, .008f, .009f, 0, -.12f, -.012f, -.12f, .035f, -.09f, .056f, .13f, .056f, .14f, .046f, .14f, -.022f, .03f, -.034f, -.06f, -.034f); Port(.05f, .026f, .0235f, .07f); Barrel(.036f, .13f, .62f, .0125f, 0); Rod(stl, 0, .004f, .13f, .56f, .0115f); Lathe(brt, 0, .004f, .555f, 0, .555f, .0135f, .558f, .014f, .578f, .014f, .582f, .01f, .582f, 0); Hollow(stl, 0, .036f, .52f, .535f, .017f, .012f); Hollow(stl, 0, .004f, .52f, .535f, .016f, .011f);
                    Guard(wood, .25f, .43f, .003f, .05f, .044f, 0); for (int i = 0; i < 9; i++) Hollow(wood, 0, .003f, .27f + i * .0165f, .277f + i * .0165f, .0262f, .02f); Stock(1, wood); Grip(-.085f, -.026f, wood); Trigger(-.055f, -.03f, .07f); for (int i = 0; i < 4; i++) { Pin(acc, -.031f, .024f, -.02f + i * .034f, .0105f, .05f, 90, 0); Pin(brass, -.031f, -.004f, -.02f + i * .034f, .0112f, .01f, 90, 0); } Box(blk, -.025f, .022f, .03f, .004f, .03f, .14f); Rail(-.06f, .1f, .059f); Reflex(.0f, .064f, Amber); tip = .63f; ty = .036f; break;
                case "horizonte":
                    Plate(body, .05f, .012f, .012f, 0, -.42f, .035f, -.425f, -.075f, -.39f, -.082f, -.27f, -.05f, -.2f, -.03f, -.12f, -.036f, .02f, -.034f, .1f, -.032f, .36f, -.014f, .37f, .01f, .1f, .016f, -.13f, .016f, -.18f, .024f, -.24f, .038f); Plate(rub, .052f, .006f, .006f, 0, -.42f, .037f, -.425f, -.078f, -.442f, -.076f, -.438f, .034f); Box(body2, 0, .044f, -.32f, .036f, .022f, .12f, 0, 0, 0, .009f);
                    Rod(stl, 0, .032f, -.12f, .16f, .0195f); Port(.03f, .036f, .0175f, .08f); Lathe(stl, 0, .032f, .15f, 0, .15f, .0175f, .2f, .0165f, .5f, .0118f, .86f, .0105f, .86f, 0); Barrel(.032f, .8f, .9f, .0105f, 1); for (int i = 0; i < 8; i++) for (int s = -1; s <= 1; s += 2) Box(dark, s * .0118f, .032f, .4f + i * .05f, .003f, .004f, .036f, 0, 0, 0, .001f);
                    Wire(brt, .0052f, .016f, .032f, -.06f, .034f, .026f, -.062f, .05f, .012f, -.066f, .058f, 0, -.07f); Put(Geo.Sphere(), blk, new Vector3(.06f, -.004f, -.071f), Vector3.zero, Vector3.one * .022f); Rod(brt, 0, .032f, -.175f, -.11f, .011f); Plate(blk, .024f, .004f, .004f, 0, .05f, -.03f, .125f, -.03f, .12f, -.09f, .058f, -.094f); Grip(-.115f, -.028f, body); Trigger(-.075f, -.032f, .07f);
                    Rail(-.1f, .15f, .054f); Scope(.03f, .058f, .3f, .026f, 2, Red); for (int s = -1; s <= 1; s += 2) { Wire(stl, .0048f, s * .016f, -.016f, .34f, s * .022f, -.022f, .42f, s * .026f, -.026f, .52f); Rod(rub, s * .026f, -.026f, .515f, .535f, .0075f); } tip = .95f; ty = .032f; break;
                case "tresillo":
                    Plate(body, .05f, .008f, .009f, 0, -.32f, -.055f, -.325f, .045f, -.29f, .058f, .2f, .058f, .22f, .04f, .22f, -.008f, .06f, -.032f, -.04f, -.034f, -.09f, -.034f, -.12f, -.05f); Plate(rub, .052f, .005f, .006f, 0, -.32f, .048f, -.318f, -.058f, -.335f, -.056f, -.337f, .044f); Rail(-.18f, .34f, .062f); Guard(body2, .2f, .35f, .02f, .048f, .054f); for (int i = 0; i < 3; i++) { float a = i * 2.094f + 1.571f; Rod(stl, Mathf.Cos(a) * .0105f, .024f + Mathf.Sin(a) * .0105f, .3f, .43f, .0066f); } Lathe(stl, 0, .024f, .41f, 0, .41f, .022f, .414f, .0235f, .435f, .0235f, .438f, .0215f, .438f, 0); for (int i = 0; i < 3; i++) { float a = i * 2.094f + 1.571f; Rod(dark, Mathf.Cos(a) * .0105f, .024f + Mathf.Sin(a) * .0105f, .436f, .4386f, .005f, .0003f); }
                    Port(-.17f, .03f, .0252f, .06f); Mag(blk, -.17f, -.045f, .026f, .13f, .06f, .035f); Grip(.0f, -.03f); Trigger(.03f, -.03f); Pins(-.012f, .0245f, -.28f, -.08f, .1f); for (int s = -1; s <= 1; s += 2) Plate(acc, .003f, .001f, .001f, s * .0252f, -.09f, .044f, .17f, .044f, .15f, .034f, -.07f, .034f); Scope(.02f, .066f, .17f, .0215f, 3, Red); tip = .445f; ty = .024f; break;
                case "yunque":
                    Plate(body2, .062f, .009f, .01f, 0, -.15f, -.02f, -.155f, .05f, -.12f, .068f, .2f, .068f, .22f, .05f, .22f, -.03f, .05f, -.04f, -.09f, -.036f); Plate(body, .068f, .008f, .008f, 0, -.09f, .062f, -.07f, .08f, .15f, .08f, .165f, .062f); Barrel(.03f, .2f, .68f, .0135f, 1); Hollow(body2, 0, .03f, .22f, .46f, .029f, .024f); for (int i = 0; i < 6; i++) for (int j = 0; j < 8; j++) { float a = j * .785f; Box(dark, Mathf.Cos(a) * .0288f, .03f + Mathf.Sin(a) * .0288f, .245f + i * .037f, .0025f, .01f, .022f, 0, 0, a * Mathf.Rad2Deg, .0008f); } Rod(stl, 0, -.004f, .22f, .56f, .0085f);
                    Box(blk, -.012f, -.1f, .06f, .115f, .12f, .14f, 0, 0, 0, .012f); for (int i = 0; i < 4; i++) Box(blk, -.071f, -.1f, .015f + i * .03f, .005f, .095f, .009f, 0, 0, 0, .002f); for (int i = 0; i < 9; i++) { float t = i / 8f; Pin(brass, -.05f + t * .016f, -.035f + t * .06f, .06f, .0062f, .056f, 0, 0); Pin(stl, -.05f + t * .016f, -.035f + t * .06f, .092f, .0035f, .018f, 0, 0); }
                    Port(.05f, .03f, .0315f, .075f); Grip(-.08f, -.032f); Trigger(-.05f); Stock(1, blk); Wire(stl, .0055f, 0, .08f, .1f, .02f, .12f, .11f, .02f, .135f, .15f, .02f, .12f, .2f, 0, .08f, .205f); Pin(rub, .02f, .134f, .155f, .009f, .07f, 0, 0); for (int s = -1; s <= 1; s += 2) { Wire(stl, .005f, s * .014f, .0f, .5f, s * .03f, -.01f, .42f, s * .034f, -.014f, .3f); } Rail(-.08f, .06f, .083f); Dot(-.02f, .087f, Red); tip = .72f; ty = .03f; break;
                case "cometa":
                    Hollow(body, 0, .03f, -.32f, .5f, .058f, .05f); Lathe(body2, 0, .03f, -.42f, .05f, -.42f, .078f, -.415f, .08f, -.33f, .06f, -.32f, .0595f, -.32f, .05f, -.42f, .06f); Lathe(body2, 0, .03f, .48f, .05f, .48f, .062f, .53f, .071f, .56f, .073f, .565f, .071f, .565f, .055f, .48f, .05f); for (int i = 0; i < 5; i++) Hollow(stl, 0, .03f, -.24f + i * .15f, -.228f + i * .15f, .0605f, .055f);
                    Lathe(acc, 0, .03f, .36f, .045f, .5f, .045f, .545f, .036f, .6f, .012f, .61f, 0); Box(rub, 0, -.03f, .08f, .05f, .012f, .22f, 0, 0, 0, .004f); Grip(-.02f, -.034f); Trigger(.012f, -.034f); Plate(rub, .03f, .008f, .008f, 0, .22f, -.028f, .262f, -.028f, .254f, -.12f, .226f, -.12f); Box(blk, -.066f, .06f, .06f, .03f, .06f, .11f, 0, 0, 0, .006f); Box(glow, -.066f, .08f, .004f, .018f, .01f, .002f, 0, 0, 0, .0005f); for (int s = -1; s <= 1; s += 2) Plate(acc, .004f, .001f, .001f, s * .0595f, -.18f, .05f, .3f, .05f, .27f, .036f, -.15f, .036f); Rail(-.05f, .1f, .092f); Holo(.02f, .096f, Amber); tip = .6f; ty = .03f; break;
                case "aguja":
                    Plate(body, .052f, .01f, .011f, 0, -.3f, -.06f, -.31f, .03f, -.27f, .056f, .12f, .056f, .19f, .04f, .19f, -.02f, .06f, -.036f, -.05f, -.034f, -.1f, -.036f, -.16f, -.012f, -.22f, -.02f); Plate(rub, .054f, .005f, .006f, 0, -.3f, .034f, -.29f, -.064f, -.31f, -.06f, -.32f, .03f);
                    for (int s = -1; s <= 1; s += 2) { Plate(body2, .013f, .003f, .003f, s * .019f, .17f, .05f, .6f, .036f, .64f, .024f, .62f, .008f, .17f, -.012f); for (int i = 0; i < 7; i++) { Plate(stl, .018f, .002f, .002f, s * .0195f, .2f + i * .056f, .05f - i * .002f, .216f + i * .056f, .05f - i * .002f, .222f + i * .056f, -.012f + i * .003f, .206f + i * .056f, -.012f + i * .003f); } Box(glow, s * .0268f, .016f, -.02f, .002f, .006f, .16f, 0, 0, 0, .0006f); Wire(acc, .0036f, s * .02f, -.01f, .02f, s * .034f, -.026f, .1f, s * .03f, -.014f, .22f, s * .026f, -.004f, .3f); }
                    Rod(glow, 0, .02f, .18f, .6f, .0045f); Rod(brt, 0, .02f, .16f, .26f, .0095f); for (int i = 0; i < 6; i++) Hollow(brass, 0, .02f, .19f + i * .014f, .198f + i * .014f, .013f, .009f); Box(blk, 0, -.052f, .075f, .034f, .05f, .07f, 0, 0, 0, .005f); Box(glow, .0175f, -.052f, .075f, .002f, .03f, .012f, 0, 0, 0, .0005f); Box(glow, -.0175f, -.052f, .075f, .002f, .03f, .012f, 0, 0, 0, .0005f); Grip(-.06f, -.03f); Trigger(-.03f, -.03f); Rail(-.12f, .12f, .059f); Scope(.0f, .063f, .19f, .022f, 2, Cyan); tip = .65f; break;
                case "soplete":
                    Plate(body, .056f, .011f, .012f, 0, -.16f, -.02f, -.165f, .035f, -.13f, .058f, .12f, .058f, .19f, .046f, .2f, -.006f, .1f, -.034f, -.06f, -.036f); for (int i = 0; i < 6; i++) Hollow(stl, 0, .024f, .2f + i * .017f, .211f + i * .017f, .034f - i * .0018f, .012f); Hollow(stl, 0, .024f, .19f, .36f, .014f, .01f); Lathe(brass, 0, .024f, .33f, .012f, .33f, .02f, .345f, .024f, .39f, .017f, .392f, .013f, .33f, .012f); Rod(glow, 0, .024f, .3f, .38f, .0075f);
                    Lathe(acc, 0, -.11f, -.03f, 0, -.03f, .02f, -.015f, .036f, .13f, .036f, .15f, .022f, .155f, .012f, .175f, .012f, .175f, 0); Hollow(stl, 0, -.11f, .0f, .01f, .038f, .035f); Hollow(stl, 0, -.11f, .1f, .11f, .038f, .035f); Wire(brass, .0042f, 0, -.108f, .17f, .02f, -.09f, .2f, .03f, -.05f, .2f, .024f, -.01f, .18f); Wire(stl, .004f, 0, -.036f, .02f, 0, -.056f, .02f, 0, -.075f, .02f); Pin(brt, .031f, .026f, .03f, .017f, .006f); Pin(dark, .0345f, .026f, .03f, .0145f, .001f); Box(glow, .0352f, .03f, .03f, .001f, .012f, .0018f, 30, 0, 0, .0002f); Grip(-.09f, -.032f); Trigger(-.06f, -.032f); Stock(2, blk); Irons(-.09f, .15f, .056f, .03f); tip = .4f; ty = .024f; break;
                case "rebote":
                    Plate(body2, .044f, .007f, .008f, 0, -.2f, -.05f, -.21f, .02f, -.17f, .036f, .4f, .026f, .44f, .008f, .4f, -.014f, .05f, -.034f, -.09f, -.034f, -.14f, -.022f); Put(LatheMesh(new[] { -.016f, 0, -.016f, .088f, -.01f, .096f, .01f, .096f, .016f, .088f, .016f, 0 }), body, new Vector3(0, .05f, .1f), new Vector3(90, 0, 0), Vector3.one); Put(LatheMesh(new[] { -.019f, 0, -.019f, .06f, -.017f, .062f, .017f, .062f, .019f, .06f, .019f, 0 }), blk, new Vector3(0, .05f, .1f), new Vector3(90, 0, 0), Vector3.one); Put(LatheMesh(new[] { -.021f, 0, -.021f, .02f, .021f, .02f, .021f, 0 }), brt, new Vector3(0, .05f, .1f), new Vector3(90, 0, 0), Vector3.one); for (int i = 0; i < 12; i++) { float a = i * .5236f; Box(glow, Mathf.Cos(a) * .078f, .0665f, .1f + Mathf.Sin(a) * .078f, .008f, .002f, .008f, 0, -a * 57.3f, 0, .0005f); }
                    for (int s = -1; s <= 1; s += 2) { Plate(body, .009f, .003f, .003f, s * .046f, .17f, .062f, .44f, .044f, .47f, .03f, .44f, .02f, .17f, .034f); Box(stl, s * .034f, .036f, .4f, .026f, .012f, .02f); } Grip(-.06f, -.03f); Trigger(-.03f, -.03f); Plate(rub, .03f, .008f, .008f, 0, .24f, -.02f, .285f, -.018f, .276f, -.085f, .25f, -.088f); Rail(-.14f, -.01f, .038f); Dot(-.075f, .042f, Green); tip = .48f; ty = .045f; break;
                case "colibri":
                    Plate(wood, .04f, .009f, .01f, 0, -.32f, -.06f, -.325f, .02f, -.2f, .02f, -.1f, .024f, .42f, .024f, .44f, .008f, .3f, -.012f, .05f, -.03f, -.1f, -.032f, -.16f, -.02f, -.24f, -.05f); Box(stl, 0, .027f, .18f, .014f, .007f, .48f); Box(dark, 0, .031f, .18f, .005f, .002f, .46f, 0, 0, 0, .0005f); Rod(brt, 0, .036f, .08f, .47f, .0032f); Lathe(acc, 0, .036f, .47f, .0065f, .5f, 0); for (int i = 0; i < 3; i++) Box(acc, 0, .036f, .11f, .0012f, .024f, .034f, 0, 0, i * 120, .0003f);
                    for (int s = -1; s <= 1; s += 2) { Wire(stl, .0085f, s * .015f, .012f, .41f, s * .1f, .012f, .43f, s * .18f, .012f, .4f, s * .235f, .012f, .33f); Wire(body, .0105f, s * .05f, .012f, .422f, s * .1f, .012f, .43f, s * .15f, .012f, .416f); Put(LatheMesh(new[] { -.006f, 0, -.006f, .021f, -.003f, .019f, .003f, .019f, .006f, .021f, .006f, 0 }), brt, new Vector3(s * .238f, .012f, .325f), new Vector3(90, 0, 0), Vector3.one); Wire(rub, .0016f, s * .238f, .014f, .306f, s * .12f, .03f, .2f, 0, .035f, .1f); Wire(rub, .0014f, s * .238f, .01f, .344f, 0, .006f, .36f, -s * .22f, .01f, .32f); }
                    Box(stl, 0, .01f, .41f, .05f, .03f, .04f); Wire(stl, .005f, .02f, .0f, .43f, .03f, -.01f, .49f, 0, -.016f, .52f, -.03f, -.01f, .49f, -.02f, 0, .43f); Grip(-.05f, -.028f); Trigger(-.02f, -.028f); Rail(-.11f, .06f, .034f); Scope(-.03f, .038f, .16f, .02f, 3, Red); tip = .5f; ty = .036f; break;
                case "martillo":
                    Upper(body, -.14f, .2f, .054f); Lower(body2, .07f, .048f); Port(.06f, .032f, .0275f, .075f); Rail(-.13f, .3f, .063f); Guard(wood, .2f, .46f, .02f, .052f, .056f, 4); Barrel(.026f, .44f, .72f, .0105f, 1); Rod(stl, 0, .048f, .44f, .56f, .0075f); Box(stl, 0, .038f, .55f, .022f, .034f, .024f); Mag(stl, .07f, -.062f, .029f, .11f, .078f, .014f); Grip(-.07f, -.03f, wood); Trigger(-.04f); Stock(1, wood); Pin(brt, .036f, .034f, .1f, .0055f, .024f); Scope(.03f, .068f, .22f, .023f, 3, Amber); tip = .765f; ty = .026f; break;
                case "tormenta":
                    for (int i = 0; i < 6; i++) { float a = i * 1.0472f; Rod(stl, Mathf.Cos(a) * .03f, .02f + Mathf.Sin(a) * .03f, .14f, .66f, .0095f); Rod(dark, Mathf.Cos(a) * .03f, .02f + Mathf.Sin(a) * .03f, .655f, .6606f, .0062f, .0003f); } for (int i = 0; i < 3; i++) Lathe(i == 2 ? body : stl, 0, .02f, .22f + i * .2f, 0, .22f + i * .2f, .043f, .224f + i * .2f, .0455f, .24f + i * .2f, .0455f, .244f + i * .2f, .043f, .244f + i * .2f, 0); Rod(brt, 0, .02f, .1f, .68f, .009f);
                    Lathe(body, 0, .02f, -.2f, 0, -.2f, .05f, -.185f, .062f, .1f, .062f, .13f, .05f, .15f, .05f, .15f, 0); for (int i = 0; i < 10; i++) { float a = i * .628f; Box(dark, Mathf.Cos(a) * .0615f, .02f + Mathf.Sin(a) * .0615f, -.09f, .004f, .009f, .12f, 0, 0, a * 57.3f, .001f); } Box(body2, .075f, .0f, -.05f, .06f, .07f, .14f, 0, 0, 0, .012f); Lathe(blk, -.01f, -.105f, -.06f, 0, -.06f, .066f, -.05f, .075f, .1f, .075f, .11f, .066f, .11f, 0); for (int i = 0; i < 8; i++) { float t = i / 7f; Pin(brass, .02f + .055f * Mathf.Sin(t * 2.4f), -.07f + t * .06f, .03f, .0065f, .06f, 0, 0); } Wire(stl, .008f, 0, .078f, -.1f, 0, .13f, -.08f, 0, .14f, .0f, 0, .13f, .08f, 0, .078f, .1f); Pin(rub, 0, .14f, 0, .013f, .1f, 0, 0); Grip(-.1f, -.04f); Trigger(-.07f, -.04f); Box(glow, -.0625f, .03f, .02f, .003f, .008f, .07f, 0, 0, 0, .001f); Irons(.1f, .5f, .062f, .02f); m.sight.y = .19f; m.sight.z = -.06f; tip = .68f; break;
                case "centella":
                    Plate(body, .05f, .009f, .01f, 0, -.33f, -.075f, -.34f, .03f, -.3f, .056f, .18f, .056f, .27f, .036f, .28f, .0f, .16f, -.03f, .07f, -.036f, .0f, -.034f, -.06f, -.04f, -.12f, -.062f); Plate(body2, .054f, .006f, .006f, 0, -.28f, .0f, -.27f, .03f, .05f, .03f, .09f, .012f, .05f, -.002f, -.1f, -.01f); Plate(rub, .052f, .005f, .006f, 0, -.332f, .034f, -.322f, -.079f, -.34f, -.076f, -.352f, .03f); Port(-.19f, .036f, .0255f, .06f); Mag(blk, -.17f, -.055f, .027f, .12f, .064f, .03f); Barrel(.024f, .26f, .4f, .0095f, 1); Rail(-.16f, .2f, .06f); Plate(rub, .03f, .008f, .008f, 0, .17f, -.024f, .215f, -.012f, .2f, -.075f, .168f, -.08f); Grip(.02f, -.032f); Trigger(.05f, -.032f, .07f); for (int s = -1; s <= 1; s += 2) { Box(glow, s * .0275f, .016f, -.03f, .002f, .004f, .09f, 0, 0, 0, .0005f); Pins(-.012f, .0245f, -.29f, -.06f); } Holo(.0f, .064f, Cyan); tip = .44f; ty = .024f; break;
                case "trencito":
                {
                    // Tren de juguete: caldera roja, cabina azul, chimenea y ruedas amarillas
                    Material red = sk.id == 0 ? Anatomy.Fin(Pal.C(0xD8433B), 0, .7f, .1f) : body, blue = sk.id == 0 ? Anatomy.Fin(Pal.C(0x3A78C9), 0, .7f, .1f) : body2, yel = Anatomy.Fin(Pal.C(0xF0B92F), 0, .7f, .1f), crm = Anatomy.Fin(Pal.C(0xF1ECDF), 0, .5f, .1f);
                    Hollow(red, 0, .03f, -.02f, .34f, .05f, .036f); for (int i = 0; i < 3; i++) Hollow(yel, 0, .03f, .02f + i * .12f, .036f + i * .12f, .0535f, .036f); Hollow(blk, 0, .03f, .33f, .352f, .056f, .036f); Box(blue, 0, .05f, -.1f, .09f, .13f, .16f, 0, 0, 0, .008f); Box(yel, 0, .121f, -.1f, .11f, .014f, .19f, 0, 0, 0, .005f); for (int s = -1; s <= 1; s += 2) { Box(dark, s * .0455f, .07f, -.1f, .002f, .05f, .08f); for (int i = 0; i < 4; i++) { float z = -.14f + i * .12f, r = i < 1 ? .042f : .032f; Pin(yel, s * .058f, -.03f, z, r, .018f, 0, 90); Pin(red, s * .066f, -.03f, z, r * .45f, .01f, 0, 90); } Box(stl, s * .072f, -.03f, .1f, .006f, .01f, .27f); }
                    Pin(blk, 0, .1f, .25f, .015f, .07f, 90, 0); Pin(yel, 0, .138f, .25f, .024f, .02f, 90, 0); Pin(brass, 0, .092f, .13f, .014f, .03f, 90, 0); Box(crm, 0, -.02f, -.25f, .035f, .06f, .16f, -6, 0, 0, .01f); Box(rub, 0, -.028f, -.335f, .04f, .09f, .02f); Grip(-.03f, -.06f); Trigger(.01f, -.055f); Irons(-.02f, .3f, .13f, .014f); tip = .36f; ty = .03f; break;
                }
                case "dardita":
                {
                    // Pistola de dardos de espuma: plastico de colores y punta naranja
                    Material pl = sk.id == 0 ? Anatomy.Fin(Pal.C(0x2F7FD6), 0, .6f, .1f) : body, wh = sk.id == 0 ? Anatomy.Fin(Pal.C(0xF1ECDF), 0, .6f, .1f) : body2, org = Anatomy.Fin(Pal.C(0xFF7A1F), 0, .5f, .1f), foam = Anatomy.Fin(Pal.C(0xF0B92F), 0, .1f, 0);
                    Plate(pl, .044f, .008f, .01f, 0, -.09f, -.004f, -.09f, .056f, -.06f, .068f, .17f, .068f, .18f, .05f, .18f, .004f, .07f, -.012f); Plate(wh, .048f, .006f, .006f, 0, -.05f, .02f, -.04f, .046f, .13f, .046f, .14f, .026f); Hollow(org, 0, .04f, .17f, .25f, .024f, .013f); Rod(foam, 0, .04f, .2f, .262f, .012f); Lathe(pl, 0, .002f, .06f, 0, .06f, .044f, .066f, .046f, .12f, .044f, .126f, 0); for (int i = 0; i < 6; i++) { float a = i * 1.0472f; Rod(foam, Mathf.Cos(a) * .029f, .002f + Mathf.Sin(a) * .029f, .11f, .15f, .0105f, .002f); Rod(org, Mathf.Cos(a) * .029f, .002f + Mathf.Sin(a) * .029f, .148f, .158f, .011f, .002f); } Grip(-.045f, -.014f); Trigger(-.012f, -.02f); Irons(-.05f, .15f, .072f, .012f); tip = .265f; ty = .04f; break;
                }
                case "papelon":
                {
                    // Todo de casa: tubos de carton, cinta, un rollo de papel como cargador y gomas elasticas.
                    bool own = sk.id == 0; Material card = own ? Anatomy.Fin(Pal.C(0xB48A58), 0, .12f, .1f) : body, card2 = own ? Anatomy.Fin(Pal.C(0x9A7345), 0, .1f, .1f) : body2, seam = Anatomy.Fin(Pal.C(0x7C5A34), 0, .08f, 0), paper = Anatomy.Fin(Pal.C(0xF3F0E8), 0, .08f, 0), tape = Anatomy.Fin(Pal.C(0x9FA5A8), .1f, .5f, .1f), band = Anatomy.Fin(Pal.C(0xB8402E), 0, .35f, 0);
                    void Tube(Material q, float y, float z0, float z1, float r) { Hollow(q, 0, y, z0, z1, r, r - .0032f); int n = Mathf.Max(8, Mathf.RoundToInt((z1 - z0) / .009f)); var h = new float[(n + 1) * 3]; for (int i = 0; i <= n; i++) { float t = i / (float)n, a = t * (z1 - z0) / .052f * Mathf.PI * 2 + z0 * 40; h[i * 3] = Mathf.Cos(a) * r; h[i * 3 + 1] = y + Mathf.Sin(a) * r; h[i * 3 + 2] = Mathf.Lerp(z0 + .001f, z1 - .001f, t); } Wire(seam, .0007f, h); }
                    void Tape(float y, float z, float r, float w) { Hollow(tape, 0, y, z - w / 2, z + w / 2, r + .0012f, r - .002f); Box(tape, r * .55f, y - r * .86f, z, .016f, .0014f, w * .96f, 0, 0, -28, .0004f); }
                    for (int i = 0; i < 7; i++) Tube(i % 2 == 0 ? card : card2, .03f, .06f + i * .115f, .182f + i * .115f, i % 2 == 0 ? .0225f : .0208f); for (int i = 1; i < 7; i++) Tape(.03f, .063f + i * .115f, .0228f, i % 3 == 0 ? .034f : .02f); Rod(dark, 0, .03f, .1f, .12f, .0185f);
                    Tube(card2, .022f, -.13f, .1f, .031f); Tape(.022f, .078f, .0314f, .03f); Tape(.022f, -.1f, .0314f, .024f); Rod(dark, 0, .022f, -.128f, -.12f, .0275f);
                    Plate(card, .03f, .003f, .003f, 0, -.12f, .044f, -.12f, -.004f, -.2f, -.018f, -.4f, -.078f, -.415f, -.072f, -.41f, .042f, -.3f, .03f); for (int i = 0; i < 3; i++) Plate(card2, .0325f, .001f, .001f, 0, -.19f - i * .062f, .034f, -.187f - i * .062f, .034f, -.187f - i * .062f, -.014f - i * .018f, -.19f - i * .062f, -.014f - i * .018f); Plate(tape, .033f, .002f, .002f, 0, -.385f, .042f, -.384f, -.075f, -.418f, -.074f, -.413f, .044f);
                    // El rollo, atravesado bajo el tubo, con la hoja colgando
                    Vector3 rc = new Vector3(0, -.052f, .045f); Put(LatheMesh(new[] { -.042f, .019f, -.042f, .046f, -.04f, .048f, .04f, .048f, .042f, .046f, .042f, .019f, -.042f, .019f }), paper, rc, new Vector3(0, 90, 0), Vector3.one); Put(LatheMesh(new[] { -.044f, .0165f, -.044f, .0195f, .044f, .0195f, .044f, .0165f, -.044f, .0165f }), card2, rc, new Vector3(0, 90, 0), Vector3.one); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) Put(LatheMesh(new[] { 0f, .0245f + i * .0055f, .0004f, .0245f + i * .0055f, .0004f, .0251f + i * .0055f, 0f, .0251f + i * .0055f }), seam, rc + Vector3.right * s * .0421f, new Vector3(0, s * 90, 0), Vector3.one);
                    Plate(paper, .082f, .0004f, .0004f, 0, .0915f, -.05f, .0935f, -.05f, .0945f, -.09f, .1f, -.13f, .098f, -.165f, .0962f, -.165f, .098f, -.13f, .0925f, -.09f); Box(seam, 0, -.112f, .098f, .078f, .0006f, .0012f, 0, 0, 0, .0001f); for (int s = -1; s <= 1; s += 2) Wire(band, .0022f, s * .036f, .03f, .045f, s * .05f, -.01f, .045f, s * .05f, -.052f, .045f, s * .02f, -.052f, .045f);
                    // Mira: otro tubo sujeto con gomas
                    Tube(card, .092f, -.09f, .06f, .0205f); Tube(card2, .092f, .05f, .12f, .0245f); Tape(.092f, .054f, .0248f, .016f); for (int i = 0; i < 2; i++) { float z = -.05f + i * .08f; Hollow(band, 0, .092f, z - .003f, z + .003f, .0226f, .02f); Box(card2, 0, .062f, z, .018f, .026f, .02f, 0, 0, 0, .002f); } m.lenses.Add((new Vector3(0, .092f, .1f), Vector2.one * .042f, 2, true, Red)); Sight(.092f, -.09f);
                    Grip(-.075f, -.008f, card); Trigger(-.045f, -.008f, .05f); Wire(paper, .0026f, .012f, .03f, .86f, .03f, .0f, .866f, .026f, -.04f, .864f, .034f, -.07f, .87f); tip = .875f; ty = .03f; break;
                }
                case "chispa": Pistol(body, body2, .19f, .0f); Reflex(-.005f, .05f, Red); tip = .235f; ty = .03f; break;
                case "sentencia":
                    Plate(stl, .032f, .006f, .007f, 0, -.075f, -.005f, -.06f, .04f, -.03f, .056f, .075f, .056f, .08f, -.008f, .045f, -.024f, -.035f, -.026f); Box(dark, 0, .018f, .028f, .036f, .052f, .062f); Lathe(body, 0, .018f, -.002f, 0, -.002f, .026f, .002f, .0285f, .05f, .0285f, .058f, .024f, .058f, 0); for (int i = 0; i < 6; i++) { float a = i * 1.0472f + .52f; Rod(dark, Mathf.Cos(a) * .0275f, .018f + Mathf.Sin(a) * .0275f, .012f, .06f, .0055f, .002f); float b = i * 1.0472f; Rod(brass, Mathf.Cos(b) * .0175f, .018f + Mathf.Sin(b) * .0175f, -.0045f, .0f, .0072f, .001f); }
                    Barrel(.036f, .06f, .29f, .0125f, 0); Plate(stl, .021f, .004f, .005f, 0, .07f, .05f, .285f, .05f, .29f, .04f, .285f, .012f, .27f, .004f, .07f, .004f); for (int i = 0; i < 5; i++) Box(dark, 0, .053f, .1f + i * .034f, .007f, .004f, .02f, 0, 0, 0, .001f); Rod(brt, 0, .012f, .07f, .16f, .0045f); Plate(stl, .01f, .003f, .003f, 0, -.062f, .03f, -.05f, .058f, -.072f, .07f, -.088f, .066f, -.078f, .054f); Plate(wood, .036f, .01f, .011f, 0, -.07f, .0f, -.025f, -.022f, -.03f, -.05f, -.052f, -.125f, -.1f, -.118f, -.09f, -.06f, -.088f, -.02f); Pin(brass, .018f, -.06f, -.066f, .006f, .003f); Pin(brass, -.018f, -.06f, -.066f, .006f, .003f); Trigger(-.03f, -.024f, .058f); Plate(acc, .004f, .001f, .001f, 0, .265f, .05f, .285f, .05f, .282f, .066f, .275f, .066f); Box(stl, -.007f, .061f, -.03f, .006f, .012f, .012f); Box(stl, .007f, .061f, -.03f, .006f, .012f, .012f); Sight(.065f, -.03f); tip = .3f; ty = .036f; break;
                case "gemelas":
                    Pistol(body, body2, .17f, 0); Pistol(body2, body, .17f, -.3f); Irons(-.045f, .15f, .046f, .012f); Mag(blk, -.045f, -.13f, .022f, .06f, .034f, 0, -.02f); tip = .215f; ty = .03f; break;
                case "mordisco":
                    for (int s = -1; s <= 1; s += 2) { Lathe(stl, s * .0155f, .034f, .02f, 0, .02f, .0155f, .27f, .0145f, .272f, .0135f, .272f, .0108f, .2f, .0108f, .2f, 0); Plate(brt, .008f, .003f, .003f, s * .012f, -.062f, .032f, -.05f, .058f, -.066f, .066f, -.08f, .06f, -.074f, .04f); } Box(stl, 0, .05f, .14f, .008f, .005f, .24f, 0, 0, 0, .001f); Pin(brass, 0, .056f, .262f, .003f, .006f, 90, 0);
                    Plate(body, .05f, .009f, .01f, 0, -.075f, -.004f, -.06f, .038f, -.03f, .05f, .03f, .05f, .035f, -.012f, .0f, -.03f, -.05f, -.03f); for (int s = -1; s <= 1; s += 2) { Pin(brass, s * .0245f, .012f, -.02f, .011f, .003f); Pin(brass, s * .0245f, -.004f, .02f, .006f, .003f); } Plate(wood, .05f, .011f, .012f, 0, .038f, .022f, .17f, .022f, .19f, .012f, .16f, -.012f, .04f, -.018f); for (int i = 0; i < 7; i++) for (int s = -1; s <= 1; s += 2) Box(dark, s * .0245f, .004f, .06f + i * .013f, .002f, .016f, .003f, 30, 0, 0, .0005f); Plate(wood, .038f, .011f, .012f, 0, -.07f, .008f, -.03f, -.026f, -.045f, -.06f, -.085f, -.125f, -.128f, -.108f, -.108f, -.055f, -.092f, -.012f); Trigger(-.04f, -.026f, .06f); Wire(brt, .0024f, 0, -.022f, .0f, 0, -.036f, .004f, 0, -.045f, .0f); Sight(.064f, -.04f); tip = .275f; ty = .034f; break;
                case "canica":
                    Plate(body2, .046f, .008f, .009f, 0, -.12f, -.01f, -.12f, .04f, -.09f, .056f, .06f, .056f, .07f, -.03f, -.04f, -.034f); Lathe(body, 0, .014f, .05f, 0, .05f, .05f, .056f, .056f, .125f, .056f, .131f, .05f, .131f, 0); for (int i = 0; i < 6; i++) { float a = i * 1.0472f; Rod(dark, Mathf.Cos(a) * .034f, .014f + Mathf.Sin(a) * .034f, .12f, .132f, .0145f, .001f); Rod(acc, Mathf.Cos(a) * .034f, .014f + Mathf.Sin(a) * .034f, .115f, .134f, .012f, .006f); Box(dark, Mathf.Cos(a + .52f) * .0555f, .014f + Mathf.Sin(a + .52f) * .0555f, .09f, .004f, .012f, .05f, 0, 0, (a + .52f) * 57.3f, .001f); } Rod(stl, 0, .014f, .04f, .16f, .009f); Hollow(stl, 0, .048f, .13f, .33f, .0245f, .02f); Hollow(blk, 0, .048f, .31f, .335f, .0275f, .02f); Box(stl, 0, .012f, .15f, .02f, .05f, .02f); Guard(blk, .16f, .27f, .02f, .036f, .024f, 2); Grip(-.07f, -.03f); Trigger(-.04f, -.03f); Stock(2, blk); Rail(-.1f, .04f, .059f); Reflex(-.04f, .063f, Amber); tip = .345f; ty = .048f; break;
                case "relampago":
                    Plate(body, .036f, .006f, .007f, 0, -.09f, .002f, -.092f, .046f, -.08f, .052f, .15f, .052f, .16f, .04f, .16f, -.004f, .06f, -.02f, -.02f, -.022f); Barrel(.026f, .15f, .2f, .008f, 1); Mag(blk, .035f, -.018f, .02f, .17f, .032f, .012f); Grip(-.045f, -.02f); Trigger(-.02f, -.02f, .05f); Port(.04f, .03f, .0182f, .045f); for (int i = 0; i < 5; i++) for (int s = -1; s <= 1; s += 2) Box(dark, s * .018f, .03f, -.08f + i * .009f, .002f, .024f, .004f, 15, 0, 0, .0005f); Wire(stl, .0045f, .012f, .03f, -.09f, .012f, .03f, -.22f, .012f, -.03f, -.24f); Wire(stl, .0045f, -.012f, .03f, -.09f, -.012f, .03f, -.22f, -.012f, -.03f, -.24f); Box(rub, 0, -.0f, -.24f, .034f, .07f, .01f); Rail(-.06f, .13f, .055f); Reflex(.0f, .059f, Cyan); tip = .24f; ty = .026f; break;
                case "bengala":
                    Plate(body, .036f, .008f, .009f, 0, -.07f, -.01f, -.06f, .046f, -.02f, .06f, .05f, .056f, .05f, -.012f, .0f, -.026f); Lathe(acc, 0, .026f, .04f, 0, .04f, .027f, .046f, .029f, .2f, .027f, .204f, .031f, .222f, .031f, .225f, .029f, .225f, .02f, .1f, .02f, .1f, 0); for (int i = 0; i < 3; i++) Hollow(stl, 0, .026f, .08f + i * .036f, .088f + i * .036f, .0305f, .026f); Plate(stl, .01f, .003f, .003f, 0, -.056f, .04f, -.044f, .066f, -.064f, .076f, -.08f, .07f, -.07f, .056f); Grip(-.035f, -.014f); Trigger(-.008f, -.02f, .056f); for (int i = 0; i < 3; i++) { Pin(acc, .025f, .0f + i * .001f, -.03f + i * .026f, .009f, .04f, 90, 0); Pin(brass, .025f, -.02f, -.03f + i * .026f, .0095f, .008f, 90, 0); } Irons(-.03f, .19f, .056f, .012f); tip = .23f; ty = .026f; break;
                default: tip = Melee(); ty = 0; break;
            }
            m.tip = new Vector3(0, ty, tip);
            foreach (var kv in bag) { var me = new Mesh { name = d.id, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; me.CombineMeshes(kv.Value.ToArray(), true, true); m.parts.Add((me, kv.Key)); }
            return m;
        }

        void Pistol(Material slide, Material frame, float l, float x)
        {
            int keep = 0; var before = new Dictionary<Material, int>(); foreach (var kv in bag) before[kv.Key] = kv.Value.Count;
            Plate(slide, .027f, .004f, .006f, 0, -.075f, .014f, -.078f, .042f, -.07f, .049f, l + .01f, .049f, l + .02f, .04f, l + .02f, .014f); Plate(frame, .025f, .005f, .006f, 0, -.085f, .012f, -.07f, .016f, l + .012f, .016f, l + .01f, -.008f, .055f, -.01f, .04f, -.022f, -.03f, -.024f, -.07f, -.004f);
            for (int i = 0; i < 7; i++) for (int s = -1; s <= 1; s += 2) { Box(dark, s * .0134f, .031f, -.068f + i * .0065f, .0015f, .024f, .0028f, 14, 0, 0, .0004f); if (i < 4) Box(dark, s * .0134f, .031f, l - .03f + i * .0065f, .0015f, .024f, .0028f, 14, 0, 0, .0004f); }
            Box(dark, .009f, .043f, .035f, .012f, .014f, .045f, 0, 0, 0, .001f); Box(brt, .0085f, .0425f, .035f, .012f, .0135f, .042f, 0, 0, 0, .001f); Lathe(brt, 0, .033f, l - .02f, 0, l - .02f, .0072f, l + .026f, .0072f, l + .028f, .0066f, l + .028f, .0048f, l, .0048f, l, 0); Rail(l - .06f, l + .005f, -.008f, frame);
            Grip(-.035f, -.014f, rub); Trigger(-.012f, -.02f, .056f); Box(blk, 0, -.13f, -.075f, .034f, .012f, .05f, 12, 0, 0, .004f); Box(stl, .014f, .013f, -.02f, .003f, .005f, .034f, 0, 0, 0, .001f); Pin(stl, -.0135f, -.02f, -.006f, .005f, .003f); Pins(.005f, .0122f, -.05f, .045f); Plate(stl, .007f, .002f, .002f, 0, -.074f, .024f, -.073f, .044f, -.084f, .047f, -.087f, .038f);
            _ = keep; if (x != 0) foreach (var kv in bag) { before.TryGetValue(kv.Key, out int b); for (int i = b; i < kv.Value.Count; i++) { var c = kv.Value[i]; c.transform = Matrix4x4.Translate(Vector3.right * x) * c.transform; kv.Value[i] = c; } }
        }

        void Wrap(Material ma, float z0, float z1, float r, int n) { for (int i = 0; i < n; i++) { float z = Mathf.Lerp(z0, z1, (i + .5f) / n); Lathe(ma, 0, 0, z - (z1 - z0) / n * .5f, r * .86f, z, r, z + (z1 - z0) / n * .5f, r * .86f); } }
        /// Hoja con filo: contorno (z,y) y nervio central.
        void Blade(float w, params float[] zy) { Plate(sk.id == 0 ? brt : body, w, .0085f, w * .5f - .0006f, 0, zy); }

        float Melee()
        {
            switch (d.id)
            {
                case "filo":
                    Rod(stl, 0, 0, -.13f, .05f, .012f); Wrap(rub, -.12f, .045f, .0165f, 11); Lathe(brass, 0, 0, -.165f, 0, -.165f, .012f, -.155f, .021f, -.14f, .021f, -.13f, .013f, -.13f, 0); Plate(brass, .024f, .005f, .006f, 0, .05f, -.085f, .062f, -.09f, .078f, -.07f, .072f, -.02f, .072f, .02f, .078f, .07f, .062f, .09f, .05f, .085f, .05f, .02f, .05f, -.02f);
                    Blade(.013f, .07f, -.03f, .75f, -.024f, .93f, 0, .75f, .024f, .07f, .03f); Plate(dark, .0145f, .002f, .002f, 0, .09f, -.006f, .6f, -.004f, .62f, 0, .6f, .004f, .09f, .006f); for (int s = -1; s <= 1; s += 2) Box(glow, s * .0072f, 0, .34f, .0012f, .003f, .46f, 0, 0, 0, .0003f); return .92f;
                case "mazo":
                    Rod(wood, 0, 0, -.18f, .5f, .017f); Wrap(rub, -.17f, .06f, .021f, 12); Put(LatheMesh(new[] { -.17f, 0, -.17f, .06f, -.16f, .072f, -.12f, .072f, -.115f, .062f, .115f, .062f, .12f, .072f, .16f, .072f, .17f, .06f, .17f, 0 }), stl, new Vector3(0, 0, .53f), new Vector3(90, 0, 0), Vector3.one); for (int i = -1; i <= 1; i += 2) { Put(LatheMesh(new[] { -.012f, .06f, -.012f, .076f, .012f, .076f, .012f, .06f }), acc, new Vector3(0, i * .1f, .53f), new Vector3(90, 0, 0), Vector3.one); for (int j = 0; j < 8; j++) { float a = j * .785f; Pin(brt, Mathf.Cos(a) * .045f, i * .172f, .53f + Mathf.Sin(a) * .045f, .009f, .01f, 90, 0); } } Box(brass, 0, 0, .53f, .13f, .07f, .13f, 0, 0, 0, .012f); Hollow(brass, 0, 0, .42f, .445f, .026f, .016f); return .6f;
                case "garras":
                    Box(rub, 0, .0f, .0f, .1f, .07f, .1f, 0, 0, 0, .014f); Box(body2, 0, .032f, .02f, .11f, .018f, .1f, 0, 0, 0, .006f); for (int i = -1; i <= 1; i++) { float x = i * .036f; Plate(sk.id == 0 ? brt : body, .009f, .006f, .004f, x, .04f, .018f, .04f, .042f, .16f, .05f, .27f, .036f, .36f, -.004f, .25f, .014f, .15f, .024f); Box(stl, x, .034f, .055f, .018f, .024f, .04f); Pin(brass, x + .009f, .034f, .055f, .005f, .004f); Box(glow, x, .049f, .12f, .002f, .002f, .1f, -3, 0, 0, .0004f); } return .35f;
                case "segadora":
                    Wire(wood, .0155f, 0, -.02f, -.38f, 0, .0f, -.1f, 0, .02f, .2f, 0, .02f, .5f, 0, .0f, .8f, 0, .0f, 1.03f); Wrap(rub, -.1f, .06f, .022f, 9); Hollow(stl, 0, .0f, .94f, 1.04f, .022f, .015f); Lathe(brass, 0, 0, 1.03f, 0, 1.03f, .024f, 1.05f, .018f, 1.075f, .004f, 1.08f, 0);
                    { var b = new[] { .955f, .02f, 1.03f, .02f, 1.04f, .1f, 1.02f, .22f, .97f, .36f, .89f, .5f, .8f, .6f, .69f, .69f, .77f, .57f, .84f, .45f, .895f, .32f, .93f, .18f, .945f, .08f }; int n = b.Length / 2; string k = "guadaña"; if (!meshes.TryGetValue(k, out var me)) meshes[k] = me = MakePlate(k, .014f, .012f, .0062f, b); Put(me, sk.id == 0 ? brt : body, Vector3.zero, new Vector3(0, 0, 90), Vector3.one); } Box(stl, -.03f, 0, .99f, .08f, .026f, .06f); Box(glow, -.12f, 0, .96f, .1f, .0155f, .004f, 0, 6, 0, .0004f); Pins(0, .0f, .97f); return 1;
                case "colmillo":
                    Put(LatheMesh(new[] { -.0045f, .013f, -.0045f, .0205f, .0045f, .0205f, .0045f, .013f, -.0045f, .013f }), stl, new Vector3(0, .004f, -.1f), new Vector3(0, 90, 0), Vector3.one); Plate(body2, .02f, .006f, .007f, 0, -.082f, .016f, -.082f, -.01f, -.05f, -.02f, -.02f, -.014f, .01f, -.022f, .045f, -.016f, .05f, .016f, .0f, .022f); for (int i = 0; i < 3; i++) for (int s = -1; s <= 1; s += 2) Pin(brass, s * .0102f, .002f, -.055f + i * .04f, .004f, .002f);
                    Blade(.0095f, .045f, .018f, .045f, -.014f, .09f, -.012f, .13f, -.024f, .165f, -.05f, .185f, -.085f, .19f, -.118f, .212f, -.08f, .21f, -.036f, .19f, .0f, .15f, .024f, .1f, .03f); Box(glow, 0, .02f, .09f, .0105f, .002f, .06f, -4, 0, 0, .0004f); return .2f;
                case "tala":
                    Wire(wood, .0165f, 0, -.02f, -.24f, 0, -.005f, -.12f, 0, .006f, .1f, 0, .0f, .4f, 0, .0f, .6f); Wrap(rub, -.17f, .02f, .0215f, 9); Plate(stl, .034f, .007f, .009f, 0, .49f, .04f, .49f, -.045f, .585f, -.045f, .585f, .04f); Blade(.02f, .49f, -.03f, .585f, -.03f, .62f, -.1f, .665f, -.17f, .6f, -.205f, .52f, -.215f, .44f, -.2f, .4f, -.16f, .455f, -.095f); Plate(acc, .024f, .006f, .006f, 0, .5f, .035f, .575f, .035f, .56f, .09f, .515f, .09f); Pins(0, .017f, .515f, .56f); return .62f;
                case "machete":
                    Plate(wood, .026f, .008f, .008f, 0, -.14f, -.012f, -.135f, .02f, -.05f, .017f, .055f, .02f, .06f, -.018f, -.02f, -.016f, -.09f, -.03f, -.13f, -.032f); for (int i = 0; i < 3; i++) for (int s = -1; s <= 1; s += 2) Pin(brass, s * .0132f, .001f, -.09f + i * .055f, .005f, .002f); Box(stl, 0, 0, .062f, .03f, .05f, .012f, 0, 0, 0, .003f);
                    Blade(.0085f, .065f, -.02f, .2f, -.027f, .38f, -.045f, .52f, -.06f, .6f, -.05f, .655f, -.012f, .66f, .012f, .6f, .026f, .3f, .021f, .065f, .02f); Plate(dark, .0095f, .002f, .002f, 0, .12f, .009f, .52f, .013f, .52f, .017f, .12f, .013f); return .66f;
                case "susurro":
                    Rod(dark, 0, 0, -.2f, .055f, .0135f); Wrap(sk.id == 0 ? acc : body2, -.195f, .05f, .0165f, 14); for (int i = 0; i < 8; i++) for (int s = -1; s <= 1; s += 2) Box(dark, s * .0145f, 0, -.18f + i * .03f, .004f, .009f, .009f, 45, 0, 0, .001f); Lathe(brass, 0, 0, -.215f, 0, -.215f, .015f, -.21f, .0175f, -.19f, .0175f, -.188f, .015f, -.188f, 0); Lathe(stl, 0, 0, .056f, .01f, .056f, .037f, .059f, .04f, .064f, .04f, .067f, .037f, .067f, 0); Rod(brass, 0, 0, .066f, .09f, .014f);
                    { var up = new List<float>(); for (int i = 0; i <= 10; i++) { float t = i / 10f; up.Add(.085f + t * .87f); up.Add(-.015f + t * t * .075f); } up.Add(1.0f); up.Add(.084f); for (int i = 10; i >= 0; i--) { float t = i / 10f; up.Add(.085f + t * .87f); up.Add(.0145f + t * t * .072f); } Blade(.0095f, up.ToArray()); } return 1;
                case "rugido":
                    Box(body, 0, .0f, .02f, .105f, .115f, .22f, 0, 0, 0, .024f); Box(blk, .056f, .0f, .02f, .012f, .09f, .16f, 0, 0, 0, .006f); for (int i = 0; i < 7; i++) Box(dark, .063f, -.03f + i * .01f, .02f, .002f, .0045f, .12f, 0, 0, 0, .0005f); Pin(brt, -.057f, 0, .0f, .036f, .01f); Pin(dark, -.063f, 0, .0f, .028f, .002f); Wire(rub, .0115f, .04f, .06f, -.04f, .03f, .105f, .02f, -.02f, .11f, .05f, -.055f, .07f, .04f, -.058f, .0f, .05f); Wire(rub, .012f, 0, .055f, -.09f, 0, .075f, -.14f, 0, .03f, -.2f, 0, -.03f, -.19f, 0, -.05f, -.09f); Plate(blk, .1f, .006f, .006f, 0, .12f, .055f, .138f, .055f, .15f, .11f, .14f, .12f, .128f, .11f);
                    Plate(stl, .007f, .003f, .002f, 0, .12f, .036f, .72f, .032f, .755f, .018f, .765f, 0, .755f, -.018f, .72f, -.032f, .12f, -.036f); for (int i = 0; i < 28; i++) for (int s = -1; s <= 1; s += 2) { float z = .14f + i * .0215f; Box(blk, 0, s * .037f, z, .009f, .007f, .014f, 0, 0, 0, .001f); if (i % 2 == 0) Plate(brt, .008f, .001f, .001f, 0, z - .006f, s * .038f, z + .006f, s * .038f, z + s * .006f, s * .05f); } for (int i = 0; i < 5; i++) { float a = -1.2f + i * .6f; Box(blk, 0, Mathf.Sin(a) * .037f, .738f + Mathf.Cos(a) * .034f, .009f, .008f, .016f, -a * 57.3f + 90, 0, 0, .001f); } Pin(brass, .005f, 0, .72f, .009f, .004f); Hollow(stl, -.03f, -.035f, .12f, .16f, .012f, .008f); return .78f;
                case "aguijon":
                    Rod(wood, 0, 0, -.4f, 1.06f, .0145f); Wrap(rub, -.14f, .1f, .0195f, 13); Lathe(stl, 0, 0, -.45f, 0, -.44f, .008f, -.4f, .017f, -.38f, .017f, -.38f, 0); Lathe(brass, 0, 0, .98f, .0145f, .98f, .02f, 1.0f, .023f, 1.06f, .017f, 1.1f, .009f, 1.1f, 0); for (int i = 0; i < 3; i++) Hollow(acc, 0, 0, .92f + i * .018f, .93f + i * .018f, .0185f, .0145f); Blade(.017f, 1.06f, -.012f, 1.12f, -.046f, 1.2f, -.036f, 1.42f, 0, 1.2f, .036f, 1.12f, .046f, 1.06f, .012f); for (int s = -1; s <= 1; s += 2) Box(glow, s * .009f, 0, 1.2f, .0014f, .003f, .16f, 0, 0, 0, .0003f); return 1.4f;
                case "chillon":
                {
                    // Martillo de juguete: mango amarillo y cabeza de fuelle
                    Material yel = sk.id == 0 ? Anatomy.Fin(Pal.C(0xF0B92F), 0, .65f, .1f) : body2, red = sk.id == 0 ? Anatomy.Fin(Pal.C(0xD8433B), 0, .7f, .1f) : body, blue = Anatomy.Fin(Pal.C(0x3A78C9), 0, .65f, .1f);
                    Lathe(yel, 0, 0, -.2f, 0, -.2f, .026f, -.18f, .03f, -.16f, .02f, .5f, .02f, .5f, 0); Wrap(blue, -.15f, .06f, .0235f, 12); foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 4; i++) Pin(i % 2 == 0 ? red : yel, 0, s * (.05f + i * .032f), .55f, i % 2 == 0 ? .105f : .092f, .034f, 90, 0); Pin(blue, 0, s * .185f, .55f, .118f, .036f, 90, 0); } Pin(blue, 0, 0, .55f, .08f, .08f, 90, 0); return .66f;
                }
                case "clavos":
                    Lathe(wood, 0, 0, -.2f, 0, -.2f, .02f, -.19f, .024f, -.18f, .017f, .0f, .0155f, .2f, .021f, .42f, .034f, .66f, .037f, .69f, .03f, .7f, 0); Wrap(rub, -.17f, .06f, .0195f, 14); for (int i = 0; i < 26; i++) { float a = i * 2.4f, z = .34f + i * .0125f; var q = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg); Put(LatheMesh(new[] { -.034f, 0, -.034f, .0032f, .02f, .0028f, .036f, 0 }), stl, q * Vector3.right * .058f + Vector3.forward * z, (q * Quaternion.Euler(0, 90, 0)).eulerAngles, Vector3.one); } for (int i = 0; i < 5; i++) Hollow(brt, 0, 0, .3f + i * .011f, .304f + i * .011f, .0325f, .025f); return .7f;
            }
            return .1f;
        }
    }

    /// Acabados para armas y trajes. La primera opcion es la de fabrica.
    public static class Skins
    {
        public class Skin { public int id, pattern; public string name; public Color a, b, c, accent, pants; public string kit = ""; public bool own, bare; public int hat, cut; public Color hatC, tone, gloves, shoes; /* ropa por piezas: ver Ropa.cs */ public float metal, smooth, glow; }
        public static readonly List<Skin> Arms = new List<Skin>(), Suits = new List<Skin>();
        static void Arm(string n, int pat, int a, int b, int c, int acc, float metal, float smooth, float glow = 0) => Arms.Add(new Skin { id = Arms.Count, name = n, pattern = pat, a = Pal.C(a), b = Pal.C(b), c = Pal.C(c), accent = Pal.C(acc), metal = metal, smooth = smooth, glow = glow });
        static void Suit(string n, int pat, int a, int b, int c, float metal, float smooth, float glow = 0) => Suits.Add(new Skin { id = Suits.Count, name = n, pattern = pat, a = Pal.C(a), b = Pal.C(b), c = Pal.C(c), accent = Pal.C(b), metal = metal, smooth = smooth, glow = glow });
        /// Ropa de superviviente: tela gastada, sin brillos. kit: prendas que lleva encima.
        static void Worn(string n, string kit, int pat, int a, int b, int c, int pants, float smooth) { Suit(n, pat, a, b, c, 0, smooth); var s = Suits[Suits.Count - 1]; s.kit = kit; s.pants = Pal.C(pants); }
        /// Primer traje de superviviente, y los sobrios que pueden llevar los bots.
        public static int Survivor0 { get; private set; }
        public static int RandomSurvivor => Random.Range(Survivor0, Suits.Count);
        static readonly int[] plainSuits = { 1, 2, 10 }, plainArms = { 0, 0, 1, 2, 5 };
        public static int BotSuit(bool hunt) => Random.value < .55f ? Ropa.Roll() : hunt || Random.value < .8f ? RandomSurvivor : plainSuits[Random.Range(0, plainSuits.Length)];
        public static int BotArm => plainArms[Random.Range(0, plainArms.Length)];
        static Skins()
        {
            Arm("De fábrica", 0, 0x808080, 0, 0, 0xFFC145, 0, .5f); Arm("Selva", 1, 0x4B5A32, 0x26301D, 0x8C8458, 0xC8F04B, 0, .32f); Arm("Asfalto", 1, 0x7D8388, 0x2B2F33, 0xC9CDD0, 0xFF6B4A, .1f, .4f); Arm("Tigre", 2, 0xE8821E, 0x17120E, 0, 0xFFC145, .1f, .6f); Arm("Panal", 3, 0x23262B, 0xFFB01F, 0x3A3423, 0xFFB01F, .4f, .6f, 1.6f);
            Arm("Carbono", 4, 0x15171A, 0x2F343A, 0, 0xE3E6E8, .2f, .78f); Arm("Descarga", 5, 0x141B33, 0x3BD6FF, 0, 0x3BD6FF, .3f, .65f, 3.2f); Arm("Atardecer", 6, 0x5B2A86, 0xFF7A3C, 0, 0xFFD166, .55f, .72f); Arm("Magma", 7, 0x1A1412, 0xFF4310, 0, 0xFF7A1F, .1f, .35f, 4); Arm("Oro viejo", 0, 0xD9A441, 0, 0, 0xFFF0C0, 1, .8f); Arm("Escarcha", 7, 0xBFE4F2, 0xFFFFFF, 0, 0x7FE3FF, .35f, .85f, .5f); Arm("Rosa neón", 2, 0xFF4FA3, 0x2A1030, 0, 0x5CF2E3, .2f, .75f);
            Suit("Clásico", 0, 0xC9D6DF, 0xC9D6DF, 0, 0, .3f); Suit("Comando", 1, 0x55603A, 0x2A3320, 0x958B5E, 0, .2f); Suit("Urbano", 1, 0x8A9096, 0x33383D, 0xD0D3D6, 0, .25f); Suit("Avispón", 2, 0xF2B21B, 0x1A1712, 0, .1f, .5f); Suit("Colmena", 3, 0x2A2D33, 0xFFB01F, 0x45402B, .2f, .5f, 1.2f); Suit("Tormenta", 5, 0x1B2447, 0x46D9FF, 0, .2f, .55f, 2.4f); Suit("Volcán", 7, 0x241B19, 0xFF4A12, 0, 0, .3f, 3); Suit("Acero", 0, 0x9BA3AA, 0x9BA3AA, 0, 1, .74f); Suit("Real", 0, 0xD6A03A, 0xD6A03A, 0, 1, .78f); Suit("Glaciar", 6, 0x2B6FA8, 0xE8F7FF, 0, .3f, .7f); Suit("Sombra", 4, 0x141518, 0x26292E, 0, .1f, .5f); Suit("Chicle", 6, 0xFF5FA8, 0x7FE8E0, 0, .1f, .6f);
            Survivor0 = Suits.Count; Worn("Motero", "cuero", 9, 0x33251D, 0x1E1613, 0x6B6A66, 0x2B3340, .36f); Worn("Sudadera", "capucha", 9, 0x5A5D60, 0x44474A, 0xA5A199, 0x33363A, .1f); Worn("Leñador", "lenador", 8, 0x6A2B22, 0x221D1C, 0x8D8272, 0x39404B, .1f); Worn("Mecánico", "mono", 9, 0x8A8578, 0x2F3B4A, 0xB3A98F, 0x2F3B4A, .12f);
            Worn("Enfermero", "sanitario", 9, 0x6F8479, 0x4F6359, 0xC9C6B8, 0x64776D, .1f); Worn("Remendado", "remiendos", 9, 0x6E5B43, 0x4A4234, 0x3E4A48, 0x3E352A, .08f); Worn("Mochilero", "mochila", 9, 0x4B4F3A, 0x5D4A32, 0x2E3228, 0x4A4438, .12f); Worn("Oficinista", "camisa", 9, 0xA39F92, 0x4A1F22, 0x7D7A70, 0x26282C, .14f); Look("Astronauta", "mono", 0xE6E4DC, 0xC9CDD0, 5, 0xE6E4DC, 0xD9702A, 0x74797D, 0, false); Look("Vaquero", "lenador", 0x8A4B2A, 0x2B3A55, 4, 0x6A482F, 0x6A482F, 0x3A2A1C, 0, true); Look("Chef", "polera", 0xF2F0EA, 0x23262B, 11, 0xF2F0EA, 0xE6E4DC, 0x1E2023, 0, true); Look("Vikingo", "cuero", 0x5A3A22, 0x3E352A, 10, 0x74797D, 0x6A482F, 0x2A1E17, 2, false); Look("Neón", "capucha", 0x17181D, 0x1E2023, 8, 0x2FE0C0, 0x1E2023, 0x97BE3C, 1, false); Look("Cancha", "franjas", 0x2C5FB8, 0xE6E4DC, 3, 0xB52C26, 0xE6E4DC, 0xB52C26, 3, true);
        }
        /// Trajes completos con su gorro, guantes y zapatos.
        static void Look(string n, string kit, int a, int pants, int hat, int hatC, int gloves, int shoes, int cut, bool bare)
        {
            Suit(n, 9, a, pants, 0xD8D2C2, 0, .15f); var s = Suits[Suits.Count - 1]; s.own = true; s.kit = kit; s.pants = Pal.C(pants); s.accent = Pal.C(hatC); s.hat = hat; s.hatC = Pal.C(hatC); s.gloves = Pal.C(gloves); s.shoes = Pal.C(shoes); s.tone = Pal.C(0xF0C49A); s.cut = cut; s.bare = bare;
        }
        public static Skin Arm(int i) => Arms[Mathf.Clamp(i, 0, Arms.Count - 1)];
        public static int Clean(int i) => Ropa.Mine(i) || Ropa.Is(i) ? i : Mathf.Clamp(i, 0, Suits.Count - 1);
        public static Skin Suit(int i) => Ropa.Mine(i) || Ropa.Is(i) ? Ropa.Skin(i) : Suits[Mathf.Clamp(i, 0, Suits.Count - 1)];
    }
}