using System.Linq;
using BS.SDKEditor.BuildChecks;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // A saved mesh with Read/Write on is kept twice in a headset's memory. The SDK's checklist names the ones nothing reads.
    static class MeshCopies
    {
        const string Check = "assets.readable-meshes";

        [MenuItem("Tools/Test Field/Free Mesh Copies")]
        static void Free()
        {
            var named = BuildChecklist.Run(SceneManager.GetActiveScene().path, null, true, null).Issues.Where(issue => issue.CheckId == Check).SelectMany(issue => issue.Targets).Select(target => target.Asset).OfType<Mesh>();
            // The SDK's build turns it back on for model files, so only our own mesh files can go without.
            var meshes = named.Where(mesh => !(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(mesh)) is ModelImporter)).ToArray();
            foreach (var mesh in meshes)
            {
                using var data = new SerializedObject(mesh);
                data.FindProperty("m_IsReadable").boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(mesh);
            }
            Debug.Log($"Free Mesh Copies: {meshes.Length} meshes keep one copy.");
        }
    }
}
