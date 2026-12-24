using UnityEditor;
using UnityEngine;

namespace SwordAndSpirit.Editor
{
    /// <summary>Import settings for the painted pictures, so nobody has to remember them.</summary>
    class PaintedTextureRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_Project/Art/Textures/")) { return; }
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.wrapModeV = TextureWrapMode.Clamp;
            bool sky = assetPath.Contains("/Sky_");
            importer.wrapModeU = sky ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.mipmapEnabled = !sky;
            importer.alphaIsTransparency = !sky;
        }
    }
}
