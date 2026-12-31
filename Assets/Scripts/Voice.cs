using System.IO;
using UnityEngine;

namespace Voltaje
{
    /// Micrófono: apagado hasta que el jugador lo abre. Solo se envía sonido cuando hablas.
    public static class Voice
    {
        public const int Rate = 16000, Frame = 640; static AudioClip clip; static string device; static int read; static float hold; static uint n; static float[] take = new float[0]; static double at; static float prev; static readonly float[] frame = new float[Frame]; static int fill;
        public static bool on, mute; public static string error = ""; public static float level; public static bool Talking => on && hold > 0;
        static readonly int[] Steps = { 7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767 };
        static readonly int[] Turn = { -1, -1, -1, -1, 2, 4, 6, 8 };

        public static void Toggle()
        {
            error = ""; if (on) { Close(); return; } if (!Phone.Mic()) { error = "Da permiso al micrófono y vuelve a pulsar."; return; } if (Microphone.devices.Length == 0) { error = "No encontré ningún micrófono."; return; } device = null; Microphone.GetDeviceCaps(device, out int lo, out int hi); int f = hi == 0 ? Rate : Mathf.Clamp(Rate, lo, hi);
            clip = Microphone.Start(device, true, 2, f); if (!clip) { error = "No pude abrir el micrófono. Revisa el permiso en Windows."; return; } on = true; read = fill = 0; at = 0; hold = 0;
        }
        public static void Close() { if (clip) { Microphone.End(device); Object.Destroy(clip); } clip = null; on = false; hold = level = 0; }
        public static void Tick(float dt)
        {
            hold -= dt; if (on && !Net.On) { Close(); return; } if (!on || !clip) return; int pos = Microphone.GetPosition(device), len = (pos - read + clip.samples) % clip.samples; if (len < 64) return;
            int ch = clip.channels; if (take.Length != len * ch) take = new float[len * ch]; clip.GetData(take, read); read = pos; var mono = take; if (ch > 1) { mono = new float[len]; for (int i = 0; i < len; i++) mono[i] = take[i * ch]; } Feed(mono, clip.frequency);
        }
        /// Convierte a 16 kHz, espera a tener 40 ms y los envía si hay voz.
        public static void Feed(float[] s, int rate)
        {
            double step = (double)rate / Rate; while (at < s.Length) { int i = (int)at; float a = i == 0 ? prev : s[i - 1]; frame[fill++] = Mathf.Lerp(a, s[i], (float)(at - i)); if (fill == Frame) { fill = 0; Ship(); } at += step; } at -= s.Length; if (s.Length > 0) prev = s[s.Length - 1];
        }
        static void Ship() { float e = 0; foreach (float f in frame) e += f * f; level = Mathf.Sqrt(e / Frame); if (level > .012f) hold = .35f; n++; if (hold > 0) Net.SendVoice(n, Encode(frame)); }

        // ---------- compresión ADPCM: 4 bits por muestra, cada paquete se entiende solo ----------
        static int code; // el paso se conserva entre paquetes para que no haga clic
        public static byte[] Encode(float[] s)
        {
            var o = new byte[3 + s.Length / 2]; int v = (int)(Mathf.Clamp(s[0], -1, 1) * 32000), k = code; o[0] = (byte)(v & 255); o[1] = (byte)(v >> 8 & 255); o[2] = (byte)k;
            for (int i = 0; i < s.Length; i++) { int d = (int)(Mathf.Clamp(s[i], -1, 1) * 32000) - v, b = 0, st = Steps[k]; if (d < 0) { b = 8; d = -d; } if (d >= st) { b |= 4; d -= st; } if (d >= st / 2) { b |= 2; d -= st / 2; } if (d >= st / 4) b |= 1; Next(b, ref v, ref k); o[3 + i / 2] |= (byte)(i % 2 == 0 ? b : b << 4); }
            code = k; return o;
        }
        static void Next(int b, ref int v, ref int k) { int st = Steps[k], d = st >> 3; if ((b & 4) != 0) d += st; if ((b & 2) != 0) d += st >> 1; if ((b & 1) != 0) d += st >> 2; v = Mathf.Clamp((b & 8) != 0 ? v - d : v + d, -32768, 32767); k = Mathf.Clamp(k + Turn[b & 7], 0, 88); }
        public static float[] Decode(byte[] d) { var s = new float[(d.Length - 3) * 2]; int v = (short)(d[0] | d[1] << 8), k = Mathf.Min(d[2], (byte)88); for (int i = 0; i < s.Length; i++) { Next(i % 2 == 0 ? d[3 + i / 2] & 15 : d[3 + i / 2] >> 4, ref v, ref k); s[i] = v / 32768f; } return s; }
    }

    /// Altavoz de otro jugador: suena desde su cabeza y se apaga con la distancia.
    public class VoiceOut : MonoBehaviour
    {
        readonly float[] ring = new float[Voice.Rate * 2]; long wrote, played; double at; uint last; bool play; float outRate; readonly object gate = new object(); AudioSource src; public int packets; public float loud, talk;
        void Awake()
        {
            // el clip vale siempre 1: Unity le aplica distancia y dirección, y encima se multiplica la voz
            outRate = AudioSettings.outputSampleRate; var ones = AudioClip.Create("voz", 4096, 1, (int)outRate, false); var d = new float[4096]; for (int i = 0; i < d.Length; i++) d[i] = 1; ones.SetData(d, 0);
            src = gameObject.AddComponent<AudioSource>(); src.clip = ones; src.loop = true; src.spatialBlend = .4f; src.dopplerLevel = 0; src.rolloffMode = AudioRolloffMode.Linear; src.minDistance = 2.5f; src.maxDistance = 60; src.ignoreListenerVolume = true; src.priority = 0; src.volume = Voice.mute ? 0 : 1; src.Play();
        }
        public void Take(uint n, BinaryReader r)
        {
            if (n <= last && n + 50 > last) return; var d = r.ReadBytes(1000); if (d.Length != 3 + Voice.Frame / 2) return; var s = Voice.Decode(d); long lost = last == 0 ? 0 : n - last - 1; last = n; packets++; float e = 0; foreach (float f in s) e += f * f; loud = Mathf.Sqrt(e / s.Length); talk = .3f;
            lock (gate)
            {
                if (lost > 0 && lost < 5 && play) for (long i = 0; i < lost * Voice.Frame; i++) ring[wrote++ % ring.Length] = 0;
                foreach (float f in s) ring[wrote++ % ring.Length] = f; if (wrote - played > Voice.Rate * .4f) played = wrote - (long)(Voice.Rate * .12f); if (wrote - played > Voice.Rate * .1f) play = true;
            }
        }
        void Update() => talk -= Time.deltaTime;
        void OnAudioFilterRead(float[] data, int ch)
        {
            lock (gate) { double step = Voice.Rate / outRate; for (int i = 0; i < data.Length; i += ch) { float v = 0; if (play) { if (wrote - played < 2) play = false; else { v = Mathf.Lerp(ring[played % ring.Length], ring[(played + 1) % ring.Length], (float)at); at += step; while (at >= 1) { at -= 1; played++; } } } for (int c = 0; c < ch; c++) data[i + c] *= v; } }
        }
    }
}
