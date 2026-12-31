using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Ficha de un luchador: con ella se crea igual en todos los equipos conectados.
    public class Member { public bool boss, extra; public int id, owner, team, suit, skin, face, look, persona = -1; public string nick = ""; public int[] load = new int[4]; public bool Bot => persona >= 0; }

    /// Arranque, sala de espera, rondas y marcador. En linea manda el anfitrion y los invitados obedecen.
    public partial class Game : MonoBehaviour
    {
        public enum State { Menu, Countdown, Fight, RoundEnd, MatchEnd, Lobby }
        public static readonly string[] Modes = { "Duelo 1v1", "Parejas 2v2", "Tríos 3v3", "Caos", "Asesino", "Zona PvP" };
        public const int RoundsToWin = 5, ChaosKills = 15;
        static readonly string[] Nicks = { "Brasa", "Tuerca", "Kilo", "Nimbo", "Zarza", "Cobre", "Pixela", "Rumbo", "Ónice", "Lince" };
        static readonly string[] Brats = { "xXElProXx", "SoyPro_YT", "Destroyer99", "TitanGamer", "NoobHunter", "ElMasCapo" };
        public static readonly int[] Suits = { 0xF4E9D4, 0xC9D6DF, 0xE9C9A8, 0xB8C4E0, 0xD9E3C0, 0xE6B8B0 };

        public static Game I;
        public State state = State.Menu;
        public readonly List<Fighter> fighters = new List<Fighter>();
        public Fighter player;
        public Transform transient;
        public Light sun;
        public int mode, map, level = 1, persona, round;
        public int[] score = new int[2];
        public float timer;
        public bool paused, autopilot; public static float Speed = 1; public static System.Func<Fighter, Cmd> Puppet; // solo pruebas
        public string banner = "", sub = "";
        int lastBeep, idTurn;
        /// Numeros de 1 a 120, sin repetir los que estan en uso: viajan por la red en un byte.
        int NextId() { do idTurn = idTurn % 120 + 1; while (ById(idTurn)); return idTurn; }
        readonly List<Member> friends = new List<Member>(); // bots que venian de la sala

        public bool Zone => mode == 5; public bool Chaos => mode == 3 || Zone;
        public bool Hunt => mode == 4 && InMatch && Arena.I && Arena.I.index != Arena.Hall;
        public bool InMatch => state != State.Menu;
        public bool InLobby => state == State.Lobby;
        int MyTeam => player && !Chaos ? player.team : 0;
        public int Mine => score[MyTeam]; public int Theirs => score[1 - MyTeam];
        public Fighter ById(int id) { foreach (var f in fighters) if (f.id == id) return f; return null; }
        public Fighter OfPeer(int owner) { foreach (var f in fighters) if (!f.bot && f.owner == owner) return f; return null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I) return;
            var o = new GameObject("VOLTAJE");
            DontDestroyOnLoad(o);
            o.AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            var args = System.Environment.GetCommandLineArgs();
            Cfg.Deaf = System.Array.IndexOf(args, "-autotest") >= 0; Cfg.ForceTouch = System.Array.IndexOf(args, "-touch") >= 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep; Application.runInBackground = true;
            Cfg.Sober(); Shop.Open(); Cfg.Apply();
            sun = FindFirstObjectByType<Light>();
            if (!sun) { sun = new GameObject("Sol").AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.shadows = LightShadows.Soft;
            transient = new GameObject("Temporales").transform;
            new GameObject("Efectos").AddComponent<Fx>(); new GameObject("Gore").AddComponent<Gore>();
            Sfx.Init(gameObject);
            new GameObject("Camara").AddComponent<PlayerRig>();
            gameObject.AddComponent<Hud>();
            gameObject.AddComponent<Menu>();
            gameObject.AddComponent<Lobby>(); gameObject.AddComponent<Hunt>(); gameObject.AddComponent<Ears>(); gameObject.AddComponent<Expo>(); gameObject.AddComponent<Picker>(); gameObject.AddComponent<Zona>(); gameObject.AddComponent<Agarre>();
            mode = Mathf.Clamp(PlayerPrefs.GetInt("mode", 0), 0, 5); map = Mathf.Clamp(PlayerPrefs.GetInt("map", 0), 0, Arena.Names.Length - 1); level = PlayerPrefs.GetInt("level", 1); persona = PlayerPrefs.GetInt("persona", 0);
            Arena.Load(map); Phone.Init();
            if (System.Array.IndexOf(args, "-autotest") >= 0) gameObject.AddComponent<AutoTest>();
        }

        public void SetMap(int m) { map = m; Arena.Night = false; Arena.Load(m); }
        public void SavePrefs() { if (Practice.On) return; PlayerPrefs.SetInt("mode", mode); PlayerPrefs.SetInt("map", map); PlayerPrefs.SetInt("level", level); PlayerPrefs.SetInt("persona", persona); PlayerPrefs.Save(); }

        // ---------- Reparto ----------
        Member Me(int team) { var m = new Member { id = NextId(), owner = Net.me, team = team, suit = 0, skin = Cfg.SuitSkin, face = Cfg.Face, nick = Net.On ? Net.Name : "Tú" }; for (int s = 0; s < 4; s++) m.load[s] = Cfg.Loadout(s); return m; }
        Member Guest(Peer p, int team) => new Member { id = NextId(), owner = p.id, team = team, suit = p.id % Suits.Length, skin = p.skin, face = p.face, nick = p.name, load = (int[])p.load.Clone() };
        Member Bot(int team, List<Member> used)
        {
            var m = new Member { id = NextId(), owner = 0, team = team, suit = Random.Range(0, Suits.Length), skin = Skins.BotSuit(mode == 4), face = Cara.Roll(), persona = persona == 0 ? Banter.Roll() : persona - 1 };
            var names = m.persona == 0 ? Brats : Nicks; int k = Random.Range(0, names.Length);
            for (int i = 0; i < names.Length; i++) { m.nick = names[(k + i) % names.Length]; if (!used.Exists(q => q.nick == m.nick)) break; }
            for (int s = 0; s < 4; s++) m.load[s] = Random.Range(0, Weapons.Open(s));
            return m;
        }

        Fighter Create(Member m, int myTeam)
        {
            bool mine = !m.Bot && m.owner == Net.me, beast = mode == 4 && m.team == 1 && Arena.I.index != Arena.Hall || m.boss;
            var f = Fighter.Spawn(m.nick, m.team, mine, Pal.Team(m.team, myTeam), beast ? Costumes.Cloth(Killers.Get(m.look).name) : Pal.C(Suits[m.suit % Suits.Length]), beast ? 0 : m.skin, m.face); f.boss = m.boss; if (beast) f.Monster(m.look);
            f.id = m.id; f.owner = m.owner; f.member = m; f.bot = m.Bot; f.persona = m.persona; f.remote = Net.On && (Net.Client ? !mine : !mine && !m.Bot);
            for (int s = 0; s < 4; s++) f.loadout[s] = Mathf.Clamp(m.load[s], 0, Weapons.BySlot[s].Count - 1);
            fighters.Add(f);
            if (mine) { player = f; f.onHurt = Hud.I.OnHurt; }
            if (!f.remote && (m.Bot || mine && autopilot)) f.brain = new BotBrain(f, level);
            return f;
        }

        /// Crea a todos. Lo usan el anfitrion y, al recibir la lista, los invitados.
        public void Build(List<Member> l, int newMap, int newMode)
        {
            if (Net.On) Practice.End(); Wipe(); mode = newMode;
            bool night = newMode == 4 && newMap != Arena.Hall; if (newMap != Arena.I.index || night != Arena.Night) { Arena.Night = night; Arena.Load(newMap); } global::Voltaje.Hunt.I.Clear();
            if (newMap < Arena.Hall) map = newMap;
            int my = 0; foreach (var m in l) if (!m.Bot && m.owner == Net.me) my = m.team;
            foreach (var m in l) Create(m, my);
            score = new int[2]; round = 0;
            PlayerRig.I.Attach(player);
        }

        // ---------- Sala de espera ----------
        public void EnterLobby()
        {
            if (Net.Client) return; Practice.End();
            var l = new List<Member> { Me(0) }; foreach (var p in Net.peers.Values) l.Add(Guest(p, 0));
            var pals = new List<Member>(); Invite(pals); foreach (var f in pals) if (l.Count < 7) l.Add(f);
            while (l.Count < 7) l.Add(Bot(0, l));
            friends.Clear(); int md = mode, mp = map; Build(l, Arena.Hall, mode); mode = md; map = mp;
            for (int i = 0; i < fighters.Count; i++)
            {
                Vector3 p = fighters[i].bot ? Arena.I.spots[(i * 3) % Arena.I.spots.Count] : new Vector3((i - 1) * 1.6f - 2, 0, -4.5f); fighters[i].Revive(p + Vector3.up * .05f, fighters[i].bot ? Random.value * 360 : 0);
            }
            OpenLobby(); Net.SendCast(-1); Pause(false);
        }
        /// Entra a la sala de espera por la puerta de la exposicion.
        public void EnterExpo() { if (Net.Client) return; if (!InLobby) EnterLobby(); else Pause(false); player.Revive(Expo.Entry, 90); Net.SendPlace(player); }
        public void OpenLobby() { state = State.Lobby; banner = sub = ""; Lobby.I.Open(); }

        /// Alguien entra o sale con la sala abierta.
        public void Joined(Peer p) { if (Zone && !InLobby) { var z = Add(Guest(p, 60 + p.id)); z.Revive(Arena.I.CampSpot(), 0); Net.SendAdd(z, p.id); Net.SendCast(p.id); foreach (var q in fighters) if (q.alive) Net.SendPlace(q, p.id); Net.SendPhase(State.Fight, 0, p.id); Hud.I.Log("", p.name + " entró en la zona"); return; } var m = Guest(p, 0); var f = Create(m, 0); f.Revive(new Vector3(Random.Range(-3f, 3f), .05f, -5), 0); Net.SendAdd(f, p.id); Net.SendCast(p.id); Hud.I.Log("", p.name + " entró en la sala"); Banter.Event(AnyBot(), "hola", 1); }
        public void Left(Peer p)
        {
            var f = OfPeer(p.id); Hud.I.Log("", p.name + " se fue"); if (!f) return;
            if (InLobby) { Net.TellAll(Net.K.Drop, w => w.Write((byte)f.id)); Remove(f); }
            else { f.remote = false; f.motor.ghost = false; f.bot = true; f.owner = 0; f.persona = 1; f.brain = new BotBrain(f, level); } // un bot termina su partida
        }
        /// Bot que hace aparecer el dueño del juego.
        public Fighter Extra(int kind, bool foe)
        {
            int mine = player ? player.team : 0, t = foe ? 1 - mine : mine; bool boss = kind >= 6; if (mode == 4) t = boss ? 1 : 0; else if (Chaos) t = foe ? fighters.Count + 30 : mine; if (InLobby) t = 0; var l = new List<Member>(); foreach (var f in fighters) l.Add(f.member);
            var m = Bot(t, l); m.extra = true; m.boss = boss; if (boss) { m.look = kind - 6; m.persona = 4; m.nick = Net.Fix(Killers.Get(m.look).name); } else if (kind > 0) m.persona = kind - 1; if (mode == 4 && !boss && Skins.Suit(m.skin).kit == "") m.skin = Skins.RandomSurvivor;
            return Add(m);
        }
        public Fighter Add(Member m) { var f = Create(m, InLobby ? 0 : !m.Bot && m.owner == Net.me ? m.team : MyTeam); if (f.isPlayer) PlayerRig.I.Attach(f); return f; }
        /// Cambia de traje o de armas sin moverse del sitio.
        public void Reskin(Fighter f) { Vector3 p = f.transform.position; float y = f.yaw; var m = f.member; Remove(f); Add(m).Revive(p, y); }
        public void Relook()
        {
            if (!player || state == State.Menu) return; if (Practice.On) { Practice.Refit(); return; } if (Zona.Refit()) return; if (Net.Client) { Net.SendLook(); return; } if (!InLobby) return;
            var m = player.member; bool same = m.skin == Cfg.SuitSkin && m.face == Cfg.Face; for (int s = 0; s < 4; s++) same &= m.load[s] == Cfg.Loadout(s); if (same) { player.ShowWeapon(); return; }
            m.skin = Cfg.SuitSkin; m.face = Cfg.Face; for (int s = 0; s < 4; s++) m.load[s] = Cfg.Loadout(s); int id = m.id; Reskin(player); Net.TellAll(Net.K.Drop, w => w.Write((byte)id)); if (Net.Host) Net.SendAdd(player, -1);
        }
        public void Remove(Fighter f) { if (!f) return; fighters.Remove(f); f.gameObject.SetActive(false); Destroy(f.gameObject); }
        public Fighter AnyBot() { var l = fighters.FindAll(f => f.bot); return l.Count == 0 ? null : l[Random.Range(0, l.Count)]; }

        // ---------- Partida ----------
        public void StartMatch() => StartMatch(null, null);
        /// a y b: quienes estaban en cada circulo del cubiculo.
        public void StartMatch(List<Fighter> a, List<Fighter> b)
        {
            if (Net.Client) return; Practice.End();
            // El asesino caza en los mapas grandes; los duelos van en los pequeños.
            if (mode == 4 != map >= Arena.Big0) map = mode == 4 ? Random.Range(Arena.Big0, Arena.Hall) : Random.Range(0, Arena.Big0);
            SavePrefs(); if (mode == 4) { StartHunt(a, b); return; }
            var l = new List<Member>(); bool ch = Chaos; int[] n = new int[2];
            int Side(Fighter f) => a != null && a.Contains(f) ? 0 : b != null && b.Contains(f) ? 1 : -1;
            int mySide = Side(player); int Pick(int s) { if (ch) return l.Count; if (s < 0) s = n[0] <= n[1] ? 0 : 1; n[s]++; return s; }
            var humans = new List<(Peer p, int side)>(); foreach (var p in Net.peers.Values) humans.Add((p, Side(OfPeer(p.id))));
            humans.Sort((x, y) => y.side - x.side); friends.Clear();
            for (int s = 0; s < 2; s++) { var q = s == 0 ? a : b; if (q != null) foreach (var f in q) if (f.bot) friends.Add(new Member { nick = f.nick, persona = f.persona, suit = f.member.suit, skin = f.suitSkin, face = f.face, team = s, load = f.member.load }); }
            l.Add(Me(Pick(mySide < 0 ? 0 : mySide))); foreach (var h in humans) l.Add(Guest(h.p, Pick(h.side)));
            int full = Zone ? 8 : 6, per = ch ? 6 : Mathf.Max(mode + 1, Mathf.Max(n[0], n[1])); if (!ch) mode = Mathf.Min(2, per - 1);
            Invite(friends);
            foreach (var f in friends) if (ch ? l.Count < full : n[f.team] < per) { f.id = NextId(); f.team = Pick(f.team); l.Add(f); }
            while (ch ? l.Count < full : n[0] < per || n[1] < per) l.Add(Bot(Pick(-1), l));
            if (Zone) { int bk = Killers.All.FindIndex(k => k.name == "Cascanueces"); l.Add(new Member { id = NextId(), team = l.Count, boss = true, look = bk, persona = 4, nick = "Cascanueces" }); }
            Build(l, Zone ? Arena.Zone : map, mode);
            Net.SendCast(-1);
            NextRound();
            Pause(false); // despues de entrar en partida, para que el menu se oculte
        }

        /// Un asesino contra cuatro o mas. b: quien esperaba en el circulo del asesino.
        public static int ForceLook = -1; // para las pruebas
        void StartHunt(List<Fighter> a, List<Fighter> b)
        {
            var l = new List<Member> { Me(0) }; foreach (var p in Net.peers.Values) l.Add(Guest(p, 0)); int pick = -1;
            if (b != null) { if (b.Contains(player)) pick = 0; else { int i = 1; foreach (var p in Net.peers.Values) { if (b.Contains(OfPeer(p.id))) { pick = i; break; } i++; } } }
            else if (Cfg.Part == 1) pick = 0; else if (Cfg.Part == 0) { pick = Random.Range(0, Mathf.Max(5, l.Count)); if (pick >= l.Count) pick = -1; }
            while (l.Count < 5 || pick < 0 && l.Count < 6 && l.FindAll(q => !q.Bot).Count > 4) l.Add(Bot(0, l)); if (pick < 0) pick = l.FindLastIndex(q => q.Bot); foreach (var q in l) if (q.Bot && Skins.Suit(q.skin).kit == "") q.skin = Skins.RandomSurvivor; l[pick].team = 1; var kl = l[pick]; kl.look = kl.Bot ? (ForceLook >= 0 ? ForceLook : Killers.Any()) : kl.owner == Net.me ? Cfg.KillerLook : Net.peers.TryGetValue(kl.owner, out var kp) ? kp.killer : 0;
            Build(l, map, 4); Net.SendCast(-1); NextRound(); global::Voltaje.Hunt.I.Begin(); global::Voltaje.Hunt.I.Send(); Pause(false);
        }

        /// Crea la zona de practica: el jugador contra bots que no atacan.
        public void OpenPractice(bool beast, int m)
        {
            var l = new List<Member> { Me(beast ? 1 : 0) }; l[0].look = Cfg.KillerLook; mode = beast ? 4 : 2;
            while (l.Count <= Practice.Bots) { var b = Bot(beast ? 0 : 1, l); if (beast && Skins.Suit(b.skin).kit == "") b.skin = Skins.RandomSurvivor; l.Add(b); }
            friends.Clear(); Build(l, m, mode); round = 1;
        }

        void RollLoadout(Fighter f)
        {
            if (f.isPlayer && !autopilot) for (int s = 0; s < 4; s++) f.loadout[s] = Cfg.Loadout(s);
            else if (f.bot || autopilot) for (int s = 0; s < 4; s++) f.loadout[s] = Random.Range(0, Weapons.Open(s));
            else if (Net.peers.TryGetValue(f.owner, out var p)) f.loadout = (int[])p.load.Clone();
        }

        void NextRound()
        {
            round++; SetPhase(State.Countdown, 0);
            int[] n = new int[2];
            foreach (var f in fighters) { RollLoadout(f); PlaceAt(f, Zone ? ZoneSpawn(f) : Hunt ? Arena.I.spots[f.team == 1 ? 1 : n[0]++ * 2 % 6] + new Vector3(n[0] > 3 ? 1.3f : 0, .05f, 0) : Chaos ? Arena.I.FarSpawn(fighters) : Arena.I.TeamSpawn(f.team, n[f.team]++), 0); }
        }
        Vector3 ZoneSpawn(Fighter f) => f.boss ? Arena.I.toyBoss : f.bot ? Arena.I.FarSpawn(fighters) : Arena.I.CampSpot();
        void PlaceAt(Fighter f, Vector3 p, float shield)
        {
            float y = Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z) + Vector3.forward * .01f).eulerAngles.y;
            f.Revive(p, y); f.shield = shield; Net.SendPlace(f);
        }

        /// Cambio de fase. win: equipo ganador (en Caos, el luchador).
        public void SetPhase(State s, int win)
        {
            Net.SendPhase(s, win); Time.timeScale = 1; state = s; if (s == State.Countdown) foreach (var v in Vidrio.All) v.Mend();
            switch (s)
            {
                case State.Countdown:
                    ClearTransient(); foreach (var f in fighters) { f.alive = false; f.dealt = 0; }
                    timer = Picker.Due ? Picker.Seconds : 3; lastBeep = 4; banner = Hunt ? (player && player.Role == 1 ? "ERES EL ASESINO" : "SOBREVIVE") : Zone ? "ZONA PvP" : Chaos ? "CAOS" : "RONDA " + round; sub = Hunt ? (player && player.Role == 1 ? "Que no escape nadie" : "Enciende " + global::Voltaje.Hunt.Need + " generadores y huye") : Zone ? "Todos contra todos. Busca cofres y secretos" : Chaos ? "Primero en llegar a " + ChaosKills + " bajas" : "";
                    if (Random.value < .6f) Banter.Event(AnyBot(), "inicio", 1); break;
                case State.Fight: timer = Chaos ? 300 : Hunt ? global::Voltaje.Hunt.Limit : 120; banner = sub = ""; Hud.I.Flash("¡YA!"); Sfx.Ui("go"); break;
                case State.RoundEnd:
                    bool w = player && win == player.team; banner = w ? "RONDA GANADA" : win >= 0 ? "RONDA PERDIDA" : "EMPATE"; sub = Mine + "  -  " + Theirs; if (Hunt) { banner = win == 1 ? "GANA EL ASESINO" : "GANAN LOS SUPERVIVIENTES"; int fr = global::Voltaje.Hunt.I.free.Count; sub = fr == 0 ? win == 1 ? "No escapó nadie" : "Aguantaron hasta el amanecer" : fr == 1 ? "Escapó 1" : "Escaparon " + fr; }
                    Sfx.Ui(w ? "win" : "lose"); timer = 2.4f; if (!Net.On) Time.timeScale = .35f; break;
                case State.MatchEnd:
                    bool won = player && (Chaos ? win == player.id : win == player.team); banner = sub = "";
                    if (!autopilot) { PlayerPrefs.SetInt("played", PlayerPrefs.GetInt("played", 0) + 1); if (won) PlayerPrefs.SetInt("wins", PlayerPrefs.GetInt("wins", 0) + 1); Shop.Earn(Shop.Played + (won ? Shop.Won : 0) + (player && Hunt && player.Role == 2 && global::Voltaje.Hunt.I.free.Contains(player.id) ? Shop.Fled : 0)); PlayerPrefs.Save(); }
                    Sfx.Ui(won ? "win" : "lose"); paused = false; Menu.I.ShowResult(won);
                    foreach (var f in fighters) if (f.bot) Banter.Event(f, (Chaos ? win == f.id : win == f.team) ? "gana" : "pierde", .8f); break;
            }
        }

        void ClearTransient() { foreach (Transform t in transient) Destroy(t.gameObject); Fx.I.Clear(); Gore.I.ClearBodies(); }

        public void Wipe()
        {
            Banter.Hush();
            foreach (var f in fighters) if (f) { f.gameObject.SetActive(false); Destroy(f.gameObject); }
            fighters.Clear(); player = null;
            ClearTransient(); Gore.I.ClearAll();
        }

        public void ToMenu() { Practice.End(); Shop.match = 0; Net.Leave(); Voice.Close(); Wipe(); Pause(false); state = State.Menu; if (Arena.I.index != map || Arena.Night) { Arena.Night = false; Arena.Load(map); } PlayerRig.I.Attach(null); Menu.I.Show(true); }

        public void Pause(bool p)
        {
            paused = p && InMatch;
            Time.timeScale = paused && !Net.On ? 0 : 1;
            Menu.I.Show(paused || !InMatch);
        }

        void OnApplicationPause(bool p) { if (p && InMatch && state != State.MatchEnd && !Net.On && Application.isMobilePlatform) Pause(true); }
        void OnApplicationQuit() { Net.Leave(); Voice.Close(); }

        void Update()
        {
            Net.Pump(); Voice.Tick(Time.unscaledDeltaTime); Banter.Tick();
            if (InMatch) Play();
            Net.Send();
        }

        void Play()
        {
            if (state != State.MatchEnd && !Hud.I.Typing && (!Cfg.Deaf && Input.GetKeyDown(KeyCode.Escape) || Hud.I.touch.Pressed("pause"))) Pause(!paused); else if (!Cfg.Deaf && Owner.On && state != State.MatchEnd && !Hud.I.Typing && Input.GetKeyDown(KeyCode.P)) { if (paused) Pause(false); else { Pause(true); Menu.I.Tab(6); } }
            if (paused && !Net.On) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            timer -= Time.unscaledDeltaTime * Speed;

            for (int i = 0; i < fighters.Count; i++)
            {
                var f = fighters[i];
                if (!f.alive) continue;
                if (!Net.Client && state == State.Fight && f.bleed > 0 && (f.bleed -= dt) <= 0) { f.bleed = 0; Fall(f, "Desangrado"); continue; }
                if (f.remote) { f.Ghost(dt); continue; }
                bool busy = f.isPlayer && (paused || Hud.I.Typing || Picker.Open);
                Cmd c = f.brain != null ? (Practice.On ? Practice.Drive(f, dt) : state == State.Fight ? f.brain.Think(dt) : state == State.Lobby ? f.brain.Stroll(dt) : Cmd.None) : busy || !f.isPlayer ? Cmd.None : PlayerRig.I.Read(dt);
                if (Puppet != null) c = Puppet(f);
                if (f.stun > 0) { f.stun -= dt; c = Cmd.None; }
                Agarre.Filter(f, ref c, dt); if (state == State.Fight) f.TickCare(c, dt); if (f.hooked || f.Reeling) { c.jump = c.dash = c.roll = c.slide = false; } if (f.care > 0 || f.hooked || f.Reeling || f.stuckAxe || f.motor.act >= Act.Roll) { c.fire = c.aim = c.reload = false; c.slot = -1; }
                if (state == State.Countdown) c = new Cmd { slot = c.slot == 3 || f.Role == 1 && c.slot == 2 ? -1 : c.slot };
                if (state == State.RoundEnd || state == State.MatchEnd) c.fire = false;
                if (state == State.Lobby) { if (f.isPlayer && Expo.Near) c.roll = false; if (!Expo.Free(f)) { c.fire = false; if (c.slot == 3) c.slot = -1; } }
                // Subpasos: el movimiento se siente igual a 30 que a 240 fps.
                int steps = Mathf.CeilToInt(dt / .0085f);
                for (int s = 0; s < steps; s++) { f.motor.Tick(c, f.yaw, dt / steps); c.jump = c.dash = c.roll = false; }
                f.arms.Tick(c, dt);
                if (f.alive && f.transform.position.y < Arena.I.floor)
                {
                    if (state != State.Fight || f.Role == 1 || Practice.On) f.motor.Teleport(Arena.I.Nearest(f.transform.position));
                    else if (Net.Client) { if (f.fallT < Time.unscaledTime) { f.fallT = Time.unscaledTime + 1; Net.Ask(Net.K.Fall, w => w.Write((byte)f.id)); } }
                    else Fall(f);
                }
            }
            if (Net.On) Physics.SyncTransforms();
            if (Net.Client) return;
            switch (state)
            {
                case State.Countdown: if (timer <= 0) SetPhase(State.Fight, 0); break;
                case State.Fight: if (Practice.On) Practice.Tick(); else if (Hunt) TickHunt(); else if (Zone) TickZone(); else if (Chaos) TickChaos(); else TickRound(); break;
                case State.RoundEnd:
                    if (!Net.On) Time.timeScale = Mathf.MoveTowards(Time.timeScale, 1, Time.unscaledDeltaTime * .5f);
                    if (timer <= 0) { Time.timeScale = 1; if (Hunt || score[0] >= RoundsToWin || score[1] >= RoundsToWin) SetPhase(State.MatchEnd, score[0] > score[1] ? 0 : 1); else NextRound(); }
                    break;
            }
        }

        void LateUpdate() { if (state == State.Countdown) { int b = Mathf.CeilToInt(timer); if (b != lastBeep && b > 0 && b < 4) { lastBeep = b; Sfx.Ui("beep"); } } }

        public void Fall(Fighter f, string why = "Caída")
        {
            if (!f.alive) return; var by = f.lastFoe && f.lastFoe.alive ? f.lastFoe : f; Net.TellAll(Net.K.Fall, w => { w.Write((byte)f.id); w.Write((byte)by.id); });
            f.Die(by, why, false, Vector3.zero);
        }

        void TickRound()
        {
            int a = 0, b = 0; float ha = 0, hb = 0;
            foreach (var f in fighters) if (f.alive) { if (f.team == 0) { a++; ha += f.hp; } else { b++; hb += f.hp; } }
            if (a > 0 && b > 0 && timer > 0) return;
            int win = a == 0 && b == 0 ? -1 : b == 0 ? 0 : a == 0 ? 1 : Mathf.Approximately(ha, hb) ? -1 : ha > hb ? 0 : 1;
            if (win >= 0) score[win]++;
            SetPhase(State.RoundEnd, win);
        }

        void TickHunt()
        {
            int up = 0; foreach (var f in fighters) if (f.alive && f.Role == 2) up++; if (up > 0 && timer > 0) return;
            int win = up > 0 || global::Voltaje.Hunt.I.free.Count > 0 ? 0 : 1; score[win]++; global::Voltaje.Hunt.I.Send(); SetPhase(State.RoundEnd, win);
        }

        /// Sin final: cada uno vuelve enseguida, los jugadores al campamento y los bots lejos.
        void TickZone() { foreach (var f in fighters) { if (f.alive) continue; f.respawn -= Time.deltaTime; if (f.respawn <= 0) { RollLoadout(f); PlaceAt(f, ZoneSpawn(f), 1.2f); } } }

        void TickChaos()
        {
            Fighter top = fighters[0];
            foreach (var f in fighters)
            {
                if (f.kills > top.kills) top = f;
                if (f.alive) continue;
                f.respawn -= Time.deltaTime;
                if (f.respawn <= 0) { RollLoadout(f); PlaceAt(f, Arena.I.FarSpawn(fighters), 1.2f); }
            }
            if (top.kills >= ChaosKills || timer <= 0) SetPhase(State.MatchEnd, top.id);
        }

        public void ReportHit(Fighter t, Fighter from, float dm, bool head, Vector3 at, bool dead)
        {
            if (from == player && t != player) Hud.I.OnHit(dm, head, at, dead);
            if (t == player) Sfx.Ui("hurt");
        }

        public void ReportDeath(Fighter dead, Fighter by, string weapon, bool head)
        {
            if (by != dead)
            {
                by.kills++; if (state == State.Fight && by == player && dead.team != by.team | Chaos) Shop.Earn(Shop.Kill + (head ? Shop.Head : 0));
                if (Chaos) by.hp = Mathf.Min(Fighter.Max, by.hp + 70);
            }
            else if (Chaos) dead.kills = Mathf.Max(0, dead.kills - 1);
            dead.respawn = Zone && dead.boss ? 45 : 2.2f; if (Zone && dead.boss && by == player) { Secretos.Win("asesino_Cascanueces", "¡Asesino secreto: Cascanueces!"); Secretos.Win("gorro_13", "¡Corona desbloqueada!"); }
            Hud.I.Feed(by, dead, weapon, head); Banter.Death(dead, by);
            if (dead == player) PlayerRig.I.OnDeath(by);
        }
    }
}
