using System;
using System.Collections.Generic;
using _Project.Code.App.Game.Spies.Pathfinding;
using UnityEngine;

namespace _Project.Code.App.Game.Spies
{
    public sealed class SpyRouteSelector
    {
        private OutboundRouteCandidate _previousRoute;

        public OutboundRouteCandidate SelectNext(IReadOnlyList<OutboundRouteCandidate> routes)
        {
            return SelectNext(routes, UnityEngine.Random.value);
        }

        public OutboundRouteCandidate SelectNext(IReadOnlyList<OutboundRouteCandidate> routes, float randomValue)
        {
            if (routes == null)
                throw new ArgumentNullException(nameof(routes));

            if (routes.Count == 0)
                throw new ArgumentException("At least one outbound route is required.", nameof(routes));

            if (float.IsNaN(randomValue) || float.IsInfinity(randomValue))
                throw new ArgumentOutOfRangeException(nameof(randomValue));

            randomValue = Mathf.Clamp01(randomValue);
            bool hasAlternativeToPrevious = HasAlternativeToPrevious(routes);
            float totalWeight = 0f;
            foreach (OutboundRouteCandidate route in routes)
            {
                if (route == null || (hasAlternativeToPrevious && ReferenceEquals(route, _previousRoute)))
                    continue;

                if (route.SelectionWeight <= 0f || float.IsNaN(route.SelectionWeight) ||
                    float.IsInfinity(route.SelectionWeight))
                    throw new ArgumentException("Outbound route weights must be positive finite values.",
                        nameof(routes));

                totalWeight += route.SelectionWeight;
            }

            float roll = randomValue * totalWeight;
            OutboundRouteCandidate lastEligibleRoute = null;
            foreach (OutboundRouteCandidate route in routes)
            {
                if (route == null || (hasAlternativeToPrevious && ReferenceEquals(route, _previousRoute)))
                    continue;

                lastEligibleRoute = route;
                if (roll < route.SelectionWeight)
                {
                    _previousRoute = route;
                    return route;
                }

                roll -= route.SelectionWeight;
            }

            _previousRoute = lastEligibleRoute;
            return lastEligibleRoute;
        }

        private bool HasAlternativeToPrevious(IReadOnlyList<OutboundRouteCandidate> routes)
        {
            if (_previousRoute == null)
                return false;

            foreach (OutboundRouteCandidate route in routes)
            {
                if (route != null && !ReferenceEquals(route, _previousRoute))
                    return true;
            }

            return false;
        }
    }
}