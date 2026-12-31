using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Materiales y arboles con textura de los mapas del asesino. Los mapas de duelo no usan nada de aqui.
    public static class Rural
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>(); static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static float Size(string k) { switch (k) { case "tablas": return .5f; case "ladrillo": return .5f; case "yeso": return .25f; case "tejas": return .4f; case "piedra": return .3f; case "roca": return .25f; case "suelo": return .24f; } return .5f; }
        public static Material Mat(string k, Color c, bool uv = false)
        {
            string id = k + ColorUtility.ToHtmlStringRGB(c) + uv; if (mats.TryGetValue(id, out var m) && m) return m;
            m = new Material(Resources.Load<Shader>("Rural")) { color = c }; m.SetTexture("_MainTex", Resources.Load<Texture2D>("Rural/" + k)); m.SetTexture("_Nor", Resources.Load<Texture2D>("Rural/" + k + "_n")); m.SetFloat("_Scale", Size(k)); m.SetFloat("_Uv", uv ? 1 : 0); return mats[id] = m;
        }
        public static Material Leaf(string k, Color c, bool solid = false)
        {
            string id = "f" + k + ColorUtility.ToHtmlStringRGB(c) + solid; if (mats.TryGetValue(id, out var m) && m) return m;
            m = new Material(Resources.Load<Shader>("Follaje")) { color = c }; m.SetTexture("_MainTex", Resources.Load<Texture2D>("Rural/" + k)); m.SetFloat("_Cull", solid ? 2 : 0); return mats[id] = m;
        }

        // ---------- Mallas ----------
        class B
        {
            public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> u = new List<Vector2>(); public List<Color> c = new List<Color>(); public List<int> a = new List<int>(), b = new List<int>(); public System.Random r;
            public float R(float x, float y) => x + (float)r.NextDouble() * (y - x);
            int P(Vector3 p, Vector3 q, Vector2 t, float wind, float tone) { v.Add(p); n.Add(q.normalized); u.Add(t); c.Add(new Color(wind, tone, 0, 1)); return v.Count - 1; }
            /// Tronco o rama: tubo que se estrecha y sigue los puntos.
            public void Limb(int sides, float[] rad, params Vector3[] at)
            {
                int s0 = v.Count; float len = 0; for (int i = 0; i < at.Length; i++)
                {
                    Vector3 d = (at[Mathf.Min(i + 1, at.Length - 1)] - at[Mathf.Max(i - 1, 0)]).normalized, x = Vector3.Cross(d, Mathf.Abs(d.y) > .8f ? Vector3.forward : Vector3.up).normalized, y = Vector3.Cross(d, x); if (i > 0) len += (at[i] - at[i - 1]).magnitude;
                    for (int k = 0; k <= sides; k++) { float g = k * Mathf.PI * 2 / sides; Vector3 o = x * Mathf.Cos(g) + y * Mathf.Sin(g); P(at[i] + o * rad[i], o, new Vector2(k / (float)sides, len * .38f), 0, 1); }
                }
                for (int i = 0; i < at.Length - 1; i++) for (int k = 0; k < sides; k++) { int q = s0 + i * (sides + 1) + k, w = q + sides + 1; Tri(a, q, q + 1, w); Tri(a, q + 1, w + 1, w); }
            }
            /// Orienta el triangulo hacia fuera segun la normal de sus vertices.
            void Tri(List<int> l, int i, int j, int k) { bool ok = Vector3.Dot(Vector3.Cross(v[j] - v[i], v[k] - v[i]), n[i] + n[j] + n[k]) > 0; l.Add(i); l.Add(ok ? j : k); l.Add(ok ? k : j); }
            /// Rama plana que cae por su peso.
            public void Bough(Vector3 at, float yaw, float pitch, float len, float w, float roll, float tone)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 f = q * Quaternion.Euler(-pitch, 0, 0) * Vector3.forward, side = Quaternion.AngleAxis(roll, f) * (q * Vector3.right), up = Vector3.Cross(f, side), p = at, no = f * .7f + Vector3.up; int s0 = v.Count;
                for (int i = 0; i < 3; i++) { float t = i * .5f; Vector3 c0 = at + f * (len * t) + Vector3.down * (len * .24f * t * t); for (int s = -1; s <= 1; s += 2) P(c0 + side * (s * w * .5f), no + side * (s * .3f), new Vector2(s < 0 ? 0 : 1, t), t, tone * (.62f + .45f * t)); }
                for (int i = 0; i < 2; i++) { int k = s0 + i * 2; Tri(b, k, k + 1, k + 2); Tri(b, k + 1, k + 3, k + 2); }
            }
            /// Ramo de hojas que mira hacia fuera.
            public void Tuft(Vector3 at, Vector3 outN, Vector3 soft, float w, float spin, float tone)
            {
                var q = Quaternion.LookRotation(outN) * Quaternion.Euler(0, 0, spin); Vector3 x = q * Vector3.right * w * .5f, y = q * Vector3.up * w * .5f; int s0 = v.Count; Vector3 hold = outN;
                P(at - x - y, hold, new Vector2(0, 0), .6f, tone); P(at + x - y, hold, new Vector2(1, 0), .6f, tone); P(at - x + y, hold, new Vector2(0, 1), .8f, tone); P(at + x + y, hold, new Vector2(1, 1), .8f, tone); Tri(b, s0, s0 + 1, s0 + 2); Tri(b, s0 + 1, s0 + 3, s0 + 2);
                for (int i = s0; i < s0 + 4; i++) n[i] = (soft + (v[i] - at) * .3f + Vector3.up * .25f).normalized;
            }
            public Mesh Done(string name) { var m = new Mesh { name = name }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetColors(c); m.subMeshCount = b.Count > 0 && a.Count > 0 ? 2 : 1; int s = 0; if (a.Count > 0) m.SetTriangles(a, s++); if (b.Count > 0) m.SetTriangles(b, s); m.RecalculateBounds(); m.RecalculateTangents(); return m; }
        }

        static Mesh Get(string k, int seed, System.Action<B> f) { if (meshes.TryGetValue(k, out var m) && m) return m; var b = new B { r = new System.Random(seed) }; f(b); return meshes[k] = b.Done(k); }
        static void Trunk(B b, float h, float r) { b.Limb(9, new[] { r * 1.75f, r * 1.15f, r, r * .8f, r * .5f, .03f }, new Vector3(0, -.1f, 0), new Vector3(0, .35f, 0), new Vector3(b.R(-.04f, .04f), h * .25f, b.R(-.04f, .04f)), new Vector3(b.R(-.1f, .1f), h * .5f, b.R(-.1f, .1f)), new Vector3(b.R(-.12f, .12f), h * .78f, b.R(-.12f, .12f)), new Vector3(0, h, 0)); for (int i = 0; i < 5; i++) { float a = i * 1.26f + b.R(-.2f, .2f); Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); b.Limb(5, new[] { r * .55f, r * .38f, .03f }, d * r * .55f + Vector3.up * .42f, d * r * 1.5f + Vector3.up * .13f, d * r * 2.4f + Vector3.down * .06f); } }
        public static Mesh Pine(int i) => Get("abeto" + i, 40 + i, b =>
        {
            Trunk(b, 8.6f, .31f); int tiers = 10; for (int t = 0; t < tiers; t++) { float k = t / (float)(tiers - 1), y = Mathf.Lerp(2.95f, 8.2f, k), len = Mathf.Lerp(2.5f, .55f, Mathf.Pow(k, .85f)); int n = Mathf.RoundToInt(Mathf.Lerp(9, 5, k)); float a0 = b.R(0, 360); for (int j = 0; j < n; j++) { float l = len * b.R(.82f, 1.12f); b.Bough(new Vector3(0, y + b.R(-.16f, .16f), 0), a0 + j * 360f / n + b.R(-12, 12), Mathf.Lerp(8, 34, k) + b.R(-6, 6), l, l * Mathf.Lerp(.66f, .8f, k), b.R(-34, 34), b.R(.82f, 1.12f)); } }
            for (int j = 0; j < 3; j++) b.Bough(new Vector3(0, 7.9f, 0), j * 60, 86, 1.15f, .6f, j * 60, 1);
        });
        public static Mesh Oak(int i) => Get("roble" + i, 60 + i, b =>
        {
            float r = .3f; b.Limb(9, new[] { r * 1.8f, r * 1.15f, r, r * .85f, r * .6f }, new Vector3(0, -.1f, 0), new Vector3(0, .35f, 0), new Vector3(.05f, 1.5f, 0), new Vector3(-.05f, 2.8f, .06f), new Vector3(.05f, 4.2f, 0)); var blob = new List<Vector4> { new Vector4(0, 5.9f, 0, 1.75f) };
            for (int j = 0; j < 5; j++) { float a = j * 1.257f + b.R(-.25f, .25f); Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), e = d * b.R(1.5f, 2) + Vector3.up * b.R(4.4f, 5.4f); b.Limb(6, new[] { .17f, .12f, .05f }, new Vector3(0, 2.7f + j * .22f, 0), d * .8f + Vector3.up * (3.6f + j * .12f), e); blob.Add(new Vector4(e.x, e.y + .2f, e.z, b.R(1.15f, 1.5f))); }
            foreach (var q in blob) for (int k = 0; k < 17; k++) { float z = 1 - 2 * (k + .5f) / 17, w = Mathf.Sqrt(1 - z * z), a = k * 2.4f + b.R(-.2f, .2f); var d = new Vector3(Mathf.Cos(a) * w, z, Mathf.Sin(a) * w); Vector3 at = new Vector3(q.x, q.y, q.z) + d * (q.w * .78f); if (at.y < 3.1f) continue; b.Tuft(at, (d + new Vector3(b.R(-.4f, .4f), b.R(-.4f, .4f), b.R(-.4f, .4f))).normalized, at - new Vector3(0, 4.6f, 0), b.R(1.5f, 2.1f), b.R(0, 360), Mathf.Lerp(.55f, 1.1f, Mathf.InverseLerp(3.2f, 7.4f, at.y)) * b.R(.88f, 1.1f)); }
        });
        public static Mesh Dead(int i) => Get("seco" + i, 80 + i, b =>
        {
            Trunk(b, 7, .3f); for (int j = 0; j < 8; j++) { float y = 2.6f + j * .5f, a = j * 137 + b.R(-20, 20), l = b.R(1.2f, 2.2f) * (1 - j * .06f); var q = Quaternion.Euler(-b.R(18, 48), a, 0); Vector3 o = Vector3.up * y, m = o + q * Vector3.forward * l * .55f, e = m + (q * Quaternion.Euler(b.R(-26, 10), b.R(-30, 30), 0)) * Vector3.forward * l * .5f; b.Limb(5, new[] { .085f, .055f, .012f }, o, m, e); for (int k = 0; k < 2; k++) b.Limb(4, new[] { .035f, .022f, .006f }, k == 0 ? m : Vector3.Lerp(m, e, .5f), m + q * Quaternion.Euler(-20, k == 0 ? 45 : -50, 0) * Vector3.forward * l * .22f, m + q * Quaternion.Euler(-34, k == 0 ? 55 : -58, 0) * Vector3.forward * l * .46f); }
        });
        /// Hojas alrededor del matorral; desde dentro no se ven, para que quien se esconde vea fuera.
        public static Mesh Shrub() => Get("mata", 99, b =>
        {
            Vector4[] s = { new Vector4(0, .6f, .55f, .72f), new Vector4(.7f, .55f, -.2f, .68f), new Vector4(-.7f, .6f, -.15f, .75f), new Vector4(0, .5f, -.75f, .66f), new Vector4(0, 1.25f, 0, .62f), new Vector4(.45f, .95f, .5f, .55f) };
            foreach (var q in s) for (int k = 0; k < 15; k++) { float z = 1 - 1.75f * (k + .5f) / 15, w = Mathf.Sqrt(1 - z * z), a = k * 2.4f; var d = new Vector3(Mathf.Cos(a) * w, z, Mathf.Sin(a) * w); Vector3 c = new Vector3(q.x, q.y, q.z), at = c + d * (q.w * .92f); bool inside = false; foreach (var o in s) if (o != q && (at - new Vector3(o.x, o.y, o.z)).magnitude < o.w * .75f) inside = true; if (inside) continue; b.Tuft(at, (d + new Vector3(b.R(-.3f, .3f), b.R(-.2f, .3f), b.R(-.3f, .3f))).normalized, d + (at - Vector3.up * .5f), b.R(.75f, 1.05f), b.R(0, 360), Mathf.Lerp(.55f, 1.12f, at.y / 1.7f) * b.R(.88f, 1.1f)); }
        });
    }
}
