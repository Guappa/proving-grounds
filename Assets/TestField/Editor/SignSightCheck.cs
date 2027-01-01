using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // Looks at every sign, board and logo as a standing player does and names what hangs, stands or runs in front of it.
    // Colliders miss most of it (lamp rails and ducts have none), so it looks at the drawn meshes.
    public static class SignSightCheck
    {
        const float Eyes = 1.6f, Inset = 0.04f, JustBefore = 0.03f, SmallestSign = 0.25f, SeenFrom = 0.02f;
        // Below this and more than an arm's length off, furniture and props between a player and a board are part of the room.
        const float OverHeads = 2.2f, CloseTo = 0.8f;
        const int Across = 9, Up = 5;
        // A post or a window's frame crosses any sign from somewhere; what is in front from this share of the spots hangs there.
        const float OftenBlocked = 0.3f;
        static readonly float[] Distances = { 2.5f, 4f, 6f, 9f, 13f, 18f };
        static readonly float[] Sideways = { -35f, -18f, 0f, 18f, 35f };

        struct Sign
        {
            public string Name;
            public Vector3 Middle, Out, Right, Up;
            public Vector2 Size;
        }

        [MenuItem("Tools/Test Field/Check Signs Are Clear")]
        static void Log() => Debug.Log(Report());

        public static string Report()
        {
            var signs = Signs().ToArray();
            var room = EditorSceneManager.NewPreviewScene();
            try
            {
                var names = Copy(room);
                Physics.SyncTransforms();
                var space = room.GetPhysicsScene();
                var faults = signs.Select(sign => Look(sign, space, names)).Where(line => line != null).OrderByDescending(line => line.Value.Often).ToArray();
                var blocked = faults.Where(line => line.Value.Often >= OftenBlocked).ToArray();
                return $"Sign check: {blocked.Length} of {signs.Length} signs, boards and logos have something in front of them, {faults.Length - blocked.Length} more only from a few spots."
                    + string.Concat(faults.Select(line => (line.Value.Often >= OftenBlocked ? "\n  BLOCKED " : "\n  from a few spots: ") + line.Value.Text));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(room);
            }
        }

        static (float Often, string Text)? Look(Sign sign, PhysicsScene space, Dictionary<Collider, string> names)
        {
            var blockers = new Dictionary<string, int>();
            var worst = 0f;
            int stoodIn = 0, blockedIn = 0;
            var worstFrom = Vector3.zero;
            foreach (var distance in Distances)
                foreach (var angle in Sideways)
                {
                    var flat = Vector3.ProjectOnPlane(Quaternion.AngleAxis(angle, Vector3.up) * sign.Out, Vector3.up).normalized;
                    var eye = sign.Middle + flat * distance;
                    if (!space.Raycast(new Vector3(eye.x, sign.Middle.y, eye.z), Vector3.down, out var floor, 12f)) continue;
                    eye.y = floor.point.y + Eyes;
                    if (!CanStand(space, sign, eye)) continue;
                    var hidden = 0;
                    var isElsewhere = false;
                    var here = new Dictionary<string, int>();
                    foreach (var spot in Spots(sign))
                    {
                        var way = spot - eye;
                        if (Vector3.Dot(-way.normalized, sign.Out) < SeenFrom) continue;
                        if (!space.Raycast(eye, way.normalized, out var hit, way.magnitude - JustBefore)) continue;
                        isElsewhere |= names[hit.collider].EndsWith("/Shell");
                        var toSign = Vector3.Dot(hit.point - sign.Middle, sign.Out);
                        if (hit.point.y - floor.point.y < OverHeads && toSign > CloseTo) continue;
                        hidden++;
                        here[names[hit.collider]] = here.TryGetValue(names[hit.collider], out var count) ? count + 1 : 1;
                    }
                    // A wall between: this spot is in another room.
                    if (isElsewhere) continue;
                    var share = hidden / (float)(Across * Up);
                    stoodIn++;
                    if (hidden > 0) blockedIn++;
                    foreach (var one in here) blockers[one.Key] = blockers.TryGetValue(one.Key, out var count) ? count + one.Value : one.Value;
                    if (share <= worst) continue;
                    worst = share;
                    worstFrom = eye;
                }
            if (worst <= 0f) return null;
            var by = string.Join(", ", blockers.OrderByDescending(one => one.Value).Take(3).Select(one => $"{one.Key} x{one.Value}"));
            return (blockedIn / (float)stoodIn, $"{sign.Name} at {sign.Middle:F2}, {sign.Size.x:0.0} x {sign.Size.y:0.0} m: up to {worst * 100f:0}% hidden, worst from {worstFrom:F1}; blocked from {blockedIn} of {stoodIn} spots, by {by}");
        }

        // In the same room, with the sign's own middle in sight or hidden only by something thin.
        static bool CanStand(PhysicsScene space, Sign sign, Vector3 eye)
        {
            var towards = sign.Middle - eye;
            if (Vector3.Dot(-towards, sign.Out) <= 0f) return false;
            return Spots(sign).Any(spot => !space.Raycast(eye, (spot - eye).normalized, (spot - eye).magnitude - JustBefore));
        }

        static IEnumerable<Vector3> Spots(Sign sign)
        {
            for (var column = 0; column < Across; column++)
                for (var row = 0; row < Up; row++)
                    yield return sign.Middle + sign.Right * ((column / (Across - 1f) - 0.5f) * (sign.Size.x - 2f * Inset)) + sign.Up * ((row / (Up - 1f) - 0.5f) * (sign.Size.y - 2f * Inset));
        }

        static Dictionary<Collider, string> Copy(Scene room)
        {
            var names = new Dictionary<Collider, string>();
            foreach (var piece in FightingFaceCheck.Drawn())
            {
                var copy = new GameObject(piece.name);
                SceneManager.MoveGameObjectToScene(copy, room);
                copy.transform.SetPositionAndRotation(piece.transform.position, piece.transform.rotation);
                copy.transform.localScale = piece.transform.lossyScale;
                var solid = copy.AddComponent<MeshCollider>();
                solid.sharedMesh = piece.GetComponent<MeshFilter>().sharedMesh;
                names[solid] = piece.transform.parent == null ? piece.name : $"{piece.transform.parent.name}/{piece.name}";
            }
            return names;
        }

        static IEnumerable<Sign> Signs()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var print in root.GetComponentsInChildren<MeshRenderer>().Where(piece => piece.name == "Signs"))
                    foreach (var sign in Prints(print).Where(sign => sign.Middle.y > 0f)) yield return sign;
                foreach (var words in root.GetComponentsInChildren<TextMeshPro>().Where(text => text.enabled && text.text.Length > 0))
                {
                    words.ForceMeshUpdate();
                    var bounds = words.textBounds;
                    var turn = words.transform;
                    if (Mathf.Abs(turn.forward.y) > 0.7f || bounds.size.x * turn.lossyScale.x < SmallestSign || bounds.size.x > 50f) continue;
                    yield return new Sign
                    {
                        Name = $"{(turn.parent != null ? turn.parent.name : root.name)}/{words.name}", Middle = turn.TransformPoint(bounds.center), Out = -turn.forward, Right = turn.right, Up = turn.up,
                        Size = new Vector2(bounds.size.x * turn.lossyScale.x, bounds.size.y * turn.lossyScale.y),
                    };
                }
                foreach (var mark in root.GetComponentsInChildren<MeshRenderer>().Where(piece => piece.name == "MarkArrivalHall" || piece.name == "MarkNorthWall" || piece.name == "MarkOverScreen"))
                {
                    var bounds = mark.bounds;
                    var alongX = bounds.size.x > bounds.size.z;
                    var way = alongX ? Vector3.forward : Vector3.right;
                    // On whichever side of its wall the open room lies.
                    if (mark.name == "MarkOverScreen") way = -way;
                    var reach = alongX ? bounds.extents.z : bounds.extents.x;
                    var wide = alongX ? bounds.size.x : bounds.size.z;
                    // Without the rods a hanging one is held by.
                    var tall = Mathf.Min(bounds.size.y, wide);
                    yield return new Sign { Name = mark.name, Middle = new Vector3(bounds.center.x, bounds.min.y + tall / 2f, bounds.center.z) + way * (reach + JustBefore), Out = way, Right = Vector3.Cross(Vector3.up, way), Up = Vector3.up, Size = new Vector2(wide, tall) };
                }
            }
        }

        // The upright faces of a hall's printed signs, each found from two triangles that make one rectangle.
        static IEnumerable<Sign> Prints(MeshRenderer print)
        {
            var mesh = print.GetComponent<MeshFilter>().sharedMesh;
            var corners = mesh.vertices.Select(print.transform.TransformPoint).ToArray();
            var faces = mesh.triangles;
            for (var index = 0; index + 5 < faces.Length; index += 3)
            {
                Vector3 a = corners[faces[index]], b = corners[faces[index + 1]], c = corners[faces[index + 2]];
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.magnitude < SmallestSign || Mathf.Abs(normal.normalized.y) > 0.3f) continue;
                var bounds = new Bounds(a, Vector3.zero);
                bounds.Encapsulate(b);
                bounds.Encapsulate(c);
                normal.Normalize();
                var right = Vector3.Cross(Vector3.up, normal).normalized;
                var wide = Mathf.Abs(Vector3.Dot(bounds.size, new Vector3(Mathf.Abs(right.x), 0f, Mathf.Abs(right.z))));
                yield return new Sign { Name = $"{print.transform.root.name}/sign", Middle = bounds.center, Out = normal, Right = right, Up = Vector3.up, Size = new Vector2(wide, bounds.size.y) };
                index += 3;
            }
        }
    }
}
