using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Menu "Voltaje" del editor: prepara la escena y compila para PC y Android/Huawei.
public static class Compilar
{
    const string Scene = "Assets/Scenes/Voltaje.unity", Icon = "Assets/Icono.png";

    [MenuItem("Voltaje/1. Preparar proyecto")]
    public static void Preparar()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var l = new GameObject("Sol").AddComponent<Light>();
        l.type = LightType.Directional; l.shadows = LightShadows.Soft; l.transform.rotation = Quaternion.Euler(50, -30, 0);
        // La niebla se activa en la escena para que Unity incluya sus variantes de shader.
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        EditorSceneManager.SaveScene(s, Scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };

        PlayerSettings.companyName = "Voltaje"; PlayerSettings.productName = "Voltaje"; PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = false;
        PlayerSettings.SplashScreen.backgroundColor = new Color(.08f, .125f, .17f);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.voltaje.arena");
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.Android.renderOutsideSafeArea = true;
        PlayerSettings.gcIncremental = true;

        if (!File.Exists(Icon)) { File.WriteAllBytes(Icon, DrawIcon()); AssetDatabase.ImportAsset(Icon); }
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(Icon) }, IconKind.Any);
        AssetDatabase.SaveAssets();
    }

    // Rayo cortado sobre fondo tinta.
    static byte[] DrawIcon()
    {
        const int N = 512; var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        Vector2[] p = { new Vector2(300, 460), new Vector2(120, 235), new Vector2(238, 235), new Vector2(205, 52), new Vector2(395, 290), new Vector2(272, 290) };
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            bool In(float px, float py) { bool r = false; for (int i = 0, j = p.Length - 1; i < p.Length; j = i++) if (p[i].y > py != p[j].y > py && px < (p[j].x - p[i].x) * (py - p[i].y) / (p[j].y - p[i].y) + p[i].x) r = !r; return r; }
            Color c = new Color(.08f, .125f, .17f);
            if (x + y > 640) c = new Color(.12f, .71f, .66f);
            if (In(x - 16, y + 16)) c = new Color(1, .42f, .29f);
            if (In(x, y)) c = new Color(.78f, .94f, .3f);
            t.SetPixel(x, y, c);
        }
        return t.EncodeToPNG();
    }

    static void Build(BuildTarget target, string path)
    {
        Preparar();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = target, targetGroup = BuildPipeline.GetBuildTargetGroup(target), locationPathName = path });
        Debug.Log($"COMPILACION {target}: {r.summary.result}, {r.summary.totalErrors} errores, {r.summary.totalSize / 1048576} MB");
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }

    [MenuItem("Voltaje/2. Compilar para PC")]
    public static void PC() => Build(BuildTarget.StandaloneWindows64, "Builds/PC/Voltaje.exe");

    [MenuItem("Voltaje/3. Compilar APK (Huawei y Android)")]
    public static void Huawei()
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
#if UNITY_ANDROID
        // Las herramientas de Android estan en la carpeta del usuario, fuera de Unity.
        string h = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), "AndroidUnity");
        if (Directory.Exists(h)) { UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = Path.Combine(h, "OpenJDK"); UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = Path.Combine(h, "SDK"); UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = Path.Combine(h, "NDK"); }
#endif
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3, UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        EditorUserBuildSettings.buildAppBundle = false;
        Build(BuildTarget.Android, "Builds/Huawei/Voltaje.apk");
    }
}

/// Las voces de los bots van comprimidas.
class Voces : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("/Voz/")) return; var a = (AudioImporter)assetImporter; a.forceToMono = true; var s = a.defaultSampleSettings; s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .7f; a.defaultSampleSettings = s;
    }
}
#if UNITY_ANDROID
/// Permiso para oir los avisos de salas en la red wifi.
class Permisos : UnityEditor.Android.IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1;
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string f = Path.Combine(path, "src/main/AndroidManifest.xml"), x = File.ReadAllText(f);
        foreach (var p in new[] { "CHANGE_WIFI_MULTICAST_STATE", "ACCESS_WIFI_STATE" }) if (!x.Contains(p)) x = x.Replace("</manifest>", "  <uses-permission android:name=\"android.permission." + p + "\" />\n</manifest>");
        File.WriteAllText(f, x);
    }
}
#endif
