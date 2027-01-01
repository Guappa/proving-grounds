using System;
using System.Collections.Generic;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // A toy train on a small circle in the grass of area 09. Whoever sits anywhere on it is a quarter of their size until they get off.
    public static class ToyTrain
    {
        public const float LapSeconds = 26f;
        const string RootName = "ToyTrain", TrainName = "Train", Model = "ToyTrain", FarName = "Far cars";
        // About 15 m on a Quest.
        const float FarFromHeight = 0.19f;
        // The smallest size the SDK allows. tools/craft/toytrain.py draws the cars at their riders' own scale, and so are the measures here that are taken `Drawn`.
        const float Drawn = PlayerSize.RidingSize;
        const float Radius = 2.5f, Apart = 0.8f;
        const float BedTop = 0.02f, SleeperTall = 0.024f, SleeperTop = BedTop + SleeperTall / 2f, RailTop = 0.045f, RailAside = 0.152f;
        const float DeckFoot = 0.48f, FloorHeight = 0.56f, EngineTall = 2.48f, SeatHeight = 0.96f, HalfCar = 1.4f, HalfWide = 0.8f, WallThick = 0.1f;
        const float ClicksWithin = 6f;
        // Half the way between two rows that get off together: more than a body between them.
        const float OffApart = 0.28f;
        // No higher than the cushions, so a click on the far seat of a bench passes over the near one's. Their backs have a box of their own.
        const float BenchClickTall = SeatHeight + 0.04f;
        const int Sides = 96, Sleepers = 44;
        const string Words = "Click a place on the train to sit there. There are 11, and you shrink to a quarter of your size.\nJump to get off: Space on PC, A in VR. You are back at full size at once.";
        const string Shows = "Set Player Scale, the SDK's node for how big a player is, together with Seats.";

        static readonly Vector3 Spot = new Vector3(25.1f, 0f, 107.12f);

        sealed class Rider
        {
            public string Name;
            // Along the car and to its right, which is the inside of the circle.
            public float Along, Aside;
            public bool LooksBack;
            // The part of the car that is clicked for this place, from the ground up to `ClickTall`.
            public float ClickTall, ClickBack, ClickFront, ClickLeft, ClickRight;
            public bool OnBench;
            // Outside the track's middle line and along the car, in the world's metres, so riders who get off together don't meet.
            public float OffAside, OffAlong;
        }

        sealed class Car
        {
            public string Name, Mesh;
            public Rider[] Riders;
            // What stands on the deck: middle and size.
            public (Vector3 Middle, Vector3 Size)[] Solids;
        }

        // Front to back.
        static readonly Car[] Cars =
        {
            new Car
            {
                Name = "Engine", Mesh = "ToyTrainEngine",
                Riders = new[] { new Rider { Name = "Driver seat", Along = -0.92f, ClickTall = EngineTall, ClickBack = -HalfCar, ClickFront = HalfCar, ClickLeft = -HalfWide, ClickRight = HalfWide, OffAside = 1.1f } },
                Solids = new[]
                {
                    (new Vector3(0f, 1.03f, 0.57f), new Vector3(0.96f, 0.94f, 1.5f)), (new Vector3(0f, 1.75f, 1.1f), new Vector3(0.48f, 0.66f, 0.48f)), (new Vector3(0f, 0.76f, 0.3f), new Vector3(1.56f, 0.42f, 1.04f)),
                    (new Vector3(0f, 0.99f, -0.2f), new Vector3(1.58f, 0.88f, WallThick)), (new Vector3(-0.76f, 0.99f, -0.77f), new Vector3(WallThick, 0.88f, 1.14f)), (new Vector3(0.76f, 0.99f, -0.77f), new Vector3(WallThick, 0.88f, 1.14f)),
                    (new Vector3(0f, 2.34f, -0.74f), new Vector3(1.8f, 0.26f, 1.4f)),
                },
            },
            new Car { Name = "Open wagon", Mesh = "ToyTrainOpenWagon", Riders = Pairs(0.45f, -0.75f, false, -0.15f), Solids = Tub(1.34f, 1.38f, -1.38f, 0.78f) },
            new Car
            {
                Name = "Table wagon", Mesh = "ToyTrainTableWagon", Riders = Pairs(0.82f, -0.82f, true, 0f),
                Solids = Tub(1.28f, 1.36f, -1.36f, 0.76f).Append((new Vector3(0f, 2.34f, 0f), new Vector3(1.72f, 0.28f, 2.84f))).Append((new Vector3(0f, 1.255f, 0f), new Vector3(0.96f, 0.07f, 0.5f))).ToArray(),
            },
            new Car
            {
                Name = "Lookout wagon", Mesh = "ToyTrainLookoutWagon",
                Riders = Abreast(-0.3f, true, -HalfCar, HalfCar, 0f), Solids = Tub(1.02f, 0.12f, -1.36f, 0.76f).Append((new Vector3(0f, 1.19f, 0.73f), new Vector3(1.12f, 1.12f, 1.07f))).ToArray(),
            },
        };

        static Rider[] Pairs(float frontRow, float backRow, bool frontLooksBack, float parted) =>
            Abreast(frontRow, frontLooksBack, parted, HalfCar, OffApart, "Front ").Concat(Abreast(backRow, false, -HalfCar, parted, -OffApart, "Back ")).ToArray();

        // The left one gets off beside the track, the right one a step further out.
        static Rider[] Abreast(float along, bool looksBack, float clickBack, float clickFront, float offAlong, string row = "") => new[]
        {
            new Rider { Name = row + "left seat", OnBench = true, Along = along, Aside = -0.34f, LooksBack = looksBack, ClickTall = BenchClickTall, ClickBack = clickBack, ClickFront = clickFront, ClickLeft = -HalfWide, OffAside = 1.1f, OffAlong = offAlong },
            new Rider { Name = row + "right seat", OnBench = true, Along = along, Aside = 0.34f, LooksBack = looksBack, ClickTall = BenchClickTall, ClickBack = clickBack, ClickFront = clickFront, ClickRight = HalfWide, OffAside = 1.7f, OffAlong = offAlong },
        };

        // The four walls round a wagon's riders.
        static (Vector3 Middle, Vector3 Size)[] Tub(float top, float front, float back, float side)
        {
            float middle = (FloorHeight + top) / 2f, tall = top - FloorHeight, length = front - back;
            return new[]
            {
                (new Vector3(0f, middle, front - WallThick / 2f), new Vector3(2f * side, tall, WallThick)), (new Vector3(0f, middle, back + WallThick / 2f), new Vector3(2f * side, tall, WallThick)),
                (new Vector3(side - WallThick / 2f, middle, front - length / 2f), new Vector3(WallThick, tall, length)), (new Vector3(WallThick / 2f - side, middle, front - length / 2f), new Vector3(WallThick, tall, length)),
            };
        }

        [MenuItem("Tools/Test Field/Experiments/Build Toy Train")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.position = Spot;
            ExperimentParts.Part(root, "ToyTrainTrack", Track(), FacilityBuilder.MetalMaterial(), true);
            ExperimentParts.Note(root, "Board", new Vector3(-3.3f, 0f, -3.7f), 29f, "TOY TRAIN", Words,
                "SHOWS", Shows);
            PutOnTrack(root);
        });

        // The track and the board are in the bake, so a changed train goes onto them as they stand.
        [MenuItem("Tools/Test Field/Experiments/Replace Toy Train On Its Track")]
        public static void ReplaceTrain()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before replacing the train: changes made while playing are thrown away.");
            var root = GameObject.Find(RootName);
            if (root == null) throw new InvalidOperationException($"No {RootName} in the open scene: run Build Toy Train instead.");
            var old = root.transform.Find(TrainName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            PutOnTrack(root.transform);
            Reword("Text", Words);
            Reword("Open", Shows);
            JoinedPieces.RedrawWords();
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);

            void Reword(string part, string words) => root.transform.Find("Board/" + part).GetComponent<TMPro.TextMeshPro>().text = words;
        }

        static void PutOnTrack(Transform root)
        {
            WorldSound.ImportAll();
            var train = Train(root);
            var places = Cars.Select((car, index) => Wagon(train, car, index)).ToList();
            // Kept at its own height: the bed would hide a shadow laid on the floor.
            var shadow = OutlineShadows.AddTo(train.gameObject, onGround: true);
            var wheelFoot = shadow.GetComponent<MeshFilter>().sharedMesh.vertices[0].y;
            shadow.transform.localPosition = Vector3.up * (SleeperTop - RailTop - wheelFoot);
            var seats = Cars.Zip(places, (car, place) => car.Riders.Select(rider => Seat(place, rider))).SelectMany(made => made).ToList();
            Watch(train, seats);
            var wheels = WorldSound.TrainWheels.SourceOn(train, "Wheels sound", CarSpot(1));
            wheels.volume = WorldSound.TrainWheels.Volume;
        }

        static float TurnOf(int car) => -car * Apart / Radius * Mathf.Rad2Deg;

        static Vector3 CarSpot(int car) => Quaternion.Euler(0f, TurnOf(car), 0f) * Vector3.forward * Radius;

        // A car's nose is its forward and the middle of the circle lies to its right.
        static float HeadingOf(int car) => TurnOf(car) + 90f;

        static MeshDraft Track()
        {
            Rect bed = ControlMeshes.Paint("steelDark"), rail = ControlMeshes.Paint("steelLight"), sleeper = ControlMeshes.Paint("wallPanel");
            const float bedHalf = 0.3f, bedFoot = 0.34f, railHalf = 0.017f, bevel = 0.004f, sunk = 0.01f;
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Turned(new[] { new Vector2(Radius + bedFoot, -sunk), new Vector2(Radius + bedHalf, BedTop), new Vector2(Radius - bedHalf, BedTop), new Vector2(Radius - bedFoot, -sunk) }, Sides, bed);
            foreach (var middle in new[] { Radius - RailAside, Radius + RailAside })
                draft.Turned(new[]
                {
                    new Vector2(middle + railHalf, BedTop - sunk), new Vector2(middle + railHalf, RailTop - bevel), new Vector2(middle + railHalf - bevel, RailTop),
                    new Vector2(middle - railHalf + bevel, RailTop), new Vector2(middle - railHalf, RailTop - bevel), new Vector2(middle - railHalf, BedTop - sunk),
                }, Sides, rail);
            for (var index = 0; index < Sleepers; index++)
            {
                draft.Placement = Matrix4x4.Rotate(Quaternion.Euler(0f, 360f * index / Sleepers, 0f));
                draft.ChamferedBox(new Vector3(0f, BedTop, Radius), new Vector3(0.07f, SleeperTall, 0.46f), 0.004f, (_, __) => sleeper);
            }
            draft.Placement = Matrix4x4.identity;
            return draft;
        }

        // One body and one mesh for all four cars: they keep their places on the circle, so turning it about the middle drives them.
        static Transform Train(Transform root)
        {
            var train = ExperimentParts.Child(root, TrainName, Vector3.up * RailTop);
            var body = train.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            ExperimentParts.Run(train, TurnGraph()).Set("clock", 0f);
            var look = ExperimentParts.Child(train.transform, "Cars", Vector3.zero);
            look.AddComponent<MeshFilter>().sharedMesh = CarsOnTheCircle("");
            VehicleModels.Dress(look, VehicleModels.Paint(Model));
            FitLevels(look.transform);
            return train.transform;
        }

        public static void FitLevels(Transform look)
        {
            var mesh = CarsOnTheCircle("Far");
            var far = look.Find(FarName);
            if (far == null)
            {
                far = ExperimentParts.Child(look, FarName, Vector3.zero).transform;
                far.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                VehicleModels.Dress(far.gameObject, VehicleModels.Paint(Model));
            }
            VehicleModels.SetLevels(look, FarFromHeight, new[] { look.GetComponent<Renderer>() }, far);
        }

        static Mesh CarsOnTheCircle(string level)
        {
            var name = "ToyTrainCars" + level;
            var path = $"Assets/TestField/Meshes/{name}.asset";
            var pieces = Cars.Select((car, index) => new CombineInstance
            {
                mesh = VehicleModels.MeshOf(Model + level, car.Mesh + level), transform = Matrix4x4.TRS(CarSpot(index), Quaternion.Euler(0f, HeadingOf(index), 0f), Vector3.one),
            }).ToArray();
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear(false);
            mesh.name = name;
            mesh.indexFormat = pieces.Sum(piece => piece.mesh.vertexCount) > ushort.MaxValue ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.CombineMeshes(pieces, true, true, false);
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }

        static Transform Wagon(Transform train, Car car, int index)
        {
            var wagon = ExperimentParts.Child(train, car.Name, CarSpot(index), HeadingOf(index)).transform;
            ExperimentParts.Solid(wagon, "Deck", Vector3.up * (DeckFoot + FloorHeight) / 2f * Drawn, new Vector3(2f * HalfWide, FloorHeight - DeckFoot, 2f * HalfCar) * Drawn);
            ExperimentParts.Solid(wagon, "Wheels", Vector3.up * DeckFoot / 2f * Drawn, new Vector3(1.3f, DeckFoot, 2.2f) * Drawn);
            foreach (var (middle, size) in car.Solids) ExperimentParts.Solid(wagon, "Solid", middle * Drawn, size * Drawn);
            return wagon;
        }

        static BSSeat Seat(Transform wagon, Rider rider)
        {
            var item = ExperimentParts.Child(wagon, rider.Name, new Vector3(rider.Aside, SeatHeight, rider.Along) * Drawn, rider.LooksBack ? 180f : 0f);
            item.AddComponent<BSObjectId>();
            Mounts.TieToBody(item);
            // From the track's edge to the far side of the circle.
            item.AddComponent<BSPointerRange>().Distance = ClicksWithin;

            // A seat hears every collider under it.
            ClickBox("Click", new Vector3((rider.ClickLeft + rider.ClickRight) / 2f, rider.ClickTall / 2f, (rider.ClickBack + rider.ClickFront) / 2f),
                new Vector3(rider.ClickRight - rider.ClickLeft, rider.ClickTall, rider.ClickFront - rider.ClickBack));
            if (rider.OnBench) ClickBox("Click back", new Vector3(rider.Aside, SeatHeight + 0.29f, rider.Along + (rider.LooksBack ? 0.29f : -0.29f)), new Vector3(0.64f, 0.52f, 0.17f));

            // The pose shrinks with the player, so it is in full-size metres. The exit doesn't.
            var exit = item.transform.InverseTransformPoint(wagon.TransformPoint(new Vector3(-rider.OffAside, 0.03f - RailTop, rider.OffAlong)));
            return Mounts.SeatOn(item, exit, new SeatPose
            {
                pelvisPosition = new Vector3(0f, 0.04f, 0f), pelvisRotation = Quaternion.identity,
                leftFootPosition = new Vector3(-0.12f, -0.4f, 0.42f), leftFootRotation = Quaternion.identity,
                rightFootPosition = new Vector3(0.12f, -0.4f, 0.42f), rightFootRotation = Quaternion.identity,
                leftKneeHint = new Vector3(-0.13f, 0.15f, 0.45f), rightKneeHint = new Vector3(0.13f, 0.15f, 0.45f),
            }, jumpsOff: true);

            void ClickBox(string name, Vector3 middle, Vector3 size)
            {
                var target = ExperimentParts.Child(wagon, name, middle * Drawn);
                target.layer = LayerMask.NameToLayer("UI");
                var box = target.AddComponent<BoxCollider>();
                (box.isTrigger, box.size) = (true, size * Drawn);
                target.transform.SetParent(item.transform, true);
            }
        }

        // One graph for all the seats, as a rider may go straight from one to another.
        static void Watch(Transform train, List<BSSeat> seats)
        {
            var variables = ExperimentParts.Run(ExperimentParts.Child(train, RidersName, Vector3.zero), RiderGraph());
            variables.Set("seats", seats);
            foreach (var state in new[] { "aboard", "small" }) variables.Set(state, false);
            variables.Set(Size, GameObject.Find(PlayerSize.Root));
            SoundGraphs.GiveTakes(variables, "whistles", WorldSound.TrainWhistle);
            variables.Set("whistle", WorldSound.TrainWhistle.SourceOn(train, WhistleName, CarSpot(0) + Vector3.up * EngineTall * Drawn));
        }

        const float SecondsBetweenLooks = 0.1f;
        const string RidersName = "Riders", WhistleName = "Whistle sound", Size = "size";

        // Gives the train in the scene its riders' graph again and leaves the rest of it alone.
        internal static void WatchRiders()
        {
            var train = GameObject.Find($"{RootName}/{TrainName}").transform;
            foreach (var part in new[] { RidersName, WhistleName }) UnityEngine.Object.DestroyImmediate(train.Find(part).gameObject);
            Watch(train, train.GetComponentsInChildren<BSSeat>(true).ToList());
            EditorSceneManager.MarkSceneDirty(train.gameObject.scene);
        }

        static ScriptGraphAsset TurnGraph() => MovingFloors.TurningGraph("ToyTrain", new Bounds(Vector3.up * 0.65f, new Vector3(3f, 1.2f, 3f)), LapSeconds);

        // Every way off ends with no seat taken, so the size follows the seats and nothing else. PlayerSize does the resizing.
        static ScriptGraphAsset RiderGraph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/ToyTrainRider.asset");
            var changed = writer.When(writer.Not(writer.IsSame(writer.Get("aboard"), writer.Get("small"))));
            writer.Flow(LookForRider(writer, Resting.Every(writer, SecondsBetweenLooks)), changed.enter);
            var size = writer.Get(Size);
            var got = writer.When(writer.Get("small"));
            writer.Flow(writer.InOrder(changed.ifTrue, writer.Set("small", writer.Get("aboard")), writer.Set(PlayerSize.Riding, writer.Get("aboard"), size),
                writer.Set(PlayerSize.Rests, false, size)), got.enter);
            SoundGraphs.Play(writer, got.ifTrue, "whistle", "whistles", WorldSound.TrainWhistle.Volume);
            return writer.Save();
        }

        static ControlOutput LookForRider(GraphWriter writer, ControlOutput from)
        {
            var seat = writer.Add(new ForEach());
            writer.Feed(writer.Get("seats"), seat.collection);
            writer.Flow(writer.InOrder(from, writer.Set("aboard", false)), seat.enter);
            var here = writer.When(writer.Read(typeof(BSSeat), "IsOccupiedByLocalPlayer", seat.currentItem));
            writer.Flow(seat.body, here.enter);
            writer.InOrder(here.ifTrue, writer.Set("aboard", true));
            return seat.exit;
        }
    }
}
