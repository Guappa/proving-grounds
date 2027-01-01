using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // What players can pick up meets hands, floors and other things, and never a player's body.
    static class HandsOnly
    {
        const string PrefabFolder = "Assets/TestField/Prefabs", MenuPath = "Tools/Test Field/Keep Things Off Players";
        const int Bodies = 1 << LayerPanels.BodyLayer;

        // On the colliders, because the Latchkey's doorways write the same setting on the Rigidbody and empty it again.
        [MenuItem(MenuPath)]
        internal static void Fit()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play mode first: changes made while playing are thrown away.");
            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                using var prefab = new PrefabUtility.EditPrefabContentsScope(path);
                Keep(Solid(prefab.prefabContentsRoot));
            }
            var scene = SceneManager.GetActiveScene();
            var fitted = Keep(scene.GetRootGameObjects().SelectMany(Solid)) + StopPlayers(scene.GetRootGameObjects().SelectMany(Fixed));
            if (fitted > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"Keep things off players: {scene.GetRootGameObjects().SelectMany(Solid).Count()} colliders, {fitted} changed in the scene.");
        }

        internal static IEnumerable<string> Problems(Scene scene) =>
            Faults(scene.GetRootGameObjects().SelectMany(Solid).Where(Meets), "pushes players' bodies")
                .Concat(Faults(scene.GetRootGameObjects().SelectMany(Fixed).Where(LetsThrough), "is fixed in place and lets players walk through"));

        static IEnumerable<string> Faults(IEnumerable<Collider> solids, string fault) =>
            solids.Select(solid => $"{ShadowCheck.PathOf(solid.transform)} {fault}. Run {MenuPath} and save the scene.");

        static bool Meets(Collider solid) => (solid.excludeLayers & Bodies) == 0;

        static bool LetsThrough(Collider solid) => (solid.includeLayers & Bodies) == 0;

        static IEnumerable<Collider> Solid(GameObject root) => OnGrabbable(root).Where(HasBody);

        // Without a Rigidbody nothing can be picked up: the layer panels show with two such pieces that the layer stops a player.
        static IEnumerable<Collider> Fixed(GameObject root) => OnGrabbable(root).Where(solid => !HasBody(solid));

        static bool HasBody(Collider solid) => solid.GetComponentInParent<Rigidbody>(true) != null;

        static IEnumerable<Collider> OnGrabbable(GameObject root) => root.GetComponentsInChildren<Collider>(true)
            .Where(solid => !solid.isTrigger && solid.gameObject.layer == ColliderRoles.GrabbableLayer);

        static int Keep(IEnumerable<Collider> solids) => Change(solids.Where(Meets), solid => solid.excludeLayers |= Bodies);

        // Stronger than the world's rule for the whole layer, in `LayerPanels.LetPlayersThrough`.
        static int StopPlayers(IEnumerable<Collider> solids) => Change(solids.Where(LetsThrough), solid => solid.includeLayers |= Bodies);

        static int Change(IEnumerable<Collider> chosen, System.Action<Collider> change)
        {
            var solids = chosen.ToArray();
            foreach (var solid in solids)
            {
                Undo.RecordObject(solid, "Keep things off players");
                change(solid);
                EditorUtility.SetDirty(solid);
                if (PrefabUtility.IsPartOfPrefabInstance(solid)) PrefabUtility.RecordPrefabInstancePropertyModifications(solid);
            }
            return solids.Length;
        }
    }
}
