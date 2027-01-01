using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // The atlases and Ko-fi's button carry printed words and the floor is seen at a slant, so they get finer ASTC blocks than the usual 6x6 and
    // slanted-view filtering. The trim sheet has neither.
    sealed class FacilityTextureImport : AssetPostprocessor
    {
        // The most a texture may measure on Quest.
        internal const int LargestSide = 2048;
        // The brightest light Quest's Lightmap Encoding Low can store: 2 to the power of 2.2, in linear light.
        internal const float BrightestOnQuest = 4.59f;
        // Compressing a dot in a dark block brightens it by up to a twentieth, so it is dimmed to below the limit.
        const float DimmedDot = 4.2f;
        const int LoneDots = 16;
        const string LightmapFolder = "Assets/Scenes/TestField/", LightmapEnding = "_final.hdr";

        bool IsLightmap => assetPath.StartsWith(LightmapFolder) && assetPath.EndsWith(LightmapEnding);

        void OnPreprocessTexture()
        {
            if (assetPath == SiteMeshes.SkyPath) PrepareSky((TextureImporter)assetImporter);
            if (IsLightmap) PrepareLightmap((TextureImporter)assetImporter);
            var repeats = assetPath == HallTrim.TexturePath || assetPath == HallTrim.FloorPath;
            if (!repeats && assetPath != FacilityAtlas.TexturePath(FacilityAtlas.Facility) && assetPath != FacilityAtlas.TexturePath(FacilityAtlas.Site) && assetPath != StandingBoards.KoFiPicture) return;
            var plain = assetPath == HallTrim.TexturePath;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = LargestSide;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.wrapModeU = repeats ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.wrapModeV = assetPath == HallTrim.FloorPath ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = plain ? 2 : 8;
            importer.isReadable = false;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = LargestSide,
                format = plain ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_5x5,
            });
        }

        static void PrepareLightmap(TextureImporter importer)
        {
            SetLightmapFormat(importer, "Standalone", TextureImporterFormat.BC6H);
            // Quest lightmaps are 8-bit (Android Lightmap Encoding Low), which the HDR format compresses to noise.
            SetLightmapFormat(importer, "Android", TextureImporterFormat.ASTC_4x4);
        }

        void OnPostprocessTexture(Texture2D texture)
        {
            if (!IsLightmap) return;
            EvenOutBlocks(texture);
            DimLoneDots(texture);
        }

        // A few dots right beside a lamp come out brighter than Quest can store, so they shine as bright there as on PC. More than
        // a few are a lamp that is too strong, which stays as it is for Check Upload to report.
        static void DimLoneDots(Texture2D lightmap)
        {
            var light = lightmap.GetPixels();
            var dots = Enumerable.Range(0, light.Length).Where(texel => light[texel].maxColorComponent > DimmedDot).ToArray();
            if (dots.Length == 0 || dots.Length > LoneDots) return;
            foreach (var texel in dots) light[texel] *= DimmedDot / light[texel].maxColorComponent;
            lightmap.SetPixels(light);
        }

        // A compressed block that spans pitch black and bright light has no precision left for colour, which shows as coloured
        // squares on plain walls. Black texels lie hidden behind columns and cabinets, so they take the light beside them.
        static void EvenOutBlocks(Texture2D lightmap)
        {
            const int side = 4;
            const float hidden = 0.02f, darkestShare = 1f / 6f;
            var light = lightmap.GetPixels();
            var block = new int[side * side];
            for (var top = 0; top + side <= lightmap.height; top += side)
            for (var left = 0; left + side <= lightmap.width; left += side)
            {
                for (var index = 0; index < block.Length; index++) block[index] = (top + index / side) * lightmap.width + left + index % side;
                var seen = block.Where(texel => light[texel].maxColorComponent >= hidden).ToArray();
                if (seen.Length == 0) continue;
                var beside = seen.Aggregate(Color.clear, (sum, texel) => sum + light[texel]) / seen.Length;
                var darkest = seen.Max(texel => light[texel].maxColorComponent) * darkestShare;
                foreach (var texel in block)
                {
                    var brightest = light[texel].maxColorComponent;
                    if (brightest < hidden) light[texel] = beside;
                    else if (brightest < darkest) light[texel] *= darkest / brightest;
                }
            }
            lightmap.SetPixels(light);
        }

        static void SetLightmapFormat(TextureImporter importer, string platform, TextureImporterFormat format)
        {
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = platform, overridden = true, maxTextureSize = LargestSide, format = format, compressionQuality = (int)TextureCompressionQuality.Best,
            });
        }

        // Always seen from one distance, so it needs no smaller copies.
        static void PrepareSky(TextureImporter importer)
        {
            importer.maxTextureSize = LargestSide;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = LargestSide, format = TextureImporterFormat.ASTC_6x6,
            });
        }
    }
}
