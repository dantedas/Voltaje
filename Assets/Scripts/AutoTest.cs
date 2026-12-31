using System.Collections;
using System.IO;
using UnityEngine;

namespace Voltaje
{
    /// Prueba automatica: Voltaje.exe -autotest <carpeta> [-parte 1..4] [-touch]. Comprueba el movimiento, juega solo y guarda capturas.
    public partial class AutoTest : MonoBehaviour
    {
        string dir; int errors, fails, part;

        void Awake()
        {
            var a = System.Environment.GetCommandLineArgs();
            dir = a[System.Array.IndexOf(a, "-autotest") + 1];
            Directory.CreateDirectory(dir); int pi = System.Array.IndexOf(a, "-parte"); part = pi < 0 ? 0 : int.Parse(a[pi + 1]);
            Application.runInBackground = true;
            Application.logMessageReceived += (m, s, t) => { if ((t == LogType.Exception || t == LogType.Error) && !m.StartsWith("Failed to capture")) { errors++; File.AppendAllText(dir + "/errores.txt", m + "\n" + s + "\n"); } };
            StartCoroutine(Run());
        }

        void Say(string s) => File.AppendAllText(dir + "/informe.txt", s + "\n");
        void Check(string n, bool ok, string v) { if (!ok) fails++; Say((ok ? "OK    " : "FALLO ") + n + "  " + v); }
        IEnumerator Shot(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(dir + "/" + n + ".png"); yield return null; yield return null; }

        /// Dos copias del juego en este equipo: 8 es el anfitrion y 9 el invitado, con un 5 % de paquetes perdidos.
        IEnumerator Red(bool host)
        {
            var g = Game.I; g.autopilot = false; Net.port = 27911; Net.loopback = true; Net.loss = .05f; Voice.mute = true; IEnumerator Until(System.Func<bool> ok, float max) { float t = 0; while (!ok() && t < max) { t += Time.unscaledDeltaTime; yield return null; } }
            if (host) { Net.Create("PRUEBA"); Check("sala creada", Net.Host && g.InLobby, Net.code); yield return Until(() => Net.peers.Count > 0, 25); }
            else { yield return new WaitForSecondsRealtime(3); Net.Enter("prueba"); yield return Until(() => Net.Client && g.InLobby && g.player, 15); }
            Check("conectados", Net.peers.Count == 1 && g.player, Net.status + " " + g.fighters.Count + " en la sala"); if (Net.peers.Count == 0) yield break; yield return new WaitForSecondsRealtime(1);
            var other = g.OfPeer(host ? 1 : 0); Check("veo al otro", other && other.remote, other ? other.nick : "no");
            Banter.Player(host ? "hola desde el anfitrion" : "hola desde el invitado"); yield return Until(() => other.said.Contains(host ? "invitado" : "anfitrion"), 6); Check("chat", other.said.Contains(host ? "invitado" : "anfitrion"), other.said);
            var tone = new float[Voice.Rate]; for (int i = 0; i < tone.Length; i++) tone[i] = Mathf.Sin(i * .2f) * .3f; for (int k = 0; k < 25; k++) { var fr = new float[Voice.Frame]; System.Array.Copy(tone, k * Voice.Frame, fr, 0, Voice.Frame); Voice.Feed(fr, Voice.Rate); yield return new WaitForSecondsRealtime(.04f); }
            var pv = Net.peers[host ? 1 : 0].voice; yield return Until(() => pv.packets > 12, 4); Check("voz", pv.packets > 12, pv.packets + " paquetes, fuerza " + pv.loud.ToString("0.00"));
            yield return new WaitForSecondsRealtime(1); g.player.motor.Teleport((host ? Lobby.I.booths[0].a : Lobby.I.booths[0].b) + Vector3.up * .05f); yield return new WaitForSecondsRealtime(1.2f); yield return Shot("red_sala");
            yield return Until(() => g.state == Game.State.Fight, 25); other = g.OfPeer(host ? 1 : 0); Check("empieza el duelo", g.state == Game.State.Fight && g.fighters.Count == 2 && other && other.team != g.player.team, g.state + " " + g.fighters.Count);
            if (g.state != Game.State.Fight) yield break; g.player.motor.Teleport(host ? new Vector3(-20, .05f, -22) : new Vector3(-16, .05f, -22)); g.player.yaw = host ? 90 : 270; yield return new WaitForSecondsRealtime(1); yield return Shot("red_duelo"); Check("posicion", (other.transform.position - (host ? new Vector3(-16, 0, -22) : new Vector3(-20, 0, -22))).magnitude < 1, other.transform.position + "");
            if (host) { yield return Until(() => g.player.hp < Fighter.Max || g.score[1] > 0, 8); Check("me hiere el invitado", g.player.hp < Fighter.Max || g.score[1] > 0, "vida " + g.player.hp); }
            else { float t = 0; while (t < 9 && g.state == Game.State.Fight) { t += Time.deltaTime; g.player.yaw = 270; g.player.pitch = 3; g.player.arms.Tick(new Cmd { slot = -1, fire = Time.frameCount % 3 > 0 }, Time.deltaTime); yield return null; } }
            yield return Until(() => g.score[0] + g.score[1] > 0, 12); Check("ronda igual en los dos", g.score[1] == 1 && g.score[0] == 0, g.score[0] + "-" + g.score[1]); yield return Shot("red_fin"); yield return Until(() => g.round == 2 && g.state == Game.State.Fight, 12); Check("segunda ronda", g.round == 2 && g.player.alive && g.player.hp == Fighter.Max, g.round + " vida " + g.player.hp);
            // Modo asesino en linea
            int kp = Cfg.Part; if (host) { yield return new WaitForSecondsRealtime(1); Cfg.Part = 2; Game.ForceLook = 0; g.level = 0; g.mode = 4; g.StartMatch(); }
            yield return Until(() => g.Hunt && g.state == Game.State.Fight && Hunt.I.gens.Count == Hunt.Count, 15); Check("asesino en linea", g.Hunt && g.fighters.Count == 5 && g.player.Role == 2 && Hunt.Killer && Hunt.Killer.bot, g.fighters.Count + " luchadores, " + Hunt.I.gens.Count + " generadores"); yield return Heridas(host, Until); if (host) { yield return new WaitForSecondsRealtime(1); foreach (var q in Hunt.I.gens) q.k = 1; } yield return Until(() => Hunt.I.open, 8); Check("salida abierta en los dos", Hunt.I.open, Hunt.I.DoneCount + ""); yield return Shot("red_asesino");
            if (host) { yield return new WaitForSecondsRealtime(.5f); g.player.motor.Teleport(Hunt.I.ExitAt + Vector3.up * .05f); } yield return Until(() => Hunt.I.free.Count > 0, 8); var hf = g.OfPeer(0); Check("el anfitrion escapa en los dos", Hunt.I.free.Count > 0 && (host ? g.player.escaped : hf && hf.escaped), Hunt.I.free.Count + " libres"); Cfg.Part = kp;
            int had = Shop.Saved; if (host) { yield return new WaitForSecondsRealtime(1.5f); g.EnterLobby(); yield return new WaitForSecondsRealtime(2); Check("sala otra vez", g.InLobby && Net.peers.Count == 1, ""); Owner.Test = true; Net.SendGift(1, 500); Check("aparece un asesino", Owner.Spawn(6, 1, true) == 1, ""); g.Pause(true); Menu.I.Tab(6); yield return null; yield return Shot("red_dueno"); g.Pause(false); yield return new WaitForSecondsRealtime(3); Owner.Expel(Net.peers[1]); Check("baneado", Net.peers.Count == 0 && Owner.Bans.Count == 1, ""); yield return new WaitForSecondsRealtime(7); Check("no vuelve a entrar", Net.peers.Count == 0, ""); Owner.Pardon(Owner.Bans[0]); yield return Until(() => Net.peers.Count > 0, 12); Check("perdonado, vuelve", Net.peers.Count == 1, ""); yield return new WaitForSecondsRealtime(2); Net.Leave(); }
            else { yield return Until(() => g.InLobby, 10); Check("sala otra vez", g.InLobby, ""); yield return Until(() => Shop.Saved == had + 500, 6); Check("me regalan voltios", Shop.Saved == had + 500, had + " -> " + Shop.Saved); yield return Until(() => g.fighters.Exists(f => f.boss), 6); var bs = g.fighters.Find(f => f.boss); Check("veo al asesino", bs && bs.remote && bs.Role == 1, ""); yield return Until(() => !Net.On, 14); Check("me banean", !Net.On && Net.status.Contains("baneado"), Net.status); yield return new WaitForSecondsRealtime(1); Net.Enter("127.0.0.1:27911"); yield return Until(() => !Net.On && !Net.Joining, 5); Check("no puedo volver", !Net.On && Net.status.Contains("baneado"), Net.status); yield return new WaitForSecondsRealtime(7); Net.Enter("127.0.0.1:27911"); yield return Until(() => Net.Client, 8); Check("me perdonan", Net.Client, Net.status); yield return Until(() => !Net.On, 14); Check("aviso de cierre", !Net.On, Net.status); }
        }

        IEnumerator Run()
        {
            var g = Game.I;
            yield return new WaitForSecondsRealtime(1);
            if (part == 0 || part == 1)
            {
            for (int i = 0; i < 6; i++) { Menu.I.Tab(i); yield return new WaitForSecondsRealtime(.2f); yield return Shot("menu" + i); }
            Menu.I.Tab(0);

            // 1) Movimiento medido con el motor real
            g.mode = 0; g.SetMap(0); g.StartMatch();
            var m = g.player.motor; g.enabled = false;
            float Sim(Cmd c, float t, float dt = 1 / 120f) { float top = 0; for (float s = 0; s < t; s += dt) { m.Tick(c, 90, dt); c.jump = c.dash = false; top = Mathf.Max(top, m.FlatSpeed); } return top; }
            Vector3 P() => m.transform.position;
            Vector3 lane = new Vector3(-20, .05f, -22.5f);
            var fwd = new Cmd { move = Vector2.up, slot = -1 };
            m.Teleport(lane); float run = Sim(fwd, .6f); Check("carrera", run > 10 && run < 11, run.ToString("0.0") + " m/s");
            m.Teleport(lane); Sim(fwd, .3f); var s1 = fwd; s1.slide = true; float sl = Sim(s1, .4f); Check("deslizamiento", sl > 15, sl.ToString("0.0") + " m/s");
            m.Teleport(lane); Sim(fwd, .1f); var ds = fwd; ds.dash = true; float dx = P().x; float da = Sim(ds, .2f); Check("impulso", da > 25, da.ToString("0.0") + " m/s, " + (P().x - dx).ToString("0.0") + " m");
            m.Teleport(lane); Sim(Cmd.None, .1f); var jp = Cmd.None; jp.jump = true; float y0 = P().y, hi = 0; m.Tick(jp, 0, 1 / 120f); for (int i = 0; i < 40; i++) { m.Tick(Cmd.None, 0, 1 / 120f); hi = Mathf.Max(hi, P().y - y0); }
            m.Tick(jp, 0, 1 / 120f); float h2 = hi; for (int i = 0; i < 60; i++) { m.Tick(Cmd.None, 0, 1 / 120f); h2 = Mathf.Max(h2, P().y - y0); } Check("salto / doble salto", hi > 1.4f && h2 > hi + 1, hi.ToString("0.0") + " / " + h2.ToString("0.0") + " m");
            m.Teleport(new Vector3(-23.3f, .05f, -15)); Sim(Cmd.None, .1f); Sim(jp, .3f); m.Tick(jp, 0, 1 / 120f); Check("salto de pared", m.vel.x > 5, "vx " + m.vel.x.ToString("0.0"));
            for (int map = part == 32 ? 3 : 0; map < (part == 31 ? 3 : Arena.Names.Length); map++)
            {
                g.SetMap(map);
                yield return null;
                int k = 0;
                foreach (var pad in Arena.I.pads)
                {
                    m.Teleport(pad.pos + Vector3.up * .05f); float top = 0; bool land = false; Vector3 at = default;
                    m.Tick(Cmd.None, 0, 1 / 120f);
                    for (int i = 0; i < 300 && !land; i++) { m.Tick(Cmd.None, 0, 1 / 120f); top = Mathf.Max(top, P().y); if (i > 10 && m.grounded) { land = true; at = P(); } }
                    Check($"plataforma {Arena.Names[map]} {k++}", land && at.y > -1, "cae en " + at + " altura " + top.ToString("0.0"));
                }
                int bad = 0; var path = new UnityEngine.AI.NavMeshPath();
                foreach (var s in Arena.I.spots)
                {
                    bool ok = UnityEngine.AI.NavMesh.SamplePosition(s, out var h, 1.5f, -1) && UnityEngine.AI.NavMesh.CalculatePath(Arena.I.spots[0], h.position, -1, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                    bool clear = !Physics.CheckCapsule(s + Vector3.up * .5f, s + Vector3.up * 1.4f, .4f, Lay.WorldMask);
                    if (!ok || !clear) { bad++; Say("  punto malo " + s + " ruta=" + ok + " libre=" + clear); }
                }
                Check("puntos de " + Arena.Names[map], bad == 0, (Arena.I.spots.Count - bad) + "/" + Arena.I.spots.Count);
            }
            g.enabled = true;

            }
            if (part == 0 || part == 2)
            {
            // 2) Todas las armas hacen daño a un blanco quieto
            g.SetMap(0); g.mode = 0; g.StartMatch(); g.state = Game.State.Fight; g.timer = 999; g.enabled = false;
            var me = g.player; var foe = g.fighters[1];
            for (int s = 0; s < 4; s++) for (int w = 0; w < Weapons.BySlot[s].Count; w++)
            {
                var d = Weapons.BySlot[s][w];
                if (d.boom == Boom.Smoke) continue;
                g.state = Game.State.Fight;
                me.loadout[s] = w; me.Revive(new Vector3(-20, .05f, -22), 90); foe.Revive(new Vector3(s == 2 ? -18 : -15, .05f, -22), 270); foe.brain = null;
                if (s == 3) me.hp = 40;
                me.pitch = s == 3 ? 4 : 2; float left = foe.hp, first = -1, t = 0; me.holdFire = true;
                if (s != 0) me.arms.Select(s);
                while (t < 3 && foe.alive) { var c = Cmd.None; c.fire = s != 3; me.arms.Tick(c, Time.deltaTime); t += Time.deltaTime; if (first < 0 && foe.hp < left) first = t; if (w % 5 == 0 && t > .3f && t < .3f + Time.deltaTime * 1.5f) yield return Shot("arma_" + d.id); yield return null; }
                bool good = d.kind == Kind.Heal ? me.hp > 130 : foe.hp < left;
                Check("arma " + d.name, good, d.kind == Kind.Heal ? "vida " + me.hp : (foe.alive ? "deja " + foe.hp.ToString("0") : "baja en " + t.ToString("0.00") + " s"));
            }
            g.enabled = true;

            }
            g.autopilot = true;
            if (part == 0 || part == 3 || part == 31 || part == 32)
            {
            // 3) Partidas completas de bots con la camara del jugador
            g.level = 2;
            for (int map = part == 32 ? 3 : 0; map < (part == 31 ? 3 : Arena.Big0); map++)
            {
                g.mode = map == 1 ? 3 : map == 2 ? 2 : 1; g.SetMap(map); g.StartMatch();
                int falls = 0, kills = 0, frames = 0; float t = 0;
                for (int i = 0; i < 5; i++)
                {
                    float w = 0; while (w < (i == 0 ? 3.8f : 5)) { w += Time.unscaledDeltaTime; t += Time.unscaledDeltaTime; frames++; yield return null; }
                    yield return Shot($"mapa{map}_{i}");
                }
                foreach (var f in g.fighters) { kills += f.kills; falls += f.deaths; }
                Check("partida en " + Arena.Names[map], kills > 0, $"bajas {kills}, muertes {falls}, ronda {g.round}, marcador {g.score[0]}-{g.score[1]}, {frames / t:0} fps");
            }
            g.Pause(true); yield return new WaitForSecondsRealtime(.2f); yield return Shot("pausa"); g.Pause(false);

            }
            if (part == 0 || part == 4)
            {
            // 4) Una partida hasta el final
            Time.timeScale = 1; g.mode = 0; g.level = 3; g.SetMap(0); g.StartMatch();
            float lim = 0; while (g.state != Game.State.MatchEnd && lim < 200) { lim += Time.unscaledDeltaTime; yield return null; }
            Check("fin de partida", g.state == Game.State.MatchEnd, $"{g.score[0]}-{g.score[1]} en {lim:0} s"); yield return new WaitForSecondsRealtime(.3f); yield return Shot("resultado");
            }
            if (part == 0 || part == 5)
            {
            // 5) Muestrario de gore
            g.autopilot = false; int keep = Cfg.Gore; Cfg.Gore = 2; g.mode = 0; g.SetMap(0); g.StartMatch(); g.enabled = false;
            foreach (var w in new[] { "Tándem", "Horizonte", "Trueno", "Cometa", "Filo", "Segadora", "Colmillo", "Clavos" })
            {
                g.state = Game.State.Fight; Gore.I.ClearBodies();
                g.player.Revive(new Vector3(-20, .05f, -22), 90); g.player.pitch = 14; var foe = g.fighters[1]; foe.Revive(new Vector3(-17.9f, .05f, -22.3f), 270); g.banner = g.sub = "";
                yield return new WaitForSeconds(.3f); if (w == "Tándem") { g.player.pitch = 9; yield return null; yield return Shot("luchador"); }
                bool hd = w == "Horizonte"; foe.Damage(900, g.player, hd ? foe.HeadT.position + Vector3.up * .15f : foe.Chest, hd, w, new Vector3(w == "Cometa" ? 5 : 2.5f, 1, 0));
                yield return new WaitForSeconds(.13f); yield return Shot("gore_" + w + "_a");
                if (w == "Colmillo") for (int i = 0; i < 40; i++) { var c = Gore.I.transform.GetComponentInChildren<Rigidbody>(); if (c) { Vector3 o = g.player.Eye; Gore.I.Shoot(o, (c.worldCenterOfMass - o).normalized, 30, 20); } yield return null; }
                yield return new WaitForSeconds(1.9f); var bd = Gore.I.ChestOf(); g.enabled = false; if (bd) { g.player.motor.Teleport(new Vector3(bd.position.x - 1.3f, .05f, Mathf.Max(-23, bd.position.z))); var ang = Quaternion.LookRotation(bd.worldCenterOfMass - g.player.Eye).eulerAngles; g.player.yaw = ang.y; g.player.pitch = ang.x; } yield return null; yield return Shot("gore_" + w + "_b");
                Check("gore " + w, Gore.I.CorpseCount == 1 && Gore.I.DecalCount > 5, Gore.I.DecalCount + " manchas");
            }
            Cfg.Gore = keep; g.enabled = true;
            }
            if (part == 6)
            {
                g.autopilot = false; g.mode = 0; g.SetMap(0); g.StartMatch(); g.state = Game.State.Fight; g.timer = 999; g.enabled = false; var me6 = g.player; g.banner = g.sub = "";
                for (int s = 0; s < 3; s++) for (int w = 0; w < Weapons.BySlot[s].Count; w++)
                {
                    var d = Weapons.BySlot[s][w]; me6.loadout[s] = w; me6.Revive(new Vector3(-20, .05f, -16), 60); g.fighters[1].Revive(new Vector3(-12, .05f, -11.5f), 240); if (s > 0) me6.arms.Select(s);
                    yield return new WaitForSeconds(.45f); yield return Shot($"g{s}{w:00}_{d.id}_cadera");
                    if (s < 2) { for (float t = 0; t < .35f; t += Time.deltaTime) { me6.arms.Tick(new Cmd { slot = -1, aim = true }, Time.deltaTime); yield return null; } yield return Shot($"g{s}{w:00}_{d.id}_mira"); }
                }
                g.enabled = true; g.ToMenu(); yield return null;
                int ks = Cfg.SuitSkin; string ka = Weapons.Get(0, Cfg.Loadout(0)).id; int kv = Cfg.ArmSkin(ka); Cfg.SuitSkin = 5; Cfg.SetArmSkin(Weapons.Get(0, Cfg.Loadout(0)).id, 6); Menu.I.Tab(3); yield return new WaitForSecondsRealtime(.6f); yield return Shot("z_aspecto"); Menu.I.Tab(2); yield return new WaitForSecondsRealtime(.2f); yield return Shot("z_armas"); Cfg.SuitSkin = 0; Menu.I.Tab(3); yield return new WaitForSecondsRealtime(3.5f); yield return Shot("z_clasico"); Cfg.SuitSkin = ks; Cfg.SetArmSkin(ka, kv);
                for (int mm = 0; mm < Arena.Big0; mm++) { g.SetMap(mm); g.StartMatch(); g.enabled = false; g.banner = g.sub = ""; g.player.Revive(Arena.I.spots[2] + Vector3.up * .05f, Quaternion.LookRotation(-Arena.I.spots[2]).eulerAngles.y); yield return new WaitForSeconds(.6f); yield return Shot("y_mapa" + mm); g.enabled = true; }
            }
            if (part == 7)
            {
                g.autopilot = false; g.persona = 1; g.EnterLobby(); Banter.Voices = true; int kq = Cfg.Quality; yield return new WaitForSeconds(1.5f); yield return Shot("sala_a"); var me7 = g.player; Check("bots en la sala", g.fighters.Count == 7, g.fighters.Count + " personas"); Check("voces", Banter.Clip(0) && Banter.Clip(Banter.Count - 1), Banter.Count + " frases");
                me7.motor.Teleport(new Vector3(17, .05f, -5)); me7.yaw = 60; yield return new WaitForSeconds(.4f); yield return Shot("sala_codigo"); me7.motor.Teleport(new Vector3(-6, .05f, 3)); me7.yaw = -45; me7.pitch = -4; yield return new WaitForSeconds(.4f); yield return Shot("sala_cubiculo");
                int sp = Banter.Spoken; Banter.Player("hola"); float w7 = 0; while (Banter.LastWho == me7 && w7 < 5) { w7 += Time.deltaTime; yield return null; } Check("un bot contesta al saludo", Banter.LastWho != me7, Banter.LastText); yield return null; yield return Shot("sala_habla");
                Banter.Hush(); Banter.Player("eres un manco"); w7 = 0; while (Banter.LastWho == me7 && w7 < 6) { w7 += Time.deltaTime; yield return null; } Check("el niño rata responde al insulto", Banter.LastWho != me7 && Banter.LastWho.persona == 0, Banter.LastText);
                me7.motor.Teleport(new Vector3(21, .05f, 0)); yield return new WaitForSecondsRealtime(.4f); Check("terminal de codigo", g.paused, "abre el menu"); yield return Shot("sala_terminal"); g.Pause(false);
                me7.motor.Teleport(Lobby.I.booths[3].a + Vector3.up * .05f); w7 = 0; while (g.InLobby && w7 < 25) { w7 += Time.unscaledDeltaTime; if (Mathf.Abs(w7 - 9) < Time.unscaledDeltaTime) yield return Shot("sala_espera"); yield return null; } Check("cubiculo con bot", !g.InLobby && g.mode == 1 && g.fighters.Count == 4, $"empieza a los {w7:0.0} s, modo {g.mode}, {g.fighters.Count} luchadores");
                while (g.state == Game.State.Countdown) yield return null; Banter.Player("cúbreme"); var al = g.fighters.Find(f => f.team == 0 && f.bot); Check("orden al aliado", al && al.brain.order == "cubre", al ? al.brain.order : "sin aliado"); Check("comprende", Banter.Intent("¡Ven aquí!") == "ven" && Banter.Intent("quédate") == "quieto" && Banter.Intent("eres malísimo") == "insulto", ""); yield return new WaitForSeconds(3); yield return Shot("partida_bots"); g.EnterLobby(); yield return new WaitForSeconds(.5f); Check("vuelta a la sala", g.InLobby, g.fighters.Count + "");
            }
            if (part == 10)
            {
                g.autopilot = false; g.mode = 0; g.SetMap(0); g.StartMatch(); g.enabled = false; g.state = Game.State.Fight; g.timer = 999; g.banner = g.sub = ""; var foe = g.fighters[1]; Vector3 at = new Vector3(-17.6f, .05f, -21.6f); Check("cuerpo R6", foe.Rig, "");
                void Look(float y) { g.player.Revive(new Vector3(-20.4f, .05f, -22), 80); g.player.pitch = 8; foe.yaw = y; }
                IEnumerator Pose(string n, int slot, string id, Vector3 v, bool air, float h, float yaw, float pitch, float wait, bool fire) { if (id != "") foe.loadout[slot] = Weapons.BySlot[slot].FindIndex(q => q.id == id); foe.Revive(at, yaw); Look(yaw); foe.pitch = pitch; if (slot > 0) foe.arms.Show(slot); for (float t = 0; t < wait; t += Time.deltaTime) { foe.motor.vel = Quaternion.Euler(0, yaw, 0) * v; foe.motor.grounded = !air; foe.motor.sliding = h < 1.5f; foe.motor.cc.height = h; yield return null; } if (fire) { foe.OnShot(foe.arms.D); float q = 0; while (q < .13f) { q += Time.deltaTime; yield return null; } } yield return Shot(n); }
                yield return Pose("a_quieto", 0, "tandem", Vector3.zero, false, 1.8f, 235, 0, .6f, false); yield return Pose("b_correr", 0, "tandem", Vector3.forward * 10, false, 1.8f, 300, 0, .7f, false); yield return Pose("c_lado", 0, "avispa", Vector3.right * 9, false, 1.8f, 250, 0, .6f, false); yield return Pose("d_aire", 1, "chispa", Vector3.down * 3, true, 1.8f, 240, 0, .6f, false); yield return Pose("e_desliza", 0, "tandem", Vector3.forward * 14, false, 1f, 300, 0, .6f, false); yield return Pose("f_arriba", 0, "tandem", Vector3.zero, false, 1.8f, 300, -40, .5f, false); yield return Pose("g_pistola", 1, "sentencia", Vector3.zero, false, 1.8f, 250, 0, .5f, false);
                foreach (var id in new[] { "filo", "mazo", "garras", "segadora", "colmillo", "tala", "susurro", "rugido", "aguijon", "clavos" }) { yield return Pose("m_" + id + "_1", 2, id, Vector3.zero, false, 1.8f, 235, 0, .4f, false); yield return Pose("m_" + id + "_2", 2, id, Vector3.zero, false, 1.8f, 235, 0, .3f, true); }
                foe.Revive(at, 235); yield return new WaitForSeconds(.2f); Vector3 arm = foe.transform.TransformPoint(0, 0, 0) + Quaternion.Euler(0, foe.yaw, 0) * Vector3.right * .55f + Vector3.up * 1.2f, eye = g.player.Eye; bool ok = Fx.Trace(g.player, eye, (arm - eye).normalized, 20, 0, out var hh) && hh.collider.GetComponentInParent<Fighter>() == foe; Check("bala en el hombro", ok, ""); Vector3 hd = foe.HeadT.position + Vector3.up * .2f; ok = Fx.Trace(g.player, eye, (hd - eye).normalized, 20, 0, out hh) && foe.IsHead(hh.point); Check("bala en la cabeza", ok, ""); g.enabled = true;
            }
            if (part == 11)
            {
                // Parkour con el motor real y como se ve en las dos camaras
                g.autopilot = false; bool k3 = Cfg.Third; Cfg.Third = false; g.mode = 0; g.SetMap(0); g.StartMatch(); g.enabled = false; g.state = Game.State.Fight; g.timer = 999; g.banner = g.sub = ""; var me = g.player; var m = me.motor; var fwd = new Cmd { move = Vector2.up, slot = -1 };
                IEnumerator Do(string n, Vector3 at, float yaw, float[] jumps, float len, Act want, float[] pics, System.Func<bool> ok)
                {
                    for (int view = 0; view < 3; view++)
                    {
                        Cfg.Third = view == 2; me.Revive(at, yaw); float seen = 0, t = 0; int j = 0, q = 0; const float dt = 1 / 120f; float acc = 0; if (view > 0) yield return new WaitForSeconds(.35f);
                        while (t < len)
                        {
                            if (view > 0) { acc = Mathf.Min(acc + Time.deltaTime, .05f); } else acc = dt;
                            while (acc >= dt && t < len) { var c = fwd; if (j < jumps.Length && t >= jumps[j]) { c.jump = true; j++; } m.Tick(c, yaw, dt); if (m.act == want) seen += dt; t += dt; acc -= dt; }
                            if (view > 0) { yield return null; if (q < pics.Length && t >= pics[q]) { yield return Shot($"p_{n}_{(view == 1 ? "1a" : "3a")}_{q}"); q++; acc = 0; } }
                        }
                        if (view == 0) Check(n, seen > .1f && ok(), $"{want} {seen:0.00} s, acaba en {m.transform.position} v {m.vel}");
                    }
                }
                yield return Do("pasavallas", new Vector3(5.5f, .05f, -21.5f), 0, new[] { .2f }, .8f, Act.Vault, new[] { .3f, .42f }, () => m.transform.position.z > -16.5f && m.transform.position.y < .6f);
                yield return Do("trepar", new Vector3(-10, .05f, -18), 0, new[] { .1f, .45f }, 1.5f, Act.Mantle, new[] { .3f, .6f, .8f, 1f }, () => m.transform.position.y > 1 || m.transform.position.z > -13.8f);
                yield return Do("pared", new Vector3(23.3f, .05f, -23), 0, new[] { .25f }, 1.2f, Act.WallR, new[] { .5f, .8f }, () => m.transform.position.z > -14);
                yield return Do("paredizq", new Vector3(-23.3f, .05f, -23), 0, new[] { .25f }, 1.2f, Act.WallL, new[] { .5f, .8f }, () => m.transform.position.z > -14);
                yield return Do("escalera", new Vector3(-6.6f, .05f, 3), 90, new float[0], 1.5f, Act.Climb, new[] { .35f, .6f }, () => m.transform.position.y > 2.9f);
                // Nadie sale del mapa trepando el borde
                me.Revive(new Vector3(23, .05f, -12), 90); for (int i = 0; i < 1200; i++) { var c = fwd; c.jump = i % 25 == 0; m.Tick(c, 90, 1 / 120f); } Check("el borde no se trepa", m.transform.position.x < 24.2f && m.transform.position.y < 13, m.transform.position + "");
                // Todas las escaleras de todos los mapas
                for (int mp = 0; mp < Arena.Names.Length; mp++) { g.SetMap(mp); yield return null; int good = 0; foreach (var L in Arena.I.ladders) { m.Teleport(L.p + L.n * .9f + Vector3.up * .05f); float yw = Quaternion.LookRotation(-L.n).eulerAngles.y; for (int i = 0; i < 360 && !(m.grounded && m.transform.position.y > L.p.y + L.h - .1f); i++) m.Tick(fwd, yw, 1 / 120f); if (m.transform.position.y > L.p.y + L.h - .15f) good++; else Say("  escalera mala " + Arena.Names[mp] + " " + L.p + " acaba " + m.transform.position); } Check("escaleras de " + Arena.Names[mp], good == Arena.I.ladders.Count, good + "/" + Arena.I.ladders.Count); }
                // Disparo en tercera persona: va a la cruceta
                g.SetMap(0); Cfg.Third = true; g.StartMatch(); g.enabled = false; g.state = Game.State.Fight; g.timer = 999; g.banner = g.sub = ""; me = g.player; var foe = g.fighters[1]; me.Revive(new Vector3(-20, .05f, -22), 90); foe.Revive(new Vector3(-12, .05f, -22), 270); foe.brain = null; yield return new WaitForSeconds(.4f);
                for (int i = 0; i < 40; i++) { Vector3 o = PlayerRig.I.transform.position; var e = Quaternion.LookRotation(foe.Chest - o).eulerAngles; me.yaw = e.y; me.pitch = Mathf.DeltaAngle(0, e.x); yield return null; }
                bool aims = Fx.Trace(me, me.Eye, me.AimDir, 60, 0, out var hh) && hh.collider.GetComponentInParent<Fighter>() == foe; Check("punteria en tercera persona", aims, me.AimDir + ""); yield return Shot("p_tercera_apunta");
                float hp = foe.hp; for (float t = 0; t < .6f; t += Time.deltaTime) { me.arms.Tick(new Cmd { slot = -1, fire = true }, Time.deltaTime); yield return null; } Check("daño en tercera persona", foe.hp < hp || !foe.alive, hp + " -> " + foe.hp); PlayerRig.SwapCamera(); yield return new WaitForSeconds(.2f); Check("boton de camara", me.FirstPerson && !Cfg.Third, ""); Cfg.Third = k3; g.enabled = true;
            }
            if (part == 12 || part == 13)
            {
                // Modo asesino: 12 superviviente, 13 asesino
                Game.ForceLook = Cfg.KillerLook = 0; int kp = Cfg.Part; bool kt = Cfg.ThirdHunt; Cfg.Part = part == 13 ? 1 : 2; Cfg.ThirdHunt = true; g.autopilot = false; g.level = 1; g.mode = 4; g.SetMap(part == 13 ? 7 : 6); Fighter.SeverK = 0; g.StartMatch(); var kil = Hunt.Killer; Check("reparto", kil && g.fighters.Count == 5 && g.player.Role == (part == 13 ? 1 : 2) && Hunt.I.gens.Count == Hunt.Count && kil.isPlayer == (part == 13), g.fighters.Count + " luchadores"); yield return new WaitForSeconds(1.2f); yield return Shot("h_inicio");
                g.enabled = false; g.state = Game.State.Fight; g.banner = g.sub = ""; var vic = g.fighters.Find(f => f.Role == 2 && (part == 13 || f.isPlayer)); Vector3 sp = Arena.I.spots[0] + Vector3.up * .05f; Vector3 ax = Vector3.right;
                foreach (var f in g.fighters) if (f != kil && f != vic) f.motor.Teleport(Arena.I.spots[1] + Vector3.up * .05f);
                kil.Revive(sp, 90); vic.Revive(sp + ax * 6, 270); yield return new WaitForSeconds(.5f); if (part == 13) { yield return Shot("h_quieto_3a"); Cfg.ThirdHunt = false; yield return new WaitForSeconds(.3f); yield return Shot("h_quieto_1a"); } else { kil.motor.Teleport(sp + ax * 3.4f); vic.pitch = 4; Cfg.ThirdHunt = false; yield return new WaitForSeconds(.4f); yield return Shot("h_cara"); kil.motor.Teleport(sp); }
                IEnumerator Use(Fighter f, Cmd c, float wait) { for (float t = 0; t < .3f; t += Time.deltaTime) { f.arms.Tick(new Cmd { slot = -1 }, Time.deltaTime); yield return null; } for (float t = 0; t < wait; t += Time.deltaTime) { f.arms.Tick(c, Time.deltaTime); c.fire = false; c.slot = -1; yield return null; } }
                Vector3 V() => Quaternion.LookRotation(vic.Chest - kil.Eye).eulerAngles; kil.yaw = V().y; kil.pitch = -1; float h0 = vic.hp; yield return Use(kil, new Cmd { slot = 3 }, .17f); yield return Shot("h_lanza"); yield return new WaitForSeconds(.5f); Check("hacha lanzada", vic.hp == h0 - 60 && vic.stuckAxe, h0 + " -> " + vic.hp); yield return Use(kil, new Cmd { slot = 3 }, 1f); Check("hacha de vuelta", !kil.axe && !vic.stuckAxe && vic.wounded, "");
                Cfg.ThirdHunt = true; kil.motor.Teleport(sp + ax * 4); yield return new WaitForSeconds(.9f); kil.yaw = V().y; h0 = vic.hp; yield return Use(kil, new Cmd { slot = -1, fire = true }, .1f); yield return Shot("h_hachazo"); Check("hachazo", vic.hp < h0 || !vic.alive, h0 + " -> " + vic.hp);
                vic.Revive(sp + ax * 6, 270); kil.Revive(sp + ax * 4.2f, 90); yield return new WaitForSeconds(.4f); yield return Use(vic, new Cmd { slot = -1, fire = true }, .1f); Check("garrotazo aturde", kil.stun > 1 && kil.hp == Fighter.Max, "aturdido " + kil.stun + " vida " + kil.hp); yield return Shot("h_garrote");
                g.player.Revive(Hunt.I.gens[0].p + new Vector3(1.6f, .05f, 1), 235); g.player.pitch = 10; yield return new WaitForSeconds(.5f); yield return Shot("h_generador"); g.enabled = true;
                Cfg.Part = kp; Cfg.ThirdHunt = kt;
            }
            if (part == 8 || part == 9) yield return Red(part == 8); if (part >= 14 && part < 30 || part >= 33 && part <= 43) yield return Nuevo();
            Check("sin errores", errors == 0, errors + " errores");
            Say(fails == 0 ? "TODO CORRECTO" : fails + " FALLOS");
            yield return new WaitForSecondsRealtime(.5f);
            Application.Quit(fails);
        }
    }
}
