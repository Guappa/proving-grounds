using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 12: two rods that differ in one setting, whether another player may take it out of your hand, and a button that lets go
    // of whatever you hold.
    public static class HandOver
    {
        const string RootName = "HandOver", HolderPath = "try.handover.holder", Nobody = "-";

        [MenuItem("Tools/Test Field/Experiments/Build Hand Over")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            const float apart = 0.42f, consoleAcross = 1.5f;
            root.SetPositionAndRotation(new Vector3(-38.4f, 0f, -29.6f), Quaternion.Euler(0f, ExperimentParts.FacingEastAreaEntrance, 0f));
            WorldSound.ImportAll();
            var (value, _) = ExperimentParts.Readout(root, "Holder reading", Vector3.zero, 0f, "LAST PICKED UP BY", Nobody, "Hold a rod out to a friend. Only the amber one can be taken from your hand.");
            value.enableAutoSizing = true;
            (value.fontSizeMin, value.fontSizeMax) = (0.8f, 2.4f);
            var table = LayerPanels.Table(root, "Hand over table", new Vector3(0f, 0f, -0.75f));
            var free = Rod("Rod to take", "amber", true, -apart, "CAN BE TAKEN");
            var kept = Rod("Rod to keep", "steelLight", false, apart, "HOLDER KEEPS IT");
            var console = ControlParts.Console(root, "LetGoConsole", new Vector3(consoleAcross, 0f, -0.75f), 0.4f, new[] { 0f });
            var button = ControlParts.Button(console, "Let go", "LET GO", 0f, "amber", ControlMeshes.Icon.Take);

            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Graph", Vector3.zero), Graph());
            variables.Set("freeRod", free);
            variables.Set("keptRod", kept);
            variables.Set("valueText", value);
            variables.Set("letGoButton", button.Target);
            variables.Set("letGoCap", button.Cap);

            GameObject Rod(string name, string paint, bool handOver, float across, string words)
            {
                var rod = VaultHeist.Rod(table, name, paint, 1f, handOver);
                rod.transform.localPosition = new Vector3(across, LayerPanels.TableTop + VaultHeist.RodRadius, 0.05f);
                rod.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var label = ExperimentParts.Words(table, name + " words", words, 0.7f, ExperimentParts.Slate, new Vector3(across, LayerPanels.TableTop + 0.002f, -0.14f), new Vector2(0.7f, 0.1f), TMPro.TextAlignmentOptions.Center);
                label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                return rod;
            }
        });

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/HandOver.asset");
            ControlParts.SinkWhenPressed(writer, "letGoButton", "letGoCap");
            var click = writer.Add(new OnClick());
            writer.Feed(writer.Get("letGoButton"), click.banterPlayerEvents);
            writer.Flow(click.trigger, writer.Add(new ReleaseGrab()).inputTrigger);

            foreach (var rod in new[] { "freeRod", "keptRod" })
            {
                var grab = writer.Add(new OnGrab());
                writer.Feed(writer.Get(rod), grab.banterHeldEvents);
                var store = writer.Add(new SetSpaceStateValue());
                writer.Feed(HolderPath, store.path);
                writer.Feed(writer.Read(typeof(BSUser), "name", writer.Add(new GetLocalUserInfo()).info), store.value);
                writer.Flow(grab.trigger, store.inputTrigger);
            }
            var changed = writer.Add(new OnSpaceStateValueChanged());
            writer.Feed(HolderPath, changed.path);
            var gone = writer.When(changed.deleted);
            writer.Flow(changed.trigger, gone.enter);
            writer.Flow(gone.ifFalse, writer.Write(typeof(TMPro.TMP_Text), "text", writer.Get("valueText"), changed.value).assign);
            return writer.Save();
        }
    }
}
