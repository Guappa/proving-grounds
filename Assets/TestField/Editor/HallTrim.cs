using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // The strips of HallTrim.png, which repeat sideways; tools/hall_textures.py paints from the same file.
    public sealed class HallTrim
    {
        public const string TexturePath = "Assets/TestField/Textures/HallTrim.png", FloorPath = "Assets/TestField/Textures/HallFloor.png";
        public const float FloorMetres = 4f;

        [Serializable] sealed class Strip { public string name; public int y; public int height; }
        [Serializable] sealed class Layout { public int size; public float metres; public int padding; public Strip[] strips; }

        readonly Dictionary<string, Vector2> heights;
        readonly float metres;

        HallTrim(Layout layout)
        {
            float size = layout.size;
            metres = layout.metres;
            heights = layout.strips.ToDictionary(strip => strip.name, strip =>
                new Vector2(1f - (strip.y + strip.height - layout.padding) / size, 1f - (strip.y + layout.padding) / size));
        }

        public static HallTrim Load(string path = "Assets/TestField/Textures/HallTrim.json") => new HallTrim(JsonUtility.FromJson<Layout>(File.ReadAllText(path)));

        // From one spot to another along the strip in metres, and between two shares of its height.
        public Rect Along(string name, float from, float to, float low = 0f, float high = 1f)
        {
            var height = heights[name];
            return Rect.MinMaxRect(from / metres, Mathf.Lerp(height.x, height.y, low), to / metres, Mathf.Lerp(height.x, height.y, high));
        }
    }
}
