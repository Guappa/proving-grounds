using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace TestField.Building
{
    // The Latchkey: a gun that shoots two linked doorways, walk into one and out of the other (docs/latchkey.md).
    static class Latchkey
    {
        internal const string Root = "Latchkey", GunName = "LatchkeyGun";
        const string Model = "Latchkey";
        // tools/craft/latchkey.py models the grip by the same figures.
        const float GripLength = 0.112f, GripRadius = 0.0168f, Kilograms = 0.9f;
        static readonly Vector3 GripLean = new Vector3(0f, 0.966f, 0.259f), TriggerFace = new Vector3(0f, 0.048f, 0.0393f), Muzzle = new Vector3(0f, 0.094f, 0.125f);
        const float FootDepth = 0.08f;
        // In the puzzle room's own frame, beside the wall that shuts its view from the arrival hall.
        static readonly Vector3 StandSpot = new Vector3(-5.4f, 0f, 3.7f), SignSpot = new Vector3(-6.9f, 0f, 4.1f);

        [MenuItem("Tools/Test Field/Experiments/Build Latchkey")]
        static void Build() => ExperimentParts.BuildOnce(Root, Fill);

        static void Fill(Transform root)
        {
            var doorways = LatchkeyDoorways.Make(root);
            var gun = Gun(root);
            PutOnStand();
            LatchkeyCeilings.Lay(root);
            Know(gun, root, doorways);
            Aim(root);
        }

        internal static void FitAim()
        {
            LatchkeyGraphs.Gun();
            Aim(GameObject.Find(Root).transform);
        }

        static void Aim(Transform root)
        {
            var gun = root.Find(GunName);
            var looks = System.Array.ConvertAll(new[] { 0, 1 }, index => AimLook.Look("Doorway" + LatchkeyDoorways.Names[index], LatchkeyDoorways.Glows[index]));
            GunAim.Fit(gun, gun, Vector3.zero, GunAim.Part(gun, "Beam"), LatchkeyGraphs.Reach, false, looks[0], true,
                GunAim.Parts(gun, Model + "Body", Model + "LampOne", Model + "LampTwo", Model + "Trigger", "Beam"));
            var aim = gun.Find(GunAim.Name);
            var variables = Variables.Object(gun.gameObject);
            var line = aim.Find("Line").GetComponent<MeshRenderer>();
            variables.Set("line", line);
            variables.Set("cross", aim.Find("Mark").GetComponent<MeshRenderer>());
            variables.Set(LatchkeyGraphs.Outline, AimLook.Show(aim, "Doorway", AimLook.Doorway(), looks[0]));
            for (var index = 0; index < looks.Length; index++) variables.Set(LatchkeyGraphs.LookOf(index), looks[index]);
            foreach (var flag in new[] { LatchkeyGraphs.Fires, LatchkeyGraphs.Clears }) variables.Set(flag, false);
            variables.Set(LatchkeyGraphs.CheckAt, 0f);
            variables.Set(GunAim.End, Vector3.zero);
        }

        // What the gun's graph has to know of the doorways and of the ceilings.
        internal static void Know(VariableDeclarations gun, Transform root, BS.BSTeleporter[] doorways)
        {
            for (var index = 0; index < doorways.Length; index++)
            {
                var name = LatchkeyDoorways.Names[index];
                gun.Set("solids" + name, doorways[index].transform.Find("Solids").gameObject);
                gun.Set("backstop" + name, doorways[index].transform.Find("Backstop").gameObject);
                gun.Set("doorway" + name, doorways[index].transform);
            }
            gun.Set("places", root.Find(LatchkeyCeilings.PlacesName));
            gun.Set("body", root.Find(GunName).GetComponent<Rigidbody>());
            gun.Set("rise", Vector3.up);
            gun.Set(LatchkeyGraphs.Kind, LatchkeyGraphs.OnWall);
            gun.Set("nearestPlace", 0f);
        }

        // Its place in the scene is where it goes home to.
        [MenuItem("Tools/Test Field/Experiments/Put Latchkey On Its Stand")]
        internal static void PutOnStand()
        {
            var root = GameObject.Find(Root).transform;
            var old = root.Find("Stand");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var room = FacilityLayout.Find(PuzzleRoomShell.Number);
            var spot = room.Origin + room.Turn * StandSpot;
            var turn = room.Turn.eulerAngles.y;
            GunDock.Stand(root, "Stand", spot, turn);
            GunDock.Seat(root.Find(GunName), spot, turn, Vector3.zero, GripLean, FootDepth);
            GunSign.Doorway.Stand(root, room.Origin + room.Turn * SignSpot, turn);
        }

        static VariableDeclarations Gun(Transform root)
        {
            var gun = ExperimentParts.Child(root, GunName, Vector3.zero);
            VehicleModels.Add(gun.transform, Model);
            var weight = gun.AddComponent<Rigidbody>();
            weight.mass = Kilograms;
            weight.interpolation = RigidbodyInterpolation.Interpolate;
            weight.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            gun.AddComponent<BSWorldObject>();
            FacilityBuilder.Set(gun.AddComponent<BSSyncedObject>(), synced =>
            {
                synced.FindProperty("kinematicIfNotOwned").boolValue = true;
                foreach (var way in new[] { "takeOwnershipOnCollision", "takeOwnershipOnProximity" }) synced.FindProperty(way).boolValue = false;
                synced.FindProperty("resetAfterSeconds").floatValue = ExperimentParts.SoughtAfterSeconds;
            });
            ContactShadows.AddTo(gun);

            var beam = ExperimentParts.Child(gun.transform, "Beam", Muzzle);
            var hit = ExperimentParts.Child(root, "Hit", Vector3.zero).transform;
            var variables = ExperimentParts.Run(gun, LatchkeyGraphs.Gun());
            FitGrips(gun.transform);
            for (var index = 0; index < LatchkeyDoorways.Names.Length; index++)
            {
                var name = LatchkeyDoorways.Names[index];
                var look = PhaserRange.Lit("LatchkeyShot" + name, LatchkeyDoorways.Glows[index]);
                variables.Set("beam" + name, Ray(beam.transform, name, look));
                variables.Set("burst" + name, ParticleKit.Burst(hit, "Sparks " + name, PhaserRange.Spark(), look));
                variables.Set("lamp" + name, gun.transform.Find($"{Model}Lamp{name}").gameObject);
            }
            gun.transform.Find(Model + "LampTwo").gameObject.SetActive(false);
            variables.Set("fizzle", ParticleKit.Burst(hit, "Fizzle", PhaserRange.Spark(), PhaserRange.Lit("LatchkeyFizzle", ExperimentParts.Amber)));
            variables.Set("beam", beam.transform);
            variables.Set("trigger", gun.transform.Find(Model + "Trigger"));
            variables.Set("hit", hit);
            variables.Set("game", LatchkeyGraphs.Keys);
            variables.Set("next", LatchkeyGraphs.First);
            variables.Set("shown", LatchkeyGraphs.First);
            foreach (var flag in new[] { "held", "isLeft", "good" }) variables.Set(flag, false);
            foreach (var place in new[] { "spot", "out", "foot" }) variables.Set(place, Vector3.zero);
            foreach (var number in new[] { "readyAt", "reach", "down" }) variables.Set(number, 0f);
            variables.Set("firedAt", -10f);
            foreach (var sound in new[] { LatchkeyGraphs.Fire, LatchkeyGraphs.Opens, LatchkeyGraphs.Refused, LatchkeyGraphs.Swap }) SoundGraphs.GiveTakes(variables, sound.Name, sound);
            variables.Set(LatchkeyGraphs.GunSound, LatchkeyGraphs.Fire.SourceOn(gun.transform, "Shot sound", Muzzle));
            variables.Set(LatchkeyGraphs.HitSound, LatchkeyGraphs.Opens.SourceOn(hit, "Doorway sound", Vector3.zero));
            return variables;
        }

        internal static MeshRenderer Ray(Transform beam, string name, Material look)
        {
            var ray = ExperimentParts.Child(beam, "Ray " + name, Vector3.zero);
            ray.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/TestField/Meshes/PhaserBeam.asset");
            var renderer = ray.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.enabled = false;
            return renderer;
        }

        internal static void FitGrips(Transform gun)
        {
            var shape = new GripFit.Handle(Vector3.zero, GripLean, GripRadius, GripRadius, GripLength);
            var (headset, flatScreen) = GunGrips.Fit(gun, Vector3.zero, Solids, shape, GunAim.Parts(gun, Model + "Body", Model + "Trigger"), TriggerFace);
            foreach (var grip in new[] { headset, flatScreen })
            {
                // B teleports in the app; here it swaps whose turn it is.
                FacilityBuilder.Set(grip.GetComponent<BSHeldEvents>(), held => held.FindProperty("blockRightSecondary").boolValue = true);
            }
            var variables = Variables.Object(gun.gameObject);
            variables.Set(PhaserGun.HeadsetGrip, headset);
            variables.Set(PhaserGun.FlatScreenGrip, flatScreen);
        }

        // The grip's own shape comes first: the hand is placed on the first collider found.
        static void Solids(GameObject grip)
        {
            var held = grip.AddComponent<BoxCollider>();
            held.center = new Vector3(0f, -0.008f, 0f);
            held.size = new Vector3(2f * GripRadius, 0.136f, 0.062f);
            var housing = grip.AddComponent<BoxCollider>();
            housing.center = new Vector3(0f, 0.1f, 0.027f);
            housing.size = new Vector3(0.06f, 0.072f, 0.19f);
        }
    }
}
