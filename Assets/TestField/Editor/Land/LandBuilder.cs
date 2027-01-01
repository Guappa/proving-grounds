using System.Collections.Generic;
using System.IO;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // The land round the building: ground out to the hills, grass near whoever looks, oaks, bushes and stones. All of it takes the
    // light probes of the open air and the shade painted in its maps, so nothing on it needs a lightmap.
    static class LandBuilder
    {
        public const string Folder = "Assets/TestField/Landscape", RootName = "Land", GrassName = "Grass";
        public const float LeafCut = 0.45f;
        // Shares of the view's height at which an oak takes its next look; under the last only its far shape is left.
        static readonly float[] OakLevels = { 0.26f, 0.15f, 0.085f };
        const float TrunkRadius = 0.24f, TrunkHeight = 3f;
        // Rock counts its grain by the metre, bark by the oak's own picture.
        const float RockGrainRepeats = 0.7f, RockGrainStrength = 1.5f, BarkGrainRepeats = 16f, BarkGrainStrength = 1f;

        [MenuItem("Tools/Test Field/Build Land")]
        public static void BuildLand() => FacilityBuilder.Build(RootName, root =>
        {
            foreach (var left in root.Cast<Transform>().ToArray()) Object.DestroyImmediate(left.gameObject);
            var openAir = GameObject.Find("Site/OpenAir").transform;
            var toSun = -GameObject.Find("Site/Sun").transform.forward;
            LandMesh near = LandGround.Near(), far = LandGround.Far();
            // Everything stands on the bare ground, so no grass grows out of a boulder.
            var bareGround = PlaceSolid(root, new[] { near, far });
            var oaks = LandPlants.Oaks(bareGround);
            var bushes = LandPlants.AllBushes(oaks, bareGround);
            var stones = LandPlants.Stones(oaks, bareGround);
            var height = LandMaps.MeasureHeight(bareGround);
            Object.DestroyImmediate(bareGround.gameObject);
            PlaceSolid(root, new[] { near, far, LandPlants.Merge(stones.Where(stone => stone.Model.StartsWith("Boulder"))) });
            LandMaps.Paint(oaks, bushes, LandPlants.Footprints(stones), toSun);
            var ground = GroundMaterial();
            // The ground in one piece: from the hills all of it is in view, and parts would only cost draws.
            AddToBake(Place(root, "Ground", near.Save("Ground"), ground, openAir));
            AddToBake(Place(root, "Ground beyond", far.Save("Ground beyond"), ground, openAir));
            PlaceMerged(root, "Stones", LandPlants.StoneMeshes(stones), ThingMaterial("Boulders", "Boulders", true, false, Vector4.zero), openAir);
            PlaceMerged(root, "Bushes", LandPlants.BushMeshes(bushes), ThingMaterial("Bushes", "LeafCards", false, true, new Vector4(-2f, -1f, 44f, 60f)), openAir);
            PlaceMerged(root, "Far oaks", LandPlants.FarOaks(oaks), ThingMaterial("FarOaks", "FarOaks", false, false, new Vector4(4f, 5f, 50000f, 60000f), true), openAir);
            PlaceOaks(root, oaks, openAir);
            Place(root, GrassName, LandGrass.Build(), GrassMaterial(height), openAir);
        });

        public static bool IsNearOak(Component part) => part.GetComponentInParent<LODGroup>() != null && part.transform.root.name == RootName;

        static MeshRenderer Place(Transform root, string name, Mesh mesh, Material material, Transform openAir)
        {
            var placed = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            placed.transform.SetParent(root, false);
            placed.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = placed.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            LightFromOpenAir(renderer, openAir);
            return renderer;
        }

        static void PlaceMerged(Transform root, string name, Mesh[] meshes, Material material, Transform openAir)
        {
            for (var index = 0; index < meshes.Length; index++) Place(root, $"{name} {index + 1}", meshes[index], material, openAir);
        }

        static void LightFromOpenAir(MeshRenderer renderer, Transform openAir)
        {
            renderer.probeAnchor = openAir;
            renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            // Their shade is painted, and nothing out here casts a live shadow.
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // The bake bounces the ground's light onto the building, and keeps no lightmap for it.
        static void AddToBake(MeshRenderer ground)
        {
            GameObjectUtility.SetStaticEditorFlags(ground.gameObject, StaticEditorFlags.ContributeGI);
            ground.receiveGI = ReceiveGI.LightProbes;
        }

        static MeshCollider PlaceSolid(Transform root, IEnumerable<LandMesh> pieces)
        {
            var shape = new LandMesh();
            foreach (var piece in pieces) shape.AddShape(piece);
            var holder = new GameObject("Solid") { layer = ColliderRoles.LayerOf(ColliderRole.Floor) };
            holder.transform.SetParent(root, false);
            var solid = holder.AddComponent<MeshCollider>();
            solid.sharedMesh = shape.Save("Solid ground");
            Physics.SyncTransforms();
            return solid;
        }

        static void PlaceOaks(Transform root, LandPlants.Oak[] oaks, Transform openAir)
        {
            var prefabs = "ABC".Select(kind => OakPrefab("Oak" + kind)).ToArray();
            var wood = new GameObject("Oaks").transform;
            wood.SetParent(root, false);
            for (var index = 0; index < oaks.Length; index++)
            {
                var oak = oaks[index];
                var placed = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[oak.Kind], wood);
                placed.name = $"Oak {index + 1}";
                placed.transform.SetPositionAndRotation(oak.Foot, Quaternion.Euler(0f, oak.Turn, 0f));
                placed.transform.localScale = Vector3.one * oak.Size;
                foreach (var renderer in placed.GetComponentsInChildren<MeshRenderer>()) renderer.probeAnchor = openAir;
            }
        }

        static GameObject OakPrefab(string name)
        {
            Directory.CreateDirectory(Folder + "/Prefabs");
            var made = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/Models/{name}Cards.fbx"));
            try
            {
                var bark = ThingMaterial(name + "Bark", name + "Bark", false, false, Vector4.zero, isBark: true);
                // The last look is small enough for all oaks to share one picture, and one draw.
                var distant = ThingMaterial("Tree", "Tree", false, false, Vector4.zero, true);
                var leaves = ThingMaterial("LeafCards", "LeafCards", false, true, Vector4.zero);
                var renderers = made.GetComponentsInChildren<MeshRenderer>().OrderBy(renderer => renderer.name).ToArray();
                foreach (var renderer in renderers)
                {
                    renderer.sharedMaterials = renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount == 1 ? new[] { distant } : new[] { bark, leaves };
                    LightFromOpenAir(renderer, null);
                }
                // Unity's import adds one by the parts' names.
                var levels = made.GetComponent<LODGroup>();
                levels.SetLODs(OakLevels.Select((height, level) => new LOD(height, new Renderer[] { renderers[level] })).ToArray());
                levels.RecalculateBounds();
                ColliderRoles.AddCapsule(made.transform, ColliderRole.Prop, Vector3.down * 0.3f, Vector3.up * TrunkHeight, TrunkRadius);
                return PrefabUtility.SaveAsPrefabAsset(made, $"{Folder}/Prefabs/{name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(made);
            }
        }

        static Material GroundMaterial()
        {
            var material = MaterialAt("Ground", "TestField/Land Ground");
            material.SetTexture("_GrassMap", Picture("Grass"));
            material.SetTexture("_SoilMap", Picture("Soil"));
            return SetMaps(material);
        }

        static Material GrassMaterial(Texture2D height)
        {
            var material = MaterialAt("GrassPatch", "TestField/Land Grass");
            material.SetTexture("_BaseMap", Picture("GrassCards"));
            material.SetTexture("_HeightMap", height);
            material.SetFloat("_Patch", LandGrass.Patch);
            material.SetFloat("_Cutoff", LeafCut);
            return SetMaps(material);
        }

        static Material SetMaps(Material material)
        {
            material.SetTexture("_LandMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LandMaps.LandPath));
            material.SetTexture("_NearMap", AssetDatabase.LoadAssetAtPath<Texture2D>(LandMaps.NearPath));
            material.SetVector("_LandFrame", LandMaps.Frame(LandMaps.LandSize));
            material.SetVector("_NearFrame", LandMaps.Frame(LandMaps.NearSize));
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        // `seen`: how far off, for each metre of its height, the thing grows out of its middle and then shrinks away: half of one over
        // the share of the view it fills.
        static Material ThingMaterial(string name, string picture, bool isRock, bool isCut, Vector4 seen, bool hasLooseLeaves = false, bool isBark = false)
        {
            var material = MaterialAt(name, "TestField/Land Things");
            material.SetTexture("_BaseMap", Picture(picture));
            material.SetTexture("_GrainMap", Picture(isBark ? "BarkGrain" : "RockGrain"));
            material.SetFloat("_GrainRepeats", isBark ? BarkGrainRepeats : RockGrainRepeats);
            material.SetFloat("_GrainStrength", isBark ? BarkGrainStrength : RockGrainStrength);
            material.SetVector("_Seen", seen);
            material.SetFloat("_Cutoff", LeafCut);
            material.SetFloat("_Cull", (float)(isCut || hasLooseLeaves ? CullMode.Off : CullMode.Back));
            material.SetFloat("_AlphaToMask", isCut ? 1f : 0f);
            Switch("_Rock", "_ROCK", isRock);
            Switch("_Bark", "_BARK", isBark);
            Switch("_Cut", "_CUT", isCut);
            Switch("_Shrinks", "_SHRINKS", seen != Vector4.zero);
            material.renderQueue = (int)(isCut ? RenderQueue.AlphaTest : RenderQueue.Geometry);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;

            // Unity sets the keyword again from the number whenever it imports the material.
            void Switch(string number, string keyword, bool isOn)
            {
                material.SetFloat(number, isOn ? 1f : 0f);
                CoreUtils.SetKeyword(material, keyword, isOn);
            }
        }

        static Texture2D Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/Textures/{name}.png");

        static Material MaterialAt(string name, string shaderName)
        {
            var path = $"{Folder}/Materials/{name}.mat";
            var shader = Shader.Find(shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) AssetDatabase.CreateAsset(material = new Material(shader), path);
            material.shader = shader;
            return material;
        }
    }
}
