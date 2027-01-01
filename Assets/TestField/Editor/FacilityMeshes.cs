using System;
using UnityEngine;

namespace TestField.Building
{
    // The loose props and furniture, in metres.
    public static class FacilityMeshes
    {
        public const float BenchWidth = 1.4f, BenchDepth = 0.7f, BenchHeight = 0.75f, BenchTopThickness = 0.05f;
        public const float LightCrateSize = 0.36f, HeavyCrateSize = 0.5f, BallRadius = 0.14f;
        public const float MalletHandleRadius = 0.018f, MalletHandleFoot = 0.11f, MalletHandleLength = 0.79f;
        public static readonly Vector3 MalletHead = new Vector3(0.28f, 0.12f, 0.12f);

        const float FootSink = 0.003f;
        const float JointDepth = 0.005f;

        static Func<Vector3, Vector2, Rect> Steel(string strip)
        {
            var strips = HallTrim.Load();
            return (_, size) => strips.Along(strip, 0f, size.x);
        }

        public static MeshDraft Bench()
        {
            const float leg = 0.06f, railThickness = 0.04f, railHeight = 0.08f, railCentre = BenchHeight - BenchTopThickness + JointDepth - railHeight / 2f, inset = 0.05f;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(new Vector3(0f, BenchHeight - BenchTopThickness / 2f, 0f), new Vector3(BenchWidth, BenchTopThickness, BenchDepth), 0.008f, Steel("steelLight"));
            var legX = BenchWidth / 2f - inset - leg / 2f;
            var legZ = BenchDepth / 2f - inset - leg / 2f;
            var legTop = BenchHeight - BenchTopThickness + JointDepth;
            foreach (var x in new[] { -legX, legX })
                foreach (var z in new[] { -legZ, legZ })
                    draft.Box(new Vector3(x, (legTop - FootSink) / 2f, z), new Vector3(leg, legTop + FootSink, leg), Steel("steelDark"));
            var longRail = 2f * legX - leg + 2f * JointDepth;
            var shortRail = 2f * legZ - leg + 2f * JointDepth;
            foreach (var sign in new[] { -1f, 1f })
            {
                draft.Box(new Vector3(0f, railCentre, sign * legZ), new Vector3(longRail, railHeight, railThickness), Steel("steelDark"));
                draft.Box(new Vector3(sign * legX, railCentre, 0f), new Vector3(railThickness, railHeight, shortRail), Steel("steelDark"));
            }
            return draft;
        }

        public static MeshDraft Crate(FacilityAtlas atlas, string region, float size, float chamfer)
        {
            var draft = new MeshDraft();
            draft.ChamferedBox(Vector3.up * (size / 2f), Vector3.one * size, chamfer, (_, face) => face.x < 2f * chamfer ? CrateRim(atlas[region]) : atlas[region]);
            return draft;
        }

        // The bevels take the painted rim's colour rather than a shrunken copy of the whole face.
        static Rect CrateRim(Rect face) => new Rect(face.x + face.width * 0.2f, face.y + face.height * 0.02f, face.width * 0.1f, face.height * 0.03f);

        public static MeshDraft Ball(FacilityAtlas atlas)
        {
            var draft = new MeshDraft();
            draft.Sphere(Vector3.up * BallRadius, BallRadius, 20, 12, atlas["ball"]);
            return draft;
        }

        public static MeshDraft Mallet(FacilityAtlas atlas)
        {
            var draft = new MeshDraft();
            draft.ChamferedBox(Vector3.up * (MalletHead.y / 2f), MalletHead, 0.012f,
                (normal, size) => Mathf.Abs(normal.z) > 0.5f ? atlas["malletSide"] : atlas.Swatch("amber", size.x, size.y));
            draft.UprightCylinder(Vector3.up * MalletHandleFoot, MalletHandleRadius, MalletHandleLength, 12, atlas.Swatch("rubber", 0.113f, MalletHandleLength));
            return draft;
        }
    }
}
