using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Agarrar a un rival con la mano izquierda: sirve de escudo, se le golpea, se le lanza o se le remata.
    public partial class Fighter
    {
        [System.NonSerialized] public Fighter grab, heldBy; [System.NonSerialized] public float grabT, grabCool, finT; [System.NonSerialized] public int fin;
        public bool Finishing => finT > 0 || heldBy && heldBy.finT > 0;
    }

    [DefaultExecutionOrder(900)]
    public class Agarre : MonoBehaviour
    {
        // ---------- Reglas faciles de cambiar ----------
        public const float Close = 1.8f, WeakReach = 3.1f, Weak = 70, Hold = 5, Cool = 5, FinLen = 1.5f, Carry = .7f; public const string Name = "Remate";
        public static readonly string[] Fins = { "¡DESCARGA!", "¡SIN CABEZA!", "¡AL CIELO!" };
        public static Agarre I; Transform arm; bool cine; float spin; Fighter hidden; Vector3 headSize; void Awake() => I = this;

        public static bool Can(Fighter a, Fighter b)
        {
            if (!a || !b || a == b || !a.alive || !b.alive || a.grab || a.heldBy || b.heldBy || b.grab || a.grabCool > 0 || b.shield > 0 || a.team == b.team || a.Arms == 0 || a.stun > 0 || a.motor.ceil || a.motor.act >= Act.Climb || a.chain || a.axe || a.stuckAxe || b.stuckAxe || b.hooked || a.care > 0) return false;
            if (b.Role == 1 && (a.Role == 2 || b.hp > Weak)) return false; if (Arena.I.Safe(a.transform.position) || Arena.I.Safe(b.transform.position)) return false;
            Vector3 d = b.transform.position - a.transform.position; if (Mathf.Abs(d.y) > 1.3f) return false; d.y = 0; return d.magnitude < (b.hp <= Weak ? WeakReach : Close) && (d.magnitude < .5f || Vector3.Angle(Quaternion.Euler(0, a.yaw, 0) * Vector3.forward, d) < 55) && !Physics.Linecast(a.Eye, b.Chest, Lay.WorldMask);
        }
        public static Fighter Reach(Fighter a) { Fighter best = null; float bd = 99; foreach (var f in Game.I.fighters) { float d = (f.transform.position - a.transform.position).sqrMagnitude; if (d < bd && d < 12 && Can(a, f)) { bd = d; best = f; } } return best; }

        /// Ordenes de cada luchador antes de moverse: aqui se decide el agarre y se quita lo que no puede hacer.
        public static void Filter(Fighter f, ref Cmd c, float dt)
        {
            f.grabCool -= dt; if (Game.I.state != Game.State.Fight) { return; }
            if (f.Finishing) { c = Cmd.None; return; }
            if (f.heldBy)
            {
                if (f.brain != null && Game.Puppet == null) c.jump = Random.value < dt * 1.1f; if (c.jump) { if (Net.Client) Net.Ask(Net.K.Grip, w => { w.Write((byte)4); w.Write((byte)f.id); w.Write((byte)0); }); else Struggle(f); }
                c = Cmd.None; return;
            }
            if (f.brain != null && !Practice.On && Game.Puppet == null) { if (f.grab) c.grab = f.grab.hp <= Weak && f.grabT < Hold - .7f && Random.value < dt * 1.5f; else if (f.grabCool <= 0 && Random.value < dt * .8f) { var t = Reach(f); c.grab = t && t.hp <= Weak; } }
            if (f.grab)
            {
                c.jump = c.dash = c.roll = c.slide = c.aim = false; c.heal = 0; if (c.slot == 3 && f.Role != 1) c.slot = -1;
                if (c.grab) Do(f, f.grab, f.grab.hp <= Weak ? 3 : 2);
            }
            else if (c.grab) { var t = Reach(f); if (t) Do(f, t, 1); }
        }
        static void Struggle(Fighter prey) { if (prey.heldBy && prey.heldBy.finT <= 0) prey.heldBy.grabT -= .45f; }
        static void Do(Fighter a, Fighter b, int act) { if (Net.Client) { Net.Ask(Net.K.Grip, w => { w.Write((byte)act); w.Write((byte)a.id); w.Write((byte)b.id); }); return; } Order(a, b, act, Random.Range(0, 3)); }
        /// Lo pide un invitado; decide el anfitrion.
        public static void Asked(Peer p, int act, Fighter a, Fighter b)
        {
            if (!a || a.owner != p.id || a.bot || !a.alive || Game.I.state != Game.State.Fight) return; if (act == 4) { Struggle(a); return; } if (!b) return;
            if (act == 1 ? Can(a, b) : (act == 2 || act == 3 && b.hp <= Weak) && a.grab == b && a.finT <= 0) Order(a, b, act, Random.Range(0, 3));
        }
        public static void Order(Fighter a, Fighter b, int act, int kind) { Apply(a, b, act, kind); if (Net.Host) Net.TellAll(Net.K.Grip, w => { w.Write((byte)a.id); w.Write((byte)b.id); w.Write((byte)act); w.Write((byte)kind); }); }

        /// 0 soltar, 1 agarrar, 2 lanzar, 3 rematar.
        public static void Apply(Fighter a, Fighter b, int act, int kind)
        {
            if (!a || !b) return;
            if (act == 1) { a.grab = b; b.heldBy = a; a.grabT = Hold; a.finT = 0; if (b.care > 0) b.SetCare(0); if (b.motor.ceil) b.motor.Unhang(); Sfx.At("crunch", b.Chest, .6f); if (b.isPlayer) Hud.I.Flash("¡TE AGARRARON!"); return; }
            if (act == 3) { a.finT = FinLen; a.fin = Mathf.Clamp(kind, 0, 2); if (a.isPlayer || b.isPlayer) { Hud.I.Flash(Fins[a.fin]); Sfx.Ui("go"); } return; }
            Free(a, b); if (act != 2) return; Vector3 d = Quaternion.Euler(0, a.yaw, 0) * Vector3.forward; Sfx.At("throw", a.Chest, .9f); if (!b.remote) { b.motor.vel = Vector3.zero; b.motor.Push(d * 17 + Vector3.up * 6); b.stun = Mathf.Max(b.stun, .7f); }
        }
        public static void Free(Fighter a, Fighter b) { if (a) { a.grab = null; a.finT = 0; a.grabCool = Cool; } if (b) { b.heldBy = null; if (I && I.hidden == b) I.ShowHead(); } }
        public static void Reset(Fighter f) { if (f.grab) Free(f, f.grab); if (f.heldBy) Free(f.heldBy, f); f.grabCool = 0; }
        void ShowHead() { if (hidden && hidden.HeadT) hidden.HeadT.localScale = headSize; hidden = null; }

        /// Donde debe estar el cuerpo del agarrado.
        public static Vector3 Spot(Fighter a)
        {
            float k = 1 - a.finT / FinLen, up = .16f, fwd = 1.02f; if (a.finT > 0) { if (a.fin == 0) up += Mathf.SmoothStep(0, 1, k * 2) * .75f; else if (a.fin == 2 && k > .4f) up += Mathf.Sin((k - .4f) / .6f * 1.7f) * 6.5f; }
            return a.transform.position + Quaternion.Euler(0, a.yaw, 0) * new Vector3(-.16f, 0, fwd) + Vector3.up * up;
        }

        void Update()
        {
            var g = Game.I; float dt = Time.deltaTime; bool show = false; if (dt <= 0) return;
            for (int i = g.fighters.Count - 1; i >= 0; i--)
            {
                var a = g.fighters[i]; var b = a.grab; if (!b) { if (a.finT > 0) a.finT = 0; if (a.heldBy && a.heldBy.grab != a) a.heldBy = null; continue; }
                if (!a.alive || !b.alive || b.heldBy != a || g.state != Game.State.Fight) { Free(a, b); continue; }
                if (a.finT > 0) { float was = 1 - a.finT / FinLen; a.finT -= dt; float k = 1 - a.finT / FinLen; Scene(a, b, was, k, dt); if (a.isPlayer || b.isPlayer) { show = true; spin += Time.unscaledDeltaTime * 55; } if (a.finT <= 0) { a.finT = .0001f; End(a, b); } continue; }
                a.grabT -= dt; if (Net.Client) { if (a.grabT < -2) Free(a, b); continue; }
                if (a.grabT <= 0 || a.stun > 0 || Arena.I.Safe(a.transform.position) || (b.transform.position - a.transform.position).magnitude > 3.4f && a.grabT < Hold - .5f) { Order(a, b, 0, 0); if (b.isPlayer) Hud.I.Flash("¡TE SOLTASTE!"); }
            }
            if (show != cine) { cine = show; spin = 0; var p = g.player; if (p && p.alive) p.SetFirstPerson(!show && !PlayerRig.I.Third); foreach (var c in PlayerRig.I.GetComponentsInChildren<Camera>()) if (c != PlayerRig.I.cam) c.enabled = !show; if (!show && !Net.On && !g.paused) Time.timeScale = 1; }
        }

        /// Rayos y golpes de cada remate.
        void Scene(Fighter a, Fighter b, float was, float k, float dt)
        {
            if (!Net.On && (a.isPlayer || b.isPlayer) && !Game.I.paused) Time.timeScale = k > .55f ? .4f : 1; bool At(float t) => was < t && k >= t; Color bolt = Pal.C(0x8FE9FF);
            if (a.fin == 0) { if (Random.value < dt * 45) Bolt(a.LeftHand, b.Chest + Random.insideUnitSphere * .5f, bolt); if (Random.value < dt * 30) Bolt(b.Chest + Random.insideUnitSphere * .5f, b.Chest + Random.insideUnitSphere * 1.6f, Pal.Lime); if (At(.05f) || At(.35f) || At(.65f)) { Fx.I.Ring(b.Chest, Vector3.up, bolt, 1.5f); Sfx.At("bounce", b.Chest, .8f); } }
            else if (a.fin == 1)
            {
                if (At(.45f)) a.OnShot(Weapons.BySlot[2][0]);
                if (At(.55f)) { Sfx.At("crunch", b.Chest, 1); Fx.I.Ring(b.HeadT.position, Vector3.up, Pal.Lime, 2); Fx.I.Sparks(b.HeadT.position, Pal.Gold, 22); Pop(a, b); }
            }
            else { if (At(.38f)) { Sfx.At("crunch", b.Chest, 1); Fx.I.Ring(b.transform.position, Vector3.up, Pal.Gold, 2.6f); } if (k > .4f && Random.value < dt * 50) Fx.I.Sparks(b.transform.position, Random.value < .5f ? Pal.Gold : Pal.Coral, 3); }
        }
        static void Bolt(Vector3 a, Vector3 b, Color c) { Vector3 o = a; for (int i = 1; i <= 5; i++) { Vector3 n = Vector3.Lerp(a, b, i / 5f) + (i < 5 ? Random.insideUnitSphere * .22f : Vector3.zero); Fx.I.Tracer(o, n, c, .045f, .09f); o = n; } }
        /// La cabeza de bloque sale volando entre chispas.
        void Pop(Fighter a, Fighter b)
        {
            ShowHead(); hidden = b; headSize = b.HeadT.localScale; var o = new GameObject("cabeza"); o.transform.SetParent(Game.I.transient, false); o.transform.SetPositionAndRotation(b.HeadT.position, b.HeadT.rotation); Anatomy.Semblante = b.face; Anatomy.Wear(b.suitSkin); Anatomy.Head(o.transform, b.Suit, b.Tint); b.HeadT.localScale = Vector3.one * .001f;
            var r = o.AddComponent<Rigidbody>(); var c = o.AddComponent<BoxCollider>(); c.size = Vector3.one * .36f; c.center = Vector3.up * .2f; r.linearVelocity = Quaternion.Euler(0, a.yaw, 0) * new Vector3(2.6f, 6.5f, 1); r.angularVelocity = new Vector3(4, 9, -11); var t = o.AddComponent<TrailRenderer>(); t.time = .35f; t.startWidth = .22f; t.endWidth = 0; t.sharedMaterial = Mats.Glow(); t.startColor = Pal.Lime; t.endColor = Pal.A(Pal.Lime, 0); Destroy(o, 5);
        }
        void End(Fighter a, Fighter b)
        {
            Vector3 at = b.Chest; int kind = a.fin; Fx.I.Ring(at, Vector3.up, Pal.Lime, 3.4f); Fx.I.Sparks(at, Pal.Gold, 30); for (int i = 0; i < 9; i++) Bolt(at, at + Random.onUnitSphere * 2.4f, i % 2 == 0 ? Pal.C(0x8FE9FF) : Pal.Lime); if (kind == 2) for (int i = 0; i < 4; i++) Fx.I.Ring(at + Random.insideUnitSphere, Random.onUnitSphere, i % 2 == 0 ? Pal.Gold : Pal.Coral, 2.6f); Sfx.At("explode", at, .8f);
            Free(a, b); if (Net.Client) return; b.shield = 0; b.Apply(999, a, at, false, Name, Vector3.up * .5f); a.hp = Mathf.Min(Fighter.Max, a.hp + 40);
        }

        void LateUpdate()
        {
            // Brazos: el que agarra estira el izquierdo hasta el cuello del otro.
            foreach (var a in Game.I.fighters) if (a.grab && a.alive && a.Rig && !a.Mech) a.Rig.ArmL.rotation = Quaternion.LookRotation(Neck(a.grab) - a.Rig.ArmL.position, Vector3.up);
            var p = Game.I.player; bool own = p && p.alive && p.grab && p.FirstPerson && !cine; if (own) { if (!arm) Arm(p); Vector3 from = p.Eye + Quaternion.Euler(p.pitch, p.yaw, 0) * new Vector3(-.42f, -.42f, .12f), to = Neck(p.grab); arm.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); arm.localScale = new Vector3(1, 1, (to - from).magnitude); } else if (arm) { Destroy(arm.gameObject); arm = null; }
            if (!cine || !p) return; var h = p.grab ? p : p.heldBy; if (!h || !h.grab) return; Vector3 mid = (h.Chest + h.grab.Chest) / 2 + Vector3.up * .15f, dir = Quaternion.Euler(8, h.yaw + 118 + spin, 0) * Vector3.back; float want = h.fin == 2 ? 5.2f : 3.5f, d = Physics.SphereCast(mid, .2f, dir, out var hit, want, Lay.WorldMask) ? hit.distance : want; var cam = PlayerRig.I.transform; cam.position = mid + dir * d; cam.rotation = Quaternion.LookRotation(-dir);
        }
        static Vector3 Neck(Fighter f) => f.transform.position + Vector3.up * (f.motor.cc.height * .74f);
        void Arm(Fighter p)
        {
            arm = new GameObject("brazo que agarra").transform; Anatomy.Wear(p.suitSkin); var k = p.suitSkin > 0 ? Skins.Suit(p.suitSkin) : null; var sleeve = Anatomy.Rag(k != null ? k.a : p.Suit); var fist = Anatomy.Rag(k != null && !k.bare ? k.gloves : k != null ? k.tone : Pal.C(0xD9A878));
            Geo.Make("manga", Geo.Box(new Vector3(.2f, .2f, .5f), .02f), sleeve, arm, new Vector3(0, 0, .25f), Vector3.zero, Vector3.one); Geo.Make("antebrazo", Geo.Box(new Vector3(.17f, .17f, .5f), .02f), fist, arm, new Vector3(0, 0, .72f), Vector3.zero, Vector3.one);
        }
    }
}