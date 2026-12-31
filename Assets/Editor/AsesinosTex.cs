using UnityEditor;

/// La transparencia de la pintura de los asesinos guarda que partes son de metal.
public class AsesinosTex : AssetPostprocessor
{
    void OnPreprocessTexture() { if (!assetPath.Contains("/Resources/Asesinos/")) return; var t = (TextureImporter)assetImporter; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.anisoLevel = 4; t.maxTextureSize = 2048; }
}
