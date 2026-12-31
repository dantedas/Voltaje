using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Ragdoll, desmembramiento, huesos, organos, tripas y sangre persistente. Todo generado por codigo.
    public partial class Gore : MonoBehaviour
    {
        public static Gore I;
        public const int Layer = 2; // no estorba a balas ni a luchadores
        static readonly Color Blood = Pal.C(0x8C0A12), Dark = Pal.C(0x5A060C), Flesh = Pal.C(0xB02A2E), Bone = Pal.C(0xF0E4C9),
            Gut = Pal.C(0xD98A83), Lung = Pal.C(0xCF6F74), Liver = Pal.C(0x6B1F1C), Brain = Pal.C(0xDFA0A0), Ink = Pal.C(0x25323D);

        // Adaptado del gore de Carnada (el juego de monos del mismo autor).
        class Squirt { public Transform t; public Vector3 local, dir; public float left, next; public float force; }
        class Rope { public Vector3[] p, q; public Rigidbody a, b; public Vector3 local, localB; public Mesh mesh; public Vector3[] v, n; public Vector4[] tan; public float seg, rad, drip, smear, still, age; public int wrap; public bool asleep; }
        class Corpse { public GameObject root; public List<Rope> ropes = new List<Rope>(); public List<Rigidbody> parts = new List<Rigidbody>(); public Rigidbody chest; public float age; public bool pooled, r6; public Transform hips; }
        class Run { public int slot; public Vector3 p, n; public float len, goal, w, speed; }
        class Puddle { public Transform t; public float size, age; }

        readonly List<Squirt> squirts = new List<Squirt>();
        readonly List<Corpse> corpses = new List<Corpse>();
        readonly List<Run> runs = new List<Run>();
        readonly List<Puddle> puddles = new List<Puddle>();
        readonly List<ParticleCollisionEvent> events = new List<ParticleCollisionEvent>();
        ParticleSystem ps; Mesh stains; Vector3[] sv, sn; Vector4[] st; Vector2[] su; int next, used; bool dirty;
        Material poolMat; PhysicsMaterial phys;
        float splatCool;

        static bool Mobile => Application.isMobilePlatform;
        static int MaxStains => Mobile ? 900 : 5000;
        static int MaxCorpses => Mobile ? 3 : 7;
        public Rigidbody ChestOf() => corpses.Count > 0 ? corpses[corpses.Count - 1].chest : null;
        public int CorpseCount => corpses.Count;
        public int DecalCount => used;

        static Material Tex(string shader, string tex) => new Material(Resources.Load<Shader>(shader)) { mainTexture = Resources.Load<Texture2D>("Gore/" + tex) };

        void Awake()
        {
            I = this;
            Physics.IgnoreLayerCollision(Layer, Lay.Fighter);
            phys = new PhysicsMaterial { dynamicFriction = .55f, staticFriction = .6f, bounciness = .05f };
            poolMat = Tex("Mancha", "hd_charco"); poolMat.color = Pal.C(0x5E0609);
            var sm = Tex("Mancha", "hd_salpicaduras"); sm.color = Pal.C(0x5E0609);

            int m4 = MaxStains * 4; sv = new Vector3[m4]; sn = new Vector3[m4]; st = new Vector4[m4]; su = new Vector2[m4]; var t = new int[MaxStains * 6];
            for (int i = 0; i < MaxStains; i++) { int q = i * 4, z = i * 6; t[z] = q; t[z + 1] = q + 2; t[z + 2] = q + 1; t[z + 3] = q + 1; t[z + 4] = q + 2; t[z + 5] = q + 3; }
            stains = new Mesh { name = "manchas" }; stains.MarkDynamic(); if (m4 > 65000) stains.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            stains.vertices = sv; stains.normals = sn; stains.tangents = st; stains.uv = su; stains.triangles = t; stains.bounds = new Bounds(Vector3.zero, Vector3.one * 400);
            var o = new GameObject("manchas"); o.transform.SetParent(transform, false); o.AddComponent<MeshFilter>().sharedMesh = stains;
            var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = sm; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            ps = gameObject.AddComponent<ParticleSystem>(); ps.Stop();
            var m = ps.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = Mobile ? 1500 : 9000; m.gravityModifier = 1.5f; m.startLifetime = 2.2f;
            var e = ps.emission; e.enabled = false; var s = ps.shape; s.enabled = false;
            var c = ps.collision; c.enabled = true; c.type = ParticleSystemCollisionType.World; c.mode = ParticleSystemCollisionMode.Collision3D; c.collidesWith = Lay.WorldMask; c.lifetimeLoss = 1; c.sendCollisionMessages = true; c.radiusScale = .3f; c.quality = Mobile ? ParticleSystemCollisionQuality.Medium : ParticleSystemCollisionQuality.High;
            var pr = GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = Tex("Gota", "hd_gotas"); pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = .03f; pr.lengthScale = 1.35f; pr.maxParticleSize = .05f;
            var sh = ps.textureSheetAnimation; sh.enabled = true; sh.numTilesX = sh.numTilesY = 2; sh.animation = ParticleSystemAnimationType.WholeSheet; sh.frameOverTime = new ParticleSystem.MinMaxCurve(0); sh.startFrame = new ParticleSystem.MinMaxCurve(0, .999f);
        }

        void OnParticleCollision(GameObject o)
        {
            int k = ps.GetCollisionEvents(o, events);
            for (int i = 0; i < k; i++) if (Random.value < .4f) { float r = Random.value; Stain(events[i].intersection, events[i].normal, Mathf.Lerp(.1f, Cfg.Gore == 2 ? .95f : .6f, r * r), events[i].velocity); }
        }

        // ---------------- Sangre ----------------

        public void Spray(Vector3 at, Vector3 dir, int count, float force, float spread = .5f)
        {
            if (Cfg.Gore == 0) return;
            float size = Mathf.Clamp(Vector3.Distance(PlayerRig.I.transform.position, at) / 3.2f, .32f, 1);
            count = Mathf.Max(1, Mathf.RoundToInt(count * (Cfg.Gore == 1 ? .7f : Mobile ? 1.4f : 3.4f))); dir.Normalize();
            for (int i = 0; i < count; i++)
            {
                float r = Random.value;
                Vector3 vel = (dir * Random.Range(.3f, 1.1f) + Random.insideUnitSphere * spread) * force + Vector3.up * Random.value * 1.5f;
                ps.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * .06f, velocity = vel, startSize = Mathf.Lerp(.022f, .14f, r * r * r) * size, startLifetime = 2.2f, startColor = Color.Lerp(Color.white, new Color(.6f, .6f, .6f), Random.value) }, 1);
            }
        }

        /// Una gota que cae.
        public void Drip(Vector3 at, float size = 1)
        {
            if (Cfg.Gore == 0) return;
            ps.Emit(new ParticleSystem.EmitParams { position = at, velocity = Vector3.down * .3f + Random.insideUnitSphere * .15f, startSize = Random.Range(.03f, .06f) * size, startLifetime = 2.5f, startColor = Color.white }, 1);
        }

        public void Hit(Vector3 at, Vector3 dir, bool head)
        {
            if (dir.sqrMagnitude < .01f) dir = Random.onUnitSphere;
            Spray(at, dir, head ? 26 : 14, 7);
            Spray(at, -dir, head ? 10 : 5, 3);
            if (Physics.Raycast(at, dir.normalized + Vector3.down * .15f, out var h, 4.5f, Lay.WorldMask)) for (int i = 0; i < 3; i++) Stain(h.point + Vector3.ProjectOnPlane(Random.insideUnitSphere * .4f, h.normal), h.normal, Random.Range(.4f, 1.2f) * (head ? 1.4f : 1), dir * 4);
        }

        int Put(int i, Vector3 p, Vector3 nn, Vector3 x, Vector3 y, int cell)
        {
            i *= 4; Vector2 c = new Vector2(cell % 2, cell / 2) * .5f; Vector4 t = -x.normalized; t.w = 1;
            su[i] = c; su[i + 1] = c + Vector2.right * .5f; su[i + 2] = c + Vector2.up * .5f; su[i + 3] = c + Vector2.one * .5f;
            sv[i] = p + x - y; sv[i + 1] = p - x - y; sv[i + 2] = p + x + y; sv[i + 3] = p - x + y;
            for (int k = 0; k < 4; k++) { sn[i + k] = nn; st[i + k] = t; }
            dirty = true; return i / 4;
        }

        int Slot() { int i = next; next = (next + 1) % MaxStains; used = Mathf.Min(MaxStains, used + 1); for (int k = runs.Count - 1; k >= 0; k--) if (runs[k].slot == i) runs.RemoveAt(k); return i; }

        /// along: hacia donde iba la sangre; si llega de lado, la mancha se estira. En paredes, escurre.
        public void Stain(Vector3 p, Vector3 nn, float s, Vector3 along = default)
        {
            if (Cfg.Gore == 0) return;
            if (nn.y > .7f) Agua.Bleed(p, .5f, s * .45f);
            Vector3 q0 = Vector3.ProjectOnPlane(Random.onUnitSphere, nn).normalized, y = Vector3.Cross(nn, q0);
            // Que no asome fuera del borde.
            if (s > .25f) for (int i = 0; i < 4; i++)
            {
                bool ok = true;
                for (int k = 0; k < 4 && ok; k++) ok = Physics.Raycast(p + (q0 * (k % 2 == 0 ? 1 : -1) + y * (k < 2 ? 1 : -1)) * s * .3f + nn * .1f, -nn, .16f, Lay.WorldMask);
                if (ok) break;
                s *= .6f; if (i == 3) return;
            }
            Vector3 x = q0 * s / 2; y *= s / 2 * Random.Range(.7f, 1.2f);
            int cell = s < .3f ? (Random.value < .6f ? 2 : 0) : Random.Range(0, 3); var side = Vector3.ProjectOnPlane(along, nn);
            if (side.magnitude > 2.2f && Mathf.Abs(Vector3.Dot(along, nn)) < side.magnitude * 1.4f) { cell = 3; x = -side.normalized * s * .75f; y = Vector3.Cross(nn, x).normalized * s * .5f; }
            int id = Slot(); Put(id, p + nn * (.008f + id % 20 * .0006f), nn, x, y, cell);
            if (Mathf.Abs(nn.y) < .4f && s > .3f && runs.Count < (Mobile ? 25 : 120)) for (int i = 0; i < (s > .7f ? 3 : 1); i++)
                runs.Add(new Run { slot = Slot(), p = p + Vector3.ProjectOnPlane(q0, Vector3.up) * Random.Range(-.3f, .3f) * s, n = nn, goal = Random.Range(.35f, 1.3f) * (.6f + s), w = Random.Range(.05f, .11f), speed = Random.Range(.12f, .45f) });
        }

        public void Pool(Vector3 at, float size)
        {
            if (Cfg.Gore == 0 || !Physics.Raycast(at + Vector3.up * .3f, Vector3.down, out var h, 12, Lay.WorldMask) || h.normal.y < .7f) return;
            for (int i = 0; i < 4; i++) { bool ok = true; for (int k = 0; k < 4 && ok; k++) ok = Physics.Raycast(h.point + Quaternion.Euler(0, k * 90, 0) * Vector3.forward * size * .4f + Vector3.up * .1f, Vector3.down, .25f, Lay.WorldMask); if (ok) break; size *= .65f; }
            var o = new GameObject("charco"); o.transform.SetParent(transform, false); o.transform.position = h.point + h.normal * Random.Range(.02f, .03f);
            o.transform.rotation = Quaternion.LookRotation(-h.normal) * Quaternion.Euler(0, 0, Random.value * 360); o.transform.localScale = Vector3.one * .2f;
            o.AddComponent<MeshFilter>().sharedMesh = QuadMesh(); var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = poolMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            puddles.Add(new Puddle { t = o.transform, size = size });
            while (puddles.Count > (Mobile ? 14 : 60)) { Destroy(puddles[0].t.gameObject); puddles.RemoveAt(0); }
        }

        static Mesh quad;
        static Mesh QuadMesh()
        {
            if (quad) return quad;
            quad = new Mesh { vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
            quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }; quad.tangents = new[] { new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1) };
            return quad;
        }

        void Update()
        {
            float dt = Time.deltaTime; splatCool -= dt;
            if (dt <= 0) return;
            for (int i = squirts.Count - 1; i >= 0; i--)
            {
                var s = squirts[i]; s.left -= dt; s.next -= dt;
                if (!s.t || s.left <= 0) { squirts.RemoveAt(i); continue; }
                if (s.next > 0) continue;
                s.next = .045f;
                float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(s.left * 5)), 2); // late como un corazon
                if (beat > .15f) Spray(s.t.TransformPoint(s.local), s.t.TransformDirection(s.dir), beat > .6f ? 2 : 1, s.force * beat * Mathf.Clamp01(s.left), .16f);
                else Drip(s.t.TransformPoint(s.local));
            }
            for (int i = runs.Count - 1; i >= 0; i--)
            {
                var r = runs[i]; float k = r.len / r.goal; r.len += r.speed * (1.05f - k) * (.4f + Mathf.PerlinNoise(r.p.x * 9, Time.time * 1.5f)) * dt;
                Vector3 down = Vector3.ProjectOnPlane(Vector3.down, r.n).normalized;
                bool end = !Physics.Raycast(r.p + down * r.len + r.n * .1f, -r.n, .16f, Lay.WorldMask);
                Put(r.slot, r.p + down * r.len * .5f + r.n * (.009f + r.slot % 20 * .0006f), r.n, down * (r.len * .62f + .02f), Vector3.Cross(r.n, down) * r.w, 3);
                if (Random.value < dt * .5f) Drip(r.p + down * r.len + r.n * .04f, .7f);
                if (end || k > .97f) runs.RemoveAt(i);
            }
            foreach (var q in puddles) if (q.age < 1) { q.age = Mathf.Min(1, q.age + dt / 7); q.t.localScale = Vector3.one * Mathf.Lerp(.3f, q.size, 1 - Mathf.Pow(1 - q.age, 3)); }
            foreach (var c in corpses)
            {
                c.age += dt;
                if (!c.pooled && c.age > .8f && c.chest && c.chest.linearVelocity.magnitude < 1.5f) { c.pooled = true; Pool(c.chest.worldCenterOfMass, Random.Range(2.2f, 3.2f)); if (c.parts[0]) Pool(c.parts[0].worldCenterOfMass, Random.Range(1.4f, 2.2f)); }
                foreach (var r in c.ropes) Tube(r, dt);
            }
        }

        void LateUpdate() { if (!dirty) return; dirty = false; stains.vertices = sv; stains.normals = sn; stains.tangents = st; stains.uv = su; }

        /// Remate: salpica paredes, suelo y techo alrededor.
        void Carnage(Vector3 p, Vector3 dir, int rays)
        {
            for (int i = 0; i < rays; i++)
            {
                var d = (Random.onUnitSphere + dir * .6f).normalized; if (!Physics.Raycast(p, d, out var h, 6.5f, Lay.WorldMask)) continue;
                float far = 1 - h.distance / 8; for (int k = 0; k < 3; k++) Stain(h.point + Vector3.ProjectOnPlane(Random.insideUnitSphere * .5f, h.normal), h.normal, Random.Range(.4f, 1.8f) * far, d * 4);
            }
            float near = Vector3.Distance(p, PlayerRig.I.transform.position); if (near < 5) Hud.I.Splash(Mathf.RoundToInt(Mathf.Lerp(9, 2, near / 5)));
        }

        /// Trozo suelto: gotea, se aplasta al caer y deja rastro al resbalar.
        class Wetness : MonoBehaviour
        {
            public bool soft; float t, drip, smear, press; int hits; Vector3 axis; Rigidbody b;
            void Start() => b = GetComponent<Rigidbody>();
            void Update()
            {
                t += Time.deltaTime;
                if (soft && press > .001f) { press *= Mathf.Exp(-5 * Time.deltaTime); float q = press * Mathf.Cos(t * 26); transform.localScale = Vector3.one * (1 + q * .4f) - axis * q * 1.3f; }
                if (t < 6 && (drip -= Time.deltaTime) < 0 && b) { drip = Mathf.Lerp(.07f, .4f, t / 6); Gore.I.Drip(b.worldCenterOfMass + Random.insideUnitSphere * .06f); }
                if (transform.position.y < -20) Destroy(gameObject);
            }
            void OnCollisionStay(Collision c)
            {
                if (t > 20 || (smear -= Time.fixedDeltaTime) > 0 || !b || b.linearVelocity.sqrMagnitude < .5f || c.gameObject.layer != Lay.World) return;
                smear = .08f; var k = c.GetContact(0); Gore.I.Stain(k.point, k.normal, Random.Range(.16f, .38f), b.linearVelocity * 3);
            }
            void OnCollisionEnter(Collision c)
            {
                var k = c.GetContact(0); float hard = c.relativeVelocity.magnitude;
                if (soft && hard > 1) { var a = transform.InverseTransformDirection(k.normal); a = new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z)); axis = a / (a.x + a.y + a.z); press = Mathf.Min(.4f, hard * .05f); }
                if (hard < 3 || hits++ > 4 || c.gameObject.layer != Lay.World) return;
                Gore.I.Stain(k.point, k.normal, Random.Range(.5f, 1.1f));
                if (Gore.I.splatCool <= 0) { Gore.I.splatCool = .07f; Sfx.At("splat", k.point, .3f); }
            }
        }
        // ---------------- Muerte ----------------

        /// Cuerpos fuera al empezar ronda; la sangre se queda hasta que acaba la partida.
        public void ClearBodies()
        {
            foreach (var c in corpses) if (c.root) Destroy(c.root);
            corpses.Clear(); squirts.Clear(); ps.Clear();
        }

        public void ClearAll() { ClearBodies(); runs.Clear(); foreach (var q in puddles) Destroy(q.t.gameObject); puddles.Clear(); System.Array.Clear(sv, 0, sv.Length); used = next = 0; dirty = true; }

        public void Blast(Vector3 p, float r, float force)
        {
            foreach (var c in corpses) foreach (var b in c.parts) if (b) b.AddExplosionForce(force, p, r * 1.3f, .4f, ForceMode.VelocityChange);
            if (force > 10) return; // la onda del Resorte empuja, no rompe
            foreach (var c in corpses.ToArray()) foreach (var b in c.parts.ToArray()) if (b && (b.worldCenterOfMass - p).magnitude < r * .6f) Hurt(b.GetComponent<Piece>(), 90, (b.worldCenterOfMass - p).normalized);
        }

        /// Trozo de cadaver que se puede seguir rompiendo a tiros.
        class Piece : MonoBehaviour { public Corpse body; public string kind; public float hp; public Vector3 along; public bool open; public Color suit, tint; public Vector3 last; public bool broken; }

        Piece Tag(Rigidbody b, string kind, float hp, Vector3 along, Color suit)
        {
            var q = b.gameObject.AddComponent<Piece>(); q.body = cur; q.kind = kind; q.hp = hp; q.along = along; q.suit = suit; return q;
        }

        static MaterialPropertyBlock soakBlock;
        /// Empapa de sangre todo lo que lleva puesto.
        public static void Soak(GameObject o, float k)
        {
            if (soakBlock == null) soakBlock = new MaterialPropertyBlock(); soakBlock.Clear(); soakBlock.SetFloat("_Soak", Cfg.Gore == 0 ? 0 : k);
            foreach (var r in o.GetComponentsInChildren<MeshRenderer>()) if (r.name != "tripas") r.SetPropertyBlock(soakBlock);
        }

        /// Bala o golpe contra los cadaveres. Devuelve el punto de impacto.
        public bool Shoot(Vector3 o, Vector3 dir, float dist, float dmg)
        {
            if (Cfg.Gore == 0 || !Physics.Raycast(o, dir, out var h, dist, 1 << Layer) || !h.rigidbody) return false;
            h.rigidbody.AddForceAtPosition(dir * Mathf.Clamp(dmg * .12f, 1, 7), h.point, ForceMode.VelocityChange);
            Spray(h.point, -dir + Vector3.up * .4f, 5, 4, .8f); Spray(h.point, dir, 6, 6);
            Wound(h.collider.transform, h.point, h.normal);
            var pc = h.collider.GetComponent<Piece>(); if (pc) pc.last = h.point;
            Hurt(pc, dmg, dir);
            return true;
        }

        void Wound(Transform t, Vector3 at, Vector3 nn)
        {
            if (t.childCount > 45) return;
            var w = new GameObject("herida"); w.transform.SetParent(t, false); w.transform.position = at - nn * .012f; Anatomy.Hole(w.transform, Random.Range(.022f, .04f)); Geo.SetLayer(w.transform, Layer);
            w.transform.rotation = Quaternion.LookRotation(nn); w.layer = t.gameObject.layer;
        }

        /// Herida abierta en el cuerpo de alguien vivo, en la parte por donde paso la bala.
        public void WoundLiving(Fighter f, Vector3 at, Vector3 dir)
        {
            if (Cfg.Gore == 0) return;
            Transform best = Nearest(f, at, dir, out _); if (!best || best.childCount > 16) return;
            Vector3 c = Center(f, best), d = dir.sqrMagnitude > .01f ? dir.normalized : -best.forward;
            Vector3 p = at + d * Vector3.Dot(c - at, d);           // la bala a la altura de esa parte
            p = c + Vector3.ClampMagnitude(p - c, .09f) - d * (f.Rig ? best == f.TorsoT ? .18f : best == f.HeadT ? .212f : .172f : best == f.TorsoT ? .16f : best == f.HeadT ? .17f : .09f);
            var w = new GameObject("herida").transform; w.SetParent(best, false); w.position = p; w.rotation = Quaternion.LookRotation(-d);
            Anatomy.Hole(w, .034f);
            Geo.SetLayer(w, Lay.Fighter);
        }

        static Vector3 Center(Fighter f, Transform t) => t == f.TorsoT ? t.TransformPoint(0, .28f, 0) : t == f.HeadT ? t.TransformPoint(0, .17f, 0) : t == f.LegsT[0] || t == f.LegsT[1] ? t.TransformPoint(0, -.4f, 0) : t.TransformPoint(0, -.05f, .2f);

        /// Parte mas cercana a la trayectoria. low indica antebrazo o espinilla.
        static Transform Nearest(Fighter f, Vector3 at, Vector3 dir, out int low)
        {
            Transform best = null; float bd = 9; int l = 0; Vector3 d = dir.sqrMagnitude > .01f ? dir.normalized : Vector3.forward;
            void Try(Transform t, Vector3 c, float r, int lo) { if (!t.gameObject.activeSelf) return; Vector3 k = c - at; k -= d * Vector3.Dot(k, d); float m = k.magnitude - r - (f.Rig ? .06f : 0); if (m < bd) { bd = m; best = t; l = lo; } }
            Try(f.TorsoT, f.TorsoT.TransformPoint(0, .28f, 0), .2f, 0); Try(f.HeadT, f.HeadT.TransformPoint(0, .19f, 0), .16f, 0);
            for (int i = 0; i < 2; i++) { Try(f.ArmsT[i], f.ArmsT[i].TransformPoint(0, 0, .12f), .09f, 0); Try(f.ArmsT[i], f.ElbowsT[i].TransformPoint(0, 0, .08f), .07f, 1); Try(f.ArmsT[i], f.WristsT[i].TransformPoint(0, 0, .06f), .07f, 2); }
            for (int i = 0; i < 2; i++) { Try(f.LegsT[i], f.LegsT[i].TransformPoint(0, -.18f, 0), .1f, 0); Try(f.LegsT[i], f.KneesT[i].TransformPoint(0, -.15f, 0), .09f, 1); Try(f.LegsT[i], f.AnklesT[i].TransformPoint(0, -.03f, .05f), .1f, 2); }
            low = l; return best;
        }

        void Hurt(Piece q, float dmg, Vector3 dir)
        {
            if (!q || q.broken || Cfg.Gore < 2) return;
            q.hp -= dmg; if (q.hp > 0) return;
            var b = q.GetComponent<Rigidbody>(); cur = q.body; baseVel = b.linearVelocity * .5f;
            var j = q.GetComponent<CharacterJoint>(); Vector3 at = b.worldCenterOfMass;
            Sfx.At("crunch", at, .7f);
            if (q.kind == "miembro" && j)
            {
                // Primer golpe fuerte: se arranca. El siguiente lo hace pedazos.
                q.hp = 35; Tear(b, j.connectedBody, q.along); DestroyImmediate(j);
                b.linearVelocity += dir * 4 + Vector3.up * 3; b.angularVelocity = Random.insideUnitSphere * 14;
                Paint(); return;
            }
            if (q.kind == "pecho" && !q.open)
            {
                q.open = true; q.hp = 120;
                foreach (Transform t in q.transform) if (t.name == "ropa" || t.name == "herida") Destroy(t.gameObject);
                OpenUp(q.transform, q.suit, q.tint, q.last); Guts(b, new Vector3(.03f, 0, .1f), Mobile ? 14 : 22, dir * 3); Spray(at, dir, 40, 7); Paint(); return;
            }
            q.broken = true;
            foreach (var o in cur.parts)
            {
                if (!o || o == b) continue; var k = o.GetComponent<CharacterJoint>(); if (!k || k.connectedBody != b) continue;
                var oq = o.GetComponent<Piece>(); Stump(o.transform, Vector3.zero, oq && oq.kind == "miembro" ? -oq.along : Vector3.down, .08f, 1.5f); DestroyImmediate(k);
            }
            if (q.kind == "cabeza")
            {
                if (j) PopHead(j.connectedBody.transform, b.position, dir, q.suit); else { Skull(at, dir, q.suit); }
            }
            else
            {
                if (j && j.connectedBody) Stump(j.connectedBody.transform, j.connectedBody.transform.InverseTransformPoint(b.position), Vector3.up, .09f, 2);
                int cnt = cur.parts.Count > 60 ? 2 : q.kind == "pecho" ? 4 : 2; if (Cfg.Gore == 2) Skeleton(q.kind, at, dir);
                for (int i = 0; i < cnt; i++)
                {
                    var c = Chunk("trozo", at + Random.insideUnitSphere * .1f, Vector3.one * .08f, .4f, dir * 3 + Random.insideUnitSphere * 4 + Vector3.up * 2);
                    Anatomy.Gib(c.transform, i % 2 == 0);
                }
            }
            Spray(at, dir + Vector3.up * .5f, 40, 7, 1); Paint();
            Destroy(b.gameObject);
        }

        /// Pecho abierto. El torso del R6 es de una pieza: al abrirse asoma tambien la cadera.
        void OpenUp(Transform t, Color suit, Color tint, Vector3 at)
        {
            if (!cur.r6) { Anatomy.OpenChest(t, suit, tint, .1f, t.InverseTransformPoint(at)); return; }
            Vector3 k = new Vector3(R6.Wide / .56f, 1.15f, R6.Deep / .3f); var w = new GameObject("abierto").transform; w.SetParent(t, false); w.localScale = k; w.localPosition = Vector3.up * .1f * (k.y - 1); Anatomy.OpenChest(w, suit, tint, .1f, w.InverseTransformPoint(at));
            if (cur.hips && !cur.hips.Find("abierto")) { var h = new GameObject("abierto").transform; h.SetParent(cur.hips, false); h.localScale = k; Anatomy.Pelvis(h, suit); }
        }

        void Paint() { foreach (var t in cur.root.GetComponentsInChildren<Transform>()) t.gameObject.layer = Layer; }

        void Tear(Rigidbody b, Rigidbody parent, Vector3 along)
        {
            Stump(b.transform, Vector3.zero, -along, .1f, 1.2f);
            if (parent) Stump(parent.transform, parent.transform.InverseTransformPoint(b.position), parent.transform.InverseTransformDirection(b.transform.TransformDirection(along)), .08f, 3.5f);
        }

        Corpse cur; Vector3 baseVel;

        Rigidbody Body(string name, Vector3 pos, Quaternion rot, Vector3 center, Vector3 size, float mass)
        {
            var o = new GameObject(name) { layer = Layer };
            o.transform.SetParent(cur.root.transform, false); o.transform.SetPositionAndRotation(pos, rot);
            var c = o.AddComponent<BoxCollider>(); c.center = center; c.size = size; c.sharedMaterial = phys;
            var b = o.AddComponent<Rigidbody>(); b.mass = mass; b.angularDamping = .6f; b.linearDamping = .05f; b.interpolation = RigidbodyInterpolation.Interpolate; b.maxAngularVelocity = 18;
            b.linearVelocity = baseVel; cur.parts.Add(b); o.AddComponent<Wetness>().soft = name == "higado" || name == "corazon" || name == "sesos" || name == "trozo";
            return b;
        }

        static void Join(Rigidbody child, Rigidbody parent, float swing, float twist)
        {
            var j = child.gameObject.AddComponent<CharacterJoint>();
            j.connectedBody = parent; j.anchor = Vector3.zero; j.axis = Vector3.right; j.swingAxis = Vector3.up; j.enablePreprocessing = false; j.enableProjection = true;
            j.lowTwistLimit = new SoftJointLimit { limit = -twist }; j.highTwistLimit = new SoftJointLimit { limit = twist };
            j.swing1Limit = new SoftJointLimit { limit = swing }; j.swing2Limit = new SoftJointLimit { limit = swing };
        }

        static GameObject Ball(Transform p, Vector3 at, Vector3 size, Color c, Vector3 euler = default) => Geo.Make("organo", Geo.Sphere(), Mats.Solid(c, 0, .06f), p, at, euler, size);

        /// Muñon: carne, hueso partido y colgajos. dir apunta hacia fuera.
        void Stump(Transform p, Vector3 at, Vector3 dir, float r, float bleed)
        {
            var s = new GameObject("muñon").transform; s.SetParent(p, false); s.localPosition = at; s.localRotation = Quaternion.LookRotation(dir);
            Anatomy.StumpModel(s, r * 1.15f);
            if (bleed > 0) squirts.Add(new Squirt { t = p, local = at, dir = dir, left = bleed, force = 5.5f });
        }

        Rigidbody Chunk(string name, Vector3 pos, Vector3 size, float mass, Vector3 vel)
        {
            var b = Body(name, pos, Random.rotation, Vector3.zero, size, mass);
            b.linearVelocity = baseVel * .6f + vel; b.angularVelocity = Random.insideUnitSphere * 14;
            return b;
        }

        static MaterialPropertyBlock tubeBlock; const int Sides = 8, Sub = 3;

        /// Tripa con fisica: cuelga, choca, gotea, mancha y puede unir dos mitades hasta romperse.
        void Guts(Rigidbody a, Vector3 local, int points, Vector3 vel, Rigidbody b = null, Vector3 localB = default)
        {
            var o = new GameObject("tripas") { layer = Layer }; o.transform.SetParent(cur.root.transform, false);
            int rings = (points - 1) * Sub + 1, W = Sides + 1; var r = new Rope { p = new Vector3[points], q = new Vector3[points], a = a, b = b, local = local, localB = localB, seg = b ? .075f : .062f, rad = Random.Range(.021f, .028f), v = new Vector3[rings * W], n = new Vector3[rings * W], tan = new Vector4[rings * W], wrap = Random.Range(0, 100) };
            Vector3 s = a.transform.TransformPoint(local);
            for (int i = 0; i < points; i++)
            {
                r.p[i] = s + new Vector3(Mathf.Sin(i * 1.7f), -i * .02f, Mathf.Cos(i * 1.7f)) * .06f;
                r.q[i] = r.p[i] - (vel + Random.insideUnitSphere * 1.5f) * (i / (float)points) * Time.fixedDeltaTime;
            }
            var uv = new Vector2[rings * W]; var t = new List<int>();
            for (int i = 0; i < rings; i++) for (int j = 0; j < W; j++)
            {
                uv[i * W + j] = new Vector2((float)j / Sides, i * r.seg / Sub + r.wrap * .13f); if (i == rings - 1 || j == Sides) continue;
                int k = i * W + j; t.AddRange(new[] { k, k + 1, k + W, k + 1, k + W + 1, k + W });
            }
            r.mesh = new Mesh { name = "tripa" }; r.mesh.MarkDynamic(); r.mesh.vertices = r.v; r.mesh.uv = uv; r.mesh.SetTriangles(t, 0);
            o.AddComponent<MeshFilter>().sharedMesh = r.mesh; var mr = o.AddComponent<MeshRenderer>(); mr.sharedMaterial = Anatomy.Gut;
            if (tubeBlock == null) { tubeBlock = new MaterialPropertyBlock(); tubeBlock.SetFloat("_Tube", 1); } mr.SetPropertyBlock(tubeBlock);
            cur.ropes.Add(r); Tube(r, .01f);
        }

        void Tube(Rope r, float dt)
        {
            if (r.asleep || !r.mesh) return;
            r.age += dt; int m = r.p.Length, rings = (m - 1) * Sub + 1, W = Sides + 1; Vector3 side = Vector3.zero;
            if (r.age < 8 && (r.drip -= dt) < 0) { r.drip = .1f; Drip(r.p[Random.Range(0, m)], .7f); }
            if ((r.smear -= dt) < 0) { r.smear = .1f; int i = Random.Range(1, m); Vector3 s = r.p[i] - r.q[i]; if (s.magnitude > .012f && Physics.Raycast(r.p[i], Vector3.down, out var h, r.rad * 2.5f, Lay.WorldMask)) Stain(h.point, h.normal, Random.Range(.12f, .26f), s * 150); }
            for (int i = 0; i < rings; i++)
            {
                int k = Mathf.Min(i / Sub, m - 2); float t = (i - k * Sub) / (float)Sub;
                Vector3 A = r.p[Mathf.Max(0, k - 1)], B = r.p[k], C = r.p[k + 1], D = r.p[Mathf.Min(m - 1, k + 2)], c = Anatomy.Cr(A, B, C, D, t), d = (Anatomy.Cr(A, B, C, D, t + .05f) - c).normalized; if (d == Vector3.zero) d = Vector3.up;
                side = Vector3.ProjectOnPlane(i == 0 ? (Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up) : side, d).normalized; if (side == Vector3.zero) side = Vector3.Cross(d, new Vector3(.3f, .8f, .5f)).normalized;
                Vector3 y = Vector3.Cross(d, side); int end = Mathf.Min(i, rings - 1 - i); float rad = r.rad * (.8f + .3f * Mathf.Abs(Mathf.Sin(i * .82f + r.wrap)) + .08f * Mathf.Sin(i * .31f + r.wrap)) * (end < 1 ? .35f : 1);
                for (int j = 0; j < W; j++) { float q = j * Mathf.PI * 2 / Sides; Vector3 o = side * Mathf.Cos(q) + y * Mathf.Sin(q); int z = i * W + j; r.n[z] = o; r.tan[z] = new Vector4(d.x, d.y, d.z, 1); r.v[z] = c + o * rad; }
            }
            r.mesh.vertices = r.v; r.mesh.normals = r.n; r.mesh.tangents = r.tan; r.mesh.RecalculateBounds();
            r.asleep = r.still > 1.5f;
        }

        void FixedUpdate()
        {
            float g = 16 * Time.fixedDeltaTime * Time.fixedDeltaTime;
            foreach (var c in corpses) foreach (var r in c.ropes)
            {
                if (r.asleep) { if (r.a && (r.a.transform.TransformPoint(r.local) - r.p[0]).sqrMagnitude > .0009f) { r.asleep = false; r.still = 0; } else continue; }
                int m = r.p.Length; float R = r.rad, move = 0;
                for (int i = 0; i < m; i++)
                {
                    Vector3 p = r.p[i], mv = Vector3.ClampMagnitude((p - r.q[i]) * .97f, .4f); move = Mathf.Max(move, mv.magnitude); r.q[i] = p; r.p[i] = p + mv + Vector3.down * g;
                }
                for (int k = 0; k < 7; k++)
                {
                    if (r.a) r.p[0] = r.a.transform.TransformPoint(r.local); if (r.b) r.p[m - 1] = r.b.transform.TransformPoint(r.localB);
                    for (int i = 0; i < m - 1; i++)
                    {
                        Vector3 d = r.p[i + 1] - r.p[i]; float l = d.magnitude; if (l < .0001f) continue;
                        d *= (l - r.seg) / l * .5f; r.p[i] += d; r.p[i + 1] -= d;
                    }
                    if (k % 3 == 0) for (int i = 0; i < m - 2; i++) for (int j = i + 2; j < m; j++) // no se atraviesa a si misma
                    { Vector3 d = r.p[j] - r.p[i]; float w = R * 1.7f, l = d.sqrMagnitude; if (l > w * w || l < 1e-8f) continue; l = Mathf.Sqrt(l); d *= (w - l) / l * .35f; r.p[i] -= d; r.p[j] += d; }
                }
                for (int i = 1; i < m; i++)
                {
                    Vector3 o = r.q[i] + Vector3.up * .12f, d = r.p[i] - o; float l = d.magnitude;
                    if (l > .001f && Physics.Raycast(o, d / l, out var h, l + R, Lay.WorldMask)) { r.p[i] = h.point + h.normal * R; r.q[i] = Vector3.Lerp(r.q[i], r.p[i], .7f); }
                }
                if (r.a && r.b)
                {
                    Vector3 d = r.p[m - 1] - r.p[0]; float l = d.magnitude, max = r.seg * (m - 1);
                    if (l > max * 1.45f) { r.b = null; Spray(r.p[m / 2], Vector3.up, 12, 4, 1); Sfx.At("splat", r.p[m / 2], .6f); }
                    else if (l > max) { Vector3 f = d / l * (l - max) * 26; r.a.AddForceAtPosition(f, r.p[0], ForceMode.Acceleration); r.b.AddForceAtPosition(-f, r.p[m - 1], ForceMode.Acceleration); }
                }
                r.still = move < .006f ? r.still + Time.fixedDeltaTime : 0;
            }
        }
        public void Kill(Fighter f, WeaponDef w, bool headshot, Vector3 push, Vector3 at)
        {
            if (Cfg.Gore == 0 || f.lastWeapon == Agarre.Name || f.transform.position.y < Arena.I.floor + 1) { Fx.I.Burst(f.transform.position, f.motor.vel * .4f + push * .4f, f.Tint); return; }
            while (corpses.Count >= MaxCorpses) { if (corpses[0].root) Destroy(corpses[0].root); corpses.RemoveAt(0); }
            cur = new Corpse { root = new GameObject("cadaver " + f.nick) }; cur.root.transform.SetParent(transform, false); corpses.Add(cur);
            baseVel = Vector3.ClampMagnitude(f.motor.vel * .7f, 14);
            Vector3 dir = push.sqrMagnitude > .1f ? push.normalized : Vector3.up; if (f.Mech) { Scrap(f, dir); return; }

            bool full = Cfg.Gore == 2, boom = w != null && w.boom == Boom.Blast, pellets = w != null && w.pellets > 1; string id = w != null ? w.id : "", cut = w != null ? w.cut : "";
            bool halve = full && (cut == "tajo" && id != "tala" || cut == "sierra" || boom && Random.value < .6f);
            bool open = full && (boom || pellets || halve || cut != "" || id == "aguja" || Random.value < .3f);
            bool pop = full && (headshot || cut == "golpe" || boom && Random.value < .5f);
            bool behead = full && !pop && (cut == "tajo" && Random.value < .5f || cut == "garra" && Random.value < .4f || boom);
            float limb = !full ? 0 : boom ? .75f : pellets ? .4f : cut == "sierra" ? .7f : id == "tala" ? .6f : cut == "garra" ? .45f : cut == "tajo" ? .35f : .16f;
            // La parte por la que entro la bala se rompe siempre.
            Transform struck = full && w != null && !boom && cut == "" ? Nearest(f, at, push, out int low) : NoPart(out low);
            if (struck == f.HeadT) pop = true; else if (struck == f.TorsoT) open = true;
            if (pop) behead = false;
            bool Cut(Transform t, int lower) => struck == t && low == lower || Random.value < limb;

            Anatomy.Semblante = f.face; Anatomy.Wear(f.suitSkin); Color suit = f.Suit, tint = f.Tint; Transform T = f.TorsoT;
            Vector3 mid = T.TransformPoint(0, .3f, 0);

            // Pelvis y pecho
            var hips = Body("pelvis", f.HipsT.position, f.HipsT.rotation, new Vector3(0, .02f, 0), new Vector3(.54f, .16f, .28f), 9);
            bool r6 = cur.r6 = f.Rig; cur.hips = hips.transform; if (r6) hips.GetComponent<BoxCollider>().size = new Vector3(R6.Wide * .95f, .15f, R6.Deep * .95f); else Anatomy.Pelvis(hips.transform, suit); open |= r6 && halve;
            var chest = cur.chest = Body("pecho", T.TransformPoint(0, .1f, 0), T.rotation, new Vector3(0, .22f, 0), new Vector3(.54f, .43f, .29f), 14);
            var ct = chest.transform; if (r6) { var bc = chest.GetComponent<BoxCollider>(); bc.size = new Vector3(R6.Wide, .5f, R6.Deep); bc.center = new Vector3(0, .27f, 0); }
            Tag(hips, "pelvis", 110, Vector3.up, Ink); Tag(chest, "pecho", 45, Vector3.up, suit).open = open; if (open) chest.GetComponent<Piece>().hp = 120;
            if (!open)
            {
                if (r6) R6.Dress(ct, R6.Part.Torso, suit, tint, 0, .1f); else Anatomy.Torso(ct, suit, tint, .1f);
                for (int i = 0; i < 4; i++) { var w0 = new GameObject("herida").transform; w0.SetParent(ct, false); w0.localPosition = new Vector3(Random.Range(-.1f, .1f), Random.Range(.08f, .3f), r6 ? R6.Deep / 2 : .15f); Anatomy.Hole(w0, Random.Range(.02f, .034f)); }
            }
            else OpenUp(ct, suit, tint, struck == f.TorsoT ? at : mid);
            chest.GetComponent<Piece>().tint = tint;
            if (halve)
            {
                Stump(hips.transform, new Vector3(0, .11f, 0), Vector3.up, .15f, 3); Stump(ct, new Vector3(0, -.02f, 0), Vector3.down, .16f, 3);
                chest.linearVelocity += dir * 3 + Vector3.up * 4; chest.angularVelocity = Random.insideUnitSphere * 9;
            }
            else Join(chest, hips, r6 && !open ? 6 : 25, r6 && !open ? 6 : 30);
            if (open)
            {
                Guts(chest, new Vector3(.03f, .0f, .1f), Mobile ? 14 : 24, baseVel + dir * 3); if (halve) { Guts(chest, new Vector3(-.05f, 0, .05f), 20, baseVel, hips, new Vector3(-.03f, .1f, .04f)); if (!Mobile) Guts(chest, new Vector3(.06f, 0, .02f), 26, baseVel, hips, new Vector3(.05f, .1f, 0)); } else if (!Mobile) Guts(chest, new Vector3(-.06f, .02f, .1f), 16, baseVel + dir * 2);
                var o = Chunk("higado", mid, new Vector3(.15f, .08f, .1f), .6f, dir * 3 + Random.insideUnitSphere * 3); Anatomy.Liver(o.transform);
                if (boom || pellets) { o = Chunk("corazon", mid, Vector3.one * .08f, .4f, dir * 4 + Random.insideUnitSphere * 4 + Vector3.up * 2); Anatomy.Heart(o.transform, Vector3.zero, 1.05f); squirts.Add(new Squirt { t = o.transform, local = Vector3.zero, dir = Vector3.up, left = 2.5f, force = 2.5f }); }
                for (int i = 0; i < 2; i++) { o = Chunk("riñon", mid, Vector3.one * .06f, .3f, dir * 3 + Random.insideUnitSphere * 4); Anatomy.Kidney(o.transform); }
            }

            // Cabeza
            Vector3 neck = f.HeadT.position;
            if (pop) PopHead(ct, neck, dir, suit);
            else
            {
                var head = Body("cabeza", neck, f.HeadT.rotation, new Vector3(0, .2f, 0), new Vector3(.33f, .34f, .33f), 4);
                if (r6) { R6.Dress(head.transform, R6.Part.Head, suit, tint); head.GetComponent<BoxCollider>().size = Vector3.one * .4f; } else Anatomy.Head(head.transform, suit, tint);
                Tag(head, "cabeza", 24, Vector3.up, suit);
                if (behead) { Stump(head.transform, new Vector3(0, .02f, 0), Vector3.down, .09f, 1.5f); Stump(ct, ct.InverseTransformPoint(neck), Vector3.up, .09f, 4); head.linearVelocity += dir * 3 + Vector3.up * 5; head.angularVelocity = Random.insideUnitSphere * 15; }
                else Join(head, chest, 30, 35);
            }

            // Brazos (apuntan a +Z) y piernas (hacia -Y)
            for (int i = 0; i < 2; i++)
            {
                Transform a = f.ArmsT[i], e = f.ElbowsT[i], w1 = f.WristsT[i], l = f.LegsT[i], k = f.KneesT[i], n1 = f.AnklesT[i];
                // Lo que ya habia perdido en vida no aparece otra vez.
                bool hasA = a.gameObject.activeSelf, hasL = l.gameObject.activeSelf; if (!hasA) LostStump(f, a, true, 0, ct, hips.transform); if (!hasL) LostStump(f, l, false, 0, ct, hips.transform);
                if (r6)
                {
                    // Miembros de una pieza: enteros o partidos por donde entro la bala.
                    float A = R6.ArmMin, B = R6.ArmMax, M = R6.ArmMid, H = R6.LegLen / 2; Vector3 sz = new Vector3(.32f, .32f, 0); bool snapA = struck == a && low > 0 || Random.value < limb * .5f, snapL = struck == l && low > 0 || Random.value < limb * .5f; var pa = i == 0 ? R6.Part.ArmL : R6.Part.ArmR; var pl = i == 0 ? R6.Part.LegL : R6.Part.LegR;
                    Rigidbody u6; if (hasA) { u6 = Limb(a.position, a.rotation, new Vector3(0, 0, snapA ? (A + M) / 2 : M), sz + Vector3.forward * (snapA ? M - A : B - A), snapA ? 2.5f : 4.5f, chest, Cut(a, 0), Vector3.forward, dir, 65); R6.Dress(u6.transform, pa, suit, tint, snapA ? 1 : 0);
                    if (snapA) { var v6 = Limb(e.position, e.rotation, new Vector3(0, 0, (B - M) / 2), sz + Vector3.forward * (B - M), 2, u6, true, Vector3.forward, dir, 50); R6.Dress(v6.transform, pa, suit, tint, 2); } }
                    if (hasL) { u6 = Limb(l.position, l.rotation, new Vector3(0, snapL ? -H / 2 : -H, 0), new Vector3(.32f, snapL ? H : H * 2, .32f), snapL ? 4 : 7, hips, Cut(l, 0), Vector3.down, dir, 45); R6.Dress(u6.transform, pl, suit, tint, snapL ? 1 : 0);
                    if (snapL) { var v6 = Limb(k.position, k.rotation, new Vector3(0, -H / 2, 0), new Vector3(.32f, H, .32f), 3, u6, true, Vector3.down, dir, 25); R6.Dress(v6.transform, pl, suit, tint, 2); } }
                    continue;
                }
                Rigidbody up, lo, hd; if (hasA) { up = Limb(a.position, a.rotation, new Vector3(0, 0, .09f), new Vector3(.2f, .2f, .34f), 2.5f, chest, Cut(a, 0), Vector3.forward, dir, 60); Anatomy.UpperArm(up.transform, suit, tint);
                lo = Limb(e.position, e.rotation, new Vector3(0, 0, .1f), new Vector3(.2f, .2f, .16f), 1.6f, up, Cut(a, 1), Vector3.forward, dir, 50); Anatomy.ForeArm(lo.transform, suit);
                hd = Limb(w1.position, w1.rotation, new Vector3(0, 0, .06f), new Vector3(.2f, .2f, .12f), .8f, lo, Cut(a, 2), Vector3.forward, dir, 45); Anatomy.Mitt(hd.transform, suit); } if (!hasL) continue;
                up = Limb(l.position, l.rotation, new Vector3(0, -.18f, 0), new Vector3(.25f, .32f, .26f), 5, hips, Cut(l, 0), Vector3.down, dir, 40); Anatomy.Thigh(up.transform, suit);
                lo = Limb(k.position, k.rotation, new Vector3(0, -.16f, 0), new Vector3(.25f, .27f, .26f), 3, up, Cut(l, 1), Vector3.down, dir, 25); Anatomy.Shin(lo.transform, suit, tint);
                hd = Limb(n1.position, n1.rotation, new Vector3(0, -.045f, .02f), new Vector3(.26f, .1f, .31f), 1.2f, lo, Cut(l, 2), Vector3.down, dir, 25); Anatomy.Foot(hd.transform, tint);
            }
            // Empujon y salpicadura
            float kick = Mathf.Clamp(push.magnitude, 2, 16);
            foreach (var b in cur.parts) b.linearVelocity += dir * kick * (boom ? .5f : .25f);
            chest.AddForceAtPosition(dir * kick * .5f, mid + Random.insideUnitSphere * .2f, ForceMode.VelocityChange);
            if (boom) foreach (var b in cur.parts) b.linearVelocity += (b.worldCenterOfMass - mid + Vector3.up * .3f).normalized * Random.Range(2f, 6f);
            Spray(mid, dir, boom ? 90 : open ? 60 : 30, boom ? 9 : 7, boom ? 1.3f : .7f);
            for (int i = 0; i < (boom ? 7 : 3); i++)
                if (Physics.Raycast(mid, dir + Random.insideUnitSphere * (boom ? 1.5f : .5f) + Vector3.down * .3f, out var h, 6, Lay.WorldMask)) Stain(h.point, h.normal, Random.Range(.8f, 1.9f));
            if (full) Carnage(mid, dir, Mobile ? 7 : boom ? 26 : open ? 18 : 9);
            Agua.Bleed(mid, boom ? 1.2f : .8f, boom ? 3.5f : 2);
            if (full && boom) { Skeleton("pecho", mid, dir); Skeleton("pelvis", f.HipsT.position, dir); for (int i = 0; i < 2; i++) Skeleton("miembro", mid, dir + Vector3.right * (i * 2 - 1)); }
            Soak(cur.root, open ? .5f : .34f);
            Sfx.At(full && (pop || open) ? "crunch" : "splat", mid, .9f);
            foreach (var r in cur.root.GetComponentsInChildren<Transform>()) r.gameObject.layer = Layer;
        }

        Rigidbody Limb(Vector3 pos, Quaternion rot, Vector3 c, Vector3 s, float mass, Rigidbody parent, bool cut, Vector3 along, Vector3 dir, float swing)
        {
            var b = Body("miembro", pos, rot, c, s, mass);
            Tag(b, "miembro", cut ? 35 : 28, along, Ink);
            if (!cut) { Join(b, parent, swing, swing); return b; }
            Vector3 outw = parent.transform.InverseTransformDirection(b.transform.TransformDirection(along));
            Vector3 end = cur.r6 && along == Vector3.forward && Mathf.Abs(c.z - s.z / 2) > .05f ? along * (c.z - s.z / 2) : Vector3.zero; float fat = cur.r6 ? .145f : .1f; Stump(b.transform, end, -along, fat, 1.2f); Stump(parent.transform, parent.transform.InverseTransformPoint(pos), outw, fat, 3.5f);
            b.linearVelocity += dir * Random.Range(1f, 5f) + Random.insideUnitSphere * 3 + Vector3.up * 3; b.angularVelocity = Random.insideUnitSphere * 14;
            return b;
        }

        // ---------- Miembros perdidos en vida ----------
        void LostStump(Fighter f, Transform limb, bool arm, float bleed, Transform chest, Transform pelvis)
        {
            if (arm) { Vector3 l = chest.InverseTransformPoint(limb.position); float s = Mathf.Sign(l.x); Stump(chest, new Vector3(s * (f.Rig ? R6.Wide / 2 - .03f : .24f), l.y - (f.Rig ? .1f : 0), l.z), Vector3.right * s, .13f, bleed); }
            else Stump(pelvis, pelvis.InverseTransformPoint(limb.position), Vector3.down, .13f, bleed);
        }
        /// Muñon en quien sigue vivo. i: 0 y 1 brazos, 2 y 3 piernas.
        public void LiveStump(Fighter f, int i, float bleed) { if (Cfg.Gore > 0) LostStump(f, f.Shown(i), i < 2, bleed, f.TorsoT, f.HipsT); }

        /// Deja caer el miembro entero en el sitio donde estaba.
        public void Lose(Fighter f, int i, Vector3 dir)
        {
            Transform t = f.Shown(i); bool arm = i < 2; if (Cfg.Gore == 0) { Fx.I.Burst(t.position, dir * 4, f.Tint); return; }
            while (corpses.Count >= MaxCorpses) { if (corpses[0].root) Destroy(corpses[0].root); corpses.RemoveAt(0); }
            cur = new Corpse { root = new GameObject("miembro de " + f.nick) }; cur.root.transform.SetParent(transform, false); corpses.Add(cur); cur.r6 = f.Rig; baseVel = Vector3.ClampMagnitude(f.motor.vel * .5f, 8); Anatomy.Semblante = f.face; Anatomy.Wear(f.suitSkin); Color suit = f.Suit, tint = f.Tint; Vector3 along = arm ? Vector3.forward : Vector3.down; Rigidbody b;
            if (f.Rig) { float len = arm ? R6.ArmMax - R6.ArmMin : R6.LegLen; b = Body("miembro", t.position, t.rotation, arm ? new Vector3(0, 0, R6.ArmMid) : new Vector3(0, -len / 2, 0), arm ? new Vector3(.32f, .32f, len) : new Vector3(.32f, len, .32f), 4); R6.Dress(b.transform, (R6.Part)(i + 2), suit, tint); }
            else { b = Body("miembro", t.position, t.rotation, along * (arm ? .22f : .4f), arm ? new Vector3(.2f, .2f, .55f) : new Vector3(.25f, .8f, .26f), 4); void Sub(Vector3 o, System.Action<Transform> make) { var q = new GameObject("tramo").transform; q.SetParent(b.transform, false); q.localPosition = o; make(q); } if (arm) { Sub(Vector3.zero, q => Anatomy.UpperArm(q, suit, tint)); Sub(new Vector3(0, 0, Anatomy.UpperLen), q => Anatomy.ForeArm(q, suit)); Sub(new Vector3(0, 0, Anatomy.UpperLen + .2f), q => Anatomy.Mitt(q, suit)); } else { Sub(Vector3.zero, q => Anatomy.Thigh(q, suit)); Sub(Vector3.down * .38f, q => Anatomy.Shin(q, suit, tint)); Sub(Vector3.down * .7f, q => Anatomy.Foot(q, tint)); } }
            Tag(b, "miembro", 60, along, Ink); Stump(b.transform, f.Rig && arm ? Vector3.forward * R6.ArmMin : Vector3.zero, -along, f.Rig ? .145f : .1f, 1.6f); b.linearVelocity = baseVel + dir * 3.5f + Random.insideUnitSphere * 1.5f + Vector3.up * 3.5f; b.angularVelocity = Random.insideUnitSphere * 11;
            Spray(t.position, dir + Vector3.up * .4f, 46, 7, .9f); if (Cfg.Gore == 2) Carnage(t.position, dir, Mobile ? 4 : 9); Soak(cur.root, .35f); Paint();
        }

        /// Un robot muerto cae hecho piezas de verdad, con chispas en lugar de sangre.
        void Scrap(Fighter f, Vector3 dir)
        {
            if (f.Mech is Boiler bo) foreach (var c in bo.Chunks()) { var t = bo.Part(c.bone); var bb = c.mesh.bounds; var b = Body("chatarra", t.position, t.rotation, bb.center, Vector3.Max(bb.size * .7f, Vector3.one * .06f), 4); var g = Geo.Make("chatarra", c.mesh, c.mats[0], b.transform, Vector3.zero, Vector3.zero, Vector3.one); g.GetComponent<MeshRenderer>().sharedMaterials = c.mats; b.linearVelocity = baseVel + dir * Random.Range(1f, 4f) + Random.insideUnitSphere * 2.5f + Vector3.up * 2; b.angularVelocity = Random.insideUnitSphere * 9; }
            else foreach (var kv in f.Mech.Bones)
            {
                if (kv.Key.StartsWith("dedos") || kv.Key == "mandibula") continue; var t = kv.Value; var rs = f.Mech.Pieces(t); if (rs.Length == 0) continue; Bounds bb = rs[0].GetComponent<MeshFilter>().sharedMesh.bounds; foreach (var r in rs) bb.Encapsulate(r.GetComponent<MeshFilter>().sharedMesh.bounds);
                var b = Body("chatarra", t.position, t.rotation, bb.center, Vector3.Max(bb.size * .7f, Vector3.one * .06f), 4); void Copy(Transform from) { foreach (var r in f.Mech.Pieces(from)) { var g = Geo.Make("chatarra", r.GetComponent<MeshFilter>().sharedMesh, r.sharedMaterial, b.transform, Vector3.zero, Vector3.zero, Vector3.one); g.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); g.transform.localScale = r.transform.localScale; } }
                Copy(t); foreach (Transform c in t) if (c.name.StartsWith("dedos") || c.name == "mandibula") Copy(c); b.linearVelocity = baseVel + dir * Random.Range(1f, 4f) + Random.insideUnitSphere * 2.5f + Vector3.up * 2; b.angularVelocity = Random.insideUnitSphere * 9;
            }
            Fx.I.Sparks(f.Mech.Head.position, Pal.Gold, 30); Fx.I.Sparks(f.Chest, Pal.Gold, 30); Sfx.At("paso_m", f.Chest, 1); Sfx.At("servo", f.Chest, .9f); foreach (var r in cur.root.GetComponentsInChildren<Transform>()) r.gameObject.layer = Layer;
        }

        static Transform NoPart(out int low) { low = 0; return null; }

        /// Cabeza reventada: queda la mandibula; vuelan craneo, sesos y ojos.
        void PopHead(Transform chest, Vector3 neck, Vector3 dir, Color suit)
        {
            Vector3 l = chest.InverseTransformPoint(neck); Stump(chest, l, Vector3.up, .1f, 4.5f);
            Anatomy.Jaw(chest, l);
            Skull(neck + Vector3.up * .17f, dir, suit);
        }

        void Skull(Vector3 c, Vector3 dir, Color suit)
        {
            Vector3 V(float k) => dir * k + Random.insideUnitSphere * k + Vector3.up * 3;
            for (int i = 0; i < 4; i++)
            {
                var s = Chunk("craneo", c + Random.insideUnitSphere * .08f, new Vector3(.12f, .04f, .1f), .4f, V(4));
                Anatomy.SkullShard(s.transform, i, suit);
            }
            for (int i = 0; i < 3; i++)
            {
                var s = Chunk("sesos", c, Vector3.one * .07f, .3f, V(3.5f));
                Anatomy.Brain(s.transform, i > 0);
            }
            for (int i = 0; i < 2; i++)
            {
                var s = Chunk("ojo", c + dir * .05f, Vector3.one * .05f, .1f, V(3));
                Anatomy.Eye(s.transform);
            }
            Spray(c, dir + Vector3.up * .5f, 50, 8, .8f);
        }
    }
}
