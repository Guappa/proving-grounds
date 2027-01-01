using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // Flat panels that look metres deep, on the trial copy of the Deep Box shaders (docs/trials/deep-box.md): a cabinet in
    // area 07, and two that players come across on their own, a shaft under the arrival hall's floor and a way through from 08 into 07.
    public static class DeepBoxes
    {
        const string RootName = "DeepBoxes", PanelShader = "TestField/Trial/Deep Box Panel", ObjectShader = "TestField/Trial/Deep Box Object";
        const float FrameWidth = 0.05f, GateThickness = 0.05f, GateInset = 0.04f, FrameSunk = 0.022f, NearMetres = 40f;

        // What tells one box from another. Lengths are metres, spots run across, up and into the box from the panel's middle.
        sealed class Box
        {
            public string Name;
            public Vector3 Spot;
            public Quaternion Turn;
            public Vector2 Opening;
            public float Depth, GateSpacing, GridSpacing, FrameProud;
            public int Stencil;
            public Color Wall, Grid, Back;
            public string GatePaint;
            public Vector3 From, To, SwayAcross, SwayUp;
            public float Seconds, SwaySeconds;
            public Action<MeshDraft> Mover;
        }

        internal static readonly Vector3 CabinetSpot = new Vector3(29f, 1.45f, 40f);

        static readonly Box Cabinet = new Box
        {
            Name = "Tunnel", Spot = CabinetSpot, Turn = Quaternion.Euler(0f, ExperimentParts.FacingEastAreaEntrance, 0f),
            Opening = new Vector2(2f, 1.4f), Depth = 6f, GateSpacing = 1f, GridSpacing = 0.25f, FrameProud = 0.03f, Stencil = 1,
            Wall = new Color(0.07f, 0.09f, 0.12f), Grid = new Color(0.34f, 0.38f, 0.42f), Back = new Color(0.3f, 0.34f, 0.36f), GatePaint = "wallPanel",
            From = new Vector3(0f, 0f, 0.5f), To = new Vector3(0f, 0f, 5.5f), SwayAcross = Vector3.right * 0.55f, SwayUp = Vector3.up * 0.3f,
            Seconds = 12f, SwaySeconds = 5f,
            Mover = draft => draft.Sphere(Vector3.zero, 0.15f, 32, 16, ControlMeshes.Paint("amber")),
        };

        internal const string NoteWords = "The tunnel looks 6 m deep and ends in a view. Walk behind it: the cabinet is 6 cm thick, " +
            "with a camera on its back. Close one eye, then look from the side. Two more are hidden.";
        internal const string NoteOpen = "How deep it looks in a headset, if the far end runs live, and what it costs. Note a double image or a frame drop.";

        static readonly Box Shaft = new Box
        {
            Name = "Shaft", Spot = new Vector3(8f, 0.006f, 48.5f), Turn = Quaternion.Euler(90f, 0f, 0f),
            Opening = new Vector2(2f, 2f), Depth = 12f, GateSpacing = 2f, GridSpacing = 0.5f, FrameProud = 0.006f, Stencil = 2,
            Wall = new Color(0.1f, 0.12f, 0.15f), Grid = new Color(0.36f, 0.4f, 0.44f), Back = new Color(0.2f, 0.22f, 0.24f), GatePaint = "wallPanel",
            From = new Vector3(0f, 0f, 1.5f), To = new Vector3(0f, 0f, 11.2f), SwayAcross = Vector3.zero, SwayUp = Vector3.zero,
            Seconds = 24f, SwaySeconds = 1f,
            Mover = Lift,
        };

        // Ends where its camera is, on the wall's other side, so the room beyond shows where it truly lies.
        static readonly Box Corridor = new Box
        {
            Name = "Corridor", Spot = new Vector3(26f, 1.5f, 47.02f), Turn = Quaternion.Euler(0f, 180f, 0f),
            Opening = new Vector2(1f, 1.4f), Depth = DeepBoxView.CorridorEnd, GateSpacing = 0.7f, GridSpacing = 0.5f, FrameProud = 0.03f, Stencil = 3,
            Wall = new Color(0.42f, 0.44f, 0.44f), Grid = new Color(0.16f, 0.18f, 0.2f), Back = new Color(0.8f, 0.6f, 0.25f), GatePaint = "steelDark",
            From = new Vector3(0f, 0f, 0.25f), To = new Vector3(0f, 0f, 1.25f), SwayAcross = Vector3.right * 0.25f, SwayUp = Vector3.up * 0.35f,
            Seconds = 8f, SwaySeconds = 5f,
            Mover = draft => draft.Sphere(Vector3.zero, 0.07f, 32, 16, ControlMeshes.Paint("amber")),
        };

        [MenuItem("Tools/Test Field/Experiments/Build Deep Boxes")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            var housing = Cabinet.Opening + 2f * (FrameWidth + 0.06f) * Vector2.one;
            var stand = ExperimentParts.Child(root, "Cabinet", new Vector3(Cabinet.Spot.x, 0f, Cabinet.Spot.z), ExperimentParts.FacingEastAreaEntrance).transform;
            ExperimentParts.Part(stand, "DeepCabinetStand", BoardMeshes.Standing(housing, Cabinet.Spot.y, 0f), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Solid(stand, "Solid", new Vector3(0f, Cabinet.Spot.y, (BoardMeshes.HousingDepth - Cabinet.FrameProud) / 2f), new Vector3(housing.x, housing.y, BoardMeshes.HousingDepth + Cabinet.FrameProud));
            // Clear of the board's dark face.
            Place(root, Cabinet, Vector3.left * 0.012f);
            ExperimentParts.Note(root, "Note", new Vector3(29f, 0f, 42.6f), ExperimentParts.FacingEastAreaEntrance, "07 DEEP BOX",
                NoteWords, ExperimentParts.NotProven, NoteOpen);
            Place(root, Shaft, Vector3.zero);
            PlaceCorridor(root);
            Graph();
        });

        // Its shape comes from the numbers above, so after a change it is taken out and made anew.
        [MenuItem("Tools/Test Field/Experiments/Replace Deep Box Corridor")]
        static void ReplaceCorridor()
        {
            var root = DeepBoxView.Boxes();
            UnityEngine.Object.DestroyImmediate(root.Find(Corridor.Name).gameObject);
            foreach (var look in new[] { "Panel", "Inside" }) AssetDatabase.DeleteAsset($"Assets/TestField/Materials/DeepBox{Corridor.Name}{look}.mat");
            PlaceCorridor(root);
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        }

        static void PlaceCorridor(Transform root)
        {
            Place(root, Corridor, Vector3.zero);
            DeepBoxView.Fit(root);
        }

        [MenuItem("Tools/Test Field/Experiments/Refresh Deep Box Graph")]
        public static void Refresh() => Graph();

        static void Place(Transform root, Box box, Vector3 lift)
        {
            var place = ExperimentParts.Child(root, box.Name, box.Spot + lift).transform;
            place.localRotation = box.Turn;
            ExperimentParts.Part(place, $"Deep{box.Name}Frame", Frame(box), FacilityBuilder.MetalMaterial(), true);

            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "Panel";
            UnityEngine.Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(place, false);
            panel.transform.localScale = new Vector3(box.Opening.x, box.Opening.y, 1f);
            Dress(panel.GetComponent<MeshRenderer>(), PanelLook(box));

            var inside = InsideLook(box, place);
            Dress(ExperimentParts.Part(place, $"Deep{box.Name}Gates", Gates(box), inside, false).GetComponent<MeshRenderer>(), inside);
            var draft = new MeshDraft();
            box.Mover(draft);
            var mover = ExperimentParts.Part(place, $"Deep{box.Name}Mover", draft, inside, false);
            Dress(mover.GetComponent<MeshRenderer>(), inside);
            mover.transform.localPosition = box.From + box.SwayUp;

            var variables = ExperimentParts.Run(place.gameObject, Graph());
            variables.Set("mover", mover.transform);
            variables.Set("from", box.From);
            variables.Set("to", box.To);
            variables.Set("swayAcross", box.SwayAcross);
            variables.Set("swayUp", box.SwayUp);
            variables.Set("seconds", box.Seconds);
            variables.Set("swaySeconds", box.SwaySeconds);
        }

        // Unlit, in no bake and no shadow, and never culled by the wall it seems to stand behind.
        static void Dress(MeshRenderer renderer, Material look)
        {
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.allowOcclusionWhenDynamic = false;
        }

        static Material PanelLook(Box box) => ExperimentParts.MaterialOnce($"DeepBox{box.Name}Panel", PanelShader, made =>
        {
            made.SetFloat("_BoxDepth", box.Depth);
            made.SetFloat("_StencilRef", box.Stencil);
            made.SetColor("_WallColor", box.Wall);
            made.SetColor("_GridColor", box.Grid);
            made.SetColor("_BackColor", box.Back);
            made.SetFloat("_GridSpacing", box.GridSpacing);
            made.SetFloat("_GridWidth", 0.01f);
            made.SetColor("_FarColor", new Color(0.02f, 0.025f, 0.03f));
            made.SetFloat("_FarFade", 0.85f);
        });

        static Material InsideLook(Box box, Transform place) => ExperimentParts.MaterialOnce($"DeepBox{box.Name}Inside", ObjectShader, made =>
        {
            made.SetTexture("_BaseMap", FacilityBuilder.MetalMaterial().GetTexture("_BaseMap"));
            made.SetFloat("_TopLight", 0.7f);
            made.SetVector("_PanelPosition", place.position);
            made.SetVector("_PanelForward", place.forward);
            made.SetFloat("_BoxDepth", box.Depth);
            made.SetFloat("_StencilRef", box.Stencil);
        });

        // Stands proud of the panel all round, which hides the panel's edge.
        static MeshDraft Frame(Box box)
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            Ring(draft, box.Opening + 2f * FrameWidth * Vector2.one, FrameWidth, -box.FrameProud, FrameSunk, ControlMeshes.Paint("steelDark"));
            return draft;
        }

        static MeshDraft Gates(Box box)
        {
            var draft = new MeshDraft();
            for (var depth = box.GateSpacing; depth < box.Depth - GateThickness; depth += box.GateSpacing)
            {
                var paint = ControlMeshes.Paint(box.GatePaint);
                Ring(draft, box.Opening - 2f * GateInset * Vector2.one, GateThickness, depth, depth + GateThickness, paint);
            }
            return draft;
        }

        // Four bars round an opening, `size` across their outside, the upright ones between the level ones.
        static void Ring(MeshDraft draft, Vector2 size, float width, float front, float back, Rect paint)
        {
            var middle = (front + back) / 2f;
            foreach (var side in new[] { -1f, 1f })
            {
                draft.ChamferedBox(new Vector3(0f, side * (size.y - width) / 2f, middle), new Vector3(size.x, width, back - front), 0.002f, (_, __) => paint);
                draft.ChamferedBox(new Vector3(side * (size.x - width) / 2f, 0f, middle), new Vector3(width, size.y - 2f * width, back - front), 0.002f, (_, __) => paint);
            }
        }

        // Seen from above, so its deck faces the panel.
        static void Lift(MeshDraft draft)
        {
            Rect amber = ControlMeshes.Paint("amber"), dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel");
            draft.ChamferedBox(Vector3.zero, new Vector3(1.5f, 1.5f, 0.12f), 0.02f, (_, __) => dark);
            Ring(draft, new Vector2(1.5f, 1.5f), 0.08f, -0.1f, -0.05f, amber);
            draft.ChamferedBox(new Vector3(0.2f, 0.15f, -0.31f), new Vector3(0.5f, 0.5f, 0.5f), 0.02f, (_, __) => white);
        }

        // Runs on each player's own clock: nothing in a box is touched, so nobody can tell two apart.
        static Unity.VisualScripting.ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/DeepBoxes.asset");
            var share = writer.Plus(writer.Times(Wave(writer, "Cos", "seconds"), -0.5f), 0.5f);
            var along = writer.Call(typeof(Vector3), "Lerp", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null, writer.Get("from"), writer.Get("to"), share).result;
            var spot = writer.Sum(along, writer.Scaled(writer.Get("swayAcross"), Wave(writer, "Sin", "swaySeconds")), writer.Scaled(writer.Get("swayUp"), Wave(writer, "Cos", "swaySeconds")));
            writer.Flow(Resting.Frames(writer, NearMetres), writer.Write(typeof(Transform), "localPosition", writer.Get("mover"), spot).assign);
            return writer.Save();
        }

        static Unity.VisualScripting.ValueOutput Wave(GraphWriter writer, string shape, string seconds) =>
            writer.Call(typeof(Mathf), shape, new[] { typeof(float) }, null, writer.Times(writer.Over(writer.Read(typeof(Time), "time"), writer.Get(seconds)), 2f * Mathf.PI)).result;
    }
}
