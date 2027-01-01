using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // the palm rests on a handle running from its heel to under the index's root, and every digit closes onto it
    internal static class GripFit
    {
        // a handle's held stretch in holder space, half its girth across (the palm's way) and front to back, its clear length
        internal readonly struct Handle
        {
            internal readonly Vector3 point;
            internal readonly Vector3 axis;
            internal readonly float radius;
            internal readonly float depth;
            internal readonly float length;
            internal Handle(Vector3 point, Vector3 axis, float radius, float depth, float length)
            {
                this.point = point;
                this.axis = axis.normalized;
                this.radius = radius;
                this.depth = depth;
                this.length = length;
            }
            internal Vector3 Across => Vector3.ProjectOnPlane(Vector3.right, axis).normalized;
            internal Vector3 Deep => Vector3.Cross(axis, Across);
        }

        internal readonly struct Fit
        {
            internal readonly Vector3 position;
            internal readonly Vector3 rotation;
            // thumb, index, middle, ring, little, as the SDK's custom pose names them
            internal readonly Vector4[] digits;
            internal Fit(Vector3 position, Vector3 rotation, Vector4[] digits)
            {
                this.position = position;
                this.rotation = rotation;
                this.digits = digits;
            }
        }

        static readonly string[] Digits = { "thumb", "index", "middle", "ring", "little" };
        const int Thumb = 0;
        const int Index = 1;
        const int Middle = 2;
        const int Little = 4;
        // hand frame (fingers +z, thumb +y, palm -x): this slant from the knuckle line carries the handle over the heel
        const float Slant = 35f;
        static readonly Vector2 UnderIndexRoot = new Vector2(0.04f, 0.095f);
        const float PalmSkin = -0.024f;
        // a digit's bones lie this far inside its skin, so a bone this near the handle's surface rests on it
        const float Skin = 0.009f;
        // a placement within this of its target is settled; a hand within this of the handle's middle is centred on it
        const float Settled = 0.0005f;
        const float Centred = 0.003f;
        const int PlaceSteps = 12;
        const int CentreSteps = 3;
        // a bone this far into the handle has gone through its skin; sinking costs far more than a gap
        const float Sunk = 0.002f;
        const float SinkCost = 25f;
        // a digit whose last bone ends further off the handle than this has not closed on it; skin this near it touches it
        const float Reach = 0.006f;
        const float Touch = 0.005f;
        // a finger's root joint bends on its own and the two past it together, within 90, 100 and 80 degrees (curl 1 is 170)
        static readonly Vector3 FingerReach = new Vector3(0.53f, 0.59f, 0.47f);
        const int RootSteps = 12;
        const int TipSteps = 16;
        // the rig's thumb comes over the front of a handle by spreading back, up to 62 degrees, with its root near straight
        static readonly float[] ThumbRoots = { -0.2f, -0.1f, 0f, 0.1f, 0.2f, 0.3f };
        static readonly float[] ThumbBends = { 0f, 0.15f, 0.3f, 0.45f, 0.6f };
        static readonly float[] ThumbSpreads = { -1.25f, -1f, -0.75f, -0.5f, -0.25f, 0f };
        // sinking or not reaching the handle or fingers outweighs any wrap
        const float ThumbRuleCost = 1f;
        static readonly MethodInfo FitHand = typeof(BS.BSGripHologram).GetMethod("Fit", BindingFlags.NonPublic | BindingFlags.Instance);

        internal static Fit Search(Component grab, Handle handle, Vector3 barrel, float rake)
        {
            var collider = grab.GetComponent<Collider>();
            var target = Start(handle);
            var serialized = new SerializedObject(grab);
            var position = serialized.FindProperty("customPointPose.right.position").vector3Value;
            var rotation = serialized.FindProperty("customPointPose.right.rotation").vector3Value;
            var digits = Digits.Select(_ => Vector4.zero).ToArray();
            var hologram = new BS.BSGripHologram();
            for (var step = 0; step < CentreSteps; step++)
            {
                (position, rotation) = Place(grab, handle, collider, target, position, rotation, digits, barrel, rake);
                var wrist = Wrist(grab, collider);
                digits = CloseFingers(hologram, grab, handle, collider, wrist);
                var (low, high) = Touching(hologram, grab, handle, collider, wrist, digits);
                var centre = (low + high) / 2f;
                if (Mathf.Abs(centre) < Centred) break;
                target += InHand(grab, handle, wrist).axis * centre;
            }
            var held = Wrist(grab, collider);
            digits[Thumb] = CloseThumb(hologram, grab, handle, collider, held, digits);
            hologram.Dispose();
            var fit = new Fit(position, rotation, digits);
            Apply(grab, fit);
            Check(grab, handle, collider);
            return fit;
        }

        // where in the hand a handle's middle goes to begin with
        internal static Vector3 Start(Handle handle) => new Vector3(PalmSkin - handle.radius, 0f, UnderIndexRoot.y - UnderIndexRoot.x * Mathf.Tan(Slant * Mathf.Deg2Rad));

        internal static void Apply(Component grab, Fit fit)
        {
            var serialized = new SerializedObject(grab);
            serialized.FindProperty("customPointPose.right.position").vector3Value = fit.position;
            serialized.FindProperty("customPointPose.right.rotation").vector3Value = fit.rotation;
            for (var digit = 0; digit < Digits.Length; digit++)
                serialized.FindProperty("customPointPose.right." + Digits[digit]).vector4Value = fit.digits[digit];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // turns the weapon until its barrel, a direction in the holder's space, stands `rake` degrees up from the fingers' line, and slides its handle to the target
        internal static (Vector3 position, Vector3 rotation) Place(Component grab, Handle handle, Collider collider, Vector3 target, Vector3 position, Vector3 rotation, Vector4[] digits, Vector3 barrel, float rake)
        {
            Apply(grab, new Fit(position, rotation, digits));
            for (var step = 0; step < PlaceSteps; step++)
            {
                var wrist = Wrist(grab, collider);
                var (point, _) = InHand(grab, handle, wrist);
                var length = Quaternion.Inverse(wrist.rotation) * grab.transform.TransformDirection(barrel);
                var turn = 90f - rake - Mathf.Atan2(length.z, length.y) * Mathf.Rad2Deg;
                var shift = point - target;
                if (Mathf.Abs(turn) < 0.1f && shift.magnitude < Settled) break;
                rotation.x -= turn;
                position += grab.transform.InverseTransformDirection(wrist.rotation * shift);
                Apply(grab, new Fit(position, rotation, digits));
            }
            return (position, rotation);
        }

        internal static Pose Wrist(Component grab, Collider collider, bool isLeft = false)
        {
            var radius = new SerializedObject(grab).FindProperty("grabRadius").floatValue;
            using var solver = new BS.EditorGrabPosePreview(collider);
            var approach = new Pose(grab.transform.position + grab.transform.right * (isLeft ? -0.3f : 0.3f), grab.transform.rotation);
            return solver.Evaluate(global::BSGrabType.Point, radius, isLeft, approach, BS.BSPointGrabPose.For(grab));
        }

        // the handle's middle and the way it runs, in the hand's frame
        static (Vector3 point, Vector3 axis) InHand(Component grab, Handle handle, Pose wrist)
        {
            var toHand = Quaternion.Inverse(wrist.rotation);
            var point = toHand * (grab.transform.TransformPoint(handle.point) - wrist.position);
            return (point, toHand * grab.transform.TransformDirection(handle.axis));
        }

        // how far a point in the world lies off the handle's oval surface along its own line from the axis, in holder space
        static float OffHandle(Component grab, Handle handle, Vector3 point) => OffHandle(handle, grab.transform.InverseTransformPoint(point));

        internal static float OffHandle(Handle handle, Vector3 inHolder)
        {
            var local = inHolder - handle.point;
            var across = Vector3.Dot(local, handle.Across);
            var deep = Vector3.Dot(local, handle.Deep);
            var fromAxis = Mathf.Sqrt(across * across + deep * deep);
            var scale = Mathf.Sqrt(across * across / (handle.radius * handle.radius) + deep * deep / (handle.depth * handle.depth));
            return scale > 0f ? fromAxis - fromAxis / scale : -handle.radius;
        }

        static float Along(Component grab, Handle handle, Vector3 point) =>
            Vector3.Dot(grab.transform.InverseTransformPoint(point) - handle.point, handle.axis);

        // each digit's bones in the world, root to tip: its three joints and its tip
        static Vector3[][] Bones(BS.BSGripHologram hologram, Collider collider, Pose wrist, Vector4[] digits) => Bones(hologram, collider, wrist, Pose(digits), false);

        internal static Vector3[][] Bones(BS.BSGripHologram hologram, Collider collider, Pose wrist, BS.BSPointHandPose pose, bool isLeft)
        {
            var joints = hologram.EditorJointHandles(wrist, isLeft, collider, pose);
            var tips = hologram.EditorFingerTips(wrist, isLeft);
            return Enumerable.Range(0, Digits.Length)
                .Select(digit => new[] { joints[digit * 3].position, joints[digit * 3 + 1].position, joints[digit * 3 + 2].position, tips[digit] }).ToArray();
        }

        internal static BS.BSPointHandPose Pose(Vector4[] digits) => new BS.BSPointHandPose { thumb = digits[0], index = digits[1], middle = digits[2], ring = digits[3], little = digits[4] };

        internal static Mesh Hand(BS.BSGripHologram hologram, Pose wrist, bool isLeft, Collider collider, BS.BSPointHandPose pose) =>
            (Mesh)FitHand.Invoke(hologram, new object[] { wrist, isLeft, collider, false, pose });

        // the middle and far end of each of a digit's three bones
        static IEnumerable<Vector3> Samples(Vector3[] digit) =>
            Enumerable.Range(0, 3).SelectMany(bone => new[] { (digit[bone] + digit[bone + 1]) / 2f, digit[bone + 1] });

        static float Rests(float gap) => gap < -Sunk ? SinkCost * gap * gap : gap > 0f ? gap * gap : 0f;

        static Vector4[] CloseFingers(BS.BSGripHologram hologram, Component grab, Handle handle, Collider collider, Pose wrist)
        {
            var digits = Digits.Select(_ => Vector4.zero).ToArray();
            var candidates = (from root in Enumerable.Range(0, RootSteps + 1)
                              from tip in Enumerable.Range(0, TipSteps + 1)
                              select new Vector4(FingerReach.x * root / RootSteps, FingerReach.y * tip / TipSteps, FingerReach.z * tip / TipSteps, 0f)).ToArray();
            for (var digit = Index; digit <= Little; digit++)
            {
                var finger = digit;
                digits[digit] = Best(candidates, candidate =>
                    Samples(Bones(hologram, collider, wrist, Trial(digits, finger, candidate))[finger]).Sum(point => Rests(OffHandle(grab, handle, point) - Skin)));
            }
            return digits;
        }

        // the thumb wraps as far round the handle as it goes the other way from the fingers, its tip on the handle or a finger
        static Vector4 CloseThumb(BS.BSGripHologram hologram, Component grab, Handle handle, Collider collider, Pose wrist, Vector4[] digits)
        {
            var candidates = from spread in ThumbSpreads
                             from root in ThumbRoots
                             from middle in ThumbBends
                             from tip in ThumbBends
                             select new Vector4(root, middle, tip, spread);
            var axis = grab.transform.TransformDirection(handle.axis);
            var centre = grab.transform.TransformPoint(handle.point);
            float Sweep(Vector3[] digit) => Enumerable.Range(0, digit.Length - 1).Sum(bone =>
                Vector3.SignedAngle(Vector3.ProjectOnPlane(digit[bone] - centre, axis), Vector3.ProjectOnPlane(digit[bone + 1] - centre, axis), axis));
            var fingersWay = Mathf.Sign(Sweep(Bones(hologram, collider, wrist, digits)[Middle]));
            return Best(candidates, candidate =>
            {
                var bones = Bones(hologram, collider, wrist, Trial(digits, Thumb, candidate));
                var fingers = bones.Skip(Index).Take(2).SelectMany(finger => finger).ToArray();
                float HandleGap(Vector3 point) => OffHandle(grab, handle, point) - Skin;
                float FingerGap(Vector3 point) => fingers.Min(bone => Vector3.Distance(point, bone)) - 2f * Skin;
                var tip = bones[Thumb][3];
                var cost = Sweep(bones[Thumb]) * fingersWay / 360f;
                if (Mathf.Min(HandleGap(tip), FingerGap(tip)) > Reach) cost += ThumbRuleCost;
                foreach (var point in Samples(bones[Thumb]))
                {
                    if (HandleGap(point) < -Sunk) cost += ThumbRuleCost * -HandleGap(point) / Skin;
                    if (FingerGap(point) < -Sunk) cost += ThumbRuleCost * -FingerGap(point) / Skin;
                }
                return cost;
            });
        }

        // how far along the handle the hand's skin touches it, from the heel's end to the index's
        static (float low, float high) Touching(BS.BSGripHologram hologram, Component grab, Handle handle, Collider collider, Pose wrist, Vector4[] digits)
        {
            var hand = Hand(hologram, wrist, false, collider, Pose(digits));
            var along = hand.vertices.Select(vertex => wrist.position + wrist.rotation * vertex)
                .Where(point => OffHandle(grab, handle, point) < Touch).Select(point => Along(grab, handle, point)).ToArray();
            return (along.Min(), along.Max());
        }

        static Vector4 Best(IEnumerable<Vector4> candidates, System.Func<Vector4, float> cost) =>
            candidates.Select(candidate => (candidate, cost: cost(candidate))).OrderBy(entry => entry.cost).First().candidate;

        static Vector4[] Trial(Vector4[] digits, int digit, Vector4 candidate)
        {
            var trial = (Vector4[])digits.Clone();
            trial[digit] = candidate;
            return trial;
        }

        // every digit's last bone ends on the handle or the fingers and the palm rests on it, or the maker hears which did not
        static void Check(Component grab, Handle handle, Collider collider)
        {
            var wrist = Wrist(grab, collider);
            var hologram = new BS.BSGripHologram();
            var custom = BS.BSPointGrabPose.For(grab).GetHand(false);
            var digits = new[] { custom.thumb, custom.index, custom.middle, custom.ring, custom.little };
            var hand = Hand(hologram, wrist, false, collider, custom);
            var palm = hand.vertices.Where(vertex => vertex.x < 0f && vertex.z > 0.02f && vertex.z < 0.09f && Mathf.Abs(vertex.y) < 0.03f)
                .Min(vertex => OffHandle(grab, handle, wrist.position + wrist.rotation * vertex));
            var bones = Bones(hologram, collider, wrist, digits);
            var (low, high) = Touching(hologram, grab, handle, collider, wrist, digits);
            hologram.Dispose();
            var fingers = bones.Skip(Index).Take(2).SelectMany(finger => finger).ToArray();
            var open = new List<string>();
            for (var digit = 0; digit < Digits.Length; digit++)
            {
                var last = (bones[digit][2] + bones[digit][3]) / 2f;
                var gap = OffHandle(grab, handle, last) - Skin;
                if (digit == Thumb) gap = Mathf.Min(gap, fingers.Min(bone => Vector3.Distance(last, bone)) - 2f * Skin);
                if (gap > Reach) open.Add(Digits[digit]);
            }
            if (palm > Reach) open.Add($"palm ({palm * 1000f:F0} mm off)");
            if (high - low > handle.length) open.Add($"hand, {(high - low) * 100f:F1} cm along a {handle.length * 100f:F1} cm grip,");
            if (open.Count > 0)
                Debug.LogWarning($"Grip fit: on {grab.name} the {string.Join(", ", open)} do not close on the handle. Check the handle's girth and clear length, then render the hand on it to see where they miss.");
        }
    }
}
