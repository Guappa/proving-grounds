using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BS;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TestField.Building
{
    // Takes the player's own view of an open doorway in Play mode at set distances and settings of its live picture: pictures and a line each in `Temp`, END last.
    public static class DoorwayViews
    {
        const float Settle = 1f;
        const int Width = 1920, Height = 1080, FramesToDraw = 3;
        static readonly float[] Distances = { 3f, 6f, 12f };

        // `foot` is on the floor at a wall with 12 m of clear floor before it, `far` where the other doorway stands.
        public static void Start(string file, Vector3 foot, Vector3 outward, Vector3 far, Vector3 farOutward, (int pixels, float within)[] settings)
        {
            var path = DoorwayTrials.Prepare(file);
            LatchkeyTrials.Tell(0, foot, outward);
            LatchkeyTrials.Tell(1, far, farOutward);
            DoorwayTrials.Run(path, settings.SelectMany(setting => Distances.Select(distance => View(path, file, foot, outward, setting, distance))).GetEnumerator());
        }

        // Also for counting what a setting costs: use it, then start DoorwayCost. Play mode's end takes it back.
        public static void Use(int pixels, float within)
        {
            foreach (var doorway in Doorways()) LatchkeyDoorways.Sharpen(doorway, pixels, within);
        }

        static BSTeleporter[] Doorways() => GameObject.Find(Latchkey.Root).GetComponentsInChildren<BSTeleporter>(true);

        static IEnumerator View(string path, string file, Vector3 foot, Vector3 outward, (int pixels, float within) setting, float distance)
        {
            Use(setting.pixels, setting.within);
            PlaySteps.Teleport(foot + outward * distance, -outward);
            yield return Settle;
            // The SDK draws the live picture for the player's camera only, so that camera itself takes the picture.
            var camera = Camera.main;
            var usual = camera.targetTexture;
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).msaaSampleCount };
            camera.targetTexture = target;
            var drawn = Time.frameCount + FramesToDraw;
            while (Time.frameCount < drawn) yield return 0f;
            var isOpen = Doorways()[0].enabled;
            Picture.Save(target, $"{file}-{setting.pixels}px-{distance:0}m");
            camera.targetTexture = usual;
            Object.Destroy(target);
            File.AppendAllText(path, $"{setting.pixels} px, live within {setting.within:0} m | from {distance:0} m | {(isOpen ? "open" : "FAIL the doorway is shut")}, head {Vector3.Dot(outward, camera.transform.position - foot):0.00} m from the wall\n");
        }
    }
}
