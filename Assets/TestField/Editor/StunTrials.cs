using System.Globalization;
using System.Linq;
using BS;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // What one copy shows of a player standing on `Spot`, so that two players' copies of a stun can be set side by side.
    public static class StunTrials
    {
        public static readonly Vector3 Spot = new Vector3(2.1f, 0f, -24f);

        // Front and side pictures in this copy's own Temp, and where the thing and the players' heads are here.
        public static string Show(string name, string thing)
        {
            var middle = Spot + new Vector3(0f, 0.85f, 0.25f);
            Picture.Take(name + "-front", middle + new Vector3(-0.5f, 0.35f, -3.4f), middle, 36f);
            Picture.Take(name + "-side", middle + new Vector3(-3.4f, 0.25f, 0f), middle, 36f);
            var item = GameObject.Find(thing).transform;
            var hands = BSFlexaPlayer.Instance;
            var stun = Variables.Object(GameObject.Find("PhaserRange/Stun"));
            var heads = BSScene.Instance().users.Where(user => user.Head != null).Select(user => $"{(user.isLocal ? "me" : "other")} {Said(user.Head.position)}");
            return $"{name} {thing} {Said(item.position)} turned {Said(item.eulerAngles)} | in my hands {hands.LeftGrabHand.IsGrabbing}/{hands.RightGrabHand.IsGrabbing}, stunned {stun.Get<bool>("stunned")}, \"{stun.Get<string>("how")}\", shot {stun.Get<string>("shot")} | {string.Join(", ", heads)}";
        }

        static string Said(Vector3 spot) => spot.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
