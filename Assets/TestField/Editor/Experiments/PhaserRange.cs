using System.Reflection;
using AltspaceVRKit.SceneColliders;
using BS;
using TMPro;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TestField.Building
{
    // Area 01's north strip: a dummy that slumps when struck, and a button that stuns whoever presses it. The phaser stands on
    // the gun wall (GunWall.cs), and the stun belongs to no area: a struck player hangs for five seconds wherever they are.
    public static class PhaserRange
    {
        const string RootName = "PhaserRange", SoundFolder = "Assets/TestField/Audio", LastStunLine = "Should read 5.0 s, held the full time";
        const float PadTop = 0.012f, DummyHip = 0.92f, PadRadius = 0.75f, DummyX = -26.5f, DummyZ = 17.1f;
        static readonly Vector3 ConsoleSpot = new Vector3(-26.6f, 0f, 13.4f), BoardSpot = new Vector3(-28.2f, 0f, 14.3f);
        static readonly Color Violet = new Color(0.78f, 0.62f, 1f), Glow = new Color(1f, 0.74f, 0.25f);

        [MenuItem("Tools/Test Field/Experiments/Build Phaser Range")]
        public static void Build() => ExperimentParts.BuildOnce(RootName, root =>
        {
            var gun = Gun(root);
            var (dummy, dummySolid) = Dummy(root);
            gun.Set("dummy", dummy);
            gun.Set("dummySolid", dummySolid);

            var (value, line) = ExperimentParts.Readout(root, "LastStun", BoardSpot, ExperimentParts.FacingWestAreaEntrance, "YOUR LAST STUN", "0.0 s", LastStunLine);
            // Holds a player's name of any length.
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.overflowMode = TextOverflowModes.Ellipsis;
            var console = ControlParts.Console(root, "StunConsole", ConsoleSpot, 0.46f, new[] { 0f });
            console.localRotation = Quaternion.Euler(0f, ExperimentParts.FacingWestAreaEntrance, 0f);
            var button = ControlParts.Button(console, "StunMe", "STUN ME", 0f, "amber", ControlMeshes.Icon.StartStop);
            var stun = Stun(root);
            stun.Holder.Set("lastValue", value);
            stun.Holder.Set("lastLine", line);
            stun.Holder.Set("button", button.Target);
            gun.Set("stun", stun.Object);

            PutOnStand();
        });

        // The gun's place in the scene is where it goes home to. The dummy's note says where to fetch it.
        internal static void PutOnStand()
        {
            var root = GameObject.Find(RootName).transform;
            foreach (var old in new[] { root.Find("Stand"), root.Find("Note") })
                if (old != null) Object.DestroyImmediate(old.gameObject);
            PhaserGun.PutOnStand(root.Find("Phaser"));
            ExperimentParts.Note(root, "Note", new Vector3(-18.6f, 0f, 19.2f), 0f, "01 PHASER DUMMY",
                "Fetch the phaser from the gun wall out in the hall, aim at the dummy and shoot.\n" +
                "Whoever is hit hangs for 5 seconds, then stands where they were. Alone: press STUN ME.",
                ExperimentParts.NotProven,
                "That the beam finds a real player, and that nothing they press lets them out early. Try it on ice, on the wall, in the pool and while riding.");
        }

        static VariableDeclarations Gun(Transform root)
        {
            var gun = PhaserGun.Make(root, "Phaser", Vector3.zero, 0f);
            var beam = ExperimentParts.Child(gun.transform, "Beam", PhaserGun.Muzzle);
            var look = Ray(beam);
            var hit = ExperimentParts.Child(root, "Hit", Vector3.zero);
            ContactShadows.AddTo(gun);

            var variables = ExperimentParts.Run(gun, PhaserGraphs.Gun());
            PhaserGun.FitGrips(gun.transform);
            variables.Set("beam", beam.transform);
            variables.Set("beamLook", look);
            variables.Set("trigger", gun.transform.Find("Trigger"));
            variables.Set("hit", hit.transform);
            variables.Set("burst", ParticleKit.Burst(hit.transform, "Sparks", Spark(), Lit("PhaserSpark", Violet)));
            variables.Set("sound", Sound(beam, "PhaserBeam.wav"));
            variables.Set("firedAt", -10f);
            variables.Set("readyAt", 0f);
            variables.Set(GunAim.End, Vector3.zero);
            variables.Set("reach", 0f);
            variables.Set("target", "");
            Aim(gun.transform);
            return variables;
        }

        internal static void FitAim()
        {
            var gun = GameObject.Find("PhaserRange/Phaser").transform;
            PhaserGraphs.Gun();
            Variables.Object(gun.gameObject).Set(GunAim.End, Vector3.zero);
            Aim(gun);
        }

        static void Aim(Transform gun)
        {
            GunAim.Fit(gun, gun, Vector3.zero, GunAim.Part(gun, "Beam"), PhaserGraphs.Reach, true, AimLook.Look("Spark", AimLook.Spark), false, GunAim.Parts(gun, "Body", "Glass", "Trigger", "Beam"));
        }

        static MeshRenderer Ray(GameObject beam)
        {
            var draft = new MeshDraft();
            draft.Tube(Vector3.zero, Vector3.forward, 0.5f, 10, new Rect(0f, 0f, 1f, 1f));
            var look = ExperimentParts.Part(beam.transform, "PhaserBeam", draft, Lit("PhaserBeam", Violet), false).GetComponent<MeshRenderer>();
            look.enabled = false;
            return look;
        }

        internal static Mesh Spark()
        {
            var draft = new MeshDraft();
            draft.Box(Vector3.zero, Vector3.one, (_, __) => new Rect(0f, 0f, 1f, 1f));
            return draft.Save("Assets/TestField/Meshes/PhaserSpark.asset", false);
        }

        // One graph for the player on this device, and a seat for each player who can hang at once.
        static (GameObject Object, VariableDeclarations Holder) Stun(Transform root)
        {
            var holder = ExperimentParts.Child(root, "Stun", Vector3.zero);
            var words = ExperimentParts.Child(holder.transform, "Words", Vector3.zero);
            var variables = ExperimentParts.Run(holder, PhaserGraphs.Stun());
            variables.Set("words", words.transform);
            variables.Set("count", Countdown(words.transform, new Vector3(0f, -0.2f, 1.2f), 1f));
            variables.Set("sound", Sound(words, "PhaserStun.wav"));
            foreach (var state in new[] { "asked", "stunned", "seated" }) variables.Set(state, false);
            foreach (var number in new[] { "askedAt", "claimedAt", "since", "safeUntil" }) variables.Set(number, 0f);
            variables.Set("pick", -1);
            variables.Set("swimming", GameObject.Find(Swimming.RootName));
            variables.Set("seatAt", Vector3.zero);
            variables.Set("seatTurn", Quaternion.identity);
            variables.Set("how", LastStunLine);
            variables.Set("shot", "nobody yet");
            for (var index = 0; index < PhaserGraphs.Seats; index++)
            {
                var body = SeatBody(root, index);
                var ring = Ring(body.transform, FeetLevel);
                variables.Set("root" + index, body.transform);
                variables.Set("sync" + index, body.GetComponent<BSSyncedObject>());
                variables.Set("ring" + index, ring.transform);
                variables.Set("ringLook" + index, ring);
                variables.Set("ringSize" + index, 0f);
                // On the body itself: as a child of a body that stands still, the seat falls away under whoever sits on it.
                var seat = Mounts.SeatOn(body, Vector3.down * PhaserGraphs.StandingHeight, Stunned(0f), jumpsOff: false);
                Slumped(seat);
                variables.Set("seat" + index, seat);
            }
            foreach (var (picked, first) in new[] { ("seat", "seat0"), ("seatRoot", "root0"), ("sync", "sync0") }) variables.Set(picked, variables.Get(first));
            return (holder, variables);
        }

        // Kept under the floor until someone is struck, out of reach of every ray and hand.
        static GameObject SeatBody(Transform root, int index)
        {
            var body = ExperimentParts.Child(root, SeatName(index), new Vector3(DummyX - index, -20f, DummyZ), ExperimentParts.FacingEastAreaEntrance);
            body.AddComponent<BSObjectId>();
            var still = body.AddComponent<Rigidbody>();
            still.isKinematic = true;
            still.useGravity = false;
            body.AddComponent<BSWorldObject>();
            FacilityBuilder.Set(body.AddComponent<BSSyncedObject>(), synced =>
            {
                foreach (var way in new[] { "takeOwnershipOnCollision", "takeOwnershipOnProximity", "takeOwnershipOnGrab" }) synced.FindProperty(way).boolValue = false;
                synced.FindProperty("resetAfterSeconds").floatValue = 0f;
            });
            return body;
        }

        // Limp in the air: folded over at the hips, knees bent, feet and arms hanging. Measured from the player's eyes, with the
        // hips back and up by what the fold takes, so the view stays where it was. The head follows the view, whatever the pose.
        const float FeetLevel = -1.5f;
        static readonly Vector3 Hips = new Vector3(0f, -0.34f, -0.66f);

        static SeatPose Stunned(float sway)
        {
            var pose = SeatPose.Default;
            pose.pelvisPosition = Hips;
            pose.pelvisRotation = Quaternion.Euler(-12f, 0f, 0f);
            pose.leftFootPosition = Hips + new Vector3(-0.12f, -0.72f, -sway);
            pose.rightFootPosition = Hips + new Vector3(0.12f, -0.76f, 0.11f + sway);
            pose.leftFootRotation = Quaternion.Euler(68f, -6f, 0f);
            pose.rightFootRotation = Quaternion.Euler(60f, 6f, 0f);
            pose.leftKneeHint = Hips + new Vector3(-0.14f, -0.35f, 0.6f);
            pose.rightKneeHint = Hips + new Vector3(0.14f, -0.35f, 0.6f);
            pose.chestHint = Hips + new Vector3(sway, 0.26f, 0.33f);
            pose.leftHandPosition = Hips + new Vector3(-0.19f + sway, -0.32f, 0.3f);
            pose.rightHandPosition = Hips + new Vector3(0.19f + sway, -0.32f, 0.3f);
            pose.leftHandRotation = pose.rightHandRotation = Quaternion.Euler(90f, 0f, 0f);
            pose.leftElbowHint = Hips + new Vector3(-0.3f, 0.01f, 0.13f);
            pose.rightElbowHint = Hips + new Vector3(0.3f, 0.01f, 0.13f);
            return pose;
        }

        // Seats and graph in place, so the rest of the range keeps its hand edits.
        [MenuItem("Tools/Test Field/Experiments/Refit Stun")]
        public static void RefitStun()
        {
            PhaserGraphs.Stun();
            var root = GameObject.Find(RootName).transform;
            Variables.Object(root.Find("Stun").gameObject).Set("swimming", GameObject.Find(Swimming.RootName));
            for (var index = 0; index < PhaserGraphs.Seats; index++)
            {
                var seat = root.Find(SeatName(index)).GetComponent<BSSeat>();
                seat.Pose = Stunned(0f);
                Slumped(seat);
                EditorUtility.SetDirty(seat);
            }
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        }

        static string SeatName(int index) => $"StunSeat{index + 1}";

        static void Slumped(BSSeat seat)
        {
            const float sway = 0.035f, seconds = 2.4f;
            var keys = new[] { Stunned(-sway), Stunned(sway) };
            var set = typeof(BSSeat).GetMethod("SetPoseAnimationKeys", BindingFlags.NonPublic | BindingFlags.Instance);
            if (!(bool)set.Invoke(seat, new object[] { keys, seconds })) Debug.LogError($"The stun seat {seat.name} refused its swaying pose: a point in PhaserRange.Stunned is out of range.");
        }

        static (GameObject Holder, Collider Solid) Dummy(Transform root)
        {
            var pad = ExperimentParts.Child(root, "Practice dummy", new Vector3(DummyX, 0f, DummyZ), ExperimentParts.FacingEastAreaEntrance).transform;
            var ring = Floor(pad);
            var post = new MeshDraft();
            post.StartMetal();
            Rect dark = ControlMeshes.Paint("steelDark"), light = ControlMeshes.Paint("steelLight");
            post.Turned(new[]
            {
                new Vector2(0.27f, PadTop - 0.002f), new Vector2(0.27f, 0.04f), new Vector2(0.26f, 0.05f), new Vector2(0.06f, 0.064f), new Vector2(0.045f, 0.09f),
                new Vector2(0.034f, 0.1f), new Vector2(0.034f, DummyHip - 0.09f),
            }, 28, dark);
            post.Sphere(Vector3.up * (DummyHip - 0.03f), 0.075f, 20, 12, light);
            ExperimentParts.Part(pad, "PhaserDummyPost", post, FacilityBuilder.MetalMaterial(), true);

            var body = ExperimentParts.Child(pad, "Body", Vector3.up * DummyHip);
            body.layer = ColliderRoles.LayerOf(ColliderRole.Prop);
            ExperimentParts.Part(body.transform, "PhaserDummyBody", Torso(), FacilityBuilder.MetalMaterial(), false);
            var solid = body.AddComponent<CapsuleCollider>();
            solid.center = Vector3.up * 0.36f;
            solid.height = 0.86f;
            solid.radius = 0.2f;
            ContactShadows.AddTo(body);

            var variables = ExperimentParts.Run(pad.gameObject, PhaserGraphs.PracticeDummy());
            variables.Set("body", body.transform);
            variables.Set("count", Countdown(FacingPlayer(pad, new Vector3(0f, 2.05f, 0f)), Vector3.zero, 2.2f));
            variables.Set("sound", Sound(body, "PhaserStun.wav"));
            variables.Set("ring", ring.transform);
            variables.Set("ringLook", ring);
            variables.Set("struck", false);
            variables.Set("since", -60f);
            variables.Set("lean", 0f);
            variables.Set("ringSize", 0f);
            return (pad.gameObject, solid);
        }

        // Turned like a shop dummy and flattened front to back, its arms hanging.
        internal static MeshDraft Torso(int sides = 28)
        {
            int around = sides * 4 / 7, up = sides * 5 / 14;
            Rect white = ControlMeshes.Paint("wallPanel"), dark = ControlMeshes.Paint("steelDark"), amber = ControlMeshes.Paint("amber");
            var draft = new MeshDraft();
            draft.StartMetal();
            draft.Placement = Matrix4x4.Scale(new Vector3(1f, 1f, 0.68f));
            draft.Turned(new[]
            {
                new Vector2(0.0001f, -0.03f), new Vector2(0.11f, -0.02f), new Vector2(0.155f, 0.03f), new Vector2(0.15f, 0.1f), new Vector2(0.137f, 0.18f), new Vector2(0.15f, 0.25f),
                new Vector2(0.172f, 0.31f),
            }, sides, white, true);
            draft.Turned(new[] { new Vector2(0.172f, 0.31f), new Vector2(0.178f, 0.312f), new Vector2(0.18f, 0.358f), new Vector2(0.174f, 0.36f) }, sides, amber);
            draft.Turned(new[]
            {
                new Vector2(0.174f, 0.36f), new Vector2(0.176f, 0.42f), new Vector2(0.165f, 0.47f), new Vector2(0.13f, 0.51f), new Vector2(0.07f, 0.535f), new Vector2(0.044f, 0.552f),
            }, sides, white, true);
            draft.Turned(new[] { new Vector2(0.05f, 0.53f), new Vector2(0.046f, 0.62f) }, sides, dark);
            draft.Placement = Matrix4x4.TRS(new Vector3(0f, 0.7f, 0.01f), Quaternion.identity, new Vector3(0.84f, 1.12f, 0.96f));
            draft.Sphere(Vector3.zero, 0.112f, sides, around, white);
            draft.Placement = Matrix4x4.identity;
            foreach (var side in new[] { -1f, 1f })
            {
                Vector3 shoulder = new Vector3(side * 0.2f, 0.44f, 0f), elbow = new Vector3(side * 0.235f, 0.17f, 0.005f), hand = new Vector3(side * 0.225f, -0.08f, 0.05f);
                draft.Sphere(shoulder, 0.055f, around, up, dark);
                draft.Tube(shoulder, elbow, 0.036f, around, white);
                draft.Sphere(elbow, 0.04f, around, up, dark);
                draft.Tube(elbow, hand, 0.031f, around, white);
                draft.Sphere(hand, 0.043f, around, up, dark);
            }
            return draft;
        }

        // A low round pad with a line of light that shows while the dummy is stunned.
        static MeshRenderer Floor(Transform pad)
        {
            const int sides = 48;
            var disc = new MeshDraft();
            disc.StartMetal();
            disc.Turned(new[]
            {
                new Vector2(PadRadius, 0f), new Vector2(PadRadius, PadTop - 0.005f), new Vector2(PadRadius - 0.008f, PadTop), new Vector2(0.0001f, PadTop),
            }, sides, ControlMeshes.Paint("steelDark"));
            ExperimentParts.Part(pad, "StunPadFloor", disc, FacilityBuilder.MetalMaterial(), true);
            return Ring(pad, PadTop + 0.004f);
        }

        // Seen from above and below, as a player can be struck in the air.
        static MeshRenderer Ring(Transform holder, float height)
        {
            var light = new MeshDraft();
            Vector2 outer = new Vector2(PadRadius - 0.05f, 0f), inner = new Vector2(PadRadius - 0.09f, 0f);
            light.Turned(new[] { outer, inner }, 48, new Rect(0f, 0f, 1f, 1f));
            light.Turned(new[] { inner, outer }, 48, new Rect(0f, 0f, 1f, 1f));
            var ring = ExperimentParts.Part(holder, "StunRing", light, Lit("StunPadRing", Glow), false).GetComponent<MeshRenderer>();
            ring.transform.localPosition = Vector3.up * height;
            ring.enabled = false;
            return ring;
        }

        static TextMeshPro Countdown(Transform parent, Vector3 spot, float size) =>
            ExperimentParts.Words(parent, "Countdown", "", size, Glow, spot, new Vector2(1.4f, 0.6f), TextAlignmentOptions.Center);

        // Turns to whoever looks, staying upright, so its words never show their mirrored backs.
        static Transform FacingPlayer(Transform parent, Vector3 spot)
        {
            var holder = ExperimentParts.Child(parent, "Countdown holder", spot);
            holder.AddComponent<BSObjectId>();
            FacilityBuilder.Set(holder.AddComponent<BSBillboard>(), billboard =>
            {
                billboard.FindProperty("enableXAxis").boolValue = false;
                billboard.FindProperty("enableZAxis").boolValue = false;
            });
            return holder.transform;
        }

        internal static Material Lit(string name, Color colour) => ExperimentParts.MaterialOnce(name, "Universal Render Pipeline/Unlit", made => made.SetColor("_BaseColor", colour));

        static AudioSource Sound(GameObject holder, string file)
        {
            var path = $"{SoundFolder}/{file}";
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono = true;
            importer.defaultSampleSettings = new AudioImporterSampleSettings
            {
                loadType = AudioClipLoadType.DecompressOnLoad, compressionFormat = AudioCompressionFormat.ADPCM, preloadAudioData = true, sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
            };
            var settings = new SerializedObject(importer);
            settings.FindProperty("m_Normalize").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            importer.SaveAndReimport();
            var source = holder.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            source.playOnAwake = false;
            source.volume = 0.7f;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.bypassReverbZones = true;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = 22f;
            return source;
        }
    }
}
