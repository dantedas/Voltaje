using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Caldera: robot con su propio modelo, esqueleto y animaciones (Resources/Caldera). Las mismas ordenes mueven el cuerpo y los brazos en primera persona.
    public class BoilerMoves
    {
        readonly Animation anim; readonly HashSet<string> has = new HashSet<string>(); string cur = ""; float atk, yell, air, land; bool swap;
        public string Now => cur; public AnimationState State => cur == "" ? null : anim[cur]; public float Atk => atk;

        public BoilerMoves(GameObject o)
        {
            anim = o.GetComponent<Animation>(); anim.playAutomatically = false; anim.Stop(); anim.cullingType = AnimationCullingType.AlwaysAnimate; foreach (AnimationState s in anim) has.Add(s.name); Go("Quieto", 0);
        }
        public static Material Skin(string n)
        {
            if (mats.TryGetValue(n, out var m)) return m; m = new Material(Resources.Load<Shader>("Caldera/CalderaPiel")); mats[n] = m; Texture2D T(string s) => Resources.Load<Texture2D>("Caldera/" + n + s);
            if (n.StartsWith("Cuchillo")) { m.mainTexture = Texture2D.whiteTexture; m.color = n.Contains("mango") ? new Color(.09f, .07f, .06f) : new Color(.5f, .48f, .46f); m.SetTexture("_MR", n.Contains("mango") ? Flat(0, .3f) : Flat(.9f, .55f)); return m; }
            m.mainTexture = T("_color"); m.color = new Color(.66f, .64f, .6f); m.SetTexture("_Nor", T("_normal")); m.SetTexture("_MR", T("_metal_y_lisura")); var g = T("_brillo"); if (g) { m.SetTexture("_Glow", g); m.SetFloat("_GlowK", n.Contains("cabeza") ? 6 : 2.4f); } return m;
        }
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Texture2D Flat(float metal, float smooth) { var t = new Texture2D(1, 1, TextureFormat.RGBA32, false, true); t.SetPixel(0, 0, new Color(metal, 0, 0, smooth)); t.Apply(); return t; }
        public static void Dress(GameObject o, bool shadow)
        {
            foreach (var r in o.GetComponentsInChildren<SkinnedMeshRenderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = Skin(ms[i].name.Split(' ')[0].Split('.')[0]); r.sharedMaterials = ms; r.updateWhenOffscreen = true; r.quality = SkinQuality.Bone4; if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }

        AnimationState Go(string n, float fade, float speed = 1, bool again = false)
        {
            if (!has.Contains(n)) return null; var s = anim[n]; if (cur != n || again || !s.enabled) { if (fade > 0) anim.CrossFade(n, fade); else anim.Play(n); s.time = 0; cur = n; } s.speed = speed; return s;
        }
        void At(string n, float k, float fade = .07f) { var s = Go(n, fade, 0); if (s != null) s.normalizedTime = k; }

        public void Snap() { atk = yell = air = land = 0; Go("Quieto", 0, 1, true); }
        public void Fire(WeaponDef d) { var c = anim["Atacar"]; R6.Swing("Caldera", 60 / d.rpm, c.length, ref swap, out float from, out float to, out float speed); Go("Atacar", .04f, speed, true).normalizedTime = from; atk = (to - from) * c.length / speed; }
        public void Scream() { yell = 1.5f; Go("Grito", .12f, 1.3f, true); }

        public void Step(Fighter me, float dt)
        {
            var m = me.motor; atk -= dt; yell -= dt; float sp = m.FlatSpeed; bool ground = m.grounded;
            if (m.act == Act.Climb) { atk = yell = 0; Go("Escalar", .1f, Mathf.Clamp(m.vel.y * .42f, -2, 2.2f)); }
            else if (m.act > Act.Climb) { atk = yell = 0; At(m.act == Act.Mantle ? "Trepar" : m.act == Act.Vault ? "Pasavallas" : m.act == Act.Roll ? "Voltereta" : "SaltarAtras", m.actK); }
            else if (me.stun > 0) { atk = yell = 0; Go("Aturdido", .12f); }
            else if (me.chain) { atk = yell = 0; var ch = me.chain; At(ch.st == Hook.St.Pull ? "JalarCadena" : ch.st == Hook.St.Back ? "RecogerCadena" : "LanzarCadena", ch.st == Hook.St.Pull ? ch.Beat : ch.st == Hook.St.Back ? ch.BackAt : ch.ThrowAt); }
            else if (atk > 0) { }
            else if (m.chargeT > 0) Go("Correr", .08f, 2.1f);
            else if (yell > 0 && sp < 1) { }
            else if (m.act == Act.WallL || m.act == Act.WallR) Go(m.act == Act.WallL ? "CorrerParedIzquierda" : "CorrerParedDerecha", .1f, 1.3f);
            else if (m.Swimming) Go(m.Under ? sp > .6f ? "Bucear" : "BucearQuieto" : sp > .6f ? "Nadar" : "Flotar", .2f);
            else if (!ground) { air += dt; if (m.vel.y > 2 && air < .38f) Go("Saltar", .06f); else if (air > .12f) Go("EnElAire", .16f); return; }
            else
            {
                if (air > .35f) land = .32f; air = 0; land -= dt; float back = (Quaternion.Euler(0, -me.yaw, 0) * m.vel).z < -1 ? -1 : 1;
                if (sp > 4.5f) Go("Correr", .16f, Mathf.Clamp(sp / 5.6f, .8f, 1.9f) * back); else if (sp > .4f) Go("Caminar", .18f, Mathf.Clamp(sp / 1.6f, .7f, 2.2f) * back); else if (land > 0) Go("Aterrizar", .05f, 1.3f); else Go("Quieto", .2f);
            }
            if (ground) air = 0;
        }
    }

    public class Boiler : Robot
    {
        public const string Id = "Caldera"; static GameObject src; static GameObject Src => src ? src : src = Resources.Load<GameObject>("Caldera/Caldera");
        BoilerMoves mv; readonly Dictionary<string, Transform> B = new Dictionary<string, Transform>(); float low, goLow, beat = -1; bool quietBeat, ready; Light glow; Transform pelvis, head, neck, waist, palm; SkinnedMeshRenderer[] skins; readonly Transform[] hip = new Transform[2], knee = new Transform[2], foot = new Transform[2];

        public static Robot Build(Fighter f, Transform body)
        {
            var o = Instantiate(Src, body); o.name = "caldera"; o.transform.localPosition = Vector3.zero; o.transform.localRotation = Quaternion.identity; var r = o.AddComponent<Boiler>(); r.me = f; r.id = Id; r.Rise(); return r;
        }
        void Rise()
        {
            foreach (var t in GetComponentsInChildren<Transform>()) B[t.name] = t; BoilerMoves.Dress(gameObject, true); skins = GetComponentsInChildren<SkinnedMeshRenderer>(); pelvis = B["joint_Pelvis_01"]; head = B["joint_Head_01"]; neck = B["joint_NeckA_01"]; waist = B["joint_TorsoA_01"]; palm = B["joint_HandLT_01"];
            for (int i = 0; i < 2; i++) { string s = i == 0 ? "LT" : "RT"; hip[i] = B["joint_Hip" + s + "_01"]; knee[i] = B["joint_Knee" + s + "_01"]; foot[i] = B["joint_Foot" + s + "_01"]; }
            glow = new GameObject("brasas").AddComponent<Light>(); glow.transform.SetParent(B["joint_TorsoC_01"], false); glow.transform.position = B["joint_TorsoC_01"].position + transform.rotation * new Vector3(0, .08f, .42f); glow.type = LightType.Point; glow.range = 3.2f; glow.color = new Color(1, .5f, .14f); glow.shadows = LightShadows.None; mv = new BoilerMoves(gameObject); ready = true;
        }
        public override Transform Head => head;
        public override Vector3 Palm => palm.position;
        public override void Snap() { if (!ready) return; low = goLow = 0; mv.Snap(); if (me.Role == 1 && !me.plain && Game.I.state != Game.State.Fight) mv.Scream(); }
        public override void Fire(WeaponDef d) { mv.Fire(d); if (!me.plain) Sfx.At("servo", head.position, .3f, me); }
        public override void Scream() => mv.Scream();

        public override void Step(float dt)
        {
            var m = me.motor; Vector3 pos = me.transform.position; bool climb = m.act >= Act.Climb && m.act <= Act.Vault && m.wallN.sqrMagnitude > .1f; transform.SetPositionAndRotation(pos, climb ? Quaternion.LookRotation(-new Vector3(m.wallN.x, 0, m.wallN.z)) : Quaternion.Euler(0, me.yaw, 0)); transform.localScale = Vector3.one;
            Bend(dt, pos, climb); mv.Step(me, dt); Noise(pos); glow.enabled = !me.FirstPerson; glow.intensity = .75f + Mathf.PerlinNoise(Time.time * 7, me.id) * .55f;
        }

        /// Encima de la animacion: se agacha bajo techos bajos y mira hacia donde apunta.
        void Bend(float dt, Vector3 pos, bool climb)
        {
            var m = me.motor; float clear = 9; if (!climb && m.act < Act.Climb && m.grounded) { Vector3 o = pos + Vector3.up * .9f; if (Physics.Raycast(o, Vector3.up, out var h, 2, Lay.WorldMask)) clear = .9f + h.distance; Vector3 v = new Vector3(m.vel.x, 0, m.vel.z); if (v.magnitude > 1 && Physics.Raycast(o + v.normalized * .8f, Vector3.up, out h, 2, Lay.WorldMask)) clear = Mathf.Min(clear, .9f + h.distance); }
            goLow = m.act < Act.Climb && m.cc.height < 1.5f ? 1 : Mathf.InverseLerp(2.3f, 1.65f, clear); low = Mathf.MoveTowards(low, goLow, dt * 5); Vector3 right = transform.right;
            if (low > .01f)
            {
                var keep = new Quaternion[2]; for (int i = 0; i < 2; i++) keep[i] = foot[i].rotation; Vector3 a = (foot[0].position + foot[1].position) / 2; for (int i = 0; i < 2; i++) { hip[i].rotation = Quaternion.AngleAxis(-62 * low, right) * hip[i].rotation; knee[i].rotation = Quaternion.AngleAxis(112 * low, right) * knee[i].rotation; }
                Vector3 d = a - (foot[0].position + foot[1].position) / 2; pelvis.position += Vector3.up * d.y + transform.forward * Vector3.Dot(d, transform.forward) * .8f; for (int i = 0; i < 2; i++) foot[i].rotation = keep[i]; waist.rotation = Quaternion.AngleAxis(34 * low, right) * waist.rotation; neck.rotation = Quaternion.AngleAxis(-26 * low, right) * neck.rotation;
            }
            if (!climb && me.stun <= 0) { float p = Mathf.Clamp(me.pitch, -50, 45); waist.rotation = Quaternion.AngleAxis(p * .22f, right) * waist.rotation; head.rotation = Quaternion.AngleAxis(p * .45f, right) * head.rotation; }
        }

        void Noise(Vector3 pos)
        {
            if (me.plain || me.Quiet) return; string n = mv.Now; var s = mv.State; if (s == null) return; if (n == "Correr" || n == "Caminar") { float b = Mathf.Floor(s.normalizedTime * 2); if (b != beat && beat >= 0) Sfx.At("paso_m", pos, n == "Correr" ? .75f : .4f, me); beat = b; } else beat = -1;
            bool q = n == "Quieto" && Mathf.Repeat(s.normalizedTime, 1) > .47f; if (q && !quietBeat) Sfx.At("servo", head.position, .4f, me); quietBeat = q; // el tiron de cuello cruje
        }

        // ---------- Al morir se deshace en piezas: la malla se reparte una sola vez por huesos grandes ----------
        public class Chunk { public string bone; public Mesh mesh; public Material[] mats; }
        static List<Chunk> chunks; static readonly HashSet<string> Big = new HashSet<string> { "joint_Head_01", "joint_TorsoC_01", "joint_TorsoA_01", "joint_Pelvis_01", "joint_ShoulderLT_01", "joint_ShoulderRT_01", "joint_ElbowLT_01", "joint_ElbowRT_01", "joint_HandLT_01", "joint_HandRT_01", "joint_HipLT_01", "joint_HipRT_01", "joint_KneeLT_01", "joint_KneeRT_01", "joint_FootLT_01", "joint_FootRT_01", "Arma" };
        public Transform Part(string n) => B[n];
        public List<Chunk> Chunks()
        {
            if (chunks != null) return chunks; chunks = new List<Chunk>();
            foreach (var r in skins)
            {
                var me0 = r.sharedMesh; var bones = r.bones; var bind = me0.bindposes; var w = me0.boneWeights; var home = new int[bones.Length]; for (int i = 0; i < bones.Length; i++) { var t = bones[i]; while (t && !Big.Contains(t.name)) t = t.parent; home[i] = System.Array.FindIndex(bones, q => q.name == (t ? t.name : "joint_Pelvis_01")); }
                Vector3[] v = me0.vertices, n = me0.normals; var tg = me0.tangents; var uv = me0.uv; var by = new Dictionary<int, List<int>[]>(); for (int s = 0; s < me0.subMeshCount; s++) { var tr = me0.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { int h = home[w[tr[i]].boneIndex0]; if (!by.TryGetValue(h, out var l)) { by[h] = l = new List<int>[me0.subMeshCount]; } (l[s] = l[s] ?? new List<int>()).AddRange(new[] { tr[i], tr[i + 1], tr[i + 2] }); } }
                foreach (var kv in by)
                {
                    var map = new Dictionary<int, int>(); var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var U = new List<Vector2>(); var M = bind[kv.Key]; var subs = new List<List<int>>(); var mats = new List<Material>();
                    for (int s = 0; s < kv.Value.Length; s++) { if (kv.Value[s] == null) continue; var o = new List<int>(); foreach (int i in kv.Value[s]) { if (!map.TryGetValue(i, out int j)) { map[i] = j = V.Count; V.Add(M.MultiplyPoint3x4(v[i])); N.Add(M.MultiplyVector(n[i]).normalized); Vector3 q = M.MultiplyVector(tg[i]).normalized; T.Add(new Vector4(q.x, q.y, q.z, tg[i].w)); U.Add(uv.Length > 0 ? uv[i] : Vector2.zero); } o.Add(j); } subs.Add(o); mats.Add(r.sharedMaterials[s]); }
                    var mesh = new Mesh { name = "pieza " + bones[kv.Key].name }; if (V.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; mesh.SetVertices(V); mesh.SetNormals(N); mesh.SetTangents(T); mesh.SetUVs(0, U); mesh.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s); mesh.RecalculateBounds(); chunks.Add(new Chunk { bone = bones[kv.Key].name, mesh = mesh, mats = mats.ToArray() });
                }
            }
            return chunks;
        }
    }

    /// Brazos de Caldera en primera persona. El origen del modelo es la camara.
    public class BoilerArms : MonoBehaviour
    {
        BoilerMoves mv; Transform palm; public Vector3 Palm => palm.position;
        public static BoilerArms Make(Transform cam)
        {
            var o = Instantiate(Resources.Load<GameObject>("Caldera/PP"), cam); o.name = "brazos de caldera"; o.transform.localPosition = Vector3.zero; o.transform.localRotation = Quaternion.identity; var a = o.AddComponent<BoilerArms>(); BoilerMoves.Dress(o, false); foreach (var t in o.GetComponentsInChildren<Transform>()) if (t.name == "joint_HandLT_01") a.palm = t; Geo.SetLayer(o.transform, Lay.View); a.mv = new BoilerMoves(o); return a;
        }
        public void Fire(WeaponDef d) => mv.Fire(d);
        public void Step(Fighter me, float dt) => mv.Step(me, dt);
    }
}