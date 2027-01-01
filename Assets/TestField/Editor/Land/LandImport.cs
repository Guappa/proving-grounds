using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    sealed class LandImport : AssetPostprocessor
    {
        const int LargestSide = 1024;
        static readonly string[] Repeating = { "/Grass.png", "/Soil.png", "/Tree.png", "/RockGrain.png", "/BarkGrain.png" }, SeenAtALowAngle = { "/Grass.png", "/Soil.png" }, Values = { "/RockGrain.png", "/BarkGrain.png", "/NearBuilding.png" };

        bool IsOurs => assetPath.StartsWith(LandBuilder.Folder + "/");

        void OnPreprocessTexture()
        {
            if (!IsOurs) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = LargestSide;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = Repeating.Any(assetPath.EndsWith) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.anisoLevel = SeenAtALowAngle.Any(assetPath.EndsWith) ? 4 : 1;
            importer.sRGBTexture = !Values.Any(assetPath.EndsWith);
            // Smaller copies keep as much leaf as the full picture, or crowns thin out with distance.
            importer.mipMapsPreserveCoverage = assetPath.EndsWith("Cards.png");
            importer.alphaTestReferenceValue = LandBuilder.LeafCut;
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = LargestSide, format = TextureImporterFormat.ASTC_6x6 });
        }

        void OnPreprocessModel()
        {
            if (!IsOurs) return;
            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = importer.importLights = false;
            importer.generateSecondaryUV = false;
            // Only the oaks near a player are drawn as they are; the rest is copied into merged meshes.
            importer.isReadable = !(assetPath.Contains("/Oak") && assetPath.EndsWith("Cards.fbx"));
        }
    }
}
