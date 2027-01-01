using UnityEngine;

namespace TestField.Building
{
    // Marks painted on a floor: one flat layer in the floor lines' own amber, lit by the bake but throwing no shadow in it.
    public static class FloorPaint
    {
        // StaticShadowCasters leaves pieces of this name out of what casts during a bake.
        public const string Name = "Floor paint";
        // Too low to see, and far enough off the floor and its lines that Quest never mixes them.
        const float Lift = 0.003f;

        static Rect Amber => FacilityAtlas.Load(FacilityAtlas.Site).Part("number01", 0.03f, 0.03f, 0.1f, 0.1f);

        public static GameObject Lay(Transform parent, string mesh, MeshDraft draft)
        {
            var paint = ExperimentParts.Part(parent, mesh, draft, FacilityBuilder.SceneryMaterial(FacilityAtlas.Site), true);
            paint.name = Name;
            return paint;
        }

        public static bool LiesFlat(MeshRenderer paint) => paint.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off && paint.bounds.size.y < 0.001f;

        public static void Line(MeshDraft draft, Rect area) =>
            draft.Face(new Vector3(area.center.x, Lift, area.center.y), Vector3.up, Vector3.forward, area.width, area.height, Amber);

        public static void Ring(MeshDraft draft, float outer, float width) =>
            draft.Turned(new[] { new Vector2(outer, Lift), new Vector2(outer - width, Lift) }, 72, Amber);

        // A right-angled arrowhead with its tip along +Z once turned; its two halves meet in a mitre.
        public static void Chevron(MeshDraft draft, Vector3 spot, float turn)
        {
            const float half = 0.42f, thick = 0.14f, low = -(half + thick) / 2f;
            draft.Placement = Matrix4x4.TRS(spot + Vector3.up * Lift, Quaternion.Euler(0f, turn, 0f), Vector3.one);
            foreach (var side in new[] { -half, half })
                draft.Patch(new[] { new Vector3(side, 0f, low), new Vector3(side, 0f, low + thick), new Vector3(0f, 0f, low + half + thick), new Vector3(0f, 0f, low + half) }, Vector3.up, Amber);
            draft.Placement = Matrix4x4.identity;
        }
    }
}
