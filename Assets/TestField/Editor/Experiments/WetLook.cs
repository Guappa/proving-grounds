using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Lays the water's coat (InWater.shader) over every loose item in the pool, wherever it came from, and takes it off again: one more draw for each part, only there.
    public static class WetLook
    {
        const string RootName = "Wet look in the pool", Coated = "coated", WithCoat = "withCoat", WithoutCoat = "withoutCoat";
        const string CoatPath = "Assets/TestField/Materials/InWater.mat", PrintPath = "Assets/TestField/Materials/WeightPrint.mat";
        const int Grabbable = 1 << 20;
        const float SecondsBetweenLooks = 0.2f;
        // Solid parts and their frost are coated. The printed weights come after them, then the coat over both.
        const float LastCoatedQueue = 2460f;
        const int PrintQueue = 2490;
        // The whole pool and a metre of air, so that a falling item has its coat before it is under. The coat shows nothing above the water.
        static readonly Vector3 Middle = new Vector3(-19f, -0.85f, 89f), Half = new Vector3(14.1f, 1.85f, 6.1f);

        [MenuItem("Tools/Test Field/Experiments/Refresh Wet Look")]
        public static void Refresh() => Graph();

        [MenuItem("Tools/Test Field/Experiments/Build Wet Look")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            var variables = ExperimentParts.Run(root.gameObject, Graph());
            variables.Set(Coated, new AotList());
            // The graph puts each item's own look in the first place before it uses either list.
            variables.Set(WithCoat, new[] { Coat(), Coat() });
            variables.Set(WithoutCoat, new[] { Coat() });
        });

        public static Material Coat() => AssetDatabase.LoadAssetAtPath<Material>(CoatPath);

        public static bool Takes(Renderer part) => part.sharedMaterials.Length == 1 && part.sharedMaterial.renderQueue <= LastCoatedQueue;

        public static Material PrintLook()
        {
            var look = AssetDatabase.LoadAssetAtPath<Material>(PrintPath);
            if (look != null) return look;
            look = new Material(FacilityFont.Load().material) { renderQueue = PrintQueue };
            AssetDatabase.CreateAsset(look, PrintPath);
            return look;
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/WetLook.asset");
            var rests = writer.Call(typeof(Shader), "GetGlobalFloat", new[] { typeof(string) }, null, "_QWRest").result;
            var looks = writer.When(writer.Not(writer.IsMore(rests, 0.5f)));
            writer.Flow(Resting.Every(writer, SecondsBetweenLooks), looks.enter);

            // Every coat comes off and goes back on in one frame, so none is ever left on an item that went home or changed hands.
            var last = writer.Add(new ForEach());
            writer.Feed(writer.Get(Coated), last.collection);
            writer.Flow(looks.ifTrue, last.enter);
            Wear(writer, Exists(writer, last.body, last.currentItem), last.currentItem, WithoutCoat);
            var emptied = writer.Add(new ClearList());
            writer.Feed(writer.Get(Coated), emptied.listInput);
            var search = writer.Call(typeof(Physics), "OverlapBox", new[] { typeof(Vector3), typeof(Vector3), typeof(Quaternion), typeof(int), typeof(QueryTriggerInteraction) },
                null, Middle, Half, Quaternion.identity, Grabbable, QueryTriggerInteraction.Ignore);
            var solids = writer.Add(new ForEach());
            writer.Feed(search.result, solids.collection);
            writer.Flow(writer.InOrder(last.exit, emptied, search), solids.enter);

            var body = writer.Read(typeof(Collider), "attachedRigidbody", solids.currentItem);
            var found = writer.Call(typeof(Component), "GetComponentsInChildren", new[] { typeof(System.Type) }, body, typeof(MeshRenderer));
            var parts = writer.Add(new ForEach());
            writer.Feed(found.result, parts.collection);
            writer.Flow(writer.InOrder(Exists(writer, solids.body, body), found), parts.enter);

            var count = writer.Add(new CountItems());
            writer.Feed(writer.Read(typeof(Renderer), "sharedMaterials", parts.currentItem), count.collection);
            var single = writer.When(writer.IsSame(count.count, 1));
            writer.Flow(parts.body, single.enter);
            var look = writer.Add(new NullCheck());
            writer.Feed(writer.Read(typeof(Renderer), "sharedMaterial", parts.currentItem), look.input);
            writer.Flow(single.ifTrue, look.enter);
            var solid = writer.When(writer.Not(writer.IsMore(writer.Read(typeof(Material), "renderQueue", writer.Read(typeof(Renderer), "sharedMaterial", parts.currentItem)), LastCoatedQueue)));
            writer.Flow(look.ifNotNull, solid.enter);
            var remember = writer.Add(new AddListItem());
            writer.Feed(writer.Get(Coated), remember.listInput);
            writer.Feed(parts.currentItem, remember.item);
            writer.Flow(Wear(writer, solid.ifTrue, parts.currentItem, WithCoat), remember.enter);
            return writer.Save();
        }

        static ControlOutput Exists(GraphWriter writer, ControlOutput from, ValueOutput thing)
        {
            var check = writer.Add(new NullCheck());
            writer.Feed(thing, check.input);
            writer.Flow(from, check.enter);
            return check.ifNotNull;
        }

        static ControlOutput Wear(GraphWriter writer, ControlOutput from, ValueOutput part, string looks) =>
            writer.InOrder(from, writer.SetItem(writer.Get(looks), 0, writer.Read(typeof(Renderer), "sharedMaterial", part)),
                writer.Write(typeof(Renderer), "sharedMaterials", part, writer.Get(looks)));
    }
}
