using System;
using System.IO;
using BS;
using BS.VisualScripting;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // The open far ends of the 07 cabinet's tunnel and of the way through from 08: the SDK's Camera Feed films the room behind and its
    // Feed Monitor hands the picture to the panel, whose shader lays it over the room's walls. Play mode renders no feed and shows the still picture,
    // as the app does while the player isn't near and in front, when the graph keeps the camera switched off.
    public static class DeepBoxView
    {
        const string RootName = "DeepBoxes", LensName = "DeepCabinetLens", CameraName = "Room camera";

        sealed class View
        {
            // The feed's id and its still picture's name.
            public string Feed, Title, Box, Holder;
            // Where the lens sits, in the holder's frame, looking along its forward axis.
            public Vector3 Mount;
            // Half the view's height at 1 m. Wider than any line of sight through the box needs only blurs the picture.
            public float HalfHeight;
        }

        static readonly View[] Views =
        {
            // No line of sight leaves the tunnel by more than 0.31 up or down and 0.48 to a side.
            new View { Feed = "DeepBoxRoom", Title = "Behind the deep box", Box = "Tunnel", Holder = "Cabinet", Mount = new Vector3(0f, DeepBoxes.CabinetSpot.y, BoardMeshes.HousingDepth), HalfHeight = 0.32f },
            // On a door of the wall cabinet that stands in 07 right behind the box. Short enough to look steeply down through, so it needs a wide view.
            new View { Feed = "DeepBoxNextRoom", Title = "Room 07 from 08", Box = "Corridor", Holder = "Corridor", Mount = new Vector3(0.285f, 0f, CorridorLens), HalfHeight = 0.8f },
        };
        // Both views are of this room.
        const int AreaNumber = 7;
        // Quest caps a feed at 640 x 360 by itself. The shape has to stay the same, as the shader reckons with it.
        const int Width = 960, Height = 540;
        const float RendersPerSecond = 15f;
        // Clear of the lens's own glass.
        const float CameraBeyond = 0.07f, Near = 0.03f, FarPastWall = 2f;
        const float CorridorLens = 1.395f;
        internal const float CorridorEnd = CorridorLens + CameraBeyond;
        // The boxes face spots at least 7.02 m apart, so no player is ever in reach of both cameras.
        const float LiveWithin = 6.5f, StillFrom = 7f, SecondsBetweenLooks = 0.25f;
        const string Eyes = "eyes", Box = "box";

        [MenuItem("Tools/Test Field/Experiments/Fit Deep Box View")]
        public static void FitInScene()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before fitting the deep box's view: changes made while playing are thrown away.");
            Fit(Boxes());
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        internal static Transform Boxes()
        {
            var root = GameObject.Find(RootName);
            if (root == null) throw new InvalidOperationException($"There is no '{RootName}' in the open scene. Open the TestField scene, or build the boxes first.");
            return root.transform;
        }

        // Run it again after changing anything in the room both cameras film: the still pictures are taken anew.
        public static void Fit(Transform root)
        {
            var graph = Graph();
            foreach (var view in Views) Fit(root, view, graph);
            Write(root.Find("Note/Text"), DeepBoxes.NoteWords);
            Write(root.Find("Note/Open"), DeepBoxes.NoteOpen);
        }

        static void Fit(Transform root, View view, ScriptGraphAsset graph)
        {
            var mounted = root.Find(view.Holder);
            var camera = Eye(mounted, view);
            var old = mounted.Find(LensName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var lens = ExperimentParts.Part(mounted, LensName, Lens(), FacilityBuilder.MetalMaterial(), false);
            lens.transform.localPosition = view.Mount;
            var variables = ExperimentParts.Run(lens, graph);
            variables.Set(Eyes, camera.gameObject);
            variables.Set(Box, root.Find(view.Box));
            Show(root.Find($"{view.Box}/Panel").GetComponent<MeshRenderer>(), camera, view, root.Find(view.Box).InverseTransformPoint(camera.transform.position).x);
            camera.gameObject.SetActive(false);
        }

        static Camera Eye(Transform mounted, View view)
        {
            var holder = mounted.Find(CameraName);
            if (holder == null)
            {
                holder = ExperimentParts.Child(mounted, CameraName, Vector3.zero).transform;
                holder.gameObject.AddComponent<Camera>();
                holder.gameObject.AddComponent<BSCameraFeed>();
            }
            holder.gameObject.SetActive(true);
            holder.localPosition = view.Mount + Vector3.forward * CameraBeyond;
            var camera = holder.GetComponent<Camera>();
            camera.enabled = false;
            camera.nearClipPlane = Near;
            camera.farClipPlane = Room(camera).reach.w + FarPastWall;
            camera.fieldOfView = 2f * Mathf.Atan(view.HalfHeight) * Mathf.Rad2Deg;
            var rendering = camera.GetUniversalAdditionalCameraData();
            rendering.renderShadows = false;
            rendering.renderPostProcessing = false;

            var feed = holder.GetComponent<BSCameraFeed>();
            (feed.feedId, feed.displayName, feed.feedCamera) = (view.Feed, view.Title, camera);
            (feed.maxWidth, feed.maxHeight, feed.maxFps) = (Width, Height, RendersPerSecond);
            EditorUtility.SetDirty(camera);
            EditorUtility.SetDirty(rendering);
            EditorUtility.SetDirty(feed);
            return camera;
        }

        // The box's far end is seen from in front only, and small from across the room.
        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/DeepBoxView.asset");
            var isLive = writer.Read(typeof(GameObject), "activeSelf", writer.Get(Eyes));
            var head = writer.Call(typeof(Transform), "InverseTransformPoint", new[] { typeof(Vector3) }, writer.Get(Box), writer.Add(new GetLocalUserState()).userPosition).result;
            var isInFront = writer.IsMore(0f, writer.Read(typeof(Vector3), "z", head));
            var isNear = writer.IsMore(writer.Choose(isLive, StillFrom, LiveWithin), writer.Length(head));
            var isWanted = writer.Both(isInFront, isNear);
            var changes = writer.When(writer.Not(writer.IsSame(isWanted, isLive)));
            writer.Flow(Resting.Every(writer, SecondsBetweenLooks), changes.enter);
            writer.InOrder(changes.ifTrue, writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, writer.Get(Eyes), isWanted));
            return writer.Save();
        }

        static void Show(MeshRenderer panel, Camera camera, View view, float rightOfBox)
        {
            if (!panel.TryGetComponent<BSFeedMonitor>(out var monitor)) monitor = panel.gameObject.AddComponent<BSFeedMonitor>();
            (monitor.feedId, monitor.targetRenderer, monitor.materialIndex, monitor.textureProperty) = (view.Feed, panel, 0, "_BackMap");
            EditorUtility.SetDirty(monitor);

            var look = panel.sharedMaterial;
            var (reach, rightOfMiddle) = Room(camera);
            look.SetFloat("_BackIsView", 1f);
            look.SetVector("_RoomReach", reach);
            look.SetVector("_ViewReach", new Vector4(view.HalfHeight * Width / Height, view.HalfHeight, rightOfMiddle, rightOfBox));
            look.SetTexture("_BackMap", Still(camera, $"Assets/TestField/Textures/{view.Feed}.png"));
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssetIfDirty(look);
        }

        // As the lens looks: half the room's width, how far the floor, the ceiling and the wall ahead are, and how far right of the room's middle the lens is.
        static (Vector4 reach, float rightOfMiddle) Room(Camera camera)
        {
            var area = FacilityLayout.Find(AreaNumber);
            Vector3 Seen(float across, float up, float along) => camera.transform.InverseTransformPoint(area.Origin + area.Turn * new Vector3(across, up, along));
            Vector3 one = Seen(-area.width / 2f, 0f, 0f), other = Seen(area.width / 2f, area.height, area.depth);
            Vector3 low = Vector3.Min(one, other), high = Vector3.Max(one, other);
            return (new Vector4((high.x - low.x) / 2f, -low.y, high.y, high.z), -(low.x + high.x) / 2f);
        }

        static Texture2D Still(Camera camera, string path)
        {
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var active = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
                File.WriteAllBytes(path, picture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                camera.ResetAspect();
                RenderTexture.active = active;
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(picture);
            }
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            foreach (var (platform, format) in new[] { ("Standalone", TextureImporterFormat.BC7), ("Android", TextureImporterFormat.ASTC_6x6) })
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = 1024, format = format });
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Write(Transform words, string text)
        {
            var print = words.GetComponent<TextMeshPro>();
            print.text = text;
            EditorUtility.SetDirty(print);
        }

        static MeshDraft Lens()
        {
            const float sunk = ControlMeshes.JointDepth, plate = 0.022f;
            Rect dark = ControlMeshes.Paint("steelDark"), light = ControlMeshes.Paint("steelLight"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.ChamferedBox(Vector3.forward * ((plate - sunk) / 2f), new Vector3(0.18f, 0.18f, plate + sunk), 0.006f, (_, __) => dark);
            Barrel(plate - sunk, 0.03f, 0.066f, amber);
            Barrel(0.03f - sunk, 0.05f, 0.056f, light);
            Barrel(0.05f - sunk, 0.054f, 0.044f, dark);
            return draft;

            void Barrel(float from, float to, float radius, Rect paint) =>
                draft.Rod(Vector3.forward * from, Vector3.forward * to, radius, 32, paint);
        }
    }
}
