using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Brazos R6 en primera persona. El origen del modelo es la camara y el arma va en el hueso "Arma".
    public class Hands : MonoBehaviour
    {
        public static bool Ready => Cfg.Straight && Resources.Load<GameObject>("R6/PP");
        public Transform Hand; public string key = "";
        readonly Dictionary<string, AnimationState> st = new Dictionary<string, AnimationState>(); readonly List<Renderer> arms = new List<Renderer>();
        Animation anim; AnimationState left; MaterialPropertyBlock block; Transform weapon; string kind = "", cur = ""; float busy, throwT; bool second, hidden;

        public static Hands Make(Transform cam, Color suit, string key)
        {
            var o = Instantiate(Resources.Load<GameObject>("R6/PP"), cam); o.name = "brazos"; o.transform.localPosition = Vector3.zero; o.transform.localRotation = Quaternion.identity;
            var h = o.AddComponent<Hands>(); h.key = key; h.Setup(suit); return h;
        }

        void Setup(Color suit)
        {
            Transform shL = null; foreach (var t in GetComponentsInChildren<Transform>()) { if (t.name == "Arma") Hand = t; if (t.name == "LeftShoulder") shL = t; }
            block = new MaterialPropertyBlock();
            foreach (var s in GetComponentsInChildren<SkinnedMeshRenderer>()) { s.sharedMesh = Rest(s.sharedMesh); s.sharedMaterial = Anatomy.Cloth(suit); s.updateWhenOffscreen = true; s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; arms.Add(s); }
            Soak(0); anim = GetComponent<Animation>(); anim.playAutomatically = false; anim.Stop(); anim.cullingType = AnimationCullingType.AlwaysAnimate;
            foreach (AnimationState s in anim)
            {
                string n = s.name; int k = n.LastIndexOf('|'); if (k >= 0) n = n.Substring(k + 1); if (n.StartsWith("__") || st.ContainsKey(n)) continue; st[n] = s;
                bool loop = n.EndsWith("Nadar") || n.EndsWith("Flotar") || n.EndsWith("Bucear") || n.EndsWith("Quieto") || n.EndsWith("Mira") && !n.Contains("Disparar") || n.EndsWith("Caminar") || n.EndsWith("Correr") || n.EndsWith("Escalar") || n.EndsWith("CaminarHerida") || n.Contains("CorrerPared") || n.EndsWith("Arrastrarse") || n.EndsWith("Enganchada") || n.EndsWith("JalarCadena"); s.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            }
            // Con la pared a la izquierda, esa mano la toca y la derecha sigue con el arma.
            left = st["PP_Manos_CorrerParedIzquierda"]; left.layer = 1; left.AddMixingTransform(shL, true); left.weight = 0; left.enabled = false; Geo.SetLayer(transform, Lay.View);
        }

        /// Guarda la forma en reposo para que el dibujo del traje no resbale al mover o estirar el brazo.
        static readonly Dictionary<Mesh, Mesh> rests = new Dictionary<Mesh, Mesh>();
        static Mesh Rest(Mesh src)
        {
            if (rests.TryGetValue(src, out var m)) return m; m = Instantiate(src); if (m.tangents.Length == 0) m.RecalculateTangents();
            m.SetUVs(1, new List<Vector3>(m.vertices)); m.SetUVs(2, new List<Vector3>(m.normals)); var l = new List<Vector3>(); foreach (var q in m.tangents) l.Add(q); m.SetUVs(3, l); return rests[src] = m;
        }

        public void Soak(float k) { block.Clear(); block.SetFloat("_Rest", 1); block.SetFloat("_Soak", k); foreach (var a in arms) a.SetPropertyBlock(block); }

        AnimationState Go(string n, float fade, float from = -1, float speed = 1)
        {
            if (!st.TryGetValue(n, out var s)) return null; if (cur != n || !s.enabled) { anim.CrossFade(s.name, fade); if (from < 0) s.time = 0; cur = n; } if (from >= 0) s.normalizedTime = from; s.speed = speed; return s;
        }

        static Vector3 At(WeaponDef d) => d.slot == 3 ? d.killer ? new Vector3(0, -.09f, 0) : new Vector3(0, .05f, .12f) : new Vector3(0, d.slot == 1 ? -.075f : d.slot == 2 ? -.09f : -.05f, 0);
        public void Hold(WeaponDef d, Transform w)
        {
            kind = R6.KindOf(d); weapon = w; Guns.Seat(d, w, At(d), d.slot == 1 ? 1.25f : 1); knife = Cuchillos.Is(d.id) ? d.id : ""; kp = w.localPosition; kr = w.localRotation; drawT = knife != "" ? 0 : -1; lookT = -1; idle = 0;
            if (palm) Destroy(palm.gameObject); palm = null;
            if (knife != "" && knife != "trueno_puno")
            {
                // La palma y el pulgar cierran sobre el mango.
                float size = w.localScale.x; palm = new GameObject("palma").transform; palm.SetParent(w.parent, false); palm.gameObject.layer = Lay.View; palmAt = kp + kr * new Vector3(0, 0, -.018f * size);
                var skin = Mats.Solid(Pal.C(0xF0C49A), 0, .25f);
                void Finger(Vector3 at, Vector3 box) { var g = Geo.Make("dedo", Geo.Box(box * size, Mathf.Min(box.x, box.y) * size * .38f), skin, palm, at * size, Vector3.zero, Vector3.one); g.layer = Lay.View; g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                Finger(new Vector3(0, -.006f, 0), new Vector3(.062f, .058f, .052f)); Finger(new Vector3(-.032f, .026f, .014f), new Vector3(.024f, .026f, .046f));
                for (int i = 0; i < 3; i++) Finger(new Vector3(.033f, .014f - i * .019f, .006f), new Vector3(.016f, .016f, .048f));
            } if (d.id == "colmillo") { w.localRotation = Quaternion.Euler(0, 180, 180); w.localPosition = new Vector3(0, .02f, .05f); } // la garra asoma por encima del puño if (throwT > 0) { w.gameObject.SetActive(false); hidden = true; return; }
            if (kind == "Karambit") { Go("PP_Karambit_Girar", .03f, 0, 1.7f); busy = .5f; } else { Go("PP_" + kind + "_Sacar", .02f, .2f, 2); busy = .17f; } hidden = false;
        }

        public void Fire(WeaponDef d, float aim)
        {
            if (d.kind == Kind.Heal || d.kind == Kind.Power) return; lookT = drawT = -1; idle = 0; bool mch = d.id == "machete"; float gap = 60 / d.rpm; if (knife != "") { atkT = 0; atkLen = Mathf.Clamp(gap * .85f, .22f, .5f); combo = (combo + 1) % 3; } if (boil) { boil.Fire(d); return; } if (mech != null) { mechAtk = 0; mechSide = -mechSide; mechLen = Mathf.Clamp(gap * .9f, .34f, .8f); return; }
            if (d.kind == Kind.Throw) { Go("PP_Asesino_Lanzar", .03f, .42f, 1.5f); throwT = .3f; return; }
            if (d.kind != Kind.Melee) { float sp = Mathf.Max(1, .25f / gap); Go("PP_" + kind + (aim > .5f ? "_DispararMira" : "_Disparar"), .02f, 0, sp); busy = .25f / sp; return; }
            string a = "PP_" + kind + "_Atacar" + (mch ? "Machete" : ""); if (!st.TryGetValue(a, out var s)) return;
            if (kind == "Motosierra") { bool on = cur == a && s.enabled; if (!on || s.normalizedTime > .8f || s.normalizedTime < .3f) Go(a, .08f, on ? .46f : .36f); busy = .16f; return; }
            R6.Swing(mch ? "Machete" : kind, gap, s.length, ref second, out float from, out float to, out float spd); Go(a, .03f, from, spd); busy = (to - from) * s.length / spd;
        }

        public void Catch(float from) { throwT = 0; Go("PP_Asesino_Atrapar", .04f, from, 1); busy = (1 - from) * .8f; }
        // ---------- Heridas y vendas en los propios brazos ----------
        class Bar { public Transform bone, dress; public Quaternion rest, frame; public Vector3 dir, mid, size; public Renderer r; }
        Bar[] bars; float coverK; int shown = -1; Vector3 press;
        void Bars()
        {
            bars = new Bar[2]; foreach (var rr in arms) { var sm = rr as SkinnedMeshRenderer; int i = rr.name == "Left Arm" ? 0 : rr.name == "Right Arm" ? 1 : -1; if (!sm || i < 0) continue; int b = System.Array.FindIndex(sm.bones, q => q && q.name == (i == 0 ? "LeftShoulder" : "RightShoulder")); if (b < 0) continue; var B = sm.sharedMesh.bindposes[b]; var v = sm.sharedMesh.vertices; Vector3 c = Vector3.zero; for (int k = 0; k < v.Length; k++) { v[k] = B.MultiplyPoint3x4(v[k]); c += v[k]; } c /= Mathf.Max(1, v.Length);
                Vector3 Ax(Vector3 d) { d = new Vector3(Mathf.Abs(d.x), Mathf.Abs(d.y), Mathf.Abs(d.z)); return d.x > d.y && d.x > d.z ? Vector3.right : d.y > d.z ? Vector3.up : Vector3.forward; }
                Vector3 z = Ax(c); z *= Mathf.Sign(Vector3.Dot(z, c)); Vector3 y = z.x != 0 ? Vector3.up : Vector3.right; var f = Quaternion.LookRotation(z, y); var inv = Quaternion.Inverse(f); var bb = new Bounds(inv * v[0], Vector3.zero); foreach (var q in v) bb.Encapsulate(inv * q); bars[i] = new Bar { bone = sm.bones[b], rest = sm.bones[b].localRotation, dir = z, frame = f, mid = f * bb.center, size = bb.size, r = rr }; }
        }
        /// Mano libre sobre la herida, abajo en la pantalla.
        void Cover(Fighter me, float dt, bool can)
        {
            if (bars == null) Bars(); int part = me.Covering(); bool two = me.Arms == 2; var b = bars[0]; if (b == null || !two || part == 2 || me.care > 0) can = false; coverK = Mathf.MoveTowards(coverK, can && part >= 0 ? 1 : 0, dt * 4); if (coverK <= 0) return; float k = Mathf.SmoothStep(0, 1, coverK), t = Time.time;
            Vector3 g = part == 3 ? new Vector3(.27f, -.27f, .44f) : part == 6 ? new Vector3(-.1f, -.02f, .3f) : part == 4 || part == 5 ? new Vector3(.02f, -.5f, .36f) : new Vector3(.1f, -.31f, .42f); if (part >= 0) press = g; g = press + new Vector3(0, Mathf.Sin(t * 5.2f) * .005f, Mathf.Sin(t * 2.6f) * .008f); Vector3 now = b.bone.rotation * b.dir, want = transform.TransformPoint(g) - b.bone.position; b.bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, want.normalized), k) * b.bone.rotation;
        }
        /// Extremo del brazo izquierdo, en el mundo de la camara de las manos.
        public bool LeftTip(out Vector3 p) { p = Vector3.zero; if (boil) { p = boil.Palm; return true; } if (mech != null) { p = mech[0].position; return true; } if (bars == null) Bars(); var b = bars[0]; if (b == null) return false; p = b.bone.TransformPoint(b.mid + b.dir * (b.size.z * .47f)); return true; }
        void Update() { if (bars != null && Time.deltaTime > 0) foreach (var b in bars) if (b != null) b.bone.localRotation = b.rest; }
        public void Marks(Fighter me)
        {
            if (me.Mech) return; if (bars == null) Bars(); int key = me.Marks | me.lost << 25; if (key == shown) return; shown = key;
            for (int i = 0; i < 2; i++)
            {
                var b = bars[i]; if (b == null) continue; if (b.dress) Destroy(b.dress.gameObject); int part = 2 + (me.Mirror ? i ^ 1 : i); bool wrap = (me.wraps >> part & 1) != 0, sore = (me.sores >> part & 1) != 0; if (!wrap && !sore) continue; b.dress = new GameObject("vendaje").transform; b.dress.SetParent(b.bone, false); b.dress.localPosition = b.mid; b.dress.localRotation = b.frame; b.dress.localScale = Vector3.one; float at = b.size.z * .06f;
                // La cara que mira a la camara lleva la marca
                Vector3 toEye = Quaternion.Inverse(b.dress.rotation) * (transform.TransformDirection(new Vector3(0, 1, -.35f))); toEye.z = 0; bool ax = Mathf.Abs(toEye.x) > Mathf.Abs(toEye.y); Vector3 n = ax ? Vector3.right * Mathf.Sign(toEye.x) : Vector3.up * Mathf.Sign(toEye.y); Vector3 face = n * ((ax ? b.size.x : b.size.y) / 2) + Vector3.forward * at;
                if (wrap) Fighter.Coil(b.dress, b.size, at, face, n); else { var o = new GameObject("llaga").transform; o.SetParent(b.dress, false); o.localPosition = face + n * .008f; o.localRotation = Quaternion.LookRotation(n, Vector3.forward); Fighter.Slashes(o, .9f); }
                Geo.SetLayer(b.dress, Lay.View); foreach (var r in b.dress.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ---------- Brazos de maquina: van aparte, sin los huesos del R6 ----------
        Transform[] mech; string mechId; float mechAtk = 9, mechLen = .5f; int mechSide = 1; bool mechSlam; readonly Vector3[] mp = new Vector3[2]; readonly Quaternion[] mq = new Quaternion[2];
        BoilerArms boil;
        void Machine(Fighter me, float dt)
        {
            string id = me.Mech.id; if (id == Boiler.Id) { if (!boil) boil = BoilerArms.Make(transform); if (mech != null) { foreach (var q0 in mech) Destroy(q0.gameObject); mech = null; } foreach (var r in arms) r.enabled = false; boil.Step(me, dt); return; } if (boil) { Destroy(boil.gameObject); boil = null; } if (mech == null || mechId != id) { if (mech != null) foreach (var q0 in mech) Destroy(q0.gameObject); mechId = id; mechSlam = id == "Croador"; mech = new Transform[2]; for (int i = 0; i < 2; i++) { mech[i] = new GameObject("brazo maquina").transform; mech[i].SetParent(transform, false); Robot.Arm(id, i, mech[i], Lay.View, 24); mp[i] = new Vector3(0, -1, .3f); mq[i] = Quaternion.identity; } }
            foreach (var r in arms) r.enabled = false; var m = me.motor; mechAtk += dt / mechLen; float t = Time.time, run = m.grounded ? Mathf.Clamp01(m.FlatSpeed / 9) : 0; bool climb = m.act >= Act.Climb || m.ceil;
            for (int i = 0; i < 2; i++)
            {
                float o = i == 0 ? -1 : 1, s = Mathf.Sin(t * 8.5f + i * Mathf.PI); Vector3 p = new Vector3(o * .36f, -.36f + Mathf.Sin(t * 1.3f + i) * .008f + s * .03f * run, .5f + s * .07f * run), e = new Vector3(-24, -o * 15, -o * 16);
                if (climb) { p = new Vector3(o * .34f, -.16f + s * .12f, .62f); e = new Vector3(-58, -o * 6, 0); if (m.ceil) { p.y = .2f; p.z = .55f + s * .15f; } } else if (m.chargeT > 0) { p = new Vector3(o * .55f, -.42f, .3f); e = new Vector3(8, o * 14, 0); } else if (!m.grounded) { p.y += .12f; e.x -= 18; } else if (me.stun > 0) { p.y -= .22f; e.x += 26; }
                float rate = 13; if (mechAtk < 1 && (mechSlam || mechSide > 0 == (i == 1)))
                {
                    float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, .55f, mechAtk)), back = Mathf.InverseLerp(.66f, 1, mechAtk); rate = 34; Vector3 a = mechSlam ? new Vector3(o * .42f, .3f, .55f) : new Vector3(o * .52f, .2f, .5f), b = mechSlam ? new Vector3(o * .24f, -.34f, .85f) : new Vector3(-o * .22f, -.24f, .72f), mid = new Vector3(o * (mechSlam ? .32f : .12f), .06f, .95f); Vector3 q = Vector3.Lerp(Vector3.Lerp(a, mid, k), Vector3.Lerp(mid, b, k), k); p = Vector3.Lerp(q, p, back); e = Vector3.Lerp(Vector3.Lerp(new Vector3(-62, o * 10, -o * 30), new Vector3(mechSlam ? 42 : 20, -o * (mechSlam ? 6 : 52), -o * 40), k), e, back);
                }
                float w = 1 - Mathf.Exp(-rate * dt); mp[i] = Vector3.Lerp(mp[i], p, w); mq[i] = Quaternion.Slerp(mq[i], Quaternion.Euler(e), w); mech[i].localPosition = mp[i]; mech[i].localRotation = mq[i];
            }
        }

        Transform palm; Vector3 palmAt;
        string knife = ""; float drawT = -1, lookT = -1; Vector3 kp; Quaternion kr; float idle;
        /// Inspeccionar el cuchillo que se tiene en la mano.
        public void Inspect() { if (knife != "" && lookT < 0 && drawT < 0) { lookT = 0; looks++; } }
        int looks, combo; float atkT = -1, atkLen;
        public bool Inspecting => lookT >= 0;
        /// Se llama después de colocar las manos cada fotograma.
        public void Knife(float dt, bool calm)
        {
            if (palm) palm.gameObject.SetActive(knife != "" && weapon && weapon.gameObject.activeSelf);
            if (knife == "" || !weapon) return;
            if (drawT >= 0 && (drawT += dt) > .55f) drawT = -1;
            if (lookT >= 0 && (lookT += dt) > 3.2f) lookT = -1;
            if (atkT >= 0 && (atkT += dt) > atkLen) atkT = -1;
            if (!calm && drawT < 0) lookT = -1;
            idle = calm ? idle + dt : 0; if (Application.isMobilePlatform && idle > 7) { idle = 0; Inspect(); }
            Cuchillos.Pose(knife, weapon, kp, kr, drawT, lookT, transform);
            if (lookT >= 0 && looks % 2 == 0) { float e = Mathf.Sin(Mathf.Clamp01(lookT / 3.2f) * Mathf.PI); transform.localRotation *= Quaternion.Euler(0, 0, -34 * e) * Quaternion.Euler(10 * Mathf.Sin(lookT * 5) * e, 0, 0); transform.localPosition += new Vector3(0, .03f, .05f) * e; }
            if (atkT >= 0)
            {
                // Tres golpes seguidos: tajo a un lado, tajo de vuelta y estocada fuerte.
                float k = atkT / atkLen, e = Mathf.Sin(k * Mathf.PI), x = Mathf.Cos(k * Mathf.PI);
                if (combo == 1) { transform.localPosition += new Vector3(.12f * x * e - .05f * e, .02f * e, .08f * e); transform.localRotation *= Quaternion.Euler(8 * e, -38 * e * x, 40 * e); }
                else if (combo == 2) { transform.localPosition += new Vector3(-.13f * x * e - .08f * e, -.02f * e, .08f * e); transform.localRotation *= Quaternion.Euler(-10 * e, 34 * e * x, -55 * e); }
                else { float back = k < .3f ? Mathf.Sin(k / .3f * Mathf.PI) : 0, hit = k > .3f ? Mathf.Sin((k - .3f) / .7f * Mathf.PI) : 0; transform.localPosition += new Vector3(-.07f * hit, .08f * back - .03f * hit, -.1f * back + .2f * hit); transform.localRotation *= Quaternion.Euler(-30 * back + 16 * hit, -12 * hit, 20 * hit); }
            }
            // Al lado de la mano, asomando junto a la manga, para que se vea entero.
            if (knife != "trueno_puno" && transform.parent)
            {
                var shift = transform.parent.TransformVector(new Vector3(-.06f * transform.localScale.x, .075f, -.01f)); weapon.position += shift;
                if (palm) { palm.position = palm.parent.TransformPoint(palmAt) + shift; palm.rotation = palm.parent.rotation * kr; }
            }
        }
        int held; Transform prop; void Hold2(int k) { if (held == k) return; held = k; if (prop) Destroy(prop.gameObject); prop = k > 0 ? Props.Care(k, Hand, Lay.View, false) : null; }

        /// Elige la animacion de este fotograma.
        public void Step(Fighter me, float dt)
        {
            if (me.Mech) { Machine(me, dt); return; } var m = me.motor; var a = me.arms; bool gun = kind == "Rifle" || kind == "Pistola"; busy -= dt; bool hide = true, wall = false; Hold2(m.act < Act.Climb ? me.care : 0); foreach (var r in arms) if (r.name == "Left Arm") r.enabled = me.Arms == 2;
            if (m.Swimming) { busy = 0; bool go = m.FlatSpeed > .6f; Go(m.Under ? go ? "PP_Manos_Bucear" : "PP_Manos_BucearQuieto" : go ? "PP_Manos_Nadar" : "PP_Manos_Flotar", .2f); }
            else if (m.act >= Act.Climb)
            {
                busy = 0; var s = Go(m.act == Act.Roll ? "PP_Manos_Voltereta" : m.act == Act.Back ? "PP_Manos_SaltarAtras" : m.act == Act.Climb ? "PP_Manos_Escalar" : m.act == Act.Mantle ? "PP_Manos_Trepar" : "PP_Manos_Pasavallas", .07f); if (m.act == Act.Climb) s.speed = Mathf.Clamp(m.vel.y * .42f, -2, 2.2f); else { s.speed = 0; s.normalizedTime = m.actK; }
            }
            else if (me.hooked && me.hooked.st == Hook.St.Pull) { busy = 0; var s = Go("PP_Manos_Enganchada", .08f); s.speed = 0; s.normalizedTime = me.hooked.Beat; }
            else if (me.chain) { busy = 0; hide = hidden = false; var ch = me.chain; var s = Go(ch.st == Hook.St.Pull ? "PP_Asesino_JalarCadena" : ch.st == Hook.St.Back ? "PP_Asesino_RecogerCadena" : "PP_Asesino_LanzarCadena", .06f); s.speed = 0; s.normalizedTime = ch.st == Hook.St.Pull ? ch.Beat : ch.st == Hook.St.Back ? ch.BackAt : ch.ThrowAt; }
            else if (me.care > 0) { busy = 0; var s = Go(me.care == 1 ? (me.Arms == 1 ? "PP_Manos_VendarseUnBrazo" : "PP_Manos_Vendarse") : "PP_Manos_Inyectarse", .1f); s.speed = 0; s.normalizedTime = Mathf.Clamp01(me.careT / Fighter.CareLen(me.care)); }
            else if (me.stuckAxe) { busy = 0; Go("PP_Manos_CaminarHerida", .1f, -1, .5f); }
            else if (me.Crawling && busy <= 0 && a.reloadLeft <= 0 && a.aim < .1f) Go("PP_Manos_Arrastrarse", .12f, -1, Mathf.Clamp(m.FlatSpeed / .85f, .8f, 2.6f));
            else if (throwT > 0) throwT -= dt;
            else if (m.act == Act.WallR && busy <= 0 && a.aim < .1f && a.reloadLeft <= 0) Go("PP_Manos_CorrerParedDerecha", .1f, -1, 1.4f);
            else
            {
                hide = false; wall = m.act == Act.WallL && a.reloadLeft <= 0 && a.aim < .1f;
                if (hidden) { Go("PP_" + kind + "_Sacar", .02f, .25f, 2); busy = .16f; }
                else if (gun && a.reloadLeft > 0 && a.D.mag > 1) { var s = Go("PP_" + kind + "_Recargar", .08f); s.speed = 0; s.normalizedTime = Mathf.Clamp01(1 - a.reloadLeft / a.D.reload); busy = 0; }
                else if (busy <= 0)
                {
                    if (gun) Go("PP_" + kind + (a.aim > .5f ? "_Mira" : "_Quieto"), .12f); else if (kind == "Asesino" && m.grounded && m.FlatSpeed > 1) Go(m.FlatSpeed > 6 ? "PP_Asesino_Correr" : "PP_Asesino_Caminar", .15f, -1, m.FlatSpeed > 6 ? 1.2f : 1.6f); else Go("PP_" + kind + "_Quieto", .14f);
                }
            }
            if (bars != null) foreach (var b in bars) if (b != null && b.dress && b.dress.gameObject.activeSelf != b.r.enabled) b.dress.gameObject.SetActive(b.r.enabled); Cover(me, dt, !hide && !wall && !gun);
            hidden = hide; bool show = !hide && !(me.axe && a.D.killer && a.D.id == "tala"); if (weapon && weapon.gameObject.activeSelf != show) weapon.gameObject.SetActive(show);
            float lw = Mathf.MoveTowards(left.enabled ? left.weight : 0, wall ? 1 : 0, dt * 9); left.enabled = lw > 0; left.weight = lw; left.speed = 1.4f;
        }
    }
}
