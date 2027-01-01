using System;
using System.Collections.Generic;
using System.IO;
using BS;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // Plays a game in Play mode step by step and writes what changed to Temp, so a win and a loss can be proved without a headset.
    public static class PlaySteps
    {
        const float ArmsReach = 0.7f;

        public static bool IsReady => EditorApplication.isPlaying && BSScene.Instance().state.ToString() == "UNITY_READY";

        static Transform Player => Camera.main.transform.root;

        // The app's own teleport. Moving the rig by hand, as Stand does, can tear the player's body from it.
        public static void Teleport(Vector3 spot, Vector3 facing) =>
            BS.BSScene.Instance().events.OnTeleport.Invoke(spot, new Vector3(0f, Quaternion.LookRotation(facing).eulerAngles.y, 0f), true, false);

        // Moves the player so that the head is over `spot`, with the feet at its height.
        public static void Stand(Vector3 spot)
        {
            var head = Camera.main.transform.position;
            Player.position += new Vector3(spot.x - head.x, spot.y - Player.position.y, spot.z - head.z);
            Physics.SyncTransforms();
        }

        // A click counts only from nearby, so the player steps up to the button first.
        public static void Press(Transform root, string button)
        {
            var target = root.Find(button);
            var spot = target.position - target.parent.forward * ArmsReach;
            Stand(new Vector3(spot.x, root.position.y, spot.z));
            BSScene.Instance().Click(target.gameObject, target.GetComponent<Collider>().bounds.center, Vector3.up);
        }

        // `steps` takes turns between seconds to wait and what to do then. `watch` is asked every frame and noted when it changes. Waits by itself until the world is ready.
        public static void Run(string file, Func<string> watch, params object[] steps)
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("The world isn't running: press Play first.");
            var notes = new List<string>();
            var began = EditorApplication.timeSinceStartup;
            var due = began;
            var isPlaced = false;
            var next = 0;
            var last = "";
            File.WriteAllText($"Temp/{file}.txt", "still running");
            EditorApplication.update += Step;

            void Note(string words) => notes.Add($"{EditorApplication.timeSinceStartup - began:0.00} {words}");

            void Step()
            {
                EditorApplication.QueuePlayerLoopUpdate();
                var now = EditorApplication.timeSinceStartup;
                // The player is put on the spawn once more as the world gets ready.
                if (!isPlaced && EditorApplication.isPlaying)
                {
                    isPlaced = IsReady;
                    began = due = now + 1f;
                    return;
                }
                try
                {
                    if (!EditorApplication.isPlaying) next = steps.Length;
                    else
                    {
                        var seen = watch();
                        if (seen != last) Note(last = seen);
                    }
                    if (now < due) return;
                    if (next < steps.Length)
                    {
                        var step = steps[next++];
                        if (step is Action act) act();
                        else due = now + Convert.ToDouble(step);
                        return;
                    }
                }
                catch (Exception fault)
                {
                    Note(fault.ToString());
                }
                EditorApplication.update -= Step;
                File.WriteAllLines($"Temp/{file}.txt", notes);
            }
        }
    }
}
