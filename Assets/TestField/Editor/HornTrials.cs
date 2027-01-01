using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using SideQuest.FlexaBody;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // Does a cart's horn answer a left click, whatever happened before the driver sat down? The click goes the whole way, through the
    // page. One line a check in `Temp/<file>.txt`, END last. Alone in the room.
    public static class HornTrials
    {
        const int TrialPointer = 77;
        // Past any order given earlier in the same run.
        static int orders = 5000;
        const float SitsWithin = 3f, HonksWithin = 1f, Settle = 0.6f, StunLasts = 7f, HoldsFor = 40f;

        static readonly Vector3 Open = new Vector3(40f, 0f, 60f);

        static string InHand
        {
            get
            {
                var hand = Variables.Object(CarryOnTeleport.Root()).Get("right" + CarryOnTeleport.Hand) as Rigidbody;
                var joint = hand == null ? null : hand.GetComponent<ConfigurableJoint>();
                return hand == null ? "no hand found" : joint == null || joint.connectedBody == null ? "nothing" : joint.connectedBody.name;
            }
        }

        // `parts`: plain, hidden (a button that goes away under the pointer), guns (a gun that leaves the hand by itself), frost or latchkey (that gun alone), resizer (the resizer alone, traced), jam (does a gun in the driver's hand push the cart), carts (all four, also resized and sent home), gun (one held while driving), taken (player 2 takes one out of the hand; needs two players), others (player 2 drives each cart first), hold (the horn stays down for a joiner to hear).
        public static void Start(string file, string parts)
        {
            var path = DoorwayTrials.Prepare(file);
            var trials = new Dictionary<string, Func<string, IEnumerator>> { ["plain"] = to => Honks(to, "HillCart", "nothing before"), ["hidden"] = Hidden, ["guns"] = to => GunsGone(to, null), ["frost"] = to => GunsGone(to, "Frost crystal 1"), ["latchkey"] = to => GunsGone(to, "LatchkeyGun"), ["resizer"] = Resizer, ["jam"] = Jam, ["carts"] = Carts, ["gun"] = Held, ["taken"] = Taken, ["others"] = Others, ["hold"] = Hold };
            DoorwayTrials.Run(path, parts.Split(',').Select(part => ResizerTrials.Flat(trials[part](path))).GetEnumerator());
        }

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");

        static void Note(string path, string words) => File.AppendAllText(path, $"-- {words}\n");

        static void Click(bool down)
        {
            if (down) BSScene.Instance().link.OnKeyPress(KeyCode.Mouse0);
            else BSScene.Instance().link.OnKeyRelease(KeyCode.Mouse0);
        }

        static void Point(GameObject at) => BSScene.ReportPointerHover(TrialPointer, HandSide.RIGHT, at, at != null ? at.transform.position : Vector3.zero, Vector3.up);

        static IEnumerator Honks(string path, string cart, string before, bool wanted = true)
        {
            var seat = GameObject.Find(cart).GetComponentInChildren<BSSeat>();
            yield return BringAlong(cart);
            WatcherTrials.Ride(cart);
            for (var asked = Time.time; !seat.IsOccupiedByLocalPlayer && Time.time - asked < SitsWithin;) yield return 0f;
            yield return Settle;
            var horn = GameObject.Find(cart).transform.Find(CartHorn.HolderName);
            var (honk, steady) = (horn.Find("Honk").GetComponent<AudioSource>(), horn.Find("Steady honk").GetComponent<AudioSource>());
            Click(true);
            var hasHonked = false;
            var loudest = 0f;
            for (var pressed = Time.time; Time.time - pressed < HonksWithin;)
            {
                hasHonked |= honk.isPlaying && honk.volume > 0.01f;
                loudest = Mathf.Max(loudest, steady.volume);
                yield return 0f;
            }
            Click(false);
            yield return Settle;
            var isSteady = loudest > 0.01f;
            Say(path, seat.IsOccupiedByLocalPlayer && hasHonked == wanted && isSteady == wanted && steady.volume < 0.01f,
                $"{cart} after {before}: seated {seat.IsOccupiedByLocalPlayer}, honk {hasHonked}, held tone {isSteady}, quiet after {steady.volume < 0.01f} | in the hand {InHand}");
            yield return GetOff();
        }

        // A player walks up to a cart with what they hold. Moved there in one step, it stays behind a wall and its pull drags cart and rider away.
        static IEnumerator BringAlong(string cart)
        {
            var hand = BSFlexaPlayer.Instance.RightGrabHand;
            if (!hand.IsGrabbing) yield break;
            var held = ThingSizeTrials.Body(InHand);
            PlaySteps.Stand(GameObject.Find(cart).transform.TransformPoint(new Vector3(-1f, 0.1f, 0f)));
            yield return 0f;
            ThingSizeTrials.Stand(held, Camera.main.transform.TransformPoint(CarryTrials.PicksUpFrom), held.rotation);
            yield return 1f;
        }

        static IEnumerator GetOff()
        {
            DoorwayTrials.Keys(UnityEngine.InputSystem.Key.Space);
            yield return 0.12f;
            DoorwayTrials.Keys();
            yield return 2.5f;
        }

        static IEnumerator Hidden(string path)
        {
            foreach (var size in new[] { 2f, 0.5f })
            {
                CarryPeopleTrials.Become(size);
                yield return 4f;
                var game = Variables.Object(GameObject.Find(PlayerSize.Root));
                var button = game.Get<GameObject>("button");
                Note(path, $"at size {game.Get<float>(PlayerSize.Size)} the button shows {button.activeInHierarchy}");
                Point(button);
                yield return 0.2f;
                Note(path, $"pointed at it: in the hand {InHand}");
                BSScene.Instance().Click(button, button.transform.position, Vector3.up);
                for (var pressed = Time.time; button.activeInHierarchy && Time.time - pressed < 5f;) yield return 0f;
                Point(null);
                yield return 2f;
                Note(path, $"gone {!button.activeInHierarchy}, pointer on nothing: in the hand {InHand}");
                yield return Honks(path, "HillCart", $"BACK TO NORMAL SIZE from {size}");
                Note(path, "now over another button and off it again");
                var start = UnityEngine.Object.FindObjectsByType<BSObjectId>(FindObjectsSortMode.None).First(item => item.name == "Start");
                Point(start.gameObject);
                yield return 0.2f;
                Point(null);
                yield return 0.2f;
                yield return Honks(path, "HillCart", "another button pointed at and left");
            }
        }

        // The resizer alone, with the cart, the gun and the player written down every frame.
        static IEnumerator Resizer(string path)
        {
            var (cart, gun) = (ThingSizeTrials.Body("HillCart"), ThingSizeTrials.Body("ResizerGun"));
            var seat = cart.GetComponentInChildren<BSSeat>();
            var trace = new StreamWriter(path.Replace(".txt", "-trace.txt"));
            var last = 0;
            UnityEditor.EditorApplication.CallbackFunction write = () =>
            {
                if (Time.frameCount == last || Camera.main == null) return;
                last = Time.frameCount;
                trace.WriteLine($"{Time.time:0.000} cart {cart.position:0.00} v {cart.linearVelocity.magnitude:0.0} size {cart.transform.lossyScale.x:0.00} seated {seat.IsOccupiedByLocalPlayer} still {cart.isKinematic} | gun {gun.position:0.00} v {gun.linearVelocity.magnitude:0.0} | head {Camera.main.transform.position:0.00} | hand {InHand}");
            };
            UnityEditor.EditorApplication.update += write;
            yield return GunsGone(path, "ResizerGun");
            UnityEditor.EditorApplication.update -= write;
            trace.Dispose();
        }

        // A hand that pulls a gun through the cart it sits in would push the cart along with itself. Sat into from near and far, from each side.
        static IEnumerator Jam(string path)
        {
            const int rounds = 8;
            const float carriedFor = 2.5f, movesAtMost = 0.5f;
            var cart = ThingSizeTrials.Body("HillCart");
            var seat = cart.GetComponentInChildren<BSSeat>();
            var home = (cart.position, cart.rotation);
            foreach (var name in new[] { "ResizerGun", "Phaser", "LatchkeyGun" })
            {
                var body = ThingSizeTrials.Body(name);
                var grip = body.GetComponentsInChildren<BSHeldEvents>().First(held => held.name == GunGrips.FlatScreen);
                var shelf = (body.position, body.rotation);
                for (var round = 0; round < rounds; round++)
                {
                    PlaySteps.Teleport(home.position + Quaternion.Euler(0f, round * 360f / rounds, 0f) * Vector3.forward * (round % 2 == 0 ? 2f : 5f) + Vector3.up * 0.1f, Vector3.forward);
                    yield return 1f;
                    if (!BSFlexaPlayer.Instance.RightGrabHand.IsGrabbing) yield return PickUp(path, grip);
                    yield return BringAlong("HillCart");
                    WatcherTrials.Ride("HillCart");
                    var (fastest, farthest) = (0f, 0f);
                    for (var began = Time.time; Time.time - began < carriedFor;)
                    {
                        fastest = Mathf.Max(fastest, cart.linearVelocity.magnitude);
                        farthest = Mathf.Max(farthest, Vector3.Distance(cart.position, home.position));
                        yield return 0f;
                    }
                    Say(path, farthest < movesAtMost, $"{name}, round {round}: seated {seat.IsOccupiedByLocalPlayer}, fastest {fastest:0.0} m/s, moved {farthest:0.00} m, in the hand {InHand}");
                    yield return GetOff();
                    ThingSizeTrials.Stand(cart, home.position, home.rotation);
                }
                if (BSFlexaPlayer.Instance.RightGrabHand.IsGrabbing) BSFlexaPlayer.Instance.RightGrabHand.ReleaseGrab();
                yield return Settle;
                ThingSizeTrials.Stand(body, shelf.position, shelf.rotation);
            }
        }

        // `only`: one gun's name, or null for all four.
        static IEnumerator GunsGone(string path, string only)
        {
            foreach (var grip in UnityEngine.Object.FindObjectsByType<BSHeldEvents>(FindObjectsSortMode.None).Where(held => held.name == GunGrips.FlatScreen && held.isActiveAndEnabled && (only == null || held.GetComponentInParent<Rigidbody>().name == only)).ToArray())
            {
                var body = grip.GetComponentInParent<Rigidbody>();
                var gun = body.gameObject;
                var name = gun.name;
                var home = (body.position, body.rotation);
                foreach (var way in new[] { "let go", "moved home", "player teleported", "stunned", "player shrunk", "player grown", "sat in a cart" })
                {
                    PlaySteps.Teleport(Open, Vector3.forward);
                    yield return 1.5f;
                    yield return PickUp(path, grip);
                    var hand = BSFlexaPlayer.Instance.RightGrabHand;
                    if (way == "let go" && hand.IsGrabbing) hand.ReleaseGrab();
                    if (way == "moved home") ThingSizeTrials.Stand(body, home.position, home.rotation);
                    if (way == "player teleported") PlaySteps.Teleport(Open + Vector3.right * 20f, Vector3.forward);
                    if (way == "stunned") CarryPeopleTrials.Stun();
                    if (way == "player shrunk") CarryPeopleTrials.Become(0.25f);
                    if (way == "player grown") CarryPeopleTrials.Become(4f);
                    if (way == "sat in a cart") WatcherTrials.Ride("HillCart");
                    yield return way == "stunned" ? StunLasts : 5f;
                    var stillHeld = hand.IsGrabbing;
                    if (way == "sat in a cart") yield return GetOff();
                    yield return Honks(path, "HillCart", $"the {name}, {way}, held {stillHeld}", !stillHeld);
                    if (hand.IsGrabbing) hand.ReleaseGrab();
                    yield return Settle;
                    if (stillHeld) yield return Honks(path, "HillCart", $"the {name}, {way}, then let go");
                    CarryPeopleTrials.Become(1f);
                    if (way.StartsWith("player ")) yield return 4f;
                    ThingSizeTrials.Stand(body, home.position, home.rotation);
                }
            }
        }

        // Somebody else's gun can't be taken in the frame it is asked for.
        static IEnumerator PickUp(string path, BSHeldEvents grip)
        {
            grip.GetComponentInParent<BSSyncedObject>()._TakeOwnership();
            yield return 1.5f;
            yield return CarryTrials.PickUp(grip.GetComponent<Collider>());
            yield return 1.5f;
            Say(path, BSFlexaPlayer.Instance.RightGrabHand.IsGrabbing, $"picked up: in the hand {InHand}");
        }

        static IEnumerator Taken(string path)
        {
            foreach (var name in new[] { "Frost crystal 1", "Phaser", "ResizerGun" })
            {
                PlaySteps.Teleport(Open, Vector3.forward);
                yield return 1.5f;
                var grip = UnityEngine.Object.FindObjectsByType<BSHeldEvents>(FindObjectsSortMode.None).First(held => held.name == GunGrips.FlatScreen && held.GetComponentInParent<Rigidbody>().name == name);
                var hand = BSFlexaPlayer.Instance.RightGrabHand;
                yield return PickUp(path, grip);
                WatcherTrials.Order(orders++, $"take {name}");
                for (var asked = Time.time; hand.IsGrabbing && Time.time - asked < 12f;) yield return 0f;
                yield return 2f;
                Say(path, !hand.IsGrabbing, $"{name}, taken by player 2: in the hand {InHand}");
                yield return Honks(path, "HillCart", $"player 2 took the {name}");
                WatcherTrials.Order(orders++, "drop");
                yield return 3f;
            }
        }

        static IEnumerator Carts(string path)
        {
            foreach (var cart in new[] { "HillCart", "HillCart2", "HillCart3", "HillCart4" })
            {
                yield return Honks(path, cart, "nothing before");
                var body = ThingSizeTrials.Body(cart);
                foreach (var grows in new[] { true, false })
                {
                    ThingSizeTrials.Shoot(body, grows);
                    yield return ThingSizeTrials.NextShot;
                    yield return Honks(path, cart, $"a shot to size {ThingSizeTrials.Size(body):0.00}");
                }
                SendHome(cart);
                yield return 3f;
                yield return Honks(path, cart, "going home");
            }
        }

        // As the host's page sends it, to listeners of that id alone and to those that compare it.
        static void SendHome(string cart)
        {
            var told = new CustomEventArgs($"{cart}:home", new object[] { "1" });
            EventBus.Trigger(new EventHook("OnJsReturnValue", null, told.name), told);
            EventBus.Trigger("OnJsReturnValue", told);
        }

        static IEnumerator Others(string path)
        {
            foreach (var cart in new[] { "HillCart", "HillCart2", "HillCart3", "HillCart4" })
            {
                WatcherTrials.Order(orders++, $"ride {cart}");
                yield return 5f;
                Note(path, $"player 2 in {cart}: {GameObject.Find(cart).GetComponentInChildren<BSSeat>().IsOccupiedByOther}");
                WatcherTrials.Order(orders++, "click down");
                yield return 1f;
                WatcherTrials.Order(orders++, "click up");
                yield return 1f;
                WatcherTrials.Order(orders++, "getup");
                yield return 4f;
                yield return Honks(path, cart, "player 2 drove it");
            }
        }

        static IEnumerator Hold(string path)
        {
            WatcherTrials.Ride("HillCart");
            yield return SitsWithin;
            Click(true);
            yield return Settle;
            Note(path, "horn down");
            WatcherTrials.Order(orders++, "rejoin");
            yield return HoldsFor;
            Click(false);
            Note(path, "horn up");
            yield return 2f;
            yield return GetOff();
        }

        static IEnumerator Held(string path)
        {
            var gun = GameObject.Find("Phaser");
            var home = (gun.transform.position, gun.transform.rotation);
            yield return PickUp(path, gun.transform.Find(GunGrips.FlatScreen).GetComponent<BSHeldEvents>());
            yield return Honks(path, "HillCart", "a gun taken along", false);
            Note(path, $"in the hand after the ride {BSFlexaPlayer.Instance.RightGrabHand.IsGrabbing}");
            if (BSFlexaPlayer.Instance.RightGrabHand.IsGrabbing) BSFlexaPlayer.Instance.RightGrabHand.ReleaseGrab();
            yield return Settle;
            ThingSizeTrials.Stand(gun.GetComponent<Rigidbody>(), home.position, home.rotation);
            yield return Honks(path, "HillCart", "the gun let go");
        }
    }
}
