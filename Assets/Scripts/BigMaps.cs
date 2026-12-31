using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Mapas grandes del modo Asesino: bosque, fabrica, hospital y pueblo abandonados.
    public partial class Arena
    {
        public const int Big0 = 6; public bool Big => index >= Big0 && index < Hall;
        /// Escondites: quieto ahi dentro, el asesino no te ve si no se acerca.
        public readonly List<Vector3> hides = new List<Vector3>();
        /// Salidas posibles, siempre junto al borde.
        public readonly List<Vector3> outs = new List<Vector3>();
        public bool Hidden(Vector3 p) { foreach (var h in hides) if ((h - p).sqrMagnitude < 1.7f) return true; return false; }
        /// Textura de cada color del mapa: vale tambien para sus tonos mas claros u oscuros.
        readonly List<(Vector3 c, string k)> cover = new List<(Vector3, string)>();
        static Vector3 Hue(Color c) => new Vector3(c.r, c.g, c.b).normalized;
        void Paint(string k, params Color[] l) { foreach (var c in l) cover.Add((Hue(c), k)); }
        string Cover(Color c) { var h = Hue(c); string k = null; float best = .0045f; foreach (var q in cover) { float d = (q.c - h).magnitude; if (d < best) { best = d; k = q.k; } } return k; }
        void Out(float x, float z) { outs.Add(new Vector3(x, 0, z)); outs.Add(new Vector3(-x, 0, -z)); }

        // ---------- Piezas ----------
        /// Muro recto a lo largo de x o de z. o: huecos como desde, hasta, abajo, arriba.
        void W(float x0, float z0, float x1, float z1, float y, float h, Color c, bool twin, float t, params float[] o)
        {
            bool ax = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float len = ax ? x1 - x0 : z1 - z0, at = 0;
            void Seg(float a, float b, float lo, float hi) { if (b - a < .02f || hi - lo < .02f) return; float m = (a + b) / 2; if (ax) B(x0 + m, y + lo, z0, b - a, hi - lo, t, c, twin); else B(x0, y + lo, z0 + m, t, hi - lo, b - a, c, twin); }
            for (int i = 0; i + 3 < o.Length; i += 4) { Seg(at, o[i], 0, h); Seg(o[i], o[i + 1], 0, o[i + 2]); Seg(o[i], o[i + 1], o[i + 3], h); at = o[i + 1]; } Seg(at, len, 0, h);
        }

        void Side(System.Action<Vector3, float> f, float x, float y, float z, float yaw, bool twin) { f(new Vector3(x, y, z), yaw); if (twin) f(new Vector3(-x, y, -z), yaw + 180); }

        void Bush(float x, float z, bool twin = true) => Side((p, a) =>
        {
            var q = Quaternion.Euler(0, a, 0); Color g = Pal.C(0x34562C); Vector3[] at = { new Vector3(0, .6f, .55f), new Vector3(.7f, .55f, -.2f), new Vector3(-.7f, .6f, -.15f), new Vector3(0, .5f, -.75f), new Vector3(0, 1.25f, 0), new Vector3(.45f, .95f, .5f) }; float[] s = { 1.5f, 1.4f, 1.55f, 1.35f, 1.3f, 1.1f };
            for (int i = 0; i < at.Length; i++) Geo.Make("hojas", Geo.Sphere(), Mats.Solid(g * .42f, 0), root, p + q * at[i], new Vector3(i * 20, i * 50, 0), new Vector3(s[i], s[i] * .85f, s[i]) * .88f); Geo.Make("mata", Rural.Shrub(), Rural.Leaf("hojas", Pal.C(0x66793F), true), root, p, new Vector3(0, a, 0), Vector3.one); hides.Add(p);
        }, x, 0, z, 0, twin);

        /// Armario abierto con cortina: se entra y se sale por delante.
        void Locker(float x, float y, float z, float yaw, Color c, bool twin = true) => Side((p, a) =>
        {
            var q = Quaternion.Euler(0, a, 0); void P(Vector3 at, Vector3 s, bool solid, Color cc) => One(p + q * at, s, cc, a, 0, solid, 0); P(new Vector3(0, 1.1f, -.65f), new Vector3(1.4f, 2.2f, .1f), true, c); P(new Vector3(-.7f, 1.1f, 0), new Vector3(.1f, 2.2f, 1.35f), true, c); P(new Vector3(.7f, 1.1f, 0), new Vector3(.1f, 2.2f, 1.35f), true, c); P(new Vector3(0, 2.25f, 0), new Vector3(1.5f, .1f, 1.4f), true, c);
            for (int i = 0; i < 5; i++) P(new Vector3(-.52f + i * .26f, 1.12f, .64f + i % 2 * .05f), new Vector3(.27f, 2.1f, .04f), false, Pal.C(i % 2 == 0 ? 0x5E2A2A : 0x6E3434)); hides.Add(p);
        }, x, y, z, yaw, twin);

        void Pine(float x, float z, float k, float yaw, bool dead)
        {
            // El tronco que se choca es el mismo de siempre; cambia lo que se ve.
            var t = new GameObject("tronco"); t.transform.SetParent(root, false); t.transform.localPosition = new Vector3(x, 2.2f, z); t.transform.localEulerAngles = new Vector3(0, yaw, 0); t.AddComponent<BoxCollider>().size = new Vector3(.62f, 4.8f, .62f);
            int v = Mathf.FloorToInt(yaw) % 3; bool oak = !dead && index != Big0 && Mathf.FloorToInt(yaw / 10) % 2 == 0; var bark = Rural.Mat("corteza", Pal.C(dead ? 0x6A6258 : oak ? 0x66543F : 0x5E4834), true);
            var o = Geo.Make("arbol", dead ? Rural.Dead(v) : oak ? Rural.Oak(v) : Rural.Pine(v), bark, root, new Vector3(x, 0, z), new Vector3(0, yaw, 0), Vector3.one * k); if (dead) return;
            o.GetComponent<MeshRenderer>().sharedMaterials = new[] { bark, oak ? Rural.Leaf("hojas", Pal.C(v == 0 ? 0x6E7F45 : v == 1 ? 0x7D7C40 : 0x5D7440)) : Rural.Leaf("rama", Pal.C(v == 0 ? 0x4F7350 : v == 1 ? 0x5D7A4C : 0x426650)) };
        }

        /// Reparte arboles donde no haya nada construido. Igual en todos los equipos.
        void Woods(int seed, int n, float half, float gap, float deadK)
        {
            Physics.SyncTransforms(); var r = new System.Random(seed); var put = new List<Vector2>(); for (int i = 0; i < n; i++)
            {
                float x = ((float)r.NextDouble() * 2 - 1) * half, z = ((float)r.NextDouble() * 2 - 1) * half, k = .85f + (float)r.NextDouble() * .4f, yaw = (float)r.NextDouble() * 360; bool dead = r.NextDouble() < deadK; var at = new Vector2(x, z); bool ok = !Physics.CheckBox(new Vector3(x, 2, z), new Vector3(1.7f, 1.7f, 1.7f), Quaternion.identity, Lay.WorldMask);
                foreach (var s in spots) if ((new Vector2(s.x, s.z) - at).sqrMagnitude < 9) ok = false; foreach (var s in outs) if ((new Vector2(s.x, s.z) - at).sqrMagnitude < 16) ok = false; foreach (var s in hides) if ((new Vector2(s.x, s.z) - at).sqrMagnitude < 5) ok = false; foreach (var q in put) if ((q - at).sqrMagnitude < gap * gap) ok = false; if (!ok) continue; put.Add(at); Pine(x, z, k, yaw, dead);
            }
        }

        /// Casa con dos puertas, ventanas que se saltan y dos habitaciones.
        void House(float x, float z, float w, float d, float h, Color c, Color roof, bool twin = true, bool gable = true)
        {
            float a = x - w / 2, b = x + w / 2, e = z - d / 2, f = z + d / 2, m = x + w * .1f;
            W(a, e, b, e, 0, h, c, twin, .3f, w * .1f, w * .1f + 1.8f, .75f, 2.6f, w / 2 - .8f, w / 2 + .8f, 0, 2.5f, w * .9f - 1.8f, w * .9f, .75f, 2.6f); W(a, f, b, f, 0, h, c, twin, .3f, w * .12f, w * .12f + 1.6f, 0, 2.5f, w * .8f - 1.8f, w * .8f, .75f, 2.6f);
            W(a, e, a, f, 0, h, c, twin, .3f, d / 2 - .9f, d / 2 + .9f, .75f, 2.6f); W(b, e, b, f, 0, h, c, twin, .3f, d / 2 - .9f, d / 2 + .9f, .75f, 2.6f); W(m + 1.2f, e + .15f, m + 1.2f, f - .15f, 0, h, c * .85f, twin, .2f, d * .55f, d * .55f + 1.6f, 0, 2.5f);
            B(x, 0, z, w - .3f, .05f, d - .3f, Pal.C(0x5B4632), twin, 0, false); B(x, h, z, w + .3f, .25f, d + .3f, gable ? Pal.C(0x5B4632) : roof * .8f, twin); if (!gable) return;
            float run = d / 2 + .5f, rise = run * .6f, L = Mathf.Sqrt(run * run + rise * rise), pitch = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg; for (int s = 0; s < (twin ? 2 : 1); s++) for (int k = 0; k < 2; k++) { float sg = s == 0 ? 1 : -1, yaw = k * 180, dz = (k == 0 ? -1 : 1) * run / 2; One(new Vector3(x * sg, h + .25f + rise / 2, z * sg + dz), new Vector3(w + .7f, .18f, L), roof, yaw, pitch, true, 0); }
        }
        void Bed(float x, float y, float z, float yaw, bool twin = true) => Side((p, a) => { var q = Quaternion.Euler(0, a, 0); One(p + Vector3.up * .3f, new Vector3(1, .6f, 2.1f), Pal.C(0x8F979B), a, 0, true, 0); One(p + Vector3.up * .64f, new Vector3(.95f, .16f, 2), Pal.C(0xC9C6B4), a, 0, false, 0); One(p + q * new Vector3(0, .76f, .75f), new Vector3(.6f, .12f, .4f), Pal.C(0xE4E0D0), a, 0, false, 0); One(p + q * new Vector3(0, .7f, 1.05f), new Vector3(1, .9f, .07f), Pal.C(0x6D767B), a, 0, false, 0); }, x, y, z, yaw, twin);
        void Table(float x, float z, float w, float d, Color c, bool twin = true) { B(x, .75f, z, w, .08f, d, c, twin); foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) B(x + i * (w / 2 - .1f), 0, z + j * (d / 2 - .1f), .09f, .75f, .09f, c * .8f, twin); }
        void Drum(float x, float z, Color c, bool twin = true) => Side((p, a) => { Geo.Make("bidon", Geo.Tube(), Mats.Solid(c, 2), root, p + Vector3.up * .55f, new Vector3(90, 0, 0), new Vector3(.75f, .75f, 1.1f)).AddComponent<BoxCollider>(); }, x, 0, z, 0, twin);
        void Car(float x, float z, float yaw, Color c, bool van, bool twin = true) => Side((p, a) =>
        {
            var q = Quaternion.Euler(0, a, 0); void P(float px, float py, float pz, float w, float h, float l, Color cc, bool solid = true, float e = 0) => One(p + q * new Vector3(px, py, pz), new Vector3(w, h, l), cc, a, 0, solid, e); float top = van ? 1.5f : .75f;
            P(0, .75f, 0, 2, .75f, 4.6f, c); P(0, 1.12f + top / 2, van ? -.5f : -.2f, 1.85f, top, van ? 3.4f : 2.3f, c * .95f); P(0, 1.12f + top * .6f, van ? 1.22f : .97f, 1.6f, top * .5f, .06f, Pal.C(0x18222A), false); for (int s = -1; s <= 1; s += 2) { P(s * .93f, 1.12f + top * .6f, -.2f, .06f, top * .45f, van ? 1.2f : 1.8f, Pal.C(0x18222A), false); for (int k = -1; k <= 1; k += 2) Geo.Make("rueda", Geo.Tube(), Mats.Solid(Pal.C(0x121416)), root, p + q * new Vector3(s * .95f, .38f, k * 1.45f), new Vector3(0, a + 90, 0), new Vector3(.76f, .76f, .26f)); P(s * .7f, .8f, 2.31f, .4f, .2f, .05f, Pal.C(0xB9B79A), false); }
        }, x, 0, z, yaw, twin);
        /// Torre con plataforma y escalera.
        void Tower(float x, float z, float h, Color c)
        {
            foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) B(x + i * 2.1f, 0, z + j * 2.1f, .35f, h + 3, .35f, c * .8f); B(x, h - .3f, z, 5, .3f, 5, c); B(x, h + 3, z, 5.6f, .25f, 5.6f, c * .7f); B(x, h, z + 2.4f, 5, .9f, .15f, c); B(x + 2.4f, h, z, .15f, .9f, 5, c); B(x - 2.4f, h, z, .15f, .9f, 5, c); B(x + 1.6f, h, z - 2.4f, 1.8f, .9f, .15f, c); B(x - 1.6f, h, z - 2.4f, 1.8f, .9f, .15f, c); Climbable(x, 0, z - 2.82f, 0, h);
        }
        void Edge(float half, float h, Color c) { edge = new Vector2(half, half); B(half + .5f, 0, 0, 1, h, half * 2 + 2, c); B(0, 0, half + .5f, half * 2, h, 1, c); }
        void Bases(float z) { Spot(0, 0, -z); Spot(4, 0, -z); Spot(-4, 0, -z); }

        // ---------- Bosque ----------
        void Forest()
        {
            Mood(0x3A6B78, 0xC9D8C0, 0x4B5F48, 0xFFE9C0, new Vector3(.4f, .7f, -.5f), 1, 0x86A08C, 110); wall = Pal.C(0x7A6248); alt = Pal.C(0x5A4330); accent = Pal.C(0x8A5A3A); Color rock = Pal.C(0x747A78), plank = Pal.C(0x7B5B3C), stone = Pal.C(0x8B8F88), log = Pal.C(0x5A4330);
            Paint("tablas", plank); Paint("corteza", log); Paint("piedra", stone); Paint("roca", rock); Paint("suelo", Pal.C(0x4F6238));
            B(0, -1, 0, 112, 1, 112, Pal.C(0x4F6238), false); Edge(54, 9, rock * .8f);
            // Cabaña del centro
            W(-7, -5, 7, -5, 0, 3.6f, plank, false, .3f, 2, 3.8f, .75f, 2.6f, 6.2f, 7.8f, 0, 2.5f, 10.2f, 12, .75f, 2.6f); W(-7, 5, 7, 5, 0, 3.6f, plank, false, .3f, 2, 3.8f, .75f, 2.6f, 6.2f, 7.8f, 0, 2.5f, 10.2f, 12, .75f, 2.6f); W(-7, -5, -7, 5, 0, 3.6f, plank, false, .3f, 4.2f, 5.8f, 0, 2.5f); W(7, -5, 7, 5, 0, 3.6f, plank, false, .3f, 4.2f, 5.8f, 0, 2.5f); W(1.6f, -4.85f, 1.6f, 4.85f, 0, 3.6f, plank * .85f, false, .2f, 3.9f, 5.8f, 0, 2.5f);
            B(0, 0, 0, 13.7f, .05f, 9.7f, plank * .7f, false, 0, false); B(0, 3.6f, 0, 14.3f, .3f, 10.3f, plank * .7f, false); Climbable(-6.2f, 0, -5.47f, 0, 3.9f); B(5.9f, 0, -3.9f, 1.4f, 5.4f, 1.4f, stone, false); B(5.15f, .2f, -3.9f, .1f, .7f, .8f, Pal.Coral, false, 0, false, 1.4f); Table(-4.2f, -2.6f, 2.2f, 1.2f, log, false); Bed(5.9f, .05f, 3.2f, 0, false); Locker(-6, 0, 3.9f, 180, log, false); Bulb(new Vector3(-3, 3.1f, 0), Pal.Gold, 12, 1.6f); Bulb(new Vector3(4.6f, 1.4f, -3), Pal.Coral, 9, 1.6f);
            Tower(32, -26, 5.3f, plank); Tower(-40, -8, 5.3f, plank);
            // Ruinas de piedra con muros largos para correr
            W(-36, -30, -20, -30, 0, 4.4f, stone, true, .7f, 5, 7, 0, 3); W(-36, -30, -36, -18, 0, 3.6f, stone, true, .7f, 5, 7, .75f, 3); W(-20, -30, -20, -20, 0, 2.2f, stone, true, .7f); B(-28, 0, -20, 6, .75f, .4f, stone); B(-31, 0, -25, 1.2f, 1.6f, 1.2f, stone * .9f); B(14, 0, -12, .8f, 4.6f, 15, stone, true, 24); B(42, 0, 14, 1, 4.6f, 14, stone);
            // Cuevas
            B(-47, 0, -40, 2, 3.4f, 9, rock); B(-40, 0, -40, 2, 3.4f, 9, rock); B(-43.5f, 3.4f, -40, 9.5f, 1.4f, 10, rock * .9f); B(-43.5f, 4.8f, -40, 6, 1.2f, 6, rock);
            foreach (var q in new[] { new Vector4(13, -26, 3.4f, 1.9f), new Vector4(-14, -36, 4, 2.6f), new Vector4(44, -38, 4.2f, 2.8f), new Vector4(-26, -8, 3, 1.4f), new Vector4(24, -44, 3.4f, 1.6f), new Vector4(-9, -20, 2.6f, 1.3f), new Vector4(27, 3, 4, 2.4f) }) { B(q.x, 0, q.y, q.z, q.w, q.z * .8f, rock, true, q.x * 7); B(q.x + 1.1f, 0, q.y + 1.3f, q.z * .6f, q.w * .6f, q.z * .6f, rock * 1.1f, true, q.y * 5); }
            foreach (var q in new[] { new Vector3(6, -32, 20), new Vector3(-20, -14, 70), new Vector3(22, -16, -35), new Vector3(38, -14, 15), new Vector3(-34, -46, 5), new Vector3(16, -48, 80) }) B(q.x, 0, q.y, 6, .75f, .6f, log, true, q.z); for (int i = 0; i < 5; i++) B(-12 + i * 5, 0, -11, 3.6f, .8f, .15f, plank);
            // Campamento
            foreach (float tx in new[] { 17f, 23f }) Side((p, a) => { var t = Geo.Make("tienda", Geo.Taper(new Vector2(3.2f, 3.8f), new Vector2(.15f, 3.6f), 2.1f, .04f), Mats.Solid(Pal.C(tx < 20 ? 0xB5563C : 0x4C7A8A)), root, p + Vector3.up * 1.05f, new Vector3(0, a, 0), Vector3.one); t.AddComponent<BoxCollider>().size = new Vector3(2.4f, 2, 3.6f); }, tx, 0, -36, tx * 3, true); for (int i = 0; i < 3; i++) B(20, .05f, -32, 1.3f, .2f, .2f, log, true, i * 60, false); B(20, .2f, -32, .5f, .5f, .5f, Pal.Coral, true, 45, false, 2); for (int s = 1; s >= -1; s -= 2) Bulb(new Vector3(20 * s, 1.2f, -32 * s), Pal.C(0xFF9040), 15, 2);
            foreach (var q in new[] { new Vector2(8, -22), new Vector2(-24, -34), new Vector2(36, -20), new Vector2(-32, -4), new Vector2(48, -28), new Vector2(-46, -22), new Vector2(18, -6), new Vector2(-12, -44), new Vector2(38, 4), new Vector2(-6, -9.2f), new Vector2(30, -48) }) Bush(q.x, q.y);
            Bases(48); Spot(-28, 0, -25); Spot(32, 0, -26); Spot(-43.5f, 0, -40); Spot(-4, 0, 1.5f); Spot(20, 0, -27); Spot(47, 0, 4); Spot(-18, 0, -22); Spot(6, 0, -39); Out(50, -14); Out(-50, -30); Out(26, -51); Woods(11, 430, 51, 4.4f, .16f); Skyline(Pal.C(0x4F6E58), 80, 125, -20);
        }

        // ---------- Fabrica ----------
        void Factory()
        {
            Mood(0x3F5A6B, 0xC7B9A0, 0x5C5A58, 0xFFD9A8, new Vector3(.5f, .7f, .35f), .95f, 0x8A97A4, 115); wall = Pal.C(0x8A5746); alt = Pal.C(0x4C5A60); accent = Pal.C(0xC98A2E); Color brick = wall, metal = Pal.C(0x5E6A70), rust = Pal.C(0x8A4B2C), conc = Pal.C(0x9A978E);
            Paint("ladrillo", brick, conc); Paint("tablas", Pal.C(0x5B4632));
            B(0, -1, 0, 108, 1, 108, Pal.C(0x7C7A74), false); Edge(52, 7, brick * .8f);
            // Nave principal
            float[] ns = { 4, 7.5f, 0, 3.4f, 11, 14, .75f, 3, 22.5f, 25.5f, 0, 3, 34, 37, .75f, 3, 40.5f, 44, 0, 3.4f }; W(-24, -15, 24, -15, 0, 9, brick, true, .5f, ns); W(-24, -15, -24, 15, 0, 9, brick, true, .5f, 5, 8, .75f, 3, 13, 17, 0, 4, 22, 25, .75f, 3); B(16, 9, 0, 16.5f, .3f, 30.5f, metal); B(0, 9, -10.5f, 15.5f, .3f, 9.5f, metal);
            foreach (int i in new[] { -1, 1 }) B(i * 8, 0, 6, .8f, 9, .8f, conc); B(8, 8.2f, 0, .5f, .8f, 30, metal); B(10, 3.8f, -12.4f, 27, .3f, 4.8f, metal); B(5.85f, 4.1f, -10.1f, 18.7f, .9f, .12f, accent); B(20.15f, 4.1f, -10.1f, 6.7f, .9f, .12f, accent); B(-3.4f, 4.1f, -10.6f, .12f, .9f, 1.1f, accent); Ramp(-12.6f, 0, -12.9f, 2.4f, 9.1f, 4.1f, 90, metal); Climbable(16, 0, -9.68f, 180, 4.1f);
            B(-1, 0, -4.4f, 20, .75f, 1.3f, metal); for (int i = 0; i < 6; i++) B(-9 + i * 3.3f, .75f, -4.4f, .9f, .6f, .9f, i % 2 == 0 ? accent : rust, true, i * 17, i % 3 == 0); B(-15, 0, -5, 3.4f, 2.8f, 3, metal); B(-15, 2.8f, -5, 1.6f, 1.6f, 1.6f, rust); B(-13.6f, 1.2f, -3.45f, .5f, .5f, .1f, Pal.Coral, true, 0, false, 1); B(17, 0, -3.6f, 3, 3.6f, 3, rust); B(20.5f, 0, -3.6f, 2.4f, 1.3f, 2.4f, metal); B(12.5f, 0, -1.2f, 4, .75f, .35f, conc);
            foreach (var q in new[] { new Vector2(-20, -9), new Vector2(-19.1f, -9.5f), new Vector2(5, -8), new Vector2(29, -20), new Vector2(29.9f, -20.6f), new Vector2(-29, -40), new Vector2(12, -30) }) Drum(q.x, q.y, q.x % 2 == 0 ? rust : Pal.C(0x2F6673));
            Locker(-22.8f, 0, -11.5f, 90, metal); Locker(22.8f, 0, -7, -90, metal); for (int s = 1; s >= -1; s -= 2) { Bulb(new Vector3(-16 * s, 6, -7 * s), Pal.Gold, 16, 1.6f); Bulb(new Vector3(12 * s, 3.2f, -12 * s), Pal.C(0x9FD8FF), 11, 1.2f); }
            // Sala de calderas y oficinas
            House(-38, -31, 13, 10, 4, brick * 1.05f, metal, true, false); Climbable(-32.6f, 0, -36.47f, 0, 4.25f); B(-42, 0, -33, 2.2f, 3, 2.2f, rust); Locker(-34, .05f, -27.2f, 180, metal); B(40, 0, 18, 4, 17, 4, brick); B(40, 17, 18, 4.6f, .6f, 4.6f, conc); House(-38, 27, 11, 9, 3.6f, conc, metal, true, false); Table(-40.5f, 28, 2.2f, 1.1f, metal);
            // Patio: contenedores, vias y torre
            Color[] cc = { Pal.C(0x2F6673), rust, Pal.C(0x8A7A3A), Pal.C(0x3F5B48) }; int n = 0; void Box8(float x, float y, float z, float yaw) => B(x, y, z, 2.8f, 2.7f, 8, cc[n++ % 4], true, yaw); Box8(38, 0, -30, 0); Box8(42.5f, 0, -30, 0); Box8(40, 2.7f, -31, 0); Box8(20, 0, -36, 90); Box8(-14, 0, -30, 90); Box8(-17, 0, -36, 90); Box8(-15, 2.7f, -33, 90); Box8(6, 0, -24, 60); B(38, 0, -23, 2.4f, 1.35f, 2, rust);
            // Contenedor abierto: escondite y paso
            B(26.7f, 0, -27, .15f, 2.7f, 8, rust); B(29.3f, 0, -27, .15f, 2.7f, 8, rust); B(28, 2.6f, -27, 2.8f, .12f, 8, rust); foreach (int i in new[] { -1, 1 }) B(-44 + i * .8f, 0, 0, .14f, .14f, 92, metal, false); foreach (int i in new[] { -1, 1 }) B(44 + i * .8f, 0, 0, .14f, .14f, 92, metal, false); B(-44, .5f, -6, 2.8f, 2.8f, 10, rust); B(-44, 0, 8, 2.8f, .9f, 6, metal); Tower(30, 6, 5.6f, metal); B(-32, 0, -10, .6f, 4.6f, 16, conc); B(0, 0, -20, 9, .75f, .35f, conc); B(14, 0, -42, 7, .75f, .35f, conc, true, 15); B(-24, 0, -22, .35f, .75f, 7, conc); B(34, 0, -42, 4, 1.4f, 3, conc, true, 20);
            foreach (var q in new[] { new Vector2(-28, -46), new Vector2(47, -20), new Vector2(-48, -20), new Vector2(26, -14), new Vector2(10, -48), new Vector2(-34, 4), new Vector2(18, -26) }) Bush(q.x, q.y); Lamp(8, 0, -20.5f, Pal.Gold); Lamp(-26, 0, -34, Pal.C(0x9FD8FF));
            Bases(47); Spot(-39.5f, 0, -29); Spot(10, 4.1f, -12.4f); Spot(-19, 0, 1.5f); Spot(34, 0, -34); Spot(-39, 0, 25.5f); Spot(2, 0, -8); Spot(47, 0, -8); Spot(-22, 0, -42); Out(49, -14); Out(-49, -34); Out(22, -49); Woods(5, 70, 49, 6, .7f); Skyline(Pal.C(0x5C5A58), 78, 125, -20);
        }

        // ---------- Hospital ----------
        void Hospital()
        {
            Mood(0x3C5C66, 0xBFD0C8, 0x55635E, 0xF2F0D8, new Vector3(-.4f, .75f, .45f), .95f, 0x8CA3A0, 110); wall = Pal.C(0xB9C2B4); alt = Pal.C(0x5F8079); accent = Pal.C(0xA8483C); Color tile = Pal.C(0x8F9C93), dirt = Pal.C(0x5E6A4C), conc = Pal.C(0x8E908A);
            Paint("yeso", wall); Paint("ladrillo", conc); Paint("tejas", accent); Paint("suelo", dirt); Paint("tablas", Pal.C(0x5B4632), Pal.C(0x6B5138));
            B(0, -1, 0, 108, 1, 108, dirt, false); Edge(52, 6.5f, conc * .85f); B(0, 0, 0, 72, .05f, 24, tile, false, 0, false);
            // Edificio: pasillo central y nueve salas a cada lado
            var win = new List<float>(); var door = new List<float>(); for (int i = 0; i < 9; i++) { float a = i * 8; if (i == 4) { win.AddRange(new[] { a + 2.2f, a + 5.8f, 0, 2.8f }); door.AddRange(new[] { a + .8f, a + 7.2f, 0, 3.1f }); } else { win.AddRange(i == 1 || i == 7 ? new[] { a + 3.2f, a + 4.8f, 0, 2.5f } : new[] { a + 2.9f, a + 5.1f, .75f, 2.6f }); float o = i % 2 == 0 ? 1.2f : 5.2f; door.AddRange(new[] { a + o, a + o + 1.6f, 0, 2.5f }); } }
            W(-36, -12, 36, -12, 0, 3.6f, wall, true, .3f, win.ToArray()); W(-36, -2.4f, 36, -2.4f, 0, 3.6f, wall * .95f, true, .2f, door.ToArray()); W(-36, -12, -36, 12, 0, 3.6f, wall, true, .3f, 10.9f, 13.1f, 0, 2.7f); for (int i = -4; i < 4; i++) { float x = i * 8 + 4; W(x, -11.85f, x, -2.5f, 0, 3.6f, wall * .92f, true, .2f, i % 3 == 0 ? new[] { 3.6f, 5.2f, 0, 2.5f } : new float[0]); }
            B(20, 3.6f, 0, 32.3f, .3f, 24.3f, alt); B(0, 3.6f, -8, 7.7f, .3f, 8.3f, alt); Climbable(27, 0, -12.47f, 0, 3.9f); B(20, 3.9f, -4, 5, 2.4f, 5, wall); B(8, 3.9f, -8, 3, 1.3f, 2, conc); B(20, 3.9f, -12, 32, .75f, .3f, wall * .9f); B(0, 4.4f, -12.3f, 3.4f, 1, .2f, accent, true, 0, false, .7f); B(0, 5.4f, -12.3f, 1, 3, .2f, accent, true, 0, false, .7f); B(0, 6.4f, -12.3f, 3, 1, .2f, accent, true, 0, false, .7f);
            // Salas
            for (int i = 0; i < 9; i++)
            {
                float x = -32 + i * 8; if (i == 4) { B(-2.4f, 0, -7, 1.4f, 1.1f, 4, alt); B(3.2f, 0, -9.8f, .9f, .5f, 2.6f, accent); continue; }
                if (i % 4 == 0) { Bed(x + 3.2f, 0, -10.2f, 180); Bed(x - 2.9f, 0, -10.2f, 180); Bed(x + 3.2f, 0, -6.6f, 180); B(x + 1.9f, 0, -10.2f, .06f, 2, 2.6f, Pal.C(0x9DB3A6), true, 0, false); } else if (i % 4 == 1) { B(x - 3.3f, 0, -10, .8f, 2.1f, 2.6f, conc); B(x + 3.3f, 0, -5, .8f, 1, 3, alt); Locker(x - 3.1f, 0, -6.4f, 90, conc); } else if (i % 4 == 2) { B(x, 0, -8, .9f, .85f, 2.2f, Pal.C(0xA9B4B8)); B(x, 2.7f, -8, 1.3f, .15f, 1.3f, Pal.Cream, true, 0, false, 1); B(x + 3.3f, 0, -9.6f, .7f, 1.2f, 3.4f, conc); } else { Table(x - 2.2f, -9.6f, 2, 1.1f, Pal.C(0x6B5138)); B(x + 3.3f, 0, -9.6f, .7f, 2.2f, 3, Pal.C(0x6B5138)); Locker(x + 3.1f, 0, -5.2f, -90, conc); }
            }
            Bed(-14, 0, -1.4f, 90); B(12, 0, -1.6f, 1.5f, .75f, .8f, conc); B(-26, 0, 1.7f, .7f, 1, 1, alt); foreach (float x in new[] { -28f, -10, 10, 28 }) { B(x, 3.5f, 0, 2.2f, .08f, .3f, Pal.Cream, false, 0, false, 1.2f); Bulb(new Vector3(x, 3.2f, 0), Pal.C(0xBFEFD8), 12, 1.3f); } Bulb(new Vector3(0, 3.2f, 0), Pal.C(0xFF7060), 12, 1.3f); for (int s = 1; s >= -1; s -= 2) Bulb(new Vector3(0, 3.2f, -14 * s), Pal.C(0xFF7060), 11, 1.2f);
            // Exterior: aparcamiento, morgue y jardin
            House(-32, -34, 13, 10, 3.6f, conc, alt, true, false); Bed(-36, 0, -36.8f, 90); Climbable(-26.6f, 0, -39.47f, 0, 3.85f); House(38, -34, 10, 9, 3.4f, wall, accent * .7f, true, true); Car(14, -24, 12, Pal.C(0xD8D8CC), true); Car(20, -26, 95, Pal.C(0x7A3A34), false); Car(-12, -30, 60, Pal.C(0x3F5B6B), false); Car(26, -40, 170, Pal.C(0x8A8A5A), false); B(18, 0, -18, 22, .02f, .15f, Pal.Cream, true, 0, false);
            B(0, 0, -30, 5, .75f, 5, conc); B(0, .75f, -30, 1.2f, 1.6f, 1.2f, conc); B(-22, 0, -20, 12, .75f, .3f, conc); B(8, 0, -36, .3f, .75f, 8, conc); B(-46, 0, -10, .6f, 4.4f, 16, conc); B(42, 0, -16, 12, 4.2f, .6f, conc); B(40, 0, 3, 2, 1.4f, 2, alt); B(40, 1.4f, 3, 1.2f, 1.1f, 1.2f, conc); for (int i = 0; i < 4; i++) B(-44 + i * 2.2f, 0, -24, .9f, 1.1f, .25f, conc, true, i * 9 - 10); Lamp(9, 0, -20, Pal.C(0xBFEFD8)); Lamp(-24, 0, -27, Pal.C(0xBFEFD8));
            foreach (var q in new[] { new Vector2(-6, -36), new Vector2(30, -20), new Vector2(-42, -44), new Vector2(47, -26), new Vector2(-18, -44), new Vector2(-40, -18), new Vector2(18, -46), new Vector2(46, -4), new Vector2(-28, -15), new Vector2(5, -21) }) Bush(q.x, q.y);
            Bases(47); Spot(-32, 0, -5.4f); Spot(0, 0, -6); Spot(17, 0, -5.4f); Spot(-33.5f, 0, -33); Spot(36.5f, 0, -33); Spot(-7.6f, 0, -5.6f); Spot(24.6f, 0, -5); Spot(-20, 0, -40); Out(49, -10); Out(-49, -34); Out(20, -49); Woods(23, 150, 49, 5.5f, .5f); Skyline(Pal.C(0x4E6460), 78, 125, -20);
        }

        // ---------- Pueblo ----------
        void Village()
        {
            Mood(0x46607A, 0xD6C8A8, 0x5E5A4C, 0xFFE0B0, new Vector3(-.5f, .65f, -.4f), 1, 0x8C98A0, 112); wall = Pal.C(0xB09A78); alt = Pal.C(0x6E4A38); accent = Pal.C(0x9A4A34); Color stone = Pal.C(0x8C8A80), wood = Pal.C(0x6B5138), plaster = Pal.C(0xC4B594);
            Paint("yeso", plaster, wall); Paint("piedra", stone, Pal.C(0xA9A494)); Paint("tablas", wood, Pal.C(0x5B4632)); Paint("tejas", accent, alt); Paint("suelo", Pal.C(0x66683F)); Paint("roca", Pal.C(0x8A7A5C));
            B(0, -1, 0, 108, 1, 108, Pal.C(0x66683F), false); Edge(52, 6.5f, stone * .8f); B(0, 0, 0, 7, .03f, 96, Pal.C(0x8A7A5C), false, 0, false); B(0, 0, 0, 92, .025f, 6, Pal.C(0x8A7A5C), false, 0, false);
            // Plaza con pozo
            B(0, 0, 0, 14, .05f, 14, stone, false, 45, false); foreach (int i in new[] { -1, 1 }) { B(i * 1.1f, 0, 0, .4f, .8f, 2.6f, stone, false); B(0, 0, i * 1.1f, 2.6f, .8f, .4f, stone, false); B(i * 1.1f, .8f, 0, .2f, 2, .2f, wood, false); } B(0, 2.8f, 0, 3, .2f, 2.2f, accent, false); Bulb(new Vector3(0, 2.4f, 0), Pal.Gold, 11, 1.2f);
            House(-15, -13, 11, 8.5f, 3.4f, plaster, accent); House(17, -15, 12, 9, 3.4f, wall, alt); House(-36, -15, 10, 9, 3.2f, wood, alt); House(38, -32, 11, 8.5f, 3.4f, plaster, accent); House(-19, -35, 12, 9, 3.4f, wall, accent); House(37, -11, 9, 8.5f, 3.2f, wood * 1.1f, alt); House(17, -36, 10, 9, 3.2f, plaster, alt);
            foreach (var q in new[] { new Vector2(-15, -13), new Vector2(17, -15), new Vector2(38, -32), new Vector2(-19, -35) }) { Table(q.x - 2.6f, q.y - .6f, 1.8f, 1, wood); for (int s = 1; s >= -1; s -= 2) Bulb(new Vector3(q.x * s, 2.8f, q.y * s), Pal.C(0xFFB060), 9, 1.2f); } Locker(-10.6f, .05f, -10.2f, -90, wood); Locker(22, .05f, -12, -90, wood); Locker(-14.2f, .05f, -32, -90, wood); Bed(20.6f, .05f, -38.6f, 180); Bed(41.6f, .05f, -34.4f, 180);
            // Iglesia con campanario
            Color ch = Pal.C(0xA9A494); W(-6, 20, 6, 20, 0, 6, ch, false, .5f, 4.4f, 7.6f, 0, 3.2f); W(-6, 38, 6, 38, 0, 6, ch, false, .5f, 1.2f, 2.8f, 0, 2.5f); W(-6, 20, -6, 38, 0, 6, ch, false, .5f, 4, 5.6f, .75f, 3.6f, 9, 10.6f, .75f, 3.6f, 14, 15.6f, .75f, 3.6f); W(6, 20, 6, 38, 0, 6, ch, false, .5f, 4, 5.6f, .75f, 3.6f, 9, 10.6f, .75f, 3.6f, 14, 15.6f, .75f, 3.6f); B(0, 6, 29, 12.5f, .3f, 18.5f, alt, false);
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) B(s * 3, 0, 24 + i * 2.6f, 3.4f, .5f, .5f, wood, false); B(0, 0, 35.5f, 3, 1, 1.2f, ch * 1.1f, false); B(0, 2.4f, 37.6f, .25f, 2.6f, .12f, Pal.Gold, false, 0, false, .5f); B(0, 3.8f, 37.6f, 1.3f, .25f, .12f, Pal.Gold, false, 0, false, .5f); Bulb(new Vector3(0, 4, 34), Pal.Gold, 14, 1.6f); foreach (int s in new[] { -1, 1 }) { B(s * 2.4f, 6.3f, 22, .5f, 5, 3.6f, ch, false); } B(0, 11.3f, 22, 6, .3f, 4.6f, accent, false); B(0, 10, 22, 1, 1, 1, Pal.Gold, false); Climbable(8.6f, 0, 28, -90, 6.3f, false); B(7.4f, 0, 28, 1.8f, 6.3f, 1.6f, ch, false);
            // Ayuntamiento quemado, frente a la iglesia
            W(-7, -36, 7, -36, 0, 4, stone, false, .5f, 1.6f, 3.4f, .75f, 2.8f, 6, 8, 0, 3, 10.6f, 12.4f, .75f, 2.8f); W(-7, -24, 7, -24, 0, 2.4f, stone, false, .5f, 5.6f, 8.4f, 0, 2.4f); W(-7, -36, -7, -24, 0, 4, stone, false, .5f, 5, 6.8f, .75f, 2.8f); W(7, -36, 7, -24, 0, 2.6f, stone, false, .5f, 5, 7, 0, 2.6f); B(-3.5f, 4, -33, 7, .3f, 6, alt, false); Ramp1(4.5f, 0, -26, 2.4f, 8.2f, 4.3f, 180, wood); B(3, 4, -35, 6, .3f, 2.4f, alt, false); B(-4.6f, 0, -28, 2.4f, 1.2f, 1.6f, wood, false, 20);
            // Calles: vallas, carros, paja y cementerio
            foreach (var q in new[] { new Vector3(-25, -10, 90), new Vector3(27, -20, 90), new Vector3(-28, -26, 0), new Vector3(28, -26, 0), new Vector3(-44, -26, 0), new Vector3(9, -9, 0), new Vector3(-8, -20, 90), new Vector3(46, -20, 0), new Vector3(-30, -42, 90) }) { B(q.x, .5f, q.y, 6, .14f, .12f, wood, true, q.z); B(q.x, 0, q.y, 6, .75f, .1f, wood, true, q.z); for (int k = -1; k <= 1; k++) { var o = Quaternion.Euler(0, q.z, 0) * Vector3.right * k * 2.9f; B(q.x + o.x, 0, q.y + o.z, .18f, 1, .18f, wood * .8f); } }
            foreach (var q in new[] { new Vector3(6, -14, 25), new Vector3(-26, -20, 80), new Vector3(29, -40, 10) }) { B(q.x, .55f, q.y, 1.8f, .6f, 3.4f, wood, true, q.z); foreach (int k in new[] { -1, 1 }) { int kk = k; Side((p, a) => Geo.Make("rueda", Geo.Tube(), Mats.Solid(wood * .7f), root, p + Quaternion.Euler(0, a, 0) * new Vector3(kk * 1, .6f, 0), new Vector3(0, a + 90, 0), new Vector3(1.2f, 1.2f, .14f)), q.x, 0, q.y, q.z, true); } }
            foreach (var q in new[] { new Vector2(-43, -34), new Vector2(-41, -36), new Vector2(26, -6), new Vector2(-28, -4.5f), new Vector2(46, -44) }) B(q.x, 0, q.y, 1.9f, 1.3f, 1.3f, Pal.C(0xC2A24C), true, q.x * 9); B(-42, 1.3f, -35, 1.9f, 1.2f, 1.3f, Pal.C(0xB8963F), true, 30); for (int i = 0; i < 8; i++) B(-12 - i % 4 * 2.4f, 0, 25 + i / 4 * 4, .9f, 1.1f, .25f, stone, false, i * 13 - 20); B(-46, 0, -6, .6f, 4.4f, 15, stone); B(28, 0, -47, 14, 4.4f, .6f, stone); Car(8, -44, 25, Pal.C(0x5B6B4A), false); Lamp(5, 0, -18, Pal.Gold); Lamp(-28, 0, -8, Pal.Gold); Tower(-46, -44, 5.3f, wood);
            foreach (var q in new[] { new Vector2(-9, -8), new Vector2(27, -12), new Vector2(-30, -24), new Vector2(46, -24), new Vector2(-10, -42), new Vector2(26, -31), new Vector2(-44, -18), new Vector2(11, -28), new Vector2(44, -3) }) Bush(q.x, q.y);
            Bases(48); Spot(-17.4f, 0, -11.6f); Spot(15, 0, -16.5f); Spot(-38, 0, -16.4f); Spot(36, 0, -30.4f); Spot(-21, 0, -36.5f); Spot(-2.6f, 0, -30); Spot(47, 0, -36); Spot(4, 0, -8); Out(49, -8); Out(-49, -26); Out(22, -50); Woods(31, 130, 49, 5.5f, .35f); Skyline(Pal.C(0x5A5E50), 78, 125, -20);
        }
        /// Rampa sin copia girada.
        void Ramp1(float x, float y, float z, float w, float len, float h, float yaw, Color c) { float pitch = -Mathf.Atan2(h, len) * Mathf.Rad2Deg; var q = Quaternion.Euler(pitch, yaw, 0); One(new Vector3(x, y + h / 2, z) + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (len / 2) - q * Vector3.up * .2f, new Vector3(w, .4f, Mathf.Sqrt(h * h + len * len) + .1f), c, yaw, pitch, true, 0); }
    }
}
