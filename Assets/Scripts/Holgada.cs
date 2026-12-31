using UnityEngine;

namespace Voltaje
{
    /// Prendas anchas con tela que se mueve: bajos de polera y chaqueta, mangas y pantalones baggy.
    public static partial class Anatomy
    {
        static bool Wide(string k) => k == "polera" || k == "franjas" || k == "y2k" || k == "capucha" || k == "camisa" || k == "sanitario";
        public static bool Loose => Kit != null && Wide(Kit.kit);

        static void Hem(Transform t, Bounds b)
        {
            var k = Kit; bool open = k.kit == "cuero" || k.kit == "lenador" || k.kit == "mochila"; if (!open && !Wide(k.kit)) return; float w = b.size.x / 2, d = b.size.z / 2, big = k.kit == "y2k" ? .035f : k.kit == "capucha" ? .02f : .012f; var c = b.center;
            Tela.Add(t, Rag(k.a, k.smooth), new Vector3(c.x, b.min.y + .24f, c.z), new Vector3(c.x, b.min.y - (k.kit == "y2k" ? .2f : .12f), c.z), new Vector2(w + .006f, d + .006f), new Vector2(w + .022f + big, d + .03f + big), .1f, 1, open ? 112 : 0, open ? 428 : 360, .82f, k.kit == "capucha" ? .05f : 0);
        }

        /// Manga ancha: el brazo va a lo largo de Z.
        public static void Baggy(Transform r, Bounds b, float from, float to)
        {
            var k = Kit; bool lng = k.kit == "capucha" || k.kit == "camisa"; float x = b.size.x / 2, y = b.size.y / 2, L = to - from; float end = lng ? to - .16f : from + L * (k.kit == "y2k" ? .56f : .46f);
            Tela.Add(r, Rag(k.a, k.smooth), new Vector3(b.center.x, b.center.y, from + .012f), new Vector3(b.center.x, b.center.y, end), new Vector2(x + .012f, y + .012f), new Vector2(x + (lng ? .016f : .035f), y + (lng ? .02f : .042f)), lng ? .035f : .07f, 1.2f, 0, 360, .8f, lng ? .1f : .03f);
        }

        /// Pantalon segun el corte: 1 baggy, 2 cargo, 3 corto ancho.
        public static void Baggies(Transform r, Bounds b, Color suit, float side)
        {
            var k = Kit; if (k == null || k.cut == 0) return; var m = Legs(suit); float w = b.size.x / 2, d = b.size.z / 2, h = b.size.y; var c = b.center; bool shorts = k.cut == 3; float low = shorts ? b.max.y - h * .6f : b.min.y + .055f;
            Tela.Add(r, m, new Vector3(c.x, b.max.y - .02f, c.z), new Vector3(c.x + side * (shorts ? .04f : .046f), low, c.z - .008f), new Vector2(w + .004f, d + .008f), new Vector2(w + (shorts ? .034f : .038f), d + (shorts ? .055f : .075f)), shorts ? .08f : .1f, 1, 0, 360, .72f, .05f);
            if (shorts)
            {
                Geo.Make("ropa", Geo.Box(new Vector3(b.size.x + .004f, h * .42f, b.size.z + .004f), .02f), Fin(Tone(suit), 0, .34f, 0), r, new Vector3(c.x, b.min.y + h * .21f, c.z), Vector3.zero, Vector3.one);
                Geo.Make("ropa", Geo.Box(new Vector3(b.size.x + .009f, .15f, b.size.z + .009f), .02f), Rag(Pal.C(0xE6E4DC)), r, new Vector3(c.x, b.min.y + .2f, c.z), Vector3.zero, Vector3.one);
            }
            else if (k.cut == 2) { Block(r, new Vector3(c.x + side * (w + .045f), c.y - .02f, c.z), new Vector3(.045f, .17f, .16f), m, .012f, Vector3.zero); Block(r, new Vector3(c.x + side * (w + .052f), c.y + .055f, c.z), new Vector3(.045f, .04f, .17f), Rag(k.pants * .7f), .01f, Vector3.zero); }
        }
    }
}