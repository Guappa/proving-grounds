using System.Collections.Generic;
using System.Linq;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Real-time shadows for everything that moves, with the soft shadow that follows each piece cut down to where it
    // touches. The platform filter on the root is the one switch: where it leaves the root out, the soft shadows stay.
    public static class LiveShadows
    {
        const string RootName = "LiveShadows", AreaVariable = "_LiveShadowArea", TopName = "LiveShadowTop";
        internal const string CasterName = "LiveShadowCaster";
        const string FollowPath = "Assets/TestField/Materials/ContactShadow.mat", PlainPath = "Assets/TestField/Prefabs/Crate20Kg.prefab";
        // Main light by being the only live directional one, yet too dim to be seen.
        const float Unseen = 0.001f;
        // Indoors the lamps hang overhead; outdoors the shadows fall the way the baked sun's do.
        static readonly Vector3 LampsAim = new Vector3(70f, 35f, 0f);
        // Middle and half size on x and z, from the gallery's far rooms to the yard's end.
        internal static readonly Vector4 Reach = new Vector4(30f, 50f, 100f, 100f);
        const float HighestSurface = 1.6f, FlattestSlope = 0.5f, CellMetres = 0.05f;
        // Still scenery casts none, so a raised door's would lie on the floor with nothing in sight above it.
        static readonly string[] SlidesIntoWalls = { PuzzleRoom.RootName + "/Door" };
        static readonly string[] NotStoodOn = { "Roof" };

        [MenuItem("Tools/Test Field/Lay Live Shadows")]
        public static void Lay()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play mode before laying the live shadows: changes made while playing are thrown away.");
            var scene = SceneManager.GetActiveScene();
            foreach (var old in Every<Transform>(scene).Where(part => part.name == TopName || part.name == CasterName || part.name == RootName && part.parent == null).ToArray())
                Object.DestroyImmediate(old.gameObject);

            var root = new GameObject(RootName).transform;
            root.gameObject.AddComponent<BSObjectId>();
            root.gameObject.AddComponent<BSPlatformFilter>().includeOnMobile = false;
            var look = Look(scene, AssetDatabase.LoadAssetAtPath<Material>(FollowPath));
            foreach (var area in FacilityLayout.Load()) Catch(root, look, area.group, area.number.ToString("00"), scene);
            Catch(root, look, "Hall", "Hall", scene);
            Catch(root, look, FacilityLayout.Gallery().group, "Gallery", scene);

            var parts = Movers(scene).SelectMany(mover => Dress(mover, look)).ToArray();
            var variables = ExperimentParts.Run(root.gameObject, Graph(parts.Length));
            for (var index = 0; index < parts.Length; index++) variables.Set("part" + index, parts[index]);
            foreach (var cart in HillCart.All()) HillCart.FitLevels(cart);
            LatchkeyDoorways.KnowCasters();
            variables.Set("area", Reach);
            variables.Set("light", Light(root));
            variables.Set("lamps", Quaternion.Euler(LampsAim));
            variables.Set("sun", RenderSettings.sun.transform.rotation);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static Transform Light(Transform root)
        {
            var light = ExperimentParts.Child(root, "Shadow light", Vector3.up * 5f).AddComponent<Light>();
            light.transform.rotation = Quaternion.Euler(LampsAim);
            light.type = LightType.Directional;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            light.intensity = Unseen;
            light.bounceIntensity = 0f;
            light.shadows = LightShadows.Soft;
            // A light that names no quality gets the lowest, whose edges show the shadow map's steps.
            light.gameObject.AddComponent<UniversalAdditionalLightData>().softShadowQuality = SoftShadowQuality.High;
            return light.transform;
        }

        static IEnumerable<T> Every<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

        // Whatever has a soft shadow of its own moves.
        static IEnumerable<Transform> Movers(Scene scene) => Every<MeshRenderer>(scene)
            .Where(renderer => renderer.sharedMaterial != null && Follows(renderer.sharedMaterial.shader.name))
            .Select(renderer => renderer.transform.parent).Where(mover => !SlidesIntoWalls.Contains(ShadowCheck.PathOf(mover))).Distinct();

        // Drawn by a hidden caster, as AltPlay's own shaders can't cast.
        static IEnumerable<GameObject> Dress(Transform mover, Material look)
        {
            var plain = AssetDatabase.LoadAssetAtPath<GameObject>(PlainPath).GetComponentInChildren<MeshRenderer>().sharedMaterial;
            var bodies = mover.GetComponentsInChildren<MeshFilter>().Where(part => part.sharedMesh != null && IsBody(part)).ToArray();
            if (bodies.All(IsSeeThrough))
            {
                mover.Find(ContactShadows.Name).GetComponent<MeshRenderer>().sharedMaterial = SeeThroughLook();
                yield break;
            }
            foreach (var body in bodies)
            {
                var renderer = body.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                yield return Copy(body, CasterName, plain, ShadowCastingMode.ShadowsOnly);
                if (!IsSeeThrough(body)) yield return Copy(body, TopName, look, ShadowCastingMode.Off);
            }
        }

        static bool IsSeeThrough(MeshFilter part) => part.GetComponent<MeshRenderer>().sharedMaterial.renderQueue > (int)RenderQueue.GeometryLast;

        // A live shadow is solid black or nothing, so a bubble would throw a cannonball's.
        internal static Material SeeThroughLook() => ExperimentParts.MaterialOnce("ContactShadowSeeThrough", ContactShadows.ShaderName, made =>
        {
            made.CopyPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>(FollowPath));
            made.SetFloat("_SeeThrough", 1f);
            made.SetFloat("_Strength", 0.45f);
        });

        static bool Follows(string shader) => shader == ContactShadows.ShaderName || shader == OutlineShadows.ShaderName;

        static bool IsBody(MeshFilter part)
        {
            var renderer = part.GetComponent<MeshRenderer>();
            if (renderer == null || renderer.sharedMaterial == null || part.GetComponent<TMPro.TMP_Text>() != null) return false;
            var shader = renderer.sharedMaterial.shader.name;
            // What gives light, such as a beam or a lit ring, throws no shadow.
            return !Follows(shader) && !FarLevels.Holds(renderer) && !shader.EndsWith("/LampGlow") && !shader.EndsWith("/Frost") && !shader.EndsWith("/CartDash") && !AimLook.Is(renderer.sharedMaterial) && !shader.EndsWith("/Unlit");
        }

        static GameObject Copy(MeshFilter body, string name, Material material, ShadowCastingMode casting)
        {
            var copy = ExperimentParts.Child(body.transform, name, Vector3.zero);
            copy.AddComponent<MeshFilter>().sharedMesh = body.sharedMesh;
            var renderer = copy.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = Enumerable.Repeat(material, body.sharedMesh.subMeshCount).ToArray();
            Plain(renderer, casting);
            copy.SetActive(false);
            return copy;
        }

        static void Plain(MeshRenderer renderer, ShadowCastingMode casting)
        {
            renderer.shadowCastingMode = casting;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static Material Look(Scene scene, Material follow)
        {
            var look = ExperimentParts.MaterialOnce("LiveShadowCatcher", "TestField/LiveShadowCatcher", _ => { });
            ShadowSurfaces.Fit(scene, follow, SeeThroughLook(), look);
            ShadowSurfaces.MapGround(follow, SeeThroughLook());
            return look;
        }

        // One mesh for each area: the upward faces of all that stands still there, where they are, floor marks and mats included.
        static void Catch(Transform root, Material look, string group, string label, Scene scene)
        {
            var ground = scene.GetRootGameObjects().First(item => item.name == group).GetComponentsInChildren<MeshRenderer>()
                .Where(renderer => renderer.name == "Floor" || group.Contains("Vehicles") || group.Contains("Water")).Select(renderer => renderer.bounds).ToArray();
            var bounds = ground.Aggregate((sum, next) => { sum.Encapsulate(next); return sum; });
            var draft = new MeshDraft();
            var uv = new Vector2[3];
            var seen = new HashSet<(Vector3Int, Vector3Int, Vector3Int)>();
            foreach (var filter in Every<MeshFilter>(scene).Where(filter => Stands(filter) && filter.GetComponent<MeshRenderer>().bounds.Intersects(new Bounds(bounds.center, bounds.size + Vector3.up * 4f))))
            {
                var mesh = filter.sharedMesh;
                var points = mesh.vertices.Select(filter.transform.TransformPoint).ToArray();
                var corners = mesh.triangles;
                for (var corner = 0; corner < corners.Length; corner += 3)
                {
                    var face = new[] { points[corners[corner]], points[corners[corner + 1]], points[corners[corner + 2]] };
                    var middle = (face[0] + face[1] + face[2]) / 3f;
                    var normal = Vector3.Cross(face[1] - face[0], face[2] - face[0]);
                    if (normal.normalized.y < FlattestSlope || middle.y > HighestSurface || !InPlan(bounds, middle) || normal.magnitude / 2f < CellMetres * CellMetres) continue;
                    if (seen.Add((Rounded(face[0]), Rounded(face[1]), Rounded(face[2])))) draft.Patch(face, Vector3.up, uv);
                }
            }
            var catcher = ExperimentParts.Child(root, "Surfaces " + label, Vector3.zero);
            catcher.AddComponent<MeshFilter>().sharedMesh = draft.Save($"Assets/TestField/Meshes/LiveShadowSurfaces{label}.asset", false);
            var renderer = catcher.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = look;
            Plain(renderer, ShadowCastingMode.Off);
        }

        static Vector3Int Rounded(Vector3 point) => Vector3Int.RoundToInt(point * 1000f);

        static bool InPlan(Bounds bounds, Vector3 spot) =>
            spot.x >= bounds.min.x && spot.x <= bounds.max.x && spot.z >= bounds.min.z && spot.z <= bounds.max.z;

        static bool Stands(MeshFilter filter)
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            return renderer != null && filter.sharedMesh != null && filter.gameObject.activeInHierarchy && !NotStoodOn.Contains(filter.name) && filter.transform.root.name != LandBuilder.RootName
                && GameObjectUtility.AreStaticEditorFlagsSet(filter.gameObject, StaticEditorFlags.ContributeGI);
        }

        // Runs only where the filter keeps the root.
        static ScriptGraphAsset Graph(int parts)
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/LiveShadows.asset");
            var start = writer.Add(new Start());
            writer.InOrder(start.trigger, Enumerable.Range(0, parts).Select(index => (Unit)writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get("part" + index), true))
                .Append(writer.Call(typeof(Shader), "SetGlobalVector", new[] { typeof(string), typeof(Vector4) }, null, AreaVariable, writer.Get("area"))).ToArray());

            var frame = writer.Add(new Update());
            var north = writer.Read(typeof(Vector3), "z", writer.Add(new GetLocalUserState()).userPosition);
            var aim = writer.Choose(writer.IsMore(north, FacilityLayout.BuildingNorth), writer.Get("sun"), writer.Get("lamps"));
            writer.Flow(frame.trigger, writer.Write(typeof(Transform), "rotation", writer.Get("light"), aim).assign);
            return writer.Save();
        }
    }
}
