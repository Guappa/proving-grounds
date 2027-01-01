using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // A soft shadow in the outline of a piece that stays upright, such as a vehicle, which a few boxes can't follow: one card, one draw.
    static class OutlineShadows
    {
        public const string ShaderName = "TestField/OutlineShadow", Name = "OutlineShadow";
        const float Margin = 0.4f, PixelsPerMetre = 40f, Near = 0.02f, DrawnReach = 5f;
        // How far up a piece still shades the ground, and how close counts as touching it.
        const float ShadesFrom = 1.1f, TouchesFrom = 0.09f, ShadeDepth = 1.7f, TouchDepth = 1.4f;

        public sealed class Water
        {
            public Vector2 Middle, HalfSize;
            public float Level;
        }

        // `onGround` is for a piece that a graph keeps flat on the ground it is on, slopes too. One that floats is shaded at its own height zero, its waterline.
        // `shadeDepth` darkens the whole shade, not where the piece touches: a light frame on wheels lets most of the sky in under it.
        public static GameObject AddTo(GameObject prop, bool onGround = false, Water water = null, float shadeDepth = ShadeDepth)
        {
            foreach (var old in new[] { Name, ContactShadows.Name }.Select(name => prop.transform.Find(name)).Where(old => old != null)) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var bodies = ContactShadows.Bodies(prop);
            var around = Around(prop);
            var level = water != null ? 0f : around.min.y;
            var name = bodies[0].sharedMesh.name.Replace(" ", "") + "Outline";

            var card = Card(around);
            var pixels = new Vector2Int(Mathf.CeilToInt(card.width * PixelsPerMetre), Mathf.CeilToInt(card.height * PixelsPerMetre));
            var spots = Enumerable.Range(0, pixels.x * pixels.y).Select(index => prop.transform.TransformPoint(new Vector3(
                card.xMin + (index % pixels.x + 0.5f) / pixels.x * card.width, level, card.yMin + (index / pixels.x + 0.5f) / pixels.y * card.height))).ToArray();
            var shade = ShadowCards.Covered(bodies, spots, prop.transform.up, new[] { ShadesFrom, TouchesFrom });
            float[] whole = Softened(shade[0], pixels, shadeDepth), touching = Softened(shade[1], pixels, TouchDepth);
            var picture = ShadowCards.SavePicture(name, whole.Select((dark, index) => new Color(dark, touching[index], 0f)).ToArray(), pixels.x, pixels.y, true);

            var laid = new GameObject(Name, typeof(MeshFilter), typeof(MeshRenderer));
            laid.transform.SetParent(prop.transform, false);
            laid.GetComponent<MeshFilter>().sharedMesh = Shape(name, card, level);
            var renderer = laid.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Look(name, picture, onGround, water);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return laid;
        }

        // False for a shadow worked out before its piece changed size.
        public static bool Fits(Transform shadow)
        {
            var laid = shadow.GetComponent<MeshFilter>().sharedMesh.vertices;
            var card = Card(Around(shadow.parent.gameObject));
            return Mathf.Abs(laid[0].x - card.xMin) < Near && Mathf.Abs(laid[0].z - card.yMin) < Near && Mathf.Abs(laid[2].x - card.xMax) < Near && Mathf.Abs(laid[2].z - card.yMax) < Near;
        }

        static Rect Card(Bounds around) => Rect.MinMaxRect(around.min.x - Margin, around.min.z - Margin, around.max.x + Margin, around.max.z + Margin);

        static Bounds Around(GameObject prop)
        {
            var points = ContactShadows.AllPoints(prop);
            var around = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) around.Encapsulate(point);
            return around;
        }

        // The rays leave a grain, and the picture has to be clear at its edge.
        static float[] Softened(float[] covered, Vector2Int pixels, float depth)
        {
            var open = covered.Select(share => Mathf.Pow(1f - share, depth)).ToArray();
            open = ShadowCards.Spread(ShadowCards.Spread(open, pixels.x, pixels.y, 1, 0, 1), pixels.x, pixels.y, 0, 1, 1);
            var fades = 0.6f * Margin * PixelsPerMetre;
            return open.Select((light, index) =>
            {
                int column = index % pixels.x, row = index / pixels.x;
                var fromEdge = Mathf.Min(Mathf.Min(column, pixels.x - 1 - column), Mathf.Min(row, pixels.y - 1 - row));
                return (1f - light) * Mathf.SmoothStep(0f, 1f, fromEdge / fades);
            }).ToArray();
        }

        // The bounds reach past the card, as the shader lays it lower than the piece.
        static Mesh Shape(string name, Rect card, float level)
        {
            var path = $"Assets/TestField/Meshes/{name}.asset";
            var shape = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (shape == null) AssetDatabase.CreateAsset(shape = new Mesh(), path);
            shape.Clear();
            shape.vertices = new[] { new Vector3(card.xMin, level, card.yMin), new Vector3(card.xMin, level, card.yMax), new Vector3(card.xMax, level, card.yMax), new Vector3(card.xMax, level, card.yMin) };
            shape.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            shape.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            shape.bounds = new Bounds(Vector3.zero, Vector3.one * DrawnReach);
            EditorUtility.SetDirty(shape);
            return shape;
        }

        static Material Look(string name, Texture2D picture, bool onGround, Water water)
        {
            var path = $"Assets/TestField/Materials/{name}.mat";
            var look = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (look == null) AssetDatabase.CreateAsset(look = new Material(Shader.Find(ShaderName)), path);
            look.SetTexture("_Shade", picture);
            look.SetFloat("_OnGround", onGround ? 1f : 0f);
            if (water != null)
            {
                look.SetVector("_Water", new Vector4(water.Middle.x, water.Middle.y, water.HalfSize.x, water.HalfSize.y));
                look.SetFloat("_WaterLevel", water.Level);
                // After the pool's surface and before its mist.
                look.renderQueue = (int)RenderQueue.Transparent - 45;
            }
            EditorUtility.SetDirty(look);
            return look;
        }
    }
}
