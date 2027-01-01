using System.Linq;
using AltspaceVRKit.SceneColliders;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace TestField.Building
{
    // Area 11: for each kind of layer a pane to walk into and a block to climb, both on it, beside a sign that says what it stops.
    public static class LayerPanels
    {
        public const int ObjectsOnlyLayer = 18, BodyLayer = 23, HandLayer = 24;
        const string RootName = "LayerPanels";
        static readonly string[] Questions =
        {
            "Stand on it", "Teleport onto it", "Stops the teleport line", "Grapple to it", "Can be grabbed", "Can be clicked", "Stops your body", "Stops your hands", "Stops thrown things",
        };

        // The SDK's layer table (building-in-unity/layers.md), one letter a question. It says nothing about thrown things, so the sign asks.
        static readonly (string Name, string Use, int Layer, string Answers)[] Kinds =
        {
            ("Default", "Also TransparentFX and Water", 0, "yyyynnyn?"),
            ("Ignore Raycast", "Solid, but no teleporting", 2, "ynnynnyn?"),
            ("UserLayer1", "Ground the grapple ignores", 3, "yyynnnyn?"),
            ("UserLayer2 to 7", "Ground of your own", 7, "yyyynnyn?"),
            ("UserLayer8", "Ground you can also pick up", 12, "yyyyynyy?"),
            ("UserLayer9 to 15", "Walls nobody gets past", 13, "nnynnnyy?"),
            ("Grabbable", "Things to pick up", 20, "ynyyynyy?"),
            ("Invisible", "A wall nobody sees", 21, "nnynnnyy?"),
            ("UI and Menu", "Buttons, and ghost walls", 5, "nnnnnynn?"),
            ("Objects only", "UserLayer14, with a graph's help", ObjectsOnlyLayer, "nnynnnnn?"),
        };

        [MenuItem("Tools/Test Field/Experiments/Build Layer Panels")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            const float west = -36f, east = -12f, first = -25.2f, step = 4.2f;
            var half = Kinds.Length / 2;
            for (var index = 0; index < Kinds.Length; index++)
            {
                var onWest = index < half;
                Station(root, Kinds[index], new Vector3(onWest ? west : east, 0f, first - step * (index % half)), onWest ? ExperimentParts.FacingWestAreaEntrance : ExperimentParts.FacingEastAreaEntrance);
            }
            Bench(root);
            ExperimentParts.Run(ExperimentParts.Child(root, "Objects only rule", Vector3.zero), Graph());
        });

        // The wall is at z = 0 and the room at -Z. The signs stand clear of the columns and cabinets along it.
        static void Station(Transform root, (string Name, string Use, int Layer, string Answers) kind, Vector3 spot, float turn)
        {
            const float boardAcross = -0.75f, paneAcross = 0.78f;
            var station = ExperimentParts.Child(root, kind.Name, spot, turn).transform;
            Sign(ExperimentParts.Child(station, "Sign", new Vector3(boardAcross, 0f, -0.8f)).transform, kind.Name, kind.Use, kind.Answers);
            Pane(ExperimentParts.Child(station, "Pane", new Vector3(paneAcross, 0f, -1.3f)).transform, kind.Layer);
            Block(ExperimentParts.Child(station, "Block", new Vector3(paneAcross, 0f, -2.7f)).transform, kind.Layer);
        }

        static void Sign(Transform sign, string name, string use, string answers)
        {
            const float width = 1.6f, height = 1.6f, centre = 1.4f, room = width - 0.22f, answerWidth = 0.36f;
            ExperimentParts.Part(sign, "LayerSignStand", BoardMeshes.Standing(new Vector2(width, height), centre, room, 1.8f), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(sign, "Solid", new Vector3(0f, centre, BoardMeshes.HousingDepth / 2f), new Vector3(width, height, BoardMeshes.HousingDepth));
            Print("Name", name, 1.15f, Color.white, 0f, 2.05f, room, 0.16f, TextAlignmentOptions.Left);
            Print("Use", use, 0.62f, ExperimentParts.OffWhite, 0f, 1.89f, room, 0.1f, TextAlignmentOptions.Left);
            Column("Questions", string.Join("\n", Questions), 0f, room, TextAlignmentOptions.TopLeft);
            var amber = UnityEngine.ColorUtility.ToHtmlStringRGB(ExperimentParts.Amber);
            Column("Answers", string.Join("\n", answers.Select(answer => answer == 'y' ? $"<color=#{amber}>YES</color>" : answer == 'n' ? "no" : "TRY IT")), (room - answerWidth) / 2f, answerWidth, TextAlignmentOptions.TopRight);

            void Column(string part, string words, float across, float wide, TextAlignmentOptions alignment) =>
                Print(part, words, 0.85f, Color.white, across, 1.2f, wide, 1.1f, alignment).lineSpacing = 4f;

            TextMeshPro Print(string part, string words, float size, Color colour, float across, float middle, float wide, float tall, TextAlignmentOptions alignment) =>
                ExperimentParts.Words(sign, part, words, size, colour, new Vector3(across, middle, BoardMeshes.WordsDepth), new Vector2(wide, tall), alignment);
        }

        // A steel frame round tinted glass; one box on the layer covers both.
        static void Pane(Transform pane, int layer)
        {
            const float width = 1.2f, top = 2.2f, post = 0.06f;
            Rect dark = ControlMeshes.Paint("steelDark"), amber = ControlMeshes.Paint("amber");
            var frame = new MeshDraft();
            frame.StartMetal();
            foreach (var side in new[] { -1f, 1f })
            {
                frame.ChamferedBox(new Vector3(side * (width - post) / 2f, (top - post + 0.01f) / 2f, 0f), new Vector3(post, top - post + 0.01f, post), 0.005f, (_, __) => dark);
                frame.ChamferedBox(new Vector3(side * (width - post) / 2f, 0.0175f, 0f), new Vector3(post + 0.04f, 0.035f, 0.5f), 0.006f, (_, __) => dark);
            }
            frame.ChamferedBox(new Vector3(0f, top - post / 2f, 0f), new Vector3(width, post, post), 0.005f, (_, __) => amber);
            ExperimentParts.Part(pane, "LayerPaneFrame", frame, FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Shape(pane, "Glass", PrimitiveType.Quad, new Vector3(0f, (top - post) / 2f, 0f), new Vector3(width - 2f * post, top - post, 1f), GlassMaterial());
            ExperimentParts.Solid(pane, "On the layer", new Vector3(0f, top / 2f, 0f), new Vector3(width, top, 0.1f), layer);
        }

        static void Block(Transform block, int layer)
        {
            const float size = 1f, height = 0.3f, rim = 0.05f, lip = 0.004f;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.up * (height / 2f), new Vector3(size, height, size), 0.012f, (_, __) => ControlMeshes.Paint("wallPanel"));
            draft.ChamferedBox(Vector3.up * height, new Vector3(size - 2f * rim, 2f * lip, size - 2f * rim), 0.002f, (_, __) => ControlMeshes.Paint("steelDark"));
            ExperimentParts.Part(block, "LayerBlock", draft, FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(block, "On the layer", Vector3.up * (height / 2f), new Vector3(size, height, size), layer);
        }

        internal const float TableTop = 0.75f;

        internal static Transform Table(Transform root, string name, Vector3 spot)
        {
            const float length = 1.8f, depth = 0.6f, top = 0.05f, leg = 0.06f;
            var table = ExperimentParts.Child(root, name, spot).transform;
            Rect dark = ControlMeshes.Paint("steelDark");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.up * (TableTop - top / 2f), new Vector3(length, top, depth), 0.008f, (_, __) => ControlMeshes.Paint("steelLight"));
            foreach (var x in new[] { -1f, 1f })
                foreach (var z in new[] { -1f, 1f })
                    draft.ChamferedBox(new Vector3(x * (length / 2f - 0.1f), (TableTop - top + 0.004f) / 2f, z * (depth / 2f - 0.07f)), new Vector3(leg, TableTop - top + 0.004f, leg), 0.005f, (_, __) => dark);
            ExperimentParts.Part(table, "LayerBench", draft, FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Walkable(table, "Solid", new Vector3(0f, TableTop / 2f, 0f), new Vector3(length, TableTop, depth), Quaternion.identity);
            return table;
        }

        // Things to throw, between the door and the maze.
        static void Bench(Transform root)
        {
            var bench = Table(root, "Bench", new Vector3(-28f, 0f, -30.5f));
            var things = new[] { ("Crate2Kg", -0.6f), ("Crate2Kg", 0f), ("Ball4Kg", 0.55f) };
            for (var index = 0; index < things.Length; index++)
            {
                var (prefab, across) = things[index];
                var thing = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/TestField/Prefabs/{prefab}.prefab"), bench);
                thing.name = $"{prefab} layers {index + 1}";
                thing.transform.localPosition = new Vector3(across, TableTop, 0f);
            }
        }

        internal static Material GlassMaterial() => Glass("ObjectsOnlyPane", new Color(1f, 0.72f, 0.18f, 0.16f));

        internal static Material Glass(string name, Color colour) => ExperimentParts.MaterialOnce(name, "Universal Render Pipeline/Unlit", made =>
        {
            made.SetFloat("_Surface", 1f);
            made.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            made.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            made.SetFloat("_ZWrite", 0f);
            made.SetFloat("_Cull", 0f);
            made.SetOverrideTag("RenderType", "Transparent");
            made.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            made.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            made.SetColor("_BaseColor", colour);
        });

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/ObjectsOnly.asset");
            LetPlayersThrough(writer);
            return writer.Save();
        }

        internal static void LetPlayersThrough(GraphWriter writer)
        {
            InvokeMember Ignore(int things, int players) => writer.Call(typeof(Physics), "IgnoreLayerCollision", new[] { typeof(int), typeof(int), typeof(bool) }, null, things, players, true);
            // The Grabbable pair is for what arrives in play: things players bring in, and the video player's own handle.
            writer.InOrder(writer.Add(new Start()).trigger, Ignore(ObjectsOnlyLayer, BodyLayer), Ignore(ObjectsOnlyLayer, HandLayer), Ignore(ColliderRoles.GrabbableLayer, BodyLayer));
        }
    }
}
