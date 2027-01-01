using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // Where each painted region sits in an atlas; tools/facility_atlas.py paints from the same file.
    public sealed class FacilityAtlas
    {
        public const string Facility = "FacilityAtlas", Site = "SiteAtlas";

        public static string TexturePath(string name) => $"Assets/TestField/Textures/{name}.png";

        [Serializable] public sealed class Region { public string name; public int x; public int y; public int width; public int height; public int padding; }
        [Serializable] public sealed class Layout { public int size; public int padding; public Region[] regions; }

        readonly Dictionary<string, Rect> rects;

        FacilityAtlas(Layout layout)
        {
            float size = layout.size;
            rects = layout.regions.ToDictionary(region => region.name, region =>
            {
                var padding = region.padding > 0 ? region.padding : layout.padding;
                return new Rect((region.x + padding) / size, 1f - (region.y + region.height - padding) / size,
                    (region.width - 2 * padding) / size, (region.height - 2 * padding) / size);
            });
        }

        public static FacilityAtlas Load(string name) =>
            new FacilityAtlas(JsonUtility.FromJson<Layout>(File.ReadAllText($"Assets/TestField/Textures/{name}.json")));

        public Rect this[string name] => rects[name];

        // The part of a region between two shares of its width and height, from its bottom left.
        public Rect Part(string name, float left, float bottom, float right, float top)
        {
            var rect = rects[name];
            return new Rect(rect.x + rect.width * left, rect.y + rect.height * bottom, rect.width * (right - left), rect.height * (top - bottom));
        }

        // A swatch covers one metre, so a smaller face shows only its share and a larger one stretches it.
        public Rect Swatch(string name, float width, float height)
        {
            var rect = rects[name];
            return new Rect(rect.x, rect.y, rect.width * Mathf.Min(1f, width), rect.height * Mathf.Min(1f, height));
        }
    }
}
