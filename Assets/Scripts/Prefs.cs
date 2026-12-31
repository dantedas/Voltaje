using System.Collections.Generic;

namespace Voltaje
{
    /// Preferencias. En las pruebas automaticas viven en memoria: no tocan las del jugador y varias copias pueden correr a la vez.
    public static class PlayerPrefs
    {
        static readonly bool test = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autotest") >= 0;
        static readonly Dictionary<string, object> mem = new Dictionary<string, object>();
        static T Mem<T>(string k, T d) => mem.TryGetValue(k, out var v) && v is T t ? t : d;
        public static int GetInt(string k, int d = 0) => test ? Mem(k, d) : UnityEngine.PlayerPrefs.GetInt(k, d);
        public static float GetFloat(string k, float d = 0) => test ? Mem(k, d) : UnityEngine.PlayerPrefs.GetFloat(k, d);
        public static string GetString(string k, string d = "") => test ? Mem(k, d) : UnityEngine.PlayerPrefs.GetString(k, d);
        public static void SetInt(string k, int v) { if (test) mem[k] = v; else UnityEngine.PlayerPrefs.SetInt(k, v); }
        public static void SetFloat(string k, float v) { if (test) mem[k] = v; else UnityEngine.PlayerPrefs.SetFloat(k, v); }
        public static void SetString(string k, string v) { if (test) mem[k] = v; else UnityEngine.PlayerPrefs.SetString(k, v); }
        public static void Save() { if (!test) UnityEngine.PlayerPrefs.Save(); }
    }
}