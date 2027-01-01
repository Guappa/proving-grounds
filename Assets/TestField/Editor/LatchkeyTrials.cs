using System;
using System.Collections;
using System.IO;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Shoots the Latchkey at good and bad surfaces in Play mode and swaps whose turn it is every way a player can: one line a check in `Temp`, END last.
    public static class LatchkeyTrials
    {
        const float ShotSettles = 1.1f, SwapSettles = 0.5f, FirstWait = 20f, MovesAtMost = 4.6f;

        // The page puts every game at rest a while after the first player arrives, so the first shot waits for that.
        static readonly (string name, Vector3 from, Vector3 at, bool isTaken)[] Shots =
        {
            ("hall wall", new Vector3(8f, 1.4f, 20f), new Vector3(12f, 1.2f, 20f), true),
            ("room 01 north wall", new Vector3(-26f, 1.4f, 16f), new Vector3(-26f, 1.2f, 20f), true),
            ("the wall where the other doorway stands", new Vector3(-26f, 1.4f, 16f), new Vector3(-27.4f, 1.2f, 20f), false),
            ("through the other doorway's film", new Vector3(-26f, 1.4f, 16f), new Vector3(-26f, 1.2f, 20f), false),
            ("door jamb of room 06", new Vector3(8f, 1.4f, 21.4f), new Vector3(12f, 1.2f, 21.4f), false),
            ("window of room 06", new Vector3(8f, 1.6f, 17.5f), new Vector3(12f, 1.6f, 17.5f), false),
            ("cabinet", new Vector3(8f, 1.2f, 13.6f), new Vector3(12f, 1.2f, 13.6f), false),
            ("its own stand", new Vector3(5.4f, 0.6f, -37.3f), new Vector3(5.4f, 0.6f, -38.9f), false),
            ("a loose crate", Vector3.zero, Vector3.zero, false),
            ("the sky", new Vector3(20f, 1.4f, 100f), new Vector3(30f, 30f, 100f), false),
            ("20 cm beside where it stands", new Vector3(8f, 1.4f, 20f), new Vector3(12f, 1.2f, 20.2f), true),
            ("floor", new Vector3(4f, 1.4f, 14f), new Vector3(5f, 0f, 14f), true),
            ("floor beside a cabinet", new Vector3(8f, 1.4f, 13.6f), new Vector3(11f, 0f, 13.6f), false),
            ("ceiling under a rooflight", new Vector3(4f, 1.4f, 13f), new Vector3(5f, 9.4f, 13f), true),
            ("floor just off the middle of the ceiling's doorway", new Vector3(3f, 1.4f, 10f), new Vector3(2.6f, 0f, 13.4f), true),
            ("ceiling at the duct", new Vector3(8f, 1.4f, 13f), new Vector3(10.6f, 9.4f, 13f), false),
        };

        public static void Start(string file)
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("The world isn't running: press Play first.");
            var path = $"Temp/{file}.txt";
            File.WriteAllText(path, "");
            var trial = Trial(path);
            var until = EditorApplication.timeSinceStartup + FirstWait;
            EditorApplication.CallbackFunction step = null;
            step = () =>
            {
                EditorApplication.QueuePlayerLoopUpdate();
                if (EditorApplication.isPlaying && (!PlaySteps.IsReady || EditorApplication.timeSinceStartup < until)) return;
                try
                {
                    if (EditorApplication.isPlaying && trial.MoveNext())
                    {
                        until = EditorApplication.timeSinceStartup + Convert.ToDouble(trial.Current);
                        return;
                    }
                }
                catch (Exception fault)
                {
                    File.AppendAllText(path, fault + "\n");
                }
                EditorApplication.update -= step;
                File.AppendAllText(path, "END");
            };
            EditorApplication.update += step;
        }

        static IEnumerator Trial(string path)
        {
            var root = GameObject.Find(Latchkey.Root).transform;
            var gun = root.Find(Latchkey.GunName);
            var state = Variables.Object(gun.gameObject);
            var grip = state.Get<GameObject>(PhaserGun.FlatScreenGrip);
            var doorways = root.GetComponentsInChildren<BSTeleporter>(true);
            void Say(bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");
            string Turn() => state.Get<string>("next") + (GunAim.Part(gun, "LatchkeyLampOne").gameObject.activeSelf ? " lamp 1" : "") + (GunAim.Part(gun, "LatchkeyLampTwo").gameObject.activeSelf ? " lamp 2" : "");
            string Doorways() => string.Join(", ", doorways.Select(doorway => $"{doorway.name} at {doorway.transform.position:F2}{(doorway.enabled ? " linked" : " shut")}{(doorway.GetComponent<MeshRenderer>().enabled ? " film" : "")}"));

            Say(Turn() == "1 lamp 1" && doorways.All(doorway => doorway.transform.position.y < -1f && !doorway.enabled), $"at rest: turn {Turn()}; {Doorways()}");
            var body = gun.GetComponent<Rigidbody>();
            body.isKinematic = true;
            foreach (var (name, from, at, isTaken) in Shots)
            {
                var (muzzle, target) = from == at ? Crate() : (from, at);
                Aim(gun, muzzle, target);
                if (name.StartsWith("20 cm") && state.Get<string>("next") != LatchkeyGraphs.First)
                {
                    Press("OnGrab", grip, HandSide.RIGHT);
                    EventBus.Trigger("OnControllerButtonPressed", new CustomEventArgs("", new object[] { (int)ButtonType.SECONDARY, (int)HandSide.RIGHT }));
                    Press("OnRelease", grip, HandSide.RIGHT);
                }
                yield return 0.1f;
                var turn = state.Get<string>("next");
                Press("OnGunTrigger", grip, HandSide.RIGHT);
                yield return ShotSettles;
                var took = state.Get<bool>("good");
                var moved = doorways[turn == LatchkeyGraphs.First ? 0 : 1].transform.position;
                var isPlaced = !took || Vector3.ProjectOnPlane(moved - target, Vector3.up).magnitude < MovesAtMost;
                var isTurned = took == (state.Get<string>("next") != turn);
                Say(took == isTaken && isTurned && isPlaced, $"shot at {name}: {(took ? "took hold" : "refused")} after {state.Get<float>("reach"):0.00} m, turn {turn} to {Turn()}; {Doorways()}");
                if (name.StartsWith("20 cm")) continue;
                if (took && turn == LatchkeyGraphs.Second) Say(doorways.All(doorway => doorway.enabled && !doorway.transform.Find($"Solids/{LatchkeyDoorways.Upright}/Shut").gameObject.activeSelf), $"both stand and are open; {Doorways()}");
            }

            foreach (var isHeld in new[] { false, true })
            {
                if (isHeld) Press("OnGrab", grip, HandSide.RIGHT);
                var before = state.Get<string>("next");
                BSScene.Instance().link.OnKeyPress(KeyCode.Alpha4);
                yield return 1f;
                Say(before != state.Get<string>("next") == isHeld, $"4 on PC, {(isHeld ? "held" : "not held")}: turn {before} to {Turn()}");
            }
            Press("OnRelease", grip, HandSide.RIGHT);
            body.isKinematic = false;
        }

        // Shoots at and beside cladding that stands 6 cm proud on a body of its own, laid for this alone. No doorway may hold on it or lie over it, also after the slide along a ceiling.
        public static void StartCladding(string file)
        {
            var path = $"Temp/{file}.txt";
            File.WriteAllText(path, "");
            DoorwayTrials.Run(path, new[] { Cladding(path) }.AsEnumerable().GetEnumerator());
        }

        static IEnumerator Cladding(string path)
        {
            const float proud = 0.06f, frame = LatchkeyDoorways.OuterRadius;
            var root = GameObject.Find(Latchkey.Root).transform;
            var gun = root.Find(Latchkey.GunName);
            var state = Variables.Object(gun.gameObject);
            var grip = state.Get<GameObject>(PhaserGun.FlatScreenGrip);
            var doorways = root.GetComponentsInChildren<BSTeleporter>(true);
            gun.GetComponent<Rigidbody>().isKinematic = true;
            var cladding = new GameObject("Cladding").AddComponent<Rigidbody>();
            cladding.isKinematic = true;
            Bounds Slab(Vector3 middle, Vector3 size, int layer)
            {
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.transform.SetParent(cladding.transform);
                (slab.layer, slab.transform.position, slab.transform.localScale) = (layer, middle, size);
                return new Bounds(middle, size);
            }
            var floor = Slab(new Vector3(-2.1f, proud / 2f, 21f), new Vector3(3f, proud, 3f), 0);
            var ceiling = Slab(new Vector3(2.1f, FacilityLayout.HallHeight - proud / 2f, 21f), new Vector3(3f, proud, 3f), LatchkeyGraphs.WallLayer);
            var strip = Slab(new Vector3(2.1f, FacilityLayout.HallHeight - proud / 2f, 13f), new Vector3(3f, proud, 0.3f), LatchkeyGraphs.WallLayer);
            var wall = Slab(new Vector3(11.8f - proud / 2f, 1.5f, 20f), new Vector3(proud, 3f, 1f), LatchkeyGraphs.WallLayer);
            Physics.SyncTransforms();
            var eye = new Vector3(0f, 1.4f, 17f);
            var shots = new[] { ("the floor's cladding", floor.center, true), ("the ceiling's cladding", ceiling.center, true), ("the ceiling's cladding by its edge", ceiling.center + Vector3.back * 1.4f, true), ("a strip of cladding", strip.center, true), ("the wall's cladding", wall.center, true) }
                .Concat(new[] { 1.6f, 2f, 2.4f, 2.8f, 3.2f }.Select(away => ($"the floor {away:0.0} m from the cladding's middle", floor.center + Vector3.back * away, false)))
                .Concat(new[] { 1.6f, 2f, 2.4f, 3f, 3.6f, 4.2f }.Select(away => ($"the ceiling {away:0.0} m from the cladding's middle", ceiling.center + Vector3.back * away, false)))
                .Concat(new[] { -1f, -0.3f, 0.3f, 1f, 2f }.Select(away => ($"the ceiling {away:0.0} m from the strip", strip.center + Vector3.forward * away, false)));
            foreach (var (name, at, isOnCladding) in shots.ToArray())
            {
                Tell(0, null, Vector3.zero);
                Tell(1, null, Vector3.zero);
                yield return SwapSettles;
                Aim(gun, eye, at);
                yield return 0.1f;
                var turn = state.Get<string>("next");
                Press("OnGunTrigger", grip, HandSide.RIGHT);
                yield return ShotSettles;
                var took = state.Get<bool>("good");
                var doorway = doorways[turn == LatchkeyGraphs.First ? 0 : 1].transform;
                var middle = doorway.TransformPoint(Vector3.up * LatchkeyDoorways.Middle);
                var isOver = took && new[] { floor, ceiling, strip }.Any(slab => Mathf.Abs(slab.center.y - middle.y) < 1f && Mathf.Sqrt(slab.SqrDistance(new Vector3(middle.x, slab.center.y, middle.z))) < frame);
                File.AppendAllText(path, $"{(isOver || took && isOnCladding ? "FAIL" : "ok")} {name}: {(took ? $"took hold with its middle at {middle:F2}" : "refused")}\n");
            }
            Tell(0, null, Vector3.zero);
            Tell(1, null, Vector3.zero);
            UnityEngine.Object.Destroy(cladding.gameObject);
            gun.GetComponent<Rigidbody>().isKinematic = false;
        }

        static (Vector3 from, Vector3 at) Crate()
        {
            var middle = GameObject.Find("Area01Objects").GetComponentsInChildren<Rigidbody>().Concat(UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
                .First(body => body.name.Contains("rate")).worldCenterOfMass;
            return (middle + new Vector3(0f, 0.1f, -1.2f), middle);
        }

        // Stands a doorway as if another player's shot had put it there, or takes it away. `spot` is on the floor at the wall, or the middle of the place on a floor or ceiling.
        public static void Tell(int which, Vector3? spot, Vector3 outward)
        {
            string Digits(float number) => Mathf.RoundToInt(number * 1000f + 500000f).ToString("000000");
            string Written(Vector3 place)
            {
                var isFlat = Mathf.Abs(outward.y) > 0.9f;
                var foot = isFlat ? place - LatchkeyGraphs.FlatRise * LatchkeyDoorways.Middle : place;
                var kind = !isFlat ? LatchkeyGraphs.OnWall : outward.y > 0f ? LatchkeyGraphs.OnFloor : LatchkeyGraphs.OnCeiling;
                return Digits(foot.x) + Digits(foot.y) + Digits(foot.z) + Digits(isFlat ? 0f : Quaternion.LookRotation(outward).eulerAngles.y) + kind;
            }
            EventBus.Trigger("OnSpaceStateValueChanged", new CustomEventArgs(LatchkeyGraphs.Keys + LatchkeyDoorways.Names[which].ToLowerInvariant(), new object[] { spot is Vector3 place ? Written(place) : LatchkeyGraphs.Nowhere, "", true, false }));
        }

        internal static void Aim(Transform gun, Vector3 from, Vector3 at)
        {
            var turn = Quaternion.LookRotation(at - from);
            gun.SetPositionAndRotation(from - turn * gun.InverseTransformPoint(GunAim.Part(gun, "Beam").position), turn);
            Physics.SyncTransforms();
        }

        internal static void Press(string name, GameObject grip, HandSide hand) => EventBus.Trigger(name, new CustomEventArgs(BSScene.UnityId(grip).ToString(), new object[] { hand }));
    }
}
