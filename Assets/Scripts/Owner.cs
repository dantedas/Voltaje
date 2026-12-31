using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Voltaje
{
    /// El dueño del juego: voltios infinitos y panel. Se reconoce por una llave que solo tiene el; aqui va su huella, no la llave.
    public static class Owner
    {
        const string Seal = "03CB30BE4EAE6E7B2ADA166C03DFAA683040132C840D56C99E85B2057B7F0A39"; static int known = -1; public static bool Test;
        public static bool On { get { if (Test) return true; if (known < 0) known = !Cfg.Deaf && (Fits(PlayerPrefs.GetString("llave", "")) || Fits(FromFile())) ? 1 : 0; return known == 1; } }
        static byte[] Hash(string s) { using var h = System.Security.Cryptography.SHA256.Create(); return h.ComputeHash(Encoding.UTF8.GetBytes(s)); }
        static string Tidy(string s) { var b = new StringBuilder(); foreach (char c in (s ?? "").ToUpperInvariant()) if (c < 128 && char.IsLetterOrDigit(c) && b.Length < 40) b.Append(c); return b.ToString(); }
        /// Solo para las pruebas: la llave de este equipo es la buena.
        public static bool KeyHere => Fits(FromFile());
        static bool Fits(string k) { k = Tidy(k); return k.Length > 8 && System.BitConverter.ToString(Hash("voltaje:" + k)).Replace("-", "") == Seal; }
        static string FromFile() { try { string f = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "VOLTAJE-llave-secreta", "llave.txt"); return File.Exists(f) ? File.ReadAllText(f) : ""; } catch (System.Exception) { return ""; } }
        /// Para el movil: se escribe una vez.
        public static bool Enter(string k) { if (!Fits(k)) { Sfx.Ui("deny"); return false; } PlayerPrefs.SetString("llave", Tidy(k)); PlayerPrefs.Save(); known = 1; Sfx.Ui("win"); return true; }

        // ---------- baneos ----------
        /// Codigo que identifica a este equipo en las salas, sin revelar el numero real.
        static ulong pass; public static ulong Pass { get { if (pass == 0) { string d = SystemInfo.deviceUniqueIdentifier; if (string.IsNullOrEmpty(d) || d == SystemInfo.unsupportedIdentifier) { d = PlayerPrefs.GetString("pase", ""); if (d == "") { d = System.Guid.NewGuid().ToString(); PlayerPrefs.SetString("pase", d); } } pass = System.BitConverter.ToUInt64(Hash("voltaje-pase:" + d), 0); } return pass; } }
        public class Ban { public ulong pass; public string name; } static List<Ban> bans;
        public static List<Ban> Bans { get { if (bans == null) { bans = new List<Ban>(); foreach (var l in PlayerPrefs.GetString("vetados", "").Split('\n')) { int c = l.IndexOf(':'); if (c > 0 && ulong.TryParse(l.Substring(0, c), out var u)) bans.Add(new Ban { pass = u, name = l.Substring(c + 1) }); } } return bans; } }
        static void Save() { var b = new StringBuilder(); foreach (var q in Bans) b.Append(q.pass).Append(':').Append(q.name).Append('\n'); PlayerPrefs.SetString("vetados", b.ToString()); PlayerPrefs.Save(); }
        public static bool Banned(ulong u) => Bans.Exists(q => q.pass == u);
        public static void Expel(Peer p) { if (!On || !Net.Host || p == null) return; if (!Banned(p.pass)) Bans.Add(new Ban { pass = p.pass, name = p.name }); Save(); Net.Kick(p.id, "Estás baneado de las salas de " + Net.Name + "."); }
        public static void Pardon(Ban b) { Bans.Remove(b); Save(); }

        // ---------- bots ----------
        public static int Limit => Application.isMobilePlatform ? 14 : 24;
        public static bool CanSpawn => On && !Net.Client && (Game.I.state == Game.State.Lobby || Game.I.state == Game.State.Countdown || Game.I.state == Game.State.Fight);
        /// kind: 0 mezcla, 1 a 5 personalidades, 6 en adelante asesinos. Devuelve cuantos cupieron.
        public static int Spawn(int kind, int count, bool foe)
        {
            var g = Game.I; if (!CanSpawn) return 0; int n = 0; for (; n < count && g.fighters.Count < Limit; n++) { var f = g.Extra(kind, foe); f.Revive(Spot(n), Random.value * 360); f.shield = .6f; Net.SendAdd(f, -1); } return n;
        }
        public static int SpawnAll(bool foe) { int n = 0; for (int k = 1; k < 6 + Killers.All.Count; k++) n += Spawn(k, 1, foe); return n; }
        public static Vector3 Spot(int i)
        {
            var g = Game.I; if (g.player && g.player.alive) for (int k = 0; k < 14; k++) { float d = g.InLobby ? Random.Range(3f, 6f) : Random.Range(8f, 15f); Vector3 q = g.player.transform.position + Quaternion.Euler(0, g.player.yaw + Random.Range(-60f, 60f) * (1 + k * .25f), 0) * Vector3.forward * d; if (UnityEngine.AI.NavMesh.SamplePosition(q, out var h, 1.5f, -1) && Mathf.Abs(h.position.y - g.player.transform.position.y) < 3 && !g.fighters.Exists(f => f.alive && (f.transform.position - h.position).sqrMagnitude < 1.4f)) return h.position + Vector3.up * .05f; }
            return Arena.I.RandomSpot() + Vector3.up * .05f;
        }
        public static int Clear()
        {
            var g = Game.I; if (Net.Client) return 0; var l = g.fighters.FindAll(f => f.member != null && f.member.extra);
            foreach (var f in l) { if (f.chain) f.chain.Kill(); if (f.hooked) f.hooked.Release(); if (f.axe) Object.Destroy(f.axe.gameObject); if (f.stuckAxe) f.stuckAxe.Drop(); int id = f.id; Net.TellAll(Net.K.Drop, w => w.Write((byte)id)); g.Remove(f); } return l.Count;
        }
    }

    /// Normas para jugar en linea. Quien no las acepta no entra en ninguna sala.
    public static class Terms
    {
        public const int Version = 1;
        public static bool Ok => Cfg.Deaf || PlayerPrefs.GetInt("terminos", 0) == Version;
        public static void Accept() { PlayerPrefs.SetInt("terminos", Version); PlayerPrefs.Save(); }
        public static readonly string[] Lines =
        {
            "Juega limpio: nada de trampas ni de programas que modifiquen el juego.",
            "Respeta a los demás: sin insultos, amenazas ni acoso, tampoco por voz.",
            "No compartas datos personales, ni tuyos ni de otras personas.",
            "Este juego tiene mucha sangre y miedo. Si eres menor, pide permiso en casa.",
            "Quien crea la sala manda en ella y puede sacarte cuando quiera.",
            "Si no cumples estas normas, el dueño del juego puede banearte de sus salas.",
            "Los voltios son solo del juego: no se compran ni se cambian por dinero.",
            "En la sala se comparten tu nombre, lo que escribes y lo que dices con el micrófono\nabierto. Tu equipo envía también un código que lo identifica, para los baneos.",
        };
    }

    public partial class Menu
    {
        int botKind, botN, note; bool friend, reading; string said = "";
        static readonly int[] Many = { 1, 3, 5, 10 };

        void DrawTerms(Transform p)
        {
            Ui.Label(p, TL, TL, new Vector2(50, -30), new Vector2(1180, 60), "TÉRMINOS Y CONDICIONES", 44, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            Ui.Label(p, TL, TL, new Vector2(50, -92), new Vector2(1180, 40), Terms.Ok ? "Estas son las normas para jugar en línea." : "Para jugar en línea tienes que aceptar estas normas.", 27, Pal.Gold, TextAnchor.MiddleLeft);
            for (int i = 0; i < Terms.Lines.Length; i++) { float y = -156 - i * 78; Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(60, 66), (i + 1).ToString(), 36, Pal.Lime, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic); Ui.Label(p, TL, TL, new Vector2(110, y), new Vector2(1120, 70), Terms.Lines[i], 27, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.Normal); }
            if (Terms.Ok) { Ui.Btn(p, TL, TL, new Vector2(50, -820), new Vector2(1180, 90), "VOLVER", 34, Pal.Lime, Pal.Ink, () => { reading = false; Draw(); }); return; }
            Ui.Btn(p, TL, TL, new Vector2(50, -820), new Vector2(780, 90), "ACEPTO LAS NORMAS", 38, Pal.Lime, Pal.Ink, () => { Terms.Accept(); reading = false; Draw(); }); Ui.Btn(p, TL, TL, new Vector2(850, -820), new Vector2(380, 90), "NO ACEPTO", 32, Pal.Deep, Pal.Cream, () => Tab(0));
        }

        void DrawOwner(Transform p)
        {
            var g = Game.I; Head(p, -22, "HACER APARECER BOTS"); int nk = Mathf.Min(12, Killers.All.Count);
            void Kind(int k, string n, float x, float y, float w) => Ui.Btn(p, TL, TL, new Vector2(x, y), new Vector2(w, 54), n, 23, botKind == k ? Pal.Teal : Pal.Deep, botKind == k ? Pal.Ink : Pal.Cream, () => { botKind = k; Draw(); });
            for (int i = 0; i < 6; i++) Kind(i, i == 0 ? "Mezcla" : Banter.Names[i - 1], 50 + i * 199, -66, 185);
            for (int i = 0; i < nk; i++) Kind(6 + i, Killers.All[i].name, 50 + i % 4 * 298.5f, -130 - i / 4 * 62, 284);
            float y = -130 - (nk + 3) / 4 * 62 - 8; for (int i = 0; i < 4; i++) { int k = i; Ui.Btn(p, TL, TL, new Vector2(50 + i * 114, y), new Vector2(100, 56), Many[i].ToString(), 27, botN == i ? Pal.Teal : Pal.Deep, botN == i ? Pal.Ink : Pal.Cream, () => { botN = k; Draw(); }); }
            for (int i = 0; i < 2; i++) { bool f = i == 1; Ui.Btn(p, TL, TL, new Vector2(530 + i * 357, y), new Vector2(343, 56), f ? "DE MI EQUIPO" : "CONTRA MÍ", 25, friend == f ? Pal.Teal : Pal.Deep, friend == f ? Pal.Ink : Pal.Cream, () => { friend = f; Draw(); }); }
            y -= 68; void Say(int n, string what) { said = n == 0 ? !Owner.CanSpawn ? Net.Client ? "Solo puedes hacerlo en una sala creada por ti." : "Entra antes en la sala, en la práctica o en una partida." : "No caben más: el máximo es " + Owner.Limit + " luchadores." : n + what; Draw(); }
            Ui.Btn(p, TL, TL, new Vector2(50, y), new Vector2(460, 84), "¡APARECER!", 38, Pal.Lime, Pal.Ink, () => Say(Owner.Spawn(botKind, Many[botN], !friend), " en el mapa.")); Ui.Btn(p, TL, TL, new Vector2(530, y), new Vector2(343, 84), "UNO DE CADA", 30, Pal.Gold, Pal.Ink, () => Say(Owner.SpawnAll(!friend), " en el mapa.")); Ui.Btn(p, TL, TL, new Vector2(887, y), new Vector2(343, 84), "QUITARLOS", 30, Pal.Deep, Pal.Cream, () => { said = Owner.Clear() + " quitados."; Draw(); });
            y -= 90; Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(1180, 36), said != "" ? said : g.Hunt ? "En el modo Asesino, los asesinos cazan y los demás son supervivientes." : "Tecla P: abrir este panel durante la partida.", 25, Pal.A(Pal.Cream, .85f), TextAnchor.MiddleLeft, FontStyle.Normal);
            y -= 48; Head(p, y, "JUGADORES DE TU SALA"); y -= 44; int rows = 0, max = Mathf.FloorToInt((y + 940) / 62);
            if (!Net.Host) { Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(1180, 50), Net.Client ? "Estás en la sala de otra persona: aquí no puedes dar voltios ni banear." : "Crea una sala en EN LÍNEA para dar voltios y banear.", 26, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.Normal); y -= 62; rows++; }
            else if (Net.peers.Count == 0) { Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(1180, 50), "Todavía no ha entrado nadie.  Código: " + Net.code, 26, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.Normal); y -= 62; rows++; }
            else foreach (var q in new List<Peer>(Net.peers.Values))
            {
                if (rows++ >= max) break; var k = q; Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(330, 54), q.name, 28, Pal.Cream, TextAnchor.MiddleLeft);
                for (int i = 0; i < 3; i++) { int c = new[] { 100, 500, 1000 }[i]; Ui.Btn(p, TL, TL, new Vector2(390 + i * 142, y), new Vector2(132, 54), "+" + c, 25, Pal.Gold, Pal.Ink, () => { Net.SendGift(k.id, c); said = Shop.Say(c) + " para " + k.name + "."; Draw(); }); }
                Ui.Btn(p, TL, TL, new Vector2(830, y), new Vector2(180, 54), "SACAR", 25, Pal.Deep, Pal.Cream, () => { Net.Kick(k.id); Draw(); }); Ui.Btn(p, TL, TL, new Vector2(1022, y), new Vector2(208, 54), "BANEAR", 25, Pal.Coral, Pal.Ink, () => { Owner.Expel(k); said = k.name + " ya no puede entrar en tus salas."; Draw(); }); y -= 62;
            }
            foreach (var b in new List<Owner.Ban>(Owner.Bans)) { if (rows++ >= max) break; var k = b; Ui.Label(p, TL, TL, new Vector2(50, y), new Vector2(700, 54), b.name + "  ·  baneado", 26, Pal.A(Pal.Coral, .95f), TextAnchor.MiddleLeft); Ui.Btn(p, TL, TL, new Vector2(1022, y), new Vector2(208, 54), "PERDONAR", 25, Pal.Deep, Pal.Cream, () => { Owner.Pardon(k); said = k.name + " puede volver a entrar."; Draw(); }); y -= 62; }
        }
    }
}