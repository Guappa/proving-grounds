using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using Unity.Jobs;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // Shadows in a piece's own shape for what stands outside the bake: rays from each spot to the hall's lamps and up into the
    // room give the light that arrives, saved as a picture on cards laid over the floor and the piece's own shelves.
    static class ShadowCards
    {
        public const string ShaderName = "TestField/ShadowCard";
        const string TextureFolder = "Assets/TestField/Textures/Shadows", MeshFolder = "Assets/TestField/Meshes", MaterialFolder = "Assets/TestField/Materials";
        const float Proud = 0.003f, Clear = 0.002f, LampReach = 14f, RoomReach = 5f;
        // Pale walls hand back about this much of a hall's light from all sides.
        const float BounceShare = 0.4f;
        const int RoomRays = 160, SpareLayer = 31;
        // The dark where things meet, the same as the bake's own (BakerySettingsGuard): openness within reach, to the power of the strength.
        public const float ContactReach = 0.5f, ContactStrength = 4.5f;
        // A lamp is a panel, not a point: without its width a narrow gap throws a hard bright line across the floor.
        const float LampWidth = 0.3f;
        const int AcrossLamp = 5;

        // A flat strip in the owner's space, from its middle, level unless turned; only `Pieces` of it (shares of its length) are drawn.
        public sealed class Strip
        {
            public Vector3 Middle;
            public Quaternion Turn = Quaternion.identity;
            public Vector2 Size;
            public Vector2Int Pixels;
            public Vector2[] Pieces = { new Vector2(0f, 1f) };
            // The share over which the shadow fades out at each end (left, right, near, far), where a strip ends on open floor.
            public Vector4 FadeOut;
            // Above 1 darkens the wide thrown shadow, which many lamps wash out, and leaves the dark at the feet as it is.
            public float Depth = 1f;

            public Vector3 At(Vector2 share) => Middle + Turn * new Vector3((share.x - 0.5f) * Size.x, Proud, (share.y - 0.5f) * Size.y);
        }

        public static GameObject Lay(Transform owner, string name, IReadOnlyList<MeshFilter> casters, IReadOnlyList<Strip> strips)
        {
            var width = strips.Max(strip => strip.Pixels.x);
            var height = strips.Sum(strip => strip.Pixels.y);
            return Show(owner, name, Cards(name, strips, width, height), Work(owner, casters, strips, width, height), width, height);
        }

        // How far the dark line reaches round a foot. Wider or darker, it reads as a halo round what the bake has already lit.
        const float FootReach = 0.04f;

        // One thin dark outline laid under many feet of the same size, all in one draw.
        public static GameObject Stamp(Transform owner, string name, Vector2 foot, IReadOnlyList<Matrix4x4> spots) =>
            Stamp(owner, name, foot, spots, from => Vector2.Max(new Vector2(Mathf.Abs(from.x), Mathf.Abs(from.y)) - foot / 2f, Vector2.zero).magnitude);

        public static GameObject StampRound(Transform owner, string name, float radius, IReadOnlyList<Matrix4x4> spots) =>
            Stamp(owner, name, 2f * radius * Vector2.one, spots, from => Mathf.Max(from.magnitude - radius, 0f));

        static GameObject Stamp(Transform owner, string name, Vector2 foot, IReadOnlyList<Matrix4x4> spots, Func<Vector2, float> outside)
        {
            const float pixelsPerMetre = 250f, darkest = 0.3f;
            var whole = foot + 2f * FootReach * Vector2.one;
            int width = Mathf.CeilToInt(whole.x * pixelsPerMetre), height = Mathf.CeilToInt(whole.y * pixelsPerMetre);
            var light = Enumerable.Range(0, width * height).Select(index =>
            {
                var share = ShareOf(index, new Vector2Int(width, height)) - Vector2.one / 2f;
                var near = Mathf.Clamp01(1f - outside(Vector2.Scale(share, whole)) / FootReach);
                return 1f - darkest * near * near;
            }).ToArray();
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            foreach (var spot in spots)
                foreach (var corner in new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) })
                {
                    points.Add(spot.MultiplyPoint3x4(new Vector3((corner.x - 0.5f) * whole.x, Proud, (corner.y - 0.5f) * whole.y)));
                    uvs.Add(corner);
                }
            return Show(owner, name, SaveMesh(name, points, uvs), light, width, height);
        }

        static GameObject Show(Transform owner, string name, Mesh mesh, float[] light, int width, int height)
        {
            var card = ExperimentParts.Child(owner, name, Vector3.zero);
            card.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = card.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Look(name, SavePicture(name, light.Select(share => new Color(share, share, share)).ToArray(), width, height, false));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return card;
        }

        static float[] Work(Transform owner, IReadOnlyList<MeshFilter> casters, IReadOnlyList<Strip> strips, int width, int height) => WithColliders(casters, () =>
        {
            var light = Enumerable.Repeat(1f, width * height).ToArray();
            var row = 0;
            foreach (var strip in strips)
            {
                var spots = new Vector3[strip.Pixels.x * strip.Pixels.y];
                for (var index = 0; index < spots.Length; index++)
                    spots[index] = owner.TransformPoint(strip.At(ShareOf(index, strip.Pixels)));
                var arriving = Arriving(spots, Enumerable.Repeat(owner.TransformDirection(strip.Turn * Vector3.up), spots.Length).ToArray());
                if (strip.Depth > 1f) arriving = Deepened(arriving, strip);
                for (var index = 0; index < spots.Length; index++)
                {
                    var share = ShareOf(index, strip.Pixels);
                    var shown = Fade(share.x, strip.FadeOut.x) * Fade(1f - share.x, strip.FadeOut.y) * Fade(share.y, strip.FadeOut.z) * Fade(1f - share.y, strip.FadeOut.w);
                    light[(row + index / strip.Pixels.x) * width + index % strip.Pixels.x] = Mathf.Lerp(1f, arriving[index], shown);
                }
                row += strip.Pixels.y;
            }
            return light;
        });

        // Every shelf edge draws a step in the thrown shadow, so it is spread out before it is made darker.
        static float[] Deepened(float[] light, Strip strip)
        {
            const float spread = 0.3f, contact = 0.25f, thrown = 0.5f;
            int width = strip.Pixels.x, height = strip.Pixels.y;
            var open = light.Select(share => Mathf.Max(share, thrown)).ToArray();
            for (var pass = 0; pass < 2; pass++)
                open = Spread(Spread(open, width, height, 1, 0, Mathf.RoundToInt(spread * width / strip.Size.x)), width, height, 0, 1, Mathf.RoundToInt(spread * height / strip.Size.y));
            return light.Select((share, index) => Mathf.Lerp(share, Mathf.Pow(open[index], strip.Depth), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(contact, thrown, share)))).ToArray();
        }

        internal static float[] Spread(float[] from, int width, int height, int right, int up, int reach) => Enumerable.Range(0, from.Length).Select(index =>
        {
            int column = index % width, row = index / width;
            return Enumerable.Range(-reach, 2 * reach + 1).Average(step => from[Mathf.Clamp(row + step * up, 0, height - 1) * width + Mathf.Clamp(column + step * right, 0, width - 1)]);
        }).ToArray();

        static Vector2 ShareOf(int index, Vector2Int pixels) => new Vector2((index % pixels.x + 0.5f) / pixels.x, (index / pixels.x + 0.5f) / pixels.y);

        static float Fade(float share, float over) => over <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, share / over);

        static T WithColliders<T>(IReadOnlyList<MeshFilter> casters, Func<T> work)
        {
            var holder = new GameObject("Shadow casters") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                foreach (var caster in casters)
                {
                    var copy = new GameObject { layer = SpareLayer, hideFlags = HideFlags.HideAndDontSave };
                    copy.transform.SetParent(holder.transform);
                    copy.transform.SetPositionAndRotation(caster.transform.position, caster.transform.rotation);
                    copy.transform.localScale = caster.transform.lossyScale;
                    copy.AddComponent<MeshCollider>().sharedMesh = caster.sharedMesh;
                }
                Physics.SyncTransforms();
                return work();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(holder);
            }
        }

        // 1 where nothing stands in the way of any lamp or of the room's own light, 0 where neither arrives.
        static float[] Arriving(Vector3[] spots, Vector3[] facings)
        {
            var middle = spots.Aggregate(Vector3.zero, (sum, spot) => sum + spot) / spots.Length;
            var lamps = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(lamp => lamp.transform.parent != null && lamp.transform.parent.name == "LampLights")
                .Select(lamp => lamp.transform.position).Where(lamp => Vector3.Distance(lamp, middle) < LampReach)
                .SelectMany(lamp => Enumerable.Range(0, AcrossLamp).Select(step => lamp + Vector3.forward * ((step + 0.5f) / AcrossLamp - 0.5f) * LampWidth)).ToArray();
            if (lamps.Length == 0) throw new InvalidOperationException($"No hall lamps within {LampReach} m of {middle}, so a shadow there has no light to come from. Build the piece inside a hall, or give it a ContactShadow.");
            var room = RoomDirections();
            var perSpot = lamps.Length + room.Length;
            var result = new float[spots.Length];
            const int batch = 4096;
            for (var first = 0; first < spots.Length; first += batch)
            {
                var count = Mathf.Min(batch, spots.Length - first);
                using var rays = new NativeArray<RaycastCommand>(count * perSpot, Allocator.TempJob);
                using var hits = new NativeArray<RaycastHit>(count * perSpot, Allocator.TempJob);
                var filled = rays;
                var question = new QueryParameters(1 << SpareLayer, false, QueryTriggerInteraction.Ignore, true);
                for (var spot = 0; spot < count; spot++)
                {
                    var facing = facings[first + spot];
                    var turn = Quaternion.FromToRotation(Vector3.up, facing);
                    var from = spots[first + spot] + facing * Clear;
                    for (var ray = 0; ray < perSpot; ray++)
                    {
                        var way = ray < lamps.Length ? lamps[ray] - from : turn * room[ray - lamps.Length] * RoomReach;
                        filled[spot * perSpot + ray] = new RaycastCommand(from, way.normalized, question, way.magnitude);
                    }
                }
                RaycastCommand.ScheduleBatch(filled, hits, 256).Complete();
                for (var spot = 0; spot < count; spot++)
                {
                    float direct = 0f, whole = 0f, bounced = 0f, near = 0f;
                    var facing = facings[first + spot];
                    for (var ray = 0; ray < perSpot; ray++)
                    {
                        var hit = hits[spot * perSpot + ray];
                        var free = hit.colliderEntityId == EntityId.None ? 1f : 0f;
                        if (ray >= lamps.Length)
                        {
                            bounced += free / room.Length;
                            var gap = Mathf.Min(free > 0f ? ContactReach : hit.distance, ToFloor(rays[spot * perSpot + ray]));
                            near += Mathf.Max(0f, 1f - gap / ContactReach) / room.Length;
                            continue;
                        }
                        var way = lamps[ray] - spots[first + spot];
                        // A lamp's panel shines downwards, so both its own slant and the surface's count.
                        var weight = Mathf.Max(0f, Vector3.Dot(way.normalized, facing)) * Mathf.Max(0f, way.normalized.y) / way.sqrMagnitude;
                        whole += weight;
                        direct += weight * free;
                    }
                    var arrives = whole <= 0f ? bounced : Mathf.Lerp(direct / whole, bounced, BounceShare);
                    result[first + spot] = arrives * Mathf.Pow(1f - near, ContactStrength);
                }
            }
            return result;
        }

        // For each reach, how much of the open air above each spot the casters fill, near ones counting most.
        public static float[][] Covered(IReadOnlyList<MeshFilter> casters, Vector3[] spots, Vector3 up, float[] reaches) => WithColliders(casters, () =>
        {
            var room = RoomDirections().Select(way => Quaternion.FromToRotation(Vector3.up, up) * way).ToArray();
            var question = new QueryParameters(1 << SpareLayer, false, QueryTriggerInteraction.Ignore, true);
            using var rays = new NativeArray<RaycastCommand>(spots.SelectMany(spot => room.Select(way => new RaycastCommand(spot + up * Clear, way, question, reaches.Max()))).ToArray(), Allocator.TempJob);
            using var hits = new NativeArray<RaycastHit>(rays.Length, Allocator.TempJob);
            RaycastCommand.ScheduleBatch(rays, hits, 256).Complete();
            var distances = hits.Select(hit => hit.colliderEntityId == EntityId.None ? float.MaxValue : hit.distance).ToArray();
            return reaches.Select(reach => Enumerable.Range(0, spots.Length)
                .Select(spot => Enumerable.Range(spot * room.Length, room.Length).Average(ray => Mathf.Max(0f, 1f - distances[ray] / reach))).ToArray()).ToArray();
        });

        // The hall's floor stands in no list of casters, but a side close above it is as shut in as by any shelf.
        static float ToFloor(RaycastCommand ray) => ray.direction.y < 0f && ray.from.y > 0f ? ray.from.y / -ray.direction.y : ContactReach;

        // Evenly spread round straight up for light that falls from everywhere, most of it from straight above.
        static Vector3[] RoomDirections()
        {
            const float goldenTurn = 2.399963f;
            return Enumerable.Range(0, RoomRays).Select(index =>
            {
                var out2 = Mathf.Sqrt((index + 0.5f) / RoomRays);
                return new Vector3(Mathf.Cos(index * goldenTurn) * out2, Mathf.Sqrt(1f - out2 * out2), Mathf.Sin(index * goldenTurn) * out2);
            }).ToArray();
        }

        static Mesh Cards(string name, IReadOnlyList<Strip> strips, int width, int height)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var row = 0;
            foreach (var strip in strips)
            {
                // Half a pixel in, so no strip borrows from the one beside it.
                float low = (row + 0.5f) / height, high = (row + strip.Pixels.y - 0.5f) / height;
                foreach (var piece in strip.Pieces)
                    foreach (var corner in new[] { new Vector2(piece.x, 0f), new Vector2(piece.x, 1f), new Vector2(piece.y, 1f), new Vector2(piece.y, 0f) })
                    {
                        points.Add(strip.At(corner));
                        uvs.Add(new Vector2(corner.x * strip.Pixels.x / width, Mathf.Lerp(low, high, corner.y)));
                    }
                row += strip.Pixels.y;
            }
            return SaveMesh(name, points, uvs);
        }

        // Four points to a card.
        static Mesh SaveMesh(string name, List<Vector3> points, List<Vector2> uvs)
        {
            var path = $"{MeshFolder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(Enumerable.Range(0, points.Count / 4).SelectMany(quad => new[] { 0, 1, 2, 0, 2, 3 }.Select(corner => quad * 4 + corner)).ToArray(), 0);
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        internal static Texture2D SavePicture(string name, Color[] pixels, int width, int height, bool blurs)
        {
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false, true);
            picture.SetPixels(pixels);
            Directory.CreateDirectory(TextureFolder);
            var path = $"{TextureFolder}/{name}.png";
            File.WriteAllBytes(path, picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = blurs;
            importer.isReadable = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_4x4 });
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Look(string name, Texture2D picture)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (saved == null)
            {
                saved = new Material(Shader.Find(ShaderName));
                AssetDatabase.CreateAsset(saved, path);
            }
            saved.SetTexture("_Light", picture);
            EditorUtility.SetDirty(saved);
            return saved;
        }
    }
}
