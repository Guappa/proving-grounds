using System;
using UnityEngine;

namespace TestField.Building
{
    // What a piece covers when looked at along z, as a square picture from -half to half on x and y.
    static class Silhouette
    {
        public const float Nothing = 1e6f;

        // For each pixel the lowest z of the triangles over it, or Nothing. Three corners a triangle.
        public static float[] Undersides(Vector3[] corners, float half, int pixels)
        {
            var under = new float[pixels * pixels];
            for (var index = 0; index < under.Length; index++) under[index] = Nothing;
            var perMetre = pixels / (2f * half);
            for (var face = 0; face < corners.Length; face += 3)
            {
                Vector3 a = corners[face], b = corners[face + 1], c = corners[face + 2];
                float ax = (a.x + half) * perMetre - 0.5f, ay = (a.y + half) * perMetre - 0.5f;
                float bx = (b.x + half) * perMetre - 0.5f, by = (b.y + half) * perMetre - 0.5f;
                float cx = (c.x + half) * perMetre - 0.5f, cy = (c.y + half) * perMetre - 0.5f;
                var area = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay);
                if (Math.Abs(area) < 1e-6f) continue;
                int left = Math.Max(0, (int)Math.Ceiling(Math.Min(ax, Math.Min(bx, cx)))), right = Math.Min(pixels - 1, (int)Math.Floor(Math.Max(ax, Math.Max(bx, cx))));
                int low = Math.Max(0, (int)Math.Ceiling(Math.Min(ay, Math.Min(by, cy)))), high = Math.Min(pixels - 1, (int)Math.Floor(Math.Max(ay, Math.Max(by, cy))));
                for (var y = low; y <= high; y++)
                    for (var x = left; x <= right; x++)
                    {
                        var second = ((x - ax) * (cy - ay) - (cx - ax) * (y - ay)) / area;
                        var third = ((bx - ax) * (y - ay) - (x - ax) * (by - ay)) / area;
                        if (second < -1e-4f || third < -1e-4f || second + third > 1.0001f) continue;
                        var z = a.z + second * (b.z - a.z) + third * (c.z - a.z);
                        if (z < under[y * pixels + x]) under[y * pixels + x] = z;
                    }
            }
            return under;
        }

        // Metres to the outline, below nothing inside it. `covered` is the nearest pixel that is covered.
        public static float[] Distances(float[] under, float pixelMetres, out int[] covered)
        {
            var pixels = (int)Math.Round(Math.Sqrt(under.Length));
            covered = Nearest(under, pixels, true);
            var open = Nearest(under, pixels, false);
            var distances = new float[under.Length];
            for (var index = 0; index < distances.Length; index++)
                distances[index] = under[index] < Nothing ? -(Apart(index, open[index], pixels) - 0.5f) * pixelMetres : (Apart(index, covered[index], pixels) - 0.5f) * pixelMetres;
            return distances;
        }

        static float Apart(int from, int to, int pixels)
        {
            if (to < 0) return pixels;
            int across = from % pixels - to % pixels, along = from / pixels - to / pixels;
            return (float)Math.Sqrt(across * across + along * along);
        }

        // Two sweeps that hand each pixel its neighbours' nearest one.
        static int[] Nearest(float[] under, int pixels, bool wanted)
        {
            var nearest = new int[under.Length];
            for (var index = 0; index < nearest.Length; index++) nearest[index] = under[index] < Nothing == wanted ? index : -1;
            for (var sweep = 0; sweep < 2; sweep++)
            {
                for (var index = 0; index < nearest.Length; index++) Take(nearest, index, pixels, -1);
                for (var index = nearest.Length - 1; index >= 0; index--) Take(nearest, index, pixels, 1);
            }
            return nearest;
        }

        static void Take(int[] nearest, int index, int pixels, int step)
        {
            int x = index % pixels, y = index / pixels;
            for (var aside = -1; aside <= 1; aside++) Offer(nearest, index, x + aside, y + step, pixels);
            Offer(nearest, index, x + step, y, pixels);
        }

        static void Offer(int[] nearest, int index, int x, int y, int pixels)
        {
            if (x < 0 || y < 0 || x >= pixels || y >= pixels) return;
            var offered = nearest[y * pixels + x];
            if (offered >= 0 && (nearest[index] < 0 || Apart(index, offered, pixels) < Apart(index, nearest[index], pixels))) nearest[index] = offered;
        }
    }
}
