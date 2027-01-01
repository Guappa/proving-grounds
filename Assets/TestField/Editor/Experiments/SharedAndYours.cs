using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 13: two balls and two switches, one of each shared with the room and one that changes for its player alone.
    public static class SharedAndYours
    {
        const string RootName = "SharedAndYours", LampPath = "try.shared.lamp", On = "ON", Off = "OFF";

        [MenuItem("Tools/Test Field/Experiments/Build Shared And Yours")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            const float apart = 0.42f, consoleAcross = 1.55f, buttons = 0.16f;
            root.SetPositionAndRotation(new Vector3(-33.6f, 0f, -7.5f), Quaternion.Euler(0f, ExperimentParts.FacingWestAreaEntrance, 0f));
            WorldSound.ImportAll();
            var (value, _) = ExperimentParts.Readout(root, "Shared reading", Vector3.zero, 0f, "WHO ELSE SEES IT?", Words(Off, Off), "Press both buttons and throw both balls. Then ask a friend what they see.");
            value.fontSize = 1.1f;
            var table = LayerPanels.Table(root, "Shared table", new Vector3(0f, 0f, -0.75f));
            Ball("Shared ball", -apart, "EVERYONE'S BALL");
            var own = Ball("Your ball", apart, "YOURS ALONE");
            Object.DestroyImmediate(own.GetComponent<BSSyncedObject>());
            var console = ControlParts.Console(root, "SharedConsole", new Vector3(consoleAcross, 0f, -0.75f), 0.72f, new[] { -buttons, buttons });
            var shared = ControlParts.Button(console, "Shared", "SHARED", -buttons, "amber", ControlMeshes.Icon.Take);
            var yours = ControlParts.Button(console, "Yours", "YOURS", buttons, "steelLight", ControlMeshes.Icon.Take);

            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Graph", Vector3.zero), Graph());
            variables.Set("valueText", value);
            foreach (var (name, button) in new[] { ("shared", shared), ("yours", yours) })
            {
                variables.Set(name + "Button", button.Target);
                variables.Set(name + "Cap", button.Cap);
                variables.Set(name + "Glow", button.Glow);
                variables.Set(name + "On", false);
            }
            variables.Set("ownBody", own.GetComponent<Rigidbody>());
            variables.Set("ownHome", own.transform.position);
            variables.Set("left", 0f);

            GameObject Ball(string name, float across, string words)
            {
                var ball = VaultHeist.Ball(table, name);
                ball.transform.localPosition = new Vector3(across, LayerPanels.TableTop + VaultHeist.BallRadius, 0.05f);
                var label = ExperimentParts.Words(table, name + " words", words, 0.7f, ExperimentParts.Slate, new Vector3(across, LayerPanels.TableTop + 0.002f, -0.17f), new Vector2(0.7f, 0.1f), TMPro.TextAlignmentOptions.Center);
                label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                return ball;
            }
        });

        static string Words(string shared, string yours) => $"SHARED {shared}   YOURS {yours}";

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/SharedAndYours.asset");
            ValueOutput Reads(string flag) => writer.Choose(writer.Get(flag), On, Off);
            Unit[] Show(string name) => new Unit[]
            {
                writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get(name + "Glow"), writer.Get(name + "On")),
                writer.Write(typeof(TMPro.TMP_Text), "text", writer.Get("valueText"), TimedGame.Joined(writer, TimedGame.Joined(writer, "SHARED ", Reads("sharedOn")), TimedGame.Joined(writer, "   YOURS ", Reads("yoursOn")))),
            };
            ControlOutput Pressed(string name)
            {
                ControlParts.SinkWhenPressed(writer, name + "Button", name + "Cap");
                var click = writer.Add(new OnClick());
                writer.Feed(writer.Get(name + "Button"), click.banterPlayerEvents);
                return click.trigger;
            }

            writer.InOrder(writer.InOrder(Pressed("yours"), writer.Set("yoursOn", writer.Not(writer.Get("yoursOn")))), Show("yours"));
            var store = writer.Add(new SetSpaceStateValue());
            writer.Feed(LampPath, store.path);
            writer.Feed(writer.Choose(writer.Get("sharedOn"), Off, On), store.value);
            writer.Flow(Pressed("shared"), store.inputTrigger);
            var changed = writer.Add(new OnSpaceStateValueChanged());
            writer.Feed(LampPath, changed.path);
            var gone = writer.When(changed.deleted);
            writer.Flow(changed.trigger, gone.enter);
            writer.InOrder(writer.InOrder(gone.ifFalse, writer.Set("sharedOn", writer.Call(typeof(string), "Equals", new[] { typeof(string) }, changed.value, On).result)), Show("shared"));
            BringHome(writer);
            return writer.Save();
        }

        // What a synced object does by itself: a ball left lying goes back to the table.
        static void BringHome(GraphWriter writer)
        {
            const float moving = 0.05f, away = 0.3f, SecondsBetweenLooks = 1f;
            var place = writer.Read(typeof(Rigidbody), "position", writer.Get("ownBody"));
            var apart = writer.Call(typeof(Vector3), "Distance", new[] { typeof(Vector3), typeof(Vector3) }, null, place, writer.Get("ownHome")).result;
            var lies = writer.Both(writer.IsMore(apart, away), writer.IsMore(moving, writer.Length(writer.Read(typeof(Rigidbody), "linearVelocity", writer.Get("ownBody")))));
            var left = writer.Set("left", writer.Choose(lies, writer.Plus(writer.Get("left"), SecondsBetweenLooks), 0f));
            var over = writer.When(writer.IsMore(writer.Get("left"), ExperimentParts.LeftBehindSeconds));
            writer.Flow(writer.InOrder(Resting.Every(writer, SecondsBetweenLooks), left), over.enter);
            writer.InOrder(over.ifTrue, writer.Write(typeof(Rigidbody), "position", writer.Get("ownBody"), writer.Get("ownHome")),
                writer.Write(typeof(Rigidbody), "angularVelocity", writer.Get("ownBody"), Vector3.zero), writer.Set("left", 0f));
        }
    }
}
