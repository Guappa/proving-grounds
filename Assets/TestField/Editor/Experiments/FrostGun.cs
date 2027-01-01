using System;
using System.Linq;
using AltspaceVRKit.SceneColliders;
using BS;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TestField.Building
{
    // Our own shell on AltPlay's frost gun. Its graphs, ice and sleds are AltPlay's and stay as they are.
    public static class FrostGun
    {
        internal const string GunName = "Frost crystal 1";
        const string FrostName = "AltPlayFrost", StandName = "Gun stand";
        const string Model = "FrostReins", ShellName = "PG-05";
        const float Kilograms = 1.2f;

        // tools/craft/reins.py models the grip by the same figures.
        const float GripLength = 0.118f, GripRadius = 0.0185f, FootDepth = 0.082f;
        // The logo fills the flat of the rear cover at the left of the lettering, whichever side is seen.
        const float MarkHeight = 0.022f, MarkMiddle = 0.103f, MarkCover = -0.0065f, MarkAlong = 0.0165f, MarkLift = 0.0004f, MarkEdge = 0.002f;
        static readonly Vector3 GripLean = new Vector3(0f, 0.94f, 0.342f), TriggerFace = new Vector3(0f, 0.038f, 0.046f);
        internal static readonly Vector3 NoseTip = new Vector3(0f, 0.1f, 0.155f);

        const float AimReach = 30f, DockDepth = 0.012f, NearMetres = 8f;
        internal const float NoFrost = 1f, FullFrost = 0.2f, FreezeRate = 0.35f, LeverTravel = 0.004f, LeverRate = 8f;

        [MenuItem("Tools/Test Field/Experiments/Dress Frost Gun")]
        public static void Dress()
        {
            var frost = GameObject.Find(FrostName);
            if (frost == null) throw new InvalidOperationException($"No {FrostName} in the open scene: open TestField.unity first.");
            var gun = frost.transform.Find(GunName);
            var variables = Variables.Object(gun.gameObject);
            var grip = gun.Find(GunGrips.Headset);
            var mist = Mist(gun);
            mist.SetParent(gun, true);
            mist.localRotation = Quaternion.identity;
            foreach (var old in new[] { gun.Find("Looks/Look"), gun.Find("Looks/" + ShellName), gun.Find("Looks/" + GunAim.Name), gun.Find("Looks/Melts"), gun.Find("Body") })
                if (old != null) Object.DestroyImmediate(old.gameObject);

            var shell = ExperimentParts.Child(gun.Find("Looks"), ShellName, Vector3.zero).transform;
            shell.SetPositionAndRotation(grip.position, grip.rotation);
            VehicleModels.Add(shell, Model);
            shell.Find(Model + "Frost").GetComponent<MeshRenderer>().sharedMaterial = Frost();
            Logo(shell);
            variables.Set("melts", shell.Find(Model + "Ice").gameObject);
            FitGrips();
            mist.localPosition = grip.localPosition + NoseTip;
            gun.GetComponent<Rigidbody>().mass = Kilograms;
            FacilityBuilder.Set(gun.GetComponent<BSSyncedObject>(), synced => synced.FindProperty("resetAfterSeconds").floatValue = ExperimentParts.SoughtAfterSeconds);
            ContactShadows.AddTo(gun.gameObject);

            var look = ExperimentParts.Run(shell.gameObject, Graph());
            look.Set("gun", gun.gameObject);
            look.Set("mist", mist.gameObject);
            look.Set("lever", shell.Find(Model + "Trigger"));
            look.Set("frostLook", shell.Find(Model + "Frost").GetComponent<MeshRenderer>());
            foreach (var number in new[] { "frost", "squeeze" }) look.Set(number, 0f);
            FitAim();
            EditorSceneManager.MarkSceneDirty(frost.scene);
        }

        [MenuItem("Tools/Test Field/Experiments/Put Up Frost Gun Sign")]
        static void PutUpSign()
        {
            var frost = GameObject.Find(FrostName).transform;
            var note = frost.Find("Frost note");
            if (note != null) Object.DestroyImmediate(note.gameObject);
            GunSign.Frost.Stand(frost, new Vector3(12.8f, 0f, 78.4f), 90f);
            EditorSceneManager.MarkSceneDirty(frost.gameObject.scene);
        }

        static Transform Mist(Transform gun) => gun.Find($"Looks/{GunAim.Name}/Mist") ?? gun.Find("Mist");

        static Transform Shell(Transform gun) => gun.Find($"Looks/{GunAim.Name}/{ShellName}") ?? gun.Find("Looks/" + ShellName);

        // It hits nothing: it lays ice under its rider and carries them the way it points, so it has no aiming line.
        internal static void FitAim()
        {
            var gun = GameObject.Find(FrostName).transform.Find(GunName);
            GunAim.Fit(gun, gun.Find("Looks"), gun.Find(GunGrips.Headset).localPosition, Mist(gun), AimReach, false, null, false, Shell(gun), Mist(gun));
        }

        public static void PutOnStand(Vector3 spot, float turn)
        {
            var frost = GameObject.Find(FrostName).transform;
            var old = frost.Find(StandName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            // Solid to walk into, but on the ice's own layer, so it is not in the way of a ride started right behind it.
            // Ends under the gun's foot, or it would push the gun out of the hand that lifts it.
            GunDock.Stand(frost, StandName, spot, turn, DockDepth, LayerMask.NameToLayer("UserLayer2"));
            var gun = frost.Find(GunName);
            GunDock.Seat(gun, spot, turn, gun.Find(GunGrips.Headset).localPosition, GripLean, FootDepth);
            Variables.Object(gun.gameObject).Set("home", gun.position);
            EditorSceneManager.MarkSceneDirty(frost.gameObject.scene);
        }

        // The grip's own shape comes first: the hand is placed on the first collider found.
        static void Solids(GameObject grip)
        {
            var held = grip.AddComponent<BoxCollider>();
            held.center = new Vector3(0f, -0.004f, 0f);
            held.size = new Vector3(2f * GripRadius, 0.144f, 0.066f);
            var housing = grip.AddComponent<BoxCollider>();
            housing.center = new Vector3(0f, 0.101f, 0.033f);
            housing.size = new Vector3(0.062f, 0.058f, 0.17f);
        }

        internal static void FitGrips()
        {
            var gun = GameObject.Find(FrostName).transform.Find(GunName);
            var shape = new GripFit.Handle(Vector3.zero, GripLean, GripRadius, GripRadius, GripLength);
            var (headset, flatScreen) = GunGrips.Fit(gun, gun.Find(GunGrips.Headset).localPosition, Solids, shape, new[] { Shell(gun).Find(Model + "Body"), Shell(gun).Find(Model + "Trigger") }, TriggerFace);
            // AltPlay's trigger graph hears two handles, of which a device only ever has one.
            Variables.Object(gun.gameObject).Set("handle 0", headset);
            Variables.Object(gun.gameObject).Set("handle 1", flatScreen);
        }

        static void Logo(Transform shell)
        {
            var marks = new[] { -1f, 1f }.Select(side => (new Vector3(side * 0.2f, MarkMiddle, MarkCover - side * MarkAlong), Vector3.left * side, Vector3.up, MarkHeight));
            BrandMarks.OnShell(shell, shell.Find(Model + "Body").GetComponent<MeshFilter>(), MarkLift, MarkEdge, marks);
        }

        // The mist shows on every copy while the gun is ridden, so the frost creeps for everyone; the lever moves for the holder.
        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/FrostGunLook.asset");
            var elapsed = writer.Read(typeof(Time), "deltaTime");
            var look = writer.Get("frostLook");
            var iced = writer.When(writer.IsMore(writer.Get("frost"), 0f));
            var rides = writer.Choose(writer.Read(typeof(GameObject), "activeSelf", writer.Get("mist")), 1f, 0f);
            writer.Flow(writer.InOrder(Resting.Frames(writer, NearMetres, writer.Either(writer.Read(typeof(GameObject), "activeSelf", writer.Get("mist")), writer.IsMore(writer.Get("frost"), 0f))),
                writer.Set("frost", writer.Maths("MoveTowards", writer.Get("frost"), rides, writer.Times(elapsed, FreezeRate))),
                writer.Set("squeeze", writer.Maths("MoveTowards", writer.Get("squeeze"), writer.GetFrom(writer.Get("gun"), "mine"), writer.Times(elapsed, LeverRate))),
                writer.Write(typeof(Transform), "localPosition", writer.Get("lever"), writer.Scaled(Vector3.back * LeverTravel, writer.Get("squeeze"))),
                writer.Write(typeof(Renderer), "enabled", look, writer.IsMore(writer.Get("frost"), 0f))), iced.enter);
            var paint = writer.Read(typeof(Renderer), "material", look);
            writer.Flow(iced.ifTrue, writer.Call(typeof(Material), "SetFloat", new[] { typeof(string), typeof(float) }, paint, "_Cutoff", writer.Maths("Lerp", NoFrost, FullFrost, writer.Get("frost"))).enter);
            return writer.Save();
        }

        // Cut out by its own freezing order: the graph lowers the cut, and the frost spreads.
        static Material Frost() => ExperimentParts.MaterialOnce("FrostReinsFrost", "Universal Render Pipeline/Lit", made =>
        {
            made.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TestField/Textures/Vehicles/FrostReinsFrost.png"));
            made.SetFloat("_Metallic", 0f);
            made.SetFloat("_Smoothness", 0.75f);
            made.SetFloat("_AlphaClip", 1f);
            made.SetFloat("_Cutoff", NoFrost);
            made.EnableKeyword("_ALPHATEST_ON");
            made.SetOverrideTag("RenderType", "TransparentCutout");
            made.renderQueue = (int)RenderQueue.AlphaTest;
        });
    }
}
