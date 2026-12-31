using UnityEngine;

namespace Voltaje
{
    public static class Piscina
    {
        public const float Surface = 1.85f, Wall = .45f;

        /// Levanta una piscina honda en el primer hueco libre del mapa.
        public static void Place(Transform parent, bool big)
        {
            Physics.SyncTransforms();
            foreach (float inner in new[] { 7f, 5f, 4f })
            for (int r = 6; r <= (big ? 34 : 22); r += 2)
                for (int a = 0; a < 16; a++)
                {
                    float half = inner / 2 + Wall; var at = Quaternion.Euler(0, a * 22.5f + 11, 0) * Vector3.forward * r;
                    if (Physics.CheckBox(at + Vector3.up * 1.6f, new Vector3(half + .6f, 1.45f, half + .6f), Quaternion.identity, Lay.WorldMask)) continue;
                    bool floor = true;
                    for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2) floor &= Physics.Raycast(at + new Vector3(x * half, .6f, z * half), Vector3.down, out var h, 1, Lay.WorldMask) && Mathf.Abs(h.point.y) < .25f;
                    if (floor && Clear(at, half + 3)) { Make(parent, at, inner); return; }
                }
        }

        /// Sin tapar apariciones, escaleras ni plataformas.
        static bool Clear(Vector3 at, float reach)
        {
            bool Far(Vector3 q) => Mathf.Abs(q.x - at.x) > reach || Mathf.Abs(q.z - at.z) > reach;
            var a = Arena.I;
            foreach (var q in a.spots) if (!Far(q)) return false;
            foreach (var q in a.ladders) if (!Far(q.p)) return false;
            foreach (var q in a.pads) if (!Far(q.pos)) return false;
            return true;
        }

        static void Make(Transform parent, Vector3 at, float Inner)
        {
            var tile = Mats.Solid(Pal.C(0x6FB7C9), 1); var rim = Mats.Solid(Pal.C(0xE8E2D0), 1);
            void Block(Vector3 c, Vector3 s, Material m)
            {
                var o = Geo.Make("piscina", Geo.Box(s, .05f), m, parent, at + c, Vector3.zero, Vector3.one); o.AddComponent<BoxCollider>().size = s;
            }
            float e = Inner / 2 + Wall / 2;
            for (int i = -1; i <= 1; i += 2)
            {
                Block(new Vector3(i * e, 1, 0), new Vector3(Wall, 2, Inner + Wall * 2), tile); Block(new Vector3(0, 1, i * e), new Vector3(Inner, 2, Wall), tile);
                Block(new Vector3(i * e, 2.04f, 0), new Vector3(Wall + .1f, .08f, Inner + Wall * 2 + .1f), rim); Block(new Vector3(0, 2.04f, i * e), new Vector3(Inner, .08f, Wall + .1f), rim);
            }
            Block(new Vector3(0, .45f, -e - .7f), new Vector3(2.4f, .9f, .9f), rim);
            Agua.Make(parent, at + Vector3.up * Surface, Inner, Inner, Surface);
        }
    }
}