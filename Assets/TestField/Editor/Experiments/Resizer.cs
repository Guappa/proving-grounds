using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TestField.Building
{
    // The Resizer: a gun that makes players and loose things twice or half as big with each hit (docs/resizer.md).
    static class Resizer
    {
        internal const string Root = "Resizer", GunName = "ResizerGun";
        const string Model = "Resizer";
        // tools/craft/resizer.py models the grip and the horn by the same figures.
        const float GripLength = 0.112f, GripRadius = 0.0168f, FootDepth = 0.0765f, Kilograms = 0.9f;
        static readonly Vector3 GripLean = new Vector3(0f, 0.966f, 0.259f), TriggerFace = new Vector3(0f, 0.048f, 0.0393f), Muzzle = new Vector3(0f, 0.099f, 0.07f);
        static readonly Color GrowGlow = new Color(0.62f, 1f, 0.2f), ShrinkGlow = new Color(0.25f, 0.5f, 1f);

        [MenuItem("Tools/Test Field/Experiments/Build Resizer")]
        static void Build() => ExperimentParts.BuildOnce(Root, Fill);

        static void Fill(Transform root)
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
            PutOnStand();

            var beam = ExperimentParts.Child(gun.transform, "Beam", Muzzle);
            var hit = ExperimentParts.Child(root, "Hit", Vector3.zero).transform;
            var variables = ExperimentParts.Run(gun, ResizerGraphs.Gun());
            FitGrips(gun.transform);
            foreach (var (mode, glow) in new[] { ("Grow", GrowGlow), ("Shrink", ShrinkGlow) })
            {
                var look = PhaserRange.Lit("ResizerShot" + mode, glow);
                variables.Set("beam" + mode, Latchkey.Ray(beam.transform, mode, look));
                variables.Set("burst" + mode, ParticleKit.Burst(hit, "Sparks " + mode, PhaserRange.Spark(), look));
                variables.Set("lamp" + mode, gun.transform.Find($"{Model}Lamp{mode}").gameObject);
            }
            gun.transform.Find(Model + "LampShrink").gameObject.SetActive(false);
            variables.Set("beam", beam.transform);
            foreach (var (name, part) in new[] { ("trigger", "Trigger"), ("cupTwo", "CupTwo"), ("cupThree", "CupThree") }) variables.Set(name, gun.transform.Find(Model + part));
            variables.Set("hit", hit);
            variables.Set("size", GameObject.Find(PlayerSize.Root));
            variables.Set("game", ResizerGraphs.Keys);
            foreach (var mode in new[] { "mode", "shown" }) variables.Set(mode, ResizerGraphs.Grow);
            foreach (var flag in new[] { "held", "isLeft", "isMe" }) variables.Set(flag, false);
            foreach (var number in new[] { "readyAt", "reach", "folded", "movesUntil" }) variables.Set(number, 0f);
            variables.Set("target", "");
            variables.Set(GunAim.End, Vector3.zero);
            variables.Set("firedAt", -10f);
            foreach (var sound in new[] { ResizerGraphs.Fire, ResizerGraphs.Resizes, ResizerGraphs.Swap }) SoundGraphs.GiveTakes(variables, sound.Name, sound);
            variables.Set(ResizerGraphs.GunSound, ResizerGraphs.Fire.SourceOn(gun.transform, "Shot sound", Muzzle));
            variables.Set(ResizerGraphs.HitSound, ResizerGraphs.Resizes.SourceOn(hit, "Resize sound", Vector3.zero));
            Aim(gun.transform);
        }

        internal static void FitAim()
        {
            ResizerGraphs.Gun();
            Aim(GameObject.Find($"{Root}/{GunName}").transform);
        }

        static void GiveThings(VariableDeclarations variables)
        {
            variables.Set("things", GameObject.Find(ThingSize.Root));
            variables.Set("thing", -1);
        }

        static void Aim(Transform gun)
        {
            Material grow = AimLook.Look("Grow", GrowGlow), shrink = AimLook.Look("Shrink", ShrinkGlow);
            GunAim.Fit(gun, gun, Vector3.zero, GunAim.Part(gun, "Beam"), ResizerGraphs.Reach, true, grow, false,
                GunAim.Parts(gun, Model + "Body", Model + "Trigger", Model + "CupTwo", Model + "CupThree", Model + "LampGrow", Model + "LampShrink", "Beam"));
            var variables = Variables.Object(gun.gameObject);
            variables.Set("line", gun.Find(GunAim.Name + "/Line").GetComponent<MeshRenderer>());
            GiveThings(variables);
            variables.Set("lineGrow", grow);
            variables.Set("lineShrink", shrink);
        }

        // Its place in the scene is where it goes home to.
        [MenuItem("Tools/Test Field/Experiments/Put Resizer On Its Stand")]
        internal static void PutOnStand()
        {
            var gun = GameObject.Find($"{Root}/{GunName}").transform;
            GunDock.Seat(gun, GunWall.ResizerSpot, GunWall.Turn, Vector3.zero, GripLean, FootDepth);
            EditorSceneManager.MarkSceneDirty(gun.gameObject.scene);
        }

        internal static void FitGrips(Transform gun)
        {
            var shape = new GripFit.Handle(Vector3.zero, GripLean, GripRadius, GripRadius, GripLength);
            var (headset, flatScreen) = GunGrips.Fit(gun, Vector3.zero, Solids, shape, GunAim.Parts(gun, Model + "Body", Model + "Trigger", Model + "CupTwo", Model + "CupThree"), TriggerFace);
            foreach (var grip in new[] { headset, flatScreen })
            {
                // B teleports in the app; here it swaps between growing and shrinking.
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
            housing.center = new Vector3(0f, 0.099f, 0.024f);
            housing.size = new Vector3(0.075f, 0.075f, 0.18f);
        }
    }
}
