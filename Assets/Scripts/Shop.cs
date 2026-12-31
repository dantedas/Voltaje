using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Tienda: los voltios se ganan jugando y compran armas, asesinos y trajes. Todo se guarda en el equipo.
    public static class Shop
    {
        /// En las pruebas automaticas todo esta abierto, salvo en la prueba de la tienda.
        public static bool Lock = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autotest") < 0;
        public const int Welcome = 300, Kill = 10, Head = 5, Played = 25, Won = 50, Fix = 15, Fled = 60;
        /// Ganado en la partida actual, y aviso del marcador.
        public static int match, last; public static float showT;

        public const int Endless = 999999999;
        /// Lo que hay guardado; el dueño del juego gasta sin limite.
        public static int Saved { get => PlayerPrefs.GetInt("voltios", 0); private set => PlayerPrefs.SetInt("voltios", Mathf.Clamp(value, 0, 9999999)); }
        public static int Coins => Owner.On ? Endless : Saved;
        /// Regalo del dueño de la sala.
        public static void Gift(int n) { n = Mathf.Clamp(n, 0, 5000); if (n == 0) return; Saved += n; PlayerPrefs.Save(); last = n; showT = 3; Hud.I.Flash("¡TE REGALAN " + Say(n).ToUpperInvariant() + "!"); Hud.I.Log("", "Te regalaron " + Say(n)); Sfx.Ui("win"); }
        public static string Say(int n) => n == Endless ? "voltios infinitos" : n == 1 ? "1 voltio" : n.ToString("#,0", Dots) + " voltios";
        static readonly System.Globalization.NumberFormatInfo Dots = new System.Globalization.NumberFormatInfo { NumberGroupSeparator = "." };

        public static void Earn(int n)
        {
            if (n <= 0 || Game.I.autopilot || Practice.On) return; Saved += n; match += n; last = showT > 0 ? last + n : n; showT = 2.2f;
        }

        // ---------- Precios ----------
        static readonly Dictionary<string, int> weapons = new Dictionary<string, int>
        {
            { "horizonte", 200 }, { "tresillo", 200 }, { "yunque", 300 }, { "cometa", 450 }, { "aguja", 400 }, { "soplete", 300 }, { "rebote", 250 }, { "colibri", 250 }, { "centella", 250 }, { "martillo", 350 }, { "tormenta", 500 },
            { "sentencia", 150 }, { "gemelas", 250 }, { "mordisco", 200 }, { "canica", 300 }, { "relampago", 200 }, { "bengala", 250 },
            { "mazo", 150 }, { "garras", 200 }, { "segadora", 450 }, { "colmillo", 300 }, { "tala", 250 }, { "susurro", 350 }, { "rugido", 500 }, { "aguijon", 250 }, { "clavos", 200 },
            { "resorte", 100 }, { "niebla", 100 },
        };
        static readonly Dictionary<string, int> killers = new Dictionary<string, int> { { "El Buzo", 300 }, { "Croador", 500 }, { "Berrido", 600 }, { "Graznido", 700 }, { "Espantajo", 700 }, { "Doctor Peste", 700 }, { "La Viuda", 800 } };

        public static int Price(WeaponDef d) => weapons.TryGetValue(d.id, out int n) ? n : 0;
        /// Los diseños que el jugador pone en su carpeta son suyos: gratis.
        public static int Price(Killers.Look k) => killers.TryGetValue(k.name, out int n) ? n : 0;
        public static int Price(Skins.Skin s) => s.own || s.id == 0 || s.id == Skins.Survivor0 || s.id == Skins.Survivor0 + 1 ? 0 : s.kit != "" ? 150 : s.glow > 0 || s.metal >= 1 ? 350 : 200;

        // ---------- Propiedad ----------
        static string Key(WeaponDef d) => "mio_arma_" + d.id;
        static string Key(Killers.Look k) => "mio_asesino_" + k.name;
        static string Key(Skins.Skin s) => "mio_traje_" + s.name;
        static bool Has(string key, int price) => !Lock || Practice.On || price == 0 || PlayerPrefs.GetInt(key, 0) == 1;
        public static bool Has(WeaponDef d) => d.secret ? !Lock || Secretos.Has("arma_" + d.id) : Has(Key(d), Price(d));
        public static bool Has(Killers.Look k) => k.secret ? !Lock || Secretos.Has("asesino_" + k.name) : Has(Key(k), Price(k));
        public static bool Has(Skins.Skin s) => Has(Key(s), Price(s));

        static bool Buy(string key, int price)
        {
            if (Has(key, price)) return true; if (Coins < price) { Sfx.Ui("hurt"); return false; }
            if (!Owner.On) Saved -= price; PlayerPrefs.SetInt(key, 1); PlayerPrefs.Save(); Sfx.Ui("win"); return true;
        }
        public static bool Buy(WeaponDef d) => Buy(Key(d), Price(d));
        public static bool Buy(Killers.Look k) => Buy(Key(k), Price(k));
        public static bool Buy(Skins.Skin s) => Buy(Key(s), Price(s));

        /// Una sola vez: lo que ya llevaba puesto el jugador es suyo, y recibe un regalo para estrenar la tienda.
        public static void Open()
        {
            if (PlayerPrefs.GetInt("tienda", 0) == 1) return; PlayerPrefs.SetInt("tienda", 1); Saved += Welcome;
            for (int s = 0; s < 4; s++) PlayerPrefs.SetInt(Key(Weapons.Get(s, Cfg.Loadout(s))), 1);
            PlayerPrefs.SetInt(Key(Skins.Suit(Cfg.SuitSkin)), 1); PlayerPrefs.SetInt(Key(Killers.Get(Cfg.KillerLook)), 1); PlayerPrefs.Save();
        }
    }
}