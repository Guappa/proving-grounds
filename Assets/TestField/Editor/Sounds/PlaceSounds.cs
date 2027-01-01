using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // The sound under water, for the player on this device.
    public static class PlaceSounds
    {
        public const string Swimming = "swimming";
        const string Under = "under", Sunk = "sunk";
        const float SinkPerSecond = 5f;

        public static void Fit(Transform root, GameObject swimming)
        {
            var variables = SoundGraphs.Attach(root.gameObject, Graph());
            variables.Set(Under, WorldSound.Underwater.SourceOn(root, "Under water", Vector3.zero));
            variables.Set(Swimming, swimming);
            variables.Set(Sunk, 0f);
        }

        static ScriptGraphAsset Graph()
        {
            var writer = SoundGraphs.Writer("PlaceSounds");
            var head = writer.Add(new GetLocalUserState()).userPosition;
            var submerged = writer.Both(writer.Get("wet", writer.Get(Swimming)), writer.IsMore(writer.Get("surface", writer.Get(Swimming)), writer.Read(typeof(Vector3), "y", head)));
            writer.InOrder(Building.Swimming.FramesByWater(writer, writer.Either(submerged, writer.IsMore(writer.Get(Sunk), 0f))),
                SoundGraphs.Ease(writer, Sunk, writer.Choose(submerged, 1f, 0f), SinkPerSecond),
                SoundGraphs.Volume(writer, Under, writer.Times(writer.Get(Sunk), WorldSound.Underwater.Volume)));
            return writer.Save();
        }
    }
}
