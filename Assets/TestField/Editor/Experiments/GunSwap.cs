using BS;
using BS.VisualScripting;
using Unity.VisualScripting;

namespace TestField.Building
{
    // What changes the way a held gun shoots. On PC the page passes its key on (page/src/gunSwap.ts).
    static class GunSwap
    {
        internal const string Holds = "holds";

        // B whichever hand holds the gun, and the left stick's press for who plays with the left hand alone. The app mutes the microphone with X.
        internal static ValueOutput IsPressed(GraphWriter writer, OnControllerButtonPressed pressed)
        {
            ValueOutput Is(ButtonType button) => writer.IsSame(pressed.buttonType, (int)button);
            var isLeft = writer.IsSame(pressed.handSide, (int)HandSide.LEFT);
            return writer.Both(writer.Get("held"), writer.Choose(isLeft, writer.Both(writer.Get("isLeft"), Is(ButtonType.THUMBSTICKCLICK)), Is(ButtonType.SECONDARY)));
        }

        // The app teleports with B and runs with the stick's press. A held thing's own blocks reach only the hand that holds it, and letting go of a second
        // gun lifts these for both, so a held gun sets them every frame. The frames begin where a graph sets "held".
        internal static ControlOutput KeepsButtons(GraphWriter writer)
        {
            var left = writer.When(writer.Get("isLeft"));
            writer.Flow(BlockB(writer, Resting.FramesWhile(writer, Holds, writer.Get("held")), true), left.enter);
            return Resting.Joined(writer, BlockStick(writer, left.ifTrue, true), left.ifFalse);
        }

        // Both go back to the app; a gun still held takes them again in the next frame.
        internal static ControlOutput GivesBack(GraphWriter writer, OnRelease released)
        {
            var left = writer.When(released.isLeft);
            writer.Flow(BlockB(writer, released.trigger, false), left.enter);
            return Resting.Joined(writer, BlockStick(writer, left.ifTrue, false), left.ifFalse);
        }

        static ControlOutput BlockB(GraphWriter writer, ControlOutput from, bool isBlocked)
        {
            var block = writer.Add(new SetBlockRightSecondary());
            writer.Feed(isBlocked, block.blockInput);
            writer.Flow(from, block.inputTrigger);
            return block.outputTrigger;
        }

        static ControlOutput BlockStick(GraphWriter writer, ControlOutput from, bool isBlocked)
        {
            var block = writer.Add(new SetBlockLeftThumbstickClick());
            writer.Feed(isBlocked, block.blockInput);
            writer.Flow(from, block.inputTrigger);
            return block.outputTrigger;
        }
    }
}
