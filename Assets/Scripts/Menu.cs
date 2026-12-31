using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Voltaje
{
    /// Menu principal, pausa, armas, ajustes y resultado.
    public partial class Menu : MonoBehaviour
    {
        public static Menu I;
        static readonly Vector2 TL = new Vector2(0, 1), Mid = Vector2.one * .5f;
        RectTransform root, side, panel;
        Canvas canvas;
        int tab;
        bool visible;
        int infoSlot, infoIdx, trySuit = -1, tryKiller = -1;

        void Awake()
        {
            I = this;
            root = Ui.Root("Menu", 10, true, out canvas);
            var shade = Ui.Fill("velo", canvas.transform); shade.SetAsFirstSibling(); Ui.Img(shade, Pal.A(Pal.Ink, .55f), null, true);
            side = Ui.Fill("lado", root); panel = Ui.Fill("panel", root);
        }

        void Start() => Show(!Game.I.InMatch);

        public void Show(bool on)
        {
            visible = on;
            if (!canvas) return;
            canvas.gameObject.SetActive(on); if (!on && doll) doll.gameObject.SetActive(false);
            if (on) { if (Game.I.InMatch) tab = 0; suitPage = trySuit = tryKiller = -1; Draw(); } else { PlayerPrefs.Save(); Game.I.SavePrefs(); Net.Search(false); Game.I.Relook(); }
        }

        public void Tab(int t) { tab = t; said = ""; reading = false; trySuit = tryKiller = -1; Draw(); }
        /// Repinta la pestaña en linea cuando cambia la sala.
        public void Refresh() { if (visible && (tab == 1 || tab == 6) && canvas && canvas.gameObject.activeSelf) Draw(); }

        static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { t.GetChild(i).gameObject.SetActive(false); Destroy(t.GetChild(i).gameObject); } }

        void Draw()
        {
            Clear(side); Clear(panel); if (doll) doll.gameObject.SetActive(false);
            bool match = Game.I.InMatch && !Game.I.InLobby;
            Ui.Shade(Ui.Label(side, TL, TL, new Vector2(80, -60), new Vector2(560, 130), "VOLTAJE", 92, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic));
            Ui.Box(side, TL, TL, new Vector2(84, -192), new Vector2(300, 8), Pal.Lime);
            Ui.Label(side, TL, TL, new Vector2(84, -212), new Vector2(500, 36), match ? "Partida en pausa" : "Duelos a toda velocidad", 28, Pal.A(Pal.Cream, .8f), TextAnchor.MiddleLeft, FontStyle.Normal);
            string[] n = { match ? "PARTIDA" : "JUGAR", "EN LÍNEA", "ARMAS", "ASPECTO", "AJUSTES", "CONTROLES", "DUEÑO", "AMIGOS" }; int[] order = Owner.On ? new[] { 0, 1, 7, 2, 3, 4, 5, 6 } : new[] { 0, 1, 7, 2, 3, 4, 5 }; int nt = order.Length; float th = nt == 8 ? 64 : 73;
            for (int j = 0; j < nt; j++) { int i = order[j], k = i; Ui.Btn(side, TL, TL, new Vector2(80, -275 - j * th), new Vector2(400, th - 9), n[i], 32, tab == i ? Pal.Lime : i == 6 ? Pal.A(Pal.Violet, .95f) : Pal.A(Pal.Deep, .95f), tab == i ? Pal.Ink : Pal.Cream, () => Tab(k)); }
            if (!match && !Application.isMobilePlatform) Ui.Btn(side, TL, TL, new Vector2(80, -795), new Vector2(400, 64), "SALIR DEL JUEGO", 28, Pal.A(Pal.Ink, .8f), Pal.Cream, Application.Quit);
            int w = PlayerPrefs.GetInt("wins", 0), pl = PlayerPrefs.GetInt("played", 0);
            Ui.Label(side, TL, TL, new Vector2(84, -870), new Vector2(400, 40), $"Victorias: {w} de {pl}", 26, Pal.A(Pal.Cream, .8f), TextAnchor.MiddleLeft, FontStyle.Normal);

            Purse(side, new Vector2(84, -912), Shop.Say(Shop.Coins), 32);
            _ = Ui.Cut;
            var bg = Ui.Box(panel, TL, TL, new Vector2(560, -60), new Vector2(1280, 960), Pal.A(Pal.Ink, .82f), Ui.Cut).transform;
            if (tab == 0) { if (match) DrawPause(bg); else DrawPlay(bg); }
            if (tab == 7) DrawFriends(bg);
            else if (tab == 1) DrawOnline(bg);
            else if (tab == 2) DrawArms(bg);
            else if (tab == 3) DrawLook(bg);
            else if (tab == 4) DrawSettings(bg); else if (tab == 6) DrawOwner(bg);
            else DrawControls(bg);
        }

        /// Moneda dorada con su cantidad.
        void Purse(Transform p, Vector2 at, string s, int fs)
        {
            var o = Ui.Box(p, TL, TL, at, new Vector2(44, 44), Pal.Gold, Ui.Disc); var i = Ui.Box(o.transform, Mid, Mid, Vector2.zero, new Vector2(35, 35), Pal.Ink * .55f + Pal.Gold * .45f, Ui.Disc); Ui.Label(i.transform, Mid, Mid, Vector2.zero, new Vector2(40, 40), "V", 25, Pal.Gold, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            Ui.Label(p, TL, TL, at + new Vector2(56, 2), new Vector2(500, 44), s, fs, Pal.Gold, TextAnchor.MiddleLeft);
        }
        void BuyBtn(Transform p, Vector2 at, Vector2 size, int price, System.Func<bool> buy, System.Action after)
        {
            bool can = Shop.Coins >= price; Ui.Btn(p, TL, TL, at, size, can ? "COMPRAR  ·  " + Shop.Say(price) : "TE FALTAN " + Shop.Say(price - Shop.Coins), 27, can ? Pal.Gold : Pal.Deep, can ? Pal.Ink : Pal.Gold, () => { if (buy()) after(); Draw(); });
        }
        static void Tag(Component b, int price) { var o = new Vector2(1, .5f); Ui.Label(b.transform, o, o, new Vector2(-9, 0), new Vector2(60, 40), price.ToString(), 18, Pal.Gold, TextAnchor.MiddleRight); }

        Text Head(Transform p, float y, string s) => Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(800, 40), s, 26, Pal.Gold, TextAnchor.MiddleLeft);

        void Chips(Transform p, float y, string[] names, int cur, float w, System.Action<int> set, int fs = 27, float x0 = 50)
        {
            for (int i = 0; i < names.Length; i++) { int k = i; Ui.Btn(p, TL, TL, new Vector2(x0 + i * (w + 14), y), new Vector2(w, 62), names[i], fs, i == cur ? Pal.Teal : Pal.Deep, i == cur ? Pal.Ink : Pal.Cream, () => { set(k); Draw(); }); }
        }

        void DrawPlay(Transform p)
        {
            var g = Game.I; bool lobby = g.InLobby;
            Ui.Btn(p, TL, TL, new Vector2(50, -36), new Vector2(Net.On ? 780 : 500, 120), lobby ? "SEGUIR EN LA SALA" : "ENTRAR A LA SALA", Net.On ? 50 : 40, Pal.Lime, Pal.Ink, () => { if (lobby) g.Pause(false); else g.EnterLobby(); });
            if (!Net.On) Ui.Btn(p, TL, TL, new Vector2(570, -36), new Vector2(320, 120), "PRÁCTICA\nTODO GRATIS", 30, Pal.Gold, Pal.Ink, () => Practice.Begin(g.mode == 4)); float vx = Net.On ? 850 : 910, vw = Net.On ? 380 : 320;
            if (lobby) Ui.Btn(p, TL, TL, new Vector2(vx, -36), new Vector2(vw, 120), Net.On ? "SALIR DE\nLA SALA" : "MENÚ\nPRINCIPAL", 30, Pal.Deep, Pal.Cream, g.ToMenu);
            else Ui.Btn(p, TL, TL, new Vector2(vx, -36), new Vector2(vw, 120), "VER ARMAS\nY ASESINOS", 30, Pal.Violet, Pal.Cream, g.EnterExpo);
            Ui.Label(p, TL, TL, new Vector2(50, -164), new Vector2(1180, 34), "Camina, entra en un círculo de un cubículo y espera a tu rival.", 25, Pal.A(Pal.Cream, .8f), TextAnchor.MiddleLeft, FontStyle.Normal);
            Head(p, -214, "TIPO DE BOTS"); var ps = new string[6]; ps[0] = "Mezcla"; Banter.Names.CopyTo(ps, 1); Chips(p, -256, ps, g.persona, 185, i => g.persona = i, 23);
            Head(p, -334, "DIFICULTAD"); Chips(p, -376, BotBrain.Levels, g.level, 284, i => g.level = i);
            Ui.Box(p, TL, TL, new Vector2(50, -466), new Vector2(1180, 3), Pal.A(Pal.Teal, .5f));
            Head(p, -482, "PARTIDA RÁPIDA"); Chips(p, -524, Game.Modes, g.mode, 185, i => g.mode = i, 24);
            bool hunt = g.mode == 4; int m0 = hunt ? Arena.Big0 : 0, mn = hunt ? 4 : 6, mc = hunt ? 2 : 3; float mw = 1194f / mc; if (hunt != g.map >= Arena.Big0) { if (lobby) g.map = m0; else g.SetMap(m0); }
            if (g.mode == 5) { Ui.Box(p, TL, TL, new Vector2(50, -600), new Vector2(1180, 134), Pal.A(Pal.Violet, .35f)); Ui.Label(p, TL, TL, new Vector2(74, -606), new Vector2(1130, 122), "Un campamento seguro y, fuera de él, pelea sin parar: vuelves en dos segundos.\nHay cofres, llaves escondidas y un lugar secreto con armas, trajes y asesinos.", 27, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.Normal); }
            else for (int i = 0; i < mn; i++) { int k = i + m0; bool on = g.map == k; Ui.Btn(p, TL, TL, new Vector2(50 + i % mc * mw, -600 - i / mc * 72), new Vector2(mw - 14, 62), Arena.Names[k], 27, on ? Pal.Teal : Pal.Deep, on ? Pal.Ink : Pal.Cream, () => { if (lobby) g.map = k; else g.SetMap(k); Draw(); }); }
            if (!Net.Client) Ui.Btn(p, TL, TL, new Vector2(50, -762), new Vector2(1180, 110), "¡A LUCHAR!", 48, Pal.Coral, Pal.Ink, g.StartMatch);
            if (g.mode == 4 && !Net.Client) { Ui.Label(p, TL, TL, new Vector2(50, -880), new Vector2(260, 62), "TU PAPEL", 26, Pal.Gold, TextAnchor.MiddleLeft); Chips(p, -880, new[] { "Al azar", "Asesino", "Presa" }, Cfg.Part, 178, i => Cfg.Part = i, 24, 330); }
            if (hunt && !Net.Client) { Cfg.KillerLook = Mathf.Clamp(Cfg.KillerLook, 0, Killers.All.Count - 1); Ui.Btn(p, TL, TL, new Vector2(912, -880), new Vector2(318, 62), "PINTA: " + Killers.Get(Cfg.KillerLook).name.ToUpperInvariant() + (Killers.All.Count > 1 ? "  ›" : ""), 22, Pal.Deep, Pal.Cream, () => { do Cfg.KillerLook = (Cfg.KillerLook + 1) % Killers.All.Count; while (!Shop.Has(Killers.Get(Cfg.KillerLook))); Draw(); }); }
            else Ui.Label(p, TL, TL, new Vector2(50, -888), new Vector2(1180, 34), Net.Client ? "El anfitrión empieza las partidas." : g.mode == 5 ? "No termina: entra y sal cuando quieras. En línea, tus amigos pueden entrar a mitad." : g.mode == 3 ? "Seis luchadores, todos contra todos. Gana quien llegue a 15 bajas." : "Gana el primer equipo que consiga 5 rondas.", 25, Pal.A(Pal.Cream, .8f), TextAnchor.MiddleLeft, FontStyle.Normal);
        }

        // ---------- En linea ----------
        string seen = "", typed = "", addr = ""; float nextDraw;
        void DrawOnline(Transform p)
        {
            Text L(float x, float y, float w, string s, int fs, Color c, FontStyle st = FontStyle.Normal) => Ui.Label(p, TL, TL, new Vector2(x, y), new Vector2(w, 40), s, fs, c, TextAnchor.MiddleLeft, st);
            if (Net.On)
            {
                L(50, -30, 800, Net.Host ? "TU SALA" : "ESTÁS EN LA SALA", 26, Pal.Gold, FontStyle.Bold); Ui.Label(p, TL, TL, new Vector2(50, -70), new Vector2(700, 130), Net.code, 110, Pal.Lime, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
                if (Net.Host) { if (addr == "") addr = Net.Address(); L(50, -205, 1180, "En tu misma red, tus amigos entran con este código.", 26, Pal.Cream); L(50, -243, 1180, "Dirección en tu red: " + addr, 26, Pal.Cream); }
                L(50, -300, 800, "JUGADORES", 26, Pal.Gold, FontStyle.Bold); float y = -345; L(70, y, 600, Net.Name + " (tú)", 30, Pal.Cream, FontStyle.Bold);
                foreach (var q in new List<Peer>(Net.peers.Values)) { y -= 66; var k = q; L(70, y - 6, 600, q.name, 30, Pal.Cream, FontStyle.Bold); Ui.Btn(p, TL, TL, new Vector2(700, y), new Vector2(250, 56), q.muted ? "OÍR" : "SILENCIAR", 25, q.muted ? Pal.Coral : Pal.Deep, Pal.Cream, () => { k.muted = !k.muted; Draw(); }); if (Net.Host) Ui.Btn(p, TL, TL, new Vector2(964, y), new Vector2(266, 56), "SACAR", 25, Pal.Deep, Pal.Cream, () => Net.Kick(k.id)); }
                Ui.Btn(p, TL, TL, new Vector2(50, -770), new Vector2(580, 80), "MICRÓFONO: " + (Voice.on ? "ABIERTO" : "APAGADO"), 30, Voice.on ? Pal.Lime : Pal.Deep, Voice.on ? Pal.Ink : Pal.Cream, () => { Ears.Toggle(); Draw(); }); Ui.Btn(p, TL, TL, new Vector2(650, -770), new Vector2(580, 80), "SALIR DE LA SALA", 30, Pal.Coral, Pal.Ink, () => { Game.I.ToMenu(); Tab(1); });
                if (Voice.error != "") L(50, -860, 1180, Voice.error, 25, Pal.Gold); return;
            }
            if (reading || !Terms.Ok) { DrawTerms(p); return; }
            Ui.Btn(p, TL, TL, new Vector2(50, -888), new Vector2(360, 54), "TÉRMINOS Y NORMAS", 23, Pal.Deep, Pal.Cream, () => { reading = true; Draw(); }); if (!Owner.On && Application.isMobilePlatform) Ui.Field(p, new Vector2(650, -888), new Vector2(580, 54), "", "Llave de dueño", 30, v => { if (v != "" && Owner.Enter(v)) Tab(6); });
            Head(p, -36, "TU NOMBRE"); Ui.Field(p, new Vector2(50, -80), new Vector2(580, 70), Net.Name, "", 14, v => Net.Name = v);
            Ui.Btn(p, TL, TL, new Vector2(650, -80), new Vector2(580, 70), "CREAR UNA SALA", 32, Pal.Lime, Pal.Ink, () => { addr = ""; Net.Create(); Refresh(); });
            Head(p, -190, "ENTRAR CON CÓDIGO"); var f = Ui.Field(p, new Vector2(50, -234), new Vector2(780, 78), typed, "Código, por ejemplo K7QM", 21, v => typed = v); f.onValueChanged.AddListener(v => typed = v);
            Ui.Btn(p, TL, TL, new Vector2(850, -234), new Vector2(380, 78), "ENTRAR", 34, Pal.Coral, Pal.Ink, () => { Net.Enter(typed); Draw(); });
            Ui.Label(p, TL, TL, new Vector2(50, -322), new Vector2(1180, 40), Net.status, 27, Pal.Gold, TextAnchor.MiddleLeft);
            Head(p, -384, "SALAS EN TU RED"); if (Net.rooms.Count == 0) L(50, -430, 1100, "Buscando salas en tu wifi…", 27, Pal.A(Pal.Cream, .7f));
            for (int i = 0; i < Net.rooms.Count && i < 4; i++) { var r = Net.rooms[i]; Ui.Btn(p, TL, TL, new Vector2(50, -430 - i * 72), new Vector2(1180, 62), $"{(Amigos.Is(r.name) ? "★ AMIGO   " : "")}{r.code}   ·   {r.name}   ·   {r.count} de {Net.MaxPlayers}", 28, Pal.Deep, Pal.Cream, () => { Net.Join(r.at); Draw(); }); }
            L(50, -762, 1180, "El código funciona entre equipos conectados a la misma red wifi.", 25, Pal.Cream); L(50, -800, 1180, "Para jugar por Internet, escribe la dirección del anfitrión en lugar del código.", 25, Pal.A(Pal.Cream, .75f)); L(50, -838, 1180, $"El anfitrión debe abrir en su router el puerto UDP {Net.Port}.", 25, Pal.A(Pal.Cream, .75f));
        }
        void DrawPause(Transform p)
        {
            Ui.Btn(p, TL, TL, new Vector2(50, -60), new Vector2(1180, 130), "CONTINUAR", 50, Pal.Lime, Pal.Ink, () => Game.I.Pause(false));
            if (Practice.On)
            {
                Ui.Label(p, TL, TL, new Vector2(50, -220), new Vector2(1180, 110), "Zona de práctica: todo gratis solo aquí. Los bots no atacan y reaparecen solos.\nLo que elijas en ARMAS y ASPECTO se quita al salir.", 27, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.Normal);
                for (int i = 0; i < 2; i++) { bool b = i == 1, cur = Practice.Beast == b; Ui.Btn(p, TL, TL, new Vector2(50 + i * 600, -360), new Vector2(580, 130), b ? "MODO ASESINO" : "MODO DISPAROS", 38, cur ? Pal.Teal : Pal.Deep, cur ? Pal.Ink : Pal.Cream, () => { if (cur) Game.I.Pause(false); else Practice.Begin(b); }); }
                Ui.Btn(p, TL, TL, new Vector2(50, -520), new Vector2(1180, 110), Practice.Beast ? "ELEGIR ASESINO" : "ELEGIR ARMAS", 36, Pal.Gold, Pal.Ink, () => { Practice.want = true; Game.I.Pause(false); }); Ui.Btn(p, TL, TL, new Vector2(50, -800), new Vector2(1180, 100), "SALIR DE LA PRÁCTICA", 34, Pal.Deep, Pal.Cream, Game.I.ToMenu); return;
            }
            Table(p, -240);
            Ui.Label(p, TL, TL, new Vector2(50, -720), new Vector2(1180, 40), "Los cambios de arma se aplican al empezar la próxima ronda o al reaparecer.", 25, Pal.A(Pal.Cream, .8f), TextAnchor.MiddleLeft, FontStyle.Normal);
            Ui.Btn(p, TL, TL, new Vector2(50, -800), new Vector2(1180, 100), "ABANDONAR PARTIDA", 34, Pal.Deep, Pal.Cream, Game.I.ToMenu);
        }

        void Table(Transform p, float y)
        {
            Head(p, y, "LUCHADOR"); Ui.Label(p, TL, TL, new Vector2(800, y), new Vector2(180, 40), "BAJAS", 26, Pal.Gold); Ui.Label(p, TL, TL, new Vector2(1010, y), new Vector2(180, 40), "MUERTES", 26, Pal.Gold);
            var l = new List<Fighter>(Game.I.fighters); l.Sort((a, b) => b.kills != a.kills ? b.kills - a.kills : a.deaths - b.deaths);
            for (int i = 0; i < l.Count; i++)
            {
                float yy = y - 52 - i * 64; var f = l[i];
                Ui.Box(p, TL, TL, new Vector2(50, yy), new Vector2(1180, 56), Pal.A(f.isPlayer ? Pal.Teal : Pal.Deep, f.isPlayer ? .55f : .8f), Ui.Cut);
                Ui.Box(p, TL, TL, new Vector2(66, yy - 16), new Vector2(24, 24), f.Tint, Ui.Disc);
                Ui.Label(p, TL, TL, new Vector2(108, yy), new Vector2(500, 56), f.nick, 30, Pal.Cream, TextAnchor.MiddleLeft);
                Ui.Label(p, TL, TL, new Vector2(800, yy), new Vector2(180, 56), f.kills.ToString(), 30, Pal.Cream); Ui.Label(p, TL, TL, new Vector2(1010, yy), new Vector2(180, 56), f.deaths.ToString(), 30, Pal.Cream);
            }
        }

        /// Datos de un arma en una linea.
        public static string Stats(WeaponDef q)
        {
            string dm = q.kind == Kind.Heal ? $"Cura {q.dmg:0}" : $"Daño {q.dmg:0.#}{(q.pellets > 1 ? " × " + q.pellets : "")}{(q.burst > 1 ? " × " + q.burst : "")}";
            return q.slot == 3 ? $"{(q.dmg > 0 ? dm + "      " : "")}Recarga {q.cooldown:0} s" : q.slot == 2 ? $"{dm}      Alcance {q.reach:0.#} m      Velocidad {q.speed * 100:0} %" : $"{dm}      Cadencia {q.rpm:0}/min      {(q.endless ? "Balas infinitas, sin recarga" : $"Cargador {q.mag}      Recarga {q.reload:0.#} s")}      Velocidad {q.speed * 100:0} %";
        }

        void DrawArms(Transform p)
        {
            for (int s = 0; s < 4; s++)
            {
                float x = 40 + s * 304;
                Ui.Label(p, TL, TL, new Vector2(x, -28), new Vector2(290, 40), Weapons.SlotNames[s], 23, Pal.Gold);
                for (int i = 0; i < Weapons.BySlot[s].Count; i++)
                {
                    int ss = s, ii = i; var d = Weapons.BySlot[s][i]; bool on = Cfg.Loadout(s) == i, mine = Shop.Has(d), look = !mine && s == infoSlot && i == infoIdx;
                    var b = Ui.Btn(p, TL, TL, new Vector2(x, -72 - i * 42), new Vector2(290, 38), Secretos.Closed(d) ? "???" : d.name, 23, on ? d.color : look ? Pal.A(Pal.Teal, .45f) : Pal.Deep, on ? Pal.Ink : mine ? Pal.Cream : Pal.A(Pal.Cream, .6f), () => { if (Shop.Has(d)) Cfg.SetLoadout(ss, ii); infoSlot = ss; infoIdx = ii; Draw(); });
                    if (!on) Ui.Box(b.transform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(16, 0), new Vector2(12, 26), d.color); if (!mine && !d.secret) Tag(b, Shop.Price(d));
                }
            }
            var q = Weapons.Get(infoSlot, infoSlot == 0 && infoIdx == 0 ? Cfg.Loadout(0) : infoIdx);
            if (Secretos.Closed(q)) { Ui.Label(p, TL, TL, new Vector2(50, -752), new Vector2(600, 50), "ARMA SECRETA", 42, Pal.Violet, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic); Ui.Label(p, TL, TL, new Vector2(50, -806), new Vector2(1180, 40), "No se compra. Está escondida en algún lugar de la Zona PvP.", 27, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.Normal); return; }
            Ui.Label(p, TL, TL, new Vector2(50, -752), new Vector2(600, 50), q.name, 42, q.color == Pal.Steel ? Pal.Cream : q.color, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            if (!Shop.Has(q)) BuyBtn(p, new Vector2(700, -744), new Vector2(530, 58), Shop.Price(q), () => Shop.Buy(q), () => Cfg.SetLoadout(infoSlot, Weapons.BySlot[infoSlot].IndexOf(q)));
            Ui.Label(p, TL, TL, new Vector2(50, -806), new Vector2(1180, 40), q.desc, 27, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.Normal);
            string st = Stats(q); Stage.I.Play(q); void Pic(Texture t, float x) { var r = Ui.Node("vista", p, TL, TL, new Vector2(x, -556), new Vector2(360, 180)); var im = r.gameObject.AddComponent<RawImage>(); im.texture = t; im.raycastTarget = false; } Pic(Stage.I.spin, 344); Pic(Stage.I.demo, 718);
            Ui.Label(p, TL, TL, new Vector2(50, -858), new Vector2(1180, 40), st, 25, Pal.Lime, TextAnchor.MiddleLeft);
        }

        // ---------- Skins ----------
        Fighter doll; Camera dollCam; RenderTexture dollTex; int skinSlot, suitPage = -1;
        void DrawLook(Transform p)
        {
            if (suitPage < 0) suitPage = Skins.Suit(Cfg.SuitSkin).own ? 3 : Skins.Suit(Cfg.SuitSkin).kit != "" ? 0 : 1; string[] pg = { "TRAJES", "COLORES", "ASESINO", "MI ROPA" }; for (int s = 0; s < 4; s++) { int k = s; Ui.Btn(p, TL, TL, new Vector2(50 + (s + 1) % 4 * 98, -24), new Vector2(93, 48), pg[s], 16, s == suitPage ? Pal.Lime : Pal.Deep, s == suitPage ? Pal.Ink : Pal.Cream, () => { suitPage = k; trySuit = tryKiller = -1; Draw(); }); }
            int suit = trySuit >= 0 ? trySuit : Cfg.SuitSkin, kill = tryKiller >= 0 ? tryKiller : Cfg.KillerLook;
            if (suitPage == 2) { Cfg.KillerLook = Mathf.Clamp(Cfg.KillerLook, 0, Killers.All.Count - 1); for (int i = 0; i < Killers.All.Count && i < 12; i++) { int k = i; var kl = Killers.All[i]; if (Secretos.Closed(kl)) { Ui.Btn(p, TL, TL, new Vector2(50 + i % 2 * 196, -84 - i / 2 * 61), new Vector2(188, 52), "???", 24, Pal.Deep, Pal.A(Pal.Violet, .9f), () => Hud.I.Log("", "Escondido en la Zona PvP")); continue; } bool on = Cfg.KillerLook == i, mine = Shop.Has(kl); var b = Ui.Btn(p, TL, TL, new Vector2(50 + i % 2 * 196, -84 - i / 2 * 61), new Vector2(188, 52), mine ? kl.name : "", 20, on ? Pal.Lime : kill == i ? Pal.A(Pal.Teal, .45f) : Pal.Deep, on ? Pal.Ink : Pal.Cream, () => { if (Shop.Has(kl)) { Cfg.KillerLook = k; tryKiller = -1; } else tryKiller = k; Draw(); }); if (!mine) { var o = new Vector2(0, .5f); Ui.Label(b.transform, o, o, new Vector2(12, 0), new Vector2(140, 40), kl.name, 19, Pal.A(Pal.Cream, .65f), TextAnchor.MiddleLeft); Tag(b, Shop.Price(kl)); } } }
            else if (suitPage == 3) DrawWear(p); else { int i0 = suitPage == 0 ? Skins.Survivor0 : 0, i1 = suitPage == 0 ? Skins.Suits.Count : Skins.Survivor0; for (int i = i0; i < i1; i++) { int k = i, j = i - i0; Swatch(p, 50 + j % 2 * 196, -84 - j / 2 * 61, 188, Skins.Suits[i], Cfg.SuitSkin == i, () => { if (Shop.Has(Skins.Suits[k])) { Cfg.SuitSkin = k; trySuit = -1; } else trySuit = k; Draw(); }, Shop.Has(Skins.Suits[i]) ? 0 : Shop.Price(Skins.Suits[i]), trySuit == i); } }
            if (suitPage != 3) for (int s = 0; s < 3; s++) { int k = s; Ui.Btn(p, TL, TL, new Vector2(50 + s * 130, -470), new Vector2(124, 54), new[] { "PRINC.", "SECUND.", "CUERPO" }[s], 21, s == skinSlot ? Pal.Lime : Pal.Deep, s == skinSlot ? Pal.Ink : Pal.Cream, () => { skinSlot = k; Draw(); }); }
            var d = Weapons.Get(skinSlot, Cfg.Loadout(skinSlot)); if (suitPage != 3) Ui.Label(p, TL, TL, new Vector2(50, -528), new Vector2(390, 36), "Acabado de " + d.name, 23, Pal.Gold, TextAnchor.MiddleLeft);
            if (suitPage != 3) for (int i = 0; i < Skins.Arms.Count; i++) { int k = i; Swatch(p, 50 + i % 2 * 196, -570 - i / 2 * 58, 188, Skins.Arms[i], Cfg.ArmSkin(d.id) == i, () => { Cfg.SetArmSkin(d.id, k); Draw(); }); }
            // Maniqui en vivo
            Vector3 at = new Vector3(0, -400, 0);
            if (!dollCam)
            {
                dollTex = new RenderTexture(1100, 1320, 24) { antiAliasing = 4 }; dollCam = new GameObject("Camara maniqui").AddComponent<Camera>(); DontDestroyOnLoad(dollCam.gameObject);
                dollCam.targetTexture = dollTex; dollCam.cullingMask = 1 << Lay.Fighter; dollCam.clearFlags = CameraClearFlags.SolidColor; dollCam.backgroundColor = new Color(.13f, .18f, .23f, 1); dollCam.fieldOfView = 26; dollCam.nearClipPlane = .1f; dollCam.farClipPlane = 12;
                foreach (var v in new[] { new Vector3(-2, 2.4f, 2.4f), new Vector3(2.4f, 1, 1.5f), new Vector3(0, 2.6f, -2.2f) }) { var l = new GameObject("foco").AddComponent<Light>(); l.transform.SetParent(dollCam.transform, false); l.transform.position = at + v; l.type = LightType.Point; l.range = 9; l.intensity = 3.6f; l.cullingMask = 1 << Lay.Fighter; }
            }
            if (doll) Destroy(doll.gameObject);
            doll = Fighter.Spawn("maniqui", 0, false, Pal.Teal, Pal.C(0xC9D6DF), suit, Cfg.Face); doll.plain = true; DontDestroyOnLoad(doll.gameObject); doll.armSkin = w => Cfg.ArmSkin(w.id);
            for (int s = 0; s < 4; s++) doll.loadout[s] = Cfg.Loadout(s);
            if (suitPage == 2) doll.Monster(kill); doll.Revive(at, dollYaw); if (suitPage == 2) { doll.arms.slots[0] = new Arsenal.Slot { d = Weapons.StyleOf(Killers.Get(kill).name).melee }; doll.arms.Show(0); } else if (skinSlot > 0) doll.arms.Select(skinSlot);
            var r = Ui.Node("maniqui", p, TL, TL, new Vector2(470, -30), new Vector2(770, 900)); var im = r.gameObject.AddComponent<RawImage>(); im.texture = dollTex; im.uvRect = new Rect(0, .0f, 1, 1); im.raycastTarget = false; if (suitPage == 2) Ui.Label(p, TL, TL, new Vector2(480, -40), new Vector2(750, 44), Weapons.StyleOf(Killers.Get(kill).name).how, 25, Pal.Gold, TextAnchor.MiddleCenter);
            if (suitPage == 2 ? !Shop.Has(Killers.Get(kill)) : !Shop.Has(Skins.Suit(suit))) { if (suitPage == 2) BuyBtn(p, new Vector2(590, -786), new Vector2(530, 62), Shop.Price(Killers.Get(kill)), () => Shop.Buy(Killers.Get(kill)), () => { Cfg.KillerLook = kill; tryKiller = -1; }); else BuyBtn(p, new Vector2(590, -786), new Vector2(530, 62), Shop.Price(Skins.Suit(suit)), () => Shop.Buy(Skins.Suit(suit)), () => { Cfg.SuitSkin = suit; trySuit = -1; }); }
            Ui.Btn(p, TL, TL, new Vector2(640, -858), new Vector2(430, 56), Cfg.Straight ? "CUERPO: R6 RECTO" : "CUERPO: CON CODOS", 24, Pal.Deep, Pal.Cream, () => { Cfg.Straight = !Cfg.Straight; Draw(); });
        }
        /// Ropa por piezas: cada cambio se ve al momento en el maniqui.
        static bool caraPage;
        void DrawWear(Transform p)
        {
            int c = Cfg.Own; bool king = Ropa.Mine(Cfg.SuitSkin); float y = -84; void Use(int v) { Cfg.Own = v; Cfg.SuitSkin = v; trySuit = -1; Draw(); }
            void Name(string t) { Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(390, 26), t, 19, Pal.Gold, TextAnchor.MiddleLeft); y -= 27; }
            void Paint(Ropa.P part, Color[] cs)
            {
                for (int i = 0; i < cs.Length; i++) { int k = i; bool on = !king && Ropa.Get(c, part) == i, none = part == Ropa.P.Gloves && i == 0; var at = new Vector2(50 + i % 8 * 49, y - i / 8 * 37); if (on) Ui.Box(p, TL, TL, at + new Vector2(-3, 3), new Vector2(50, 39), Pal.Lime); Ui.Btn(p, TL, TL, at, new Vector2(44, 33), none ? "NO" : "", 15, none ? Pal.Deep : cs[i], Pal.Cream, () => Use(Ropa.Set(c, part, k))); }
                y -= (cs.Length + 7) / 8 * 37 + 5;
            }
            void Pick(Ropa.P part, string[] names)
            {
                for (int s = -1; s <= 1; s += 2) { int d = s; Ui.Btn(p, TL, TL, new Vector2(s < 0 ? 50 : 389, y), new Vector2(50, 44), s < 0 ? "‹" : "›", 32, Pal.Teal, Pal.Ink, () => Use(Ropa.Step(c, part, d))); } Ui.Box(p, TL, TL, new Vector2(104, y), new Vector2(281, 44), Pal.Deep); Ui.Label(p, TL, TL, new Vector2(104, y), new Vector2(281, 44), names[Ropa.Get(c, part)], 23, Pal.Cream); y -= 50;
            }
            for (int i = 0; i < 2; i++) { bool h = i == 1; Ui.Btn(p, TL, TL, new Vector2(50 + i * 196, y), new Vector2(188, 38), h ? "CARA Y PELO" : "ROPA", 19, caraPage == h ? Pal.Lime : Pal.Deep, caraPage == h ? Pal.Ink : Pal.Cream, () => { caraPage = h; Draw(); }); } y -= 46;
            if (caraPage)
            {
                int cr = Cfg.Face, hr = Cara.Hair(cr), tn = Cara.Tint(cr), fc = Cara.Face(cr); void Put(int v) { Cfg.Face = v; if (!Ropa.Is(Cfg.SuitSkin)) { Cfg.SuitSkin = c; trySuit = -1; } Draw(); }
                void Turn(string value, System.Action<int> go) { for (int s = -1; s <= 1; s += 2) { int d = s; Ui.Btn(p, TL, TL, new Vector2(s < 0 ? 50 : 389, y), new Vector2(50, 44), s < 0 ? "‹" : "›", 32, Pal.Teal, Pal.Ink, () => go(d)); } Ui.Box(p, TL, TL, new Vector2(104, y), new Vector2(281, 44), Pal.Deep); Ui.Label(p, TL, TL, new Vector2(104, y), new Vector2(281, 44), value, 23, Pal.Cream); y -= 50; }
                Name("CORTE DE PELO"); Turn(Cara.Cortes[hr], d => Put(Cara.Make(hr + d, tn, fc)));
                for (int i = 0; i < Cara.Tintes.Length; i++) { int k = i; var at = new Vector2(50 + i * 49, y); if (tn == i) Ui.Box(p, TL, TL, at + new Vector2(-3, 3), new Vector2(50, 39), Pal.Lime); Ui.Btn(p, TL, TL, at, new Vector2(44, 33), "", 15, Cara.Tintes[i], Pal.Cream, () => Put(Cara.Make(hr, k, fc))); } y -= 50;
                Name("CARA"); Turn(Cara.Caras[fc], d => Put(Cara.Make(hr, tn, fc + d))); Name("PIEL"); Paint(Ropa.P.Tone, Ropa.Tones);
                Ui.Btn(p, TL, TL, new Vector2(50, y - 10), new Vector2(389, 48), "AL AZAR", 21, Pal.Gold, Pal.Ink, () => Put(Cara.Roll())); return;
            }
            Name("GORRO"); Pick(Ropa.P.Hat, Ropa.Hats); Paint(Ropa.P.HatC, Ropa.Colors); Name("POLERA"); Pick(Ropa.P.Top, Ropa.Tops); Paint(Ropa.P.TopC, Ropa.Colors); Name("PANTALÓN"); Pick(Ropa.P.Cut, Ropa.Cuts); Paint(Ropa.P.Pants, Ropa.Colors); Name("GUANTES"); Paint(Ropa.P.Gloves, Ropa.Few); Name("ZAPATOS"); Paint(Ropa.P.Shoes, Ropa.Few);
            Ui.Btn(p, TL, TL, new Vector2(50, y - 2), new Vector2(Owner.On ? 140 : 389, 48), "AL AZAR", 21, Pal.Gold, Pal.Ink, () => Use(Ropa.Roll()));
            if (Owner.On) for (int i = 0; i < 2; i++) { int u = Ropa.King + i; bool on = Cfg.SuitSkin == u; Ui.Btn(p, TL, TL, new Vector2(198 + i * 122, y - 2), new Vector2(118, 48), "MI " + Ropa.Unique[i], 21, on ? Pal.Lime : Pal.Violet, on ? Pal.Ink : Pal.Cream, () => { trySuit = -1; Cfg.SuitSkin = on ? Cfg.Own : u; Draw(); }); }
        }
        float dollYaw = 205;
        void Swatch(Transform p, float x, float y, float w, Skins.Skin s, bool on, System.Action act, int price = 0, bool look = false)
        {
            var b = Ui.Btn(p, TL, TL, new Vector2(x, y), new Vector2(w, 52), "", 20, on ? Pal.Lime : look ? Pal.A(Pal.Teal, .45f) : Pal.Deep, Pal.Cream, act); if (price > 0) Tag(b, price); var o = new Vector2(0, .5f);
            Ui.Box(b.transform, o, o, new Vector2(12, 0), new Vector2(16, 32), s.a); Ui.Box(b.transform, o, o, new Vector2(28, 0), new Vector2(10, 32), s.kit != "" ? s.pants : s.pattern > 0 ? s.b : s.a);
            Ui.Label(b.transform, o, o, new Vector2(48, 0), new Vector2(w - 50, 40), s.name, price > 0 ? 16 : 20, on ? Pal.Ink : Pal.Cream, TextAnchor.MiddleLeft);
        }
        void Update()
        {
            if (visible && tab == 1 && (Net.On || Terms.Ok && !reading)) { bool find = !Net.On && !Net.Joining; if (find) Net.Search(true); string sig = Net.status + Net.On + Net.peers.Count + Net.rooms.Count + Voice.on; if (sig != seen && Time.unscaledTime > nextDraw && !(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject is GameObject go && go.GetComponent<InputField>())) { seen = sig; nextDraw = Time.unscaledTime + .3f; Draw(); } }
            if (visible && tab == 2) Stage.I.Keep();
            bool on = visible && tab == 3 && doll && doll.gameObject.activeSelf; if (dollCam) dollCam.enabled = on; if (!on) return;
            doll.yaw = dollYaw += Time.unscaledDeltaTime * 24; bool big = doll.Mech; var c = new Vector3(0, big ? -398.8f : -399.05f, 0); dollCam.transform.position = c + new Vector3(0, .25f, big ? -7.4f : doll.suitSkin == Ropa.King || Skins.Suit(doll.suitSkin).own && (Skins.Suit(doll.suitSkin).hat == 7 || Skins.Suit(doll.suitSkin).hat == 15) ? -6 : -5.1f); dollCam.transform.LookAt(c);
        }

        void Slider(Transform p, float y, string name, float v, float min, float max, string fmt, System.Action<float> set)
        {
            Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(480, 60), name, 28, Pal.Cream, TextAnchor.MiddleLeft);
            var val = Ui.Label(p, TL, TL, new Vector2(1080, y), new Vector2(150, 60), v.ToString(fmt), 28, Pal.Lime, TextAnchor.MiddleRight);
            var r = Ui.Node("barra", p, TL, TL, new Vector2(530, y), new Vector2(540, 60)); Ui.Img(r, Color.clear, null, true);
            var track = Ui.Fill("via", r); track.anchorMin = new Vector2(0, .5f); track.anchorMax = new Vector2(1, .5f); track.sizeDelta = new Vector2(0, 14); Ui.Img(track, Pal.Deep);
            var fill = Ui.Fill("lleno", track); Ui.Img(fill, Pal.Teal);
            var area = Ui.Fill("zona", r); area.offsetMin = new Vector2(18, 0); area.offsetMax = new Vector2(-18, 0);
            var knob = Ui.Node("pomo", area, Mid, Mid, Vector2.zero, new Vector2(40, 40)); var ki = Ui.Img(knob, Pal.Cream, Ui.Disc, true); ki.preserveAspect = true;
            var s = r.gameObject.AddComponent<Slider>();
            s.fillRect = fill; s.handleRect = knob; s.targetGraphic = ki; s.minValue = min; s.maxValue = max; s.value = v; s.navigation = new Navigation { mode = Navigation.Mode.None };
            knob.sizeDelta = new Vector2(40, -20);
            s.onValueChanged.AddListener(x => { set(x); val.text = x.ToString(fmt); });
        }

        void Toggle(Transform p, float x, float y, string name, bool v, System.Action<bool> set)
            => Ui.Btn(p, TL, TL, new Vector2(x, y), new Vector2(580, 70), name + ": " + (v ? "SÍ" : "NO"), 27, v ? Pal.Teal : Pal.Deep, v ? Pal.Ink : Pal.Cream, () => { set(!v); Draw(); });

        void DrawSettings(Transform p)
        {
            Slider(p, -40, "Sensibilidad ratón", Cfg.MouseSens, .1f, 4, "0.00", v => Cfg.MouseSens = v);
            Slider(p, -115, "Sensibilidad táctil", Cfg.TouchSens, .3f, 3, "0.00", v => Cfg.TouchSens = v);
            Slider(p, -190, "Campo de visión", Cfg.Fov, 75, 115, "0", v => Cfg.Fov = v);
            Slider(p, -265, "Tamaño de botones", Cfg.ButtonScale, .7f, 1.3f, "0.00", v => Cfg.ButtonScale = v);
            Slider(p, -340, "Volumen general", Cfg.Volume, 0, 1, "0.00", v => { Cfg.Volume = v; AudioListener.volume = v; });
            Slider(p, -415, "Música", Cfg.Music, 0, 1, "0.00", v => Cfg.Music = v);
            Head(p, -490, "GRÁFICOS"); Chips(p, -534, new[] { "Rápido", "Medio", "Alto", "Ultra" }, Cfg.Quality, 284, i => { Cfg.Quality = i; Cfg.Apply(); });
            Head(p, -612, "AYUDAS EN PANTALLA TÁCTIL");
            Toggle(p, 50, -656, "Disparo automático", Cfg.AutoFire, v => Cfg.AutoFire = v);
            Toggle(p, 650, -656, "Ayuda de puntería", Cfg.AimAssist, v => Cfg.AimAssist = v);
            Toggle(p, 50, -840, "Los bots opinan e insultan", Banter.Chat, v => Banter.Chat = v); Toggle(p, 650, -840, "Voz de los bots", Banter.Voices, v => Banter.Voices = v);
            Toggle(p, 650, -748, "Tercera persona", Cfg.Third, v => Cfg.Third = v);
            Ui.Btn(p, TL, TL, new Vector2(50, -748), new Vector2(580, 70), "Gore: " + new[] { "DESACTIVADO", "MODERADO", "EXTREMO" }[Cfg.Gore], 27, Cfg.Gore == 2 ? Pal.Coral : Pal.Deep, Cfg.Gore == 2 ? Pal.Ink : Pal.Cream, () => { Cfg.Gore = (Cfg.Gore + 1) % 3; Draw(); });
        }

        void DrawControls(Transform p)
        {
            string[,] pc = { { "W A S D", "Correr" }, { "Espacio", "Saltar · doble salto · pasar vallas al correr" }, { "Correr hacia un muro", "En el aire: trepar, subir al borde o correr por él" }, { "Shift", "Impulso (2 cargas)" }, { "Ctrl o C", "Deslizarse" }, { "Clic izq. / der.", "Disparar / apuntar" }, { "1 2 3 4 · rueda · Q", "Cambiar de arma" }, { "F · G · E  ·  H", "Cuerpo a cuerpo · utilidad · voltereta · AGARRAR" }, { "X  ·  Z", "Vendarse (toda la vida)  ·  jeringa (la mitad)" }, { "R  ·  T", "Recargar  ·  hablar en el chat" }, { "V  ·  M  ·  N", "Primera o tercera persona  ·  micrófono  ·  callar bots" } };
            string[,] mo = { { "Mitad izquierda", "Palanca para correr" }, { "Arrastrar a la derecha", "Mirar y apuntar" }, { "SALTO", "Saltar, pasar vallas, trepar y correr por paredes" }, { "IMPULSO", "Esquivar en la dirección de la palanca" }, { "DESLIZ", "Mantener para deslizarse" }, { "FUEGO", "Disparar · puedes arrastrar para apuntar" }, { "MIRA", "Activar o quitar la mira" }, { "Tarjetas de abajo", "Cambiar de arma o lanzar la utilidad" }, { "VENDA · JERINGA · ROLAR", "Toda la vida · la mitad · voltereta (atrás: salto)" }, { "CARGA · CHAT · MIC · CÁM", "Recargar · frases · micrófono · tercera persona" } };
            var t = Cfg.Touch ? mo : pc;
            Head(p, -40, Cfg.Touch ? "PANTALLA TÁCTIL" : "TECLADO Y RATÓN");
            for (int i = 0; i < t.GetLength(0); i++)
            {
                float y = -84 - i * 58;
                Ui.Box(p, TL, TL, new Vector2(50, y), new Vector2(400, 54), Pal.Deep, Ui.Cut);
                Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(400, 58), t[i, 0], 26, Pal.Lime);
                Ui.Label(p, TL, TL, new Vector2(480, y), new Vector2(750, 58), t[i, 1], 27, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.Normal);
            }
            Head(p, -735, "TRUCOS PARA IR MÁS RÁPIDO");
            Ui.Label(p, TL, TL, new Vector2(50, -785), new Vector2(1180, 130), "Impulso + salto conserva casi toda la velocidad.\nCae deslizándote para encadenar otro acelerón.\nSalta en paralelo a un muro para correr por él y sube por las escaleras amarillas.", 27, Pal.Cream, TextAnchor.UpperLeft, FontStyle.Normal);
        }

        public void ShowResult(bool won)
        {
            visible = true; canvas.gameObject.SetActive(true);
            Clear(side); Clear(panel); _ = Ui.Cut;
            var p = Ui.Box(panel, Mid, Mid, Vector2.zero, new Vector2(1280, 900), Pal.A(Pal.Ink, .88f), Ui.Cut).transform;
            Ui.Label(p, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -40), new Vector2(1200, 110), won ? "VICTORIA" : "DERROTA", 96, won ? Pal.Lime : Pal.Coral, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
            if (Game.I.Hunt) Ui.Label(p, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(1200, 60), Hunt.I.free.Count == 0 ? "No escapó nadie" : Hunt.I.free.Count == 1 ? "Escapó 1 superviviente" : "Escaparon " + Hunt.I.free.Count + " supervivientes", 38, Pal.Cream); else if (!Game.I.Chaos) Ui.Label(p, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(1200, 60), Game.I.Mine + "  -  " + Game.I.Theirs, 46, Pal.Cream);
            Table(p, -225); if (Shop.match > 0) Purse(p, new Vector2(50, -692), "+" + Shop.Say(Shop.match) + "     Tienes " + Shop.Say(Shop.Coins), 29); Shop.match = 0;
            if (!Net.Client) { Ui.Btn(p, TL, TL, new Vector2(50, -750), new Vector2(480, 110), "OTRA VEZ", 40, Pal.Lime, Pal.Ink, Game.I.StartMatch); Ui.Btn(p, TL, TL, new Vector2(550, -750), new Vector2(380, 110), "SALA", 38, Pal.Teal, Pal.Ink, Game.I.EnterLobby); }
            else Ui.Label(p, TL, TL, new Vector2(50, -750), new Vector2(880, 110), "El anfitrión decide si repiten o vuelven a la sala.", 28, Pal.Cream, TextAnchor.MiddleLeft);
            Ui.Btn(p, TL, TL, new Vector2(950, -750), new Vector2(280, 110), Net.On ? "SALIR" : "MENÚ", 36, Pal.Deep, Pal.Cream, Game.I.ToMenu);
        }
    }
}
