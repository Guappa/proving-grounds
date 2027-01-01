using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // The vehicle yard's lawn, read from the yard's own mesh: short tufts on its grass, none at its edges or where something stands.
    sealed class LandLawn
    {
        // How far over the floor a thing may hang and still have no grass under it.
        const float Mown = 0.3f, FromEdge = 0.35f, FromThings = 0.3f, LowestThing = 0.4f, Cell = 0.25f;
        const int TransparentQueue = 2500;
        const string YardMesh = "Assets/TestField/Meshes/Area09VehiclesSigns.asset";
        static readonly string[] StandOnLawn = { "ToyTrain", "CartTrial" };
        static readonly Vector2[] Around = { Vector2.zero, Vector2.left, Vector2.right, Vector2.up, Vector2.down };
        static readonly Rect Yard = SiteMeshes.YardFootprint();

        readonly bool[,] isGrass = new bool[Mathf.CeilToInt(Yard.width / Cell), Mathf.CeilToInt(Yard.height / Cell)];
        readonly Vector3[] things;

        public LandLawn()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(YardMesh);
            var lawn = FacilityAtlas.Load(FacilityAtlas.Site)["grass"];
            var origin = FacilityLayout.Find(9).Origin;
            Vector3[] points = mesh.vertices;
            Vector2[] picture = mesh.uv;
            var corners = mesh.triangles;
            for (var index = 0; index < corners.Length; index += 3)
            {
                int a = corners[index], b = corners[index + 1], c = corners[index + 2];
                if (lawn.Contains((picture[a] + picture[b] + picture[c]) / 3f)) Mark(Flat(points[a] + origin), Flat(points[b] + origin), Flat(points[c] + origin));
            }
            things = StandOnLawn.SelectMany(root => GameObject.Find(root).GetComponentsInChildren<MeshRenderer>())
                .Where(piece => piece.sharedMaterial.renderQueue <= TransparentQueue && piece.bounds.min.y < LowestThing)
                .Select(piece => new Vector3(piece.bounds.center.x, piece.bounds.center.z, Mathf.Max(piece.bounds.extents.x, piece.bounds.extents.z) + FromThings)).ToArray();
        }

        public static bool IsYard(float x, float z) => Yard.Contains(new Vector2(x, z));

        public float Tuft(float x, float z)
        {
            var spot = new Vector2(x, z);
            if (!Around.All(way => IsGrass(spot + way * FromEdge))) return 0f;
            return things.Any(thing => (new Vector2(thing.x, thing.y) - spot).sqrMagnitude < thing.z * thing.z) ? 0f : Mown;
        }

        bool IsGrass(Vector2 spot) => Yard.Contains(spot) && isGrass[Mathf.FloorToInt((spot.x - Yard.xMin) / Cell), Mathf.FloorToInt((spot.y - Yard.yMin) / Cell)];

        void Mark(Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 low = Vector2.Min(a, Vector2.Min(b, c)) - Yard.min, high = Vector2.Max(a, Vector2.Max(b, c)) - Yard.min;
            for (var column = Mathf.Max(0, Mathf.FloorToInt(low.x / Cell)); column < Mathf.Min(isGrass.GetLength(0), Mathf.CeilToInt(high.x / Cell)); column++)
                for (var row = Mathf.Max(0, Mathf.FloorToInt(low.y / Cell)); row < Mathf.Min(isGrass.GetLength(1), Mathf.CeilToInt(high.y / Cell)); row++)
                {
                    var spot = Yard.min + new Vector2(column + 0.5f, row + 0.5f) * Cell;
                    float ab = Side(a, b, spot), bc = Side(b, c, spot), ca = Side(c, a, spot);
                    if (ab >= 0f && bc >= 0f && ca >= 0f || ab <= 0f && bc <= 0f && ca <= 0f) isGrass[column, row] = true;
                }
        }

        static float Side(Vector2 from, Vector2 to, Vector2 spot) => (to.x - from.x) * (spot.y - from.y) - (to.y - from.y) * (spot.x - from.x);

        static Vector2 Flat(Vector3 point) => new Vector2(point.x, point.z);
    }
}
