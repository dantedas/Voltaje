using System.Text;
using UnityEditor;
using UnityEngine;

/// Importacion del robot Caldera: clips clasicos, sin materiales propios y texturas con su espacio de color.
class CalderaImport : AssetPostprocessor
{
    static readonly string[] Loops = { "Quieto", "Caminar", "Correr", "EnElAire", "Escalar", "Aturdido", "CorrerParedDerecha", "CorrerParedIzquierda", "JalarCadena", "Nadar", "Flotar", "Bucear", "BucearQuieto" };
    bool Mine => assetPath.Contains("/Resources/Caldera/");
    void OnPreprocessModel()
    {
        if (!Mine) return; var m = (ModelImporter)assetImporter; m.animationType = ModelImporterAnimationType.Legacy; m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; m.isReadable = true; m.importCameras = m.importLights = false; m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction; m.importTangents = ModelImporterTangents.CalculateMikk; m.optimizeGameObjects = false;
    }
    void OnPreprocessAnimation()
    {
        if (!Mine) return; var m = (ModelImporter)assetImporter; var l = m.defaultClipAnimations;
        foreach (var c in l) { string n = c.name; int i = n.LastIndexOf('|'); if (i >= 0) n = n.Substring(i + 1); n = n.Substring(n.LastIndexOf('_') + 1); c.name = n; bool loop = System.Array.IndexOf(Loops, n) >= 0; c.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever; c.loopTime = loop; }
        m.clipAnimations = l;
    }
    void OnPreprocessTexture()
    {
        if (!Mine) return; var t = (TextureImporter)assetImporter; t.maxTextureSize = 2048; t.anisoLevel = 4; t.alphaIsTransparency = false; if (assetPath.Contains("_normal")) t.textureType = TextureImporterType.NormalMap; if (assetPath.Contains("_metal")) t.sRGBTexture = false;
    }

    public static void Informe()
    {
        var b = new StringBuilder(); var L = new GameObject("l").AddComponent<Light>(); L.type = LightType.Directional; L.intensity = 1.3f; L.transform.eulerAngles = new Vector3(35, 150, 0); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.45f, .47f, .5f);
        foreach (var f in new[] { "Caldera", "PP" })
        {
            var a = Resources.Load<GameObject>("Caldera/" + f); var o = Object.Instantiate(a); b.AppendLine("##### " + f); void W(Transform t, int d) { b.AppendLine(new string(' ', d) + $"{t.name} p{t.position:F3} e{t.lossyScale:F2} f{t.forward:F2} u{t.up:F2}"); foreach (Transform c in t) W(c, d + 1); } W(o.transform, 0);
            foreach (var x in AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Caldera/" + f + ".fbx")) if (x is AnimationClip c && !c.name.StartsWith("__")) b.AppendLine($"CLIP {c.name} {c.length:F2} {c.wrapMode}");
            AnimationClip Cl(string n) { foreach (var x in AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Caldera/" + f + ".fbx")) if (x is AnimationClip c && c.name == n) return c; return null; }
            foreach (var r in o.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; string s = ""; for (int i = 0; i < ms.Length; i++) { string n = ms[i] ? ms[i].name : "nada"; s += n + ";"; ms[i] = Skin(n); } r.sharedMaterials = ms; b.AppendLine($"MALLA {r.name} {r.GetType().Name} {s} {r.bounds.min:F2} {r.bounds.max:F2}" + (r is SkinnedMeshRenderer q ? $" v{q.sharedMesh.vertexCount} t{q.sharedMesh.triangles.Length / 3} h{q.bones.Length}" : "")); if (r is SkinnedMeshRenderer z) z.updateWhenOffscreen = true; }
            var cam = new GameObject("c").AddComponent<Camera>(); cam.backgroundColor = new Color(.3f, .33f, .38f); cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = .02f; var rt = new RenderTexture(500, 700, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            void Shot(string n, string clip, float k, Vector3 p, Vector3 look, float fov) { var c = Cl(clip); if (c) c.SampleAnimation(o, c.length * k); cam.fieldOfView = fov; cam.transform.position = p; cam.transform.LookAt(look); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(500, 700, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 500, 700), 0, 0); System.IO.File.WriteAllBytes("cal_" + n + ".png", t.EncodeToPNG()); }
            if (f == "PP") { int i = 0; foreach (var n in new[] { "Quieto", "Atacar", "Correr", "LanzarCadena" }) Shot("p" + i++, n, i == 2 ? .4f : i == 4 ? .5f : .1f, Vector3.zero, Vector3.forward, 65); foreach (var n in new[] { "Quieto" }) { Cl(n).SampleAnimation(o, 0); foreach (var r in o.GetComponentsInChildren<Renderer>()) b.AppendLine($"QUIETO {r.name} {r.bounds.min:F2} {r.bounds.max:F2}"); } }
            else { Cl("Quieto").SampleAnimation(o, 0); var u = new Bounds(); bool fi = true; foreach (var r in o.GetComponentsInChildren<Renderer>()) { if (fi) { u = r.bounds; fi = false; } else u.Encapsulate(r.bounds); } b.AppendLine($"ALTO {u.min:F2} {u.max:F2}"); var m = u.center; float h = u.size.y; Shot("0", "Quieto", 0, m + new Vector3(0, 0, h * 1.7f), m, 40); Shot("1", "Quieto", 0, m + new Vector3(h, .1f * h, h * 1.3f), m, 40); var hd = m + Vector3.up * h * .33f; Shot("2", "Quieto", 0, hd + new Vector3(.1f * h, 0, h * .6f), hd, 40); Shot("3", "Quieto", 0, m - new Vector3(0, 0, h * 1.7f), m, 40); Shot("4", "Correr", .3f, m + new Vector3(h * 1.5f, 0, h * .8f), m, 40); Shot("5", "Atacar", .4f, m + new Vector3(h * .7f, 0, h * 1.6f), m, 40); }
            Object.DestroyImmediate(o);
        }
        System.IO.File.WriteAllText("informe_caldera.txt", b.ToString()); if (Application.isBatchMode) EditorApplication.Exit(0);
    }
    static Material Skin(string n)
    {
        n = n.Split(' ')[0].Split('.')[0]; var m = new Material(Resources.Load<Shader>("Caldera/CalderaPiel")); Texture2D T(string s) => Resources.Load<Texture2D>("Caldera/" + n + s); if (!T("_color")) return m; m.mainTexture = T("_color"); m.SetTexture("_Nor", T("_normal")); m.SetTexture("_MR", T("_metal_y_lisura")); if (T("_brillo")) { m.SetTexture("_Glow", T("_brillo")); m.SetFloat("_GlowK", 4); } return m;
    }
}
