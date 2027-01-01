using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Stops drawing small things from so far away that a player can't make them out. An LOD Group does it on each player's own device,
    // with no script. It counts for a view 90 degrees tall; a narrower view and a device with finer detail draw them from farther away.
    static class SightLimits
    {
        // Capitals are about 3 pixels high on Quest 2 at this many metres for each step of font size.
        const float MetresPerFontSize = 27f;
        const float CapMetres = 30f, ShadowMetres = 25f;
        // About 6 pixels from corner to corner on Quest 3, most of them empty.
        const float SmallestDegrees = 0.25f;
        // Larger parts would stop drawing only from farther away than the longest view indoors.
        const float SmallPart = 0.5f;

        [MenuItem("Tools/Test Field/Set Sight Limits")]
        static void Log() => Debug.Log(SetAll());

        public static float ReadableFrom(float fontSize) => fontSize * MetresPerFontSize;

        public static string SetAll()
        {
            var pieces = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshRenderer>()).Where(piece => piece.enabled).ToArray();
            var words = pieces.Where(piece => piece.GetComponent<TextMeshPro>() != null).ToArray();
            var caps = pieces.Where(piece => piece.name.StartsWith("ButtonCap")).ToArray();
            var shadows = pieces.Where(piece => piece.name == ContactShadows.Name).ToArray();
            foreach (var piece in words) Limit(piece.gameObject, ReadableFrom(piece.GetComponent<TextMeshPro>().fontSize));
            foreach (var piece in caps) Limit(piece.gameObject, CapMetres);
            foreach (var piece in shadows) Limit(piece.gameObject, ShadowMetres);
            var small = pieces.Except(words).Except(caps).Except(shadows).Where(IsSmallPart).ToArray();
            foreach (var piece in small) Limit(piece.gameObject, 2f * BoundsOf(piece).extents.magnitude / (SmallestDegrees * Mathf.Deg2Rad));
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return $"Sight limits: {words.Length} texts, {caps.Length} button caps, {shadows.Length} soft shadows, {small.Length} small parts.";
        }

        // Aim lines and their dots have to show from afar, a deep box draws its things elsewhere than they stand, and a baked piece stays as the bake knows it.
        static bool IsSmallPart(MeshRenderer piece)
        {
            if (!piece.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null || 2f * piece.bounds.extents.magnitude >= SmallPart || piece.sharedMaterials.Any(material => material != null && AimLook.Is(material)) || piece.transform.root.name == "DeepBoxes") return false;
            if (GameObjectUtility.AreStaticEditorFlagsSet(piece.gameObject, StaticEditorFlags.ContributeGI)) return false;
            var group = piece.GetComponentInParent<LODGroup>(true);
            return group == null || group.gameObject == piece.gameObject && group.lodCount == 1 || group.GetLODs().All(level => !level.renderers.Contains(piece));
        }

        // `metres` is counted from the thing's edge, so nobody beside one end of a wide piece loses it.
        public static void Limit(GameObject thing, float metres)
        {
            var renderer = thing.GetComponent<MeshRenderer>();
            var bounds = BoundsOf(renderer);
            var radius = bounds.extents.magnitude;
            var group = thing.TryGetComponent<LODGroup>(out var there) ? there : thing.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(radius / (metres + radius), new Renderer[] { renderer }) });
            group.localReferencePoint = bounds.center;
            group.size = 2f * radius;
        }

        // A live text can be empty now and full later, so its room counts and not its letters.
        static Bounds BoundsOf(MeshRenderer renderer) => renderer.TryGetComponent<TextMeshPro>(out var text)
            ? new Bounds(text.rectTransform.rect.center, text.rectTransform.rect.size)
            : renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
    }
}
