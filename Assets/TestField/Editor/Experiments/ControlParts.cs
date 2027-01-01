using System.Collections.Generic;
using BS;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // Consoles and push buttons in the facility's one control style: what a graph needs to know about each, and how a cap sinks.
    public static class ControlParts
    {
        const float ReturnMetresPerSecond = 0.06f, ReturnsWithin = 1f;
        const string Pressed = "pressed";

        public readonly struct PushButton
        {
            public readonly GameObject Target, Cap, Glow;
            public PushButton(GameObject target, GameObject cap, GameObject glow) { Target = target; Cap = cap; Glow = glow; }
        }

        public static Transform Console(Transform parent, string name, Vector3 spot, float width, IReadOnlyCollection<float> buttons)
        {
            var console = ExperimentParts.Child(parent, name, spot).transform;
            ExperimentParts.Part(console, name + "Body", ControlMeshes.Console(width, buttons), FacilityBuilder.MetalMaterial(), true);
            var height = ControlMeshes.DeckMiddle.y;
            ExperimentParts.Solid(console, "Console solid", Vector3.up * (height / 2f), new Vector3(width, height, ControlMeshes.ConsoleDepth));
            return console;
        }

        // Pressed anywhere on its face or bezel; the label stands below it on the deck.
        public static PushButton Button(Transform console, string name, string label, float across, string paint, ControlMeshes.Icon icon)
        {
            const float labelDrop = 0.112f, labelLift = 0.001f, reach = 0.05f;
            var button = ExperimentParts.Child(console, name, ControlMeshes.DeckMiddle + ControlMeshes.DeckTurn * new Vector3(across, 0f, ControlMeshes.ButtonRise));
            button.transform.localRotation = ControlMeshes.DeckTurn;
            button.layer = LayerMask.NameToLayer("UI");
            var target = button.AddComponent<BoxCollider>();
            target.center = Vector3.up * (reach / 2f);
            target.size = new Vector3(2f * ControlMeshes.ButtonRadius, reach, 2f * ControlMeshes.ButtonRadius);
            button.AddComponent<BSObjectId>();
            var cap = ExperimentParts.Part(button.transform, "ButtonCap" + icon + (paint == "amber" ? "" : "Light"), ControlMeshes.Cap(paint, icon), FacilityBuilder.MetalMaterial(), false);
            var glow = ExperimentParts.Part(button.transform, "ButtonGlow", ControlMeshes.Glow(), GlowMaterial(), false);
            glow.SetActive(false);
            var words = ExperimentParts.Words(button.transform, "Label", label, 0.36f, Color.white, new Vector3(0f, labelLift, -labelDrop), new Vector2(0.28f, 0.05f), TextAlignmentOptions.Center);
            words.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return new PushButton(button, cap, glow);
        }

        internal static Material GlowMaterial() => ExperimentParts.MaterialOnce("ButtonGlow", "Universal Render Pipeline/Unlit", made => made.SetColor("_BaseColor", new Color(1f, 0.86f, 0.5f)));

        // For the player who presses: down at once, then up again at the speed of a sprung button.
        public static void SinkWhenPressed(GraphWriter writer, string button, string cap)
        {
            var click = writer.Add(new BS.VisualScripting.OnClick());
            writer.Feed(writer.Get(button), click.banterPlayerEvents);
            writer.InOrder(click.trigger, writer.Write(typeof(Transform), "localPosition", Moved(writer, cap), Vector3.down * ControlMeshes.CapTravel),
                writer.Set(Resting.PressedUntil, writer.Plus(SoundGraphs.Now(writer), ReturnsWithin)), Resting.Begin(writer, Pressed));
            var step = writer.Times(writer.Read(typeof(Time), "deltaTime"), ReturnMetresPerSecond);
            var next = writer.Call(typeof(Vector3), "MoveTowards", new[] { typeof(Vector3), typeof(Vector3), typeof(float) }, null,
                writer.Read(typeof(Transform), "localPosition", Moved(writer, cap)), Vector3.zero, step).result;
            writer.WhilePressed = writer.InOrder(writer.WhilePressed ?? FramesAfterPress(writer), writer.Write(typeof(Transform), "localPosition", Moved(writer, cap), next));
        }

        static ControlOutput FramesAfterPress(GraphWriter writer) => Resting.FramesWhile(writer, Pressed, writer.IsMore(writer.Get(Resting.PressedUntil), SoundGraphs.Now(writer)));

        static ValueOutput Moved(GraphWriter writer, string cap) => writer.Read(typeof(GameObject), "transform", writer.Get(cap));
    }
}
