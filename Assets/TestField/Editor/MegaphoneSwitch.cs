using BS;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // The two buttons on the lectern that turn the lecture theatre's automatic megaphones off and on for everyone in the room: the podium's and the question spots'.
    static class MegaphoneSwitch
    {
        const string PanelName = "Megaphone switches", On = "ON", Off = "OFF";
        const string IsOn = "isOn", Path = "path", StateText = "stateText", Voices = "voices", Button = "button", Cap = "cap";
        const float ButtonAcross = -0.245f, StateAcross = -0.115f, WordsAcross = 0.13f, Lift = 0.0008f;

        // Along the lectern top's upper half, words and buttons facing who speaks there.
        public static void Add(Transform lectern, GameObject podium, GameObject questions)
        {
            var panel = ExperimentParts.Child(lectern, PanelName, TheatreMeshes.LecternTop.position).transform;
            panel.localRotation = TheatreMeshes.LecternTop.rotation;
            ExperimentParts.Part(panel, "TheatreSwitchPlate", TheatreMeshes.SwitchPlate(ButtonAcross), FacilityBuilder.TheatreMaterial(), true);
            var graph = Graph();
            Row(panel, "Podium", "try.lecture.podium", TheatreMeshes.SwitchRows[0], podium, graph);
            Row(panel, "Questions", "try.lecture.questions", TheatreMeshes.SwitchRows[1], questions, graph);
        }

        static void Row(Transform panel, string name, string path, float along, GameObject voices, ScriptGraphAsset graph)
        {
            var row = ExperimentParts.Child(panel, name, new Vector3(0f, TheatreMeshes.SwitchTop, along)).transform;
            Words("Title", name, 0.44f, WordsAcross, 0.02f, new Vector2(0.32f, 0.055f), TextAlignmentOptions.Left);
            Words("Line", "Auto megaphone", 0.27f, WordsAcross, -0.028f, new Vector2(0.32f, 0.04f), TextAlignmentOptions.Left);
            var state = Words("State", On, 0.52f, StateAcross, 0f, new Vector2(0.14f, 0.08f), TextAlignmentOptions.Center);

            var button = ExperimentParts.Child(row, "Button", Vector3.right * ButtonAcross);
            button.layer = LayerMask.NameToLayer("UI");
            var target = button.AddComponent<BoxCollider>();
            target.center = Vector3.up * 0.02f;
            target.size = new Vector3(0.12f, 0.05f, 0.115f);
            button.AddComponent<BSObjectId>();
            var cap = ExperimentParts.Part(button.transform, "ButtonCapTheatre", TheatreMeshes.SwitchCap(), FacilityBuilder.TheatreMaterial(), false);

            var variables = ExperimentParts.Run(ExperimentParts.Child(row, "Graph", Vector3.zero), graph);
            variables.Set(IsOn, true);
            variables.Set(Path, path);
            variables.Set(StateText, state);
            variables.Set(Voices, voices);
            variables.Set(Button, button);
            variables.Set(Cap, cap);
            variables.Set(Resting.PressedUntil, 0f);

            TextMeshPro Words(string part, string words, float size, float across, float up, Vector2 room, TextAlignmentOptions alignment)
            {
                var text = ExperimentParts.Words(row, part, words, size, MeetingHallFurniture.Cream, new Vector3(across, Lift, -up), room, alignment);
                text.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.back);
                return text;
            }
        }

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/MegaphoneSwitch.asset");
            ControlParts.SinkWhenPressed(writer, Button, Cap);
            writer.Flow(TimedGame.Pressed(writer, Button), TimedGame.StoreAt(writer, writer.Get(Path), writer.Choose(writer.Get(IsOn), Off, On)).inputTrigger);
            var (changed, value) = TimedGame.ChangedAt(writer, writer.Get(Path));
            writer.InOrder(changed, writer.Set(IsOn, writer.Not(writer.Call(typeof(string), "Equals", new[] { typeof(string) }, value, Off).result)),
                TimedGame.Show(writer, StateText, writer.Choose(writer.Get(IsOn), On, Off)),
                writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get(Voices), writer.Get(IsOn)));
            return writer.Save();
        }
    }
}
