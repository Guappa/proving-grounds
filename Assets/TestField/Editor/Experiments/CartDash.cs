using BS.VisualScripting;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // The two dash screens: speed in km/h and a lamp for the headlights. Every copy reads what it already works out for the ride's
    // sounds and lights, so a passer-by and a late joiner see the same. Nothing runs while nobody can see the dash.
    static class CartDash
    {
        internal const string Name = "HillCartDash";
        const string Lamps = "lamps", Ride = "ride", Shown = "shown", Kmh = "kmh", Lit = "lit";
        const float ScreenHeight = 0.084f, OffGlass = 0.001f, SecondsBetweenReadings = 0.2f, KmhPerMetreASecond = 3.6f;

        public static void Fit(GameObject cart, ScriptGraphAsset graph)
        {
            var dash = Screens(cart.transform.Find("Look"));
            var variables = SoundGraphs.Attach(dash.gameObject, graph);
            variables.Set(Lamps, cart.transform.Find(CartLamps.HolderName).gameObject);
            variables.Set(Ride, SoundFitter.FindOrMake(cart.transform, VehicleSounds.HolderName).gameObject);
            variables.Set(Shown, dash);
            variables.Set(Kmh, 0f);
            variables.Set(Lit, false);
        }

        static MeshRenderer Screens(Transform look)
        {
            var made = look.Find(Name);
            if (made != null) return made.GetComponent<MeshRenderer>();
            var draft = new MeshDraft();
            var screens = CraftSpots.Of("HillCart").screens;
            for (var index = 0; index < screens.Length; index++)
            {
                var way = screens[index].way.normalized;
                draft.Face(screens[index].at + way * OffGlass, way, Vector3.ProjectOnPlane(Vector3.up, way).normalized, screens[index].radius * 2f, ScreenHeight, new Rect(index, 0f, 1f, 1f));
            }
            return ExperimentParts.Part(look, Name, draft, ExperimentParts.MaterialOnce("CartDash", "TestField/CartDash", _ => { }), false).GetComponent<MeshRenderer>();
        }

        public static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/CartDash.asset");
            var isSeen = writer.When(writer.Read(typeof(Renderer), "isVisible", writer.Get(Shown)));
            writer.Flow(Resting.Every(writer, SecondsBetweenReadings), isSeen.enter);
            var kmh = writer.Maths("Round", writer.Times(writer.GetFrom(writer.Get(Ride), VehicleSounds.Pace), KmhPerMetreASecond));
            var lit = writer.GetFrom(writer.Get(Lamps), CartLamps.Lit);
            var changed = writer.When(writer.Not(writer.Both(writer.IsSame(kmh, writer.Get(Kmh)), writer.IsSame(lit, writer.Get(Lit)))));
            writer.Flow(isSeen.ifTrue, changed.enter);
            var screen = writer.Read(typeof(Renderer), "material", writer.Get(Shown));
            writer.InOrder(changed.ifTrue, writer.Set(Kmh, kmh), writer.Set(Lit, lit), Show("_Kmh", writer.Get(Kmh)), Show("_Lit", writer.Choose(writer.Get(Lit), 1f, 0f)));
            return writer.Save();

            InvokeMember Show(string property, ValueOutput value) => writer.Call(typeof(Material), "SetFloat", new[] { typeof(string), typeof(float) }, screen, property, value);
        }
    }
}
