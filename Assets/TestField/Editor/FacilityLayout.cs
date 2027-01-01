using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // Every area's place and size, read from the table the sign painter also reads. North is +Z.
    public static class FacilityLayout
    {
        public const string Path = "Assets/TestField/FacilityLayout.json";
        public const float HallWest = -11.8f, HallEast = 11.8f, HallSouth = -35f, HallNorth = 68.8f, HallHeight = 9.4f;
        public const float OpeningWidth = 6f, OpeningHeight = 4f, PartitionThickness = 0.2f;
        public const float BuildingWest = -37f, BuildingEast = 37f, BuildingSouth = -14f, BuildingNorth = HallNorth + PartitionThickness, BuildingHeight = 10f;
        // The gallery's outer wall faces, where its rooms begin.
        public const float GallerySouth = -22f, GalleryNorth = -14f;
        public const float WingEast = 61f, WingSouth = -1f, WingNorth = 17f;

        [Serializable]
        public sealed class Area
        {
            public int number;
            public string name;
            public string group;
            public string side;
            public float along;
            public float width;
            public float depth;
            public float height;
            // How wide its way in is; none for the usual width.
            public float opening;
            public string purpose;
            // What is ready to try there; none while nothing is.
            public string status;
            // Observation windows in the wall toward the hall, from x to y along the area's own X.
            public Vector2[] windows;

            public string Label => number.ToString("00");
            public bool Outdoors => side == "north";
            public bool AtHallEnd => Outdoors || side == "south";
            public bool InGallery => side == "gallerySouth" || side == "galleryNorth";
            public float OpeningWide => opening > 0f ? opening : OpeningWidth;
            // The showcase rooms stand wall to wall with their neighbours, so nothing solid may reach further out than half a wall.
            public float SolidBehindWalls => number > 10 ? PartitionThickness / 2f : 0.5f;

            // An area is built in its own frame: its opening's middle at zero, the way in along +Z.
            public Vector3 Origin =>
                Outdoors ? new Vector3(along, 0f, HallNorth + PartitionThickness)
                : side == "south" ? new Vector3(along, 0f, HallSouth - PartitionThickness)
                : side == "gallerySouth" ? new Vector3(along, 0f, GallerySouth)
                : side == "galleryNorth" ? new Vector3(along, 0f, GalleryNorth)
                : side == "west" ? new Vector3(HallWest - PartitionThickness, 0f, along)
                : new Vector3(HallEast + PartitionThickness, 0f, along);

            public Quaternion Turn => Quaternion.Euler(0f, Outdoors || side == "galleryNorth" ? 0f : side == "gallerySouth" || side == "south" ? 180f : side == "west" ? -90f : 90f, 0f);

            // Which way along the area's own X players come from: the hall's south, or the gallery's way in.
            public float TowardArrival => side == "west" || side == "gallerySouth" ? -1f : 1f;
        }

        [Serializable] sealed class Table { public Area[] areas; public Area gallery; }

        static Table Read() => JsonUtility.FromJson<Table>(File.ReadAllText(Path));

        public static Area[] Load() => Read().areas;

        // The hall the showcase rooms open into. It is built like an area and has no number.
        public static Area Gallery() => Read().gallery;

        public static Area Find(int number) => Load().Single(area => area.number == number);
    }
}
