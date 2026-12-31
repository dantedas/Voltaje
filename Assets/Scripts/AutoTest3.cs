using System.Collections;
using UnityEngine;

namespace Voltaje
{
    /// Prueba 26: techos que no se atraviesan y tienda de voltios.
    public partial class AutoTest
    {
        /// Salta contra las paredes desde debajo de cada techo y cuenta las veces que acaba encima.
        IEnumerator Techos(bool strict, int[] sum)
        {
            var g = Game.I; var me = g.player; Motor.Strict = strict; float half = Mathf.Min(Arena.I.edge.x, Arena.I.edge.y) - 2; const float dt = 1 / 60f; int k = 0; sum[0] = sum[1] = sum[2] = 0;
            for (float x = -half; x <= half; x += 2.3f) for (float z = -half; z <= half; z += 2.3f)
            {
                var o = new Vector3(x, 1, z); if (!Physics.Raycast(o, Vector3.up, out var top, 6, Lay.WorldMask) || top.distance < 1.3f || !Physics.Raycast(o, Vector3.down, out var fl, 1.3f, Lay.WorldMask) || Physics.CheckCapsule(fl.point + Vector3.up * .5f, fl.point + Vector3.up * 1.4f, .4f, Lay.WorldMask)) continue; sum[2]++;
                for (int a = 0; a < 4; a++)
                {
                    me.Revive(fl.point + Vector3.up * .05f, a * 90); bool was = false; float lid = 99;
                    for (int i = 0; i < 80; i++)
                    {
                        me.motor.Tick(new Cmd { move = Vector2.up, jump = i % 16 == 8, slot = -1 }, a * 90, dt); bool up = me.motor.act == Act.Mantle; var q = me.transform.position;
                        if (up && !was) { sum[1]++; lid = Physics.Raycast(q + Vector3.up, Vector3.up, out var h, 6, Lay.WorldMask) ? h.point.y : 99; }
                        if (was && !up && q.y > lid - .05f) { sum[0]++; if (strict) Say("atraviesa en " + q); break; } was = up;
                    }
                }
                if (++k % 12 == 0) yield return null;
            }
        }

        /// Prueba 27: sala de exposicion y pantalla para elegir arma.
        IEnumerator Muestras()
        {
            var g = Game.I; g.autopilot = false; Shop.Lock = true; Menu.I.Tab(0); yield return new WaitForSecondsRealtime(.3f); yield return Shot("m_jugar"); Menu.I.Tab(2); yield return new WaitForSecondsRealtime(1.4f); yield return Shot("m_armas");
            g.EnterExpo(); var me = g.player; float t = 0; while (!Expo.I.Built && t < 20) { t += Time.unscaledDeltaTime; yield return null; } int want = Mathf.Min(10, Killers.All.Count) + Weapons.Count; want -= 4; /* los secretos no se exponen */ Check("exposicion llena", Expo.I.Count == want, Expo.I.Count + " de " + want + $" en {t:0.0} s");
            Game.Puppet = f => Cmd.None; IEnumerator Go(Vector3 at, float yaw, string n, float pitch = 4) { me = g.player; me.Revive(at, yaw); me.yaw = yaw; me.pitch = pitch; yield return new WaitForSecondsRealtime(.9f); yield return Shot(n); }
            yield return Go(new Vector3(18, .05f, -6), 90, "x_puerta", -4); yield return Go(new Vector3(28.5f, .05f, 1), 80, "x_general", 2); yield return Go(new Vector3(37, .05f, 12), 0, "x_principales", 4); yield return Go(new Vector3(37, .05f, -12), 180, "x_cuerpo", 4); yield return Go(new Vector3(56, .05f, 0), 90, "x_secundarias"); yield return Go(new Vector3(36, .05f, -8.6f), 10, "x_asesinos", 2); yield return Go(new Vector3(42, .05f, 10.8f), 185, "x_asesinos2", 2);
            float fps = 0; { int n = 0; float a = 0; while (a < 1) { a += Time.unscaledDeltaTime; n++; yield return null; } fps = n / a; } Check("va fluido", fps > 45, fps.ToString("0") + " fps");
            int hz = Weapons.BySlot[0].FindIndex(d => d.id == "horizonte"); var sp = Expo.WeaponSpot(0, hz, out _); yield return Go(sp + new Vector3(0, .05f, -2.1f), 0, "x_ficha", 6); Check("ficha del arma", Expo.Near, ""); Expo.I.Use(); yield return null; Check("probar sin comprar", me.arms.D.id == "horizonte" && Cfg.Loadout(0) == 0 && Shop.Coins == 300, me.arms.D.name);
            Game.Puppet = f => f.isPlayer ? new Cmd { slot = -1, fire = Time.frameCount % 12 < 6 } : Cmd.None; int am = me.arms.S.ammo; me.yaw = 90; me.pitch = 0; yield return new WaitForSecondsRealtime(.8f); Check("se dispara dentro", me.arms.S.ammo < am, am + " > " + me.arms.S.ammo); Game.Puppet = f => Cmd.None;
            Expo.I.Buy(); yield return null; Check("comprar en la sala", Cfg.Loadout(0) == hz && Shop.Coins == 100, Shop.Coins + ""); int gr = Weapons.BySlot[1].FindIndex(d => d.id == "gemelas"); yield return Go(Expo.WeaponSpot(1, gr, out _) + new Vector3(-2, .05f, 0), 90, "x_ficha2"); Expo.I.Use(); yield return null; bool had = me.arms.slots[1].d.id == "gemelas"; me.Revive(new Vector3(10, .05f, 0), 0); yield return new WaitForSecondsRealtime(.4f); Check("al salir devuelve la prestada", had && me.arms.slots[1].d.id == "chispa" && me.arms.slots[0].d.id == "horizonte", me.arms.slots[1].d.name);
            int bots = 0; foreach (var f in g.fighters) if (f.bot && f.transform.position.y > -.5f) bots++; Check("los bots siguen en la sala", bots == 6, bots + ""); g.ToMenu(); yield return null; Check("se recoge al salir", Expo.I.Count == 0, "");

            Game.Puppet = null; Picker.On = true; g.mode = 0; g.SetMap(0); g.StartMatch(); yield return new WaitForSecondsRealtime(1.6f); Check("sale la pantalla", Picker.Open && g.state == Game.State.Countdown && g.timer > 10, g.timer.ToString("0")); yield return Shot("e_principal"); Picker.I.Pick(Weapons.BySlot[0].FindIndex(d => d.id == "tormenta")); yield return new WaitForSecondsRealtime(1.2f); yield return Shot("e_sin_comprar"); Check("la que no es tuya no se pone", g.player.arms.slots[0].d.id == "horizonte", "");
            Picker.I.Pick(0); yield return null; Check("se pone al tocarla", g.player.arms.slots[0].d.id == "tandem" && Cfg.Loadout(0) == 0, ""); for (int s = 1; s < 4; s++) { Picker.I.Tab(s); yield return new WaitForSecondsRealtime(s == 3 ? 3.2f : 1.3f); yield return Shot("e_ranura" + s); }
            Picker.I.Ready(); yield return null; Check("listo", !Picker.Open && g.timer <= 3, g.timer.ToString("0.0")); t = 0; while (g.state == Game.State.Countdown && t < 6) { t += Time.unscaledDeltaTime; yield return null; } Check("empieza la ronda", g.state == Game.State.Fight && !Picker.Open, ""); yield return new WaitForSecondsRealtime(.4f); yield return Shot("e_ronda");
            foreach (int role in new[] { 1, 2 }) { Cfg.Part = role; g.mode = 4; g.map = 6; g.StartMatch(); yield return new WaitForSecondsRealtime(1.2f); Check(role == 1 ? "elegir asesino" : "elegir utilidad", Picker.Open, ""); if (role == 1) { Shop.Lock = false; Picker.I.PickKiller(1); yield return new WaitForSecondsRealtime(1.5f); Check("cambia de asesino", g.player.Role == 1 && g.player.member.look == 1 && Hunt.Killer == g.player && g.fighters.Count == 5, Killers.Get(1).name); } yield return Shot(role == 1 ? "e_asesino" : "e_presa"); Picker.I.Ready(); yield return new WaitForSecondsRealtime(3.5f); Check("empieza la caceria", g.state == Game.State.Fight, ""); yield return Shot("e_caza" + role); }
            Picker.On = false; g.ToMenu();
        }

        IEnumerator Tienda()
        {
            var g = Game.I; g.autopilot = false; int bad = 0, all = 0; var n = new int[3];
            for (int m = 0; m < Arena.Names.Length; m++)
            {
                g.mode = m >= Arena.Big0 ? 4 : 0; g.SetMap(m); g.StartMatch(); g.enabled = false; foreach (var f in g.fighters) f.brain = null; g.state = Game.State.Fight; yield return null; yield return new WaitForFixedUpdate();
                yield return Techos(false, n); int before = n[0]; yield return Techos(true, n); bad += n[0]; all += before; Say($"{Arena.Names[m]}: antes {before}, ahora {n[0]}, agarres {n[1]}, puntos {n[2]}");
            }
            Check("el fallo de los techos se reproduce sin el arreglo", all > 0, all + " veces"); Check("ningun techo se atraviesa", bad == 0, bad + " veces");
            g.enabled = true; g.ToMenu(); Shop.Lock = true; yield return null;

            Check("regalo", Shop.Coins == Shop.Welcome, Shop.Coins + ""); var arm = Weapons.BySlot[0].Find(d => d.id == "horizonte"); var big = Weapons.BySlot[0].Find(d => d.id == "tormenta"); var kil = Killers.All.Find(q => q.name == "La Viuda");
            Check("cerradas", !Shop.Has(arm) && !Shop.Has(kil) && Shop.Has(Weapons.BySlot[0][0]) && Shop.Has(Killers.All[0]) && Shop.Has(Skins.Suit(Cfg.SuitSkin)), ""); Check("sin dinero no compra", !Shop.Buy(big) && !Shop.Has(big) && Shop.Coins == 300, "");
            Menu.I.Tab(2); yield return new WaitForSecondsRealtime(.3f); yield return Shot("t_armas"); Check("compra un arma", Shop.Buy(arm) && Shop.Has(arm) && Shop.Coins == 100, Shop.Coins + ""); Check("no cobra dos veces", Shop.Buy(arm) && Shop.Coins == 100, "");
            var fl = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; void Set(string f, object v) => typeof(Menu).GetField(f, fl).SetValue(Menu.I, v); void Draw() => typeof(Menu).GetMethod("Draw", fl).Invoke(Menu.I, null);
            Set("infoIdx", Weapons.BySlot[0].IndexOf(big)); Draw(); yield return new WaitForSecondsRealtime(.3f); yield return Shot("t_faltan"); Shop.Earn(900);
            Set("infoIdx", Weapons.BySlot[0].IndexOf(big)); Draw(); yield return new WaitForSecondsRealtime(.3f); yield return Shot("t_comprar"); Menu.I.Tab(3); Set("suitPage", 2); Set("tryKiller", Killers.All.IndexOf(kil)); Draw(); yield return new WaitForSecondsRealtime(.5f); yield return Shot("t_asesino");
            Check("compra un asesino", Shop.Buy(kil) && Shop.Has(kil) && Shop.Coins == 200, Shop.Coins + ""); Set("suitPage", 0); Set("tryKiller", -1); Set("trySuit", Skins.Survivor0 + 4); Draw(); yield return new WaitForSecondsRealtime(.5f); yield return Shot("t_traje"); Check("compra un traje", Shop.Buy(Skins.Suit(Skins.Survivor0 + 4)) && Shop.Coins == 50, Shop.Coins + ""); Set("suitPage", 1); Set("trySuit", -1); Draw(); yield return new WaitForSecondsRealtime(.5f); yield return Shot("t_colores");

            g.mode = 0; g.SetMap(0); g.StartMatch(); foreach (var f in g.fighters) f.brain = null; g.SetPhase(Game.State.Fight, 0); int c0 = Shop.Coins; Shop.match = 0; var foe = g.fighters[1]; foe.shield = 0; foe.Damage(900, g.player, foe.Chest, true, "Tándem", Vector3.forward); yield return new WaitForSecondsRealtime(.3f); yield return Shot("t_baja");
            Check("cobra la baja", Shop.Coins == c0 + Shop.Kill + Shop.Head, (Shop.Coins - c0) + ""); g.SetPhase(Game.State.MatchEnd, g.player.team); yield return new WaitForSecondsRealtime(.4f); yield return Shot("t_final"); Check("cobra la victoria", Shop.Coins == c0 + 15 + Shop.Played + Shop.Won, (Shop.Coins - c0) + ""); g.ToMenu();
        }
    }
}