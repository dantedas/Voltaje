using UnityEngine;
using UnityEngine.Rendering;

namespace Voltaje
{
    /// Un luchador: vida, equipo, cuerpo animado por codigo y arma en la mano.
    public partial class Fighter : MonoBehaviour
    {
        public const float Max = 200;

        public string nick;
        public int team, kills, deaths;
        public float hp = Max, yaw, pitch, dealt, respawn, hurt, shield;
        public bool alive, isPlayer, holdFire;
        public Motor motor;
        public Arsenal arms;
        public BotBrain brain;
        public int[] loadout = new int[4];
        public Fighter lastFoe;
        public System.Action<float, Fighter> onHurt;
        public int id, owner, persona = -1, anger; public bool bot, remote; public Member member; public string said = "", lastWeapon = ""; public float saidT, chatT, fallT;
        AudioSource mouth; public AudioSource Mouth { get { if (!mouth) { var o = new GameObject("boca"); o.transform.SetParent(transform, false); o.transform.localPosition = Vector3.up * 1.6f; mouth = o.AddComponent<AudioSource>(); mouth.playOnAwake = false; mouth.spatialBlend = .75f; mouth.dopplerLevel = 0; mouth.rolloffMode = AudioRolloffMode.Linear; mouth.minDistance = 4; mouth.maxDistance = 55; mouth.volume = .95f; } return mouth; } }

        /// Papel en el modo Asesino: 1 asesino, 2 superviviente, 0 en los demas modos.
        [System.NonSerialized] public bool boss; public int Role => plain ? 0 : boss ? 1 : !Game.I.Hunt ? 0 : team == 1 ? 1 : 2; [System.NonSerialized] public bool plain, escaped; [System.NonSerialized] public float stun, stunSafe, slowUntil, rushUntil; public float Pace => (Time.time < slowUntil ? .5f : Time.time < rushUntil ? 1.3f : Dark && Role == 1 ? 1.16f : 1) * BodyPace;
        /// Viste al asesino con su modelo pintado. Sin el, mascara de hueso con cuernos y ojos encendidos.
        public void Monster(int look)
        {
            var kl = Killers.Get(look); style = Weapons.StyleOf(kl.name); if (Rig && Robot.Is(kl.name)) { bodyScale = 1; body.localScale = Vector3.one; foreach (var r in body.GetComponentsInChildren<Renderer>()) r.enabled = false; Mech = Robot.Make(this, body, kl.name); motor.stand = 1.95f; skin = Mech.GetComponentsInChildren<Renderer>(); Geo.SetLayer(body, Lay.Fighter); return; }
            bodyScale = 1.1f; var src = Resources.Load<GameObject>("R6/Asesino"); if (Rig && src) { Rig.Costume(src, Killers.Paint(look), Killers.Get(look).name); body.localScale = Vector3.one * bodyScale; skin = body.GetComponentsInChildren<Renderer>(); Geo.SetLayer(body, Lay.Fighter); return; }
            var bone = Anatomy.Fin(Pal.C(0xCFC3A4), 0, .3f, .3f); void P(Mesh m, Material mt, Vector3 at, Vector3 e, Vector3 s) => Geo.Make("ropa", m, mt, head, at, e, s);
            P(Geo.Box(new Vector3(.33f, .34f, .07f), .03f), bone, new Vector3(0, .2f, .195f), Vector3.zero, Vector3.one); P(Geo.Box(new Vector3(.2f, .1f, .09f), .025f), bone, new Vector3(0, .05f, .2f), Vector3.zero, Vector3.one); for (int i = -2; i <= 2; i++) P(Geo.Box(new Vector3(.018f, .075f, .01f), .003f), Mats.Solid(Pal.Ink), new Vector3(i * .036f, .075f, .248f), Vector3.zero, Vector3.one);
            for (int s = -1; s <= 1; s += 2) { P(Geo.Box(new Vector3(.1f, .06f, .012f), .005f), Mats.Solid(Pal.Ink), new Vector3(s * .08f, .235f, .232f), new Vector3(0, 0, s * 16), Vector3.one); P(Geo.Sphere(), Mats.Solid(new Color(1, .08f, .03f), 0, 3), new Vector3(s * .078f, .235f, .238f), Vector3.zero, new Vector3(.06f, .035f, .025f)); P(Geo.Taper(new Vector2(.09f, .09f), new Vector2(.05f, .05f), .16f, .01f), bone, new Vector3(s * .16f, .36f, .02f), new Vector3(0, 0, s * -42), Vector3.one); P(Geo.Taper(new Vector2(.055f, .055f), new Vector2(.006f, .006f), .2f, .002f), bone, new Vector3(s * .255f, .46f, .02f), new Vector3(0, 0, s * -8), Vector3.one); }
            body.localScale = Vector3.one * bodyScale; skin = body.GetComponentsInChildren<Renderer>(); Geo.SetLayer(body, Lay.Fighter);
        }

        // ---------- movido desde otro equipo ----------
        Vector3 netP, netV; float netY, netPitch, netAge; int netF = 1, netSlot;
        public void Take(Vector3 p, Vector3 v, float y, float pt, int flags, int slot) { netP = p; netV = v; netY = y; netPitch = pt; netF = flags; netSlot = slot; netAge = 0; }
        public void Ghost(float dt)
        {
            netAge += dt; Vector3 goal = netP + netV * Mathf.Min(netAge, .12f), now = transform.position; float k = 1 - Mathf.Exp(-20 * dt);
            now = (goal - now).sqrMagnitude > 20 ? goal : Vector3.Lerp(now, goal, k); motor.Ghost(now, netV, netF, dt); yaw = Mathf.LerpAngle(yaw, netY, k); pitch = Mathf.Lerp(pitch, netPitch, k);
            if (arms.cur != netSlot && netSlot != 3) arms.Show(netSlot);
        }

        Transform body, torso, head, hipL, hipR, kneeL, kneeR, armL, armR, elbowL, elbowR, wristL, wristR, ankleL, ankleR, hips, hand, tip;
        Renderer[] skin; public R6 Rig { get; private set; }
        MaterialPropertyBlock block;
        float stride, flash, shotKick, swing, hangK;
        [System.NonSerialized] public float soak; bool firstPerson; Vector3 hitAt;

        public Color Suit { get; private set; }
        public int face; public int suitSkin; public System.Func<WeaponDef, int> armSkin; int botSkin;
        public int ArmSkin(WeaponDef d) => armSkin != null ? armSkin(d) : isPlayer ? Cfg.ArmSkin(d.id) : botSkin;
        public Transform TorsoT => torso;
        public Transform HeadT => head;
        public Transform[] ArmsT => new[] { armL, armR };
        public Transform[] LegsT => new[] { hipL, hipR };
        public Transform[] KneesT => new[] { kneeL, kneeR };
        public Transform HipsT => hips;
        public Transform[] WristsT => new[] { wristL, wristR };
        public Transform[] AnklesT => new[] { ankleL, ankleR };
        public Transform[] ElbowsT => new[] { elbowL, elbowR };
        public Color Tint => Pal.Team(team, Game.I.player ? Game.I.player.team : 0);
        public Vector3 Eye => transform.position + Vector3.up * motor.eye;
        public Vector3 Chest => transform.position + Vector3.up * (motor.cc.height * .62f);
        public Vector3 AimDir => isPlayer && brain == null && PlayerRig.I && PlayerRig.I.Third ? PlayerRig.I.ThirdAim() : Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
        public Vector3 Muzzle => isPlayer && firstPerson && PlayerRig.I && PlayerRig.I.Tip ? PlayerRig.I.TipWorld : tip ? tip.position : Eye;
        public bool IsHead(Vector3 p) => Rig ? p.y > head.position.y + .02f : p.y > transform.position.y + motor.cc.height - .42f;

        public static Fighter Spawn(string nick, int team, bool player, Color tint, Color suit, int skin = 0, int face = 0)
        {
            var o = new GameObject(nick) { layer = Lay.Fighter };
            o.AddComponent<CharacterController>();
            var f = o.AddComponent<Fighter>();
            f.nick = nick; f.team = team; f.isPlayer = player;
            f.motor = o.AddComponent<Motor>();
            f.arms = o.AddComponent<Arsenal>();
            f.face = face; f.Suit = suit; f.suitSkin = skin; f.botSkin = Skins.BotArm; f.BuildBody(tint, suit);
            return f;
        }

        void BuildBody(Color tint, Color suit)
        {
            block = new MaterialPropertyBlock(); Anatomy.Semblante = face; Anatomy.Wear(suitSkin);
            body = new GameObject("cuerpo").transform;
            body.SetParent(transform, false);
            Transform Joint(string n, Transform p, float x, float y, float z) { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = new Vector3(x, y, z); return t; }
            if (Cfg.Straight && R6.Ready)
            {
                Rig = R6.Make(this, body, suit, tint); hips = Rig.Hips; torso = Rig.Torso; head = Rig.Head; armL = Rig.ArmL; armR = Rig.ArmR; hipL = Rig.LegL; hipR = Rig.LegR; hand = Rig.Hand;
                elbowL = Joint("codoI", armL, 0, 0, R6.ArmMid); elbowR = Joint("codoD", armR, 0, 0, R6.ArmMid); wristL = Joint("muñecaI", elbowL, 0, 0, .2f); wristR = Joint("muñecaD", elbowR, 0, 0, .2f);
                kneeL = Joint("rodillaI", hipL, 0, -R6.LegLen / 2, 0); kneeR = Joint("rodillaD", hipR, 0, -R6.LegLen / 2, 0); ankleL = Joint("tobilloI", kneeL, 0, -.26f, 0); ankleR = Joint("tobilloD", kneeR, 0, -.26f, 0);
                skin = body.GetComponentsInChildren<Renderer>(); Geo.SetLayer(body, Lay.Fighter); return;
            }
            hips = Joint("cadera", body, 0, .84f, 0); Anatomy.Pelvis(hips, suit);
            torso = Joint("cintura", hips, 0, .02f, 0); Anatomy.Torso(torso, suit, tint, 0);
            head = Joint("cuello", torso, 0, .535f, 0); Anatomy.Head(head, suit, tint);
            hipL = Joint("piernaI", hips, -.14f, -.04f, 0); hipR = Joint("piernaD", hips, .14f, -.04f, 0);
            kneeL = Joint("rodillaI", hipL, 0, -.38f, 0); kneeR = Joint("rodillaD", hipR, 0, -.38f, 0);
            ankleL = Joint("tobilloI", kneeL, 0, -.32f, 0); ankleR = Joint("tobilloD", kneeR, 0, -.32f, 0);
            Anatomy.Thigh(hipL, suit); Anatomy.Thigh(hipR, suit); Anatomy.Shin(kneeL, suit, tint); Anatomy.Shin(kneeR, suit, tint); Anatomy.Foot(ankleL, tint); Anatomy.Foot(ankleR, tint);
            armL = Joint("hombroI", torso, -.402f, .42f, 0); armR = Joint("hombroD", torso, .402f, .42f, 0);
            elbowL = Joint("codoI", armL, 0, 0, Anatomy.UpperLen); elbowR = Joint("codoD", armR, 0, 0, Anatomy.UpperLen);
            wristL = Joint("muñecaI", elbowL, 0, 0, .2f); wristR = Joint("muñecaD", elbowR, 0, 0, .2f);
            Anatomy.UpperArm(armL, suit, tint); Anatomy.UpperArm(armR, suit, tint); Anatomy.ForeArm(elbowL, suit); Anatomy.ForeArm(elbowR, suit); Anatomy.Mitt(wristL, suit); Anatomy.Mitt(wristR, suit);
            hand = Joint("mano", torso, .2f, .4f, .46f);
            skin = body.GetComponentsInChildren<Renderer>();
            Geo.SetLayer(body, Lay.Fighter);
        }

        public bool FirstPerson { get; private set; }
        public void Veil(bool on) { foreach (var r in body.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On; }
        public void SetFirstPerson(bool on)
        {
            firstPerson = on; FirstPerson = on;
            foreach (var r in body.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        public void ShowWeapon()
        {
            foreach (Transform c in hand) Destroy(c.gameObject);
            var w = new GameObject("arma").transform;
            w.SetParent(hand, false);
            w.localScale = Vector3.one * 1.15f;
            tip = Weapons.Build(arms.D, w, true, ArmSkin(arms.D));
            if (Rig) Rig.Hold(arms.D, w); Geo.SetLayer(w, Lay.Fighter);
            if (firstPerson) SetFirstPerson(true);
            if (isPlayer && PlayerRig.I) PlayerRig.I.ShowWeapon(arms.D);
        }

        public void Revive(Vector3 pos, float face)
        {
            alive = true; netP = pos; netV = Vector3.zero; netY = face; netPitch = 0; netAge = 0; netF = 1; netSlot = 0; hp = Max; hurt = soak = flash = 0; yaw = face; pitch = 0; lastFoe = null; shield = 0;
            gameObject.SetActive(true); escaped = false; stun = stunSafe = slowUntil = rushUntil = 0; motor.dashMax = Role == 1 ? 0 : Role == 2 ? 1 : 2; BodyReset();
            motor.Teleport(pos);
            foreach (var t in body.GetComponentsInChildren<Transform>()) if (t && t.name == "herida") Destroy(t.gameObject);
            if (Rig) Rig.Snap(); if (Mech) Mech.Snap(); darkT = 0; arms.Equip(loadout);
            SetFirstPerson(isPlayer && !(PlayerRig.I && PlayerRig.I.Third));
            if (brain != null) brain.Reset();
        }

        /// Donde esta la mano del arma; con los ojos propios, delante de la camara.
        public Vector3 HandAt => isPlayer && firstPerson && PlayerRig.I ? PlayerRig.I.transform.TransformPoint(.28f, -.3f, .7f) : hand.position;
        /// Mano arriba para recibir el hacha. from: punto de la animacion.
        public void Catch(float from) { if (Rig) Rig.Catch(from); if (isPlayer && PlayerRig.I) PlayerRig.I.Catch(from); }

        public void OnShot(WeaponDef d)
        {
            shotKick = 1; if (Role == 1 && d.kind == Kind.Melee) darkT = 0; if (Rig) Rig.Fire(d); if (Mech && d.kind == Kind.Melee) Mech.Fire(d);
            if (d.kind == Kind.Melee) swing = 1;
            else if (!firstPerson && d.kind != Kind.Heal && d.kind != Kind.Throw) Fx.I.Flash(Muzzle, d.color, .3f);
        }

        public void Damage(float dm, Fighter from, Vector3 at, bool headshot, string weapon, Vector3 push)
        {
            if (Finishing || from && from.heldBy) return; bool range = from != this && Expo.Live(from); if (!alive || shield > 0 || Game.I.state != Game.State.Fight && !range) return;
            if (from != this && (from.team == team && !range || Arena.I.IsZone && (Arena.I.Safe(transform.position) || Arena.I.Safe(from.transform.position)))) return;
            // En linea cuenta el disparo de quien lo hizo; el anfitrion lo confirma.
            if (Net.On) { if (from.remote) return; if (Net.Client) { Net.SendHit(this, from, dm, at, headshot, weapon, push); return; } }
            Apply(dm, from, at, headshot, weapon, push);
        }

        public void Apply(float dm, Fighter from, Vector3 at, bool headshot, string weapon, Vector3 push, float left = -9999)
        {
            dm = Mathf.Round(dm); if (weapon == Weapons.Bat.name) { dm = 0; if (Time.time > stunSafe) { stun = 1.8f; stunSafe = Time.time + 6; Fx.I.Ring(Chest + Vector3.up * .5f, Vector3.up, Pal.Gold, 1.6f); Sfx.At("crunch", Chest, .8f); } }
            if (from && from.Role == 1 && Role == 2 && weapon != Weapons.Chain.name) { from.slowUntil = Time.time + 1.8f; rushUntil = Time.time + 2; }
            hp = left > -9998 ? left : hp - dm; Net.SendHurt(this, from, dm, at, headshot, weapon, push);
            if (dm > 0) Tela.Kick(transform, at, push.sqrMagnitude > .01f || !from ? push : Chest - from.Chest); hurt = 1; flash = 1; soak = Mathf.Min(.8f, soak + dm / Max * .7f);
            if (Cfg.Gore > 0 && from != this && (from.Chest - Chest).sqrMagnitude < 12) { from.soak = Mathf.Min(.8f, from.soak + dm * .004f); if (from.isPlayer) { PlayerRig.I.Bloody(dm * (from.arms.D.slot == 2 ? .012f : .004f)); if (dm > 20) Hud.I.Splash(1); } }
            if (isPlayer && dm > 8) Hud.I.Splash(1);
            if (push.sqrMagnitude > .1f) motor.Push(push);
            if (from != this) { from.dealt += Mathf.Min(dm, dm + hp); lastFoe = from; }
            onHurt?.Invoke(dm, from);
            if (brain != null) brain.Alert(from);
            bool dead = hp <= 0; if (care > 0 && dm >= 15 && !remote) SetCare(0); if (!dead && dm > 0 && !Net.Client && from != this) { TrySever(weapon, dm, push); Gash(Weapons.ByName(weapon), dm, push); }
            Game.I.ReportHit(this, from, dm, headshot, at, dead);
            if (Cfg.Gore == 0 || dm <= 0 || Mech || weapon == Agarre.Name) Fx.I.Sparks(at, Tint, headshot ? 9 : 5); else { Gore.I.Hit(at, push, headshot); if (!dead && !isPlayer && Role != 2) Gore.I.WoundLiving(this, at, push); }
            if (dead) { hitAt = at; Die(from, weapon, headshot, push); }
        }

        public void Die(Fighter from, string weapon, bool headshot, Vector3 push)
        {
            if (!alive) return;
            alive = false; hp = 0; deaths++; lastWeapon = weapon; if (stuckAxe) stuckAxe.Drop(); if (axe) Destroy(axe.gameObject); if (chain) chain.Kill();
            Gore.I.Kill(this, Weapons.ByName(weapon), headshot, push, hitAt);
            Sfx.At("death", transform.position, .9f);
            gameObject.SetActive(false);
            Game.I.ReportDeath(this, from, weapon, headshot);
        }

        /// Brazo de dos huesos: el codo se dobla para que la mano llegue al arma.
        static void Reach(Transform up, Transform low, Vector3 goal, Vector3 pole)
        {
            const float A = Anatomy.UpperLen, B = Anatomy.LowerLen;
            Vector3 d = goal - up.position; float l = Mathf.Clamp(d.magnitude, .08f, A + B - .004f); d.Normalize();
            float c = Mathf.Clamp((A * A + l * l - B * B) / (2 * A * l), -1, 1);
            Vector3 n = Vector3.ProjectOnPlane(pole, d).normalized, e = up.position + (d * c + n * Mathf.Sqrt(1 - c * c)) * A;
            up.rotation = Quaternion.LookRotation(e - up.position, -n); low.rotation = Quaternion.LookRotation(up.position + d * l - e, Vector3.up);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (shield > 0) shield -= dt;
            hurt = Mathf.MoveTowards(hurt, 0, dt * 2);
            flash = Mathf.MoveTowards(flash, 0, dt * 7);
            shotKick = Mathf.MoveTowards(shotKick, 0, dt * 9);
            swing = Mathf.MoveTowards(swing, 0, dt * 4);
            body.rotation = motor.act >= Act.Climb && motor.wallN.sqrMagnitude > .1f ? Quaternion.LookRotation(-new Vector3(motor.wallN.x, 0, motor.wallN.z)) : Quaternion.Euler(0, yaw, 0); darkT -= dt; if (Rig) { Lean(dt); if (!Mech) { hangK = Mathf.MoveTowards(hangK, motor.ceil ? 1 : 0, dt * 5); if (hangK > 0) { float hk = Mathf.SmoothStep(0, 1, hangK); var hy = Quaternion.Euler(0, yaw, 0); body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(Vector3.up, hy * Vector3.forward), hk); body.localPosition = Vector3.Lerp(body.localPosition, transform.InverseTransformVector(Vector3.up * .66f - hy * Vector3.forward * .95f), hk); } } Rig.Step(dt); if (Mech) { body.localPosition = Vector3.zero; Mech.Step(dt); } Paint(dt); return; } Vector3 was = body.localPosition; Lean(dt); body.localPosition = was;
            Vector3 lv = Quaternion.Inverse(body.rotation) * motor.vel;
            float sp = motor.FlatSpeed;
            stride += dt * sp * 1.15f;
            float k = Mathf.Clamp01(sp / Motor.Run), s = Mathf.Sin(stride);
            float dir = lv.z < -1 ? -1 : 1;
            float drop = 0, lean = Mathf.Clamp(lv.z, -14, 20) * .7f, l = s * 48 * k * dir, r = -l;
            if ((cuts & 16) != 0) l *= .45f; if ((cuts & 32) != 0) r *= .45f; if (LegCuts > 0) lean += 9; if (!motor.grounded) { l = 28; r = -34; }
            if (motor.cc.height < 1.5f) { drop = .52f; l = -88; r = -62; lean = -22; }
            else if (Legs == 0) { drop = .78f; lean = 20; } else if (Legs == 1) { drop = -Hop * .24f; } else if (motor.Dashing) { lean = 32; l = 40; r = 55; }
            float q = 1 - Mathf.Exp(-16 * dt);
            body.localPosition = Vector3.Lerp(body.localPosition, new Vector3(0, -drop + Mathf.Abs(s) * .05f * k, 0), q);
            hipL.localRotation = Quaternion.Slerp(hipL.localRotation, Quaternion.Euler(l, 0, 0), q);
            hipR.localRotation = Quaternion.Slerp(hipR.localRotation, Quaternion.Euler(r, 0, 0), q);
            float bend = Mathf.Max(0, -Mathf.Cos(stride)) * 75 * k * dir + 8, bendR = Mathf.Max(0, Mathf.Cos(stride)) * 75 * k * dir + 8;
            if (dir < 0) { bend = 8 - bend * .6f; bendR = 8 - bendR * .6f; }
            if (!motor.grounded) { bend = 30; bendR = 62; }
            if (motor.cc.height < 1.5f) { bend = 12; bendR = 70; }
            kneeL.localRotation = Quaternion.Slerp(kneeL.localRotation, Quaternion.Euler(Mathf.Clamp(bend, 2, 110), 0, 0), q);
            kneeR.localRotation = Quaternion.Slerp(kneeR.localRotation, Quaternion.Euler(Mathf.Clamp(bendR, 2, 110), 0, 0), q);
            // La cadera contonea y la cintura lo compensa; el pie busca quedar plano.
            hips.localRotation = Quaternion.Slerp(hips.localRotation, Quaternion.Euler(0, s * 9 * k * dir + Mathf.Clamp(lv.x, -8, 8) * 2.5f, Mathf.Cos(stride) * 3 * k), q);
            float flat = motor.grounded && motor.cc.height > 1.5f ? .75f : .15f;
            ankleL.localRotation = Quaternion.Euler(Mathf.Clamp(-(Mathf.DeltaAngle(0, hipL.localEulerAngles.x) + Mathf.DeltaAngle(0, kneeL.localEulerAngles.x)) * flat, -35, 45), 0, 0);
            ankleR.localRotation = Quaternion.Euler(Mathf.Clamp(-(Mathf.DeltaAngle(0, hipR.localEulerAngles.x) + Mathf.DeltaAngle(0, kneeR.localEulerAngles.x)) * flat, -35, 45), 0, 0);
            float twist = arms.D.slot == 0 ? 24 : 0; // el hombro izquierdo se adelanta para sujetar el arma
            torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(lean + pitch * .45f, twist + swing * -70 - s * 9 * k * dir - Mathf.Clamp(lv.x, -8, 8) * 2.5f, -lv.x * .9f), q);
            head.localRotation = Quaternion.Euler(pitch * .4f - lean * .8f, swing * 60 - twist, 0);
            hand.localPosition = Quaternion.Euler(0, -twist, 0) * new Vector3((lost & 2) != 0 ? -.14f : .14f, .37f, .38f - shotKick * .06f);
            hand.rotation = Quaternion.Euler(pitch + (arms.reloadLeft > 0 ? 40 : 0) - shotKick * 5, yaw - swing * 80, 0);
            int sl = arms.D.slot;
            if (lost == 0 || (lost & 2) == 0) Reach(armR, elbowR, hand.TransformPoint(0, -.09f, -.1f), body.rotation * new Vector3(.55f, -1, -.25f));
            Reach(armL, elbowL, (lost & 2) != 0 ? hand.TransformPoint(0, -.09f, -.1f) : sl == 0 ? hand.TransformPoint(-.04f, -.05f, .14f) : sl == 1 ? hand.TransformPoint(-.04f, -.1f, -.07f) : (Covering() is int cv && cv >= 0 && cv != 2 ? Spot(cv, out var cn) + cn * .07f : torso.TransformPoint(-.34f, .12f, .32f)), body.rotation * new Vector3(-.6f, -1, -.1f));
            wristR.rotation = Quaternion.Slerp(wristR.rotation, hand.rotation, .7f); wristL.rotation = Quaternion.Slerp(wristL.rotation, hand.rotation * Quaternion.Euler(0, 25, 80), sl == 0 ? .7f : .4f);
            Paint(dt);
        }

        void Paint(float dt)
        {
            if (Rig && firstPerson) return;
            if (!firstPerson)
            {
                Color e = Color.white * (flash * (Cfg.Gore > 0 ? .25f : .7f)); block.Clear(); if (flash > 0) block.SetColor("_Emit", e); if (Cfg.Gore > 0) block.SetFloat("_Soak", soak);
                if (soak > .3f && Random.value < dt * soak * 9) Gore.I.Drip(Chest + Random.insideUnitSphere * .2f);
                foreach (var m in skin)
                {
                    if (!m) continue;
                    m.SetPropertyBlock(block);
                }
                if (Rig) { block.SetFloat("_Rest", 1); Rig.Skin.SetPropertyBlock(block); }
            }
        }
    }

    /// Cerebro de los bots: buscan, esquivan, saltan, se deslizan y apuntan con error humano.
    public partial class BotBrain
    {
        public static readonly string[] Levels = { "Fácil", "Normal", "Difícil", "Extrema" };
        static readonly float[] React = { .75f, .45f, .28f, .16f }, Error = { 6.5f, 3.6f, 2f, 1.1f }, Turn = { 170, 290, 430, 640 }, Moves = { .15f, .45f, .8f, 1.1f };

        readonly Fighter me;
        readonly int lvl;
        readonly UnityEngine.AI.NavMeshPath path = new UnityEngine.AI.NavMeshPath();
        Fighter target;
        float think, seen, strafeT, strafe = 1, slideT, stuck, seed, unseen, seedJump, burstT, pathT;
        Vector3 goal;
        int corner;
        Vector3 lastPos;

        public BotBrain(Fighter f, int level) { me = f; lvl = level; seed = Random.value * 100; }
        public void Reset() { target = null; seen = 0; think = 0; pathT = 0; unseen = 5; goal = me.transform.position; path.ClearCorners(); }
        public void Alert(Fighter from) { if (from != me && from.alive && (target == null || Random.value < .4f)) { target = from; unseen = Mathf.Min(unseen, .5f); } }

        /// En la Zona no persiguen a quien esta a salvo ni a quien esta en la otra parte del mapa.
        bool Off(Fighter f) => Arena.I.IsZone && (Arena.I.Safe(f.transform.position) || Arena.Toy(f.transform.position) != Arena.Toy(me.transform.position));
        bool Sees(Fighter t) => !Physics.Linecast(me.Eye, t.Chest, Lay.WorldMask) && !Fx.I.SmokeBlocks(me.Eye, t.Chest);

        // ---------- Ordenes del jugador ----------
        public Vector3? post; public string order = ""; public float orderT; Fighter captain; Vector3 holdAt; float rest; bool resting;
        public void Order(string o, Fighter who) { order = o; orderT = 25; captain = who; holdAt = me.transform.position; pathT = 0; }
        bool Led => orderT > 0 && order != "ataca" && captain && captain.alive;
        Vector3 Post() => order == "quieto" ? holdAt : captain.transform.position - Quaternion.Euler(0, captain.yaw, 0) * Vector3.forward * (order == "cubre" ? 1.8f : 2.4f);

        /// En la sala: pasea, se para a mirar y acude al circulo si le toca.
        public Cmd Stroll(float dt)
        {
            var c = Cmd.None; pathT -= dt; rest -= dt; orderT -= dt; var p = me.transform.position; bool urgent = post != null || Led; Vector3 want = post ?? (Led ? Post() : goal);
            if (Flat(want - p).magnitude < (post != null ? .3f : Led ? 1.2f : .9f))
            {
                if (!urgent) { if (!resting) { resting = true; rest = Random.Range(2f, 7f); } else if (rest < 0) { resting = false; goal = Arena.I.RandomSpot(p) + new Vector3(Random.Range(-1.5f, 1.5f), 0, Random.Range(-1.5f, 1.5f)); pathT = 0; } }
                var pl = Game.I.player; if (pl && Flat(pl.transform.position - p).magnitude < 9) Face(pl.transform.position - p, 4 * dt); return c;
            }
            if (pathT <= 0) { pathT = .5f; if (UnityEngine.AI.NavMesh.SamplePosition(p, out var a, 4, -1) && UnityEngine.AI.NavMesh.SamplePosition(want, out var b, 4, -1)) { UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, -1, path); corner = 1; } }
            var cs = path.corners; while (corner < cs.Length - 1 && Flat(cs[corner] - p).magnitude < .7f) corner++;
            Vector3 dir = Flat((corner < cs.Length && Flat(want - p).magnitude > 1.2f ? cs[corner] : want) - p).normalized; Face(dir, 8 * dt);
            stuck = (p - lastPos).magnitude < dt ? stuck + dt : 0; lastPos = p; if (stuck > 1.2f) { stuck = 0; c.jump = true; if (!urgent) { goal = Arena.I.RandomSpot(); pathT = 0; } }
            var l = Quaternion.Euler(0, -me.yaw, 0) * dir * (urgent ? .9f : .38f); c.move = new Vector2(l.x, l.z); return c;
        }
        void Face(Vector3 d, float k) { d.y = 0; if (d.sqrMagnitude < .01f) return; me.yaw = Mathf.LerpAngle(me.yaw, Quaternion.LookRotation(d).eulerAngles.y, k); me.pitch = Mathf.Lerp(me.pitch, 0, k); }

        public Cmd Think(float dt)
        {
            if (me.Role > 0) return HuntThink(dt);
            var c = Cmd.None; orderT -= dt;
            think -= dt; pathT -= dt; strafeT -= dt; slideT -= dt; seedJump -= dt; burstT -= dt;

            if (think <= 0)
            {
                think = .2f + Random.value * .1f;
                Fighter best = null; float bs = 1e9f;
                foreach (var f in Game.I.fighters)
                {
                    if (!f.alive || f.team == me.team || Off(f)) continue;
                    float s = (f.transform.position - me.transform.position).magnitude + (Sees(f) ? 0 : 25) - (f == target ? 7 : 0) - (1 - f.hp / Fighter.Max) * 5;
                    if (s < bs) { bs = s; best = f; }
                }
                if (best != target) { target = best; seen = 0; }
                PickWeapon(ref c);
            }

            bool los = target != null && target.alive && Sees(target);
            if (los) { seen += dt; unseen = 0; } else { seen = Mathf.Max(0, seen - dt * 2); unseen += dt; }
            float dist = target != null ? Vector3.Distance(me.Eye, target.Chest) : 99;
            var d = me.arms.D;

            // --- Moverse ---
            if (pathT <= 0)
            {
                pathT = .4f + Random.value * .2f;
                Vector3 want = target != null ? target.transform.position : Arena.I.RandomSpot(me.transform.position);
                if (unseen > 4 && Random.value < .3f) want = Arena.I.RandomSpot(me.transform.position);
                if (Led) want = Post();
                goal = want;
                if (UnityEngine.AI.NavMesh.SamplePosition(me.transform.position, out var a, 5, -1) && UnityEngine.AI.NavMesh.SamplePosition(goal, out var b, 6, -1))
                { UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, -1, path); corner = 1; }
            }
            Vector3 dir = Vector3.zero;
            var cs = path.corners;
            while (corner < cs.Length && Flat(cs[corner] - me.transform.position).magnitude < .9f) corner++;
            if (corner < cs.Length) dir = Flat(cs[corner] - me.transform.position).normalized;
            else if (target != null && !Led) dir = Flat(target.transform.position - me.transform.position).normalized;

            if (strafeT <= 0) { strafeT = .35f + Random.value * .9f; strafe = Random.value < .5f ? -1 : 1; }
            Vector3 mv = dir;
            if (los)
            {
                float ideal = d.kind == Kind.Melee ? 1 : d.scope || d.charge > 0 ? 24 : d.id == "cometa" ? 13 : d.range < 45 ? Mathf.Min(d.near, 7) : 14;
                Vector3 to = Flat(target.transform.position - me.transform.position).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, to) * strafe;
                float fwd = dist > ideal * 1.25f ? 1 : dist < ideal * .6f ? -.8f : 0;
                mv = (d.kind == Kind.Melee ? dir + side * .35f : (fwd > 0 ? dir : to * fwd) + side * (lvl == 0 ? .6f : 1)).normalized;
            }

            if (los && Led && (order == "quieto" || Flat(Post() - me.transform.position).magnitude > 6)) mv = dir;
            float mob = Moves[lvl] + (orderT > 0 && order == "ataca" ? .3f : 0);
            bool rush = corner < cs.Length && (cs[corner] - me.transform.position).magnitude > 7;
            if (seedJump <= 0)
            {
                seedJump = .5f + Random.value * 1.3f;
                float r = Random.value;
                if (r < .3f * mob) c.jump = true;
                else if (r < .55f * mob && me.motor.grounded) slideT = .55f;
                else if (r < .8f * mob && me.motor.dashes >= 1 && (rush || los)) c.dash = true;
            }
            c.slide = slideT > 0;

            // No caerse al vacio.
            if (!Ground(mv, 1.4f) || c.dash && !Ground(mv, 5.5f))
            {
                c.dash = false; c.slide = false;
                if (!Ground(mv, 1.4f)) { strafe = -strafe; strafeT = .5f; mv = Ground(dir, 1.2f) ? dir : Flat(Arena.I.Nearest(me.transform.position) - me.transform.position).normalized; }
            }
            stuck = (me.transform.position - lastPos).magnitude < Motor.Run * dt * .25f && mv.sqrMagnitude > .2f ? stuck + dt : 0;
            lastPos = me.transform.position;
            if (stuck > .35f) { c.jump = true; strafe = -strafe; strafeT = .4f; stuck = 0; pathT = 0; }

            // --- Apuntar ---
            Vector3 look = los || unseen < .6f && target != null ? target.Chest : me.Eye + (dir.sqrMagnitude > .1f ? dir : me.AimDir);
            if (los)
            {
                if (d.kind == Kind.Shot) { float t = dist / d.projSpeed; look += target.motor.vel * (t * .85f) + Vector3.up * (.5f * d.projGrav * t * t); if (d.id == "cometa" && target.motor.grounded) look.y -= .8f; }
                else if (lvl >= 2 && Mathf.PerlinNoise(seed, Time.time * .5f) > .55f) look = target.transform.position + Vector3.up * (target.motor.cc.height - .2f);
            }
            Vector3 e = Quaternion.LookRotation(look - me.Eye).eulerAngles;
            float err = los ? Error[lvl] * (1 + Mathf.Clamp01(1 - seen) * 1.2f + target.motor.FlatSpeed * .035f) : 0;
            float ny = (Mathf.PerlinNoise(seed, Time.time * 1.3f) - .5f) * 2 * err, np = (Mathf.PerlinNoise(seed + 50, Time.time * 1.3f) - .5f) * 1.4f * err;
            float px = Mathf.DeltaAngle(0, e.x);
            float gapY = Mathf.DeltaAngle(me.yaw, e.y + ny), gapP = px + np - me.pitch;
            float rate = Turn[lvl] * dt;
            me.yaw += Mathf.Clamp(gapY * Mathf.Min(1, 14 * dt), -rate, rate);
            me.pitch = Mathf.Clamp(me.pitch + Mathf.Clamp(gapP * Mathf.Min(1, 14 * dt), -rate, rate), -85, 85);

            // --- Curarse cuando nadie mira o si se acaba el tiempo ---
            Mend(ref c, unseen > 1.4f); if (me.care > 0) c.move *= .6f;

            // --- Disparar ---
            if (los && seen > React[lvl] && me.care == 0)
            {
                float off = Vector3.Angle(me.AimDir, look - me.Eye);
                if (burstT < -.9f - lvl * .5f) burstT = .35f - lvl * .09f; // pausas entre rafagas
                float reach = d.kind == Kind.Melee ? d.reach : d.range * .95f;
                c.fire = off < 3 + Error[lvl] * 1.5f + 40 / Mathf.Max(4, dist) && dist < reach && burstT <= 0;
                c.aim = dist > 16 && d.kind != Kind.Melee;
            }
            var local = Quaternion.Euler(0, -me.yaw, 0) * mv;
            c.move = new Vector2(local.x, local.z);
            return c;
        }

        /// Venda o jeringa. safe: nadie molesta ahora.
        void Mend(ref Cmd c, bool safe)
        {
            if (me.care > 0) return; if (safe && me.Role == 2 && me.LegCuts > 0 && me.CanCare(1)) { c.heal = 1; return; } bool rush = me.bleed > 0 && me.bleed < 9; if (!safe && !rush) return; if ((me.bleed > 0 || me.wounded || me.hp < Fighter.Max * .4f) && me.CanCare(1)) c.heal = 1; else if ((me.wounded || me.hp < Fighter.Max * .5f) && me.CanCare(2)) c.heal = 2;
        }

        void PickWeapon(ref Cmd c)
        {
            var a = me.arms;
            if (a.cur == 3) return;
            if (me.hp < Fighter.Max * .5f && a.slots[3].d.kind == Kind.Heal && a.slots[3].cool <= 0) { c.slot = 3; return; }
            float dist = target != null ? Vector3.Distance(me.transform.position, target.transform.position) : 50;
            if (target != null && seen > .3f && a.slots[3].d.kind == Kind.Throw && a.slots[3].cool <= 0 && dist > 7 && dist < 22 && Random.value < .04f + lvl * .03f) { c.slot = 3; return; }
            if (dist < 3 && lvl > 0 && seen > 0 && Random.value < .35f) { c.slot = 2; return; }
            if (a.cur == 2 && dist < 4.5f) return;
            bool Fit(int s) => dist < a.slots[s].d.range * .9f;
            if (a.reloadLeft > 0) { if (a.cur == 0 && dist < 13 && a.slots[1].ammo > 0 && lvl > 0 && Fit(1)) c.slot = 1; return; }
            int w = Fit(0) || !Fit(1) ? 0 : 1;
            if (a.cur == 1 && a.slots[1].ammo > 0 && seen > 0 && Fit(1)) return;
            if (a.cur != w) c.slot = w;
        }

        bool Ground(Vector3 dir, float ahead) => Physics.Raycast(me.transform.position + Vector3.up * .5f + dir * ahead, Vector3.down, 7, Lay.WorldMask);
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
