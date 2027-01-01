using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // The dark line where the standing boards' feet meet the floor: a foot is thinner than a texel of the floor's lightmap.
    static class FootShadows
    {
        const string RootName = "FootShadows";
        static readonly string[] Stands = { "AreaBoard", "BayBoardStand", "DeepCabinetStand", "DirectoryBoard", "GunSignStand", "KitBoardStand", "LayerSignStand", "NoteStand", "ReadoutStand", "SecretLockStand", "SecretPanelStand" };

        [MenuItem("Tools/Test Field/Lay Foot Shadows")]
        public static void Lay()
        {
            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            var feet = roots.SelectMany(root => root.GetComponentsInChildren<MeshFilter>()).Where(part => Stands.Contains(part.name))
                .SelectMany(stand => BoardMeshes.Feet(stand.sharedMesh.bounds.size.x).Select(foot => stand.transform.localToWorldMatrix * Matrix4x4.Translate(foot))).ToArray();
            foreach (var old in roots.Where(root => root.name == RootName)) Object.DestroyImmediate(old);
            var holder = new GameObject(RootName);
            ShadowCards.Stamp(holder.transform, "BoardFeetShadow", BoardMeshes.Foot, feet);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Foot shadows: {feet.Length} feet of {feet.Length / 2} boards, in one draw.");
        }
    }
}
