using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Area 09: a lap of the loop in any of the carts, through five gates. Only a cart's rider can pass them.
    public static class CartTrial
    {
        const string RootName = "CartTrial", Vehicles = "vehicles";
        const float Limit = 75f, HalfWidth = 2.3f, Height = 2.9f;
        // The lane's middle on each side of the loop, and the ramp's flat top.
        const float South = 89f, West = 10f, East = 90f, RampMiddle = 134.5f, RampTop = 1.5f, RampAlong = 49f;
        const float Eastward = 90f, Westward = 270f;

        // The boat's board says how to drive too, but it has neither horn nor headlights.
        internal const string Shows = "VR: stick drives, trigger boosts, grip brakes, right stick press honks, 2 quick grips light.\n" +
            "PC: W A S D, Shift boosts, Ctrl brakes, click honks, 2 lights. Space or jump to get off.\nRESET brings empty carts and the boat home. SHOWS: gates that notice who drives.";
        const float ShowsSize = 0.55f;

        [MenuItem("Tools/Test Field/Experiments/Build Cart Trial")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            WorldSound.ImportAll();
            HillCart.ParkAll(root);
            var board = TimedGame.Place(root, new Vector3(38.5f, 0f, 94.6f), 20f, "CART TRIAL", "Press START, get on a cart and drive gates 1 to 5 in order.\nBoost on the straights, brake before the bends.",
                Shows, showsSize: ShowsSize);
            var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Game", Vector3.zero), Graph());
            NoticeCarts(variables);
            TimedGame.Tell(variables, "cart", board, Limit, 2);
            CourseGates.Place(root, variables, "CartGate", HalfWidth, Height,
                new CourseGates.Gate("1  START", "", new Vector3(42f, 0f, South), Eastward),
                new CourseGates.Gate("2  BUMPS", "Round the bend to gate 2", new Vector3(East, 0f, 99.5f), 0f),
                new CourseGates.Gate("3  RAMP", "Over the bumps, then up the ramp to gate 3", new Vector3(RampAlong, RampTop, RampMiddle), Westward),
                new CourseGates.Gate("4  WEST", "Down and round to gate 4", new Vector3(West, 0f, 111f), 180f),
                new CourseGates.Gate("5  FINISH", "Last bend, then gate 5", new Vector3(29f, 0f, South), Eastward));
        });

        internal static void NoticeCarts(VariableDeclarations variables) => variables.Set("rides", HillCart.All().ToList());

        internal static void NoticeVehicles(List<GameObject> vehicles) => Game().Set(Vehicles, vehicles);

        internal static VariableDeclarations Game() => GameObject.Find(RootName).transform.Find("Game").GetComponent<Variables>().declarations;

        [MenuItem("Tools/Test Field/Experiments/Refresh Cart Trial")]
        public static void Refresh() => Graph();

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/CartTrial.asset");
            var playing = TimedGame.Rules(writer, "Get on a cart and drive through gate 1", CourseGates.StartAgain(writer));
            CourseGates.Judge(writer, CourseGates.WhileRiding(writer, playing, HillCart.Names.Length));
            writer.InOrder(TimedGame.Pressed(writer, "resetButton"), Enumerable.Range(0, Mounts.Vehicles.Length).Select(index => (Unit)Mounts.CallHome(writer, writer.Item(writer.Get(Vehicles), index))).ToArray());
            return writer.Save();
        }
    }
}
