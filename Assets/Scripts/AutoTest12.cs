using System.Collections;
using UnityEngine;

namespace Voltaje
{
    public partial class AutoTest
    {
        /// Los cuchillos nuevos: se equipan, se mueven al inspeccionarlos y golpean.
        IEnumerator Filos()
        {
            var g = Game.I; g.mode = 0; g.SetMap(0); g.StartMatch(); var k = Cmd.None; Game.Puppet = f => f.isPlayer ? k : Cmd.None; while (g.state != Game.State.Fight) yield return null; var me = g.player; var foe = g.fighters.Find(f => f.bot);
            foreach (var id in Cuchillos.Ids)
            {
                int w = Weapons.BySlot[2].FindIndex(d => d.id == id); Check(id + " existe", w >= 0, ""); if (w < 0) continue;
                me.Revive(new Vector3(0, .05f, -20), 0); foe.Revive(new Vector3(0, .05f, -18.4f), 180); me.pitch = 45; me.loadout[2] = w; me.arms.Equip(me.loadout); me.arms.Select(2); yield return new WaitForSeconds(1); me.pitch = 0; me.yaw = 90; yield return new WaitForSeconds(.4f); yield return Shot("k_" + id);
                var h = Object.FindFirstObjectByType<Hands>(); Check(id + " en la mano", h, ""); if (!h) continue; h.Inspect(); yield return new WaitForSeconds(1.2f); yield return Shot("k_" + id + "_2"); Check(id + " inspecciona", h.Inspecting, ""); yield return new WaitForSeconds(.5f); yield return Shot("k_" + id + "_3");
                me.yaw = 0; me.pitch = 5; float hp = foe.hp; k.fire = true; yield return new WaitForSeconds(.45f); k.fire = false; Check(id + " golpea", foe.hp < hp, foe.hp + ""); yield return new WaitForSeconds(.5f);
            }
            // Los trajes nuevos, puestos, de frente.
            g.enabled = false; g.banner = g.sub = ""; foreach (var f in g.fighters) f.gameObject.SetActive(false); var cam = PlayerRig.I; cam.enabled = false; var c = new Vector3(-20, .05f, -20); var q = Quaternion.LookRotation(Vector3.right); var l = new System.Collections.Generic.List<Fighter>();
            foreach (var n in new[] { "Astronauta", "Vaquero", "Chef", "Vikingo", "Neón", "Cancha" })
            {
                var sk = Skins.Suits.Find(x => x.name == n); Check("traje " + n, sk != null, ""); if (sk == null) continue;
                var f = Fighter.Spawn(n, 0, false, Pal.Teal, Pal.C(Game.Suits[l.Count % 6]), sk.id); f.plain = true; f.remote = true; f.Revive(c + Vector3.right * 4 + q * Vector3.right * ((l.Count - 2.5f) * 1.5f), q.eulerAngles.y + 160); l.Add(f);
            }
            cam.transform.position = c + Vector3.up * 1.5f; cam.transform.rotation = q * Quaternion.Euler(5, 0, 0); yield return new WaitForSeconds(.6f); yield return Shot("trajes_nuevos"); foreach (var f in l) Destroy(f.gameObject); cam.enabled = true; g.enabled = true;
            Game.Puppet = null;
        }
    }
}