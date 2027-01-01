using System.Linq;
using UnityEngine;

namespace TestField.Building
{
    // A part drawn only from a distance lies in the same place as the near one it stands for, so the checks and shadows leave it out.
    static class FarLevels
    {
        public static bool Holds(Renderer piece)
        {
            var group = piece.GetComponentInParent<LODGroup>(true);
            return group != null && group.GetLODs() is var levels && !levels.First().renderers.Contains(piece) && levels.Skip(1).Any(level => level.renderers.Contains(piece));
        }
    }
}
