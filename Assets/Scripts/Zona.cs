using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Cosas escondidas: se guardan en el equipo de quien las encuentra.
    public static class Secretos
    {
        public static bool Has(string id) => PlayerPrefs.GetInt("secreto_" + id, 0) == 1;
        public static bool Win(string id, string say)
        {
            if (Has(id)) return false; PlayerPrefs.SetInt("secreto_" + id, 1); PlayerPrefs.Save(); Hud.I.Flash(say); Hud.I.Log("", say); Sfx.Ui("win"); return true;
        }
        public static int Keys { get { int n = 0; for (int i = 1; i <= 3; i++) if (Has("llave_" + i)) n++; return n; } }
        /// Armas y asesinos secretos que todavia no has encontrado.
        public static bool Closed(WeaponDef d) => d.secret && !Shop.Has(d);
        public static bool Closed(Killers.Look k) => k.secret && !Shop.Has(k);
    }

    public partial class Arena
    {
        public const int Zone = Hall + 1; public const float SafeR = 10; const float Y0 = -60;
        public readonly List<Vector3> toys = new List<Vector3>(), chests = new List<Vector3>(); public Vector3 toyBox, toyIn, toyOut, toyBoss;
        public bool IsZone => index == Zone;
        public static bool Toy(Vector3 p) => p.y < -25;
        public bool Safe(Vector3 p) => IsZone && !Toy(p) && p.x * p.x + p.z * p.z < SafeR * SafeR;
        /// Un sitio al que ir, sin salir de la parte del mapa en la que se esta.
        public Vector3 RandomSpot(Vector3 from) => IsZone && Toy(from) && toys.Count > 0 ? toys[Random.Range(0, toys.Count)] : RandomSpot();
        public Vector3 CampSpot() { float a = Random.value * 6.283f; return new Vector3(Mathf.Cos(a) * 5.5f, .05f, Mathf.Sin(a) * 5.5f); }

        void Launch1(float x, float y, float z, Vector3 v)
        {
            var p = new Vector3(x, y, z); pads.Add(new Pad { pos = p, vel = v }); Geo.Make("base", Geo.Tube(), Mats.Solid(Pal.Ink), root, p + Vector3.up * .04f, new Vector3(90, 0, 0), new Vector3(2.6f, 2.6f, .08f)); Geo.Make("luz", Geo.Tube(), Mats.Solid(Pal.Lime, 0, .9f), root, p + Vector3.up * .07f, new Vector3(90, 0, 0), new Vector3(1.9f, 1.9f, .08f)); Geo.Make("centro", Geo.Tube(), Mats.Solid(Pal.Ink), root, p + Vector3.up * .1f, new Vector3(90, 0, 0), new Vector3(1.1f, 1.1f, .08f));
        }
        void Disc(Vector3 p, float r, Color c, float emit = 0) => Geo.Make("disco", Geo.Tube(), Mats.Solid(c, 0, emit), root, p, new Vector3(90, 0, 0), new Vector3(r * 2, r * 2, .04f));
        /// Cilindro que se choca, tumbado o de pie.
        void Pole(Vector3 p, float r, float len, Color c, Vector3 euler) { var o = Geo.Make("tubo", Geo.Tube(), Mats.Solid(c, 1), root, p, euler, new Vector3(r * 2, r * 2, len)); o.AddComponent<BoxCollider>(); }

        // ---------- Zona PvP: campamento seguro en el centro y pelea alrededor ----------
        void ZoneMap()
        {
            Mood(0x2E86B8, 0xF2D9A8, 0x7C8A6A, 0xFFE9C0, new Vector3(.45f, .75f, .4f), 1.08f, 0x98A6AE, 185); wall = Pal.C(0xD8C7A0); alt = Pal.C(0x35697A); accent = Pal.C(0xDF6E3D); Color grass = Pal.C(0x8DAA68), road = Pal.C(0xBBAA88), wood = Pal.C(0x8A6A48), gray = Pal.C(0x9AA3A8), yel = Pal.C(0xE3B23C);
            B(0, -1, 0, 104, 1, 104, grass, false); Edge(50, 9, wall); B(49.9f, 6.4f, 0, .2f, .7f, 100, accent, true, 0, false); B(0, 6.4f, 49.9f, 100, .7f, .2f, accent, true, 0, false);
            B(0, 0, 0, 7, .02f, 98, road, false, 0, false); B(0, 0, 0, 98, .025f, 7, road, false, 0, false);
            // Campamento
            Disc(new Vector3(0, .03f, 0), SafeR, Pal.C(0xCFC6A8)); Disc(new Vector3(0, .035f, 0), 3.2f, Pal.C(0xA79C7C)); for (int i = 0; i < 40; i++) { float a = i * 9 * Mathf.Deg2Rad; One(new Vector3(Mathf.Cos(a) * SafeR, .06f, Mathf.Sin(a) * SafeR), new Vector3(.22f, .1f, 1.2f), Pal.Lime, -i * 9, 0, false, 1.1f); }
            for (int i = 0; i < 8; i++) { float a = (i * 45 + 22.5f) * Mathf.Deg2Rad; Vector3 q = new Vector3(Mathf.Cos(a) * SafeR, 0, Mathf.Sin(a) * SafeR); B(q.x, 0, q.z, .25f, 2.6f, .25f, Pal.Ink, false); B(q.x, 2.6f, q.z, .5f, .4f, .5f, Pal.Lime, false, 45, false, 1.2f); if (i % 2 == 0) Bulb(q + Vector3.up * 2.4f, Pal.Lime, 9, 1); }
            for (int i = 0; i < 4; i++) { float a = i * 90 + 45; var q = Quaternion.Euler(0, a, 0) * Vector3.forward * 7.6f; B(q.x, 0, q.z, 3, .5f, .8f, wood, false, a); } for (int i = 0; i < 6; i++) One(new Vector3(0, .22f, 0), new Vector3(.22f, .22f, 1.5f), wood * .7f, i * 60, 12, false, 0); One(new Vector3(0, .55f, 0), new Vector3(.5f, .7f, .5f), Pal.Gold, 45, 0, false, 2); Bulb(new Vector3(0, 1.6f, 0), Pal.C(0xFF9A40), 12, 1.6f);
            foreach (int q in new[] { 0, 180 }) { var d = Quaternion.Euler(0, q, 0) * Vector3.forward; B(-2.6f * d.z, 0, d.z * 9.3f, .3f, 4, .3f, Pal.Ink, false); B(2.6f * d.z, 0, d.z * 9.3f, .3f, 4, .3f, Pal.Ink, false); B(0, 4, d.z * 9.3f, 6.4f, 1.3f, .35f, alt, false); Sign.Put(root, new Vector3(0, 4.65f, d.z * 9.08f), q, "ZONA SEGURA", .72f, Pal.Lime); Sign.Put(root, new Vector3(0, 4.65f, d.z * 9.52f), q + 180, "ZONA SEGURA", .72f, Pal.Lime); }
            // Barrio
            House(-24, -24, 12, 9, 3.4f, wall, accent); House(24, -22, 11, 9, 3.4f, Pal.C(0xB9CBC8), alt); House(-38, -38, 10, 9, 3.2f, Pal.C(0xD9B98C), alt); House(-37, -9, 9, 10, 3.2f, Pal.C(0xC8BFD0), accent);
            // Almacen con entreplanta, a cada lado
            W(28, -44, 46, -44, 0, 6, gray, true, .5f, 7, 11, 0, 3.4f); W(28, -32, 46, -32, 0, 6, gray, true, .5f, 2, 4.4f, 0, 2.8f, 12, 15, .9f, 3); W(28, -44, 28, -32, 0, 6, gray, true, .5f, 4.4f, 7.6f, 0, 3.4f); W(46, -44, 46, -32, 0, 6, gray, true, .5f, 4, 8, 3.2f, 4.8f); B(37, 6, -38, 18.8f, .35f, 12.8f, alt); B(43.4f, 2.9f, -38, 4.6f, .3f, 11.2f, wood); Ramp(38.2f, 0, -41.8f, 2.2f, 5.4f, 3.2f, 0, wood); B(39.2f, 2.9f, -35.2f, 4.2f, .3f, 2.4f, wood);
            foreach (var q in new[] { new Vector4(32, -35, 1.8f, 1.8f), new Vector4(34.2f, -34.6f, 1.6f, 1.4f), new Vector4(32.4f, -41.6f, 2.2f, 2.2f), new Vector4(36.6f, -38, 1.5f, 1.3f) }) B(q.x, 0, q.y, q.z, q.w, q.z, wood * 1.1f, true, q.x * 7);
            // Contenedores: el de arriba se alcanza saltando desde los de abajo
            B(-13, 0, -36, 2.6f, 2.6f, 7, accent); B(-9.9f, 0, -37, 2.6f, 2.6f, 7, alt); B(-11.6f, 2.6f, -36.6f, 2.6f, 2.6f, 7, yel); B(-13.2f, 0, -31, 2.2f, 1.3f, 2.2f, wood); B(12, 0, -41, 7, 2.6f, 2.6f, alt, true, 14); B(17, 0, -36.6f, 2.6f, 2.6f, 6, yel, true, -20); B(9, 0, -29, 2.4f, 1.4f, 2.4f, wood, true, 25);
            // Muro roto, coches y coberturas cerca del campamento
            B(-13, 0, -14, 5, 2.4f, .8f, wall, true, 30); B(13, 0, -13, .8f, 2.2f, 5, wall, true, 24); B(16.5f, 0, -3, 1.2f, 3.2f, 4, alt); B(-16.5f, 0, 3.8f, 3, 1.3f, 1, accent); B(5.5f, 0, -18.5f, 3.4f, 1.3f, 1, accent); B(-5.5f, 0, -21, 1, 2.6f, 4, alt); Car(5.6f, -31, 12, Pal.C(0xB5483A), false); Car(-29, 4.6f, 84, Pal.C(0x3F7F8E), true); Car(30, -5.4f, 95, yel, false); foreach (var q in new[] { new Vector2(20, -29), new Vector2(-20, -33), new Vector2(43, -20), new Vector2(-44, -24), new Vector2(-31, -30) }) Drum(q.x, q.y, accent);
            Tower(42, -10, 5.6f, wood); Launch(-20, 0, -10, new Vector3(4, 16, -9)); Launch(33, 0, -20, new Vector3(-8, 15, 4)); Launch(0, 0, -44, new Vector3(-6.5f, 16, 5)); Lamp(-8, 0, -27, Pal.Gold); Lamp(20, 0, -14, Pal.Gold); Lamp(-44, 0, -16, Pal.Gold); foreach (var q in new[] { new Vector2(-17, -19), new Vector2(31, -14), new Vector2(-30, -44), new Vector2(22, -46), new Vector2(-46, -3) }) Bush(q.x, q.y);
            // Caseta del fondo
            Color hut = Pal.C(0x7A5A3C); B(-47.4f, 0, -47.6f, 2.4f, 2.6f, .2f, hut, false); B(-48.6f, 0, -46.2f, .2f, 2.6f, 2.8f, hut, false); B(-46.2f, 0, -46.2f, .2f, 2.6f, 2.8f, hut, false); B(-47.4f, 2.6f, -46.2f, 2.9f, .2f, 3.2f, accent, false); B(-47.4f, 0, -47, 1.6f, .55f, .9f, Pal.Cream, false);
            foreach (var q in new[] { new Vector2(0, -47), new Vector2(-16, -46), new Vector2(23, -34), new Vector2(47, -27), new Vector2(-47, -33), new Vector2(-30, -17), new Vector2(17, -21), new Vector2(47, -4), new Vector2(-26, 0), new Vector2(9, -23) }) Spot(q.x, 0, q.y);
            // Cofres: y una caja de juguetes enorme en una casa
            foreach (var q in new[] { new Vector3(-27.6f, .05f, -21.6f), new Vector3(27.4f, .05f, -24.6f), new Vector3(44, 3.2f, -34.4f), new Vector3(-40.6f, .05f, -40.4f), new Vector3(30, 0, -42.4f), new Vector3(-6.8f, 0, -45), new Vector3(46.4f, 0, -47) }) { chests.Add(q); chests.Add(new Vector3(-q.x, q.y, -q.z)); }
            toyBox = new Vector3(38, .05f, 40.6f); Color red = Pal.C(0xD8433B); B(38, 0, 42, 3, 1.5f, .25f, red, false); foreach (int k in new[] { -1, 1 }) B(38 + k * 1.5f, 0, 41, .25f, 1.5f, 2, k < 0 ? Pal.C(0x3A78C9) : yel, false); One(new Vector3(38, 2.2f, 42.4f), new Vector3(3.3f, .25f, 2.2f), Pal.C(0x4AA35A), 0, 68, false, 0); Disc(new Vector3(38, .09f, 40.9f), 1.2f, Pal.Violet, 1.2f); Bulb(new Vector3(38, 1.6f, 41), Pal.Violet, 6, 1.6f); Sign.Put(root, new Vector3(38, .8f, 42.18f), 0, "?", .8f, Pal.Cream);
            ToyRoom(); floor = -75; Woods(57, 60, 47, 8, .1f); Skyline(Pal.C(0xB8A890), 82, 125, -10);
        }

        // ---------- Cuarto de juguetes gigante, muy por debajo del mapa ----------
        void ToyRoom()
        {
            float Y = Y0; Color[] c = { Pal.C(0xD8433B), Pal.C(0xF0B92F), Pal.C(0x3A78C9), Pal.C(0x4AA35A), Pal.C(0x8E5CC2), Pal.C(0xF08A3A) }; Color floorC = Pal.C(0xC99E6B), paper = Pal.C(0x9CC4DE), white = Pal.C(0xF1ECDF), bedW = Pal.C(0x8C5F3B);
            B(0, Y - 1, 0, 50, 1, 50, floorC, false); for (int i = -5; i <= 5; i++) B(i * 4.4f, Y, 0, .08f, .012f, 48, floorC * .75f, false, 0, false); B(0, Y + 24, 0, 50, 1, 50, white, false);
            foreach (int k in new[] { -1, 1 }) { B(k * 24.5f, Y, 0, 1, 24, 50, paper, false); B(0, Y, k * 24.5f, 48, 24, 1, paper, false); for (int i = -5; i <= 5; i++) { B(k * 23.96f, Y + 2.4f, i * 4.2f, .1f, 21.6f, 1.3f, Color.Lerp(paper, Color.white, .45f), false, 0, false); B(i * 4.2f, Y + 2.4f, k * 23.96f, 1.3f, 21.6f, .1f, Color.Lerp(paper, Color.white, .45f), false, 0, false); } B(k * 23.9f, Y, 0, .2f, 2.2f, 48, white, false, 0, false); B(0, Y, k * 23.9f, 48, 2.2f, .2f, white, false, 0, false); }
            Disc(new Vector3(0, Y + .02f, 0), 9, c[2]); Disc(new Vector3(0, Y + .03f, 0), 7.4f, white); Disc(new Vector3(0, Y + .04f, 0), 5.8f, c[0]); Disc(new Vector3(0, Y + .05f, 0), 3.6f, c[1]);
            // Cama, con lapiz de rampa
            B(-16, Y, 13, 13, 3.2f, 19, bedW, false); B(-16, Y + 3.2f, 13, 12.4f, 1, 18.6f, white, false); B(-16, Y, 23, 13.6f, 9, .9f, bedW * .85f, false); B(-16, Y + 4.2f, 10, 12.8f, .35f, 11, c[4], false); B(-16, Y + 4.2f, 19.6f, 8, 1.1f, 4, white, false); Ramp1(-16, Y, -5.6f, 2, 9.4f, 4.25f, 0, c[1]); B(-16, Y, -6.6f, 1.6f, .35f, 1.6f, c[0], false);
            // Bloques de letras
            void Cube(float x, float y, float z, float w, int k, string t, float yaw = 0) { B(x, Y + y, z, w, w, w, c[k], false, yaw); for (int q = 0; q < 4; q++) { var d = Quaternion.Euler(0, yaw + q * 90, 0); Sign.Put(root, new Vector3(x, Y + y + w / 2, z) - d * Vector3.forward * (w / 2 + .03f), yaw + q * 90, t, w * .5f, white); } }
            Cube(-6, 0, -12, 2.6f, 0, "V", 12); Cube(-9.4f, 0, -13, 2.6f, 2, "O", -8); Cube(-7.8f, 2.6f, -12.6f, 2.4f, 3, "L", 20); Cube(7, 0, -6.5f, 2.2f, 1, "T", 30); Cube(9.4f, 0, 6.6f, 2.6f, 4, "A", -14); Cube(-3.5f, 0, 9, 2.4f, 5, "J", 8); Cube(-20.5f, 0, -13, 2.8f, 1, "E", 0); Cube(-20.5f, 2.8f, -13, 2.4f, 0, "?", 14);
            // Castillo con torre a la que se sube por una escalera
            Color st = Pal.C(0xB9A9D6); W(9, 11, 21, 11, Y, 4, st, false, .8f, 4.4f, 7.6f, 0, 3.4f); W(9, 21, 21, 21, Y, 4, st, false, .8f); W(9, 11, 9, 21, Y, 4, st, false, .8f, 4, 6.4f, 0, 2.8f); W(21, 11, 21, 21, Y, 4, st, false, .8f); for (int i = 0; i < 7; i++) { B(9 + i * 2, Y + 4, 11, 1, .8f, .8f, st, false); B(9 + i * 2, Y + 4, 21, 1, .8f, .8f, st, false); }
            foreach (var q in new[] { new Vector2(9, 11), new Vector2(9, 21), new Vector2(21, 11) }) { B(q.x, Y, q.y, 2.4f, 6, 2.4f, st * .92f, false); Geo.Make("cono", Geo.Taper(new Vector2(3.2f, 3.2f), new Vector2(.1f, .1f), 3, .02f), Mats.Solid(c[0], 1), root, new Vector3(q.x, Y + 7.5f, q.y), Vector3.zero, Vector3.one); } B(20, Y, 20, 3.6f, 8, 3.6f, st * .92f, false); foreach (int i in new[] { -1, 1 }) { B(20 + i * 1.6f, Y + 8, 20, .35f, .8f, 3.6f, st, false); } B(20, Y + 8, 21.6f, 3.6f, .8f, .35f, st, false); Climbable(20, Y, 18.18f, 0, 8, false);
            // Tren y via
            for (int i = 0; i < 28; i++) { float a = i * Mathf.PI * 2 / 28; B(Mathf.Cos(a) * 11.6f, Y, Mathf.Sin(a) * 11.6f, 1.8f, .07f, .4f, bedW, false, -a * Mathf.Rad2Deg, false); }
            void Wagon(float deg, Color k, bool loco) { float a = deg * Mathf.Deg2Rad; var o = new Vector3(Mathf.Cos(a) * 11.6f, Y, Mathf.Sin(a) * 11.6f); float yaw = -deg; var q = Quaternion.Euler(0, yaw, 0); One(o + Vector3.up * .95f, new Vector3(1.7f, .9f, 3.2f), k, yaw, 0, true, 0); foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) Geo.Make("rueda", Geo.Tube(), Mats.Solid(Pal.Ink), root, o + q * new Vector3(i * .9f, .45f, j * 1), new Vector3(0, yaw + 90, 0), new Vector3(.9f, .9f, .2f)); if (loco) { One(o + q * new Vector3(0, 2, -.9f), new Vector3(1.7f, 1.4f, 1.3f), c[2], yaw, 0, true, 0); Geo.Make("caldera", Geo.Tube(), Mats.Solid(c[0], 1), root, o + q * new Vector3(0, 1.8f, .6f), new Vector3(0, yaw, 0), new Vector3(1.3f, 1.3f, 1.9f)); Geo.Make("chimenea", Geo.Tube(), Mats.Solid(Pal.Ink), root, o + q * new Vector3(0, 2.7f, 1.1f), new Vector3(90, 0, 0), new Vector3(.5f, .5f, .9f)); } else One(o + q * new Vector3(0, 1.7f, 0), new Vector3(1.2f, .7f, 2.2f), k * .8f, yaw, 0, true, 0); }
            Wagon(-30, c[0], true); Wagon(-49, c[1], false); Wagon(-68, c[3], false); Wagon(170, c[4], false);
            // Casa de muñecas abierta por delante, con dos pisos
            Color pink = Pal.C(0xF2A9BE); B(16, Y, -22.6f, 13, 9, .4f, pink, false); foreach (int i in new[] { -1, 1 }) B(16 + i * 6.4f, Y, -19, .4f, 9, 7, pink, false); B(14.2f, Y + 4, -19, 8.8f, .3f, 7, white, false); B(16, Y + 9, -19, 13.8f, .3f, 8, c[0], false); One(new Vector3(16, Y + 11, -20.7f), new Vector3(14, .3f, 5.6f), c[0], 0, -38, true, 0); One(new Vector3(16, Y + 11, -17.3f), new Vector3(14, .3f, 5.6f), c[0], 180, -38, true, 0); Ramp1(20.6f, Y, -15.6f, 2.2f, 5.8f, 4.3f, 180, bedW); B(20.6f, Y + 4, -21.8f, 4, .3f, 1.4f, white, false); B(12, Y, -20.6f, 2.6f, 1.2f, 1.6f, c[4], false); B(12.4f, Y + 4.3f, -20.8f, 2, 1.4f, 1.4f, c[2], false);
            // Estanteria con libros por escalones
            for (int i = 0; i < 4; i++) B(-22.6f, Y + 1.3f * (i + 1) - .3f, -20 + i * 3.4f, 2.6f, .3f, 3.3f, bedW, false); for (int i = 0; i < 4; i++) B(-22.6f, Y, -20 + i * 3.4f, 2.4f, 1.3f * (i + 1) - .3f, 3, c[(i + 2) % 6], false);
            // Lapices, canicas y una pelota
            Pole(new Vector3(-13, Y + .5f, -18.5f), .5f, 9, c[3], new Vector3(0, 80, 0)); Pole(new Vector3(2.6f, Y + .5f, -15.4f), .5f, 7, c[5], new Vector3(0, -62, 0)); Pole(new Vector3(-2.4f, Y + .5f, 17.4f), .5f, 8, c[0], new Vector3(0, 35, 0)); foreach (var q in new[] { new Vector3(4.6f, 1.6f, 18), new Vector3(-5.6f, 1.1f, -4.4f), new Vector3(4, 1.3f, 5.2f) }) { var o = Geo.Make("pelota", Geo.Sphere(), Mats.Solid(c[(int)(q.x + 9) % 6], 2), root, new Vector3(q.x, Y + q.y, q.z), Vector3.zero, Vector3.one * q.y * 2); o.AddComponent<SphereCollider>(); }
            Launch1(2.5f, Y, -21, new Vector3(6.5f, 16, 0)); Launch1(-21, Y, 1, new Vector3(3, 15, 6)); foreach (var q in new[] { new Vector3(-12, 17, -12), new Vector3(12, 17, -12), new Vector3(-12, 17, 12), new Vector3(12, 17, 12), new Vector3(0, 12, 0) }) Bulb(new Vector3(q.x, Y + q.y, q.z), Pal.C(0xFFE2B0), 36, 1.5f); Bulb(new Vector3(16, Y + 6.4f, -18), Pal.C(0xFFB0D0), 11, 1.4f);
            foreach (var q in new[] { new Vector2(0, -8), new Vector2(0, 8), new Vector2(-9, 0), new Vector2(8, 0), new Vector2(-14, -10), new Vector2(15, 5), new Vector2(3, -19), new Vector2(6, 21), new Vector2(15, 16) }) toys.Add(new Vector3(q.x, Y, q.y)); toyBoss = new Vector3(0, Y + .05f, 3); toyIn = new Vector3(-3, Y + .05f, -21.5f); toyOut = new Vector3(-8, Y + .05f, -21.5f); Disc(toyOut + Vector3.up * .04f, 1.4f, Pal.Teal, 1.3f); Sign.Put(root, new Vector3(-8, Y + 3.2f, -23.8f), 180, "SALIR", 1, Pal.Teal); chests.Add(new Vector3(-20, Y + 4.55f, 8)); chests.Add(new Vector3(12, Y, 18.6f)); chests.Add(new Vector3(12, Y + 4.3f, -17.4f)); chests.Add(new Vector3(-6.4f, Y, 21.6f));
        }
    }

    /// Lo que pasa dentro de la Zona: cofres, llaves, secretos y la caja que baja al cuarto de juguetes.
    public class Zona : MonoBehaviour
    {
        public class Chest { public Vector3 p; public Transform o, lid; public Renderer glow; public float ready, near; }
        public class Hidden { public string id, say; public Vector3 p; public Transform o; }
        public static Zona I; public readonly List<Chest> chests = new List<Chest>(); public readonly List<Hidden> hidden = new List<Hidden>(); Transform root; bool safe = true; float portT; public static int Opened;
        static float Y => -60; void Awake() => I = this;

        void Build()
        {
            root = new GameObject("zona").transform; safe = true; portT = 0; var gold = Mats.Solid(Pal.Gold, 1); var wood = Mats.Solid(Pal.C(0x7B5130), 1);
            foreach (var q in Arena.I.chests)
            {
                var c = new Chest { p = q, o = new GameObject("cofre").transform }; c.o.SetParent(root, false); c.o.position = q; Vector3 to = Arena.Toy(q) ? new Vector3(0, q.y, 0) - q : -q; to.y = 0; c.o.rotation = Quaternion.Euler(0, Mathf.Round(Quaternion.LookRotation(to).eulerAngles.y / 90) * 90, 0);
                Geo.Make("caja", Geo.Box(new Vector3(1.1f, .5f, .7f), .05f), wood, c.o, new Vector3(0, .25f, 0), Vector3.zero, Vector3.one); c.lid = new GameObject("tapa").transform; c.lid.SetParent(c.o, false); c.lid.localPosition = new Vector3(0, .5f, -.35f); Geo.Make("tapa", Geo.Box(new Vector3(1.14f, .24f, .74f), .08f), wood, c.lid, new Vector3(0, .12f, .35f), Vector3.zero, Vector3.one); foreach (int s in new[] { -1, 1 }) { Geo.Make("aro", Geo.Box(new Vector3(.1f, .52f, .73f), .02f), gold, c.o, new Vector3(s * .36f, .25f, 0), Vector3.zero, Vector3.one); Geo.Make("aro", Geo.Box(new Vector3(.1f, .27f, .77f), .02f), gold, c.lid, new Vector3(s * .36f, .12f, .35f), Vector3.zero, Vector3.one); } c.glow = Geo.Make("cierre", Geo.Box(new Vector3(.2f, .24f, .08f), .02f), Mats.Solid(Pal.Lime, 0, 1.4f), c.o, new Vector3(0, .46f, .37f), Vector3.zero, Vector3.one).GetComponent<Renderer>(); chests.Add(c);
            }
            Hide("llave_1", "Llave de cuerda", new Vector3(42, 5.6f, -10), Key); Hide("llave_2", "Llave de cuerda", new Vector3(11.6f, 5.2f, 36.6f), Key); Hide("llave_3", "Llave de cuerda", new Vector3(-44, 3.2f, 41), Key);
            Hide("gorro_14", "¡Gorro de hélice desbloqueado!", new Vector3(-42, 5.6f, 11.4f), Star); Hide("gorro_15", "¡Gorro de rollo de papel desbloqueado!", new Vector3(-47.4f, .56f, -46.9f), Roll); Hide("arma_dardita", "¡Arma secreta: Dardita!", new Vector3(47.6f, 0, 48), t => Gun("dardita", t));
            Hide("arma_trencito", "¡Arma secreta: Trencito!", new Vector3(20, Y + 8, 20), t => Gun("trencito", t)); Hide("arma_chillon", "¡Arma secreta: Chillón!", new Vector3(-16, Y + 5.3f, 19.6f), t => Gun("chillon", t)); Hide("arma_papelon", "¡Encontraste el Papelón, el sniper de cartón!", new Vector3(8, 0, -13), t => Gun("papelon", t)); Hide("polera_7", "¡Polera de juguete desbloqueada!", new Vector3(-22.4f, Y + 5.2f, -9.8f), Star); Hide("asesino_Muñeca Rota", "¡Asesina secreta: Muñeca Rota!", new Vector3(17, Y + 4.3f, -21.4f), Star);
            // Tesoros de monedas: en los rincones del barrio y del cuarto de juguetes.
            var spots = new[] { new Vector3(-47, 0, 20), new Vector3(46, 0, 17), new Vector3(-18, 0, 46), new Vector3(24, 0, 44), new Vector3(-24, 0, -47), new Vector3(16, Y, -20), new Vector3(15, Y, 16) };
            for (int i = 0; i < spots.Length; i++) Hide("tesoro_" + (i + 1), "¡Tesoro escondido! +60 monedas", spots[i], Pouch);
        }
        void Hide(string id, string say, Vector3 p, System.Action<Transform> look)
        {
            if (Secretos.Has(id)) return; var h = new Hidden { id = id, say = say, p = p, o = new GameObject(id).transform }; h.o.SetParent(root, false); h.o.position = p + Vector3.up * .9f; look(h.o); hidden.Add(h); Geo.Make("aura", Geo.Tube(), Mats.Solid(Pal.Violet, 0, 1.4f), root, p + Vector3.up * .06f, new Vector3(90, 0, 0), new Vector3(1.1f, 1.1f, .03f)).transform.SetParent(h.o, true);
        }
        static void Key(Transform t) { var g = Mats.Solid(Pal.Gold, 1, .35f); Geo.Make("vara", Geo.Tube(), g, t, new Vector3(0, -.1f, 0), new Vector3(90, 0, 0), new Vector3(.09f, .09f, .5f)); foreach (int s in new[] { -1, 1 }) Geo.Make("ala", Geo.Tube(), g, t, new Vector3(s * .15f, .24f, 0), Vector3.zero, new Vector3(.3f, .3f, .07f)); Geo.Make("diente", Geo.Box(new Vector3(.18f, .08f, .05f), .01f), g, t, new Vector3(.08f, -.3f, 0), Vector3.zero, Vector3.one); }
        static void Pouch(Transform t) { var gold = Mats.Solid(Pal.Gold, 1, .5f); for (int i = 0; i < 4; i++) Geo.Make("moneda", Geo.Tube(), gold, t, new Vector3((i % 2) * .09f - .045f, -.22f + i * .07f, 0), new Vector3(90, 0, 0), new Vector3(.34f, .34f, .05f)); Geo.Make("moneda", Geo.Tube(), gold, t, new Vector3(0, .2f, 0), Vector3.zero, new Vector3(.4f, .4f, .06f)); }
        static void Star(Transform t) { for (int i = 0; i < 5; i++) Geo.Make("punta", Geo.Taper(new Vector2(.2f, .1f), new Vector2(.01f, .02f), .3f, .004f), Mats.Solid(Pal.Gold, 0, .9f), t, Quaternion.Euler(0, 0, i * 72) * Vector3.up * .16f, new Vector3(0, 0, i * 72), Vector3.one); }
        static void Roll(Transform t) { Geo.Make("rollo", Geo.Tube(), Mats.Solid(Pal.Cream), t, Vector3.zero, new Vector3(90, 0, 0), new Vector3(.4f, .4f, .34f)); Geo.Make("hueco", Geo.Tube(), Mats.Solid(Pal.C(0x7A5A38)), t, Vector3.zero, new Vector3(90, 0, 0), new Vector3(.14f, .14f, .36f)); }
        static void Gun(string id, Transform t) { foreach (var l in Weapons.BySlot) foreach (var d in l) if (d.id == id) Weapons.Build(d, t, true); t.localScale = Vector3.one * 1.7f; }
        void Clear() { if (root) Destroy(root.gameObject); root = null; chests.Clear(); hidden.Clear(); }

        void Update()
        {
            var g = Game.I; bool on = g.Zone && g.InMatch && Arena.I && Arena.I.IsZone; if (!on) { if (root) Clear(); return; } if (!root) Build();
            float dt = Time.deltaTime, now = Time.time; foreach (var h in hidden) if (h.o) { h.o.Rotate(0, 60 * dt, 0, Space.World); }
            foreach (var c in chests) { bool full = now >= c.ready; c.lid.localRotation = Quaternion.Slerp(c.lid.localRotation, Quaternion.Euler(full ? 0 : -105, 0, 0), 8 * dt); if (c.glow.enabled != full) c.glow.enabled = full; }
            var p = g.player; if (g.state != Game.State.Fight || !p) return; if (!p.alive) { g.sub = ""; safe = true; return; } Vector3 at = p.transform.position; portT -= dt;
            bool s = Arena.I.Safe(at); if (s != safe) { safe = s; Hud.I.Flash(s ? "ZONA SEGURA" : Arena.Toy(at) ? "¡EL CUARTO DE JUGUETES!" : "¡ZONA PvP!"); } string sub = s ? "Aquí nadie te puede herir. Sal del círculo para pelear" : "";
            foreach (var c in chests)
            {
                if (now < c.ready || (c.p - at).sqrMagnitude > 3.6f) { c.near = 0; continue; } c.near += dt; sub = "Abriendo el cofre…"; if (c.near < .6f) continue; c.near = 0; c.ready = now + 45; Opened++; Loot(p); break;
            }
            for (int i = hidden.Count - 1; i >= 0; i--)
            {
                var h = hidden[i]; if ((h.p - at).sqrMagnitude > 2.9f) continue; bool key = h.id.StartsWith("llave"); if (Secretos.Win(h.id, h.say) && h.id.StartsWith("tesoro")) Shop.Earn(60); if (h.id == "arma_papelon") for (int ws = 0; ws < 3; ws++) { int wi = Weapons.BySlot[ws].FindIndex(d => d.id == "papelon"); if (wi >= 0) Ask(p, 0, ws, wi); } if (key) Hud.I.Flash("LLAVE DE CUERDA  " + Secretos.Keys + "/3"); Fx.I.Ring(h.p + Vector3.up, Vector3.up, Pal.Gold, 2.4f); Destroy(h.o.gameObject); hidden.RemoveAt(i);
            }
            if (!Arena.Toy(at) && (Arena.I.toyBox - at).sqrMagnitude < 2.6f) { int k = Secretos.Keys; if (k < 3) sub = "La caja está cerrada. Llaves de cuerda: " + k + " de 3"; else if (portT <= 0) Port(p, Arena.I.toyIn); }
            if (Arena.Toy(at) && portT <= 0 && (Arena.I.toyOut - at).sqrMagnitude < 2) Port(p, Arena.I.CampSpot()); g.sub = sub;
        }
        void Port(Fighter p, Vector3 to) { portT = 2; p.motor.Teleport(to); p.yaw = 0; Sfx.Ui("go"); }

        // ---------- Premios ----------
        void Loot(Fighter p)
        {
            Sfx.Ui("win"); float r = Random.value; if (r < .5f) { int s = Random.Range(0, 3), i = Random.Range(0, Weapons.Open(s)); Hud.I.Flash(Weapons.BySlot[s][i].name.ToUpperInvariant()); Ask(p, 0, s, i); } else if (r < .75f) { Hud.I.Flash("VENDA Y JERINGA"); Ask(p, 1, 0, 0); } else Shop.Earn(Random.Range(3, 9) * 5);
        }
        public static void Ask(Fighter p, int kind, int s, int i) { if (Net.Client) { if (kind == 1) Give(p, 1, 0, 0); Net.Ask(Net.K.Loot, w => { w.Write((byte)kind); w.Write((byte)s); w.Write((byte)i); }); } else { Give(p, kind, s, i); Net.SendLoot(p, kind, s, i); } }
        public static void Give(Fighter f, int kind, int s, int i)
        {
            if (!f || !f.alive || f.Role == 1) return; if (kind == 1) { f.bands = Mathf.Min(3, f.bands + 1); f.shots = Mathf.Min(3, f.shots + 1); return; }
            s = Mathf.Clamp(s, 0, 2); f.loadout[s] = Mathf.Clamp(i, 0, Weapons.BySlot[s].Count - 1); f.arms.Equip(f.loadout); f.arms.Select(s);
        }
        /// En la zona segura el cambio de armas del menu vale al momento.
        public static bool Refit()
        {
            var g = Game.I; var p = g.player; if (!g.Zone || !p || !p.alive || g.state != Game.State.Fight || !Arena.I.Safe(p.transform.position)) return false; bool same = true; for (int s = 0; s < 4; s++) same &= p.loadout[s] == Cfg.Loadout(s); if (same) return true; if (Net.Client) { Net.SendLook(); return true; }
            for (int s = 0; s < 4; s++) p.loadout[s] = Cfg.Loadout(s); p.arms.Equip(p.loadout); Net.SendPlace(p); return true;
        }
    }
}