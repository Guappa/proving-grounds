using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

namespace TestField.Building
{
    // A graph that reads a link to something deleted stops there on every frame, so whatever comes after it never runs.
    static class GraphLinkCheck
    {
        const int Named = 3;

        public static IEnumerable<string> Problems() =>
            from holder in Object.FindObjectsByType<Variables>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            let gaps = holder.declarations.Select(Gap).Where(gap => gap != null).ToArray()
            where gaps.Length > 0
            select $"{PathOf(holder.transform)} holds links to things that are gone: {string.Join("; ", gaps)}. {Cure(holder)}";

        static string Cure(Variables holder) => holder.transform.root.name == RoomSight.RootName
            ? "Its graph hides nothing past the first gap. Run Tools > Test Field > Measure Room Sight and Check Room Sight, then Measure Sight Indoors."
            : "Refresh that experiment from Tools > Test Field > Experiments, or take the variable out if nothing reads it.";

        static string Gap(VariableDeclaration declaration)
        {
            if (IsDead(declaration.value)) return $"'{declaration.name}'";
            if (!(declaration.value is IList list)) return null;
            var gone = Enumerable.Range(0, list.Count).Where(index => IsGone(list[index])).ToArray();
            if (gone.Length == 0) return null;
            // What is gone has no name left, but lists follow the scene's order, so what stands before it shows where it was.
            var places = gone.Where(index => index == 0 || !IsGone(list[index - 1])).Select(index => index == 0 ? "at the start" : $"after {NameOf(list[index - 1])}").ToArray();
            return $"'{declaration.name}' misses {gone.Length} of {list.Count} ({string.Join(", ", places.Take(Named))}{(places.Length > Named ? " and more" : "")})";
        }

        static bool IsGone(object item) => item == null || IsDead(item);

        static bool IsDead(object value) => value is Object link && link == null;

        static string NameOf(object item) => item is Component part ? PathOf(part.transform) : item is GameObject thing ? PathOf(thing.transform) : item.ToString();

        static string PathOf(Transform place) => place.parent == null ? place.name : $"{PathOf(place.parent)}/{place.name}";
    }
}
