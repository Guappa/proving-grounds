using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BS;
using SideQuest.FlexaBody;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // Presses every button that could swap a gun, with each gun in each hand, and reads what the app may still do with B and the left stick's press: one line a check in `Temp`, END last.
    public static class GunSwapTrials
    {
        const float SwapSettles = 0.5f, FirstWait = 20f, StunLasts = 7f;

        static readonly (string words, HandSide hand, ButtonType button, HandSide? holder, bool isSwap)[] Presses =
        {
            ("B with nobody holding it", HandSide.RIGHT, ButtonType.SECONDARY, null, false),
            ("B, held in the right", HandSide.RIGHT, ButtonType.SECONDARY, HandSide.RIGHT, true),
            ("B, held in the left", HandSide.RIGHT, ButtonType.SECONDARY, HandSide.LEFT, true),
            ("left stick's press, held in the left", HandSide.LEFT, ButtonType.THUMBSTICKCLICK, HandSide.LEFT, true),
            ("left stick's press, held in the right", HandSide.LEFT, ButtonType.THUMBSTICKCLICK, HandSide.RIGHT, false),
            ("right stick's press, held in the left", HandSide.RIGHT, ButtonType.THUMBSTICKCLICK, HandSide.LEFT, false),
            ("A, held in the right", HandSide.RIGHT, ButtonType.PRIMARY, HandSide.RIGHT, false),
            ("X, held in the left", HandSide.LEFT, ButtonType.PRIMARY, HandSide.LEFT, false),
            ("Y, held in the left", HandSide.LEFT, ButtonType.SECONDARY, HandSide.LEFT, false),
        };

        sealed class Gun
        {
            internal readonly string Name;
            internal readonly Transform Body;
            internal readonly GameObject Grip;
            readonly VariableDeclarations state;
            readonly string mode;

            internal Gun(string root, string name, string mode)
            {
                (Name, this.mode, Body) = (name, mode, GameObject.Find($"{root}/{name}").transform);
                state = Variables.Object(Body.gameObject);
                Grip = state.Get<GameObject>(PhaserGun.HeadsetGrip);
            }

            internal string Mode => state.Get<string>(mode);
            internal bool IsHeld => state.Get<bool>("held");
            internal void Grab(HandSide hand) => LatchkeyTrials.Press("OnGrab", Grip, hand);
            internal void LetGo(HandSide hand) => LatchkeyTrials.Press("OnRelease", Grip, hand);
        }

        static bool IsBKept => ActionsSystem.Blocker_RightSecondary.All;
        static bool IsStickKept => ActionsSystem.Blocker_LeftThumbstickClick.All;

        public static void Start(string file)
        {
            var path = DoorwayTrials.Prepare(file);
            DoorwayTrials.Run(path, new List<IEnumerator> { ResizerTrials.Flat(Trial(path)) }.GetEnumerator());
        }

        static void Send(HandSide hand, ButtonType button) => EventBus.Trigger("OnControllerButtonPressed", new CustomEventArgs("", new object[] { (int)button, (int)hand }));

        static IEnumerator Trial(string path)
        {
            void Say(bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");
            void Keeps(string when, bool isB, bool isStick) => Say(IsBKept == isB && IsStickKept == isStick, $"{when}: the gun keeps B {IsBKept}, the stick's press {IsStickKept}");
            var latchkey = new Gun(Latchkey.Root, Latchkey.GunName, "next");
            var resizer = new Gun(Resizer.Root, Resizer.GunName, "mode");
            yield return Mathf.Max(0f, FirstWait - Time.timeSinceLevelLoad);
            foreach (var gun in new[] { latchkey, resizer })
            {
                foreach (var (words, hand, button, holder, isSwap) in Presses)
                {
                    if (holder is HandSide holds) gun.Grab(holds);
                    yield return 0.1f;
                    Keeps($"{gun.Name}, {words}", holder != null, holder == HandSide.LEFT);
                    var before = gun.Mode;
                    Send(hand, button);
                    yield return SwapSettles;
                    Say(before != gun.Mode == isSwap, $"{gun.Name}, {words}: {before} to {gun.Mode}");
                    if (holder is HandSide held) gun.LetGo(held);
                    yield return 0.1f;
                    Keeps($"{gun.Name} let go", false, false);
                }
                foreach (var (from, to) in new[] { (HandSide.LEFT, HandSide.RIGHT), (HandSide.RIGHT, HandSide.LEFT) })
                {
                    gun.Grab(from);
                    yield return 0.1f;
                    gun.Grab(to);
                    gun.LetGo(from);
                    yield return 0.1f;
                    Keeps($"{gun.Name} passed {from} to {to}", true, to == HandSide.LEFT);
                    var before = gun.Mode;
                    Send(HandSide.RIGHT, ButtonType.SECONDARY);
                    yield return SwapSettles;
                    Say(before != gun.Mode, $"{gun.Name} passed {from} to {to}, B: {before} to {gun.Mode}");
                    gun.LetGo(to);
                    yield return 0.1f;
                    Keeps($"{gun.Name} let go after the pass", false, false);
                }
            }
            foreach (var (left, right) in new[] { (latchkey, resizer), (resizer, latchkey) })
                foreach (var isLeftFirst in new[] { true, false })
                {
                    left.Grab(HandSide.LEFT);
                    right.Grab(HandSide.RIGHT);
                    yield return 0.1f;
                    var before = (left.Mode, right.Mode);
                    Send(HandSide.RIGHT, ButtonType.SECONDARY);
                    yield return SwapSettles;
                    Say(before.Item1 != left.Mode && before.Item2 != right.Mode, $"{left.Name} left and {right.Name} right, B: {before} to {(left.Mode, right.Mode)}");
                    var (first, firstHand, last, lastHand) = isLeftFirst ? (left, HandSide.LEFT, right, HandSide.RIGHT) : (right, HandSide.RIGHT, left, HandSide.LEFT);
                    first.LetGo(firstHand);
                    yield return 0.1f;
                    Keeps($"{first.Name} let go, {last.Name} still in the {lastHand}", true, !isLeftFirst);
                    last.LetGo(lastHand);
                    yield return 0.1f;
                    Keeps("both let go", false, false);
                }
            foreach (var gun in new[] { latchkey, resizer })
            {
                yield return CarryTrials.PickUp(gun.Body.Find(GunGrips.FlatScreen).GetComponent<Collider>());
                yield return SwapSettles;
                Say(gun.IsHeld && IsBKept, $"{gun.Name} taken by the hand: held {gun.IsHeld}, keeps B {IsBKept}");
                CarryPeopleTrials.Stun();
                yield return SwapSettles;
                Say(IsBKept == gun.IsHeld, $"{gun.Name}, stunned: held {gun.IsHeld}, keeps B {IsBKept}");
                yield return StunLasts;
                var hand = BSFlexaPlayer.Instance.RightGrabHand;
                if (hand.IsGrabbing) hand.ReleaseGrab();
                yield return SwapSettles;
                Say(!gun.IsHeld && !IsBKept, $"{gun.Name} let go by the hand: held {gun.IsHeld}, keeps B {IsBKept}");
            }
        }
    }
}
