using UnityEngine;

namespace Voltaje
{
    /// Cuchillos con vida: modelos propios con piezas que se mueven, giro al sacarlos e inspección (tecla I).
    public static class Cuchillos
    {
        public static readonly string[] Ids = { "prisma", "polilla", "carmesi", "trueno_puno", "medialuna" };
        public static bool Is(string id) => System.Array.IndexOf(Ids, id) >= 0;

        static Transform Node(Transform p, string n, Vector3 at) { var o = new GameObject(n).transform; o.SetParent(p, false); o.localPosition = at; o.gameObject.layer = p.gameObject.layer; return o; }
        static void Part(Transform p, Mesh m, Material mat, Vector3 at, Vector3 rot, Vector3 scale, bool shadow)
        {
            var g = Geo.Make("hoja", m, mat, p, at, rot, scale); g.layer = p.gameObject.layer;
            if (!shadow) g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public static Transform Build(string id, Transform parent, bool shadow)
        {
            var steel = Mats.Solid(Pal.C(0xC9D2DA), 2); var black = Mats.Solid(Pal.C(0x17181D), 1); var gold = Mats.Solid(Pal.C(0xD8A84A), 2);
            var root = Node(parent, "cuchillo", new Vector3(0, 0, id == "trueno_puno" ? .09f : .02f)); root.localScale = Vector3.one * (id == "trueno_puno" ? 1.15f : 1.3f);
            void Box(Transform p, Material m, Vector3 at, Vector3 size, float rx = 0) => Part(p, Geo.Box(size, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * .3f), m, at, new Vector3(rx, 0, 0), Vector3.one, shadow);
            // Hoja que acaba en punta, a lo largo de z desde "at".
            void Edge(Transform p, Material m, Vector3 at, float len, float wide, float thick, float rx = 0) => Part(p, Geo.Taper(new Vector2(thick, wide), new Vector2(.001f, .003f), len, .001f), m, at + Quaternion.Euler(rx, 0, 0) * new Vector3(0, 0, len / 2), new Vector3(90 + rx, 0, 0), Vector3.one, shadow);
            void Ring(Transform p, Material m, Vector3 at, float r) { for (int i = 0; i < 10; i++) { float a = i * 36; Box(p, m, at + Quaternion.Euler(a, 0, 0) * new Vector3(0, r, 0), new Vector3(.008f, .006f, r * .68f), a); } }
            var tip = new Vector3(0, 0, .2f);
            switch (id)
            {
                case "prisma":
                    var violet = Mats.Solid(Pal.C(0x9B5CFF), 0, 1.8f); var pale = Mats.Solid(Pal.C(0xE6D4FF), 0, 2.4f);
                    Box(root, black, new Vector3(0, 0, -.035f), new Vector3(.022f, .03f, .11f)); Box(root, violet, new Vector3(0, 0, -.035f), new Vector3(.024f, .007f, .08f));
                    Edge(root, pale, new Vector3(0, 0, .02f), .2f, .026f, .006f);
                    for (int s = -1; s <= 1; s += 2) { var w = Node(root, s < 0 ? "a" : "b", new Vector3(0, s * .014f, .02f)); Edge(w, violet, Vector3.zero, .14f, .03f, .004f); Box(w, black, new Vector3(0, 0, .01f), new Vector3(.012f, .014f, .03f)); }
                    tip.z = .22f; break;
                case "polilla":
                    var acid = Mats.Solid(Pal.C(0xA6E22E), 1, .5f);
                    Box(root, steel, new Vector3(0, 0, .085f), new Vector3(.005f, .028f, .11f)); Edge(root, steel, new Vector3(0, 0, .138f), .05f, .028f, .005f); Box(root, black, new Vector3(0, 0, .03f), new Vector3(.012f, .034f, .012f));
                    for (int s = -1; s <= 1; s += 2) { var h = Node(root, s < 0 ? "a" : "b", new Vector3(0, s * .009f, .03f)); Box(h, black, new Vector3(0, 0, -.065f), new Vector3(.018f, .014f, .13f)); for (int i = 0; i < 4; i++) Box(h, acid, new Vector3(0, 0, -.025f - i * .027f), new Vector3(.02f, .007f, .013f)); }
                    tip.z = .19f; break;
                case "carmesi":
                    var red = Mats.Solid(Pal.C(0xB0182A), 2); var glowRed = Mats.Solid(Pal.C(0xFF3B4E), 0, 1.6f);
                    Box(root, black, new Vector3(0, 0, -.03f), new Vector3(.02f, .026f, .09f)); Box(root, red, new Vector3(0, 0, .022f), new Vector3(.018f, .07f, .016f));
                    Edge(root, red, new Vector3(0, 0, .028f), .19f, .034f, .007f); Box(root, glowRed, new Vector3(0, 0, .08f), new Vector3(.008f, .006f, .1f)); Ring(root, red, new Vector3(0, 0, -.098f), .022f);
                    tip.z = .22f; break;
                case "trueno_puno":
                    var blue = Mats.Solid(Pal.C(0x35D6FF), 0, 2.2f);
                    Box(root, black, new Vector3(0, 0, .0f), new Vector3(.1f, .1f, .1f)); Box(root, gold, new Vector3(0, 0, -.06f), new Vector3(.112f, .112f, .03f)); Box(root, gold, new Vector3(0, 0, .055f), new Vector3(.108f, .04f, .025f));
                    for (int i = 0; i < 3; i++) Edge(root, steel, new Vector3(0, -.03f + i * .03f, .06f), .05f, .022f, .02f);
                    var core = Node(root, "a", new Vector3(0, .058f, 0)); Box(core, blue, Vector3.zero, new Vector3(.035f, .016f, .035f)); tip.z = .12f; break;
                default: // medialuna
                    var teal = Mats.Solid(Pal.C(0x2FE0C0), 0, 1.3f);
                    Box(root, black, new Vector3(0, 0, -.03f), new Vector3(.018f, .028f, .085f)); Ring(root, steel, new Vector3(0, 0, -.095f), .023f);
                    var at = new Vector3(0, 0, .012f); float ang = 0;
                    for (int i = 0; i < 6; i++) { float w2 = .04f - i * .005f; var q = Quaternion.Euler(ang, 0, 0); Box(root, steel, at + q * new Vector3(0, 0, .016f), new Vector3(.006f, w2, .036f), ang); Box(root, teal, at + q * new Vector3(0, -w2 / 2, .016f), new Vector3(.007f, .004f, .034f), ang); at += q * new Vector3(0, 0, .03f); ang += 16; }
                    Edge(root, steel, at, .045f, .012f, .006f, ang); tip = at; break;
            }
            // Remaches y contera en la empuñadura.
            if (id != "trueno_puno" && id != "polilla") { for (int i = 0; i < 3; i++) Box(root, gold, new Vector3(0, 0, -.06f + i * .024f), new Vector3(.026f, .007f, .007f)); Box(root, gold, new Vector3(0, 0, .013f), new Vector3(.028f, .036f, .008f)); }
            if (id == "polilla") for (int i = 0; i < 4; i++) Box(root, black, new Vector3(0, .002f, .06f + i * .022f), new Vector3(.0062f, .006f, .011f));
            if (id == "trueno_puno") for (int i = 0; i < 4; i++) { Box(root, gold, new Vector3(-.033f + i * .022f, .054f, .034f), new Vector3(.016f, .014f, .022f)); Box(root, steel, new Vector3(.053f, -.03f + i * .02f, -.012f), new Vector3(.008f, .008f, .008f)); }
            var t = new GameObject("punta").transform; t.SetParent(root, false); t.localPosition = tip; return t;
        }

        // ---------- Movimiento ----------
        static float Ease(float k) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(k));
        static float Bump(float k, float a, float b) => k < a || k > b ? 0 : Mathf.Sin((k - a) / (b - a) * Mathf.PI);

        /// draw y look: segundos desde que se sacó o se empezó a inspeccionar (negativo = no). Mueve piezas, arma y manos.
        public static void Pose(string id, Transform weapon, Vector3 pos, Quaternion rot, float draw, float look, Transform hands)
        {
            var root = weapon.Find("cuchillo"); if (!root) return;
            float d = draw >= 0 ? Mathf.Clamp01(draw / .55f) : 1, k = look >= 0 ? Mathf.Clamp01(look / 3.2f) : 0;
            float show = look >= 0 ? Ease(k / .14f) * (1 - Ease((k - .86f) / .14f)) : 0;
            Quaternion spin = Quaternion.identity; Vector3 pivot = Vector3.zero, lift = Vector3.zero; float a = 0, b = 0;
            switch (id)
            {
                case "prisma": a = b = 38 * (draw >= 0 ? Ease((d - .4f) / .6f) : 1); if (look >= 0) a = b = 38 + 95 * (Bump(k, .2f, .5f) + Bump(k, .55f, .82f)); spin = Quaternion.Euler(0, 0, 360 * Ease((k - .5f) / .3f) + (1 - Ease(d)) * 540); break;
                case "polilla":
                    // Las dos cachas giran sobre el eje, como una navaja de abanico.
                    if (draw >= 0 && d < 1) { a = 360 * Ease(d / .8f); b = -180 * Bump(d, .1f, .7f); }
                    if (look >= 0) { a = 360 * Ease((k - .12f) / .2f) + 360 * Ease((k - .55f) / .25f); b = -360 * Ease((k - .3f) / .25f) + 180 * Bump(k, .6f, .86f); spin = Quaternion.Euler(0, 0, 360 * Ease((k - .42f) / .14f)); }
                    break;
                case "carmesi":
                    spin = Quaternion.Euler(-720 * Ease(d) - 1080 * Ease((k - .42f) / .34f), 0, 360 * Bump(k, .14f, .36f));
                    lift = new Vector3(0, .17f * Bump(k, .42f, .76f), 0); break;
                case "medialuna":
                    // Gira alrededor del dedo metido en la anilla.
                    pivot = new Vector3(0, 0, -.095f); spin = Quaternion.Euler(-1080 * Ease(d) - 1440 * Ease((k - .2f) / .4f) + 360 * Ease((k - .66f) / .18f), 0, 0); break;
                default: spin = Quaternion.Euler(0, 0, 360 * Ease(d) + 360 * Ease((k - .35f) / .3f)); a = look >= 0 ? Time.time * 400 : 0; break;
            }
            var pa = root.Find("a"); var pb = root.Find("b");
            if (id == "prisma") { if (pa) pa.localRotation = Quaternion.Euler(a, 0, 0); if (pb) pb.localRotation = Quaternion.Euler(-b, 0, 0); }
            else if (id == "polilla") { if (pa) pa.localRotation = Quaternion.Euler(a, 0, 0); if (pb) pb.localRotation = Quaternion.Euler(b, 0, 0); }
            else if (pa) pa.localRotation = Quaternion.Euler(0, a, 0);
            float s = weapon.localScale.x;
            weapon.localRotation = rot * spin; weapon.localPosition = pos + rot * ((pivot - spin * pivot) * s + lift);
            if (!hands) return;
            // La mano sube hacia la vista para mirar el cuchillo, con un pequeño balanceo.
            float sway = Mathf.Sin(k * 9) * .5f;
            hands.localPosition += new Vector3(-.09f, .07f, -.02f) * show + new Vector3(0, -.12f * (1 - Ease(d * 1.6f)), 0);
            hands.localRotation *= Quaternion.Euler(-6 * show + 4 * sway * show, -14 * show, 16 * show + 10 * sway * show);
        }
    }
}