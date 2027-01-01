using UnityEngine;

namespace TestField.Building
{
    // One patch of tufts that the shader wraps round whoever looks, so grass is near everywhere on the land for one draw.
    static class LandGrass
    {
        // The shader wraps with the same number.
        public const float Patch = 32f;
        const int Tufts = 4600;
        const float FirstGone = 6.5f;
        public const float LastGone = 15.5f;

        public static Mesh Build()
        {
            var draft = new LandMesh();
            var dice = new System.Random(87);
            for (var tuft = 0; tuft < Tufts; tuft++)
            {
                var foot = new Vector3(LandShape.Roll(dice, 0f, Patch), 0f, LandShape.Roll(dice, 0f, Patch));
                AddTuft(draft, dice, foot, LandShape.Roll(dice, 0.1f, 0.3f) * LandShape.Roll(dice, 0.8f, 1.3f));
            }
            var mesh = draft.Save("Grass patch");
            // Never culled: where the tufts stand is known only to the shader.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4f * LandShape.Reach);
            UnityEditor.EditorUtility.SetDirty(mesh);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }

        static void AddTuft(LandMesh draft, System.Random dice, Vector3 foot, float tall)
        {
            float turn = LandShape.Roll(dice, 0f, 180f), cell = dice.Next(4) * 0.25f;
            // Taller tufts stay in sight a little longer.
            var goneAt = Mathf.Lerp(FirstGone, LastGone, Mathf.Clamp01((float)dice.NextDouble() * 0.7f + 1.1f * tall));
            // The normal carries each tuft's own brightness and dryness: the light on grass is the ground's.
            var look = new Vector3(LandShape.Roll(dice, 0.84f, 1.16f), dice.NextDouble() < 0.12 ? 0.13f : LandShape.Roll(dice, -0.04f, 0.04f), 0f);
            for (var card = 0; card < 2; card++)
            {
                var along = Quaternion.Euler(0f, turn + card * LandShape.Roll(dice, 70f, 110f), 0f) * Vector3.right * (Mathf.Max(tall, 0.16f) * 0.42f);
                var lean = new Vector3(LandShape.Roll(dice, -0.2f, 0.2f), 1f, LandShape.Roll(dice, -0.2f, 0.2f)) * tall;
                var low = Vector3.down * 0.03f;
                var start = draft.Count;
                Corner(low - along, 0.004f, 0.004f);
                Corner(low - along + lean, 0.004f, 0.996f);
                Corner(low + along + lean, 0.246f, 0.996f);
                Corner(low + along, 0.246f, 0.004f);
                draft.Triangle(start, start + 1, start + 2);
                draft.Triangle(start, start + 2, start + 3);
            }

            void Corner(Vector3 fromFoot, float across, float up) => draft.Add(foot + fromFoot, look, new Vector2(cell + across, up), new Vector4(fromFoot.x, fromFoot.y, fromFoot.z, goneAt));
        }
    }
}
