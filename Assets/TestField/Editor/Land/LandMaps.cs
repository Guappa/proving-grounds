using System.IO;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // The pictures the ground and the grass read: colours and tree shade over all the land, wear, grass and shade near the building,
    // and the height of the ground for the grass to stand on.
    static class LandMaps
    {
        public const string LandPath = LandBuilder.Folder + "/Textures/LandColours.png", NearPath = LandBuilder.Folder + "/Textures/NearBuilding.png", HeightPath = LandBuilder.Folder + "/Textures/LandHeight.asset";
        // The shaders read the maps with the same numbers.
        public const float LandSize = 1700f, NearSize = 320f;
        // The grass reads exact heights, which no compressed picture keeps.
        const int Side = 1024, HeightSide = 1000;
        const float ClearOfWalls = 0.3f, CrownHeight = 4.9f, CrownRadius = 2.9f, FarthestShade = 40f, UsualTuft = 0.62f;
        // The mean linear colours of Grass.png, and what the land's patches turn it to.
        static readonly Color Grass = new Color(0.1432f, 0.1813f, 0.033f), Dry = new Color(0.215f, 0.198f, 0.062f), Lush = new Color(0.092f, 0.142f, 0.026f), Heath = new Color(0.105f, 0.112f, 0.042f),
            Straw = new Color(0.33f, 0.27f, 0.095f), Hollow = new Color(0.05f, 0.092f, 0.022f);

        public static Vector4 Frame(float size) => new Vector4(LandShape.Plot.center.x, LandShape.Plot.center.y, 1f / size, 0f);

        public static void Paint(LandPlants.Oak[] oaks, LandPlants.Bush[] bushes, LandPlants.Footprint[] stones, Vector3 toSun)
        {
            var shade = TreeShade(oaks, LandSize, toSun);
            SavePicture(LandPath, LandSize, (x, z, index) =>
            {
                var colour = ColourAt(x, z).gamma;
                colour.a = shade[index] * StoneShade(stones, x, z, toSun);
                return colour;
            });
            var lawn = new LandLawn();
            var nearShade = TreeShade(oaks, NearSize, toSun);
            var trunks = oaks.Where(oak => LandShape.FromBuilding(oak.Foot.x, oak.Foot.z) < NearSize / 2f).ToArray();
            SavePicture(NearPath, NearSize, (x, z, index) =>
            {
                var fromBuilding = LandShape.FromBuilding(x, z);
                var ragged = 0.55f * LandShape.Wave(x, z, 0.7f, 5f) + 0.3f * LandShape.Wave(x, z, 2.1f, 9f);
                var worn = 0.85f * (1f - LandShape.Smooth(0.1f, 1.5f, fromBuilding + ragged));
                worn = Mathf.Max(worn, 0.75f * LandShape.Smooth(0.72f, 0.92f, LandShape.Wave(x, z, 0.085f, 71f) + 0.25f * ragged));
                foreach (var oak in trunks)
                {
                    float aside = x - oak.Foot.x, along = z - oak.Foot.z;
                    if (aside * aside + along * along > 9f) continue;
                    worn = Mathf.Max(worn, 0.75f * (1f - LandShape.Smooth(0.3f, 1.9f, Mathf.Sqrt(aside * aside + along * along) + 0.6f * ragged)));
                }
                var edge = NearSize / 2f - Mathf.Max(Mathf.Abs(x - LandShape.Plot.center.x), Mathf.Abs(z - LandShape.Plot.center.y));
                var inside = LandShape.Smooth(0f, 12f, edge);
                worn *= inside;
                var tuft = Mathf.Lerp(UsualTuft, Mathf.Clamp01(UsualTuft + 0.5f * LandShape.Wave(x, z, 0.12f, 43f) + 0.2f * ragged) * (1f - 0.9f * worn), inside);
                if (fromBuilding < ClearOfWalls) tuft = lawn.Tuft(x, z);
                return new Color(worn, tuft, nearShade[index] * BushShade(bushes, x, z, toSun) * StoneShade(stones, x, z, toSun) * (fromBuilding < FarthestShade ? SolidShade(x, z, toSun) : 1f), 1f);
            });
        }

        // Read from the solid itself, so a tuft stands on the very ground a player walks on.
        public static Texture2D MeasureHeight(Collider ground)
        {
            var heights = new ushort[HeightSide * HeightSide];
            for (var row = 0; row < HeightSide; row++)
                for (var column = 0; column < HeightSide; column++)
                {
                    var spot = SpotOf(column, row, LandSize, HeightSide);
                    var ray = new Ray(new Vector3(spot.x, 300f, spot.y), Vector3.down);
                    heights[row * HeightSide + column] = Mathf.FloatToHalf(ground.Raycast(ray, out var hit, 400f) ? hit.point.y : LandLawn.IsYard(spot.x, spot.y) ? 0f : LandShape.Foot);
                }
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(HeightPath);
            var isNew = map == null;
            if (isNew) map = new Texture2D(HeightSide, HeightSide, TextureFormat.RHalf, false, true);
            else if (map.width != HeightSide) map.Reinitialize(HeightSide, HeightSide, TextureFormat.RHalf, false);
            map.wrapMode = TextureWrapMode.Clamp;
            map.filterMode = FilterMode.Bilinear;
            map.SetPixelData(heights, 0);
            map.Apply(false, false);
            if (isNew) AssetDatabase.CreateAsset(map, HeightPath);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssetIfDirty(map);
            return map;
        }

        static Vector2 SpotOf(int column, int row, float size, int side = Side) => LandShape.Plot.center + new Vector2((column + 0.5f) / side - 0.5f, (row + 0.5f) / side - 0.5f) * size;

        static Color ColourAt(float x, float z)
        {
            float broad = LandShape.Wave(x, z, 0.0095f, 23f), middle = LandShape.Wave(x, z, 0.031f, 83f), fine = LandShape.Wave(x, z, 0.11f, 41f);
            var mix = 0.6f * broad + 0.5f * middle + 0.35f * fine;
            var colour = mix > 0f ? Color.Lerp(Grass, Dry, LandShape.Smooth(0.05f, 0.75f, mix)) : Color.Lerp(Grass, Lush, LandShape.Smooth(0.05f, 0.75f, -mix));
            var high = LandShape.Smooth(110f, 300f, LandShape.FromBuilding(x, z));
            // The lawn and the ground at the walls wear the grass picture's own colour.
            colour = Color.Lerp(Grass, colour, LandShape.Smooth(0f, 8f, LandShape.FromBuilding(x, z)));
            // Whole slopes differ, as the haze takes the smaller patches away.
            var slope = LandShape.Wave(x, z, 0.0062f, 59f) + 0.3f * middle;
            var beyond = LandShape.Smooth(35f, 150f, LandShape.FromBuilding(x, z));
            colour = Color.Lerp(colour, slope > 0f ? Straw : Hollow, 0.75f * beyond * LandShape.Smooth(0.08f, 0.6f, Mathf.Abs(slope)));
            return Color.Lerp(colour, Heath, 0.7f * high * LandShape.Smooth(-0.15f, 0.5f, 0.7f * LandShape.Wave(x, z, 0.014f, 11f) + 0.45f * fine));
        }

        // Light left under the crowns, painted where the sun throws them.
        static float[] TreeShade(LandPlants.Oak[] oaks, float size, Vector3 toSun)
        {
            var light = Enumerable.Repeat(1f, Side * Side).ToArray();
            var perMetre = Side / size;
            foreach (var oak in oaks)
            {
                var height = CrownHeight * oak.Size;
                var middle = new Vector2(oak.Foot.x, oak.Foot.z) - new Vector2(toSun.x, toSun.z) / toSun.y * height - LandShape.Plot.center;
                var way = new Vector2(toSun.x, toSun.z).normalized;
                float across = CrownRadius * oak.Size, along = across / toSun.y * 1.05f, reach = along * 1.35f;
                int fromColumn = Pixel(middle.x - reach), toColumn = Pixel(middle.x + reach), fromRow = Pixel(middle.y - reach), toRow = Pixel(middle.y + reach);
                for (var row = Mathf.Max(0, fromRow); row <= Mathf.Min(Side - 1, toRow); row++)
                    for (var column = Mathf.Max(0, fromColumn); column <= Mathf.Min(Side - 1, toColumn); column++)
                    {
                        var spot = new Vector2((column + 0.5f) / perMetre - size / 2f, (row + 0.5f) / perMetre - size / 2f) - middle;
                        float x = spot.x + middle.x, z = spot.y + middle.y;
                        var out01 = new Vector2(Vector2.Dot(spot, way) / along, (spot.x * way.y - spot.y * way.x) / across).magnitude + 0.22f * LandShape.Wave(x, z, 0.9f, 7f) + 0.12f * LandShape.Wave(x, z, 2.4f, 19f);
                        light[row * Side + column] *= 1f - 0.82f * (1f - LandShape.Smooth(0.72f, 1.12f, out01));
                    }
            }
            return light;

            int Pixel(float metres) => Mathf.FloorToInt((metres + size / 2f) * perMetre);
        }

        // Deepest under the bush itself, and drawn out the way the sun throws it.
        static float BushShade(LandPlants.Bush[] bushes, float x, float z, Vector3 toSun)
        {
            var light = 1f;
            foreach (var bush in bushes)
            {
                var spot = new Vector2(x - bush.Foot.x, z - bush.Foot.z) / bush.Size;
                if (spot.sqrMagnitude > 9f) continue;
                var thrown = spot + new Vector2(toSun.x, toSun.z) / toSun.y * 0.3f;
                var ragged = 0.15f * LandShape.Wave(x, z, 2.4f, 19f);
                light *= 1f - 0.75f * Mathf.Max(1f - LandShape.Smooth(0.45f, 1.15f, spot.magnitude + ragged), 1f - LandShape.Smooth(0.6f, 1.2f, thrown.magnitude + ragged));
            }
            return light;
        }

        // Deepest where the stone meets the ground, and drawn out by its height the way the sun throws it.
        static float StoneShade(LandPlants.Footprint[] stones, float x, float z, Vector3 toSun)
        {
            var light = 1f;
            var ragged = 0f;
            foreach (var stone in stones)
            {
                var spot = new Vector2(x, z) - stone.Middle;
                var reach = 1.6f * Mathf.Max(stone.Half.x, stone.Half.y) + stone.Height;
                if (spot.sqrMagnitude > reach * reach) continue;
                if (ragged == 0f) ragged = 0.08f * LandShape.Wave(x, z, 2.4f, 19f);
                var thrown = spot + new Vector2(toSun.x, toSun.z) / toSun.y * stone.Height * 0.6f;
                light *= 1f - 0.72f * Mathf.Max(1f - LandShape.Smooth(0.85f, 1.3f, Outward(stone, spot) + ragged), 1f - LandShape.Smooth(0.8f, 1.15f, Outward(stone, thrown) + ragged));
            }
            return light;
        }

        // 1 at the edge of the ellipse the stone stands on.
        static float Outward(LandPlants.Footprint stone, Vector2 spot)
        {
            var own = stone.Unturn * new Vector3(spot.x, 0f, spot.y);
            return new Vector2(own.x / stone.Half.x, own.z / stone.Half.y).magnitude;
        }

        // The building's and the yards' own shadows, from four spots in each pixel.
        static float SolidShade(float x, float z, Vector3 toSun)
        {
            const float step = NearSize / Side / 4f;
            var solids = 1 << ColliderRoles.LayerOf(ColliderRole.Wall) | 1 << ColliderRoles.LayerOf(ColliderRole.Floor);
            var lit = 0;
            foreach (var aside in new[] { -step, step })
                foreach (var along in new[] { -step, step })
                {
                    var from = LandShape.OnLand(x + aside, z + along) + Vector3.up * 0.1f;
                    if (!Physics.Raycast(from, toSun, out var hit, FarthestShade, solids, QueryTriggerInteraction.Ignore) || hit.rigidbody != null || hit.transform.root.name == LandBuilder.RootName) lit++;
                }
            return lit / 4f;
        }

        static void SavePicture(string path, float size, System.Func<float, float, int, Color> colourAt)
        {
            var picture = new Texture2D(Side, Side, TextureFormat.RGBA32, false);
            var pixels = new Color32[Side * Side];
            for (var row = 0; row < Side; row++)
                for (var column = 0; column < Side; column++)
                {
                    var spot = SpotOf(column, row, size);
                    pixels[row * Side + column] = colourAt(spot.x, spot.y, row * Side + column);
                }
            picture.SetPixels32(pixels);
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(path);
        }
    }
}
