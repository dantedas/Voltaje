using System.Collections.Generic;
using UnityEngine;

namespace Voltaje
{
    /// Escenario oculto: un maniqui usa el arma contra una diana, otra camara muestra el modelo girando y otra hace las fotos.
    public class Stage : MonoBehaviour
    {
        static Stage i; public static Stage I { get { if (!i) { var o = new GameObject("Escenario"); DontDestroyOnLoad(o); i = o.AddComponent<Stage>(); i.Build(); } return i; } }
        public static readonly Vector3 At = new Vector3(40, -400, 0);
        public RenderTexture demo, spin; Camera demoCam, spinCam, photo; Transform show, model; GameObject set; Fighter doll; WeaponDef cur; int curKiller = -1; string key = ""; float t; int lastSeen;

        Camera Cam(string n, RenderTexture tex, float fov, Vector3 at, Vector3 look, int mask, Color bg)
        {
            var c = new GameObject(n).AddComponent<Camera>(); c.transform.SetParent(set.transform, false); c.transform.position = at; c.transform.LookAt(look); c.targetTexture = tex; c.fieldOfView = fov; c.nearClipPlane = .05f; c.farClipPlane = 14; c.cullingMask = mask; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = bg; c.allowHDR = false; return c;
        }
        void Build()
        {
            set = new GameObject("decorado"); set.transform.SetParent(transform, false); var bg = new Color(.035f, .06f, .085f, 1); int all = Lay.HitMask;
            demo = new RenderTexture(1120, 560, 24) { antiAliasing = 4 }; spin = new RenderTexture(800, 400, 24) { antiAliasing = 4 };
            demoCam = Cam("demo", demo, 30, At + new Vector3(.3f, 1.6f, -5.1f), At + new Vector3(.3f, 1.12f, 0), all, bg); spinCam = Cam("giro", spin, 26, At + new Vector3(20, .35f, -3.1f), At + new Vector3(20, 0, 0), all, bg); photo = Cam("foto", null, 26, At + new Vector3(60, 0, -3), At + new Vector3(60, 0, 0), all, new Color(.07f, .12f, .16f, 1)); photo.orthographic = true; photo.enabled = false;
            void Lamp(Vector3 p, float power) { var l = new GameObject("foco").AddComponent<Light>(); l.transform.SetParent(set.transform, false); l.transform.position = p; l.type = LightType.Point; l.range = 8; l.intensity = power; l.shadows = LightShadows.None; }
            Lamp(At + new Vector3(-1.5f, 2.6f, -2.6f), 2.2f); Lamp(At + new Vector3(2, 2.4f, -2.4f), 1.6f); Lamp(At + new Vector3(18.6f, 1.6f, -2), 2); Lamp(At + new Vector3(21.6f, -.6f, -1.6f), 1.1f); Lamp(At + new Vector3(58.6f, 1.6f, -2), 2); Lamp(At + new Vector3(61.6f, -.4f, -2), 1.2f);
            void P(Vector3 at, Vector3 s, Color c, bool solid) { var o = Geo.Make("pieza", Geo.Box(s, .03f), Mats.Solid(c, 1), set.transform, At + at, Vector3.zero, Vector3.one); if (solid) o.AddComponent<BoxCollider>().size = s; }
            P(new Vector3(0, -.1f, .6f), new Vector3(9, .2f, 5), Pal.C(0x2A3742), true); P(new Vector3(2.75f, 1.35f, 0), new Vector3(.16f, 1.9f, 1.9f), Pal.C(0x8A6B45), true); P(new Vector3(2.75f, .2f, 0), new Vector3(.3f, .5f, .5f), Pal.Ink, false);
            for (int k = 0; k < 4; k++) Geo.Make("diana", Geo.Tube(), Mats.Solid(k % 2 == 0 ? Pal.Coral : Pal.Cream), set.transform, At + new Vector3(2.655f - k * .008f, 1.5f, 0), new Vector3(0, 90, 0), new Vector3(1.6f - k * .42f, 1.6f - k * .42f, .02f));
            show = new GameObject("peana").transform; show.SetParent(set.transform, false); show.position = At + new Vector3(20, 0, 0); set.SetActive(false);
        }

        /// Deja el arma centrada en p y con el tamaño pedido.
        public static Transform Fit(WeaponDef d, Transform p, float size, int skin, int layer, float tall = 1.7f)
        {
            var hold = new GameObject("modelo").transform; hold.SetParent(p, false); var w = new GameObject(d.id).transform; w.SetParent(hold, false); w.localRotation = Quaternion.Euler(0, 90, 0); Weapons.Build(d, w, true, skin);
            var q = hold.rotation; hold.rotation = Quaternion.identity; bool any = false; var b = new Bounds(); foreach (var r in w.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); } if (any) { w.position += hold.position - b.center; hold.localScale = Vector3.one * (size / Mathf.Max(.05f, Mathf.Max(b.size.x, b.size.y * tall))); } hold.rotation = q; Geo.SetLayer(hold, layer); return hold;
        }

        static readonly Dictionary<string, RenderTexture> photos = new Dictionary<string, RenderTexture>();
        /// Foto fija del arma para las tarjetas. Se hace una vez y se guarda.
        public Texture Photo(WeaponDef d)
        {
            string k = d.id + Cfg.ArmSkin(d.id); if (photos.TryGetValue(k, out var tx) && tx && tx.IsCreated()) return tx; if (!tx) photos[k] = tx = new RenderTexture(368, 144, 16) { antiAliasing = 4 };
            bool on = set.activeSelf; set.SetActive(true); var o = new GameObject("foto").transform; o.position = At + new Vector3(60, 0, 0); o.rotation = Quaternion.Euler(4, 14, 0); Fit(d, o, 1.05f, Cfg.ArmSkin(d.id), Lay.Fighter, 2.4f); photo.targetTexture = tx; photo.orthographicSize = .25f; photo.Render(); photo.targetTexture = null; o.gameObject.SetActive(false); Destroy(o.gameObject); set.SetActive(on); return tx;
        }

        /// Prepara la demostracion de un arma o, con killer, la de un asesino.
        public void Play(WeaponDef d, int killer = -1)
        {
            lastSeen = Time.frameCount; set.SetActive(true); string k = Cfg.SuitSkin + "_" + Cfg.Face + "_" + killer + "_" + Cfg.Straight; bool fresh = !doll || k != key;
            if (fresh)
            {
                key = k; if (doll) { doll.gameObject.SetActive(false); Destroy(doll.gameObject); } doll = Fighter.Spawn("demostracion", killer >= 0 ? 1 : 0, false, Pal.Teal, killer >= 0 ? Costumes.Cloth(Killers.Get(killer).name) : Pal.C(0xC9D6DF), killer >= 0 ? 0 : Cfg.SuitSkin, Cfg.Face); doll.plain = true; DontDestroyOnLoad(doll.gameObject); doll.armSkin = w => Cfg.ArmSkin(w.id); if (killer >= 0) doll.Monster(killer);
            }
            doll.gameObject.SetActive(true); if (!fresh && cur == d && curKiller == killer) return; cur = d; curKiller = killer; t = -.5f;
            doll.Revive(At + new Vector3(d.kind == Kind.Melee ? 1.25f : -1.35f, 0, 0), 90); doll.arms.slots[d.slot] = new Arsenal.Slot { d = d, ammo = d.mag }; doll.arms.Show(d.slot);
            demoCam.transform.position = At + new Vector3(.3f, killer >= 0 ? 1.8f : 1.6f, killer >= 0 ? -6.4f : -5.1f); if (model) Destroy(model.gameObject); if (!d.bare) model = Fit(d, show, 2.1f, Cfg.ArmSkin(d.id), Lay.Fighter);
        }
        /// Quien lo enseña lo llama en cada cuadro; si nadie mira, se apaga.
        public void Keep() => lastSeen = Time.frameCount;

        void Update()
        {
            if (!set.activeSelf) return; if (Time.frameCount - lastSeen > 3) { set.SetActive(false); if (doll) doll.gameObject.SetActive(false); return; }
            show.rotation = Quaternion.Euler(8, Time.unscaledTime * 55, 0); float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0 || !doll) return; t += dt; doll.yaw = 90; doll.pitch = cur.slot == 3 ? -6 : 0;
            if (cur.slot == 3) { if (t > 2.4f) { t = 0; doll.arms.slots[3].cool = 0; doll.arms.Fake(3); } return; }
            if (t > 2.6f) t = 0; doll.arms.Tick(new Cmd { slot = -1, fire = t > 0 && t < 1.7f }, dt);
        }
    }
}