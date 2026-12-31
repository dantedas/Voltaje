using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Tela suelta: un tubo o un faldon por filas que arrastra al moverse, cuelga y ondea, y da un tiron con cada disparo.
    /// Cada fila es un punto con muelle; solo se mueven los vertices de unas pocas filas, asi que no pesa.
    public class Tela : MonoBehaviour
    {
        const int Rows = 7, Cols = 18; static readonly List<Tela> all = new List<Tela>(); static Vector3 view; static int viewF = -1;
        Mesh mesh; Vector3[] rest, now; float[] angle; Vector3 a, b; readonly Vector3[] x = new Vector3[Rows], v = new Vector3[Rows], o = new Vector3[Rows]; float loose, stiff, phase, flap; bool still = true; Renderer rend; public static int Live;

        /// from y to: centro de la primera y la ultima fila. r0, r1: medio ancho y medio fondo. a0..a1 grados: 0..360 cierra el tubo.
        public static Tela Add(Transform p, Material m, Vector3 from, Vector3 to, Vector2 r0, Vector2 r1, float loose, float stiff = 1, float a0 = 0, float a1 = 360, float square = .5f, float puff = 0)
        {
            var g = new GameObject("ropa"); g.layer = p.gameObject.layer; g.transform.SetParent(p, false); g.AddComponent<MeshFilter>(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; var t = g.AddComponent<Tela>(); t.Weave(from, to, r0, r1, a0, a1, square, puff); t.loose = loose; t.stiff = stiff; t.rend = r; var bl = new MaterialPropertyBlock(); bl.SetFloat("_Rest", 1); r.SetPropertyBlock(bl); t.phase = Random.value * 9; return t;
        }

        void Weave(Vector3 from, Vector3 to, Vector2 r0, Vector2 r1, float a0, float a1, float square, float puff)
        {
            a = from; b = to; int W = Cols + 1, n = Rows * W; rest = new Vector3[n * 2]; angle = new float[n]; var tri = new List<int>(); var col = new Color32[n * 2]; Vector3 ax = (to - from).normalized, X = Mathf.Abs(ax.x) > .9f ? Vector3.forward : Vector3.right, Z = Vector3.Cross(X, ax).normalized; if (Vector3.Dot(Z, Vector3.forward) < 0 && Mathf.Abs(ax.z) < .5f) Z = -Z;
            for (int i = 0; i < Rows; i++)
            {
                float t = i / (Rows - 1f); Vector2 r = Vector2.Lerp(r0, r1, t) * (1 + Mathf.Sin(t * Mathf.PI) * puff); Vector3 c = Vector3.Lerp(from, to, t);
                for (int j = 0; j <= Cols; j++)
                {
                    float q = Mathf.Lerp(a0, a1, j / (float)Cols) * Mathf.Deg2Rad, cs = Mathf.Cos(q), sn = Mathf.Sin(q), k = 1 / Mathf.Max(Mathf.Abs(cs), Mathf.Abs(sn)); k = Mathf.Lerp(1, k, square); int id = i * W + j; angle[id] = q;
                    rest[id] = c + X * (cs * k * r.x) + Z * (sn * k * r.y); rest[id + n] = c + X * (cs * k * (r.x - .006f)) + Z * (sn * k * (r.y - .006f)); col[id] = col[id + n] = new Color32(255, 255, 255, 255);
                    if (i == Rows - 1 || j == Cols) continue; int e = id + W; tri.AddRange(new[] { id, e, id + 1, id + 1, e, e + 1 }); tri.AddRange(new[] { id + n, id + 1 + n, e + n, id + 1 + n, e + 1 + n, e + n });
                }
            }
            // La cara de fuera tiene que mirar hacia fuera
            Vector3 nn = Vector3.Cross(rest[W] - rest[0], rest[1] - rest[0]); if (Vector3.Dot(nn, rest[0] - from) < 0) for (int i = 0; i < tri.Count; i += 3) { int s = tri[i]; tri[i] = tri[i + 1]; tri[i + 1] = s; }
            mesh = new Mesh { name = "tela" }; mesh.MarkDynamic(); mesh.vertices = rest; mesh.triangles = tri.ToArray(); mesh.colors32 = col; mesh.RecalculateNormals(); var l0 = new List<Vector3>(rest); mesh.SetUVs(1, l0); mesh.SetUVs(2, new List<Vector3>(mesh.normals)); Geo.Tan(mesh); var tg = new List<Vector3>(); foreach (var q in mesh.tangents) tg.Add(q); mesh.SetUVs(3, tg);
            var bd = mesh.bounds; bd.Expand(.5f); mesh.bounds = bd; now = (Vector3[])rest.Clone(); GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void OnEnable() { all.Add(this); still = true; }
        void OnDisable() => all.Remove(this);
        void OnDestroy() { if (mesh) Destroy(mesh); }
        /// Sacudida de un disparo o un golpe sobre quien lleva la ropa.
        public static void Kick(Transform who, Vector3 at, Vector3 push)
        {
            if (push.sqrMagnitude < .001f) return; Vector3 d = push.normalized; foreach (var t in all) if (t && t.transform.IsChildOf(who)) for (int i = 1; i < Rows; i++) { Vector3 w = t.transform.TransformPoint(Vector3.Lerp(t.a, t.b, i / (Rows - 1f))); float k = Mathf.Clamp01(1.25f - (w - at).magnitude * .8f); t.v[i] += (d * 3.4f + Vector3.up * .8f + Random.insideUnitSphere) * (.35f + k); }
        }

        void LateUpdate()
        {
            if (viewF != Time.frameCount) { viewF = Time.frameCount; Live = 0; if (PlayerRig.I && PlayerRig.I.cam) view = PlayerRig.I.cam.transform.position; }
            float dt = Mathf.Min(Time.deltaTime, .05f), far = (transform.position - view).sqrMagnitude, lim = Application.isMobilePlatform ? 18 : 38; if (dt <= 0) return;
            if (!rend.enabled || far > lim * lim && gameObject.layer == Lay.Fighter && transform.position.y > -300) { still = true; return; } Live++;
            Vector3 down = Vector3.down; if (still) { still = false; for (int i = 0; i < Rows; i++) { x[i] = transform.TransformPoint(Vector3.Lerp(a, b, i / (Rows - 1f))); v[i] = Vector3.zero; } }
            Vector3 top = transform.TransformPoint(a); if ((top - x[0]).sqrMagnitude > 4) { for (int i = 0; i < Rows; i++) { x[i] = transform.TransformPoint(Vector3.Lerp(a, b, i / (Rows - 1f))); v[i] = Vector3.zero; } } // teletransporte
            Vector3 run = (top - x[0]) / dt; float sp = Mathf.Min(run.magnitude, 14); x[0] = top; flap += dt * (3 + sp * 1.5f); int steps = Mathf.CeilToInt(dt / .009f); float h = dt / steps; Vector3 air = -run * .018f;
            for (int s = 0; s < steps; s++)
                for (int i = 1; i < Rows; i++)
                {
                    // Muelle hacia su sitio, mas flojo cuanto mas abajo, y tiron de la fila de arriba
                    float t = i / (Rows - 1f); Vector3 goal = transform.TransformPoint(Vector3.Lerp(a, b, t)), up = x[i - 1] + (goal - transform.TransformPoint(Vector3.Lerp(a, b, (i - 1) / (Rows - 1f)))); float k = Mathf.Lerp(900, 170, t) * stiff;
                    v[i] += ((goal - x[i]) * k + (up - x[i]) * 260 + air * (60 * t) + down * (1.5f * t)) * h; v[i] *= Mathf.Exp(-13 * h); x[i] += v[i] * h;
                }
            int W = Cols + 1, n = Rows * W; float wave = Mathf.Min(.02f, .0022f + sp * .0016f) * loose * 8;
            for (int i = 1; i < Rows; i++)
            {
                float t = i / (Rows - 1f); Vector3 goal = Vector3.Lerp(a, b, t), off = transform.InverseTransformPoint(x[i]) - goal; float max = loose * t; if (off.sqrMagnitude > max * max) { off = off.normalized * max; x[i] = transform.TransformPoint(goal + off); } o[i] = off;
                for (int j = 0; j <= Cols; j++) { int id = i * W + j; float rp = Mathf.Sin(angle[id] * 3 + t * 5 - flap + phase) * wave * t; Vector3 c = rest[id] - goal, add = off + c * (rp * 6); now[id] = rest[id] + add; now[id + n] = rest[id + n] + add; }
            }
            mesh.vertices = now; mesh.RecalculateNormals();
        }
    }
}