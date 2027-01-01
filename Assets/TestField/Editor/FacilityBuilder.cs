using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AltspaceVRKit.Generators;
using AltspaceVRKit.SceneColliders;
using BS;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Builds each part of the facility under a root of its own: the arrival hall, every area, the site and the bounds.
    public static class FacilityBuilder
    {
        public const string ScenePath = "Assets/Scenes/TestField.unity";
        const string Folder = "Assets/TestField";
        const string HallRoot = "Hall", RefusingHolder = "Refusing";
        const string SampleRoot = "LookSample";
        const string SpawnPrefab = "Packages/com.sidequest.creator-sdk/Runtime/Resources/CreatorConveniences/Prefabs/SpawnRange.prefab";
        const float SpawnRadius = 1.5f;
        const int LastTestArea = 10;
        const float ColliderDepth = 0.5f;
        const float BoundsReach = 1000f, BoundsFloor = -6f, GuardCooldown = 1f;
        const string SiteRoot = "Site";
        internal const string SkyName = "Sky";
        const string BoundsRoot = "Bounds";
        static readonly string[] HidesWhatIsBehind = { "Shell", "Floor", "Roof" };
        const float LampStrength = 40f, LampReach = 21f, FloorShare = 0.3f, FloorSmoothness = 0.96f, MetalShare = 0.4f, MetalSmoothness = 0.62f, ReflectionDepth = 0.4f, YardReflectionReach = 30f;
        // Shares of the bake's detail; what stays out of the lightmaps takes light probes.
        const float FullDetail = 1f, YardDetail = 0.6f, OuterDetail = 0.4f, UnseenDetail = 0.05f, NotLightmapped = 0f;
        const float ProbeClearance = 0.15f;
        // Inside closed meshes no collider fills: the arrival hall's ducts and the vehicle yard's bumps.
        static readonly Vector3[] ClosedMeshSpots = { new Vector3(10.6f, 6.6f, 36.4f), new Vector3(-10.6f, 6.6f, 36.4f), new Vector3(45.77f, 0.4f, 113.63f), new Vector3(54.23f, 0.4f, 113.63f) };
        static readonly float[] StandingHeights = { 0.4f, 1.8f, 3.4f };
        // The painted sky's mean brightness above the horizon, which tools/sky_texture.py prints in linear light.
        static readonly Color SkyLight = new Color(0.385f, 0.456f, 0.58f).gamma;
        static readonly Vector3 OpenAirSpot = new Vector3(56f, 16f, 105f);
        // Four spots along a lamp keep its light within a percent of the whole panel's on average.
        const int PointsPerLamp = 4;
        internal static readonly Color LampColour = new Color(1f, 0.98f, 0.95f);
        static readonly Vector3 SpawnSpot = new Vector3(0f, 0f, -31f);
        // Where the look sample's own middle stands in area 01, counted from the area's opening.
        static readonly Vector3 SampleSpot = new Vector3(1f, 0f, 6f);

        [MenuItem("Tools/Test Field/Build Hall")]
        public static void BuildHall()
        {
            Build(HallRoot, root =>
            {
                PlaceHall(root, HallRoot, HallShells.Arrival(), HallBox(), GlossyFloor(), TrimMaterial(), LampMaterial());
                PlaceSpawn(root);
            });
        }

        // The gallery and the rooms that came with it; the ten test areas keep standing as they are.
        [MenuItem("Tools/Test Field/Build Showcase")]
        public static void BuildShowcase()
        {
            var gallery = FacilityLayout.Gallery();
            Build(gallery.group, root =>
            {
                root.SetPositionAndRotation(gallery.Origin, gallery.Turn);
                PlaceHall(root, gallery.group, HallShells.Gallery(), RoomOf(gallery), MatteFloor(), TrimMaterial(), LampMaterial());
            });
            foreach (var area in FacilityLayout.Load().Where(area => area.number > LastTestArea)) BuildArea(area);
        }

        [MenuItem("Tools/Test Field/Build Lecture Theatre")]
        public static void BuildTheatre() => BuildArea(MeetingHall.Hall);

        [MenuItem("Tools/Test Field/Build Puzzle Room Shell")]
        public static void BuildPuzzleRoom() => BuildArea(FacilityLayout.Find(PuzzleRoomShell.Number));

        [MenuItem("Tools/Test Field/Build Areas")]
        public static void BuildAreas()
        {
            foreach (var area in FacilityLayout.Load().Where(area => area.number <= LastTestArea)) BuildArea(area);
        }

        // The glass of every hall alone; walls, frames and light stay as they are.
        [MenuItem("Tools/Test Field/Build Windows")]
        public static void BuildWindows()
        {
            Build(HallRoot, root => PlaceGlass(root, HallRoot, HallShells.Arrival().Glass, HallBox()));
            var gallery = FacilityLayout.Gallery();
            Build(gallery.group, root => PlaceGlass(root, gallery.group, HallShells.Gallery().Glass, RoomOf(gallery)));
            foreach (var area in FacilityLayout.Load().Where(area => area.windows.Length > 0))
                Build(area.group, root => PlaceGlass(root, area.group, HallShells.Test(area).Glass, RoomOf(area)));
        }

        // Quest gives each piece one reflection probe, picked by where the piece is; glass between two rooms has to be told which.
        static void PlaceGlass(Transform root, string name, MeshDraft glass, Bounds room)
        {
            if (glass.TriangleCount == 0) return;
            var placed = PlaceMesh(root, "Glass", name + "Glass", glass, WindowGlass(), NotLightmapped);
            placed.GetComponent<MeshRenderer>().probeAnchor = root.Find("Reflection");
            // A test room's side of its windows faces nobody outside that room, and would cost a draw all along the hall.
            if (name != HallRoot && name != FacilityLayout.Gallery().group) SightLimits.Limit(placed.gameObject, room.size.magnitude);
        }

        static Bounds RoomOf(FacilityLayout.Area area)
        {
            var low = area.name == MeetingHall.Name ? -MeetingHall.Fall : area.number == PuzzleRoomShell.Number ? -PuzzleRoomShell.DeepestPit : 0f;
            var room = new Bounds();
            room.SetMinMax(new Vector3(-area.width / 2f, low, 0f), new Vector3(area.width / 2f, area.height, area.depth));
            return room;
        }

        static void BuildArea(FacilityLayout.Area area)
        {
            Build(area.group, root =>
            {
                root.SetPositionAndRotation(area.Origin, area.Turn);
                if (area.Outdoors) PlaceYard(root, area);
                else if (area.name == MeetingHall.Name) PlaceHall(root, area.group, HallShells.Test(area), RoomOf(area), TheatreCarpetMaterial(), TheatreMaterial(), UnlitMaterial("TheatreLamps", new Color(1f, 0.9f, 0.76f), 0));
                else PlaceHall(root, area.group, area.number == PuzzleRoomShell.Number ? PuzzleRoomShell.Build(area) : HallShells.Test(area), RoomOf(area), MatteFloor(), TrimMaterial(), LampMaterial());
            });
        }

        [MenuItem("Tools/Test Field/Build Site")]
        public static void BuildSite()
        {
            Build(SiteRoot, root =>
            {
                PlaceShell(root, SiteRoot, SiteMeshes.Exterior(), OuterDetail);
                PlaceMesh(root, "Roof", SiteRoot + "Roof", SiteMeshes.Roof(), SceneryMaterial(FacilityAtlas.Facility), UnseenDetail);
                PlaceSky(root);
                PlaceProbes(root, "OpenAir", OpenAirProbes()).position = OpenAirSpot;
                PlaceSun(root);
                PlaceSkyLight(root);
                SetSurroundings();
            });
        }

        // Players may go anywhere, so the only guard lies under all the land and sends whoever falls past it back to the spawn.
        [MenuItem("Tools/Test Field/Build Bounds")]
        public static void BuildBounds()
        {
            Build(BoundsRoot, root =>
            {
                var spawn = UnityEngine.Object.FindFirstObjectByType<BSSpawn>();
                if (spawn == null) throw new InvalidOperationException("The guards need the spawn to send players back to. Run Tools > Test Field > Build Hall first.");
                const string name = "Guard 1";
                var guard = FindOrCreate(root, name, () => new GameObject(name)).gameObject;
                guard.layer = ColliderRoles.BoundsLayer;
                guard.transform.position = Vector3.up * (BoundsFloor - BoundsReach / 2f);
                var box = guard.GetComponent<BoxCollider>();
                if (box == null) box = guard.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = Vector3.zero;
                box.size = new Vector3(2f * BoundsReach, BoundsReach, 2f * BoundsReach);
                if (guard.GetComponent<BSTeleporter>() == null) guard.AddComponent<BSTeleporter>();
                // Adding the teleporter also adds the SDK's portal picture, which a guard must not show.
                UnityEngine.Object.DestroyImmediate(guard.GetComponent<MeshRenderer>());
                UnityEngine.Object.DestroyImmediate(guard.GetComponent<MeshFilter>());
                Set(guard.GetComponent<BSTeleporter>(), teleporter =>
                {
                    teleporter.FindProperty("destination").objectReferenceValue = spawn.transform;
                    teleporter.FindProperty("useDestinationPosition").boolValue = false;
                    teleporter.FindProperty("portalPreviewEnabled").boolValue = false;
                    teleporter.FindProperty("showRuntimeVisual").boolValue = false;
                    teleporter.FindProperty("stopVelocity").boolValue = true;
                    teleporter.FindProperty("cooldown").floatValue = GuardCooldown;
                });
                foreach (var left in root.Cast<Transform>().Where(child => child != guard.transform).ToArray()) UnityEngine.Object.DestroyImmediate(left.gameObject);
            });
        }

        // What stops a player, without touching the pieces the bake has lit.
        [MenuItem("Tools/Test Field/Build Outdoor Solids")]
        public static void BuildOutdoorSolids()
        {
            Build(SiteRoot, root =>
            {
                PlaceColliders(root, SiteMeshes.Exterior());
            });
            // Not a rebuild: joining and the reflections have changed these roots since.
            foreach (var area in FacilityLayout.Load().Where(area => area.Outdoors))
                PlaceColliders(FindOrCreateRoot(SceneManager.GetActiveScene(), area.group), area.name == "Vehicles" ? YardShells.Vehicles(area) : YardShells.Water(area));
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        // The sun and the sky's own light alone; what they do to the scene shows after the next bake.
        [MenuItem("Tools/Test Field/Build Daylight")]
        public static void BuildDaylight() => Build(SiteRoot, root =>
        {
            PlaceSun(root);
            PlaceSkyLight(root);
            SetSurroundings();
        });

        [MenuItem("Tools/Test Field/Build Sky")]
        public static void BuildSky() => Build(SiteRoot, PlaceSky);

        // Its shader keeps it round whoever looks, so it must never be culled for where it stands, nor be merged with anything.
        static void PlaceSky(Transform root)
        {
            var sky = PlaceMesh(root, SkyName, SiteRoot + SkyName, SiteMeshes.Sky(), SkyMaterial(), NotLightmapped);
            var mesh = sky.GetComponent<MeshFilter>().sharedMesh;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4f * LandShape.Reach);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            GameObjectUtility.SetStaticEditorFlags(sky.gameObject, 0);
        }

        [MenuItem("Tools/Test Field/Build Look Sample")]
        public static void BuildSample()
        {
            Build(SampleRoot, root =>
            {
                var atlas = FacilityAtlas.Load(FacilityAtlas.Facility);
                var objects = FacilityLayout.Find(1);
                root.SetPositionAndRotation(objects.Origin + objects.Turn * SampleSpot, objects.Turn);
                PlaceStatic(root, "TestBench", FacilityMeshes.Bench(), new Vector3(-2.8f, 0f, 5.2f), 0f, holder =>
                    ColliderRoles.AddBox(holder, ColliderRole.Prop, Vector3.up * (FacilityMeshes.BenchHeight - FacilityMeshes.BenchTopThickness / 2f), Quaternion.identity,
                        new Vector3(FacilityMeshes.BenchWidth, FacilityMeshes.BenchTopThickness, FacilityMeshes.BenchDepth)));

                var benchTop = Vector3.up * FacilityMeshes.BenchHeight;
                PlaceProp(root, "Crate2Kg", 2f, new Vector3(-2.4f, 0f, 5.2f) + benchTop, 12f, body =>
                    AddCrate(body, FacilityMeshes.Crate(atlas, "crateLight", FacilityMeshes.LightCrateSize, 0.018f), "Crate2Kg", FacilityMeshes.LightCrateSize));
                PlaceProp(root, "Ball4Kg", 4f, new Vector3(-3.1f, 0f, 5.1f) + benchTop, -32f, body =>
                {
                    AddMesh(body, FacilityMeshes.Ball(atlas), "Ball4Kg");
                    var ball = body.AddComponent<SphereCollider>();
                    ball.center = Vector3.up * FacilityMeshes.BallRadius;
                    ball.radius = FacilityMeshes.BallRadius;
                    MakeHandle(body, BSGrabType.Soft, 0.01f);
                });
                PlaceProp(root, "Crate20Kg", 20f, new Vector3(-0.4f, 0f, 4.9f), -10f, body =>
                    AddCrate(body, FacilityMeshes.Crate(atlas, "crateHeavy", FacilityMeshes.HeavyCrateSize, 0.022f), "Crate20Kg", FacilityMeshes.HeavyCrateSize));
                PlaceProp(root, "Mallet5Kg", 5f, new Vector3(0.9f, 0f, 4.7f), 14f, body => AddMallet(body, atlas));
            });
        }

        internal static void Build(string rootName, Action<Transform> fill)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before building: changes made while playing are thrown away.");
            foreach (var folder in new[] { "Assets/Scenes", Folder + "/Materials", Folder + "/Meshes", Folder + "/Prefabs" }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var scene = OpenScene();
            var root = FindOrCreateRoot(scene, rootName);
            if (!GeneratorLedger.Guard(rootName, root))
                throw new InvalidOperationException($"'{rootName}' was not rebuilt. The Console's GENERATOR STOPPED or SKIPPED message says why; settle that, then build again.");
            root = FindOrCreateRoot(scene, rootName);
            fill(root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            GeneratorLedger.Record(rootName, root);
        }

        static Scene OpenScene()
        {
            var active = SceneManager.GetActiveScene();
            if (active.path == ScenePath) return active;
            if (active.isDirty) throw new InvalidOperationException($"'{active.name}' has unsaved changes. Save or discard them, then build again.");
            if (File.Exists(ScenePath)) return EditorSceneManager.OpenScene(ScenePath);
            var made = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // The ledger refuses a root whose scene has no file yet.
            EditorSceneManager.SaveScene(made, ScenePath);
            return made;
        }

        static Transform FindOrCreateRoot(Scene scene, string name)
        {
            var found = scene.GetRootGameObjects().FirstOrDefault(item => item.name == name);
            return found != null ? found.transform : new GameObject(name).transform;
        }

        static void Remove(Transform parent, string name)
        {
            var found = parent.Find(name);
            if (found != null) UnityEngine.Object.DestroyImmediate(found.gameObject);
        }

        static Transform FindOrCreate(Transform parent, string name, Func<GameObject> create)
        {
            var found = parent.Find(name);
            if (found != null) return found;
            var made = create();
            made.name = name;
            made.transform.SetParent(parent, false);
            return made.transform;
        }

        static void PlaceStatic(Transform root, string name, MeshDraft draft, Vector3 spot, float turn, Action<Transform> addColliders)
        {
            var mesh = draft.Save(MeshPath(name), true);
            var materials = new List<Material>();
            if (draft.HasPaint) materials.Add(SceneryMaterial(FacilityAtlas.Facility));
            if (draft.HasMetal) materials.Add(MetalMaterial());
            var prefab = PrefabOnce(name, made =>
            {
                made.AddComponent<MeshFilter>().sharedMesh = mesh;
                Dress(made.AddComponent<MeshRenderer>(), materials);
                addColliders(made.transform);
                NumberByOrder(made.transform);
                GameObjectUtility.SetStaticEditorFlags(made, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            });
            Repaint(prefab, materials);
            Place(root, name, prefab, spot, turn);
        }

        static void Dress(MeshRenderer renderer, List<Material> materials)
        {
            renderer.sharedMaterials = materials.ToArray();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // A saved prefab keeps the looks it was made with until they are written into it.
        static void Repaint(GameObject prefab, List<Material> materials)
        {
            var saved = prefab.GetComponent<MeshRenderer>();
            if (saved.sharedMaterials.SequenceEqual(materials) && saved.shadowCastingMode == ShadowCastingMode.Off) return;
            using (var opened = new PrefabUtility.EditPrefabContentsScope(AssetDatabase.GetAssetPath(prefab)))
                Dress(opened.prefabContentsRoot.GetComponent<MeshRenderer>(), materials);
        }

        static string MeshPath(string name) => $"{Folder}/Meshes/{name}.asset";

        // The ledger tells objects apart by name, and every box of one role starts with the same one.
        static void NumberByOrder(Transform holder)
        {
            foreach (Transform box in holder) box.name += $" {box.GetSiblingIndex() + 1}";
        }

        static void PlaceShell(Transform root, string name, ShellParts parts, float detail)
        {
            PlaceMesh(root, "Shell", name + "Shell", parts.Surfaces, SceneryMaterial(FacilityAtlas.Facility), detail);
            if (parts.Signs.TriangleCount > 0) PlaceMesh(root, "Signs", name + "Signs", parts.Signs, SceneryMaterial(FacilityAtlas.Site), detail);
            if (parts.Metal.TriangleCount > 0) PlaceMesh(root, "Metal", name + "Metal", parts.Metal, MetalMaterial(), detail);
            PlaceColliders(root, parts);
        }

        static void PlaceYard(Transform root, FacilityLayout.Area area)
        {
            var vehicles = area.name == "Vehicles";
            PlaceShell(root, area.group, vehicles ? YardShells.Vehicles(area) : YardShells.Water(area), YardDetail);
            SunlitGround.Cut(root);
            if (vehicles) PlaceRoughGround(root, area.group);
            const float edge = 1.5f, spacing = 9f, poolSpacing = 4f;
            var probes = ProbeGrid(vehicles ? YardShells.Yard : YardShells.Terrace, edge, spacing, StandingHeights).Concat(DoorwayProbes());
            if (!vehicles) probes = probes.Concat(ProbeGrid(YardShells.PoolBottom, 1f, poolSpacing, new[] { 0.4f - YardShells.PoolDepth, 1.6f - YardShells.PoolDepth }));
            PlaceProbes(root, "Probes", probes);
            PlaceYardReflection(root, area.group, vehicles ? YardShells.Yard : Rect.MinMaxRect(YardShells.Terrace.xMin, YardShells.Terrace.yMin, YardShells.Join.xMax, YardShells.Terrace.yMax));
        }

        // Open ground with a facade on one side: a picture held at the horizon stays put as a vehicle passes, where a box would slide the facade along with it.
        static void PlaceYardReflection(Transform root, string name, Rect ground)
        {
            var probe = ReflectionOf(root, name, new Vector3(ground.center.x, HallReflections.EyeHeight, ground.center.y));
            probe.boxProjection = false;
            probe.size = new Vector3(ground.width, 2f * YardReflectionReach, ground.height);
            probe.center = Vector3.zero;
        }

        static void PlaceColliders(Transform root, ShellParts parts)
        {
            Hold("Colliders", parts.Colliders);
            var refusing = Hold(RefusingHolder, parts.Refusing);
            if (refusing != null) refusing.gameObject.AddComponent<Rigidbody>().isKinematic = true;

            Transform Hold(string name, List<Action<Transform>> colliders)
            {
                Remove(root, name);
                if (colliders.Count == 0) return null;
                var holder = new GameObject(name).transform;
                holder.SetParent(root, false);
                foreach (var add in colliders) add(holder);
                NumberByOrder(holder);
                return holder;
            }
        }

        static Bounds HallBox()
        {
            var box = new Bounds();
            box.SetMinMax(new Vector3(FacilityLayout.HallWest, 0f, FacilityLayout.HallSouth), new Vector3(FacilityLayout.HallEast, FacilityLayout.HallHeight, FacilityLayout.HallNorth));
            return box;
        }

        static void PlaceHall(Transform root, string name, HallParts parts, Bounds room, Material floor, Material trim, Material lamps)
        {
            PlaceMesh(root, "Shell", name + "Shell", parts.Trim, trim, FullDetail);
            PlaceMesh(root, "Metal", name + "Metal", parts.Metal, MetalMaterial(), FullDetail);
            PlaceMesh(root, "Floor", name + "Floor", parts.Floor, floor, FullDetail);
            PlaceMesh(root, "Underlay", name + "Underlay", parts.Underlay, floor, NotLightmapped);
            if (parts.FloorMarks != parts.Common.Signs) PlaceMesh(root, "FloorMarks", name + "FloorMarks", parts.FloorMarks, GlossyFloorMarks(), FullDetail);
            if (parts.Common.Signs.TriangleCount > 0) PlaceMesh(root, "Signs", name + "Signs", parts.Common.Signs, SceneryMaterial(FacilityAtlas.Site), FullDetail);
            else Remove(root, "Signs");
            PlaceMesh(root, "Lamps", name + "Lamps", parts.Common.Lamps, lamps, NotLightmapped);
            PlaceColliders(root, parts.Common);
            if (parts.SoftLights.Count > 0) PlaceSoftLights(root, parts.SoftLights);
            else PlaceLampLights(root, parts.LampRuns, parts.LampShare);
            PlaceReflection(root, name, room);
            PlaceGlass(root, name, parts.Glass, room);
            const float edge = 1.2f, spacing = 4f, underRoof = 1.6f;
            var floorPlan = Rect.MinMaxRect(room.min.x, room.min.z, room.max.x, room.max.z);
            var probes = ProbeGrid(floorPlan, edge, spacing, StandingHeights.Append(parts.TrussFoot - underRoof).ToArray());
            foreach (var (low, height) in parts.LowFloors) probes = probes.Concat(ProbeGrid(low, edge, spacing, new[] { StandingHeights[0] + height }));
            PlaceProbes(root, "Probes", name == HallRoot ? probes : probes.Concat(DoorwayProbes()));
        }

        static IEnumerable<Vector3> ProbeGrid(Rect area, float edge, float spacing, float[] heights)
        {
            float[] Spots(float from, float to)
            {
                var gaps = Mathf.CeilToInt((to - from - 2f * edge) / spacing);
                return Enumerable.Range(0, gaps + 1).Select(index => Mathf.Lerp(from + edge, to - edge, index / (float)gaps)).ToArray();
            }
            return from x in Spots(area.xMin, area.xMax) from z in Spots(area.yMin, area.yMax) from y in heights select new Vector3(x, y, z);
        }

        // Light changes fastest in a way in, so probes stand on both sides of it and in it.
        static IEnumerable<Vector3> DoorwayProbes() =>
            from x in new[] { -2.4f, 0f, 2.4f } from z in new[] { -1f, -0.1f, 0.8f } from y in StandingHeights select new Vector3(x, y, z);

        // Round a spot high over the vehicle yard.
        static IEnumerable<Vector3> OpenAirProbes() =>
            from x in new[] { -5f, 5f } from y in new[] { -5f, 5f } from z in new[] { -5f, 5f } select new Vector3(x, y, z);

        static Transform PlaceProbes(Transform root, string name, IEnumerable<Vector3> spots)
        {
            var placed = FindOrCreate(root, name, () => new GameObject(name, typeof(LightProbeGroup)));
            placed.GetComponent<LightProbeGroup>().probePositions = InOpenAir(root, spots);
            return placed;
        }

        [MenuItem("Tools/Test Field/Free Buried Probes")]
        public static void FreeBuriedProbes()
        {
            var roots = OpenScene().GetRootGameObjects().Select(item => item.transform).Where(root => root.name != SiteRoot && root.Find("Probes") != null).ToArray();
            foreach (var root in roots)
                Build(root.name, built =>
                {
                    var group = built.Find("Probes").GetComponent<LightProbeGroup>();
                    group.probePositions = InOpenAir(built, group.probePositions);
                });
        }

        // A probe inside something solid bakes black. It moves to open air beside it, or goes where there is none; what is solid has to stand already.
        static Vector3[] InOpenAir(Transform root, IEnumerable<Vector3> spots)
        {
            Physics.SyncTransforms();
            return spots.Select(spot => OpenSpot(root.TransformPoint(spot))).Where(spot => spot.HasValue).Select(spot => root.InverseTransformPoint(spot.Value)).ToArray();
        }

        static Vector3? OpenSpot(Vector3 spot)
        {
            if (ClosedMeshSpots.Any(closed => Vector3.Distance(closed, spot) < ProbeClearance)) return null;
            if (!IsBuried(spot)) return spot;
            const int ways = 8;
            foreach (var reach in new[] { 0.2f, 0.4f, 0.6f })
                for (var way = 0; way < ways; way++)
                {
                    var aside = spot + Quaternion.Euler(0f, way * 360f / ways, 0f) * Vector3.forward * reach;
                    if (!IsBuried(aside)) return aside;
                }
            return null;
        }

        static bool IsBuried(Vector3 spot) =>
            Physics.OverlapSphere(spot, ProbeClearance, Physics.AllLayers, QueryTriggerInteraction.Ignore).Any(solid => solid.attachedRigidbody == null || solid.attachedRigidbody.name == RefusingHolder);

        static Transform LampHolder(Transform root)
        {
            Remove(root, "LampLights");
            var holder = new GameObject("LampLights").transform;
            holder.SetParent(root, false);
            return holder;
        }

        // Baked only: it lights nothing until the bake, and costs nothing after it.
        internal static Light BakedLight(Transform holder, string name, Vector3 spot, Color colour, float strength, float reach)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(holder, false);
            light.transform.localPosition = spot;
            light.type = LightType.Point;
            light.lightmapBakeType = LightmapBakeType.Baked;
            light.color = colour;
            light.intensity = strength;
            light.range = reach;
            return light;
        }

        static void PlaceSoftLights(Transform root, List<SoftLight> lights)
        {
            var holder = LampHolder(root);
            for (var index = 0; index < lights.Count; index++)
            {
                var soft = lights[index];
                var light = BakedLight(holder, $"Soft light {index + 1}", soft.Spot, soft.Colour, soft.Strength, soft.Reach);
                if (soft.Down) BakeryLights.MatchLamp(light);
                else BakeryLights.MatchGlow(light);
            }
        }

        static void PlaceLampLights(Transform root, List<Bounds> lamps, float share)
        {
            var holder = LampHolder(root);
            for (var index = 0; index < lamps.Count; index++)
            {
                var panel = lamps[index];
                // Bakery's point lights are candela over pi, which for a panel is its brightness times its area over pi.
                var strength = share * LampStrength * panel.size.x * panel.size.z / Mathf.PI / PointsPerLamp;
                for (var point = 0; point < PointsPerLamp; point++)
                {
                    var spot = panel.center + Vector3.forward * (panel.size.z * ((point + 0.5f) / PointsPerLamp - 0.5f));
                    var light = BakedLight(holder, $"Lamp {index + 1} point {point + 1}", spot, LampColour, strength, LampReach);
                    BakeryLights.MatchLamp(light);
                }
            }
        }

        // Shows a still picture of the room in its steel, and in the arrival hall's floor; HallReflections takes that picture.
        static void PlaceReflection(Transform root, string name, Bounds room)
        {
            var probe = ReflectionOf(root, name, new Vector3(room.center.x, HallReflections.EyeHeight, room.center.z));
            probe.boxProjection = true;
            // A surface exactly on the box's side gets none of its picture, so the box takes in half the walls and some ground.
            var box = room;
            box.Expand(FacilityLayout.PartitionThickness);
            box.min += Vector3.down * ReflectionDepth;
            // The box follows the world's axes, so a room turned a quarter swaps its sides.
            var turned = root.rotation * box.size;
            probe.size = new Vector3(Mathf.Abs(turned.x), box.size.y, Mathf.Abs(turned.z));
            probe.center = Vector3.up * (box.center.y - HallReflections.EyeHeight);
        }

        static ReflectionProbe ReflectionOf(Transform root, string name, Vector3 spot)
        {
            var placed = FindOrCreate(root, "Reflection", () => new GameObject("Reflection", typeof(ReflectionProbe)));
            placed.localPosition = spot;
            var probe = placed.GetComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(HallReflections.PathOf(name));
            probe.blendDistance = 0f;
            return probe;
        }

        static Transform PlaceMesh(Transform root, string name, string asset, MeshDraft draft, Material material, float detail)
        {
            var placed = FindOrCreate(root, name, () => new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)));
            var lightmapped = detail > NotLightmapped;
            var mesh = draft.Save(MeshPath(asset), lightmapped);
            if (FloorLineLight.HoldsLines(name) && FloorLineLight.Mend(mesh) > 0) AssetDatabase.SaveAssetIfDirty(mesh);
            placed.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = placed.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            // Its shadows are all in the bake, which switches casting on for itself.
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.scaleInLightmap = lightmapped ? detail : 1f;
            var flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
            if (HidesWhatIsBehind.Contains(name)) flags |= StaticEditorFlags.OccluderStatic;
            if (lightmapped) flags |= StaticEditorFlags.ContributeGI;
            GameObjectUtility.SetStaticEditorFlags(placed.gameObject, flags);
            return placed;
        }

        static void PlaceRoughGround(Transform root, string name)
        {
            var ground = PlaceMesh(root, "RoughGround", name + "Rough", YardShells.RoughGround(), SceneryMaterial(FacilityAtlas.Facility), YardDetail);
            var collider = ground.GetComponent<MeshCollider>();
            if (collider == null) collider = ground.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;
        }

        static void PlaceProp(Transform root, string name, float kilograms, Vector3 spot, float turn, Action<GameObject> fillBody)
        {
            var prefab = PrefabOnce(name, made =>
            {
                var body = made.AddComponent<Rigidbody>();
                body.mass = kilograms;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                made.AddComponent<BSWorldObject>();
                Set(made.AddComponent<BSSyncedObject>(), synced =>
                {
                    synced.FindProperty("kinematicIfNotOwned").boolValue = true;
                    synced.FindProperty("resetAfterSeconds").floatValue = ExperimentParts.LeftBehindSeconds;
                });
                var shape = new GameObject("Body") { layer = ColliderRoles.GrabbableLayer };
                shape.transform.SetParent(made.transform, false);
                fillBody(shape);
                ContactShadows.AddTo(made);
            });
            Place(root, name, prefab, spot, turn);
        }

        internal static GameObject PrefabOnce(string name, Action<GameObject> fill)
        {
            var path = $"{Folder}/Prefabs/{name}.prefab";
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (saved != null) return saved;
            var made = new GameObject(name);
            try
            {
                fill(made);
                return PrefabUtility.SaveAsPrefabAsset(made, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(made);
            }
        }

        static void Place(Transform root, string name, GameObject prefab, Vector3 spot, float turn) =>
            FindOrCreate(root, name, () => (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.gameObject.scene))
                .SetLocalPositionAndRotation(spot, Quaternion.Euler(0f, turn, 0f));

        static void AddMesh(GameObject body, MeshDraft draft, string name)
        {
            body.AddComponent<MeshFilter>().sharedMesh = draft.Save($"{Folder}/Meshes/{name}.asset", false);
            body.AddComponent<MeshRenderer>().sharedMaterial = PropMaterial();
        }

        static void AddCrate(GameObject body, MeshDraft draft, string name, float size)
        {
            AddMesh(body, draft, name);
            var box = body.AddComponent<BoxCollider>();
            box.center = Vector3.up * (size / 2f);
            box.size = Vector3.one * size;
            MakeHandle(body, BSGrabType.Soft, 0.01f);
        }

        static void AddMallet(GameObject body, FacilityAtlas atlas)
        {
            AddMesh(body, FacilityMeshes.Mallet(atlas), "Mallet5Kg");
            var head = body.AddComponent<BoxCollider>();
            head.center = Vector3.up * (FacilityMeshes.MalletHead.y / 2f);
            head.size = FacilityMeshes.MalletHead;
            var handle = new GameObject("Handle") { layer = ColliderRoles.GrabbableLayer };
            handle.transform.SetParent(body.transform, false);
            handle.transform.localPosition = Vector3.up * (FacilityMeshes.MalletHandleFoot + FacilityMeshes.MalletHandleLength / 2f);
            var grip = handle.AddComponent<CapsuleCollider>();
            grip.radius = FacilityMeshes.MalletHandleRadius;
            grip.height = FacilityMeshes.MalletHandleLength;
            MakeHandle(handle, BSGrabType.Cylinder, FacilityMeshes.MalletHandleRadius);
        }

        internal static void MakeHandle(GameObject target, BSGrabType type, float radius) => Set(target.AddComponent<BSGrabHandle>(), handle =>
        {
            handle.FindProperty("grabType").intValue = (int)type;
            handle.FindProperty("grabRadius").floatValue = radius;
        });

        internal static void Set(Component component, Action<SerializedObject> change)
        {
            var serialized = new SerializedObject(component);
            change(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void PlaceSpawn(Transform root)
        {
            var spawn = FindOrCreate(root, "Arrival", () => (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SpawnPrefab), root.gameObject.scene));
            spawn.SetPositionAndRotation(SpawnSpot, Quaternion.identity);
            Set(spawn.GetComponentInChildren<BSSpawn>(), serialized => serialized.FindProperty("radius").floatValue = SpawnRadius);
        }

        static void PlaceSun(Transform root)
        {
            var sun = FindOrCreate(root, "Sun", () => new GameObject("Sun", typeof(Light)));
            sun.SetPositionAndRotation(Vector3.up * 6f, Quaternion.Euler(52f, -38f, 0f));
            var light = sun.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.965f, 0.91f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            // Baked, so closed halls keep it off everything in them, props too, however far away.
            light.lightmapBakeType = LightmapBakeType.Baked;
            BakeryLights.MatchSun(light);
            RenderSettings.sun = light;
        }

        static void PlaceSkyLight(Transform root) =>
            BakeryLights.PlaceSky(FindOrCreate(root, "SkyLight", () => new GameObject("SkyLight")).gameObject, SkyLight);

        // The painted dome is the sky, so there is no skybox; anything outside every light probe and reflection still gets the sky's own.
        static void SetSurroundings()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = SkyLight;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Texture>(HallReflections.PathOf(HallReflections.Outdoors));
        }

        internal static Material SceneryMaterial(string atlas)
        {
            var material = MaterialAt(atlas == FacilityAtlas.Site ? "SiteScenery" : "FacilityScenery", "Universal Render Pipeline/Simple Lit");
            SetAtlas(material, atlas);
            MakeMatte(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        internal static Material TrimMaterial() => MatteMaterial("HallTrim", HallTrim.TexturePath);

        // The lecture theatre's wood, plaster and cloth.
        internal static Material TheatreMatMaterial() => MatteMaterial("TheatreMat", "Assets/TestField/Textures/TheatreMat.png");

        // The floor's texture runs over four metres, and the carpet's picture covers two.
        internal static Material TheatreCarpetMaterial()
        {
            var material = MatteMaterial("TheatreCarpet", TheatreShell.CarpetPath);
            material.SetTextureScale("_BaseMap", 2f * Vector2.one);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        internal static Material TheatreMaterial() => MatteMaterial("TheatreTrim", TheatreShell.TexturePath);

        static Material MatteFloor() => MatteMaterial("MatteFloor", HallTrim.FloorPath);

        static Material MatteMaterial(string name, string texture)
        {
            var material = MaterialAt(name, "Universal Render Pipeline/Simple Lit");
            SetTexture(material, texture);
            MakeMatte(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        // A little metal share lifts the reflection seen from above, which a plain coating shows only at a low angle.
        static Material GlossyFloor() => GlossyMaterial("FloorCoat", HallTrim.FloorPath, FloorShare, FloorSmoothness);

        static Material GlossyFloorMarks() => GlossyMaterial("FloorCoatMarks", FacilityAtlas.TexturePath(FacilityAtlas.Site), FloorShare, FloorSmoothness);

        internal static Material MetalMaterial() => GlossyMaterial("HallMetal", HallTrim.TexturePath, MetalShare, MetalSmoothness);

        // URP Lit, because the SDK's own PBR shader mirrors the sky instead of the room on PC.
        static Material GlossyMaterial(string name, string texture, float metallic, float smoothness)
        {
            var material = MaterialAt(name, "Universal Render Pipeline/Lit");
            SetTexture(material, texture);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        static Material WindowGlass()
        {
            var material = MaterialAt("WindowGlass", "TestField/Window Glass");
            material.SetTexture("_Relief", AssetDatabase.LoadAssetAtPath<Texture>($"{Folder}/Textures/GlassRelief.png"));
            material.SetTexture("_OutsideView", AssetDatabase.LoadAssetAtPath<Texture>(HallReflections.PathOf(HallReflections.Outdoors)));
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        internal static Material LampMaterial() => UnlitMaterial("RoofPanels", new Color(0.95f, 0.97f, 1f), 0);

        static Material SkyMaterial()
        {
            var material = MaterialAt("FacilitySky", "TestField/Far Sky");
            SetTexture(material, SiteMeshes.SkyPath);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        internal static Material UnlitMaterial(string name, Color colour, int queueOffset)
        {
            var material = MaterialAt(name, "BS/Mobile/Unlit");
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_VertexColor", 0f);
            material.SetFloat("_QueueOffset", queueOffset);
            MobileShaders.SetupKeywordsAndRenderState(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        static Material PropMaterial()
        {
            var material = MaterialAt("FacilityProps", MobileShaders.Diffuse);
            SetAtlas(material, FacilityAtlas.Facility);
            material.SetFloat("_VertexColor", 0f);
            MobileShaders.SetupKeywordsAndRenderState(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        // URP copies the base map into its legacy slot on import, which the ledger would read as someone's edit.
        internal static void SetTexture(Material material, string path)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        }

        static void SetAtlas(Material material, string name) => SetTexture(material, FacilityAtlas.TexturePath(name));

        static void MakeMatte(Material material)
        {
            material.SetFloat("_SpecularHighlights", 1f);
            material.SetColor("_SpecColor", Color.black);
            material.SetFloat("_Smoothness", 0f);
            material.DisableKeyword("_SPECULAR_COLOR");
            material.DisableKeyword("_SPECGLOSSMAP");
        }

        static Material MaterialAt(string name, string shaderName)
        {
            var path = $"{Folder}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"The shader '{shaderName}' is missing. Check that the SDK and URP packages are installed, then build again.");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
