using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // The one style for everything players press, in metres. All of it wears HallTrim, so every copy shares one material.
    public static class ControlMeshes
    {
        public const float CapRadius = 0.055f, CapTravel = 0.012f, ButtonRadius = 0.08f, DeckTilt = 23f;
        public const float ConsoleDepth = 0.32f;
        const float FrontHeight = 0.8f, PlinthHeight = 0.1f, DeckThickness = 0.012f, Bevel = 0.012f;
        const float RingInner = 0.0575f, RingOuter = 0.0665f, RingHeight = 0.009f;
        // Buttons sit above the deck's middle, leaving room for their labels.
        public const float ButtonRise = 0.025f;
        const int Sides = 40;
        // Hides the join where one part stands in another.
        internal const float JointDepth = 0.004f;
        // Of the cap's side and of the gap round it, for MeshDraft.Turned.
        internal const float CapLean = 50f, GapLean = 80f;

        public enum Icon { StartStop, Reset, Slow, Take, Slide, Plain }

        static float SlopeRise => ConsoleDepth * Mathf.Tan(DeckTilt * Mathf.Deg2Rad);

        // The middle of the sloped deck's face, from the middle of the console's foot.
        public static Vector3 DeckMiddle => new Vector3(0f, FrontHeight + SlopeRise / 2f, 0f) + DeckTurn * Vector3.up * DeckThickness;
        public static Quaternion DeckTurn => Quaternion.Euler(-DeckTilt, 0f, 0f);

        internal static Rect Paint(string strip) => HallTrim.Load().Along(strip, 0.1f, 0.5f, 0.3f, 0.7f);

        // A cabinet on a recessed foot with a sloped dark deck, and a bezel for each button at `across` along it.
        public static MeshDraft Console(float width, IEnumerable<float> across)
        {
            var draft = new MeshDraft();
            draft.StartMetal();
            Rect dark = Paint("steelDark"), light = Paint("steelLight"), white = Paint("wallPanel");
            const float half = ConsoleDepth / 2f, recess = 0.04f;
            draft.Box(new Vector3(0f, PlinthHeight / 2f, 0f), new Vector3(width - 2f * recess, PlinthHeight + 2f * JointDepth, ConsoleDepth - 2f * recess), (_, __) => dark);
            draft.Folded(new[]
            {
                new Vector2(-half, PlinthHeight), new Vector2(-half, FrontHeight), new Vector2(half, FrontHeight + SlopeRise), new Vector2(half, PlinthHeight),
            }, width, Bevel, white);
            draft.Placement = Matrix4x4.TRS(DeckMiddle, DeckTurn, Vector3.one);
            const float margin = 0.03f;
            var deckDepth = ConsoleDepth / Mathf.Cos(DeckTilt * Mathf.Deg2Rad) - 2f * margin;
            draft.ChamferedBox(Vector3.down * (DeckThickness / 2f + JointDepth / 2f), new Vector3(width - 2f * margin, DeckThickness + JointDepth, deckDepth), 0.003f, (_, __) => dark);
            foreach (var spot in across)
            {
                draft.Placement = Matrix4x4.TRS(DeckMiddle + DeckTurn * new Vector3(spot, 0f, ButtonRise), DeckTurn, Vector3.one);
                // Bezel: up the outside, over a rounded lip and down to the ring the cap travels in.
                draft.Turned(new[]
                {
                    new Vector2(ButtonRadius, -JointDepth), new Vector2(ButtonRadius, 0.01f), new Vector2(0.0775f, 0.0138f), new Vector2(0.0735f, 0.015f),
                    new Vector2(0.0695f, 0.0138f), new Vector2(RingOuter, RingHeight),
                }, Sides, light);
                draft.Turned(new[] { new Vector2(RingOuter, RingHeight), new Vector2(RingInner, RingHeight), new Vector2(RingInner, -JointDepth) }, Sides, dark, wallsLean: GapLean);
            }
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        // The cap at rest, its icon printed on it.
        public static MeshDraft Cap(string strip, Icon icon)
        {
            const float top = 0.026f, lip = 0.005f, lift = 0.0006f;
            var draft = new MeshDraft();
            draft.StartMetal();
            var paint = Paint(strip);
            draft.Turned(new[]
            {
                new Vector2(CapRadius, -CapTravel), new Vector2(CapRadius, top - lip), new Vector2(CapRadius - lip * 0.3f, top - lip * 0.3f), new Vector2(CapRadius - lip, top),
            }, Sides, paint, wallsLean: CapLean);
            draft.Fan(Vector3.up * top, Vector3.up, Ring(CapRadius - lip, top, 0f, 360f, Sides).Take(Sides).ToArray(), _ => paint.center);
            var ink = Paint("steelDark").center;
            foreach (var piece in Pieces(icon, top + lift)) draft.Patch(piece, Vector3.up, piece.Select(_ => ink).ToArray());
            return draft;
        }

        // Lies just above the dark ring round the cap, shown while the button is lit.
        public static MeshDraft Glow()
        {
            var draft = new MeshDraft();
            draft.Turned(new[] { new Vector2(RingOuter - 0.0005f, RingHeight + 0.001f), new Vector2(RingInner + 0.0005f, RingHeight + 0.001f) }, Sides, new Rect(0f, 0f, 1f, 1f));
            return draft;
        }

        static IEnumerable<Vector3[]> Pieces(Icon icon, float height) =>
            icon switch
            {
                Icon.Reset => ResetIcon(height),
                Icon.Slow => SlowIcon(height),
                Icon.Take => TakeIcon(height),
                Icon.Slide => SlideIcon(height),
                Icon.Plain => Enumerable.Empty<Vector3[]>(),
                _ => StartStopIcon(height),
            };

        // A ball.
        static IEnumerable<Vector3[]> TakeIcon(float height)
        {
            yield return Ring(0.02f, height, 0f, 360f, Sides).Take(Sides).ToArray();
        }

        // Two arrows apart, as on a sliding door.
        static IEnumerable<Vector3[]> SlideIcon(float height)
        {
            foreach (var side in new[] { -1f, 1f })
                yield return new[] { new Vector3(side * 0.006f, height, -0.019f), new Vector3(side * 0.006f, height, 0.019f), new Vector3(side * 0.032f, height, 0f) };
        }

        // A bar holding back an arrow, as slow motion is drawn on a player.
        static IEnumerable<Vector3[]> SlowIcon(float height)
        {
            const float tall = 0.019f;
            yield return new[] { new Vector3(-0.021f, height, -tall), new Vector3(-0.021f, height, tall), new Vector3(-0.014f, height, tall), new Vector3(-0.014f, height, -tall) };
            yield return new[] { new Vector3(-0.006f, height, -tall), new Vector3(-0.006f, height, tall), new Vector3(0.026f, height, 0f) };
        }

        static IEnumerable<Vector3[]> StartStopIcon(float height)
        {
            const float tall = 0.017f;
            yield return new[] { new Vector3(-0.03f, height, -tall), new Vector3(-0.03f, height, tall), new Vector3(-0.002f, height, 0f) };
            yield return new[] { new Vector3(0.008f, height, -tall * 0.8f), new Vector3(0.008f, height, tall * 0.8f), new Vector3(0.032f, height, tall * 0.8f), new Vector3(0.032f, height, -tall * 0.8f) };
        }

        // Three quarters of a circle with an arrowhead.
        static IEnumerable<Vector3[]> ResetIcon(float height)
        {
            const float inner = 0.0165f, outer = 0.0235f, middle = (inner + outer) / 2f, head = 0.0115f, start = 60f, end = 340f;
            const int steps = 20;
            var inside = Ring(inner, height, start, end, steps);
            var outside = Ring(outer, height, start, end, steps);
            for (var index = 0; index < steps; index++) yield return new[] { inside[index], outside[index], outside[index + 1], inside[index + 1] };
            var tip = Ring(middle, height, end, end + 45f, 1)[1];
            yield return new[] { Ring(middle - head, height, end, end, 1)[0], Ring(middle + head, height, end, end, 1)[0], tip };
        }

        static Vector3[] Ring(float radius, float height, float from, float to, int steps) => Enumerable.Range(0, steps + 1).Select(index =>
        {
            var angle = Mathf.Lerp(from, to, index / (float)steps) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(angle) * radius, height, Mathf.Cos(angle) * radius);
        }).ToArray();
    }
}
