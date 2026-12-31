using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Sala de espera: cubiculos con dos circulos, terminal de codigo y puestos de armas y aspecto.
    public class Lobby : MonoBehaviour
    {
        public class Booth { public Vector3 a, b; public int mode, map; public TextMesh sign; public MeshRenderer ra, rb; public float wait, count = -1, idle; public Fighter called; public string text = ""; public int lit = -1; }
        public class Post { public Vector3 p; public int tab; public bool inside; }
        public static Lobby I;
        public const float R = 1.35f;
        public readonly List<Booth> booths = new List<Booth>(); public readonly List<Post> posts = new List<Post>();
        float netT;

        void Awake() => I = this;
        public void Open() { foreach (var b in booths) { b.wait = b.idle = 0; b.count = -1; b.called = null; b.text = ""; b.lit = -1; } foreach (var p in posts) p.inside = false; netT = 0; }
        static bool In(Fighter f, Vector3 c) { Vector3 d = f.transform.position - c; return f.alive && Mathf.Abs(d.y) < 1.5f && d.x * d.x + d.z * d.z < R * R; }

        void Update()
        {
            var g = Game.I; if (!g.InLobby || booths.Count == 0) return;
            float dt = Time.deltaTime; var me = g.player;
            if (me) foreach (var p in posts)
            {
                bool on = In(me, p.p); if (on && !p.inside && !g.paused) { me.motor.vel = Vector3.zero; g.Pause(true); Menu.I.Tab(p.tab); }
                p.inside = on;
            }
            g.sub = "";
            for (int i = 0; i < booths.Count; i++)
            {
                var b = booths[i]; var A = new List<Fighter>(); var B = new List<Fighter>(); bool ha = false, hb = false;
                foreach (var f in g.fighters) { if (In(f, b.a)) { A.Add(f); ha |= !f.bot; } else if (In(f, b.b)) { B.Add(f); hb |= !f.bot; } }
                if (!Net.Client && Logic(g, b, A, B, ha, hb, dt)) return;
                int lit = (A.Count > 0 ? 1 : 0) + (B.Count > 0 ? 2 : 0); if (lit != b.lit) { b.lit = lit; b.ra.sharedMaterial = Ring(Pal.Teal, A.Count > 0); b.rb.sharedMaterial = Ring(Pal.Coral, B.Count > 0); }
                string t = (b.map < 0 ? "MAPA AL AZAR" : Arena.Names[b.map].ToUpperInvariant()) + "\n" + (b.text != "" ? b.text : "ENTRA EN UN CÍRCULO"); if (b.sign.text != t) b.sign.text = t;
                if (me && (A.Contains(me) || B.Contains(me))) g.sub = b.text;
            }
            if (Net.Host && (netT -= dt) < 0) { netT = .25f; Net.SendBooths(booths); }
        }

        bool Logic(Game g, Booth b, List<Fighter> A, List<Fighter> B, bool ha, bool hb, float dt)
        {
            if (A.Count > 0 && B.Count > 0 && (ha || hb))
            {
                if (b.count < 0) { b.count = 3; Sfx.At("beep", b.a, .8f); }
                int k = Mathf.CeilToInt(b.count); b.count -= dt; if (Mathf.CeilToInt(b.count) != k && b.count > 0) Sfx.At("beep", b.a, .8f);
                b.text = "EMPIEZA EN " + Mathf.Max(1, Mathf.CeilToInt(b.count));
                if (b.count > 0) return false;
                g.mode = b.mode; g.map = b.map >= 0 ? b.map : b.mode == 4 ? Random.Range(Arena.Big0, Arena.Hall) : Random.Range(0, Arena.Big0); g.StartMatch(A, B); return true;
            }
            b.count = -1;
            if (ha || hb)
            {
                b.wait += dt; float limit = Net.peers.Count > 0 ? 20 : 5; Vector3 free = ha ? b.b : b.a;
                if (b.called == null && b.wait > limit)
                {
                    float bd = 1e9f; foreach (var f in g.fighters) if (f.bot && f.brain != null && f.brain.post == null) { float d = (f.transform.position - free).sqrMagnitude; if (d < bd) { bd = d; b.called = f; } }
                    if (b.called) { b.called.brain.post = free; Banter.Event(b.called, "reto", 1); }
                }
                b.text = b.called ? "LLEGA " + b.called.nick.ToUpperInvariant() : "ESPERANDO RIVAL… " + Mathf.CeilToInt(Mathf.Max(0, limit - b.wait));
            }
            else { b.wait = 0; b.text = ""; if (b.called) { if (b.called.brain != null) b.called.brain.post = null; b.called = null; } }
            return false;
        }

        public static Material Ring(Color c, bool on) => Mats.Solid(on ? c : c * .55f, 0, on ? 1.6f : .35f);
    }

    /// Letreros en el mundo.
    public static class Sign
    {
        static Material mat; static bool hooked;
        public static TextMesh Put(Transform p, Vector3 at, float yaw, string s, float size, Color c, TextAnchor an = TextAnchor.MiddleCenter)
        {
            if (!mat) { mat = new Material(Resources.Load<Shader>("Rotulo")); }
            if (!hooked) { hooked = true; Font.textureRebuilt += f => { if (f == Ui.Font && mat) mat.mainTexture = f.material.mainTexture; }; }
            var o = new GameObject("letrero"); o.transform.SetParent(p, false); o.transform.localPosition = at; o.transform.localEulerAngles = new Vector3(0, yaw, 0); o.transform.localScale = Vector3.one * size * .1f;
            var t = o.AddComponent<TextMesh>(); t.font = Ui.Font; t.fontSize = 72; t.characterSize = 1.4f; t.fontStyle = FontStyle.Bold; t.anchor = an; t.alignment = TextAlignment.Center; t.color = c; t.lineSpacing = .95f; t.text = s;
            var r = o.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mat.mainTexture = Ui.Font.material.mainTexture;
            return t;
        }
    }
}
