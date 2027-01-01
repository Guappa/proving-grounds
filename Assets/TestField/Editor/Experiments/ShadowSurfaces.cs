using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Tells the shadow shaders where the ground is and which tables stand on it, as a shader can't look for them itself.
    static class ShadowSurfaces
    {
        const int Most = 16;

        // By the name of the drawn part: how high its top is that things lie on.
        static readonly Dictionary<string, float> Tables = new Dictionary<string, float>
        {
            ["TestBench"] = 0.75f, ["LayerBench"] = LayerPanels.TableTop, ["VaultPedestal"] = VaultHeist.TrayTop, ["GetawayBox"] = VaultHeist.BoxFloor,
        };

        // The gallery with rooms 11 and 12 and the arrival hall's south end, then room 14.
        static readonly Rect[] Floors = { Rect.MinMaxRect(-60f, -46f, 12f, -14f), Rect.MinMaxRect(-60f, -14f, -36f, 8f) };

        const string GroundPath = "Assets/TestField/Textures/ShadowGround.exr";
        // From the gallery's far rooms to the yard's end, and the highest ground a player can lay a thing on.
        static readonly Rect World = Rect.MinMaxRect(-62f, -48f, 100f, 143f);
        const float Cell = 0.25f, Highest = 1.7f, Deepest = 8f;

        // One height for each cell, so a shadow lies on ramps, steps and pits as well as floors. Where there is no ground, the nearest is taken.
        public static void MapGround(params Material[] looks)
        {
            int across = Mathf.RoundToInt(World.width / Cell), along = Mathf.RoundToInt(World.height / Cell);
            Physics.SyncTransforms();
            var heights = Enumerable.Range(0, across * along).Select(index => HeightAt(World.xMin + (index % across + 0.5f) * Cell, World.yMin + (index / across + 0.5f) * Cell)).ToArray();
            for (var index = 1; index < heights.Length; index++) if (float.IsNaN(heights[index])) heights[index] = heights[index - 1];
            for (var index = heights.Length - 2; index >= 0; index--) if (float.IsNaN(heights[index])) heights[index] = heights[index + 1];
            var picture = new Texture2D(across, along, TextureFormat.RFloat, false, true);
            picture.SetPixelData(heights, 0);
            File.WriteAllBytes(GroundPath, picture.EncodeToEXR(Texture2D.EXRFlags.OutputAsFloat | Texture2D.EXRFlags.CompressZIP));
            UnityEngine.Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(GroundPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(GroundPath);
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            foreach (var platform in new[] { "Standalone", "Android" }) importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.RHalf });
            importer.SaveAndReimport();
            foreach (var look in looks)
            {
                look.SetTexture("_Ground", AssetDatabase.LoadAssetAtPath<Texture2D>(GroundPath));
                look.SetVector("_GroundArea", new Vector4(World.xMin, World.yMin, World.width, World.height));
                EditorUtility.SetDirty(look);
            }
        }

        static float HeightAt(float x, float z) =>
            Physics.RaycastAll(new Vector3(x, Highest, z), Vector3.down, Highest + Deepest, 1 << LayerMask.NameToLayer("Default"), QueryTriggerInteraction.Ignore)
                .Where(hit => hit.rigidbody == null && hit.transform.root.name != "AltPlayFrost").Select(hit => hit.point.y).DefaultIfEmpty(float.NaN).Max();

        public static void Fit(Scene scene, params Material[] looks)
        {
            var found = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshRenderer>()).Where(part => Tables.ContainsKey(part.name))
                .Select(part => (area: Area(part.bounds.center.x, part.bounds.center.z, part.bounds.extents.x, part.bounds.extents.z), top: Tables[part.name]))
                .Concat(Floors.Select(floor => (area: Area(floor.center.x, floor.center.y, floor.width / 2f, floor.height / 2f), top: 0f))).ToArray();
            if (found.Length > Most) throw new InvalidOperationException($"The scene has {found.Length} surfaces that shadows fall on and the shaders know {Most}. Add more in ShadowSurfaces.hlsl and the two shaders that include it, or take a table out.");
            foreach (var look in looks)
            {
                for (var index = 0; index < Most; index++) look.SetVector("_Surface" + index, index < found.Length ? found[index].area : new Vector4(0f, 0f, -1f, -1f));
                for (var four = 0; four < Most / 4; four++)
                {
                    var tops = Vector4.zero;
                    for (var index = 0; index < 4; index++) tops[index] = four * 4 + index < found.Length ? found[four * 4 + index].top : 0f;
                    look.SetVector("_Tops" + "ABCD"[four], tops);
                }
                EditorUtility.SetDirty(look);
            }
        }

        static Vector4 Area(float x, float z, float halfX, float halfZ) => new Vector4(x, z, halfX, halfZ);
    }
}
