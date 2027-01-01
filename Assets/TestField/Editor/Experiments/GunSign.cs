using UnityEngine;
using ColorUtility = UnityEngine.ColorUtility;

namespace TestField.Building
{
    // What a gun does and how to use it, on the gun wall or on a board of its own beside the gun.
    sealed class GunSign
    {
        internal static readonly Vector2 Size = new Vector2(1.55f, 1f);
        internal const float Room = 1.32f;
        const float StandingMiddle = 1.5f;

        internal static readonly GunSign
            Phaser = new GunSign("PHASER", "Whoever you hit hangs for 5 seconds.", "Try it on the dummy, next door in 01.", "Left click shoots.", "Trigger shoots."),
            Resizer = new GunSign("RESIZER", "Shoot a player to resize them.", "Each hit doubles or halves their size.", "Left click shoots. 4 swaps mode.", "Trigger shoots. B swaps, or left stick click."),
            Doorway = new GunSign("DOORWAY GUN", "Shoot two walls, floors or ceilings,", "then go in one and out of the other.", "Left click shoots. 4 swaps doorway.", "Trigger shoots. B swaps, or left stick click."),
            Frost = new GunSign("FROST GUN", "Lays ice and carries you along it,", "at 20 m/s. From AltPlay.", "Hold left click to ride. Let go to stop.", "Hold the trigger to ride. Let go to stop.");

        internal readonly string Name;
        readonly string does, further, onPC, inVR;

        GunSign(string name, string does, string further, string onPC, string inVR) =>
            (Name, this.does, this.further, this.onPC, this.inVR) = (name, does, further, onPC, inVR);

        // The heights of the amber lines on a sign whose middle is this high.
        internal static float[] Lines(float middle) => new[] { middle + 0.247f, middle - 0.058f };

        internal void Print(Transform sign, float middle)
        {
            ExperimentParts.Solid(sign, "Solid", new Vector3(0f, middle, BoardMeshes.HousingDepth / 2f), new Vector3(Size.x, Size.y, BoardMeshes.HousingDepth));
            var amber = ColorUtility.ToHtmlStringRGB(ExperimentParts.Amber);
            StandingBoards.Rows(sign, "Words", Room, BoardMeshes.WordsDepth,
                (middle + 0.295f, 1.25f, ColorUtility.ToHtmlStringRGB(ExperimentParts.OffWhite), Name),
                (middle + 0.135f, 0.74f, "FFFFFF", does), (middle + 0.04f, 0.74f, "FFFFFF", further),
                (middle - 0.18f, 0.6f, "FFFFFF", $"<color=#{amber}>PC</color><pos=12%>{onPC}"),
                (middle - 0.32f, 0.6f, "FFFFFF", $"<color=#{amber}>VR</color><pos=12%>{inVR}"));
        }

        // Takes the place of the one that stood there.
        internal void Stand(Transform root, Vector3 spot, float turn)
        {
            const string name = "Gun sign";
            var old = root.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var board = ExperimentParts.Child(root, name, spot, turn).transform;
            ExperimentParts.Part(board, "GunSignStand", BoardMeshes.Standing(Size, StandingMiddle, Room, Lines(StandingMiddle)), FacilityBuilder.MetalMaterial(), true);
            Print(board, StandingMiddle);
            FootShadows.Lay();
        }
    }
}
