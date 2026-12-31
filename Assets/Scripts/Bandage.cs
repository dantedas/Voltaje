using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Modo Asesino: cada golpe hiere una parte del cuerpo. Duele, se cubre con la mano, hace cojear y se venda ahi mismo.
    public partial class Fighter
    {
        /// Partes: 0 pecho, 1 espalda, 2 brazo izquierdo, 3 brazo derecho, 4 pierna izquierda, 5 pierna derecha, 6 cabeza. De 7 a 10, el muñon de cada miembro.
        /// cuts: duele. sores: herida que se ve. wraps: vendada.
        [System.NonSerialized] public int cuts, sores, wraps; const int Whole = 127;
        public int Marks => cuts | sores << 7 | wraps << 14;
        /// Heridas y muñones sin vendar.
        public int Open => sores & ~wraps & Whole | (lost << 7) & ~wraps;
        public int LegCuts => (cuts >> 4 & 1) + (cuts >> 5 & 1);
        float LimpPace => LegCuts == 0 || Legs < 2 ? 1 : LegCuts == 1 ? .8f : .66f;
        [System.NonSerialized] public float dipBody;
        static readonly string[] PartName = { "EN EL PECHO", "EN LA ESPALDA", "EN EL BRAZO", "EN EL BRAZO", "EN LA PIERNA: COJEAS", "EN LA PIERNA: COJEAS", "EN LA CABEZA" };

        /// Elige donde entra el golpe. Solo lo decide quien manda en la partida.
        void Gash(WeaponDef d, float dm, Vector3 push)
        {
            if (Role != 2 || dm < 15 || d == null) return; bool back = push.sqrMagnitude > .1f && Vector3.Dot(new Vector3(push.x, 0, push.z).normalized, Quaternion.Euler(0, yaw, 0) * Vector3.forward) > .25f; int part;
            if (d.kind == Kind.Throw) part = back ? 1 : 0; else { float[] w = { back ? 0 : 3, back ? 3.4f : 0, 2, 2, 2.2f, 2.2f, .9f }; for (int i = 0; i < 4; i++) if ((lost >> i & 1) != 0) w[2 + i] = 0; float sum = 0; foreach (var x in w) sum += x; float r = Random.value * sum; part = 0; while (part < 6 && (r -= w[part]) > 0) part++; if (w[part] <= 0) part = back ? 1 : 0; }
            Cut(part);
        }
        public void Cut(int part) { int b = 1 << part; SetBody(lost, wounded, bleed, hp, Vector3.up, cuts | b | (sores | b) << 7 | (wraps & ~b) << 14); Net.SendBody(this, Vector3.up); }

        void SetMarks(int m)
        {
            int gone = 0; for (int i = 0; i < 4; i++) if ((lost >> i & 1) != 0) gone |= 1 << i + 2; int c = m & Whole & ~gone, s = m >> 7 & Whole & ~gone, w = m >> 14 & ~gone & (Whole | lost << 7); if (c == cuts && s == sores && w == wraps) return;
            int add = c & ~cuts; cuts = c; sores = s; wraps = w; if (add != 0 && isPlayer) for (int i = 0; i < 7; i++) if ((add >> i & 1) != 0) { Hud.I.Flash("HERIDA " + PartName[i]); break; } Dress();
        }

        // ---------- Medidas de cada parte ----------
        struct Limb3 { public Transform t; public Vector3 c, s; public int axis; } // axis: 0 hacia +Z, 1 hacia arriba
        Limb3 Of(int part)
        {
            if (part <= 1) { var b = Rig ? R6.BoxOf(1) : new Bounds(new Vector3(0, .28f, 0), new Vector3(.42f, .56f, .27f)); return new Limb3 { t = torso, c = b.center, s = b.size, axis = 1 }; }
            if (part <= 3) { var b = Rig ? R6.BoxOf(2) : new Bounds(new Vector3(0, 0, .12f), new Vector3(.17f, .17f, .24f)); return new Limb3 { t = Shown(part - 2), c = b.center, s = b.size, axis = 0 }; }
            if (part <= 5) { var b = Rig ? R6.BoxOf(4) : new Bounds(new Vector3(0, -.2f, 0), new Vector3(.2f, .38f, .2f)); return new Limb3 { t = Shown(part - 2), c = b.center, s = b.size, axis = 1 }; }
            var h = Rig ? R6.BoxOf(0) : new Bounds(new Vector3(0, .17f, 0), new Vector3(.31f, .36f, .31f)); return new Limb3 { t = head, c = h.center, s = h.size, axis = 1 };
        }
        /// Centro de la herida y hacia donde mira, en el mundo.
        public Vector3 Spot(int part, out Vector3 n)
        {
            if (part >= 7) { int i = part - 7; Transform q = Shown(i); if (i > 1) { n = -hips.up; return q.position; } Vector3 l = torso.InverseTransformPoint(q.position); float s = Mathf.Sign(l.x); n = torso.TransformDirection(s, 0, 0); return torso.TransformPoint(s * (Rig ? R6.Wide / 2 + .02f : .26f), l.y - (Rig ? .1f : 0), l.z + .05f); }
            var p = Of(part); Local(part, p, out var at, out var nn); n = p.t.TransformDirection(nn); return p.t.TransformPoint(at);
        }
        static void Local(int part, Limb3 p, out Vector3 at, out Vector3 n)
        {
            if (part == 0) { n = Vector3.forward; at = p.c + new Vector3(-p.s.x * .13f, p.s.y * .12f, p.s.z / 2); }
            else if (part == 1) { n = Vector3.back; at = p.c + new Vector3(-.06f, p.s.y * .1f, -p.s.z / 2); }
            else if (part <= 3) { n = Vector3.up; at = p.c + new Vector3(0, p.s.y / 2, p.s.z * .16f); }
            else if (part <= 5) { n = Vector3.forward; at = p.c + new Vector3(0, p.s.y * .24f, p.s.z / 2); }
            else { n = new Vector3(-.55f, 0, .84f); at = p.c + new Vector3(-p.s.x * .275f, p.s.y * .2f, p.s.z * .42f); }
        }

        // ---------- Lo que se ve ----------
        static Material Gauze(int i) => Anatomy.Rag(Pal.C(i % 3 == 0 ? 0xD8CDB4 : i % 3 == 1 ? 0xE6DCC6 : 0xC9BC9F), .08f); static Material Stain => Anatomy.Rag(Pal.C(0x5E0E0E), .3f); static Material Seep => Anatomy.Rag(Pal.C(0x8E3A2C), .16f);
        readonly List<GameObject> turns = new List<GameObject>(); int treat = -1;

        void Dress()
        {
            foreach (var t in new[] { torso, hips, head, armL, armR, hipL, hipR }) for (int k = t.childCount - 1; k >= 0; k--) { string n = t.GetChild(k).name; if (n == "llaga" || n == "vendaje") Destroy(t.GetChild(k).gameObject); }
            turns.Clear(); treat = -1; if (Mech) return; for (int i = 0; i < 7; i++) { if ((wraps >> i & 1) != 0) Wrap(i, null); else if ((sores >> i & 1) != 0) Slash(i); } if (isPlayer && PlayerRig.I) PlayerRig.I.Marks();
            Geo.SetLayer(body, Lay.Fighter); if (firstPerson) SetFirstPerson(true);
        }
        Transform Knot(Transform p, string n) { var o = new GameObject(n).transform; o.SetParent(p, false); return o; }

        /// Tres cortes abiertos con la ropa manchada alrededor.
        void Slash(int part) { var p = Of(part); Local(part, p, out var at, out var n); var o = Knot(p.t, "llaga"); o.localPosition = at + n * .012f; o.localRotation = Quaternion.LookRotation(n, part <= 3 && part > 1 ? Vector3.forward : Vector3.up); Slashes(o, part == 6 ? .62f : 1); }
        public static void Slashes(Transform o, float k)
        {
            if (Cfg.Gore == 0) return; Geo.Make("mancha", Geo.Sphere(), Stain, o, new Vector3(0, -.02f, -.006f) * k, new Vector3(0, 0, 14), new Vector3(.2f, .26f, .016f) * k, false); Geo.Make("mancha", Geo.Sphere(), Stain, o, new Vector3(.05f, -.12f, -.006f) * k, Vector3.zero, new Vector3(.035f, .17f, .014f) * k, false); Geo.Make("mancha", Geo.Sphere(), Stain, o, new Vector3(-.04f, -.13f, -.006f) * k, Vector3.zero, new Vector3(.025f, .12f, .014f) * k, false);
            for (int i = -1; i <= 1; i++) { var c = new GameObject("corte").transform; c.SetParent(o, false); c.localPosition = new Vector3(i * .05f, i * .014f, .003f) * k; c.localRotation = Quaternion.Euler(0, 0, 24); c.localScale = new Vector3(.55f, i == 0 ? 3.1f : 2.4f, 1) * k; Anatomy.Hole(c, .027f); }
        }

        /// Vueltas de gasa alrededor de la parte. Si se pasa la lista, las guarda para irlas enseñando.
        void Wrap(int part, List<GameObject> list)
        {
            var p = Of(part); Local(part, p, out var at, out var n); var o = Knot(p.t, "vendaje"); void A(GameObject g) { if (list != null) { g.SetActive(false); list.Add(g); } }
            if (part <= 1)
            {
                for (int i = 0; i < 5; i++) A(Geo.Make("gasa", Geo.Box(new Vector3(p.s.x + .034f + i % 2 * .007f, .085f, p.s.z + .036f + i % 2 * .007f), .02f), Gauze(i), o, new Vector3(p.c.x, at.y - .13f + i * .066f, p.c.z), new Vector3(i % 2 * 3 - 1.5f, 0, (i * 37 % 7 - 3) * 1.1f), Vector3.one));
                for (int s = -1; s <= 1; s += 2) A(Geo.Make("gasa", Geo.Box(new Vector3(.1f, p.s.y * .8f, .016f), .006f), Gauze(s + 3), o, p.c + new Vector3(-.13f, p.s.y * .16f, s * (p.s.z / 2 + .024f)), new Vector3(0, 0, -30), Vector3.one));
                A(Geo.Make("gasa", Geo.Box(new Vector3(.12f, .016f, p.s.z + .06f), .006f), Gauze(1), o, p.c + new Vector3(-.13f - p.s.y * .27f, p.s.y / 2 + .02f, 0), Vector3.zero, Vector3.one));
            }
            else if (part <= 5)
            {
                bool arm = part <= 3; for (int i = 0; i < 5; i++) { float w = i * .058f - .12f, g = .03f + i % 2 * .007f; A(Geo.Make("gasa", Geo.Box(arm ? new Vector3(p.s.x + g, p.s.y + g, .078f) : new Vector3(p.s.x + g, .078f, p.s.z + g), .02f), Gauze(i), o, arm ? new Vector3(p.c.x, p.c.y, at.z + w) : new Vector3(p.c.x, at.y + w, p.c.z), arm ? new Vector3((i * 37 % 7 - 3) * 1.5f, i % 2 * 5 - 2, 0) : new Vector3(i % 2 * 5 - 2, 0, (i * 37 % 7 - 3) * 1.5f), Vector3.one)); }
                Vector3 side = Vector3.right * (p.s.x / 2 + .022f) * (part % 2 == 0 ? -1 : 1); A(Geo.Make("cabo", Geo.Box(arm ? new Vector3(.007f, .035f, .13f) : new Vector3(.007f, .13f, .035f), .003f), Gauze(1), o, arm ? new Vector3(0, p.c.y - .05f, at.z + .15f) + side : new Vector3(0, at.y - .17f, p.c.z - .03f) + side, arm ? new Vector3(9, 6, 0) : new Vector3(9, 0, part % 2 == 0 ? -8 : 8), Vector3.one));
            }
            else
            {
                for (int i = 0; i < 4; i++) A(Geo.Make("gasa", Geo.Tube(), Gauze(i), o, new Vector3(p.c.x, at.y - .03f + i * .03f, p.c.z), new Vector3(90 + (i * 37 % 7 - 3) * 2.2f, i * 40, 0), new Vector3(p.s.x + .026f + i % 2 * .006f, p.s.z + .026f + i % 2 * .006f, .058f)));
                A(Geo.Make("cabo", Geo.Box(new Vector3(.034f, .12f, .007f), .003f), Gauze(1), o, new Vector3(-.05f, at.y - .06f, p.c.z - p.s.z / 2 - .02f), new Vector3(8, 0, 12), Vector3.one));
            }
            // La sangre cala la gasa justo encima de la herida
            if (Cfg.Gore == 0) return; float k = part == 6 ? .6f : 1; var q = Quaternion.LookRotation(n, part <= 3 && part > 1 ? Vector3.forward : Vector3.up).eulerAngles; Vector3 lift = n * (part == 6 ? .02f : .019f); Blot(o, at + lift, Quaternion.Euler(q), k, part, A);
        }

        static readonly Mesh[] blots = new Mesh[3];
        /// Mancha de sangre de borde roto, mas oscura hacia el centro.
        static void Blot(Transform o, Vector3 at, Quaternion q, float k, int seed, System.Action<GameObject> add, float dome = 1)
        {
            for (int j = 0; j < 3; j++)
            {
                if (!blots[j]) { const int N = 40; var v = new Vector3[N * 2 + 1]; var tr = new List<int>(); float Edge(float a) => 1 + .2f * Mathf.Sin(a * 3 + j * 2) + .12f * Mathf.Sin(a * 7 + j) + .09f * Mathf.Sin(a * 13 + j * 5) + (a > 4.3f && a < 5.1f ? .3f : 0); for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N; Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * Edge(a) * .5f; v[1 + i] = d * .6f + Vector3.forward * .4f; v[1 + N + i] = d; int n = (i + 1) % N; tr.AddRange(new[] { 0, 1 + n, 1 + i, 1 + i, 1 + n, 1 + N + i, 1 + n, 1 + N + n, 1 + N + i }); } v[0] = Vector3.forward * .5f; tr.Reverse(); blots[j] = new Mesh { name = "mancha", vertices = v }; blots[j].SetTriangles(tr, 0); blots[j].RecalculateNormals(); if (Vector3.Dot(blots[j].normals[0], Vector3.forward) < 0) { tr.Reverse(); blots[j].SetTriangles(tr, 0); blots[j].RecalculateNormals(); } blots[j].RecalculateBounds(); Geo.Tan(blots[j]); }
                var turn = q * Quaternion.Euler(0, 0, seed * 67 % 50 - 25 + j * 40 * (j == 1 ? 1 : -.4f)); Vector3 off = q * new Vector3(j == 1 ? .025f : j == 2 ? -.012f : 0, j == 1 ? -.03f : j == 2 ? .014f : 0, 0) * k; float w = j == 0 ? .19f : j == 1 ? .13f : .075f; add(Geo.Make("cala", blots[j], j == 0 ? Seep : j == 1 ? Anatomy.Rag(Pal.C(0x74201A), .22f) : Stain, o, at + off + q * Vector3.forward * (-.006f * dome + j * .0022f), turn.eulerAngles, new Vector3(w, w * 1.12f, .012f * dome) * k, false));
            }
        }

        /// Vueltas de gasa para el brazo que se ve en primera persona, a lo largo de +Z.
        public static void Coil(Transform o, Vector3 s, float at, Vector3 face, Vector3 n)
        {
            for (int i = 0; i < 6; i++) { float g = .024f + i % 2 * .006f; Geo.Make("gasa", Geo.Box(new Vector3(s.x + g, s.y + g, .075f), .018f), Gauze(i), o, new Vector3(0, 0, at - .14f + i * .056f), new Vector3((i * 37 % 7 - 3) * 1.6f, i % 2 * 5 - 2, 0), Vector3.one); } if (Cfg.Gore == 0) return; var q = Quaternion.LookRotation(n, Vector3.forward).eulerAngles; Blot(o, face + n * .013f, Quaternion.Euler(q), .85f, 2, g => { });
        }

        /// Muñon tapado: capucha de gasa, vueltas cruzadas y una tira que lo sujeta al hombro o a la cadera.
        void WrapStump(int i, List<GameObject> list = null)
        {
            bool arm = i < 2; Transform q = Shown(i), par = arm ? torso : hips; var o = Knot(par, list != null ? "vendaje" : "muñon"); Vector3 l = par.InverseTransformPoint(q.position); float s = Mathf.Sign(l.x); void A(GameObject g) { if (list != null) { g.SetActive(false); list.Add(g); } }
            if (arm)
            {
                Vector3 c = new Vector3(s * (Rig ? R6.Wide / 2 : .22f), l.y - (Rig ? .1f : 0), l.z); A(Geo.Make("gasa", Geo.Sphere(), Gauze(1), o, c, Vector3.zero, new Vector3(.33f, .37f, .36f))); for (int k = 0; k < 4; k++) A(Geo.Make("gasa", Geo.Sphere(), Gauze(k), o, c + new Vector3(s * .012f, 0, 0), new Vector3(k * 45 + 10, 0, 0), new Vector3(.345f, .385f, .085f)));
                var b = Of(0); for (int z = -1; z <= 1; z += 2) A(Geo.Make("gasa", Geo.Box(new Vector3(b.s.x * 1.02f, .09f, .015f), .005f), Gauze(z + 1), o, new Vector3(0, b.c.y + b.s.y * .16f, b.c.z + z * (b.s.z / 2 + .02f)), new Vector3(0, 0, s * 24), Vector3.one));
                if (Cfg.Gore > 0) Blot(o, c + new Vector3(s * .172f, -.02f, .01f), Quaternion.LookRotation(Vector3.right * s), 1, i, A, 2.6f);
            }
            else
            {
                Vector3 c = l + new Vector3(0, -.01f, 0); A(Geo.Make("gasa", Geo.Sphere(), Gauze(1), o, c, Vector3.zero, new Vector3(.37f, .31f, .37f))); for (int k = 0; k < 4; k++) A(Geo.Make("gasa", Geo.Sphere(), Gauze(k), o, c + new Vector3(0, -.01f, 0), new Vector3(0, k * 45 + 10, 0), new Vector3(.385f, .325f, .085f)));
                A(Geo.Make("gasa", Geo.Box(new Vector3((Rig ? R6.Wide : .42f) + .03f, .08f, (Rig ? R6.Deep : .27f) + .035f), .02f), Gauze(2), o, new Vector3(0, l.y + .05f, l.z), new Vector3(0, 0, s * 6), Vector3.one)); if (Cfg.Gore > 0) Blot(o, c + new Vector3(.01f, -.158f, .02f), Quaternion.LookRotation(Vector3.down, Vector3.forward), 1, i, A, 2.6f);
            }
        }

        // ---------- Vendarse: las vueltas van apareciendo ----------
        public int Treating => care == 1 ? treat : -1; int work;
        void Bind()
        {
            if (Mech || Role != 2 && !plain) return; if (care != 1) { if (turns.Count > 0) Dress(); return; }
            if (turns.Count == 0)
            {
                if (Open == 0) { treat = -1; return; } work = Open; for (int i = 0; i < 11; i++) if ((work >> i & 1) != 0) { int n = turns.Count; if (i < 7) Wrap(i, turns); else WrapStump(i - 7, turns); for (int k = n; k < turns.Count; k++) turns[k].name += "|" + i; } Geo.SetLayer(body, Lay.Fighter); if (firstPerson) SetFirstPerson(true);
            }
            int show = Mathf.CeilToInt(Mathf.Clamp01(careT / CareLen(1) * 1.08f) * turns.Count); for (int i = 0; i < turns.Count; i++) if (turns[i] && turns[i].activeSelf != i < show) turns[i].SetActive(i < show); var cur = turns[Mathf.Clamp(show, 0, turns.Count - 1)]; if (cur) { string nm = cur.name; treat = int.Parse(nm.Substring(nm.IndexOf('|') + 1)); }
        }

        /// Que herida se tapa ahora con la mano. -1: ninguna.
        public int Covering()
        {
            if (Role != 2 && !plain || !alive || stuckAxe || Arms == 0) return -1; if (care == 1) return treat; if (care > 0) return -1; for (int i = 0; i < 2; i++) if ((lost >> i & 1) != 0 && (wraps >> 7 + i & 1) == 0) return 7 + i;
            if ((cuts & 1) != 0) return 0; for (int i = 2; i < 4; i++) if ((cuts >> i & 1) != 0) return i; if ((cuts & 64) != 0) return 6; for (int i = 4; i < 6; i++) if ((cuts >> i & 1) != 0) return i; return (cuts & 2) != 0 ? 1 : -1;
        }
    }
}