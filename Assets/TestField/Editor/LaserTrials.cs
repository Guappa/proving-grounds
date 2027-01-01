using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // Rounds of the Laser Hall in Play mode, one line a check in `Temp/<file>.txt`, END last: START, a walk through the gaps to FINISH,
    // a touch at every gate, and what each curtain shows against what its zone does, with how long each warning lasts.
    public static class LaserTrials
    {
        const float Pace = 1.4f, Settle = 1.2f, RoundWithin = 58f, Ahead = 0.45f, Body = 0.35f, SlidesOnBy = 0.7f, LeastWarning = 0.6f, WatchFor = 12f, FinishAt = 12.5f;
        static Transform Hall => GameObject.Find("LaserHall").transform;
        static VariableDeclarations Game => Variables.Object(Hall.Find("Game").gameObject);

        public static void Start(string file)
        {
            var path = DoorwayTrials.Prepare(file);
            DoorwayTrials.Run(path, new List<IEnumerator> { ResizerTrials.Flat(Rounds(path)) }.GetEnumerator());
        }

        static void Say(string path, bool isRight, string words) => File.AppendAllText(path, $"{(isRight ? "ok" : "FAIL")} {words}\n");

        static string Sign => Game.Get<TMPro.TMP_Text>("signText").text.Replace("\n", " / ");

        static void Place(float across, float along) => PlaySteps.Stand(Hall.TransformPoint(new Vector3(across, 0f, along)));

        static void PressStart()
        {
            var button = Game.Get<GameObject>("startButton");
            var spot = button.transform.position - button.transform.parent.forward * 0.7f;
            PlaySteps.Stand(new Vector3(spot.x, Hall.position.y, spot.z));
            BS.BSScene.Instance().Click(button, button.GetComponent<Collider>().bounds.center, Vector3.up);
        }

        static IEnumerator ToStart(string path)
        {
            if (!Game.Get<bool>("running")) PressStart();
            PlaySteps.Teleport(Hall.TransformPoint(new Vector3(0f, 0f, -0.7f)), Hall.forward);
            for (var began = Time.time; !(Game.Get<bool>("running") && Game.Get<bool>("armed")) && Time.time - began < 8f;) yield return 0f;
            Say(path, Game.Get<bool>("armed"), $"on the start line: running {Game.Get<bool>("running")}, armed {Game.Get<bool>("armed")}, the sign says \"{Sign}\"");
        }

        static IEnumerator Rounds(string path)
        {
            yield return ToStart(path);
            yield return Watch(path);
            var zones = Game.Get<List<Collider>>("zones");
            for (var gate = 0; gate < 6; gate++)
            {
                yield return ToStart(path);
                var along = 1.9f + 2f * gate;
                var ofGate = zones.Where(zone => Mathf.Abs(Hall.InverseTransformPoint(zone.transform.position).z - along) < 0.1f).ToArray();
                Place(0f, along - 1f);
                yield return 0.1f;
                Game.Set("hit", false);
                Game.Set("armed", true);
                // One that has just lit, as an older light can go out before the player is there. One that is always on never does.
                var lit = ofGate;
                Collider hot = null;
                for (var began = Time.time; hot == null && Time.time - began < 6f;)
                {
                    yield return 0f;
                    hot = ofGate.FirstOrDefault(zone => zone.enabled && !lit.Contains(zone));
                    lit = ofGate.Where(zone => zone.enabled).ToArray();
                }
                hot ??= lit.First();
                for (var step = 1f; step > 0f && Game.Get<bool>("armed"); step -= 0.03f)
                {
                    Place(Hall.InverseTransformPoint(hot.transform.position).x, along - step);
                    yield return 0f;
                }
                var isStopped = !Game.Get<bool>("armed");
                yield return 0.2f;
                Say(path, isStopped && Sign.StartsWith("Touched"), $"touched gate {gate + 1}: the sign says \"{Sign}\"");
            }
            yield return Walk(path);
        }

        // Against the zone in every frame: deadly light exactly when the zone counts, a warning before it.
        static IEnumerator Watch(string path)
        {
            var (zones, warnings, deadly) = (Game.Get<List<Collider>>("zones"), Game.Get<List<GameObject>>("warningLights"), Game.Get<List<GameObject>>("deadlyLights"));
            var wrong = 0;
            var frames = 0;
            var from = zones.Select(_ => -1f).ToArray();
            var lasts = zones.Select(_ => new List<float>()).ToArray();
            for (var began = Time.time; Time.time - began < WatchFor;)
            {
                for (var index = 0; index < zones.Count; index++)
                {
                    if (deadly[index].activeSelf != zones[index].enabled || zones[index].enabled && !warnings[index].activeSelf) wrong++;
                    if (warnings[index].activeSelf && !deadly[index].activeSelf) { if (from[index] < 0f && frames > 0) from[index] = Time.time; }
                    else
                    {
                        if (from[index] > 0f && deadly[index].activeSelf) lasts[index].Add(Time.time - from[index]);
                        from[index] = -1f;
                    }
                }
                frames++;
                yield return 0f;
            }
            Say(path, wrong == 0, $"light against zones in {frames} frames: {wrong} wrong");
            var shortest = lasts.Select(times => times.Skip(1).DefaultIfEmpty(-1f).Min()).ToArray();
            Say(path, shortest.Where(time => time > 0f).All(time => time > LeastWarning), $"warnings before each curtain: {string.Join(", ", shortest.Select(time => time < 0f ? "always on" : $"{time:0.00} s"))}");
        }

        static IEnumerator Walk(string path)
        {
            yield return ToStart(path);
            var zones = Game.Get<List<Collider>>("zones");
            var warnings = Game.Get<List<GameObject>>("warningLights");
            var began = Time.time;
            var (across, along) = (0f, -0.5f);
            var touches = 0;
            while (Game.Get<bool>("running") && Time.time - began < RoundWithin && along < 13.6f)
            {
                var gate = Mathf.Max(0, Mathf.CeilToInt((along - 0.3f - 1.9f) / 2f));
                var stop = 1.9f + 2f * gate - Ahead;
                var ofGate = zones.Select((zone, index) => (zone, index)).Where(item => Mathf.Abs(Hall.InverseTransformPoint(item.zone.transform.position).z - (1.9f + 2f * gate)) < 0.1f).ToArray();
                // Only where neither the light nor its warning shows, and where a sliding one won't be before the player is through, as a player would choose.
                bool IsFree(float x) => ofGate.All(item => !warnings[item.index].activeSelf || Mathf.Abs(Hall.InverseTransformPoint(item.zone.transform.position).x - x) > 1.15f + Body + (ofGate.Length == 1 ? SlidesOnBy : 0f));
                var free = new[] { across, -1.8f, 1.8f, -1.2f, 1.2f }.Where(IsFree).Cast<float?>().FirstOrDefault();
                var isInGate = along > stop + 0.02f;
                if (!isInGate && free.HasValue) across = Mathf.MoveTowards(across, free.Value, Pace * Time.deltaTime * 2f);
                var isOpen = isInGate || free.HasValue && Mathf.Abs(across - free.Value) < 0.05f;
                along = isOpen ? along + Pace * Time.deltaTime : Mathf.Min(stop, along + Pace * Time.deltaTime);
                Place(across, along);
                yield return 0f;
                if (Game.Get<bool>("armed") || !Game.Get<bool>("running")) continue;
                touches++;
                if (touches > 3) break;
                yield return ToStart(path);
                (across, along) = (0f, -0.5f);
            }
            yield return Settle;
            Say(path, along >= FinishAt && !Game.Get<bool>("running"), $"walked to {along:0.0} m, past the finish line {along >= FinishAt} in {Time.time - began:0.0} s, {touches} touches, running {Game.Get<bool>("running")}, the sign says \"{Sign}\"");
        }
    }
}
