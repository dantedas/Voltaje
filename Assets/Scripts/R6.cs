using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Cuerpo R6 del jugador: seis piezas rectas con sus huesos y animaciones. Las piernas van por un lado y el torso con el arma por otro.
    public class R6 : MonoBehaviour
    {
        public enum Part { Head, Torso, ArmL, ArmR, LegL, LegR }
        static readonly string[] MeshNames = { "Head", "Torso", "Left Arm", "Right Arm", "Left Leg", "Right Leg" }, BoneNames = { "Neck", "Waist", "LeftShoulder", "RightShoulder", "LeftHip", "RightHip" };

        // ---------- Piezas en reposo, comunes a todos ----------
        static Mesh[] rigid; static Bounds[] box; static Mesh torsoSkin; static Vector3[] pLocal; static Quaternion[] qLocal; static Vector3 hipsLocal; static Quaternion hipsRot; static float headGrow;
        public static float ArmMin, ArmMax, LegLen, Wide, TorsoTall, Deep;
        public static float ArmMid => (ArmMin + ArmMax) / 2;
        public static Bounds BoxOf(int i) => box[i];
        public static bool Ready => Resources.Load<GameObject>("R6/R6");

        static void Measure(GameObject rig)
        {
            if (rigid != null) return;
            var smr = new SkinnedMeshRenderer[6]; foreach (var r in rig.GetComponentsInChildren<SkinnedMeshRenderer>()) smr[System.Array.IndexOf(MeshNames, r.name)] = r;
            var ms = new Mesh[6]; var bs = new Bounds[6]; pLocal = new Vector3[6]; qLocal = new Quaternion[6]; var toBody = new Matrix4x4[6]; var verts = new Vector3[6][];
            for (int i = 0; i < 6; i++)
            {
                toBody[i] = rig.transform.worldToLocalMatrix * smr[i].transform.localToWorldMatrix; var v = smr[i].sharedMesh.vertices; for (int k = 0; k < v.Length; k++) v[k] = toBody[i].MultiplyPoint3x4(v[k]);
                verts[i] = v; bs[i] = new Bounds(v[0], Vector3.zero); foreach (var q in v) bs[i].Encapsulate(q);
            }
            var T = bs[1]; TorsoTall = T.size.y; Wide = T.size.x; Deep = T.size.z; LegLen = bs[4].size.y; headGrow = bs[0].extents.x / .18f; var o = new Vector3[6]; var rot = new Quaternion[6];
            Matrix4x4 Bind(int i, string bone) { int b = System.Array.FindIndex(smr[i].bones, q => q.name == bone); return smr[i].sharedMesh.bindposes[b] * toBody[i].inverse; } // del cuerpo en reposo al hueso
            for (int i = 0; i < 6; i++)
            {
                var c = bs[i].center; var B = Bind(i, BoneNames[i]); float bone = B.inverse.MultiplyPoint3x4(Vector3.zero).y; rot[i] = i == 2 || i == 3 ? Quaternion.LookRotation(Vector3.down, Vector3.forward) : Quaternion.identity;
                o[i] = i == 0 ? new Vector3(c.x, bs[0].min.y, c.z) : i == 1 ? new Vector3(0, T.min.y + .09f, c.z) : i < 4 ? new Vector3(c.x, bone, c.z) : new Vector3(c.x, bs[i].max.y, c.z);
                pLocal[i] = B.MultiplyPoint3x4(o[i]); qLocal[i] = B.rotation * rot[i];
                var P = Matrix4x4.TRS(o[i], rot[i], Vector3.one).inverse; var full = P * toBody[i]; var src = smr[i].sharedMesh; var n = src.normals; var t = src.tangents; var vv = new Vector3[verts[i].Length];
                for (int k = 0; k < vv.Length; k++) { vv[k] = P.MultiplyPoint3x4(verts[i][k]); n[k] = full.MultiplyVector(n[k]).normalized; if (t.Length > 0) { Vector3 d = full.MultiplyVector(t[k]).normalized; t[k] = new Vector4(d.x, d.y, d.z, t[k].w); } }
                var m = new Mesh { name = "r6 " + MeshNames[i] }; m.vertices = vv; m.normals = n; if (t.Length > 0) m.tangents = t; m.uv = src.uv; m.triangles = src.triangles; m.RecalculateBounds(); if (t.Length == 0) Geo.Tan(m); ms[i] = m;
                if (i == 1)
                {
                    // El torso se dobla: guarda su forma en reposo para que el dibujo del traje no resbale.
                    torsoSkin = Instantiate(src); torsoSkin.name = "r6 torso"; torsoSkin.SetUVs(1, new List<Vector3>(vv)); torsoSkin.SetUVs(2, new List<Vector3>(n)); var tg = m.tangents; var l = new List<Vector3>(); foreach (var q in tg) l.Add(q); torsoSkin.SetUVs(3, l);
                    var H = Bind(1, "TorsoBase"); hipsLocal = H.MultiplyPoint3x4(new Vector3(0, T.min.y + .07f, c.z)); hipsRot = H.rotation;
                }
            }
            ArmMin = ms[2].bounds.min.z; ArmMax = ms[2].bounds.max.z; box = new Bounds[6]; for (int i = 0; i < 6; i++) box[i] = ms[i].bounds; rigid = ms;
        }

        /// Pone una pieza rigida con su color. half: 0 entera, 1 mitad de arriba, 2 mitad de abajo.
        public static void Dress(Transform t, Part part, Color suit, Color tint, int half = 0, float drop = 0, bool shell = true)
        {
            int i = (int)part; bool arm = part == Part.ArmL || part == Part.ArmR, leg = part >= Part.LegL; var r = new GameObject("ropa").transform; r.SetParent(t, false); r.localPosition = Vector3.down * drop;
            if (half > 0) { if (arm) { r.localScale = new Vector3(1, 1, .5f); r.localPosition = new Vector3(0, 0, half == 1 ? ArmMin * .5f : -ArmMin * .5f); } else if (leg) r.localScale = new Vector3(1, .5f, 1); }
            var mat = part == Part.Head ? Anatomy.Fin(Anatomy.Tone(suit), 0, .38f, 0) : leg ? Anatomy.Legs(suit) : Anatomy.Cloth(suit);
            if (shell) Geo.Make("ropa", rigid[i], mat, r, Vector3.zero, Vector3.zero, Vector3.one);
            var b = box[i];
            if (part == Part.Head) { var f = new GameObject("ropa").transform; f.SetParent(r, false); f.localScale = new Vector3(headGrow, b.size.y / .35f, headGrow); f.localPosition = new Vector3(0, -.025f * b.size.y / .35f, 0); Anatomy.Face(f, Anatomy.Tone(suit), tint); }
            else if (part == Part.Torso && Anatomy.Kit != null) Anatomy.Outfit(r, b, tint);
            else if (part == Part.Torso) { Anatomy.Bolt(r, new Vector3(0, b.max.y - .25f, b.max.z + .003f), tint, 1.25f); Anatomy.Bolt(r, new Vector3(0, b.max.y - .27f, b.min.z - .003f), tint, 1.9f); }
            var kit = Anatomy.Kit; if (kit != null && half != 1)
            {
                // Manos al aire (y antebrazo si la manga es corta) y botas
                if (arm) { float len = kit.kit == "sanitario" || kit.kit == "mono" || kit.kit == "camisa" || kit.kit == "polera" || kit.kit == "franjas" || kit.kit == "y2k" ? .3f : .11f; if (Anatomy.Gloved) Geo.Make("ropa", Geo.Box(new Vector3(b.size.x + .016f, b.size.y + .016f, .15f), .02f), Anatomy.Palm(suit), r, new Vector3(b.center.x, b.center.y, ArmMax + .008f - .075f), Vector3.zero, Vector3.one); Geo.Make("ropa", Geo.Box(new Vector3(b.size.x + .004f, b.size.y + .004f, len), .02f), Anatomy.Fin(Anatomy.Tone(suit), 0, .34f, 0), r, new Vector3(b.center.x, b.center.y, ArmMax + .002f - len / 2), Vector3.zero, Vector3.one); }
                else if (leg) Geo.Make("ropa", Geo.Box(new Vector3(b.size.x + .012f, .17f, b.size.z + .014f), .02f), Anatomy.Shoe, r, new Vector3(b.center.x, b.min.y + .084f, b.center.z + .003f), Vector3.zero, Vector3.one);
            }
            bool wide = arm && Anatomy.Loose; if (wide && half < 2) Anatomy.Baggy(r, b, ArmMin, ArmMax); if (leg && half < 2) Anatomy.Baggies(r, b, suit, part == Part.LegL ? -1 : 1);
            if (arm && half < 2) Geo.Make("ropa", Geo.Box(new Vector3(b.size.x + (wide ? .07f : .01f), b.size.y + (wide ? .075f : .01f), .04f), .006f), kit != null ? Anatomy.Rag(tint * .55f) : Mats.Solid(tint, 0, .12f), r, new Vector3(b.center.x, b.center.y, ArmMin + .22f), Vector3.zero, Vector3.one);
        }

        // ---------- Uno por luchador ----------
        public Transform Hips, Torso, Head, ArmL, ArmR, LegL, LegR, Hand; Transform root, trunk, waist, neck, shL, shR, hpL, hpR; Quaternion rq, tq, wq, nq, lq, rrq, hlq, hrq; Animation anim; public Renderer Skin;
        readonly Dictionary<string, AnimationState> st = new Dictionary<string, AnimationState>(); readonly List<AnimationState> low = new List<AnimationState>(), hold = new List<AnimationState>(), act = new List<AnimationState>();
        AnimationState doing; float doEnd, side, landT, airT; bool ground = true, second, snap = true; string kind = ""; Fighter me;

        public static R6 Make(Fighter f, Transform body, Color suit, Color tint)
        {
            var o = Instantiate(Resources.Load<GameObject>("R6/R6"), body); o.name = "r6"; var r = o.AddComponent<R6>(); Measure(o); r.Setup(f, suit, tint); return r;
        }

        void Setup(Fighter f, Color suit, Color tint)
        {
            me = f; var all = new Dictionary<string, Transform>(); foreach (var t in GetComponentsInChildren<Transform>()) all[t.name] = t;
            root = all["Root"]; trunk = all["TorsoBase"]; waist = all["Waist"]; neck = all["Neck"]; shL = all["LeftShoulder"]; shR = all["RightShoulder"]; rq = root.localRotation; tq = trunk.localRotation; wq = waist.localRotation; nq = neck.localRotation; lq = shL.localRotation; rrq = shR.localRotation; hpL = all["LeftHip"]; hpR = all["RightHip"]; hlq = hpL.localRotation; hrq = hpR.localRotation;
            var twin = new List<AnimationState>(); var pr = new Transform[6];
            for (int i = 0; i < 6; i++)
            {
                var p = pr[i] = new GameObject("pieza " + BoneNames[i]).transform; p.SetParent(all[BoneNames[i]], false); p.localPosition = pLocal[i]; p.localRotation = qLocal[i]; Dress(p, (Part)i, suit, tint, 0, 0, i != 1);
            }
            Hips = new GameObject("pieza cadera").transform; Hips.SetParent(trunk, false); Hips.localPosition = hipsLocal; Hips.localRotation = hipsRot;
            Head = pr[0]; Torso = pr[1]; ArmL = pr[2]; ArmR = pr[3]; LegL = pr[4]; LegR = pr[5]; Hand = all["Arma"];
            foreach (var s in GetComponentsInChildren<SkinnedMeshRenderer>())
                if (s.name == "Torso") { s.sharedMesh = torsoSkin; s.sharedMaterial = Anatomy.Cloth(suit); s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; Skin = s; } else s.enabled = false;
            // Zonas de impacto: brazos y cabeza sobresalen de la capsula.
            void Zone(Transform p, Vector3 c, Vector3 z) { var b = new GameObject("zona").AddComponent<BoxCollider>(); b.transform.SetParent(p, false); b.center = c; b.size = z; b.isTrigger = true; }
            Zone(Head, box[0].center, box[0].size); Zone(Torso, new Vector3(0, box[1].center.y + .02f, 0), new Vector3(Wide * 1.9f, box[1].size.y - .1f, Deep));

            anim = GetComponent<Animation>(); anim.playAutomatically = false; anim.Stop(); anim.cullingType = AnimationCullingType.AlwaysAnimate;
            foreach (AnimationState s in anim)
            {
                string n = s.name; int k = n.LastIndexOf('|'); if (k >= 0) n = n.Substring(k + 1); if (n.StartsWith("__") || st.ContainsKey(n)) continue; st[n] = s; s.weight = 0; s.enabled = false;
                bool up = n.StartsWith("Apuntar") || n.StartsWith("Llevar"), a = n.StartsWith("AsesinoA") || n.StartsWith("AsesinoJ") || n.StartsWith("AsesinoR") || n == "VendarseUnBrazo" || n.StartsWith("AsesinoL") || n.StartsWith("AsesinoS") || n.StartsWith("Atacar") || n.StartsWith("Disparar") || n.StartsWith("Recargar") || n.StartsWith("Girar") || n == "Vendarse" || n == "Inyectarse";
                if (up || a) { s.layer = a ? 2 : 1; s.AddMixingTransform(trunk, true); (a ? act : hold).Add(s); } else low.Add(s);
                if (a && n.StartsWith("Asesino")) twin.Add(s); s.wrapMode = up || !a && n != "Agacharse" && n != "Deslizarse" && n != "Saltar" && n != "Aterrizar" && n != "Trepar" && n != "DobleSalto" && n != "Pasavallas" && n != "PresaRecibeHacha" && n != "SaltarAtras" && n != "Voltereta" ? WrapMode.Loop : WrapMode.ClampForever;
            }
            // Copia de cuerpo entero de los golpes del asesino: si ataca parado, tambien mueve las piernas.
            foreach (var s in twin) { string n = s.name.Substring(s.name.LastIndexOf('|') + 1) + "#"; anim.AddClip(s.clip, n); var c = anim[n]; c.wrapMode = WrapMode.ClampForever; c.weight = 0; c.enabled = false; st[n] = c; low.Add(c); }
        }

        /// Cambia la ropa por otro modelo con los mismos huesos.
        Costumes look; float twT = 2, twK, twA, twB, lunge, gaitK;
        public void Costume(GameObject src, Material mat, string who = "")
        {
            var all = new Dictionary<string, Transform>(); foreach (var t in GetComponentsInChildren<Transform>()) all[t.name] = t; foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            var o = Instantiate(src, transform); o.name = "disfraz"; var an = o.GetComponent<Animation>(); if (an) Destroy(an);
            foreach (var s in o.GetComponentsInChildren<SkinnedMeshRenderer>()) { var bs = s.bones; for (int i = 0; i < bs.Length; i++) if (bs[i] && all.TryGetValue(bs[i].name, out var b)) bs[i] = b; s.bones = bs; if (s.rootBone && all.TryGetValue(s.rootBone.name, out var rb)) s.rootBone = rb; s.sharedMaterial = mat; s.updateWhenOffscreen = true; s.quality = SkinQuality.Bone4; if (s.name == MeshNames[0] && Costumes.OwnHead(who)) { s.enabled = false; s.gameObject.SetActive(false); } }
            look = Costumes.Build(who, this);
        }

        /// Forma de moverse de cada familia: los animatronicos van a tirones y encorvados; los de terror se balancean y ladean la cabeza.
        void Haunt(float dt, float sp, Vector3 right, Vector3 up)
        {
            float t = Time.time + me.id * 3.1f; gaitK = Mathf.MoveTowards(gaitK, Mathf.Clamp01(sp / 6), dt * 4); bool hit = doing != null && doing == st["AsesinoAtacar"]; lunge = Mathf.MoveTowards(lunge, hit ? 1 : 0, dt * (hit ? 9 : 3.2f)); Vector3 fwd = transform.forward;
            if (look.machine)
            {
                twT -= dt; if (twT <= 0) { twT = twK > 0 ? Random.Range(1.6f, 4.5f) : Random.Range(.1f, .3f); twK = twK > 0 ? 0 : 1; twA = Random.Range(-26f, 26f); twB = Random.Range(-32f, 32f); }
                float step = Mathf.Floor(t * 11) / 11, jit = (Mathf.PerlinNoise(step * 7, 3) - .5f) * 5; waist.rotation = Quaternion.AngleAxis(4 + gaitK * 6 + lunge * 8, right) * waist.rotation;
                neck.rotation = Quaternion.AngleAxis(-gaitK * 9 - lunge * 10 + jit, right) * Quaternion.AngleAxis(twK * twA + jit, fwd) * Quaternion.AngleAxis(twK * twB, up) * neck.rotation; shL.rotation = Quaternion.AngleAxis(gaitK * 16 + jit * .8f, right) * shL.rotation;
                if (look.glow) look.glow.intensity = Mathf.PerlinNoise(step * 5, 9) > .3f ? .8f : .12f;
            }
            else
            {
                float slow = Mathf.Sin(t * .7f), br = Mathf.Sin(t * 1.9f); waist.rotation = Quaternion.AngleAxis(2 + br * .7f + gaitK * 4 + lunge * 7, right) * Quaternion.AngleAxis(slow * 1.6f, fwd) * waist.rotation;
                neck.rotation = Quaternion.AngleAxis(-gaitK * 5 - lunge * 8, right) * Quaternion.AngleAxis(Mathf.SmoothStep(-1, 1, slow * .5f + .5f) * 15, fwd) * neck.rotation; if (look.glow) look.glow.intensity = .6f + br * .2f;
            }
            if (look.glow) look.glow.enabled = !me.FirstPerson; if (look.jaw) { float near = 0; if (me.Role == 1) foreach (var f in Game.I.fighters) if (f.alive && f.Role == 2 && (f.transform.position - transform.position).sqrMagnitude < 36) near = 1; float o = Mathf.Max(lunge, near * (.45f + .3f * Mathf.Sin(t * 13)), twK * .4f * (look.machine ? 1 : 0)); look.jaw.localRotation = Quaternion.Euler(Mathf.Lerp(look.jawRest, look.jawOpen, o), 0, 0); }
        }
        public void Catch(float from) { throwT = 0; Do("AsesinoAtraparHacha", from, 1, 1); }

        public static Quaternion Grip(WeaponDef d) => !d.killer && (d.id == "tala" || d.id == "mazo") ? Quaternion.Euler(0, 0, -90) : Quaternion.identity; // el filo mira hacia donde barre la guadaña
        /// Tramo de la animacion que se reproduce: el daño entra al pulsar, asi que arranca justo antes del golpe.
        public static void Swing(string kind, float gap, float len, ref bool second, out float from, out float to, out float speed)
        {
            float hit = kind == "Cuchillo" ? .36f : kind == "Karambit" ? (second ? .6f : .3f) : kind == "Espada" ? .4f : kind == "Guadana" ? .48f : kind == "Asesino" ? .36f : kind == "AsesinoR6" || kind == "Caldera" ? .52f : kind == "Machete" ? (second ? .62f : .3f) : .42f; to = kind == "Karambit" && !second ? .55f : kind == "Machete" && !second ? .5f : 1; if (kind == "Karambit" || kind == "Machete") second = !second; from = Mathf.Max(0, hit - .13f / len); speed = Mathf.Clamp((to - from) * len / Mathf.Max(.1f, gap * .95f), 1, 2.6f);
        }
        public static string KindOf(WeaponDef d) => d.anim != "" ? d.anim : d.killer ? "Asesino" : d.slot == 0 ? "Rifle" : d.slot != 2 ? "Pistola" : d.id == "garras" ? "Cuchillo" : d.id == "colmillo" ? "Karambit" : d.id == "segadora" || d.id == "mazo" || d.id == "tala" ? "Guadana" : d.id == "rugido" ? "Motosierra" : d.id == "aguijon" ? "Lanza" : "Espada";

        /// Coloca el arma recien construida en la mano.
        public void Hold(WeaponDef d, Transform w)
        {
            kind = KindOf(d); weapon = w; second = false; Guns.Seat(d, w, d.slot == 3 && !d.killer ? new Vector3(0, .05f, .16f) : Vector3.zero); if (throwT > 0) return; doing = null;
            if (d.id == "colmillo" && !snap) Do("GirarKarambit", 0, 1.7f, 1);
        }
        int held; Transform prop; void Hold2(int k) { if (held == k) return; held = k; if (prop) Destroy(prop.gameObject); prop = k > 0 ? Props.Care(k, Hand, Lay.Fighter, !me.FirstPerson) : null; }
        Transform weapon; float throwT, shotAt = -9, dj; int jumps; bool draw;
        /// Tumbado en el suelo, sin piernas.
        public bool Prone { get; private set; }
        public void Snap() { Prone = false; snap = true; doing = null; ground = true; landT = airT = side = throwT = dj = 0; draw = false; shotAt = -9; }

        void Do(string n, float from, float speed, float to) { if (!st.TryGetValue(n, out var s)) return; if (doing != s) foreach (var q in act) if (q != s) { q.enabled = false; q.weight = 0; } doing = s; doEnd = to; s.enabled = true; s.weight = 1; s.normalizedTime = from; s.speed = speed; }

        public void Fire(WeaponDef d)
        {
            if (d.kind == Kind.Heal) return; float gap = 60 / d.rpm; shotAt = Time.time; if (d.kind == Kind.Throw) { Do("AsesinoLanzarHacha", .42f, 1.4f, 1); throwT = .32f; draw = false; return; }
            if (d.kind != Kind.Melee) { string n = kind == "Rifle" ? "Disparar" : "DispararPistola"; Do(n, 0, Mathf.Max(1, .25f / gap), 1); return; }
            bool mch = d.id == "machete"; string a = mch ? "AsesinoAtacarMachete" : kind == "Asesino" ? "AsesinoAtacar" : "Atacar" + kind; if (!st.TryGetValue(a, out var s)) return;
            if (kind == "Motosierra") { if (doing == s && s.normalizedTime < .8f && s.normalizedTime > .3f) return; Do(a, doing == s && s.normalizedTime < .98f ? .46f : .34f, 1, 1); return; }
            Swing(mch ? "Machete" : kind == "Asesino" ? "AsesinoR6" : kind, gap, s.length, ref second, out float from, out float to, out float speed); Do(a, from, speed, to);
        }

        void Update() { if (Time.deltaTime > 0) Rest(); }
        void Rest() { root.localRotation = rq; trunk.localRotation = tq; waist.localRotation = wq; neck.localRotation = nq; shL.localRotation = lq; shR.localRotation = rrq; hpL.localRotation = hlq; hpR.localRotation = hrq; }

        static void Blend(List<AnimationState> l, AnimationState on, float k)
        {
            foreach (var s in l) { float w = Mathf.MoveTowards(s.enabled ? s.weight : 0, s == on ? 1 : 0, k); bool e = w > 0; if (e && !s.enabled) { s.enabled = true; if (s == on) s.time = 0; } s.weight = w; if (!e && s.enabled) s.enabled = false; }
        }

        /// Lo llama el luchador cada fotograma, despues de que la animacion haya movido los huesos.
        public void Step(float dt)
        {
            var m = me.motor; var arms = me.arms; if (arms.slots[arms.cur] == null) return; Vector3 lv = Quaternion.Inverse(transform.rotation) * m.vel; float sp = m.FlatSpeed, pitch = me.pitch;
            var act = m.act; bool wall = act == Act.WallL || act == Act.WallR, stuck = me.stuckAxe, hooked = me.heldBy || me.hooked && me.hooked.st == Hook.St.Pull, crawl = !hooked && me.Legs == 0 && Time.time > shotAt + (me.Crawling ? .6f : 1.6f) && arms.reloadLeft <= 0 && arms.aim < .1f && me.care == 0, limp = me.wounded, full = act >= Act.Climb || stuck || hooked || crawl || m.ceil || wall && Time.time > shotAt + .5f && arms.aim < .1f && arms.reloadLeft <= 0; if (me.Mirror && wall) act = act == Act.WallL ? Act.WallR : Act.WallL;
            // ---- piernas
            string n; float rate = 1, turn = 0; bool lowBody = m.cc.height < 1.5f;
            if (m.grounded && !ground && airT > .25f && sp < 4) landT = .3f; airT = m.grounded ? 0 : airT + dt; landT -= dt;
            dj -= dt; if (jumps != m.doubles) { jumps = m.doubles; dj = snap ? 0 : .36f; }
            Prone = crawl; string gonePart = LegL.gameObject.activeSelf ? "Derecha" : "Izquierda"; if (m.Swimming) { n = m.Under ? sp > .6f ? "Bucear" : "BucearQuieto" : sp > .6f ? "Nadar" : "Flotar"; act = Act.None; } else if (hooked) { n = "PresaEnganchada"; act = Act.None; } else if (stuck && act < Act.Mantle) { n = me.stuckT > 0 ? "PresaRecibeHacha" : "PresaConHacha"; act = Act.None; }
            else if (act != Act.None) { n = act == Act.Roll ? "Voltereta" : act == Act.Back ? "SaltarAtras" : act == Act.WallL ? "CorrerParedIzquierda" : act == Act.WallR ? "CorrerParedDerecha" : act == Act.Climb ? "Escalar" : act == Act.Mantle ? "Trepar" : "Pasavallas"; rate = wall ? 1.4f : act == Act.Climb ? Mathf.Clamp(m.vel.y * .42f, -2, 2.2f) : 0; }
            else if (m.ceil) { n = "Escalar"; rate = sp > .3f ? Mathf.Clamp(sp * .4f, .8f, 3) : .12f; }
            else if (me.Legs == 0) { bool go = sp > .5f; n = !crawl ? "Quieto" : go ? "Arrastrarse" : "ArrastrarseQuieto"; rate = crawl && go ? Mathf.Clamp(sp / .85f, .8f, 2.6f) : 1; }
            else if (me.Legs == 1 && m.grounded && !lowBody) { n = (sp > .5f ? "SaltarSinPierna" : "QuietoSinPierna") + gonePart; rate = sp > .5f ? Mathf.Clamp(sp / 1.9f, .9f, 2.3f) : 1; }
            else if (lowBody && m.sliding) n = "Deslizando"; else if (lowBody) { n = sp > .6f ? "AgachadoCaminar" : "Agachado"; rate = sp > .6f ? sp * .55f : 1; }
            else if (!m.grounded && airT > .06f) { var j = st["Saltar"]; if (ground || airT < .12f && !j.enabled) j.normalizedTime = .3f; n = dj > 0 ? "DobleSalto" : m.vel.y > 1 && airT < .3f ? "Saltar" : "Cayendo"; }
            else if (landT > 0) n = "Aterrizar"; else if (sp < .5f) n = "Quieto"; else if (limp) { n = "PresaCaminarHerida"; rate = Mathf.Clamp(sp * .36f, .9f, 2.4f); } else if (sp < 4.2f) { n = "Caminar"; rate = Mathf.Max(.7f, sp * .52f); } else { n = "Correr"; rate = Mathf.Clamp(sp * .15f, .8f, 1.9f); }
            if (m.grounded || airT > .06f) ground = m.grounded;
            if (kind == "Asesino") n = n == "Quieto" ? "AsesinoQuieto" : n == "Caminar" ? "AsesinoCaminar" : n == "Correr" ? "AsesinoCorrer" : n; if (kind == "Asesino" && n == "AsesinoCorrer") rate = Mathf.Clamp(sp * .19f, .9f, 2.1f); else if (n == "AsesinoCaminar") rate = Mathf.Clamp(sp * .62f, .8f, 2.4f);
            // Parado, el golpe es de cuerpo entero
            string both = null; if (doing != null && sp < .6f && m.grounded && !full && (n == "AsesinoQuieto" || n == "Quieto")) { both = doing.name.Substring(doing.name.LastIndexOf('|') + 1) + "#"; if (st.ContainsKey(both)) { n = both; rate = 0; } else both = null; }
            if ((m.grounded || wall || m.Swimming) && !m.sliding && sp > .5f) { turn = Mathf.Atan2(lv.x, lv.z) * Mathf.Rad2Deg; if (Mathf.Abs(turn) > 100) { turn -= 180 * Mathf.Sign(turn); rate = -rate; } turn = Mathf.Clamp(turn, -65, 65); }
            var g = st[n]; g.speed = rate; if (rate < 0 && g.time <= 0) g.time = g.length; if ((n == "Aterrizar" || n == "DobleSalto" || n == "PresaRecibeHacha") && !g.enabled) g.time = 0; Blend(low, g, snap ? 1 : dt * (act != Act.None ? 14 : n == "Deslizando" ? 12 : 8)); if (act >= Act.Mantle) g.normalizedTime = m.actK; if (both != null) g.normalizedTime = doing.normalizedTime; if (hooked) g.normalizedTime = me.heldBy ? Mathf.Repeat(Time.time * .8f, 1) : me.hooked.Beat;
            // ---- torso y arma
            var gs = Game.I.state; bool calm = gs == Game.State.Lobby || gs == Game.State.Menu, gun = kind == "Rifle" || kind == "Pistola"; string h = gun && !calm ? (kind == "Rifle" ? "Apuntar" : "ApuntarPistola") : "Llevar" + kind; Blend(hold, full || m.Swimming || kind == "Asesino" ? null : st[h], snap ? 1 : dt * (full ? 14 : 10)); if (full && throwT <= 0) doing = null;
            if (throwT > 0) { throwT -= dt; if (throwT <= 0 && draw && !full) { draw = false; Do("AsesinoSacarHacha", .22f, 1.7f, 1); } }
            Hold2(me.care); if (weapon) { bool seen = !m.Swimming && act < Act.Climb && !stuck && !crawl && me.care == 0 && !hooked && !(me.axe && arms.D.id == "tala" && arms.D.killer) && !(act == Act.WallR && full) && throwT <= 0 && !(doing == st["AsesinoSacarHacha"] && doing.normalizedTime < .4f); if (weapon.gameObject.activeSelf != seen) weapon.gameObject.SetActive(seen); }
            if (me.care > 0 && !full) { string cn = me.care == 1 ? (me.Arms == 1 ? "VendarseUnBrazo" : "Vendarse") : "Inyectarse"; var s = st[cn]; if (doing != s) Do(cn, 0, 0, 2); s.normalizedTime = Mathf.Clamp01(me.careT / Fighter.CareLen(me.care)); }
            else if (me.chain && !full) { var ch = me.chain; string cn = ch.st == Hook.St.Pull ? "AsesinoJalarCadena" : ch.st == Hook.St.Back ? "AsesinoRecogerCadena" : "AsesinoLanzarCadena"; var s = st[cn]; if (doing != s) Do(cn, 0, 0, 2); s.normalizedTime = ch.st == Hook.St.Pull ? ch.Beat : ch.st == Hook.St.Back ? ch.BackAt : ch.ThrowAt; }
            else if (gun && !full && arms.reloadLeft > 0 && arms.D.mag > 1) { string rn = kind == "Rifle" ? "Recargar" : "RecargarPistola"; var s = st[rn]; if (doing != s) Do(rn, 0, 0, 2); s.normalizedTime = Mathf.Clamp01(1 - arms.reloadLeft / arms.D.reload); } else if (doing != null && doEnd > 1.5f) { doing.enabled = false; doing = null; }
            if (doing != null && doEnd < 1.5f && doing.normalizedTime >= doEnd - .01f) { float w = doing.weight - dt * 9; doing.speed = 0; if (w <= 0) { doing.enabled = false; doing = null; } else doing.weight = w; }
            if (doing == null) foreach (var s in this.act) if (s.enabled) { s.weight -= dt * 9; if (s.weight <= 0) s.enabled = false; }
            if (snap || dt <= 0) { Rest(); anim.Sample(); snap = false; }
            // ---- direccion y punteria
            side = Mathf.LerpAngle(side, turn, 1 - Mathf.Exp(-12 * dt)); Vector3 up = transform.up, right = transform.right;
            root.rotation = Quaternion.AngleAxis(side, up) * root.rotation; trunk.rotation = Quaternion.AngleAxis(-side * (full ? 0 : .85f), up) * trunk.rotation;
            if (this.look != null && !crawl && !m.ceil && act < Act.Climb) Haunt(dt, m.grounded ? sp : 0, right, up);
            Limp(dt, sp, full, up); if (full || m.Swimming) { coverK = 0; return; } float look = calm ? pitch * .3f : pitch, lean = m.Dashing ? 14 : 0; right = transform.right;
            waist.rotation = Quaternion.AngleAxis(look * .3f + lean, right) * waist.rotation; float arm = look * (gun ? .7f : .35f) - lean; shL.rotation = Quaternion.AngleAxis(arm, right) * shL.rotation; shR.rotation = Quaternion.AngleAxis(arm, right) * shR.rotation; neck.rotation = Quaternion.AngleAxis(look * .45f - lean, right) * neck.rotation; Cover(dt, right, up);
        }

        // ---------- Heridas ----------
        float coverK, limpK, legWas, bentK; int coverPart = -1;
        /// Cojea del lado herido: apoya poco esa pierna, se hunde y se vuelca al pisar con ella.
        void Limp(float dt, float sp, bool full, Vector3 up)
        {
            int c = me.cuts >> 4 & 3; if (me.Mirror) c = c >> 1 | (c & 1) << 1; bool on = c != 0 && !full && me.Legs == 2 && me.motor.grounded && !me.motor.sliding; Vector3 right = transform.right, fwd = transform.forward; bool l = c == 1 || c == 3 && Mathf.Sin(Time.time * 7) > 0; var hip = l ? hpL : hpR; var leg = l ? LegL : LegR; float o = l ? -1 : 1, a = Vector3.SignedAngle(up, leg.up, right), v = Mathf.DeltaAngle(legWas, a); legWas = a;
            float go = on ? Mathf.Clamp01(sp / 2) : 0; limpK = Mathf.MoveTowards(limpK, go * (v > 0 ? 1 : .12f), dt * 7); bentK = Mathf.MoveTowards(bentK, on ? 1 : 0, dt * 4); me.dipBody = .055f * limpK; if (bentK <= 0) return;
            hip.rotation = Quaternion.AngleAxis(-a * .5f * go, right) * hip.rotation; if (go < .3f) hip.rotation = Quaternion.AngleAxis(-9 * bentK, right) * Quaternion.AngleAxis(o * 5 * bentK, fwd) * hip.rotation; // de pie, descarga la pierna mala
            trunk.rotation = Quaternion.AngleAxis(-o * (limpK * 9 - 2.5f * bentK), fwd) * Quaternion.AngleAxis(5 * bentK + limpK * 7, right) * trunk.rotation; neck.rotation = Quaternion.AngleAxis(o * limpK * 6, fwd) * Quaternion.AngleAxis(-4 * bentK - limpK * 5, right) * neck.rotation;
        }

        /// La mano libre aprieta la herida; al vendarse da vueltas alrededor.
        void Cover(float dt, Vector3 right, Vector3 up)
        {
            int part = me.Covering(); bool work = me.care == 1; if (part >= 0) coverPart = part; if (coverPart < 0) return; if (work && (coverPart == 7 || coverPart == 8)) { coverK = 0; return; } bool L = ArmL.gameObject.activeSelf, R = ArmR.gameObject.activeSelf; Transform hurt = coverPart == 2 || coverPart == 3 ? me.Shown(coverPart - 2) : null; bool useR = !L || hurt == ArmL || work && R && hurt != ArmR || R && me.Arms == 2 && coverPart == 5; if (useR && !R || !useR && !L || !useR && hurt == ArmL || useR && hurt == ArmR) { coverK = 0; return; }
            bool fight = doing != null && !work || Time.time < shotAt + .6f; coverK = Mathf.MoveTowards(coverK, part >= 0 && !(useR && fight) ? 1 : 0, dt * 5); if (coverK <= 0) { if (part < 0) coverPart = -1; return; } float k = Mathf.SmoothStep(0, 1, coverK), low = coverPart == 4 || coverPart == 5 ? 1 : 0, t = Time.time;
            float bow = low > 0 ? 36 : coverPart == 0 ? 13 : coverPart == 6 ? 5 : 8; waist.rotation = Quaternion.AngleAxis((bow + Mathf.Sin(t * 2.6f) * 1.6f) * k, right) * Quaternion.AngleAxis((useR ? 9 : -9) * k * (coverPart == 6 ? .3f : 1), up) * waist.rotation; neck.rotation = Quaternion.AngleAxis(-bow * .55f * k, right) * neck.rotation;
            if (hurt) { var hs = hurt == ArmL ? shL : shR; float si = hurt == ArmL ? 1 : -1; Vector3 to = (right * si * .82f + transform.forward * .5f - up * .34f).normalized; hs.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(hurt.forward, to), k * (fight && hurt == ArmR ? 0 : 1)) * hs.rotation; } // recoge el brazo herido contra el pecho
            Vector3 g = me.Spot(coverPart, out var n) + n * (coverPart == 6 ? .15f : .175f); var sh = useR ? shR : shL; var arm = useR ? ArmR : ArmL; if (work) { float a = t * 9; g += up * (Mathf.Sin(a) * .09f) + Vector3.Cross(n, up) * (Mathf.Cos(a) * .09f); } else g += up * (Mathf.Sin(t * 5.2f) * .006f);
            if (coverPart == 1) g += right * (useR ? .1f : -.1f); var q0 = sh.rotation; for (int i = 0; i < 5; i++) sh.rotation = Quaternion.FromToRotation(arm.forward, (g - arm.position).normalized) * sh.rotation; sh.rotation = Quaternion.Slerp(q0, sh.rotation, k); if (useR && weapon && !work && k > .5f && weapon.gameObject.activeSelf) weapon.gameObject.SetActive(false);
        }
    }
}
