using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Where the oaks, bushes and stones stand. Every far shape is the simplest look of an oak that stands there in full.
    static class LandPlants
    {
        public struct Oak { public Vector3 Foot; public float Turn, Size; public int Kind; }
        public struct Bush { public Vector3 Foot; public float Turn, Size; }
        public struct Stone { public string Model; public Vector3 Foot; public float Turn, Size, Sunk; }

        // The patch of ground a stone covers: half its width and depth, and how high it stands over it.
        public struct Footprint { public Vector2 Middle, Half; public Quaternion Unturn; public float Height; }

        public const int FarSectors = 8;
        const string Models = LandBuilder.Folder + "/Models/";
        const int Groves = 62, LoneOaks = 40, Bushes = 44, BoulderHeaps = 9, LandmarkBoulders = 6, Pebbles = 46;
        const float FurthestGrove = 300f, OakFromHalls = 13f, OakFromYards = 8f, OakSpacing = 5.2f, CrownMiddle = 5f, OakSunk = 0.12f;
        // How far an oak's roots spread and reach below its foot, before its size.
        const float RootsWide = 0.92f, RootsDeep = 0.22f;
        // A pile of great boulders to find the way by, in view over the track's wall.
        static readonly Vector2 Landmark = new Vector2(66f, 184f);
        const float LandmarkClear = 13f;

        // Far from the building the ground is drawn in faces so wide that they pass metres above or below LandShape.Height.
        static Vector3 OnDrawn(Collider ground, float x, float z) =>
            ground.Raycast(new Ray(new Vector3(x, 300f, z), Vector3.down), out var hit, 400f) ? hit.point : LandShape.OnLand(x, z);

        // Deep enough that the roots reach into the ground on the downhill side too.
        static Vector3 OakFoot(Collider ground, Vector2 spot, float size)
        {
            var foot = OnDrawn(ground, spot.x, spot.y);
            var lowest = Enumerable.Range(0, 12).Select(step => spot + new Vector2(Mathf.Cos(step * Mathf.PI / 6f), Mathf.Sin(step * Mathf.PI / 6f)) * (RootsWide * size)).Min(edge => OnDrawn(ground, edge.x, edge.y).y);
            foot.y = Mathf.Min(foot.y - OakSunk, lowest + RootsDeep * size - 0.03f);
            return foot;
        }

        public static Oak[] Oaks(Collider ground)
        {
            var dice = new System.Random(41);
            var oaks = new List<Oak>();
            for (var grove = 0; grove < Groves; grove++)
            {
                var middle = Spot(dice);
                var trees = dice.Next(5, 13);
                for (var tree = 0; tree < trees; tree++)
                {
                    var turn = tree * 2.4f + LandShape.Roll(dice, -0.5f, 0.5f);
                    var away = 4.4f * Mathf.Sqrt(tree + 0.3f) * LandShape.Roll(dice, 0.85f, 1.2f);
                    Plant(middle + new Vector2(Mathf.Cos(turn) * 1.35f, Mathf.Sin(turn)) * away, 1.18f - 0.3f * tree / trees);
                }
            }
            for (var lone = 0; lone < LoneOaks; lone++) Plant(Spot(dice), 1.05f);
            return oaks.ToArray();

            void Plant(Vector2 spot, float usualSize)
            {
                var size = usualSize * LandShape.Roll(dice, 0.88f, 1.12f);
                var oak = new Oak { Foot = OakFoot(ground, spot, size), Turn = LandShape.Roll(dice, 0f, 360f), Size = size, Kind = dice.Next(3) };
                if (LandShape.FromHalls(spot.x, spot.y) < OakFromHalls || LandShape.FromBuilding(spot.x, spot.y) < OakFromYards) return;
                if (Vector2.Distance(spot, Landmark) < LandmarkClear) return;
                if (oaks.Any(other => new Vector2(other.Foot.x - spot.x, other.Foot.z - spot.y).sqrMagnitude < OakSpacing * OakSpacing)) return;
                oaks.Add(oak);
            }
        }

        // Nearer spots come up more often than far ones.
        static Vector2 Spot(System.Random dice)
        {
            while (true)
            {
                var out01 = Mathf.Pow((float)dice.NextDouble(), 1.25f);
                var way = LandShape.Roll(dice, 0f, 2f * Mathf.PI);
                var spot = LandShape.Plot.center + new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * Mathf.Lerp(60f, FurthestGrove + 100f, out01);
                var away = LandShape.FromBuilding(spot.x, spot.y);
                if (away > OakFromHalls && away < FurthestGrove) return spot;
            }
        }

        static Mesh MeshOf(string model, string part) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Models}{model}.fbx").OfType<Mesh>().First(mesh => mesh.name == part);

        // One mesh for each way from the building, so what stands behind a player or a wall isn't drawn.
        static Mesh[] BySector<T>(string name, IEnumerable<T> things, System.Func<T, Vector3> footOf, System.Action<LandMesh, T> add) => Enumerable.Range(0, FarSectors).Select(sector =>
        {
            var draft = new LandMesh();
            foreach (var thing in things.Where(thing => SectorOf(footOf(thing)) == sector)) add(draft, thing);
            return draft.Save($"{name} {sector + 1}");
        }).ToArray();

        public static Mesh[] FarOaks(Oak[] oaks) => BySector("Far oaks", oaks, oak => oak.Foot, (draft, oak) =>
            draft.Copy(MeshOf("OakFar", "Oak" + "ABC"[oak.Kind] + "_Far"), Matrix4x4.TRS(oak.Foot, Quaternion.Euler(0f, oak.Turn, 0f), Vector3.one * oak.Size), oak.Foot + Vector3.up * (CrownMiddle * oak.Size), OakHeights[oak.Kind] * oak.Size));

        // Each model's LODGroup size.
        static readonly float[] OakHeights = { 9.23f, 8.32f, 11.15f };
        const float BushHeight = 1.25f, BushSunk = 0.04f;

        static int SectorOf(Vector3 spot) =>
            Mathf.FloorToInt((Mathf.Atan2(spot.z - LandShape.Plot.center.y, spot.x - LandShape.Plot.center.x) / (2f * Mathf.PI) + 1f) % 1f * FarSectors);

        public static Bush[] AllBushes(Oak[] oaks, Collider ground)
        {
            var dice = new System.Random(19);
            var bushes = new List<Bush>();
            var edgeOaks = oaks.Where(oak => LandShape.FromBuilding(oak.Foot.x, oak.Foot.z) < 60f).ToArray();
            while (bushes.Count < Bushes)
            {
                var spot = bushes.Count % 2 == 0 ? BesideWall(dice) : BesideOak(dice, edgeOaks[dice.Next(edgeOaks.Length)]);
                if (LandShape.FromBuilding(spot.x, spot.y) < 1.5f) continue;
                var size = LandShape.Roll(dice, 0.75f, 1.3f);
                bushes.Add(new Bush { Foot = OnDrawn(ground, spot.x, spot.y) + Vector3.down * (BushSunk * size), Turn = LandShape.Roll(dice, 0f, 360f), Size = size });
            }
            return bushes.ToArray();
        }

        public static Mesh[] BushMeshes(Bush[] bushes)
        {
            var model = MeshOf("BushCards", "Bush_LOD1");
            return BySector("Bushes", bushes, bush => bush.Foot, (draft, bush) =>
                draft.Copy(model, Matrix4x4.TRS(bush.Foot, Quaternion.Euler(0f, bush.Turn, 0f), Vector3.one * bush.Size), bush.Foot, BushHeight * bush.Size));
        }

        static Vector2 BesideWall(System.Random dice)
        {
            while (true)
            {
                var spot = new Vector2(LandShape.Roll(dice, LandShape.Plot.xMin, LandShape.Plot.xMax), LandShape.Roll(dice, LandShape.Plot.yMin, LandShape.Plot.yMax));
                var away = LandShape.FromBuilding(spot.x, spot.y);
                if (away > 1.5f && away < 4f) return spot;
            }
        }

        static Vector2 BesideOak(System.Random dice, Oak oak)
        {
            var way = LandShape.Roll(dice, 0f, 2f * Mathf.PI);
            return new Vector2(oak.Foot.x + Mathf.Cos(way) * 2.6f, oak.Foot.z + Mathf.Sin(way) * 2.6f);
        }

        public static Stone[] Stones(Oak[] oaks, Collider ground)
        {
            var dice = new System.Random(5);
            var stones = new List<Stone>();
            for (var great = 0; great < LandmarkBoulders; great++)
                Add(great % 2 == 0 ? "BoulderA" : "BoulderB", great == 0 ? Landmark : Landmark + Aside(dice, LandShape.Roll(dice, 3f, 5.5f)), great == 0 ? 4.4f : LandShape.Roll(dice, 2f, 3.6f));
            for (var heap = 0; heap < BoulderHeaps; heap++)
            {
                var middle = Clear(dice);
                Add(dice.Next(2) == 0 ? "BoulderA" : "BoulderB", middle, LandShape.Roll(dice, 1.1f, 2f));
                Add("BoulderB", middle + Aside(dice, 1.9f), LandShape.Roll(dice, 0.7f, 1.1f));
                for (var small = 0; small < 3; small++) Add("StoneA", middle + Aside(dice, 2.6f), LandShape.Roll(dice, 0.7f, 1.5f));
            }
            for (var pebble = 0; pebble < Pebbles; pebble++) Add(dice.Next(2) == 0 ? "StoneA" : "StoneB", BesideWall(dice), LandShape.Roll(dice, 0.35f, 0.9f));
            return stones.ToArray();

            void Add(string model, Vector2 spot, float size)
            {
                if (LandShape.FromBuilding(spot.x, spot.y) < 1f) return;
                stones.Add(new Stone { Model = model, Foot = OnDrawn(ground, spot.x, spot.y), Turn = LandShape.Roll(dice, 0f, 360f), Size = size, Sunk = 0.36f });
            }

            Vector2 Clear(System.Random roll)
            {
                while (true)
                {
                    var spot = Spot(roll);
                    if (LandShape.FromBuilding(spot.x, spot.y) < 110f && oaks.All(oak => new Vector2(oak.Foot.x - spot.x, oak.Foot.z - spot.y).magnitude > 4f)) return spot;
                }
            }
        }

        static Vector2 Aside(System.Random dice, float metres)
        {
            var way = LandShape.Roll(dice, 0f, 2f * Mathf.PI);
            return new Vector2(Mathf.Cos(way), Mathf.Sin(way)) * metres;
        }

        public static Footprint[] Footprints(Stone[] stones) => stones.Select(stone =>
        {
            var bounds = MeshOf(stone.Model, stone.Model).bounds;
            var turn = Quaternion.Euler(0f, stone.Turn, 0f);
            var middle = stone.Foot + turn * new Vector3(bounds.center.x, 0f, bounds.center.z) * stone.Size;
            return new Footprint { Middle = new Vector2(middle.x, middle.z), Half = new Vector2(bounds.extents.x, bounds.extents.z) * stone.Size, Unturn = Quaternion.Inverse(turn), Height = bounds.size.y * (1f - stone.Sunk) * stone.Size };
        }).ToArray();

        public static LandMesh Merge(IEnumerable<Stone> stones)
        {
            var draft = new LandMesh();
            foreach (var stone in stones) AddStone(draft, stone);
            return draft;
        }

        public static Mesh[] StoneMeshes(Stone[] stones) => BySector("Stones", stones, stone => stone.Foot, AddStone);

        static void AddStone(LandMesh draft, Stone stone)
        {
            var mesh = MeshOf(stone.Model, stone.Model);
            var lean = Quaternion.FromToRotation(Vector3.up, LandShape.Normal(stone.Foot.x, stone.Foot.z));
            var sunk = mesh.bounds.min.y + mesh.bounds.size.y * stone.Sunk;
            draft.Copy(mesh, Matrix4x4.TRS(stone.Foot, lean * Quaternion.Euler(0f, stone.Turn, 0f), Vector3.one * stone.Size) * Matrix4x4.Translate(Vector3.down * sunk), stone.Foot);
        }
    }
}
