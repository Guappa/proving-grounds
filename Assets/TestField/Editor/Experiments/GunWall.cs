using TMPro;
using UnityEditor;
using UnityEngine;
using ColorUtility = UnityEngine.ColorUtility;

namespace TestField.Building
{
    // One wall of the arrival hall for the guns that belong to no area, each on a stand under its sign (docs/gun-wall.md).
    static class GunWall
    {
        internal const string RootName = "GunWall";
        internal const float Middle = -3f, HeaderMiddle = 3f;
        const float StandX = -10.85f, Apart = 1.7f;
        internal static readonly Vector3 PhaserSpot = new Vector3(StandX, 0f, Middle - Apart / 2f), ResizerSpot = new Vector3(StandX, 0f, Middle + Apart / 2f);
        // Barrels point along the wall, so whoever walks up sees each gun from its side.
        internal const float Turn = 0f;

        const float SignMiddle = 2.02f, HungHeight = 5f, HungZ = 1f, ColumnDepth = 0.28f;
        internal static readonly Vector2 HeaderSize = new Vector2(Apart + GunSign.Size.x, 0.62f);
        static readonly Vector2 HungSize = new Vector2(1.5f, 0.75f);
        const float Border = 0.035f;

        static readonly (GunSign Sign, Vector3 Spot)[] Guns = { (GunSign.Phaser, PhaserSpot), (GunSign.Resizer, ResizerSpot) };

        [MenuItem("Tools/Test Field/Experiments/Build Gun Wall")]
        static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            foreach (var (sign, spot) in Guns) GunDock.Stand(root, sign.Name + " stand", spot, Turn);
            var wall = ExperimentParts.Child(root, "Wall", new Vector3(FacilityLayout.HallWest + BoardMeshes.HousingDepth - ControlMeshes.JointDepth, 0f, Middle), ExperimentParts.FacingWestAreaEntrance).transform;
            ExperimentParts.Part(wall, "GunWallSigns", Boards(), FacilityBuilder.MetalMaterial(), true);
            Header(wall);
            foreach (var (sign, spot) in Guns) sign.Print(ExperimentParts.Child(wall, sign.Name, Vector3.right * (spot.z - Middle)).transform, SignMiddle);
            Hung(root);
            GunWallLamps.Add(root);
            PhaserRange.PutOnStand();
        });

        static MeshDraft Boards()
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            Board(draft, new Vector3(0f, HeaderMiddle, 0f), HeaderSize);
            foreach (var (_, spot) in Guns)
            {
                Board(draft, new Vector3(spot.z - Middle, SignMiddle, 0f), GunSign.Size);
                foreach (var height in GunSign.Lines(SignMiddle)) BoardMeshes.Line(draft, new Vector2(spot.z - Middle, height), GunSign.Room);
            }
            return draft;
        }

        static void Board(MeshDraft draft, Vector3 centre, Vector2 size)
        {
            var dark = ControlMeshes.Paint("steelDark");
            BoardMeshes.Housing(draft, centre, size, BoardMeshes.HousingDepth);
            BoardMeshes.Face(draft, centre, size - 2f * Border * Vector2.one, _ => dark);
        }

        static void Header(Transform wall)
        {
            const float title = 1f, gap = 0.1f, margin = 0.12f;
            var room = HeaderSize.x - 2f * margin;
            var rest = room - title - gap;
            ExperimentParts.Solid(wall, "Header solid", new Vector3(0f, HeaderMiddle, BoardMeshes.HousingDepth / 2f), new Vector3(HeaderSize.x, HeaderSize.y, BoardMeshes.HousingDepth));
            ExperimentParts.Words(wall, "Header", "GUNS", 3.6f, ExperimentParts.Amber, new Vector3((title - room) / 2f, HeaderMiddle, BoardMeshes.WordsDepth), new Vector2(title, 0.4f), TextAlignmentOptions.Left);
            var lines = ExperimentParts.Child(wall, "Header lines", Vector3.right * ((room - rest) / 2f)).transform;
            StandingBoards.Rows(lines, "Words", rest, BoardMeshes.WordsDepth,
                (3.11f, 1.2f, "FFFFFF", "Take them anywhere in the world."), (2.96f, 1.2f, "FFFFFF", "Pick up: E on PC, grip in VR."),
                (2.81f, 1.2f, ColorUtility.ToHtmlStringRGB(ExperimentParts.OffWhite), "Dropped guns come back."));
        }

        // The boards ahead of the spawn hide the wall from there, so this one hangs over them, read from both sides, tight on the column's front.
        static void Hung(Transform root)
        {
            var hung = ExperimentParts.Child(root, "Hung sign", new Vector3(FacilityLayout.HallWest + ColumnDepth - ControlMeshes.JointDepth + HungSize.x / 2f, HungHeight, HungZ - BoardMeshes.HousingDepth / 2f)).transform;
            var dark = ControlMeshes.Paint("steelDark");
            var draft = new MeshDraft();
            draft.StartMetal();
            BoardMeshes.Housing(draft, Vector3.zero, HungSize, BoardMeshes.HousingDepth);
            foreach (var (name, side) in new[] { ("From the south", Matrix4x4.identity), ("From the north", Matrix4x4.TRS(Vector3.forward * BoardMeshes.HousingDepth, Quaternion.Euler(0f, 180f, 0f), Vector3.one)) })
            {
                draft.Placement = side;
                BoardMeshes.Face(draft, Vector3.zero, HungSize - 2f * Border * Vector2.one, _ => dark);
                ExperimentParts.Words(hung, name, "GUNS", 3.6f, ExperimentParts.Amber, side.MultiplyPoint3x4(Vector3.forward * BoardMeshes.WordsDepth), HungSize, TextAlignmentOptions.Center)
                    .transform.localRotation = side.rotation;
            }
            ExperimentParts.Part(hung, "GunWallHungSign", draft, FacilityBuilder.MetalMaterial(), true);
        }
    }
}
