using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;

namespace Voltaje
{
    /// Otro jugador de la sala.
    public class Peer
    {
        public ulong pass; public int id, skin, killer, face; public string name = "Rival"; internal int careK; internal float careAt, lootT; public int[] load = new int[4]; public bool muted; public VoiceOut voice; public float seen;
        internal EndPoint at; internal uint sent, got; internal readonly List<Mail> mail = new List<Mail>(); internal readonly Dictionary<uint, byte[]> early = new Dictionary<uint, byte[]>();
        internal class Mail { public uint n; public byte[] data; public float next; }
        public void Free() { if (voice) UnityEngine.Object.Destroy(voice.gameObject); }
    }

    /// Sala por UDP con codigo. Cada equipo mueve a su jugador; el anfitrion decide daño, bajas y rondas, y revisa lo que recibe.
    public static class Net
    {
        enum T : byte { Find, Here, Hello, Welcome, Deny, Bye, Mail, Ack, State, Shot, Voice }
        public enum K : byte { Cast, Add, Drop, Place, Phase, Hit, Hurt, Fall, Heal, Say, Look, Booths, Names, Hunt, Body, Care, Axe, Chain, Gift, Loot, Grip, Pal, Glass }
        public const int Port = 27810, MaxPlayers = 6; const byte Magic = 0x56, Version = 10;
        public static int port = Port; public static bool loopback; public static float loss; // para las pruebas
        static Socket sock, finder; static bool host, joined; static EndPoint target; static float helloT, helloEnd, stateT, findT; static uint tick; static readonly byte[] buf = new byte[4096]; static readonly Dictionary<int, uint> ticks = new Dictionary<int, uint>();
        public static readonly Dictionary<int, Peer> peers = new Dictionary<int, Peer>(); public static int me; public static string status = "", code = "";
        static string want; static float wantT; public static bool Seeking => want != null;
        public class Room { public string code = "", name = ""; public int count; public float seen; public IPEndPoint at; } public static readonly List<Room> rooms = new List<Room>();
        public static bool Host => host; public static bool Client => joined; public static bool On => host || joined; public static bool Joining => sock != null && !On; static Game G => Game.I;
        static string myName; public static string Name { get => myName ??= Fix(PlayerPrefs.GetString("nombre", "Jugador " + UnityEngine.Random.Range(100, 999))); set { string v = Fix(value); if (v == "") return; myName = v; PlayerPrefs.SetString("nombre", v); } }
        public static string Fix(string s) { var b = new System.Text.StringBuilder(); foreach (char c in s ?? "") if ((char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_') && b.Length < 14) b.Append(c); return b.ToString().Trim(); }
        static string Code(string s) { var b = new System.Text.StringBuilder(); foreach (char c in (s ?? "").ToUpperInvariant()) if (c < 128 && char.IsLetterOrDigit(c) && b.Length < 8) b.Append(c); return b.ToString(); }

        // ---------- abrir y cerrar ----------
        static Socket Open(int p)
        {
            var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, EnableBroadcast = true, ReceiveBufferSize = 1 << 19 };
            try { s.IOControl(-1744830452, new byte[4], null); } catch { } // en Windows, que un invitado se vaya no debe cerrar el socket
            try { s.Bind(new IPEndPoint(loopback ? IPAddress.Loopback : IPAddress.Any, p)); } catch { s.Dispose(); throw; } return s;
        }
        public static bool Create(string c = null)
        {
            Leave(); code = Code(c); if (code.Length < 3) { const string L = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; code = ""; for (int i = 0; i < 4; i++) code += L[UnityEngine.Random.Range(0, L.Length)]; }
            try { sock = Open(port); } catch (SocketException) { status = "El puerto " + port + " está ocupado. ¿Ya hay otra sala abierta en este equipo?"; code = ""; return false; }
            host = true; me = 0; status = ""; G.EnterLobby(); return true;
        }
        /// Entra con el codigo de una sala de la misma red, o con la direccion del anfitrion.
        public static bool Enter(string text)
        {
            text = (text ?? "").Trim(); if (text.IndexOf('.') >= 0) return Join(text); text = Code(text); if (text.Length < 3) { status = "El código lleva de 3 a 8 letras o números."; return false; }
            Leave(); rooms.Clear(); want = text; wantT = Time.unscaledTime + 4; findT = 0; status = "Buscando la sala " + text + "…"; return true;
        }
        public static bool Join(string text)
        {
            int p = port, c = text.IndexOf(':'); if (c > 0) { if (!int.TryParse(text.Substring(c + 1), out p) || p < 1 || p > 65535) { status = "Esa dirección no es válida."; return false; } text = text.Substring(0, c); }
            if (text.Split('.').Length != 4 || !IPAddress.TryParse(text, out var ip)) { status = "Escribe la dirección así: 192.168.1.20"; return false; } return Join(new IPEndPoint(ip, p));
        }
        public static bool Join(IPEndPoint at) { Leave(); try { sock = Open(0); } catch (SocketException) { status = "No pude abrir la conexión."; return false; } target = at; helloT = 0; helloEnd = Time.unscaledTime + 7; status = "Conectando…"; return true; }
        public static void Leave()
        {
            if (sock != null) { if (On) foreach (var q in peers.Values) if (q.at != null) for (int i = 0; i < 3; i++) Raw(q.at, T.Bye, null); sock.Dispose(); sock = null; }
            foreach (var q in peers.Values) q.Free(); peers.Clear(); ticks.Clear(); host = joined = false; me = 0; target = null; status = code = ""; want = null;
        }
        static void Lost(string why) { Leave(); Voice.Close(); status = why; G.state = Game.State.Menu; G.EnterLobby(); Hud.I.Log("", why); }
        public static void Kick(int id, string why = "El anfitrión te sacó de la sala.") { if (host && peers.TryGetValue(id, out var q)) { for (int i = 0; i < 4; i++) Raw(q.at, T.Deny, w => w.Write(why)); Drop(q); } }
        static void Drop(Peer q) { peers.Remove(q.id); q.Free(); G.Left(q); if (host) SendNames(); Menu.I.Refresh(); }

        /// Direccion para los amigos de la misma red.
        public static string Address()
        {
            try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) { if (n.OperationalStatus != OperationalStatus.Up) continue; var ip = n.GetIPProperties(); bool gate = false; foreach (var g in ip.GatewayAddresses) if (g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)) gate = true; if (gate) foreach (var a in ip.UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork) return a.Address.ToString(); } } catch (Exception) { } return "sin red";
        }

        // ---------- envio ----------
        static byte[] Pack(T t, Action<BinaryWriter> f) { var m = new MemoryStream(64); var w = new BinaryWriter(m); w.Write(Magic); w.Write(Version); w.Write((byte)t); f?.Invoke(w); return m.ToArray(); }
        static void Raw(EndPoint to, T t, Action<BinaryWriter> f) => Raw(sock, to, Pack(t, f));
        static void Raw(Socket s, EndPoint to, byte[] d) { if (s == null || to == null || (loss > 0 && UnityEngine.Random.value < loss)) return; try { s.SendTo(d, to); } catch (SocketException) { } }
        public static void Tell(int id, K k, Action<BinaryWriter> f) { if (peers.TryGetValue(id, out var q)) Post(q, k, f); }
        public static void TellAll(K k, Action<BinaryWriter> f, int except = -1) { if (host) foreach (var q in peers.Values) if (q.id != except) Post(q, k, f); }
        public static void Ask(K k, Action<BinaryWriter> f) { if (joined && peers.TryGetValue(0, out var q)) Post(q, k, f); }
        static void Post(Peer q, K k, Action<BinaryWriter> f) { uint n = ++q.sent; var d = Pack(T.Mail, w => { w.Write(n); w.Write((byte)k); f?.Invoke(w); }); q.mail.Add(new Peer.Mail { n = n, data = d, next = Time.unscaledTime + .12f }); Raw(sock, q.at, d); }
        static void W(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        static void S(BinaryWriter w, float f, float k) => w.Write((short)Mathf.Clamp(f * k, -32000, 32000));
        static float F(BinaryReader r) { float f = r.ReadSingle(); if (float.IsNaN(f) || Mathf.Abs(f) > 5000) throw new InvalidDataException(); return f; }
        static Vector3 V(BinaryReader r) => new Vector3(F(r), F(r), F(r));

        // ---------- bucle ----------
        public static void Pump()
        {
            float now = Time.unscaledTime; Read(sock); Read(finder); Seek(); if (sock == null) return;
            if (!On) { if (now > helloEnd) { Leave(); status = "Nadie respondió. Revisa el código o la dirección y que la sala esté abierta."; return; } if (now > helloT) { helloT = now + .4f; Raw(target, T.Hello, w => { w.Write(Name); WriteLook(w); w.Write((byte)(Terms.Ok ? Terms.Version : 0)); w.Write(Owner.Pass); }); } return; }
            foreach (var q in new List<Peer>(peers.Values))
            {
                if (q.voice) { var f = G.OfPeer(q.id); if (f) q.voice.transform.position = f.Eye; }
                if (q.at == null) continue; if (now - q.seen > 9) { if (host) Drop(q); else { Lost("Se perdió la conexión con la sala."); return; } continue; }
                if (q.mail.Count > 900) { if (host) Drop(q); else { Lost("La conexión es demasiado lenta."); return; } continue; }
                int burst = 0; foreach (var m in q.mail) { if (++burst > 60) break; if (m.next < now) { m.next = now + .15f; Raw(sock, q.at, m.data); } }
            }
        }
        /// Treinta veces por segundo: donde estan mis luchadores (o todos, si soy el anfitrion).
        public static void Send()
        {
            if (!On || Time.unscaledTime < stateT) return; stateT = Time.unscaledTime + .033f; tick++;
            var l = new List<Fighter>(); if (G.InMatch) foreach (var f in G.fighters) if (f.alive && (host || !f.remote)) l.Add(f);
            var d = Pack(T.State, w =>
            {
                w.Write(tick); w.Write((byte)l.Count);
                foreach (var f in l) { var m = f.motor; w.Write((byte)f.id); W(w, f.transform.position); S(w, m.vel.x, 100); S(w, m.vel.y, 100); S(w, m.vel.z, 100); S(w, Mathf.DeltaAngle(0, f.yaw), 100); S(w, f.pitch, 100); w.Write((byte)((m.grounded ? 1 : 0) | (m.sliding ? 2 : 0) | (m.cc.height < 1.5f ? 4 : 0) | (m.Dashing ? 8 : 0) | (int)m.act << 4 | (m.ceil ? 128 : 0))); w.Write((byte)(f.arms.cur | (f.Dark ? 4 : 0))); w.Write((byte)Mathf.Clamp(Mathf.CeilToInt(f.hp), 0, 255)); }
            });
            foreach (var q in peers.Values) if (q.at != null) Raw(sock, q.at, d);
        }
        static void Seek() { if (want == null) return; Search(true); string c = want; var r = rooms.Find(q => q.code == c); if (r != null) { Join(r.at); return; } if (Time.unscaledTime < wantT) return; want = null; status = "No encontré la sala " + c + " en tu red."; }
        static void Read(Socket s)
        {
            if (s == null) return; EndPoint from = new IPEndPoint(IPAddress.Any, 0);
            for (int i = 0; i < 600 && (s == sock || s == finder); i++)
            {
                int n; try { if (s.Available == 0) return; n = s.ReceiveFrom(buf, ref from); } catch (SocketException) { continue; } catch (ObjectDisposedException) { return; }
                if (n < 3 || buf[0] != Magic || (loss > 0 && UnityEngine.Random.value < loss)) continue; var d = new byte[n]; Buffer.BlockCopy(buf, 0, d, 0, n);
                try { using var r = new BinaryReader(new MemoryStream(d, 3, n - 3)); if (d[1] != Version) { if (host && d[2] == (byte)T.Hello) Raw(from, T.Deny, w => w.Write("Tienen versiones distintas del juego.")); continue; } Handle((T)d[2], r, from, d); }
                catch (Exception e) when (Broken(e)) { } // paquete roto: se ignora
            }
        }
        static bool Broken(Exception e) => e is IOException || e is ArgumentException || e is IndexOutOfRangeException || e is FormatException;
        static Peer At(EndPoint e) { foreach (var q in peers.Values) if (q.at != null && q.at.Equals(e)) return q; return null; }

        static void Handle(T t, BinaryReader r, EndPoint from, byte[] raw)
        {
            float now = Time.unscaledTime;
            if (t == T.Find) { if (host) Raw(from, T.Here, w => { w.Write(Name); w.Write((byte)(peers.Count + 1)); w.Write(code); }); return; }
            if (t == T.Here) { string nm = Fix(r.ReadString()); int c = r.ReadByte(); string cd = Code(r.ReadString()); var at = (IPEndPoint)from; var o = rooms.Find(q => q.at.Equals(at)); if (o == null) { if (rooms.Count >= 5) return; rooms.Add(o = new Room { at = new IPEndPoint(at.Address, at.Port) }); } o.name = nm; o.count = c; o.code = cd; o.seen = now; return; }
            if (t == T.Hello)
            {
                if (!host) return; var old = At(from); void Hi(Peer q) => Raw(from, T.Welcome, w => { w.Write((byte)q.id); w.Write(code); w.Write(Name); }); if (old != null) { Hi(old); return; }
                if (peers.Count + 1 >= MaxPlayers) { Raw(from, T.Deny, w => w.Write("La sala está llena.")); return; } if (!G.InLobby && !(G.Zone && G.state == Game.State.Fight)) { Raw(from, T.Deny, w => w.Write("Están en plena partida. Vuelve a intentarlo cuando regresen a la sala.")); return; }
                string nm = Fix(r.ReadString()); int id = 1; while (peers.ContainsKey(id)) id++; old = new Peer { id = id, name = nm == "" ? "Rival " + id : nm, at = new IPEndPoint(((IPEndPoint)from).Address, ((IPEndPoint)from).Port), seen = now }; ReadLook(r, old); int tv = r.ReadByte(); old.pass = r.ReadUInt64(); if (tv != Terms.Version) { Raw(from, T.Deny, w => w.Write("Antes tienes que aceptar los términos.")); return; } if (Owner.Banned(old.pass)) { Raw(from, T.Deny, w => w.Write("Estás baneado de las salas de " + Name + ".")); return; } peers[id] = old; NewVoice(old);
                Hi(old); SendNames(); G.Joined(old); Menu.I.Refresh(); return;
            }
            if (sock != null && !On && from.Equals(target))
            {
                if (t == T.Welcome) { me = r.ReadByte(); code = Code(r.ReadString()); string nm = Fix(r.ReadString()); joined = true; status = ""; var h = peers[0] = new Peer { id = 0, name = nm, at = target, seen = now }; NewVoice(h); Menu.I.Refresh(); } else if (t == T.Deny) { string y = Short(r); Leave(); status = y; }
                return;
            }
            var p = At(from); if (p == null) return; p.seen = now;
            switch (t)
            {
                case T.Bye: if (host) Drop(p); else Lost("El anfitrión cerró la sala."); break;
                case T.Deny: if (!host) Lost(Short(r)); break;
                case T.Ack: { uint n = r.ReadUInt32(); p.mail.RemoveAll(m => m.n == n); break; }
                case T.Mail:
                {
                    uint n = r.ReadUInt32(); Raw(from, T.Ack, w => w.Write(n)); if (n <= p.got || n > p.got + 1000 || p.early.ContainsKey(n)) break; p.early[n] = raw;
                    while (p.early.TryGetValue(p.got + 1, out var d)) { p.early.Remove(++p.got); try { using var q = new BinaryReader(new MemoryStream(d, 7, d.Length - 7)); if (host) Asked(p, (K)q.ReadByte(), q); else Told((K)q.ReadByte(), q); } catch (Exception e) when (Broken(e)) { } if (!On) return; }
                    break;
                }
                case T.State:
                {
                    uint k = r.ReadUInt32(); if (ticks.TryGetValue(p.id, out uint last) && k <= last && k + 300 > last) break; ticks[p.id] = k; int n = r.ReadByte();
                    for (int i = 0; i < n; i++)
                    {
                        int id = r.ReadByte(); var at = V(r); var v = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 100f; float y = r.ReadInt16() / 100f, pt = r.ReadInt16() / 100f; int fl = r.ReadByte(), sl = r.ReadByte(), hp = r.ReadByte(); bool dk = (sl & 4) != 0; sl &= 3;
                        var f = G.ById(id); if (!f || !f.remote || host && f.owner != p.id) continue; f.Take(at, v, y, pt, fl, sl); f.darkT = dk ? .4f : 0; if (!host && f.alive && hp > 0) f.hp = hp;
                    }
                    break;
                }
                case T.Shot: { int id = r.ReadByte(), sl = r.ReadByte() & 3; var f = G.ById(id); if (!f || !f.remote || !f.alive || host && f.owner != p.id) break; if (host) foreach (var q in peers.Values) if (q != p) Raw(sock, q.at, raw); f.arms.Fake(sl); break; }
                case T.Voice:
                {
                    int id = r.ReadByte(); if (host) { if (id != p.id) break; foreach (var q in peers.Values) if (q != p) Raw(sock, q.at, raw); }
                    if (id != me && peers.TryGetValue(id, out var o) && o.voice && !o.muted) { uint k = r.ReadUInt32(); o.voice.Take(k, r); } break;
                }
            }
        }
        static void NewVoice(Peer p) { var o = new GameObject("voz de " + p.name); UnityEngine.Object.DontDestroyOnLoad(o); p.voice = o.AddComponent<VoiceOut>(); }
        public static void SendVoice(uint n, byte[] d) { if (!On) return; var k = Pack(T.Voice, w => { w.Write((byte)me); w.Write(n); w.Write(d); }); foreach (var q in peers.Values) if (q.at != null) Raw(sock, q.at, k); }
        public static void SendShot(Fighter f, int slot)
        {
            if (!On || f.remote || f.plain) return; if (slot == 3 && f.arms.D.kind == Kind.Heal) { void X(BinaryWriter w) => w.Write((byte)f.id); if (host) TellAll(K.Heal, X); else Ask(K.Heal, X); return; }
            var k = Pack(T.Shot, w => { w.Write((byte)f.id); w.Write((byte)slot); }); foreach (var q in peers.Values) if (q.at != null) Raw(sock, q.at, k);
        }

        // ---------- fichas ----------
        static void WriteLook(BinaryWriter w) { w.Write(Cfg.SuitSkin); w.Write(Cfg.Face); for (int s = 0; s < 4; s++) w.Write((byte)Cfg.Loadout(s)); w.Write((byte)Mathf.Clamp(Cfg.KillerLook, 0, 255)); }
        static void ReadLook(BinaryReader r, Peer p) { p.skin = Skins.Clean(r.ReadInt32()); p.face = Cara.Clean(r.ReadInt32()); for (int s = 0; s < 4; s++) p.load[s] = Mathf.Clamp(r.ReadByte(), 0, Weapons.BySlot[s].Count - 1); p.killer = r.ReadByte(); }
        /// Avisa de que cambié de armas o de traje.
        public static void SendLook() => Ask(K.Look, WriteLook);
        static void WriteMember(BinaryWriter w, Fighter f) { var m = f.member; w.Write((byte)f.id); w.Write((byte)m.owner); w.Write((byte)f.team); w.Write((byte)m.suit); w.Write(f.suitSkin); w.Write(f.face); w.Write((sbyte)m.persona); w.Write((byte)m.look); w.Write(m.boss); w.Write(f.nick); foreach (int k in f.loadout) w.Write((byte)k); W(w, f.transform.position); w.Write(f.yaw); }
        static Member ReadMember(BinaryReader r, out Vector3 p, out float yaw)
        {
            var m = new Member { id = r.ReadByte(), owner = r.ReadByte(), team = r.ReadByte(), suit = r.ReadByte(), skin = Skins.Clean(r.ReadInt32()), face = Cara.Clean(r.ReadInt32()), persona = Mathf.Clamp(r.ReadSByte(), -1, 4), look = r.ReadByte(), boss = r.ReadBoolean(), nick = Fix(r.ReadString()) }; for (int s = 0; s < 4; s++) m.load[s] = r.ReadByte(); p = V(r); yaw = F(r); return m;
        }
        public static void SendCast(int to)
        {
            if (!host) return; Action<BinaryWriter> f = w => { w.Write((byte)Arena.I.index); w.Write((byte)G.mode); w.Write(G.InLobby); w.Write((byte)G.fighters.Count); foreach (var q in G.fighters) WriteMember(w, q); }; if (to < 0) TellAll(K.Cast, f); else Tell(to, K.Cast, f);
        }
        public static void SendAdd(Fighter q, int except) => TellAll(K.Add, w => WriteMember(w, q), except);
        public static void SendGift(int id, int n) { if (host) Tell(id, K.Gift, w => w.Write((short)n)); }
        static void SendNames() => TellAll(K.Names, w => { w.Write((byte)peers.Count); foreach (var q in peers.Values) { w.Write((byte)q.id); w.Write(q.name); } });
        public static void SendPlace(Fighter f, int to = -1) { if (!host) return; void X(BinaryWriter w) { w.Write((byte)f.id); W(w, f.transform.position); w.Write(f.yaw); w.Write(f.shield); foreach (int k in f.loadout) w.Write((byte)k); } if (to < 0) TellAll(K.Place, X); else Tell(to, K.Place, X); }
        public static void SendLoot(Fighter f, int kind, int s, int i) { if (host) TellAll(K.Loot, w => { w.Write((byte)f.id); w.Write((byte)kind); w.Write((byte)s); w.Write((byte)i); }, f.owner == 0 ? -1 : kind == 1 ? f.owner : -1); }
        public static void SendPhase(Game.State s, int win, int to = -1) { if (!host) return; void X(BinaryWriter w) { w.Write((byte)s); w.Write((sbyte)win); w.Write((byte)G.round); w.Write((byte)G.score[0]); w.Write((byte)G.score[1]); } if (to < 0) TellAll(K.Phase, X); else Tell(to, K.Phase, X); }
        public static void SendSay(Fighter f, string t, int clip, int except = -1) { if (host) TellAll(K.Say, w => { w.Write((byte)f.id); w.Write(t); w.Write((short)clip); }, except); }
        public static void SendBooths(List<Lobby.Booth> l) => TellAll(K.Booths, w => { w.Write((byte)l.Count); foreach (var b in l) w.Write(b.text); });
        static void WriteHit(BinaryWriter w, Fighter t, Fighter from, float dm, Vector3 at, bool head, string weapon, Vector3 push) { w.Write((byte)t.id); w.Write((byte)from.id); w.Write(dm); W(w, at); w.Write(head); w.Write(weapon); W(w, push); }
        public static void SendHit(Fighter t, Fighter from, float dm, Vector3 at, bool head, string weapon, Vector3 push) => Ask(K.Hit, w => WriteHit(w, t, from, dm, at, head, weapon, push));
        public static void SendHurt(Fighter t, Fighter from, float dm, Vector3 at, bool head, string weapon, Vector3 push) { if (host) TellAll(K.Hurt, w => { WriteHit(w, t, from, dm, at, head, weapon, push); w.Write(t.hp); }); }

        // ---------- heridas, curas y hacha ----------
        public static void SendBody(Fighter f, Vector3 dir) { if (host) TellAll(K.Body, w => { w.Write((byte)f.id); w.Write((byte)f.lost); w.Write(f.wounded); w.Write(f.bleed); w.Write(f.hp); W(w, dir); w.Write(f.Marks); }); }
        public static void SendCare(Fighter f, int k, bool done) { void X(BinaryWriter w) { w.Write((byte)f.id); w.Write((byte)k); w.Write(done); } if (host) TellAll(K.Care, X); else Ask(K.Care, X); }
        public static void SendAxe(Fighter owner, ThrownAxe.St s, Fighter prey, Vector3 p, Vector3 n) { if (!On || owner.remote) return; void X(BinaryWriter w) { w.Write((byte)owner.id); w.Write((byte)s); w.Write((byte)(prey ? prey.id : 255)); W(w, p); W(w, n); } if (host) TellAll(K.Axe, X); else Ask(K.Axe, X); }
        public static void SendChain(Fighter owner, Hook.St s, Fighter prey, Vector3 p) { if (!On || owner.remote) return; void X(BinaryWriter w) { w.Write((byte)owner.id); w.Write((byte)s); w.Write((byte)(prey ? prey.id : 255)); W(w, p); } if (host) TellAll(K.Chain, X); else Ask(K.Chain, X); }
        static void TakeChain(BinaryReader r, Peer p)
        {
            int id = r.ReadByte(), s = Mathf.Clamp(r.ReadByte(), 2, 3), pr = r.ReadByte(); Vector3 at = V(r); var f = G.ById(id); var prey = G.ById(pr); if (!f || !f.alive || f.Role != 1 || !f.remote || p != null && (f.owner != p.id || f.bot)) return; if (prey && (prey.team == f.team || p != null && (prey.transform.position - f.transform.position).magnitude > Hook.Range + 6)) prey = null; if (s == 2 && !prey) s = 3;
            if (p != null) TellAll(K.Chain, w => { w.Write((byte)id); w.Write((byte)s); w.Write((byte)(prey ? prey.id : 255)); W(w, at); }, p.id); Hook.Order(f, (Hook.St)s, prey, at);
        }
        static void TakeAxe(BinaryReader r, Peer p)
        {
            int id = r.ReadByte(), s = Mathf.Clamp(r.ReadByte(), 1, 3), pr = r.ReadByte(); Vector3 at = V(r), n = V(r); var f = G.ById(id); var prey = G.ById(pr); if (!f || !f.alive || f.Role != 1 || !f.remote || p != null && f.owner != p.id) return; if (prey && (prey.team == f.team || (at - prey.transform.position).sqrMagnitude > 25)) prey = null;
            if (p != null) TellAll(K.Axe, w => { w.Write((byte)id); w.Write((byte)s); w.Write((byte)(prey ? prey.id : 255)); W(w, at); W(w, n); }, p.id); ThrownAxe.Order(f, (ThrownAxe.St)s, prey, at, n);
        }

        // ---------- lo que pide un invitado; lo comprueba y ejecuta el anfitrion ----------
        static void Asked(Peer p, K k, BinaryReader r)
        {
            switch (k)
            {
                case K.Look: ReadLook(r, p); { var f = G.OfPeer(p.id); if (f && f.alive && (G.state == Game.State.Countdown || G.Zone && G.state == Game.State.Fight && Arena.I.Safe(f.transform.position))) { f.loadout = (int[])p.load.Clone(); f.arms.Equip(f.loadout); SendPlace(f); } if (f && G.InLobby && (f.suitSkin != p.skin || f.face != p.face)) { TellAll(K.Drop, w => w.Write((byte)f.id)); f.member.skin = p.skin; f.member.face = p.face; G.Reskin(f); var n = G.OfPeer(p.id); SendAdd(n, -1); } } break;
                case K.Say: { var f = G.OfPeer(p.id); string t = Banter.Clean(r.ReadString()); if (f && t != "" && Time.unscaledTime > f.chatT) { f.chatT = Time.unscaledTime + .4f; Banter.Speak(f, t, -1); SendSay(f, t, -1, p.id); Banter.Heard(f, t); } break; }
                case K.Fall: { var f = G.ById(r.ReadByte()); if (f && f.owner == p.id && !f.bot && G.state == Game.State.Fight) G.Fall(f); break; }
                case K.Grip: { int ac = r.ReadByte(); var a = G.ById(r.ReadByte()); Agarre.Asked(p, ac, a, G.ById(r.ReadByte())); break; }
                case K.Glass: { int g = r.ReadByte(); if (g < Vidrio.All.Count && !Vidrio.All[g].broken) { Vidrio.All[g].Break(Vidrio.All[g].transform.position + Vector3.up, Vector3.zero, false); TellAll(K.Glass, w => w.Write((byte)g)); } break; }
                case K.Loot: { var f = G.OfPeer(p.id); int kd = Mathf.Min(1, (int)r.ReadByte()), s = Mathf.Min(2, (int)r.ReadByte()), i = r.ReadByte(); if (!f || !f.alive || !G.Zone || Time.time < p.lootT || kd == 0 && i >= Weapons.Open(s)) break; p.lootT = Time.time + 3; Zona.Give(f, kd, s, i); SendLoot(f, kd, s, i); break; }
                case K.Axe: TakeAxe(r, p); break;
                case K.Chain: TakeChain(r, p); break;
                case K.Care:
                {
                    var f = G.ById(r.ReadByte()); int c = Mathf.Min(2, (int)r.ReadByte()); bool done = r.ReadBoolean(); if (!f || f.owner != p.id || f.bot || !f.alive) break;
                    if (done) { bool ok = c > 0 && c == p.careK && Time.time - p.careAt > Fighter.CareLen(c) * .75f && !f.stuckAxe && (c == 1 ? f.bands : f.shots) > 0; p.careK = 0; if (ok) { if (c == 1) f.bands--; else f.shots--; f.Cure(c); } break; }
                    if (c > 0) { p.careK = c; p.careAt = Time.time; } f.SetCare(c); TellAll(K.Care, w => { w.Write((byte)f.id); w.Write((byte)c); w.Write(false); }, p.id); break;
                }
                case K.Heal: { var f = G.ById(r.ReadByte()); if (f && f.owner == p.id && !f.bot && f.alive) { TellAll(K.Heal, w => w.Write((byte)f.id), p.id); f.arms.Fake(3); } break; }
                case K.Hit:
                {
                    var t = G.ById(r.ReadByte()); var from = G.ById(r.ReadByte()); float dm = Mathf.Clamp(F(r), 0, 320); var at = V(r); bool head = r.ReadBoolean(); string wn = r.ReadString(); var push = Vector3.ClampMagnitude(V(r), 34);
                    if (!t || !from || from.owner != p.id || from.bot || Weapons.ByName(wn) == null || !t.alive || t.shield > 0 || t.Finishing || from.heldBy || Arena.I.IsZone && (Arena.I.Safe(t.transform.position) || Arena.I.Safe(from.transform.position)) || G.state != Game.State.Fight || t != from && t.team == from.team || (at - t.transform.position).sqrMagnitude > 25) break; t.Apply(dm, from, at, head, wn, push); break;
                }
            }
        }
        // ---------- lo que ordena el anfitrion ----------
        static void Told(K k, BinaryReader r)
        {
            switch (k)
            {
                case K.Cast:
                {
                    int map = Mathf.Min(r.ReadByte(), Arena.Zone), mode = Mathf.Min(5, (int)r.ReadByte()); bool lobby = r.ReadBoolean(); int n = r.ReadByte(); var l = new List<Member>(); var pos = new List<(Vector3, float)>(); for (int i = 0; i < n; i++) { l.Add(ReadMember(r, out var p, out float y)); pos.Add((p, y)); }
                    G.Build(l, map, mode); if (lobby) { for (int i = 0; i < l.Count; i++) G.ById(l[i].id).Revive(pos[i].Item1, pos[i].Item2); G.OpenLobby(); } else G.state = Game.State.Countdown; G.Pause(false); break;
                }
                case K.Add: { var m = ReadMember(r, out var p, out float y); if (G.ById(m.id)) break; G.Add(m).Revive(p, y); break; }
                case K.Gift: Shop.Gift(r.ReadInt16()); break;
                case K.Hunt: Voltaje.Hunt.I.Read(r); break;
                case K.Grip: { var a = G.ById(r.ReadByte()); var b = G.ById(r.ReadByte()); int ac = r.ReadByte(); Agarre.Apply(a, b, ac, r.ReadByte()); break; }
                case K.Glass: { int g = r.ReadByte(); if (g < Vidrio.All.Count) Vidrio.All[g].Break(Vidrio.All[g].transform.position + Vector3.up, Vector3.zero, false); break; }
                case K.Loot: { var f = G.ById(r.ReadByte()); int kd = r.ReadByte(), s = r.ReadByte(), i = r.ReadByte(); Zona.Give(f, kd, s, i); break; }
                case K.Axe: TakeAxe(r, null); break;
                case K.Chain: TakeChain(r, null); break;
                case K.Care: { var f = G.ById(r.ReadByte()); int c = Mathf.Min(2, (int)r.ReadByte()); r.ReadBoolean(); if (f && f.remote && f.alive) f.SetCare(c); break; }
                case K.Body: { var f = G.ById(r.ReadByte()); int l = r.ReadByte() & 15; bool wd = r.ReadBoolean(); float b = F(r), h = F(r); var dir = V(r); int mk = r.ReadInt32(); if (f && f.alive) { bool wr = f.wraps != mk >> 14; f.SetBody(l, wd, b, h, dir, mk & 0x1FFFFFF); if (wr) f.Restump(); } break; }
                case K.Drop: G.Remove(G.ById(r.ReadByte())); break;
                case K.Place: { var f = G.ById(r.ReadByte()); var p = V(r); float y = F(r), sh = F(r); if (!f) break; for (int s = 0; s < 4; s++) f.loadout[s] = Mathf.Clamp(r.ReadByte(), 0, Weapons.BySlot[s].Count - 1); f.Revive(p, y); f.shield = sh; break; }
                case K.Phase: { var s = (Game.State)Mathf.Clamp(r.ReadByte(), 1, 4); int win = r.ReadSByte(); G.round = r.ReadByte(); G.score[0] = r.ReadByte(); G.score[1] = r.ReadByte(); G.SetPhase(s, win); break; }
                case K.Hurt: { var t = G.ById(r.ReadByte()); var from = G.ById(r.ReadByte()); float dm = F(r); var at = V(r); bool head = r.ReadBoolean(); string wn = r.ReadString(); var push = V(r); float hp = F(r); if (t && from && t.alive) t.Apply(dm, from, at, head, wn, push, hp); break; }
                case K.Fall: { var f = G.ById(r.ReadByte()); var by = G.ById(r.ReadByte()); if (f && f.alive) f.Die(by ? by : f, f.transform.position.y > Arena.I.floor + 3 ? "Desangrado" : "Caída", false, Vector3.zero); break; }
                case K.Heal: { var f = G.ById(r.ReadByte()); if (f && f.remote && f.alive) f.arms.Fake(3); break; }
                case K.Say: { var f = G.ById(r.ReadByte()); string t = Banter.Clean(r.ReadString()); int c = r.ReadInt16(); if (f) Banter.Speak(f, t, c); break; }
                case K.Booths: { int n = r.ReadByte(); for (int i = 0; i < n; i++) { string t = Short(r); if (i < Lobby.I.booths.Count) Lobby.I.booths[i].text = t; } break; }
                case K.Names:
                {
                    var here = new HashSet<int> { 0 }; int n = r.ReadByte(); for (int i = 0; i < n; i++) { int id = r.ReadByte(); string nm = Fix(r.ReadString()); if (id == me || id >= MaxPlayers) continue; here.Add(id); if (!peers.TryGetValue(id, out var q)) { peers[id] = q = new Peer { id = id, name = nm }; NewVoice(q); } q.name = nm; }
                    foreach (var q in new List<Peer>(peers.Values)) if (!here.Contains(q.id)) { q.Free(); peers.Remove(q.id); } Menu.I.Refresh(); break;
                }
            }
        }
        static string Short(BinaryReader r) => Banter.Clean(r.ReadString());

        // ---------- salas de la red ----------
        public static void Search(bool on)
        {
            float now = Time.unscaledTime; on |= want != null; if (!on || On || Joining) { if (finder != null) { finder.Dispose(); finder = null; } rooms.Clear(); return; }
            if (finder == null) try { finder = Open(0); findT = 0; } catch (SocketException) { return; }
            rooms.RemoveAll(q => now - q.seen > 4); if (now > findT) { findT = now + (want != null ? .35f : 1.2f); Raw(finder, new IPEndPoint(loopback ? IPAddress.Loopback : IPAddress.Broadcast, port), Pack(T.Find, null)); }
        }
    }
}
