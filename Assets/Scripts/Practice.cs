using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Voltaje
{
    /// Zona de practica: disparos o asesino, con todo desbloqueado solo mientras dura. No da voltios ni guarda lo que se prueba.
    public static class Practice
    {
        public const int Bots = 8;
        /// Panel de armas o asesinos abierto.
        public static bool want; public static bool On { get; private set; } public static bool Beast { get; private set; }
        public static readonly int[] load = new int[4]; public static int suit, killer; public static int downs;
        static int oldMode, oldMap; static Vector3 start; static float face; static readonly Dictionary<int, Vector3> homes = new Dictionary<int, Vector3>();

        static readonly HashSet<int> stills = new HashSet<int>(); public static bool Still(Fighter f) => stills.Contains(f.id);

        public static void Begin(bool beast)
        {
            var g = Game.I; if (Net.On) return; if (!On) { oldMode = g.mode; oldMap = g.map; for (int i = 0; i < 4; i++) load[i] = Cfg.Loadout(i); suit = Cfg.SuitSkin; killer = Cfg.KillerLook; On = true; }
            Beast = beast; downs = 0; homes.Clear(); stills.Clear(); int m = beast ? Arena.Big0 : 0; if (oldMap < Arena.Hall && oldMap >= Arena.Big0 == beast) m = oldMap;
            g.OpenPractice(beast, m); Lay();
            foreach (var f in g.fighters) Put(f); g.SetPhase(Game.State.Fight, 0); want = true; g.Pause(false);
        }

        /// Al salir todo vuelve a ser como antes de entrar.
        public static void End() { if (!On) return; On = want = false; var g = Game.I; g.mode = oldMode; g.map = oldMap; }

        /// Elige el punto con mas sitio a la vista y reparte alli a los bots.
        static void Lay()
        {
            var g = Game.I; var path = new NavMeshPath(); List<Vector3> best = null; start = Arena.I.spots[0] + Vector3.up * .05f;
            foreach (var sp in Arena.I.spots)
            {
                if (!NavMesh.SamplePosition(sp, out var a, 1.5f, -1)) continue; var l = new List<Vector3>();
                for (int k = 0; k < 60 && l.Count < Bots; k++)
                {
                    float an = k * 137.5f, d = 6 + k * 7 % 15; Vector3 q = sp + Quaternion.Euler(0, an, 0) * Vector3.forward * d; if (!NavMesh.SamplePosition(q, out var b, 1, -1) || Mathf.Abs(b.position.y - a.position.y) > 1) continue; q = b.position;
                    if ((q - a.position).magnitude < 5 || l.Exists(o => (o - q).sqrMagnitude < 12) || Physics.CheckCapsule(q + Vector3.up * .6f, q + Vector3.up * 1.6f, .45f, Voltaje.Lay.WorldMask) || Physics.Linecast(a.position + Vector3.up * 1.5f, q + Vector3.up * 1.3f, Voltaje.Lay.WorldMask)) continue;
                    if (NavMesh.CalculatePath(a.position, q, -1, path) && path.status == NavMeshPathStatus.PathComplete) l.Add(q);
                }
                if (best == null || l.Count > best.Count) { best = l; start = a.position + Vector3.up * .05f; } if (l.Count >= Bots) break;
            }
            if (best == null) best = new List<Vector3>(); while (best.Count < Bots) best.Add(Arena.I.Nearest(start + Quaternion.Euler(0, best.Count * 45, 0) * Vector3.forward * 8));
            Vector3 mid = Vector3.zero; int n = 0; foreach (var f in g.fighters) if (f.bot) { homes[f.id] = best[n] + Vector3.up * .05f; if (n % 2 == 0) stills.Add(f.id); mid += best[n] - start; n++; } mid.y = 0; face = mid.sqrMagnitude > .1f ? Quaternion.LookRotation(mid).eulerAngles.y : 0;
        }

        static void Put(Fighter f)
        {
            if (!f.bot) { f.Revive(start, face); return; }
            if (!homes.TryGetValue(f.id, out var h)) { f.Revive(Owner.Spot(0), Random.value * 360); return; } Vector3 d = start - h; d.y = 0; f.Revive(h, d.sqrMagnitude > .1f ? Quaternion.LookRotation(d).eulerAngles.y : 0); if (f.brain != null) f.brain.Home(h);
        }

        public static Cmd Drive(Fighter f, float dt) => !homes.ContainsKey(f.id) ? f.brain.Think(dt) : Still(f) ? Cmd.None : f.brain.Patrol(dt);

        public static void Tick()
        {
            var g = Game.I; foreach (var f in new List<Fighter>(g.fighters)) if (!f.alive && (f.respawn -= Time.deltaTime) <= 0) Put(f);
            if (!Cfg.Deaf && !g.paused && !Hud.I.Typing && Input.GetKeyDown(KeyCode.B) || Hud.I.touch.Pressed("arms")) want = !want;
        }

        /// Aplica lo elegido en el menu de pausa.
        public static void Refit()
        {
            var g = Game.I; var f = g.player; if (!f || !f.alive) return; var m = f.member; if (Beast) { if (m.look != killer) { m.look = killer; g.Reskin(f); } return; }
            bool body = m.skin != suit, same = true; for (int i = 0; i < 4; i++) same &= m.load[i] == load[i] && f.loadout[i] == load[i]; m.skin = suit; load.CopyTo(m.load, 0); if (body) g.Reskin(f); else if (!same) { load.CopyTo(f.loadout, 0); f.arms.Equip(f.loadout); } else f.ShowWeapon();
        }
    }

    public partial class BotBrain
    {
        Vector3 home;
        public void Home(Vector3 p) { home = goal = p; rest = 0; pathT = 0; }
        /// Da vueltas alrededor de su sitio sin atacar.
        public Cmd Patrol(float dt)
        {
            pathT -= dt; rest -= dt; seedJump -= dt; Vector3 p = me.transform.position;
            if (rest <= 0 || Flat(goal - p).magnitude < 1)
            {
                rest = 5; pathT = 0; for (int i = 0; i < 8; i++) { Vector3 q = home + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(3f, 7f); if (NavMesh.SamplePosition(q, out var h, 1, -1) && Mathf.Abs(h.position.y - home.y) < 1.2f && Flat(h.position - p).magnitude > 2.5f) { goal = h.position; break; } }
            }
            if (Flat(goal - p).magnitude < 1) return Cmd.None; Vector3 dir = Walk(goal); Face(dir, 9 * dt); var c = Go(Cmd.None, dir, dt); c.move *= .7f; if (seedJump <= 0) { seedJump = Random.Range(2.5f, 6f); if (me.Legs == 2 && Random.value < .5f) c.jump = true; } return c;
        }
    }
}