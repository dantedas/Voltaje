using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Voltaje
{
    /// Sala de exposicion junto a la sala de espera: todas las armas y asesinos en 3D, para mirarlos, probarlos y comprarlos.
    public class Expo : MonoBehaviour
    {
        class Item { public Vector3 p; public WeaponDef d; public int slot, index, killer = -1; public Transform o, model; public Fighter body; public TextMesh tag; public float next; public bool Mine => d != null ? Shop.Has(d) : Shop.Has(Killers.Get(killer)); public int Price => d != null ? Shop.Price(d) : Shop.Price(Killers.Get(killer)); }
        public static Expo I; public const float Door = 26.5f; public static readonly Vector3 Entry = new Vector3(28.4f, .05f, -6);
        readonly List<Item> items = new List<Item>(); Transform root; Item near; bool trial, built; Coroutine work;
        RectTransform ui; Canvas canvas; Image panel; Text title, info, act;
        public static bool Near => I && I.near != null; public bool Built => built; public int Count => items.Count;
        /// Dentro se pueden probar las armas; en linea solo se miran y se compran.
        public static bool Free(Fighter f) => f.isPlayer && !Net.On && Game.I.InLobby && f.transform.position.x > Door;

        /// Quien dispara dentro de la sala puede matar a cualquiera; reaparecen solos.
        public static bool Live(Fighter from) => I && from && Free(from);
        /// Todos a los que se puede pegar: los de la partida y los asesinos expuestos.
        public static IEnumerable<Fighter> Targets() { foreach (var f in Game.I.fighters) yield return f; if (I) foreach (var q in I.items) if (q.body && q.body.gameObject.activeSelf) yield return q.body; }
        static void Stand(Item q, float yaw) { var f = q.body; f.Revive(q.p + Vector3.up * .36f, yaw); f.arms.slots[0] = new Arsenal.Slot { d = f.style.melee }; f.arms.Show(0); }

        void Awake()
        {
            I = this; ui = Ui.Root("Exposicion", 6, false, out canvas); var b = new Vector2(.5f, 0); panel = Ui.Box(ui, b, b, new Vector2(0, 236), new Vector2(980, 176), Pal.A(Pal.Ink, .84f), Ui.Cut); var m = new Vector2(.5f, 1);
            title = Ui.Label(panel.transform, m, m, new Vector2(0, -10), new Vector2(940, 48), "", 36, Pal.Cream, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic); info = Ui.Label(panel.transform, m, m, new Vector2(0, -58), new Vector2(940, 62), "", 23, Pal.Cream, TextAnchor.MiddleCenter, FontStyle.Normal); act = Ui.Label(panel.transform, m, m, new Vector2(0, -124), new Vector2(940, 42), "", 27, Pal.Gold); canvas.gameObject.SetActive(false);
        }

        // ---------- colocacion ----------
        public static Vector3 WeaponSpot(int slot, int i, out float yaw)
        {
            if (slot == 0) { yaw = 0; return new Vector3(28.8f + i * 2.42f, 0, 17.4f); }
            if (slot == 1) { yaw = 90; return new Vector3(62, 0, -12 + i * 4); }
            yaw = 180; return new Vector3(28.8f + (slot == 3 ? i + Weapons.Open(2) : i) * 2.42f, 0, -17.4f);
        }
        public static Vector3 KillerSpot(int i, out float yaw) { yaw = i % 2 == 0 ? 180 : 0; return new Vector3(33 + i / 2 * 6.2f, 0, i % 2 == 0 ? -3.2f : 5.2f); }

        void Clear() { if (work != null) StopCoroutine(work); work = null; foreach (var q in items) if (q.body) Destroy(q.body.gameObject); items.Clear(); if (root) Destroy(root.gameObject); root = null; near = null; built = false; }

        IEnumerator Fill()
        {
            root = new GameObject("Exposicion").transform; int n = 0;
            for (int i = 0; i < Killers.All.Count && i < 10; i++)
            {
                if (Killers.All[i].secret) continue; var q = new Item { killer = i, p = KillerSpot(i, out float yaw) }; items.Add(q); string nm = Killers.All[i].name; var f = q.body = Fighter.Spawn("expo " + nm, 1, false, Pal.Coral, Costumes.Cloth(nm), 0); f.plain = true; f.Monster(i); Stand(q, yaw);
                Sign.Put(root, q.p + Quaternion.Euler(0, yaw, 0) * new Vector3(0, .62f, 1.75f), yaw + 180, nm.ToUpperInvariant(), .3f, Pal.Cream); q.tag = Sign.Put(root, q.p + Quaternion.Euler(0, yaw, 0) * new Vector3(0, .34f, 1.75f), yaw + 180, "", .2f, Pal.Gold); yield return null;
            }
            for (int s = 0; s < 4; s++) for (int i = 0; i < Weapons.Open(s); i++)
            {
                var d = Weapons.BySlot[s][i]; var q = new Item { d = d, slot = s, index = i, p = WeaponSpot(s, i, out float yaw) }; items.Add(q); q.o = new GameObject(d.id).transform; q.o.SetParent(root, false); q.o.position = q.p; q.model = new GameObject("giro").transform; q.model.SetParent(q.o, false); q.model.localPosition = Vector3.up * 1.62f; Stage.Fit(d, q.model, s == 0 ? 1.85f : s == 2 ? 1.6f : s == 1 ? 1.15f : .75f, Cfg.ArmSkin(d.id), Lay.World);
                var face = Quaternion.Euler(0, yaw, 0) * Vector3.back; Sign.Put(q.o, face * .62f + Vector3.up * .72f, yaw, d.name.ToUpperInvariant(), .2f, Pal.Cream); q.tag = Sign.Put(q.o, face * .62f + Vector3.up * .47f, yaw, "", .16f, Pal.Gold); if (++n % 3 == 0) yield return null;
            }
            built = true; work = null; Tags();
        }
        void Tags() { foreach (var q in items) if (q.tag) { bool use = q.d != null ? Cfg.Loadout(q.slot) == q.index : Cfg.KillerLook == q.killer; q.tag.text = use ? "LO LLEVAS" : q.Mine ? "TUYO" : Shop.Say(q.Price).ToUpperInvariant(); q.tag.color = use ? Pal.Lime : q.Mine ? Pal.Teal : Pal.Gold; } }

        void Update()
        {
            var g = Game.I; var me = g.player; if (!g.InLobby || !me) { if (root) Clear(); near = null; trial = false; if (canvas.gameObject.activeSelf) canvas.gameObject.SetActive(false); Hud.I.touch.Show("use", false); Hud.I.touch.Show("buy", false); return; }
            Vector3 at = me.transform.position; bool inside = at.x > Door - 1; if (at.x > 8 && !root) work = StartCoroutine(Fill());
            if (trial && !inside) { trial = false; for (int s = 0; s < 4; s++) me.loadout[s] = Cfg.Loadout(s); me.arms.Equip(me.loadout); }
            foreach (var f in g.fighters) if (!f.alive && f.bot && !Net.On && (f.respawn -= Time.deltaTime) <= 0) f.Revive(Arena.I.spots[f.id * 3 % Arena.I.spots.Count] + Vector3.up * .05f, Random.value * 360);
            near = null; float best = 2.9f * 2.9f; foreach (var q in items)
            {
                Vector3 d = at - q.p; d.y = 0; float r = d.sqrMagnitude; if (r < best && at.y < 2) { best = r; near = q; } bool see = at.x > 14 && r < (Application.isMobilePlatform ? 20 * 20 : 42 * 42);
                if (q.o && q.o.gameObject.activeSelf != see) q.o.gameObject.SetActive(see); if (q.model && see) q.model.localRotation = Quaternion.Euler(0, Time.time * 40 + q.index * 37, 0);
                if (!q.body) continue; if (!q.body.alive) { if ((q.body.respawn -= Time.deltaTime) <= 0) { KillerSpot(q.killer, out float hy); Stand(q, hy); } continue; } if (q.body.gameObject.activeSelf != see) q.body.gameObject.SetActive(see); if (!see) continue;
                KillerSpot(q.killer, out float home); float goal = r < 90 && r > .5f ? home + Mathf.Clamp(Mathf.DeltaAngle(home, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), -70, 70) : home; q.body.yaw = Mathf.MoveTowardsAngle(q.body.yaw, goal, Time.deltaTime * 90); if (r < 24 && Time.time > q.next) { q.next = Time.time + 2.6f; q.body.arms.Fake(0); }
            }
            bool on = near != null && !g.paused; if (canvas.gameObject.activeSelf != on) canvas.gameObject.SetActive(on); var tc = Hud.I.touch; tc.Show("use", on && (near.Mine || near.d != null && !Net.On)); tc.Show("buy", on && !near.Mine); if (!on) return;
            bool mine = near.Mine; title.text = near.d != null ? near.d.name : Killers.Get(near.killer).name; info.text = near.d != null ? near.d.desc + "\n" + Menu.Stats(near.d) : Weapons.StyleOf(Killers.Get(near.killer).name).how;
            string use = near.d == null ? mine ? Cfg.KillerLook == near.killer ? "Es tu asesino" : (Cfg.Touch ? "PROBAR" : "E") + ": elegir" : "" : mine ? (Cfg.Touch ? "PROBAR" : "E") + ": llevar" : Net.On ? "" : (Cfg.Touch ? "PROBAR" : "E") + ": probar"; act.text = use + (mine ? "" : (use != "" ? "     ·     " : "") + (Shop.Coins >= near.Price ? (Cfg.Touch ? "COMPRAR" : "B") + ": comprar por " + Shop.Say(near.Price) : "Cuesta " + Shop.Say(near.Price) + ", te faltan " + Shop.Say(near.Price - Shop.Coins))); act.color = mine ? Pal.Lime : Pal.Gold;
            if (Cfg.Deaf || Hud.I.Typing) return; if (tc.Pressed("use") || !Cfg.Touch && Input.GetKeyDown(KeyCode.E)) Use(); else if (tc.Pressed("buy") || !Cfg.Touch && Input.GetKeyDown(KeyCode.B)) Buy();
        }

        public void Use()
        {
            var q = near; var me = Game.I.player; if (q == null || !me) return; bool mine = q.Mine; if (!mine && (q.d == null || Net.On)) { Sfx.Ui("deny"); return; }
            if (q.d == null) Cfg.KillerLook = q.killer;
            else
            {
                if (mine) Cfg.SetLoadout(q.slot, q.index); else trial = true; me.loadout[q.slot] = q.index;
                if (Net.On) Game.I.Relook(); else if (mine) me.member.load[q.slot] = q.index; me = Game.I.player; me.loadout[q.slot] = q.index; me.arms.Equip(me.loadout); if (q.slot < 3) me.arms.Select(q.slot);
            }
            Sfx.Ui("go"); Tags();
        }
        public void Buy() { var q = near; if (q == null || q.Mine) return; if (q.d != null ? Shop.Buy(q.d) : Shop.Buy(Killers.Get(q.killer))) { near = q; Use(); } }
    }
}