using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Panel de vidrio: se rompe de un balazo o si lo atraviesas corriendo.
    public class Vidrio : MonoBehaviour
    {
        public static readonly List<Vidrio> All = new List<Vidrio>();
        public const float W = 2.6f, H = 2.3f;
        static Material mat;
        public int id; public bool broken; BoxCollider box; MeshRenderer pane;

        /// Coloca hasta cuatro paneles alrededor de la charca, donde no estorben.
        public static void Place(Transform parent, bool big)
        {
            All.Clear(); Physics.SyncTransforms(); float k = big ? 1.5f : 1;
            var spots = new (float x, float z, float yaw)[] { (-6.5f, 0, 90), (6.5f, 0, 90), (0, 6.5f, 0), (0, -6.5f, 0), (-4, 9, 0), (4, -9, 0), (-9, -4, 90), (9, 4, 90) };
            foreach (var s in spots)
            {
                if (All.Count >= 4) break;
                var at = new Vector3(s.x * k, 0, s.z * k); var q = Quaternion.Euler(0, s.yaw, 0);
                if (Physics.CheckBox(at + Vector3.up * 1.35f, new Vector3(W / 2 + .1f, H / 2 - .1f, .5f), q, Lay.WorldMask) || !Physics.Raycast(at + Vector3.up, Vector3.down, 1.2f, Lay.WorldMask)) continue;
                Make(parent, at, q);
            }
        }

        public static Vidrio Make(Transform parent, Vector3 at, Quaternion q)
        {
            if (!mat) mat = new Material(Resources.Load<Shader>("Vidrio"));
            var o = new GameObject("vidrio"); o.transform.SetParent(parent, false); o.transform.SetPositionAndRotation(at, q);
            var v = o.AddComponent<Vidrio>(); v.id = All.Count; All.Add(v);
            v.box = o.AddComponent<BoxCollider>(); v.box.center = new Vector3(0, H / 2, 0); v.box.size = new Vector3(W, H, .08f);
            v.pane = Geo.Make("hoja", Geo.Box(new Vector3(W, H, .04f), .005f), mat, o.transform, new Vector3(0, H / 2, 0), Vector3.zero, Vector3.one).GetComponent<MeshRenderer>();
            var metal = Mats.Solid(Pal.C(0x2A2F35), 1);
            for (int s = -1; s <= 1; s += 2) Geo.Make("marco", Geo.Box(new Vector3(.1f, H + .1f, .14f), .02f), metal, o.transform, new Vector3(s * (W / 2 + .05f), H / 2, 0), Vector3.zero, Vector3.one);
            return v;
        }

        void OnDestroy() => All.Remove(this);

        public void Mend() { broken = false; box.enabled = pane.enabled = true; }

        public void Break(Vector3 at, Vector3 push, bool tell = true)
        {
            if (broken) return; broken = true; box.enabled = pane.enabled = false;
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 6; x++)
                {
                    var p = transform.TransformPoint(new Vector3((x + .5f) / 6 * W - W / 2, (y + .5f) / 5 * H, 0));
                    var g = Geo.Make("esquirla", Geo.Box(new Vector3(Random.Range(.16f, .4f), Random.Range(.14f, .36f), .025f), .003f), mat, Game.I.transient, Vector3.zero, Vector3.zero, Vector3.one);
                    g.layer = 30; g.transform.SetPositionAndRotation(p, transform.rotation * Quaternion.Euler(0, 0, Random.Range(0, 360)));
                    g.AddComponent<BoxCollider>().size = new Vector3(.2f, .2f, .03f); var b = g.AddComponent<Rigidbody>(); b.mass = .1f;
                    b.linearVelocity = push * Random.Range(.3f, 1f) / (1 + Vector3.Distance(p, at)) + Random.insideUnitSphere * 1.5f; b.angularVelocity = Random.insideUnitSphere * 9;
                    Destroy(g, Random.Range(3f, 5f));
                }
            Sfx.At("crunch", at, 1); Sfx.At("bounce", at, 1);
            if (tell && Net.On) { int k = id; if (Net.Client) Net.Ask(Net.K.Glass, w => w.Write((byte)k)); else Net.TellAll(Net.K.Glass, w => w.Write((byte)k)); }
        }

        /// Una bala recorre este tramo: rompe los paneles que cruce.
        public static void Pierce(Vector3 from, Vector3 dir, float len)
        {
            foreach (var v in All)
            {
                if (v.broken) continue;
                Vector3 o = v.transform.InverseTransformPoint(from), d = v.transform.InverseTransformDirection(dir); if (Mathf.Abs(d.z) < 1e-4f) continue;
                float t = -o.z / d.z; if (t < 0 || t > len) continue; var p = o + d * t;
                if (Mathf.Abs(p.x) <= W / 2 && p.y >= 0 && p.y <= H) v.Break(from + dir * t, dir * 6);
            }
        }

        void Update()
        {
            if (broken || !Game.I) return;
            foreach (var f in Game.I.fighters)
            {
                if (!f || !f.alive) continue;
                Vector3 vel = f.motor.vel; vel.y = 0; if (vel.magnitude < 5) continue;
                Vector3 l = transform.InverseTransformPoint(f.transform.position), lv = transform.InverseTransformDirection(vel);
                if (Mathf.Abs(l.x) < W / 2 + .25f && l.y > -1.5f && l.y < H && Mathf.Abs(l.z) < .5f + Mathf.Abs(lv.z) * .08f && l.z * lv.z < 0) { Break(f.Chest, vel); return; }
            }
        }
    }
}