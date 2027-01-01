using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Lists every visible piece that moves or rests on something with neither a baked shadow nor one of its own, and every shadow left behind by a piece that is gone.
    static class ShadowCheck
    {
        const float RestingGap = 0.12f, LargestPiece = 14f, ThinnestPiece = 0.03f, StandsWithin = 2.5f, Cell = 0.5f;
        static readonly string[] OwnShadowShaders = { ContactShadows.ShaderName, OutlineShadows.ShaderName, ShadowCards.ShaderName };
        // The building, its ground, sky and lamps, and the pool's water: surfaces shadows fall on, not pieces that stand on them. A hanging chain's
        // shadow is lost in that of the ball under it. The land's shade is painted into its ground (LandMaps.cs).
        static readonly string[] Surroundings = { "Hall", "Site", "Bounds", "Shell", "Floor", "Underlay", "Lamps", "Signs", "FloorMarks", "Glass", "Metal", "Chain", LandBuilder.RootName };

        [MenuItem("Tools/Test Field/Check Shadows")]
        static void Log() => Debug.Log(Report());

        public static string Report()
        {
            var none = new List<string>();
            var waiting = new List<string>();
            foreach (var renderer in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>()))
            {
                if (!IsPiece(renderer) || !Rests(renderer) && !Moves(renderer)) continue;
                if (HasOwnShadow(renderer.transform)) continue;
                var baked = renderer is MeshRenderer mesh && GameObjectUtility.AreStaticEditorFlagsSet(renderer.gameObject, StaticEditorFlags.ContributeGI);
                if (!baked) none.Add(PathOf(renderer.transform));
                // Lit by probes, it only throws its shadow into the bake and never gets a place in the lightmap.
                else if (((MeshRenderer)renderer).receiveGI == ReceiveGI.Lightmaps && (renderer.lightmapIndex < 0 || renderer.lightmapIndex >= LightmapSettings.lightmaps.Length)) waiting.Add(PathOf(renderer.transform));
            }
            var misshapen = Misshapen();
            var leftOver = LeftOver();
            var raised = Shadows(FloorPaint.Name).Where(paint => !FloorPaint.LiesFlat(paint.GetComponent<MeshRenderer>())).Select(PathOf).ToList();
            return $"Shadow check: {none.Count} without any shadow, {misshapen.Count} in the wrong shape, {leftOver.Count} with nothing standing on it, {raised.Count} floor paint that throws one, {waiting.Count} waiting for the bake." +
                   List("Without any shadow (bake it, or give it a ContactShadow or ShadowCards)", none) + List("In the wrong shape (Tools > Test Field > Lay Contact Shadows Again; a vehicle: build it again)", misshapen) +
                   List("With nothing standing on it (Tools > Test Field > Lay Foot Shadows, or take the shadow out with its piece)", leftOver) +
                   List("Floor paint that throws a shadow or stands up (lay it with FloorPaint)", raised) + List("Waiting for the bake", waiting);
        }

        // Pieces in the scene and prefabs that aren't. Pieces of one shape share their shadow, so each shape is held against its outline once.
        static List<string> Misshapen()
        {
            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { ContactShadows.PrefabFolder }).Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).transform);
            return new[] { ContactShadows.Name, OutlineShadows.Name }.SelectMany(name => Shadows(name).Concat(prefabs.SelectMany(prefab => prefab.GetComponentsInChildren<Transform>(true)).Where(part => part.name == name)))
                .GroupBy(shadow => shadow.GetComponent<MeshFilter>().sharedMesh).SelectMany(same =>
                {
                    var fault = ShadowOutlines.Fault(same.First());
                    if (fault != null) return same.Select(shadow => $"{PathOf(shadow.parent)}: {fault}");
                    return same.Where(shadow => shadow.name == ContactShadows.Name ? !ContactShadows.Fits(shadow) : !OutlineShadows.Fits(shadow)).Select(shadow => $"{PathOf(shadow.parent)}: laid before it changed size");
                }).ToList();
        }

        // A shadow under its own piece goes with it; one laid on the floor by itself has to lie under something still in sight.
        static List<string> LeftOver()
        {
            var inSight = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MeshRenderer>()).Where(renderer => renderer.enabled).ToArray();
            var pieces = inSight.Where(renderer => !IsShadow(renderer) && !IsSurroundings(renderer.transform) && renderer.GetComponent<TMP_Text>() == null).ToArray();
            var standing = pieces.SelectMany(Corners).ToLookup(CellOf);
            return inSight.Where(IsShadow).Where(shadow => shadow.transform.parent == null || !pieces.Any(piece => piece.transform.IsChildOf(shadow.transform.parent)))
                .SelectMany(shadow => Cards(shadow).Where(card => !IsUnderSomething(card, standing)).Select(card => $"{PathOf(shadow.transform)} at {card.center:F1}")).ToList();
        }

        static IEnumerable<Vector3> Corners(Renderer renderer) => renderer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null
            ? filter.sharedMesh.vertices.Select(renderer.transform.TransformPoint) : Enumerable.Empty<Vector3>();

        // ShadowCards lays every card as four corners of its own.
        static IEnumerable<Bounds> Cards(Renderer shadow) => Corners(shadow).Select((corner, index) => (corner, card: index / 4)).GroupBy(item => item.card, item => item.corner).Select(card =>
        {
            var bounds = new Bounds(card.First(), Vector3.zero);
            foreach (var corner in card) bounds.Encapsulate(corner);
            return bounds;
        });

        static Vector2Int CellOf(Vector3 spot) => new Vector2Int(Mathf.FloorToInt(spot.x / Cell), Mathf.FloorToInt(spot.z / Cell));

        static bool IsUnderSomething(Bounds card, ILookup<Vector2Int, Vector3> standing)
        {
            var room = new Bounds();
            room.SetMinMax(card.min, card.max + Vector3.up * StandsWithin);
            Vector2Int first = CellOf(room.min), last = CellOf(room.max);
            return Enumerable.Range(first.x, last.x - first.x + 1).SelectMany(x => Enumerable.Range(first.y, last.y - first.y + 1).Select(y => new Vector2Int(x, y)))
                .Any(cell => standing[cell].Any(room.Contains));
        }

        static IEnumerable<Transform> Shadows(string name) => SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>()).Where(part => part.name == name);

        static string List(string title, List<string> paths) =>
            paths.Count == 0 ? "" : $"\n{title}:\n  " + string.Join("\n  ", paths.GroupBy(path => path).Select(same => same.Count() == 1 ? same.Key : $"{same.Key} x{same.Count()}"));

        static bool IsPiece(Renderer renderer)
        {
            if (!renderer.enabled || renderer is ParticleSystemRenderer || renderer is LineRenderer || renderer.GetComponent<TMP_Text>() != null) return false;
            if (IsShadow(renderer)) return false;
            // The light round a button shines, its cap sits in a ring and a picture lies in its frame; none of them throws a shadow.
            if (renderer.name == "ButtonGlow" || renderer.name.StartsWith("ButtonCap") || renderer.GetComponent<BS.BSMaterial>() != null) return false;
            if (IsSurroundings(renderer.transform)) return false;
            var size = renderer.bounds.size;
            return Mathf.Max(size.x, size.y, size.z) < LargestPiece && size.y > ThinnestPiece;
        }

        static bool IsShadow(Renderer renderer) => renderer.sharedMaterials.Any(material => material != null && OwnShadowShaders.Contains(material.shader.name));

        static bool IsSurroundings(Transform piece) => Up(piece).Any(part => Surroundings.Contains(part.name));

        static bool Moves(Renderer renderer)
        {
            var body = renderer.GetComponentInParent<Rigidbody>();
            return body != null && !body.isKinematic;
        }

        static bool Rests(Renderer renderer)
        {
            var bounds = renderer.bounds;
            // From just inside the piece's own foot, past its own colliders.
            var foot = new Vector3(bounds.center.x, bounds.min.y + 0.02f, bounds.center.z);
            var root = renderer.transform.root;
            var below = Physics.RaycastAll(foot, Vector3.down, RestingGap, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            return below.Any(hit => hit.transform.root != root || !hit.transform.IsChildOf(renderer.transform.parent != null ? renderer.transform.parent : renderer.transform));
        }

        // Held by the piece itself or by the group it belongs to, never by a whole area.
        static bool HasOwnShadow(Transform piece) => Up(piece).Where(part => part.parent != null).Append(piece).Any(part =>
            part.Cast<Transform>().Any(child => child.TryGetComponent<MeshRenderer>(out var card) && IsShadow(card)));

        static IEnumerable<Transform> Up(Transform from)
        {
            for (var part = from; part != null; part = part.parent) yield return part;
        }

        internal static string PathOf(Transform part) => string.Join("/", Up(part).Reverse().Select(step => step.name));
    }
}
