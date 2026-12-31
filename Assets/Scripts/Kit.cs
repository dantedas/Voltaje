using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Ajustes guardados del jugador.
    public static class Cfg
    {
        public static float F(string k, float d) => PlayerPrefs.GetFloat(k, d);
        public static void F(string k, float v, bool save) { PlayerPrefs.SetFloat(k, v); if (save) PlayerPrefs.Save(); }

        public static bool ForceTouch, Deaf;
        public static bool Touch => ForceTouch || Application.isMobilePlatform;

        public static float MouseSens { get => F("sensMouse", 1f); set => F("sensMouse", value, false); }
        public static float TouchSens { get => F("sensTouch", 1f); set => F("sensTouch", value, false); }
        public static float Fov { get => F("fov", 95f); set => F("fov", value, false); }
        public static float Volume { get => F("vol", 0.8f); set => F("vol", value, false); }
        public static float Music { get => F("mus", 0.35f); set => F("mus", value, false); }
        public static float ButtonScale { get => F("btn", 1f); set => F("btn", value, false); }
        public static bool AutoFire { get => PlayerPrefs.GetInt("autofire", 1) == 1; set => PlayerPrefs.SetInt("autofire", value ? 1 : 0); }
        public static bool AimAssist { get => PlayerPrefs.GetInt("assist", 1) == 1; set => PlayerPrefs.SetInt("assist", value ? 1 : 0); }
        public static int Quality { get => PlayerPrefs.GetInt("calidad", Application.isMobilePlatform ? 1 : 3); set => PlayerPrefs.SetInt("calidad", value); }
        /// 0 = sin sangre, 1 = moderado, 2 = extremo
        public static int Gore { get => PlayerPrefs.GetInt("gore", 2); set => PlayerPrefs.SetInt("gore", value); }
        public static int ArmSkin(string id) => PlayerPrefs.GetInt("skin_" + id, 0);
        public static void SetArmSkin(string id, int i) => PlayerPrefs.SetInt("skin_" + id, i);
        /// Cuerpo: R6 recto o el de codos y rodillas.
        public static bool Straight { get => PlayerPrefs.GetInt("r6", 1) == 1; set => PlayerPrefs.SetInt("r6", value ? 1 : 0); }
        /// Camara en tercera persona: una preferencia para los duelos y otra para el modo Asesino.
        public static bool Third { get => PlayerPrefs.GetInt("tercera", 0) == 1; set => PlayerPrefs.SetInt("tercera", value ? 1 : 0); }
        public static bool ThirdHunt { get => PlayerPrefs.GetInt("terceraAsesino", 1) == 1; set => PlayerPrefs.SetInt("terceraAsesino", value ? 1 : 0); }
        /// 0 al azar, 1 asesino, 2 superviviente.
        public static int Part { get => PlayerPrefs.GetInt("papel", 0); set => PlayerPrefs.SetInt("papel", value); }
        public static int KillerLook { get => Practice.On ? Practice.killer : PlayerPrefs.GetInt("asesino", 0); set { if (Practice.On) Practice.killer = value; else PlayerPrefs.SetInt("asesino", value); } }
        /// Ultima ropa hecha por piezas, para no perderla al probarse otro traje.
        public static int Own { get { int c = PlayerPrefs.GetInt("ropa", Ropa.Start); return Ropa.Is(c) ? c : Ropa.Start; } set => PlayerPrefs.SetInt("ropa", value); }
        public static int Face { get => Cara.Clean(PlayerPrefs.GetInt("cara", 0)); set => PlayerPrefs.SetInt("cara", value); }
        public static int SuitSkin { get => Ropa.Allow(Practice.On ? Practice.suit : PlayerPrefs.GetInt("traje", Skins.Survivor0)); set { if (Practice.On) Practice.suit = value; else PlayerPrefs.SetInt("traje", value); } }
        public static int Loadout(int slot) => Practice.On ? Practice.load[slot] : PlayerPrefs.GetInt("slot" + slot, 0);
        public static void SetLoadout(int slot, int i) { if (Practice.On) Practice.load[slot] = i; else PlayerPrefs.SetInt("slot" + slot, i); }

        /// Una sola vez: quien ya jugaba pasa a la ropa de superviviente. Los trajes de colores siguen en ASPECTO.
        public static void Sober() { if (PlayerPrefs.GetInt("sobrio", 0) == 1) return; PlayerPrefs.SetInt("sobrio", 1); SuitSkin = Skins.Survivor0; PlayerPrefs.Save(); }

        static int nativeW, nativeH;

        public static void Apply()
        {
            if (nativeW == 0) { nativeW = Screen.width; nativeH = Screen.height; }
            int q = Quality;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Application.isMobilePlatform ? 120 : 240;
            QualitySettings.shadows = q == 0 ? ShadowQuality.Disable : ShadowQuality.All;
            QualitySettings.shadowResolution = q >= 2 ? ShadowResolution.VeryHigh : ShadowResolution.Medium;
            QualitySettings.shadowDistance = q == 3 ? 95 : q == 2 ? 75 : 45;
            QualitySettings.shadowCascades = q >= 2 ? 4 : 1; QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.pixelLightCount = q == 3 ? 8 : q == 2 ? 5 : 1; QualitySettings.realtimeReflectionProbes = true;
            QualitySettings.anisotropicFiltering = q >= 2 ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Enable; QualitySettings.softParticles = false;
            QualitySettings.antiAliasing = 0; // el suavizado lo hace el marco HDR
            if (Application.isMobilePlatform)
            {
                float s = q == 0 ? 0.6f : q == 1 ? 0.8f : 1f;
                Screen.SetResolution(Mathf.RoundToInt(nativeW * s), Mathf.RoundToInt(nativeH * s), true);
            }
            AudioListener.volume = Volume;
        }
    }

    public static class Pal
    {
        public static readonly Color Ink = C(0x14202B), Cream = C(0xF4E9D4), Coral = C(0xFF6B4A), Teal = C(0x1FB5A8),
            Lime = C(0xC8F04B), Sand = C(0xD9BE94), Deep = C(0x23485A), Violet = C(0x6B5BD6), Steel = C(0x5B7080), Gold = C(0xFFC145);
        public static Color C(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
        public static Color A(Color c, float a) { c.a = a; return c; }
        public static Color Team(int t, int mine) => t == mine ? Teal : Coral;
    }

    public static class Mats
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Shader solid, glow, smoke;

        public static Material Solid(Color c, float grid = 0, float emit = 0)
        {
            string k = ColorUtility.ToHtmlStringRGB(c) + grid + "_" + emit;
            if (cache.TryGetValue(k, out var m)) return m;
            if (!solid) solid = Resources.Load<Shader>("Solid");
            m = new Material(solid) { color = c };
            m.SetFloat("_Grid", grid);
            m.SetColor("_Emit", c * emit);
            return cache[k] = m;
        }

        public static Material Glow()
        {
            if (!glow) glow = Resources.Load<Shader>("Glow");
            if (!cache.TryGetValue("glow", out var m)) cache["glow"] = m = new Material(glow);
            return m;
        }

        public static Material Smoke()
        {
            if (!smoke) smoke = Resources.Load<Shader>("Smoke");
            if (!cache.TryGetValue("smoke", out var m)) cache["smoke"] = m = new Material(smoke);
            return m;
        }
    }

    /// Geometria propia: cajas biseladas, cilindros facetados y esferas generadas por codigo.
    public static class Geo
    {
        static readonly Dictionary<Vector4, Mesh> boxes = new Dictionary<Vector4, Mesh>();
        static Mesh sphere, tube;

        class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<int> t = new List<int>(); public readonly List<Color32> c = new List<Color32>(); public bool edge;

            // Poligono convexo; se orienta hacia afuera respecto al origen.
            public void Poly(params Vector3[] p)
            {
                Vector3 nn = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized, mid = Vector3.zero;
                foreach (var q in p) mid += q;
                bool flip = Vector3.Dot(nn, mid) < 0;
                if (flip) nn = -nn;
                int b = v.Count;
                foreach (var q in p) { v.Add(q); n.Add(nn); c.Add(edge ? new Color32(0, 255, 255, 255) : new Color32(255, 255, 255, 255)); }
                for (int i = 1; i < p.Length - 1; i++)
                {
                    t.Add(b);
                    t.Add(flip ? b + i + 1 : b + i);
                    t.Add(flip ? b + i : b + i + 1);
                }
            }

            public Mesh Done(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0);
                m.RecalculateBounds(); Tan(m);
                return m;
            }
        }

        /// Tangentes cualquiera pero estables: los shaders de carne proyectan la textura en tres ejes.
        public static void Tan(Mesh m)
        {
            var n = m.normals; var t = new Vector4[n.Length];
            for (int i = 0; i < n.Length; i++) { Vector3 a = Vector3.Cross(n[i], Mathf.Abs(n[i].y) < .95f ? Vector3.up : Vector3.right).normalized; t[i] = new Vector4(a.x, a.y, a.z, 1); }
            m.tangents = t;
        }

        public static Mesh Box(Vector3 s, float bevel)
        {
            float b = Mathf.Min(bevel, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * 0.45f);
            var key = new Vector4(s.x, s.y, s.z, b);
            if (boxes.TryGetValue(key, out var m) && m) return m;
            Vector3 h = s * 0.5f, k = h - Vector3.one * b;
            var g = new Builder();
            for (int a = 0; a < 3; a++)
            {
                int u = (a + 1) % 3, w = (a + 2) % 3;
                for (int s1 = -1; s1 <= 1; s1 += 2)
                {
                    Vector3 P(int su, int sw)
                    {
                        var p = Vector3.zero;
                        p[a] = s1 * h[a]; p[u] = su * k[u]; p[w] = sw * k[w];
                        return p;
                    }
                    g.edge = false; g.Poly(P(-1, -1), P(1, -1), P(1, 1), P(-1, 1)); g.edge = true;
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                    {
                        // Arista entre la cara a y la cara u.
                        Vector3 E(bool onA, int sw)
                        {
                            var p = Vector3.zero;
                            p[a] = s1 * (onA ? h[a] : k[a]); p[u] = s2 * (onA ? k[u] : h[u]); p[w] = sw * k[w];
                            return p;
                        }
                        g.Poly(E(true, -1), E(false, -1), E(false, 1), E(true, 1));
                    }
                }
            }
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                        g.Poly(new Vector3(x * h.x, y * k.y, z * k.z), new Vector3(x * k.x, y * h.y, z * k.z), new Vector3(x * k.x, y * k.y, z * h.z));
            return boxes[key] = g.Done("caja");
        }

        /// Bloque en cuña: caja biselada que cambia de ancho de abajo arriba.
        public static Mesh Taper(Vector2 low, Vector2 top, float h, float bevel)
        {
            var key = new Vector4(low.x + top.x * 100, low.y + top.y * 100, h, bevel + 1000); if (boxes.TryGetValue(key, out var old) && old) return old;
            var m = Object.Instantiate(Box(new Vector3(1, h, 1), bevel)); var v = m.vertices;
            float bx = bevel;
            for (int i = 0; i < v.Length; i++)
            {
                Vector2 s = Vector2.Lerp(low, top, v[i].y / h + .5f);
                // el bisel conserva su tamaño aunque la caja se estreche
                v[i].x = Mathf.Sign(v[i].x) * (s.x * .5f - (.5f - Mathf.Abs(v[i].x))); v[i].z = Mathf.Sign(v[i].z) * (s.y * .5f - (.5f - Mathf.Abs(v[i].z)));
            }
            m.vertices = v; m.RecalculateNormals(); m.RecalculateBounds(); Tan(m); m.name = "cuña"; return boxes[key] = m;
        }

        /// Cilindro de radio 0.5 y largo 1 a lo largo de Z.
        public static Mesh Tube()
        {
            if (tube) return tube;
            var g = new Builder();
            const int N = 12;
            var a = new Vector3[N]; var b = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                float r = i * Mathf.PI * 2 / N;
                a[i] = new Vector3(Mathf.Cos(r) * .5f, Mathf.Sin(r) * .5f, -.5f);
                b[i] = a[i] + Vector3.forward;
            }
            for (int i = 0; i < N; i++) { int j = (i + 1) % N; g.Poly(a[i], a[j], b[j], b[i]); }
            g.Poly(a); g.Poly(b);
            return tube = g.Done("tubo");
        }

        /// Esfera de radio 0.5 con normales suaves.
        public static Mesh Sphere()
        {
            if (sphere) return sphere;
            const int R = 10, S = 16;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= R; i++)
                for (int j = 0; j <= S; j++)
                {
                    float p = Mathf.PI * i / R, q = 2 * Mathf.PI * j / S;
                    var d = new Vector3(Mathf.Sin(p) * Mathf.Cos(q), Mathf.Cos(p), Mathf.Sin(p) * Mathf.Sin(q));
                    v.Add(d * .5f); n.Add(d);
                    if (i == R || j == S) continue;
                    int a = i * (S + 1) + j, b = a + S + 1;
                    t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            sphere = new Mesh { name = "esfera" };
            sphere.SetVertices(v); sphere.SetNormals(n); sphere.SetTriangles(t, 0);
            sphere.RecalculateBounds(); Tan(sphere);
            return sphere;
        }

        public static GameObject Make(string name, Mesh mesh, Material mat, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, bool shadow = true)
        {
            var o = new GameObject(name);
            o.transform.SetParent(parent, false);
            o.transform.localPosition = pos;
            o.transform.localEulerAngles = euler;
            o.transform.localScale = scale;
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = o.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = shadow;
            return o;
        }

        public static GameObject Part(Transform parent, Vector3 pos, Vector3 size, Color c, float bevel = .02f, Vector3 euler = default, float emit = 0, bool shadow = true)
            => Make("pieza", Box(size, bevel), Mats.Solid(c, 0, emit), parent, pos, euler, Vector3.one, shadow);

        public static GameObject Pipe(Transform parent, Vector3 pos, float radius, float length, Color c, float emit = 0, Vector3 euler = default, bool shadow = true)
            => Make("tubo", Tube(), Mats.Solid(c, 0, emit), parent, pos, euler, new Vector3(radius * 2, radius * 2, length), shadow);

        public static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }
    }

    public static class Lay
    {
        public const int World = 0, View = 1, Fighter = 4;
        public const int WorldMask = 1 << World, FighterMask = 1 << Fighter, HitMask = WorldMask | FighterMask;
    }
}
