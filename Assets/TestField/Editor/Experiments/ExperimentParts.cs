using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // What the experiments share: simple bodies lit by light probes, printed words, the note stand and graphs.
    public static class ExperimentParts
    {
        public const string GraphFolder = "Assets/TestField/Graphs";
        internal const string MaterialFolder = "Assets/TestField/Materials";
        internal const string MeshFolder = "Assets/TestField/Meshes";
        public static readonly Color Amber = new Color(1f, 0.72f, 0.18f);
        public static readonly Color OffWhite = new Color(0.86f, 0.87f, 0.86f);
        public static readonly Color Slate = new Color(0.1f, 0.12f, 0.15f);

        // Areas on the west side are entered walking west, so what faces the way in is turned this far.
        // Long enough to use a thing in another hall, short enough that one left there is found at its place again.
        public const float LeftBehindSeconds = 300f;
        // The Latchkey and the frost gun: everyone wants them, and there is one of each.
        internal const float SoughtAfterSeconds = 30f;
        public const float FacingWestAreaEntrance = 270f, FacingEastAreaEntrance = 90f;

        // Builds once: from then on the scene owns the experiment, and it is edited there.
        public static void BuildOnce(string rootName, Action<Transform> fill)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before building: changes made while playing are thrown away.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != FacilityBuilder.ScenePath) throw new InvalidOperationException($"Open {FacilityBuilder.ScenePath} first: the experiments stand in that scene.");
            if (scene.GetRootGameObjects().Any(item => item.name == rootName))
                throw new InvalidOperationException($"'{rootName}' is already in the scene and may hold hand edits, so nothing was built. Edit it there, or delete it first to build it from the start.");
            fill(new GameObject(rootName).transform);
            FootShadows.Lay();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static GameObject Child(Transform parent, string name, Vector3 spot, float turn = 0f)
        {
            var made = new GameObject(name);
            made.transform.SetParent(parent, false);
            made.transform.SetLocalPositionAndRotation(spot, Quaternion.Euler(0f, turn, 0f));
            return made;
        }

        public static Material MaterialOnce(string name, string shaderName, Action<Material> fill)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (saved != null) return saved;
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"The shader '{shaderName}' for {path} isn't in this project. Check that the Creator SDK and URP packages are installed.");
            var made = new Material(shader);
            fill(made);
            AssetDatabase.CreateAsset(made, path);
            return made;
        }

        public static MeshRenderer Shape(Transform parent, string name, PrimitiveType type, Vector3 spot, Vector3 size, Material material)
        {
            var made = GameObject.CreatePrimitive(type);
            made.name = name;
            UnityEngine.Object.DestroyImmediate(made.GetComponent<Collider>());
            made.transform.SetParent(parent, false);
            made.transform.localPosition = spot;
            made.transform.localScale = size;
            var renderer = made.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveGI = ReceiveGI.LightProbes;
            return renderer;
        }

        public static GameObject Part(Transform parent, string name, MeshDraft draft, Material material, bool baked, Material paint = null)
        {
            var part = Child(parent, name, Vector3.zero);
            part.AddComponent<MeshFilter>().sharedMesh = draft.Save($"{MeshFolder}/{name}.asset", baked);
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = paint != null ? new[] { paint, material } : new[] { material };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveGI = ReceiveGI.LightProbes;
            if (baked) LightByBake(renderer);
            return part;
        }

        public static void LightByBake(MeshRenderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveGI = ReceiveGI.Lightmaps;
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
        }

        // Words read from the side the object's back (-Z) points to.
        public static TextMeshPro Words(Transform parent, string name, string words, float size, Color colour, Vector3 spot, Vector2 room, TextAlignmentOptions alignment)
        {
            var text = Child(parent, name, spot).AddComponent<TextMeshPro>();
            text.font = FacilityFont.Load();
            text.text = words;
            text.fontSize = size;
            text.color = colour;
            text.alignment = alignment;
            text.rectTransform.sizeDelta = room;
            return text;
        }

        // A weight printed on a loose thing. Drawn before the water's coat (WetLook.cs), so that the coat covers it too.
        public static TextMeshPro Weight(Transform thing, string words, float size, Vector3 spot, Vector2 room)
        {
            var text = Words(thing, "Weight", words, size, Slate, spot, room, TextAlignmentOptions.Center);
            text.fontSharedMaterial = WetLook.PrintLook();
            return text;
        }

        // A free-standing note: what to do and what should happen, then what is still open under a line of its own.
        public static void Note(Transform parent, string name, Vector3 spot, float turn, string title, string words, string openTitle, string open)
        {
            const float width = 1.7f, height = 1.2f, centre = 1.42f, margin = 0.11f, room = width - 2f * margin;
            var note = Child(parent, name, spot, turn).transform;
            Part(note, "NoteStand", BoardMeshes.Standing(new Vector2(width, height), centre, room, 1.805f, 1.31f), FacilityBuilder.MetalMaterial(), true);
            Solid(note, "Solid", new Vector3(0f, centre, BoardMeshes.HousingDepth / 2f), new Vector3(width, height, BoardMeshes.HousingDepth));
            Print("Title", title, 0.95f, OffWhite, 1.885f, 0.14f, TextAlignmentOptions.Left);
            Print("Text", words, 0.68f, Color.white, 1.54f, 0.47f, TextAlignmentOptions.TopLeft);
            Print("Open title", openTitle, 0.62f, Amber, 1.24f, 0.1f, TextAlignmentOptions.Left);
            Print("Open", open, 0.68f, Color.white, 1.045f, 0.27f, TextAlignmentOptions.TopLeft);

            void Print(string part, string text, float size, Color colour, float middle, float tall, TextAlignmentOptions alignment) =>
                Words(note, part, text, size, colour, new Vector3(0f, middle, BoardMeshes.WordsDepth), new Vector2(room, tall), alignment);
        }

        public const string NotProven = "NOT PROVEN YET";

        // A standing board with one large live reading and a line under it, both written by a graph.
        public static (TextMeshPro Value, TextMeshPro Line) Readout(Transform parent, string name, Vector3 spot, float turn, string title, string value, string line)
        {
            const float width = 1.7f, height = 0.9f, centre = 1.57f, room = width - 0.22f;
            var board = Child(parent, name, spot, turn).transform;
            Part(board, "ReadoutStand", BoardMeshes.Standing(new Vector2(width, height), centre, room, 1.805f), FacilityBuilder.MetalMaterial(), true);
            Solid(board, "Solid", new Vector3(0f, centre, BoardMeshes.HousingDepth / 2f), new Vector3(width, height, BoardMeshes.HousingDepth));
            Print("Title", title, 0.95f, OffWhite, 1.885f, 0.14f, TextAlignmentOptions.Left);
            return (Print("Value", value, 2.4f, Color.white, 1.59f, 0.34f, TextAlignmentOptions.Center), Print("Line", line, 0.68f, OffWhite, 1.27f, 0.22f, TextAlignmentOptions.TopLeft));

            TextMeshPro Print(string part, string text, float size, Color colour, float middle, float tall, TextAlignmentOptions alignment) =>
                Words(board, part, text, size, colour, new Vector3(0f, middle, BoardMeshes.WordsDepth), new Vector2(room, tall), alignment);
        }

        public static void Solid(Transform parent, string name, Vector3 centre, Vector3 size, int? layer = null)
        {
            var solid = Child(parent, name, centre);
            solid.layer = layer ?? AltspaceVRKit.SceneColliders.ColliderRoles.LayerOf(AltspaceVRKit.SceneColliders.ColliderRole.Prop);
            solid.AddComponent<BoxCollider>().size = size;
        }

        // Ground to stand on: a flat box, or one sloped box, as a mesh catches feet and rolling things at its joins.
        public static void Walkable(Transform parent, string name, Vector3 centre, Vector3 size, Quaternion turn)
        {
            var part = Child(parent, name, centre);
            part.transform.localRotation = turn;
            part.AddComponent<BoxCollider>().size = size;
        }

        // From the middle of its low edge to the middle of its high one.
        public static void WalkableSlope(Transform parent, string name, Vector3 low, Vector3 high, float width)
        {
            const float thick = 0.4f;
            var up = Quaternion.LookRotation(high - low);
            Walkable(parent, name, (low + high) / 2f + up * Vector3.down * (thick / 2f), new Vector3(width, thick, (high - low).magnitude), up);
        }

        public static VariableDeclarations Run(GameObject holder, ScriptGraphAsset graph)
        {
            var machine = holder.AddComponent<ScriptMachine>();
            machine.nest.source = GraphSource.Macro;
            machine.nest.macro = graph;
            var variables = holder.GetComponent<Variables>();
            var declared = (variables != null ? variables : holder.AddComponent<Variables>()).declarations;
            Resting.Declare(declared, graph);
            return declared;
        }
    }
}
