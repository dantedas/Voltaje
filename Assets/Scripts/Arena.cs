using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Voltaje
{
    /// Mapas originales construidos por codigo. Son simetricos: cada pieza se repite girada 180 grados.
    public partial class Arena : MonoBehaviour
    {
        public struct Pad { public Vector3 pos, vel; }
        public struct Rung { public Vector3 p, n; public float h; }
        public readonly List<Rung> ladders = new List<Rung>(); [System.NonSerialized] public Vector2 edge = new Vector2(99, 99); public static bool Night;
        /// Los muros del borde no se trepan: nadie sale del mapa.
        public bool Inside(Vector3 p) => Mathf.Abs(p.x) < edge.x && Mathf.Abs(p.z) < edge.y;
        public bool OnLadder(Vector3 p, out Rung r)
        {
            foreach (var l in ladders) { Vector3 d = p - l.p; if (d.y < -.3f || d.y > l.h + .1f) continue; float o = Vector3.Dot(d, l.n), s = Vector3.Dot(d, Vector3.Cross(Vector3.up, l.n)); if (o > -.2f && o < .85f && Mathf.Abs(s) < .6f) { r = l; return true; } } r = default; return false;
        }
        /// Escalera de mano pegada a una pared. yaw: hacia donde mira quien la sube.
        void Climbable(float x, float y, float z, float yaw, float h, bool twin = true)
        {
            for (int t = 0; t < (twin ? 2 : 1); t++)
            {
                float s = t == 0 ? 1 : -1, a = yaw + t * 180; var q = Quaternion.Euler(0, a, 0); Vector3 p = new Vector3(x * s, y, z * s), f = q * Vector3.forward, r = q * Vector3.right; ladders.Add(new Rung { p = p, n = -f, h = h });
                for (int k = -1; k <= 1; k += 2) One(p + r * (k * .32f) + Vector3.up * (h / 2 + .1f) - f * .1f, new Vector3(.08f, h + .2f, .08f), Pal.Gold, a, 0, false, .12f); for (float e = .3f; e < h; e += .36f) One(p + Vector3.up * e - f * .1f, new Vector3(.6f, .06f, .06f), Pal.Gold, a, 0, false, .12f);
            }
        }

        public static Arena I;
        public static readonly string[] Names = { "Fundición", "Azotea", "Acueducto", "Metro", "Astillero", "Templo", "Bosque", "Fábrica", "Hospital", "Pueblo" }; public const int Hall = 10; [System.NonSerialized] public int index;
        public readonly List<Pad> pads = new List<Pad>();
        public readonly List<Vector3> spots = new List<Vector3>();
        public float floor = -15, exposure = 1;
        NavMeshDataInstance nav;
        Transform root;
        Color wall, alt, accent;

        public static Arena Load(int map)
        {
            if (I) { I.nav.Remove(); I.gameObject.SetActive(false); Destroy(I.gameObject); }
            I = new GameObject("Arena " + map).AddComponent<Arena>(); I.index = map; Lobby.I?.booths.Clear(); Lobby.I?.posts.Clear();
            I.root = I.transform;
            switch (map) { case 0: I.Foundry(); break; case 1: I.Rooftop(); break; case 2: I.Aqueduct(); break; case 3: I.Metro(); break; case 4: I.Shipyard(); break; case 5: I.Temple(); break; case 6: I.Forest(); break; case 7: I.Factory(); break; case 8: I.Hospital(); break; case 9: I.Village(); break; case Zone: I.ZoneMap(); break; default: I.Lounge(); break; }
            if (map != Hall) Piscina.Place(I.root, map >= Big0);
            I.Finish();
            if (map != Hall) Agua.Puddle(I.root, map >= Big0);
            if (map != Hall) Vidrio.Place(I.root, map >= Big0);
            return I;
        }

        void OnDestroy() => nav.Remove();

        void Mood(int top, int mid, int low, int sun, Vector3 dir, float intensity, int ambient, float fogEnd)
        {
            float dim = 1; if (Night) { dim = .16f; Color D(int c, float k) => Color.Lerp(Pal.C(c), Pal.C(0x26406E), .6f) * k; int H(Color c) => ((int)(Mathf.Clamp01(c.r) * 255) << 16) | ((int)(Mathf.Clamp01(c.g) * 255) << 8) | (int)(Mathf.Clamp01(c.b) * 255); top = H(D(top, .14f)); mid = H(D(mid, .2f)); low = H(D(low, .12f)); sun = H(D(sun, .9f)); ambient = H(D(ambient, .85f)); fogEnd = Big ? 85 : 70; } float amb = Night && Big ? 1.5f : 1;
            var sky = new Material(Resources.Load<Shader>("Sky"));
            sky.SetColor("_Top", Pal.C(top)); sky.SetColor("_Mid", Pal.C(mid)); sky.SetColor("_Low", Pal.C(low)); sky.SetColor("_Sun", Pal.C(sun)); sky.SetVector("_Dir", dir);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Pal.C(ambient) * (.95f * amb); RenderSettings.ambientEquatorColor = Pal.C(ambient) * (.74f * amb); RenderSettings.ambientGroundColor = Pal.C(ambient) * (.5f * amb); exposure = .74f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Pal.C(mid); RenderSettings.fogStartDistance = Night ? 10 : 35; RenderSettings.fogEndDistance = fogEnd;
            var l = Game.I.sun;
            l.color = Pal.C(sun); l.intensity = intensity * 1.45f * (Night ? .5f : dim); l.transform.rotation = Quaternion.LookRotation(-dir); l.shadowStrength = .94f; RenderSettings.reflectionIntensity = 1; RenderSettings.defaultReflectionResolution = 128; l.shadowBias = .04f; l.shadowNormalBias = .4f;
        }

        // --- Piezas ---
        GameObject One(Vector3 c, Vector3 s, Color col, float yaw, float pitch, bool solid, float emit, int kind = -1)
        {
            var o = Geo.Make("bloque", Geo.Box(s, .06f), Mats.Solid(col, kind >= 0 ? kind : !solid ? 0 : col == alt || col == accent || col == Pal.Ink ? 2 : 1, emit), root, c, new Vector3(pitch, yaw, 0), Vector3.one);
            if (Big && emit <= 0 && kind < 0) { string k = Cover(col); if (k != null) o.GetComponent<MeshRenderer>().sharedMaterial = Rural.Mat(k, k == "suelo" ? Color.Lerp(col, Pal.C(0x8C8B7C), .7f) : k == "tablas" ? col * 1.12f : col); }
            if (solid) o.AddComponent<BoxCollider>().size = s;
            return o;
        }

        /// Bloque con base en y. twin añade la copia girada 180 grados.
        void B(float x, float y, float z, float w, float h, float d, Color c, bool twin = true, float yaw = 0, bool solid = true, float emit = 0)
        {
            One(new Vector3(x, y + h / 2, z), new Vector3(w, h, d), c, yaw, 0, solid, emit);
            if (twin) One(new Vector3(-x, y + h / 2, -z), new Vector3(w, h, d), c, yaw + 180, 0, solid, emit);
        }

        /// Rampa que empieza en (x,y,z) y sube h metros en len metros hacia yaw.
        void Ramp(float x, float y, float z, float w, float len, float h, float yaw, Color c)
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1 : -1, yy = yaw + (i == 0 ? 0 : 180), pitch = -Mathf.Atan2(h, len) * Mathf.Rad2Deg;
                var q = Quaternion.Euler(pitch, yy, 0);
                Vector3 mid = new Vector3(x * s, y + h / 2, z * s) + Quaternion.Euler(0, yy, 0) * Vector3.forward * (len / 2);
                One(mid - q * Vector3.up * .2f, new Vector3(w, .4f, Mathf.Sqrt(h * h + len * len) + .1f), c, yy, pitch, true, 0);
            }
        }

        void Launch(float x, float y, float z, Vector3 v)
        {
            for (int s = 1; s >= -1; s -= 2)
            {
                var p = new Vector3(x * s, y, z * s);
                pads.Add(new Pad { pos = p, vel = new Vector3(v.x * s, v.y, v.z * s) });
                Geo.Make("base", Geo.Tube(), Mats.Solid(Pal.Ink), root, p + Vector3.up * .04f, new Vector3(90, 0, 0), new Vector3(2.6f, 2.6f, .08f));
                Geo.Make("luz", Geo.Tube(), Mats.Solid(Pal.Lime, 0, .9f), root, p + Vector3.up * .07f, new Vector3(90, 0, 0), new Vector3(1.9f, 1.9f, .08f));
                Geo.Make("centro", Geo.Tube(), Mats.Solid(Pal.Ink), root, p + Vector3.up * .1f, new Vector3(90, 0, 0), new Vector3(1.1f, 1.1f, .08f));
            }
        }

        void Spot(float x, float y, float z) { spots.Add(new Vector3(x, y, z)); spots.Add(new Vector3(-x, y, -z)); }

        /// Lampara: poste con cabeza luminosa, solo decorativa.
        void Lamp(float x, float y, float z, Color c)
        {
            B(x, y, z, .16f, 3.6f, .16f, Pal.Ink, true, 0, false);
            B(x, y + 3.5f, z, .5f, .3f, .5f, c, true, 45, false, 1);
            for (int s = 1; s >= -1; s -= 2) Bulb(new Vector3(x * s, y + 3.2f, z * s), c, 13, 1.5f);
        }

        public void Bulb(Vector3 p, Color c, float range, float power)
        {
            var l = new GameObject("luz").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = p; l.type = LightType.Point; l.color = Color.Lerp(c, Color.white, .25f); l.range = range; l.intensity = power; l.shadows = LightShadows.None;
        }

        // --- Mapas ---
        void Foundry()
        {
            Mood(0x2F6F8F, 0xF7C59A, 0x8A6A66, 0xFFE0B0, new Vector3(.5f, .75f, .35f), 1.05f, 0x8FA0B4, 130);
            wall = Pal.C(0xCDB894); alt = Pal.C(0x2F6673); accent = Pal.C(0xE8694A);
            B(0, -1, 0, 50, 1, 50, Pal.C(0xB9A88F), false);
            B(24.5f, 0, 0, 1, 9, 50, wall); B(0, 0, 24.5f, 48, 9, 1, wall);
            B(23.95f, 6.2f, 0, .15f, .7f, 48, accent, true, 0, false); B(0, 6.2f, 23.95f, 48, .7f, .15f, accent, true, 0, false);
            edge = new Vector2(24, 24); Climbable(-5.02f, 0, 3, 90, 3); Climbable(16.98f, 0, -5, 90, 3.6f);
            // Horno central
            B(0, 0, 0, 10, 3, 10, alt, false); Ramp(0, 0, -12, 4, 7, 3, 0, wall);
            B(0, 3, 0, 1.6f, 4.5f, 1.6f, accent, false); B(0, 7.4f, 0, 2.4f, .4f, 2.4f, Pal.Ink, false); B(0, 3.6f, 0, 1.75f, .35f, 1.75f, Pal.Gold, false, 0, false, 1); B(0, 5.6f, 0, 1.75f, .35f, 1.75f, Pal.Gold, false, 0, false, 1);
            B(3.6f, 3, 2.4f, .5f, 1.3f, 3, wall);
            // Pasarelas laterales
            B(20, 3.2f, 0, 6, .4f, 20, alt); B(18, 0, 8, .8f, 3.2f, .8f, Pal.Ink); B(18, 0, -8, .8f, 3.2f, .8f, Pal.Ink); B(18, 0, 0, .8f, 3.2f, .8f, Pal.Ink);
            Ramp(20, 0, -19, 4, 9, 3.6f, 0, wall); B(17.3f, 3.6f, 4, .4f, 1.1f, 5, accent); B(20.5f, 3.6f, -3, 2.5f, 1.5f, .6f, wall);
            // Coberturas
            B(10.5f, 0, -6, 3, 2.4f, 1.2f, wall); B(10, 0, 6.5f, 1.2f, 3.2f, 5, accent); B(5.5f, 0, -17.5f, 4, 1.3f, 1.2f, alt);
            B(13, 0, -14, 2.2f, 2.2f, 2.2f, wall, true, 20); B(-10, 0, -14.5f, 5, 3.6f, 1.2f, wall); B(14, 0, 1.5f, 1.4f, 5.5f, 1.4f, wall); B(-15, 0, -8, 1.4f, 1.4f, 3, alt); B(-6, 0, -20, 1.6f, 1.6f, 1.6f, accent, true, 30);
            Launch(12.2f, 0, 13.5f, new Vector3(6, 14, -6)); Launch(-11.5f, 0, -1, new Vector3(11, 13, 0));
            Lamp(23, 0, -21, Pal.Gold); Lamp(-14, 0, -22, Pal.Gold);
            Spot(0, 0, -20); Spot(8, 0, -21); Spot(-10, 0, -20); Spot(20, 3.6f, 0); Spot(7, 0, 0); Spot(14, 0, -10); Spot(21, 0, 15);
            Skyline(Pal.C(0xC99078), 70, 100, -8);
        }

        void Rooftop()
        {
            Mood(0x1C2650, 0x9A7BB0, 0x3A3560, 0xFFD2C0, new Vector3(-.45f, .7f, .5f), .95f, 0x8883B8, 150);
            wall = Pal.C(0xD6D2E6); alt = Pal.C(0x4A4590); accent = Pal.C(0xF2A03D);
            Color roof = Pal.C(0x7F8093);
            B(0, -3, 0, 20, 3, 16, roof, false); B(0, -3, -21, 28, 3, 14, roof); B(20.5f, -3, 0, 9, 3, 22, Pal.C(0x6A8FA8));
            B(7, -.5f, -11, 4, .5f, 7, accent); B(-7, -.5f, -11, 4, .5f, 7, accent);
            B(13, -.5f, 4.5f, 7, .5f, 3.6f, accent); B(13, -.5f, -4.5f, 7, .5f, 3.6f, accent);
            Climbable(1, 0, -2.52f, 0, 4.2f);
            // Torre central con azotea
            B(0, 0, 0, 5, 4.2f, 5, alt, false); B(0, 4.2f, 0, .4f, 5, .4f, Pal.Ink, false); B(0, 9, 0, .9f, .5f, .9f, Pal.Coral, false, 45, false, 1);
            B(2.4f, 4.2f, 0, .3f, .9f, 3, wall);
            B(6.5f, 0, 4.5f, 3, 1.4f, 1, wall); B(-6.5f, 0, 3.5f, 1, 3, 3.6f, wall); B(3, 0, 6.6f, 3, 1.3f, .8f, alt);
            B(-6, 0, -18.5f, 4.5f, 2.8f, 1.2f, wall); B(6, 0, -20, 1.2f, 2.8f, 5, alt); B(0, 0, -16.2f, 3.4f, 1.3f, 1, wall); B(-11, 0, -22, 2.2f, 2.2f, 2.2f, accent, true, 15); B(11.5f, 0, -24.5f, 3, 1.3f, 1, wall);
            B(20.5f, 0, 0, 1.2f, 3.2f, 6, wall); B(22.8f, 0, 7.5f, 2.2f, 1.5f, 2.2f, alt); B(18.5f, 0, -8, 2.6f, 1.3f, 1, wall);
            Launch(11.8f, 0, -17, new Vector3(9.5f, 13, 12)); Launch(-8.3f, 0, -5.5f, new Vector3(7, 17, 4.6f));
            for (int i = 0; i < 4; i++) B(-13.6f + i * 9.05f, 0, -27.7f, 8, .35f, .4f, wall);
            Lamp(13, 0, -27, Pal.Coral); Lamp(24, 0, -10, Pal.Gold);
            Spot(0, 0, -23); Spot(9, 0, -25); Spot(-9, 0, -25); Spot(23.5f, 0, 0); Spot(5, 0, 0); Spot(0, 0, -6); Spot(17.5f, 0, 5);
            floor = -10;
            Skyline(Pal.C(0x5A4C94), 60, 120, -40);
        }

        void Aqueduct()
        {
            Mood(0x1E7FA6, 0xCDEBDD, 0x4E9A94, 0xFFF3D0, new Vector3(-.4f, .8f, -.4f), 1.1f, 0x93AFB4, 160);
            wall = Pal.C(0xEFE6CF); alt = Pal.C(0x3F8F7E); accent = Pal.C(0xE07A5F);
            Color moss = Pal.C(0x8DB580);
            B(0, -1, 0, 36, 1, 60, moss, false);
            B(17.5f, 0, 0, 1, 10, 60, wall); B(0, 0, 29.5f, 34, 10, 1, wall);
            edge = new Vector2(17, 29); Climbable(-9, 0, 2.52f, 180, 4.4f);
            // Canal elevado que cruza el mapa sobre arcos
            B(0, 3.4f, 0, 34, .5f, 5, wall, false); B(-2.5f, 3.9f, 2.3f, 29, .5f, .4f, wall); B(0, 3.91f, 0, 34, .06f, 4, Pal.Teal, false, 0, false, .5f);
            for (int i = 0; i < 2; i++) { B(4 + i * 7.5f, 0, 1.6f, 1.6f, 3.4f, 1.4f, wall); B(4 + i * 7.5f, 0, -1.6f, 1.6f, 3.4f, 1.4f, wall); }
            Ramp(-14.5f, 0, -13, 4, 10.6f, 3.9f, 0, alt);
            B(0, 3.9f, 0, 1.1f, 1.5f, 1, accent, false, 90); B(9, 3.9f, 0, 1, 1.5f, 1.1f, accent);
            // Ruinas
            B(8, 0, -10, 6, 3, 1.2f, wall); B(11, 0, -13.5f, 1.2f, 4.5f, 6, wall); B(-4, 0, -9, 1.3f, 6, 1.3f, wall); B(1, 0, -9, 1.3f, 4.5f, 1.3f, wall); B(-4, 0, -14.5f, 1.3f, 5, 1.3f, wall); B(1, 0, -14.5f, 1.3f, 6, 1.3f, wall);
            B(-1.5f, 0, -19, 7, 1.3f, 1.2f, accent); B(-9.5f, 0, -17, 1.2f, 2.6f, 5, wall); B(6, 0, -20, 2.2f, 2.2f, 2.2f, alt, true, 25); B(-13, 0, -21.5f, 4, 1.4f, 1.2f, alt); B(14, 0, -5.5f, 2, 1.3f, 2, alt, true, 40); B(-9, 0, -6, 2.4f, 1.4f, 1.2f, accent, true, 15);
            Launch(14.5f, 0, -18, new Vector3(0, 17, 17.5f)); Launch(-1.5f, 0, -11.8f, new Vector3(0, 16.5f, 11));
            Lamp(16, 0, -27, Pal.Gold); Lamp(-16, 0, -27, Pal.Gold);
            Spot(0, 0, -26); Spot(8, 0, -26); Spot(-8, 0, -26); Spot(-14, 0, -4); Spot(5, 0, -6); Spot(14, 0, -10); Spot(6, 3.9f, 0);
            Skyline(Pal.C(0x7FBFB2), 60, 110, -12);
        }

        // Estacion subterranea: dos andenes, vias hundidas y trenes parados.
        void Metro()
        {
            Mood(0x0E1A26, 0x2A4152, 0x182430, 0xBFD8FF, new Vector3(.3f, .9f, .2f), .5f, 0x8AA0B4, 120); exposure = .95f;
            wall = Pal.C(0xB9C4C6); alt = Pal.C(0x34566B); accent = Pal.C(0xE5B53A); Color tile = Pal.C(0x8C979B);
            B(0, -2.2f, 0, 12, 1, 56, Pal.C(0x4A4E52), false); B(14, -2.2f, 0, 16, 2.2f, 56, tile);
            B(22.5f, 0, 0, 1, 8, 56, wall); B(0, -2.2f, 28.5f, 46, 10.2f, 1, wall); B(21.9f, 2.6f, 0, .15f, .6f, 56, accent, true, 0, false);
            for (int i = 0; i < 4; i++) { B(0, 8, -21 + i * 14, 46, .6f, 5, alt, false); B(12, 7.6f, -21 + i * 14, .5f, .2f, 9, Pal.C(0xDDF1FF), true, 90, false, 1.4f); Bulb(new Vector3(12, 6.6f, -21 + i * 14), Pal.C(0xCFE8FF), 17, 1.7f); Bulb(new Vector3(-12, 6.6f, -21 + i * 14), Pal.C(0xCFE8FF), 17, 1.7f); }
            B(6.25f, 0, 0, .5f, .04f, 56, accent, true, 0, false); B(1.5f, -1.2f, 0, .18f, .12f, 56, Pal.Steel, true, 0, false); B(4.5f, -1.2f, 0, .18f, .12f, 56, Pal.Steel, true, 0, false);
            edge = new Vector2(22, 28); Climbable(10.9f, 0, -2.02f, 0, 3.6f);
            // Trenes
            B(-3, -1.1f, -9, 3.2f, 3, 15, accent); B(-3, 1.95f, -9, 2.4f, .3f, 13, Pal.Ink); B(-1.35f, .5f, -9, .12f, .9f, 13.4f, Pal.C(0x9FE3FF), true, 0, false, .7f); B(-4.65f, .5f, -9, .12f, .9f, 13.4f, Pal.C(0x9FE3FF), true, 0, false, .7f);
            Ramp(3, -1.2f, -18, 3, 3, 1.2f, 90, tile); Ramp(-3, -1.2f, -21, 3, 3, 1.2f, -90, tile);
            // Pasarela sobre las vias
            B(0, 3.2f, 0, 32, .4f, 4, alt, false); B(0, 3.6f, 1.85f, 14, 1, .25f, wall); Ramp(14, 0, -11.5f, 3.2f, 9.6f, 3.6f, 0, wall);
            for (int i = 0; i < 3; i++) B(9.2f, 0, -20 + i * 15.5f, 1, 8, 1, alt);
            B(18, 0, -4, 3, 2.6f, 3, accent); B(12.5f, 0, 8, 1.2f, 1.3f, 5, wall); B(19, 0, 12, 1.2f, 2.8f, 5, alt); B(13, 0, 17.5f, 5, 1.3f, 1.2f, wall); B(12, 0, -18.5f, 4, 1.4f, 1.2f, alt); B(18.5f, 0, -17, 1.4f, 3, 1.4f, wall);
            Launch(18, 0, 6, new Vector3(-4, 16, -7)); Spot(12, 0, -25); Spot(17, 0, -25); Spot(8, 0, -25); Spot(20, 0, 2); Spot(0, 3.6f, 0); Spot(3, -1.2f, -6); Spot(16, 0, 20);
        }

        // Muelle con contenedores apilados y grua.
        void Shipyard()
        {
            Mood(0x3E6E9E, 0xE9B48C, 0x5A6C78, 0xFFD9A8, new Vector3(-.6f, .55f, .3f), 1, 0x8795A8, 150);
            wall = Pal.C(0xC9C4B8); alt = Pal.C(0x2D5D8C); accent = Pal.C(0xC94F3A); Color gr = Pal.C(0x4F8A5B), ye = Pal.C(0xD9A23A);
            B(0, -1, 0, 56, 1, 52, Pal.C(0x8E9092), false); B(27.5f, 0, 0, 1, 7, 52, wall); B(0, 0, 25.5f, 56, 7, 1, wall);
            edge = new Vector2(27, 25); Climbable(8.68f, 0, -5, 90, 5.2f); Climbable(18, 0, 2.68f, 0, 5.2f);
            // Grua
            B(5, 0, 5, 1, 9, 1, ye); B(-5, 0, 5, 1, 9, 1, ye); B(5, 9, 0, 1, .8f, 11, ye); B(0, 9.8f, 0, 34, .9f, 1.2f, ye, false); B(0, 6.2f, 0, .12f, 3.7f, .12f, Pal.Ink, false, 0, false); B(0, 3.6f, 0, 2.6f, 2.6f, 6, accent, false, 90);
            void Box(float x, float y, float z, Color c, float yaw = 0) => B(x, y, z, 2.6f, 2.6f, 6.4f, c, true, yaw);
            Box(10, 0, -5, alt); Box(10, 2.6f, -5, gr); Box(13, 0, -5, accent); Box(16.5f, 0, 4, ye, 90); Box(16.5f, 2.6f, 4, alt, 90); Box(20.5f, 0, -12, gr); Box(-9, 0, -13, accent, 90); Box(-9, 2.6f, -13, ye, 90); Box(2, 0, -14, alt); Box(22, 0, 12, accent, 90); Box(-19, 0, -8, gr);
            Ramp(13, 0, -16.2f, 2.4f, 7.8f, 2.6f, 0, wall); Ramp(-19, 0, -19.4f, 2.4f, 8, 2.6f, 0, wall);
            B(6, 0, -9.5f, 3, 1.2f, 1.2f, ye); B(-3, 0, -8, 1.3f, 1.3f, 3, wall); B(8, 0, -20, 4, 1.3f, 1.2f, accent); B(-14, 0, -2, 1.4f, 1.4f, 1.4f, ye, true, 25); B(4.5f, 0, -21, 1.3f, 2.4f, 1.3f, wall); B(24, 0, -4, 2, 1.3f, 2, alt);
            Launch(17, 0, -9, new Vector3(-7, 15, 5)); Launch(-6.5f, 0, -3, new Vector3(5, 17, 3)); Lamp(26, 0, -23, ye); Lamp(-26, 0, -23, ye);
            Spot(0, 0, -22); Spot(12, 0, -23); Spot(-13, 0, -23); Spot(24, 0, 1); Spot(0, 0, -4); Spot(13, 2.6f, -5); Spot(-24, 0, -14);
            Skyline(Pal.C(0x9C8A8C), 75, 120, -14);
        }

        // Piramide escalonada entre columnas y arboles.
        void Temple()
        {
            Mood(0x2C6E6A, 0xF0D9A0, 0x4C6B4A, 0xFFE9B8, new Vector3(.55f, .6f, -.45f), 1.05f, 0x86A08C, 120);
            wall = Pal.C(0xB8A883); alt = Pal.C(0x7C7458); accent = Pal.C(0xB5563C); Color leaf = Pal.C(0x4E7F3E), bark = Pal.C(0x5A4330);
            B(0, -1, 0, 52, 1, 52, Pal.C(0x72804E), false); B(25.5f, 0, 0, 1, 8, 52, alt); B(0, 0, 25.5f, 50, 8, 1, alt);
            edge = new Vector2(25, 25); Climbable(16, 0, -15.02f, 0, 7.7f);
            B(0, 0, 0, 15, 1.2f, 15, wall, false); B(0, 1.2f, 0, 10.5f, 1.2f, 10.5f, alt, false); B(0, 2.4f, 0, 6, 1.2f, 6, wall, false); Ramp(0, 0, -13, 3.4f, 10.4f, 3.6f, 0, alt); Ramp(12.6f, 0, 2.6f, 2.8f, 5.6f, 1.2f, -90, alt);
            B(0, 3.6f, 0, 1.3f, 2.4f, 1.3f, accent, false, 45); B(0, 6, 0, .8f, .5f, .8f, Pal.C(0x7BE0C0), false, 45, false, 1.5f); Bulb(new Vector3(0, 6.6f, 0), Pal.C(0x7BE0C0), 14, 1.6f);
            for (int i = 0; i < 3; i++) { B(16, 0, -14 + i * 8, 1.4f, 6.5f, 1.4f, wall); B(16, 6.5f, -14 + i * 8, 2, .5f, 2, alt); } B(16, 7, -10, 1.2f, .7f, 9.5f, wall);
            B(-9, 0, -16, 6, 2.8f, 1.2f, wall); B(-13, 0, -10, 1.2f, 3.4f, 6, alt); B(7, 0, -18, 1.3f, 1.4f, 5, wall); B(3, 0, -20.5f, 4, 1.3f, 1.2f, accent); B(20.5f, 0, -4, 3, 1.3f, 1.2f, alt, true, 20); B(-19.5f, 0, -17, 2.4f, 2.4f, 2.4f, wall, true, 30); B(10.5f, 0, -9, 2, 1.3f, 2, accent, true, 15); B(20, 0, 9, 1.2f, 3, 5, wall);
            foreach (var q in new[] { new Vector3(21.5f, 0, -20), new Vector3(-22, 0, -4), new Vector3(9.5f, 0, -22.5f) }) { B(q.x, 0, q.z, .8f, 7, .8f, bark, true, 20); B(q.x, 6, q.z, 5.5f, 1.8f, 5.5f, leaf, true, 15, false); B(q.x + .8f, 7.6f, q.z - .5f, 3.8f, 1.8f, 3.8f, leaf * 1.15f, true, 50, false); }
            Launch(14, 0, -19, new Vector3(-7, 15, 9)); Launch(-9.5f, 0, -2, new Vector3(6, 14, .8f));
            Spot(0, 0, -22.5f); Spot(-12, 0, -22); Spot(16, 0, -22); Spot(0, 3.6f, -2); Spot(19, 0, 0); Spot(-17, 0, -8); Spot(22.5f, 0, 14);
            Skyline(Pal.C(0x7E9A72), 65, 110, -20);
        }

        /// Sala de exposicion: peanas para las armas y pedestales para los asesinos. Los modelos los pone Expo.
        void Gallery(Color dark)
        {
            B(45, -1, 0, 38, 1, 40, Pal.C(0x4A545E), false); B(45, 0, 19.5f, 38, 7, 1, alt, false); B(45, 0, -19.5f, 38, 7, 1, alt, false); B(64.5f, 0, 0, 1, 7, 40, alt, false);
            for (int s = -1; s <= 1; s += 2) { B(25.2f, 0, -6 + s * 2.15f, 1.7f, 4.2f, .3f, Pal.Ink, false); B(24.32f, 0, -6 + s * 2.15f, .06f, 4.2f, .16f, Pal.Violet, false, 0, false, 1.4f); B(45, 5.6f, s * 18.95f, 37, .25f, .12f, Pal.Violet, false, 0, false, 1.2f); }
            Sign.Put(root, new Vector3(24.9f, 5.05f, -6), 90, "EXPOSICIÓN", .6f, Pal.Cream); Sign.Put(root, new Vector3(24.9f, 4.4f, -6), 90, "ARMAS Y ASESINOS", .3f, Pal.Violet);
            string[] t = { "PRINCIPALES", "SECUNDARIAS", "CUERPO A CUERPO Y UTILIDAD" };
            for (int s = 0; s < 4; s++) for (int i = 0; i < Weapons.Open(s); i++) { var p = Expo.WeaponSpot(s, i, out float yaw); B(p.x, 0, p.z, 1.2f, .95f, 1.2f, dark, false); B(p.x, .95f, p.z, 1.05f, .05f, 1.05f, Weapons.BySlot[s][i].color, false, 0, false, .8f); }
            Sign.Put(root, new Vector3(45, 4.6f, 18.9f), 0, t[0], .7f, Pal.Cream); Sign.Put(root, new Vector3(45, 4.6f, -18.9f), 180, t[2], .7f, Pal.Cream); Sign.Put(root, new Vector3(63.9f, 5.6f, 0), 90, t[1], .7f, Pal.Cream);
            for (int i = 0; i < 4; i++) { float z = -10 + i * 6.6f; for (int k = 0; k < 4; k++) Geo.Make("diana", Geo.Tube(), Mats.Solid(k % 2 == 0 ? Pal.Coral : Pal.Cream, 0, .15f), root, new Vector3(63.94f - k * .015f, 3.7f, z), new Vector3(0, 90, 0), new Vector3(1.9f - k * .5f, 1.9f - k * .5f, .03f)); }
            for (int i = 0; i < Killers.All.Count && i < 10; i++) { if (Killers.All[i].secret) continue; var p = Expo.KillerSpot(i, out float ky); float kz = ky == 0 ? 1 : -1; B(p.x, .16f, p.z + kz * 1.71f, 2.6f, .66f, .05f, Pal.Ink, false); B(p.x, 0, p.z, 3.4f, .35f, 3.4f, Pal.Ink, false); B(p.x, .02f, p.z, 3.5f, .08f, 3.5f, Pal.Coral, false, 0, false, 1); }
            for (int i = 0; i < 4; i++) { Bulb(new Vector3(33 + i * 6.2f, 4.6f, 1), Color.Lerp(Pal.Violet, Color.white, .55f), 13, 1.7f); if (i % 2 == 0) { Bulb(new Vector3(35 + i * 9, 4, 14.5f), Pal.Cream, 13, 1.3f); Bulb(new Vector3(35 + i * 9, 4, -14.5f), Pal.Cream, 13, 1.3f); } } Bulb(new Vector3(59, 4, 0), Pal.Cream, 14, 1.3f);
        }

        // Sala de espera: seis cubiculos de duelo, terminal de codigo y puestos.
        void Lounge()
        {
            Mood(0x14233F, 0x5C5E9E, 0x26304A, 0xCFE0FF, new Vector3(-.35f, .85f, -.3f), .8f, 0x8E9CC0, 170); exposure = .85f;
            wall = Pal.C(0x6F7F92); alt = Pal.C(0x2B4356); accent = Pal.C(0x1FB5A8); Color dark = Pal.C(0x33424F);
            B(0, -1, 0, 52, 1, 40, Pal.C(0x7B8792), false); B(-25.5f, 0, 0, 1, 7, 40, alt, false); B(25.5f, 0, -14, 1, 7, 12, alt, false); B(25.5f, 0, 8, 1, 7, 24, alt, false); B(25.5f, 4, -6, 1, 3, 4, alt, false); B(0, 0, 19.5f, 52, 7, 1, alt); B(24.95f, 5.6f, 0, .12f, .25f, 39, Pal.Lime, true, 0, false, 1.2f); B(0, 5.6f, 18.95f, 50, .25f, .12f, Pal.Lime, true, 0, false, 1.2f);
            edge = new Vector2(63.7f, 19); Gallery(dark);
            // Emblema central
            Geo.Make("pie", Geo.Tube(), Mats.Solid(Pal.Ink, 2), root, new Vector3(0, .2f, 0), new Vector3(90, 0, 0), new Vector3(4.4f, 4.4f, .4f)).AddComponent<BoxCollider>(); Geo.Make("aro", Geo.Tube(), Mats.Solid(Pal.Lime, 0, 1), root, new Vector3(0, .42f, 0), new Vector3(90, 0, 0), new Vector3(3.6f, 3.6f, .06f)); Geo.Make("tapa", Geo.Tube(), Mats.Solid(Pal.Ink, 2), root, new Vector3(0, .45f, 0), new Vector3(90, 0, 0), new Vector3(3.2f, 3.2f, .06f));
            One(new Vector3(.32f, 3.1f, 0), new Vector3(.55f, 2.3f, .3f), Pal.Lime, 0, 0, false, .4f).transform.localEulerAngles = new Vector3(0, 0, -24); One(new Vector3(0, 2.1f, 0), new Vector3(1.6f, .5f, .3f), Pal.Lime, 0, 0, false, .4f).transform.localEulerAngles = new Vector3(0, 0, -14); One(new Vector3(-.32f, 1.35f, 0), new Vector3(.5f, 2, .3f), Pal.Lime, 0, 0, false, .4f).transform.localEulerAngles = new Vector3(0, 0, -24); Bulb(new Vector3(0, 3.5f, -1.5f), Pal.Lime, 12, 1.3f);
            int[] md = { 0, 0, 4, 1, 2, 3 }, mp = { 0, 4, -1, 1, 3, 5 }; string[] tt = { "DUELO 1v1", "DUELO 1v1", "ASESINO", "PAREJAS 2v2", "TRÍOS 3v3", "CAOS" };
            for (int i = 0; i < 6; i++)
            {
                float x = -15 + i % 3 * 15, s = i < 3 ? 1 : -1; Color c = i == 2 ? Pal.Coral : i == 5 ? Pal.Violet : i > 2 ? Pal.Gold : Pal.Teal;
                foreach (int k in new[] { -1, 1 }) { B(x + k * 5.6f, 0, s * 14.5f, .5f, 4.4f, 9, dark, false); B(x + k * 5.6f, .2f, s * 9.95f, .56f, 4, .1f, c, false, 0, false, .6f); }
                B(x, 4.4f, s * 10.6f, 11.7f, 1.7f, .7f, alt, false); B(x, 4.4f, s * 14.8f, 11.7f, .3f, 8.4f, dark, false); B(x, .1f, s * 18.7f, 9, 3.4f, .4f, c * .5f, false, 0, false, .25f); B(x, 0, s * 12.8f, .12f, .05f, 6, Pal.Cream, false, 0, false, .4f);
                var b = new Lobby.Booth { a = new Vector3(x - 2.6f, 0, s * 13), b = new Vector3(x + 2.6f, 0, s * 13), mode = md[i], map = mp[i] };
                MeshRenderer Circle(Vector3 at, Color cc) { Geo.Make("borde", Geo.Tube(), Mats.Solid(Pal.Ink), root, at + Vector3.up * .02f, new Vector3(90, 0, 0), new Vector3(3.1f, 3.1f, .05f)); var o = Geo.Make("circulo", Geo.Tube(), Lobby.Ring(cc, false), root, at + Vector3.up * .035f, new Vector3(90, 0, 0), new Vector3(2.8f, 2.8f, .05f)); Geo.Make("dentro", Geo.Tube(), Mats.Solid(dark), root, at + Vector3.up * .05f, new Vector3(90, 0, 0), new Vector3(2.1f, 2.1f, .05f)); return o.GetComponent<MeshRenderer>(); }
                b.ra = Circle(b.a, Pal.Teal); b.rb = Circle(b.b, Pal.Coral); float yw = s > 0 ? 0 : 180, zf = s * 10.2f;
                Sign.Put(root, new Vector3(x, 5.62f, zf), yw, tt[i], .72f, c); b.sign = Sign.Put(root, new Vector3(x, 4.93f, zf), yw, "", .36f, Pal.Cream); Bulb(new Vector3(x, 3.8f, s * 13.5f), Color.Lerp(c, Color.white, .4f), 9, 1.5f); Lobby.I?.booths.Add(b);
            }
            void Desk(float x, float z, string t, string t2, int tab, Color c)
            {
                float yaw = x > 0 ? 90 : -90, d = Mathf.Sign(x); B(x + d * 2.2f, 0, z, 1, 1.1f, 2.6f, dark, false); B(x + d * 2.4f, 1.1f, z, .3f, 2, 3.4f, Pal.Ink, false); B(x + d * 2.22f, 1.25f, z, .06f, 1.7f, 3.1f, c * .35f, false, 0, false, .5f);
                Geo.Make("circulo", Geo.Tube(), Mats.Solid(c, 0, .9f), root, new Vector3(x, .03f, z), new Vector3(90, 0, 0), new Vector3(2.8f, 2.8f, .05f)); Geo.Make("dentro", Geo.Tube(), Mats.Solid(Pal.Ink), root, new Vector3(x, .045f, z), new Vector3(90, 0, 0), new Vector3(2.3f, 2.3f, .05f));
                Sign.Put(root, new Vector3(x + d * 2.1f, 2.3f, z), yaw, t, .5f, Pal.Cream); Sign.Put(root, new Vector3(x + d * 2.1f, 1.7f, z), yaw, t2, .26f, c); Bulb(new Vector3(x, 3, z), c, 8, 1.1f); Lobby.I?.posts.Add(new Lobby.Post { p = new Vector3(x, 0, z), tab = tab });
            }
            Desk(21, 0, "CÓDIGO\nDE SALA", "\nCREA O ÚNETE", 1, Pal.Lime); Desk(-21, 3.6f, "ARMAS", "ELIGE TU EQUIPO", 2, Pal.Coral); Desk(-21, -3.6f, "ASPECTO", "TRAJES Y PINTURAS", 3, Pal.Gold);
            B(8, 0, -3.6f, 4, .5f, 1.1f, alt); B(-8, 0, -3.6f, 4, .5f, 1.1f, alt);
            Spot(5, 0, -6.5f); Spot(-5, 0, -6.5f); Spot(11, 0, 6.5f); Spot(-13, 0, 1); Spot(16, 0, 3); Spot(0, 0, 6);
            Skyline(Pal.C(0x4A5490), 60, 120, -20);
        }

        /// Siluetas lejanas para dar profundidad.
        void Skyline(Color c, float r0, float r1, float y)
        {
            if (Big) { var q = new System.Random(9); Color rock = Color.Lerp(c, Pal.C(0x1E2B26), .75f); for (int i = 0; i < 26; i++) { float a = i * Mathf.PI * 2 / 26, d = 98 + (float)q.NextDouble() * 34, h = 16 + (float)q.NextDouble() * 26; Geo.Make("monte", Geo.Sphere(), Mats.Solid(rock * (.7f + (float)q.NextDouble() * .4f), 0), root, new Vector3(Mathf.Cos(a) * d, -6, Mathf.Sin(a) * d), new Vector3(0, i * 40, 0), new Vector3(38 + (float)q.NextDouble() * 22, h * 2, 38)); } return; }
            var r = new System.Random(5);
            for (int i = 0; i < 34; i++)
            {
                float a = i * Mathf.PI * 2 / 34 + (float)r.NextDouble() * .15f, d = Mathf.Lerp(r0, r1, (float)r.NextDouble());
                float w = 7 + (float)r.NextDouble() * 11, h = 14 + (float)r.NextDouble() * 34;
                One(new Vector3(Mathf.Cos(a) * d, y + h / 2, Mathf.Sin(a) * d), new Vector3(w, h, w), c, a * 50, 0, false, 0, 3);
            }
        }

        void Finish()
        {
            StaticBatchingUtility.Combine(gameObject);
            Physics.SyncTransforms();
            var src = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(root, Lay.WorldMask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), src);
            var set = NavMesh.GetSettingsByID(0);
            set.agentRadius = .5f; set.agentHeight = 1.8f; set.agentClimb = .4f; set.agentSlope = 45;
            var data = NavMeshBuilder.BuildNavMeshData(set, src, IsZone ? new Bounds(new Vector3(0, -26, 0), new Vector3(118, 100, 118)) : new Bounds(Vector3.zero, Big ? new Vector3(118, 30, 118) : new Vector3(80, 30, 80)), Vector3.zero, Quaternion.identity);
            nav = NavMesh.AddNavMeshData(data); if (Look.I) Look.I.Capture(Vector3.up * 5); if (Big || IsZone) Settle();
        }

        /// Aparta de muebles y arboles los puntos de aparicion, generadores y salidas.
        void Settle()
        {
            var path = new NavMeshPath(); Vector3 hub = Vector3.zero; NavMesh.SamplePosition(new Vector3(0, 0, -edge.y + 5), out var hh, 12, -1); hub = hh.position;
            bool Good(Vector3 q, out Vector3 at) { at = q; if (!NavMesh.SamplePosition(q, out var h, .35f, -1) || Mathf.Abs(h.position.y - q.y) > .3f) return false; if (Physics.CheckCapsule(q + Vector3.up * .55f, q + Vector3.up * 1.4f, .5f, Lay.WorldMask)) return false; return NavMesh.CalculatePath(hub, h.position, -1, path) && path.status == NavMeshPathStatus.PathComplete; }
            void Fix(List<Vector3> l) { for (int i = 0; i < l.Count; i++) { bool ok = Good(l[i], out _); for (int r = 1; r <= 12 && !ok; r++) for (int a = 0; a < 12 && !ok; a++) { Vector3 q = l[i] + Quaternion.Euler(0, a * 30, 0) * Vector3.forward * (r * .4f); if (Mathf.Abs(q.x) < edge.x - 1 && Mathf.Abs(q.z) < edge.y - 1 && Good(q, out var at)) { l[i] = at; ok = true; } } } }
            Fix(spots); Fix(outs);
        }

        public Vector3 RandomSpot() => spots[Random.Range(0, spots.Count)];

        public Vector3 Nearest(Vector3 p)
        {
            Vector3 b = spots[0];
            if (IsZone && Toy(p)) { b = toys[0]; foreach (var s in toys) if ((s - p).sqrMagnitude < (b - p).sqrMagnitude) b = s; return b; }
            foreach (var s in spots) if ((s - p).sqrMagnitude < (b - p).sqrMagnitude) b = s;
            return b;
        }

        /// Salida de equipo: los tres primeros pares de puntos son las bases.
        public Vector3 TeamSpawn(int team, int n) => spots[(n % 3) * 2 + (team == 0 ? 0 : 1)] + Vector3.up * .05f;

        public Vector3 FarSpawn(List<Fighter> all)
        {
            Vector3 best = spots[0]; float bd = -1;
            foreach (var s in spots)
            {
                float d = 999;
                foreach (var f in all) if (f.alive) d = Mathf.Min(d, (f.transform.position - s).magnitude);
                d += Random.value * 8;
                if (d > bd) { bd = d; best = s; }
            }
            return best + Vector3.up * .05f;
        }
    }
}
