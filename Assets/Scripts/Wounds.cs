using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Voltaje
{
    /// Heridas, brazos y piernas perdidos, desangrado y curas. En linea lo decide el anfitrion.
    public partial class Fighter
    {
        // ---------- Reglas faciles de cambiar ----------
        public const float BleedTime = 30, BandTime = 2.5f, ShotTime = 1.7f, ShotHeal = .5f;
        const float WoundPace = .62f, StuckPace = .09f, CarePace = .55f, HopPace = .42f, CrawlPace = .19f;
        const float SeverAxe = .4f, SeverBlade = .3f, SeverSaw = .05f, SeverBlast = .3f;
        public static int StartBands => Game.I.Hunt ? 3 : 1; public static int StartShots => Game.I.Hunt ? 2 : 1;
        public static float SeverK = 1; // para las pruebas

        /// Miembros perdidos: 1 brazo izquierdo, 2 brazo derecho, 4 pierna izquierda, 8 pierna derecha.
        [System.NonSerialized] public int lost, care, bands, shots; [System.NonSerialized] public float careT, bleed, stuckT; [System.NonSerialized] public bool wounded;
        /// axe: mi hacha cuando no la tengo en la mano. stuckAxe: la que llevo clavada.
        [System.NonSerialized] public ThrownAxe axe, stuckAxe;
        float bodyScale = 1, hopT, crawlK, dripT; bool careFire; public float Hop => Legs == 1 && motor.grounded && motor.FlatSpeed > .6f ? Mathf.Abs(Mathf.Sin(hopT)) : 0;

        public int Arms => 2 - (lost & 1) - (lost >> 1 & 1);
        public int Legs => 2 - (lost >> 2 & 1) - (lost >> 3 & 1);
        /// Sin el brazo derecho el cuerpo se dibuja en espejo: el arma pasa a la izquierda.
        public bool Mirror => Rig && (lost & 3) == 2;
        public bool Fit => Legs == 2 && !wounded && !stuckAxe;
        public bool Crawling => Legs == 0 && motor.FlatSpeed > .5f;
        float BodyPace => (grab ? Agarre.Carry : 1) * (Reeling ? .15f : 1) * (stuckAxe ? StuckPace : wounded ? WoundPace : 1) * (care > 0 ? CarePace : 1) * (Legs == 1 ? HopPace : Legs == 0 ? CrawlPace : 1) * (stuckAxe || wounded ? 1 : LimpPace);
        static bool TwoHands(WeaponDef d) => d.slot == 0 && !d.killer || d.slot == 2 && (d.id == "segadora" || d.id == "mazo" || d.id == "tala" && !d.killer || d.id == "rugido" || d.id == "aguijon");
        public bool Can(WeaponDef d) => Arms == 2 || Arms == 1 && !TwoHands(d);

        Transform Limb(int i) => i == 0 ? armL : i == 1 ? armR : i == 2 ? hipL : hipR;
        /// La pieza que se ve en el sitio de ese miembro.
        public Transform Shown(int i) => Limb(Mirror ? i ^ 1 : i);

        void BodyReset()
        {
            Agarre.Reset(this); lost = care = 0; careT = bleed = stuckT = hopT = crawlK = 0; wounded = false; bands = StartBands; shots = StartShots; if (axe) Destroy(axe.gameObject); if (stuckAxe) Destroy(stuckAxe.gameObject); axe = stuckAxe = null; if (chain) chain.Kill(); if (hooked) hooked.Release(); hooked = null; cuts = sores = wraps = 0; dipBody = 0; ShowLimbs(); Dress();
        }

        void ShowLimbs(float bleeding = 0, int fresh = 0)
        {
            body.localScale = new Vector3(Mirror ? -bodyScale : bodyScale, bodyScale, bodyScale); for (int i = 0; i < 4; i++) { var t = Shown(i); bool on = (lost >> i & 1) == 0; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
            foreach (var p in new[] { torso, hips }) for (int k = p.childCount - 1; k >= 0; k--) if (p.GetChild(k).name == "muñon") Destroy(p.GetChild(k).gameObject);
            for (int i = 0; i < 4; i++) if ((lost >> i & 1) != 0) if ((wraps >> 7 + i & 1) != 0) WrapStump(i); else Gore.I.LiveStump(this, i, (fresh >> i & 1) != 0 ? bleeding : 0); Geo.SetLayer(body, Lay.Fighter); if (firstPerson) SetFirstPerson(true);
        }

        public void Restump() => ShowLimbs();
        /// Arranca un miembro. Solo lo llama quien manda en la partida.
        public void Sever(int i, Vector3 dir) { if ((lost >> i & 1) != 0) return; SetBody(lost | 1 << i, wounded, bleed > 0 ? bleed : BleedTime, hp, dir); Net.SendBody(this, dir); }

        public void SetBody(int l, bool w, float b, float h, Vector3 dir, int marks = -1)
        {
            int add = l & ~lost; if (add != 0) for (int i = 0; i < 4; i++) if ((add >> i & 1) != 0) Gore.I.Lose(this, i, dir);
            bool change = l != lost; lost = l; wounded = w; bleed = b; hp = h; if (b > 0 && bands < 1) bands = 1; // nunca te desangras sin una venda
            SetMarks(marks < 0 ? Marks : marks); if (!change) return; ShowLimbs(6, add); if (add == 0) return; Sfx.At("crunch", Chest, 1); if (care > 0) SetCare(0); if (isPlayer) { Hud.I.Splash(4); Hud.I.Flash(Arms < 2 && (add & 3) != 0 ? "¡PERDISTE UN BRAZO!" : "¡PERDISTE UNA PIERNA!"); } arms.Fix();
        }

        void TrySever(string weapon, float dm, Vector3 push)
        {
            var d = Weapons.ByName(weapon); if (d == null || Role == 1 || SeverK <= 0) return; float p = d.killer ? d.kind == Kind.Melee ? (d.cut == "tajo" ? SeverAxe : SeverAxe * .5f) : 0 : d.cut == "sierra" ? SeverSaw : d.cut == "tajo" ? SeverBlade : d.boom == Boom.Blast && dm > 60 ? SeverBlast : 0; if (Random.value >= p * SeverK) return;
            // El ultimo brazo no se pierde: sin el no podrias vendarte.
            var l = new List<int>(); if (Arms == 2) { l.Add(0); l.Add(1); } for (int i = 2; i < 4; i++) if ((lost >> i & 1) == 0) l.Add(i); if (l.Count > 0) Sever(l[Random.Range(0, l.Count)], push.sqrMagnitude > .1f ? push.normalized : Vector3.up);
        }

        // ---------- Curas ----------
        public static float CareLen(int k) => k == 1 ? BandTime : ShotTime;
        public bool CanCare(int k) => alive && care == 0 && Game.I.state == Game.State.Fight && !stuckAxe && !hooked && !heldBy && !grab && Role != 1 && Arms > 0 && (k == 1 ? bands : shots) > 0 && (hp < Max - 1 || wounded || bleed > 0 || cuts != 0 || k == 1 && Role == 2 && Open != 0) && motor.act == Act.None;
        public void SetCare(int k) { if (care == k) return; care = k; careT = 0; careFire = true; arms.reloadLeft = arms.charge = 0; if (k > 0) Sfx.At("swap", Eye, .5f, this); if (Net.On && !remote) Net.SendCare(this, k, false); }

        /// Lo llama la partida cada fotograma para quien maneja este equipo.
        public void TickCare(Cmd c, float dt)
        {
            if (care == 0) { if (c.heal > 0 && CanCare(c.heal)) SetCare(c.heal); return; }
            careT += dt; bool press = c.fire && !careFire; careFire = c.fire; if (stuckAxe || press || c.heal > 0 && careT > .3f) { SetCare(0); return; } if (careT < CareLen(care)) return;
            int k = care; if (k == 1) bands--; else shots--; if (Net.Client) { SetCare(0); Net.SendCare(this, k, true); } else { SetCare(0); Cure(k); }
        }

        /// Venda: toda la vida y corta la hemorragia. Jeringa: la mitad de la vida.
        public void Cure(int k) { if (!alive || Net.Client) return; SetBody(lost, false, k == 1 ? 0 : bleed, k == 1 ? Max : Mathf.Min(Max, hp + Max * ShotHeal), Vector3.up, Role != 2 && !plain ? -1 : k == 1 ? sores << 7 | (wraps | sores | lost << 7) << 14 : sores << 7 | wraps << 14); if (k == 1 && (Role == 2 || plain)) ShowLimbs(); Sfx.At("heal", Chest, .8f); Net.SendBody(this, Vector3.up); }

        public void Impale(ThrownAxe a) { stuckAxe = a; wounded = true; stuckT = .58f; if (care > 0) SetCare(0); }

        /// Postura del cuerpo entero cuando faltan piernas.
        void Lean(float dt)
        {
            Bind(); stuckT -= dt; if (remote && care > 0) careT += dt; if (bleed > 0) { if (Net.Client) bleed = Mathf.Max(.1f, bleed - dt); if ((dripT -= dt) < 0) { dripT = .09f; int i = 0; while (i < 3 && (lost >> i & 1) == 0) i++; Gore.I.Drip(Shown(i).position, 1.3f); if (Random.value < .2f && Physics.Raycast(Chest, Vector3.down, out var h, 3, Lay.WorldMask)) Gore.I.Stain(h.point, h.normal, Random.Range(.25f, .6f)); } }
            if (heldBy) { body.rotation = Quaternion.Euler(0, heldBy.yaw + 180, 0); if (Rig) { body.localPosition = Vector3.zero; return; } }
            if (hooked && hooked.st == Hook.St.Pull && hooked.Owner) { Vector3 q = hooked.Owner.transform.position - transform.position; q.y = 0; if (q.sqrMagnitude > .05f) body.rotation = Quaternion.LookRotation(q); if (Rig) { body.localPosition = Vector3.zero; return; } } if (lost < 4) { body.localPosition = Vector3.down * dipBody; return; } float sp = motor.FlatSpeed; hopT += dt * 7.5f;
            if (Legs == 1) { body.localPosition = Vector3.up * (Rig ? 0 : Hop * .24f); return; } if (Rig) { crawlK = Mathf.MoveTowards(crawlK, Rig.Prone ? 1 : 0, dt * 6); body.localPosition = Vector3.down * ((R6.LegLen - .03f) * (1 - Mathf.SmoothStep(0, 1, crawlK))); return; }
            crawlK = Mathf.MoveTowards(crawlK, Crawling ? 1 : 0, dt * 5); float k = Mathf.SmoothStep(0, 1, crawlK); body.rotation *= Quaternion.Euler(80 * k, 0, 0); Vector3 back = Quaternion.Euler(0, yaw, 0) * Vector3.back; body.localPosition = Vector3.Lerp(Vector3.down * (R6.Ready && Rig ? R6.LegLen - .03f : .78f), Vector3.up * .2f + back * 1.05f, k);
        }
    }

    /// Venda y jeringa que se sujetan mientras te curas.
    public static class Props
    {
        public static Transform Care(int k, Transform hand, int layer, bool shadow)
        {
            var t = new GameObject(k == 1 ? "venda" : "jeringa").transform; t.SetParent(hand, false); void P(Mesh m, Color c, Vector3 at, Vector3 e, Vector3 s, float glow = 0) => Geo.Make("pieza", m, Mats.Solid(c, 0, glow), t, at, e, s, shadow);
            if (k == 1) { P(Geo.Tube(), Pal.C(0xEDE6D6), new Vector3(0, .04f, .05f), new Vector3(0, 90, 0), new Vector3(.17f, .17f, .15f)); P(Geo.Tube(), Pal.C(0xC9BEA6), new Vector3(0, .04f, .05f), new Vector3(0, 90, 0), new Vector3(.06f, .06f, .154f)); P(Geo.Box(new Vector3(.14f, .012f, .2f), .003f), Pal.C(0xF4EFE2), new Vector3(0, -.04f, .12f), new Vector3(16, 0, 0), Vector3.one); P(Geo.Box(new Vector3(.05f, .02f, .02f), .002f), Pal.C(0xC4262E), new Vector3(0, .128f, .05f), Vector3.zero, Vector3.one); }
            else { P(Geo.Tube(), Pal.C(0xCFE6EC), new Vector3(0, .03f, .08f), Vector3.zero, new Vector3(.075f, .075f, .2f)); P(Geo.Tube(), Pal.C(0x35D07F), new Vector3(0, .03f, .1f), Vector3.zero, new Vector3(.08f, .08f, .11f), .9f); P(Geo.Tube(), Pal.C(0xB8BFC4), new Vector3(0, .03f, .235f), Vector3.zero, new Vector3(.012f, .012f, .14f)); P(Geo.Tube(), Pal.C(0xE8EDEE), new Vector3(0, .03f, -.05f), Vector3.zero, new Vector3(.03f, .03f, .1f)); P(Geo.Tube(), Pal.C(0xE8EDEE), new Vector3(0, .03f, -.1f), Vector3.zero, new Vector3(.09f, .09f, .015f)); }
            Geo.SetLayer(t, layer); return t;
        }
    }

    /// Hacha lanzada: se clava en la presa o en el mapa y vuelve cuando el asesino la llama.
    public class ThrownAxe : MonoBehaviour
    {
        public enum St : byte { Fly, Prey, World, Back }
        public const float Speed = 27; const float Size = 1.35f;
        public St st; public Fighter prey; Fighter owner; WeaponDef d; Vector3 v, from, hitN; float life, t, total, wait; Transform spin, model; bool mine, caught;

        public static ThrownAxe Launch(Fighter owner, WeaponDef d, Vector3 pos, Vector3 vel)
        {
            if (owner.axe) Destroy(owner.axe.gameObject); var o = new GameObject("hacha lanzada"); o.transform.SetParent(Game.I.transient, false); o.transform.position = pos; var a = o.AddComponent<ThrownAxe>(); a.owner = owner; a.d = d; a.v = vel; a.mine = !owner.remote; owner.axe = a;
            a.spin = new GameObject("giro").transform; a.spin.SetParent(o.transform, false); a.model = new GameObject("hacha").transform; a.model.SetParent(a.spin, false); a.model.localScale = Vector3.one * Size; a.model.localPosition = Vector3.back * .4f; Weapons.Build(d, a.model, true, 0); if (vel.sqrMagnitude > .1f) o.transform.rotation = Quaternion.LookRotation(vel); return a;
        }
        void OnDestroy() { if (owner && owner.axe == this) owner.axe = null; if (prey && prey.stuckAxe == this) prey.stuckAxe = null; }

        /// Coloca el filo en p, entrando en direccion contraria a n, con el mango hacia fuera.
        void Seat(Vector3 p, Vector3 n, Vector3 up)
        {
            hitN = n; Vector3 along = (up * .9f - n * .45f).normalized; transform.rotation = Quaternion.LookRotation(along, Vector3.ProjectOnPlane(n, along).normalized); spin.localRotation = Quaternion.identity; model.localPosition = Vector3.zero; transform.position = p - n * .09f - transform.rotation * (new Vector3(0, -.19f, .55f) * Size);
        }

        public void StickPrey(Fighter f, Vector3 p, Vector3 n)
        {
            st = St.Prey; prey = f; n.y = 0; n = n.sqrMagnitude > .01f ? n.normalized : -f.transform.forward; Vector3 c = f.TorsoT.TransformPoint(0, .3f, 0), side = Vector3.Cross(Vector3.up, n); p = c + n * .19f + side * Mathf.Clamp(Vector3.Dot(p - c, side), -.2f, .2f) + Vector3.up * Mathf.Clamp(p.y - c.y, -.18f, .12f);
            Seat(p, n, Vector3.up); transform.SetParent(f.TorsoT, true); f.Impale(this); Sfx.At("crunch", p, .9f); Gore.I.Spray(p, n, 30, 5); if (mine) Tell();
        }
        public void StickWorld(Vector3 p, Vector3 n)
        {
            st = St.World; prey = null; transform.SetParent(Game.I.transient, true); Vector3 up = Vector3.ProjectOnPlane(Mathf.Abs(n.y) > .7f ? -Flat(v) + Vector3.right * .01f : Vector3.up, n).normalized; Seat(p, n, up); Fx.I.Impact(p, n, Pal.Steel); Sfx.At("bounce", p, .8f); if (mine) Tell();
        }
        static Vector3 Flat(Vector3 q) { q.y = 0; return q; }
        void Tell() => Net.SendAxe(owner, st, prey, st == St.Prey || st == St.World ? transform.TransformPoint(new Vector3(0, -.19f, .55f) * Size) + hitN * .09f : transform.position, hitN);

        /// La presa muere o escapa con ella clavada: cae al suelo.
        public void Drop() { if (st != St.Prey) return; Vector3 p = transform.position; if (prey) prey.stuckAxe = null; bool m = mine; mine = false; StickWorld(Physics.Raycast(p + Vector3.up * .3f, Vector3.down, out var h, 8, Lay.WorldMask) ? h.point : p, Vector3.up); mine = m; }

        public bool Ready => st == St.Prey || st == St.World;
        public void Recall() { if (!Ready) return; Return(); if (mine) Tell(); }
        void Return()
        {
            if (st == St.Prey && prey) { Gore.I.Spray(transform.position, hitN, 34, 6, .7f); Sfx.At("splat", transform.position, .9f); prey.stuckAxe = null; prey.rushUntil = Time.time + 2.5f; owner.slowUntil = Time.time + 1.6f; } prey = null; transform.SetParent(Game.I.transient, true); st = St.Back; from = transform.position; t = 0; total = Mathf.Max(.36f, (from - owner.Chest).magnitude / Speed); model.localPosition = Vector3.back * .4f; Sfx.At("throw", from, .7f);
        }

        /// Orden que llega de otro equipo.
        public static void Order(Fighter owner, St s, Fighter prey, Vector3 p, Vector3 n)
        {
            var a = owner.axe ? owner.axe : s == St.Back ? null : Launch(owner, Weapons.AxeThrow, p, Vector3.zero); if (!a) return; if (s == St.Prey && prey && prey.alive) a.StickPrey(prey, p, n); else if (s == St.Back) a.Return(); else a.StickWorld(p, n);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; if (!owner || !owner.alive) { Destroy(gameObject); return; } life += dt;
            if (st == St.Fly) { Fly(dt); return; }
            if (st == St.Prey) { if (!prey || !prey.alive) Drop(); return; }
            if (st != St.Back) return;
            t += dt; float left = total - t; Vector3 to = owner.HandAt; if (left < .33f && !caught) { caught = true; owner.Catch(Mathf.Clamp((.33f - left) / .83f, 0, .39f)); }
            float k = Mathf.Clamp01(t / total); transform.position = Vector3.Lerp(from, to, k * (.6f + .4f * k)) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .7f; Vector3 dir = to - from; if (dir.sqrMagnitude > .1f) transform.rotation = Quaternion.LookRotation(dir); spin.Rotate(-1100 * dt, 0, 0, Space.Self);
            if (left <= 0) { Sfx.At("swap", to, .8f, owner); var sl = owner.arms.slots[3]; if (sl != null) sl.cool = d.cooldown; Destroy(gameObject); }
        }

        void Fly(float dt)
        {
            spin.Rotate(1150 * dt, 0, 0, Space.Self); if (wait > 0) { wait += dt; if (wait > 2 || !mine && life > 6) Destroy(gameObject); return; } // copia de otro equipo: espera a que digan donde se clavo
            v.y -= d.projGrav * dt; float left = v.magnitude * dt; Vector3 dir = v.normalized; if (mine && (life > 3.5f || transform.position.y < Arena.I.floor)) { Return(); Tell(); return; }
            Vidrio.Pierce(transform.position, dir, left);
            if (!Fx.Trace(owner, transform.position, dir, left, d.projSize * .7f, out var h)) { transform.position += dir * left; transform.rotation = Quaternion.LookRotation(dir); return; }
            transform.position += dir * Mathf.Max(0, h.distance - .02f); if (!mine) { wait = .001f; return; } var f = h.collider.GetComponentInParent<Fighter>(); Vector3 p = h.distance <= 0 ? transform.position : h.point;
            if (f) { f.Damage(d.dmg, owner, p, false, d.name, dir * 4); if (f.alive && f.team != owner.team) StickPrey(f, p, -dir); else StickWorld(Physics.Raycast(p, Vector3.down, out var g, 6, Lay.WorldMask) ? g.point : p, Vector3.up); }
            else StickWorld(p, h.distance <= 0 ? Vector3.up : h.normal);
        }
    }

    /// Lista de asesinos: cada diseño es una pintura para el mismo modelo.
    /// Para añadir uno: PNG de 2048x1024 en Resources/Asesinos, o en la carpeta "Asesinos" junto al juego de PC.
    public static class Killers
    {
        public class Look { public bool secret; public string name; public Texture2D tex; public WeaponDef weapon = Weapons.Axe; public Material mat; }
        static List<Look> all;
        public static List<Look> All
        {
            get
            {
                if (all != null) return all; all = new List<Look>(); var own = new List<Texture2D>(Resources.LoadAll<Texture2D>("Asesinos")); own.Sort((a, b) => { int A = Costumes.Machine(Nice(a.name)) ? 0 : 1, B = Costumes.Machine(Nice(b.name)) ? 0 : 1; return A != B ? A - B : string.CompareOrdinal(a.name, b.name); }); foreach (var t in own) { var k = new Look { name = Nice(t.name), tex = t }; if (t.name == "base") all.Insert(0, k); else all.Add(k); } if (Resources.Load<GameObject>("Caldera/Caldera")) all.Add(new Look { name = Boiler.Id, tex = Resources.Load<Texture2D>("Caldera/Caldera_cuerpo_color") }); all.Add(new Look { name = "Cascanueces", secret = true, tex = Flat(0x9E2A26) }); all.Add(new Look { name = "Muñeca Rota", secret = true, tex = Flat(0xE6DCD0) });
                if (!Application.isMobilePlatform) try { string dir = Path.Combine(Application.dataPath, "..", "Asesinos"); if (Directory.Exists(dir)) { var l = new List<string>(Directory.GetFiles(dir, "*.png")); l.Sort(); foreach (var f in l) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, true); if (t.LoadImage(File.ReadAllBytes(f))) all.Add(new Look { name = Nice(Path.GetFileNameWithoutExtension(f)), tex = t }); } } } catch (IOException) { }
                if (all.Count == 0) all.Add(new Look { name = "Base" }); return all;
            }
        }
        static string Nice(string s) { s = s.Replace('_', ' ').Trim(); if (s.Length > 16) s = s.Substring(0, 16); return s == "" ? "Asesino" : char.ToUpper(s[0]) + s.Substring(1); }
        /// Pintura lisa con un poco de mancha, para los que van cubiertos de piezas.
        static Texture2D Flat(int c) { var t = new Texture2D(64, 64, TextureFormat.RGBA32, true); var k = Pal.C(c); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) t.SetPixel(x, y, k * (.82f + .22f * Mathf.PerlinNoise(x * .17f, y * .17f))); t.Apply(); return t; }
        /// Uno al azar, sin los secretos.
        public static int Any() { int i; do i = Random.Range(0, All.Count); while (All[i].secret); return i; }
        public static Look Get(int i) => All[i >= 0 && i < All.Count ? i : 0];
        public static Material Paint(int i) { var k = Get(i); if (!k.mat) { k.mat = new Material(Resources.Load<Shader>("Pintado")) { mainTexture = k.tex ? k.tex : Texture2D.grayTexture }; k.mat.SetFloat("_Chapa", Costumes.Known(k.name) ? 1 : 0); } return k.mat; }
    }
}
