#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Voltaje
{
    /// IA en el propio PC (carpeta IA junto al juego): conversa (llama.cpp), escucha (whisper.cpp) y habla (Piper). Nada sale del equipo.
    public class Brain : MonoBehaviour
    {
        public static Brain I;
        public bool Ready { get; private set; }
        public bool Hearing => ear > 0 && earUp;
        public static string Last = "";
        string root, key, voiceModel; int port, ear; volatile bool earUp; Process llm, stt, tts; IntPtr job;
        readonly ConcurrentQueue<Action> main = new ConcurrentQueue<Action>();
        readonly Dictionary<Fighter, List<string>> past = new Dictionary<Fighter, List<string>>();
        readonly BlockingCollection<(Fighter f, string text)> speech = new BlockingCollection<(Fighter, string)>();
        Fighter partner; float partnerUntil; string lang = "es";

        public static void Boot(GameObject host)
        {
            var a = Environment.GetCommandLineArgs(); int k = Array.IndexOf(a, "-ia");
            if (k < 0 && Array.IndexOf(a, "-autotest") >= 0) return;
            string dir = k >= 0 && k + 1 < a.Length ? a[k + 1] : Path.GetFullPath(Path.Combine(Application.dataPath, "..", "IA"));
            if (!File.Exists(Path.Combine(dir, "llama", "llama-server.exe"))) return;
            I = host.AddComponent<Brain>(); I.Begin(dir);
        }

        static int FreePort() { var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); l.Start(); int p = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); return p; }

        void Begin(string dir)
        {
            root = dir; key = Guid.NewGuid().ToString("N"); job = Job.Make();
            string models = Path.Combine(root, "modelos"); var g = Directory.GetFiles(models, "*.gguf"); if (g.Length == 0) return;
            port = FreePort(); int layers = SystemInfo.graphicsMemorySize >= 5800 ? 99 : 0;
            llm = Run(Path.Combine(root, "llama", "llama-server.exe"), $"-m \"{g[0]}\" --host 127.0.0.1 --port {port} --api-key {key} -ngl {layers} -c 4096 --parallel 1 --jinja", false);
            var w = Directory.GetFiles(models, "ggml-*.bin"); string se = Path.Combine(root, "oido", "whisper-server.exe");
            if (w.Length > 0 && File.Exists(se)) { ear = FreePort(); stt = Run(se, $"-m \"{w[0]}\" --host 127.0.0.1 --port {ear} -l {lang} -t 4", false); }
            string pi = Path.Combine(root, "voz", "piper", "piper.exe"); voiceModel = Path.Combine(root, "voz", "voz.onnx");
            if (File.Exists(pi) && File.Exists(voiceModel)) { tts = Run(pi, $"--model \"{voiceModel}\" --json-input", true); new Thread(Mouths) { IsBackground = true }.Start(); }
            new Thread(Warm) { IsBackground = true }.Start();
        }

        Process Run(string exe, string args, bool pipes)
        {
            try
            {
                var i = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(exe), RedirectStandardInput = pipes, RedirectStandardOutput = pipes };
                var p = Process.Start(i); Job.Add(job, p); try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                return p;
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("IA: " + e.Message); return null; }
        }

        void Warm()
        {
            for (int i = 0; i < 180 && llm != null && !llm.HasExited; i++)
            {
                Thread.Sleep(1000);
                try { Ask(new[] { ("user", "hola") }, 4); Ready = true; break; } catch { }
            }
            for (int i = 0; ear > 0 && i < 120; i++)
            {
                try { using var c = new System.Net.Sockets.TcpClient("127.0.0.1", ear); earUp = true; break; } catch { Thread.Sleep(1000); }
            }
        }

        static string Esc(string s)
        {
            var b = new StringBuilder("\"");
            foreach (char c in s) if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < ' ') b.Append(' '); else b.Append(c);
            return b.Append('"').ToString();
        }

        [Serializable] class Msg { public string content; }
        [Serializable] class Choice { public Msg message; }
        [Serializable] class Answer { public Choice[] choices; }
        [Serializable] class Text { public string text; }

        string Post(string url, string type, byte[] body)
        {
            var r = (HttpWebRequest)WebRequest.Create(url); r.Method = "POST"; r.ContentType = type; r.Timeout = 30000; r.Proxy = null; r.Headers["Authorization"] = "Bearer " + key;
            using (var s = r.GetRequestStream()) s.Write(body, 0, body.Length);
            using var res = r.GetResponse(); using var rd = new StreamReader(res.GetResponseStream(), Encoding.UTF8); return rd.ReadToEnd();
        }

        string Ask(IList<(string role, string text)> msgs, int tokens)
        {
            var b = new StringBuilder("{\"messages\":[");
            for (int i = 0; i < msgs.Count; i++) b.Append(i > 0 ? "," : "").Append("{\"role\":\"").Append(msgs[i].role).Append("\",\"content\":").Append(Esc(msgs[i].text)).Append('}');
            b.Append("],\"max_tokens\":").Append(tokens).Append(",\"temperature\":0.8,\"repeat_penalty\":1.1,\"stop\":[\"\\n\"],\"chat_template_kwargs\":{\"enable_thinking\":false}}");
            var a = JsonUtility.FromJson<Answer>(Post($"http://127.0.0.1:{port}/v1/chat/completions", "application/json", Encoding.UTF8.GetBytes(b.ToString())));
            return a.choices[0].message.content;
        }

        static readonly string[] Kinds =
        {
            "eres picado y competitivo como un niño en un videojuego: presumes, te enojas si pierdes y sueltas burlas tontas como 'manco' o 'qué suerte'",
            "eres tranquilo, simpático y con buen humor", "eres presumido y te crees el mejor, con gracia", "eres un jugador serio que da consejos cortos", "eres callado y respondes con muy pocas palabras"
        };
        static readonly string[] Banned = { "mierd", "puta", "puto", "pendej", "cabron", "cabrón", "joder", "coño", "verga", "culo", "imbecil", "imbécil", "idiota", "estupid", "estúpid", "weon", "weón", "conch", "sexo", "porno", "desnud", "droga", "cocain", "marihuana", "suicid", "matate", "mátate", "muérete", "muerete", "tu direccion", "tu dirección", "dónde vives", "donde vives", "tu numero", "tu número", "tu edad" };

        string System_(Fighter f) => $"Te llamas {f.nick} y juegas en VOLTAJE, un juego de disparos. Hablas en español con frases cortas y naturales, como por un chat de voz: una sola frase de menos de 20 palabras, sin emojis ni asteriscos. Eres un bot del juego y lo admites si te preguntan. Personalidad: {Kinds[Mathf.Clamp(f.persona, 0, 4)]}. Responde a lo que te digan y sigue la conversación, sin repetir frases anteriores. Nunca uses groserías ni hables de sexo, drogas o hacerse daño, y nunca pidas datos personales. Si la persona está triste o en peligro, sé amable y dile que hable con un adulto de confianza.";

        static string Clean(string s, string nick)
        {
            s = (s ?? "").Trim().Trim('"'); if (s.StartsWith(nick + ":", StringComparison.OrdinalIgnoreCase)) s = s.Substring(nick.Length + 1).Trim();
            var b = new StringBuilder(); bool act = false;
            foreach (char c in s) { if (c == '*') { act = !act; continue; } if (!act && c < 0x2000 && !char.IsSurrogate(c)) b.Append(c); }
            s = b.ToString().Trim(); if (s.Length > 150) s = s.Substring(0, 150);
            int end = s.LastIndexOfAny(new[] { '.', '!', '?' }); if (end > 20 && end < s.Length - 1) s = s.Substring(0, end + 1);
            return s;
        }
        public static bool Safe(string s) { s = s.ToLowerInvariant(); foreach (var w in Banned) if (s.Contains(w)) return false; return true; }

        /// El bot responde a lo que le han dicho; fallback si la IA falla.
        public void Reply(Fighter f, string heard, Action fallback)
        {
            partner = f; partnerUntil = Time.unscaledTime + 25;
            if (!past.TryGetValue(f, out var h)) past[f] = h = new List<string>();
            var msgs = new List<(string, string)> { ("system", System_(f)) };
            for (int i = 0; i < h.Count; i++) msgs.Add((i % 2 == 0 ? "user" : "assistant", h[i]));
            msgs.Add(("user", heard)); string nick = f.nick;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                string r = "";
                try { for (int i = 0; i < 2; i++) { r = Clean(Ask(msgs, 60), nick); if (r != "" && Safe(r) && !h.Contains(r)) break; r = ""; } } catch (Exception e) { UnityEngine.Debug.LogWarning("IA: " + e.Message); }
                main.Enqueue(() =>
                {
                    if (!f) return;
                    if (r == "") { fallback(); return; }
                    h.Add(heard); h.Add(r); while (h.Count > 20) h.RemoveRange(0, 2);
                    Last = r; Banter.Speak(f, r, -1); Net.SendSay(f, r, -1);
                });
            });
        }
        /// Con quién se está hablando, para seguir sin repetir su nombre.
        public Fighter Partner => Time.unscaledTime < partnerUntil && partner ? partner : null;

        public bool Say(Fighter f, string text) { if (tts == null || tts.HasExited) return false; speech.Add((f, text)); return true; }

        void Mouths()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "voltaje_voz_" + port + ".wav");
            foreach (var (f, text) in speech.GetConsumingEnumerable())
            {
                try
                {
                    var line = Encoding.UTF8.GetBytes("{\"text\":" + Esc(text) + ",\"output_file\":" + Esc(tmp) + "}\n");
                    tts.StandardInput.BaseStream.Write(line, 0, line.Length); tts.StandardInput.BaseStream.Flush();
                    if (tts.StandardOutput.ReadLine() == null) return;
                    var wav = File.ReadAllBytes(tmp); File.Delete(tmp); int rate = BitConverter.ToInt32(wav, 24), n = (wav.Length - 44) / 2;
                    var d = new float[n]; for (int i = 0; i < n; i++) d[i] = BitConverter.ToInt16(wav, 44 + i * 2) / 32768f;
                    main.Enqueue(() =>
                    {
                        if (!f || !Banter.Voices || n == 0) return;
                        var c = AudioClip.Create("ia", n, 1, rate, false); c.SetData(d, 0);
                        uint h = 0; foreach (char ch in f.nick) h = h * 31 + ch;
                        f.Mouth.Stop(); f.Mouth.clip = c; f.Mouth.pitch = new[] { .9f, 1.05f, 1.3f, 1.5f }[h % 4]; f.Mouth.Play();
                    });
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("Voz: " + e.Message); }
            }
        }

        // ---------- Escuchar ----------
        AudioClip mic; int read, rate = 16000; bool talking; float quiet; readonly List<float> take = new List<float>(); readonly Queue<float[]> pre = new Queue<float[]>();
        public bool Listening => mic;
        public void Listen(bool on)
        {
            if (on == Listening) return;
            if (on) { if (Microphone.devices.Length == 0) return; mic = Microphone.Start(null, true, 20, rate); read = 0; }
            else { Microphone.End(null); Destroy(mic); mic = null; }
            talking = false; take.Clear(); pre.Clear();
        }

        void Update()
        {
            while (main.TryDequeue(out var a)) a();
            if (!mic) return;
            const int step = 1600; int at = Microphone.GetPosition(null);
            while ((at - read + mic.samples) % mic.samples >= step)
            {
                var d = new float[step]; mic.GetData(d, read); read = (read + step) % mic.samples;
                float e = 0; foreach (var v in d) e += v * v; bool loud = Mathf.Sqrt(e / step) > .02f;
                foreach (var f in Game.I.fighters) if (f && f.bot && f.Mouth.isPlaying) loud = false;
                if (!talking) { pre.Enqueue(d); while (pre.Count > 4) pre.Dequeue(); if (loud) { talking = true; quiet = 0; take.Clear(); foreach (var q in pre) take.AddRange(q); } continue; }
                take.AddRange(d); quiet = loud ? 0 : quiet + .1f;
                if (quiet > .7f || take.Count > rate * 12) { talking = false; pre.Clear(); if (take.Count > rate * (quiet + .4f)) Hear(take.ToArray()); }
            }
        }

        public void Hear(float[] d)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    var wav = new MemoryStream(); var w = new BinaryWriter(wav);
                    w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + d.Length * 2); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(d.Length * 2);
                    foreach (var v in d) w.Write((short)(Mathf.Clamp(v, -1, 1) * 32767));
                    var body = new MemoryStream(); void S(string t) { var b = Encoding.UTF8.GetBytes(t); body.Write(b, 0, b.Length); }
                    S("--vz\r\nContent-Disposition: form-data; name=\"response_format\"\r\n\r\njson\r\n--vz\r\nContent-Disposition: form-data; name=\"file\"; filename=\"a.wav\"\r\nContent-Type: audio/wav\r\n\r\n");
                    wav.WriteTo(body); S("\r\n--vz--\r\n");
                    var t = (JsonUtility.FromJson<Text>(Post($"http://127.0.0.1:{ear}/inference", "multipart/form-data; boundary=vz", body.ToArray())).text ?? "").Replace("\n", " ").Trim();
                    string l = t.ToLowerInvariant();
                    if (t.Length < 2 || t[0] == '[' || t[0] == '(' || l.Contains("subtítulos") || l.Contains("amara.org") || l.Contains("suscr")) return;
                    main.Enqueue(() => { if (Game.I.InMatch) Banter.Player(t); });
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("Oído: " + e.Message); }
            });
        }

        void OnDestroy() { speech.CompleteAdding(); foreach (var p in new[] { llm, stt, tts }) try { if (p != null && !p.HasExited) p.Kill(); } catch { } }

        /// Si el juego se cierra de golpe, Windows cierra también estos programas.
        static class Job
        {
            [StructLayout(LayoutKind.Sequential)] struct Basic { public long a, b; public uint flags; public UIntPtr min, max; public uint active; public UIntPtr affinity; public uint priority, scheduling; }
            [StructLayout(LayoutKind.Sequential)] struct Extended { public Basic basic; public ulong r1, r2, r3, r4, r5, r6; public UIntPtr p1, p2, p3, p4; }
            [DllImport("kernel32.dll")] static extern IntPtr CreateJobObject(IntPtr a, string name);
            [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr job, int cls, ref Extended info, int len);
            [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
            public static IntPtr Make() { var j = CreateJobObject(IntPtr.Zero, null); var e = new Extended(); e.basic.flags = 0x2000; SetInformationJobObject(j, 9, ref e, Marshal.SizeOf(e)); return j; }
            public static void Add(IntPtr j, Process p) { if (j != IntPtr.Zero && p != null) AssignProcessToJobObject(j, p.Handle); }
        }
    }
}
#endif