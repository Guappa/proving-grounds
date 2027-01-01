using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // The outlines of the loose props seen from all round, one picture for all of them. Each prop has a block of views, spread
    // over half a sphere (the other half sees the same outline); ContactShadow.shader blends the three nearest to straight down.
    // The views run row by row through the picture, block after block, so none of its space is lost beside a block.
    // Red is the distance to the outline, green and blue how far the prop reaches along the view and against it.
    static class ShadowViews
    {
        // The same three numbers stand in ContactShadow.shader.
        const int Views = 13, Tile = 28, Across = FacilityTextureImport.LargestSide / Tile;
        const int Block = Views * Tile, Side = Across * Tile, Most = Across * Across / (Views * Views), Finer = 3;
        // How far round a spot its height is taken, in texels, and how much wider for each texel past the outline.
        const float Narrowest = 1.2f, WidensBy = 0.8f;
        // The nearest height alone counts only where a thin piece has no other near.
        const float Alone = 0.01f;
        const string Path = "Assets/TestField/Textures/ShadowViews.png";

        // The shader counts texels, so the picture may never be scaled down to fit a device.
        public static void NeedRoomFor(int block)
        {
            if (block >= Most) throw new System.InvalidOperationException($"{Path} holds the outlines of {Most} loose props and is full at {Side} px, the most Quest should load. Run Tools > Test Field > Lay Contact Shadows Again, which drops the outlines nothing uses. If it stops here too, give props of the same shape one mesh, or make Tile smaller here and in ContactShadow.shader.");
        }

        public static Color32[] Of(Vector3[] points, Vector3 middle, float radius)
        {
            var block = new Color32[Block * Block];
            Parallel.For(0, Views * Views, view => Draw(block, view % Views, view / Views, points, middle, radius));
            return block;
        }

        static void Draw(Color32[] block, int column, int row, Vector3[] points, Vector3 middle, float radius)
        {
            var along = Direction(column, row);
            var right = Vector3.Cross(Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up, along).normalized;
            var up = Vector3.Cross(along, right);
            var seen = new Vector3[points.Length];
            var behind = new Vector3[points.Length];
            for (var index = 0; index < points.Length; index++)
            {
                var from = points[index] - middle;
                seen[index] = new Vector3(Vector3.Dot(from, right), Vector3.Dot(from, up), -Vector3.Dot(from, along));
                behind[index] = new Vector3(seen[index].x, seen[index].y, -seen[index].z);
            }
            const int pixels = Tile * Finer;
            float[] front = Silhouette.Undersides(seen, radius, pixels), back = Silhouette.Undersides(behind, radius, pixels);
            var distances = Silhouette.Distances(front, 2f * radius / pixels, out var covered);
            var spots = Enumerable.Range(0, Tile * Tile).Select(spot => (spot / Tile * Finer + Finer / 2) * pixels + spot % Tile * Finer + Finer / 2).ToArray();
            var within = Enumerable.Range(0, spots.Length).Where(spot => front[spots[spot]] < Silhouette.Nothing).ToArray();
            for (var spot = 0; spot < spots.Length; spot++)
            {
                int x = spot % Tile, y = spot / Tile, at = spots[spot];
                float reach = Alone * front[covered[at]], against = Alone * back[covered[at]], sum = Alone;
                // A height that jumps shows as a ragged edge in the shade, so each spot takes the mean round it, wider the further it is past the outline.
                var reaches = Mathf.Max(Narrowest, distances[at] / (2f * radius) * Tile * WidensBy);
                foreach (var other in within)
                {
                    int across = other % Tile - x, down = other / Tile - y;
                    var share = Mathf.Exp(-(across * across + down * down) / (2f * reaches * reaches));
                    reach += share * front[spots[other]];
                    against += share * back[spots[other]];
                    sum += share;
                }
                block[(row * Tile + y) * Block + column * Tile + x] = new Color32(Share(distances[at] / radius), Share(-reach / sum / radius), Share(-against / sum / radius), 255);
            }
        }

        static byte Share(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value * 0.5f + 0.5f) * 255f);

        static Vector3 Direction(int column, int row)
        {
            float a = column * 2f / (Views - 1) - 1f, b = row * 2f / (Views - 1) - 1f;
            float x = (a + b) / 2f, z = (a - b) / 2f;
            return new Vector3(x, 1f - Mathf.Abs(x) - Mathf.Abs(z), z).normalized;
        }

        // Keeps the other props' outlines, unless `afresh`.
        public static Texture2D Save(IReadOnlyDictionary<int, Color32[]> blocks, bool afresh = false)
        {
            NeedRoomFor(blocks.Keys.Max());
            var picture = new Texture2D(Side, Side, TextureFormat.RGB24, false, true);
            if (afresh || !File.Exists(Path)) picture.SetPixels32(new Color32[Side * Side]);
            else
            {
                var kept = new Texture2D(2, 2, TextureFormat.RGB24, false, true);
                kept.LoadImage(File.ReadAllBytes(Path));
                if (kept.width != Side || kept.height != Side) throw new System.InvalidOperationException($"{Path} is {kept.width} x {kept.height} px, not {Side} x {Side}, so its outlines stand elsewhere than the shader looks. Run Tools > Test Field > Lay Contact Shadows Again.");
                picture.SetPixels32(kept.GetPixels32());
                Object.DestroyImmediate(kept);
            }
            foreach (var block in blocks)
                for (var view = 0; view < Views * Views; view++)
                {
                    int place = block.Key * Views * Views + view, left = view % Views * Tile, low = view / Views * Tile;
                    var tile = Enumerable.Range(0, Tile * Tile).Select(spot => block.Value[(low + spot / Tile) * Block + left + spot % Tile]).ToArray();
                    picture.SetPixels32(place % Across * Tile, place / Across * Tile, Tile, Tile, tile);
                }
            File.WriteAllBytes(Path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(Path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = FacilityTextureImport.LargestSide;
            foreach (var (platform, format) in new[] { ("Standalone", TextureImporterFormat.BC7), ("Android", TextureImporterFormat.ASTC_4x4) })
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = FacilityTextureImport.LargestSide, format = format });
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        }
    }
}
