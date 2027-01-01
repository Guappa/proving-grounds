using System;
using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using UnityEngine;

namespace TestField.Building
{
    // The walls, floors, ceilings and signs every hall and yard is put together from, each with matching colliders.
    public sealed class ShellParts
    {
        public const float BarrierHeight = 1.06f, BarrierSolid = 0.85f, BarrierThickness = 0.4f;
        internal const float Tile = 2f, PaintedWallHeight = 4f, UpperRow = 2f;
        const float UpperFrom = 0.64f, UpperTo = 0.95f;
        const float SolidThickness = 0.5f, SignThickness = 0.12f;

        public readonly MeshDraft Surfaces = new MeshDraft();
        public readonly MeshDraft Signs = new MeshDraft();
        public readonly MeshDraft Lamps = new MeshDraft();
        // Bare and painted steel, which mirrors the room softly.
        public readonly MeshDraft Metal = new MeshDraft();
        public readonly List<Action<Transform>> Colliders = new List<Action<Transform>>();
        // Placed under one still Rigidbody, which is how the doorway gun knows a surface that takes no doorway.
        public readonly List<Action<Transform>> Refusing = new List<Action<Transform>>();
        public readonly FacilityAtlas Atlas = FacilityAtlas.Load(FacilityAtlas.Facility);
        public readonly FacilityAtlas Site = FacilityAtlas.Load(FacilityAtlas.Site);

        public struct Gap { public float From; public float To; }

        public static Vector3 RightOf(Vector3 normal) => Vector3.Cross(Vector3.up, -normal);

        // `start` is the wall's foot at the viewer's left; openings are measured from there along it.
        public void Wall(Vector3 start, Vector3 normal, float length, float height, params Gap[] openings)
        {
            var right = RightOf(normal);
            var cuts = Steps(length, Tile).Concat(openings.SelectMany(gap => new[] { gap.From, gap.To })).Distinct().OrderBy(cut => cut).ToArray();
            for (var index = 0; index < cuts.Length - 1; index++)
            {
                var from = cuts[index];
                var to = cuts[index + 1];
                var panel = Mathf.Floor(from / Tile + 0.001f);
                var left = from / Tile - panel;
                var share = (to - from) / Tile;
                var middle = start + right * ((from + to) / 2f);
                if (!openings.Any(gap => from >= gap.From - 0.001f && to <= gap.To + 0.001f))
                {
                    var painted = Mathf.Min(height, PaintedWallHeight);
                    Surfaces.Face(middle + Vector3.up * (painted / 2f), normal, Vector3.up, to - from, painted,
                        Atlas.Part(panel % 5 == 3 && share > 0.99f && height > PaintedWallHeight ? "wallVent" : "wallPlain", left, 0f, left + share, painted / PaintedWallHeight));
                }
                for (var foot = PaintedWallHeight; foot < height; foot += UpperRow) UpperPanel(Surfaces, Atlas, middle + Vector3.up * foot, normal, to - from, left);
            }
        }

        // One of the wall's panels above its painted foot. `left` is where in the panel's print it starts.
        internal static void UpperPanel(MeshDraft draft, FacilityAtlas atlas, Vector3 foot, Vector3 normal, float width, float left = 0f) =>
            draft.Face(foot + Vector3.up * (UpperRow / 2f), normal, Vector3.up, width, UpperRow, atlas.Part("wallPlain", left, UpperFrom, left + width / Tile, UpperTo));

        public void SolidWall(Vector3 start, Vector3 normal, float length, float height, params Gap[] openings)
        {
            Wall(start, normal, length, height, openings);
            WallSolids(start, normal, length, height, SolidThickness, openings);
        }

        public void WallSolids(Vector3 start, Vector3 normal, float length, float height, float thickness, params Gap[] openings)
        {
            var edges = new[] { 0f }.Concat(openings.OrderBy(gap => gap.From).SelectMany(gap => new[] { gap.From, gap.To })).Concat(new[] { length }).ToArray();
            for (var index = 0; index < edges.Length; index += 2) SolidStretch(start, normal, thickness, edges[index], edges[index + 1], 0f, height);
            foreach (var gap in openings) SolidStretch(start, normal, thickness, gap.From, gap.To, FacilityLayout.OpeningHeight, height);
        }

        void SolidStretch(Vector3 start, Vector3 normal, float thickness, float from, float to, float low, float high)
        {
            if (to - from < 0.01f) return;
            Solid(ColliderRole.Wall, start + RightOf(normal) * ((from + to) / 2f) - normal * (thickness / 2f) + Vector3.up * ((low + high) / 2f),
                Quaternion.LookRotation(normal), new Vector3(to - from, high - low, thickness));
        }

        public void Solid(ColliderRole role, Vector3 centre, Quaternion turn, Vector3 size) =>
            Colliders.Add(holder => ColliderRoles.AddBox(holder, role, centre, turn, size));

        public void RefusingSolid(ColliderRole role, Vector3 centre, Quaternion turn, Vector3 size) =>
            Refusing.Add(holder => ColliderRoles.AddBox(holder, role, centre, turn, size));

        public void FloorSolid(Rect area) =>
            Solid(ColliderRole.Floor, new Vector3(area.center.x, -SolidThickness / 2f, area.center.y), Quaternion.identity, new Vector3(area.width, SolidThickness, area.height));

        // The arrival hall frames the opening and paints its number; the area adds only the ground under the wall.
        public void Threshold(float width) =>
            FloorSolid(new Rect(-width / 2f, -FacilityLayout.PartitionThickness, width, FacilityLayout.PartitionThickness));

        public void WaySigns(FacilityLayout.Area area)
        {
            const float hallWall = -FacilityLayout.PartitionThickness;
            // The gallery is lower and narrower than the arrival hall.
            float bladeLength = area.InGallery ? 2f : 2.4f, bladeHeight = area.InGallery ? 5.1f : 6.4f;
            var region = area.number > 0 ? "sign" + area.Label : "signGallery";
            // The lecture theatre hangs its own, in its own wood.
            // Between the doorway's frame and the lamps, which hang from 5 m: only the band of the print its words fill.
            if (area.name != MeetingHall.Name) Sign(Site.Part("exitSign", 0f, 0.22f, 1f, 0.78f), DarkOf("exitSign"), new Vector3(0f, 4.55f, 0f), Vector3.forward, new Vector2(2.6f, 0.728f));
            if (area.AtHallEnd) Sign(Site[region], DarkOf(region), new Vector3(0f, 5.7f, hallWall), Vector3.back, new Vector2(5f, 2.5f));
            else Blade(region, new Vector3(area.TowardArrival * (area.OpeningWide / 2f + 0.6f), bladeHeight, hallWall - bladeLength / 2f), new Vector2(bladeLength, bladeLength / 2f));
        }

        // Stands on the wall round `middle`, in the boards' own housing.
        void Sign(Rect front, Rect sides, Vector3 middle, Vector3 normal, Vector2 size)
        {
            var place = Matrix4x4.TRS(middle + normal * SignThickness, Quaternion.LookRotation(-normal), Vector3.one);
            InHousing(place, () => BoardMeshes.Housing(Metal, Vector3.zero, BoardMeshes.Around(size), SignThickness));
            Print(place, front, sides, size);
        }

        // Hangs clear of the wall and is read from both sides.
        void Blade(string region, Vector3 centre, Vector2 size)
        {
            Matrix4x4 Side(Vector3 normal) => Matrix4x4.TRS(centre + normal * (SignThickness / 2f), Quaternion.LookRotation(-normal), Vector3.one);
            InHousing(Side(Vector3.left), () => BoardMeshes.Housing(Metal, Vector3.zero, BoardMeshes.Around(size), SignThickness));
            foreach (var normal in new[] { Vector3.left, Vector3.right }) Print(Side(normal), Site[region], DarkOf(region), size);
        }

        void InHousing(Matrix4x4 place, Action draw)
        {
            Metal.Placement = place;
            draw();
            Metal.Placement = Matrix4x4.identity;
        }

        void Print(Matrix4x4 place, Rect front, Rect sides, Vector2 size)
        {
            Signs.Placement = place;
            BoardMeshes.Face(Signs, Vector3.zero, size, normal => normal == Vector3.back ? front : sides);
            Signs.Placement = Matrix4x4.identity;
        }

        // A strip of a print's own dark ground, clear of its words.
        Rect DarkOf(string region) => Site.Part(region, 0.4f, 0.01f, 0.9f, 0.05f);

        // A low wall filling `area`, in the hall walls' own base and stripe.
        public void Barrier(Rect area)
        {
            Wall(new Vector3(area.xMin, 0f, area.yMin), Vector3.back, area.width, BarrierHeight);
            Wall(new Vector3(area.xMax, 0f, area.yMax), Vector3.forward, area.width, BarrierHeight);
            Wall(new Vector3(area.xMin, 0f, area.yMax), Vector3.left, area.height, BarrierHeight);
            Wall(new Vector3(area.xMax, 0f, area.yMin), Vector3.right, area.height, BarrierHeight);
            var lengthwise = area.width > area.height;
            var steps = Steps(Mathf.Max(area.width, area.height), Tile);
            for (var index = 0; index < steps.Length - 1; index++)
            {
                var middle = (steps[index] + steps[index + 1]) / 2f;
                var length = steps[index + 1] - steps[index];
                var spot = lengthwise ? new Vector3(area.xMin + middle, BarrierHeight, area.center.y) : new Vector3(area.center.x, BarrierHeight, area.yMin + middle);
                Surfaces.Face(spot, Vector3.up, lengthwise ? Vector3.forward : Vector3.right, length, BarrierThickness, Atlas["amber"]);
            }
            // Under its top, because a player hops 1.06 m at best and the grass outside lies lower than the yard.
            Solid(ColliderRole.Wall, new Vector3(area.center.x, BarrierSolid / 2f, area.center.y), Quaternion.identity, new Vector3(area.width, BarrierSolid, area.height));
        }

        public static float[] Steps(float length, float step) =>
            Enumerable.Range(0, Mathf.CeilToInt(length / step - 0.001f)).Select(index => index * step).Concat(new[] { length }).ToArray();
    }
}
