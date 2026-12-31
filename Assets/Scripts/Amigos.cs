using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Amigos guardados: bots (se pueden llamar a tu equipo) y jugadores (su sala sale marcada).
    public static class Amigos
    {
        public class A { public string nick; public bool bot, called; public int persona, skin, face; }
        public const int Max = 8;
        public static List<A> All()
        {
            var l = new List<A>();
            foreach (var line in PlayerPrefs.GetString("amigos", "").Split('\n'))
            {
                var p = line.Split('\t'); if (p.Length != 6 || !int.TryParse(p[3], out int pe) || !int.TryParse(p[4], out int sk) || !int.TryParse(p[5], out int fa)) continue;
                l.Add(new A { nick = p[0], bot = p[1] == "1", called = p[2] == "1", persona = pe, skin = sk, face = fa });
            }
            return l;
        }
        static void Save(List<A> l) { var t = new System.Text.StringBuilder(); foreach (var a in l) t.Append($"{a.nick}\t{(a.bot ? 1 : 0)}\t{(a.called ? 1 : 0)}\t{a.persona}\t{a.skin}\t{a.face}\n"); PlayerPrefs.SetString("amigos", t.ToString()); PlayerPrefs.Save(); }
        public static bool Is(string nick) => All().Exists(a => a.nick == nick);
        public static bool Add(Fighter f)
        {
            var l = All(); if (!f || f == Game.I.player || f.member == null || f.member.boss || l.Count >= Max || l.Exists(a => a.nick == f.nick)) return false;
            l.Add(new A { nick = f.nick, bot = f.bot, persona = f.member.persona, skin = f.suitSkin, face = f.face }); Save(l); return true;
        }
        public static void Remove(string nick) { var l = All(); l.RemoveAll(a => a.nick == nick); Save(l); }
        public static void Call(string nick) { var l = All(); var a = l.Find(q => q.nick == nick); if (a != null && a.bot) a.called = !a.called; Save(l); }
    }

    public partial class Game
    {
        /// Los amigos bot que has llamado entran en tu equipo.
        void Invite(List<Member> to)
        {
            foreach (var a in Amigos.All())
            {
                if (!a.bot || !a.called || to.Exists(q => q.nick == a.nick)) continue;
                var m = new Member { id = NextId(), owner = 0, team = 0, suit = 0, skin = Skins.Clean(a.skin), face = Cara.Clean(a.face), persona = Mathf.Clamp(a.persona, 0, 4), nick = a.nick };
                for (int s = 0; s < 4; s++) m.load[s] = Random.Range(0, Weapons.Open(s));
                to.Insert(0, m);
            }
        }
    }

    public partial class Menu
    {
        void DrawFriends(Transform p)
        {
            float y = -50;
            void Title(string t) { Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(1180, 40), t, 30, Pal.Gold, TextAnchor.MiddleLeft); y -= 52; }
            void Row(string text, string b1, System.Action a1, string b2, System.Action a2, bool on = false)
            {
                Ui.Box(p, TL, TL, new Vector2(50, y), new Vector2(1180, 54), Pal.Deep); Ui.Label(p, TL, TL, new Vector2(70, y), new Vector2(600, 54), text, 26, Pal.Cream, TextAnchor.MiddleLeft);
                if (b1 != null) Ui.Btn(p, TL, TL, new Vector2(720, y - 4), new Vector2(300, 46), b1, 22, on ? Pal.Lime : Pal.Teal, Pal.Ink, () => { a1(); Draw(); });
                if (b2 != null) Ui.Btn(p, TL, TL, new Vector2(1040, y - 4), new Vector2(180, 46), b2, 22, Pal.A(Pal.Ink, .9f), Pal.Cream, () => { a2(); Draw(); });
                y -= 60;
            }
            var all = Amigos.All(); Title($"TUS AMIGOS ({all.Count} de {Amigos.Max})");
            if (all.Count == 0) Row("Todavía no tienes. Agrégalos aquí durante una partida.", null, null, null, null);
            foreach (var a in all) { var n = a.nick; Row(n + (a.bot ? "   ·   bot" : "   ·   jugador"), a.bot ? a.called ? "EN TU EQUIPO" : "LLAMAR" : null, () => Amigos.Call(n), "QUITAR", () => Amigos.Remove(n), a.called); }
            y -= 16; Title("EN ESTA PARTIDA"); int shown = 0;
            foreach (var f in Game.I.fighters) { var q = f; if (!q || q == Game.I.player || q.member == null || q.member.boss || Amigos.Is(q.nick) || y < -900) continue; shown++; Row(q.nick + (q.bot ? "   ·   bot" : "   ·   jugador"), "AGREGAR", () => Amigos.Add(q), null, null); }
            if (shown == 0) Row("Entra a una partida o a una sala para ver a quién agregar.", null, null, null, null);
        }
    }
}