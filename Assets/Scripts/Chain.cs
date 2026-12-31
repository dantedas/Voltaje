using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Cadena con gancho del asesino: sale de la mano izquierda, engancha a una presa y la arrastra a tirones hasta el.
    public partial class Fighter
    {
        /// chain: la que yo lance. hooked: la que me tiene enganchado.
        [System.NonSerialized] public Hook chain, hooked;
        public bool Reeling => chain && chain.st != Hook.St.Back;

        /// Extremo del brazo izquierdo, de donde sale la cadena.
        public Vector3 LeftHand => isPlayer && firstPerson && PlayerRig.I ? PlayerRig.I.LeftHand() : Mech ? Mech.Palm : Rig ? Rig.ArmL.TransformPoint(0, 0, R6.ArmMax - .03f) : Chest + Quaternion.Euler(0, yaw, 0) * new Vector3(-.4f, .1f, .4f);

        bool ThrowChain()
        {
            if (chain || remote == false && (Game.I.state != Game.State.Fight || motor.act >= Act.Climb || motor.ceil)) return false; Hook.Launch(this); return true;
        }
    }

    public class Hook : MonoBehaviour
    {
        public enum St : byte { Wind, Fly, Pull, Back }
        // ---------- Reglas faciles de cambiar ----------
        public const float Range = 15, Speed = 32, Tug = 13, Slack = 2.4f, Near = 1.9f, MaxPull = 4, WindTime = .26f, Rate = 1.5f;

        public Fighter Owner => owner; public St st; public Fighter prey; public float t; Fighter owner; Vector3 pos, dir, from; float gone, stuckT, life, backLen = .4f; bool mine, wait; int turn;
        Transform hook; readonly List<Transform> links = new List<Transform>(); static Mesh link; const int MaxLinks = 80;

        /// Punto del tiron, de 0 a 1. Asesino y presa usan el mismo.
        public float Beat => Mathf.Repeat(t * Rate, 1);
        /// Punto de la animacion de lanzar: la mano suelta al 56 %.
        public float ThrowAt => st == St.Wind ? Mathf.Lerp(.16f, .56f, t / WindTime) : Mathf.Min(.86f, .56f + t * 1.1f);
        public float BackAt => Mathf.Clamp01(t / backLen);
        public static float Pace(float beat) => beat > .1f && beat < .42f ? Tug : Slack;

        public static Hook Launch(Fighter owner)
        {
            if (owner.chain) owner.chain.Kill(); var o = new GameObject("cadena"); o.transform.SetParent(Game.I.transient, false); var h = o.AddComponent<Hook>(); h.owner = owner; h.mine = !owner.remote; h.pos = owner.LeftHand; h.dir = owner.AimDir; owner.chain = h; h.Model(); Sfx.At("cadena", owner.Chest, .8f, owner); return h;
        }

        void Model()
        {
            if (!link)
            {
                // Eslabon: un anillo alargado.
                const int N = 12, M = 6; var v = new List<Vector3>(); var n = new List<Vector3>(); var tr = new List<int>(); for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N; Vector3 c = new Vector3(Mathf.Cos(a) * .026f, 0, Mathf.Sin(a) * .03f + Mathf.Sign(Mathf.Sin(a) + .001f) * .028f), o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); for (int j = 0; j < M; j++) { float b = j * Mathf.PI * 2 / M; Vector3 q = o * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b); v.Add(c + q * .0105f); n.Add(q); int i2 = (i + 1) % N, j2 = (j + 1) % M; tr.AddRange(new[] { i * M + j, i * M + j2, i2 * M + j, i * M + j2, i2 * M + j2, i2 * M + j }); } }
                link = new Mesh { name = "eslabon" }; link.SetVertices(v); link.SetNormals(n); link.SetUVs(0, new Vector2[v.Count]); link.SetTriangles(tr, 0); link.RecalculateBounds(); link.RecalculateTangents();
            }
            var iron = Anatomy.Metal(Pal.C(0x6C6862)); for (int i = 0; i < MaxLinks; i++) { var l = Geo.Make("eslabon", link, iron, transform, Vector3.zero, Vector3.zero, Vector3.one).transform; l.gameObject.SetActive(false); links.Add(l); }
            // Gancho de carnicero: el anillo queda en el origen y la punta mira hacia atras.
            hook = new GameObject("gancho").transform; hook.SetParent(transform, false); var c2 = new[] { new Vector3(0, 0, 0), new Vector3(0, 0, .09f), new Vector3(0, .01f, .17f), new Vector3(0, -.03f, .25f), new Vector3(0, -.1f, .275f), new Vector3(0, -.16f, .235f), new Vector3(0, -.175f, .17f), new Vector3(0, -.165f, .11f) };
            var r2 = new Vector2[c2.Length]; for (int i = 0; i < r2.Length; i++) r2[i] = Vector2.one * Mathf.Lerp(.019f, .003f, Mathf.InverseLerp(4, r2.Length - 1, i)); Geo.Make("gancho", Anatomy.Loft("gancho", c2, r2, 9), Anatomy.Metal(Pal.C(0xA39C90)), hook, Vector3.zero, Vector3.zero, Vector3.one); hook.localScale = Vector3.one * 1.35f;
        }

        void OnDestroy() { if (owner && owner.chain == this) owner.chain = null; if (prey && prey.hooked == this) prey.hooked = null; }
        /// Destroy espera al final del fotograma; esto la suelta ya.
        public void Kill() { Free(); if (owner && owner.chain == this) owner.chain = null; Destroy(gameObject); }
        void Free() { if (prey && prey.hooked == this) { prey.hooked = null; if (!prey.remote) { prey.motor.vel.x = prey.motor.vel.z = 0; if (prey.alive && owner && owner.alive && owner.stun <= 0 && (prey.transform.position - owner.transform.position).magnitude < Near + .7f) prey.stun = Mathf.Max(prey.stun, .4f); } } prey = null; }
        void Tell() { if (mine) Net.SendChain(owner, st, prey, pos); }

        public void Grab(Fighter f)
        {
            if (f.hooked && f.hooked != this) f.hooked.Release(); st = St.Pull; t = 0; stuckT = 0; prey = f; f.hooked = this; if (f.care > 0) f.SetCare(0); Sfx.At("crunch", f.Chest, .9f); Sfx.At("cadena", f.Chest, .9f); Gore.I.Spray(f.Chest, -dir, 22, 4); if (f.isPlayer) Hud.I.Flash("¡TE ENGANCHÓ!"); Tell();
        }
        public void Release()
        {
            if (st == St.Back) return; Free(); st = St.Back; t = 0; from = pos; backLen = Mathf.Clamp((pos - owner.LeftHand).magnitude / Speed, .3f, .6f); Sfx.At("cadena", owner.Chest, .5f, owner); Tell();
        }

        /// Orden que llega de otro equipo.
        public static void Order(Fighter owner, St s, Fighter prey, Vector3 at)
        {
            var h = owner.chain; if (!h) { if (s != St.Pull) return; h = Launch(owner); } h.wait = false; if (s == St.Pull && prey && prey.alive) { h.pos = at; h.Grab(prey); } else if (s == St.Back) { h.pos = at; h.Release(); }
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; if (!owner || !owner.alive) { Kill(); return; } t += dt; life += dt; if (!mine && life > 8) { Kill(); return; }
            if (mine && st != St.Back && (owner.stun > 0 || Game.I.state != Game.State.Fight)) Release();
            if (st == St.Wind) { if (t < WindTime) return; st = St.Fly; t = 0; pos = owner.LeftHand; Vector3 aim = owner.Eye + owner.AimDir * Range; if (Fx.Trace(owner, owner.Eye, owner.AimDir, Range, .1f, out var a) && a.distance > 1.2f) aim = owner.Eye + owner.AimDir * a.distance; dir = (aim - pos).normalized; pos = Physics.Linecast(owner.Eye, pos, Lay.WorldMask) ? owner.Eye : pos; Sfx.At("throw", pos, .8f); }
            if (st == St.Fly) Fly(dt); else if (st == St.Pull) Pull(dt); else { pos = Vector3.Lerp(from, owner.LeftHand, Mathf.SmoothStep(0, 1, BackAt)); if (BackAt >= 1) Kill(); }
        }

        void Fly(float dt)
        {
            if (wait) { gone += dt; if (gone > .6f) { wait = false; Release(); } return; } float left = Speed * dt; bool hit = Fx.Trace(owner, pos, dir, left, .24f, out var h); var f = hit ? h.collider.GetComponentInParent<Fighter>() : null;
            if (!f && Physics.Raycast(pos, dir, out var w, left + .1f, Lay.WorldMask)) { pos = w.point - dir * .1f; Fx.I.Sparks(w.point, Pal.Steel, 8); Sfx.At("bounce", w.point, .8f); if (mine) Release(); else { wait = true; gone = 0; } return; }
            if (f) { pos = f.Chest; if (!mine) { wait = true; gone = 0; return; } if (!f.alive || f.shield > 0) { Release(); return; } f.Damage(Weapons.Chain.dmg, owner, f.Chest, false, Weapons.Chain.name, Vector3.zero); if (f.alive) Grab(f); else Release(); return; }
            pos += dir * left; if (t * Speed > Range) { if (mine) Release(); else { wait = true; gone = 0; } }
        }

        void Pull(float dt)
        {
            if (!prey || !prey.alive || prey.escaped) { if (mine) Release(); else { Free(); wait = true; st = St.Fly; gone = 0; } return; }
            pos = prey.Chest; int n = Mathf.FloorToInt(t * Rate + .9f); if (n != turn) { turn = n; Sfx.At("cadena", owner.Chest, .55f, owner); } if (!prey.remote && t > MaxPull + 1.5f) { Release(); return; } if (!mine) return;
            Vector3 gap = prey.transform.position - owner.transform.position; float flat = new Vector2(gap.x, gap.z).magnitude; Vector3 a = owner.Chest, b = prey.Chest; bool cut = Physics.Linecast(a, b, Lay.WorldMask) && Physics.Linecast(a + Vector3.up * .45f, b + Vector3.up * .45f, Lay.WorldMask); stuckT = cut ? stuckT + dt : 0;
            if (flat < Near && Mathf.Abs(gap.y) < 2.2f || stuckT > .25f || t > MaxPull) Release(); // llego, una pared corta la cadena o no avanza
        }

        void LateUpdate()
        {
            if (!owner) return; Vector3 a = owner.LeftHand, b, fwd; float sag = .04f;
            if (st == St.Wind) { float w = Mathf.Clamp01(t / WindTime), an = w * 900 * Mathf.Deg2Rad; var q = Quaternion.Euler(0, owner.yaw, 0); fwd = q * new Vector3(0, Mathf.Sin(an), Mathf.Cos(an)); b = a + fwd * .75f; pos = b; }
            else if (st == St.Pull && prey) { Transform c = prey.TorsoT; Vector3 to = (a - prey.Chest).normalized; b = (c ? c.TransformPoint(0, .3f, 0) : prey.Chest) + to * .2f; fwd = -to; hook.rotation = Quaternion.LookRotation(fwd); sag = Beat > .1f && Beat < .42f ? .01f : .06f; b -= hook.TransformVector(new Vector3(0, -.1f, .27f)) * .55f; }
            else { b = pos; fwd = (b - a).sqrMagnitude > .01f ? (b - a).normalized : owner.AimDir; sag = st == St.Back ? .1f : .03f; }
            hook.position = b; if (fwd.sqrMagnitude > .1f) hook.rotation = Quaternion.LookRotation(fwd); float len = (b - a).magnitude, step = Mathf.Max(.105f, len / MaxLinks); int n = Mathf.Min(MaxLinks, Mathf.CeilToInt(len / step)); Vector3 P(float k) => Vector3.Lerp(a, b, k) + Vector3.down * (sag * len * 4 * k * (1 - k));
            for (int i = 0; i < MaxLinks; i++)
            {
                var l = links[i]; bool on = i < n; if (l.gameObject.activeSelf != on) l.gameObject.SetActive(on); if (!on) continue; float k = (i + .5f) / n; Vector3 d = P(k + .5f / n) - P(k - .5f / n); l.position = P(k); if (d.sqrMagnitude > 1e-6f) l.rotation = Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, i % 2 * 90); l.localScale = new Vector3(1, 1, Mathf.Clamp(step / .105f, .9f, 1.8f));
            }
        }
    }
}