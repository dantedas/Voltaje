using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Habilidades propias de cada asesino: techo, embestida, salto, sigilo y miasma.
    public partial class Fighter
    {
        [System.NonSerialized] public Weapons.Style style = Weapons.StyleOf(""); [System.NonSerialized] public float darkT; public Robot Mech { get; private set; }
        /// Ojos apagados y sin un ruido, hasta que ataca.
        public bool Dark => darkT > 0 && alive;
        public bool Quiet => Role == 1 && (style.quiet || Dark);
        readonly List<Fighter> struck = new List<Fighter>();

        /// fake: lo hizo otro equipo; aqui solo se ve y se oye.
        public bool UsePower(WeaponDef d, bool fake)
        {
            Vector3 f = AimDir, flat = new Vector3(f.x, 0, f.z).normalized; switch (d.id)
            {
                case "techo":
                    if (fake) { Sfx.At("siseo", Chest, .5f, this); break; } if (motor.Roof(out float y)) { motor.Cling(y); Sfx.At("siseo", Chest, .5f, this); } else { motor.Fling(flat * 13 + Vector3.up * 9); struck.Clear(); Sfx.At("siseo", Chest, .7f, this); } break;
                case "embestida": struck.Clear(); if (!fake) motor.Charge(flat); Sfx.At("chirrido", Eye, .8f, this); if (Mech) Mech.Scream(); break;
                case "salto": struck.Clear(); if (!fake) motor.Fling(flat * 15.5f + Vector3.up * Mathf.Clamp(9.5f + f.y * 7, 7, 14)); Sfx.At("servo", Chest, .9f, this); Sfx.At("jump", Chest, .8f, this); break;
                case "cadena": return ThrowChain();
                case "sigilo": darkT = 6.5f; Sfx.At("siseo", Chest, .3f, this); break;
                case "miasma": Fx.I.SmokeCloud(transform.position + Vector3.up * .3f, 5); darkT = 3.5f; Sfx.At("smoke", Chest, .8f); break;
            }
            return true;
        }

        /// Se suelta del techo hacia donde mira.
        public void Pounce()
        {
            Vector3 f = AimDir; if (f.y > -.25f) f = new Vector3(f.x, -.25f, f.z).normalized; motor.Unhang(); motor.Fling(f * 19); struck.Clear(); Sfx.At("chirrido", Eye, .75f, this); if (Mech) Mech.Scream(); Net.SendShot(this, 3);
        }

        /// Solo en el equipo de quien lo maneja: el daño pasa por Damage y lo confirma el anfitrion.
        public void TickPower(float dt)
        {
            if (Role != 1 || style.power.kind != Kind.Power || !alive) return; var d = style.power;
            void Ram(float r, Vector3 push) { foreach (var t in Game.I.fighters) { if (!t.alive || t.team == team || struck.Contains(t)) continue; Vector3 to = t.Chest - (transform.position + Vector3.up * 1.1f); if (to.magnitude > r || Physics.Raycast(transform.position + Vector3.up * 1.1f, to.normalized, to.magnitude, Lay.WorldMask)) continue; struck.Add(t); t.Damage(d.dmg, this, t.Chest, false, d.name, push + to.normalized * 3); Sfx.At("crunch", t.Chest, .8f); } }
            if (d.id == "embestida" && motor.chargeT > 0) { int n = struck.Count; Ram(1.75f, motor.vel.normalized * 11 + Vector3.up * 5); if (struck.Count > n) motor.chargeT = Mathf.Min(motor.chargeT, .15f); }
            if (motor.pounce && motor.vel.y < 4) Ram(1.35f, motor.vel.normalized * 4);
            if (motor.Landed(dt)) { Ram(2.5f, Vector3.up * 3); Fx.I.Ring(transform.position + Vector3.up * .1f, Vector3.up, Pal.Steel, 2.6f); Sfx.At("paso_m", transform.position, 1); motor.landKick = .3f; }
        }
        /// Choca contra una pared a media embestida.
        public void Crash() { slowUntil = Time.time + .9f; Sfx.At("paso_m", Chest, 1); Fx.I.Sparks(Chest + Quaternion.Euler(0, yaw, 0) * Vector3.forward * .5f, Pal.Gold, 12); if (isPlayer) motor.landKick = .3f; }
    }
}