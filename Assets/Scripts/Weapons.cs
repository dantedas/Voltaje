using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    public enum Kind { Ray, Shot, Melee, Throw, Heal, Power }
    public enum Boom { None, Blast, Spring, Smoke }

    public class WeaponDef
    {
        public string id, name, desc;
        public int slot; // 0 principal, 1 secundaria, 2 cuerpo a cuerpo, 3 utilidad
        public Kind kind = Kind.Ray;
        public float dmg, head = 1.5f, rpm = 600, spread = 1, adsSpread = .2f, reload = 1.6f, range = 120, near = 25, recoil = 1, adsFov = .8f, speed = 1;
        public int mag = 30, pellets = 1, burst = 1, bounces;
        public bool secret, auto = true, scope, endless; // endless: no gasta balas ni recarga
        public float charge, projSpeed, projSize = .12f, projGrav, blast, fuse = 6, cooldown = 9, reach = 3;
        public Boom boom;
        public bool killer, stun, bare; public string anim = ""; /* bare: sin modelo en la mano */ public string cut = ""; // como hiere: tajo (parte), garra (abre), golpe (aplasta), sierra, punta
        public float arc = 42;
        public Color color = Pal.Gold;
        public float pitch = 1, len = .16f, thump = .5f; // sonido
        public float Dps => dmg * pellets * rpm / 60f;
    }

    public static class Weapons
    {
        public static readonly string[] SlotNames = { "PRINCIPAL", "SECUNDARIA", "CUERPO A CUERPO", "UTILIDAD" };
        public static readonly List<WeaponDef>[] BySlot = { new List<WeaponDef>(), new List<WeaponDef>(), new List<WeaponDef>(), new List<WeaponDef>() };

        // Solo del modo Asesino.
        public static readonly WeaponDef Axe = new WeaponDef { id = "tala", killer = true, cut = "tajo", arc = 48, slot = 2, name = "Hacha", kind = Kind.Melee, dmg = 70, rpm = 66, reach = 3.2f, mag = 0, speed = 1, color = Pal.Coral, pitch = .7f };
        public static readonly WeaponDef AxeThrow = new WeaponDef { id = "tala", killer = true, cut = "tajo", slot = 3, name = "Lanzar hacha", kind = Kind.Throw, dmg = 60, head = 1, projSpeed = 36, projSize = .17f, projGrav = 9, fuse = 4, mag = 1, cooldown = 3, speed = 1, color = Pal.Coral };
        public static readonly WeaponDef Machete = new WeaponDef { id = "machete", killer = true, cut = "tajo", arc = 46, slot = 2, name = "Machete", kind = Kind.Melee, dmg = 46, rpm = 96, reach = 2.9f, mag = 0, speed = 1, color = Pal.Coral, pitch = 1.1f };
        public static readonly WeaponDef Chain = new WeaponDef { id = "cadena", killer = true, bare = true, slot = 2, name = "Cadena", kind = Kind.Power, dmg = 15, head = 1, cooldown = 11, mag = 0, color = Pal.Coral };
        public static readonly WeaponDef Bat = new WeaponDef { id = "clavos", stun = true, cut = "golpe", arc = 50, slot = 2, name = "Garrote", kind = Kind.Melee, dmg = 0, rpm = 55, reach = 3.1f, mag = 0, speed = 1, color = Pal.Sand, pitch = .9f };
        // Cada asesino mata y se mueve a su manera.
        static WeaponDef Own(string id, string name, string cut, float dmg, float rpm, float reach, float arc, float speed, string anim, bool bare, float pitch) => new WeaponDef { id = id, killer = true, slot = 2, name = name, cut = cut, kind = Kind.Melee, dmg = dmg, rpm = rpm, reach = reach, arc = arc, mag = 0, speed = speed, anim = anim, bare = bare, color = Pal.Coral, pitch = pitch };
        static WeaponDef Trick(string id, string name, float dmg, float cool) => new WeaponDef { id = id, killer = true, bare = true, slot = 3, name = name, kind = Kind.Power, dmg = dmg, head = 1, cooldown = cool, mag = 0, color = Pal.Coral };
        public static readonly WeaponDef Talons = Own("zarpas", "Zarpas", "garra", 52, 96, 3.1f, 56, 1.05f, "Cuchillo", true, 1.1f), Hooks = Own("garfios", "Garfios", "garra", 60, 78, 3.2f, 58, 1.03f, "Cuchillo", true, .9f), Slam = Own("mazazo", "Mazazo", "golpe", 72, 60, 3.3f, 60, 1, "Asesino", true, .6f), Nails = Own("garras", "Uñas", "garra", 48, 108, 2.9f, 55, 1.07f, "Cuchillo", false, 1.5f), Scythe = Own("segadora", "Cosecha", "tajo", 66, 60, 3.9f, 74, 1.03f, "Guadana", false, .8f), Cleaver = Own("cuchilla", "Cuchilla", "tajo", 56, 88, 3.2f, 54, 1.04f, "Asesino", true, .85f), Scalpel = Own("colmillo", "Bisturí", "garra", 42, 128, 2.7f, 50, 1.08f, "Karambit", false, 1.8f);
        public static readonly WeaponDef Roof = Trick("techo", "Techo", 58, 7), Ram = Trick("embestida", "Embestida", 60, 9), Leap = Trick("salto", "Salto", 50, 7), Hush = Trick("sigilo", "Sigilo", 0, 13), Fog = Trick("miasma", "Miasma", 0, 13);
        public static readonly WeaponDef Saber = Own("machete", "Sable", "tajo", 60, 84, 3.4f, 58, 1.05f, "Asesino", false, 1.2f);
        static readonly WeaponDef[] Beasts = { Saber, Cleaver, Talons, Hooks, Slam, Nails, Scythe, Scalpel, Roof, Ram, Leap, Hush, Fog };
        /// quiet: no se le oye andar y el corazon avisa tarde.
        public class Style { public WeaponDef melee = Axe, power = AxeThrow; public bool quiet, chain; public string how = "Hacha que lanza, machete y cadena que atrae"; }
        static readonly Style Plain = new Style(); static readonly Dictionary<string, Style> styles = new Dictionary<string, Style> {
            { "Graznido", new Style { melee = Talons, power = Roof, how = "Zarpas · se pega al techo y cae encima" } }, { "Berrido", new Style { melee = Hooks, power = Ram, how = "Garfios · embiste con los cuernos" } }, { "Croador", new Style { melee = Slam, power = Leap, how = "Mazazos · da saltos enormes" } },
            { "Cascanueces", new Style { melee = Saber, power = Leap, how = "Sable de juguete · saltos de resorte" } }, { "Muñeca Rota", new Style { melee = Nails, power = Hush, quiet = true, how = "Uñas de porcelana · apaga los ojos y se esconde" } }, { Boiler.Id, new Style { melee = Cleaver, power = Ram, chain = true, how = "Cuchilla, cadena que atrae y embestida de vapor" } }, { "La Viuda", new Style { melee = Nails, power = Roof, quiet = true, how = "Uñas · silenciosa, camina por el techo" } }, { "Espantajo", new Style { melee = Scythe, power = Hush, quiet = true, how = "Guadaña · apaga los ojos y no hace ruido" } }, { "Doctor Peste", new Style { melee = Scalpel, power = Fog, quiet = true, how = "Bisturí · suelta niebla y desaparece" } } };
        public static Style StyleOf(string killer) => styles.TryGetValue(killer, out var k) ? k : Plain;
        static void Add(WeaponDef d) => BySlot[d.slot].Add(d);
        /// Cuantas armas de este hueco no son secretas; las secretas van siempre al final.
        public static int Open(int slot) => BySlot[slot].FindAll(d => !d.secret).Count;

        static Weapons()
        {
            // --- Principales ---
            Add(new WeaponDef { id = "tandem", name = "Tándem", desc = "Fusil equilibrado. Sirve para todo.", dmg = 17, rpm = 640, mag = 30, spread = 1.1f, recoil = .8f, near = 30, color = Pal.Gold });
            Add(new WeaponDef { id = "avispa", name = "Avispa", desc = "Subfusil ligero. Corres más con ella.", dmg = 11, rpm = 1000, mag = 36, spread = 2.1f, adsSpread = 1.1f, recoil = .5f, near = 13, range = 70, reload = 1.2f, speed = 1.08f, color = Pal.Lime, pitch = 1.5f, len = .1f, thump = .3f });
            Add(new WeaponDef { id = "trueno", name = "Trueno", desc = "Escopeta de corredera. En la cabeza mata de un tiro.", dmg = 10, pellets = 10, rpm = 75, mag = 6, auto = false, spread = 4.5f, adsSpread = 3.6f, near = 7, range = 40, head = 1.25f, reload = 1.9f, recoil = 4, color = Pal.Coral, pitch = .6f, len = .34f, thump = 1 });
            Add(new WeaponDef { id = "horizonte", name = "Horizonte", desc = "Francotirador con mira. Cabeza = baja.", dmg = 78, head = 2.6f, rpm = 48, mag = 5, auto = false, spread = 5, adsSpread = 0, near = 200, range = 250, reload = 2.3f, recoil = 5, adsFov = .3f, scope = true, speed = .95f, color = Pal.Teal, pitch = .75f, len = .5f, thump = 1 });
            Add(new WeaponDef { id = "tresillo", name = "Tresillo", desc = "Ráfagas de tres. Premia la puntería.", dmg = 18, rpm = 170, burst = 3, mag = 27, auto = false, spread = .7f, adsSpread = .1f, near = 40, recoil = 1, adsFov = .65f, color = Pal.Violet, pitch = 1.15f, len = .13f });
            Add(new WeaponDef { id = "yunque", name = "Yunque", desc = "Ametralladora pesada con cargador enorme.", dmg = 15, rpm = 760, mag = 90, spread = 2.4f, adsSpread = 1, near = 28, reload = 3.2f, recoil = .7f, speed = .88f, color = Pal.Coral, pitch = .8f, thump = .8f });
            Add(new WeaponDef { id = "cometa", name = "Cometa", desc = "Lanzacohetes. Úsalo también para volar.", kind = Kind.Shot, dmg = 92, rpm = 62, mag = 4, auto = false, spread = 0, adsSpread = 0, projSpeed = 38, projSize = .16f, boom = Boom.Blast, blast = 4.6f, reload = 2.4f, recoil = 4, speed = .94f, color = Pal.Coral, pitch = .5f, len = .45f, thump = 1 });
            Add(new WeaponDef { id = "aguja", name = "Aguja", desc = "Riel. Mantén para cargar y suelta un rayo.", dmg = 68, head = 1.6f, rpm = 70, mag = 6, charge = .4f, spread = 0, adsSpread = 0, near = 300, range = 300, reload = 2, recoil = 3, adsFov = .55f, color = Pal.Teal, pitch = 1.8f, len = .4f, thump = .7f });
            Add(new WeaponDef { id = "soplete", name = "Soplete", desc = "Haz continuo de corto alcance. No falla.", dmg = 6.2f, head = 1.1f, rpm = 1500, mag = 100, spread = 0, adsSpread = 0, near = 14, range = 17, reload = 2, recoil = .05f, speed = 1.03f, color = Pal.Gold, pitch = 2.3f, len = .05f, thump = .05f });
            Add(new WeaponDef { id = "rebote", name = "Rebote", desc = "Discos que rebotan en las paredes.", kind = Kind.Shot, dmg = 38, head = 1.4f, rpm = 175, mag = 9, projSpeed = 52, projSize = .2f, bounces = 4, fuse = 3, spread = .4f, adsSpread = .1f, reload = 1.7f, recoil = 1.5f, color = Pal.Lime, pitch = 1.9f, len = .2f, thump = .4f });
            Add(new WeaponDef { id = "colibri", name = "Colibrí", desc = "Ballesta de virotes veloces y silenciosos.", kind = Kind.Shot, dmg = 72, head = 1.7f, rpm = 62, mag = 1, auto = false, projSpeed = 95, projSize = .09f, projGrav = 7, spread = .3f, adsSpread = 0, reload = .75f, recoil = 2, adsFov = .55f, speed = 1.05f, color = Pal.Violet, pitch = 2.4f, len = .12f, thump = .5f });

            Add(new WeaponDef { id = "centella", name = "Centella", desc = "Fusil corto con el cargador atrás. Ágil y preciso.", dmg = 14, rpm = 860, mag = 32, spread = 1.5f, recoil = .65f, near = 24, reload = 1.75f, speed = 1.05f, color = Pal.Teal, pitch = 1.25f, len = .12f, thump = .45f });
            Add(new WeaponDef { id = "martillo", name = "Martillo", desc = "Fusil de tirador. Tres a la cabeza y adiós.", dmg = 44, head = 1.7f, rpm = 250, mag = 12, auto = false, spread = 1.6f, adsSpread = .04f, near = 80, range = 200, recoil = 2.6f, reload = 1.9f, adsFov = .5f, color = Pal.Sand, pitch = .85f, len = .28f, thump = .9f });
            Add(new WeaponDef { id = "tormenta", name = "Tormenta", desc = "Ametralladora de seis cañones. Lenta de llevar, imparable.", dmg = 9, rpm = 1500, mag = 150, spread = 3.4f, adsSpread = 2.2f, near = 20, range = 90, recoil = .4f, reload = 3.8f, speed = .8f, adsFov = .9f, color = Pal.Coral, pitch = 1.05f, len = .08f, thump = .6f });

            Add(new WeaponDef { id = "papelon", name = "Papelón", desc = "Francotirador de tubos de papel higiénico. ¡Balas infinitas!", dmg = 66, head = 2, rpm = 60, mag = 1, endless = true, auto = false, spread = 5, adsSpread = 0, near = 200, range = 250, recoil = 3, adsFov = .32f, scope = true, speed = 1.04f, color = Pal.Sand, pitch = 1.35f, len = .3f, thump = .9f });

            Add(new WeaponDef { id = "trencito", secret = true, name = "Trencito", desc = "¡Chu, chu! Lanza trenes de juguete que rebotan y estallan.", kind = Kind.Shot, dmg = 84, rpm = 95, mag = 5, auto = false, spread = .4f, adsSpread = 0, projSpeed = 34, projSize = .2f, projGrav = 9, bounces = 2, fuse = 2.4f, boom = Boom.Blast, blast = 4.4f, reload = 2, recoil = 3, color = Pal.Coral, pitch = 1.3f, len = .3f, thump = .8f });
            // --- Secundarias ---
            Add(new WeaponDef { id = "chispa", slot = 1, name = "Chispa", desc = "Pistola fiable de disparo rápido.", dmg = 22, rpm = 340, mag = 14, auto = false, spread = .8f, near = 22, reload = 1.1f, recoil = 1.1f, speed = 1.05f, color = Pal.Gold, pitch = 1.3f, len = .13f });
            Add(new WeaponDef { id = "sentencia", slot = 1, name = "Sentencia", desc = "Revólver pesado de seis tiros.", dmg = 46, head = 1.8f, rpm = 130, mag = 6, auto = false, spread = .7f, adsSpread = .05f, near = 35, reload = 1.7f, recoil = 3.4f, color = Pal.Coral, pitch = .8f, len = .3f, thump = .9f });
            Add(new WeaponDef { id = "gemelas", slot = 1, name = "Gemelas", desc = "Dos pistolas automáticas. Mucho plomo.", dmg = 10, rpm = 1050, mag = 40, spread = 2.9f, adsSpread = 2, near = 11, range = 60, reload = 1.6f, recoil = .5f, speed = 1.04f, color = Pal.Teal, pitch = 1.6f, len = .09f, thump = .3f });
            Add(new WeaponDef { id = "mordisco", slot = 1, name = "Mordisco", desc = "Dos cañones. En la cabeza mata de un tiro.", dmg = 9, pellets = 12, rpm = 220, mag = 2, auto = false, spread = 7, adsSpread = 6, near = 5, range = 26, head = 1.2f, reload = 1.35f, recoil = 5, color = Pal.Lime, pitch = .65f, len = .3f, thump = 1 });
            Add(new WeaponDef { id = "canica", slot = 1, name = "Canica", desc = "Lanzagranadas que botan antes de estallar.", kind = Kind.Shot, dmg = 70, rpm = 100, mag = 4, auto = false, projSpeed = 27, projSize = .17f, projGrav = 20, bounces = 3, fuse = 1.5f, boom = Boom.Blast, blast = 4, spread = 0, adsSpread = 0, reload = 2, recoil = 2, color = Pal.Violet, pitch = .9f, len = .16f, thump = 1 });

            Add(new WeaponDef { id = "relampago", slot = 1, name = "Relámpago", desc = "Pistola ametralladora de bolsillo.", dmg = 11, rpm = 1150, mag = 26, spread = 2.4f, adsSpread = 1.4f, near = 12, range = 60, reload = 1.25f, recoil = .6f, speed = 1.06f, color = Pal.Lime, pitch = 1.7f, len = .08f, thump = .3f });
            Add(new WeaponDef { id = "bengala", slot = 1, name = "Bengala", desc = "Lanza bengalas que revientan al tocar.", kind = Kind.Shot, dmg = 58, rpm = 70, mag = 1, auto = false, projSpeed = 58, projSize = .11f, projGrav = 6, boom = Boom.Blast, blast = 2.6f, spread = 0, adsSpread = 0, reload = 1, recoil = 2.4f, speed = 1.08f, color = Pal.Coral, pitch = 1.1f, len = .22f, thump = .6f });

            Add(new WeaponDef { id = "dardita", secret = true, slot = 1, name = "Dardita", desc = "Pistola de dardos de espuma. Parece broma hasta que te da.", kind = Kind.Shot, dmg = 30, head = 1.6f, rpm = 420, mag = 18, projSpeed = 78, projSize = .1f, projGrav = 4, fuse = 3, spread = .9f, adsSpread = .2f, reload = 1.1f, recoil = .7f, speed = 1.08f, color = Pal.Gold, pitch = 2.1f, len = .09f, thump = .3f });
            // --- Cuerpo a cuerpo ---
            Add(new WeaponDef { id = "filo", cut = "tajo", slot = 2, name = "Filo", desc = "Hoja larga. Te lanza hacia delante.", kind = Kind.Melee, dmg = 50, rpm = 110, reach = 3.5f, mag = 0, speed = 1.12f, color = Pal.Teal, pitch = 1.4f });
            Add(new WeaponDef { id = "mazo", cut = "golpe", slot = 2, name = "Mazo", desc = "Lento, pero manda a volar a cualquiera.", kind = Kind.Melee, dmg = 80, rpm = 62, reach = 3.2f, mag = 0, speed = 1.04f, color = Pal.Coral, pitch = .7f });
            Add(new WeaponDef { id = "garras", cut = "garra", slot = 2, name = "Garras", desc = "Golpes rapidísimos y máxima velocidad.", kind = Kind.Melee, dmg = 25, rpm = 250, reach = 2.7f, mag = 0, speed = 1.18f, color = Pal.Lime, pitch = 2 });

            Add(new WeaponDef { id = "segadora", cut = "tajo", arc = 80, slot = 2, name = "Segadora", desc = "Guadaña de barrido enorme. Parte a varios por la mitad.", kind = Kind.Melee, dmg = 65, rpm = 72, reach = 4.2f, mag = 0, speed = 1.05f, color = Pal.Violet, pitch = .8f });
            Add(new WeaponDef { id = "colmillo", cut = "garra", slot = 2, name = "Colmillo", desc = "Karambit curvo. Tajos relámpago que abren en canal.", kind = Kind.Melee, dmg = 32, rpm = 215, reach = 2.6f, mag = 0, speed = 1.2f, color = Pal.Coral, pitch = 1.9f });
            Add(new WeaponDef { id = "tala", cut = "tajo", slot = 2, name = "Tala", desc = "Hacha de leñador. Arranca miembros de un golpe.", kind = Kind.Melee, dmg = 70, rpm = 80, reach = 3, mag = 0, speed = 1.06f, color = Pal.Gold, pitch = .8f });
            Add(new WeaponDef { id = "susurro", cut = "tajo", arc = 50, slot = 2, name = "Susurro", desc = "Katana ligera. Rápida, larga y silenciosa.", kind = Kind.Melee, dmg = 42, rpm = 145, reach = 3.6f, mag = 0, speed = 1.14f, color = Pal.Lime, pitch = 1.7f });
            Add(new WeaponDef { id = "rugido", cut = "sierra", slot = 2, name = "Rugido", desc = "Motosierra. Mantén pulsado y no dejes nada entero.", kind = Kind.Melee, dmg = 13, rpm = 600, reach = 2.9f, mag = 0, speed = 1.02f, color = Pal.Coral });
            Add(new WeaponDef { id = "aguijon", cut = "punta", arc = 22, slot = 2, name = "Aguijón", desc = "Lanza. El mayor alcance, si aciertas la estocada.", kind = Kind.Melee, dmg = 58, rpm = 95, reach = 5, mag = 0, speed = 1.08f, color = Pal.Teal, pitch = 1.3f });
            Add(new WeaponDef { id = "clavos", cut = "golpe", slot = 2, name = "Clavos", desc = "Bate con clavos. Revienta cabezas y lanza lejos.", kind = Kind.Melee, dmg = 55, rpm = 100, reach = 3, mag = 0, speed = 1.1f, color = Pal.Sand, pitch = .9f });

            void Blade(string id, string name, string desc, float dmg, float rpm, float reach, string anim, string cut, int color, float pitch) => Add(new WeaponDef { id = id, cut = cut, anim = anim, slot = 2, name = name, desc = desc + " Pulsa I para inspeccionarlo.", kind = Kind.Melee, dmg = dmg, rpm = rpm, reach = reach, mag = 0, speed = 1.18f, color = Pal.C(color), pitch = pitch });
            Blade("prisma", "Prisma", "Daga de energía que abre sus alas.", 40, 140, 3, "Espada", "tajo", 0x9B5CFF, 1.7f);
            Blade("polilla", "Polilla", "Navaja de abanico que no para de girar.", 34, 180, 2.8f, "Espada", "punta", 0xA6E22E, 2);
            Blade("carmesi", "Carmesí", "Daga roja con anilla: lánzala al aire.", 44, 130, 3.1f, "Espada", "punta", 0xB0182A, 1.5f);
            Blade("trueno_puno", "Puño Trueno", "Guantelete pesado con núcleo eléctrico.", 62, 85, 2.6f, "Cuchillo", "golpe", 0x35D6FF, .8f);
            Blade("medialuna", "Media Luna", "Hoja curva que gira en el dedo.", 33, 200, 2.7f, "Espada", "garra", 0x2FE0C0, 1.9f);
            Add(new WeaponDef { id = "chillon", secret = true, cut = "golpe", arc = 60, slot = 2, name = "Chillón", desc = "Martillo de juguete gigante. Manda a volar a cualquiera.", kind = Kind.Melee, dmg = 78, rpm = 84, reach = 3.5f, mag = 0, speed = 1.12f, color = Pal.Coral, pitch = 1.8f });
            // --- Utilidades ---
            Add(new WeaponDef { id = "erizo", slot = 3, name = "Erizo", desc = "Granada explosiva clásica.", kind = Kind.Throw, dmg = 85, projSpeed = 24, projSize = .16f, projGrav = 22, bounces = 5, fuse = 1.6f, boom = Boom.Blast, blast = 5.2f, mag = 1, cooldown = 9, color = Pal.Coral });
            Add(new WeaponDef { id = "resorte", slot = 3, name = "Resorte", desc = "Onda que lanza a todos por los aires. A ti también.", kind = Kind.Throw, dmg = 12, projSpeed = 30, projSize = .16f, projGrav = 22, fuse = 2, boom = Boom.Spring, blast = 6, mag = 1, cooldown = 6, color = Pal.Lime });
            Add(new WeaponDef { id = "niebla", slot = 3, name = "Niebla", desc = "Cortina de humo. Los bots tampoco ven.", kind = Kind.Throw, projSpeed = 24, projSize = .16f, projGrav = 22, bounces = 2, fuse = 1.1f, boom = Boom.Smoke, blast = 5, mag = 1, cooldown = 12, color = Pal.Steel });
            Add(new WeaponDef { id = "pulso", slot = 3, name = "Pulso", desc = "Recupera media vida al instante.", kind = Kind.Heal, dmg = 100, mag = 1, cooldown = 13, color = Pal.Teal });
        }

        public static WeaponDef Get(int slot, int i) => BySlot[slot][Mathf.Clamp(i, 0, BySlot[slot].Count - 1)];
        public static WeaponDef ByName(string n) { if (n == Axe.name) return Axe; if (n == AxeThrow.name) return AxeThrow; if (n == Bat.name) return Bat; if (n == Machete.name) return Machete; if (n == Chain.name) return Chain; foreach (var d in Beasts) if (d.name == n) return d; foreach (var l in BySlot) foreach (var d in l) if (d.name == n) return d; return null; }
        public static int Count { get { int n = 0; foreach (var l in BySlot) n += l.Count; return n; } }

        /// Construye el modelo del arma. El cañon mira a +Z; devuelve la punta.
        public static Transform Build(WeaponDef d, Transform parent, bool shadow, int skin = 0)
        {
            if (d.bare) { var no = new GameObject("punta").transform; no.SetParent(parent, false); no.localPosition = Vector3.forward * .3f; return no; } if (d.slot < 3 || d.killer) return Guns.Build(d, parent, shadow, skin);
            Color ink = Pal.C(0x2B3A47), mid = Pal.Steel, ac = d.color;
            Transform r = parent;
            void P(float x, float y, float z, float w, float h, float l, Color c, float rx = 0, float ry = 0, float rz = 0, float em = 0)
                => Geo.Make("pieza", Geo.Box(new Vector3(w, h, l), .008f), em > 0 ? Mats.Solid(c, 0, em) : Anatomy.Metal(Tone(c)), r, new Vector3(x, y, z), new Vector3(rx, ry, rz), Vector3.one, shadow);
            void T(float x, float y, float z, float rad, float l, Color c, float em = 0, float rx = 0)
                => Geo.Make("tubo", Geo.Tube(), em > 0 ? Mats.Solid(c, 0, em) : Anatomy.Metal(Tone(c)), r, new Vector3(x, y, z), new Vector3(rx, 0, 0), new Vector3(rad * 2, rad * 2, l), shadow);
            // Colores de acabado real: pintura gastada sobre metal.
            Color Tone(Color c) => Color.Lerp(c, new Color(.2f, .21f, .22f), c == ink || c == mid ? .25f : .3f);
            float tip = .6f;

            switch (d.id)
            {
                case "erizo":
                    Geo.Make("bola", Geo.Sphere(), Mats.Solid(ink), r, Vector3.zero, Vector3.zero, Vector3.one * .16f, shadow); for (int i = 0; i < 6; i++) P(0, 0, 0, .19f, .025f, .025f, ac, 0, i * 60, i * 47, .3f); tip = .1f; break;
                case "resorte":
                    for (int i = 0; i < 4; i++) T(0, -.06f + i * .04f, 0, .07f - (i % 2) * .015f, .025f, i % 2 == 0 ? ac : ink, .2f, 90); tip = .1f; break;
                case "niebla":
                    T(0, 0, 0, .055f, .18f, Pal.Cream, 0, 90); T(0, .07f, 0, .06f, .03f, mid, 0, 90); T(0, 0, 0, .058f, .03f, Pal.Violet, 0, 90); tip = .1f; break;
                case "pulso":
                    P(0, 0, 0, .15f, .1f, .06f, Pal.Cream); P(0, 0, .035f, .08f, .022f, .012f, ac, 0, 0, 0, 1); P(0, 0, .035f, .022f, .07f, .012f, ac, 0, 0, 0, 1); tip = .1f; break;
            }
            var e = new GameObject("punta").transform;
            e.SetParent(parent, false);
            e.localPosition = new Vector3(0, .02f, tip);
            return e;
        }
    }

    /// Las cuatro armas que lleva un luchador y la logica de disparo.
    public class Arsenal : MonoBehaviour
    {
        public class Slot { public WeaponDef d; public int ammo; public float cool; }

        public Slot[] slots = new Slot[4];
        public int cur, last;
        public float reloadLeft, charge, heat, switchLeft, aim;
        public System.Action<WeaponDef> onFire;

        Fighter me;
        float next, burstNext;
        int burst;
        bool quick, held, chargeShot;

        public WeaponDef D => slots[cur].d;
        public Slot S => slots[cur];
        public bool Busy => reloadLeft > 0 || switchLeft > 0;
        public float Spread => (Mathf.Lerp(D.spread, D.adsSpread, aim) + heat * (1 - aim * .5f)) * (me.motor.sliding ? .8f : 1);

        void Awake() => me = GetComponent<Fighter>();

        public void Equip(int[] pick)
        {
            for (int i = 0; i < 4; i++)
            {
                var d = Weapons.Get(i, pick[i]);
                slots[i] = new Slot { d = d, ammo = d.mag };
            }
            cur = 0; last = 1; void Only(int i, WeaponDef d) => slots[i] = d == null ? null : new Slot { d = d, ammo = d.mag };
            if (me.Role == 1) { Only(0, me.style.melee); Only(1, null); Only(2, null); Only(3, me.style.power); last = 0; if (me.style.chain) Only(2, Weapons.Chain); if (me.style.power == Weapons.AxeThrow) { Only(1, Weapons.Machete); Only(2, Weapons.Chain); last = 1; } }
            else if (me.Role == 2) { Only(0, null); Only(1, null); Only(2, Weapons.Bat); if (slots[3].d.boom == Boom.Blast) Only(3, Weapons.Get(3, 1)); cur = last = 2; }
            reloadLeft = charge = heat = aim = 0; switchLeft = .2f; burst = 0; quick = false; next = 0;
            me.ShowWeapon();
        }

        public void Select(int i)
        {
            if (i == cur || i < 0 || i > 3 || slots[i] == null) return;
            if (slots[i].d.kind == Kind.Power) { if (me.motor.ceil) { if (me.motor.Firm) me.Pounce(); return; } if (slots[i].cool > 0 || me.stun > 0 || !me.UsePower(slots[i].d, false)) { if (me.isPlayer) Sfx.Ui("deny"); return; } slots[i].cool = slots[i].d.cooldown; Net.SendShot(me, i); return; }
            if (i == 3 && slots[3].d.killer && me.axe) { if (!me.remote) me.axe.Recall(); return; } // el mismo boton llama al hacha
            if (!me.Can(slots[i].d)) { if (me.isPlayer) Sfx.Ui("deny"); return; }
            if (i == 3 && slots[3].cool > 0) { if (me.isPlayer) Sfx.Ui("deny"); return; }
            if (quick && i == last) quick = false;
            if (cur != 3) last = cur;
            cur = i;
            reloadLeft = 0; charge = 0; burst = 0; heat = 0;
            switchLeft = i == 3 ? .08f : .18f;
            next = 0;
            quick = i == 3; // la utilidad se lanza sola y vuelves al arma anterior
            Sfx.At("swap", me.Eye, .35f, me);
            me.ShowWeapon();
        }

        /// Al perder un brazo suelta lo que ya no puede sujetar.
        public void Fix()
        {
            if (me.Can(D)) { me.ShowWeapon(); return; } quick = false; foreach (int i in new[] { 1, 2, 0 }) if (slots[i] != null && me.Can(slots[i].d)) { last = i; if (me.remote) Show(i); else Select(i); return; }
        }

        public void Tick(Cmd c, float dt)
        {
            if (me.motor.Swimming) c.fire = c.aim = c.reload = false;
            foreach (var s in slots) if (s != null && s.cool > 0) { s.cool -= dt; if (s.cool <= 0) s.ammo = s.d.mag; }
            me.TickPower(dt); if (c.slot >= 0) Select(c.slot);
            var d = D;
            next -= dt; switchLeft -= dt; burstNext -= dt;
            heat = Mathf.MoveTowards(heat, 0, dt * 6);
            bool gun = d.kind == Kind.Ray || d.kind == Kind.Shot;
            aim = Mathf.MoveTowards(aim, c.aim && gun && reloadLeft <= 0 ? 1 : 0, dt * 7);
            me.motor.speedMul = me.Pace * d.speed * Mathf.Lerp(1, d.scope ? .6f : .82f, aim);

            bool pressed = c.fire && !held;
            held = c.fire;
            if (switchLeft > 0) return;

            if (quick) { Shoot(); quick = false; Select(last); return; } if (me.axe && d == Weapons.Axe) return; // sin hacha en la mano no hay golpe

            if (reloadLeft > 0)
            {
                reloadLeft -= dt;
                if (reloadLeft <= 0) S.ammo = d.mag;
                return;
            }
            if (gun && (S.ammo <= 0 && burst == 0 || c.reload && S.ammo < d.mag)) { StartReload(); return; }

            if (burst > 0)
            {
                if (burstNext <= 0) { Shoot(); burst--; burstNext = .055f; if (S.ammo <= 0) burst = 0; }
                return;
            }

            if (d.charge > 0)
            {
                if (c.fire && next <= 0)
                {
                    if (charge == 0) Sfx.At("charge", me.Eye, .5f, me);
                    charge += dt;
                    if (charge >= d.charge) { Shoot(); charge = 0; next = 60f / d.rpm; }
                }
                else charge = 0;
                return;
            }

            if (next <= 0 && (d.auto || d.kind == Kind.Melee ? c.fire : pressed || c.fire && me.holdFire))
            {
                next = 60f / d.rpm;
                if (d.burst > 1) { burst = d.burst; burstNext = 0; }
                else Shoot();
            }
        }

        public void Show(int i) { if (i < 0 || i > 3 || slots[i] == null) return; cur = i; me.ShowWeapon(); }
        /// Disparo que llega de otro equipo: se ve y se oye, pero el daño lo calcula quien disparo.
        public void Fake(int i) { if (slots[i] == null) return; if (slots[i].d.kind == Kind.Power) { me.UsePower(slots[i].d, true); return; } if (cur != i) Show(i); if (D.mag > 0 && S.ammo <= 0) S.ammo = D.mag; Shoot(); }

        void StartReload()
        {
            reloadLeft = D.reload; charge = 0;
            Sfx.At("reload", me.Eye, .45f, me);
        }

        void Shoot()
        {
            var d = D;
            Vector3 o = me.Eye, f = me.AimDir;
            if (d.mag > 0 && !d.endless) S.ammo--; Net.SendShot(me, cur);
            if (d.slot == 3) S.cool = d.killer ? 0 : d.cooldown;
            onFire?.Invoke(d);
            me.OnShot(d);

            switch (d.kind)
            {
                case Kind.Ray:
                    Sfx.Shot(d, me);
                    float sp = Spread;
                    var hits = new Dictionary<Fighter, float>(); var heads = new HashSet<Fighter>(); var pts = new Dictionary<Fighter, Vector3>(); var crown = new Dictionary<Fighter, int>();
                    for (int i = 0; i < d.pellets; i++)
                    {
                        Vector3 dir = Cone(f, sp);
                        Vector3 end = o + dir * d.range;
                        bool struck = Fx.Trace(me, o, dir, d.range, 0, out var h); Vidrio.Pierce(o, dir, struck ? h.distance : d.range);
            if (struck)
                        {
                            end = h.point;
                            var t = h.collider.GetComponentInParent<Fighter>();
                            if (t)
                            {
                                bool hd = t.IsHead(h.point);
                                float fall = Mathf.Lerp(1, .45f, Mathf.InverseLerp(d.near, d.near * 2.2f, h.distance));
                                hits.TryGetValue(t, out float acc);
                                hits[t] = acc + d.dmg * fall * (hd ? d.head : 1);
                                if (hd) { heads.Add(t); crown.TryGetValue(t, out int c0); crown[t] = c0 + 1; }
                                pts[t] = h.point;
                            }
                            else Fx.I.Impact(h.point, h.normal, d.color);
                        }
                        Gore.I.Shoot(o, dir, (end - o).magnitude, d.dmg);
                        Fx.I.Tracer(me.Muzzle, end, d.color, d.charge > 0 ? .07f : d.id == "soplete" ? .05f : .022f, d.charge > 0 ? .28f : .06f);
                    }
                    // Escopetas: apuntando a la cabeza, un solo tiro mata. Al asesino no.
                    if (d.pellets > 1) { Fighter eye = Fx.Trace(me, o, f, d.range, 0, out var eh) ? eh.collider.GetComponentInParent<Fighter>() : null; if (eye && !eye.IsHead(eh.point)) eye = null; foreach (var t in heads) if (t.Role != 1 && (t == eye || crown[t] >= d.pellets * .4f)) hits[t] = Mathf.Max(hits[t], Fighter.Max); }
                    foreach (var kv in hits) kv.Key.Damage(kv.Value, me, pts[kv.Key], heads.Contains(kv.Key), d.name, f * (d.pellets > 1 ? 4 : .6f));
                    if (d.id == "mordisco") me.motor.Push(-f * 9);
                    heat = Mathf.Min(heat + d.recoil * .35f, d.auto ? 2.2f : 1);
                    break;

                case Kind.Shot:
                    Sfx.Shot(d, me);
                    Projectile.Launch(me, d, o, Cone(f, Spread) * d.projSpeed);
                    break;

                case Kind.Throw:
                    Sfx.At("throw", o, .6f, me);
                    if (d.killer) { ThrownAxe.Launch(me, d, o, (f + Vector3.up * .02f).normalized * d.projSpeed + me.motor.vel * .35f); break; }
                    Projectile.Launch(me, d, o, (f + Vector3.up * .12f).normalized * d.projSpeed + me.motor.vel * .35f);
                    break;

                case Kind.Heal:
                    Sfx.At("heal", o, .7f, me);
                    me.hp = Mathf.Min(Fighter.Max, me.hp + d.dmg);
                    Fx.I.Ring(me.transform.position + Vector3.up * .9f, Vector3.up, d.color, 1.8f);
                    break;

                case Kind.Melee:
                    Sfx.At(d.cut == "sierra" ? "saw" : d.rpm < 105 ? "swingbig" : "swing", o, d.cut == "sierra" ? .45f : .7f, me);
                    if (d.id == "filo") me.motor.Push(new Vector3(f.x, 0, f.z).normalized * 7);
                    for (int k = -1; k <= 1; k++) Gore.I.Shoot(o, Quaternion.AngleAxis(k * d.arc * .3f, Vector3.up) * f, d.reach, d.dmg);
                    foreach (var t in new List<Fighter>(Expo.Targets()))
                    {
                        if (!t.alive || t == me || t.team == me.team && !Expo.Live(me)) continue;
                        Vector3 to = t.Chest - o;
                        if (to.magnitude > d.reach + .4f || Vector3.Angle(f, to) > (to.magnitude < 1.5f ? Mathf.Max(75, d.arc) : d.arc)) continue;
                        if (Physics.Raycast(o, to.normalized, to.magnitude, Lay.WorldMask)) continue;
                        bool blunt = d.cut == "golpe"; float hit = d.cut == "sierra" ? .4f : 3;
                        t.Damage(d.dmg, me, t.Chest, false, d.name, f * (blunt ? 14 : hit) + Vector3.up * (blunt ? 8 : 0));
                    }
                    break;
            }
        }

        static Vector3 Cone(Vector3 f, float deg)
        {
            if (deg <= 0) return f;
            Vector2 r = Random.insideUnitCircle * Mathf.Tan(deg * Mathf.Deg2Rad);
            var q = Quaternion.LookRotation(f);
            return (f + q * new Vector3(r.x, r.y, 0)).normalized;
        }
    }

    public class Projectile : MonoBehaviour
    {
        Fighter owner; WeaponDef d; Vector3 v; float life; int bounces; bool stuck; float trail;

        public static void Launch(Fighter owner, WeaponDef d, Vector3 pos, Vector3 vel)
        {
            var o = new GameObject("proyectil " + d.id);
            o.transform.SetParent(Game.I.transient, false);
            o.transform.position = pos;
            var p = o.AddComponent<Projectile>();
            p.owner = owner; p.d = d; p.v = vel; p.bounces = d.bounces;
            float s = d.projSize * 2;
            if (d.id == "cometa") { Geo.Pipe(o.transform, Vector3.zero, .09f, .45f, Pal.Cream); Geo.Pipe(o.transform, Vector3.forward * .25f, .07f, .12f, d.color, .8f); }
            else if (d.id == "colibri") Geo.Pipe(o.transform, Vector3.zero, .025f, .7f, d.color, 1);
            else if (d.id == "rebote") Geo.Make("disco", Geo.Tube(), Mats.Solid(d.color, 0, .9f), o.transform, Vector3.zero, new Vector3(90, 0, 0), new Vector3(.42f, .42f, .05f));
            else Geo.Make("bola", Geo.Sphere(), Mats.Solid(d.color, 0, .6f), o.transform, Vector3.zero, Vector3.zero, Vector3.one * s);
            p.Face();
        }

        void Face() { if (v.sqrMagnitude > .1f) transform.rotation = Quaternion.LookRotation(v); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            life += dt;
            if (life > d.fuse) { if (d.boom != Boom.None) Explode(transform.position); Destroy(gameObject); return; }
            if (stuck) return;
            v.y -= d.projGrav * dt;
            float left = v.magnitude * dt;
            if (d.boom == Boom.None && Gore.I.Shoot(transform.position, v.normalized, left, d.dmg)) { Destroy(gameObject); return; }
            for (int i = 0; i < 3 && left > .0001f; i++)
            {
                Vector3 dir = v.normalized;
                Vidrio.Pierce(transform.position, dir, left);
                if (!Fx.Trace(owner, transform.position, dir, left, d.projSize * .7f, out var h)) { transform.position += dir * left; break; }
                transform.position += dir * Mathf.Max(0, h.distance - .01f);
                left -= h.distance;
                var t = h.collider.GetComponentInParent<Fighter>();
                Vector3 pt = h.distance <= 0 ? transform.position : h.point;
                if (t)
                {
                    if (d.boom == Boom.None)
                    {
                        bool hd = t.IsHead(pt);
                        t.Damage(d.dmg * (hd ? d.head : 1), owner, pt, hd, d.name, v.normalized * 4);
                    }
                    else if (d.boom == Boom.Smoke) { v = -v * .15f; break; }
                    else Explode(transform.position);
                    Destroy(gameObject); return;
                }
                Vector3 n = h.distance <= 0 ? Vector3.up : h.normal;
                if (bounces > 0)
                {
                    bounces--;
                    v = Vector3.Reflect(v, n) * (d.projGrav > 0 ? .55f : 1);
                    transform.position += n * .02f;
                    Sfx.At("bounce", pt, .4f);
                    if (d.id == "rebote") Fx.I.Impact(pt, n, d.color);
                }
                else
                {
                    if (d.boom == Boom.Blast || d.boom == Boom.Spring) { Explode(pt + n * .1f); Destroy(gameObject); }
                    else if (d.boom == Boom.Smoke) stuck = true;
                    else { Fx.I.Impact(pt, n, d.color); Destroy(gameObject); }
                    return;
                }
            }
            Face();
            trail -= dt;
            if (trail <= 0) { trail = .016f; Fx.I.Puff(transform.position, d.color, d.id == "cometa" ? .3f : .13f, .28f); }
        }

        void Explode(Vector3 p)
        {
            if (d.boom == Boom.Smoke) { Fx.I.SmokeCloud(p, d.blast); Sfx.At("smoke", p, .8f); return; }
            bool spring = d.boom == Boom.Spring;
            Fx.I.Explosion(p, d.blast, d.color); Gore.I.Blast(p, d.blast, spring ? 12 : 8);
            Sfx.At(spring ? "spring" : "boom", p, 1);
            foreach (var t in new List<Fighter>(Expo.Targets()))
            {
                if (!t.alive || t.team == owner.team && t != owner && !Expo.Live(owner)) continue;
                Vector3 to = t.Chest - p;
                float dist = Mathf.Max(0, to.magnitude - .5f);
                if (dist > d.blast || Physics.Raycast(p, to.normalized, to.magnitude, Lay.WorldMask)) continue;
                float k = 1 - dist / d.blast;
                Vector3 push = (to.normalized + Vector3.up * .5f).normalized * (spring ? 24 : 15) * Mathf.Lerp(.55f, 1, k);
                if (spring) t.motor.vel.y = Mathf.Max(0, t.motor.vel.y);
                float dm = d.dmg * Mathf.Lerp(.35f, 1, k);
                if (t == owner) { t.motor.Push(push); if (!spring) t.Damage(dm * .3f, owner, t.Chest, false, d.name, Vector3.zero); }
                else t.Damage(dm, owner, t.Chest, false, d.name, push);
            }
        }
    }
}
