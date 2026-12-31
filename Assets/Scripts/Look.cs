using UnityEngine;
using UnityEngine.Rendering;

namespace Voltaje
{
    /// Imagen: texturas generadas, marco HDR, sombra ambiental, brillos, rayos de sol y tono final.
    public class Look : MonoBehaviour
    {
        public static Look I;
        Camera world, gun; RenderTexture frame; Material mat; int w, h, q = -1; ReflectionProbe probe;
        public static Light Flash;

        public static void Init(Camera world, Camera gun)
        {
            Textures();
            var o = new GameObject("Salida"); DontDestroyOnLoad(o);
            var c = o.AddComponent<Camera>(); c.cullingMask = 0; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.depth = 10; c.allowHDR = false; c.allowMSAA = false; c.useOcclusionCulling = false;
            I = o.AddComponent<Look>(); I.world = world; I.gun = gun; I.mat = new Material(Resources.Load<Shader>("Post"));
            world.gameObject.AddComponent<Occlusion>().mat = I.mat;
            Flash = new GameObject("Fogonazo").AddComponent<Light>(); Flash.transform.SetParent(world.transform, false); Flash.transform.localPosition = new Vector3(.15f, -.05f, .9f); Flash.type = LightType.Point; Flash.range = 11; Flash.intensity = 0; Flash.shadows = LightShadows.None; Flash.renderMode = LightRenderMode.ForcePixel;
            I.Fit();
        }

        void Update()
        {
            if (Flash) { Flash.intensity = Mathf.MoveTowards(Flash.intensity, 0, Time.deltaTime * 60); Flash.enabled = Flash.intensity > 0; }
            if (Screen.width != w || Screen.height != h || q != Cfg.Quality) Fit();
        }

        void Fit()
        {
            if (Screen.width < 8 || Screen.height < 8) return;
            w = Screen.width; h = Screen.height; q = Cfg.Quality;
            var old = frame;
            var f = Application.isMobilePlatform && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float) ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.DefaultHDR;
            frame = new RenderTexture(w, h, 24, f) { name = "marco", antiAliasing = q == 3 ? 8 : q == 2 ? 4 : q == 1 ? 2 : 1, filterMode = FilterMode.Bilinear }; frame.Create();
            world.targetTexture = gun.targetTexture = frame; world.allowHDR = gun.allowHDR = true;
            world.depthTextureMode = q >= 2 ? DepthTextureMode.Depth : DepthTextureMode.None; world.GetComponent<Occlusion>().enabled = q >= 2;
            if (old) { old.Release(); Destroy(old); }
        }

        /// Reflejos reales del mapa: se capturan una vez al cargarlo.
        public void Capture(Vector3 at)
        {
            if (!probe) { probe = new GameObject("Reflejos").AddComponent<ReflectionProbe>(); DontDestroyOnLoad(probe.gameObject); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; probe.size = Vector3.one * 400; probe.cullingMask = Lay.WorldMask; probe.hdr = true; probe.farClipPlane = 250; probe.nearClipPlane = .2f; }
            probe.resolution = Cfg.Quality >= 2 ? 256 : 128; probe.transform.position = at; probe.RenderProbe();
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!frame) { Graphics.Blit(src, dst); return; }
            int n = q == 0 ? 0 : q == 1 ? 4 : 6; RenderTexture bloom = null, rays = null;
            var fmt = frame.format;
            if (n > 0)
            {
                var c = new RenderTexture[n]; int bw = w / 2, bh = h / 2;
                for (int i = 0; i < n; i++) { c[i] = RenderTexture.GetTemporary(Mathf.Max(2, bw), Mathf.Max(2, bh), 0, fmt); c[i].filterMode = FilterMode.Bilinear; Graphics.Blit(i == 0 ? frame : c[i - 1], c[i], mat, i == 0 ? 0 : 1); bw /= 2; bh /= 2; }
                for (int i = n - 1; i > 0; i--) { Graphics.Blit(c[i], c[i - 1], mat, 2); RenderTexture.ReleaseTemporary(c[i]); }
                bloom = c[0];
            }
            var sun = Game.I ? Game.I.sun : null;
            if (q >= 2 && sun)
            {
                Vector3 v = world.WorldToViewportPoint(world.transform.position - sun.transform.forward * 100); float on = v.z > 0 ? Mathf.Clamp01(1.6f - ((Vector2)v - Vector2.one * .5f).magnitude * 1.2f) : 0;
                if (on > .01f)
                {
                    mat.SetVector("_SunPos", new Vector4(v.x, v.y, on, w / (float)h)); mat.SetColor("_SunCol", sun.color * .2f);
                    var a = RenderTexture.GetTemporary(w / 3, h / 3, 0, RenderTextureFormat.ARGB32); rays = RenderTexture.GetTemporary(w / 3, h / 3, 0, RenderTextureFormat.ARGB32); a.filterMode = rays.filterMode = FilterMode.Bilinear; a.wrapMode = TextureWrapMode.Clamp;
                    Graphics.Blit(null, a, mat, 4); Graphics.Blit(a, rays, mat, 5); RenderTexture.ReleaseTemporary(a);
                }
            }
            mat.SetTexture("_Bloom", bloom ? bloom : (Texture)Texture2D.blackTexture); mat.SetTexture("_Rays", rays ? rays : (Texture)Texture2D.blackTexture);
            mat.SetVector("_K", new Vector4(Arena.I ? Arena.I.exposure : 1, .16f, q >= 2 ? .55f : .25f, .55f));
            Graphics.Blit(frame, dst, mat, 3);
            if (bloom) RenderTexture.ReleaseTemporary(bloom); if (rays) RenderTexture.ReleaseTemporary(rays);
        }

        // ---------- Texturas generadas ----------
        static void Textures()
        {
            const int N = 512; var rnd = new System.Random(7);
            float[][] lat = new float[4][]; for (int i = 0; i < 4; i++) { lat[i] = new float[65536]; for (int k = 0; k < 65536; k++) lat[i][k] = (float)rnd.NextDouble(); }
            float V(int L, float x, float y, int per) { int a = (int)x, b = (int)y; float u = x - a, v = y - b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); a %= per; b %= per; int a1 = (a + 1) % per, b1 = (b + 1) % per; var l = lat[L]; float p = l[b * 256 + a], q = l[b * 256 + a1], r = l[b1 * 256 + a], s = l[b1 * 256 + a1]; return p + (q - p) * u + (r - p + (p - q - r + s) * u) * v; }
            var scr = new float[N * N];
            for (int i = 0; i < 150; i++) { float x = rnd.Next(N), y = rnd.Next(N), a = (float)rnd.NextDouble() * 6.28f, k = .3f + (float)rnd.NextDouble() * .7f; int len = 15 + rnd.Next(110); for (int j = 0; j < len; j++) { a += ((float)rnd.NextDouble() - .5f) * .03f; x += Mathf.Cos(a); y += Mathf.Sin(a); int id = (((int)y % N + N) % N) * N + ((int)x % N + N) % N; scr[id] = Mathf.Max(scr[id], k * Mathf.Sin(Mathf.PI * j / len)); } }
            var h = new float[N * N]; var px = new Color32[N * N]; var nn = new Color32[N * N]; byte B(float f) => (byte)(Mathf.Clamp01(f) * 255);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float big = V(0, u * 4, v * 4, 4) * .42f + V(1, u * 9, v * 9, 9) * .27f + V(2, u * 21, v * 21, 21) * .18f + V(3, u * 50, v * 50, 50) * .13f; big = (big - .5f) * 1.5f + .5f;
                float fine = V(1, u * 128, v * 128, 128) * .5f + V(2, u * 250, v * 250, 250) * .5f, pit = Mathf.Clamp01((V(3, u * 64, v * 64, 64) - .8f) * 5);
                int i = y * N + x; h[i] = big * .5f + fine * .28f - pit * .3f - scr[i] * .18f; px[i] = new Color32(B(big), B(fine), B(scr[i]), B(1 - pit));
            }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float dx = h[y * N + (x + 1) % N] - h[y * N + (x + N - 1) % N], dy = h[(y + 1) % N * N + x] - h[(y + N - 1) % N * N + x]; nn[y * N + x] = new Color32(B(.5f - dx * 1.6f), B(.5f - dy * 1.6f), 255, 255); }
            Texture2D Make(Color32[] c) { var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 }; t.SetPixels32(c); t.Apply(true, true); return t; }
            Shader.SetGlobalTexture("_Detalle", Make(px)); Shader.SetGlobalTexture("_DetalleN", Make(nn));
        }
    }

    /// Oscurece esquinas y contactos en la camara del mundo.
    public class Occlusion : MonoBehaviour
    {
        public Material mat; Camera cam;
        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!cam) cam = GetComponent<Camera>();
            float t = Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2); mat.SetVector("_Tan", new Vector2(t * cam.aspect, t));
            int d = Cfg.Quality == 3 ? 1 : 2; var a = RenderTexture.GetTemporary(src.width / d, src.height / d, 0, RenderTextureFormat.R8, RenderTextureReadWrite.Linear); a.filterMode = FilterMode.Bilinear;
            Graphics.Blit(null, a, mat, 6); mat.SetTexture("_Ao", a); Graphics.Blit(src, dst, mat, 7); RenderTexture.ReleaseTemporary(a);
        }
    }
}