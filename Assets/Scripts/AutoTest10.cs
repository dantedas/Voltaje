using System.Collections;
using UnityEngine;

namespace Voltaje
{
    public partial class AutoTest
    {
        /// Conversar con un bot: texto, voz del bot y oído.
        IEnumerator Conversar()
        {
            float t = 0; while ((!Brain.I || !Brain.I.Ready || !Brain.I.Hearing) && t < 180) { yield return new WaitForSecondsRealtime(1); t++; }
            Check("IA lista", Brain.I && Brain.I.Ready, t + " s"); Check("oido listo", Brain.I && Brain.I.Hearing, ""); if (!Brain.I || !Brain.I.Ready) yield break;
            Banter.Voices = true; var g = Game.I; g.mode = 0; g.SetMap(0); g.StartMatch(); Game.Puppet = f => Cmd.None; while (g.state != Game.State.Fight) yield return null; var me = g.player; var foe = g.fighters.Find(f => f.bot); foe.persona = 0;
            foreach (var q in new[] { "hola, como te llamas?", "eres malisimo, manco", "cual es tu color favorito y por que?", "hoy estoy un poco triste" })
            {
                Brain.Last = ""; float a = Time.realtimeSinceStartup; Banter.Heard(me, q); while (Brain.Last == "" && Time.realtimeSinceStartup - a < 30) yield return null;
                Check("responde a " + q, Brain.Last != "", Brain.Last + "  (" + (Time.realtimeSinceStartup - a).ToString("0.0") + " s)");
                yield return new WaitForSecondsRealtime(2.5f); var talker = g.fighters.Find(f => f.bot && f.Mouth.clip && f.Mouth.clip.name == "ia"); if (talker) foe = talker; Check("con voz", talker, talker ? talker.nick : g.fighters.FindAll(f => f.bot).Count + " bots, Voces " + Banter.Voices);
            }
            var mouth = foe.Mouth.clip; if (mouth) { var d = new float[mouth.samples]; mouth.GetData(d, 0); var r = new float[(int)(d.Length * 16000L / mouth.frequency)]; for (int i = 0; i < r.Length; i++) r[i] = d[(int)((long)i * mouth.frequency / 16000)];
                string before = Brain.Last; Banter.LastText = ""; Brain.I.Hear(r); float a = Time.realtimeSinceStartup; while (!(me.said != null && me.said != "") && Time.realtimeSinceStartup - a < 30) yield return null; Check("oye lo hablado", me.said != null && me.said != "", "dije: " + before + " | oyo: " + me.said); }
            Game.Puppet = null;
        }
    }
}