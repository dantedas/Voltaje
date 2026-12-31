using System.Collections;
using UnityEngine;

namespace Voltaje
{
    public partial class AutoTest
    {
        /// Agarrar, usar de escudo, lanzar, soltarse y los tres remates.
        IEnumerator Agarrar()
        {
            var g = Game.I; g.mode = 0; g.SetMap(0); g.StartMatch(); Cmd mine = Cmd.None, his = Cmd.None; Game.Puppet = f => f.isPlayer ? mine : his; while (g.state != Game.State.Fight) yield return null; var me = g.player; var foe = g.fighters.Find(f => f.bot); me.suitSkin = 0;
            IEnumerator Face(float d, float hp) { g.timer = 200; Agarre.Reset(me); Agarre.Reset(foe); me.Revive(new Vector3(0, .05f, -20), 0); foe.Revive(new Vector3(0, .05f, -20 + d), 180); me.shield = foe.shield = 0; foe.hp = hp; yield return new WaitForSeconds(.3f); } IEnumerator Press() { mine.grab = true; yield return null; mine.grab = false; yield return null; }
            yield return Face(3.5f, 200); yield return Press(); Check("lejos no agarra", !me.grab, ""); yield return Face(2.6f, 200); yield return Press(); Check("sano y a 2,6 m no", !me.grab, ""); yield return Face(2.6f, 60); yield return Press(); Check("debil a 2,6 m si", me.grab == foe && foe.heldBy == me, ""); yield return Face(1.5f, 200); yield return Shot("g_aviso"); yield return Press(); Check("de cerca si", me.grab == foe, "");
            yield return new WaitForSeconds(.6f); yield return Shot("g_mano"); mine.fire = true; yield return new WaitForSeconds(.5f); mine.fire = false; Check("disparo al agarrado", foe.hp < 200, foe.hp + ""); foe.hp = 200; mine.move = Vector2.up; yield return new WaitForSeconds(.5f); mine.move = Vector2.zero; Check("lo llevo conmigo", (foe.transform.position - me.transform.position).magnitude < 1.8f && me.transform.position.z > -18.6f, (foe.transform.position - me.transform.position).magnitude.ToString("0.0")); float mh = me.hp; me.Damage(30, foe, me.Chest, false, "Tándem", Vector3.zero); Check("agarrado no hiere", me.hp == mh, "");
            Cfg.Third = true; yield return new WaitForSeconds(.3f); yield return Shot("g_mano3"); Cfg.Third = false; Vector3 a = foe.transform.position; yield return Press(); yield return new WaitForSeconds(.45f); Check("lanzado", !me.grab && (foe.transform.position - a).magnitude > 3, (foe.transform.position - a).magnitude.ToString("0.0"));
            yield return Face(1.5f, 200); yield return Press(); int n = 0; while (me.grab && n < 40) { his.jump = true; yield return null; his.jump = false; yield return null; n++; } Check("se suelta a saltos", !me.grab && n < 15, n + ""); yield return Face(1.5f, 200); yield return Press(); yield return new WaitForSeconds(Agarre.Hold + .3f); Check("se suelta solo", !me.grab, "");
            Cfg.Gore = 2; for (int k = 0; k < 3; k++) { yield return Face(1.5f, 60); int kills = me.kills; yield return Press(); if (!me.grab) { Check("agarre para remate", false, ""); continue; } yield return new WaitForSeconds(.3f); Agarre.Order(me, foe, 3, k); float t = 0; while (me.finT > Agarre.FinLen * .34f && t < 4) { t += Time.unscaledDeltaTime; yield return null; } yield return Shot("g_remate" + k); t = 0; while (foe.alive && t < 6) { t += Time.unscaledDeltaTime; yield return null; } yield return new WaitForSecondsRealtime(.06f); yield return Shot("g_final" + k); Check("remate " + Agarre.Fins[k], !foe.alive && me.kills == kills + 1 && !me.grab, ""); yield return new WaitForSecondsRealtime(.3f); g.score[0] = g.score[1] = 0; float w = 0; while (g.state != Game.State.Fight && w < 14) { w += Time.unscaledDeltaTime; yield return null; } }
            Check("tiempo normal", Time.timeScale == 1, Time.timeScale + ""); foreach (var f in g.fighters) Check("cabeza " + f.nick, f.HeadT.localScale.x > .5f, "");
            yield return Face(2.6f, 200); me.pitch = 25; foe.face = 10; foe.Damage(999, me, foe.Chest, false, "Erizo", Vector3.zero); yield return new WaitForSeconds(1.6f); yield return Shot("g_huesos"); Game.Puppet = null;
        }
    }
}