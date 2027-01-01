using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // The Altspace triangle on the building and the vehicles: white on dark, dark slate on white, never with a name beside it.
    public static class BrandMarks
    {
        const string RootName = "BrandMarks", White = "wallPanel";
        internal const string Slate = "steelDark";
        const float HangingZ = -7f, HangingFoot = 4.8f, HangingSize = 3f, HangingDepth = 0.12f, HangingMark = 2.3f;
        const float OverScreenSize = 0.75f, OverScreenDepth = 0.03f, OverScreenMiddle = 7.2f;
        // Clear of the body's own shell, thin enough to read as paint.
        const float PaintLift = 0.0015f, LongestPaintEdge = 0.012f;

        [MenuItem("Tools/Test Field/Build Brand Marks")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            BacklitMark.Build(root);
            Hanging(root);
            OverScreen(root);
            OnVehicle("TestBoat/Boat/Look");
            foreach (var cart in HillCart.Names) OnVehicle($"CartTrial/{cart}/Look");
        });

        // Small on the walnut between the lecture theatre's screen and its ceiling. It shines by itself; the theatre's baked lights carry its glow onto the wood.
        internal static void OverScreen(Transform root)
        {
            var draft = new MeshDraft();
            Shape(draft, Matrix4x4.identity, OverScreenSize, OverScreenDepth, new Rect(0f, 0f, 1f, 1f));
            var hall = MeetingHall.Hall;
            ExperimentParts.Part(root, "MarkOverScreen", draft, FacilityBuilder.UnlitMaterial("MarkGlow", BacklitMark.LampWhite, 0), false).transform.SetPositionAndRotation(hall.Origin + hall.Turn * new Vector3(0f, OverScreenMiddle, hall.depth), hall.Turn);
        }

        // Along its strokes, `outFrom` its face, in the hall's own space.
        internal static IEnumerable<Vector3> GlowOverScreen(float spacing, float outFrom) => BacklitMark.Strokes.SelectMany(stroke =>
        {
            var count = Mathf.CeilToInt((stroke.To - stroke.From).magnitude * OverScreenSize / spacing);
            return Enumerable.Range(0, count).Select(index => Vector2.Lerp(stroke.From, stroke.To, (index + 0.5f) / count) * OverScreenSize)
                .Select(point => new Vector3(point.x, OverScreenMiddle + point.y, MeetingHall.Hall.depth - OverScreenDepth - outFrom));
        });

        static void Hanging(Transform root)
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            Rect dark = ControlMeshes.Paint(Slate);
            draft.ChamferedBox(Vector3.zero, new Vector3(HangingSize, HangingSize, HangingDepth), 0.015f, (_, __) => dark);
            foreach (var side in new[] { -1f, 1f })
            {
                var rodFoot = HangingSize / 2f - ControlMeshes.JointDepth;
                var rod = HallParts.TrussFootIn(FacilityLayout.HallHeight) + 0.03f - HangingFoot - HangingSize / 2f - rodFoot;
                draft.Box(new Vector3(side * 1.1f, rodFoot + rod / 2f, 0f), new Vector3(0.05f, rod, 0.05f), (_, __) => dark);
                Shape(draft, Matrix4x4.TRS(Vector3.forward * side * HangingDepth / 2f, Quaternion.Euler(0f, side < 0f ? 0f : 180f, 0f), Vector3.one), HangingMark, 0.02f, ControlMeshes.Paint(White));
            }
            ExperimentParts.Part(root, "MarkArrivalHall", draft, FacilityBuilder.MetalMaterial(), true).transform.position = new Vector3(0f, HangingFoot + HangingSize / 2f, HangingZ);
        }

        // Its face toward -Z of `place`, with a wall round it back to z 0. One spot of paint keeps it even.
        internal static void Shape(MeshDraft draft, Matrix4x4 place, float height, float depth, Rect print)
        {
            var (triangles, outlines) = BrandOutline.Read();
            var paint = Enumerable.Repeat(print.center, 4).ToArray();
            Vector3 At(Vector2 point, float z) => place.MultiplyPoint3x4(new Vector3(point.x * height, point.y * height, z));
            for (var index = 0; index < triangles.Count; index += 3)
                draft.Patch(triangles.GetRange(index, 3).Select(point => At(point, -depth)).ToArray(), place.MultiplyVector(Vector3.back), paint.Take(3).ToArray());
            foreach (var outline in outlines)
                for (var index = 0; index < outline.Length; index++)
                {
                    Vector2 from = outline[index], to = outline[(index + 1) % outline.Length];
                    var outward = place.MultiplyVector(new Vector3(to.y - from.y, from.x - to.x, 0f));
                    draft.Patch(new[] { At(from, 0f), At(from, -depth), At(to, -depth), At(to, 0f) }, outward, paint);
                }
        }

        // Painted on the shell, following its curve: both sides, the bonnet and the back of the seat.
        internal static void OnVehicle(string path)
        {
            var look = GameObject.Find(path)?.transform;
            if (look == null) throw new InvalidOperationException($"'{path}' isn't in the scene, so it can't wear the logo. Build the boat and the Cart Trial first.");
            var body = look.GetComponentsInChildren<MeshFilter>().First(part => part.name.EndsWith("Body"));
            var boat = body.name.StartsWith("TestBoat");
            var marks = new[] { -1f, 1f }.Select(side => (new Vector3(side * 2f, boat ? 0.56f : 0.57f, boat ? 0.38f : 0.4f), Vector3.left * side, Vector3.up, 0.17f)).ToList();
            marks.Add((new Vector3(0f, boat ? 0.65f : 0.73f, 3f), Vector3.back, Vector3.up, 0.13f));
            marks.Add((new Vector3(0f, boat ? 1.03f : 1.04f, -3f), Vector3.forward, Vector3.up, boat ? 0.13f : 0.16f));
            OnShell(look, body, PaintLift, LongestPaintEdge, marks);
        }

        // Each mark is found by looking from `from` along `along`, both in the body's own space.
        internal static void OnShell(Transform look, MeshFilter body, float lift, float longestEdge, IEnumerable<(Vector3 from, Vector3 along, Vector3 up, float height)> marks)
        {
            // On an object of its own: a loose body takes no hollow collider.
            var shell = new GameObject("Shell");
            shell.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
            var skin = shell.AddComponent<MeshCollider>();
            skin.sharedMesh = body.sharedMesh;
            var draft = new MeshDraft();
            draft.StartMetal();
            Physics.SyncTransforms();
            foreach (var (from, along, up, height) in marks) Paint(from, along, up, height);
            UnityEngine.Object.DestroyImmediate(shell);
            var mark = ExperimentParts.Part(look, body.name.Replace("Body", "Mark"), draft, FacilityBuilder.MetalMaterial(), false);
            mark.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);

            RaycastHit Hit(Vector3 from, Vector3 along)
            {
                if (skin.Raycast(new Ray(body.transform.TransformPoint(from), body.transform.TransformDirection(along)), out var hit, 5f)) return hit;
                throw new InvalidOperationException($"The logo on {body.name} would hang past its shell near {from}. Move or shrink it in BrandMarks.cs.");
            }

            void Paint(Vector3 from, Vector3 along, Vector3 up, float height)
            {
                var middle = Hit(from, along);
                var outward = body.transform.InverseTransformDirection(middle.normal);
                var spot = body.transform.InverseTransformPoint(middle.point);
                var place = Matrix4x4.TRS(spot, Quaternion.LookRotation(-outward, up), Vector3.one * height);
                var paint = Enumerable.Repeat(ControlMeshes.Paint(Slate).center, 3).ToArray();
                Vector3 On(Vector2 point)
                {
                    var hit = Hit(place.MultiplyPoint3x4(point) + outward * 0.1f, -outward);
                    return body.transform.InverseTransformPoint(hit.point) + outward * lift;
                }
                foreach (var piece in Split(BrandOutline.Read().Triangles, longestEdge / height)) draft.Patch(piece.Select(On).ToArray(), outward, paint);
            }
        }

        // Halves each triangle's longest edge until none is longer than `longest`: a shared edge is halved in the same place on both sides.
        static IEnumerable<Vector2[]> Split(List<Vector2> triangles, float longest)
        {
            var open = new Stack<Vector2[]>(Enumerable.Range(0, triangles.Count / 3).Select(index => triangles.GetRange(index * 3, 3).ToArray()));
            while (open.Count > 0)
            {
                var piece = open.Pop();
                var turn = Enumerable.Range(0, 3).OrderByDescending(index => (piece[(index + 1) % 3] - piece[index]).sqrMagnitude).First();
                Vector2 from = piece[turn], to = piece[(turn + 1) % 3], across = piece[(turn + 2) % 3];
                if ((to - from).magnitude <= longest)
                {
                    yield return piece;
                    continue;
                }
                open.Push(new[] { from, (from + to) / 2f, across });
                open.Push(new[] { (from + to) / 2f, to, across });
            }
        }
    }
}
