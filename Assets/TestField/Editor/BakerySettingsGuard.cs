#if BAKERY_INCLUDED
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // a script reload resets Bakery's window statics, which then overwrite the scene's stored settings, so these go back each time
    [InitializeOnLoad]
    static class BakerySettingsGuard
    {
        const string OutputPath = "Scenes/TestField";
        const float FinalTexelsPerUnit = LightmapUnwrap.TexelsPerMetre;
        const int FinalMaxLightmapSize = 2048;
        // rendering at twice the kept density and scaling the colour maps down on import averages each kept texel over four
        const int Supersample = 2;
        const float TexelsPerUnit = FinalTexelsPerUnit * Supersample;
        const int MaxLightmapSize = FinalMaxLightmapSize * Supersample;
        // Bakery divides by 2^(int)((1 - value) * 6); the half step keeps float rounding from landing one power short
        static readonly float ColorMapScale = 1f - (Mathf.Log(Supersample, 2f) + 0.5f) / 6f;
        // the atlas padding is counted in rendered texels, so it grows with the supersampling to stay 3 texels after scaling
        const int AtlasPaddingTexels = 3 * Supersample;
        const int Bounces = 4;
        const int Samples = 16;
        // 0 keeps Light Meshes from sharing a launch, where a wall gets the light of the lamps behind it; the lamps are point lights, which Bakery always joins
        const int LightMeshBatchLimit = 0;
        // under rows of lamps direct shadows wash out, so the dark where things meet comes from occlusion, as strong as on the unbaked pieces
        const float ContactReach = ShadowCards.ContactReach, ContactStrength = ShadowCards.ContactStrength;
        const int ContactSamples = 64;
        const ftRenderLightmap.RenderMode Mode = ftRenderLightmap.RenderMode.FullLighting;
        const string TempScenePath = "Assets/Bakery/_tempScene.unity";
        const string TempSceneDataPath = "Assets/Bakery/_tempScene";

        static BakerySettingsGuard()
        {
            ftRenderLightmap.OnPreFullRender += (sender, _) =>
            {
                Apply(sender as ftRenderLightmap);
                EditorApplication.update -= RemoveTempSceneWhenIdle;
                EditorApplication.update += RemoveTempSceneWhenIdle;
                EditorApplication.update += ReleaseLightmapFiles();
            };
            EditorSceneManager.sceneOpened += (_, _) => Apply(null);
            EditorApplication.delayCall += () => Apply(null);
        }

        // the editor keeps asset files mapped until its cached handles close and a garbage collection finalizes their views, and Windows
        // refuses to rewrite a mapped file, so a bake writing a lightmap over one fails with "Invalid argument"; both run until the bake ends
        static EditorApplication.CallbackFunction ReleaseLightmapFiles()
        {
            var nextCollection = 0d;
            EditorApplication.CallbackFunction release = null;
            release = () =>
            {
                AssetDatabase.ReleaseCachedFileHandles();
                if (EditorApplication.timeSinceStartup >= nextCollection)
                {
                    System.GC.Collect();
                    nextCollection = EditorApplication.timeSinceStartup + 1;
                }
                if (!ftRenderLightmap.bakeInProgress) EditorApplication.update -= release;
            };
            return release;
        }

        // the Builder counts the probe pass's leftover scene as a second world; Bakery may still hold it, so the delete retries
        static void RemoveTempSceneWhenIdle()
        {
            if (ftRenderLightmap.bakeInProgress || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadMainAssetAtPath(TempScenePath) != null) AssetDatabase.DeleteAsset(TempScenePath);
            if (AssetDatabase.IsValidFolder(TempSceneDataPath)) AssetDatabase.DeleteAsset(TempSceneDataPath);
            if (AssetDatabase.LoadMainAssetAtPath(TempScenePath) == null && !AssetDatabase.IsValidFolder(TempSceneDataPath))
                EditorApplication.update -= RemoveTempSceneWhenIdle;
        }

        static void Apply(ftRenderLightmap window)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorSceneManager.GetActiveScene().path != FacilityBuilder.ScenePath) return;

            var project = ftLightmaps.GetProjectSettings();
            // the app runs no Bakery scripts, so maps link through Unity's LightingDataAsset, which needs the probe render too
            if (!project.newLightingDataPatch || !project.autoRenderRefProbes || project.texelPaddingForDefaultAtlasPacker != AtlasPaddingTexels)
            {
                project.newLightingDataPatch = true;
                project.autoRenderRefProbes = true;
                project.texelPaddingForDefaultAtlasPacker = AtlasPaddingTexels;
                EditorUtility.SetDirty(project);
            }

            var storage = ftRenderLightmap.FindRenderSettingsStorage();
            bool changed = storage.renderSettingsTexelsPerUnit != TexelsPerUnit || storage.renderSettingsMaxAutoResolution != MaxLightmapSize
                || storage.renderSettingsBounces != Bounces || storage.renderSettingsGISamples != Samples
                || storage.renderSettingsUserRenderMode != (int)Mode
                || storage.renderSettingsRenderDirMode != (int)ftRenderLightmap.RenderDirMode.None
                || storage.renderSettingsLightProbeMode != (int)ftRenderLightmap.LightProbeMode.L2
                || !storage.renderSettingsUseScenePath || storage.renderSettingsOutPath != OutputPath || !storage.renderSettingsRTXMode
                || storage.renderSettingsUnwrapUVs || storage.renderSettingsTexelsColor != ColorMapScale
                || storage.renderSettingsBatchAreaLightSampleLimit != LightMeshBatchLimit
                || storage.renderSettingsHackAOIntensity != ContactStrength || storage.renderSettingsHackAORadius != ContactReach
                || storage.renderSettingsHackAOSamples != ContactSamples || !storage.renderSettingsHackAOSofter;
            if (changed)
            {
                storage.renderSettingsTexelsPerUnit = TexelsPerUnit;
                storage.renderSettingsMaxAutoResolution = MaxLightmapSize;
                storage.renderSettingsBounces = Bounces;
                storage.renderSettingsGISamples = Samples;
                storage.renderSettingsUserRenderMode = (int)Mode;
                // RNM and SH need Bakery's shaders, which the app doesn't have
                storage.renderSettingsRenderDirMode = (int)ftRenderLightmap.RenderDirMode.None;
                storage.renderSettingsLightProbeMode = (int)ftRenderLightmap.LightProbeMode.L2;
                storage.renderSettingsUseScenePath = true;
                storage.renderSettingsOutPath = OutputPath;
                // the legacy CUDA baker fails on current GPUs before Bakery falls back to the RTX one
                storage.renderSettingsRTXMode = true;
                // every generated mesh comes with its own lightmap UVs
                storage.renderSettingsUnwrapUVs = false;
                storage.renderSettingsTexelsColor = ColorMapScale;
                storage.renderSettingsBatchAreaLightSampleLimit = LightMeshBatchLimit;
                storage.renderSettingsHackAOIntensity = ContactStrength;
                storage.renderSettingsHackAORadius = ContactReach;
                storage.renderSettingsHackAOSamples = ContactSamples;
                // openness to the power of the strength, where Bakery's plain blend clips narrow gaps to pitch black
                storage.renderSettingsHackAOSofter = true;
                EditorUtility.SetDirty(storage);
                EditorSceneManager.MarkSceneDirty(storage.gameObject.scene);
                Debug.Log($"Bakery settings restored: {Mode}, rendered at {TexelsPerUnit} texels/m up to {MaxLightmapSize}, kept at {FinalTexelsPerUnit} up to {FinalMaxLightmapSize}, {Bounces} bounces, L2 probes, RTX, contact shading {ContactReach} m at {ContactStrength}, output {OutputPath}.");
            }

            var target = window != null ? window : ftRenderLightmap.instance;
            if (target == null) return;
            target.LoadRenderSettings();
            // a bake checks its output folder before this hook runs, so the folder is checked again with the restored path
            var validate = typeof(ftRenderLightmap).GetMethod("ValidateOutputPath", BindingFlags.Instance | BindingFlags.NonPublic);
            if (validate == null)
            {
                Debug.LogWarning("Bakery settings: this Bakery version has no ValidateOutputPath, so the restored output folder isn't checked before the bake. " +
                                 "Check Bakery's output path in its window, and update BakerySettingsGuard.cs for the new Bakery.");
                return;
            }
            validate.Invoke(target, null);
        }
    }
}
#endif
