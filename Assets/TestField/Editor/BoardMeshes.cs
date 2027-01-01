using UnityEngine;

namespace TestField.Building
{
    // Signs and free-standing boards in the consoles' style: an off-white housing round a dark face, on two steel posts where
    // it stands. Read from -Z.
    public static class BoardMeshes
    {
        public const float HousingDepth = 0.06f;
        const float Border = 0.035f, FaceLift = 0.006f, Bevel = 0.012f, PostThickness = 0.05f, FootHeight = 0.035f, PostShare = 0.36f;
        public static readonly Vector2 Foot = new Vector2(0.08f, 0.6f);
        const float LineHeight = 0.008f, LineLift = 0.003f;

        // Clear of the face, so the words never fight it for depth.
        public const float WordsDepth = -FaceLift - 0.003f;

        // The face's middle is `centre` above the floor, with an amber line at each of `lineHeights` above the floor.
        public static MeshDraft Standing(Vector2 size, float centre, float lineWidth, params float[] lineHeights)
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            var dark = ControlMeshes.Paint("steelDark");
            Housing(draft, Vector3.up * centre, size, HousingDepth);
            Posts(draft, size, centre);
            Face(draft, Vector3.up * centre, size - 2f * Border * Vector2.one, _ => dark);
            foreach (var height in lineHeights) Line(draft, new Vector2(0f, height), lineWidth);
            return draft;
        }

        // An amber line across a board's face.
        public static void Line(MeshDraft draft, Vector2 middle, float width)
        {
            const float joint = ControlMeshes.JointDepth;
            var amber = ControlMeshes.Paint("amber");
            draft.Box(new Vector3(middle.x, middle.y, -FaceLift + (joint - LineLift) / 2f), new Vector3(width, LineHeight, LineLift + joint), (_, __) => amber);
        }

        // Words on a painted button stand this far out, clear of its front.
        public const float ButtonWordsDepth = -FaceLift - ButtonLift - 0.003f;
        const float ButtonLift = 0.004f;

        // A button on a board's face, pressed through a click area of its own. A picture on it fills the front, and its left edge colours the sides.
        public static MeshDraft FaceButton(Vector2 middle, Vector2 size, float radius)
        {
            const float front = -FaceLift - ButtonLift, back = -FaceLift + ControlMeshes.JointDepth;
            const int perCorner = 14;
            var outline = new Vector3[4 * (perCorner + 1)];
            for (var index = 0; index < outline.Length; index++)
            {
                var corner = index / (perCorner + 1);
                var angle = (corner + index % (perCorner + 1) / (float)perCorner) * Mathf.PI / 2f;
                var side = new Vector2(corner == 0 || corner == 3 ? 1f : -1f, corner < 2 ? 1f : -1f);
                var spot = middle + Vector2.Scale(size / 2f - radius * Vector2.one, side) + radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                outline[index] = new Vector3(spot.x, spot.y, front);
            }
            var draft = new MeshDraft();
            draft.Fan(new Vector3(middle.x, middle.y, front), Vector3.back, outline, spot => ((Vector2)spot - middle) / size + Vector2.one / 2f);
            for (var index = 0; index < outline.Length; index++)
            {
                Vector3 one = outline[index], next = outline[(index + 1) % outline.Length], depth = Vector3.forward * (back - front);
                draft.Patch(new[] { one, next, next + depth, one + depth }, (one + next) / 2f - new Vector3(middle.x, middle.y, front), new Rect(0.01f, 0.5f, 0f, 0f));
            }
            return draft;
        }

        // The housing of a face of this size.
        public static Vector2 Around(Vector2 face) => face + 2f * Border * Vector2.one;

        // The housing's front lies at the draft's own z = 0, its depth behind it.
        public static void Housing(MeshDraft steel, Vector3 centre, Vector2 size, float depth)
        {
            var white = ControlMeshes.Paint("wallPanel");
            steel.ChamferedBox(centre + Vector3.forward * (depth / 2f), new Vector3(size.x, size.y, depth), Bevel, (_, __) => white);
        }

        // Stands proud of the housing's front; `uvOf` gets each side's normal, and the front looks along -Z.
        public static void Face(MeshDraft draft, Vector3 centre, Vector2 size, System.Func<Vector3, Rect> uvOf)
        {
            const float joint = ControlMeshes.JointDepth;
            draft.ChamferedBox(centre + Vector3.forward * ((joint - FaceLift) / 2f), new Vector3(size.x, size.y, FaceLift + joint), 0.003f, (normal, _) => uvOf(normal));
        }

        const float PostDepth = HousingDepth + PostThickness / 2f - ControlMeshes.JointDepth;

        // The middle of each foot under a board this wide.
        public static Vector3[] Feet(float width) => new[] { new Vector3(-width * PostShare, 0f, PostDepth), new Vector3(width * PostShare, 0f, PostDepth) };

        static void Posts(MeshDraft steel, Vector2 size, float centre)
        {
            var dark = ControlMeshes.Paint("steelDark");
            const float joint = ControlMeshes.JointDepth;
            var postTop = centre + size.y * 0.3f;
            foreach (var foot in Feet(size.x))
            {
                steel.ChamferedBox(foot + Vector3.up * ((postTop + FootHeight - joint) / 2f), new Vector3(PostThickness, postTop - FootHeight + joint, PostThickness), 0.005f, (_, __) => dark);
                steel.ChamferedBox(foot + Vector3.up * (FootHeight / 2f), new Vector3(Foot.x, FootHeight, Foot.y), 0.008f, (_, __) => dark);
            }
        }
    }
}
