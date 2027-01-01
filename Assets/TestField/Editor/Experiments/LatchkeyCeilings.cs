using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TestField.Building
{
    // Lays out where the Latchkey's doorway fits on a ceiling: flat triggers that hold the middle of every place clear of trusses, lamps, ducts and rooflights.
    // Those have no solids of their own, so a shot couldn't feel them. Purlins against the ceiling are left out, as the doorway's housing covers them.
    static class LatchkeyCeilings
    {
        internal const string PlacesName = "Ceiling places";
        // Ignore Raycast: no shot, hand or player meets them.
        internal const int PlacesLayer = 2;
        const float Cell = 0.1f, Room = 3f, Covered = LatchkeyDoorways.FilmFromWall, Clear = LatchkeyDoorways.OuterRadius + 0.02f;
        const float SmallestSide = 2f * Clear, FlatterThan = 1f, Thickness = 0.02f, SmallestPlace = 0.15f;
        const int CeilingLayer = 14;

        internal static void Lay(Transform root)
        {
            var old = root.Find(PlacesName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var places = ExperimentParts.Child(root, PlacesName, Vector3.zero).transform;
            var scenery = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(piece => piece.transform.root != root && piece.GetComponent<MeshFilter>() != null && piece.GetComponent<MeshFilter>().sharedMesh != null).ToArray();
            foreach (var ceiling in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(IsCeiling).OrderBy(solid => solid.bounds.center.z).ThenBy(solid => solid.bounds.center.x))
                foreach (var place in Free(ceiling.bounds, scenery))
                {
                    var made = ExperimentParts.Child(places, "Place", new Vector3(place.center.x, ceiling.bounds.min.y, place.center.y));
                    made.layer = PlacesLayer;
                    var trigger = made.AddComponent<BoxCollider>();
                    trigger.isTrigger = true;
                    trigger.size = new Vector3(place.width, Thickness, place.height);
                }
        }

        static bool IsCeiling(BoxCollider solid)
        {
            var size = solid.bounds.size;
            return solid.gameObject.layer == CeilingLayer && !solid.isTrigger && solid.attachedRigidbody == null && size.y < FlatterThan && size.x > SmallestSide && size.z > SmallestSide
                && Vector3.Angle(solid.transform.up, Vector3.up) < 0.1f;
        }

        static IEnumerable<Rect> Free(Bounds ceiling, MeshRenderer[] scenery)
        {
            int wide = Mathf.FloorToInt(ceiling.size.x / Cell), deep = Mathf.FloorToInt(ceiling.size.z / Cell);
            var taken = new bool[wide, deep];
            var band = new Bounds();
            band.SetMinMax(new Vector3(ceiling.min.x, ceiling.min.y - Room, ceiling.min.z), new Vector3(ceiling.max.x, ceiling.min.y - Covered, ceiling.max.z));
            foreach (var piece in scenery.Where(piece => piece.bounds.min.y < ceiling.max.y + Room && piece.bounds.Intersects(new Bounds(ceiling.center, ceiling.size + Vector3.up * 2f * Room))))
            {
                var mesh = piece.GetComponent<MeshFilter>().sharedMesh;
                var points = Array.ConvertAll(mesh.vertices, piece.transform.TransformPoint);
                var corners = mesh.triangles;
                for (var corner = 0; corner < corners.Length; corner += 3)
                {
                    var face = new Bounds(points[corners[corner]], Vector3.zero);
                    face.Encapsulate(points[corners[corner + 1]]);
                    face.Encapsulate(points[corners[corner + 2]]);
                    // What is drawn above the ceiling and seen from under it is the glass of a rooflight.
                    var isGlass = face.min.y > ceiling.min.y + 0.02f && face.max.y < ceiling.min.y + Room && IsOpenAbove(piece, ceiling);
                    if (isGlass || face.min.y < band.max.y && face.max.y > band.min.y) Take(points[corners[corner]], points[corners[corner + 1]], points[corners[corner + 2]], isGlass);
                }
            }
            var isFree = Shrunk(taken, wide, deep);
            return Rects(isFree, wide, deep).Select(cells => new Rect(ceiling.min.x + cells.x * Cell, ceiling.min.z + cells.y * Cell, cells.width * Cell, cells.height * Cell));

            // Halves the face until its pieces are smaller than a cell, and drops whatever lies outside.
            void Take(Vector3 first, Vector3 second, Vector3 third, bool anyHeight)
            {
                var low = Vector3.Min(first, Vector3.Min(second, third));
                var high = Vector3.Max(first, Vector3.Max(second, third));
                if (high.x < ceiling.min.x || low.x > ceiling.max.x || high.z < ceiling.min.z || low.z > ceiling.max.z || !anyHeight && (high.y < band.min.y || low.y > band.max.y)) return;
                float one = (second - first).sqrMagnitude, two = (third - second).sqrMagnitude, three = (first - third).sqrMagnitude;
                if (Mathf.Max(one, Mathf.Max(two, three)) > Cell * Cell * 0.5f)
                {
                    if (one >= two && one >= three) Halve(first, second, third, anyHeight);
                    else if (two >= three) Halve(second, third, first, anyHeight);
                    else Halve(third, first, second, anyHeight);
                    return;
                }
                foreach (var spot in new[] { first, second, third })
                {
                    int x = Mathf.FloorToInt((spot.x - ceiling.min.x) / Cell), z = Mathf.FloorToInt((spot.z - ceiling.min.z) / Cell);
                    if (x >= 0 && z >= 0 && x < wide && z < deep) taken[x, z] = true;
                }
            }

            void Halve(Vector3 from, Vector3 to, Vector3 across, bool anyHeight)
            {
                var middle = (from + to) / 2f;
                Take(from, middle, across, anyHeight);
                Take(middle, to, across, anyHeight);
            }
        }

        static bool IsOpenAbove(MeshRenderer piece, Bounds ceiling) => piece.sharedMaterials.Any(look => look != null && look.renderQueue > 2500) && piece.bounds.max.y > ceiling.min.y;

        // The spots whose whole circle is clear and inside the ceiling.
        static bool[,] Shrunk(bool[,] taken, int wide, int deep)
        {
            var isFree = new bool[wide, deep];
            for (var x = 0; x < wide; x++)
                for (var z = 0; z < deep; z++) isFree[x, z] = true;
            var reach = Mathf.CeilToInt(Clear / Cell);
            var circle = Enumerable.Range(-reach, 2 * reach + 1).SelectMany(x => Enumerable.Range(-reach, 2 * reach + 1).Select(z => new Vector2Int(x, z))).Where(step => step.magnitude * Cell <= Clear + Cell * 0.7f).ToArray();
            for (var x = -1; x <= wide; x++)
                for (var z = -1; z <= deep; z++)
                {
                    if (x >= 0 && z >= 0 && x < wide && z < deep && !taken[x, z]) continue;
                    foreach (var step in circle)
                    {
                        int nextX = x + step.x, nextZ = z + step.y;
                        if (nextX >= 0 && nextZ >= 0 && nextX < wide && nextZ < deep) isFree[nextX, nextZ] = false;
                    }
                }
            return isFree;
        }

        // The largest rectangle first, until only slivers are left.
        static IEnumerable<RectInt> Rects(bool[,] isFree, int wide, int deep)
        {
            var smallest = Mathf.CeilToInt(SmallestPlace / Cell);
            while (true)
            {
                var best = Largest(isFree, wide, deep);
                if (best.width < smallest || best.height < smallest) yield break;
                foreach (var cell in best.allPositionsWithin) isFree[cell.x, cell.y] = false;
                yield return best;
            }
        }

        static RectInt Largest(bool[,] isFree, int wide, int deep)
        {
            var best = new RectInt();
            var runs = new int[wide + 1];
            var open = new Stack<(int from, int height)>();
            for (var z = 0; z < deep; z++)
            {
                for (var x = 0; x < wide; x++) runs[x] = isFree[x, z] ? runs[x] + 1 : 0;
                for (var x = 0; x <= wide; x++)
                {
                    var from = x;
                    while (open.Count > 0 && open.Peek().height >= runs[x])
                    {
                        var (start, height) = open.Pop();
                        if ((x - start) * height > best.width * best.height) best = new RectInt(start, z - height + 1, x - start, height);
                        from = start;
                    }
                    if (runs[x] > 0) open.Push((from, runs[x]));
                }
                open.Clear();
            }
            return best;
        }
    }
}
