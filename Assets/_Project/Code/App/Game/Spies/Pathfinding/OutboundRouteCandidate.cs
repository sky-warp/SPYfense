using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.App.Game.Spies.Pathfinding
{
    public sealed class OutboundRouteCandidate
    {
        public IReadOnlyList<WalkableTile> TileSequence { get; }
        public IReadOnlyList<Vector2> MovementPositions { get; }
        public float TravelTimeSeconds { get; }
        public float SelectionWeight { get; }

        internal OutboundRouteCandidate(
            IReadOnlyList<WalkableTile> tileSequence,
            IReadOnlyList<Vector2> movementPositions,
            float travelTimeSeconds,
            float selectionWeight)
        {
            TileSequence = Array.AsReadOnly(Copy(tileSequence));
            MovementPositions = Array.AsReadOnly(Copy(movementPositions));
            TravelTimeSeconds = travelTimeSeconds;
            SelectionWeight = selectionWeight;
        }

        private static T[] Copy<T>(IReadOnlyList<T> values)
        {
            T[] copy = new T[values.Count];
            for (int index = 0; index < values.Count; index++)
                copy[index] = values[index];

            return copy;
        }
    }
}
