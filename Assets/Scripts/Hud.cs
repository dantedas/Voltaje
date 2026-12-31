using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Voltaje
{
    /// Ayudas para construir la interfaz por codigo.
    public static class Ui
    {
        static Font font;
        static Sprite cut, disc, ring, scope, glow;
        public static Font Font => font ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static Sprite Paint(int n, System.Func<float, float, float> f, float border = 0)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(f(x + .5f, y + .5f)) * 255));
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }

        // Panel con dos esquinas cortadas: la forma de la casa.
        public static Sprite Cut => cut ? cut : cut = Paint(64, (x, y) => Mathf.Min((x + (64 - y) - 18) * .7f, ((64 - x) + y - 18) * .7f), 22);
        public static Sprite Disc => disc ? disc : disc = Paint(128, (x, y) => 63 - Dist(x, y, 64));
        public static Sprite RingS => ring ? ring : ring = Paint(128, (x, y) => Mathf.Min(63 - Dist(x, y, 64), Dist(x, y, 64) - 56));
        // Visor de tirador: anillo con sombra suave, hilos finos que engordan y marcas milimetricas.
        public static Sprite Scope => scope ? scope : scope = Paint(1024, (x, y) =>
        {
            float dx = x - 512, dy = y - 512, ax = Mathf.Abs(dx), ay = Mathf.Abs(dy), d = Mathf.Sqrt(dx * dx + dy * dy), ring = d > 470 ? 1 : Mathf.Pow(Mathf.Clamp01((d - 380) / 90), 2.2f) * .92f, m = 0;
            if (ax < .8f && ay > 9 || ay < .8f && ax > 9) m = .9f;
            if ((ax < 3 && ay > 250 && dy < 0) || (ay < 3 && ax > 250)) m = 1;
            float q = ax > ay ? ax : ay, o = Mathf.Min(ax, ay); if (q > 20 && q < 250) { float k = Mathf.Abs(Mathf.Repeat(q + 20, 40) - 20), k2 = Mathf.Abs(Mathf.Repeat(q + 10, 20) - 10); if (k < .8f && o < 9 || k2 < .8f && o < 5) m = .9f; }
            if (dy < 0) for (int i = 2; i < 6; i++) if (Mathf.Abs(ay - i * 40) < .8f && ax < 12 + i * 13 && Mathf.Repeat(ax, 13) < 2.2f) m = .8f;
            return Mathf.Max(ring, m);
        });
        public static Sprite Edge => glow ? glow : glow = Paint(128, (x, y) => { float d = Mathf.Max(Mathf.Abs(x - 64), Mathf.Abs(y - 64)) / 64; return Mathf.Pow(Mathf.Clamp01((d - .55f) / .45f), 2); });
        static float Dist(float x, float y, float c) => Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));

        public static RectTransform Node(string n, Transform p, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var o = new GameObject(n, typeof(RectTransform));
            var r = (RectTransform)o.transform;
            r.SetParent(p, false);
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        public static RectTransform Fill(string n, Transform p)
        {
            var r = Node(n, p, Vector2.zero, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        public static Image Img(RectTransform r, Color c, Sprite s = null, bool ray = false)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.color = c; i.sprite = s; i.raycastTarget = ray;
            if (s == cut && s) i.type = Image.Type.Sliced;
            return i;
        }

        public static Image Box(Transform p, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color c, Sprite s = null) => Img(Node("caja", p, anchor, pivot, pos, size), c, s);

        public static Text Label(Transform p, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string s, int fs, Color c, TextAnchor al = TextAnchor.MiddleCenter, FontStyle st = FontStyle.Bold)
        {
            var t = Node("texto", p, anchor, pivot, pos, size).gameObject.AddComponent<Text>();
            t.font = Font; t.text = s; t.fontSize = fs; t.color = c; t.alignment = al; t.fontStyle = st; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static void Shade(Text t) { var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0, 0, 0, .55f); s.effectDistance = new Vector2(2, -3); }

        public static Button Btn(Transform p, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string s, int fs, Color bg, Color fg, System.Action act)
        {
            var spr = Cut;
            var r = Node("boton " + s, p, anchor, pivot, pos, size);
            Img(r, bg, spr, true);
            var b = r.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.highlightedColor = new Color(.86f, .86f, .86f); cb.pressedColor = new Color(.65f, .65f, .65f); cb.fadeDuration = .06f; b.colors = cb;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => { Sfx.Ui("click"); act(); });
            Label(r, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, size, s, fs, fg);
            return b;
        }

        public static InputField Field(Transform p, Vector2 pos, Vector2 size, string v, string ghost, int max, System.Action<string> end)
        {
            var tl = new Vector2(0, 1); var r = Node("campo", p, tl, tl, pos, size); var im = Img(r, Pal.Deep, null, true); var o = new Vector2(0, .5f);
            var t = Label(r, o, o, new Vector2(18, 0), size - new Vector2(36, 8), "", 30, Pal.Cream, TextAnchor.MiddleLeft); t.supportRichText = false; var g = Label(r, o, o, new Vector2(18, 0), size - new Vector2(36, 8), ghost, 28, Pal.A(Pal.Cream, .4f), TextAnchor.MiddleLeft, FontStyle.Normal);
            var f = r.gameObject.AddComponent<InputField>(); f.targetGraphic = im; f.textComponent = t; f.placeholder = g; f.characterLimit = max; f.text = v; f.navigation = new Navigation { mode = Navigation.Mode.None }; f.onEndEdit.AddListener(x => end(x)); return f;
        }

        public static RectTransform Root(string n, int order, bool ray, out Canvas c)
        {
            var o = new GameObject(n);
            Object.DontDestroyOnLoad(o);
            c = o.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var s = o.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (ray) o.AddComponent<GraphicRaycaster>();
            if (!Object.FindFirstObjectByType<EventSystem>()) { var e = new GameObject("Eventos"); Object.DontDestroyOnLoad(e); e.AddComponent<EventSystem>(); e.AddComponent<StandaloneInputModule>(); }
            var safe = Fill("segura", o.transform);
            safe.gameObject.AddComponent<SafeArea>();
            return safe;
        }
    }

    /// Respeta la camara frontal y las esquinas redondeadas del telefono.
    public class SafeArea : MonoBehaviour
    {
        Rect last; int w, h;
        void Update()
        {
            var s = Screen.safeArea;
            if (s == last && w == Screen.width && h == Screen.height || Screen.width == 0) return;
            last = s; w = Screen.width; h = Screen.height;
            var r = (RectTransform)transform;
            r.anchorMin = new Vector2(s.xMin / w, s.yMin / h); r.anchorMax = new Vector2(s.xMax / w, s.yMax / h);
        }
    }

    /// Mandos tactiles: palanca flotante a la izquierda, mirar arrastrando a la derecha y botones.
    public class TouchPad
    {
        class Btn { public string id; public RectTransform r; public Image bg; public int finger = -1; public bool pressed; public Color c; public bool drag; public Vector2 pos; public float size; }
        readonly List<Btn> btns = new List<Btn>();
        readonly Dictionary<int, Vector2> looks = new Dictionary<int, Vector2>();
        readonly RectTransform root, stick, knob;
        int moveFinger = -1; Vector2 moveFrom, mouseLast;
        Canvas canvas;
        public Vector2 move, look;
        public bool aimOn;

        public TouchPad(RectTransform safe, Canvas c)
        {
            canvas = c;
            root = Ui.Fill("tactil", safe);
            stick = Ui.Node("palanca", root, Vector2.zero, Vector2.one * .5f, new Vector2(280, 270), Vector2.one * 270);
            Ui.Img(stick, Pal.A(Color.white, .22f), Ui.RingS);
            knob = Ui.Node("pomo", stick, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, Vector2.one * 116);
            Ui.Img(knob, Pal.A(Pal.Cream, .55f), Ui.Disc);
            Vector2 br = new Vector2(1, 0);
            Add("fire", br, -270, 320, 200, "FUEGO", Pal.Coral, true); Add("jump", br, -105, 175, 155, "SALTO", Pal.Cream, true); Add("slide", br, -285, 120, 135, "DESLIZ", Pal.Teal, true);
            Add("dash", br, -455, 200, 145, "IMPULSO", Pal.Lime, false); Add("aim", br, -95, 385, 130, "MIRA", Pal.Cream, true); Add("reload", br, -480, 385, 105, "CARGA", Pal.Cream, false);
            Add("fire2", Vector2.zero, 170, 560, 135, "FUEGO", Pal.Coral, true);
            Add("pause", Vector2.one, -60, -60, 84, "II", Pal.Cream, false); Add("chat", new Vector2(0, 1), 70, -70, 96, "CHAT", Pal.Cream, false); Add("mic", new Vector2(0, 1), 185, -70, 96, "MIC", Pal.Lime, false); Add("cam", new Vector2(0, 1), 300, -70, 96, "CÁM", Pal.Gold, false);
            Add("use", br, -640, 330, 132, "PROBAR", Pal.Lime, false); Add("buy", br, -640, 480, 132, "COMPRAR", Pal.Gold, false); Add("arms", br, -640, 330, 132, "ARMAS", Pal.Gold, false); Add("roll", br, -440, 60, 116, "ROLAR", Pal.Teal, false); Add("grab", br, -640, 190, 132, "AGARRAR", Pal.Violet, false); Add("band", Vector2.zero, 318, 545, 112, "VENDA", Pal.Coral, false); Add("shot", Vector2.zero, 446, 545, 112, "JERINGA", Pal.Lime, false);
            root.gameObject.SetActive(false);
        }
        public void Show(string id, bool on) { foreach (var b in btns) if (b.id == id && b.r.gameObject.activeSelf != on) { b.r.gameObject.SetActive(on); b.finger = -1; } }

        void Add(string id, Vector2 anchor, float x, float y, float size, string label, Color c, bool drag)
        {
            var r = Ui.Node(id, root, anchor, Vector2.one * .5f, new Vector2(x, y), Vector2.one * size);
            var bg = Ui.Img(r, Pal.A(Pal.Ink, .45f), Ui.Disc);
            var o = Ui.Fill("aro", r); Ui.Img(o, Pal.A(c, .8f), Ui.RingS);
            Ui.Label(r, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, Vector2.one * size, label, (int)(size * (label.Length > 5 ? .155f : .18f)), c);
            btns.Add(new Btn { id = id, r = r, bg = bg, c = c, drag = drag, pos = new Vector2(x, y), size = size });
        }

        public void AddRect(string id, RectTransform r) => btns.Add(new Btn { id = id, r = r });
        public bool Pressed(string id) { foreach (var b in btns) if (b.id == id) return b.pressed; return false; }
        public bool Held(string id) { foreach (var b in btns) if (b.id == id) return b.finger != -1; return false; }

        public void Tick(bool on)
        {
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            look = Vector2.zero;
            foreach (var b in btns)
            {
                b.pressed = false;
                if (!b.bg) continue;
                b.r.localScale = Vector3.one * Cfg.ButtonScale;
                if (b.id != "pause" && b.id != "chat" && b.id != "mic" && b.id != "cam") b.r.anchoredPosition = b.pos * Mathf.Lerp(1, Cfg.ButtonScale, .8f);
            }
            if (!on) { Release(); return; }
            for (int i = 0; i < Input.touchCount; i++) { var t = Input.GetTouch(i); Point(t.fingerId, t.position, t.deltaPosition, t.phase); }
            if (Cfg.ForceTouch && Input.touchCount == 0)
            {
                Vector2 m = Input.mousePosition;
                if (Input.GetMouseButtonDown(0)) Point(99, m, Vector2.zero, TouchPhase.Began);
                else if (Input.GetMouseButtonUp(0)) Point(99, m, Vector2.zero, TouchPhase.Ended);
                else if (Input.GetMouseButton(0)) Point(99, m, m - mouseLast, TouchPhase.Moved);
                mouseLast = m;
            }
            else if (Input.touchCount == 0) Release();
            foreach (var b in btns) if (b.bg) b.bg.color = b.finger != -1 || b.id == "aim" && aimOn ? Pal.A(b.c, .5f) : Pal.A(Pal.Ink, .45f);
        }

        void Release()
        {
            foreach (var b in btns) b.finger = -1;
            looks.Clear(); moveFinger = -1; move = Vector2.zero; Rest();
        }

        void Rest() { knob.anchoredPosition = Vector2.zero; stick.anchoredPosition = new Vector2(280, 270); }

        public void Point(int id, Vector2 p, Vector2 delta, TouchPhase ph)
        {
            float R = 105 * canvas.scaleFactor;
            if (ph == TouchPhase.Began)
            {
                foreach (var b in btns)
                {
                    if (!b.r.gameObject.activeInHierarchy) continue;
                    bool hit = b.bg ? ((Vector2)b.r.position - p).magnitude < b.size * .56f * Cfg.ButtonScale * canvas.scaleFactor : RectTransformUtility.RectangleContainsScreenPoint(b.r, p);
                    if (!hit) continue;
                    b.finger = id; b.pressed = true;
                    if (b.id == "aim") aimOn = !aimOn;
                    if (b.drag) looks[id] = p;
                    return;
                }
                if (p.x < Screen.width * .42f && moveFinger == -1) { moveFinger = id; moveFrom = p; stick.position = p; }
                else looks[id] = p;
                return;
            }
            bool end = ph == TouchPhase.Ended || ph == TouchPhase.Canceled;
            if (id == moveFinger)
            {
                if (end) { moveFinger = -1; move = Vector2.zero; Rest(); return; }
                Vector2 d = p - moveFrom;
                if (d.magnitude > R) { moveFrom = p - d.normalized * R; stick.position = moveFrom; d = p - moveFrom; } // la palanca sigue al dedo
                knob.position = moveFrom + d;
                float m = d.magnitude / R;
                move = m < .12f ? Vector2.zero : d.normalized * Mathf.Clamp01((m - .12f) / .5f);
            }
            else if (looks.ContainsKey(id)) { look += delta; if (end) looks.Remove(id); }
            if (end) foreach (var b in btns) if (b.finger == id) b.finger = -1;
        }
    }

    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public TouchPad touch;

        class Pop { public Text t; public Vector3 w; public float age = 9, side; }
        class FeedLine { public Text t; public float age = 99; }

        Canvas canvas;
        RectTransform root, hud, duel, quick, typeBox, cross, hpFill, hpLag;
        Reticle reticle; Image[] dashes = new Image[2], hitX = new Image[4], slotBg = new Image[4], slotCool = new Image[4];
        Image scopeDot, vignette, scope, arc, arcBg, dmgArrow;
        CanvasGroup hudFade; Text coin, hpText, scoreA, scoreB, clock, banner, sub, speed, bigAmmo, hint, kit, bleedT; Image bleedBg; readonly Image[] limbs = new Image[6];
        Text[] slotName = new Text[4], slotAmmo = new Text[4];
        readonly List<Pop> pops = new List<Pop>();
        readonly List<FeedLine> feed = new List<FeedLine>();
        float hit, hurtA, flashT, lag = 1;
        Color hitC;
        Vector3 hurtFrom;
        string flash = "";

        void Awake()
        {
            I = this;
            _ = Ui.Cut;
            root = Ui.Root("HUD", 0, false, out canvas);
            var full = Ui.Fill("pantalla", canvas.transform); full.SetAsFirstSibling();
            vignette = Ui.Img(Ui.Fill("daño", full), Color.clear, Ui.Edge);
            scope = Ui.Img(Ui.Node("mira", full, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, Vector2.one * 1080), new Color(.01f, .012f, .015f), Ui.Scope);
            for (int s = -1; s <= 1; s += 2) Ui.Img(Ui.Node("banda", scope.transform, new Vector2(s < 0 ? 0 : 1, .5f), new Vector2(s < 0 ? 1 : 0, .5f), Vector2.zero, new Vector2(1200, 1080)), new Color(.01f, .012f, .015f));
            scopeDot = Ui.Box(full, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, Vector2.one * 6, new Color(1, .12f, .08f), Ui.Disc);
            var tex = Resources.Load<Texture2D>("Gore/hd_salpicaduras"); float hz = tex.width / 2f;
            for (int i = 0; i < 14; i++) { int q = i % 3; splashes.Add(Ui.Img(Ui.Node("salpicadura", full, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, Vector2.one * 200), Color.clear, Sprite.Create(tex, new Rect(q % 2 * hz, q / 2 * hz, hz, hz), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect))); splashA.Add(0); }
            hud = Ui.Fill("hud", root); hudFade = hud.gameObject.AddComponent<CanvasGroup>(); hudFade.blocksRaycasts = false; duel = Ui.Fill("combate", hud);
            Vector2 mid = Vector2.one * .5f, bot = new Vector2(.5f, 0), top = new Vector2(.5f, 1);

            cross = Ui.Node("cruz", hud, mid, mid, Vector2.zero, Vector2.zero);
            for (int i = 0; i < 4; i++) { hitX[i] = Ui.Box(cross, mid, mid, Vector2.zero, new Vector2(18, 4), Color.white); }
            reticle = Ui.Node("reticula", cross, mid, mid, Vector2.zero, Vector2.one * 400).gameObject.AddComponent<Reticle>(); reticle.raycastTarget = false; reticle.color = Color.white;
            arcBg = Ui.Box(cross, mid, mid, Vector2.zero, Vector2.one * 74, Pal.A(Pal.Ink, .5f), Ui.RingS);
            arc = Ui.Box(cross, mid, mid, Vector2.zero, Vector2.one * 74, Pal.Gold, Ui.RingS); arc.type = Image.Type.Filled; arc.fillMethod = Image.FillMethod.Radial360; arc.fillOrigin = 2;
            dmgArrow = Ui.Box(cross, mid, new Vector2(.5f, -4.6f), Vector2.zero, new Vector2(120, 26), Pal.Coral, Ui.Cut);

            // Marcador
            var sb = Ui.Box(duel, top, top, new Vector2(0, -18), new Vector2(150, 62), Pal.A(Pal.Ink, .8f), Ui.Cut);
            clock = Ui.Label(sb.transform, mid, mid, Vector2.zero, new Vector2(150, 60), "", 32, Pal.Cream);
            var sa = Ui.Box(duel, top, new Vector2(1, 1), new Vector2(-82, -18), new Vector2(92, 62), Pal.Teal, Ui.Cut); scoreA = Ui.Label(sa.transform, mid, mid, Vector2.zero, new Vector2(90, 60), "", 38, Pal.Ink);
            var sc = Ui.Box(duel, top, new Vector2(0, 1), new Vector2(82, -18), new Vector2(92, 62), Pal.Coral, Ui.Cut); scoreB = Ui.Label(sc.transform, mid, mid, Vector2.zero, new Vector2(90, 60), "", 38, Pal.Ink);

            // Vida, impulsos y armas, abajo al centro
            var hb = Ui.Box(duel, bot, bot, new Vector2(0, 108), new Vector2(520, 34), Pal.A(Pal.Ink, .8f), Ui.Cut);
            hpLag = Ui.Node("retraso", hb.transform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(6, 0), new Vector2(508, 22)); Ui.Img(hpLag, Pal.A(Pal.Cream, .7f));
            hpFill = Ui.Node("vida", hb.transform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(6, 0), new Vector2(508, 22)); Ui.Img(hpFill, Pal.Teal);
            hpText = Ui.Label(hb.transform, mid, mid, Vector2.zero, new Vector2(200, 34), "", 24, Color.white); Ui.Shade(hpText);
            for (int i = 0; i < 2; i++) { var bg = Ui.Box(duel, bot, bot, new Vector2(i == 0 ? -131 : 131, 148), new Vector2(256, 9), Pal.A(Pal.Ink, .8f)); dashes[i] = Ui.Img(Ui.Fill("carga", bg.transform), Pal.Lime, Ui.Disc); dashes[i].sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), mid); dashes[i].type = Image.Type.Filled; dashes[i].fillMethod = Image.FillMethod.Horizontal; }
            for (int i = 0; i < 4; i++)
            {
                slotBg[i] = Ui.Box(duel, bot, bot, new Vector2((i - 1.5f) * 166, 16), new Vector2(158, 82), Pal.A(Pal.Ink, .7f), Ui.Cut);
                slotCool[i] = Ui.Img(Ui.Fill("espera", slotBg[i].transform), Pal.A(Pal.Cream, .25f), dashes[0].sprite); slotCool[i].type = Image.Type.Filled; slotCool[i].fillMethod = Image.FillMethod.Vertical;
                slotName[i] = Ui.Label(slotBg[i].transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -8), new Vector2(150, 26), "", 20, Pal.Cream);
                slotAmmo[i] = Ui.Label(slotBg[i].transform, new Vector2(.5f, 0), bot, new Vector2(0, 8), new Vector2(150, 36), "", 28, Pal.Cream);
            }
            bigAmmo = Ui.Label(cross, mid, mid, new Vector2(0, -74), new Vector2(200, 30), "", 24, Pal.Cream); Ui.Shade(bigAmmo);
            speed = Ui.Label(hud, bot, bot, new Vector2(0, 166), new Vector2(200, 26), "", 19, Pal.A(Pal.Cream, .8f)); Ui.Shade(speed);
            banner = Ui.Label(hud, mid, mid, new Vector2(0, 215), new Vector2(1400, 120), "", 92, Pal.Cream, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic); Ui.Shade(banner);
            coin = Ui.Label(hud, mid, mid, new Vector2(0, -215), new Vector2(700, 44), "", 30, Pal.Gold); Ui.Shade(coin);
            sub = Ui.Label(hud, mid, mid, new Vector2(0, 135), new Vector2(1400, 60), "", 40, Pal.Gold); Ui.Shade(sub);
            hint = Ui.Label(hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -22), new Vector2(560, 90), "", 20, Pal.A(Pal.Cream, .75f), TextAnchor.UpperLeft); Ui.Shade(hint);
            for (int i = 0; i < 5; i++) { var t = Ui.Label(hud, Vector2.one, Vector2.one, new Vector2(-130, -24 - i * 32), new Vector2(600, 30), "", 23, Pal.Cream, TextAnchor.MiddleRight); t.supportRichText = true; Ui.Shade(t); feed.Add(new FeedLine { t = t }); }
            for (int i = 0; i < 18; i++) { var t = Ui.Label(full, Vector2.zero, mid, Vector2.zero, new Vector2(200, 50), "", 34, Color.white); Ui.Shade(t); t.enabled = false; pops.Add(new Pop { t = t }); }

            for (int i = 0; i < 7; i++) { var t = Ui.Label(hud, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(24, -70 + i * 31), new Vector2(900, 30), "", 22, Pal.Cream, TextAnchor.MiddleLeft, FontStyle.Normal); Ui.Shade(t); chat.Add(new FeedLine { t = t }); }
            for (int i = 0; i < 10; i++) { var t = Ui.Label(full, Vector2.zero, new Vector2(.5f, 0), Vector2.zero, new Vector2(400, 40), "", 24, Pal.Cream, TextAnchor.LowerCenter); Ui.Shade(t); t.enabled = false; tags.Add(t); }
            // Muñeco con lo que te falta, curas y cuenta atras de la sangre
            var bodyBox = Ui.Box(duel, bot, bot, new Vector2(-402, 16), new Vector2(116, 126), Pal.A(Pal.Ink, .7f), Ui.Cut).transform; Vector4[] bp = { new Vector4(-31, 8, 17, 40), new Vector4(31, 8, 17, 40), new Vector4(-11, -35, 19, 40), new Vector4(11, -35, 19, 40), new Vector4(0, 8, 41, 40), new Vector4(0, 41, 22, 20) };
            for (int i = 0; i < 6; i++) limbs[i] = Ui.Box(bodyBox, mid, mid, new Vector2(bp[i].x, bp[i].y), new Vector2(bp[i].z, bp[i].w), Pal.Teal);
            kit = Ui.Label(duel, bot, new Vector2(0, 0), new Vector2(346, 24), new Vector2(330, 74), "", 23, Pal.Cream, TextAnchor.MiddleLeft); Ui.Shade(kit);
            bleedBg = Ui.Box(duel, bot, bot, new Vector2(0, 222), new Vector2(620, 74), Pal.A(Pal.C(0x7A0D16), .9f), Ui.Cut); bleedT = Ui.Label(bleedBg.transform, mid, mid, Vector2.zero, new Vector2(610, 70), "", 32, Color.white);
            for (int i = 0; i < 6; i++) { var t = Ui.Label(full, Vector2.zero, mid, Vector2.zero, new Vector2(300, 60), "", 21, Pal.Gold); Ui.Shade(t); t.enabled = false; marks.Add(t); }
            typeBox = Ui.Box(hud, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(20, -112), new Vector2(760, 44), Pal.A(Pal.Ink, .85f)).rectTransform; typeText = Ui.Label(typeBox, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(14, 0), new Vector2(730, 40), "", 24, Pal.Lime, TextAnchor.MiddleLeft, FontStyle.Normal); typeBox.gameObject.SetActive(false);
            quick = Ui.Fill("frases", hud); quick.gameObject.SetActive(false);
            touch = new TouchPad(root, canvas);
            for (int i = 0; i < Quick.Length; i++) { var b = Ui.Box(quick, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2((i % 3 - 1) * 270, -150 - i / 3 * 84), new Vector2(258, 74), Pal.A(Pal.Deep, .95f), Ui.Cut); Ui.Label(b.transform, mid, mid, Vector2.zero, new Vector2(250, 70), Quick[i], 26, Pal.Cream); touch.AddRect("q" + i, b.rectTransform); }
            for (int i = 0; i < 4; i++) touch.AddRect("slot" + i, slotBg[i].rectTransform);
        }

        readonly List<Image> splashes = new List<Image>(); readonly List<float> splashA = new List<float>(); int splashAt;
        /// Sangre que te salpica la cara y va escurriendo.
        public void Splash(int n)
        {
            if (Cfg.Gore == 0) return;
            for (int i = 0; i < n; i++)
            {
                int k = splashAt++ % splashes.Count; var r = splashes[k].rectTransform; Vector2 at = Random.insideUnitCircle.normalized * Random.Range(.28f, .52f);
                r.anchorMin = r.anchorMax = Vector2.one * .5f + at; r.anchoredPosition = Vector2.zero; float s = Random.Range(120, 430); r.sizeDelta = new Vector2(s, s * Random.Range(.8f, 1.3f)); r.localEulerAngles = new Vector3(0, 0, Random.value * 360); splashA[k] = 1.5f;
            }
        }

        // ---------- Chat ----------
        static readonly string[] Quick = { "¡Cúbreme!", "¡Ataca!", "¡Ven aquí!", "¡Quieto!", "¡Hola!", "¡Buen tiro!", "¡Manco!", "¡Revancha!", "ESCRIBIR…" };
        readonly List<FeedLine> chat = new List<FeedLine>(); readonly List<Text> tags = new List<Text>(), marks = new List<Text>(); Text typeText; string buf = ""; bool typing; int typeFrame = -9; TouchScreenKeyboard keys;
        public bool Typing => typing || Time.frameCount <= typeFrame + 1;
        public void Log(string who, string text, Color c = default)
        {
            for (int i = chat.Count - 1; i > 0; i--) { chat[i].t.text = chat[i - 1].t.text; chat[i].age = chat[i - 1].age; }
            chat[0].t.text = who == "" ? $"<color=#C8F04B>{text}</color>" : $"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(c, Color.white, .3f))}>{who}:</color> {text}"; chat[0].age = 0;
        }
        void Chat(bool on)
        {
            if (!on) { typing = false; quick.gameObject.SetActive(false); typeBox.gameObject.SetActive(false); return; }
            if (keys != null) { if (keys.status == TouchScreenKeyboard.Status.Done) { Banter.Player(keys.text); keys = null; } else if (keys.status != TouchScreenKeyboard.Status.Visible) keys = null; }
            if (Cfg.Touch)
            {
                if (touch.Pressed("mic")) Ears.Toggle(); if (touch.Pressed("chat")) quick.gameObject.SetActive(!quick.gameObject.activeSelf);
                for (int i = 0; i < Quick.Length; i++) if (touch.Pressed("q" + i)) { quick.gameObject.SetActive(false); if (i < Quick.Length - 1) Banter.Player(Quick[i]); else keys = TouchScreenKeyboard.Open("", TouchScreenKeyboardType.Default, false); }
            }
            if (!typing)
            {
                if (Game.I.paused || Cfg.Touch || Cfg.Deaf || Time.frameCount <= typeFrame + 1) return;
                if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Return)) { typing = true; buf = ""; typeFrame = Time.frameCount; typeBox.gameObject.SetActive(true); typeText.text = "|"; }
                if (Input.GetKeyDown(KeyCode.M)) Ears.Toggle(); if (Input.GetKeyDown(KeyCode.N)) { Banter.Voices = !Banter.Voices; Log("", Banter.Voices ? "Voces de los bots encendidas" : "Voces de los bots apagadas"); }
                return;
            }
            if (Time.frameCount == typeFrame) return; bool done = Input.GetKeyDown(KeyCode.Escape); if (done) buf = "";
            foreach (char c in Input.inputString) { if (c == (char)8) { if (buf.Length > 0) buf = buf.Substring(0, buf.Length - 1); } else if (c == (char)10 || c == (char)13) done = true; else if (c >= 32 && buf.Length < 90) buf += c; }
            typeText.text = (buf == "" ? "<color=#8899A0>hola · cúbreme · ataca · ven aquí · quieto</color>" : buf.Replace("<", "")) + (Time.unscaledTime % 1 < .5f ? "|" : "");
            if (done) { typing = false; typeFrame = Time.frameCount; typeBox.gameObject.SetActive(false); if (buf != "") Banter.Player(buf); }
        }
        static string Wrap(string s) { var b = new System.Text.StringBuilder(); int n = 0; foreach (var w in s.Split((char)32)) { if (n + w.Length > 30) { b.Append((char)10); n = 0; } b.Append(w).Append((char)32); n += w.Length + 1; } return b.ToString().TrimEnd(); }
        void Tags(Game g, Fighter p, bool on)
        {
            int n = 0; var cam = PlayerRig.I.cam;
            if (on) foreach (var f in g.fighters)
            {
                if (n >= tags.Count || f == p || !f.alive) continue; bool talk = Time.unscaledTime < f.saidT, ally = g.InLobby || f.team == p.team; if (!talk && !ally) continue;
                Vector3 w = f.transform.position + Vector3.up * (f.motor.cc.height + .28f), s = cam.WorldToScreenPoint(w); if (s.z < .3f || s.z > 45 || !ally && Physics.Linecast(p.Eye, f.Chest, Lay.WorldMask)) continue;
                var t = tags[n++]; t.enabled = true; t.rectTransform.position = new Vector3(s.x, s.y, 0); t.fontSize = Mathf.RoundToInt(Mathf.Lerp(27, 16, s.z / 32)); string nm = $"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(f.Tint, Color.white, .35f))}>{f.nick}</color>"; t.text = talk ? Wrap(f.said) + (char)10 + nm : nm;
            }
            for (; n < tags.Count; n++) tags[n].enabled = false;
            // Generadores y salida, visibles a traves de las paredes
            int q = 0; var H = Hunt.I; void Mark(Vector3 w, string s, Color c) { Vector3 v = cam.WorldToScreenPoint(w + Vector3.up * 2.2f); if (v.z < .5f || q >= marks.Count) return; for (int z = 0; z < 6; z++) for (int e = 0; e < q; e++) { Vector3 o = marks[e].rectTransform.position; float cs = canvas.scaleFactor; if (Mathf.Abs(o.x - v.x) < 190 * cs && Mathf.Abs(o.y - v.y) < 50 * cs) v.y = o.y + 52 * cs; } var t = marks[q++]; t.enabled = true; t.color = c; t.text = s + (char)10 + Mathf.RoundToInt((w - p.transform.position).magnitude) + " m"; t.rectTransform.position = new Vector3(v.x, v.y, 0); }
            if (on && g.Hunt) { if (!H.open) foreach (var e in H.gens) { if (!e.Done) Mark(e.p, "GENERADOR " + Mathf.FloorToInt(e.k * 100) + " %", e.crew > 0 ? Pal.Coral : Pal.Gold); } else for (int i = 0; i < H.exits.Count; i++) Mark(H.Exit(i), "SALIDA", Pal.Lime); if (p.axe && p.axe.st == ThrownAxe.St.World) Mark(p.axe.transform.position - Vector3.up * 1.6f, "TU HACHA", Pal.Coral); }
            for (; q < marks.Count; q++) marks[q].enabled = false;
        }

        public void Flash(string s) { flash = s; flashT = .7f; }

        public void OnHit(float dm, bool head, Vector3 at, bool dead)
        {
            hit = 1; hitC = dead ? Pal.Coral : head ? Pal.Gold : Color.white;
            Sfx.Ui(dead ? "kill" : head ? "head" : "hit");
            Pop p = pops[0]; foreach (var q in pops) if (q.age > p.age) p = q;
            p.age = 0; p.w = at + Vector3.up * .3f; p.side = Random.Range(-40f, 40f);
            p.t.text = dm > 0 ? dm.ToString("0") : "¡PUM!"; p.t.color = hitC; p.t.fontSize = head ? 44 : 34;
        }

        Fighter near;
        public void OnHurt(float dm, Fighter from) { hurtA = Mathf.Min(1, hurtA + .35f + dm * .01f); hurtFrom = from.transform.position; }

        public void Feed(Fighter by, Fighter dead, string weapon, bool head)
        {
            for (int i = feed.Count - 1; i > 0; i--) { feed[i].t.text = feed[i - 1].t.text; feed[i].age = feed[i - 1].age; }
            string N(Fighter f) => $"<color=#{ColorUtility.ToHtmlStringRGB(Color.Lerp(f.Tint, Color.white, .25f))}>{f.nick}</color>";
            feed[0].t.text = by == dead ? $"{N(dead)}  cayó  [{weapon}]" : $"{N(by)}  [{weapon}{(head ? " · cabeza" : "")}]  {N(dead)}";
            feed[0].age = 0;
        }

        void Update()
        {
            var g = Game.I; var p = g.player;
            bool on = g.InMatch && g.state != Game.State.MatchEnd && p != null && p.arms.S != null;
            if (hud.gameObject.activeSelf != on) hud.gameObject.SetActive(on);
            touch.Tick(on && Cfg.Touch && !g.paused && !Picker.Open);
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < splashes.Count; i++) { splashA[i] = on ? Mathf.Max(0, splashA[i] - Time.deltaTime * .55f) : 0; splashes[i].enabled = splashA[i] > 0; splashes[i].color = new Color(.27f, .01f, .02f, Mathf.Clamp01(splashA[i]) * .88f); splashes[i].rectTransform.anchoredPosition += Vector2.down * Time.deltaTime * 22; }
            Chat(on); bool clean = on && !g.paused; hudFade.alpha = clean ? 1 : 0; Tags(g, p, clean && p.alive); if (on && duel.gameObject.activeSelf == g.InLobby) duel.gameObject.SetActive(!g.InLobby);
            foreach (var f in chat) { f.age += dt; f.t.canvasRenderer.SetAlpha(typing ? 1 : Mathf.Clamp01(9 - f.age)); }
            if (!on)
            {
                vignette.color = Color.clear; scope.gameObject.SetActive(false);
                foreach (var q in pops) { q.t.enabled = false; q.age = 9; }
                foreach (var f in feed) f.age = 99;
                return;
            }
            var a = p.arms; var d = a.D;

            // Cruceta
            bool scoped = p.alive && d.scope && a.aim > .8f;
            scope.gameObject.SetActive(scoped);
            cross.gameObject.SetActive(p.alive);
            // La apertura es el angulo real de dispersion visto por esta camara.
            var rt = Reticle.Of(d); float lens = Mathf.Tan(PlayerRig.I.cam.fieldOfView * .5f * Mathf.Deg2Rad), half = Screen.height * .5f / canvas.scaleFactor, sp = Mathf.Tan(a.Spread * Mathf.Deg2Rad) / lens * half;
            if (rt != Reticle.Type.Shotgun) sp = 4 + sp * .55f + Mathf.Clamp(p.motor.FlatSpeed - 11, 0, 12) * .5f;
            bool sighted = PlayerRig.I.Sighted; reticle.Show(scoped || sighted ? Reticle.Type.None : rt, sp, dt); scopeDot.enabled = scoped;
            hit = Mathf.MoveTowards(hit, 0, dt * 4.5f);
            for (int i = 0; i < 4; i++)
            {
                float an = 45 + i * 90; var r = hitX[i].rectTransform;
                r.localEulerAngles = new Vector3(0, 0, an); r.anchoredPosition = Quaternion.Euler(0, 0, an) * Vector3.right * (20 + (1 - hit) * 8);
                hitX[i].color = Pal.A(hitC, hit);
            }
            float prog = a.reloadLeft > 0 ? 1 - a.reloadLeft / d.reload : a.charge > 0 ? a.charge / d.charge : 0; if (p.care > 0) prog = Mathf.Max(.01f, p.careT / Fighter.CareLen(p.care));
            arc.enabled = arcBg.enabled = prog > 0; arc.fillAmount = prog; arc.color = p.care > 0 ? Pal.Lime : a.charge > 0 ? Pal.Teal : Pal.Gold;
            bigAmmo.text = p.care > 0 ? p.care == 1 ? "VENDÁNDOTE" : "INYECTÁNDOTE" : d.mag > 0 && d.slot < 2 && !d.endless ? (a.reloadLeft > 0 ? "RECARGANDO" : a.S.ammo <= d.mag * .3f ? a.S.ammo.ToString() : "") : "";
            bigAmmo.color = p.care > 0 ? Pal.Lime : a.S.ammo == 0 ? Pal.Gold : Pal.Coral;

            // Daño recibido
            hurtA = Mathf.MoveTowards(hurtA, 0, dt * 1.1f);
            float low = p.alive && p.hp < Fighter.Max * .35f ? .22f + Mathf.Sin(Time.time * 6) * .08f : 0;
            vignette.color = Pal.A(Pal.Coral, Mathf.Max(hurtA * .75f, low));
            dmgArrow.color = Pal.A(Pal.Coral, hurtA);
            Vector3 to = hurtFrom - p.transform.position;
            dmgArrow.rectTransform.localEulerAngles = new Vector3(0, 0, -Mathf.DeltaAngle(p.yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg));

            // Vida
            float h = p.hp / Fighter.Max; lag = h > lag ? h : Mathf.MoveTowards(lag, h, dt * .6f);
            hpFill.sizeDelta = new Vector2(508 * h, 22); hpLag.sizeDelta = new Vector2(508 * lag, 22);
            hpFill.GetComponent<Image>().color = h < .35f ? Pal.Coral : Pal.Teal;
            hpText.text = Mathf.CeilToInt(p.hp).ToString();
            for (int i = 0; i < 2; i++) { float v = Mathf.Clamp01(p.motor.dashes - i); dashes[i].fillAmount = v; dashes[i].color = v >= 1 ? Pal.Lime : Pal.A(Pal.Lime, .45f); }
            for (int i = 0; i < 6; i++) { bool gone = i < 4 && (p.lost >> i & 1) != 0; limbs[i].color = gone ? Pal.A(Pal.Coral, .28f) : (p.cuts & (i < 4 ? 4 << i : i == 4 ? 3 : 64)) != 0 ? Pal.Coral : p.wounded ? Pal.Gold : (p.wraps & (i < 4 ? 4 << i : i == 4 ? 3 : 64)) != 0 ? Pal.C(0x9FC7B8) : Pal.Cream; }
            bool cares = p.Role != 1; kit.text = !cares ? "" : (Cfg.Touch ? "Vendas  " : "[X]  Vendas  ") + p.bands + (char)10 + (Cfg.Touch ? "Jeringas  " : "[Z]  Jeringas  ") + p.shots; kit.color = cares && p.alive && (p.wounded || p.bleed > 0 || p.cuts != 0) ? Pal.Gold : Pal.Cream;
            bool bl = p.alive && p.bleed > 0; if (bleedBg.gameObject.activeSelf != bl) bleedBg.gameObject.SetActive(bl); if (bl) { bleedT.text = "TE DESANGRAS   " + Mathf.CeilToInt(p.bleed) + " s   ·   " + (Cfg.Touch ? "TOCA VENDA" : "VENDA: X"); bleedBg.color = Pal.A(Pal.C(0x7A0D16), .8f + Mathf.Sin(Time.time * (p.bleed < 10 ? 12 : 5)) * .18f); }
            touch.Show("band", cares && p.bands > 0); touch.Show("shot", cares && p.shots > 0); touch.Show("roll", p.Legs == 2); touch.Show("arms", Practice.On); near = g.state == Game.State.Fight && p.alive && !p.grab ? Agarre.Reach(p) : null; touch.Show("grab", p.grab || near);
            speed.text = (p.motor.FlatSpeed * 3.6f).ToString("0") + " km/h";

            for (int i = 0; i < 4; i++)
            {
                var s = a.slots[i]; if (slotBg[i].gameObject.activeSelf == (s == null)) slotBg[i].gameObject.SetActive(s != null); if (s == null) continue;
                bool cur = i == a.cur;
                slotBg[i].color = cur ? Pal.A(s.d.color, .92f) : Pal.A(Pal.Ink, .7f);
                slotName[i].text = s.d.name; slotName[i].color = slotAmmo[i].color = cur ? Pal.Ink : Pal.Cream;
                slotAmmo[i].text = s.d.kind == Kind.Melee ? "—" : i == 2 && s.d.kind == Kind.Power ? (p.chain ? "…" : s.cool > 0 ? Mathf.CeilToInt(s.cool) + " s" : "LISTA") : i == 3 ? (s.d.killer && p.axe ? (p.axe.Ready ? "¡LLAMAR!" : "…") : s.d.kind == Kind.Power && p.motor.ceil ? "¡CAER!" : s.d.id == "sigilo" && p.Dark ? "OCULTO" : s.cool > 0 ? Mathf.CeilToInt(s.cool) + " s" : "LISTA") : s.d.endless ? "INFINITAS" : s.ammo + "/" + s.d.mag;
                slotCool[i].fillAmount = (i == 3 || s.d.kind == Kind.Power) && s.cool > 0 ? 1 - s.cool / s.d.cooldown : 0;
            }

            // Marcador
            if (g.Chaos) { int best = 0; foreach (var f in g.fighters) if (f != p) best = Mathf.Max(best, f.kills); scoreA.text = p.kills.ToString(); scoreB.text = best.ToString(); }
            else if (Practice.On) { int up = 0; foreach (var f in g.fighters) if (f.alive && f.bot) up++; scoreA.text = p.kills.ToString(); scoreB.text = up.ToString(); }
            else if (g.Hunt) { int up = 0; foreach (var f in g.fighters) if (f.alive && f.Role == 2) up++; scoreA.text = up.ToString(); scoreB.text = Hunt.I.DoneCount + "/" + Hunt.Need; }
            else { scoreA.text = g.Mine.ToString(); scoreB.text = g.Theirs.ToString(); }
            float tm = g.state == Game.State.Fight ? Mathf.Max(0, g.timer) : g.state == Game.State.Countdown ? (g.Chaos ? 300 : g.Hunt ? Hunt.Limit : 120) : 0;
            clock.text = Practice.On ? "PRÁCTICA" : g.Zone ? "ZONA" : $"{(int)tm / 60}:{(int)tm % 60:00}";

            Shop.showT -= dt; coin.text = Shop.showT > 0 ? "+" + Shop.Say(Shop.last) : ""; coin.canvasRenderer.SetAlpha(Mathf.Clamp01(Shop.showT * 2));
            flashT -= dt;
            banner.text = g.state == Game.State.Countdown ? g.banner : flashT > 0 ? flash : !p.alive && g.state == Game.State.Fight ? (p.escaped ? "¡ESCAPASTE!" : "ELIMINADO") : p.stun > 0 ? "ATURDIDO" : p.stuckAxe ? "¡HACHA CLAVADA!" : g.banner;
            sub.text = g.state == Game.State.Countdown ? Mathf.CeilToInt(g.timer) + (g.sub != "" ? "   ·   " + g.sub : "") : !p.alive && g.state == Game.State.Fight ? (g.Chaos || Practice.On ? "Vuelves en " + Mathf.CeilToInt(Mathf.Max(0, p.respawn)) : g.Hunt ? "Los demás siguen dentro" : "Tu equipo sigue luchando") : p.Finishing ? "" : p.heldBy ? (Cfg.Touch ? "Toca SALTO muchas veces para soltarte" : "Pulsa Espacio muchas veces para soltarte") : p.grab ? (p.grab.hp <= Agarre.Weak ? (Cfg.Touch ? "AGARRAR: ¡REMATE!" : "H: ¡REMATE!") : (Cfg.Touch ? "Golpéalo o dispárale  ·  AGARRAR: lanzarlo" : "Golpéalo o dispárale   ·   H: lanzarlo")) : near ? (Cfg.Touch ? "AGARRAR a " : "H: agarrar a ") + near.nick : p.hooked ? "¡Te arrastra! Un golpe al asesino te suelta" : p.axe && p.axe.Ready ? (Cfg.Touch ? "Toca LLAMAR para recuperar el hacha" : "Clic derecho o G: llamar al hacha") : p.Role == 1 && p.motor.ceil ? (Cfg.Touch ? "Toca tu habilidad para caer encima  ·  SALTO: soltarte" : "Clic derecho: caer encima   ·   Espacio: soltarte") : p.Role == 1 && p.Dark ? "Ojos apagados: no te oyen" : g.sub;
            hint.text = Cfg.Touch ? "" : (g.InLobby ? "Esc: menú y bots   ·   " : Practice.On ? (Practice.Beast ? "B: asesinos gratis" : "B: armas gratis") + "   ·   Esc: cambiar de modo o salir   ·   " : "Esc: pausa y armas   ·   ") + "V: cámara   ·   T: hablar" + (char)10 + "M: micrófono   ·   N: callar a los bots" + (Net.On ? (char)10 + "SALA " + Net.code + "  (" + (Net.peers.Count + 1) + ")" : "");

            foreach (var f in feed) { f.age += dt; f.t.canvasRenderer.SetAlpha(Mathf.Clamp01(5.5f - f.age)); }
            var cam = PlayerRig.I.cam;
            foreach (var q in pops)
            {
                q.age += dt; bool vis = q.age < .8f;
                if (vis)
                {
                    Vector3 s = cam.WorldToScreenPoint(q.w); vis = s.z > 0;
                    q.t.rectTransform.position = new Vector3(s.x + q.side * q.age * canvas.scaleFactor * 1.5f, s.y + (70 * q.age - 40 * q.age * q.age) * 1.6f * canvas.scaleFactor, 0);
                    q.t.canvasRenderer.SetAlpha(Mathf.Clamp01((.8f - q.age) * 4));
                }
                q.t.enabled = vis;
            }
        }
    }
}
