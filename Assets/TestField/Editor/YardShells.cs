using AltspaceVRKit.SceneColliders;
using UnityEngine;

namespace TestField.Building
{
    // The two outdoor areas: the vehicle yard with its loop, ramp and rough patch, and the terrace round the pool.
    public static class YardShells
    {
        public static readonly Rect Yard = new Rect(-4f, 0f, 96f, 72f);
        public static readonly Rect Terrace = new Rect(-31f, 0f, 36f, 36f);
        // The ground between the two, which belongs to the terrace: no wall and no step, so players and carts cross it.
        public static readonly Rect Join = new Rect(5f, 0f, 3f, 36f);
        public static readonly Rect Rough = new Rect(80f, 32f, 8f, 16f);

        // Where the pool's bottom lies level, for light probes down in it.
        public static readonly Rect PoolBottom = Rect.MinMaxRect(PoolWest, PoolSouth, PoolSlopeFoot, PoolNorth);
        public const float PoolDepth = 2.5f;

        const float Edge = ShellParts.BarrierThickness;
        const float RampWest = 28f, RampRun = 12f, RampTop = 6f, RampRise = 1.5f, RampSouth = 63f, RampNorth = 68f;
        const float PoolWest = -27f, PoolEast = 1f, PoolSouth = 14f, PoolNorth = 26f, PoolSlopeFoot = -15f;

        public static ShellParts Vehicles(FacilityLayout.Area area)
        {
            var parts = new ShellParts();
            TrackGround.Pave(parts, Yard, Rough);
            parts.FloorSolid(Yard);
            Ramp(parts);
            // The building closes the south side as far as its own east end.
            var buildingEnd = FacilityLayout.BuildingEast - area.Origin.x;
            parts.Barrier(Rect.MinMaxRect(Yard.xMin, Yard.yMax - Edge, Yard.xMax, Yard.yMax));
            parts.Barrier(Rect.MinMaxRect(Yard.xMin, Join.yMax, Yard.xMin + Edge, Yard.yMax - Edge));
            parts.Barrier(Rect.MinMaxRect(buildingEnd, Yard.yMin, Yard.xMax, Yard.yMin + Edge));
            parts.Barrier(Rect.MinMaxRect(Yard.xMax - Edge, Yard.yMin + Edge, Yard.xMax, Yard.yMax - Edge));
            Entrance(parts, area);
            return parts;
        }

        static void Ramp(ShellParts parts)
        {
            var profile = new[] { new Vector2(RampWest, 0f), new Vector2(RampWest + RampRun, RampRise), new Vector2(RampWest + RampRun + RampTop, RampRise), new Vector2(RampWest + 2f * RampRun + RampTop, 0f) };
            for (var part = 0; part < 3; part++)
            {
                var from = profile[part];
                var to = profile[part + 1];
                var steps = ShellParts.Steps(to.x - from.x, 2f);
                for (var index = 0; index < steps.Length - 1; index++)
                {
                    var low = Vector2.Lerp(from, to, steps[index] / (to.x - from.x));
                    var high = Vector2.Lerp(from, to, steps[index + 1] / (to.x - from.x));
                    parts.Surfaces.Patch(new[] { At(low, RampSouth), At(low, RampNorth), At(high, RampNorth), At(high, RampSouth) }, Vector3.up, parts.Atlas["steel"]);
                    foreach (var side in new[] { RampSouth, RampNorth })
                    {
                        var outward = side == RampSouth ? Vector3.back : Vector3.forward;
                        // A slope's end panel comes to a point, so it is a triangle there.
                        var outline = low.y < 0.001f ? new[] { At(low, side), At(high, side), At(new Vector2(high.x, 0f), side) }
                            : high.y < 0.001f ? new[] { At(low, side), At(high, side), At(new Vector2(low.x, 0f), side) }
                            : new[] { At(new Vector2(low.x, 0f), side), At(low, side), At(high, side), At(new Vector2(high.x, 0f), side) };
                        var uv = parts.Atlas["amber"];
                        var corners = new[] { uv.min, new Vector2(uv.xMin, uv.yMax), uv.max, new Vector2(uv.xMax, uv.yMin) };
                        System.Array.Resize(ref corners, outline.Length);
                        parts.Surfaces.Patch(outline, outward, corners);
                    }
                }
                var along = At(to, 0f) - At(from, 0f);
                var turn = Quaternion.LookRotation(Vector3.forward, Vector3.Cross(Vector3.forward, along).normalized);
                var middle = (At(from, RampSouth) + At(to, RampNorth)) / 2f;
                parts.Solid(ColliderRole.Floor, middle - turn * Vector3.up * (RampRise / 2f), turn, new Vector3(along.magnitude, RampRise, RampNorth - RampSouth));
            }
        }

        static Vector3 At(Vector2 profile, float z) => new Vector3(profile.x, profile.y, z);

        // One coarse mesh for looks and for walking on; its rim lies level with the road round it.
        public static MeshDraft RoughGround()
        {
            const float step = 1f, highest = 0.18f;
            var draft = new MeshDraft();
            var random = new System.Random(3);
            var heights = new float[Mathf.RoundToInt(Rough.width / step) + 1, Mathf.RoundToInt(Rough.height / step) + 1];
            for (var x = 1; x < heights.GetLength(0) - 1; x++)
                for (var z = 1; z < heights.GetLength(1) - 1; z++) heights[x, z] = highest * (float)random.NextDouble();
            var uv = FacilityAtlas.Load(FacilityAtlas.Facility)["floorWorn"];
            for (var x = 0; x < Rough.width / step; x++)
                for (var z = 0; z < Rough.height / step; z++)
                {
                    var points = new[] { Bump(x, z), Bump(x, z + 1), Bump(x + 1, z + 1), Bump(x + 1, z) };
                    var part = new Rect(uv.x + uv.width * (x % 4) / 4f, uv.y + uv.height * (z % 4) / 4f, uv.width / 4f, uv.height / 4f);
                    var corners = new[] { part.min, new Vector2(part.xMin, part.yMax), part.max, new Vector2(part.xMax, part.yMin) };
                    draft.Patch(new[] { points[0], points[1], points[2] }, Vector3.up, new[] { corners[0], corners[1], corners[2] });
                    draft.Patch(new[] { points[0], points[2], points[3] }, Vector3.up, new[] { corners[0], corners[2], corners[3] });
                }
            return draft;

            Vector3 Bump(int x, int z) => new Vector3(Rough.xMin + x * step, heights[x, z], Rough.yMin + z * step);
        }

        public static ShellParts Water(FacilityLayout.Area area)
        {
            var parts = new ShellParts();
            TerraceFloor(parts);
            Pool(parts);
            parts.FloorSolid(Rect.MinMaxRect(Terrace.xMin, Terrace.yMin, Terrace.xMax, PoolSouth));
            parts.FloorSolid(Rect.MinMaxRect(Terrace.xMin, PoolNorth, Terrace.xMax, Terrace.yMax));
            parts.FloorSolid(Rect.MinMaxRect(Terrace.xMin, PoolSouth, PoolWest, PoolNorth));
            parts.FloorSolid(Rect.MinMaxRect(PoolEast, PoolSouth, Terrace.xMax, PoolNorth));
            JoinFloor(parts);
            parts.FloorSolid(Join);
            // The wall along the north runs on until it meets the yard's.
            parts.Barrier(Rect.MinMaxRect(Terrace.xMin, Terrace.yMax - Edge, Join.xMax + Edge, Terrace.yMax));
            parts.Barrier(Rect.MinMaxRect(Terrace.xMin, Terrace.yMin, Terrace.xMin + Edge, Terrace.yMax - Edge));
            Entrance(parts, area);
            return parts;
        }

        static void TerraceFloor(ShellParts parts)
        {
            const float tile = 2f;
            for (var x = Terrace.xMin; x < Terrace.xMax; x += tile)
                for (var z = Terrace.yMin; z < Terrace.yMax; z += tile)
                {
                    var middle = new Vector3(x + tile / 2f, 0f, z + tile / 2f);
                    bool withinX = middle.x > PoolWest && middle.x < PoolEast, withinZ = middle.z > PoolSouth && middle.z < PoolNorth;
                    if (withinX && withinZ) continue;
                    // The amber line lies along the drop; the walk-in end has none.
                    Vector3? drop = withinX && middle.z + tile > PoolSouth && middle.z < PoolSouth ? Vector3.back
                        : withinX && middle.z - tile < PoolNorth && middle.z > PoolNorth ? Vector3.forward
                        : withinZ && middle.x + tile > PoolWest && middle.x < PoolWest ? Vector3.left : (Vector3?)null;
                    parts.Surfaces.Face(middle, Vector3.up, drop ?? Vector3.forward, tile, tile, parts.Atlas[drop.HasValue ? "markEdge" : "floorPlain"]);
                }
        }

        // The deck's own tiles, then a flush dark kerb where the asphalt starts.
        static void JoinFloor(ShellParts parts)
        {
            const float tile = 2f, kerb = 1f;
            for (var z = Join.yMin; z < Join.yMax; z += tile)
                parts.Surfaces.Face(new Vector3(Join.xMin + tile / 2f, 0f, z + tile / 2f), Vector3.up, Vector3.forward, tile, tile, parts.Atlas["floorPlain"]);
            for (var z = Join.yMin; z < Join.yMax; z += kerb)
                parts.Surfaces.Face(new Vector3(Join.xMax - kerb / 2f, 0f, z + kerb / 2f), Vector3.up, Vector3.forward, kerb, kerb, parts.Atlas["slate"]);
        }

        static void Pool(ShellParts parts)
        {
            const float tile = 4f;
            var uv = parts.Site["poolTile"];
            var deep = Vector3.down * PoolDepth;
            var steps = ShellParts.Steps(PoolEast - PoolWest, tile);
            for (var index = 0; index < steps.Length - 1; index++)
            {
                var west = PoolWest + steps[index];
                var east = PoolWest + steps[index + 1];
                float westDepth = DepthAt(west), eastDepth = DepthAt(east);
                for (var z = PoolSouth; z < PoolNorth; z += tile)
                    parts.Signs.Patch(new[] { new Vector3(west, -westDepth, z), new Vector3(west, -westDepth, z + tile), new Vector3(east, -eastDepth, z + tile), new Vector3(east, -eastDepth, z) }, Vector3.up, uv);
                foreach (var side in new[] { PoolSouth, PoolNorth })
                {
                    var outline = new[] { new Vector3(west, -westDepth, side), new Vector3(west, 0f, side), new Vector3(east, 0f, side), new Vector3(east, -eastDepth, side) };
                    var corners = new[] { new Vector2(uv.xMin, uv.yMax - uv.height * westDepth / tile), new Vector2(uv.xMin, uv.yMax), uv.max, new Vector2(uv.xMax, uv.yMax - uv.height * eastDepth / tile) };
                    if (eastDepth < 0.001f)
                    {
                        System.Array.Resize(ref outline, 3);
                        System.Array.Resize(ref corners, 3);
                    }
                    parts.Signs.Patch(outline, side == PoolSouth ? Vector3.forward : Vector3.back, corners);
                }
            }
            for (var z = PoolSouth; z < PoolNorth; z += tile)
                parts.Signs.Face(new Vector3(PoolWest, -PoolDepth / 2f, z + tile / 2f), Vector3.right, Vector3.up, tile, PoolDepth, new Rect(uv.x, uv.yMax - uv.height * PoolDepth / tile, uv.width, uv.height * PoolDepth / tile));

            const float thick = 0.5f;
            var middleZ = (PoolSouth + PoolNorth) / 2f;
            var width = PoolNorth - PoolSouth;
            parts.Solid(ColliderRole.Floor, new Vector3((PoolWest + PoolSlopeFoot) / 2f, -PoolDepth - thick / 2f, middleZ), Quaternion.identity, new Vector3(PoolSlopeFoot - PoolWest, thick, width));
            var slope = new Vector3(PoolEast - PoolSlopeFoot, PoolDepth, 0f);
            var turn = Quaternion.LookRotation(Vector3.forward, Vector3.Cross(Vector3.forward, slope).normalized);
            parts.Solid(ColliderRole.Floor, new Vector3((PoolEast + PoolSlopeFoot) / 2f, -PoolDepth / 2f, middleZ) - turn * Vector3.up * (thick / 2f), turn, new Vector3(slope.magnitude, thick, width));
            foreach (var side in new[] { -1f, 1f })
                parts.Solid(ColliderRole.Wall, new Vector3((PoolWest + PoolEast) / 2f, -PoolDepth / 2f - thick / 2f, middleZ + side * (width + thick) / 2f), Quaternion.identity, new Vector3(PoolEast - PoolWest, PoolDepth, thick));
            parts.Solid(ColliderRole.Wall, new Vector3(PoolWest - thick / 2f, -PoolDepth / 2f - thick / 2f, middleZ), Quaternion.identity, new Vector3(thick, PoolDepth, width));
        }

        static float DepthAt(float x) => PoolDepth * Mathf.Clamp01((PoolEast - x) / (PoolEast - PoolSlopeFoot));

        static void Entrance(ShellParts parts, FacilityLayout.Area area)
        {
            parts.Threshold(area.OpeningWide);
            parts.WaySigns(area);
        }
    }
}
