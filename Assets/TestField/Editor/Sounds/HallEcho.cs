using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TestField.Building
{
    // A faint large-hall echo on voices, heard only by a player whose head is in the arrival hall. The world's own sounds stay out of it.
    static class HallEcho
    {
        const string RootName = "HallEcho", ZoneName = "Echo", Zone = "zone", Level = "level", Room = "room";
        // How strong and how long the echo is, in the zone's own units: hundredths of a decibel and seconds.
        const int Strength = -1200, HighTones = -600, FirstEchoes = -1200, Tail = -400;
        const float TailSeconds = 1.7f, HighTonesShare = 0.6f, FirstEchoesAfter = 0.02f, TailAfter = 0.03f;
        const int Silent = -10000, FadesOver = 4000;
        const float LooksEvery = 0.1f, FadeSeconds = 0.6f;
        // The zone reaches everywhere, so that only the graph decides where it is heard.
        const float FullWithin = 900f, EndsAt = 1000f;

        [MenuItem("Tools/Test Field/Experiments/Build Hall Echo")]
        static void Build()
        {
            ExperimentParts.BuildOnce(RootName, root =>
            {
                var holder = ExperimentParts.Child(root, ZoneName, Vector3.zero);
                var zone = holder.AddComponent<AudioReverbZone>();
                zone.reverbPreset = AudioReverbPreset.User;
                (zone.minDistance, zone.maxDistance) = (FullWithin, EndsAt);
                (zone.room, zone.roomHF, zone.roomLF) = (Silent, HighTones, 0);
                (zone.decayTime, zone.decayHFRatio) = (TailSeconds, HighTonesShare);
                (zone.reflections, zone.reflectionsDelay) = (FirstEchoes, FirstEchoesAfter);
                (zone.reverb, zone.reverbDelay) = (Tail, TailAfter);
                holder.SetActive(false);
                var variables = ExperimentParts.Run(ExperimentParts.Child(root, "Listener", Vector3.zero), Graph());
                variables.Set(Zone, zone);
                variables.Set(Level, 0f);
                variables.Set(Room, Inside());
            });
            KeepSoundsOut();
        }

        static Bounds Inside()
        {
            var room = new Bounds();
            room.SetMinMax(new Vector3(FacilityLayout.HallWest, -1f, FacilityLayout.HallSouth), new Vector3(FacilityLayout.HallEast, FacilityLayout.HallHeight, FacilityLayout.HallNorth));
            return room;
        }

        // Every source of the world, also those whose thing is switched off.
        static void KeepSoundsOut()
        {
            foreach (var source in Echoing(SceneManager.GetActiveScene()))
            {
                source.bypassReverbZones = true;
                EditorUtility.SetDirty(source);
            }
        }

        static IEnumerable<AudioSource> Echoing(Scene scene) => SoundFitter.All<AudioSource>(scene).Where(source => !source.bypassReverbZones);

        internal static IEnumerable<string> Problems(Scene scene) =>
            Echoing(scene).Select(source => $"{source.transform.root.name}/{source.name} would echo with the voices in the arrival hall. Turn on Bypass Reverb Zones on it, or run Build Hall Echo.");

        static ScriptGraphAsset Graph()
        {
            var writer = new GraphWriter($"{ExperimentParts.GraphFolder}/HallEcho.asset");
            var inside = writer.Call(typeof(Bounds), "Contains", new[] { typeof(Vector3) }, writer.Get(Room), CourseGates.Head(writer));
            var wanted = writer.Choose(inside.result, 1f, 0f);
            var changes = writer.When(writer.Not(writer.IsSame(writer.Get(Level), wanted)));
            writer.Flow(writer.InOrder(Resting.Every(writer, LooksEvery), inside), changes.enter);
            var strength = writer.Call(typeof(Mathf), "RoundToInt", new[] { typeof(float) }, null, writer.Subtract((float)Strength, writer.Times(writer.Subtract(1f, writer.Get(Level)), FadesOver)));
            var holder = writer.Read(typeof(Component), "gameObject", writer.Get(Zone));
            writer.InOrder(changes.ifTrue,
                writer.Set(Level, writer.Maths("MoveTowards", writer.Get(Level), wanted, LooksEvery / FadeSeconds)),
                writer.Write(typeof(AudioReverbZone), "room", writer.Get(Zone), strength.result),
                writer.Call(typeof(GameObject), "SetActive", new[] { typeof(bool) }, holder, writer.IsMore(writer.Get(Level), 0f)));
            return writer.Save();
        }
    }
}
