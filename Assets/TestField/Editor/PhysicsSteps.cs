using System;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine.LowLevel;
using PlayLoop = UnityEngine.LowLevel.PlayerLoop;

namespace TestField.Building
{
    // Lets a trial look at Play mode after every physics step, which an editor update can miss.
    static class PhysicsSteps
    {
        // `teleported` hears On Player Teleported as a graph does. Both are called until the answer is.
        internal static Action Watch(Action step, Action<CustomEventArgs> teleported)
        {
            var loop = PlayLoop.GetCurrentPlayerLoop();
            var phase = Array.FindIndex(loop.subSystemList, each => each.type == typeof(UnityEngine.PlayerLoop.FixedUpdate));
            PlayerLoopSystem.UpdateFunction runs = () => step();
            loop.subSystemList[phase].subSystemList = loop.subSystemList[phase].subSystemList.Append(new PlayerLoopSystem { type = typeof(PhysicsSteps), updateDelegate = runs }).ToArray();
            PlayLoop.SetPlayerLoop(loop);
            var told = new EventHook("OnPlayerTeleported");
            EventBus.Register(told, teleported);
            return () =>
            {
                EventBus.Unregister(told, teleported);
                var now = PlayLoop.GetCurrentPlayerLoop();
                now.subSystemList[phase].subSystemList = now.subSystemList[phase].subSystemList.Where(each => each.type != typeof(PhysicsSteps)).ToArray();
                PlayLoop.SetPlayerLoop(now);
            };
        }
    }
}
