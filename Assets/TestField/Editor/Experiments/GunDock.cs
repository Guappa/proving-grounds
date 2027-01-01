using UnityEngine;

namespace TestField.Building
{
    // The post every gun stands on, upright by its grip in a ring, so either hand can take it from either side.
    static class GunDock
    {
        const float Height = 1.02f, BaseSide = 0.32f, TopSide = 0.12f, Clear = 0.002f;

        // `solidBelow` is how far under the dock's top its solid part ends.
        internal static void Stand(Transform root, string name, Vector3 spot, float turn, float solidBelow = 0f, int? layer = null)
        {
            var stand = ExperimentParts.Child(root, name, spot, turn).transform;
            ExperimentParts.Part(stand, "FrostGunStand", Post(), FacilityBuilder.MetalMaterial(), true);
            ShadowCards.Stamp(stand, "FrostGunStandShadow", new Vector2(BaseSide, BaseSide), new[] { Matrix4x4.identity });
            var tall = Height - solidBelow;
            ExperimentParts.Solid(stand, "Solid", Vector3.up * (tall / 2f), new Vector3(TopSide, tall, TopSide), layer);
        }

        // `gripSpot` is the grip's place in the gun's own frame, `gripLean` the way up along it, `footDepth` how far down that way its foot is.
        internal static void Seat(Transform gun, Vector3 spot, float turn, Vector3 gripSpot, Vector3 gripLean, float footDepth)
        {
            var facing = Quaternion.Euler(0f, turn, 0f);
            gun.SetPositionAndRotation(spot + Vector3.up * (Height + Clear) + facing * (gripLean.normalized * footDepth - gripSpot), facing);
        }

        static MeshDraft Post()
        {
            const int sides = 32;
            const float ring = 0.016f;
            Rect dark = ControlMeshes.Paint("steelDark"), white = ControlMeshes.Paint("wallPanel"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(new Vector3(0f, 0.015f, 0f), new Vector3(BaseSide, 0.03f, BaseSide), 0.006f, (_, __) => dark);
            draft.ChamferedBox(new Vector3(0f, Height / 2f - 0.01f, 0f), new Vector3(0.09f, Height - 0.08f, 0.09f), 0.01f, (_, __) => white);
            draft.ChamferedBox(new Vector3(0f, Height - 0.044f, 0f), new Vector3(0.098f, 0.012f, 0.098f), 0.002f, (_, __) => amber);
            draft.ChamferedBox(new Vector3(0f, Height - 0.019f, 0f), new Vector3(TopSide, 0.038f, TopSide), 0.008f, (_, __) => dark);
            draft.Placement = Matrix4x4.Translate(Vector3.up * Height);
            draft.Turned(new[]
            {
                new Vector2(0.036f, -0.002f), new Vector2(0.036f, ring - 0.003f), new Vector2(0.033f, ring), new Vector2(0.027f, ring), new Vector2(0.024f, ring - 0.003f), new Vector2(0.024f, 0f),
            }, sides, dark);
            return draft;
        }
    }
}
