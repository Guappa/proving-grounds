using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AltspaceVRKit.SceneChecks;
using BS.SDKEditor.BuildChecks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // What has to hold before an upload is called ready, read from the saved scene without switching the build target.
    static class UploadCheck
    {
        static readonly BuildTarget[] Targets = { BuildTarget.StandaloneWindows64, BuildTarget.Android };
        static readonly MethodInfo EncodingGetter = typeof(PlayerSettings).GetMethod("GetLightmapEncodingQualityForPlatform", BindingFlags.NonPublic | BindingFlags.Static);
        // A loss of one part in a hundred is about one step of brightness on a screen, so nobody sees it.
        const float UnseenLoss = 1.01f;

        [MenuItem("Tools/Test Field/Check Upload")]
        static void Log() => Debug.Log(Report());

        public static string Report()
        {
            var scene = SceneManager.GetActiveScene();
            var problems = new List<string>();
            if (scene.isDirty) problems.Add("The scene has unsaved changes. Save it, then check again.");
            problems.AddRange(GraphLinkCheck.Problems());
            problems.AddRange(HallEcho.Problems(scene));
            problems.AddRange(HandsOnly.Problems(scene));
            problems.AddRange(TexturesTooBig(scene));
            problems.AddRange(LightmapFormats());
            problems.AddRange(LightTooBrightForLow());
            problems.AddRange(BakeRecord(scene));
            var floor = SpawnFloorCheck.Check(scene);
            if (floor.Failures > 0) problems.Add(floor.Text);
            var checklist = BuildChecklist.Run(scene.path, null, true, null);
            var verdict = problems.Count == 0 ? "ready" : $"NOT ready, {problems.Count} to fix";
            return $"Upload check: {verdict}. SDK checklist: {checklist.Summary}.{string.Concat(problems.Select(problem => "\n- " + problem))}";
        }

        // The SDK's checklist only advises here, and a picture whose shader counts texels breaks when Unity scales it down.
        static IEnumerable<string> TexturesTooBig(Scene scene)
        {
            foreach (var path in AssetDatabase.GetDependencies(scene.path, true).Where(path => path.StartsWith("Assets/")))
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                var android = importer.GetPlatformTextureSettings(BuildTargetGroup.Android.ToString());
                var allowed = android.overridden ? android.maxTextureSize : importer.maxTextureSize;
                importer.GetSourceTextureWidthAndHeight(out var width, out var height);
                if (Mathf.Min(Mathf.Max(width, height), allowed) > FacilityTextureImport.LargestSide)
                    yield return $"{path} is {width} x {height} px and may load at up to {allowed} on Quest, which should load no more than {FacilityTextureImport.LargestSide}. " +
                                 "Set the size in the script that makes it, or its Max Size for Android in the Inspector if nothing does.";
            }
        }

        // High encoding hands the compressor half floats and the lower ones 8-bit colours; a format made for the other kind writes coloured noise.
        static IEnumerable<string> LightmapFormats()
        {
            foreach (var path in LightmapSettings.lightmaps.Where(map => map.lightmapColor != null).Select(map => AssetDatabase.GetAssetPath(map.lightmapColor)))
            foreach (var target in Targets)
            {
                var settings = ((TextureImporter)AssetImporter.GetAtPath(path)).GetPlatformTextureSettings(BuildPipeline.GetBuildTargetGroup(target).ToString());
                if (!settings.overridden || settings.format == TextureImporterFormat.Automatic) continue;
                var encoding = EncodingOf(target);
                if (IsHdr(settings.format) != (encoding == "High"))
                    yield return $"{Path.GetFileName(path)} is compressed as {settings.format} for {target}, where Lightmap Encoding is {encoding}: its light turns to coloured noise there. " +
                                 "Set the format in FacilityTextureImport and reimport the lightmap.";
            }
        }

        static string EncodingOf(BuildTarget target) => EncodingGetter.Invoke(null, new object[] { target }).ToString();

        static IEnumerable<string> LightTooBrightForLow()
        {
            if (EncodingOf(BuildTarget.Android) != "Low") yield break;
            // Only High keeps the light as it was baked, so the peak can't be read on a target with another encoding.
            if (EncodingOf(EditorUserBuildSettings.activeBuildTarget) != "High")
            {
                yield return "The bake's brightest light can't be read on this build target. Switch to Windows, then check again.";
                yield break;
            }
            foreach (var map in LightmapSettings.lightmaps.Select(data => data.lightmapColor).Where(map => map != null))
            {
                var peak = PeakOf(map);
                if (peak > FacilityTextureImport.BrightestOnQuest * UnseenLoss)
                    yield return $"{map.name} holds light of {peak:F1}, and Quest's Lightmap Encoding Low cuts off everything above {FacilityTextureImport.BrightestOnQuest}. " +
                                 "Dim the lamps there and bake again, or set Android's Lightmap Encoding back to Normal in the Player settings.";
            }
        }

        static float PeakOf(Texture map)
        {
            var target = RenderTexture.GetTemporary(map.width, map.height, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var active = RenderTexture.active;
            Graphics.Blit(map, target);
            RenderTexture.active = target;
            var copy = new Texture2D(map.width, map.height, TextureFormat.RGBAFloat, false, true);
            copy.ReadPixels(new Rect(0f, 0f, map.width, map.height), 0, 0);
            var peak = copy.GetRawTextureData<Color>().Max(texel => texel.maxColorComponent);
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(copy);
            return peak;
        }

        static bool IsHdr(TextureImporterFormat format) =>
            format == TextureImporterFormat.BC6H || format == TextureImporterFormat.RGBAHalf || format == TextureImporterFormat.RGBAFloat ||
            format == TextureImporterFormat.RGB9E5 || format.ToString().Contains("HDR");

        static IEnumerable<string> BakeRecord(Scene scene)
        {
            var record = Path.Combine(AltspaceVRKit.SceneChecks.BakeRecord.RecordFolder, AssetDatabase.AssetPathToGUID(scene.path) + ".json");
            if (!File.Exists(record)) yield return "The bake has no record, so nothing can tell whether the light is still right. Bake, or have the creator accept the scene as baked.";
            var stale = LightingBuildGuard.Problem(scene);
            if (stale != null) yield return "The creator has to act first, or the build stops: " + stale;
        }
    }
}
