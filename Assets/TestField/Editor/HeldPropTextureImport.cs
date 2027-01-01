using UnityEditor;

namespace TestField.Building
{
    // A held prop fills little of the view, so its maps stay small.
    sealed class HeldPropTextureImport : AssetPostprocessor
    {
        const string Folder = "Assets/TestField/Textures/Weapons/";
        const int LargestSide = 1024;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            if (assetPath.EndsWith("Normal.png")) importer.textureType = TextureImporterType.NormalMap;
            else importer.sRGBTexture = !assetPath.EndsWith("MetallicSmoothness.png");
            importer.maxTextureSize = LargestSide;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.isReadable = false;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = LargestSide, format = TextureImporterFormat.ASTC_6x6,
            });
        }
    }
}
