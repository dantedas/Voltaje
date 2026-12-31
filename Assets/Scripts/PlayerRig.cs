using UnityEngine;

namespace Voltaje
{
    /// Camara en primera persona, arma en pantalla y lectura de teclado, raton y pantalla tactil.
    public class PlayerRig : MonoBehaviour
    {
        public static PlayerRig I;
        public Camera cam;
        public Transform Tip;
        Camera gunCam;
        Transform gun, model, sight;
        /// Con mira propia la cruceta sobra al apuntar.
        public bool Sighted => sight && !Third && me && me.arms.aim > .55f;
        Fighter me;
        float kick, kickV, roll, fov = 95, bob, gunKick, swing, swingDir = 1, dip, step, orbit;
        Hands hands; Light torch, handL; Vector3 aimAt; int aimF = -1; float aimY, aimP, back = 3, dive, torchK = 1; bool veil;
        /// Tercera persona. Con mira telescopica se apunta siempre desde los ojos.
        public bool Third => me && me.alive && ThirdWanted && !(me.arms.S != null && me.arms.D.scope && me.arms.aim > .6f);
        static bool ThirdWanted => Game.I.Hunt ? Cfg.ThirdHunt : Cfg.Third;
        public static void SwapCamera() { if (Game.I.Hunt) Cfg.ThirdHunt = !Cfg.ThirdHunt; else Cfg.Third = !Cfg.Third; }
        /// Sitio de la camara detras del hombro, sin atravesar paredes.
        void Behind(out Vector3 p, out Quaternion q, bool move)
        {
            q = Quaternion.Euler(me.pitch, me.yaw, 0); float a = me.arms.aim, side = Mathf.Lerp(.75f, .6f, a), want = Mathf.Lerp(3.3f, 1.7f, a); Vector3 e = me.Eye + Vector3.up * .22f, s = q * Vector3.right; if (me.motor.act == Act.WallR) side = -side;
            float sd = Physics.SphereCast(e, .16f, s * Mathf.Sign(side), out var hs, Mathf.Abs(side), Lay.WorldMask) ? hs.distance : Mathf.Abs(side); e += s * (sd * Mathf.Sign(side)); float d = Physics.SphereCast(e, .18f, q * Vector3.back, out var hb, want, Lay.WorldMask) ? hb.distance : want; if (move) back = d < back ? d : Mathf.MoveTowards(back, d, Time.deltaTime * 6); p = e + q * Vector3.back * Mathf.Min(back, d);
        }
        /// Lo que hay bajo la cruceta visto desde la camara; el disparo sale del cuerpo hacia ese punto.
        public Vector3 ThirdAim()
        {
            Vector3 f = Quaternion.Euler(me.pitch, me.yaw, 0) * Vector3.forward; if (aimF == Time.frameCount && aimY == me.yaw && aimP == me.pitch) return (aimAt - me.Eye).normalized;
            Behind(out var p, out _, false); Vector3 o = p + f * Mathf.Max(0, Vector3.Dot(me.Eye - p, f)); aimAt = Fx.Trace(me, o, f, 200, 0, out var h) ? h.point : o + f * 120; if ((aimAt - me.Eye).magnitude < 1.4f) aimAt = me.Eye + f * 10; aimF = Time.frameCount; aimY = me.yaw; aimP = me.pitch; return (aimAt - me.Eye).normalized;
        }
        Vector2 sway;
        Vector3 deathPos;
        Fighter killer;

        public Vector3 TipWorld
        {
            get
            {
                // El arma se dibuja con otra camara: traducimos la punta a la camara principal.
                Vector3 v = gunCam.WorldToViewportPoint(Tip.position);
                return cam.ViewportToWorldPoint(new Vector3(v.x, v.y, Mathf.Max(.5f, v.z)));
            }
        }

        void Awake()
        {
            I = this;
            cam = gameObject.AddComponent<Camera>();
            cam.nearClipPlane = .06f; cam.farClipPlane = 260; cam.cullingMask = ~(1 << Lay.View); cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = false; cam.depth = 0;
            gameObject.AddComponent<AudioListener>();
            var g = new GameObject("Camara arma"); g.transform.SetParent(transform, false);
            gunCam = g.AddComponent<Camera>();
            gunCam.clearFlags = CameraClearFlags.Depth; gunCam.cullingMask = 1 << Lay.View; gunCam.nearClipPlane = .02f; gunCam.farClipPlane = 5; gunCam.fieldOfView = 58; gunCam.depth = 1; gunCam.allowHDR = false;
            gun = new GameObject("Arma").transform; gun.SetParent(g.transform, false);
            torch = new GameObject("linterna").AddComponent<Light>(); torch.transform.SetParent(transform, false); torch.type = LightType.Spot; torch.spotAngle = 62; torch.innerSpotAngle = 25; torch.range = 32; torch.intensity = 3.2f; torch.color = new Color(1, .95f, .82f); torch.enabled = false; torch.renderMode = LightRenderMode.ForcePixel; torch.shadows = LightShadows.None; torch.cullingMask = ~(1 << Lay.View); handL = new GameObject("luz de manos").AddComponent<Light>(); handL.transform.SetParent(transform, false); handL.transform.localPosition = new Vector3(-.3f, .5f, -.2f); handL.type = LightType.Point; handL.range = 5; handL.intensity = .9f; handL.cullingMask = 1 << Lay.View; handL.enabled = false;
            Look.Init(cam, gunCam);
        }

        public void Attach(Fighter f)
        {
            me = f; if (!f) foreach (Transform c in gun) Destroy(c.gameObject); killer = null; kick = kickV = roll = gunSoak = 0;
            if (f) f.arms.onFire = OnFire;
            else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        float gunSoak, gunDrip, limpV;
        /// El arma y los guantes se van empapando; luego gotean.
        public void Bloody(float k) { gunSoak = Mathf.Min(.85f, gunSoak + k); Gore.Soak(gun.gameObject, gunSoak); if (hands) { Gore.Soak(hands.gameObject, gunSoak); hands.Soak(gunSoak); } }

        public void OnDeath(Fighter by) { deathPos = me.transform.position + Vector3.up * 1.6f; killer = by == me ? null : by; }

        public void ShowWeapon(WeaponDef d)
        {
            foreach (Transform c in gun) Destroy(c.gameObject); if (model) Destroy(model.gameObject); bool r6 = Hands.Ready;
            string key = me ? ColorUtility.ToHtmlStringRGB(me.Suit) + me.suitSkin : ""; if (hands && (!r6 || hands.key != key)) { hands.gameObject.SetActive(false); Destroy(hands.gameObject); hands = null; } if (r6 && !hands) { Anatomy.Wear(me ? me.suitSkin : 0); hands = Hands.Make(gunCam.transform, me ? me.Suit : Pal.Cream, key); }
            model = new GameObject(d.id).transform; model.SetParent(r6 ? hands.Hand : gun, false);
            Tip = Weapons.Build(d, model, false, me ? me.ArmSkin(d) : 0); sight = model.Find("mira"); Anatomy.Wear(me ? me.suitSkin : 0);
            // Guantes
            if (r6) { hands.Hold(d, model); if (me) hands.Marks(me); }
            else if (d.slot != 3)
            {
                void Arm(Vector3 hand, Vector3 elbow)
                {
                    var a = new GameObject("brazo").transform; a.SetParent(model, false); a.localPosition = elbow; a.localRotation = Quaternion.LookRotation(hand - elbow);
                    Anatomy.Sleeve(a, me ? me.Suit : Pal.Cream); var fist = new GameObject("puño").transform; fist.SetParent(a, false); fist.localPosition = Vector3.forward * .19f; Anatomy.Hand(fist); foreach (var mr in a.GetComponentsInChildren<MeshRenderer>()) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    a.localPosition = hand - (hand - elbow).normalized * .27f;
                }
                Arm(d.slot == 2 ? new Vector3(0, -.01f, 0) : new Vector3(0, -.1f, -.05f), new Vector3(.12f, -.3f, -.4f));
                if (d.slot == 0) Arm(new Vector3(-.01f, -.055f, .27f), new Vector3(-.24f, -.3f, -.02f));
            }
            Geo.SetLayer(r6 ? model : gun, Lay.View);
            dip = r6 ? 0 : 1; swing = 0; if (gunSoak > 0) Bloody(0);
        }

        /// Las heridas o vendas del jugador cambiaron: tambien se ven en sus brazos.
        public void Marks() { if (hands && me) hands.Marks(me); }
        /// Extremo del brazo izquierdo visto desde los propios ojos.
        public Vector3 LeftHand() { Vector3 v = hands && hands.LeftTip(out var q) ? gunCam.WorldToViewportPoint(q) : new Vector3(.3f, .25f, .7f); v.z = Mathf.Max(.45f, v.z); return cam.ViewportToWorldPoint(v); }
        public void Catch(float from) { if (hands) hands.Catch(from); }

        void OnFire(WeaponDef d)
        {
            if (hands) hands.Fire(d, me.arms.aim);
            if (d.kind == Kind.Melee) { swing = 1; swingDir = -swingDir; return; }
            if (d.kind == Kind.Heal) return;
            float r = d.recoil * Mathf.Lerp(1, .7f, me.arms.aim);
            kickV += r * 14; me.yaw += Random.Range(-.12f, .12f) * r; me.pitch = Mathf.Max(-88, me.pitch - r * .22f);
            gunKick = Mathf.Min(1.3f, gunKick + .25f + d.recoil * .2f);
            if (d.slot != 3 && Look.Flash) { Look.Flash.color = Color.Lerp(d.color, new Color(1, .75f, .45f), .6f); Look.Flash.intensity = 3.4f; }
            if (Tip && d.slot != 3 && !Third)
            {
                var f = Geo.Make("fogonazo", Geo.Sphere(), FlashMat(d.color), Tip, Vector3.zero, new Vector3(0, 0, Random.value * 90), new Vector3(.11f, .16f, .2f) * ((d.rpm > 1200 ? .5f : .7f + d.recoil * .12f) / (hands ? Guns.SizeOf(d) * .8f : 1)), false);
                f.layer = Lay.View;
                Destroy(f, .035f);
            }
        }

        static readonly System.Collections.Generic.Dictionary<Color, Material> flashes = new System.Collections.Generic.Dictionary<Color, Material>();
        static Material FlashMat(Color c)
        {
            if (!flashes.TryGetValue(c, out var m)) flashes[c] = m = new Material(Mats.Glow()) { color = Color.Lerp(c, Color.white, .4f) };
            return m;
        }

        /// Entrada del jugador humano.
        public Cmd Read(float dt)
        {
            var c = Cmd.None;
            var a = me.arms;
            float zoom = Mathf.Lerp(1, a.D.adsFov, a.aim);
            var tc = Hud.I.touch;
            me.holdFire = Cfg.Touch; if (tc.Pressed("cam")) SwapCamera(); bool axe = me.Role == 1;

            if (Cfg.Deaf) return c;
            if (!Cfg.Touch)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    me.yaw += Input.GetAxisRaw("Mouse X") * 1.6f * Cfg.MouseSens * zoom;
                    me.pitch -= Input.GetAxisRaw("Mouse Y") * 1.6f * Cfg.MouseSens * zoom;
                }
                c.move = new Vector2((Key(KeyCode.D) ? 1 : 0) - (Key(KeyCode.A) ? 1 : 0), (Key(KeyCode.W) ? 1 : 0) - (Key(KeyCode.S) ? 1 : 0));
                c.jump = Input.GetKeyDown(KeyCode.Space);
                c.slide = Key(KeyCode.LeftControl) || Key(KeyCode.C);
                c.dash = Input.GetKeyDown(KeyCode.LeftShift);
                c.fire = Input.GetMouseButton(0); c.aim = Input.GetMouseButton(1); c.reload = Input.GetKeyDown(KeyCode.R);
                for (int i = 0; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) c.slot = i;
                if (Input.GetKeyDown(KeyCode.Q)) c.slot = a.last;
                if (Input.GetKeyDown(KeyCode.F)) c.slot = 2; if (Input.GetKeyDown(KeyCode.V)) SwapCamera(); if (axe && Input.GetMouseButtonDown(1)) c.slot = 3;
                if (Input.GetKeyDown(KeyCode.G)) c.slot = 3; c.roll = Input.GetKeyDown(KeyCode.E); c.grab = Input.GetKeyDown(KeyCode.H); c.heal = Input.GetKeyDown(KeyCode.X) ? 1 : Input.GetKeyDown(KeyCode.Z) ? 2 : 0;
                float w = Input.mouseScrollDelta.y;
                if (Mathf.Abs(w) > .1f) c.slot = axe ? 1 - Mathf.Min(1, a.cur) : ((a.cur > 2 ? 0 : a.cur) + (w > 0 ? 2 : 1)) % 3;
            }
            else
            {
                Vector2 l = tc.look * (180f / Screen.height) * .9f * Cfg.TouchSens * zoom;
                var foe = Cfg.AimAssist ? NearCrosshair(out float ang) : null;
                if (foe) l *= .6f; // la mira se frena sobre el rival
                me.yaw += l.x; me.pitch -= l.y;
                if (foe && (l.sqrMagnitude > .0001f || tc.move.sqrMagnitude > .05f))
                {
                    var e = Quaternion.LookRotation(foe.Chest - me.Eye).eulerAngles;
                    me.yaw += Mathf.DeltaAngle(me.yaw, e.y) * Mathf.Min(1, 3.2f * dt);
                    me.pitch += Mathf.DeltaAngle(me.pitch, e.x) * Mathf.Min(1, 1.8f * dt);
                }
                c.move = tc.move; c.jump = tc.Pressed("jump"); c.slide = tc.Held("slide"); c.dash = tc.Pressed("dash"); c.roll = tc.Pressed("roll"); c.grab = tc.Pressed("grab"); c.heal = tc.Pressed("band") ? 1 : tc.Pressed("shot") ? 2 : 0;
                c.fire = tc.Held("fire") || tc.Held("fire2"); c.aim = tc.aimOn; if (axe) { tc.aimOn = c.aim = false; if (tc.Pressed("aim")) c.slot = 3; } c.reload = tc.Pressed("reload");
                for (int i = 0; i < 4; i++) if (tc.Pressed("slot" + i)) c.slot = i;
                if (Cfg.AutoFire && Fx.Trace(me, me.Eye, me.AimDir, a.D.kind == Kind.Melee ? a.D.reach : Mathf.Min(a.D.range, 90), .05f, out var h) && h.collider.gameObject.layer == Lay.Fighter && Game.I.state == Game.State.Fight) c.fire = true;
            }
            me.pitch = Mathf.Clamp(me.pitch, -88, 88);
            return c;
        }

        static bool Key(KeyCode k) => Input.GetKey(k);

        Fighter NearCrosshair(out float best)
        {
            Fighter r = null; best = 5.5f;
            foreach (var f in Game.I.fighters)
            {
                if (!f.alive || f.team == me.team) continue;
                float a = Vector3.Angle(me.AimDir, f.Chest - me.Eye);
                if (a < best && !Physics.Linecast(me.Eye, f.Chest, Lay.WorldMask) && !Fx.I.SmokeBlocks(me.Eye, f.Chest)) { best = a; r = f; }
            }
            return r;
        }

        void LateUpdate()
        {
            var g = Game.I;
            float dt = Time.deltaTime;
            bool free = Cfg.Deaf || !me || g.paused && Time.timeScale >= 0 || g.state == Game.State.MatchEnd || Cfg.Touch || g.autopilot || Picker.Seen;
            var want = free ? CursorLockMode.None : CursorLockMode.Locked;
            if (Cursor.lockState != want) { Cursor.lockState = want; Cursor.visible = free; }

            torch.enabled = handL.enabled = me && me.alive && g.Hunt; if (torch.enabled) { bool pred = me.Role == 1; torch.color = pred ? new Color(1, .3f, .2f) : new Color(1, .95f, .82f); float near = Physics.SphereCast(transform.position + transform.forward * (Third ? back + .7f : .3f), .2f, transform.forward, out var th, 9, Lay.HitMask) ? th.distance : 9; torchK = Mathf.Lerp(torchK, Mathf.Lerp(.22f, 1, near / 8), Time.deltaTime * 8); torch.intensity = (pred ? 2.5f : 3.2f) * torchK; torch.transform.localPosition = Third ? Vector3.forward * back : Vector3.zero; }
            if (!me)
            {
                orbit += Time.unscaledDeltaTime * 5;
                var q = Quaternion.Euler(24, orbit, 0);
                transform.SetPositionAndRotation(q * Vector3.back * 34 + Vector3.up * 3, q);
                cam.fieldOfView = 60; gunCam.enabled = false;
                return;
            }
            if (!me.alive)
            {
                gunCam.enabled = false; var mate = g.Hunt && g.state == Game.State.Fight ? g.fighters.Find(f => f.alive && f.Role == 2) : null;
                if (mate) { var mq = Quaternion.Euler(14, mate.yaw, 0); Vector3 mp = mate.Eye + mq * new Vector3(.5f, .3f, -3.4f); if (Physics.Linecast(mate.Eye, mp, out var mh, Lay.WorldMask)) mp = mh.point + mh.normal * .15f; transform.position = Vector3.Lerp(transform.position, mp, dt * 7); transform.rotation = Quaternion.Slerp(transform.rotation, mq, dt * 6); cam.fieldOfView = 62; return; }
                transform.position = Vector3.Lerp(transform.position, deathPos + Vector3.up * 1.5f, dt * 3);
                if (killer && killer.alive) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(killer.Chest - transform.position), dt * 6);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 70, dt * 4);
                return;
            }

            var m = me.motor; var a = me.arms; bool third = Third; if (me.FirstPerson == third) me.SetFirstPerson(!third);
            // Retroceso con muelle
            kick += kickV * dt; kickV -= (kick * 190 + kickV * 24) * dt;
            float lat = Vector3.Dot(m.vel, Quaternion.Euler(0, me.yaw, 0) * Vector3.right);
            roll = Mathf.Lerp(roll, -lat * .16f + (m.sliding ? 4 : 0) + (m.act == Act.WallL ? -11 : m.act == Act.WallR ? 11 : 0), dt * 9); dive = Mathf.Lerp(dive, m.act == Act.Roll ? 24 : m.act == Act.Back ? -13 : me.stuckAxe ? 9 : 0, dt * 9);
            step = Mathf.Lerp(step, -m.landKick, dt * 22); m.landKick = Mathf.MoveTowards(m.landKick, 0, dt * 1.6f);
            if (m.grounded && !m.sliding) bob += dt * m.FlatSpeed * .95f;
            float run = Mathf.Clamp01(m.FlatSpeed / Motor.Run) * (m.grounded && !m.sliding ? 1 : 0);
            // Cojera: la vista se hunde y se vuelca en cada paso con la pierna mala
            float hurtLeg = me.LegCuts > 0 && me.Legs == 2 && m.grounded && !m.sliding ? run + .15f : 0; limpV = Mathf.Lerp(limpV, hurtLeg > 0 ? Mathf.Clamp01(hurtLeg) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(bob)), .7f) : 0, dt * 12); float limpS = (me.cuts & 16) != 0 ? 1 : -1;
            transform.position = me.Eye + Vector3.up * (-limpV * .085f + step + Mathf.Sin(bob * 2) * .022f * run + me.Hop * .13f);
            transform.rotation = Quaternion.Euler(Mathf.Clamp(me.pitch - kick + dive, -89, 89) + limpV * 1.3f, me.yaw, roll + limpS * limpV * 2.3f);

            bool hide = third && back < (veil ? 1.25f : 1.05f); if (hide != veil || hide && Time.frameCount % 8 == 0) { veil = hide; if (third) me.Veil(hide); } // pegado a una pared, el cuerpo no tapa la vista
            if (third) { Behind(out var tp, out var tq, true); transform.position = tp + Vector3.up * step * .5f; transform.rotation = Quaternion.Euler(me.pitch - kick * .6f, me.yaw, roll * .3f); }
            // Campo de vision (horizontal a 16:9) con sensacion de velocidad
            float speedy = Mathf.InverseLerp(Motor.Run + 1, 26, m.FlatSpeed) * 13;
            float target = (Cfg.Fov + speedy) * Mathf.Lerp(1, a.D.adsFov, a.aim);
            fov = Mathf.Lerp(fov, target, 1 - Mathf.Exp(-14 * dt));
            cam.fieldOfView = 2 * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad / 2) / (16f / 9)) * Mathf.Rad2Deg;

            // Arma en pantalla
            bool scoped = a.D.scope && a.aim > .8f;
            gunCam.enabled = !scoped && !third; gunCam.fieldOfView = hands ? 70 : 58;
            gunKick = Mathf.Lerp(gunKick, 0, dt * 13); dip = Mathf.MoveTowards(dip, 0, dt * 5.5f); swing = Mathf.MoveTowards(swing, 0, dt * Mathf.Clamp(a.D.rpm / 38f, 2, 6));
            Vector2 look = Cfg.Touch ? Hud.I.touch.look * .06f : new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            sway = Vector2.Lerp(sway, Vector2.ClampMagnitude(look, 4), dt * 10);
            if (hands)
            {
                // Los brazos ya traen su animacion; aqui solo va el balanceo y centrar la mira con el ojo.
                hands.Step(me, dt); var ht = hands.transform; ht.localScale = new Vector3(me.Mirror ? -1 : 1, 1, 1); ht.localPosition = Vector3.zero; ht.localRotation = Quaternion.identity; if (Input.GetKeyDown(KeyCode.I)) hands.Inspect(); hands.Knife(dt, me.motor.FlatSpeed < 12 && (int)me.motor.act == 0 && !me.motor.Swimming && a.aim < .1f); float free2 = 1 - a.aim * .85f, k2 = Mathf.SmoothStep(0, 1, a.aim); Vector3 off = new Vector3(Mathf.Sin(bob) * .012f * run - sway.x * .005f, -Mathf.Abs(Mathf.Cos(bob)) * .012f * run - sway.y * .004f - Mathf.Clamp(m.vel.y, -14, 14) * .0018f, 0) * free2; off.z -= gunKick * Mathf.Lerp(.03f, .012f, a.aim);
                if (sight && a.aim > 0) { Vector3 sp = gunCam.transform.InverseTransformPoint(sight.position); off += new Vector3(-sp.x, -sp.y, (a.D.adsFov < .7f ? .12f : .24f) * Guns.SizeOf(a.D) - sp.z) * k2; }
                if (a.charge > 0) off += Random.insideUnitSphere * (a.charge * .012f); ht.localPosition = off; ht.localRotation = Quaternion.Euler(-gunKick * 1.5f * free2, -sway.x * free2, (-lat * .4f + (m.sliding ? 9 : 0)) * free2);
                if (gunSoak > .15f && Tip && !third && (gunDrip -= dt) < 0) { gunDrip = Mathf.Lerp(.5f, .09f, gunSoak); Gore.I.Drip(TipWorld, .5f); gunSoak = Mathf.Max(.15f, gunSoak - .004f); } return;
            }
            Vector3 hip = a.D.slot == 2 ? new Vector3(.27f, -.22f, .42f) : new Vector3(.21f, -.19f, .46f), ads = sight ? new Vector3(-sight.localPosition.x, -sight.localPosition.y, (a.D.adsFov < .7f ? .085f : .2f) - sight.localPosition.z) : new Vector3(0, -.115f, .4f);
            Vector3 p = Vector3.Lerp(hip, ads, Mathf.SmoothStep(0, 1, a.aim));
            float loose = 1 - a.aim * .8f, rel = a.reloadLeft > 0 ? Mathf.Sin(Mathf.Clamp01(1 - a.reloadLeft / a.D.reload) * Mathf.PI) : 0;
            p += new Vector3(Mathf.Sin(bob) * .013f * run - sway.x * .006f, -Mathf.Abs(Mathf.Cos(bob)) * .014f * run - sway.y * .005f - Mathf.Clamp(m.vel.y, -14, 14) * .0022f, 0) * loose;
            p += new Vector3(0, -dip * .3f - rel * .12f, -gunKick * Mathf.Lerp(.075f, .028f, a.aim));
            Vector3 e = new Vector3(-gunKick * Mathf.Lerp(5, .7f, a.aim) + dip * 38 + rel * 32, -sway.x * 1.2f * loose, -lat * .5f * loose + rel * 28 + (m.sliding ? 14 * loose : 0));
            if (a.D.slot == 2)
            {
                float s = Mathf.Sin(swing * Mathf.PI);
                string ct = a.D.cut;
                if (ct == "sierra") { p += Random.insideUnitSphere * (swing > 0 ? .012f : .003f); s = swing > 0 ? .7f : 0; }
                e += ct == "sierra" ? new Vector3(-12 + s * 8, -s * 14, 0) : ct == "punta" ? new Vector3(-6, -4, 0) : a.D.id == "segadora" ? new Vector3(-30 + s * 28, 40 - s * 110, 0) : ct == "golpe" || a.D.id == "tala" ? new Vector3(-55 + s * 130, -10, 0) : ct == "garra" ? new Vector3(-10, -s * 35 * swingDir, 0) : new Vector3(-48 + s * 70, -s * 85, 20 + s * 60 * swingDir);
                p += ct == "punta" ? new Vector3(-s * .12f, s * .05f, s * .75f - .25f) : new Vector3(-s * .24f, s * .08f, s * .26f);
            }
            if (a.charge > 0) p += Random.insideUnitSphere * (a.charge * .012f);
            if (gunSoak > .15f && Tip && (gunDrip -= dt) < 0) { gunDrip = Mathf.Lerp(.5f, .09f, gunSoak); Gore.I.Drip(TipWorld, .5f); gunSoak = Mathf.Max(.15f, gunSoak - .004f); }
            if ((me.lost & 2) != 0) p.x = -p.x * (1 - a.aim) + p.x * a.aim; gun.localPosition = p; gun.localRotation = Quaternion.Euler(e);
        }
    }
}
