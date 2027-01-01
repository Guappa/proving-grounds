using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // What the frost gun's ice looks like: a closed slab with icicles for the track, and the sled's floe, in our own shader. How it grows,
    // carries and melts is AltPlay's, whose graphs write the places the shader lays the slab along.
    public static class FrostIce
    {
        internal const string Track = "Ribbon";
        const string ShaderName = "TestField/FrostIce", TrackMesh = "FrostIceTrack", Floe = "Floe 1";
        const string TextureFolder = "Assets/TestField/Textures", LightPath = TextureFolder + "/FrostIceLight.asset", DetailPath = TextureFolder + "/IceDetail.png";
        const string PlacesPath = "Assets/ThirdParty/AltPlay/World/Ice track 1.asset";

        // The next four as in FrostIce.shader and FrostTrack.hlsl.
        internal const int Places = 256;
        const float HalfWidth = 1.15f, Thickness = 0.15f, RoofScale = 32f;
        // The rows close to both ends of a place make the broken face where the track begins or ends.
        static readonly float[] Rows = { 0f, 0.05f, 0.5f, 0.95f, 1f };
        // One side of the section, from the middle underneath to the middle of the top: across and depth. The underside has the top's steps, so a broken end closes.
        static readonly Vector2[] Section = { new Vector2(0f, 1f), new Vector2(0.3f, 1f), new Vector2(0.62f, 1f), new Vector2(0.86f, 1f), new Vector2(0.97f, 0.8f), new Vector2(1f, 0.4f), new Vector2(0.97f, 0.1f), new Vector2(0.86f, 0f), new Vector2(0.62f, 0f), new Vector2(0.3f, 0f), new Vector2(0f, 0f) };

        const int IciclesPerSide = 4, IcicleCorners = 4;
        static readonly (float down, float wide)[] IcicleRings = { (0f, 2.4f), (0.16f, 1.2f), (0.55f, 0.6f) };

        // The grounds the map covers, in metres, and how high over the floor the light is read.
        internal static readonly Rect Grounds = Rect.MinMaxRect(-75f, -95f, 110f, 150f);
        const int LightSize = 256;
        const float ReadAt = 1f, BrightestLight = 2f, OutdoorProbeHeight = 30f;

        [MenuItem("Tools/Test Field/Experiments/Dress Frost Ice")]
        public static void Dress()
        {
            var frost = GameObject.Find("AltPlayFrost");
            if (frost == null) throw new InvalidOperationException("No AltPlayFrost in the open scene: open TestField.unity first.");
            var shown = frost.GetComponentsInChildren<MeshRenderer>(true);
            var track = shown.Single(item => item.name == Track);
            track.GetComponent<MeshFilter>().sharedMesh = SaveTrack();
            track.sharedMaterials = new[] { Look("FrostIceTrack", false) };
            shown.Single(item => item.name == Floe).sharedMaterial = Look("FrostIceFloe", true);
            Light();
            EditorSceneManager.MarkSceneDirty(frost.scene);
        }

        static Material Look(string name, bool isSolid) => ExperimentParts.MaterialOnce(name, ShaderName, look =>
        {
            ImportDetail();
            look.SetTexture("_Detail", AssetDatabase.LoadAssetAtPath<Texture2D>(DetailPath));
            look.SetTexture("_OutsideView", AssetDatabase.LoadAssetAtPath<Texture>(HallReflections.PathOf(HallReflections.Outdoors)));
            look.SetTexture("_InsideView", AssetDatabase.LoadAssetAtPath<Texture>(HallReflections.PathOf("Hall")));
            look.SetTexture("_LightMap", LightMap());
            look.SetVector("_LightArea", new Vector4(Grounds.xMin, Grounds.yMin, Grounds.width, Grounds.height));
            look.SetFloat("_Thickness", Thickness);
            if (isSolid)
            {
                look.SetFloat("_Solid", 1f);
                look.EnableKeyword("SOLID");
            }
            else look.SetTexture("_Ring", AssetDatabase.LoadAssetAtPath<Texture2D>(PlacesPath));
        });

        static void ImportDetail()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(DetailPath);
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 1024;
            var android = importer.GetPlatformTextureSettings("Android");
            (android.overridden, android.maxTextureSize, android.format) = (true, 1024, TextureImporterFormat.ASTC_6x6);
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
        }

        static Texture2D LightMap()
        {
            var saved = AssetDatabase.LoadAssetAtPath<Texture2D>(LightPath);
            if (saved != null) return saved;
            var made = new Texture2D(LightSize, LightSize, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            AssetDatabase.CreateAsset(made, LightPath);
            return made;
        }

        // The ice is one mesh that runs through many rooms, so it can't take one room's light as other things do. Run again after a bake.
        [MenuItem("Tools/Test Field/Experiments/Light Frost Ice")]
        public static void Light()
        {
            var rooms = UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).Select(probe => probe.bounds).Where(room => room.size.y < OutdoorProbeHeight).ToArray();
            var pixels = new Color[LightSize * LightSize];
            var up = new[] { Vector3.up };
            var found = new Color[1];
            for (var index = 0; index < pixels.Length; index++)
            {
                var spot = new Vector3(Mathf.Lerp(Grounds.xMin, Grounds.xMax, (index % LightSize + 0.5f) / LightSize), ReadAt, Mathf.Lerp(Grounds.yMin, Grounds.yMax, (index / LightSize + 0.5f) / LightSize));
                LightProbes.GetInterpolatedProbe(spot, null, out var probe);
                probe.Evaluate(up, found);
                var roof = rooms.Where(room => room.Contains(spot)).Select(room => room.max.y).DefaultIfEmpty(0f).Max();
                pixels[index] = new Color(found[0].r / BrightestLight, found[0].g / BrightestLight, found[0].b / BrightestLight, roof / RoofScale);
            }
            var map = LightMap();
            map.SetPixels(pixels);
            map.Apply(false, false);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssetIfDirty(map);
        }

        static Mesh SaveTrack()
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var sections = new List<Vector4>();
            var icicles = new List<Vector4>();
            var triangles = new List<int>();
            var ring = Ring();
            for (var place = 0; place < Places; place++) Slab(place);
            // After every slab, so an icicle is seen before the ice behind it and hidden by the ice in front.
            for (var place = 0; place < Places; place++)
                foreach (var (side, share, own) in Icicles()) Icicle(place, side, share, own);

            var path = $"{ExperimentParts.MeshFolder}/{TrackMesh}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, sections);
            mesh.SetUVs(1, icicles);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = Everywhere;
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;

            void Slab(int place)
            {
                var first = points.Count;
                foreach (var row in Rows)
                    for (var column = 0; column < ring.Length; column++) Add(new Vector3(place, row, ring[column].spot.x), ring[column].normal, new Vector4(0f, ring[column].spot.y, ring[column].round, column + 1), Vector4.zero);
                for (var row = 0; row + 1 < Rows.Length; row++)
                    for (var column = 0; column + 1 < ring.Length; column++) Quad(first + row * ring.Length + column, first + row * ring.Length + column + 1, ring.Length);
            }

            void Icicle(int place, float side, float share, int own)
            {
                var first = points.Count;
                foreach (var (down, wide) in IcicleRings)
                    for (var corner = 0; corner <= IcicleCorners; corner++) Add(new Vector3(place, share, side), Outward(corner), new Vector4(0f, 0f, 0f, own), new Vector4(Outward(corner).x * wide, Outward(corner).z * wide, down, 1f));
                for (var corner = 0; corner <= IcicleCorners; corner++) Add(new Vector3(place, share, side), Outward(corner), new Vector4(0f, 0f, 0f, own), new Vector4(0f, 0f, 1f, 1f));
                for (var level = 0; level < IcicleRings.Length; level++)
                    for (var corner = 0; corner < IcicleCorners; corner++)
                    {
                        var here = first + level * (IcicleCorners + 1) + corner;
                        // The tip is one point, so its faces are triangles.
                        if (level == IcicleRings.Length - 1) triangles.AddRange(new[] { here, here + 1, here + IcicleCorners + 1 });
                        else Quad(here, here + 1, IcicleCorners + 1);
                    }
            }

            void Add(Vector3 point, Vector3 normal, Vector4 section, Vector4 icicle)
            {
                points.Add(point);
                normals.Add(normal);
                sections.Add(section);
                icicles.Add(icicle);
            }

            void Quad(int here, int beside, int nextRow) => triangles.AddRange(new[] { here, beside, here + nextRow, beside, beside + nextRow, here + nextRow });

            Vector3 Outward(int corner)
            {
                var turn = (corner + 0.5f) / IcicleCorners * 2f * Mathf.PI;
                return new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
            }
        }

        // The shader lays the ice, and its water, wherever the gun has been.
        internal static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 2000f);

        // Those of one place: the side, how far along to the next place, and a number of its own.
        internal static IEnumerable<(float side, float share, int own)> Icicles()
        {
            foreach (var side in new[] { -1f, 1f })
                for (var number = 0; number < IciclesPerSide; number++)
                {
                    var own = number + (side > 0f ? IciclesPerSide : 0) + 1;
                    yield return (side, (number + 0.2f + 0.6f * Mathf.Repeat(own * 0.618f, 1f)) / IciclesPerSide, own);
                }
        }

        // The whole section, right side then left, with its outward normals and the metres round it from the middle of the top.
        static (Vector2 spot, Vector3 normal, float round)[] Ring()
        {
            var spots = Section.Concat(Section.Reverse().Skip(1).Select(spot => new Vector2(-spot.x, spot.y))).ToArray();
            var metres = spots.Select(spot => new Vector2(spot.x * HalfWidth, -spot.y * Thickness)).ToArray();
            var top = Section.Length - 1;
            var ring = new (Vector2, Vector3, float)[spots.Length];
            for (var index = 0; index < spots.Length; index++)
            {
                var way = metres[Mathf.Min(index + 1, spots.Length - 1)] - metres[Mathf.Max(index - 1, 0)];
                var round = 0f;
                for (var step = Mathf.Min(index, top); step < Mathf.Max(index, top); step++) round += Vector2.Distance(metres[step], metres[step + 1]);
                ring[index] = (spots[index], new Vector3(way.y, -way.x, 0f).normalized, index < top ? round : -round);
            }
            return ring;
        }
    }
}
