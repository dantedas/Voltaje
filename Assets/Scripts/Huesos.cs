using UnityEngine;

namespace Voltaje
{
    public static partial class Anatomy
    {
        /// Hueso largo: caña y dos cabezas redondas, a lo largo de z.
        public static void WholeBone(Transform t, float len, float r)
        {
            Geo.Make("hueso", Loft("cana", new[] { new Vector3(0, 0, -len / 2), new Vector3(0, 0, -len * .3f), Vector3.zero, new Vector3(0, 0, len * .3f), new Vector3(0, 0, len / 2) }, new[] { Vector2.one * r * 1.5f, Vector2.one * r, Vector2.one * r * .8f, Vector2.one * r, Vector2.one * r * 1.5f }, 10), Bone, t, Vector3.zero, Vector3.zero, Vector3.one);
            for (int e = -1; e <= 1; e += 2) for (int s = -1; s <= 1; s += 2) Geo.Make("hueso", Geo.Sphere(), Bone, t, new Vector3(s * r * .9f, 0, e * len / 2), Vector3.zero, Vector3.one * r * 2.4f);
        }
        public static void RibBone(Transform t, int i, int side) => Geo.Make("hueso", Rib(i, side, 0), Bone, t, Vector3.zero, Vector3.zero, Vector3.one * 1.35f);
        public static void SpineBone(Transform t, int n)
        {
            for (int i = 0; i < n; i++) { var p = new Vector3(0, (i - n / 2f) * .045f, 0); Geo.Make("hueso", Geo.Tube(), Bone, t, p, new Vector3(90, 0, 0), new Vector3(.06f, .06f, .03f)); Geo.Part(t, p, new Vector3(.11f, .014f, .022f), BoneC, .005f); Geo.Part(t, p - Vector3.forward * .035f, new Vector3(.018f, .016f, .05f), BoneC, .005f); }
        }
        public static void HipBone(Transform t)
        {
            for (int s = -1; s <= 1; s += 2) { Geo.Make("hueso", Loft("iliaco" + s, new[] { new Vector3(s * .02f, -.03f, -.05f), new Vector3(s * .1f, .03f, -.06f), new Vector3(s * .16f, .06f, 0), new Vector3(s * .11f, 0, .06f), new Vector3(s * .02f, -.05f, .07f) }, new[] { new Vector2(.02f, .02f), new Vector2(.014f, .05f), new Vector2(.014f, .055f), new Vector2(.014f, .03f), new Vector2(.016f, .016f) }, 10), Bone, t, Vector3.zero, Vector3.zero, Vector3.one); }
            Geo.Part(t, new Vector3(0, -.01f, -.055f), new Vector3(.06f, .09f, .03f), BoneC, .01f);
        }
        public static void Lung(Transform t, int s) => Blob(t, "pulmon" + s, Vector3.zero, new Vector3(.1f, .19f, .09f), Wet(Pal.C(0xC9787A)));
        public static void Stomach(Transform t) => Blob(t, "estomago", Vector3.zero, new Vector3(.15f, .11f, .09f), Wet(Pal.C(0xC98A6E)));
    }

    public partial class Gore
    {
        /// Lo que queda al reventar una parte del cuerpo: huesos reconocibles, organos y tripas.
        void Skeleton(string kind, Vector3 at, Vector3 dir)
        {
            if (cur == null || cur.parts.Count > (Mobile ? 40 : 90)) return;
            Rigidbody C(string n, Vector3 size, float k) { var b = Chunk(n, at + Random.insideUnitSphere * .12f, size, .35f, dir * k * .6f + Random.insideUnitSphere * k * .6f + Vector3.up * 2); b.transform.localScale = Vector3.one * 1.5f; return b; }
            if (kind == "pecho")
            {
                Anatomy.SpineBone(C("columna", new Vector3(.1f, .3f, .08f), 1.5f).transform, 7);
                for (int i = 0; i < (Mobile ? 4 : 8); i++) Anatomy.RibBone(C("costilla", new Vector3(.16f, .04f, .1f), 3).transform, 2 + i % 5, i % 2 * 2 - 1);
                for (int s = -1; s <= 1; s += 2) Anatomy.Lung(C("pulmon", new Vector3(.09f, .16f, .08f), 2.5f).transform, s);
                Anatomy.Stomach(C("estomago", new Vector3(.12f, .09f, .08f), 2).transform); Anatomy.Liver(C("higado", new Vector3(.15f, .08f, .1f), 2).transform);
                var g = C("intestino", Vector3.one * .08f, 2); Guts(g, Vector3.zero, Mobile ? 16 : 30, baseVel + dir * 2);
            }
            else if (kind == "pelvis") { Anatomy.HipBone(C("cadera", new Vector3(.3f, .1f, .14f), 1.5f).transform); Anatomy.SpineBone(C("columna", new Vector3(.1f, .2f, .08f), 2).transform, 4); var g = C("intestino", Vector3.one * .08f, 2); Guts(g, Vector3.zero, Mobile ? 18 : 34, baseVel + dir * 2); if (!Mobile) Guts(g, Vector3.zero, 22, baseVel - dir); }
            else if (kind == "miembro") { Anatomy.WholeBone(C("femur", new Vector3(.07f, .07f, .3f), 2.5f).transform, .27f, .022f); for (int s = -1; s <= 1; s += 2) Anatomy.WholeBone(C("tibia", new Vector3(.05f, .05f, .24f), 3).transform, .22f, .013f); }
            Paint();
        }
    }
}