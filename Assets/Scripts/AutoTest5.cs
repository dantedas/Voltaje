using System.Collections;
using UnityEngine;

namespace Voltaje
{
    /// Prueba 33: zona de practica.
    public partial class AutoTest
    {
        IEnumerator Practica()
        {
            var g = Game.I; Shop.Lock = true; int coins = Shop.Coins, l0 = Cfg.Loadout(0), kl = Cfg.KillerLook, suit = Cfg.SuitSkin; g.mode = 0; g.SetMap(3); WeaponDef paid = null; int pi = 0; for (int i = 0; i < Weapons.BySlot[0].Count; i++) if (!Shop.Has(Weapons.BySlot[0][i]) && !Weapons.BySlot[0][i].secret) { paid = Weapons.BySlot[0][i]; pi = i; } Check("hay armas de pago", paid != null, ""); Game.Puppet = null; g.ToMenu(); yield return null; yield return Shot("p_menu");
            foreach (bool beast in new[] { false, true })
            {
                string n = beast ? "asesino" : "disparos"; if (beast) { g.Pause(true); yield return null; yield return Shot("p_pausa"); } Practice.Begin(beast); yield return null; yield return null; yield return new WaitForSecondsRealtime(.6f); Check(n + ": panel abierto", Picker.Open, ""); yield return Shot("p_panel_" + n);
                var bots = g.fighters.FindAll(f => f.bot); Check(n + ": bots", bots.Count == Practice.Bots && g.state == Game.State.Fight, bots.Count + ""); if (!beast) { bool all = true; for (int s = 0; s < 4; s++) foreach (var d in Weapons.BySlot[s]) all &= d.secret || Shop.Has(d); Check("todas las armas gratis", all, ""); Picker.I.Tab(0); Picker.I.Pick(pi); yield return null; Check("lleva la de pago", g.player.arms.slots[0].d == paid, paid.name); }
                else for (int i = 0; i < Killers.All.Count; i++) { if (Killers.All[i].secret) continue; Picker.I.PickKiller(i); yield return null; yield return null; Check("asesino " + Killers.All[i].name, Shop.Has(Killers.All[i]) && g.player.member.look == i && g.player.Role == 1, ""); }
                if (beast) Picker.I.PickKiller(0); yield return null; Picker.I.Ready(); yield return new WaitForSecondsRealtime(.4f); Check(n + ": panel cerrado", !Picker.Open, ""); yield return Shot("p_" + n);
                var p0 = bots.ConvertAll(f => f.transform.position); var far = new float[bots.Count]; float t = 0; while (t < 6) { t += Time.deltaTime; for (int i = 0; i < far.Length; i++) far[i] = Mathf.Max(far[i], (bots[i].transform.position - p0[i]).magnitude); yield return null; }
                int still = 0, move = 0; for (int i = 0; i < far.Length; i++) if (Practice.Still(bots[i]) ? far[i] < .3f : far[i] > 2) { if (Practice.Still(bots[i])) still++; else move++; } Check(n + ": quietos y en marcha", still == 4 && move == 4, still + " y " + move); Check(n + ": no atacan", g.player.hp == Fighter.Max, "");
                foreach (bool st in new[] { true, false }) { var foe = bots.Find(f => f.alive && Practice.Still(f) == st); Vector3 dir = Quaternion.Euler(0, foe.yaw, 0) * Vector3.forward; if (UnityEngine.AI.NavMesh.SamplePosition(foe.transform.position + dir * 3, out var h, 3, -1)) g.player.motor.Teleport(h.position + Vector3.up * .05f); yield return Cazar(foe, 0, beast ? 1.6f : 4, n + (st ? " quieto" : " en marcha"), false); Game.Puppet = null; yield return new WaitForSecondsRealtime(3); Check(n + ": reaparece", foe.alive && foe.gameObject.activeSelf && foe.hp == Fighter.Max, ""); }
                g.player.Die(g.player, "Caída", false, Vector3.zero); yield return new WaitForSecondsRealtime(3); Check(n + ": yo reaparezco", g.player.alive, ""); if (!beast) { yield return Shot("p_tras"); }
            }
            Check("sigue la práctica", g.state == Game.State.Fight, ""); g.ToMenu(); yield return null; Check("no da voltios", Shop.Coins == coins, ""); Check("al salir, todo como antes", !Practice.On && Cfg.Loadout(0) == l0 && Cfg.KillerLook == kl && Cfg.SuitSkin == suit && !Shop.Has(paid) && g.mode == 0 && g.map == 3 && Arena.I.index == 3, $"{g.mode} {g.map} {Arena.I.index}");
            g.EnterLobby(); yield return new WaitForSecondsRealtime(.5f); Practice.Begin(false); yield return new WaitForSecondsRealtime(.5f); g.StartMatch(); yield return null; Check("de la práctica a una partida", !Practice.On && g.fighters.Count == 2 && !Shop.Has(paid), g.fighters.Count + ""); g.ToMenu(); Shop.Lock = false;
        }
    }
}