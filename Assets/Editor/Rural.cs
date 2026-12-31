using UnityEditor;
using UnityEngine;

/// Ajustes de las texturas de casas y arboles.
public class RuralTex : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Resources/Rural/")) return; var t = (TextureImporter)assetImporter; bool n = assetPath.EndsWith("_n.png"), leaf = assetPath.EndsWith("rama.png") || assetPath.EndsWith("hojas.png");
        t.textureType = TextureImporterType.Default; t.sRGBTexture = !n; t.mipmapEnabled = true; t.anisoLevel = 6; t.filterMode = FilterMode.Trilinear; t.wrapMode = leaf ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        t.textureCompression = n || leaf ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed; t.maxTextureSize = 1024; if (leaf) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .4f; }
    }
}
