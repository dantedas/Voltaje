using System.Collections;
using UnityEngine;

namespace Voltaje
{
    /// Pruebas de agarre (14), heridas y curas (15), mapas grandes (16) y cacerias enteras en cada mapa grande (20 a 23).
    public partial class AutoTest
    {
        IEnumerator Nuevo()
        {
            var g = Game.I; g.autopilot = false; Banter.Voices = false;
            if (part == 14)
            {
                g.mode = 0; g.SetMap(0); g.StartMatch(); g.enabled = false; g.state = Game.State.Fight; g.timer = 999; g.banner = g.sub = ""; var me = g.player; var foe = g.fighters[1]; foe.brain = null;
                foreach (var id in new[] { "chispa", "sentencia", "tandem", "papelon", "horizonte", "colmillo", "susurro", "filo", "clavos", "garrote", "segadora", "tala" })
                {
                    int s = 0, w = -1; for (int q = 0; q < 3 && w < 0; q++) { s = q; w = Weapons.BySlot[q].FindIndex(d => d.id == id); } WeaponDef gd = null; if (w < 0) gd = id == "garrote" ? Weapons.Bat : null; if (w < 0 && gd == null) { Say("sin " + id); continue; }
                    void Arm(Fighter f) { if (gd == null) { f.loadout[s] = w; return; } }
                    Arm(me); Arm(foe); me.Revive(new Vector3(-20.4f, .05f, -22), 80); foe.Revive(new Vector3(-18.6f, .05f, -21.6f), 215); me.pitch = 6; if (gd != null) { me.arms.slots[2] = new Arsenal.Slot { d = gd }; foe.arms.slots[2] = new Arsenal.Slot { d = gd }; s = 2; }
                    if (s > 0) { me.arms.Select(s); foe.arms.Show(s); } yield return new WaitForSeconds(.6f); yield return Shot("a_" + id); if (s < 2) { for (float t = 0; t < .35f; t += Time.deltaTime) { me.arms.Tick(new Cmd { slot = -1, aim = true }, Time.deltaTime); yield return null; } yield return Shot("m_" + id); }
                }
            }
            if (part == 18)
            {
                Cfg.KillerLook = 1; Menu.I.Tab(3); typeof(Menu).GetField("suitPage", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(Menu.I, 2); Menu.I.Tab(3); yield return new WaitForSecondsRealtime(.8f); yield return Shot("menu_asesino"); Check("asesinos", Killers.All.Count >= 8, Killers.All.Count + " en total");
                g.mode = 4; Cfg.Part = 2; g.SetMap(9); g.StartMatch(); g.enabled = false; g.banner = g.sub = ""; foreach (var f in g.fighters) f.gameObject.SetActive(false); foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false; var cam = PlayerRig.I; cam.enabled = false; RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = Color.white * .55f; Vector3 c = new Vector3(0, .05f, -44);
                for (int i = 0; i < Killers.All.Count; i++)
                {
                    var f = Fighter.Spawn("k" + i, 1, false, Pal.Coral, Costumes.Cloth(Killers.All[i].name), 0); f.plain = true; bool hang = false; f.Monster(i); f.Revive(c, 180); f.arms.slots[0] = new Arsenal.Slot { d = f.style.melee }; f.arms.Show(0); var lt = new GameObject("foco").AddComponent<Light>(); lt.type = LightType.Point; lt.range = 9; lt.intensity = 2.2f; lt.transform.position = c + new Vector3(-1.6f, 2.6f, -2.6f);
                    IEnumerator Pose(float yaw, float speed, float time, bool strike) { f.remote = true; for (float t = 0; t < time; t += Time.deltaTime) { f.Take(hang ? c + Vector3.up * 1.3f : c, Quaternion.Euler(0, yaw, 0) * Vector3.forward * speed, yaw, 0, hang ? 128 | 4 : 1, 0); f.Ghost(Time.deltaTime); if (strike && t > time - .3f) { strike = false; f.OnShot(f.style.melee); } yield return null; } }
                    void Cam(float a, float d, float h) { cam.transform.position = c + Quaternion.Euler(0, a, 0) * Vector3.forward * d + Vector3.up * h; cam.transform.LookAt(c + Vector3.up * h * .78f); }
                    float D = f.Mech ? 3.7f : 2.5f, H = f.Mech ? 1.75f : 1.35f; Cam(186, D, H); yield return Pose(200, 0, .5f, false); yield return Shot("k" + i + "a"); yield return Pose(160, 7, .8f, false); yield return Shot("k" + i + "b"); yield return Pose(195, 0, .7f, true); yield return Shot("k" + i + "c"); yield return Pose(20, 0, .6f, false); yield return Shot("k" + i + "d"); if (f.Mech) { Cam(200, 1.6f, 2.35f); yield return Pose(205, 0, .6f, false); yield return Shot("k" + i + "f"); } if (f.style.power == Weapons.Roof) { hang = true; Cam(186, 4.2f, 1.6f); yield return Pose(130, 3, 1, false); yield return Shot("k" + i + "e"); } if (f.Mech) { hang = false; Cam(186, 3.7f, 1.5f); yield return Pose(200, 0, .6f, false); Gore.I.Kill(f, Weapons.Get(0, 0), false, new Vector3(0, 2, 3), f.Chest); f.gameObject.SetActive(false); yield return new WaitForSeconds(.35f); yield return Shot("k" + i + "g"); yield return new WaitForSeconds(1.2f); yield return Shot("k" + i + "h"); } Destroy(f.gameObject); Destroy(lt.gameObject);
                }
                foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = true; cam.enabled = true; g.enabled = true;
            }
            if (part == 19) yield return Poderes();
            if (part == 17)
            {
                Check("traje inicial de superviviente", Skins.Suit(Cfg.SuitSkin).kit != "", Skins.Suit(Cfg.SuitSkin).name); Menu.I.Tab(3); yield return new WaitForSecondsRealtime(.8f); yield return Shot("menu_aspecto");
                for (int d = 0; d < 2; d++)
                {
                    if (d == 0) { g.mode = 0; g.SetMap(0); } else { g.mode = 4; Cfg.Part = 2; g.SetMap(8); } g.StartMatch(); foreach (var f in g.fighters) if (d == 1 && f.bot && f.Role == 2) Check("bot superviviente", Skins.Suit(f.suitSkin).kit != "", Skins.Suit(f.suitSkin).name);
                    g.enabled = false; g.banner = g.sub = ""; foreach (var f in g.fighters) f.gameObject.SetActive(false); foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false; var l = new System.Collections.Generic.List<Fighter>(); Vector3 c = d == 0 ? new Vector3(-20, .05f, -20) : Arena.I.spots[0] + Vector3.up * .05f; Vector3 fw = d == 0 ? Vector3.right : -new Vector3(c.x, 0, c.z).normalized; var q = Quaternion.LookRotation(fw); var cam = PlayerRig.I; cam.enabled = false; if (d == 1) RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = Color.white * .5f;
                    for (int i = 0; i < 8; i++) { var f = Fighter.Spawn("m" + i, 0, false, Pal.Teal, Pal.C(Game.Suits[i % 6]), Skins.Survivor0 + i); f.plain = true; f.Revive(c + fw * 4 + q * Vector3.right * ((i - 3.5f) * 1.45f), q.eulerAngles.y + 180); f.arms.Select(1); l.Add(f); }
                    for (int v = 0; v < 2; v++) { cam.transform.position = c + fw * -1.6f + Vector3.up * 1.7f; cam.transform.rotation = q * Quaternion.Euler(6, 0, 0); foreach (var f in l) f.yaw = q.eulerAngles.y + (v == 0 ? 160 : -20); yield return new WaitForSeconds(.5f); yield return Shot("ropa" + d + (v == 0 ? "_frente" : "_espalda")); }
                    if (d == 0) { foreach (var f in l) { f.Damage(900, l[0], f.Chest, false, "Tándem", new Vector3(3, 1, 0)); } yield return new WaitForSeconds(1.2f); yield return Shot("ropa_gore"); }
                    foreach (var f in l) if (f) Destroy(f.gameObject); foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = true; cam.enabled = true; g.enabled = true;
                }
            }
            if (part == 15) yield return Heridas();
            if (part == 16)
            {
                g.mode = 4; Cfg.Part = 1; g.SetMap(8); Menu.I.Tab(0); yield return new WaitForSecondsRealtime(.3f); yield return Shot("menu_juego"); Menu.I.Tab(5); yield return new WaitForSecondsRealtime(.2f); yield return Shot("menu_controles"); Cfg.ForceTouch = true; Menu.I.Tab(5); yield return new WaitForSecondsRealtime(.2f); yield return Shot("menu_controles_t"); Cfg.ForceTouch = false; Cfg.Part = 2; Cfg.ThirdHunt = false; var path = new UnityEngine.AI.NavMeshPath();
                for (int mp = Arena.Big0; mp < Arena.Hall; mp++)
                {
                    g.SetMap(mp); g.StartMatch(); g.enabled = false; g.banner = g.sub = ""; yield return null; int bad = 0, n = 0; var all = new System.Collections.Generic.List<Vector3>(Arena.I.spots); all.AddRange(Arena.I.outs); Hunt.I.Clear(); yield return null; Physics.SyncTransforms();
                    foreach (var s in all) { n++; bool ok = UnityEngine.AI.NavMesh.SamplePosition(s, out var h, 1.5f, -1) && UnityEngine.AI.NavMesh.CalculatePath(all[0], h.position, -1, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete, clear = !Physics.CheckCapsule(s + Vector3.up * .5f, s + Vector3.up * 1.4f, .4f, Lay.WorldMask); if (!ok || !clear) { bad++; Say("  punto malo " + s + " ruta=" + ok + " libre=" + clear); } }
                    int hb = 0; foreach (var s in Arena.I.hides) if (!UnityEngine.AI.NavMesh.SamplePosition(s, out var h, 1.2f, -1) || !UnityEngine.AI.NavMesh.CalculatePath(all[0], h.position, -1, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) { hb++; if (hb < 5) Say("  escondite sin ruta " + s); }
                    Check("puntos de " + Arena.Names[mp], bad == 0, (n - bad) + "/" + n + ", mapa " + Arena.I.edge); Check("escondites de " + Arena.Names[mp], hb == 0, Arena.I.hides.Count - hb + "/" + Arena.I.hides.Count);
                    for (int v = 0; v < 4; v++) { Vector3 at = all[v == 0 ? 0 : v == 1 ? 7 : v == 2 ? 10 : 13]; g.player.Revive(at + Vector3.up * .05f, Quaternion.LookRotation(new Vector3(v % 2 * 6, 0, 3) - at).eulerAngles.y); yield return new WaitForSeconds(.35f); yield return Shot("b" + mp + "_" + v); }
                    var cam = PlayerRig.I; float fr = 0, t = 0; while (t < 1.5f) { t += Time.unscaledDeltaTime; fr++; g.player.yaw += Time.unscaledDeltaTime * 120; yield return null; } Say($"  {fr / t:0} fps"); cam.enabled = false; bool fog = RenderSettings.fog; RenderSettings.fog = false; Color ac = RenderSettings.ambientSkyColor; RenderSettings.ambientSkyColor = Color.white * 1.5f; cam.transform.position = new Vector3(0, 95, -62); cam.transform.rotation = Quaternion.Euler(58, 0, 0); yield return null; yield return Shot("b" + mp + "_aire"); RenderSettings.fog = fog; RenderSettings.ambientSkyColor = ac; cam.enabled = true; g.enabled = true;
                }
            }
            if (part == 26) yield return Tienda(); else if (part == 27) yield return Muestras(); else if (part == 28) { yield return Morir(); yield return Cadena(); } else if (part == 29) yield return Vendas(); else if (part == 33) yield return Practica(); else if (part == 34) yield return Jefe(); else if (part == 43) yield return Filos(); else if (part == 42) yield return Charca(); else if (part == 41) yield return Conversar(); else if (part == 40) yield return Agarrar(); else if (part == 39) yield return LaZona(); else if (part == 38) yield return Vestir(); else if (part == 37) yield return Papel(); else if (part == 36) yield return Robotico(); else if (part == 35) yield return Miras(); else if (part >= 20)
            {
                g.mode = 4; Cfg.Part = part % 2 == 0 ? 2 : 1; g.level = 2; g.autopilot = true; Game.ForceLook = Cfg.KillerLook = new[] { 3, 1, 7, 2, 6, 4 }[part - 20]; int hang = 0, darks = 0, rams = 0, wasP = 0; g.SetMap(Arena.Big0 + (part - 20) % 4); g.StartMatch(); Game.Speed = 3; Time.timeScale = 3; float t = 0; int pic = 0, heals = 0, stuck = 0, sever = 0, roll = 0, hid = 0; var was = new System.Collections.Generic.Dictionary<Fighter, int>(); bool sawStuck = false;
                while (g.state != Game.State.MatchEnd && t < 420)
                {
                    t += Time.deltaTime; Time.timeScale = 3; bool any = false; if (Hunt.Killer) { var kk = Hunt.Killer; int np = (kk.motor.ceil ? 1 : 0) | (kk.Dark ? 2 : 0) | (kk.motor.chargeT > 0 || kk.motor.pounce ? 4 : 0); if ((np & 1) > (wasP & 1)) { hang++; if (hang < 3) yield return Shot("techo" + hang); } if ((np & 2) > (wasP & 2)) darks++; if ((np & 4) > (wasP & 4)) rams++; wasP = np; } foreach (var f in g.fighters) { was.TryGetValue(f, out int o); int now = f.care | f.lost << 2 | (f.motor.act >= Act.Roll ? 64 : 0) | (f.alive && f.Role == 2 && Hunt.Hiding(f) ? 128 : 0); if ((now & 3) > 0 && (o & 3) == 0) heals++; if ((now >> 2 & 15) > (o >> 2 & 15)) sever++; if ((now & 64) > (o & 64)) roll++; if ((now & 128) > (o & 128)) hid++; was[f] = now; any |= f.stuckAxe; } if (any && !sawStuck) stuck++; sawStuck = any;
                    if (t > 10 + pic * 24 && pic < 6) { yield return Shot("c" + pic); pic++; } yield return null;
                }
                Game.Speed = 1; Time.timeScale = 1; Check("caceria en " + Arena.Names[g.map], g.state == Game.State.MatchEnd, $"{t:0} s, generadores {Hunt.I.DoneCount}, escapan {Hunt.I.free.Count}, curas {heals}, hachas clavadas {stuck}, miembros {sever}, volteretas {roll}, escondidos {hid}, {Killers.Get(Cfg.KillerLook).name}: techo {hang}, oscuro {darks}, saltos {rams}");
            }
        }

        /// Estudio con luz: heridas, mano que cubre, cojera, vendaje y muñones, de frente.
        IEnumerator Vendas()
        {
            var g = Game.I; g.mode = 4; Cfg.Part = 2; g.SetMap(9); g.StartMatch(); g.enabled = false; g.banner = g.sub = ""; foreach (var f in g.fighters) f.gameObject.SetActive(false); foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false; var cam = PlayerRig.I; cam.enabled = false; RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = Color.white * .7f; Vector3 c = new Vector3(0, .05f, -44); var lt = new GameObject("foco").AddComponent<Light>(); lt.type = LightType.Point; lt.range = 9; lt.intensity = 2.4f; lt.transform.position = c + new Vector3(-1.6f, 2.6f, -3);
            var l = new System.Collections.Generic.List<Fighter>(); for (int i = 0; i < 4; i++) { var f = Fighter.Spawn("v" + i, 0, false, Pal.Teal, Pal.C(Game.Suits[i]), Skins.Survivor0 + i * 2); f.plain = true; f.remote = true; f.Revive(c + Vector3.right * (i - 1.5f) * 1.35f, 180); f.arms.slots[0] = new Arsenal.Slot { d = Weapons.Bat }; f.arms.Show(0); l.Add(f); }
            cam.transform.position = c + new Vector3(0, 1.45f, -3.7f); cam.transform.LookAt(c + Vector3.up * .95f);
            IEnumerator Go(float speed, float t, float yaw = 180) { while (t > 0) { t -= Time.deltaTime; for (int i = 0; i < 4; i++) { l[i].Take(c + Vector3.right * (i - 1.5f) * 1.35f, Quaternion.Euler(0, yaw, 0) * Vector3.forward * speed, yaw, 0, 1, 0); l[i].Ghost(Time.deltaTime); } yield return null; } }
            int[][] set = { new[] { 0, 2, 3, 4 }, new[] { 5, 6, 1, 0 } };
            for (int k = 0; k < 2; k++)
            {
                foreach (var f in l) f.Revive(f.transform.position, 180); for (int i = 0; i < 4; i++) { l[i].arms.slots[0] = new Arsenal.Slot { d = Weapons.Bat }; l[i].arms.Show(0); l[i].Cut(set[k][i]); } yield return Go(0, .9f, 170); yield return Shot("s" + k + "_1herida"); for (int q = 0; q < 3; q++) { yield return Go(5.5f, q == 0 ? .6f : .13f, 150); yield return Shot("s" + k + "_2cojea" + q); }
                foreach (var f in l) f.SetCare(1); yield return Go(0, 1.35f, 180); yield return Shot("s" + k + "_3vendando"); foreach (var f in l) { f.SetCare(0); f.Cure(1); } yield return Go(0, .7f, 170); yield return Shot("s" + k + "_4vendado"); if (k == 1) { yield return Go(0, .7f, 0); yield return Shot("s" + k + "_5espalda"); }
            }
            foreach (var f in l) f.Revive(f.transform.position, 180); for (int i = 0; i < 4; i++) { l[i].arms.slots[0] = new Arsenal.Slot { d = Weapons.Bat }; l[i].arms.Show(0); l[i].Sever(i, Vector3.up); } yield return Go(0, 2, 170); yield return Shot("s2_1perdido"); foreach (var f in l) f.SetCare(1); yield return Go(0, 1.35f, 170); yield return Shot("s2_2vendando"); foreach (var f in l) { f.SetCare(0); f.Cure(1); } yield return Go(0, .7f, 170); yield return Shot("s2_3vendado"); yield return Go(0, .5f, 110); yield return Shot("s2_4lado"); yield return Go(0, .5f, 250); yield return Shot("s2_5lado");
            Check("muñones vendados", l.TrueForAll(f => f.wraps >> 7 == f.lost && f.bleed == 0), ""); foreach (var f in l) Destroy(f.gameObject); foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = true; cam.enabled = true; g.enabled = true;
        }

        /// Cada asesino en manos del jugador: arma, habilidad y daño.
        IEnumerator Poderes()
        {
            var g = Game.I; g.mode = 4; Cfg.Part = 1; Fighter.SeverK = 0; g.SetMap(Arena.Big0); Cmd mine = Cmd.None; Game.Puppet = f => f == g.player ? mine : Cmd.None;
            for (int i = 0; i < Killers.All.Count && i < 8; i++)
            {
                Cfg.KillerLook = i; Cfg.ThirdHunt = false; g.StartMatch(); foreach (var f in g.fighters) f.brain = null; g.state = Game.State.Fight; g.timer = 400; g.banner = g.sub = ""; var k = g.player; var v = g.fighters.Find(f => f.Role == 2); string n = Killers.All[i].name; Vector3 a = Arena.I.spots[0] + Vector3.up * .05f, dir = -new Vector3(a.x, 0, a.z).normalized; Physics.SyncTransforms();
                // Un sitio a cubierto y con el camino libre
                bool roof = false; foreach (var sp in Arena.I.spots) for (int q = 0; q < 8 && !roof; q++) { Vector3 d = Quaternion.Euler(0, q * 45, 0) * Vector3.forward, o = sp + d * 1.7f + Vector3.up; bool up = Physics.Raycast(o, Vector3.up, 8, Lay.WorldMask) && Physics.Raycast(o + d * 3, Vector3.up, 8, Lay.WorldMask); if (up && !Physics.SphereCast(o, .5f, d, out _, 7.5f, Lay.WorldMask) && Physics.Raycast(o + d * 6, Vector3.down, 1.6f, Lay.WorldMask)) { roof = true; a = o - Vector3.up * .95f; dir = d; } }
                float yw = Quaternion.LookRotation(dir).eulerAngles.y; k.Revive(a, yw); v.Revive(a + dir * 2.2f, yw + 180); v.shield = k.shield = 0; mine = Cmd.None; yield return new WaitForSeconds(.7f); yield return Shot("p" + i + "_quieto"); Check(n + " lleva " + k.style.melee.name, k.arms.slots[0].d == k.style.melee && k.arms.slots[3].d == k.style.power, k.style.power.name);
                float h0 = v.hp; mine = Cmd.None; mine.fire = true; yield return new WaitForSeconds(.2f); yield return Shot("p" + i + "_golpe"); mine = Cmd.None; yield return new WaitForSeconds(.3f); Check("golpea", v.hp < h0 || !v.alive, h0 + " -> " + v.hp); if (k.style.power.kind != Kind.Power) continue;
                string id = k.style.power.id; v.Revive(a + dir * 5.5f, yw + 180); k.Revive(a, yw); k.pitch = 0; yield return new WaitForSeconds(.6f); h0 = v.hp; mine.slot = 3; yield return null; yield return null; mine = Cmd.None;
                if (id == "techo")
                {
                    for (float t = 0; t < 2 && !(k.motor.ceil && k.motor.FlatSpeed < 1 && t > .9f); t += Time.deltaTime) yield return null; Check("se pega al techo", k.motor.ceil && k.transform.position.y > a.y + .8f, (k.transform.position.y - a.y).ToString("0.0") + " m, techo " + roof); yield return Shot("p" + i + "_techo"); Cfg.ThirdHunt = true; yield return new WaitForSeconds(.3f); yield return Shot("p" + i + "_techo3"); Cfg.ThirdHunt = false; Vector3 to = v.transform.position + Vector3.up * .6f - k.Eye; k.yaw = Quaternion.LookRotation(to).eulerAngles.y; k.pitch = -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg; yield return null; mine.slot = 3; yield return null; yield return null; mine = Cmd.None; yield return new WaitForSeconds(1.1f); Check("cae encima", v.hp < h0 && !k.motor.ceil, h0 + " -> " + v.hp + ", espera " + k.arms.slots[3].cool.ToString("0.0"));
                }
                else if (id == "embestida") { yield return new WaitForSeconds(.12f); yield return Shot("p" + i + "_poder"); yield return new WaitForSeconds(1); Check("embiste", v.hp < h0, h0 + " -> " + v.hp + ", avanza " + (k.transform.position - a).magnitude.ToString("0.0") + " m"); }
                else if (id == "salto") { yield return new WaitForSeconds(.25f); yield return Shot("p" + i + "_poder"); float top = k.transform.position.y - a.y; yield return new WaitForSeconds(1.6f); Check("salta", (k.transform.position - a).magnitude > 4 && !k.motor.pounce, "sube " + top.ToString("0.0") + ", avanza " + (k.transform.position - a).magnitude.ToString("0.0") + ", vida " + v.hp); }
                else { yield return new WaitForSeconds(.3f); Check(id == "sigilo" ? "se apaga" : "suelta niebla", k.Dark && k.Quiet, ""); Cfg.ThirdHunt = true; yield return new WaitForSeconds(.4f); yield return Shot("p" + i + "_poder"); Cfg.ThirdHunt = false; mine.fire = true; yield return new WaitForSeconds(.15f); mine = Cmd.None; Check("al atacar se le ve", !k.Dark, ""); }
                Check("hay que esperar", k.arms.slots[3].cool > 1, k.arms.slots[3].cool.ToString("0.0") + " s");
            }
            Game.Puppet = null;
        }

        /// En red: el invitado pierde un brazo, se venda y recibe el hacha.
        IEnumerator Heridas(bool host, System.Func<System.Func<bool>, float, IEnumerator> until)
        {
            var g = Game.I; Fighter.SeverK = 0; Cmd mine = Cmd.None; Game.Puppet = f => f == g.player ? mine : Cmd.None; yield return new WaitForSecondsRealtime(1); var v = host ? g.OfPeer(1) : g.player; var k = Hunt.Killer;
            if (host) v.Sever(0, Vector3.up); yield return until(() => v.lost == 1, 6); Check("brazo perdido en los dos", v.lost == 1 && v.bleed > 20, v.lost + " sangre " + v.bleed.ToString("0")); yield return new WaitForSecondsRealtime(.6f); yield return Shot("red_brazo");
            if (!host) { mine.heal = 1; yield return null; yield return null; mine.heal = 0; } else { yield return until(() => v.care == 1, 5); Check("veo como se venda", v.care == 1, ""); } yield return until(() => v.bleed <= 0, 8); Check("venda en los dos", v.bleed <= 0 && v.alive && v.lost == 1, v.bleed + " vendas " + v.bands); yield return new WaitForSecondsRealtime(1);
            if (host) { var ax = ThrownAxe.Launch(k, Weapons.AxeThrow, v.Chest, Vector3.zero); ax.StickPrey(v, v.Chest, Vector3.back); } yield return until(() => v.stuckAxe, 6); Check("hacha clavada en los dos", v.stuckAxe && v.wounded, ""); yield return new WaitForSecondsRealtime(1.5f); if (host && k.axe) k.axe.Recall(); yield return until(() => !v.stuckAxe && !k.axe, 8); Check("hacha recogida en los dos", !v.stuckAxe && !k.axe && v.wounded, ""); Game.Puppet = null;
        }

        IEnumerator Heridas()
        {
            var g = Game.I; g.mode = 4; Cfg.Part = 2; Game.ForceLook = 0; Cfg.ThirdHunt = true; Fighter.SeverK = 0; g.SetMap(Arena.Big0); g.StartMatch(); foreach (var f in g.fighters) f.brain = null; Cmd mine = Cmd.None, his = Cmd.None; var me = g.player; var kil = Hunt.Killer; Game.Puppet = f => f == me ? mine : f == kil ? his : Cmd.None;
            while (g.state != Game.State.Fight) yield return null; g.timer = 9999; Vector3 sp = Arena.I.spots[0] + Vector3.up * .05f; Vector3 dir = -new Vector3(sp.x, 0, sp.z).normalized; float yw = Quaternion.LookRotation(dir).eulerAngles.y; foreach (var f in g.fighters) if (f != me && f != kil) f.motor.Teleport(Arena.I.spots[5] + Vector3.up * .05f);
            void Reset(float gap) { mine = his = Cmd.None; me.Revive(sp + dir * gap, yw); kil.Revive(sp, yw); me.brain = kil.brain = null; }
            IEnumerator W(float t) { while (t > 0) { t -= Time.deltaTime; yield return null; } }
            IEnumerator Tap(System.Action<bool> a) { a(true); yield return null; yield return null; a(false); }
            float Run(Vector3 a) { Vector3 q = me.transform.position - a; q.y = 0; return q.magnitude; }
            // Hacha: clavada, caminando, de vuelta
            Reset(6); yield return W(.5f); kil.pitch = 0; float h0 = me.hp; his.slot = 3; yield return null; his.slot = -1; yield return W(.9f); Check("hacha clavada", me.stuckAxe && me.hp == h0 - 60 && kil.axe, h0 + " -> " + me.hp); yield return Shot("w_clavada"); Cfg.ForceTouch = true; yield return W(.3f); yield return Shot("w_tactil"); Cfg.ForceTouch = false; yield return W(.1f); Vector3 a0 = me.transform.position; mine.move = Vector2.up; yield return W(1); Check("con el hacha casi no se mueve", Run(a0) < 1.6f && Run(a0) > .2f, Run(a0).ToString("0.0") + " m/s"); yield return Shot("w_clavada2"); mine.heal = 1; yield return null; mine.heal = 0; yield return null; Check("no se cura con el hacha", me.care == 0, "");
            his.fire = true; yield return W(.4f); his.fire = false; Check("sin hacha no pega", kil.axe && me.hp == h0 - 60, ""); his.slot = 3; yield return null; his.slot = -1; yield return W(.12f); yield return Shot("w_vuelve"); yield return W(.9f); Check("hacha en la mano", !kil.axe && !me.stuckAxe && me.wounded, "");
            yield return W(2.6f); a0 = me.transform.position; yield return W(1); float limp = Run(a0); Check("herido va lento", limp > 3 && limp < 8, limp.ToString("0.0") + " m/s"); yield return Shot("w_cojea"); Cfg.ThirdHunt = false; yield return W(.3f); yield return Shot("w_cojea_1a");
            // Curas
            mine.move = Vector2.zero; mine.heal = 2; yield return null; mine.heal = 0; yield return W(.8f); yield return Shot("w_jeringa_1a"); Cfg.ThirdHunt = true; yield return W(.2f); yield return Shot("w_jeringa"); yield return W(1); Check("jeringa", !me.wounded && me.hp == Fighter.Max && me.shots == Fighter.StartShots - 1, me.hp + ""); me.hp = 50; mine.heal = 2; yield return null; mine.heal = 0; yield return W(1.9f); Check("jeringa da la mitad", me.hp == 150, me.hp + "");
            me.hp = 60; me.wounded = true; mine.heal = 1; yield return null; mine.heal = 0; yield return W(1.1f); yield return Shot("w_venda"); Cfg.ThirdHunt = false; yield return W(.3f); yield return Shot("w_venda_1a"); me.Damage(20, kil, me.Chest, false, "Hacha", Vector3.up); yield return null; Check("un golpe corta la venda", me.care == 0 && me.wounded && me.bands == Fighter.StartBands, ""); mine.heal = 1; yield return null; mine.heal = 0; yield return W(2.7f); Check("venda da toda la vida", me.hp == Fighter.Max && !me.wounded && me.bands == Fighter.StartBands - 1, me.hp + ""); Cfg.ThirdHunt = true;
            // Heridas por parte: se ven, se cubren, se vendan
            string[] pn = { "pecho", "espalda", "brazo_izq", "brazo_der", "pierna_izq", "pierna_der", "cabeza" };
            for (int i = 0; i < 7; i++)
            {
                Reset(6); Cfg.ThirdHunt = true; me.yaw = yw + (i == 1 ? 0 : 155); yield return W(.4f); me.Cut(i); Check("herida en " + pn[i], me.cuts == 1 << i && me.Covering() == i, ""); yield return W(.7f); yield return Shot("v_" + pn[i] + "_1"); if (i == 0 || i == 2 || i == 3) { Cfg.ThirdHunt = false; yield return W(.4f); yield return Shot("v_" + pn[i] + "_1a"); Cfg.ThirdHunt = true; yield return W(.3f); }
                if (i > 3 && i < 6) { me.yaw = yw + 90; yield return W(.1f); a0 = me.transform.position; mine.move = Vector2.up; yield return W(.5f); yield return Shot("v_" + pn[i] + "_anda"); yield return W(.5f); float rn = Run(a0); Check("cojea", rn > 5 && rn < 10.5f, rn.ToString("0.0") + " m/s"); mine.move = Vector2.zero; Reset(6); me.Cut(i); me.yaw = yw + 155; yield return W(.4f); }
                me.bands = 3; mine.heal = 1; yield return null; mine.heal = 0; yield return W(1.3f); yield return Shot("v_" + pn[i] + "_2"); yield return W(1.6f); Check("venda en " + pn[i], me.cuts == 0 && me.wraps == 1 << i && me.Covering() < 0, me.wraps + ""); yield return W(.3f); yield return Shot("v_" + pn[i] + "_3"); if (i == 2) { Cfg.ThirdHunt = false; yield return W(.4f); yield return Shot("v_" + pn[i] + "_3a"); Cfg.ThirdHunt = true; }
            }
            me.Cut(6); Check("otro golpe abre la venda", (me.wraps & 64) == 0 && me.cuts == 64, ""); me.shots = 2; mine.heal = 2; yield return null; mine.heal = 0; yield return W(2); Check("la jeringa quita el dolor, no la herida", me.cuts == 0 && (me.sores & 64) != 0 && me.wraps == 0, "");
            // Voltereta y salto atras
            Reset(6); yield return W(.4f); a0 = me.transform.position; mine.roll = true; mine.move = Vector2.up; yield return null; mine.roll = false; yield return W(.22f); yield return Shot("w_voltereta"); Check("voltereta", me.motor.act == Act.Roll || Run(a0) > 2, me.motor.act + " " + Run(a0).ToString("0.0")); yield return W(.5f); mine.move = Vector2.zero; yield return W(1.2f); a0 = me.transform.position; mine.roll = true; mine.move = Vector2.down; yield return null; mine.roll = false; mine.move = Vector2.zero; yield return W(.25f); yield return Shot("w_atras"); yield return W(.4f); float bk = Vector3.Dot(me.transform.position - a0, dir); Check("salto atras", bk < -1.2f && bk > -6, bk.ToString("0.0") + " m");
            // Miembros
            string[] nm = { "brazo_izq", "brazo_der", "pierna_izq", "pierna_der" };
            for (int i = 0; i < 4; i++)
            {
                Reset(6); yield return W(.4f); me.Sever(i, -dir + Vector3.up * .3f); yield return W(.25f); me.yaw = yw + 150; yield return W(.3f); yield return Shot("x_" + nm[i]); Check("pierde " + nm[i], me.lost == 1 << i && me.bleed > 28 && me.bleed < 30, me.bleed.ToString("0.0") + " s, arma " + me.arms.D.name); me.yaw = yw; a0 = me.transform.position; mine.move = Vector2.up; yield return W(1); Say("  velocidad " + Run(a0).ToString("0.0")); yield return Shot("x_" + nm[i] + "_anda"); Cfg.ThirdHunt = false; yield return W(.35f); yield return Shot("x_" + nm[i] + "_1a"); mine.move = Vector2.zero; mine.heal = 1; yield return null; mine.heal = 0; yield return W(1.2f); yield return Shot("x_" + nm[i] + "_venda_1a"); Cfg.ThirdHunt = true; yield return W(1.6f); Check("venda corta la sangre", me.bleed == 0 && me.lost == 1 << i && me.wraps == 128 << i, me.bleed + " " + me.wraps); me.yaw = yw + 150; yield return W(.4f); yield return Shot("x_" + nm[i] + "_vendado"); mine = Cmd.None;
            }
            Reset(6); yield return W(.3f); me.Sever(2, dir); float b0 = me.bleed; yield return W(1); me.Sever(3, dir); Check("un solo reloj", me.bleed < b0 - .8f, me.bleed.ToString("0.0")); yield return W(.6f); yield return Shot("x_sin_piernas"); a0 = me.transform.position; mine.move = Vector2.up; yield return W(1.2f); Check("se arrastra", Run(a0) > 1 && Run(a0) < 5, Run(a0).ToString("0.0")); yield return Shot("x_arrastra"); Cfg.ThirdHunt = false; yield return W(.3f); yield return Shot("x_arrastra_1a"); Cfg.ThirdHunt = true; me.bleed = 1; yield return W(1.3f); Check("se desangra a los cero", !me.alive, ""); yield return W(.5f); yield return Shot("x_desangrado");
            // Duelo: sin un brazo no hay arma larga
            Game.Puppet = null; g.mode = 0; g.SetMap(0); g.StartMatch(); me = g.player; g.fighters[1].brain = null; Game.Puppet = f => Cmd.None; while (g.state != Game.State.Fight) yield return null; g.timer = 9999; me.motor.Teleport(new Vector3(-20, .05f, -22)); me.yaw = 80; yield return W(.3f); me.Sever(1, Vector3.left); yield return W(.7f); Check("suelta el arma larga", me.arms.D.slot == 1, me.arms.D.name); yield return Shot("y_duelo_1a"); me.arms.Select(0); Check("no la puede sacar", me.arms.D.slot == 1, ""); Cfg.Third = true; me.yaw = 200; yield return W(.5f); yield return Shot("y_duelo_3a"); Game.Puppet = null; Fighter.SeverK = 1;
        }
    }
}