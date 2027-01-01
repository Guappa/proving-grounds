using System.Collections.Generic;
using System.Linq;
using BS;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Closes a hand on a gun, judged on the posed hand's own skin against the gun's own faces: as high under the body as it goes, the index on the trigger, nothing inside.
    internal static class PistolFit
    {
        const int Thumb = 0, Index = 1, Middle = 2, Little = 4, Digits = 5;
        const float DeepestAllowed = 0.001f, BareAllowed = 0.003f, OffAllowed = 0.006f, LooseAllowed = 0.003f;
        // In square millimetres: sinking in outweighs any gap, and a millimetre higher up is worth a small one.
        const float SinkCost = 120f, CrowdCost = 40f, FoldCost = 100f, HeightCost = 2f, PalmCost = 4f, TriggerCost = 8f, ThumbShare = 0.5f, FarGap = 20f;
        const float Highest = 0.064f, Skin = 0.009f, Moves = 0.001f;
        const int RootSteps = 12, TipSteps = 16, KeptPerHeight = 3, Closer = 3, Cores = 8, Rounds = 2, Halvings = 3;
        // A pistol hand's thumb lies nearly straight along the palm's far side, its pad this high over the handle's middle and this far forward.
        const float ThumbUp = 0.027f, ThumbForward = 0.008f;
        static readonly Vector3 FingerReach = new Vector3(0.53f, 0.59f, 0.47f);
        static readonly float[] IndexSpreads = { -0.4f, -0.3f, -0.2f, -0.1f, 0f, 0.1f, 0.2f, 0.3f, 0.4f };
        static readonly float[] ThumbRoots = { -0.2f, -0.1f, 0f, 0.1f, 0.2f, 0.3f }, ThumbBends = { 0f, 0.1f, 0.2f, 0.35f, 0.5f }, ThumbSpreads = { -1.25f, -1f, -0.75f, -0.5f, -0.25f, 0f, 0.25f };
        static readonly Vector4 ThumbStep = new Vector4(0.1f, 0.15f, 0.15f, 0.25f), IndexStep = new Vector4(FingerReach.x / RootSteps, FingerReach.y / TipSteps, FingerReach.z / TipSteps, 0.1f);
        static readonly Vector4 ThumbLeast = new Vector4(-0.2f, 0f, 0f, -1.25f), ThumbMost = new Vector4(0.3f, 0.5f, 0.5f, 0.25f);
        static readonly Vector4 FingerLeast = new Vector4(0f, 0f, 0f, -0.4f), FingerMost = new Vector4(FingerReach.x, FingerReach.y, FingerReach.z, 0.4f);

        // One way to bend a digit: the skin it carries, which of its three bones each spot lies nearest, and its joints. All in the holder's space.
        sealed class Bend
        {
            internal Vector4 curl;
            internal Vector3[] skin;
            internal int[] bone;
            internal Vector3[] joints;
            internal Vector3 Pad => (joints[2] + joints[3]) / 2f;
        }

        internal static GripFit.Fit Search(BSGrabHandle grab, GripFit.Handle handle, Transform[] parts, Vector3 trigger, float rake)
        {
            var solid = new GunSolid(parts, grab.transform, handle.point);
            var collider = grab.GetComponent<Collider>();
            var hologram = new BSGripHologram();
            try
            {
                var open = Enumerable.Repeat(Vector4.zero, Digits).ToArray();
                var target = GripFit.Start(handle);
                var (position, rotation) = GripFit.Place(grab, handle, collider, target, Vector3.zero, Vector3.zero, open, Vector3.forward, rake);
                var wrist = GripFit.Wrist(grab, collider);
                var (palm, bends, posed) = Bends(hologram, grab, collider, wrist);
                var up = handle.axis * Mathf.Sign(Vector3.Dot(trigger - handle.point, handle.axis));
                var pad = trigger + Vector3.forward * Skin;

                var rest = handle.point + up * ThumbUp - handle.Across * handle.radius + Vector3.forward * ThumbForward;

                float Costs(int digit, Bend bend, Vector3 shift) => digit == Thumb ? Lies(solid, handle, bend, shift, rest) : digit == Index ? Presses(solid, bend, shift, pad) : Closes(solid, handle, bend, shift);
                Vector4 Finer(int digit, Vector4 curl, System.Func<Bend, float> cost)
                {
                    var (step, least, most) = digit == Thumb ? (ThumbStep, ThumbLeast, ThumbMost) : (IndexStep, FingerLeast, FingerMost);
                    if (digit >= Middle) step.w = 0f;
                    for (var halving = 0; halving < Halvings; halving++)
                    {
                        step /= 2f;
                        var tried = Around(curl, step, least, most).Select(each => posed(digit, each)).ToArray();
                        bends[digit].AddRange(tried);
                        curl = Best(tried, cost).curl;
                    }
                    return curl;
                }
                float PalmAt(Vector3 shift) => PalmCost * Rests(solid, handle, palm, shift) - HeightCost * Vector3.Dot(shift, up) * 1000f;
                (float cost, Vector4[] digits, Vector3 shift) At(Vector3 shift)
                {
                    var digits = (Vector4[])open.Clone();
                    var (thumb, thumbCost) = Best(bends[Thumb], bend => Costs(Thumb, bend, shift));
                    digits[Thumb] = thumb;
                    var cost = PalmAt(shift) + ThumbShare * thumbCost;
                    for (var digit = Index; digit <= Little; digit++)
                    {
                        var finger = digit;
                        var (curl, least) = Best(bends[digit], bend => Costs(finger, bend, shift));
                        digits[digit] = curl;
                        cost += least;
                    }
                    return (cost, digits, shift);
                }

                (float cost, Vector4[] digits, Vector3 shift) Cheapest(IEnumerable<Vector3> shifts) => shifts.ToArray().AsParallel().AsOrdered().WithDegreeOfParallelism(Cores).Select(At).ToArray().OrderBy(found => found.cost).First();

                var places = from height in Steps(0f, Highest, 0.004f)
                             let row = (from across in Steps(-0.008f, 0.008f, 0.002f) from deep in Steps(-0.016f, 0.016f, 0.004f) select up * height + handle.Across * across + handle.Deep * deep)
                             from place in row.OrderBy(PalmAt).Take(KeptPerHeight)
                             select place;
                var best = Cheapest(places);
                IEnumerable<Vector3> Near(Vector3 middle, float step) => from height in Steps(-step, step, step) from across in Steps(-step, step, step) from deep in Steps(-step, step, step) select middle + up * height + handle.Across * across + handle.Deep * deep;
                for (var (closer, step) = (0, 0.002f); closer < Closer; closer++, step /= 2f) best = Cheapest(Near(best.shift, step));
                for (var round = 0; round < Rounds; round++)
                {
                    for (var digit = Thumb; digit <= Little; digit++)
                    {
                        var finger = digit;
                        Finer(digit, best.digits[digit], bend => Costs(finger, bend, best.shift));
                    }
                    for (var (closer, step) = (0, 0.002f); closer < Closer; closer++, step /= 2f) best = Cheapest(Near(best.shift, step));
                }

                var fingers = Enumerable.Range(Index, 2).Select(digit => bends[digit].First(bend => bend.curl == best.digits[digit])).ToArray();
                float LiesClear(Bend bend) => Costs(Thumb, bend, best.shift) + Crowds(bend, fingers);
                best.digits[Thumb] = Finer(Thumb, Best(bends[Thumb], LiesClear).curl, LiesClear);
                target -= Quaternion.Inverse(wrist.rotation) * grab.transform.TransformDirection(best.shift);
                (position, rotation) = GripFit.Place(grab, handle, collider, target, position, rotation, best.digits, Vector3.forward, rake);
                var fit = new GripFit.Fit(position, rotation, best.digits);
                GripFit.Apply(grab, fit);
                return fit;
            }
            finally
            {
                hologram.Dispose();
            }
        }

        internal static void Check(BSGrabHandle grab, GripFit.Handle handle, Transform[] parts, Vector3 trigger)
        {
            foreach (var isLeft in new[] { false, true })
            {
                var (words, isRight) = Measure(grab, handle, parts, trigger, isLeft);
                if (!isRight) Debug.LogWarning($"Pistol fit: {words}. Render the hand on it to see where, then check the handle's lean and girth on the model.");
            }
        }

        // What a fit is held to, for either hand as it is saved: nothing deeper in the gun than a millimetre, no bare handle over the hand, the index on the trigger, every other finger closed on the handle.
        internal static (string words, bool isRight) Measure(BSGrabHandle grab, GripFit.Handle handle, Transform[] parts, Vector3 trigger, bool isLeft)
        {
            var solid = new GunSolid(parts, grab.transform, handle.point);
            var collider = grab.GetComponent<Collider>();
            var wrist = GripFit.Wrist(grab, collider, isLeft);
            var hologram = new BSGripHologram();
            try
            {
                var pose = BSPointGrabPose.For(grab).GetHand(isLeft);
                var skin = Skinned(GripFit.Hand(hologram, wrist, isLeft, collider, pose), grab, wrist, isLeft);
                var joints = GripFit.Bones(hologram, collider, wrist, pose, isLeft).Select(digit => digit.Select(grab.transform.InverseTransformPoint).ToArray()).ToArray();
                var deepest = skin.Select(point => (point, depth: -solid.Exact(point))).OrderByDescending(found => found.depth).First();
                var up = handle.axis * Mathf.Sign(Vector3.Dot(trigger - handle.point, handle.axis));
                var bare = Steps(0f, Highest, 0.0005f).TakeWhile(height => skin.All(point => solid.Distance(point + up * height) > -DeepestAllowed)).DefaultIfEmpty(0f).Last();
                var off = Vector3.Distance((joints[Index][2] + joints[Index][3]) / 2f, trigger + Vector3.forward * Skin);
                var loosest = Enumerable.Range(Middle, Little - Middle + 1).Max(digit => skin.Where(point => ToBone(point, joints[digit]) is var near && near.bone == 2 && near.distance < 1.5f * Skin).Min(point => GripFit.OffHandle(handle, point)));
                var names = new[] { "thumb", "index", "middle", "ring", "little" };
                var where = names[Enumerable.Range(0, Digits).OrderBy(digit => ToBone(deepest.point, joints[digit]).distance).First()];
                var isRight = deepest.depth <= DeepestAllowed && bare <= BareAllowed && off <= OffAllowed && loosest <= LooseAllowed;
                return ($"{grab.transform.parent.name}, {grab.name}, {(isLeft ? "left" : "right")} hand: deepest {deepest.depth * 1000f:0.0} mm in the gun by the {where} at {deepest.point:F3}, could sit {bare * 1000f:0.0} mm higher, index {off * 1000f:0.0} mm off the trigger, loosest finger's last joint {loosest * 1000f:0.0} mm off the handle", isRight);
            }
            finally
            {
                hologram.Dispose();
            }
        }

        static (Vector3[] palm, List<Bend>[] bends, System.Func<int, Vector4, Bend> posed) Bends(BSGripHologram hologram, BSGrabHandle grab, Collider collider, Pose wrist)
        {
            (Vector3[] skin, Vector3[][] joints) Posed(Vector4[] digits)
            {
                var pose = GripFit.Pose(digits);
                var skin = Skinned(GripFit.Hand(hologram, wrist, false, collider, pose), grab, wrist, false);
                return (skin, GripFit.Bones(hologram, collider, wrist, pose, false).Select(digit => digit.Select(grab.transform.InverseTransformPoint).ToArray()).ToArray());
            }
            Vector4[] Only(int digit, Vector4 curl) => Enumerable.Range(0, Digits).Select(each => each == digit ? curl : Vector4.zero).ToArray();

            var flat = Posed(Only(Thumb, Vector4.zero));
            var carried = Enumerable.Range(0, Digits).Select(digit =>
            {
                var moved = Posed(Only(digit, new Vector4(0.4f, 0.4f, 0.4f, 0f))).skin;
                return Enumerable.Range(0, moved.Length).Where(spot => Vector3.Distance(moved[spot], flat.skin[spot]) > Moves).ToArray();
            }).ToArray();
            var bones = carried.Select((spots, digit) => spots.Select(spot => ToBone(flat.skin[spot], flat.joints[digit]).bone).ToArray()).ToArray();
            var bends = Enumerable.Range(0, Digits).Select(_ => new List<Bend>()).ToArray();
            Bend Of(int digit, Vector4 curl, Vector3[] skin, Vector3[][] joints) => new Bend { curl = curl, skin = carried[digit].Select(spot => skin[spot]).ToArray(), bone = bones[digit], joints = joints[digit] };
            void Keep(Vector4[] digits, params int[] wanted)
            {
                var (skin, joints) = Posed(digits);
                foreach (var digit in wanted) bends[digit].Add(Of(digit, digits[digit], skin, joints));
            }

            var curls = (from root in Enumerable.Range(0, RootSteps + 1) from tip in Enumerable.Range(0, TipSteps + 1)
                         select new Vector4(FingerReach.x * root / RootSteps, FingerReach.y * tip / TipSteps, FingerReach.z * tip / TipSteps, 0f)).ToArray();
            foreach (var curl in curls)
            {
                Keep(Enumerable.Range(0, Digits).Select(digit => digit >= Middle ? curl : Vector4.zero).ToArray(), Enumerable.Range(Middle, Little - Middle + 1).ToArray());
                foreach (var spread in IndexSpreads) Keep(Only(Index, new Vector4(curl.x, curl.y, curl.z, spread)), Index);
            }
            foreach (var root in ThumbRoots) foreach (var bend in ThumbBends) foreach (var tip in ThumbBends) foreach (var spread in ThumbSpreads) Keep(Only(Thumb, new Vector4(root, bend, tip, spread)), Thumb);

            var moving = new HashSet<int>(carried.SelectMany(spots => spots));
            return (flat.skin.Where((_, spot) => !moving.Contains(spot)).ToArray(), bends, (digit, curl) =>
            {
                var (skin, joints) = Posed(Only(digit, curl));
                return Of(digit, curl, skin, joints);
            });
        }

        // Every corner of the hand's skin and the middle of every face, so that a rib can't stand through between two corners.
        static Vector3[] Skinned(Mesh hand, BSGrabHandle grab, Pose wrist, bool isLeft)
        {
            var mirror = new Vector3(isLeft ? -1f : 1f, 1f, 1f);
            var points = hand.vertices.Select(vertex => grab.transform.InverseTransformPoint(wrist.position + wrist.rotation * Vector3.Scale(vertex, mirror))).ToArray();
            var corners = hand.triangles;
            return points.Concat(Enumerable.Range(0, corners.Length / 3).Select(face => (points[corners[3 * face]] + points[corners[3 * face + 1]] + points[corners[3 * face + 2]]) / 3f)).ToArray();
        }

        static float Square(float metres) => metres * metres * 1e6f;

        static float Sinks(float deepest) => deepest < 0f ? SinkCost * Square(deepest) : 0f;

        static float Rests(GunSolid solid, GripFit.Handle handle, Vector3[] skin, Vector3 shift)
        {
            float nearest = float.MaxValue, gap = float.MaxValue;
            foreach (var point in skin)
            {
                nearest = Mathf.Min(nearest, solid.Distance(point + shift));
                gap = Mathf.Min(gap, GripFit.OffHandle(handle, point + shift));
            }
            return Sinks(nearest) + Square(Mathf.Max(0f, gap));
        }

        // The gaps are to the handle alone: a finger that stands out along the guard touches the gun without holding it.
        static float Closes(GunSolid solid, GripFit.Handle handle, Bend bend, Vector3 shift)
        {
            var gaps = new[] { FarGap / 1000f, FarGap / 1000f, FarGap / 1000f };
            var nearest = float.MaxValue;
            for (var spot = 0; spot < bend.skin.Length; spot++)
            {
                var point = bend.skin[spot] + shift;
                nearest = Mathf.Min(nearest, solid.Distance(point));
                gaps[bend.bone[spot]] = Mathf.Min(gaps[bend.bone[spot]], GripFit.OffHandle(handle, point));
            }
            return Sinks(nearest) + gaps.Append(TipGap(handle, bend.joints, shift)).Sum(gap => Square(Mathf.Max(0f, gap)));
        }

        // A finger can rest on the handle with its middle while its end runs on past it, so the end counts for itself.
        static float TipGap(GripFit.Handle handle, Vector3[] joints, Vector3 shift) => GripFit.OffHandle(handle, joints[3] + shift) - Skin;

        static float Presses(GunSolid solid, Bend bend, Vector3 shift, Vector3 pad)
        {
            var nearest = float.MaxValue;
            foreach (var point in bend.skin) nearest = Mathf.Min(nearest, solid.Distance(point + shift));
            return Sinks(nearest) + TriggerCost * Square(Vector3.Distance(bend.Pad + shift, pad));
        }

        static float Lies(GunSolid solid, GripFit.Handle handle, Bend thumb, Vector3 shift, Vector3 rest) =>
            Closes(solid, handle, thumb, shift) + Square(Mathf.Max(0f, Vector3.Distance(thumb.Pad + shift, rest) - Skin)) + FoldCost * (thumb.curl.y * thumb.curl.y + thumb.curl.z * thumb.curl.z);

        static float Crowds(Bend thumb, Bend[] fingers)
        {
            var into = thumb.joints.Skip(1).Select((_, bone) => (thumb.joints[bone] + thumb.joints[bone + 1]) / 2f).Skip(1).Append(thumb.joints[3])
                .Max(point => 2f * Skin - fingers.Min(finger => ToBone(point, finger.joints).distance));
            return CrowdCost * Square(Mathf.Max(0f, into));
        }

        // A step either way on every joint and the spread, within what the digit can do; a step of nothing is one try.
        static IEnumerable<Vector4> Around(Vector4 curl, Vector4 step, Vector4 least, Vector4 most) =>
            (from root in Steps(-1f, 1f, 1f) from middle in Steps(-1f, 1f, 1f) from tip in Steps(-1f, 1f, 1f) from spread in Steps(-1f, 1f, 1f)
             select Vector4.Max(least, Vector4.Min(most, curl + Vector4.Scale(step, new Vector4(root, middle, tip, spread))))).Distinct();

        static (float distance, int bone) ToBone(Vector3 point, Vector3[] joints)
        {
            var nearest = (distance: float.MaxValue, bone: 0);
            for (var bone = 0; bone < joints.Length - 1; bone++)
            {
                var way = joints[bone + 1] - joints[bone];
                var share = Mathf.Clamp01(Vector3.Dot(point - joints[bone], way) / Mathf.Max(way.sqrMagnitude, 1e-9f));
                var distance = Vector3.Distance(point, joints[bone] + way * share);
                if (distance < nearest.distance) nearest = (distance, bone);
            }
            return nearest;
        }

        static (Vector4 curl, float cost) Best(IEnumerable<Bend> bends, System.Func<Bend, float> cost)
        {
            var best = (curl: Vector4.zero, cost: float.MaxValue);
            foreach (var bend in bends)
            {
                var found = cost(bend);
                if (found < best.cost) best = (bend.curl, found);
            }
            return best;
        }

        static IEnumerable<float> Steps(float from, float to, float step) => Enumerable.Range(0, Mathf.RoundToInt((to - from) / step) + 1).Select(index => from + index * step);
    }
}
