using System.Collections;
using System.IO;
using UnityEngine;

namespace Voltaje
{
    public partial class AutoTest
    {
        /// El agua existe, se tiñe y se ve (foto sin ventana).
        IEnumerator Charca()
        {
            var g = Game.I; g.mode = 0; g.SetMap(0); g.StartMatch(); Game.Puppet = f => Cmd.None; while (g.state != Game.State.Fight) yield return null;
            var w = Agua.All.Find(a => a.depth < 1); Check("hay agua", w, Agua.All.Count + ""); if (!w) yield break;
            var me = g.player; var foe = g.fighters.Find(f => f.bot); var c0 = w.transform.position; c0.y = .05f; me.Revive(c0 - Vector3.forward * 4, 0); me.pitch = 25; foe.Revive(c0, 180); yield return new WaitForSeconds(.5f);
            Check("limpia al empezar", w.Amount < .001f, w.Amount + ""); Snap("agua_antes");
            Check("hay vidrios", Vidrio.All.Count > 1, Vidrio.All.Count + ""); if (Vidrio.All.Count > 1) { var v = Vidrio.All[0]; var t = v.transform; me.Revive(t.position + t.forward * 3 + Vector3.up * .05f, t.eulerAngles.y + 180); me.pitch = 0; yield return new WaitForSeconds(.4f); Snap("vidrio");
                Vidrio.Pierce(me.Eye, -t.forward, 10); yield return null; Check("se rompe a balazos", v.broken, "");
                v = Vidrio.All[1]; t = v.transform; foe.Revive(new Vector3(0, .05f, 16), 0); me.Revive(t.position + t.forward * 3 + Vector3.up * .05f, t.eulerAngles.y + 180); var run = Cmd.None; run.move = Vector2.up; Game.Puppet = f => f.isPlayer ? run : Cmd.None; yield return new WaitForSeconds(1.2f); Check("se rompe corriendo", v.broken, ""); Check("lo atraviesas", t.InverseTransformPoint(me.transform.position).z < 0, t.InverseTransformPoint(me.transform.position).z.ToString("0.0")); }
            me.Revive(c0 - Vector3.forward * 4, 0); me.pitch = 25; foe.Revive(c0, 180); Game.Puppet = f => Cmd.None; yield return new WaitForSeconds(.5f); foe.Damage(999, me, foe.Chest, false, "Erizo", Vector3.zero); yield return new WaitForSeconds(3);
            Check("se tiñe", w.Amount > .03f, w.Amount.ToString("0.000")); var cm = PlayerRig.I.GetComponentInChildren<Camera>(); if (!cm) cm = Camera.main; cm.transform.position = c0 + new Vector3(0, 4.5f, -7); cm.transform.LookAt(c0); Snap("agua_despues");
            Agua w2 = null; var with = new System.Collections.Generic.List<int>(); for (int i = Arena.Hall - 1; i >= 0; i--) { Arena.Load(i); yield return null; if (Agua.All.Exists(a => a.depth > 1)) with.Add(i); } Check("mapas con piscina", with.Count > 2, string.Join(",", with)); if (with.Count > 0) { Arena.Load(with[with.Count - 1]); yield return null; w2 = Agua.All.Find(a => a.depth > 1); } Check("hay piscina", w2, "");
            if (w2) { var at = w2.transform.position; var k = Cmd.None; Game.Puppet = f => f.isPlayer ? k : Cmd.None; me.Revive(new Vector3(at.x, .05f, at.z - 2), 0); me.pitch = 0; yield return new WaitForSeconds(1.5f);
                Check("flota", me.motor.Swimming && me.transform.position.y > .2f, me.transform.position.y.ToString("0.00")); Snap("flota");
                k.slide = true; yield return new WaitForSeconds(1.2f); Check("bucea", me.motor.Under, me.transform.position.y.ToString("0.00")); Snap("bucea"); k.slide = false;
                k.jump = true; yield return new WaitForSeconds(1.1f); k.move = Vector2.up; yield return new WaitForSeconds(1.2f); Check("sale de la piscina", !me.motor.Swimming, me.transform.position.ToString()); k = Cmd.None;
                me.Revive(new Vector3(at.x, .05f, at.z), 180); Cfg.Third = true; k.move = Vector2.up; yield return new WaitForSeconds(.5f); Snap("nada"); Cfg.Third = false; }
            Game.Puppet = null;
        }
        void Snap(string name)
        {
            var c = PlayerRig.I.GetComponentInChildren<Camera>(); if (!c) c = Camera.main; var rt = new RenderTexture(1280, 720, 24); var old = c.targetTexture;
            c.targetTexture = rt; c.Render(); RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes(dir + "/" + name + ".png", t.EncodeToPNG()); RenderTexture.active = null; c.targetTexture = old; rt.Release();
        }
    }
}