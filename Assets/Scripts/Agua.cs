using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Charca poco honda: refleja en tiempo real y la sangre la va tiñendo.
    public class Agua : MonoBehaviour
    {
        const int N = 96;
        public static readonly List<Agua> All = new List<Agua>();
        Vector2 half; float[] dye = new float[N * N], next = new float[N * N]; readonly Color32[] px = new Color32[N * N];
        Texture2D tex; RenderTexture refl; Material mat; float wait; bool dirty, wet; static bool mirroring; static Camera cam;

        public float depth; float fogA, fogB; Color fogC; bool inside;
        /// Hay agua honda aquí: top es la altura de la superficie.
        public static bool Deep(Vector3 feet, float min, out float top)
        {
            foreach (var a in All)
            {
                Vector3 l = feet - a.transform.position; if (a.depth < 1 || Mathf.Abs(l.x) > a.half.x || Mathf.Abs(l.z) > a.half.y || l.y > -min || l.y < -a.depth - 1) continue;
                top = a.transform.position.y; return true;
            }
            top = 0; return false;
        }
        void Submerge()
        {
            var c = Camera.main; if (!c) return; Vector3 l = c.transform.position - transform.position;
            bool now = depth >= 1 && Mathf.Abs(l.x) < half.x && Mathf.Abs(l.z) < half.y && l.y < 0 && l.y > -depth - 1;
            if (now == inside) return; inside = now;
            if (now) { fogC = RenderSettings.fogColor; fogA = RenderSettings.fogStartDistance; fogB = RenderSettings.fogEndDistance; RenderSettings.fogColor = Color.Lerp(new Color(.04f, .22f, .28f), new Color(.2f, .01f, .01f), Mathf.Clamp01(Amount * 2)); RenderSettings.fogStartDistance = 0; RenderSettings.fogEndDistance = 11; }
            else { RenderSettings.fogColor = fogC; RenderSettings.fogStartDistance = fogA; RenderSettings.fogEndDistance = fogB; }
        }

        /// El charco va en el primer trozo de suelo libre.
        public static void Puddle(Transform parent, bool big)
        {
            Physics.SyncTransforms();
            foreach (float size in new[] { big ? 12f : 9f, 7f, 5f, 3.5f })
                for (int r = 0; r <= 20; r += 2)
                    for (int a = 0; a < (r == 0 ? 1 : 16); a++)
                    {
                        var at = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward * r; float half = size / 2;
                        if (Physics.CheckBox(at + Vector3.up * .9f, new Vector3(half, .7f, half), Quaternion.identity, Lay.WorldMask)) continue;
                        bool floor = true;
                        for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) floor &= Physics.Raycast(at + new Vector3(x * half, .6f, z * half), Vector3.down, out var h, 1, Lay.WorldMask) && Mathf.Abs(h.point.y) < .03f;
                        if (floor) { Make(parent, at + Vector3.up * .045f, size, size); return; }
                    }
        }

        public static void Make(Transform parent, Vector3 at, float w, float d, float depth = 0)
        {
            var o = new GameObject("agua") { layer = 30 }; o.transform.SetParent(parent, false); o.transform.position = at;
            var a = o.AddComponent<Agua>(); a.depth = depth; a.half = new Vector2(w, d) / 2;
            var m = new Mesh { name = "agua" };
            m.vertices = new[] { new Vector3(-w / 2, 0, -d / 2), new Vector3(-w / 2, 0, d / 2), new Vector3(w / 2, 0, d / 2), new Vector3(w / 2, 0, -d / 2) };
            m.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }; m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            o.AddComponent<MeshFilter>().sharedMesh = m;
            a.mat = new Material(Resources.Load<Shader>("Agua")); a.tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; a.tex.SetPixels32(a.px); a.tex.Apply(); a.mat.SetTexture("_Dye", a.tex);
            o.AddComponent<MeshRenderer>().sharedMaterial = a.mat;
        }
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        void OnDestroy() { if (refl) { refl.Release(); Destroy(refl); } Destroy(tex); Destroy(mat); }

        /// Algo sangra en este punto: si cae sobre agua, la tiñe.
        public static void Bleed(Vector3 p, float amount, float radius)
        {
            foreach (var a in All)
            {
                Vector3 l = p - a.transform.position; if (Mathf.Abs(l.x) > a.half.x || Mathf.Abs(l.z) > a.half.y || l.y < -a.depth - .5f || l.y > 2.5f) continue;
                float cx = (l.x / a.half.x * .5f + .5f) * N, cy = (l.z / a.half.y * .5f + .5f) * N, rx = Mathf.Max(1.5f, radius / (a.half.x * 2) * N);
                for (int y = Mathf.Max(0, (int)(cy - rx)); y < Mathf.Min(N, cy + rx + 1); y++)
                    for (int x = Mathf.Max(0, (int)(cx - rx)); x < Mathf.Min(N, cx + rx + 1); x++)
                    {
                        float k = 1 - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / rx; if (k > 0) a.dye[y * N + x] = Mathf.Min(1.5f, a.dye[y * N + x] + k * amount);
                    }
                a.wet = a.dirty = true;
            }
        }
        public float Amount { get { float s = 0; foreach (var v in dye) s += Mathf.Min(1, v); return s / (N * N); } }

        void Update()
        {
            Submerge();
            if (!wet || (wait -= Time.deltaTime) > 0) return; wait = .12f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int i = y * N + x; float v = dye[i];
                    float l = x > 0 ? dye[i - 1] : v, r = x < N - 1 ? dye[i + 1] : v, dn = y > 0 ? dye[i - N] : v, up = y < N - 1 ? dye[i + N] : v;
                    next[i] = (v * 3 + l + r + dn + up) / 7 * .9993f;
                    px[i].a = (byte)(Mathf.Min(1, next[i]) * 255);
                }
            (dye, next) = (next, dye); tex.SetPixels32(px); tex.Apply();
        }

        void OnWillRenderObject()
        {
            var src = Camera.current; if (mirroring || Application.isMobilePlatform || !src || src == cam || src.cameraType != CameraType.Game || src.transform.position.y < transform.position.y) return;
            mirroring = true;
            if (!cam) { var o = new GameObject("espejo") { hideFlags = HideFlags.HideAndDontSave }; cam = o.AddComponent<Camera>(); cam.enabled = false; }
            if (!refl) { refl = new RenderTexture(Screen.width / 2 + 1, Screen.height / 2 + 1, 24); mat.SetTexture("_Ref", refl); mat.SetFloat("_Has", 1); }
            float h = transform.position.y;
            var mirror = Matrix4x4.Translate(Vector3.up * h * 2) * Matrix4x4.Scale(new Vector3(1, -1, 1));
            cam.CopyFrom(src); cam.targetTexture = refl; cam.cullingMask = src.cullingMask & ~(1 << 30); cam.depthTextureMode = DepthTextureMode.None;
            cam.worldToCameraMatrix = src.worldToCameraMatrix * mirror;
            Vector3 n = cam.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized, pt = cam.worldToCameraMatrix.MultiplyPoint(new Vector3(0, h + .02f, 0));
            cam.projectionMatrix = src.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(pt, n)));
            GL.invertCulling = true; cam.Render(); GL.invertCulling = false;
            mirroring = false;
        }
    }
}