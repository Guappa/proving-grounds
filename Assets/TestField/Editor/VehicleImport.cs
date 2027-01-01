using UnityEditor;

namespace TestField.Building
{
    // The ridden craft from tools/craft: real size, their own normals, one set of small maps each.
    sealed class VehicleImport : AssetPostprocessor
    {
        const string Models = "Assets/TestField/Models/Vehicles/", Textures = "Assets/TestField/Textures/Vehicles/";
        const int LargestSide = 1024, GlowSide = 512;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Models)) return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importCameras = importer.importLights = importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            // The Builder turns it on for every model a scene uses.
            importer.isReadable = true;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Textures)) return;
            var importer = (TextureImporter)assetImporter;
            var side = assetPath.EndsWith("Emission.png") ? GlowSide : LargestSide;
            importer.sRGBTexture = !assetPath.EndsWith("MetallicSmoothness.png");
            importer.maxTextureSize = side;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.isReadable = false;
            importer.anisoLevel = 4;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = side, format = TextureImporterFormat.ASTC_6x6,
            });
        }
    }
}
