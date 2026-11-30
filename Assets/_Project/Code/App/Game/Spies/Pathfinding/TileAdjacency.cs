using System;
using UnityEngine;

namespace _Project.Code.App.Game.Spies.Pathfinding
{
    public static class TileAdjacency
    {
        public static bool AreAdjacent(Rect first, Rect second, float tolerance)
        {
            if (tolerance < 0f)
                throw new ArgumentOutOfRangeException(nameof(tolerance));

            float sharedVerticalSpan = Mathf.Min(first.yMax, second.yMax) - Mathf.Max(first.yMin, second.yMin);
            bool verticalEdgesTouch = Mathf.Abs(first.xMax - second.xMin) <= tolerance ||
                                      Mathf.Abs(second.xMax - first.xMin) <= tolerance;

            if (verticalEdgesTouch && sharedVerticalSpan > tolerance)
                return true;

            float sharedHorizontalSpan = Mathf.Min(first.xMax, second.xMax) - Mathf.Max(first.xMin, second.xMin);
            bool horizontalEdgesTouch = Mathf.Abs(first.yMax - second.yMin) <= tolerance ||
                                        Mathf.Abs(second.yMax - first.yMin) <= tolerance;

            return horizontalEdgesTouch && sharedHorizontalSpan > tolerance;
        }
    }
}
