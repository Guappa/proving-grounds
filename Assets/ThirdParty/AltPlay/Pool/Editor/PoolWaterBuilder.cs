using System;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace TestField.AltPlay
{
    /// <summary>Makes the assets of AltPlay's water for the pool of area 10 and puts them in the scene. The numbers are those of PoolShape.hlsl.</summary>
    public static class PoolWaterBuilder
    {
        const string Root = "Assets/ThirdParty/AltPlay", Folder = Root + "/Pool/Generated";
        const float Wide = 28f, Across = 12f, Deep = 2.5f, SlopeFoot = -2f, Inset = 0.01f,
            // Under the 4 mm that shadows lie over the floor, so that they show on the drawn tiles.
            FloorInset = 0.002f,
            // Below 1 the tiles' light lines grow fainter than those on things in the water, which InWater.shader draws.
            LinesFromAbove = 1f;
        const int CellsWide = 196, CellsAcross = 84, Drops = 704;
        static readonly Vector3 Middle = new Vector3(-19f, 0f, 89f);

        [MenuItem("Tools/Test Field/Build AltPlay Pool Water")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Root + "/Pool", "Generated");
            var state = Map("PoolState", CellsWide, CellsAcross, GraphicsFormat.R32G32B32A32_SFloat, FilterMode.Point, true, 0, 1);
            var foam = Map("PoolFoam", CellsWide, CellsAcross, GraphicsFormat.R16G16B16A16_SFloat, FilterMode.Bilinear, true, 2);
            var surface = Map("PoolSurface", CellsWide, CellsAcross, GraphicsFormat.R16G16B16A16_SFloat, FilterMode.Bilinear, true, 3);
            var touch = Map("PoolTouch", 26, 2, GraphicsFormat.R32G32B32A32_SFloat, FilterMode.Point, true, 4);
            var tiles = Map("PoolTiles", 14, 6, GraphicsFormat.R16G16B16A16_SFloat, FilterMode.Point, false, 5);
            var drops = Map("PoolDrops", Drops, 2, GraphicsFormat.R32G32B32A32_SFloat, FilterMode.Point, true, 6);
            Wire(tiles.material, ("_Touch", touch));
            Wire(state.material, ("_Touch", touch), ("_Tiles", tiles));
            Wire(foam.material, ("_State", state), ("_Touch", touch), ("_Tiles", tiles));
            Wire(surface.material, ("_State", state), ("_Foam", foam));
            Wire(drops.material, ("_State", state), ("_Foam", foam), ("_Touch", touch));

            var detail = Texture(Root + "/Textures/Detail.png");
            var pattern = Texture(Root + "/Textures/Pattern.png");
            var tileArt = Texture("Assets/TestField/Textures/SiteAtlas.png");
            var water = Skin("PoolSurfaceLook", "QuestWater/Pool/Surface", ("_Surf", surface), ("_Foam", foam), ("_DetailTex", detail), ("_PatternTex", pattern),
                // Wired here and not through a probe: one read, never a blend of two, and the same in every renderer. Take Reflections rewrites this very file.
                ("_Yard", Texture("Assets/TestField/Textures/Area10WaterReflection.exr")));
            var lining = Skin("PoolLiningLook", "QuestWater/Pool/Lining", ("_Surf", surface), ("_DetailTex", detail), ("_TileTex", tileArt));
            lining.SetFloat("_LinesFromAbove", LinesFromAbove);
            var splash = Skin("PoolDropsLook", "QuestWater/Pool/Drops", ("_Drops", drops), ("_Surf", surface));

            var root = GameObject.Find("AltPlayPool");
            if (!root) root = new GameObject("AltPlayPool");
            root.transform.position = Middle;
            Draw(root, "Surface", SurfaceMesh(), water);
            Draw(root, "Lining", LiningMesh(), lining);
            Draw(root, "Drops", DropsMesh(), splash);
            Draw(root, "Mist", MistMesh(), Skin("PoolMistLook", "QuestWater/Pool/Mist", ("_Drops", drops), ("_Surf", surface)));
            var mist = root.transform.Find("Mist").gameObject;
            var onPcAlone = mist.GetComponent<BS.BSPlatformFilter>();
            if (!onPcAlone) onPcAlone = mist.AddComponent<BS.BSPlatformFilter>();
            onPcAlone.includeOnMobile = false;
            var level = Child(root, "Sea level here");
            var machine = level.GetComponent<ScriptMachine>();
            if (!machine) machine = level.AddComponent<ScriptMachine>();
            machine.nest.source = GraphSource.Macro;
            machine.nest.macro = SeaLevelGraph();
            EditorUtility.SetDirty(machine);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        static Texture Texture(string path) => AssetDatabase.LoadAssetAtPath<Texture>(path) ?? throw new InvalidOperationException("Missing texture " + path + ". Copy it from AltPlay again, see AGENTS.md, Sources.");

        static T Put<T>(T made, string path) where T : UnityEngine.Object
        {
            var saved = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!saved)
            {
                AssetDatabase.CreateAsset(made, path);
                return made;
            }
            made.name = saved.name;
            EditorUtility.CopySerialized(made, saved);
            // Without this the graphics card keeps drawing the mesh the asset held before.
            if (saved is Mesh mesh) mesh.vertices = mesh.vertices;
            EditorUtility.SetDirty(saved);
            return saved;
        }

        static void Wire(Material material, params (string name, Texture texture)[] sources)
        {
            foreach (var (name, texture) in sources) material.SetTexture(name, texture);
            EditorUtility.SetDirty(material);
        }

        static Material Skin(string name, string shader, params (string name, Texture texture)[] sources)
        {
            var material = Put(new Material(Shader.Find(shader)), $"{Folder}/{name}.mat");
            Wire(material, sources);
            return material;
        }

        static CustomRenderTexture Map(string name, int width, int height, GraphicsFormat format, FilterMode filter, bool readsItself, params int[] passes)
        {
            var map = new CustomRenderTexture(width, height, format)
            {
                material = Skin(name + "Step", "QuestWater/Pool/Water"),
                doubleBuffered = readsItself, filterMode = filter, wrapMode = TextureWrapMode.Clamp, useMipMap = false,
                updateMode = CustomRenderTextureUpdateMode.Realtime, initializationMode = CustomRenderTextureUpdateMode.OnLoad,
                initializationSource = CustomRenderTextureInitializationSource.TextureAndColor, initializationColor = Color.clear,
            };
            map.SetUpdateZones(passes.Select(pass => new CustomRenderTextureUpdateZone
                { updateZoneCenter = Vector3.one / 2f, updateZoneSize = Vector3.one, passIndex = pass, needSwap = readsItself }).ToArray());
            // A saved texture keeps its size and second buffer whatever is copied over it, so it is only made once.
            string path = $"{Folder}/{name}.asset";
            var saved = AssetDatabase.LoadAssetAtPath<CustomRenderTexture>(path);
            if (saved && (saved.width != width || saved.height != height || saved.doubleBuffered != readsItself)) AssetDatabase.DeleteAsset(path);
            return Put(map, path);
        }

        static GameObject Child(GameObject root, string name)
        {
            var found = root.transform.Find(name);
            if (found) return found.gameObject;
            var made = new GameObject(name);
            made.transform.SetParent(root.transform, false);
            return made;
        }

        static void Draw(GameObject root, string name, Mesh mesh, Material material)
        {
            var part = Child(root, name);
            var filter = part.GetComponent<MeshFilter>();
            if (!filter) filter = part.AddComponent<MeshFilter>();
            var drawn = part.GetComponent<MeshRenderer>();
            if (!drawn) drawn = part.AddComponent<MeshRenderer>();
            filter.sharedMesh = mesh;
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            drawn.lightProbeUsage = LightProbeUsage.Off;
            drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static float Bed(float x) => Mathf.Max(-Deep, (x - Wide / 2f) * Deep / (Wide / 2f - SlopeFoot));

        static Mesh SurfaceMesh()
        {
            // Four times as fine where the waterline runs: between coarse corners the sheet hangs over the floor. Heights 1 and 2 mark the two rings that run out over the rim.
            const float coarse = 0.28f, fine = 0.07f, shore = Wide / 2f - 3.64f;
            var across = Enumerable.Range(0, Mathf.RoundToInt((shore + Wide / 2f) / coarse)).Select(i => i * coarse - Wide / 2f)
                .Concat(Enumerable.Range(0, Mathf.RoundToInt((Wide / 2f - shore) / fine) + 1).Select(i => shore + i * fine)).ToList();
            var along = Enumerable.Range(0, Mathf.RoundToInt(Across / coarse)).Select(i => i * Across / Mathf.RoundToInt(Across / coarse) - Across / 2f).Append(Across / 2f).ToList();
            float Ring(int index, int last) => Mathf.Max(0, 2 - index, index - last + 2);
            for (var ring = 0; ring < 2; ring++)
            {
                across = across.Prepend(-Wide / 2f).Append(Wide / 2f).ToList();
                along = along.Prepend(-Across / 2f).Append(Across / 2f).ToList();
            }
            int columns = across.Count - 1, rows = along.Count - 1;
            var mesh = new Mesh
            {
                name = "PoolSurfaceMesh",
                vertices = along.SelectMany((z, row) => across.Select((x, column) => new Vector3(x, Mathf.Max(Ring(row, rows), Ring(column, columns)), z))).ToArray(),
                triangles = Enumerable.Range(0, columns * rows).SelectMany(i =>
                {
                    int corner = i / columns * (columns + 1) + i % columns, above = corner + columns + 1;
                    return new[] { corner, above, above + 1, corner, above + 1, corner + 1 };
                }).ToArray(),
                bounds = new Bounds(new Vector3(0f, -0.2f, 0f), new Vector3(Wide + 2f, 2f, Across + 2f)),
            };
            return Put(mesh, Folder + "/PoolSurfaceMesh.asset");
        }

        static Mesh LiningMesh()
        {
            float west = -Wide / 2f + Inset, east = Wide / 2f, side = Across / 2f - Inset, floor = -Deep + FloorInset;
            // The slope keeps its gap to the painted tiles up to the shallow end, or the two would mix there.
            var south = new[] { new Vector3(west, 0, -side), new Vector3(east, FloorInset, -side), new Vector3(SlopeFoot, floor, -side), new Vector3(west, floor, -side) };
            var north = south.Select(p => new Vector3(p.x, p.y, side)).ToArray();
            var draft = new System.Collections.Generic.List<(Vector3 at, Vector3 normal)>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
            {
                bool turns = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f;
                foreach (var p in turns ? new[] { a, c, b, a, d, c } : new[] { a, b, c, a, c, d }) draft.Add((p, normal));
            }
            Quad(south[3], south[2], north[2], north[3], Vector3.up);
            Quad(south[2], south[1], north[1], north[2], Vector3.up);
            Quad(south[0], south[3], north[3], north[0], Vector3.right);
            Quad(south[0], south[1], south[2], south[3], Vector3.forward);
            Quad(north[0], north[1], north[2], north[3], Vector3.back);
            var mesh = new Mesh { name = "PoolLiningMesh", vertices = draft.Select(p => p.at).ToArray(), normals = draft.Select(p => p.normal).ToArray(), triangles = Enumerable.Range(0, draft.Count).ToArray() };
            mesh.RecalculateBounds();
            return Put(mesh, Folder + "/PoolLiningMesh.asset");
        }

        static Mesh DropsMesh()
        {
            const int sides = 5, splashes = 192, beads = 4;
            // Its drop in whole numbers, and which bead of that drop in tenths.
            var places = Enumerable.Range(0, Drops).SelectMany(slot => Enumerable.Range(0, slot < splashes ? 1 : beads).Select(bead => slot + 0.1f * bead)).ToArray();
            var corners = Enumerable.Range(0, sides).Select(i => new Vector3(Mathf.Sin(i * 2f * Mathf.PI / sides), Mathf.Cos(i * 2f * Mathf.PI / sides))).ToArray();
            var mesh = new Mesh
            {
                name = "PoolDropsMesh",
                vertices = places.SelectMany(place => corners.Select(c => c + Vector3.forward * place)).ToArray(),
                triangles = Enumerable.Range(0, places.Length).SelectMany(i => Enumerable.Range(1, sides - 2).SelectMany(side => new[] { 0, side, side + 1 }).Select(c => sides * i + c)).ToArray(),
                bounds = new Bounds(Vector3.zero, new Vector3(Wide, 8f, Across)),
            };
            return Put(mesh, Folder + "/PoolDropsMesh.asset");
        }

        // A soft puff round every eighth drop of spray.
        static Mesh MistMesh()
        {
            const int splashes = 192, apart = 8;
            var slots = Enumerable.Range(0, (Drops - splashes) / apart).Select(i => splashes + i * apart).ToArray();
            var corners = new[] { new Vector3(-1, -1), new Vector3(-1, 1), new Vector3(1, 1), new Vector3(1, -1) };
            var mesh = new Mesh
            {
                name = "PoolMistMesh",
                vertices = slots.SelectMany(slot => corners.Select(c => c + Vector3.forward * slot)).ToArray(),
                triangles = Enumerable.Range(0, slots.Length).SelectMany(i => new[] { 0, 1, 2, 0, 2, 3 }.Select(c => 4 * i + c)).ToArray(),
                bounds = new Bounds(Vector3.zero, new Vector3(Wide, 8f, Across)),
            };
            return Put(mesh, Folder + "/PoolMistMesh.asset");
        }

        /// <summary>
        /// AltPlay's belt, sounds and ice all ask one sea for its level (_QWSetTide, in tenths of a metre). There is no sea here: it stands at the
        /// pool's level beside the pool and far under the ground elsewhere. Away from the pool the water also rests (_QWRest).
        /// </summary>
        static ScriptGraphAsset SeaLevelGraph()
        {
            var graph = new FlowGraph { title = "Sea level here", summary = "Puts the sea at the pool's level near the pool and away elsewhere, and lets the pool rest when this player is far." };
            T Add<T>(T unit, float x, float y) where T : Unit { unit.position = new Vector2(x, y); graph.units.Add(unit); return unit; }
            InvokeMember Call(Type type, string name, float x, float y, params object[] given)
            {
                var types = given.Select(value => value is ValueOutput ? typeof(float) : value.GetType()).ToArray();
                var unit = Add(new InvokeMember(new Member(type, name, types)), x, y);
                for (int i = 0; i < given.Length; i++)
                {
                    if (given[i] is ValueOutput from) from.ConnectToValid(unit.inputParameters[i]);
                    else unit.inputParameters[i].SetDefaultValue(given[i]);
                }
                return unit;
            }
            ValueOutput Beyond(string axis, float middle, float half, float y)
            {
                var at = Call(typeof(Shader), "GetGlobalFloat", -1500, y, "_QWMe" + axis).result;
                var off = Add(new ScalarSubtract(), -1200, y);
                at.ConnectToValid(off.minuend);
                off.subtrahend.SetDefaultValue(middle);
                var away = Add(new ScalarSubtract(), -700, y);
                Call(typeof(Mathf), "Abs", -950, y, off.difference).result.ConnectToValid(away.minuend);
                away.subtrahend.SetDefaultValue(half);
                return away.difference;
            }
            var far = Call(typeof(Mathf), "Max", -450, 200, Beyond("X", Middle.x, Wide / 2f, 200), Beyond("Z", Middle.z, Across / 2f, 400)).result;
            var tide = Call(typeof(Mathf), "Lerp", 0, 200, -1.5f, -600f, Call(typeof(Mathf), "InverseLerp", -200, 200, 1f, 1.1f, far).result).result;
            var rest = Call(typeof(Mathf), "InverseLerp", 0, 450, 24f, 24.1f, far).result;
            var tell = Call(typeof(Shader), "SetGlobalFloat", 300, 0, "_QWSetTide", tide);
            var tellRest = Call(typeof(Shader), "SetGlobalFloat", 600, 0, "_QWRest", rest);
            Add(new Update(), 0, 0).trigger.ConnectToValid(tell.enter);
            tell.exit.ConnectToValid(tellRest.enter);
            var asset = ScriptableObject.CreateInstance<ScriptGraphAsset>();
            asset.graph = graph;
            string path = Folder + "/SeaLevelHere.asset";
            var saved = AssetDatabase.LoadAssetAtPath<ScriptGraphAsset>(path);
            if (!saved)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
            saved.graph = graph;
            EditorUtility.SetDirty(saved);
            return saved;
        }
    }
}
