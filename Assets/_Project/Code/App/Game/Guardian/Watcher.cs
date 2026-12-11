using System;
using System.Collections.Generic;
using _Project.Code.App.Game.GameLevel;
using _Project.Code.Data.Gameplay;
using UnityEngine;

namespace _Project.Code.App.Game.Guardian
{
    public sealed class Watcher
    {
        private readonly List<Vector2> _patrolRoute = new();

        public ToolKind Kind { get; }
        public Rect Footprint { get; }
        public VisionCone Cone { get; private set; }
        public Vector2 Position => Cone.Origin;
        public float Facing => Cone.Facing;
        public IReadOnlyList<Vector2> PatrolRoute => _patrolRoute;

        public event Action PatrolRouteChanged;

        public Watcher(ToolKind kind, VisionCone cone, Rect footprint)
        {
            Kind = kind;
            Cone = cone;
            Footprint = footprint;
            _patrolRoute.Add(cone.Origin);
        }

        public bool CanSee(Vector2 point, LevelGrid grid)
        {
            return Cone.CanSee(point, grid);
        }

        public void MoveTo(Vector2 position, float facing)
        {
            Cone = Cone.MoveTo(position, facing);
        }

        public void SetPatrolRoute(IReadOnlyList<Vector2> route)
        {
            _patrolRoute.Clear();
            _patrolRoute.AddRange(route);
            PatrolRouteChanged?.Invoke();
        }
    }
}