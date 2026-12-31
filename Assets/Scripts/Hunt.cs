using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace Voltaje
{
    /// Modo Asesino: uno caza con hacha; los demas encienden tres generadores y huyen por la salida.
    public class Hunt : MonoBehaviour
    {
        public class Gen { public int spot; public Vector3 p; public float k; public bool Done => k >= 1; public Transform o, fan; public MeshRenderer lamp; public Light l; public bool lit; public int crew; }
        public const int Total = 4; public static int Need => Arena.I && Arena.I.Big ? 4 : 3; public static float Time2Fix => Arena.I && Arena.I.Big ? 14 : 9; public const float Near = 2.4f; public static float Limit => Arena.I && Arena.I.Big ? 360 : 180; public static int Count => Arena.I && Arena.I.Big ? Total + 1 : Total;
        public static Hunt I;
        public readonly List<Gen> gens = new List<Gen>(); public readonly List<int> exits = new List<int>(); public bool open; public readonly List<int> free = new List<int>();
        readonly List<Transform> gates = new List<Transform>(); float netT, beat, hum;

        public int DoneCount { get { int n = 0; foreach (var g in gens) if (g.Done) n++; return n; } }
        /// En los mapas grandes hay dos salidas junto al borde; en los demas, una en un punto cualquiera.
        static List<Vector3> Doors => Arena.I.Big ? Arena.I.outs : Arena.I.spots; public Vector3 Exit(int i) => Doors[exits[i]]; public Vector3 ExitAt => exits.Count > 0 ? Exit(0) : Vector3.zero;
        public Vector3 NearExit(Vector3 p) { Vector3 b = ExitAt; for (int i = 1; i < exits.Count; i++) if ((Exit(i) - p).sqrMagnitude < (b - p).sqrMagnitude) b = Exit(i); return b; }
        public static Fighter Killer { get { foreach (var f in Game.I.fighters) if (f.Role == 1) return f; return null; } }

        public static Fighter KillerNear(Vector3 p) { Fighter b = null; float d = 1e9f; foreach (var f in Game.I.fighters) if (f.Role == 1) { float s = (f.transform.position - p).sqrMagnitude + (f.alive ? 0 : 1e6f); if (s < d) { d = s; b = f; } } return b; }
        void Awake() => I = this;
        public void Clear() { foreach (var g in gens) if (g.o) Destroy(g.o.gameObject); gens.Clear(); foreach (var t in gates) if (t) Destroy(t.gameObject); gates.Clear(); exits.Clear(); open = false; free.Clear(); }

        /// El anfitrion reparte generadores y salida entre los puntos que no son bases.
        public void Begin()
        {
            var l = new List<int>(); for (int i = 6; i < Arena.I.spots.Count; i++) l.Add(i); for (int i = l.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (l[i], l[j]) = (l[j], l[i]); }
            var ex = new List<int>(); if (Arena.I.Big) { int a = Random.Range(0, Arena.I.outs.Count), b = a; float bd = 0; for (int i = 0; i < Arena.I.outs.Count; i++) { float d = (Arena.I.outs[i] - Arena.I.outs[a]).magnitude + Random.value * 25; if (i != a && d > bd) { bd = d; b = i; } } ex.Add(a); ex.Add(b); } else ex.Add(l[Total]);
            Place(l.GetRange(0, Count), ex); netT = 0;
        }

        void Place(List<int> at, List<int> ex)
        {
            Clear(); exits.AddRange(ex);
            foreach (int i in at)
            {
                var g = new Gen { spot = i, p = Arena.I.spots[i] }; var o = g.o = new GameObject("generador").transform; o.position = g.p; o.rotation = Quaternion.Euler(0, i * 40, 0); gens.Add(g);
                void P(Vector3 at2, Vector3 s, Color c, float e = 0) => Geo.Make("pieza", Geo.Box(s, .02f), e > 0 ? Mats.Solid(c, 0, e) : Anatomy.Metal(c), o, at2, Vector3.zero, Vector3.one);
                P(new Vector3(0, .12f, 0), new Vector3(1.3f, .1f, .8f), Pal.Ink); P(new Vector3(-.18f, .55f, 0), new Vector3(.8f, .7f, .62f), Pal.C(0xB8862F)); P(new Vector3(.42f, .5f, 0), new Vector3(.34f, .55f, .5f), Pal.C(0x4A5258)); P(new Vector3(-.18f, .97f, 0), new Vector3(.5f, .14f, .4f), Pal.Ink); P(new Vector3(-.5f, 1.15f, .15f), new Vector3(.08f, .5f, .08f), Pal.Steel);
                for (int s = -1; s <= 1; s += 2) P(new Vector3(-.18f, .55f, s * .32f), new Vector3(.6f, .42f, .03f), Pal.C(0x2A2E31));
                g.fan = Geo.Make("aspas", Geo.Box(new Vector3(.04f, .4f, .09f), .01f), Anatomy.Metal(Pal.Steel), o, new Vector3(.61f, .5f, 0), Vector3.zero, Vector3.one).transform;
                g.lamp = Geo.Make("piloto", Geo.Sphere(), Mats.Solid(Pal.Coral, 0, 1.5f), o, new Vector3(.42f, .86f, 0), Vector3.zero, Vector3.one * .16f, false).GetComponent<MeshRenderer>();
                g.l = new GameObject("luz").AddComponent<Light>(); g.l.transform.SetParent(o, false); g.l.transform.localPosition = Vector3.up * 1.7f; g.l.type = LightType.Point; g.l.range = 7; g.l.intensity = 1.4f; g.l.color = Pal.Coral;
                var b = o.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0, .5f, 0); b.size = new Vector3(1.3f, 1, .8f); var n = o.gameObject.AddComponent<NavMeshObstacle>(); n.center = b.center; n.size = b.size; n.carving = true;
            }
            for (int e = 0; e < exits.Count; e++) { var gate = new GameObject("salida").transform; gates.Add(gate); gate.position = Exit(e); gate.rotation = Arena.I.Big && Mathf.Abs(gate.position.x) > Mathf.Abs(gate.position.z) ? Quaternion.Euler(0, 90, 0) : Quaternion.identity; Geo.Make("aro", Geo.Tube(), Mats.Solid(Pal.Ink), gate, Vector3.up * .03f, new Vector3(90, 0, 0), new Vector3(3.4f, 3.4f, .05f)); Geo.Make("luz", Geo.Tube(), Mats.Solid(Pal.Lime, 0, 1.6f), gate, Vector3.up * .05f, new Vector3(90, 0, 0), new Vector3(2.9f, 2.9f, .05f));
            for (int s = -1; s <= 1; s += 2) Geo.Make("poste", Geo.Box(new Vector3(.16f, 2.6f, .16f), .02f), Mats.Solid(Pal.Lime, 0, 1.2f), gate, new Vector3(s * 1.4f, 1.3f, 0), Vector3.zero, Vector3.one); Geo.Make("dintel", Geo.Box(new Vector3(3, .16f, .16f), .02f), Mats.Solid(Pal.Lime, 0, 1.2f), gate, Vector3.up * 2.6f, Vector3.zero, Vector3.one);
            var gateL = new GameObject("luz").AddComponent<Light>(); gateL.transform.SetParent(gate, false); gateL.transform.localPosition = Vector3.up * 2; gateL.type = LightType.Point; gateL.range = 14; gateL.intensity = 2.4f; gateL.color = Pal.Lime; gate.gameObject.SetActive(false); }
        }

        void Update()
        {
            var g = Game.I; if (!g.Hunt) { if (gens.Count > 0) Clear(); return; } if (gens.Count == 0) return; float dt = Time.deltaTime; var me = g.player; bool fight = g.state == Game.State.Fight;
            if (fight && !Net.Client) Logic(g, dt);
            foreach (var q in gens)
            {
                if (q.Done && !q.lit) { q.lit = true; q.lamp.sharedMaterial = Mats.Solid(Pal.Lime, 0, 2); q.l.color = Pal.Lime; q.l.intensity = 2; Sfx.At("heal", q.p, 1); if (fight && me && me.alive && me.Role == 2 && Close(me) == q) Shop.Earn(Shop.Fix); if (fight) Hud.I.Log("", DoneCount < Need ? "Generador encendido: " + DoneCount + " de " + Need : "¡La salida está abierta!"); }
                q.fan.Rotate(q.Done ? dt * 900 : q.crew > 0 ? dt * 300 : 0, 0, 0, Space.Self);
            }
            if (open && gates.Count > 0 && !gates[0].gameObject.activeSelf) { foreach (var t in gates) t.gameObject.SetActive(true); Sfx.Ui("go"); }
            if (!fight) return; g.sub = ""; hum -= dt; if (me && me.alive && me.Role == 2)
            {
                var n = Close(me); if (n != null && !n.Done) g.sub = "REPARANDO  " + Mathf.FloorToInt(n.k * 100) + " %"; else if (open) g.sub = "¡CORRE A LA SALIDA!"; else if (Hiding(me)) g.sub = "ESCONDIDO";
                // El corazon late mas fuerte y rapido cuanto mas cerca esta el asesino.
                var k = KillerNear(me.transform.position); float d = k && k.alive ? (k.transform.position - me.transform.position).magnitude : 99; beat -= dt; float far = k && k.Dark ? 4 : k && k.style.quiet ? 13 : 24; if (d < far && beat <= 0) { beat = Mathf.Lerp(.42f, 1.15f, d / far); Sfx.At("latido", me.Eye, Mathf.Lerp(1, .25f, d / far), me); }
            }
            if (hum < 0) { hum = .45f; foreach (var q in gens) if (q.crew > 0 && !q.Done) Sfx.At("slide", q.p, .3f); }
        }

        /// Quieto en un arbusto o un armario.
        public static bool Hiding(Fighter f) => f.motor.FlatSpeed < .8f && Arena.I.Hidden(f.transform.position);
        Gen Close(Fighter f) { foreach (var q in gens) if ((q.p - f.transform.position).sqrMagnitude < Near * Near) return q; return null; }

        void Logic(Game g, float dt)
        {
            foreach (var q in gens) q.crew = 0;
            foreach (var f in g.fighters)
            {
                if (!f.alive || f.Role != 2) continue; var q = Close(f); if (q != null && !q.Done && f.care == 0 && !f.stuckAxe && f.motor.FlatSpeed < 7) { q.crew++; q.k = Mathf.Min(1, q.k + dt / Time2Fix / q.crew); }
                if (open && (NearExit(f.transform.position) - f.transform.position).sqrMagnitude < 2.6f) Escape(f);
            }
            if (!open && DoneCount >= Need) { open = true; netT = 0; }
            if (Net.Host && (netT -= dt) <= 0) { netT = .2f; Net.TellAll(Net.K.Hunt, Write); }
        }

        void Escape(Fighter f)
        {
            if (free.Contains(f.id)) return; free.Add(f.id); netT = 0; f.escaped = true; f.alive = false; if (f.stuckAxe) f.stuckAxe.Drop(); Fx.I.Ring(f.transform.position + Vector3.up, Vector3.up, Pal.Lime, 2.4f); Sfx.At("pad", f.transform.position, 1); if (f.isPlayer) PlayerRig.I.OnDeath(null); f.gameObject.SetActive(false); Hud.I.Log("", f.nick + " escapó");
        }

        // ---------- en linea ----------
        void Write(BinaryWriter w) { w.Write((byte)gens.Count); foreach (var q in gens) { w.Write((byte)q.spot); w.Write((byte)(q.Done ? 255 : (int)(q.k * 250))); w.Write((byte)q.crew); } w.Write((byte)exits.Count); foreach (int e in exits) w.Write((byte)e); w.Write(open); w.Write((byte)free.Count); foreach (int i in free) w.Write((byte)i); }
        public void Send() { if (Net.Host) Net.TellAll(Net.K.Hunt, Write); }
        public void Read(BinaryReader r)
        {
            if (!Game.I.Hunt) return; int n = r.ReadByte(); var at = new List<int>(); var ks = new List<float>(); var cr = new List<int>(); for (int i = 0; i < n; i++) { at.Add(r.ReadByte()); int k = r.ReadByte(); ks.Add(k == 255 ? 1 : k / 250f); cr.Add(r.ReadByte()); } int xn = Mathf.Min(4, (int)r.ReadByte()); var ex = new List<int>(); for (int i = 0; i < xn; i++) ex.Add(r.ReadByte()); bool op = r.ReadBoolean(); int m = r.ReadByte();
            if (n > 8 || xn == 0 || ex.Exists(q => q >= Doors.Count) || at.Exists(q => q >= Arena.I.spots.Count)) return; bool same = gens.Count == n && exits.Count == xn; for (int i = 0; same && i < xn; i++) same = exits[i] == ex[i]; for (int i = 0; same && i < n; i++) same = gens[i].spot == at[i]; if (!same) Place(at, ex);
            for (int i = 0; i < n; i++) { gens[i].k = ks[i]; gens[i].crew = cr[i]; } open = op; for (int i = 0; i < m; i++) { var f = Game.I.ById(r.ReadByte()); if (f) Escape(f); }
        }
    }

    /// Bots del modo Asesino.
    public partial class BotBrain
    {
        float fleeT, planT, bravery, recallT; Vector3 fleeTo; int plan = -1;

        Vector3 Walk(Vector3 want)
        {
            Vector3 p = me.transform.position; if (pathT <= 0) { pathT = .3f; if (NavMesh.SamplePosition(p, out var a, 5, -1) && NavMesh.SamplePosition(want, out var b, 6, -1)) { NavMesh.CalculatePath(a.position, b.position, -1, path); corner = 1; } }
            var cs = path.corners; while (corner < cs.Length && Flat(cs[corner] - p).magnitude < .8f) corner++; return Flat((corner < cs.Length ? cs[corner] : want) - p).normalized;
        }

        Cmd Go(Cmd c, Vector3 mv, float dt)
        {
            Vector3 p = me.transform.position; if (mv.sqrMagnitude > .1f && me.motor.grounded && !Ground(mv, 1.3f)) mv = Flat(Arena.I.Nearest(p) - p).normalized;
            stuck = mv.sqrMagnitude > .2f && (p - lastPos).magnitude < Motor.Run * dt * .25f ? stuck + dt : 0; lastPos = p; if (stuck > .3f) { stuck = 0; c.jump = true; pathT = 0; }
            var l = Quaternion.Euler(0, -me.yaw, 0) * mv; c.move = new Vector2(l.x, l.z); return c;
        }

        void Aim(Vector3 at, float dt, float err) { var e = Quaternion.LookRotation(at - me.Eye).eulerAngles; float r = Turn[lvl] * dt; float ny = (Mathf.PerlinNoise(seed, Time.time) - .5f) * 2 * err; me.yaw += Mathf.Clamp(Mathf.DeltaAngle(me.yaw, e.y + ny) * Mathf.Min(1, 12 * dt), -r, r); me.pitch = Mathf.Clamp(me.pitch + Mathf.Clamp(Mathf.DeltaAngle(me.pitch, e.x) * Mathf.Min(1, 12 * dt), -r, r), -80, 80); }

        Cmd HuntThink(float dt)
        {
            think -= dt; pathT -= dt; seedJump -= dt; fleeT -= dt; planT -= dt; var c = Cmd.None; var H = Hunt.I; return me.Role == 1 ? Hunter(c, H, dt) : Prey(c, H, dt);
        }

        Cmd Hunter(Cmd c, Hunt H, float dt)
        {
            Vector3 p = me.transform.position;
            if (think <= 0)
            {
                think = .25f; Fighter best = null; float bs = 1e9f;
                foreach (var f in Game.I.fighters) { if (!f.alive || (Game.I.Hunt ? f.Role != 2 : f.team == me.team) || Off(f)) continue; float d = (f.transform.position - p).magnitude; bool see = Sees(f) && !(Hunt.Hiding(f) && d > 3.6f); if (!see && d > (Game.I.Hunt ? 13 : 60) && f != target) continue; float s = d + (see ? 0 : 9) - (f == target ? 5 : 0); if (s < bs) { bs = s; best = f; } }
                if (best) { if (Sees(best) && !(Hunt.Hiding(best) && (best.transform.position - p).magnitude > 3.6f)) unseen = 0; else unseen += .25f; if (unseen > 3.5f) best = null; } if (best != target) pathT = 0; target = best;
            }
            Vector3 want;
            if (target && target.alive) want = target.transform.position;
            else if (H.gens.Count == 0) { if (planT <= 0 || Flat(roam - p).magnitude < 2.5f) { planT = 7; roam = Arena.I.RandomSpot(p); pathT = 0; } want = roam; }
            else
            {
                // Sin rastro: acude al ruido de los generadores o patrulla.
                if (planT <= 0 || plan < 0 || plan >= H.gens.Count || Flat(H.gens[plan].p - p).magnitude < 3.5f) { planT = 7; plan = Random.Range(0, H.gens.Count); unseen = 0; float bk = .1f; for (int i = 0; i < H.gens.Count; i++) if (H.gens[i].crew > 0 && H.gens[i].k > bk && Flat(H.gens[i].p - p).magnitude > 3.5f) { bk = H.gens[i].k; plan = i; } }
                want = H.open ? H.Exit((int)(Time.time / 14) % H.exits.Count) : H.gens[plan].p;
            }
            if (me.style.power.kind == Kind.Power) return Stalk(c, H, want, dt); Vector3 dir = Walk(want); bool los = target && target.alive && Sees(target); float dist = target ? Vector3.Distance(me.Eye, target.Chest) : 99; var axe = me.arms.slots[3]; bool canThrow = los && !me.axe && axe != null && axe.cool <= 0 && dist > 5 && dist < 20;
            var hk = me.arms.slots[2]; bool armed = me.arms.slots[1] != null; if (me.Reeling) { Aim(los ? target.Chest : me.Eye + dir * 5, dt, 0); return Go(c, Vector3.zero, dt); }
            if (me.axe && armed && los && dist < 4.5f) { Aim(target.Chest, dt, Error[lvl]); if (me.arms.cur != 1) c.slot = 1; else if (dist < me.arms.D.reach - .1f) c.fire = true; if (me.axe.Ready && recallT > 1.6f) { c.slot = 3; c.fire = false; } recallT += dt; return Go(c, dist < 1.6f ? Vector3.zero : dir, dt); }
            if (me.axe) { recallT += dt; var ax = me.axe; if (ax.Ready && (ax.st == ThrownAxe.St.World ? recallT > .5f : recallT > 3.5f || (ax.prey.transform.position - p).magnitude < 4.5f)) c.slot = 3; Aim(me.Eye + dir * 5, dt, 0); return Go(c, los && dist < 2.5f ? Vector3.zero : dir, dt); } recallT = 0; swapT -= dt; if (armed && swapT <= 0) { swapT = Random.Range(6f, 12f); c.slot = Random.value < .4f ? 1 : 0; return Go(c, dir, dt); }
            if (armed && hk != null && hk.d.id == "cadena" && hk.cool <= 0 && los && dist > 5 && dist < Hook.Range - 3) { trickT -= dt; Vector3 at = target.Chest + target.motor.vel * (Hook.WindTime + dist / Hook.Speed) * .8f; if (trickT <= 0 && Vector3.Angle(me.AimDir, at - me.Eye) < 9 && Random.value < dt * (1 + lvl * .5f)) { me.yaw = Quaternion.LookRotation(at - me.Eye).eulerAngles.y + Random.Range(-1f, 1f) * Error[lvl]; me.pitch = Mathf.DeltaAngle(0, Quaternion.LookRotation(at - me.Eye).eulerAngles.x); c.slot = 2; return Go(c, dir, dt); } }
            Vector3 look = los ? target.Chest : me.Eye + dir * 5; if (canThrow) { float t = dist / axe.d.projSpeed; look += target.motor.vel * (t * .7f) + Vector3.up * (.5f * axe.d.projGrav * t * t - .02f * dist); } Aim(look, dt, los ? Error[lvl] : 0); float off = Vector3.Angle(Quaternion.Euler(me.pitch, me.yaw, 0) * Vector3.forward, look - me.Eye);
            if (los && dist < me.arms.D.reach - .1f && off < 30) c.fire = true; else if (canThrow && off < 5 && Random.value < dt * (.5f + lvl * .5f)) c.slot = 3;
            if (seedJump <= 0) { seedJump = Random.Range(.8f, 2.4f); if (dist > 6 && Random.value < .4f) c.jump = true; } return Go(c, los && dist < 1.6f ? Vector3.zero : dir, dt);
        }

        float trickT, hangT, swapT; Vector3 roam;
        /// Los asesinos sin hacha: garras y su propia habilidad para llegar hasta la presa.
        Cmd Stalk(Cmd c, Hunt H, Vector3 want, float dt)
        {
            Vector3 p = me.transform.position, dir = Walk(want); bool los = target && target.alive && Sees(target); float dist = target ? Vector3.Distance(me.Eye, target.Chest) : 99, flat = target ? Flat(target.transform.position - p).magnitude : 99; var pw = me.arms.slots[3]; string id = pw.d.id; trickT -= dt; bool ready = pw.cool <= 0 && trickT <= 0 && me.stun <= 0;
            if (me.Reeling) { Aim(los ? target.Chest : me.Eye + dir * 5, dt, 0); return Go(c, Vector3.zero, dt); } var hk = me.arms.slots[2]; if (me.style.chain && hk != null && hk.cool <= 0 && trickT <= 0 && me.stun <= 0 && me.motor.chargeT <= 0 && los && dist > 4.5f && dist < Hook.Range - 3) { Vector3 at = target.Chest + target.motor.vel * (Hook.WindTime + dist / Hook.Speed) * .8f; if (Vector3.Angle(me.AimDir, at - me.Eye) < 9 && Random.value < dt * (1 + lvl * .5f)) { var lq = Quaternion.LookRotation(at - me.Eye).eulerAngles; me.yaw = lq.y + Random.Range(-1f, 1f) * Error[lvl]; me.pitch = Mathf.DeltaAngle(0, lq.x); trickT = 2; c.slot = 2; return Go(c, dir, dt); } }
            Vector3 look = los ? target.Chest : me.Eye + dir * 5; if (me.motor.ceil)
            {
                // En el techo: se coloca encima y se deja caer sobre la presa.
                hangT += dt; if (los) { look = target.Chest + target.motor.vel * .22f; if (flat < 1.1f) dir = Vector3.zero; } Aim(look, dt, los ? Error[lvl] * .5f : 0); float o = Vector3.Angle(me.AimDir, look - me.Eye); if (los && flat < 4.8f && o < 14 && hangT > .5f) c.slot = 3; else if (!target && hangT > 6 || hangT > 1.5f && target && !los && flat > 9) c.jump = true; return Go(c, dir, dt);
            }
            hangT = 0; bool near = los && dist < me.arms.D.reach - .1f; if (ready && !near && me.motor.grounded)
            {
                float luck = dt * (.7f + lvl * .5f); bool blind = target && Vector3.Angle(Quaternion.Euler(0, target.yaw, 0) * Vector3.forward, Flat(p - target.transform.position)) > 75;
                if (id == "techo") { if (Random.value < luck * (target ? 1.6f : .25f) && flat > 3.5f && flat < 17 || !target && Random.value < luck * .15f) { if (me.motor.Roof(out _)) c.slot = 3; else trickT = .4f; } }
                else if (id == "embestida") { if (los && dist > 4.5f && dist < 14 && Vector3.Angle(Quaternion.Euler(0, me.yaw, 0) * Vector3.forward, Flat(target.transform.position - p)) < 7 && Ground(dir, 4) && Random.value < luck * 2) c.slot = 3; }
                else if (id == "salto") { if (los && dist > 5 && dist < 13 && Random.value < luck * 1.6f) c.slot = 3; }
                else if (id == "sigilo") { if (target && flat < 22 && (blind || !los) && Random.value < luck * 1.5f || !target && plan >= 0 && plan < H.gens.Count && H.gens[plan].crew > 0 && Flat(H.gens[plan].p - p).magnitude < 20 && Random.value < luck) c.slot = 3; }
                else if (id == "miasma") { if (target && dist < 9 && Random.value < luck * 1.3f) c.slot = 3; }
            }
            Aim(look, dt, los ? Error[lvl] : 0); float off = Vector3.Angle(Quaternion.Euler(me.pitch, me.yaw, 0) * Vector3.forward, look - me.Eye); if (near && off < 30) c.fire = true;
            if (seedJump <= 0) { seedJump = Random.Range(.8f, 2.4f); if (dist > 6 && !me.Dark && Random.value < .3f) c.jump = true; } return Go(c, los && dist < 1.6f ? Vector3.zero : dir, dt);
        }

        Cmd Prey(Cmd c, Hunt H, float dt)
        {
            Vector3 p = me.transform.position; var k = Hunt.KillerNear(p); float dk = k ? (k.transform.position - p).magnitude : 99; bool see = k && Sees(k), danger = k && k.stun <= .3f && (dk < (k.Dark ? 3 : k.style.quiet ? 5 : 7) || see && dk < (k.Dark || k.motor.ceil ? 8 : 14)); if (me.stuckAxe) { Aim(me.Eye + Quaternion.Euler(0, me.yaw, 0) * Vector3.forward * 5, dt, 0); return Go(c, Walk(fleeTo), dt); }
            Mend(ref c, dk > 16 || !see && dk > 9); if (me.care > 0) return dk < 10 ? Go(c, Walk(fleeTo), dt) : c; if (c.heal > 0) return c;
            if (danger && fleeT <= 0)
            {
                fleeT = 1.1f; pathT = 0; bravery = Random.value; float bs = -1e9f; foreach (var s in Arena.I.spots) { Vector3 to = Flat(s - p); float v = (s - k.transform.position).magnitude - to.magnitude * .3f - (Vector3.Angle(to, Flat(k.transform.position - p)) < 65 ? 22 : 0) + Random.value * 5; if (to.magnitude < 4) v -= 15; if (v > bs) { bs = v; fleeTo = s; } } if (!see && dk > 6) foreach (var s in Arena.I.hides) { float q = (s - p).magnitude; if (q < 12 && (s - k.transform.position).magnitude > q + 3 && Random.value < .5f) { fleeTo = s; fleeT = 5; } }
            }
            if (danger)
            {
                Vector3 xt = H.NearExit(p), dir = Walk(H.open && Flat(xt - p).magnitude < Flat(xt - k.transform.position).magnitude ? xt : fleeTo); if (!H.open && Arena.I.Hidden(p) && Flat(fleeTo - p).magnitude < 1.2f && dk > 3.6f) return c; bool hit = dk < 3 && Time.time > k.stunSafe && bravery < .35f + lvl * .15f && see;
                Aim(hit ? k.Chest : me.Eye + dir * 5, dt, 0); if (hit) { c.fire = Vector3.Angle(me.AimDir, k.Chest - me.Eye) < 35; return Go(c, dir, dt); }
                if (seedJump <= 0) { seedJump = Random.Range(.5f, 1.4f); if (Random.value < .3f) c.jump = true; else if (Random.value < .3f && Ground(dir, 5)) c.roll = true; else if (dk < 6 && me.motor.dashes >= 1 && Ground(dir, 5)) c.dash = true; }
                if (me.hp < Fighter.Max * .6f && me.arms.slots[3].d.kind == Kind.Heal && me.arms.slots[3].cool <= 0) c.slot = 3; return Go(c, dir, dt);
            }
            Vector3 goalAt; if (H.open) goalAt = H.NearExit(p);
            else
            {
                if (planT <= 0 || plan < 0 || plan >= H.gens.Count || H.gens[plan].Done) { planT = Random.Range(8f, 14f); pathT = 0; float bs = 1e9f; for (int i = 0; i < H.gens.Count; i++) { var q = H.gens[i]; if (q.Done) continue; float s = Flat(q.p - p).magnitude - q.k * 12 + q.crew * 9 + (i == me.id % H.gens.Count ? -14 : 0) - (k ? Mathf.Min(20, (q.p - k.transform.position).magnitude) * .6f : 0); if (s < bs) { bs = s; plan = i; } } }
                if (plan < 0) return c; goalAt = H.gens[plan].p; if (Flat(goalAt - p).magnitude < 1.9f) { planT = Mathf.Max(planT, 2); Aim(goalAt + Vector3.up * .7f, dt, 0); return c; }
            }
            Vector3 mv = Walk(goalAt); Aim(me.Eye + mv * 5, dt, 0); return Go(c, mv, dt);
        }
    }
}
