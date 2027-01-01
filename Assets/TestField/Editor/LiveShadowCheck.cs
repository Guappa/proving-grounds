using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Still scenery throws no live shadow, so a piece that slides into it leaves one on the floor with nothing in sight above it.
    // Looks at every live caster where it rests, halfway along its travel and at the end of it.
    public static class LiveShadowCheck
    {
        const float Touch = 0.005f, HiddenShare = 0.5f;
        static readonly float[] Shares = { 0f, 0.5f, 1f };

        [MenuItem("Tools/Test Field/Check Live Shadows")]
        static void Log() => Debug.Log(Report());

        public static string Report()
        {
            var casters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(part => part.name == LiveShadows.CasterName && part.transform.parent.gameObject.activeInHierarchy).ToArray();
            var faults = Shares.SelectMany(share => MovingPartsCheck.WhilePosed(share, () => Hidden(casters, share))).ToArray();
            return $"Live shadow check: {faults.Length} of {casters.Length} casters at rest, halfway and at the end of their travel throw a shadow from inside a wall or a floor." + string.Concat(faults.Select(fault => "\n  " + fault));
        }

        static string[] Hidden(IEnumerable<MeshFilter> casters, float share) => casters.Select(caster => (caster, inside: InsideShare(caster)))
            .Where(found => found.inside >= HiddenShare).Select(found => $"{ShadowCheck.PathOf(found.caster.transform.parent)}: {found.inside:P0} inside still scenery at {share:P0} of its travel").ToArray();

        static float InsideShare(MeshFilter caster)
        {
            var points = caster.sharedMesh.vertices.Select(caster.transform.TransformPoint).Distinct().ToArray();
            return points.Count(point => IsInsideScenery(point, caster.transform)) / (float)points.Length;
        }

        // A piece always stands in its own collider.
        static bool IsInsideScenery(Vector3 point, Transform caster) => Physics.OverlapSphere(point, Touch, Physics.AllLayers, QueryTriggerInteraction.Ignore)
            .Any(solid => solid.attachedRigidbody == null && !caster.IsChildOf(solid.transform));
    }
}
