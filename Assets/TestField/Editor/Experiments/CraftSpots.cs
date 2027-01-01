using System;
using System.IO;
using UnityEngine;

namespace TestField.Building
{
    // Where the lamps, grips and screens of a craft lie, as tools/craft/build.py writes them beside its model.
    [Serializable]
    sealed class CraftSpots
    {
        [Serializable]
        public struct Spot
        {
            public Vector3 at, way;
            public float radius;
        }

        public Spot[] lamps = Array.Empty<Spot>(), grips = Array.Empty<Spot>(), screens = Array.Empty<Spot>();

        public static CraftSpots Of(string model)
        {
            var path = $"Assets/TestField/Models/Vehicles/{model}Spots.json";
            if (!File.Exists(path)) throw new InvalidOperationException($"{path} is missing. Write it with tools/craft/build.py and its 'spots' word.");
            return JsonUtility.FromJson<CraftSpots>(File.ReadAllText(path));
        }
    }
}
