using System;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TestField.Building
{
    // The Latchkey's two doorways: the SDK's Portal Pair, which draws the far side for each eye and carries the player, inside our frames.
    // A doorway's own zero is on the floor in its film, and its +Z goes into the wall.
    static class LatchkeyDoorways
    {
        const string PairPrefab = "e07c6ec636b9a1f478e283c88fad6fac", PairName = "Doorways", FrameModel = "LatchkeyDoorway", FilmShader = "BS/Teleporter Portal";
        // The circle of tools/craft/doorway.py.
        public const float Radius = 1.1f, Middle = 1.09f, OuterRadius = 1.238f, FilmFromWall = 0.43f;
        const float FrameDepth = 0.46f, FilmBehindPlane = 0.03f, ShutDepth = 0.05f, ParkedApart = 3f, RimGivesWay = 0.04f, FilmUnderRim = 0.01f;
        const int FilmSteps = 64;
        // Upright posts stand in for the circle's sides. Its low curve is left out, as a foot would catch on it.
        const float PostInside = 1.06f, PostTop = 1.9f, ArchFrom = 50f, ArchStep = 20f;
        const int ArchParts = 5;
        internal const string Upright = "Upright", Shaft = "Shaft";
        internal const float ShaftInside = 1.06f;
        const float ShaftThickness = 0.15f, ShaftTop = 0.02f, ShaftDepth = 2f;
        const int ShaftSides = 12;
        // Under the floor until shot, switched on, as the app never registers what is off while the world loads.
        internal static readonly Vector3 Parked = new Vector3(0f, -30f, 0f);
        // The SDK's one-way panel behind each film stops the player alone: hands pass this layer (UserLayer3) by themselves, held things by the graph.
        internal const int BackstopLayer = 7;
        // The SDK's shader draws a round rim from here out, which our frames have as a lamp line of their own.
        const float RimStart = 0.755f;
        // The live picture covers the player's whole view, not the opening alone, so anything less than the SDK's most looks blurred from a few metres away.
        const int PixelsPerEye = 1024;
        // How near a doorway has to be for a live view, the nearest one and the other. The SDK's own limit is the largest of them.
        static readonly (string name, bool isDesktop, float nearest, float other)[] Views = { ("PC views", true, 25f, 8f), ("Quest views", false, 5f, 0f) };
        static readonly float LiveWithin = Views.Max(views => views.nearest) * 1.1f;
        public static readonly string[] Names = { "One", "Two" };
        internal static readonly Color[] Glows = { new Color(0.1f, 1.5f, 1.6f), new Color(1.1f, 0.45f, 1.7f) };

        public static BSTeleporter[] Make(Transform parent)
        {
            var pair = (GameObject)PrefabUtility.InstantiatePrefab(SdkPair(), parent);
            pair.name = PairName;
            var film = Film();
            var doorways = pair.GetComponentsInChildren<BSTeleporter>();
            foreach (var (doorway, index) in doorways.Select((doorway, index) => (doorway, index))) Dress(doorway, index, film);
            GiveGraphs(pair.transform, doorways);
            GiveWay(doorways);
            GiveViews(doorways);
            return doorways;
        }

        internal static GameObject SdkPair()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(PairPrefab));
            return prefab != null ? prefab : throw new InvalidOperationException("The Creator SDK's Portal Pair prefab is missing. Reinstall the Creator SDK package.");
        }

        static void Dress(BSTeleporter doorway, int index, Mesh film)
        {
            doorway.name = $"Doorway {Names[index]}";
            doorway.GetComponent<MeshRenderer>().sharedMaterial =
                ExperimentParts.MaterialOnce($"LatchkeyFilm{Names[index]}", FilmShader, made => made.SetColor("_Color", Glows[index]));
            var frame = ExperimentParts.Child(doorway.transform, "Frame " + Names[index], new Vector3(0f, 0f, FilmFromWall), 180f).transform;
            VehicleModels.Part(frame, FrameModel, FrameModel + Names[index]);
            ContactShadows.AddTo(frame.gameObject);
            doorway.GetComponent<MeshRenderer>().enabled = false;
            // Kept apart from the frame, so a shot that tries a new place for this doorway can look past it.
            var solids = ExperimentParts.Child(doorway.transform, "Solids", new Vector3(0f, 0f, FilmFromWall), 180f).transform;
            // A lone doorway leads nowhere, so its film is solid.
            ExperimentParts.Solid(ExperimentParts.Child(solids, Upright, Vector3.zero).transform, "Shut", Vector3.zero, Vector3.one);
            ExperimentParts.Child(solids, Shaft, Vector3.zero);
            Fit(doorway, film);
            doorway.transform.localPosition = Parked + Vector3.right * (ParkedApart * index);
        }

        // Gives the doorways in the scene the shape above and the seats now in the scene, and leaves everything else about them alone.
        [MenuItem("Tools/Test Field/Experiments/Refresh Latchkey Doorways")]
        static void Refresh()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before refreshing the doorways: changes made while playing are thrown away.");
            var root = GameObject.Find(Latchkey.Root);
            if (root == null) throw new InvalidOperationException("The Latchkey isn't in the open scene. Open TestField.unity, or build it with Tools > Test Field > Experiments > Build Latchkey.");
            var film = Film();
            foreach (var (doorway, name) in root.GetComponentsInChildren<BSTeleporter>(true).Zip(Names, (doorway, name) => (doorway, name)))
            {
                Fit(doorway, film);
                ContactShadows.AddTo(doorway.transform.Find("Frame " + name).gameObject);
            }
            ContactShadows.AddTo(root.transform.Find(Latchkey.GunName).gameObject);
            GiveWay(root.GetComponentsInChildren<BSTeleporter>(true));
            Know(Variables.Object(root.transform.Find(PairName)), root.GetComponentsInChildren<BSTeleporter>(true));
            LatchkeyCeilings.Lay(root.transform);
            Latchkey.Know(Variables.Object(root.transform.Find(Latchkey.GunName)), root.transform, root.GetComponentsInChildren<BSTeleporter>(true));
            LatchkeyGraphs.Gun();
            LatchkeyGraphs.Doorways();
            GiveViews(root.GetComponentsInChildren<BSTeleporter>(true));
            Resting.DeclareAll();
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        static void Fit(BSTeleporter doorway, Mesh film)
        {
            doorway.GetComponent<MeshFilter>().sharedMesh = film;
            Sharpen(doorway);
            var opening = doorway.GetComponent<BoxCollider>();
            opening.size = new Vector3(2f * Radius, Middle + Radius, 1f);
            opening.center = new Vector3(0f, opening.size.y / 2f, 0f);
            var solids = doorway.transform.Find("Solids");
            // The frame and the solids stand on the wall, which is this far behind the film.
            solids.localPosition = doorway.transform.Cast<Transform>().First(part => part.name.StartsWith("Frame ")).localPosition = Vector3.forward * FilmFromWall;
            var upright = solids.Find(Upright);
            foreach (var old in upright.Cast<Transform>().Where(part => part.name != "Shut").Concat(solids.Find(Shaft).Cast<Transform>()).ToArray()) Object.DestroyImmediate(old.gameObject);
            var shut = upright.Find("Shut").GetComponent<BoxCollider>();
            shut.transform.localPosition = Vector3.zero;
            (shut.center, shut.size) = (new Vector3(0f, opening.size.y / 2f, FilmFromWall - FilmBehindPlane - ShutDepth / 2f), new Vector3(opening.size.x, opening.size.y, ShutDepth));
            foreach (var hand in new[] { -1f, 1f }) Post(upright, hand);
            for (var part = 0; part < ArchParts; part++) Arch(upright, ArchFrom + ArchStep * part);
            for (var side = 0; side < ShaftSides; side++) ShaftSide(solids.Find(Shaft), 360f * side / ShaftSides);
            solids.Find(Shaft).gameObject.SetActive(false);
        }

        // Under a floor, all round the hole and nowhere above it: whoever has begun to fall comes out at the film and not beside it.
        static void ShaftSide(Transform shaft, float degrees)
        {
            var turn = Quaternion.Euler(0f, 0f, degrees);
            // The solids' own zero is the wall's face behind an upright film; under a flat one the floor's face lies nearer to it.
            const float face = FilmFromWall - LatchkeyGraphs.FloorFilm;
            var width = 2f * (ShaftInside + ShaftThickness) * Mathf.Tan(Mathf.PI / ShaftSides);
            ExperimentParts.Solid(shaft, "Side", new Vector3(0f, Middle, face - ShaftTop - ShaftDepth / 2f) + turn * Vector3.up * (ShaftInside + ShaftThickness / 2f), new Vector3(width, ShaftThickness, ShaftDepth), BackstopLayer);
            var side = shaft.GetChild(shaft.childCount - 1);
            side.localRotation = turn;
            side.GetComponent<BoxCollider>().sharedMaterial = Mounts.Sliding();
        }

        internal static void Sharpen(BSTeleporter doorway, int pixelsPerEye = PixelsPerEye, float? liveWithin = null)
        {
            using var settings = new SerializedObject(doorway);
            settings.FindProperty("portalResolution").intValue = pixelsPerEye;
            settings.FindProperty("realtimeDistance").floatValue = liveWithin ?? LiveWithin;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Arch(Transform solids, float degrees)
        {
            const float inside = Radius + RimGivesWay, middle = (inside + OuterRadius) / 2f;
            var length = 2f * OuterRadius * Mathf.Tan(ArchStep / 2f * Mathf.Deg2Rad);
            var turn = Quaternion.Euler(0f, 0f, degrees - 90f);
            ExperimentParts.Solid(solids, "Arch", new Vector3(0f, Middle, FrameDepth / 2f) + turn * Vector3.up * middle, new Vector3(length, OuterRadius - inside, FrameDepth));
            var arch = solids.GetChild(solids.childCount - 1);
            arch.localRotation = turn;
            arch.GetComponent<BoxCollider>().sharedMaterial = Mounts.Sliding();
        }

        // A player who brushes a square post that grips is stopped dead, so these give a little room, don't grip and are round in front.
        static void Post(Transform solids, float hand)
        {
            const float side = OuterRadius - PostInside;
            var middle = hand * (OuterRadius - side / 2f);
            var depth = FrameDepth - side / 2f;
            ExperimentParts.Solid(solids, "Post", new Vector3(middle, PostTop / 2f, depth / 2f), new Vector3(side, PostTop, depth));
            var post = solids.GetChild(solids.childCount - 1);
            post.GetComponent<BoxCollider>().sharedMaterial = Mounts.Sliding();
            var nose = post.gameObject.AddComponent<CapsuleCollider>();
            nose.sharedMaterial = Mounts.Sliding();
            (nose.radius, nose.height, nose.center) = (side / 2f, PostTop, new Vector3(0f, 0f, depth / 2f));
        }

        static void GiveGraphs(Transform pair, BSTeleporter[] doorways)
        {
            var variables = ExperimentParts.Run(pair.gameObject, LatchkeyGraphs.Doorways());
            variables.Set("game", LatchkeyGraphs.Keys);
            variables.Set("linked", true);
            variables.Set("sits", false);
            variables.Set("takes", true);
            Know(variables, doorways);
        }

        static void KnowCaster(VariableDeclarations variables, Transform doorway, string name) => variables.Set(LatchkeyGraphs.Caster + name,
            doorway.Find("Frame " + name).GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(part => part.name == LiveShadows.CasterName));

        // The live shadows are laid anew after the doorways are built.
        internal static void KnowCasters()
        {
            var pair = GameObject.Find($"{Latchkey.Root}/{PairName}").transform;
            foreach (var name in Names) KnowCaster(Variables.Object(pair), pair.Find("Doorway " + name), name);
        }

        // Run it again after adding a seat.
        internal static void KnowSeats()
        {
            var pair = GameObject.Find($"{Latchkey.Root}/{PairName}");
            KnowSeats(Variables.Object(pair));
            EditorUtility.SetDirty(pair.GetComponent<Variables>());
        }

        static void KnowSeats(VariableDeclarations variables) => variables.Set("seats", Mounts.EverySeat());

        static void Know(VariableDeclarations variables, BSTeleporter[] doorways)
        {
            KnowSeats(variables);
            foreach (var (doorway, name) in doorways.Zip(Names, (doorway, name) => (doorway, name)))
            {
                variables.Set("doorway" + name, doorway.transform);
                variables.Set("teleporter" + name, doorway);
                variables.Set("opening" + name, doorway.GetComponent<BoxCollider>());
                variables.Set("film" + name, doorway.GetComponent<MeshRenderer>());
                variables.Set("frame" + name, doorway.transform.Find("Frame " + name).gameObject);
                KnowCaster(variables, doorway.transform, name);
                variables.Set("upright" + name, doorway.transform.Find("Solids/" + Upright).gameObject);
                variables.Set("shaft" + name, doorway.transform.Find("Solids/" + Shaft).gameObject);
                variables.Set(LatchkeyGraphs.Kind + name, LatchkeyGraphs.OnWall);
                variables.Set("shut" + name, doorway.transform.Find($"Solids/{Upright}/Shut").gameObject);
                variables.Set("open" + name, false);
                variables.Set("since" + name, 0f);
            }
        }

        static void GiveViews(BSTeleporter[] doorways)
        {
            var pair = doorways[0].transform.parent;
            var graph = LatchkeyGraphs.Views();
            foreach (var (name, isDesktop, nearest, other) in Views)
            {
                var old = pair.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var holder = ExperimentParts.Child(pair, name, Vector3.zero);
                holder.AddComponent<BSObjectId>();
                var filter = holder.AddComponent<BSPlatformFilter>();
                (filter.includeOnDesktop, filter.includeOnMobile) = (isDesktop, !isDesktop);
                var variables = ExperimentParts.Run(holder, graph);
                variables.Set("pair", pair.gameObject);
                variables.Set(LatchkeyGraphs.NearestLive, nearest);
                variables.Set(LatchkeyGraphs.OtherLive, other);
                foreach (var (doorway, which) in doorways.Zip(Names, (doorway, which) => (doorway, which)))
                {
                    variables.Set("doorway" + which, doorway.transform);
                    variables.Set("teleporter" + which, doorway);
                }
            }
        }

        static void GiveWay(BSTeleporter[] doorways)
        {
            foreach (var doorway in doorways) doorway.transform.Find("Backstop").gameObject.layer = BackstopLayer;
            var pair = doorways[0].transform.parent;
            var old = pair.Find("Way");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var variables = ExperimentParts.Run(ExperimentParts.Child(pair, "Way", Vector3.zero), LatchkeyWay.Graph());
            foreach (var (doorway, name) in doorways.Zip(Names, (doorway, name) => (doorway, name))) variables.Set("doorway" + name, doorway.transform);
            variables.Set("pair", pair.gameObject);
            LatchkeyWay.Declare(variables);
        }

        static Mesh Film()
        {
            // Its edge lies inside the frame, so the ring in front of it draws the edge a player sees.
            const float edge = Radius + FilmUnderRim;
            var middle = new Vector3(0f, Middle, FilmBehindPlane);
            var outline = Enumerable.Range(0, FilmSteps).Select(step => middle + Quaternion.Euler(0f, 0f, 180f - 360f * step / FilmSteps) * Vector3.right * edge).ToArray();
            var draft = new MeshDraft();
            draft.Fan(middle, Vector3.back, outline, point => new Vector2(0.5f, 0.5f) + (Vector2)(point - middle) * (0.5f * RimStart / edge));
            return draft.Save("Assets/TestField/Meshes/LatchkeyFilm.asset", false);
        }
    }
}
