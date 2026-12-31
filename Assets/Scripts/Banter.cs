using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Voltaje
{
    /// Caracter de los bots: que dicen, cuando y con que voz. Todo funciona sin Internet.
    public static class Banter
    {
        public static readonly string[] Names = { "Niño rata", "Tranquilo", "Presumido", "Profesional", "Callado" };
        const string Codes = "rtpsc";
        static readonly float[] Pitch = { 1, 1, 1, 1, 1 }, Talk = { 1, .5f, .85f, .45f, .12f };
        class Line { public int id; public string text; }
        static Dictionary<string, List<Line>> lines; static readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>(); static readonly Dictionary<string, int> lastUsed = new Dictionary<string, int>();
        class Wait { public Fighter f; public string ev; public float at; public bool force; }
        static readonly List<Wait> queue = new List<Wait>(); static float busy;
        public static int Spoken; public static string LastText = ""; public static Fighter LastWho;

        public static bool Voices { get => PlayerPrefs.GetInt("vocesbots", 1) == 1; set { PlayerPrefs.SetInt("vocesbots", value ? 1 : 0); if (!value) Quiet(); } }
        public static bool Chat { get => PlayerPrefs.GetInt("textobots", 1) == 1; set => PlayerPrefs.SetInt("textobots", value ? 1 : 0); }
        public static int Roll() { float r = Random.value; return r < .34f ? 0 : r < .52f ? 1 : r < .74f ? 2 : r < .92f ? 3 : 4; }

        static void Load()
        {
            if (lines != null) return; lines = new Dictionary<string, List<Line>>(); int n = 0;
            foreach (var raw in Resources.Load<TextAsset>("voces").text.Split('\n'))
            {
                var p = raw.Trim().Split('|'); if (p.Length != 3) continue; string k = p[0] + p[1]; if (!lines.TryGetValue(k, out var l)) lines[k] = l = new List<Line>(); l.Add(new Line { id = n++, text = p[2] });
            }
        }
        public static int Count { get { Load(); int n = 0; foreach (var l in lines.Values) n += l.Count; return n; } }
        public static AudioClip Clip(int id) { if (!clips.TryGetValue(id, out var c)) clips[id] = c = Resources.Load<AudioClip>("Voz/v" + id); return c; }

        /// Algo ha pasado: quizá el bot lo comente.
        public static void Event(Fighter f, string ev, float chance, bool force = false)
        {
            if (!f || !f.bot || Net.Client || !Chat || Random.value > chance * (force ? 1 : Talk[f.persona])) return;
            queue.Add(new Wait { f = f, ev = ev, at = Time.unscaledTime + (force ? Random.Range(.5f, 1.1f) : Random.Range(.25f, .9f)), force = force });
        }

        public static void Tick()
        {
            float now = Time.unscaledTime;
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                var q = queue[i]; if (now < q.at) continue; if (q.force && now < busy) continue; // las respuestas esperan su turno
                queue.RemoveAt(i); if (!q.f || (!q.force && now < busy)) continue; Say(q.f, q.ev);
            }
        }

        static void Say(Fighter f, string ev)
        {
            Load(); if (!lines.TryGetValue(ev + "|".Trim('|') + Codes[f.persona], out var l) && !lines.TryGetValue(ev + "t", out l)) return;
            string k = f.nick + ev; int n = Random.Range(0, l.Count); if (l.Count > 1 && lastUsed.TryGetValue(k, out int o) && o == n) n = (n + 1) % l.Count; lastUsed[k] = n;
            Speak(f, l[n].text, l[n].id); Net.SendSay(f, l[n].text, l[n].id);
        }

        /// Texto sobre la cabeza, en el chat y, si es un bot, con voz.
        public static void Speak(Fighter f, string text, int clip)
        {
            if (!f) return; if (f.bot && !Chat) return; LastText = text; LastWho = f; Spoken++; busy = Time.unscaledTime + 1.6f + text.Length * .035f;
            f.said = text; f.saidT = Time.unscaledTime + 2.6f + text.Length * .05f; Hud.I.Log(f.nick, text, f.Tint);
            if (!f.bot || !Voices) return;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (clip < 0 && Brain.I && Brain.I.Say(f, text)) return;
#endif
            if (clip < 0) return; var c = Clip(clip); if (!c) return;
            f.Mouth.Stop(); f.Mouth.clip = c; f.Mouth.pitch = Pitch[Mathf.Max(0, f.persona)] * (1 + ((f.nick.GetHashCode() & 255) / 255f - .5f) * .12f); f.Mouth.Play(); busy = Time.unscaledTime + c.length / f.Mouth.pitch + .35f;
        }
        public static void Quiet() { foreach (var f in Game.I.fighters) if (f && f.bot) f.Mouth.Stop(); }
        public static void Hush() { queue.Clear(); busy = 0; }

        public static void Death(Fighter dead, Fighter by)
        {
            if (by != dead && by.bot) Event(by, "mata", dead.isPlayer || !dead.bot ? .8f : .3f);
            if (!dead.bot) return; dead.anger++; Event(dead, by == dead ? "caida" : dead.anger >= 3 && dead.persona == 0 ? "furia" : "muere", by.bot ? .4f : .95f);
        }

        // ---------- Entender al jugador ----------
        static string Plain(string s) { var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant()) { int i = "áéíóúüñ¡!¿?.,".IndexOf(c); if (i < 0) b.Append(c); else if (i < 7) b.Append("aeiouun"[i]); } return " " + b + " "; }
        static readonly (string ev, string[] keys)[] Intents =
        {
            ("cubre", new[] { "cubre", "cubran", "protege", "defiende" }), ("ataca", new[] { "ataca", "ataquen", "dispara", "vamos", "avanza", "matalo", "a por el" }), ("ven", new[] { "ven ", "ven aqui", "vengan", "sigueme", "siganme", "conmigo", "acompana" }), ("quieto", new[] { "quieto", "quedate", "espera", "para ", "alto" }),
            ("perdon", new[] { "perdon", "lo siento", "disculpa", "calmate", "tranquilo" }), ("revancha", new[] { "revancha", "otra vez", "1v1", "uno contra uno", "te reto", "pelea" }), ("lag", new[] { "lag", "hack", "trampa", "ping" }),
            ("halago", new[] { "buen tiro", "bien hecho", "buena", "crack", "gracias", "eres bueno", "gg", "genial", "que pro" }), ("insulto", new[] { "manco", "malo", "malisimo", "paquete", "noob", "nub", "tonto", "inutil", "rata", "lloron", "facil", "calla", "llora", "pendej", "bobo", "basura", "ez " }),
            ("nombre", new[] { "como te llamas", "quien eres", "tu nombre", "eres un bot", "eres bot" }), ("ayuda", new[] { "ayuda", "como se juega", "que hago", "consejo" }), ("hola", new[] { "hola", "buenas", "que tal", "como estas", "que onda", "hey" })
        };
        public static string Intent(string text) { string s = Plain(text); foreach (var i in Intents) foreach (var k in i.keys) if (s.Contains(k)) return i.ev; return "nada"; }

        /// El jugador ha dicho algo, escrito o de viva voz.
        public static void Heard(Fighter who, string text)
        {
            if (!who || Net.Client) return; string ev = Intent(text), s = Plain(text); Fighter best = null; float bd = 1e9f; bool order = ev == "cubre" || ev == "ataca" || ev == "ven" || ev == "quieto", lobby = Game.I.InLobby;
            foreach (var f in Game.I.fighters)
            {
                if (!f.bot || f == who) continue; bool named = s.Contains(Plain(f.nick).Trim()), ally = f.team == who.team; float d = (f.transform.position - who.transform.position).magnitude;
                if (order && ally && f.brain != null && (!lobby || named || d < 9)) f.brain.Order(ev, who);
                d += named ? -1000 : 0; d += order && !ally ? 300 : 0; d += f.persona == 4 ? 40 : 0; if (d < bd) { bd = d; best = f; }
            }
            if (!best) return; if (ev == "insulto") best.anger++;
            if ((s.Contains("amig") || s.Contains("agregame") || s.Contains("te agrego")) && best.bot && Amigos.Add(best)) Hud.I.Log("", best.nick + " ahora está en tus AMIGOS", Pal.Lime);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (Brain.I && Brain.I.Ready && !(order && best.team == who.team))
            {
                var keep = Brain.I.Partner; bool called = false; foreach (var f in Game.I.fighters) called |= f.bot && s.Contains(Plain(f.nick).Trim());
                var to = !called && keep ? keep : best; Brain.I.Reply(to, text, () => Event(to, ev, 1, true)); return;
            }
#endif
            Event(best, order && best.team != who.team ? "niega" : ev, 1, true);
        }

        /// Lo que dice el propio jugador.
        public static void Player(string text)
        {
            var me = Game.I.player; text = Clean(text); if (!me || text == "") return; Speak(me, text, -1);
            if (Net.Client) Net.Ask(Net.K.Say, w => w.Write(text)); else { Net.SendSay(me, text, -1); Heard(me, text); }
        }
        public static string Clean(string s) { s = (s ?? "").Replace("<", "").Replace(">", "").Replace("\n", " ").Trim(); return s.Length > 90 ? s.Substring(0, 90) : s; }
    }

    /// Oido del juego: en Windows reconoce ordenes habladas en español sin enviar nada fuera del equipo.
    public class Ears : MonoBehaviour
    {
        public static Ears I; public static string status = ""; public static bool On;
        public static readonly string[] Phrases = { "cúbreme", "protégeme", "ataca", "vamos", "avanza", "ven aquí", "sígueme", "quieto", "quédate ahí", "espera", "hola", "qué tal", "manco", "eres malo", "qué malo eres", "llorón", "paquete", "cállate", "buen tiro", "bien hecho", "gracias", "perdón", "cálmate", "revancha", "otra vez", "tienes lag", "cómo te llamas", "quién eres", "ayuda", "un consejo" };
        void Awake() => I = this;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        void Start() { Brain.Boot(gameObject); if (PlayerPrefs.GetInt("micro", 0) == 1 && !Voice.on) Toggle(); }
        static bool AiEar => !Net.On && Brain.I && Brain.I.Hearing;
        void Update() { if (Brain.I && Brain.I.Listening && Net.On) Brain.I.Listen(false); }
#endif
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        UnityEngine.Windows.Speech.KeywordRecognizer rec;
        public void Set(bool on)
        {
            if (!on) { if (rec != null) { rec.Stop(); rec.Dispose(); rec = null; } On = false; status = ""; return; }
            if (On) return;
            try
            {
                if (!UnityEngine.Windows.Speech.PhraseRecognitionSystem.isSupported) { status = "Este Windows no reconoce la voz: usa el chat escrito."; return; }
                rec = new UnityEngine.Windows.Speech.KeywordRecognizer(Phrases, UnityEngine.Windows.Speech.ConfidenceLevel.Low); rec.OnPhraseRecognized += a => { if (Game.I.InMatch) Banter.Player(char.ToUpper(a.text[0]) + a.text.Substring(1)); }; rec.Start(); On = rec.IsRunning; status = On ? "" : "No se pudo activar el reconocimiento de voz: usa el chat escrito.";
            }
            catch (System.Exception e) { rec = null; On = false; status = "No se pudo activar el reconocimiento de voz: usa el chat escrito."; Debug.LogWarning(e.Message); }
        }
        void OnDestroy() => Set(false);
#else
        public void Set(bool on) { On = false; status = on ? "En el móvil los bots te entienden por el chat." : ""; }
#endif
        /// Tecla M: abre el microfono para la sala y para los bots.
        public static void Toggle()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (Brain.I && Brain.I.Listening) { Brain.I.Listen(false); PlayerPrefs.SetInt("micro", 0); Hud.I.Log("", "Micrófono apagado"); return; }
#endif
            if (Voice.on || On) { Voice.Close(); I.Set(false); PlayerPrefs.SetInt("micro", 0); Hud.I.Log("", "Micrófono apagado"); return; }
            PlayerPrefs.SetInt("micro", 1);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (AiEar) { Brain.I.Listen(true); Hud.I.Log("", "Micrófono prendido: habla normal y los bots te contestan"); return; }
#endif
            I.Set(true); if (Net.On) Voice.Toggle();
            Hud.I.Log("", Voice.on ? "Micrófono abierto: te oyen en la sala" + (On ? " y los bots también" : "") : On ? "Los bots te escuchan: di «cúbreme», «ataca», «ven aquí»…" : Voice.error != "" ? Voice.error : status);
        }
    }

    public static class Phone
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject hold;
#endif
        public static void Init()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using var c = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var a = c.GetStatic<AndroidJavaObject>("currentActivity"); using var x = a.Call<AndroidJavaObject>("getApplicationContext"); using var w = x.Call<AndroidJavaObject>("getSystemService", "wifi"); hold = w.Call<AndroidJavaObject>("createMulticastLock", "voltaje"); hold.Call("acquire"); } catch (System.Exception e) { Debug.LogWarning("Sin aviso de salas por wifi: " + e.Message); }
#endif
        }
        /// Verdadero si ya se puede usar el microfono; si no, pide el permiso.
        public static bool Mic()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) return true; UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone); return false;
#else
            return true;
#endif
        }
    }
}
