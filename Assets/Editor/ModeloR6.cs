using System.Text;
using UnityEditor;
using UnityEngine;

/// Ajustes de importacion del personaje R6: animacion por codigo, bucles y malla legible para trocearla.
class ModeloR6 : AssetPostprocessor
{
    static readonly string[] Once = { "Agacharse", "Deslizarse", "Disparar", "Recargar", "Saltar", "Aterrizar", "Atacar", "Girar", "Trepar", "DobleSalto", "Pasavallas", "Lanzar", "Sacar", "Atrapar", "Recibe", "SaltarAtras", "Voltereta", "Vendarse", "Inyectarse" };
    bool Mine => assetPath.Contains("/R6/");
    void OnPreprocessModel()
    {
        if (!Mine) return; var m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.Legacy; m.materialImportMode = ModelImporterMaterialImportMode.None; m.isReadable = true; m.importCameras = m.importLights = false; m.importAnimation = true; m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction; m.importTangents = ModelImporterTangents.CalculateMikk; m.optimizeGameObjects = false;
    }
    void OnPreprocessAnimation()
    {
        if (!Mine) return; var m = (ModelImporter)assetImporter; var l = m.defaultClipAnimations;
        foreach (var c in l) { int i = c.name.LastIndexOf('|'); if (i >= 0) c.name = c.name.Substring(i + 1); bool once = System.Array.Exists(Once, o => c.name.Contains(o)); c.wrapMode = once ? WrapMode.Once : WrapMode.Loop; c.loopTime = !once; }
        m.clipAnimations = l;
    }

    /// Informe de huesos, medidas y clips.
    public static void Informe()
    {
        var b = new StringBuilder();
        foreach (var p in new[] { "Assets/Resources/R6/R6.fbx", "Assets/Resources/R6/PP.fbx", "Assets/Resources/R6/Asesino.fbx" })
        {
            b.AppendLine("##### " + p); var o = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(p)); var ts = o.GetComponentsInChildren<Transform>(); Transform T(string n) => System.Array.Find(ts, q => q.name == n);
            void Walk(Transform t, int d) { b.AppendLine(new string(' ', d * 2) + $"{t.name} pos {t.position:F3} rot {t.eulerAngles:F1} esc {t.lossyScale:F3} adelante {t.forward:F2} arriba {t.up:F2}"); foreach (Transform c in t) Walk(c, d + 1); }
            Walk(o.transform, 0); bool pp = p.EndsWith("PP.fbx");
            string Box(string only) { var s = ""; foreach (var r in o.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (only != "" && !r.name.Contains(only)) continue; var m = new Mesh(); r.BakeMesh(m, true); var mn = Vector3.one * 99; var mx = -mn; foreach (var v in m.vertices) { var w = r.transform.TransformPoint(v); mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w); } s += $" {r.name} [{mn:F2} {mx:F2}]"; } return s; }
            b.AppendLine("MALLAS" + Box("")); foreach (var r in o.GetComponentsInChildren<Renderer>()) b.AppendLine($"  {r.GetType().Name} {r.name} mats {r.sharedMaterials.Length}" + (r is SkinnedMeshRenderer q ? $" v {q.sharedMesh.vertexCount} uv {q.sharedMesh.uv.Length} huesos {q.bones.Length}" : ""));
            foreach (var x in AssetDatabase.LoadAllAssetsAtPath(p)) if (x is AnimationClip c && !c.name.StartsWith("__"))
            {
                b.AppendLine($"CLIP {c.name} {c.length:F2}s {c.wrapMode}"); bool full = pp || c.name.StartsWith("Asesino") || c.name.Contains("Pared") || c.name.Contains("Trepar") || c.name.Contains("Escalar") || c.name.Contains("Pasa") || c.name.Contains("Doble") || c.name.Contains("Presa") || c.name.Contains("Atras") || c.name.Contains("Volt") || c.name.Contains("Vend") || c.name.Contains("Inye"); if (!full) continue;
                foreach (float k in new[] { 0f, .5f, 1f }) { if (k > 0 && pp && c.name.EndsWith("Quieto")) continue; c.SampleAnimation(o, c.length * k); var W = T("Arma"); b.AppendLine($"   {k:F1} raiz {T("Root").position:F2} arma {W.position:F2} ad {W.forward:F2} ar {W.up:F2} esc {W.lossyScale:F2} hombros {T("LeftShoulder").lossyScale:F2} {T("RightShoulder").lossyScale:F2}" + (pp && k == 0 ? Box("") : "")); }
            }
            Object.DestroyImmediate(o);
        }
        System.IO.File.WriteAllText("informe_r6.txt", b.ToString()); if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}