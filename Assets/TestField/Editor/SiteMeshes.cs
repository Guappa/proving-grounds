using System.Linq;
using AltspaceVRKit.SceneColliders;
using UnityEngine;

namespace TestField.Building
{
    // Everything outside the halls and yards: the building's outer walls and roof, and the sky.
    public static class SiteMeshes
    {
        public const string SkyPath = "Assets/TestField/Textures/FacilitySky.jpg";
        const float DomeRadius = 700f;
        // How far from straight up the painted sky reaches; tools/sky_texture.py paints with the same number.
        const float SkyRimAngle = 102f;

        public static ShellParts Exterior()
        {
            const float height = FacilityLayout.BuildingHeight, half = FacilityLayout.OpeningWidth / 2f;
            var parts = new ShellParts();
            var doors = FacilityLayout.Load().Where(area => area.Outdoors).ToArray();
            foreach (var side in FacilityPlan.Sides(FacilityPlan.Halls))
            {
                var gaps = side.Normal != Vector3.forward || side.Start.z < FacilityLayout.BuildingNorth ? System.Array.Empty<ShellParts.Gap>()
                    : doors.Select(area => new ShellParts.Gap { From = side.Start.x - area.along - half, To = side.Start.x - area.along + half }).ToArray();
                parts.SolidWall(side.Start, side.Normal, side.Length, height, gaps);
            }
            foreach (var roof in FacilityPlan.Disjoint(FacilityPlan.Halls))
                parts.Solid(ColliderRole.Floor, new Vector3(roof.center.x, height - 0.25f, roof.center.y), Quaternion.identity, new Vector3(roof.width, 0.5f, roof.height));
            return parts;
        }

        // Open over the arrival hall's rooflights, whose kerbs come up through it.
        public static MeshDraft Roof()
        {
            var slate = FacilityAtlas.Load(FacilityAtlas.Facility)["slate"];
            var draft = new MeshDraft();
            var solid = HallShells.Rooflights().Aggregate(FacilityPlan.Disjoint(FacilityPlan.Halls).AsEnumerable(), (rects, hole) => rects.SelectMany(rect => HallParts.Without(rect, hole)).ToArray());
            foreach (var rect in solid)
                draft.Face(new Vector3(rect.center.x, FacilityLayout.BuildingHeight, rect.center.y), Vector3.up, Vector3.forward, rect.width, rect.height, slate);
            return draft;
        }

        public static Rect[] Footprints()
        {
            var terrace = FacilityLayout.Find(10).Origin;
            return FacilityPlan.Halls.Concat(new[] { YardFootprint(), Moved(YardShells.Terrace, terrace), Moved(YardShells.Join, terrace) }).ToArray();
        }

        public static Rect YardFootprint() => Moved(YardShells.Yard, FacilityLayout.Find(9).Origin);

        static Rect Moved(Rect rect, Vector3 by) => new Rect(rect.x + by.x, rect.y + by.z, rect.width, rect.height);

        public static MeshDraft Sky()
        {
            var draft = new MeshDraft();
            draft.SkyDome(DomeRadius, 40, 10, SkyRimAngle);
            return draft;
        }
    }
}
