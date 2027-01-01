using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Unity leaves the same share of a map between a mesh's lightmap pieces whatever its size, so on a small mesh they touch and unlit backs darken lit edges.
    static class LightmapUnwrap
    {
        internal const float TexelsPerMetre = 10f;
        const float TexelsBetween = 2.5f, WiderEachTry = 1.3f, WidestMargin = 0.1f;

        internal static void Spaced(Mesh mesh, float detail)
        {
            UnwrapParam.SetDefaults(out var settings);
            while (true)
            {
                mesh.uv2 = null;
                Unwrapping.GenerateSecondaryUVSet(mesh, settings);
                if (settings.packMargin * TexelsAcross(mesh, detail) >= TexelsBetween || settings.packMargin >= WidestMargin) return;
                settings.packMargin *= WiderEachTry;
            }
        }

        // How many texels wide the mesh's square of the map becomes at the world's density.
        static float TexelsAcross(Mesh mesh, float detail)
        {
            Vector3[] corners = mesh.vertices;
            Vector2[] charts = mesh.uv2;
            int[] triangles = mesh.triangles;
            float surface = 0f, filled = 0f;
            for (var index = 0; index < triangles.Length; index += 3)
            {
                int first = triangles[index], second = triangles[index + 1], third = triangles[index + 2];
                surface += Vector3.Cross(corners[second] - corners[first], corners[third] - corners[first]).magnitude;
                Vector2 along = charts[second] - charts[first], aside = charts[third] - charts[first];
                filled += Mathf.Abs(along.x * aside.y - along.y * aside.x);
            }
            return Mathf.Sqrt(surface / filled) * TexelsPerMetre * detail;
        }
    }
}
