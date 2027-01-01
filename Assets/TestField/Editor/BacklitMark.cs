using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // The triangle on the building's north wall: a dark sign standing off the wall on brackets, with a strip of light behind it.
    static class BacklitMark
    {
        const float Height = 4.6f, Middle = 7f, Depth = 0.12f, Gap = 0.3f;
        // The strokes' middle lines in the logo's own size, 1 tall with its middle at zero.
        static readonly Vector2 Apex = new Vector2(0f, 0.474f), LegFoot = new Vector2(0.522f, -0.446f), BarEnd = new Vector2(0.29f, -0.4745f);
        internal static readonly (Vector2 From, Vector2 To)[] Strokes = { (Apex, new Vector2(-LegFoot.x, LegFoot.y)), (Apex, LegFoot), (new Vector2(-BarEnd.x, BarEnd.y), BarEnd) };
        static readonly float[] LegBrackets = { 0.1f, 0.5f, 0.92f }, BarBrackets = { 0.15f, 0.85f };

        const float TubeRadius = 0.022f, CollarRadius = 0.036f, CollarDepth = 0.03f, PlateSize = 0.17f, PlateDepth = 0.014f, BoltRadius = 0.011f, BoltDepth = 0.01f, BoltFromEdge = 0.028f;
        // The sign shades the wall from the blue sky, so a lamp only as strong as what it hides reads as a dim yellow stain.
        const float StripWidth = 0.09f, StripDepth = 0.018f, LightFromStrip = 0.03f, LightSpacing = 0.2f, LightStrength = 0.06f, LightReach = 5f;
        internal static readonly Color LampWhite = Color.white;

        // The building's own panels round the sign, a hair before the wall so that their light can be finer than the wall's.
        const float PanelsHalf = 5f, PanelsProud = 0.02f, PanelsDetail = 2f;

        internal static void Build(Transform root)
        {
            var wall = new Vector3(0f, 0f, FacilityLayout.BuildingNorth + PanelsProud);
            var sign = wall + Vector3.up * Middle;
            var facing = Quaternion.Euler(0f, 180f, 0f);
            ExperimentParts.Part(root, "MarkNorthPanels", Panels(), FacilityBuilder.SceneryMaterial(FacilityAtlas.Facility), true).transform.position = wall;
            ExperimentParts.Part(root, "MarkNorthWall", Sign(), FacilityBuilder.MetalMaterial(), true).transform.SetPositionAndRotation(sign, facing);
            var strip = ExperimentParts.Part(root, "MarkNorthStrip", Strip(), FacilityBuilder.UnlitMaterial("MarkGlow", LampWhite, 0), false);
            strip.transform.SetPositionAndRotation(sign, facing);
            root.Find("MarkNorthPanels").GetComponent<MeshRenderer>().scaleInLightmap = PanelsDetail;
            PlaceLights(root, sign, facing);
        }

        static MeshDraft Panels()
        {
            var draft = new MeshDraft();
            var atlas = FacilityAtlas.Load(FacilityAtlas.Facility);
            const float foot = ShellParts.PaintedWallHeight, top = FacilityLayout.BuildingHeight;
            for (var left = -PanelsHalf; left < PanelsHalf; left += ShellParts.Tile)
                for (var row = foot; row < top; row += ShellParts.UpperRow)
                    ShellParts.UpperPanel(draft, atlas, new Vector3(left + ShellParts.Tile / 2f, row, 0f), Vector3.forward, ShellParts.Tile);
            var edge = atlas.Part("wallPlain", 0.4f, 0.7f, 0.6f, 0.72f);
            foreach (var side in new[] { -1f, 1f })
                draft.Face(new Vector3(side * PanelsHalf, (foot + top) / 2f, -PanelsProud / 2f), Vector3.right * side, Vector3.up, PanelsProud, top - foot, edge);
            draft.Face(new Vector3(0f, foot, -PanelsProud / 2f), Vector3.down, Vector3.forward, 2f * PanelsHalf, PanelsProud, edge);
            draft.Face(new Vector3(0f, top, -PanelsProud / 2f), Vector3.up, Vector3.forward, 2f * PanelsHalf, PanelsProud, edge);
            return draft;
        }

        static Vector3 At(Vector2 point, float z) => new Vector3(point.x * Height, point.y * Height, z);

        static MeshDraft Sign()
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            var dark = ControlMeshes.Paint(BrandMarks.Slate);
            BrandMarks.Shape(draft, Matrix4x4.Translate(Vector3.back * Gap), Height, Depth, dark);
            var back = Enumerable.Repeat(dark.center, 3).ToArray();
            var triangles = BrandOutline.Read().Triangles;
            for (var index = 0; index < triangles.Count; index += 3) draft.Patch(triangles.GetRange(index, 3).Select(point => At(point, -Gap)).ToArray(), Vector3.forward, back);
            foreach (var spot in BracketSpots()) Bracket(draft, spot, dark);
            return draft;
        }

        static Vector2[] BracketSpots() => Strokes.SelectMany(stroke => (stroke.From == Apex ? LegBrackets : BarBrackets).Select(along => Vector2.Lerp(stroke.From, stroke.To, along))).ToArray();

        // A bolted plate on the wall, a tube out to the sign and a collar where they meet.
        static void Bracket(MeshDraft draft, Vector2 spot, Rect paint)
        {
            draft.ChamferedBox(At(spot, -PlateDepth / 2f), new Vector3(PlateSize, PlateSize, PlateDepth), 0.003f, (_, __) => paint);
            draft.Tube(At(spot, -PlateDepth + ControlMeshes.JointDepth), At(spot, -Gap - ControlMeshes.JointDepth), TubeRadius, 16, paint);
            Knob(draft, At(spot, -Gap), Vector3.forward, CollarRadius, CollarDepth, paint);
            Knob(draft, At(spot, -PlateDepth), Vector3.back, CollarRadius, CollarDepth, paint);
            var corner = PlateSize / 2f - BoltFromEdge;
            foreach (var across in new[] { -corner, corner })
                foreach (var up in new[] { -corner, corner })
                    Knob(draft, At(spot, -PlateDepth) + new Vector3(across, up, 0f), Vector3.back, BoltRadius, BoltDepth, paint);
        }

        static void Knob(MeshDraft draft, Vector3 foot, Vector3 along, float radius, float depth, Rect paint)
        {
            const int sides = 16;
            var end = foot + along * depth;
            draft.Tube(foot - along * ControlMeshes.JointDepth, end, radius, sides, paint);
            var rim = Enumerable.Range(0, sides).Select(index => end + Quaternion.AngleAxis(index * 360f / sides, along) * Vector3.up * radius).ToArray();
            draft.Fan(end, along, rim, _ => paint.center);
        }

        // Rows of lamps on the sign's back, seen from below and from the side.
        static MeshDraft Strip()
        {
            var draft = new MeshDraft();
            foreach (var (from, to) in Strokes)
            {
                var run = (to - from) * Height;
                draft.Placement = Matrix4x4.TRS(At((from + to) / 2f, -Gap + StripDepth / 2f - ControlMeshes.JointDepth), Quaternion.FromToRotation(Vector3.right, run), Vector3.one);
                draft.Box(Vector3.zero, new Vector3(run.magnitude, StripWidth, StripDepth), (_, __) => new Rect(0f, 0f, 1f, 1f));
            }
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        static void PlaceLights(Transform root, Vector3 sign, Quaternion facing)
        {
            var holder = ExperimentParts.Child(root, "MarkNorthLights", sign).transform;
            holder.rotation = facing;
            foreach (var (from, to) in Strokes)
            {
                var count = Mathf.CeilToInt((to - from).magnitude * Height / LightSpacing);
                for (var index = 0; index < count; index++)
                {
                    var spot = At(Vector2.Lerp(from, to, (index + 0.5f) / count), -Gap + StripDepth + LightFromStrip);
                    BakeryLights.MatchGlow(FacilityBuilder.BakedLight(holder, $"Glow {holder.childCount + 1}", spot, LampWhite, LightStrength, LightReach));
                }
            }
        }
    }
}
