using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 14: two plates with a trigger zone over each, one that looks for players and one that looks for things.
    public static class TriggerPads
    {
        const string RootName = "TriggerPads", Nobody = "-", PlayerPath = "try.pad.player";
        const float Size = 1.7f;

        [MenuItem("Tools/Test Field/Experiments/Build Trigger Pads")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            WorldSound.ImportAll();
            var graph = Graph();
            Pad(root, graph, "Players", -56.6f, true, "WHO WALKED IN?", "On Trigger Enter hands the graph a collider. User From Collider turns it into a player.");
            Pad(root, graph, "Things", -53f, false, "WHAT DROPPED IN?", "The same event for things. The graph reads the weight from the thing's Rigidbody.");
            var crate = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TestField/Prefabs/Crate2Kg.prefab"), root);
            crate.name = "Crate2Kg triggers 1";
            crate.transform.position = new Vector3(-51.4f, 0f, 0f);
        });

        static void Pad(Transform root, ScriptGraphAsset graph, string name, float x, bool wantsPlayers, string title, string line)
        {
            const float lift = 0.012f, tall = 2.2f, rim = 0.12f;
            var pad = ExperimentParts.Child(root, name, new Vector3(x, 0f, -0.6f)).transform;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.up * (lift / 2f), new Vector3(Size, lift, Size), 0.004f, (_, __) => ControlMeshes.Paint("amber"));
            draft.ChamferedBox(Vector3.up * (lift / 2f + 0.002f), new Vector3(Size - 2f * rim, lift, Size - 2f * rim), 0.002f, (_, __) => ControlMeshes.Paint("steelDark"));
            ExperimentParts.Part(pad, "TriggerPad", draft, FacilityBuilder.MetalMaterial(), true);
            var (value, _) = ExperimentParts.Readout(root, name + " reading", new Vector3(x, 0f, 0.8f), 0f, title, Nobody, line);
            value.enableAutoSizing = true;
            (value.fontSizeMin, value.fontSizeMax) = (0.8f, 2.4f);

            var zone = ExperimentParts.Child(pad, "Zone", Vector3.zero);
            var box = zone.AddComponent<BoxCollider>();
            (box.center, box.size, box.isTrigger) = (Vector3.up * (tall / 2f), new Vector3(Size, tall, Size), true);
            var variables = ExperimentParts.Run(zone, graph);
            variables.Set("wantsPlayers", wantsPlayers);
            variables.Set("valueText", value);
            SoundGraphs.GiveTakes(variables, "chimes", WorldSound.GateChime);
            variables.Set("chime", WorldSound.GateChime.SourceOn(pad, "Chime", Vector3.up));
        }

        [MenuItem("Tools/Test Field/Experiments/Refresh Trigger Pads")]
        public static void Refresh() => Graph();

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/TriggerPads.asset");
            Weigh(writer);
            NamePlayers(writer);
            return writer.Save();
        }

        // Every copy sees the thing land, as its body is shared. Floors and walls have no body.
        static void Weigh(GraphWriter writer)
        {
            var entered = writer.Add(new OnTriggerEnter());
            var (thing, body) = Things(entered.trigger, entered.collider);
            Play(writer, writer.InOrder(thing, Show(writer, writer.OneDecimal(writer.Read(typeof(Rigidbody), "mass", body), " kg"))));
            var left = writer.Add(new OnTriggerExit());
            writer.InOrder(Things(left.trigger, left.collider).Thing, Show(writer, Nobody));

            (ControlOutput Thing, ValueOutput Body) Things(ControlOutput from, ValueOutput collider)
            {
                var who = writer.Add(new UserFromCollider());
                writer.Feed(collider, who.collider);
                var wanted = writer.When(writer.Not(writer.Either(writer.Get("wantsPlayers"), who.isUser)));
                writer.Flow(from, wanted.enter);
                var attached = writer.Read(typeof(Collider), "attachedRigidbody", collider);
                var loose = writer.Add(new NullCheck());
                writer.Feed(attached, loose.input);
                writer.Flow(wanted.ifTrue, loose.enter);
                return (loose.ifNotNull, attached);
            }
        }

        // Each copy notices its own player alone and tells the room, as another player's body can't be counted on to touch here.
        static void NamePlayers(GraphWriter writer)
        {
            var name = writer.Read(typeof(BSUser), "name", writer.Add(new GetLocalUserInfo()).info);
            var entered = writer.Add(new OnTriggerEnter());
            writer.Flow(Ours(entered.trigger, entered.collider), Tell(name).inputTrigger);

            // A hand held out leaves the zone while its player stays, and whoever came in later keeps the board.
            var left = writer.Add(new OnTriggerExit());
            var head = writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, null, writer.Add(new GetLocalUserState()).userPosition).result;
            ValueOutput Past(string axis) => writer.IsMore(writer.Maths("Abs", writer.Read(typeof(Vector3), axis, head)), Size / 2f);
            var ours = writer.Call(typeof(string), "Equals", new[] { typeof(string) }, writer.Read(typeof(TMPro.TMP_Text), "text", writer.Get("valueText")), name).result;
            var gone = writer.When(writer.Both(ours, writer.Either(Past("x"), Past("z"))));
            writer.Flow(Ours(left.trigger, left.collider), gone.enter);
            writer.Flow(gone.ifTrue, Tell(Nobody).inputTrigger);

            var changed = writer.Add(new OnSpaceStateValueChanged());
            writer.Feed(PlayerPath, changed.path);
            var shows = writer.When(writer.Both(writer.Get("wantsPlayers"), writer.Not(changed.deleted)));
            writer.Flow(changed.trigger, shows.enter);
            var someone = writer.When(writer.Not(writer.Call(typeof(string), "Equals", new[] { typeof(string) }, changed.value, Nobody).result));
            writer.Flow(writer.InOrder(shows.ifTrue, Show(writer, changed.value)), someone.enter);
            Play(writer, someone.ifTrue);

            ControlOutput Ours(ControlOutput from, ValueOutput collider)
            {
                var who = writer.Add(new UserFromCollider());
                writer.Feed(collider, who.collider);
                var own = writer.When(writer.Both(writer.Get("wantsPlayers"), who.isLocalUser));
                writer.Flow(from, own.enter);
                return own.ifTrue;
            }

            SetSpaceStateValue Tell(object words)
            {
                var store = writer.Add(new SetSpaceStateValue());
                writer.Feed(PlayerPath, store.path);
                writer.Feed(words, store.value);
                return store;
            }
        }

        static void Play(GraphWriter writer, ControlOutput from) => SoundGraphs.Play(writer, from, "chime", "chimes", WorldSound.GateChime.Volume);

        static SetMember Show(GraphWriter writer, object words) => writer.Write(typeof(TMPro.TMP_Text), "text", writer.Get("valueText"), words);
    }
}
