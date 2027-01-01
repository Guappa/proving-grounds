using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TestField.Building
{
    // One player drives, carries and shoots while both copies write what they show every frame, so what a watcher hears can be set beside what really happened.
    // Player 2 is Unity's Multiplayer Play Mode copy of this editor: it writes by itself and obeys `Temp/watcher-order-2.txt`, a third copy `-3`.
    [InitializeOnLoad]
    public static class WatcherTrials
    {
        const string ClonesFolder = "/Library/VP/", OrdersTo = "watcher-order-", ToldFile = "watcher-told.txt";
        const float StepUp = 1.4f;
        const double WritesEvery = 1d;

        static readonly string[] Followed = { "CartTrial/HillCart", "CartTrial/HillCart2", "TestBoat/Boat", "LookSample/Ball4Kg" };
        // The copy player 2 always runs in; any other is player 3.
        const string SecondPlayer = "mppma2f3a8da";
        internal static int PlayerNumber => !IsClone ? 1 : Application.dataPath.Contains(SecondPlayer) ? 2 : 3;
        internal static bool IsClone => Application.dataPath.Contains(ClonesFolder);
        internal static string TempFolder => (IsClone ? Application.dataPath.Substring(0, Application.dataPath.IndexOf(ClonesFolder, StringComparison.Ordinal)) : Path.GetDirectoryName(Application.dataPath)) + "/Temp/";

        static WatcherTrials()
        {
            if (IsClone) EditorApplication.playModeStateChanged += change => { if (change == PlayModeStateChange.EnteredPlayMode) Write($"watcher-{PlayerNumber}", true); };
        }

        // Writes this copy's things until Play mode stops, one line a frame.
        public static void Write(string file, bool obeys)
        {
            var path = TempFolder + file + ".txt";
            File.WriteAllText(path, "");
            var lines = new List<string>();
            var lastFrame = -1;
            var lastOrder = File.Exists(TempFolder + OrderFile(PlayerNumber)) ? File.ReadAllText(TempFolder + OrderFile(PlayerNumber)).Trim() : "";
            var writeAt = 0d;
            var bodies = Followed.Select(name => GameObject.Find(name).transform).ToArray();
            var doorways = GameObject.Find(Latchkey.Root).GetComponentsInChildren<BSTeleporter>(true);
            EditorApplication.CallbackFunction step = null;
            step = () =>
            {
                if (!EditorApplication.isPlaying)
                {
                    EditorApplication.update -= step;
                    return;
                }
                EditorApplication.QueuePlayerLoopUpdate();
                if (!PlaySteps.IsReady || Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                try
                {
                    lines.Add(Line(bodies, doorways));
                    if (EditorApplication.timeSinceStartup < writeAt) return;
                    writeAt = EditorApplication.timeSinceStartup + WritesEvery;
                    File.AppendAllLines(path, lines);
                    lines.Clear();
                    if (!obeys || !File.Exists(TempFolder + OrderFile(PlayerNumber))) return;
                    var order = File.ReadAllText(TempFolder + OrderFile(PlayerNumber)).Trim();
                    if (order == lastOrder) return;
                    lastOrder = order;
                    lines.Add("# obeys " + order);
                    Obey(order.Split(' ').Skip(1).ToArray());
                }
                catch (IOException) { }
                catch (Exception fault)
                {
                    lines.Add("# " + fault.ToString().Replace("\r", "").Replace('\n', ' '));
                }
            };
            EditorApplication.update += step;
        }

        static string Line(Transform[] bodies, BSTeleporter[] doorways)
        {
            var words = new List<string> { Number(DateTime.UtcNow.TimeOfDay.TotalSeconds), Number(Time.time) };
            foreach (var body in bodies)
            {
                var state = Variables.Object(body.gameObject);
                var ride = body.Find("Ride sounds");
                var motor = ride == null ? null : Variables.Object(ride.gameObject);
                words.Add(string.Join(",", Spot(body.position), body.GetComponent<Rigidbody>().isKinematic ? "1" : "0", Number(state.Get<float>("hitQuietUntil")),
                    motor == null ? "0" : Number(motor.Get<float>("driving")), motor == null ? "0" : Number(motor.Get<float>("boosting")), motor == null ? "0" : Number(motor.Get<float>("pace")), Extras(body)));
            }
            foreach (var doorway in doorways) words.Add(Spot(doorway.transform.position) + "," + (doorway.enabled ? "1" : "0"));
            words.Add(PuzzleRoomDoorTrials.CubeState());
            var other = BSScene.Instance().users.FirstOrDefault(user => !user.isLocal);
            words.Add(other == null || other.Head == null ? "nobody" : Spot(other.Head.position));
            words.Add(Spot(Camera.main.transform.position));
            return string.Join(" ", words);
        }

        // A cart's honk, steady horn, headlights and the speed on its dash.
        static string Extras(Transform cart)
        {
            var horn = cart.Find(CartHorn.HolderName);
            if (horn == null) return "0,0,0,0";
            return string.Join(",", horn.Find("Honk").GetComponent<AudioSource>().isPlaying ? "1" : "0", Number(horn.Find("Steady honk").GetComponent<AudioSource>().volume),
                Variables.Object(cart.Find(CartLamps.HolderName).gameObject).Get<bool>(CartLamps.Lit) ? "1" : "0", Number(Variables.Object(cart.Find("Look/" + CartDash.Name).gameObject).Get<float>("kmh")));
        }

        static string Spot(Vector3 spot) => $"{Number(spot.x)},{Number(spot.y)},{Number(spot.z)}";

        static string Number(double number) => number.ToString("0.000", CultureInfo.InvariantCulture);

        // Numbered, so that the same order can be given twice.
        public static void Order(int number, string words, int player = 2) => File.WriteAllText(TempFolder + OrderFile(player), $"{number} {words}");

        static string OrderFile(int player) => OrdersTo + player + ".txt";

        internal static void Obey(string[] words)
        {
            var (order, rest) = (words[0], words.Skip(1).ToArray());
            if (order == "shoot") Shoot(new Vector3(-26f, 1.4f, 16f), new Vector3(-26f, 1.2f, 20f));
            else if (order == "rejoin") Overlay("Rejoin");
            else if (order == "leave" || order == "join") Overlay("LeaveOrJoin");
            else if (order == "take") Take(string.Join(" ", rest));
            else if (order == "drop") BSFlexaPlayer.Instance.RightGrabHand.ReleaseGrab();
            else if (order == "ride") Ride(rest[0]);
            else if (order == "keys") Keys(Array.ConvertAll(rest, key => (Key)Enum.Parse(typeof(Key), key)));
            else if (order == "click") Click(rest[0] == "down");
            else if (order == "stand") PlaySteps.Stand(new Vector3(Parsed(rest[0]), rest.Length > 2 ? Parsed(rest[2]) : 0.1f, Parsed(rest[1])));
            else if (order == "press") PlaySteps.Press(GameObject.Find(rest[0]).transform, rest[1]);
            else if (order == "tell") File.AppendAllText(TempFolder + ToldFile, Standing(rest[0]) + "\n");
            else if (order == "room") File.AppendAllText(TempFolder + ToldFile, PuzzleRoomDoorTrials.Standing() + "\n");
            else if (order == "resize") ResizerTrials.ShootOther();
            else if (order == "normal") ResizerTrials.PressNormalSize();
            else if (order == "size") File.AppendAllText(TempFolder + ToldFile, ResizerTrials.Standing() + "\n");
            else if (order == "things") File.AppendAllText(TempFolder + ToldFile, ThingSizeTrials.Standing() + "\n");
            else if (order == "where") File.AppendAllText(TempFolder + ToldFile, ThingSizeTrials.Whereabouts(string.Join(" ", rest).Split(',')) + "\n");
            else if (order == "strike") ThingSizeTrials.Strike(string.Join(" ", rest.Skip(1)), rest[0] == "grow");
            else if (order == "follow") SmoothSizeTrials.Follow(rest[0] + "-" + PlayerNumber, Parsed(rest[1]), string.Join(" ", rest.Skip(2)).Split(','));
            else if (order == "show") File.AppendAllText(TempFolder + ToldFile, StunTrials.Show(rest[0], string.Join(" ", rest.Skip(1))) + "\n");
            else if (order == "become") CarryPeopleTrials.Become(Parsed(rest[0]));
            else if (order == "lift") CarryPeopleTrials.PickUpOther();
            else if (order == "throw") CarryPeopleTrials.Throw(new Vector3(Parsed(rest[0]), Parsed(rest[1]), Parsed(rest[2])));
            else if (order == "puton") CarryPeopleTrials.PutOn(rest[0]);
            else if (order == "look") CarryPeopleTrials.Look(Parsed(rest[0]));
            else if (order == "turn") CarryPeopleTrials.Turn(Parsed(rest[0]));
            else if (order == "riding") File.AppendAllText(TempFolder + ToldFile, CarryPeopleTrials.Riding() + "\n");
            else if (order == "track") CarryPeopleTrials.Track(rest[0] + "-" + PlayerNumber);
            else if (order == "untrack") CarryPeopleTrials.Untrack();
            else if (order == "check") CarryPeopleTrials.CheckStanding(TempFolder + ToldFile, string.Join(" ", rest));
            else if (order == "view") CarryPeopleTrials.TakeView(rest[0] + "-" + PlayerNumber);
            else if (order == "getup") CarryPeopleTrials.GetUp();
            else if (order == "stun") CarryPeopleTrials.Stun();
            else if (order == "wall") BreakTheWallsTrials.Strike(Array.ConvertAll(rest, int.Parse));
            else if (order == "walls") BreakTheWallsTrials.Watch(rest[0] + "-" + PlayerNumber);
            else if (order == "teleport") PlaySteps.Teleport(new Vector3(Parsed(rest[0]), Parsed(rest[1]), Parsed(rest[2])), Quaternion.Euler(0f, rest.Length > 3 ? Parsed(rest[3]) : 0f, 0f) * Vector3.forward);
            else if (order == "melting") FrostTrials.Film($"{rest[0]}-{PlayerNumber}", new Vector3(Parsed(rest[1]), Parsed(rest[2]), Parsed(rest[3])), new Vector3(Parsed(rest[4]), Parsed(rest[5]), Parsed(rest[6])), Parsed(rest[7]), Parsed(rest[8]), Parsed(rest[9]), false);
            else if (order == "carried") File.AppendAllText(TempFolder + ToldFile, CarryPeopleTrials.Standing() + "\n");
            else throw new ArgumentException($"No order '{order}': use become <size>, lift, throw <x> <y> <z>, puton <head|left|right>, look <degrees up>, turn <heading>, riding, carried, track <file>, untrack, check <words>, getup, stun, wall <panel ...>, walls <file>, teleport <x> <y> <z> [<heading>], resize, normal, size, things, where <thing,thing>, strike <grow or shrink> <thing>, shoot, rejoin, leave, join, take <thing>, drop, ride <vehicle>, keys <key ...>, click down, click up, stand <x> <z> [<height>], press <game> <button>, tell <game>, show <name> <thing> or room.");
        }

        static float Parsed(string number) => float.Parse(number, CultureInfo.InvariantCulture);

        // How a game stands on this copy: its board's line and every variable that differs between players when something is wrong.
        public static string Standing(string game)
        {
            var root = GameObject.Find(game).transform;
            var state = root.GetComponentsInChildren<Variables>(true).First(holder => holder.declarations.IsDefined("running")).declarations;
            return $"{game} {Number(Time.time)} \"{root.Find("Board/Line").GetComponent<TMPro.TMP_Text>().text}\" " + string.Join(" ", state.Select(entry => entry.name + "=" + Said(entry.value)));
        }

        static string Said(object value)
        {
            if (value is GameObject item) return Spot(item.transform.position) + (item.activeInHierarchy ? "" : " off");
            if (value is Component part) return part == null ? "none" : Spot(part.transform.position);
            if (value is float number) return Number(number);
            if (value is System.Collections.IList list) return "[" + string.Join("; ", list.Cast<object>().Select(Said)) + "]";
            return value == null ? "none" : value.ToString();
        }

        // Gets on where the vehicle stands, from its left side.
        public static void Ride(string vehicle)
        {
            var target = GameObject.Find(vehicle + "Ride").transform;
            var body = target.GetComponentInParent<Rigidbody>().transform;
            PlaySteps.Stand(body.TransformPoint(new Vector3(-1f, 0.1f, 0f)));
            BSScene.Instance().Click(target.gameObject, target.position, Vector3.up);
        }

        static void Overlay(string press)
        {
            var overlay = AppDomain.CurrentDomain.GetAssemblies().First(assembly => assembly.GetName().Name == "BS.SDK.LocalMultiplayer").GetTypes().First(type => type.Name == "OverlayModule");
            overlay.GetMethod(press).Invoke(UnityEngine.Object.FindFirstObjectByType(overlay), null);
        }

        // Into the right hand, out of the air in front of the player.
        public static void Take(string thing)
        {
            var body = GameObject.Find(thing);
            body.GetComponent<BSSyncedObject>()._TakeOwnership();
            CarryTrials.PickUp(body.GetComponentInChildren<Collider>()).MoveNext();
        }

        public static void Keys(params Key[] held) => Press(() => InputState.Change(Keyboard.current, new KeyboardState(held)));

        internal static void Tap(Key key)
        {
            const double heldFor = 0.12d;
            Keys(key);
            var until = EditorApplication.timeSinceStartup + heldFor;
            EditorApplication.CallbackFunction step = null;
            step = () =>
            {
                if (EditorApplication.timeSinceStartup < until) return;
                EditorApplication.update -= step;
                Keys();
            };
            EditorApplication.update += step;
        }

        public static void Click(bool down) => Press(() =>
            InputState.Change(Mouse.current, new MouseState { position = new Vector2(Screen.width, Screen.height) / 2f }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, down)));

        // An editor in the background drops queued events, so the device itself is changed right after it was read.
        static void Press(Action change)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Action once = null;
            once = () =>
            {
                InputSystem.onAfterUpdate -= once;
                change();
            };
            InputSystem.onAfterUpdate += once;
        }

        // Stands the vehicle somewhere and gets on it, as its owner.
        public static void GetOn(string vehicle, Vector3 spot, float heading)
        {
            var target = GameObject.Find(vehicle + "Ride").transform;
            var body = target.GetComponentInParent<Rigidbody>();
            body.GetComponent<BSSyncedObject>()._TakeOwnership();
            var turn = Quaternion.Euler(0f, heading, 0f);
            body.transform.SetPositionAndRotation(spot, turn);
            if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
            PlaySteps.Stand(spot + turn * new Vector3(-StepUp, 0.1f, 0f));
            BSScene.Instance().Click(target.gameObject, target.position, Vector3.up);
        }

        // A hand holding it, walking and swinging, for as long as the seconds say; then it is thrown.
        public static void Carry(string thing, Vector3 from, Vector3 way, float pace, float swing, float seconds, Vector3 thrown)
        {
            var body = GameObject.Find(thing).GetComponent<Rigidbody>();
            body.GetComponent<BSSyncedObject>()._TakeOwnership();
            body.transform.position = from;
            var began = Time.time;
            EditorApplication.CallbackFunction step = null;
            step = () =>
            {
                if (EditorApplication.isPlaying && body.isKinematic) return;
                var since = Time.time - began;
                var isOver = !EditorApplication.isPlaying || since > seconds;
                if (!isOver)
                {
                    var hand = from + way * (pace * since) + new Vector3(0f, 0.25f * swing * Mathf.Sin(since * 7f), 0f) + Vector3.Cross(way, Vector3.up) * (0.35f * swing * Mathf.Sin(since * 5f));
                    body.linearVelocity = (hand - body.position) / 0.05f;
                    return;
                }
                EditorApplication.update -= step;
                if (EditorApplication.isPlaying) body.linearVelocity = thrown;
            };
            EditorApplication.update += step;
        }

        public static void Shoot(Vector3 from, Vector3 at)
        {
            Shoot(GameObject.Find(Latchkey.Root).transform.Find(Latchkey.GunName), from, at);
        }

        public static void Shoot(Transform gun, Vector3 from, Vector3 at)
        {
            gun.GetComponent<BSSyncedObject>()._TakeOwnership();
            var turn = Quaternion.LookRotation(at - from);
            gun.SetPositionAndRotation(from - turn * gun.InverseTransformPoint(GunAim.Part(gun, "Beam").position), turn);
            Physics.SyncTransforms();
            var grip = Variables.Object(gun.gameObject).Get<GameObject>(PhaserGun.FlatScreenGrip);
            EventBus.Trigger("OnGunTrigger", new CustomEventArgs(BSScene.UnityId(grip).ToString(), new object[] { HandSide.RIGHT }));
        }
    }
}
