using UnityEngine;

namespace Voltaje
{
    /// Ordenes de un luchador en un fotograma. Las rellenan igual el jugador y los bots.
    public struct Cmd
    {
        public Vector2 move;
        public bool jump, slide, dash, fire, aim, reload, roll, grab; public int heal; // heal: 1 venda, 2 jeringa
        public int slot; // -1 = no cambiar
        public static Cmd None => new Cmd { slot = -1 };
    }

    /// Lo que hace el cuerpo contra una pared o un obstaculo. Viaja por la red en tres bits.
    public enum Act : byte { None, WallL, WallR, Climb, Mantle, Vault, Roll, Back }

    /// Movimiento rapido: carrera, doble salto, deslizamiento, impulso, salto de pared y plataformas.
    [RequireComponent(typeof(CharacterController))]
    public class Motor : MonoBehaviour
    {
        public const float Run = 10.5f, Gravity = 26f, JumpV = 9.6f, DashSpeed = 31f, DashTime = .15f, DashRegen = 1.9f, SlideSpeed = 16.5f;
        public const float Tall = 1.8f, Low = 1.0f;

        public Vector3 vel;
        public bool grounded, sliding;
        public float dashes = 2, dashLeft, eye = 1.6f, landKick, speedMul = 1;
        public CharacterController cc;

        float coyote, buffer, slideCool, padCool, wallCool;
        int airJumps;
        Vector3 dashDir;
        Fighter me;

        // ---------- Parkour ----------
        public const float ClimbTime = .5f, WallTime = 1.25f;
        [System.NonSerialized] public Act act; [System.NonSerialized] public float actK; [System.NonSerialized] public Vector3 wallN; [System.NonSerialized] public int doubles, dashMax = 2;
        float actLen = .4f, climbLeft = ClimbTime, wallLeft = WallTime, peak; Vector3 from, to, exitV;

        /// Movimiento guiado: subir a un borde o saltar una valla.
        void Begin(Act a, Vector3 goal, float len, float lift, Vector3 n, Vector3 leave) { act = a; actK = 0; actLen = len; from = transform.position; to = goal; peak = lift; wallN = n; exitV = leave; sliding = false; dashLeft = 0; buffer = coyote = 0; grounded = false; SetHeight(Tall); Sfx.At("jump", transform.position, .4f, me); }
        void Carry(float dt)
        {
            actK = Mathf.Min(1, actK + dt / actLen); Vector3 q;
            if (act == Act.Mantle) { float up = Mathf.SmoothStep(0, 1, Mathf.Clamp01(actK / .68f)), go = Mathf.SmoothStep(0, 1, Mathf.Clamp01((actK - .42f) / .58f)); q = Vector3.Lerp(from, to, go); q.y = Mathf.Lerp(from.y, to.y, up); }
            else { q = Vector3.Lerp(from, to, actK); q.y += Mathf.Sin(actK * Mathf.PI) * peak; }
            cc.enabled = false; transform.position = q; cc.enabled = true; vel = exitV; eye = Mathf.MoveTowards(eye, Stand, dt * 7);
            if (actK >= 1) { act = Act.None; coyote = .11f; airJumps = 1; climbLeft = ClimbTime; wallLeft = WallTime; vel = exitV; }
        }
        // Voltereta hacia delante o salto atras. La altura y el giro vienen en la animacion.
        public const float RollTime = .52f; float rollCool; public bool CanRoll => grounded && rollCool <= 0 && act == Act.None && me.Fit && me.care == 0;
        void Tumble(float dt)
        {
            actK = Mathf.Min(1, actK + dt / RollTime); bool roll = act == Act.Roll; float h = roll && actK > .12f && actK < .72f ? Low : Tall; if (!Mathf.Approximately(cc.height, h) && (h < Tall || !Physics.CheckSphere(transform.position + Vector3.up * 1.4f, .36f, Lay.WorldMask))) SetHeight(h); eye = Mathf.MoveTowards(eye, cc.height < Tall ? .85f : Stand, dt * 7);
            vel.y = grounded ? -2 : vel.y - Gravity * dt; float k = roll ? 1 : Mathf.Lerp(1.25f, .6f, actK); vel.x = exitV.x * k; vel.z = exitV.z * k; var fl = cc.Move(vel * dt); grounded = (fl & CollisionFlags.Below) != 0; if (grounded) { vel.y = 0; coyote = .11f; }
            Vector3 q = transform.position; float ex = Arena.I.edge.x - .3f, ez = Arena.I.edge.y - .3f; if (Mathf.Abs(q.x) > ex || Mathf.Abs(q.z) > ez) { q.x = Mathf.Clamp(q.x, -ex, ex); q.z = Mathf.Clamp(q.z, -ez, ez); cc.enabled = false; transform.position = q; cc.enabled = true; } if (actK >= 1) act = Act.None;
        }
        static bool Upright(RaycastHit h) => Mathf.Abs(h.normal.y) < .25f;
        static bool Free(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * .45f, feet + Vector3.up * 1.4f, .33f, Lay.WorldMask);

        bool Vault(Vector3 dir, float speed)
        {
            Vector3 p = transform.position; if (!Physics.Raycast(p + Vector3.up * .42f, dir, out var w, 1.1f + speed * .1f, Lay.WorldMask) || !Upright(w)) return false; Vector3 n = new Vector3(w.normal.x, 0, w.normal.z).normalized; if (Vector3.Dot(dir, -n) < .5f) return false;
            float high = p.y + 1.72f; Vector3 Over(float d) { var o = w.point + dir * d; o.y = high; return o; } if (!Physics.Raycast(Over(.12f), Vector3.down, out var t, 1.4f, Lay.WorldMask)) return false; float rel = t.point.y - p.y; if (rel < .42f || rel > 1.5f || t.normal.y < .8f || Physics.CheckSphere(Over(.1f) + Vector3.up * .2f, .3f, Lay.WorldMask)) return false;
            float far = -1; for (float d = .3f; d < 2.3f; d += .15f) if (!Physics.Raycast(Over(d), Vector3.down, out var g, 1.72f - rel + .3f, Lay.WorldMask)) { far = d; break; }
            Vector3 end; if (far < 0) { end = w.point + dir * .7f; end.y = t.point.y + .03f; if (!Free(end)) return false; }
            else { end = w.point + dir * (far + .55f); if (Physics.CheckCapsule(new Vector3(end.x, p.y + .6f, end.z), new Vector3(end.x, p.y + 1.4f, end.z), .33f, Lay.WorldMask)) return false; end.y = Physics.Raycast(Over(far + .55f), Vector3.down, out var g2, 3.4f, Lay.WorldMask) ? Mathf.Max(g2.point.y + .03f, p.y - .5f) : p.y; }
            float go = Mathf.Max(speed, Run * speedMul); Begin(Act.Vault, end, Mathf.Clamp((new Vector3(end.x, p.y, end.z) - p).magnitude / go, .27f, .5f), Mathf.Max(.26f, rel - .42f - Mathf.Max(0, end.y - p.y) * .5f), -dir, dir * go); return true;
        }

        public static bool Strict = true; // las pruebas lo apagan para comparar
        /// El cuerpo tiene que caber en todo el camino: recto hacia arriba y luego por encima del borde. Asi un techo no se atraviesa.
        static bool Clear(Vector3 p, Vector3 end)
        {
            Vector3 top = new Vector3(p.x, Mathf.Max(p.y, end.y), p.z), d = end - top; d.y = 0; if (Physics.CheckCapsule(p + Vector3.up * .5f, top + Vector3.up * 1.45f, .26f, Lay.WorldMask)) return false;
            return d.magnitude < .01f || !Physics.CapsuleCast(top + Vector3.up * .5f, top + Vector3.up * 1.45f, .26f, d.normalized, d.magnitude, Lay.WorldMask);
        }

        bool Ledge(Vector3 dir)
        {
            Vector3 p = transform.position; for (float y = 1.6f; y > .2f; y -= .45f)
            {
                if (!Physics.Raycast(p + Vector3.up * y, dir, out var w, .95f, Lay.WorldMask) || !Upright(w) || Vector3.Dot(dir, -w.normal) < .6f) continue; Vector3 n = new Vector3(w.normal.x, 0, w.normal.z).normalized, o = w.point - n * .3f; o.y = p.y + 2.5f;
                if (Physics.CheckSphere(o, .12f, Lay.WorldMask) || !Physics.Raycast(o, Vector3.down, out var t, 2.3f, Lay.WorldMask) || t.normal.y < .75f) continue; float rel = t.point.y - p.y; if (rel < .25f || !Arena.I.Inside(t.point)) continue; Vector3 end = w.point - n * .42f; end.y = t.point.y + .03f; if (!Free(end) || Strict && !Clear(p, end)) continue;
                Begin(Act.Mantle, end, Mathf.Lerp(.28f, .46f, rel / 2.4f), 0, n, dir * Run * .6f); return true;
            }
            return false;
        }

        bool Beside(Vector3 h, out Vector3 n, out int side)
        {
            n = Vector3.zero; side = 0; Vector3 f = h.normalized, r = Vector3.Cross(Vector3.up, f), o = transform.position + Vector3.up; if (Physics.Raycast(transform.position + Vector3.up * .1f, Vector3.down, .6f, Lay.WorldMask)) return false;
            for (int s = -1; s <= 1; s += 2) foreach (float k in new[] { 0f, .6f }) if (Physics.Raycast(o, (r * s + f * k).normalized, out var w, .95f, Lay.WorldMask) && Upright(w) && Physics.Raycast(o + Vector3.up * .6f, -w.normal, 1.1f, Lay.WorldMask)) { n = new Vector3(w.normal.x, 0, w.normal.z).normalized; side = s; return true; }
            return false;
        }

        // ---------- Asesinos: techo, embestida y salto ----------
        /// stand: altura de los ojos de pie. Los robots son mas altos que la capsula y se encogen bajo un techo bajo.
        [System.NonSerialized] public float stand = 1.6f, chargeT; [System.NonSerialized] public bool ceil, pounce; float ceilY, hangT, lostT, pounceT; Vector3 chargeDir;
        float Stand => stand <= 1.6f ? 1.6f : Physics.Raycast(transform.position + Vector3.up, Vector3.up, out var h, 1.3f, Lay.WorldMask) ? Mathf.Clamp(.75f + h.distance, 1.5f, stand) : stand;
        /// En la mano de otro: el cuerpo va donde el lo lleve.
        void Held(float dt)
        {
            var k = me.heldBy; act = Act.None; sliding = false; dashLeft = 0; ceil = false; if (cc.height < Tall - .1f && me.Legs > 0) SetHeight(Tall); eye = Mathf.MoveTowards(eye, 1.5f, dt * 7); Vector3 to = Agarre.Spot(k) - transform.position; if (to.magnitude > 4) { Teleport(Agarre.Spot(k)); return; }
            cc.Move(Vector3.ClampMagnitude(to * Mathf.Min(1, 22 * dt), 30 * dt)); vel = Vector3.zero; grounded = true; me.yaw = me.isPlayer ? me.yaw : k.yaw + 180;
        }
        /// Enganchada por la cadena: avanza a tirones hacia el asesino.
        void Drag(float dt)
        {
            var k = me.hooked.Owner; if (!k) return; act = Act.None; sliding = false; dashLeft = 0; if (ceil) ceil = false; if (cc.height > Low + .1f == (me.Legs == 0)) SetHeight(me.Legs == 0 ? Low : Tall); eye = Mathf.MoveTowards(eye, me.Legs == 0 ? .62f : 1.45f, dt * 7);
            Vector3 to = k.transform.position - transform.position; float up = to.y; to.y = 0; float far = to.magnitude; Vector3 v = far > Hook.Near * .8f ? to / far * Hook.Pace(me.hooked.Beat) : Vector3.zero; vel.y = up > .5f ? Mathf.Min(up * 3, 5) : grounded ? -3 : vel.y - Gravity * dt; vel.x = v.x; vel.z = v.z; Vector3 p0 = transform.position; var fl = cc.Move(vel * dt); grounded = (fl & CollisionFlags.Below) != 0; if (grounded) vel.y = 0;
            if ((fl & CollisionFlags.Sides) != 0 && far > 2.5f && up > -.5f) cc.Move(Vector3.up * (4 * dt)); // salva bordes bajos
        }
        public bool Roof(out float y) { y = 0; if (!Physics.SphereCast(transform.position + Vector3.up * .9f, .28f, Vector3.up, out var h, 10, Lay.WorldMask) || h.normal.y > -.7f) return false; y = h.point.y; return y - transform.position.y > 2.3f; }
        public void Cling(float y) { ceil = true; ceilY = y; hangT = 15; lostT = 0; grounded = sliding = pounce = false; act = Act.None; dashLeft = 0; SetHeight(Low); }
        public bool Firm => ceil && hangT < 14.65f; // ya bien agarrado: puede soltarse encima de alguien
        public void Unhang() { if (!ceil) return; ceil = false; vel.y = Mathf.Min(vel.y, -1); grounded = false; coyote = 0; var s = me.arms.slots[3]; if (s != null && !me.remote) s.cool = s.d.cooldown; }
        public void Fling(Vector3 v) { ceil = false; vel = v; grounded = sliding = false; coyote = buffer = 0; pounce = true; pounceT = 0; act = Act.None; }
        public void Charge(Vector3 dir) { chargeDir = dir.normalized; chargeT = 1.05f; sliding = false; dashLeft = 0; }
        public bool Landed(float dt) { if (!pounce) return false; pounceT += dt; if (!grounded || pounceT < .12f) return false; pounce = false; return true; }
        void Hang(Cmd c, Vector3 wish, float dt)
        {
            hangT -= dt; Vector3 p = transform.position; if (c.jump || me.stun > 0 || me.stuckAxe || hangT <= 0 || hangT < 13.6f && p.y < ceilY - 1.9f) { Unhang(); return; }
            if (Physics.SphereCast(p + Vector3.up * .35f, .22f, Vector3.up, out var h, 2.1f, Lay.WorldMask) && h.normal.y < -.6f) { ceilY = h.point.y; lostT = 0; } else if (p.y > ceilY - 1.7f) { lostT += dt; if (lostT > .2f) { Unhang(); return; } }
            Vector3 v = Vector3.MoveTowards(new Vector3(vel.x, 0, vel.z), wish * (Run * speedMul * .82f), 90 * dt); v.y = Mathf.Clamp((ceilY - Low - .06f - p.y) * 12, -14, 17); vel = v; cc.Move(v * dt); grounded = false; eye = Mathf.MoveTowards(eye, .5f, dt * 7); Vector3 r = (transform.position - p) / dt; vel.x = r.x; vel.z = r.z;
            Vector3 q = transform.position; float ex = Arena.I.edge.x - .3f, ez = Arena.I.edge.y - .3f; if (Mathf.Abs(q.x) > ex || Mathf.Abs(q.z) > ez) { q.x = Mathf.Clamp(q.x, -ex, ex); q.z = Mathf.Clamp(q.z, -ez, ez); cc.enabled = false; transform.position = q; cc.enabled = true; }
        }

        public float FlatSpeed => new Vector2(vel.x, vel.z).magnitude;
        public bool Dashing => dashLeft > 0 || chargeT > 0;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            cc.radius = .4f; cc.stepOffset = .4f; cc.slopeLimit = 50; cc.skinWidth = .04f; cc.minMoveDistance = 0;
            SetHeight(Tall);
            me = GetComponent<Fighter>();
        }

        void SetHeight(float h) { cc.height = h; cc.center = Vector3.up * (h * .5f + .02f); }

        public void Teleport(Vector3 p)
        {
            cc.enabled = false;
            transform.position = p;
            cc.enabled = true;
            vel = Vector3.zero; dashes = dashMax; dashLeft = 0; act = Act.None; climbLeft = ClimbTime; wallLeft = WallTime; sliding = false; grounded = true;
            SetHeight(Tall); eye = stand; ceil = pounce = false; chargeT = 0;
        }

        [System.NonSerialized] public bool ghost;
        public void Ghost(Vector3 p, Vector3 v, int f, float dt)
        {
            ghost = true; transform.position = p; vel = v; grounded = (f & 1) != 0; sliding = (f & 2) != 0; ceil = (f & 128) != 0; if (me.Role == 1) { chargeT = (f & 8) != 0 ? .1f : 0; pounce = !grounded && !ceil; } bool low = (f & 4) != 0; float h = low ? Low : Tall; if (!Mathf.Approximately(cc.height, h)) SetHeight(h);
            dashLeft = (f & 8) != 0 ? .05f : 0; var a = (Act)(f >> 4 & 7); if (a != act) { act = a; actK = 0; wallN = Vector3.zero; } actK = Mathf.Min(1, actK + dt / (a >= Act.Roll ? RollTime : .4f)); eye = Mathf.MoveTowards(eye, ceil ? .5f : low ? .85f : Stand, dt * 7);
        }

        public void Push(Vector3 v)
        {
            if (ghost) return;
            vel += v;
            if (v.y > 1) { grounded = false; coyote = 0; }
        }

        public bool Swimming, Under; float hop;
        void Swim(Cmd c, Vector3 wish, float top, float dt)
        {
            act = Act.None; sliding = false; dashLeft = 0; coyote = 0; grounded = false;
            float y = transform.position.y; Under = top - y > 1.6f;
            Vector3 v = Vector3.MoveTowards(new Vector3(vel.x, 0, vel.z), wish * 5.2f * (me.Legs < 2 ? .6f : 1), 26 * dt);
            float want = c.jump ? 4 : c.slide ? -4 : c.move.y > .3f && Mathf.Abs(me.pitch) > 18 ? -Mathf.Sin(me.pitch * Mathf.Deg2Rad) * 5 : Under ? .25f : Mathf.Clamp((top - 1.35f - y) * 3, -1.5f, 1.5f);
            if (!Under && want > 0) want = Mathf.Min(want, Mathf.Max(0, (top - 1.3f - y) * 6));
            v.y = Mathf.MoveTowards(vel.y, want, 22 * dt);
            if (c.jump && top - y < 1.55f) { v.y = JumpV * 1.08f; hop = .45f; Sfx.At("jump", transform.position, .6f, me); }
            vel = v; var f = cc.Move(v * dt); if ((f & CollisionFlags.Below) != 0 && vel.y < 0) vel.y = 0;
        }

        public void Tick(Cmd c, float yaw, float dt)
        {
            if (!cc.enabled || dt <= 0) return;
            Quaternion rot = Quaternion.Euler(0, yaw, 0);
            Vector3 wish = rot * new Vector3(c.move.x, 0, c.move.y);
            if (wish.sqrMagnitude > 1) wish.Normalize();
            Vector3 h = new Vector3(vel.x, 0, vel.z);
            float run = Run * speedMul;

            if (!cc.enabled || !cc.gameObject.activeInHierarchy) return;
            hop -= dt; float sea = 0; Swimming = !me.heldBy && !me.hooked && hop <= 0 && Agua.Deep(transform.position, Swimming ? .9f : 1.2f, out sea); if (!Swimming) Under = false;
            if (me.heldBy) { Held(dt); return; } if (me.hooked && me.hooked.st == Hook.St.Pull) { Drag(dt); return; } if (Swimming) { ceil = false; Swim(c, wish, sea, dt); return; }
            if (ceil) { Hang(c, wish, dt); return; }
            bool fit = me.Fit && me.care == 0, two = me.Arms == 2 && me.Legs == 2; if (!fit) c.dash = false; if (me.Legs < 2) c.slide = false; if (me.stuckAxe || me.Legs == 0) c.jump = false; float leap = me.Legs == 1 ? .55f : me.wounded ? .85f : 1; rollCool -= dt;
            if (c.roll && CanRoll) { Vector3 rd = c.move.y < -.3f ? rot * Vector3.back : wish.sqrMagnitude > .05f ? wish.normalized : rot * Vector3.forward; act = c.move.y < -.3f ? Act.Back : Act.Roll; actK = 0; wallN = Vector3.zero; exitV = rd * (act == Act.Roll ? Mathf.Max(h.magnitude, run) * 1.12f : run * .85f); sliding = false; dashLeft = 0; buffer = 0; rollCool = 1.25f; Sfx.At("slide", transform.position, .5f, me); }
            if (act >= Act.Roll) { Tumble(dt); return; }
            slideCool -= dt; padCool -= dt; wallCool -= dt; buffer -= dt; coyote -= dt;
            dashes = Mathf.Min(dashMax, dashes + dt / DashRegen * (dashMax < 2 ? .4f : 1));
            if (c.jump) buffer = .13f;
            if (act >= Act.Mantle) { Carry(dt); return; }
            if (grounded) { coyote = .11f; airJumps = 1; climbLeft = ClimbTime; wallLeft = WallTime; }

            // Impulso
            if (c.dash && dashes >= 1 && dashLeft <= 0)
            {
                dashes -= 1;
                dashDir = wish.sqrMagnitude > .05f ? wish.normalized : rot * Vector3.forward;
                dashLeft = DashTime;
                Sfx.At("dash", transform.position, .6f, me);
                Fx.I.Ring(transform.position + Vector3.up * .9f, dashDir, me.Tint, 1.1f);
            }

            // Deslizamiento
            bool wantSlide = c.slide && grounded && dashLeft <= 0;
            if (wantSlide && fit && !sliding && h.magnitude > 4)
            {
                sliding = true;
                if (slideCool <= 0)
                {
                    h = (wish.sqrMagnitude > .05f ? wish.normalized : h.normalized) * Mathf.Max(h.magnitude, SlideSpeed * speedMul);
                    slideCool = .55f;
                    Sfx.At("slide", transform.position, .5f, me);
                }
            }
            if (sliding && (!c.slide || (grounded && h.magnitude < 4.5f) || !grounded)) sliding = false;

            bool low = sliding || (c.slide && grounded) || me.Legs == 0;
            if (!low && cc.height < Tall - .1f && Physics.CheckSphere(transform.position + Vector3.up * 1.4f, .36f, Lay.WorldMask)) low = true;
            float height = low ? Low : Tall;
            if (!Mathf.Approximately(cc.height, height)) SetHeight(height);
            eye = Mathf.MoveTowards(eye, me.Legs == 0 ? .62f : low ? .85f : Stand, dt * 7);

            if (chargeT > 0) { chargeT -= dt; chargeDir = Vector3.RotateTowards(chargeDir, rot * Vector3.forward, 1.2f * dt, 0); h = chargeDir * 18.5f; if (me.stun > 0) chargeT = 0; }
            else if (dashLeft > 0)
            {
                dashLeft -= dt;
                h = dashDir * DashSpeed;
                vel.y = Mathf.Max(0, vel.y);
                if (vel.y > 0) vel.y = Mathf.MoveTowards(vel.y, 0, 60 * dt);
                if (dashLeft <= 0) h = dashDir * 16.5f;
            }
            else if (grounded && sliding)
            {
                float sp = Mathf.Max(0, h.magnitude - 7f * dt);
                Vector3 dir = h.normalized;
                if (wish.sqrMagnitude > .05f) dir = Vector3.RotateTowards(dir, wish.normalized, 1.6f * dt, 0);
                h = dir * sp;
                if (Physics.Raycast(transform.position + Vector3.up * .3f, Vector3.down, out var g, .9f, Lay.WorldMask) && g.normal.y < .99f)
                    h += Vector3.ProjectOnPlane(new Vector3(g.normal.x, 0, g.normal.z), Vector3.up) * (38 * dt);
            }
            else if (grounded)
            {
                Vector3 goal = wish * (low && me.Legs > 0 ? run * .5f : run);
                float rate = h.magnitude > run + .5f && wish.sqrMagnitude > .3f ? 32 : 115;
                h = Vector3.MoveTowards(h, goal, rate * dt);
            }
            else if (wish.sqrMagnitude > .01f)
            {
                // Control aereo: acelera hacia donde miras sin perder la inercia ganada.
                float before = h.magnitude;
                float add = Mathf.Clamp(run - Vector3.Dot(h, wish), 0, 62 * dt);
                h += wish * add;
                float cap = Mathf.Max(before, run);
                if (h.magnitude > cap) h = h.normalized * cap;
            }

            // Escaleras, paredes y bordes
            var before2 = act; act = Act.None; float grav = Gravity; bool push = wish.sqrMagnitude > .2f, ladder = false; Vector3 wd = push ? wish.normalized : Vector3.zero;
            if (dashLeft <= 0 && !sliding && Arena.I && !me.stuckAxe)
            {
                if (Arena.I.OnLadder(transform.position, out var L))
                {
                    float up = Vector3.Dot(wish, -L.n), d = Vector3.Dot(transform.position - L.p, L.n), top = L.p.y + L.h; ladder = up > .4f || !grounded && (before2 == Act.Climb || up > .1f);
                    if (ladder && buffer > 0 && !grounded) { ladder = false; buffer = 0; h = L.n * 7.5f; vel.y = JumpV * .7f; wallCool = .3f; airJumps = 1; Sfx.At("jump", transform.position, .5f, me); }
                    else if (ladder && wallCool <= 0) { if (up > .1f && transform.position.y > top - 1.2f) { Vector3 e = L.p - L.n * .5f; e.y = top + .03f; Begin(Act.Mantle, e, .42f, 0, L.n, -L.n * Run * .5f); return; } act = Act.Climb; wallN = L.n; h = L.n * ((.5f - d) * 6) + (wish - L.n * Vector3.Dot(wish, L.n)) * 2; vel.y = (up > .1f ? 5.4f : up < -.1f ? -5.4f : 0) * (two && !me.wounded ? 1 : .5f); grav = 0; coyote = 0; airJumps = 1; grounded = false; }
                }
                if (!ladder && !grounded && coyote <= 0)
                {
                    if (two && push && vel.y < 4.5f && Ledge(wd)) return;
                    bool facing = two && push && Physics.Raycast(transform.position + Vector3.up, wd, out var w, .85f, Lay.WorldMask) && Upright(w) && Vector3.Dot(wd, -w.normal) > .72f && Arena.I.Inside(w.point - w.normal * .2f) && (wallN = w.normal) != Vector3.zero;
                    if (facing && buffer > 0 && airJumps > 0) { airJumps--; buffer = 0; vel.y = JumpV * .95f; climbLeft = Mathf.Max(climbLeft, .15f); doubles++; Sfx.At("jump2", transform.position, .4f, me); }
                    else if (facing && climbLeft > 0 && vel.y < 5) { act = Act.Climb; climbLeft -= dt; h = -wallN * 1.5f; vel.y = 4.6f; grav = 0; }
                    else if (!facing && fit && c.move.y > .3f && h.magnitude > 6 && wallLeft > 0 && wallCool <= 0 && vel.y > -9 && vel.y < 7 && Beside(h, out var wn, out int side))
                    {
                        Vector3 along = Vector3.ProjectOnPlane(h, wn).normalized; if (Vector3.Dot(along, rot * Vector3.forward) > .4f && Vector3.Dot(h.normalized, wn) < .35f)
                        { act = side < 0 ? Act.WallL : Act.WallR; wallN = wn; if (before2 != act) { vel.y = Mathf.Max(vel.y, 3); Sfx.At("slide", transform.position, .3f, me); } wallLeft -= dt; h = along * Mathf.Max(h.magnitude, run * 1.08f) - wn * 1.2f; grav = 7; airJumps = 1; }
                    }
                }
            }

            // Saltos
            if (buffer > 0 && !ladder)
            {
                if (fit && coyote > 0 && h.magnitude > 4.5f && Vault(h.normalized, h.magnitude)) return;
                if (coyote > 0)
                {
                    vel.y = JumpV * leap; buffer = coyote = 0; grounded = false; sliding = false;
                    if (dashLeft > 0) { dashLeft = 0; h = dashDir * 19; }
                    Sfx.At("jump", transform.position, .35f, me);
                }
                else if (fit && wallCool <= 0 && FindWall(out var n))
                {
                    Vector3 along = Vector3.ProjectOnPlane(h, n);
                    h = along * .95f + n * 8.5f; vel.y = JumpV * 1.02f;
                    buffer = 0; wallCool = .32f; airJumps = 1; dashLeft = 0; act = Act.None; grav = Gravity;
                    Sfx.At("jump", transform.position, .5f, me);
                    Fx.I.Ring(transform.position + Vector3.up * .5f, n, me.Tint, .8f);
                }
                else if (fit && airJumps > 0)
                {
                    airJumps--; vel.y = JumpV * .95f; buffer = 0; doubles++;
                    Sfx.At("jump2", transform.position, .4f, me);
                    Fx.I.Ring(transform.position, Vector3.up, me.Tint, .8f);
                }
            }

            if (dashLeft <= 0) vel.y -= grav * dt;
            vel.x = h.x; vel.z = h.z;

            bool was = grounded;
            Vector3 step = vel;
            if (was && vel.y <= 0) step.y = -(h.magnitude * .7f + 2);
            float fall = vel.y;
            Vector3 p0 = transform.position;
            var flags = cc.Move(step * dt);
            grounded = (flags & CollisionFlags.Below) != 0 && vel.y <= 0.01f;

            if (grounded)
            {
                if (!was && fall < -6) { landKick = Mathf.Clamp(-fall * .012f, 0, .3f); Sfx.At("land", transform.position, .35f, me); }
                vel.y = 0; act = Act.None;
            }
            else if (was && vel.y < 0) vel.y = -.5f;
            if ((flags & CollisionFlags.Above) != 0 && vel.y > 0) vel.y = 0;
            if ((flags & CollisionFlags.Sides) != 0)
            {
                // La pared absorbe la velocidad perdida para que no "resbale" al soltarla.
                Vector3 real = (transform.position - p0) / dt; real.y = 0; if (chargeT > 0 && real.magnitude < 6) { chargeT = 0; me.Crash(); }
                Vector3 hv = new Vector3(vel.x, 0, vel.z);
                if (real.magnitude < hv.magnitude) { hv = Vector3.Lerp(hv, real, .5f); vel.x = hv.x; vel.z = hv.z; }
            }

            // Encadenando saltos de pared no se sale del mapa.
            if (Arena.I) { Vector3 q = transform.position; float ex = Arena.I.edge.x - .3f, ez = Arena.I.edge.y - .3f; if (Mathf.Abs(q.x) > ex || Mathf.Abs(q.z) > ez) { if (Mathf.Abs(q.x) > ex) vel.x = 0; if (Mathf.Abs(q.z) > ez) vel.z = 0; q.x = Mathf.Clamp(q.x, -ex, ex); q.z = Mathf.Clamp(q.z, -ez, ez); cc.enabled = false; transform.position = q; cc.enabled = true; } }
            if (padCool <= 0 && Arena.I != null)
                foreach (var pad in Arena.I.pads)
                    if ((transform.position - pad.pos).sqrMagnitude < 1.7f)
                    {
                        vel = pad.vel; grounded = false; coyote = 0; airJumps = 1; padCool = .4f; sliding = false; dashLeft = 0;
                        Sfx.At("pad", pad.pos, .8f, me);
                        Fx.I.Ring(pad.pos + Vector3.up * .2f, Vector3.up, Pal.Lime, 1.6f);
                    }
        }

        bool FindWall(out Vector3 normal)
        {
            normal = Vector3.zero;
            float best = 9;
            Vector3 o = transform.position + Vector3.up * .9f;
            for (int i = 0; i < 8; i++)
            {
                var d = Quaternion.Euler(0, i * 45, 0) * Vector3.forward;
                if (Physics.Raycast(o, d, out var hit, .95f, Lay.WorldMask) && Mathf.Abs(hit.normal.y) < .3f && hit.distance < best)
                { best = hit.distance; normal = hit.normal; }
            }
            return best < 9;
        }
    }
}
