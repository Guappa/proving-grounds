using System.Linq;
using BS;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // What stands in the lecture theatre: curved desks with their seats, the lectern, the speaker's screen, the question spots and the boxes that carry voices. Built once, then edited in the scene.
    public static class MeetingHallFurniture
    {
        public const string RootName = "MeetingHall";
        const string SeatPrefab = "Packages/com.sidequest.creator-sdk/Runtime/Resources/CreatorConveniences/Prefabs/Seat.prefab";
        // Seats in each side block and in the middle one, front row first.
        static readonly Vector2Int[] SeatCounts = { new Vector2Int(3, 3), new Vector2Int(4, 3), new Vector2Int(4, 4), new Vector2Int(4, 4), new Vector2Int(4, 4), new Vector2Int(4, 4) };
        // Every other row moves half a seat, so nobody sits straight behind the one in front.
        const float Stagger = 0.25f, SeatsClear = 0.8f, SeatsEnd = 37.5f;
        const float ExitBehind = 0.56f, FurnitureDetail = 0.4f, DeskPiece = 1.8f;
        // Megaphones reach full strength to 40 m and fade out by 100 m, times this: the whole room hears the speaker, and it is gone past the arrival hall.
        const float MegaphoneReach = 0.45f;
        const float VoiceBoxHeight = 3.2f, QuestionSize = 1.6f;
        // Before the front desk of each side block with a way between them. The sign stands so far out that no seat in the front row looks past it to the lectern.
        const float WayByDesk = 1.1f;
        static readonly Vector3 QuestionSign = new Vector3(4.9f, -MeetingHall.Fall, 22.4f);
        // The stage round the lectern and the video desk, even about the hall's middle. Its front keeps clear of the question spots and of whoever comes down the aisles or the ramp.
        static readonly Rect SpeakerRoom = Rect.MinMaxRect(-5.7f, 24.6f, 5.7f, 29.8f);
        // High enough for a player at four times their size.
        const float SpeakerVoiceHeight = 8f;
        const float LecternTurn = -12f;
        static readonly Vector3 LecternSpot = new Vector3(-2.2f, -MeetingHall.Fall, 26.2f);
        const float WedgeAlong = 20.1f, WayOutHeight = 4.75f;
        static readonly Vector2 WayOutSize = new Vector2(3f, 0.46f);
        // Fire's player shows its picture on any surface whose name starts with its own.
        const string SecondScreenName = "Fire-V-Player Speaker", SecondScreenWaiting = "https://firer.at/files/fvp/SecondScreenLoading.png";
        internal static readonly Color Cream = new Color(0.93f, 0.87f, 0.78f);

        [MenuItem("Tools/Test Field/Build Meeting Hall Furniture")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            root.SetPositionAndRotation(MeetingHall.Hall.Origin, MeetingHall.Hall.Turn);
            for (var row = 0; row < MeetingHall.Rows; row++) Row(root, row);
            WayOut(root);
            Megaphones(root, Lectern(root));
            ControlDesk(root);
            SpeakerScreen(root);
            var settings = ExperimentParts.Child(root, "Voice reach", Vector3.zero).AddComponent<BSSettings>();
            FacilityBuilder.Set(settings, values => values.FindProperty("megaphoneDistanceMultiplier").floatValue = MegaphoneReach);
        });

        public static float[] SeatAngles(int row)
        {
            var shift = row % 2 == 0 ? -Stagger : Stagger;
            var counts = SeatCounts[row];
            return MeetingHall.Blocks(MeetingHall.RowRadius(row), SeatsClear, SeatsEnd).SelectMany((block, index) =>
            {
                var count = index == 1 ? counts.y : counts.x;
                return Enumerable.Range(0, count).Select(seat => Mathf.Lerp(block.x, block.y, (seat + 0.5f + shift) / count));
            }).ToArray();
        }

        static void Row(Transform root, int row)
        {
            var letter = (char)('A' + row);
            var angles = SeatAngles(row);
            var holder = ExperimentParts.Child(root, $"Row {letter}", Vector3.zero).transform;
            ExperimentParts.Part(holder, $"TheatreRow{letter}", TheatreMeshes.Row(row, angles), FacilityBuilder.TheatreMaterial(), true).GetComponent<MeshRenderer>().scaleInLightmap = FurnitureDetail;
            foreach (var desk in TheatreMeshes.Desks(row)) DeskSolids(holder, row, desk);
            for (var index = 0; index < angles.Length; index++)
            {
                var place = TheatreMeshes.SeatPlace(row, angles[index]);
                var chair = ExperimentParts.Child(holder, $"Chair {letter}{index + 1}", place.GetColumn(3), -angles[index]).transform;
                ExperimentParts.Solid(chair, "Cushion", new Vector3(0f, TheatreMeshes.CushionTop / 2f, 0f), new Vector3(TheatreMeshes.SeatWidth, TheatreMeshes.CushionTop, TheatreMeshes.SeatDepth));
                ExperimentParts.Solid(chair, "Back", new Vector3(0f, 0.7f, -0.23f), new Vector3(TheatreMeshes.SeatWidth, 0.46f, 0.08f));
                Seat(chair, $"Seat Meeting {letter}{index + 1}");
            }
        }

        // Straight blocks along the curve, short enough to stay within a few centimetres of it.
        static void DeskSolids(Transform holder, int row, Vector2 desk)
        {
            float radius = MeetingHall.RowRadius(row), level = MeetingHall.LevelOf(row);
            var count = Mathf.CeilToInt((desk.y - desk.x) * Mathf.Deg2Rad * radius / DeskPiece);
            var step = (desk.y - desk.x) / count;
            void Block(string name, float angle, float front, float back, float low, float high)
            {
                var middle = radius + (front + back) / 2f;
                ExperimentParts.Solid(holder, name, MeetingHall.Spot(angle, middle, level + (low + high) / 2f), new Vector3(2f * middle * Mathf.Sin(step / 2f * Mathf.Deg2Rad), high - low, back - front));
                holder.GetChild(holder.childCount - 1).localRotation = Quaternion.Euler(0f, -angle, 0f);
            }
            for (var piece = 0; piece < count; piece++)
            {
                var angle = desk.x + (piece + 0.5f) * step;
                Block("Desk top", angle, TheatreMeshes.DeskFront, TheatreMeshes.DeskBack, TheatreMeshes.DeskHeight - 0.05f, TheatreMeshes.DeskHeight);
                Block("Desk front", angle, TheatreMeshes.PanelFront, TheatreMeshes.PanelFront + TheatreMeshes.PanelThick, 0f, TheatreMeshes.DeskHeight - 0.05f);
            }
        }

        static void Seat(Transform chair, string name)
        {
            var seat = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SeatPrefab), chair.gameObject.scene);
            seat.name = name;
            seat.transform.SetParent(chair, false);
            seat.transform.SetLocalPositionAndRotation(Vector3.up * TheatreMeshes.CushionTop, Quaternion.identity);
            FacilityBuilder.Set(seat.GetComponent<BSSeat>(), values =>
            {
                values.FindProperty("useExitPosition").boolValue = true;
                values.FindProperty("exitPosition").vector3Value = new Vector3(0f, -TheatreMeshes.CushionTop, -ExitBehind);
                foreach (var foot in new[] { "left", "right" })
                {
                    var sole = values.FindProperty($"pose.{foot}FootPosition");
                    sole.vector3Value = new Vector3(sole.vector3Value.x, -TheatreMeshes.CushionTop, Mathf.Min(sole.vector3Value.z, 0.42f));
                }
            });
            PrefabUtility.RecordPrefabInstancePropertyModifications(seat.GetComponent<BSObjectId>());
        }

        internal static void WayOut(Transform root)
        {
            var sign = ExperimentParts.Child(root, "Way out", new Vector3(0f, WayOutHeight, 0f), 180f).transform;
            ExperimentParts.Part(sign, "TheatreWayOut", TheatreMeshes.Plate(WayOutSize), FacilityBuilder.TheatreMaterial(), true);
            ExperimentParts.Words(sign, "Words", "Way out to arrival hall", 2f, Cream, Vector3.back * (TheatreMeshes.PlateThick + 0.002f), WayOutSize, TextAlignmentOptions.Center);
        }

        static Transform Lectern(Transform root)
        {
            var lectern = ExperimentParts.Child(root, "Lectern", LecternSpot, LecternTurn).transform;
            ExperimentParts.Part(lectern, "TheatreLectern", TheatreMeshes.Lectern(), FacilityBuilder.TheatreMaterial(), true);
            ExperimentParts.Solid(lectern, "Solid", new Vector3(0f, 0.54f, 0f), new Vector3(0.66f, 1.08f, 0.48f));
            return lectern;
        }

        // Beside the lectern and edge on to the seats, so neither it nor the open playlist hides the screen.
        static void ControlDesk(Transform root)
        {
            var desk = ExperimentParts.Child(root, "Video desk", new Vector3(-3.8f, -MeetingHall.Fall, 27.1f), -90f).transform;
            ExperimentParts.Part(desk, "TheatreControlDesk", TheatreMeshes.ControlDesk(), FacilityBuilder.TheatreMaterial(), true);
            ExperimentParts.Solid(desk, "Solid", Vector3.up * (TheatreMeshes.ControlDeskSize.y / 2f), TheatreMeshes.ControlDeskSize);
        }

        // No higher than the desks behind it, so it hides neither the speaker nor the big screen.
        static void SpeakerScreen(Transform root)
        {
            var wedge = ExperimentParts.Child(root, "Speaker screen", new Vector3(0f, -MeetingHall.Fall, WedgeAlong)).transform;
            ExperimentParts.Part(wedge, "TheatreWedge", TheatreMeshes.SpeakerWedge(), FacilityBuilder.TheatreMaterial(), true);
            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(screen.GetComponent<Collider>());
            screen.name = SecondScreenName;
            screen.transform.SetParent(wedge, false);
            var place = TheatreMeshes.OnWedge(0.004f);
            screen.transform.SetLocalPositionAndRotation(place.position, place.rotation);
            screen.transform.localScale = new Vector3(TheatreMeshes.SpeakerScreen.x, TheatreMeshes.SpeakerScreen.y, 1f);
            screen.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            screen.AddComponent<BSObjectId>();
            FacilityBuilder.Set(screen.AddComponent<BSMaterial>(), values => values.FindProperty("texture").stringValue = SecondScreenWaiting);
            ExperimentParts.Solid(wedge, "Solid", new Vector3(0f, 0.4f, -0.05f), new Vector3(TheatreMeshes.SpeakerScreen.x + 0.12f, 0.8f, 0.9f));
        }

        // Each holder is what its button on the lectern switches off and on.
        static void Megaphones(Transform root, Transform lectern)
        {
            var podium = ExperimentParts.Child(root, "Podium megaphone", Vector3.zero);
            VoiceBox(podium.transform, "Speaker voice", new Vector3(SpeakerRoom.center.x, -MeetingHall.Fall, SpeakerRoom.center.y), new Vector3(SpeakerRoom.width, SpeakerVoiceHeight, SpeakerRoom.height));
            var questions = ExperimentParts.Child(root, "Question megaphones", Vector3.zero);
            foreach (var side in new[] { -1f, 1f }) QuestionSpot(root, questions.transform, side);
            MegaphoneSwitch.Add(lectern, podium, questions);
        }

        // Puts the switches, the question spots and what carries their voices up again, and leaves the rest of the hall as it stands.
        [MenuItem("Tools/Test Field/Build Megaphones Again")]
        static void MegaphonesAgain()
        {
            var scene = SceneManager.GetActiveScene();
            var hall = scene.GetRootGameObjects().First(root => root.name == RootName).transform;
            var lectern = hall.Find("Lectern");
            foreach (var old in hall.Cast<Transform>().Where(part => part.name.StartsWith("Question ") || part.name.EndsWith("megaphone") || part.name.EndsWith("megaphones"))
                .Concat(lectern.Cast<Transform>().Where(part => part.name.StartsWith("Megaphone switch"))).ToArray()) Object.DestroyImmediate(old.gameObject);
            Megaphones(hall, lectern);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void VoiceBox(Transform holder, string name, Vector3 floor, Vector3 size, float turn = 0f)
        {
            var box = ExperimentParts.Child(holder, name, floor, turn);
            box.layer = LayerMask.NameToLayer("Ignore Raycast");
            var area = box.AddComponent<BoxCollider>();
            area.isTrigger = true;
            area.center = Vector3.up * (size.y / 2f - 0.2f);
            area.size = size;
            box.AddComponent<BSMegaphoneVolume>();
        }

        static void QuestionSpot(Transform root, Transform megaphones, float side)
        {
            var desk = TheatreMeshes.Desks(0)[side < 0f ? 0 : 2];
            var angle = (desk.x + desk.y) / 2f;
            var spot = MeetingHall.Spot(angle, MeetingHall.RowRadius(0) + TheatreMeshes.DeskFront - WayByDesk - QuestionSize / 2f, -MeetingHall.Fall);
            var name = side < 0f ? "left" : "right";
            VoiceBox(megaphones, $"Question voice {name}", spot, new Vector3(QuestionSize, VoiceBoxHeight, QuestionSize), -angle);
            var mat = ExperimentParts.Child(root, $"Question mat {name}", spot, -angle).transform;
            ExperimentParts.Part(mat, "TheatreQuestionMat", TheatreMeshes.QuestionMat(QuestionSize), FacilityBuilder.TheatreMatMaterial(), true);
            var place = new Vector3(side * QuestionSign.x, QuestionSign.y, QuestionSign.z);
            const float turn = 60f;
            var stand = ExperimentParts.Child(root, $"Question stand {name}", place, side * turn).transform;
            ExperimentParts.Part(stand, "TheatreQuestionStand", TheatreMeshes.QuestionStand(), FacilityBuilder.TheatreMaterial(), true);
            ExperimentParts.Solid(stand, "Solid", new Vector3(0f, 0.62f, 0.03f), new Vector3(TheatreMeshes.StandFace.x, 1.24f, 0.1f));
            ExperimentParts.Words(stand, "Title", "Ask here", 0.9f, Cream, new Vector3(0f, 1.125f, -0.003f), new Vector2(0.54f, 0.12f), TextAlignmentOptions.Left);
            // It goes with the megaphones when they are switched off, as it is only true while they are on.
            var promise = ExperimentParts.Child(megaphones, $"Question promise {name}", place, side * turn).transform;
            ExperimentParts.Words(promise, "Line", "Stand on the mat and\nthe whole room hears you", 0.42f, Cream, new Vector3(0f, 0.985f, -0.003f), new Vector2(0.54f, 0.14f), TextAlignmentOptions.TopLeft);
        }
    }
}
