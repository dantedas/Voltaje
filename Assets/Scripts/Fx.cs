using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Efectos visuales reutilizables (sin crear basura durante la partida).
    public class Fx : MonoBehaviour
    {
        public static Fx I;

        class Bit { public GameObject o; public Transform t; public MeshRenderer r; public MeshFilter f; public Vector3 v, spin, a, b; public float age, life, grav, alpha; public Color c; public bool solid; }
        struct Cloud { public Vector3 p; public float r, end; }

        readonly List<Bit> live = new List<Bit>();
        readonly Stack<Bit> free = new Stack<Bit>();
        readonly List<Cloud> clouds = new List<Cloud>();
        MaterialPropertyBlock block;
        static readonly RaycastHit[] hits = new RaycastHit[24];
        static readonly int ColorId = Shader.PropertyToID("_Color");
        Mesh cube;

        void Awake() { I = this; block = new MaterialPropertyBlock(); cube = Geo.Box(Vector3.one, .06f); }

        /// Rayo que ignora al dueño y a sus aliados.
        public static bool Trace(Fighter owner, Vector3 o, Vector3 dir, float dist, float radius, out RaycastHit best)
        {
            int n = radius > 0 ? Physics.SphereCastNonAlloc(o, radius, dir, hits, dist, Lay.HitMask) : Physics.RaycastNonAlloc(o, dir, hits, dist, Lay.HitMask);
            best = default; float bd = float.MaxValue; bool ok = false;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= bd || hits[i].collider.GetComponent<Vidrio>()) continue;
                if (hits[i].collider.gameObject.layer == Lay.Fighter)
                {
                    var f = hits[i].collider.GetComponentInParent<Fighter>();
                    if (!f || f == owner || f.team == owner.team && !Expo.Live(owner)) continue;
                }
                best = hits[i]; bd = best.distance; ok = true;
            }
            return ok;
        }

        Bit Get(Mesh m, Material mat, Color c, float life, bool solid)
        {
            Bit b;
            if (free.Count > 0) b = free.Pop();
            else
            {
                b = new Bit { o = new GameObject("fx") };
                b.t = b.o.transform; b.t.SetParent(transform, false);
                b.f = b.o.AddComponent<MeshFilter>(); b.r = b.o.AddComponent<MeshRenderer>();
                b.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.r.receiveShadows = false;
            }
            b.o.SetActive(true);
            b.f.sharedMesh = m; b.r.sharedMaterial = mat;
            b.c = c; b.life = life; b.age = 0; b.solid = solid; b.v = b.spin = Vector3.zero; b.grav = 0; b.alpha = 1;
            b.t.rotation = Quaternion.identity;
            if (solid) b.r.SetPropertyBlock(null);
            live.Add(b);
            Paint(b, 0);
            return b;
        }

        void Paint(Bit b, float k)
        {
            if (b.solid) return;
            var c = b.c; c.a = b.alpha * (1 - k);
            block.SetColor(ColorId, c);
            b.r.SetPropertyBlock(block);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                b.age += dt;
                if (b.age >= b.life) { b.o.SetActive(false); free.Push(b); live[i] = live[live.Count - 1]; live.RemoveAt(live.Count - 1); continue; }
                float k = b.age / b.life;
                b.v.y -= b.grav * dt;
                b.t.position += b.v * dt;
                if (b.spin != Vector3.zero) b.t.Rotate(b.spin * dt);
                b.t.localScale = Vector3.LerpUnclamped(b.a, b.b, 1 - (1 - k) * (1 - k));
                Paint(b, k * k);
            }
            clouds.RemoveAll(c => c.end < Time.time);
        }

        public void Clear()
        {
            foreach (var b in live) { b.o.SetActive(false); free.Push(b); }
            live.Clear(); clouds.Clear();
        }

        public void Tracer(Vector3 a, Vector3 z, Color c, float w, float life)
        {
            Vector3 d = z - a; float l = d.magnitude;
            if (l < .3f) return;
            var b = Get(Geo.Tube(), Mats.Glow(), c, life, false);
            b.t.position = (a + z) * .5f; b.t.rotation = Quaternion.LookRotation(d);
            b.a = new Vector3(w * 2, w * 2, l); b.b = new Vector3(0, 0, l);
        }

        public void Flash(Vector3 p, Color c, float s)
        {
            var b = Get(Geo.Sphere(), Mats.Glow(), Color.Lerp(c, Color.white, .5f), .06f, false);
            b.t.position = p; b.a = Vector3.one * s; b.b = Vector3.one * s * .3f;
        }

        public void Puff(Vector3 p, Color c, float s, float life)
        {
            var b = Get(Geo.Sphere(), Mats.Glow(), c, life, false);
            b.alpha = .45f; b.t.position = p; b.a = Vector3.one * s; b.b = Vector3.one * s * .1f;
        }

        public void Ring(Vector3 p, Vector3 n, Color c, float s)
        {
            var b = Get(Geo.Tube(), Mats.Glow(), c, .3f, false);
            b.alpha = .5f; b.t.position = p; b.t.rotation = Quaternion.LookRotation(n);
            b.a = new Vector3(s * .3f, s * .3f, .03f); b.b = new Vector3(s * 1.6f, s * 1.6f, .01f);
        }

        public void Sparks(Vector3 p, Color c, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var b = Get(cube, Mats.Glow(), c, .25f + Random.value * .2f, false);
                b.t.position = p; b.v = Random.onUnitSphere * (3 + Random.value * 6); b.grav = 14; b.spin = Random.onUnitSphere * 600;
                b.a = Vector3.one * .09f; b.b = Vector3.zero;
            }
        }

        public void Impact(Vector3 p, Vector3 n, Color c)
        {
            for (int i = 0; i < 3; i++)
            {
                var b = Get(cube, Mats.Glow(), c, .16f + Random.value * .14f, false);
                b.t.position = p; b.v = (n + Random.insideUnitSphere * .9f) * (2 + Random.value * 4); b.grav = 10;
                b.a = Vector3.one * .06f; b.b = Vector3.zero;
            }
            var m = Get(Geo.Tube(), Mats.Glow(), c, 1.2f, false);
            m.alpha = .6f; m.t.position = p + n * .01f; m.t.rotation = Quaternion.LookRotation(n);
            m.a = new Vector3(.1f, .1f, .005f); m.b = new Vector3(.07f, .07f, .005f);
        }

        public void Explosion(Vector3 p, float r, Color c)
        {
            var b = Get(Geo.Sphere(), Mats.Glow(), Color.Lerp(c, Color.white, .6f), .16f, false);
            b.t.position = p; b.a = Vector3.one * r * .6f; b.b = Vector3.one * r * 1.2f;
            b = Get(Geo.Sphere(), Mats.Smoke(), c, .38f, false);
            b.alpha = .75f; b.t.position = p; b.a = Vector3.one * r * .4f; b.b = Vector3.one * r * 1.8f;
            Ring(p, Vector3.up, c, r * 1.2f);
            for (int i = 0; i < 14; i++)
            {
                var s = Get(cube, Mats.Solid(i % 2 == 0 ? c : Pal.Cream, 0, .4f), c, .5f + Random.value * .5f, true);
                s.t.position = p; s.v = (Random.onUnitSphere + Vector3.up * .6f) * (6 + Random.value * 9); s.grav = 22; s.spin = Random.onUnitSphere * 700;
                s.a = Vector3.one * (.1f + Random.value * .15f); s.b = Vector3.zero;
            }
        }

        public void Burst(Vector3 feet, Vector3 v, Color c)
        {
            for (int i = 0; i < 26; i++)
            {
                var s = Get(cube, Mats.Solid(i % 3 == 0 ? Pal.C(0x25323D) : i % 3 == 1 ? c : Pal.Cream), c, .7f + Random.value * .7f, true);
                s.t.position = feet + new Vector3(Random.Range(-.25f, .25f), Random.Range(.1f, 1.7f), Random.Range(-.25f, .25f));
                s.v = v + Random.onUnitSphere * (2 + Random.value * 5) + Vector3.up * 3; s.grav = 20; s.spin = Random.onUnitSphere * 600;
                s.a = Vector3.one * (.12f + Random.value * .16f); s.b = Vector3.zero;
            }
            Ring(feet + Vector3.up, Vector3.up, c, 2.5f);
        }

        public void SmokeCloud(Vector3 p, float r)
        {
            const float T = 8;
            clouds.Add(new Cloud { p = p + Vector3.up * r * .25f, r = r * .85f, end = Time.time + T * .85f });
            for (int i = 0; i < 16; i++)
            {
                var b = Get(Geo.Sphere(), Mats.Smoke(), Color.Lerp(Pal.C(0xD8DCE8), Pal.C(0x9FA8C4), Random.value), T, false);
                var o = Random.insideUnitSphere; o.y = Mathf.Abs(o.y) * .7f;
                b.t.position = p + o * r * .65f; b.v = o * .15f; b.a = Vector3.one * r * .5f; b.b = Vector3.one * r * (1 + Random.value * .4f);
            }
        }

        public bool SmokeBlocks(Vector3 a, Vector3 b)
        {
            foreach (var c in clouds)
            {
                Vector3 d = b - a; float t = Mathf.Clamp01(Vector3.Dot(c.p - a, d) / Mathf.Max(.01f, d.sqrMagnitude));
                if ((a + d * t - c.p).sqrMagnitude < c.r * c.r) return true;
            }
            return false;
        }
    }

    /// Todo el sonido se sintetiza al arrancar: no hay archivos de audio.
    public class Sfx : MonoBehaviour
    {
        static Sfx I;
        const int Rate = 44100;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] pool; int at;
        AudioSource music;
        static readonly System.Random rng = new System.Random(7);

        public static void Init(GameObject host)
        {
            I = host.AddComponent<Sfx>();
            I.pool = new AudioSource[28];
            for (int i = 0; i < I.pool.Length; i++)
            {
                var o = new GameObject("voz"); o.transform.SetParent(host.transform, false);
                var s = I.pool[i] = o.AddComponent<AudioSource>();
                s.playOnAwake = false; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 4; s.maxDistance = 60;
            }
            Make();
            I.music = host.AddComponent<AudioSource>();
            I.music.clip = Song(); I.music.loop = true; I.music.ignoreListenerPause = true; I.music.volume = Cfg.Music * .5f; I.music.Play();
        }

        void Update() { if (music) music.volume = Cfg.Music * .5f; }

        static AudioClip Clip(string name, float len, System.Func<float, float> f)
        {
            int n = (int)(len * Rate); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                d[i] = Mathf.Clamp(f(t), -1, 1) * Mathf.Min(1, (n - i) / 200f);
            }
            var c = AudioClip.Create(name, n, 1, Rate, false); c.SetData(d, 0);
            return clips[name] = c;
        }

        static float N() => (float)rng.NextDouble() * 2 - 1;
        static float Sin(float p) => Mathf.Sin(p * Mathf.PI * 2);
        static float E(float t, float k) => Mathf.Exp(-t * k);
        // Fase de un barrido exponencial de f0 a f1.
        static float Sweep(float t, float f0, float f1, float k) => f1 * t + (f0 - f1) * (1 - Mathf.Exp(-k * t)) / k;

        static System.Func<float, float> Noise(float cut)
        {
            float y = 0;
            return _ => y += (N() - y) * cut;
        }

        static void Make()
        {
            Cfg.F("_", 0);
            foreach (var l in Weapons.BySlot) foreach (var d in l)
                if (d.kind == Kind.Ray || d.kind == Kind.Shot)
                {
                    var body = Noise(Mathf.Clamp(.25f * d.pitch, .08f, .8f)); float len = d.len, p = d.pitch, th = d.thump;
                    bool energy = d.charge > 0 || d.id == "soplete" || d.id == "rebote";
                    Clip("w_" + d.id, len + .08f, t =>
                        body(t) * E(t, 5 / len) * (energy ? .5f : 1.5f)
                        + Sin(Sweep(t, 190 * p, 48, 28)) * E(t, 7 / len) * th * .8f
                        + (energy ? Sin(Sweep(t, 1500 * p, 260, 16)) * E(t, 5 / len) * .4f : N() * E(t, 160) * .5f));
                }
            var a = Noise(.12f); Clip("dash", .3f, t => a(t) * Mathf.Sin(Mathf.Min(1, t / .3f) * Mathf.PI) * 2.2f + Sin(Sweep(t, 700, 180, 9)) * E(t, 12) * .15f);
            var b = Noise(.09f); Clip("slide", .5f, t => b(t) * E(t, 5) * 1.8f);
            Clip("jump", .13f, t => Sin(Sweep(t, 210, 420, 14)) * E(t, 22) * .6f);
            Clip("jump2", .17f, t => Sin(Sweep(t, 330, 760, 14)) * E(t, 18) * .5f);
            var c0 = Noise(.06f); Clip("land", .16f, t => c0(t) * E(t, 26) * 2.5f + Sin(Sweep(t, 110, 45, 20)) * E(t, 22) * .7f);
            Clip("pad", .45f, t => Sin(Sweep(t, 180, 980, 5)) * E(t, 7) * .5f + Sin(Sweep(t, 90, 490, 5)) * E(t, 7) * .4f);
            Clip("cadena", .42f, t => { float v = 0; for (int i = 0; i < 7; i++) { float q = t - i * .052f - (i % 3) * .009f; if (q > 0) v += (Sin(q * (2300 + i % 4 * 410)) * .5f + Sin(q * (3700 + i % 3 * 520)) * .35f + N() * .35f) * E(q, 48) * (1 - i * .09f); } return v * .5f; });
            Clip("swap", .1f, t => (N() * E(t, 90) + N() * E(Mathf.Abs(t - .05f), 130)) * .4f);
            Clip("reload", .5f, t => (N() * E(Mathf.Abs(t - .03f), 120) + N() * E(Mathf.Abs(t - .24f), 100) + Sin(t * 900) * E(Mathf.Abs(t - .43f), 90)) * .45f);
            Clip("charge", .42f, t => Sin(Sweep(t, 240, 1500, 2.2f)) * t * 1.6f);
            Clip("hit", .07f, t => Sin(t * 1250) * E(t, 55) * .8f);
            Clip("head", .16f, t => (Sin(t * 1850) + Sin(t * 2775) * .5f) * E(t, 26) * .6f);
            Clip("kill", .4f, t => (Sin(t * 660) * E(t, 14) + (t > .08f ? Sin(t * 990) * E(t - .08f, 10) : 0)) * .55f);
            var e0 = Noise(.05f); Clip("death", .5f, t => e0(t) * E(t, 8) * 2.6f + Sin(Sweep(t, 420, 60, 9)) * E(t, 8) * .4f);
            var g = Noise(.07f); Clip("boom", .9f, t => g(t) * E(t, 5) * 3.6f + Sin(Sweep(t, 130, 30, 9)) * E(t, 5) * .9f);
            Clip("spring", .5f, t => Sin(Sweep(t, 160, 620, 7) + Sin(t * 26) * .4f) * E(t, 7) * .8f);
            var h = Noise(.2f); Clip("smoke", 1.1f, t => h(t) * E(t, 3) * .9f);
            Clip("bounce", .07f, t => Sin(Sweep(t, 900, 500, 30)) * E(t, 60) * .6f);
            var s1 = Noise(.22f); Clip("swing", .2f, t => s1(t) * Mathf.Sin(t / .2f * Mathf.PI) * 1.3f);
            var s2 = Noise(.08f); Clip("swingbig", .36f, t => s2(t) * Mathf.Sin(t / .36f * Mathf.PI) * 2.4f);
            var k3 = Noise(.3f); Clip("saw", .2f, t => (Mathf.Repeat(t * 95, 1) - .5f + (Mathf.Repeat(t * 143, 1) - .5f) * .6f + k3(t) * .8f) * Mathf.Min(1, t * 60) * Mathf.Clamp01((.2f - t) * 12) * .6f);
            var s3 = Noise(.14f); Clip("throw", .18f, t => s3(t) * Mathf.Sin(t / .18f * Mathf.PI) * 1.4f);
            Clip("heal", .6f, t => (Sin(t * 392) * E(t, 7) + (t > .1f ? Sin(t * 523) * E(t - .1f, 7) : 0) + (t > .2f ? Sin(t * 659) * E(t - .2f, 7) : 0)) * .35f);
            var k1 = Noise(.1f); Clip("splat", .35f, t => k1(t) * E(t, 11) * (1.6f + Sin(t * 31) * .9f) + Sin(Sweep(t, 160, 50, 16)) * E(t, 14) * .4f);
            var k2 = Noise(.13f); Clip("crunch", .6f, t => k2(t) * E(t, 7) * (1.7f + Sin(t * 23) * .9f) + (N() * E(t, 60) + (t > .05f ? N() * E(t - .05f, 80) : 0) + (t > .11f ? N() * E(t - .11f, 70) : 0)) * .55f + Sin(Sweep(t, 120, 38, 12)) * E(t, 9) * .6f);
            Clip("hurt", .14f, t => (Sin(Sweep(t, 230, 90, 18)) + N() * .3f) * E(t, 22) * .8f);
            Clip("deny", .14f, t => Mathf.Sign(Sin(t * 150)) * E(t, 20) * .25f);
            Clip("click", .05f, t => Sin(t * 820) * E(t, 80) * .5f);
            Clip("latido", .5f, t => (Sin(Sweep(t, 75, 38, 14)) * E(t, 13) + (t > .17f ? Sin(Sweep(t - .17f, 62, 32, 14)) * E(t - .17f, 13) * .75f : 0)) * 1.5f);
            var p1 = Noise(.11f); Clip("paso_m", .42f, t => p1(t) * E(t, 22) * 2.2f + Sin(Sweep(t, 95, 40, 22)) * E(t, 15) * .9f + (Sin(t * 412) + Sin(t * 687) * .7f + Sin(t * 1103) * .4f) * E(t, 17) * .13f + (t > .07f ? N() * E(t - .07f, 60) * .22f : 0));
            var p2 = Noise(.35f); Clip("garra_m", .16f, t => p2(t) * E(t, 34) * 1.1f + (t > .05f ? p2(t) * E(t - .05f, 60) * .9f : 0) + Sin(t * 1720) * E(t, 60) * .12f);
            var p3 = Noise(.25f); Clip("servo", .34f, t => (Mathf.Repeat(Sweep(t, 90, 260, 4), 1) - .5f + Sin(Sweep(t, 420, 980, 5)) * .35f + p3(t) * .3f) * Mathf.Sin(Mathf.Min(1, t / .34f) * Mathf.PI) * .6f);
            var p4 = Noise(.3f); Clip("chirrido", 1.15f, t => { float w = 1 + .06f * Sin(t * 31) + .03f * Sin(t * 47); float v = Mathf.Repeat(Sweep(t, 760, 260, 1.6f) * w, 1) - .5f + (Mathf.Repeat(Sweep(t, 1130, 410, 1.7f) * w, 1) - .5f) * .6f + p4(t) * 1.4f; return v * Mathf.Min(1, t * 25) * Mathf.Clamp01((1.15f - t) * 2.6f) * .75f; });
            var p5 = Noise(.5f); Clip("siseo", .7f, t => p5(t) * Mathf.Sin(Mathf.Min(1, t / .7f) * Mathf.PI) * (.6f + .4f * Sin(t * 19)) * 1.1f);
            Clip("beep", .14f, t => Sin(t * 587) * E(t, 18) * .5f);
            Clip("go", .45f, t => (Sin(t * 880) + Sin(t * 1320) * .4f) * E(t, 8) * .45f);
            Clip("win", 1.2f, t => { float v = 0; float[] f = { 440, 554, 659, 880 }; for (int i = 0; i < 4; i++) if (t > i * .12f) v += Sin(t * f[i]) * E(t - i * .12f, 4); return v * .25f; });
            Clip("lose", 1.2f, t => { float v = 0; float[] f = { 392, 330, 262, 196 }; for (int i = 0; i < 4; i++) if (t > i * .16f) v += Sin(t * f[i]) * E(t - i * .16f, 4); return v * .25f; });
        }

        /// Bucle musical original generado: bajo, bombo, platos y un arpegio al azar con semilla fija.
        static AudioClip Song()
        {
            const int R = 22050; const float Bpm = 126;
            float beat = 60 / Bpm; int n = (int)(R * beat * 32); var d = new float[n];
            var r = new System.Random(2217);
            int[] roots = { 45, 41, 48, 43 }, scale = { 0, 3, 5, 7, 10, 12, 15 };
            float Hz(int m) => 440 * Mathf.Pow(2, (m - 69) / 12f);
            void Add(float start, float len, System.Func<float, float> f) { int s = (int)(start * R), m = (int)(len * R); for (int i = 0; i < m; i++) d[(s + i) % n] += f(i / (float)R); }
            for (int s = 0; s < 128; s++)
            {
                float t0 = s * beat / 4; int bar = s / 16; int root = roots[bar / 2 % 4];
                if (s % 4 == 0) Add(t0, .22f, t => Sin(Sweep(t, 140, 44, 30)) * E(t, 14) * .5f);
                if (s % 4 == 2) Add(t0, .05f, t => ((float)r.NextDouble() - .5f) * E(t, 90) * .16f);
                if (s % 16 == 4 || s % 16 == 12) Add(t0, .14f, t => ((float)r.NextDouble() - .5f) * E(t, 28) * .3f);
                if (s % 8 != 0 && s % 8 != 5 && s % 4 != 0) { float f = Hz(root - 12); Add(t0, .15f, t => (Sin(t * f) + Sin(t * f * 2) * .35f) * E(t, 9) * .24f); }
                if (bar >= 2 && r.NextDouble() < .48) { float f = Hz(root + 24 + scale[r.Next(scale.Length)] % 24); Add(t0, .5f, t => (Sin(t * f) + Sin(t * f * 3) * .12f) * E(t, 9) * .085f); Add(t0 + beat * .75f, .4f, t => Sin(t * f) * E(t, 10) * .035f); }
                if (s % 32 == 0) for (int k = 0; k < 3; k++) { float f = Hz(root + 12 + new[] { 0, 7, 15 }[k]); Add(t0, beat * 8, t => Sin(t * f + Sin(t * 5) * .02f) * Mathf.Min(1, t * 2) * Mathf.Min(1, (beat * 8 - t) * 2) * .035f); }
            }
            for (int i = 0; i < n; i++) d[i] = d[i] / (1 + Mathf.Abs(d[i]) * .4f);
            var c = AudioClip.Create("musica", n, 1, R, false); c.SetData(d, 0);
            return c;
        }

        static void Play(string name, Vector3 p, float vol, bool flat, float pitch)
        {
            if (!I || !clips.TryGetValue(name, out var c)) return;
            var s = I.pool[I.at++ % I.pool.Length];
            s.Stop();
            s.transform.position = p; s.spatialBlend = flat ? 0 : 1; s.pitch = pitch; s.volume = vol; s.clip = c;
            s.Play();
        }

        public static void At(string name, Vector3 p, float vol, Fighter who = null) { if (who != null && who.Quiet && !who.isPlayer && (name == "jump" || name == "jump2" || name == "land" || name == "slide" || name == "swap")) return; Go(name, p, vol, who); }
        static void Go(string name, Vector3 p, float vol, Fighter who) => Play(name, p, vol, who != null && who.isPlayer, Random.Range(.95f, 1.05f));
        public static void Ui(string name) => Play(name, Vector3.zero, .7f, true, 1);
        public static void Shot(WeaponDef d, Fighter who) => Play("w_" + d.id, who.Eye, d.rpm > 1200 ? .25f : d.rpm > 700 ? .45f : .6f, who.isPlayer, Random.Range(.94f, 1.06f));
    }
}
