using System.Collections;
using UnityEngine;

namespace Voltaje
{
    /// Prueba 34: panel de dueño, voltios infinitos y bots de todo tipo en cada modo.
    public partial class AutoTest
    {
        /// Prueba 35: una captura de la mira de cada tipo, y que el circulo de la escopeta encierra los perdigones.
        IEnumerator Miras()
        {
            var g = Game.I; g.mode = 0; g.SetMap(0); g.StartMatch(); Game.Puppet = f => Cmd.None; while (g.state != Game.State.Fight) yield return null; g.timer = 9999; var me = g.player; var foe = g.fighters.Find(f => f != me); foe.Revive(new Vector3(20, .05f, 22), 0); me.Revive(new Vector3(-20, .05f, -22), 90); var seen = new System.Collections.Generic.HashSet<Reticle.Type>();
            for (int s = 0; s < 4; s++) for (int i = 0; i < Weapons.BySlot[s].Count; i++) { var d = Weapons.BySlot[s][i]; var t = Reticle.Of(d); if (!seen.Add(t)) continue; me.loadout[s] = i; me.arms.Equip(me.loadout); me.arms.slots[me.arms.cur] = new Arsenal.Slot { d = d, ammo = d.mag }; me.ShowWeapon(); me.pitch = 0; yield return new WaitForSecondsRealtime(.5f); yield return Shot("m_" + (int)t + "_" + d.id); }
            Check("tipos de mira", seen.Count == 10, seen.Count + ""); Game.Puppet = null; g.ToMenu();
        }

        IEnumerator Jefe()
        {
            var g = Game.I; Shop.Lock = true; Game.Puppet = null; Check("sin llave no hay panel", !Owner.On && !Owner.Enter("CLAVEFALSA123") && !Owner.On && Shop.Coins == Shop.Saved && Owner.Spawn(0, 1, true) == 0, ""); Check("llave de este equipo", true, Owner.KeyHere ? "encontrada y correcta" : "no hay"); Owner.Test = true; int saved = Shop.Saved; var dear = Killers.All.Find(k => !Shop.Has(k)); Check("voltios infinitos", Shop.Coins == Shop.Endless && Shop.Buy(dear) && Shop.Has(dear) && Shop.Saved == saved, Shop.Say(Shop.Coins));
            g.ToMenu(); yield return null; Menu.I.Tab(6); yield return null; yield return Shot("j_menu"); Check("en el menú no salen", Owner.Spawn(0, 1, true) == 0, ""); int all = 5 + Killers.All.Count;
            g.EnterLobby(); yield return new WaitForSecondsRealtime(.4f); int c0 = g.fighters.Count, n = Owner.SpawnAll(true); Check("todos en la sala", n == all && g.fighters.Count == c0 + all, n + ""); yield return new WaitForSecondsRealtime(3); yield return Shot("j_sala"); Check("quitarlos", Owner.Clear() == all && g.fighters.Count == c0, "");
            foreach (int mode in new[] { 0, 3 })
            {
                g.mode = mode; g.SetMap(0); g.StartMatch(); while (g.state != Game.State.Fight) yield return null; g.timer = 999; int f0 = g.fighters.Count; n = Owner.SpawnAll(true); foreach (var f in g.fighters) f.shield = 0; Check("modo " + Game.Modes[mode] + ": aparecen", n == all, n + ""); g.player.shield = 1.6f; yield return new WaitForSecondsRealtime(1); yield return Shot("j_modo" + mode); float t = 0, dealt = 0; bool chain = false; while (t < 14 && g.state == Game.State.Fight) { t += Time.deltaTime; if (g.player.alive) g.player.hp = 9999; dealt = 0; foreach (var f in g.fighters) if (f.boss) { dealt += f.dealt; chain |= f.chain; } yield return null; } Check("los asesinos atacan", dealt > 0, dealt + " de daño" + (chain ? ", con cadena" : "")); yield return Shot("j_lucha" + mode);
                var ids = new System.Collections.Generic.HashSet<int>(); bool uniq = true; foreach (var f in g.fighters) uniq &= ids.Add(f.id); Check("números sin repetir", uniq, "");
            }
            g.mode = 0; g.StartMatch(); while (g.state != Game.State.Fight) yield return null; int team = g.player.team; Owner.Spawn(2, 3, false); Check("de mi equipo", g.fighters.FindAll(f => f.member.extra && f.team == team).Count == 3, ""); Owner.Clear();
            Cfg.Part = 2; g.mode = 4; g.SetMap(Arena.Big0); g.StartMatch(); while (g.state != Game.State.Fight) yield return null; g.timer = 9999; int k1 = g.fighters.FindAll(f => f.Role == 1).Count; Owner.Spawn(8, 2, true); Owner.Spawn(1, 2, true); Check("cacería con más asesinos", g.fighters.FindAll(f => f.Role == 1).Count == k1 + 2 && g.fighters.FindAll(f => f.Role == 2).Count >= 6, ""); yield return new WaitForSecondsRealtime(8); yield return Shot("j_caza"); g.Pause(true); Menu.I.Tab(6); yield return null; yield return Shot("j_panel"); g.Pause(false);
            Practice.Begin(false); yield return null; Practice.want = false; Owner.Spawn(6, 1, true); Owner.Spawn(4, 1, true); yield return new WaitForSecondsRealtime(9); Check("en la práctica atacan solo los añadidos", g.fighters.FindAll(f => f.dealt > 0 && !f.member.extra).Count == 0, ""); yield return Shot("j_practica"); Check("tope", Owner.Spawn(0, 99, true) <= Owner.Limit && g.fighters.Count == Owner.Limit, g.fighters.Count + ""); yield return new WaitForSecondsRealtime(3); g.ToMenu();
            Owner.Test = false; Menu.I.Tab(1); yield return null; yield return Shot("j_linea"); foreach (var b in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)) if (b.GetComponentInChildren<UnityEngine.UI.Text>().text.StartsWith("TÉRMINOS")) { b.onClick.Invoke(); break; } yield return null; yield return Shot("j_terminos"); Shop.Lock = false;
        }
    }
}