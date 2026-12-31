using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Voltaje
{
    /// Pantalla corta al empezar la partida: tarjetas con los modelos y una demostracion de como funciona cada arma.
    public class Picker : MonoBehaviour
    {
        public static Picker I; public const float Seconds = 20;
        public static bool On = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autotest") < 0;
        /// La cuenta atras de la primera ronda deja tiempo para elegir.
        public static bool Due => On && Game.I.round == 1 && !Game.I.autopilot;
        public static bool Open => I && I.open; public static bool Seen => Open && !Game.I.paused;
        static readonly Vector2 TL = new Vector2(0, 1), Mid = Vector2.one * .5f;
        RectTransform root; Canvas canvas; Transform bg; Text clock; bool open, done; int slot, look = -1;

        void Awake() { I = this; root = Ui.Root("Elegir", 9, true, out canvas); var v = Ui.Fill("velo", canvas.transform); v.SetAsFirstSibling(); Ui.Img(v, Pal.A(Pal.Ink, .45f), null, true); canvas.gameObject.SetActive(false); }

        bool Beast => Game.I.Hunt && Game.I.player && Game.I.player.Role == 1; bool Prey => Game.I.Hunt && !Beast;

        void Update()
        {
            var g = Game.I; bool now = Practice.On ? Practice.want && g.player && g.player.alive && g.state == Game.State.Fight : g.state == Game.State.Countdown && g.player && Due; if (!now) { done = false; if (open) Close(); return; }
            if (!open && !done && g.player.alive && !(Beast && Net.Client)) { open = true; look = -1; slot = Prey ? 3 : 0; Draw(); }
            bool see = open && !g.paused; if (canvas.gameObject.activeSelf != see) canvas.gameObject.SetActive(see); if (!see) return; Stage.I.Keep(); if (!Practice.On) clock.text = Mathf.CeilToInt(Mathf.Max(0, g.timer)).ToString(); clock.color = g.timer < 5 ? Pal.Coral : Pal.Lime;
            if (!Cfg.Deaf && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))) Ready();
        }
        void Close() { open = false; canvas.gameObject.SetActive(false); }
        public void Ready() { if (Practice.On) { Practice.want = false; Close(); return; } done = true; Close(); var g = Game.I; if (Net.peers.Count == 0 && !Net.Client) g.timer = Mathf.Min(g.timer, 3); }

        public void Tab(int s) { slot = s; look = -1; Draw(); }
        public void Pick(int i) { look = i; var d = Weapons.BySlot[slot][i]; if (Shop.Has(d)) Take(i); Draw(); }
        void Take(int i)
        {
            Cfg.SetLoadout(slot, i); PlayerPrefs.Save(); var p = Game.I.player; p.loadout[slot] = i; p.member.load[slot] = i; p.arms.Equip(p.loadout); if (slot == 1 || slot == 2) p.arms.Select(slot); if (Net.Client) Net.SendLook(); else Net.SendPlace(p);
        }
        public void PickKiller(int i) { look = i; if (Shop.Has(Killers.Get(i)) && Cfg.KillerLook != i) TakeKiller(i); Draw(); }
        void TakeKiller(int i)
        {
            Cfg.KillerLook = i; PlayerPrefs.Save(); var g = Game.I; var p = g.player; p.member.look = i; int id = p.id; g.Reskin(p); Net.TellAll(Net.K.Drop, w => w.Write((byte)id)); if (Net.Host) Net.SendAdd(g.player, -1);
        }

        void Draw()
        {
            if (bg) { bg.gameObject.SetActive(false); Destroy(bg.gameObject); } _ = Ui.Cut; canvas.gameObject.SetActive(true); bg = Ui.Box(root, Mid, Mid, Vector2.zero, new Vector2(1620, 960), Pal.A(Pal.Ink, .9f), Ui.Cut).transform; bool beast = Beast;
            Ui.Label(bg, TL, TL, new Vector2(40, -20), new Vector2(1000, 64), beast ? "ELIGE TU ASESINO" : Prey ? "ELIGE TU UTILIDAD" : "ELIGE TUS ARMAS", 46, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic); clock = Ui.Label(bg, TL, TL, new Vector2(1430, -16), new Vector2(150, 72), "", 56, Pal.Lime, TextAnchor.MiddleRight, FontStyle.BoldAndItalic); if (Practice.On) Ui.Btn(bg, TL, TL, new Vector2(1120, -22), new Vector2(460, 58), beast ? "IR AL MODO DISPAROS" : "IR AL MODO ASESINO", 26, Pal.Violet, Pal.Cream, () => Practice.Begin(!beast)); else Ui.Label(bg, TL, TL, new Vector2(1060, -26), new Vector2(360, 52), Shop.Say(Shop.Coins), 28, Pal.Gold, TextAnchor.MiddleRight);
            Game.I.player.loadout.CopyTo(cur, 0); WeaponDef d; int price; bool mine; string name, text;
            if (beast)
            {
                int kk = look >= 0 ? look : Cfg.KillerLook; var kl = Killers.Get(kk); var st = Weapons.StyleOf(kl.name); d = st.melee; mine = Shop.Has(kl); price = Shop.Price(kl); name = kl.name; text = st.how; Stage.I.Play(d, kk);
                for (int i = 0; i < Killers.All.Count && i < 12; i++) { int k = i; var q = Killers.All[i]; if (Secretos.Closed(q)) continue; bool on = Cfg.KillerLook == i; Card(i, 108, q.name, null, on, kk == i, Shop.Has(q) ? 0 : Shop.Price(q), () => PickKiller(k)); }
            }
            else
            {
                if (!Prey) for (int s = 0; s < 4; s++) { int k = s; Ui.Btn(bg, TL, TL, new Vector2(40 + s * 388, -98), new Vector2(376, 62), Weapons.SlotNames[s] + ":  " + Weapons.Get(s, cur[s]).name, 23, s == slot ? Pal.Lime : Pal.Deep, s == slot ? Pal.Ink : Pal.Cream, () => Tab(k)); }
                int kk = look >= 0 ? look : cur[slot]; var l = Weapons.BySlot[slot]; d = Weapons.Get(slot, kk); if (Prey && d.boom == Boom.Blast) d = Weapons.Get(3, 1); mine = Shop.Has(d); price = Shop.Price(d); name = d.name; text = d.desc; Stage.I.Play(d);
                int n = 0; for (int i = 0; i < l.Count; i++) { if (Prey && l[i].boom == Boom.Blast || Secretos.Closed(l[i])) continue; int k = i; Card(n++, 178, l[i].name, Stage.I.Photo(l[i]), cur[slot] == i, l[i] == d, Shop.Has(l[i]) ? 0 : Shop.Price(l[i]), () => Pick(k)); }
            }
            // Demostracion
            void Pic(Texture t, float x, float y, float w) { var r = Ui.Node("vista", bg, TL, TL, new Vector2(x, y), new Vector2(w, w / 2)); var im = r.gameObject.AddComponent<RawImage>(); im.texture = t; im.raycastTarget = false; }
            Pic(Stage.I.demo, 830, -178, 750); if (!d.bare) { float px = d.kind == Kind.Melee ? 836 : 1130; Ui.Box(bg, TL, TL, new Vector2(px, d.kind == Kind.Melee ? -184 : -409), new Vector2(268, 138), Pal.A(Pal.Teal, .8f)); Pic(Stage.I.spin, px + 4, d.kind == Kind.Melee ? -188 : -413, 260); }
            Ui.Label(bg, TL, TL, new Vector2(830, -560), new Vector2(740, 50), name, 42, beast || d.color == Pal.Steel ? Pal.Cream : d.color, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic); Ui.Label(bg, TL, TL, new Vector2(830, -610), new Vector2(750, 38), text, 25, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.Normal);
            float dm = d.dmg * Mathf.Max(1, d.pellets) * Mathf.Max(1, d.burst); if (d.slot < 3) { Bar(0, "Daño", dm.ToString("0"), dm / 110); Bar(1, "Cadencia", d.rpm.ToString("0") + "/min", d.rpm / 1500); Bar(2, "Alcance", d.kind == Kind.Melee ? d.reach.ToString("0.#") + " m" : d.kind == Kind.Shot ? "Proyectil" : d.near.ToString("0") + " m", d.kind == Kind.Melee ? d.reach / 60 : d.kind == Kind.Shot ? .7f : d.near / 60); Bar(3, "Velocidad", (d.speed * 100).ToString("0") + " %", (d.speed - .6f) / .6f); } else Ui.Label(bg, TL, TL, new Vector2(830, -664), new Vector2(750, 38), Menu.Stats(d), 26, Pal.Lime, TextAnchor.MiddleLeft);
            if (!mine) { bool can = Shop.Coins >= price; Ui.Btn(bg, TL, TL, new Vector2(830, -838), new Vector2(430, 86), can ? "COMPRAR · " + Shop.Say(price) : "TE FALTAN " + Shop.Say(price - Shop.Coins), 25, can ? Pal.Gold : Pal.Deep, can ? Pal.Ink : Pal.Gold, () => { if (beast) { var kl = Killers.Get(look); if (Shop.Buy(kl)) TakeKiller(look); } else if (Shop.Buy(d)) Take(Weapons.BySlot[slot].IndexOf(d)); Draw(); }); }
            Ui.Btn(bg, TL, TL, new Vector2(mine ? 830 : 1276, -838), new Vector2(mine ? 750 : 304, 86), "¡LISTO!", 42, Pal.Lime, Pal.Ink, Ready);
        }
        readonly int[] cur = new int[4];

        void Card(int i, float top, string name, Texture pic, bool on, bool seen, int price, System.Action act)
        {
            var b = Ui.Btn(bg, TL, TL, new Vector2(40 + i % 3 * 258, -top - i / 3 * 148), new Vector2(248, 138), "", 20, on ? Pal.Lime : seen ? Pal.Teal : Pal.Deep, Pal.Cream, act); var o = Mid;
            if (pic) { var r = Ui.Node("foto", b.transform, o, o, new Vector2(0, 17), new Vector2(236, 92)); var im = r.gameObject.AddComponent<RawImage>(); im.texture = pic; im.raycastTarget = false; if (price > 0) im.color = new Color(.62f, .62f, .62f, 1); }
            Ui.Label(b.transform, o, o, new Vector2(price > 0 ? -34 : 0, pic ? -49 : 0), new Vector2(170, 34), name, 22, on ? Pal.Ink : Pal.Cream); if (price > 0) Ui.Label(b.transform, o, o, new Vector2(80, pic ? -49 : 0), new Vector2(70, 34), price.ToString(), 21, Pal.Gold);
        }
        void Bar(int i, string n, string v, float k)
        {
            float x = 830 + i % 2 * 380, y = -664 - i / 2 * 74; Ui.Label(bg, TL, TL, new Vector2(x, y), new Vector2(200, 34), n, 23, Pal.A(Pal.Cream, .8f), TextAnchor.MiddleLeft, FontStyle.Normal); Ui.Label(bg, TL, TL, new Vector2(x + 180, y), new Vector2(180, 34), v, 23, Pal.Lime, TextAnchor.MiddleRight);
            Ui.Box(bg, TL, TL, new Vector2(x, y - 38), new Vector2(360, 14), Pal.Deep); Ui.Box(bg, TL, TL, new Vector2(x, y - 38), new Vector2(360 * Mathf.Clamp(k, .04f, 1), 14), Pal.Teal);
        }
    }
}