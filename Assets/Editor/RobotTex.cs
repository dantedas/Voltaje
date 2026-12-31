using UnityEditor;
using UnityEngine;

/// Ajustes de las texturas de los robots.
public class RobotTex : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/Robot/")) return; var t = (TextureImporter)assetImporter; bool n = assetPath.EndsWith("_n.png");
        t.textureType = TextureImporterType.Default; t.sRGBTexture = !n; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.anisoLevel = 6; t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Repeat; t.textureCompression = TextureImporterCompression.CompressedHQ; t.maxTextureSize = 512;
    }
}