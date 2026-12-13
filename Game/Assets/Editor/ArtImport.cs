using UnityEditor;
using UnityEngine;

namespace Tidywick.Editor
{
    public sealed class ArtImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Art/") && !assetPath.StartsWith("Assets/Art/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.alphaIsTransparency = assetPath.EndsWith(".png");
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.isReadable = assetPath.EndsWith("Items.png") || assetPath.EndsWith("shore.png");
            importer.textureCompression = assetPath.EndsWith(".jpg") ?
                TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        }
    }
}
