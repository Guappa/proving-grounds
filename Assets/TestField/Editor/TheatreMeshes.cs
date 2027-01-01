using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // The lecture theatre's furniture: curved desks, seats, the lectern, the speaker's screen and the question stands, all in the room's own wood and cloth.
    static class TheatreMeshes
    {
        public const float CushionTop = 0.45f, SeatWidth = 0.5f, SeatDepth = 0.42f, BackLean = 8f;
        // Where a seat stands ahead of its row's radius, so the way past behind it stays wide.
        public const float SeatAhead = 0.08f;
        public const float DeskHeight = 0.75f, DeskThick = 0.04f, DeskFront = -0.74f, DeskBack = -0.34f, PanelFront = -0.71f, PanelThick = 0.04f, DeskClear = 0.66f;
        public static readonly Vector2 SpeakerScreen = new Vector2(2f, 1.125f);
        // The speaker's screen lies on this wedge's sloping side: depth toward the speaker and height.
        static readonly Vector2 SlopeHead = new Vector2(-0.45f, 0.82f), SlopeFoot = new Vector2(0.47f, 0.05f);

        static Rect Paint(HallTrim strips, string strip) => strips.Along(strip, 0.1f, 0.4f, 0.2f, 0.8f);

        // A row's three desks and its seats, in the hall's frame.
        public static MeshDraft Row(int row, float[] seats)
        {
            var strips = TheatreShell.Strips();
            var draft = new MeshDraft();
            float radius = MeetingHall.RowRadius(row), level = MeetingHall.LevelOf(row), top = level + DeskHeight;
            foreach (var desk in Desks(row))
            {
                ArcMeshes.Bent(draft, new Vector2(radius + DeskFront, radius + DeskBack), new Vector2(top - DeskThick, top), desk, (from, to) => strips.Along("oak", from, to, 0.05f, 0.95f));
                ArcMeshes.Bent(draft, new Vector2(radius + PanelFront, radius + PanelFront + PanelThick), new Vector2(level, top - DeskThick), desk, (from, to) => strips.Along("oakPanel", from, to));
                foreach (var (end, inward) in new[] { (desk.x, 1f), (desk.y, -1f) })
                {
                    var thick = PanelThick / radius * Mathf.Rad2Deg * inward;
                    ArcMeshes.Bent(draft, new Vector2(radius + PanelFront + PanelThick, radius + DeskBack - 0.03f), new Vector2(level, top - DeskThick), new Vector2(Mathf.Min(end, end + thick), Mathf.Max(end, end + thick)),
                        (_, __) => strips.Along("oakPanel", 0.05f, 0.45f));
                }
            }
            foreach (var angle in seats) Seat(draft, strips, SeatPlace(row, angle));
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        public static Vector2[] Desks(int row) => MeetingHall.Blocks(MeetingHall.RowRadius(row) + DeskFront, DeskClear, MeetingHall.RowsEnd);

        public static Matrix4x4 SeatPlace(int row, float angle) =>
            Matrix4x4.TRS(MeetingHall.Spot(angle, MeetingHall.RowRadius(row) - SeatAhead, MeetingHall.LevelOf(row)), Quaternion.Euler(0f, -angle, 0f), Vector3.one);

        static void Seat(MeshDraft draft, HallTrim strips, Matrix4x4 place)
        {
            Rect cloth = Paint(strips, "sage"), dark = Paint(strips, "black"), oak = Paint(strips, "oak");
            const float cushion = 0.09f, back = 0.06f, backHeight = 0.44f, foot = 0.015f, bite = 0.01f;
            draft.Placement = place;
            draft.ChamferedBox(new Vector3(0f, foot / 2f, 0f), new Vector3(0.3f, foot, 0.3f), 0.005f, (_, __) => dark);
            draft.Box(new Vector3(0f, (foot + CushionTop - cushion + bite) / 2f, 0f), new Vector3(0.08f, CushionTop - cushion + bite - foot, 0.08f), (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, CushionTop - cushion / 2f, 0f), new Vector3(SeatWidth, cushion, SeatDepth), 0.02f, (_, __) => cloth);
            draft.Placement = place * Matrix4x4.TRS(new Vector3(0f, CushionTop - cushion / 2f, -SeatDepth / 2f + 0.03f), Quaternion.Euler(-BackLean, 0f, 0f), Vector3.one);
            foreach (var side in new[] { -1f, 1f }) draft.Box(new Vector3(side * 0.17f, 0.07f, -0.035f), new Vector3(0.03f, 0.2f, 0.02f), (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, 0.08f + backHeight / 2f, 0f), new Vector3(SeatWidth - 0.02f, backHeight, back), 0.02f, (_, __) => cloth);
            draft.ChamferedBox(new Vector3(0f, 0.08f + backHeight / 2f, -back / 2f - 0.006f), new Vector3(SeatWidth, backHeight + 0.02f, 0.016f), 0.004f, (_, __) => oak);
        }

        // Oak with a dark top sloping toward the speaker, who stands at +Z.
        const float LecternHeight = 1.02f, LecternTopThick = 0.03f;
        public static readonly Pose LecternTop = new Pose(new Vector3(0f, LecternHeight + 0.04f, 0.02f), Quaternion.Euler(12f, 0f, 0f));
        // The plate on it, for two rows of a button and its words: how far up the slope, and where its face lies.
        const float SwitchThick = 0.012f, SwitchBite = 0.002f;
        static readonly Vector2 SwitchSize = new Vector2(0.64f, 0.25f);
        public static readonly float[] SwitchRows = { -0.176f, -0.054f };
        const float SwitchAlong = -0.115f;
        public const float SwitchTop = LecternTopThick / 2f - SwitchBite + SwitchThick;

        public static MeshDraft SwitchPlate(float buttonAcross)
        {
            var strips = TheatreShell.Strips();
            var draft = new MeshDraft();
            draft.ChamferedBox(new Vector3(0f, SwitchTop - SwitchThick / 2f, SwitchAlong), new Vector3(SwitchSize.x, SwitchThick, SwitchSize.y), 0.003f, (_, __) => Paint(strips, "black"));
            foreach (var row in SwitchRows)
            {
                draft.Placement = Matrix4x4.Translate(new Vector3(buttonAcross, SwitchTop, row));
                draft.Turned(new[] { new Vector2(0.054f, -0.001f), new Vector2(0.054f, 0.004f), new Vector2(0.052f, 0.006f), new Vector2(0.0465f, 0.006f), new Vector2(0.0465f, -0.001f) }, 32, Paint(strips, "oak"));
            }
            return draft;
        }

        // Its foot reaches down through its travel, so no gap shows while it is pressed.
        public static MeshDraft SwitchCap()
        {
            const float radius = 0.045f, top = 0.018f, lip = 0.004f;
            var cloth = Paint(TheatreShell.Strips(), "sage");
            var draft = new MeshDraft();
            draft.Turned(new[] { new Vector2(radius, -ControlMeshes.CapTravel), new Vector2(radius, top - lip), new Vector2(radius - lip * 0.3f, top - lip * 0.3f), new Vector2(radius - lip, top) }, 32, cloth, wallsLean: ControlMeshes.CapLean);
            draft.Fan(Vector3.up * top, Vector3.up, Enumerable.Range(0, 32).Select(index => Quaternion.Euler(0f, index * 11.25f, 0f) * new Vector3(0f, top, lip - radius)).ToArray(), _ => cloth.center);
            return draft;
        }

        public static MeshDraft Lectern()
        {
            var strips = TheatreShell.Strips();
            var draft = new MeshDraft();
            const float width = 0.62f, depth = 0.42f, height = LecternHeight, plinth = 0.05f;
            draft.Box(new Vector3(0f, plinth / 2f, 0f), new Vector3(width - 0.05f, plinth, depth - 0.05f), (_, __) => Paint(strips, "black"));
            draft.ChamferedBox(new Vector3(0f, (plinth + height) / 2f, 0f), new Vector3(width, height - plinth, depth), 0.008f, (normal, size) => strips.Along("oakPanel", 0.1f, 0.1f + size.x));
            draft.Placement = Matrix4x4.TRS(LecternTop.position, LecternTop.rotation, Vector3.one);
            draft.ChamferedBox(Vector3.zero, new Vector3(0.74f, LecternTopThick, 0.54f), 0.006f, (_, size) => strips.Along("walnut", 0f, size.x, 0.1f, 0.9f));
            draft.Box(new Vector3(0f, 0.024f, 0.245f), new Vector3(0.7f, 0.018f, 0.016f), (_, __) => Paint(strips, "black"));
            // Fills the gap the sloping top leaves over the upright body.
            draft.Placement = Matrix4x4.identity;
            const float reach = (depth - 0.12f) / 2f, foot = height - 0.03f, bite = 0.004f;
            float Under(float along) => (LecternTop.position + LecternTop.rotation * new Vector3(0f, bite - LecternTopThick / 2f, along - LecternTop.position.z)).y;
            draft.Folded(new[] { new Vector2(-reach - 0.02f, foot), new Vector2(-reach - 0.02f, Under(-reach - 0.02f)), new Vector2(reach - 0.02f, Under(reach - 0.02f)), new Vector2(reach - 0.02f, foot) }, width - 0.06f, 0.001f, Paint(strips, "black"));
            return draft;
        }

        // A low dark wedge on the floor, closed all round.
        public static MeshDraft SpeakerWedge()
        {
            var draft = new MeshDraft();
            draft.Folded(new[] { new Vector2(-0.5f, 0f), new Vector2(-0.5f, 0.79f), SlopeHead, SlopeFoot, new Vector2(0.47f, 0f) }, SpeakerScreen.x + 0.12f, 0.008f, Paint(TheatreShell.Strips(), "black"));
            return draft;
        }

        // Where the picture lies on the wedge, seen from the speaker's side.
        public static Pose OnWedge(float lift)
        {
            Vector2 rise = (SlopeHead - SlopeFoot).normalized, middle = (SlopeHead + SlopeFoot) / 2f, outward = new Vector2(rise.y, -rise.x);
            return new Pose(new Vector3(0f, middle.y + outward.y * lift, middle.x + outward.x * lift), Quaternion.LookRotation(-new Vector3(0f, outward.y, outward.x), new Vector3(0f, rise.y, rise.x)));
        }

        // A woven mat with round corners and a soft edge, its picture mirrored from one painted quarter (tools/theatre_textures.py).
        public static MeshDraft QuestionMat(float size)
        {
            const int turns = 6;
            const float corner = 0.09f;
            // How far in from the outline each step of the edge lies, and its height.
            var edge = new[] { new Vector2(0f, 0f), new Vector2(0f, 0.006f), new Vector2(0.003f, 0.0105f), new Vector2(0.009f, 0.012f) };
            var half = size / 2f;
            var draft = new MeshDraft();
            foreach (var (right, ahead) in new[] { (1f, 1f), (1f, -1f), (-1f, 1f), (-1f, -1f) })
            {
                Vector3 At(int turn, Vector2 step)
                {
                    var angle = turn * Mathf.PI / 2f / turns;
                    var reach = corner - step.x;
                    return new Vector3(right * (half - corner + reach * Mathf.Cos(angle)), step.y, ahead * (half - corner + reach * Mathf.Sin(angle)));
                }
                var top = edge[edge.Length - 1];
                var outline = new List<Vector3> { new Vector3(right * (half - top.x), top.y, 0f) };
                for (var turn = 0; turn <= turns; turn++) outline.Add(At(turn, top));
                outline.Add(new Vector3(0f, top.y, ahead * (half - top.x)));
                outline.Add(new Vector3(0f, top.y, 0f));
                if (right * ahead > 0f) outline.Reverse();
                draft.Fan(new Vector3(right * half / 2f, top.y, ahead * half / 2f), Vector3.up, outline.ToArray(), Woven);
                for (var step = 0; step + 1 < edge.Length; step++)
                {
                    Vector2 low = edge[step], high = edge[step + 1];
                    void Strip(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => draft.Patch(new[] { a, b, c, d }, new Vector3(a.x, half, a.z), Array.ConvertAll(new[] { a, b, c, d }, Woven));
                    Strip(new Vector3(right * (half - low.x), low.y, 0f), new Vector3(right * (half - high.x), high.y, 0f), At(0, high), At(0, low));
                    for (var turn = 0; turn < turns; turn++) Strip(At(turn, low), At(turn, high), At(turn + 1, high), At(turn + 1, low));
                    Strip(At(turns, low), At(turns, high), new Vector3(0f, high.y, ahead * (half - high.x)), new Vector3(0f, low.y, ahead * (half - low.x)));
                }
            }
            return draft;

            Vector2 Woven(Vector3 point) => new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.z)) / half;
        }

        // The big screen's buttons lie on its slope and the playlist opens over its back; who uses it stands at -Z.
        public static readonly Vector3 ControlDeskSize = new Vector3(1.7f, 1.16f, 0.5f);

        public static MeshDraft ControlDesk()
        {
            const float plinth = 0.05f, waist = 0.76f, lip = 0.04f, ledge = 0.14f;
            var strips = TheatreShell.Strips();
            var draft = new MeshDraft();
            var size = ControlDeskSize;
            draft.Box(new Vector3(0f, plinth / 2f, 0f), new Vector3(size.x - 0.06f, plinth, size.z - 0.06f), (_, __) => Paint(strips, "black"));
            draft.ChamferedBox(new Vector3(0f, (plinth + waist) / 2f, 0f), new Vector3(size.x - 0.02f, waist - plinth, size.z - 0.02f), 0.006f, (_, face) => strips.Along("oakPanel", 0.1f, 0.1f + face.x));
            var back = size.z / 2f;
            draft.Folded(new[] { new Vector2(-back, waist), new Vector2(-back, waist + lip), new Vector2(back - ledge, size.y), new Vector2(back, size.y), new Vector2(back, waist) }, size.x, 0.006f, strips.Along("walnutPanel", 0.1f, 0.1f + size.x, 0.2f, 0.7f));
            return draft;
        }

        public const float PlateThick = 0.03f;

        // A walnut plate for words on a wall, its back at z 0 and its face toward -Z.
        public static MeshDraft Plate(Vector2 size)
        {
            var strips = TheatreShell.Strips();
            var draft = new MeshDraft();
            draft.ChamferedBox(Vector3.back * (PlateThick / 2f), new Vector3(size.x, size.y, PlateThick), 0.006f, (_, face) => strips.Along("walnut", 0f, face.x, 0.1f, 0.9f));
            return draft;
        }

        // An oak plate on a dark foot; its words go on `StandFace`.
        public static readonly Vector2 StandFace = new Vector2(0.62f, 0.34f);
        public const float StandMiddle = 1.05f, StandThick = 0.03f;

        public static MeshDraft QuestionStand()
        {
            var strips = TheatreShell.Strips();
            var draft = new MeshDraft();
            draft.ChamferedBox(Vector3.up * 0.01f, new Vector3(0.36f, 0.02f, 0.36f), 0.006f, (_, __) => Paint(strips, "black"));
            draft.Box(new Vector3(0f, StandMiddle / 2f, StandThick + 0.02f), new Vector3(0.05f, StandMiddle, 0.04f), (_, __) => Paint(strips, "black"));
            draft.ChamferedBox(new Vector3(0f, StandMiddle, StandThick / 2f), new Vector3(StandFace.x, StandFace.y, StandThick), 0.006f, (_, face) => strips.Along("walnut", 0f, face.x, 0.1f, 0.9f));
            return draft;
        }
    }
}
