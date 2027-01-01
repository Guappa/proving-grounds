using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Lays a soft shadow under each loose prop, in its own shape; the shader finds the floor or bench below it.
    static class ContactShadows
    {
        public const string ShaderName = "TestField/ContactShadow";
        public const string Name = "ContactShadow";
        internal const string PrefabFolder = "Assets/TestField/Prefabs";
        const string MeshFolder = "Assets/TestField/Meshes";
        const float DrawnReach = 4f, Near = 0.01f;

        public static void AddTo(GameObject prop)
        {
            var name = ShapeName(prop);
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(ShapePath(name));
            var block = SavedShapes().Where(shape => IsViewed(shape)).Select(BlockOf).DefaultIfEmpty(-1).Max() + 1;
            if (saved != null && IsViewed(saved)) block = BlockOf(saved);
            Show(ShadowViews.Save(new Dictionary<int, Color32[]> { [block] = Shape(prop, block) }));
            Lay(prop);
        }

        [MenuItem("Tools/Test Field/Lay Contact Shadows Again")]
        public static void LayAgain()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before laying the contact shadows: changes made while playing are thrown away.");
            var scene = SceneManager.GetActiveScene();
            var blocks = new Dictionary<int, Color32[]>();
            foreach (var same in scene.GetRootGameObjects().SelectMany(Under).Select(shadow => shadow.parent.gameObject).GroupBy(ShapeName).OrderBy(same => same.Key, StringComparer.Ordinal))
                blocks[blocks.Count] = Shape(same.First(), blocks.Count);
            Show(ShadowViews.Save(blocks, afresh: true));
            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var prefab = PrefabUtility.LoadPrefabContents(path);
                var props = Under(prefab).Select(shadow => shadow.parent.gameObject).ToArray();
                foreach (var prop in props) Lay(prop);
                if (props.Length > 0) PrefabUtility.SaveAsPrefabAsset(prefab, path);
                PrefabUtility.UnloadPrefabContents(prefab);
            }
            foreach (var shadow in scene.GetRootGameObjects().SelectMany(Under).Where(shadow => !PrefabUtility.IsPartOfPrefabInstance(shadow)).ToArray()) Lay(shadow.parent.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        static IEnumerable<Transform> Under(GameObject root) => root.GetComponentsInChildren<Transform>(true).Where(part => part.name == Name);

        static void Lay(GameObject prop)
        {
            var laid = prop.transform.Find(Name);
            if (laid == null)
            {
                laid = new GameObject(Name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                laid.SetParent(prop.transform, false);
                laid.GetComponent<MeshRenderer>().sharedMaterial = Look();
            }
            laid.localPosition = Vector3.zero;
            laid.localRotation = Quaternion.identity;
            laid.localScale = Vector3.one;
            laid.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(ShapePath(ShapeName(prop)));
            var renderer = laid.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static void Show(Texture2D views)
        {
            foreach (var look in new[] { Look(), LiveShadows.SeeThroughLook() })
            {
                look.SetTexture("_Views", views);
                EditorUtility.SetDirty(look);
            }
        }

        static Material Look() => ExperimentParts.MaterialOnce("ContactShadow", ShaderName, _ => { });

        static string ShapeName(GameObject prop) => Name + Bodies(prop)[0].sharedMesh.name.Replace(" ", "");

        static string ShapePath(string name) => $"{MeshFolder}/{name}.asset";

        static IEnumerable<Mesh> SavedShapes() => AssetDatabase.FindAssets($"{Name} t:Mesh", new[] { MeshFolder }).Select(guid => AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid)));

        // One flat card; the shader turns it and finds the prop's outline in its block of ShadowViews. The bounds reach past the
        // prop, so the shadow still draws when the prop itself is out of view above it.
        static Color32[] Shape(GameObject prop, int block)
        {
            ShadowViews.NeedRoomFor(block);
            var points = AllPoints(prop);
            var (box, radius) = Around(points);
            var path = ShapePath(ShapeName(prop));
            var shape = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (shape == null) AssetDatabase.CreateAsset(shape = new Mesh(), path);
            shape.Clear(false);
            shape.vertices = new[] { new Vector3(-1f, 0f, -1f), new Vector3(-1f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, -1f) };
            shape.SetUVs(0, Enumerable.Repeat(new Vector4(box.center.x, box.center.y, box.center.z, radius), 4).ToArray());
            shape.SetUVs(1, Enumerable.Repeat(new Vector4(box.extents.x, box.extents.y, box.extents.z, block), 4).ToArray());
            shape.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            shape.bounds = new Bounds(Vector3.zero, Vector3.one * DrawnReach);
            EditorUtility.SetDirty(shape);
            return ShadowViews.Of(points, box.center, radius);
        }

        static (Bounds box, float radius) Around(Vector3[] points)
        {
            var box = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) box.Encapsulate(point);
            return (box, points.Max(point => Vector3.Distance(point, box.center)));
        }

        static bool IsViewed(Mesh shape) => shape.vertexCount == 4 && Data(shape, 1).Count == 4 && Data(shape, 2).Count == 0;

        static int BlockOf(Mesh shape) => Mathf.RoundToInt(Data(shape, 1)[0].w);

        static List<Vector4> Data(Mesh shape, int channel)
        {
            var data = new List<Vector4>();
            shape.GetUVs(channel, data);
            return data;
        }

        // False for a shadow worked out before its prop changed size.
        public static bool Fits(Transform shadow)
        {
            var laid = shadow.GetComponent<MeshFilter>().sharedMesh;
            if (shadow.localScale != Vector3.one || !IsViewed(laid)) return false;
            var (box, radius) = Around(AllPoints(shadow.parent.gameObject));
            var middle = Data(laid, 0)[0];
            return Vector3.Distance(box.center, middle) < Near && Mathf.Abs(radius - middle.w) < Near;
        }

        internal static Vector3[] AllPoints(GameObject prop) => Bodies(prop).SelectMany(body => Points(body, prop.transform)).ToArray();

        internal static MeshFilter[] Bodies(GameObject prop)
        {
            var bodies = prop.GetComponentsInChildren<MeshFilter>().Where(IsBody).ToArray();
            if (bodies.Length == 0) throw new InvalidOperationException($"{prop.name} has no visible mesh to take a shadow's shape from.");
            return bodies;
        }

        static bool IsBody(MeshFilter part) =>
            part.name != Name && part.name != OutlineShadows.Name && part.sharedMesh != null && part.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled && !FarLevels.Holds(renderer) && part.GetComponent<TMP_Text>() == null;

        internal static IEnumerable<Vector3> Points(MeshFilter body, Transform prop)
        {
            var toProp = prop.worldToLocalMatrix * body.transform.localToWorldMatrix;
            var points = body.sharedMesh.vertices.Select(toProp.MultiplyPoint3x4).ToArray();
            return body.sharedMesh.triangles.Select(corner => points[corner]);
        }
    }
}
